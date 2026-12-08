// CustomObjectWPF — ColorPickerCustom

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
    /// <summary>Convert(object, Type, object, CultureInfo).</summary>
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

    /// <summary>ConvertBack(object, Type, object, CultureInfo).</summary>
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
    /// <summary>Convert(object, Type, object, CultureInfo).</summary>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is Media.Color couleur)
            return ColorPickerCustom.ToHex(couleur);
        return string.Empty;
    }

    /// <summary>ConvertBack(object, Type, object, CultureInfo).</summary>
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
    /// <summary>ColorChangedEventArgs(RoutedEvent, Color, Color).</summary>
    public ColorChangedEventArgs(RoutedEvent routedEvent, Media.Color ancienneCouleur, Media.Color nouvelleCouleur)
        : base(routedEvent)
    {
        OldColor = ancienneCouleur;
        NewColor = nouvelleCouleur;
    }

    /// <summary>OldColor.</summary>
    public Media.Color OldColor { get; }

    /// <summary>NewColor.</summary>
    public Media.Color NewColor { get; }
    // Invocation typée (VAL-13) : sans cette surcharge, WPF
    // appelle le handler par DynamicInvoke et emballe son
    // exception dans TargetInvocationException ; l'appel
    // direct la laisse remonter telle quelle (parité WPF :
    // ses EventArgs typés font pareil). Repli sur la base
    // pour un handler d'un autre type de délégué (ex. :
    // RoutedEventHandler posé par AddHandler).
    /// <summary>InvokeEventHandler : appel direct du handler typé, exception du handler remontée telle quelle (VAL-13).</summary>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        if (genericHandler is ColorChangedEventHandler handler)
            handler(genericTarget, this);
        else
            base.InvokeEventHandler(genericHandler, genericTarget);
    }
}

/// <summary>ColorChangedEventHandler.</summary>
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
    /// <summary>ColorConfirmedEventArgs(RoutedEvent, Color, Color, bool, bool).</summary>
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

    /// <summary>OldColor.</summary>
    public Media.Color OldColor { get; }

    /// <summary>NewColor.</summary>
    public Media.Color NewColor { get; }

    /// <summary>OldIsEmpty.</summary>
    public bool OldIsEmpty { get; }

    /// <summary>IsEmpty.</summary>
    public bool IsEmpty { get; }
    // Invocation typée (VAL-13) : sans cette surcharge, WPF
    // appelle le handler par DynamicInvoke et emballe son
    // exception dans TargetInvocationException ; l'appel
    // direct la laisse remonter telle quelle (parité WPF :
    // ses EventArgs typés font pareil). Repli sur la base
    // pour un handler d'un autre type de délégué (ex. :
    // RoutedEventHandler posé par AddHandler).
    /// <summary>InvokeEventHandler : appel direct du handler typé, exception du handler remontée telle quelle (VAL-13).</summary>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        if (genericHandler is ColorConfirmedEventHandler handler)
            handler(genericTarget, this);
        else
            base.InvokeEventHandler(genericHandler, genericTarget);
    }
}

/// <summary>ColorConfirmedEventHandler.</summary>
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
///
/// Template en XAML (Model/ColorPickerCustom.xaml, fusionné par
/// Themes/Generic.xaml, v59 lot 5B) : les parties nommées
/// PART_... sont le contrat du template (voir [TemplatePart]
/// ci-dessous). Les textes localisés restent posés en code sur
/// les parties (RefreshLangueUi, StringTable) ; le remplissage
/// de la palette (RefreshPresets, plafond 512) et le suivi de
/// la Popup (PopupFollowHelper) restent en code. Le
/// sous-template d'une pastille est une ressource XAML
/// partagée (ColorPickerPresetButtonTemplate) : ses coins et
/// sa bordure de survol, valeurs de l'instance, sont posés en
/// code en ressources sur PART_PresetGrid et lus en
/// DynamicResource (la frontière du Popup bloque
/// AncestorType, pas la recherche de ressource).
/// </summary>
[TemplatePart(Name = "PART_FieldGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_GlowBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_FieldButton", Type = typeof(Button))]
[TemplatePart(Name = "PART_FieldButtonBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_SwatchBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_SwatchEmptyBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_HexText", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_EmptyText", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_Popup", Type = typeof(Popup))]
[TemplatePart(Name = "PART_PresetGrid", Type = typeof(UniformGrid))]
[TemplatePart(Name = "PART_ClearColorButton", Type = typeof(Button))]
[TemplatePart(Name = "PART_ClearColorText", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_LabelR", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_SliderR", Type = typeof(Slider))]
[TemplatePart(Name = "PART_ValueR", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_LabelV", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_SliderV", Type = typeof(Slider))]
[TemplatePart(Name = "PART_ValueV", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_LabelB", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_SliderB", Type = typeof(Slider))]
[TemplatePart(Name = "PART_ValueB", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_HexWatermark", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_HexBox", Type = typeof(TextBox))]
[TemplatePart(Name = "PART_CopyHexButton", Type = typeof(Button))]
[TemplatePart(Name = "PART_PresetBorder", Type = typeof(Border))]
public class ColorPickerCustom : Control
{
    // v59 : le template vit en XAML (Model/ColorPickerCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur ColorPickerCustom pour que WPF trouve le style par défaut
    // dans le dictionnaire générique de la librairie.
    static ColorPickerCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(ColorPickerCustom),
            new FrameworkPropertyMetadata(typeof(ColorPickerCustom)));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(ColorPickerCustom));
    }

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
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnIsDropDownOpenChanged,
                CoerceIsDropDownOpen));

    // Coercition désactivé (parité ComboBox de base) : un
    // contrôle désactivé ne peut pas ouvrir sa palette,
    // et se désactiver palette ouverte la referme
    // (re-coercition dans OnPropertyChanged).
    private static object CoerceIsDropDownOpen(DependencyObject d, object baseValue)
    {
        if (baseValue is true && d is ColorPickerCustom picker && !picker.IsEnabled) return false;
        return baseValue;
    }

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
                OnIsEmptyChanged,
                CoerceIsEmpty));

    /// <summary>
    /// Coins arrondis du champ (et de la Popup). 0 = rectangle vif.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(ColorPickerCustom),
            new PropertyMetadata(new CornerRadius(10), null, CoerceCornerRadius));
    // Coercition des coins (re-vérification cycle de
    // vie/hostiles 2026-12-06, harmonisation RA5.8 avec les
    // contrôles déjà coercés) : rayons NaN/infinis/négatifs
    // assainis par BornesSecurite.CoinsSurs.
    private static object CoerceCornerRadius(DependencyObject d, object baseValue)
    {
        return baseValue is CornerRadius coins ? BornesSecurite.CoinsSurs(coins) : baseValue;
    }


    /// <summary>
    /// Couleur de la bordure quand le champ a le focus (clavier) ou
    /// quand la Popup est ouverte. null (défaut) = garde BorderBrush.
    /// </summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty =
        DependencyProperty.Register(
            nameof(FocusedBorderBrush),
            typeof(Brush),
            typeof(ColorPickerCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => FocusedBorderBrushProperty)));

    /// <summary>
    /// Texte d'aide du champ Hex, dans la Popup (ex. « #RRGGBB »). "#RRGGBB").
    /// Il apparaît seulement quand le champ Hex est vide (quand on
    /// efface son contenu pour taper un nouveau code).
    /// </summary>
    public static readonly DependencyProperty HexWatermarkProperty =
        DependencyProperty.Register(
            nameof(HexWatermark),
            typeof(string),
            typeof(ColorPickerCustom),
            new PropertyMetadata("#RRGGBB", OnHexWatermarkChanged, CoerceHexWatermark));
    // Coercition HexWatermark (fuzz équipe 4, 2026-12-06) :
    // même plafond 256 que les watermarks frères (mesure du
    // TextBlock d'aide bornée) ; null préservé.
    private static object CoerceHexWatermark(DependencyObject d, object baseValue)
    {
        if (baseValue is not string texte || texte.Length <= 256) return baseValue;
        return texte.Substring(0, char.IsHighSurrogate(texte[255]) ? 255 : 256);
    }

    /// <summary>
    /// Couleur du texte d'aide du champ Hex. Défaut : gris #FF808080.
    /// </summary>
    public static readonly DependencyProperty HexWatermarkColorProperty =
        DependencyProperty.Register(
            nameof(HexWatermarkColor),
            typeof(Brush),
            typeof(ColorPickerCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF808080")), null, FreezableHelper.CoercerPour(() => HexWatermarkColorProperty)));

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
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => DropdownBackgroundProperty)));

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
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => DropdownBorderBrushProperty)));

    /// <summary>
    /// Épaisseur de la bordure du cadre du dropdown. Défaut : 1
    /// (comme avant, où elle était fixée à 1 dans le template).
    /// </summary>
    public static readonly DependencyProperty DropdownBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(DropdownBorderThickness),
            typeof(Thickness),
            typeof(ColorPickerCustom),
            new PropertyMetadata(new Thickness(1), null, CoerceDropdownBorderThickness));

    // Coercition (re-vérification cycle de vie/hostiles
    // 2026-12-06, harmonisation RA5.8 avec
    // AutoCompleteBoxCustom/SearchBoxCustom) : côtés
    // NaN/infinis/négatifs assainis, fini borné.
    private static object CoerceDropdownBorderThickness(DependencyObject d, object baseValue)
    {
        return baseValue is Thickness epaisseur ? BornesSecurite.EpaisseurBordureSure(epaisseur) : baseValue;
    }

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
            new PropertyMetadata(null, null, CoerceDropdownCornerRadius));

    // Coercition DropdownCornerRadius (fuzz équipe 4,
    // 2026-12-06) : null reste null (suit le champ) ; une valeur
    // posée est assainie comme les coins des contrôles frères
    // (AutoComplete/SearchBox) — NaN/négatif faisait rejeter le
    // CornerRadius du Border en trace de binding.
    private static object CoerceDropdownCornerRadius(DependencyObject d, object baseValue)
        => baseValue is CornerRadius coins ? BornesSecurite.CoinsSurs(coins) : baseValue;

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
            new PropertyMetadata(new CornerRadius(4), OnPresetSwatchChanged, CoerceCornerRadius));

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
            new PropertyMetadata(null, OnPresetSwatchChanged, FreezableHelper.CoercerPour(() => PresetSwatchBorderBrushProperty)));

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
            new PropertyMetadata(null, OnPresetSwatchChanged, FreezableHelper.CoercerPour(() => PresetSwatchHoverBorderBrushProperty)));

    private static void OnPresetSwatchChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Taille/espacement/bordure/coins/survol : mise à
        // jour en place, pas reconstruction (2026-12-04).
        if (d is ColorPickerCustom picker) picker.MajPastillesEnPlace();
    }

    /// <summary>Identifie la propriété de dépendance Neon.</summary>
    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(ColorPickerCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonRadius.</summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(ColorPickerCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonColor.</summary>
    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(ColorPickerCustom),
            new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

    /// <summary>
    /// Texte de la pastille badge (ex. « 3 »). : "3", "Nouveau"). null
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
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBackgroundProperty)));

    /// <summary>
    /// Couleur du texte de la pastille badge. null (défaut) = blanc.
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(ColorPickerCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(ColorPickerCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBorderBrushProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(ColorPickerCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged, CoerceBadgeBorderThickness));
    // Coercition BadgeBorderThickness (fuzz équipe 4,
    // 2026-12-06) : harmonisée avec les contrôles frères déjà
    // coercés — le rendu bornait déjà (BadgeHelper), mais la
    // valeur effective restait 1e308/NaN.
    private static object CoerceBadgeBorderThickness(DependencyObject d, object baseValue)
        => baseValue is Thickness epaisseur ? BornesSecurite.EpaisseurBordureSure(epaisseur) : baseValue;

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

    /// <summary>La couleur choisie.</summary>
    [Category("Données")]
    [Description("La couleur choisie.")]
    public Media.Color SelectedColor
    {
        get => (Media.Color)GetValue(SelectedColorProperty);
        set => SetValue(SelectedColorProperty, value);
    }

    /// <summary>La palette de couleurs prédéfinies (cliquables dans la Popup).</summary>
    [Category("Comportement")]
    [Description("La palette de couleurs prédéfinies (cliquables dans la Popup).")]
    public ObservableCollection<Media.Color>? PresetColors
    {
        get => (ObservableCollection<Media.Color>?)GetValue(PresetColorsProperty);
        set => SetValue(PresetColorsProperty, value);
    }

    /// <summary>La Popup est-elle ouverte ? (lecture/écriture en code/XAML).</summary>
    [Category("Données")]
    [Description("La Popup est-elle ouverte ? (lecture/écriture en code/XAML).")]
    public bool IsDropDownOpen
    {
        get => (bool)GetValue(IsDropDownOpenProperty);
        set => SetValue(IsDropDownOpenProperty, value);
    }

    /// <summary>Autorise l'état « aucune couleur » (nouveau v56).</summary>
    [Category("Comportement")]
    [Description("Autorise l'état « aucune couleur » (nouveau v56).")]
    public bool AllowEmpty
    {
        get => (bool)GetValue(AllowEmptyProperty);
        set => SetValue(AllowEmptyProperty, value);
    }

    /// <summary>Vrai = aucune couleur n'est choisie (nouveau v56).</summary>
    [Category("Comportement")]
    [Description("Vrai = aucune couleur n'est choisie (nouveau v56).")]
    public bool IsEmpty
    {
        get => (bool)GetValue(IsEmptyProperty);
        set => SetValue(IsEmptyProperty, value);
    }

    /// <summary>Coins arrondis du champ (et de la Popup).</summary>
    [Category("Apparence")]
    [Description("Coins arrondis du champ (et de la Popup).")]
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Couleur de la bordure quand le champ a le focus (clavier) ou quand la Popup est ouverte.</summary>
    [Category("Apparence")]
    [Description("Couleur de la bordure quand le champ a le focus (clavier) ou quand la Popup est ouverte.")]
    public Brush? FocusedBorderBrush
    {
        get => (Brush?)GetValue(FocusedBorderBrushProperty);
        set => SetValue(FocusedBorderBrushProperty, value);
    }

    /// <summary>Texte d'aide du champ Hex, dans la Popup (ex. « #RRGGBB »).</summary>
    [Category("Texte")]
    [Description("Texte d'aide du champ Hex, dans la Popup (ex. « #RRGGBB »).")]
    public string HexWatermark
    {
        get => (string)GetValue(HexWatermarkProperty);
        set => SetValue(HexWatermarkProperty, value);
    }

    /// <summary>Couleur du texte d'aide du champ Hex.</summary>
    [Category("Apparence")]
    [Description("Couleur du texte d'aide du champ Hex.")]
    public Brush HexWatermarkColor
    {
        get => (Brush)GetValue(HexWatermarkColorProperty);
        set => SetValue(HexWatermarkColorProperty, value);
    }

    /// <summary>Langue des textes du contrôle (« Aucune couleur », « Copier » / « Copié ! », lettres R / V / B des curseurs) : une étiquette BCP 47 ("fr-FR", "en-US", "de-DE", "es-ES"...).</summary>
    [Category("Comportement")]
    [Description("Langue des textes du contrôle (« Aucune couleur », « Copier » / « Copié ! », lettres R / V / B des curseurs) : une étiquette BCP 47 (\"fr-FR\", \"en-US\", \"de-DE\", \"es-ES\"...).")]
    public string UiLanguage
    {
        get => (string)GetValue(UiLanguageProperty);
        set => SetValue(UiLanguageProperty, value);
    }

    /// <summary>Fond du cadre du dropdown (la boîte autour de la palette, des curseurs et du champ Hex).</summary>
    [Category("Apparence")]
    [Description("Fond du cadre du dropdown (la boîte autour de la palette, des curseurs et du champ Hex).")]
    public Brush? DropdownBackground
    {
        get => (Brush?)GetValue(DropdownBackgroundProperty);
        set => SetValue(DropdownBackgroundProperty, value);
    }

    /// <summary>Couleur de la bordure du cadre du dropdown.</summary>
    [Category("Apparence")]
    [Description("Couleur de la bordure du cadre du dropdown.")]
    public Brush? DropdownBorderBrush
    {
        get => (Brush?)GetValue(DropdownBorderBrushProperty);
        set => SetValue(DropdownBorderBrushProperty, value);
    }

    /// <summary>Épaisseur de la bordure du cadre du dropdown.</summary>
    [Category("Apparence")]
    [Description("Épaisseur de la bordure du cadre du dropdown.")]
    public Thickness DropdownBorderThickness
    {
        get => (Thickness)GetValue(DropdownBorderThicknessProperty);
        set => SetValue(DropdownBorderThicknessProperty, value);
    }

    /// <summary>Coins arrondis du cadre du dropdown.</summary>
    [Category("Apparence")]
    [Description("Coins arrondis du cadre du dropdown.")]
    public CornerRadius? DropdownCornerRadius
    {
        get => (CornerRadius?)GetValue(DropdownCornerRadiusProperty);
        set => SetValue(DropdownCornerRadiusProperty, value);
    }

    /// <summary>Taille des pastilles de la palette (carrés cliquables), en px.</summary>
    [Category("Disposition")]
    [Description("Taille des pastilles de la palette (carrés cliquables), en px.")]
    public double PresetSwatchSize
    {
        get => (double)GetValue(PresetSwatchSizeProperty);
        set => SetValue(PresetSwatchSizeProperty, value);
    }

    /// <summary>Espacement autour de chaque pastille de la palette, en px.</summary>
    [Category("Disposition")]
    [Description("Espacement autour de chaque pastille de la palette, en px.")]
    public double PresetSwatchSpacing
    {
        get => (double)GetValue(PresetSwatchSpacingProperty);
        set => SetValue(PresetSwatchSpacingProperty, value);
    }

    /// <summary>Coins arrondis des pastilles de la palette.</summary>
    [Category("Apparence")]
    [Description("Coins arrondis des pastilles de la palette.")]
    public CornerRadius PresetSwatchCornerRadius
    {
        get => (CornerRadius)GetValue(PresetSwatchCornerRadiusProperty);
        set => SetValue(PresetSwatchCornerRadiusProperty, value);
    }

    /// <summary>Couleur de la bordure des pastilles de la palette.</summary>
    [Category("Apparence")]
    [Description("Couleur de la bordure des pastilles de la palette.")]
    public Brush? PresetSwatchBorderBrush
    {
        get => (Brush?)GetValue(PresetSwatchBorderBrushProperty);
        set => SetValue(PresetSwatchBorderBrushProperty, value);
    }

    /// <summary>Couleur de la bordure d'une pastille de la palette quand la souris est dessus.</summary>
    [Category("Apparence")]
    [Description("Couleur de la bordure d'une pastille de la palette quand la souris est dessus.")]
    public Brush? PresetSwatchHoverBorderBrush
    {
        get => (Brush?)GetValue(PresetSwatchHoverBorderBrushProperty);
        set => SetValue(PresetSwatchHoverBorderBrushProperty, value);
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

    /// <summary>NeonRadius.</summary>
    [Category("Néon")]
    public double NeonRadius
    {
        get => (double)GetValue(NeonRadiusProperty);
        set => SetValue(NeonRadiusProperty, value);
    }

    /// <summary>Texte de la pastille badge (ex. « 3 »).</summary>
    [Category("Badge")]
    [Description("Texte de la pastille badge (ex. « 3 »).")]
    public string? BadgeText
    {
        get => (string?)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    /// <summary>Fond de la pastille badge.</summary>
    [Category("Badge")]
    [Description("Fond de la pastille badge.")]
    public Brush? BadgeBackground
    {
        get => (Brush?)GetValue(BadgeBackgroundProperty);
        set => SetValue(BadgeBackgroundProperty, value);
    }

    /// <summary>Couleur du texte de la pastille badge.</summary>
    [Category("Badge")]
    [Description("Couleur du texte de la pastille badge.")]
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

    /// <summary>Coin où se pose la pastille badge.</summary>
    [Category("Badge")]
    [Description("Coin où se pose la pastille badge.")]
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

    /// <summary>ColorChanged.</summary>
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

    /// <summary>ColorConfirmed.</summary>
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

    /// <summary>DropDownOpened.</summary>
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

    /// <summary>DropDownClosed.</summary>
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
    // Signature des pastilles affichées (2026-12-04,
    // round 3) : RefreshPresets ne reconstruit plus les
    // boutons si l'état affiché est déjà celui demandé.
    // _sigCompte = -1 : rien de construit.
    private int _sigCompte = -1;
    // Reconstruction de palette planifiée (coalescence
    // des CollectionChanged : un remplissage en boucle
    // de 512 ajouts reconstruisait les pastilles 512
    // fois, en O(n²)). Le flush synchrone vit dans
    // Popup_Opened et OnApplyTemplate.
    private bool _refreshPresetsPlanifie;
    // Couleurs affichées (copie, plafond 512) : la signature
    // compare la SÉQUENCE, pas un hash 32 bits — une collision
    // de hash entre deux palettes différentes aurait gardé des
    // pastilles périmées (audit round 5). 512 comparaisons de
    // Color coûtent moins que la reconstruction évitée.
    private List<Media.Color>? _sigCouleurs;
    private double _sigTaille;
    private double _sigEspacement;
    private Brush? _sigBordure;
    private CornerRadius _sigCoin;
    private Brush? _sigSurvol;
    private Controls.ControlTemplate? _sigTemplate;
    // Sous-template XAML des pastilles, résolu une fois par
    // instance (PresetButtonTemplate, v59 lot 5B).
    private Controls.ControlTemplate? _presetButtonTemplate;
    // Repli code du template de pastille, mis en cache :
    // sans cache, chaque RefreshPresets construisait une
    // instance neuve, la signature la voyait différente
    // et reconstruisait toutes les pastilles.
    private Controls.ControlTemplate? _templateRepli;
    private CornerRadius _repliCoin;
    private Brush? _repliSurvol;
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

    // Suivi de la Popup partagé (v59, Lot 2A) : PopupFollowHelper
    // (Common.cs) tient la garde VIE-02, le suivi LayoutUpdated et
    // la fermeture au déchargement — avant, ce mécanisme était
    // recopié dans chaque contrôle à popup.
    private readonly PopupFollowHelper _suiviPopup;

    // Exemption capture Popup frère (re-vérification
    // 2026-12-06, HORM-09 phase simultanée) : quand un
    // Popup frère de la même fenêtre prend la capture
    // (ouverture programmatique simultanée), on reste
    // ouvert et on surveille la suite — capture rendue
    // à null ou revenue chez nous : recapture ; capture
    // partie hors de tout Popup : fermeture. Même
    // philosophie que l'exemption clavier
    // PopupFocusHelper (Popups.cs), côté souris.
    private bool _captureExemptee;
    private UIElement? _racineCapture;
    private MouseEventHandler? _surCaptureChangee;
    private KeyboardFocusChangedEventHandler? _surFocusCapture;
    private Popup? _popupFrereSurveille;
    private EventHandler? _surFermetureFrere;

    // Drapeau de réentrance : pendant qu'on recopie SelectedColor
    // vers les curseurs / le champ Hex, on ne doit pas relire ces
    // mêmes curseurs pour réécrire SelectedColor (boucle infinie).
    private bool _isSyncing;

    // Frappe hex non validée : posé par HexBox_TextChanged hors
    // synchronisation. CommitHex ne parse le champ que si
    // l'utilisateur l'a réellement modifié — sinon un texte hex
    // périmé (pose programmatique pendant que le champ gardait le
    // focus logique du Popup) écrasait la couleur choisie à la
    // perte de focus (L2A-01, VAL-16).
    private bool _hexModifie;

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

    /// <summary>ColorPickerCustom().</summary>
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
        // Minuteur de retour « Copié ! » arrêté au déchargement
        // (re-vérification cycle de vie/hostiles 2026-12-06) :
        // un DispatcherTimer actif retient son contrôle via le
        // Dispatcher jusqu'au Tick (1,2 s) — retiré de l'arbre
        // pendant ce délai, le contrôle survivait hors arbre
        // et le Tick reposait le texte du bouton détaché.
        Unloaded += (_, _) => _copyFeedbackTimer?.Stop();

        // Retrait du parent Popup ouverte (v58, VIE-02) : on ferme
        // proprement au déchargement (PopupFollowHelper, Common.cs).
        _suiviPopup = new PopupFollowHelper(this, () => _popup,
            () => { if (IsDropDownOpen) SetCurrentValue(IsDropDownOpenProperty, false); });
        _suiviPopup.Attacher();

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

    // Accessibilité (UIA) : l'état vide change la valeur exposée
    // (hexadécimal <-> vide) ; on lève le changement de valeur.
    private static void OnIsEmptyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ColorPickerCustom picker)
        {
            string hex = ToHex(picker.SelectedColor);
            picker.LeverChangementValeurUIA(
                (bool)e.OldValue ? string.Empty : hex,
                (bool)e.NewValue ? string.Empty : hex);
        }
    }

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
            bool etaitVide = picker.IsEmpty;
            if (picker.IsEmpty && !picker._restauration)
                picker.SetCurrentValue(IsEmptyProperty, false);
            if (!SilentUpdate.IsSilent) picker.RaiseEvent(new ColorChangedEventArgs(ColorChangedEvent, ancienne, nouvelle));
            // Accessibilité (UIA) : si l'état vide vient de tomber,
            // OnIsEmptyChanged a déjà levé la transition vide -> hex.
            if (!etaitVide) picker.LeverChangementValeurUIA(ToHex(ancienne), ToHex(nouvelle));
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
        picker.LeverChangementExpansionUIA((bool)e.OldValue, (bool)e.NewValue);
        picker.InvaliderPeerUIA();
        if ((bool)e.NewValue)
        {
            picker._couleurOuverture = picker.SelectedColor;
            picker._videOuverture = picker.IsEmpty;
            picker._choixExplicite = false;
            picker._annulation = false;
            // Capture souris sur le contrôle (triage run
            // 0f2d321, MAX-03 ronde 29 / HORM-09 ronde 177 ;
            // parité ComboBox.OnIsDropDownOpenChanged,
            // sources WPF, même correctif que ComboBoxCustom
            // UIA-07) : avec StaysOpen vrai, le Popup ne
            // capture plus le PopupRoot — le contrôle tient
            // la capture SubTree, recapture si elle tombe à
            // null pendant les pompes et ferme si elle part
            // hors sous-arbre (OnLostMouseCapture). Avant :
            // StaysOpen faux, le Popup capturait le
            // PopupRoot et fermait dès que la capture le
            // quittait, sans recapture de secours — en
            // rafale d'ouvertures/fermetures, la capture
            // PopupRoot se perdait par intermittence
            // (churn activation/capture des HWND créés et
            // détruits à chaque cycle, fenêtre d'ouverture
            // allongée par le layout palette+curseurs+hex),
            // le Popup se refermait tout seul et la liaison
            // TwoWay recopiait IsDropDownOpen=false avant
            // la vérification.
            Mouse.Capture(picker, CaptureMode.SubTree);
            // Resynchronisation popup (même filet que
            // DatePickerCustom, HORM-09 round 5) :
            // revérifier après la pompe que la Popup est
            // réellement ouverte et connectée.
            picker.Dispatcher.BeginInvoke(DispatcherPriority.Background,
                new Action(picker.ResynchroniserPopup));
            // Échap racine armé dès l'ouverture
            // (itération popup #3) : voir
            // ArmerEchapRacine.
            picker.ArmerEchapRacine();
            if (!SilentUpdate.IsSilent) picker.RaiseEvent(new RoutedEventArgs(DropDownOpenedEvent, picker));
        }
        else
        {
            // Focus orphelin (PERSO-09, harmonisation
            // ComboBox/DatePicker) : à Popup_Closed, le
            // focus clavier est encore dans le contenu
            // (hex/curseurs) — le test « focus null » seul
            // ratait la restauration et le focus retombait
            // sur la fenêtre après destruction du HWND.
            // Drapeau posé ici (focus dans la Popup ou
            // déjà orphelin), restauration immédiate avant
            // que la liaison ferme la Popup, filet à
            // Popup_Closed.
            picker._rendreFocusALaFermeture =
                (picker._popup?.Child is UIElement contenu && contenu.IsKeyboardFocusWithin)
                || Keyboard.FocusedElement == null;
            if (picker._rendreFocusALaFermeture && picker.IsEnabled)
                picker.FocaliserChamp();
            // Relâche de capture à la fermeture : toute
            // capture de notre sous-arbre (contrôle ou
            // drag en cours dans la palette), pas
            // seulement celle du contrôle — une fermeture
            // programmatique ou Échap pendant un drag
            // laissait sinon la capture au Thumb d'une
            // Popup fermée (re-vérification 2026-12-06).
            // Une capture frère exemptée n'est jamais
            // touchée (hors sous-arbre).
            picker.DesarmerEchapRacine();
            picker.DesarmerExemptionCapture();
            picker.RelacherCaptureNotre();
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
            // Abonnement faible (CollectionChangedEventManager) :
            // un abonnement fort laisserait une collection
            // consommateur de longue durée retenir ce picker
            // pour toujours.
            if (e.OldValue is ObservableCollection<Media.Color> ancienne)
                WeakEventManager<System.Collections.Specialized.INotifyCollectionChanged, System.Collections.Specialized.NotifyCollectionChangedEventArgs>.RemoveHandler(ancienne, nameof(System.Collections.Specialized.INotifyCollectionChanged.CollectionChanged), picker.PresetColors_CollectionChanged);
            if (e.NewValue is ObservableCollection<Media.Color> nouvelle)
                WeakEventManager<System.Collections.Specialized.INotifyCollectionChanged, System.Collections.Specialized.NotifyCollectionChangedEventArgs>.AddHandler(nouvelle, nameof(System.Collections.Specialized.INotifyCollectionChanged.CollectionChanged), picker.PresetColors_CollectionChanged);
            picker.PlanifierRefreshPresets();
        }
    }

    private void PresetColors_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        PlanifierRefreshPresets();
    }

    // Coalescence des reconstructions de palette : les
    // ajouts en boucle (remplissage d'une palette venue
    // de données) ne reconstruisent les pastilles qu'une
    // fois, au prochain cycle du Dispatcher. La palette
    // n'est visible que Popup ouverte : Popup_Opened
    // flush en synchrone avant l'affichage.
    private void PlanifierRefreshPresets()
    {
        if (_refreshPresetsPlanifie) return;
        _refreshPresetsPlanifie = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Normal, () =>
        {
            _refreshPresetsPlanifie = false;
            RefreshPresets();
        });
    }

    private static void OnHexWatermarkChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ColorPickerCustom picker) picker.RefreshHexWatermark();
    }

    private static void OnUiLanguageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ColorPickerCustom picker)
        {
            picker.RefreshLangueUi();
            // Mot du point badge dans la nouvelle langue
            // (re-vérification adverse 2026-12-06).
            UiaHelper.LeverChangementStatutBadgeLangue(
                picker, picker.BadgeText, e.OldValue as string, e.NewValue as string);
        }
    }

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ColorPickerCustom picker) picker.RefreshNeon();
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ColorPickerCustom picker)
        {
            picker.RefreshBadge();
            if (e.Property == BadgeTextProperty)
                UiaHelper.LeverChangementStatutBadge(picker, e.OldValue as string, e.NewValue as string, picker.UiLanguage);
        }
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
    // résolution partagée LanguageResolver (Common.cs), textes
    // dans la table partagée StringTable (Common.cs, v59),
    // textes posés en code sur les parties du template
    // (RefreshLangueUi) — les littéraux du template ne sont
    // que l'état d'avant OnApplyTemplate.





    // Texte d'interface dans la langue effective : table
    // embarquée choisie par LanguageResolver (UiLanguage, sinon
    // Language héritée ; hors fr/de/es -> anglais), sinon le
    // repli anglais du site d'appel si la clé est absente.
    private string TexteLangue(string cle, string repliAnglais)
    {
        // Table partagée (v59, Lot 2A) : StringTable (Common.cs)
        // porte les textes FR/EN/DE/ES des trois contrôles à
        // textes embarqués ; résolution et replis inchangés.
        return StringTable.Get(cle, repliAnglais, UiLanguage, Language.IetfLanguageTag);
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
        // Noms UIA des curseurs de canal (balayage anomalies
        // latentes 2026-12-05, famille « noms UIA vides ») :
        // les lettres R/V/B sont des TextBlock voisins, pas
        // des étiquettes — les curseurs s'annonçaient sans
        // nom, impossibles à distinguer au lecteur d'écran.
        UiaHelper.PoserNomLocaliseUia(_sliderR, "ColorPicker_SliderRed", "Red channel",
            TexteLangue("ColorPicker_SliderRed", "Red channel"));
        UiaHelper.PoserNomLocaliseUia(_sliderV, "ColorPicker_SliderGreen", "Green channel",
            TexteLangue("ColorPicker_SliderGreen", "Green channel"));
        UiaHelper.PoserNomLocaliseUia(_sliderB, "ColorPicker_SliderBlue", "Blue channel",
            TexteLangue("ColorPicker_SliderBlue", "Blue channel"));
        NommerBoutonChampUIA();
    }

    // Nom du bouton du champ focalisé (balayage anomalies
    // latentes 2026-12-05, famille « noms UIA vides ») :
    // TransmettreNomUia ne transmet que le Name posé sur
    // le ColorPicker — sans Name, le bouton (arrêt Tab,
    // contenu Grid sans texte) s'annonçait « bouton »
    // anonyme. Repli localisé « Choisir une couleur ».
    // SetCurrentValue par-dessus le Binding (même patron
    // que NommerBoutonEnTete de l'Expander) ; re-nommé au
    // changement de Name et de langue.
    private void NommerBoutonChampUIA()
    {
        if (_fieldButton == null) return;
        string nom = AutomationProperties.GetName(this);
        if (string.IsNullOrEmpty(nom))
            nom = TexteLangue("ColorPicker_FieldButton", "Choose a color");
        _fieldButton.SetCurrentValue(AutomationProperties.NameProperty, nom);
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
            // Boucle de re-synchronisation (audit v59) : un
            // handler consommateur branché sur un curseur
            // ou le champ Hex (template consommateur) peut
            // changer SelectedColor pendant la recopie — la
            // RefreshFromColor imbriquée sort aussitôt
            // (_isSyncing), donc on relit la couleur et on
            // recopie jusqu'à stabilité, borné pour qu'un
            // handler qui oscille ne boucle pas sans fin.
            Media.Color couleur;
            int garde = 0;
            do
            {
                couleur = SelectedColor;
                if (_sliderR != null) _sliderR.Value = couleur.R;
                if (_sliderV != null) _sliderV.Value = couleur.G;
                if (_sliderB != null) _sliderB.Value = couleur.B;
                if (_valueR != null) _valueR.Text = couleur.R.ToString(CultureInfo.InvariantCulture);
                if (_valueV != null) _valueV.Text = couleur.G.ToString(CultureInfo.InvariantCulture);
                if (_valueB != null) _valueB.Text = couleur.B.ToString(CultureInfo.InvariantCulture);
                // On n'écrase pas la frappe en cours : si l'utilisateur
                // est en train de taper dans le champ Hex, son texte
                // reste tel quel jusqu'à Entrée / perte de focus.
                if (_hexBox != null && !_hexModifie)
                    _hexBox.Text = ToHex(couleur);
                RefreshHexWatermark();
            }
            while (SelectedColor != couleur && ++garde < 8);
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
    // null : le gris d'avant (#FFABADB3). Même gris que la
    // retombée de la bordure du cadre du dropdown (ressource
    // ColorPickerDropdownBorderFallback du template XAML).
    private static readonly Brush DefaultPresetSwatchBorderBrush =
        PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFABADB3"));

    private void RefreshPresets()
    {
        _refreshPresetsPlanifie = false;
        if (_presetGrid == null) return;
        double taille = BornesSecurite.TaillePastille(PresetSwatchSize);
        double espacement = BornesSecurite.EspacementPastille(PresetSwatchSpacing);
        // Signature de l'état affiché (2026-12-04, round 3) :
        // rouvrir la palette ou réappliquer le template ne
        // reconstruit plus les pastilles si rien n'a changé
        // (512 boutons recréés coûtaient ~1 s au round 3,
        // L2A-01). Le hash couvre les couleurs affichées
        // (plafond 512), dans l'ordre.
        var couleurs = new List<Media.Color>();
        if (PresetColors != null)
        {
            foreach (Media.Color couleur in PresetColors)
            {
                if (couleurs.Count >= BornesSecurite.MaxPastillesAffichees) break;
                couleurs.Add(couleur);
            }
        }
        int compte = couleurs.Count;
        Controls.ControlTemplate templatePastille = PresetButtonTemplate();
        Brush bordure = PresetSwatchBorderBrush ?? DefaultPresetSwatchBorderBrush;
        Brush survol = PresetSwatchHoverBorderBrush ?? Media.Brushes.Black;
        if (_presetGrid.Children.Count == compte
            && _sigCompte == compte
            && _sigCouleurs != null && _sigCouleurs.SequenceEqual(couleurs)
            && _sigTaille == taille && _sigEspacement == espacement
            && ReferenceEquals(_sigBordure, bordure)
            && _sigCoin == PresetSwatchCornerRadius
            && ReferenceEquals(_sigSurvol, survol)
            && ReferenceEquals(_sigTemplate, templatePastille))
        {
            return;
        }
        _sigCompte = compte;
        _sigCouleurs = couleurs;
        _sigTaille = taille;
        _sigEspacement = espacement;
        _sigBordure = bordure;
        _sigCoin = PresetSwatchCornerRadius;
        _sigSurvol = survol;
        _sigTemplate = templatePastille;
        _presetGrid.Children.Clear();
        if (PresetColors == null) return;
        // Taille / espacement pilotés par les propriétés (nouveau
        // v53, P28), bornés pour rester cliquables et ne pas planter
        // (une valeur NaN / négative / trop petite est ramenée dans
        // l'intervalle, sans toucher à la propriété elle-même).
        // Bornes finies (v59, Lot 2A) : avant, +Infini traversait
        // Math.Max jusqu'à Width = +Infini et levait ici ; taille
        // bornée à [8, 256], espacement à [0, 64], non fini -> défaut.
        // Template partagé + affichage plafonné (v59, Lot 2A) : un
        // seul ControlTemplate pour toutes les pastilles (coins et
        // bordure de survol sont constants pendant la reconstruction ;
        // avant : un template neuf par pastille), et au plus 512
        // pastilles affichées — une palette de 100 000 couleurs
        // venue de données gelait l'interface (100 000 Button +
        // templates, reconstructions O(n²) aux ajouts un par un).
        // Au-delà du plafond, les premières couleurs s'affichent ;
        // la sélection par code (SelectedColor) reste possible
        // pour les autres.
        // Coins et bordure de survol de l'instance (v59,
        // lot 5B) : posés en ressources sur la grille des
        // pastilles — le sous-template XAML les lit en
        // DynamicResource (la frontière du Popup bloque
        // AncestorType, pas la recherche de ressource, qui
        // remonte jusqu'à la grille). Posés avant l'ajout des
        // pastilles ; DynamicResource les suit aussi à chaud.
        _presetGrid.Resources["ColorPickerPresetCornerRadius"] = PresetSwatchCornerRadius;
        _presetGrid.Resources["ColorPickerPresetHoverBrush"] = survol;
        int affichees = 0;
        foreach (Media.Color couleur in PresetColors)
        {
            if (affichees >= BornesSecurite.MaxPastillesAffichees) break;
            affichees++;
            Controls.Button pastille = new()
            {
                Tag = couleur,
                Width = taille,
                Height = taille,
                Margin = new Thickness(espacement),
                SnapsToDevicePixels = true, // v45 : bords nets
                FocusVisualStyle = null,
                Background = PinceauHelper.Gele(couleur),
                BorderBrush = bordure,
                BorderThickness = new Thickness(1),
                Template = templatePastille
            };
            // Nom accessible (audit 2026-12-05) : la pastille
            // est un bouton sans contenu — sans Name, un
            // lecteur d'écran annonce « bouton » sans dire
            // quelle couleur il choisit. Le code hex est le
            // nom (même texte que le motif Value du peer).
            AutomationProperties.SetName(pastille, ToHex(couleur));
            pastille.ToolTip = ToHex(couleur);
            pastille.Click += PresetButton_Click;
            _presetGrid.Children.Add(pastille);
        }
    }

    // Mise à jour en place des pastilles (2026-12-04,
    // round 3) : taille, espacement, bordure, coins et
    // survol ne changent que des propriétés des boutons
    // existants — les recréer (RefreshPresets) coûtait
    // ~350 ms par pose sur 512 pastilles (L2A-01). Les
    // coins et le survol passent par les ressources de la
    // grille (DynamicResource du sous-template) ; taille,
    // espacement et bordure sont posés sur chaque bouton.
    // La signature suit, pour que RefreshPresets reste
    // cohérent. Rien de construit : reconstruction.
    private void MajPastillesEnPlace()
    {
        if (_presetGrid == null) return;
        // Repli code actif (ressource XAML absente) : ses
        // coins et son survol sont figés à la construction
        // du template, les ressources de grille posées
        // ici ne l'atteignent pas — reconstruire, sinon
        // un changement de coins/survol resterait sans
        // effet jusqu'au prochain RefreshPresets.
        if (_presetButtonTemplate == null)
        {
            RefreshPresets();
            return;
        }
        if (_presetGrid.Children.Count == 0 || _sigCompte < 0)
        {
            RefreshPresets();
            return;
        }
        double taille = BornesSecurite.TaillePastille(PresetSwatchSize);
        double espacement = BornesSecurite.EspacementPastille(PresetSwatchSpacing);
        Brush bordure = PresetSwatchBorderBrush ?? DefaultPresetSwatchBorderBrush;
        Brush survol = PresetSwatchHoverBorderBrush ?? Media.Brushes.Black;
        _presetGrid.Resources["ColorPickerPresetCornerRadius"] = PresetSwatchCornerRadius;
        _presetGrid.Resources["ColorPickerPresetHoverBrush"] = survol;
        var marge = new Thickness(espacement);
        foreach (UIElement enfant in _presetGrid.Children)
        {
            if (enfant is Controls.Button pastille)
            {
                pastille.Width = taille;
                pastille.Height = taille;
                pastille.Margin = marge;
                pastille.BorderBrush = bordure;
            }
        }
        _sigTaille = taille;
        _sigEspacement = espacement;
        _sigBordure = bordure;
        _sigCoin = PresetSwatchCornerRadius;
        _sigSurvol = survol;
    }

    // Bouton « Aucune couleur » (nouveau v56, visible seulement
    // si AllowEmpty) : pose l'état vide et referme la Popup.
    // SelectedColor garde la dernière couleur choisie.
    private void ClearColorButton_Click(object sender, RoutedEventArgs e)
    {
        _choixExplicite = true;
        SetCurrentValue(IsEmptyProperty, true);
        SetCurrentValue(IsDropDownOpenProperty, false);
        FocaliserChamp();
    }

    // Rend le focus au champ (PERSO-09) : PART_FieldButton
    // est Focusable=False dans le template par défaut
    // (parité ComboBox natif : le bouton est un décor,
    // l'arrêt Tab est le contrôle) — Focus() dessus
    // échouait en silence, le focus restait dans la
    // Popup fermée puis retombait sur la fenêtre après
    // destruction du HWND. On focalise le bouton
    // seulement si un template consommateur l'a rendu
    // focalisable ; sinon le contrôle, comme un Tab.
    private void FocaliserChamp()
    {
        if (_fieldButton != null && _fieldButton.Focusable) _fieldButton.Focus();
        else Focus();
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
            FocaliserChamp();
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
            CanalSur(_sliderR.Value),
            CanalSur(_sliderV.Value),
            CanalSur(_sliderB.Value));
        if (couleur != SelectedColor)
            SetCurrentValue(SelectedColorProperty, couleur);
    }

    // Canal 0-255 sûr (v59, lot 5B) : une valeur non finie
    // (NaN, infinis — le Slider de base borne déjà NaN à
    // Minimum, ceinture en plus) retombe sur 0 au lieu de
    // traverser la conversion en byte ; les valeurs finies
    // sont bornées à [0, 255] puis tronquées comme avant
    // (le snap à 1 donne déjà des entiers).
    private static byte CanalSur(double valeur)
    {
        return double.IsFinite(valeur) ? (byte)Math.Clamp(valeur, 0.0, 255.0) : (byte)0;
    }

    // Frappe dans le champ Hex : le watermark apparaît / disparaît.
    private void HexBox_TextChanged(object sender, Controls.TextChangedEventArgs e)
    {
        if (!_isSyncing) _hexModifie = true;
        RefreshHexWatermark();
    }

    // Entrée = valider le code hex, Échap = annuler la frappe et
    // refermer la Popup (le champ reprend la couleur courante).
    private void HexBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (_hexBox == null) return;
        if (e.Key == Key.Enter)
        {
            // Hex invalide : la Popup reste ouverte, texte
            // sélectionné pour correction — fermer jetait
            // la frappe sans laisser corriger.
            if (CommitHex())
            {
                SetCurrentValue(IsDropDownOpenProperty, false);
                FocaliserChamp();
            }
            else
            {
                _hexBox.SelectAll();
            }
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
    // Vrai si le champ contenait un hex valide (ou rien
    // à valider) ; faux si la frappe a été rejetée (le
    // champ reprend la couleur courante).
    private bool CommitHex()
    {
        if (_hexBox == null) return true;
        if (!_hexModifie)
        {
            // Aucune frappe à valider : le champ se resynchronise
            // sur la couleur courante au lieu de la réécrire.
            _hexBox.Text = ToHex(SelectedColor);
            RefreshHexWatermark();
            return true;
        }
        _hexModifie = false;
        if (TryParseHex(_hexBox.Text, out Media.Color couleur))
        {
            _choixExplicite = true;
            if (IsEmpty) SetCurrentValue(IsEmptyProperty, false);
            if (couleur != SelectedColor)
                SetCurrentValue(SelectedColorProperty, couleur);
            else
                _hexBox.Text = ToHex(couleur);
            RefreshHexWatermark();
            return true;
        }
        _hexBox.Text = ToHex(SelectedColor);
        RefreshHexWatermark();
        return false;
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
        // Borne d'entrée (v59, lot 5B) : la forme valide la plus
        // longue fait 9 caractères (« #AARRGGBB ») une fois les
        // espaces retirés. Le contrôle par span rejette une
        // entrée géante sans la recopier (le Trim ci-dessous ne
        // copie alors qu'au plus 9 caractères utiles) ; les
        // espaces autour restent tolérés, sémantique inchangée.
        // Le champ Hex borne déjà la frappe à 9 (MaxLength).
        if (texte.AsSpan().Trim().Length > 9) return false;
        // Chiffres natifs (équipe 3, 2026-12-06) : un code
        // tapé en chiffres arabo-indiens/persans était rejeté
        // par l'analyse hexadécimale invariante.
        string hex = BornesSecurite.NormaliserChiffresNatifs(
            texte.Trim(), CultureInfo.CurrentCulture);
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
    /// <summary>OnPropertyChanged(DependencyPropertyChangedEventArgs).</summary>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        FreezableHelper.TransfertHeriteSurChangement(this, e);
        base.OnPropertyChanged(e);
        if (e.Property == LanguageProperty) RefreshLangueUi();
        if (e.Property == AutomationProperties.NameProperty) NommerBoutonChampUIA();
        // Se désactiver palette ouverte la referme
        // (re-coercition, parité ComboBox de base).
        if (e.Property == IsEnabledProperty) CoerceValue(IsDropDownOpenProperty);
        // Ancêtre Collapsed (re-vérification 2026-12-06) :
        // le collapse ne décharge pas — la Popup restait
        // visible et la capture tenue. Fermer dès que le
        // contrôle devient invisible.
        if (e.Property == IsVisibleProperty && !(bool)e.NewValue && IsDropDownOpen)
            SetCurrentValue(IsDropDownOpenProperty, false);
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new ColorPickerCustomAutomationPeer(this);

    // Accessibilité (UIA) : lève le changement de valeur pour les
    // clients d'accessibilité, seulement si un client écoute.
    // FromElement (audit 2026-12-05) : ne pas créer le peer
    // pour un contrôle qu'aucun client n'a encore visité.
    private void LeverChangementValeurUIA(object? ancienneValeur, object? nouvelleValeur)
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        FrameworkElementAutomationPeer.FromElement(this)?.RaisePropertyChangedEvent(
            ValuePatternIdentifiers.ValueProperty, ancienneValeur, nouvelleValeur);
    }

    // Accessibilité (UIA) : lève le changement d'état
    // ouvert/fermé pour les clients d'accessibilité.
    private void LeverChangementExpansionUIA(bool etaitOuvert, bool estOuvert)
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        FrameworkElementAutomationPeer.FromElement(this)?.RaisePropertyChangedEvent(
            ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty,
            etaitOuvert ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed,
            estOuvert ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed);
    }

    // Accessibilité (UIA, audit 2026-12-05) : les enfants du
    // peer changent à l'ouverture/fermeture et à la
    // (ré)application du template — invalider le peer pour
    // que les clients relisent l'arbre.
    private void InvaliderPeerUIA()
        => FrameworkElementAutomationPeer.FromElement(this)?.InvalidatePeer();

    // Accessibilité (UIA) : parties exposées comme enfants
    // du peer quand la palette est ouverte (curseurs R/V/B,
    // champ hex, boutons, pastilles) — voir GetChildrenCore.
    internal UIElement? PartieCurseurRUIA => _sliderR;
    internal UIElement? PartieCurseurVUIA => _sliderV;
    internal UIElement? PartieCurseurBUIA => _sliderB;
    internal UIElement? PartieHexUIA => _hexBox;
    internal UIElement? PartieCopierUIA => _copyHexButton;
    internal UIElement? PartieEffacerUIA => _clearColorButton;
    internal Panel? PartiePastillesUIA => _presetGrid;
    internal UIElement? PartieBoutonUIA => _fieldButton;

    /// <summary>OnApplyTemplate().</summary>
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
            CollageTextePlain.Retirer(_hexBox);
        }
        if (_copyHexButton != null) _copyHexButton.Click -= CopyHexButton_Click;
        if (_clearColorButton != null) _clearColorButton.Click -= ClearColorButton_Click;
        if (_popup?.Child is UIElement ancienContenuPopup)
        {
            ancienContenuPopup.PreviewKeyDown -= PopupChild_PreviewKeyDown;
            ancienContenuPopup.RemoveHandler(Mouse.LostMouseCaptureEvent,
                new MouseEventHandler(PopupChild_LostMouseCapture));
        }
        if (_copyFeedbackTimer != null)
        {
            _copyFeedbackTimer.Tick -= CopyFeedbackTimer_Tick;
            _copyFeedbackTimer.Stop();
        }

        // Parties du template XAML (v59, lot 5B) : contrat
        // PART_ déclaré par les [TemplatePart] de la classe.
        _fieldButton = GetTemplateChild("PART_FieldButton") as Controls.Button;
        // Nom UIA du composite transmis au bouton du champ
        // focalisé (audit UIA 2026-12-05, équipe D).
        UiaHelper.TransmettreNomUia(_fieldButton);
        _popup = GetTemplateChild("PART_Popup") as Popup;
        _presetGrid = GetTemplateChild("PART_PresetGrid") as UniformGrid;
        _sliderR = GetTemplateChild("PART_SliderR") as Controls.Slider;
        _sliderV = GetTemplateChild("PART_SliderV") as Controls.Slider;
        _sliderB = GetTemplateChild("PART_SliderB") as Controls.Slider;
        _valueR = GetTemplateChild("PART_ValueR") as Controls.TextBlock;
        _valueV = GetTemplateChild("PART_ValueV") as Controls.TextBlock;
        _valueB = GetTemplateChild("PART_ValueB") as Controls.TextBlock;
        _hexBox = GetTemplateChild("PART_HexBox") as Controls.TextBox;
        UiaHelper.TransmettreNomUia(_hexBox);
        _copyHexButton = GetTemplateChild("PART_CopyHexButton") as Controls.Button;
        _clearColorButton = GetTemplateChild("PART_ClearColorButton") as Controls.Button;
        _clearColorText = GetTemplateChild("PART_ClearColorText") as Controls.TextBlock;
        _hexWatermark = GetTemplateChild("PART_HexWatermark") as Controls.TextBlock;
        _emptyText = GetTemplateChild("PART_EmptyText") as Controls.TextBlock;
        _labelR = GetTemplateChild("PART_LabelR") as Controls.TextBlock;
        _labelV = GetTemplateChild("PART_LabelV") as Controls.TextBlock;
        _labelB = GetTemplateChild("PART_LabelB") as Controls.TextBlock;
        _glowBorder = GetTemplateChild("PART_GlowBorder") as Border;
        Grid? fieldGrid = GetTemplateChild("PART_FieldGrid") as Grid;

        if (_fieldButton != null) _fieldButton.Click += FieldButton_Click;
        if (_popup != null)
        {
            _popup.PlacementTarget = this;
            _popup.Opened += Popup_Opened;
            _popup.Closed += Popup_Closed;
            if (_popup.Child is UIElement contenuPopup)
            {
                contenuPopup.PreviewKeyDown += PopupChild_PreviewKeyDown;
                // Recapture après drag (triage run 0f2d321) :
                // le Thumb d'un curseur capture en Element
                // pendant le drag ; à la relâche, la capture
                // tombe à null et le LostMouseCapture bulle
                // dans l'arbre du Popup, pas jusqu'au
                // contrôle (arbre séparé) — sans ce crochet,
                // le clic extérieur suivant ne fermerait
                // plus. handledEventsToo : la relâche du
                // Thumb marque l'événement traité.
                contenuPopup.AddHandler(Mouse.LostMouseCaptureEvent,
                    new MouseEventHandler(PopupChild_LostMouseCapture), true);
                _contenuPopupCrochet = contenuPopup;
            }
        }
        if (_sliderR != null) _sliderR.ValueChanged += Slider_ValueChanged;
        if (_sliderV != null) _sliderV.ValueChanged += Slider_ValueChanged;
        if (_sliderB != null) _sliderB.ValueChanged += Slider_ValueChanged;
        if (_hexBox != null)
        {
            _hexBox.TextChanged += HexBox_TextChanged;
            _hexBox.KeyDown += HexBox_KeyDown;
            _hexBox.LostFocus += HexBox_LostFocus;
            // Dépôt hostile (équipe 3, 2026-12-06) : sonde
            // PreviewDrop partagée (CollageTextePlain).
            CollageTextePlain.ProtegerDepot(_hexBox);
        }
        if (_copyHexButton != null) _copyHexButton.Click += CopyHexButton_Click;
        if (_clearColorButton != null) _clearColorButton.Click += ClearColorButton_Click;

        // État initial (RA6.2) : la palette, les curseurs et le champ
        // Hex reflètent SelectedColor dès l'affichage.
        // Le template vient de changer : la ressource de
        // pastille mise en cache peut venir de l'ancien
        // thème, on la re-résout.
        _presetButtonTemplate = null;
        RefreshPresets();
        if (_presetButtonTemplate == null)
        {
            // Le repli code a servi (ressource pas encore résolue) :
            // réessayer une fois chargé dans l'arbre (correctif
            // 2026-12-04, TPL-13).
            Loaded += PresetTemplateLoadedRetry;
        }
        RefreshFromColor();
        RefreshNeon();
        AttachBadge(fieldGrid);
        RefreshBadge();
        RefreshLangueUi();
        InvaliderPeerUIA();
    }

    private void PresetTemplateLoadedRetry(object sender, RoutedEventArgs e)
    {
        Loaded -= PresetTemplateLoadedRetry;
        RefreshPresets();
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
        if (_resyncPopupEnCours) return;
        // Capture posée avant chargement (re-vérification
        // 2026-12-06) : IsDropDownOpen=True en XAML pose la
        // capture avant connexion, son échec laissait la
        // Popup ouverte sans capture (clic extérieur
        // inopérant, aucun LostMouseCapture à venir).
        if (IsDropDownOpen && Mouse.Captured == null)
            Mouse.Capture(this, CaptureMode.SubTree);
        // Échap racine : réessayer l'armement à
        // l'ouverture réelle (fenêtre hôte absente au
        // callback DP d'une liste ouverte en XAML).
        ArmerEchapRacine();
        RecrocheterContenuPopup();
        // Flush synchrone d'une reconstruction planifiée
        // (coalescence des CollectionChanged) : la
        // palette affichée est à jour dès l'ouverture.
        RefreshPresets();
        // Focus différé façon native (renfort round 5) :
        // synchrone, il échouait fenêtre inactive.
        UiaHelper.FocaliserPopupDiffere(
            Dispatcher, () => _hexBox, () => _popup?.IsOpen == true);

        // La Popup doit suivre le champ quand on défile :
        // PopupFollowHelper (Common.cs) tient le suivi et la
        // garde VIE-02.
        _suiviPopup.DemarrerSuivi();
    }

    private void Popup_Closed(object? sender, EventArgs e)
    {
        if (_resyncPopupEnCours) return;
        _suiviPopup.ArreterSuivi();
        // Focus orphelin (audit 2026-12-05, famille VAL-25 ;
        // drapeau PERSO-09) : le champ hex et les curseurs
        // vivent dans la Popup ; si le focus clavier y était
        // à la fermeture, il retombe à null et l'utilisateur
        // ne peut plus taper sans cliquer. Le drapeau posé à
        // la fermeture DP couvre le cas où le focus n'est pas
        // encore orphelin à cet instant.
        if ((_rendreFocusALaFermeture || Keyboard.FocusedElement == null) && IsEnabled)
            FocaliserChamp();
        _rendreFocusALaFermeture = false;
        // La Popup se referme : une frappe hex non validée est
        // annulée, le champ reprend la couleur courante.
        _hexModifie = false;
        if (_hexBox != null && !_hexBox.IsFocused)
            _hexBox.Text = ToHex(SelectedColor);
    }

    // Resynchronise la Popup réelle sur IsDropDownOpen
    // (même filet que DatePickerCustom, HORM-09 round 5) :
    // DP ouverte mais Popup fermée ou déconnectée de sa
    // source de présentation = état résiduel — on repose
    // IsOpen pour recréer la fenêtre, la pose
    // IsDropDownOpen=true rouvre donc toujours. DP fermée
    // (fermeture normale, ou fermeture par capture perdue
    // hors sous-arbre) : rien à faire.
    // Resync en cours : Popup_Closed/Opened ne doivent
    // pas appliquer leurs effets de fermeture/ouverture
    // (focus, hex) pendant la bascule technique.
    private bool _resyncPopupEnCours;
    private bool _rendreFocusALaFermeture;

    private void ResynchroniserPopup()
    {
        if (!IsDropDownOpen || _popup == null) return;
        bool connectee = _popup.Child != null
            && PresentationSource.FromVisual(_popup.Child) != null;
        if (_popup.IsOpen && connectee) return;
        // Bascule sans battement DP (re-vérification
        // 2026-12-06) : SetCurrentValue(IsOpen) sur la
        // liaison TwoWay faisait basculer IsDropDownOpen
        // faux->vrai — callback de fermeture (ColorConfirmed
        // parasite si la couleur avait bougé, capture
        // relâchée) puis callback d'ouverture qui
        // réinitialisait _couleurOuverture (la restauration
        // Échap visait ensuite la couleur du resync).
        // Délier, basculer IsOpen, relier : IsDropDownOpen
        // ne bouge pas, aucun événement DP parasite.
        _resyncPopupEnCours = true;
        try
        {
            System.Windows.Data.BindingBase? liaison =
                System.Windows.Data.BindingOperations.GetBinding(_popup, Popup.IsOpenProperty);
            if (liaison != null)
                System.Windows.Data.BindingOperations.ClearBinding(_popup, Popup.IsOpenProperty);
            _popup.IsOpen = false;
            _popup.IsOpen = true;
            if (liaison != null)
                System.Windows.Data.BindingOperations.SetBinding(_popup, Popup.IsOpenProperty, liaison);
        }
        finally { _resyncPopupEnCours = false; }
    }

    // Capture perdue ou déplacée pendant l'ouverture
    // (parité ComboBox.OnLostMouseCapture, sources WPF ;
    // triage run 0f2d321 ; re-vérification 2026-12-06) :
    // discrimination sur l'état courant de la capture,
    // idempotente, partagée par le contrôle et le
    // contenu du Popup :
    // - capture tombée à null, souris encore sur notre
    //   fenêtre et contrôle connecté -> recapture (le
    //   natif teste GetCapture()==0 ; DirectlyOver non
    //   null est l'équivalent public) ; sinon fermeture
    //   (déconnexion comprise : recapturer un contrôle
    //   retiré de l'arbre échouait en silence et
    //   laissait la DP ouverte jusqu'au Unloaded) ;
    // - capture dans notre sous-arbre (drag de curseur,
    //   pastille, champ Hex)
    //   -> on reste ouvert ;
    // - capture prise par un Popup frère ouvert de la
    //   même fenêtre (ouverture programmatique
    //   simultanée, HORM-09) -> exemption + réarmement
    //   (ArmerExemptionCapture) : fermer ici rendait la
    //   phase simultanée impossible dès que le frère
    //   capturait après nous, et le vol pendant un drag
    //   (capture au Thumb) ne fermait pas du tout —
    //   Popup orphelin sans capture (l'ancien
    //   PopupChild_LostMouseCapture ignorait toute
    //   capture non nulle) ;
    // - capture hors de tout Popup -> fermeture.

    // Échap à la racine de la fenêtre hôte (itération
    // popup #3, déviation bornée du push 78, même
    // patron que ComboBoxCustom) : liste ouverte par
    // exemption frère, frère fermé, focus revenu à
    // son champ — l'Échap part du champ frère et
    // n'atteint aucun de nos gestionnaires. Le signal
    // racine ferme notre liste sans marquer
    // l'événement traité : le frère focalisé traite
    // aussi son Échap (annulation préservée). Focus
    // chez nous = nos propres gestionnaires gardent
    // la main ; focus dans un Popup frère = la route
    // part de son PopupRoot, son Échap ferme le
    // frère et le réarmement tranche ensuite.
    private UIElement? _racineEchap;
    private KeyEventHandler? _surEchapRacine;

    private bool FocusChezNousEchap()
        => IsKeyboardFocusWithin
            || (_popup?.Child is UIElement contenuEchap && contenuEchap.IsKeyboardFocusWithin);

    private void ArmerEchapRacine()
    {
        if (_surEchapRacine != null) return;
        _racineEchap = FenetreHote(this) as UIElement
            ?? PresentationSource.FromVisual(this)?.RootVisual as UIElement;
        if (_racineEchap == null) return;
        _surEchapRacine = (_, e) =>
        {
            if (!IsDropDownOpen) return;
            Key touche = e.Key == Key.System ? e.SystemKey : e.Key;
            if (touche != Key.Escape) return;
            if (FocusChezNousEchap()) return;
            SetCurrentValue(IsDropDownOpenProperty, false);
        };
        _racineEchap.AddHandler(Keyboard.PreviewKeyDownEvent, _surEchapRacine, true);
    }

    private void DesarmerEchapRacine()
    {
        if (_racineEchap != null && _surEchapRacine != null)
            _racineEchap.RemoveHandler(Keyboard.PreviewKeyDownEvent, _surEchapRacine);
        _racineEchap = null;
        _surEchapRacine = null;
    }
    // Piège journal-seulement (itération popup #3) :
    // dernière branche de TraiterCapturePerdue, relue
    // par réflexion si un réarmement retombe.
    internal static string DiagCapture = "aucune";

    private void DiagCaptureBranche(string branche)
    {
        DiagCapture =
            $"ColorPickerCustom : {branche} ; capture={Mouse.Captured?.GetType().Name ?? "null"}"
            + $", focus={Keyboard.FocusedElement?.GetType().Name ?? "null"}"
            + $", exemptee={_captureExemptee}";
        System.Diagnostics.Trace.WriteLine("[POPUP83] " + DiagCapture);
    }

    private void TraiterCapturePerdue()
    {
        if (!IsDropDownOpen)
        {
            DiagCaptureBranche("ferme: desarmement");
            DesarmerExemptionCapture();
            return;
        }
        IInputElement? capture = Mouse.Captured;
        if (capture == null)
        {
            // Capture tombée à null pendant que le focus
            // clavier vit dans un Popup frère (HORM-02) :
            // le focus différé du frère active sa fenêtre,
            // la nôtre se désactive et la capture Win32
            // tombe — fermer ici punissait l'ouverture
            // simultanée entre fenêtres. Exemption +
            // réarmement : le frère fermé, la réévaluation
            // recapture ou ferme sur l'état courant. Un
            // focus en contenu principal (modale, Alt+Tab)
            // ne passe pas ce test et ferme comme avant.
            if (Keyboard.FocusedElement is DependencyObject focusFrere
                && !(_popup?.Child is UIElement contenuPropre && contenuPropre.IsKeyboardFocusWithin)
                && PopupFocusHelper.FocusDansPopupFrere(focusFrere, this))
            {
                DiagCaptureBranche("capture null: exemption focus frere");
                ArmerExemptionCapture(focusFrere);
            }
            // Fenêtre active exigée (re-vérification
            // 2026-12-06) : DirectlyOver non nul vaut aussi
            // souris sur une boîte modale ou fenêtre
            // inactive (Alt+Tab) — recapturer là gardait la
            // Popup ouverte derrière la modale.
            else if (Mouse.PrimaryDevice.DirectlyOver != null
                && PresentationSource.FromVisual(this) != null
                && Window.GetWindow(this)?.IsActive != false)
            {
                DiagCaptureBranche("capture null: recapture");
                DesarmerExemptionCapture();
                // Échec de recapture (itération popup #2) :
                // rester ouvert sans capture laisserait le
                // clic extérieur inopérant indéfiniment —
                // fermeture, comme le natif sans capture.
                if (!Mouse.Capture(this, CaptureMode.SubTree))
                    SetCurrentValue(IsDropDownOpenProperty, false);
            }
            else
            {
                DiagCaptureBranche("capture null: fermeture");
                SetCurrentValue(IsDropDownOpenProperty, false);
            }
        }
        else if (EstDescendantCapture(capture as DependencyObject))
        {
            DiagCaptureBranche("capture chez nous: desarmement");
            DesarmerExemptionCapture();
        }
        else if (CaptureFrerePopup(capture as DependencyObject))
        {
            DiagCaptureBranche("capture frere: exemption");
            ArmerExemptionCapture(capture as DependencyObject);
        }
        else
        {
            DiagCaptureBranche("capture exterieure: fermeture");
            SetCurrentValue(IsDropDownOpenProperty, false);
        }
    }

    /// <inheritdoc/>
    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        TraiterCapturePerdue();
    }

    // Capture relâchée ou volée dans le contenu du
    // Popup (fin de drag, relâche, vol par un frère
    // pendant le drag) : même discrimination que le
    // contrôle, branchée sur le contenu parce que le
    // LostMouseCapture du Thumb bulle dans l'arbre du
    // Popup sans atteindre le contrôle (triage run
    // 0f2d321 ; re-vérification 2026-12-06 : l'ancienne
    // version ne traitait que la capture tombée à
    // null — un vol hors sous-arbre pendant un drag
    // laissait la Popup ouverte sans capture, clic
    // extérieur inopérant).
    private void PopupChild_LostMouseCapture(object sender, MouseEventArgs e)
        => TraiterCapturePerdue();

    // Focus revenu dans notre propre contenu pendant
    // une exemption capture (itération popup #2) :
    // la restauration de focus scope à la fermeture
    // du frère peut atterrir dans notre Popup — ce
    // GotKeyboardFocus bulle à notre PopupRoot, pas
    // à la fenêtre hôte ; il relance la
    // discrimination (recapture sur l'état courant).
    private void PopupChild_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (_captureExemptee) TraiterCapturePerdue();
    }
    // Rebranchement du crochet capture sur le contenu
    // courant (re-vérification 2026-12-06) : le crochet
    // n'était branché qu'à OnApplyTemplate — un
    // remplacement runtime de Popup.Child (template
    // consommateur) laissait la relâche de drag sans
    // recapture, Popup coincée ouverte.
    private UIElement? _contenuPopupCrochet;

    private void RecrocheterContenuPopup()
    {
        UIElement? enfant = _popup?.Child as UIElement;
        if (ReferenceEquals(enfant, _contenuPopupCrochet)) return;
        _contenuPopupCrochet?.RemoveHandler(Mouse.LostMouseCaptureEvent,
            new MouseEventHandler(PopupChild_LostMouseCapture));
        _contenuPopupCrochet?.RemoveHandler(Keyboard.GotKeyboardFocusEvent,
            new KeyboardFocusChangedEventHandler(PopupChild_GotKeyboardFocus));
        _contenuPopupCrochet = enfant;
        enfant?.AddHandler(Mouse.LostMouseCaptureEvent,
            new MouseEventHandler(PopupChild_LostMouseCapture), true);
        enfant?.AddHandler(Keyboard.GotKeyboardFocusEvent,
            new KeyboardFocusChangedEventHandler(PopupChild_GotKeyboardFocus), true);
    }


    // Capture restaurée par la pile WPF sur un contrôle
    // déjà fermé (un Popup frère empilé au-dessus de
    // nous s'est fermé après notre fermeture
    // programmatique) : relâcher tout de suite, sinon
    // le prochain clic extérieur est avalé par un
    // contrôle fermé qui tient la capture.
    /// <inheritdoc/>
    protected override void OnGotMouseCapture(MouseEventArgs e)
    {
        base.OnGotMouseCapture(e);
        if (!IsDropDownOpen && ALaCapture()) Mouse.Capture(null);
    }

    // Relâche la capture si elle est tenue par notre
    // sous-arbre (contrôle, champ, contenu du Popup).
    private void RelacherCaptureNotre()
    {
        IInputElement? capture = Mouse.Captured;
        if (capture != null && EstDescendantCapture(capture as DependencyObject))
            Mouse.Capture(null);
    }

    // Réarmement après exemption capture (miroir souris
    // de PopupFocusHelper.RearmerApresExemption) : on
    // surveille Got/LostMouseCapture à la racine de la
    // fenêtre hôte (les changements de capture du
    // contenu principal y bullent) et la fermeture du
    // Popup frère attribué (une relâche dans son
    // contenu ne bulle qu'à son PopupRoot). Chaque
    // signal relance TraiterCapturePerdue, qui tranche
    // sur l'état courant : recapture, maintien de
    // l'exemption ou fermeture.
    private void ArmerExemptionCapture(DependencyObject? capture)
    {
        MettreAJourPopupFrereSurveille(capture);
        if (_captureExemptee) return;
        _captureExemptee = true;
        _racineCapture = FenetreHote(this) as UIElement
            ?? PresentationSource.FromVisual(this)?.RootVisual as UIElement;
        _surCaptureChangee = (_, _) => TraiterCapturePerdue();
        // Signal focus de réarmement (itération popup
        // #2, HORM-19 journal 78) : la fermeture du
        // frère se termine par une retombée de focus
        // (champ du frère, fenêtre principale, null)
        // qui n'est ni un événement de capture ni le
        // Closed déjà consommé — sans ce signal, la
        // réévaluation unique se consommait avant la
        // retombée et la capture restait à null,
        // popup ouverte. Chaque transition de focus
        // du contenu principal relance la
        // discrimination sur l'état courant.
        _surFocusCapture = (_, _) => TraiterCapturePerdue();
        if (_racineCapture != null)
        {
            _racineCapture.AddHandler(Mouse.LostMouseCaptureEvent, _surCaptureChangee, true);
            _racineCapture.AddHandler(Mouse.GotMouseCaptureEvent, _surCaptureChangee, true);
            _racineCapture.AddHandler(Keyboard.GotKeyboardFocusEvent, _surFocusCapture, true);
            _racineCapture.AddHandler(Keyboard.LostKeyboardFocusEvent, _surFocusCapture, true);
        }
    }

    private void DesarmerExemptionCapture()
    {
        if (!_captureExemptee) return;
        _captureExemptee = false;
        if (_racineCapture != null && _surCaptureChangee != null)
        {
            _racineCapture.RemoveHandler(Mouse.LostMouseCaptureEvent, _surCaptureChangee);
            _racineCapture.RemoveHandler(Mouse.GotMouseCaptureEvent, _surCaptureChangee);
        }
        if (_racineCapture != null && _surFocusCapture != null)
        {
            _racineCapture.RemoveHandler(Keyboard.GotKeyboardFocusEvent, _surFocusCapture);
            _racineCapture.RemoveHandler(Keyboard.LostKeyboardFocusEvent, _surFocusCapture);
        }
        _racineCapture = null;
        _surCaptureChangee = null;
        _surFocusCapture = null;
        if (_popupFrereSurveille != null && _surFermetureFrere != null)
            _popupFrereSurveille.Closed -= _surFermetureFrere;
        _popupFrereSurveille = null;
        _surFermetureFrere = null;
    }

    private void MettreAJourPopupFrereSurveille(DependencyObject? capture)
    {
        Popup? frere = capture != null
            ? TrouverPopup(capture) ?? PopupFrereDuProprietaire(capture)
            : null;
        if (ReferenceEquals(frere, _popupFrereSurveille)) return;
        if (_popupFrereSurveille != null && _surFermetureFrere != null)
            _popupFrereSurveille.Closed -= _surFermetureFrere;
        _popupFrereSurveille = frere;
        _surFermetureFrere = null;
        if (frere != null)
        {
            _surFermetureFrere = (_, _) => Dispatcher.BeginInvoke(
                DispatcherPriority.Background,
                new Action(() => { if (_captureExemptee) TraiterCapturePerdue(); }));
            frere.Closed += _surFermetureFrere;
            // Frère encore en ouverture (IsOpen pas encore
            // transféré) : s'il se referme avant d'avoir
            // ouvert, Closed ne partira jamais et une
            // relâche de capture dans une autre fenêtre
            // ne bulle pas à notre racine — une
            // réévaluation Background tranche alors sur
            // l'état courant (le transfert de liaison a
            // eu lieu, ou le frère est refermé).
            if (!frere.IsOpen)
                Dispatcher.BeginInvoke(
                    DispatcherPriority.Background,
                    new Action(() => { if (_captureExemptee) TraiterCapturePerdue(); }));
        }
    }

    // La capture est-elle tenue par un Popup frère
    // ouvert de la même fenêtre hôte ? Deux formes :
    // contenu d'un Popup frère (racine PopupRoot), ou
    // propriétaire d'un Popup frère ouvert (contrôle
    // dropdown frère tenant sa capture SubTree, ou son
    // champ en drag de sélection). Un Popup non
    // attribuable garde l'exemption (parité
    // PopupFocusHelper).
    private bool CaptureFrerePopup(DependencyObject? noeud)
    {
        if (noeud == null) return false;
        Visual? visuel = VersVisuel(noeud);
        if (visuel != null)
        {
            Visual? racine = PresentationSource.FromVisual(visuel)?.RootVisual;
            if (racine != null && racine.GetType().Name == "PopupRoot")
            {
                Popup? frere = TrouverPopup(noeud);
                if (frere == null) return true;
                if (ReferenceEquals(frere, _popup)) return false;
                // Exemption entre fenêtres (HORM-02) : la
                // capture souris est globale au thread —
                // exiger la même fenêtre fermait le premier
                // popup dès qu'un frère d'une autre fenêtre
                // capturait. Épisode vivant exigé
                // (itération popup #2) : le contenu d'un
                // frère déjà fermé par son DP n'exempte
                // plus — le réarmement tranche alors sur
                // l'état courant.
                return PopupFocusHelper.EpisodeFrereVivant(frere, this);
            }
        }
        return PopupFrereDuProprietaire(noeud) != null;
    }

    // Popup frère ouvert du propriétaire de la capture :
    // remontée des ancêtres du nœud capturé (arrêt avant
    // la fenêtre) ; un ancêtre ne compte comme
    // propriétaire que s'il contient un Popup ouvert
    // dont il est le parent de template (TemplatedParent)
    // ou la cible de placement. Sans cette attribution,
    // un conteneur commun (le panneau qui héberge les
    // deux frères) « trouvait » le Popup frère pour une
    // capture posée sur un témoin extérieur — les deux
    // frères restaient ouverts capture hors Popup.
    private Popup? PopupFrereDuProprietaire(DependencyObject noeud)
    {
        DependencyObject? courant = noeud;
        // Remontée jusqu'à la racine (re-vérification
        // 2026-12-06) : la borne 32 classait une capture
        // frère en « extérieur » dans un template
        // consommateur profond (fermeture pendant une
        // ouverture simultanée). Arbre acyclique : borne
        // de sécurité large seulement.
        for (int i = 0; i < 10000 && courant != null; i++)
        {
            if (courant is Window) return null;
            if (courant is FrameworkElement element
                && PresentationSource.FromVisual(element)?.RootVisual is Visual racine
                && racine.GetType().Name == "PopupRoot")
                return null;
            if (courant is Visual visuel)
            {
                Popup? trouve = ChercherPopupFrereOuvert(visuel);
                if (trouve != null) return trouve;
            }
            courant = VisualTreeHelper.GetParent(courant)
                ?? LogicalTreeHelper.GetParent(courant);
        }
        return null;
    }

    private Popup? ChercherPopupFrereOuvert(Visual proprietaire)
    {
        var pile = new Stack<DependencyObject>();
        pile.Push(proprietaire);
        int visites = 0;
        while (pile.Count > 0 && visites < 100000)
        {
            DependencyObject courant = pile.Pop();
            visites++;
            if (courant is Popup popup && (popup.IsOpen || ProprietaireEnOuverture(proprietaire))
                && !ReferenceEquals(popup, _popup)
                && (ReferenceEquals(popup.TemplatedParent, proprietaire)
                    || (popup.TemplatedParent == null
                        && ReferenceEquals(popup.PlacementTarget, proprietaire))))
                return popup;
            int enfants = VisualTreeHelper.GetChildrenCount(courant);
            for (int i = 0; i < enfants; i++)
                pile.Push(VisualTreeHelper.GetChild(courant, i));
        }
        return null;
    }

    // Frère en cours d'ouverture (HORM-19, MAX-03,
    // HORM-02 ; sources WPF ComboBox.
    // OnIsDropDownOpenChanged) : le frère pose sa capture
    // SubTree dans son callback IsDropDownOpen, avant
    // que le binding TwoWay transfère IsOpen à sa Popup
    // (« Popup.IsOpen is databound to IsDropDownOpen.
    // We can't know if IsDropDownOpen will be
    // invalidated before Popup.IsOpen »). Exiger IsOpen
    // classait cette capture « extérieure » et fermait
    // le premier popup. Un propriétaire dont
    // IsDropDownOpen est vrai est en ouverture : même
    // exemption, le réarmement (Closed du frère +
    // réévaluation Background) tranche ensuite.
    private static bool ProprietaireEnOuverture(Visual proprietaire) => proprietaire switch
    {
        ComboBoxCustom c => c.IsDropDownOpen,
        DatePickerCustom d => d.IsDropDownOpen,
        ColorPickerCustom cp => cp.IsDropDownOpen,
        TimePickerCustom t => t.IsDropDownOpen,
        AutoCompleteBoxCustom a => a.IsDropDownOpen,
        SearchBoxCustom s => s.IsDropDownOpen,
        _ => false
    };

    private static Visual? VersVisuel(DependencyObject noeud)
    {
        DependencyObject? courant = noeud;
        while (courant != null)
        {
            if (courant is Visual visuel) return visuel;
            courant = LogicalTreeHelper.GetParent(courant);
        }
        return null;
    }

    private static Popup? TrouverPopup(DependencyObject noeud)
    {
        DependencyObject? courant = noeud;
        while (courant != null)
        {
            if (courant is Popup popup) return popup;
            courant = LogicalTreeHelper.GetParent(courant);
        }
        return null;
    }

    // Fenêtre hôte par remontée PlacementTarget (même
    // logique que PopupFocusHelper, Popups.cs :
    // Window.GetWindow s'arrête à PopupRoot).
    private static Window? FenetreHote(DependencyObject noeud)
    {
        DependencyObject? courant = noeud;
        for (int i = 0; i < 16 && courant != null; i++)
        {
            if (courant is Window fenetre) return fenetre;
            if (courant is Popup popup)
            {
                courant = popup.PlacementTarget ?? LogicalTreeHelper.GetParent(popup);
                continue;
            }
            if (courant is Visual visuel)
            {
                Visual? racine = PresentationSource.FromVisual(visuel)?.RootVisual;
                if (racine is Window fenetreRacine) return fenetreRacine;
                if (racine != null && racine.GetType().Name == "PopupRoot")
                {
                    courant = TrouverPopup(courant);
                    continue;
                }
                return null;
            }
            courant = LogicalTreeHelper.GetParent(courant);
        }
        return null;
    }

    // Clic extérieur capturé (parité ComboBox.OnMouse-
    // ButtonDown, sources WPF) : capturé par nous et
    // OriginalSource == le contrôle lui-même (clic hors
    // bouton du champ et hors palette, redirigé vers le
    // contrôle par la capture) -> ferme. Le clic sur le
    // bouton du champ bascule par FieldButton_Click.
    /// <inheritdoc/>
    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);
        if (IsDropDownOpen && ALaCapture()
            && ReferenceEquals(e.OriginalSource, this))
            SetCurrentValue(IsDropDownOpenProperty, false);
    }

    private bool ALaCapture() => ReferenceEquals(Mouse.Captured, this);

    // Descendant au sens capture (parité MenuBase.
    // IsDescendant, sources WPF) : contenu du Popup
    // (arbre visuel séparé, PopupRoot est interne à WPF)
    // ou remontée visuelle/logique jusqu'au contrôle.
    private bool EstDescendantCapture(DependencyObject? noeud)
    {
        if (noeud == null) return false;
        if (_popup?.Child is Visual contenu && noeud is Visual visuel
            && (ReferenceEquals(visuel, contenu) || contenu.IsAncestorOf(visuel)))
            return true;
        while (noeud != null)
        {
            if (ReferenceEquals(noeud, this)) return true;
            noeud = VisualTreeHelper.GetParent(noeud)
                ?? LogicalTreeHelper.GetParent(noeud);
        }
        return false;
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
    // Annulation du choix en cours (interne, 2026-12-04) : le
    // RichTextBox s'en sert pour son Échap quand le focus est
    // hors de la palette — même effet que l'Échap du picker
    // (restaure la couleur d'ouverture, ferme sans confirmer).
    internal void AnnulerChoix() => AnnulerEtFermer();

    private void AnnulerEtFermer()
    {
        // Fermée : rien à annuler (la photo d'ouverture
        // est périmée, la restaurer écraserait un choix
        // fait depuis).
        if (!IsDropDownOpen) return;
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
        _hexModifie = false;
        if (_hexBox != null) _hexBox.Text = ToHex(SelectedColor);
        SetCurrentValue(IsDropDownOpenProperty, false);
        FocaliserChamp();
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
        else if (e.Key == Key.Tab)
        {
            // Tab : fermer et sortir du contrôle (parité
            // ComboBox). Sans ce handler, Tab déplace le
            // focus hors de la Popup mais la laisse
            // ouverte, capture souris engagée. Le focus
            // passe d'abord au champ : la perte de focus
            // du champ Hex valide la frappe en cours
            // avant que la fermeture ne décide du
            // ColorConfirmed.
            e.Handled = true;
            bool arriere = (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;
            FocaliserChamp();
            SetCurrentValue(IsDropDownOpenProperty, false);
            if (_fieldButton != null)
                _fieldButton.MoveFocus(new TraversalRequest(
                    arriere ? FocusNavigationDirection.Previous : FocusNavigationDirection.Next));
            else
                MoveFocus(new TraversalRequest(
                    arriere ? FocusNavigationDirection.Previous : FocusNavigationDirection.Next));
        }
    }

    /// <summary>OnKeyDown(KeyEventArgs).</summary>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        // Alt+Bas : ouvrir/fermer (parité ComboBox de
        // base). Alt+Bas arrive en Key.System /
        // SystemKey=Down.
        if (e.Key == Key.System && e.SystemKey == Key.Down
            && (Keyboard.Modifiers & ModifierKeys.Alt) == ModifierKeys.Alt)
        {
            SetCurrentValue(IsDropDownOpenProperty, !IsDropDownOpen);
            e.Handled = true;
        }
        else if (e.Key == Key.F4
            && (Keyboard.Modifiers & ModifierKeys.Alt) == 0)
        {
            // F4 bascule (équipe 3, 2026-12-06, parité de
            // base) ; fermée par F4 = annulation comme Échap.
            if (IsDropDownOpen) AnnulerEtFermer();
            else SetCurrentValue(IsDropDownOpenProperty, true);
            e.Handled = true;
        }
        else if (!IsDropDownOpen && (e.Key == Key.Down || e.Key == Key.Enter || e.Key == Key.Space))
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

    // Le template vit en XAML (Model/ColorPickerCustom.xaml,
    // v59 lot 5B) : grille PART_FieldGrid, bordure
    // PART_GlowBorder, bouton PART_FieldButton (sous-template
    // PART_FieldButtonBorder), aperçu PART_SwatchBorder /
    // PART_SwatchEmptyBorder, PART_HexText / PART_EmptyText,
    // PART_Popup (palette PART_PresetGrid, bouton
    // PART_ClearColorButton, curseurs PART_SliderR/V/B, champ
    // PART_HexBox). Restent en code, posés dans
    // RefreshPresets : le remplissage de la palette (plafond
    // 512) et les ressources d'instance des pastilles (coins
    // + survol, lues en DynamicResource par le sous-template
    // XAML — la frontière du Popup bloque AncestorType).

    // Template d'une pastille : ressource XAML
    // ColorPickerPresetButtonTemplate, dans les
    // ControlTemplate.Resources du template du contrôle
    // (ColorPickerCustom.xaml — bordure PART_PresetBorder,
    // survol par trigger), partagée par toutes les pastilles.
    // Résolue une fois par instance : recherche dans l'arbre,
    // puis via le style de thème (les clés string d'un
    // dictionnaire de thème sont invisibles à TryFindResource,
    // voir plus bas). Repli :
    // si un style consommateur remplace le dictionnaire sans
    // fournir la ressource, le même template est construit en
    // code (BuildPresetButtonTemplate, coins et survol figés
    // à la reconstruction, comme avant la v59) — jamais de
    // crash, rendu identique.
    private Controls.ControlTemplate PresetButtonTemplate()
    {
        if (_presetButtonTemplate != null) return _presetButtonTemplate;

        // Résolution multi-source (correctif 2026-12-04, TPL-13) :
        // TryFindResource depuis le contrôle seul peut échouer au
        // premier OnApplyTemplate (recherche de thème pas encore
        // aboutie dans le contexte du harnais) alors que la
        // ressource existe dans le dictionnaire fusionné. On essaie
        // aussi depuis la grille des pastilles (dans le template :
        // sa recherche traverse les ressources du template et le
        // thème du parent) et les ressources du template lui-même.
        // Le repli code ne sert que si la ressource est réellement
        // absente partout (style consommateur sans le dictionnaire).
        // Garde (balayage démarrage 2026-12-06) : TryFindResource
        // peut lever si une ressource différée consommatrice lève
        // à sa réalisation — le repli code ci-dessous doit
        // gagner, jamais une exception pendant OnApplyTemplate.
        // Sondes Contains sans trace d'abord (TPL-10,
        // famille TagBox/ScrollViewer) : TryFindResource en
        // premier traçait un Warning 9 à chaque instance —
        // la clé string du dictionnaire de thème lui est
        // invisible (SystemResources ne sert que les clés
        // Type/ResourceKey, cause prouvée TPL-13). Ordre :
        // marche Contains (contrôle, puis grille des
        // pastilles dans le template), ressources du
        // template, style de thème par clé Type, et
        // TryFindResource gardé en dernier recours pour les
        // portées exotiques — il ne trace alors qu'en vrai
        // échec (repli code). Garde (balayage démarrage
        // 2026-12-06) : une ressource différée consommatrice
        // qui lève à sa réalisation ne doit jamais planter
        // OnApplyTemplate.
        object? trouvee = RessourceTraceHelper.ChercherSansTrace(this, "ColorPickerPresetButtonTemplate")
            ?? (_presetGrid != null
                ? RessourceTraceHelper.ChercherSansTrace(_presetGrid, "ColorPickerPresetButtonTemplate")
                : null);
        if (trouvee == null && Template?.Resources is ResourceDictionary ressourcesTemplate
            && ressourcesTemplate.Contains("ColorPickerPresetButtonTemplate"))
        {
            trouvee = ressourcesTemplate["ColorPickerPresetButtonTemplate"];
        }
        trouvee ??= RessourceStyleTheme("ColorPickerPresetButtonTemplate");
        if (trouvee == null)
        {
            try
            {
                trouvee = TryFindResource("ColorPickerPresetButtonTemplate")
                    ?? _presetGrid?.TryFindResource("ColorPickerPresetButtonTemplate");
            }
            catch
            {
                trouvee = null;
            }
        }
        if (trouvee is Controls.ControlTemplate ressource)
        {
            _presetButtonTemplate = ressource;
            return ressource;
        }

        Brush survolRepli = PresetSwatchHoverBorderBrush ?? Media.Brushes.Black;
        if (_templateRepli != null && _repliCoin == PresetSwatchCornerRadius
            && ReferenceEquals(_repliSurvol, survolRepli))
            return _templateRepli;
        _templateRepli = BuildPresetButtonTemplate(PresetSwatchCornerRadius, survolRepli);
        _repliCoin = PresetSwatchCornerRadius;
        _repliSurvol = survolRepli;
        return _templateRepli;
    }

    // Retrouve une ressource string du dictionnaire de thème
    // via le style de thème (clé Type, seule voie que
    // SystemResources sert pour Generic.xaml) : ressources du
    // style puis de son template, en suivant BasedOn. Sert de
    // filet quand la recherche dans l'arbre ne voit pas le
    // dictionnaire de thème (contrôle détaché, template
    // consommateur). Voir PresetButtonTemplate.
    private object? RessourceStyleTheme(string cle)
    {
        Style? style;
        try
        {
            style = TryFindResource(typeof(ColorPickerCustom)) as Style;
        }
        catch
        {
            return null;
        }
        while (style != null)
        {
            if (style.Resources.Contains(cle)) return style.Resources[cle];
            foreach (SetterBase sb in style.Setters)
            {
                if (sb is Setter setter
                    && setter.Property == Controls.Control.TemplateProperty
                    && setter.Value is Controls.ControlTemplate tpl
                    && tpl.Resources.Contains(cle))
                {
                    return tpl.Resources[cle];
                }
            }
            style = style.BasedOn;
        }
        return null;
    }

    /// <summary>
    /// Repli code du template d'une pastille (v59, lot 5B) :
    /// même rendu que la ressource XAML
    /// ColorPickerPresetButtonTemplate, construit seulement si
    /// la ressource est introuvable (voir PresetButtonTemplate).
    /// Une bordure dont le fond est la couleur (Background du
    /// Button), bordure grise, coins à 4 px ; au survol, la
    /// bordure devient noire. Coins et bordure de survol
    /// pilotés par les propriétés (nouveau v53, P28) : passés
    /// en paramètres et figés à la reconstruction (pas de
    /// binding — le TemplatedParent est le Button de la
    /// pastille, qui n'a pas ces propriétés ; la ressource
    /// XAML, elle, les lit en DynamicResource).
    /// </summary>
    private static Controls.ControlTemplate BuildPresetButtonTemplate(
        CornerRadius coins, Brush bordureSurvol)
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        FrameworkElementFactory border = new(typeof(Controls.Border));
        border.Name = "PART_PresetBorder";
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
            TargetName = "PART_PresetBorder",
            Value = bordureSurvol
        });
        template.Triggers.Add(hoverTrigger);

        return template;
    }

    #endregion

}

/// <summary>
/// Peer d'accessibilité (UIA) de <see cref="ColorPickerCustom"/> :
/// motif ExpandCollapse (ouverture de la palette) et motif Value
/// (couleur au format hexadécimal, vide si IsEmpty). SetValue
/// accepte un hexadécimal (voir TryParseHex) ; une valeur vide
/// pose l'état vide si AllowEmpty, sinon elle est refusée.
/// </summary>
public class ColorPickerCustomAutomationPeer : FrameworkElementAutomationPeer, IExpandCollapseProvider, IValueProvider
{
    /// <summary>Crée le peer pour le ColorPicker donné.</summary>
    public ColorPickerCustomAutomationPeer(ColorPickerCustom owner) : base(owner)
    {
        owner.IsEnabledChanged += OnOwnerIsEnabledChanged;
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
        string? langue = null;
        try { pose = base.GetItemStatusCore(); }
        catch { /* repli badge ci-dessous */ }
        // Lecture DP gardée : un peer ne lève jamais
        // (appel hors thread d'interface = repli, pas
        // de renvoi synchrone pendant une lecture UIA).
        try
        {
            if (Owner is ColorPickerCustom controle)
            {
                texte = controle.BadgeText;
                langue = controle.UiLanguage;
            }
        }
        catch { /* repli : aucun statut de badge */ }
        return UiaHelper.StatutBadge(Owner, texte, pose, langue);
    }

    private void OnOwnerIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        bool ancienReadOnly = !(bool)e.OldValue;
        bool readOnly = IsReadOnly;
        if (ancienReadOnly == readOnly) return;
        RaisePropertyChangedEvent(ValuePatternIdentifiers.IsReadOnlyProperty, ancienReadOnly, readOnly);
    }

    private ColorPickerCustom Controle => (ColorPickerCustom)Owner;

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ComboBox;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(ColorPickerCustom);

    // GetPattern est le chemin des vrais clients UIA
    // (GetPatternProvider → GetWrappedPattern → GetPattern) :
    // sans cette surcharge, le GetPattern de base rend null
    // et le motif implémenté par ce peer est invisible aux
    // lecteurs d'écran (audit 2026-12-05 — les scénarios
    // testaient par cast direct, ce qui masquait le trou).
    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.ExpandCollapse || patternInterface == PatternInterface.Value)
            return this;
        return base.GetPattern(patternInterface);
    }

    // Un peer ne doit jamais lever sur un objet consommateur
    // hostile (TPL-05) : le GetNameCore de base passe par
    // LabeledBy (GetName du peer étiquette) et GetPlainText
    // (Content.ToString d'un ContentControl), le
    // GetHelpTextCore de base par le ToolTip FrameworkElement
    // et son GetPlainText. Repli gardé : les valeurs posées
    // par AutomationProperties, lues directement.
    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        try { return base.GetNameCore(); }
        catch { return AutomationProperties.GetName(Controle) ?? string.Empty; }
    }

    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        try { return base.GetHelpTextCore(); }
        catch { return AutomationProperties.GetHelpText(Controle) ?? string.Empty; }
    }

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        // Enfants réels quand la palette est ouverte (audit
        // 2026-12-05) : curseurs R/V/B (leurs peers portent
        // RangeValue), champ hex, boutons Copier/Effacer et
        // pastilles (boutons nommés par leur hex, motif
        // Invoke). Sans eux, un lecteur d'écran ne pouvait
        // ni régler un canal ni choisir une pastille, et le
        // focus clavier atterrissait sur des peers orphelins.
        var enfants = new List<AutomationPeer>();
        // Bouton du champ toujours (audit UIA 2026-12-05,
        // équipe D) : c'est l'arrêt Tab et l'action
        // d'ouverture — fermé, il doit rester atteignable
        // (Invoke) au lecteur d'écran.
        AjouterEnfant(enfants, Controle.PartieBoutonUIA);
        if (!Controle.IsDropDownOpen) return enfants;
        AjouterEnfant(enfants, Controle.PartieCurseurRUIA);
        AjouterEnfant(enfants, Controle.PartieCurseurVUIA);
        AjouterEnfant(enfants, Controle.PartieCurseurBUIA);
        AjouterEnfant(enfants, Controle.PartieHexUIA);
        AjouterEnfant(enfants, Controle.PartieCopierUIA);
        AjouterEnfant(enfants, Controle.PartieEffacerUIA);
        if (Controle.PartiePastillesUIA is Panel grille)
            foreach (UIElement pastille in grille.Children)
                AjouterEnfant(enfants, pastille);
        return UiaHelper.SansPastillesBadge(enfants);
    }

    // Ajout gardé (balayage anomalies latentes
    // 2026-12-05) : voir UiaHelper.AjouterEnfantGarde —
    // une partie de template consommateur dont
    // OnCreateAutomationPeer lève ne doit pas casser
    // GetChildrenCore pendant UpdateSubtree.
    private static void AjouterEnfant(List<AutomationPeer> enfants, UIElement? element)
        => UiaHelper.AjouterEnfantGarde(enfants, element);

    /// <inheritdoc/>
    protected override bool HasKeyboardFocusCore() => Controle.IsKeyboardFocusWithin;

    /// <inheritdoc/>
    protected override void SetFocusCore()
    {
        // Palette ouverte : le focus va au champ hex (même
        // cible que Popup_Opened) ; fermée : au contrôle.
        FrameworkElement cible = Controle.IsDropDownOpen && Controle.PartieHexUIA is FrameworkElement hex
            ? hex : Controle;
        UiaHelper.FocaliserCible(Controle, cible);
    }

    /// <inheritdoc/>
    public ExpandCollapseState ExpandCollapseState => Controle.IsDropDownOpen
        ? ExpandCollapseState.Expanded
        : ExpandCollapseState.Collapsed;

    /// <inheritdoc/>
    public void Expand()
    {
        if (!Controle.IsEnabled) throw new ElementNotEnabledException();
        // SetCurrentValue : un Binding sur IsDropDownOpen
        // survit à l'ouverture UIA (RA2.5).
        Controle.SetCurrentValue(ColorPickerCustom.IsDropDownOpenProperty, true);
    }

    /// <inheritdoc/>
    public void Collapse()
    {
        if (!Controle.IsEnabled) throw new ElementNotEnabledException();
        Controle.SetCurrentValue(ColorPickerCustom.IsDropDownOpenProperty, false);
    }

    /// <inheritdoc/>
    public bool IsReadOnly => !Controle.IsEnabled;

    /// <inheritdoc/>
    public string Value => Controle.IsEmpty ? string.Empty : ColorPickerCustom.ToHex(Controle.SelectedColor);

    /// <inheritdoc/>
    public void SetValue(string value)
    {
        if (!Controle.IsEnabled) throw new ElementNotEnabledException();
        // ArgumentNullException (audit 2026-12-05) : null
        // suivait le chemin « vide » et effaçait la couleur
        // en silence quand AllowEmpty est vrai.
        ArgumentNullException.ThrowIfNull(value);
        if (string.IsNullOrWhiteSpace(value))
        {
            if (Controle.AllowEmpty)
            {
                Controle.SetCurrentValue(ColorPickerCustom.IsEmptyProperty, true);
                return;
            }
            throw new ArgumentException("Valeur vide refusée : AllowEmpty est faux.", nameof(value));
        }
        if (ColorPickerCustom.TryParseHex(value, out Media.Color couleur))
        {
            // SetCurrentValue : un Binding TwoWay sur
            // SelectedColor survit à l'écriture UIA.
            Controle.SetCurrentValue(ColorPickerCustom.SelectedColorProperty, couleur);
            return;
        }
        throw new ArgumentException("Couleur hexadécimale invalide.", nameof(value));
    }
}
