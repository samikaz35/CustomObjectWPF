using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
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
            "RatingCustom", "FilePickerCustom", "ColorPickerCustom"
        };

        private readonly Dictionary<string, UIElement> _pages = new();
        private string _pageCourante = "Accueil";

        private readonly List<string> _documents = new()
        {
            "Rapport.docx", "Budget.xlsx", "Photo.png", "Contrat.pdf",
            "Notes.txt", "Présentation.pptx", "Facture.pdf", "CV.docx",
            "Code source.zip", "Manuel.pdf", "Liste.csv", "Dessin.svg"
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

            // Palette prédéfinie custom de l'exemple PresetColors du
            // ColorPicker (4 couleurs seulement, la palette par défaut en
            // a 16) — nouveau v32.
            colorDemoPalette.PresetColors = new ObservableCollection<Color>
            {
                Colors.Red, Colors.Green, Colors.Blue, Colors.Yellow
            };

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

            // DatePicker : IsDropDownOpen se change en code (ouvre / ferme).
            btnDateOpenDemo.Click += (s, e) => dateOpenDemo.IsDropDownOpen = !dateOpenDemo.IsDropDownOpen;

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
<!-- La bulle suit la souris (nouveau v34) : placée en coordonnées écran, repositionnée à chaque mouvement. -->";
            code_ListBoxCustom.Text = @"<custom:ListBoxCustom Width=""320"" Height=""140"" CornerRadius=""10"" ItemCornerRadius=""8""
                      SelectedItemBackground=""#FF00D1FF"" SelectedItemForeground=""Black""
                      SelectedItemBorderBrush=""#FF00D1FF"" SelectedItem=""Code"" EmptyText=""Aucun élément"">
    <ListBoxItem>Documents</ListBoxItem>
    <ListBoxItem>Images</ListBoxItem>
    <ListBoxItem>Code</ListBoxItem>
</custom:ListBoxCustom>";
            code_TextBoxCustom.Text = @"<custom:TextBoxCustom Text=""Bonjour"" Watermark=""Tape ton nom..."" WatermarkColor=""#FF808080""
                      CornerRadius=""10"" FocusedBorderBrush=""DarkBlue""
                      Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20""
                      ShowClearButton=""True"" ClearIcon=""Images/x.png"" ClearIconColor=""Black""
                      ClearIconHoverColor=""Red"" ClearIconHoverBackground=""#FFEEEEEE"" />";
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
                        Search=""Recherche_Search"" SearchIconClicked=""Recherche_SearchIconClicked"" />";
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
                       FocusedBorderBrush=""DarkBlue"" Neon=""True"" NeonColor=""Cyan"" NeonRadius=""20"" />";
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
            navList.SelectionChanged -= NavList_SelectionChanged;
            navList.ItemsSource = null;
            navList.ItemsSource = _navItems
                .Where(n => n.Contains(filtre, StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (_navItems.Contains(_pageCourante) && navList.Items.Cast<string>().Contains(_pageCourante))
                navList.SelectedItem = _pageCourante;
            navList.SelectionChanged += NavList_SelectionChanged;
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
        private void BtnMettre4Rating_Click(object sender, RoutedEventArgs e)
        {
            ratingDemo.Value = 4;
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
    }
}
