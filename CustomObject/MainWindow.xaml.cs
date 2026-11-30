using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Reflection;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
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
            "Neon", "Rounded corners", "Badge", "Border", "Watermark", "Generator"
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
            "PaginationCustom", "DividerCustom"
        };
        private static readonly string[] _navSystemes = { "Themes", "Data" };
        private static readonly string[] _navPartages = { "Neon", "Rounded corners", "Badge", "Border", "Watermark" };
        private static readonly string[] _navGenerateur = { "Generator" };


        // Index de recherche (v37) : une entrée par contrôle + une par
        // propriété (titre de carte). Piloté par les données : pour ajouter
        // un contrôle, on ajoute son nom dans _navItems ET une ligne ici
        // (voir VITRINE.md). Les titres viennent des cartes TitrePropriete.
        private readonly record struct EntreeRecherche(string Controle, string Propriete)
        {
            public string Affichage => Propriete.Length == 0 ? Controle : Propriete + " — " + Controle;
        }

        private static List<EntreeRecherche> ConstruireIndexRecherche()
        {
            var index = new List<EntreeRecherche>();
            void Ajouter(string controle, params string[] proprietes)
            {
                index.Add(new EntreeRecherche(controle, string.Empty));
                foreach (string p in proprietes) index.Add(new EntreeRecherche(controle, p));
            }
            Ajouter("ButtonCustom", "CornerRadius", "HoverBackground", "PressedBackground", "Neon", "NeonColor", "NeonRadius", "IsEnabled", "Icon", "IconWidth", "IconSpacing", "IconPosition", "IconColor", "IsLoading", "LoadingColor", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("CheckBoxCustom", "IsChecked", "CheckColor", "BoxSize", "BoxSpacing", "BorderHover", "CornerRadius", "Neon", "NeonColor", "NeonRadius", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("ToggleSwitchCustom", "IsChecked", "OnBrush", "OffBrush", "ThumbBrush", "OnTrackImage", "OffTrackImage", "OnThumbImage", "OffThumbImage", "OnContent", "OffContent", "Neon", "NeonColor", "NeonRadius", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("CardCustom", "Title", "TitleFontSize", "TitleForeground", "HeaderBackground", "CornerRadius", "Neon", "NeonColor", "NeonRadius", "TitleFontWeight", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("SliderCustom", "Minimum", "Maximum", "TrackBrush", "ThumbBrush", "TrackHeight", "ThumbSize", "TrackCornerRadius", "ThumbCornerRadius", "Neon", "NeonColor", "NeonRadius", "ValueTooltip", "ValueTooltipFormat", "ValueTooltipBackground", "ValueTooltipForeground", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("ListBoxCustom", "SelectedItemBackground", "SelectedItemForeground", "SelectedItemBorderBrush", "CornerRadius", "ItemCornerRadius", "SelectedItem", "EmptyText", "ScrollBarThumbBrush", "ScrollBarTrackBrush", "ScrollBarHoverBrush", "ScrollBarPressedBrush", "ScrollBarWidth", "ScrollBarCornerRadius", "ScrollBarOpacity", "ShowArrowButtons", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("TextBoxCustom", "Watermark", "WatermarkColor", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "MaxLength", "ShowClearButton", "ClearIconColor", "ClearIconHoverBackground", "ClearIcon", "ClearIconHoverColor", "InputMask", "IsValid", "ErrorMessage", "ErrorBorderBrush", "ErrorForeground", "ShowErrorMessage", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("PasswordBoxCustom", "Watermark", "WatermarkColor", "PasswordChar", "MaxLength", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "CustomRegex", "IsValid", "IsRegexValid", "RegexError");
            Ajouter("PasswordRevealCustom", "IsPasswordRevealed", "RevealOnHover", "Watermark", "WatermarkColor", "PasswordChar", "EyeColor", "EyeHoverColor", "EyeWidth", "RevealImage", "HideImage", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "MaxLength", "ShowPasswordStrength", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "MinimumStrength", "IsStrongEnough", "CustomRegex", "IsValid", "IsRegexValid", "RegexError");
            Ajouter("SearchBoxCustom", "Watermark", "WatermarkColor", "IconColor", "ClearIconColor", "IconHoverColor", "ClearIconHoverColor", "SearchIconHoverBackground", "ClearIconHoverBackground", "SearchIcon", "ClearIcon", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "SearchIconClicked", "ItemsSource", "DisplayMemberPath", "FilterMode", "MaxSuggestions", "IsDropDownOpen", "MaxDropDownHeight", "SuggestionBackground", "SuggestionForeground", "SelectedSuggestionBackground", "SelectedSuggestionForeground", "SuggestionChosen", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "DropdownBackground", "DropdownBorderBrush", "DropdownBorderThickness", "DropdownCornerRadius", "SuggestionHoverBackground", "SuggestionHoverForeground");
            Ajouter("NumericUpDownCustom", "Value", "Minimum", "Maximum", "Increment", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "Format", "Symbols", "ShowUpDownButtons", "IsMouseWheelEnabled", "ShowButtonsOnHover", "Prefix", "Suffix", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("ComboBoxCustom", "ItemsSource", "IsDropDownOpen", "IsEditable", "Placeholder", "PlaceholderColor", "DisplayMemberPath", "MaxDropDownHeight", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "SelectedItem", "SelectedItemBackground", "SelectedItemForeground", "SelectedItemBorderBrush", "ScrollBarThumbBrush", "ScrollBarTrackBrush", "ScrollBarHoverBrush", "ScrollBarPressedBrush", "ScrollBarWidth", "ScrollBarCornerRadius", "ScrollBarOpacity", "ShowArrowButtons", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("RadioButtonCustom", "GroupName", "CheckColor", "BoxSize", "BoxSpacing", "Neon", "BorderHover", "NeonColor", "NeonRadius", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("ProgressBarCustom", "ShowPercentage", "Maximum", "FillBrush", "TrackBrush", "BarHeight", "CornerRadius", "Neon", "Minimum", "PercentageForeground", "NeonColor", "NeonRadius", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("CircularProgressBarCustom", "ShowPercentage", "PercentageForeground", "Minimum", "Maximum", "FillBrush", "TrackBrush", "RingThickness", "StartAngle", "Neon", "NeonColor", "NeonRadius", "IsIndeterminate", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("DatePickerCustom", "DateFormat", "SelectedDate", "FirstDayOfWeek", "Watermark", "CalendarIconColor", "CalendarBackground", "Neon", "DisplayDate", "WatermarkColor", "CornerRadius", "FocusedBorderBrush", "IsDropDownOpen", "NeonColor", "NeonRadius", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("TabControlCustom", "TabPosition", "SelectedTabBackground", "Neon", "TabHeight", "TabBackground", "TabFontWeight", "SelectedTabBorderBrush", "TabSpacing", "TabCornerRadius", "SelectedTabForeground", "UnselectedTabBackground", "UnselectedTabForeground", "TabBorderBrush", "ContentBackground", "ContentBorderBrush", "TabPadding", "TabFontSize", "NeonColor", "NeonRadius");
            Ajouter("ExpanderCustom", "IsExpanded", "ExpandDirection", "HeaderBackground", "ArrowColor", "Neon", "HeaderForeground", "HeaderFontSize", "HeaderFontWeight", "ContentPadding", "CornerRadius", "NeonColor", "NeonRadius", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("RatingCustom", "FilledBrush", "EmptyBrush", "HoverBrush", "AllowHalfStars", "IsReadOnly", "Maximum", "StarSize", "StarSpacing", "Neon", "StarShape", "BorderBrush", "BorderThickness", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("FilePickerCustom", "SelectedFilePath", "Filter", "Mode", "DialogTitle", "ButtonContent", "Watermark", "WatermarkColor", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "HoverBackground", "HoverBorderBrush", "ButtonBackground", "ButtonHoverBackground", "ButtonForeground", "IsEditable", "InitialDirectory", "DefaultExt", "AddExtension", "ShowTextBox", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("ColorPickerCustom", "SelectedColor", "PresetColors", "IsDropDownOpen", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "HexWatermark", "HexWatermarkColor", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("TimePickerCustom", "SelectedTime", "TimeFormat", "Watermark", "WatermarkColor", "CornerRadius", "FocusedBorderBrush", "ClockIconColor", "PopupBackground", "IsDropDownOpen", "MinuteStep", "Neon", "NeonColor", "NeonRadius", "TimeChanged", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "PopupForeground", "MillisecondStep");
            Ajouter("TagBoxCustom", "Tags", "Watermark", "WatermarkColor", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "TagBackground", "TagForeground", "TagCornerRadius", "TagSpacing", "AllowDuplicates", "MaxTags", "TagAdded", "TagRemoved", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground");
            Ajouter("ToastCustom", "Title", "Message", "IsOpen", "Duration", "ShowProgressBar", "Position", "ShowCloseButton", "TitleForeground", "MessageForeground", "CornerRadius", "Neon", "ProgressBarBrush", "ProgressBarHeight", "Click", "Closed", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "ProgressTrackBrush", "ProgressBarCornerRadius");
            Ajouter("AutoCompleteBoxCustom", "ItemsSource", "DisplayMemberPath", "FilterMode", "MaxSuggestions", "IsDropDownOpen", "SuggestionSelected", "Watermark", "WatermarkColor", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "SuggestionBackground", "SuggestionForeground", "SelectedSuggestionBackground", "SelectedSuggestionForeground", "MaxDropDownHeight", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "DropdownBackground", "DropdownBorderBrush", "DropdownBorderThickness", "DropdownCornerRadius", "SuggestionHoverBackground", "SuggestionHoverForeground");
            Ajouter("SegmentedControlCustom", "ItemsSource", "SelectedItem", "SelectedIndex", "DisplayMemberPath", "SelectedBackground", "SelectedForeground", "CornerRadius", "SegmentSpacing", "Orientation", "HoverBackground", "Neon", "SelectionChanged", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "ImageSize", "ImageSpacing", "SegmentedItem");
            Ajouter("ScrollViewerCustom", "ScrollBarThumbBrush", "ScrollBarTrackBrush", "ScrollBarHoverBrush", "ScrollBarPressedBrush", "ScrollBarWidth", "ScrollBarCornerRadius", "ScrollBarOpacity", "ShowArrowButtons");
            Ajouter("RangeSliderCustom", "Minimum", "Maximum", "LowerValue", "UpperValue", "FillBrush", "TrackBrush", "ThumbBrush", "ThumbSize", "Orientation", "CornerRadius", "Neon", "NeonColor", "NeonRadius", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "ValueTooltip", "ValueTooltipFormat", "ValueTooltipBackground", "ValueTooltipForeground", "ValueTooltipCombined");
            Ajouter("PaginationCustom", "CurrentPage", "TotalPages", "ShowFirstLastButtons", "ShowPreviousNextButtons", "MaxVisiblePages", "SelectedBackground", "SelectedForeground", "CornerRadius", "ButtonSpacing", "Neon", "PageChanged", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "PageButtonWidth", "PageButtonHeight", "PageButtonBackground", "PageButtonForeground", "PageButtonBorderBrush");
            Ajouter("DividerCustom", "Thickness", "LineBrush", "LineStyle", "Text", "TextForeground", "Spacing", "Orientation", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "TextSpacing", "TextCornerRadius", "TextBackground", "TextPadding");
            Ajouter("RichTextBoxCustom", "Text", "Document", "ShowToolbar", "MarkdownPreview", "Zoom", "SearchText", "WordCount", "CharacterCount", "IsReadOnly", "SpellCheckEnabled", "CornerRadius", "FocusedBorderBrush", "Watermark", "WatermarkColor", "Neon", "NeonColor", "NeonRadius", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "ToolbarBackground", "ToolbarButtonBackground", "ToolbarButtonHoverBackground", "ToolbarButtonPressedBackground", "ToolbarButtonActiveBackground", "ToolbarButtonForeground", "ToolbarButtonCornerRadius");
            Ajouter("Themes", "Theme", "ThemeManager", "ApplyTheme", "RegisterTheme", "ThemeChanged");
            Ajouter("Data", "Data", "GetDataValue", "SetDataValue", "FindByData", "DataChanged");
            Ajouter("Neon", "Neon", "NeonColor", "NeonRadius", "NeonHelper");
            Ajouter("Rounded corners", "CornerRadius", "TabCornerRadius", "TrackCornerRadius", "ThumbCornerRadius");
            Ajouter("Badge", "BadgeText", "BadgePosition", "BadgeBackground", "BadgeForeground", "BadgeBorderBrush", "BadgeBorderThickness");
            Ajouter("Border", "BorderBrush", "BorderThickness", "FocusedBorderBrush");
            Ajouter("Watermark", "Watermark", "WatermarkColor", "Placeholder");
            Ajouter("Generator", "XAML", "C#", "Properties", "Editor");
            return index;
        }

        private readonly List<EntreeRecherche> _indexRecherche = ConstruireIndexRecherche();
        private List<EntreeRecherche> _suggestionsCourantes = new();

        private readonly Dictionary<string, UIElement> _pages = new();
        private string _pageCourante = "Home";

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

            // La molette défile la page même quand la souris survole un
            // champ de texte : un TextBox / PasswordBox avale l'événement
            // molette, la page ne défilait plus. On le reprend ici
            // (Preview = tunnel, avant que le champ le voie) et on fait
            // défiler le ScrollViewer de la page.
            contentScroll.PreviewMouseWheel += (sender, e) =>
            {
                // La molette sur un NumericUpDown change sa valeur, pas la
                // page : on laisse l'événement descendre jusqu'à son
                // OnMouseWheel. Sinon ce PreviewMouseWheel (tunnel, il passe
                // avant) l'avale et le nombre ne bouge jamais.
                DependencyObject? source = e.OriginalSource as DependencyObject;
                while (source != null)
                {
                    if (source is NumericUpDownCustom) return;
                    if (source is ListBoxCustom) return;
                    if (source is ComboBoxCustom) return;
                    source = VisualTreeHelper.GetParent(source);
                }
                contentScroll.ScrollToVerticalOffset(contentScroll.VerticalOffset - e.Delta);
                e.Handled = true;
            };

            // Une page dont le nom contient un espace n'a pas le même x:Name
            // (un x:Name ne peut pas contenir d'espace) : on mappe ici.
            var nomsPages = new Dictionary<string, string> { ["Rounded corners"] = "RoundedCorners" };
            foreach (string nom in _navItems)
            {
                string nomPage = nomsPages.TryGetValue(nom, out string? p) ? p : nom;
                if (FindName("page_" + nomPage) is UIElement page) _pages[nom] = page;
            }

            // Barre latérale en sections (v49) : une liste par section.
            navControles.ItemsSource = _navControles;
            navSystemes.ItemsSource = _navSystemes;
            navPartages.ItemsSource = _navPartages;
            navGenerateur.ItemsSource = _navGenerateur;
            navControles.SelectionChanged += NavSection_SelectionChanged;
            navSystemes.SelectionChanged += NavSection_SelectionChanged;
            navPartages.SelectionChanged += NavSection_SelectionChanged;
            navGenerateur.SelectionChanged += NavSection_SelectionChanged;
            navSearch.TextChanged += NavSearch_TextChanged;
            // La molette fait défiler la barre latérale d'un bloc : sinon
            // les listes internes avalent la molette et la barre ne défile
            // jamais (même motif que le contenu, plus bas).
            sidebarScroll.PreviewMouseWheel += (s, e) =>
            {
                sidebarScroll.ScrollToVerticalOffset(sidebarScroll.VerticalOffset - e.Delta);
                e.Handled = true;
            };
            InitialiserPagesPartagees();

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

            // ComboBox : les listes viennent d'ici (ItemsSource).
            string[] categories = { "Documents", "Images", "Code", "Notes" };
            comboDemo1.ItemsSource = categories;
            comboDemo2.ItemsSource = categories;
            comboDemo4.ItemsSource = categories;
            comboDemo5.ItemsSource = categories;
            comboDemo7.ItemsSource = categories;
            comboDemo8.ItemsSource = categories;
            comboDemo9.ItemsSource = categories;
            comboDemo10.ItemsSource = categories;
            comboDemo11.ItemsSource = categories;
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
            autoDemoLangages.ItemsSource = _langages;
            // Les cartes Watermark / WatermarkColor / CornerRadius /
            // FocusedBorderBrush / Neon / NeonColor / NeonRadius n'ont pas
            // d'ItemsSource : sans liste, ce sont des TextBox normaux.

            // Palette prédéfinie custom de l'exemple PresetColors du
            // ColorPicker (4 couleurs seulement, la palette par défaut en
            // a 16) — new in v32.
            colorDemoPalette.PresetColors = new ObservableCollection<Color>
            {
                Colors.Red, Colors.Green, Colors.Blue, Colors.Yellow
            };
            // SegmentedControlCustom : les listes viennent d'ici (ItemsSource),
            // comme comboDemo1..16. Les SelectedIndex posés en XAML sont
            // appliqués quand ItemsSource arrive (le contrôle garde la
            // demande en attente tant que la liste est vide).
            segItemsSourceDemo.ItemsSource = new[] { "All", "Active", "Archived" };
            segDisplayDemo.ItemsSource = new List<Categorie>
            {
                new("Documents"), new("Images"), new("Code"), new("Notes")
            };
            // Filtre de liste (cas d'utilisation) : la liste de départ = tout.
            lstTaches.ItemsSource = _taches.Select(t => t.Nom).ToList();
            txtFiltreStatut.Text = $"{_taches.Count} task(s) — filter: All";

            // Images des exemples : intégrées en base64 (voir ci-dessous).
            searchIconDemo.SearchIcon = ImageFromBase64(DemoLoupeBase64);
            searchClearDemo.ClearIcon = ImageFromBase64(DemoXBase64);
            pwdRevealIconDemo.RevealImage = ImageFromBase64(DemoOeilOuvertBase64);
            pwdRevealIconDemo.HideImage = ImageFromBase64(DemoOeilFermeBase64);
            btnIconDemo.Icon = ImageFromBase64(DemoLoupeNoirBase64);
            btnIconDemo2.Icon = ImageFromBase64(DemoLoupeNoirBase64);
            btnIconDemo3.Icon = ImageFromBase64(DemoLoupeNoirBase64);
            btnIconDroiteDemo.Icon = ImageFromBase64(DemoLoupeNoirBase64);
            textClearIconDemo.ClearIcon = ImageFromBase64(DemoXBase64);

            // Recherche fonctionnelle : la barre filtre la liste en direct.
            searchDemo.TextChanged += SearchDemo_TextChanged;
            searchDemo.Search += SearchDemo_Search;
            lstResultats.ItemsSource = _documents;
            // SearchBoxCustom : autocomplétion.
            searchAutoDemo.ItemsSource = _documents;
            searchAutoFiltreDemo.ItemsSource = _documents;
            searchAutoChoixDemo.ItemsSource = _documents;
            lstResultatsAuto.ItemsSource = _documents;

            // DatePicker : IsDropDownOpen se change en code (ouvre / ferme).
            btnDateOpenDemo.Click += (s, e) => dateOpenDemo.IsDropDownOpen = !dateOpenDemo.IsDropDownOpen;
            // TimePicker : IsDropDownOpen se change en code (ouvre / ferme).
            btnTimeOpenDemo.Click += (s, e) => timeOpenDemo.IsDropDownOpen = !timeOpenDemo.IsDropDownOpen;

            RemplirCodesCopierColler();
            // Thèmes (new in v46) : le thème Vert est défini en code
            // (accent = le vert FitTracker #FF42A227) et le thème Sombre
            // est appliqué au démarrage pour que la zone de démo de la
            // page Thèmes soit habillée tout de suite.
            ThemeManager.RegisterTheme("Green", new Theme
            {
                Name = "Green",
                Accent = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF42A227")),
            });
            ThemeManager.ApplyTheme("Dark");
            if (txtThemeActuel != null) txtThemeActuel.Text = "Active theme: Dark.";
            // Sélecteur de thème (v49) : les thèmes viennent de ThemeManager
            // (Clair, Sombre, Vert). La sélection est surveillée comme pour
            // les ComboBox des pages partagées (pas d'événement de sélection).
            themeCombo.ItemsSource = ThemeManager.Themes.Keys.ToList();
            themeCombo.SelectedItem = ThemeManager.CurrentName ?? "Dark";
            SurveillerSelection(themeCombo, AppliquerThemeChoisi);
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
        private void RemplirCodesCopierColler()
        {
            code_ButtonCustom.Text = @"<custom:ButtonCustom Content=""Validate"" Width=""140"" Height=""42"" CornerRadius=""15""
                     HoverBackground=""DarkBlue"" PressedBackground=""DarkRed""
                     Icon=""Images/loupe.png"" IconWidth=""20"" IconSpacing=""8"" IconPosition=""Right""
                     IconColor=""Red"" IsLoading=""False"" LoadingColor=""Red""
                     BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                     BadgeBorderBrush=""White"" BadgeBorderThickness=""2""
                     Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"" />";
            codeCS_ButtonCustom.Text = @"var btn = new ButtonCustom();
btn.Content = ""Validate"";
btn.Width = 140;
btn.Height = 42;
btn.CornerRadius = new CornerRadius(15);
btn.IsLoading = true; // the arc spins, the click is ignored
btn.Click += (s, e) => ValiderFormulaire();";
            code_CheckBoxCustom.Text = @"<custom:CheckBoxCustom Content=""Remember me"" IsChecked=""True"" CheckColor=""Black""
                       BoxSize=""14"" BoxSpacing=""5"" BorderHover=""#FF2997DE"" CornerRadius=""0""
                       BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                       Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"" />";
            codeCS_CheckBoxCustom.Text = @"var cb = new CheckBoxCustom();
cb.Content = ""Remember me"";
cb.IsChecked = true;
cb.CheckColor = Brushes.Black;
cb.Checked += (s, e) => ActiverOption();
cb.Unchecked += (s, e) => DesactiverOption();";
            code_ToggleSwitchCustom.Text = @"<custom:ToggleSwitchCustom IsChecked=""True"" OnBrush=""#FF00D1FF"" OffBrush=""#FF555555""
                           ThumbBrush=""White"" OnTrackImage=""Images/nuit.png"" OffTrackImage=""Images/jour.png""
                           OnThumbImage=""Images/lune.png"" OffThumbImage=""Images/soleil.png""
                           OnContent=""On"" OffContent=""Off""
                           BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                           Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"" />";
            codeCS_ToggleSwitchCustom.Text = @"var toggle = new ToggleSwitchCustom();
toggle.IsChecked = true;
toggle.OnContent = ""On"";
toggle.OffContent = ""Off"";
toggle.Checked += (s, e) => ActiverMode();
toggle.Unchecked += (s, e) => DesactiverMode();";
            code_CardCustom.Text = @"<custom:CardCustom Title=""Settings"" TitleForeground=""Black"" TitleFontSize=""14"" /
                    TitleFontWeight=""SemiBold"" CornerRadius=""0"" HeaderBackground=""#FF00D1FF"" /
                    BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White"" /
                    Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"" Width=""320"">
    <TextBlock Text=""Card content..."" />
</custom:CardCustom>";
            codeCS_CardCustom.Text = @"var card = new CardCustom();
card.Title = ""Settings"";
card.Width = 320;
card.Content = new TextBlock { Text = ""Card content..."" };";
            code_SliderCustom.Text = @"<custom:SliderCustom Value=""30"" Minimum=""0"" Maximum=""100"" TrackBrush=""#FF555555""
                     ThumbBrush=""#FF00D1FF"" TrackHeight=""6"" ThumbSize=""18""
                     TrackCornerRadius=""1000"" ThumbCornerRadius=""1000""
                     ValueTooltip=""True"" ValueTooltipFormat=""0.##"" ValueTooltipBackground=""#FF333333"" ValueTooltipForeground=""White""
                     BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                     Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"" />";
            codeCS_SliderCustom.Text = @"var slider = new SliderCustom();
slider.Minimum = 0;
slider.Maximum = 100;
slider.Value = 30;
slider.ValueChanged += (s, e) => AfficherValeur(e.NewValue);";
            code_ListBoxCustom.Text = @"<custom:ListBoxCustom Width=""320"" Height=""140"" CornerRadius=""10"" ItemCornerRadius=""8"" /
                       SelectedItemBackground=""#FF00D1FF"" SelectedItemForeground=""Black"" /
                       SelectedItemBorderBrush=""#FF00D1FF"" SelectedItem=""Code"" EmptyText=""No items"" /
                       ScrollBarThumbBrush=""#FFC8C8C8"" ScrollBarTrackBrush=""#FFF0F0F0"" /
                       ScrollBarHoverBrush=""#FFA8A8A8"" ScrollBarPressedBrush=""#FF808080"" /
                       ScrollBarWidth=""12"" ScrollBarCornerRadius=""6"" /
                       ScrollBarOpacity=""1"" ShowArrowButtons=""False"" /
                       BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White"">
    <ListBoxItem>Documents</ListBoxItem>
    <ListBoxItem>Images</ListBoxItem>
    <ListBoxItem>Code</ListBoxItem>
</custom:ListBoxCustom>";
            codeCS_ListBoxCustom.Text = @"var liste = new ListBoxCustom();
liste.ItemsSource = new[] { ""Documents"", ""Images"", ""Code"" };
liste.SelectedItem = ""Code"";
liste.SelectionChanged += (s, e) => AfficherChoix(liste.SelectedItem);";
            code_TextBoxCustom.Text = @"<custom:TextBoxCustom Text=""Bonjour"" Watermark=""Tape ton nom..."" WatermarkColor=""#FF808080""
                      CornerRadius=""10"" FocusedBorderBrush=""DarkBlue"" MaxLength=""0""
                      Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                      ShowClearButton=""True"" ClearIcon=""Images/x.png"" ClearIconColor=""Black""
                      ClearIconHoverColor=""Red"" ClearIconHoverBackground=""#FFEEEEEE""
                      InputMask=""\d{3}-\d{3}-\d{4}"" ErrorMessage=""Format : 514-555-1234""
                      ErrorBorderBrush=""Red"" ErrorForeground=""Red"" ShowErrorMessage=""True""
                      BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White"" />";
            codeCS_TextBoxCustom.Text = @"var champ = new TextBoxCustom();
champ.Text = ""Bonjour"";
champ.Watermark = ""Tape ton nom..."";
champ.InputMask = @""\d{3}-\d{3}-\d{4}"";
champ.TextChanged += (s, e) => VerifierChamp(champ.IsValid);";
            code_PasswordBoxCustom.Text = @"<custom:PasswordBoxCustom Password=""secret"" PasswordChar=""•"" MaxLength=""0""
                          Watermark=""Password"" WatermarkColor=""#FF808080""
                          CornerRadius=""10"" FocusedBorderBrush=""DarkBlue""
                          CustomRegex=""(?=.*[A-Z])(?=.*\d).{10,}""
                          BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                          Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"" />";
            codeCS_PasswordBoxCustom.Text = @"var pwd = new PasswordBoxCustom();
pwd.Password = ""secret"";
pwd.PasswordChar = '•';
pwd.MaxLength = 0; // 0 = no limit
pwd.CustomRegex = ""(?=.*[A-Z])(?=.*\\d).{10,}"";
bool valid = pwd.IsValid; // does the password match your regex?
bool regexOk = pwd.IsRegexValid; // is your regex legit?
string? error = pwd.RegexError; // why it isn't
SeConnecter(pwd.Password); // the password is read in code";
            code_PasswordRevealCustom.Text = @"<custom:PasswordRevealCustom Password=""secret"" IsPasswordRevealed=""False"" PasswordChar=""•""
                             MaxLength=""0"" RevealImage=""Images/oeil-ouvert.png""
                             HideImage=""Images/oeil-ferme.png"" EyeColor=""Black""
                             EyeHoverColor=""Orange"" EyeWidth=""45"" Watermark=""Password""
                             WatermarkColor=""#FF808080"" CornerRadius=""10"" RevealOnHover=""True""
                             FocusedBorderBrush=""DarkBlue"" ShowPasswordStrength=""True""
                             MinimumStrength=""Good"" CustomRegex=""(?=.*[A-Z])(?=.*\d).{10,}""
                             BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                             Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"" />";
            codeCS_PasswordRevealCustom.Text = @"var pwd = new PasswordRevealCustom();
pwd.Password = ""secret"";
pwd.IsPasswordRevealed = false;
pwd.ShowPasswordStrength = true;
PasswordStrength strength = pwd.Strength; // Weak, Fair, Good or Strong
// Strength is readable even if the bar is hidden (ShowPasswordStrength = false):
if (pwd.Strength >= PasswordStrength.Strong) { /* password accepted */ }
pwd.MinimumStrength = PasswordStrength.Good;
bool strongEnough = pwd.IsStrongEnough; // does the strength reach the required level?
pwd.CustomRegex = ""(?=.*[A-Z])(?=.*\\d).{10,}"";
bool valid = pwd.IsValid; // does the password match your regex?
bool regexOk = pwd.IsRegexValid; // is your regex legit?
string? error = pwd.RegexError; // why it isn't";
            code_SearchBoxCustom.Text = @"<custom:SearchBoxCustom Text="""" Watermark=""Search..."" WatermarkColor=""#FF808080""
                        IconColor=""Black"" IconHoverColor=""DarkBlue"" ClearIconColor=""Red""
                        ClearIconHoverColor=""DarkRed"" SearchIconHoverBackground=""LightBlue""
                        ClearIconHoverBackground=""LightCoral"" SearchIcon=""Images/loupe.png""
                        ClearIcon=""Images/x.png"" CornerRadius=""10"" FocusedBorderBrush=""DarkBlue""
                        Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                        ItemsSource=""{Binding Documents}"" DisplayMemberPath=""Nom"" FilterMode=""Contains""
                        MaxSuggestions=""5"" MaxDropDownHeight=""200"" IsDropDownOpen=""False""
                        SuggestionBackground=""White"" SuggestionForeground=""Black""
                        SelectedSuggestionBackground=""#FF00D1FF"" SelectedSuggestionForeground=""Black""
                        DropdownBackground=""LightYellow"" DropdownBorderBrush=""Red""
                        DropdownBorderThickness=""3"" DropdownCornerRadius=""0""
                        SuggestionHoverBackground=""Orange"" SuggestionHoverForeground=""DarkRed""
                        BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                        Search=""Recherche_Search"" SearchIconClicked=""Recherche_SearchIconClicked""
                        SuggestionChosen=""Recherche_SuggestionChosen"" />";
            codeCS_SearchBoxCustom.Text = @"var search = new SearchBoxCustom();
search.Watermark = ""Search..."";
search.ItemsSource = new[] { ""Rapport.docx"", ""Budget.xlsx"" };
search.Search += (s, e) => LancerRecherche(search.Text);
search.SearchIconClicked += (s, e) => LancerRecherche(search.Text);
search.SuggestionChosen += (s, e) => LancerRecherche(e.Suggestion?.ToString() ?? """");";
            code_NumericUpDownCustom.Text = @"<custom:NumericUpDownCustom Value=""5"" Minimum=""0"" Maximum=""100"" Increment=""1"" Format=""C2""
                            Symbols=""PlusMinus"" ShowUpDownButtons=""True"" IsMouseWheelEnabled=""True""
                            ShowButtonsOnHover=""False""
                            CornerRadius=""10"" FocusedBorderBrush=""DarkBlue""
                            Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                            Prefix=""$"" Suffix=""kg""
                            BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White"" />";
            codeCS_NumericUpDownCustom.Text = @"var number = new NumericUpDownCustom();
number.Minimum = 0;
number.Maximum = 100;
number.Value = 5;
number.Increment = 1;
number.Format = ""C2""; // price: 5.00 $
double value = number.Value; // to read when validating";
            code_ComboBoxCustom.Text = @"<custom:ComboBoxCustom ItemsSource=""{Binding Categories}"" SelectedItem=""{Binding CategorieChoisie}""
                       DisplayMemberPath=""Nom"" Placeholder=""Choose..."" PlaceholderColor=""#FF808080""
                       MaxDropDownHeight=""200"" IsDropDownOpen=""False"" IsEditable=""True""
                       SelectedItemBackground=""#FF00D1FF"" SelectedItemForeground=""Black""
                       SelectedItemBorderBrush=""#FF00D1FF"" CornerRadius=""10""
                       FocusedBorderBrush=""DarkBlue"" Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                       ScrollBarThumbBrush=""#FFC8C8C8"" ScrollBarTrackBrush=""#FFF0F0F0""
                       ScrollBarHoverBrush=""#FFA8A8A8"" ScrollBarPressedBrush=""#FF808080""
                       ScrollBarWidth=""12"" ScrollBarCornerRadius=""6""
                       ScrollBarOpacity=""1"" ShowArrowButtons=""False""
                       BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White"" />";
            codeCS_ComboBoxCustom.Text = @"var combo = new ComboBoxCustom();
combo.ItemsSource = new[] { ""Documents"", ""Images"", ""Code"" };
combo.SelectedItem = ""Code"";
combo.SelectionChanged += (s, e) => AfficherChoix(combo.SelectedItem);";
            code_RadioButtonCustom.Text = @"<custom:RadioButtonCustom Content=""Petit"" GroupName=""Taille"" IsChecked=""True""
                           CheckColor=""Black"" BoxSize=""16"" BoxSpacing=""5"" BorderHover=""#FF2997DE""
                           BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                           Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"" />";
            codeCS_RadioButtonCustom.Text = @"var radio = new RadioButtonCustom();
radio.Content = ""Small"";
radio.GroupName = ""Size"";
radio.IsChecked = true;
radio.Checked += (s, e) => ChoisirTaille(""Small"");";
            code_ProgressBarCustom.Text = @"<custom:ProgressBarCustom Value=""42"" Minimum=""0"" Maximum=""100""
                          TrackBrush=""#FF555555"" FillBrush=""#FF00D1FF"" CornerRadius=""6""
                          ShowPercentage=""True"" PercentageForeground=""Black"" BarHeight=""18""
                          BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                          Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"" />";
            codeCS_ProgressBarCustom.Text = @"var barre = new ProgressBarCustom();
barre.Minimum = 0;
barre.Maximum = 100;
barre.Value = 42;
barre.ShowPercentage = true;";
            code_CircularProgressBarCustom.Text = @"<custom:CircularProgressBarCustom Value=""42"" Minimum=""0"" Maximum=""100""
                          TrackBrush=""#FF555555"" FillBrush=""#FF00D1FF""
                          RingThickness=""8"" StartAngle=""-90""
                          ShowPercentage=""True"" PercentageForeground=""Black""
                          IsIndeterminate=""False""
                          BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                          Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"" />";
            codeCS_CircularProgressBarCustom.Text = @"var anneau = new CircularProgressBarCustom();
anneau.Minimum = 0;
anneau.Maximum = 100;
anneau.Value = 42;
anneau.IsIndeterminate = true; // arc qui tourne, sans %";
            code_DatePickerCustom.Text = @"<custom:DatePickerCustom SelectedDate=""2026-12-25"" DisplayDate=""2026-12-01"" DateFormat=""dd/MM/yyyy""
                         Watermark=""Choose a date..."" WatermarkColor=""#FF808080"" FirstDayOfWeek=""Monday""
                         CalendarIconColor=""Black"" CalendarBackground=""White"" IsDropDownOpen=""False""
                         CornerRadius=""10"" FocusedBorderBrush=""DarkBlue""
                         BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                         Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"" />";
            codeCS_DatePickerCustom.Text = @"var date = new DatePickerCustom();
date.SelectedDate = new DateTime(2026, 12, 25);
date.DateFormat = ""dd/MM/yyyy"";
DateTime? choisie = date.SelectedDate; // null = pas de date";
            code_TabControlCustom.Text = @"<custom:TabControlCustom TabPosition=""Top"" TabCornerRadius=""8"" /
                        SelectedTabBackground=""#FF00D1FF"" SelectedTabForeground=""Black"" /
                        UnselectedTabBackground=""#FF2D2D2D"" UnselectedTabForeground=""White"" /
                        TabPadding=""12,6"" TabFontSize=""14"" TabFontWeight=""Normal"" /
                        TabHeight=""32"" TabSpacing=""4"" TabBackground=""Transparent"" /
                        SelectedTabBorderBrush=""#FF404040"" TabBorderBrush=""#FF404040"" /
                        ContentBackground=""White"" ContentBorderBrush=""#FF404040"" /
                        Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"">
    <TabItem Header=""Home"">
        <TextBlock Text=""Welcome to the home page."" />
    </TabItem>
    <TabItem Header=""Settings"">
        <TextBlock Text=""Here, the settings."" />
    </TabItem>
</custom:TabControlCustom>";
            codeCS_TabControlCustom.Text = @"var tabs = new TabControlCustom();
tabs.TabPosition = TabPosition.Top;
tabs.Items.Add(new TabItem { Header = ""Home"" });
onglets.SelectionChanged += (s, e) => AfficherOnglet(tabs.SelectedItem);";
            code_ExpanderCustom.Text = @"<custom:ExpanderCustom Header=""Details"" IsExpanded=""True"" ExpandDirection=""Down"" /
                       HeaderBackground=""#FF00D1FF"" HeaderForeground=""Black"" HeaderFontSize=""14"" HeaderFontWeight=""SemiBold"" /
                       ArrowColor=""Black"" ContentPadding=""0,8,0,0"" CornerRadius=""10"" /
                       BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White"" /
                       Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"">
    <TextBlock Text=""The hidden content."" />
</custom:ExpanderCustom>";
            codeCS_ExpanderCustom.Text = @"var details = new ExpanderCustom();
details.Header = ""Details"";
details.IsExpanded = true;
details.Content = new TextBlock { Text = ""The hidden content."" };";
            code_RatingCustom.Text = @"<custom:RatingCustom Value=""3"" Maximum=""5"" AllowHalfStars=""False""
                     IsReadOnly=""False"" StarSize=""24"" StarSpacing=""4"" StarShape=""Star""
                     FilledBrush=""Gold"" EmptyBrush=""#FFD3D3D3"" HoverBrush=""Orange""
                     BorderBrush=""Red"" BorderThickness=""2""
                     BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                     Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                     ValueChanged=""Rating_ValueChanged"" />";
            codeCS_RatingCustom.Text = @"var rating = new RatingCustom();
rating.Maximum = 5;
rating.Value = 3;
rating.ValueChanged += (s, e) => EnregistrerNote(e.NewValue);";
            code_FilePickerCustom.Text = @"<custom:FilePickerCustom x:Name=""myPicker"" SelectedFilePath="""" Filter=""Images|*.png;*.jpg;*.jpeg|All files|*.*""
                          DialogTitle=""Choose a file"" Mode=""Open"" ButtonContent=""Browse…""
                          InitialDirectory=""C:\Users\Public\Documents"" IsEditable=""False""
                          Watermark=""No file selected"" WatermarkColor=""#FF808080""
                          CornerRadius=""10"" FocusedBorderBrush=""DarkBlue""
                          HoverBackground=""#FFE8F4FF"" HoverBorderBrush=""Green""
                          ButtonBackground=""#FFF0F0F0"" ButtonHoverBackground=""#FFE0E0E0""
                          ButtonForeground=""Black"" DefaultExt=""json"" AddExtension=""True"" ShowTextBox=""True""
                          BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                          Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                          FilePicked=""MyPicker_FilePicked"" />";
            codeCS_FilePickerCustom.Text = @"var picker = new FilePickerCustom();
picker.Filter = ""Images|*.png;*.jpg;*.jpeg|All files|*.*"";
picker.Mode = FilePickerMode.Open;
picker.FilePicked += (s, e) => OuvrirFichier(picker.SelectedFilePath);";
            code_ColorPickerCustom.Text = @"<custom:ColorPickerCustom SelectedColor=""Red"" IsDropDownOpen=""False""
                     CornerRadius=""10"" FocusedBorderBrush=""DarkBlue""
                     HexWatermark=""#RRGGBB"" HexWatermarkColor=""#FF808080""
                     BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                     Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                     ColorChanged=""Picker_ColorChanged"" />";
            codeCS_ColorPickerCustom.Text = @"var picker = new ColorPickerCustom();
picker.SelectedColor = Colors.Red;
picker.PresetColors = new ObservableCollection<Color> { Colors.Red, Colors.Green, Colors.Blue, Colors.Yellow };
picker.ColorChanged += (s, e) => AppliquerCouleur(e.NewColor);";
            code_TimePickerCustom.Text = @"<custom:TimePickerCustom SelectedTime=""14:30:45.250"" TimeFormat=""HH:mm:ss.fff""
                         Watermark=""Choose a time..."" WatermarkColor=""#FF808080""
                         ClockIconColor=""Black"" PopupBackground=""White"" PopupForeground=""Red"" IsDropDownOpen=""False""
                         MinuteStep=""1"" MillisecondStep=""250"" CornerRadius=""10"" FocusedBorderBrush=""DarkBlue""
                         BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                         Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                         TimeChanged=""MyTime_TimeChanged"" />";
            codeCS_TimePickerCustom.Text = @"var heure = new TimePickerCustom();
heure.SelectedTime = new TimeSpan(14, 30, 0);
heure.TimeFormat = ""HH:mm"";
heure.TimeChanged += (s, e) => AfficherHeure(e.NewValue);";
            code_TagBoxCustom.Text = @"<custom:TagBoxCustom Watermark=""Ajoute un tag..."" WatermarkColor=""#FF808080""
                     CornerRadius=""10"" FocusedBorderBrush=""DarkBlue""
                     TagBackground=""#FFD6EAF8"" TagForeground=""#FF1A5276""
                     TagCornerRadius=""1000"" TagSpacing=""6""
                     AllowDuplicates=""False"" MaxTags=""0""
                     BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                     Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                     TagAdded=""MesTags_TagAdded"" TagRemoved=""MesTags_TagRemoved"" />";
            codeCS_TagBoxCustom.Text = @"var tags = new TagBoxCustom();
tags.TryAddTag(""C#"");
tags.TagAdded += (s, e) => SauvegarderTags(tags.Tags);
tags.TagRemoved += (s, e) => SauvegarderTags(tags.Tags);";
            code_ToastCustom.Text = @"<custom:ToastCustom Title=""File saved"" Message=""Your document is saved."" /
                      Duration=""4"" ShowProgressBar=""True"" Position=""BottomLeft"" /
                      ShowCloseButton=""True"" TitleForeground=""Black"" MessageForeground=""Black"" /
                      Background=""White"" CornerRadius=""8"" BorderBrush=""#FFABADB3"" BorderThickness=""1"" /
                      ProgressBarBrush=""Black"" ProgressBarHeight=""4"" /
                      ProgressTrackBrush=""#FFFFF9C4"" ProgressBarCornerRadius=""0"" /
                      BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White"" /
                      Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"" /
                      IsOpen=""True"" Click=""MonToast_Click"" Closed=""MonToast_Closed"" />";
            codeCS_ToastCustom.Text = @"var toast = new ToastCustom();
toast.Title = ""File saved"";
toast.Message = ""Your document is saved."";
toast.Duration = 4;
toast.IsOpen = true; // open it
toast.Click += (s, e) => RouvrirPage();
toast.Closed += (s, e) => EnchainerToast();";
            code_AutoCompleteBoxCustom.Text = @"<custom:AutoCompleteBoxCustom Text="""" ItemsSource=""{Binding Villes}""
                      DisplayMemberPath=""Nom"" FilterMode=""Contains"" MaxSuggestions=""0""
                      MaxDropDownHeight=""200"" IsDropDownOpen=""False""
                      Watermark=""Tape une ville..."" WatermarkColor=""#FF808080""
                      CornerRadius=""10"" FocusedBorderBrush=""DarkBlue""
                      SuggestionBackground=""White"" SuggestionForeground=""Black""
                      SelectedSuggestionBackground=""#FF00D1FF"" SelectedSuggestionForeground=""Black""
                      DropdownBackground=""LightYellow"" DropdownBorderBrush=""Red""
                      DropdownBorderThickness=""3"" DropdownCornerRadius=""0""
                      SuggestionHoverBackground=""Orange"" SuggestionHoverForeground=""DarkRed""
                      BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                      Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                      SuggestionSelected=""Auto_SuggestionSelected"" />";
            codeCS_AutoCompleteBoxCustom.Text = @"var auto = new AutoCompleteBoxCustom();
auto.ItemsSource = new[] { ""Montréal"", ""Québec"", ""Laval"" };
auto.FilterMode = AutoCompleteFilterMode.Contains;
auto.SuggestionSelected += (s, e) => AfficherChoix(e.Suggestion);";
            code_SegmentedControlCustom.Text = @"<custom:SegmentedControlCustom ItemsSource=""{Binding Periodes}"" SelectedIndex=""1""
                     SelectedItem=""{Binding PeriodeChoisie}"" DisplayMemberPath=""Nom""
                     SelectedBackground=""#FF00D1FF"" SelectedForeground=""Black""
                     HoverBackground=""#FFE8E8E8"" CornerRadius=""10"" SegmentSpacing=""0""
                     Orientation=""Horizontal"" Padding=""12,6,12,6"" FontSize=""14""
                     ImageSize=""20"" ImageSpacing=""8""
                     BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                     Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                     SelectionChanged=""MonSeg_SelectionChanged"" />";
            codeCS_SegmentedControlCustom.Text = @"var seg = new SegmentedControlCustom();
seg.ItemsSource = new[] { ""Day"", ""Week"", ""Month"" };
seg.SelectedIndex = 1;
seg.SelectionChanged += (s, e) => AfficherPeriode(seg.SelectedItem);
SegmentedItem day = new SegmentedItem(""Day"", new BitmapImage(new Uri(""Images/soleil.png"", UriKind.Relative)));";
            code_ScrollViewerCustom.Text = @"<custom:ScrollViewerCustom Height=""150"" VerticalScrollBarVisibility=""Auto"" HorizontalScrollBarVisibility=""Auto""
                     ScrollBarThumbBrush=""#FFC8C8C8"" ScrollBarTrackBrush=""#FFF0F0F0""
                     ScrollBarHoverBrush=""#FFA8A8A8"" ScrollBarPressedBrush=""#FF808080""
                     ScrollBarWidth=""12"" ScrollBarCornerRadius=""6""
                     ScrollBarOpacity=""1"" ShowArrowButtons=""False"">
    <StackPanel>
        <TextBlock Text=""Long content..."" />
    </StackPanel>
</custom:ScrollViewerCustom>";
            codeCS_ScrollViewerCustom.Text = @"var scroller = new ScrollViewerCustom();
scroller.Content = new StackPanel(); // the long content goes inside
scroller.ScrollToVerticalOffset(100); // scroll in code";
            code_RangeSliderCustom.Text = @"<custom:RangeSliderCustom Minimum=""0"" Maximum=""100"" LowerValue=""20"" UpperValue=""80""
                     FillBrush=""#FF00D1FF"" TrackBrush=""#FF555555"" ThumbBrush=""#FF00D1FF""
                     ThumbSize=""18"" Orientation=""Horizontal"" CornerRadius=""1000""
                     ValueTooltip=""True"" ValueTooltipFormat=""0.##"" ValueTooltipCombined=""True""
                     BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                     Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                     LowerValueChanged=""MonSlider_LowerValueChanged"" UpperValueChanged=""MonSlider_UpperValueChanged"" />";
            codeCS_RangeSliderCustom.Text = @"var range = new RangeSliderCustom();
range.Minimum = 0;
range.Maximum = 100;
range.LowerValue = 20;
range.UpperValue = 80;
range.LowerValueChanged += (s, e) => AfficherPlage(range.LowerValue, range.UpperValue);
range.UpperValueChanged += (s, e) => AfficherPlage(range.LowerValue, range.UpperValue);
range.ValueTooltip = true;
range.ValueTooltipCombined = true; // a single bubble “20 – 80”";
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
            code_DividerCustom.Text = @"<custom:DividerCustom Orientation=""Horizontal"" Thickness=""1"" LineBrush=""#FFABADB3""
                     LineStyle=""Solid"" Text=""ou"" TextForeground=""White""
                     TextSpacing=""24"" TextCornerRadius=""1000"" TextBackground=""#FF42A227"" TextPadding=""24,8""
                     TextLineGap=""0"" Spacing=""8"" Background=""White""
                     BadgeText=""3"" BadgePosition=""TopRight"" BadgeBackground=""#FFE53935"" BadgeForeground=""White"" />";
            codeCS_DividerCustom.Text = @"var separateur = new DividerCustom();
separateur.Text = ""ou"";
separateur.LineStyle = DividerLineStyle.Solid;
separateur.Thickness = 1;";
            code_RichTextBoxCustom.Text = @"<custom:RichTextBoxCustom Text=""Hello world"" Watermark=""Write your note here...""
                      CornerRadius=""10"" FocusedBorderBrush=""DarkBlue"" ShowToolbar=""True""
                      MarkdownPreview=""False"" Zoom=""1"" SearchText="""" IsReadOnly=""False""
                      SpellCheckEnabled=""False"" Neon=""False"" NeonColor=""Cyan"" NeonRadius=""20""
                      ToolbarBackground=""White"" ToolbarButtonBackground=""#00000000""
                      ToolbarButtonHoverBackground=""#14000000"" ToolbarButtonPressedBackground=""#29000000""
                      ToolbarButtonActiveBackground=""#FFC7E8F3"" ToolbarButtonForeground=""Black""
                      ToolbarButtonCornerRadius=""4"" BadgeText=""3"" BadgePosition=""TopRight""
                      BadgeBackground=""#FFE53935"" BadgeForeground=""White"" />";
            codeCS_RichTextBoxCustom.Text = @"var monTexte = new RichTextBoxCustom();
monTexte.Text = ""Hello world"";
monTexte.ShowToolbar = true;
monTexte.MarkdownPreview = true;
monTexte.SearchText = ""fox"";
bool trouve = monTexte.FindNext(); // selects the next ""fox""
int mots = monTexte.WordCount; // read-only
monTexte.TextChanged += (s, e) => CompterMots(monTexte.WordCount);";
            code_Themes.Text = @"// A custom theme (green accent), registered then applied:
Theme green = new Theme { Name = ""Green"", Accent = new SolidColorBrush((Color)ColorConverter.ConvertFromString(""#FF42A227"")) };
ThemeManager.RegisterTheme(""Green"", green);
ThemeManager.ApplyTheme(""Green""); // or ApplyTheme(""Dark"") / ApplyTheme(""Light"")
// The active theme is readable in code, and the event warns when it changes:
Theme? active = ThemeManager.Current; // the theme applied right now
ThemeManager.ThemeChanged += (s, e) => Console.WriteLine(""Theme: "" + e.Name);";
            code_Data.Text = @"// Set data in XAML: DataHelper.Data=""groupe=menu;nom=Home""
// Read / change them in code:
string? group = DataHelper.GetDataValue(myButton, ""groupe""); // ""menu""
DataHelper.SetDataValue(myButton, ""priorite"", ""2"");
bool hasName = DataHelper.HasDataValue(myButton, ""nom"");
// Find a whole group under the window:
var menuGroup = DataHelper.FindByData(myWindow, ""groupe"", ""menu"");
foreach (DependencyObject el in menuGroup) { /* do this for each object */ }
// Find by key name, whatever the value:
var withGroup = DataHelper.FindByDataName(myWindow, ""groupe"");
// Read them all at once, or clear them all:
var all = DataHelper.GetAllData(myButton); // dictionary name -> value
DataHelper.RemoveDataValue(myButton, ""priorite"");
DataHelper.ClearDataValues(myButton);
// Be warned when a data changes:
DataHelper.DataChanged += (s, e) => Console.WriteLine($""{e.Name} : {e.OldValue} -> {e.NewValue}"");";
            code_Neon.Text = @"// The neon in XAML:
<custom:ButtonCustom Content=""Example"" Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"" />
// The neon in C#:
myButton.Neon = true;
myButton.NeonColor = Colors.Cyan;
myButton.NeonRadius = 20;";
            code_RoundedCorners.Text = @"// The corners in XAML: one number for all 4, or 4 numbers
// (top-left, top-right, bottom-right, bottom-left):
<custom:ButtonCustom Content=""Example"" CornerRadius=""8"" />
<custom:ButtonCustom Content=""Example"" CornerRadius=""8,4,8,4"" />
// The corners in C#:
myButton.CornerRadius = new CornerRadius(8);
myButton.CornerRadius = new CornerRadius(8, 4, 8, 4);";
            code_Badge.Text = @"// The badge in XAML:
<custom:ButtonCustom Content=""Example"" BadgeText=""3"" BadgePosition=""TopRight""
                     BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                     BadgeBorderBrush=""White"" BadgeBorderThickness=""2"" />
// The badge in C#:
myButton.BadgeText = ""3"";
myButton.BadgePosition = BadgePosition.TopRight;
myButton.BadgeBackground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(""#FFE53935""));";
            code_Border.Text = @"// The border in XAML:
<custom:TextBoxCustom Watermark=""Write here..."" BorderBrush=""#FF555555"" BorderThickness=""1""
                      FocusedBorderBrush=""#FF00D1FF"" />
// The border in C#:
myField.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(""#FF555555""));
myField.BorderThickness = new Thickness(1);
myField.FocusedBorderBrush = Brushes.Cyan; // fields only";
            code_Watermark.Text = @"// The watermark in XAML:
<custom:TextBoxCustom Watermark=""Write here..."" WatermarkColor=""Gray"" />
// The watermark in C#:
myField.Watermark = ""Write here..."";
myField.WatermarkColor = Brushes.Gray;";
            code_Generator.Text = @"// A button generated here, in XAML and in C#:
<custom:ButtonCustom Content=""Example"" CornerRadius=""8"" Neon=""True"" NeonColor=""#FF00FFFF"" NeonRadius=""20"" BadgeText=""3"" />
// The same in C#:
var control = new ButtonCustom();
control.Content = ""Example"";
control.CornerRadius = new CornerRadius(8);
control.Neon = true;
control.NeonColor = (Color)ColorConverter.ConvertFromString(""#FF00FFFF"");
control.NeonRadius = 20;
control.BadgeText = ""3"";";
        }

        // ===== Pages de propriétés partagées (v47) =====

        // Contrôles qui ont chaque propriété partagée (vérifié dans le code
        // de la librairie : Néon = 28, Coins = 29, Badge = 29, Watermark = 11).
        // Bordure : BorderBrush/BorderThickness viennent de WPF, tous les
        // contrôles les ont ; FocusedBorderBrush : 13 champs seulement.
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
        private static readonly string[] _controlesNeon =
            _tousControlesPartages.Except(new[] { "ListBoxCustom", "DividerCustom", "ScrollViewerCustom" }).ToArray();
        private static readonly string[] _controlesCoins =
            _tousControlesPartages.Except(new[] { "CircularProgressBarCustom", "RatingCustom" }).ToArray();
        private static readonly string[] _controlesBadge =
            _tousControlesPartages.Except(new[] { "TabControlCustom", "ScrollViewerCustom" }).ToArray();
        private static readonly string[] _controlesWatermark =
        {
            "AutoCompleteBoxCustom", "ColorPickerCustom", "DatePickerCustom",
            "FilePickerCustom", "PasswordBoxCustom", "PasswordRevealCustom", "RichTextBoxCustom",
            "SearchBoxCustom", "TagBoxCustom", "TextBoxCustom", "TimePickerCustom",
        };
        private static readonly string[] _champsFocus =
        {
            "AutoCompleteBoxCustom", "ColorPickerCustom", "ComboBoxCustom",
            "DatePickerCustom", "FilePickerCustom", "NumericUpDownCustom",
            "PasswordBoxCustom", "PasswordRevealCustom", "RichTextBoxCustom", "SearchBoxCustom",
            "TagBoxCustom", "TextBoxCustom", "TimePickerCustom",
        };

        // Le texte d'un lien EST le nom de sa page (ex. « Néon »,
        // « Coins arrondis ») : un seul handler pour tous les liens
        // « Propriétés partagées » des 30 pages de contrôles.
        private void LienPage_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Hyperlink lien && lien.Inlines.FirstInline is Run texte)
                ShowPage(texte.Text);
        }

        private void InitialiserPagesPartagees()
        {
            neonListe.ItemsSource = _controlesNeon.ToList();
            coinsListe.ItemsSource = _controlesCoins.ToList();
            badgeListe.ItemsSource = _controlesBadge.ToList();
            bordureListe.ItemsSource = _tousControlesPartages.ToList();
            watermarkListe.ItemsSource = _controlesWatermark.ToList();
            neonListe.SelectedIndex = 0;
            coinsListe.SelectedIndex = 0;
            badgeListe.SelectedIndex = 0;
            bordureListe.SelectedIndex = 0;
            watermarkListe.SelectedIndex = 0;
            // Câblage en code (comme navSearch / les listes de navigation) : le compilateur
            // XAML ne résout pas TextChanged / SelectionChanged sur ces
            // contrôles custom quand l'événement vient de la base WPF.
            neonSearch.TextChanged += NeonSearch_TextChanged;
            neonListe.SelectionChanged += NeonListe_SelectionChanged;
            coinsSearch.TextChanged += CoinsSearch_TextChanged;
            coinsListe.SelectionChanged += CoinsListe_SelectionChanged;
            badgeSearch.TextChanged += BadgeSearch_TextChanged;
            badgeListe.SelectionChanged += BadgeListe_SelectionChanged;
            bordureSearch.TextChanged += BordureSearch_TextChanged;
            bordureListe.SelectionChanged += BordureListe_SelectionChanged;
            watermarkSearch.TextChanged += WatermarkSearch_TextChanged;
            watermarkListe.SelectionChanged += WatermarkListe_SelectionChanged;
            badgePosition.ItemsSource = new[] { "TopRight", "TopLeft", "BottomRight", "BottomLeft" };
            filtreCategorie.ItemsSource = new[] { "All", "Fruits", "Vegetables" };
            // ComboBoxCustom n'a pas d'événement de sélection : on surveille
            // la propriété SelectedItem directement (comme pour les nombres).
            SurveillerSelection(badgePosition, MajBadge);
            SurveillerSelection(filtreCategorie, FiltrerCategorie);
            badgePosition.SelectedItem = "TopRight";
            filtreCategorie.SelectedItem = "All";
            // Les NumericUpDown n'ont pas d'événement ValueChanged : on
            // surveille la propriété Value directement.
            SurveillerNombre(neonRayon, MajNeon);
            SurveillerNombre(coinsRayon, MajCoins);
            SurveillerNombre(coinsHG, MajCoins);
            SurveillerNombre(coinsHD, MajCoins);
            SurveillerNombre(coinsBD, MajCoins);
            SurveillerNombre(coinsBG, MajCoins);
            SurveillerNombre(badgeEpaisseur, MajBadge);
            SurveillerNombre(bordureEpaisseur, MajBordure);
            // DataChanged : le suivi de la carte « Réagir à un changement ».
            DataHelper.DataChanged += SuiviDataChanged;
            InitialiserGenerateur();
        }

        private static void SurveillerNombre(NumericUpDownCustom numerique, Action maj)
        {
            DependencyPropertyDescriptor
                .FromProperty(NumericUpDownCustom.ValueProperty, typeof(NumericUpDownCustom))
                ?.AddValueChanged(numerique, (s, e) => maj());
        }

        private static void SurveillerSelection(ComboBoxCustom combo, Action maj)
        {
            DependencyPropertyDescriptor
                .FromProperty(ComboBoxCustom.SelectedItemProperty, typeof(ComboBoxCustom))
                ?.AddValueChanged(combo, (s, e) => maj());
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
            if (controle is PasswordBoxCustom motDePasse && !string.IsNullOrEmpty(motDePasse.Password))
                attrs += $" Password=\"{XmlAttr(motDePasse.Password)}\"";
            if (controle is PasswordRevealCustom motDePasseVisible && !string.IsNullOrEmpty(motDePasseVisible.Password))
                attrs += $" Password=\"{XmlAttr(motDePasseVisible.Password)}\"";
            return attrs;
        }

        private static string XamlGenere(Control controle, string attributs) =>
            $"<custom:{controle.GetType().Name}{AttributsDemo(controle)} {attributs} />";

        // Crée un contrôle par son nom, avec des réglages par défaut pour
        // que la démo soit visible (contenu, éléments de liste, valeurs...).
        private static Control? CreerControleDemo(string nom)
        {
            Type? type = Type.GetType("CustomObjectWPF.Model." + nom + ", CustomObjectWPF");
            if (type == null || Activator.CreateInstance(type) is not Control controle) return null;
            controle.Width = 240;
            controle.HorizontalAlignment = HorizontalAlignment.Center;
            switch (nom)
            {
                case "ButtonCustom": ((ButtonCustom)controle).Content = "Example"; break;
                case "CheckBoxCustom": ((CheckBoxCustom)controle).Content = "Example"; break;
                case "CardCustom": ((CardCustom)controle).Title = "Example"; break;
                case "SliderCustom": ((SliderCustom)controle).Value = 50; break;
                case "ListBoxCustom":
                    ((ListBoxCustom)controle).ItemsSource = new[] { "One", "Two", "Three" };
                    controle.Height = 120;
                    break;
                case "TextBoxCustom": ((TextBoxCustom)controle).Text = "Example"; break;
                case "PasswordBoxCustom": ((PasswordBoxCustom)controle).Password = "Example"; break;
                case "PasswordRevealCustom": ((PasswordRevealCustom)controle).Password = "Example"; break;
                case "SearchBoxCustom": ((SearchBoxCustom)controle).Watermark = "Search..."; break;
                case "NumericUpDownCustom": ((NumericUpDownCustom)controle).Value = 5; break;
                case "ComboBoxCustom":
                    ((ComboBoxCustom)controle).ItemsSource = new[] { "One", "Two", "Three" };
                    ((ComboBoxCustom)controle).SelectedItem = "Un";
                    break;
                case "RadioButtonCustom": ((RadioButtonCustom)controle).Content = "Example"; break;
                case "ProgressBarCustom": ((ProgressBarCustom)controle).Value = 60; break;
                case "CircularProgressBarCustom": ((CircularProgressBarCustom)controle).Value = 60; break;
                case "TabControlCustom":
                    ((TabControlCustom)controle).Items.Add(new TabItem { Header = "Onglet 1", Content = new TextBlock { Text = "Contenu 1" } });
                    ((TabControlCustom)controle).Items.Add(new TabItem { Header = "Onglet 2", Content = new TextBlock { Text = "Contenu 2" } });
                    break;
                case "ExpanderCustom":
                    ((ExpanderCustom)controle).Header = "Example";
                    ((ExpanderCustom)controle).IsExpanded = true;
                    ((ExpanderCustom)controle).Content = new TextBlock { Text = "Expanded content" };
                    break;
                case "RatingCustom": ((RatingCustom)controle).Value = 3; break;
                case "TagBoxCustom":
                    AppliquerPropriete(controle, "Tags", new ObservableCollection<string> { "One", "Two" });
                    break;
                case "ToastCustom": ((ToastCustom)controle).IsOpen = true; break;
                case "AutoCompleteBoxCustom":
                    ((AutoCompleteBoxCustom)controle).ItemsSource = new[] { "Apple", "Banana", "Orange" };
                    break;
                case "SegmentedControlCustom":
                    ((SegmentedControlCustom)controle).ItemsSource = new[] { "One", "Two", "Three" };
                    ((SegmentedControlCustom)controle).SelectedIndex = 0;
                    break;
                case "ScrollViewerCustom":
                    controle.Height = 120;
                    ((ScrollViewerCustom)controle).Content = new StackPanel
                    {
                        Children =
                        {
                            new TextBlock { Text = "Ligne 1" },
                            new TextBlock { Text = "Ligne 2" },
                            new TextBlock { Text = "Ligne 3" },
                            new TextBlock { Text = "Ligne 4" },
                            new TextBlock { Text = "Ligne 5" },
                        }
                    };
                    break;
                case "RangeSliderCustom":
                    ((RangeSliderCustom)controle).LowerValue = 20;
                    ((RangeSliderCustom)controle).UpperValue = 80;
                    break;
                case "PaginationCustom":
                    ((PaginationCustom)controle).TotalPages = 10;
                    ((PaginationCustom)controle).CurrentPage = 3;
                    break;
                case "DividerCustom": ((DividerCustom)controle).Text = "ou"; break;
            }
            return controle;
        }

        // ----- Néon -----

        private void MajNeon()
        {
            if (neonDemo.Content is not Control controle) return;
            AppliquerPropriete(controle, "Neon", neonOn.IsChecked == true);
            AppliquerPropriete(controle, "NeonColor", neonCouleur.SelectedColor);
            AppliquerPropriete(controle, "NeonRadius", neonRayon.Value);
            neonXaml.Text = XamlGenere(controle,
                $"Neon=\"{neonOn.IsChecked == true}\" NeonColor=\"{Hex(neonCouleur.SelectedColor)}\" NeonRadius=\"{neonRayon.Value:0.#}\"");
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
            if (coinsDemo.Content is not Control controle) return;
            bool differents = coinsDifferents.IsChecked == true;
            coinsQuatre.Visibility = differents ? Visibility.Visible : Visibility.Collapsed;
            CornerRadius coins = differents
                ? new CornerRadius(coinsHG.Value, coinsHD.Value, coinsBD.Value, coinsBG.Value)
                : new CornerRadius(coinsRayon.Value);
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
            coinsDemo.Content = controle;
            MajCoins();
        }

        // ----- Badge -----

        private void MajBadge()
        {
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
            if (watermarkDemo.Content is not Control controle) return;
            AppliquerPropriete(controle, "Watermark", watermarkTexte.Text ?? string.Empty);
            AppliquerPropriete(controle, "WatermarkColor", new SolidColorBrush(watermarkCouleur.SelectedColor));
            watermarkXaml.Text = XamlGenere(controle,
                $"Watermark=\"{XmlAttr(watermarkTexte.Text ?? string.Empty)}\" WatermarkColor=\"{Hex(watermarkCouleur.SelectedColor)}\"");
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
                ? $"All required fields are filled ({requis.Count} checked)."
                : "Missing: " + string.Join(", ", vides) + ".";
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
            txtPrioResultat.Text = "Colored: haute = red, moyenne = orange, basse = green.";
        }

        private void BasculerGroupe_Click(object sender, RoutedEventArgs e)
        {
            bool actif = optActif.IsChecked == true;
            foreach (DependencyObject el in DataHelper.FindByData(this, "groupe", "options"))
                if (el is UIElement u) u.IsEnabled = actif;
            txtOptResultat.Text = actif
                ? "The group is active: 3 controls."
                : "The group is disabled: 3 controls.";
        }

        private void FiltrerCategorie()
        {
            string choix = filtreCategorie.SelectedItem as string ?? "All";
            string? categorie = choix switch { "Fruits" => "fruit", "Vegetables" => "legume", _ => null };
            foreach (DependencyObject el in DataHelper.FindByDataName(this, "categorie"))
                if (el is UIElement u)
                    u.Visibility = categorie == null || DataHelper.GetDataValue(el, "categorie") == categorie
                        ? Visibility.Visible : Visibility.Collapsed;
            int visibles = DataHelper.FindByDataName(this, "categorie")
                .Count(el => el is UIElement u && u.Visibility == Visibility.Visible);
            txtFiltreResultat.Text = categorie == null
                ? "All categories: 4 items."
                : $"Category {choix}: {visibles} item(s).";
        }

        private void RetrouverId_Click(object sender, RoutedEventArgs e)
        {
            foreach (DependencyObject el in DataHelper.FindByDataName(this, "id"))
                if (el is ButtonCustom b) b.BadgeText = string.Empty;
            string id = idSaisi.Text?.Trim() ?? string.Empty;
            var trouves = DataHelper.FindByData(this, "id", id);
            if (trouves.Count == 1 && trouves[0] is ButtonCustom trouve)
            {
                trouve.BadgeText = "✓";
                txtIdResultat.Text = $"Found: {DataHelper.GetDataValue(trouve, "nom")} (id {id}).";
            }
            else
                txtIdResultat.Text = $"No object with id “{id}” (try 101, 102 or 103).";
        }

        private void BasculerFavori_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not ButtonCustom bouton) return;
            bool estFavori = DataHelper.GetDataValue(bouton, "favori") == "oui";
            DataHelper.SetDataValue(bouton, "favori", estFavori ? "non" : "oui");
            bouton.BadgeText = estFavori ? string.Empty : "★";
            var favoris = DataHelper.FindByData(this, "favori", "oui");
            txtFavResultat.Text = favoris.Count == 0 ? "No favorites."
                : $"{favoris.Count} favorite(s): " + string.Join(", ", favoris.Select(el => DataHelper.GetDataValue(el, "nom") ?? "?")) + ".";
        }

        private void CompterFavoris_Click(object sender, RoutedEventArgs e)
        {
            var favoris = DataHelper.FindByData(this, "favori", "oui");
            txtFavResultat.Text = favoris.Count == 0 ? "No favorites."
                : $"{favoris.Count} favorite(s): " + string.Join(", ", favoris.Select(el => DataHelper.GetDataValue(el, "nom") ?? "?")) + ".";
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
            txtSuiviResultat.Text = $"The “priorite” data went from {e.OldValue} to {e.NewValue}.";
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
                ? "No more data on this button."
                : $"{donnees.Count} data item(s): " + string.Join(" ; ", donnees.Select(kv => kv.Key + "=" + kv.Value)) + ".";
        }

        private void ToutLire_Click(object sender, RoutedEventArgs e)
        {
            var donnees = DataHelper.GetAllData(btnLecture);
            txtLectureResultat.Text = donnees.Count == 0 ? "No data."
                : $"{donnees.Count} data items: " + string.Join(" ; ", donnees.Select(kv => kv.Key + "=" + kv.Value)) + ".";
        }

        private void TrouverParNom_Click(object sender, RoutedEventArgs e)
        {
            var trouves = DataHelper.FindByDataName(this, "groupe");
            var groupes = trouves.Select(el => DataHelper.GetDataValue(el, "groupe") ?? "?").Distinct().ToList();
            txtParNomResultat.Text = $"{trouves.Count} object(s) have a “groupe” data, groups: " +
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
        // Abonnements aux descripteurs (nombres, listes, dates) : on les
        // retire quand on reconstruit les éditeurs, sinon les anciens
        // éditeurs jetés resteraient abonnés.
        private readonly List<(DependencyPropertyDescriptor Descripteur, object Cible, EventHandler Handler)> _genAbonnements = new();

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
            // Démo : mêmes réglages que les playgrounds (v47), mais sans
            // la taille d'affichage — elle polluerait le code généré.
            Control? demo = CreerControleDemo(nom);
            if (demo == null) return;
            demo.ClearValue(FrameworkElement.WidthProperty);
            demo.ClearValue(FrameworkElement.HeightProperty);
            demo.ClearValue(FrameworkElement.HorizontalAlignmentProperty);
            _genDemo = demo;
            _genTemoin = Activator.CreateInstance(type) as Control;
            genApercu.Content = demo;
            ConstruireEditeursGen();
            RegenererGen();
        }

        private void SurveillerGen(DependencyObject cible, DependencyProperty dp, EventHandler handler)
        {
            DependencyPropertyDescriptor? descripteur =
                DependencyPropertyDescriptor.FromProperty(dp, cible.GetType());
            if (descripteur == null) return;
            descripteur.AddValueChanged(cible, handler);
            _genAbonnements.Add((descripteur, cible, handler));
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

        private void ConstruireEditeursGen()
        {
            foreach (var (descripteur, cible, handler) in _genAbonnements)
                descripteur.RemoveValueChanged(cible, handler);
            _genAbonnements.Clear();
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
                string genre = GenreEditeurGen(dp.PropertyType);
                if (genre == string.Empty) { ignores++; continue; }
                string section = declaree == _genType ? "own" : "inherited";
                if (section != sectionCourante)
                {
                    sectionCourante = section;
                    var titre = new TextBlock
                    {
                        Text = section == "own" ? "Control properties" : "Properties inherited from WPF",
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
                    Text = $"{ignores} propertie(s) not editable here (lists, images, computed values...) — set in code.",
                    FontSize = 12,
                    FontStyle = FontStyles.Italic,
                    Foreground = TryFindResource("ThemeForeground") as Brush ?? Brushes.Black,
                    TextWrapping = TextWrapping.Wrap,
                    Margin = new Thickness(0, 14, 0, 0),
                });
            }
            AppliquerFiltreGen();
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
                    return bascule;
                }
                case "double":
                case "int":
                {
                    var nombre = new NumericUpDownCustom
                    {
                        Width = 160, Height = 36, HorizontalAlignment = HorizontalAlignment.Left,
                        Minimum = -10000, Maximum = 10000,
                        Format = genre == "int" ? "0" : "0.##",
                        Value = courant is double d ? d : courant is int i ? i : 0,
                    };
                    nombre.Tag = (dp, genre);
                    SurveillerGen(nombre, NumericUpDownCustom.ValueProperty, GenNombre_Changed);
                    return nombre;
                }
                case "CornerRadius":
                case "Thickness":
                {
                    // 4 chiffres : coins = haut-gauche, haut-droite,
                    // bas-droite, bas-gauche ; épaisseur = gauche, haut,
                    // droite, bas. NaN (ex. TextPadding par défaut) = 0.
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
                        nombre.Tag = (dp, genre, rangee);
                        SurveillerGen(nombre, NumericUpDownCustom.ValueProperty, GenNombre_Changed);
                        rangee.Children.Add(nombre);
                    }
                    return rangee;
                }
                case "Brush":
                {
                    var couleurs = new ColorPickerCustom
                    {
                        Width = 240, Height = 36, HorizontalAlignment = HorizontalAlignment.Left,
                        SelectedColor = (courant as SolidColorBrush)?.Color ?? Colors.Black,
                    };
                    couleurs.Tag = (dp, genre);
                    couleurs.ColorChanged += GenCouleur_Changed;
                    return couleurs;
                }
                case "Color":
                {
                    var couleurs = new ColorPickerCustom
                    {
                        Width = 240, Height = 36, HorizontalAlignment = HorizontalAlignment.Left,
                        SelectedColor = courant is Color c ? c : Colors.Black,
                    };
                    couleurs.Tag = (dp, genre);
                    couleurs.ColorChanged += GenCouleur_Changed;
                    return couleurs;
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
                    SurveillerGen(combo, ComboBoxCustom.SelectedItemProperty, GenSelection_Changed);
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
                    SurveillerGen(combo, ComboBoxCustom.SelectedItemProperty, GenSelection_Changed);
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
                    SurveillerGen(combo, ComboBoxCustom.SelectedItemProperty, GenSelection_Changed);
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
                    SurveillerGen(combo, ComboBoxCustom.SelectedItemProperty, GenSelection_Changed);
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
                    SurveillerGen(combo, ComboBoxCustom.SelectedItemProperty, GenSelection_Changed);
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
                    SurveillerGen(date, DatePickerCustom.SelectedDateProperty, GenDate_Changed);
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
                    SurveillerGen(heure, TimePickerCustom.SelectedTimeProperty, GenHeure_Changed);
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
            if (sender is ToggleSwitchCustom bascule && bascule.Tag is DependencyProperty dp)
                AppliquerGen(dp, bascule.IsChecked);
        }

        private void GenTexte_Changed(object sender, RoutedEventArgs e)
        {
            if (sender is not TextBoxCustom texte || texte.Tag is not (DependencyProperty dp, string genre)) return;
            object? valeur = genre == "char"
                ? texte.Text.Length == 0 ? _genTemoin?.GetValue(dp) : texte.Text[0]
                : texte.Text;
            AppliquerGen(dp, valeur);
        }

        private void GenCouleur_Changed(object sender, RoutedEventArgs e)
        {
            if (sender is not ColorPickerCustom couleurs || couleurs.Tag is not (DependencyProperty dp, string genre)) return;
            object? valeur = genre == "Brush"
                ? new SolidColorBrush(couleurs.SelectedColor)
                : couleurs.SelectedColor;
            AppliquerGen(dp, valeur);
        }

        private void GenNombre_Changed(object? sender, EventArgs e)
        {
            if (sender is not NumericUpDownCustom nombre) return;
            if (nombre.Tag is (DependencyProperty dp, string genre, StackPanel rangee))
            {
                var nombres = rangee.Children.OfType<NumericUpDownCustom>().ToArray();
                if (nombres.Length != 4) return;
                double[] v = nombres.Select(n => n.Value).ToArray();
                object? valeur = genre == "CornerRadius"
                    ? new CornerRadius(v[0], v[1], v[2], v[3])
                    : new Thickness(v[0], v[1], v[2], v[3]);
                AppliquerGen(dp, valeur);
            }
            else if (nombre.Tag is (DependencyProperty dpSimple, string genreSimple))
            {
                object? valeur = genreSimple == "int" ? (int)Math.Round(nombre.Value) : nombre.Value;
                AppliquerGen(dpSimple, valeur);
            }
        }

        private void GenSelection_Changed(object? sender, EventArgs e)
        {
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
            if (sender is not DatePickerCustom date || date.Tag is not DependencyProperty dp) return;
            object? valeur = date.SelectedDate ?? _genTemoin?.GetValue(dp);
            AppliquerGen(dp, valeur);
        }

        private void GenHeure_Changed(object? sender, EventArgs e)
        {
            if (sender is not TimePickerCustom heure || heure.Tag is not DependencyProperty dp) return;
            object? valeur = heure.SelectedTime ?? _genTemoin?.GetValue(dp);
            AppliquerGen(dp, valeur);
        }

        private void AppliquerGen(DependencyProperty dp, object? valeur)
        {
            _genDemo?.SetValue(dp, valeur);
            RegenererGen();
        }

        // Seulement ce qui a changé par rapport au contrôle de base
        // (le témoin) : le XAML et le C# générés restent courts.
        private void RegenererGen()
        {
            if (_genDemo == null || _genTemoin == null || _genType == null) return;
            var attrsXaml = new List<string>();
            var lignesCs = new List<string>();
            foreach (var (nom, dp) in _genDps)
            {
                object? actuel = _genDemo.GetValue(dp);
                object? base_ = _genTemoin.GetValue(dp);
                if (ValeursEgalesGen(actuel, base_)) continue;
                string genre = GenreEditeurGen(dp.PropertyType);
                if (genre == string.Empty) continue;
                string? xaml = FormaterXamlGen(actuel, genre);
                string? cs = FormaterCSharpGen(actuel, dp.PropertyType, genre);
                if (xaml != null) attrsXaml.Add($"{nom}=\"{xaml}\"");
                if (cs != null) lignesCs.Add($"controle.{nom} = {cs};");
            }
            string nomType = _genType.Name;
            genXaml.Text = attrsXaml.Count == 0
                ? $"<custom:{nomType} />"
                : $"<custom:{nomType} {string.Join(" ", attrsXaml)} />";
            genCs.Text = lignesCs.Count == 0
                ? $"var controle = new {nomType}();"
                : $"var controle = new {nomType}();\n" + string.Join("\n", lignesCs);
        }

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
            if (_pages.TryGetValue(nom, out UIElement? cible)) cible.Visibility = Visibility.Visible;
            contentScroll.ScrollToTop();
            SynchroNavGen(nom);
        }
        // Synchro de la barre latérale (v49) : la bonne liste montre la
        // page courante, les autres sont désélectionnées, et le bouton
        // Accueil est surligné quand on est dessus.
        private void SynchroNavGen(string nom)
        {
            foreach (ListBoxCustom liste in new[] { navControles, navSystemes, navPartages, navGenerateur })
            {
                if (liste.Items.Cast<string>().Contains(nom))
                {
                    if ((string?)liste.SelectedItem != nom) liste.SelectedItem = nom;
                }
                else if (liste.SelectedItem != null)
                {
                    liste.SelectedItem = null;
                }
            }
            bool accueil = nom == "Home";
            navAccueil.Background = accueil
                ? TryFindResource("ThemeAccent") as Brush ?? Brushes.Transparent
                : Brushes.Transparent;
            navAccueilTexte.Foreground = accueil
                ? Brushes.Black
                : TryFindResource("ThemeForeground") as Brush ?? Brushes.Black;
        }

        private void NavAccueil_Click(object sender, MouseButtonEventArgs e) => ShowPage("Home");


        private void NavSection_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is ListBoxCustom liste && liste.SelectedItem is string nom && nom != _pageCourante) ShowPage(nom);
        }

        private void NavSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            string filtre = navSearch.Text ?? string.Empty;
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
            // une section vide est masquée (titre + liste).
            FiltrerSectionNav(navControles, titreControles, _navControles, filtre, controlesParPropriete);
            FiltrerSectionNav(navSystemes, titreSystemes, _navSystemes, filtre, controlesParPropriete);
            FiltrerSectionNav(navPartages, titrePartages, _navPartages, filtre, controlesParPropriete);
            FiltrerSectionNav(navGenerateur, titreGenerateur, _navGenerateur, filtre, controlesParPropriete);
            // La page courante reste sélectionnée si elle est encore visible.
            SynchroNavGen(_pageCourante);
            MettreAJourSuggestions(filtre);
        }

        private static void FiltrerSectionNav(ListBoxCustom liste, TextBlock titre, string[] noms, string filtre, IEnumerable<string> parPropriete)
        {
            var visibles = noms
                .Where(n => n.Contains(filtre, StringComparison.OrdinalIgnoreCase) || parPropriete.Contains(n))
                .ToList();
            liste.ItemsSource = visibles;
            Visibility visibilite = visibles.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
            liste.Visibility = visibilite;
            titre.Visibility = visibilite;
        }

        // Le thème choisi dans la barre latérale : on l'applique, et la
        // page Thèmes (si elle est affichée) est mise à jour aussi.
        private void AppliquerThemeChoisi()
        {
            if (themeCombo.SelectedItem is string nom && ThemeManager.ApplyTheme(nom)
                && txtThemeActuel != null)
                txtThemeActuel.Text = "Active theme: " + ThemeManager.CurrentName + ".";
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
                && entree.Controle.Contains(texte, StringComparison.OrdinalIgnoreCase));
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
            if (txtSliderValeur != null) txtSliderValeur.Text = $"Value: {sliderDemo.Value:0}";
        }

        private void RatingDemo_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (txtValeurRating != null)
            {
                txtValeurRating.Text = "Value: " + e.NewValue.ToString(CultureInfo.InvariantCulture);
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
                txtPagePagination.Text = "Page : " + e.NewValue.ToString(CultureInfo.InvariantCulture);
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
                txtPlageRange.Text = "Plage : "
                    + rangeDemo.LowerValue.ToString(CultureInfo.InvariantCulture)
                    + " – " + rangeDemo.UpperValue.ToString(CultureInfo.InvariantCulture);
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
            if (txtAutoChoix != null)
                txtAutoChoix.Text = "Ville choisie : " + e.Suggestion;
        }

        private void AutoVillesDemo_SuggestionSelected(object sender, SuggestionSelectedEventArgs e)
        {
            if (txtAutoVilles != null)
                txtAutoVilles.Text = "Ville choisie : " + e.Suggestion;
        }

        private void AutoLangagesDemo_SuggestionSelected(object sender, SuggestionSelectedEventArgs e)
        {
            if (txtAutoLangages != null)
                txtAutoLangages.Text = "Langage choisi : " + e.Suggestion;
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
                txtToastClic.Text = "Click: you clicked the toast (it closed).";
            }
        }

        private void ToastClicDemo_Closed(object sender, RoutedEventArgs e)
        {
            if (txtToastClic != null)
            {
                txtToastClic.Text += " Closed : le toast a disparu.";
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
                txtTagsDemo.Text = "Last event: TagAdded “" + e.Tag + "”";
        }

        private void TagDemo_TagRemoved(object sender, TagEventArgs e)
        {
            if (txtTagsDemo != null)
                txtTagsDemo.Text = "Last event: TagRemoved “" + e.Tag + "”";
        }

        private void BtnAjouterTagDemo_Click(object sender, RoutedEventArgs e)
        {
            if (tagEvenementsDemo == null || txtTagsDemo == null) return;
            bool ajoute = tagEvenementsDemo.TryAddTag("urgent");
            txtTagsDemo.Text = ajoute
                ? "Last event: TryAddTag(\"urgent\") = added"
                : "Last event: TryAddTag(\"urgent\") = refused (already there)";
        }

        private void BtnVoirCategories_Click(object sender, RoutedEventArgs e)
        {
            if (tagCategoriesDemo == null || txtCategoriesDemo == null) return;
            txtCategoriesDemo.Text = tagCategoriesDemo.Tags == null || tagCategoriesDemo.Tags.Count == 0
                ? "Categories: (none)"
                : "Categories: " + string.Join(", ", tagCategoriesDemo.Tags);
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
                ? "Labels: (none)"
                : "Labels: " + string.Join(", ", tagTicketDemo.Tags);
        }

        private void BtnVoirRecette_Click(object sender, RoutedEventArgs e)
        {
            if (tagRecetteDemo == null || txtRecetteDemo == null) return;
            txtRecetteDemo.Text = tagRecetteDemo.Tags == null || tagRecetteDemo.Tags.Count == 0
                ? "Ingredients: (none)"
                : "Ingredients: " + string.Join(", ", tagRecetteDemo.Tags);
        }
        private void TimeDemo_TimeChanged(object sender, RoutedPropertyChangedEventArgs<TimeSpan?> e)
        {
            if (txtHeureTime != null)
            {
                txtHeureTime.Text = "Heure choisie : " + (e.NewValue.HasValue
                    ? e.NewValue.Value.ToString(@"hh\:mm", CultureInfo.InvariantCulture)
                    : "(aucune)");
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

        private void PickerImageDemo_FilePicked(object sender, RoutedEventArgs e)
        {
            if (pickerImageDemo == null || imgApercu == null || txtImageChemin == null) return;
            string chemin = pickerImageDemo.SelectedFilePath ?? string.Empty;
            if (string.IsNullOrEmpty(chemin))
            {
                txtImageChemin.Text = "No image selected.";
                return;
            }
            txtImageChemin.Text = "Selected image: " + chemin;
            try
            {
                imgApercu.Source = new BitmapImage(new Uri(chemin));
            }
            catch (Exception)
            {
                imgApercu.Source = null;
                txtImageChemin.Text = "Could not display this image: " + chemin;
            }
        }
        private void BtnLireChemin_Click(object sender, RoutedEventArgs e)
        {
            if (pickerValeurDemo == null || txtCheminLu == null) return;
            txtCheminLu.Text = string.IsNullOrEmpty(pickerValeurDemo.SelectedFilePath)
                ? "No file selected for now."
                : "Selected path: " + pickerValeurDemo.SelectedFilePath;
        }

        private void ColorDemoCouleur_ColorChanged(object sender, ColorChangedEventArgs e)
        {
            if (txtColorDemoCouleur != null)
                txtColorDemoCouleur.Text = "Hex: " + ColorPickerCustom.ToHex(e.NewColor);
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
                ? "Strong: password accepted."
                : "Too weak (" + force + ") : needs Strong — 12 characters or more, lowercase + uppercase + digit + special.";
        }

        // Valider mon regex (new in v46) : le regex est tapé dans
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
                txtRegexResultat.Text = "Invalid regex: " + (passeRegexTest.RegexError ?? "?")
                    + " — fix your regex, it was not run.";
                return;
            }
            txtRegexResultat.Text = passeRegexTest.IsValid
                ? "Valid regex, and the password matches it (IsValid = true)."
                : "Valid regex, but the password does not match it (IsValid = false).";
        }

        // CustomRegex sur le PasswordBox (new in v46) : même
        // validateur que sur le PasswordReveal — IsRegexValid dit si
        // le regex est légit, IsValid si le mot de passe le respecte.
        private void VerifierRegexBox_Click(object sender, RoutedEventArgs e)
        {
            if (passeBoxRegex == null || txtRegexBoxResultat == null) return;
            if (!passeBoxRegex.IsRegexValid)
            {
                txtRegexBoxResultat.Text = "Invalid regex: " + (passeBoxRegex.RegexError ?? "?")
                    + " — fix your regex, it was not run.";
                return;
            }
            txtRegexBoxResultat.Text = passeBoxRegex.IsValid
                ? "Valid regex, and the password matches it (IsValid = true)."
                : "Valid regex, but the password does not match it (IsValid = false).";
        }

        // Thèmes (new in v46) : le bouton porte le nom du thème
        // dans son Tag. On l'applique, et la zone de démo (qui utilise
        // les pinceaux Theme* en DynamicResource) suit toute seule.
        private void AppliquerTheme_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button bouton || bouton.Tag is not string nom) return;
            if (!ThemeManager.ApplyTheme(nom)) return;
            if (txtThemeActuel != null)
                txtThemeActuel.Text = "Active theme: " + ThemeManager.CurrentName + ".";
        }

        // Données (new in v46) : retrouve tous les objets du groupe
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
                ? "No object in the “menu” group."
                : trouves.Count + " object(s) in the “menu” group: " + string.Join(", ", noms) + ".";
        }

        // Données (new in v46) : enlève les badges ✓ mis par la recherche.
        private void ReinitialiserGroupe_Click(object sender, RoutedEventArgs e)
        {
            if (txtGroupeResultat == null) return;
            foreach (DependencyObject el in DataHelper.FindByDataName(this, "groupe"))
            {
                if (el is ButtonCustom bouton) bouton.BadgeText = null;
            }
            txtGroupeResultat.Text = "Badges cleared. Click “Find the menu group” to start over.";
        }

        // Données (new in v46) : lit les données du bouton d'exemple
        // (groupe, nom, priorite) et les affiche.
        private void LireData_Click(object sender, RoutedEventArgs e)
        {
            if (btnDataExemple == null || txtDataLecture == null) return;
            string? groupe = DataHelper.GetDataValue(btnDataExemple, "groupe");
            string? nom = DataHelper.GetDataValue(btnDataExemple, "nom");
            bool aPriorite = DataHelper.HasDataValue(btnDataExemple, "priorite");
            int nombre = DataHelper.GetAllData(btnDataExemple).Count;
            txtDataLecture.Text = "groupe = " + (groupe ?? "(none)") + ", nom = " + (nom ?? "(none)")
                + ", has a priority: " + (aPriorite ? "yes" : "no")
                + " — " + nombre + " data item(s) in total.";
        }

        // SegmentedControlCustom — live demo: the
        // text follows the selected segment. e.AddedItems[0] = the new
        // choice (empty when the selection is cleared).
        private void SegDemo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (txtSegValeur == null) return;
            txtSegValeur.Text = e.AddedItems.Count == 0
                ? "Choice: (none)"
                : "Choice: " + e.AddedItems[0];
        }

        // Use case — Day / Week / Month: the segment changes
        // the view text below.
        private void SegVue_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (txtVuePeriode == null) return;
            string vue = e.AddedItems.Count == 0 ? "Day" : e.AddedItems[0]?.ToString() ?? "Day";
            txtVuePeriode.Text = vue switch
            {
                "Week" => "Week view: your next 7 days, meetings and deadlines.",
                "Month" => "Month view: the month at a glance, 30 days on a grid.",
                _ => "Day view: your day hour by hour, one column.",
            };
        }

        // Use case — All / Active / Archived: the segment
        // refilters the list below.
        private void SegFiltre_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lstTaches == null || txtFiltreStatut == null) return;
            string filtre = e.AddedItems.Count == 0 ? "All" : e.AddedItems[0]?.ToString() ?? "All";
            IEnumerable<Tache> visibles = filtre == "All"
                ? _taches
                : _taches.Where(t => t.Statut == filtre);
            lstTaches.ItemsSource = visibles.Select(t => t.Nom).ToList();
            txtFiltreStatut.Text = $"{lstTaches.Items.Count} task(s) — filter: {filtre}";
        }

        // Cas d'utilisation — S / M / L : le segment change le texte
        // (et le prix) en dessous.
        private void SegTaille_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (txtTaille == null) return;
            string taille = e.AddedItems.Count == 0 ? "(aucune)" : e.AddedItems[0]?.ToString() ?? "(aucune)";
            txtTaille.Text = taille switch
            {
                "S" => "Taille choisie : S — 34,95 $",
                "M" => "Taille choisie : M — 36,95 $",
                "L" => "Taille choisie : L — 38,95 $",
                _ => "Choisis une taille.",
            };
        }

        // Cas d'utilisation — Clair / Sombre : le segment bascule
        // l'aperçu en dessous.
        private void SegTheme_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (apercuTheme == null || txtTheme == null) return;
            string theme = e.AddedItems.Count == 0 ? "Light" : e.AddedItems[0]?.ToString() ?? "Light";
            if (theme == "Dark")
            {
                apercuTheme.Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x1E));
                txtTheme.Foreground = Brushes.White;
                txtTheme.Text = "Dark theme: background #FF1E1E1E, white text — the active segment stays cyan.";
            }
            else
            {
                apercuTheme.Background = Brushes.White;
                txtTheme.Foreground = Brushes.Black;
                txtTheme.Text = "Light theme: white background, black text — the active segment stays cyan.";
            }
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
            txtStatut.Text = $"Search started for “{searchDemo.Text}” — {lstResultats.Items.Count} result(s).";
        }

        // Clic sur la loupe : même action que Entrée, mais à la souris.
        private void SearchLoupeDemo_SearchIconClicked(object sender, RoutedEventArgs e)
        {
            string filtre = searchLoupeDemo.Text ?? string.Empty;
            lstResultats.ItemsSource = _documents
                .Where(d => d.Contains(filtre, StringComparison.OrdinalIgnoreCase))
                .ToList();
            txtLoupeStatut.Text = $"Magnifier clicked! Search started for “{filtre}” — {lstResultats.Items.Count} result(s).";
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
            txtAutoStatut.Text = $"Suggestion chosen: “{e.Suggestion}” — {lstResultatsAuto.Items.Count} result(s).";
        }

        // IsLoading en action : le bouton tourne pendant
        // l'opération (sauvegarde, téléchargement), puis redevient normal.
        // Le clic est ignoré tant que IsLoading est vrai (le contrôle s'en charge).
        private async void BtnSaveDemo_Click(object sender, RoutedEventArgs e)
        {
            btnSaveDemo.IsLoading = true;
            txtSaveDemo.Text = "Saving...";
            await Task.Delay(2000); // ici : ton appel API / ta sauvegarde
            btnSaveDemo.IsLoading = false;
            txtSaveDemo.Text = "Saved!";
        }

        private async void BtnDownloadDemo_Click(object sender, RoutedEventArgs e)
        {
            btnDownloadDemo.IsLoading = true;
            txtDownloadDemo.Text = "Downloading...";
            await Task.Delay(3000); // here: your download
            btnDownloadDemo.IsLoading = false;
            txtDownloadDemo.Text = "Downloaded!";
        }

        #region Images des exemples (base64, intégrées)

        // Loupe cyan + X rouge (ceux du dossier Images/) et deux yeux
        // (ouvert cyan, fermé rouge) : intégrés ici pour que la vitrine
        // tourne seule. Pour tes propres images, mets le PNG en Resource
        // dans ton projet et écris SearchIcon="Images/loupe.png" en XAML.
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
        public record Tache(string Nom, string Statut);
    }
}
