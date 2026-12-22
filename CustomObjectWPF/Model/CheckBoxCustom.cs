// CustomObjectWPF — CheckBoxCustom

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

/// <summary>
/// Case à cocher personnalisable (taille, espacement, crochet,
/// survol). Hérite de CheckBox : IsChecked, Checked/Unchecked,
/// bindings TwoWay et clavier (Espace) fonctionnent sans code
/// supplémentaire.
/// Template en XAML (Model/CheckBoxCustom.xaml, fusionné par
/// Themes/Generic.xaml, v59) : les parties nommées PART_...
/// sont le contrat du template (voir [TemplatePart] ci-dessous).
/// </summary>
[TemplatePart(Name = "PART_RootGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_ContentPanel", Type = typeof(StackPanel))]
[TemplatePart(Name = "PART_CheckBoxBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_OptionMark", Type = typeof(Path))]
[TemplatePart(Name = "PART_IndeterminateMark", Type = typeof(System.Windows.Shapes.Rectangle))]
[TemplatePart(Name = "PART_ContentPresenter", Type = typeof(GuardedContentPresenter))]
public class CheckBoxCustom : Controls.CheckBox
{

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new CheckBoxCustomAutomationPeer(this);

    // Le template vit en XAML (Model/CheckBoxCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur CheckBoxCustom pour que WPF trouve le style par défaut
    // dans le dictionnaire générique de la librairie.
    static CheckBoxCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(CheckBoxCustom),
            new FrameworkPropertyMetadata(typeof(CheckBoxCustom)));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(CheckBoxCustom));
    }
    // Bascule (clic, Espace, pair d'automatisation : les trois
    // passent par OnToggle). Correctif VAL-23 (journal StressTest
    // du 2026-12-04), même contrat que ToggleSwitchCustom (RA5.8) :
    // le OnToggle de base WPF envoie null vers false dans TOUS les
    // cas. En deux états, un IsChecked null posé par code
    // basculait donc vers false — un clic « décochait » une case
    // déjà décochée. Contrat de la librairie : en deux états,
    // null -> true ; en trois états, le cycle WPF établi est
    // préservé tel quel (false -> true -> null -> false, donc
    // null -> false). SetCurrentValue comme la base : un Binding
    // TwoWay survit.
    /// <summary>OnToggle().</summary>
    protected override void OnToggle()
    {
        bool? suivant = IsChecked == true
            ? IsThreeState ? (bool?)null : false
            : IsChecked == false
                ? true
                : IsThreeState ? (bool?)false : true;
        SetCurrentValue(IsCheckedProperty, suivant);
    }

    #region Dependency Properties

    /// <summary>Identifie la propriété de dépendance CornerRadius.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(CheckBoxCustom),
            new PropertyMetadata(new CornerRadius(3), null, CoerceCornerRadius));

    /// <summary>Identifie la propriété de dépendance BorderHover.</summary>
    public static readonly DependencyProperty BorderHoverProperty =
        DependencyProperty.Register(
            nameof(BorderHover),
            typeof(Brush),
            typeof(CheckBoxCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF2997DE")), null, FreezableHelper.CoercerPour(() => BorderHoverProperty)));

    /// <summary>
    /// Fond de la case au survol (rapport Samuel 2026-12-16).
    /// Null (défaut) = Background, aucun changement au survol.
    /// </summary>
    public static readonly DependencyProperty HoverBackgroundProperty =
        DependencyProperty.Register(
            nameof(HoverBackground),
            typeof(Brush),
            typeof(CheckBoxCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => HoverBackgroundProperty)));

    /// <summary>Identifie la propriété de dépendance CheckColor.</summary>
    public static readonly DependencyProperty CheckColorProperty =
        DependencyProperty.Register(
            nameof(CheckColor),
            typeof(Brush),
            typeof(CheckBoxCustom),
            new PropertyMetadata(Media.Brushes.Black, null, FreezableHelper.CoercerPour(() => CheckColorProperty)));

    /// <summary>
    /// Taille (côté, en px) de la case. Le crochet s'adapte automatiquement.
    /// </summary>
    public static readonly DependencyProperty BoxSizeProperty =
        DependencyProperty.Register(
            nameof(BoxSize),
            typeof(double),
            typeof(CheckBoxCustom),
            new PropertyMetadata(14.0, null, CoerceBoxSize));

    /// <summary>
    /// Espacement horizontal (en px) entre la case et le libellé.
    /// </summary>
    public static readonly DependencyProperty BoxSpacingProperty =
        DependencyProperty.Register(
            nameof(BoxSpacing),
            typeof(double),
            typeof(CheckBoxCustom),
            new PropertyMetadata(5.0, null, CoerceBoxSpacing));

    // Gardes géométriques : une taille ou un espacement non fini
    // (NaN / ±Infini, ex. : binding depuis des données) retombe
    // sur le défaut, un négatif sur 0 — avant, le binding de
    // template échouait en silence et le
    // DoubleToLeftMarginConverter levait sur Thickness(NaN).
    // CHANGEMENT DE COMPORTEMENT : BoxSize/BoxSpacing négatifs
    // ou non finis sont bornés au lieu d'être ignorés par le
    // moteur de binding (même motif que CoerceBarHeight).
    private static object CoerceBoxSize(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return BornesSecurite.TailleLayout(v, 14.0);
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
            typeof(CheckBoxCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonRadius.</summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(CheckBoxCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonColor.</summary>
    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(CheckBoxCustom),
            new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

    // Badge (pastille sur un coin, comme le Neon) : les 6 DPs sont
    // declares ici, le rendu est factorise dans BadgeHelper (Common.cs).
    /// <summary>Identifie la propriété de dépendance BadgeText.</summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(CheckBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgePosition.</summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(CheckBoxCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgeBackground.</summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(CheckBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBackgroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeForeground.</summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(CheckBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(CheckBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBorderBrushProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(CheckBoxCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged, CoerceBadgeBorderThickness));

    #endregion

    #region Propriétés

    /// <summary>CornerRadius.</summary>
    [Category("Apparence")]
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>BorderHover.</summary>
    [Category("Comportement")]
    public Brush BorderHover
    {
        get => (Brush)GetValue(BorderHoverProperty);
        set => SetValue(BorderHoverProperty, value);
    }

    /// <summary>HoverBackground : fond de la case au survol, null = Background.</summary>
    [Category("Apparence")]
    public Brush? HoverBackground
    {
        get => (Brush?)GetValue(HoverBackgroundProperty);
        set => SetValue(HoverBackgroundProperty, value);
    }

    /// <summary>CheckColor.</summary>
    [Category("Apparence")]
    public Brush CheckColor
    {
        get => (Brush)GetValue(CheckColorProperty);
        set => SetValue(CheckColorProperty, value);
    }

    /// <summary>Taille (côté, en px) de la case.</summary>
    [Category("Disposition")]
    [Description("Taille (côté, en px) de la case.")]
    public double BoxSize
    {
        get => (double)GetValue(BoxSizeProperty);
        set => SetValue(BoxSizeProperty, value);
    }

    /// <summary>Espacement horizontal (en px) entre la case et le libellé.</summary>
    [Category("Disposition")]
    [Description("Espacement horizontal (en px) entre la case et le libellé.")]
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

    /// <summary>
    /// Texte de la pastille de badge (ex. « 3 »). : "3"). null par defaut
    /// (pas de pastille) ; chaine vide = pastille sans texte (point).
    /// </summary>
    [Category("Badge")]
    [Description("Texte de la pastille de badge (ex. « 3 »).")]
    public string? BadgeText
    {
        get => (string?)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    /// <summary>
    /// Coin ou se pose la pastille. Defaut : TopRight.
    /// </summary>
    [Category("Badge")]
    [Description("Coin ou se pose la pastille.")]
    public BadgePosition BadgePosition
    {
        get => (BadgePosition)GetValue(BadgePositionProperty);
        set => SetValue(BadgePositionProperty, value);
    }

    /// <summary>
    /// Fond de la pastille. null par defaut = rouge vif #FFE53935
    /// (le look attendu d'un badge de notification).
    /// </summary>
    [Category("Badge")]
    [Description("Fond de la pastille.")]
    public Brush? BadgeBackground
    {
        get => (Brush?)GetValue(BadgeBackgroundProperty);
        set => SetValue(BadgeBackgroundProperty, value);
    }

    /// <summary>
    /// Couleur du texte de la pastille. null par defaut = blanc.
    /// </summary>
    [Category("Badge")]
    [Description("Couleur du texte de la pastille.")]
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

    /// <summary>NeonRadius.</summary>
    [Category("Néon")]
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

    /// <summary>CheckBoxCustom().</summary>
    public CheckBoxCustom()
    {
        // Animations v0.2.0 : branchement du moteur partagé
        // (pilote) — aucun effet visuel tant que les animations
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
        // clair). Cause trouvée : le style implicite WPF du CheckBox
        // pose Foreground = ControlTextBrush (noir) par un Setter,
        // et un Setter de Style bat l'héritage — le libellé restait
        // donc noir sur fond sombre, même avec
        // Foreground="ThemeForeground" sur la fenêtre.
        // SetResourceReference pose une référence DynamicResource
        // (niveau « valeur locale ») : elle bat le Setter du style
        // implicite et suit ThemeManager.ApplyTheme. Compromis
        // (RA5.4, dit franchement) : un attribut Foreground en XAML
        // reprend toujours le dessus (posé après le constructeur),
        // mais un Setter de Style ne le peut pas. Sans ThemeManager
        // (projet externe sans ApplyTheme), la clé manque : la
        // référence tomberait en UnsetValue et le Setter noir
        // reprendrait — noir sur fond sombre, illisible. Depuis la
        // v54, ThemeForegroundFallback pose alors un Binding sur le
        // Foreground de l'ancêtre Control le plus proche (la valeur
        // héritée effective) : le libellé suit la fenêtre, claire ou
        // sombre, et la référence au thème revient toute seule dès
        // qu'ApplyTheme est appelé. (La v44 avait retiré le SetValue
        // noir en pensant que l'héritage suffirait : il ne suffit
        // pas, voir ci-dessus.)
        _themeForeground = new ThemeForegroundFallback(this);
        // Bordure de la case par défaut : gris #FFABADB3, épaisseur
        // 1 (RA5.7, harmonisation RA5.8 avec les autres contrôles).
        // Avant, aucun défaut n'était posé : c'est le thème WPF du
        // CheckBox qui fournissait la bordure de la case (gris plus
        // foncé, même épaisseur). Posés en SetCurrentValue (RA5.3) :
        // un Style ou un attribut XAML reprend le dessus.
        SetCurrentValue(BorderBrushProperty, PinceauHelper.Gele("#FFABADB3"));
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
        if (d is CheckBoxCustom chk)
        {
            chk.RefreshNeon();
        }
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is CheckBoxCustom chk)
        {
            chk.RefreshBadge();
            if (e.Property == BadgeTextProperty)
                UiaHelper.LeverChangementStatutBadge(chk, e.OldValue as string, e.NewValue as string);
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

    // Garde géométrique des rayons (audit exhaustif 2026-12-05,
    // même garde que SliderCustom.CoerceCornerRadius, RA5.8) :
    // chaque coin non fini ou négatif devient 0.
    private static object CoerceCornerRadius(DependencyObject d, object baseValue)
    {
        if (baseValue is not CornerRadius r) return baseValue;
        return new CornerRadius(
            RayonSur(r.TopLeft), RayonSur(r.TopRight),
            RayonSur(r.BottomRight), RayonSur(r.BottomLeft));
    }

    private static double RayonSur(double rayon)
    {
        return Compat.EstFini(rayon) ? Compat.Borner(rayon, 0.0, BornesSecurite.TailleLayoutMax) : 0.0;
    }

    // Note : CheckColor et BorderHover sont des bindings dynamiques
    // dans le template XAML (Model/CheckBoxCustom.xaml) : aucun
    // callback n'a besoin de reconstruire quoi que ce soit.

    #endregion

    #region Néon (lueur sur la case, libellé net)

    // La lueur est appliquée sur la case ("PART_CheckBoxBorder"), pas sur le contrôle
    // entier : le libellé à côté reste net et lisible.
    private Border? _glowBox;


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
        _glowBox = GetTemplateChild("PART_CheckBoxBorder") as Border;
        TexteAfficheGarde.PoserSelecteurContenuGarde(
            GetTemplateChild("PART_ContentPresenter") as Controls.ContentPresenter);
        RefreshNeon();
        AttachBadge(GetTemplateChild("PART_ContentPanel") as Controls.StackPanel);
    }

    private void RefreshNeon()
    {
        if (_glowBox != null)
        {
            NeonHelper.ApplyEffect(_glowBox, Neon, NeonColor, NeonRadius);
            Effect = null;
        }
        else
        {
            NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
        }
    }

    #endregion

    #region Badge (pastille à côté du libellé)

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
    }

    #endregion

    #region Template

    // Le template vit en XAML (Model/CheckBoxCustom.xaml, v59) :
    // grille racine, panneau horizontal, case (PART_CheckBoxBorder)
    // + crochet (PART_OptionMark, opacité pilotée par le trigger
    // IsChecked), libellé (PART_ContentPresenter, marge BoxSpacing
    // via DoubleToLeftMarginConverter), survol BorderHover.

    #endregion
}

/// <summary>
/// Peer d'accessibilité (UIA) de <see cref="CheckBoxCustom"/> :
/// même contrat que le peer de base (motif Toggle), nom et
/// texte d'aide gardés — un peer ne doit jamais lever sur
/// un objet consommateur hostile (TPL-05) : le GetNameCore
/// de base passe par GetPlainText (Content.ToString() sans
/// garde d'un ContentControl) et LabeledBy (GetName du peer
/// étiquette), le GetHelpTextCore de base par le ToolTip
/// FrameworkElement et son GetPlainText. Repli gardé : les
/// valeurs posées par AutomationProperties, lues
/// directement.
/// </summary>
public class CheckBoxCustomAutomationPeer : CheckBoxAutomationPeer
{
    /// <summary>Crée le peer pour le contrôle donné.</summary>
    public CheckBoxCustomAutomationPeer(CheckBoxCustom owner) : base(owner) { }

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
        try { texte = (Owner as CheckBoxCustom)?.BadgeText; }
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
