// CustomObjectWPF — MessageBoxCustom (nouveau v61)

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Media;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Controls = System.Windows.Controls;

namespace CustomObjectWPF.Model;

/// <summary>
/// Boîte de message qui suit le thème actif (nouveau v61) :
/// copie du MessageBox natif de WPF, avec la même API Show
/// (mêmes surcharges, mêmes énumérations natives
/// MessageBoxButton / MessageBoxImage / MessageBoxResult /
/// MessageBoxOptions — un remplacement mot pour mot : on
/// change « MessageBox.Show » en « MessageBoxCustom.Show » et
/// rien d'autre). Rien à définir pour suivre le thème : le
/// template lit les clés Theme* en DynamicResource, donc la
/// boîte suit le thème actif et bascule en direct si le
/// thème change pendant qu'elle est ouverte. Si on ne veut
/// pas ce thème, on prend le MessageBox natif ; si on veut
/// que ça suive le thème, on prend le custom. Les pinceaux
/// MessageBackground / MessageForeground / ButtonBackground /
/// ButtonForeground / ButtonBorderBrush permettent de
/// surcharger les couleurs sans imposer quoi que ce soit
/// (null = thème).
///
/// Comportements natifs reproduits : affichage modal centré
/// sur le propriétaire (propriétaire par défaut : fenêtre
/// active, sinon MainWindow, sinon sans propriétaire) ;
/// boutons OK / OKCancel / YesNo / YesNoCancel (énumération
/// WPF native) plus RetryCancel / AbortRetryIgnore /
/// CancelTryContinue (membres natifs net10 seulement,
/// absents en net6/net8 ; exposés en constantes
/// MessageBoxCustom.RetryCancel etc. aux valeurs Win32
/// castées, résultats = IDs Win32) ;
/// icônes None /
/// Information / Question / Warning / Error avec leurs sons
/// système ; bouton par défaut focalisé au départ et activé
/// par Entrée ; Échap = Cancel (ou No sans bouton Cancel,
/// None si OK seul ou AbortRetryIgnore) ; Ctrl+C copie
/// titre + texte + boutons au format natif ; options
/// RightAlign / RtlReading ; texte long borné puis défilable ;
/// UIA : fenêtre modale nommée par le titre, boutons
/// invocables ; texte PLAIN, jamais interprété (aucun
/// Markdown, aucun XAML). Appelable depuis un thread
/// d'arrière-plan (renvoi synchrone sur le thread
/// d'interface, voir RenvoiUI) ; réentrance bornée (16
/// boîtes imbriquées) ; aucun throw ne traverse Show vers
/// l'appelant sauf les exceptions d'arguments du natif
/// (texte ou propriétaire null, énumération invalide).
///
/// Écarts de parité assumés et documentés : le bouton X de
/// la fenêtre équivaut à Échap (le natif le désactive sans
/// bouton Cancel) ; aucun son pour l'icône None ;
/// ServiceNotification rend la boîte Topmost (approximation)
/// et DefaultDesktopOnly est ignoré (aucun équivalent WPF) ;
/// l'affichage du texte est borné à 50 000 caractères
/// (marqueur de troncature localisé ; Ctrl+C copie le texte
/// complet) pour qu'un texte hostile géant ne gèle jamais
/// l'interface ; pas de mnémoniques Alt sur les boutons ;
/// sans Application WPF, Show rend None avec un
/// TraceWarning au lieu d'afficher.
/// </summary>
[TemplatePart(Name = "PART_Border", Type = typeof(Border))]
[TemplatePart(Name = "PART_Root", Type = typeof(Grid))]
[TemplatePart(Name = "PART_IconHost", Type = typeof(Grid))]
[TemplatePart(Name = "PART_Scroll", Type = typeof(ScrollViewer))]
[TemplatePart(Name = "PART_MessageText", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_Button1", Type = typeof(ButtonCustom))]
[TemplatePart(Name = "PART_Button2", Type = typeof(ButtonCustom))]
[TemplatePart(Name = "PART_Button3", Type = typeof(ButtonCustom))]
public class MessageBoxCustom : Window
{
    // Bornes d'affichage (texte hostile géant : le rendu d'un
    // TextBlock de plusieurs millions de caractères gèle
    // l'interface — l'affichage est borné, le texte complet
    // reste copiable par Ctrl+C).
    private const int PlafondAffichageTexte = 50_000;
    private const int PlafondTitre = 512;
    private const int ProfondeurMax = 16;

    private static int _profondeur;

    private Border? _bordure;
    private Grid? _racine;
    private Grid? _icone;
    private ScrollViewer? _defilement;
    private TextBlock? _texte;
    private ButtonCustom?[] _boutons = new ButtonCustom?[3];
    // Journal 282 : le résultat vit d'abord dans un champ plain,
    // posé une seule fois (premier choix gagne). La DP Result
    // (lecture seule) le reflète pour le binding, mais aucun
    // chemin de fermeture (propriétaire fermé sans Closing,
    // Invoke UIA en file après fermeture forcée, exception de
    // la machinerie DialogCancel native après Close) ne peut
    // plus le perdre ni l'écraser : Show rend le champ.
    private MessageBoxResult _resultat = MessageBoxResult.None;
    private bool _resultatPose;
    private bool _affiche;
    private bool _modal;
    private DispatcherFrame? _cadre;

    // Pour le peer UIA (IWindowProvider.IsModal).
    internal bool EstModale => _modal && IsLoaded;
    private bool _sonJoue;

    static MessageBoxCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(MessageBoxCustom),
            new FrameworkPropertyMetadata(typeof(MessageBoxCustom)));
        // Transfert inter-thread des Freezables hérités
        // (FUZZ-01), comme les autres contrôles.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(MessageBoxCustom));
    }

    #region Ensembles de boutons hors énumération WPF

    // Journal 284 : les valeurs sont celles de Win32, pas
    // l'ordre de déclaration WPF — OK=0, OKCancel=1,
    // AbortRetryIgnore=2, YesNoCancel=3, YesNo=4,
    // RetryCancel=5, CancelTryContinue=6. Le lot MSGTHEME
    // avait supposé 2=YesNoCancel, 3=YesNo, 4=RetryCancel,
    // 5=AbortRetryIgnore : YesNo (4) affichait Retry/Cancel
    // (MSG-01 bouton Yes absent, MSG-02 focus sur Retry,
    // MSG-06 Invoke Yes introuvable), YesNoCancel (3)
    // affichait Yes/No sans Cancel. Les membres
    // AbortRetryIgnore/RetryCancel/CancelTryContinue
    // n'existent dans l'énumération WPF qu'à partir de
    // net10 ; la librairie cible aussi net6/net8 sans #if,
    // d'où les constantes castées, aux valeurs Win32 —
    // identiques aux membres natifs net10 quand ils existent.
    /// <summary>Boutons Retry/Cancel (valeur Win32 5, castée ; membre natif net10 seulement).</summary>
    public const MessageBoxButton RetryCancel = (MessageBoxButton)5;

    /// <summary>Boutons Abort/Retry/Ignore (valeur Win32 2, castée ; membre natif net10 seulement).</summary>
    public const MessageBoxButton AbortRetryIgnore = (MessageBoxButton)2;

    /// <summary>Boutons Cancel/TryAgain/Continue (valeur Win32 6, castée ; membre natif net10 seulement).</summary>
    public const MessageBoxButton CancelTryContinue = (MessageBoxButton)6;

    /// <summary>Résultat Abort (ID Win32 3, casté dans MessageBoxResult).</summary>
    public const MessageBoxResult Abort = (MessageBoxResult)3;

    /// <summary>Résultat Retry (ID Win32 4, casté dans MessageBoxResult).</summary>
    public const MessageBoxResult Retry = (MessageBoxResult)4;

    /// <summary>Résultat Ignore (ID Win32 5, casté dans MessageBoxResult).</summary>
    public const MessageBoxResult Ignore = (MessageBoxResult)5;

    /// <summary>Résultat TryAgain (ID Win32 10, casté dans MessageBoxResult).</summary>
    public const MessageBoxResult TryAgain = (MessageBoxResult)10;

    /// <summary>Résultat Continue (ID Win32 11, casté dans MessageBoxResult).</summary>
    public const MessageBoxResult Continue = (MessageBoxResult)11;

    #endregion

    /// <summary>Crée une boîte vide (à configurer puis ShowModal, ou utiliser les Show statiques).</summary>
    public MessageBoxCustom()
    {
        // Bornes de taille relatives à la zone de travail :
        // croissance bornée puis défilement (le natif laisse
        // la boîte déborder l'écran sur un texte très long).
        Rect zone = SystemParameters.WorkArea;
        MaxWidth = Math.Max(320, Math.Min(900, zone.Width * 0.9));
        MaxHeight = Math.Max(200, zone.Height * 0.9);
        PreviewKeyDown += SurToucheApercu;
        Loaded += SurCharge;
        Closing += SurFermeture;
        // Journal 282 (MSG-03) : Closing n'est PAS levé quand le
        // propriétaire ferme la boîte possédée (doc Microsoft
        // Window.Closing) — Closed l'est, et ShowModal repose
        // le résultat d'Échap après ShowDialog par ceinture.
        Closed += SurFermetureDefinitive;
    }

    #region Dependency Properties

    /// <summary>Texte du message (PLAIN, jamais interprété). Défaut : "".</summary>
    public static readonly DependencyProperty MessageTextProperty =
        DependencyProperty.Register(
            nameof(MessageText),
            typeof(string),
            typeof(MessageBoxCustom),
            new PropertyMetadata("", SurContenuChange, CoerceTexte));

    /// <summary>Texte du message (PLAIN, jamais interprété).</summary>
    [Category("Message")]
    [Description("Texte du message (PLAIN, jamais interprété).")]
    public string MessageText
    {
        get => (string)GetValue(MessageTextProperty);
        set => SetValue(MessageTextProperty, value);
    }

    /// <summary>Boutons affichés (énumération native). Défaut : OK.</summary>
    public static readonly DependencyProperty ButtonsProperty =
        DependencyProperty.Register(
            nameof(Buttons),
            typeof(MessageBoxButton),
            typeof(MessageBoxCustom),
            new PropertyMetadata(MessageBoxButton.OK, SurContenuChange));

    /// <summary>Boutons affichés (énumération native).</summary>
    [Category("Message")]
    [Description("Boutons affichés (énumération native).")]
    public MessageBoxButton Buttons
    {
        get => (MessageBoxButton)GetValue(ButtonsProperty);
        set => SetValue(ButtonsProperty, value);
    }

    /// <summary>Icône affichée et son système associé (énumération native). Défaut : None.</summary>
    public static readonly DependencyProperty MessageIconProperty =
        DependencyProperty.Register(
            nameof(MessageIcon),
            typeof(MessageBoxImage),
            typeof(MessageBoxCustom),
            new PropertyMetadata(MessageBoxImage.None, SurContenuChange));

    /// <summary>Icône affichée et son système associé (énumération native).</summary>
    [Category("Message")]
    [Description("Icône affichée et son système associé (énumération native).")]
    public MessageBoxImage MessageIcon
    {
        get => (MessageBoxImage)GetValue(MessageIconProperty);
        set => SetValue(MessageIconProperty, value);
    }

    /// <summary>Bouton par défaut (focalisé, activé par Entrée). None = premier bouton. Défaut : None.</summary>
    public static readonly DependencyProperty DefaultResultProperty =
        DependencyProperty.Register(
            nameof(DefaultResult),
            typeof(MessageBoxResult),
            typeof(MessageBoxCustom),
            new PropertyMetadata(MessageBoxResult.None, SurContenuChange));

    /// <summary>Bouton par défaut (focalisé, activé par Entrée). None = premier bouton.</summary>
    [Category("Message")]
    [Description("Bouton par défaut (focalisé, activé par Entrée). None = premier bouton.")]
    public MessageBoxResult DefaultResult
    {
        get => (MessageBoxResult)GetValue(DefaultResultProperty);
        set => SetValue(DefaultResultProperty, value);
    }

    /// <summary>Options d'affichage (énumération native : RightAlign, RtlReading...). Défaut : None.</summary>
    public static readonly DependencyProperty OptionsProperty =
        DependencyProperty.Register(
            nameof(Options),
            typeof(MessageBoxOptions),
            typeof(MessageBoxCustom),
            new PropertyMetadata(MessageBoxOptions.None, SurContenuChange));

    /// <summary>Options d'affichage (énumération native : RightAlign, RtlReading...).</summary>
    [Category("Message")]
    [Description("Options d'affichage (énumération native : RightAlign, RtlReading...).")]
    public MessageBoxOptions Options
    {
        get => (MessageBoxOptions)GetValue(OptionsProperty);
        set => SetValue(OptionsProperty, value);
    }

    /// <summary>Fond de la boîte. Null (défaut) = ThemeBackground du thème actif.</summary>
    public static readonly DependencyProperty MessageBackgroundProperty =
        DependencyProperty.Register(
            nameof(MessageBackground),
            typeof(Brush),
            typeof(MessageBoxCustom),
            new PropertyMetadata(null, SurPinceauChange, FreezableHelper.CoercerPour(() => MessageBackgroundProperty)));

    /// <summary>Fond de la boîte. Null = thème actif.</summary>
    [Category("Apparence")]
    [Description("Fond de la boîte. Null = ThemeBackground du thème actif.")]
    public Brush? MessageBackground
    {
        get => (Brush?)GetValue(MessageBackgroundProperty);
        set => SetValue(MessageBackgroundProperty, value);
    }

    /// <summary>Couleur du texte du message. Null (défaut) = ThemeForeground.</summary>
    public static readonly DependencyProperty MessageForegroundProperty =
        DependencyProperty.Register(
            nameof(MessageForeground),
            typeof(Brush),
            typeof(MessageBoxCustom),
            new PropertyMetadata(null, SurPinceauChange, FreezableHelper.CoercerPour(() => MessageForegroundProperty)));

    /// <summary>Couleur du texte du message. Null = thème actif.</summary>
    [Category("Apparence")]
    [Description("Couleur du texte du message. Null = ThemeForeground du thème actif.")]
    public Brush? MessageForeground
    {
        get => (Brush?)GetValue(MessageForegroundProperty);
        set => SetValue(MessageForegroundProperty, value);
    }

    /// <summary>Fond des boutons. Null (défaut) = ThemeSurface.</summary>
    public static readonly DependencyProperty ButtonBackgroundProperty =
        DependencyProperty.Register(
            nameof(ButtonBackground),
            typeof(Brush),
            typeof(MessageBoxCustom),
            new PropertyMetadata(null, SurPinceauChange, FreezableHelper.CoercerPour(() => ButtonBackgroundProperty)));

    /// <summary>Fond des boutons. Null = thème actif.</summary>
    [Category("Apparence")]
    [Description("Fond des boutons. Null = ThemeSurface du thème actif.")]
    public Brush? ButtonBackground
    {
        get => (Brush?)GetValue(ButtonBackgroundProperty);
        set => SetValue(ButtonBackgroundProperty, value);
    }

    /// <summary>Couleur du texte des boutons. Null (défaut) = ThemeForeground.</summary>
    public static readonly DependencyProperty ButtonForegroundProperty =
        DependencyProperty.Register(
            nameof(ButtonForeground),
            typeof(Brush),
            typeof(MessageBoxCustom),
            new PropertyMetadata(null, SurPinceauChange, FreezableHelper.CoercerPour(() => ButtonForegroundProperty)));

    /// <summary>Couleur du texte des boutons. Null = thème actif.</summary>
    [Category("Apparence")]
    [Description("Couleur du texte des boutons. Null = ThemeForeground du thème actif.")]
    public Brush? ButtonForeground
    {
        get => (Brush?)GetValue(ButtonForegroundProperty);
        set => SetValue(ButtonForegroundProperty, value);
    }

    /// <summary>Bordure des boutons. Null (défaut) = ThemeBorder.</summary>
    public static readonly DependencyProperty ButtonBorderBrushProperty =
        DependencyProperty.Register(
            nameof(ButtonBorderBrush),
            typeof(Brush),
            typeof(MessageBoxCustom),
            new PropertyMetadata(null, SurPinceauChange, FreezableHelper.CoercerPour(() => ButtonBorderBrushProperty)));

    /// <summary>Bordure des boutons. Null = thème actif.</summary>
    [Category("Apparence")]
    [Description("Bordure des boutons. Null = ThemeBorder du thème actif.")]
    public Brush? ButtonBorderBrush
    {
        get => (Brush?)GetValue(ButtonBorderBrushProperty);
        set => SetValue(ButtonBorderBrushProperty, value);
    }

    /// <summary>Langue des libellés de boutons (FR/EN/DE/ES). Vide (défaut) = culture de l'application.</summary>
    public static readonly DependencyProperty UiLanguageProperty =
        DependencyProperty.Register(
            nameof(UiLanguage),
            typeof(string),
            typeof(MessageBoxCustom),
            new PropertyMetadata("", SurContenuChange, CoerceTexte));

    /// <summary>Langue des libellés de boutons (FR/EN/DE/ES). Vide = culture de l'application.</summary>
    [Category("Message")]
    [Description("Langue des libellés de boutons (FR/EN/DE/ES). Vide = culture de l'application.")]
    public string UiLanguage
    {
        get => (string)GetValue(UiLanguageProperty);
        set => SetValue(UiLanguageProperty, value);
    }

    private static readonly DependencyPropertyKey ResultPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(Result),
            typeof(MessageBoxResult),
            typeof(MessageBoxCustom),
            new PropertyMetadata(MessageBoxResult.None));

    /// <summary>Identifie la propriété de dépendance Result (lecture seule).</summary>
    public static readonly DependencyProperty ResultProperty = ResultPropertyKey.DependencyProperty;

    /// <summary>Résultat de la boîte (bouton choisi, ou le résultat d'Échap). Lecture seule.</summary>
    public MessageBoxResult Result => _resultatPose ? _resultat : (MessageBoxResult)GetValue(ResultProperty);

    private static object CoerceTexte(DependencyObject d, object baseValue)
        => baseValue as string ?? "";

    private static void SurContenuChange(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is MessageBoxCustom boite) boite.RafraichirContenu();
    }

    private static void SurPinceauChange(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is MessageBoxCustom boite) boite.RafraichirPinceaux();
    }

    #endregion

    #region Show (miroir du natif)

    /// <summary>Affiche un message (bouton OK). Miroir de MessageBox.Show(string).</summary>
    public static MessageBoxResult Show(string messageBoxText)
        => ShowCore(null, false, messageBoxText, "", MessageBoxButton.OK, MessageBoxImage.None, MessageBoxResult.None, MessageBoxOptions.None, null);

    /// <summary>Affiche un message avec titre. Miroir de MessageBox.Show(string, string).</summary>
    public static MessageBoxResult Show(string messageBoxText, string caption)
        => ShowCore(null, false, messageBoxText, caption, MessageBoxButton.OK, MessageBoxImage.None, MessageBoxResult.None, MessageBoxOptions.None, null);

    /// <summary>Affiche un message avec titre et boutons. Miroir du natif.</summary>
    public static MessageBoxResult Show(string messageBoxText, string caption, MessageBoxButton button)
        => ShowCore(null, false, messageBoxText, caption, button, MessageBoxImage.None, MessageBoxResult.None, MessageBoxOptions.None, null);

    /// <summary>Affiche un message avec titre, boutons et icône. Miroir du natif.</summary>
    public static MessageBoxResult Show(string messageBoxText, string caption, MessageBoxButton button, MessageBoxImage icon)
        => ShowCore(null, false, messageBoxText, caption, button, icon, MessageBoxResult.None, MessageBoxOptions.None, null);

    /// <summary>Affiche un message avec titre, boutons, icône et bouton par défaut. Miroir du natif.</summary>
    public static MessageBoxResult Show(string messageBoxText, string caption, MessageBoxButton button, MessageBoxImage icon, MessageBoxResult defaultResult)
        => ShowCore(null, false, messageBoxText, caption, button, icon, defaultResult, MessageBoxOptions.None, null);

    /// <summary>Affiche un message complet (titre, boutons, icône, bouton par défaut, options). Miroir du natif.</summary>
    public static MessageBoxResult Show(string messageBoxText, string caption, MessageBoxButton button, MessageBoxImage icon, MessageBoxResult defaultResult, MessageBoxOptions options)
        => ShowCore(null, false, messageBoxText, caption, button, icon, defaultResult, options, null);

    /// <summary>Affiche un message centré sur le propriétaire. Miroir du natif.</summary>
    public static MessageBoxResult Show(Window owner, string messageBoxText)
        => ShowCore(owner, true, messageBoxText, "", MessageBoxButton.OK, MessageBoxImage.None, MessageBoxResult.None, MessageBoxOptions.None, null);

    /// <summary>Affiche un message avec titre, centré sur le propriétaire. Miroir du natif.</summary>
    public static MessageBoxResult Show(Window owner, string messageBoxText, string caption)
        => ShowCore(owner, true, messageBoxText, caption, MessageBoxButton.OK, MessageBoxImage.None, MessageBoxResult.None, MessageBoxOptions.None, null);

    /// <summary>Affiche un message avec titre et boutons, centré sur le propriétaire. Miroir du natif.</summary>
    public static MessageBoxResult Show(Window owner, string messageBoxText, string caption, MessageBoxButton button)
        => ShowCore(owner, true, messageBoxText, caption, button, MessageBoxImage.None, MessageBoxResult.None, MessageBoxOptions.None, null);

    /// <summary>Affiche un message avec titre, boutons et icône, centré sur le propriétaire. Miroir du natif.</summary>
    public static MessageBoxResult Show(Window owner, string messageBoxText, string caption, MessageBoxButton button, MessageBoxImage icon)
        => ShowCore(owner, true, messageBoxText, caption, button, icon, MessageBoxResult.None, MessageBoxOptions.None, null);

    /// <summary>Affiche un message avec titre, boutons, icône et bouton par défaut, centré sur le propriétaire. Miroir du natif.</summary>
    public static MessageBoxResult Show(Window owner, string messageBoxText, string caption, MessageBoxButton button, MessageBoxImage icon, MessageBoxResult defaultResult)
        => ShowCore(owner, true, messageBoxText, caption, button, icon, defaultResult, MessageBoxOptions.None, null);

    /// <summary>Affiche un message complet, centré sur le propriétaire. Miroir du natif.</summary>
    public static MessageBoxResult Show(Window owner, string messageBoxText, string caption, MessageBoxButton button, MessageBoxImage icon, MessageBoxResult defaultResult, MessageBoxOptions options)
        => ShowCore(owner, true, messageBoxText, caption, button, icon, defaultResult, options, null);

    /// <summary>
    /// Affiche un message complet avec un rappel de
    /// personnalisation (pinceaux, UiLanguage...) appliqué à
    /// la boîte avant l'affichage. Hors miroir natif : c'est
    /// la porte de surcharge des propriétés sans imposer de
    /// thème. Un rappel qui lève est tracé et ignoré (la
    /// boîte s'affiche quand même).
    /// </summary>
    public static MessageBoxResult Show(Window? owner, string messageBoxText, string caption, MessageBoxButton button, MessageBoxImage icon, MessageBoxResult defaultResult, MessageBoxOptions options, Action<MessageBoxCustom>? configure)
        => ShowCore(owner, owner != null, messageBoxText, caption, button, icon, defaultResult, options, configure);

    /// <summary>
    /// Affiche cette boîte en modal et rend son résultat
    /// (équivalent instance des Show statiques).
    /// </summary>
    public MessageBoxResult ShowModal()
    {
        if (_modal) return _resultat;
        _affiche = true;
        _modal = true;
        // Journal 286 (MSG-03 Gel, MSG-07 15/16, DRP-06 et
        // SEC-26 en anomalie shard-1) : ShowDialog ne rendait
        // JAMAIS la main quand le proprietaire fermait pendant
        // l'affichage. Le chien de garde du harnais a appele
        // Close() sur la boite a 10 s sans effet, la tache du
        // scenario a ete abandonnee a 56 s, et le cadre modal
        // interne de ShowDialog est reste sur la pile : les
        // scenarios suivants du shard ont tourne dans cette
        // pompe zombie, fenetre du harnais toujours desactivee
        // par la modalite (d'ou les depots natifs DRP-06/SEC-26
        // refuses par les TextBox/RichTextBox natifs desactives)
        // et _profondeur jamais decremente (MSG-07 borne a 15).
        // Ecouter le Closed du proprietaire (lot 250) ne suffit
        // pas : la fermeture en cascade detruit la boite sans
        // sortir le cadre interne de ShowDialog.
        // Mecanisme remplace, semantique conservee : boucle
        // modale propre a la librairie — Show() + desactivation
        // des autres fenetres (parite ShowDialog) + cadre
        // DispatcherFrame dont la sortie est pilotee par le
        // Closed de la boite elle-meme (SurFermetureDefinitive)
        // et par le Closed du proprietaire (fermeture de la
        // boite, resultat d'Echap, premier choix gagne).
        // Aucun cadre zombie possible : la sortie ne depend
        // plus de la machinerie interne de ShowDialog.
        // Consequence assumee : DialogResult n'est pas pose
        // (il n'existe que pour ShowDialog) ; le resultat est
        // celui de Show/ShowModal/Result, comme avant.
        Window? proprietaire = Owner;
        if (proprietaire != null && !ReferenceEquals(proprietaire, this))
            proprietaire.Closed += SurProprietaireFerme;
        var desactivees = new List<Window>();
        var cadre = new DispatcherFrame();
        _cadre = cadre;
        try
        {
            if (Application.Current != null)
            {
                foreach (Window fenetre in Application.Current.Windows)
                {
                    if (!ReferenceEquals(fenetre, this) && fenetre.IsEnabled)
                    {
                        fenetre.IsEnabled = false;
                        desactivees.Add(fenetre);
                    }
                }
            }
            if (!IsLoaded) Show();
            else Activate();
            // Un handler Loaded/Activated a pu fermer la boite
            // pendant Show() : ne pas pousser un cadre mort.
            if (IsLoaded) Dispatcher.PushFrame(cadre);
        }
        finally
        {
            _cadre = null;
            _modal = false;
            if (proprietaire != null)
                proprietaire.Closed -= SurProprietaireFerme;
            foreach (Window fenetre in desactivees)
            {
                try { if (fenetre.IsLoaded) fenetre.IsEnabled = true; }
                catch { /* fenetre fermee entre-temps : rien a restaurer */ }
            }
            PoserResultatEchapSiAbsent();
        }
        return _resultat;
    }

    private void SurProprietaireFerme(object? sender, EventArgs e)
    {
        PoserResultatEchapSiAbsent();
        try { Close(); }
        catch (InvalidOperationException) { /* déjà fermée */ }
    }

    private static MessageBoxResult ShowCore(Window? owner, bool ownerExplicite, string messageBoxText, string? caption,
        MessageBoxButton button, MessageBoxImage icon, MessageBoxResult defaultResult, MessageBoxOptions options,
        Action<MessageBoxCustom>? configure)
    {
        // Exceptions d'arguments du natif : relancées telles
        // quelles (seules exceptions qui traversent Show).
        ArgumentNullException.ThrowIfNull(messageBoxText);
        if (ownerExplicite) ArgumentNullException.ThrowIfNull(owner);
        ValiderArguments(button, icon, defaultResult, options);

        return RenvoiUI.Executer(Application.Current?.Dispatcher,
            () => ShowCoreUI(owner, ownerExplicite, messageBoxText, caption ?? "", button, icon, defaultResult, options, configure),
            MessageBoxResult.None, "MessageBoxCustom.Show");
    }

    private static MessageBoxResult ShowCoreUI(Window? owner, bool ownerExplicite, string texte, string titre,
        MessageBoxButton button, MessageBoxImage icon, MessageBoxResult defaultResult, MessageBoxOptions options,
        Action<MessageBoxCustom>? configure)
    {
        if (Application.Current == null)
        {
            Trace.TraceWarning("MessageBoxCustom.Show : aucune Application WPF — boîte non affichée, résultat None.");
            return MessageBoxResult.None;
        }
        if (_profondeur >= ProfondeurMax)
        {
            Trace.TraceWarning("MessageBoxCustom.Show : réentrance bornée à {0} boîtes imbriquées — appel refusé, résultat None.", ProfondeurMax);
            return MessageBoxResult.None;
        }

        MessageBoxCustom? boite = null;
        _profondeur++;
        try
        {
            boite = new MessageBoxCustom
            {
                MessageText = texte,
                Buttons = button,
                MessageIcon = icon,
                DefaultResult = defaultResult,
                Options = options,
            };
            boite.Title = Tronquer(titre, PlafondTitre);
            Window? proprietaire = ResoudreProprietaire(owner, ownerExplicite, boite);
            if (proprietaire != null)
            {
                // Icône de l'app : celle du propriétaire (barre
                // de titre / Alt+Tab), rapport Samuel 2026-12-16.
                try { boite.Icon = proprietaire.Icon; } catch { /* icône illisible : défaut */ }
                try
                {
                    boite.Owner = proprietaire;
                    boite.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                }
                catch (InvalidOperationException)
                {
                    // Propriétaire jamais affiché ou déjà fermé :
                    // repli sans propriétaire (pas de crash).
                    boite.Owner = null;
                    boite.WindowStartupLocation = WindowStartupLocation.CenterScreen;
                }
            }
            else
            {
                boite.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }
            if ((options & MessageBoxOptions.ServiceNotification) != 0)
                boite.Topmost = true;
            if (configure != null)
            {
                try { configure(boite); }
                catch (Exception ex)
                {
                    Trace.TraceWarning("MessageBoxCustom.Show : le rappel de personnalisation a levé {0} : {1} — ignoré, la boîte s'affiche.", ex.GetType().Name, ex.Message);
                }
            }
            return boite.ShowModal();
        }
        catch (Exception ex)
        {
            // Journal 282 : une exception de la machinerie de
            // fermeture APRÈS le choix (commande DialogCancel
            // native, Invoke en file sur boîte fermée) ne doit
            // jamais jeter le résultat déjà posé — seul un échec
            // avant tout affichage rend None.
            Trace.TraceWarning("MessageBoxCustom.Show : échec d'affichage ({0} : {1}).", ex.GetType().Name, ex.Message);
            try { boite?.Close(); } catch { /* déjà fermée */ }
            if (boite != null && boite._affiche)
            {
                boite.PoserResultatEchapSiAbsent();
                return boite._resultat;
            }
            return MessageBoxResult.None;
        }
        finally
        {
            _profondeur--;
        }
    }

    private static Window? ResoudreProprietaire(Window? owner, bool ownerExplicite, MessageBoxCustom boite)
    {
        if (ownerExplicite && owner != null && owner.IsLoaded)
            return owner;
        Application? app = Application.Current;
        if (app == null) return null;
        Window? active = null;
        Window? premiere = null;
        foreach (Window fenetre in app.Windows)
        {
            if (ReferenceEquals(fenetre, boite) || !fenetre.IsLoaded) continue;
            premiere ??= fenetre;
            if (fenetre.IsActive) { active = fenetre; break; }
        }
        if (active != null) return active;
        if (app.MainWindow != null && app.MainWindow.IsLoaded && !ReferenceEquals(app.MainWindow, boite))
            return app.MainWindow;
        return premiere;
    }

    private static void ValiderArguments(MessageBoxButton button, MessageBoxImage icon, MessageBoxResult defaultResult, MessageBoxOptions options)
    {
        MessageBoxResult[] ensemble = EnsembleBoutons(button)
            ?? throw new InvalidEnumArgumentException(nameof(button), (int)button, typeof(MessageBoxButton));
        if (icon is not (MessageBoxImage.None or MessageBoxImage.Hand or MessageBoxImage.Question
            or MessageBoxImage.Exclamation or MessageBoxImage.Asterisk))
            throw new InvalidEnumArgumentException(nameof(icon), (int)icon, typeof(MessageBoxImage));
        const MessageBoxOptions masque = MessageBoxOptions.ServiceNotification | MessageBoxOptions.DefaultDesktopOnly
            | MessageBoxOptions.RightAlign | MessageBoxOptions.RtlReading;
        if ((options & ~masque) != 0)
            throw new InvalidEnumArgumentException(nameof(options), (int)options, typeof(MessageBoxOptions));
        if ((options & MessageBoxOptions.ServiceNotification) != 0
            && (options & MessageBoxOptions.DefaultDesktopOnly) != 0)
            throw new ArgumentException("ServiceNotification et DefaultDesktopOnly ne se combinent pas.", nameof(options));
        if (defaultResult != MessageBoxResult.None && Array.IndexOf(ensemble, defaultResult) < 0)
            throw new InvalidEnumArgumentException(nameof(defaultResult), (int)defaultResult, typeof(MessageBoxResult));
    }

    // Valeurs Win32 (journal 284, voir constantes) :
    // 0 OK, 1 OKCancel, 2 AbortRetryIgnore, 3 YesNoCancel,
    // 4 YesNo, 5 RetryCancel, 6 CancelTryContinue.
    private static MessageBoxResult[]? EnsembleBoutons(MessageBoxButton button) => (int)button switch
    {
        0 => new[] { MessageBoxResult.OK },
        1 => new[] { MessageBoxResult.OK, MessageBoxResult.Cancel },
        2 => new[] { Abort, Retry, Ignore },
        3 => new[] { MessageBoxResult.Yes, MessageBoxResult.No, MessageBoxResult.Cancel },
        4 => new[] { MessageBoxResult.Yes, MessageBoxResult.No },
        5 => new[] { Retry, MessageBoxResult.Cancel },
        6 => new[] { MessageBoxResult.Cancel, TryAgain, Continue },
        _ => null,
    };

    // Résultat d'Échap (et du bouton X) : Cancel s'il existe,
    // sinon No, sinon None (OK seul, AbortRetryIgnore).
    private static MessageBoxResult ResultatEchap(MessageBoxResult[] ensemble)
    {
        if (Array.IndexOf(ensemble, MessageBoxResult.Cancel) >= 0) return MessageBoxResult.Cancel;
        if (Array.IndexOf(ensemble, MessageBoxResult.No) >= 0) return MessageBoxResult.No;
        return MessageBoxResult.None;
    }

    private static MessageBoxResult ResultatDefaut(MessageBoxResult[] ensemble, MessageBoxResult demande)
        => demande != MessageBoxResult.None && Array.IndexOf(ensemble, demande) >= 0 ? demande : ensemble[0];

    #endregion

    #region Template et contenu

    /// <inheritdoc/>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _bordure = GetTemplateChild("PART_Border") as Border;
        _racine = GetTemplateChild("PART_Root") as Grid;
        _icone = GetTemplateChild("PART_IconHost") as Grid;
        _defilement = GetTemplateChild("PART_Scroll") as ScrollViewer;
        _texte = GetTemplateChild("PART_MessageText") as TextBlock;
        for (int i = 0; i < 3; i++)
        {
            if (_boutons[i] != null) _boutons[i]!.Click -= SurClicBouton;
            _boutons[i] = GetTemplateChild($"PART_Button{i + 1}") as ButtonCustom;
            if (_boutons[i] != null) _boutons[i]!.Click += SurClicBouton;
        }
        RafraichirContenu();
        RafraichirPinceaux();
    }

    // Journal 283 : les pinceaux du template étaient des
    // MultiBinding FirstNonNullBrush dont le 2e Binding avait
    // Source="{DynamicResource Theme*}" — illégal (la cible
    // Binding.Source n'est pas une DependencyProperty,
    // DynamicResourceExtension.ProvideValue lève) : le
    // template levait à chaque instanciation, ShowDialog
    // échouait avant Loaded, le catch de ShowCoreUI rendait
    // le résultat d'Échap et la boîte ne s'affichait jamais.
    // Même sémantique posée en code : surcharge si posée,
    // sinon référence dynamique au thème (suit les bascules
    // boîte ouverte), sinon repli clair si aucun thème n'a
    // jamais été appliqué.
    private static readonly Brush RepliFond = Geler(new SolidColorBrush(Color.FromRgb(0xFF, 0xFF, 0xFF)));
    private static readonly Brush RepliTexte = Geler(new SolidColorBrush(Color.FromRgb(0x00, 0x00, 0x00)));
    private static readonly Brush RepliSurface = Geler(new SolidColorBrush(Color.FromRgb(0xF2, 0xF2, 0xF2)));
    private static readonly Brush RepliBordure = Geler(new SolidColorBrush(Color.FromRgb(0xCC, 0xCC, 0xCC)));

    private static Brush Geler(Brush pinceau)
    {
        if (pinceau.CanFreeze) pinceau.Freeze();
        return pinceau;
    }

    private void RafraichirPinceaux()
    {
        AppliquerPinceau(_bordure, Border.BackgroundProperty, MessageBackground, ThemeManager.BackgroundKey, RepliFond);
        AppliquerPinceau(_texte, TextBlock.ForegroundProperty, MessageForeground, ThemeManager.ForegroundKey, RepliTexte);
        foreach (ButtonCustom? bouton in _boutons)
        {
            AppliquerPinceau(bouton, Controls.Control.BackgroundProperty, ButtonBackground, ThemeManager.SurfaceKey, RepliSurface);
            AppliquerPinceau(bouton, Controls.Control.ForegroundProperty, ButtonForeground, ThemeManager.ForegroundKey, RepliTexte);
            AppliquerPinceau(bouton, Controls.Control.BorderBrushProperty, ButtonBorderBrush, ThemeManager.BorderKey, RepliBordure);
        }
    }

    private void AppliquerPinceau(FrameworkElement? cible, DependencyProperty propriete,
        Brush? surcharge, string cleTheme, Brush repli)
    {
        if (cible == null) return;
        if (surcharge != null) cible.SetValue(propriete, surcharge);
        else if (TryFindResource(cleTheme) is Brush) cible.SetResourceReference(propriete, cleTheme);
        else cible.SetValue(propriete, repli);
    }

    // Thème appliqué pour la première fois boîte ouverte
    // (repli clair posé à l'ouverture) : reposer les
    // pinceaux pour passer en référence dynamique. Abonné
    // au Loaded, désabonné au Closed — jamais de rétention
    // par l'événement statique pour une boîte non montrée.
    private void SurThemeChange(object? sender, ThemeChangedEventArgs e)
    {
        try { RafraichirPinceaux(); } catch { /* un pinceau ne casse pas une bascule */ }
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new MessageBoxCustomAutomationPeer(this);

    private void RafraichirContenu()
    {
        if (_texte == null) return;
        MessageBoxResult[] ensemble = EnsembleBoutons(Buttons) ?? new[] { MessageBoxResult.OK };
        MessageBoxResult defaut = ResultatDefaut(ensemble, DefaultResult);
        MessageBoxResult echap = ResultatEchap(ensemble);
        string langue = LangueEffective();

        _texte.Text = TexteAffiche(langue);
        bool rtl = (Options & MessageBoxOptions.RtlReading) != 0;
        bool droite = rtl || (Options & MessageBoxOptions.RightAlign) != 0;
        // Texte centré (rapport Samuel 2026-12-16), sauf
        // alignement droite explicite (RightAlign/RtlReading).
        _texte.TextAlignment = droite ? TextAlignment.Right : TextAlignment.Center;
        if (_racine != null)
            _racine.FlowDirection = rtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

        ConstruireIcone();
        for (int i = 0; i < 3; i++)
        {
            ButtonCustom? bouton = _boutons[i];
            if (bouton == null) continue;
            if (i < ensemble.Length)
            {
                bouton.Visibility = Visibility.Visible;
                bouton.Content = Libelle(ensemble[i], langue);
                bouton.Tag = ensemble[i];
                bouton.IsDefault = ensemble[i] == defaut;
                // Journal 282 : IsCancel natif retiré — Button.OnClick
                // exécute Window.DialogCancelCommand APRÈS le Click,
                // donc après Choisir+Close : poser DialogResult sur
                // une boîte déjà fermée lève et jetait le résultat.
                // Échap reste géré par SurToucheApercu (Preview),
                // parité native inchangée pour l'utilisateur.
                bouton.IsCancel = false;
            }
            else
            {
                bouton.Visibility = Visibility.Collapsed;
                bouton.Tag = null;
                bouton.IsDefault = false;
                bouton.IsCancel = false;
            }
        }
        AutomationProperties.SetName(this, Title ?? "");
    }

    private string TexteAffiche(string langue)
    {
        string texte = MessageText ?? "";
        if (texte.Length <= PlafondAffichageTexte) return texte;
        string marqueur = StringTable.Resolve(langue, "MessageBox_Truncated", "[text truncated for display]");
        return texte.Substring(0, PlafondAffichageTexte) + "\n" + marqueur;
    }

    private string LangueEffective()
    {
        string? heritee = Owner?.Language?.IetfLanguageTag;
        if (string.IsNullOrWhiteSpace(UiLanguage) && string.IsNullOrWhiteSpace(heritee))
            heritee = CultureInfo.CurrentUICulture.Name;
        return LanguageResolver.ResolveTableKey(UiLanguage, heritee);
    }

    private static string Libelle(MessageBoxResult resultat, string langue) => resultat switch
    {
        MessageBoxResult.OK => StringTable.Resolve(langue, "MessageBox_OK", "OK"),
        MessageBoxResult.Cancel => StringTable.Resolve(langue, "MessageBox_Cancel", "Cancel"),
        MessageBoxResult.Yes => StringTable.Resolve(langue, "MessageBox_Yes", "Yes"),
        MessageBoxResult.No => StringTable.Resolve(langue, "MessageBox_No", "No"),
        Retry => StringTable.Resolve(langue, "MessageBox_Retry", "Retry"),
        Abort => StringTable.Resolve(langue, "MessageBox_Abort", "Abort"),
        Ignore => StringTable.Resolve(langue, "MessageBox_Ignore", "Ignore"),
        TryAgain => StringTable.Resolve(langue, "MessageBox_TryAgain", "Try Again"),
        Continue => StringTable.Resolve(langue, "MessageBox_Continue", "Continue"),
        _ => StringTable.Resolve(langue, "MessageBox_OK", "OK"),
    };

    private void ConstruireIcone()
    {
        if (_icone == null) return;
        _icone.Children.Clear();
        if (MessageIcon == MessageBoxImage.None)
        {
            _icone.Visibility = Visibility.Collapsed;
            return;
        }
        _icone.Visibility = Visibility.Visible;
        string cleFond = MessageIcon switch
        {
            MessageBoxImage.Hand => ThemeManager.ErrorKey,
            MessageBoxImage.Exclamation => ThemeManager.WarningKey,
            _ => ThemeManager.AccentKey,
        };
        string glyphe = MessageIcon switch
        {
            MessageBoxImage.Hand => "✕",
            MessageBoxImage.Exclamation => "!",
            MessageBoxImage.Question => "?",
            _ => "i",
        };
        Shape forme;
        if (MessageIcon == MessageBoxImage.Exclamation)
        {
            var triangle = new Polygon
            {
                Points = new PointCollection { new Point(24, 4), new Point(46, 44), new Point(2, 44) },
            };
            forme = triangle;
        }
        else
        {
            forme = new Ellipse { Width = 48, Height = 48 };
        }
        // Pinceau par référence dynamique : l'icône suit les
        // bascules de thème boîte ouverte, comme le reste.
        forme.SetResourceReference(Shape.FillProperty, cleFond);
        var texte = new TextBlock
        {
            Text = glyphe,
            FontSize = MessageIcon == MessageBoxImage.Exclamation ? 24 : 28,
            FontWeight = FontWeights.Bold,
            Foreground = Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = MessageIcon == MessageBoxImage.Exclamation ? new Thickness(0, 10, 0, 0) : new Thickness(0),
        };
        _icone.Children.Add(forme);
        _icone.Children.Add(texte);
    }

    private void SurCharge(object sender, RoutedEventArgs e)
    {
        ThemeManager.ThemeChanged -= SurThemeChange;
        ThemeManager.ThemeChanged += SurThemeChange;
        RafraichirContenu();
        RafraichirPinceaux();
        if (_defilement != null)
        {
            Rect zone = SystemParameters.WorkArea;
            _defilement.MaxHeight = Math.Max(120, zone.Height * 0.65);
            _defilement.MaxWidth = Math.Max(240, Math.Min(760, zone.Width * 0.8));
        }
        if (!_sonJoue)
        {
            _sonJoue = true;
            try
            {
                switch (MessageIcon)
                {
                    case MessageBoxImage.Asterisk: SystemSounds.Asterisk.Play(); break;
                    case MessageBoxImage.Question: SystemSounds.Question.Play(); break;
                    case MessageBoxImage.Exclamation: SystemSounds.Exclamation.Play(); break;
                    case MessageBoxImage.Hand: SystemSounds.Hand.Play(); break;
                }
            }
            catch { /* un son système indisponible ne doit jamais bloquer la boîte */ }
        }
        // Focus initial sur le bouton par défaut (parité native).
        MessageBoxResult[] ensemble = EnsembleBoutons(Buttons) ?? new[] { MessageBoxResult.OK };
        MessageBoxResult defaut = ResultatDefaut(ensemble, DefaultResult);
        foreach (ButtonCustom? bouton in _boutons)
        {
            if (bouton != null && bouton.Tag is MessageBoxResult r && r == defaut)
            {
                bouton.Focus();
                Keyboard.Focus(bouton);
                break;
            }
        }
    }

    private void SurClicBouton(object sender, RoutedEventArgs e)
    {
        if (sender is ButtonCustom bouton && bouton.Tag is MessageBoxResult resultat)
            Choisir(resultat);
    }

    private void Choisir(MessageBoxResult resultat)
    {
        // Premier choix gagne : un Invoke UIA en file (asynchrone,
        // priorité Input) qui arrive après une fermeture forcée,
        // ou un second clic, ne réécrit jamais le résultat.
        if (_resultatPose) return;
        _resultatPose = true;
        _resultat = resultat;
        SetValue(ResultPropertyKey, resultat);
        try { Close(); }
        catch (InvalidOperationException) { /* déjà fermée : le résultat est posé */ }
    }

    // Fermeture sans bouton (X, propriétaire fermé, fermeture
    // forcée) : même résultat qu'Échap, posé une seule fois.
    private void PoserResultatEchapSiAbsent()
    {
        if (_resultatPose) return;
        _resultatPose = true;
        MessageBoxResult[] ensemble = EnsembleBoutons(Buttons) ?? new[] { MessageBoxResult.OK };
        _resultat = ResultatEchap(ensemble);
        SetValue(ResultPropertyKey, _resultat);
    }

    private void SurFermeture(object? sender, CancelEventArgs e) => PoserResultatEchapSiAbsent();

    private void SurFermetureDefinitive(object? sender, EventArgs e)
    {
        ThemeManager.ThemeChanged -= SurThemeChange;
        PoserResultatEchapSiAbsent();
        // Sortie du cadre modal propre (journal 286) : c'est
        // le Closed de la boite qui rend la main a ShowModal,
        // quel que soit le chemin de fermeture (bouton, X,
        // proprietaire ferme en cascade, fermeture forcee).
        if (_cadre != null) _cadre.Continue = false;
    }

    private void SurToucheApercu(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            MessageBoxResult[] ensemble = EnsembleBoutons(Buttons) ?? new[] { MessageBoxResult.OK };
            Choisir(ResultatEchap(ensemble));
            e.Handled = true;
        }
        else if (e.Key == Key.Enter)
        {
            // Entrée : le bouton focalisé gagne (parité
            // native), sinon le bouton par défaut. Traité
            // ici plutôt que laissé au mécanisme IsDefault
            // pour un comportement déterministe quel que soit
            // l'élément focalisé (défilement, fenêtre...).
            if (Keyboard.FocusedElement is Controls.Primitives.ButtonBase bouton
                && bouton.Tag is MessageBoxResult resultatBouton)
            {
                Choisir(resultatBouton);
            }
            else
            {
                MessageBoxResult[] ensemble = EnsembleBoutons(Buttons) ?? new[] { MessageBoxResult.OK };
                Choisir(ResultatDefaut(ensemble, DefaultResult));
            }
            e.Handled = true;
        }
        else if (e.Key == Key.C && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            CopierPressePapiers();
            e.Handled = true;
        }
    }

    // Ctrl+C au format natif : tirets, titre, tirets, texte
    // complet, tirets, libellés des boutons, tirets.
    private void CopierPressePapiers()
    {
        try
        {
            MessageBoxResult[] ensemble = EnsembleBoutons(Buttons) ?? new[] { MessageBoxResult.OK };
            string langue = LangueEffective();
            var boutons = new System.Text.StringBuilder();
            foreach (MessageBoxResult r in ensemble)
                boutons.Append(Libelle(r, langue)).Append("   ");
            const string tirets = "---------------------------";
            string copie = string.Join("\r\n",
                tirets, Title ?? "", tirets, MessageText ?? "", tirets, boutons.ToString(), tirets);
            Clipboard.SetText(copie);
        }
        catch (Exception ex)
        {
            Trace.TraceWarning("MessageBoxCustom : copie Ctrl+C échouée ({0} : {1}).", ex.GetType().Name, ex.Message);
        }
    }

    private static string Tronquer(string texte, int plafond)
        => texte.Length <= plafond ? texte : texte.Substring(0, plafond) + "…";

    #endregion
}

/// <summary>
/// Peer UIA de MessageBoxCustom : fenêtre modale nommée par
/// le titre (rôle dialogue du natif), boutons invocables via
/// leurs peers ButtonCustom.
/// </summary>
public class MessageBoxCustomAutomationPeer : WindowAutomationPeer, IWindowProvider
{
    /// <summary>MessageBoxCustomAutomationPeer(MessageBoxCustom).</summary>
    public MessageBoxCustomAutomationPeer(MessageBoxCustom owner) : base(owner) { }

    private MessageBoxCustom Boite => (MessageBoxCustom)Owner;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => "MessageBoxCustom";

    /// <inheritdoc/>
    protected override string GetNameCore() => Boite.Title ?? "";

    // Journal 286 (MSG-10, encore en anomalie apres le lot
    // 250) : WindowAutomationPeer n'implemente PAS
    // IWindowProvider (aucune reference a l'interface dans
    // PresentationFramework ; son GetPattern ne rend que
    // Transform). Rendre « this » pour PatternInterface.Window
    // (lot 250) ne suffisait donc pas : l'objet rendu n'etait
    // pas un IWindowProvider. Le peer implemente maintenant
    // l'interface lui-meme, deleguee a la boite : IsModal
    // suit la boucle modale propre, Maximizable/Minimizable
    // suivent ResizeMode (NoResize par defaut : faux, parite
    // native), Close ferme la boite (resultat d'Echap si
    // aucun choix pose).
    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
        => patternInterface == PatternInterface.Window
            ? this
            : base.GetPattern(patternInterface);

    bool IWindowProvider.IsModal => Boite.EstModale;

    bool IWindowProvider.IsTopmost => Boite.Topmost;

    bool IWindowProvider.Maximizable
        => Boite.ResizeMode is ResizeMode.CanResize or ResizeMode.CanResizeWithGrip;

    bool IWindowProvider.Minimizable => Boite.ResizeMode != ResizeMode.NoResize;

    WindowInteractionState IWindowProvider.InteractionState
        => Boite.IsLoaded
            ? WindowInteractionState.ReadyForUserInteraction
            : WindowInteractionState.Closing;

    WindowVisualState IWindowProvider.VisualState => Boite.WindowState switch
    {
        WindowState.Maximized => WindowVisualState.Maximized,
        WindowState.Minimized => WindowVisualState.Minimized,
        _ => WindowVisualState.Normal,
    };

    void IWindowProvider.Close() => Boite.Close();

    void IWindowProvider.SetVisualState(WindowVisualState state)
    {
        if (state == WindowVisualState.Maximized
            && Boite.ResizeMode is not (ResizeMode.CanResize or ResizeMode.CanResizeWithGrip))
            throw new InvalidOperationException("MessageBoxCustom : maximisation non supportee (ResizeMode).");
        if (state == WindowVisualState.Minimized && Boite.ResizeMode == ResizeMode.NoResize)
            throw new InvalidOperationException("MessageBoxCustom : minimisation non supportee (ResizeMode).");
        Boite.WindowState = state switch
        {
            WindowVisualState.Maximized => WindowState.Maximized,
            WindowVisualState.Minimized => WindowState.Minimized,
            _ => WindowState.Normal,
        };
    }

    bool IWindowProvider.WaitForInputIdle(int milliseconds)
    {
        if (milliseconds < 0) throw new ArgumentOutOfRangeException(nameof(milliseconds));
        // La boite vit sur le thread d'interface de l'appelant
        // UIA en processus ; aucun processus distant a attendre.
        return true;
    }
}
