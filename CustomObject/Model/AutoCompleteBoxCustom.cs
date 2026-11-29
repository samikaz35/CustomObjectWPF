// CustomObjectWPF — AutoCompleteBoxCustom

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
/// Mode de filtrage des suggestions (voir FilterMode).
/// </summary>
public enum AutoCompleteFilterMode
{
    /// <summary>La suggestion doit commencer par le texte tapé.</summary>
    StartsWith,
    /// <summary>La suggestion doit contenir le texte tapé (défaut).</summary>
    Contains
}

/// <summary>
/// Arguments de l'événement SuggestionSelected (AutoCompleteBoxCustom)
/// et SuggestionChosen (SearchBoxCustom) : la suggestion choisie.
/// (Même forme que ColorChangedEventArgs dans ColorPickerCustom.)
/// </summary>
public class SuggestionSelectedEventArgs : RoutedEventArgs
{
    public SuggestionSelectedEventArgs(RoutedEvent routedEvent, object? suggestion)
        : base(routedEvent)
    {
        Suggestion = suggestion;
    }

    /// <summary>L'élément choisi dans la liste des suggestions (tel quel, pas son texte).</summary>
    public object? Suggestion { get; }
}

public delegate void SuggestionSelectedEventHandler(object sender, SuggestionSelectedEventArgs e);

/// <summary>
/// Champ de saisie avec suggestions pendant qu'on tape : un TextBox
/// classique (il hérite de TextBox, comme SearchBoxCustom) avec une
/// liste de suggestions en Popup en dessous, filtrée à chaque frappe
/// (insensible à la casse). Flèches Haut/Bas pour naviguer, Entrée
/// pour choisir, Échap pour fermer, clic sur une suggestion pour la
/// choisir (Text = la suggestion, Popup fermée, événement
/// SuggestionSelected levé).
///
/// CHOIX DE DESIGN (documenté, voir aussi API.md) : on hérite du
/// TextBox WPF, PAS de TextBoxCustom et PAS d'un wrapper Control
/// autour d'un TextBox interne. Text, curseur, sélection, copier /
/// coller et clavier viennent gratis de la classe de base (RA4.1) ;
/// un wrapper devrait re-synchroniser Text, focus et sélection à la
/// main et dupliquerait le comportement du TextBox. Précédent :
/// SearchBoxCustom hérite aussi du TextBox WPF.
///
/// NOTE (RA4.5.a) — propriétés volontairement ABSENTES :
/// - Pas de SelectedItem : le choix devient le Text du champ ; on
///   récupère la suggestion choisie (l'objet, pas juste son texte)
///   via l'événement SuggestionSelected (e.Suggestion).
/// - Pas de IsEditable : le champ est toujours éditable, c'est un
///   TextBox (un mode lecture seule n'aurait pas de sens ici).
/// - Pas d'événement Search : Entrée CHOISIT une suggestion, elle ne
///   lance pas de recherche. Pour lancer une recherche au choix,
///   attache ton action à SuggestionSelected.
/// - Pas de bouton effacer (X) : la frappe + Échap suffisent ; pour
///   vider, Text = "" en code.
/// - Pas de CornerRadius sur les lignes de suggestions : elles
///   suivent le CornerRadius du champ (comme la liste du ComboBox).
/// </summary>
public class AutoCompleteBoxCustom : Controls.TextBox
{
    #region Dependency Properties

    /// <summary>
    /// La liste des éléments à proposer. Chaque élément est affiché
    /// via DisplayMemberPath (si défini) ou ToString().
    /// </summary>
    public static readonly DependencyProperty ItemsSourceProperty =
        DependencyProperty.Register(
            nameof(ItemsSource),
            typeof(System.Collections.IEnumerable),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(null, OnItemsSourceChanged));

    private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is AutoCompleteBoxCustom box) box.RefreshSuggestions();
    }

    /// <summary>
    /// Nom de la propriété à afficher pour chaque élément
    /// (ex. "Nom"). null (défaut) = ToString() de l'élément.
    /// (Comme DisplayMemberPath du ComboBoxCustom.)
    /// </summary>
    public static readonly DependencyProperty DisplayMemberPathProperty =
        DependencyProperty.Register(
            nameof(DisplayMemberPath),
            typeof(string),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(null, OnDisplayMemberPathChanged));

    private static void OnDisplayMemberPathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is AutoCompleteBoxCustom box) box.RefreshSuggestions();
    }

    /// <summary>
    /// Comment le texte tapé filtre les suggestions : Contains
    /// (défaut : la suggestion contient le texte) ou StartsWith
    /// (la suggestion commence par le texte). Insensible à la casse.
    /// </summary>
    public static readonly DependencyProperty FilterModeProperty =
        DependencyProperty.Register(
            nameof(FilterMode),
            typeof(AutoCompleteFilterMode),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(AutoCompleteFilterMode.Contains, OnFilterChanged));

    private static void OnFilterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is AutoCompleteBoxCustom box) box.RefreshSuggestions();
    }

    /// <summary>
    /// Nombre max de suggestions affichées. 0 (défaut) = pas de limite.
    /// Un nombre négatif est traité comme 0 (pas de limite).
    /// </summary>
    public static readonly DependencyProperty MaxSuggestionsProperty =
        DependencyProperty.Register(
            nameof(MaxSuggestions),
            typeof(int),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(0, OnFilterChanged));

    /// <summary>
    /// La liste de suggestions est-elle ouverte ? (lecture/écriture
    /// en code/XAML, comme IsDropDownOpen du ComboBoxCustom.)
    /// La Popup s'ouvre toute seule quand il y a des suggestions
    /// pendant qu'on tape ; la mettre à vrai sans suggestion ne
    /// montre qu'une liste vide.
    /// </summary>
    public static readonly DependencyProperty IsDropDownOpenProperty =
        DependencyProperty.Register(
            nameof(IsDropDownOpen),
            typeof(bool),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(false));

    /// <summary>
    /// Hauteur max de la liste de suggestions (au-delà, elle défile).
    /// Défaut : 200. (Comme MaxDropDownHeight du ComboBoxCustom.)
    /// </summary>
    public static readonly DependencyProperty MaxDropDownHeightProperty =
        DependencyProperty.Register(
            nameof(MaxDropDownHeight),
            typeof(double),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(200.0));

    /// <summary>
    /// Coins arrondis du champ (et de la liste). 0 = rectangle vif.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(new CornerRadius(10)));

    /// <summary>
    /// Couleur de la bordure quand le champ a le focus (clavier).
    /// null (défaut) = garde BorderBrush.
    /// </summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty =
        DependencyProperty.Register(
            nameof(FocusedBorderBrush),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Texte d'aide affiché quand le champ est vide
    /// (ex. "Tape une ville...").
    /// </summary>
    public static readonly DependencyProperty WatermarkProperty =
        DependencyProperty.Register(
            nameof(Watermark),
            typeof(string),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata("Tape pour chercher..."));

    /// <summary>
    /// Couleur du texte d'aide. Défaut : gris #FF808080.
    /// </summary>
    public static readonly DependencyProperty WatermarkColorProperty =
        DependencyProperty.Register(
            nameof(WatermarkColor),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FF808080"))));

    /// <summary>
    /// Fond d'une suggestion dans la liste. Défaut : blanc.
    /// </summary>
    public static readonly DependencyProperty SuggestionBackgroundProperty =
        DependencyProperty.Register(
            nameof(SuggestionBackground),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(Media.Brushes.White));

    /// <summary>
    /// Couleur du texte d'une suggestion dans la liste. Défaut : noir.
    /// </summary>
    public static readonly DependencyProperty SuggestionForegroundProperty =
        DependencyProperty.Register(
            nameof(SuggestionForeground),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(Media.Brushes.Black));

    /// <summary>
    /// Fond de la suggestion surlignée (flèches / souris) dans la
    /// liste. Défaut : cyan #FF00D1FF (comme la sélection du
    /// ComboBoxCustom, lisible sur fond blanc).
    /// </summary>
    public static readonly DependencyProperty SelectedSuggestionBackgroundProperty =
        DependencyProperty.Register(
            nameof(SelectedSuggestionBackground),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF"))));

    /// <summary>
    /// Couleur du texte de la suggestion surlignée dans la liste.
    /// Défaut : noir (lisible sur le fond cyan).
    /// </summary>
    public static readonly DependencyProperty SelectedSuggestionForegroundProperty =
        DependencyProperty.Register(
            nameof(SelectedSuggestionForeground),
            typeof(Brush),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(Media.Brushes.Black));

    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(AutoCompleteBoxCustom),
            new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is AutoCompleteBoxCustom box) box.RefreshNeon();
    }
    #endregion

    #region Propriétés

    public System.Collections.IEnumerable ItemsSource
    {
        get => (System.Collections.IEnumerable)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public string DisplayMemberPath
    {
        get => (string)GetValue(DisplayMemberPathProperty);
        set => SetValue(DisplayMemberPathProperty, value);
    }

    public AutoCompleteFilterMode FilterMode
    {
        get => (AutoCompleteFilterMode)GetValue(FilterModeProperty);
        set => SetValue(FilterModeProperty, value);
    }

    public int MaxSuggestions
    {
        get => (int)GetValue(MaxSuggestionsProperty);
        set => SetValue(MaxSuggestionsProperty, value);
    }

    public bool IsDropDownOpen
    {
        get => (bool)GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    public double MaxDropDownHeight
    {
        get => (double)GetValue(MaxDropDownHeightProperty);
        set => SetValue(MaxDropDownHeightProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public Brush FocusedBorderBrush
    {
        get => (Brush)GetValue(FocusedBorderBrushProperty);
        set => SetValue(FocusedBorderBrushProperty, value);
    }

    public string Watermark
    {
        get => (string)GetValue(WatermarkProperty);
        set => SetValue(WatermarkProperty, value);
    }

    public Brush WatermarkColor
    {
        get => (Brush)GetValue(WatermarkColorProperty);
        set => SetValue(WatermarkColorProperty, value);
    }

    public Brush SuggestionBackground
    {
        get => (Brush)GetValue(SuggestionBackgroundProperty);
        set => SetValue(SuggestionBackgroundProperty, value);
    }

    public Brush SuggestionForeground
    {
        get => (Brush)GetValue(SuggestionForegroundProperty);
        set => SetValue(SuggestionForegroundProperty, value);
    }

    public Brush SelectedSuggestionBackground
    {
        get => (Brush)GetValue(SelectedSuggestionBackgroundProperty);
        set => SetValue(SelectedSuggestionBackgroundProperty, value);
    }

    public Brush SelectedSuggestionForeground
    {
        get => (Brush)GetValue(SelectedSuggestionForegroundProperty);
        set => SetValue(SelectedSuggestionForegroundProperty, value);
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

    #region Champs

    private Popup? _popup;
    private Controls.ListBox? _listBox;
    private Border? _glowBorder;

    // Suggestions filtrées (la ListBox est liée à cette collection
    // en code, dans OnApplyTemplate — pas en XAML, parce qu'elle
    // est interne au contrôle).
    private readonly ObservableCollection<object> _suggestions = new();

    // Vrai pendant qu'on pose le Text du choix (ChooseSuggestion) :
    // évite que OnTextChanged relance le filtre et rouvre la Popup.
    private bool _isChoosing;

    // Dernière position du contrôle à l'écran (pour faire suivre la liste).
    private Point _dernierePosition;

    #endregion

    #region Constructeur

    public AutoCompleteBoxCustom()
    {
        // Mêmes défauts classiques que les autres champs (fond blanc,
        // bordure grise, taille de base). Posés avec SetCurrentValue :
        // un Style ou une valeur en XAML reprend le dessus normalement.
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        SetCurrentValue(BorderBrushProperty, new SolidColorBrush(
            (Color)ColorConverter.ConvertFromString("#FFABADB3")));
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));
        SetCurrentValue(MinWidthProperty, 200.0);
        SetCurrentValue(MinHeightProperty, 32.0);
        SetCurrentValue(PaddingProperty, new Thickness(8, 2, 8, 2));
        SetCurrentValue(VerticalContentAlignmentProperty, VerticalAlignment.Center);
        // Texte noir par défaut : le fond du champ est blanc par défaut,
        // donc le texte doit être sombre, sinon il est invisible dans
        // une fenêtre sombre (Foreground clair hérité sur fond blanc).
        // Posé avec SetValue (valeur locale) : SetCurrentValue perd
        // contre l'héritage. Un attribut en XAML reprend le dessus
        // (posé après le constructeur) ; un Setter de Style, non.
        SetValue(ForegroundProperty, Media.Brushes.Black);

        Template = BuildTemplate();
        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }

    #endregion

    #region Néon (lueur sur la bordure, texte net)

    // La lueur est appliquée sur la bordure du champ ("glowBorder"),
    // PAS sur le contrôle entier : le texte reste net (sinon ClearType
    // désactivé + flou).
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

    #region Suggestions : filtrage et choix

    /// <summary>
    /// Texte à afficher pour un élément : la propriété DisplayMemberPath
    /// si elle est définie, sinon ToString().
    /// (Comme GetDisplayText du ComboBoxCustom.)
    /// </summary>
    private string GetDisplayText(object? item)
    {
        if (item == null) return string.Empty;
        if (!string.IsNullOrEmpty(DisplayMemberPath))
        {
            object? value = item.GetType().GetProperty(DisplayMemberPath)?.GetValue(item);
            return value?.ToString() ?? string.Empty;
        }
        return item.ToString() ?? string.Empty;
    }

    private bool MatchesFilter(object item, string filtre)
    {
        if (string.IsNullOrEmpty(filtre)) return true;
        string texte = GetDisplayText(item);
        return FilterMode == AutoCompleteFilterMode.StartsWith
            ? texte.StartsWith(filtre, StringComparison.OrdinalIgnoreCase)
            : texte.IndexOf(filtre, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    /// <summary>
    /// Refiltre les suggestions sur le texte courant et ouvre / ferme
    /// la Popup. Champ vide = toutes les suggestions (jusqu'à
    /// MaxSuggestions) : on voit les choix dès le focus, comme la
    /// liste éditable du ComboBoxCustom. La Popup ne s'ouvre que
    /// quand le champ a le focus (sinon, un ItemsSource posé en XAML
    /// l'ouvrirait au chargement de la fenêtre).
    /// </summary>
    private void RefreshSuggestions()
    {
        if (_listBox == null) return;

        _suggestions.Clear();
        if (ItemsSource != null)
        {
            string filtre = Text ?? string.Empty;
            int limite = MaxSuggestions <= 0 ? int.MaxValue : MaxSuggestions;
            foreach (object? item in ItemsSource)
            {
                if (item == null) continue;
                if (_suggestions.Count >= limite) break;
                if (MatchesFilter(item, filtre)) _suggestions.Add(item);
            }
        }

        // Surbrillance : la première suggestion (Entrée la choisit
        // directement, sans flèche).
        _listBox.SelectedIndex = _suggestions.Count > 0 ? 0 : -1;

        if (IsKeyboardFocusWithin || IsFocused)
        {
            IsDropDownOpen = _suggestions.Count > 0;
        }
        else if (_suggestions.Count == 0)
        {
            IsDropDownOpen = false;
        }
    }

    private object? FirstSuggestion()
    {
        return _suggestions.Count > 0 ? _suggestions[0] : null;
    }

    private void MoveHighlight(int delta)
    {
        if (_listBox == null || _suggestions.Count == 0) return;
        int suivant = _listBox.SelectedIndex + delta;
        if (suivant < 0) suivant = 0;
        if (suivant > _suggestions.Count - 1) suivant = _suggestions.Count - 1;
        _listBox.SelectedIndex = suivant;
        _listBox.ScrollIntoView(_listBox.SelectedItem);
    }

    /// <summary>
    /// Choisit une suggestion : Text = son texte, curseur à la fin,
    /// Popup fermée, événement SuggestionSelected levé avec l'objet
    /// choisi (e.Suggestion). Le focus revient dans le champ (après
    /// un clic dans la Popup, il était dans la liste).
    /// </summary>
    private void ChooseSuggestion(object? suggestion)
    {
        if (suggestion == null) return;
        _isChoosing = true;
        Text = GetDisplayText(suggestion);
        CaretIndex = Text.Length;
        _isChoosing = false;
        IsDropDownOpen = false;
        Focus();
        RaiseEvent(new SuggestionSelectedEventArgs(SuggestionSelectedEvent, suggestion));
    }

    #endregion

    #region Template et événements

    /// <summary>
    /// Événement levé quand on choisit une suggestion (clic, ou
    /// Entrée sur la suggestion surlignée). e.Suggestion = l'objet
    /// choisi (tel quel) ; le Text du champ vaut déjà son texte.
    /// </summary>
    public static readonly RoutedEvent SuggestionSelectedEvent = EventManager.RegisterRoutedEvent(
        nameof(SuggestionSelected), RoutingStrategy.Bubble, typeof(SuggestionSelectedEventHandler), typeof(AutoCompleteBoxCustom));

    public event SuggestionSelectedEventHandler SuggestionSelected
    {
        add => AddHandler(SuggestionSelectedEvent, value);
        remove => RemoveHandler(SuggestionSelectedEvent, value);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // On se désabonne d'abord (sécurité si le template est réappliqué).
        if (_popup != null) { _popup.Opened -= Popup_Opened; _popup.Closed -= Popup_Closed; }
        if (_listBox != null)
        {
            _listBox.PreviewMouseLeftButtonUp -= ListBox_PreviewMouseLeftButtonUp;
            _listBox.KeyDown -= ListBox_KeyDown;
        }

        _popup = Template.FindName("popup", this) as Popup;
        _listBox = Template.FindName("listBox", this) as Controls.ListBox;
        _glowBorder = Template.FindName("glowBorder", this) as Border;

        if (_popup != null)
        {
            _popup.PlacementTarget = this;
            _popup.Opened += Popup_Opened;
            _popup.Closed += Popup_Closed;
        }
        if (_listBox != null)
        {
            _listBox.ItemsSource = _suggestions;
            _listBox.PreviewMouseLeftButtonUp += ListBox_PreviewMouseLeftButtonUp;
            _listBox.KeyDown += ListBox_KeyDown;
            // Style des lignes : couleurs de ce contrôle-ci
            // (Source = this) — la liste est dans un Popup, un
            // FindAncestor ne traverserait pas sa frontière.
            _listBox.ItemContainerStyle = BuildSuggestionItemStyle();
        }

        RefreshSuggestions();
        RefreshNeon();
    }

    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);
        RefreshSuggestions();
    }

    protected override void OnTextChanged(TextChangedEventArgs e)
    {
        base.OnTextChanged(e);
        if (_isChoosing) return;
        RefreshSuggestions();
    }

    // Clavier (RA4.3 : on passe par PreviewKeyDown pour devancer la
    // base — sinon Entrée / Échap agiraient après elle). La base
    // TextBox ne gère ni Haut/Bas ni Échap ici, mais le Preview
    // garantit que le choix (Entrée) ne tombe pas dans un TextChanged
    // / une validation avant d'avoir fermé la Popup.
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (e.Handled) return;

        if (IsDropDownOpen)
        {
            if (e.Key == Key.Down)
            {
                MoveHighlight(1);
                e.Handled = true;
            }
            else if (e.Key == Key.Up)
            {
                MoveHighlight(-1);
                e.Handled = true;
            }
            else if (e.Key == Key.Enter)
            {
                ChooseSuggestion(_listBox?.SelectedItem ?? FirstSuggestion());
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                IsDropDownOpen = false;
                e.Handled = true;
            }
        }
        else if (e.Key == Key.Down)
        {
            // Liste fermée : Bas rouvre les suggestions s'il y en a.
            RefreshSuggestions();
            if (_suggestions.Count > 0)
            {
                IsDropDownOpen = true;
                e.Handled = true;
            }
        }
    }

    // Clic dans la liste : si c'est sur un élément, on le choisit
    // (la sélection est déjà posée par le clic). Un clic dans le vide
    // (sous les éléments) ne choisit rien et ne ferme pas.
    private void ListBox_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_listBox == null) return;
        DependencyObject? clicked = e.OriginalSource as DependencyObject;
        if (clicked != null && ItemsControl.ContainerFromElement(_listBox, clicked) != null)
        {
            ChooseSuggestion(_listBox.SelectedItem);
        }
    }

    // Entrée = choisir la sélection, Échap = fermer sans changer
    // (quand le focus est dans la liste, après un clic dedans).
    private void ListBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            ChooseSuggestion(_listBox?.SelectedItem ?? FirstSuggestion());
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            IsDropDownOpen = false;
            Focus();
            e.Handled = true;
        }
    }

    // La liste doit suivre le champ quand on défile (un Popup ne le
    // fait pas tout seul : c'est une fenêtre à part). On surveille
    // la position tant que la liste est ouverte.
    // (Même principe que SuivreCible du ComboBoxCustom.)
    private void Popup_Opened(object? sender, EventArgs e)
    {
        _dernierePosition = PointToScreen(new Point(0, 0));
        LayoutUpdated += SuivreCible;
    }

    private void Popup_Closed(object? sender, EventArgs e)
    {
        LayoutUpdated -= SuivreCible;
    }

    private void SuivreCible(object? sender, EventArgs e)
    {
        if (_popup == null || !_popup.IsOpen) return;

        Point position = PointToScreen(new Point(0, 0));
        if (position != _dernierePosition)
        {
            _dernierePosition = position;
            // Force le Popup à se repositionner sous son champ : on
            // bouge le décalage de 1 px puis on le remet (sans clignotement).
            double decalage = _popup.HorizontalOffset;
            _popup.HorizontalOffset = decalage + 1;
            _popup.HorizontalOffset = decalage;
        }
    }

    // Style des lignes de suggestions : même principe que la liste du
    // ComboBoxCustom (Border + ContentPresenter + trigger de
    // sélection), mais les couleurs viennent de CE contrôle-ci
    // (Source = this).
    private Style BuildSuggestionItemStyle()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        Style style = new(typeof(Controls.ListBoxItem));
        style.Setters.Add(new Setter(Controls.ListBoxItem.BackgroundProperty,
            new WPF.Data.Binding(nameof(SuggestionBackground)) { Source = this }));
        style.Setters.Add(new Setter(Controls.ListBoxItem.BorderBrushProperty,
            new WPF.Data.Binding(nameof(SuggestionBackground)) { Source = this }));
        style.Setters.Add(new Setter(Controls.ListBoxItem.BorderThicknessProperty,
            new Thickness(1)));
        style.Setters.Add(new Setter(Controls.ListBoxItem.PaddingProperty,
            new Thickness(8, 6, 8, 6)));
        style.Setters.Add(new Setter(Controls.ListBoxItem.MarginProperty,
            new Thickness(0, 0, 0, 4)));
        style.Setters.Add(new Setter(Controls.ListBoxItem.HorizontalContentAlignmentProperty,
            WPF.HorizontalAlignment.Stretch));
        style.Setters.Add(new Setter(Controls.Control.ForegroundProperty,
            new WPF.Data.Binding(nameof(SuggestionForeground)) { Source = this }));

        Controls.ControlTemplate itemTemplate = new(typeof(Controls.ListBoxItem));

        FrameworkElementFactory itemBorder = new(typeof(Controls.Border));
        itemBorder.Name = "itemBorder";
        itemBorder.SetBinding(
            Controls.Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
        itemBorder.SetBinding(
            Controls.Border.BorderBrushProperty,
            new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
        itemBorder.SetBinding(
            Controls.Border.BorderThicknessProperty,
            new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });
        // Les lignes suivent le CornerRadius du champ (comme le cadre
        // de la liste) : fini le rectangle dans le rectangle.
        itemBorder.SetBinding(
            Controls.Border.CornerRadiusProperty,
            new WPF.Data.Binding(nameof(CornerRadius)) { Source = this });
        itemBorder.SetBinding(
            Controls.Border.PaddingProperty,
            new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });

        FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
        presenter.SetBinding(
            Controls.ContentPresenter.ContentProperty,
            new WPF.Data.Binding("Content") { RelativeSource = templatedParent });
        presenter.SetBinding(
            Controls.ContentPresenter.ContentTemplateProperty,
            new WPF.Data.Binding("ContentTemplate") { RelativeSource = templatedParent });
        presenter.SetBinding(
            Controls.ContentPresenter.ContentTemplateSelectorProperty,
            new WPF.Data.Binding("ContentTemplateSelector") { RelativeSource = templatedParent });
        presenter.SetBinding(
            Controls.ContentPresenter.HorizontalAlignmentProperty,
            new WPF.Data.Binding(nameof(HorizontalContentAlignment)) { RelativeSource = templatedParent });
        presenter.SetValue(
            Controls.ContentPresenter.VerticalAlignmentProperty,
            VerticalAlignment.Center);

        itemBorder.AppendChild(presenter);
        itemTemplate.VisualTree = itemBorder;

        // Survolé : fond bleu très clair + texte noir. Le texte DOIT
        // devenir noir : sinon un texte blanc resterait blanc sur le
        // fond clair du survol = illisible. La sélection gagne
        // toujours sur le survol (trigger ajouté après).
        Trigger hoverTrigger = new()
        {
            Property = UIElement.IsMouseOverProperty,
            Value = true
        };
        hoverTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "itemBorder",
            Value = new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FFE5F1FB"))
        });
        hoverTrigger.Setters.Add(new Setter
        {
            Property = Controls.Control.ForegroundProperty,
            Value = Media.Brushes.Black
        });
        itemTemplate.Triggers.Add(hoverTrigger);

        // Sélectionné (surligné) : fond + texte pilotés par les
        // propriétés du contrôle (cyan + texte noir par défaut).
        Trigger selectedTrigger = new()
        {
            Property = Controls.ListBoxItem.IsSelectedProperty,
            Value = true
        };
        selectedTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "itemBorder",
            Value = new WPF.Data.Binding(nameof(SelectedSuggestionBackground)) { Source = this }
        });
        selectedTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BorderBrushProperty,
            TargetName = "itemBorder",
            Value = new WPF.Data.Binding(nameof(SelectedSuggestionBackground)) { Source = this }
        });
        selectedTrigger.Setters.Add(new Setter
        {
            Property = Controls.Control.ForegroundProperty,
            Value = new WPF.Data.Binding(nameof(SelectedSuggestionForeground)) { Source = this }
        });
        itemTemplate.Triggers.Add(selectedTrigger);

        style.Setters.Add(new Setter(Controls.Control.TemplateProperty, itemTemplate));

        return style;
    }

    /// <summary>
    /// Largeur désirée : si le conteneur ne donne pas de largeur
    /// (Canvas, colonne Auto, StackPanel...), la largeur désirée
    /// serait celle du texte et le champ grandirait à chaque lettre
    /// tapée. On plafonne à MinWidth (200 par défaut) : le champ
    /// garde sa taille et le texte défile dedans, comme un TextBox
    /// classique dans une grille.
    /// </summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        Size size = base.MeasureOverride(availableSize);

        if (double.IsInfinity(availableSize.Width))
        {
            size.Width = MinWidth;
        }
        return size;
    }

    #endregion

    #region Template

    private Controls.ControlTemplate BuildTemplate()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        // Grille racine : DEUX couches superposées.
        // - "glowBorder" : le fond + la bordure du champ (c'est elle
        //   qui porte la lueur néon).
        // - "grid" : le contenu (texte d'aide + texte), SANS effet
        //   -> reste net et lisible.
        // - "popup" : la liste de suggestions (fenêtre flottante, ne
        //   prend pas de place dans la mise en page).
        FrameworkElementFactory rootGrid = new(typeof(Controls.Grid));
        rootGrid.Name = "fieldGrid";

        FrameworkElementFactory border = new(typeof(Controls.Border));
        border.Name = "glowBorder";
        border.SetBinding(
            Controls.Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
        border.SetBinding(
            Controls.Border.BorderBrushProperty,
            new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
        border.SetBinding(
            Controls.Border.BorderThicknessProperty,
            new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });
        border.SetBinding(
            Controls.Border.CornerRadiusProperty,
            new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });

        // Grille de contenu : le texte. Marge = le Padding du
        // contrôle (rien ne touche les coins arrondis).
        FrameworkElementFactory grid = new(typeof(Controls.Grid));
        grid.SetBinding(
            FrameworkElement.MarginProperty,
            new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });

        // Texte d'aide : visible seulement quand le champ est vide
        // (trigger sur Text = ""). Ne capte pas les clics : on peut
        // cliquer "à travers" pour mettre le focus dans le champ.
        FrameworkElementFactory watermark = new(typeof(Controls.TextBlock));
        watermark.Name = "watermark";
        watermark.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        watermark.SetValue(UIElement.IsHitTestVisibleProperty, false);
        watermark.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        // Toujours un peu transparente (0,6), comme un vrai placeholder :
        // la couleur se choisit avec WatermarkColor, la transparence est fixe.
        watermark.SetValue(UIElement.OpacityProperty, 0.6);
        watermark.SetBinding(
            Controls.TextBlock.TextProperty,
            new WPF.Data.Binding(nameof(Watermark)) { RelativeSource = templatedParent });
        watermark.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            new WPF.Data.Binding(nameof(WatermarkColor)) { RelativeSource = templatedParent });
        watermark.SetBinding(
            Controls.TextBlock.FontSizeProperty,
            new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });
        // Aligné avec le curseur : le texte est décalé d'un Padding vers
        // la droite (le champ applique son Padding deux fois : une fois
        // par la marge du modèle, une fois en interne), alors que le
        // watermark n'en a qu'un. On lui ajoute donc un Padding à gauche
        // égal au Padding du champ, sinon le curseur tombe au milieu de
        // la première lettre du texte d'aide.
        watermark.SetBinding(
            Controls.TextBlock.PaddingProperty,
            new WPF.Data.Binding("Padding.Left")
            {
                RelativeSource = templatedParent,
                Converter = new DoubleToLeftMarginConverter()
            });

        // PART_ContentHost : partie obligatoire de TextBoxBase.
        // C'est ce ScrollViewer qui affiche et édite le texte.
        FrameworkElementFactory scroll = new(typeof(Controls.ScrollViewer));
        scroll.Name = "PART_ContentHost";
        scroll.SetValue(FrameworkElement.FocusableProperty, false);

        grid.AppendChild(watermark);
        grid.AppendChild(scroll);
        rootGrid.AppendChild(border);
        rootGrid.AppendChild(grid);

        // La liste de suggestions : une Popup (fenêtre flottante) avec
        // un ListBox dedans. StaysOpen=false : un clic ailleurs la ferme.
        FrameworkElementFactory popup = new(typeof(Popup));
        popup.Name = "popup";
        popup.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup.SetValue(Popup.VerticalOffsetProperty, 2.0);
        popup.SetValue(Popup.StaysOpenProperty, false);
        popup.SetValue(Popup.AllowsTransparencyProperty, true);
        popup.SetBinding(
            Popup.WidthProperty,
            new WPF.Data.Binding(nameof(ActualWidth)) { RelativeSource = templatedParent });
        popup.SetBinding(
            Popup.IsOpenProperty,
            new WPF.Data.Binding(nameof(IsDropDownOpen))
            {
                RelativeSource = templatedParent,
                Mode = WPF.Data.BindingMode.TwoWay
            });

        FrameworkElementFactory dropBorder = new(typeof(Controls.Border));
        dropBorder.SetBinding(
            Controls.Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(SuggestionBackground)) { RelativeSource = templatedParent });
        dropBorder.SetValue(Controls.Border.BorderBrushProperty, new SolidColorBrush(
            (Color)ColorConverter.ConvertFromString("#FFABADB3")));
        dropBorder.SetValue(Controls.Border.BorderThicknessProperty, new Thickness(1));
        dropBorder.SetBinding(
            Controls.Border.CornerRadiusProperty,
            new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });

        FrameworkElementFactory listBox = new(typeof(Controls.ListBox));
        listBox.Name = "listBox";
        listBox.SetValue(Controls.Control.BackgroundProperty, Media.Brushes.Transparent);
        listBox.SetBinding(
            Controls.Control.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        listBox.SetBinding(
            Controls.Control.FontSizeProperty,
            new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });
        listBox.SetValue(Controls.Control.BorderThicknessProperty, new Thickness(0));
        listBox.SetBinding(
            Controls.ItemsControl.DisplayMemberPathProperty,
            new WPF.Data.Binding(nameof(DisplayMemberPath)) { RelativeSource = templatedParent });
        listBox.SetBinding(
            FrameworkElement.MaxHeightProperty,
            new WPF.Data.Binding(nameof(MaxDropDownHeight)) { RelativeSource = templatedParent });

        dropBorder.AppendChild(listBox);
        popup.AppendChild(dropBorder);
        rootGrid.AppendChild(popup);

        Controls.ControlTemplate template = new(typeof(AutoCompleteBoxCustom));
        template.VisualTree = rootGrid;

        // Focus clavier : bordure FocusedBorderBrush, ou BorderBrush si non définie.
        Trigger focusTrigger = new()
        {
            Property = UIElement.IsKeyboardFocusWithinProperty,
            Value = true
        };
        MultiBinding focusBinding = new() { Converter = new FirstNonNullBrushConverter() };
        focusBinding.Bindings.Add(new WPF.Data.Binding(nameof(FocusedBorderBrush)) { RelativeSource = templatedParent });
        focusBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
        focusTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BorderBrushProperty,
            TargetName = "glowBorder",
            Value = focusBinding
        });
        template.Triggers.Add(focusTrigger);

        // Liste ouverte : on garde la bordure de focus tant qu'elle
        // est ouverte (le focus est dans la Popup, donc
        // IsKeyboardFocusWithin ne le voit plus).
        Trigger openTrigger = new()
        {
            Property = IsDropDownOpenProperty,
            Value = true
        };
        MultiBinding openBinding = new() { Converter = new FirstNonNullBrushConverter() };
        openBinding.Bindings.Add(new WPF.Data.Binding(nameof(FocusedBorderBrush)) { RelativeSource = templatedParent });
        openBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
        openTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BorderBrushProperty,
            TargetName = "glowBorder",
            Value = openBinding
        });
        template.Triggers.Add(openTrigger);

        // Champ vide : le texte d'aide apparaît.
        Trigger emptyTrigger = new()
        {
            Property = TextProperty,
            Value = ""
        };
        emptyTrigger.Setters.Add(new Setter
        {
            Property = UIElement.VisibilityProperty,
            TargetName = "watermark",
            Value = Visibility.Visible
        });
        template.Triggers.Add(emptyTrigger);

        // Désactivé : champ estompé.
        Trigger disabledTrigger = new()
        {
            Property = UIElement.IsEnabledProperty,
            Value = false
        };
        disabledTrigger.Setters.Add(new Setter
        {
            Property = UIElement.OpacityProperty,
            TargetName = "fieldGrid",
            Value = 0.5
        });
        template.Triggers.Add(disabledTrigger);

        return template;
    }

    #endregion
}
