// CustomObjectWPF — NumericUpDownCustom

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
/// Symboles des boutons +/− du NumericUpDownCustom. Comme Visibility
/// en WPF : des options prédéfinies, pas du texte libre.
/// Triangles (défaut), PlusMinus, Chevrons, Arrows. Les symboles sont
/// DESSINÉS (géométrie Path, 10 x 10 — nouveau v53, V3), pas des
/// caractères de police : avant, les glyphes de police ne rendaient
/// pas pareil d'une option à l'autre (le « - » ressemblait à un point,
/// les chevrons « ˄ » / « ˅ » étaient minuscules), le visuel ne
/// concordait pas d'un exemple à l'autre. Dessinés, les 4 options ont
/// exactement la même taille et la même épaisseur, quelle que soit la
/// police du système.
/// </summary>
public enum StepSymbols
{
    Triangles,
    PlusMinus,
    Chevrons,
    Arrows
}

/// <summary>
/// Champ nombre avec boutons + / − (maintenir le bouton = répétition)
/// et molette de la souris. Value est un double (avec Increment = 1
/// par défaut, il se comporte comme un entier). Le texte est validé
/// à la sortie du champ ou sur Entrée : un texte non numérique
/// restaure la dernière valeur. Les flèches Haut/Bas du clavier
/// incrémentent / décrémentent aussi.
/// </summary>
public class NumericUpDownCustom : Control
{
    #region Dependency Properties

    /// <summary>
    /// Valeur courante. Bornée entre Minimum et Maximum, bindable
    /// dans les deux sens par défaut (nouveau v56 : avant, il
    /// fallait écrire Mode=TwoWay, sinon les boutons, la molette
    /// et la saisie ne mettaient pas la source à jour — même
    /// défaut que Rating.Value, harmonisé RA5.8). Le bornage est
    /// fait par coercition : un Binding TwoWay survit aux
    /// dépassements (les poses internes utilisent SetCurrentValue).
    /// En XAML : Value="{Binding Quantite}".
    /// En code : monNombre.Value = 42; double n = monNombre.Value;
    /// </summary>
    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            nameof(Value),
            typeof(double),
            typeof(NumericUpDownCustom),
            new FrameworkPropertyMetadata(
                0.0,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnValueChanged,
                CoerceValue));

    /// <summary>
    /// Valeur minimale. Défaut : 0.
    /// </summary>
    public static readonly DependencyProperty MinimumProperty =
        DependencyProperty.Register(
            nameof(Minimum),
            typeof(double),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(0.0, OnRangeChanged));

    /// <summary>
    /// Valeur maximale. Défaut : 100.
    /// </summary>
    public static readonly DependencyProperty MaximumProperty =
        DependencyProperty.Register(
            nameof(Maximum),
            typeof(double),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(100.0, OnRangeChanged));

    /// <summary>
    /// Pas des boutons + / −, de la molette et des flèches. Défaut : 1.
    /// </summary>
    public static readonly DependencyProperty IncrementProperty =
        DependencyProperty.Register(
            nameof(Increment),
            typeof(double),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(1.0));

    /// <summary>
    /// Format d'affichage de la valeur (ex. : "0.00" pour 2 décimales,
    /// "C2" pour un prix, "0' %'" pour un pourcentage). Null = nombre brut.
    /// C'est de l'affichage seulement : quand on tape, on tape le nombre
    /// brut (ex. : 9,99, pas 9,99 €). Un format invalide ne plante
    /// pas : le champ retombe sur le nombre brut (v57, C5).
    /// </summary>
    public static readonly DependencyProperty FormatProperty =
        DependencyProperty.Register(
            nameof(Format),
            typeof(string),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(null, OnFormatChanged));

    private static void OnFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NumericUpDownCustom control) control.SyncTextFromValue();
    }

    /// <summary>
    /// Texte affiché AVANT le nombre (ex. : "$", "≈"). Null (défaut) =
    /// rien. C'est de l'affichage seulement : quand on tape, on tape
    /// juste le nombre, le préfixe n'est pas dans le champ.
    /// </summary>
    public static readonly DependencyProperty PrefixProperty =
        DependencyProperty.Register(
            nameof(Prefix),
            typeof(string),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(null, OnAffixChanged));

    public string? Prefix
    {
        get => (string?)GetValue(PrefixProperty);
        set => SetValue(PrefixProperty, value);
    }

    /// <summary>
    /// Texte affiché APRÈS le nombre (ex. : "kg", " %", " €"). Null
    /// (défaut) = rien. Affichage seulement : quand on tape, on tape
    /// juste le nombre, le suffixe n'est pas dans le champ.
    /// </summary>
    public static readonly DependencyProperty SuffixProperty =
        DependencyProperty.Register(
            nameof(Suffix),
            typeof(string),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(null, OnAffixChanged));

    public string? Suffix
    {
        get => (string?)GetValue(SuffixProperty);
        set => SetValue(SuffixProperty, value);
    }

    private static void OnAffixChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NumericUpDownCustom control) control.RefreshAffixes();
    }

    // Cache le préfixe / le suffixe quand il est vide (sinon il prend
    // de la place, même vide, à cause de sa marge).
    private void RefreshAffixes()
    {
        if (_prefixText != null)
            _prefixText.Visibility = string.IsNullOrEmpty(Prefix)
                ? Visibility.Collapsed : Visibility.Visible;
        if (_suffixText != null)
            _suffixText.Visibility = string.IsNullOrEmpty(Suffix)
                ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>
    /// Symboles des boutons +/− (dessinés, 10 x 10 — voir
    /// StepSymbols). Défaut : Triangles.
    /// </summary>
    public static readonly DependencyProperty SymbolsProperty =
        DependencyProperty.Register(
            nameof(Symbols),
            typeof(StepSymbols),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(StepSymbols.Triangles, OnSymbolsChanged));

    public StepSymbols Symbols
    {
        get => (StepSymbols)GetValue(SymbolsProperty);
        set => SetValue(SymbolsProperty, value);
    }

    private static void OnSymbolsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NumericUpDownCustom control) control.SyncSymbols();
    }

    /// <summary>
    /// Coins arrondis du champ. 0 = rectangle vif.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(new CornerRadius(10)));

    /// <summary>
    /// Couleur de la bordure quand le champ a le focus (clavier).
    /// null (défaut) = garde BorderBrush.
    /// </summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty =
        DependencyProperty.Register(
            nameof(FocusedBorderBrush),
            typeof(Brush),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Les boutons + / − sont-ils visibles ? Vrai par défaut (comportement
    /// actuel). Faux = juste le champ (molette et clavier seulement).
    /// </summary>
    public static readonly DependencyProperty ShowUpDownButtonsProperty =
        DependencyProperty.Register(
            nameof(ShowUpDownButtons),
            typeof(bool),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(true, OnStepButtonsChanged));

    public bool ShowUpDownButtons
    {
        get => (bool)GetValue(ShowUpDownButtonsProperty);
        set => SetValue(ShowUpDownButtonsProperty, value);
    }

    /// <summary>
    /// La molette de la souris change-t-elle la valeur ? Vrai par défaut.
    /// Faux = la molette est ignorée ici (elle défile la page au lieu de
    /// changer le nombre) — "équitable" quand on cache les boutons.
    /// </summary>
    public static readonly DependencyProperty IsMouseWheelEnabledProperty =
        DependencyProperty.Register(
            nameof(IsMouseWheelEnabled),
            typeof(bool),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(true));

    public bool IsMouseWheelEnabled
    {
        get => (bool)GetValue(IsMouseWheelEnabledProperty);
        set => SetValue(IsMouseWheelEnabledProperty, value);
    }

    /// <summary>
    /// Les boutons + / − n'apparaissent que quand la souris survole le
    /// champ (et disparaissent quand elle part). Faux par défaut (les
    /// boutons sont toujours visibles si ShowUpDownButtons est vrai).
    /// </summary>
    public static readonly DependencyProperty ShowButtonsOnHoverProperty =
        DependencyProperty.Register(
            nameof(ShowButtonsOnHover),
            typeof(bool),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(false, OnStepButtonsChanged));

    public bool ShowButtonsOnHover
    {
        get => (bool)GetValue(ShowButtonsOnHoverProperty);
        set => SetValue(ShowButtonsOnHoverProperty, value);
    }

    private static void OnStepButtonsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NumericUpDownCustom control) control.RefreshStepButtons();
    }

    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

    // Badge (pastille sur un coin, comme le Neon) : les 6 DPs sont
    // declares ici, le rendu est factorise dans BadgeHelper (Common.cs).
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(NumericUpDownCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged));

    #endregion

    #region Événement ValueChanged

    /// <summary>
    /// Se déclenche quand Value change (boutons, molette, clavier,
    /// code ou Binding), avec l'ancienne et la nouvelle valeur
    /// (déjà bornée entre Minimum et Maximum) (nouveau v54).
    /// En XAML : ValueChanged="MonNombre_ValueChanged".
    /// En code : monNombre.ValueChanged += (s, e) => { double n = e.NewValue; };
    /// </summary>
    public static readonly RoutedEvent ValueChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(ValueChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedPropertyChangedEventHandler<double>),
            typeof(NumericUpDownCustom));

    public event RoutedPropertyChangedEventHandler<double> ValueChanged
    {
        add => AddHandler(ValueChangedEvent, value);
        remove => RemoveHandler(ValueChangedEvent, value);
    }

    #endregion

    #region Propriétés

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public double Minimum
    {
        get => (double)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public double Increment
    {
        get => (double)GetValue(IncrementProperty);
        set => SetValue(IncrementProperty, value);
    }

    public string? Format
    {
        get => (string?)GetValue(FormatProperty);
        set => SetValue(FormatProperty, value);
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

    /// <summary>
    /// Texte de la pastille de badge (ex. : "3"). null par defaut
    /// (pas de pastille) ; chaine vide = pastille sans texte (point).
    /// </summary>
    public string? BadgeText
    {
        get => (string?)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    /// <summary>
    /// Coin ou se pose la pastille. Defaut : TopRight.
    /// </summary>
    public BadgePosition BadgePosition
    {
        get => (BadgePosition)GetValue(BadgePositionProperty);
        set => SetValue(BadgePositionProperty, value);
    }

    /// <summary>
    /// Fond de la pastille. null par defaut = rouge vif #FFE53935
    /// (le look attendu d'un badge de notification).
    /// </summary>
    public Brush? BadgeBackground
    {
        get => (Brush?)GetValue(BadgeBackgroundProperty);
        set => SetValue(BadgeBackgroundProperty, value);
    }

    /// <summary>
    /// Couleur du texte de la pastille. null par defaut = blanc.
    /// </summary>
    public Brush? BadgeForeground
    {
        get => (Brush?)GetValue(BadgeForegroundProperty);
        set => SetValue(BadgeForegroundProperty, value);
    }

    /// <summary>
    /// Couleur de la bordure de la pastille. null par defaut = blanc.
    /// </summary>
    public Brush? BadgeBorderBrush
    {
        get => (Brush?)GetValue(BadgeBorderBrushProperty);
        set => SetValue(BadgeBorderBrushProperty, value);
    }

    /// <summary>
    /// Épaisseur de la bordure de la pastille. Defaut : 2.
    /// </summary>
    public Thickness BadgeBorderThickness
    {
        get => (Thickness)GetValue(BadgeBorderThicknessProperty);
        set => SetValue(BadgeBorderThicknessProperty, value);
    }

    public double NeonRadius
    {
        get => (double)GetValue(NeonRadiusProperty);
        set => SetValue(NeonRadiusProperty, value);
    }

    #endregion

    #region Champs

    private Controls.TextBox? _valueBox;
    private Controls.TextBlock? _prefixText;
    private Controls.TextBlock? _suffixText;
    private RepeatButton? _upButton;
    private RepeatButton? _downButton;
    // Symboles dessinés (Path 10 x 10, nouveau v53, V3 — la
    // géométrie est posée en code par SyncSymbols).
    private Path? _upSymbol;
    private Path? _downSymbol;

    // Bordure du champ, pour la lueur néon (voir RefreshNeon).
    private Border? _glowBorder;

    #endregion

    #region Constructeur

    public NumericUpDownCustom()
    {
        // Mêmes défauts classiques que les mots de passe (fond blanc,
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
        // donc le texte (et le curseur, et les points du mot de passe)
        // doit être sombre, sinon il est invisible dans une fenêtre
        // sombre (Foreground clair hérité sur fond blanc). Posé avec
        // SetValue (valeur locale) : SetCurrentValue perd contre
        // l'héritage, il fallait écrire Foreground="Black" en XAML
        // pour le corriger. Un attribut en XAML reprend le dessus
        // (posé après le constructeur) ; un Setter de Style, non.
        SetValue(ForegroundProperty, Media.Brushes.Black);

        Template = BuildTemplate();
        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }

    #endregion

    #region Callbacks

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NumericUpDownCustom c)
        {
            double oldValue = (double)e.OldValue;
            double newValue = (double)e.NewValue;

            // La valeur reçue est déjà bornée : le bornage vit dans
            // CoerceValue (v54, lot G), pas dans une réécriture ici.
            // Avant, ce callback reposait Value = clamped via
            // SetValue, ce qui DÉTRUISAIT un Binding TwoWay posé par
            // l'app (SetValue remplace l'expression de Binding par
            // une valeur locale) : après le premier dépassement, la
            // source ne pilotait plus le contrôle. La coercition,
            // elle, borne la valeur effective sans toucher au
            // Binding — c'est le mécanisme de RangeBase (Slider).
            c.SyncTextFromValue();
            if (!SilentUpdate.IsSilent && oldValue != newValue)
            {
                c.RaiseEvent(new RoutedPropertyChangedEventArgs<double>(
                    oldValue, newValue, ValueChangedEvent));
            }
        }
    }

    // Borne la valeur effective entre Minimum et Maximum, sans
    // détruire un éventuel Binding (voir OnValueChanged).
    private static object CoerceValue(DependencyObject d, object baseValue)
    {
        return d is NumericUpDownCustom c ? c.Clamp((double)baseValue) : baseValue;
    }

    private static void OnRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NumericUpDownCustom c)
        {
            // Minimum / Maximum ont bougé : re-borner la valeur
            // effective (CoerceValue relit les nouvelles bornes ;
            // si la valeur effective change, OnValueChanged suit).
            c.CoerceValue(ValueProperty);
        }
    }

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NumericUpDownCustom c)
        {
            c.RefreshNeon();
        }
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is NumericUpDownCustom c)
        {
            c.RefreshBadge();
        }
    }

    #endregion

    #region Synchronisation

    // Borne une valeur entre Minimum et Maximum (si les bornes sont
    // inversées ou NaN, on ne borne pas : Minimum <= Maximum est
    // faux, la valeur passe telle quelle — les bornes sont les
    // propriétés de l'app, la librairie ne les « corrige » pas).
    // Les négatifs restent possibles dès que Minimum < 0 : rien
    // ici ne connaît le 0 (audit v54, lot G).
    private double Clamp(double value)
    {
        // NaN (Binding erroné, Increment NaN...) : Math.Clamp(NaN)
        // vaut NaN, la valeur resterait NaN et le champ afficherait
        // « NaN ». On ramène à 0 borné (0, ou la borne la plus
        // proche si 0 est hors de [Minimum, Maximum]).
        if (double.IsNaN(value)) value = 0.0;
        return (Minimum <= Maximum) ? Math.Clamp(value, Minimum, Maximum) : value;
    }

    private void SyncTextFromValue()
    {
        if (_valueBox == null) return;
        // Format invalide (ex. : Format="x" en XAML) : repli sur le
        // nombre brut au lieu de planter au premier affichage
        // (v57, C5 — même garde que TimePickerCustom, RA5.8).
        try
        {
            _valueBox.Text = Format != null
                ? Value.ToString(Format, CultureInfo.CurrentCulture)
                : Value.ToString(CultureInfo.CurrentCulture);
        }
        catch (FormatException)
        {
            _valueBox.Text = Value.ToString(CultureInfo.CurrentCulture);
        }
    }

    /// <summary>
    /// Valide le texte tapé : nombre accepté (borné), texte invalide
    /// = retour à la dernière valeur. Les séparateurs de milliers
    /// de la culture sont acceptés (« 1,000 » en-US, « 1 000 »
    /// fr-FR, v57 C17) : on tape le nombre brut, mais groupé si on
    /// veut.
    /// </summary>
    private void CommitText()
    {
        if (_valueBox == null) return;
        if (double.TryParse(_valueBox.Text, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out double parsed)
            && double.IsFinite(parsed))
        {
            // SetCurrentValue : la saisie met à jour la source d'un
            // Binding TwoWay au lieu de le détruire (SetValue le
            // remplacerait par une valeur locale). Le bornage est
            // fait par CoerceValue.
            SetCurrentValue(ValueProperty, parsed);
        }
        SyncTextFromValue();
    }

    #endregion

    #region Néon (lueur sur la bordure, texte net)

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

    #region Badge (pastille sur un coin)

    // Pastille du badge : creee une seule fois par grille racine et
    // reutilisee tant que le template ne change pas. Si le template
    // est reapplique, la grille est une nouvelle instance : on recree
    // la pastille pour la nouvelle grille (l'ancienne part avec
    // l'ancien arbre visuel). IsHitTestVisible = false (pose par
    // BadgeHelper.CreateBadge) : la pastille ne bloque jamais les clics.
    private Border? _badge;

    private void AttachBadge(Controls.Grid? rootGrid)
    {
        if (rootGrid == null) return;
        if (_badge == null || _badge.Parent != rootGrid)
        {
            _badge = BadgeHelper.CreateBadge();
            rootGrid.Children.Add(_badge);
        }
        RefreshBadge();
    }

    // Applique le texte, les couleurs et la position (RA6.1 : rien
    // si la pastille n'existe pas encore — le template n'est pas
    // applique, ex. : BadgeText pose avant le chargement ; la pose
    // est rattrapee par AttachBadge dans OnApplyTemplate).
    private void RefreshBadge()
    {
        if (_badge == null) return;
        BadgeHelper.UpdateBadge(_badge, BadgeText, BadgeBackground, BadgeForeground, BadgeBorderBrush, BadgeBorderThickness);
        BadgeHelper.PositionBadge(_badge, BadgePosition);
    }

    #endregion

    #region Template et focus

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // On se désabonne d'abord (sécurité si le template est réappliqué).
        if (_valueBox != null)
        {
            _valueBox.LostFocus -= ValueBox_LostFocus;
            _valueBox.KeyDown -= ValueBox_KeyDown;
        }
        if (_upButton != null) _upButton.Click -= UpButton_Click;
        if (_downButton != null) _downButton.Click -= DownButton_Click;
        MouseEnter -= Control_MouseEnter;
        MouseLeave -= Control_MouseLeave;

        _valueBox = Template.FindName("valueBox", this) as Controls.TextBox;
        _prefixText = Template.FindName("prefixText", this) as Controls.TextBlock;
        _suffixText = Template.FindName("suffixText", this) as Controls.TextBlock;
        _upButton = Template.FindName("upButton", this) as RepeatButton;
        _downButton = Template.FindName("downButton", this) as RepeatButton;
        _upSymbol = Template.FindName("upSymbol", this) as Path;
        _downSymbol = Template.FindName("downSymbol", this) as Path;
        _glowBorder = Template.FindName("glowBorder", this) as Border;

        if (_valueBox != null)
        {
            _valueBox.LostFocus += ValueBox_LostFocus;
            _valueBox.KeyDown += ValueBox_KeyDown;
        }
        if (_upButton != null) _upButton.Click += UpButton_Click;
        if (_downButton != null) _downButton.Click += DownButton_Click;
        // Survol du champ (ShowButtonsOnHover) : branché une fois ici,
        // le gardien est dans RefreshStepButtons.
        MouseEnter += Control_MouseEnter;
        MouseLeave += Control_MouseLeave;

        // État initial : la valeur posée en XAML/code avant le
        // chargement doit remplir le champ.
        SyncTextFromValue();
        SyncSymbols();
        RefreshNeon();
        AttachBadge(Template.FindName("fieldGrid", this) as Controls.Grid);
        RefreshStepButtons();
        RefreshAffixes();
    }

    // Met à jour les symboles des boutons selon Symbols. Les
    // symboles sont des géométries Path (boîte 10 x 10, nouveau v53,
    // V3), pas des caractères de police : les 4 options ont
    // exactement la même taille et la même épaisseur, quelle que
    // soit la police du système. Toutes les géométries tiennent
    // dans la même boîte 10 x 10 (marge de 1 px tout autour).
    private void SyncSymbols()
    {
        if (_upSymbol == null || _downSymbol == null) return;
        switch (Symbols)
        {
            case StepSymbols.PlusMinus:
                _upSymbol.Data = Geometry.Parse("M 4,1 L 6,1 L 6,4 L 9,4 L 9,6 L 6,6 L 6,9 L 4,9 L 4,6 L 1,6 L 1,4 L 4,4 Z");
                _downSymbol.Data = Geometry.Parse("M 1,4 L 9,4 L 9,6 L 1,6 Z");
                break;
            case StepSymbols.Chevrons:
                _upSymbol.Data = Geometry.Parse("M 1,8 L 5,2 L 9,8 L 7,8 L 5,5 L 3,8 Z");
                _downSymbol.Data = Geometry.Parse("M 1,2 L 5,8 L 9,2 L 7,2 L 5,5 L 3,2 Z");
                break;
            case StepSymbols.Arrows:
                _upSymbol.Data = Geometry.Parse("M 5,1 L 9,5 L 7,5 L 7,9 L 3,9 L 3,5 L 1,5 Z");
                _downSymbol.Data = Geometry.Parse("M 5,9 L 1,5 L 3,5 L 3,1 L 7,1 L 7,5 L 9,5 Z");
                break;
            default: // Triangles
                _upSymbol.Data = Geometry.Parse("M 1,8 L 5,1 L 9,8 Z");
                _downSymbol.Data = Geometry.Parse("M 1,2 L 5,9 L 9,2 Z");
                break;
        }
    }

    // Visibilité des boutons + / − selon les 3 propriétés :
    // - ShowUpDownButtons faux = toujours cachés ;
    // - ShowButtonsOnHover vrai = visibles seulement quand la souris
    //   survole le champ (IsMouseOver) ;
    // - sinon (défaut) = toujours visibles.
    private void RefreshStepButtons()
    {
        if (_upButton == null || _downButton == null) return;
        Visibility vis;
        if (!ShowUpDownButtons) vis = Visibility.Collapsed;
        else if (ShowButtonsOnHover) vis = IsMouseOver ? Visibility.Visible : Visibility.Collapsed;
        else vis = Visibility.Visible;
        _upButton.Visibility = vis;
        _downButton.Visibility = vis;
    }

    private void Control_MouseEnter(object sender, MouseEventArgs e)
    {
        RefreshStepButtons();
    }

    private void Control_MouseLeave(object sender, MouseEventArgs e)
    {
        RefreshStepButtons();
    }

    private void UpButton_Click(object sender, RoutedEventArgs e)
    {
        // SetCurrentValue : le bouton met à jour la source d'un
        // Binding TwoWay au lieu de le détruire ; CoerceValue borne.
        SetCurrentValue(ValueProperty, Value + Increment);
        FocusValueBox();
    }

    private void DownButton_Click(object sender, RoutedEventArgs e)
    {
        SetCurrentValue(ValueProperty, Value - Increment);
        FocusValueBox();
    }

    private void ValueBox_LostFocus(object sender, RoutedEventArgs e)
    {
        CommitText();
    }

    private void ValueBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            CommitText();
            e.Handled = true;
        }
        else if (e.Key == Key.Up)
        {
            SetCurrentValue(ValueProperty, Value + Increment);
            e.Handled = true;
        }
        else if (e.Key == Key.Down)
        {
            SetCurrentValue(ValueProperty, Value - Increment);
            e.Handled = true;
        }
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        // Molette désactivée : on ne change pas la valeur et on ne
        // marque pas l'événement comme traité, pour que la molette
        // défile la page (le ScrollViewer parent) au lieu du nombre.
        if (!IsMouseWheelEnabled) return;
        SetCurrentValue(ValueProperty, Value + (e.Delta > 0 ? Increment : -Increment));
        e.Handled = true;
    }

    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);
        // Tabulation : le focus arrive sur le contrôle lui-même
        // (le champ interne n'est pas un arrêt Tab) — on le
        // transfère au champ pour pouvoir taper tout de suite.
        FocusValueBox();
    }

    private void FocusValueBox()
    {
        if (_valueBox != null && !_valueBox.IsKeyboardFocused)
        {
            _valueBox.Focus();
        }
    }

    /// <summary>
    /// Largeur désirée : si le conteneur ne donne pas de largeur
    /// (Canvas, colonne Auto, StackPanel...), la largeur désirée
    /// serait celle du texte et le champ grandirait à chaque chiffre
    /// tapé. On plafonne à MinWidth (200 par défaut) : le champ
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
        // - "grid" : le contenu (champ + boutons), SANS effet
        //   -> reste net et lisible.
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

        // Grille de contenu : [champ | boutons].
        // Marge = le Padding du contrôle (rien ne touche les coins arrondis).
        FrameworkElementFactory grid = new(typeof(Controls.Grid));
        grid.SetBinding(
            FrameworkElement.MarginProperty,
            new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });

        FrameworkElementFactory colText = new(typeof(ColumnDefinition));
        colText.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
        FrameworkElementFactory colButtons = new(typeof(ColumnDefinition));
        colButtons.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        grid.AppendChild(colText);
        grid.AppendChild(colButtons);

        // Champ nombre (vrai TextBox, transparent, sans bordure).
        // Le texte n'est PAS bindé : c'est le code qui le pose
        // (SyncTextFromValue) et le valide (CommitText).
        // Sous-grille : préfixe | valeur | suffixe (3 colonnes).
        FrameworkElementFactory textGrid = new(typeof(Controls.Grid));
        textGrid.SetValue(Controls.Grid.ColumnProperty, 0);
        FrameworkElementFactory colPrefix = new(typeof(ColumnDefinition));
        colPrefix.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        FrameworkElementFactory colValue = new(typeof(ColumnDefinition));
        colValue.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
        FrameworkElementFactory colSuffix = new(typeof(ColumnDefinition));
        colSuffix.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        textGrid.AppendChild(colPrefix);
        textGrid.AppendChild(colValue);
        textGrid.AppendChild(colSuffix);

        // Préfixe (ex. : "$") : collé à gauche du nombre.
        FrameworkElementFactory prefixText = new(typeof(Controls.TextBlock));
        prefixText.Name = "prefixText";
        prefixText.SetValue(Controls.Grid.ColumnProperty, 0);
        prefixText.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        prefixText.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 4, 0));
        prefixText.SetBinding(
            Controls.TextBlock.TextProperty,
            new WPF.Data.Binding(nameof(Prefix)) { RelativeSource = templatedParent });
        prefixText.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        prefixText.SetBinding(
            Controls.TextBlock.FontFamilyProperty,
            new WPF.Data.Binding(nameof(FontFamily)) { RelativeSource = templatedParent });
        prefixText.SetBinding(
            Controls.TextBlock.FontSizeProperty,
            new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });

        // Suffixe (ex. : "kg") : collé à droite du nombre.
        FrameworkElementFactory suffixText = new(typeof(Controls.TextBlock));
        suffixText.Name = "suffixText";
        suffixText.SetValue(Controls.Grid.ColumnProperty, 2);
        suffixText.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        suffixText.SetValue(FrameworkElement.MarginProperty, new Thickness(4, 0, 0, 0));
        suffixText.SetBinding(
            Controls.TextBlock.TextProperty,
            new WPF.Data.Binding(nameof(Suffix)) { RelativeSource = templatedParent });
        suffixText.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        suffixText.SetBinding(
            Controls.TextBlock.FontFamilyProperty,
            new WPF.Data.Binding(nameof(FontFamily)) { RelativeSource = templatedParent });
        suffixText.SetBinding(
            Controls.TextBlock.FontSizeProperty,
            new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });

        FrameworkElementFactory valueBox = new(typeof(Controls.TextBox));
        valueBox.Name = "valueBox";
        valueBox.SetValue(Controls.Grid.ColumnProperty, 1);
        valueBox.SetValue(Controls.Control.BackgroundProperty, Media.Brushes.Transparent);
        valueBox.SetValue(Controls.Control.BorderThicknessProperty, new Thickness(0));
        valueBox.SetValue(Controls.Control.PaddingProperty, new Thickness(0));
        valueBox.SetValue(KeyboardNavigation.IsTabStopProperty, false);
        valueBox.SetBinding(
            Controls.Control.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        valueBox.SetBinding(
            Controls.Control.FontFamilyProperty,
            new WPF.Data.Binding(nameof(FontFamily)) { RelativeSource = templatedParent });
        valueBox.SetBinding(
            Controls.Control.FontSizeProperty,
            new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });
        valueBox.SetBinding(
            Controls.Control.FontStyleProperty,
            new WPF.Data.Binding(nameof(FontStyle)) { RelativeSource = templatedParent });
        valueBox.SetBinding(
            Controls.Control.FontWeightProperty,
            new WPF.Data.Binding(nameof(FontWeight)) { RelativeSource = templatedParent });
        valueBox.SetBinding(
            Controls.Control.FontStretchProperty,
            new WPF.Data.Binding(nameof(FontStretch)) { RelativeSource = templatedParent });
        valueBox.SetBinding(
            Controls.Control.VerticalContentAlignmentProperty,
            new WPF.Data.Binding(nameof(VerticalContentAlignment)) { RelativeSource = templatedParent });
        valueBox.SetBinding(
            Controls.Control.HorizontalContentAlignmentProperty,
            new WPF.Data.Binding(nameof(HorizontalContentAlignment)) { RelativeSource = templatedParent });

        // Colonne des boutons : + en haut, − en bas.
        FrameworkElementFactory buttonsGrid = new(typeof(Controls.Grid));
        buttonsGrid.SetValue(Controls.Grid.ColumnProperty, 1);
        buttonsGrid.SetValue(FrameworkElement.WidthProperty, 28.0);

        FrameworkElementFactory rowUp = new(typeof(RowDefinition));
        rowUp.SetValue(RowDefinition.HeightProperty, new GridLength(1, GridUnitType.Star));
        FrameworkElementFactory rowDown = new(typeof(RowDefinition));
        rowDown.SetValue(RowDefinition.HeightProperty, new GridLength(1, GridUnitType.Star));
        buttonsGrid.AppendChild(rowUp);
        buttonsGrid.AppendChild(rowDown);

        // RepeatButton : maintenir le bouton répète le clic.
        FrameworkElementFactory upButton = new(typeof(RepeatButton));
        upButton.Name = "upButton";
        upButton.SetValue(Controls.Grid.RowProperty, 0);
        upButton.SetValue(FrameworkElement.FocusableProperty, false);
        upButton.SetValue(Controls.Control.TemplateProperty, BuildStepButtonTemplate());
        // Symbole dessiné (Path 10 x 10, nouveau v53, V3) : la
        // géométrie est posée en code par SyncSymbols (triangles par
        // défaut), la couleur suit Foreground. Centré dans le bouton.
        FrameworkElementFactory upSymbol = new(typeof(Path));
        upSymbol.Name = "upSymbol";
        upSymbol.SetValue(Path.DataProperty, Geometry.Parse("M 1,8 L 5,1 L 9,8 Z"));
        upSymbol.SetValue(FrameworkElement.WidthProperty, 10.0);
        upSymbol.SetValue(FrameworkElement.HeightProperty, 10.0);
        upSymbol.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        upSymbol.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        upSymbol.SetBinding(
            Path.FillProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        upButton.AppendChild(upSymbol);

        FrameworkElementFactory downButton = new(typeof(RepeatButton));
        downButton.Name = "downButton";
        downButton.SetValue(Controls.Grid.RowProperty, 1);
        downButton.SetValue(FrameworkElement.FocusableProperty, false);
        downButton.SetValue(Controls.Control.TemplateProperty, BuildStepButtonTemplate());
        FrameworkElementFactory downSymbol = new(typeof(Path));
        downSymbol.Name = "downSymbol";
        downSymbol.SetValue(Path.DataProperty, Geometry.Parse("M 1,2 L 5,9 L 9,2 Z"));
        downSymbol.SetValue(FrameworkElement.WidthProperty, 10.0);
        downSymbol.SetValue(FrameworkElement.HeightProperty, 10.0);
        downSymbol.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        downSymbol.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        downSymbol.SetBinding(
            Path.FillProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        downButton.AppendChild(downSymbol);

        buttonsGrid.AppendChild(upButton);
        buttonsGrid.AppendChild(downButton);

        textGrid.AppendChild(prefixText);
        textGrid.AppendChild(valueBox);
        textGrid.AppendChild(suffixText);
        grid.AppendChild(textGrid);
        grid.AppendChild(buttonsGrid);
        rootGrid.AppendChild(border);
        rootGrid.AppendChild(grid);

        Controls.ControlTemplate template = new(typeof(NumericUpDownCustom));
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

    /// <summary>
    /// Template des boutons + / − : fond transparent, léger voile
    /// blanc au survol (comme le bouton œil). La flèche est le
    /// Contenu du bouton, affichée par le ContentPresenter.
    /// </summary>
    private static Controls.ControlTemplate BuildStepButtonTemplate()
    {
        FrameworkElementFactory border = new(typeof(Controls.Border));
        border.Name = "stepButtonBorder";
        border.SetValue(Controls.Border.BackgroundProperty, Media.Brushes.Transparent);

        // NOTE : "Content" en chaîne, pas nameof(Content) : la classe
        // NumericUpDownCustom n'a pas de propriété Content (c'est le
        // RepeatButton, le TemplatedParent de ce template, qui l'a).
        FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
        presenter.SetBinding(
            Controls.ContentPresenter.ContentProperty,
            new WPF.Data.Binding("Content")
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

        border.AppendChild(presenter);

        Controls.ControlTemplate template = new(typeof(RepeatButton));
        template.VisualTree = border;

        // Survol : léger voile gris (visible sur fond clair : le champ est blanc par défaut).
        Trigger hoverTrigger = new()
        {
            Property = UIElement.IsMouseOverProperty,
            Value = true
        };
        hoverTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "stepButtonBorder",
            Value = new SolidColorBrush(Color.FromArgb(0x1F, 0x00, 0x00, 0x00))
        });
        template.Triggers.Add(hoverTrigger);

        return template;
    }

    #endregion
}
