// CustomObjectWPF — ProgressBarCustom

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
/// Barre de progression custom : une piste + un remplissage + un
/// pourcentage optionnel centré. Tout est fait en code (pas de
/// ProgressBar WPF dessous : on contrôle le style à 100 %).
///
/// Utilisation de base (XAML) :
///   <custom:ProgressBarCustom Value="42" Maximum="100"
///                            ShowPercentage="True" />
///   — Value : la progression (0 par défaut, entre Minimum et Maximum).
///   — Maximum : la valeur qui correspond à une barre pleine (100 par
///     défaut). Ex. : pour un téléchargement, Maximum = taille totale
///     en octets, Value = octets déjà reçus.
///   — ShowPercentage : True pour afficher "42 %" centré sur la barre
///     (faux par défaut : juste la barre, sans texte).
/// En code : maBarre.Value = 75; — le remplissage suit tout seul.
/// Le remplissage est recalculé à chaque changement de Value /
/// Minimum / Maximum et à chaque redimensionnement (SizeChanged).
/// </summary>
public class ProgressBarCustom : Control
{
    #region Dependency Properties

    /// <summary>
    /// Valeur courante (la progression). Entre Minimum et Maximum :
    /// 0 = barre vide, Maximum = barre pleine. Le remplissage suit
    /// tout seul quand elle change (callback -> RefreshFill). Une
    /// valeur hors bornes est juste bornée à l'affichage (la barre
    /// ne déborde pas de la piste).
    /// </summary>
    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(
            nameof(Value),
            typeof(double),
            typeof(ProgressBarCustom),
            new PropertyMetadata(0.0, OnValueChanged));

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ProgressBarCustom control) control.RefreshFill();
    }

    /// <summary>
    /// Valeur minimale. Défaut : 0.
    /// </summary>
    public static readonly DependencyProperty MinimumProperty =
        DependencyProperty.Register(
            nameof(Minimum),
            typeof(double),
            typeof(ProgressBarCustom),
            new PropertyMetadata(0.0, OnRangeChanged));

    /// <summary>
    /// Valeur maximale : la valeur qui correspond à une barre pleine.
    /// Défaut : 100.
    /// </summary>
    public static readonly DependencyProperty MaximumProperty =
        DependencyProperty.Register(
            nameof(Maximum),
            typeof(double),
            typeof(ProgressBarCustom),
            new PropertyMetadata(100.0, OnRangeChanged));

    private static void OnRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ProgressBarCustom control) control.RefreshFill();
    }

    /// <summary>
    /// Couleur de la piste (le fond de la barre).
    /// Défaut : gris #FF555555.
    /// </summary>
    public static readonly DependencyProperty TrackBrushProperty =
        DependencyProperty.Register(
            nameof(TrackBrush),
            typeof(Brush),
            typeof(ProgressBarCustom),
            new PropertyMetadata(new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FF555555"))));

    /// <summary>
    /// Couleur du remplissage. Défaut : cyan #FF00D1FF.
    /// </summary>
    public static readonly DependencyProperty FillBrushProperty =
        DependencyProperty.Register(
            nameof(FillBrush),
            typeof(Brush),
            typeof(ProgressBarCustom),
            new PropertyMetadata(new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF"))));

    /// <summary>
    /// Coins arrondis de la piste et du remplissage (les deux ont les
    /// mêmes coins, sinon le remplissage dépasserait de la piste).
    /// 0 = rectangle aux coins vifs, petite valeur = coins légèrement
    /// arrondis (défaut : 6), grande valeur = pilule (1000).
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(ProgressBarCustom),
            new PropertyMetadata(new CornerRadius(6)));

    /// <summary>
    /// Affiche le pourcentage centré sur la barre (ex. : "42 %").
    /// Faux par défaut (juste la barre, sans texte).
    /// </summary>
    public static readonly DependencyProperty ShowPercentageProperty =
        DependencyProperty.Register(
            nameof(ShowPercentage),
            typeof(bool),
            typeof(ProgressBarCustom),
            new PropertyMetadata(false, OnShowPercentageChanged));

    private static void OnShowPercentageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ProgressBarCustom control) control.RefreshFill();
    }

    /// <summary>
    /// Couleur du texte du pourcentage. Défaut : noir.
    /// </summary>
    public static readonly DependencyProperty PercentageForegroundProperty =
        DependencyProperty.Register(
            nameof(PercentageForeground),
            typeof(Brush),
            typeof(ProgressBarCustom),
            new PropertyMetadata(Media.Brushes.Black));

    /// <summary>
    /// Hauteur (en px) de la barre. Défaut : 18.
    /// </summary>
    public static readonly DependencyProperty BarHeightProperty =
        DependencyProperty.Register(
            nameof(BarHeight),
            typeof(double),
            typeof(ProgressBarCustom),
            new PropertyMetadata(18.0));

    /// <summary>
    /// Mode indéterminé : quand c'est vrai, un bloc glisse d'un bout
    /// à l'autre de la piste en boucle (on ne connaît pas la durée,
    /// ex. : chargement). Value est ignorée et le pourcentage est
    /// caché. Faux par défaut (mode déterminé : Value / Maximum).
    /// </summary>
    public static readonly DependencyProperty IsIndeterminateProperty =
        DependencyProperty.Register(
            nameof(IsIndeterminate),
            typeof(bool),
            typeof(ProgressBarCustom),
            new PropertyMetadata(false, OnIsIndeterminateChanged));

    private static void OnIsIndeterminateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ProgressBarCustom control) control.RefreshIndeterminate();
    }

    /// <summary>
    /// Largeur du bloc animé en mode indéterminé, en fraction de la
    /// piste (0,4 = 40 % de la largeur). Entre 0,05 et 1.
    /// </summary>
    public static readonly DependencyProperty IndeterminateBlockWidthProperty =
        DependencyProperty.Register(
            nameof(IndeterminateBlockWidth),
            typeof(double),
            typeof(ProgressBarCustom),
            new PropertyMetadata(0.4, OnIndeterminateBlockWidthChanged));

    private static void OnIndeterminateBlockWidthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ProgressBarCustom control) control.RefreshIndeterminate();
    }

    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(ProgressBarCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(ProgressBarCustom),
            new PropertyMetadata(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF"),
                OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(ProgressBarCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ProgressBarCustom control) control.RefreshNeon();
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

    public Brush TrackBrush
    {
        get => (Brush)GetValue(TrackBrushProperty);
        set => SetValue(TrackBrushProperty, value);
    }

    public Brush FillBrush
    {
        get => (Brush)GetValue(FillBrushProperty);
        set => SetValue(FillBrushProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public bool ShowPercentage
    {
        get => (bool)GetValue(ShowPercentageProperty);
        set => SetValue(ShowPercentageProperty, value);
    }

    public Brush PercentageForeground
    {
        get => (Brush)GetValue(PercentageForegroundProperty);
        set => SetValue(PercentageForegroundProperty, value);
    }

    public double BarHeight
    {
        get => (double)GetValue(BarHeightProperty);
        set => SetValue(BarHeightProperty, value);
    }

    public bool IsIndeterminate
    {
        get => (bool)GetValue(IsIndeterminateProperty);
        set => SetValue(IsIndeterminateProperty, value);
    }

    public double IndeterminateBlockWidth
    {
        get => (double)GetValue(IndeterminateBlockWidthProperty);
        set => SetValue(IndeterminateBlockWidthProperty, value);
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

    public ProgressBarCustom()
    {
        Template = BuildTemplate();
        // Fond blanc + texte noir par défaut (cohérence avec les autres
        // contrôles). Le fond n'est pas visible (la piste le recouvre),
        // mais il garde le contrôle cohérent dans un Style sombre.
        SetValue(BackgroundProperty, Media.Brushes.White);
        SetValue(ForegroundProperty, Media.Brushes.Black);
        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }

    #endregion

    #region Néon (lueur sur la piste, texte net)

    // La lueur est appliquée sur le Border de la piste ("trackBorder"),
    // PAS sur le contrôle entier : le texte du pourcentage reste net
    // (sinon ClearType désactivé + flou). Le remplissage et le texte
    // sont des frères de la piste (rendus par-dessus) : la lueur ne
    // se voit qu'en halo autour de la barre, c'est ce qu'on veut.
    // Les 3 parties nommées du template (retrouvées au OnApplyTemplate).
    private Border? _trackBorder;
    private Border? _fillBorder;
    private TextBlock? _percentageText;

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _trackBorder = Template.FindName("trackBorder", this) as Border;
        _fillBorder = Template.FindName("fillBorder", this) as Border;
        _percentageText = Template.FindName("percentageText", this) as TextBlock;

        // On se désabonne d'abord (sécurité si le template est réappliqué).
        SizeChanged -= OnSizeChanged;
        SizeChanged += OnSizeChanged;

        RefreshNeon();
        // Premier calcul du remplissage (ActualWidth est connu ici,
        // et SizeChanged recalculera à chaque redimensionnement).
        RefreshFill();
        // Mode indéterminé : (re)démarre l'animation si besoin.
        RefreshIndeterminate();
    }

    private void RefreshNeon()
    {
        if (_trackBorder != null)
        {
            NeonHelper.ApplyEffect(_trackBorder, Neon, NeonColor, NeonRadius);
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
        FrameworkElementFactory grid = new(typeof(Controls.Grid));

        // Piste : le fond de la barre (c'est elle qui porte le néon).
        FrameworkElementFactory track = new(typeof(Controls.Border));
        track.Name = "trackBorder";
        track.SetBinding(
            Controls.Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(TrackBrush))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        track.SetBinding(
            Controls.Border.CornerRadiusProperty,
            new WPF.Data.Binding(nameof(CornerRadius))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        // La hauteur de la barre vient de BarHeight (18 par défaut).
        track.SetBinding(
            Controls.Border.HeightProperty,
            new WPF.Data.Binding(nameof(BarHeight))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        track.SetValue(FrameworkElement.VerticalAlignmentProperty, WPF.VerticalAlignment.Center);

        // Remplissage : mêmes hauteur et coins que la piste, collé à
        // gauche. Sa largeur est calculée en code (RefreshFill), pas
        // par un binding : elle dépend de ActualWidth, qui n'est connu
        // qu'après le layout (au OnApplyTemplate et au SizeChanged).
        FrameworkElementFactory fill = new(typeof(Controls.Border));
        fill.Name = "fillBorder";
        fill.SetBinding(
            Controls.Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(FillBrush))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        fill.SetBinding(
            Controls.Border.CornerRadiusProperty,
            new WPF.Data.Binding(nameof(CornerRadius))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        fill.SetBinding(
            Controls.Border.HeightProperty,
            new WPF.Data.Binding(nameof(BarHeight))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        fill.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Left);
        fill.SetValue(FrameworkElement.VerticalAlignmentProperty, WPF.VerticalAlignment.Center);

        // Pourcentage : centré sur la barre, caché tant que
        // ShowPercentage est faux (RefreshFill gère le texte + la visibilité).
        FrameworkElementFactory percentage = new(typeof(Controls.TextBlock));
        percentage.Name = "percentageText";
        percentage.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            new WPF.Data.Binding(nameof(PercentageForeground))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        percentage.SetBinding(
            Controls.TextBlock.FontSizeProperty,
            new WPF.Data.Binding(nameof(FontSize))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
        percentage.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        percentage.SetValue(FrameworkElement.VerticalAlignmentProperty, WPF.VerticalAlignment.Center);
        percentage.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);

        grid.AppendChild(track);
        grid.AppendChild(fill);
        grid.AppendChild(percentage);

        Controls.ControlTemplate template = new(typeof(ProgressBarCustom));
        template.VisualTree = grid;

        return template;
    }

    // La largeur a changé : le remplissage (en px) doit suivre.
    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        RefreshFill();
        // En mode indéterminé, la course du bloc dépend de la largeur :
        // on relance l'animation avec la nouvelle distance.
        if (IsIndeterminate) RefreshIndeterminate();
    }

    // Calcule la largeur du remplissage + le texte du pourcentage.
    // Appelée par les callbacks Value / Minimum / Maximum /
    // ShowPercentage, par le SizeChanged et au OnApplyTemplate.
    private void RefreshFill()
    {
        if (_fillBorder == null) return;

        // Mode indéterminé : le remplissage est piloté par l'animation
        // (RefreshIndeterminate), pas par Value. On cache juste le
        // pourcentage ici.
        if (IsIndeterminate)
        {
            if (_percentageText != null) _percentageText.Visibility = Visibility.Collapsed;
            return;
        }

        // Ratio de progression entre 0 et 1. Maximum == Minimum (ou
        // Maximum < Minimum) : division par 0 impossible -> barre vide.
        double range = Maximum - Minimum;
        double ratio = range <= 0 ? 0 : (Value - Minimum) / range;
        // Une valeur hors bornes (ex. : Value > Maximum) ne doit pas
        // faire déborder le remplissage de la piste.
        ratio = Math.Max(0, Math.Min(1, ratio));

        _fillBorder.Width = ActualWidth * ratio;

        if (_percentageText != null)
        {
            // Arrondi à l'entier le plus proche ("42 %", pas "42,3 %").
            _percentageText.Text = ((int)Math.Round(ratio * 100)).ToString(CultureInfo.InvariantCulture) + " %";
            _percentageText.Visibility = ShowPercentage
                ? Visibility.Visible
                : Visibility.Collapsed;
        }
    }

    #endregion

    #region Indéterminé (bloc animé)

    // Animation du mode indéterminé : un bloc (40 % de la piste par
    // défaut) qui glisse d'un bout à l'autre en boucle. L'animation
    // est créée en code (un Freezable de template serait gelé, RA6.6)
    // et ciblée sur le TranslateTransform du remplissage.
    private Storyboard? _indeterminateStoryboard;
    private TranslateTransform? _fillTransform;

    // (Re)démarre ou arrête l'animation selon IsIndeterminate.
    // Appelée par les callbacks IsIndeterminate /
    // IndeterminateBlockWidth, par OnApplyTemplate et par SizeChanged.
    private void RefreshIndeterminate()
    {
        // On arrête toujours l'ancienne animation d'abord : elle
        // ciblait peut-être l'ancien remplissage (template réappliqué).
        StopIndeterminateAnimation();

        if (!IsIndeterminate)
        {
            // Retour au mode déterminé : le remplissage reprend sa
            // largeur normale (Value / Maximum).
            RefreshFill();
            return;
        }

        if (_fillBorder == null) return;

        // Le bloc fait IndeterminateBlockWidth (0,4 = 40 %) de la piste.
        double blockRatio = Math.Max(0.05, Math.Min(1, IndeterminateBlockWidth));
        double trackWidth = ActualWidth;
        if (trackWidth <= 0) return;

        double blockWidth = trackWidth * blockRatio;
        _fillBorder.Width = blockWidth;

        // Le bloc glisse via son TranslateTransform (le remplissage
        // reste collé à gauche, c'est la translation qui le déplace).
        _fillTransform = new TranslateTransform();
        _fillBorder.RenderTransform = _fillTransform;

        double distance = Math.Max(0, trackWidth - blockWidth);
        DoubleAnimation slide = new(0, distance, new Duration(TimeSpan.FromSeconds(1.2)))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        };

        _indeterminateStoryboard = new Storyboard();
        Storyboard.SetTarget(slide, _fillTransform);
        Storyboard.SetTargetProperty(slide, new PropertyPath(TranslateTransform.XProperty));
        _indeterminateStoryboard.Children.Add(slide);
        _indeterminateStoryboard.Begin();
    }

    private void StopIndeterminateAnimation()
    {
        _indeterminateStoryboard?.Stop();
        _indeterminateStoryboard = null;
        if (_fillBorder != null)
        {
            _fillBorder.RenderTransform = null;
        }
        _fillTransform = null;
    }

    #endregion
}
