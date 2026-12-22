// CustomObjectWPF — RadioButtonCustom

using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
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

// Bouton radio : un cercle + un libellé à droite. Un seul choix
// possible dans un groupe : les RadioButtonCustom qui partagent le
// même GroupName (propriété héritée de RadioButton) se décochent
// entre eux automatiquement, sans code.
/// <summary>
/// Bouton radio personnalisable (cercle, point intérieur,
/// survol). Hérite de RadioButton : IsChecked, groupes,
/// bindings TwoWay et clavier fonctionnent sans code
/// supplémentaire.
/// Template en XAML (Model/RadioButtonCustom.xaml, fusionné
/// par Themes/Generic.xaml, v59) : les parties nommées
/// PART_... sont le contrat du template (voir [TemplatePart]
/// ci-dessous).
/// </summary>
[TemplatePart(Name = "PART_RootGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_RadioBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_OptionDot", Type = typeof(Ellipse))]
[TemplatePart(Name = "PART_ContentPresenter", Type = typeof(GuardedContentPresenter))]
public class RadioButtonCustom : Controls.RadioButton
{

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new RadioButtonCustomAutomationPeer(this);

    // Le template vit en XAML (Model/RadioButtonCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur RadioButtonCustom pour que WPF trouve le style par
    // défaut dans le dictionnaire générique de la librairie.
    static RadioButtonCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(RadioButtonCustom),
            new FrameworkPropertyMetadata(typeof(RadioButtonCustom)));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(RadioButtonCustom));
    }
    // Navigation clavier dans le groupe (PERSO-10) : flèches
    // Bas/Droite = choix suivant, Haut/Gauche = précédent, avec
    // bouclage ; le focus suit et le choix se coche, comme le
    // RadioButton WPF natif. Le natif passe par la navigation
    // directionnelle du pipeline d'entrée réel ; un KeyDown
    // levé par code (harnais, automation) ne la déclenche pas —
    // le groupe ne bougeait donc pas sous le harnais. La
    // navigation explicite ici couvre les deux chemins ; sous
    // clavier réel, e.Handled empêche le double déplacement.
    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled) return;
        // RTL : en droite-à-gauche, le voisin visuel de droite est
        // le PRÉCÉDENT du groupe (l'ordre visuel est miroir) — Left
        // avance, Right recule, comme la navigation directionnelle
        // native.
        bool rtl = FlowDirection == FlowDirection.RightToLeft;
        int pas = e.Key switch
        {
            Key.Down => 1,
            Key.Up => -1,
            Key.Right => rtl ? -1 : 1,
            Key.Left => rtl ? 1 : -1,
            _ => 0,
        };
        if (pas == 0) return;
        List<Controls.RadioButton> groupe = RadiosDuGroupe();
        int index = groupe.IndexOf(this);
        if (index < 0 || groupe.Count < 2) return;
        int cible = ((index + pas) % groupe.Count + groupe.Count) % groupe.Count;
        Controls.RadioButton suivant = groupe[cible];
        suivant.Focus();
        // SetCurrentValue : le wrapper CLR pose en SetValue et
        // DÉTRUISAIT un Binding TwoWay sur IsChecked du radio
        // suivant ; le natif pose en SetCurrentValueInternal
        // (RadioButton.OnToggle, sources WPF).
        suivant.SetCurrentValue(IsCheckedProperty, true);
        e.Handled = true;
    }

    // Radios du même groupe, dans l'ordre de l'arbre visuel :
    // même GroupName dans la même fenêtre (sans GroupName, même
    // parent LOGIQUE direct — le natif groupe par parent
    // logique, RadioButton.UpdateRadioButtonGroup, sources
    // WPF ; le parent visuel différait pour des radios
    // générés par un ItemsControl ou enveloppés différemment,
    // audit exhaustif 2026-12-05). Seuls les radios visibles,
    // actifs et focusables participent (la navigation
    // directionnelle native saute les non-focusables : cocher
    // un radio qui ne peut pas prendre le focus déplaçait la
    // sélection sans déplacer le focus).
    // Marche ITÉRATIVE (pile explicite) : la récursion sur
    // l'arbre entier débordait la pile sur un arbre visuel
    // très profond (StackOverflowException non rattrapable).
    private List<Controls.RadioButton> RadiosDuGroupe()
    {
        var groupe = new List<Controls.RadioButton>();
        DependencyObject? racine = this;
        while (VisualTreeHelper.GetParent(racine) is DependencyObject parent) racine = parent;
        DependencyObject? parentLogique = LogicalTreeHelper.GetParent(this);
        var pile = new Stack<DependencyObject>();
        pile.Push(racine);
        while (pile.Count > 0)
        {
            DependencyObject noeud = pile.Pop();
            if (noeud is Controls.RadioButton radio && radio.IsEnabled && radio.IsVisible && radio.Focusable)
            {
                bool memeGroupe = string.IsNullOrEmpty(GroupName)
                    ? LogicalTreeHelper.GetParent(radio) == parentLogique && string.IsNullOrEmpty(radio.GroupName)
                    : radio.GroupName == GroupName;
                if (memeGroupe) groupe.Add(radio);
            }
            int enfants = VisualTreeHelper.GetChildrenCount(noeud);
            for (int i = enfants - 1; i >= 0; i--) pile.Push(VisualTreeHelper.GetChild(noeud, i));
        }
        return groupe;
    }

    #region Dependency Properties

    /// <summary>Identifie la propriété de dépendance BorderHover.</summary>
    public static readonly DependencyProperty BorderHoverProperty =
        DependencyProperty.Register(
            nameof(BorderHover),
            typeof(Brush),
            typeof(RadioButtonCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF2997DE")), null, FreezableHelper.CoercerPour(() => BorderHoverProperty)));

    /// <summary>Identifie la propriété de dépendance CheckColor.</summary>
    public static readonly DependencyProperty CheckColorProperty =
        DependencyProperty.Register(
            nameof(CheckColor),
            typeof(Brush),
            typeof(RadioButtonCustom),
            new PropertyMetadata(Media.Brushes.Black, null, FreezableHelper.CoercerPour(() => CheckColorProperty)));

    /// <summary>
    /// Fond du cercle au survol. Défaut : null =
    /// le cercle garde son Background (retombée via
    /// FirstNonNullBrushConverter, RA5.1 — comme HoverBackground du
    /// ButtonCustom). Vérifié RA4.1 : ni RadioButton ni Control ne
    /// fournissent de fond au survol, la propriété n'existe pas en
    /// héritage (Background est le fond permanent, pas celui du survol).
    /// </summary>
    public static readonly DependencyProperty HoverBackgroundProperty =
        DependencyProperty.Register(
            nameof(HoverBackground),
            typeof(Brush),
            typeof(RadioButtonCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => HoverBackgroundProperty)));

    /// <summary>
    /// Diamètre (en px) du cercle. Le point intérieur garde sa taille
    /// fixe de 8 px.
    /// </summary>
    public static readonly DependencyProperty BoxSizeProperty =
        DependencyProperty.Register(
            nameof(BoxSize),
            typeof(double),
            typeof(RadioButtonCustom),
            new PropertyMetadata(16.0, OnBoxSizeChanged, CoerceBoxSize));

    /// <summary>
    /// Espacement horizontal (en px) entre le cercle et le libellé.
    /// </summary>
    public static readonly DependencyProperty BoxSpacingProperty =
        DependencyProperty.Register(
            nameof(BoxSpacing),
            typeof(double),
            typeof(RadioButtonCustom),
            new PropertyMetadata(5.0, null, CoerceBoxSpacing));

    // Gardes géométriques (v59, sécurité §2.8, alignées sur
    // CheckBoxCustom — RA5.8) : une taille ou un espacement non
    // fini (NaN / ±Infini, ex. : binding depuis des données)
    // retombe sur le défaut, un négatif sur 0 — avant, BoxSize
    // NaN posait Width=NaN en code (absorbé en Auto par WPF) et
    // BoxSpacing NaN faisait lever le convertisseur de marge.
    // CHANGEMENT DE COMPORTEMENT : BoxSize/BoxSpacing négatifs
    // ou non finis sont bornés.
    private static object CoerceBoxSize(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return BornesSecurite.TailleLayout(v, 16.0);
    }

    private static object CoerceBoxSpacing(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return BornesSecurite.TailleLayout(v, 5.0);
    }

    /// <summary>Identifie la propriété de dépendance Neon.</summary>
    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(RadioButtonCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonRadius.</summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(RadioButtonCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonColor.</summary>
    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(RadioButtonCustom),
            new PropertyMetadata(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF"),
                OnNeonPropertyChanged));

    /// <summary>
    /// Texte de la pastille badge (ex. « 3 »). : "3", "Nouveau"). null
    /// (défaut) = pas de pastille. Vide = simple point, sans texte.
    /// </summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(RadioButtonCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>
    /// Fond de la pastille badge. null (défaut) = rouge vif #FFE53935.
    /// </summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(RadioButtonCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBackgroundProperty)));

    /// <summary>
    /// Couleur du texte de la pastille badge. null (défaut) = blanc.
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(RadioButtonCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(RadioButtonCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBorderBrushProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(RadioButtonCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged, CoerceBadgeBorderThickness));


    /// <summary>
    /// Coin où se pose la pastille badge. Défaut : TopRight (en haut
    /// à droite, le coin classique d'un badge de notification).
    /// </summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(RadioButtonCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    #endregion

    #region Propriétés

    /// <summary>BorderHover.</summary>
    [Category("Comportement")]
    public Brush BorderHover
    {
        get => (Brush)GetValue(BorderHoverProperty);
        set => SetValue(BorderHoverProperty, value);
    }

    /// <summary>CheckColor.</summary>
    [Category("Apparence")]
    public Brush CheckColor
    {
        get => (Brush)GetValue(CheckColorProperty);
        set => SetValue(CheckColorProperty, value);
    }

    /// <summary>
    /// Fond du cercle au survol. null (défaut) = garde Background.
    /// </summary>
    [Category("Apparence")]
    [Description("Fond du cercle au survol.")]
    public Brush? HoverBackground
    {
        get => (Brush?)GetValue(HoverBackgroundProperty);
        set => SetValue(HoverBackgroundProperty, value);
    }

    /// <summary>Diamètre (en px) du cercle.</summary>
    [Category("Disposition")]
    [Description("Diamètre (en px) du cercle.")]
    public double BoxSize
    {
        get => (double)GetValue(BoxSizeProperty);
        set => SetValue(BoxSizeProperty, value);
    }

    /// <summary>Espacement horizontal (en px) entre le cercle et le libellé.</summary>
    [Category("Disposition")]
    [Description("Espacement horizontal (en px) entre le cercle et le libellé.")]
    public double BoxSpacing
    {
        get => (double)GetValue(BoxSpacingProperty);
        set => SetValue(BoxSpacingProperty, value);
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

    #region Constructeur

    // Foreground suit le thème, avec retombée lisible sans thème
    // (v54, lot H : ThemeForegroundFallback, Common.cs — créé par
    // le lot G pour CheckBoxCustom / ToggleSwitchCustom).
    private readonly ThemeForegroundFallback _themeForeground;

    /// <summary>RadioButtonCustom().</summary>
    public RadioButtonCustom()
    {
        // Animations v0.2.0 (vague 2) : branchement du moteur
        // partagé — aucun effet visuel tant que les animations
        // sont éteintes (défaut) ou non demandées sur ce contrôle.
        AnimationManager.Attach(this);
        // Survol relie au theme par defaut (v0.2.6, remarque
        // Samuel : HoverBackground sans couleur / pas relie au
        // theme sur la majorite des controles). ThemeBorder
        // (Accent pour les bordures), retombee historique sans
        // theme ; valeur posee (XAML/code/Binding, Transparent
        // ou null explicite compris) toujours gagnante.
        _ = new ThemeBrushFallback(this, HoverBackgroundProperty, ThemeManager.BorderKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFE5F1FB")));
        _ = new ThemeBrushFallback(this, BorderHoverProperty, ThemeManager.AccentKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FF00D1FF")));
        // V1 : le libellé suit le thème (blanc en sombre, noir en
        // clair) — même correctif que CheckBoxCustom. Cause : le
        // style implicite WPF du RadioButton pose Foreground =
        // ControlTextBrush (noir) par un Setter, et un Setter de
        // Style bat l'héritage — le libellé restait donc noir sur
        // fond sombre, même avec le Foreground du thème sur la
        // fenêtre. SetResourceReference pose une référence
        // DynamicResource (niveau « valeur locale ») : elle bat le
        // Setter du style implicite et suit ThemeManager.ApplyTheme.
        // Compromis (RA5.4, dit franchement) : un attribut
        // Foreground en XAML reprend toujours le dessus (posé après
        // le constructeur), mais un Setter de Style ne le peut pas.
        // Sans ThemeManager (projet externe sans ApplyTheme), la clé
        // manque : la référence tomberait en UnsetValue et le Setter
        // noir reprendrait — noir sur fond sombre, illisible. Depuis
        // la v54, ThemeForegroundFallback pose alors un Binding sur
        // le Foreground de l'ancêtre Control le plus proche (la
        // valeur héritée effective) : le libellé suit la fenêtre,
        // claire ou sombre, et la référence au thème revient toute
        // seule dès qu'ApplyTheme est appelé. (La v44 comptait sur
        // l'héritage : il ne suffit pas, voir ci-dessus.)
        _themeForeground = new ThemeForegroundFallback(this);
        // Fond blanc par défaut, en valeur locale (même compromis :
        // un Setter de Style ne reprend pas le dessus, un attribut
        // en XAML oui).
        SetValue(BackgroundProperty, Media.Brushes.White);
        // Bordure grise par défaut + épaisseur 1 : sans ça, le cercle
        // serait invisible (BorderBrush = null et BorderThickness = 0
        // par défaut sur Control). Posés avec SetCurrentValue pour
        // qu'un Style ou un attribut en XAML reprenne le dessus.
        SetCurrentValue(BorderBrushProperty, PinceauHelper.Gele(
            (Color)ColorConverter.ConvertFromString("#FF808080")));
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));
        RefreshNeon();
    }
    /// <summary>Transfert inter-thread des DP héritées (FUZZ-01 itération 7b).</summary>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        FreezableHelper.TransfertHeriteSurChangement(this, e);
    }


    #endregion

    #region Callbacks

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RadioButtonCustom radio)
        {
            radio.RefreshNeon();
        }
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RadioButtonCustom radio)
        {
            radio.RefreshBadge();
            if (e.Property == BadgeTextProperty)
                UiaHelper.LeverChangementStatutBadge(radio, e.OldValue as string, e.NewValue as string);
        }
    }

    // Garde géométrique (audit exhaustif 2026-12-05, même garde
    // que ListBoxCustom, RA5.8) : Border.BorderThickness refuse
    // les composantes négatives, NaN et infinies ; la valeur
    // effective est bornée par côté (non fini -> 0, sinon
    // [0, 10000]) au lieu de laisser un NaN relisible par l'app.
    private static object CoerceBadgeBorderThickness(DependencyObject d, object baseValue)
    {
        Thickness t = (Thickness)baseValue;
        return new Thickness(
            CoteBordureSur(t.Left), CoteBordureSur(t.Top),
            CoteBordureSur(t.Right), CoteBordureSur(t.Bottom));
    }

    private static double CoteBordureSur(double valeur)
        => Compat.EstFini(valeur) ? Compat.Borner(valeur, 0.0, 10000.0) : 0.0;

    private static void OnBoxSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RadioButtonCustom c) c.RefreshDotSize();
    }

    // La pastille suit la taille du cercle : diamètre = la moitié de
    // BoxSize (8 px pour un cercle de 16, 12 px pour 24). Posée en code
    // (valeur locale) : rien d'autre ne touche à la taille du point.
    private void RefreshDotSize()
    {
        if (_dot == null) return;
        double taille = BoxSize / 2.0;
        _dot.Width = taille;
        _dot.Height = taille;
    }

    // Note : CheckColor et BorderHover sont des bindings dynamiques
    // dans le template XAML (Model/RadioButtonCustom.xaml) : aucun
    // callback n'a besoin de reconstruire quoi que ce soit.

    #endregion

    #region Néon (lueur sur le cercle, libellé net)

    // La lueur est appliquée sur le cercle ("PART_RadioBorder"), pas sur le
    // contrôle entier : le libellé à côté reste net et lisible.
    private Border? _glowCircle;
    private WPF.Shapes.Ellipse? _dot;


    // Retrait préventif du sélecteur gardé avant
    // l'arrivée d'un ContentTemplate consommateur
    // ce
    // callback part avant la propagation du
    // TemplateBinding vers le présentateur — le
    // template arrive sans sélecteur coexistant, zéro
    // Error 25 (le descripteur de TexteAfficheGarde
    // repose le gardé au retrait du template).
    /// <inheritdoc/>
    protected override void OnContentTemplateChanged(
        DataTemplate oldContentTemplate, DataTemplate newContentTemplate)
    {
        if (newContentTemplate != null)
            TexteAfficheGarde.RetirerGardeAvantTemplate(GetTemplateChild("PART_ContentPresenter") as Controls.ContentPresenter);
        base.OnContentTemplateChanged(oldContentTemplate, newContentTemplate);
    }

    /// <summary>OnApplyTemplate().</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        // Le XAML a posé ses attributs : si un Foreground
        // d'utilisateur est là, le helper se retire ; sinon il pose
        // la référence au thème ou la retombée ancêtre.
        _themeForeground.Refresh();
        _glowCircle = GetTemplateChild("PART_RadioBorder") as Border;
        TexteAfficheGarde.PoserSelecteurContenuGarde(
            GetTemplateChild("PART_ContentPresenter") as Controls.ContentPresenter);
        _dot = GetTemplateChild("PART_OptionDot") as WPF.Shapes.Ellipse;
        Grid? rootGrid = GetTemplateChild("PART_RootGrid") as Grid;
        // La visibilité du point est gérée par le trigger IsChecked
        // (Opacité, comme CheckBoxCustom) : on ne la pose PAS ici en
        // code, sinon la valeur locale bloquerait le trigger et le
        // point ne s'afficherait jamais (c'était le bug : le bouton
        // ne se « cochait » pas).
        RefreshDotSize();
        RefreshNeon();
        AttachBadge(rootGrid);
        RefreshBadge();
    }

    private void RefreshNeon()
    {
        if (_glowCircle != null)
        {
            NeonHelper.ApplyEffect(_glowCircle, Neon, NeonColor, NeonRadius);
            Effect = null;
        }
        else
        {
            NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
        }
    }

    #endregion

    #region Badge (pastille à côté du libellé)

    // Pastille badge, créée une seule fois (voir AttachBadge) et
    // ajoutée à la grille racine du template, au-dessus du reste
    // (en Z). Null tant que le template n'est pas appliqué
    // (RA6.4). Le rendu est factorisé dans BadgeHelper
    // (Common.cs) : ici, on ne fait que l'attacher et la
    // rafraîchir.
    private Controls.Border? _badge;

    // Attache la pastille (créée une seule fois) à la grille racine
    // du template. Si le template est réappliqué, on la rattache à
    // la nouvelle grille : Children.Add la détache de l'ancienne.
    // La pastille se range en colonne 2, juste après le libellé
    // (elle est à côté du texte, pas à l'autre bout du contrôle —
    // voir PositionBadgeInline).
    private void AttachBadge(Grid? rootGrid)
    {
        if (rootGrid == null) return;
        if (_badge == null) _badge = BadgeHelper.CreateBadge();
        if (_badge.Parent == rootGrid) return;
        rootGrid.Children.Add(_badge);
        Controls.Grid.SetColumn(_badge, 2);
    }

    // Texte, fond et coin pilotés par les DPs BadgeText /
    // BadgeBackground / BadgeForeground / BadgePosition. null =
    // pas de pastille (BadgeText null). Protégée (RA6.1) : les
    // callbacks des DPs peuvent arriver avant OnApplyTemplate.
    private void RefreshBadge()
    {
        if (_badge == null) return;
        BadgeHelper.UpdateBadge(_badge, BadgeText, BadgeBackground, BadgeForeground, BadgeBorderBrush, BadgeBorderThickness);
        BadgeHelper.PositionBadgeInline(_badge);
    }

    #endregion

    #region Template

    // Le template vit en XAML (Model/RadioButtonCustom.xaml, v59) :
    // grille 3 colonnes (cercle, libellé, badge), cercle
    // PART_RadioBorder + point PART_OptionDot (opacité pilotée par
    // le trigger IsChecked, taille posée en code par
    // RefreshDotSize), survol BorderHover + HoverBackground
    // (FirstNonNullBrushConverter), désactivé estompé.

    #endregion
}

/// <summary>
/// Peer d'accessibilité (UIA) de <see cref="RadioButtonCustom"/> :
/// même contrat que le peer de base (motifs Toggle et SelectionItem), nom et
/// texte d'aide gardés — un peer ne doit jamais lever sur
/// un objet consommateur hostile (TPL-05) : le GetNameCore
/// de base passe par GetPlainText (Content.ToString() sans
/// garde d'un ContentControl) et LabeledBy (GetName du peer
/// étiquette), le GetHelpTextCore de base par le ToolTip
/// FrameworkElement et son GetPlainText. Repli gardé : les
/// valeurs posées par AutomationProperties, lues
/// directement.
/// </summary>
public class RadioButtonCustomAutomationPeer : RadioButtonAutomationPeer
{
    /// <summary>Crée le peer pour le contrôle donné.</summary>
    public RadioButtonCustomAutomationPeer(RadioButtonCustom owner) : base(owner) { }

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

    // Badge en ItemStatus :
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
        try { pose = base.GetItemStatusCore(); }
        catch { /* repli badge ci-dessous */ }
        // Lecture DP gardée : un peer ne lève jamais
        // (appel hors thread d'interface = repli, pas
        // de renvoi synchrone pendant une lecture UIA).
        try { texte = (Owner as RadioButtonCustom)?.BadgeText; }
        catch { /* repli : aucun statut de badge */ }
        return UiaHelper.StatutBadge(Owner, texte, pose);
    }

    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        try { return base.GetNameCore(); }
        catch { return AutomationProperties.GetName(Owner) ?? string.Empty; }
    }

    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        try { return base.GetHelpTextCore(); }
        catch { return AutomationProperties.GetHelpText(Owner) ?? string.Empty; }
    }

    // GetAccessKeyCore de base passe par
    // AccessKeyManager.GetAccessKeyCharacter, qui lève
    // l'événement AccessKeyPressed sur l'élément : le
    // handler du consommateur s'exécute pendant la lecture
    // UIA — un handler qui lève
    // cassait la lecture de la propriété AccessKey. Repli :
    // la valeur AutomationProperties.AccessKey posée.
    /// <inheritdoc/>
    protected override string GetAccessKeyCore()
    {
        try { return base.GetAccessKeyCore(); }
        catch { return AutomationProperties.GetAccessKey(Owner) ?? string.Empty; }
    }

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        // La marche visuelle de base
        // (UIElementAutomationPeer.iterate) crée le peer de chaque
        // enfant visuel sans garde : un enfant du contenu
        // consommateur dont OnCreateAutomationPeer lève faisait
        // échouer GetChildrenCore, donc UpdateSubtree à chaque
        // layout. Repli gardé enfant par enfant. Pastille Badge
        // strictement Raw-only (UIA-12, run 97c6278) : la marche de
        // base la promeut en enfant direct (les Grid/Border du
        // template n'ont aucun peer) — écartée des enfants,
        // ItemStatus la porte.
        try { return UiaHelper.SansPastillesBadge(base.GetChildrenCore()); }
        catch { return UiaHelper.CollecterPeersVisuels(Owner); }
    }
}
