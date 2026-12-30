using System;
using System.Collections.Generic;
using System.Reflection;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Media.Imaging;
using CustomObjectWPF.Model;

namespace Vitrine
{
    /// <summary>
    /// Vitrine de navigation v50 : une page par contrôle, un exemple par propriété,
    /// plus un bloc « Code à copier-coller » par contrôle (XAML simple sans commentaires
    /// + code C# pour interagir).
    /// Cartes d'exemples claires : les contrôles y montrent leurs vrais défauts.
    /// Les images des exemples SearchIcon / ClearIcon / RevealImage / HideImage
    /// sont intégrées en base64 dans ce fichier (comme les yeux dans la librairie),
    /// donc la vitrine tourne seule, sans dossier d'images.
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly List<string> _navItems = new()
        {
            "Home", "AutoCompleteBoxCustom", "ButtonCustom", "CardCustom", "CheckBoxCustom", "CircularProgressBarCustom", "ColorPickerCustom", "ComboBoxCustom", "DatePickerCustom", "DividerCustom", "ExpanderCustom", "FilePickerCustom", "ListBoxCustom", "NumericUpDownCustom", "PaginationCustom", "PasswordBoxCustom", "PasswordRevealCustom", "ProgressBarCustom", "RadioButtonCustom", "RangeSliderCustom", "RatingCustom", "RichTextBoxCustom", "ScrollViewerCustom", "SearchBoxCustom", "SegmentedControlCustom", "SliderCustom", "TabControlCustom", "TagBoxCustom", "TextBoxCustom", "TimePickerCustom", "ToastCustom", "ToggleSwitchCustom", "MessageBoxCustom",
            "Themes", "Data",
            "Neon", "Rounded corners", "Badge", "Border", "Watermark", "Hover", "Scrollbar", "ValidationState", "Animations", "Generator"
        };
        // Sections de la barre latérale (v49) : une liste par section,
        // au lieu d'une seule liste plate (v37-v48).
        // Ordre = ordre des cas de test du rapport (Samuel,
        // 2026-12-17) : la liste suit le rapport, section par section.
        private static readonly string[] _navControles =
        {
            "AutoCompleteBoxCustom", "ButtonCustom", "CardCustom", "CheckBoxCustom", "CircularProgressBarCustom", "ColorPickerCustom", "ComboBoxCustom", "DatePickerCustom", "DividerCustom", "ExpanderCustom", "FilePickerCustom", "ListBoxCustom", "NumericUpDownCustom", "PaginationCustom", "PasswordBoxCustom", "PasswordRevealCustom", "ProgressBarCustom", "RadioButtonCustom", "RangeSliderCustom", "RatingCustom", "RichTextBoxCustom", "ScrollViewerCustom", "SearchBoxCustom", "SegmentedControlCustom", "SliderCustom", "TabControlCustom", "TagBoxCustom", "TextBoxCustom", "TimePickerCustom", "ToastCustom", "ToggleSwitchCustom", "MessageBoxCustom"
        };
        private static readonly string[] _navSystemes = { "Themes", "Data" };
        private static readonly string[] _navPartages = { "Neon", "Rounded corners", "Badge", "Border", "Watermark", "Hover", "Scrollbar", "ValidationState", "Animations" };
        private readonly string[] _navGenerateur = { "Generator" };

        // Entrée de navigation (v52) : Cle = le nom stable de la page,
        // Nom = l'affichage français (v59 : vitrine française seulement).
        // La ListBox affiche Nom (DisplayMemberPath) et la sélection
        // donne Cle.
        private readonly record struct EntreeNav(string Cle, string Nom);

        // Choix de thème (v52) : Cle = la clé du registre ("Light"...),
        // Nom = l'affichage français (v59 : vitrine française seulement).
        private readonly record struct ChoixTheme(string Cle, string Nom);

        // Titres = nom exact de la propriété / du système, partout
        // sans exception (Samuel, 2026-12-16) : Neon, Hover,
        // CornerRadius, ThemeManager, Generator... aucun nom
        // français dans un titre.
        private static string NomPage(string cle) => cle switch
        {
            "Home" => "Home",
            "Neon" => "Neon",
            "Rounded corners" => "CornerRadius",
            "Badge" => "BadgeText / BadgePosition",
            "Border" => "BorderBrush / BorderThickness",
            "Data" => "Data",
            "Watermark" => "Watermark",
            "Hover" => "Hover",
            "Scrollbar" => "ScrollBarThumbBrush / ScrollBarTrackBrush",
            "Themes" => "ThemeManager",
            "Generator" => "Generator",
            _ => cle,
        };

        private List<EntreeNav> EntreesNav(string[] cles) =>
            cles.Select(cle => new EntreeNav(cle, NomPage(cle))).ToList();

        // Nom français d'un thème (v59) : remplace la clé dynamique
        // "theme_" + cle de l'ancienne table de langue. Le repli
        // "theme_" + cle garde le comportement d'avant pour un thème
        // enregistré sans nom français connu (ex. "Perso" de la démo
        // CloneTheme affichait "theme_Perso").
        // Noms de thèmes originaux, exactement (Samuel,
        // 2026-12-16) : noms originaux, retrouvables
        // tels quels dans le sélecteur et les textes.
        private static string NomTheme(string cle) => cle;

        private List<ChoixTheme> ThemesChoix() =>
            ThemeManager.Themes.Keys.Select(cle => new ChoixTheme(cle, NomTheme(cle))).ToList();

        // Libellé français du filtre de tâches (v59) : remplace la
        // clé de l'ancienne table de langue (seg_tous/actifs/archivés).
        private static string TexteFiltre(string cle) => cle switch
        {
            "Active" => "Actifs",
            "Archived" => "Archivés",
            _ => "Tous",
        };

        // Index de recherche (v37) : une entrée par contrôle + une par
        // propriété (titre de carte). Piloté par les données : pour ajouter
        // un contrôle, on ajoute son nom dans _navItems ET une ligne ici
        // (voir VITRINE.md). Les titres viennent des cartes TitrePropriete.
        private readonly record struct EntreeRecherche(string Controle, string Propriete)
        {
            // v58 : l'affichage utilise le nom français de la page
            // (NomPage), pas la clé interne (« Survol », pas « Hover »).
            public string Affichage => Propriete.Length == 0 ? NomPage(Controle) : Propriete + " — " + NomPage(Controle);
        }

        private static List<EntreeRecherche> ConstruireIndexRecherche()
        {
            var index = new List<EntreeRecherche>();
            // Anti-doublon (rapport v0.1.84 : les contrôleurs
            // apparaissaient 2 fois dans la recherche) : Ajouter est
            // rappelé plus bas pour le même contrôle (exemples ajoutés),
            // et certaines propriétés reviennent dans la même liste.
            // Première occurrence gagne, les suivantes sont ignorées —
            // une entrée par contrôle, une par (contrôle, propriété).
            var dejaVus = new HashSet<(string, string)>();
            void Ajouter(string controle, params string[] proprietes)
            {
                if (dejaVus.Add((controle, string.Empty)))
                    index.Add(new EntreeRecherche(controle, string.Empty));
                foreach (string p in proprietes)
                    if (dejaVus.Add((controle, p)))
                        index.Add(new EntreeRecherche(controle, p));
            }
            Ajouter("AutoCompleteBoxCustom", "DropDownOpened", "DropDownClosed", "ItemsSource", "DisplayMemberPath", "FilterMode", "MaxSuggestions", "IsDropDownOpen", "SuggestionSelected", "PasteRefused", "Watermark", "WatermarkColor", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "SuggestionBackground", "SuggestionForeground", "SelectedSuggestionBackground", "SelectedSuggestionForeground", "MaxDropDownHeight", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "DropdownBackground", "DropdownBorderBrush", "DropdownBorderThickness", "DropdownCornerRadius", "SuggestionHoverBackground", "SuggestionHoverForeground", "ScrollBarThumbBrush", "ScrollBarTrackBrush", "ScrollBarHoverBrush", "ScrollBarPressedBrush", "ScrollBarWidth", "ScrollBarCornerRadius", "ScrollBarOpacity", "ShowArrowButtons", "ScrollBarTrackCornerRadius", "ScrollBarArrowBackground", "ScrollBarArrowHoverBackground", "ScrollBarArrowForeground", "WheelScrollEnabled", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("ButtonCustom", "IsSelected", "SelectedBackground", "SelectedForeground", "SelectedBorderBrush", "CornerRadius", "HoverBackground", "PressedBackground", "Neon", "NeonColor", "NeonRadius", "IsEnabled", "Icon", "IconWidth", "IconSpacing", "IconPosition", "IconColor", "IsLoading", "LoadingColor", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "IsPressedHeld", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("CardCustom", "Content", "Title", "TitleFontSize", "TitleForeground", "HeaderBackground", "CornerRadius", "Neon", "NeonColor", "NeonRadius", "TitleFontWeight", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("CheckBoxCustom", "IsChecked", "CheckColor", "BoxSize", "BoxSpacing", "BorderHover", "HoverBackground", "CornerRadius", "Neon", "NeonColor", "NeonRadius", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("CircularProgressBarCustom", "ShowPercentage", "PercentageForeground", "Minimum", "Maximum", "FillBrush", "TrackBrush", "RingThickness", "StartAngle", "Neon", "NeonColor", "NeonRadius", "IsIndeterminate", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "Value", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("CircularProgressBarCustom", "ValueChanged", "Value");
            Ajouter("ColorPickerCustom", "AllowEmpty", "IsEmpty", "ColorConfirmed", "DropDownOpened", "DropDownClosed", "SelectedColor", "PresetColors", "IsDropDownOpen", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "HexWatermark", "HexWatermarkColor", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "DropdownBackground", "DropdownBorderBrush", "DropdownBorderThickness", "DropdownCornerRadius", "PresetSwatchSize", "PresetSwatchSpacing", "PresetSwatchCornerRadius", "PresetSwatchBorderBrush", "PresetSwatchHoverBorderBrush", "UiLanguage", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("ColorPickerCustom", "ColorChanged", "NewColor", "OldColor", "OldIsEmpty", "HexWatermark", "HexWatermarkColor");
            Ajouter("ComboBoxCustom", "PasteRefused", "Text", "SelectedIndex", "SelectedValue", "SelectedValuePath", "ItemsSource", "IsDropDownOpen", "IsEditable", "Watermark", "WatermarkColor", "DisplayMemberPath", "MaxDropDownHeight", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "SelectedItem", "SelectedItemBackground", "SelectedItemForeground", "SelectedItemBorderBrush", "ScrollBarThumbBrush", "ScrollBarTrackBrush", "ScrollBarHoverBrush", "ScrollBarPressedBrush", "ScrollBarWidth", "ScrollBarCornerRadius", "ScrollBarOpacity", "ShowArrowButtons", "ScrollBarTrackCornerRadius", "ScrollBarArrowBackground", "ScrollBarArrowHoverBackground", "ScrollBarArrowForeground", "WheelScrollEnabled", "ExposeItemsToAutomationWhenClosed", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("ComboBoxCustom", "DropDownOpened", "DropDownClosed", "SelectionChanged");
            Ajouter("DatePickerCustom", "DateFormat", "SelectedDate", "FirstDayOfWeek", "Watermark", "CalendarIconColor", "CalendarBackground", "Neon", "DisplayDate", "WatermarkColor", "CornerRadius", "FocusedBorderBrush", "IsDropDownOpen", "NeonColor", "NeonRadius", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("DatePickerCustom", "CalendarOpened", "CalendarClosed", "DisplayDateChanged");
            Ajouter("DividerCustom", "CornerRadius", "Thickness", "LineBrush", "LineStyle", "LinePattern", "Text", "TextForeground", "Spacing", "Orientation", "TextSpacing", "TextBackground", "TextLineGap");
            Ajouter("ExpanderCustom", "HeaderHoverBackground", "FocusedBorderBrush", "IsExpanded", "ExpandDirection", "HeaderBackground", "ArrowColor", "Neon", "HeaderForeground", "HeaderFontSize", "HeaderFontWeight", "ContentPadding", "CornerRadius", "NeonColor", "NeonRadius", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "Header", "HeaderTemplate", "HeaderTemplateSelector", "HeaderStringFormat", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("ExpanderCustom", "Expanded", "Collapsed", "Header");
            Ajouter("FilePickerCustom", "AllowDrop", "FilesDropped", "UiLanguage", "SelectedFilePath", "Filter", "Mode", "DialogTitle", "ButtonContent", "Watermark", "WatermarkColor", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "HoverBackground", "HoverBorderBrush", "ButtonBackground", "ButtonHoverBackground", "ButtonForeground", "IsEditable", "InitialDirectory", "DefaultExt", "AddExtension", "ShowTextBox", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("FilePickerCustom", "FilePath", "FilePaths", "IsFileDragOver", "TotalCount", "WasTruncated", "SelectedFilePathChanged");
            Ajouter("ListBoxCustom", "EmptyContent", "EmptyContentTemplate", "ItemBadgeTextPath", "ItemHoverBackground", "SelectedItemBackground", "SelectedItemForeground", "SelectedItemBorderBrush", "CornerRadius", "ItemCornerRadius", "SelectedItem", "EmptyText", "ScrollBarThumbBrush", "ScrollBarTrackBrush", "ScrollBarHoverBrush", "ScrollBarPressedBrush", "ScrollBarWidth", "ScrollBarCornerRadius", "ScrollBarOpacity", "ShowArrowButtons", "ScrollBarTrackCornerRadius", "ScrollBarArrowBackground", "ScrollBarArrowHoverBackground", "ScrollBarArrowForeground", "WheelScrollEnabled", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("NumericUpDownCustom", "Value", "Minimum", "Maximum", "Increment", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "Format", "Symbols", "ShowUpDownButtons", "IsMouseWheelEnabled", "ShowButtonsOnHover", "Prefix", "Suffix", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("NumericUpDownCustom", "ValueChanged");
            Ajouter("PaginationCustom", "CurrentPage", "TotalPages", "ShowFirstLastButtons", "ShowPreviousNextButtons", "MaxVisiblePages", "SelectedBackground", "SelectedForeground", "CornerRadius", "ButtonSpacing", "Neon", "PageChanged", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "PageButtonWidth", "PageButtonHeight", "PageButtonBackground", "PageButtonForeground", "PageButtonBorderBrush", "NeonColor", "NeonRadius", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("PasswordBoxCustom", "Watermark", "WatermarkColor", "PasswordChar", "MaxLength", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "CustomRegex", "IsValid", "IsRegexValid", "RegexError", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("PasswordBoxCustom", "Password", "SecurePassword", "PasswordChanged", "IsValid", "Clear", "CustomRegex", "IsRegexValid", "RegexError");
            Ajouter("PasswordRevealCustom", "IsPasswordRevealed", "RevealOnHover", "Watermark", "WatermarkColor", "PasswordChar", "EyeColor", "EyeHoverColor", "EyeWidth", "RevealImage", "HideImage", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "MaxLength", "ShowPasswordStrength", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "MinimumStrength", "IsStrongEnough", "CustomRegex", "IsValid", "IsRegexValid", "RegexError", "Strength", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("PasswordRevealCustom", "Password", "SecurePassword", "PasswordChanged", "IsPasswordRevealedChanged", "IsValid", "CustomRegex", "IsRegexValid", "RegexError", "Strength", "IsStrongEnough", "MinimumStrength");
            Ajouter("ProgressBarCustom", "IsIndeterminate", "ShowPercentage", "Maximum", "FillBrush", "TrackBrush", "BarHeight", "CornerRadius", "Neon", "Minimum", "PercentageForeground", "NeonColor", "NeonRadius", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "Value", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("ProgressBarCustom", "ValueChanged");
            Ajouter("RadioButtonCustom", "GroupName", "CheckColor", "BoxSize", "BoxSpacing", "Neon", "BorderHover", "HoverBackground", "NeonColor", "NeonRadius", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("RangeSliderCustom", "DragCompleted", "Minimum", "Maximum", "LowerValue", "UpperValue", "FillBrush", "TrackBrush", "ThumbBrush", "ThumbSize", "Orientation", "CornerRadius", "Neon", "NeonColor", "NeonRadius", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "ValueTooltip", "ValueTooltipFormat", "ValueTooltipBackground", "ValueTooltipForeground", "ValueTooltipCombined", "ShowValuesLabel", "SmallChange", "LargeChange", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("RangeSliderCustom", "Canceled", "DraggedThumb", "HorizontalChange", "VerticalChange");
            Ajouter("RatingCustom", "IconColor", "FilledBrush", "EmptyBrush", "HoverBrush", "AllowHalfIcons", "IsReadOnly", "Maximum", "IconSize", "IconSpacing", "Neon", "IconShape", "BorderBrush", "BorderThickness", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "Value", "NeonColor", "NeonRadius", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("Themes", "Theme", "ThemeManager", "ApplyTheme", "RegisterTheme", "CloneTheme", "ThemeChanged", "ThemeChanging", "ThemeChangingEventArgs", "TransitionMode", "ThemeTransitionDuration", "ThemeWaveDuration", "ThemeWaveOrigin", "ThemeWaveDistortion", "StopThemeTransition", "IsThemeTransitionInProgress", "IsThemeWaveInProgress");
            Ajouter("RichTextBoxCustom", "StyledText", "MarkdownText", "ToggleBold", "ToggleItalic", "ToggleUnderline", "ToggleStrikethrough", "ApplyColor", "ApplyHighlight", "ApplyFontFamily", "ApplyFontSize", "ClearFormatting", "PasteRefused", "SilentUpdate", "Text", "Document", "ShowToolbar", "MarkdownPreview", "MarkdownBlockEditingEnabled", "Zoom", "SearchText", "WordCount", "CharacterCount", "IsReadOnly", "SpellCheckEnabled", "UiLanguage", "CornerRadius", "FocusedBorderBrush", "Watermark", "WatermarkColor", "Neon", "NeonColor", "NeonRadius", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "ToolbarBackground", "ToolbarButtonBackground", "ToolbarButtonHoverBackground", "ToolbarButtonPressedBackground", "ToolbarButtonActiveBackground", "ToolbarButtonForeground", "ToolbarButtonCornerRadius", "ShowStatusBar", "ToolbarDropDownBackground", "ToolbarDropDownForeground", "ToolbarDropDownBorderBrush", "AllowXamlPaste", "MaxPasteTextChars", "Selection", "CaretPosition", "ScrollBarThumbBrush", "ScrollBarTrackBrush", "ScrollBarHoverBrush", "ScrollBarPressedBrush", "ScrollBarWidth", "ScrollBarCornerRadius", "ScrollBarOpacity", "ShowArrowButtons", "ScrollBarTrackCornerRadius", "ScrollBarArrowBackground", "ScrollBarArrowHoverBackground", "ScrollBarArrowForeground", "WheelScrollEnabled", "BadgeBorderBrush", "BadgeBorderThickness", "LinkClicked", "SelectedText", "HasSelection", "SelectionIsBold", "SelectionIsItalic", "SelectionIsUnderline", "SelectionIsStrikethrough");
            Ajouter("Data", "Data", "GetDataValue", "SetDataValue", "FindByData", "DataChanged", "FindByDataName", "GetAllData", "HasDataValue", "RemoveDataValue", "ClearDataValues");
            Ajouter("Neon", "Neon", "NeonColor", "NeonRadius", "NeonHelper");
            Ajouter("Rounded corners", "CornerRadius", "TabCornerRadius", "TrackCornerRadius", "ThumbCornerRadius", "ScrollBarCornerRadius");
            Ajouter("Badge", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("Border", "BorderBrush", "BorderThickness", "FocusedBorderBrush");
            Ajouter("Watermark", "Watermark", "WatermarkColor");
            Ajouter("Hover", "HoverBackground", "HoverBorderBrush", "ButtonHoverBackground", "ItemHoverBackground", "BorderHover", "HeaderHoverBackground", "HoverBrush", "ShowButtonsOnHover", "RevealOnHover", "PresetSwatchHoverBorderBrush", "SuggestionHoverBackground", "ToolbarButtonHoverBackground", "ScrollBarHoverBrush");
            Ajouter("Scrollbar", "ScrollBarThumbBrush", "ScrollBarTrackBrush", "ScrollBarHoverBrush", "ScrollBarPressedBrush", "ScrollBarWidth", "ScrollBarCornerRadius", "ScrollBarOpacity", "ShowArrowButtons", "ScrollBarTrackCornerRadius", "ScrollBarArrowBackground", "ScrollBarArrowHoverBackground", "ScrollBarArrowForeground");
            Ajouter("ValidationState", "ValidationState", "ValidationMessage", "EffectiveValidationState", "ValidationMessagePosition", "ValidationMessageLines", "ValidationErrorBrush", "ValidationSuccessBrush", "ValidationMessageForeground", "ShowValidationIcon", "ShowNormalValidationMessage");
            Ajouter("Animations", "Animations", "AnimationManager", "EnableDefaults", "IntensityLevel", "EntranceAnimation", "HoverAnimation", "PressAnimation", "FocusAnimation", "StateChangedAnimation", "AnimationDuration", "AnimationIntensity", "AnimationEasing", "AnimationEnabled", "CustomAnimation", "AnimationRegistry", "Catalogue", "Fade", "FadeUp", "SlideIn", "ZoomIn", "DropIn", "Lift", "Scale", "Glow", "Brighten", "Tilt", "Press", "Ripple", "RippleOut", "Pulse", "Bounce", "Ring", "Underline", "Shake", "Pop", "Flip", "CheckDraw", "Droplet", "ElasticExpand", "TiltShine", "RadioRing", "StarCascade", "ToastBounce", "TabSlide", "PopupUnfold", "LiquidWave", "CometTrail", "PillSlide", "PagePop", "TagPop", "SearchFocus", "ThumbGrow", "FieldFocus", "SlideIn", "AnimatedText", "AnimatedNumber", "AnimatedTextDuration", "Magnetic", "MagneticProximity", "MagneticDistance", "AnimationBrush", "AnimationFillBrush", "CursorSpotlight", "SpotlightRadius", "SpotlightOpacity", "SpotlightBrush", "ForceReducedMotion", "IsReducedMotion", "ReducedMotion", "Éteint", "TransitionMode", "ThemeTransitionDuration", "ThemeWaveDuration", "ThemeWaveOrigin", "ThemeWaveDistortion");
            Ajouter("Generator", "XAML", "C#", "Properties", "Editor");
            // Exemples ajoutés au lot rapport 2026-12-16 : trouvables
            // par la recherche comme les autres cartes.
            Ajouter("RichTextBoxCustom", "SelectedText", "HasSelection", "SelectionIsBold", "SelectionIsItalic", "SelectionIsUnderline", "SelectionIsStrikethrough", "Undo", "Redo", "SelectAll", "FindNext", "FindPrevious", "Uri", "IsTextTruncated");
            Ajouter("ScrollViewerCustom", "CornerRadius", "ScrollBarThumbBrush", "ScrollBarTrackBrush", "ScrollBarHoverBrush", "ScrollBarPressedBrush", "ScrollBarWidth", "ScrollBarCornerRadius", "ScrollBarOpacity", "ShowArrowButtons", "ScrollBarTrackCornerRadius", "ScrollBarArrowBackground", "ScrollBarArrowHoverBackground", "ScrollBarArrowForeground", "WheelScrollEnabled");
            Ajouter("SearchBoxCustom", "SearchDelay", "Watermark", "WatermarkColor", "IconColor", "ClearIconColor", "IconHoverColor", "ClearIconHoverColor", "SearchIconHoverBackground", "ClearIconHoverBackground", "SearchIcon", "ClearIcon", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "SearchIconClicked", "ItemsSource", "DisplayMemberPath", "FilterMode", "MaxSuggestions", "IsDropDownOpen", "MaxDropDownHeight", "SuggestionBackground", "SuggestionForeground", "SelectedSuggestionBackground", "SelectedSuggestionForeground", "DropDownOpened", "DropDownClosed", "SuggestionChosen", "PasteRefused", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "DropdownBackground", "DropdownBorderBrush", "DropdownBorderThickness", "DropdownCornerRadius", "SuggestionHoverBackground", "SuggestionHoverForeground", "ScrollBarThumbBrush", "ScrollBarTrackBrush", "ScrollBarHoverBrush", "ScrollBarPressedBrush", "ScrollBarWidth", "ScrollBarCornerRadius", "ScrollBarOpacity", "ShowArrowButtons", "ScrollBarTrackCornerRadius", "ScrollBarArrowBackground", "ScrollBarArrowHoverBackground", "ScrollBarArrowForeground", "WheelScrollEnabled", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("SegmentedControlCustom", "ItemsSource", "SelectedItem", "SelectedIndex", "DisplayMemberPath", "SelectedBackground", "SelectedForeground", "CornerRadius", "SegmentSpacing", "Orientation", "HoverBackground", "Neon", "SelectionChanged", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "ImageSize", "ImageSpacing", "SegmentedItem", "NeonColor", "NeonRadius", "Items", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("SegmentedControlCustom", "Text", "Image", "IsSelected", "SelectionContainer");
            Ajouter("SliderCustom", "DragCompleted", "Minimum", "Maximum", "TrackBrush", "ThumbBrush", "TrackHeight", "ThumbSize", "TrackCornerRadius", "ThumbCornerRadius", "CornerRadius", "Neon", "NeonColor", "NeonRadius", "ValueTooltip", "ValueTooltipFormat", "ValueTooltipBackground", "ValueTooltipForeground", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("TabControlCustom", "TabPosition", "SelectedTabBackground", "Neon", "TabHeight", "TabBackground", "TabFontWeight", "SelectedTabBorderBrush", "TabSpacing", "TabCornerRadius", "CornerRadius", "SelectedTabForeground", "UnselectedTabBackground", "UnselectedTabForeground", "TabBorderBrush", "ContentBackground", "ContentBorderBrush", "TabPadding", "TabFontSize", "NeonColor", "NeonRadius");
            Ajouter("TagBoxCustom", "TagsChanged", "Tags", "Watermark", "WatermarkColor", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "TagBackground", "TagForeground", "TagCornerRadius", "TagSpacing", "AllowDuplicates", "MaxTags", "TagAdded", "TagRemoved", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "ScrollBarThumbBrush", "ScrollBarTrackBrush", "ScrollBarHoverBrush", "ScrollBarPressedBrush", "ScrollBarWidth", "ScrollBarCornerRadius", "ScrollBarOpacity", "ShowArrowButtons", "ScrollBarTrackCornerRadius", "ScrollBarArrowBackground", "ScrollBarArrowHoverBackground", "ScrollBarArrowForeground", "WheelScrollEnabled", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("TagBoxCustom", "Tag", "Action", "AddedTags", "RemovedTags", "TryAddTag", "RemoveTag");
            Ajouter("Data", "SilentUpdate", "DataHelper");
            Ajouter("Themes", "Light", "Dark", "Green", "Sunset", "Ocean", "Violet", "Sakura", "Crimson", "Neon", "Current", "CurrentName", "Themes", "UnregisterTheme", "Name", "Background", "Surface", "Foreground", "ForegroundSecondary", "Accent", "AccentForeground", "Border", "Error", "Success", "Warning");
            Ajouter("TextBoxCustom", "PasteRefused", "Watermark", "WatermarkColor", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "MaxLength", "ShowClearButton", "ClearIconColor", "ClearIconHoverBackground", "ClearIcon", "ClearIconHoverColor", "InputMask", "IsValid", "ErrorMessage", "ErrorBorderBrush", "ErrorBorderThickness", "ErrorForeground", "ShowErrorMessage", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("TimePickerCustom", "HourStep", "SecondStep", "MinuteStep", "MillisecondStep", "DropDownOpened", "DropDownClosed", "SelectedTime", "TimeFormat", "Watermark", "WatermarkColor", "CornerRadius", "FocusedBorderBrush", "ClockIconColor", "PopupBackground", "IsDropDownOpen", "MinuteStep", "Neon", "NeonColor", "NeonRadius", "TimeChanged", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "PopupForeground", "MillisecondStep", "HoverBackground", "HoverBorderBrush", "ClockButtonHoverBackground", "ButtonCornerRadius", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("ToastCustom", "Type", "Show", "Title", "Message", "IsOpen", "Duration", "ShowProgressBar", "Position", "ShowCloseButton", "TitleForeground", "MessageForeground", "CornerRadius", "Neon", "ProgressBarBrush", "ProgressBarHeight", "Click", "Closed", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "ProgressTrackBrush", "ProgressBarCornerRadius", "Host", "NeonColor", "NeonRadius", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("ToastCustom", "Opened", "Click", "Closed");
            Ajouter("ToggleSwitchCustom", "IsChecked", "InvertOnOff", "OnBrush", "OffBrush", "ThumbBrush", "OnTrackImage", "OffTrackImage", "OnThumbImage", "OffThumbImage", "OnContent", "OffContent", "Neon", "NeonColor", "NeonRadius", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("MessageBoxCustom", "MessageBoxCustom", "Show", "ShowModal", "MessageText", "Buttons", "MessageIcon", "DefaultResult", "Options", "Result", "MessageBackground", "MessageForeground", "ButtonBackground", "ButtonForeground", "ButtonBorderBrush", "UiLanguage", "RetryCancel", "AbortRetryIgnore", "CancelTryContinue");
            Ajouter("MessageBoxCustom", "Result", "UiLanguage");
            // IMPL-VALIDATION début
            foreach (string controleValidation in new[]
            {
                "TextBoxCustom", "PasswordBoxCustom", "PasswordRevealCustom", "NumericUpDownCustom",
                "ComboBoxCustom", "DatePickerCustom", "TimePickerCustom", "AutoCompleteBoxCustom",
                "SearchBoxCustom", "FilePickerCustom", "TagBoxCustom"
            })
            {
                foreach (string proprieteValidation in new[]
                {
                    "ValidationState", "ValidationMessage", "EffectiveValidationState",
                    "ValidationMessagePosition", "ValidationMessageLines", "ValidationErrorBrush",
                    "ValidationSuccessBrush", "ValidationMessageForeground", "ShowValidationIcon", "ShowNormalValidationMessage"
                })
                    if (dejaVus.Add((controleValidation, proprieteValidation)))
                        index.Add(new EntreeRecherche(controleValidation, proprieteValidation));
            }
            // IMPL-VALIDATION fin
            return index;
        }

        private readonly List<EntreeRecherche> _indexRecherche = ConstruireIndexRecherche();
        private List<EntreeRecherche> _suggestionsCourantes = new();

        private readonly Dictionary<string, UIElement> _pages = new();
        private string _pageCourante = "Home";

        // v54 (V15) : initialisations différées. Le XAML est inchangé
        // (les 43 pages sont toujours instanciées par le BAML au
        // démarrage), mais la préparation propre à chaque page —
        // ItemsSource des démos, images, câblages des playgrounds,
        // blocs de code — n'est faite qu'à sa première visite
        // (InitialiserPageSiPremiereVisite / RemplirCodesCopierColler),
        // juste avant que ShowPage l'affiche. L'état initial vu par
        // l'utilisateur est le même qu'avant ; seul le moment change.
        private readonly HashSet<string> _pagesInitialisees = new();
        private readonly HashSet<string> _codesRemplisParPage = new();

        // Clés stables des choix courants (v52) : les affichages
        // français se reconstruisent sans perdre la sélection.
        private string _filtreTachesCle = "All";
        private string _vueCle = "Day";
        private string _tailleCle = "M";
        private string _themeApercuCle = "Light";
        private string? _choixVille;
        private string? _choixVilles;
        private string? _choixLangage;
        // v56 : compteurs des démos (DragCompleted, SilentUpdate,
        // ColorConfirmed, journaux DropDown, TagsChanged).
        private int _sliderDragPas;
        private int _silencieuxCompteur;
        private int _colorConfirmeCompteur;
        private string _colorConfirmeDernier = string.Empty;
        private int _colorJournalOuvertures;
        private int _colorJournalFermetures;
        private string _colorJournalDernier = string.Empty;
        private int _autoJournalOuvertures;
        private int _autoJournalFermetures;
        private string _autoJournalDernier = string.Empty;
        private int _searchJournalOuvertures;
        private int _searchJournalFermetures;
        private string _searchJournalDernier = string.Empty;
        private int _timeJournalOuvertures;
        private int _timeJournalFermetures;
        private string _timeJournalDernier = string.Empty;

        private readonly List<string> _documents = new()
        {
            "Rapport.docx", "Budget.xlsx", "Photo.png", "Contrat.pdf",
            "Notes.txt", "Presentation.pptx", "Facture.pdf", "CV.docx",
            "Code source.zip", "Manuel.pdf", "Liste.csv", "Dessin.svg"
        };

        // Tâches du cas d'utilisation « Filtre de liste » du
        // SegmentedControlCustom : Nom + Statut
        // ("Active" or "Archived").
        private readonly List<Tache> _taches = new()
        {
            new("Prepare the presentation", "Active"),
            new("Fix the Slider bug", "Active"),
            new("Reread the README", "Active"),
            new("Update the showcase", "Active"),
            new("Export the PDF report", "Archived"),
            new("Clean the Images folder", "Archived"),
        };
        // AutoCompleteBoxCustom : les listes des exemples.
        private readonly string[] _villes =
        {
            "Montréal", "Québec", "Laval", "Gatineau", "Longueuil", "Sherbrooke",
            "Saguenay", "Lévis", "Trois-Rivières", "Terrebonne", "Paris", "Lyon", "Marseille"
        };

        private readonly string[] _langages =
        {
            "C#", "C++", "Java", "JavaScript", "Python", "TypeScript", "Kotlin", "Swift", "Go", "Rust"
        };

        public MainWindow()
        {
            InitializeComponent();
            InitialiserMsgTheme(); // IMPL-MSGTHEME : journal + veto ThemeChanging (nouveau v61)


            // Une page dont le nom contient un espace n'a pas le même x:Name
            // (un x:Name ne peut pas contenir d'espace) : on mappe ici.
            var nomsPages = new Dictionary<string, string> { ["Rounded corners"] = "RoundedCorners" };
            foreach (string nom in _navItems)
            {
                string nomPage = nomsPages.TryGetValue(nom, out string? p) ? p : nom;
                if (FindName("page_" + nomPage) is UIElement page) _pages[nom] = page;
            }

            // Barre latérale en sections (v49) : une liste par section,
            // chaque section dans un ExpanderCustom déplié par défaut
            // (v54, lot I). Aucun câblage d'expandeur ici : l'état
            // déplié est lu au filtrage et à la navigation
            // (NavSearch_TextChanged / SynchroNavGen).
            // Navigation (v52) : les listes affichent le nom français
            // (DisplayMemberPath "Nom"), la sélection donne la clé stable.
            navControles.DisplayMemberPath = "Nom";
            navSystemes.DisplayMemberPath = "Nom";
            navPartages.DisplayMemberPath = "Nom";
            navGenerateur.DisplayMemberPath = "Nom";
            ReconstruireNav();
            // v58 : retour de survol sur le bouton Accueil (il n'en
            // avait aucun) — branché en code, champs gardés (leçon v52).
            navAccueil.MouseEnter += NavAccueil_MouseEnter;
            navAccueil.MouseLeave += NavAccueil_MouseLeave;
            navControles.SelectionChanged += NavSection_SelectionChanged;
            navSystemes.SelectionChanged += NavSection_SelectionChanged;
            navPartages.SelectionChanged += NavSection_SelectionChanged;
            navGenerateur.SelectionChanged += NavSection_SelectionChanged;
            navSearch.TextChanged += NavSearch_TextChanged;
            // Suivi DataChanged (carte « Réagir à un changement » de la
            // page Data) : branché dès le démarrage, comme avant. Le
            // reste de l'ancienne InitialiserPagesPartagees est différé
            // à la première visite de chaque page partagée (v54, V15).
            DataHelper.DataChanged += SuiviDataChanged;

            // Recherche poussée (v37) : clavier + suggestions.
            navSearch.KeyDown += NavSearch_KeyDown;
            // Suggestions : navigation au CLIC seulement (et Entrée).
            // SelectionChanged ne navigue plus : flèche bas ou
            // reconstruction de la liste ne doit jamais ouvrir une
            // page tout seul pendant la frappe (Samuel, 2026-12-16).
            lstSuggestions.MouseLeftButtonUp += Suggestions_Click;
            lstSuggestions.KeyDown += Suggestions_KeyDown;
            // Clic ailleurs que sur la recherche / les suggestions : on ferme
            // la Popup (StaysOpen="True", on la gère nous-mêmes, sinon un clic
            // sur une suggestion fermerait la Popup avant le SelectionChanged).
            PreviewMouseLeftButtonDown += (s, e) =>
            {
                if (popupSuggestions.IsOpen && !navSearch.IsMouseOver && !lstSuggestions.IsMouseOver)
                    popupSuggestions.IsOpen = false;
            };

            // v54 (V15) : les ItemsSource des démos (ComboBox,
            // AutoCompleteBox, SegmentedControl), la palette du
            // ColorPicker et les images des exemples sont posés à la
            // première visite de leur page
            // (InitialiserPageSiPremiereVisite), pas au démarrage : ces
            // pages sont cachées, leur préparation n'a pas à ralentir
            // l'ouverture de la fenêtre.

            // Recherche fonctionnelle : la barre filtre la liste en direct.
            searchDemo.TextChanged += SearchDemo_TextChanged;
            searchDemo.Search += SearchDemo_Search;
            // lstResultats / lstResultatsAuto / searchAuto* : ItemsSource
            // posés à la première visite de la page SearchBoxCustom
            // (v54, V15).

            // DatePicker : IsDropDownOpen se change en code (ouvre / ferme).
            btnDateOpenDemo.Click += (s, e) => dateOpenDemo.IsDropDownOpen = !dateOpenDemo.IsDropDownOpen;
            // TimePicker : IsDropDownOpen se change en code (ouvre / ferme).
            btnTimeOpenDemo.Click += (s, e) => timeOpenDemo.IsDropDownOpen = !timeOpenDemo.IsDropDownOpen;

            // Blocs de code (v54, V15) : remplis page par page, à la
            // première visite de chaque page (RemplirCodesCopierColler,
            // appelé par ShowPage et ActualiserTextesDynamiques) — plus
            // de remplissage des 70 blocs au démarrage.
            // Thèmes : Clair, Sombre, Vert et Coucher de soleil sont
            // fournis par ThemeManager (v53) ; le thème Sombre est
            // appliqué au démarrage pour que la zone de démo de la
            // page Thèmes soit habillée tout de suite.
            ThemeManager.ApplyTheme("Dark");
            ActualiserThemeActuel();
            string runtimeDetecte =
                System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription;
            if (txtDotNetVitrine != null)
                txtDotNetVitrine.Text = "Cette vitrine roule sur : "
                    + runtimeDetecte
                    + " (Environment.Version = " + Environment.Version + ").";
            // Badge toujours visible (v0.2.6, rapport Samuel :
            // indice visuel du .NET reellement en cours).
            if (txtRuntimeSidebar != null)
                txtRuntimeSidebar.Text = "Runtime détecté : " + runtimeDetecte;
            AppliquerItemHoverNav();
            // Sélecteur de thème (v52) : les noms affichés sont en
            // français, la sélection reste la clé du registre (Light...).
            // Branché en code sur SelectionChanged (v54 : l'événement
            // existe maintenant sur ComboBoxCustom).
            ReconstruireThemesCombo();
            themeCombo.SelectionChanged += (s, e) => AppliquerThemeChoisi();
            // Le dropdown suit ThemeManager.Current, peu importe qui
            // a bascule (boutons des pages Themes/Animations, veto,
            // retrait du theme actif...) : ThemeChanged part apres
            // l'installation, Current/CurrentName sont deja a jour.
            ThemeManager.ThemeChanged += (s, e) =>
            {
                ReconstruireThemesCombo();
                ApresChangementTheme();
            };
            // Textes posés en C# (v59) : posés une fois au démarrage
            // (la vitrine est française seulement, plus de bascule).
            ActualiserTextesDynamiques();
            // La date choisie (v52) : branchée en code sur
            // SelectedDateChanged (v54 : l'événement existe maintenant
            // sur DatePickerCustom).
            dateSelectedDemo.SelectedDateChanged += (s, e) => ActualiserDateChoisie();
            ShowPage("Home");
        }


        // Code à copier-coller : pour chaque contrôle, le XAML complet avec
        // TOUTES ses propriétés (valeurs d'exemple = les défauts, sauf quand
        // la valeur montre mieux la propriété). Le texte est posé ici (en
        // C#) pour éviter d'échapper les < > " dans le XAML.
        // Code à copier-coller : pour chaque contrôle, le XAML complet avec
        // TOUTES ses propriétés (valeurs d'exemple = les défauts, sauf quand
        // la valeur montre mieux la propriété), sans commentaires, PLUS le
        // code C# qui montre comment interagir (créer le contrôle, poser
        // les propriétés clés, brancher l'événement principal). Le texte
        // est posé ici (en C#) pour éviter d'échapper les < > " dans le XAML.
        private void RemplirCodesCopierColler(string page)
        {
            // v54 (V15) : on ne remplit que la page demandée, et une
            // seule fois (v59 : les blocs sont des chaînes françaises
            // en dur, ils ne changent plus) : les pages cachées ne
            // paient pas pour des blocs invisibles. ShowPage et
            // ActualiserTextesDynamiques appellent ceci pour la page
            // affichée, donc le bloc vu est toujours rempli.
            if (!_codesRemplisParPage.Add(page))
                return;
            switch (page)
            {
                case "ButtonCustom":
                    code_ButtonCustom.Text = "<ButtonCustom Content=\"Valider\" Width=\"140\" Height=\"42\" CornerRadius=\"15\"\n                     HoverBackground=\"DarkBlue\" PressedBackground=\"DarkRed\"\n                     Icon=\"Images/loupe.png\" IconWidth=\"20\" IconSpacing=\"8\" IconPosition=\"Right\"\n                     IconColor=\"Red\" IsLoading=\"False\" IsSelected=\"False\" SelectedBackground=\"#FF7F0799\" SelectedForeground=\"White\" SelectedBorderBrush=\"#FF42A227\" LoadingColor=\"Red\"\n                     BadgeText=\"3\" BadgePosition=\"TopRight\" BadgeBackground=\"#FFE53935\" BadgeForeground=\"White\"\n                     BadgeBorderBrush=\"White\" BadgeBorderThickness=\"2\"\n                     Neon=\"True\" NeonColor=\"Cyan\" NeonRadius=\"20\" />";
                    codeCS_ButtonCustom.Text = "var btn = new ButtonCustom();\nbtn.Content = \"Valider\";\nbtn.Width = 140;\nbtn.Height = 42;\nbtn.CornerRadius = new CornerRadius(15);\nbtn.IsLoading = true; // l'arc tourne, le clic est ignoré\nbtn.Click += (s, e) => ValiderFormulaire(); btn.IsSelected = true; // chip actif (cyan par défaut) — le code décide, le bouton ne bascule pas tout seul\nbtn.SelectedBackground = Brushes.DarkViolet; // couleurs du chip actif\nbool tenu = btn.IsPressedHeld; // vrai tant que le clic est tenu (lecture seule)";
                    break;
                case "CheckBoxCustom":
                    code_CheckBoxCustom.Text = "<CheckBoxCustom Content=\"Se souvenir de moi\" IsChecked=\"True\" CheckColor=\"Black\"\n                       BoxSize=\"14\" BoxSpacing=\"5\" BorderHover=\"#FF2997DE\" HoverBackground=\"Orange\" CornerRadius=\"0\"\n                       BadgeText=\"3\" BadgePosition=\"TopRight\" BadgeBackground=\"#FFE53935\" BadgeForeground=\"White\"\n                       Neon=\"True\" NeonColor=\"Cyan\" NeonRadius=\"20\" />";
                    codeCS_CheckBoxCustom.Text = "var cb = new CheckBoxCustom();\ncb.Content = \"Se souvenir de moi\";\ncb.IsChecked = true;\ncb.CheckColor = Brushes.Black;\ncb.Checked += (s, e) => ActiverOption();\ncb.Unchecked += (s, e) => DesactiverOption();";
                    break;
                case "ToggleSwitchCustom":
                    code_ToggleSwitchCustom.Text = "<ToggleSwitchCustom IsChecked=\"True\" InvertOnOff=\"True\" OnBrush=\"#FF00D1FF\" OffBrush=\"#FF555555\"\n                           ThumbBrush=\"White\" OnTrackImage=\"Images/nuit.png\" OffTrackImage=\"Images/jour.png\"\n                           OnThumbImage=\"Images/lune.png\" OffThumbImage=\"Images/soleil.png\"\n                           OnContent=\"Activé\" OffContent=\"Désactivé\"\n                           BadgeText=\"3\" BadgePosition=\"TopRight\" BadgeBackground=\"#FFE53935\" BadgeForeground=\"White\"\n                           Neon=\"True\" NeonColor=\"Cyan\" NeonRadius=\"20\" />";
                    codeCS_ToggleSwitchCustom.Text = "var bascule = new ToggleSwitchCustom();\nbascule.IsChecked = true;\nbascule.OnContent = \"Activé\";\nbascule.OffContent = \"Désactivé\";\nbascule.Checked += (s, e) => ActiverMode();\nbascule.Unchecked += (s, e) => DesactiverMode();";
                    break;
                case "CardCustom":
                    code_CardCustom.Text = "<CardCustom Title=\"Paramètres\" TitleForeground=\"Black\" TitleFontSize=\"14\"\n                   TitleFontWeight=\"SemiBold\" CornerRadius=\"0\" HeaderBackground=\"#FF00D1FF\"\n                   BadgeText=\"3\" BadgePosition=\"TopRight\" BadgeBackground=\"#FFE53935\" BadgeForeground=\"White\"\n                   Neon=\"True\" NeonColor=\"Cyan\" NeonRadius=\"20\" Width=\"320\">\n    <TextBlock Text=\"Contenu de la carte...\" />\n</CardCustom>";
                    code_CardContent.Text = "<CardCustom Title=\"Actions\" CornerRadius=\"10\" Width=\"320\">\n    <StackPanel>\n        <TextBlock Text=\"Veux-tu vraiment supprimer ce document ?\" TextWrapping=\"Wrap\" Margin=\"0,0,0,10\" />\n        <ButtonCustom Content=\"Supprimer\" Width=\"120\" Height=\"36\" FontSize=\"14\" PressedBackground=\"DarkRed\" />\n    </StackPanel>\n</CardCustom>\n// Content = un seul enfant direct entre les balises :\n// mets un StackPanel ou un Grid, puis tes contrôles dedans.\n// En C# : maCarte.Content = monPanneau;";
                    codeCS_CardCustom.Text = "var carte = new CardCustom();\ncarte.Title = \"Paramètres\";\ncarte.Width = 320;\ncarte.Content = new TextBlock { Text = \"Contenu de la carte...\" };";
                    break;
                case "SliderCustom":
                    code_SliderCustom.Text = @"<SliderCustom Value=""30"" Minimum=""0"" Maximum=""100"" TrackBrush=""#FF555555""
                     ThumbBrush=""#FF00D1FF"" TrackHeight=""6"" ThumbSize=""18""
                     TrackCornerRadius=""1000"" ThumbCornerRadius=""1000"" CornerRadius=""6""
                     ValueTooltip=""True"" ValueTooltipFormat=""0.##"" ValueTooltipBackground=""#FF333333"" ValueTooltipForeground=""White""
                     BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                     Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"" IsMoveToPointEnabled=""True"" DragCompleted=""MonSlider_DragCompleted"" />";
                    codeCS_SliderCustom.Text = "var curseur = new SliderCustom();\ncurseur.Minimum = 0;\ncurseur.Maximum = 100;\ncurseur.Value = 30;\ncurseur.ValueChanged += (s, e) => AfficherValeur(e.NewValue); curseur.DragCompleted += (s, e) => Sauvegarder(curseur.Value); // une fois, au relâchement (e.Canceled = annulé)\nslider.CornerRadius = new CornerRadius(6); // piste + pastille (v58) ; null = réglages fins\n";
                    break;
                case "ListBoxCustom":
                    code_ListBoxCustom.Text = "<ListBoxCustom Width=\"320\" Height=\"140\" CornerRadius=\"10\" ItemCornerRadius=\"8\"\n                      SelectedItemBackground=\"#FF00D1FF\" SelectedItemForeground=\"Black\"\n                      SelectedItemBorderBrush=\"#FF00D1FF\" SelectedItem=\"Code\" ItemBadgeTextPath=\"TexteBadge\" ItemHoverBackground=\"#FFBBDEFB\" EmptyText=\"Aucun élément\" EmptyContent=\"Rien ici pour l'instant\"\n                      ScrollBarThumbBrush=\"#FFC8C8C8\" ScrollBarTrackBrush=\"#FFF0F0F0\"\n                      ScrollBarHoverBrush=\"#FFA8A8A8\" ScrollBarPressedBrush=\"#FF808080\"\n                      ScrollBarWidth=\"12\" ScrollBarCornerRadius=\"6\"\n                      ScrollBarOpacity=\"1\" ShowArrowButtons=\"False\"\n                      ScrollBarTrackCornerRadius=\"6\" ScrollBarArrowBackground=\"Transparent\" ScrollBarArrowHoverBackground=\"#FFA8A8A8\" ScrollBarArrowForeground=\"#FFC8C8C8\" WheelScrollEnabled=\"True\"\n                      BadgeText=\"3\" BadgePosition=\"TopRight\" BadgeBackground=\"#FFE53935\" BadgeForeground=\"White\">\n    <ListBoxItem>Documents</ListBoxItem>\n    <ListBoxItem>Images</ListBoxItem>\n    <ListBoxItem>Code</ListBoxItem>\n    <ListBoxCustom.EmptyContentTemplate>\n        <DataTemplate><TextBlock Text=\"{Binding}\" FontStyle=\"Italic\" /></DataTemplate>\n    </ListBoxCustom.EmptyContentTemplate>\n</ListBoxCustom>";
                    codeCS_ListBoxCustom.Text = @"var liste = new ListBoxCustom();
liste.ItemsSource = new[] { ""Documents"", ""Images"", ""Code"" };
liste.SelectedItem = ""Code"";
liste.ItemBadgeTextPath = ""TexteBadge""; // pastille par ligne (v56)
liste.ItemHoverBackground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(""#FFBBDEFB"")); // survol visible (v58)
liste.SelectionChanged += (s, e) => AfficherChoix(liste.SelectedItem);";
                    break;
                case "TextBoxCustom":
                    code_TextBoxCustom.Text = @"<TextBoxCustom Text=""Bonjour"" Watermark=""Tape ton nom..."" WatermarkColor=""#FF808080""
                      CornerRadius=""10"" FocusedBorderBrush=""DarkBlue"" MaxLength=""0""
                      Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                      ShowClearButton=""True"" ClearIcon=""Images/x.png"" ClearIconColor=""Black""
                      ClearIconHoverColor=""Red"" ClearIconHoverBackground=""#FFEEEEEE""
                      InputMask=""\d{3}-\d{3}-\d{4}"" ErrorMessage=""Format : 514-555-1234""
                      ErrorBorderBrush=""Red"" ErrorBorderThickness=""3"" ErrorForeground=""Red"" ShowErrorMessage=""True""
                      BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White"" PasteRefused=""Champ_PasteRefused""
                      ValidationState=""Error"" ValidationMessage=""Ce champ est requis"" ValidationMessagePosition=""Below""
                      ValidationErrorBrush=""#FFE53935"" ValidationSuccessBrush=""#FF43A047"" ValidationMessageForeground=""#FFE53935"" ShowValidationIcon=""True"" />";
                    codeCS_TextBoxCustom.Text = @"var champ = new TextBoxCustom();
champ.Text = ""Bonjour"";
champ.Watermark = ""Tape ton nom..."";
champ.InputMask = @""\d{3}-\d{3}-\d{4}"";
champ.TextChanged += (s, e) => VerifierChamp(champ.IsValid);
champ.PasteRefused += (s, e) => AvertirCollageRefuse(e); // collage refusé en entier par un plafond
champ.ValidationState = ValidationState.Error; // null = validation éteinte, aucun espace réservé
champ.ValidationMessage = ""Ce champ est requis""; // espace alloué dès que l'état n'est plus null, aucun saut de layout";
                    break;
                case "PasswordBoxCustom":
                    code_PasswordBoxCustom.Text = "<PasswordBoxCustom PasswordChanged=\"MotDePasse_PasswordChanged\" PasswordChar=\"•\" PasswordChanged=\"MotDePasse_PasswordChanged\" MaxLength=\"0\"\n                          Watermark=\"Mot de passe\" WatermarkColor=\"#FF808080\"\n                          CornerRadius=\"10\" FocusedBorderBrush=\"DarkBlue\"\n                          CustomRegex=\"(?=.*[A-Z])(?=.*\\d).{10,}\"\n                          BadgeText=\"3\" BadgePosition=\"TopRight\" BadgeBackground=\"#FFE53935\" BadgeForeground=\"White\"\n                          Neon=\"True\" NeonColor=\"Cyan\" NeonRadius=\"20\" />";
                    codeCS_PasswordBoxCustom.Text = "var mdp = new PasswordBoxCustom();\nmdp.Password = \"secret\";\nmdp.PasswordChar = '•';\nmdp.MaxLength = 0; // 0 = pas de limite\nmdp.CustomRegex = \"(?=.*[A-Z])(?=.*\\\\d).{10,}\";\nbool valide = mdp.IsValid; // le mot de passe matche ton regex ?\nbool regexOk = mdp.IsRegexValid; // ton regex est légit ?\nstring? erreur = mdp.RegexError; // pourquoi il ne l'est pas\nmdp.PasswordChanged += (s, e) => VerifierMotDePasse(mdp.Password);\nSeConnecter(mdp.Password); // le mot de passe se lit en code\nusing var securise = mdp.SecurePassword; // copie défensive, à toi de la disposer\nmdp.Clear(); // vide le champ";
                    break;
                case "PasswordRevealCustom":
                    code_PasswordRevealCustom.Text = "<PasswordRevealCustom IsPasswordRevealed=\"False\" PasswordChanged=\"MotDePasse_PasswordChanged\" IsPasswordRevealedChanged=\"Oeil_IsPasswordRevealedChanged\" IsPasswordRevealed=\"False\" PasswordChanged=\"MotDePasse_PasswordChanged\" IsPasswordRevealedChanged=\"Oeil_IsPasswordRevealedChanged\" PasswordChar=\"•\"\n                             MaxLength=\"0\" RevealImage=\"Images/oeil-ouvert.png\"\n                             HideImage=\"Images/oeil-ferme.png\" EyeColor=\"Black\"\n                             EyeHoverColor=\"Orange\" EyeWidth=\"45\" Watermark=\"Mot de passe\"\n                             WatermarkColor=\"#FF808080\" CornerRadius=\"10\" RevealOnHover=\"True\"\n                             FocusedBorderBrush=\"DarkBlue\" ShowPasswordStrength=\"True\"\n                             MinimumStrength=\"Good\" CustomRegex=\"(?=.*[A-Z])(?=.*\\d).{10,}\"\n                             BadgeText=\"3\" BadgePosition=\"TopRight\" BadgeBackground=\"#FFE53935\" BadgeForeground=\"White\"\n                             Neon=\"True\" NeonColor=\"Cyan\" NeonRadius=\"20\" />";
                    codeCS_PasswordRevealCustom.Text = "var mdp = new PasswordRevealCustom();\nmdp.Password = \"secret\";\nmdp.IsPasswordRevealed = false;\nmdp.ShowPasswordStrength = true;\nPasswordStrength force = mdp.Strength; // Weak, Fair, Good ou Strong\n// La force est lisible même si la barre est cachée (ShowPasswordStrength = faux) :\nif (mdp.Strength >= PasswordStrength.Strong) { /* mot de passe accepté */ }\nmdp.MinimumStrength = PasswordStrength.Good;\nbool assezFort = mdp.IsStrongEnough; // la force atteint le niveau exigé ?\nmdp.CustomRegex = \"(?=.*[A-Z])(?=.*\\\\d).{10,}\";\nbool valide = mdp.IsValid; // le mot de passe matche ton regex ?\nbool regexOk = mdp.IsRegexValid; // ton regex est légit ?\nstring? erreur = mdp.RegexError; // pourquoi il ne l'est pas\nmdp.PasswordChanged += (s, e) => VerifierMotDePasse(mdp.Password);\nusing var securise = mdp.SecurePassword; // copie défensive, à toi de la disposer\nmdp.Clear(); // vide les deux champs internes";
                    break;
                case "SearchBoxCustom":
                    code_SearchBoxCustom.Text = "<SearchBoxCustom Text=\"\" Watermark=\"Rechercher...\" WatermarkColor=\"#FF808080\"\n                        IconColor=\"Black\" IconHoverColor=\"DarkBlue\" ClearIconColor=\"Red\"\n                        ClearIconHoverColor=\"DarkRed\" SearchIconHoverBackground=\"LightBlue\"\n                        ClearIconHoverBackground=\"LightCoral\" SearchIcon=\"Images/loupe.png\"\n                        ClearIcon=\"Images/x.png\" CornerRadius=\"10\" FocusedBorderBrush=\"DarkBlue\"\n                        Neon=\"True\" NeonColor=\"Cyan\" NeonRadius=\"20\"\n                        ItemsSource=\"{Binding Documents}\" DisplayMemberPath=\"Nom\" FilterMode=\"Contains\"\n                        MaxSuggestions=\"5\" MaxDropDownHeight=\"200\" IsDropDownOpen=\"False\"\n                        SuggestionBackground=\"White\" SuggestionForeground=\"Black\"\n                        SelectedSuggestionBackground=\"#FF00D1FF\" SelectedSuggestionForeground=\"Black\"\n                        DropdownBackground=\"LightYellow\" DropdownBorderBrush=\"Red\"\n                        DropdownBorderThickness=\"3\" DropdownCornerRadius=\"0\"\n                        SuggestionHoverBackground=\"Orange\" SuggestionHoverForeground=\"DarkRed\"\n                        ScrollBarThumbBrush=\"#FFC8C8C8\" ScrollBarTrackBrush=\"#FFF0F0F0\" ScrollBarHoverBrush=\"#FFA8A8A8\" ScrollBarPressedBrush=\"#FF808080\"\n                        ScrollBarWidth=\"12\" ScrollBarCornerRadius=\"6\" ScrollBarOpacity=\"1\" ShowArrowButtons=\"False\"\n                        ScrollBarTrackCornerRadius=\"6\" ScrollBarArrowBackground=\"Transparent\" ScrollBarArrowHoverBackground=\"#FFA8A8A8\" ScrollBarArrowForeground=\"#FFC8C8C8\" WheelScrollEnabled=\"True\"\n                        BadgeText=\"3\" BadgePosition=\"TopRight\" BadgeBackground=\"#FFE53935\" BadgeForeground=\"White\"\n                        Search=\"Recherche_Search\" SearchIconClicked=\"Recherche_SearchIconClicked\"\n                        SearchDelay=\"300\" SuggestionChosen=\"Recherche_SuggestionChosen\" DropDownOpened=\"Recherche_DropDownOpened\" DropDownClosed=\"Recherche_DropDownClosed\" PasteRefused=\"Recherche_PasteRefused\" />";
                    codeCS_SearchBoxCustom.Text = "var recherche = new SearchBoxCustom();\nrecherche.Watermark = \"Rechercher...\";\nrecherche.ItemsSource = new[] { \"Rapport.docx\", \"Budget.xlsx\" };\nrecherche.Search += (s, e) => LancerRecherche(recherche.Text);\nrecherche.SearchIconClicked += (s, e) => LancerRecherche(recherche.Text);\nrecherche.SuggestionChosen += (s, e) => LancerRecherche(e.Suggestion?.ToString() ?? \"\");\nrecherche.DropDownOpened += (s, e) => Journal(\"\"); // liste ouverte\nrecherche.DropDownClosed += (s, e) => ValiderRecherche(recherche.Text); // valider à la fermeture\nrecherche.PasteRefused += (s, e) => AvertirCollageRefuse(e); // collage refusé en entier par un plafond";
                    break;
                case "NumericUpDownCustom":
                    code_NumericUpDownCustom.Text = @"<NumericUpDownCustom Value=""{Binding Quantite}"" Minimum=""0"" Maximum=""100"" Increment=""1"" Format=""C2""
                            Symbols=""PlusMinus"" ShowUpDownButtons=""True"" IsMouseWheelEnabled=""True""
                            ShowButtonsOnHover=""False""
                            CornerRadius=""10"" FocusedBorderBrush=""DarkBlue""
                            Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                            Prefix=""$"" Suffix=""kg""
                            BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                            ValueChanged=""MonNombre_ValueChanged"" />";
                    codeCS_NumericUpDownCustom.Text = "var nombre = new NumericUpDownCustom();\nnombre.Minimum = 0;\nnombre.Maximum = 100;\nnombre.Value = 5;\nnombre.Increment = 1;\nnombre.Format = \"C2\"; // prix : 5,00 $\nnombre.ValueChanged += (s, e) => AfficherValeur(e.NewValue);\ndouble valeur = nombre.Value; // à lire quand on valide // Value est TwoWay par défaut : Value=\"{Binding Quantite}\" suffit, sans Mode=TwoWay";
                    break;
                case "ComboBoxCustom":
                    code_ComboBoxCustom.Text = "<ComboBoxCustom ItemsSource=\"{Binding Categories}\" SelectedItem=\"{Binding CategorieChoisie}\" SelectedIndex=\"{Binding GenreIndex}\"\n                       SelectedValue=\"{Binding GenreId}\" SelectedValuePath=\"Id\" Text=\"{Binding TexteCombo}\"\n                       DisplayMemberPath=\"Nom\" Watermark=\"Choisir...\" WatermarkColor=\"#FF808080\"\n                       MaxDropDownHeight=\"200\" IsDropDownOpen=\"False\" IsEditable=\"True\"\n                       SelectedItemBackground=\"#FF00D1FF\" SelectionChanged=\"MonChoix_SelectionChanged\" SelectedItemForeground=\"Black\"\n                       SelectedItemBorderBrush=\"#FF00D1FF\" CornerRadius=\"10\"\n                       FocusedBorderBrush=\"DarkBlue\" Neon=\"True\" NeonColor=\"Cyan\" NeonRadius=\"20\"\n                       ScrollBarThumbBrush=\"#FFC8C8C8\" ScrollBarTrackBrush=\"#FFF0F0F0\"\n                       ScrollBarHoverBrush=\"#FFA8A8A8\" ScrollBarPressedBrush=\"#FF808080\"\n                       ScrollBarWidth=\"12\" ScrollBarCornerRadius=\"6\"\n                       ScrollBarOpacity=\"1\" ShowArrowButtons=\"False\"\n                       ScrollBarTrackCornerRadius=\"6\" ScrollBarArrowBackground=\"Transparent\" ScrollBarArrowHoverBackground=\"#FFA8A8A8\" ScrollBarArrowForeground=\"#FFC8C8C8\" WheelScrollEnabled=\"True\" ExposeItemsToAutomationWhenClosed=\"True\"\n                       BadgeText=\"3\" BadgePosition=\"TopRight\" BadgeBackground=\"#FFE53935\" BadgeForeground=\"White\" PasteRefused=\"MonChoix_PasteRefused\" />";
                    codeCS_ComboBoxCustom.Text = @"var combo = new ComboBoxCustom();
combo.ItemsSource = new[] { ""Documents"", ""Images"", ""Code"" };
combo.SelectedItem = ""Code"";
combo.SelectedIndex = 0; // ou combo.SelectedValue = 20 avec SelectedValuePath = ""Id"" (v56)
combo.Text = ""Images""; // texte bindable (v58) : éditable = frappe, sinon choix par texte
combo.SelectionChanged += (s, e) => AfficherChoix(combo.SelectedItem);
combo.PasteRefused += (s, e) => AvertirCollageRefuse(e); // collage refusé en entier par un plafond
combo.ExposeItemsToAutomationWhenClosed = false; // grosse liste : aucun item exposé UIA liste fermée (défaut vrai)";
                    break;
                case "RadioButtonCustom":
                    code_RadioButtonCustom.Text = @"<RadioButtonCustom Content=""Petit"" GroupName=""Taille"" IsChecked=""True""
                           CheckColor=""Black"" BoxSize=""16"" BoxSpacing=""5"" BorderHover=""#FF2997DE"" HoverBackground=""LightSkyBlue""
                           BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                           Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"" />";
                    codeCS_RadioButtonCustom.Text = "var radio = new RadioButtonCustom();\nradio.Content = \"Petit\";\nradio.GroupName = \"Taille\";\nradio.IsChecked = true;\nradio.Checked += (s, e) => ChoisirTaille(\"Petit\");";
                    break;
                case "ProgressBarCustom":
                    code_ProgressBarCustom.Text = @"<ProgressBarCustom Value=""42"" Minimum=""0"" Maximum=""100""
                          TrackBrush=""#FF555555"" FillBrush=""#FF00D1FF"" CornerRadius=""6""
                          ShowPercentage=""True"" PercentageForeground=""Black"" BarHeight=""18""
                          BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                          Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"" IsIndeterminate=""False"" ValueChanged=""Barre_ValueChanged"" />";
                    codeCS_ProgressBarCustom.Text = @"var barre = new ProgressBarCustom();
barre.Minimum = 0;
barre.Maximum = 100;
barre.Value = 42;
barre.ShowPercentage = true;
barre.IsIndeterminate = true; // chargement sans % : un bloc glisse en boucle (v56)
barre.ValueChanged += (s, e) => AfficherValeur(e.NewValue);";
                    break;
                case "CircularProgressBarCustom":
                    code_CircularProgressBarCustom.Text = @"<CircularProgressBarCustom Value=""42"" Minimum=""0"" Maximum=""100""
                          TrackBrush=""#FF555555"" FillBrush=""#FF00D1FF""
                          RingThickness=""8"" StartAngle=""-90""
                          ShowPercentage=""True"" PercentageForeground=""Black""
                          IsIndeterminate=""False""
                          BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                          Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"" ValueChanged=""Anneau_ValueChanged"" />";
                    codeCS_CircularProgressBarCustom.Text = @"var anneau = new CircularProgressBarCustom();
anneau.Minimum = 0;
anneau.Maximum = 100;
anneau.Value = 42;
anneau.IsIndeterminate = true;
anneau.ValueChanged += (s, e) => AfficherValeur(e.NewValue); // arc qui tourne, sans %";
                    break;
                case "DatePickerCustom":
                    code_DatePickerCustom.Text = "<DatePickerCustom SelectedDate=\"2026-12-25\" DisplayDate=\"2026-12-01\" DateFormat=\"dd/MM/yyyy\"\n                         Watermark=\"Choisir une date...\" WatermarkColor=\"#FF808080\" FirstDayOfWeek=\"Monday\"\n                         CalendarIconColor=\"Black\" CalendarBackground=\"White\" IsDropDownOpen=\"False\" SelectedDateChanged=\"MaDate_SelectedDateChanged\"\n                         CornerRadius=\"10\" FocusedBorderBrush=\"DarkBlue\"\n                         BadgeText=\"3\" BadgePosition=\"TopRight\" BadgeBackground=\"#FFE53935\" BadgeForeground=\"White\"\n                         Neon=\"True\" NeonColor=\"Cyan\" NeonRadius=\"20\" />";
                    codeCS_DatePickerCustom.Text = @"var date = new DatePickerCustom();
date.SelectedDate = new DateTime(2026, 12, 25);
date.DateFormat = ""dd/MM/yyyy"";
DateTime? choisie = date.SelectedDate; // null = pas de date
// SelectedDate est TwoWay par défaut : SelectedDate=""{Binding MaDate}"" suffit (v56)
// DisplayDate suit SelectedDate ; une pose explicite gagne jusqu'au prochain changement de SelectedDate (v56)";
                    break;
                case "TabControlCustom":
                    code_TabControlCustom.Text = "<TabControlCustom TabPosition=\"Top\" TabCornerRadius=\"8\" CornerRadius=\"16\"\n                       SelectedTabBackground=\"#FF00D1FF\" SelectedTabForeground=\"Black\"\n                       UnselectedTabBackground=\"#FF2D2D2D\" UnselectedTabForeground=\"White\"\n                       TabPadding=\"12,6\" TabFontSize=\"14\" TabFontWeight=\"Normal\"\n                       TabHeight=\"32\" TabSpacing=\"4\" TabBackground=\"Transparent\"\n                       SelectedTabBorderBrush=\"#FF404040\" TabBorderBrush=\"#FF404040\"\n                       ContentBackground=\"White\" ContentBorderBrush=\"#FF404040\"\n                       Neon=\"True\" NeonColor=\"Cyan\" NeonRadius=\"20\">\n    <TabItem Header=\"Accueil\">\n        <TextBlock Text=\"Bienvenue sur l'accueil.\" />\n    </TabItem>\n    <TabItem Header=\"Paramètres\">\n        <TextBlock Text=\"Ici, les paramètres.\" />\n    </TabItem>\n</TabControlCustom>";
                    codeCS_TabControlCustom.Text = "var onglets = new TabControlCustom();\nonglets.TabPosition = TabPosition.Top;\nonglets.Items.Add(new TabItem { Header = \"Accueil\" });\nonglets.SelectionChanged += (s, e) => AfficherOnglet(onglets.SelectedItem);\ntabs.CornerRadius = new CornerRadius(16); // onglets + contenu (v58) ; null = TabCornerRadius\n";
                    break;
                case "ExpanderCustom":
                    code_ExpanderCustom.Text = "<ExpanderCustom Header=\"Détails\" IsExpanded=\"True\" Expanded=\"Details_Expanded\" Collapsed=\"Details_Collapsed\" ExpandDirection=\"Down\"\n                      HeaderBackground=\"#FF00D1FF\" HeaderHoverBackground=\"LightBlue\" FocusedBorderBrush=\"DodgerBlue\" HeaderForeground=\"Black\" HeaderFontSize=\"14\" HeaderFontWeight=\"SemiBold\"\n                      ArrowColor=\"Black\" ContentPadding=\"0,8,0,0\" CornerRadius=\"10\"\n                      BadgeText=\"3\" BadgePosition=\"TopRight\" BadgeBackground=\"#FFE53935\" BadgeForeground=\"White\"\n                      Neon=\"True\" NeonColor=\"Cyan\" NeonRadius=\"20\" HeaderStringFormat=\"{0}\">\n    <ExpanderCustom.HeaderTemplate>\n        <DataTemplate><TextBlock Text=\"{Binding}\" FontWeight=\"Bold\" /></DataTemplate>\n    </ExpanderCustom.HeaderTemplate>\n    <!-- HeaderTemplateSelector : un DataTemplateSelector en code choisit le modèle selon le Header -->\n    <TextBlock Text=\"Le contenu caché.\" />\n</ExpanderCustom>";
                    codeCS_ExpanderCustom.Text = "var details = new ExpanderCustom();\ndetails.Header = \"Détails\";\ndetails.IsExpanded = true;\ndetails.Content = new TextBlock { Text = \"Le contenu caché.\" };\ndetails.Expanded += (s, e) => AfficherDetails(); details.HeaderHoverBackground = Brushes.LightBlue; // bandeau au survol\n// clavier : Tab focus l'en-tête, Entrée/Espace déplie (FocusedBorderBrush = anneau de focus)";
                    break;
                case "RatingCustom":
                    code_RatingCustom.Text = @"<RatingCustom Value=""3"" Maximum=""5"" AllowHalfIcons=""False""
                     IsReadOnly=""False"" IconSize=""24"" IconSpacing=""4"" IconShape=""Star""
                     IconColor=""Red"" FilledBrush=""Gold"" EmptyBrush=""#FFD3D3D3"" HoverBrush=""Orange""
                     BorderBrush=""Red"" BorderThickness=""2""
                     BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                     Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                     ValueChanged=""Rating_ValueChanged"" />";
                    codeCS_RatingCustom.Text = "var note = new RatingCustom();\nnote.Maximum = 5;\nnote.Value = 3;\nnote.ValueChanged += (s, e) => EnregistrerNote(e.NewValue);\nrating.IconColor = Brushes.Red; // teinte des étoiles (v58) ; FilledBrush prime\n";
                    break;
                case "FilePickerCustom":
                    code_FilePickerCustom.Text = "<FilePickerCustom x:Name=\"monPicker\" UiLanguage=\"fr-FR\" SelectedFilePath=\"\" Filter=\"Images|*.png;*.jpg;*.jpeg|Tous les fichiers|*.*\"\n                          DialogTitle=\"Choisir un fichier\" Mode=\"Open\" SelectedFilePathChanged=\"Fichier_SelectedFilePathChanged\" ButtonContent=\"Parcourir…\"\n                          InitialDirectory=\"C:\\Users\\Public\\Documents\" IsEditable=\"False\"\n                          Watermark=\"Aucun fichier choisi\" WatermarkColor=\"#FF808080\"\n                          CornerRadius=\"10\" FocusedBorderBrush=\"DarkBlue\"\n                          HoverBackground=\"#FFE8F4FF\" HoverBorderBrush=\"Green\"\n                          ButtonBackground=\"#FFF0F0F0\" ButtonHoverBackground=\"#FFE0E0E0\"\n                          ButtonForeground=\"Black\" DefaultExt=\"json\" AddExtension=\"True\" ShowTextBox=\"True\"\n                          BadgeText=\"3\" BadgePosition=\"TopRight\" BadgeBackground=\"#FFE53935\" BadgeForeground=\"White\"\n                          Neon=\"True\" NeonColor=\"Cyan\" NeonRadius=\"20\"\n                          AllowDrop=\"True\" FilesDropped=\"MonPicker_FilesDropped\" FilePicked=\"MonPicker_FilePicked\" />";
                    code_FilePickerFilter.Text = "<FilePickerCustom Filter=\"PDF|*.pdf\" DialogTitle=\"Choisir un PDF\" Width=\"420\" Height=\"42\" FontSize=\"16\" />\n<FilePickerCustom Filter=\"Images|*.png;*.jpg;*.jpeg\" DialogTitle=\"Choisir une image\" Width=\"420\" Height=\"42\" FontSize=\"16\" />\n<FilePickerCustom Filter=\"Texte|*.txt;*.md|Tous les fichiers|*.*\" Width=\"420\" Height=\"42\" FontSize=\"16\" />\n// Format : Libellé|*.ext;*.ext|Autre libellé|*.*\n// Filter choisit ce que le dialogue montre ; il ne valide\n// pas un glisser-déposer (veto dans FilesDropped).";
                    codeCS_FilePickerCustom.Text = "var picker = new FilePickerCustom();\npicker.Filter = \"Images|*.png;*.jpg;*.jpeg|Tous les fichiers|*.*\";\npicker.Mode = FilePickerMode.Open;\npicker.AllowDrop = true; // glisser-déposer de fichiers (défaut faux)\npicker.FilesDropped += (s, e) => { if (e.FilePaths[0].EndsWith(\".exe\")) e.Handled = true; }; // veto possible avant acceptation\npicker.FilePicked += (s, e) => OuvrirFichier(picker.SelectedFilePath);\npicker.SelectedFilePathChanged += (s, e) => CheminChange(picker.SelectedFilePath); picker.UiLanguage = \"fr-FR\"; // textes par défaut localisés (bouton, dialogue, filtre, aide) — explicite gagne toujours\npicker.FilePicked += (s, e) => OuvrirFichier(e.FilePath); // le chemin arrive dans e.FilePath";
                    break;
                case "ColorPickerCustom":
                    code_ColorPickerCustom.Text = @"<ColorPickerCustom SelectedColor=""Red"" IsDropDownOpen=""False""
                     CornerRadius=""10"" FocusedBorderBrush=""DarkBlue""
                     HexWatermark=""#RRGGBB"" HexWatermarkColor=""#FF808080""
                     DropdownBackground=""White"" DropdownBorderBrush=""#FFABADB3"" DropdownBorderThickness=""1"" DropdownCornerRadius=""8""
                     PresetSwatchSize=""24"" PresetSwatchCornerRadius=""4"" PresetSwatchBorderBrush=""#FFABADB3"" PresetSwatchBorderThickness=""1"" PresetSwatchSpacing=""4""
                     BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                     Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                     AllowEmpty=""True"" IsEmpty=""{Binding SansCouleur}"" UiLanguage=""fr-FR"" ColorChanged=""Picker_ColorChanged"" ColorConfirmed=""Picker_ColorConfirmed"" DropDownOpened=""Picker_DropDownOpened"" DropDownClosed=""Picker_DropDownClosed"" />";
                    codeCS_ColorPickerCustom.Text = @"var picker = new ColorPickerCustom();
picker.SelectedColor = Colors.Red;
picker.PresetColors = new ObservableCollection<Color> { Colors.Red, Colors.Green, Colors.Blue, Colors.Yellow };
picker.ColorChanged += (s, e) => AppliquerCouleur(e.NewColor);
picker.ColorConfirmed += (s, e) => SauverCouleur(e.NewColor); // choix terminé (v56)
picker.AllowEmpty = true; // état « aucune couleur » (IsEmpty)
picker.UiLanguage = ""fr-FR""; // textes du contrôle en français, FR/EN/DE/ES embarqués (v57)
string hex = ColorPickerCustom.ToHex(picker.SelectedColor); // #AARRGGBB si alpha < 255 (v58) ; TryParseHex accepte #ARGB et #AARRGGBB";
                    break;
                case "TimePickerCustom":
                    code_TimePickerCustom.Text = "<TimePickerCustom SelectedTime=\"14:30:45.250\" TimeFormat=\"HH:mm:ss.fff\"\n                         Watermark=\"Choisir une heure...\" WatermarkColor=\"#FF808080\"\n                         ClockIconColor=\"Black\" PopupBackground=\"White\" PopupForeground=\"Red\" IsDropDownOpen=\"False\"\n                         HourStep=\"1\" MinuteStep=\"15\" SecondStep=\"15\" MillisecondStep=\"250\" CornerRadius=\"10\" FocusedBorderBrush=\"DarkBlue\"\n                         BadgeText=\"3\" BadgePosition=\"TopRight\" BadgeBackground=\"#FFE53935\" BadgeForeground=\"White\"\n                         Neon=\"True\" NeonColor=\"Cyan\" NeonRadius=\"20\"\n                         HoverBackground=\"LightBlue\" HoverBorderBrush=\"Green\" ClockButtonHoverBackground=\"Orange\" ButtonCornerRadius=\"6\"\n                         TimeChanged=\"MonHeure_TimeChanged\" DropDownOpened=\"MonHeure_DropDownOpened\" DropDownClosed=\"MonHeure_DropDownClosed\" />";
                    codeCS_TimePickerCustom.Text = @"var heure = new TimePickerCustom();
heure.SelectedTime = new TimeSpan(14, 30, 0);
heure.TimeFormat = ""HH:mm"";
heure.TimeChanged += (s, e) => AfficherHeure(e.NewValue);
heure.DropDownOpened += (s, e) => Journal(""); // liste ouverte (v56)
heure.DropDownClosed += (s, e) => Journal(""); // liste fermée (v56)";
                    break;
                case "TagBoxCustom":
                    code_TagBoxCustom.Text = @"<TagBoxCustom Watermark=""Ajoute un tag..."" WatermarkColor=""#FF808080""
                     CornerRadius=""10"" FocusedBorderBrush=""DarkBlue""
                     TagBackground=""#FFD6EAF8"" TagForeground=""#FF1A5276""
                     ScrollBarThumbBrush=""#FFC8C8C8"" ScrollBarTrackBrush=""#FFF0F0F0"" ScrollBarHoverBrush=""#FFA8A8A8"" ScrollBarPressedBrush=""#FF808080""
                     ScrollBarWidth=""12"" ScrollBarCornerRadius=""6"" ScrollBarOpacity=""1"" ShowArrowButtons=""False""
                     ScrollBarTrackCornerRadius=""6"" ScrollBarArrowBackground=""Transparent"" ScrollBarArrowHoverBackground=""#FFA8A8A8"" ScrollBarArrowForeground=""#FFC8C8C8"" WheelScrollEnabled=""True""
                     TagCornerRadius=""1000"" TagSpacing=""6""
                     AllowDuplicates=""False"" MaxTags=""0""
                     BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                     Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                     TagAdded=""MesTags_TagAdded"" TagRemoved=""MesTags_TagRemoved"" TagsChanged=""MesTags_TagsChanged"" />";
                    codeCS_TagBoxCustom.Text = @"var tags = new TagBoxCustom();
tags.TryAddTag(""C#"");
tags.TagAdded += (s, e) => SauvegarderTags(tags.Tags);
tags.TagRemoved += (s, e) => SauvegarderTags(tags.Tags);
tags.TagsChanged += (s, e) => SauvegarderTags(tags.Tags); // tout changement, Clear compris (v56)
// Coller un bloc Excel (tabulations + retours) crée un tag par cellule (v58)";
                    break;
                case "ToastCustom":
                    code_ToastCustom.Text = "<ToastCustom Title=\"Fichier enregistré\" Message=\"Ton document est sauvegardé.\"\n                     Type=\"Success\" Duration=\"4\" ShowProgressBar=\"True\" Position=\"BottomLeft\" Opened=\"Toast_Opened\"\n                     Host=\"{Binding ElementName=grillePrincipale}\"\n                     ShowCloseButton=\"True\" TitleForeground=\"Black\" MessageForeground=\"Black\"\n                     Background=\"White\" CornerRadius=\"8\" BorderBrush=\"#FFABADB3\" BorderThickness=\"1\"\n                     ProgressBarBrush=\"Black\" ProgressBarHeight=\"4\"\n                     ProgressTrackBrush=\"#FFFFF9C4\" ProgressBarCornerRadius=\"0\"\n                     BadgeText=\"3\" BadgePosition=\"TopRight\" BadgeBackground=\"#FFE53935\" BadgeForeground=\"White\"\n                     Neon=\"True\" NeonColor=\"Cyan\" NeonRadius=\"20\"\n                     IsOpen=\"True\" Click=\"MonToast_Click\" Closed=\"MonToast_Closed\" />";
                    code_ToastHost.Text = "<Border x:Name=\"hoteToast\" Background=\"#FFF2F2F2\" BorderBrush=\"#FFBDBDBD\" BorderThickness=\"1\" CornerRadius=\"8\" Padding=\"16\" Height=\"200\">\n    <Grid>\n        <ToastCustom x:Name=\"toastDemoHost\" Title=\"Titre rouge\" Message=\"Toast dans le coin de sa carte hôte.\"\n                     Host=\"{Binding ElementName=hoteToast}\" Position=\"BottomRight\" Width=\"240\" />\n    </Grid>\n</Border>\n// Host = le conteneur dont le coin Position sert de repère.\n// Sans Host : le coin du parent direct (Grid racine = bords de la fenêtre).";
                    codeCS_ToastCustom.Text = "var toast = new ToastCustom();\ntoast.Title = \"Fichier enregistré\";\ntoast.Message = \"Ton document est sauvegardé.\";\ntoast.Duration = 4;\ntoast.IsOpen = true; // l'ouvrir\ntoast.Opened += (s, e) => ToastAffiche();\ntoast.Click += (s, e) => RouvrirPage();\ntoast.Closed += (s, e) => EnchainerToast(); toast.Type = ToastType.Success; // couleurs par défaut du genre\nToastCustom.Show(grillePrincipale, \"Fichier enregistré\", \"Ton document est sauvegardé.\", ToastType.Success); // en une ligne, sans XAML";
                    break;
                case "AutoCompleteBoxCustom":
                    code_AutoCompleteBoxCustom.Text = @"<AutoCompleteBoxCustom Text="""" ItemsSource=""{Binding Villes}""
                      DisplayMemberPath=""Nom"" FilterMode=""Contains"" MaxSuggestions=""0""
                      MaxDropDownHeight=""200"" IsDropDownOpen=""False""
                      Watermark=""Tape une ville..."" WatermarkColor=""#FF808080""
                      CornerRadius=""10"" FocusedBorderBrush=""DarkBlue""
                      SuggestionBackground=""White"" SuggestionForeground=""Black""
                      SelectedSuggestionBackground=""#FF00D1FF"" SelectedSuggestionForeground=""Black""
                      DropdownBackground=""LightYellow"" DropdownBorderBrush=""Red""
                      ScrollBarThumbBrush=""#FFC8C8C8"" ScrollBarTrackBrush=""#FFF0F0F0"" ScrollBarHoverBrush=""#FFA8A8A8"" ScrollBarPressedBrush=""#FF808080""
                      ScrollBarWidth=""12"" ScrollBarCornerRadius=""6"" ScrollBarOpacity=""1"" ShowArrowButtons=""False""
                      ScrollBarTrackCornerRadius=""6"" ScrollBarArrowBackground=""Transparent"" ScrollBarArrowHoverBackground=""#FFA8A8A8"" ScrollBarArrowForeground=""#FFC8C8C8""
                      DropdownBorderThickness=""3"" DropdownCornerRadius=""0""
                      SuggestionHoverBackground=""Orange"" SuggestionHoverForeground=""DarkRed""
                      BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                      Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                      SearchDelay=""300"" SuggestionSelected=""Auto_SuggestionSelected"" DropDownOpened=""Auto_DropDownOpened"" DropDownClosed=""Auto_DropDownClosed"" PasteRefused=""Auto_PasteRefused"" />";
                    codeCS_AutoCompleteBoxCustom.Text = @"var auto = new AutoCompleteBoxCustom();
auto.ItemsSource = new[] { ""Montréal"", ""Québec"", ""Laval"" };
auto.FilterMode = AutoCompleteFilterMode.Contains;
auto.SuggestionSelected += (s, e) => AfficherChoix(e.Suggestion);
auto.DropDownOpened += (s, e) => Journal(""); // liste ouverte (v58)
auto.DropDownClosed += (s, e) => ValiderAuto(auto.Text); // valider à la fermeture (v58)
auto.PasteRefused += (s, e) => AvertirCollageRefuse(e); // collage refusé en entier par un plafond";
                    break;
                case "SegmentedControlCustom":
                    code_SegmentedControlCustom.Text = @"<SegmentedControlCustom ItemsSource=""{Binding Periodes}"" SelectedIndex=""1""
                     SelectedItem=""{Binding PeriodeChoisie}"" DisplayMemberPath=""Nom""
                     SelectedBackground=""#FF00D1FF"" SelectedForeground=""Black""
                     HoverBackground=""#FFE8E8E8"" CornerRadius=""10"" SegmentSpacing=""0""
                     Orientation=""Horizontal"" Padding=""12,6,12,6"" FontSize=""14""
                     ImageSize=""20"" ImageSpacing=""8""
                     BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                     Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                     SelectionChanged=""MonSeg_SelectionChanged"" />
<SegmentedControlCustom>
    <SegmentedItem Text=""{DynamicResource seg_jour}"" Image=""Images/soleil.png"" />
    <SegmentedItem Text=""{DynamicResource seg_nuit}"" Image=""Images/lune.png"" />
</SegmentedControlCustom>";
                    codeCS_SegmentedControlCustom.Text = "var seg = new SegmentedControlCustom();\nseg.ItemsSource = new[] { \"Jour\", \"Semaine\", \"Mois\" };\nseg.SelectedIndex = 1;\nseg.SelectionChanged += (s, e) => AfficherPeriode(seg.SelectedItem);\nSegmentedItem jour = new SegmentedItem(\"Jour\", new BitmapImage(new Uri(\"Images/soleil.png\", UriKind.Relative))); // SegmentedItem : Text/Image sont des DependencyProperty — en XAML :\n// <SegmentedItem Text=\"{DynamicResource seg_jour}\" Image=\"Images/soleil.png\" /> suit la langue en direct";
                    break;
                case "ScrollViewerCustom":
                    code_ScrollViewerCustom.Text = "<ScrollViewerCustom Height=\"150\" VerticalScrollBarVisibility=\"Auto\" HorizontalScrollBarVisibility=\"Auto\"\n                     ScrollBarThumbBrush=\"#FFC8C8C8\" ScrollBarTrackBrush=\"#FFF0F0F0\"\n                     ScrollBarHoverBrush=\"#FFA8A8A8\" ScrollBarPressedBrush=\"#FF808080\"\n                     ScrollBarWidth=\"12\" ScrollBarCornerRadius=\"6\"\n                     ScrollBarOpacity=\"1\" ShowArrowButtons=\"False\"\n                     ScrollBarTrackCornerRadius=\"6\" ScrollBarArrowBackground=\"Transparent\" ScrollBarArrowHoverBackground=\"#FFA8A8A8\" ScrollBarArrowForeground=\"#FFC8C8C8\" WheelScrollEnabled=\"True\">\n    <StackPanel>\n        <TextBlock Text=\"Contenu long...\" />\n    </StackPanel>\n</ScrollViewerCustom>";
                    codeCS_ScrollViewerCustom.Text = "var defilement = new ScrollViewerCustom();\ndefilement.Content = new StackPanel(); // le contenu long va dedans\ndefilement.ScrollToVerticalOffset(100); // défiler en code\nscroller.CornerRadius = new CornerRadius(16); // cadre arrondi, contenu détouré (v58)\n";
                    break;
                case "RangeSliderCustom":
                    code_RangeSliderCustom.Text = @"<RangeSliderCustom Minimum=""0"" Maximum=""100"" LowerValue=""20"" UpperValue=""80""
                     FillBrush=""#FF00D1FF"" TrackBrush=""#FF555555"" ThumbBrush=""#FF00D1FF""
                     ThumbSize=""18"" Orientation=""Horizontal"" CornerRadius=""1000""
                     ValueTooltip=""True"" ValueTooltipFormat=""0.##"" ValueTooltipBackground=""#FF333333"" ValueTooltipForeground=""White"" ValueTooltipCombined=""True"" ShowValuesLabel=""True"" SmallChange=""5"" LargeChange=""50""
                     BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                     Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                     LowerValueChanged=""MonSlider_LowerValueChanged"" UpperValueChanged=""MonSlider_UpperValueChanged"" DragCompleted=""MonSlider_DragCompleted"" />";
                    codeCS_RangeSliderCustom.Text = "var plage = new RangeSliderCustom();\nplage.Minimum = 0;\nplage.Maximum = 100;\nplage.LowerValue = 20;\nplage.UpperValue = 80;\nplage.LowerValueChanged += (s, e) => AfficherPlage(plage.LowerValue, plage.UpperValue);\nplage.UpperValueChanged += (s, e) => AfficherPlage(plage.LowerValue, plage.UpperValue);\nplage.ValueTooltip = true;\nplage.ValueTooltipCombined = true; // une seule bulle « 20 – 80 » plage.DragCompleted += (s, e) => Sauvegarder(plage.LowerValue, plage.UpperValue); // e.DraggedThumb = Lower ou Upper";
                    break;
                case "PaginationCustom":
                    code_PaginationCustom.Text = @"<PaginationCustom CurrentPage=""1"" TotalPages=""10""
                     ShowFirstLastButtons=""True"" ShowPreviousNextButtons=""True""
                     MaxVisiblePages=""5"" SelectedBackground=""#FF00D1FF"" SelectedForeground=""Black""
                     PageButtonWidth=""48"" PageButtonHeight=""48"" PageButtonBackground=""#FFE8F4FF""
                     PageButtonForeground=""DarkBlue"" PageButtonBorderBrush=""Red""
                     CornerRadius=""6"" ButtonSpacing=""4""
                     BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                     Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                     PageChanged=""MaPagination_PageChanged"" />";
                    codeCS_PaginationCustom.Text = @"var pages = new PaginationCustom();
pages.TotalPages = 10;
pages.CurrentPage = 1;
pages.PageChanged += (s, e) => ChargerPage(e.NewValue);";
                    break;
                case "DividerCustom":
                    code_DividerCustom.Text = @"<DividerCustom Orientation=""Horizontal"" Thickness=""1"" LineBrush=""#FFABADB3""
                     LineStyle=""Solid"" LinePattern=""4,2"" Text=""ou"" TextForeground=""White""
                     TextSpacing=""24"" CornerRadius=""1000"" TextBackground=""#FF42A227""
                     TextLineGap=""0"" Spacing=""8"" Background=""White"" CornerRadius=""14"" />";
                    codeCS_DividerCustom.Text = @"var separateur = new DividerCustom();
separateur.Text = ""ou"";
separateur.LineStyle = DividerLineStyle.Solid;
separateur.Thickness = 1;
separateur.CornerRadius = new CornerRadius(14); // pastille de texte";
                    break;
                case "RichTextBoxCustom":
                    code_RichTextBoxCustom.Text = @"<RichTextBoxCustom AllowXamlPaste=""False"" MaxPasteTextChars=""100000"" Text=""{Binding Critique}"" Watermark=""Write your note here...""
                      CornerRadius=""10"" FocusedBorderBrush=""DarkBlue"" ShowToolbar=""True""
                      MarkdownPreview=""True"" MarkdownBlockEditingEnabled=""False"" Zoom=""1"" SearchText="""" IsReadOnly=""False""
                      SpellCheckEnabled=""False"" UiLanguage=""fr-FR"" Neon=""False"" NeonColor=""Cyan"" NeonRadius=""20""
                      ToolbarBackground=""White"" ToolbarButtonBackground=""#00000000""
                      ToolbarButtonHoverBackground=""#14000000"" ToolbarButtonPressedBackground=""#29000000""
                      ToolbarButtonActiveBackground=""#FFC7E8F3"" ToolbarButtonForeground=""Black""
                      ToolbarButtonCornerRadius=""4"" BadgeText=""3"" BadgePosition=""TopRight""
                      BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                      ShowStatusBar=""True"" ToolbarDropDownBackground=""White""
                      ToolbarDropDownForeground=""Black"" ToolbarDropDownBorderBrush=""#FFABADB3""
                      ScrollBarThumbBrush=""#FFC8C8C8"" ScrollBarTrackBrush=""#FFF0F0F0"" ScrollBarHoverBrush=""#FFA8A8A8"" ScrollBarPressedBrush=""#FF808080""
                      ScrollBarWidth=""12"" ScrollBarCornerRadius=""6"" ScrollBarOpacity=""1"" ShowArrowButtons=""False""
                      ScrollBarTrackCornerRadius=""6"" ScrollBarArrowBackground=""Transparent"" ScrollBarArrowHoverBackground=""#FFA8A8A8"" ScrollBarArrowForeground=""#FFC8C8C8"" WheelScrollEnabled=""True"" PasteRefused=""MonTexte_PasteRefused"" LinkClicked=""MonTexte_LinkClicked""
                      StyledText=""[bold]Vu[/bold] le [color=#FF0000]10 décembre[/color]"" />";
                    code_LinkClicked.Text = @"<!-- 1) CRÉER LE LIEN, façon A : MarkdownText.
     Syntaxe du lien : [texte visible](adresse).
     Seuls http, https et mailto deviennent de vrais liens. -->
<RichTextBoxCustom x:Name=""monTexte""
                   MarkdownText=""Visite [le site d'exemple](https://exemple.com) ou écris à [l'équipe](mailto:equipe@exemple.com).""
                   LinkClicked=""MonTexte_LinkClicked"" />

<!-- Façon B : Text + MarkdownPreview (aperçu Markdown). -->
<RichTextBoxCustom MarkdownPreview=""True""
                   Text=""Visite [le site d'exemple](https://exemple.com).""
                   LinkClicked=""MonTexte_LinkClicked"" />

<!-- Façon C : un Document posé toi-même, avec un Hyperlink. -->
<RichTextBoxCustom LinkClicked=""MonTexte_LinkClicked"">
    <RichTextBoxCustom.Document>
        <FlowDocument>
            <Paragraph>
                <Hyperlink NavigateUri=""https://exemple.com"">exemple.com</Hyperlink>
            </Paragraph>
        </FlowDocument>
    </RichTextBoxCustom.Document>
</RichTextBoxCustom>

// 1 bis) CRÉER LE LIEN EN C# (même syntaxe Markdown) :
var monTexte = new RichTextBoxCustom();
monTexte.MarkdownText = ""Visite [le site d'exemple](https://exemple.com)."";

// 2) BRANCHER LinkClicked EN C# (au lieu du XAML) :
monTexte.LinkClicked += MonTexte_LinkClicked;
// ou en lambda : monTexte.LinkClicked += (s, e) => { e.Handled = true; Router(e.Uri); };

// 3) RÉAGIR AU CLIC : e.Uri = vraie destination,
//    e.Text = texte visible du lien.
//    Sans e.Handled, le navigateur s'ouvre tout seul.
private void MonTexte_LinkClicked(object sender, LinkClickedEventArgs e)
{
    // e.Handled = true; // ton app décide, rien ne s'ouvre tout seul
    AfficherLien(e.Uri, e.Text);
}";
                    codeCS_RichTextBoxCustom.Text = @"var monTexte = new RichTextBoxCustom();
monTexte.Text = ""Hello world"";
monTexte.MaxPasteTextChars = 100000; // plafond du texte collé (défaut 10 000 000, jamais relevable)
monTexte.ShowToolbar = true;
monTexte.MarkdownPreview = true;
monTexte.MarkdownBlockEditingEnabled = false; // aperçu en lecture : les blocs ne passent pas en édition (v57)
monTexte.SearchText = ""fox"";
bool trouve = monTexte.FindNext(); // selects the next ""fox""
bool avant = monTexte.FindPrevious(); // selects the previous ""fox""
monTexte.ShowStatusBar = true; // status bar with the counts, like Word
monTexte.UiLanguage = ""fr-FR""; // tooltips, status bar and spell checker in French
monTexte.ToolbarDropDownBackground = Brushes.White; // font/size lists
int mots = monTexte.WordCount; // read-only
monTexte.StyledText = ""[bold]Vu[/bold] le [color=#FF0000]10 décembre[/color]""; // vue stylée : tous les styles de la barre (v60)
string sauvegarde = monTexte.StyledText; // à stocker telle quelle (JSON, base de données) ; reposer la chaîne restaure les styles
monTexte.MarkdownText = ""# Ma note""; // vue Markdown standard du même document (v60) : police/couleur/taille/souligné n'y survivent pas (pertes documentées)
monTexte.LinkClicked += (s, e) => { e.Handled = true; Router(e.Uri); }; // v61 : e.Uri + e.Text ; Handled = true empêche l'ouverture du navigateur
string selection = monTexte.SelectedText; // v61 : sélection de la zone visible (aperçu = texte rendu), "" si rien
monTexte.ToggleBold(); // v61 : barre externe — bascule comme Ctrl+B ; ApplyColor(Colors.Red), ApplyFontSize(20), ApplyAlignment(TextAlignment.Center)...
string markdown = monTexte.MarkdownText; // forme canonique : titres en #, listes renumérotées, tableaux réémis avec alignements
monTexte.TextChanged += (s, e) => CompterMots(monTexte.WordCount);
monTexte.PasteRefused += (s, e) => AvertirCollageRefuse(e); // collage refusé en entier par un plafond (v59)
// Text est TwoWay par défaut (v56) : Text=""{Binding Critique}"" remonte la frappe sans Mode explicite
using (SilentUpdate.Begin()) { monTexte.Text = ""Chargé sans événement.""; } // pose silencieuse : TextChanged n'est pas levé (v56)
string choix = monTexte.Selection?.Text ?? ""; // sélection de la zone visible (aperçu Markdown ou éditeur)
monTexte.Selection?.ApplyPropertyValue(TextElement.FontWeightProperty, FontWeights.Bold); // gras sur la sélection";
                    break;
                case "Themes":
                    code_ThemesCreation.Text = "// 1) Crée ton Theme : un Name + 10 pinceaux\nvar monTheme = new Theme\n{\n    Name = \"MonTheme\",\n    Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(\"#FFF2F2F2\")),\n    Surface = Brushes.White,\n    Foreground = Brushes.Black,\n    ForegroundSecondary = Brushes.Gray,\n    Accent = new SolidColorBrush((Color)ColorConverter.ConvertFromString(\"#FF42A227\")),\n    AccentForeground = Brushes.White,\n    Border = Brushes.LightGray,\n    Error = Brushes.Red,\n    Success = Brushes.Green,\n    Warning = Brushes.Orange,\n};\n// 2) Enregistre-le sous son nom\nThemeManager.RegisterTheme(\"MonTheme\", monTheme);\n// 3) Applique-le (écrit les clés Theme* dans Application.Resources)\nThemeManager.ApplyTheme(\"MonTheme\");\n// 4) Consomme les pinceaux là où tu veux suivre le thème\n//    Background=\"{DynamicResource ThemeBackground}\" en XAML, ou\n//    SetResourceReference(Control.BackgroundProperty, \"ThemeBackground\") en C#.\n// Les 9 fournis (Light, Dark, Green, Sunset, Ocean, Violet, Sakura, Crimson, Neon) sont déjà enregistrés :\nThemeManager.ApplyTheme(\"Dark\");";
                    code_Themes.Text = "// Un thème, c'est un objet Theme : un nom + des couleurs. Light, Dark, Green,\n// Sunset, Ocean, Violet, Sakura, Crimson et Neon sont fournis (voir ThemeManager.cs) :\nThemeManager.ApplyTheme(\"Green\"); // ou \"Light\" / \"Dark\" / \"Sunset\" / \"Ocean\" / \"Violet\" / \"Sakura\" / \"Crimson\" / \"Neon\"\n// Ton propre thème, comme dans le playground ci-dessus :\nTheme coucherSoleil = new Theme\n{\n    Name = \"Sunset\",\n    Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(\"#FF2E1B12\")),\n    Surface = new SolidColorBrush((Color)ColorConverter.ConvertFromString(\"#FF3E2718\")),\n    Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(\"#FFFFF3E0\")),\n    ForegroundSecondary = new SolidColorBrush((Color)ColorConverter.ConvertFromString(\"#FFD7B89A\")),\n    Accent = new SolidColorBrush((Color)ColorConverter.ConvertFromString(\"#FFFF8C42\")),\n    AccentForeground = Brushes.Black,\n    Border = new SolidColorBrush((Color)ColorConverter.ConvertFromString(\"#FF6B4226\")),\n};\nThemeManager.RegisterTheme(\"Sunset\", coucherSoleil);\nThemeManager.ApplyTheme(\"Sunset\");\n// Le thème actif se lit en code, et l'événement prévient quand il change :\nTheme? actif = ThemeManager.Current; // le thème appliqué en ce moment\nThemeManager.ThemeChanged += (s, e) => Console.WriteLine(\"Thème : \" + e.Name); // Partir d'un thème existant (v56) : copie indépendante, l'original n'est jamais touché :\nTheme perso = ThemeManager.CloneTheme(\"Dark\");\nperso.Accent = new SolidColorBrush(Colors.Orange);\nThemeManager.RegisterTheme(\"Perso\", perso);\nThemeManager.ApplyTheme(\"Perso\");\n// Retirer le thème actif ramène à Light (DefaultTheme) et lève ThemeChanged :\nThemeManager.UnregisterTheme(\"Perso\");\n// Transitions opt-in (nouveau v0.2.0, defaut sec exact) :\nThemeManager.TransitionMode = ThemeTransitionMode.Interpolation;\nThemeManager.ThemeTransitionDuration = 250; // 0 = sec\nThemeManager.ApplyTheme(\"Dark\"); // pinceaux en glissement\n// Vague goutte d eau :\nThemeManager.TransitionMode = ThemeTransitionMode.Wave;\nThemeManager.ThemeWaveDuration = 500; // defaut\nThemeManager.ThemeWaveDistortion = ThemeWaveDistortion.Subtle; // ou Strong\nThemeManager.ThemeWaveOrigin = ThemeWaveOrigin.Center; // ou ClickPoint\nThemeManager.ApplyTheme(\"Light\"); // depuis le centre\nThemeManager.ApplyTheme(\"Dark\", pointDuBouton); // depuis le clic\nThemeManager.StopThemeTransition(); // etat final exact immediat";
                    code_ThemesAppliquer.Text = "ThemeManager.ApplyTheme(\"Dark\"); // ou \"Light\" / \"Green\" / \"Sunset\" / \"Ocean\" / \"Violet\" / \"Sakura\" / \"Crimson\" / \"Neon\"\nTheme? actif = ThemeManager.Current; // le thème appliqué en ce moment\nstring? nom = ThemeManager.CurrentName; // son nom (\"Dark\"...)";
                    code_ThemesConsommer.Text = "<!-- En XAML : le champ suit le thème actif -->\n<TextBoxCustom Background=\"{DynamicResource ThemeSurface}\"\n                      BorderBrush=\"{DynamicResource ThemeBorder}\"\n                      Foreground=\"{DynamicResource ThemeForeground}\" />\n\n// En C# : même chose, référence dynamique (suit les changements)\nchamp.SetResourceReference(Control.BackgroundProperty, \"ThemeSurface\");\nchamp.SetResourceReference(Control.BorderBrushProperty, \"ThemeBorder\");";
                    code_ThemesAppXaml.Text = "<Application.Resources>\n    <SolidColorBrush x:Key=\"ThemeBackground\" Color=\"#FF212121\" />\n    <SolidColorBrush x:Key=\"ThemeSurface\" Color=\"#FF2D2D2D\" />\n    <SolidColorBrush x:Key=\"ThemeForeground\" Color=\"White\" />\n    <SolidColorBrush x:Key=\"ThemeForegroundSecondary\" Color=\"#FFB0B0B0\" />\n    <SolidColorBrush x:Key=\"ThemeAccent\" Color=\"#FF00D1FF\" />\n    <SolidColorBrush x:Key=\"ThemeAccentForeground\" Color=\"Black\" />\n    <SolidColorBrush x:Key=\"ThemeBorder\" Color=\"#FF555555\" />\n    <SolidColorBrush x:Key=\"ThemeError\" Color=\"#FFE53935\" />\n    <SolidColorBrush x:Key=\"ThemeSuccess\" Color=\"#FF43A047\" />\n    <SolidColorBrush x:Key=\"ThemeWarning\" Color=\"#FFFB8C00\" />\n</Application.Resources>";
                    code_ThemesChanging.Text = "// Préparer AVANT la bascule (nouveau v61) : Current vaut encore l'ancien thème\nThemeManager.ThemeChanging += (s, e) =>\n{\n    Console.WriteLine(\"avant : \" + e.OldTheme?.Name + \" -> \" + e.Name);\n    // Veto : rien ne change, ApplyTheme retourne false\n    if (modificationsNonSauvegardees) e.Cancel = true;\n};\nbool ok = ThemeManager.ApplyTheme(\"Dark\"); // false si vetoé (ou nom inconnu)\n// Les bascules internes (retrait du thème actif, remplacement)\n// ne sont jamais vetoables : ThemeChanging n'y est pas levé.";
                    code_ThemesChanged.Text = "ThemeManager.ThemeChanged += (s, e) =>\n{\n    // e.Name = le nouveau thème actif\n    RafraichirDessins();\n};\n// Retirer le thème actif ramène à Light (DefaultTheme) :\nThemeManager.UnregisterTheme(\"Perso\"); // si \"Perso\" était actif, Light reprend";
                    break;
                case "MessageBoxCustom":
                    code_MessageBoxCustom.Text = "// Remplacement mot pour mot du MessageBox natif (nouveau v61) :\n// mêmes surcharges, mêmes énumérations — la boîte suit le thème actif.\nMessageBoxResult r = MessageBoxCustom.Show(\"Enregistrer les modifications ?\", \"Mon app\",\n    MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.Yes);\nif (r == MessageBoxResult.Yes) Enregistrer();\n// Propriétaire explicite (centrée sur la fenêtre) :\nMessageBoxCustom.Show(this, \"Terminé.\", \"Mon app\");\n// Ensembles hors énumération WPF (constantes castées) :\nMessageBoxResult r2 = MessageBoxCustom.Show(\"Réessayer ?\", \"Mon app\", MessageBoxCustom.RetryCancel);\n// Surcharger les pinceaux (le thème reste le défaut) :\nMessageBoxCustom.Show(null, \"Attention\", \"Mon app\", MessageBoxButton.OK,\n    MessageBoxImage.Warning, MessageBoxResult.None, MessageBoxOptions.None,\n    b => b.MessageBackground = Brushes.DarkRed);";
                    break;
                case "Hover":
                    code_Hover.Text = "<ButtonCustom Content=\"Survole-moi\" HoverBackground=\"DarkBlue\" />\n<FilePickerCustom HoverBackground=\"#FFBBDEFB\" HoverBorderBrush=\"Green\"\n                         ButtonHoverBackground=\"#FFFFE0B2\" />\n<ListBoxCustom ItemHoverBackground=\"#FFBBDEFB\" />\n// Chaque contrôle a ses noms : BorderHover, HoverBrush,\n// HeaderHoverBackground, SuggestionHoverBackground...";
                    break;
                case "Scrollbar":
                    code_Scrollbar.Text = "<ListBoxCustom Width=\"320\" Height=\"140\"\n    ScrollBarThumbBrush=\"Cyan\" ScrollBarTrackBrush=\"#FFF0F0F0\"\n    ScrollBarHoverBrush=\"#FFA8A8A8\" ScrollBarPressedBrush=\"#FF808080\"\n    ScrollBarWidth=\"12\" ScrollBarCornerRadius=\"6\" ScrollBarTrackCornerRadius=\"6\"\n    ScrollBarOpacity=\"1\" ShowArrowButtons=\"False\"\n    ScrollBarArrowBackground=\"Transparent\" ScrollBarArrowHoverBackground=\"#FFA8A8A8\"\n    ScrollBarArrowForeground=\"#FFC8C8C8\" />\n// Les mêmes 12 réglages existent sur ScrollViewerCustom, ComboBoxCustom,\n// SearchBoxCustom, AutoCompleteBoxCustom et TagBoxCustom.";
                    break;
                case "Data":
                    code_DataMethodes.Text = "// Poser en XAML : DataHelper.Data=\"groupe=menu;priorite=1\"\n// Lire / changer / vérifier :\nstring? groupe = DataHelper.GetDataValue(monBouton, \"groupe\");\nDataHelper.SetDataValue(monBouton, \"priorite\", \"2\");\nbool aNom = DataHelper.HasDataValue(monBouton, \"nom\");\nDataHelper.RemoveDataValue(monBouton, \"priorite\");\nDataHelper.ClearDataValues(monBouton);\nvar toutes = DataHelper.GetAllData(monBouton); // dictionnaire nom -> valeur\n// Retrouver un groupe / par nom seul :\nvar menu = DataHelper.FindByData(maFenetre, \"groupe\", \"menu\");\nvar avecGroupe = DataHelper.FindByDataName(maFenetre, \"groupe\");\n// Réagir :\nDataHelper.DataChanged += (s, e) => Console.WriteLine($\"{e.Name} : {e.OldValue} -> {e.NewValue}\");\n// Charger sans événements échos :\nusing (SilentUpdate.Begin()) { DataHelper.SetDataValue(monBouton, \"priorite\", \"5\"); }";
                    code_Data.Text = "<ButtonCustom Content=\"Accueil\" DataHelper.Data=\"groupe=menu;nom=Accueil\" />\n<ButtonCustom Content=\"Paramètres\" DataHelper.Data=\"groupe=menu;nom=Paramètres\" />\n<!-- DataHelper.Data = des paires nom=valeur séparées par ; -->";
                    codeCS_Data.Text = "// Lire / changer / vérifier :\nstring? groupe = DataHelper.GetDataValue(monBouton, \"groupe\"); // \"menu\"\nDataHelper.SetDataValue(monBouton, \"priorite\", \"2\");\nbool aNom = DataHelper.HasDataValue(monBouton, \"nom\");\n// Retrouver tout un groupe sous la fenêtre :\nvar groupeMenu = DataHelper.FindByData(maFenetre, \"groupe\", \"menu\");\nforeach (DependencyObject el in groupeMenu) { /* on fait ça pour chaque objet */ }\n// Trouver par le nom de la clé, peu importe la valeur :\nvar avecGroupe = DataHelper.FindByDataName(maFenetre, \"groupe\");\n// Tout lire d'un coup, ou tout effacer :\nvar toutes = DataHelper.GetAllData(monBouton); // dictionnaire nom -> valeur\nDataHelper.RemoveDataValue(monBouton, \"priorite\");\nDataHelper.ClearDataValues(monBouton);\n// Être prévenu quand une donnée change :\nDataHelper.DataChanged += (s, e) => Console.WriteLine($\"{e.Name} : {e.OldValue} -> {e.NewValue}\");\n// Charger sans événements échos :\nusing (SilentUpdate.Begin()) { DataHelper.SetDataValue(monBouton, \"priorite\", \"5\"); }";
                    break;
                case "Neon":
                    code_Neon.Text = "// Le néon en XAML :\n<ButtonCustom Content=\"Exemple\" Neon=\"True\" NeonColor=\"Cyan\" NeonRadius=\"20\" />\n// Le néon en C# :\nmonBouton.Neon = true;\nmonBouton.NeonColor = Colors.Cyan;\nmonBouton.NeonRadius = 20;";
                    break;
                case "Rounded corners":
                    code_RoundedCorners.Text = "// Les coins en XAML : un chiffre pour les 4, ou 4 chiffres\n// (haut-gauche, haut-droite, bas-droite, bas-gauche) :\n<ButtonCustom Content=\"Exemple\" CornerRadius=\"8\" />\n<ButtonCustom Content=\"Exemple\" CornerRadius=\"8,4,8,4\" />\n// Les coins en C# :\nmonBouton.CornerRadius = new CornerRadius(8);\nmonBouton.CornerRadius = new CornerRadius(8, 4, 8, 4);\n// CornerRadius prime sur les réglages fins quand elle est posée\n// (SliderCustom, TabControlCustom, DividerCustom) ; null = réglages fins.\n// ToggleSwitchCustom et RadioButtonCustom : formes fixes, pas de CornerRadius.\n";
                    break;
                case "Badge":
                    code_Badge.Text = "// Le badge en XAML :\n<ButtonCustom Content=\"Exemple\" BadgeText=\"3\" BadgePosition=\"TopRight\"\n                     BadgeBackground=\"#FFE53935\" BadgeForeground=\"White\"\n                     BadgeBorderBrush=\"White\" BadgeBorderThickness=\"2\" />\n// Le badge en C# :\nmonBouton.BadgeText = \"3\";\nmonBouton.BadgePosition = BadgePosition.TopRight;\nmonBouton.BadgeBackground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(\"#FFE53935\"));";
                    break;
                case "Border":
                    code_Border.Text = "// La bordure en XAML :\n<TextBoxCustom Watermark=\"Écris ici...\" BorderBrush=\"#FF555555\" BorderThickness=\"1\"\n                      FocusedBorderBrush=\"#FF00D1FF\" />\n// La bordure en C# :\nmonChamp.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(\"#FF555555\"));\nmonChamp.BorderThickness = new Thickness(1);\nmonChamp.FocusedBorderBrush = Brushes.Cyan; // champs seulement";
                    break;
                case "Watermark":
                    code_Watermark.Text = "// Le watermark en XAML :\n<TextBoxCustom Watermark=\"Écris ici...\" WatermarkColor=\"Gray\" />\n// Le watermark en C# :\nmonChamp.Watermark = \"Écris ici...\";\nmonChamp.WatermarkColor = Brushes.Gray;\n// ColorPickerCustom : le texte d'aide du champ Hex :\n<ColorPickerCustom HexWatermark=\"#RRGGBB\" HexWatermarkColor=\"Gray\" />\n";
                    break;
                case "ValidationState":
                    code_ValidationState.Text = "<TextBoxCustom Text=\"Courriel\" Width=\"320\" MinHeight=\"42\" FontSize=\"16\"\n               ValidationState=\"Error\" ValidationMessage=\"Ce champ est requis.\"\n               ValidationMessagePosition=\"Below\" ValidationMessageLines=\"1\"\n               ValidationErrorBrush=\"DarkOrange\" ValidationSuccessBrush=\"RoyalBlue\"\n               ValidationMessageForeground=\"Purple\" ShowValidationIcon=\"True\"\n               ShowNormalValidationMessage=\"False\" />\n<!-- ValidationState null (défaut) = éteint, aucun espace réservé.\n     Normal : aucun message par défaut (ShowNormalValidationMessage=True pour l'afficher). -->";
                    codeCS_ValidationState.Text = "monChamp.ValidationState = ValidationState.Error;\nmonChamp.ValidationMessage = \"Ce champ est requis.\";\nmonChamp.ValidationState = ValidationState.Success;\nmonChamp.ValidationState = null; // éteint : plus aucun espace\n// Le verdict final, erreur interne comprise (lecture seule) :\nValidationState? effectif = monChamp.EffectiveValidationState;\n// Suivre le thème, si TU le veux (aucun câblage automatique) :\nmonChamp.SetResourceReference(TextBoxCustom.ValidationErrorBrushProperty, \"ThemeError\");";
                    break;
                case "Animations":
                    code_Animations.Text = "<!-- 1) Donner une animation : un nom sur un moment.\n     L'animation posée explicitement joue, rien d'autre\n     à activer. Défaut null partout = aucune animation. -->\n<ButtonCustom Content=\"Envoyer\"\n               custom:Animations.HoverAnimation=\"Lift\"\n               custom:Animations.PressAnimation=\"Ripple\"\n               custom:Animations.FocusAnimation=\"Glow\"\n               custom:Animations.EntranceAnimation=\"FadeUp\"\n               custom:Animations.AnimationDuration=\"150\"\n               custom:Animations.AnimationIntensity=\"1\" />\n<!-- Bloquer un moment : custom:Animations.PressAnimation=\"None\"\n     Tout bloquer sur un contrôle :\n     custom:Animations.AnimationEnabled=\"False\"\n     Ton animation créée (AnimationRegistry, en C# ci-contre)\n     se donne pareil : custom:Animations.HoverAnimation=\"MonSoulèvement\" -->\n<!-- 2) Nouveau v0.2.4 : texte/nombre animés au changement\n     seulement (la pose de départ s'affiche sec),\n     Magnetic entier élastique, halo qui suit le curseur. -->\n<TextBlock custom:Animations.AnimatedText=\"128 films\" />\n<TextBlock custom:Animations.AnimatedNumber=\"0\" />\n<ButtonCustom Content=\"Attiré\"\n               custom:Animations.HoverAnimation=\"Magnetic\" />\n<Border custom:Animations.CursorSpotlight=\"True\"\n        custom:Animations.SpotlightRadius=\"160\"\n        custom:Animations.SpotlightOpacity=\"0.35\"\n        custom:Animations.SpotlightBrush=\"#F97316\" />";
                    codeCS_Animations.Text = "// 1) Donner une animation, en code (même effet que le XAML) :\nAnimations.SetHoverAnimation(monBouton, \"Lift\");\nAnimations.SetPressAnimation(monBouton, \"Ripple\");\nAnimations.SetAnimationDuration(monBouton, 200);\nAnimations.SetAnimationEnabled(monBouton, false); // exception : gagne sur le global\n// Compléter les moments non posés des contrôles déjà marqués\n// (opt-in, défaut false ; sans propriété = jamais touché) :\nAnimationManager.EnableDefaults = true;\nAnimationManager.IntensityLevel = AnimationIntensityLevel.Marquant; // Subtil / Normal / Marquant\n// Jouer tout de suite, par nom :\nAnimationManager.Play(monBouton, \"Ripple\");\n// 2) Créer ton animation, la nommer, la donner comme une préfaite :\nAnimationRegistry.Register(\"MonSoulèvement\", (element, duree) =>\n{\n    var echelle = new ScaleTransform(1, 1);\n    element.RenderTransformOrigin = new Point(0.5, 0.5);\n    element.RenderTransform = echelle;\n    var anim = new DoubleAnimation { From = 1, To = 1.15, Duration = duree, AutoReverse = true };\n    echelle.BeginAnimation(ScaleTransform.ScaleXProperty, anim);\n    echelle.BeginAnimation(ScaleTransform.ScaleYProperty, anim);\n});\nAnimations.SetHoverAnimation(maCarte, \"MonSoulèvement\");\n// Ou un délégué libre sur un contrôle précis (niveau 3) :\nAnimations.SetCustomAnimation(monBouton, (element, duree) => { /* ton effet */ });\n// Reduced motion :\nAnimationManager.ForceReducedMotion = true; // null = suivre Windows\nbool reduit = AnimationManager.IsReducedMotion;\n// Transition de thème (page ThemeManager) :\nThemeManager.TransitionMode = ThemeTransitionMode.Wave;\nThemeManager.ThemeWaveDuration = 500; // ta vitesse, aucun plafond imposé\nThemeManager.ApplyTheme(\"Dark\"); // goutte d'eau depuis le centre\n// 3) Nouveau v0.2.4 : changement seulement, la pose de\n// départ s'affiche sec, re-poser la même valeur = rien :\nAnimations.SetAnimatedText(monTexte, \"256 films\");\nAnimations.SetAnimatedNumber(monNombre, 1000);\nAnimations.SetAnimatedTextDuration(monTexte, 450); // défaut, 0 = sec\nAnimations.SetHoverAnimation(monBouton, \"Magnetic\");\n// Halo qui suit le curseur, sur une zone ou la fenêtre :\nAnimations.SetSpotlightRadius(maZone, 160);\nAnimations.SetSpotlightOpacity(maZone, 0.35);\nAnimations.SetSpotlightBrush(maZone, Brushes.Orange);\nAnimations.SetCursorSpotlight(maZone, true);\nAnimations.SetCursorSpotlight(this, true); // fenêtre entière";
                    break;
                case "Generator":
                    // Zone « Code à copier-coller » retirée du
                    // Generator (Samuel, 2026-12-16 : complètement
                    // inutile dans cette section). Le XAML / C#
                    // générés restent : c'est le produit du
                    // générateur.
                    break;
            }
        }

        // ===== Pages de propriétés partagées (v47) =====

        // Contrôles qui ont chaque propriété partagée (v58 : dérivés
        // par réflexion sur les DP réelles de la librairie — les
        // tableaux codés en dur avaient dérivé : Coins promettait un
        // réglage sans effet sur 6 contrôles, Watermark ratait
        // HexWatermark du ColorPicker, Focus oubliait ExpanderCustom).
        // Bordure : BorderBrush/BorderThickness viennent de WPF, tous
        // les contrôles les ont.
        private static readonly string[] _tousControlesPartages =
        {
            "AutoCompleteBoxCustom", "ButtonCustom", "CardCustom", "CheckBoxCustom", "CircularProgressBarCustom", "ColorPickerCustom", "ComboBoxCustom", "DatePickerCustom", "DividerCustom", "ExpanderCustom", "FilePickerCustom", "ListBoxCustom", "NumericUpDownCustom", "PaginationCustom", "PasswordBoxCustom", "PasswordRevealCustom", "ProgressBarCustom", "RadioButtonCustom", "RangeSliderCustom", "RatingCustom", "RichTextBoxCustom", "ScrollViewerCustom", "SearchBoxCustom", "SegmentedControlCustom", "SliderCustom", "TabControlCustom", "TagBoxCustom", "TextBoxCustom", "TimePickerCustom", "ToastCustom", "ToggleSwitchCustom"
        };
        // Vrai si le contrôle possède au moins une des DP nommées
        // (champ statique <Nom>Property, bases comprises).
        private static bool APresenceDP(string nomControle, params string[] nomsProprietes)
        {
            Type? type = Type.GetType("CustomObjectWPF.Model." + nomControle + ", CustomObjectWPF");
            if (type == null) return false;
            return nomsProprietes.Any(nom => type.GetField(
                nom + "Property",
                BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)?.GetValue(null) is DependencyProperty);
        }

        private static string[] ControlesAvecDP(params string[] nomsProprietes) =>
            _tousControlesPartages.Where(nom => APresenceDP(nom, nomsProprietes)).ToArray();

        private static readonly string[] _controlesNeon = ControlesAvecDP("Neon");
        // Coins : CornerRadius ou une variante (piste/pastille,
        // onglets, barres, pastille de texte). ToggleSwitchCustom et
        // RadioButtonCustom restent dans la liste avec la note
        // « formes fixes par conception » (choix en attente : on ne
        // les retire pas).
        // CornerRadius : seulement les contrôles réellement
        // affectés (Samuel, 2026-12-16). ToggleSwitchCustom
        // (pilule) et RadioButtonCustom (cercle) ont des formes
        // fixes sans CornerRadius : retirés de la liste, pas
        // d'exemple qui ne change rien.
        private static readonly string[] _controlesCoins =
            _tousControlesPartages.Where(nom =>
                APresenceDP(nom, "CornerRadius", "TrackCornerRadius", "ThumbCornerRadius",
                    "TabCornerRadius", "ScrollBarCornerRadius")).ToArray();
        private static readonly string[] _controlesBadge = ControlesAvecDP("BadgeText");
        // Watermark : Watermark, ou HexWatermark pour le ColorPicker.
        private static readonly string[] _controlesWatermark = ControlesAvecDP("Watermark", "HexWatermark");
        private static readonly string[] _champsFocus = ControlesAvecDP("FocusedBorderBrush");

        // Le texte d'un lien EST le nom français de sa page (ex.
        // « Néon », « CornerRadius ») : un seul handler pour tous les
        // liens « Propriétés partagées » des 31 pages de contrôles.
        private void LienPage_Click(object sender, RoutedEventArgs e)
        {
            // Le Tag du lien EST le nom stable de sa page (le texte
            // affiché est le libellé français). Un seul handler pour
            // tous les liens « Propriétés partagées » des pages.
            if (sender is Hyperlink lien && lien.Tag is string nom)
                ShowPage(nom);
        }

        // v58 : les liens « Propriétés partagées » sont générés par
        // réflexion sur les DP réelles du contrôle affiché, au lieu
        // d'être codés en dur dans le XAML (ils avaient dérivé :
        // Scrollbar promis partout alors que 6 contrôles ont les
        // DP ScrollBar*, Hover partout sans propriété de survol...).
        // La librairie devient la source : plus de dérive possible.
        private readonly HashSet<string> _liensRemplis = new();

        // v59 : le 2e élément est le libellé français du lien (avant :
        // une clé de la table de langue, résolue par référence
        // dynamique sur le Run).
        private static List<(string Page, string Texte)> LiensPourControle(string nom)
        {
            var liens = new List<(string, string)>();
            if (APresenceDP(nom, "Neon")) liens.Add(("Neon", "Neon"));
            if (APresenceDP(nom, "CornerRadius", "TrackCornerRadius", "ThumbCornerRadius",
                    "TabCornerRadius", "ScrollBarCornerRadius")
                )
                liens.Add(("Rounded corners", "CornerRadius"));
            if (APresenceDP(nom, "BadgeText")) liens.Add(("Badge", "Badge"));
            liens.Add(("Border", "BorderBrush / BorderThickness"));
            if (APresenceDP(nom, "Watermark", "HexWatermark")) liens.Add(("Watermark", "Watermark"));
            liens.Add(("Data", "Data"));
            if (APresenceDP(nom, "HoverBackground", "HoverBorderBrush", "ButtonHoverBackground",
                    "BorderHover", "HeaderHoverBackground", "HoverBrush", "ItemHoverBackground",
                    "ScrollBarHoverBrush", "SuggestionHoverBackground", "ToolbarButtonHoverBackground",
                    "PresetSwatchHoverBorderBrush", "ShowButtonsOnHover", "RevealOnHover",
                    "IconHoverColor", "ClearIconHoverColor", "ClearIconHoverBackground",
                    "SearchIconHoverBackground", "EyeHoverColor", "ClockButtonHoverBackground",
                    "ScrollBarArrowHoverBackground"))
                liens.Add(("Hover", "Hover"));
            if (APresenceDP(nom, "ScrollBarThumbBrush")) liens.Add(("Scrollbar", "ScrollBarThumbBrush / ScrollBarTrackBrush"));
            if (APresenceDP(nom, "ValidationState")) liens.Add(("ValidationState", "ValidationState"));
            // Animations : propriétés attachées, disponibles sur
            // tous les contrôles, donc lien sur toutes les pages.
            liens.Add(("Animations", "Animations"));
            return liens;
        }

        private void RemplirLiensPartages(string nom)
        {
            if (!_navControles.Contains(nom) || !_liensRemplis.Add(nom)) return;
            if (FindName("liens_" + nom) is not TextBlock hote) return;
            bool premier = true;
            foreach (var (page, texte) in LiensPourControle(nom))
            {
                if (!premier) hote.Inlines.Add(new Run("  ·  "));
                premier = false;
                var run = new Run(texte);
                var lien = new Hyperlink(run) { Tag = page };
                lien.Click += LienPage_Click;
                hote.Inlines.Add(lien);
            }
        }

        // v54 (V15) : première visite d'une page — on prépare ce que
        // le constructeur préparait avant pour toutes les pages d'un
        // coup (listes des démos, images, câblages des playgrounds).
        // Appelé par ShowPage juste avant d'afficher la page :
        // l'état initial vu par l'utilisateur est le même qu'avant,
        // seul le moment de la préparation change.
        private void InitialiserPageSiPremiereVisite(string nom)
        {
            if (!_pagesInitialisees.Add(nom)) return;
            switch (nom)
            {
                case "ButtonCustom": InitialiserPageButton(); break;
                case "TextBoxCustom": InitialiserPageTextBox(); break;
                case "PasswordRevealCustom": InitialiserPagePasswordReveal(); break;
                case "SearchBoxCustom": InitialiserPageSearchBox(); break;
                case "ComboBoxCustom": InitialiserPageComboBox(); break;
                case "AutoCompleteBoxCustom": InitialiserPageAutoComplete(); break;
                case "ColorPickerCustom": InitialiserPageColorPicker(); break;
                case "SegmentedControlCustom": InitialiserPageSegmented(); break;
                case "RichTextBoxCustom": InitialiserPageRichTextBox(); break;
                case "ListBoxCustom": InitialiserPageListBox(); break;
                case "Neon": InitialiserPageNeon(); break;
                case "Rounded corners": InitialiserPageCoins(); break;
                case "Badge": InitialiserPageBadge(); break;
                case "Border": InitialiserPageBordure(); break;
                case "Watermark": InitialiserPageWatermark(); break;
                case "Data": InitialiserPageData(); break;
                case "ValidationState": InitialiserPageValidationState(); break;
                case "Animations": InitialiserPageAnimations(); break;
                case "Generator": InitialiserGenerateur(); break;
            }
        }

        private void InitialiserPageButton()
        {
            // Images des exemples : intégrées en base64 (voir ci-dessous).
            btnIconDemo.Icon = ImageDemo(DemoLoupeNoirBase64);
            btnIconDemo2.Icon = ImageDemo(DemoLoupeNoirBase64);
            btnIconDemo3.Icon = ImageDemo(DemoLoupeNoirBase64);
            btnIconDroiteDemo.Icon = ImageDemo(DemoLoupeNoirBase64);
        }

        private void InitialiserPageTextBox()
        {
            textClearIconDemo.ClearIcon = ImageDemo(DemoXBase64);
        }

        private void InitialiserPagePasswordReveal()
        {
            pwdRevealIconDemo.RevealImage = ImageDemo(DemoOeilOuvertBase64);
            pwdRevealIconDemo.HideImage = ImageDemo(DemoOeilFermeBase64);
        }

        private void InitialiserPageSearchBox()
        {
            searchIconDemo.SearchIcon = ImageDemo(DemoLoupeBase64);
            searchClearDemo.ClearIcon = ImageDemo(DemoXBase64);
            lstResultats.ItemsSource = _documents;
            // SearchBoxCustom : autocomplétion.
            searchAutoDemo.ItemsSource = _documents;
            searchAutoFiltreDemo.ItemsSource = _documents;
            searchAutoChoixDemo.ItemsSource = _documents;
            searchJournalDemo.ItemsSource = _documents;
            lstResultatsAuto.ItemsSource = _documents;
            // Cartes suggestions (re-vérification vitrine) : objets
            // pour DisplayMemberPath, villes pour les autres.
            searchDisplayDemo.ItemsSource = new List<Categorie>
            {
                new("Documents"), new("Images"), new("Code"), new("Notes")
            };
            searchMaxDemo.ItemsSource = _villes;
            // IMPL-SMALL début : SearchDelay (v61)
            searchDelay0Demo.ItemsSource = _villes;
            searchDelay400Demo.ItemsSource = _villes;
            searchDelayServiceDemo.ItemsSource = _villes;
            BrancherCompteurRefiltrages(searchDelay0Demo, txtRefiltrages0);
            BrancherCompteurRefiltrages(searchDelay400Demo, txtRefiltrages400);
            // IMPL-SMALL fin
            searchHauteurDemo.ItemsSource = _villes;
            searchOuvertDemo.ItemsSource = _villes;
            searchFondSuggDemo.ItemsSource = _villes;
            searchChoisiDemo.ItemsSource = _villes;
            searchMoletteDemo.ItemsSource = _villes;
        }

        private void InitialiserPageComboBox()
        {
            // ComboBox : les listes viennent d'ici (ItemsSource).
            string[] categories = { "Documents", "Images", "Code", "Notes" };
            comboDemo1.ItemsSource = categories;
            comboDemo2.ItemsSource = categories;
            comboDemo5.ItemsSource = categories;
            comboDemo7.ItemsSource = categories;
            comboDemo12.ItemsSource = categories;
            comboDemo13.ItemsSource = categories;
            comboDemo14.ItemsSource = categories;
            comboDemo15.ItemsSource = categories;
            comboDemo16.ItemsSource = categories;
            // v59 : molette fermé + focusé (17) et WheelScrollEnabled (18).
            comboDemo17.ItemsSource = categories;
            comboDemo18.ItemsSource = _documents;
            if (comboEvenementsDemo != null) comboEvenementsDemo.ItemsSource = categories;
            // SelectedItem : on choisit un élément par le code (la liste doit
            // déjà être remplie, d'où l'ordre : ItemsSource puis SelectedItem).
            comboDemo13.SelectedItem = categories[2]; // « Code »
            // Les 3 démos de couleurs de sélection ont « Images » choisi :
            // ouvre la liste pour voir la ligne choisie.
            comboDemo14.SelectedItem = categories[1];
            comboDemo15.SelectedItem = categories[1];
            comboDemo16.SelectedItem = categories[1];
            comboDemo6.ItemsSource = _documents;
            comboDemo3.ItemsSource = new List<Categorie>
            {
                new("Documents"), new("Images"), new("Code"), new("Notes")
            };
            // v56 : SelectedIndex (mêmes catégories) et
            // SelectedValuePath / SelectedValue (objets avec Id :
            // SelectedValue = 20 choisit « Images »).
            comboIndexDemo.ItemsSource = categories;
            var categoriesId = new List<CategorieId>
            {
                new(10, "Documents"), new(20, "Images"), new(30, "Code"), new(40, "Notes")
            };
            comboValuePathDemo.ItemsSource = categoriesId;
            comboValueDemo.ItemsSource = categoriesId;
            comboValuePathDemo.SelectedValue = 20;
            // v58 : Text bindable (éditable).
            comboTextDemo.ItemsSource = categories;
            // ExposeItemsToAutomationWhenClosed : 2 000 documents,
            // opt-in faux posé en XAML ; le bouton bascule à chaud
            // et le texte montre le compte d'enfants UIA fermé.
            var documents2000 = new List<string>(2000);
            for (int i = 1; i <= 2000; i++) documents2000.Add("Document " + i);
            comboExpositionDemo.ItemsSource = documents2000;
            ActualiserExpositionDemo();
        }

        private void InitialiserPageListBox()
        {
            // v56 : ItemBadgeTextPath — chaque ligne porte sa
            // pastille (texte, point si vide, rien si null).
            lstBadgeDemo.ItemsSource = new List<ElementBadge>
            {
                new("Documents", "3"),
                new("Images", ""),
                new("Code", null),
                new("Notes", "99+")
            };
            // IMPL-SMALL début : EmptyContentTemplate (v61) —
            // l'objet de données rendu par le template de la carte.
            lstVideTemplateDemo.EmptyContent = new Categorie("Aucun résultat");
            // IMPL-SMALL fin
        }

        private void InitialiserPageRichTextBox()
        {
            // v56 : SilentUpdate — TextChanged est un événement CLR
            // (pas routé), il se branche en code, pas en XAML.
            richSilencieux.TextChanged += RichSilencieux_TextChanged;
            // Texte de départ posé en silence : le compteur part à 0.
            using (SilentUpdate.Begin())
            {
                richSilencieux.Text = "Tape ici, ou clique un bouton.";
            }
            ActualiserSilencieux();
        }

        private void InitialiserPageAutoComplete()
        {
            // AutoCompleteBoxCustom : les listes viennent d'ici (ItemsSource).
            autoDemoDefaut.ItemsSource = _villes;
            autoMoletteDemo.ItemsSource = _villes;
            autoDemoText.ItemsSource = _villes;
            autoDemoItems.ItemsSource = _villes;
            autoDemoDisplay.ItemsSource = new List<Categorie>
            {
                new("Documents"), new("Images"), new("Code"), new("Notes")
            };
            autoDemoFiltreContient.ItemsSource = _villes;
            autoDemoFiltreCommence.ItemsSource = _villes;
            autoDemoMax.ItemsSource = _villes;
            // IMPL-SMALL début : SearchDelay (v61)
            autoDelayDemo.ItemsSource = _villes;
            BrancherCompteurRefiltrages(autoDelayDemo, txtAutoRefiltrages);
            // IMPL-SMALL fin
            autoDemoOuvert.ItemsSource = _villes;
            autoDemoChoix.ItemsSource = _villes;
            autoDemoFondSugg.ItemsSource = _villes;
            autoDemoTexteSugg.ItemsSource = _villes;
            autoDemoChoisi.ItemsSource = _villes;
            autoDemoHauteur.ItemsSource = _villes;
            autoDemoVilles.ItemsSource = _villes;
            autoJournalDemo.ItemsSource = _villes;
            autoDemoLangages.ItemsSource = _langages;
            // Les cartes Watermark / WatermarkColor / CornerRadius /
            // FocusedBorderBrush / Neon / NeonColor / NeonRadius n'ont pas
            // d'ItemsSource : sans liste, ce sont des TextBox normaux.
        }

        private void InitialiserPageColorPicker()
        {
            // Palette prédéfinie custom de l'exemple PresetColors du
            // ColorPicker (4 couleurs seulement, la palette par défaut en
            // a 16).
            colorDemoPalette.PresetColors = new ObservableCollection<Color>
            {
                Colors.Red, Colors.Green, Colors.Blue, Colors.Yellow
            };
        }

        private void InitialiserPageSegmented()
        {
            // SegmentedControlCustom (v56) : les libellés des cartes
            // vivent en XAML (SegmentedItem Text="…", Text est une
            // DependencyProperty depuis la v56) — textes français en
            // dur depuis la v59, aucune reconstruction.
            // ItemsSource : SegmentedItem en ressources XAML (x:Key),
            // assignés par FindResource.
            segItemsSourceDemo.ItemsSource = new[]
            {
                (SegmentedItem)FindResource("segResTous"),
                (SegmentedItem)FindResource("segResActifs"),
                (SegmentedItem)FindResource("segResArchives")
            };
            segDisplayDemo.ItemsSource = new List<Categorie>
            {
                new("Documents"), new("Images"), new("Code"), new("Notes")
            };
            // SelectedItem : « Mois » choisi en code (l'item nommé
            // en XAML) — SelectedIndex suit tout seul.
            segSelectedItemDemo.SelectedItem = segItemMois;
            // Filtre de liste (cas d'utilisation) : lstTaches et
            // txtFiltreStatut sont posés par ActualiserFiltreStatut
            // (ActualiserTextesDynamiques), dès le démarrage.
        }

        private void InitialiserPageNeon()
        {
            // Câblage en code (comme navSearch / les listes de navigation) : le compilateur
            // XAML ne résout pas TextChanged / SelectionChanged sur ces
            // contrôles custom quand l'événement vient de la base WPF.
            neonListe.ItemsSource = _controlesNeon.ToList();
            neonListe.SelectedIndex = 0;
            neonSearch.TextChanged += NeonSearch_TextChanged;
            neonListe.SelectionChanged += NeonListe_SelectionChanged;
            neonRayon.ValueChanged += (s, e) => MajNeon();
        }

        private void InitialiserPageCoins()
        {
            coinsListe.ItemsSource = _controlesCoins.ToList();
            coinsListe.SelectedIndex = 0;
            coinsSearch.TextChanged += CoinsSearch_TextChanged;
            coinsListe.SelectionChanged += CoinsListe_SelectionChanged;
            coinsRayon.ValueChanged += (s, e) => MajCoins();
            coinsHG.ValueChanged += (s, e) => MajCoins();
            coinsHD.ValueChanged += (s, e) => MajCoins();
            coinsBD.ValueChanged += (s, e) => MajCoins();
            coinsBG.ValueChanged += (s, e) => MajCoins();
        }

        private void InitialiserPageBadge()
        {
            // Branchés en code sur SelectionChanged / ValueChanged
            // (v54 : les événements existent maintenant sur
            // ComboBoxCustom et NumericUpDownCustom).
            badgeListe.ItemsSource = _controlesBadge.ToList();
            badgeListe.SelectedIndex = 0;
            badgeSearch.TextChanged += BadgeSearch_TextChanged;
            badgeListe.SelectionChanged += BadgeListe_SelectionChanged;
            badgePosition.ItemsSource = new[] { "TopRight", "TopLeft", "BottomRight", "BottomLeft" };
            badgePosition.SelectionChanged += (s, e) => MajBadge();
            badgePosition.SelectedItem = "TopRight";
            badgeEpaisseur.ValueChanged += (s, e) => MajBadge();
        }

        private void InitialiserPageBordure()
        {
            bordureListe.ItemsSource = _tousControlesPartages.ToList();
            bordureListe.SelectedIndex = 0;
            bordureSearch.TextChanged += BordureSearch_TextChanged;
            bordureListe.SelectionChanged += BordureListe_SelectionChanged;
            bordureEpaisseur.ValueChanged += (s, e) => MajBordure();
        }

        private void InitialiserPageWatermark()
        {
            watermarkListe.ItemsSource = _controlesWatermark.ToList();
            watermarkListe.SelectedIndex = 0;
            watermarkSearch.TextChanged += WatermarkSearch_TextChanged;
            watermarkListe.SelectionChanged += WatermarkListe_SelectionChanged;
        }

        private void InitialiserPageData()
        {
            // Branché en code sur SelectionChanged (v54 : l'événement
            // existe maintenant sur ComboBoxCustom).
            filtreCategorie.ItemsSource = new[] { "All", "Fruits", "Vegetables" };
            filtreCategorie.SelectionChanged += (s, e) => FiltrerCategorie();
            filtreCategorie.SelectedItem = "All";
            DataHelper.DataChanged += SilencieuxDemo_DataChanged;
        }

        // Pose une propriété par son nom, en trouvant le champ statique
        // <Nom>Property sur le type (ou ses bases). Sert aux playgrounds.
        // Ne fait rien si le contrôle n'a pas cette propriété.
        private static void AppliquerPropriete(DependencyObject controle, string nom, object? valeur)
        {
            FieldInfo? champ = controle.GetType().GetField(
                nom + "Property",
                BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
            if (champ?.GetValue(null) is DependencyProperty dp)
                controle.SetValue(dp, valeur);
            else
                // v58 : ne plus masquer les no-op en développement
                // (les listes sont dérivées par réflexion, un échec
                // ici signale une vraie dérive).
                System.Diagnostics.Debug.Assert(false,
                    "AppliquerPropriete : DP absente " + nom + " sur " + controle.GetType().Name);
        }

        private static string Hex(Color couleur) =>
            $"#{couleur.A:X2}{couleur.R:X2}{couleur.G:X2}{couleur.B:X2}";

        private static string XmlAttr(string texte) => texte.Replace("\"", "&quot;");

        // Attributs de la démo (contenu / texte) dans le XAML généré : juste
        // de quoi voir le contrôle, les réglages de la propriété suivent.
        private static string AttributsDemo(Control controle)
        {
            string attrs = string.Empty;
            if (controle is ContentControl contenu && contenu.Content is string texte)
                attrs += $" Content=\"{XmlAttr(texte)}\"";
            if (controle is TextBoxCustom champ && !string.IsNullOrEmpty(champ.Text))
                attrs += $" Text=\"{XmlAttr(champ.Text)}\"";
            // v59 (lot 3) : le mot de passe réel n'est JAMAIS
            // sérialisé dans le XAML généré (ni affiché, ni
            // journalisé). Password est une propriété CLR non
            // bindable : le code généré le laisse à poser en code
            // (voir le commentaire ajouté par XamlGenere).
            return attrs;
        }

        private static string XamlGenere(Control controle, string attributs)
        {
            string xaml = $"<{controle.GetType().Name}{AttributsDemo(controle)} {attributs} />";
            // Champs mot de passe (v59, lot 3) : Password ne se
            // pose pas en attribut généré — un commentaire dit
            // où le lire (code, PasswordChanged, SecurePassword).
            if (controle is PasswordBoxCustom || controle is PasswordRevealCustom)
                xaml += "\n<!-- Password : pose et lecture en code (PasswordChanged, SecurePassword, Clear) — jamais sérialisé ici -->";
            return xaml;
        }

        // Panneau de lignes de démonstration (v58) : textes français
        // (« Ligne {0} »), en noir pour rester lisibles sur la scène
        // claire du générateur comme sur les fonds des playgrounds.
        private static StackPanel PanneauLignesDemo(int nombre)
        {
            var panneau = new StackPanel();
            for (int i = 1; i <= nombre; i++)
                panneau.Children.Add(new TextBlock
                {
                    Text = string.Format("Ligne {0}", i),
                    Foreground = Brushes.Black,
                    Margin = new Thickness(0, 0, 0, 2),
                });
            return panneau;
        }

        // Contenu de démonstration (v58) : le minimum visible pour
        // comparer — textes, items, onglets, lignes, tags. Appliqué
        // à la démo ET au témoin du générateur : le contenu n'est
        // pas un réglage de style, les propriétés de contenu égales
        // des deux côtés sortent du code généré. Les valeurs de
        // présentation (Value 50, page 3...) restent côté démo,
        // dans CreerControleDemo.
        private static void AppliquerContenuDemo(Control controle, string nom)
        {
            switch (nom)
            {
                case "ButtonCustom": ((ButtonCustom)controle).Content = "Exemple"; break;
                case "CheckBoxCustom": ((CheckBoxCustom)controle).Content = "Exemple"; break;
                case "CardCustom":
                    ((CardCustom)controle).Title = "Exemple";
                    ((CardCustom)controle).Content = PanneauLignesDemo(3);
                    break;
                case "ListBoxCustom":
                    ((ListBoxCustom)controle).ItemsSource = new[] { "One", "Two", "Three" };
                    break;
                case "TextBoxCustom": ((TextBoxCustom)controle).Text = "Exemple"; break;
                case "PasswordBoxCustom": ((PasswordBoxCustom)controle).Password = "Exemple"; break;
                case "PasswordRevealCustom": ((PasswordRevealCustom)controle).Password = "Exemple"; break;
                case "SearchBoxCustom": ((SearchBoxCustom)controle).Watermark = "Rechercher..."; break;
                case "ComboBoxCustom":
                    ((ComboBoxCustom)controle).ItemsSource = new[] { "One", "Two", "Three" };
                    ((ComboBoxCustom)controle).SelectedItem = "One";
                    break;
                case "RadioButtonCustom": ((RadioButtonCustom)controle).Content = "Exemple"; break;
                case "TabControlCustom":
                    ((TabControlCustom)controle).Items.Add(new TabItem
                    {
                        Header = string.Format("Onglet {0}", 1),
                        Content = new TextBlock { Text = string.Format("Contenu {0}", 1), Foreground = Brushes.Black, Margin = new Thickness(10) },
                    });
                    ((TabControlCustom)controle).Items.Add(new TabItem
                    {
                        Header = string.Format("Onglet {0}", 2),
                        Content = new TextBlock { Text = string.Format("Contenu {0}", 2), Foreground = Brushes.Black, Margin = new Thickness(10) },
                    });
                    break;
                case "ExpanderCustom":
                    ((ExpanderCustom)controle).Header = "Exemple";
                    ((ExpanderCustom)controle).IsExpanded = true;
                    ((ExpanderCustom)controle).Content = new TextBlock { Text = "Contenu déplié", Foreground = Brushes.Black };
                    break;
                case "TagBoxCustom":
                    AppliquerPropriete(controle, "Tags", new ObservableCollection<string> { "One", "Two" });
                    break;
                case "ToastCustom":
                    ((ToastCustom)controle).Title = "Info";
                    ((ToastCustom)controle).Message = "Message d'information.";
                    break;
                case "AutoCompleteBoxCustom":
                    ((AutoCompleteBoxCustom)controle).ItemsSource = new[] { "Apple", "Banana", "Orange" };
                    break;
                case "SegmentedControlCustom":
                    ((SegmentedControlCustom)controle).ItemsSource = new[] { "One", "Two", "Three" };
                    break;
                case "ScrollViewerCustom":
                    // 20 lignes : le contenu déborde, la barre paraît ;
                    // le Padding décolle la barre du texte.
                    ((ScrollViewerCustom)controle).Content = PanneauLignesDemo(20);
                    ((ScrollViewerCustom)controle).Padding = new Thickness(0, 0, 8, 0);
                    break;
                case "RichTextBoxCustom":
                    ((RichTextBoxCustom)controle).Text = "Bonjour le monde. Sélectionne ce texte et essaie la barre d'outils.";
                    break;
                // DividerCustom : aucun contenu — le défaut est la
                // ligne seule, sans texte (v58 : plus de preset « ou »).
            }
        }

        // Crée un contrôle par son nom, avec le contenu de
        // démonstration et des valeurs de présentation pour que la
        // démo soit visible. tailleAffichage (v58) : vrai pour les
        // playgrounds (Width 240 d'affichage, sauf Pagination qui
        // garde sa largeur naturelle — 240 la croppait) ; faux
        // pour le générateur, où l'hôte donne la taille sans
        // toucher aux DP (avant, un ClearValue(Width) effaçait
        // aussi le 120x120 du CircularProgressBar).
        private static Control? CreerControleDemo(string nom, bool tailleAffichage = true)
        {
            Type? type = Type.GetType("CustomObjectWPF.Model." + nom + ", CustomObjectWPF");
            if (type == null || Activator.CreateInstance(type) is not Control controle) return null;
            AppliquerContenuDemo(controle, nom);
            switch (nom)
            {
                case "ButtonCustom": if (tailleAffichage) controle.Height = 42; break;
                case "SliderCustom": ((SliderCustom)controle).Value = 50; break;
                case "ListBoxCustom": if (tailleAffichage) controle.Height = 120; break;
                case "NumericUpDownCustom": ((NumericUpDownCustom)controle).Value = 5; break;
                case "ProgressBarCustom": ((ProgressBarCustom)controle).Value = 60; break;
                case "CircularProgressBarCustom": ((CircularProgressBarCustom)controle).Value = 60; break;
                case "RatingCustom": ((RatingCustom)controle).Value = 3; break;
                case "ToastCustom": ((ToastCustom)controle).IsOpen = true; break;
                case "ScrollViewerCustom": if (tailleAffichage) controle.Height = 120; break;
                case "RangeSliderCustom":
                    ((RangeSliderCustom)controle).LowerValue = 20;
                    ((RangeSliderCustom)controle).UpperValue = 80;
                    break;
                case "PaginationCustom":
                    ((PaginationCustom)controle).TotalPages = 10;
                    ((PaginationCustom)controle).CurrentPage = 3;
                    break;
            }
            if (tailleAffichage)
            {
                if (nom != "PaginationCustom") controle.Width = 240;
                controle.HorizontalAlignment = HorizontalAlignment.Center;
            }
            return controle;
        }

        // Témoin du générateur (v58) : le même contrôle, avec le
        // même contenu, sans aucune valeur de présentation — visible
        // au lieu d'être un contrôle nu (bouton sans texte, listes
        // vides, onglets absents...). Toast reste fermé (son vrai
        // défaut) ; l'hôte affiche la mention explicative.
        private static Control? CreerTemoinGen(string nom)
        {
            Type? type = Type.GetType("CustomObjectWPF.Model." + nom + ", CustomObjectWPF");
            if (type == null || Activator.CreateInstance(type) is not Control controle) return null;
            AppliquerContenuDemo(controle, nom);
            return controle;
        }

        // ----- Néon -----

        private void MajNeon()
        {
            // RA6.1 : ValueChanged peut partir pendant l'initialisation.
            if (neonDemo == null || neonOn == null || neonCouleur == null
                || neonRayon == null || neonXaml == null) return;
            if (neonDemo.Content is not Control controle) return;
            // v58 : plus d'exclusion pour PaginationCustom — la
            // librairie a été corrigée en v53 (la couche néon est
            // une sœur des boutons, elle ne les floute plus) ;
            // l'exclusion vitrine était périmée et rendait le
            // réglage Néon sans effet sur ce seul contrôle.
            bool neonActif = neonOn.IsChecked == true;
            AppliquerPropriete(controle, "Neon", neonActif);
            AppliquerPropriete(controle, "NeonColor", neonCouleur.SelectedColor);
            AppliquerPropriete(controle, "NeonRadius", neonRayon.Value);
            neonXaml.Text = XamlGenere(controle,
                $"Neon=\"{neonActif}\" NeonColor=\"{Hex(neonCouleur.SelectedColor)}\" NeonRadius=\"{neonRayon.Value:0.#}\"");
        }

        private void NeonReglage_Changed(object sender, RoutedEventArgs e) => MajNeon();

        private void NeonSearch_TextChanged(object sender, RoutedEventArgs e)
        {
            string filtre = neonSearch.Text ?? string.Empty;
            neonListe.ItemsSource = _controlesNeon
                .Where(n => n.Contains(filtre, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        private void NeonListe_SelectionChanged(object sender, RoutedEventArgs e)
        {
            if (neonListe.SelectedItem is string nom) ChoisirDemoNeon(nom);
        }

        private void ChoisirDemoNeon(string nom)
        {
            if (CreerControleDemo(nom) is not Control controle) return;
            neonDemo.Content = controle;
            MajNeon();
        }

        // ----- Coins arrondis -----

        private void MajCoins()
        {
            // RA6.1 : ValueChanged peut partir pendant l'initialisation.
            if (coinsDemo == null || coinsDifferents == null || coinsQuatre == null
                || coinsRayon == null || coinsHG == null || coinsHD == null
                || coinsBD == null || coinsBG == null || coinsXaml == null) return;
            if (coinsDemo.Content is not Control controle) return;
            // v58 : formes fixes par conception (pilule / cercle) —
            // aucun réglage ne s'applique, la note l'explique et le
            // XAML généré ne promet plus un CornerRadius sans effet.
            bool differents = coinsDifferents.IsChecked == true;
            coinsQuatre.Visibility = differents ? Visibility.Visible : Visibility.Collapsed;
            CornerRadius coins = differents
                ? new CornerRadius(coinsHG.Value, coinsHD.Value, coinsBD.Value, coinsBG.Value)
                : new CornerRadius(coinsRayon.Value);
            // Correspondance (v58) : CornerRadius directe — depuis
            // la v58, SliderCustom / TabControlCustom /
            // DividerCustom / ScrollViewerCustom la possèdent et
            // elle prime sur leurs réglages fins (Track/Thumb,
            // TabCornerRadius, ScrollBar*) quand
            // elle est posée ; le XAML généré affiche donc le vrai
            // nom partout.
            AppliquerPropriete(controle, "CornerRadius", coins);
            string texte = differents
                ? $"{coinsHG.Value:0.#},{coinsHD.Value:0.#},{coinsBD.Value:0.#},{coinsBG.Value:0.#}"
                : $"{coinsRayon.Value:0.#}";
            coinsXaml.Text = XamlGenere(controle, $"CornerRadius=\"{texte}\"");
        }

        private void CoinsReglage_Changed(object sender, RoutedEventArgs e) => MajCoins();

        private void CoinsSearch_TextChanged(object sender, RoutedEventArgs e)
        {
            string filtre = coinsSearch.Text ?? string.Empty;
            coinsListe.ItemsSource = _controlesCoins
                .Where(n => n.Contains(filtre, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        private void CoinsListe_SelectionChanged(object sender, RoutedEventArgs e)
        {
            if (coinsListe.SelectedItem is string nom) ChoisirDemoCoins(nom);
        }

        private void ChoisirDemoCoins(string nom)
        {
            if (CreerControleDemo(nom) is not Control controle) return;
            // v58 : montrer ce que le rayon change — Divider avec
            // un texte (sinon pas de pastille à arrondir),
            // ScrollViewer avec fond + bordure (sinon le cadre
            // arrondi est invisible sur fond transparent).
            if (controle is DividerCustom separateur)
                separateur.Text = "ou";
            // Lot 4 : CheckBox — case de 28 px dans l'exemple
            // partagé, sinon le rayon par défaut (8) dépasse la
            // moitié de la case de 14 px et elle paraît
            // entièrement ronde (full arrondi) au lieu de
            // montrer des coins arrondis.
            if (controle is CheckBoxCustom caseDemo)
                caseDemo.BoxSize = 28;
            if (controle is ScrollViewerCustom zone)
            {
                zone.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFF2F2F2"));
                zone.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF555555"));
                zone.BorderThickness = new Thickness(1);
                zone.Height = 180;
            }
            coinsDemo.Content = controle;
            MajCoins();
        }

        // ----- Badge -----

        private void MajBadge()
        {
            // RA6.1 : ValueChanged / SelectionChanged peuvent partir
            // pendant l'initialisation.
            if (badgeDemo == null || badgeTexte == null || badgePosition == null
                || badgeFond == null || badgeTexteCouleur == null
                || badgeEpaisseur == null || badgeBordure == null
                || badgeXaml == null) return;
            if (badgeDemo.Content is not Control controle) return;
            AppliquerPropriete(controle, "BadgeText", badgeTexte.Text ?? string.Empty);
            if (Enum.TryParse<BadgePosition>(badgePosition.SelectedItem as string, out BadgePosition position))
                AppliquerPropriete(controle, "BadgePosition", position);
            AppliquerPropriete(controle, "BadgeBackground", new SolidColorBrush(badgeFond.SelectedColor));
            AppliquerPropriete(controle, "BadgeForeground", new SolidColorBrush(badgeTexteCouleur.SelectedColor));
            AppliquerPropriete(controle, "BadgeBorderThickness", new Thickness(badgeEpaisseur.Value));
            AppliquerPropriete(controle, "BadgeBorderBrush", new SolidColorBrush(badgeBordure.SelectedColor));
            badgeXaml.Text = XamlGenere(controle,
                $"BadgeText=\"{XmlAttr(badgeTexte.Text ?? string.Empty)}\" BadgePosition=\"{badgePosition.SelectedItem}\" BadgeBackground=\"{Hex(badgeFond.SelectedColor)}\" BadgeForeground=\"{Hex(badgeTexteCouleur.SelectedColor)}\" BadgeBorderThickness=\"{badgeEpaisseur.Value:0.#}\" BadgeBorderBrush=\"{Hex(badgeBordure.SelectedColor)}\"");
        }

        private void BadgeReglage_Changed(object sender, RoutedEventArgs e) => MajBadge();

        private void BadgeSearch_TextChanged(object sender, RoutedEventArgs e)
        {
            string filtre = badgeSearch.Text ?? string.Empty;
            badgeListe.ItemsSource = _controlesBadge
                .Where(n => n.Contains(filtre, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        private void BadgeListe_SelectionChanged(object sender, RoutedEventArgs e)
        {
            if (badgeListe.SelectedItem is string nom) ChoisirDemoBadge(nom);
        }

        private void ChoisirDemoBadge(string nom)
        {
            if (CreerControleDemo(nom) is not Control controle) return;
            badgeDemo.Content = controle;
            MajBadge();
        }

        // ----- Bordure -----

        private void MajBordure()
        {
            // RA6.1 : ValueChanged peut partir pendant l'initialisation.
            if (bordureDemo == null || bordureCouleur == null
                || bordureEpaisseur == null || bordureFocusLigne == null
                || bordureFocus == null || bordureXaml == null) return;
            if (bordureDemo.Content is not Control controle) return;
            AppliquerPropriete(controle, "BorderBrush", new SolidColorBrush(bordureCouleur.SelectedColor));
            AppliquerPropriete(controle, "BorderThickness", new Thickness(bordureEpaisseur.Value));
            bool aFocus = _champsFocus.Contains(controle.GetType().Name);
            bordureFocusLigne.Visibility = aFocus ? Visibility.Visible : Visibility.Collapsed;
            string attributs = $"BorderBrush=\"{Hex(bordureCouleur.SelectedColor)}\" BorderThickness=\"{bordureEpaisseur.Value:0.#}\"";
            if (aFocus)
            {
                AppliquerPropriete(controle, "FocusedBorderBrush", new SolidColorBrush(bordureFocus.SelectedColor));
                attributs += $" FocusedBorderBrush=\"{Hex(bordureFocus.SelectedColor)}\"";
            }
            bordureXaml.Text = XamlGenere(controle, attributs);
        }

        private void BordureReglage_Changed(object sender, RoutedEventArgs e) => MajBordure();

        private void BordureSearch_TextChanged(object sender, RoutedEventArgs e)
        {
            string filtre = bordureSearch.Text ?? string.Empty;
            bordureListe.ItemsSource = _tousControlesPartages
                .Where(n => n.Contains(filtre, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        private void BordureListe_SelectionChanged(object sender, RoutedEventArgs e)
        {
            if (bordureListe.SelectedItem is string nom) ChoisirDemoBordure(nom);
        }

        private void ChoisirDemoBordure(string nom)
        {
            if (CreerControleDemo(nom) is not Control controle) return;
            bordureDemo.Content = controle;
            MajBordure();
        }

        // ----- Watermark -----

        private void MajWatermark()
        {
            // RA6.1 : ColorChanged peut partir pendant l'initialisation.
            if (watermarkDemo == null || watermarkTexte == null
                || watermarkCouleur == null || watermarkXaml == null) return;
            if (watermarkDemo.Content is not Control controle) return;
            string texte = watermarkTexte.Text ?? string.Empty;
            // v58 : ColorPicker n'a pas Watermark — son texte
            // d'aide s'appelle HexWatermark (champ Hex) ; appliquer
            // Watermark/WatermarkColor était un no-op silencieux.
            bool hex = controle is ColorPickerCustom;
            if (watermarkNoteHex != null)
                watermarkNoteHex.Visibility = hex ? Visibility.Visible : Visibility.Collapsed;
            if (hex)
            {
                AppliquerPropriete(controle, "HexWatermark", texte);
                AppliquerPropriete(controle, "HexWatermarkColor", new SolidColorBrush(watermarkCouleur.SelectedColor));
                watermarkXaml.Text = XamlGenere(controle,
                    $"HexWatermark=\"{XmlAttr(texte)}\" HexWatermarkColor=\"{Hex(watermarkCouleur.SelectedColor)}\"");
            }
            else
            {
                AppliquerPropriete(controle, "Watermark", texte);
                AppliquerPropriete(controle, "WatermarkColor", new SolidColorBrush(watermarkCouleur.SelectedColor));
                watermarkXaml.Text = XamlGenere(controle,
                    $"Watermark=\"{XmlAttr(texte)}\" WatermarkColor=\"{Hex(watermarkCouleur.SelectedColor)}\"");
            }
        }

        private void WatermarkReglage_Changed(object sender, RoutedEventArgs e) => MajWatermark();

        private void WatermarkSearch_TextChanged(object sender, RoutedEventArgs e)
        {
            string filtre = watermarkSearch.Text ?? string.Empty;
            watermarkListe.ItemsSource = _controlesWatermark
                .Where(n => n.Contains(filtre, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        private void WatermarkListe_SelectionChanged(object sender, RoutedEventArgs e)
        {
            if (watermarkListe.SelectedItem is string nom) ChoisirDemoWatermark(nom);
        }

        private void ChoisirDemoWatermark(string nom)
        {
            if (CreerControleDemo(nom) is not Control controle) return;
            watermarkDemo.Content = controle;
            MajWatermark();
        }

        // ===== Data: the 10 utility cards (v47) =====

        private void VerifierRequis_Click(object sender, RoutedEventArgs e)
        {
            var requis = DataHelper.FindByData(this, "requis", "oui");
            var vides = requis.OfType<TextBoxCustom>()
                .Where(t => string.IsNullOrWhiteSpace(t.Text))
                .Select(t => t.Watermark ?? "?").ToList();
            txtRequisResultat.Text = vides.Count == 0
                ? string.Format("Tous les champs obligatoires sont remplis ({0} vérifiés).", requis.Count)
                : "Manquant : " + string.Join(", ", vides) + ".";
        }

        private void ColorerParData(string nom, string valeur, Brush fond)
        {
            foreach (DependencyObject el in DataHelper.FindByData(this, nom, valeur))
                if (el is Control controle) controle.Background = fond;
        }

        private void ColorerPriorites_Click(object sender, RoutedEventArgs e)
        {
            ColorerParData("priorite", "haute", new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFE53935")));
            ColorerParData("priorite", "moyenne", new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFFB8C00")));
            ColorerParData("priorite", "basse", new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF43A047")));
            txtPrioResultat.Text = "Coloré : haute = rouge, moyenne = orange, basse = vert.";
        }

        private void BasculerGroupe_Click(object sender, RoutedEventArgs e)
        {
            bool actif = optActif.IsChecked == true;
            foreach (DependencyObject el in DataHelper.FindByData(this, "groupe", "options"))
                if (el is UIElement u) u.IsEnabled = actif;
            // Au chargement, le Checked part pendant InitializeComponent,
            // avant que txtOptResultat existe (déclaré après optActif) :
            // on ne touche pas au texte, qui affiche déjà le bon état par
            // défaut (t0845, « actif », puisque IsChecked vaut True).
            if (txtOptResultat != null)
                txtOptResultat.Text = actif
                    ? "Le groupe est actif : 3 contrôles."
                    : "Le groupe est désactivé : 3 contrôles.";
        }

        private void FiltrerCategorie()
        {
            // RA6.1 : SelectionChanged peut partir pendant l'initialisation.
            if (filtreCategorie == null || txtFiltreResultat == null) return;
            string choix = filtreCategorie.SelectedItem as string ?? "All";
            string? categorie = choix switch { "Fruits" => "fruit", "Vegetables" => "legume", _ => null };
            foreach (DependencyObject el in DataHelper.FindByDataName(this, "categorie"))
                if (el is UIElement u)
                    u.Visibility = categorie == null || DataHelper.GetDataValue(el, "categorie") == categorie
                        ? Visibility.Visible : Visibility.Collapsed;
            int visibles = DataHelper.FindByDataName(this, "categorie")
                .Count(el => el is UIElement u && u.Visibility == Visibility.Visible);
            txtFiltreResultat.Text = categorie == null
                ? "Toutes les catégories : 4 éléments."
                : string.Format("Catégorie {0} : {1} élément(s).", choix, visibles);
        }

        private void RetrouverId_Click(object sender, RoutedEventArgs e)
        {
            foreach (DependencyObject el in DataHelper.FindByDataName(this, "id"))
                if (el is ButtonCustom b) b.BadgeText = null;
            string id = idSaisi.Text?.Trim() ?? string.Empty;
            var trouves = DataHelper.FindByData(this, "id", id);
            if (trouves.Count == 1 && trouves[0] is ButtonCustom trouve)
            {
                trouve.BadgeText = "✓";
                txtIdResultat.Text = string.Format("Trouvé : {0} (id {1}).", DataHelper.GetDataValue(trouve, "nom") ?? string.Empty, id);
            }
            else
                txtIdResultat.Text = string.Format("Aucun objet avec l'id « {0} » (essaie 101, 102 ou 103).", id);
        }

        private void BasculerFavori_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not ButtonCustom bouton) return;
            bool estFavori = DataHelper.GetDataValue(bouton, "favori") == "oui";
            DataHelper.SetDataValue(bouton, "favori", estFavori ? "non" : "oui");
            bouton.BadgeText = estFavori ? null : "★";
            var favoris = DataHelper.FindByData(this, "favori", "oui");
            txtFavResultat.Text = favoris.Count == 0 ? "Aucun favori."
                : string.Format("{0} favori(s) : ", favoris.Count) + string.Join(", ", favoris.Select(el => DataHelper.GetDataValue(el, "nom") ?? "?")) + ".";
        }

        private void CompterFavoris_Click(object sender, RoutedEventArgs e)
        {
            var favoris = DataHelper.FindByData(this, "favori", "oui");
            txtFavResultat.Text = favoris.Count == 0 ? "Aucun favori."
                : string.Format("{0} favori(s) : ", favoris.Count) + string.Join(", ", favoris.Select(el => DataHelper.GetDataValue(el, "nom") ?? "?")) + ".";
        }

        private void ChangerPriorite_Click(object sender, RoutedEventArgs e)
        {
            string actuelle = DataHelper.GetDataValue(btnSuivi, "priorite") ?? "1";
            string suivante = actuelle switch { "1" => "2", "2" => "3", _ => "1" };
            DataHelper.SetDataValue(btnSuivi, "priorite", suivante);
            // Le texte est mis à jour par SuiviDataChanged (événement DataChanged).
        }

        private void SuiviDataChanged(object? sender, DataChangedEventArgs e)
        {
            if (e.Element != btnSuivi || e.Name != "priorite") return;
            txtSuiviResultat.Text = string.Format("La donnée « priorite » est passée de {0} à {1}.", e.OldValue ?? string.Empty, e.NewValue ?? string.Empty);
        }

        private void DataOutils_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button bouton || bouton.Tag is not string action) return;
            switch (action)
            {
                case "set": DataHelper.SetDataValue(btnOutils, "priorite", "5"); break;
                case "remove": DataHelper.RemoveDataValue(btnOutils, "priorite"); break;
                case "clear": DataHelper.ClearDataValues(btnOutils); break;
            }
            var donnees = DataHelper.GetAllData(btnOutils);
            txtOutilsResultat.Text = donnees.Count == 0
                ? "Plus aucune donnée sur ce bouton."
                : string.Format("{0} donnée(s) : ", donnees.Count) + string.Join(" ; ", donnees.Select(kv => kv.Key + "=" + kv.Value)) + ".";
        }

        private void ToutLire_Click(object sender, RoutedEventArgs e)
        {
            var donnees = DataHelper.GetAllData(btnLecture);
            txtLectureResultat.Text = donnees.Count == 0 ? "Aucune donnée."
                : string.Format("{0} données : ", donnees.Count) + string.Join(" ; ", donnees.Select(kv => kv.Key + "=" + kv.Value)) + ".";
        }

        private void TrouverParNom_Click(object sender, RoutedEventArgs e)
        {
            if (panneauParNom == null || txtParNomResultat == null) return;
            // Racine = le panneau de cette carte (sinon, tous les
            // boutons « groupe » de la page Data répondraient).
            var trouves = DataHelper.FindByDataName(panneauParNom, "groupe");
            var groupes = trouves.Select(el => DataHelper.GetDataValue(el, "groupe") ?? "?").Distinct().ToList();
            txtParNomResultat.Text = string.Format("{0} objet(s) ont une donnée « groupe », groupes : ", trouves.Count) +
                string.Join(", ", groupes) + ".";
        }


        // ===== Générateur XAML + C# (v48) =====

        // Un éditeur = une propriété modifiable du contrôle choisi.
        // Seules les propriétés avec un accesseur public en écriture et
        // un type éditable (voir GenreEditeurGen) ont un éditeur.
        private bool _genSilencieux;
        private Control? _genDemo;
        private Control? _genTemoin;
        private Type? _genType;
        private readonly List<(string Nom, DependencyProperty Dp)> _genDps = new();
        private readonly List<(string Nom, UIElement Ligne, string Section)> _genLignes = new();
        // Désabonnements des éditeurs (nombres, listes, dates, heures) :
        // on les exécute quand on reconstruit les éditeurs, sinon les
        // anciens éditeurs jetés resteraient abonnés (v54 : vrais
        // événements au lieu des descripteurs).
        private readonly List<Action> _genDesabonnements = new();
        // v58 : synchronisation aperçu → éditeurs/code. Chaque
        // éditeur enregistre comment se rafraîchir depuis la
        // valeur de la démo ; un abonnement par DP
        // (DependencyPropertyDescriptor) appelle le rafraîchisseur
        // + RegenererGen quand la démo change (clic Pagination,
        // glisser Slider, frappe, coercition...). Le drapeau
        // silencieux empêche les handlers d'éditeurs de
        // redéclencher pendant un rafraîchissement.
        private readonly Dictionary<DependencyProperty, Action<object?>> _genRafraichisseurs = new();
        private bool _genSynchroSilencieuse;
        // G1 (v53) : ces propriétés sont des tailles — un négatif n'a
        // pas de sens et plantait l'app (C2) quand on le tapait dans
        // le générateur. On borne à 0 au lieu de planter.
        private static readonly HashSet<string> _genSansNegatif = new()
        {
            "Width", "Height", "MinWidth", "MinHeight", "MaxWidth", "MaxHeight",
            "FontSize", "BarHeight", "RingThickness", "TrackHeight", "ThumbSize",
            "IconSize", "IconWidth", "BoxSize", "TabHeight", "PageButtonWidth",
            "PageButtonHeight", "ImageSize", "MaxDropDownHeight", "MaxTags",
            "MaxSuggestions", "MaxVisiblePages",
        };

        private void InitialiserGenerateur()
        {
            genListe.ItemsSource = _tousControlesPartages.ToList();
            genListe.SelectedIndex = 0;
            // Câblage en code (leçon v47) : le compilateur XAML ne résout
            // pas TextChanged / SelectionChanged sur ces contrôles custom
            // quand l'événement vient de la base WPF.
            genSearch.TextChanged += GenSearch_TextChanged;
            genListe.SelectionChanged += GenListe_SelectionChanged;
            genFiltre.TextChanged += GenFiltre_TextChanged;
        }

        private void GenSearch_TextChanged(object sender, RoutedEventArgs e)
        {
            string filtre = genSearch.Text ?? string.Empty;
            var noms = _tousControlesPartages
                .Where(n => n.Contains(filtre, StringComparison.OrdinalIgnoreCase)).ToList();
            genListe.ItemsSource = noms;
            if (noms.Count == 0) return;
            if (_genType != null && noms.Contains(_genType.Name))
            {
                _genSilencieux = true;
                genListe.SelectedItem = _genType.Name;
                _genSilencieux = false;
            }
            else
            {
                genListe.SelectedIndex = 0;
            }
        }

        private void GenListe_SelectionChanged(object sender, RoutedEventArgs e)
        {
            if (_genSilencieux) return;
            if (genListe.SelectedItem is string nom) ChoisirControleGen(nom);
        }

        private void GenFiltre_TextChanged(object sender, RoutedEventArgs e) => AppliquerFiltreGen();

        private void ChoisirControleGen(string nom)
        {
            Type? type = Type.GetType("CustomObjectWPF.Model." + nom + ", CustomObjectWPF");
            if (type == null) return;
            _genType = type;
            genApercuNom.Text = nom;
            // Démo (v58) : contenu + présentation, sans taille
            // d'affichage — l'hôte donne la taille sans toucher
            // aux DP (avant, ClearValue(Width/Height) effaçait
            // aussi le 120x120 du CircularProgressBar et la
            // hauteur du ScrollViewer : anneau minuscule, barre
            // absente). Témoin : même contenu, aucun réglage.
            Control? demo = CreerControleDemo(nom, tailleAffichage: false);
            if (demo == null) return;
            _genDemo = demo;
            _genTemoin = CreerTemoinGen(nom);
            AppliquerHoteGen(demo, nom);
            if (_genTemoin != null) AppliquerHoteGen(_genTemoin, nom);
            genApercu.Content = demo;
            // G5 (v53) : le témoin (le même contrôle, non modifié)
            // est affiché sous la démo, en pleine largeur (v58 :
            // les 2 colonnes croppaient Pagination et écrasaient
            // les surfaces).
            if (genTemoinApercu != null)
                genTemoinApercu.Content = nom == "ToastCustom" && _genTemoin != null
                    ? GrilleTemoinToast(_genTemoin)
                    : _genTemoin;
            ConstruireEditeursGen();
            RegenererGen();
            // Les éditeurs Width/Height affichent la taille mesurée
            // quand la valeur est NaN (auto) : une fois la mise en
            // page faite, on les rafraîchit avec la vraie mesure.
            Dispatcher.BeginInvoke(new Action(() =>
            {
                RafraichirEditeurGen(FrameworkElement.WidthProperty);
                RafraichirEditeurGen(FrameworkElement.HeightProperty);
                RafraichirEditeurGen(FrameworkElement.MaxWidthProperty);
                RafraichirEditeurGen(FrameworkElement.MaxHeightProperty);
            }), DispatcherPriority.Loaded);
        }

        // Hôte d'aperçu (v58) : la scène donne la taille, les DP
        // Width/Height du contrôle ne sont jamais touchées.
        // Surfaces (listes, zones, onglets...) : Stretch dans les
        // deux sens ; contrôles « ligne » larges (sliders, barres,
        // champs, séparateur) : Stretch horizontal ; le reste
        // (boutons, cases, anneau...) : centré. Démo et témoin
        // reçoivent le même hôte : l'alignement ne crée aucun diff.
        private static void AppliquerHoteGen(Control controle, string nom)
        {
            switch (nom)
            {
                case "ListBoxCustom":
                case "ScrollViewerCustom":
                case "TabControlCustom":
                case "CardCustom":
                case "RichTextBoxCustom":
                case "ToastCustom":
                case "ExpanderCustom":
                    controle.HorizontalAlignment = HorizontalAlignment.Stretch;
                    controle.VerticalAlignment = VerticalAlignment.Stretch;
                    break;
                case "SliderCustom":
                case "RangeSliderCustom":
                case "ProgressBarCustom":
                case "DividerCustom":
                case "TextBoxCustom":
                case "PasswordBoxCustom":
                case "PasswordRevealCustom":
                case "SearchBoxCustom":
                case "NumericUpDownCustom":
                case "ComboBoxCustom":
                case "DatePickerCustom":
                case "TimePickerCustom":
                case "ColorPickerCustom":
                case "FilePickerCustom":
                case "TagBoxCustom":
                case "AutoCompleteBoxCustom":
                    controle.HorizontalAlignment = HorizontalAlignment.Stretch;
                    controle.VerticalAlignment = VerticalAlignment.Center;
                    break;
                default:
                    controle.HorizontalAlignment = HorizontalAlignment.Center;
                    controle.VerticalAlignment = VerticalAlignment.Center;
                    break;
            }
        }

        // Témoin Toast (v58) : fermé par défaut (son vrai défaut),
        // donc invisible — l'hôte affiche la mention explicative
        // derrière lui au lieu d'une page vide.
        private static UIElement GrilleTemoinToast(Control temoin)
        {
            var grille = new Grid();
            grille.Children.Add(new TextBlock
            {
                Text = "Fermé par défaut : IsOpen est faux, rien ne s'affiche. La version modifiée, au-dessus, est ouverte pour comparer.",
                Foreground = Brushes.Black,
                FontSize = 13,
                TextWrapping = TextWrapping.Wrap,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                TextAlignment = TextAlignment.Center,
            });
            grille.Children.Add(temoin);
            return grille;
        }

        // Le genre d'éditeur pour un type de propriété. Chaîne vide = type
        // non éditable (liste, image, gabarit...). Les nullables sont
        // déballés (DateTime? -> DateTime, CornerRadius? -> CornerRadius).
        private static string GenreEditeurGen(Type type)
        {
            Type reel = Nullable.GetUnderlyingType(type) ?? type;
            if (reel == typeof(bool)) return "bool";
            if (reel == typeof(double)) return "double";
            if (reel == typeof(int)) return "int";
            if (reel == typeof(string)) return "string";
            if (reel == typeof(char)) return "char";
            if (reel == typeof(Brush)) return "Brush";
            if (reel == typeof(Color)) return "Color";
            if (reel == typeof(CornerRadius)) return "CornerRadius";
            if (reel == typeof(Thickness)) return "Thickness";
            if (reel == typeof(FontWeight)) return "FontWeight";
            if (reel == typeof(FontStyle)) return "FontStyle";
            if (reel == typeof(FontStretch)) return "FontStretch";
            if (reel == typeof(FontFamily)) return "FontFamily";
            if (reel == typeof(DateTime)) return "DateTime";
            if (reel == typeof(TimeSpan)) return "TimeSpan";
            if (reel == typeof(object)) return "object";
            if (reel.IsEnum) return "enum";
            return string.Empty;
        }

        // Genre d'éditeur pour une DP du contrôle courant (v58) :
        // Content de CardCustom / ScrollViewerCustom reçoit
        // l'éditeur « lignes » (une ligne par rangée) au lieu du
        // champ une-ligne « object ».
        private string GenrePourGen(string nom, DependencyProperty dp) =>
            // Propriétés d'animation attachées (rapport v0.2.0 :
            // absentes du générateur) : éditeurs dédiés.
            nom.StartsWith("Animations.", StringComparison.Ordinal)
                ? nom switch
                {
                    "Animations.AnimationEasing" => "easing",
                    "Animations.AnimationEnabled" => "boolNullable",
                    "Animations.AnimationDuration" or "Animations.AnimationIntensity" => "double",
                    // Les 5 moments : liste du catalogue. Les
                    // autres (v0.2.4 AnimatedText string,
                    // AnimatedNumber/SpotlightRadius/
                    // SpotlightOpacity double, CursorSpotlight
                    // bool, SpotlightBrush Brush) : editeur
                    // selon le type reel de la DP.
                    "Animations.EntranceAnimation" or "Animations.HoverAnimation"
                        or "Animations.PressAnimation" or "Animations.FocusAnimation"
                        or "Animations.StateChangedAnimation" => "animation",
                    _ => GenreEditeurGen(dp.PropertyType),
                }
                : nom == "Content" && _genType != null
                && (_genType.Name == "CardCustom" || _genType.Name == "ScrollViewerCustom")
                ? "lignes"
                : GenreEditeurGen(dp.PropertyType);

        // Texte du générateur bindé au thème (rapport v0.2.0 :
        // « le texte des propriétés ne sont pas binder ») :
        // SetResourceReference suit les bascules de thème, un
        // Foreground figé par TryFindResource ne suivait pas.
        private static TextBlock TexteGen(string texte, double taille = 12, bool gras = false)
        {
            var bloc = new TextBlock
            {
                Text = texte,
                FontSize = taille,
                FontWeight = gras ? FontWeights.Bold : FontWeights.Normal,
                TextWrapping = TextWrapping.Wrap,
            };
            bloc.SetResourceReference(TextBlock.ForegroundProperty, "ThemeForeground");
            return bloc;
        }

        private void ConstruireEditeursGen()
        {
            foreach (Action desabonner in _genDesabonnements) desabonner();
            _genDesabonnements.Clear();
            _genRafraichisseurs.Clear();
            genEditeurs.Children.Clear();
            _genLignes.Clear();
            _genDps.Clear();
            if (_genDemo == null || _genTemoin == null || _genType == null) return;

            // Toutes les propriétés de dépendance du type et de ses bases,
            // sans doublon (même nom = même DP, on garde la 1re trouvée).
            var dps = new List<(string Nom, DependencyProperty Dp, Type Declaree)>();
            var vus = new HashSet<string>();
            for (Type? courant = _genType; courant != null && courant != typeof(object); courant = courant.BaseType)
            {
                foreach (FieldInfo champ in courant.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
                {
                    if (!champ.Name.EndsWith("Property", StringComparison.Ordinal)) continue;
                    if (champ.FieldType != typeof(DependencyProperty)) continue;
                    string nom = champ.Name[..^"Property".Length];
                    if (!vus.Add(nom)) continue;
                    if (champ.GetValue(null) is DependencyProperty dp)
                        dps.Add((nom, dp, courant));
                }
            }
            // Own properties first, then inherited ones; sorted by name.
            dps.Sort((a, b) =>
            {
                int sa = a.Declaree == _genType ? 0 : 1;
                int sb = b.Declaree == _genType ? 0 : 1;
                return sa != sb ? sa.CompareTo(sb) : string.Compare(a.Nom, b.Nom, StringComparison.OrdinalIgnoreCase);
            });

            int ignores = 0;
            string? sectionCourante = null;
            foreach (var (nom, dp, declaree) in dps)
            {
                // SelectedItem dépend de ItemsSource (non générée) : on
                // l'exclut, sinon le XAML généré la montrerait seule.
                if (nom == "SelectedItem") { ignores++; continue; }
                // Il faut un accesseur public en écriture, sinon la
                // propriété est calculée (IsValid, Strength...) et on ne
                // peut pas la poser.
                PropertyInfo? wrapper = _genType.GetProperty(nom);
                if (wrapper?.SetMethod?.IsPublic != true) { ignores++; continue; }
                string genre = GenrePourGen(nom, dp);
                if (genre == string.Empty) { ignores++; continue; }
                string section = declaree == _genType ? "own" : "inherited";
                if (section != sectionCourante)
                {
                    sectionCourante = section;
                    var titre = TexteGen(
                        section == "own" ? "Propriétés du contrôle" : "Propriétés héritées de WPF",
                        taille: 15, gras: true);
                    titre.Margin = new Thickness(0, 14, 0, 4);
                    genEditeurs.Children.Add(titre);
                    _genLignes.Add((string.Empty, titre, section));
                }
                UIElement? ligne = LigneEditeurGen(nom, dp, genre);
                if (ligne == null) { ignores++; continue; }
                genEditeurs.Children.Add(ligne);
                _genLignes.Add((nom, ligne, section));
                _genDps.Add((nom, dp));
            }
            // Propriétés d'animation attachées (Animations.*) :
            // présentes sur tous les contrôles, donc toujours dans
            // le générateur, dans leur propre section. Le code
            // généré les écrit en custom:Animations.* / Set*.
            {
                var titreAnim = TexteGen("Propriétés d'animation (Animations)", taille: 15, gras: true);
                titreAnim.Margin = new Thickness(0, 14, 0, 4);
                genEditeurs.Children.Add(titreAnim);
                _genLignes.Add((string.Empty, titreAnim, "animations"));
                // CustomAnimation (10e propriété attachée) est un
                // délégué C# : non éditable ici, on le dit au lieu
                // de le faire disparaître en silence (v0.2.2).
                var noteCustom = TexteGen(
                    "Animations.CustomAnimation : délégué C# libre (niveau 3), à poser en code — Animations.SetCustomAnimation(controle, (element, duree) => { /* ton effet */ });",
                    taille: 12);
                noteCustom.FontStyle = FontStyles.Italic;
                genEditeurs.Children.Add(noteCustom);
                _genLignes.Add((string.Empty, noteCustom, "animations"));
                (string Nom, DependencyProperty Dp)[] proprietesAnim =
                {
                    ("Animations.EntranceAnimation", Animations.EntranceAnimationProperty),
                    ("Animations.HoverAnimation", Animations.HoverAnimationProperty),
                    ("Animations.PressAnimation", Animations.PressAnimationProperty),
                    ("Animations.FocusAnimation", Animations.FocusAnimationProperty),
                    ("Animations.StateChangedAnimation", Animations.StateChangedAnimationProperty),
                    ("Animations.AnimationDuration", Animations.AnimationDurationProperty),
                    ("Animations.AnimationIntensity", Animations.AnimationIntensityProperty),
                    ("Animations.AnimationEasing", Animations.AnimationEasingProperty),
                    ("Animations.AnimationEnabled", Animations.AnimationEnabledProperty),
                    // Nouveau v0.2.4.
                    ("Animations.AnimatedText", Animations.AnimatedTextProperty),
                    ("Animations.AnimatedNumber", Animations.AnimatedNumberProperty),
                    ("Animations.AnimatedTextDuration", Animations.AnimatedTextDurationProperty),
                    ("Animations.CursorSpotlight", Animations.CursorSpotlightProperty),
                    ("Animations.SpotlightRadius", Animations.SpotlightRadiusProperty),
                    ("Animations.SpotlightOpacity", Animations.SpotlightOpacityProperty),
                    ("Animations.SpotlightBrush", Animations.SpotlightBrushProperty),
                };
                foreach (var (nomAnim, dpAnim) in proprietesAnim)
                {
                    string genreAnim = GenrePourGen(nomAnim, dpAnim);
                    UIElement? ligneAnim = LigneEditeurGen(nomAnim, dpAnim, genreAnim);
                    if (ligneAnim == null) continue;
                    genEditeurs.Children.Add(ligneAnim);
                    _genLignes.Add((nomAnim, ligneAnim, "animations"));
                    _genDps.Add((nomAnim, dpAnim));
                }
            }
            if (ignores > 0)
            {
                var note = TexteGen(string.Format(
                    "{0} propriété(s) non éditables ici (listes, images, valeurs calculées...) — à régler en code.", ignores));
                note.FontStyle = FontStyles.Italic;
                note.Margin = new Thickness(0, 14, 0, 0);
                genEditeurs.Children.Add(note);
            }
            // v58 : abonnement aux changements de la démo — un
            // descripteur par DP éditée, désabonné à la
            // reconstruction (même liste que les éditeurs).
            Control demoAbonnee = _genDemo;
            foreach (var (nom, dp) in _genDps)
            {
                DependencyPropertyDescriptor? descripteur =
                    DependencyPropertyDescriptor.FromProperty(dp, _genType);
                if (descripteur == null) continue;
                DependencyProperty dpCapture = dp;
                EventHandler surChangement = (s, e) =>
                {
                    if (_genSynchroSilencieuse) return;
                    RafraichirEditeurGen(dpCapture);
                    RegenererGen();
                };
                descripteur.AddValueChanged(demoAbonnee, surChangement);
                _genDesabonnements.Add(() => descripteur.RemoveValueChanged(demoAbonnee, surChangement));
            }
            AppliquerFiltreGen();
        }

        // Rafraîchit l'éditeur d'une DP depuis la valeur courante
        // de la démo, sans redéclencher son handler (v58).
        private void RafraichirEditeurGen(DependencyProperty dp)
        {
            if (_genDemo == null) return;
            if (!_genRafraichisseurs.TryGetValue(dp, out Action<object?>? rafraichir)) return;
            _genSynchroSilencieuse = true;
            try { rafraichir(_genDemo.GetValue(dp)); }
            finally { _genSynchroSilencieuse = false; }
        }

        // Taille mesurée de la démo (éditeurs Width/Height en
        // NaN, MaxWidth/MaxHeight en infini : le nombre affiché
        // est la taille réelle, pas la borne absente).
        private double MesureGen(DependencyProperty dp)
        {
            if (_genDemo == null) return 0;
            double mesure = dp == FrameworkElement.WidthProperty
                || dp == FrameworkElement.MaxWidthProperty
                ? _genDemo.ActualWidth : _genDemo.ActualHeight;
            return mesure > 0 ? Math.Round(mesure) : 0;
        }

        // Valeur affichable dans l'éditeur numérique du
        // générateur : toujours finie et dans ses bornes
        // [-10000, 10000]. Une valeur non finie (NaN = auto,
        // +infini = sans limite, ex. MaxWidth/MaxHeight hérités
        // de WPF sur TOUS les contrôles) ne doit jamais entrer
        // dans NumericUpDownCustom.Value : sa validation DP la
        // refuse par ArgumentException — crash du rapport
        // v0.1.84 en sélectionnant ToggleSwitch (« '∞' n'est pas
        // une valeur valide pour la propriété 'Value' »), en
        // fait sur n'importe quel contrôle du générateur. On
        // affiche la taille mesurée pour les tailles, 0 sinon ;
        // le bouton Auto (ClearValue) ramène la valeur non
        // finie d'origine.
        private double ValeurEditeurGen(DependencyProperty dp, double valeur)
        {
            if (!double.IsFinite(valeur))
                return dp == FrameworkElement.WidthProperty
                    || dp == FrameworkElement.HeightProperty
                    || dp == FrameworkElement.MaxWidthProperty
                    || dp == FrameworkElement.MaxHeightProperty
                    ? MesureGen(dp) : 0;
            return Math.Clamp(valeur, -10000, 10000);
        }

        private void AppliquerFiltreGen()
        {
            string filtre = genFiltre.Text ?? string.Empty;
            var visiblesParSection = new Dictionary<string, bool>();
            foreach (var (nom, ligne, section) in _genLignes)
            {
                if (string.IsNullOrEmpty(nom)) continue;
                bool visible = filtre.Length == 0
                    || nom.Contains(filtre, StringComparison.OrdinalIgnoreCase);
                ligne.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
                if (visible) visiblesParSection[section] = true;
            }
            foreach (var (nom, ligne, section) in _genLignes)
            {
                if (!string.IsNullOrEmpty(nom)) continue;
                ligne.Visibility = visiblesParSection.ContainsKey(section)
                    ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private UIElement? LigneEditeurGen(string nom, DependencyProperty dp, string genre)
        {
            if (_genDemo == null) return null;
            object? courant = _genDemo.GetValue(dp);
            var grille = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(260) });
            grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var etiquette = TexteGen(nom, taille: 13);
            etiquette.FontFamily = new FontFamily("Consolas");
            etiquette.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(etiquette, 0);
            grille.Children.Add(etiquette);
            UIElement? editeur = CreerEditeurGen(nom, dp, genre, courant);
            if (editeur == null) return null;
            Grid.SetColumn(editeur, 1);
            grille.Children.Add(editeur);
            return grille;
        }

        private UIElement? CreerEditeurGen(string nom, DependencyProperty dp, string genre, object? courant)
        {
            switch (genre)
            {
                case "bool":
                {
                    var bascule = new ToggleSwitchCustom { IsChecked = courant is true };
                    bascule.Tag = dp;
                    bascule.Checked += GenBascule_Changed;
                    bascule.Unchecked += GenBascule_Changed;
                    _genRafraichisseurs[dp] = v => { if (bascule.IsChecked != (v is true)) bascule.IsChecked = v is true; };
                    return bascule;
                }
                case "double":
                case "int":
                {
                    // v58 : NaN (Width/Height auto) ne doit pas
                    // entrer dans l'éditeur (champ vide/mort) — on
                    // affiche la taille mesurée, avec infobulle et
                    // bouton Auto pour revenir au naturel.
                    // v0.1.84 : même règle pour +/-infini
                    // (MaxWidth/MaxHeight hérités) — l'éditeur les
                    // recevait tels quels et NumericUpDownCustom
                    // levait ArgumentException à la sélection du
                    // contrôle (crash ToggleSwitch du rapport).
                    double valeur = courant is double d ? d : courant is int i ? i : 0;
                    bool auto = !double.IsFinite(valeur);
                    var nombre = new NumericUpDownCustom
                    {
                        Width = 160, Height = 36, HorizontalAlignment = HorizontalAlignment.Left,
                        Minimum = -10000, Maximum = 10000,
                        Format = genre == "int" ? "0" : "0.##",
                        Value = ValeurEditeurGen(dp, valeur),
                    };
                    nombre.Tag = (dp, genre);
                    nombre.ValueChanged += GenNombre_Changed;
                    _genDesabonnements.Add(() => nombre.ValueChanged -= GenNombre_Changed);
                    _genRafraichisseurs[dp] = v =>
                    {
                        double nv = v is double dd ? dd : v is int ii ? ii : 0;
                        nv = ValeurEditeurGen(dp, nv);
                        if (!nombre.Value.Equals(nv)) nombre.Value = nv;
                    };
                    if (auto || nom == "Width" || nom == "Height"
                        || nom == "MaxWidth" || nom == "MaxHeight")
                    {
                        string aideAuto = nom == "MaxWidth" || nom == "MaxHeight"
                            ? "Sans limite par défaut (infini) : le nombre affiché est la taille mesurée ; tape un nombre pour fixer une limite, Auto pour revenir sans limite."
                            : auto
                                ? "Valeur automatique par défaut : tape un nombre pour la fixer, Auto pour revenir au naturel."
                                : "Taille automatique : le contrôle prend sa taille naturelle. Le nombre affiché est la taille mesurée ; tape un nombre pour fixer la taille, Auto pour revenir au naturel.";
                        nombre.ToolTip = aideAuto;
                        var rangeeAuto = new StackPanel { Orientation = Orientation.Horizontal };
                        rangeeAuto.Children.Add(nombre);
                        var boutonAuto = new Button
                        {
                            Content = "Auto",
                            Width = 60, Height = 36,
                            Margin = new Thickness(8, 0, 0, 0),
                            ToolTip = aideAuto,
                        };
                        boutonAuto.Click += (s, e) =>
                        {
                            _genDemo?.ClearValue(dp);
                            RafraichirEditeurGen(dp);
                            RegenererGen();
                        };
                        rangeeAuto.Children.Add(boutonAuto);
                        return rangeeAuto;
                    }
                    return nombre;
                }
                case "CornerRadius":
                case "Thickness":
                {
                    // 4 chiffres : coins = haut-gauche, haut-droite,
                    // bas-droite, bas-gauche ; épaisseur = gauche, haut,
                    // droite, bas. NaN (ex. TextPadding par défaut) = 0.
                    // G3 (v53) : un seul nombre (les 4 égaux) ou 4 nombres
                    // séparés — la bascule montre l'un ou l'autre.
                    var rangee = new StackPanel { Orientation = Orientation.Horizontal };
                    string[] etiquettes = genre == "CornerRadius"
                        ? new[] { "HG", "HD", "BD", "BG" } : new[] { "G", "H", "D", "B" };
                    double[] valeurs = ValeursCoinsGen(courant, genre);
                    for (int i = 0; i < 4; i++)
                    {
                        var etiquetteCoin = TexteGen(etiquettes[i]);
                        etiquetteCoin.VerticalAlignment = VerticalAlignment.Center;
                        etiquetteCoin.Margin = new Thickness(0, 0, 4, 0);
                        rangee.Children.Add(etiquetteCoin);
                        var nombre = new NumericUpDownCustom
                        {
                            Width = 80, Height = 36, Minimum = -10000, Maximum = 10000,
                            Format = "0.##", Value = valeurs[i],
                            Margin = new Thickness(0, 0, 10, 0),
                        };
                        nombre.ValueChanged += GenNombre_Changed;
                        _genDesabonnements.Add(() => nombre.ValueChanged -= GenNombre_Changed);
                        rangee.Children.Add(nombre);
                    }
                    bool differents = valeurs.Distinct().Count() > 1;
                    var panneauUniforme = new StackPanel { Orientation = Orientation.Horizontal };
                    var etiquetteUniforme = TexteGen("Valeur unique");
                    etiquetteUniforme.VerticalAlignment = VerticalAlignment.Center;
                    etiquetteUniforme.Margin = new Thickness(0, 0, 4, 0);
                    panneauUniforme.Children.Add(etiquetteUniforme);
                    var uniforme = new NumericUpDownCustom
                    {
                        Width = 80, Height = 36, Minimum = -10000, Maximum = 10000,
                        Format = "0.##", Value = valeurs[0],
                    };
                    uniforme.ValueChanged += GenNombre_Changed;
                    _genDesabonnements.Add(() => uniforme.ValueChanged -= GenNombre_Changed);
                    panneauUniforme.Children.Add(uniforme);
                    var bascule = new ToggleSwitchCustom { IsChecked = differents, VerticalAlignment = VerticalAlignment.Center };
                    _genRafraichisseurs[dp] = v =>
                    {
                        double[] nv = ValeursCoinsGen(v, genre);
                        _genCoinsSilencieux = true;
                        try
                        {
                            var nombres = rangee.Children.OfType<NumericUpDownCustom>().ToArray();
                            for (int k = 0; k < 4 && k < nombres.Length; k++) nombres[k].Value = nv[k];
                            uniforme.Value = nv[0];
                            bool diff = nv.Distinct().Count() > 1;
                            if (bascule.IsChecked != diff) bascule.IsChecked = diff;
                            panneauUniforme.Visibility = diff ? Visibility.Collapsed : Visibility.Visible;
                            rangee.Visibility = diff ? Visibility.Visible : Visibility.Collapsed;
                        }
                        finally { _genCoinsSilencieux = false; }
                    };
                    var contexte = new ContexteCoins(dp, genre, rangee, uniforme, panneauUniforme, bascule);
                    foreach (NumericUpDownCustom n in rangee.Children.OfType<NumericUpDownCustom>())
                        n.Tag = contexte;
                    uniforme.Tag = contexte;
                    bascule.Tag = contexte;
                    bascule.Checked += GenCoinsBascule_Changed;
                    bascule.Unchecked += GenCoinsBascule_Changed;
                    var enveloppe = new StackPanel();
                    var ligneBascule = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
                    ligneBascule.Children.Add(bascule);
                    var etiquetteDifferentes = TexteGen("Valeurs différentes");
                    etiquetteDifferentes.VerticalAlignment = VerticalAlignment.Center;
                    etiquetteDifferentes.Margin = new Thickness(8, 0, 0, 0);
                    ligneBascule.Children.Add(etiquetteDifferentes);
                    enveloppe.Children.Add(ligneBascule);
                    enveloppe.Children.Add(panneauUniforme);
                    enveloppe.Children.Add(rangee);
                    panneauUniforme.Visibility = differents ? Visibility.Collapsed : Visibility.Visible;
                    rangee.Visibility = differents ? Visibility.Visible : Visibility.Collapsed;
                    return enveloppe;
                }
                case "Brush":
                {
                    // v58 : un pinceau null (retombée librairie)
                    // reste null — AllowEmpty/IsEmpty au lieu d'un
                    // noir forcé qui créait un diff fantôme.
                    var couleurs = new ColorPickerCustom
                    {
                        Width = 220, Height = 36, HorizontalAlignment = HorizontalAlignment.Left,
                        PresetSwatchSize = 20,
                        AllowEmpty = true,
                        SelectedColor = (courant as SolidColorBrush)?.Color ?? Colors.Black,
                    };
                    if (courant == null) couleurs.IsEmpty = true;
                    couleurs.Tag = (dp, genre);
                    couleurs.ColorChanged += GenCouleur_Changed;
                    _genRafraichisseurs[dp] = v =>
                    {
                        if (v is SolidColorBrush pinceau)
                        {
                            if (couleurs.IsEmpty) couleurs.IsEmpty = false;
                            if (couleurs.SelectedColor != pinceau.Color) couleurs.SelectedColor = pinceau.Color;
                        }
                        else if (!couleurs.IsEmpty) couleurs.IsEmpty = true;
                    };
                    return couleurs;
                }
                case "Color":
                {
                    var couleurs = new ColorPickerCustom
                    {
                        Width = 220, Height = 36, HorizontalAlignment = HorizontalAlignment.Left,
                        PresetSwatchSize = 20,
                        SelectedColor = courant is Color c ? c : Colors.Black,
                    };
                    couleurs.Tag = (dp, genre);
                    couleurs.ColorChanged += GenCouleur_Changed;
                    _genRafraichisseurs[dp] = v => { if (v is Color cc && couleurs.SelectedColor != cc) couleurs.SelectedColor = cc; };
                    return couleurs;
                }
                case "lignes":
                {
                    // v58 : éditeur multiligne — une ligne par
                    // rangée, reconstruit en StackPanel de
                    // TextBlock (forme élément du XAML généré).
                    var texte = new TextBox
                    {
                        Width = 300, Height = 110, HorizontalAlignment = HorizontalAlignment.Left,
                        AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
                        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                        FontFamily = new FontFamily("Consolas"), FontSize = 12,
                        Text = string.Join("\n", ExtraireLignesGen(courant)),
                    };
                    texte.SetResourceReference(Control.BackgroundProperty, "ThemeBackground");
                    texte.SetResourceReference(Control.ForegroundProperty, "ThemeForeground");
                    texte.SetResourceReference(Control.BorderBrushProperty, "ThemeBorder");
                    texte.BorderThickness = new Thickness(1);
                    texte.Padding = new Thickness(8);
                    texte.Tag = dp;
                    texte.TextChanged += GenLignes_Changed;
                    _genDesabonnements.Add(() => texte.TextChanged -= GenLignes_Changed);
                    _genRafraichisseurs[dp] = v =>
                    {
                        string joint = string.Join("\n", ExtraireLignesGen(v));
                        if (texte.Text != joint) texte.Text = joint;
                    };
                    return texte;
                }
                case "string":
                case "object":
                {
                    var texte = new TextBoxCustom
                    {
                        Width = 300, Height = 36, HorizontalAlignment = HorizontalAlignment.Left,
                        Text = courant is string s ? s : string.Empty,
                    };
                    texte.Tag = (dp, genre);
                    texte.TextChanged += GenTexte_Changed;
                    _genRafraichisseurs[dp] = v =>
                    {
                        string nv = v is string s ? s : string.Empty;
                        if (texte.Text != nv) texte.Text = nv;
                    };
                    return texte;
                }
                case "char":
                {
                    var texte = new TextBoxCustom
                    {
                        Width = 60, Height = 36, HorizontalAlignment = HorizontalAlignment.Left,
                        Text = courant is char ch ? ch.ToString() : string.Empty,
                    };
                    texte.Tag = (dp, genre);
                    texte.TextChanged += GenTexte_Changed;
                    _genRafraichisseurs[dp] = v =>
                    {
                        string nv = v is char c ? c.ToString() : string.Empty;
                        if (texte.Text != nv) texte.Text = nv;
                    };
                    return texte;
                }
                case "enum":
                {
                    var combo = new ComboBoxCustom
                    {
                        Width = 240, Height = 36, HorizontalAlignment = HorizontalAlignment.Left,
                        ItemsSource = Enum.GetNames(Nullable.GetUnderlyingType(dp.PropertyType) ?? dp.PropertyType),
                        SelectedItem = courant?.ToString() ?? string.Empty,
                    };
                    combo.Tag = (dp, genre);
                    combo.SelectionChanged += GenSelection_Changed;
                    _genDesabonnements.Add(() => combo.SelectionChanged -= GenSelection_Changed);
                    _genRafraichisseurs[dp] = v =>
                    {
                        string nv = v?.ToString() ?? string.Empty;
                        if (!Equals(combo.SelectedItem, nv)) combo.SelectedItem = nv;
                    };
                    return combo;
                }
                case "FontWeight":
                {
                    string[] noms = { "Thin", "ExtraLight", "Light", "Normal", "Medium", "SemiBold", "Bold", "ExtraBold", "Black" };
                    var combo = new ComboBoxCustom
                    {
                        Width = 200, Height = 36, HorizontalAlignment = HorizontalAlignment.Left,
                        ItemsSource = noms,
                        SelectedItem = courant is FontWeight poids ? NomPoidsGen(poids) : "Normal",
                    };
                    combo.Tag = (dp, genre);
                    combo.SelectionChanged += GenSelection_Changed;
                    _genDesabonnements.Add(() => combo.SelectionChanged -= GenSelection_Changed);
                    _genRafraichisseurs[dp] = v =>
                    {
                        string nv = v is FontWeight p ? NomPoidsGen(p) : "Normal";
                        if (!Equals(combo.SelectedItem, nv)) combo.SelectedItem = nv;
                    };
                    return combo;
                }
                case "FontStyle":
                {
                    string[] noms = { "Normal", "Italic", "Oblique" };
                    var combo = new ComboBoxCustom
                    {
                        Width = 200, Height = 36, HorizontalAlignment = HorizontalAlignment.Left,
                        ItemsSource = noms,
                        SelectedItem = courant is FontStyle style ? NomStyleGen(style) : "Normal",
                    };
                    combo.Tag = (dp, genre);
                    combo.SelectionChanged += GenSelection_Changed;
                    _genDesabonnements.Add(() => combo.SelectionChanged -= GenSelection_Changed);
                    _genRafraichisseurs[dp] = v =>
                    {
                        string nv = v is FontStyle st ? NomStyleGen(st) : "Normal";
                        if (!Equals(combo.SelectedItem, nv)) combo.SelectedItem = nv;
                    };
                    return combo;
                }
                case "FontStretch":
                {
                    string[] noms = { "UltraCondensed", "ExtraCondensed", "Condensed", "SemiCondensed", "Normal", "SemiExpanded", "Expanded", "ExtraExpanded", "UltraExpanded" };
                    var combo = new ComboBoxCustom
                    {
                        Width = 200, Height = 36, HorizontalAlignment = HorizontalAlignment.Left,
                        ItemsSource = noms,
                        SelectedItem = courant is FontStretch etirement ? NomEtirementGen(etirement) : "Normal",
                    };
                    combo.Tag = (dp, genre);
                    combo.SelectionChanged += GenSelection_Changed;
                    _genDesabonnements.Add(() => combo.SelectionChanged -= GenSelection_Changed);
                    _genRafraichisseurs[dp] = v =>
                    {
                        string nv = v is FontStretch et ? NomEtirementGen(et) : "Normal";
                        if (!Equals(combo.SelectedItem, nv)) combo.SelectedItem = nv;
                    };
                    return combo;
                }
                case "FontFamily":
                {
                    string[] polices = { "Arial", "Calibri", "Cambria", "Consolas", "Courier New", "Georgia", "Segoe UI", "Tahoma", "Times New Roman", "Verdana" };
                    var combo = new ComboBoxCustom
                    {
                        Width = 200, Height = 36, HorizontalAlignment = HorizontalAlignment.Left,
                        ItemsSource = polices,
                        SelectedItem = (courant as FontFamily)?.Source ?? "Segoe UI",
                    };
                    combo.Tag = (dp, genre);
                    combo.SelectionChanged += GenSelection_Changed;
                    _genDesabonnements.Add(() => combo.SelectionChanged -= GenSelection_Changed);
                    _genRafraichisseurs[dp] = v =>
                    {
                        string nv = (v as FontFamily)?.Source ?? "Segoe UI";
                        if (!Equals(combo.SelectedItem, nv)) combo.SelectedItem = nv;
                    };
                    return combo;
                }
                case "animation":
                case "easing":
                case "boolNullable":
                {
                    // Moments d'animation : catalogue + None
                    // (bloquer) + (aucune) ; easing : les courbes ;
                    // AnimationEnabled : non posé / True / False.
                    string[] choix = genre switch
                    {
                        "easing" => new[] { "(aucune)", "EaseOut", "EaseIn", "EaseInOut", "Linear", "Bounce", "Elastic" },
                        "boolNullable" => new[] { "(non posé)", "True", "False" },
                        _ => new[] { "(aucune)", "None" }
                            .Concat(AnimationManager.Catalogue).ToArray(),
                    };
                    string actuel = genre == "boolNullable"
                        ? courant is bool b ? b ? "True" : "False" : "(non posé)"
                        : courant is string s && s.Length > 0 ? s : "(aucune)";
                    var combo = new ComboBoxCustom
                    {
                        Width = 240, Height = 36, HorizontalAlignment = HorizontalAlignment.Left,
                        ItemsSource = choix,
                        SelectedItem = choix.Contains(actuel) ? actuel : choix[0],
                    };
                    combo.Tag = (dp, genre);
                    combo.SelectionChanged += GenSelection_Changed;
                    _genDesabonnements.Add(() => combo.SelectionChanged -= GenSelection_Changed);
                    _genRafraichisseurs[dp] = v =>
                    {
                        string nv = genre == "boolNullable"
                            ? v is bool bb ? bb ? "True" : "False" : "(non posé)"
                            : v is string ss && ss.Length > 0 ? ss : "(aucune)";
                        if (!Equals(combo.SelectedItem, nv)) combo.SelectedItem = nv;
                    };
                    return combo;
                }
                case "DateTime":
                {
                    var date = new DatePickerCustom
                    {
                        Width = 200, Height = 36, HorizontalAlignment = HorizontalAlignment.Left,
                        SelectedDate = courant as DateTime?,
                    };
                    date.Tag = dp;
                    _genRafraichisseurs[dp] = v => { if (date.SelectedDate != (v as DateTime?)) date.SelectedDate = v as DateTime?; };
                    date.SelectedDateChanged += GenDate_Changed;
                    _genDesabonnements.Add(() => date.SelectedDateChanged -= GenDate_Changed);
                    return date;
                }
                case "TimeSpan":
                {
                    var heure = new TimePickerCustom
                    {
                        Width = 200, Height = 36, HorizontalAlignment = HorizontalAlignment.Left,
                        SelectedTime = courant as TimeSpan?,
                    };
                    heure.Tag = dp;
                    _genRafraichisseurs[dp] = v => { if (heure.SelectedTime != (v as TimeSpan?)) heure.SelectedTime = v as TimeSpan?; };
                    heure.TimeChanged += GenHeure_Changed;
                    _genDesabonnements.Add(() => heure.TimeChanged -= GenHeure_Changed);
                    return heure;
                }
                default:
                    return null;
            }
        }

        private static double[] ValeursCoinsGen(object? courant, string genre)
        {
            double[] valeurs = { 0, 0, 0, 0 };
            if (genre == "CornerRadius" && courant is CornerRadius coins)
                valeurs = new[] { coins.TopLeft, coins.TopRight, coins.BottomRight, coins.BottomLeft };
            else if (genre == "Thickness" && courant is Thickness epaisseur)
                valeurs = new[] { epaisseur.Left, epaisseur.Top, epaisseur.Right, epaisseur.Bottom };
            for (int i = 0; i < 4; i++)
                if (!double.IsFinite(valeurs[i])) valeurs[i] = 0;
            return valeurs;
        }

        private static string NomPoidsGen(FontWeight poids)
        {
            if (poids == FontWeights.Thin) return "Thin";
            if (poids == FontWeights.ExtraLight) return "ExtraLight";
            if (poids == FontWeights.Light) return "Light";
            if (poids == FontWeights.Medium) return "Medium";
            if (poids == FontWeights.SemiBold) return "SemiBold";
            if (poids == FontWeights.Bold) return "Bold";
            if (poids == FontWeights.ExtraBold) return "ExtraBold";
            if (poids == FontWeights.Black) return "Black";
            return "Normal";
        }

        private static FontWeight PoidsParNomGen(string nom) => nom switch
        {
            "Thin" => FontWeights.Thin,
            "ExtraLight" => FontWeights.ExtraLight,
            "Light" => FontWeights.Light,
            "Medium" => FontWeights.Medium,
            "SemiBold" => FontWeights.SemiBold,
            "Bold" => FontWeights.Bold,
            "ExtraBold" => FontWeights.ExtraBold,
            "Black" => FontWeights.Black,
            _ => FontWeights.Normal,
        };

        private static string NomStyleGen(FontStyle style)
        {
            if (style == FontStyles.Italic) return "Italic";
            if (style == FontStyles.Oblique) return "Oblique";
            return "Normal";
        }

        private static FontStyle StyleParNomGen(string nom) => nom switch
        {
            "Italic" => FontStyles.Italic,
            "Oblique" => FontStyles.Oblique,
            _ => FontStyles.Normal,
        };

        private static string NomEtirementGen(FontStretch etirement)
        {
            if (etirement == FontStretches.UltraCondensed) return "UltraCondensed";
            if (etirement == FontStretches.ExtraCondensed) return "ExtraCondensed";
            if (etirement == FontStretches.Condensed) return "Condensed";
            if (etirement == FontStretches.SemiCondensed) return "SemiCondensed";
            if (etirement == FontStretches.SemiExpanded) return "SemiExpanded";
            if (etirement == FontStretches.Expanded) return "Expanded";
            if (etirement == FontStretches.ExtraExpanded) return "ExtraExpanded";
            if (etirement == FontStretches.UltraExpanded) return "UltraExpanded";
            return "Normal";
        }

        private static FontStretch EtirementParNomGen(string nom) => nom switch
        {
            "UltraCondensed" => FontStretches.UltraCondensed,
            "ExtraCondensed" => FontStretches.ExtraCondensed,
            "Condensed" => FontStretches.Condensed,
            "SemiCondensed" => FontStretches.SemiCondensed,
            "SemiExpanded" => FontStretches.SemiExpanded,
            "Expanded" => FontStretches.Expanded,
            "ExtraExpanded" => FontStretches.ExtraExpanded,
            "UltraExpanded" => FontStretches.UltraExpanded,
            _ => FontStretches.Normal,
        };

        private void GenBascule_Changed(object sender, RoutedEventArgs e)
        {
            if (_genSynchroSilencieuse) return;
            if (sender is ToggleSwitchCustom bascule && bascule.Tag is DependencyProperty dp)
                AppliquerGen(dp, bascule.IsChecked);
        }

        private void GenTexte_Changed(object sender, RoutedEventArgs e)
        {
            if (_genSynchroSilencieuse) return;
            if (sender is not TextBoxCustom texte || texte.Tag is not (DependencyProperty dp, string genre)) return;
            object? valeur = genre == "char"
                ? texte.Text.Length == 0 ? _genTemoin?.GetValue(dp) : texte.Text[0]
                : texte.Text;
            AppliquerGen(dp, valeur);
        }

        private void GenCouleur_Changed(object sender, RoutedEventArgs e)
        {
            if (_genSynchroSilencieuse) return;
            if (sender is not ColorPickerCustom couleurs || couleurs.Tag is not (DependencyProperty dp, string genre)) return;
            // v58 : état vide (IsEmpty) = pinceau null (retombée
            // librairie), pas un noir forcé.
            object? valeur = genre == "Brush"
                ? couleurs.IsEmpty ? null : new SolidColorBrush(couleurs.SelectedColor)
                : couleurs.SelectedColor;
            AppliquerGen(dp, valeur);
        }

        // Éditeur « lignes » (v58) : reconstruit le contenu en
        // StackPanel de TextBlock, une ligne par rangée.
        private void GenLignes_Changed(object sender, TextChangedEventArgs e)
        {
            if (_genSynchroSilencieuse) return;
            if (sender is not TextBox texte || texte.Tag is not DependencyProperty dp) return;
            AppliquerGen(dp, PanneauDepuisLignesGen(texte.Text ?? string.Empty));
        }

        private static StackPanel PanneauDepuisLignesGen(string texte)
        {
            var panneau = new StackPanel();
            string[] lignes = texte.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
            int nombre = lignes.Length;
            if (nombre > 0 && lignes[nombre - 1].Length == 0) nombre--;
            for (int i = 0; i < nombre; i++)
                panneau.Children.Add(new TextBlock
                {
                    Text = lignes[i],
                    Foreground = Brushes.Black,
                    Margin = new Thickness(0, 0, 0, 2),
                });
            return panneau;
        }

        // Lignes d'un contenu (v58) : StackPanel de TextBlock,
        // TextBlock seul, ou chaîne multiligne.
        private static List<string> ExtraireLignesGen(object? contenu)
        {
            var lignes = new List<string>();
            switch (contenu)
            {
                case StackPanel panneau:
                    foreach (UIElement enfant in panneau.Children)
                        if (enfant is TextBlock bloc) lignes.Add(bloc.Text ?? string.Empty);
                    break;
                case TextBlock bloc:
                    lignes.Add(bloc.Text ?? string.Empty);
                    break;
                case string texte:
                    lignes.AddRange(texte.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n'));
                    break;
            }
            return lignes;
        }

        // G3 (v53) : le contexte d'un éditeur CornerRadius/Thickness
        // avec bascule « un seul nombre / quatre nombres ».
        private sealed record ContexteCoins(DependencyProperty Dp, string Genre,
            StackPanel Quatre, NumericUpDownCustom Uniforme,
            StackPanel PanneauUniforme, ToggleSwitchCustom Bascule);

        private bool _genCoinsSilencieux;

        // G3 (v53) : la bascule « valeurs différentes » du générateur.
        private void GenCoinsBascule_Changed(object sender, RoutedEventArgs e)
        {
            if (_genSynchroSilencieuse) return;
            if (sender is not ToggleSwitchCustom bascule || bascule.Tag is not ContexteCoins contexte) return;
            bool differents = bascule.IsChecked == true;
            contexte.PanneauUniforme.Visibility = differents ? Visibility.Collapsed : Visibility.Visible;
            contexte.Quatre.Visibility = differents ? Visibility.Visible : Visibility.Collapsed;
            if (differents)
            {
                var premier = contexte.Quatre.Children.OfType<NumericUpDownCustom>().FirstOrDefault();
                if (premier != null) GenNombre_Changed(premier, EventArgs.Empty);
            }
            else
            {
                // Un seul nombre : il repart de la 1re valeur.
                contexte.Uniforme.Value = contexte.Quatre.Children.OfType<NumericUpDownCustom>().FirstOrDefault()?.Value ?? 0;
            }
        }

        private void GenNombre_Changed(object? sender, EventArgs e)
        {
            if (_genSynchroSilencieuse) return;
            if (sender is not NumericUpDownCustom nombre) return;
            // G3 (v53) : coins / épaisseur avec bascule un seul / quatre.
            if (nombre.Tag is ContexteCoins contexte)
            {
                if (_genCoinsSilencieux) return;
                if (ReferenceEquals(nombre, contexte.Uniforme))
                {
                    // Un seul nombre : il écrase les 4 (sans redéclencher
                    // leurs handlers un par un).
                    _genCoinsSilencieux = true;
                    try
                    {
                        foreach (NumericUpDownCustom n in contexte.Quatre.Children.OfType<NumericUpDownCustom>())
                            n.Value = nombre.Value;
                    }
                    finally { _genCoinsSilencieux = false; }
                }
                var nombres = contexte.Quatre.Children.OfType<NumericUpDownCustom>().ToArray();
                if (nombres.Length != 4) return;
                // G1 (v53) : un coin / une épaisseur négatifs n'ont pas de
                // sens — on borne à 0 (et on le reflète dans l'éditeur).
                double[] v = nombres.Select(n => Math.Max(0, n.Value)).ToArray();
                for (int i = 0; i < 4; i++)
                    if (nombres[i].Value < 0) nombres[i].Value = v[i];
                object? valeur = contexte.Genre == "CornerRadius"
                    ? new CornerRadius(v[0], v[1], v[2], v[3])
                    : new Thickness(v[0], v[1], v[2], v[3]);
                AppliquerGen(contexte.Dp, valeur);
            }
            else if (nombre.Tag is (DependencyProperty dpSimple, string genreSimple))
            {
                // G1 (v53) : les tailles ne prennent jamais de négatif
                // (Width / Height / FontSize... négatifs plantaient l'app).
                double brut = nombre.Value;
                if (_genSansNegatif.Contains(dpSimple.Name)) brut = Math.Max(0, brut);
                if (brut != nombre.Value) { nombre.Value = brut; return; }
                object? valeur = genreSimple == "int" ? (int)Math.Round(brut) : brut;
                AppliquerGen(dpSimple, valeur);
            }
        }

        private void GenSelection_Changed(object? sender, EventArgs e)
        {
            if (_genSynchroSilencieuse) return;
            if (sender is not ComboBoxCustom combo || combo.Tag is not (DependencyProperty dp, string genre)) return;
            if (combo.SelectedItem is not string nom) return;
            Type typeEnum = Nullable.GetUnderlyingType(dp.PropertyType) ?? dp.PropertyType;
            // Genres où « aucune / non posé » est une vraie valeur
            // (null) : on l'applique, pas seulement les non-null.
            if (genre is "animation" or "easing")
            {
                AppliquerGen(dp, nom == "(aucune)" ? null : nom);
                return;
            }
            if (genre == "boolNullable")
            {
                AppliquerGen(dp, nom == "(non posé)" ? null : nom == "True");
                return;
            }
            object? valeur = genre switch
            {
                "enum" => Enum.Parse(typeEnum, nom),
                "FontWeight" => PoidsParNomGen(nom),
                "FontStyle" => StyleParNomGen(nom),
                "FontStretch" => EtirementParNomGen(nom),
                "FontFamily" => new FontFamily(nom),
                _ => null,
            };
            if (valeur != null) AppliquerGen(dp, valeur);
        }

        private void GenDate_Changed(object? sender, EventArgs e)
        {
            if (_genSynchroSilencieuse) return;
            if (sender is not DatePickerCustom date || date.Tag is not DependencyProperty dp) return;
            object? valeur = date.SelectedDate ?? _genTemoin?.GetValue(dp);
            AppliquerGen(dp, valeur);
        }

        private void GenHeure_Changed(object? sender, EventArgs e)
        {
            if (_genSynchroSilencieuse) return;
            if (sender is not TimePickerCustom heure || heure.Tag is not DependencyProperty dp) return;
            object? valeur = heure.SelectedTime ?? _genTemoin?.GetValue(dp);
            AppliquerGen(dp, valeur);
        }

        private void AppliquerGen(DependencyProperty dp, object? valeur)
        {
            // G1 (v53) : une valeur invalide ne plante jamais l'app —
            // on ignore la pose (la démo garde l'ancienne valeur).
            try { _genDemo?.SetValue(dp, valeur); }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { return; }
            RegenererGen();
        }

        // Seulement ce qui a changé par rapport au contrôle de base
        // (le témoin) : le XAML et le C# générés restent courts.
        private void RegenererGen()
        {
            if (_genDemo == null || _genTemoin == null || _genType == null) return;
            var attrsXaml = new List<string>();
            var lignesCs = new List<string>();
            List<string>? lignesContenu = null;
            foreach (var (nom, dp) in _genDps)
            {
                object? actuel = _genDemo.GetValue(dp);
                object? base_ = _genTemoin.GetValue(dp);
                // Bornes moteur à la génération (v0.2.2) : le
                // code copié dit la vérité effective (Duration
                // 0-5000, Intensity 0-4), pas 9999.
                if (actuel is double nombreGen
                    && (nom == "Animations.AnimationDuration"
                        || nom == "Animations.AnimationIntensity"))
                    actuel = nom == "Animations.AnimationDuration"
                        ? Math.Clamp(nombreGen, 0, 5000)
                        : Math.Clamp(nombreGen, 0, 4);
                string genre = GenrePourGen(nom, dp);
                if (genre == string.Empty) continue;
                if (genre == "lignes")
                {
                    // v58 : comparer les lignes, pas les panneaux
                    // (références toujours différentes).
                    List<string> lignesActuelles = ExtraireLignesGen(actuel);
                    if (lignesActuelles.SequenceEqual(ExtraireLignesGen(base_))) continue;
                    lignesContenu = lignesActuelles;
                    continue;
                }
                if (ValeursEgalesGen(actuel, base_)) continue;
                string? xaml = FormaterXamlGen(actuel, genre);
                string? cs = FormaterCSharpGen(actuel, dp.PropertyType, genre);
                if (nom.StartsWith("Animations.", StringComparison.Ordinal))
                {
                    // Propriété attachée : custom:Animations.* en
                    // XAML, Animations.Set* en C#.
                    string court = nom["Animations.".Length..];
                    if (xaml != null) attrsXaml.Add($"custom:{nom}=\"{xaml}\"");
                    if (cs != null) lignesCs.Add($"Animations.Set{court}(controle, {cs});");
                }
                else
                {
                    if (xaml != null) attrsXaml.Add($"{nom}=\"{xaml}\"");
                    if (cs != null) lignesCs.Add($"controle.{nom} = {cs};");
                }
            }
            string nomType = _genType.Name;
            if (lignesContenu == null)
            {
                genXaml.Text = attrsXaml.Count == 0
                    ? $"<{nomType} />"
                    : $"<{nomType} {string.Join(" ", attrsXaml)} />";
            }
            else
            {
                // Forme élément (v58) : le contenu en lignes devient
                // un StackPanel de TextBlock, lisible et copiable.
                string attrs = attrsXaml.Count == 0 ? string.Empty : " " + string.Join(" ", attrsXaml);
                var sb = new System.Text.StringBuilder();
                sb.Append($"<{nomType}{attrs}>\n    <StackPanel>");
                foreach (string ligne in lignesContenu)
                    sb.Append($"\n        <TextBlock Text=\"{EchappementXmlGen(ligne)}\" />");
                sb.Append($"\n    </StackPanel>\n</{nomType}>");
                genXaml.Text = sb.ToString();
                string enfants = string.Join(", ",
                    lignesContenu.Select(l => $"new TextBlock {{ Text = \"{EchappementCSharpGen(l)}\" }}"));
                lignesCs.Add($"controle.Content = new StackPanel {{ Children = {{ {enfants} }} }};");
            }
            genCs.Text = lignesCs.Count == 0
                ? $"var controle = new {nomType}();"
                : $"var controle = new {nomType}();\n" + string.Join("\n", lignesCs);
        }

        private static string EchappementXmlGen(string texte) =>
            texte.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

        // Comparaison qui supporte NaN (double.NaN == double.NaN est faux
        // avec ==, vrai avec Equals) et les pinceaux (même couleur).
        private static bool ValeursEgalesGen(object? a, object? b)
        {
            if (ReferenceEquals(a, b)) return true;
            if (a == null || b == null) return false;
            if (a is double da && b is double db) return da.Equals(db);
            if (a is float fa && b is float fb) return fa.Equals(fb);
            if (a is Thickness ta && b is Thickness tb)
                return ta.Left.Equals(tb.Left) && ta.Top.Equals(tb.Top)
                    && ta.Right.Equals(tb.Right) && ta.Bottom.Equals(tb.Bottom);
            if (a is CornerRadius ca && b is CornerRadius cb)
                return ca.TopLeft.Equals(cb.TopLeft) && ca.TopRight.Equals(cb.TopRight)
                    && ca.BottomRight.Equals(cb.BottomRight) && ca.BottomLeft.Equals(cb.BottomLeft);
            if (a is SolidColorBrush ba && b is SolidColorBrush bb) return ba.Color == bb.Color;
            if (a is Brush || b is Brush) return false;
            if (a is System.Collections.IEnumerable ea && b is System.Collections.IEnumerable eb && a is not string)
            {
                var la = ea.Cast<object?>().ToList();
                var lb = eb.Cast<object?>().ToList();
                return la.Count == lb.Count && la.Zip(lb).All(p => ValeursEgalesGen(p.First, p.Second));
            }
            return a.Equals(b);
        }

        // Nombre généré : NaN/infini s'écrivent en toutes
        // lettres (XAML : NaN/Infinity, acceptés par le
        // convertisseur WPF ; C# : double.NaN /
        // double.PositiveInfinity) — jamais « ∞ », invalide des
        // deux côtés (même famille que le crash v0.1.84).
        private static string FormaterNombreGen(double valeur, bool csharp = false) =>
            double.IsNaN(valeur) ? csharp ? "double.NaN" : "NaN"
            : double.IsPositiveInfinity(valeur) ? csharp ? "double.PositiveInfinity" : "Infinity"
            : double.IsNegativeInfinity(valeur) ? csharp ? "double.NegativeInfinity" : "-Infinity"
            : valeur.ToString("0.##", CultureInfo.InvariantCulture);

        private static string FormaterCoinsGen(CornerRadius coins) =>
            coins.TopLeft.Equals(coins.TopRight) && coins.TopLeft.Equals(coins.BottomRight) && coins.TopLeft.Equals(coins.BottomLeft)
                ? FormaterNombreGen(coins.TopLeft)
                : $"{FormaterNombreGen(coins.TopLeft)},{FormaterNombreGen(coins.TopRight)},{FormaterNombreGen(coins.BottomRight)},{FormaterNombreGen(coins.BottomLeft)}";

        private static string FormaterEpaisseurGen(Thickness epaisseur) =>
            epaisseur.Left.Equals(epaisseur.Top) && epaisseur.Left.Equals(epaisseur.Right) && epaisseur.Left.Equals(epaisseur.Bottom)
                ? FormaterNombreGen(epaisseur.Left)
                : $"{FormaterNombreGen(epaisseur.Left)},{FormaterNombreGen(epaisseur.Top)},{FormaterNombreGen(epaisseur.Right)},{FormaterNombreGen(epaisseur.Bottom)}";

        private static string EchappementCSharpGen(string texte) =>
            texte.Replace("\\", "\\\\").Replace("\"", "\\\"");

        private static string? FormaterXamlGen(object? valeur, string genre)
        {
            if (valeur == null) return null;
            return genre switch
            {
                "bool" => (bool)valeur ? "True" : "False",
                "boolNullable" => valeur is bool bn ? bn ? "True" : "False" : null,
                "animation" or "easing" => XmlAttr(valeur.ToString() ?? string.Empty),
                "double" => FormaterNombreGen((double)valeur),
                "int" => ((int)valeur).ToString(CultureInfo.InvariantCulture),
                "string" => XmlAttr((string)valeur),
                "char" => XmlAttr(valeur.ToString() ?? string.Empty),
                "Brush" => valeur is SolidColorBrush pinceau ? Hex(pinceau.Color) : null,
                "Color" => Hex((Color)valeur),
                "CornerRadius" => FormaterCoinsGen((CornerRadius)valeur),
                "Thickness" => FormaterEpaisseurGen((Thickness)valeur),
                "FontWeight" => NomPoidsGen((FontWeight)valeur),
                "FontStyle" => NomStyleGen((FontStyle)valeur),
                "FontStretch" => NomEtirementGen((FontStretch)valeur),
                "FontFamily" => (valeur as FontFamily)?.Source,
                "DateTime" => ((DateTime)valeur).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                "TimeSpan" => ((TimeSpan)valeur).ToString(@"hh\:mm", CultureInfo.InvariantCulture),
                "object" => valeur is string s ? XmlAttr(s) : null,
                "enum" => valeur.ToString(),
                _ => null,
            };
        }

        private static string? FormaterCSharpGen(object? valeur, Type type, string genre)
        {
            if (valeur == null) return null;
            return genre switch
            {
                "bool" => (bool)valeur ? "true" : "false",
                "boolNullable" => valeur is bool bn ? bn ? "true" : "false" : null,
                "animation" or "easing" => "\"" + EchappementCSharpGen(valeur.ToString() ?? string.Empty) + "\"",
                "double" => FormaterNombreGen((double)valeur, csharp: true),
                "int" => ((int)valeur).ToString(CultureInfo.InvariantCulture),
                "string" => "\"" + EchappementCSharpGen((string)valeur) + "\"",
                "char" => "'" + EchappementCSharpGen(valeur.ToString() ?? string.Empty) + "'",
                "Brush" => valeur is SolidColorBrush pinceau
                    ? $"new SolidColorBrush((Color)ColorConverter.ConvertFromString(\"{Hex(pinceau.Color)}\"))" : null,
                "Color" => $"(Color)ColorConverter.ConvertFromString(\"{Hex((Color)valeur)}\")",
                "CornerRadius" => FormaterCoinsCSharpGen((CornerRadius)valeur),
                "Thickness" => FormaterEpaisseurCSharpGen((Thickness)valeur),
                "FontWeight" => "FontWeights." + NomPoidsGen((FontWeight)valeur),
                "FontStyle" => "FontStyles." + NomStyleGen((FontStyle)valeur),
                "FontStretch" => "FontStretches." + NomEtirementGen((FontStretch)valeur),
                "FontFamily" => $"new FontFamily(\"{EchappementCSharpGen((valeur as FontFamily)?.Source ?? string.Empty)}\")",
                "DateTime" => $"new DateTime({((DateTime)valeur).Year}, {((DateTime)valeur).Month}, {((DateTime)valeur).Day})",
                "TimeSpan" => $"new TimeSpan({((TimeSpan)valeur).Hours}, {((TimeSpan)valeur).Minutes}, 0)",
                "object" => valeur is string s ? "\"" + EchappementCSharpGen(s) + "\"" : null,
                "enum" => type.Name + "." + valeur.ToString(),
                _ => null,
            };
        }

        private static string FormaterCoinsCSharpGen(CornerRadius coins) =>
            coins.TopLeft.Equals(coins.TopRight) && coins.TopLeft.Equals(coins.BottomRight) && coins.TopLeft.Equals(coins.BottomLeft)
                ? $"new CornerRadius({FormaterNombreGen(coins.TopLeft, csharp: true)})"
                : $"new CornerRadius({FormaterNombreGen(coins.TopLeft, csharp: true)}, {FormaterNombreGen(coins.TopRight, csharp: true)}, {FormaterNombreGen(coins.BottomRight, csharp: true)}, {FormaterNombreGen(coins.BottomLeft, csharp: true)})";

        private static string FormaterEpaisseurCSharpGen(Thickness epaisseur) =>
            epaisseur.Left.Equals(epaisseur.Top) && epaisseur.Left.Equals(epaisseur.Right) && epaisseur.Left.Equals(epaisseur.Bottom)
                ? $"new Thickness({FormaterNombreGen(epaisseur.Left, csharp: true)})"
                : $"new Thickness({FormaterNombreGen(epaisseur.Left, csharp: true)}, {FormaterNombreGen(epaisseur.Top, csharp: true)}, {FormaterNombreGen(epaisseur.Right, csharp: true)}, {FormaterNombreGen(epaisseur.Bottom, csharp: true)})";

        private void ShowPage(string nom)
        {
            _pageCourante = nom;
            foreach (UIElement page in _pages.Values) page.Visibility = Visibility.Collapsed;
            if (_pages.TryGetValue(nom, out UIElement? cible))
            {
                // v54 (V15) : préparation de la page à sa première
                // visite + remplissage de ses blocs de code, avant
                // de l'afficher.
                InitialiserPageSiPremiereVisite(nom);
                RemplirLiensPartages(nom);
                RemplirCodesCopierColler(nom);
                cible.Visibility = Visibility.Visible;
            }
            // ScrollToTop differe apres layout (rapport Samuel
            // 2026-12-29) : synchrone, il partait avant le layout
            // de la page reaffichee et la restauration du focus
            // (BringIntoView) restaurait l'ancien offset.
            Dispatcher.BeginInvoke(new Action(() => contentScroll.ScrollToTop()),
                System.Windows.Threading.DispatcherPriority.Loaded);
            MarquerGroupeDeplieApresRecherche(nom);
            SynchroNavGen(nom, deplierGroupe: true);
        }
        // Synchro de la barre latérale (v49) : la bonne liste montre la
        // page courante, les autres sont désélectionnées, et le bouton
        // Accueil est surligné quand on est dessus.
        // Groupes repliables (v54, lot I) : quand deplierGroupe est vrai
        // (navigation réelle via ShowPage : clic de liste, carte
        // d'accueil, suggestion, lien hypertexte), le groupe qui
        // contient la page courante est déplié pour montrer la
        // sélection. Les synchros de recherche passent faux :
        // elles ne doivent pas rouvrir un groupe replié à la main.
        private void SynchroNavGen(string nom, bool deplierGroupe = false)
        {
            bool avant = _navProgramme;
            _navProgramme = true;
            try
            {
            foreach (var groupeNav in GroupesNav())
            {
                ListBoxCustom liste = groupeNav.Liste;
                EntreeNav selection = liste.Items.Cast<EntreeNav>().FirstOrDefault(e => e.Cle == nom);
                if (selection.Cle == nom)
                {
                    if (liste.SelectedItem is not EntreeNav courant || courant.Cle != nom)
                        liste.SelectedItem = selection;
                    if (deplierGroupe) groupeNav.Groupe.IsExpanded = true;
                }
                else if (liste.SelectedItem != null)
                {
                    liste.SelectedItem = null;
                }
            }
            bool accueil = nom == "Home";
            // v58 : références dynamiques au lieu d'instantanés de
            // pinceaux — avant, un changement de thème laissait
            // l'ancien accent (et un noir codé en dur, faux en
            // Light/Green où AccentForeground est blanc) jusqu'à
            // la prochaine navigation.
            if (accueil)
            {
                navAccueil.SetResourceReference(Border.BackgroundProperty, "ThemeAccent");
                navAccueilTexte.SetResourceReference(TextBlock.ForegroundProperty, "ThemeAccentForeground");
            }
            else
            {
                navAccueil.Background = Brushes.Transparent;
                navAccueilTexte.SetResourceReference(TextBlock.ForegroundProperty, "ThemeForeground");
            }
            }
            finally { _navProgramme = avant; }
        }

        // Survol du bouton Accueil (v58) : fond ThemeBorder au
        // passage, restauré à la sortie (accent si on est dessus).
        private void NavAccueil_MouseEnter(object sender, MouseEventArgs e)
        {
            if (navAccueil == null) return;
            if (_pageCourante != "Home")
                navAccueil.SetResourceReference(Border.BackgroundProperty, "ThemeBorder");
        }

        private void NavAccueil_MouseLeave(object sender, MouseEventArgs e)
        {
            if (navAccueil == null) return;
            if (_pageCourante == "Home")
                navAccueil.SetResourceReference(Border.BackgroundProperty, "ThemeAccent");
            else
                navAccueil.Background = Brushes.Transparent;
        }

        // Fond de survol des lignes de navigation (v58, nouvelle
        // DP ItemHoverBackground) : une valeur par thème, assez
        // visible sur la surface du thème et assez claire pour le
        // texte noir forcé au survol.
        private void AppliquerItemHoverNav()
        {
            string hex = ThemeManager.CurrentName switch
            {
                "Dark" => "#FF7FA8C9",
                "Green" => "#FF9FD68F",
                "Sunset" => "#FFFFC48F",
                "Ocean" => "#FF7FC8E0",
                "Violet" => "#FFB79CFF",
                "Sakura" => "#FFF7C6D6",
                "Crimson" => "#FFF2A3B2",
                "Neon" => "#FF5FF2CF",
                _ => "#FFBBDEFB",
            };
            var pinceau = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            foreach (ListBoxCustom liste in new[] { navControles, navSystemes, navPartages, navGenerateur })
                if (liste != null) liste.ItemHoverBackground = pinceau;
        }

        // Après chaque application de thème (v58) : l'accueil suit
        // par référence dynamique, on resynchronise quand même la
        // navigation et les valeurs de survol par thème.
        private void ApresChangementTheme()
        {
            ActualiserThemeActuel();
            AppliquerItemHoverNav();
            SynchroNavGen(_pageCourante);
        }

        // v54 (V15) : listes de navigation déjà construites.
        // ReconstruireNav est appelée au démarrage puis par
        // ActualiserTextesDynamiques : sans ce garde, les 4 listes
        // étaient reconstruites deux fois de suite au démarrage. Le
        // garde vérifie que les ItemsSource sont toujours nos listes
        // complètes (la recherche les remplace par des listes
        // filtrées : dans ce cas on reconstruit, comme avant).
        private List<EntreeNav>? _entreesControles;
        private List<EntreeNav>? _entreesSystemes;
        private List<EntreeNav>? _entreesPartages;
        private List<EntreeNav>? _entreesGenerateur;

        // Groupes repliables de la barre latérale (v54, lot I) : les
        // 4 sections sont des ExpanderCustom dépliés par défaut.
        // Pendant une recherche active, les groupes avec résultats
        // sont forcés dépliés ; l'état d'avant la recherche est
        // sauvegardé à la première frappe et restauré quand le champ
        // est vidé (voir AppliquerFiltreNav).
        private bool _rechercheNavActive;
        private readonly bool[] _expansionsAvantRecherche = new bool[4];

        // Les 4 groupes de navigation : liste + expandeur + clés,
        // dans le même ordre partout (filtrage, synchro, sauvegarde).
        private (ListBoxCustom Liste, ExpanderCustom Groupe, string[] Noms)[] GroupesNav() =>
            new (ListBoxCustom Liste, ExpanderCustom Groupe, string[] Noms)[]
            {
                (navControles, expControles, _navControles),
                (navSystemes, expSystemes, _navSystemes),
                (navPartages, expPartages, _navPartages),
                (navGenerateur, expGenerateur, _navGenerateur),
            };

        // Navigation pendant une recherche active (v54, lot I) : le
        // groupe de la page choisie restera déplié quand la recherche
        // sera vidée, même s'il était replié avant la recherche —
        // sinon la restauration de l'état sauvegardé masquerait la
        // sélection qu'on vient de faire.
        private void MarquerGroupeDeplieApresRecherche(string nom)
        {
            if (!_rechercheNavActive) return;
            var groupes = GroupesNav();
            for (int i = 0; i < groupes.Length; i++)
                if (groupes[i].Noms.Contains(nom)) _expansionsAvantRecherche[i] = true;
        }

        // Navigation (v52) : reconstruit les 4 listes, en gardant la
        // page affichée sélectionnée.
        private void ReconstruireNav()
        {
            bool aJour = _entreesControles != null
                && ReferenceEquals(navControles.ItemsSource, _entreesControles)
                && ReferenceEquals(navSystemes.ItemsSource, _entreesSystemes)
                && ReferenceEquals(navPartages.ItemsSource, _entreesPartages)
                && ReferenceEquals(navGenerateur.ItemsSource, _entreesGenerateur);
            if (!aJour)
            {
                _entreesControles = EntreesNav(_navControles);
                _entreesSystemes = EntreesNav(_navSystemes);
                _entreesPartages = EntreesNav(_navPartages);
                _entreesGenerateur = EntreesNav(_navGenerateur);
                bool avant = _navProgramme;
                _navProgramme = true;
                try
                {
                    navControles.ItemsSource = _entreesControles;
                    navSystemes.ItemsSource = _entreesSystemes;
                    navPartages.ItemsSource = _entreesPartages;
                    navGenerateur.ItemsSource = _entreesGenerateur;
                }
                finally { _navProgramme = avant; }
            }
            SynchroNavGen(_pageCourante);
            // Recherche active pendant une reconstruction (v54,
            // lot I) : la reconstruction vient de remettre les listes
            // complètes ; on réapplique le filtre courant pour que
            // l'affichage filtré (groupes masqués / dépliés) reste
            // cohérent.
            string texteRecherche = navSearch?.Text ?? string.Empty;
            if (texteRecherche.Length > 0) AppliquerFiltreNav(texteRecherche);
        }

        // ===== Textes dynamiques (v59) =====

        // Pose tous les textes calculés en C# (tampons de version,
        // valeurs des démos, navigation, blocs de code). Appelée au
        // démarrage ; chaque Actualiser* est aussi rappelée par le
        // handler de sa démo quand l'état change. Remplace
        // l'ancienne réapplication à chaque bascule de langue (v52) :
        // la vitrine est française seulement, les textes du XAML
        // sont en dur.
        private void ActualiserTextesDynamiques()
        {
            // v59 : Language fr-FR fixe (aussi posée dans le XAML) —
            // les contrôles à UiLanguage vide héritent et localisent
            // leurs infobulles / statut / correcteur en français,
            // comme quand l'ancienne bascule était sur Français.
            Language = XmlLanguage.GetLanguage("fr-FR");
            // v54 (V15) : seuls les blocs de code de la page affichée
            // sont remplis tout de suite ; les autres pages se
            // rempliront à leur prochaine visite (ShowPage).
            RemplirCodesCopierColler(_pageCourante);
            ReconstruireNav();
            ReconstruireThemesCombo();
            ActualiserTampons();
            ActualiserDateChoisie();
            ActualiserThemeActuel();
            ActualiserFiltreStatut();
            ActualiserVue();
            ActualiserTaille();
            ActualiserThemeApercu();
            ActualiserSliderValeur();
            ActualiserRatingValeur();
            ActualiserPagination();
            ActualiserPlage();
            ActualiserHeure();
            ActualiserAutoChoix();
            ActualiserSegValeur();
            ActualiserSilencieux();
            ActualiserColorConfirme();
            ActualiserColorJournal();
            ActualiserTimeJournal();
            ActualiserAutoJournal();
        }

        // Tampons de version (v52) : « v51 — 31 contrôles » /
        // « v51 — 31 controls » et « Librairie v51 — ... » /
        // « Library v51 — ... ».
        private void ActualiserTampons()
        {
            // Titre de fenêtre dynamique (2026-12-17) : posé depuis
            // LibraryVersion.Version comme la sidebar, jamais codé en dur
            // dans le XAML (il restait en arrière à chaque version).
            Title = string.Format("Vitrine CustomObjectWPF — v{0}",
                LibraryVersion.Version);
            if (txtVersionSidebar != null)
                txtVersionSidebar.Text = string.Format("v{0} — {1} contrôles",
                    LibraryVersion.Version, _navControles.Length);
            if (txtBibliothequeAccueil != null)
                txtBibliothequeAccueil.Text = string.Format("Librairie v{0} — projet CustomObjectWPF à référencer dans ton projet (ProjectReference ou NuGet), aucune déclaration xmlns à ajouter : <ButtonCustom /> fonctionne tel quel, et c'est prêt.",
                    LibraryVersion.Version);
        }

        // Date choisie (v52) : « Date choisie : 25/12/2026 » /
        // « Chosen date: 25/12/2026 ».
        private void ActualiserDateChoisie()
        {
            if (txtDateChoisie == null || dateSelectedDemo == null) return;
            txtDateChoisie.Text = dateSelectedDemo.SelectedDate.HasValue
                ? string.Format("Date choisie : {0:dd/MM/yyyy}", dateSelectedDemo.SelectedDate.Value)
                : string.Empty;
        }

        private void ActualiserSliderValeur()
        {
            if (txtSliderValeur != null && sliderDemo != null)
                txtSliderValeur.Text = string.Format("Valeur : {0:0}", sliderDemo.Value);
        }

        private void ActualiserRatingValeur()
        {
            if (txtValeurRating != null && ratingDemo != null)
                txtValeurRating.Text = "Valeur : "
                    + ratingDemo.Value.ToString(CultureInfo.InvariantCulture);
        }

        private void ActualiserPagination()
        {
            if (txtPagePagination != null && paginationDemo != null)
                txtPagePagination.Text = string.Format("Page : {0}", paginationDemo.CurrentPage);
        }

        private void ActualiserPlage()
        {
            if (txtPlageRange != null && rangeDemo != null)
                txtPlageRange.Text = string.Format("Plage : {0} – {1}",
                    rangeDemo.LowerValue.ToString(CultureInfo.InvariantCulture),
                    rangeDemo.UpperValue.ToString(CultureInfo.InvariantCulture));
        }

        private void ActualiserHeure()
        {
            if (txtHeureTime != null && timeDemo != null)
                txtHeureTime.Text = string.Format("Heure choisie : {0}",
                    timeDemo.SelectedTime.HasValue
                        ? timeDemo.SelectedTime.Value.ToString(@"hh\:mm", CultureInfo.InvariantCulture)
                        : "(aucune)");
        }

        private void ActualiserAutoChoix()
        {
            if (txtAutoChoix != null)
            {
                if (string.IsNullOrEmpty(_choixVille))
                    txtAutoChoix.Text = "Aucune ville choisie pour l'instant.";
                else
                    txtAutoChoix.Text = string.Format("Ville choisie : {0}", _choixVille);
            }
            if (txtAutoVilles != null)
            {
                if (string.IsNullOrEmpty(_choixVilles))
                    txtAutoVilles.Text = "Ville choisie : aucune.";
                else
                    txtAutoVilles.Text = string.Format("Ville choisie : {0}", _choixVilles);
            }
            if (txtAutoLangages != null)
            {
                if (string.IsNullOrEmpty(_choixLangage))
                    txtAutoLangages.Text = "Langage choisi : aucun.";
                else
                    txtAutoLangages.Text = string.Format("Langage choisi : {0}", _choixLangage);
            }
        }

        private void ActualiserSegValeur()
        {
            if (txtSegValeur == null || segDemo == null) return;
            // v56 : SelectedIndex vaut 0 par défaut, il y a toujours
            // un choix (plus de branche « aucun choix ») ; l'item
            // est un SegmentedItem, on affiche son Text français.
            txtSegValeur.Text = "Choix : "
                + (segDemo.SelectedItem as SegmentedItem)?.Text;
        }

        private void ActualiserVue()
        {
            if (txtVuePeriode == null) return;
            txtVuePeriode.Text = _vueCle switch
            {
                "Week" => "Vue Semaine : tes 7 prochains jours, réunions et deadlines.",
                "Month" => "Vue mois : le mois d'un coup d'œil, 30 jours sur une grille.",
                _ => "Vue jour : ta journée heure par heure, une colonne.",
            };
        }

        private void ActualiserTaille()
        {
            if (txtTaille == null) return;
            txtTaille.Text = _tailleCle switch
            {
                "S" => string.Format("Taille choisie : S — 34,95 $"),
                "M" => string.Format("Taille choisie : M — 36,95 $"),
                "L" => string.Format("Taille choisie : L — 38,95 $"),
                _ => "Choisis une taille.",
            };
        }

        private void ActualiserThemeApercu()
        {
            if (apercuTheme == null || txtTheme == null) return;
            if (_themeApercuCle == "Dark")
            {
                apercuTheme.Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x1E));
                txtTheme.Foreground = Brushes.White;
                txtTheme.Text = "Dark : fond #FF1E1E1E, texte blanc — le segment actif reste cyan.";
            }
            else
            {
                apercuTheme.Background = Brushes.White;
                txtTheme.Foreground = Brushes.Black;
                txtTheme.Text = "Light : fond blanc, texte noir — le segment actif reste cyan.";
            }
        }

        private void ActualiserFiltreStatut()
        {
            if (lstTaches == null || txtFiltreStatut == null) return;
            IEnumerable<Tache> visibles = _filtreTachesCle == "All"
                ? _taches
                : _taches.Where(t => t.Statut == _filtreTachesCle);
            lstTaches.ItemsSource = visibles.Select(t => t.Nom).ToList();
            txtFiltreStatut.Text = string.Format("{0} tâche(s) — filtre : {1}",
                lstTaches.Items.Count, TexteFiltre(_filtreTachesCle));
        }


        private void NavAccueil_Click(object sender, MouseButtonEventArgs e) => ShowPage("Home");


        // Vrai pendant les poses programmatiques de la navigation
        // (filtrage par la recherche, synchro, reconstruction) :
        // SelectionChanged ne navigue que sur un vrai clic.
        // Sans ce garde, remplacer ItemsSource à chaque frappe
        // gardait l'ancien index et sélectionnait une autre page
        // tout seul, en plus du lag de reconstruction.
        private bool _navProgramme;

        private void NavSection_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_navProgramme) return;
            if (sender is ListBoxCustom liste && liste.SelectedItem is EntreeNav entree && entree.Cle != _pageCourante) ShowPage(entree.Cle);
        }

        private void NavSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            AppliquerFiltreNav(navSearch.Text ?? string.Empty);
        }

        // Filtrage de la barre latérale par la recherche (v37, groupes
        // repliables v54 lot I). Appelé à chaque frappe et réappliqué
        // après une reconstruction pendant une recherche active
        // (ReconstruireNav).
        private void AppliquerFiltreNav(string filtre)
        {
            // À la première frappe, on sauvegarde l'état déplié/replié
            // de chaque groupe : pendant la recherche les groupes avec
            // résultats sont forcés dépliés, et l'état sauvegardé est
            // restauré quand le champ est vidé.
            bool rechercheActive = filtre.Length > 0;
            if (rechercheActive && !_rechercheNavActive)
            {
                var groupes = GroupesNav();
                for (int i = 0; i < groupes.Length; i++)
                    _expansionsAvantRecherche[i] = groupes[i].Groupe.IsExpanded;
                _rechercheNavActive = true;
            }
            // Recherche poussée (v37) : le filtre porte aussi sur les
            // propriétés. Ex. « CornerRadius » montre tous les contrôles
            // qui ont cette propriété (via _indexRecherche), pas seulement
            // les contrôles dont le nom contient le texte.
            var controlesParPropriete = _indexRecherche
                .Where(entree => entree.Propriete.Length > 0
                    && entree.Propriete.Contains(filtre, StringComparison.OrdinalIgnoreCase))
                .Select(entree => entree.Controle)
                .Distinct(StringComparer.Ordinal);
            // Chaque section montre seulement ce qui correspond au filtre ;
            // une section vide est masquée (groupe entier, en-tête inclus).
            foreach (var groupeNav in GroupesNav())
                FiltrerSectionNav(groupeNav.Liste, groupeNav.Groupe, groupeNav.Noms, filtre, controlesParPropriete, rechercheActive);
            if (!rechercheActive && _rechercheNavActive)
            {
                var groupes = GroupesNav();
                for (int i = 0; i < groupes.Length; i++)
                    groupes[i].Groupe.IsExpanded = _expansionsAvantRecherche[i];
                _rechercheNavActive = false;
            }
            // La page courante reste sélectionnée si elle est encore visible.
            SynchroNavGen(_pageCourante);
            MettreAJourSuggestions(filtre);
        }

        private void FiltrerSectionNav(ListBoxCustom liste, ExpanderCustom groupe, string[] noms, string filtre, IEnumerable<string> parPropriete, bool rechercheActive)
        {
            // RA6.1 : TextChanged peut partir pendant l'initialisation.
            if (liste == null || groupe == null) return;
            var visibles = EntreesNav(noms)
                .Where(e => e.Nom.Contains(filtre, StringComparison.OrdinalIgnoreCase)
                    || e.Cle.Contains(filtre, StringComparison.OrdinalIgnoreCase)
                    || parPropriete.Contains(e.Cle))
                .ToList();
            // Anti-lag : ne pas remplacer ItemsSource quand la
            // liste visible est la même qu'à la frappe précédente
            // (remplacer reconstruit tous les conteneurs et
            // resélectionne par index).
            bool memeListe = liste.ItemsSource is List<EntreeNav> actuelle
                && actuelle.Count == visibles.Count
                && actuelle.Zip(visibles, (a, b) => a.Cle == b.Cle).All(egal => egal);
            if (!memeListe)
            {
                bool avant = _navProgramme;
                _navProgramme = true;
                try { liste.ItemsSource = visibles; }
                finally { _navProgramme = avant; }
            }
            // Groupe vide = masqué au complet (en-tête + liste) ;
            // groupe avec résultats = visible, et forcé déplié pendant
            // une recherche active pour montrer les résultats même si
            // l'utilisateur l'avait replié (v54, lot I). Hors
            // recherche, on ne touche pas à IsExpanded : c'est
            // l'utilisateur (ou la restauration ci-dessus) qui décide.
            groupe.Visibility = visibles.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
            if (rechercheActive && visibles.Count > 0) groupe.IsExpanded = true;
        }

        // Le thème choisi dans la barre latérale : on l'applique, et la
        // page Thèmes (si elle est affichée) est mise à jour aussi.
        private bool _syncThemeCombo;

        private void AppliquerThemeChoisi()
        {
            // RA6.1 : SelectionChanged peut partir pendant l'initialisation.
            // _syncThemeCombo : selection posee par la synchro sur
            // Current (ReconstruireThemesCombo), pas par l'utilisateur :
            // ne pas re-appliquer le theme deja actif.
            if (themeCombo == null || _syncThemeCombo) return;
            if (themeCombo.SelectedItem is ChoixTheme choix && ThemeManager.ApplyTheme(choix.Cle))
                ApresChangementTheme();
        }

        // v54 (V15) : même garde que ReconstruireNav — le sélecteur de
        // thème était reconstruit deux fois au démarrage (constructeur
        // puis ActualiserTextesDynamiques), et la 2e reconstruction
        // redéclenchait ApplyTheme du thème déjà actif via
        // SelectionChanged. La signature couvre le thème courant et
        // le nombre de thèmes enregistrés : si l'un change, on
        // reconstruit.
        private string? _signatureThemesCombo;
        private List<ChoixTheme>? _choixThemesCombo;

        // Sélecteur de thème (v52) : reconstruit la liste des noms
        // français, en gardant le thème courant sélectionné.
        private void ReconstruireThemesCombo()
        {
            string cle = ThemeManager.CurrentName ?? "Dark";
            string signature = cle + "|" + ThemeManager.Themes.Count;
            if (_signatureThemesCombo == signature
                && ReferenceEquals(themeCombo.ItemsSource, _choixThemesCombo))
                return;
            _signatureThemesCombo = signature;
            _choixThemesCombo = ThemesChoix();
            _syncThemeCombo = true;
            try
            {
                themeCombo.ItemsSource = _choixThemesCombo;
                themeCombo.DisplayMemberPath = "Nom";
                // Suit Current : si le theme actif n'est pas dans la
                // liste (retire), aucune selection plutot qu'une fausse.
                themeCombo.SelectedItem = _choixThemesCombo.FirstOrDefault(c => c.Cle == cle);
            }
            finally { _syncThemeCombo = false; }
        }

        // « Thème actif : Dark. » — le nom affiché est français
        // (NomTheme), la clé du registre reste "Dark" etc.
        private void ActualiserThemeActuel()
        {
            if (txtThemeActuel != null)
                txtThemeActuel.Text = string.Format("Thème actif : {0}.",
                    NomTheme(ThemeManager.CurrentName ?? "Dark"));
        }

        // ===== Recherche poussée : autocomplétion (v37) =====

        // Suggestions pendant qu'on tape (max 8) : d'abord les contrôles dont
        // le nom contient le texte, puis les propriétés. Ex. « corner » donne
        // « CornerRadius — ButtonCustom », « CornerRadius — CheckBoxCustom »…
        // La v37 ajoute ItemsSource + suggestions au SearchBoxCustom (autre
        // worker) : le coordinateur pourra remplacer cette Popup par les
        // suggestions natives du SearchBoxCustom v37 — l'index et la
        // navigation (AllerALaSuggestion) restent les mêmes.
        private void MettreAJourSuggestions(string filtre)
        {
            if (string.IsNullOrWhiteSpace(filtre) || filtre.Trim().Length < 2)
            {
                _suggestionsCourantes = new List<EntreeRecherche>();
                popupSuggestions.IsOpen = false;
                return;
            }
            string texte = filtre.Trim();
            var parControle = _indexRecherche.Where(entree =>
                entree.Propriete.Length == 0
                && (entree.Controle.Contains(texte, StringComparison.OrdinalIgnoreCase)
                    || NomPage(entree.Controle).Contains(texte, StringComparison.OrdinalIgnoreCase)));
            var parPropriete = _indexRecherche.Where(entree =>
                entree.Propriete.Length > 0
                && entree.Propriete.Contains(texte, StringComparison.OrdinalIgnoreCase));
            _suggestionsCourantes = parControle.Concat(parPropriete).Take(8).ToList();
            if (_suggestionsCourantes.Count == 0)
            {
                popupSuggestions.IsOpen = false;
                return;
            }
            lstSuggestions.ItemsSource = _suggestionsCourantes.Select(entree => entree.Affichage).ToList();
            lstSuggestions.SelectedIndex = -1;
            // Largeur = celle du champ de recherche (posée en code : un
            // Binding ElementName ne traverse pas la Popup de façon fiable).
            lstSuggestions.Width = navSearch.ActualWidth;
            popupSuggestions.IsOpen = true;
        }

        private void AllerALaSuggestion(EntreeRecherche entree)
        {
            popupSuggestions.IsOpen = false;
            // On vide la recherche (comme HomeCard_Click) : la nav revient
            // complète et la Popup ne se rouvre pas.
            if (!string.IsNullOrEmpty(navSearch.Text)) navSearch.Text = string.Empty;
            if (entree.Propriete.Length == 0) ShowPage(entree.Controle);
            else AllerALaCarte(entree.Controle, entree.Propriete);
        }

        // Clic seulement : sélectionner une suggestion au clavier
        // (flèches) ne navigue pas ; Entrée ou clic, oui.
        private void Suggestions_Click(object sender, MouseButtonEventArgs e)
        {
            if (lstSuggestions.SelectedItem is string affichage)
            {
                EntreeRecherche entree = _suggestionsCourantes.FirstOrDefault(s => s.Affichage == affichage);
                if (!string.IsNullOrEmpty(entree.Controle)) AllerALaSuggestion(entree);
            }
        }

        private void NavSearch_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && popupSuggestions.IsOpen)
            {
                popupSuggestions.IsOpen = false;
                e.Handled = true;
            }
            else if (e.Key == Key.Down && popupSuggestions.IsOpen && _suggestionsCourantes.Count > 0)
            {
                lstSuggestions.SelectedIndex = 0;
                lstSuggestions.Focus();
                e.Handled = true;
            }
            else if (e.Key == Key.Enter && popupSuggestions.IsOpen && _suggestionsCourantes.Count > 0)
            {
                // Entrée = première suggestion (la recherche simple continue
                // de marcher : sans suggestion, Entrée ne fait rien ici).
                AllerALaSuggestion(_suggestionsCourantes[0]);
                e.Handled = true;
            }
        }

        private void Suggestions_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && lstSuggestions.SelectedItem is string affichage)
            {
                EntreeRecherche entree = _suggestionsCourantes.FirstOrDefault(s => s.Affichage == affichage);
                if (!string.IsNullOrEmpty(entree.Controle)) AllerALaSuggestion(entree);
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                popupSuggestions.IsOpen = false;
                navSearch.Focus();
                e.Handled = true;
            }
        }

        // Navigue vers la page du contrôle, puis fait défiler jusqu'à la
        // carte de la propriété (le titre de la carte = le nom de la
        // propriété, RA11.5). Le défilement attend le rendu de la page
        // (DispatcherPriority.Loaded) : ShowPage vient de changer la
        // visibilité, la carte n'a pas encore sa position.
        private void AllerALaCarte(string controle, string propriete)
        {
            ShowPage(controle);
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (!_pages.TryGetValue(controle, out UIElement? page) || page is not StackPanel panneau) return;
                foreach (UIElement enfant in panneau.Children)
                {
                    if (enfant is not Border carte || carte.Child is not StackPanel contenu) continue;
                    foreach (UIElement element in contenu.Children)
                    {
                        if (element is TextBlock titre && TitreCarteCorrespond(titre.Text, propriete))
                        {
                            carte.BringIntoView();
                            return;
                        }
                    }
                }
            }), DispatcherPriority.Loaded);
        }

        // Le titre d'une carte correspond-il à la propriété cherchée ?
        // « ValueTooltipFormat » -> oui pour ValueTooltipFormat,
        // « Format = prix » -> oui pour Format, « OnTrackImage / OffTrackImage »
        // -> oui pour OnTrackImage ET pour OffTrackImage (une entrée par
        // moitié dans l'index), « TabSpacing avec TabPosition = Left » -> oui
        // pour TabSpacing. Compare sans casse. Si aucune carte ne correspond
        // (titre de démo), on reste simplement en haut de la page.
        private static bool TitreCarteCorrespond(string titre, string propriete)
        {
            string propre = titre ?? string.Empty;
            int nouveau = propre.IndexOf(" (nouveau", StringComparison.Ordinal);
            if (nouveau >= 0) propre = propre[..nouveau];
            int tiret = propre.IndexOf(" — ", StringComparison.Ordinal);
            if (tiret >= 0) propre = propre[..tiret];
            int deuxPoints = propre.IndexOf(" : ", StringComparison.Ordinal);
            if (deuxPoints >= 0) propre = propre[..deuxPoints];
            foreach (string partie in propre.Split(" / "))
            {
                string candidat = partie.Split(" = ")[0].Trim();
                int parenthese = candidat.IndexOf(" (", StringComparison.Ordinal);
                if (parenthese >= 0) candidat = candidat[..parenthese].Trim();
                if (candidat.Equals(propriete, StringComparison.OrdinalIgnoreCase)
                    || candidat.StartsWith(propriete + " ", StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            // v37 : le nom peut aussi être entre parenthèses dans le titre
            // (ex. « Récupérer l'heure (TimeChanged) », « Récupérer la plage
            // (LowerValueChanged / UpperValueChanged) » — le « / » est DANS
            // les parenthèses, on les scanne sur le titre entier).
            int debut = 0;
            while (true)
            {
                int ouv = propre.IndexOf("(", debut, StringComparison.Ordinal);
                if (ouv < 0) break;
                int fer = propre.IndexOf(")", ouv, StringComparison.Ordinal);
                if (fer < 0) break;
                foreach (string sous in propre[(ouv + 1)..fer].Split(" / "))
                {
                    if (sous.Trim().Equals(propriete, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
                debut = fer + 1;
            }
            return false;
        }

        private void HomeCard_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (sender is Border carte && carte.Tag is string nom)
            {
                if (!string.IsNullOrEmpty(navSearch.Text)) navSearch.Text = string.Empty;
                ShowPage(nom);
            }
        }

        private void SliderDemo_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (txtSliderValeur != null) txtSliderValeur.Text = string.Format("Valeur : {0:0}", sliderDemo.Value);
        }

        // ===== v56 : démos des nouvelles cartes =====

        private void SliderDragDemo_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            // IsLoaded : la pose initiale en XAML ne compte pas
            // comme un pas de glissement.
            if (sliderDragDemo?.IsLoaded == true) _sliderDragPas++;
        }

        private void SliderDragDemo_DragCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e)
        {
            if (txtSliderDrag == null || sliderDragDemo == null) return;
            txtSliderDrag.Text = string.Format("Relâché à {0} (après {1} pas)", sliderDragDemo.Value, _sliderDragPas);
            _sliderDragPas = 0;
        }

        private void RangeDragDemo_DragCompleted(object sender, RangeDragCompletedEventArgs e)
        {
            if (txtRangeDrag == null || rangeDragDemo == null) return;
            txtRangeDrag.Text = string.Format("Borne {0} relâchée : {1} – {2}", e.DraggedThumb, rangeDragDemo.LowerValue, rangeDragDemo.UpperValue);
        }

        private void ComboIndexDemo_Click(object sender, RoutedEventArgs e)
        {
            if (comboIndexDemo == null || sender is not Button bouton) return;
            comboIndexDemo.SelectedIndex = bouton.Tag as string == "0" ? 0 : -1;
        }

        private void ComboValueDemo_Click(object sender, RoutedEventArgs e)
        {
            if (comboValueDemo == null || sender is not Button bouton) return;
            comboValueDemo.SelectedValue = bouton.Tag as string == "20" ? 20 : 999;
        }

        private void ComboExpositionDemo_Click(object sender, RoutedEventArgs e)
        {
            if (comboExpositionDemo == null) return;
            comboExpositionDemo.ExposeItemsToAutomationWhenClosed =
                !comboExpositionDemo.ExposeItemsToAutomationWhenClosed;
            ActualiserExpositionDemo();
        }

        // Compte d'enfants UIA liste fermée : 0 item quand
        // l'opt-in est actif (faux), 2 000 au défaut (vrai).
        private void ActualiserExpositionDemo()
        {
            if (comboExpositionDemo == null || txtExpositionDemo == null) return;
            var peer = System.Windows.Automation.Peers.UIElementAutomationPeer
                .CreatePeerForElement(comboExpositionDemo);
            int enfants = peer?.GetChildren()?.Count ?? -1;
            txtExpositionDemo.Text = string.Format(
                "ExposeItemsToAutomationWhenClosed = {0} · enfants UIA liste fermée : {1}",
                comboExpositionDemo.ExposeItemsToAutomationWhenClosed, enfants);
        }

        private void RichSilencieux_TextChanged(object? sender, EventArgs e)
        {
            _silencieuxCompteur++;
            ActualiserSilencieux();
        }

        private void ActualiserSilencieux()
        {
            if (txtSilencieuxCompteur != null)
                txtSilencieuxCompteur.Text = string.Format("Événements TextChanged reçus : {0}", _silencieuxCompteur);
        }

        private void BtnPoseNormale_Click(object sender, RoutedEventArgs e)
        {
            if (richSilencieux != null) richSilencieux.Text = "Texte posé normalement.";
        }

        private void BtnPoseSilencieuse_Click(object sender, RoutedEventArgs e)
        {
            if (richSilencieux == null) return;
            using (SilentUpdate.Begin())
            {
                richSilencieux.Text = "Texte posé en silence.";
            }
        }


        // ===== StyledText / MarkdownText (v60) : sauvegarde JSON =====

        // IMPL-RTB début
        // RichTextBoxCustom — LinkClicked : observer, laisser ouvrir.
        private void RichTextLiens_LinkClicked(object sender, LinkClickedEventArgs e)
        {
            if (lienCliqueTexte == null) return;
            lienCliqueTexte.Text = $"Lien cliqué : « {e.Text} » → {e.Uri}";
            // e.Handled reste false : le navigateur s'ouvre comme avant.
        }

        // RichTextBoxCustom — LinkClicked intercepté : confirmer / router.
        private void RichTextLiensIntercepte_LinkClicked(object sender, LinkClickedEventArgs e)
        {
            e.Handled = true; // la librairie n'ouvre rien : on décide ici
            if (lienIntercepteTexte == null) return;
            if (e.Uri.Scheme == "mailto")
            {
                lienIntercepteTexte.Text = $"Courriel intercepté dans l'app : {e.Uri}";
                return;
            }
            var reponse = MessageBox.Show(
                $"Ouvrir « {e.Text} » ?\n\nDestination réelle : {e.Uri}",
                "Confirmer l'ouverture", MessageBoxButton.OKCancel);
            if (reponse == MessageBoxResult.OK)
                System.Diagnostics.Process.Start(
                    new System.Diagnostics.ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
            else
                lienIntercepteTexte.Text = "Ouverture refusée par l'utilisateur.";
        }

        // RichTextBoxCustom — LinkClicked depuis un Document posé en XAML.
        private void RichTextLiensDocument_LinkClicked(object sender, LinkClickedEventArgs e)
        {
            e.Handled = true;
            if (lienDocumentTexte == null) return;
            lienDocumentTexte.Text = $"Reçu : « {e.Text} » → {e.Uri}";
        }

        // RichTextBoxCustom — SelectedText lu à chaque changement de sélection.
        private void RichTextSelection_SelectionChanged(object sender, EventArgs e)
        {
            if (richTextSelection == null || selectionTexte == null) return;
            selectionTexte.Text = richTextSelection.HasSelection
                ? $"Sélection : « {richTextSelection.SelectedText} »"
                : "Sélection : (rien)";
        }

        // RichTextBoxCustom — barre externe : bascules + état coché.
        private void BoutonGrasExterne_Click(object sender, RoutedEventArgs e)
            => richTextBarreExterne?.ToggleBold();

        private void BoutonItaliqueExterne_Click(object sender, RoutedEventArgs e)
            => richTextBarreExterne?.ToggleItalic();

        private void BoutonSouligneExterne_Click(object sender, RoutedEventArgs e)
            => richTextBarreExterne?.ToggleUnderline();

        private void BoutonBarreExterne_Click(object sender, RoutedEventArgs e)
            => richTextBarreExterne?.ToggleStrikethrough();

        private void RichTextBarreExterne_SelectionChanged(object sender, EventArgs e)
        {
            if (richTextBarreExterne == null) return;
            // true = tout, false = rien, null = mixte (bouton décoché :
            // un clic uniformise).
            if (boutonGrasExterne != null)
                boutonGrasExterne.IsChecked = richTextBarreExterne.SelectionIsBold == true;
            if (boutonItaliqueExterne != null)
                boutonItaliqueExterne.IsChecked = richTextBarreExterne.SelectionIsItalic == true;
            if (boutonSouligneExterne != null)
                boutonSouligneExterne.IsChecked = richTextBarreExterne.SelectionIsUnderline == true;
            if (boutonBarreExterne != null)
                boutonBarreExterne.IsChecked = richTextBarreExterne.SelectionIsStrikethrough == true;
        }

        // RichTextBoxCustom — Apply* : couleurs, police, taille, alignement, listes.
        private void BoutonCouleurRouge_Click(object sender, RoutedEventArgs e)
            => richTextApply?.ApplyColor(Colors.Red);

        private void BoutonCouleurBleu_Click(object sender, RoutedEventArgs e)
            => richTextApply?.ApplyColor(Colors.Blue);

        private void BoutonDerniereCouleur_Click(object sender, RoutedEventArgs e)
            => richTextApply?.ApplyColor();

        private void BoutonSurligner_Click(object sender, RoutedEventArgs e)
            => richTextApply?.ApplyHighlight();

        // ApplyHighlight(couleur explicite) : pose cette couleur au lieu
        // de basculer le jaune par défaut.
        private void BoutonSurlignerOrange_Click(object sender, RoutedEventArgs e)
            => richTextApply?.ApplyHighlight(Colors.Orange);

        // Grand tableau Markdown (nouveau v0.1.77) : 500 lignes x 5
        // colonnes = 2 500 cellules (> 2 000, seuil du découpage
        // interne). Généré à la demande seulement, pour ne pas
        // alourdir l'ouverture de la page. La preuve relit
        // MarkdownText : refusionné en un seul tableau, lignes et
        // cellules comptées sur le texte récupéré.
        private void GenererGrandTableau_Click(object sender, RoutedEventArgs e)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("| ligne | nom | prix | note | ville |");
            sb.AppendLine("|:---|:---|---:|:---:|---|");
            for (int i = 1; i <= 500; i++)
                sb.AppendLine($"| {i} | article {i} | {i},00 | {(i % 5) + 1} | ville {i % 12} |");
            var chrono = System.Diagnostics.Stopwatch.StartNew();
            mdGrandTableau.MarkdownText = sb.ToString();
            chrono.Stop();
            string relu = mdGrandTableau.MarkdownText ?? string.Empty;
            int lignes = 0, cellules = 0;
            foreach (string ligne in relu.Split('\n'))
            {
                string l = ligne.Trim();
                if (!l.StartsWith("|") || l.Contains("---")) continue;
                lignes++;
                cellules += l.Count(ch => ch == '|') - 1;
            }
            bool debut = relu.Contains("article 1 |");
            bool fin = relu.Contains("article 500 |");
            txtGrandTableauStatut.Text =
                $"Posé en {chrono.ElapsedMilliseconds} ms — relu depuis MarkdownText : " +
                $"{lignes} lignes (en-tête + 500), {cellules} cellules, " +
                $"première ligne {(debut ? "présente" : "ABSENTE")}, " +
                $"dernière ligne {(fin ? "présente" : "ABSENTE")} : contenu intact, " +
                "découpage interne invisible.";
        }

        private void BoutonPolice_Click(object sender, RoutedEventArgs e)
            => richTextApply?.ApplyFontFamily("Georgia");

        private void BoutonTaille_Click(object sender, RoutedEventArgs e)
            => richTextApply?.ApplyFontSize(20);

        private void BoutonCentrer_Click(object sender, RoutedEventArgs e)
            => richTextApply?.ApplyAlignment(TextAlignment.Center);

        private void BoutonPuces_Click(object sender, RoutedEventArgs e)
            => richTextApply?.ToggleBulletedList();

        private void BoutonNumeros_Click(object sender, RoutedEventArgs e)
            => richTextApply?.ToggleNumberedList();
        private void BoutonEffacerFormat_Click(object sender, RoutedEventArgs e)
            => richTextApply?.ClearFormatting();
        // IMPL-RTB fin

        private void BtnJsonSerialiser_Click(object sender, RoutedEventArgs e)
        {
            if (styJsonDemo == null || txtJsonDemo == null) return;
            // La note formatée part en JSON telle quelle : la chaîne
            // StyledText garde gras, couleurs et échappements.
            txtJsonDemo.Text = JsonSerializer.Serialize(new { note = styJsonDemo.StyledText });
            if (txtJsonResultat != null)
                txtJsonResultat.Text = "Sérialisé : la chaîne StyledText est dans le champ JSON. Modifie-la si tu veux, puis recharge.";
        }

        private void BtnJsonRecharger_Click(object sender, RoutedEventArgs e)
        {
            if (styJsonDemo == null || txtJsonDemo == null) return;
            try
            {
                using JsonDocument doc = JsonDocument.Parse(txtJsonDemo.Text);
                string note = doc.RootElement.GetProperty("note").GetString() ?? string.Empty;
                styJsonDemo.StyledText = note;
                if (txtJsonResultat != null)
                    txtJsonResultat.Text = "Rechargé : la note est reposée dans StyledText, styles compris.";
            }
            catch (Exception ex)
            {
                // JSON illisible : on le dit, on ne plante pas la vitrine.
                if (txtJsonResultat != null)
                    txtJsonResultat.Text = "JSON illisible (" + ex.GetType().Name + ") : rien n'a été rechargé. Sérialise d'abord, ou corrige le champ.";
            }
        }

        private void BtnToastShow_Click(object sender, RoutedEventArgs e)
        {
            if (grilleToastShow == null || sender is not Button bouton) return;
            ToastType type = (bouton.Tag as string) switch
            {
                "Success" => ToastType.Success,
                "Warning" => ToastType.Warning,
                "Error" => ToastType.Error,
                _ => ToastType.Info
            };
            string titre = type switch
            {
                ToastType.Success => "Succès",
                ToastType.Warning => "Attention",
                ToastType.Error => "Erreur",
                _ => "Info"
            };
            string message = type switch
            {
                ToastType.Success => "Tout a fonctionné.",
                ToastType.Warning => "Vérifie ce champ.",
                ToastType.Error => "Quelque chose a échoué.",
                _ => "Message d'information."
            };
            ToastCustom.Show(grilleToastShow, titre, message, type);
        }

        private void ChipDemo_Click(object sender, RoutedEventArgs e)
        {
            // Exclusif : le code décide qui est le chip actif
            // (le bouton ne bascule jamais tout seul).
            if (chipTous == null || chipActifs == null || chipArchives == null) return;
            chipTous.IsSelected = sender == chipTous;
            chipActifs.IsSelected = sender == chipActifs;
            chipArchives.IsSelected = sender == chipArchives;
        }

        private void ColorConfirmeDemo_ColorConfirmed(object sender, ColorConfirmedEventArgs e)
        {
            _colorConfirmeCompteur++;
            _colorConfirmeDernier = e.IsEmpty
                ? "aucune couleur"
                : e.NewColor.ToString();
            ActualiserColorConfirme();
        }

        private void ActualiserColorConfirme()
        {
            if (txtColorConfirme == null || _colorConfirmeCompteur == 0) return;
            txtColorConfirme.Text = string.Format("Confirmations : {0} — dernier choix : {1}", _colorConfirmeCompteur, _colorConfirmeDernier);
        }

        private void ColorJournalDemo_DropDownOpened(object sender, RoutedEventArgs e)
        {
            _colorJournalOuvertures++;
            _colorJournalDernier = "DropDownOpened";
            ActualiserColorJournal();
        }

        private void ColorJournalDemo_DropDownClosed(object sender, RoutedEventArgs e)
        {
            _colorJournalFermetures++;
            _colorJournalDernier = "DropDownClosed";
            ActualiserColorJournal();
        }

        private void ActualiserColorJournal()
        {
            if (txtColorJournal == null || _colorJournalOuvertures + _colorJournalFermetures == 0) return;
            txtColorJournal.Text = string.Format("Ouvertures : {0} · Fermetures : {1} — dernier : {2}", _colorJournalOuvertures, _colorJournalFermetures, _colorJournalDernier);
        }

        private void AutoJournalDemo_DropDownOpened(object sender, RoutedEventArgs e)
        {
            _autoJournalOuvertures++;
            _autoJournalDernier = "DropDownOpened";
            ActualiserAutoJournal();
        }

        private void AutoJournalDemo_DropDownClosed(object sender, RoutedEventArgs e)
        {
            _autoJournalFermetures++;
            _autoJournalDernier = "DropDownClosed";
            ActualiserAutoJournal();
        }

        private void ActualiserAutoJournal()
        {
            if (txtAutoJournal == null || _autoJournalOuvertures + _autoJournalFermetures == 0) return;
            txtAutoJournal.Text = string.Format("Ouvertures : {0} · Fermetures : {1} — dernier : {2}", _autoJournalOuvertures, _autoJournalFermetures, _autoJournalDernier);
        }

        private void SearchJournalDemo_DropDownOpened(object sender, RoutedEventArgs e)
        {
            _searchJournalOuvertures++;
            _searchJournalDernier = "DropDownOpened";
            ActualiserSearchJournal();
        }

        private void SearchJournalDemo_DropDownClosed(object sender, RoutedEventArgs e)
        {
            _searchJournalFermetures++;
            _searchJournalDernier = "DropDownClosed";
            ActualiserSearchJournal();
        }

        private void ActualiserSearchJournal()
        {
            if (txtSearchJournal == null || _searchJournalOuvertures + _searchJournalFermetures == 0) return;
            txtSearchJournal.Text = string.Format("Ouvertures : {0} · Fermetures : {1} — dernier : {2}", _searchJournalOuvertures, _searchJournalFermetures, _searchJournalDernier);
        }

        // PasteRefused : journal du refus sur
        // chaque carte concernée + bouton qui met un texte
        // géant (10 000 001 caractères) dans le presse-papiers
        // pour déclencher le refus GlobalLimit.
        private void PreparerCollageGeant_Click(object sender, RoutedEventArgs e)
        {
            try { Clipboard.SetText(new string('d', 10_000_001)); }
            catch (Exception) { /* presse-papiers occupé : réessaie */ }
        }

        private static string TexteRefus(PasteRefusedEventArgs e)
            => string.Format("Collage refusé : {0} — tenté : {1} · capacité : {2}{3}",
                e.Reason, e.AttemptedLength, e.Capacity,
                e.IsDragDrop ? " · dépôt" : "");

        private void ChampRefusDemo_PasteRefused(object sender, PasteRefusedEventArgs e)
        {
            if (txtRefusTextBox != null) txtRefusTextBox.Text = TexteRefus(e);
        }

        private void SearchRefusDemo_PasteRefused(object sender, PasteRefusedEventArgs e)
        {
            if (txtRefusSearch != null) txtRefusSearch.Text = TexteRefus(e);
        }

        private void ComboRefusDemo_PasteRefused(object sender, PasteRefusedEventArgs e)
        {
            if (txtRefusCombo != null) txtRefusCombo.Text = TexteRefus(e);
        }

        private void AutoRefusDemo_PasteRefused(object sender, PasteRefusedEventArgs e)
        {
            if (txtRefusAuto != null) txtRefusAuto.Text = TexteRefus(e);
        }

        private void BtnPlafond100_Click(object sender, RoutedEventArgs e)
        {
            rtbPlafondDemo.MaxPasteTextChars = 100;
            txtPlafondValeur.Text = "Plafond actuel : 100";
        }

        private void BtnPlafondDefaut_Click(object sender, RoutedEventArgs e)
        {
            rtbPlafondDemo.MaxPasteTextChars = 10_000_000;
            txtPlafondValeur.Text = "Plafond actuel : 10 000 000";
        }

        private void RtbPlafondDemo_PasteRefused(object sender, PasteRefusedEventArgs e)
        {
            txtPlafondResultat.Text = TexteRefus(e);
        }

        private void RichRefusDemo_PasteRefused(object sender, PasteRefusedEventArgs e)
        {
            if (txtRefusRichText != null) txtRefusRichText.Text = TexteRefus(e);
        }

        private void TimeJournalDemo_DropDownOpened(object sender, RoutedEventArgs e)
        {
            _timeJournalOuvertures++;
            _timeJournalDernier = "DropDownOpened";
            ActualiserTimeJournal();
        }

        private void TimeJournalDemo_DropDownClosed(object sender, RoutedEventArgs e)
        {
            _timeJournalFermetures++;
            _timeJournalDernier = "DropDownClosed";
            ActualiserTimeJournal();
        }

        private void ActualiserTimeJournal()
        {
            if (txtTimeJournal == null || _timeJournalOuvertures + _timeJournalFermetures == 0) return;
            txtTimeJournal.Text = string.Format("Ouvertures : {0} · Fermetures : {1} — dernier : {2}", _timeJournalOuvertures, _timeJournalFermetures, _timeJournalDernier);
        }

        private void TagChangesDemo_TagsChanged(object sender, TagsChangedEventArgs e)
        {
            if (txtTagsChanges == null) return;
            txtTagsChanges.Text = string.Format("Ajoutés : {0} · Retirés : {1}",
                string.Join(", ", e.AddedTags), string.Join(", ", e.RemovedTags));
        }

        private void BtnTagChangesAjouter_Click(object sender, RoutedEventArgs e)
        {
            tagChangesDemo?.TryAddTag("WPF");
        }

        private void BtnTagChangesEffacer_Click(object sender, RoutedEventArgs e)
        {
            tagChangesDemo?.Tags?.Clear();
        }

        private void BtnTagChangesRemplacer_Click(object sender, RoutedEventArgs e)
        {
            if (tagChangesDemo != null)
                tagChangesDemo.Tags = new System.Collections.ObjectModel.ObservableCollection<string> { "C#", "XAML" };
        }

        private void BtnCloneTheme_Click(object sender, RoutedEventArgs e)
        {
            if (cloneAccent == null) return;
            Theme? perso = ThemeManager.CloneTheme("Dark");
            if (perso == null) return;
            perso.Name = "Perso";
            perso.Accent = new SolidColorBrush(cloneAccent.SelectedColor);
            ThemeManager.RegisterTheme("Perso", perso);
            if (!ThemeManager.ApplyTheme("Perso")) return;
            ReconstruireThemesCombo();
            ApresChangementTheme();
        }

        private void LangueCouleurDemo_Click(object sender, RoutedEventArgs e)
        {
            if (colorLangueDemo == null || sender is not FrameworkElement element) return;
            if (element.Tag is string langue)
                colorLangueDemo.UiLanguage = langue;
        }

        private void BtnToastPile_Click(object sender, RoutedEventArgs e)
        {
            if (grilleToastPile == null) return;
            // Quatre Show dans le même coin : empilés (v57).
            ToastCustom.Show(grilleToastPile, "Info", "Message d'information.", ToastType.Info, 8);
            ToastCustom.Show(grilleToastPile, "Succès", "Tout a fonctionné.", ToastType.Success, 8);
            ToastCustom.Show(grilleToastPile, "Attention", "Vérifie ce champ.", ToastType.Warning, 8);
            ToastCustom.Show(grilleToastPile, "Erreur", "Quelque chose a échoué.", ToastType.Error, 8);
        }

        private void BtnCoercition_Click(object sender, RoutedEventArgs e)
        {
            if (barreCoercition == null || sender is not Button bouton) return;
            barreCoercition.Value = (bouton.Tag as string) switch
            {
                "150" => 150,
                "NaN" => double.NaN,
                _ => 42
            };
        }

        // Démo Data JSON (v59) : SetDataValue écrit du JSON
        // ({"format":"CustomObjectWPF.Data;v1",...}) — les valeurs
        // avec ; / = et les espaces de bord survivent sans
        // échappement maison, et la chaîne brute affichée est le
        // JSON. L'ancien format XAML (groupe=menu;...) reste lu
        // partout ailleurs dans la vitrine.
        private void BtnDataEchap_Click(object sender, RoutedEventArgs e)
        {
            if (btnDataEchapDemo == null || txtDataEchap == null) return;
            DataHelper.SetDataValue(btnDataEchapDemo, "note", "a;b=c");
            DataHelper.SetDataValue(btnDataEchapDemo, "a=b", "x;y");
            DataHelper.SetDataValue(btnDataEchapDemo, "ville", "  Québec  ");
            txtDataEchap.Text = string.Format("note relue : « {0} » · clé a=b relue : « {1} » · ville relue : « {2} » · chaîne brute (JSON écrit par SetDataValue) : {3}",
                DataHelper.GetDataValue(btnDataEchapDemo, "note") ?? "",
                DataHelper.GetDataValue(btnDataEchapDemo, "a=b") ?? "",
                DataHelper.GetDataValue(btnDataEchapDemo, "ville") ?? "",
                DataHelper.GetData(btnDataEchapDemo) ?? "");
        }

        private void RatingDemo_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (txtValeurRating != null)
            {
                txtValeurRating.Text = "Valeur : " + e.NewValue.ToString(CultureInfo.InvariantCulture);
            }
        }

        private void BtnMettre4Rating_Click(object sender, RoutedEventArgs e)
        {
            ratingDemo.Value = 4;
        }
        private void RechercherSuivant_Click(object sender, RoutedEventArgs e)
        {
            if (richTextRecherche == null) return;
            richTextRecherche.SearchText = rechercheDemo?.Text ?? string.Empty;
            richTextRecherche.FindNext();
        }
        private void RechercherPrecedent_Click(object sender, RoutedEventArgs e)
        {
            if (richTextRecherche == null) return;
            richTextRecherche.SearchText = rechercheDemo?.Text ?? string.Empty;
            richTextRecherche.FindPrevious();
        }
        private void PaginationDemo_PageChanged(object sender, RoutedPropertyChangedEventArgs<int> e)
        {
            if (txtPagePagination != null)
            {
                txtPagePagination.Text = string.Format("Page : {0}", e.NewValue);
            }
        }
        private void BtnAllerPage7_Click(object sender, RoutedEventArgs e)
        {
            if (paginationDemo != null)
            {
                paginationDemo.CurrentPage = 7;
            }
        }
        // Démo RangeSliderCustom : les deux événements appellent le même
        // handler (même signature RoutedPropertyChangedEventArgs<double>).
        private void RangeDemo_ValeurChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (rangeDemo != null && txtPlageRange != null)
            {
                ActualiserPlage();
            }
        }
        private void BtnMettrePlageRange_Click(object sender, RoutedEventArgs e)
        {
            if (rangeDemo == null) return;
            rangeDemo.LowerValue = 10;
            rangeDemo.UpperValue = 90;
        }
        // AutoCompleteBoxCustom : le choix d'une suggestion.
        private void AutoChoixDemo_SuggestionSelected(object sender, SuggestionSelectedEventArgs e)
        {
            _choixVille = e.Suggestion as string;
            ActualiserAutoChoix();
        }

        private void AutoVillesDemo_SuggestionSelected(object sender, SuggestionSelectedEventArgs e)
        {
            _choixVilles = e.Suggestion as string;
            ActualiserAutoChoix();
        }

        private void AutoLangagesDemo_SuggestionSelected(object sender, SuggestionSelectedEventArgs e)
        {
            _choixLangage = e.Suggestion as string;
            ActualiserAutoChoix();
        }

        private void BtnOuvrirToast_Click(object sender, RoutedEventArgs e)
        {
            toastIsOpen.IsOpen = true;
        }

        private void BtnRouvrirToastClic_Click(object sender, RoutedEventArgs e)
        {
            toastClic.IsOpen = true;
        }

        private void ToastClicDemo_Click(object sender, RoutedEventArgs e)
        {
            if (txtToastClic != null)
            {
                txtToastClic.Text = "Click : tu as cliqué sur le toast (il s'est fermé).";
            }
        }

        private void ToastClicDemo_Closed(object sender, RoutedEventArgs e)
        {
            if (txtToastClic != null)
            {
                txtToastClic.Text += " Fermé : le toast a disparu.";
            }
        }

        private void BtnEnregistrerToast_Click(object sender, RoutedEventArgs e)
        {
            toastConfirmation.IsOpen = true;
        }

        // Un bouton par démo (ou par groupe de démos) : son Tag donne le ou
        // les toasts à ouvrir, séparés par des virgules. Un nom introuvable
        // est ignoré silencieusement (null-guard).
        private void BtnToastSpawn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button bouton || bouton.Tag is not string noms) return;
            foreach (string nom in noms.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (FindName(nom) is ToastCustom toast) toast.IsOpen = true;
            }
        }
        // TagBoxCustom : les événements TagAdded /
        // TagRemoved (e.Tag = le tag) et la lecture de Tags en code.
        private void TagDemo_TagAdded(object sender, TagEventArgs e)
        {
            if (txtTagsDemo != null)
                txtTagsDemo.Text = "Dernier événement : TagAdded « " + e.Tag + "”";
        }

        private void TagDemo_TagRemoved(object sender, TagEventArgs e)
        {
            if (txtTagsDemo != null)
                txtTagsDemo.Text = "Dernier événement : TagRemoved « " + e.Tag + "”";
        }

        private void BtnAjouterTagDemo_Click(object sender, RoutedEventArgs e)
        {
            if (tagEvenementsDemo == null || txtTagsDemo == null) return;
            bool ajoute = tagEvenementsDemo.TryAddTag("urgent");
            txtTagsDemo.Text = ajoute
                ? "Dernier événement : TryAddTag(\"urgent\") = ajouté"
                : "Dernier événement : TryAddTag(\"urgent\") = refusé (déjà là)";
        }

        private void BtnVoirCategories_Click(object sender, RoutedEventArgs e)
        {
            if (tagCategoriesDemo == null || txtCategoriesDemo == null) return;
            txtCategoriesDemo.Text = tagCategoriesDemo.Tags == null || tagCategoriesDemo.Tags.Count == 0
                ? "Catégories : (aucune)"
                : "Catégories : " + string.Join(", ", tagCategoriesDemo.Tags);
        }

        private void TagTicket_TagAdded(object sender, TagEventArgs e)
        {
            RafraichirTicketDemo();
        }

        private void TagTicket_TagRemoved(object sender, TagEventArgs e)
        {
            RafraichirTicketDemo();
        }

        private void RafraichirTicketDemo()
        {
            if (tagTicketDemo == null || txtTicketDemo == null) return;
            txtTicketDemo.Text = tagTicketDemo.Tags == null || tagTicketDemo.Tags.Count == 0
                ? "Étiquettes : (aucune)"
                : "Étiquettes : " + string.Join(", ", tagTicketDemo.Tags);
        }

        private void BtnVoirRecette_Click(object sender, RoutedEventArgs e)
        {
            if (tagRecetteDemo == null || txtRecetteDemo == null) return;
            txtRecetteDemo.Text = tagRecetteDemo.Tags == null || tagRecetteDemo.Tags.Count == 0
                ? "Ingrédients : (aucun)"
                : "Ingrédients : " + string.Join(", ", tagRecetteDemo.Tags);
        }
        private void TimeDemo_TimeChanged(object sender, RoutedPropertyChangedEventArgs<TimeSpan?> e)
        {
            if (txtHeureTime != null)
            {
                ActualiserHeure();
            }
        }
        private void BtnMettre1030Time_Click(object sender, RoutedEventArgs e)
        {
            timeDemo.SelectedTime = new TimeSpan(10, 30, 0);
        }

        private void SliderCirculaireDemo_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (anneauCirculaireDemo != null && sender is SliderCustom slider)
            {
                anneauCirculaireDemo.Value = slider.Value;
            }
        }

        // IMPL-SMALL début : handlers des cartes v61
        // (FilePicker glisser-déposer, SearchDelay, ListBox
        // EmptyContent). La validation des dépôts vit ici, côté
        // app : la librairie ne filtre rien, le veto
        // (e.Handled = true) est le point de validation.

        // Compteur de refiltrages des cartes SearchDelay : un
        // Reset de la collection de suggestions = un
        // refiltrage qui a changé la séquence affichée.
        private static void BrancherCompteurRefiltrages(Control champ, TextBlock affichage)
        {
            champ.ApplyTemplate();
            if (champ.Template?.FindName("PART_SuggestionListBox", champ) is System.Windows.Controls.ListBox liste
                && liste.ItemsSource is System.Collections.Specialized.INotifyCollectionChanged observable)
            {
                int n = 0;
                observable.CollectionChanged += (_, e) =>
                {
                    if (e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Reset)
                        affichage.Text = "Refiltrages : " + (++n);
                };
            }
        }

        private void PickerDropDemo_FilesDropped(object sender, FilesDroppedEventArgs e)
        {
            if (txtDropChemin == null) return;
            txtDropChemin.Text = e.FilePaths.Count == 1
                ? "Fichier déposé : " + e.FilePaths[0]
                : e.TotalCount + " fichiers déposés, le premier est posé : " + e.FilePaths[0]
                    + (e.WasTruncated ? " (liste tronquée à 1024)" : "");
        }

        private void PickerVetoDemo_FilesDropped(object sender, FilesDroppedEventArgs e)
        {
            if (txtVetoResultat == null) return;
            bool contientExe = false;
            foreach (string chemin in e.FilePaths)
            {
                if (chemin.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    contientExe = true;
            }
            if (contientExe && chkVetoExe?.IsChecked == true)
            {
                // Veto : aucun chemin n'est posé.
                e.Handled = true;
                txtVetoResultat.Text = "Refusé : un .exe dans le dépôt (veto de l'app). Le champ n'a pas changé.";
                return;
            }
            txtVetoResultat.Text = e.TotalCount + " fichier(s) déposé(s), premier posé : " + e.FilePaths[0];
        }

        private void PickerPdfDemo_FilesDropped(object sender, FilesDroppedEventArgs e)
        {
            if (txtPdfResultat == null) return;
            if (!e.FilePaths[0].EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            {
                e.Handled = true;
                txtPdfResultat.Text = "Refusé : seuls les PDF sont acceptés ici (validation de l'app, pas de la librairie).";
                return;
            }
            txtPdfResultat.Text = "Pièce jointe : " + e.FilePaths[0];
        }

        private void SearchDelayService_Search(object sender, RoutedEventArgs e)
        {
            if (txtSearchDelayService == null || searchDelayServiceDemo == null) return;
            txtSearchDelayService.Text = "Recherche lancée pour « " + searchDelayServiceDemo.Text
                + " » (Entrée force tout de suite, sans attendre les 600 ms).";
        }

        private void BtnAjouterExemple_Click(object sender, RoutedEventArgs e)
        {
            lstVideDemo?.Items.Add("Exemple ajouté depuis l'état vide");
        }

        private void BtnEffacerFiltres_Click(object sender, RoutedEventArgs e)
        {
            if (lstFiltresDemo == null) return;
            lstFiltresDemo.Items.Clear();
            foreach (string ville in _villes)
                lstFiltresDemo.Items.Add(ville);
        }

        private void BtnViderFiltres_Click(object sender, RoutedEventArgs e)
        {
            lstFiltresDemo?.Items.Clear();
        }
        // IMPL-SMALL fin

        private void PickerImageDemo_FilePicked(object sender, FilePickedEventArgs e)
        {
            if (pickerImageDemo == null || imgApercu == null || txtImageChemin == null) return;
            // v56 : le chemin arrive dans e.FilePath (avant, il
            // fallait relire SelectedFilePath).
            string chemin = e.FilePath ?? string.Empty;
            if (string.IsNullOrEmpty(chemin))
            {
                txtImageChemin.Text = "Aucune image choisie.";
                return;
            }
            txtImageChemin.Text = "Image choisie : " + chemin;
            try
            {
                imgApercu.Source = new BitmapImage(new Uri(chemin));
            }
            catch (Exception)
            {
                imgApercu.Source = null;
                txtImageChemin.Text = "Impossible d'afficher cette image : " + chemin;
            }
        }
        private void BtnLireChemin_Click(object sender, RoutedEventArgs e)
        {
            if (pickerValeurDemo == null || txtCheminLu == null) return;
            txtCheminLu.Text = string.IsNullOrEmpty(pickerValeurDemo.SelectedFilePath)
                ? "Aucun fichier choisi pour l'instant."
                : "Chemin choisi : " + pickerValeurDemo.SelectedFilePath;
        }

        private void ColorDemoCouleur_ColorChanged(object sender, ColorChangedEventArgs e)
        {
            if (txtColorDemoCouleur != null)
                txtColorDemoCouleur.Text = "Hex : " + ColorPickerCustom.ToHex(e.NewColor);
        }
        private void BtnAppliquerCouleur_Click(object sender, RoutedEventArgs e)
        {
            if (apercuColorCode != null && colorDemoCouleur != null)
                apercuColorCode.Background = new SolidColorBrush(colorDemoCouleur.SelectedColor);
        }

        // Boutons « Ouvrir la liste / la palette / le sélecteur »
        // Les listes ne sont plus ouvertes par défaut
        // dans la vitrine (c'était chiant), on les ouvre à la demande.
        // Le Tag du bouton = le nom du contrôle à ouvrir (ComboBox,
        // AutoCompleteBox, SearchBox, TimePicker ou ColorPicker :
        // tous ont IsDropDownOpen).
        private void OuvrirListe_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button bouton || bouton.Tag is not string nom) return;
            switch (FindName(nom))
            {
                case ComboBoxCustom combo: combo.IsDropDownOpen = true; break;
                case AutoCompleteBoxCustom auto: auto.IsDropDownOpen = true; break;
                case SearchBoxCustom recherche: recherche.IsDropDownOpen = true; break;
                case TimePickerCustom heure: heure.IsDropDownOpen = true; break;
                case ColorPickerCustom couleurs: couleurs.IsDropDownOpen = true; break;
            }
        }

        // Valider la force : la force est lisible en
        // code à tout moment, même si la barre est cachée
        // (ShowPasswordStrength = faux sur passeValider). Norme
        // exigée ici : Fort (12 caractères ou plus, minuscule +
        // majuscule + chiffre + spécial) — change le niveau dans le
        // test ci-dessous pour exiger Bon ou Moyen à la place.
        private void ValiderForce_Click(object sender, RoutedEventArgs e)
        {
            if (passeValider == null || txtForceValider == null) return;
            PasswordStrength force = passeValider.Strength;
            txtForceValider.Text = force >= PasswordStrength.Strong
                ? "Fort : mot de passe accepté."
                : "Trop faible (" + force + ") : il faut Fort — 12 caractères ou plus, minuscule + majuscule + chiffre + spécial.";
        }

        // Valider mon regex : le regex est tapé dans
        // txtRegexSaisi, on le pose dans passeRegexTest.CustomRegex —
        // le contrôle dit tout de suite s'il est légit (IsRegexValid)
        // et si le mot de passe le respecte (IsValid). Un regex mal
        // formé n'est jamais exécuté : RegexError dit pourquoi.
        private void TesterRegex_Click(object sender, RoutedEventArgs e)
        {
            if (passeRegexTest == null || txtRegexSaisi == null || txtRegexResultat == null) return;
            passeRegexTest.CustomRegex = txtRegexSaisi.Text;
            if (!passeRegexTest.IsRegexValid)
            {
                txtRegexResultat.Text = "Regex invalide : " + (passeRegexTest.RegexError ?? "?")
                    + " — corrige ton regex, il n'a pas été exécuté.";
                return;
            }
            txtRegexResultat.Text = passeRegexTest.IsValid
                ? "Regex valide, et le mot de passe le respecte (IsValid = vrai)."
                : "Regex valide, mais le mot de passe ne le respecte pas (IsValid = faux).";
        }

        // Thèmes : le bouton porte le nom du thème
        // dans son Tag. On l'applique, et la zone de démo (qui utilise
        // les pinceaux Theme* en DynamicResource) suit toute seule.
        // IMPL-MSGTHEME début
        // MessageBoxCustom + ThemeChanging (nouveau v61) : handlers des
        // cartes des pages MessageBoxCustom et Thèmes.
        private readonly List<string> _journalThemeChanging = new();

        private void InitialiserMsgTheme()
        {
            ThemeManager.ThemeChanging += (_, e) =>
            {
                JournalThemeChanging($"avant : {e.OldTheme?.Name ?? "(aucun)"} → {e.Name} (Current = {ThemeManager.Current?.Name ?? "(aucun)"})");
                if (chkVerrouillerTheme != null && chkVerrouillerTheme.IsChecked == true)
                {
                    e.Cancel = true;
                    JournalThemeChanging($"veto : bascule vers {e.Name} annulée");
                }
            };
            ThemeManager.ThemeChanged += (_, e) =>
                JournalThemeChanging($"après : {e.Name} actif");
        }

        private void JournalThemeChanging(string ligne)
        {
            if (txtThemeChangingJournal == null) return;
            _journalThemeChanging.Add(ligne);
            while (_journalThemeChanging.Count > 8) _journalThemeChanging.RemoveAt(0);
            txtThemeChangingJournal.Text = string.Join("\n", _journalThemeChanging);
        }

        private static string NomResultatMsg(MessageBoxResult resultat) => (int)resultat switch
        {
            0 => "None", 1 => "OK", 2 => "Cancel", 3 => "Abort", 4 => "Retry", 5 => "Ignore",
            6 => "Yes", 7 => "No", 10 => "TryAgain", 11 => "Continue",
            _ => resultat.ToString(),
        };

        private void AfficherResultatMsg(MessageBoxResult resultat)
        {
            if (txtMsgResultat != null)
                txtMsgResultat.Text = $"Résultat : {NomResultatMsg(resultat)}";
        }

        private void MsgBoutons_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button bouton || bouton.Tag is not string nom) return;
            MessageBoxButton boutons = nom switch
            {
                "OKCancel" => MessageBoxButton.OKCancel,
                "YesNo" => MessageBoxButton.YesNo,
                "YesNoCancel" => MessageBoxButton.YesNoCancel,
                "RetryCancel" => MessageBoxCustom.RetryCancel,
                "AbortRetryIgnore" => MessageBoxCustom.AbortRetryIgnore,
                "CancelTryContinue" => MessageBoxCustom.CancelTryContinue,
                _ => MessageBoxButton.OK,
            };
            MessageBoxResult r = MessageBoxCustom.Show(
                $"Combinaison {nom} : clique un bouton, Entrée (défaut) ou Échap.",
                "MessageBoxCustom — boutons", boutons, MessageBoxImage.Information);
            AfficherResultatMsg(r);
        }

        private void MsgIcone_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button bouton || bouton.Tag is not string nom) return;
            MessageBoxImage icone = nom switch
            {
                "Information" => MessageBoxImage.Information,
                "Question" => MessageBoxImage.Question,
                "Warning" => MessageBoxImage.Warning,
                "Error" => MessageBoxImage.Error,
                _ => MessageBoxImage.None,
            };
            MessageBoxResult r = MessageBoxCustom.Show(
                $"Icône {nom} : l'icône est teintée par le thème actif et le son système suit.",
                "MessageBoxCustom — icônes", MessageBoxButton.OK, icone);
            AfficherResultatMsg(r);
        }

        private void MsgThemeDirect_Click(object sender, RoutedEventArgs e)
        {
            var minuteur = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            minuteur.Tick += (_, _) =>
            {
                minuteur.Stop();
                ThemeManager.ApplyTheme(ThemeManager.CurrentName == "Dark" ? "Light" : "Dark");
            };
            minuteur.Start();
            MessageBoxResult r = MessageBoxCustom.Show(
                "Regarde le fond : le thème bascule dans 2 secondes, boîte ouverte. La boîte suit en direct, sans rouvrir.",
                "Thème en direct", MessageBoxButton.OKCancel, MessageBoxImage.Information);
            minuteur.Stop();
            AfficherResultatMsg(r);
        }

        private void MsgDefaut_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxResult r = MessageBoxCustom.Show(
                "Entrée choisit No (le bouton par défaut, focalisé). Échap choisit Cancel. Ctrl+C copie ce texte. Essaie les trois, puis reviens cliquer un bouton.",
                "Bouton par défaut", MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.No);
            AfficherResultatMsg(r);
        }

        private void MsgLong_Click(object sender, RoutedEventArgs e)
        {
            string paragraphe = "Un texte très long fait grandir la boîte jusqu'à une borne liée à la zone de travail, puis le texte défile au lieu de déborder l'écran. ";
            string texte = string.Concat(Enumerable.Repeat(paragraphe, 60));
            MessageBoxResult r = MessageBoxCustom.Show(texte, "Texte long", MessageBoxButton.OKCancel, MessageBoxImage.Information);
            AfficherResultatMsg(r);
        }

        private void MsgPinceaux_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxResult r = MessageBoxCustom.Show(null,
                "Fond rouge sombre et boutons bleus : les pinceaux posés par configure gagnent sur le thème, sans rien imposer aux autres boîtes.",
                "Pinceaux surchargés", MessageBoxButton.OK, MessageBoxImage.Warning,
                MessageBoxResult.None, MessageBoxOptions.None,
                b =>
                {
                    b.MessageBackground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF7F1D1D"));
                    b.MessageForeground = Brushes.White;
                    b.ButtonBackground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF1565C0"));
                    b.ButtonForeground = Brushes.White;
                });
            AfficherResultatMsg(r);
        }

        private void ThemeChangingEssai_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button bouton || bouton.Tag is not string nom) return;
            bool ok = ThemeManager.ApplyTheme(nom);
            if (txtThemeChangingVeto != null)
                txtThemeChangingVeto.Text = ok
                    ? $"Thème actif : {ThemeManager.CurrentName}"
                    : $"Bascule vetoée — thème actif : {ThemeManager.CurrentName}";
            if (ok) ApresChangementTheme();
        }
        // IMPL-MSGTHEME fin

        // ===== Transitions de thème (v0.2.0, vague 3) =====
        // Démos pages Thèmes et Animations : chaque bouton pose le
        // réglage nommé par sa carte puis bascule Dark <-> Light
        // (ou le thème choisi) pour jouer l'effet sur la fenêtre.
        private string ThemeOpposeDemo()
            => ThemeManager.CurrentName == "Dark" ? "Light" : "Dark";

        private void ApresTransitionDemo(string message)
        {
            if (txtTransitionMode != null)
                txtTransitionMode.Text = message
                    + $" Thème actif : {ThemeManager.CurrentName}.";
            string etatTransition = ThemeManager.IsThemeWaveInProgress
                ? "Vague en cours (clics traversent, redimensionner annule)."
                : ThemeManager.IsThemeTransitionInProgress
                    ? "Interpolation en cours."
                    : "Aucune transition en cours.";
            if (txtStopTransition != null)
                txtStopTransition.Text = etatTransition;
            if (animThemeEtat != null)
                animThemeEtat.Text = etatTransition
                    + $" IsThemeTransitionInProgress = {ThemeManager.IsThemeTransitionInProgress},"
                    + $" IsThemeWaveInProgress = {ThemeManager.IsThemeWaveInProgress}.";
            if (animThemeModeEtat != null)
                animThemeModeEtat.Text =
                    $"Mode actuel : {ThemeManager.TransitionMode}. Thème actif : {ThemeManager.CurrentName}.";
            ApresChangementTheme();
        }

        private void TransitionModeDemo_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button bouton || bouton.Tag is not string mode) return;
            ThemeManager.TransitionMode = mode switch
            {
                "Interpolation" => ThemeTransitionMode.Interpolation,
                "Wave" => ThemeTransitionMode.Wave,
                _ => ThemeTransitionMode.None,
            };
            if (ThemeManager.TransitionMode == ThemeTransitionMode.Interpolation
                && ThemeManager.ThemeTransitionDuration == 0)
                ThemeManager.ThemeTransitionDuration = 250;
            ApresTransitionDemo(
                $"Mode actuel : {ThemeManager.TransitionMode}. Clique un des 9 thèmes.");
        }

        private void VagueThemeDemo_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button bouton || bouton.Tag is not string nom) return;
            ThemeManager.ApplyTheme(nom);
            ApresTransitionDemo($"Mode {ThemeManager.TransitionMode} appliqué.");
        }

        private void TransitionDureeDemo_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button bouton || bouton.Tag is not string texte
                || !double.TryParse(texte, out double duree)) return;
            // 0 ms = changement de thème classique, aucune
            // animation (Samuel, rapport v0.2.0) : mode None.
            ThemeManager.TransitionMode = duree == 0
                ? ThemeTransitionMode.None
                : ThemeTransitionMode.Interpolation;
            ThemeManager.ThemeTransitionDuration = duree;
            ThemeManager.ApplyTheme(ThemeOpposeDemo());
            ApresTransitionDemo(duree == 0
                ? "0 ms : changement de thème classique, sec."
                : $"Interpolation {duree:F0} ms.");
        }

        private void VagueDureeDemo_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button bouton || bouton.Tag is not string texte
                || !double.TryParse(texte, out double duree)) return;
            ThemeManager.TransitionMode = ThemeTransitionMode.Wave;
            ThemeManager.ThemeWaveOrigin = ThemeWaveOrigin.Center;
            ThemeManager.ThemeWaveDuration = duree;
            ThemeManager.ApplyTheme(ThemeOpposeDemo());
            ApresTransitionDemo($"Vague centre {duree:F0} ms.");
        }

        private void VagueOrigineCentre_Click(object sender, RoutedEventArgs e)
        {
            ThemeManager.TransitionMode = ThemeTransitionMode.Wave;
            ThemeManager.ThemeWaveOrigin = ThemeWaveOrigin.Center;
            if (ThemeManager.ThemeWaveDuration == 0)
                ThemeManager.ThemeWaveDuration = 500;
            ThemeManager.ApplyTheme(ThemeOpposeDemo());
            ApresTransitionDemo("Vague depuis le centre.");
        }

        private void VagueOrigineClic_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button bouton) return;
            ThemeManager.TransitionMode = ThemeTransitionMode.Wave;
            ThemeManager.ThemeWaveOrigin = ThemeWaveOrigin.ClickPoint;
            if (ThemeManager.ThemeWaveDuration == 0)
                ThemeManager.ThemeWaveDuration = 500;
            // Point de clic = centre du bouton, en coordonnées du
            // contenu de la fenêtre (le contrat d'ApplyTheme).
            Point point = Content is FrameworkElement racine
                ? bouton.TranslatePoint(
                    new Point(bouton.ActualWidth / 2, bouton.ActualHeight / 2),
                    racine)
                : new Point(ActualWidth / 2, ActualHeight / 2);
            ThemeManager.ApplyTheme(ThemeOpposeDemo(), point);
            ApresTransitionDemo("Vague depuis le point de clic (ce bouton).");
        }

        private void VaguePointFixe_Click(object sender, RoutedEventArgs e)
        {
            // Point concret fixe : 120,80 en coordonnees du contenu
            // de la fenetre, peu importe le bouton clique.
            ThemeManager.TransitionMode = ThemeTransitionMode.Wave;
            ThemeManager.ThemeWaveOrigin = ThemeWaveOrigin.ClickPoint;
            if (ThemeManager.ThemeWaveDuration == 0)
                ThemeManager.ThemeWaveDuration = 500;
            ThemeManager.ApplyTheme(ThemeOpposeDemo(), new Point(120, 80));
            ApresTransitionDemo("Vague depuis le point fixe (120, 80).");
        }

        private void VagueDistorsionDemo_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button bouton || bouton.Tag is not string force) return;
            ThemeManager.TransitionMode = ThemeTransitionMode.Wave;
            ThemeManager.ThemeWaveOrigin = ThemeWaveOrigin.Center;
            ThemeManager.ThemeWaveDistortion = force == "Strong"
                ? ThemeWaveDistortion.Strong : ThemeWaveDistortion.Subtle;
            if (ThemeManager.ThemeWaveDuration == 0)
                ThemeManager.ThemeWaveDuration = 500;
            ThemeManager.ApplyTheme(ThemeOpposeDemo());
            ApresTransitionDemo(
                $"Distorsion {ThemeManager.ThemeWaveDistortion} : compare à l'œil.");
        }

        private void VagueLente_Click(object sender, RoutedEventArgs e)
        {
            ThemeManager.TransitionMode = ThemeTransitionMode.Wave;
            ThemeManager.ThemeWaveOrigin = ThemeWaveOrigin.Center;
            ThemeManager.ThemeWaveDuration = 2000;
            ThemeManager.ApplyTheme(ThemeOpposeDemo());
            ApresTransitionDemo("Vague lente 2000 ms.");
        }

        private void StopTransitionDemo_Click(object sender, RoutedEventArgs e)
        {
            ThemeManager.StopThemeTransition();
            ApresTransitionDemo("Transition terminée, état final exact installé.");
        }

        private void AppliquerTheme_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button bouton || bouton.Tag is not string nom) return;
            if (!ThemeManager.ApplyTheme(nom)) return;
            ApresChangementTheme();
        }

        // E1 (v53) : le playground « Créer ton thème » — l'aperçu suit
        // les 4 couleurs choisies, en direct.
        private void ThemePerso_Changed(object sender, RoutedEventArgs e)
        {
            if (themePersoApercu == null || themePersoFond == null || themePersoSurface == null
                || themePersoTexte == null || themePersoAccent == null
                || themePersoApercuTitre == null || themePersoApercuSecondaire == null
                || themePersoApercuBouton == null || themePersoApercuSurface == null) return;
            Color fond = themePersoFond.SelectedColor;
            Color texte = themePersoTexte.SelectedColor;
            Color accent = themePersoAccent.SelectedColor;
            themePersoApercu.Background = new SolidColorBrush(fond);
            // v58 : la surface choisie est enfin appliquée à un
            // élément de l'aperçu (la carte intérieure) — avant,
            // on choisissait une surface sans jamais la voir. Le
            // secondaire est mélangé, la bordure suit l'accent, le
            // texte du bouton suit la luminance de l'accent.
            themePersoApercuSurface.Background = new SolidColorBrush(themePersoSurface.SelectedColor);
            themePersoApercuSurface.BorderBrush = new SolidColorBrush(MelangerCouleurs(accent, fond, 0.5));
            themePersoApercu.BorderBrush = new SolidColorBrush(MelangerCouleurs(accent, fond, 0.5));
            themePersoApercuTitre.Foreground = new SolidColorBrush(texte);
            themePersoApercuSecondaire.Foreground = new SolidColorBrush(MelangerCouleurs(texte, fond, 0.4));
            themePersoApercuBouton.Background = new SolidColorBrush(accent);
            themePersoApercuBouton.Foreground = TexteLisibleSur(accent);
        }

        // Noir ou blanc selon la luminance du fond (v58).
        private static Brush TexteLisibleSur(Color fond)
        {
            double luminance = (0.299 * fond.R + 0.587 * fond.G + 0.114 * fond.B) / 255.0;
            return luminance > 0.6 ? Brushes.Black : Brushes.White;
        }

        // Aperçu CloneTheme (v58) : le texte du bouton accent suit
        // la luminance de l'accent cloné.
        private void CloneAccent_Changed(object sender, RoutedEventArgs e)
        {
            if (cloneAccent == null || cloneApercuBouton == null) return;
            cloneApercuBouton.Foreground = TexteLisibleSur(cloneAccent.SelectedColor);
        }

        // E1 (v53) : « Appliquer mon thème » — enregistre le thème sous
        // le nom « Custom » et l'applique à toute l'appli.
        private void AppliquerThemePerso_Click(object sender, RoutedEventArgs e)
        {
            if (themePersoFond == null || themePersoSurface == null
                || themePersoTexte == null || themePersoAccent == null) return;
            var fond = themePersoFond.SelectedColor;
            var surface = themePersoSurface.SelectedColor;
            var texte = themePersoTexte.SelectedColor;
            var accent = themePersoAccent.SelectedColor;
            // v56 : base + accent — on part d'une copie de Dark
            // (CloneTheme) au lieu de recopier les 10 pinceaux à
            // la main ; seuls les choix du playground écrasent.
            // Toutes les propriétés du Theme viennent des
            // sélecteurs de la carte (aucune déduite en cachette).
            var perso = new Theme
            {
                Name = "Custom",
                Background = new SolidColorBrush(fond),
                Surface = new SolidColorBrush(surface),
                Foreground = new SolidColorBrush(texte),
                ForegroundSecondary = new SolidColorBrush(themePersoSecondaire?.SelectedColor ?? MelangerCouleurs(texte, fond, 0.4)),
                Accent = new SolidColorBrush(accent),
                AccentForeground = new SolidColorBrush(themePersoAccentTexte?.SelectedColor ?? Colors.White),
                Border = new SolidColorBrush(themePersoBordure?.SelectedColor ?? MelangerCouleurs(accent, fond, 0.5)),
                Error = new SolidColorBrush(themePersoErreur?.SelectedColor ?? Colors.Red),
                Success = new SolidColorBrush(themePersoSucces?.SelectedColor ?? Colors.Green),
                Warning = new SolidColorBrush(themePersoAvertissement?.SelectedColor ?? Colors.Orange),
            };
            ThemeManager.RegisterTheme("Custom", perso);
            if (!ThemeManager.ApplyTheme("Custom")) return;
            ReconstruireThemesCombo();
            ApresChangementTheme();
        }

        // Mélange deux couleurs (0 = que a, 1 = que b).
        private static Color MelangerCouleurs(Color a, Color b, double partB)
        {
            byte Melanger(byte x, byte y) => (byte)Math.Round(x + (y - x) * partB);
            return Color.FromRgb(Melanger(a.R, b.R), Melanger(a.G, b.G), Melanger(a.B, b.B));
        }

        // G6 (v53) : les boutons « Copier » sous les blocs de code —
        // le Tag porte le x:Name du TextBox à copier.
        // ===== Page Animations (v0.2.0) =====
        // Rapport v0.2.0 (Samuel) : 1 animation par exemple.
        // Chaque contrôle de démo porte un moment explicite, les
        // autres à None dans le XAML ; les cibles jouées par
        // AnimationManager.Play n'ont aucun moment actif.
        private static readonly string[] _signaturesAnim =
        {
            "CheckDraw", "Droplet", "ElasticExpand", "TiltShine",
            "RadioRing", "StarCascade", "ToastBounce", "TabSlide",
            "PopupUnfold", "LiquidWave", "CometTrail", "PillSlide",
            "PagePop", "TagPop", "SearchFocus", "ThumbGrow",
            "FieldFocus", "SlideIn"
        };

        private void InitialiserPageAnimations()
        {
            // Démos v0.2.0 : items des contrôles à liste de la page.
            if (animComboDemo != null && animComboDemo.ItemsSource == null)
                animComboDemo.ItemsSource = new System.Collections.Generic.List<string> { "Alpha", "Beta", "Gamma" };
            if (animSegmenteDemo != null && animSegmenteDemo.ItemsSource == null)
                animSegmenteDemo.ItemsSource = new System.Collections.Generic.List<string> { "Alpha", "Beta", "Gamma" };
            if (animCompletionDemo != null && animCompletionDemo.ItemsSource == null)
                animCompletionDemo.ItemsSource = new System.Collections.Generic.List<string> { "Alpha", "Beta", "Gamma" };
            // Générateur AnimationRegistry : moments et effets.
            if (animGenMoment != null && animGenMoment.ItemsSource == null)
            {
                animGenMoment.ItemsSource = new System.Collections.Generic.List<string>
                {
                    "EntranceAnimation", "HoverAnimation", "PressAnimation",
                    "FocusAnimation", "StateChangedAnimation"
                };
                animGenMoment.SelectedItem = "HoverAnimation";
            }
            if (animGenEffet != null && animGenEffet.ItemsSource == null)
            {
                animGenEffet.ItemsSource = new System.Collections.Generic.List<string>
                {
                    "Échelle (ScaleTransform)", "Fondu (Opacity)",
                    "Glissement vertical (TranslateTransform)",
                    "Rotation (RotateTransform)"
                };
                animGenEffet.SelectedIndex = 0;
            }
            if (animGenEasing != null && animGenEasing.ItemsSource == null)
            {
                animGenEasing.ItemsSource = new System.Collections.Generic.List<string>
                    { "(aucune = EaseOut)", "EaseOut", "EaseIn", "EaseInOut", "Linear", "Bounce", "Elastic" };
                animGenEasing.SelectedIndex = 0;
            }
            if (animGenEnabled != null && animGenEnabled.ItemsSource == null)
            {
                animGenEnabled.ItemsSource = new System.Collections.Generic.List<string>
                    { "(non posé)", "True", "False" };
                animGenEnabled.SelectedIndex = 0;
            }
            RafraichirGenAnimation();
            // Catalogue : génériques jouées sur la cible, signatures
            // renvoyées à leur carte sur leur contrôle (sur un
            // bouton, elles n'ont aucun sens — rapport v0.2.0).
            if (animCatalogueBoutons == null || animCatalogueBoutons.Children.Count > 0) return;
            foreach (string nom in AnimationManager.Catalogue)
            {
                var bouton = new Button { Content = nom, Width = 118, Height = 34, Margin = new Thickness(0, 0, 8, 8), Tag = nom };
                if (_signaturesAnim.Contains(nom))
                {
                    bouton.Click += AnimCatalogueSignature_Click;
                    animCatalogueSignatures?.Children.Add(bouton);
                }
                else
                {
                    bouton.Click += AnimCatalogue_Click;
                    animCatalogueBoutons.Children.Add(bouton);
                }
            }
        }

        private void AnimCatalogue_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button bouton && bouton.Tag is string nom && animCatalogueCible != null)
                AnimationManager.Play(animCatalogueCible, nom);
        }

        private void AnimCatalogueSignature_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button bouton || bouton.Tag is not string nom) return;
            // Les 5 pilotes partagent une carte, les autres ont la
            // leur : on amène la carte à l'écran.
            string cible = nom is "CheckDraw" or "Droplet" or "ElasticExpand" or "TiltShine"
                ? "carteAnim_Pilotes" : "carteAnim_" + nom;
            if (FindName(cible) is FrameworkElement carte)
                carte.BringIntoView();
        }

        private void AnimDefaults_Changed(object sender, RoutedEventArgs e)
        {
            bool actif = animDefaultsDemo?.IsChecked == true;
            AnimationManager.EnableDefaults = actif;
            if (animDefaultsEtat != null)
                animDefaultsEtat.Text = actif
                    ? "EnableDefaults = True (B est complété : clique-le ; A sans propriété ne bouge toujours pas ; les exemples isolés de la page ne changent pas)"
                    : "EnableDefaults = False (défaut : rien ne bouge sans propriété explicite)";
        }

        private void AnimReduit_Changed(object sender, RoutedEventArgs e)
        {
            bool actif = animReduitDemo?.IsChecked == true;
            // Éteint = retour au réglage Windows (null), pas un
            // forçage inverse.
            AnimationManager.ForceReducedMotion = actif ? true : null;
            if (animReduitEtat != null)
                animReduitEtat.Text = actif
                    ? "ForceReducedMotion = true : IsReducedMotion = True, aucune animation ne joue"
                    : $"ForceReducedMotion = null (Windows) : IsReducedMotion = {AnimationManager.IsReducedMotion}";
        }

        private void AnimNiveau_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button bouton || bouton.Tag is not string niveau) return;
            AnimationManager.IntensityLevel = niveau switch
            {
                "Subtil" => AnimationIntensityLevel.Subtil,
                "Marquant" => AnimationIntensityLevel.Marquant,
                _ => AnimationIntensityLevel.Normal
            };
            if (animNiveauCible != null) AnimationManager.Play(animNiveauCible, "Pop");
        }

        // Rejouer tout de suite (v0.2.2, rapport Samuel :
        // « après le clic, pas en même temps » — le délai de
        // 400 ms se vivait comme un retard).
        private static void RejouerAvecDelai(FrameworkElement? cible, string nom)
        {
            if (cible == null) return;
            AnimationManager.Play(cible, nom);
        }

        private void AnimRejouer_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button bouton && bouton.Tag is string nom)
                RejouerAvecDelai(animEntreeDemo, nom);
        }

        // Entrance cliquable (v0.2.6) : le clic repond, sans
        // animation de clic (PressAnimation=None).
        private int _animEntreeClics;
        private void AnimEntreeDemo_Click(object sender, RoutedEventArgs e)
        {
            _animEntreeClics++;
            if (animEntreeEtat != null)
                animEntreeEtat.Text =
                    $"Clics reçus : {_animEntreeClics} (aucune animation de clic)";
        }

        // AnimatedText sur bouton / champ / carte (v0.2.6).
        private bool _animTexteControles256;
        private void AnimTexteControles_Click(object sender, RoutedEventArgs e)
        {
            _animTexteControles256 = !_animTexteControles256;
            string nombre = _animTexteControles256 ? "256" : "128";
            if (animTexteBouton != null)
                Animations.SetAnimatedText(animTexteBouton, $"Bouton : {nombre} films");
            if (animTexteChamp != null)
                Animations.SetAnimatedText(animTexteChamp, $"Champ : {nombre} films");
            if (animTexteCarte != null)
                Animations.SetAnimatedText(animTexteCarte, $"Carte : {nombre} films");
        }

        // AnimationBrush de la cible catalogue (v0.2.6, Majeur).
        private void AnimCatalogueBrush_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button bouton || bouton.Tag is not string tag
                || animCatalogueCible == null) return;
            if (tag == "__defaut__")
            {
                Animations.SetAnimationBrush(animCatalogueCible, null);
                if (animCatalogueBrushEtat != null)
                    animCatalogueBrushEtat.Text =
                        "AnimationBrush de la cible : non posé (accent du thème, contrasté au fond)";
                return;
            }
            var pinceau = new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString(tag));
            Animations.SetAnimationBrush(animCatalogueCible, pinceau);
            if (animCatalogueBrushEtat != null)
                animCatalogueBrushEtat.Text =
                    $"AnimationBrush de la cible = {tag} — clique Ripple / RippleOut / Glow / Ring / Brighten";
        }

        // Variable point ApplyTheme(nom, point) (v0.2.6).
        private void AnimPoint_ValueChanged(object sender,
            RoutedPropertyChangedEventArgs<double> e)
        {
            if (animPointEtat == null || animPointX == null || animPointY == null)
                return;
            animPointEtat.Text =
                $"Point point = new Point({animPointX.Value:F0}, {animPointY.Value:F0}); "
                + "ThemeManager.ApplyTheme(nom, point);";
        }

        private void AnimPoint_Click(object sender, RoutedEventArgs e)
        {
            Point point = new Point(animPointX?.Value ?? 300,
                animPointY?.Value ?? 200);
            ThemeManager.TransitionMode = ThemeTransitionMode.Wave;
            ThemeManager.ThemeWaveOrigin = ThemeWaveOrigin.ClickPoint;
            if (ThemeManager.ThemeWaveDuration == 0)
                ThemeManager.ThemeWaveDuration = 500;
            ThemeManager.ApplyTheme(ThemeOpposeDemo(), point);
            ApresTransitionDemo(
                $"Vague depuis point = ({point.X:F0}, {point.Y:F0}).");
        }


        private int _animLiftClics;
        private void AnimLift_Click(object sender, RoutedEventArgs e)
        {
            // Lift est un effet de survol seulement : le clic doit
            // répondre normalement, on le prouve en le comptant.
            _animLiftClics++;
            if (animLiftEtat != null)
                animLiftEtat.Text = $"Clics reçus : {_animLiftClics}";
        }

        // ===== v0.2.4 : AnimatedText / AnimatedNumber / Magnetic /
        // CursorSpotlight. Changement seulement : la pose de
        // depart (XAML) s'affiche sec, seul un changement anime.
        private void AnimTexteNombre_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button bouton || bouton.Tag is not string tag
                || animTexteNombre == null) return;
            bool memeValeur = tag == "__meme__";
            string valeur = memeValeur
                ? Animations.GetAnimatedText(animTexteNombre) ?? ""
                : tag;
            Animations.SetAnimatedText(animTexteNombre, valeur);
            // Temoin sans AnimatedText : meme changement, sec.
            if (animTexteTemoin != null) animTexteTemoin.Text = valeur;
            if (animTexteEtat != null)
                animTexteEtat.Text = memeValeur
                    ? $"AnimatedText re-posé à \"{valeur}\" : même valeur, rien ne bouge"
                    : $"AnimatedText = \"{valeur}\" (le témoin a sauté sec)";
        }

        private int _animTexteMotIndex;
        private void AnimTexteMot_Click(object sender, RoutedEventArgs e)
        {
            string[] mots = { "Prêt", "En cours…", "Terminé" };
            _animTexteMotIndex = (_animTexteMotIndex + 1) % mots.Length;
            if (animTexteMot != null)
                Animations.SetAnimatedText(animTexteMot, mots[_animTexteMotIndex]);
        }

        private void AnimNombre_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button bouton || bouton.Tag is not string texte
                || animNombreDemo == null
                || !double.TryParse(texte, CultureInfo.InvariantCulture,
                       out double valeur)) return;
            Animations.SetAnimatedNumber(animNombreDemo, valeur);
            if (animNombreEtat != null)
                animNombreEtat.Text =
                    $"AnimatedNumber = {valeur.ToString(CultureInfo.InvariantCulture)} (compte depuis la valeur affichée)";
        }

        private bool _animTexteDureeBascule;
        private void AnimTexteDuree_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button bouton || bouton.Tag is not string texte
                || animTexteDureeDemo == null
                || !double.TryParse(texte, CultureInfo.InvariantCulture,
                       out double duree)) return;
            Animations.SetAnimatedTextDuration(animTexteDureeDemo, duree);
            _animTexteDureeBascule = !_animTexteDureeBascule;
            Animations.SetAnimatedText(animTexteDureeDemo,
                _animTexteDureeBascule ? "256 films" : "128 films");
            if (animTexteDureeEtat != null)
                animTexteDureeEtat.Text =
                    $"AnimatedTextDuration = {texte} ms";
        }

        private int _animMagnetiqueClics;
        private void AnimMagnetique_Click(object sender, RoutedEventArgs e)
        {
            // Magnetic attire le controle entier : le clic doit
            // repondre normalement, on le prouve en le comptant.
            _animMagnetiqueClics++;
            if (animMagnetiqueEtat != null)
                animMagnetiqueEtat.Text = $"Clics reçus : {_animMagnetiqueClics}";
        }

        private int _animSpotlightZoneClics;
        private void AnimSpotlightZone_Click(object sender, RoutedEventArgs e)
        {
            // Le halo CursorSpotlight ne bloque aucun clic.
            _animSpotlightZoneClics++;
            if (animSpotlightZoneEtat != null)
                animSpotlightZoneEtat.Text =
                    $"Clics dans la zone : {_animSpotlightZoneClics}";
        }

        private void AnimSpotlightFenetre_Changed(object sender, RoutedEventArgs e)
        {
            bool actif = animSpotlightFenetreDemo?.IsChecked == true;
            if (actif)
            {
                Animations.SetSpotlightRadius(this, 180);
                Animations.SetSpotlightOpacity(this, 0.35);
                Animations.SetSpotlightBrush(this,
                    TryFindResource("ThemeAccent") as Brush);
            }
            Animations.SetCursorSpotlight(this, actif);
            if (animSpotlightFenetreEtat != null)
                animSpotlightFenetreEtat.Text = actif
                    ? "Fenêtre : CursorSpotlight=True (SpotlightRadius=180) — promène-toi jusqu'aux bords, le halo se coupe à la fenêtre"
                    : "Fenêtre : CursorSpotlight éteint (défaut, rien ne suit ton curseur)";
        }

        private void AnimEtatShake_Click(object sender, RoutedEventArgs e)
            => AnimationManager.Play(animEtatDemo, "Shake");

        private void AnimListeRejouer_Click(object sender, RoutedEventArgs e)
            => RejouerAvecDelai(animListeDemo, "Pop");

        private void AnimDefilementRejouer_Click(object sender, RoutedEventArgs e)
            => RejouerAvecDelai(animDefilementDemo, "ThumbGrow");

        private void AnimSeparateurRejouer_Click(object sender, RoutedEventArgs e)
            => RejouerAvecDelai(animSeparateurDemo, "SlideIn");

        private void AnimDuree_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button bouton || bouton.Tag is not string texte || animDureeCible == null) return;
            if (double.TryParse(texte, System.Globalization.CultureInfo.InvariantCulture, out double duree))
                Animations.SetAnimationDuration(animDureeCible, duree);
            AnimationManager.Play(animDureeCible, "Shake");
        }

        private void AnimIntensite_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button bouton || bouton.Tag is not string texte || animIntensiteCible == null) return;
            if (double.TryParse(texte, System.Globalization.CultureInfo.InvariantCulture, out double force))
                Animations.SetAnimationIntensity(animIntensiteCible, force);
            AnimationManager.Play(animIntensiteCible, "Pop");
        }

        private void AnimEasing_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button bouton || bouton.Tag is not string courbe || animEasingCible == null) return;
            Animations.SetAnimationEasing(animEasingCible, courbe);
            AnimationManager.Play(animEasingCible, "Pop");
        }

        private void AnimToast_Click(object sender, RoutedEventArgs e)
        {
            if (animToastDemo != null) animToastDemo.IsOpen = true;
        }

        // Valeur jouable (rapport v0.2.0) : curseur + pas, état
        // affiché, curseur et barre toujours synchronisés.
        private bool _animValeurSync;
        private void AnimBarreCurseur_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_animValeurSync || animBarreDemo == null) return;
            animBarreDemo.Value = e.NewValue;
            if (animBarrePale != null) animBarrePale.Value = e.NewValue;
            if (animBarreFoncee != null) animBarreFoncee.Value = e.NewValue;
            if (animBarreEtat != null)
                animBarreEtat.Text = $"Value = {animBarreDemo.Value:F0}";
        }

        private void AnimBarre_Click(object sender, RoutedEventArgs e)
        {
            if (animBarreDemo == null || sender is not Button bouton
                || bouton.Tag is not string texte
                || !double.TryParse(texte, CultureInfo.InvariantCulture, out double pas)) return;
            double valeur = Math.Clamp(animBarreDemo.Value + pas, 0, 100);
            animBarreDemo.Value = valeur;
            if (animBarrePale != null) animBarrePale.Value = valeur;
            if (animBarreFoncee != null) animBarreFoncee.Value = valeur;
            _animValeurSync = true;
            try { if (animBarreCurseur != null) animBarreCurseur.Value = valeur; }
            finally { _animValeurSync = false; }
            if (animBarreEtat != null)
                animBarreEtat.Text = $"Value = {valeur:F0}";
        }

        private void AnimAnneauCurseur_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_animValeurSync || animAnneauDemo == null) return;
            animAnneauDemo.Value = e.NewValue;
            if (animAnneauPale != null) animAnneauPale.Value = e.NewValue;
            if (animAnneauFonce != null) animAnneauFonce.Value = e.NewValue;
            if (animAnneauEtat != null)
                animAnneauEtat.Text = e.NewValue > 100
                    ? $"Value = {animAnneauDemo.Value:F0} (demandé {e.NewValue:F0}, borné à Maximum = 100)"
                    : $"Value = {animAnneauDemo.Value:F0}";
        }

        private void AnimAnneau_Click(object sender, RoutedEventArgs e)
        {
            if (animAnneauDemo == null || sender is not Button bouton
                || bouton.Tag is not string texte
                || !double.TryParse(texte, CultureInfo.InvariantCulture, out double pas)) return;
            double demandee = Math.Clamp((animAnneauCurseur?.Value ?? animAnneauDemo.Value) + pas, 0, 150);
            animAnneauDemo.Value = demandee;
            if (animAnneauPale != null) animAnneauPale.Value = demandee;
            if (animAnneauFonce != null) animAnneauFonce.Value = demandee;
            _animValeurSync = true;
            try { if (animAnneauCurseur != null) animAnneauCurseur.Value = demandee; }
            finally { _animValeurSync = false; }
            if (animAnneauEtat != null)
                animAnneauEtat.Text = demandee > 100
                    ? $"Value = {animAnneauDemo.Value:F0} (demandé {demandee:F0}, borné à Maximum = 100)"
                    : $"Value = {animAnneauDemo.Value:F0}";
        }

        // ----- Générateur AnimationRegistry -----
        private string AnimGenNom()
        {
            string nom = (animGenNom?.Text ?? string.Empty).Trim();
            return nom.Length == 0 ? "MonAnimation" : nom;
        }

        private string AnimGenMoment()
            => animGenMoment?.SelectedItem as string ?? "HoverAnimation";

        private string AnimGenEffet()
            => animGenEffet?.SelectedItem as string ?? "Échelle (ScaleTransform)";

        private double AnimGenAmplitudeValeur()
            => animGenAmplitude?.Value ?? 0.15;

        private void AnimGen_Changed(object sender, RoutedEventArgs e)
            => RafraichirGenAnimation();

        private void AnimGenAmplitude_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
            => RafraichirGenAnimation();

        private void RafraichirGenAnimation()
        {
            if (code_AnimationRegistry == null || codeCS_AnimationRegistry == null) return;
            string nom = AnimGenNom();
            string moment = AnimGenMoment();
            string effet = AnimGenEffet();
            double amplitude = AnimGenAmplitudeValeur();
            string amp = amplitude.ToString("0.00", CultureInfo.InvariantCulture);
            if (animGenAmplitudeEtat != null)
                animGenAmplitudeEtat.Text = amp;
            // Les 4 réglages du générateur (v0.2.2) : seuls les
            // non-défauts sont écrits dans le code généré.
            double dureeGen = animGenDuree?.Value ?? 150;
            double intensiteGen = animGenIntensite?.Value ?? 1;
            string? easingGen = animGenEasing?.SelectedItem as string;
            if (easingGen != null && easingGen.StartsWith("(", StringComparison.Ordinal)) easingGen = null;
            string? enabledGen = animGenEnabled?.SelectedItem as string;
            if (enabledGen != null && enabledGen.StartsWith("(", StringComparison.Ordinal)) enabledGen = null;
            if (animGenDureeEtat != null) animGenDureeEtat.Text = dureeGen.ToString("0", CultureInfo.InvariantCulture);
            if (animGenIntensiteEtat != null) animGenIntensiteEtat.Text = intensiteGen.ToString("0.00", CultureInfo.InvariantCulture);
            var attrsSupp = new System.Collections.Generic.List<string>();
            var lignesSupp = new System.Collections.Generic.List<string>();
            if (Math.Abs(dureeGen - 150) > 0.5)
            {
                attrsSupp.Add($"custom:Animations.AnimationDuration=\"{dureeGen.ToString("0", CultureInfo.InvariantCulture)}\"");
                lignesSupp.Add($"Animations.SetAnimationDuration(monBouton, {dureeGen.ToString("0", CultureInfo.InvariantCulture)});");
            }
            if (Math.Abs(intensiteGen - 1) > 0.005)
            {
                attrsSupp.Add($"custom:Animations.AnimationIntensity=\"{intensiteGen.ToString("0.00", CultureInfo.InvariantCulture)}\"");
                lignesSupp.Add($"Animations.SetAnimationIntensity(monBouton, {intensiteGen.ToString("0.00", CultureInfo.InvariantCulture)});");
            }
            if (easingGen != null)
            {
                attrsSupp.Add($"custom:Animations.AnimationEasing=\"{easingGen}\"");
                lignesSupp.Add($"Animations.SetAnimationEasing(monBouton, \"{easingGen}\");");
            }
            if (enabledGen != null)
            {
                attrsSupp.Add($"custom:Animations.AnimationEnabled=\"{enabledGen}\"");
                lignesSupp.Add($"Animations.SetAnimationEnabled(monBouton, {enabledGen.ToLowerInvariant()});");
            }
            string attrsGen = attrsSupp.Count == 0 ? string.Empty
                : "\n               " + string.Join("\n               ", attrsSupp);
            code_AnimationRegistry.Text =
                $"<!-- Donner l'animation créée à un contrôle : un nom sur un moment.\n"
                + $"     L'enregistrement (C# ci-dessous) doit passer avant, une fois. -->\n"
                + $"<ButtonCustom Content=\"Envoyer\"\n"
                + $"               custom:Animations.{moment}=\"{nom}\"{attrsGen} />";
            string corps = effet switch
            {
                "Fondu (Opacity)" =>
                    $"    var anim = new DoubleAnimation {{ From = 1, To = {Math.Max(0, 1 - amplitude * 2).ToString("0.00", CultureInfo.InvariantCulture)}, Duration = duree, AutoReverse = true }};\n"
                    + "    element.BeginAnimation(UIElement.OpacityProperty, anim);",
                "Glissement vertical (TranslateTransform)" =>
                    "    var deplacement = new TranslateTransform();\n"
                    + "    element.RenderTransform = deplacement;\n"
                    + $"    var anim = new DoubleAnimation {{ From = 0, To = {(-amplitude * 100).ToString("0", CultureInfo.InvariantCulture)}, Duration = duree, AutoReverse = true }};\n"
                    + "    deplacement.BeginAnimation(TranslateTransform.YProperty, anim);",
                "Rotation (RotateTransform)" =>
                    "    var rotation = new RotateTransform();\n"
                    + "    element.RenderTransformOrigin = new Point(0.5, 0.5);\n"
                    + "    element.RenderTransform = rotation;\n"
                    + $"    var anim = new DoubleAnimation {{ From = 0, To = {(amplitude * 100).ToString("0", CultureInfo.InvariantCulture)}, Duration = duree, AutoReverse = true }};\n"
                    + "    rotation.BeginAnimation(RotateTransform.AngleProperty, anim);",
                _ =>
                    "    var echelle = new ScaleTransform(1, 1);\n"
                    + "    element.RenderTransformOrigin = new Point(0.5, 0.5);\n"
                    + "    element.RenderTransform = echelle;\n"
                    + $"    var anim = new DoubleAnimation {{ From = 1, To = {(1 + amplitude).ToString("0.00", CultureInfo.InvariantCulture)}, Duration = duree, AutoReverse = true }};\n"
                    + "    echelle.BeginAnimation(ScaleTransform.ScaleXProperty, anim);\n"
                    + "    echelle.BeginAnimation(ScaleTransform.ScaleYProperty, anim);",
            };
            codeCS_AnimationRegistry.Text =
                "// Créer l'animation : la définir une fois, sous un nom.\n"
                + "// (using System.Windows.Media; using System.Windows.Media.Animation;)\n"
                + $"AnimationRegistry.Register(\"{nom}\", (element, duree) =>\n"
                + "{\n" + corps + "\n});\n"
                + "// La donner à un contrôle, comme une préfaite :\n"
                + $"Animations.Set{moment}(monBouton, \"{nom}\");\n"
                + (lignesSupp.Count == 0 ? string.Empty
                    : string.Join("\n", lignesSupp) + "\n")
                + "// Ou la jouer tout de suite, par son nom :\n"
                + $"AnimationManager.Play(monBouton, \"{nom}\");";
            if (animRegistreCible != null)
                animRegistreCible.Content = nom;
        }

        private void AnimRegistreRetirer_Click(object sender, RoutedEventArgs e)
        {
            string nom = AnimGenNom();
            bool connu = AnimationRegistry.Contains(nom);
            bool retire = connu && AnimationRegistry.Unregister(nom);
            if (animRegistreEtat != null)
                animRegistreEtat.Text =
                    $"AnimationRegistry.Contains(\"{nom}\") = {connu} ; "
                    + $"Unregister(\"{nom}\") = {retire} ; "
                    + $"Contains apres = {AnimationRegistry.Contains(nom)}. "
                    + "« Enregistrer + jouer » la re-enregistre.";
        }

        private void AnimRegistre_Click(object sender, RoutedEventArgs e)
        {
            // Enregistre pour de vrai l'animation du générateur,
            // puis la joue seule sur la cible.
            string nom = AnimGenNom();
            string effet = AnimGenEffet();
            double amplitude = AnimGenAmplitudeValeur();
            AnimationRegistry.Register(nom, (element, duree) =>
            {
                switch (effet)
                {
                    case "Fondu (Opacity)":
                    {
                        var anim = new System.Windows.Media.Animation.DoubleAnimation
                        {
                            From = 1, To = Math.Max(0, 1 - amplitude * 2),
                            Duration = duree, AutoReverse = true
                        };
                        element.BeginAnimation(UIElement.OpacityProperty, anim);
                        break;
                    }
                    case "Glissement vertical (TranslateTransform)":
                    {
                        var deplacement = new TranslateTransform();
                        element.RenderTransform = deplacement;
                        var anim = new System.Windows.Media.Animation.DoubleAnimation
                        {
                            From = 0, To = -amplitude * 100,
                            Duration = duree, AutoReverse = true
                        };
                        deplacement.BeginAnimation(TranslateTransform.YProperty, anim);
                        break;
                    }
                    case "Rotation (RotateTransform)":
                    {
                        var rotation = new RotateTransform();
                        element.RenderTransformOrigin = new Point(0.5, 0.5);
                        element.RenderTransform = rotation;
                        var anim = new System.Windows.Media.Animation.DoubleAnimation
                        {
                            From = 0, To = amplitude * 100,
                            Duration = duree, AutoReverse = true
                        };
                        rotation.BeginAnimation(RotateTransform.AngleProperty, anim);
                        break;
                    }
                    default:
                    {
                        var echelle = new ScaleTransform(1, 1);
                        element.RenderTransformOrigin = new Point(0.5, 0.5);
                        element.RenderTransform = echelle;
                        var anim = new System.Windows.Media.Animation.DoubleAnimation
                        {
                            From = 1, To = 1 + amplitude,
                            Duration = duree, AutoReverse = true
                        };
                        echelle.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
                        echelle.BeginAnimation(ScaleTransform.ScaleYProperty, anim);
                        break;
                    }
                }
            });
            if (animRegistreCible != null)
            {
                // L'aperçu applique les réglages du générateur
                // (v0.2.2), sinon il ment. Enabled=False : Play
                // retourne false, rien ne bouge, c'est voulu.
                Animations.SetAnimationDuration(animRegistreCible, animGenDuree?.Value ?? 150);
                Animations.SetAnimationIntensity(animRegistreCible, animGenIntensite?.Value ?? 1);
                Animations.SetAnimationEasing(animRegistreCible,
                    animGenEasing?.SelectedItem is string ez && !ez.StartsWith("(", StringComparison.Ordinal) ? ez : null);
                Animations.SetAnimationEnabled(animRegistreCible,
                    animGenEnabled?.SelectedItem is string en && en == "True" ? true
                    : animGenEnabled?.SelectedItem is string en2 && en2 == "False" ? false : null);
                AnimationManager.Play(animRegistreCible, nom);
            }
            if (animRegistreEtat != null)
                animRegistreEtat.Text =
                    $"AnimationRegistry.Register(\"{nom}\", ...) fait ; "
                    + $"Contains(\"{nom}\") = {AnimationRegistry.Contains(nom)}. "
                    + "Donne-la comme une préfaite : "
                    + $"custom:Animations.HoverAnimation=\"{nom}\" ou "
                    + $"Animations.SetHoverAnimation(monBouton, \"{nom}\").";
        }

        private void AnimLibre_Click(object sender, RoutedEventArgs e)
        {
            // Niveau 3 : un délégué, un effet (fondu), sur la
            // cible nommée — rien d'autre ne bouge.
            if (animLibreCible == null) return;
            AnimationManager.PlayCustom(animLibreCible, (element, duree) =>
            {
                var anim = new System.Windows.Media.Animation.DoubleAnimation
                {
                    From = 1, To = 0.35, Duration = duree, AutoReverse = true
                };
                element.BeginAnimation(UIElement.OpacityProperty, anim);
            });
        }

        // ----- Tableau animations de thèmes (page Animations) -----
        private void AnimThemeMode_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button bouton || bouton.Tag is not string mode) return;
            ThemeManager.TransitionMode = mode switch
            {
                "Interpolation" => ThemeTransitionMode.Interpolation,
                "Wave" => ThemeTransitionMode.Wave,
                _ => ThemeTransitionMode.None,
            };
            if (ThemeManager.TransitionMode == ThemeTransitionMode.Interpolation
                && ThemeManager.ThemeTransitionDuration == 0)
                ThemeManager.ThemeTransitionDuration = 250;
            if (ThemeManager.TransitionMode == ThemeTransitionMode.Wave
                && ThemeManager.ThemeWaveDuration == 0)
                ThemeManager.ThemeWaveDuration = 500;
            ThemeManager.ApplyTheme(ThemeOpposeDemo());
            ApresTransitionDemo($"Mode {ThemeManager.TransitionMode} appliqué.");
        }

        private void AnimVagueDureeCurseur_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (animVagueDureeEtat != null)
                animVagueDureeEtat.Text = $"ThemeWaveDuration = {e.NewValue:F0} ms";
        }

        private void AnimVagueDuree_Click(object sender, RoutedEventArgs e)
        {
            double duree = animVagueDureeCurseur?.Value ?? 500;
            ThemeManager.TransitionMode = ThemeTransitionMode.Wave;
            ThemeManager.ThemeWaveOrigin = ThemeWaveOrigin.Center;
            ThemeManager.ThemeWaveDuration = duree;
            ThemeManager.ApplyTheme(ThemeOpposeDemo());
            ApresTransitionDemo($"Vague centre {duree:F0} ms.");
        }

        private System.Windows.Threading.DispatcherTimer? _minuteurEtatTheme;

        // Exemple autonome IsThemeTransitionInProgress (v0.2.2) :
        // lance la vague lente et relit l'état toutes les 100 ms
        // jusqu'à retombée des deux lectures à False.
        private void AnimThemeEtatVague_Click(object sender, RoutedEventArgs e)
        {
            VagueLente_Click(sender, e);
            DemarrerLectureEtatTheme(sender, e);
        }

        private void AnimThemeEtatInterpolation_Click(object sender, RoutedEventArgs e)
        {
            // Interpolation lente : IsThemeTransitionInProgress=True
            // pendant, IsThemeWaveInProgress=False (pas de vague).
            ThemeManager.TransitionMode = ThemeTransitionMode.Interpolation;
            ThemeManager.ThemeTransitionDuration = 2000;
            ThemeManager.ApplyTheme(ThemeOpposeDemo());
            ApresTransitionDemo("Interpolation lente 2000 ms.");
            DemarrerLectureEtatTheme(sender, e);
        }

        private void DemarrerLectureEtatTheme(object sender, RoutedEventArgs e)
        {
            _minuteurEtatTheme?.Stop();
            var minuteur = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(100)
            };
            _minuteurEtatTheme = minuteur;
            minuteur.Tick += (_, _) =>
            {
                AnimThemeEtat_Click(sender, e);
                if (!ThemeManager.IsThemeTransitionInProgress
                    && !ThemeManager.IsThemeWaveInProgress)
                    minuteur.Stop();
            };
            AnimThemeEtat_Click(sender, e);
            minuteur.Start();
        }

        private void AnimThemeEtat_Click(object sender, RoutedEventArgs e)
        {
            if (animThemeEtat != null)
                animThemeEtat.Text =
                    $"IsThemeTransitionInProgress = {ThemeManager.IsThemeTransitionInProgress}, "
                    + $"IsThemeWaveInProgress = {ThemeManager.IsThemeWaveInProgress}.";
        }

        private void CopierCode_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button bouton || bouton.Tag is not string nom) return;
            if (FindName(nom) is not TextBox code) return;
            try { Clipboard.SetText(code.Text ?? string.Empty); }
            catch (Exception ex) when (ex is System.Runtime.InteropServices.ExternalException or InvalidOperationException) { return; }
            bouton.Content = "\u2713 " + "Copié !";
            var minuteur = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
            minuteur.Tick += (_, _) =>
            {
                minuteur.Stop();
                bouton.Content = "Copier";
            };
            minuteur.Start();
        }

        // RichTextBoxCustom — AllowXamlPaste : met un fragment
        // XAML (XamlPackage, sans texte de repli) au presse-papiers.
        // AllowXamlPaste faux : le collage est refusé (rien ne se
        // colle) ; vrai : le texte rouge et le bouton arrivent.
        private void BtnCopierXamlDemo_Click(object sender, RoutedEventArgs e)
        {
            if (txtXamlPasteResultat == null) return;
            try
            {
                var paragraphe = new Paragraph();
                paragraphe.Inlines.Add(new Run("Texte XAML collé ")
                {
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.Red
                });
                paragraphe.Inlines.Add(new InlineUIContainer(
                    new Button { Content = "Bouton XAML" }));
                var document = new FlowDocument(paragraphe);
                using var flux = new System.IO.MemoryStream();
                new TextRange(document.ContentStart, document.ContentEnd)
                    .Save(flux, DataFormats.XamlPackage);
                var donnees = new DataObject();
                donnees.SetData(DataFormats.XamlPackage, flux);
                Clipboard.SetDataObject(donnees, true);
                txtXamlPasteResultat.Text = "Fragment XAML copié. Colle (Ctrl+V) dans le champ : case décochée, rien ne se colle ; case cochée, le contenu arrive.";
            }
            catch (Exception ex)
            {
                txtXamlPasteResultat.Text = "Copie impossible : " + ex.Message;
            }
        }

        // RichTextBoxCustom — Selection : met la sélection en gras
        // (Selection.ApplyPropertyValue, comme le RichTextBox de WPF).
        private void BtnGrasSelectionDemo_Click(object sender, RoutedEventArgs e)
        {
            if (rtbSelectionDemo?.Selection == null || txtSelectionResultat == null) return;
            try
            {
                rtbSelectionDemo.Selection.ApplyPropertyValue(
                    TextElement.FontWeightProperty, FontWeights.Bold);
                txtSelectionResultat.Text = "Sélection mise en gras : « " + rtbSelectionDemo.Selection.Text + " »";
            }
            catch (Exception ex)
            {
                txtSelectionResultat.Text = "Impossible : " + ex.Message;
            }
        }

        // RichTextBoxCustom — Selection / CaretPosition : lit la
        // sélection et la position du curseur de la zone visible.
        private void BtnLireSelectionDemo_Click(object sender, RoutedEventArgs e)
        {
            if (rtbSelectionDemo == null || txtSelectionResultat == null) return;
            string selection = rtbSelectionDemo.Selection?.Text ?? string.Empty;
            int position = -1;
            if (rtbSelectionDemo.Document != null && rtbSelectionDemo.CaretPosition != null)
                position = rtbSelectionDemo.Document.ContentStart
                    .GetOffsetToPosition(rtbSelectionDemo.CaretPosition);
            txtSelectionResultat.Text = selection.Length == 0
                ? "Aucune sélection. Curseur à la position " + position + "."
                : "Sélection : « " + selection + " » — curseur à la position " + position + ".";
        }

        // SegmentedControlCustom — Items : ajoute un segment en
        // code (Items.Add) et recompte.
        private void BtnAjouterSegmentDemo_Click(object sender, RoutedEventArgs e)
        {
            if (segItemsDemo == null || txtSegItemsResultat == null) return;
            segItemsDemo.Items.Add(new SegmentedItem
            {
                Text = "Extra " + (segItemsDemo.Items.Count + 1)
            });
            txtSegItemsResultat.Text = "Segments : " + segItemsDemo.Items.Count;
        }

        // PasswordRevealCustom — MinimumStrength : affiche
        // IsStrongEnough en direct (lecture en code).
        private void PwdMinStrengthDemo_PasswordChanged(object sender, RoutedEventArgs e)
        {
            // RA6.1 : PasswordChanged peut partir pendant
            // l'initialisation (pose du mot de passe initial).
            if (pwdMinStrengthDemo == null || txtMinStrengthResultat == null) return;
            txtMinStrengthResultat.Text = "IsStrongEnough = " + pwdMinStrengthDemo.IsStrongEnough;
        }

        // Données : retrouve tous les objets du groupe
        // « menu » sous cette fenêtre et leur met un badge ✓. Les noms
        // (data « nom ») sont listés dans le texte.
        private void TrouverGroupe_Click(object sender, RoutedEventArgs e)
        {
            if (txtGroupeResultat == null || panneauGroupeMenu == null) return;
            // Racine = le panneau de cette carte : FindByData(this, ...)
            // retrouverait aussi le bouton d'exemple de la carte
            // suivante (groupe=menu lui aussi).
            IReadOnlyList<DependencyObject> trouves = DataHelper.FindByData(panneauGroupeMenu, "groupe", "menu");
            List<string> noms = new();
            foreach (DependencyObject el in trouves)
            {
                if (el is ButtonCustom bouton) bouton.BadgeText = "✓";
                noms.Add(DataHelper.GetDataValue(el, "nom") ?? "?");
            }
            txtGroupeResultat.Text = trouves.Count == 0
                ? "Aucun objet dans le groupe « menu »."
                : trouves.Count + " objet(s) dans le groupe « menu » : " + string.Join(", ", noms) + ".";
        }

        // Données : enlève les badges ✓ mis par la recherche.
        private void ReinitialiserGroupe_Click(object sender, RoutedEventArgs e)
        {
            if (txtGroupeResultat == null || panneauGroupeMenu == null) return;
            foreach (DependencyObject el in DataHelper.FindByDataName(panneauGroupeMenu, "groupe"))
            {
                if (el is ButtonCustom bouton) bouton.BadgeText = null;
            }
            txtGroupeResultat.Text = "Badges effacés. Clique sur « Trouver le groupe menu » pour recommencer.";
        }

        // Données : lit les données du bouton d'exemple
        // (groupe, nom, priorite) et les affiche.
        private void LireData_Click(object sender, RoutedEventArgs e)
        {
            if (btnDataExemple == null || txtDataLecture == null) return;
            string? groupe = DataHelper.GetDataValue(btnDataExemple, "groupe");
            string? nom = DataHelper.GetDataValue(btnDataExemple, "nom");
            bool aPriorite = DataHelper.HasDataValue(btnDataExemple, "priorite");
            int nombre = DataHelper.GetAllData(btnDataExemple).Count;
            txtDataLecture.Text = "groupe = " + (groupe ?? "(rien)") + ", nom = " + (nom ?? "(rien)")
                + ", a une priorité : " + (aPriorite ? "oui" : "non")
                + " — " + nombre + " donnée(s) au total.";
        }

        // SegmentedControlCustom — live demo: the
        // text follows the selected segment. e.AddedItems[0] = the new
        // choice (empty when the selection is cleared).
        private void SegDemo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ActualiserSegValeur();
        }

        // Use case — Day / Week / Month: the segment changes
        // the view text below.
        private void SegVue_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // v56 : par SelectedIndex (0/1/2), aucune comparaison de
            // libellés — les textes des segments sont en dur.
            _vueCle = segVue.SelectedIndex switch { 1 => "Week", 2 => "Month", _ => "Day" };
            ActualiserVue();
        }

        // Use case — All / Active / Archived: the segment
        // refilters the list below.
        private void SegFiltre_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _filtreTachesCle = segFiltreListe.SelectedIndex switch { 1 => "Active", 2 => "Archived", _ => "All" };
            ActualiserFiltreStatut();
        }

        // Cas d'utilisation — S / M / L : le segment change le texte
        // (et le prix) en dessous.
        private void SegTaille_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _tailleCle = segTaille.SelectedIndex switch { 0 => "S", 2 => "L", _ => "M" };
            ActualiserTaille();
        }

        // Cas d'utilisation — Clair / Sombre : le segment bascule
        // l'aperçu en dessous.
        private void SegTheme_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            _themeApercuCle = segTheme.SelectedIndex == 1 ? "Dark" : "Light";
            ActualiserThemeApercu();
        }

        private void SearchDemo_TextChanged(object sender, TextChangedEventArgs e)
        {
            string filtre = searchDemo.Text ?? string.Empty;
            lstResultats.ItemsSource = _documents
                .Where(d => d.Contains(filtre, StringComparison.OrdinalIgnoreCase))
                .ToList();
            txtStatut.Text = $"{lstResultats.Items.Count} document(s)";
        }

        private void SearchDemo_Search(object sender, RoutedEventArgs e)
        {
            txtStatut.Text = string.Format("Recherche lancée pour « {0} » — {1} résultat(s).", searchDemo.Text, lstResultats.Items.Count);
        }

        // Clic sur la loupe : même action que Entrée, mais à la souris.
        private void SearchLoupeDemo_SearchIconClicked(object sender, RoutedEventArgs e)
        {
            string filtre = searchLoupeDemo.Text ?? string.Empty;
            lstResultats.ItemsSource = _documents
                .Where(d => d.Contains(filtre, StringComparison.OrdinalIgnoreCase))
                .ToList();
            txtLoupeStatut.Text = string.Format("Loupe cliquée ! Recherche lancée pour « {0} » — {1} résultat(s).", filtre, lstResultats.Items.Count);
        }
        // Suggestion choisie : la suggestion a déjà rempli
        // la barre (Text = son texte) ; on lance la recherche dessus,
        // comme Entrée le ferait. Choisir ne lance PAS Search tout seul :
        // c'est ce handler qui décide de lancer la recherche.
        private void SearchAutoDemo_SuggestionChosen(object sender, SuggestionSelectedEventArgs e)
        {
            if (searchAutoChoixDemo == null || lstResultatsAuto == null || txtAutoStatut == null) return;
            string filtre = searchAutoChoixDemo.Text ?? string.Empty;
            lstResultatsAuto.ItemsSource = _documents
                .Where(d => d.Contains(filtre, StringComparison.OrdinalIgnoreCase))
                .ToList();
            txtAutoStatut.Text = string.Format("Suggestion choisie : « {0} » — {1} résultat(s).", e.Suggestion ?? string.Empty, lstResultatsAuto.Items.Count);
        }

        // IsLoading en action : le bouton tourne pendant
        // l'opération (sauvegarde, téléchargement), puis redevient normal.
        // Le clic est ignoré tant que IsLoading est vrai (le contrôle s'en charge).
        private async void BtnSaveDemo_Click(object sender, RoutedEventArgs e)
        {
            btnSaveDemo.IsLoading = true;
            txtSaveDemo.Text = "Sauvegarde en cours...";
            await Task.Delay(2000); // ici : ton appel API / ta sauvegarde
            btnSaveDemo.IsLoading = false;
            txtSaveDemo.Text = "Enregistré !";
        }

        private async void BtnDownloadDemo_Click(object sender, RoutedEventArgs e)
        {
            btnDownloadDemo.IsLoading = true;
            txtDownloadDemo.Text = "Téléchargement en cours...";
            await Task.Delay(3000); // here: your download
            btnDownloadDemo.IsLoading = false;
            txtDownloadDemo.Text = "Téléchargé !";
        }

        #region Images des exemples (base64, intégrées)

        // Loupe cyan + X rouge (ceux du dossier Images/) et deux yeux
        // (ouvert cyan, fermé rouge) : intégrés ici pour que la vitrine
        // tourne seule. Pour tes propres images, mets le PNG en Resource
        // dans ton projet et écris SearchIcon="Images/loupe.png" en XAML.
        // v54 (V15) : chaque image d'exemple n'est décodée qu'une fois
        // (avant : DemoLoupeNoirBase64 était décodé 4 fois et
        // DemoXBase64 2 fois, tous au démarrage). ImageFromBase64 gèle
        // l'image (Freeze) : une image gelée peut être partagée par
        // plusieurs contrôles.
        private static readonly Dictionary<string, ImageSource> _imagesDemo = new();

        private static ImageSource ImageDemo(string base64)
        {
            if (!_imagesDemo.TryGetValue(base64, out ImageSource? image))
            {
                image = ImageFromBase64(base64);
                _imagesDemo[base64] = image;
            }
            return image;
        }

        private static ImageSource ImageFromBase64(string base64)
        {
            byte[] octets = Convert.FromBase64String(base64);
            using MemoryStream flux = new(octets);
            BitmapImage image = new();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = flux;
            image.EndInit();
            image.Freeze();
            return image;
        }

        private const string DemoLoupeBase64 =
            "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAABdUlEQVR4nO2aW3aDMAxEJ91Q97+Mrij9TnvAwprRA3R/E4R8bYFt" +
            "DAzDMAzD8FRessg/7/fyP98v3f2NcBOwNPqIJBmcm3oa/pdgEV/uCMzGK+It8AlQJRsoYV+AOskgCXv1Zk3urJ4ZMQhcD75KfCdh" +
            "RUwj10pAlejqOmE52AWoeylJgv81CPCGaMJkyCbgzD47acaD8wK+EaDqscCRwCmBxqwFBE9Nl5Dz2R8B6mEaVAZTAtkJZDMCshPI" +
            "ZgRkJ5DN4zdE1gIKbF1/QM5nSsB19WM2RSOXqJFLb7BKgCUhYeFlF6DeskraGL02AlQSEpfc9b8LWONtsh8wq9fKzAOyJkhldoSA" +
            "W0jwvwYV2+KWmCQJtU+IBByzqX9GSCyh1krvCKGEHqtB4TOhhwBAJqGPAEAioZcAgC6hnwCAKqGnAIAmoa8AgCKhtwDALaG/AMAl" +
            "4R4CgLWEg9/vIwA4lnAi514CgP+NrfZlK4xqZ5uGYRgq8guHcqJb0bvdwwAAAABJRU5ErkJggg==";

        // Loupe noire (64x64, recolorée depuis la loupe cyan) :
        // c'est celle des exemples de ButtonCustom (l'icône y est noire).
        private const string DemoLoupeNoirBase64 =
            "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAABZklEQVR4nO2aQRaDMAhEp73/ndu9bZTIDITI3/aJ5Bs0oQGapmma" +
"pnkqL2HsT/L9TbATsAx6RIoM1k09Az8SKuJNiMEcvCLeKV4BqmTDJHgEqJMMkXC33qzJncVnxHBzJ/hV4qvENDFbAqpEr66TlcOM" +
"APVTSpHA+AwCvCkavhiyCjizz06a8eI0450BqicWNhNYJVAWi4DQpakBaj6eGaCepiFl0CWQnUA2LSA7gWxaQHYC2Ty+IWIRkN66" +
"PkDNp0vAef1jmqKRW9TIrTetBFgSwjdeMwLULauUxujsDFBJSNtyV/hfwBrvFp6AWU9tmXVA1gJpmY4QsIEExmdQ0Ra3xKRIWP2E" +
"iPyYTYUzQlIJq+30RsgkVNkNyt4JVQQAIgmVBAACCdUEAGQJFQUARAlVBQAkCZUFAAQJ1QUATgk7CAAcEnYRAFxL+Pv7TgKAsYSh" +
"nN0EAL+DrbLfobPa2aamaZr1+AINVDZbwBTDiwAAAABJRU5ErkJggg==";

        private const string DemoXBase64 =
            "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAABcElEQVR4nO2aQW7CQBAEizyOR/M5ciKyoiR4d7t7Qek6I892YYNn" +
            "NFBKKaWUUkopE9yv1/s71/9QFN8lQVF/WsD3omkJqvpTAn4rlpKgrD8s4FkRtwR1/WEBl9vt8uwzLglnrnvmfEemHoEdEhzhYeFH" +
            "MCnBFR4W/wYTEpzhYVHA2eKzEtzhQSDg7CFGJSTCg0gAaCWkwoNQAGgkJMODWACsSUiHB4MAmJOwIzyYBMCYhF3hASwXPaJ4GXKF" +
            "B+Md8GD18M7wEBAA8yHc4SEkAMbDJMJDUACcD5UKD2EByjdBFTEBjl5AQUSAsxtcxS4gMQ9YwSpA9YbnlGATMBJ+pwSLgJlvfpcE" +
            "uYCV236HBKkAxTOfliAToGxpkxIkAhz9fErCsgDnMCMhQbIf8BeJecBL7Af8hKqrc0qQ7gccUbe0Lgny/QAwDjANEuT7Ae5hhrq+" +
            "dD8gNclR1pftByTHWK9Q/4t33xMspZRSSinln/IJdkYfN3pGnfAAAAAASUVORK5CYII=";

        private const string DemoOeilOuvertBase64 =
            "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAAA/ElEQVR4nO3Z6xWDMAhAYe1C3X8MJ0oXkPAIoKe53+8KBE2M6XEA" +
            "AAAAAAAA2MnZkuUaI3zt9yytMT/4ymCtEpuSE6hj0JLFZsQvfnLQkkAz/A2IDHzlLhXn8xVmKaZ40cquw1asljAy6LuYWXEcMfWE" +
            "UoKqx7oi7iTmJzugSrtjFXuGScx5A+4SdCxoq01w1Cg3IPs1543XlN/+BHSs7pmM9fqmwB+iAeZfvnHrO2OsV25A9pz3xmvK75sC" +
            "1xgt3/arr1pHjfMGBDYWKm1wzTtBvgVSkxkSpmj/GvQmDxbzRD5OhFISb3kmKNnyVFjz4v8FAAAAAAAAgM38AEbRgSTGKBFBAAAA" +
            "AElFTkSuQmCC";

        private const string DemoOeilFermeBase64 =
            "iVBORw0KGgoAAAANSUhEUgAAAEAAAABACAYAAACqaXHeAAABbklEQVR4nO2aSxaDIAxFsYtz0WyOjjinEySflyD03WmrCbdECLYU" +
            "QgghhBBCCJnQ7rutzgHNR3vBaRLEAn4HfpIE9QzotPtuJ4gQCXga6O4SRAKuWq+nz3eWIC6BUyU8DmrEbLAzWW/CnKhGgmd2RMt0" +
            "3XzVtEdKcd9ode17ZYSVwAosMtQXZNezJZ4mjiohxK+OqF9JHtI4oi9pl73MZdIba5rIKIB3YxSxvFlyNQ1Ck3y2CG3Oqm7wqvXS" +
            "Jpy9hdbmOBSATOwNfcQoBqwZ8l4fMRMk3zMfiFiYTc8Vm6tUAZ2ZhEwRpjNBBNElIb1+KCCjp898LkCWwYjpiZagzTFsJ2jBu2mC" +
            "7wRRiWnI7jvg3WBWt4fK43X9uSeOJR5PhBCBV8vwlF36kzwKq4SUFxioeo5YjbZ5g9NBS9hOQAclYkk3iAC1hd5WQCkYCVsLKGWy" +
            "zxeUwfYCSrEd1h7LKf9dcvH3AgghhBBCCJnzBeGkBg4KruUmAAAAAElFTkSuQmCC";

        // IMPL-VALIDATION début
        // ValidationState (v61) : les règles vivent ici, dans la
        // page — la librairie affiche seulement le verdict posé.
        private void ValiderDemo_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(champValidationDemo.Text))
            {
                champValidationDemo.ValidationState = ValidationState.Error;
                champValidationDemo.ValidationMessage = "Ce champ est requis";
            }
            else
            {
                champValidationDemo.ValidationState = ValidationState.Success;
                champValidationDemo.ValidationMessage = "Nom accepté";
            }
        }

        private void ForcerSuccessDemo_Click(object sender, RoutedEventArgs e)
        {
            champMasqueValidationDemo.ValidationState = ValidationState.Success;
            champMasqueValidationDemo.ValidationMessage = "Success forcé par la page";
            txtEffectifDemo.Text = "EffectiveValidationState relu : " + champMasqueValidationDemo.EffectiveValidationState
                + (champMasqueValidationDemo.IsValid ? " (masque satisfait)" : " (le masque refuse : Error interne gagne)");
        }

        private void NombreValidationDemo_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (e.NewValue < 0)
            {
                nombreValidationDemo.ValidationState = ValidationState.Error;
                nombreValidationDemo.ValidationMessage = "Les négatifs ne sont pas acceptés ici";
            }
            else
            {
                nombreValidationDemo.ValidationState = ValidationState.Success;
                nombreValidationDemo.ValidationMessage = "Valeur acceptée";
            }
        }

        private void ComboValidationDemo_Loaded(object sender, RoutedEventArgs e)
        {
            if (comboValidationDemo.ItemsSource == null)
                comboValidationDemo.ItemsSource = new[] { "Canada", "France", "Belgique", "Suisse" };
        }

        private void ComboValidationDemo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (comboValidationDemo.SelectedItem == null)
            {
                comboValidationDemo.ValidationState = ValidationState.Error;
                comboValidationDemo.ValidationMessage = "Choisis un pays";
            }
            else
            {
                comboValidationDemo.ValidationState = ValidationState.Success;
                comboValidationDemo.ValidationMessage = "Pays choisi : " + comboValidationDemo.SelectedItem;
            }
        }

        private void DateValidationDemo_SelectedDateChanged(object sender, RoutedPropertyChangedEventArgs<DateTime?> e)
        {
            if (e.NewValue == null)
            {
                dateValidationDemo.ValidationState = ValidationState.Normal;
                dateValidationDemo.ValidationMessage = null;
            }
            else if (e.NewValue.Value.Date < DateTime.Today)
            {
                dateValidationDemo.ValidationState = ValidationState.Error;
                dateValidationDemo.ValidationMessage = "Cette date est dans le passé";
            }
            else
            {
                dateValidationDemo.ValidationState = ValidationState.Success;
                dateValidationDemo.ValidationMessage = "Date acceptée";
            }
        }

        private void FormPays_Loaded(object sender, RoutedEventArgs e)
        {
            if (formPays.ItemsSource == null)
                formPays.ItemsSource = new[] { "Canada", "France", "Belgique", "Suisse" };
            ValiderFormulaire();
        }

        private void Formulaire_Change(object sender, RoutedEventArgs e) => ValiderFormulaire();

        // Les cinq règles du formulaire, toutes côté page. Le
        // bouton Envoyer suit les EffectiveValidationState.
        private void ValiderFormulaire()
        {
            if (formNom == null || btnEnvoyerForm == null) return;
            formNom.ValidationState = string.IsNullOrWhiteSpace(formNom.Text) ? ValidationState.Error : ValidationState.Success;
            formNom.ValidationMessage = string.IsNullOrWhiteSpace(formNom.Text) ? "Ce champ est requis" : "Nom accepté";
            // Courriel : requis (règle de la page) + format du masque interne.
            if (string.IsNullOrWhiteSpace(formCourriel.Text))
            {
                formCourriel.ValidationState = ValidationState.Error;
                formCourriel.ValidationMessage = "Ce champ est requis";
            }
            else
            {
                formCourriel.ValidationState = null;
                formCourriel.ValidationMessage = null;
            }
            if (formAge.Value < 0)
            {
                formAge.ValidationState = ValidationState.Error;
                formAge.ValidationMessage = "Les négatifs ne sont pas acceptés ici";
            }
            else
            {
                formAge.ValidationState = ValidationState.Success;
                formAge.ValidationMessage = "Âge accepté";
            }
            if (formPays.SelectedItem == null)
            {
                formPays.ValidationState = ValidationState.Error;
                formPays.ValidationMessage = "Choisis un pays";
            }
            else
            {
                formPays.ValidationState = ValidationState.Success;
                formPays.ValidationMessage = "Pays choisi : " + formPays.SelectedItem;
            }
            if (formDate.SelectedDate == null)
            {
                formDate.ValidationState = ValidationState.Error;
                formDate.ValidationMessage = "Choisis une date";
            }
            else if (formDate.SelectedDate.Value.Date < DateTime.Today)
            {
                formDate.ValidationState = ValidationState.Error;
                formDate.ValidationMessage = "Cette date est dans le passé";
            }
            else
            {
                formDate.ValidationState = ValidationState.Success;
                formDate.ValidationMessage = "Date acceptée";
            }
            bool toutValide = formNom.EffectiveValidationState != ValidationState.Error
                && formCourriel.EffectiveValidationState != ValidationState.Error
                && formAge.EffectiveValidationState != ValidationState.Error
                && formPays.EffectiveValidationState != ValidationState.Error
                && formDate.EffectiveValidationState != ValidationState.Error;
            btnEnvoyerForm.IsEnabled = toutValide;
        }

        private void EnvoyerForm_Click(object sender, RoutedEventArgs e)
        {
            ValiderFormulaire();
            Control? fautif = null;
            if (formNom.EffectiveValidationState == ValidationState.Error) fautif = formNom;
            else if (formCourriel.EffectiveValidationState == ValidationState.Error) fautif = formCourriel;
            else if (formAge.EffectiveValidationState == ValidationState.Error) fautif = formAge;
            else if (formPays.EffectiveValidationState == ValidationState.Error) fautif = formPays;
            else if (formDate.EffectiveValidationState == ValidationState.Error) fautif = formDate;
            if (fautif != null)
            {
                // Recette app : envoyer le focus au premier champ
                // fautif. La librairie ne le fait jamais seule.
                txtFormResultat.Text = "Formulaire refusé : corrige le champ en rouge.";
                fautif.Focus();
            }
            else
            {
                txtFormResultat.Text = "Formulaire envoyé. Merci " + formNom.Text + " !";
            }
        }
        // IMPL-VALIDATION fin

        #endregion

        // ===== Lot rapport 2026-12-16 (batch B vitrine) =====
        // Handlers des cartes ajoutées : exemples manquants signalés
        // dans le rapport rempli. Chaque handler garde ses champs
        // (RA6.1 : un événement peut partir pendant l'initialisation).

        private int _pwdFrappes;
        private int _pwdRevealFrappes;
        private int _pwdRevealBascules;

        private void PwdExempleDemo_PasswordChanged(object sender, RoutedEventArgs e)
        {
            _pwdFrappes++;
            if (txtPwdExemple != null && pwdExempleDemo != null)
                txtPwdExemple.Text = string.Format(
                    "PasswordChanged : {0} frappe(s) · longueur {1} · IsValid = {2} · IsRegexValid = {3}",
                    _pwdFrappes, pwdExempleDemo.Password.Length,
                    pwdExempleDemo.IsValid, pwdExempleDemo.IsRegexValid);
        }

        private void PwdRevealExempleDemo_PasswordChanged(object sender, RoutedEventArgs e)
        {
            _pwdRevealFrappes++;
            ActualiserPwdReveal();
        }

        private void PwdRevealExempleDemo_IsPasswordRevealedChanged(object sender, RoutedEventArgs e)
        {
            _pwdRevealBascules++;
            ActualiserPwdReveal();
        }

        private void ActualiserPwdReveal()
        {
            if (txtPwdRevealExemple == null || pwdRevealExempleDemo == null) return;
            txtPwdRevealExemple.Text = string.Format(
                "PasswordChanged : {0} · IsPasswordRevealedChanged : {1} · visible = {2} · longueur {3}",
                _pwdRevealFrappes, _pwdRevealBascules,
                pwdRevealExempleDemo.IsPasswordRevealed,
                pwdRevealExempleDemo.Password.Length);
        }

        private void BtnLireMotDePasse_Click(object sender, RoutedEventArgs e)
        {
            // On ne montre jamais le mot de passe en clair dans la
            // vitrine : longueur de Password et de SecurePassword,
            // verdicts seulement.
            if (sender is Button bouton && bouton.Tag as string == "reveal")
            {
                if (txtPwdRevealExemple == null || pwdRevealExempleDemo == null) return;
                txtPwdRevealExemple.Text = string.Format(
                    "Password.Length = {0} · SecurePassword.Length = {1} · IsValid = {2}",
                    pwdRevealExempleDemo.Password.Length,
                    pwdRevealExempleDemo.SecurePassword.Length,
                    pwdRevealExempleDemo.IsValid);
            }
            else
            {
                if (txtPwdExemple == null || pwdExempleDemo == null) return;
                txtPwdExemple.Text = string.Format(
                    "IsValid = {0} · RegexError = {1}",
                    pwdExempleDemo.IsValid,
                    pwdExempleDemo.RegexError ?? "(aucune)");
            }
        }

        private void BtnEffacerMotDePasse_Click(object sender, RoutedEventArgs e)
        {
            pwdExempleDemo?.Clear();
            if (txtPwdExemple != null)
                txtPwdExemple.Text = "Clear() : le champ est vide.";
        }

        private void BtnBasculerMotDePasse_Click(object sender, RoutedEventArgs e)
        {
            if (pwdRevealExempleDemo != null) pwdRevealExempleDemo.IsPasswordRevealed = !pwdRevealExempleDemo.IsPasswordRevealed;
        }

        // ----- ValidationState (page partagée, comme Neon) -----

        private static readonly string[] _controlesValidation = ControlesAvecDP("ValidationState");
        private ValidationState _validationEtat = ValidationState.Error;

        private void InitialiserPageValidationState()
        {
            validationListe.ItemsSource = _controlesValidation.ToList();
            validationListe.SelectedIndex = 0;
            validationSearch.TextChanged += ValidationSearch_TextChanged;
            validationListe.SelectionChanged += ValidationListe_SelectionChanged;
        }

        private void ValidationSearch_TextChanged(object sender, RoutedEventArgs e)
        {
            string filtre = validationSearch.Text ?? string.Empty;
            validationListe.ItemsSource = _controlesValidation
                .Where(n => n.Contains(filtre, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        private void ValidationListe_SelectionChanged(object sender, RoutedEventArgs e)
        {
            if (validationListe.SelectedItem is string nom) ChoisirDemoValidation(nom);
        }

        private void ChoisirDemoValidation(string nom)
        {
            if (CreerControleDemo(nom) is not Control controle) return;
            validationDemo.Content = controle;
            MajValidation();
        }

        private void ValidationEtat_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button bouton && bouton.Tag is string etat
                && Enum.TryParse(etat, out ValidationState valeur))
            {
                _validationEtat = valeur;
                MajValidation();
            }
        }

        private void MajValidation()
        {
            if (validationDemo == null || validationXaml == null) return;
            if (validationDemo.Content is not Control controle) return;
            AppliquerPropriete(controle, "ValidationState", _validationEtat);
            AppliquerPropriete(controle, "ValidationMessage", "Message de validation.");
            validationXaml.Text = XamlGenere(controle,
                $"ValidationState=\"{_validationEtat}\" ValidationMessage=\"Message de validation.\"");
        }

        // ----- Exemples séparés (lot rapport 2026-12-17) -----

        private void PwdCustomRegexDemo_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (txtCustomRegexDemo == null || pwdCustomRegexDemo == null) return;
            txtCustomRegexDemo.Text = string.Format(
                "IsValid = {0} · IsRegexValid = {1} · longueur {2}",
                pwdCustomRegexDemo.IsValid, pwdCustomRegexDemo.IsRegexValid,
                pwdCustomRegexDemo.Password.Length);
        }

        private void BtnPwdPasswordDemo_Click(object sender, RoutedEventArgs e)
        {
            if (txtPasswordDemo == null || pwdPasswordDemo == null) return;
            txtPasswordDemo.Text = string.Format(
                "Password.Length = {0} (le mot de passe lui-même n'est jamais affiché)",
                pwdPasswordDemo.Password.Length);
        }

        private void BtnPwdPasswordPoserDemo_Click(object sender, RoutedEventArgs e)
        {
            if (txtPasswordDemo == null || pwdPasswordDemo == null) return;
            // Pose en code (valeur fictive de démo) : Password
            // s'écrit en code, il n'est pas bindable.
            pwdPasswordDemo.Password = "Exemple123";
            txtPasswordDemo.Text = string.Format(
                "Password posé en code : Password.Length = {0} (le mot de passe lui-même n'est jamais affiché)",
                pwdPasswordDemo.Password.Length);
        }

        private void BtnPwdIsRegexValidDemo_Click(object sender, RoutedEventArgs e)
        {
            if (txtIsRegexValidDemo == null || pwdIsRegexValidDemo == null
                || pwdIsRegexInvalidDemo == null) return;
            txtIsRegexValidDemo.Text = string.Format(
                "Regex valide : IsRegexValid = {0} · Regex mal formé : IsRegexValid = {1}",
                pwdIsRegexValidDemo.IsRegexValid,
                pwdIsRegexInvalidDemo.IsRegexValid);
        }

        private void BtnPwdRegexErrorDemo_Click(object sender, RoutedEventArgs e)
        {
            if (txtRegexErrorDemo == null || pwdRegexErrorDemo == null) return;
            txtRegexErrorDemo.Text = string.Format(
                "IsRegexValid = {0} · RegexError = {1}",
                pwdRegexErrorDemo.IsRegexValid, pwdRegexErrorDemo.RegexError ?? "(aucune)");
        }

        private void BtnPwdSecureDemo_Click(object sender, RoutedEventArgs e)
        {
            if (txtSecureDemo == null || pwdSecureDemo == null) return;
            txtSecureDemo.Text = string.Format(
                "SecurePassword.Length = {0} (copie SecureString, lecture seule)",
                pwdSecureDemo.SecurePassword.Length);
        }

        private void PwdStrengthDemo_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (txtStrengthDemo == null || pwdStrengthDemo == null) return;
            txtStrengthDemo.Text = string.Format(
                "Strength = {0} · MinimumStrength = {1} · IsStrongEnough = {2}",
                pwdStrengthDemo.Strength, pwdStrengthDemo.MinimumStrength,
                pwdStrengthDemo.IsStrongEnough);
        }

        private void PickerDragDemo_Drag(object sender, DragEventArgs e)
        {
            if (txtDragDemo == null || pickerDragDemo == null) return;
            txtDragDemo.Text = string.Format(
                "{0} : IsFileDragOver = {1}",
                e.RoutedEvent.Name, pickerDragDemo.IsFileDragOver);
        }

        private void PickerDragDemo_FilesDropped(object sender, FilesDroppedEventArgs e)
        {
            if (txtDragDemo == null) return;
            txtDragDemo.Text = string.Format(
                "FilesDropped : FilePaths = [{0}] · TotalCount = {1} · WasTruncated = {2}",
                string.Join(", ", e.FilePaths), e.TotalCount, e.WasTruncated);
        }

        private void PickerDragDemo_FilePicked(object sender, FilePickedEventArgs e)
        {
            if (txtDragDemo == null) return;
            txtDragDemo.Text = "FilePicked : e.FilePath = " + e.FilePath;
        }

        private void PickerDragDemo_SelectedFilePathChanged(object sender, RoutedEventArgs e)
        {
            if (txtDragDemo == null || pickerDragDemo == null) return;
            txtDragDemo.Text = string.Format(
                "SelectedFilePathChanged : SelectedFilePath = {0} · IsFileDragOver = {1}",
                pickerDragDemo.SelectedFilePath ?? "(aucun)",
                pickerDragDemo.IsFileDragOver);
        }

        private void RichTextLienCree_LinkClicked(object sender, LinkClickedEventArgs e)
        {
            if (txtLienCree == null) return;
            txtLienCree.Text = string.Format(
                "LinkClicked : e.Uri = {0} · e.Text = {1}", e.Uri, e.Text);
        }

        private void PickerLecturesDemo_FilesDropped(object sender, FilesDroppedEventArgs e)
        {
            if (txtPickerLectures == null) return;
            txtPickerLectures.Text = string.Format(
                "FilesDropped : FilePaths = [{0}] · TotalCount = {1} · WasTruncated = {2}",
                string.Join(", ", e.FilePaths), e.TotalCount, e.WasTruncated);
        }

        private void PickerLecturesDemo_SelectedFilePathChanged(object sender, RoutedEventArgs e)
        {
            if (txtPickerLectures == null || pickerLecturesDemo == null) return;
            txtPickerLectures.Text = string.Format(
                "SelectedFilePathChanged : SelectedFilePath = {0} · IsFileDragOver = {1}",
                pickerLecturesDemo.SelectedFilePath ?? "(aucun)",
                pickerLecturesDemo.IsFileDragOver);
        }

        private void BtnSimulerDepot_Click(object sender, RoutedEventArgs e)
        {
            // Simulation du dépôt, pour vérifier le veto .exe même
            // quand le glisser depuis l'Explorateur est bloqué
            // (Visual Studio en administrateur : UIPI). On lève le
            // même événement que la librairie, sur les deux cartes.
            if (sender is not Button bouton) return;
            string chemin = bouton.Tag as string == "exe"
                ? @"C:\Users\Public\Downloads\setup.exe"
                : @"C:\Users\Public\Documents\Rapport.pdf";
            foreach (FilePickerCustom? picker in new[] { pickerLecturesDemo, pickerVetoDemo, pickerPdfDemo })
            {
                picker?.RaiseEvent(new FilesDroppedEventArgs(
                    FilePickerCustom.FilesDroppedEvent, picker,
                    new[] { chemin }, 1, false));
            }
        }

        private void ColorArgsDemo_ColorChanged(object sender, ColorChangedEventArgs e)
        {
            if (txtColorArgs == null) return;
            txtColorArgs.Text = string.Format(
                "ColorChanged : OldColor = {0} → NewColor = {1}", e.OldColor, e.NewColor);
        }

        private void ColorArgsDemo_ColorConfirmed(object sender, ColorConfirmedEventArgs e)
        {
            if (txtColorArgs == null) return;
            txtColorArgs.Text = string.Format(
                "ColorConfirmed : OldColor = {0} → NewColor = {1} · OldIsEmpty = {2} · IsEmpty = {3}",
                e.OldColor, e.NewColor, e.OldIsEmpty, e.IsEmpty);
        }

        private int _circValeurPas;

        private void CircValeurDemo_ValueChanged(object sender,
            System.Windows.RoutedPropertyChangedEventArgs<double> e)
        {
            _circValeurPas++;
            if (txtCircValeur != null)
                txtCircValeur.Text = string.Format(
                    "ValueChanged : {0:0} → {1:0} ({2} pas)", e.OldValue, e.NewValue, _circValeurPas);
        }

        private void CircCurseurDemo_ValueChanged(object sender,
            System.Windows.RoutedPropertyChangedEventArgs<double> e)
        {
            if (circValeurDemo != null) circValeurDemo.Value = e.NewValue;
        }

        private void SegItemDemo_SelectionChanged(object sender, RoutedEventArgs e)
        {
            if (txtSegItem == null || segItemDemo == null) return;
            var item = segItemDemo.SelectedItem as SegmentedItem;
            txtSegItem.Text = string.Format(
                "SelectedIndex = {0} · Text = {1} · Image = {2}",
                segItemDemo.SelectedIndex,
                item?.Text ?? "(aucun)",
                item?.Image == null ? "(aucune)" : "posée");
        }

        private void TagArgsDemo_TagAdded(object sender, TagEventArgs e)
        {
            if (txtTagArgs != null)
                txtTagArgs.Text = "TagAdded : e.Tag = " + e.Tag;
        }

        private void TagArgsDemo_TagRemoved(object sender, TagEventArgs e)
        {
            if (txtTagArgs != null)
                txtTagArgs.Text = "TagRemoved : e.Tag = " + e.Tag;
        }

        private void TagArgsDemo_TagsChanged(object sender, TagsChangedEventArgs e)
        {
            if (txtTagArgs != null)
                txtTagArgs.Text = string.Format(
                    "TagsChanged : Action = {0} · AddedTags = [{1}] · RemovedTags = [{2}]",
                    e.Action, string.Join(", ", e.AddedTags),
                    string.Join(", ", e.RemovedTags));
        }

        private void BtnTagArgs_Click(object sender, RoutedEventArgs e)
        {
            if (tagArgsDemo == null || sender is not Button bouton) return;
            if (bouton.Tag as string == "add") tagArgsDemo.TryAddTag("XAML");
            else tagArgsDemo.RemoveTag("C#");
        }

        private void BtnLireSelection_Click(object sender, RoutedEventArgs e)
        {
            if (txtRtbSelection == null || rtbSelectionLectureDemo == null) return;
            txtRtbSelection.Text = string.Format(
                "SelectedText = « {0} » · HasSelection = {1} · SelectionIsBold = {2} · SelectionIsItalic = {3}",
                rtbSelectionLectureDemo.SelectedText,
                rtbSelectionLectureDemo.HasSelection,
                rtbSelectionLectureDemo.SelectionIsBold?.ToString() ?? "null (mélangé)",
                rtbSelectionLectureDemo.SelectionIsItalic?.ToString() ?? "null (mélangé)");
        }

        private void BtnRtbMethodes_Click(object sender, RoutedEventArgs e)
        {
            if (rtbMethodesDemo == null || sender is not Button bouton) return;
            string action = bouton.Tag as string ?? string.Empty;
            bool trouve = action switch
            {
                "next" => rtbMethodesDemo.FindNext(),
                "prev" => rtbMethodesDemo.FindPrevious(),
                _ => false,
            };
            if (action == "all") rtbMethodesDemo.SelectAll();
            if (action == "undo") rtbMethodesDemo.Undo();
            if (action == "redo") rtbMethodesDemo.Redo();
            if (txtRtbMethodes != null)
                txtRtbMethodes.Text = action is "next" or "prev"
                    ? string.Format("{0} : {1} · SelectedText = « {2} »",
                        action == "next" ? "FindNext()" : "FindPrevious()",
                        trouve ? "trouvé" : "pas trouvé",
                        rtbMethodesDemo.SelectedText)
                    : action + "() fait.";
        }

        private void BtnMsgResult_Click(object sender, RoutedEventArgs e)
        {
            var boite = new MessageBoxCustom
            {
                MessageText = "Result and UiLanguage demo.",
                Buttons = MessageBoxButton.OKCancel,
                UiLanguage = "en-US",
            };
            MessageBoxResult resultat = boite.ShowModal();
            if (txtMsgResult != null)
                txtMsgResult.Text = string.Format(
                    "ShowModal() a rendu {0} · Result = {1} · UiLanguage = {2}",
                    resultat, boite.Result, boite.UiLanguage);
        }

        private int _expOuvertures;
        private int _expFermetures;

        private void ExpEvenementsDemo_Expanded(object sender, RoutedEventArgs e)
        {
            _expOuvertures++;
            ActualiserExpEvenements("Expanded");
        }

        private void ExpEvenementsDemo_Collapsed(object sender, RoutedEventArgs e)
        {
            _expFermetures++;
            ActualiserExpEvenements("Collapsed");
        }

        private void ActualiserExpEvenements(string dernier)
        {
            if (txtExpEvenements != null)
                txtExpEvenements.Text = string.Format(
                    "Expanded : {0} · Collapsed : {1} · dernier : {2}",
                    _expOuvertures, _expFermetures, dernier);
        }

        private void ComboEvenementsDemo_DropDownOpened(object sender, RoutedEventArgs e)
        {
            if (txtComboEvenements != null)
                txtComboEvenements.Text = "DropDownOpened : la liste est ouverte.";
        }

        private void ComboEvenementsDemo_DropDownClosed(object sender, RoutedEventArgs e)
        {
            if (txtComboEvenements != null && comboEvenementsDemo != null)
                txtComboEvenements.Text = string.Format(
                    "DropDownClosed : choix = {0}", comboEvenementsDemo.SelectedItem ?? "(aucun)");
        }

        private void ComboEvenementsDemo_SelectionChanged(object sender, RoutedEventArgs e)
        {
            if (txtComboEvenements != null && comboEvenementsDemo != null)
                txtComboEvenements.Text = string.Format(
                    "SelectionChanged : SelectedIndex = {0} · SelectedItem = {1}",
                    comboEvenementsDemo.SelectedIndex,
                    comboEvenementsDemo.SelectedItem ?? "(aucun)");
        }

        private void DateEvenementsDemo_CalendarOpened(object sender, RoutedEventArgs e)
        {
            if (txtDateEvenements != null)
                txtDateEvenements.Text = "CalendarOpened : le calendrier est ouvert.";
        }

        private void DateEvenementsDemo_CalendarClosed(object sender, RoutedEventArgs e)
        {
            if (txtDateEvenements != null)
                txtDateEvenements.Text = "CalendarClosed : le calendrier est fermé.";
        }

        private void DateEvenementsDemo_DisplayDateChanged(object sender, RoutedEventArgs e)
        {
            if (txtDateEvenements != null && dateEvenementsDemo != null)
                txtDateEvenements.Text = string.Format(
                    "DisplayDateChanged : mois affiché = {0:yyyy-MM}",
                    dateEvenementsDemo.DisplayDate);
        }

        private void NumValeurDemo_ValueChanged(object sender,
            System.Windows.RoutedPropertyChangedEventArgs<double> e)
        {
            if (txtNumValeur != null)
                txtNumValeur.Text = string.Format(
                    "ValueChanged : {0:0} → {1:0}", e.OldValue, e.NewValue);
        }

        private void BarreValeurDemo_ValueChanged(object sender,
            System.Windows.RoutedPropertyChangedEventArgs<double> e)
        {
            if (txtBarreValeur != null)
                txtBarreValeur.Text = string.Format(
                    "ValueChanged : {0:0} → {1:0}", e.OldValue, e.NewValue);
        }

        private void BarreCurseurDemo_ValueChanged(object sender,
            System.Windows.RoutedPropertyChangedEventArgs<double> e)
        {
            if (barreValeurDemo != null) barreValeurDemo.Value = e.NewValue;
        }

        private void ToastEvenementsDemo_Opened(object sender, RoutedEventArgs e)
        {
            if (txtToastEvenements != null)
                txtToastEvenements.Text = "Opened : le toast est affiché.";
        }

        private void ToastEvenementsDemo_Click(object sender, RoutedEventArgs e)
        {
            if (txtToastEvenements != null)
                txtToastEvenements.Text = "Click : tu as cliqué le toast.";
        }

        private void ToastEvenementsDemo_Closed(object sender, RoutedEventArgs e)
        {
            if (txtToastEvenements != null)
                txtToastEvenements.Text = "Closed : le toast a disparu.";
        }

        private void BtnToastEvenements_Click(object sender, RoutedEventArgs e)
        {
            if (toastEvenementsDemo != null) toastEvenementsDemo.IsOpen = true;
        }

        private void BtnGenTemoin_Click(object sender, RoutedEventArgs e)
        {
            // Bouton afficher / cacher le témoin du Generator
            // (Samuel, 2026-12-16 : exactement ce qu'il voulait).
            if (genTemoinZone == null || btnGenTemoin == null) return;
            bool visible = genTemoinZone.Visibility == Visibility.Visible;
            genTemoinZone.Visibility = visible ? Visibility.Collapsed : Visibility.Visible;
            btnGenTemoin.Content = visible ? "Afficher le témoin" : "Cacher le témoin";
        }

        private void BtnLireTheme_Click(object sender, RoutedEventArgs e)
        {
            if (txtLireTheme == null) return;
            txtLireTheme.Text = string.Format(
                "CurrentName = {0} · Current.Name = {1} · Themes = [{2}]",
                ThemeManager.CurrentName ?? "(aucun)",
                ThemeManager.Current?.Name ?? "(aucun)",
                string.Join(", ", ThemeManager.Themes.Keys));
        }

        private int _silencieuxDataCompteur;
        private int _silencieuxSliderCompteur;
        private int _silencieuxPriorite = 1;

        private void SliderSilencieuxDemo_ValueChanged(object sender,
            System.Windows.RoutedPropertyChangedEventArgs<double> e)
        {
            _silencieuxSliderCompteur++;
            ActualiserSilencieuxDemo();
        }

        private void BtnPoseDataSilencieuse_Click(object sender, RoutedEventArgs e)
        {
            if (btnSilencieuxDemo == null || sliderSilencieuxDemo == null
                || sender is not Button bouton) return;
            _silencieuxPriorite = _silencieuxPriorite == 1 ? 5 : 1;
            double valeur = sliderSilencieuxDemo.Value < 50 ? 80 : 20;
            void Poser()
            {
                DataHelper.SetDataValue(btnSilencieuxDemo, "priorite",
                    _silencieuxPriorite.ToString(CultureInfo.InvariantCulture));
                sliderSilencieuxDemo.Value = valeur;
            }
            if (bouton.Tag as string == "silencieux")
            {
                using (SilentUpdate.Begin()) Poser();
            }
            else
            {
                Poser();
            }
            ActualiserSilencieuxDemo();
        }

        private void SilencieuxDemo_DataChanged(object? sender, DataChangedEventArgs e)
        {
            if (e.Element != btnSilencieuxDemo) return;
            _silencieuxDataCompteur++;
            ActualiserSilencieuxDemo();
        }

        private void ActualiserSilencieuxDemo()
        {
            if (txtSilencieuxDemo == null || btnSilencieuxDemo == null
                || sliderSilencieuxDemo == null) return;
            txtSilencieuxDemo.Text = string.Format(
                "priorite = {0} · Value = {1:0} · DataChanged reçus : {2} · ValueChanged du curseur : {3}",
                DataHelper.GetDataValue(btnSilencieuxDemo, "priorite") ?? "(aucune)",
                sliderSilencieuxDemo.Value, _silencieuxDataCompteur, _silencieuxSliderCompteur);
        }


        public record Categorie(string Nom);

        // v56 : objets des cartes ComboBox SelectedValuePath /
        // SelectedValue (Id = la valeur extraite) et ListBox
        // ItemBadgeTextPath (TexteBadge = la pastille de la ligne).
        public record CategorieId(int Id, string Nom);
        public record ElementBadge(string Nom, string? TexteBadge);
        public record Tache(string Nom, string Statut);
    }

    // Sélecteur de la carte HeaderTemplateSelector (ExpanderCustom) :
    // en-tête court (8 caractères ou moins) = modèle simple, sinon
    // modèle accentué. Exemple consommateur ordinaire.
    public sealed class SelecteurEnTeteLongueur : DataTemplateSelector
    {
        public DataTemplate? Court { get; set; }
        public DataTemplate? Long { get; set; }

        public override DataTemplate? SelectTemplate(object item, DependencyObject container)
            => item is string texte && texte.Length > 8 ? Long : Court;
    }
}
