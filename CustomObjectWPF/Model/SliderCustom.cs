// CustomObjectWPF — SliderCustom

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
/// Slider custom : glisser de la pastille, clic sur la piste pour sauter,
/// flèches du clavier. CornerRadius (v58) pilote piste + pastille
/// d'un coup (null = TrackCornerRadius / ThumbCornerRadius) ;
/// BorderBrush / BorderThickness héritées encadrent piste et
/// pastille. Value/Minimum/Maximum/Ticks hérités de Slider
/// (Value est donc déjà bindable dans les deux sens par défaut,
/// comme tout RangeBase). DragCompleted (nouveau v56) signale le
/// relâchement de la pastille, une seule fois à la fin du geste.
/// Le template est reconstruit si Orientation change.
/// </summary>
public class SliderCustom : Slider
{
    #region Dependency Properties

    /// <summary>
    /// Couleur de la piste.
    /// </summary>
    public static readonly DependencyProperty TrackBrushProperty =
        DependencyProperty.Register(
            nameof(TrackBrush),
            typeof(Brush),
            typeof(SliderCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF555555"))));

    /// <summary>
    /// Couleur de la pastille.
    /// </summary>
    public static readonly DependencyProperty ThumbBrushProperty =
        DependencyProperty.Register(
            nameof(ThumbBrush),
            typeof(Brush),
            typeof(SliderCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF"))));

    /// <summary>
    /// Diamètre (en px) de la pastille.
    /// </summary>
    public static readonly DependencyProperty ThumbSizeProperty =
        DependencyProperty.Register(
            nameof(ThumbSize),
            typeof(double),
            typeof(SliderCustom),
            new PropertyMetadata(18.0, null, CoerceThumbSize));

    /// <summary>
    /// Épaisseur (en px) de la piste.
    /// </summary>
    public static readonly DependencyProperty TrackHeightProperty =
        DependencyProperty.Register(
            nameof(TrackHeight),
            typeof(double),
            typeof(SliderCustom),
            new PropertyMetadata(6.0, null, CoerceTrackHeight));

    /// <summary>
    /// Forme de la piste : 0 = rectangle aux coins vifs,
    /// petite valeur = coins légèrement arrondis,
    /// grande valeur = pilule (défaut). Si CornerRadius (v58) est
    /// posée, c'est elle qui pilote la piste (voir CornerRadius).
    /// </summary>
    public static readonly DependencyProperty TrackCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(TrackCornerRadius),
            typeof(CornerRadius),
            typeof(SliderCustom),
            new PropertyMetadata(new CornerRadius(1000), null, CoerceCornerRadius));

    /// <summary>
    /// Forme de la pastille : 0 = carré, grande valeur = rond (défaut).
    /// Si CornerRadius (v58) est posée, c'est elle qui pilote la
    /// pastille (voir CornerRadius).
    /// </summary>
    public static readonly DependencyProperty ThumbCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ThumbCornerRadius),
            typeof(CornerRadius),
            typeof(SliderCustom),
            new PropertyMetadata(new CornerRadius(1000), null, CoerceCornerRadius));

    /// <summary>
    /// Coins arrondis du slider entier (nouveau v58) : pilote la
    /// piste ET la pastille d'un coup, comme le CornerRadius des
    /// autres contrôles (et comme RangeSliderCustom.CornerRadius,
    /// RA5.8). Null par défaut (RA5.1, défaut neutre) = les
    /// réglages fins TrackCornerRadius / ThumbCornerRadius
    /// pilotent, comportement d'avant la v58 inchangé. Posée, elle
    /// PRIME sur les deux réglages fins (même précédent que
    /// DividerCustom.LinePattern sur LineStyle) : remets-la à
    /// null pour revenir aux réglages fins. Ex. : CornerRadius="0"
    /// = piste et pastille carrées ; CornerRadius="6" = coins
    /// légèrement arrondis partout.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius?),
            typeof(SliderCustom),
            new PropertyMetadata(null, null, CoerceCornerRadius));

    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(SliderCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(SliderCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(SliderCustom),
            new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

    // Badge (pastille sur un coin, comme le Neon) : les 6 DPs sont
    // declares ici, le rendu est factorise dans BadgeHelper (Common.cs).
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(SliderCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(SliderCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(SliderCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(SliderCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(SliderCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(SliderCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged));


    /// <summary>
    /// Affiche une bulle avec la valeur pendant qu'on glisse la
    /// pastille. Faux par défaut (pas de bulle).
    /// </summary>
    public static readonly DependencyProperty ValueTooltipProperty =
        DependencyProperty.Register(
            nameof(ValueTooltip),
            typeof(bool),
            typeof(SliderCustom),
            new PropertyMetadata(false));

    /// <summary>
    /// Format de la valeur dans la bulle (ex. : "0.0", "0 %").
    /// « 0.## » par défaut : 2 décimales max (ex. : « 42,5 »),
    /// pour ne pas afficher un méga-float quand on glisse le
    /// curseur. Null = la valeur telle quelle. Un format invalide
    /// est ignoré (la valeur telle quelle est affichée).
    /// </summary>
    public static readonly DependencyProperty ValueTooltipFormatProperty =
        DependencyProperty.Register(
            nameof(ValueTooltipFormat),
            typeof(string),
            typeof(SliderCustom),
            new PropertyMetadata("0.##"));

    /// <summary>
    /// Fond de la bulle de valeur. Défaut : gris très sombre #FF333333.
    /// </summary>
    public static readonly DependencyProperty ValueTooltipBackgroundProperty =
        DependencyProperty.Register(
            nameof(ValueTooltipBackground),
            typeof(Brush),
            typeof(SliderCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF333333"))));

    /// <summary>
    /// Couleur du texte de la bulle de valeur. Défaut : blanc.
    /// </summary>
    public static readonly DependencyProperty ValueTooltipForegroundProperty =
        DependencyProperty.Register(
            nameof(ValueTooltipForeground),
            typeof(Brush),
            typeof(SliderCustom),
            new PropertyMetadata(Media.Brushes.White));

    #endregion

    #region Événement DragCompleted

    /// <summary>
    /// Se déclenche quand on RELÂCHE la pastille après un glissement
    /// (nouveau v56) : une seule fois, à la fin du geste — pas à
    /// chaque pas comme ValueChanged. C'est l'événement à écouter
    /// pour sauvegarder ou filtrer une seule fois, au relâchement,
    /// au lieu de réagir à chaque valeur intermédiaire du drag.
    /// La valeur finale est dans Value (déjà bornée et snappée).
    /// Les arguments sont ceux du Thumb de WPF
    /// (DragCompletedEventArgs) : e.Canceled dit si le glissement
    /// a été annulé (ex. : Échap), e.HorizontalChange /
    /// e.VerticalChange donnent le déplacement total du geste.
    /// Un simple clic sur la pastille sans bouger lève aussi
    /// l'événement (déplacement 0), comme le Thumb de WPF.
    /// Un clic sur la piste et les flèches du clavier ne le lèvent
    /// PAS (ce ne sont pas des glissements) : pour eux, écouter
    /// ValueChanged. Événement de geste : il part seulement sur un
    /// vrai relâchement, jamais sur une pose en code ou un Binding.
    /// En XAML : DragCompleted="MonSlider_DragCompleted".
    /// En code : monSlider.DragCompleted += (s, e) => { double n = monSlider.Value; };
    /// </summary>
    public static readonly RoutedEvent DragCompletedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(DragCompleted),
            RoutingStrategy.Bubble,
            typeof(DragCompletedEventHandler),
            typeof(SliderCustom));

    public event DragCompletedEventHandler DragCompleted
    {
        add => AddHandler(DragCompletedEvent, value);
        remove => RemoveHandler(DragCompletedEvent, value);
    }

    #endregion

    #region Propriétés

    public Brush TrackBrush
    {
        get => (Brush)GetValue(TrackBrushProperty);
        set => SetValue(TrackBrushProperty, value);
    }

    public Brush ThumbBrush
    {
        get => (Brush)GetValue(ThumbBrushProperty);
        set => SetValue(ThumbBrushProperty, value);
    }

    public double ThumbSize
    {
        get => (double)GetValue(ThumbSizeProperty);
        set => SetValue(ThumbSizeProperty, value);
    }

    public double TrackHeight
    {
        get => (double)GetValue(TrackHeightProperty);
        set => SetValue(TrackHeightProperty, value);
    }

    public CornerRadius TrackCornerRadius
    {
        get => (CornerRadius)GetValue(TrackCornerRadiusProperty);
        set => SetValue(TrackCornerRadiusProperty, value);
    }

    public CornerRadius ThumbCornerRadius
    {
        get => (CornerRadius)GetValue(ThumbCornerRadiusProperty);
        set => SetValue(ThumbCornerRadiusProperty, value);
    }

    /// <summary>
    /// Coins du slider entier (piste + pastille). Null (défaut) =
    /// TrackCornerRadius / ThumbCornerRadius pilotent. Voir la DP.
    /// </summary>
    public CornerRadius? CornerRadius
    {
        get => (CornerRadius?)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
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

    public bool ValueTooltip
    {
        get => (bool)GetValue(ValueTooltipProperty);
        set => SetValue(ValueTooltipProperty, value);
    }

    public string? ValueTooltipFormat
    {
        get => (string?)GetValue(ValueTooltipFormatProperty);
        set => SetValue(ValueTooltipFormatProperty, value);
    }

    public Brush ValueTooltipBackground
    {
        get => (Brush)GetValue(ValueTooltipBackgroundProperty);
        set => SetValue(ValueTooltipBackgroundProperty, value);
    }

    public Brush ValueTooltipForeground
    {
        get => (Brush)GetValue(ValueTooltipForegroundProperty);
        set => SetValue(ValueTooltipForegroundProperty, value);
    }

    #endregion

    #region Champs

    private Border _track;
    private Thumb _thumb;
    private Grid _grid;

    #endregion

    #region Constructeur

    public SliderCustom()
    {
        Template = BuildTemplate();
        // Texte noir par défaut (cohérence avec les autres contrôles :
        // SetValue, pas SetCurrentValue — l'héritage l'écrase).
        SetValue(ForegroundProperty, Media.Brushes.Black);
        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }

    #endregion

    #region Callbacks

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SliderCustom slider) slider.RefreshNeon();
    }

    #region Néon (lueur sur la piste, pas de texte à flouter)

    // La lueur est appliquée sur la piste ("trackBorder"), PAS sur
    // le contrôle entier (RA8.1 / RA8.2 : un effet sur le contrôle
    // entier désactive ClearType — ici il n'y a pas de texte dans
    // le template (la bulle de valeur est une Popup à part), mais
    // la règle reste la même et ça évite une double lueur).
    // Avant la v53 (audit RA8.1), l'effet était posé sur le
    // contrôle lui-même, dans le constructeur et dans le callback
    // Neon, sans jamais être ré-appliqué sur une couche interne.
    // Même patron que RangeSliderCustom.
    private void RefreshNeon()
    {
        if (_track != null)
        {
            NeonHelper.ApplyEffect(_track, Neon, NeonColor, NeonRadius);
            Effect = null; // pas de double lueur : elle est sur la couche interne
        }
        else
        {
            // Template pas encore appliqué (constructeur) : fallback temporaire
            NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
        }
    }

    #endregion

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SliderCustom slider)
        {
            slider.RefreshBadge();
        }
    }

    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);

        // Le layout dépend de l'orientation : on reconstruit le template.
        // (Changement rare, aucun impact en utilisation normale.)
        if (e.Property == OrientationProperty)
        {
            Template = BuildTemplate();
        }

        // ThumbSize influence la course de la pastille : on la repositionne
        // (sinon elle reste décalée jusqu'au prochain changement de valeur).
        if (e.Property == ThumbSizeProperty)
        {
            PositionThumb();
        }
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // On se désabonne d'abord (RA6.3 : sécurité si le template
        // est réappliqué — le DragCompleted de la pastille, relayé
        // comme événement DragCompleted du SliderCustom, suit le
        // même branchement que DragDelta / DragStarted).
        if (_thumb != null)
        {
            _thumb.DragDelta -= Thumb_DragDelta;
            _thumb.DragStarted -= Thumb_DragStarted;
            _thumb.DragCompleted -= Thumb_DragCompleted;
        }
        if (_grid != null) _grid.MouseLeftButtonDown -= Track_MouseDown;

        _track = Template.FindName("trackBorder", this) as Border;
        _thumb = Template.FindName("sliderThumb", this) as Thumb;
        // (Repli : si FindName ne retrouvait pas la grille racine,
        // on la prend comme premier enfant visuel — c'est elle.)
        _grid = Template.FindName("sliderGrid", this) as Grid
            ?? (VisualTreeHelper.GetChildrenCount(this) > 0
                ? VisualTreeHelper.GetChild(this, 0) as Grid
                : null);

        if (_thumb != null)
        {
            _thumb.DragDelta += Thumb_DragDelta;
            _thumb.DragStarted += Thumb_DragStarted;
            _thumb.DragCompleted += Thumb_DragCompleted;
        }
        // FIX (2026-11-05) : le clic est écouté sur la grille entière,
        // pas juste sur la piste de 6 px (voir Track_MouseDown).
        if (_grid != null) _grid.MouseLeftButtonDown += Track_MouseDown;
        AttachBadge(_grid);

        RefreshNeon();
        PositionThumb();
    }

    protected override void OnValueChanged(double oldValue, double newValue)
    {
        base.OnValueChanged(oldValue, newValue);
        PositionThumb();
        // Bulle ouverte (pendant un drag) : son texte suit la valeur.
        if (_valuePopup != null && _valuePopup.IsOpen && _valuePopupText != null)
        {
            _valuePopupText.Text = FormatTooltipValue();
        }
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        PositionThumb();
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

    #region Positionnement

    private double TrackLength()
    {
        if (_track == null) return 0;
        return Orientation == Orientation.Horizontal ? _track.ActualWidth : _track.ActualHeight;
    }

    // Gardes géométriques (audit v54, lot G) : une taille NaN
    // donnait une course NaN, donc une marge NaN (Thickness refuse
    // NaN : plantage au premier ValueChanged). NaN retombe sur le
    // défaut, négatif sur 0. La coercition borne la valeur
    // effective sans détruire un Binding.
    private static object CoerceThumbSize(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return double.IsFinite(v) ? Math.Max(0, v) : 18.0;
    }

    private static object CoerceTrackHeight(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return double.IsFinite(v) ? Math.Max(0, v) : 6.0;
    }

    // Coin effectif (v58) : CornerRadius (général, nullable) prime
    // sur le réglage fin quand il est posé. Entrées :
    // [0] CornerRadius (CornerRadius?), [1] TrackCornerRadius ou
    // ThumbCornerRadius (CornerRadius). Un CornerRadius ne peut
    // pas contenir de NaN (son constructeur le refuse) : rien à
    // assainir ici.
    // Garde géométrique des rayons (v58, W8 — même garde que
    // ScrollViewerCustom.CoerceCornerRadius, RA5.8) : chaque coin
    // non fini ou négatif devient 0, pour que la Border ne
    // reçoive jamais un rayon illisible (NaN = géométrie NaN).
    private static object CoerceCornerRadius(DependencyObject d, object baseValue)
    {
        if (baseValue is not CornerRadius r) return baseValue;
        return new CornerRadius(
            RayonSur(r.TopLeft), RayonSur(r.TopRight),
            RayonSur(r.BottomRight), RayonSur(r.BottomLeft));
    }

    private static double RayonSur(double rayon)
    {
        return double.IsFinite(rayon) ? Math.Max(0, rayon) : 0;
    }

    private class EffectiveCornerRadiusConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values.Length > 0 && values[0] is CornerRadius general) return general;
            if (values.Length > 1 && values[1] is CornerRadius fin) return fin;
            return new CornerRadius(1000);
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>
    /// Place la pastille selon Value. Appelé à chaque changement de
    /// valeur, de taille ou de template.
    /// </summary>
    private void PositionThumb()
    {
        if (_track == null || _thumb == null) return;

        double range = Maximum - Minimum;
        double ratio = range <= 0 ? 0 : (Value - Minimum) / range;
        ratio = Math.Max(0, Math.Min(1, ratio)); // clamp 0..1

        // La pastille voyage sur (piste - sa propre taille)
        double pos = ratio * Math.Max(0, TrackLength() - ThumbSize);

        if (Orientation == Orientation.Horizontal)
        {
            _thumb.Margin = new Thickness(pos, 0, 0, 0);
        }
        else
        {
            // Vertical : 0 en bas. Avec VerticalAlignment=Bottom,
            // une marge basse = pos place la pastille en haut quand Value = max.
            _thumb.Margin = new Thickness(0, 0, 0, pos);
        }
    }

    private void Thumb_DragDelta(object sender, DragDeltaEventArgs e)
    {
        double travel = Math.Max(0, TrackLength() - ThumbSize);
        if (travel <= 0) return;

        double range = Maximum - Minimum;
        double newValue;

        if (Orientation == Orientation.Horizontal)
        {
            newValue = Value + e.HorizontalChange / travel * range;
        }
        else
        {
            // Vers le haut (VerticalChange négatif) = augmenter
            newValue = Value - e.VerticalChange / travel * range;
        }

        // SetCurrentValue : le drag met à jour la source d'un
        // Binding TwoWay au lieu de le détruire (SetValue le
        // remplacerait par une valeur locale, RA2.5).
        SetCurrentValue(ValueProperty, ApplySnap(newValue));

        // Bulle ouverte : elle suit la souris (repositionnée à
        // chaque mouvement, pas seulement à l'ouverture).
        PositionValuePopup();
    }

    private void Track_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_track == null) return;

        // FIX (2026-11-05) : le handler est sur la grille entière, donc
        // un clic sur la pastille arrive aussi ici — on l'ignore, sinon
        // la valeur sauterait avant même que le drag commence.
        if (_thumb != null && _thumb.IsMouseOver) return;

        // Le clic donne le focus au slider : les flèches ← → marchent
        // juste après, sans avoir à faire Tab d'abord.
        Focus();

        double travel = Math.Max(0, TrackLength() - ThumbSize);
        if (travel <= 0) return;

        Point p = e.GetPosition(_track);
        double ratio;

        if (Orientation == Orientation.Horizontal)
        {
            ratio = (p.X - ThumbSize / 2) / travel;
        }
        else
        {
            ratio = 1 - (p.Y - ThumbSize / 2) / travel;
        }

        ratio = Math.Max(0, Math.Min(1, ratio));
        SetCurrentValue(ValueProperty, ApplySnap(Minimum + ratio * (Maximum - Minimum)));
    }

    /// <summary>
    /// Applique le snap sur les ticks quand IsSnapToTickEnabled.
    /// Fait explicitement ici car la valeur est posée par code (drag, clic,
    /// clavier) et on ne peut pas compter sur la coercition de la base.
    /// Idempotent : snapper une valeur déjà snappée ne change rien, donc
    /// aucun risque si la base le fait aussi.
    /// Gardes v57 (C23) : une valeur NaN retombe sur Minimum (le
    /// même repli que la coercition RangeBase de Value) et un
    /// TickFrequency non fini ou nul désactive le snap au lieu de
    /// produire NaN (avant : TickFrequency = +∞ donnait
    /// 0 * ∞ = NaN, et ApplySnap(NaN) donnait NaN).
    /// </summary>
    private double ApplySnap(double value)
    {
        // NaN en entrée : RangeBase borne un Value NaN à Minimum ;
        // on fait pareil ici pour ne jamais poser NaN en retour.
        // Minimum NaN (ne devrait pas arriver via RangeBase)
        // retombe sur le défaut 0.
        if (double.IsNaN(value)) return double.IsNaN(Minimum) ? 0.0 : Minimum;

        if (!IsSnapToTickEnabled) return value;

        double freq = TickFrequency;
        // Fréquence non finie (+∞ / NaN) ou nulle / négative : pas
        // de snap possible, la valeur repart telle quelle et
        // RangeBase la borne au SetCurrentValue des appelants.
        // Avant, +∞ passait le test « freq > 0 » et produisait NaN.
        if (!double.IsFinite(freq) || freq <= 0) return value;

        double snapped = Math.Round((value - Minimum) / freq, MidpointRounding.AwayFromZero) * freq + Minimum;
        // Filet de sécurité : des bornes infinies peuvent encore
        // donner un snap NaN (∞ - ∞) ; la valeur non snappée vaut
        // mieux qu'un NaN posé dans Value.
        if (double.IsNaN(snapped)) return value;
        double borne = Math.Max(Minimum, Math.Min(Maximum, snapped));
        return double.IsNaN(borne) ? value : borne;
    }

    #endregion

    #region Bulle de valeur (ValueTooltip)

    // Bulle qui montre la valeur pendant qu'on glisse la pastille.
    // C'est une Popup à part (pas dans le template), placée en
    // coordonnées écran (PlacementMode.Absolute) et repositionnée à
    // chaque DragDelta (PositionValuePopup) : elle suit la pastille,
    // centrée au-dessus (horizontal) ou à gauche (vertical). Créée
    // une seule fois, à la première utilisation. Montrée seulement
    // pendant le drag (DragStarted -> DragCompleted) ; un clic sur
    // la piste ou les flèches du clavier ne l'ouvrent pas.
    private Popup? _valuePopup;
    private TextBlock? _valuePopupText;

    private void EnsureValuePopup()
    {
        if (_valuePopup != null) return;

        _valuePopupText = new TextBlock
        {
            FontSize = 12,
            Margin = new Thickness(6, 3, 6, 3)
        };
        _valuePopupText.SetBinding(
            TextBlock.ForegroundProperty,
            new WPF.Data.Binding(nameof(ValueTooltipForeground)) { Source = this });

        Border bulle = new()
        {
            CornerRadius = new CornerRadius(4),
            Child = _valuePopupText
        };
        bulle.SetBinding(
            Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(ValueTooltipBackground)) { Source = this });

        _valuePopup = new Popup
        {
            Child = bulle,
            AllowsTransparency = true,
            StaysOpen = false
        };
    }

    private string FormatTooltipValue()
    {
        if (!string.IsNullOrEmpty(ValueTooltipFormat))
        {
            try
            {
                return Value.ToString(ValueTooltipFormat, CultureInfo.InvariantCulture);
            }
            catch (FormatException)
            {
                // Format invalide : on affiche la valeur telle quelle.
            }
        }
        return Value.ToString(CultureInfo.InvariantCulture);
    }

    private void ShowValuePopup()
    {
        if (!ValueTooltip) return;
        EnsureValuePopup();
        if (_valuePopup == null || _valuePopupText == null || _thumb == null) return;

        _valuePopupText.Text = FormatTooltipValue();
        // Placement ABSOLU (coordonnées écran) : la position est
        // calculée par PositionValuePopup, juste après l'ouverture.
        // (PlacementTarget + PlacementMode.Top ne suivaient pas la
        // pastille : une Popup WPF ne se repositionne pas quand sa
        // cible bouge — la bulle restait là où le drag avait commencé.)
        _valuePopup.Placement = PlacementMode.Absolute;
        _valuePopup.IsOpen = true;
        PositionValuePopup();
    }

    // Repositionne la bulle sur la pastille (coordonnées écran),
    // centrée au-dessus (horizontal) ou à gauche (vertical).
    // Appelée à l'ouverture et à chaque DragDelta : la bulle suit
    // la pastille, pas la souris — quand on attrape la pastille par
    // le bord, la souris est décalée du centre, et la bulle
    // au-dessus de la souris paraissait de travers. Le texte suit
    // la valeur.
    private void PositionValuePopup()
    {
        if (_valuePopup == null || _valuePopupText == null) return;
        if (!_valuePopup.IsOpen || !IsLoaded) return;
        if (_valuePopup.Child == null || _thumb == null) return;

        _valuePopupText.Text = FormatTooltipValue();

        // Centre de la pastille, en coordonnées écran.
        Point centre = _thumb.TranslatePoint(
            new Point(_thumb.ActualWidth / 2, _thumb.ActualHeight / 2), this);
        Point ecran = PointToScreen(centre);
        // Taille réelle de la bulle (mesurée à la volée, sinon
        // DesiredSize serait 0 avant le premier affichage).
        _valuePopup.Child.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Size taille = _valuePopup.Child.DesiredSize;

        if (Orientation == Orientation.Vertical)
        {
            // À gauche de la pastille, centrée verticalement sur elle.
            double gauche = ecran.X - _thumb.ActualWidth / 2;
            _valuePopup.HorizontalOffset = gauche - taille.Width - 10;
            _valuePopup.VerticalOffset = ecran.Y - taille.Height / 2;
        }
        else
        {
            // Au-dessus de la pastille, centrée horizontalement sur elle.
            double haut = ecran.Y - _thumb.ActualHeight / 2;
            _valuePopup.HorizontalOffset = ecran.X - taille.Width / 2;
            _valuePopup.VerticalOffset = haut - taille.Height - 10;
        }
    }

    private void HideValuePopup()
    {
        if (_valuePopup != null) _valuePopup.IsOpen = false;
    }

    private void Thumb_DragStarted(object sender, DragStartedEventArgs e)
    {
        ShowValuePopup();
    }

    private void Thumb_DragCompleted(object sender, DragCompletedEventArgs e)
    {
        HideValuePopup();

        // On relaye la fin du glissement comme événement du
        // SliderCustom (nouveau v56) : la classe de base Slider
        // n'expose pas de DragCompleted (RA4.1 — c'est le Thumb
        // qui le lève, et notre template n'a pas de PART_Track :
        // la pastille est « sliderThumb », branchée dans
        // OnApplyTemplate avec désabonnement préalable, RA6.3).
        // Nouveaux arguments (on ne mute pas ceux du Thumb) :
        // même déplacement total et même Canceled, mais
        // l'événement levé est DragCompletedEvent et la source
        // est le SliderCustom — en XAML, DragCompleted="..."
        // marche directement sur le contrôle.
        var args = new DragCompletedEventArgs(
            e.HorizontalChange, e.VerticalChange, e.Canceled)
        {
            RoutedEvent = DragCompletedEvent
        };
        RaiseEvent(args);
    }

    #endregion

    #region Template

    private Controls.ControlTemplate BuildTemplate()
    {
        bool vertical = Orientation == Orientation.Vertical;

        // Binding "remonte d'un niveau" : utilisé pour les propriétés
        // de la pastille, dont le TemplatedParent est le Thumb lui-même.
        RelativeSource ancestor =
            new(RelativeSourceMode.FindAncestor, typeof(SliderCustom), 1);
        RelativeSource templatedParent =
            new(RelativeSourceMode.TemplatedParent);

        FrameworkElementFactory grid = new(typeof(Grid));
        grid.Name = "sliderGrid";
        grid.SetValue(Grid.BackgroundProperty, Brushes.Transparent); // zone cliquable

        if (vertical)
        {
            grid.SetBinding(
                FrameworkElement.MinWidthProperty,
                new WPF.Data.Binding(nameof(ThumbSize)) { RelativeSource = templatedParent });
        }
        else
        {
            grid.SetBinding(
                FrameworkElement.MinHeightProperty,
                new WPF.Data.Binding(nameof(ThumbSize)) { RelativeSource = templatedParent });
        }

        // Piste
        FrameworkElementFactory track = new(typeof(Border));
        track.Name = "trackBorder";
        // Forme pilotée par CornerRadius si elle est posée, sinon
        // TrackCornerRadius (v58, EffectiveCornerRadiusConverter).
        MultiBinding trackCornerBinding = new() { Converter = new EffectiveCornerRadiusConverter() };
        trackCornerBinding.Bindings.Add(new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });
        trackCornerBinding.Bindings.Add(new WPF.Data.Binding(nameof(TrackCornerRadius)) { RelativeSource = templatedParent });
        track.SetBinding(
            Border.CornerRadiusProperty,
            trackCornerBinding);
        track.SetBinding(
            Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(TrackBrush)) { RelativeSource = templatedParent });
        // Bordure (audit Bordure v58) : BorderBrush /
        // BorderThickness héritées de Control encadrent la piste,
        // comme le WPF standard. Défauts null / 0 = aucune bordure
        // visible, comme avant ; posées (XAML ou Style), elles
        // dessinent le contour de la piste.
        track.SetBinding(
            Border.BorderBrushProperty,
            new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
        track.SetBinding(
            Border.BorderThicknessProperty,
            new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });

        if (vertical)
        {
            track.SetBinding(
                Border.WidthProperty,
                new WPF.Data.Binding(nameof(TrackHeight)) { RelativeSource = templatedParent });
            track.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
            track.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch);
        }
        else
        {
            track.SetBinding(
                Border.HeightProperty,
                new WPF.Data.Binding(nameof(TrackHeight)) { RelativeSource = templatedParent });
            track.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            track.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Stretch);
        }

        // Pastille : template avec bindings vers le SliderCustom
        Controls.ControlTemplate thumbTemplate = new(typeof(Thumb));
        FrameworkElementFactory thumbBorder = new(typeof(Border));
        // Forme pilotée par CornerRadius si elle est posée, sinon
        // ThumbCornerRadius (v58, EffectiveCornerRadiusConverter).
        MultiBinding thumbCornerBinding = new() { Converter = new EffectiveCornerRadiusConverter() };
        thumbCornerBinding.Bindings.Add(new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = ancestor });
        thumbCornerBinding.Bindings.Add(new WPF.Data.Binding(nameof(ThumbCornerRadius)) { RelativeSource = ancestor });
        thumbBorder.SetBinding(
            Border.CornerRadiusProperty,
            thumbCornerBinding);
        thumbBorder.SetBinding(
            Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(ThumbBrush)) { RelativeSource = ancestor });
        // Bordure (audit Bordure v58) : même contour hérité que la
        // piste, autour de la pastille.
        thumbBorder.SetBinding(
            Border.BorderBrushProperty,
            new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = ancestor });
        thumbBorder.SetBinding(
            Border.BorderThicknessProperty,
            new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = ancestor });
        thumbBorder.SetBinding(
            Border.WidthProperty,
            new WPF.Data.Binding(nameof(ThumbSize)) { RelativeSource = ancestor });
        thumbBorder.SetBinding(
            Border.HeightProperty,
            new WPF.Data.Binding(nameof(ThumbSize)) { RelativeSource = ancestor });
        thumbTemplate.VisualTree = thumbBorder;

        FrameworkElementFactory thumb = new(typeof(Thumb));
        thumb.Name = "sliderThumb";
        thumb.SetValue(Thumb.TemplateProperty, thumbTemplate);
        thumb.SetValue(FrameworkElement.FocusableProperty, false); // le focus reste sur le slider (clavier)

        if (vertical)
        {
            thumb.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
            thumb.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
        }
        else
        {
            thumb.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Left);
            thumb.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        }

        grid.AppendChild(track);
        grid.AppendChild(thumb);

        Controls.ControlTemplate template = new(typeof(SliderCustom));
        template.VisualTree = grid;

        return template;
    }

    #endregion
}
