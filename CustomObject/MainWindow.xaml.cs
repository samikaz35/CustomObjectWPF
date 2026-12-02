using System;
using System.Collections.Generic;
using System.Reflection;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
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
            "Home", "ButtonCustom", "CheckBoxCustom", "ToggleSwitchCustom",
            "CardCustom", "SliderCustom", "ListBoxCustom", "TextBoxCustom",
            "PasswordBoxCustom", "PasswordRevealCustom", "SearchBoxCustom",
            "NumericUpDownCustom", "ComboBoxCustom",
            "RadioButtonCustom", "ProgressBarCustom", "CircularProgressBarCustom",
            "DatePickerCustom", "TabControlCustom", "ExpanderCustom",
            "RatingCustom", "FilePickerCustom", "ColorPickerCustom",
            "TimePickerCustom", "TagBoxCustom", "ToastCustom", "AutoCompleteBoxCustom",
            "SegmentedControlCustom", "ScrollViewerCustom",
            "RangeSliderCustom", "PaginationCustom", "DividerCustom", "RichTextBoxCustom",
            "Themes", "Data",
            "Neon", "Rounded corners", "Badge", "Border", "Watermark", "Hover", "Scrollbar", "Generator"
        };
        // Sections de la barre latérale (v49) : une liste par section,
        // au lieu d'une seule liste plate (v37-v48).
        private static readonly string[] _navControles =
        {
            "ButtonCustom", "CheckBoxCustom", "ToggleSwitchCustom", "CardCustom",
            "SliderCustom", "ListBoxCustom", "TextBoxCustom", "PasswordBoxCustom",
            "PasswordRevealCustom", "SearchBoxCustom", "NumericUpDownCustom", "ComboBoxCustom",
            "RadioButtonCustom", "ProgressBarCustom", "CircularProgressBarCustom", "DatePickerCustom",
            "TabControlCustom", "ExpanderCustom", "RatingCustom", "FilePickerCustom",
            "ColorPickerCustom", "TimePickerCustom", "TagBoxCustom", "ToastCustom",
            "AutoCompleteBoxCustom", "SegmentedControlCustom", "ScrollViewerCustom", "RangeSliderCustom",
            "PaginationCustom", "DividerCustom",
            // RichTextBoxCustom : oublié dans _navControles à la v51
            // (il était dans _navItems, dans l'index et dans les pages
            // partagées) — rajouté à la v52.
            "RichTextBoxCustom"
        };
        private static readonly string[] _navSystemes = { "Themes", "Data" };
        private static readonly string[] _navPartages = { "Neon", "Rounded corners", "Badge", "Border", "Watermark", "Hover", "Scrollbar" };
        private readonly string[] _navGenerateur = { "Generator" };

        // Entrée de navigation (v52) : Cle = le nom stable (anglais) de la
        // page, Nom = l'affichage dans la langue courante. La ListBox
        // affiche Nom (DisplayMemberPath) et la sélection donne Cle.
        private readonly record struct EntreeNav(string Cle, string Nom);

        // Choix de thème (v52) : Cle = la clé du registre ("Light"...),
        // Nom = l'affichage dans la langue courante.
        private readonly record struct ChoixTheme(string Cle, string Nom);

        private static string NomPage(string cle) => cle switch
        {
            "Home" => LanguageManager.Get("nav_home"),
            "Neon" => LanguageManager.Get("nav_neon"),
            "Rounded corners" => LanguageManager.Get("nav_coins"),
            "Badge" => LanguageManager.Get("nav_badge"),
            "Border" => LanguageManager.Get("nav_bordure"),
            "Data" => LanguageManager.Get("nav_data"),
            "Watermark" => LanguageManager.Get("nav_watermark"),
            "Hover" => LanguageManager.Get("nav_hover"),
            "Scrollbar" => LanguageManager.Get("nav_scrollbar"),
            "Themes" => LanguageManager.Get("nav_themes"),
            "Generator" => LanguageManager.Get("nav_generator"),
            _ => cle,
        };

        private List<EntreeNav> EntreesNav(string[] cles) =>
            cles.Select(cle => new EntreeNav(cle, NomPage(cle))).ToList();

        private List<ChoixTheme> ThemesChoix() =>
            ThemeManager.Themes.Keys.Select(cle => new ChoixTheme(cle, LanguageManager.Get("theme_" + cle))).ToList();

        private static string CleTableFiltre(string cle) => cle switch
        {
            "Active" => "seg_actifs",
            "Archived" => "seg_archives",
            _ => "seg_tous",
        };

        // Index de recherche (v37) : une entrée par contrôle + une par
        // propriété (titre de carte). Piloté par les données : pour ajouter
        // un contrôle, on ajoute son nom dans _navItems ET une ligne ici
        // (voir VITRINE.md). Les titres viennent des cartes TitrePropriete.
        private readonly record struct EntreeRecherche(string Controle, string Propriete)
        {
            // v58 : l'affichage utilise le nom traduit de la page
            // (NomPage), pas la clé interne (« Survol » en français,
            // plus « Hover »).
            public string Affichage => Propriete.Length == 0 ? NomPage(Controle) : Propriete + " — " + NomPage(Controle);
        }

        private static List<EntreeRecherche> ConstruireIndexRecherche()
        {
            var index = new List<EntreeRecherche>();
            void Ajouter(string controle, params string[] proprietes)
            {
                index.Add(new EntreeRecherche(controle, string.Empty));
                foreach (string p in proprietes) index.Add(new EntreeRecherche(controle, p));
            }
            Ajouter("ButtonCustom", "IsSelected", "SelectedBackground", "SelectedForeground", "SelectedBorderBrush", "CornerRadius", "HoverBackground", "PressedBackground", "Neon", "NeonColor", "NeonRadius", "IsEnabled", "Icon", "IconWidth", "IconSpacing", "IconPosition", "IconColor", "IsLoading", "LoadingColor", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("CheckBoxCustom", "IsChecked", "CheckColor", "BoxSize", "BoxSpacing", "BorderHover", "CornerRadius", "Neon", "NeonColor", "NeonRadius", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("ToggleSwitchCustom", "IsChecked", "InvertOnOff", "OnBrush", "OffBrush", "ThumbBrush", "OnTrackImage", "OffTrackImage", "OnThumbImage", "OffThumbImage", "OnContent", "OffContent", "Neon", "NeonColor", "NeonRadius", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("CardCustom", "Title", "TitleFontSize", "TitleForeground", "HeaderBackground", "CornerRadius", "Neon", "NeonColor", "NeonRadius", "TitleFontWeight", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("SliderCustom", "DragCompleted", "Minimum", "Maximum", "TrackBrush", "ThumbBrush", "TrackHeight", "ThumbSize", "TrackCornerRadius", "ThumbCornerRadius", "CornerRadius", "Neon", "NeonColor", "NeonRadius", "ValueTooltip", "ValueTooltipFormat", "ValueTooltipBackground", "ValueTooltipForeground", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("ListBoxCustom", "ItemBadgeTextPath", "ItemHoverBackground", "SelectedItemBackground", "SelectedItemForeground", "SelectedItemBorderBrush", "CornerRadius", "ItemCornerRadius", "SelectedItem", "EmptyText", "ScrollBarThumbBrush", "ScrollBarTrackBrush", "ScrollBarHoverBrush", "ScrollBarPressedBrush", "ScrollBarWidth", "ScrollBarCornerRadius", "ScrollBarOpacity", "ShowArrowButtons", "ScrollBarTrackCornerRadius", "ScrollBarArrowBackground", "ScrollBarArrowHoverBackground", "ScrollBarArrowForeground", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("TextBoxCustom", "Watermark", "WatermarkColor", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "MaxLength", "ShowClearButton", "ClearIconColor", "ClearIconHoverBackground", "ClearIcon", "ClearIconHoverColor", "InputMask", "IsValid", "ErrorMessage", "ErrorBorderBrush", "ErrorBorderThickness", "ErrorForeground", "ShowErrorMessage", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("PasswordBoxCustom", "Watermark", "WatermarkColor", "PasswordChar", "MaxLength", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "CustomRegex", "IsValid", "IsRegexValid", "RegexError");
            Ajouter("PasswordRevealCustom", "IsPasswordRevealed", "RevealOnHover", "Watermark", "WatermarkColor", "PasswordChar", "EyeColor", "EyeHoverColor", "EyeWidth", "RevealImage", "HideImage", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "MaxLength", "ShowPasswordStrength", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "MinimumStrength", "IsStrongEnough", "CustomRegex", "IsValid", "IsRegexValid", "RegexError");
            Ajouter("SearchBoxCustom", "Watermark", "WatermarkColor", "IconColor", "ClearIconColor", "IconHoverColor", "ClearIconHoverColor", "SearchIconHoverBackground", "ClearIconHoverBackground", "SearchIcon", "ClearIcon", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "SearchIconClicked", "ItemsSource", "DisplayMemberPath", "FilterMode", "MaxSuggestions", "IsDropDownOpen", "MaxDropDownHeight", "SuggestionBackground", "SuggestionForeground", "SelectedSuggestionBackground", "SelectedSuggestionForeground", "SuggestionChosen", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "DropdownBackground", "DropdownBorderBrush", "DropdownBorderThickness", "DropdownCornerRadius", "SuggestionHoverBackground", "SuggestionHoverForeground", "ScrollBarThumbBrush", "ScrollBarTrackBrush", "ScrollBarHoverBrush", "ScrollBarPressedBrush", "ScrollBarWidth", "ScrollBarCornerRadius", "ScrollBarOpacity", "ShowArrowButtons", "ScrollBarTrackCornerRadius", "ScrollBarArrowBackground", "ScrollBarArrowHoverBackground", "ScrollBarArrowForeground");
            Ajouter("NumericUpDownCustom", "Value", "Minimum", "Maximum", "Increment", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "Format", "Symbols", "ShowUpDownButtons", "IsMouseWheelEnabled", "ShowButtonsOnHover", "Prefix", "Suffix", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("ComboBoxCustom", "Text", "SelectedIndex", "SelectedValue", "SelectedValuePath", "ItemsSource", "IsDropDownOpen", "IsEditable", "Placeholder", "PlaceholderColor", "DisplayMemberPath", "MaxDropDownHeight", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "SelectedItem", "SelectedItemBackground", "SelectedItemForeground", "SelectedItemBorderBrush", "ScrollBarThumbBrush", "ScrollBarTrackBrush", "ScrollBarHoverBrush", "ScrollBarPressedBrush", "ScrollBarWidth", "ScrollBarCornerRadius", "ScrollBarOpacity", "ShowArrowButtons", "ScrollBarTrackCornerRadius", "ScrollBarArrowBackground", "ScrollBarArrowHoverBackground", "ScrollBarArrowForeground", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("RadioButtonCustom", "GroupName", "CheckColor", "BoxSize", "BoxSpacing", "Neon", "BorderHover", "HoverBackground", "NeonColor", "NeonRadius", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("ProgressBarCustom", "IsIndeterminate", "ShowPercentage", "Maximum", "FillBrush", "TrackBrush", "BarHeight", "CornerRadius", "Neon", "Minimum", "PercentageForeground", "NeonColor", "NeonRadius", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("CircularProgressBarCustom", "ShowPercentage", "PercentageForeground", "Minimum", "Maximum", "FillBrush", "TrackBrush", "RingThickness", "StartAngle", "Neon", "NeonColor", "NeonRadius", "IsIndeterminate", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("DatePickerCustom", "DateFormat", "SelectedDate", "FirstDayOfWeek", "Watermark", "CalendarIconColor", "CalendarBackground", "Neon", "DisplayDate", "WatermarkColor", "CornerRadius", "FocusedBorderBrush", "IsDropDownOpen", "NeonColor", "NeonRadius", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("TabControlCustom", "TabPosition", "SelectedTabBackground", "Neon", "TabHeight", "TabBackground", "TabFontWeight", "SelectedTabBorderBrush", "TabSpacing", "TabCornerRadius", "CornerRadius", "SelectedTabForeground", "UnselectedTabBackground", "UnselectedTabForeground", "TabBorderBrush", "ContentBackground", "ContentBorderBrush", "TabPadding", "TabFontSize", "NeonColor", "NeonRadius");
            Ajouter("ExpanderCustom", "HeaderHoverBackground", "FocusedBorderBrush", "IsExpanded", "ExpandDirection", "HeaderBackground", "ArrowColor", "Neon", "HeaderForeground", "HeaderFontSize", "HeaderFontWeight", "ContentPadding", "CornerRadius", "NeonColor", "NeonRadius", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("RatingCustom", "IconColor", "FilledBrush", "EmptyBrush", "HoverBrush", "AllowHalfIcons", "IsReadOnly", "Maximum", "IconSize", "IconSpacing", "Neon", "IconShape", "BorderBrush", "BorderThickness", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("FilePickerCustom", "UiLanguage", "SelectedFilePath", "Filter", "Mode", "DialogTitle", "ButtonContent", "Watermark", "WatermarkColor", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "HoverBackground", "HoverBorderBrush", "ButtonBackground", "ButtonHoverBackground", "ButtonForeground", "IsEditable", "InitialDirectory", "DefaultExt", "AddExtension", "ShowTextBox", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("ColorPickerCustom", "AllowEmpty", "IsEmpty", "ColorConfirmed", "DropDownOpened", "DropDownClosed", "SelectedColor", "PresetColors", "IsDropDownOpen", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "HexWatermark", "HexWatermarkColor", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "DropdownBackground", "DropdownBorderBrush", "DropdownBorderThickness", "DropdownCornerRadius", "PresetSwatchSize", "PresetSwatchSpacing", "PresetSwatchCornerRadius", "PresetSwatchBorderBrush", "PresetSwatchHoverBorderBrush");
            Ajouter("TimePickerCustom", "DropDownOpened", "DropDownClosed", "SelectedTime", "TimeFormat", "Watermark", "WatermarkColor", "CornerRadius", "FocusedBorderBrush", "ClockIconColor", "PopupBackground", "IsDropDownOpen", "MinuteStep", "Neon", "NeonColor", "NeonRadius", "TimeChanged", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "PopupForeground", "MillisecondStep", "HoverBackground", "HoverBorderBrush", "ClockButtonHoverBackground", "ButtonCornerRadius");
            Ajouter("TagBoxCustom", "TagsChanged", "Tags", "Watermark", "WatermarkColor", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "TagBackground", "TagForeground", "TagCornerRadius", "TagSpacing", "AllowDuplicates", "MaxTags", "TagAdded", "TagRemoved", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "ScrollBarThumbBrush", "ScrollBarTrackBrush", "ScrollBarHoverBrush", "ScrollBarPressedBrush", "ScrollBarWidth", "ScrollBarCornerRadius", "ScrollBarOpacity", "ShowArrowButtons", "ScrollBarTrackCornerRadius", "ScrollBarArrowBackground", "ScrollBarArrowHoverBackground", "ScrollBarArrowForeground");
            Ajouter("ToastCustom", "Type", "Show", "Title", "Message", "IsOpen", "Duration", "ShowProgressBar", "Position", "ShowCloseButton", "TitleForeground", "MessageForeground", "CornerRadius", "Neon", "ProgressBarBrush", "ProgressBarHeight", "Click", "Closed", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "ProgressTrackBrush", "ProgressBarCornerRadius", "Host");
            Ajouter("AutoCompleteBoxCustom", "DropDownOpened", "DropDownClosed", "ItemsSource", "DisplayMemberPath", "FilterMode", "MaxSuggestions", "IsDropDownOpen", "SuggestionSelected", "Watermark", "WatermarkColor", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "SuggestionBackground", "SuggestionForeground", "SelectedSuggestionBackground", "SelectedSuggestionForeground", "MaxDropDownHeight", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "DropdownBackground", "DropdownBorderBrush", "DropdownBorderThickness", "DropdownCornerRadius", "SuggestionHoverBackground", "SuggestionHoverForeground", "ScrollBarThumbBrush", "ScrollBarTrackBrush", "ScrollBarHoverBrush", "ScrollBarPressedBrush", "ScrollBarWidth", "ScrollBarCornerRadius", "ScrollBarOpacity", "ShowArrowButtons", "ScrollBarTrackCornerRadius", "ScrollBarArrowBackground", "ScrollBarArrowHoverBackground", "ScrollBarArrowForeground");
            Ajouter("SegmentedControlCustom", "ItemsSource", "SelectedItem", "SelectedIndex", "DisplayMemberPath", "SelectedBackground", "SelectedForeground", "CornerRadius", "SegmentSpacing", "Orientation", "HoverBackground", "Neon", "SelectionChanged", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "ImageSize", "ImageSpacing", "SegmentedItem");
            Ajouter("ScrollViewerCustom", "CornerRadius", "ScrollBarThumbBrush", "ScrollBarTrackBrush", "ScrollBarHoverBrush", "ScrollBarPressedBrush", "ScrollBarWidth", "ScrollBarCornerRadius", "ScrollBarOpacity", "ShowArrowButtons", "ScrollBarTrackCornerRadius", "ScrollBarArrowBackground", "ScrollBarArrowHoverBackground", "ScrollBarArrowForeground");
            Ajouter("RangeSliderCustom", "DragCompleted", "Minimum", "Maximum", "LowerValue", "UpperValue", "FillBrush", "TrackBrush", "ThumbBrush", "ThumbSize", "Orientation", "CornerRadius", "Neon", "NeonColor", "NeonRadius", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "ValueTooltip", "ValueTooltipFormat", "ValueTooltipBackground", "ValueTooltipForeground", "ValueTooltipCombined", "ShowValuesLabel", "SmallChange", "LargeChange");
            Ajouter("PaginationCustom", "CurrentPage", "TotalPages", "ShowFirstLastButtons", "ShowPreviousNextButtons", "MaxVisiblePages", "SelectedBackground", "SelectedForeground", "CornerRadius", "ButtonSpacing", "Neon", "PageChanged", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "PageButtonWidth", "PageButtonHeight", "PageButtonBackground", "PageButtonForeground", "PageButtonBorderBrush");
            Ajouter("DividerCustom", "CornerRadius", "Thickness", "LineBrush", "LineStyle", "LinePattern", "Text", "TextForeground", "Spacing", "Orientation", "TextSpacing", "TextCornerRadius", "TextBackground");
            Ajouter("RichTextBoxCustom", "SilentUpdate", "Text", "Document", "ShowToolbar", "MarkdownPreview", "MarkdownBlockEditingEnabled", "Zoom", "SearchText", "WordCount", "CharacterCount", "IsReadOnly", "SpellCheckEnabled", "UiLanguage", "CornerRadius", "FocusedBorderBrush", "Watermark", "WatermarkColor", "Neon", "NeonColor", "NeonRadius", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "ToolbarBackground", "ToolbarButtonBackground", "ToolbarButtonHoverBackground", "ToolbarButtonPressedBackground", "ToolbarButtonActiveBackground", "ToolbarButtonForeground", "ToolbarButtonCornerRadius", "ShowStatusBar", "ToolbarDropDownBackground", "ToolbarDropDownForeground", "ToolbarDropDownBorderBrush");
            Ajouter("Themes", "Theme", "ThemeManager", "ApplyTheme", "RegisterTheme", "CloneTheme", "ThemeChanged");
            Ajouter("Data", "Data", "GetDataValue", "SetDataValue", "FindByData", "DataChanged");
            Ajouter("Neon", "Neon", "NeonColor", "NeonRadius", "NeonHelper");
            Ajouter("Rounded corners", "CornerRadius", "TabCornerRadius", "TrackCornerRadius", "ThumbCornerRadius", "TextCornerRadius", "ScrollBarCornerRadius");
            Ajouter("Badge", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("Border", "BorderBrush", "BorderThickness", "FocusedBorderBrush");
            Ajouter("Watermark", "Watermark", "WatermarkColor", "Placeholder");
            Ajouter("Hover", "HoverBackground", "HoverBorderBrush", "ButtonHoverBackground", "ItemHoverBackground", "BorderHover", "HeaderHoverBackground", "HoverBrush", "ShowButtonsOnHover", "RevealOnHover", "PresetSwatchHoverBorderBrush", "SuggestionHoverBackground", "ToolbarButtonHoverBackground", "ScrollBarHoverBrush");
            Ajouter("Scrollbar", "ScrollBarThumbBrush", "ScrollBarTrackBrush", "ScrollBarHoverBrush", "ScrollBarPressedBrush", "ScrollBarWidth", "ScrollBarCornerRadius", "ScrollBarOpacity", "ShowArrowButtons", "ScrollBarTrackCornerRadius", "ScrollBarArrowBackground", "ScrollBarArrowHoverBackground", "ScrollBarArrowForeground");
            Ajouter("Generator", "XAML", "C#", "Properties", "Editor");
            return index;
        }

        private readonly List<EntreeRecherche> _indexRecherche = ConstruireIndexRecherche();
        private List<EntreeRecherche> _suggestionsCourantes = new();

        private readonly Dictionary<string, UIElement> _pages = new();
        private string _pageCourante = "Home";

        // v54 (V15) : initialisations différées. Le XAML est inchangé
        // (les 42 pages sont toujours instanciées par le BAML au
        // démarrage), mais la préparation propre à chaque page —
        // ItemsSource des démos, images, câblages des playgrounds,
        // blocs de code — n'est faite qu'à sa première visite
        // (InitialiserPageSiPremiereVisite / RemplirCodesCopierColler),
        // juste avant que ShowPage l'affiche. L'état initial vu par
        // l'utilisateur est le même qu'avant ; seul le moment change.
        private readonly HashSet<string> _pagesInitialisees = new();
        private readonly Dictionary<string, string> _langueCodesParPage = new();

        // Langue (v52) : les clés anglaises stables des choix courants,
        // pour reconstruire les affichages traduits sans perdre la sélection.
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
            // Navigation (v52) : les listes affichent le nom traduit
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
            lstSuggestions.SelectionChanged += Suggestions_SelectionChanged;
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
            // appelé par ShowPage et AppliquerLangue) — plus de
            // remplissage des 70 blocs au démarrage.
            // Thèmes : Clair, Sombre, Vert et Coucher de soleil sont
            // fournis par ThemeManager (v53) ; le thème Sombre est
            // appliqué au démarrage pour que la zone de démo de la
            // page Thèmes soit habillée tout de suite.
            ThemeManager.ApplyTheme("Dark");
            ActualiserThemeActuel();
            AppliquerItemHoverNav();
            // Sélecteur de thème (v52) : les noms affichés suivent la
            // langue, la sélection reste la clé du registre (Light...).
            // Branché en code sur SelectionChanged (v54 : l'événement
            // existe maintenant sur ComboBoxCustom).
            ReconstruireThemesCombo();
            themeCombo.SelectionChanged += (s, e) => AppliquerThemeChoisi();
            // Sélecteur de langue (v52) : les noms sont les clés du
            // registre ("English", "Français" — chacun dans sa langue).
            // Anglais par défaut (décision de Samuel).
            languageCombo.ItemsSource = new[] { "English", "Français" };
            languageCombo.SelectedItem = LanguageManager.Current ?? "English";
            languageCombo.SelectionChanged += (s, e) => AppliquerLangueChoisie();
            // Langue (v52) : la bascule reconstruit les affichages posés
            // en C# (les {DynamicResource} du XAML suivent tout seuls).
            // Anglais par défaut (décision de Samuel).
            LanguageManager.LanguageChanged += (s, e) => AppliquerLangue();
            AppliquerLangue();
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
            // v54 (V15) : un bloc de code ne dépend que de la langue
            // (chaînes littérales + LanguageManager.Get). On ne
            // remplit que la page demandée, et seulement si la
            // langue a changé depuis son dernier remplissage : au
            // démarrage et à chaque bascule FR/EN, les pages cachées
            // ne paient plus pour des blocs invisibles. ShowPage et
            // AppliquerLangue appellent ceci pour la page affichée,
            // donc le bloc vu est toujours à jour.
            if (_langueCodesParPage.TryGetValue(page, out string? langueRemplie)
                && langueRemplie == LanguageManager.Current)
                return;
            _langueCodesParPage[page] = LanguageManager.Current;
            switch (page)
            {
                case "ButtonCustom":
                    code_ButtonCustom.Text = LanguageManager.Get("b0013");
                    codeCS_ButtonCustom.Text = LanguageManager.Get("t1340");
                    break;
                case "CheckBoxCustom":
                    code_CheckBoxCustom.Text = LanguageManager.Get("b0014");
                    codeCS_CheckBoxCustom.Text = LanguageManager.Get("b0003");
                    break;
                case "ToggleSwitchCustom":
                    code_ToggleSwitchCustom.Text = LanguageManager.Get("t0924");
                    codeCS_ToggleSwitchCustom.Text = LanguageManager.Get("t1341");
                    break;
                case "CardCustom":
                    code_CardCustom.Text = LanguageManager.Get("t0925");
                    codeCS_CardCustom.Text = LanguageManager.Get("t1342");
                    break;
                case "SliderCustom":
                    code_SliderCustom.Text = @"<custom:SliderCustom Value=""30"" Minimum=""0"" Maximum=""100"" TrackBrush=""#FF555555""
                     ThumbBrush=""#FF00D1FF"" TrackHeight=""6"" ThumbSize=""18""
                     TrackCornerRadius=""1000"" ThumbCornerRadius=""1000"" CornerRadius=""6""
                     ValueTooltip=""True"" ValueTooltipFormat=""0.##"" ValueTooltipBackground=""#FF333333"" ValueTooltipForeground=""White""
                     BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                     Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"" DragCompleted=""MonSlider_DragCompleted"" />";
                    codeCS_SliderCustom.Text = LanguageManager.Get("b0010");
                    break;
                case "ListBoxCustom":
                    code_ListBoxCustom.Text = LanguageManager.Get("t0926");
                    codeCS_ListBoxCustom.Text = @"var liste = new ListBoxCustom();
liste.ItemsSource = new[] { ""Documents"", ""Images"", ""Code"" };
liste.SelectedItem = ""Code"";
liste.ItemBadgeTextPath = ""TexteBadge""; // pastille par ligne (v56)
liste.ItemHoverBackground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(""#FFBBDEFB"")); // survol visible (v58)
liste.SelectionChanged += (s, e) => AfficherChoix(liste.SelectedItem);";
                    break;
                case "TextBoxCustom":
                    code_TextBoxCustom.Text = @"<custom:TextBoxCustom Text=""Bonjour"" Watermark=""Tape ton nom..."" WatermarkColor=""#FF808080""
                      CornerRadius=""10"" FocusedBorderBrush=""DarkBlue"" MaxLength=""0""
                      Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                      ShowClearButton=""True"" ClearIcon=""Images/x.png"" ClearIconColor=""Black""
                      ClearIconHoverColor=""Red"" ClearIconHoverBackground=""#FFEEEEEE""
                      InputMask=""\d{3}-\d{3}-\d{4}"" ErrorMessage=""Format : 514-555-1234""
                      ErrorBorderBrush=""Red"" ErrorBorderThickness=""3"" ErrorForeground=""Red"" ShowErrorMessage=""True""
                      BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White"" />";
                    codeCS_TextBoxCustom.Text = @"var champ = new TextBoxCustom();
champ.Text = ""Bonjour"";
champ.Watermark = ""Tape ton nom..."";
champ.InputMask = @""\d{3}-\d{3}-\d{4}"";
champ.TextChanged += (s, e) => VerifierChamp(champ.IsValid);";
                    break;
                case "PasswordBoxCustom":
                    code_PasswordBoxCustom.Text = LanguageManager.Get("b0018");
                    codeCS_PasswordBoxCustom.Text = LanguageManager.Get("t1343");
                    break;
                case "PasswordRevealCustom":
                    code_PasswordRevealCustom.Text = LanguageManager.Get("b0019");
                    codeCS_PasswordRevealCustom.Text = LanguageManager.Get("t1344");
                    break;
                case "SearchBoxCustom":
                    code_SearchBoxCustom.Text = LanguageManager.Get("b0021");
                    codeCS_SearchBoxCustom.Text = LanguageManager.Get("b0008");
                    break;
                case "NumericUpDownCustom":
                    code_NumericUpDownCustom.Text = @"<custom:NumericUpDownCustom Value=""{Binding Quantite}"" Minimum=""0"" Maximum=""100"" Increment=""1"" Format=""C2""
                            Symbols=""PlusMinus"" ShowUpDownButtons=""True"" IsMouseWheelEnabled=""True""
                            ShowButtonsOnHover=""False""
                            CornerRadius=""10"" FocusedBorderBrush=""DarkBlue""
                            Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                            Prefix=""$"" Suffix=""kg""
                            BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                            ValueChanged=""MonNombre_ValueChanged"" />";
                    codeCS_NumericUpDownCustom.Text = LanguageManager.Get("t1345");
                    break;
                case "ComboBoxCustom":
                    code_ComboBoxCustom.Text = LanguageManager.Get("b0015");
                    codeCS_ComboBoxCustom.Text = @"var combo = new ComboBoxCustom();
combo.ItemsSource = new[] { ""Documents"", ""Images"", ""Code"" };
combo.SelectedItem = ""Code"";
combo.SelectedIndex = 0; // ou combo.SelectedValue = 20 avec SelectedValuePath = ""Id"" (v56)
combo.Text = ""Images""; // texte bindable (v58) : éditable = frappe, sinon choix par texte
combo.SelectionChanged += (s, e) => AfficherChoix(combo.SelectedItem);";
                    break;
                case "RadioButtonCustom":
                    code_RadioButtonCustom.Text = @"<custom:RadioButtonCustom Content=""Petit"" GroupName=""Taille"" IsChecked=""True""
                           CheckColor=""Black"" BoxSize=""16"" BoxSpacing=""5"" BorderHover=""#FF2997DE"" HoverBackground=""LightSkyBlue""
                           BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                           Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"" />";
                    codeCS_RadioButtonCustom.Text = LanguageManager.Get("b0005");
                    break;
                case "ProgressBarCustom":
                    code_ProgressBarCustom.Text = @"<custom:ProgressBarCustom Value=""42"" Minimum=""0"" Maximum=""100""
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
                    code_CircularProgressBarCustom.Text = @"<custom:CircularProgressBarCustom Value=""42"" Minimum=""0"" Maximum=""100""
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
                    code_DatePickerCustom.Text = LanguageManager.Get("b0016");
                    codeCS_DatePickerCustom.Text = @"var date = new DatePickerCustom();
date.SelectedDate = new DateTime(2026, 12, 25);
date.DateFormat = ""dd/MM/yyyy"";
DateTime? choisie = date.SelectedDate; // null = pas de date
// SelectedDate est TwoWay par défaut : SelectedDate=""{Binding MaDate}"" suffit (v56)
// DisplayDate suit SelectedDate ; une pose explicite gagne jusqu'au prochain changement de SelectedDate (v56)";
                    break;
                case "TabControlCustom":
                    code_TabControlCustom.Text = LanguageManager.Get("t0927");
                    codeCS_TabControlCustom.Text = LanguageManager.Get("b0011");
                    break;
                case "ExpanderCustom":
                    code_ExpanderCustom.Text = LanguageManager.Get("t0928");
                    codeCS_ExpanderCustom.Text = LanguageManager.Get("t1346");
                    break;
                case "RatingCustom":
                    code_RatingCustom.Text = @"<custom:RatingCustom Value=""3"" Maximum=""5"" AllowHalfIcons=""False""
                     IsReadOnly=""False"" IconSize=""24"" IconSpacing=""4"" IconShape=""Star""
                     IconColor=""Red"" FilledBrush=""Gold"" EmptyBrush=""#FFD3D3D3"" HoverBrush=""Orange""
                     BorderBrush=""Red"" BorderThickness=""2""
                     BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                     Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                     ValueChanged=""Rating_ValueChanged"" />";
                    codeCS_RatingCustom.Text = LanguageManager.Get("b0007");
                    break;
                case "FilePickerCustom":
                    code_FilePickerCustom.Text = LanguageManager.Get("b0017");
                    codeCS_FilePickerCustom.Text = LanguageManager.Get("b0004");
                    break;
                case "ColorPickerCustom":
                    code_ColorPickerCustom.Text = @"<custom:ColorPickerCustom SelectedColor=""Red"" IsDropDownOpen=""False""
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
                    code_TimePickerCustom.Text = LanguageManager.Get("b0022");
                    codeCS_TimePickerCustom.Text = @"var heure = new TimePickerCustom();
heure.SelectedTime = new TimeSpan(14, 30, 0);
heure.TimeFormat = ""HH:mm"";
heure.TimeChanged += (s, e) => AfficherHeure(e.NewValue);
heure.DropDownOpened += (s, e) => Journal(""); // liste ouverte (v56)
heure.DropDownClosed += (s, e) => Journal(""); // liste fermée (v56)";
                    break;
                case "TagBoxCustom":
                    code_TagBoxCustom.Text = @"<custom:TagBoxCustom Watermark=""Ajoute un tag..."" WatermarkColor=""#FF808080""
                     CornerRadius=""10"" FocusedBorderBrush=""DarkBlue""
                     TagBackground=""#FFD6EAF8"" TagForeground=""#FF1A5276""
                     ScrollBarThumbBrush=""#FFC8C8C8"" ScrollBarTrackBrush=""#FFF0F0F0"" ScrollBarHoverBrush=""#FFA8A8A8"" ScrollBarPressedBrush=""#FF808080""
                     ScrollBarWidth=""12"" ScrollBarCornerRadius=""6"" ScrollBarOpacity=""1"" ShowArrowButtons=""False""
                     ScrollBarTrackCornerRadius=""6"" ScrollBarArrowBackground=""Transparent"" ScrollBarArrowHoverBackground=""#FFA8A8A8"" ScrollBarArrowForeground=""#FFC8C8C8""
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
                    code_ToastCustom.Text = LanguageManager.Get("t0929");
                    codeCS_ToastCustom.Text = LanguageManager.Get("t1347");
                    break;
                case "AutoCompleteBoxCustom":
                    code_AutoCompleteBoxCustom.Text = @"<custom:AutoCompleteBoxCustom Text="""" ItemsSource=""{Binding Villes}""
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
                      SuggestionSelected=""Auto_SuggestionSelected"" DropDownOpened=""Auto_DropDownOpened"" DropDownClosed=""Auto_DropDownClosed"" />";
                    codeCS_AutoCompleteBoxCustom.Text = @"var auto = new AutoCompleteBoxCustom();
auto.ItemsSource = new[] { ""Montréal"", ""Québec"", ""Laval"" };
auto.FilterMode = AutoCompleteFilterMode.Contains;
auto.SuggestionSelected += (s, e) => AfficherChoix(e.Suggestion);
auto.DropDownOpened += (s, e) => Journal(""); // liste ouverte (v58)
auto.DropDownClosed += (s, e) => ValiderAuto(auto.Text); // valider à la fermeture (v58)";
                    break;
                case "SegmentedControlCustom":
                    code_SegmentedControlCustom.Text = @"<custom:SegmentedControlCustom ItemsSource=""{Binding Periodes}"" SelectedIndex=""1""
                     SelectedItem=""{Binding PeriodeChoisie}"" DisplayMemberPath=""Nom""
                     SelectedBackground=""#FF00D1FF"" SelectedForeground=""Black""
                     HoverBackground=""#FFE8E8E8"" CornerRadius=""10"" SegmentSpacing=""0""
                     Orientation=""Horizontal"" Padding=""12,6,12,6"" FontSize=""14""
                     ImageSize=""20"" ImageSpacing=""8""
                     BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                     Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                     SelectionChanged=""MonSeg_SelectionChanged"" />
<custom:SegmentedControlCustom>
    <custom:SegmentedItem Text=""{DynamicResource seg_jour}"" Image=""Images/soleil.png"" />
    <custom:SegmentedItem Text=""{DynamicResource seg_nuit}"" Image=""Images/lune.png"" />
</custom:SegmentedControlCustom>";
                    codeCS_SegmentedControlCustom.Text = LanguageManager.Get("b0009");
                    break;
                case "ScrollViewerCustom":
                    code_ScrollViewerCustom.Text = LanguageManager.Get("b0020");
                    codeCS_ScrollViewerCustom.Text = LanguageManager.Get("t1349");
                    break;
                case "RangeSliderCustom":
                    code_RangeSliderCustom.Text = @"<custom:RangeSliderCustom Minimum=""0"" Maximum=""100"" LowerValue=""20"" UpperValue=""80""
                     FillBrush=""#FF00D1FF"" TrackBrush=""#FF555555"" ThumbBrush=""#FF00D1FF""
                     ThumbSize=""18"" Orientation=""Horizontal"" CornerRadius=""1000""
                     ValueTooltip=""True"" ValueTooltipFormat=""0.##"" ValueTooltipCombined=""True"" ShowValuesLabel=""True"" SmallChange=""5"" LargeChange=""50""
                     BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                     Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                     LowerValueChanged=""MonSlider_LowerValueChanged"" UpperValueChanged=""MonSlider_UpperValueChanged"" DragCompleted=""MonSlider_DragCompleted"" />";
                    codeCS_RangeSliderCustom.Text = LanguageManager.Get("b0006");
                    break;
                case "PaginationCustom":
                    code_PaginationCustom.Text = @"<custom:PaginationCustom CurrentPage=""1"" TotalPages=""10""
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
                    code_DividerCustom.Text = @"<custom:DividerCustom Orientation=""Horizontal"" Thickness=""1"" LineBrush=""#FFABADB3""
                     LineStyle=""Solid"" LinePattern=""4,2"" Text=""ou"" TextForeground=""White""
                     TextSpacing=""24"" TextCornerRadius=""1000"" TextBackground=""#FF42A227""
                     TextLineGap=""0"" Spacing=""8"" Background=""White"" CornerRadius=""14"" />";
                    codeCS_DividerCustom.Text = @"var separateur = new DividerCustom();
separateur.Text = ""ou"";
separateur.LineStyle = DividerLineStyle.Solid;
separateur.Thickness = 1;
separateur.CornerRadius = new CornerRadius(14); // pastille de texte (v58) ; null = TextCornerRadius";
                    break;
                case "RichTextBoxCustom":
                    code_RichTextBoxCustom.Text = @"<custom:RichTextBoxCustom Text=""{Binding Critique}"" Watermark=""Write your note here...""
                      CornerRadius=""10"" FocusedBorderBrush=""DarkBlue"" ShowToolbar=""True""
                      MarkdownPreview=""True"" MarkdownBlockEditingEnabled=""False"" Zoom=""1"" SearchText="""" IsReadOnly=""False""
                      SpellCheckEnabled=""False"" UiLanguage=""fr-FR"" Neon=""False"" NeonColor=""Cyan"" NeonRadius=""20""
                      ToolbarBackground=""White"" ToolbarButtonBackground=""#00000000""
                      ToolbarButtonHoverBackground=""#14000000"" ToolbarButtonPressedBackground=""#29000000""
                      ToolbarButtonActiveBackground=""#FFC7E8F3"" ToolbarButtonForeground=""Black""
                      ToolbarButtonCornerRadius=""4"" BadgeText=""3"" BadgePosition=""TopRight""
                      BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                      ShowStatusBar=""True"" ToolbarDropDownBackground=""White""
                      ToolbarDropDownForeground=""Black"" ToolbarDropDownBorderBrush=""#FFABADB3"" />";
                    codeCS_RichTextBoxCustom.Text = @"var monTexte = new RichTextBoxCustom();
monTexte.Text = ""Hello world"";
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
monTexte.TextChanged += (s, e) => CompterMots(monTexte.WordCount);
// Text est TwoWay par défaut (v56) : Text=""{Binding Critique}"" remonte la frappe sans Mode explicite
using (SilentUpdate.Begin()) { monTexte.Text = ""Chargé sans événement.""; } // pose silencieuse : TextChanged n'est pas levé (v56)";
                    break;
                case "Themes":
                    code_Themes.Text = LanguageManager.Get("t0930");
                    code_ThemesAppliquer.Text = LanguageManager.Get("t1541");
                    code_ThemesConsommer.Text = LanguageManager.Get("t1544");
                    code_ThemesAppXaml.Text = LanguageManager.Get("t1549");
                    code_ThemesChanged.Text = LanguageManager.Get("t1552");
                    break;
                case "Hover":
                    code_Hover.Text = LanguageManager.Get("t1575");
                    break;
                case "Scrollbar":
                    code_Scrollbar.Text = LanguageManager.Get("t1574");
                    break;
                case "Data":
                    code_Data.Text = LanguageManager.Get("t0931");
                    break;
                case "Neon":
                    code_Neon.Text = LanguageManager.Get("t0932");
                    break;
                case "Rounded corners":
                    code_RoundedCorners.Text = LanguageManager.Get("b0002");
                    break;
                case "Badge":
                    code_Badge.Text = LanguageManager.Get("b0012");
                    break;
                case "Border":
                    code_Border.Text = LanguageManager.Get("b0001");
                    break;
                case "Watermark":
                    code_Watermark.Text = LanguageManager.Get("b0023");
                    break;
                case "Generator":
                    code_Generator.Text = LanguageManager.Get("t0933");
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
            "ButtonCustom", "CheckBoxCustom", "ToggleSwitchCustom", "CardCustom",
            "SliderCustom", "ListBoxCustom", "TextBoxCustom", "PasswordBoxCustom",
            "PasswordRevealCustom", "SearchBoxCustom", "NumericUpDownCustom",
            "ComboBoxCustom", "RadioButtonCustom", "ProgressBarCustom",
            "CircularProgressBarCustom", "DatePickerCustom", "TabControlCustom",
            "ExpanderCustom", "RatingCustom", "FilePickerCustom", "ColorPickerCustom",
            "TimePickerCustom", "TagBoxCustom", "ToastCustom", "AutoCompleteBoxCustom",
            "SegmentedControlCustom", "ScrollViewerCustom", "RangeSliderCustom",
            "PaginationCustom", "DividerCustom", "RichTextBoxCustom",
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
        private static readonly string[] _controlesCoins =
            _tousControlesPartages.Where(nom =>
                APresenceDP(nom, "CornerRadius", "TrackCornerRadius", "ThumbCornerRadius",
                    "TabCornerRadius", "ScrollBarCornerRadius", "TextCornerRadius")
                || nom == "ToggleSwitchCustom" || nom == "RadioButtonCustom").ToArray();
        private static readonly string[] _controlesBadge = ControlesAvecDP("BadgeText");
        // Watermark : Watermark, ou HexWatermark pour le ColorPicker.
        private static readonly string[] _controlesWatermark = ControlesAvecDP("Watermark", "HexWatermark");
        private static readonly string[] _champsFocus = ControlesAvecDP("FocusedBorderBrush");

        // Le texte d'un lien EST le nom de sa page (ex. « Néon »,
        // « Coins arrondis ») : un seul handler pour tous les liens
        // « Propriétés partagées » des 31 pages de contrôles.
        private void LienPage_Click(object sender, RoutedEventArgs e)
        {
            // Le Tag du lien EST le nom de sa page (le texte affiché,
            // lui, suit la langue). Un seul handler pour tous les liens
            // « Propriétés partagées » des pages de contrôles.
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

        private static List<(string Page, string Cle)> LiensPourControle(string nom)
        {
            var liens = new List<(string, string)>();
            if (APresenceDP(nom, "Neon")) liens.Add(("Neon", "h0001"));
            if (APresenceDP(nom, "CornerRadius", "TrackCornerRadius", "ThumbCornerRadius",
                    "TabCornerRadius", "ScrollBarCornerRadius", "TextCornerRadius")
                || nom == "ToggleSwitchCustom" || nom == "RadioButtonCustom")
                liens.Add(("Rounded corners", "h0002"));
            if (APresenceDP(nom, "BadgeText")) liens.Add(("Badge", "h0003"));
            liens.Add(("Border", "h0004"));
            if (APresenceDP(nom, "Watermark", "HexWatermark")) liens.Add(("Watermark", "h0006"));
            liens.Add(("Data", "h0005"));
            if (APresenceDP(nom, "HoverBackground", "HoverBorderBrush", "ButtonHoverBackground",
                    "BorderHover", "HeaderHoverBackground", "HoverBrush", "ItemHoverBackground",
                    "ScrollBarHoverBrush", "SuggestionHoverBackground", "ToolbarButtonHoverBackground",
                    "PresetSwatchHoverBorderBrush", "ShowButtonsOnHover", "RevealOnHover",
                    "IconHoverColor", "ClearIconHoverColor", "ClearIconHoverBackground",
                    "SearchIconHoverBackground", "EyeHoverColor", "ClockButtonHoverBackground",
                    "ScrollBarArrowHoverBackground"))
                liens.Add(("Hover", "t1373"));
            if (APresenceDP(nom, "ScrollBarThumbBrush")) liens.Add(("Scrollbar", "t1374"));
            return liens;
        }

        private void RemplirLiensPartages(string nom)
        {
            if (!_navControles.Contains(nom) || !_liensRemplis.Add(nom)) return;
            if (FindName("liens_" + nom) is not TextBlock hote) return;
            bool premier = true;
            foreach (var (page, cle) in LiensPourControle(nom))
            {
                if (!premier) hote.Inlines.Add(new Run("  ·  "));
                premier = false;
                var run = new Run();
                run.SetResourceReference(Run.TextProperty, cle);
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
            lstResultatsAuto.ItemsSource = _documents;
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
            // v58 : Text bindable (éditable) + surlignage des doublons
            // (le 2e « Notes », index 3, est choisi).
            comboTextDemo.ItemsSource = categories;
            comboDoublonsDemo.ItemsSource = new[] { "Documents", "Notes", "Images", "Notes" };
            comboDoublonsDemo.SelectedIndex = 3;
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
        }

        private void InitialiserPageRichTextBox()
        {
            // v56 : SilentUpdate — TextChanged est un événement CLR
            // (pas routé), il se branche en code, pas en XAML.
            richSilencieux.TextChanged += RichSilencieux_TextChanged;
            // Texte de départ posé en silence : le compteur part à 0.
            using (SilentUpdate.Begin())
            {
                richSilencieux.Text = LanguageManager.Get("t1462");
            }
            ActualiserSilencieux();
        }

        private void InitialiserPageAutoComplete()
        {
            // AutoCompleteBoxCustom : les listes viennent d'ici (ItemsSource).
            autoDemoDefaut.ItemsSource = _villes;
            autoDemoText.ItemsSource = _villes;
            autoDemoItems.ItemsSource = _villes;
            autoDemoDisplay.ItemsSource = new List<Categorie>
            {
                new("Documents"), new("Images"), new("Code"), new("Notes")
            };
            autoDemoFiltreContient.ItemsSource = _villes;
            autoDemoFiltreCommence.ItemsSource = _villes;
            autoDemoMax.ItemsSource = _villes;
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
            // vivent en XAML (SegmentedItem Text="{DynamicResource …}",
            // Text est une DependencyProperty depuis la v56) — ils
            // suivent la langue tout seuls, plus de reconstruction.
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
            // (AppliquerLangue), dès le démarrage comme avant.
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
            string xaml = $"<custom:{controle.GetType().Name}{AttributsDemo(controle)} {attributs} />";
            // Champs mot de passe (v59, lot 3) : Password ne se
            // pose pas en attribut généré — un commentaire dit
            // où le lire (code, PasswordChanged, SecurePassword).
            if (controle is PasswordBoxCustom || controle is PasswordRevealCustom)
                xaml += "\n<!-- Password : pose et lecture en code (PasswordChanged, SecurePassword, Clear) — jamais sérialisé ici -->";
            return xaml;
        }

        // Panneau de lignes de démonstration (v58) : textes traduits
        // (fmt_ligne), en noir pour rester lisibles sur la scène
        // claire du générateur comme sur les fonds des playgrounds.
        private static StackPanel PanneauLignesDemo(int nombre)
        {
            var panneau = new StackPanel();
            for (int i = 1; i <= nombre; i++)
                panneau.Children.Add(new TextBlock
                {
                    Text = LanguageManager.Format("fmt_ligne", i),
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
                case "ButtonCustom": ((ButtonCustom)controle).Content = LanguageManager.Get("c0023"); break;
                case "CheckBoxCustom": ((CheckBoxCustom)controle).Content = LanguageManager.Get("c0023"); break;
                case "CardCustom":
                    ((CardCustom)controle).Title = LanguageManager.Get("c0023");
                    ((CardCustom)controle).Content = PanneauLignesDemo(3);
                    break;
                case "ListBoxCustom":
                    ((ListBoxCustom)controle).ItemsSource = new[] { "One", "Two", "Three" };
                    break;
                case "TextBoxCustom": ((TextBoxCustom)controle).Text = LanguageManager.Get("c0023"); break;
                case "PasswordBoxCustom": ((PasswordBoxCustom)controle).Password = LanguageManager.Get("c0023"); break;
                case "PasswordRevealCustom": ((PasswordRevealCustom)controle).Password = LanguageManager.Get("c0023"); break;
                case "SearchBoxCustom": ((SearchBoxCustom)controle).Watermark = LanguageManager.Get("t0002"); break;
                case "ComboBoxCustom":
                    ((ComboBoxCustom)controle).ItemsSource = new[] { "One", "Two", "Three" };
                    ((ComboBoxCustom)controle).SelectedItem = "One";
                    break;
                case "RadioButtonCustom": ((RadioButtonCustom)controle).Content = LanguageManager.Get("c0023"); break;
                case "TabControlCustom":
                    ((TabControlCustom)controle).Items.Add(new TabItem
                    {
                        Header = LanguageManager.Format("fmt_onglet", 1),
                        Content = new TextBlock { Text = LanguageManager.Format("fmt_contenu_onglet", 1), Foreground = Brushes.Black, Margin = new Thickness(10) },
                    });
                    ((TabControlCustom)controle).Items.Add(new TabItem
                    {
                        Header = LanguageManager.Format("fmt_onglet", 2),
                        Content = new TextBlock { Text = LanguageManager.Format("fmt_contenu_onglet", 2), Foreground = Brushes.Black, Margin = new Thickness(10) },
                    });
                    break;
                case "ExpanderCustom":
                    ((ExpanderCustom)controle).Header = LanguageManager.Get("c0023");
                    ((ExpanderCustom)controle).IsExpanded = true;
                    ((ExpanderCustom)controle).Content = new TextBlock { Text = LanguageManager.Get("t0944"), Foreground = Brushes.Black };
                    break;
                case "TagBoxCustom":
                    AppliquerPropriete(controle, "Tags", new ObservableCollection<string> { "One", "Two" });
                    break;
                case "ToastCustom":
                    ((ToastCustom)controle).Title = LanguageManager.Get("t1465");
                    ((ToastCustom)controle).Message = LanguageManager.Get("t1466");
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
                    ((RichTextBoxCustom)controle).Text = LanguageManager.Get("t1531");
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
            bool formesFixes = controle is ToggleSwitchCustom or RadioButtonCustom;
            if (coinsNoteFixe != null)
                coinsNoteFixe.Visibility = formesFixes ? Visibility.Visible : Visibility.Collapsed;
            if (formesFixes)
            {
                coinsXaml.Text = $"<custom:{controle.GetType().Name}{AttributsDemo(controle)} />";
                return;
            }
            bool differents = coinsDifferents.IsChecked == true;
            coinsQuatre.Visibility = differents ? Visibility.Visible : Visibility.Collapsed;
            CornerRadius coins = differents
                ? new CornerRadius(coinsHG.Value, coinsHD.Value, coinsBD.Value, coinsBG.Value)
                : new CornerRadius(coinsRayon.Value);
            // Correspondance (v58) : CornerRadius directe — depuis
            // la v58, SliderCustom / TabControlCustom /
            // DividerCustom / ScrollViewerCustom la possèdent et
            // elle prime sur leurs réglages fins (Track/Thumb,
            // TabCornerRadius, TextCornerRadius, ScrollBar*) quand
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
                separateur.Text = LanguageManager.Get("div_ou");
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
                ? LanguageManager.Format("fmt_requis", requis.Count)
                : LanguageManager.Get("c0016") + string.Join(", ", vides) + ".";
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
            txtPrioResultat.Text = LanguageManager.Get("t0946");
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
                    ? LanguageManager.Get("t0845")
                    : LanguageManager.Get("t0947");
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
                ? LanguageManager.Get("t0949")
                : LanguageManager.Format("fmt_categorie", choix, visibles);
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
                txtIdResultat.Text = LanguageManager.Format("fmt_trouve", DataHelper.GetDataValue(trouve, "nom") ?? string.Empty, id);
            }
            else
                txtIdResultat.Text = LanguageManager.Format("fmt_id_absent", id);
        }

        private void BasculerFavori_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not ButtonCustom bouton) return;
            bool estFavori = DataHelper.GetDataValue(bouton, "favori") == "oui";
            DataHelper.SetDataValue(bouton, "favori", estFavori ? "non" : "oui");
            bouton.BadgeText = estFavori ? null : "★";
            var favoris = DataHelper.FindByData(this, "favori", "oui");
            txtFavResultat.Text = favoris.Count == 0 ? LanguageManager.Get("c0035")
                : LanguageManager.Format("fmt_favoris", favoris.Count) + string.Join(", ", favoris.Select(el => DataHelper.GetDataValue(el, "nom") ?? "?")) + ".";
        }

        private void CompterFavoris_Click(object sender, RoutedEventArgs e)
        {
            var favoris = DataHelper.FindByData(this, "favori", "oui");
            txtFavResultat.Text = favoris.Count == 0 ? LanguageManager.Get("c0035")
                : LanguageManager.Format("fmt_favoris", favoris.Count) + string.Join(", ", favoris.Select(el => DataHelper.GetDataValue(el, "nom") ?? "?")) + ".";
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
            txtSuiviResultat.Text = LanguageManager.Format("fmt_suivi", e.OldValue ?? string.Empty, e.NewValue ?? string.Empty);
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
                ? LanguageManager.Get("t0953")
                : LanguageManager.Format("fmt_donnees", donnees.Count) + string.Join(" ; ", donnees.Select(kv => kv.Key + "=" + kv.Value)) + ".";
        }

        private void ToutLire_Click(object sender, RoutedEventArgs e)
        {
            var donnees = DataHelper.GetAllData(btnLecture);
            txtLectureResultat.Text = donnees.Count == 0 ? LanguageManager.Get("t0955")
                : LanguageManager.Format("fmt_donnees2", donnees.Count) + string.Join(" ; ", donnees.Select(kv => kv.Key + "=" + kv.Value)) + ".";
        }

        private void TrouverParNom_Click(object sender, RoutedEventArgs e)
        {
            var trouves = DataHelper.FindByDataName(this, "groupe");
            var groupes = trouves.Select(el => DataHelper.GetDataValue(el, "groupe") ?? "?").Distinct().ToList();
            txtParNomResultat.Text = LanguageManager.Format("fmt_par_nom", trouves.Count) +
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
                Text = LanguageManager.Get("t1525"),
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
            nom == "Content" && _genType != null
                && (_genType.Name == "CardCustom" || _genType.Name == "ScrollViewerCustom")
                ? "lignes"
                : GenreEditeurGen(dp.PropertyType);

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
                    var titre = new TextBlock
                    {
                        Text = LanguageManager.Get(section == "own" ? "c0062" : "c0063"),
                        FontWeight = FontWeights.Bold,
                        FontSize = 15,
                        Foreground = TryFindResource("ThemeForeground") as Brush ?? Brushes.Black,
                        Margin = new Thickness(0, 14, 0, 4),
                    };
                    genEditeurs.Children.Add(titre);
                    _genLignes.Add((string.Empty, titre, section));
                }
                UIElement? ligne = LigneEditeurGen(nom, dp, genre);
                if (ligne == null) { ignores++; continue; }
                genEditeurs.Children.Add(ligne);
                _genLignes.Add((nom, ligne, section));
                _genDps.Add((nom, dp));
            }
            if (ignores > 0)
            {
                genEditeurs.Children.Add(new TextBlock
                {
                    Text = LanguageManager.Format("fmt_ignores", ignores),
                    FontSize = 12,
                    FontStyle = FontStyles.Italic,
                    Foreground = TryFindResource("ThemeForeground") as Brush ?? Brushes.Black,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 14, 0, 0),
                });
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

        // Taille mesurée de la démo (éditeurs Width/Height en NaN).
        private double MesureGen(DependencyProperty dp)
        {
            if (_genDemo == null) return 0;
            double mesure = dp == FrameworkElement.WidthProperty ? _genDemo.ActualWidth : _genDemo.ActualHeight;
            return mesure > 0 ? Math.Round(mesure) : 0;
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
            grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) });
            grille.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var etiquette = new TextBlock
            {
                Text = nom,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center,
                Foreground = TryFindResource("ThemeForeground") as Brush ?? Brushes.Black,
            };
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
                    double valeur = courant is double d ? d : courant is int i ? i : 0;
                    bool auto = double.IsNaN(valeur);
                    var nombre = new NumericUpDownCustom
                    {
                        Width = 160, Height = 36, HorizontalAlignment = HorizontalAlignment.Left,
                        Minimum = -10000, Maximum = 10000,
                        Format = genre == "int" ? "0" : "0.##",
                        Value = auto ? MesureGen(dp) : valeur,
                    };
                    nombre.Tag = (dp, genre);
                    nombre.ValueChanged += GenNombre_Changed;
                    _genDesabonnements.Add(() => nombre.ValueChanged -= GenNombre_Changed);
                    _genRafraichisseurs[dp] = v =>
                    {
                        double nv = v is double dd ? dd : v is int ii ? ii : 0;
                        if (double.IsNaN(nv)) nv = MesureGen(dp);
                        if (!nombre.Value.Equals(nv)) nombre.Value = nv;
                    };
                    if (nom == "Width" || nom == "Height")
                    {
                        nombre.ToolTip = LanguageManager.Get("t1524");
                        var rangeeAuto = new StackPanel { Orientation = Orientation.Horizontal };
                        rangeeAuto.Children.Add(nombre);
                        var boutonAuto = new Button
                        {
                            Content = LanguageManager.Get("t1523"),
                            Width = 60, Height = 36,
                            Margin = new Thickness(8, 0, 0, 0),
                            ToolTip = LanguageManager.Get("t1524"),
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
                        rangee.Children.Add(new TextBlock
                        {
                            Text = etiquettes[i],
                            FontSize = 12,
                            VerticalAlignment = VerticalAlignment.Center,
                            Foreground = TryFindResource("ThemeForeground") as Brush ?? Brushes.Black,
                            Margin = new Thickness(0, 0, 4, 0),
                        });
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
                    panneauUniforme.Children.Add(new TextBlock
                    {
                        Text = LanguageManager.Get("t1389"),
                        FontSize = 12,
                        VerticalAlignment = VerticalAlignment.Center,
                        Foreground = TryFindResource("ThemeForeground") as Brush ?? Brushes.Black,
                        Margin = new Thickness(0, 0, 4, 0),
                    });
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
                    ligneBascule.Children.Add(new TextBlock
                    {
                        Text = LanguageManager.Get("t1388"),
                        FontSize = 12,
                        VerticalAlignment = VerticalAlignment.Center,
                        Foreground = TryFindResource("ThemeForeground") as Brush ?? Brushes.Black,
                        Margin = new Thickness(8, 0, 0, 0),
                    });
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
                if (double.IsNaN(valeurs[i])) valeurs[i] = 0;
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
                if (xaml != null) attrsXaml.Add($"{nom}=\"{xaml}\"");
                if (cs != null) lignesCs.Add($"controle.{nom} = {cs};");
            }
            string nomType = _genType.Name;
            if (lignesContenu == null)
            {
                genXaml.Text = attrsXaml.Count == 0
                    ? $"<custom:{nomType} />"
                    : $"<custom:{nomType} {string.Join(" ", attrsXaml)} />";
            }
            else
            {
                // Forme élément (v58) : le contenu en lignes devient
                // un StackPanel de TextBlock, lisible et copiable.
                string attrs = attrsXaml.Count == 0 ? string.Empty : " " + string.Join(" ", attrsXaml);
                var sb = new System.Text.StringBuilder();
                sb.Append($"<custom:{nomType}{attrs}>\n    <StackPanel>");
                foreach (string ligne in lignesContenu)
                    sb.Append($"\n        <TextBlock Text=\"{EchappementXmlGen(ligne)}\" />");
                sb.Append($"\n    </StackPanel>\n</custom:{nomType}>");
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

        private static string FormaterNombreGen(double valeur) =>
            double.IsNaN(valeur) ? "NaN" : valeur.ToString("0.##", CultureInfo.InvariantCulture);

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
                "double" => FormaterNombreGen((double)valeur),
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
                ? $"new CornerRadius({FormaterNombreGen(coins.TopLeft)})"
                : $"new CornerRadius({FormaterNombreGen(coins.TopLeft)}, {FormaterNombreGen(coins.TopRight)}, {FormaterNombreGen(coins.BottomRight)}, {FormaterNombreGen(coins.BottomLeft)})";

        private static string FormaterEpaisseurCSharpGen(Thickness epaisseur) =>
            epaisseur.Left.Equals(epaisseur.Top) && epaisseur.Left.Equals(epaisseur.Right) && epaisseur.Left.Equals(epaisseur.Bottom)
                ? $"new Thickness({FormaterNombreGen(epaisseur.Left)})"
                : $"new Thickness({FormaterNombreGen(epaisseur.Left)}, {FormaterNombreGen(epaisseur.Top)}, {FormaterNombreGen(epaisseur.Right)}, {FormaterNombreGen(epaisseur.Bottom)})";

        private void ShowPage(string nom)
        {
            _pageCourante = nom;
            foreach (UIElement page in _pages.Values) page.Visibility = Visibility.Collapsed;
            if (_pages.TryGetValue(nom, out UIElement? cible))
            {
                // v54 (V15) : préparation de la page à sa première
                // visite + blocs de code à jour dans la langue
                // courante, avant de l'afficher.
                InitialiserPageSiPremiereVisite(nom);
                RemplirLiensPartages(nom);
                RemplirCodesCopierColler(nom);
                cible.Visibility = Visibility.Visible;
            }
            contentScroll.ScrollToTop();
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
        // sélection. Les synchros de recherche / langue passent faux :
        // elles ne doivent pas rouvrir un groupe replié à la main.
        private void SynchroNavGen(string nom, bool deplierGroupe = false)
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

        // v54 (V15) : listes de navigation déjà construites, par
        // langue. ReconstruireNav est appelée au démarrage puis par
        // AppliquerLangue : sans ce garde, les 4 listes étaient
        // reconstruites deux fois de suite au démarrage. Le garde
        // vérifie aussi que les ItemsSource sont toujours nos listes
        // complètes (la recherche les remplace par des listes
        // filtrées : dans ce cas on reconstruit, comme avant).
        private string? _langueNavReconstruite;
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

        // Navigation (v52) : reconstruit les 4 listes dans la langue
        // courante, en gardant la page affichée sélectionnée.
        private void ReconstruireNav()
        {
            bool aJour = _langueNavReconstruite == LanguageManager.Current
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
                navControles.ItemsSource = _entreesControles;
                navSystemes.ItemsSource = _entreesSystemes;
                navPartages.ItemsSource = _entreesPartages;
                navGenerateur.ItemsSource = _entreesGenerateur;
                _langueNavReconstruite = LanguageManager.Current;
            }
            SynchroNavGen(_pageCourante);
            // Recherche active pendant une bascule de langue (v54,
            // lot I) : la reconstruction vient de remettre les listes
            // complètes ; on réapplique le filtre courant pour que
            // l'affichage filtré (groupes masqués / dépliés) reste
            // cohérent dans la nouvelle langue.
            string texteRecherche = navSearch?.Text ?? string.Empty;
            if (texteRecherche.Length > 0) AppliquerFiltreNav(texteRecherche);
        }

        // ===== Langue (v52) =====

        // Réapplique tous les textes posés en C# (les {DynamicResource}
        // du XAML se mettent à jour tout seuls).
        private void AppliquerLangue()
        {
            // v55 : la Language de la fenêtre suit la bascule — les
            // RichTextBoxCustom héritent et localisent leurs
            // infobulles / statut / correcteur tout seuls
            // (UiLanguage vide = Language héritée).
            Language = XmlLanguage.GetLanguage(
                LanguageManager.Current == "Français" ? "fr-FR" : "en-US");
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
            if (txtVersionSidebar != null)
                txtVersionSidebar.Text = LanguageManager.Format("fmt_version",
                    LibraryVersion.Version, _navControles.Length);
            if (txtBibliothequeAccueil != null)
                txtBibliothequeAccueil.Text = LanguageManager.Format("fmt_library_home",
                    LibraryVersion.Version);
        }

        // Date choisie (v52) : « Date choisie : 25/12/2026 » /
        // « Chosen date: 25/12/2026 ».
        private void ActualiserDateChoisie()
        {
            if (txtDateChoisie == null || dateSelectedDemo == null) return;
            txtDateChoisie.Text = dateSelectedDemo.SelectedDate.HasValue
                ? LanguageManager.Format("date_choisie", dateSelectedDemo.SelectedDate.Value)
                : string.Empty;
        }

        private void ActualiserSliderValeur()
        {
            if (txtSliderValeur != null && sliderDemo != null)
                txtSliderValeur.Text = LanguageManager.Format("fmt_slider_valeur", sliderDemo.Value);
        }

        private void ActualiserRatingValeur()
        {
            if (txtValeurRating != null && ratingDemo != null)
                txtValeurRating.Text = LanguageManager.Get("c0038")
                    + ratingDemo.Value.ToString(CultureInfo.InvariantCulture);
        }

        private void ActualiserPagination()
        {
            if (txtPagePagination != null && paginationDemo != null)
                txtPagePagination.Text = LanguageManager.Format("fmt_page", paginationDemo.CurrentPage);
        }

        private void ActualiserPlage()
        {
            if (txtPlageRange != null && rangeDemo != null)
                txtPlageRange.Text = LanguageManager.Format("fmt_plage",
                    rangeDemo.LowerValue.ToString(CultureInfo.InvariantCulture),
                    rangeDemo.UpperValue.ToString(CultureInfo.InvariantCulture));
        }

        private void ActualiserHeure()
        {
            if (txtHeureTime != null && timeDemo != null)
                txtHeureTime.Text = LanguageManager.Format("fmt_heure",
                    timeDemo.SelectedTime.HasValue
                        ? timeDemo.SelectedTime.Value.ToString(@"hh\:mm", CultureInfo.InvariantCulture)
                        : LanguageManager.Get("fmt_heure_aucune"));
        }

        private void ActualiserAutoChoix()
        {
            if (txtAutoChoix != null)
            {
                if (string.IsNullOrEmpty(_choixVille))
                    txtAutoChoix.ClearValue(TextBlock.TextProperty);
                else
                    txtAutoChoix.Text = LanguageManager.Format("fmt_ville", _choixVille);
            }
            if (txtAutoVilles != null)
            {
                if (string.IsNullOrEmpty(_choixVilles))
                    txtAutoVilles.ClearValue(TextBlock.TextProperty);
                else
                    txtAutoVilles.Text = LanguageManager.Format("fmt_ville", _choixVilles);
            }
            if (txtAutoLangages != null)
            {
                if (string.IsNullOrEmpty(_choixLangage))
                    txtAutoLangages.ClearValue(TextBlock.TextProperty);
                else
                    txtAutoLangages.Text = LanguageManager.Format("fmt_langage", _choixLangage);
            }
        }

        private void ActualiserSegValeur()
        {
            if (txtSegValeur == null || segDemo == null) return;
            // v56 : SelectedIndex vaut 0 par défaut, il y a toujours
            // un choix (plus de branche « aucun choix ») ; l'item
            // est un SegmentedItem, on affiche son Text traduit.
            txtSegValeur.Text = LanguageManager.Get("c0028")
                + (segDemo.SelectedItem as SegmentedItem)?.Text;
        }

        private void ActualiserVue()
        {
            if (txtVuePeriode == null) return;
            txtVuePeriode.Text = _vueCle switch
            {
                "Week" => LanguageManager.Get("c0031"),
                "Month" => LanguageManager.Get("vue_mois"),
                _ => LanguageManager.Get("vue_jour"),
            };
        }

        private void ActualiserTaille()
        {
            if (txtTaille == null) return;
            txtTaille.Text = _tailleCle switch
            {
                "S" => LanguageManager.Format("fmt_taille_s"),
                "M" => LanguageManager.Format("fmt_taille_m"),
                "L" => LanguageManager.Format("fmt_taille_l"),
                _ => LanguageManager.Get("taille_aucune"),
            };
        }

        private void ActualiserThemeApercu()
        {
            if (apercuTheme == null || txtTheme == null) return;
            if (_themeApercuCle == "Dark")
            {
                apercuTheme.Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x1E));
                txtTheme.Foreground = Brushes.White;
                txtTheme.Text = LanguageManager.Get("c0056");
            }
            else
            {
                apercuTheme.Background = Brushes.White;
                txtTheme.Foreground = Brushes.Black;
                txtTheme.Text = LanguageManager.Get("t0725");
            }
        }

        private void ActualiserFiltreStatut()
        {
            if (lstTaches == null || txtFiltreStatut == null) return;
            IEnumerable<Tache> visibles = _filtreTachesCle == "All"
                ? _taches
                : _taches.Where(t => t.Statut == _filtreTachesCle);
            lstTaches.ItemsSource = visibles.Select(t => t.Nom).ToList();
            txtFiltreStatut.Text = LanguageManager.Format("fmt_filtre",
                lstTaches.Items.Count, LanguageManager.Get(CleTableFiltre(_filtreTachesCle)));
        }


        private void NavAccueil_Click(object sender, MouseButtonEventArgs e) => ShowPage("Home");


        private void NavSection_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is ListBoxCustom liste && liste.SelectedItem is EntreeNav entree && entree.Cle != _pageCourante) ShowPage(entree.Cle);
        }

        private void NavSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            AppliquerFiltreNav(navSearch.Text ?? string.Empty);
        }

        // Filtrage de la barre latérale par la recherche (v37, groupes
        // repliables v54 lot I). Appelé à chaque frappe et réappliqué
        // après une bascule de langue pendant une recherche active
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
            liste.ItemsSource = visibles;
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
        private void AppliquerThemeChoisi()
        {
            // RA6.1 : SelectionChanged peut partir pendant l'initialisation.
            if (themeCombo == null) return;
            if (themeCombo.SelectedItem is ChoixTheme choix && ThemeManager.ApplyTheme(choix.Cle))
                ApresChangementTheme();
        }

        // v54 (V15) : même garde que ReconstruireNav — le sélecteur de
        // thème était reconstruit deux fois au démarrage (constructeur
        // puis AppliquerLangue), et la 2e reconstruction redéclenchait
        // ApplyTheme du thème déjà actif via SelectionChanged. La
        // signature couvre la langue, le thème courant et le nombre de
        // thèmes enregistrés : si l'un change, on reconstruit.
        private string? _signatureThemesCombo;
        private List<ChoixTheme>? _choixThemesCombo;

        // Sélecteur de thème (v52) : reconstruit la liste dans la langue
        // courante, en gardant le thème courant sélectionné.
        private void ReconstruireThemesCombo()
        {
            string cle = ThemeManager.CurrentName ?? "Dark";
            string signature = LanguageManager.Current + "|" + cle + "|" + ThemeManager.Themes.Count;
            if (_signatureThemesCombo == signature
                && ReferenceEquals(themeCombo.ItemsSource, _choixThemesCombo))
                return;
            _signatureThemesCombo = signature;
            _choixThemesCombo = ThemesChoix();
            themeCombo.ItemsSource = _choixThemesCombo;
            themeCombo.DisplayMemberPath = "Nom";
            themeCombo.SelectedItem = _choixThemesCombo.FirstOrDefault(c => c.Cle == cle);
        }

        // Bascule FR/EN (v52) : applique la langue choisie ; le
        // LanguageChanged reconstruit tous les affichages (AppliquerLangue).
        private void AppliquerLangueChoisie()
        {
            // RA6.1 : SelectionChanged peut partir pendant l'initialisation.
            if (languageCombo == null) return;
            if (languageCombo.SelectedItem is string nom)
                LanguageManager.ApplyLanguage(nom);
        }

        // « Thème actif : Sombre. » / « Active theme: Dark. » — le nom du
        // thème est traduit, la clé reste anglaise.
        private void ActualiserThemeActuel()
        {
            if (txtThemeActuel != null)
                txtThemeActuel.Text = LanguageManager.Format("fmt_theme_actif",
                    LanguageManager.Get("theme_" + (ThemeManager.CurrentName ?? "Dark")));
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

        private void Suggestions_SelectionChanged(object sender, SelectionChangedEventArgs e)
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
            if (txtSliderValeur != null) txtSliderValeur.Text = LanguageManager.Format("fmt_slider_valeur", sliderDemo.Value);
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
            txtSliderDrag.Text = LanguageManager.Format("t1444", sliderDragDemo.Value, _sliderDragPas);
            _sliderDragPas = 0;
        }

        private void RangeDragDemo_DragCompleted(object sender, RangeDragCompletedEventArgs e)
        {
            if (txtRangeDrag == null || rangeDragDemo == null) return;
            txtRangeDrag.Text = LanguageManager.Format("t1447", e.DraggedThumb, rangeDragDemo.LowerValue, rangeDragDemo.UpperValue);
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

        private void RichSilencieux_TextChanged(object? sender, EventArgs e)
        {
            _silencieuxCompteur++;
            ActualiserSilencieux();
        }

        private void ActualiserSilencieux()
        {
            if (txtSilencieuxCompteur != null)
                txtSilencieuxCompteur.Text = LanguageManager.Format("t1459", _silencieuxCompteur);
        }

        private void BtnPoseNormale_Click(object sender, RoutedEventArgs e)
        {
            if (richSilencieux != null) richSilencieux.Text = LanguageManager.Get("t1460");
        }

        private void BtnPoseSilencieuse_Click(object sender, RoutedEventArgs e)
        {
            if (richSilencieux == null) return;
            using (SilentUpdate.Begin())
            {
                richSilencieux.Text = LanguageManager.Get("t1461");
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
                ToastType.Success => LanguageManager.Get("t1467"),
                ToastType.Warning => LanguageManager.Get("t1469"),
                ToastType.Error => LanguageManager.Get("t1471"),
                _ => LanguageManager.Get("t1465")
            };
            string message = type switch
            {
                ToastType.Success => LanguageManager.Get("t1468"),
                ToastType.Warning => LanguageManager.Get("t1470"),
                ToastType.Error => LanguageManager.Get("t1472"),
                _ => LanguageManager.Get("t1466")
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
                ? LanguageManager.Get("t1484")
                : e.NewColor.ToString();
            ActualiserColorConfirme();
        }

        private void ActualiserColorConfirme()
        {
            if (txtColorConfirme == null || _colorConfirmeCompteur == 0) return;
            txtColorConfirme.Text = LanguageManager.Format("t1482", _colorConfirmeCompteur, _colorConfirmeDernier);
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
            txtColorJournal.Text = LanguageManager.Format("t1486", _colorJournalOuvertures, _colorJournalFermetures, _colorJournalDernier);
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
            txtAutoJournal.Text = LanguageManager.Format("t1486", _autoJournalOuvertures, _autoJournalFermetures, _autoJournalDernier);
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
            txtTimeJournal.Text = LanguageManager.Format("t1486", _timeJournalOuvertures, _timeJournalFermetures, _timeJournalDernier);
        }

        private void TagChangesDemo_TagsChanged(object sender, TagsChangedEventArgs e)
        {
            if (txtTagsChanges == null) return;
            txtTagsChanges.Text = LanguageManager.Format("t1489",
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
            ToastCustom.Show(grilleToastPile, LanguageManager.Get("t1465"), LanguageManager.Get("t1466"), ToastType.Info, 8);
            ToastCustom.Show(grilleToastPile, LanguageManager.Get("t1467"), LanguageManager.Get("t1468"), ToastType.Success, 8);
            ToastCustom.Show(grilleToastPile, LanguageManager.Get("t1469"), LanguageManager.Get("t1470"), ToastType.Warning, 8);
            ToastCustom.Show(grilleToastPile, LanguageManager.Get("t1471"), LanguageManager.Get("t1472"), ToastType.Error, 8);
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
            txtDataEchap.Text = LanguageManager.Format("t1520",
                DataHelper.GetDataValue(btnDataEchapDemo, "note") ?? "",
                DataHelper.GetDataValue(btnDataEchapDemo, "a=b") ?? "",
                DataHelper.GetDataValue(btnDataEchapDemo, "ville") ?? "",
                DataHelper.GetData(btnDataEchapDemo) ?? "");
        }

        private void RatingDemo_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (txtValeurRating != null)
            {
                txtValeurRating.Text = LanguageManager.Get("c0038") + e.NewValue.ToString(CultureInfo.InvariantCulture);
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
                txtPagePagination.Text = LanguageManager.Format("fmt_page", e.NewValue);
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
                txtToastClic.Text = LanguageManager.Get("t0963");
            }
        }

        private void ToastClicDemo_Closed(object sender, RoutedEventArgs e)
        {
            if (txtToastClic != null)
            {
                txtToastClic.Text += LanguageManager.Get("toast_ferme");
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
                txtTagsDemo.Text = LanguageManager.Get("t0964") + e.Tag + "”";
        }

        private void TagDemo_TagRemoved(object sender, TagEventArgs e)
        {
            if (txtTagsDemo != null)
                txtTagsDemo.Text = LanguageManager.Get("t0965") + e.Tag + "”";
        }

        private void BtnAjouterTagDemo_Click(object sender, RoutedEventArgs e)
        {
            if (tagEvenementsDemo == null || txtTagsDemo == null) return;
            bool ajoute = tagEvenementsDemo.TryAddTag("urgent");
            txtTagsDemo.Text = ajoute
                ? LanguageManager.Get("c0019")
                : LanguageManager.Get("c0020");
        }

        private void BtnVoirCategories_Click(object sender, RoutedEventArgs e)
        {
            if (tagCategoriesDemo == null || txtCategoriesDemo == null) return;
            txtCategoriesDemo.Text = tagCategoriesDemo.Tags == null || tagCategoriesDemo.Tags.Count == 0
                ? LanguageManager.Get("t0968")
                : LanguageManager.Get("t0969") + string.Join(", ", tagCategoriesDemo.Tags);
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
                ? LanguageManager.Get("c0039")
                : LanguageManager.Get("c0040") + string.Join(", ", tagTicketDemo.Tags);
        }

        private void BtnVoirRecette_Click(object sender, RoutedEventArgs e)
        {
            if (tagRecetteDemo == null || txtRecetteDemo == null) return;
            txtRecetteDemo.Text = tagRecetteDemo.Tags == null || tagRecetteDemo.Tags.Count == 0
                ? LanguageManager.Get("t0970")
                : LanguageManager.Get("t0971") + string.Join(", ", tagRecetteDemo.Tags);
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

        private void PickerImageDemo_FilePicked(object sender, FilePickedEventArgs e)
        {
            if (pickerImageDemo == null || imgApercu == null || txtImageChemin == null) return;
            // v56 : le chemin arrive dans e.FilePath (avant, il
            // fallait relire SelectedFilePath).
            string chemin = e.FilePath ?? string.Empty;
            if (string.IsNullOrEmpty(chemin))
            {
                txtImageChemin.Text = LanguageManager.Get("c0041");
                return;
            }
            txtImageChemin.Text = LanguageManager.Get("c0042") + chemin;
            try
            {
                imgApercu.Source = new BitmapImage(new Uri(chemin));
            }
            catch (Exception)
            {
                imgApercu.Source = null;
                txtImageChemin.Text = LanguageManager.Get("c0043") + chemin;
            }
        }
        private void BtnLireChemin_Click(object sender, RoutedEventArgs e)
        {
            if (pickerValeurDemo == null || txtCheminLu == null) return;
            txtCheminLu.Text = string.IsNullOrEmpty(pickerValeurDemo.SelectedFilePath)
                ? LanguageManager.Get("t0524")
                : LanguageManager.Get("c0044") + pickerValeurDemo.SelectedFilePath;
        }

        private void ColorDemoCouleur_ColorChanged(object sender, ColorChangedEventArgs e)
        {
            if (txtColorDemoCouleur != null)
                txtColorDemoCouleur.Text = LanguageManager.Get("c0045") + ColorPickerCustom.ToHex(e.NewColor);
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
        // AutoCompleteBox, TimePicker ou ColorPicker : tous ont
        // IsDropDownOpen).
        private void OuvrirListe_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button bouton || bouton.Tag is not string nom) return;
            switch (FindName(nom))
            {
                case ComboBoxCustom combo: combo.IsDropDownOpen = true; break;
                case AutoCompleteBoxCustom auto: auto.IsDropDownOpen = true; break;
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
                ? LanguageManager.Get("c0046")
                : LanguageManager.Get("c0047") + force + LanguageManager.Get("c0048");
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
                txtRegexResultat.Text = LanguageManager.Get("c0049") + (passeRegexTest.RegexError ?? "?")
                    + LanguageManager.Get("c0050");
                return;
            }
            txtRegexResultat.Text = passeRegexTest.IsValid
                ? LanguageManager.Get("c0051")
                : LanguageManager.Get("c0052");
        }

        // CustomRegex sur le PasswordBox : même
        // validateur que sur le PasswordReveal — IsRegexValid dit si
        // le regex est légit, IsValid si le mot de passe le respecte.
        private void VerifierRegexBox_Click(object sender, RoutedEventArgs e)
        {
            if (passeBoxRegex == null || txtRegexBoxResultat == null) return;
            if (!passeBoxRegex.IsRegexValid)
            {
                txtRegexBoxResultat.Text = LanguageManager.Get("c0049") + (passeBoxRegex.RegexError ?? "?")
                    + LanguageManager.Get("c0050");
                return;
            }
            txtRegexBoxResultat.Text = passeBoxRegex.IsValid
                ? LanguageManager.Get("c0051")
                : LanguageManager.Get("c0052");
        }

        // Thèmes : le bouton porte le nom du thème
        // dans son Tag. On l'applique, et la zone de démo (qui utilise
        // les pinceaux Theme* en DynamicResource) suit toute seule.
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
            Theme perso = ThemeManager.CloneTheme("Dark") ?? new Theme();
            perso.Name = "Custom";
            perso.Background = new SolidColorBrush(fond);
            perso.Surface = new SolidColorBrush(surface);
            perso.Foreground = new SolidColorBrush(texte);
            perso.ForegroundSecondary = new SolidColorBrush(MelangerCouleurs(texte, fond, 0.4));
            perso.Accent = new SolidColorBrush(accent);
            perso.AccentForeground = TexteLisibleSur(accent);
            perso.Border = new SolidColorBrush(MelangerCouleurs(accent, fond, 0.5));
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
        private void CopierCode_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button bouton || bouton.Tag is not string nom) return;
            if (FindName(nom) is not TextBox code) return;
            try { Clipboard.SetText(code.Text ?? string.Empty); }
            catch (Exception ex) when (ex is System.Runtime.InteropServices.ExternalException or InvalidOperationException) { return; }
            bouton.Content = "\u2713 " + LanguageManager.Get("t1391");
            var minuteur = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
            minuteur.Tick += (_, _) =>
            {
                minuteur.Stop();
                bouton.SetResourceReference(ContentProperty, "t1390");
            };
            minuteur.Start();
        }

        // Données : retrouve tous les objets du groupe
        // « menu » sous cette fenêtre et leur met un badge ✓. Les noms
        // (data « nom ») sont listés dans le texte.
        private void TrouverGroupe_Click(object sender, RoutedEventArgs e)
        {
            if (txtGroupeResultat == null) return;
            IReadOnlyList<DependencyObject> trouves = DataHelper.FindByData(this, "groupe", "menu");
            List<string> noms = new();
            foreach (DependencyObject el in trouves)
            {
                if (el is ButtonCustom bouton) bouton.BadgeText = "✓";
                noms.Add(DataHelper.GetDataValue(el, "nom") ?? "?");
            }
            txtGroupeResultat.Text = trouves.Count == 0
                ? LanguageManager.Get("c0053")
                : trouves.Count + LanguageManager.Get("c0054") + string.Join(", ", noms) + ".";
        }

        // Données : enlève les badges ✓ mis par la recherche.
        private void ReinitialiserGroupe_Click(object sender, RoutedEventArgs e)
        {
            if (txtGroupeResultat == null) return;
            foreach (DependencyObject el in DataHelper.FindByDataName(this, "groupe"))
            {
                if (el is ButtonCustom bouton) bouton.BadgeText = null;
            }
            txtGroupeResultat.Text = LanguageManager.Get("c0055");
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
            txtDataLecture.Text = "groupe = " + (groupe ?? LanguageManager.Get("c0011")) + ", nom = " + (nom ?? LanguageManager.Get("c0011"))
                + LanguageManager.Get("c0012") + (aPriorite ? LanguageManager.Get("c0013") : LanguageManager.Get("c0014"))
                + " — " + nombre + LanguageManager.Get("c0015");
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
            // v56 : par SelectedIndex (0/1/2), plus de comparaison
            // de textes traduits — les libellés suivent la langue
            // tout seuls (SegmentedItem.Text en DynamicResource).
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
            txtStatut.Text = LanguageManager.Format("fmt_recherche", searchDemo.Text, lstResultats.Items.Count);
        }

        // Clic sur la loupe : même action que Entrée, mais à la souris.
        private void SearchLoupeDemo_SearchIconClicked(object sender, RoutedEventArgs e)
        {
            string filtre = searchLoupeDemo.Text ?? string.Empty;
            lstResultats.ItemsSource = _documents
                .Where(d => d.Contains(filtre, StringComparison.OrdinalIgnoreCase))
                .ToList();
            txtLoupeStatut.Text = LanguageManager.Format("fmt_loupe", filtre, lstResultats.Items.Count);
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
            txtAutoStatut.Text = LanguageManager.Format("fmt_suggestion", e.Suggestion ?? string.Empty, lstResultatsAuto.Items.Count);
        }

        // IsLoading en action : le bouton tourne pendant
        // l'opération (sauvegarde, téléchargement), puis redevient normal.
        // Le clic est ignoré tant que IsLoading est vrai (le contrôle s'en charge).
        private async void BtnSaveDemo_Click(object sender, RoutedEventArgs e)
        {
            btnSaveDemo.IsLoading = true;
            txtSaveDemo.Text = LanguageManager.Get("c0060");
            await Task.Delay(2000); // ici : ton appel API / ta sauvegarde
            btnSaveDemo.IsLoading = false;
            txtSaveDemo.Text = LanguageManager.Get("c0061");
        }

        private async void BtnDownloadDemo_Click(object sender, RoutedEventArgs e)
        {
            btnDownloadDemo.IsLoading = true;
            txtDownloadDemo.Text = LanguageManager.Get("c0021");
            await Task.Delay(3000); // here: your download
            btnDownloadDemo.IsLoading = false;
            txtDownloadDemo.Text = LanguageManager.Get("c0022");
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

        #endregion

        public record Categorie(string Nom);

        // v56 : objets des cartes ComboBox SelectedValuePath /
        // SelectedValue (Id = la valeur extraite) et ListBox
        // ItemBadgeTextPath (TexteBadge = la pastille de la ligne).
        public record CategorieId(int Id, string Nom);
        public record ElementBadge(string Nom, string? TexteBadge);
        public record Tache(string Nom, string Statut);
    }
}
