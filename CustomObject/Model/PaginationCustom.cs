// CustomObjectWPF — PaginationCustom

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
/// Border interne, pas sur le contrôle entier, RA8.1 / RA8.2).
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
/// MaxVisiblePages sous 3 est ramené à 3 (avec 1 ou 2 numéros, on
/// ne peut pas montrer à la fois la première, la dernière et une
/// fenêtre autour de la page courante).
///
/// Utilisation de base (XAML) :
///   <custom:PaginationCustom CurrentPage="1" TotalPages="10" />
///   <custom:PaginationCustom CurrentPage="5" TotalPages="10" MaxVisiblePages="5" PageChanged="MaPagination_PageChanged" />
/// En code : maPagination.CurrentPage = 3; int page = maPagination.CurrentPage;
/// </summary>
public class PaginationCustom : Control
{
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
                OnCurrentPageChanged));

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
            new PropertyMetadata(10, OnTotalPagesChanged));

    private static void OnTotalPagesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PaginationCustom control) control.OnTotalPagesChangedInternal();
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
    /// ne comptent pas). Défaut : 5. Une valeur sous 3 est ramenée
    /// à 3 (voir le commentaire de classe). Ex. : 5 pages au total
    /// ou moins = tous les numéros, pas de « … ».
    /// </summary>
    public static readonly DependencyProperty MaxVisiblePagesProperty =
        DependencyProperty.Register(
            nameof(MaxVisiblePages),
            typeof(int),
            typeof(PaginationCustom),
            new PropertyMetadata(5, OnMaxVisiblePagesChanged));

    private static void OnMaxVisiblePagesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PaginationCustom control) control.OnMaxVisiblePagesChangedInternal();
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
            new PropertyMetadata(null, OnBrushChanged));

    /// <summary>
    /// Couleur du texte de la page sélectionnée. Défaut : null = noir,
    /// via FirstNonNullBrushConverter (RA5.1).
    /// </summary>
    public static readonly DependencyProperty SelectedForegroundProperty =
        DependencyProperty.Register(
            nameof(SelectedForeground),
            typeof(Brush),
            typeof(PaginationCustom),
            new PropertyMetadata(null, OnBrushChanged));

    private static void OnBrushChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PaginationCustom control) control.RebuildButtons();
    }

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
            new PropertyMetadata(new CornerRadius(6)));

    /// <summary>
    /// Espacement horizontal entre deux boutons, en px. Défaut : 4.
    /// (Pas d'espacement après le dernier bouton.)
    /// </summary>
    public static readonly DependencyProperty ButtonSpacingProperty =
        DependencyProperty.Register(
            nameof(ButtonSpacing),
            typeof(double),
            typeof(PaginationCustom),
            new PropertyMetadata(4.0, OnDisplayChanged));

    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(PaginationCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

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

    public event RoutedPropertyChangedEventHandler<int> PageChanged
    {
        add => AddHandler(PageChangedEvent, value);
        remove => RemoveHandler(PageChangedEvent, value);
    }

    #endregion

    #region Propriétés

    public int CurrentPage
    {
        get => (int)GetValue(CurrentPageProperty);
        set => SetValue(CurrentPageProperty, value);
    }

    public int TotalPages
    {
        get => (int)GetValue(TotalPagesProperty);
        set => SetValue(TotalPagesProperty, value);
    }

    public bool ShowFirstLastButtons
    {
        get => (bool)GetValue(ShowFirstLastButtonsProperty);
        set => SetValue(ShowFirstLastButtonsProperty, value);
    }

    public bool ShowPreviousNextButtons
    {
        get => (bool)GetValue(ShowPreviousNextButtonsProperty);
        set => SetValue(ShowPreviousNextButtonsProperty, value);
    }

    public int MaxVisiblePages
    {
        get => (int)GetValue(MaxVisiblePagesProperty);
        set => SetValue(MaxVisiblePagesProperty, value);
    }

    public Brush? SelectedBackground
    {
        get => (Brush?)GetValue(SelectedBackgroundProperty);
        set => SetValue(SelectedBackgroundProperty, value);
    }

    public Brush? SelectedForeground
    {
        get => (Brush?)GetValue(SelectedForegroundProperty);
        set => SetValue(SelectedForegroundProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public double ButtonSpacing
    {
        get => (double)GetValue(ButtonSpacingProperty);
        set => SetValue(ButtonSpacingProperty, value);
    }

    public bool Neon
    {
        get => (bool)GetValue(NeonProperty);
        set => SetValue(NeonProperty, value);
    }

    public Media.Color NeonColor
    {
        get => (Media.Color)GetValue(NeonColorProperty);
        set => SetValue(NeonColorProperty, value);
    }

    public double NeonRadius
    {
        get => (double)GetValue(NeonRadiusProperty);
        set => SetValue(NeonRadiusProperty, value);
    }

    #endregion

    #region Constructeur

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
            new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFABADB3")));
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));

        // Clavier : le contrôle doit pouvoir prendre le focus pour que
        // les flèches marchent après un clic (RA5.5 : assignation
        // directe, c'est un comportement, aucun Style n'est censé le
        // définir). Les boutons de page, eux, prennent le focus tout
        // seuls au clic / au Tab.
        Focusable = true;

        Template = BuildTemplate();
        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }

    #endregion

    #region Page : bornage + événement

    // Borne la page à [1, TotalPages] quand il y a au moins une page.
    // TotalPages = 0 : aucune page n'existe, on ne borne pas (la page
    // reste à 1, sans bouton affiché — voir RebuildButtons).
    private int ClampPage(int page)
    {
        if (TotalPages < 1) return page;
        return Math.Max(1, Math.Min(TotalPages, page));
    }

    private void OnCurrentPageChangedInternal(int oldValue, int newValue)
    {
        // Page hors bornes : on repose la valeur corrigée (ça
        // redéclenche ce callback une fois, avec la valeur déjà
        // corrigée, donc sans boucle — même pattern que RatingCustom).
        int corrected = ClampPage(newValue);
        if (corrected != newValue)
        {
            CurrentPage = corrected;
            return;
        }

        RebuildButtons();
        if (oldValue != newValue)
        {
            RaiseEvent(new RoutedPropertyChangedEventArgs<int>(
                oldValue, newValue, PageChangedEvent));
        }
    }

    private void OnTotalPagesChangedInternal()
    {
        // TotalPages négatif : ramené à 0 (ça redéclenche ce callback
        // une fois, avec 0, donc sans boucle).
        if (TotalPages < 0)
        {
            TotalPages = 0;
            return;
        }

        // Si TotalPages descend sous CurrentPage, CurrentPage est
        // bornée (son propre callback reconstruit déjà les boutons).
        if (TotalPages >= 1 && CurrentPage > TotalPages)
        {
            CurrentPage = TotalPages;
            return;
        }

        RebuildButtons();
    }

    private void OnMaxVisiblePagesChangedInternal()
    {
        // Sous 3, on ne peut pas montrer à la fois la première, la
        // dernière et une fenêtre autour de la page courante : ramené
        // à 3 (ça redéclenche ce callback une fois, donc sans boucle).
        if (MaxVisiblePages < 3)
        {
            MaxVisiblePages = 3;
            return;
        }

        RebuildButtons();
    }

    #endregion

    #region Néon (lueur sur la barre, pas de texte à flouter)

    // La lueur est appliquée sur le Border interne ("glowBorder"),
    // PAS sur le contrôle entier (RA8.1 / RA8.2 : un effet sur le
    // contrôle entier désactive ClearType et floute le texte des
    // numéros — ici le texte, ce sont les numéros de page).
    private Border? _glowBorder;
    private StackPanel? _buttonsPanel;

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _glowBorder = Template.FindName("glowBorder", this) as Border;
        _buttonsPanel = Template.FindName("buttonsPanel", this) as StackPanel;

        RefreshNeon();
        // État visuel initial à partir de la valeur actuelle (RA6.2) :
        // CurrentPage / TotalPages ont pu être posés en XAML avant que
        // le template existe — les boutons sont construits ici, pas
        // avant (les boutons n'existent pas tant que le panneau
        // n'existe pas, RA6.4).
        RebuildButtons();
    }

    // BorderBrush / BorderThickness sont héritées de Control (pas de
    // callback possible) : on passe par OnPropertyChanged pour
    // reconstruire les boutons quand elles changent (chaque bouton
    // de page copie ces deux valeurs, voir CreatePageButton).
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == BorderBrushProperty || e.Property == BorderThicknessProperty)
            RebuildButtons();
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

    #endregion

    #region Template

    private Controls.ControlTemplate BuildTemplate()
    {
        // Grille racine : fond Transparent (pas null) pour que toute
        // sa surface existe visuellement (RA7.1 — ici les clics sont
        // sur les boutons, mais une grille sans fond ne se mesure pas
        // pareil dans certains parents).
        FrameworkElementFactory grid = new(typeof(Controls.Grid));
        grid.Name = "rootGrid";
        grid.SetValue(Controls.Grid.BackgroundProperty, Media.Brushes.Transparent);
        grid.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Left);
        grid.SetValue(FrameworkElement.VerticalAlignmentProperty, WPF.VerticalAlignment.Center);

        // Border interne : cadre de la barre (fond = Background du
        // contrôle, coins = CornerRadius). C'est aussi la couche qui
        // porte le néon (RA8.1).
        FrameworkElementFactory glowBorder = new(typeof(Controls.Border));
        glowBorder.Name = "glowBorder";
        glowBorder.SetValue(Controls.Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(Background)) { RelativeSource = RelativeSource.TemplatedParent });
        glowBorder.SetValue(Controls.Border.CornerRadiusProperty,
            new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = RelativeSource.TemplatedParent });
        glowBorder.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Left);
        glowBorder.SetValue(FrameworkElement.VerticalAlignmentProperty, WPF.VerticalAlignment.Center);

        // Panneau des boutons : rempli en code (RebuildButtons), pas
        // en XAML — le nombre de boutons dépend de TotalPages et de
        // MaxVisiblePages, qui changent.
        FrameworkElementFactory buttonsPanel = new(typeof(Controls.StackPanel));
        buttonsPanel.Name = "buttonsPanel";
        buttonsPanel.SetValue(Controls.StackPanel.OrientationProperty, Orientation.Horizontal);
        buttonsPanel.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Left);
        buttonsPanel.SetValue(FrameworkElement.VerticalAlignmentProperty, WPF.VerticalAlignment.Center);
        buttonsPanel.SetValue(FrameworkElement.MarginProperty, new Thickness(4));

        glowBorder.AppendChild(buttonsPanel);
        grid.AppendChild(glowBorder);

        Controls.ControlTemplate template = new(typeof(PaginationCustom));
        template.VisualTree = grid;

        // Désactivé : contrôle estompé (comme RadioButtonCustom).
        Trigger disabledTrigger = new()
        {
            Property = UIElement.IsEnabledProperty,
            Value = false
        };
        disabledTrigger.Setters.Add(new Setter
        {
            Property = UIElement.OpacityProperty,
            TargetName = "rootGrid",
            Value = 0.5
        });
        template.Triggers.Add(disabledTrigger);

        return template;
    }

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
            new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FF00D1FF")));

    private Brush EffectiveSelectedForeground() =>
        ResolveBrush(SelectedForeground, Media.Brushes.Black);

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

        int max = Math.Max(3, MaxVisiblePages);
        if (total <= max)
        {
            for (int p = 1; p <= total; p++) pages.Add(p);
            return pages;
        }

        int middle = max - 2; // numéros entre le premier et le dernier
        int start = CurrentPage - middle / 2;
        int end = start + middle - 1;
        if (start < 2)
        {
            start = 2;
            end = start + middle - 1;
        }
        if (end > total - 1)
        {
            end = total - 1;
            start = end - middle + 1;
        }

        pages.Add(1);
        if (start > 2) pages.Add(null); // « … » après le 1
        for (int p = start; p <= end; p++) pages.Add(p);
        if (end < total - 1) pages.Add(null); // « … » avant le dernier
        pages.Add(total);
        return pages;
    }

    // Reconstruit tous les boutons (navigation + numéros + « … »).
    // Appelée au OnApplyTemplate et à chaque changement de page,
    // de TotalPages, de visibilité des boutons ou de couleurs.
    private void RebuildButtons()
    {
        // Template pas encore appliqué (propriété posée en XAML
        // pendant le parsing, RA6.1 / RA6.4) : rien à dessiner pour
        // l'instant, le OnApplyTemplate s'en occupera.
        if (_buttonsPanel == null) return;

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

        // TotalPages = 0 : aucune page, aucun bouton (voir le
        // commentaire de classe).
        if (TotalPages < 1) return;

        double spacing = Math.Max(0.0, ButtonSpacing);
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
            AddButton(CreateNavButton("«", "Première page", 1, isFirstPage));
        }
        if (ShowPreviousNextButtons)
        {
            AddButton(CreateNavButton("‹", "Page précédente", CurrentPage - 1, isFirstPage));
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
            AddButton(CreateNavButton("›", "Page suivante", CurrentPage + 1, isLastPage));
        }
        if (ShowFirstLastButtons)
        {
            AddButton(CreateNavButton("»", "Dernière page", TotalPages, isLastPage));
        }

        // Pas d'espacement après le dernier bouton.
        if (lastIndex >= 0 && _buttonsPanel.Children[lastIndex] is FrameworkElement last)
        {
            last.Margin = new Thickness(0);
        }
    }

    // Un bouton de navigation : «, ‹, › ou ». Désactivé aux
    // extrémités (Premier / Précédent à la page 1, Suivant / Dernier
    // à la dernière page). Le clic va à la page cible (bornée par
    // le callback de CurrentPage, donc jamais hors bornes).
    private Controls.Button CreateNavButton(string text, string toolTip, int targetPage, bool disabled)
    {
        Controls.Button button = CreateBaseButton(text);
        button.ToolTip = toolTip;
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
        button.ToolTip = "Page " + page.ToString(CultureInfo.InvariantCulture);
        button.Tag = page;
        bool selected = page == CurrentPage;
        button.Background = selected ? EffectiveSelectedBackground() : (Background ?? Media.Brushes.White);
        button.Foreground = selected ? EffectiveSelectedForeground() : (Foreground ?? Media.Brushes.Black);
        button.Click += PageButton_Click;
        button.PreviewKeyDown += PageButton_PreviewKeyDown;
        return button;
    }

    // Les « … » : un bouton désactivé, sans bordure ni fond, juste
    // le marqueur visuel (on ne clique pas dessus).
    private Controls.Button CreateEllipsisButton()
    {
        Controls.Button button = CreateBaseButton("…");
        button.ToolTip = "Pages masquées";
        button.IsEnabled = false;
        button.Background = Media.Brushes.Transparent;
        button.BorderBrush = Media.Brushes.Transparent;
        button.BorderThickness = new Thickness(0);
        // Pas de handler : désactivé, il ne se passe rien au clic.
        return button;
    }

    // Base commune à tous les boutons : taille, template, bordure
    // (copiée du contrôle : BorderBrush / BorderThickness héritées,
    // #FFABADB3 / 1 par défaut — voir le constructeur).
    private Controls.Button CreateBaseButton(string text)
    {
        Controls.Button button = new()
        {
            Content = text,
            MinWidth = 32,
            Height = 32,
            Padding = new Thickness(4, 0, 4, 0),
            FontWeight = FontWeights.SemiBold,
            Template = PageButtonTemplate(),
            BorderBrush = BorderBrush ?? Media.Brushes.Transparent,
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
            CurrentPage = targetPage; // borné par le callback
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

        switch (key)
        {
            case Key.Left:
            case Key.Up:
                if (CurrentPage > 1) CurrentPage--;
                return true;
            case Key.Right:
            case Key.Down:
                if (CurrentPage < TotalPages) CurrentPage++;
                return true;
            case Key.Home:
                CurrentPage = 1;
                return true;
            case Key.End:
                CurrentPage = TotalPages;
                return true;
            default:
                return false;
        }
    }

    #endregion
}
