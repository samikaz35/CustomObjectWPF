// CustomObjectWPF — TabControlCustom

using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Controls = System.Windows.Controls;
using Media = System.Windows.Media;
using WPF = System.Windows;

namespace CustomObjectWPF.Model;

/// <summary>
/// Position de la barre d'onglets du TabControlCustom
/// (comme Visibility en WPF : des options prédéfinies, pas du texte libre).
/// </summary>
public enum TabPosition
{
    Top,    // Onglets en haut (défaut)
    Bottom, // Onglets en bas
    Left,   // Onglets à gauche (verticaux)
    Right   // Onglets à droite (verticaux)
}

// ========================================================================
// COMMENT ÇA MARCHE (lis-moi avant d'utiliser le contrôle)
// ========================================================================
// TabControlCustom, c'est le TabControl de WPF avec juste le style refait :
// TOUT le comportement vient de la classe de base (Controls.TabControl).
// Tu n'as donc rien à apprendre de nouveau pour l'utiliser.
//
// 1) AJOUTER DES ONGLETS (en XAML — exactement comme un TabControl normal) :
//      <custom:TabControlCustom>
//          <TabItem Header="Accueil">
//              <TextBlock Text="Contenu de l'accueil" />
//          </TabItem>
//          <TabItem Header="Paramètres">
//              <StackPanel>
//                  <!-- tes contrôles -->
//              </StackPanel>
//          </TabItem>
//      </custom:TabControlCustom>
//    Chaque <TabItem> = un bouton d'onglet (son Header = le titre affiché)
//    + une page (son Content = ce qui s'affiche quand on clique dessus).
//    Le contenu de chaque TabItem est affiché TEL QUEL, sans transformation :
//    mets-y n'importe quel contrôle (TextBox, ListBox, Grid, tes customs...).
//    Tu peux aussi remplir les onglets en code :
//      monTabControl.Items.Add(new TabItem { Header = "Aide", Content = ... });
//    ou lier une liste : ItemsSource = maListe (avec ItemTemplate /
//    ContentTemplate si tu veux un affichage personnalisé).
//
// 2) CHANGER D'ONGLET EN CODE :
//      monTabControl.SelectedIndex = 1;         // 2e onglet (0 = le 1er)
//      monTabControl.SelectedItem = monTabItem; // l'onglet lui-même
//      int i = monTabControl.SelectedIndex;     // lire l'onglet actif
//    L'événement SelectionChanged (hérité) te prévient quand ça change.
//    Au clavier, les flèches passent d'un onglet à l'autre (hérité aussi).
//
// 3) POSITION DE LA BARRE D'ONGLETS (TabPosition) :
//    Top (défaut) = onglets en haut, Bottom = en bas, Left = à gauche,
//    Right = à droite. Quand tu changes TabPosition, deux choses se
//    passent (RefreshTabPosition) :
//      (a) la propriété de base TabStripPlacement est mise à jour — c'est
//          ELLE que la TabPanel lit pour savoir si les onglets se rangent
//          en ligne (Top/Bottom) ou en colonne (Left/Right) ;
//      (b) la TabPanel est re-dockée dans le DockPanel du template, sans
//          marge côté contenu : les onglets touchent la zone de contenu
//          (avant, 4 px de jour les faisaient "flotter" au-dessus de
//          la carte et ressembler à des boutons).
//    Utilise TabPosition (pas TabStripPlacement directement) : c'est elle
//    qui pilote les deux. Si tu poses TabStripPlacement en XAML, la
//    prochaine mise à jour de TabPosition l'écrasera.
//
// 4) COULEURS DES ONGLETS (comment elles sont appliquées) :
//      - Onglet NON sélectionné : fond = UnselectedTabBackground (gris
//        sombre #FF2D2D2D), texte = UnselectedTabForeground (blanc).
//      - Onglet SÉLECTIONNÉ : fond = SelectedTabBackground (cyan
//        #FF00D1FF), texte = SelectedTabForeground (noir).
//      - Onglet SURVOLÉ (souris dessus, non sélectionné) : fond #FF404040
//        (un peu plus clair que le gris sombre), texte inchangé (blanc
//        sur #FF404040 reste lisible).
//    Technique (comme ListBoxCustom) : le style de l'onglet
//    (BuildTabItemStyle) pose les couleurs "non sélectionné" en Setters,
//    et le template de l'onglet a deux triggers — survol PUIS sélection,
//    dans cet ordre : la sélection est ajoutée après, donc elle GAGNE sur
//    le survol. (Si l'ordre était inversé, un onglet choisi survolé
//    reprendrait la couleur de survol.) La bordure de chaque onglet est
//    TabBorderBrush — sauf l'onglet sélectionné, qui prend
//    SelectedTabBorderBrush si elle est définie (sinon TabBorderBrush).
//    Le fond de chaque bouton d'onglet est un Border arrondi
//    (TabCornerRadius), haut de 32 px minimum (TabHeight) pour ne pas
//    être coupé, avec TabSpacing / 2 de marge autour (4 px de jour
//    entre deux onglets par défaut). Le fond de la barre d'onglets,
//    c'est TabBackground (transparent par défaut).
//
// 5) ZONE DE CONTENU :
//    C'est un Border ("contentBorder") qui contient un ContentPresenter
//    nommé PART_SelectedContentHost — c'est le nom que le TabControl de
//    base cherche pour y afficher le contenu de l'onglet sélectionné
//    (ne pas renommer). Son fond = ContentBackground (blanc), sa bordure
//    = ContentBorderBrush, ses coins reprennent TabCornerRadius (même
//    rayon que les onglets, pour rester cohérent). Le contenu est décalé
//    de Padding (12 par défaut) des bords : change Padding en XAML pour
//    ajuster la marge intérieure.
//
// 6) NÉON :
//    Comme CardCustom : la lueur est appliquée sur le Border de la zone
//    de contenu ("contentBorder"), PAS sur le contrôle entier — sinon le
//    texte des onglets et du contenu deviendrait flou (ClearType
//    désactivé). Neon="True" + NeonColor + NeonRadius (20 par défaut).
// ========================================================================

/// <summary>
/// Onglets (comme un TabControl WPF normal) avec le style refait : boutons
/// d'onglet arrondis, couleurs sélectionné / non sélectionné pilotables,
/// barre d'onglets déplaçable (TabPosition) et néon sur la zone de contenu.
/// Hérite de TabControl : les onglets se définissent en XAML avec des
/// TabItem, SelectedIndex / SelectedItem changent l'onglet actif, le clavier
/// (flèches) fonctionne sans code. Voir le gros commentaire au-dessus de
/// la classe pour le mode d'emploi complet.
/// </summary>
[System.Drawing.ToolboxBitmap(typeof(TabControlCustom))]
public class TabControlCustom : Controls.TabControl
{
    #region Dependency Properties

    /// <summary>
    /// Coins arrondis des boutons d'onglet (et de la zone de contenu,
    /// qui reprend le même rayon). 0 = rectangles vifs.
    /// </summary>
    public static readonly DependencyProperty TabCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(TabCornerRadius),
            typeof(CornerRadius),
            typeof(TabControlCustom),
            new PropertyMetadata(new CornerRadius(8)));

    /// <summary>
    /// Fond de l'onglet sélectionné. Défaut : cyan #FF00D1FF.
    /// </summary>
    public static readonly DependencyProperty SelectedTabBackgroundProperty =
        DependencyProperty.Register(
            nameof(SelectedTabBackground),
            typeof(Brush),
            typeof(TabControlCustom),
            new PropertyMetadata(new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF"))));

    /// <summary>
    /// Couleur du texte de l'onglet sélectionné. Défaut : noir
    /// (lisible sur le fond cyan).
    /// </summary>
    public static readonly DependencyProperty SelectedTabForegroundProperty =
        DependencyProperty.Register(
            nameof(SelectedTabForeground),
            typeof(Brush),
            typeof(TabControlCustom),
            new PropertyMetadata(Media.Brushes.Black));

    /// <summary>
    /// Fond des onglets non sélectionnés. Défaut : gris sombre #FF2D2D2D
    /// (la couleur des cartes de la vitrine).
    /// </summary>
    public static readonly DependencyProperty UnselectedTabBackgroundProperty =
        DependencyProperty.Register(
            nameof(UnselectedTabBackground),
            typeof(Brush),
            typeof(TabControlCustom),
            new PropertyMetadata(new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FF2D2D2D"))));

    /// <summary>
    /// Couleur du texte des onglets non sélectionnés. Défaut : blanc
    /// (lisible sur le fond gris sombre).
    /// </summary>
    public static readonly DependencyProperty UnselectedTabForegroundProperty =
        DependencyProperty.Register(
            nameof(UnselectedTabForeground),
            typeof(Brush),
            typeof(TabControlCustom),
            new PropertyMetadata(Media.Brushes.White));

    /// <summary>
    /// Couleur de la bordure des boutons d'onglet. Défaut : #FF404040.
    /// </summary>
    public static readonly DependencyProperty TabBorderBrushProperty =
        DependencyProperty.Register(
            nameof(TabBorderBrush),
            typeof(Brush),
            typeof(TabControlCustom),
            new PropertyMetadata(new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FF404040"))));

    /// <summary>
    /// Couleur de la bordure de l'onglet SÉLECTIONNÉ. Null par défaut
    /// = TabBorderBrush (la bordure des onglets non sélectionnés).
    /// </summary>
    public static readonly DependencyProperty SelectedTabBorderBrushProperty =
        DependencyProperty.Register(
            nameof(SelectedTabBorderBrush),
            typeof(Brush),
            typeof(TabControlCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Fond de la zone de contenu (la carte sous les onglets).
    /// Défaut : blanc.
    /// </summary>
    public static readonly DependencyProperty ContentBackgroundProperty =
        DependencyProperty.Register(
            nameof(ContentBackground),
            typeof(Brush),
            typeof(TabControlCustom),
            new PropertyMetadata(Media.Brushes.White));

    /// <summary>
    /// Couleur de la bordure de la zone de contenu. Défaut : #FF404040.
    /// </summary>
    public static readonly DependencyProperty ContentBorderBrushProperty =
        DependencyProperty.Register(
            nameof(ContentBorderBrush),
            typeof(Brush),
            typeof(TabControlCustom),
            new PropertyMetadata(new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FF404040"))));

    /// <summary>
    /// Marge intérieure de chaque bouton d'onglet (autour du titre).
    /// Défaut : 12 px à gauche/droite, 6 px en haut/bas.
    /// </summary>
    public static readonly DependencyProperty TabPaddingProperty =
        DependencyProperty.Register(
            nameof(TabPadding),
            typeof(Thickness),
            typeof(TabControlCustom),
            new PropertyMetadata(new Thickness(12, 6, 12, 6)));

    /// <summary>
    /// Taille du texte des titres d'onglet. Défaut : 14.
    /// </summary>
    public static readonly DependencyProperty TabFontSizeProperty =
        DependencyProperty.Register(
            nameof(TabFontSize),
            typeof(double),
            typeof(TabControlCustom),
            new PropertyMetadata(14.0));

    /// <summary>
    /// Hauteur des boutons d'onglet, en px. Défaut : 32 (texte 14 +
    /// Padding 6+6 + bordure 1+1 + marge). C'est une hauteur MINIMALE
    /// (MinHeight sur le Border de l'onglet) : un titre très gros peut
    /// la dépasser, mais un onglet ne peut plus être coupé (trop court
    /// / texte serré) par un style ou un thème.
    /// </summary>
    public static readonly DependencyProperty TabHeightProperty =
        DependencyProperty.Register(
            nameof(TabHeight),
            typeof(double),
            typeof(TabControlCustom),
            new PropertyMetadata(32.0));

    /// <summary>
    /// Fond de la barre d'onglets (la TabPanel). Null par défaut =
    /// transparent : la barre laisse voir le fond du contrôle. Pose
    /// une couleur pour une barre bien visible (ex. : "LightBlue").
    /// </summary>
    public static readonly DependencyProperty TabBackgroundProperty =
        DependencyProperty.Register(
            nameof(TabBackground),
            typeof(Brush),
            typeof(TabControlCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Graisse du texte des titres d'onglet. Défaut : Normal.
    /// Mets Bold pour des titres bien visibles.
    /// </summary>
    public static readonly DependencyProperty TabFontWeightProperty =
        DependencyProperty.Register(
            nameof(TabFontWeight),
            typeof(FontWeight),
            typeof(TabControlCustom),
            new PropertyMetadata(FontWeights.Normal));

    /// <summary>
    /// Espace ENTRE deux onglets, en px. Défaut : 4 (la Marge de
    /// chaque onglet vaut TabSpacing / 2 de chaque côté, donc 4 px
    /// de jour entre deux onglets par défaut).
    /// </summary>
    public static readonly DependencyProperty TabSpacingProperty =
        DependencyProperty.Register(
            nameof(TabSpacing),
            typeof(double),
            typeof(TabControlCustom),
            new PropertyMetadata(4.0));

    /// <summary>
    /// Position de la barre d'onglets : Top (défaut), Bottom, Left ou
    /// Right. Changer cette propriété re-docke la barre dans le template
    /// ET met à jour TabStripPlacement (la propriété de base que la
    /// TabPanel lit pour ranger les onglets en ligne ou en colonne).
    /// </summary>
    public static readonly DependencyProperty TabPositionProperty =
        DependencyProperty.Register(
            nameof(TabPosition),
            typeof(TabPosition),
            typeof(TabControlCustom),
            new PropertyMetadata(TabPosition.Top, OnTabPositionChanged));

    /// <summary>
    /// Lueur néon autour de la zone de contenu. Faux par défaut.
    /// </summary>
    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(TabControlCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>
    /// Taille du flou de la lueur néon. Défaut : 12.
    /// </summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(TabControlCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    /// <summary>
    /// Couleur de la lueur néon. Défaut : cyan #FF00D1FF.
    /// </summary>
    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(TabControlCustom),
            new PropertyMetadata(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF"),
                OnNeonPropertyChanged));

    /// <summary>
    /// Texte de la pastille badge (ex. : "3", "Nouveau"). null
    /// (défaut) = pas de pastille. Vide = simple point, sans texte.
    /// </summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(TabControlCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>
    /// Fond de la pastille badge. null (défaut) = rouge vif #FFE53935.
    /// </summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(TabControlCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>
    /// Couleur du texte de la pastille badge. null (défaut) = blanc.
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(TabControlCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>
    /// Coin où se pose la pastille badge. Défaut : TopRight (en haut
    /// à droite, le coin classique d'un badge de notification).
    /// </summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(TabControlCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    #endregion

    #region Propriétés

    public CornerRadius TabCornerRadius
    {
        get => (CornerRadius)GetValue(TabCornerRadiusProperty);
        set => SetValue(TabCornerRadiusProperty, value);
    }

    public Brush SelectedTabBackground
    {
        get => (Brush)GetValue(SelectedTabBackgroundProperty);
        set => SetValue(SelectedTabBackgroundProperty, value);
    }

    public Brush SelectedTabForeground
    {
        get => (Brush)GetValue(SelectedTabForegroundProperty);
        set => SetValue(SelectedTabForegroundProperty, value);
    }

    public Brush UnselectedTabBackground
    {
        get => (Brush)GetValue(UnselectedTabBackgroundProperty);
        set => SetValue(UnselectedTabBackgroundProperty, value);
    }

    public Brush UnselectedTabForeground
    {
        get => (Brush)GetValue(UnselectedTabForegroundProperty);
        set => SetValue(UnselectedTabForegroundProperty, value);
    }

    public Brush TabBorderBrush
    {
        get => (Brush)GetValue(TabBorderBrushProperty);
        set => SetValue(TabBorderBrushProperty, value);
    }

    public Brush SelectedTabBorderBrush
    {
        get => (Brush)GetValue(SelectedTabBorderBrushProperty);
        set => SetValue(SelectedTabBorderBrushProperty, value);
    }

    public Brush ContentBackground
    {
        get => (Brush)GetValue(ContentBackgroundProperty);
        set => SetValue(ContentBackgroundProperty, value);
    }

    public Brush ContentBorderBrush
    {
        get => (Brush)GetValue(ContentBorderBrushProperty);
        set => SetValue(ContentBorderBrushProperty, value);
    }

    public Thickness TabPadding
    {
        get => (Thickness)GetValue(TabPaddingProperty);
        set => SetValue(TabPaddingProperty, value);
    }

    public double TabFontSize
    {
        get => (double)GetValue(TabFontSizeProperty);
        set => SetValue(TabFontSizeProperty, value);
    }

    public double TabHeight
    {
        get => (double)GetValue(TabHeightProperty);
        set => SetValue(TabHeightProperty, value);
    }

    public Brush TabBackground
    {
        get => (Brush)GetValue(TabBackgroundProperty);
        set => SetValue(TabBackgroundProperty, value);
    }

    public FontWeight TabFontWeight
    {
        get => (FontWeight)GetValue(TabFontWeightProperty);
        set => SetValue(TabFontWeightProperty, value);
    }

    public double TabSpacing
    {
        get => (double)GetValue(TabSpacingProperty);
        set => SetValue(TabSpacingProperty, value);
    }

    public TabPosition TabPosition
    {
        get => (TabPosition)GetValue(TabPositionProperty);
        set => SetValue(TabPositionProperty, value);
    }

    public bool Neon
    {
        get => (bool)GetValue(NeonProperty);
        set => SetValue(NeonProperty, value);
    }

    public double NeonRadius
    {
        get => (double)GetValue(NeonRadiusProperty);
        set => SetValue(NeonRadiusProperty, value);
    }

    public string? BadgeText
    {
        get => (string?)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    public Brush? BadgeBackground
    {
        get => (Brush?)GetValue(BadgeBackgroundProperty);
        set => SetValue(BadgeBackgroundProperty, value);
    }

    public Brush? BadgeForeground
    {
        get => (Brush?)GetValue(BadgeForegroundProperty);
        set => SetValue(BadgeForegroundProperty, value);
    }

    public BadgePosition BadgePosition
    {
        get => (BadgePosition)GetValue(BadgePositionProperty);
        set => SetValue(BadgePositionProperty, value);
    }

    public Media.Color NeonColor
    {
        get => (Media.Color)GetValue(NeonColorProperty);
        set => SetValue(NeonColorProperty, value);
    }

    private static void OnTabPositionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TabControlCustom tabs) tabs.RefreshTabPosition();
    }

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TabControlCustom tabs) tabs.RefreshNeon();
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TabControlCustom tabs) tabs.RefreshBadge();
    }

    #endregion

    #region Constructeur

    // La barre d'onglets (trouvée dans le template) et la bordure de la
    // zone de contenu (qui porte le néon). Null tant que le template
    // n'est pas appliqué : RefreshTabPosition / RefreshNeon le gèrent
    // (elles sortent tôt si la partie est null).
    private TabPanel? _tabPanel;
    private Border? _contentBorder;

    public TabControlCustom()
    {
        // Fond blanc + texte noir par défaut : sans ça, le contrôle
        // héritait la couleur claire de la fenêtre et les titres
        // d'onglets devenaient illisibles (texte clair sur fond
        // sombre des onglets non sélectionnés).
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        SetValue(ForegroundProperty, Media.Brushes.Black);
        // Marge intérieure de la zone de contenu (le contenu ne touche
        // pas les bords de la carte). C'est le Padding du TabControl :
        // change-le en XAML (Padding="...") pour l'ajuster.
        SetCurrentValue(PaddingProperty, new Thickness(12));
        Template = BuildTemplate();
        // Style des onglets : si tu définis ton propre ItemContainerStyle
        // en XAML, le tien remplace celui-ci (posé après le constructeur).
        ItemContainerStyle = BuildTabItemStyle();
        // Cohérent avec TabPosition = Top (défaut) : la TabPanel oriente
        // les onglets d'après cette propriété de base (voir
        // RefreshTabPosition).
        TabStripPlacement = Dock.Top;
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _tabPanel = Template.FindName("tabPanel", this) as TabPanel;
        _contentBorder = Template.FindName("contentBorder", this) as Border;
        Grid? rootGrid = Template.FindName("rootGrid", this) as Grid;
        RefreshNeon();
        RefreshTabPosition();
        AttachBadge(rootGrid);
        RefreshBadge();
    }

    // Repositionne la barre d'onglets quand TabPosition change (ou au
    // chargement, via OnApplyTemplate). Deux actions, les deux
    // nécessaires — voir le gros commentaire en tête de classe :
    // 1) TabStripPlacement (propriété de base) est synchronisée : c'est
    //    elle que la TabPanel lit pour ranger les onglets en ligne
    //    (Top/Bottom) ou en colonne (Left/Right). Sans ça, des onglets
    //    à gauche resteraient en ligne dans une colonne étroite.
    //    On la pose AVANT le test _tabPanel == null : elle est utile
    //    même si le template n'est pas encore appliqué (la TabPanel la
    //    lira à sa première mesure).
    // 2) La TabPanel est re-dockée dans le DockPanel du template, SANS
    //    marge côté contenu : les onglets touchent la zone de contenu
    //    (avant, 4 px de jour les faisaient "flotter" au-dessus de la
    //    carte et ressembler à des boutons). Changer le Dock invalide
    //    aussi la mesure de la TabPanel, donc elle se ré-oriente bien
    //    quand on passe de Top à Left en cours de route.
    private void RefreshTabPosition()
    {
        TabStripPlacement = TabPosition switch
        {
            TabPosition.Bottom => Dock.Bottom,
            TabPosition.Left => Dock.Left,
            TabPosition.Right => Dock.Right,
            _ => Dock.Top
        };

        if (_tabPanel == null) return;

        DockPanel.SetDock(_tabPanel, TabStripPlacement);
        // Pas de marge côté contenu : les onglets TOUCHENT la zone de
        // contenu (voir le commentaire au-dessus).
        _tabPanel.Margin = new Thickness(0);
    }

    #endregion

    #region Néon (lueur sur la zone de contenu)

    // La lueur est appliquée sur le Border de la zone de contenu
    // ("contentBorder"), PAS sur le contrôle entier : les titres des
    // onglets et le contenu restent nets (sinon ClearType désactivé
    // + texte flou). Même pattern que CardCustom.
    private void RefreshNeon()
    {
        if (_contentBorder != null)
        {
            NeonHelper.ApplyEffect(_contentBorder, Neon, NeonColor, NeonRadius);
            Effect = null; // pas de double lueur : elle est sur la couche interne
        }
        else
        {
            // Template pas encore appliqué (constructeur) : fallback temporaire
            NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
        }
    }

    #endregion

    #region Badge (pastille en surimpression)

    // Pastille badge (v38), créée une seule fois (voir AttachBadge)
    // et ajoutée à la grille racine du template, au-dessus du reste
    // (en Z). Null tant que le template n'est pas appliqué (RA6.4).
    // Le rendu est factorisé dans BadgeHelper (Common.cs) : ici, on
    // ne fait que l'attacher et la rafraîchir.
    private Controls.Border? _badge;

    // Attache la pastille (créée une seule fois) à la grille racine
    // du template. Si le template est réappliqué, on la rattache à
    // la nouvelle grille : Children.Add la détache de l'ancienne.
    private void AttachBadge(Grid? rootGrid)
    {
        if (rootGrid == null) return;
        if (_badge == null) _badge = BadgeHelper.CreateBadge();
        if (_badge.Parent == rootGrid) return;
        rootGrid.Children.Add(_badge);
        // La pastille couvre toute la grille (pas juste la cellule
        // 0,0) : son coin est celui du contrôle entier.
        Controls.Grid.SetRowSpan(_badge, Math.Max(1, rootGrid.RowDefinitions.Count));
        Controls.Grid.SetColumnSpan(_badge, Math.Max(1, rootGrid.ColumnDefinitions.Count));
    }

    // Texte, fond et coin pilotés par les DPs BadgeText /
    // BadgeBackground / BadgeForeground / BadgePosition. null =
    // pas de pastille (BadgeText null). Protégée (RA6.1) : les
    // callbacks des DPs peuvent arriver avant OnApplyTemplate.
    private void RefreshBadge()
    {
        if (_badge == null) return;
        BadgeHelper.UpdateBadge(_badge, BadgeText, BadgeBackground, BadgeForeground);
        BadgeHelper.PositionBadge(_badge, BadgePosition);
    }

    #endregion

    #region Template

    private Controls.ControlTemplate BuildTemplate()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        // Racine : une Grille qui enveloppe un DockPanel. La TabPanel
        // est dockée d'un côté (son Dock est posé en code par
        // RefreshTabPosition, selon TabPosition) et la zone de contenu
        // remplit le reste (LastChildFill = true : le dernier enfant
        // prend tout l'espace qui reste). La grille, c'est aussi le
        // support de la pastille badge (v38), posée par-dessus tout.
        FrameworkElementFactory dock = new(typeof(Controls.DockPanel));
        dock.Name = "rootDock";
        dock.SetBinding(
            Controls.DockPanel.BackgroundProperty,
            new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
        dock.SetValue(Controls.DockPanel.LastChildFillProperty, true);

        // La barre d'onglets. IsItemsHost = true est OBLIGATOIRE : c'est
        // comme ça que le TabControl sait où mettre les TabItem générés.
        // Sans ça, les onglets n'apparaissent pas (le contrôle aurait
        // l'air vide alors que les TabItem existent bien dans Items).
        FrameworkElementFactory tabPanel = new(typeof(TabPanel));
        tabPanel.Name = "tabPanel";
        tabPanel.SetValue(Controls.Panel.IsItemsHostProperty, true);
        // La barre d'onglets est AU-DESSUS de la zone de contenu : c'est
        // ce qui permet à l'onglet sélectionné de chevaucher de 1 px la
        // bordure du contenu et de la recouvrir (sinon le contenu, ajouté
        // après, passerait devant et cacherait le chevauchement).
        tabPanel.SetValue(Controls.Panel.ZIndexProperty, 1);
        // Fond de la barre d'onglets (TabBackground). Null par défaut
        // = transparent : la barre laisse voir le fond du contrôle.
        tabPanel.SetBinding(
            Controls.Panel.BackgroundProperty,
            new WPF.Data.Binding(nameof(TabBackground)) { RelativeSource = templatedParent });

        // La zone de contenu : un Border (la "carte" sous les onglets,
        // c'est elle qui porte le néon) + le ContentPresenter que le
        // TabControl de base cherche par son nom pour y afficher le
        // contenu de l'onglet sélectionné.
        FrameworkElementFactory contentBorder = new(typeof(Controls.Border));
        contentBorder.Name = "contentBorder";
        contentBorder.SetBinding(
            Controls.Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(ContentBackground)) { RelativeSource = templatedParent });
        contentBorder.SetBinding(
            Controls.Border.BorderBrushProperty,
            new WPF.Data.Binding(nameof(ContentBorderBrush)) { RelativeSource = templatedParent });
        contentBorder.SetValue(Controls.Border.BorderThicknessProperty, new Thickness(1));
        // Les coins du contenu reprennent ceux des onglets (même rayon) :
        // une carte carrée sous des onglets arrondis (ou l'inverse)
        // aurait l'air d'un oubli.
        contentBorder.SetBinding(
            Controls.Border.CornerRadiusProperty,
            new WPF.Data.Binding(nameof(TabCornerRadius)) { RelativeSource = templatedParent });

        FrameworkElementFactory contentHost = new(typeof(Controls.ContentPresenter));
        contentHost.Name = "PART_SelectedContentHost";
        // ContentSource = "SelectedContent" : le presenter affiche le
        // contenu de l'onglet sélectionné (et son template, s'il y en
        // a un). C'est le nom PART_SelectedContentHost qui compte : le
        // TabControl de base le cherche dans le template (ne pas
        // renommer). Le contenu est décalé de Padding des bords.
        contentHost.SetValue(Controls.ContentPresenter.ContentSourceProperty, "SelectedContent");
        contentHost.SetBinding(
            FrameworkElement.MarginProperty,
            new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });

        contentBorder.AppendChild(contentHost);
        dock.AppendChild(tabPanel);
        dock.AppendChild(contentBorder);

        // Grille racine (v38) : le DockPanel seul ne peut pas porter
        // la pastille badge en surimpression (un enfant ajouté au
        // DockPanel serait docké ; LastChildFill le mettrait en
        // remplissage). La grille laisse la pastille se poser sur
        // le coin du contrôle entier, par-dessus les onglets et le
        // contenu (ajoutée en dernier, donc au-dessus en Z).
        FrameworkElementFactory rootGrid = new(typeof(Controls.Grid));
        rootGrid.Name = "rootGrid";
        rootGrid.AppendChild(dock);

        Controls.ControlTemplate template = new(typeof(TabControlCustom));
        template.VisualTree = rootGrid;

        return template;
    }

    #endregion

    #region Helpers

    // Convertit un double (espacement) en Thickness uniforme, divisé
    // par 2 de chaque côté : TabSpacing = 4 donne une Marge de 2 px
    // autour de chaque onglet, donc 4 px de jour entre deux onglets.
    // (Il n'existe pas de converter double -> Thickness uniforme dans
    // le fichier : DoubleToLeftMarginConverter / DoubleToRightMargin-
    // Converter ne font qu'un seul côté.)
    // Convertit TabSpacing (le jour entre deux onglets) en Marge, selon
    // le sens dans lequel les onglets se rangent :
    //   - Top / Bottom (onglets en ligne) : TabSpacing / 2 à gauche et
    //     à droite, RIEN en haut ni en bas (une marge verticale
    //     décollerait l'onglet de la zone de contenu) ;
    //   - Left / Right (onglets empilés) : TabSpacing / 2 en haut et en
    //     bas, RIEN à gauche ni à droite (une marge horizontale laissait
    //     un vide entre l'onglet et sa page, et aucun jour entre les
    //     onglets).
    // La marge est posée sur le tabBorder (dans le template), donc elle
    // fait partie de la taille souhaitée de l'onglet : la TabPanel
    // réserve toute la place dans les deux sens.
    // Entrées : [0] TabSpacing (double), [1] TabPosition.
    private class TabSpacingMarginConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            double d = values.Length > 0 && values[0] is double v ? v : 0;
            TabPosition pos = values.Length > 1 && values[1] is TabPosition tp ? tp : TabPosition.Top;
            double m = d / 2;
            return pos is TabPosition.Left or TabPosition.Right
                ? new Thickness(0, m, 0, m)
                : new Thickness(m, 0, m, 0);
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    // Épaisseur de bordure de l'onglet SÉLECTIONNÉ : comme la bordure
    // normale (1 px, ou celle posée sur le TabItem), mais SANS bordure
    // côté contenu — c'est elle qui séparait l'onglet de sa page et
    // l'empêchait d'avoir l'air incrusté dedans. L'onglet sélectionné
    // et sa page ne font plus qu'une seule surface.
    // Entrées : [0] TabPosition, [1] BorderThickness (du TabItem).
    private class TabSelectedBorderThicknessConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            TabPosition pos = values.Length > 0 && values[0] is TabPosition tp ? tp : TabPosition.Top;
            Thickness t = values.Length > 1 && values[1] is Thickness th ? th : new Thickness(1);
            return pos switch
            {
                TabPosition.Top => new Thickness(t.Left, t.Top, t.Right, 0),
                TabPosition.Bottom => new Thickness(t.Left, 0, t.Right, t.Bottom),
                TabPosition.Left => new Thickness(t.Left, t.Top, 0, t.Bottom),
                TabPosition.Right => new Thickness(0, t.Top, t.Right, t.Bottom),
                _ => t
            };
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    // Marge de l'onglet SÉLECTIONNÉ : il chevauche la zone de contenu
    // de 1 px côté contenu, pour recouvrir la bordure du haut de la
    // zone de contenu et fusionner avec sa page (sans ce chevauchement,
    // la bordure du contenu resterait visible sous l'onglet et la
    // jonction aurait l'air coupée). Les autres côtés restent à 0
    // (l'espacement entre onglets est sur le tabBorder, pas ici).
    private class TabSelectedMarginConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            TabPosition pos = value is TabPosition tp ? tp : TabPosition.Top;
            return pos switch
            {
                TabPosition.Top => new Thickness(0, 0, 0, -1),
                TabPosition.Bottom => new Thickness(0, -1, 0, 0),
                TabPosition.Left => new Thickness(0, 0, -1, 0),
                TabPosition.Right => new Thickness(-1, 0, 0, 0),
                _ => new Thickness(0)
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    // Coins arrondis de l'onglet, avec les coins côté contenu mis à 0.
    // Un onglet aux 4 coins arrondis laisse une encoche sombre à chaque
    // coin côté contenu (le coin remonte en arrondi au lieu de se poser
    // à plat sur la zone de contenu) — l'onglet a l'air d'une pilule
    // flottante. Les coins extérieurs gardent le rayon (TabCornerRadius),
    // les coins côté contenu sont carrés : le bord de l'onglet devient
    // une ligne droite qui se pose à plat sur le contenu.
    // Entrées : [0] TabCornerRadius (CornerRadius), [1] TabPosition.
    private class TabCornerRadiusConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            CornerRadius r = values.Length > 0 && values[0] is CornerRadius cr ? cr : new CornerRadius(0);
            TabPosition pos = values.Length > 1 && values[1] is TabPosition tp ? tp : TabPosition.Top;
            return pos switch
            {
                TabPosition.Top => new CornerRadius(r.TopLeft, r.TopRight, 0, 0),
                TabPosition.Bottom => new CornerRadius(0, 0, r.BottomRight, r.BottomLeft),
                TabPosition.Left => new CornerRadius(r.TopLeft, 0, 0, r.BottomLeft),
                TabPosition.Right => new CornerRadius(0, r.TopRight, r.BottomRight, 0),
                _ => r
            };
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    // Binding vers une propriété du TabControlCustom qui contient
    // l'onglet. (Dans le template d'un onglet, TemplatedParent = l'onglet
    // lui-même, pas le contrôle : il faut remonter d'un cran avec
    // FindAncestor.) Même helper que ListBoxCustom.
    private static WPF.Data.Binding AncestorBinding(string path)
    {
        return new WPF.Data.Binding(path)
        {
            RelativeSource = new WPF.Data.RelativeSource(
                WPF.Data.RelativeSourceMode.FindAncestor, typeof(TabControlCustom), 1)
        };
    }

    #endregion

    #region Style des onglets (TabItem)

    private static Style BuildTabItemStyle()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        Style style = new(typeof(Controls.TabItem));
        // Couleurs "non sélectionné" par défaut (les triggers ci-dessous
        // les remplacent au survol / à la sélection) : fond gris sombre,
        // texte blanc, bordure TabBorderBrush.
        style.Setters.Add(new Setter(Controls.TabItem.BackgroundProperty,
            AncestorBinding(nameof(UnselectedTabBackground))));
        style.Setters.Add(new Setter(Controls.TabItem.ForegroundProperty,
            AncestorBinding(nameof(UnselectedTabForeground))));
        style.Setters.Add(new Setter(Controls.TabItem.BorderBrushProperty,
            AncestorBinding(nameof(TabBorderBrush))));
        style.Setters.Add(new Setter(Controls.TabItem.BorderThicknessProperty,
            new Thickness(1)));
        // PAS de marge sur le TabItem lui-même : la TabPanel ne tient
        // pas bien compte de la Margin des onglets quand elle les range
        // (l'onglet reçoit un emplacement trop étroit et son fond est
        // rogné à droite, bordure comprise). La marge est posée sur le
        // tabBorder, dans le template (voir plus bas) : elle fait alors
        // partie de la taille souhaitée de l'onglet, la TabPanel réserve
        // toute la place, et l'onglet s'affiche entier.
        style.Setters.Add(new Setter(Controls.TabItem.PaddingProperty,
            AncestorBinding(nameof(TabPadding))));
        style.Setters.Add(new Setter(Controls.TabItem.FontSizeProperty,
            AncestorBinding(nameof(TabFontSize))));
        style.Setters.Add(new Setter(Controls.TabItem.FontWeightProperty,
            AncestorBinding(nameof(TabFontWeight))));
        style.Setters.Add(new Setter(Controls.TabItem.HorizontalContentAlignmentProperty,
            WPF.HorizontalAlignment.Center));
        style.Setters.Add(new Setter(Controls.TabItem.VerticalContentAlignmentProperty,
            WPF.VerticalAlignment.Center));

        // Template d'un onglet : un Border (le fond de l'onglet) +
        // un ContentPresenter qui affiche le Header — le TITRE de
        // l'onglet, pas le contenu de la page : le contenu, c'est
        // PART_SelectedContentHost qui l'affiche (voir BuildTemplate).
        // HeaderTemplate est bindé aussi, sinon un HeaderTemplate défini
        // sur le TabItem serait ignoré.
        Controls.ControlTemplate itemTemplate = new(typeof(Controls.TabItem));

        FrameworkElementFactory tabBorder = new(typeof(Controls.Border));
        tabBorder.Name = "tabBorder";
        tabBorder.SetBinding(
            Controls.Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
        tabBorder.SetBinding(
            Controls.Border.BorderBrushProperty,
            new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
        tabBorder.SetBinding(
            Controls.Border.BorderThicknessProperty,
            new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });
        // Marge autour de l'onglet : TabSpacing / 2 de chaque côté dans
        // le sens de la barre (TabSpacingMarginConverter : gauche /
        // droite en Top / Bottom, haut / bas en Left / Right) — donc
        // TabSpacing de jour entre deux onglets (4 px par défaut).
        // Posée ICI, sur le tabBorder (pas sur le TabItem) : elle fait
        // partie de la taille souhaitée de l'onglet, donc la TabPanel
        // réserve toute la place et le fond de l'onglet n'est plus
        // rogné à droite.
        MultiBinding spacingBinding = new() { Converter = new TabSpacingMarginConverter() };
        spacingBinding.Bindings.Add(AncestorBinding(nameof(TabSpacing)));
        spacingBinding.Bindings.Add(AncestorBinding(nameof(TabPosition)));
        tabBorder.SetBinding(FrameworkElement.MarginProperty, spacingBinding);
        // Coins de l'onglet : les coins côté contenu sont carrés
        // (TabCornerRadiusConverter), pour que l'onglet se pose à plat
        // sur la zone de contenu sans encoche aux coins.
        MultiBinding tabCornerBinding = new() { Converter = new TabCornerRadiusConverter() };
        tabCornerBinding.Bindings.Add(AncestorBinding(nameof(TabCornerRadius)));
        tabCornerBinding.Bindings.Add(AncestorBinding(nameof(TabPosition)));
        tabBorder.SetBinding(Controls.Border.CornerRadiusProperty, tabCornerBinding);
        // Hauteur minimale des onglets : 32 px par défaut (TabHeight).
        // Sans ça, un onglet pouvait être coupé (trop court / texte
        // serré) : la hauteur est maintenant explicite et suffisante.
        tabBorder.SetBinding(
            FrameworkElement.MinHeightProperty,
            AncestorBinding(nameof(TabHeight)));
        tabBorder.SetBinding(
            Controls.Border.PaddingProperty,
            new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });

        FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
        presenter.SetBinding(
            Controls.ContentPresenter.ContentProperty,
            new WPF.Data.Binding("Header") { RelativeSource = templatedParent });
        presenter.SetBinding(
            Controls.ContentPresenter.ContentTemplateProperty,
            new WPF.Data.Binding("HeaderTemplate") { RelativeSource = templatedParent });
        presenter.SetBinding(
            Controls.ContentPresenter.ContentTemplateSelectorProperty,
            new WPF.Data.Binding("HeaderTemplateSelector") { RelativeSource = templatedParent });
        presenter.SetBinding(
            Controls.ContentPresenter.HorizontalAlignmentProperty,
            new WPF.Data.Binding(nameof(HorizontalContentAlignment)) { RelativeSource = templatedParent });
        presenter.SetValue(
            Controls.ContentPresenter.VerticalAlignmentProperty,
            VerticalAlignment.Center);

        tabBorder.AppendChild(presenter);
        itemTemplate.VisualTree = tabBorder;

        // Survolé (non sélectionné) : fond un peu plus clair (#FF404040).
        // Le texte reste blanc : blanc sur #FF404040 reste lisible, pas
        // besoin de le changer (contrairement à ListBoxCustom où le
        // survol est clair et le texte doit devenir noir).
        Trigger hoverTrigger = new()
        {
            Property = UIElement.IsMouseOverProperty,
            Value = true
        };
        hoverTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "tabBorder",
            Value = new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FF404040"))
        });
        itemTemplate.Triggers.Add(hoverTrigger);

        // Sélectionné : fond + texte pilotés par les propriétés du
        // TabControlCustom. Ajouté APRÈS le survol : la sélection gagne
        // sur le survol (même leçon que ListBoxCustom v16 — sinon un
        // onglet choisi survolé reprendrait la couleur de survol).
        // Sans TargetName, le setter de Foreground s'applique à l'onglet
        // lui-même (TabItem) et le titre hérite de sa couleur, sauf
        // s'il définit la sienne.
        Trigger selectedTrigger = new()
        {
            Property = Controls.TabItem.IsSelectedProperty,
            Value = true
        };
        selectedTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "tabBorder",
            Value = AncestorBinding(nameof(SelectedTabBackground))
        });
        // Bordure de l'onglet sélectionné : SelectedTabBorderBrush si
        // elle est définie, sinon TabBorderBrush (FirstNonNullBrush-
        // Converter : premier Brush non nul) — même pattern que le
        // trigger de focus du DatePicker.
        MultiBinding selectedBorderBinding = new() { Converter = new FirstNonNullBrushConverter() };
        selectedBorderBinding.Bindings.Add(AncestorBinding(nameof(SelectedTabBorderBrush)));
        selectedBorderBinding.Bindings.Add(AncestorBinding(nameof(TabBorderBrush)));
        selectedTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BorderBrushProperty,
            TargetName = "tabBorder",
            Value = selectedBorderBinding
        });
        selectedTrigger.Setters.Add(new Setter
        {
            Property = Controls.Control.ForegroundProperty,
            Value = AncestorBinding(nameof(SelectedTabForeground))
        });
        // Onglet sélectionné incrusté dans sa page : plus de bordure
        // côté contenu (TabSelectedBorderThicknessConverter) et un
        // chevauchement de 1 px par-dessus la bordure du contenu
        // (TabSelectedMarginConverter, posé sur le TabItem lui-même) :
        // l'onglet recouvre la bordure du haut de sa page et ne fait
        // plus qu'une seule surface avec elle. Sans TargetName, le
        // setter de Marge s'applique à l'onglet (TabItem) lui-même.
        MultiBinding selectedThicknessBinding = new() { Converter = new TabSelectedBorderThicknessConverter() };
        selectedThicknessBinding.Bindings.Add(AncestorBinding(nameof(TabPosition)));
        selectedThicknessBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderThickness))
        {
            RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
        });
        selectedTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BorderThicknessProperty,
            TargetName = "tabBorder",
            Value = selectedThicknessBinding
        });
        WPF.Data.Binding selectedMarginBinding = AncestorBinding(nameof(TabPosition));
        selectedMarginBinding.Converter = new TabSelectedMarginConverter();
        selectedTrigger.Setters.Add(new Setter
        {
            Property = FrameworkElement.MarginProperty,
            Value = selectedMarginBinding
        });
        itemTemplate.Triggers.Add(selectedTrigger);

        style.Setters.Add(new Setter(Controls.Control.TemplateProperty, itemTemplate));

        return style;
    }

    #endregion
}
