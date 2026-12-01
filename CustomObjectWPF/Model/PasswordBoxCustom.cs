// CustomObjectWPF — PasswordBoxCustom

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
/// PasswordBox classique avec coins arrondis (CornerRadius) et bordure
/// qui change au focus (FocusedBorderBrush).
/// NOTE : PasswordBox est une classe SCELLÉE en WPF — on ne peut pas
/// en hériter (erreur CS0509 : "cannot derive from sealed type").
/// Ce contrôle est donc un wrapper : il hérite de Control et contient
/// un vrai PasswordBox dans son template.
/// Bonus par rapport au PasswordBox classique : Password est exposé
/// comme DependencyProperty, donc BINDABLE en XAML et lié en TwoWay
/// par défaut (v56) : la frappe met à jour la source du Binding
/// (le PasswordBox d'origine ne le permet pas, par sécurité).
/// PasswordChar et MaxLength
/// sont relayés au champ interne.
/// </summary>
public class PasswordBoxCustom : Control
{
    #region Dependency Properties

    /// <summary>
    /// Le mot de passe. Bindable (contrairement au PasswordBox
    /// d'origine) et lié en TwoWay par défaut (nouveau v56) :
    /// Password="{Binding MotDePasse}" met à jour la source à chaque
    /// frappe, sans avoir à écrire Mode=TwoWay. Synchronisé dans les
    /// deux sens avec le champ interne (la frappe pose la valeur
    /// avec SetCurrentValue, donc le Binding survit).
    /// </summary>
    public static readonly DependencyProperty PasswordProperty =
        DependencyProperty.Register(
            nameof(Password),
            typeof(string),
            typeof(PasswordBoxCustom),
            new FrameworkPropertyMetadata(string.Empty,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnPasswordChanged));

    /// <summary>
    /// Coins arrondis du champ. 0 = rectangle vif.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(new CornerRadius(10)));

    /// <summary>
    /// Couleur de la bordure quand le champ a le focus (clavier).
    /// null (défaut) = garde BorderBrush.
    /// </summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty =
        DependencyProperty.Register(
            nameof(FocusedBorderBrush),
            typeof(Brush),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Texte d'aide affiché quand le champ est vide (ex. "Mot de passe").
    /// Vide (défaut) = pas de texte d'aide.
    /// </summary>
    public static readonly DependencyProperty WatermarkProperty =
        DependencyProperty.Register(
            nameof(Watermark),
            typeof(string),
            typeof(PasswordBoxCustom),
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
            typeof(PasswordBoxCustom),
            new PropertyMetadata(new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FF808080"))));

    /// <summary>
    /// Caractère affiché à la place de chaque lettre. Défaut : • (rond plein).
    /// </summary>
    public static readonly DependencyProperty PasswordCharProperty =
        DependencyProperty.Register(
            nameof(PasswordChar),
            typeof(char),
            typeof(PasswordBoxCustom),
            new PropertyMetadata('●'));

    /// <summary>
    /// Longueur max du mot de passe (0 = illimitée).
    /// </summary>
    public static readonly DependencyProperty MaxLengthProperty =
        DependencyProperty.Register(
            nameof(MaxLength),
            typeof(int),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(0));

    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

    // Badge (pastille sur un coin, comme le Neon) : les 6 DPs sont
    // declares ici, le rendu est factorise dans BadgeHelper (Common.cs).
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged));

    #endregion

    #region Événement PasswordChanged

    /// <summary>
    /// Se déclenche quand Password change (frappe, code ou
    /// Binding), comme le PasswordBox de WPF. Le mot de passe
    /// lui-même se lit dans la propriété Password (nouveau v54).
    /// En XAML : PasswordChanged="MonMotDePasse_PasswordChanged".
    /// En code : monMotDePasse.PasswordChanged += (s, e) => { string n = monMotDePasse.Password; };
    /// </summary>
    public static readonly RoutedEvent PasswordChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(PasswordChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedEventHandler),
            typeof(PasswordBoxCustom));

    public event RoutedEventHandler PasswordChanged
    {
        add => AddHandler(PasswordChangedEvent, value);
        remove => RemoveHandler(PasswordChangedEvent, value);
    }

    #endregion

    #region Propriétés

    public string Password
    {
        get => (string)GetValue(PasswordProperty);
        set => SetValue(PasswordProperty, value);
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

    public char PasswordChar
    {
        get => (char)GetValue(PasswordCharProperty);
        set => SetValue(PasswordCharProperty, value);
    }

    public int MaxLength
    {
        get => (int)GetValue(MaxLengthProperty);
        set => SetValue(MaxLengthProperty, value);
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

    private Controls.PasswordBox? _innerPwd;

    // Bordure du champ, pour la lueur néon (voir RefreshNeon).
    private Border? _glowBorder;

    // Garde anti-boucle : quand on copie la valeur dans le champ interne,
    // PasswordChanged se redéclenche — sans ce flag, ça se recopierait
    // en boucle (voir PasswordRevealCustom).
    private bool _isSyncing;

    #endregion

    #region Constructeur

    public PasswordBoxCustom()
    {
        // Le champ interne est l'arrêt Tab (pas le wrapper) : une
        // seule tabulation pour entrer dans le champ, comme un
        // PasswordBox normal. (Affectation directe : c'est du
        // comportement, pas une valeur qu'un Style devrait poser.)
        Focusable = false;

        // Taille de base + bordure + fond comme le PasswordBox d'origine :
        // sans ça, le contrôle apparaît minuscule, sans bordure et sans
        // fond (Control n'a pas de BorderBrush/BorderThickness/Background
        // par défaut). Posés avec SetCurrentValue : un Style ou une valeur
        // en XAML reprend le dessus normalement.
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        SetCurrentValue(BorderBrushProperty, new SolidColorBrush(
            (Color)ColorConverter.ConvertFromString("#FFABADB3")));
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));
        SetCurrentValue(MinWidthProperty, 200.0);
        SetCurrentValue(MinHeightProperty, 32.0);

        // Mêmes défauts neutres que TextBoxCustom (voir son constructeur).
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

    private static void OnPasswordChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PasswordBoxCustom c)
        {
            c.SyncPasswordToInner();
            c.ValidateCustomRegex();
            if (!SilentUpdate.IsSilent) c.RaiseEvent(new RoutedEventArgs(PasswordChangedEvent, c));
        }
    }


    // Regex personnalisé (nouveau v46) : ta propre règle pour le
    // mot de passe, vérifiée à chaque frappe. Le pattern est entouré
    // de ^(?:...)$ en interne : il doit matcher le mot de passe EN
    // ENTIER, pas juste un bout (comme InputMask sur TextBoxCustom).
    // null ou vide (défaut) = pas de règle custom, IsValid reste vrai.
    // Un mot de passe vide est toujours valide. La saisie n'est jamais
    // bloquée.
    public static readonly DependencyProperty CustomRegexProperty =
        DependencyProperty.Register(
            nameof(CustomRegex),
            typeof(string),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(null, OnCustomRegexChanged));

    public string? CustomRegex
    {
        get => (string?)GetValue(CustomRegexProperty);
        set => SetValue(CustomRegexProperty, value);
    }

    private static void OnCustomRegexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PasswordBoxCustom c)
        {
            c.CompileCustomRegex();
            c.ValidateCustomRegex();
        }
    }

    // Vrai quand le mot de passe matche CustomRegex (ou quand il n'y
    // a pas de regex custom). Lecture seule : calculé à chaque frappe
    // et quand CustomRegex change. Faux aussi quand le regex lui-même
    // est mal formé (voir IsRegexValid / RegexError).
    private static readonly DependencyPropertyKey IsValidPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(IsValid),
            typeof(bool),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(true));

    public static readonly DependencyProperty IsValidProperty =
        IsValidPropertyKey.DependencyProperty;

    public bool IsValid
    {
        get => (bool)GetValue(IsValidProperty);
        private set => SetValue(IsValidPropertyKey, value);
    }

    // Validateur de regex (nouveau v46) : vrai quand CustomRegex est
    // un pattern valide (ou quand il n'y en a pas). Faux quand le
    // pattern est mal formé — dans ce cas le contrôle NE L'EXÉCUTE
    // PAS, IsValid devient faux, et RegexError dit pourquoi.
    // Ça te le dit juste en posant le regex, pas besoin d'essayer.
    private static readonly DependencyPropertyKey IsRegexValidPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(IsRegexValid),
            typeof(bool),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(true));

    public static readonly DependencyProperty IsRegexValidProperty =
        IsRegexValidPropertyKey.DependencyProperty;

    public bool IsRegexValid
    {
        get => (bool)GetValue(IsRegexValidProperty);
        private set => SetValue(IsRegexValidPropertyKey, value);
    }

    // Message d'erreur du regex quand il est mal formé (null quand
    // il est valide). Lecture seule. Ex. : "Quantifier {x,y} following
    // nothing" pour un pattern comme "{3}".
    private static readonly DependencyPropertyKey RegexErrorPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(RegexError),
            typeof(string),
            typeof(PasswordBoxCustom),
            new PropertyMetadata(null));

    public static readonly DependencyProperty RegexErrorProperty =
        RegexErrorPropertyKey.DependencyProperty;

    public string? RegexError
    {
        get => (string?)GetValue(RegexErrorProperty);
        private set => SetValue(RegexErrorPropertyKey, value);
    }

    private Regex? _customRegex;
    private bool _customRegexInvalid;
    private string? _customRegexError;

    // Compile le regex custom une fois (au lieu de le recompiler à
    // chaque frappe). Le pattern est entouré de \A(?:...)\z : il doit
    // matcher le mot de passe EN ENTIER — ancrage strict (v57, C9) :
    // le $ de .NET matcherait avant un \n final, \z exige la vraie
    // fin. Timeout de 100 ms (v57, C2) : un regex catastrophique
    // ((x+x+)+y...) ne gèle plus le thread UI ; au timeout,
    // ValidateCustomRegex traite le mot de passe comme invalide. Un
    // pattern mal formé ne plante pas : _customRegexInvalid est vrai,
    // le message est gardé dans _customRegexError, et
    // ValidateCustomRegex met IsValid à faux avec IsRegexValid à
    // faux — le regex n'est jamais exécuté.
    private void CompileCustomRegex()
    {
        _customRegexInvalid = false;
        _customRegex = null;
        _customRegexError = null;
        if (string.IsNullOrEmpty(CustomRegex)) return;
        try
        {
            _customRegex = new Regex("\\A(?:" + CustomRegex + ")\\z", RegexOptions.None, TimeSpan.FromMilliseconds(100));
        }
        catch (ArgumentException ex)
        {
            _customRegexInvalid = true;
            _customRegexError = ex.Message;
        }
    }

    // Recalcule IsValid + IsRegexValid + RegexError. Appelé à chaque
    // changement de mot de passe et quand CustomRegex change.
    // Règles : regex mal formé = IsValid faux, IsRegexValid faux,
    // RegexError = message ; pas de regex = valide ; mot de passe
    // vide = valide ; sinon IsValid = le mot de passe matche le regex.
    private void ValidateCustomRegex()
    {
        if (_customRegexInvalid)
        {
            IsValid = false;
            IsRegexValid = false;
            RegexError = _customRegexError;
        }
        else if (_customRegex == null)
        {
            IsValid = true;
            IsRegexValid = true;
            RegexError = null;
        }
        else if (string.IsNullOrEmpty(Password))
        {
            IsValid = true;
            IsRegexValid = true;
            RegexError = null;
        }
        else
        {
            // Timeout regex (v57, C2) : un regex catastrophique qui
            // dépasse 100 ms lève RegexMatchTimeoutException — le mot
            // de passe est alors invalide, sans gel ni crash. Le regex
            // reste « valide » (IsRegexValid vrai) : il est bien formé,
            // il n'a juste pas fini à temps.
            bool matches;
            try
            {
                matches = _customRegex.IsMatch(Password);
            }
            catch (RegexMatchTimeoutException)
            {
                matches = false;
            }
            if (matches)
            {
                IsValid = true;
                IsRegexValid = true;
                RegexError = null;
            }
            else
            {
                IsValid = false;
                IsRegexValid = true;
                RegexError = null;
            }
        }
    }

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PasswordBoxCustom pwd)
        {
            pwd.RefreshNeon();
        }
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is PasswordBoxCustom pwd)
        {
            pwd.RefreshBadge();
        }
    }

    #endregion

    #region Synchronisation

    /// <summary>
    /// Copie Password dans le champ interne (si différent).
    /// Appelé quand Password change en code et au chargement du template.
    /// </summary>
    private void SyncPasswordToInner()
    {
        if (_isSyncing) return;
        _isSyncing = true;
        try
        {
            string pwd = Password ?? string.Empty;
            if (_innerPwd != null && _innerPwd.Password != pwd)
            {
                _innerPwd.Password = pwd;
            }
        }
        finally
        {
            _isSyncing = false;
        }
    }

    private void InnerPwd_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (_isSyncing) return;
        if (_innerPwd == null) return;
        _isSyncing = true;
        try
        {
            // SetCurrentValue : la frappe met à jour la source du
            // Binding TwoWay sur Password au lieu de le détruire.
            SetCurrentValue(PasswordProperty, _innerPwd.Password);
        }
        finally
        {
            _isSyncing = false;
        }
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

    #region Template

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // On se désabonne d'abord (sécurité si le template est réappliqué).
        if (_innerPwd != null) _innerPwd.PasswordChanged -= InnerPwd_PasswordChanged;

        _innerPwd = Template.FindName("innerPwd", this) as Controls.PasswordBox;
        _glowBorder = Template.FindName("glowBorder", this) as Border;

        if (_innerPwd != null) _innerPwd.PasswordChanged += InnerPwd_PasswordChanged;

        // État initial : la valeur posée en XAML/code avant le
        // chargement doit remplir le champ interne.
        SyncPasswordToInner();
        RefreshNeon();
        AttachBadge(Template.FindName("fieldGrid", this) as Controls.Grid);
    }

    /// <summary>
    /// Largeur désirée : si le conteneur ne donne pas de largeur
    /// (Canvas, colonne Auto, StackPanel...), la largeur désirée
    /// serait celle du mot de passe et le champ grandirait à chaque
    /// lettre tapée. On plafonne à MinWidth (200 par défaut) : le
    /// champ garde sa taille et le texte défile dedans, comme un
    /// PasswordBox classique dans une grille.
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

    private Controls.ControlTemplate BuildTemplate()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        // Bordure externe : c'est elle qui porte Background,
        // BorderBrush, BorderThickness et CornerRadius. Le champ
        // interne est transparent et sans bordure.
        // Grille racine : "glowBorder" (fond + bordure, porte la
        // lueur néon) derrière le champ interne (texte net).
        FrameworkElementFactory grid = new(typeof(Controls.Grid));
        grid.Name = "fieldGrid";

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


        FrameworkElementFactory innerPwd = new(typeof(Controls.PasswordBox));
        innerPwd.Name = "innerPwd";
        innerPwd.SetValue(Controls.Control.BackgroundProperty, Media.Brushes.Transparent);
        innerPwd.SetValue(Controls.Control.BorderThicknessProperty, new Thickness(0));
        innerPwd.SetBinding(
            Controls.Control.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        innerPwd.SetBinding(
            Controls.Control.FontFamilyProperty,
            new WPF.Data.Binding(nameof(FontFamily)) { RelativeSource = templatedParent });
        innerPwd.SetBinding(
            Controls.Control.FontSizeProperty,
            new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });
        innerPwd.SetBinding(
            Controls.Control.FontStyleProperty,
            new WPF.Data.Binding(nameof(FontStyle)) { RelativeSource = templatedParent });
        innerPwd.SetBinding(
            Controls.Control.FontWeightProperty,
            new WPF.Data.Binding(nameof(FontWeight)) { RelativeSource = templatedParent });
        innerPwd.SetBinding(
            Controls.Control.FontStretchProperty,
            new WPF.Data.Binding(nameof(FontStretch)) { RelativeSource = templatedParent });
        // Marge = le Padding du contrôle (le texte ne touche pas les
        // coins) ; Padding interne à 0 pour ne pas le compter 2 fois.
        innerPwd.SetBinding(
            FrameworkElement.MarginProperty,
            new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });
        innerPwd.SetValue(Controls.Control.PaddingProperty, new Thickness(0));
        innerPwd.SetBinding(
            Controls.Control.VerticalContentAlignmentProperty,
            new WPF.Data.Binding(nameof(VerticalContentAlignment)) { RelativeSource = templatedParent });
        innerPwd.SetBinding(
            Controls.Control.HorizontalContentAlignmentProperty,
            new WPF.Data.Binding(nameof(HorizontalContentAlignment)) { RelativeSource = templatedParent });
        innerPwd.SetBinding(
            Controls.PasswordBox.PasswordCharProperty,
            new WPF.Data.Binding(nameof(PasswordChar)) { RelativeSource = templatedParent });
        innerPwd.SetBinding(
            Controls.PasswordBox.MaxLengthProperty,
            new WPF.Data.Binding(nameof(MaxLength)) { RelativeSource = templatedParent });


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
        // Aligné avec le curseur : le champ interne a Margin = Padding
        // et Padding = 0, donc son texte est à 1x Padding. Le watermark
        // a la même marge (Margin = Padding) et pas de Padding : il
        // commence exactement au même endroit. (Le Padding.Left ajouté
        // en v16 le poussait à 2x Padding, trop à droite — retiré.)

        // Le watermark est DERRIÈRE le champ : les points du mot de passe
        // et le curseur peignent par-dessus, toujours visibles.
        grid.AppendChild(border);
        grid.AppendChild(watermark);
        grid.AppendChild(innerPwd);

        Controls.ControlTemplate template = new(typeof(PasswordBoxCustom));
        template.VisualTree = grid;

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

        // Champ vide : le texte d'aide apparaît.
        Trigger emptyTrigger = new()
        {
            Property = PasswordProperty,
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
