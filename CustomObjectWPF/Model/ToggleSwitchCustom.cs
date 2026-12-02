// CustomObjectWPF — ToggleSwitchCustom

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
/// Interrupteur on/off style mobile.
/// Hérite de CheckBox : IsChecked, Checked/Unchecked, bindings TwoWay
/// et clavier (Espace) fonctionnent sans aucun code supplémentaire.
/// InvertOnOff (v53, sémantique revue v58) retourne l'affichage
/// comme une rotation de 180 degrés sans changer IsChecked : le
/// libellé passe à gauche de la piste et le côté ON de la pastille
/// devient la gauche, sans texte à l'envers (les couleurs et les
/// contenus restent liés à l'état réel).
/// </summary>
public class ToggleSwitchCustom : Controls.CheckBox
{
    #region Dependency Properties

    /// <summary>
    /// Couleur de la piste quand l'interrupteur est ON.
    /// </summary>
    public static readonly DependencyProperty OnBrushProperty =
        DependencyProperty.Register(
            nameof(OnBrush),
            typeof(Brush),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF")), OnVisualChanged));

    /// <summary>
    /// Couleur de la piste quand l'interrupteur est OFF.
    /// </summary>
    public static readonly DependencyProperty OffBrushProperty =
        DependencyProperty.Register(
            nameof(OffBrush),
            typeof(Brush),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF555555")), OnVisualChanged));

    /// <summary>
    /// Couleur de la pastille mobile.
    /// </summary>
    public static readonly DependencyProperty ThumbBrushProperty =
        DependencyProperty.Register(
            nameof(ThumbBrush),
            typeof(Brush),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(Media.Brushes.White, OnVisualChanged));

    /// <summary>
    /// Image de la piste quand l'interrupteur est ON (ex. : ciel de
    /// nuit). null (défaut) = la couleur OnBrush. Une image remplace
    /// la couleur pour cet état (découpée par la forme pilule).
    /// </summary>
    public static readonly DependencyProperty OnTrackImageProperty =
        DependencyProperty.Register(
            nameof(OnTrackImage),
            typeof(Media.ImageSource),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(null, OnVisualChanged));

    public Media.ImageSource? OnTrackImage
    {
        get => (Media.ImageSource?)GetValue(OnTrackImageProperty);
        set => SetValue(OnTrackImageProperty, value);
    }

    /// <summary>
    /// Image de la piste quand l'interrupteur est OFF (ex. : ciel de
    /// jour). null (défaut) = la couleur OffBrush.
    /// </summary>
    public static readonly DependencyProperty OffTrackImageProperty =
        DependencyProperty.Register(
            nameof(OffTrackImage),
            typeof(Media.ImageSource),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(null, OnVisualChanged));

    public Media.ImageSource? OffTrackImage
    {
        get => (Media.ImageSource?)GetValue(OffTrackImageProperty);
        set => SetValue(OffTrackImageProperty, value);
    }

    /// <summary>
    /// Image de la pastille quand l'interrupteur est ON (ex. : lune).
    /// null (défaut) = la couleur ThumbBrush. Une image remplace la
    /// couleur pour cet état (découpée en cercle par la pastille).
    /// </summary>
    public static readonly DependencyProperty OnThumbImageProperty =
        DependencyProperty.Register(
            nameof(OnThumbImage),
            typeof(Media.ImageSource),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(null, OnVisualChanged));

    public Media.ImageSource? OnThumbImage
    {
        get => (Media.ImageSource?)GetValue(OnThumbImageProperty);
        set => SetValue(OnThumbImageProperty, value);
    }

    /// <summary>
    /// Image de la pastille quand l'interrupteur est OFF (ex. : soleil).
    /// null (défaut) = la couleur ThumbBrush.
    /// </summary>
    public static readonly DependencyProperty OffThumbImageProperty =
        DependencyProperty.Register(
            nameof(OffThumbImage),
            typeof(Media.ImageSource),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(null, OnVisualChanged));

    public Media.ImageSource? OffThumbImage
    {
        get => (Media.ImageSource?)GetValue(OffThumbImageProperty);
        set => SetValue(OffThumbImageProperty, value);
    }

    private static void OnVisualChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ToggleSwitchCustom control) control.RefreshTrackAndThumb();
    }

    /// <summary>
    /// Texte affiché à droite de l'interrupteur quand il est ON (ex. :
    /// "Oui", "Activé"). null (défaut) = pas de texte : c'est Content
    /// qui s'affiche (comportement actuel).
    /// </summary>
    public static readonly DependencyProperty OnContentProperty =
        DependencyProperty.Register(
            nameof(OnContent),
            typeof(object),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(null, OnContentChanged));

    public object? OnContent
    {
        get => GetValue(OnContentProperty);
        set => SetValue(OnContentProperty, value);
    }

    /// <summary>
    /// Texte affiché à droite de l'interrupteur quand il est OFF (ex. :
    /// "Non", "Désactivé"). null (défaut) = pas de texte : c'est Content
    /// qui s'affiche.
    /// </summary>
    public static readonly DependencyProperty OffContentProperty =
        DependencyProperty.Register(
            nameof(OffContent),
            typeof(object),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(null, OnContentChanged));

    public object? OffContent
    {
        get => GetValue(OffContentProperty);
        set => SetValue(OffContentProperty, value);
    }

    /// <summary>
    /// Retourne l'affichage comme une rotation de 180 degrés, sans
    /// changer IsChecked (v58). Faux par défaut (libellé à droite,
    /// pastille à droite quand c'est ON).
    /// </summary>
    public bool InvertOnOff
    {
        get => (bool)GetValue(InvertOnOffProperty);
        set => SetValue(InvertOnOffProperty, value);
    }

    private static void OnContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ToggleSwitchCustom control) control.RefreshContent();
    }

    /// <summary>
    /// Retourne l'affichage comme une rotation de 180 degrés (v53,
    /// rapport v52 ; sémantique revue en v58, rapport v57 : Samuel
    /// voulait « l'équivalent d'une rotation de 180 deg
    /// (visuellement) »). Vrai : le libellé passe à GAUCHE de la
    /// piste, le côté ON de la pastille devient la GAUCHE (coché =
    /// pastille à gauche), et le badge inline suit le libellé de
    /// l'autre côté. Le texte reste à l'endroit (aucune rotation
    /// du texte : ce sont les positions qui échangent, pas les
    /// rôles). Les couleurs, les images et les contenus restent
    /// liés à l'état RÉEL : coché = OnBrush / OnTrackImage /
    /// OnThumbImage / OnContent, décoché = OffBrush /
    /// OffTrackImage / OffThumbImage / OffContent — une rotation
    /// ne change pas ce que ON veut dire, seulement de quel bord
    /// il se montre. IsChecked ne change pas et aucun événement
    /// Checked/Unchecked n'est levé. Faux par défaut (affichage
    /// normal : piste à gauche, libellé à droite, pastille à
    /// droite quand c'est ON).
    /// CHANGEMENT DE COMPORTEMENT (v58) : avant, InvertOnOff
    /// échangeait les rôles (coché avait l'air éteint : piste
    /// OffBrush et OffContent). Depuis la v58, coché garde son
    /// air ON, montré de l'autre bord.
    /// </summary>
    public static readonly DependencyProperty InvertOnOffProperty =
        DependencyProperty.Register(
            nameof(InvertOnOff),
            typeof(bool),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(false, OnInvertOnOffChanged));

    private static void OnInvertOnOffChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ToggleSwitchCustom control)
        {
            control.RefreshInvertLayout();
            control.RefreshTrackAndThumb();
            control.RefreshContent();
        }
    }

    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

    // Badge (pastille sur un coin, comme le Neon) : les 6 DPs sont
    // declares ici, le rendu est factorise dans BadgeHelper (Common.cs).
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(ToggleSwitchCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged));


    #endregion

    #region Propriétés

    public Brush OnBrush
    {
        get => (Brush)GetValue(OnBrushProperty);
        set => SetValue(OnBrushProperty, value);
    }

    public Brush OffBrush
    {
        get => (Brush)GetValue(OffBrushProperty);
        set => SetValue(OffBrushProperty, value);
    }

    public Brush ThumbBrush
    {
        get => (Brush)GetValue(ThumbBrushProperty);
        set => SetValue(ThumbBrushProperty, value);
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

    #region Constructeur

    // Foreground suit le thème, avec retombée lisible sans thème
    // (v54, lot G : ThemeForegroundFallback, Common.cs).
    private readonly ThemeForegroundFallback _themeForeground;

    public ToggleSwitchCustom()
    {
        Template = BuildTemplate();
        // Le libellé à côté de la piste suit le thème, comme
        // CheckBoxCustom (v54, lot G). L'ancien commentaire disait
        // « le contrôle hérite celui de son parent » : c'est faux
        // pour un dérivé de CheckBox — le style implicite WPF du
        // CheckBox pose Foreground = ControlTextBrush (noir) par un
        // Setter, et un Setter de Style bat l'héritage (constat V1
        // de la v53 sur CheckBoxCustom). Le libellé restait donc
        // noir sur fond sombre, avec ou sans ThemeManager.
        // ThemeForegroundFallback pose la référence DynamicResource
        // au thème (elle bat le Setter) ou, sans thème, un Binding
        // sur le Foreground de l'ancêtre Control le plus proche.
        _themeForeground = new ThemeForegroundFallback(this);
        RefreshNeon();
    }

    #endregion

    #region Callbacks

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ToggleSwitchCustom toggle)
        {
            toggle.RefreshNeon();
        }
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ToggleSwitchCustom toggle)
        {
            toggle.RefreshBadge();
        }
    }

    #endregion

    #region Néon (lueur sur la piste, libellé net)

    // La lueur est appliquée sur la piste ("switchTrack"), pas sur le contrôle
    // entier : le libellé à côté reste net et lisible.
    private Border _glowTrack;
    private Border _thumb;
    private ContentPresenter? _contentPresenter;
    private Controls.StackPanel? _contentPanel;

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _themeForeground.Refresh(); // thème ou retombée ancêtre (lot G)
        _glowTrack = Template.FindName("switchTrack", this) as Border;
        _thumb = Template.FindName("switchThumb", this) as Border;
        _contentPresenter = Template.FindName("contentPresenter", this) as ContentPresenter;
        RefreshNeon();
        _contentPanel = Template.FindName("contentPanel", this) as Controls.StackPanel;
        AttachBadge(_contentPanel);
        // État initial de l'inversion (RA6.2) : l'ordre piste /
        // libellé / badge est posé ici, pas seulement quand
        // InvertOnOff change après le chargement — un
        // InvertOnOff="True" en XAML doit déjà montrer le libellé
        // à gauche au premier affichage.
        RefreshInvertLayout();
        RefreshContent();

        // FIX (2026-11-05) : position initiale de la pastille.
        // Au chargement, quand IsChecked vaut déjà True, aucune transition
        // n'a lieu : on place donc la pastille ici, sans animation
        // (c'est l'état initial, pas un mouvement) ; sinon, dans la
        // Vitrine, les toggles avec IsChecked="True" affichent une piste
        // cyan avec la pastille restée à gauche — incohérent, et ça ne
        // se répare qu'au premier clic. Les clics suivants passent par
        // l'animation en code de RefreshTrackAndThumb (v53 : plus de
        // trigger de glisse, voir BuildTemplate).
        if (_thumb != null)
            _thumb.Margin = MargePastille(PastilleAGauche(EstOn(), InvertOnOff));
        RefreshTrackAndThumb();
    }

    private void RefreshNeon()
    {
        if (_glowTrack != null)
        {
            NeonHelper.ApplyEffect(_glowTrack, Neon, NeonColor, NeonRadius);
            Effect = null;
        }
        else
        {
            NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
        }
    }

    // État réel (v58) : ON = coché. IsChecked indéterminé (null,
    // IsThreeState) compte comme OFF pour l'affichage, comme avant.
    // InvertOnOff ne change pas cet état : il change seulement de
    // quel bord il se montre (voir PastilleAGauche et
    // RefreshInvertLayout).
    private bool EstOn() => EstOnDepuis(IsChecked);

    internal static bool EstOnDepuis(bool? isChecked)
    {
        return isChecked == true;
    }

    // Côté de la pastille : normal = ON à droite, OFF à gauche ;
    // inversé (rotation 180) = ON à gauche, OFF à droite.
    internal static bool PastilleAGauche(bool estOn, bool invertOnOff)
    {
        return estOn == invertOnOff;
    }

    // Marge gauche de la pastille selon le bord visé, bordure de
    // piste comprise (v58) : la piste fait 46 px de large au
    // total, bordure incluse, donc sa zone de contenu vaut
    // 46 - Left - Right. À gauche : 3 px d'air après la bordure.
    // À droite : zone - pastille (20) - 3 px d'air, soit
    // 23 - Left - Right (23 sans bordure, comme avant). Bornée
    // à [0, 23] : une épaisseur extrême ne pousse jamais la
    // pastille hors de la piste du côté opposé.
    private Thickness MargePastille(bool aGauche)
    {
        return aGauche
            ? new Thickness(3, 0, 0, 0)
            : new Thickness(MargeDroitePastille(BorderThickness.Left, BorderThickness.Right), 0, 0, 0);
    }

    // Marge droite (pastille à droite) : 23 - bordures, bornée à
    // [0, 23] ; bordures non finies -> 23 (comme sans bordure).
    internal static double MargeDroitePastille(double epaisseurGauche, double epaisseurDroite)
    {
        double bords = epaisseurGauche + epaisseurDroite;
        return double.IsFinite(bords) ? Math.Clamp(23 - bords, 0, 23) : 23;
    }

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        // Bordure de piste changée : la zone de contenu change,
        // la pastille se replace tout de suite, sans glisse (ce
        // n'est pas un changement d'état). Null-guarded (RA6.1) :
        // le template n'est peut-être pas encore appliqué.
        if (e.Property == BorderThicknessProperty && _thumb != null)
            _thumb.Margin = MargePastille(PastilleAGauche(EstOn(), InvertOnOff));
    }

    // Ordre horizontal (v58, rotation 180 sans texte à l'envers) :
    // normal = piste, libellé, badge ; inversé = badge, libellé,
    // piste (le badge reste collé au libellé, du côté extérieur).
    // Les marges d'écart suivent : libellé 8 px du côté de la
    // piste, badge 6 px du côté du libellé. Appelé dans
    // OnApplyTemplate (état initial, RA6.2) et quand InvertOnOff
    // change. Ne réordonne que si l'ordre actuel diffère.
    private void RefreshInvertLayout()
    {
        if (_contentPanel == null || _glowTrack == null || _contentPresenter == null) return;
        _contentPresenter.Margin = InvertOnOff
            ? new Thickness(0, 0, 8, 0)
            : new Thickness(8, 0, 0, 0);

        var enfants = _contentPanel.Children;
        // Positions relatives des trois éléments connus : elles
        // doivent suivre l'ordre voulu (le badge peut être absent
        // du panneau si AttachBadge n'a pas encore eu lieu).
        int iPiste = enfants.IndexOf(_glowTrack);
        int iLibelle = enfants.IndexOf(_contentPresenter);
        int iBadge = _badge != null ? enfants.IndexOf(_badge) : -1;
        if (iPiste < 0 || iLibelle < 0) return;
        bool dejaBon = InvertOnOff
            ? iLibelle < iPiste && (iBadge < 0 || iBadge < iLibelle)
            : iPiste < iLibelle && (iBadge < 0 || iLibelle < iBadge);
        if (!dejaBon)
        {
            enfants.Remove(_glowTrack);
            enfants.Remove(_contentPresenter);
            if (_badge != null) enfants.Remove(_badge);
            if (InvertOnOff)
            {
                if (_badge != null) enfants.Add(_badge);
                enfants.Add(_contentPresenter);
                enfants.Add(_glowTrack);
            }
            else
            {
                enfants.Add(_glowTrack);
                enfants.Add(_contentPresenter);
                if (_badge != null) enfants.Add(_badge);
            }
        }
        // La marge du badge dépend du côté (voir RefreshBadge).
        RefreshBadge();
    }

    // Piste + pastille : l'image (si elle est définie pour cet état)
    // remplace la couleur ; sinon c'est la couleur. L'ImageBrush est
    // en UniformToFill (remplit, rogne ce qui dépasse) et le
    // CornerRadius de la piste / pastille découpe l'image à la forme
    // (pilule / cercle). Appelé au chargement, à chaque changement
    // d'état et quand une couleur, une image ou InvertOnOff change.
    // La glisse de la pastille est animée ici (150 ms, comme l'ancien
    // trigger) : le trigger ne pouvait pas inverser son sens, alors
    // que le code connaît l'état réel et le bord voulu (v53, bord
    // revu en v58). Pas d'animation quand la pastille est déjà au
    // bon endroit, ni avant le chargement (IsLoaded faux : pose
    // directe, comme au départ).
    private void RefreshTrackAndThumb()
    {
        bool on = EstOn();
        if (_glowTrack != null)
        {
            if (on)
            {
                _glowTrack.Background = OnTrackImage != null
                    ? new ImageBrush(OnTrackImage) { Stretch = Stretch.UniformToFill }
                    : OnBrush;
            }
            else
            {
                _glowTrack.Background = OffTrackImage != null
                    ? new ImageBrush(OffTrackImage) { Stretch = Stretch.UniformToFill }
                    : OffBrush;
            }
        }
        if (_thumb != null)
        {
            if (on)
            {
                _thumb.Background = OnThumbImage != null
                    ? new ImageBrush(OnThumbImage) { Stretch = Stretch.UniformToFill }
                    : ThumbBrush;
            }
            else
            {
                _thumb.Background = OffThumbImage != null
                    ? new ImageBrush(OffThumbImage) { Stretch = Stretch.UniformToFill }
                    : ThumbBrush;
            }
            // Glisse vers le bord voulu (MargePastille tient compte
            // de la bordure de piste). Le bord ON est la droite en
            // normal, la gauche en inversé.
            Thickness cible = MargePastille(PastilleAGauche(on, InvertOnOff));
            if (_thumb.Margin != cible)
            {
                if (!IsLoaded)
                {
                    _thumb.Margin = cible;
                }
                else
                {
                    var glisse = new ThicknessAnimation
                    {
                        To = cible,
                        Duration = new Duration(TimeSpan.FromMilliseconds(150))
                    };
                    _thumb.BeginAnimation(FrameworkElement.MarginProperty, glisse);
                }
            }
        }
    }

    protected override void OnChecked(RoutedEventArgs e)
    {
        base.OnChecked(e);
        RefreshTrackAndThumb();
        RefreshContent();
    }

    protected override void OnUnchecked(RoutedEventArgs e)
    {
        base.OnUnchecked(e);
        RefreshTrackAndThumb();
        RefreshContent();
    }

    // Libellé (à droite en normal, à gauche en inversé) :
    // OnContent quand c'est ON, OffContent quand c'est OFF, et
    // Content quand le texte de l'état est null. Le contenu suit
    // l'état RÉEL dans les deux orientations (v58 : une rotation
    // ne change pas ce que ON veut dire). Posé en code (pas de
    // binding) pour pouvoir basculer selon l'état.
    private void RefreshContent()
    {
        if (_contentPresenter == null) return;
        _contentPresenter.Content = EstOn()
            ? (OnContent ?? Content)
            : (OffContent ?? Content);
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

    // La pastille se range dans le panneau horizontal, après le
    // libellé (elle est à côté du texte, pas à l'autre bout du
    // contrôle — voir PositionBadgeInline).
    private void AttachBadge(Controls.StackPanel? panel)
    {
        if (panel == null) return;
        if (_badge == null || _badge.Parent != panel)
        {
            _badge = BadgeHelper.CreateBadge();
            panel.Children.Add(_badge);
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
        BadgeHelper.PositionBadgeInline(_badge);
        // Inversé (v58) : le badge est à gauche du libellé, son
        // écart de 6 px va donc à droite (PositionBadgeInline le
        // pose à gauche, pour l'ordre normal piste-libellé-badge).
        if (InvertOnOff)
            _badge.Margin = new Thickness(0, 0, 6, 0);
    }

    #endregion

    #region Template

    private Controls.ControlTemplate BuildTemplate()
    {
        // Grille racine (v38, badge) : la pastille doit se poser EN
        // SURIMPRESSION sur un coin du controle — impossible dans le
        // StackPanel horizontal (elle se rangerait apres le libelle).
        // La grille ne change rien au layout : le panneau garde sa
        // place, centre verticalement comme avant.
        FrameworkElementFactory rootGrid = new(typeof(Controls.Grid));
        rootGrid.Name = "rootGrid";

        FrameworkElementFactory panel = new(typeof(Controls.StackPanel));
        panel.Name = "contentPanel";
        panel.SetValue(Controls.StackPanel.OrientationProperty, Controls.Orientation.Horizontal);
        panel.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

        // Piste (46x26, forme pilule)
        FrameworkElementFactory track = new(typeof(Controls.Border));
        track.Name = "switchTrack";
        track.SetValue(Controls.Border.WidthProperty, 46.0);
        track.SetValue(Controls.Border.HeightProperty, 26.0);
        track.SetValue(Controls.Border.CornerRadiusProperty, new CornerRadius(13));
        // Bordure de piste (audit Bordure v58) : BorderBrush /
        // BorderThickness héritées de Control encadrent la piste,
        // comme la bordure de la case du CheckBox de WPF (la piste
        // est la « case » de l'interrupteur). Le CheckBox de base
        // fournit ses défauts de thème (bordure fine) : la piste
        // montre donc un fin contour par défaut, comme la case
        // native — avant, Border* n'avait aucun effet ici. La
        // pastille, elle, n'a pas de bordure (comme le crochet du
        // CheckBox). Sa position tient compte de l'épaisseur
        // (voir MargePastille).
        track.SetBinding(
            Controls.Border.BorderBrushProperty,
            new WPF.Data.Binding(nameof(BorderBrush))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        track.SetBinding(
            Controls.Border.BorderThicknessProperty,
            new WPF.Data.Binding(nameof(BorderThickness))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        // Le fond de la piste est posé en code (RefreshTrackAndThumb) :
        // couleur ou image selon l'état. Pas de binding ici, sinon il
        // écraserait la mise à jour en code.

        // Pastille mobile (20px, centrée verticalement, à gauche par défaut)
        FrameworkElementFactory thumb = new(typeof(Controls.Border));
        thumb.Name = "switchThumb";
        thumb.SetValue(Controls.Border.WidthProperty, 20.0);
        thumb.SetValue(Controls.Border.HeightProperty, 20.0);
        thumb.SetValue(Controls.Border.CornerRadiusProperty, new CornerRadius(10));
        // Le fond de la pastille est posé en code (RefreshTrackAndThumb),
        // comme celui de la piste.
        thumb.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Left);
        thumb.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        thumb.SetValue(FrameworkElement.MarginProperty, new Thickness(3, 0, 0, 0));

        track.AppendChild(thumb);

        // Libellé optionnel à droite : le contenu est posé en code
        // (RefreshContent : OnContent / OffContent / Content selon l'état).
        FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
        presenter.Name = "contentPresenter";
        presenter.SetValue(FrameworkElement.MarginProperty, new Thickness(8, 0, 0, 0));
        presenter.SetValue(Controls.ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);

        panel.AppendChild(track);
        panel.AppendChild(presenter);

        rootGrid.AppendChild(panel);

        Controls.ControlTemplate template = new(typeof(ToggleSwitchCustom));
        template.VisualTree = rootGrid;

        // Plus de trigger de glisse (v53) : la pastille glisse en code
        // (RefreshTrackAndThumb, 150 ms), parce que le trigger suivait
        // IsChecked et ne pouvait pas s'inverser avec InvertOnOff.
        // Les couleurs / images restent posées en code, comme avant.

        return template;
    }

    #endregion
}
