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
//    (TabCornerRadius, ou CornerRadius si elle est posée — v58),
//    haut de 32 px minimum (TabHeight) pour ne pas
//    être coupé, avec TabSpacing / 2 de marge autour (4 px de jour
//    entre deux onglets par défaut). Le fond de la barre d'onglets,
//    c'est TabBackground (transparent par défaut, v58 : la barre ne
//    peint rien tant que TabBackground n'est pas posée).
//
// 5) ZONE DE CONTENU :
//    C'est une Grille avec deux enfants superposés : un Border vide
//    ("contentBorder") derrière, et un ContentPresenter nommé
//    PART_SelectedContentHost devant — c'est le nom que le TabControl
//    de base cherche pour y afficher le contenu de l'onglet sélectionné
//    (ne pas renommer). Avant la v53, le presenter était ENFANT du
//    Border, donc le néon floutait le texte du contenu (audit RA8.1).
//    Le fond du Border = ContentBackground (blanc), sa bordure
//    = ContentBorderBrush, sinon BorderBrush du contrôle (v58,
//    standard WPF ; épaisseur = BorderThickness), ses coins
//    reprennent TabCornerRadius (ou CornerRadius — v58) (même
//    rayon que les onglets, pour rester cohérent). Le contenu est décalé
//    de Padding (12 par défaut) des bords : change Padding en XAML pour
//    ajuster la marge intérieure.
//
// 6) NÉON :
//    Comme CardCustom : la lueur est appliquée sur le Border de la zone
//    de contenu ("contentBorder"), PAS sur le contrôle entier — sinon le
//    texte des onglets et du contenu deviendrait flou (ClearType
//    désactivé). Le presenter est frère du Border, hors de l'arbre de
//    l'effet, donc le contenu reste net. Neon="True" + NeonColor +
//    NeonRadius (20 par défaut).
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
public class TabControlCustom : Controls.TabControl
{
    #region Dependency Properties

    /// <summary>
    /// Coins arrondis des boutons d'onglet (et de la zone de contenu,
    /// qui reprend le même rayon). 0 = rectangles vifs. Si
    /// CornerRadius (v58) est posée, c'est elle qui pilote.
    /// </summary>
    public static readonly DependencyProperty TabCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(TabCornerRadius),
            typeof(CornerRadius),
            typeof(TabControlCustom),
            new PropertyMetadata(new CornerRadius(8), null, CoerceCornerRadius));

    /// <summary>
    /// Coins arrondis du contrôle entier (nouveau v58) : pilote les
    /// onglets ET la zone de contenu d'un coup, comme le
    /// CornerRadius des autres contrôles. Null par défaut (RA5.1,
    /// défaut neutre) = TabCornerRadius pilote, comportement
    /// d'avant la v58 inchangé. Posée, elle PRIME sur
    /// TabCornerRadius (même précédent que
    /// DividerCustom.LinePattern sur LineStyle). La règle 12.9
    /// reste entière : les coins côté contenu restent carrés et
    /// l'onglet sélectionné chevauche toujours de 1 px — le rayon
    /// ne s'applique qu'aux coins extérieurs.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius?),
            typeof(TabControlCustom),
            new PropertyMetadata(null, null, CoerceCornerRadius));

    /// <summary>
    /// Fond de l'onglet sélectionné. Défaut : cyan #FF00D1FF.
    /// </summary>
    public static readonly DependencyProperty SelectedTabBackgroundProperty =
        DependencyProperty.Register(
            nameof(SelectedTabBackground),
            typeof(Brush),
            typeof(TabControlCustom),
            new PropertyMetadata(PinceauHelper.Gele(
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
            new PropertyMetadata(PinceauHelper.Gele(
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
            new PropertyMetadata(PinceauHelper.Gele(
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
    /// Null (défaut, v53) = Background du contrôle (blanc par défaut) :
    /// la barre d'onglets et le contenu partagent un seul fond (V6 —
    /// avant, ContentBackground valait blanc et le DockPanel peignait
    /// Background derrière : deux fonds superposés). Pose une couleur
    /// pour une zone de contenu distincte de la barre.
    /// </summary>
    public static readonly DependencyProperty ContentBackgroundProperty =
        DependencyProperty.Register(
            nameof(ContentBackground),
            typeof(Brush),
            typeof(TabControlCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Couleur de la bordure de la zone de contenu. Null par défaut
    /// (v58, audit Bordure) = BorderBrush du contrôle, comme le
    /// TabControl WPF standard dont BorderBrush encadre le
    /// contenu. Le contrôle pose BorderBrush = #FF404040 et
    /// BorderThickness = 1 par défaut (SetCurrentValue, RA5.3 :
    /// un Style ou du XAML reprend le dessus) : le visuel par
    /// défaut est donc inchangé, mais BorderBrush /
    /// BorderThickness posées sur le contrôle ont maintenant
    /// l'effet standard. Pose ContentBorderBrush pour une bordure
    /// de contenu distincte de BorderBrush (elle prime).
    /// </summary>
    public static readonly DependencyProperty ContentBorderBrushProperty =
        DependencyProperty.Register(
            nameof(ContentBorderBrush),
            typeof(Brush),
            typeof(TabControlCustom),
            new PropertyMetadata(null));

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
    /// TRANSPARENT (v58, demande explicite de Samuel : « le tab
    /// background devrait être par défaut invisible ») : la barre
    /// ne peint rien, ce qui est derrière le contrôle se voit
    /// autour des onglets. Avant la v58, la barre retombait sur
    /// Background (blanc) et peignait un rectangle blanc derrière
    /// les onglets. La zone de contenu, elle, garde son fond
    /// (ContentBackground, sinon Background blanc). Pose une
    /// couleur pour une barre visible (ex. : "LightBlue").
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

    #endregion

    #region Propriétés

    public CornerRadius TabCornerRadius
    {
        get => (CornerRadius)GetValue(TabCornerRadiusProperty);
        set => SetValue(TabCornerRadiusProperty, value);
    }

    /// <summary>
    /// Coins du contrôle entier (onglets + contenu). Null (défaut)
    /// = TabCornerRadius pilote. Voir la DP.
    /// </summary>
    public CornerRadius? CornerRadius
    {
        get => (CornerRadius?)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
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
        // Bordure de la zone de contenu (v58, audit Bordure) : le
        // TabControl WPF standard encadre son contenu avec
        // BorderBrush / BorderThickness du contrôle. Posées en
        // SetCurrentValue (RA5.3) : un Style ou un attribut XAML
        // reprend le dessus normalement, et ContentBorderBrush
        // (null par défaut) prime quand elle est posée. Valeurs
        // = l'ancien visuel par défaut (#FF404040, 1 px).
        SetCurrentValue(BorderBrushProperty, PinceauHelper.Gele(
            (Color)ColorConverter.ConvertFromString("#FF404040")));
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));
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
    // + texte flou). Même pattern que CardCustom. Depuis la v53
    // (audit RA8.1), le ContentPresenter est FRÈRE du Border, pas
    // son enfant : en v52 il était dedans, donc tout le texte de
    // l'onglet sélectionné passait dans l'arbre de l'effet.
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
        // Pas de fond ici (v53, V6) : le DockPanel peignait Background
        // sur TOUT le contrôle (barre + contenu), et la zone de contenu
        // repeignait ContentBackground par-dessus — deux fonds superposés,
        // ça donnait l'impression d'un double background. Un seul fond
        // visible maintenant : Background (voir la barre et le contenu
        // ci-dessous, qui y retombent tous les deux par défaut).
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
        // Fond de la barre d'onglets : TabBackground telle quelle.
        // Null (défaut) = transparent, la barre ne peint rien (v58,
        // demande de Samuel — avant, elle retombait sur Background
        // blanc et peignait un rectangle derrière les onglets).
        tabPanel.SetBinding(
            Controls.Panel.BackgroundProperty,
            new WPF.Data.Binding(nameof(TabBackground)) { RelativeSource = templatedParent });

        // La zone de contenu : un Border vide (la "carte" sous les
        // onglets, c'est elle qui porte le néon) + le ContentPresenter
        // que le TabControl de base cherche par son nom pour y afficher
        // le contenu de l'onglet sélectionné. Les deux sont frères
        // dans une Grille (v53, audit RA8.1) : le presenter ne doit
        // pas être enfant du Border, sinon le néon floute son texte.
        FrameworkElementFactory contentBorder = new(typeof(Controls.Border));
        contentBorder.Name = "contentBorder";
        // Fond de la zone de contenu : ContentBackground si elle est
        // posée, sinon Background du contrôle (v53, V6 : un seul fond
        // visible par défaut — la barre et le contenu partagent
        // Background, sauf si on les distingue explicitement).
        MultiBinding contentBackgroundBinding = new() { Converter = new FirstNonNullBrushConverter() };
        contentBackgroundBinding.Bindings.Add(new WPF.Data.Binding(nameof(ContentBackground)) { RelativeSource = templatedParent });
        contentBackgroundBinding.Bindings.Add(new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
        contentBorder.SetBinding(
            Controls.Border.BackgroundProperty,
            contentBackgroundBinding);
        // Bordure du contenu (v58, audit Bordure) : ContentBorderBrush
        // si elle est posée, sinon BorderBrush du contrôle (le
        // standard WPF) ; épaisseur = BorderThickness du contrôle
        // (1 par défaut, posée dans le constructeur). Avant, la
        // bordure ignorait BorderBrush / BorderThickness du
        // contrôle (épaisseur codée en dur à 1).
        MultiBinding contentBorderBinding = new() { Converter = new FirstNonNullBrushConverter() };
        contentBorderBinding.Bindings.Add(new WPF.Data.Binding(nameof(ContentBorderBrush)) { RelativeSource = templatedParent });
        contentBorderBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
        contentBorder.SetBinding(
            Controls.Border.BorderBrushProperty,
            contentBorderBinding);
        contentBorder.SetBinding(
            Controls.Border.BorderThicknessProperty,
            new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });
        // Les coins du contenu : carrés côté onglets (v45, pour
        // que la zone se pose à plat contre la barre), arrondis
        // côté extérieur (TabCornerRadius). Avant, les 4 coins
        // étaient arrondis : la carte flottait, détachée des onglets.
        MultiBinding contentCornerBinding = new() { Converter = new TabContentCornerRadiusConverter() };
        contentCornerBinding.Bindings.Add(
            new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });
        contentCornerBinding.Bindings.Add(
            new WPF.Data.Binding(nameof(TabCornerRadius)) { RelativeSource = templatedParent });
        contentCornerBinding.Bindings.Add(
            new WPF.Data.Binding(nameof(TabPosition)) { RelativeSource = templatedParent });
        contentBorder.SetBinding(
            Controls.Border.CornerRadiusProperty, contentCornerBinding);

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

        // Le Border (avec la lueur) DERRIÈRE, le contenu DEVANT : deux
        // enfants de la Grille, pas un parent et son enfant — sinon
        // l'effet du fond floute le contenu (voir la région Néon).
        // La Grille remplit le reste du DockPanel (LastChildFill) ;
        // le Border s'étire dedans, le presenter garde sa marge =
        // Padding : même géométrie qu'avant. Même patron que
        // ToastCustom / PaginationCustom.
        FrameworkElementFactory contentGrid = new(typeof(Controls.Grid));
        contentGrid.AppendChild(contentBorder);
        contentGrid.AppendChild(contentHost);
        dock.AppendChild(tabPanel);
        dock.AppendChild(contentGrid);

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

    // Rayon effectif (v58) : CornerRadius (général, nullable)
    // prime sur TabCornerRadius quand il est posé. Entrées des
    // deux convertisseurs de coins : [0] CornerRadius,
    // [1] TabCornerRadius, [2] TabPosition.
    // Garde géométrique des rayons (v58, W8 — même garde que
    // ScrollViewerCustom.CoerceCornerRadius, RA5.8) : chaque coin
    // non fini ou négatif devient 0, pour que la Border ne
    // reçoive jamais un rayon illisible (NaN = géométrie NaN).
    private static object CoerceCornerRadius(DependencyObject d, object baseValue)
    {
        if (baseValue is not CornerRadius r) return baseValue;
        return new CornerRadius(
            RayonSur(r.TopLeft), RayonSur(r.TopRight),
            RayonSur(r.BottomRight), RayonSur(r.BottomLeft));
    }

    private static double RayonSur(double rayon)
    {
        return double.IsFinite(rayon) ? Math.Max(0, rayon) : 0;
    }

    private static CornerRadius RayonEffectif(object[] values)
    {
        if (values.Length > 0 && values[0] is CornerRadius general) return general;
        if (values.Length > 1 && values[1] is CornerRadius fin) return fin;
        return new CornerRadius(0);
    }

    // Coins arrondis de l'onglet, avec les coins côté contenu mis à 0.
    // Un onglet aux 4 coins arrondis laisse une encoche sombre à chaque
    // coin côté contenu (le coin remonte en arrondi au lieu de se poser
    // à plat sur la zone de contenu) — l'onglet a l'air d'une pilule
    // flottante. Les coins extérieurs gardent le rayon (TabCornerRadius),
    // les coins côté contenu sont carrés : le bord de l'onglet devient
    // une ligne droite qui se pose à plat sur le contenu.
    // Entrées : [0] CornerRadius (CornerRadius?, v58 : prime si
    // posée), [1] TabCornerRadius (CornerRadius), [2] TabPosition.
    private class TabCornerRadiusConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            CornerRadius r = RayonEffectif(values);
            TabPosition pos = values.Length > 2 && values[2] is TabPosition tp ? tp : TabPosition.Top;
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


    // Coins arrondis de la ZONE DE CONTENU, avec les coins côté
    // onglets mis à 0 (v45). C'est l'inverse de
    // TabCornerRadiusConverter (qui met les coins des ONGLETS à 0
    // côté contenu) : ici, c'est la zone de contenu qui se pose à
    // plat contre la barre d'onglets. Avant, ses 4 coins étaient
    // arrondis (TabCornerRadius partout) : la carte avait l'air
    // d'une carte flottante détachée des onglets, et en Left/Right
    // le coin arrondi faisait une encoche qui donnait l'impression
    // que le contenu recouvrait les onglets. Les coins extérieurs
    // gardent le rayon (TabCornerRadius).
    // Entrées : [0] CornerRadius (CornerRadius?, v58 : prime si
    // posée), [1] TabCornerRadius (CornerRadius), [2] TabPosition.
    private class TabContentCornerRadiusConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            CornerRadius r = RayonEffectif(values);
            TabPosition pos = values.Length > 2 && values[2] is TabPosition tp ? tp : TabPosition.Top;
            return pos switch
            {
                TabPosition.Top => new CornerRadius(0, 0, r.BottomRight, r.BottomLeft),
                TabPosition.Bottom => new CornerRadius(r.TopLeft, r.TopRight, 0, 0),
                TabPosition.Left => new CornerRadius(0, r.TopRight, r.BottomRight, 0),
                TabPosition.Right => new CornerRadius(r.TopLeft, 0, 0, r.BottomLeft),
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
        tabCornerBinding.Bindings.Add(AncestorBinding(nameof(CornerRadius)));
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
            Value = PinceauHelper.Gele(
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
