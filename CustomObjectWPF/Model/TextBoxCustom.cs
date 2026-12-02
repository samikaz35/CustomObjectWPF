// CustomObjectWPF — TextBoxCustom

using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Text.RegularExpressions;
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
/// TextBox classique avec coins arrondis (CornerRadius) et bordure
/// qui change au focus (FocusedBorderBrush).
/// Tout le reste est hérité de TextBox : Text, MaxLength, sélection,
/// clavier, copier/coller, etc.
/// Validation (nouveau v37) : InputMask (regex) + IsValid / ErrorMessage.
/// Quand le texte ne matche pas le masque, la bordure devient rouge
/// (ErrorBorderBrush, sinon rouge) et un message s'affiche sous le champ
/// (sauf si ShowErrorMessage est faux). La saisie n'est jamais bloquée :
/// on valide, on n'empêche pas de taper.
/// </summary>
public class TextBoxCustom : Controls.TextBox
{
    #region Dependency Properties

    /// <summary>
    /// Coins arrondis du champ. 0 = rectangle vif.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(TextBoxCustom),
            new PropertyMetadata(new CornerRadius(10)));

    /// <summary>
    /// Couleur de la bordure quand le champ a le focus (clavier).
    /// null (défaut) = garde BorderBrush.
    /// </summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty =
        DependencyProperty.Register(
            nameof(FocusedBorderBrush),
            typeof(Brush),
            typeof(TextBoxCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Texte d'aide affiché quand le champ est vide (ex. "Mot de passe").
    /// Vide (défaut) = pas de texte d'aide.
    /// </summary>
    public static readonly DependencyProperty WatermarkProperty =
        DependencyProperty.Register(
            nameof(Watermark),
            typeof(string),
            typeof(TextBoxCustom),
            new PropertyMetadata(""));

    /// <summary>
    /// Couleur du texte d'aide. Défaut : gris #FF808080.
    /// (Couleur pleine, sans opacité : c'est elle qui fait la
    /// différence avec le texte tapé.)
    /// </summary>
    public static readonly DependencyProperty WatermarkColorProperty =
        DependencyProperty.Register(
            nameof(WatermarkColor),
            typeof(Brush),
            typeof(TextBoxCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF808080"))));
    /// <summary>
    /// Affiche le bouton X (effacer) à droite du champ. Faux par défaut
    /// (il faut l'activer explicitement, comme le Néon). Quand il est
    /// vrai, le X apparaît seulement quand le champ n'est pas vide.
    /// </summary>
    public static readonly DependencyProperty ShowClearButtonProperty =
        DependencyProperty.Register(
            nameof(ShowClearButton),
            typeof(bool),
            typeof(TextBoxCustom),
            new PropertyMetadata(false, OnShowClearButtonChanged));

    public bool ShowClearButton
    {
        get => (bool)GetValue(ShowClearButtonProperty);
        set => SetValue(ShowClearButtonProperty, value);
    }

    private static void OnShowClearButtonChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBoxCustom control) control.RefreshClearButton();
    }

    /// <summary>
    /// Image du X (effacer). Défaut = le X noir intégré en base64.
    /// Mets ton propre PNG pour le remplacer. Teintée par
    /// ClearIconColor. null = pas de X du tout.
    /// </summary>
    public static readonly DependencyProperty ClearIconProperty =
        DependencyProperty.Register(
            nameof(ClearIcon),
            typeof(Media.ImageSource),
            typeof(TextBoxCustom),
            new PropertyMetadata(EmbeddedClearIcon(ClearIconBase64), OnClearIconChanged));

    public Media.ImageSource? ClearIcon
    {
        get => (Media.ImageSource?)GetValue(ClearIconProperty);
        set => SetValue(ClearIconProperty, value);
    }

    private static void OnClearIconChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBoxCustom control) control.RefreshClearIcon();
    }

    /// <summary>
    /// Couleur du X (teinte). null (défaut) = noire.
    /// </summary>
    public static readonly DependencyProperty ClearIconColorProperty =
        DependencyProperty.Register(
            nameof(ClearIconColor),
            typeof(Brush),
            typeof(TextBoxCustom),
            new PropertyMetadata(null, OnClearIconColorChanged));

    public Brush? ClearIconColor
    {
        get => (Brush?)GetValue(ClearIconColorProperty);
        set => SetValue(ClearIconColorProperty, value);
    }

    private static void OnClearIconColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBoxCustom control) control.RefreshClearIcon();
    }

    /// <summary>
    /// Couleur du X quand la souris est dessus. null (défaut) =
    /// ClearIconColor.
    /// </summary>
    public static readonly DependencyProperty ClearIconHoverColorProperty =
        DependencyProperty.Register(
            nameof(ClearIconHoverColor),
            typeof(Brush),
            typeof(TextBoxCustom),
            new PropertyMetadata(null, OnClearIconHoverColorChanged));

    public Brush? ClearIconHoverColor
    {
        get => (Brush?)GetValue(ClearIconHoverColorProperty);
        set => SetValue(ClearIconHoverColorProperty, value);
    }

    private static void OnClearIconHoverColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBoxCustom control) control.RefreshClearIcon();
    }

    /// <summary>
    /// Fond du cercle derrière le X quand la souris est dessus.
    /// null (défaut) = le voile gris par défaut (noir à 12 %).
    /// </summary>
    public static readonly DependencyProperty ClearIconHoverBackgroundProperty =
        DependencyProperty.Register(
            nameof(ClearIconHoverBackground),
            typeof(Brush),
            typeof(TextBoxCustom),
            new PropertyMetadata(null, OnClearIconHoverBackgroundChanged));

    public Brush? ClearIconHoverBackground
    {
        get => (Brush?)GetValue(ClearIconHoverBackgroundProperty);
        set => SetValue(ClearIconHoverBackgroundProperty, value);
    }

    private static void OnClearIconHoverBackgroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBoxCustom control) control.RefreshClearButtonBackground();
    }

    /// <summary>
    /// Masque de saisie (regex) : le texte doit matcher le pattern EN
    /// ENTIER (le pattern est entouré de ^(?:...)$ en interne, pas besoin
    /// de mettre les ancres). Ex. téléphone : @"\d{3}-\d{3}-\d{4}" ;
    /// code postal canadien : @"[A-Za-z]\d[A-Za-z] \d[A-Za-z]\d".
    /// null ou vide (défaut) = pas de masque, le champ accepte tout et
    /// IsValid reste vrai. Un champ vide est toujours valide (pas d'erreur
    /// avant d'avoir tapé). La saisie n'est jamais bloquée.
    /// </summary>
    public static readonly DependencyProperty InputMaskProperty =
        DependencyProperty.Register(
            nameof(InputMask),
            typeof(string),
            typeof(TextBoxCustom),
            new PropertyMetadata(null, OnInputMaskChanged));

    private static void OnInputMaskChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBoxCustom control)
        {
            control.CompileMask();
            control.ValidateText();
        }
    }

    /// <summary>
    /// Vrai quand le texte matche le masque (ou quand il n'y a pas de
    /// masque). Lecture seule : calculé à chaque changement de texte,
    /// au chargement et quand InputMask / ErrorMessage change.
    /// </summary>
    private static readonly DependencyPropertyKey IsValidPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(IsValid),
            typeof(bool),
            typeof(TextBoxCustom),
            new PropertyMetadata(true));

    public static readonly DependencyProperty IsValidProperty =
        IsValidPropertyKey.DependencyProperty;

    /// <summary>
    /// Message affiché sous le champ quand le texte est invalide.
    /// null ou vide (défaut) = "Format invalide". Si le masque lui-même
    /// est mal formé, le message affiché est "Masque invalide" (peu
    /// importe ce qui est mis ici).
    /// </summary>
    public static readonly DependencyProperty ErrorMessageProperty =
        DependencyProperty.Register(
            nameof(ErrorMessage),
            typeof(string),
            typeof(TextBoxCustom),
            new PropertyMetadata(null, OnErrorMessageChanged));

    private static void OnErrorMessageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBoxCustom control) control.ValidateText();
    }

    /// <summary>
    /// Couleur de la bordure quand le texte est invalide.
    /// null (défaut) = rouge.
    /// </summary>
    public static readonly DependencyProperty ErrorBorderBrushProperty =
        DependencyProperty.Register(
            nameof(ErrorBorderBrush),
            typeof(Brush),
            typeof(TextBoxCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Épaisseur de la bordure quand le texte est invalide (nouveau
    /// v53, P23 : comme ErrorBorderBrush, mais pour l'épaisseur).
    /// null (défaut) = BorderThickness du champ : la bordure change
    /// de couleur en erreur, pas d'épaisseur. Ex. : 3 = une bordure
    /// d'erreur bien marquée. La taille du champ ne change pas
    /// (la bordure, plus épaisse, mange sur le texte, pas sur
    /// l'extérieur du champ).
    /// </summary>
    public static readonly DependencyProperty ErrorBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(ErrorBorderThickness),
            typeof(Thickness?),
            typeof(TextBoxCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Couleur du message d'erreur sous le champ.
    /// null (défaut) = rouge.
    /// </summary>
    public static readonly DependencyProperty ErrorForegroundProperty =
        DependencyProperty.Register(
            nameof(ErrorForeground),
            typeof(Brush),
            typeof(TextBoxCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Affiche ou non le message d'erreur sous le champ. Vrai par défaut.
    /// Faux = la bordure devient quand même rouge quand c'est invalide,
    /// mais aucun message ne s'affiche.
    /// </summary>
    public static readonly DependencyProperty ShowErrorMessageProperty =
        DependencyProperty.Register(
            nameof(ShowErrorMessage),
            typeof(bool),
            typeof(TextBoxCustom),
            new PropertyMetadata(true));


    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(TextBoxCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(TextBoxCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(TextBoxCustom),
            new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

    // Badge (pastille sur un coin, comme le Neon) : les 6 DPs sont
    // declares ici, le rendu est factorise dans BadgeHelper (Common.cs).
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(TextBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(TextBoxCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(TextBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(TextBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(TextBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(TextBoxCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged));

    #endregion

    #region Propriétés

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

    public string? InputMask
    {
        get => (string?)GetValue(InputMaskProperty);
        set => SetValue(InputMaskProperty, value);
    }

    /// <summary>
    /// Lecture seule : posée en code par ValidateText (via la clé).
    /// </summary>
    public bool IsValid
    {
        get => (bool)GetValue(IsValidProperty);
    }

    public string? ErrorMessage
    {
        get => (string?)GetValue(ErrorMessageProperty);
        set => SetValue(ErrorMessageProperty, value);
    }

    public Brush? ErrorBorderBrush
    {
        get => (Brush?)GetValue(ErrorBorderBrushProperty);
        set => SetValue(ErrorBorderBrushProperty, value);
    }

    public Thickness? ErrorBorderThickness
    {
        get => (Thickness?)GetValue(ErrorBorderThicknessProperty);
        set => SetValue(ErrorBorderThicknessProperty, value);
    }

    public Brush? ErrorForeground
    {
        get => (Brush?)GetValue(ErrorForegroundProperty);
        set => SetValue(ErrorForegroundProperty, value);
    }

    public bool ShowErrorMessage
    {
        get => (bool)GetValue(ShowErrorMessageProperty);
        set => SetValue(ShowErrorMessageProperty, value);
    }

    #endregion

    #region Constructeur

    public TextBoxCustom()
    {
        // Défauts neutres posés avec SetCurrentValue (pas d'affectation
        // directe) : un Style qui définit Padding ou
        // VerticalContentAlignment reprend le dessus normalement.
        // Padding 8,2 : le texte ne touche pas les coins arrondis.
        // VerticalContentAlignment Center : le texte est centré
        // verticalement dans un champ haut (ex : 42 px, comme ton login).
        // Taille de base 200 x 32 (RA5.7, V5) : comme les autres champs
        // (PasswordBox, SearchBox...), un TextBoxCustom sans Height ne
        // faisait que ~23 px de haut et les exemples de la vitrine
        // sautaient de 26 px à 42 px d'une carte à l'autre. Posés avec
        // SetCurrentValue : un Height / Width en XAML ou un Style
        // reprend le dessus normalement.
        SetCurrentValue(MinWidthProperty, 200.0);
        SetCurrentValue(MinHeightProperty, 32.0);
        SetCurrentValue(PaddingProperty, new Thickness(8, 2, 8, 2));
        SetCurrentValue(VerticalContentAlignmentProperty, VerticalAlignment.Center);
        // Bordure par défaut (audit Bordure v58) : gris #FFABADB3,
        // épaisseur 1 (RA5.7) — les mêmes valeurs que le thème WPF
        // du TextBox fournissait déjà : aucun changement visuel,
        // mais le défaut est maintenant posé par la librairie
        // (SetCurrentValue, RA5.3) comme les autres champs
        // (SearchBox, PasswordBox...).
        SetCurrentValue(BorderBrushProperty, PinceauHelper.Gele("#FFABADB3"));
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));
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

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBoxCustom txt)
        {
            txt.RefreshNeon();
        }
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is TextBoxCustom txt)
        {
            txt.RefreshBadge();
        }
    }

    #endregion

    #region Néon (lueur sur la bordure, texte net)

    // La lueur est appliquée sur la bordure du champ ("glowBorder"),
    // PAS sur le contrôle entier : le texte reste net (sinon ClearType
    // désactivé + flou).
    private Border? _glowBorder;
    private Controls.TextBlock? _errorTextBlock;
    private Regex? _maskRegex;
    private bool _maskInvalid;
    private Controls.Button? _clearButton;
    private Controls.Border? _clearButtonBorder;
    private Controls.Image? _clearImage;
    private bool _isClearHovered;


    #region Images intégrées (base64)

    // X noir (512x512, fond transparent) — la MÊME image que le X de
    // la SearchBox, intégrée dans le .cs pour que le fichier voyage
    // seul, sans dossier d'images.
    private const string ClearIconBase64 =
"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" +
        "AAAAgM7+C00hSJwYqkBDAAAAAElFTkSuQmCC";

    // Crée une image à partir d'une chaîne base64.
    private static Media.ImageSource EmbeddedClearIcon(string base64)
    {
        byte[] bytes = System.Convert.FromBase64String(base64);
        using System.IO.MemoryStream stream = new(bytes);
        Media.Imaging.BitmapImage image = new();
        image.BeginInit();
        image.CacheOption = Media.Imaging.BitmapCacheOption.OnLoad;
        image.StreamSource = stream;
        image.EndInit();
        image.Freeze();
        return image;
    }

    // Teinte une image : tous les pixels opaques prennent la couleur
    // donnée (l'alpha est conservé). Une image non bitmap s'affiche
    // telle quelle, non teintée.
    private static Media.ImageSource? TintedClearIcon(Media.ImageSource? source, Brush? brush)
    {
        if (source == null) return null;
        if (source is not Media.Imaging.BitmapSource bitmap) return source;
        if (brush is not SolidColorBrush solid) return bitmap;
        Media.Imaging.FormatConvertedBitmap converted =
            new(bitmap, Media.PixelFormats.Bgra32, null, 0);
        int width = converted.PixelWidth;
        int height = converted.PixelHeight;
        int stride = width * 4;
        byte[] pixels = new byte[height * stride];
        converted.CopyPixels(pixels, stride, 0);
        Media.Color tint = solid.Color;
        for (int n = 0; n < pixels.Length; n += 4)
        {
            if (pixels[n + 3] > 0)
            {
                pixels[n] = tint.B;
                pixels[n + 1] = tint.G;
                pixels[n + 2] = tint.R;
            }
        }
        Media.Imaging.BitmapSource tinted = Media.Imaging.BitmapSource.Create(
            width, height, converted.DpiX, converted.DpiY,
            Media.PixelFormats.Bgra32, null, pixels, stride);
        tinted.Freeze();
        return tinted;
    }

    // Voile gris par défaut derrière le X au survol (noir à 12 %).
    private static readonly Brush DefaultClearHoverBackground =
        PinceauHelper.Gele(Color.FromArgb(0x1F, 0x00, 0x00, 0x00));

    #endregion

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (_clearButton != null)
        {
            _clearButton.Click -= ClearButton_Click;
            _clearButton.MouseEnter -= ClearButton_MouseEnter;
            _clearButton.MouseLeave -= ClearButton_MouseLeave;
        }
        TextChanged -= TextBox_TextChanged;
        if (_glowBorder != null) _glowBorder.SizeChanged -= OnFieldSizeChanged;
        SizeChanged -= OnFieldSizeChanged;
        _glowBorder = Template.FindName("glowBorder", this) as Border;
        _errorTextBlock = Template.FindName("errorText", this) as Controls.TextBlock;
        _clearButton = Template.FindName("clearButton", this) as Controls.Button;
        _clearImage = Template.FindName("clearImage", this) as Controls.Image;
        if (_clearButton != null)
        {
            _clearButton.Click += ClearButton_Click;
            _clearButton.MouseEnter += ClearButton_MouseEnter;
            _clearButton.MouseLeave += ClearButton_MouseLeave;
        }
        TextChanged += TextBox_TextChanged;
        CompileMask();
        ValidateText();
        RefreshNeon();
        AttachBadge(Template.FindName("fieldGrid", this) as Controls.Grid);
        // La pastille couvre les DEUX colonnes du champ (texte + X) :
        // sinon, alignee a droite de la colonne texte, elle sauterait
        // de la largeur du bouton quand le X apparait / disparait.
        if (_badge != null) Controls.Grid.SetColumnSpan(_badge, 2);
        RefreshClearButton();
        RefreshClearIcon();
        RefreshClearButtonBackground();
        RefreshClearButtonCornerRadius();
        // Taille responsive du X (P14, v53) : elle suit la hauteur
        // du champ (SizeChanged du contrôle + SizeChanged de la
        // bordure du champ, qui change aussi quand le message
        // d'erreur apparaît avec une Height fixée — le champ se
        // tasse alors, le X doit se tasser avec lui).
        SizeChanged -= OnFieldSizeChanged;
        SizeChanged += OnFieldSizeChanged;
        if (_glowBorder != null)
        {
            _glowBorder.SizeChanged -= OnFieldSizeChanged;
            _glowBorder.SizeChanged += OnFieldSizeChanged;
        }
        RefreshClearButtonSize();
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

    #region Largeur fixe (v58)

    /// <summary>
    /// Largeur désirée fixe (v58, harmonisation RA5.8 — même
    /// principe que PasswordRevealCustom, demande de Samuel :
    /// « même principe pour toutes les zones de texte »). Avant,
    /// le plafond MinWidth ne s'appliquait que si le conteneur
    /// donnait une largeur infinie ; avec une largeur finie
    /// (StackPanel, colonne Auto mesurée finie...), la largeur
    /// désirée suivait le texte tapé et le champ grandissait.
    /// Maintenant, quand Width est Auto, la largeur désirée est
    /// MinWidth (200 par défaut, RA5.7), quelle que soit la
    /// contrainte : le contenu ne pilote plus jamais la
    /// largeur, le texte défile dans le champ interne (PART_ContentHost, défilement natif du TextBox de base ; la barre suit HorizontalScrollBarVisibility de l'application, inchangée). En multiligne avec retour à la ligne (TextWrapping Wrap), la largeur reste fixe et c'est la hauteur qui suit les lignes. Width explicite : inchangé (le
    /// système de layout l'applique). Parent qui étire
    /// (Stretch) : inchangé (l'arrangement impose la largeur
    /// du parent, fixe elle aussi). Hauteur : inchangée.
    /// </summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        Size size = base.MeasureOverride(availableSize);
        size.Width = LargeurDesireeFixe(Width, MinWidth, size.Width);
        return size;
    }

    // Largeur désirée quand Width est Auto : MinWidth sain,
    // sinon la taille de base 200 (RA5.7). Width explicite :
    // largeur de base inchangée (le layout applique Width).
    // Même mécanisme que PasswordRevealCustom (RA5.8).
    internal static double LargeurDesireeFixe(double width, double minWidth, double largeurBase)
    {
        if (!double.IsNaN(width)) return largeurBase;
        if (double.IsNaN(minWidth) || double.IsInfinity(minWidth) || minWidth <= 0) return 200.0;
        return minWidth;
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

    #region Template

    private Controls.ControlTemplate BuildTemplate()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        // Grille racine : DEUX couches superposées.
        // - "glowBorder" : le fond + la bordure du champ (c'est elle
        //   qui porte la lueur néon).
        // - le ScrollViewer PART_ContentHost : le texte, SANS effet
        //   -> reste net et lisible. (Si l'effet était sur la bordure
        //   qui contient le texte, le ClearType serait désactivé.)
        // Grille externe : rangée 0 = le champ (Star, toute la hauteur
        // quand il n'y a pas d'erreur), rangée 1 = le message d'erreur
        // (Auto, 0 quand il est caché). Sans erreur, le champ garde
        // exactement sa hauteur actuelle ; avec erreur, le contrôle
        // grandit (si sa Height est fixée en XAML, c'est le champ qui
        // se tasse un peu pour laisser la place au message — laisse la
        // hauteur auto si tu veux que le champ garde sa taille).
        FrameworkElementFactory rootGrid = new(typeof(Controls.Grid));
        FrameworkElementFactory rowField = new(typeof(RowDefinition));
        rowField.SetValue(RowDefinition.HeightProperty, new GridLength(1, GridUnitType.Star));
        FrameworkElementFactory rowError = new(typeof(RowDefinition));
        rowError.SetValue(RowDefinition.HeightProperty, GridLength.Auto);
        rootGrid.AppendChild(rowField);
        rootGrid.AppendChild(rowError);

        FrameworkElementFactory grid = new(typeof(Controls.Grid));
        grid.Name = "fieldGrid";
        // Deux colonnes : le texte (Star) et le bouton X (Auto : la
        // colonne suit la taille responsive du bouton, voir
        // RefreshClearButtonSize). Sans ça, le X recouvrirait les
        // derniers caractères tapés.
        FrameworkElementFactory colText = new(typeof(ColumnDefinition));
        colText.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
        FrameworkElementFactory colClear = new(typeof(ColumnDefinition));
        colClear.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        grid.AppendChild(colText);
        grid.AppendChild(colClear);

        FrameworkElementFactory border = new(typeof(Controls.Border));
        border.Name = "glowBorder";
        border.SetValue(Controls.Grid.ColumnSpanProperty, 2);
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

        // PART_ContentHost : partie obligatoire de TextBoxBase.
        // C'est ce ScrollViewer qui affiche et édite le texte ;
        // sans lui (ou avec un autre nom), le champ reste vide.
        FrameworkElementFactory scroll = new(typeof(Controls.ScrollViewer));
        scroll.Name = "PART_ContentHost";
        scroll.SetValue(FrameworkElement.FocusableProperty, false);
        // Marge = le Padding du contrôle : le texte ne touche pas
        // les coins arrondis.
        scroll.SetBinding(
            FrameworkElement.MarginProperty,
            new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });


        // Texte d'aide : visible seulement quand le champ est vide
        // (trigger sur Text/Password = ""). Ne capte pas les clics :
        // on peut cliquer "à travers" pour mettre le focus dans le champ.
        // Taille = celle du texte (FontSize du contrôle), couleur =
        // WatermarkColor, toujours un peu transparente (0,6) : la couleur
        // se choisit, la transparence est fixe (pas de propriété pour ça).
        FrameworkElementFactory watermark = new(typeof(Controls.TextBlock));
        watermark.Name = "watermark";
        watermark.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        watermark.SetValue(UIElement.IsHitTestVisibleProperty, false);
        watermark.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        // Toujours un peu transparente (0,6), comme un vrai placeholder :
        // la couleur se choisit avec WatermarkColor, la transparence est fixe.
        watermark.SetValue(UIElement.OpacityProperty, 0.6);
        watermark.SetBinding(
            FrameworkElement.MarginProperty,
            new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });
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

        // Bouton X (effacer) : à droite du champ, dans la 2e colonne.
        // Taille responsive (P14, v53 — même correctif que la
        // SearchBox) : posée en code par RefreshClearButtonSize,
        // un carré de (hauteur du champ − bordure − Padding vertical
        // − 2 px d'air). À 32 px de haut (défaut) : 24 px — le cercle
        // de survol reste DANS le champ (avant, 28 px fixes dépassaient
        // de 2 px et le cercle sortait du champ). Caché par défaut
        // (RefreshClearButton l'affiche quand ShowClearButton est
        // vrai ET que le champ n'est pas vide).
        FrameworkElementFactory clearButton = new(typeof(Controls.Button));
        clearButton.Name = "clearButton";
        clearButton.SetValue(Controls.Grid.ColumnProperty, 1);
        clearButton.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Right);
        clearButton.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        clearButton.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 4, 0));
        clearButton.SetValue(Controls.Button.TemplateProperty, BuildClearButtonTemplate());
        clearButton.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        // Contenu du bouton : l'image du X (teintée en code).
        FrameworkElementFactory clearImage = new(typeof(Controls.Image));
        clearImage.Name = "clearImage";
        clearImage.SetValue(FrameworkElement.WidthProperty, 14.0);
        clearImage.SetValue(FrameworkElement.HeightProperty, 14.0);
        clearImage.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        clearImage.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        clearImage.SetValue(Controls.Image.StretchProperty, Stretch.Uniform);
        clearImage.SetValue(RenderOptions.BitmapScalingModeProperty, BitmapScalingMode.HighQuality);
        clearButton.AppendChild(clearImage);

        // Le watermark est DERRIÈRE le texte : le curseur (peint par le
        // ScrollViewer) reste visible, juste devant la première lettre.
        grid.AppendChild(border);
        grid.AppendChild(watermark);
        grid.AppendChild(scroll);
        grid.AppendChild(clearButton);

        // Message d'erreur SOUS le champ (nouveau v37). Son texte est
        // posé en code par ValidateText ; sa couleur est ErrorForeground
        // (sinon rouge) ; il n'apparaît que si le texte est invalide ET
        // que ShowErrorMessage est vrai (voir le MultiTrigger plus bas).
        // Caché par défaut (Collapsed) : la rangée 1 vaut 0, le champ
        // garde sa hauteur. Il ne capte pas les clics.
        FrameworkElementFactory errorText = new(typeof(Controls.TextBlock));
        errorText.Name = "errorText";
        errorText.SetValue(Controls.Grid.RowProperty, 1);
        errorText.SetValue(FrameworkElement.MarginProperty, new Thickness(8, 2, 8, 0));
        errorText.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        errorText.SetValue(UIElement.IsHitTestVisibleProperty, false);
        errorText.SetValue(Controls.TextBlock.TextWrappingProperty, TextWrapping.Wrap);
        errorText.SetBinding(
            Controls.TextBlock.FontSizeProperty,
            new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });
        MultiBinding errorForegroundBinding = new() { Converter = new FirstNonNullBrushConverter() };
        errorForegroundBinding.Bindings.Add(new WPF.Data.Binding(nameof(ErrorForeground)) { RelativeSource = templatedParent });
        errorForegroundBinding.Bindings.Add(new WPF.Data.Binding { Source = Media.Brushes.Red });
        errorText.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            errorForegroundBinding);

        rootGrid.AppendChild(grid);
        rootGrid.AppendChild(errorText);

        Controls.ControlTemplate template = new(typeof(TextBoxCustom));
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

        // Champ invalide : bordure rouge (ErrorBorderBrush, sinon rouge)
        // et épaisse si ErrorBorderThickness est posée (sinon
        // BorderThickness du champ, v53). Placé APRÈS le trigger focus :
        // quand les deux sont actifs, c'est le rouge qui gagne (le
        // dernier trigger l'emporte sur la même propriété). Quand le
        // texte redevient valide, le trigger se désactive et le focus
        // reprend le dessus normalement.
        Trigger invalidTrigger = new()
        {
            Property = IsValidProperty,
            Value = false
        };
        MultiBinding errorBorderBinding = new() { Converter = new FirstNonNullBrushConverter() };
        errorBorderBinding.Bindings.Add(new WPF.Data.Binding(nameof(ErrorBorderBrush)) { RelativeSource = templatedParent });
        errorBorderBinding.Bindings.Add(new WPF.Data.Binding { Source = Media.Brushes.Red });
        invalidTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BorderBrushProperty,
            TargetName = "glowBorder",
            Value = errorBorderBinding
        });
        MultiBinding errorBorderThicknessBinding = new() { Converter = new FirstNonNullThicknessConverter() };
        errorBorderThicknessBinding.Bindings.Add(new WPF.Data.Binding(nameof(ErrorBorderThickness)) { RelativeSource = templatedParent });
        errorBorderThicknessBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });
        invalidTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BorderThicknessProperty,
            TargetName = "glowBorder",
            Value = errorBorderThicknessBinding
        });
        template.Triggers.Add(invalidTrigger);

        // Message d'erreur sous le champ : seulement si le texte est
        // invalide ET que ShowErrorMessage est vrai. (La bordure rouge,
        // elle, s'affiche même si ShowErrorMessage est faux.)
        MultiTrigger errorTrigger = new();
        errorTrigger.Conditions.Add(new Condition { Property = IsValidProperty, Value = false });
        errorTrigger.Conditions.Add(new Condition { Property = ShowErrorMessageProperty, Value = true });
        errorTrigger.Setters.Add(new Setter
        {
            Property = UIElement.VisibilityProperty,
            TargetName = "errorText",
            Value = Visibility.Visible
        });
        template.Triggers.Add(errorTrigger);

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

    // Template du bouton X : une bordure (le fond de survol, posé en
    // code) + le contenu (l'image du X). Le CornerRadius suit celui
    // du champ (RefreshClearButtonCornerRadius), pas un cercle fixe.
    private static Controls.ControlTemplate BuildClearButtonTemplate()
    {
        FrameworkElementFactory border = new(typeof(Controls.Border));
        border.Name = "clearButtonBorder";
        border.SetValue(Controls.Border.BackgroundProperty, Media.Brushes.Transparent);
        border.SetValue(Controls.Border.CornerRadiusProperty, new CornerRadius(1000));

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
        Controls.ControlTemplate template = new(typeof(Controls.Button));
        template.VisualTree = border;
        return template;
    }

    // Visibilité du X : seulement si ShowClearButton est vrai ET que
    // le champ n'est pas vide.
    private void RefreshClearButton()
    {
        if (_clearButton == null) return;
        _clearButton.Visibility = ShowClearButton && !string.IsNullOrEmpty(Text)
            ? Visibility.Visible : Visibility.Collapsed;
    }

    // Couleur du X (teinte). Au survol, ClearIconHoverColor gagne.
    private void RefreshClearIcon()
    {
        if (_clearImage == null) return;
        Brush? couleur = _isClearHovered && ClearIconHoverColor != null ? ClearIconHoverColor : ClearIconColor;
        _clearImage.Source = TintedClearIcon(ClearIcon, couleur);
        _clearImage.Visibility = ClearIcon == null ? Visibility.Collapsed : Visibility.Visible;
    }

    // Fond derrière le X au survol (voile gris par défaut).
    private void RefreshClearButtonBackground()
    {
        RefreshClearButtonCornerRadius();
        if (_clearButtonBorder == null) return;
        _clearButtonBorder.Background = _isClearHovered
            ? (ClearIconHoverBackground ?? DefaultClearHoverBackground)
            : Media.Brushes.Transparent;
    }

    // Le survol suit les coins arrondis du champ.
    private void RefreshClearButtonCornerRadius()
    {
        EnsureClearButtonBorder();
        if (_clearButtonBorder != null)
            _clearButtonBorder.CornerRadius = CornerRadius;
    }

    // Taille du bouton X, responsive (P14, v53 — même correctif que
    // RefreshIconButtonSizes de SearchBoxCustom) : un carré de
    // (hauteur du champ − bordure − Padding vertical − 2 px d'air).
    // À 32 px de haut (défaut) : 24 px — le cercle de survol reste
    // DANS le champ (avant, 28 px fixes dépassaient de 2 px et le
    // cercle sortait du champ). La hauteur est celle de la bordure
    // du champ (glowBorder), pas celle du contrôle : le contrôle
    // grandit aussi quand le message d'erreur apparaît (rangée 1),
    // et le X ne doit pas grandir avec lui. Sur un champ plus haut,
    // le bouton grandit avec lui ; l'icône dedans (14 px) reste
    // fixe et centrée. Appelé au chargement et à chaque
    // redimensionnement (SizeChanged du contrôle et de glowBorder).
    private void RefreshClearButtonSize()
    {
        if (_clearButton == null) return;
        double hauteur = _glowBorder is { ActualHeight: > 0 }
            ? _glowBorder.ActualHeight
            : (ActualHeight > 0 ? ActualHeight : 32.0);
        double reserve = BorderThickness.Top + BorderThickness.Bottom
            + Padding.Top + Padding.Bottom + 2.0;
        double taille = Math.Max(0, hauteur - reserve);
        _clearButton.Width = taille;
        _clearButton.Height = taille;
    }

    private void OnFieldSizeChanged(object sender, SizeChangedEventArgs e)
    {
        RefreshClearButtonSize();
    }

    // La bordure du bouton n'existe que quand son template est appliqué
    // (après OnApplyTemplate) : on la cherche paresseusement.
    private void EnsureClearButtonBorder()
    {
        _clearButtonBorder ??= _clearButton?.Template?.FindName("clearButtonBorder", _clearButton) as Controls.Border;
    }

    // Clic sur le X : on efface le texte et on remet le focus.
    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        // SetCurrentValue : le X met à jour la source du Binding
        // TwoWay sur Text au lieu de le détruire (RA2.5).
        SetCurrentValue(TextProperty, string.Empty);
        Focus();
    }

    private void ClearButton_MouseEnter(object sender, WPF.Input.MouseEventArgs e)
    {
        _isClearHovered = true;
        RefreshClearIcon();
        RefreshClearButtonBackground();
    }

    private void ClearButton_MouseLeave(object sender, WPF.Input.MouseEventArgs e)
    {
        _isClearHovered = false;
        RefreshClearIcon();
        RefreshClearButtonBackground();
    }

    // Le texte a changé (tapé, collé, effacé) : le X apparaît/disparaît.
    private void TextBox_TextChanged(object sender, Controls.TextChangedEventArgs e)
    {
        RefreshClearButton();
        ValidateText();
    }

    // Compile le masque une fois (au lieu de le recompiler à chaque
    // frappe). Le pattern est entouré de \A(?:...)\z : il doit matcher
    // le texte EN ENTIER, pas juste un bout — ancrage strict (v57,
    // C9) : le $ de .NET matcherait avant un \n final ("123\n"
    // passerait [0-9]+), \z exige la vraie fin. Timeout de 100 ms
    // (v57, C1) : un masque catastrophique ((a+)+$...) ne gèle plus
    // le thread UI ; au timeout, ValidateText traite le texte comme
    // invalide. Un pattern mal formé ne plante pas : _maskInvalid
    // est vrai, et ValidateText met IsValid à faux avec le message
    // "Masque invalide".
    private void CompileMask()
    {
        _maskInvalid = false;
        _maskRegex = null;
        if (string.IsNullOrEmpty(InputMask)) return;
        try
        {
            _maskRegex = new Regex("\\A(?:" + InputMask + ")\\z", RegexOptions.None, TimeSpan.FromMilliseconds(100));
        }
        catch (ArgumentException)
        {
            _maskInvalid = true;
        }
    }

    // Recalcule IsValid + le message d'erreur. Appelé à chaque
    // TextChanged, au chargement (OnApplyTemplate, RA6.2) et quand
    // InputMask / ErrorMessage change. Ne touche à _errorTextBlock que
    // s'il existe déjà (null guard, RA6.1/6.4 : le callback d'InputMask
    // peut arriver avant que le template soit appliqué).
    // Règles : pas de masque = valide ; champ vide = valide (pas d'erreur
    // avant d'avoir tapé) ; masque mal formé = invalide ("Masque
    // invalide") ; sinon le message est ErrorMessage, ou "Format
    // invalide" si ErrorMessage est null/vide.
    private void ValidateText()
    {
        bool valid;
        string message;
        if (_maskInvalid)
        {
            valid = false;
            message = "Masque invalide";
        }
        else if (_maskRegex == null)
        {
            valid = true;
            message = string.Empty;
        }
        else if (string.IsNullOrEmpty(Text))
        {
            valid = true;
            message = string.Empty;
        }
        else
        {
            // Timeout regex (v57, C1) : un masque catastrophique qui
            // dépasse 100 ms lève RegexMatchTimeoutException — le
            // texte est alors invalide, sans gel ni crash (même
            // esprit que le masque mal formé).
            bool matches;
            try
            {
                matches = _maskRegex.IsMatch(Text);
            }
            catch (RegexMatchTimeoutException)
            {
                matches = false;
            }
            if (matches)
            {
                valid = true;
                message = string.Empty;
            }
            else
            {
                valid = false;
                message = string.IsNullOrEmpty(ErrorMessage) ? "Format invalide" : ErrorMessage;
            }
        }
        SetValue(IsValidPropertyKey, valid);
        if (_errorTextBlock != null) _errorTextBlock.Text = message;
    }

    // Convertisseur multi-valeurs (nouveau v53, P23) : renvoie la
    // première valeur Thickness non nulle (ErrorBorderThickness, sinon
    // BorderThickness du champ). Même pattern que
    // FirstNonNullCornerRadiusConverter dans SearchBoxCustom.cs.
    private sealed class FirstNonNullThicknessConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            foreach (object v in values)
            {
                if (v is Thickness epaisseur) return epaisseur;
            }
            return DependencyProperty.UnsetValue;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    #endregion
}
