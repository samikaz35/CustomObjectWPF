using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Media.Imaging;
using CustomObjectWPF.Model;

namespace Vitrine
{
    /// <summary>
    /// Vitrine de navigation v31 : une page par contrôle, un exemple par propriété,
    /// plus un bloc « Code à copier-coller » par contrôle (toutes les propriétés).
    /// Cartes d'exemples claires : les contrôles y montrent leurs vrais défauts.
    /// Les images des exemples SearchIcon / ClearIcon / RevealImage / HideImage
    /// sont intégrées en base64 dans ce fichier (comme les yeux dans la librairie),
    /// donc la vitrine tourne seule, sans dossier d'images.
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly List<string> _navItems = new()
        {
            "Accueil", "ButtonCustom", "CheckBoxCustom", "ToggleSwitchCustom",
            "CardCustom", "SliderCustom", "ListBoxCustom", "TextBoxCustom",
            "PasswordBoxCustom", "PasswordRevealCustom", "SearchBoxCustom",
            "NumericUpDownCustom", "ComboBoxCustom",
            "RadioButtonCustom", "ProgressBarCustom", "CircularProgressBarCustom",
            "DatePickerCustom", "TabControlCustom", "ExpanderCustom",
            "RatingCustom", "FilePickerCustom", "ColorPickerCustom",
            "TimePickerCustom", "TagBoxCustom", "ToastCustom", "AutoCompleteBoxCustom",
            "SegmentedControlCustom", "BadgeCustom", "ScrollViewerCustom",
            "RangeSliderCustom", "PaginationCustom", "EmptyStateCustom", "DividerCustom"
        };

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
            Ajouter("ButtonCustom", "CornerRadius", "HoverBackground", "PressedBackground", "Neon", "NeonColor", "NeonRadius", "IsEnabled", "Icon", "IconWidth", "IconSpacing", "IconPosition", "IconColor", "IsLoading", "LoadingColor");
            Ajouter("CheckBoxCustom", "IsChecked", "CheckColor", "BoxSize", "BoxSpacing", "BorderHover", "CornerRadius", "Neon", "NeonColor", "NeonRadius");
            Ajouter("ToggleSwitchCustom", "IsChecked", "OnBrush", "OffBrush", "ThumbBrush", "OnTrackImage", "OffTrackImage", "OnThumbImage", "OffThumbImage", "OnContent", "OffContent", "Neon", "NeonColor", "NeonRadius");
            Ajouter("CardCustom", "Title", "TitleFontSize", "TitleForeground", "HeaderBackground", "CornerRadius", "Neon", "NeonColor", "NeonRadius", "TitleFontWeight");
            Ajouter("SliderCustom", "Minimum", "Maximum", "TrackBrush", "ThumbBrush", "TrackHeight", "ThumbSize", "TrackCornerRadius", "ThumbCornerRadius", "Neon", "NeonColor", "NeonRadius", "ValueTooltip", "ValueTooltipFormat", "ValueTooltipBackground", "ValueTooltipForeground");
            Ajouter("ListBoxCustom", "SelectedItemBackground", "SelectedItemForeground", "SelectedItemBorderBrush", "CornerRadius", "ItemCornerRadius", "SelectedItem", "EmptyText", "ScrollBarThumbBrush", "ScrollBarTrackBrush", "ScrollBarHoverBrush", "ScrollBarPressedBrush", "ScrollBarWidth", "ScrollBarCornerRadius", "ScrollBarOpacity", "ShowArrowButtons");
            Ajouter("TextBoxCustom", "Watermark", "WatermarkColor", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "MaxLength", "ShowClearButton", "ClearIconColor", "ClearIconHoverBackground", "ClearIcon", "ClearIconHoverColor", "InputMask", "IsValid", "ErrorMessage", "ErrorBorderBrush", "ErrorForeground", "ShowErrorMessage");
            Ajouter("PasswordBoxCustom", "Watermark", "WatermarkColor", "PasswordChar", "MaxLength", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius");
            Ajouter("PasswordRevealCustom", "IsPasswordRevealed", "RevealOnHover", "Watermark", "WatermarkColor", "PasswordChar", "EyeColor", "EyeHoverColor", "EyeWidth", "RevealImage", "HideImage", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "MaxLength", "ShowPasswordStrength");
            Ajouter("SearchBoxCustom", "Watermark", "WatermarkColor", "IconColor", "ClearIconColor", "IconHoverColor", "ClearIconHoverColor", "SearchIconHoverBackground", "ClearIconHoverBackground", "SearchIcon", "ClearIcon", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "SearchIconClicked", "ItemsSource", "DisplayMemberPath", "FilterMode", "MaxSuggestions", "IsDropDownOpen", "MaxDropDownHeight", "SuggestionBackground", "SuggestionForeground", "SelectedSuggestionBackground", "SelectedSuggestionForeground", "SuggestionChosen");
            Ajouter("NumericUpDownCustom", "Value", "Minimum", "Maximum", "Increment", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "Format", "Symbols", "ShowUpDownButtons", "IsMouseWheelEnabled", "ShowButtonsOnHover", "Prefix", "Suffix");
            Ajouter("ComboBoxCustom", "ItemsSource", "IsDropDownOpen", "IsEditable", "Placeholder", "PlaceholderColor", "DisplayMemberPath", "MaxDropDownHeight", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "SelectedItem", "SelectedItemBackground", "SelectedItemForeground", "SelectedItemBorderBrush", "ScrollBarThumbBrush", "ScrollBarTrackBrush", "ScrollBarHoverBrush", "ScrollBarPressedBrush", "ScrollBarWidth", "ScrollBarCornerRadius", "ScrollBarOpacity", "ShowArrowButtons");
            Ajouter("RadioButtonCustom", "GroupName", "CheckColor", "BoxSize", "BoxSpacing", "Neon", "BorderHover", "NeonColor", "NeonRadius");
            Ajouter("ProgressBarCustom", "ShowPercentage", "Maximum", "FillBrush", "TrackBrush", "BarHeight", "CornerRadius", "Neon", "Minimum", "PercentageForeground", "NeonColor", "NeonRadius");
            Ajouter("CircularProgressBarCustom", "ShowPercentage", "PercentageForeground", "Minimum", "Maximum", "FillBrush", "TrackBrush", "RingThickness", "StartAngle", "Neon", "NeonColor", "NeonRadius", "IsIndeterminate", "IndeterminateBlockWidth");
            Ajouter("DatePickerCustom", "DateFormat", "SelectedDate", "FirstDayOfWeek", "Watermark", "CalendarIconColor", "CalendarBackground", "Neon", "DisplayDate", "WatermarkColor", "CornerRadius", "FocusedBorderBrush", "IsDropDownOpen", "NeonColor", "NeonRadius");
            Ajouter("TabControlCustom", "TabPosition", "SelectedTabBackground", "Neon", "TabHeight", "TabBackground", "TabFontWeight", "SelectedTabBorderBrush", "TabSpacing", "TabCornerRadius", "SelectedTabForeground", "UnselectedTabBackground", "UnselectedTabForeground", "TabBorderBrush", "ContentBackground", "ContentBorderBrush", "TabPadding", "TabFontSize", "NeonColor", "NeonRadius");
            Ajouter("ExpanderCustom", "IsExpanded", "ExpandDirection", "HeaderBackground", "ArrowColor", "Neon", "HeaderForeground", "HeaderFontSize", "HeaderFontWeight", "ContentPadding", "CornerRadius", "NeonColor", "NeonRadius");
            Ajouter("RatingCustom", "FilledBrush", "EmptyBrush", "HoverBrush", "AllowHalfStars", "IsReadOnly", "Maximum", "StarSize", "StarSpacing", "Neon", "StarShape", "BorderBrush", "BorderThickness");
            Ajouter("FilePickerCustom", "SelectedFilePath", "Filter", "Mode", "DialogTitle", "ButtonContent", "Watermark", "WatermarkColor", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "HoverBackground", "HoverBorderBrush", "ButtonBackground", "ButtonHoverBackground", "ButtonForeground", "IsEditable", "InitialDirectory", "DefaultExt", "AddExtension", "ShowTextBox");
            Ajouter("ColorPickerCustom", "SelectedColor", "PresetColors", "IsDropDownOpen", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "HexWatermark", "HexWatermarkColor");
            Ajouter("TimePickerCustom", "SelectedTime", "TimeFormat", "Watermark", "WatermarkColor", "CornerRadius", "FocusedBorderBrush", "ClockIconColor", "PopupBackground", "IsDropDownOpen", "MinuteStep", "Neon", "NeonColor", "NeonRadius", "TimeChanged");
            Ajouter("TagBoxCustom", "Tags", "Watermark", "WatermarkColor", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "TagBackground", "TagForeground", "TagCornerRadius", "TagSpacing", "AllowDuplicates", "MaxTags", "TagAdded", "TagRemoved");
            Ajouter("ToastCustom", "Title", "Message", "IsOpen", "Duration", "ShowProgressBar", "Position", "ShowCloseButton", "TitleForeground", "MessageForeground", "CornerRadius", "Neon", "ProgressBarBrush", "ProgressBarHeight", "Click", "Closed");
            Ajouter("AutoCompleteBoxCustom", "ItemsSource", "DisplayMemberPath", "FilterMode", "MaxSuggestions", "IsDropDownOpen", "SuggestionSelected", "Watermark", "WatermarkColor", "CornerRadius", "FocusedBorderBrush", "Neon", "NeonColor", "NeonRadius", "SuggestionBackground", "SuggestionForeground", "SelectedSuggestionBackground", "SelectedSuggestionForeground", "MaxDropDownHeight");
            Ajouter("SegmentedControlCustom", "ItemsSource", "SelectedItem", "SelectedIndex", "DisplayMemberPath", "SelectedBackground", "SelectedForeground", "CornerRadius", "SegmentSpacing", "Orientation", "HoverBackground", "Neon", "SelectionChanged");
            Ajouter("BadgeCustom", "BadgeText", "BadgeBackground", "BadgeForeground", "BadgePosition", "BadgeCornerRadius", "BadgeFontSize", "BadgePadding", "BadgeBorderBrush", "BadgeBorderThickness", "BadgeFontWeight");
            Ajouter("ScrollViewerCustom", "ScrollBarThumbBrush", "ScrollBarTrackBrush", "ScrollBarHoverBrush", "ScrollBarPressedBrush", "ScrollBarWidth", "ScrollBarCornerRadius", "ScrollBarOpacity", "ShowArrowButtons");
            Ajouter("RangeSliderCustom", "Minimum", "Maximum", "LowerValue", "UpperValue", "FillBrush", "TrackBrush", "ThumbBrush", "ThumbSize", "Orientation", "CornerRadius", "Neon", "NeonColor", "NeonRadius");
            Ajouter("PaginationCustom", "CurrentPage", "TotalPages", "ShowFirstLastButtons", "ShowPreviousNextButtons", "MaxVisiblePages", "SelectedBackground", "SelectedForeground", "CornerRadius", "ButtonSpacing", "Neon", "PageChanged");
            Ajouter("EmptyStateCustom", "Title", "Description", "ButtonContent", "ButtonClicked", "IconKind", "Icon", "IconSize", "IconForeground", "TitleForeground", "DescriptionForeground", "ButtonForeground", "TitleFontSize", "DescriptionFontSize", "CornerRadius", "Neon");
            Ajouter("DividerCustom", "Thickness", "LineBrush", "LineStyle", "Text", "TextForeground", "Spacing", "Orientation");
            return index;
        }

        private readonly List<EntreeRecherche> _indexRecherche = ConstruireIndexRecherche();
        private List<EntreeRecherche> _suggestionsCourantes = new();
        private bool _themeSombre = true; // thème sombre = défaut (look actuel, RA5.2).

        private readonly Dictionary<string, UIElement> _pages = new();
        private string _pageCourante = "Accueil";

        private readonly List<string> _documents = new()
        {
            "Rapport.docx", "Budget.xlsx", "Photo.png", "Contrat.pdf",
            "Notes.txt", "Présentation.pptx", "Facture.pdf", "CV.docx",
            "Code source.zip", "Manuel.pdf", "Liste.csv", "Dessin.svg"
        };

        // Tâches du cas d'utilisation « Filtre de liste » du
        // SegmentedControlCustom (nouveau v37) : Nom + Statut
        // (« Actifs » ou « Archivés »).
        private readonly List<Tache> _taches = new()
        {
            new("Préparer la présentation", "Actifs"),
            new("Corriger le bug du Slider", "Actifs"),
            new("Relire le README", "Actifs"),
            new("Mettre à jour la vitrine", "Actifs"),
            new("Exporter le rapport PDF", "Archivés"),
            new("Nettoyer le dossier Images", "Archivés"),
        };
        // AutoCompleteBoxCustom (nouveau v37) : les listes des exemples.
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
                    source = VisualTreeHelper.GetParent(source);
                }
                contentScroll.ScrollToVerticalOffset(contentScroll.VerticalOffset - e.Delta);
                e.Handled = true;
            };

            foreach (string nom in _navItems)
            {
                UIElement page = (UIElement)FindName("page_" + nom);
                if (page != null) _pages[nom] = page;
            }

            navList.ItemsSource = _navItems;
            navList.SelectionChanged += NavList_SelectionChanged;
            navSearch.TextChanged += NavSearch_TextChanged;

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
            comboDemo17.ItemsSource = _documents;
            comboDemo3.ItemsSource = new List<Categorie>
            {
                new("Documents"), new("Images"), new("Code"), new("Notes")
            };
            // AutoCompleteBoxCustom (nouveau v37) : les listes viennent d'ici (ItemsSource).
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
            // a 16) — nouveau v32.
            colorDemoPalette.PresetColors = new ObservableCollection<Color>
            {
                Colors.Red, Colors.Green, Colors.Blue, Colors.Yellow
            };
            // SegmentedControlCustom : les listes viennent d'ici (ItemsSource),
            // comme comboDemo1..16. Les SelectedIndex posés en XAML sont
            // appliqués quand ItemsSource arrive (le contrôle garde la
            // demande en attente tant que la liste est vide).
            segItemsSourceDemo.ItemsSource = new[] { "Tous", "Actifs", "Archivés" };
            segDisplayDemo.ItemsSource = new List<Categorie>
            {
                new("Documents"), new("Images"), new("Code"), new("Notes")
            };
            // Filtre de liste (cas d'utilisation) : la liste de départ = tout.
            lstTaches.ItemsSource = _taches.Select(t => t.Nom).ToList();
            txtFiltreStatut.Text = $"{_taches.Count} tâche(s) — filtre : Tous";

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
            // SearchBoxCustom : autocomplétion (nouveau v37).
            searchAutoDemo.ItemsSource = _documents;
            searchAutoFiltreDemo.ItemsSource = _documents;
            searchAutoChoixDemo.ItemsSource = _documents;
            lstResultatsAuto.ItemsSource = _documents;

            // DatePicker : IsDropDownOpen se change en code (ouvre / ferme).
            btnDateOpenDemo.Click += (s, e) => dateOpenDemo.IsDropDownOpen = !dateOpenDemo.IsDropDownOpen;
            // TimePicker : IsDropDownOpen se change en code (ouvre / ferme).
            btnTimeOpenDemo.Click += (s, e) => timeOpenDemo.IsDropDownOpen = !timeOpenDemo.IsDropDownOpen;

            RemplirCodesCopierColler();
            ShowPage("Accueil");
        }


        // Code à copier-coller : pour chaque contrôle, le XAML complet avec
        // TOUTES ses propriétés (valeurs d'exemple = les défauts, sauf quand
        // la valeur montre mieux la propriété). Le texte est posé ici (en
        // C#) pour éviter d'échapper les < > " dans le XAML.
        private void RemplirCodesCopierColler()
        {
            code_ButtonCustom.Text = @"<custom:ButtonCustom Content=""Valider"" Width=""140"" Height=""42"" CornerRadius=""15""
                     HoverBackground=""DarkBlue"" PressedBackground=""DarkRed""
                     Icon=""Images/loupe.png"" IconWidth=""20"" IconSpacing=""8"" IconPosition=""Right""
                     IconColor=""Red"" IsLoading=""False"" LoadingColor=""Red""
                     Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"" />";
            code_CheckBoxCustom.Text = @"<custom:CheckBoxCustom Content=""Se souvenir de moi"" IsChecked=""True"" CheckColor=""Black""
                       BoxSize=""14"" BoxSpacing=""5"" BorderHover=""#FF2997DE"" CornerRadius=""0""
                       Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"" />";
            code_ToggleSwitchCustom.Text = @"<custom:ToggleSwitchCustom IsChecked=""True"" OnBrush=""#FF00D1FF"" OffBrush=""#FF555555""
                           ThumbBrush=""White"" OnTrackImage=""Images/nuit.png"" OffTrackImage=""Images/jour.png""
                           OnThumbImage=""Images/lune.png"" OffThumbImage=""Images/soleil.png""
                           OnContent=""Activé"" OffContent=""Désactivé""
                           Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"" />";
            code_CardCustom.Text = @"<custom:CardCustom Title=""Paramètres"" TitleForeground=""Black"" TitleFontSize=""14""
                   TitleFontWeight=""SemiBold"" CornerRadius=""0"" HeaderBackground=""#FF00D1FF"" Neon=""True""
                   NeonColor=""Cyan"" NeonRadius=""20"" Width=""320"">
    <TextBlock Text=""Contenu de la carte..."" />
</custom:CardCustom>";
            code_SliderCustom.Text = @"<custom:SliderCustom Value=""30"" Minimum=""0"" Maximum=""100"" TrackBrush=""#FF555555""
                     ThumbBrush=""#FF00D1FF"" TrackHeight=""6"" ThumbSize=""18""
                     TrackCornerRadius=""1000"" ThumbCornerRadius=""1000""
                     Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"" />
<!-- Bulle de valeur (nouveau v32, pendant le drag) : ValueTooltip=""True"" -->
<!-- + ValueTooltipFormat=""0.0"" (défaut : ""0.##"", 2 décimales max) + ValueTooltipBackground=""#FF333333"" + ValueTooltipForeground=""White"". -->
<!-- La bulle suit la pastille (nouveau v36) : centrée au-dessus de la boule, pas de la souris (v34 : au-dessus de la souris, de travers quand on attrape la pastille par le bord). Placée en coordonnées écran, repositionnée à chaque mouvement. -->";
            code_ListBoxCustom.Text = @"<custom:ListBoxCustom Width=""320"" Height=""140"" CornerRadius=""10"" ItemCornerRadius=""8""
                      SelectedItemBackground=""#FF00D1FF"" SelectedItemForeground=""Black""
                      SelectedItemBorderBrush=""#FF00D1FF"" SelectedItem=""Code"" EmptyText=""Aucun élément""
                      ScrollBarThumbBrush=""#FFC8C8C8"" ScrollBarTrackBrush=""#FFF0F0F0""
                      ScrollBarHoverBrush=""#FFA8A8A8"" ScrollBarPressedBrush=""#FF808080""
                      ScrollBarWidth=""12"" ScrollBarCornerRadius=""6""
                      ScrollBarOpacity=""1"" ShowArrowButtons=""False"">
    <ListBoxItem>Documents</ListBoxItem>
    <ListBoxItem>Images</ListBoxItem>
    <ListBoxItem>Code</ListBoxItem>
</custom:ListBoxCustom>
<!-- Scrollbar (nouveau v37) : mêmes 8 propriétés que ScrollViewerCustom. -->
<!-- Voir la page ScrollViewerCustom pour une carte par propriété. -->";
            code_TextBoxCustom.Text = @"<custom:TextBoxCustom Text=""Bonjour"" Watermark=""Tape ton nom..."" WatermarkColor=""#FF808080""
                      CornerRadius=""10"" FocusedBorderBrush=""DarkBlue""
                      Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                      ShowClearButton=""True"" ClearIcon=""Images/x.png"" ClearIconColor=""Black""
                      ClearIconHoverColor=""Red"" ClearIconHoverBackground=""#FFEEEEEE""
                      InputMask=""\d{3}-\d{3}-\d{4}"" ErrorMessage=""Format : 514-555-1234""
                      ErrorBorderBrush=""Red"" ErrorForeground=""Red"" ShowErrorMessage=""True"" />
<!-- Masque + validation (nouveau v37) : InputMask = regex, le texte doit matcher en entier -->
<!-- (les ancres ^ et $ sont ajoutées en interne, pas besoin de les mettre). -->
<!-- Exemples : téléphone ""\d{3}-\d{3}-\d{4}"" ; code postal ""[A-Za-z]\d[A-Za-z] \d[A-Za-z]\d"" ; -->
<!-- date ""\d{2}/\d{2}/\d{4}"" ; courriel ""[^@\s]+@[^@\s]+\.[^@\s]+"". -->
<!-- IsValid : lecture seule, à lire en code (ex. : if (monChamp.IsValid) ...). -->
<!-- Champ vide = valide (pas d'erreur avant d'avoir tapé). Masque mal formé = -->
<!-- IsValid faux + message ""Masque invalide"" (ça ne plante pas). -->";
            code_PasswordBoxCustom.Text = @"<custom:PasswordBoxCustom Password=""secret"" PasswordChar=""•"" MaxLength=""0""
                          Watermark=""Mot de passe"" WatermarkColor=""#FF808080""
                          CornerRadius=""10"" FocusedBorderBrush=""DarkBlue""
                          Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"" />";
            code_PasswordRevealCustom.Text = @"<custom:PasswordRevealCustom Password=""secret"" IsPasswordRevealed=""False"" PasswordChar=""•""
                             MaxLength=""0"" RevealImage=""Images/oeil-ouvert.png""
                             HideImage=""Images/oeil-ferme.png"" EyeColor=""Black""
                             EyeHoverColor=""Orange"" EyeWidth=""45"" Watermark=""Mot de passe""
                             WatermarkColor=""#FF808080"" CornerRadius=""10"" RevealOnHover=""True""
                             FocusedBorderBrush=""DarkBlue"" Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                          ShowPasswordStrength=""True"" />";
            code_SearchBoxCustom.Text = @"<custom:SearchBoxCustom Text="""" Watermark=""Rechercher..."" WatermarkColor=""#FF808080""
                        IconColor=""Black"" IconHoverColor=""DarkBlue"" ClearIconColor=""Red""
                        ClearIconHoverColor=""DarkRed"" SearchIconHoverBackground=""LightBlue""
                        ClearIconHoverBackground=""LightCoral"" SearchIcon=""Images/loupe.png""
                        ClearIcon=""Images/x.png"" CornerRadius=""10"" FocusedBorderBrush=""DarkBlue""
                        Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                        Search=""Recherche_Search"" SearchIconClicked=""Recherche_SearchIconClicked"" />
<!-- Autocomplétion (nouveau v37) : ItemsSource=""{Binding Documents}"" + DisplayMemberPath=""Nom"" -->
<!-- + FilterMode=""Contains"" (ou ""StartsWith"") + MaxSuggestions=""5"" + MaxDropDownHeight=""200"" + IsDropDownOpen=""False"" -->
<!-- + SuggestionBackground=""White"" + SuggestionForeground=""Black"" + SelectedSuggestionBackground=""#FF00D1FF"" + SelectedSuggestionForeground=""Black"" -->
<!-- + SuggestionChosen=""Recherche_SuggestionChosen"" (choisir une suggestion pose le Text et lève SuggestionChosen — ça ne lance PAS Search tout seul). -->";
            code_NumericUpDownCustom.Text = @"<custom:NumericUpDownCustom Value=""5"" Minimum=""0"" Maximum=""100"" Increment=""1"" Format=""C2""
                            Symbols=""PlusMinus"" ShowUpDownButtons=""True"" IsMouseWheelEnabled=""True""
                            ShowButtonsOnHover=""False""
                            CornerRadius=""10"" FocusedBorderBrush=""DarkBlue""
                            Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                           Prefix=""$"" Suffix=""kg"" />";
            code_ComboBoxCustom.Text = @"<custom:ComboBoxCustom ItemsSource=""{Binding Categories}"" SelectedItem=""{Binding CategorieChoisie}""
                       DisplayMemberPath=""Nom"" Placeholder=""Choisir..."" PlaceholderColor=""#FF808080""
                       MaxDropDownHeight=""200"" IsDropDownOpen=""False"" IsEditable=""True""
                       SelectedItemBackground=""#FF00D1FF"" SelectedItemForeground=""Black""
                       SelectedItemBorderBrush=""#FF00D1FF"" CornerRadius=""10""
                       FocusedBorderBrush=""DarkBlue"" Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                       ScrollBarThumbBrush=""#FFC8C8C8"" ScrollBarTrackBrush=""#FFF0F0F0""
                       ScrollBarHoverBrush=""#FFA8A8A8"" ScrollBarPressedBrush=""#FF808080""
                       ScrollBarWidth=""12"" ScrollBarCornerRadius=""6""
                       ScrollBarOpacity=""1"" ShowArrowButtons=""False"" />
<!-- Scrollbar de la liste déroulante (nouveau v37) : mêmes 8 propriétés que ScrollViewerCustom. -->
<!-- Voir la page ScrollViewerCustom pour une carte par propriété. -->";
            code_RadioButtonCustom.Text = @"<custom:RadioButtonCustom Content=""Petit"" GroupName=""Taille"" IsChecked=""True""
                           CheckColor=""Black"" BoxSize=""16"" BoxSpacing=""5"" BorderHover=""#FF2997DE""
                           Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"" />";
            code_ProgressBarCustom.Text = @"<custom:ProgressBarCustom Value=""42"" Minimum=""0"" Maximum=""100""
                          TrackBrush=""#FF555555"" FillBrush=""#FF00D1FF"" CornerRadius=""6""
                          ShowPercentage=""True"" PercentageForeground=""Black"" BarHeight=""18""
                          Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"" />
<!-- Pilule (l'ancien défaut) : CornerRadius=""1000"" -->
<!-- Mode indéterminé (nouveau v32) : IsIndeterminate=""True"" (bloc animé, Value ignorée) -->
<!-- + IndeterminateBlockWidth=""0.4"" (40 % de la piste, entre 0,05 et 1). -->";

            code_CircularProgressBarCustom.Text = @"<custom:CircularProgressBarCustom Value=""42"" Minimum=""0"" Maximum=""100""
                          TrackBrush=""#FF555555"" FillBrush=""#FF00D1FF""
                          RingThickness=""8"" StartAngle=""-90""
                          ShowPercentage=""True"" PercentageForeground=""Black""
                          Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"" />
<!-- FillBrush / TrackBrush : null par défaut = cyan / gris (retombée automatique). -->
<!-- Pas de CornerRadius : un anneau n'a pas de coins (volontaire). -->
<!-- Taille par défaut 120x120 : Width / Height en XAML reprennent le dessus. -->
<!-- Mode indéterminé (nouveau v33) : IsIndeterminate=""True"" (arc animé qui tourne, sans %, Value ignorée). -->
<!-- Animation refaite en v34 comme ButtonCustom.IsLoading (BeginAnimation direct, plus de Storyboard). -->";
            code_DatePickerCustom.Text = @"<custom:DatePickerCustom SelectedDate=""2026-12-25"" DisplayDate=""2026-12-01"" DateFormat=""dd/MM/yyyy""
                         Watermark=""Choisir une date..."" WatermarkColor=""#FF808080"" FirstDayOfWeek=""Monday""
                         CalendarIconColor=""Black"" CalendarBackground=""White"" IsDropDownOpen=""False""
                         CornerRadius=""10"" FocusedBorderBrush=""DarkBlue""
                         Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"" />
<!-- Fond avec une image (déjà possible, pas de propriété) : -->
<!-- <custom:DatePickerCustom.Background> -->
<!--     <ImageBrush ImageSource=""Images/fond.png"" Stretch=""UniformToFill"" /> -->
<!-- </custom:DatePickerCustom.Background> -->
<!-- Même chose pour le fond du CALENDRIER (la Popup) : -->
<!-- <custom:DatePickerCustom.CalendarBackground> -->
<!--     <ImageBrush ImageSource=""Images/fond.png"" Stretch=""UniformToFill"" /> -->
<!-- </custom:DatePickerCustom.CalendarBackground> -->";
            code_TabControlCustom.Text = @"<custom:TabControlCustom TabPosition=""Top"" TabCornerRadius=""8""
                       SelectedTabBackground=""#FF00D1FF"" SelectedTabForeground=""Black""
                       UnselectedTabBackground=""#FF2D2D2D"" UnselectedTabForeground=""White""
                       TabPadding=""12,6"" TabFontSize=""14"" TabFontWeight=""Normal""
                       TabHeight=""32"" TabSpacing=""4"" TabBackground=""Transparent""
                       SelectedTabBorderBrush=""#FF404040"" TabBorderBrush=""#FF404040""
                       ContentBackground=""White"" ContentBorderBrush=""#FF404040""
                       Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"">
    <TabItem Header=""Accueil"">
        <TextBlock Text=""Bienvenue sur l'accueil."" />
    </TabItem>
    <TabItem Header=""Paramètres"">
        <TextBlock Text=""Ici, les paramètres."" />
    </TabItem>
</custom:TabControlCustom>";
            code_ExpanderCustom.Text = @"<custom:ExpanderCustom Header=""Détails"" IsExpanded=""True"" ExpandDirection=""Down""
                      HeaderBackground=""#FF00D1FF"" HeaderForeground=""Black"" HeaderFontSize=""14"" HeaderFontWeight=""SemiBold""
                      ArrowColor=""Black"" ContentPadding=""0,8,0,0"" CornerRadius=""10""
                      Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"">
    <TextBlock Text=""Le contenu caché."" />
</custom:ExpanderCustom>";

            code_RatingCustom.Text = @"<custom:RatingCustom Value=""3"" Maximum=""5"" AllowHalfStars=""False""
                     IsReadOnly=""False"" StarSize=""24"" StarSpacing=""4""
                     FilledBrush=""Gold"" EmptyBrush=""#FFD3D3D3"" HoverBrush=""Orange""
                     Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                     ValueChanged=""Rating_ValueChanged"" />
<!-- Note : Value = 3,5 avec AllowHalfStars=""True"" : -->
<!-- <custom:RatingCustom Value=""3.5"" Maximum=""5"" AllowHalfStars=""True"" /> -->
<!-- Affichage seul : IsReadOnly=""True"" (pas de clic, pas de survol). -->
<!-- Forme des icônes (nouveau v33) : StarShape=""Heart"" (Star / Heart / Circle / Diamond). -->
<!-- Nouvelles formes (nouveau v34) : StarShape=""Chili"" (piment) / ""Flame"" (flamme) / ""Lightning"" (éclair). -->
<!-- Contour de chaque icône (nouveau v33) : BorderBrush=""Red"" BorderThickness=""2"" (null par défaut = pas de contour). -->";

            code_FilePickerCustom.Text = @"<custom:FilePickerCustom x:Name=""monPicker"" SelectedFilePath="""" Filter=""Images|*.png;*.jpg;*.jpeg|Tous les fichiers|*.*""
                          DialogTitle=""Choisir un fichier"" Mode=""Open"" ButtonContent=""Parcourir…""
                          InitialDirectory=""C:\Users\Public\Documents"" IsEditable=""False""
                          Watermark=""Aucun fichier choisi"" WatermarkColor=""#FF808080""
                          CornerRadius=""10"" FocusedBorderBrush=""DarkBlue""
                          HoverBackground=""#FFE8F4FF"" HoverBorderBrush=""Green""
                          ButtonBackground=""#FFF0F0F0"" ButtonHoverBackground=""#FFE0E0E0""
                          ButtonForeground=""Black""
                          Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                          FilePicked=""MonPicker_FilePicked"" />
<!-- Extension en Save (nouveau v33) : DefaultExt=""json"" + AddExtension=""True"" (ajoute .json si le nom n'en a pas). -->
<!-- Bouton seul (nouveau v33) : ShowTextBox=""False"" (cache la zone de texte, le bouton s'étire). -->
<!-- En v34, vraiment juste le bouton : le cadre du champ est masqué aussi, marge du bouton à 0. -->
<!-- En v35, le bouton prend le CornerRadius COMPLET du contrôle (avant, coins de droite seulement, il paraissait carré). -->
<!-- FilePicked : le code à mettre dans ta fenêtre (MainWindow.xaml.cs) : -->
<!-- private void MonPicker_FilePicked(object sender, RoutedEventArgs e) -->
<!-- { -->
<!--     string chemin = monPicker.SelectedFilePath; // le chemin choisi -->
<!--     if (string.IsNullOrEmpty(chemin)) return; // annulé : rien à faire -->
<!--     // Ex. : afficher l'image choisie : -->
<!--     // monImage.Source = new BitmapImage(new Uri(chemin)); -->
<!-- } -->";

            code_ColorPickerCustom.Text = @"<custom:ColorPickerCustom SelectedColor=""Red"" IsDropDownOpen=""False""
                     CornerRadius=""10"" FocusedBorderBrush=""DarkBlue""
                     HexWatermark=""#RRGGBB"" HexWatermarkColor=""#FF808080""
                     Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                     ColorChanged=""Picker_ColorChanged"" />
<!-- Palette prédéfinie custom (en code, pas en XAML) : -->
<!-- picker.PresetColors = new ObservableCollection<Color> -->
<!-- { Colors.Red, Colors.Green, Colors.Blue, Colors.Yellow }; -->
<!-- Récupérer la valeur en XAML (fond d'un autre contrôle) : -->
<!-- <Border Background=""{Binding SelectedColor, ElementName=""picker"", -->
<!--         Converter={StaticResource CouleurVersPinceau}}"" /> -->
<!-- + dans Window.Resources : -->
<!-- <custom:ColorToBrushConverter x:Key=""CouleurVersPinceau"" /> -->";
            code_TimePickerCustom.Text = @"<custom:TimePickerCustom SelectedTime=""14:30:00"" TimeFormat=""HH:mm""
                         Watermark=""Choisir une heure..."" WatermarkColor=""#FF808080""
                         ClockIconColor=""Black"" PopupBackground=""White"" IsDropDownOpen=""False""
                         MinuteStep=""1"" CornerRadius=""10"" FocusedBorderBrush=""DarkBlue""
                         Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                         TimeChanged=""MonHeure_TimeChanged"" />
<!-- Avec les secondes : TimeFormat=""HH:mm:ss"" (les secondes se conservent quand on utilise les flèches). -->
<!-- Par quarts d'heure (rendez-vous) : MinuteStep=""15"" (flèches des minutes de 15 en 15, borné à 1..60). -->
<!-- Format 12 h : TimeFormat=""hh:mm tt"" (02:30 PM). -->
<!-- Fond avec une image (déjà possible, pas de propriété) : -->
<!-- <custom:TimePickerCustom.Background> -->
<!--     <ImageBrush ImageSource=""Images/fond.png"" Stretch=""UniformToFill"" /> -->
<!-- </custom:TimePickerCustom.Background> -->
<!-- Même chose pour le fond du SÉLECTEUR (la Popup) : -->
<!-- <custom:TimePickerCustom.PopupBackground> -->
<!--     <ImageBrush ImageSource=""Images/fond.png"" Stretch=""UniformToFill"" /> -->
<!-- </custom:TimePickerCustom.PopupBackground> -->
<!-- TimeChanged : le code à mettre dans ta fenêtre (MainWindow.xaml.cs) : -->
<!-- private void MonHeure_TimeChanged(object sender, RoutedPropertyChangedEventArgs<TimeSpan?> e) -->
<!-- { -->
<!--     TimeSpan? heure = e.NewValue; // null = pas d'heure -->
<!--     if (heure == null) return; -->
<!--     // Ex. : afficher l'heure : -->
<!--     // txtHeure.Text = heure.Value.ToString(@""hh\:mm"", CultureInfo.InvariantCulture); -->
<!-- } -->";
            code_TagBoxCustom.Text = @"<custom:TagBoxCustom Watermark=""Ajoute un tag..."" WatermarkColor=""#FF808080""
                     CornerRadius=""10"" FocusedBorderBrush=""DarkBlue""
                     TagBackground=""#FFD6EAF8"" TagForeground=""#FF1A5276""
                     TagCornerRadius=""1000"" TagSpacing=""6""
                     AllowDuplicates=""False"" MaxTags=""0""
                     Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                     TagAdded=""MesTags_TagAdded"" TagRemoved=""MesTags_TagRemoved"" />
<!-- Tags déjà posés en XAML (il faut xmlns:sys=""clr-namespace:System;assembly=System.Runtime"" dans la fenêtre) : -->
<!-- <custom:TagBoxCustom.Tags> -->
<!--     <sys:String>C#</sys:String> -->
<!--     <sys:String>WPF</sys:String> -->
<!-- </custom:TagBoxCustom.Tags> -->
<!-- En code : monTagBox.TryAddTag(""C#""); monTagBox.Tags.Remove(""WPF""); -->
<!-- foreach (string tag in monTagBox.Tags) { ... } -->
<!-- Le clavier : Entrée ou virgule = ajoute le tag, Backspace sur champ vide = enlève le dernier. -->
<!-- Un collage ""a, b, c"" + Entrée donne 3 tags d'un coup. -->";

            code_ToastCustom.Text = @"<custom:ToastCustom Title=""Fichier enregistré"" Message=""Ton document est sauvegardé.""
                     Duration=""4"" ShowProgressBar=""True"" Position=""BottomLeft""
                     ShowCloseButton=""True"" TitleForeground=""Black"" MessageForeground=""Black""
                     Background=""White"" CornerRadius=""8"" BorderBrush=""#FFABADB3"" BorderThickness=""1""
                     ProgressBarBrush=""Black"" ProgressBarHeight=""4""
                     Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                     IsOpen=""True"" Click=""MonToast_Click"" Closed=""MonToast_Closed"" />
<!-- À poser dans le Grid RACINE de ta fenêtre (sinon il se place dans le coin de son parent). -->
<!-- Duration = 0 (défaut) : il reste affiché jusqu'au X. Duration = 5 : il disparaît après 5 s. -->
<!-- ShowProgressBar = vrai par défaut, mais la barre n'apparaît que si Duration > 0. -->
<!-- Position : BottomLeft (défaut, bas-gauche) / BottomRight / TopLeft / TopRight. -->
<!-- Position pose aussi une marge de 16 px au bord : pour un autre écart, mets Margin APRÈS Position. -->
<!-- Opacité : pas de propriété à ajouter, c'est Opacity (héritée de UIElement) : Opacity=""0.9"". -->
<!-- En code : monToast.IsOpen = true; // l'ouvrir — monToast.IsOpen = false; // le fermer -->
<!-- Click : un clic sur le toast (sauf sur le X) le ferme ; le X ferme sans lever Click. -->
<!-- private void MonToast_Click(object sender, RoutedEventArgs e) -->
<!-- { -->
<!--     // Ex. : rouvrir la page concernée, ou ne rien faire (le toast s'est déjà fermé). -->
<!-- } -->
<!-- Closed : quand le toast disparaît (clic, X, fin de Duration, ou IsOpen = false en code). -->
<!-- private void MonToast_Closed(object sender, RoutedEventArgs e) -->
<!-- { -->
<!--     // Ex. : libérer une ressource, ou enchaîner un autre toast. -->
<!-- } -->";
            code_AutoCompleteBoxCustom.Text = @"<custom:AutoCompleteBoxCustom Text="""" ItemsSource=""{Binding Villes}""
                      DisplayMemberPath=""Nom"" FilterMode=""Contains"" MaxSuggestions=""0""
                      MaxDropDownHeight=""200"" IsDropDownOpen=""False""
                      Watermark=""Tape une ville..."" WatermarkColor=""#FF808080""
                      CornerRadius=""10"" FocusedBorderBrush=""DarkBlue""
                      SuggestionBackground=""White"" SuggestionForeground=""Black""
                      SelectedSuggestionBackground=""#FF00D1FF"" SelectedSuggestionForeground=""Black""
                      Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                      SuggestionSelected=""Auto_SuggestionSelected"" />
<!-- FilterMode : ""Contains"" (défaut : la suggestion contient le texte) ou ""StartsWith"" (elle commence par le texte). Insensible à la casse. -->
<!-- MaxSuggestions = 0 (défaut) : pas de limite. Ex. : MaxSuggestions=""5"" (les 5 premières seulement). -->
<!-- Champ vide = toutes les suggestions (jusqu'à MaxSuggestions) : on voit les choix dès le focus. -->
<!-- Entrée = choisir la suggestion surlignée (la première par défaut), Échap = fermer, Bas (liste fermée) = rouvrir. -->
<!-- Récupérer la valeur : Text (le texte) ou e.Suggestion dans SuggestionSelected (l'objet choisi, tel quel). -->
<!-- Pas de SelectedItem (volontaire) : le choix devient le Text ; pas d'événement Search (Entrée choisit, ne cherche pas) ; pas de X (vider avec Text = """"). -->
<!-- La liste (ItemsSource) se pose en code, pas en XAML : monChamp.ItemsSource = villes; -->";
            code_SegmentedControlCustom.Text = @"<custom:SegmentedControlCustom ItemsSource=""{Binding Periodes}"" SelectedIndex=""1""
                     SelectedItem=""{Binding PeriodeChoisie}"" DisplayMemberPath=""Nom""
                     SelectedBackground=""#FF00D1FF"" SelectedForeground=""Black""
                     HoverBackground=""#FFE8E8E8"" CornerRadius=""10"" SegmentSpacing=""0""
                     Orientation=""Horizontal"" Padding=""12,6,12,6"" FontSize=""14""
                     Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                     SelectionChanged=""MonSeg_SelectionChanged"" />
<!-- Items en XAML (sans ItemsSource) : -->
<!-- <custom:SegmentedControlCustom SelectedIndex=""1""> -->
<!--     <sys:String>Jour</sys:String> -->
<!--     <sys:String>Semaine</sys:String> -->
<!--     <sys:String>Mois</sys:String> -->
<!-- </custom:SegmentedControlCustom> -->
<!-- + xmlns:sys=""clr-namespace:System;assembly=System.Runtime"" sur la fenêtre. -->
<!-- Les segments se partagent la largeur à parts égales. -->
<!-- Sélection en code : seg.SelectedIndex = 1; object choix = seg.SelectedItem; -->
<!-- Handler (même signature que ListBox / ComboBox) : -->
<!-- private void MonSeg_SelectionChanged(object sender, SelectionChangedEventArgs e) -->
<!-- { -->
<!--     if (e.AddedItems.Count == 0) return; // sélection effacée -->
<!--     string choix = (string)e.AddedItems[0]; -->
<!-- } -->";
            code_BadgeCustom.Text = @"<custom:BadgeCustom BadgeText=""3"" BadgeBackground=""#FFE53935"" BadgeForeground=""White""
                     BadgePosition=""TopRight"" BadgeCornerRadius=""1000""
                     BadgeFontSize=""11"" BadgeFontWeight=""Bold"" BadgePadding=""6,2""
                     BadgeBorderBrush=""White"" BadgeBorderThickness=""2"">
    <Button Content=""Messages"" Width=""140"" Height=""42"" />
</custom:BadgeCustom>
<!-- Pastille point seul (sans texte) : BadgeText="""" (vide) = rond de 12 x 12 px. -->
<!-- Ex. : point vert « en ligne » sur un avatar : BadgeText="""" BadgeBackground=""#FF22C55E"" BadgePosition=""BottomRight"". -->
<!-- Étiquette « Nouveau » sur une carte : BadgeText=""Nouveau"" BadgeBackground=""#FF42A227"". -->
<!-- La pastille est centrée sur le coin (elle dépasse de 10 px) et ne capte pas les clics. -->
<!-- Pas de Néon (volontaire) : une pastille n'en a pas besoin. -->
<!-- Content est hérité de ContentControl : c'est l'élément enveloppé (bouton, carte, image...). -->";
            code_ScrollViewerCustom.Text = @"<custom:ScrollViewerCustom Height=""150""
                     ScrollBarThumbBrush=""#FFC8C8C8"" ScrollBarTrackBrush=""#FFF0F0F0""
                     ScrollBarHoverBrush=""#FFA8A8A8"" ScrollBarPressedBrush=""#FF808080""
                     ScrollBarWidth=""12"" ScrollBarCornerRadius=""6""
                     ScrollBarOpacity=""1"" ShowArrowButtons=""False"">
    <StackPanel>
        <!-- Contenu long... -->
    </StackPanel>
</custom:ScrollViewerCustom>
<!-- Visibilité des barres (héritée du ScrollViewer WPF, pas redéfinie) : -->
<!-- VerticalScrollBarVisibility=""Auto"" (Auto / Visible / Hidden / Disabled) -->
<!-- + HorizontalScrollBarVisibility=""Auto"" pour défiler aussi en largeur. -->
<!-- Pas de CornerRadius ni de Néon sur ce contrôle (volontaire) : -->
<!-- le cadre arrondi appartient au conteneur autour (CardCustom, Border). -->";
            code_RangeSliderCustom.Text = @"<custom:RangeSliderCustom Minimum=""0"" Maximum=""100"" LowerValue=""20"" UpperValue=""80""
                     FillBrush=""#FF00D1FF"" TrackBrush=""#FF555555"" ThumbBrush=""#FF00D1FF""
                     ThumbSize=""18"" Orientation=""Horizontal"" CornerRadius=""1000""
                     Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                     LowerValueChanged=""MonSlider_LowerValueChanged"" UpperValueChanged=""MonSlider_UpperValueChanged"" />
<!-- La borne basse ne dépasse jamais la borne haute : une pastille glissée sur l'autre est bloquée (elle ne la dépasse pas, elle ne l'échange pas). -->
<!-- Clic sur la piste : c'est la pastille la PLUS PROCHE qui bouge (à égalité, la basse). -->
<!-- Clavier : flèches = ±1, PgHaut / PgBas = ±10, Début / Fin = bornes — sur la dernière pastille glissée ou cliquée (la basse par défaut). -->
<!-- Pas de ValueTooltip (bulle de valeur) pour l'instant, pas de TrackHeight (piste fixe à 6 px, comme le SliderCustom). -->";
            code_PaginationCustom.Text = @"<custom:PaginationCustom CurrentPage=""1"" TotalPages=""10""
                     ShowFirstLastButtons=""True"" ShowPreviousNextButtons=""True""
                     MaxVisiblePages=""5"" SelectedBackground=""#FF00D1FF"" SelectedForeground=""Black""
                     CornerRadius=""6"" ButtonSpacing=""4""
                     Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                     PageChanged=""MaPagination_PageChanged"" />
<!-- Page 5 sur 10 : 1 … 4 5 6 … 10 (fenêtre centrée sur la page courante). -->
<!-- <custom:PaginationCustom CurrentPage=""5"" TotalPages=""10"" MaxVisiblePages=""5"" /> -->
<!-- 87 documents, 9 par page = 10 pages, sans Premier / Dernier : -->
<!-- <custom:PaginationCustom CurrentPage=""3"" TotalPages=""10"" ShowFirstLastButtons=""False"" /> -->
<!-- TotalPages = 0 : aucun bouton affiché ; TotalPages = 1 : juste le numéro « 1 ». -->
<!-- MaxVisiblePages sous 3 est ramené à 3. -->
<!-- Clavier (quand le contrôle ou un bouton a le focus) : flèches = page +/- 1, Début = 1, Fin = TotalPages. -->
<!-- PageChanged : le code à mettre dans ta fenêtre (MainWindow.xaml.cs) : -->
<!-- private void MaPagination_PageChanged(object sender, RoutedPropertyChangedEventArgs<int> e) -->
<!-- { -->
<!--     ChargerPage(e.NewValue); // recharge juste la page demandée -->
<!-- } -->";
            code_EmptyStateCustom.Text = @"<custom:EmptyStateCustom IconKind=""Search"" Title=""Rien à afficher""
                     Description=""Il n'y a encore rien ici.""
                     ButtonContent=""Ajouter un élément""
                     TitleForeground=""Black"" DescriptionForeground=""#FF808080""
                     ButtonBrush=""#FF00D1FF"" ButtonForeground=""Black""
                     TitleFontSize=""18"" DescriptionFontSize=""14""
                     IconSize=""48"" IconForeground=""#FF808080""
                     Background=""White"" CornerRadius=""0""
                     Neon=""True"" NeonColor=""#FF00D1FF"" NeonRadius=""20""
                     ButtonClicked=""MonEtatVide_ButtonClicked"" />
<!-- Icônes dessinées : IconKind=""Search"" (loupe, défaut) / ""Document"" (page) / ""Folder"" (dossier) / ""None"" (pas d'icône). -->
<!-- Icône à toi (remplace IconKind) : -->
<!-- <custom:EmptyStateCustom.Icon> -->
<!--     <Grid Width=""48"" Height=""48""> -->
<!--         <Ellipse Stroke=""#FF808080"" StrokeThickness=""5"" /> -->
<!--         <Line X1=""36"" Y1=""36"" X2=""47"" Y2=""47"" Stroke=""#FF808080"" StrokeThickness=""6"" /> -->
<!--     </Grid> -->
<!-- </custom:EmptyStateCustom.Icon> -->
<!-- Sans bouton : pas de ButtonContent (null = pas de bouton du tout). -->
<!-- Sans titre / sans texte : Title="""" / Description="""" = masqués (Collapsed). -->
<!-- ButtonClicked : le code à mettre dans ta fenêtre (MainWindow.xaml.cs) : -->
<!-- private void MonEtatVide_ButtonClicked(object sender, RoutedEventArgs e) -->
<!-- { -->
<!--     // Ex. : ouvrir la fenêtre d'ajout, effacer la recherche… -->
<!--     txtResultat.Text = ""Bouton cliqué !""; -->
<!-- } -->";
            code_DividerCustom.Text = @"<custom:DividerCustom Orientation=""Horizontal"" Thickness=""1"" LineBrush=""#FFABADB3""
                     LineStyle=""Solid"" Text=""ou"" TextForeground=""Black""
                     Spacing=""8"" Background=""White"" />
<!-- Par défaut (sans rien) : <custom:DividerCustom /> (trait gris de 1 px, sans texte). -->
<!-- Tirets / pointillés : LineStyle=""Dashed"" / ""Dotted"" (Solid par défaut). -->
<!-- Vertical entre deux panneaux : Orientation=""Vertical"" (il faut lui donner une hauteur, ex. Height=""60""). -->
<!-- Sur fond sombre, la pastille de texte est blanche par défaut : pose Background avec la couleur du panneau. -->";
        }

        private void ShowPage(string nom)
        {
            _pageCourante = nom;
            foreach (UIElement page in _pages.Values) page.Visibility = Visibility.Collapsed;
            if (_pages.TryGetValue(nom, out UIElement? cible)) cible.Visibility = Visibility.Visible;
            contentScroll.ScrollToTop();
            if ((string)navList.SelectedItem != nom) navList.SelectedItem = nom;
        }

        private void NavList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (navList.SelectedItem is string nom && nom != _pageCourante) ShowPage(nom);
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
            navList.SelectionChanged -= NavList_SelectionChanged;
            navList.ItemsSource = null;
            navList.ItemsSource = _navItems
                .Where(n => n.Contains(filtre, StringComparison.OrdinalIgnoreCase)
                    || controlesParPropriete.Contains(n))
                .ToList();
            if (_navItems.Contains(_pageCourante) && navList.Items.Cast<string>().Contains(_pageCourante))
                navList.SelectedItem = _pageCourante;
            navList.SelectionChanged += NavList_SelectionChanged;
            MettreAJourSuggestions(filtre);
        }

        // ===== Thème sombre / clair (v37) =====

        // La coquille passe par les ressources Vitrine* (Window.Resources) :
        // on remplace les pinceaux, les DynamicResource font le reste, y
        // compris pour les pages ajoutées après (les 7 nouveaux contrôles
        // v37) tant qu'elles utilisent les styles de la coquille. Les
        // contrôles gardent leurs défauts blancs/noirs (RA5.7) : on ne
        // touche à aucun contrôle, seulement à la coquille. Le thème sombre
        // est le défaut : au premier lancement, rien ne change.
        private void AppliquerTheme(bool sombre)
        {
            _themeSombre = sombre;
            void Poser(string cle, byte r, byte g, byte b) =>
                Resources[cle] = new SolidColorBrush(Color.FromRgb(r, g, b));
            if (sombre)
            {
                Poser("VitrineFondFenetre", 0x1E, 0x1E, 0x1E);
                Poser("VitrineFondSidebar", 0x23, 0x23, 0x23);
                Poser("VitrineFondCarte", 0x2D, 0x2D, 0x2D);
                Poser("VitrineFondCode", 0xF5, 0xF5, 0xF5);
                Poser("VitrineTexte", 0xED, 0xED, 0xED);
                Poser("VitrineTexteCode", 0x00, 0x00, 0x00);
                Poser("VitrineTexteSecondaire", 0xCC, 0xCC, 0xCC);
                Poser("VitrineTexteFaible", 0x88, 0x88, 0x88);
                Poser("VitrineAccent", 0x00, 0xD1, 0xFF);
                Poser("VitrineBordure", 0x40, 0x40, 0x40);
                Poser("VitrineBordureSidebar", 0x33, 0x33, 0x33);
            }
            else
            {
                Poser("VitrineFondFenetre", 0xF5, 0xF5, 0xF5);
                Poser("VitrineFondSidebar", 0xE9, 0xE9, 0xE9);
                Poser("VitrineFondCarte", 0xFF, 0xFF, 0xFF);
                Poser("VitrineFondCode", 0xED, 0xED, 0xED);
                Poser("VitrineTexte", 0x1A, 0x1A, 0x1A);
                Poser("VitrineTexteCode", 0x00, 0x00, 0x00);
                Poser("VitrineTexteSecondaire", 0x44, 0x44, 0x44);
                Poser("VitrineTexteFaible", 0x77, 0x77, 0x77);
                // Accent assombri en clair : le cyan #00D1FF sur fond blanc
                // est trop pâle pour du texte (titres). La sélection de la
                // nav garde du texte noir dessus dans les deux thèmes.
                Poser("VitrineAccent", 0x00, 0x7A, 0x99);
                Poser("VitrineBordure", 0xCC, 0xCC, 0xCC);
                Poser("VitrineBordureSidebar", 0xCC, 0xCC, 0xCC);
            }
            // Le bouton dit vers où on va, pas où on est.
            if (btnTheme != null) btnTheme.Content = sombre ? "Thème clair" : "Thème sombre";
        }

        private void BtnTheme_Click(object sender, RoutedEventArgs e)
        {
            AppliquerTheme(!_themeSombre);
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
        // « ValueTooltipFormat (nouveau v32) » -> oui pour ValueTooltipFormat,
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
            if (txtSliderValeur != null) txtSliderValeur.Text = $"Valeur: {sliderDemo.Value:0}";
        }

        private void RatingDemo_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (txtValeurRating != null)
            {
                txtValeurRating.Text = "Valeur : " + e.NewValue.ToString(CultureInfo.InvariantCulture);
            }
        }

        private void EmptyStateDemo_ButtonClicked(object sender, RoutedEventArgs e)
        {
            if (txtEmptyStateResultat != null)
                txtEmptyStateResultat.Text = "Bouton cliqué ! (ButtonClicked levé)";
        }
        private void BtnMettre4Rating_Click(object sender, RoutedEventArgs e)
        {
            ratingDemo.Value = 4;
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
        // AutoCompleteBoxCustom (nouveau v37) : le choix d'une suggestion.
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
                txtToastClic.Text = "Click : tu as cliqué sur le toast (il s'est fermé).";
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
        // TagBoxCustom (nouveau v37) : les événements TagAdded /
        // TagRemoved (e.Tag = le tag) et la lecture de Tags en code.
        private void TagDemo_TagAdded(object sender, TagEventArgs e)
        {
            if (txtTagsDemo != null)
                txtTagsDemo.Text = "Dernier événement : TagAdded « " + e.Tag + " »";
        }

        private void TagDemo_TagRemoved(object sender, TagEventArgs e)
        {
            if (txtTagsDemo != null)
                txtTagsDemo.Text = "Dernier événement : TagRemoved « " + e.Tag + " »";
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

        // SegmentedControlCustom — démo en action (nouveau v37) : le
        // texte suit le segment choisi. e.AddedItems[0] = le nouveau
        // choix (vide quand la sélection est effacée).
        private void SegDemo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (txtSegValeur == null) return;
            txtSegValeur.Text = e.AddedItems.Count == 0
                ? "Choix : (aucun)"
                : "Choix : " + e.AddedItems[0];
        }

        // Cas d'utilisation — Jour / Semaine / Mois : le segment change
        // le texte de vue en dessous (nouveau v37).
        private void SegVue_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (txtVuePeriode == null) return;
            string vue = e.AddedItems.Count == 0 ? "Jour" : e.AddedItems[0]?.ToString() ?? "Jour";
            txtVuePeriode.Text = vue switch
            {
                "Semaine" => "Vue Semaine : tes 7 prochains jours, réunions et deadlines.",
                "Mois" => "Vue Mois : le mois en un coup d'œil, 30 jours sur une grille.",
                _ => "Vue Jour : ta journée heure par heure, une seule colonne.",
            };
        }

        // Cas d'utilisation — Tous / Actifs / Archivés : le segment
        // refiltre la liste en dessous (nouveau v37).
        private void SegFiltre_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lstTaches == null || txtFiltreStatut == null) return;
            string filtre = e.AddedItems.Count == 0 ? "Tous" : e.AddedItems[0]?.ToString() ?? "Tous";
            IEnumerable<Tache> visibles = filtre == "Tous"
                ? _taches
                : _taches.Where(t => t.Statut == filtre);
            lstTaches.ItemsSource = visibles.Select(t => t.Nom).ToList();
            txtFiltreStatut.Text = $"{lstTaches.Items.Count} tâche(s) — filtre : {filtre}";
        }

        // Cas d'utilisation — S / M / L : le segment change le texte
        // (et le prix) en dessous (nouveau v37).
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
        // l'aperçu en dessous (nouveau v37).
        private void SegTheme_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (apercuTheme == null || txtTheme == null) return;
            string theme = e.AddedItems.Count == 0 ? "Clair" : e.AddedItems[0]?.ToString() ?? "Clair";
            if (theme == "Sombre")
            {
                apercuTheme.Background = new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x1E));
                txtTheme.Foreground = Brushes.White;
                txtTheme.Text = "Thème Sombre : fond #FF1E1E1E, texte blanc — le segment actif reste cyan.";
            }
            else
            {
                apercuTheme.Background = Brushes.White;
                txtTheme.Foreground = Brushes.Black;
                txtTheme.Text = "Thème Clair : fond blanc, texte noir — le segment actif reste cyan.";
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
            txtStatut.Text = $"Recherche lancée pour « {searchDemo.Text} » — {lstResultats.Items.Count} résultat(s).";
        }

        // Clic sur la loupe (nouveau v15) : même action que Entrée, mais à la souris.
        private void SearchLoupeDemo_SearchIconClicked(object sender, RoutedEventArgs e)
        {
            string filtre = searchLoupeDemo.Text ?? string.Empty;
            lstResultats.ItemsSource = _documents
                .Where(d => d.Contains(filtre, StringComparison.OrdinalIgnoreCase))
                .ToList();
            txtLoupeStatut.Text = $"Loupe cliquée ! Recherche lancée pour « {filtre} » — {lstResultats.Items.Count} résultat(s).";
        }
        // Suggestion choisie (nouveau v37) : la suggestion a déjà rempli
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
            txtAutoStatut.Text = $"Suggestion choisie : « {e.Suggestion} » — {lstResultatsAuto.Items.Count} résultat(s).";
        }

        // IsLoading en action (nouveau v26) : le bouton tourne pendant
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
            await Task.Delay(3000); // ici : ton téléchargement
            btnDownloadDemo.IsLoading = false;
            txtDownloadDemo.Text = "Téléchargé !";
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
