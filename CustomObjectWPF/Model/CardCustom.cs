// CustomObjectWPF — CardCustom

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
/// Panneau "carte" : conteneur arrondi avec titre optionnel.
/// Utile pour structurer des sections (ex: panneau d'options).
/// Néon disponible comme sur les autres contrôles.
/// Le contenu suit le contrat ContentControl complet :
/// ContentTemplate, ContentTemplateSelector et
/// ContentStringFormat posés sur la carte sont transmis au
/// présentateur du template (correctif lot 2 v59).
/// Template en XAML (Model/CardCustom.xaml, fusionné par
/// Themes/Generic.xaml, v59) : les parties nommées PART_... sont
/// le contrat du template (voir [TemplatePart] ci-dessous).
/// </summary>
[TemplatePart(Name = "PART_RootGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_GlowBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_HeaderBand", Type = typeof(Border))]
[TemplatePart(Name = "PART_Title", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_ContentPresenter", Type = typeof(PresentateurContenuGarde))]
public class CardCustom : ContentControl
{
    // v59 : le template vit en XAML (Model/CardCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur CardCustom pour que WPF trouve le style par défaut
    // dans le dictionnaire générique de la librairie.
    static CardCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(CardCustom),
            new FrameworkPropertyMetadata(typeof(CardCustom)));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(CardCustom));
    }

    #region Dependency Properties

    /// <summary>Identifie la propriété de dépendance CornerRadius.</summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(CardCustom),
            new PropertyMetadata(new CornerRadius(0), null, CoerceCornerRadius));

    // Garde géométrique des rayons (X3, audit 2026-12-05 —
    // même garde que DividerCustom.CoerceCornerRadius, RA5.8) :
    // chaque coin non fini ou négatif devient 0.
    private static object CoerceCornerRadius(DependencyObject d, object baseValue)
    {
        if (baseValue is not CornerRadius r) return baseValue;
        return new CornerRadius(
            RayonSur(r.TopLeft), RayonSur(r.TopRight),
            RayonSur(r.BottomRight), RayonSur(r.BottomLeft));
    }

    private static double RayonSur(double rayon) =>
        double.IsFinite(rayon) ? Math.Clamp(rayon, 0.0, BornesSecurite.TailleLayoutMax) : 0.0;

    /// <summary>
    /// Lueur autour de la carte. Défaut : false (pas de lueur).
    /// </summary>
    /// <summary>
    /// Couleur du bandeau derrière le titre (ex. : une couleur vive
    /// pour un en-tête). null par défaut (pas de bandeau : le titre est
    /// sur le fond de la carte, comportement actuel). Le titre est
    /// décollé des bords du bandeau (12 px à gauche et à droite,
    /// v53, P18) : il ne touche plus la limite du fond d'en-tête.
    /// </summary>
    public static readonly DependencyProperty HeaderBackgroundProperty =
        DependencyProperty.Register(
            nameof(HeaderBackground),
            typeof(Brush),
            typeof(CardCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => HeaderBackgroundProperty)));

    /// <summary>Lueur autour de la carte.</summary>
    [Category("Apparence")]
    [Description("Lueur autour de la carte.")]
    public Brush? HeaderBackground
    {
        get => (Brush?)GetValue(HeaderBackgroundProperty);
        set => SetValue(HeaderBackgroundProperty, value);
    }

    /// <summary>Identifie la propriété de dépendance Neon.</summary>
    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(CardCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>
    /// Portée de la lueur (flou, en px). Défaut : 20.
    /// </summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(CardCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    /// <summary>
    /// Couleur de la lueur. Défaut : Cyan.
    /// </summary>
    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(CardCustom),
            new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

    // Badge (pastille sur un coin, comme le Neon) : les 6 DPs sont
    // declares ici, le rendu est factorise dans BadgeHelper (Common.cs).
    /// <summary>Identifie la propriété de dépendance BadgeText.</summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(CardCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgePosition.</summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(CardCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgeBackground.</summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(CardCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBackgroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeForeground.</summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(CardCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(CardCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBorderBrushProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(CardCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged, CoerceBadgeBorderThickness));
    // Coercition BadgeBorderThickness (fuzz équipe 4,
    // 2026-12-06) : harmonisée avec les contrôles frères déjà
    // coercés — le rendu bornait déjà (BadgeHelper), mais la
    // valeur effective restait 1e308/NaN.
    private static object CoerceBadgeBorderThickness(DependencyObject d, object baseValue)
        => baseValue is Thickness epaisseur ? BornesSecurite.EpaisseurBordureSure(epaisseur) : baseValue;

    /// <summary>Neon.</summary>
    [Category("Néon")]
    public bool Neon
    {
        get => (bool)GetValue(NeonProperty);
        set => SetValue(NeonProperty, value);
    }

    /// <summary>Portée de la lueur (flou, en px).</summary>
    [Category("Néon")]
    [Description("Portée de la lueur (flou, en px).")]
    public double NeonRadius
    {
        get => (double)GetValue(NeonRadiusProperty);
        set => SetValue(NeonRadiusProperty, value);
    }

    /// <summary>Couleur de la lueur.</summary>
    [Category("Néon")]
    [Description("Couleur de la lueur.")]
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

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is CardCustom card)
        {
            card.RefreshNeon();
        }
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is CardCustom card)
        {
            card.RefreshBadge();
            if (e.Property == BadgeTextProperty)
                UiaHelper.LeverChangementStatutBadge(card, e.OldValue as string, e.NewValue as string);
        }
    }

    /// <summary>
    /// Titre affiché en haut de la carte. Vide = pas de titre.
    /// </summary>
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(
            nameof(Title),
            typeof(string),
            typeof(CardCustom),
            new PropertyMetadata(string.Empty, null, CoerceTitle));

    // C4 (audit 2026-12-05) : Title null devient chaîne
    // vide — le trigger « titre vide » du template (qui
    // replie le bandeau) ne voit qu'un seul état « pas de
    // titre », et le wrapper string ne rend jamais null.
    private static object CoerceTitle(DependencyObject d, object baseValue) =>
        baseValue as string ?? string.Empty;

    /// <summary>
    /// Couleur du titre. null (défaut, C5 audit 2026-12-05)
    /// = Foreground de la carte (le titre suit le thème) ;
    /// avant, le défaut noir codé en dur restait noir sur
    /// carte sombre. Posée, elle prime (MultiBinding
    /// FirstNonNullBrush dans le template).
    /// </summary>
    public static readonly DependencyProperty TitleForegroundProperty =
        DependencyProperty.Register(
            nameof(TitleForeground),
            typeof(Brush),
            typeof(CardCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => TitleForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance TitleFontSize.</summary>
    public static readonly DependencyProperty TitleFontSizeProperty =
        DependencyProperty.Register(
            nameof(TitleFontSize),
            typeof(double),
            typeof(CardCustom),
            new PropertyMetadata(14.0, null, CoerceTitleFontSize));

    // Coercition (re-vérification cycle de vie/hostiles
    // 2026-12-06, harmonisation TabFontSize) : une taille de
    // police finie extrême (1e308) débordait la mesure du
    // texte en +Infini (Measure rejette) ; plafond 1024,
    // non fini ou <= 0 -> défaut 14.
    private static object CoerceTitleFontSize(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return double.IsFinite(v) && v > 0 ? Math.Min(v, 1024.0) : 14.0;
    }

    /// <summary>
    /// Graisse du titre. Défaut : SemiBold.
    /// </summary>
    public static readonly DependencyProperty TitleFontWeightProperty =
        DependencyProperty.Register(
            nameof(TitleFontWeight),
            typeof(FontWeight),
            typeof(CardCustom),
            new PropertyMetadata(FontWeights.SemiBold));

    #endregion

    #region Propriétés

    /// <summary>CornerRadius.</summary>
    [Category("Apparence")]
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Titre affiché en haut de la carte.</summary>
    [Category("Données")]
    [Description("Titre affiché en haut de la carte.")]
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>Couleur du titre. null (défaut) = Foreground de la carte.</summary>
    [Category("Apparence")]
    [Description("Couleur du titre. null (défaut) = Foreground de la carte.")]
    public Brush? TitleForeground
    {
        get => (Brush?)GetValue(TitleForegroundProperty);
        set => SetValue(TitleForegroundProperty, value);
    }

    /// <summary>TitleFontSize.</summary>
    [Category("Disposition")]
    public double TitleFontSize
    {
        get => (double)GetValue(TitleFontSizeProperty);
        set => SetValue(TitleFontSizeProperty, value);
    }

    /// <summary>Graisse du titre.</summary>
    [Category("Comportement")]
    [Description("Graisse du titre.")]
    public FontWeight TitleFontWeight
    {
        get => (FontWeight)GetValue(TitleFontWeightProperty);
        set => SetValue(TitleFontWeightProperty, value);
    }

    #endregion

    #region Constructeur

    // Foreground suit le thème, avec retombée lisible sans
    // thème (X2, audit 2026-12-05 : ThemeForegroundFallback,
    // Common.cs — même patron que CheckBoxCustom). Remplace
    // l'ancien SetValue(Foreground, Black) local : le texte
    // de la carte suit la fenêtre, claire ou sombre. Un
    // Foreground posé par le consommateur reprend le dessus.
    private readonly ThemeForegroundFallback _themeForeground;

    // X4 (audit 2026-12-05) : pinceau de bordure par défaut
    // partagé et gelé — une seule instance pour toutes les
    // cartes, au lieu d'un PinceauHelper.Gele par instance.
    private static readonly Brush BordureParDefaut = PinceauHelper.Gele("#FFABADB3");

    /// <summary>CardCustom().</summary>
    public CardCustom()
    {
        // Fond blanc par défaut : sans ça, la carte était
        // transparente (elle prenait la couleur du fond
        // derrière). Posé avec SetCurrentValue : un Style ou
        // une valeur en XAML reprend le dessus normalement.
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        _themeForeground = new ThemeForegroundFallback(this);
        // C1 (audit 2026-12-05) : une carte est un conteneur,
        // pas un arrêt Tab (même patron qu'ExpanderCustom et
        // DividerCustom) — sans ça, Tab s'arrêtait sur la
        // carte entière sans rien à y faire au clavier.
        Focusable = false;
        // Bordure par défaut (audit Bordure v58) : gris #FFABADB3,
        // épaisseur 1 (RA5.7, comme les autres contrôles). Avant,
        // aucun défaut n'était posé (BorderBrush null, épaisseur
        // 0) : la carte n'avait aucun contour visible tant que
        // l'application n'en posait pas un. Posés en
        // SetCurrentValue (RA5.3) : un Style ou un attribut XAML
        // reprend le dessus (BorderThickness="0" retire le contour).
        SetCurrentValue(BorderBrushProperty, BordureParDefaut);
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));
        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
    }
    /// <summary>Transfert inter-thread des DP héritées (FUZZ-01 itération 7b).</summary>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        FreezableHelper.TransfertHeriteSurChangement(this, e);
    }


    #endregion

    #region Néon (lueur derrière le contenu)

    // La lueur est appliquée sur le Border interne ("PART_GlowBorder"), PAS sur le
    // contrôle entier : le titre et le contenu restent nets (sinon ClearType
    // désactivé + flou).
    private Border? _glowBorder;
    // C7 : vrai quand le fallback pré-template a posé
    // l'effet Néon sur le contrôle lui-même.
    private bool _effectFallbackPose;

    // Accessibilité (v59 round 4, HORM-05) : ContentControl ne
    // fournit aucun peer (UIElement.OnCreateAutomationPeer rend
    // null, FrameworkElement ne le surcharge pas) — sans ce
    // surcharge, la carte est invisible pour un lecteur d'écran
    // (ses enfants restent atteignables, mais le regroupement et
    // le titre sont perdus). Même patron que ExpanderCustom.
    /// <summary>OnCreateAutomationPeer().</summary>
    protected override AutomationPeer OnCreateAutomationPeer() => new CardCustomAutomationPeer(this);


    // Retrait préventif du sélecteur gardé avant
    // l'arrivée d'un ContentTemplate consommateur
    // (re-vérification 2026-12-06, VAL-62) : ce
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
            TexteAfficheGarde.RetirerGardeAvantTemplate(GetTemplateChild("PART_ContentPresenter") as ContentPresenter);
        base.OnContentTemplateChanged(oldContentTemplate, newContentTemplate);
    }

    /// <summary>OnApplyTemplate().</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _themeForeground.Refresh();
        _glowBorder = GetTemplateChild("PART_GlowBorder") as Border;
        TexteAfficheGarde.PoserSelecteurContenuGarde(
            GetTemplateChild("PART_ContentPresenter") as ContentPresenter);
        RefreshNeon();
        AttachBadge(GetTemplateChild("PART_RootGrid") as Controls.Grid);
    }

    private void RefreshNeon()
    {
        if (_glowBorder != null)
        {
            NeonHelper.ApplyEffect(_glowBorder, Neon, NeonColor, NeonRadius);
            // C7 (audit 2026-12-05) : on ne retire l'effet du
            // contrôle que si le fallback l'y a posé — avant,
            // Effect = null effaçait aussi un Effect posé par
            // le consommateur. ClearValue restaure la valeur
            // de Style/défaut.
            if (_effectFallbackPose)
            {
                ClearValue(EffectProperty);
                _effectFallbackPose = false;
            }
        }
        else
        {
            // Template pas encore appliqué (constructeur) : fallback temporaire
            NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
            _effectFallbackPose = Neon;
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
        // La pastille est une pilule indépendante (CornerRadius
        // 1000) : elle ne reprend jamais le CornerRadius de la
        // carte, ni aucun autre effet de la carte.
        _badge.CornerRadius = new CornerRadius(1000);
        BadgeHelper.PositionBadge(_badge, BadgePosition);
    }

    #endregion

}

/// <summary>
/// Peer UIA de CardCustom (v59 round 4, HORM-05) : la carte est
/// un groupe nommé par son Title quand il est posé — un lecteur
/// d'écran annonce « Options, groupe » au lieu de traverser la
/// carte sans la voir. Les enfants ne sont pas filtrés
/// (FrameworkElementAutomationPeer les expose tels quels).
/// </summary>
public class CardCustomAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Crée le peer pour la carte donnée.</summary>
    public CardCustomAutomationPeer(CardCustom owner) : base(owner) { }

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
        try { pose = base.GetItemStatusCore(); }
        catch { /* repli badge ci-dessous */ }
        // Lecture DP gardée : un peer ne lève jamais
        // (appel hors thread d'interface = repli, pas
        // de renvoi synchrone pendant une lecture UIA).
        try { texte = (Owner as CardCustom)?.BadgeText; }
        catch { /* repli : aucun statut de badge */ }
        return UiaHelper.StatutBadge(Owner, texte, pose);
    }

    private CardCustom Controle => (CardCustom)Owner;

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(CardCustom);

    // Nom : AutomationProperties.Name, sinon l'étiquette
    // LabeledBy (gardée), sinon Title. L'ordre précédent
    // essayait d'abord le GetNameCore de base : pour un
    // ContentControl, GetPlainText rend Content.ToString()
    // — la carte était nommée par son contenu (le style par
    // défaut pose même Content="Card") et Title était
    // ignoré dès que le contenu rendait un texte (audit
    // UIA, équipe B). Un groupe se nomme par son titre,
    // comme GroupBox de base nomme par son Header.
    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        string nom = AutomationProperties.GetName(Controle);
        if (!string.IsNullOrEmpty(nom)) return nom;
        try
        {
            AutomationPeer? etiquette = AutomationProperties.GetLabeledBy(Controle) is { } elementEtiquette
                ? UIElementAutomationPeer.CreatePeerForElement(elementEtiquette) : null;
            string nomEtiquette = etiquette?.GetName() ?? string.Empty;
            if (!string.IsNullOrEmpty(nomEtiquette)) return nomEtiquette;
        }
        catch
        {
            // Étiquette hostile : repli Title ci-dessous.
        }
        return Controle.Title ?? string.Empty;
    }

    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        try { return base.GetHelpTextCore(); }
        catch { return AutomationProperties.GetHelpText(Controle) ?? string.Empty; }
    }

    // GetAccessKeyCore de base passe par
    // AccessKeyManager.GetAccessKeyCharacter, qui lève
    // l'événement AccessKeyPressed sur l'élément : le
    // handler du consommateur s'exécute pendant la lecture
    // UIA (audit UIA, équipe B) — un handler qui lève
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
        // Pastille Badge strictement Raw-only (UIA-12, run
        // 97c6278) : la marche de base la promeut en enfant
        // direct (les Grid/Border du template n'ont aucun
        // peer) — écartée des enfants, ItemStatus la porte.
        try { return UiaHelper.SansPastillesBadge(base.GetChildrenCore()); }
        catch { return UiaHelper.CollecterPeersVisuels(Controle); }
    }
}
