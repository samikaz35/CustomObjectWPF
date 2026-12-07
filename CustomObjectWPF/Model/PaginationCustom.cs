// CustomObjectWPF — PaginationCustom

using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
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
/// Navigation de pages : numéros + Précédent / Suivant (+ Premier /
/// Dernier en option). Pour naviguer dans une longue liste (ex. : 87
/// documents sur 10 pages) sans recharger toute la liste — des boutons
/// de pages clairs valent mieux qu'un scroll infini.
///
/// Classe de base (RA4.1) : Control. WPF n'a pas de contrôle de
/// pagination (pas de Pager, pas de PageSelector) : rien d'hérité ne
/// fait le travail, donc on part de Control et on construit les
/// boutons en code (comme RatingCustom construit ses étoiles).
/// Le clavier (flèches, Début, Fin) est géré ici : la base Control
/// ne touche pas aux flèches, donc pas de double déplacement (RA4.3).
/// Les boutons de page sont des vrais Button WPF (focus, Tab, clic),
/// avec un petit template qui reprend le CornerRadius du contrôle.
///
/// NOTE — pas de Watermark (RA4.5.a) : il n'y a pas de texte à saisir,
/// un texte d'aide n'aurait aucun sens ici. Pas de HoverBackground /
/// PressedBackground non plus (volontaire) : les boutons de page
/// n'ont pas de couleur de survol / de clic — la page sélectionnée
/// (cyan + texte noir) est déjà le retour visuel, un survol coloré
/// en plus brouillerait la lecture. Pas de FocusedBorderBrush :
/// ce n'est pas un champ de saisie. Le Néon, lui, est présent :
/// la lueur entoure toute la barre de pages (appliquée sur le
/// Border interne VIDE, frère des boutons, pas sur le contrôle
/// entier, RA8.1 / RA8.2 — en v52 les boutons étaient enfants du
/// Border, donc l'effet floutait les numéros ; depuis la v53,
/// le Border est une couche vide derrière, les boutons sont
/// devant, hors de l'arbre de l'effet, comme ToastCustom).
/// Le Badge, lui, est présent (contrat v38, comme le Néon) :
/// BadgeText / BadgePosition / BadgeBackground / BadgeForeground,
/// rendus par BadgeHelper (Common.cs) sur la grille racine — une
/// pastille « 3 » sur la barre de pages, par exemple.
///
/// Les « … » : quand il y a trop de pages pour MaxVisiblePages, on
/// montre la première et la dernière page, une fenêtre de numéros
/// autour de la page courante, et des « … » entre les deux.
/// Ex. : TotalPages = 10, MaxVisiblePages = 5, CurrentPage = 5
/// donne 1 … 4 5 6 … 10. Les « … » sont des boutons désactivés
/// (on ne clique pas dessus), juste un marqueur visuel.
///
/// TotalPages = 0 : aucune page n'existe, donc aucun bouton n'est
/// affiché (même pas Précédent / Suivant). TotalPages = 1 : juste
/// le numéro « 1 » sélectionné, toute la navigation désactivée.
/// MaxVisiblePages est respecté tel quel (v54, lot G) : 0 = aucun
/// numéro (seuls les boutons de navigation), 1 = la page courante
/// seule, 2 = la page courante + une ancre (première ou dernière),
/// 3 et plus = première + fenêtre + dernière. Avant la v54, une
/// valeur sous 3 était ramenée à 3 : un minimum codé en dur qui
/// empêchait un usage légitime (une barre compacte à 1 numéro).
///
/// Utilisation de base (XAML) :
///   &lt;custom:PaginationCustom CurrentPage="1" TotalPages="10" /&gt;
///   &lt;custom:PaginationCustom CurrentPage="5" TotalPages="10" MaxVisiblePages="5" PageChanged="MaPagination_PageChanged" /&gt;
/// En code : maPagination.CurrentPage = 3; int page = maPagination.CurrentPage;
/// </summary>
/// <summary>
/// Pagination (numéros de page + navigation « ‹ › »). Les
/// boutons sont générés en code dans PART_ButtonsPanel
/// (RebuildButtons : leur nombre dépend de TotalPages et
/// MaxVisiblePages) — patron panneau hôte, comme le
/// RichTextBox du lot 1. Le sous-template d'un bouton de page
/// reste construit en code (PageButtonTemplate, partagé) :
/// les boutons n'existent pas dans le template du contrôle.
/// Template en XAML (Model/PaginationCustom.xaml, fusionné
/// par Themes/Generic.xaml, v59) : les parties nommées
/// PART_... sont le contrat du template (voir [TemplatePart]
/// ci-dessous).
/// </summary>
[TemplatePart(Name = "PART_RootGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_GlowBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_ButtonsPanel", Type = typeof(StackPanel))]
public class PaginationCustom : Control
{

    // v59 : le template vit en XAML (Model/PaginationCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur PaginationCustom pour que WPF trouve le style par
    // défaut dans le dictionnaire générique de la librairie.
    static PaginationCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(PaginationCustom),
            new FrameworkPropertyMetadata(typeof(PaginationCustom)));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(PaginationCustom));
    }
    #region Dependency Properties

    /// <summary>
    /// La page actuelle (1 = première page). Bindable dans les deux
    /// sens : on récupère la page ET on met la nôtre. Bornée entre
    /// 1 et TotalPages (une valeur hors bornes est ramenée dedans ;
    /// TotalPages = 0 : CurrentPage reste à 1, sans bouton affiché).
    /// Le changement lève l'événement PageChanged (ancien / nouveau).
    /// </summary>
    public static readonly DependencyProperty CurrentPageProperty =
        DependencyProperty.Register(
            nameof(CurrentPage),
            typeof(int),
            typeof(PaginationCustom),
            new FrameworkPropertyMetadata(
                1,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnCurrentPageChanged,
                CoerceCurrentPage));

    private static void OnCurrentPageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PaginationCustom control)
        {
            control.OnCurrentPageChangedInternal((int)e.OldValue, (int)e.NewValue);
        }
    }

    /// <summary>
    /// Le nombre total de pages. Défaut : 10. Minimum 0 (0 = aucune
    /// page, rien n'est affiché). Si TotalPages descend sous
    /// CurrentPage, CurrentPage est bornée à TotalPages.
    /// </summary>
    public static readonly DependencyProperty TotalPagesProperty =
        DependencyProperty.Register(
            nameof(TotalPages),
            typeof(int),
            typeof(PaginationCustom),
            new PropertyMetadata(10, OnTotalPagesChanged, CoerceTotalPages));

    private static void OnTotalPagesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PaginationCustom control)
        {
            // Accessibilité (UIA, audit 2026-12-05) : le
            // Maximum RangeValue effectif est
            // max(1, TotalPages) (à TotalPages = 0, la page
            // courante vaut 1 : [0,0] avec Value = 1
            // cassait l'invariant de plage) — borne
            // annoncée avant la re-coercition de la page,
            // nom par défaut annoncé une fois après.
            int anciennePage = control.CurrentPage;
            control.LeverEvenementBorneUia(
                RangeValuePatternIdentifiers.MaximumProperty,
                Math.Max(1, (int)e.OldValue), Math.Max(1, (int)e.NewValue));
            control._suspensionNomUia = true;
            try { control.OnTotalPagesChangedInternal(); }
            finally { control._suspensionNomUia = false; }
            control.LeverChangementNomTotalUia(anciennePage, (int)e.OldValue, (int)e.NewValue);
        }
    }

    /// <summary>
    /// Affiche les boutons Premier («) et Dernier (») (vrai par
    /// défaut). Faux : seuls les numéros (+ Précédent / Suivant si
    /// ShowPreviousNextButtons) sont affichés.
    /// </summary>
    public static readonly DependencyProperty ShowFirstLastButtonsProperty =
        DependencyProperty.Register(
            nameof(ShowFirstLastButtons),
            typeof(bool),
            typeof(PaginationCustom),
            new PropertyMetadata(true, OnDisplayChanged));

    /// <summary>
    /// Affiche les boutons Précédent («) et Suivant (») (vrai par
    /// défaut). Faux : seuls les numéros (+ Premier / Dernier si
    /// ShowFirstLastButtons) sont affichés.
    /// </summary>
    public static readonly DependencyProperty ShowPreviousNextButtonsProperty =
        DependencyProperty.Register(
            nameof(ShowPreviousNextButtons),
            typeof(bool),
            typeof(PaginationCustom),
            new PropertyMetadata(true, OnDisplayChanged));

    /// <summary>
    /// Le nombre de numéros de page affichés au maximum (les « … »
    /// ne comptent pas). Défaut : 5. Respecté tel quel (v54) :
    /// 0 = aucun numéro, 1 = page courante seule, 2 = page courante
    /// + une ancre, 3+ = première + fenêtre + dernière (voir le
    /// commentaire de classe). Ex. : 5 pages au total ou moins =
    /// tous les numéros, pas de « … ».
    /// </summary>
    public static readonly DependencyProperty MaxVisiblePagesProperty =
        DependencyProperty.Register(
            nameof(MaxVisiblePages),
            typeof(int),
            typeof(PaginationCustom),
            new PropertyMetadata(5, OnMaxVisiblePagesChanged, CoerceMaxVisiblePages));

    private static void OnMaxVisiblePagesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PaginationCustom control)
        {
            // Accessibilité (UIA, audit 2026-12-05) :
            // LargeChange RangeValue = MaxVisiblePages
            // (au moins 1) — annoncer le nouveau pas.
            control.LeverEvenementPasUia(Math.Max(1, (int)e.OldValue), Math.Max(1, (int)e.NewValue));
            control.OnMaxVisiblePagesChangedInternal();
        }
    }

    private static void OnDisplayChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PaginationCustom control) control.RebuildButtons();
    }

    /// <summary>
    /// Couleur de fond de la page sélectionnée. Défaut : null = cyan
    /// #FF00D1FF, via FirstNonNullBrushConverter (RA5.1 : le défaut
    /// reste null, la retombée vit dans la résolution, pas dans le
    /// DP — un Style peut donc toujours poser SelectedBackground).
    /// </summary>
    public static readonly DependencyProperty SelectedBackgroundProperty =
        DependencyProperty.Register(
            nameof(SelectedBackground),
            typeof(Brush),
            typeof(PaginationCustom),
            new PropertyMetadata(null, OnBrushChanged, FreezableHelper.CoercerPour(() => SelectedBackgroundProperty)));

    /// <summary>
    /// Couleur du texte de la page sélectionnée. Défaut : null = noir,
    /// via FirstNonNullBrushConverter (RA5.1).
    /// </summary>
    public static readonly DependencyProperty SelectedForegroundProperty =
        DependencyProperty.Register(
            nameof(SelectedForeground),
            typeof(Brush),
            typeof(PaginationCustom),
            new PropertyMetadata(null, OnBrushChanged, FreezableHelper.CoercerPour(() => SelectedForegroundProperty)));

    private static void OnBrushChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PaginationCustom control) control.RebuildButtons();
    }

    /// <summary>
    /// Largeur minimale des boutons de page, en px. Défaut : 32
    /// (la taille fixe d'avant — un bouton « 10 » reste à 32 px,
    /// un numéro à 3 chiffres s'élargit). NaN = 32, négatif = 0.
    /// </summary>
    public static readonly DependencyProperty PageButtonWidthProperty =
        DependencyProperty.Register(
            nameof(PageButtonWidth),
            typeof(double),
            typeof(PaginationCustom),
            new PropertyMetadata(32.0, OnDisplayChanged, CoercePageButtonWidth));

    /// <summary>
    /// Hauteur des boutons de page, en px. Défaut : 32 (la taille
    /// fixe d'avant). NaN ou zéro / négatif = 32.
    /// </summary>
    public static readonly DependencyProperty PageButtonHeightProperty =
        DependencyProperty.Register(
            nameof(PageButtonHeight),
            typeof(double),
            typeof(PaginationCustom),
            new PropertyMetadata(32.0, OnDisplayChanged, CoercePageButtonHeight));

    /// <summary>
    /// Couleur de fond des boutons de page non sélectionnés
    /// (numéros et navigation). Défaut : null = Background du
    /// contrôle (blanc par défaut, RA5.1). La page sélectionnée,
    /// elle, utilise SelectedBackground (déjà là, pas de doublon,
    /// RA4.1 — pas de SelectedButtonBackground en plus).
    /// </summary>
    public static readonly DependencyProperty PageButtonBackgroundProperty =
        DependencyProperty.Register(
            nameof(PageButtonBackground),
            typeof(Brush),
            typeof(PaginationCustom),
            new PropertyMetadata(null, OnBrushChanged, FreezableHelper.CoercerPour(() => PageButtonBackgroundProperty)));

    /// <summary>
    /// Couleur du texte des boutons de page non sélectionnés.
    /// Défaut : null = Foreground du contrôle (noir par défaut,
    /// RA5.1). La page sélectionnée utilise SelectedForeground.
    /// </summary>
    public static readonly DependencyProperty PageButtonForegroundProperty =
        DependencyProperty.Register(
            nameof(PageButtonForeground),
            typeof(Brush),
            typeof(PaginationCustom),
            new PropertyMetadata(null, OnBrushChanged, FreezableHelper.CoercerPour(() => PageButtonForegroundProperty)));

    /// <summary>
    /// Couleur de la bordure des boutons de page. Défaut : null =
    /// BorderBrush du contrôle (#FFABADB3 par défaut, RA5.1). Le
    /// bouton « … », lui, reste sans bordure (transparent, forcé
    /// dans CreateEllipsisButton).
    /// </summary>
    public static readonly DependencyProperty PageButtonBorderBrushProperty =
        DependencyProperty.Register(
            nameof(PageButtonBorderBrush),
            typeof(Brush),
            typeof(PaginationCustom),
            new PropertyMetadata(null, OnBrushChanged, FreezableHelper.CoercerPour(() => PageButtonBorderBrushProperty)));

    /// <summary>
    /// Coins arrondis des boutons de page (et du cadre de la barre).
    /// Défaut : 6 (comme ProgressBarCustom — des petits boutons de
    /// 32 px, un rayon de 15 comme ButtonCustom ferait des pilules).
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(PaginationCustom),
            new PropertyMetadata(new CornerRadius(6), null, CoerceCornerRadius));

    /// <summary>
    /// Espacement horizontal entre deux boutons, en px. Défaut : 4.
    /// (Pas d'espacement après le dernier bouton.)
    /// </summary>
    public static readonly DependencyProperty ButtonSpacingProperty =
        DependencyProperty.Register(
            nameof(ButtonSpacing),
            typeof(double),
            typeof(PaginationCustom),
            new PropertyMetadata(4.0, OnDisplayChanged, CoerceButtonSpacing));

    // Coercitions de taille (re-vérification cycle de
    // vie/hostiles 2026-12-06) : mêmes replis que la
    // consommation (CreateBaseButton/RebuildButtons : non fini
    // -> 32/0, négatif -> 0), plafond layout en plus — une
    // largeur double.MaxValue donnait un DesiredSize +Infini
    // au panneau de boutons (Measure rejette).
    private static object CoercePageButtonWidth(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return BornesSecurite.TailleLayout(v, 32.0);
    }

    private static object CoercePageButtonHeight(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return double.IsFinite(v) && v > 0 ? Math.Min(v, BornesSecurite.TailleLayoutMax) : 32.0;
    }

    private static object CoerceButtonSpacing(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return BornesSecurite.TailleLayout(v, 0.0);
    }


    /// <summary>Identifie la propriété de dépendance Neon.</summary>
    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(PaginationCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonColor.</summary>
    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(PaginationCustom),
            new PropertyMetadata(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF"),
                OnNeonPropertyChanged));

    /// <summary>
    /// Rayon de flou du néon. Défaut : 20 (RA5.8.1 — harmonisé, comme
    /// tous les autres contrôles ; jamais 12).
    /// </summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(PaginationCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PaginationCustom control) control.RefreshNeon();
    }

    /// <summary>
    /// Badge (contrat v38, comme le Néon) : texte de la pastille
    /// (ex. : "3"). Défaut : null = pas de badge. "" = simple
    /// point, sans texte (voir BadgeHelper.UpdateBadge).
    /// </summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(PaginationCustom),
            new PropertyMetadata(null, OnBadgeChanged));

    /// <summary>
    /// Badge : coin où se pose la pastille. Défaut : TopRight.
    /// </summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(PaginationCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgeChanged));

    /// <summary>
    /// Badge : fond de la pastille. Défaut : null = rouge vif
    /// #FFE53935, via BadgeHelper (RA5.1).
    /// </summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(PaginationCustom),
            new PropertyMetadata(null, OnBadgeChanged, FreezableHelper.CoercerPour(() => BadgeBackgroundProperty)));

    /// <summary>
    /// Badge : couleur du texte de la pastille. Défaut : null =
    /// blanc, via BadgeHelper (RA5.1).
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(PaginationCustom),
            new PropertyMetadata(null, OnBadgeChanged, FreezableHelper.CoercerPour(() => BadgeForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(PaginationCustom),
            new PropertyMetadata(null, OnBadgeChanged, FreezableHelper.CoercerPour(() => BadgeBorderBrushProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(PaginationCustom),
            new PropertyMetadata(new Thickness(2), OnBadgeChanged, CoerceBadgeBorderThickness));


    private static void OnBadgeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PaginationCustom control)
        {
            control.RefreshBadge();
            if (e.Property == BadgeTextProperty)
                UiaHelper.LeverChangementStatutBadge(control, e.OldValue as string, e.NewValue as string);
        }
    }

    #endregion

    #region Événement PageChanged

    /// <summary>
    /// Se déclenche quand CurrentPage change (clic, clavier, ou
    /// code), avec l'ancienne et la nouvelle page (bornée).
    /// En XAML : PageChanged="MaPagination_PageChanged".
    /// En code : maPagination.PageChanged += (s, e) => { int p = e.NewValue; };
    /// </summary>
    public static readonly RoutedEvent PageChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(PageChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedPropertyChangedEventHandler<int>),
            typeof(PaginationCustom));

    /// <summary>PageChanged.</summary>
    public event RoutedPropertyChangedEventHandler<int> PageChanged
    {
        add => AddHandler(PageChangedEvent, value);
        remove => RemoveHandler(PageChangedEvent, value);
    }

    #endregion

    #region Propriétés

    /// <summary>La page actuelle (1 = première page).</summary>
    [Category("Données")]
    [Description("La page actuelle (1 = première page).")]
    public int CurrentPage
    {
        get => (int)GetValue(CurrentPageProperty);
        set => SetValue(CurrentPageProperty, value);
    }

    /// <summary>Le nombre total de pages.</summary>
    [Category("Données")]
    [Description("Le nombre total de pages.")]
    public int TotalPages
    {
        get => (int)GetValue(TotalPagesProperty);
        set => SetValue(TotalPagesProperty, value);
    }

    /// <summary>Affiche les boutons Premier («) et Dernier (») (vrai par défaut).</summary>
    [Category("Comportement")]
    [Description("Affiche les boutons Premier («) et Dernier (») (vrai par défaut).")]
    public bool ShowFirstLastButtons
    {
        get => (bool)GetValue(ShowFirstLastButtonsProperty);
        set => SetValue(ShowFirstLastButtonsProperty, value);
    }

    /// <summary>Affiche les boutons Précédent («) et Suivant (») (vrai par défaut).</summary>
    [Category("Comportement")]
    [Description("Affiche les boutons Précédent («) et Suivant (») (vrai par défaut).")]
    public bool ShowPreviousNextButtons
    {
        get => (bool)GetValue(ShowPreviousNextButtonsProperty);
        set => SetValue(ShowPreviousNextButtonsProperty, value);
    }

    /// <summary>Le nombre de numéros de page affichés au maximum (les « … » ne comptent pas).</summary>
    [Category("Comportement")]
    [Description("Le nombre de numéros de page affichés au maximum (les « … » ne comptent pas).")]
    public int MaxVisiblePages
    {
        get => (int)GetValue(MaxVisiblePagesProperty);
        set => SetValue(MaxVisiblePagesProperty, value);
    }

    /// <summary>Couleur de fond de la page sélectionnée.</summary>
    [Category("Apparence")]
    [Description("Couleur de fond de la page sélectionnée.")]
    public Brush? SelectedBackground
    {
        get => (Brush?)GetValue(SelectedBackgroundProperty);
        set => SetValue(SelectedBackgroundProperty, value);
    }

    /// <summary>Couleur du texte de la page sélectionnée.</summary>
    [Category("Apparence")]
    [Description("Couleur du texte de la page sélectionnée.")]
    public Brush? SelectedForeground
    {
        get => (Brush?)GetValue(SelectedForegroundProperty);
        set => SetValue(SelectedForegroundProperty, value);
    }

    /// <summary>Coins arrondis des boutons de page (et du cadre de la barre).</summary>
    [Category("Apparence")]
    [Description("Coins arrondis des boutons de page (et du cadre de la barre).")]
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Espacement horizontal entre deux boutons, en px.</summary>
    [Category("Disposition")]
    [Description("Espacement horizontal entre deux boutons, en px.")]
    public double ButtonSpacing
    {
        get => (double)GetValue(ButtonSpacingProperty);
        set => SetValue(ButtonSpacingProperty, value);
    }

    /// <summary>Neon.</summary>
    [Category("Néon")]
    public bool Neon
    {
        get => (bool)GetValue(NeonProperty);
        set => SetValue(NeonProperty, value);
    }

    /// <summary>NeonColor.</summary>
    [Category("Néon")]
    public Media.Color NeonColor
    {
        get => (Media.Color)GetValue(NeonColorProperty);
        set => SetValue(NeonColorProperty, value);
    }

    /// <summary>Rayon de flou du néon.</summary>
    [Category("Néon")]
    [Description("Rayon de flou du néon.")]
    public double NeonRadius
    {
        get => (double)GetValue(NeonRadiusProperty);
        set => SetValue(NeonRadiusProperty, value);
    }

    /// <summary>Largeur minimale des boutons de page, en px.</summary>
    [Category("Disposition")]
    [Description("Largeur minimale des boutons de page, en px.")]
    public double PageButtonWidth
    {
        get => (double)GetValue(PageButtonWidthProperty);
        set => SetValue(PageButtonWidthProperty, value);
    }

    /// <summary>Hauteur des boutons de page, en px.</summary>
    [Category("Disposition")]
    [Description("Hauteur des boutons de page, en px.")]
    public double PageButtonHeight
    {
        get => (double)GetValue(PageButtonHeightProperty);
        set => SetValue(PageButtonHeightProperty, value);
    }

    /// <summary>Couleur de fond des boutons de page non sélectionnés (numéros et navigation).</summary>
    [Category("Apparence")]
    [Description("Couleur de fond des boutons de page non sélectionnés (numéros et navigation).")]
    public Brush? PageButtonBackground
    {
        get => (Brush?)GetValue(PageButtonBackgroundProperty);
        set => SetValue(PageButtonBackgroundProperty, value);
    }

    /// <summary>Couleur du texte des boutons de page non sélectionnés.</summary>
    [Category("Apparence")]
    [Description("Couleur du texte des boutons de page non sélectionnés.")]
    public Brush? PageButtonForeground
    {
        get => (Brush?)GetValue(PageButtonForegroundProperty);
        set => SetValue(PageButtonForegroundProperty, value);
    }

    /// <summary>Couleur de la bordure des boutons de page.</summary>
    [Category("Apparence")]
    [Description("Couleur de la bordure des boutons de page.")]
    public Brush? PageButtonBorderBrush
    {
        get => (Brush?)GetValue(PageButtonBorderBrushProperty);
        set => SetValue(PageButtonBorderBrushProperty, value);
    }

    /// <summary>Badge (contrat v38, comme le Néon) : texte de la pastille (ex. « 3 »).</summary>
    [Category("Badge")]
    [Description("Badge (contrat v38, comme le Néon) : texte de la pastille (ex. « 3 »).")]
    public string? BadgeText
    {
        get => (string?)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    /// <summary>Badge : coin où se pose la pastille.</summary>
    [Category("Badge")]
    [Description("Badge : coin où se pose la pastille.")]
    public BadgePosition BadgePosition
    {
        get => (BadgePosition)GetValue(BadgePositionProperty);
        set => SetValue(BadgePositionProperty, value);
    }

    /// <summary>Badge : fond de la pastille.</summary>
    [Category("Badge")]
    [Description("Badge : fond de la pastille.")]
    public Brush? BadgeBackground
    {
        get => (Brush?)GetValue(BadgeBackgroundProperty);
        set => SetValue(BadgeBackgroundProperty, value);
    }

    /// <summary>Badge : couleur du texte de la pastille.</summary>
    [Category("Badge")]
    [Description("Badge : couleur du texte de la pastille.")]
    public Brush? BadgeForeground
    {
        get => (Brush?)GetValue(BadgeForegroundProperty);
        set => SetValue(BadgeForegroundProperty, value);
    }

    /// <summary>
    /// Couleur de la bordure de la pastille. null par defaut = blanc.
    /// </summary>
    [Category("Badge")]
    [Description("Couleur de la bordure de la pastille.")]
    public Brush? BadgeBorderBrush
    {
        get => (Brush?)GetValue(BadgeBorderBrushProperty);
        set => SetValue(BadgeBorderBrushProperty, value);
    }

    /// <summary>
    /// Épaisseur de la bordure de la pastille. Defaut : 2.
    /// </summary>
    [Category("Badge")]
    [Description("Épaisseur de la bordure de la pastille.")]
    public Thickness BadgeBorderThickness
    {
        get => (Thickness)GetValue(BadgeBorderThicknessProperty);
        set => SetValue(BadgeBorderThicknessProperty, value);
    }

    #endregion

    #region Constructeur

    /// <summary>PaginationCustom().</summary>
    public PaginationCustom()
    {
        // Défauts posés comme ButtonCustom (RA5.1 / RA5.4 / RA5.7) :
        // fond blanc + texte noir, bordure #FFABADB3, épaisseur 1.
        // Background en SetCurrentValue (pas hérité, un Style peut
        // reprendre le dessus) ; Foreground en SetValue (RA5.4 :
        // SetCurrentValue perd contre l'héritage — un attribut XAML
        // reprend le dessus, mais un Setter de Style ne peut pas
        // l'écraser ; c'est dit franchement, comme pour ButtonCustom).
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        SetValue(ForegroundProperty, Media.Brushes.Black);
        SetCurrentValue(BorderBrushProperty,
            PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFABADB3")));
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));

        // Clavier : le contrôle doit pouvoir prendre le focus pour que
        // les flèches marchent après un clic (RA5.5 : assignation
        // directe, c'est un comportement, aucun Style n'est censé le
        // définir). Les boutons de page, eux, prennent le focus tout
        // seuls au clic / au Tab.
        Focusable = true;

        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }

    #endregion

    #region Page : bornage + événement

    // Bornage par coercition (v54, lot G) : la valeur EFFECTIVE est
    // bornée, le Binding TwoWay de l'app survit. Avant, les
    // callbacks reposaient la valeur corrigée via SetValue, ce qui
    // détruisait le Binding dès le premier dépassement.
    //
    // Borne la page à [1, max(1, TotalPages)] (v58, W5).
    // TotalPages = 0 : aucune page n'existe et aucun bouton n'est
    // affiché (voir RebuildButtons), mais CurrentPage reste
    // bornée à 1 — avant, elle restait telle quelle (-5 / 99999
    // relus tels quels, contrairement à la documentation).
    // Quand TotalPages repasse à 1 ou plus, la page repart donc
    // de 1, pas d'une valeur fantôme.
    private static object CoerceCurrentPage(DependencyObject d, object baseValue)
    {
        if (d is not PaginationCustom c) return baseValue;
        int page = (int)baseValue;
        int coercee = Math.Max(1, Math.Min(Math.Max(1, c.TotalPages), page));
        // Réécriture différée de la source TwoWay (audit round 5,
        // même patron que ProgressBarCustom) : poser 99999 quand
        // la page effective est déjà la dernière ne change pas
        // l'effective, aucun callback ne part et la source
        // garderait 99999 (la persistance W5 ci-dessous ne couvre
        // que les changements de TotalPages).
        if (coercee != page) c.PlanifierCorrectionPage();
        return coercee;
    }

    private bool _correctionPagePlanifiee;

    private void PlanifierCorrectionPage()
    {
        if (_correctionPagePlanifiee) return;
        _correctionPagePlanifiee = true;
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.DataBind, () =>
        {
            _correctionPagePlanifiee = false;
            SetCurrentValue(CurrentPageProperty, CurrentPage);
        });
    }

    // Un nombre de pages négatif n'a pas de sens (garde de domaine,
    // pas une validation de vitrine) : ramené à 0 en valeur
    // effective, la source du Binding n'est pas réécrite.
    private static object CoerceTotalPages(DependencyObject d, object baseValue)
    {
        return Math.Max(0, (int)baseValue);
    }

    // MaxVisiblePages négatif : même garde de domaine -> 0 (aucun
    // numéro). 0, 1 et 2 sont des usages légitimes respectés
    // (voir ComputeVisiblePages) ; avant la v54, tout ce qui était
    // sous 3 était ramené à 3.
    // Plafond 100 (v59, sécurité §2.8) : ComputeVisiblePages
    // remplit une liste de MaxVisiblePages entrées et
    // RebuildButtons crée un bouton par numéro ; avec TotalPages
    // et MaxVisiblePages proches de int.MaxValue (données), la
    // liste faisait ~2,1 milliards d'entrées.
    // CHANGEMENT DE COMPORTEMENT (v59) : MaxVisiblePages effectif
    // borné à [0, 100] (même plafond que Rating, RA5.8).
    private static object CoerceMaxVisiblePages(DependencyObject d, object baseValue)
    {
        return Math.Clamp((int)baseValue, 0, 100);
    }

    // Gardes géométriques (audit exhaustif 2026-12-05, même
    // motif que SliderCustom, RA5.8) : rayon non fini -> 0 par
    // coin ; épaisseur de bordure de pastille bornée par côté
    // (non fini -> 0, sinon [0, 10000]).
    private static object CoerceCornerRadius(DependencyObject d, object baseValue)
    {
        if (baseValue is not CornerRadius r) return baseValue;
        return new CornerRadius(
            RayonSur(r.TopLeft), RayonSur(r.TopRight),
            RayonSur(r.BottomRight), RayonSur(r.BottomLeft));
    }

    private static double RayonSur(double rayon)
    {
        return double.IsFinite(rayon) ? Math.Clamp(rayon, 0.0, BornesSecurite.TailleLayoutMax) : 0.0;
    }

    private static object CoerceBadgeBorderThickness(DependencyObject d, object baseValue)
    {
        Thickness t = (Thickness)baseValue;
        return new Thickness(
            CoteBordureSur(t.Left), CoteBordureSur(t.Top),
            CoteBordureSur(t.Right), CoteBordureSur(t.Bottom));
    }

    private static double CoteBordureSur(double valeur)
        => double.IsFinite(valeur) ? Math.Clamp(valeur, 0.0, 10000.0) : 0.0;

    private void OnCurrentPageChangedInternal(int oldValue, int newValue)
    {
        // La valeur reçue est déjà bornée par CoerceCurrentPage.
        // Persistance W5 : la valeur de base est réécrite à la
        // valeur effective, sinon un 99999 posé pendant
        // TotalPages=0 ressuscite (borné à 10) au retour de
        // TotalPages=10 au lieu de rester à 1 (VAL-06).
        // SetCurrentValue à valeur effective inchangée ne
        // relance pas ce callback.
        SetCurrentValue(CurrentPageProperty, newValue);
        RebuildButtons();
        LeverEvenementsPageUia(oldValue, newValue);
        if (!SilentUpdate.IsSilent && oldValue != newValue)
        {
            RaiseEvent(new RoutedPropertyChangedEventArgs<int>(
                oldValue, newValue, PageChangedEvent));
        }
    }

    private void OnTotalPagesChangedInternal()
    {
        // Persistance W5 AVANT re-bornage (round 2, VAL-06) :
        // la coercition DP est paresseuse — à cet instant,
        // CurrentPage rend encore la valeur effective calculée
        // sous l'ANCIEN TotalPages, alors que sa valeur de base
        // peut être un 99999 posé pendant TotalPages=0 (effectif
        // resté 1, donc aucun callback, donc jamais persisté).
        // Persister d'abord cet effectif réécrit la base (99999
        // -> 1) ; CoerceValue re-borne ensuite contre le nouveau
        // TotalPages sans faire ressusciter la base fantôme
        // (99999 borné à 10 donnait 10 au lieu de 1).
        SetCurrentValue(CurrentPageProperty, CurrentPage);
        // TotalPages a bougé : CurrentPage se re-borne contre la
        // nouvelle valeur (si elle change, son callback reconstruit
        // déjà ; le RebuildButtons ici couvre le cas sans changement).
        CoerceValue(CurrentPageProperty);
        // Même persistance W5 après re-bornage par TotalPages.
        SetCurrentValue(CurrentPageProperty, CurrentPage);
        RebuildButtons();
    }

    private void OnMaxVisiblePagesChangedInternal()
    {
        RebuildButtons();
    }

    #endregion

    #region Néon (lueur sur la barre, pas de texte à flouter)

    // La lueur est appliquée sur le Border interne ("PART_GlowBorder"),
    // PAS sur le contrôle entier (RA8.1 / RA8.2 : un effet sur le
    // contrôle entier désactive ClearType et floute le texte des
    // numéros — ici le texte, ce sont les numéros de page).
    // Depuis la v53 (V9), ce Border est une couche VIDE, sœur du
    // panneau des boutons : en v52 les boutons étaient ses enfants,
    // donc l'effet floutait les numéros. Sa taille est recopiée
    // sur celle du panneau par SyncGlowSize (voir plus bas).
    private Grid? _rootGrid;
    private Border? _glowBorder;
    private StackPanel? _buttonsPanel;

    // Discrimination pages / navigation (VAL-54, 2026-12-06) :
    // les boutons nav portent leur page cible en Tag (« » » =
    // TotalPages) — la restauration du focus confondait le
    // bouton nav désactivé avec le bouton de la page courante
    // et le focus devenait orphelin. Ces ensembles, repeuplés
    // à chaque reconstruction, disent qui est une page et quel
    // rôle porte chaque bouton nav.
    private readonly System.Collections.Generic.HashSet<Controls.Button> _boutonsPages = new();
    private readonly System.Collections.Generic.Dictionary<Controls.Button, string> _rolesNav = new();

    // --- Accessibilité (UIA, v59 durcissement) ---
    // Peer dédié : le contrôle dérive de Control, sans peer
    // propre — sans cette surcharge, les lecteurs d'écran voient
    // un élément muet. Voir PaginationCustomAutomationPeer en
    // fin de fichier.
    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new PaginationCustomAutomationPeer(this);

    // Lève les événements de changement de propriété UIA de la
    // page (RangeValue + Value texte). Gardé par
    // ListenerExists : sans client UIA, aucun coût et aucun
    // peer créé. Les événements UIA se lèvent même sous
    // SilentUpdate (ils décrivent l'état, pas l'interaction).
    // Suspension de l'événement Name pendant un
    // changement de TotalPages (audit 2026-12-05) : le
    // nom par défaut (« Page N sur M ») est alors
    // annoncé une fois par OnTotalPagesChanged.
    private bool _suspensionNomUia;

    private void LeverEvenementsPageUia(int oldValue, int newValue)
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        if (FrameworkElementAutomationPeer.FromElement(this) is PaginationCustomAutomationPeer peer)
        {
            peer.RaisePropertyChangedEvent(RangeValuePatternIdentifiers.ValueProperty, (double)oldValue, (double)newValue);
            peer.RaisePropertyChangedEvent(
                ValuePatternIdentifiers.ValueProperty,
                oldValue.ToString(CultureInfo.InvariantCulture),
                newValue.ToString(CultureInfo.InvariantCulture));
            if (!_suspensionNomUia)
                peer.LeverChangementNomParDefautUia(oldValue, TotalPages, newValue, TotalPages);
        }
    }

    private void LeverChangementNomTotalUia(int anciennePage, int ancienTotal, int nouveauTotal)
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        if (FrameworkElementAutomationPeer.FromElement(this) is PaginationCustomAutomationPeer peer)
            peer.LeverChangementNomParDefautUia(anciennePage, ancienTotal, CurrentPage, nouveauTotal);
    }

    private void LeverEvenementPasUia(double ancienPas, double nouveauPas)
    {
        if (ancienPas.Equals(nouveauPas)) return;
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        if (FrameworkElementAutomationPeer.FromElement(this) is PaginationCustomAutomationPeer peer)
            peer.RaisePropertyChangedEvent(
                RangeValuePatternIdentifiers.LargeChangeProperty, ancienPas, nouveauPas);
    }

    private void LeverEvenementBorneUia(AutomationProperty propriete, double oldValue, double newValue)
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        if (FrameworkElementAutomationPeer.FromElement(this) is PaginationCustomAutomationPeer peer)
            peer.RaisePropertyChangedEvent(propriete, oldValue, newValue);
    }

    /// <summary>OnApplyTemplate().</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // On se désabonne de l'ancien panneau avant de le remplacer
        // (RA6.3 : le template peut être réappliqué).
        if (_buttonsPanel != null) _buttonsPanel.SizeChanged -= ButtonsPanel_SizeChanged;

        _rootGrid = GetTemplateChild("PART_RootGrid") as Grid;
        _glowBorder = GetTemplateChild("PART_GlowBorder") as Border;
        _buttonsPanel = GetTemplateChild("PART_ButtonsPanel") as StackPanel;

        if (_buttonsPanel != null) _buttonsPanel.SizeChanged += ButtonsPanel_SizeChanged;

        RefreshNeon();
        EnsureBadge();
        // État visuel initial à partir de la valeur actuelle (RA6.2) :
        // CurrentPage / TotalPages ont pu être posés en XAML avant que
        // le template existe — les boutons sont construits ici, pas
        // avant (les boutons n'existent pas tant que le panneau
        // n'existe pas, RA6.4).
        RebuildButtons();
        SyncGlowSize();
    }

    // Taille du cadre néon (v53, V9) : le Border qui porte la lueur
    // est une couche VIDE, sœur des boutons (RA8.1) — il ne se mesure
    // donc plus sur son contenu. On recopie la taille du panneau des
    // boutons (+ 2 × sa marge de 4 px) à chaque changement de taille
    // du panneau (RebuildButtons reconstruit les boutons, la taille
    // suit via SizeChanged). Sans bouton (TotalPages = 0), le cadre
    // vaut 0 : pas de petit carré blanc vide.
    private void ButtonsPanel_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        SyncGlowSize();
    }

    private void SyncGlowSize()
    {
        if (_glowBorder == null || _buttonsPanel == null) return;
        if (_buttonsPanel.Children.Count == 0)
        {
            if (_glowBorder.Width != 0) _glowBorder.Width = 0;
            if (_glowBorder.Height != 0) _glowBorder.Height = 0;
            return;
        }
        // Balayage gels 2026-12-05 : la taille du cadre dérive de
        // la taille DÉSIRÉE du panneau (contenu + marges), pas de
        // sa taille arrangée. Dériver d'ActualWidth créait une
        // rétroaction possible : un template consommateur qui
        // étire le panneau dans la même cellule que le cadre
        // ferait grandir le cadre, donc la cellule, donc le
        // panneau, +8 à chaque passe (boucle de layout). La
        // DesiredSize ne dépend que des boutons : point fixe
        // garanti. Repli ActualWidth+8 avant la première mesure.
        Size desiree = _buttonsPanel.DesiredSize;
        double largeur = desiree.Width > 0 ? desiree.Width : _buttonsPanel.ActualWidth + 8;
        double hauteur = desiree.Height > 0 ? desiree.Height : _buttonsPanel.ActualHeight + 8;
        if (_glowBorder.Width != largeur) _glowBorder.Width = largeur;
        if (_glowBorder.Height != hauteur) _glowBorder.Height = hauteur;
    }

    // BorderBrush / BorderThickness sont héritées de Control (pas de
    // callback possible) : on passe par OnPropertyChanged pour
    // reconstruire les boutons quand elles changent (chaque bouton
    // de page copie ces deux valeurs, voir CreatePageButton).
    /// <summary>OnPropertyChanged(DependencyPropertyChangedEventArgs).</summary>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        FreezableHelper.TransfertHeriteSurChangement(this, e);
        base.OnPropertyChanged(e);
        // Background / Foreground aussi : les boutons non
        // sélectionnés retombent dessus quand PageButtonBackground /
        // PageButtonForeground sont null (RA5.1) — sans ça, un
        // changement après le chargement ne se verrait pas.
        if (e.Property == BorderBrushProperty || e.Property == BorderThicknessProperty
            || e.Property == BackgroundProperty || e.Property == ForegroundProperty)
            RebuildButtons();
        if (e.Property == LanguageProperty)
        {
            // Libellés localisés (audit UIA 2026-12-05,
            // équipe D) : boutons reconstruits dans la
            // nouvelle langue, nom UIA par défaut ré-annoncé.
            string ancienneEtiquette = (e.OldValue as System.Windows.Markup.XmlLanguage)?.IetfLanguageTag ?? string.Empty;
            RebuildButtons();
            (FrameworkElementAutomationPeer.FromElement(this) as PaginationCustomAutomationPeer)
                ?.LeverChangementLangueUia(ancienneEtiquette);
        }
    }

    private void RefreshNeon()
    {
        if (_glowBorder != null)
        {
            NeonHelper.ApplyEffect(_glowBorder, Neon, NeonColor, NeonRadius);
            Effect = null; // pas de double lueur : elle est sur la couche interne
        }
        else
        {
            // Template pas encore appliqué (constructeur) : fallback temporaire
            NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
        }
    }

    #region Badge (contrat v38, rendu factorisé dans BadgeHelper)

    // Pastille du badge (contrat v38) : créée une seule fois par
    // BadgeHelper.CreateBadge(), ajoutée à la grille racine du
    // template (au-dessus de la barre, donc au-dessus en Z), jamais
    // dupliquée — si le template est réappliqué, on la déplace
    // vers la nouvelle grille au lieu d'en créer une autre.
    private Border? _badge;

    private void EnsureBadge()
    {
        if (_rootGrid == null) return;
        _badge ??= BadgeHelper.CreateBadge();
        if (_badge.Parent is Panel oldParent && oldParent != _rootGrid)
        {
            oldParent.Children.Remove(_badge);
        }
        if (_badge.Parent == null)
        {
            _rootGrid.Children.Add(_badge);
        }
        RefreshBadge();
    }

    // Null-guarded (RA6.1) : les DPs Badge* peuvent être posés en
    // XAML avant que le template existe — le OnApplyTemplate
    // rappelle RefreshBadge avec les valeurs actuelles (RA6.2).
    // Le rendu est factorisé dans BadgeHelper (Common.cs) : pas de
    // code de pastille ici, juste l'appel.
    private void RefreshBadge()
    {
        if (_badge == null) return;
        BadgeHelper.UpdateBadge(_badge, BadgeText, BadgeBackground, BadgeForeground, BadgeBorderBrush, BadgeBorderThickness);
        BadgeHelper.PositionBadge(_badge, BadgePosition);
    }

    #endregion

    #endregion

    #region Template

    // Le template vit en XAML (Model/PaginationCustom.xaml, v59) :
    // grille PART_RootGrid (fond Transparent), cadre PART_GlowBorder
    // (couche vide derrière les boutons, porte le Néon, taille
    // recopiée par SyncGlowSize), panneau hôte PART_ButtonsPanel
    // rempli en code (RebuildButtons), désactivé estompé (trigger
    // IsEnabled).

    // Template d'un bouton de page : un Border (fond / bordure /
    // coins du bouton) + le contenu centré. Les coins reprennent le
    // CornerRadius du PaginationCustom (FindAncestor) — le Button
    // n'a pas de propriété CornerRadius, donc pas de TemplateBinding
    // possible. Construit une seule fois, partagé par tous les
    // boutons (statique, comme un Style).
    private static Controls.ControlTemplate? _pageButtonTemplate;

    private static Controls.ControlTemplate PageButtonTemplate()
    {
        if (_pageButtonTemplate != null) return _pageButtonTemplate;

        RelativeSource templatedParent = RelativeSource.TemplatedParent;

        FrameworkElementFactory border = new(typeof(Controls.Border));
        border.SetValue(Controls.Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(Controls.Control.Background)) { RelativeSource = templatedParent });
        border.SetValue(Controls.Border.BorderBrushProperty,
            new WPF.Data.Binding(nameof(Controls.Control.BorderBrush)) { RelativeSource = templatedParent });
        border.SetValue(Controls.Border.BorderThicknessProperty,
            new WPF.Data.Binding(nameof(Controls.Control.BorderThickness)) { RelativeSource = templatedParent });
        border.SetValue(Controls.Border.CornerRadiusProperty,
            new WPF.Data.Binding(nameof(CornerRadius))
            {
                RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(PaginationCustom), 1)
            });

        FrameworkElementFactory presenter = new(typeof(ContentPresenter));
        presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, WPF.VerticalAlignment.Center);
        border.AppendChild(presenter);

        Controls.ControlTemplate template = new(typeof(Controls.Button));
        template.VisualTree = border;

        // Désactivé : bouton estompé (les « … » et la navigation aux
        // extrémités). Pas de trigger de survol : la page sélectionnée
        // est déjà le retour visuel (voir le commentaire de classe).
        Trigger disabledTrigger = new()
        {
            Property = UIElement.IsEnabledProperty,
            Value = false
        };
        disabledTrigger.Setters.Add(new Setter
        {
            Property = UIElement.OpacityProperty,
            Value = 0.5
        });
        template.Triggers.Add(disabledTrigger);

        _pageButtonTemplate = template;
        return template;
    }

    #endregion

    #region Boutons : calcul des pages + construction

    // Premier pinceau non nul (RA5.1) : SelectedBackground, sinon
    // cyan #FF00D1FF ; SelectedForeground, sinon noir. Le
    // convertisseur est sans état, une seule instance suffit.
    private static readonly FirstNonNullBrushConverter FirstNonNullConverter = new();

    private static Brush ResolveBrush(params object?[] values)
    {
        object result = FirstNonNullConverter.Convert(
            values!, typeof(Brush), null!, CultureInfo.InvariantCulture);
        if (result is Brush brush) return brush;
        return Media.Brushes.Gray; // ne doit pas arriver (chaque chaîne finit par un pinceau)
    }

    private Brush EffectiveSelectedBackground() =>
        ResolveBrush(SelectedBackground,
            PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FF00D1FF")));

    private Brush EffectiveSelectedForeground() =>
        ResolveBrush(SelectedForeground, Media.Brushes.Black);

    private Brush EffectivePageButtonBackground() =>
        ResolveBrush(PageButtonBackground, Background, Media.Brushes.White);

    private Brush EffectivePageButtonForeground() =>
        ResolveBrush(PageButtonForeground, Foreground, Media.Brushes.Black);

    private Brush EffectivePageButtonBorderBrush() =>
        ResolveBrush(PageButtonBorderBrush, BorderBrush, Media.Brushes.Transparent);

    // Calcule la liste des numéros à afficher : un int = un numéro,
    // null = des « … ». Toujours au plus MaxVisiblePages numéros.
    //   total <= max : tous les numéros, pas de « … ».
    //   sinon : 1, puis une fenêtre de (max - 2) numéros autour de
    //   la page courante, puis total — avec des « … » là où il y a
    //   un trou (jamais de « … » entre deux numéros qui se suivent :
    //   si la fenêtre touche 1 ou total, on l'élargit au lieu de
    //   mettre des « … »).
    // Ex. : total = 10, max = 5, page 5 -> 1, …, 4, 5, 6, …, 10.
    //       total = 10, max = 5, page 1 -> 1, 2, 3, 4, …, 10.
    //       total = 10, max = 5, page 10 -> 1, …, 7, 8, 9, 10.
    private List<int?> ComputeVisiblePages()
    {
        List<int?> pages = new();
        int total = TotalPages;
        if (total < 1) return pages;

        // Ceinture (v59) : la coercition borne déjà MaxVisiblePages
        // à 100, mais le calcul reste O(plafond) même si la valeur
        // effective contournait la coercition — avec le plafond,
        // la branche total <= max ne remplit jamais plus de 100
        // entrées et la fenêtre reste bornée.
        int max = Math.Min(MaxVisiblePages, 100);
        // 0 : aucun numéro (les boutons de navigation restent).
        if (max <= 0) return pages;
        if (total <= max)
        {
            // long : avec total = int.MaxValue, p++ déborderait
            // en int et la boucle ne terminerait jamais
            // (correctif v57, C26).
            for (long p = 1; p <= total; p++) pages.Add((int)p);
            return pages;
        }

        // 1 : la page courante seule.
        if (max == 1)
        {
            pages.Add(CurrentPage);
            return pages;
        }

        // 2 : la page courante + l'ancre la plus utile (la dernière
        // si on est dans la première moitié, la première sinon),
        // avec « … » seulement s'il y a un vrai trou.
        if (max == 2)
        {
            int cur = CurrentPage;
            if (cur <= 1 || cur >= total)
            {
                pages.Add(1);
                if (total > 2) pages.Add(null);
                pages.Add(total);
            }
            // (long) : cur * 2 déborde en int vers 1,5 milliard
            // de pages (correctif v57, C26).
            else if ((long)cur * 2 <= total)
            {
                pages.Add(cur);
                if (total - cur > 1) pages.Add(null);
                pages.Add(total);
            }
            else
            {
                pages.Add(1);
                if (cur > 2) pages.Add(null);
                pages.Add(cur);
            }
            return pages;
        }

        // long : start + middle déborde en int quand TotalPages
        // et MaxVisiblePages approchent int.MaxValue (correctif
        // v57, C26). Après les deux bornages, start et end sont
        // dans [2, total - 1] : la conversion en int est sûre.
        long middle = (long)max - 2; // numéros entre le premier et le dernier
        long start = CurrentPage - middle / 2;
        long end = start + middle - 1;
        if (start < 2)
        {
            start = 2;
            end = start + middle - 1;
        }
        if (end > (long)total - 1)
        {
            end = (long)total - 1;
            start = end - middle + 1;
        }

        pages.Add(1);
        if (start > 2) pages.Add(null); // « … » après le 1
        for (long p = start; p <= end; p++) pages.Add((int)p);
        if (end < (long)total - 1) pages.Add(null); // « … » avant le dernier
        pages.Add(total);
        return pages;
    }

    // Texte localisé des libellés (audit UIA 2026-12-05,
    // équipe D) : langue héritée, repli anglais
    // (StringTable, Langues.cs) — les libellés français
    // codés en dur partaient tels quels chez un lecteur
    // d'écran anglophone.
    internal string TexteLanguePagination(string cle, string repliAnglais)
        => StringTable.Get(cle, repliAnglais, null, Language.IetfLanguageTag);

    internal string TextePageSurUIA(int page, int total)
        => string.Format(CultureInfo.InvariantCulture,
            TexteLanguePagination("Pagination_PageOf", "Page {0} of {1}"), page, total);

    // Reconstruit tous les boutons (navigation + numéros + « … »).
    // Appelée au OnApplyTemplate et à chaque changement de page,
    // de TotalPages, de visibilité des boutons ou de couleurs.
    private void RebuildButtons()
    {
        // Template pas encore appliqué (propriété posée en XAML
        // pendant le parsing, RA6.1 / RA6.4) : rien à dessiner pour
        // l'instant, le OnApplyTemplate s'en occupera.
        if (_buttonsPanel == null) return;

        // Focus clavier (audit exhaustif 2026-12-05) : les
        // boutons sont détruits et recréés à chaque changement
        // de page — si le focus était sur un bouton (clic, Tab,
        // flèche), il devenait orphelin et les flèches suivantes
        // ne faisaient plus rien (même famille que VAL-25). On
        // note la cible du focus (Tag du bouton) et on la
        // restaure après reconstruction.
        int? pageFocalisee = null;
        string? roleNavFocalise = null;
        if (Keyboard.FocusedElement is Controls.Button boutonFocalise
            && _buttonsPanel.Children.Contains(boutonFocalise))
        {
            if (_boutonsPages.Contains(boutonFocalise) && boutonFocalise.Tag is int tagFocus)
                pageFocalisee = tagFocus;
            else if (_rolesNav.TryGetValue(boutonFocalise, out string? role))
                roleNavFocalise = role;
        }

        // On se désabonne des anciens boutons avant de les jeter
        // (RA6.3 : même hygiène que NumericUpDownCustom — ici les
        // boutons sont recréés à chaque fois, donc on détache leurs
        // handlers pour ne pas laisser de référence traîner).
        foreach (UIElement child in _buttonsPanel.Children)
        {
            if (child is Controls.Button oldButton)
            {
                oldButton.Click -= PageButton_Click;
                oldButton.PreviewKeyDown -= PageButton_PreviewKeyDown;
            }
        }
        _buttonsPanel.Children.Clear();
        _boutonsPages.Clear();
        _rolesNav.Clear();

        // TotalPages = 0 : aucune page, aucun bouton (voir le
        // commentaire de classe). Le focus était dans le
        // panneau : il retombe sur le contrôle plutôt que de
        // devenir orphelin (VAL-54).
        if (TotalPages < 1)
        {
            if (pageFocalisee.HasValue || roleNavFocalise != null) Focus();
            return;
        }

        // NaN -> 0 : Math.Max(0, NaN) vaut NaN, et une marge NaN
        // fait planter Thickness.
        double spacing = double.IsFinite(ButtonSpacing) ? Math.Max(0.0, ButtonSpacing) : 0.0;
        int lastIndex = -1; // index du dernier bouton ajouté (pour la marge)

        void AddButton(Controls.Button button)
        {
            // Espacement à droite, sauf après le dernier bouton —
            // on le pose sur tous les boutons puis on l'enlève du
            // dernier à la fin (le nombre de boutons n'est connu
            // qu'une fois la liste calculée).
            button.Margin = new Thickness(0, 0, spacing, 0);
            _buttonsPanel.Children.Add(button);
            lastIndex = _buttonsPanel.Children.Count - 1;
        }

        bool isFirstPage = CurrentPage <= 1;
        bool isLastPage = CurrentPage >= TotalPages;

        if (ShowFirstLastButtons)
        {
            AddButton(CreateNavButton("«", TexteLanguePagination("Pagination_FirstPage", "First page"), 1, isFirstPage, "premier"));
        }
        if (ShowPreviousNextButtons)
        {
            AddButton(CreateNavButton("‹", TexteLanguePagination("Pagination_PreviousPage", "Previous page"), CurrentPage - 1, isFirstPage, "precedent"));
        }

        foreach (int? page in ComputeVisiblePages())
        {
            if (page == null)
            {
                AddButton(CreateEllipsisButton());
            }
            else
            {
                AddButton(CreatePageButton(page.Value));
            }
        }

        if (ShowPreviousNextButtons)
        {
            AddButton(CreateNavButton("›", TexteLanguePagination("Pagination_NextPage", "Next page"), CurrentPage + 1, isLastPage, "suivant"));
        }
        if (ShowFirstLastButtons)
        {
            AddButton(CreateNavButton("»", TexteLanguePagination("Pagination_LastPage", "Last page"), TotalPages, isLastPage, "dernier"));
        }

        // Pas d'espacement après le dernier bouton.
        if (lastIndex >= 0 && _buttonsPanel.Children[lastIndex] is FrameworkElement last)
        {
            last.Margin = new Thickness(0);
        }

        // Restauration du focus (audit exhaustif 2026-12-05) :
        // même Tag si le bouton existe encore et est actif,
        // sinon le bouton de la page courante, sinon le premier
        // bouton actif. Sans focus préalable dans le panneau,
        // on ne touche à rien.
        if (pageFocalisee.HasValue || roleNavFocalise != null)
        {
            // Chaîne de repli (VAL-54) : même cible activée,
            // sinon bouton de la page courante (pages seulement,
            // jamais un nav désactivé portant le même Tag),
            // sinon première page activée, sinon premier nav
            // activé. Focus() est essayé en chaîne : un échec
            // (bouton devenu non focalisable) passe au suivant.
            Controls.Button? memeCible = null;
            Controls.Button? boutonPageCourante = null;
            Controls.Button? premierePageActive = null;
            Controls.Button? premierNavActif = null;
            foreach (UIElement child in _buttonsPanel.Children)
            {
                if (child is not Controls.Button bouton || !bouton.IsEnabled) continue;
                if (_boutonsPages.Contains(bouton))
                {
                    premierePageActive ??= bouton;
                    if (bouton.Tag is int tag)
                    {
                        if (pageFocalisee.HasValue && tag == pageFocalisee.Value) memeCible = bouton;
                        if (tag == CurrentPage) boutonPageCourante = bouton;
                    }
                }
                else if (_rolesNav.TryGetValue(bouton, out string? role))
                {
                    premierNavActif ??= bouton;
                    if (roleNavFocalise != null && role == roleNavFocalise) memeCible = bouton;
                }
            }
            bool focusRestaure = false;
            foreach (Controls.Button? candidat in new[] { memeCible, boutonPageCourante, premierePageActive, premierNavActif })
            {
                if (candidat != null && candidat.Focus()) { focusRestaure = true; break; }
            }
            // Aucun bouton candidat (tous désactivés ou devenus
            // non focalisables) : le contrôle prend le focus —
            // jamais orphelin après une reconstruction (VAL-54).
            if (!focusRestaure) Focus();
        }
    }

    // Un bouton de navigation : «, ‹, › ou ». Désactivé aux
    // extrémités (Premier / Précédent à la page 1, Suivant / Dernier
    // à la dernière page). Le clic va à la page cible (bornée par
    // le callback de CurrentPage, donc jamais hors bornes).
    private Controls.Button CreateNavButton(string text, string toolTip, int targetPage, bool disabled, string role)
    {
        Controls.Button button = CreateBaseButton(text);
        _rolesNav[button] = role;
        button.ToolTip = toolTip;
        // UIA (v59) : le contenu est un glyphe (« ‹ », « » ») ;
        // le nom accessible reprend le libellé de l'infobulle.
        AutomationProperties.SetName(button, toolTip);
        button.Tag = targetPage;
        button.IsEnabled = !disabled;
        button.Click += PageButton_Click;
        button.PreviewKeyDown += PageButton_PreviewKeyDown;
        return button;
    }

    // Un bouton de numéro de page. La page courante est en cyan +
    // texte noir (SelectedBackground / SelectedForeground) ; les
    // autres reprennent le Background / Foreground du contrôle
    // (blanc / noir par défaut).
    private Controls.Button CreatePageButton(int page)
    {
        Controls.Button button = CreateBaseButton(page.ToString(CultureInfo.InvariantCulture));
        _boutonsPages.Add(button);
        button.ToolTip = string.Format(CultureInfo.InvariantCulture,
            TexteLanguePagination("Pagination_Page", "Page {0}"), page);
        // UIA (v59) : nom accessible explicite, page actuelle
        // signalée (le fond seul ne le dit pas à un lecteur
        // d'écran). Localisé (audit UIA 2026-12-05, équipe D).
        AutomationProperties.SetName(button,
            TextePageSurUIA(page, TotalPages)
            + (page == CurrentPage
                ? TexteLanguePagination("Pagination_CurrentPageSuffix", " (current page)")
                : string.Empty));
        button.Tag = page;
        bool selected = page == CurrentPage;
        button.Background = selected ? EffectiveSelectedBackground() : EffectivePageButtonBackground();
        button.Foreground = selected ? EffectiveSelectedForeground() : EffectivePageButtonForeground();
        button.Click += PageButton_Click;
        button.PreviewKeyDown += PageButton_PreviewKeyDown;
        return button;
    }

    // Les « … » : un bouton désactivé, sans bordure ni fond, juste
    // le marqueur visuel (on ne clique pas dessus).
    private Controls.Button CreateEllipsisButton()
    {
        Controls.Button button = CreateBaseButton("…");
        string libelle = TexteLanguePagination("Pagination_HiddenPages", "Hidden pages");
        button.ToolTip = libelle;
        // Nom UIA (audit UIA 2026-12-05, équipe D) : sans
        // Name, le bouton désactivé s'annonçait « …, bouton,
        // désactivé » — le marqueur visuel ne dit rien.
        AutomationProperties.SetName(button, libelle);
        button.IsEnabled = false;
        button.Background = Media.Brushes.Transparent;
        button.BorderBrush = Media.Brushes.Transparent;
        button.BorderThickness = new Thickness(0);
        // Pas de handler : désactivé, il ne se passe rien au clic.
        return button;
    }

    // Base commune à tous les boutons : taille (PageButtonWidth /
    // PageButtonHeight), template, pinceaux (PageButtonBackground /
    // PageButtonForeground / PageButtonBorderBrush, null = retombée
    // sur Background / Foreground / BorderBrush du contrôle) et
    // BorderThickness héritée (#FFABADB3 / 1 par défaut — voir le
    // constructeur). La page sélectionnée et les « … » écrasent
    // ces pinceaux après coup (voir CreatePageButton /
    // CreateEllipsisButton).
    private Controls.Button CreateBaseButton(string text)
    {
        // Taille paramétrable (v38) : avant, 32 px fixes. Largeur =
        // MinWidth (un numéro à 3 chiffres s'élargit), hauteur fixe.
        // NaN = 32 ; largeur négative = 0, hauteur <= 0 = 32.
        // Non fini -> 32 (audit exhaustif 2026-12-05) : +Infini
        // passait le test NaN et donnait MinWidth/Height
        // infinis (layout cassé).
        double width = double.IsFinite(PageButtonWidth) ? Math.Max(0, PageButtonWidth) : 32;
        double height = double.IsFinite(PageButtonHeight) && PageButtonHeight > 0 ? PageButtonHeight : 32;
        Controls.Button button = new()
        {
            Content = text,
            MinWidth = width,
            Height = height,
            Padding = new Thickness(4, 0, 4, 0),
            FontWeight = FontWeights.SemiBold,
            Template = PageButtonTemplate(),
            Background = EffectivePageButtonBackground(),
            Foreground = EffectivePageButtonForeground(),
            BorderBrush = EffectivePageButtonBorderBrush(),
            BorderThickness = BorderThickness
        };
        return button;
    }

    private void PageButton_Click(object sender, RoutedEventArgs e)
    {
        // Pas de null guard nécessaire ici : c'est un clic
        // utilisateur, après le chargement (RA6.1).
        if (sender is Controls.Button button && button.Tag is int targetPage)
        {
            // SetCurrentValue : le clic met à jour la source du
            // Binding TwoWay au lieu de le détruire ; le bornage est
            // fait par CoerceCurrentPage.
            SetCurrentValue(CurrentPageProperty, targetPage);
        }
    }

    #endregion

    #region Clavier : flèches, Début, Fin (la base ne les gère pas, RA4.3)

    // Les flèches marchent quand le contrôle a le focus (OnKeyDown)
    // ET quand un de ses boutons a le focus (PreviewKeyDown sur le
    // bouton : après un clic, c'est le bouton qui a le focus, pas le
    // contrôle — sans ça, les flèches ne feraient rien après un clic).
    private void PageButton_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (HandleNavigationKey(e.Key)) e.Handled = true;
    }

    /// <summary>OnKeyDown(KeyEventArgs).</summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (HandleNavigationKey(e.Key))
        {
            e.Handled = true;
            return;
        }
        base.OnKeyDown(e);
    }

    // Vrai si la touche a été consommée (page changée). Bloqué quand
    // le contrôle est désactivé (IsEnabled = False).
    private bool HandleNavigationKey(Key key)
    {
        if (!IsEnabled || TotalPages < 1) return false;

        // RTL (audit exhaustif 2026-12-05) : Left = page
        // suivante, Right = précédente (parité Slider natif).
        if (FlowDirection == FlowDirection.RightToLeft)
        {
            if (key == Key.Left) key = Key.Right;
            else if (key == Key.Right) key = Key.Left;
        }

        switch (key)
        {
            case Key.Left:
            case Key.Up:
                if (CurrentPage > 1) SetCurrentValue(CurrentPageProperty, CurrentPage - 1);
                return true;
            case Key.Right:
            case Key.Down:
                if (CurrentPage < TotalPages) SetCurrentValue(CurrentPageProperty, CurrentPage + 1);
                return true;
            case Key.Home:
                SetCurrentValue(CurrentPageProperty, 1);
                return true;
            case Key.End:
                SetCurrentValue(CurrentPageProperty, TotalPages);
                return true;
            default:
                return false;
        }
    }

    #endregion
}

/// <summary>
/// Peer UIA de <see cref="PaginationCustom"/> (v59,
/// durcissement) : RangeValue + Value sur la page courante
/// (plage 1..TotalPages ; sans page, Minimum = Maximum =
/// 0). Choix documenté : pas de ISelectionProvider — les
/// boutons de page sont de vrais Button (pattern Invoke,
/// contenu = numéro) ; leur donner des peers SelectionItem
/// exigerait de remplacer le contrat Button de leurs peers.
/// La position est donc portée honnêtement par la plage et
/// le texte, et chaque bouton reçoit un nom accessible
/// (« Page 3 sur 10 », « (page actuelle) » pour la page
/// courante ; boutons de navigation nommés par leur
/// infobulle). SmallChange = 1, LargeChange =
/// MaxVisiblePages (au moins 1). IsReadOnly suit
/// IsEnabled. SetValue passe par SetCurrentValue : la
/// coercition borne la page sans détruire un Binding
/// TwoWay. Nom par défaut du contrôle : « Page N sur M »
/// (même libellé que les boutons) ; un
/// AutomationProperties.Name posé par l'app a toujours
/// priorité.
/// </summary>
public class PaginationCustomAutomationPeer : FrameworkElementAutomationPeer, IRangeValueProvider, IValueProvider
{
    private readonly PaginationCustom _owner;

    /// <summary>Crée le peer UIA du contrôle.</summary>
    public PaginationCustomAutomationPeer(PaginationCustom owner) : base(owner)
    {
        _owner = owner;
        _owner.IsEnabledChanged += OnOwnerIsEnabledChanged;
    }

    // GetAccessKeyCore de base passe par
    // AccessKeyManager.GetAccessKeyCharacter, qui lève
    // l'événement AccessKeyPressed sur l'élément : le
    // handler du consommateur s'exécute pendant la lecture
    // UIA (audit UIA, équipe B) — un handler qui lève
    // cassait la lecture de la propriété AccessKey. Repli :
    // la valeur AutomationProperties.AccessKey posée.
    // (Balayage anomalies latentes 2026-12-05 : garde
    // étendue aux peers que l'audit n'avait pas couverts.)
    /// <inheritdoc/>
    protected override string GetAccessKeyCore()
    {
        try { return base.GetAccessKeyCore(); }
        catch { return AutomationProperties.GetAccessKey(Owner) ?? string.Empty; }
    }

    // GetLabeledByCore de base crée le peer de l'élément
    // étiquette (CreatePeerForElement) : un
    // OnCreateAutomationPeer consommateur qui lève cassait
    // la lecture directe de LabeledBy (balayage anomalies
    // latentes 2026-12-05 — les replis NomEtiquette ne
    // gardaient que le chemin du nom). Repli : aucune
    // étiquette.
    /// <inheritdoc/>
    protected override AutomationPeer GetLabeledByCore()
        => UiaHelper.EtiquetteGardee(Owner)!;

    // Badge en ItemStatus (décision 19, Samuel 2026-12-06) :
    // la pastille reste Raw-only, son texte est annoncé
    // avec le contrôle — sémantique partagée
    // UiaHelper.StatutBadge (texte affiché, point =
    // « notification » localisé, null = aucun statut,
    // ItemStatus posé par l'app prioritaire).
    /// <inheritdoc/>
    protected override string GetItemStatusCore()
    {
        string? pose = null;
        string? texte = null;
        try { pose = base.GetItemStatusCore(); }
        catch { /* repli badge ci-dessous */ }
        // Lecture DP gardée : un peer ne lève jamais
        // (appel hors thread d'interface = repli, pas
        // de renvoi synchrone pendant une lecture UIA).
        try { texte = (Owner as PaginationCustom)?.BadgeText; }
        catch { /* repli : aucun statut de badge */ }
        return UiaHelper.StatutBadge(Owner, texte, pose);
    }

    private void OnOwnerIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        bool ancienReadOnly = !(bool)e.OldValue;
        bool readOnly = IsReadOnly;
        if (ancienReadOnly == readOnly) return;
        RaisePropertyChangedEvent(RangeValuePatternIdentifiers.IsReadOnlyProperty, ancienReadOnly, readOnly);
        RaisePropertyChangedEvent(ValuePatternIdentifiers.IsReadOnlyProperty, ancienReadOnly, readOnly);
    }

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(PaginationCustom);

    // Un peer ne doit jamais lever sur un objet consommateur
    // hostile (TPL-05) : le GetHelpTextCore de base passe par
    // le ToolTip FrameworkElement et son GetPlainText
    // (Content.ToString d'un ContentControl). Repli gardé :
    // la valeur posée par AutomationProperties, lue
    // directement. (GetNameCore ci-dessus ne touche aucun
    // objet consommateur : nom posé ou valeur numérique.)
    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        try { return base.GetHelpTextCore(); }
        catch { return AutomationProperties.GetHelpText(_owner) ?? string.Empty; }
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Custom;

    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        // Chaîne de nom de la base (audit 2026-12-05) :
        // Name, puis étiquette LabeledBy gardée, puis
        // repli « Page N sur M » documenté.
        string name = AutomationProperties.GetName(_owner);
        if (!string.IsNullOrEmpty(name)) return name;
        string etiquette = NomEtiquette();
        return string.IsNullOrEmpty(etiquette) ? TexteNom(_owner.CurrentPage, _owner.TotalPages) : etiquette;
    }

    private string NomEtiquette()
    {
        try { return GetLabeledByCore()?.GetName() ?? string.Empty; }
        catch { return string.Empty; }
    }

    private bool NomParDefautActif()
        => string.IsNullOrEmpty(AutomationProperties.GetName(_owner))
           && string.IsNullOrEmpty(NomEtiquette());

    internal void LeverChangementNomParDefautUia(int anciennePage, int ancienTotal, int nouvellePage, int nouveauTotal)
    {
        if (!NomParDefautActif()) return;
        string ancienNom = TexteNom(anciennePage, ancienTotal);
        string nouveauNom = TexteNom(nouvellePage, nouveauTotal);
        if (ancienNom == nouveauNom) return;
        RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, ancienNom, nouveauNom);
    }

    private string TexteNom(int page, int total) => _owner.TextePageSurUIA(page, total);

    internal void LeverChangementLangueUia(string ancienneEtiquette)
    {
        if (!NomParDefautActif()) return;
        string ancienNom = string.Format(CultureInfo.InvariantCulture,
            StringTable.Get("Pagination_PageOf", "Page {0} of {1}", null, ancienneEtiquette),
            _owner.CurrentPage, _owner.TotalPages);
        string nouveauNom = TexteNom(_owner.CurrentPage, _owner.TotalPages);
        if (ancienNom == nouveauNom) return;
        RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, ancienNom, nouveauNom);
    }

    /// <inheritdoc/>
    protected override string GetLocalizedControlTypeCore()
        // Type Custom sans ceci = « custom » annoncé
        // (audit 2026-12-05) ; libellé localisé (équipe D) :
        // « pagination » FR/EN, « Seitennavigation » DE,
        // « paginación » ES.
        => _owner.TexteLanguePagination("Pagination_Type", "pagination");

    /// <inheritdoc/>
    protected override System.Windows.Point GetClickablePointCore()
        // Pas de point cliquable : un clic au centre
        // tomberait sur un bouton de page et changerait
        // de page (effet de bord).
        => new System.Windows.Point(double.NaN, double.NaN);

    /// <inheritdoc/>
    protected override bool HasKeyboardFocusCore()
        // Les boutons de page prennent le focus : le
        // composite est focalisé quand un bouton l'est.
        => _owner.IsKeyboardFocusWithin;

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        // La marche visuelle de base crée le peer de chaque
        // enfant visuel sans garde : un enfant d'un
        // template consommateur dont OnCreateAutomationPeer
        // lève faisait échouer GetChildrenCore, donc
        // UpdateSubtree à chaque layout (balayage anomalies
        // latentes 2026-12-05 — ce peer n'avait pas de
        // surcharge, les enfants internes n'existaient que
        // par cette marche non gardée). Repli gardé enfant
        // par enfant.
        // Pastille Badge strictement Raw-only (UIA-12, run
        // 97c6278) : la marche de base la promeut en enfant
        // direct (les Grid/Border du template n'ont aucun
        // peer) — écartée des enfants, ItemStatus la porte.
        try { return UiaHelper.SansPastillesBadge(base.GetChildrenCore()); }
        catch { return UiaHelper.CollecterPeersVisuels(Owner); }
    }

    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.RangeValue || patternInterface == PatternInterface.Value)
            return this;
        return base.GetPattern(patternInterface);
    }

    // IRangeValueProvider
    /// <summary>Borne minimale de la plage (RangeValue) : toujours 1.</summary>
    public double Minimum => 1.0;
    /// <summary>Borne maximale effective de la plage (RangeValue) : max(1, TotalPages).</summary>
    public double Maximum => Math.Max(1, _owner.TotalPages);
    /// <summary>Valeur courante de la plage (RangeValue).</summary>
    public double Value => _owner.CurrentPage;
    /// <summary>Petit pas de la plage (RangeValue).</summary>
    public double SmallChange => 1.0;
    /// <summary>Grand pas de la plage (RangeValue).</summary>
    public double LargeChange => Math.Max(1, _owner.MaxVisiblePages);
    /// <summary>Vrai si la valeur ne peut pas être réglée par UIA (RangeValue / Value).</summary>
    public bool IsReadOnly => !_owner.IsEnabled;

    /// <summary>Règle la valeur par UIA (bornée par la coercition du contrôle).</summary>
    public void SetValue(double value)
    {
        if (!_owner.IsEnabled) throw new ElementNotEnabledException();
        if (!double.IsFinite(value)) throw new ArgumentException("Invalid page value.", nameof(value));
        _owner.SetCurrentValue(PaginationCustom.CurrentPageProperty, (int)Math.Round(value));
    }

    // IValueProvider
    string IValueProvider.Value => _owner.CurrentPage.ToString(CultureInfo.InvariantCulture);
    bool IValueProvider.IsReadOnly => IsReadOnly;

    void IValueProvider.SetValue(string value)
    {
        if (!_owner.IsEnabled) throw new ElementNotEnabledException();
        if (value == null) throw new ArgumentNullException(nameof(value));
        if (value.Length > 256) throw new ArgumentException("Invalid page value.", nameof(value));
        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            throw new ArgumentException("Invalid page value.", nameof(value));
        _owner.SetCurrentValue(PaginationCustom.CurrentPageProperty, parsed);
    }
}
