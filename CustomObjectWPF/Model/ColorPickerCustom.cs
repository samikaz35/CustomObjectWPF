// CustomObjectWPF — ColorPickerCustom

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
using System.Windows.Threading;
using Controls = System.Windows.Controls;
using Media = System.Windows.Media;
using WPF = System.Windows;

namespace CustomObjectWPF.Model;

/// <summary>
/// Convertit une Color en SolidColorBrush (pour l'aperçu et les fonds
/// liés à SelectedColor). ConvertBack : non supporté.
/// </summary>
public class ColorToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is Media.Color couleur)
        {
            SolidColorBrush pinceau = new(couleur);
            pinceau.Freeze();
            return pinceau;
        }
        return Media.Brushes.Transparent;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

/// <summary>
/// Convertit une Color en texte hex "#RRGGBB" (pour l'affichage à
/// côté de l'aperçu). ConvertBack : non supporté (la saisie hex
/// passe par TryParseHex, dans le contrôle).
/// </summary>
public class ColorToHexConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is Media.Color couleur)
            return ColorPickerCustom.ToHex(couleur);
        return string.Empty;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

/// <summary>
/// Arguments de l'événement ColorChanged : l'ancienne et la nouvelle
/// couleur. La couleur courante est aussi lisible via SelectedColor.
/// </summary>
public class ColorChangedEventArgs : RoutedEventArgs
{
    public ColorChangedEventArgs(RoutedEvent routedEvent, Media.Color ancienneCouleur, Media.Color nouvelleCouleur)
        : base(routedEvent)
    {
        OldColor = ancienneCouleur;
        NewColor = nouvelleCouleur;
    }

    public Media.Color OldColor { get; }

    public Media.Color NewColor { get; }
}

public delegate void ColorChangedEventHandler(object sender, ColorChangedEventArgs e);

/// <summary>
/// Arguments de l'événement ColorConfirmed (nouveau v56) : la
/// couleur au moment où la Popup s'est ouverte et celle au moment
/// où elle se referme avec un choix, plus l'état vide avant / après
/// (OldIsEmpty / IsEmpty). La valeur courante est aussi lisible via
/// SelectedColor et IsEmpty sur le contrôle.
/// </summary>
public class ColorConfirmedEventArgs : RoutedEventArgs
{
    public ColorConfirmedEventArgs(
        RoutedEvent routedEvent,
        Media.Color ancienneCouleur,
        Media.Color nouvelleCouleur,
        bool ancienVide,
        bool nouveauVide)
        : base(routedEvent)
    {
        OldColor = ancienneCouleur;
        NewColor = nouvelleCouleur;
        OldIsEmpty = ancienVide;
        IsEmpty = nouveauVide;
    }

    public Media.Color OldColor { get; }

    public Media.Color NewColor { get; }

    public bool OldIsEmpty { get; }

    public bool IsEmpty { get; }
}

public delegate void ColorConfirmedEventHandler(object sender, ColorConfirmedEventArgs e);

/// <summary>
/// Sélecteur de couleur : un champ qui montre la couleur choisie
/// (aperçu + code hex, visibles même quand la Popup est fermée) et
/// une Popup qui s'ouvre au clic : palette prédéfinie, trois
/// curseurs R / V / B (0-255) et un champ Hex (#RRGGBB).
///
/// Récupérer la valeur :
/// - en XAML : SelectedColor="{Binding MaCouleur, Mode=TwoWay}" ou
///   Background="{Binding SelectedColor, ElementName=monPicker,
///   Converter={StaticResource CouleurVersPinceau}}" ;
/// - en code-behind : monPicker.SelectedColor (Color) ou
///   monPicker.ColorChanged += ... (e.NewColor).
/// ColorChanged se déclenche en continu (chaque mouvement de
/// curseur) ; pour réagir une seule fois, quand le choix est
/// terminé, écoute ColorConfirmed (nouveau v56) : il se déclenche
/// quand la Popup se referme avec un choix. Avec AllowEmpty = True,
/// l'utilisateur peut aussi choisir « aucune couleur » (IsEmpty).
/// Ses propres textes (« Aucune couleur », « Copier » / « Copié ! »,
/// lettres des curseurs) suivent UiLanguage, textes FR/EN/DE/ES
/// embarqués (v57).
/// </summary>
public class ColorPickerCustom : Control
{
    #region Dependency Properties

    /// <summary>
    /// La couleur choisie. Bindable dans les deux sens (TwoWay par
    /// défaut). Défaut : noir — sur le fond blanc du champ (RA5.7),
    /// le noir est la seule couleur sombre évidente : un défaut blanc
    /// serait invisible sur le fond blanc. Changer la valeur en code
    /// met à jour les curseurs, le champ Hex et l'aperçu.
    /// </summary>
    public static readonly DependencyProperty SelectedColorProperty =
        DependencyProperty.Register(
            nameof(SelectedColor),
            typeof(Media.Color),
            typeof(ColorPickerCustom),
            new FrameworkPropertyMetadata(
                Media.Colors.Black,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnSelectedColorChanged));

    /// <summary>
    /// La palette de couleurs prédéfinies (cliquables dans la Popup).
    /// ObservableCollection : on peut ajouter / retirer des couleurs
    /// en code, la palette se reconstruit toute seule. Défaut : 16
    /// couleurs (noir, blanc, gris, rouge, orange, jaune, lime,
    /// vert, cyan, bleu, marine, violet, magenta, rose, brun,
    /// sarcelle). Chaque contrôle a SA propre collection (créée dans
    /// le constructeur) : modifier la palette d'un picker ne touche
    /// pas celle des autres.
    /// </summary>
    public static readonly DependencyProperty PresetColorsProperty =
        DependencyProperty.Register(
            nameof(PresetColors),
            typeof(ObservableCollection<Media.Color>),
            typeof(ColorPickerCustom),
            new PropertyMetadata(null, OnPresetColorsChanged));

    /// <summary>
    /// La Popup est-elle ouverte ? (lecture/écriture en code/XAML).
    /// Même nom que le ComboBox WPF (RA2.3 : propriété de base).
    /// </summary>
    public static readonly DependencyProperty IsDropDownOpenProperty =
        DependencyProperty.Register(
            nameof(IsDropDownOpen),
            typeof(bool),
            typeof(ColorPickerCustom),
            new PropertyMetadata(false, OnIsDropDownOpenChanged));

    /// <summary>
    /// Autorise l'état « aucune couleur » (nouveau v56). Faux
    /// (défaut) = comportement d'avant : il y a toujours une
    /// couleur choisie, et IsEmpty reste faux. Vrai : un bouton
    /// « Aucune couleur » apparaît dans la Popup ; il pose
    /// IsEmpty = True (l'aperçu montre alors un damier barré).
    /// En XAML : AllowEmpty="True".
    /// </summary>
    public static readonly DependencyProperty AllowEmptyProperty =
        DependencyProperty.Register(
            nameof(AllowEmpty),
            typeof(bool),
            typeof(ColorPickerCustom),
            new PropertyMetadata(false, OnAllowEmptyChanged));

    /// <summary>
    /// Vrai = aucune couleur n'est choisie (nouveau v56). Ne peut
    /// être vrai que si AllowEmpty est vrai : poser IsEmpty = True
    /// avec AllowEmpty = False est coercé à False (la coercition
    /// du DP le ramène à faux, sans erreur — l'état vide n'existe
    /// pas tant qu'il n'est pas autorisé). Repasser AllowEmpty à
    /// False re-coerce IsEmpty à False. SelectedColor garde la
    /// dernière couleur choisie pendant l'état vide : elle revient
    /// telle quelle dès qu'on re-choisit une couleur (pastille,
    /// curseur, champ Hex ou code), ce qui repose IsEmpty à False.
    /// Bindable dans les deux sens (TwoWay par défaut).
    /// En XAML : IsEmpty="{Binding SansCouleur}".
    /// En code : if (monPicker.IsEmpty) { ... }
    /// </summary>
    public static readonly DependencyProperty IsEmptyProperty =
        DependencyProperty.Register(
            nameof(IsEmpty),
            typeof(bool),
            typeof(ColorPickerCustom),
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                null,
                CoerceIsEmpty));

    /// <summary>
    /// Coins arrondis du champ (et de la Popup). 0 = rectangle vif.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(ColorPickerCustom),
            new PropertyMetadata(new CornerRadius(10)));

    /// <summary>
    /// Couleur de la bordure quand le champ a le focus (clavier) ou
    /// quand la Popup est ouverte. null (défaut) = garde BorderBrush.
    /// </summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty =
        DependencyProperty.Register(
            nameof(FocusedBorderBrush),
            typeof(Brush),
            typeof(ColorPickerCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Texte d'aide du champ Hex, dans la Popup (ex. "#RRGGBB").
    /// Il apparaît seulement quand le champ Hex est vide (quand on
    /// efface son contenu pour taper un nouveau code).
    /// </summary>
    public static readonly DependencyProperty HexWatermarkProperty =
        DependencyProperty.Register(
            nameof(HexWatermark),
            typeof(string),
            typeof(ColorPickerCustom),
            new PropertyMetadata("#RRGGBB", OnHexWatermarkChanged));

    /// <summary>
    /// Couleur du texte d'aide du champ Hex. Défaut : gris #FF808080.
    /// </summary>
    public static readonly DependencyProperty HexWatermarkColorProperty =
        DependencyProperty.Register(
            nameof(HexWatermarkColor),
            typeof(Brush),
            typeof(ColorPickerCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF808080"))));

    /// <summary>
    /// Langue des textes du contrôle (« Aucune couleur »,
    /// « Copier » / « Copié ! », lettres R / V / B des
    /// curseurs) : une étiquette BCP 47 ("fr-FR", "en-US",
    /// "de-DE", "es-ES"...). Vide (défaut) = suit la Language
    /// héritée (celle de la fenêtre). Textes embarqués
    /// FR/EN/DE/ES ; une autre langue retombe en anglais
    /// (nouveau v57, même mécanisme que RichTextBoxCustom et
    /// FilePickerCustom : résolution partagée LanguageResolver,
    /// Common.cs). Le code hex et le HexWatermark ne sont pas
    /// concernés (le watermark est posé par l'application).
    /// </summary>
    public static readonly DependencyProperty UiLanguageProperty =
        DependencyProperty.Register(
            nameof(UiLanguage),
            typeof(string),
            typeof(ColorPickerCustom),
            new PropertyMetadata("", OnUiLanguageChanged));

    // ---- Dropdown (nouveau v53, P28) : customisation de
    // l'intérieur du dropdown (cadre + pastilles de la palette).
    // Les curseurs R / V / B et le champ Hex suivent déjà Foreground ;
    // le cadre et les pastilles, eux, avaient leurs couleurs et leurs
    // tailles fixées dans le code. ----

    /// <summary>
    /// Fond du cadre du dropdown (la boîte autour de la palette,
    /// des curseurs et du champ Hex). null (défaut) = blanc (comme
    /// avant, où il était fixé à blanc dans le template).
    /// </summary>
    public static readonly DependencyProperty DropdownBackgroundProperty =
        DependencyProperty.Register(
            nameof(DropdownBackground),
            typeof(Brush),
            typeof(ColorPickerCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Couleur de la bordure du cadre du dropdown. null (défaut) =
    /// gris #FFABADB3 (comme avant, où elle était fixée dans le
    /// template).
    /// </summary>
    public static readonly DependencyProperty DropdownBorderBrushProperty =
        DependencyProperty.Register(
            nameof(DropdownBorderBrush),
            typeof(Brush),
            typeof(ColorPickerCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Épaisseur de la bordure du cadre du dropdown. Défaut : 1
    /// (comme avant, où elle était fixée à 1 dans le template).
    /// </summary>
    public static readonly DependencyProperty DropdownBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(DropdownBorderThickness),
            typeof(Thickness),
            typeof(ColorPickerCustom),
            new PropertyMetadata(new Thickness(1)));

    /// <summary>
    /// Coins arrondis du cadre du dropdown. null (défaut) = le
    /// CornerRadius du champ (10 par défaut) : le cadre suit les
    /// coins du champ, comme avant (même principe que
    /// DropdownCornerRadius de l'AutoCompleteBoxCustom).
    /// </summary>
    public static readonly DependencyProperty DropdownCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(DropdownCornerRadius),
            typeof(CornerRadius?),
            typeof(ColorPickerCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Taille des pastilles de la palette (carrés cliquables), en
    /// px. Défaut : 24 (comme avant, où elle était fixée à 24 dans
    /// RefreshPresets). Une valeur sous 8 px est ramenée à 8 (une
    /// pastille trop petite n'est plus cliquable).
    /// </summary>
    public static readonly DependencyProperty PresetSwatchSizeProperty =
        DependencyProperty.Register(
            nameof(PresetSwatchSize),
            typeof(double),
            typeof(ColorPickerCustom),
            new PropertyMetadata(24.0, OnPresetSwatchChanged));

    /// <summary>
    /// Espacement autour de chaque pastille de la palette, en px.
    /// Défaut : 2 (comme avant, où la marge était fixée à 2 dans
    /// RefreshPresets). Une valeur négative est ramenée à 0.
    /// </summary>
    public static readonly DependencyProperty PresetSwatchSpacingProperty =
        DependencyProperty.Register(
            nameof(PresetSwatchSpacing),
            typeof(double),
            typeof(ColorPickerCustom),
            new PropertyMetadata(2.0, OnPresetSwatchChanged));

    /// <summary>
    /// Coins arrondis des pastilles de la palette. Défaut : 4
    /// (comme avant, où ils étaient fixés à 4 dans le template des
    /// pastilles).
    /// </summary>
    public static readonly DependencyProperty PresetSwatchCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(PresetSwatchCornerRadius),
            typeof(CornerRadius),
            typeof(ColorPickerCustom),
            new PropertyMetadata(new CornerRadius(4), OnPresetSwatchChanged));

    /// <summary>
    /// Couleur de la bordure des pastilles de la palette. null
    /// (défaut) = gris #FFABADB3 (comme avant, où elle était fixée
    /// dans RefreshPresets).
    /// </summary>
    public static readonly DependencyProperty PresetSwatchBorderBrushProperty =
        DependencyProperty.Register(
            nameof(PresetSwatchBorderBrush),
            typeof(Brush),
            typeof(ColorPickerCustom),
            new PropertyMetadata(null, OnPresetSwatchChanged));

    /// <summary>
    /// Couleur de la bordure d'une pastille de la palette quand la
    /// souris est dessus. null (défaut) = noir (comme avant, où le
    /// survol mettait la bordure en noir dans le template).
    /// </summary>
    public static readonly DependencyProperty PresetSwatchHoverBorderBrushProperty =
        DependencyProperty.Register(
            nameof(PresetSwatchHoverBorderBrush),
            typeof(Brush),
            typeof(ColorPickerCustom),
            new PropertyMetadata(null, OnPresetSwatchChanged));

    private static void OnPresetSwatchChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ColorPickerCustom picker) picker.RefreshPresets();
    }

    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(ColorPickerCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(ColorPickerCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(ColorPickerCustom),
            new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

    /// <summary>
    /// Texte de la pastille badge (ex. : "3", "Nouveau"). null
    /// (défaut) = pas de pastille. Vide = simple point, sans texte.
    /// </summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(ColorPickerCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>
    /// Fond de la pastille badge. null (défaut) = rouge vif #FFE53935.
    /// </summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(ColorPickerCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>
    /// Couleur du texte de la pastille badge. null (défaut) = blanc.
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(ColorPickerCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(ColorPickerCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(ColorPickerCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged));

    /// <summary>
    /// Coin où se pose la pastille badge. Défaut : TopRight (en haut
    /// à droite, le coin classique d'un badge de notification).
    /// </summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(ColorPickerCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    #endregion

    #region Propriétés

    public Media.Color SelectedColor
    {
        get => (Media.Color)GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }

    public ObservableCollection<Media.Color>? PresetColors
    {
        get => (ObservableCollection<Media.Color>?)GetValue(PresetColorsProperty);
        set => SetValue(PresetColorsProperty, value);
    }

    public bool IsDropDownOpen
    {
        get => (bool)GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    public bool AllowEmpty
    {
        get => (bool)GetValue(AllowEmptyProperty);
        set => SetValue(AllowEmptyProperty, value);
    }

    public bool IsEmpty
    {
        get => (bool)GetValue(IsEmptyProperty);
        set => SetValue(IsEmptyProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public Brush? FocusedBorderBrush
    {
        get => (Brush?)GetValue(FocusedBorderBrushProperty);
        set => SetValue(FocusedBorderBrushProperty, value);
    }

    public string HexWatermark
    {
        get => (string)GetValue(HexWatermarkProperty);
        set => SetValue(HexWatermarkProperty, value);
    }

    public Brush HexWatermarkColor
    {
        get => (Brush)GetValue(HexWatermarkColorProperty);
        set => SetValue(HexWatermarkColorProperty, value);
    }

    public string UiLanguage
    {
        get => (string)GetValue(UiLanguageProperty);
        set => SetValue(UiLanguageProperty, value);
    }

    public Brush? DropdownBackground
    {
        get => (Brush?)GetValue(DropdownBackgroundProperty);
        set => SetValue(DropdownBackgroundProperty, value);
    }

    public Brush? DropdownBorderBrush
    {
        get => (Brush?)GetValue(DropdownBorderBrushProperty);
        set => SetValue(DropdownBorderBrushProperty, value);
    }

    public Thickness DropdownBorderThickness
    {
        get => (Thickness)GetValue(DropdownBorderThicknessProperty);
        set => SetValue(DropdownBorderThicknessProperty, value);
    }

    public CornerRadius? DropdownCornerRadius
    {
        get => (CornerRadius?)GetValue(DropdownCornerRadiusProperty);
        set => SetValue(DropdownCornerRadiusProperty, value);
    }

    public double PresetSwatchSize
    {
        get => (double)GetValue(PresetSwatchSizeProperty);
        set => SetValue(PresetSwatchSizeProperty, value);
    }

    public double PresetSwatchSpacing
    {
        get => (double)GetValue(PresetSwatchSpacingProperty);
        set => SetValue(PresetSwatchSpacingProperty, value);
    }

    public CornerRadius PresetSwatchCornerRadius
    {
        get => (CornerRadius)GetValue(PresetSwatchCornerRadiusProperty);
        set => SetValue(PresetSwatchCornerRadiusProperty, value);
    }

    public Brush? PresetSwatchBorderBrush
    {
        get => (Brush?)GetValue(PresetSwatchBorderBrushProperty);
        set => SetValue(PresetSwatchBorderBrushProperty, value);
    }

    public Brush? PresetSwatchHoverBorderBrush
    {
        get => (Brush?)GetValue(PresetSwatchHoverBorderBrushProperty);
        set => SetValue(PresetSwatchHoverBorderBrushProperty, value);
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

    public BadgePosition BadgePosition
    {
        get => (BadgePosition)GetValue(BadgePositionProperty);
        set => SetValue(BadgePositionProperty, value);
    }

    #endregion

    #region Événements ColorChanged / ColorConfirmed / DropDownOpened / DropDownClosed

    /// <summary>
    /// Déclenché quand la couleur change, d'où que vienne le
    /// changement : palette, curseur, champ Hex, code ou binding.
    /// e.OldColor / e.NewColor donnent l'ancienne et la nouvelle.
    /// Levée une seule fois par changement, dans le callback de
    /// SelectedColor (pas dans chaque handler) : pas de doublon quand
    /// un curseur et le champ Hex se mettent à jour ensemble.
    /// </summary>
    public static readonly RoutedEvent ColorChangedEvent = EventManager.RegisterRoutedEvent(
        nameof(ColorChanged), RoutingStrategy.Bubble, typeof(ColorChangedEventHandler), typeof(ColorPickerCustom));

    public event ColorChangedEventHandler ColorChanged
    {
        add => AddHandler(ColorChangedEvent, value);
        remove => RemoveHandler(ColorChangedEvent, value);
    }

    /// <summary>
    /// Se déclenche quand la Popup se referme AVEC un choix
    /// (nouveau v56) : couleur choisie (pastille, curseurs, champ
    /// Hex validé) ou couleur effacée (« Aucune couleur »). C'est
    /// l'événement « le choix est terminé » : parfait pour
    /// sauvegarder une seule fois, là où ColorChanged se déclenche
    /// en continu pendant le glissement des curseurs.
    /// Pas de ColorConfirmed si la Popup se referme sans choix :
    /// Échap (annulation : la couleur d'ouverture est restaurée),
    /// clic extérieur sans avoir rien touché, ou curseurs ramenés
    /// à la couleur d'ouverture. Un clic extérieur APRÈS un
    /// changement confirme (les changements sont appliqués en
    /// direct, comme avant). e.OldColor / e.NewColor donnent la
    /// couleur d'ouverture et la couleur confirmée ; e.IsEmpty dit
    /// si le choix confirmé est « aucune couleur ».
    /// En XAML : ColorConfirmed="MonPicker_ColorConfirmed".
    /// En code : monPicker.ColorConfirmed += (s, e) => { if (e.IsEmpty) ... else Sauver(e.NewColor); };
    /// ColorConfirmed n'est PAS gardé par SilentUpdate
    /// (décision 5.13, documentée en v57) : c'est un geste de
    /// l'utilisateur — comme un Click — pas un changement de
    /// valeur, donc même pendant un scope silencieux, une
    /// confirmation lève l'événement. ColorChanged,
    /// DropDownOpened et DropDownClosed, eux, restent gardés.
    /// </summary>
    public static readonly RoutedEvent ColorConfirmedEvent = EventManager.RegisterRoutedEvent(
        nameof(ColorConfirmed), RoutingStrategy.Bubble, typeof(ColorConfirmedEventHandler), typeof(ColorPickerCustom));

    public event ColorConfirmedEventHandler ColorConfirmed
    {
        add => AddHandler(ColorConfirmedEvent, value);
        remove => RemoveHandler(ColorConfirmedEvent, value);
    }

    /// <summary>
    /// Se déclenche quand la Popup s'ouvre (IsDropDownOpen passe
    /// à vrai), comme le ComboBox de WPF (nouveau v56).
    /// En XAML : DropDownOpened="MonPicker_DropDownOpened".
    /// </summary>
    public static readonly RoutedEvent DropDownOpenedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(DropDownOpened),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(ColorPickerCustom));

    public event RoutedEventHandler DropDownOpened
    {
        add => AddHandler(DropDownOpenedEvent, value);
        remove => RemoveHandler(DropDownOpenedEvent, value);
    }

    /// <summary>
    /// Se déclenche quand la Popup se ferme (IsDropDownOpen passe
    /// à faux), comme le ComboBox de WPF (nouveau v56). Quand un
    /// choix est confirmé, ColorConfirmed se déclenche juste avant
    /// DropDownClosed.
    /// En XAML : DropDownClosed="MonPicker_DropDownClosed".
    /// </summary>
    public static readonly RoutedEvent DropDownClosedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(DropDownClosed),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(ColorPickerCustom));

    public event RoutedEventHandler DropDownClosed
    {
        add => AddHandler(DropDownClosedEvent, value);
        remove => RemoveHandler(DropDownClosedEvent, value);
    }

    #endregion

    #region Champs

    private Controls.Button? _fieldButton;
    private Popup? _popup;
    private UniformGrid? _presetGrid;
    private Controls.Slider? _sliderR;
    private Controls.Slider? _sliderV;
    private Controls.Slider? _sliderB;
    private Controls.TextBlock? _valueR;
    private Controls.TextBlock? _valueV;
    private Controls.TextBlock? _valueB;
    private Controls.TextBox? _hexBox;
    private Controls.Button? _copyHexButton;
    private Controls.Button? _clearColorButton;
    // Texte du bouton « Aucune couleur » (v58, item 4 : le bouton
    // porte une icône cercle barré + ce texte ; RefreshLangueUi
    // pose le texte ici, plus dans le Content du bouton).
    private Controls.TextBlock? _clearColorText;
    private DispatcherTimer? _copyFeedbackTimer;
    private Controls.TextBlock? _hexWatermark;
    // Textes localisés (v57) : texte « Aucune couleur » du champ
    // et lettres des curseurs, posés par RefreshLangueUi.
    private Controls.TextBlock? _emptyText;
    private Controls.TextBlock? _labelR;
    private Controls.TextBlock? _labelV;
    private Controls.TextBlock? _labelB;

    // Bordure du champ, pour la lueur néon (voir RefreshNeon).
    private Border? _glowBorder;

    // Dernière position du contrôle à l'écran (pour faire suivre la Popup).
    private Point _dernierePosition;

    // Drapeau de réentrance : pendant qu'on recopie SelectedColor
    // vers les curseurs / le champ Hex, on ne doit pas relire ces
    // mêmes curseurs pour réécrire SelectedColor (boucle infinie).
    private bool _isSyncing;

    // Photo de l'état à l'ouverture de la Popup (nouveau v56) :
    // sert à décider, à la fermeture, si un choix a été fait
    // (ColorConfirmed) et à restaurer l'état si l'utilisateur
    // annule avec Échap.
    private Media.Color _couleurOuverture;
    private bool _videOuverture;

    // Vrai quand l'utilisateur a fait un choix explicite pendant
    // cette ouverture (pastille, champ Hex validé, « Aucune
    // couleur ») : confirme même si la valeur finale égale celle
    // d'ouverture (ex. re-cliquer la même pastille).
    private bool _choixExplicite;

    // Vrai pendant une fermeture par Échap : pas de
    // ColorConfirmed, et l'état d'ouverture est restauré.
    private bool _annulation;

    // Vrai pendant la restauration d'Échap : le callback de
    // SelectedColor ne doit pas reposer IsEmpty à False pendant
    // qu'on restaure (l'état vide d'ouverture doit revenir).
    private bool _restauration;

    #endregion

    #region Constructeur

    public ColorPickerCustom()
    {
        // Mêmes défauts classiques que les autres champs (fond blanc,
        // bordure grise, taille de base). Posés avec SetCurrentValue :
        // un Style ou une valeur en XAML reprend le dessus normalement.
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        SetCurrentValue(BorderBrushProperty, PinceauHelper.Gele(
            (Color)ColorConverter.ConvertFromString("#FFABADB3")));
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));
        SetCurrentValue(MinWidthProperty, 200.0);
        SetCurrentValue(MinHeightProperty, 32.0);
        SetCurrentValue(PaddingProperty, new Thickness(8, 2, 8, 2));
        SetCurrentValue(VerticalContentAlignmentProperty, VerticalAlignment.Center);
        // Texte noir par défaut : le fond du champ est blanc par défaut,
        // donc le texte (le code hex) doit être sombre, sinon il est
        // invisible dans une fenêtre sombre (Foreground clair hérité
        // sur fond blanc). Posé avec SetValue (valeur locale, RA5.4) :
        // SetCurrentValue perd contre l'héritage. Un attribut en XAML
        // reprend le dessus (posé après le constructeur) ; un Setter
        // de Style, non.
        SetValue(ForegroundProperty, Media.Brushes.Black);

        // Chaque contrôle a SA palette par défaut (une collection
        // neuve) : si la palette par défaut était partagée entre tous
        // les pickers, ajouter une couleur à l'un l'ajouterait à tous.
        if (PresetColors == null)
            SetCurrentValue(PresetColorsProperty, DefaultPresetColors());

        // v45 : arrondit les positions au pixel entier — le petit
        // carré d'aperçu (et les pastilles) paraissaient légèrement
        // flous quand ils tombaient sur des demi-pixels.
        UseLayoutRounding = true;

        // Langue (v57) : au Loaded, l'héritage de Language est
        // résolu ; ensuite OnPropertyChanged (LanguageProperty)
        // et le callback de UiLanguage gardent les textes à jour.
        Loaded += (_, _) => RefreshLangueUi();

        // Retrait du parent Popup ouverte (v58, VIE-02) : on ferme
        // proprement au déchargement (voir OnUnloadedFermerPopup).
        Unloaded += OnUnloadedFermerPopup;

        Template = BuildTemplate();
        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }

    /// <summary>
    /// La palette par défaut : 16 couleurs, une collection neuve à
    /// chaque appel (voir le constructeur).
    /// </summary>
    public static ObservableCollection<Media.Color> DefaultPresetColors()
    {
        return new ObservableCollection<Media.Color>
        {
            Media.Colors.Black, Media.Colors.White,
            Media.Colors.Gray, Media.Colors.Red,
            Media.Colors.Orange, Media.Colors.Yellow,
            Media.Colors.Lime, Media.Colors.Green,
            Media.Colors.Cyan, Media.Colors.Blue,
            Media.Colors.Navy, Media.Colors.Purple,
            Media.Colors.Magenta, Media.Colors.Pink,
            Media.Colors.Brown, Media.Colors.Teal
        };
    }

    #endregion

    #region Callbacks

    private static void OnSelectedColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ColorPickerCustom picker)
        {
            Media.Color ancienne = e.OldValue is Media.Color a ? a : Media.Colors.Black;
            Media.Color nouvelle = e.NewValue is Media.Color n ? n : Media.Colors.Black;
            picker.RefreshFromColor();
            // Choisir une couleur sort de l'état vide (nouveau
            // v56) : pastille, curseur, Hex ou code, tout passe par
            // ici. Pendant la restauration d'Échap, on laisse
            // AnnulerEtFermer reposer l'état vide d'ouverture.
            if (picker.IsEmpty && !picker._restauration)
                picker.SetCurrentValue(IsEmptyProperty, false);
            if (!SilentUpdate.IsSilent) picker.RaiseEvent(new ColorChangedEventArgs(ColorChangedEvent, ancienne, nouvelle));
        }
    }

    // Coercition d'IsEmpty (nouveau v56) : l'état vide n'existe
    // que si AllowEmpty est vrai. Poser IsEmpty = True avec
    // AllowEmpty = False donne False (pas d'erreur, pas d'état
    // impossible à afficher).
    private static object CoerceIsEmpty(DependencyObject d, object baseValue)
    {
        if (baseValue is true && d is ColorPickerCustom picker && !picker.AllowEmpty)
            return false;
        return baseValue;
    }

    private static void OnAllowEmptyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // AllowEmpty vient de changer : re-coercer IsEmpty
        // (repasser AllowEmpty à False éteint l'état vide).
        if (d is ColorPickerCustom picker) picker.CoerceValue(IsEmptyProperty);
    }

    // Ouverture / fermeture de la Popup (nouveau v56) : même
    // patron que ComboBoxCustom / DatePickerCustom — le callback
    // du DP est le seul endroit qui lève DropDownOpened /
    // DropDownClosed, donc tous les chemins (clic, code, Binding,
    // clic extérieur qui referme le Popup) sont couverts.
    private static void OnIsDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ColorPickerCustom picker) return;
        if ((bool)e.NewValue)
        {
            picker._couleurOuverture = picker.SelectedColor;
            picker._videOuverture = picker.IsEmpty;
            picker._choixExplicite = false;
            picker._annulation = false;
            if (!SilentUpdate.IsSilent) picker.RaiseEvent(new RoutedEventArgs(DropDownOpenedEvent, picker));
        }
        else
        {
            bool confirme = !picker._annulation
                && (picker._choixExplicite
                    || picker.SelectedColor != picker._couleurOuverture
                    || picker.IsEmpty != picker._videOuverture);
            if (confirme)
            {
                picker.RaiseEvent(new ColorConfirmedEventArgs(
                    ColorConfirmedEvent,
                    picker._couleurOuverture,
                    picker.SelectedColor,
                    picker._videOuverture,
                    picker.IsEmpty));
            }
            if (!SilentUpdate.IsSilent) picker.RaiseEvent(new RoutedEventArgs(DropDownClosedEvent, picker));
        }
    }

    private static void OnPresetColorsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ColorPickerCustom picker)
        {
            if (e.OldValue is ObservableCollection<Media.Color> ancienne)
                ancienne.CollectionChanged -= picker.PresetColors_CollectionChanged;
            if (e.NewValue is ObservableCollection<Media.Color> nouvelle)
                nouvelle.CollectionChanged += picker.PresetColors_CollectionChanged;
            picker.RefreshPresets();
        }
    }

    private void PresetColors_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        RefreshPresets();
    }

    private static void OnHexWatermarkChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ColorPickerCustom picker) picker.RefreshHexWatermark();
    }

    private static void OnUiLanguageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ColorPickerCustom picker) picker.RefreshLangueUi();
    }

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ColorPickerCustom picker) picker.RefreshNeon();
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ColorPickerCustom picker) picker.RefreshBadge();
    }

    #endregion

    #region Langue (textes embarqués, nouveau v57)

    // --- Langue de l'interface du contrôle (v57) ---
    // Textes embarqués (FR/EN/DE/ES) : le contrôle se suffit à
    // lui-même, sans le gestionnaire de langue de la vitrine.
    // La langue effective vient de UiLanguage, sinon de la
    // Language héritée ; hors des 4 langues, les textes
    // retombent en anglais (Samuel, 2026-12-01, décision v55
    // étendue à ColorPicker en v57). Même mécanisme que
    // RichTextBoxCustom (v55) et FilePickerCustom (v56) :
    // résolution partagée LanguageResolver (Common.cs), tables
    // ici, textes posés en code sur les parties du template
    // (RefreshLangueUi) — les littéraux du template ne sont
    // que l'état d'avant OnApplyTemplate.

    private static readonly Dictionary<string, string> TextesFr = new()
    {
        { "ColorPicker_NoColor", "Aucune couleur" },
        { "ColorPicker_Copy", "Copier" },
        { "ColorPicker_Copied", "Copié !" },
        { "ColorPicker_Channel_Red", "R" },
        { "ColorPicker_Channel_Green", "V" },
        { "ColorPicker_Channel_Blue", "B" },
    };

    private static readonly Dictionary<string, string> TextesEn = new()
    {
        { "ColorPicker_NoColor", "No color" },
        { "ColorPicker_Copy", "Copy" },
        { "ColorPicker_Copied", "Copied!" },
        { "ColorPicker_Channel_Red", "R" },
        { "ColorPicker_Channel_Green", "G" },
        { "ColorPicker_Channel_Blue", "B" },
    };

    private static readonly Dictionary<string, string> TextesDe = new()
    {
        { "ColorPicker_NoColor", "Keine Farbe" },
        { "ColorPicker_Copy", "Kopieren" },
        { "ColorPicker_Copied", "Kopiert!" },
        { "ColorPicker_Channel_Red", "R" },
        { "ColorPicker_Channel_Green", "G" },
        { "ColorPicker_Channel_Blue", "B" },
    };

    private static readonly Dictionary<string, string> TextesEs = new()
    {
        { "ColorPicker_NoColor", "Sin color" },
        { "ColorPicker_Copy", "Copiar" },
        { "ColorPicker_Copied", "¡Copiado!" },
        { "ColorPicker_Channel_Red", "R" },
        { "ColorPicker_Channel_Green", "V" },
        { "ColorPicker_Channel_Blue", "A" },
    };

    // Texte d'interface dans la langue effective : table
    // embarquée choisie par LanguageResolver (UiLanguage, sinon
    // Language héritée ; hors fr/de/es -> anglais), sinon le
    // repli anglais du site d'appel si la clé est absente.
    private string TexteLangue(string cle, string repliAnglais)
    {
        Dictionary<string, string> table =
            LanguageResolver.ResolveTableKey(UiLanguage, Language.IetfLanguageTag) switch
            {
                "fr" => TextesFr,
                "de" => TextesDe,
                "es" => TextesEs,
                _ => TextesEn,
            };
        return table.TryGetValue(cle, out string? valeur) ? valeur : repliAnglais;
    }

    // Rafraîchit les textes affichés dans la langue effective :
    // « Aucune couleur » (champ et bouton de la Popup), bouton
    // « Copier » et lettres des curseurs. Appelé au changement
    // de UiLanguage, au changement de la Language héritée, au
    // Loaded et dans OnApplyTemplate. Chaque champ est gardé
    // null (template pas encore appliqué pendant le chargement).
    // Le retour « Copié ! » en cours est arrêté : le bouton
    // reprend « Copier » dans la nouvelle langue.
    private void RefreshLangueUi()
    {
        _copyFeedbackTimer?.Stop();
        if (_emptyText != null) _emptyText.Text = TexteLangue("ColorPicker_NoColor", "No color");
        if (_clearColorText != null) _clearColorText.Text = TexteLangue("ColorPicker_NoColor", "No color");
        else if (_clearColorButton != null) _clearColorButton.Content = TexteLangue("ColorPicker_NoColor", "No color");
        if (_copyHexButton != null) _copyHexButton.Content = TexteLangue("ColorPicker_Copy", "Copy");
        if (_labelR != null) _labelR.Text = TexteLangue("ColorPicker_Channel_Red", "R");
        if (_labelV != null) _labelV.Text = TexteLangue("ColorPicker_Channel_Green", "G");
        if (_labelB != null) _labelB.Text = TexteLangue("ColorPicker_Channel_Blue", "B");
    }

    #endregion

    #region Synchronisation (SelectedColor <-> curseurs / Hex)

    /// <summary>
    /// Recopie SelectedColor vers les curseurs, leurs valeurs et le
    /// champ Hex. Appelée par le callback de SelectedColor et dans
    /// OnApplyTemplate (RA6.2 : état initial). Le drapeau _isSyncing
    /// empêche les handlers des curseurs de réécrire SelectedColor
    /// pendant la recopie (boucle de mise à jour).
    /// </summary>
    private void RefreshFromColor()
    {
        if (_isSyncing) return;
        _isSyncing = true;
        try
        {
            Media.Color couleur = SelectedColor;
            if (_sliderR != null) _sliderR.Value = couleur.R;
            if (_sliderV != null) _sliderV.Value = couleur.G;
            if (_sliderB != null) _sliderB.Value = couleur.B;
            if (_valueR != null) _valueR.Text = couleur.R.ToString(CultureInfo.InvariantCulture);
            if (_valueV != null) _valueV.Text = couleur.G.ToString(CultureInfo.InvariantCulture);
            if (_valueB != null) _valueB.Text = couleur.B.ToString(CultureInfo.InvariantCulture);
            // On n'écrase pas la frappe en cours : si l'utilisateur
            // est en train de taper dans le champ Hex, son texte
            // reste tel quel jusqu'à Entrée / perte de focus.
            if (_hexBox != null && !_hexBox.IsFocused)
                _hexBox.Text = ToHex(couleur);
            RefreshHexWatermark();
        }
        finally
        {
            _isSyncing = false;
        }
    }

    /// <summary>
    /// Watermark du champ Hex : visible seulement quand le champ est
    /// vide (RA6.1 : null guard, TextChanged se déclenche au parsing).
    /// </summary>
    private void RefreshHexWatermark()
    {
        if (_hexWatermark == null || _hexBox == null) return;
        _hexWatermark.Visibility = string.IsNullOrEmpty(_hexBox.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    /// <summary>
    /// Reconstruit la palette cliquable à partir de PresetColors.
    /// Chaque pastille est un vrai Button (clavier + Tab) avec un
    /// template simple (bordure + fond = la couleur).
    /// </summary>
    // Bordure des pastilles quand PresetSwatchBorderBrush vaut
    // null : le gris d'avant (#FFABADB3). Même gris que la bordure
    // du cadre du dropdown (voir DefaultDropdownBorderBrush).
    private static readonly Brush DefaultPresetSwatchBorderBrush =
        PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFABADB3"));

    private void RefreshPresets()
    {
        if (_presetGrid == null) return;
        _presetGrid.Children.Clear();
        if (PresetColors == null) return;
        // Taille / espacement pilotés par les propriétés (nouveau
        // v53, P28), bornés pour rester cliquables et ne pas planter
        // (une valeur NaN / négative / trop petite est ramenée dans
        // l'intervalle, sans toucher à la propriété elle-même).
        double taille = double.IsNaN(PresetSwatchSize) ? 24.0 : Math.Max(8.0, PresetSwatchSize);
        double espacement = double.IsNaN(PresetSwatchSpacing) ? 2.0 : Math.Max(0.0, PresetSwatchSpacing);
        foreach (Media.Color couleur in PresetColors)
        {
            Controls.Button pastille = new()
            {
                Tag = couleur,
                Width = taille,
                Height = taille,
                Margin = new Thickness(espacement),
                SnapsToDevicePixels = true, // v45 : bords nets
                FocusVisualStyle = null,
                Background = PinceauHelper.Gele(couleur),
                BorderBrush = PresetSwatchBorderBrush ?? DefaultPresetSwatchBorderBrush,
                BorderThickness = new Thickness(1),
                Template = BuildPresetButtonTemplate(
                    PresetSwatchCornerRadius,
                    PresetSwatchHoverBorderBrush ?? Media.Brushes.Black)
            };
            pastille.Click += PresetButton_Click;
            _presetGrid.Children.Add(pastille);
        }
    }

    // Bouton « Aucune couleur » (nouveau v56, visible seulement
    // si AllowEmpty) : pose l'état vide et referme la Popup.
    // SelectedColor garde la dernière couleur choisie.
    private void ClearColorButton_Click(object sender, RoutedEventArgs e)
    {
        _choixExplicite = true;
        SetCurrentValue(IsEmptyProperty, true);
        SetCurrentValue(IsDropDownOpenProperty, false);
        Focus();
    }

    // Clic sur une pastille : la couleur est choisie et la Popup se
    // referme (le clic a déjà posé la sélection via SelectedColor).
    private void PresetButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Controls.Button pastille && pastille.Tag is Media.Color couleur)
        {
            _choixExplicite = true;
            SetCurrentValue(SelectedColorProperty, couleur);
            SetCurrentValue(IsEmptyProperty, false);
            SetCurrentValue(IsDropDownOpenProperty, false);
            Focus();
        }
    }

    #endregion

    #region Curseurs R / V / B et champ Hex

    // Un curseur a bougé : on reconstruit la couleur à partir des
    // trois curseurs. RA6.1 : null guards (ValueChanged se déclenche
    // pendant le parsing, avant que les trois curseurs existent).
    // Le drapeau _isSyncing ignore les mouvements qu'on vient juste
    // de poser nous-mêmes dans RefreshFromColor.
    private void Slider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isSyncing) return;
        if (_sliderR == null || _sliderV == null || _sliderB == null) return;
        // Bouger un curseur, c'est choisir une couleur : on sort de
        // l'état vide même si la couleur reconstruite égale celle
        // gardée en mémoire (nouveau v56).
        if (IsEmpty) SetCurrentValue(IsEmptyProperty, false);
        // Alpha préservé (v58, W9) : les curseurs ne règlent que
        // R/V/B, l'alpha de la couleur courante (posé par un code
        // #AARRGGBB) survit au mouvement d'un curseur au lieu
        // d'être ramené à opaque par FromRgb.
        Media.Color couleur = Media.Color.FromArgb(
            SelectedColor.A,
            (byte)_sliderR.Value,
            (byte)_sliderV.Value,
            (byte)_sliderB.Value);
        if (couleur != SelectedColor)
            SetCurrentValue(SelectedColorProperty, couleur);
    }

    // Frappe dans le champ Hex : le watermark apparaît / disparaît.
    private void HexBox_TextChanged(object sender, Controls.TextChangedEventArgs e)
    {
        RefreshHexWatermark();
    }

    // Entrée = valider le code hex, Échap = annuler la frappe et
    // refermer la Popup (le champ reprend la couleur courante).
    private void HexBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (_hexBox == null) return;
        if (e.Key == Key.Enter)
        {
            CommitHex();
            SetCurrentValue(IsDropDownOpenProperty, false);
            Focus();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            AnnulerEtFermer();
            e.Handled = true;
        }
    }

    // Perte de focus = valider aussi (comme le DatePickerCustom :
    // Entrée et perte de focus partagent la même méthode).
    private void HexBox_LostFocus(object sender, RoutedEventArgs e)
    {
        CommitHex();
    }

    /// <summary>
    /// Valide le contenu du champ Hex : si c'est un code valide, la
    /// couleur change (et ColorChanged se déclenche) ; sinon le champ
    /// reprend la couleur courante (l'ancienne valeur revient, rien
    /// n'est perdu). RA6.1 : null guard.
    /// </summary>
    private void CommitHex()
    {
        if (_hexBox == null) return;
        if (TryParseHex(_hexBox.Text, out Media.Color couleur))
        {
            _choixExplicite = true;
            if (IsEmpty) SetCurrentValue(IsEmptyProperty, false);
            if (couleur != SelectedColor)
                SetCurrentValue(SelectedColorProperty, couleur);
            else
                _hexBox.Text = ToHex(couleur);
        }
        else
        {
            _hexBox.Text = ToHex(SelectedColor);
        }
        RefreshHexWatermark();
    }

    /// <summary>
    /// Formate une couleur en "#RRGGBB" si elle est opaque, en
    /// "#AARRGGBB" si son alpha est sous 255 (nouveau v58, W9 :
    /// l'alpha survit à l'aller-retour hex — avant, ToHex le
    /// perdait et "#80FF0000" relu donnait un rouge opaque).
    /// Majuscules, invariant. TryParseHex(ToHex(c)) == c pour
    /// toute couleur, alpha compris.
    /// </summary>
    public static string ToHex(Media.Color couleur)
    {
        return couleur.A == 0xFF
            ? string.Create(CultureInfo.InvariantCulture,
                $"#{couleur.R:X2}{couleur.G:X2}{couleur.B:X2}")
            : string.Create(CultureInfo.InvariantCulture,
                $"#{couleur.A:X2}{couleur.R:X2}{couleur.G:X2}{couleur.B:X2}");
    }

    /// <summary>
    /// Lit un code hex : "#RRGGBB" ou "RRGGBB" (opaque),
    /// "#AARRGGBB" (alpha explicite, nouveau v58 W9 — comme le
    /// ColorConverter de WPF), et les formes courtes "#RGB"
    /// (chaque chiffre doublé : "#F0A" = "#FF00AA") et "#ARGB"
    /// ("#8F00" = "#88FF0000"). Espaces autour tolérés, casse
    /// indifférente. Tout le reste est refusé (le champ reprend
    /// alors la couleur courante).
    /// </summary>
    public static bool TryParseHex(string? texte, out Media.Color couleur)
    {
        couleur = Media.Colors.Black;
        if (string.IsNullOrWhiteSpace(texte)) return false;
        string hex = texte.Trim();
        if (hex.StartsWith("#", StringComparison.Ordinal))
            hex = hex[1..];
        if (hex.Length == 3)
        {
            hex = new string(new[]
            {
                hex[0], hex[0], hex[1], hex[1], hex[2], hex[2]
            });
        }
        else if (hex.Length == 4)
        {
            hex = new string(new[]
            {
                hex[0], hex[0], hex[1], hex[1], hex[2], hex[2], hex[3], hex[3]
            });
        }
        if (hex.Length == 6) hex = "FF" + hex;
        if (hex.Length != 8) return false;
        // uint, pas int : un alpha >= 0x80 dépasse int.MaxValue
        // et int.TryParse refuserait "#80FF0000".
        if (!uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint valeur))
            return false;
        couleur = Media.Color.FromArgb(
            (byte)(valeur >> 24),
            (byte)(valeur >> 16),
            (byte)(valeur >> 8),
            (byte)valeur);
        return true;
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
        BadgeHelper.UpdateBadge(_badge, BadgeText, BadgeBackground, BadgeForeground, BadgeBorderBrush, BadgeBorderThickness);
        BadgeHelper.PositionBadge(_badge, BadgePosition);
    }

    #endregion

    #region Template et événements

    // La Language héritée change (xml:lang de la fenêtre, bascule
    // de langue de l'app hôte) : les textes suivent, comme au
    // changement de UiLanguage (v57). RefreshLangueUi garde ses
    // champs null (template pas encore appliqué).
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == LanguageProperty) RefreshLangueUi();
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // On se désabonne d'abord (sécurité si le template est réappliqué, RA6.3).
        if (_fieldButton != null) _fieldButton.Click -= FieldButton_Click;
        if (_popup != null) _popup.Opened -= Popup_Opened;
        if (_popup != null) _popup.Closed -= Popup_Closed;
        if (_sliderR != null) _sliderR.ValueChanged -= Slider_ValueChanged;
        if (_sliderV != null) _sliderV.ValueChanged -= Slider_ValueChanged;
        if (_sliderB != null) _sliderB.ValueChanged -= Slider_ValueChanged;
        if (_hexBox != null)
        {
            _hexBox.TextChanged -= HexBox_TextChanged;
            _hexBox.KeyDown -= HexBox_KeyDown;
            _hexBox.LostFocus -= HexBox_LostFocus;
        }
        if (_copyHexButton != null) _copyHexButton.Click -= CopyHexButton_Click;
        if (_clearColorButton != null) _clearColorButton.Click -= ClearColorButton_Click;
        if (_popup?.Child is UIElement ancienContenuPopup)
            ancienContenuPopup.PreviewKeyDown -= PopupChild_PreviewKeyDown;
        if (_copyFeedbackTimer != null)
        {
            _copyFeedbackTimer.Tick -= CopyFeedbackTimer_Tick;
            _copyFeedbackTimer.Stop();
        }

        _fieldButton = Template.FindName("fieldButton", this) as Controls.Button;
        _popup = Template.FindName("popup", this) as Popup;
        _presetGrid = Template.FindName("presetGrid", this) as UniformGrid;
        _sliderR = Template.FindName("sliderR", this) as Controls.Slider;
        _sliderV = Template.FindName("sliderV", this) as Controls.Slider;
        _sliderB = Template.FindName("sliderB", this) as Controls.Slider;
        _valueR = Template.FindName("valueR", this) as Controls.TextBlock;
        _valueV = Template.FindName("valueV", this) as Controls.TextBlock;
        _valueB = Template.FindName("valueB", this) as Controls.TextBlock;
        _hexBox = Template.FindName("hexBox", this) as Controls.TextBox;
        _copyHexButton = Template.FindName("copyHexButton", this) as Controls.Button;
        _clearColorButton = Template.FindName("clearColorButton", this) as Controls.Button;
        _clearColorText = Template.FindName("clearColorText", this) as Controls.TextBlock;
        _hexWatermark = Template.FindName("hexWatermark", this) as Controls.TextBlock;
        _emptyText = Template.FindName("emptyText", this) as Controls.TextBlock;
        _labelR = Template.FindName("labelR", this) as Controls.TextBlock;
        _labelV = Template.FindName("labelV", this) as Controls.TextBlock;
        _labelB = Template.FindName("labelB", this) as Controls.TextBlock;
        _glowBorder = Template.FindName("glowBorder", this) as Border;
        Grid? fieldGrid = Template.FindName("fieldGrid", this) as Grid;

        if (_fieldButton != null) _fieldButton.Click += FieldButton_Click;
        if (_popup != null)
        {
            _popup.PlacementTarget = this;
            _popup.Opened += Popup_Opened;
            _popup.Closed += Popup_Closed;
            if (_popup.Child is UIElement contenuPopup)
                contenuPopup.PreviewKeyDown += PopupChild_PreviewKeyDown;
        }
        if (_sliderR != null) _sliderR.ValueChanged += Slider_ValueChanged;
        if (_sliderV != null) _sliderV.ValueChanged += Slider_ValueChanged;
        if (_sliderB != null) _sliderB.ValueChanged += Slider_ValueChanged;
        if (_hexBox != null)
        {
            _hexBox.TextChanged += HexBox_TextChanged;
            _hexBox.KeyDown += HexBox_KeyDown;
            _hexBox.LostFocus += HexBox_LostFocus;
        }
        if (_copyHexButton != null) _copyHexButton.Click += CopyHexButton_Click;
        if (_clearColorButton != null) _clearColorButton.Click += ClearColorButton_Click;

        // État initial (RA6.2) : la palette, les curseurs et le champ
        // Hex reflètent SelectedColor dès l'affichage.
        RefreshPresets();
        RefreshFromColor();
        RefreshNeon();
        AttachBadge(fieldGrid);
        RefreshBadge();
        RefreshLangueUi();
    }

    private void FieldButton_Click(object sender, RoutedEventArgs e)
    {
        SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);
    }

    // Bouton « Copier » (nouveau v46) : copie le code Hex de la
    // couleur choisie dans le presse-papiers, et affiche « Copié ! »
    // pendant un instant. Le presse-papiers peut être occupé par une
    // autre appli : on ignore l'échec (meilleur effort, pas de crash).
    private void CopyHexButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Clipboard.SetText(ToHex(SelectedColor));
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            return;
        }
        if (_copyHexButton != null) _copyHexButton.Content = TexteLangue("ColorPicker_Copied", "Copied!");
        _copyFeedbackTimer ??= new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.2) };
        _copyFeedbackTimer.Tick -= CopyFeedbackTimer_Tick;
        _copyFeedbackTimer.Tick += CopyFeedbackTimer_Tick;
        _copyFeedbackTimer.Start();
    }

    private void CopyFeedbackTimer_Tick(object? sender, EventArgs e)
    {
        _copyFeedbackTimer?.Stop();
        if (_copyHexButton != null) _copyHexButton.Content = TexteLangue("ColorPicker_Copy", "Copy");
    }

    // La Popup vient de s'ouvrir : le focus va au champ Hex (on peut
    // taper un code tout de suite) et on commence à suivre le champ.
    private void Popup_Opened(object? sender, EventArgs e)
    {
        _hexBox?.Focus();

        // La Popup doit suivre le champ quand on défile (un Popup ne
        // le fait pas tout seul : c'est une fenêtre à part). On
        // surveille la position tant que la Popup est ouverte.
        // Garde VIE-02 (v58) : sans PresentationSource (contrôle
        // déconnecté de l'arbre), PointToScreen lèverait
        // InvalidOperationException — on ne démarre pas le suivi.
        if (PresentationSource.FromVisual(this) == null) return;
        _dernierePosition = PointToScreen(new Point(0, 0));
        LayoutUpdated -= SuivreCible;
        LayoutUpdated += SuivreCible;
    }

    private void Popup_Closed(object? sender, EventArgs e)
    {
        LayoutUpdated -= SuivreCible;
        // La Popup se referme : une frappe hex non validée est
        // annulée, le champ reprend la couleur courante.
        if (_hexBox != null && !_hexBox.IsFocused)
            _hexBox.Text = ToHex(SelectedColor);
    }

    // Retrait du parent pendant que la Popup est ouverte (v58,
    // VIE-02) : on ferme proprement — IsDropDownOpen à faux lève
    // DropDownClosed (et ColorConfirmed si un choix était en
    // cours) comme une fermeture normale, via le callback du
    // DP, et ferme la Popup (binding TwoWay), qui se désabonne
    // de LayoutUpdated dans Popup_Closed. Sans ça, le suivi
    // appelait PointToScreen sur un visuel déconnecté et
    // plantait, et la Popup restait orpheline. Ré-ajouté au
    // parent, le contrôle rouvre normalement.
    private void OnUnloadedFermerPopup(object sender, RoutedEventArgs e)
    {
        LayoutUpdated -= SuivreCible;
        if (IsDropDownOpen) SetCurrentValue(IsDropDownOpenProperty, false);
    }

    private void SuivreCible(object? sender, EventArgs e)
    {
        if (_popup == null || !_popup.IsOpen) return;
        // Garde VIE-02 (v58) : déconnecté de l'arbre (retrait du
        // parent en cours), PointToScreen lèverait — on laisse
        // passer ce LayoutUpdated, la fermeture au Unloaded suit.
        if (PresentationSource.FromVisual(this) == null) return;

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

    // Échap dans la Popup (nouveau v56) : annulation complète.
    // Les curseurs appliquent en direct (ColorChanged en continu),
    // donc annuler veut dire restaurer la couleur et l'état vide
    // d'ouverture — ColorChanged se déclenche pour la restauration
    // (la valeur finale redevient celle d'ouverture) — puis fermer
    // sans ColorConfirmed. Avant la v56, Échap ne fermait que la
    // Popup et gardait les mouvements de curseurs : c'est le seul
    // changement de comportement, et il rend Échap cohérent avec
    // « pas de choix ». Le clic extérieur, lui, confirme toujours
    // les changements faits (modèle en direct inchangé).
    private void AnnulerEtFermer()
    {
        _annulation = true;
        _restauration = true;
        try
        {
            SetCurrentValue(SelectedColorProperty, _couleurOuverture);
            SetCurrentValue(IsEmptyProperty, _videOuverture);
        }
        finally
        {
            _restauration = false;
        }
        if (_hexBox != null) _hexBox.Text = ToHex(SelectedColor);
        SetCurrentValue(IsDropDownOpenProperty, false);
        Focus();
    }

    // Échap n'importe où dans la Popup (curseur, pastille, bouton
    // « Copier »...) : les touches dans un Popup ne remontent pas
    // jusqu'au contrôle (fenêtre séparée), donc on écoute en
    // PreviewKeyDown sur le contenu du Popup. Le champ Hex a son
    // propre Échap (HexBox_KeyDown) : il marque Handled, mais le
    // Preview passe avant — AnnulerEtFermer fait la même chose
    // (restaure + ferme), donc un seul chemin, pas de double.
    private void PopupChild_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            AnnulerEtFermer();
            e.Handled = true;
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (!IsDropDownOpen && (e.Key == Key.Down || e.Key == Key.Enter || e.Key == Key.Space))
        {
            SetCurrentValue(IsDropDownOpenProperty, true);
            e.Handled = true;
        }
        else if (IsDropDownOpen && e.Key == Key.Escape)
        {
            AnnulerEtFermer();
            e.Handled = true;
        }
    }

    /// <summary>
    /// Largeur désirée : si le conteneur ne donne pas de largeur
    /// (Canvas, colonne Auto, StackPanel...), la largeur désirée
    /// serait celle du texte hex et le champ grandirait avec.
    /// On plafonne à MinWidth (200 par défaut) : le champ garde sa
    /// taille, comme un ComboBox classique dans une grille.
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

    // Bordure du cadre du dropdown quand DropdownBorderBrush vaut
    // null : le gris d'avant (#FFABADB3).
    private static readonly Brush DefaultDropdownBorderBrush =
        PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFABADB3"));

    // Fond de l'aperçu quand IsEmpty est vrai (nouveau v56) : un
    // damier blanc / gris clair (la convention « transparent /
    // aucune couleur ») barré d'une diagonale rouge (#FFE53935, le
    // rouge des badges de la librairie). Dessiné en code, gelé,
    // partagé par tous les pickers.
    private static readonly Brush EmptySwatchBrush = BuildEmptySwatchBrush();

    private static Brush BuildEmptySwatchBrush()
    {
        DrawingGroup dessin = new();
        dessin.Children.Add(new GeometryDrawing(
            Media.Brushes.White, null,
            new RectangleGeometry(new Rect(0, 0, 28, 28))));
        SolidColorBrush gris = new((Color)ColorConverter.ConvertFromString("#FFD9D9D9"));
        foreach ((double x, double y) in new[]
        {
            (0.0, 0.0), (14.0, 0.0), (7.0, 7.0), (21.0, 7.0),
            (0.0, 14.0), (14.0, 14.0), (7.0, 21.0), (21.0, 21.0)
        })
        {
            dessin.Children.Add(new GeometryDrawing(
                gris, null,
                new RectangleGeometry(new Rect(x, y, 7, 7))));
        }
        dessin.Children.Add(new GeometryDrawing(
            null,
            new Pen(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FFE53935")), 2.5),
            new LineGeometry(new Point(2, 26), new Point(26, 2))));
        DrawingBrush pinceau = new(dessin) { Stretch = Stretch.Fill };
        pinceau.Freeze();
        return pinceau;
    }

    private Controls.ControlTemplate BuildTemplate()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        // Grille racine : DEUX couches superposées.
        // - "glowBorder" : le fond + la bordure du champ (c'est elle
        //   qui porte la lueur néon).
        // - "fieldButton" : le champ cliquable (aperçu + hex + flèche),
        //   SANS effet -> reste net et lisible.
        // - "popup" : la palette + curseurs + champ Hex (fenêtre
        //   flottante, ne prend pas de place dans la mise en page).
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

        // Bouton du champ : transparent, il couvre tout le champ.
        // (Le focus reste sur lui : c'est l'arrêt Tab du contrôle.)
        FrameworkElementFactory fieldButton = new(typeof(Controls.Button));
        fieldButton.Name = "fieldButton";
        fieldButton.SetValue(Controls.Control.BackgroundProperty, Media.Brushes.Transparent);
        fieldButton.SetValue(Controls.Control.BorderThicknessProperty, new Thickness(0));
        fieldButton.SetValue(Controls.Control.TemplateProperty, BuildFieldButtonTemplate());

        // Contenu du bouton : [aperçu | code hex | flèche ▼].
        // Marge = le Padding du contrôle (rien ne touche les coins arrondis).
        FrameworkElementFactory contentGrid = new(typeof(Controls.Grid));
        contentGrid.SetBinding(
            FrameworkElement.MarginProperty,
            new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });

        FrameworkElementFactory colSwatch = new(typeof(ColumnDefinition));
        colSwatch.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        FrameworkElementFactory colHex = new(typeof(ColumnDefinition));
        colHex.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
        FrameworkElementFactory colArrow = new(typeof(ColumnDefinition));
        colArrow.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        contentGrid.AppendChild(colSwatch);
        contentGrid.AppendChild(colHex);
        contentGrid.AppendChild(colArrow);

        // L'aperçu : un rectangle qui montre la couleur choisie,
        // visible même quand la Popup est fermée. Ses coins suivent
        // le CornerRadius du champ.
        FrameworkElementFactory swatch = new(typeof(Controls.Border));
        swatch.Name = "swatchBorder";
        swatch.SetValue(Controls.Grid.ColumnProperty, 0);
        swatch.SetValue(FrameworkElement.WidthProperty, 28.0);
        swatch.SetValue(FrameworkElement.HeightProperty, 28.0);
        swatch.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        swatch.SetValue(Controls.Border.BorderThicknessProperty, new Thickness(1));
        // v45 : bords nets, pas de flou de demi-pixel.
        swatch.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        swatch.SetBinding(
            Controls.Border.BorderBrushProperty,
            new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
        swatch.SetBinding(
            Controls.Border.CornerRadiusProperty,
            new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });
        swatch.SetBinding(
            Controls.Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(SelectedColor))
            {
                RelativeSource = templatedParent,
                Converter = new ColorToBrushConverter()
            });

        // Le code hex de la couleur choisie, à côté de l'aperçu.
        FrameworkElementFactory hexText = new(typeof(Controls.TextBlock));
        hexText.Name = "hexText";
        hexText.SetValue(Controls.Grid.ColumnProperty, 1);
        hexText.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        hexText.SetValue(FrameworkElement.MarginProperty, new Thickness(8, 0, 0, 0));
        hexText.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        hexText.SetBinding(
            Controls.TextBlock.FontSizeProperty,
            new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });
        hexText.SetBinding(
            Controls.TextBlock.TextProperty,
            new WPF.Data.Binding(nameof(SelectedColor))
            {
                RelativeSource = templatedParent,
                Converter = new ColorToHexConverter()
            });

        FrameworkElementFactory arrow = new(typeof(Controls.TextBlock));
        arrow.SetValue(Controls.Grid.ColumnProperty, 2);
        arrow.SetValue(Controls.TextBlock.TextProperty, "▼");
        arrow.SetValue(Controls.TextBlock.FontSizeProperty, 10.0);
        arrow.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        arrow.SetValue(FrameworkElement.MarginProperty, new Thickness(6, 0, 2, 0));
        arrow.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });

        // État vide (nouveau v56) : un second aperçu par-dessus le
        // premier (damier barré, voir EmptySwatchBrush) et le texte
        // « Aucune couleur » à la place du code hex. Cachés par
        // défaut, montrés par le trigger IsEmpty (voir plus bas).
        FrameworkElementFactory swatchEmpty = new(typeof(Controls.Border));
        swatchEmpty.Name = "swatchEmptyBorder";
        swatchEmpty.SetValue(Controls.Grid.ColumnProperty, 0);
        swatchEmpty.SetValue(FrameworkElement.WidthProperty, 28.0);
        swatchEmpty.SetValue(FrameworkElement.HeightProperty, 28.0);
        swatchEmpty.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        swatchEmpty.SetValue(Controls.Border.BorderThicknessProperty, new Thickness(1));
        swatchEmpty.SetValue(UIElement.SnapsToDevicePixelsProperty, true);
        swatchEmpty.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        swatchEmpty.SetValue(UIElement.IsHitTestVisibleProperty, false);
        swatchEmpty.SetValue(Controls.Border.BackgroundProperty, EmptySwatchBrush);
        swatchEmpty.SetBinding(
            Controls.Border.BorderBrushProperty,
            new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
        swatchEmpty.SetBinding(
            Controls.Border.CornerRadiusProperty,
            new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });

        FrameworkElementFactory emptyText = new(typeof(Controls.TextBlock));
        emptyText.Name = "emptyText";
        emptyText.SetValue(Controls.Grid.ColumnProperty, 1);
        emptyText.SetValue(Controls.TextBlock.TextProperty, "No color");
        emptyText.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        emptyText.SetValue(FrameworkElement.MarginProperty, new Thickness(8, 0, 0, 0));
        emptyText.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        emptyText.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        emptyText.SetBinding(
            Controls.TextBlock.FontSizeProperty,
            new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });

        contentGrid.AppendChild(swatch);
        contentGrid.AppendChild(swatchEmpty);
        contentGrid.AppendChild(hexText);
        contentGrid.AppendChild(emptyText);
        contentGrid.AppendChild(arrow);
        fieldButton.AppendChild(contentGrid);

        rootGrid.AppendChild(border);
        rootGrid.AppendChild(fieldButton);

        // La Popup : StaysOpen=false, un clic ailleurs la ferme.
        // (Une Popup peut être enfant de la grille du template : elle
        // ne prend pas de place dans la mise en page, elle s'affiche
        // comme une fenêtre séparée.)
        FrameworkElementFactory popup = new(typeof(Popup));
        popup.Name = "popup";
        popup.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
        popup.SetValue(Popup.VerticalOffsetProperty, 2.0);
        popup.SetValue(Popup.StaysOpenProperty, false);
        popup.SetValue(Popup.AllowsTransparencyProperty, true);
        // G2 (v53) : PAS de Width fixe ici. Avant, la Popup avait
        // exactement la largeur du champ, alors que la palette a une
        // largeur minimale fixe — 8 colonnes × (PresetSwatchSize +
        // 2 × PresetSwatchSpacing) + les marges (246 px par défaut) :
        // dès que le champ était plus étroit (MinWidth 200, 220 dans
        // le générateur…), les pastilles de droite dépassaient de la
        // Popup et étaient coupées. La largeur minimale est posée
        // sur le cadre (dropBorder, voir plus bas) : la Popup fait
        // au moins la largeur du champ et s'élargit à la largeur de
        // son contenu quand il le faut — même patron que le
        // calendrier du DatePickerCustom (P2, v53). Le retournement
        // vertical (pas assez de place en bas → la Popup s'ouvre
        // au-dessus) est automatique en WPF pour PlacementMode.Bottom.
        popup.SetBinding(
            Popup.IsOpenProperty,
            new WPF.Data.Binding(nameof(IsDropDownOpen))
            {
                RelativeSource = templatedParent,
                Mode = WPF.Data.BindingMode.TwoWay
            });

        FrameworkElementFactory dropBorder = new(typeof(Controls.Border));
        // Cadre du dropdown (nouveau v53, P28) : fond =
        // DropdownBackground, sinon blanc (comme avant) ; bordure =
        // DropdownBorderBrush, sinon gris #FFABADB3 (comme avant) ;
        // coins = DropdownCornerRadius, sinon le CornerRadius du
        // champ (comme avant). Les retombées passent par les
        // convertisseurs « premier non nul » (RA5.1).
        MultiBinding dropBackgroundBinding = new() { Converter = new FirstNonNullBrushConverter() };
        dropBackgroundBinding.Bindings.Add(new WPF.Data.Binding(nameof(DropdownBackground)) { RelativeSource = templatedParent });
        dropBackgroundBinding.Bindings.Add(new WPF.Data.Binding { Source = Media.Brushes.White });
        dropBorder.SetBinding(
            Controls.Border.BackgroundProperty, dropBackgroundBinding);
        MultiBinding dropBorderBrushBinding = new() { Converter = new FirstNonNullBrushConverter() };
        dropBorderBrushBinding.Bindings.Add(new WPF.Data.Binding(nameof(DropdownBorderBrush)) { RelativeSource = templatedParent });
        dropBorderBrushBinding.Bindings.Add(new WPF.Data.Binding { Source = DefaultDropdownBorderBrush });
        dropBorder.SetBinding(
            Controls.Border.BorderBrushProperty, dropBorderBrushBinding);
        dropBorder.SetBinding(
            Controls.Border.BorderThicknessProperty,
            new WPF.Data.Binding(nameof(DropdownBorderThickness)) { RelativeSource = templatedParent });
        MultiBinding dropCornerRadiusBinding = new() { Converter = new FirstNonNullCornerRadiusConverter() };
        dropCornerRadiusBinding.Bindings.Add(new WPF.Data.Binding(nameof(DropdownCornerRadius)) { RelativeSource = templatedParent });
        dropCornerRadiusBinding.Bindings.Add(new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });
        dropBorder.SetBinding(
            Controls.Border.CornerRadiusProperty, dropCornerRadiusBinding);
        // G2 (v53) : largeur minimale = largeur du champ. Avant,
        // la Popup avait une Width fixe = largeur du champ, alors
        // que son contenu fait ~246 px par défaut : dès que le champ
        // était plus étroit que son contenu, les pastilles de droite
        // étaient coupées. MinWidth (pas Width) : si le champ est
        // plus large que le contenu, c'est le champ qui donne la
        // largeur, comme avant.
        dropBorder.SetBinding(
            FrameworkElement.MinWidthProperty,
            new WPF.Data.Binding(nameof(ActualWidth)) { RelativeSource = templatedParent });

        FrameworkElementFactory popupPanel = new(typeof(Controls.StackPanel));
        popupPanel.SetValue(FrameworkElement.MarginProperty, new Thickness(10));

        // Palette prédéfinie : 8 pastilles par rangée, remplies en
        // code (RefreshPresets) à partir de PresetColors.
        FrameworkElementFactory presetGrid = new(typeof(UniformGrid));
        presetGrid.Name = "presetGrid";
        presetGrid.SetValue(UniformGrid.ColumnsProperty, 8);
        presetGrid.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 0, 8));
        popupPanel.AppendChild(presetGrid);

        // Bouton « Aucune couleur » (nouveau v56) : visible
        // seulement si AllowEmpty (trigger plus bas), caché sinon —
        // avec AllowEmpty = False, la Popup est exactement celle
        // d'avant.
        FrameworkElementFactory clearColorButton = new(typeof(Controls.Button));
        clearColorButton.Name = "clearColorButton";
        clearColorButton.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Left);
        clearColorButton.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 0, 8));
        clearColorButton.SetValue(Controls.Control.PaddingProperty, new Thickness(8, 4, 10, 4));
        clearColorButton.SetValue(Controls.Control.BackgroundProperty, Media.Brushes.White);
        clearColorButton.SetValue(Controls.Control.BorderBrushProperty, PinceauHelper.Gele(
            (Color)ColorConverter.ConvertFromString("#FFABADB3")));
        clearColorButton.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        clearColorButton.SetBinding(
            Controls.Control.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        clearColorButton.SetBinding(
            Controls.Control.FontSizeProperty,
            new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });

        // Contenu (v58, item 4) : un cercle barré dessiné en
        // géométrie (Ellipse + Line, pas d'image) suivi du texte
        // « Aucune couleur » — avant, un bouton texte tout nu.
        // Le cercle : fond blanc, anneau gris, barre diagonale
        // rouge (#FFE53935, le rouge des badges de la librairie,
        // comme la diagonale du damier de l'aperçu vide).
        FrameworkElementFactory clearContent = new(typeof(Controls.StackPanel));
        clearContent.SetValue(Controls.StackPanel.OrientationProperty, Orientation.Horizontal);

        FrameworkElementFactory clearIcon = new(typeof(Controls.Grid));
        clearIcon.SetValue(FrameworkElement.WidthProperty, 20.0);
        clearIcon.SetValue(FrameworkElement.HeightProperty, 20.0);
        clearIcon.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        clearIcon.SetValue(UIElement.IsHitTestVisibleProperty, false);

        FrameworkElementFactory clearCircle = new(typeof(Ellipse));
        clearCircle.SetValue(FrameworkElement.WidthProperty, 18.0);
        clearCircle.SetValue(FrameworkElement.HeightProperty, 18.0);
        clearCircle.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        clearCircle.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        clearCircle.SetValue(Shape.FillProperty, Media.Brushes.White);
        clearCircle.SetValue(Shape.StrokeProperty, PinceauHelper.Gele(
            (Color)ColorConverter.ConvertFromString("#FF9E9E9E")));
        clearCircle.SetValue(Shape.StrokeThicknessProperty, 1.5);
        clearIcon.AppendChild(clearCircle);

        FrameworkElementFactory clearSlash = new(typeof(Line));
        clearSlash.SetValue(Line.X1Property, 5.0);
        clearSlash.SetValue(Line.Y1Property, 15.0);
        clearSlash.SetValue(Line.X2Property, 15.0);
        clearSlash.SetValue(Line.Y2Property, 5.0);
        clearSlash.SetValue(Shape.StrokeProperty, PinceauHelper.Gele(
            (Color)ColorConverter.ConvertFromString("#FFE53935")));
        clearSlash.SetValue(Shape.StrokeThicknessProperty, 2.5);
        clearSlash.SetValue(Shape.StrokeStartLineCapProperty, PenLineCap.Round);
        clearSlash.SetValue(Shape.StrokeEndLineCapProperty, PenLineCap.Round);
        clearIcon.AppendChild(clearSlash);

        FrameworkElementFactory clearText = new(typeof(Controls.TextBlock));
        clearText.Name = "clearColorText";
        clearText.SetValue(Controls.TextBlock.TextProperty, "No color");
        clearText.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        clearText.SetValue(FrameworkElement.MarginProperty, new Thickness(7, 0, 0, 0));
        clearText.SetValue(UIElement.IsHitTestVisibleProperty, false);

        clearContent.AppendChild(clearIcon);
        clearContent.AppendChild(clearText);
        clearColorButton.AppendChild(clearContent);
        popupPanel.AppendChild(clearColorButton);

        // Les trois curseurs R / V / B, chacun avec sa valeur 0-255.
        popupPanel.AppendChild(BuildSliderRow(templatedParent, "R", "labelR", "sliderR", "valueR"));
        popupPanel.AppendChild(BuildSliderRow(templatedParent, "G", "labelV", "sliderV", "valueV"));
        popupPanel.AppendChild(BuildSliderRow(templatedParent, "B", "labelB", "sliderB", "valueB"));

        // Champ Hex : le TextBox par-dessus son watermark (comme le
        // mode éditable du ComboBoxCustom). Le watermark est DERRIÈRE
        // le champ et ne capte pas les clics : on clique « à travers »
        // pour mettre le focus dans le champ.
        FrameworkElementFactory hexGrid = new(typeof(Controls.Grid));
        hexGrid.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 8, 0, 0));
        FrameworkElementFactory colHexChamp = new(typeof(ColumnDefinition));
        colHexChamp.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
        FrameworkElementFactory colHexBouton = new(typeof(ColumnDefinition));
        colHexBouton.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        hexGrid.AppendChild(colHexChamp);
        hexGrid.AppendChild(colHexBouton);

        FrameworkElementFactory hexWatermark = new(typeof(Controls.TextBlock));
        hexWatermark.Name = "hexWatermark";
        hexWatermark.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        hexWatermark.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Left);
        hexWatermark.SetValue(UIElement.IsHitTestVisibleProperty, false);
        hexWatermark.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        hexWatermark.SetValue(UIElement.OpacityProperty, 0.6);
        hexWatermark.SetValue(FrameworkElement.MarginProperty, new Thickness(6, 0, 0, 0));
        hexWatermark.SetBinding(
            Controls.TextBlock.TextProperty,
            new WPF.Data.Binding(nameof(HexWatermark)) { RelativeSource = templatedParent });
        hexWatermark.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            new WPF.Data.Binding(nameof(HexWatermarkColor)) { RelativeSource = templatedParent });
        hexWatermark.SetBinding(
            Controls.TextBlock.FontSizeProperty,
            new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });

        FrameworkElementFactory hexBox = new(typeof(Controls.TextBox));
        hexBox.Name = "hexBox";
        hexBox.SetValue(Controls.Control.BackgroundProperty, Media.Brushes.Transparent);
        hexBox.SetValue(Controls.Control.BorderBrushProperty, PinceauHelper.Gele(
            (Color)ColorConverter.ConvertFromString("#FFABADB3")));
        hexBox.SetValue(Controls.Control.BorderThicknessProperty, new Thickness(1));
        hexBox.SetValue(Controls.Control.PaddingProperty, new Thickness(4, 2, 4, 2));
        // 9 = "#AARRGGBB" au complet (v58, W9 : avant 7, un code
        // avec alpha ne tenait pas dans le champ).
        hexBox.SetValue(Controls.TextBox.MaxLengthProperty, 9);
        hexBox.SetValue(Controls.Control.FontFamilyProperty, new FontFamily("Consolas"));
        hexBox.SetBinding(
            Controls.Control.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        hexBox.SetBinding(
            Controls.Control.FontSizeProperty,
            new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });

        // Bouton « Copier » (nouveau v46) : copie le code Hex dans
        // le presse-papiers. À droite du champ, colonne Auto.
        FrameworkElementFactory copyHexButton = new(typeof(Controls.Button));
        copyHexButton.Name = "copyHexButton";
        copyHexButton.SetValue(Controls.Grid.ColumnProperty, 1);
        copyHexButton.SetValue(FrameworkElement.MarginProperty, new Thickness(6, 0, 0, 0));
        copyHexButton.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        copyHexButton.SetValue(Controls.Control.PaddingProperty, new Thickness(8, 2, 8, 2));
        copyHexButton.SetValue(Controls.ContentControl.ContentProperty, "Copy");
        copyHexButton.SetBinding(
            Controls.Control.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        copyHexButton.SetBinding(
            Controls.Control.FontSizeProperty,
            new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });

        hexGrid.AppendChild(hexWatermark);
        hexGrid.AppendChild(hexBox);
        hexGrid.AppendChild(copyHexButton);
        popupPanel.AppendChild(hexGrid);

        dropBorder.AppendChild(popupPanel);
        popup.AppendChild(dropBorder);
        rootGrid.AppendChild(popup);

        Controls.ControlTemplate template = new(typeof(ColorPickerCustom));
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

        // Popup ouverte : on garde la bordure de focus tant qu'elle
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

        // État vide autorisé (nouveau v56) : le bouton « Aucune
        // couleur » apparaît dans la Popup.
        Trigger allowEmptyTrigger = new()
        {
            Property = AllowEmptyProperty,
            Value = true
        };
        allowEmptyTrigger.Setters.Add(new Setter
        {
            Property = UIElement.VisibilityProperty,
            TargetName = "clearColorButton",
            Value = Visibility.Visible
        });
        template.Triggers.Add(allowEmptyTrigger);

        // État vide actif (nouveau v56) : l'aperçu montre le
        // damier barré et le texte « Aucune couleur » remplace le
        // code hex (SelectedColor garde la dernière couleur, mais
        // elle n'est plus « choisie »).
        Trigger emptyTrigger = new()
        {
            Property = IsEmptyProperty,
            Value = true
        };
        emptyTrigger.Setters.Add(new Setter
        {
            Property = UIElement.VisibilityProperty,
            TargetName = "swatchEmptyBorder",
            Value = Visibility.Visible
        });
        emptyTrigger.Setters.Add(new Setter
        {
            Property = UIElement.VisibilityProperty,
            TargetName = "hexText",
            Value = Visibility.Collapsed
        });
        emptyTrigger.Setters.Add(new Setter
        {
            Property = UIElement.VisibilityProperty,
            TargetName = "emptyText",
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

    /// <summary>
    /// Une rangée de curseur : [lettre R/V/B | Slider 0-255 | valeur].
    /// La valeur du Slider est posée en code (RefreshFromColor) et lue
    /// dans Slider_ValueChanged ; la base Slider gère déjà le clavier
    /// (flèches, Début, Fin...) : on ne touche pas à OnKeyDown (RA4.3).
    /// </summary>
    private static FrameworkElementFactory BuildSliderRow(
        WPF.Data.RelativeSource templatedParent, string lettre, string nomEtiquette, string nomCurseur, string nomValeur)
    {
        FrameworkElementFactory rangee = new(typeof(Controls.Grid));
        rangee.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 2, 0, 2));

        FrameworkElementFactory colLettre = new(typeof(ColumnDefinition));
        colLettre.SetValue(ColumnDefinition.WidthProperty, new GridLength(16));
        FrameworkElementFactory colCurseur = new(typeof(ColumnDefinition));
        colCurseur.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
        FrameworkElementFactory colValeur = new(typeof(ColumnDefinition));
        colValeur.SetValue(ColumnDefinition.WidthProperty, new GridLength(32));
        rangee.AppendChild(colLettre);
        rangee.AppendChild(colCurseur);
        rangee.AppendChild(colValeur);

        FrameworkElementFactory etiquette = new(typeof(Controls.TextBlock));
        etiquette.Name = nomEtiquette;
        etiquette.SetValue(Controls.Grid.ColumnProperty, 0);
        etiquette.SetValue(Controls.TextBlock.TextProperty, lettre);
        etiquette.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        etiquette.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        rangee.AppendChild(etiquette);

        FrameworkElementFactory curseur = new(typeof(Controls.Slider));
        curseur.Name = nomCurseur;
        curseur.SetValue(Controls.Grid.ColumnProperty, 1);
        curseur.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        curseur.SetValue(Controls.Slider.MinimumProperty, 0.0);
        curseur.SetValue(Controls.Slider.MaximumProperty, 255.0);
        curseur.SetValue(Controls.Slider.TickFrequencyProperty, 1.0);
        curseur.SetValue(Controls.Slider.IsSnapToTickEnabledProperty, true);
        curseur.SetBinding(
            Controls.Control.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        rangee.AppendChild(curseur);

        FrameworkElementFactory valeur = new(typeof(Controls.TextBlock));
        valeur.Name = nomValeur;
        valeur.SetValue(Controls.Grid.ColumnProperty, 2);
        valeur.SetValue(Controls.TextBlock.TextProperty, "0");
        valeur.SetValue(Controls.TextBlock.TextAlignmentProperty, TextAlignment.Right);
        valeur.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        valeur.SetValue(FrameworkElement.MarginProperty, new Thickness(6, 0, 0, 0));
        valeur.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        rangee.AppendChild(valeur);

        return rangee;
    }

    /// <summary>
    /// Template du bouton du champ : fond transparent, léger voile
    /// gris au survol (comme le bouton œil). Le contenu (aperçu +
    /// hex + flèche) est affiché par le ContentPresenter.
    /// </summary>
    private static Controls.ControlTemplate BuildFieldButtonTemplate()
    {
        FrameworkElementFactory border = new(typeof(Controls.Border));
        border.Name = "fieldButtonBorder";
        border.SetValue(Controls.Border.BackgroundProperty, Media.Brushes.Transparent);

        // NOTE : "Content" en chaîne, pas nameof(Content) : la classe
        // ColorPickerCustom n'a pas de propriété Content (c'est le Button,
        // le TemplatedParent de ce template, qui l'a).
        FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
        presenter.SetBinding(
            Controls.ContentPresenter.ContentProperty,
            new WPF.Data.Binding("Content")
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Stretch);
        presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch);

        border.AppendChild(presenter);

        Controls.ControlTemplate template = new(typeof(Controls.Button));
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
            TargetName = "fieldButtonBorder",
            Value = PinceauHelper.Gele(Color.FromArgb(0x1F, 0x00, 0x00, 0x00))
        });
        template.Triggers.Add(hoverTrigger);

        return template;
    }

    /// <summary>
    /// Template d'une pastille de la palette : une bordure dont le
    /// fond est la couleur (Background du Button), bordure grise,
    /// coins à 4 px. Au survol, la bordure devient noire.
    /// Coins et bordure de survol pilotés par les propriétés
    /// (nouveau v53, P28) : le template est reconstruit à chaque
    /// RefreshPresets, donc on les passe en paramètres (pas de
    /// binding — le TemplatedParent est le Button de la pastille,
    /// qui n'a pas ces propriétés).
    /// </summary>
    private static Controls.ControlTemplate BuildPresetButtonTemplate(
        CornerRadius coins, Brush bordureSurvol)
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        FrameworkElementFactory border = new(typeof(Controls.Border));
        border.Name = "presetBorder";
        border.SetBinding(
            Controls.Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
        border.SetBinding(
            Controls.Border.BorderBrushProperty,
            new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
        border.SetBinding(
            Controls.Border.BorderThicknessProperty,
            new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });
        border.SetValue(Controls.Border.CornerRadiusProperty, coins);

        Controls.ControlTemplate template = new(typeof(Controls.Button));
        template.VisualTree = border;

        Trigger hoverTrigger = new()
        {
            Property = UIElement.IsMouseOverProperty,
            Value = true
        };
        hoverTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BorderBrushProperty,
            TargetName = "presetBorder",
            Value = bordureSurvol
        });
        template.Triggers.Add(hoverTrigger);

        return template;
    }

    #endregion

    // Convertisseur multi-valeurs (nouveau v53, P28) : renvoie la
    // première valeur CornerRadius non nulle (DropdownCornerRadius,
    // sinon le CornerRadius du champ). Utilisé par le cadre du
    // dropdown. Même principe que FirstNonNullCornerRadiusConverter
    // dans AutoCompleteBoxCustom.
    private sealed class FirstNonNullCornerRadiusConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            foreach (object v in values)
            {
                if (v is CornerRadius cornerRadius) return cornerRadius;
            }
            return DependencyProperty.UnsetValue;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
