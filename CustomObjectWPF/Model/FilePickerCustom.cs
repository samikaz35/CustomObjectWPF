// CustomObjectWPF — FilePickerCustom
//
// Langue (v56) : les textes par défaut (bouton, titre et filtre
// du dialogue, texte d'aide) suivent UiLanguage (ou la Language
// héritée), textes FR/EN/DE/ES embarqués, repli anglais hors
// des 4 langues — même mécanisme que RichTextBoxCustom (v55).
// FilePicked transporte le chemin choisi (e.FilePath, v56).
// Template en XAML (v59, lot 3) : Model/FilePickerCustom.xaml,
// fusionne par Themes/Generic.xaml ; parties PART_... documentees
// sur la classe. Dialogue durci (v59) : valeurs posees bornees
// par FilePickerDialogue (logique pure, fin de fichier).

using Microsoft.Win32;
using System;
using System.Collections.Generic;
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
using Controls = System.Windows.Controls;
using Media = System.Windows.Media;
using WPF = System.Windows;

namespace CustomObjectWPF.Model;

/// <summary>
/// Sens de la boîte de dialogue du FilePickerCustom
/// (comme Visibility en WPF : des options prédéfinies, pas du texte
/// libre). Open = choisir un fichier qui existe (OpenFileDialog),
/// Save = choisir où enregistrer (SaveFileDialog).
/// </summary>
public enum FilePickerMode
{
    /// <summary>Open.</summary>
    Open, // Ouvrir un fichier existant (défaut)
    /// <summary>Save.</summary>
    Save  // Enregistrer sous... (choisir un nom / un emplacement)
}

/// <summary>
/// Arguments de l'événement FilePicked (v56) : le chemin complet
/// du fichier choisi dans la boîte de dialogue, en plus des
/// informations habituelles d'un événement routé (Source...).
/// Avant la v56, il fallait relire SelectedFilePath dans le
/// handler ; e.FilePath donne le chemin directement (c'est la
/// même valeur que SelectedFilePath après le choix).
/// </summary>
public class FilePickedEventArgs : RoutedEventArgs
{
    /// <summary>FilePickedEventArgs(RoutedEvent, object, string).</summary>
    public FilePickedEventArgs(RoutedEvent routedEvent, object source, string filePath)
        : base(routedEvent, source)
    {
        FilePath = filePath;
    }

    /// <summary>
    /// Chemin complet du fichier choisi (jamais vide : l'événement
    /// n'est levé que quand un fichier est choisi).
    /// </summary>
    public string FilePath { get; }
}

/// <summary>
/// Handler de l'événement FilePicked (v56) : reçoit des
/// FilePickedEventArgs, donc e.FilePath est directement lisible.
/// Les handlers existants en (object, RoutedEventArgs) et les
/// lambdas (s, e) =&gt; continuent de compiler (contravariance :
/// FilePickedEventArgs dérive de RoutedEventArgs) ; seul du code
/// qui typerait explicitement un RoutedEventHandler pour cet
/// événement devrait passer à FilePickedEventHandler.
/// </summary>
public delegate void FilePickedEventHandler(object sender, FilePickedEventArgs e);

/// <summary>
/// Champ en lecture seule qui affiche le chemin d'un fichier + bouton
/// « Parcourir… » qui ouvre la boîte de dialogue Windows.
/// Le chemin choisi est dans SelectedFilePath (TwoWay : lisible et
/// modifiable en code, bindable en XAML) et l'événement FilePicked
/// est déclenché quand l'utilisateur choisit un fichier, avec le
/// chemin dans e.FilePath (v56).
/// Si l'utilisateur annule la boîte de dialogue, rien ne change.
/// Ses textes par défaut (bouton, titre et filtre du dialogue,
/// texte d'aide) suivent UiLanguage (ou la Language héritée),
/// textes FR/EN/DE/ES embarqués (v56) ; une valeur explicite
/// (Filter, DialogTitle, ButtonContent, Watermark) gagne toujours.
/// Template en XAML (Model/FilePickerCustom.xaml, fusionné par
/// Themes/Generic.xaml, v59) : les parties nommées PART_... sont
/// le contrat du template (voir [TemplatePart] ci-dessous). Le
/// sous-template du bouton « Parcourir… » est une ressource XAML
/// du même dictionnaire, entièrement déclaratif (fond, survol et
/// coins par bindings et triggers du sous-template, patron
/// Expander lot 2) : le code n'accède jamais au template du
/// bouton enfant, il ne pose que son contenu (langue) et écoute
/// son clic.
/// Sécurité (v59) : le contrôle ne fait aucune E/S fichier et
/// SelectedFilePath est une chaîne brute non validée — la
/// validation à la consommation (extension, existence,
/// canonisation) est la responsabilité de l'app hôte ; les
/// valeurs posées sur le dialogue Windows sont bornées et
/// gardées (voir FilePickerDialogue, fin de fichier).
/// </summary>
[TemplatePart(Name = "PART_FieldGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_GlowBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_ContentGrid", Type = typeof(Grid))]
[TemplatePart(Name = "PART_PathTextBox", Type = typeof(TextBox))]
[TemplatePart(Name = "PART_Watermark", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_BrowseButton", Type = typeof(Button))]
[TemplatePart(Name = "PART_BrowseButtonBorder", Type = typeof(Border))]
public class FilePickerCustom : Control
{
    // v59 : le template vit en XAML (Model/FilePickerCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur FilePickerCustom pour que WPF trouve le style par
    // défaut dans le dictionnaire générique de la librairie.
    static FilePickerCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(FilePickerCustom),
            new FrameworkPropertyMetadata(typeof(FilePickerCustom)));
    }

    #region Dependency Properties

    /// <summary>
    /// Le chemin complet du fichier choisi. "" (défaut) = aucun fichier.
    /// TwoWay : tu peux le lire, le modifier en code, ou le binder
    /// (ex. : SelectedFilePath="{Binding CheminRapport}").
    /// null est ramené à "" (coercition) : la propriété n'est jamais null.
    /// SÉCURITÉ : c'est une chaîne brute, NON validée (ni extension,
    /// ni existence, ni canonisation) : un chemin tapé (IsEditable)
    /// ou posé par binding peut être une traversée (..\..\),
    /// un UNC (\\serveur\partage), un flux alternatif NTFS
    /// (fichier.txt:hidden) ou contenir des guillemets. Le Filter
    /// du dialogue n'est pas une validation. Avant d'ouvrir le
    /// fichier, l'app hôte doit valider (extension dans une liste
    /// blanche, Path.GetFullPath, existence) — la librairie ne
    /// fait aucune E/S fichier et ne valide pas à sa place.
    /// </summary>
    public static readonly DependencyProperty SelectedFilePathProperty =
        DependencyProperty.Register(
            nameof(SelectedFilePath),
            typeof(string),
            typeof(FilePickerCustom),
            new FrameworkPropertyMetadata(
                string.Empty,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnSelectedFilePathChanged,
                CoerceSelectedFilePath));

    private static void OnSelectedFilePathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FilePickerCustom c)
        {
            if (!SilentUpdate.IsSilent)
            {
                c.RaiseEvent(new RoutedPropertyChangedEventArgs<string>(
                    (string)e.OldValue, (string)e.NewValue, SelectedFilePathChangedEvent));
            }
            c.LeverChangementValeurUIA((string)e.OldValue, (string)e.NewValue);
        }
    }

    private static object CoerceSelectedFilePath(DependencyObject d, object baseValue)
    {
        return (string?)baseValue ?? string.Empty;
    }

    // Coercition du Filter (correctif SEC-08, v59) : FileDialog
    // valide son Filter au setter et lève ArgumentException
    // quand le nombre de segments séparés par « | » est impair
    // (« a|b|c », « *.txt » seul...) — avant ce correctif, la
    // valeur mal formée restait stockée telle quelle et seul
    // le catch de BrowseButton_Click évitait le plantage du
    // clic « Parcourir ». Ici, un filtre non vide à segments
    // impairs est ramené à null dès la pose : la valeur relue
    // est null, donc le filtre localisé « tous les fichiers »
    // à l'ouverture (sémantique v56 du null), et aucune pose
    // ultérieure de dialog.Filter ne peut lever pour cette
    // valeur. null et "" passent inchangés ("" = posé tel
    // quel, repli au setter gardé par le catch, contrat
    // console TestsFilePicker) ; tout filtre à segments pairs
    // — y compris à segments vides (« ||| », « *.txt| »),
    // acceptés par le dialogue — est conservé au caractère
    // près, quelle que soit sa longueur (le repli de longueur
    // reste à l'ouverture, FilePickerDialogue.FiltreAPoser).
    // Un Binding n'est pas détruit : seule la valeur
    // effective est assainie, comme les autres coercitions.
    private static object CoerceFilter(DependencyObject d, object baseValue)
    {
        if (baseValue is not string filtre || filtre.Length == 0) return baseValue;
        int segments = 1;
        foreach (char c in filtre)
        {
            if (c == '|') segments++;
        }
        return segments % 2 == 0 ? filtre : null!;
    }

    /// <summary>
    /// Filtre de la boîte de dialogue, au format Windows :
    /// "Nom|*.ext|Nom|*.ext". null (défaut, v56) = filtre
    /// localisé « tous les fichiers » selon UiLanguage (FR
    /// "Tous les fichiers|*.*", EN "All files|*.*", DE "Alle
    /// Dateien|*.*", ES "Todos los archivos|*.*") ; une valeur
    /// explicite gagne toujours. Ex. : "Images|*.png;*.jpg;*.jpeg|
    /// Tous les fichiers|*.*". Un filtre mal formé ne plante plus
    /// (v57, W12) : à l'ouverture, le dialogue retombe sur le filtre
    /// localisé « tous les fichiers » au lieu de lever
    /// ArgumentException comme un OpenFileDialog classique.
    /// Correctif SEC-08 (v59) : un filtre non vide au nombre
    /// impair de segments « | » (« a|b|c », « *.txt » seul) est
    /// de plus ramené à null dès la pose (coercition, voir
    /// CoerceFilter) — la valeur relue est null et le dialogue
    /// s'ouvre sur le filtre localisé ; la protection à
    /// l'ouverture reste en place en second filet.
    /// Un filtre de plus de 4096 caractères retombe aussi sur le
    /// filtre localisé (v59 : borne anti-abus, aucun filtre
    /// légitime n'approche cette longueur). Le filtre guide le
    /// dialogue, il ne valide pas le chemin retourné (la saisie
    /// manuelle le contourne) : voir SelectedFilePath.
    /// </summary>
    public static readonly DependencyProperty FilterProperty =
        DependencyProperty.Register(
            nameof(Filter),
            typeof(string),
            typeof(FilePickerCustom),
            new PropertyMetadata(null, null, CoerceFilter));

    /// <summary>
    /// Titre de la boîte de dialogue. null (défaut, v56) = titre
    /// localisé selon UiLanguage (FR "Choisir un fichier", EN
    /// "Choose a file", DE "Datei auswählen", ES "Elegir un
    /// archivo") ; une valeur explicite gagne toujours (vide =
    /// dialogue sans titre).
    /// </summary>
    public static readonly DependencyProperty DialogTitleProperty =
        DependencyProperty.Register(
            nameof(DialogTitle),
            typeof(string),
            typeof(FilePickerCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Open (défaut) = OpenFileDialog, Save = SaveFileDialog.
    /// </summary>
    public static readonly DependencyProperty ModeProperty =
        DependencyProperty.Register(
            nameof(Mode),
            typeof(FilePickerMode),
            typeof(FilePickerCustom),
            new PropertyMetadata(FilePickerMode.Open));

    /// <summary>
    /// Contenu du bouton. null (défaut, v56) = texte localisé
    /// selon UiLanguage (FR "Parcourir…", EN "Browse…", DE
    /// "Durchsuchen…", ES "Examinar…") ; une valeur explicite
    /// gagne toujours. object, pas string : tu peux mettre autre
    /// chose qu'un texte (ex. : une Image, pour un bouton avec
    /// une icône).
    /// </summary>
    public static readonly DependencyProperty ButtonContentProperty =
        DependencyProperty.Register(
            nameof(ButtonContent),
            typeof(object),
            typeof(FilePickerCustom),
            new PropertyMetadata(null, OnButtonContentChanged));

    /// <summary>
    /// Dossier ouvert par la boîte de dialogue au départ.
    /// null (défaut) = Windows choisit ; si un fichier est déjà
    /// choisi (SelectedFilePath non vide), c'est SON dossier qui
    /// s'ouvre, pour rester à côté du fichier courant.
    /// </summary>
    public static readonly DependencyProperty InitialDirectoryProperty =
        DependencyProperty.Register(
            nameof(InitialDirectory),
            typeof(string),
            typeof(FilePickerCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Langue des textes par défaut du contrôle (bouton
    /// « Parcourir… », titre et filtre de la boîte de dialogue,
    /// texte d'aide) : une étiquette BCP 47 ("fr-FR", "en-US",
    /// "de-DE", "es-ES"...). Vide (défaut) = suit la Language
    /// héritée (celle de la fenêtre). Textes embarqués
    /// FR/EN/DE/ES ; une autre langue retombe en anglais. Une
    /// valeur explicite (Filter, DialogTitle, ButtonContent,
    /// Watermark posés par l'app) gagne toujours sur la table.
    /// Même mécanisme que RichTextBoxCustom (v55), étendu ici
    /// en v56.
    /// </summary>
    public static readonly DependencyProperty UiLanguageProperty =
        DependencyProperty.Register(
            nameof(UiLanguage),
            typeof(string),
            typeof(FilePickerCustom),
            new PropertyMetadata("", OnUiLanguageChanged));

    /// <summary>
    /// Vrai = l'utilisateur peut aussi taper / coller un chemin à la
    /// main dans le champ (SelectedFilePath se met à jour à chaque
    /// lettre). Faux (défaut) = le champ est en lecture seule, le
    /// choix passe par la boîte de dialogue.
    /// POURQUOI faux par défaut : un chemin tapé à la main peut ne
    /// correspondre à aucun fichier (faute de frappe, dossier qui
    /// n'existe pas) ; la boîte de dialogue, elle, ne rend que des
    /// chemins valides. Mets IsEditable="True" seulement si tu veux
    /// laisser coller un chemin (ex. : copié depuis l'explorateur).
    /// NOTE : taper un chemin ne déclenche PAS FilePicked (cet
    /// événement, c'est « un fichier a été choisi dans la boîte de
    /// dialogue »). Pour réagir à un chemin tapé, observe
    /// SelectedFilePath (binding ou callback).
    /// </summary>
    public static readonly DependencyProperty IsEditableProperty =
        DependencyProperty.Register(
            nameof(IsEditable),
            typeof(bool),
            typeof(FilePickerCustom),
            new PropertyMetadata(false, OnIsEditableChanged));

    private static void OnIsEditableChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FilePickerCustom picker) picker.RefreshReadOnly();
    }

    /// <summary>
    /// Coins arrondis du champ. 0 = rectangle vif. Défaut : 10.
    /// Le bouton « Parcourir… » suit les coins de droite du champ.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(FilePickerCustom),
            new PropertyMetadata(new CornerRadius(10)));

    /// <summary>
    /// Couleur de la bordure quand le champ a le focus (clavier).
    /// null (défaut) = garde BorderBrush.
    /// </summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty =
        DependencyProperty.Register(
            nameof(FocusedBorderBrush),
            typeof(Brush),
            typeof(FilePickerCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Texte d'aide affiché quand aucun fichier n'est choisi.
    /// null (défaut, v56) = texte localisé selon UiLanguage (FR
    /// "Aucun fichier choisi", EN "No file selected", DE "Keine
    /// Datei ausgewählt", ES "Ningún archivo seleccionado") ;
    /// une valeur explicite gagne toujours. Vide = pas de texte
    /// d'aide.
    /// </summary>
    public static readonly DependencyProperty WatermarkProperty =
        DependencyProperty.Register(
            nameof(Watermark),
            typeof(string),
            typeof(FilePickerCustom),
            new PropertyMetadata(null, OnWatermarkChanged));

    /// <summary>
    /// Couleur du texte d'aide. Défaut : gris #FF808080.
    /// (Couleur pleine, sans opacité : c'est elle qui fait la
    /// différence avec le chemin affiché.)
    /// </summary>
    public static readonly DependencyProperty WatermarkColorProperty =
        DependencyProperty.Register(
            nameof(WatermarkColor),
            typeof(Brush),
            typeof(FilePickerCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF808080"))));

    /// <summary>
    /// Fond du champ quand la souris est dessus.
    /// null (défaut) = garde Background (RA5.1 : défaut neutre, le
    /// bouton garde son fond tant qu'on n'a rien demandé d'autre).
    /// </summary>
    public static readonly DependencyProperty HoverBackgroundProperty =
        DependencyProperty.Register(
            nameof(HoverBackground),
            typeof(Brush),
            typeof(FilePickerCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Bordure du champ quand la souris est dessus.
    /// null (défaut) = garde BorderBrush.
    /// </summary>
    public static readonly DependencyProperty HoverBorderBrushProperty =
        DependencyProperty.Register(
            nameof(HoverBorderBrush),
            typeof(Brush),
            typeof(FilePickerCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Fond du bouton « Parcourir… ». Défaut : gris clair #FFF0F0F0
    /// (le gris d'un bouton Windows classique, lisible sur le champ
    /// blanc comme sur un fond sombre).
    /// </summary>
    public static readonly DependencyProperty ButtonBackgroundProperty =
        DependencyProperty.Register(
            nameof(ButtonBackground),
            typeof(Brush),
            typeof(FilePickerCustom),
            new PropertyMetadata(
                PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFF0F0F0"))));

    /// <summary>
    /// Fond du bouton « Parcourir… » quand la souris est dessus.
    /// null (défaut) = gris un peu plus foncé #FFE0E0E0 (le survol
    /// reste visible même sans rien définir).
    /// Mets Transparent pour enlever le survol du bouton.
    /// </summary>
    public static readonly DependencyProperty ButtonHoverBackgroundProperty =
        DependencyProperty.Register(
            nameof(ButtonHoverBackground),
            typeof(Brush),
            typeof(FilePickerCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Couleur du texte du bouton « Parcourir… ».
    /// null (défaut) = Foreground du contrôle (noir par défaut).
    /// </summary>
    public static readonly DependencyProperty ButtonForegroundProperty =
        DependencyProperty.Register(
            nameof(ButtonForeground),
            typeof(Brush),
            typeof(FilePickerCustom),
            new PropertyMetadata(null));

    /// <summary>Identifie la propriété de dépendance Neon.</summary>
    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(FilePickerCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonRadius.</summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(FilePickerCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonColor.</summary>
    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(FilePickerCustom),
            new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

    /// <summary>
    /// Texte de la pastille badge (ex. « 3 »). : "3", "Nouveau"). null
    /// (défaut) = pas de pastille. Vide = simple point, sans texte.
    /// </summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(FilePickerCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>
    /// Fond de la pastille badge. null (défaut) = rouge vif #FFE53935.
    /// </summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(FilePickerCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>
    /// Couleur du texte de la pastille badge. null (défaut) = blanc.
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(FilePickerCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(FilePickerCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(FilePickerCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged));


    /// <summary>
    /// Coin où se pose la pastille badge. Défaut : TopRight (en haut
    /// à droite, le coin classique d'un badge de notification).
    /// </summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(FilePickerCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    #endregion

    #region Événement SelectedFilePathChanged

    /// <summary>
    /// Se déclenche quand SelectedFilePath change (choix dans la
    /// boîte de dialogue, texte tapé, code ou Binding), avec
    /// l'ancien et le nouveau chemin ("" = aucun fichier).
    /// FilePicked, lui, se déclenche seulement quand un fichier
    /// est choisi dans la boîte de dialogue (nouveau v54).
    /// En XAML : SelectedFilePathChanged="MonFichier_SelectedFilePathChanged".
    /// En code : monFichier.SelectedFilePathChanged += (s, e) => { string n = e.NewValue; };
    /// </summary>
    public static readonly RoutedEvent SelectedFilePathChangedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(SelectedFilePathChanged),
            RoutingStrategy.Bubble,
            typeof(RoutedPropertyChangedEventHandler<string>),
            typeof(FilePickerCustom));

    /// <summary>SelectedFilePathChanged.</summary>
    public event RoutedPropertyChangedEventHandler<string> SelectedFilePathChanged
    {
        add => AddHandler(SelectedFilePathChangedEvent, value);
        remove => RemoveHandler(SelectedFilePathChangedEvent, value);
    }

    #endregion

    #region Propriétés

    /// <summary>Le chemin complet du fichier choisi.</summary>
    [Category("Données")]
    [Description("Le chemin complet du fichier choisi.")]
    public string SelectedFilePath
    {
        get => (string)GetValue(SelectedFilePathProperty);
        set => SetValue(SelectedFilePathProperty, value);
    }

    /// <summary>Filtre de la boîte de dialogue, au format Windows : "Nom|*.ext|Nom|*.ext".</summary>
    [Category("Comportement")]
    [Description("Filtre de la boîte de dialogue, au format Windows : \"Nom|*.ext|Nom|*.ext\".")]
    public string? Filter
    {
        get => (string?)GetValue(FilterProperty);
        set => SetValue(FilterProperty, value);
    }

    /// <summary>Titre de la boîte de dialogue.</summary>
    [Category("Comportement")]
    [Description("Titre de la boîte de dialogue.")]
    public string? DialogTitle
    {
        get => (string?)GetValue(DialogTitleProperty);
        set => SetValue(DialogTitleProperty, value);
    }

    /// <summary>Open (défaut) = OpenFileDialog, Save = SaveFileDialog.</summary>
    [Category("Comportement")]
    [Description("Open (défaut) = OpenFileDialog, Save = SaveFileDialog.")]
    public FilePickerMode Mode
    {
        get => (FilePickerMode)GetValue(ModeProperty);
        set => SetValue(ModeProperty, value);
    }

    /// <summary>Contenu du bouton.</summary>
    [Category("Comportement")]
    [Description("Contenu du bouton.")]
    public object ButtonContent
    {
        get => GetValue(ButtonContentProperty);
        set => SetValue(ButtonContentProperty, value);
    }

    /// <summary>Dossier ouvert par la boîte de dialogue au départ.</summary>
    [Category("Comportement")]
    [Description("Dossier ouvert par la boîte de dialogue au départ.")]
    public string? InitialDirectory
    {
        get => (string?)GetValue(InitialDirectoryProperty);
        set => SetValue(InitialDirectoryProperty, value);
    }

    /// <summary>Langue des textes par défaut du contrôle (bouton « Parcourir… », titre et filtre de la boîte de dialogue, texte d'aide) : une étiquette BCP 47 ("fr-FR", "en-US", "de-DE", "es-ES"...).</summary>
    [Category("Comportement")]
    [Description("Langue des textes par défaut du contrôle (bouton « Parcourir… », titre et filtre de la boîte de dialogue, texte d'aide) : une étiquette BCP 47 (\"fr-FR\", \"en-US\", \"de-DE\", \"es-ES\"...).")]
    public string UiLanguage
    {
        get => (string)GetValue(UiLanguageProperty);
        set => SetValue(UiLanguageProperty, value);
    }

    /// <summary>Vrai = l'utilisateur peut aussi taper / coller un chemin à la main dans le champ (SelectedFilePath se met à jour à chaque lettre).</summary>
    [Category("Comportement")]
    [Description("Vrai = l'utilisateur peut aussi taper / coller un chemin à la main dans le champ (SelectedFilePath se met à jour à chaque lettre).")]
    public bool IsEditable
    {
        get => (bool)GetValue(IsEditableProperty);
        set => SetValue(IsEditableProperty, value);
    }

    /// <summary>Coins arrondis du champ.</summary>
    [Category("Apparence")]
    [Description("Coins arrondis du champ.")]
    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Couleur de la bordure quand le champ a le focus (clavier).</summary>
    [Category("Apparence")]
    [Description("Couleur de la bordure quand le champ a le focus (clavier).")]
    public Brush? FocusedBorderBrush
    {
        get => (Brush?)GetValue(FocusedBorderBrushProperty);
        set => SetValue(FocusedBorderBrushProperty, value);
    }

    /// <summary>Texte d'aide affiché quand aucun fichier n'est choisi.</summary>
    [Category("Texte")]
    [Description("Texte d'aide affiché quand aucun fichier n'est choisi.")]
    public string? Watermark
    {
        get => (string?)GetValue(WatermarkProperty);
        set => SetValue(WatermarkProperty, value);
    }

    /// <summary>Couleur du texte d'aide.</summary>
    [Category("Apparence")]
    [Description("Couleur du texte d'aide.")]
    public Brush WatermarkColor
    {
        get => (Brush)GetValue(WatermarkColorProperty);
        set => SetValue(WatermarkColorProperty, value);
    }

    /// <summary>Fond du champ quand la souris est dessus.</summary>
    [Category("Apparence")]
    [Description("Fond du champ quand la souris est dessus.")]
    public Brush? HoverBackground
    {
        get => (Brush?)GetValue(HoverBackgroundProperty);
        set => SetValue(HoverBackgroundProperty, value);
    }

    /// <summary>Bordure du champ quand la souris est dessus.</summary>
    [Category("Apparence")]
    [Description("Bordure du champ quand la souris est dessus.")]
    public Brush? HoverBorderBrush
    {
        get => (Brush?)GetValue(HoverBorderBrushProperty);
        set => SetValue(HoverBorderBrushProperty, value);
    }

    /// <summary>Fond du bouton « Parcourir… ».</summary>
    [Category("Apparence")]
    [Description("Fond du bouton « Parcourir… ».")]
    public Brush ButtonBackground
    {
        get => (Brush)GetValue(ButtonBackgroundProperty);
        set => SetValue(ButtonBackgroundProperty, value);
    }

    /// <summary>Fond du bouton « Parcourir… » quand la souris est dessus.</summary>
    [Category("Apparence")]
    [Description("Fond du bouton « Parcourir… » quand la souris est dessus.")]
    public Brush? ButtonHoverBackground
    {
        get => (Brush?)GetValue(ButtonHoverBackgroundProperty);
        set => SetValue(ButtonHoverBackgroundProperty, value);
    }

    /// <summary>Couleur du texte du bouton « Parcourir… ».</summary>
    [Category("Apparence")]
    [Description("Couleur du texte du bouton « Parcourir… ».")]
    public Brush? ButtonForeground
    {
        get => (Brush?)GetValue(ButtonForegroundProperty);
        set => SetValue(ButtonForegroundProperty, value);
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

    /// <summary>
    /// Extension proposée en mode Save (ex. : « json » — avec ou sans
    /// le point, les deux marchent). Si l'utilisateur tape un nom sans
    /// extension, Windows ajoute celle-ci (si AddExtension est vrai).
    /// Défaut : null (Windows propose « .txt »).
    /// </summary>
    public static readonly DependencyProperty DefaultExtProperty =
        DependencyProperty.Register(
            nameof(DefaultExt),
            typeof(string),
            typeof(FilePickerCustom),
            new PropertyMetadata(null));

    /// <summary>
    /// Extension proposée en mode Save. Défaut : null.
    /// </summary>
    [Category("Comportement")]
    [Description("Extension proposée en mode Save.")]
    public string? DefaultExt
    {
        get => (string?)GetValue(DefaultExtProperty);
        set => SetValue(DefaultExtProperty, value);
    }

    /// <summary>
    /// En mode Save, ajoute automatiquement l'extension si le nom tapé
    /// n'en a pas (comportement standard de Windows). Défaut : vrai.
    /// </summary>
    public static readonly DependencyProperty AddExtensionProperty =
        DependencyProperty.Register(
            nameof(AddExtension),
            typeof(bool),
            typeof(FilePickerCustom),
            new PropertyMetadata(true));

    /// <summary>
    /// En mode Save, ajoute l'extension automatiquement. Défaut : vrai.
    /// </summary>
    [Category("Comportement")]
    [Description("En mode Save, ajoute l'extension automatiquement.")]
    public bool AddExtension
    {
        get => (bool)GetValue(AddExtensionProperty);
        set => SetValue(AddExtensionProperty, value);
    }

    /// <summary>
    /// Faux = on cache la zone de texte, il ne reste que le bouton
    /// (pratique pour « Enregistrer sous... »). Défaut : vrai.
    /// </summary>
    public static readonly DependencyProperty ShowTextBoxProperty =
        DependencyProperty.Register(
            nameof(ShowTextBox),
            typeof(bool),
            typeof(FilePickerCustom),
            new PropertyMetadata(true, OnShowTextBoxChanged));

    private static void OnShowTextBoxChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FilePickerCustom control) control.RefreshTextBoxVisibility();
    }

    /// <summary>
    /// Affiche la zone de texte (vrai) ou juste le bouton (faux).
    /// Défaut : vrai.
    /// </summary>
    [Category("Comportement")]
    [Description("Affiche la zone de texte (vrai) ou juste le bouton (faux).")]
    public bool ShowTextBox
    {
        get => (bool)GetValue(ShowTextBoxProperty);
        set => SetValue(ShowTextBoxProperty, value);
    }

    #endregion

    #region Constructeur

    /// <summary>FilePickerCustom().</summary>
    public FilePickerCustom()
    {
        // Défauts neutres posés avec SetCurrentValue (RA5.3) : un
        // Style qui définit Background ou BorderBrush reprend le
        // dessus normalement. Taille de base 200 x 32 (RA5.7),
        // bordure #FFABADB3 (thème blanc), Padding 8,2 : le chemin
        // ne touche pas les coins arrondis.
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        SetCurrentValue(BorderBrushProperty, PinceauHelper.Gele(
            (Color)ColorConverter.ConvertFromString("#FFABADB3")));
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));
        SetCurrentValue(MinWidthProperty, 200.0);
        SetCurrentValue(MinHeightProperty, 32.0);
        SetCurrentValue(PaddingProperty, new Thickness(8, 2, 8, 2));
        SetCurrentValue(VerticalContentAlignmentProperty, VerticalAlignment.Center);
        // Texte noir par défaut (RA5.4, SetValue, pas SetCurrentValue) :
        // le fond du champ est blanc par défaut, donc le texte doit
        // être sombre, sinon il est invisible dans une fenêtre sombre
        // (Foreground clair hérité sur fond blanc). Un attribut en
        // XAML reprend le dessus (posé après le constructeur) ;
        // un Setter de Style, non (valeur locale).
        SetValue(ForegroundProperty, Media.Brushes.Black);

        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué

        // Langue (v56) : le texte du bouton et le texte d'aide
        // suivent UiLanguage (ou la Language héritée). Au Loaded,
        // l'héritage de Language est résolu : on rafraîchit une
        // fois ; ensuite OnPropertyChanged (LanguageProperty) et
        // le callback de UiLanguage gardent tout à jour. Aucun
        // abonnement statique : le contrôle se suffit à lui-même.
        Loaded += (_, _) => RefreshLangueUi();
    }

    #endregion

    #region Callbacks

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FilePickerCustom picker)
        {
            picker.RefreshNeon();
        }
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FilePickerCustom picker)
        {
            picker.RefreshBadge();
        }
    }

    private static void OnUiLanguageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FilePickerCustom picker) picker.RefreshLangueUi();
    }

    private static void OnButtonContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FilePickerCustom picker) picker.RefreshButtonContent();
    }

    private static void OnWatermarkChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FilePickerCustom picker) picker.RefreshWatermarkText();
    }

    #endregion

    #region Néon (lueur sur la bordure, texte net)

    // La lueur est appliquée sur la bordure du champ (PART_GlowBorder),
    // PAS sur le contrôle entier : le texte reste net (sinon ClearType
    // désactivé + flou). RA8.1 / RA8.2.
    private Border? _glowBorder;
    private Controls.TextBox? _pathTextBox;
    private Controls.TextBlock? _watermarkText;
    private Controls.Button? _browseButton;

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

    #region Champ et bouton

    // Lecture seule sauf si IsEditable est vrai. Le champ interne est
    // un vrai TextBox : quand il est éditable, son texte est lié en
    // TwoWay à SelectedFilePath (chaque lettre met à jour la propriété).
    private void RefreshReadOnly()
    {
        if (_pathTextBox == null) return;
        _pathTextBox.IsReadOnly = !IsEditable;
    }

    // Fond, survol, coins et avant-plan du bouton sont déclaratifs
    // (sous-template XAML FilePickerBrowseButtonTemplate, v59
    // lot 3) : aucun accès au template du bouton enfant depuis le
    // code. Le code ne pose que le contenu du bouton (langue,
    // RefreshButtonContent) et écoute son clic.

    #endregion

    #region Langue (textes par défaut localisés, v56)

    // --- Langue de l'interface du contrôle (v56) ---
    // Textes embarqués (FR/EN/DE/ES) : le contrôle se suffit à
    // lui-même, sans le gestionnaire de langue de la vitrine.
    // La langue effective vient de UiLanguage, sinon de la
    // Language héritée ; hors des 4 langues, les textes
    // retombent en anglais (Samuel, 2026-12-01, décision v55
    // étendue à FilePicker en v56). Résolution à l'usage : les
    // DPs Filter / DialogTitle / ButtonContent / Watermark ne
    // sont jamais réécrits — null veut dire « table », une
    // valeur explicite (locale, Style ou Binding) gagne
    // toujours. La résolution de la langue (quelle table) est
    // partagée : LanguageResolver (Common.cs, v56) — même
    // logique que RichTextBoxCustom ; les textes vivent dans la
    // table partagée StringTable (Common.cs, v59).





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

    // Rafraîchit tout ce qui dépend de la langue et qui est
    // affiché en continu : contenu du bouton et texte d'aide.
    // Le titre et le filtre du dialogue sont résolus à
    // l'ouverture (FilePickerDialogue.FiltreAPoser / TitreEffectif), pas ici.
    // Appelé au changement de UiLanguage, au changement de la
    // Language héritée et au Loaded. Chaque méthode appelée
    // garde ses champs null (RA6.1 : template pas encore
    // appliqué pendant le chargement).
    private void RefreshLangueUi()
    {
        RefreshButtonContent();
        RefreshWatermarkText();
    }

    // Contenu effectif du bouton : ButtonContent explicite, ou
    // le texte localisé « Parcourir… » quand ButtonContent vaut
    // null. Posé en code sur le bouton interne (pas de Binding
    // dans le template : la valeur effective dépend de la
    // langue, pas seulement de la DP). Bouton pas encore créé :
    // ne fait rien, OnApplyTemplate rappellera.
    private void RefreshButtonContent()
    {
        if (_browseButton == null) return;
        _browseButton.Content = ButtonContent ?? TexteLangue("FilePicker_Button_Browse", "Browse…");
    }

    // Texte d'aide effectif : Watermark explicite (vide = pas
    // de texte d'aide), ou le texte localisé quand Watermark
    // vaut null. Posé en code sur le TextBlock du template
    // (même raison que RefreshButtonContent).
    private void RefreshWatermarkText()
    {
        if (_watermarkText == null) return;
        _watermarkText.Text = Watermark ?? TexteLangue("FilePicker_Watermark_NoFile", "No file selected");
    }

    // Titre effectif du dialogue : DialogTitle explicite, ou
    // le titre localisé de la table.
    private string TitreEffectif()
    {
        return DialogTitle ?? TexteLangue("FilePicker_Dialog_Title", "Choose a file");
    }

    #endregion

    #region Template et événements

    /// <summary>
    /// Événement levé quand l'utilisateur choisit un fichier dans la
    /// boîte de dialogue (clic sur « Ouvrir » / « Enregistrer »).
    /// Le chemin choisi est dans e.FilePath (v56 ; c'est aussi la
    /// nouvelle valeur de SelectedFilePath). Si l'utilisateur annule,
    /// l'événement n'est PAS levé et SelectedFilePath ne change pas.
    /// Un chemin tapé à la main (IsEditable) ne lève PAS cet événement.
    /// En XAML : FilePicked="MonFichier_FilePicked".
    /// En code : monFichier.FilePicked += (s, e) =&gt; { string p = e.FilePath; };
    /// </summary>
    public static readonly RoutedEvent FilePickedEvent = EventManager.RegisterRoutedEvent(
        nameof(FilePicked), RoutingStrategy.Bubble, typeof(FilePickedEventHandler), typeof(FilePickerCustom));

    /// <summary>FilePicked.</summary>
    public event FilePickedEventHandler FilePicked
    {
        add => AddHandler(FilePickedEvent, value);
        remove => RemoveHandler(FilePickedEvent, value);
    }

    // La Language héritée change (xml:lang de la fenêtre, bascule
    // de langue de l'app hôte) : les textes par défaut suivent,
    // comme au changement de UiLanguage (v56). Les méthodes de
    // rafraîchissement gardent leurs champs null (template pas
    // encore appliqué pendant le chargement : aucun plantage).
    /// <summary>OnPropertyChanged(DependencyPropertyChangedEventArgs).</summary>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == LanguageProperty) RefreshLangueUi();
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new FilePickerCustomAutomationPeer(this);

    // Accessibilité (UIA) : lève le changement de valeur pour les
    // clients d'accessibilité, seulement si un client écoute.
    private void LeverChangementValeurUIA(object? ancienneValeur, object? nouvelleValeur)
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)) return;
        UIElementAutomationPeer.CreatePeerForElement(this)?.RaisePropertyChangedEvent(
            ValuePatternIdentifiers.ValueProperty, ancienneValeur, nouvelleValeur);
    }

    /// <summary>OnApplyTemplate().</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // RA6.3 : on se désabonne d'abord (sécurité si le template
        // est réappliqué).
        if (_browseButton != null)
        {
            _browseButton.Click -= BrowseButton_Click;
        }

        _glowBorder = GetTemplateChild("PART_GlowBorder") as Border;
        _pathTextBox = GetTemplateChild("PART_PathTextBox") as Controls.TextBox;
        _watermarkText = GetTemplateChild("PART_Watermark") as Controls.TextBlock;
        _browseButton = GetTemplateChild("PART_BrowseButton") as Controls.Button;
        Grid? fieldGrid = GetTemplateChild("PART_FieldGrid") as Grid;

        if (_browseButton != null)
        {
            _browseButton.Click += BrowseButton_Click;
        }

        // RA6.2 : état visuel initial, à partir des valeurs actuelles
        // (les triggers ne se déclenchent que sur une transition).
        RefreshReadOnly();
        RefreshButtonContent();
        RefreshWatermarkText();
        RefreshTextBoxVisibility();
        RefreshNeon();
        AttachBadge(fieldGrid);
        RefreshBadge();
    }

    // Zone de texte visible ou juste le bouton (ShowTextBox). Quand
    // c'est juste le bouton, il s'étire sur toute la largeur (il prend
    // les 2 colonnes de la grille), sans marge à gauche, et le cadre
    // du champ (PART_GlowBorder) est masqué : il ne reste vraiment que
    // le bouton. La zone de texte est masquée.
    private void RefreshTextBoxVisibility()
    {
        if (_pathTextBox == null || _browseButton == null) return;
        if (ShowTextBox)
        {
            _pathTextBox.Visibility = Visibility.Visible;
            if (_glowBorder != null) _glowBorder.Visibility = Visibility.Visible;
            _browseButton.SetValue(Controls.Grid.ColumnProperty, 1);
            _browseButton.SetValue(Controls.Grid.ColumnSpanProperty, 1);
            _browseButton.HorizontalAlignment = WPF.HorizontalAlignment.Right;
            _browseButton.Margin = new Thickness(8, 0, 0, 0);
        }
        else
        {
            _pathTextBox.Visibility = Visibility.Collapsed;
            if (_glowBorder != null) _glowBorder.Visibility = Visibility.Collapsed;
            _browseButton.SetValue(Controls.Grid.ColumnProperty, 0);
            _browseButton.SetValue(Controls.Grid.ColumnSpanProperty, 2);
            _browseButton.HorizontalAlignment = WPF.HorizontalAlignment.Stretch;
            _browseButton.Margin = new Thickness(0);
        }
        // Le rayon des coins du bouton suit le mode par le trigger
        // ShowTextBox du sous-template XAML (complet en bouton
        // seul, coins de droite sinon) : rien à poser ici.
    }

    // Clic sur « Parcourir… » : ouvre la boîte de dialogue.
    // Handler d'entrée utilisateur après chargement : pas de null
    // guard ici (RA6.1 — le clic n'arrive qu'une fois le contrôle
    // chargé). Le clic est ignoré si IsEnabled est faux (RA7.3 :
    // le bouton interne hérite IsEnabled, le Click n'arrive pas ;
    // le test reste là en sécurité).
    private void BrowseButton_Click(object sender, RoutedEventArgs e)
    {
        if (!IsEnabled) return;

        // Mode hors énumération (cast venu de données) : seul Save
        // donne le dialogue d'enregistrement, tout le reste retombe
        // sur Open (échec fermé, comportement établi).
        FileDialog dialog = Mode == FilePickerMode.Save
            ? new SaveFileDialog()
            : new OpenFileDialog();
        // Résolution à l'usage (v56) + bornes (v59, lot 3) : les
        // valeurs posées sur le dialogue passent par
        // FilePickerDialogue (logique pure bornée, fin de fichier),
        // et chaque pose reste gardée (RA5.8) : une valeur venue de
        // données hostiles ne doit ni empêcher l'ouverture ni
        // planter le handler de clic.
        string filtreLocalise = TexteLangue("FilePicker_Dialog_FilterAllFiles", "All files") + "|*.*";
        try
        {
            dialog.Filter = FilePickerDialogue.FiltreAPoser(Filter, filtreLocalise);
        }
        catch (Exception)
        {
            // Second filet (v57, W12) : la coercition SEC-08 a
            // déjà ramené tout filtre mal formé à null, mais si
            // le setter de Filter lève malgré tout, on retombe
            // sur le filtre localisé « tous les fichiers » au
            // lieu de planter l'ouverture.
            try { dialog.Filter = filtreLocalise; } catch (Exception) { }
        }
        try
        {
            string? titre = FilePickerDialogue.TitreAPoser(TitreEffectif());
            if (titre != null) dialog.Title = titre;
        }
        catch (Exception) { }
        // Extension par défaut (Save surtout) : si l'utilisateur tape
        // un nom sans extension, Windows ajoute celle-ci (si
        // AddExtension est vrai). Extension assainie (v59) : une
        // extension absurde (trop longue, caractères interdits)
        // n'est pas posée, le dialogue garde son défaut.
        try
        {
            string? ext = FilePickerDialogue.ExtensionSure(DefaultExt);
            if (ext != null) dialog.DefaultExt = ext;
            dialog.AddExtension = AddExtension;
        }
        catch (Exception) { }

        // Dossier de départ : InitialDirectory explicite s'il est
        // posable, sinon le dossier du fichier déjà choisi (pour
        // rester à côté). Aucune sonde disque ou réseau (v59,
        // lot 3 ; le lot 2 avait déjà retiré la sonde UNC) : le
        // dossier local dérivé est posé tel quel et Windows
        // retombe sur son dossier par défaut s'il n'existe plus —
        // un Directory.Exists synchrone pouvait aussi bloquer sur
        // un lecteur réseau mappé. Un dossier réseau dérivé des
        // données n'est jamais posé (connexion SMB initiée par la
        // librairie) ; un InitialDirectory réseau explicite reste
        // honoré (choix de l'app hôte, pas une sonde).
        string? dossierInitial = FilePickerDialogue.DossierExpliciteAPoser(InitialDirectory)
            ?? FilePickerDialogue.DossierDerive(SelectedFilePath);
        try
        {
            if (dossierInitial != null)
            {
                dialog.InitialDirectory = dossierInitial;
            }
        }
        catch (Exception) { }

        // Nom proposé : celui du fichier déjà choisi (utile en Save :
        // « Enregistrer sous... » propose le même nom). Nom borné
        // et assaini (v59) : un segment trop long ou à caractères
        // interdits (dont le « : » d'un flux alternatif NTFS)
        // n'est pas proposé, le dialogue s'ouvre sans nom.
        try
        {
            string? nom = FilePickerDialogue.NomFichierPropose(SelectedFilePath);
            if (nom != null)
            {
                dialog.FileName = nom;
            }
        }
        catch (Exception) { }

        bool? resultat;
        try
        {
            resultat = dialog.ShowDialog();
        }
        catch (Exception)
        {
            // Dialogue impossible à ouvrir (état refusé par
            // Windows) : traité comme une annulation — rien ne
            // change, aucun événement, pas de crash dans le
            // handler de clic (v59).
            return;
        }
        if (resultat == true && !string.IsNullOrEmpty(dialog.FileName))
        {
            // SetCurrentValue : le choix met à jour la source du
            // Binding TwoWay au lieu de le détruire (RA2.5).
            SetCurrentValue(SelectedFilePathProperty, dialog.FileName);
            RaiseEvent(new FilePickedEventArgs(FilePickedEvent, this, dialog.FileName));
        }
        // Annulé (resultat != true) : rien ne change, pas d'événement.
    }

    #endregion

}

/// <summary>
/// Convertisseur des coins du bouton « Parcourir… » du
/// FilePickerCustom (v59, lot 3) : ne garde que les coins de
/// DROITE d'un CornerRadius (haut-droit et bas-droit), les
/// coins de gauche passent à 0 — le bouton est collé au champ,
/// pas au bord extérieur. Utilisé par le sous-template XAML du
/// bouton ; en mode bouton seul (ShowTextBox faux), un trigger
/// du sous-template pose le CornerRadius complet à la place.
/// Valeur non-CornerRadius : UnsetValue (le binding retombe sur
/// le défaut, aucun crash).
/// </summary>
public sealed class RightOnlyCornerRadiusConverter : IValueConverter
{
    /// <summary>Convert(object, Type, object, CultureInfo).</summary>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is CornerRadius coins
            ? new CornerRadius(0, coins.TopRight, coins.BottomRight, 0)
            : DependencyProperty.UnsetValue;
    }

    /// <summary>ConvertBack(object, Type, object, CultureInfo).</summary>
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

// =====================================================================
// FilePickerDialogue — valeurs posées sur le dialogue Windows
// (v59, lot 3). Logique pure : chaînes seulement, aucun type WPF,
// aucune E/S, aucun appel système dépendant de la plateforme (les
// extractions de dossier/nom sont manuelles (séparateurs \ et /) :
// même résultat que Path.GetDirectoryName/GetFileName sous
// Windows, testables en console sous Linux). Chaque fonction
// borne ce que BrowseButton_Click pose sur le dialogue : une
// valeur venue de données hostiles (binding, JSON, base) ne doit
// ni empêcher l'ouverture ni faire travailler le dialogue sur
// des chaînes absurdes. null = « ne pas poser » (le dialogue
// garde son défaut). SelectedFilePath lui-même n'est jamais
// modifié ici : c'est une chaîne brute documentée comme telle,
// la validation à la consommation reste à l'app hôte.
// =====================================================================
internal static class FilePickerDialogue
{
    /// <summary>Longueur maximale d'un filtre posé (au-delà : repli localisé).</summary>
    internal const int MaxLongueurFiltre = 4096;

    /// <summary>Longueur maximale d'un titre posé (au-delà : titre par défaut du dialogue).</summary>
    internal const int MaxLongueurTitre = 1024;

    /// <summary>Longueur maximale d'une extension DefaultExt posée.</summary>
    internal const int MaxLongueurExtension = 64;

    /// <summary>Longueur maximale d'un nom de fichier proposé (limite NTFS d'un segment).</summary>
    internal const int MaxLongueurNomFichier = 255;

    /// <summary>Longueur maximale d'un chemin posé (limite des chemins longs Windows).</summary>
    internal const int MaxLongueurChemin = 32767;

    // Séparateurs de chemin Windows acceptés par les extractions
    // manuelles (Windows accepte les deux).
    private static readonly char[] Separateurs = { '\\', '/' };

    /// <summary>
    /// Filtre à poser : le filtre explicite s'il tient dans la
    /// borne, sinon le repli localisé « tous les fichiers ».
    /// null explicite = repli (sémantique v56). Un filtre mal
    /// formé mais court passe ici et retombe au setter (catch
    /// dans BrowseButton_Click, v57 W12).
    /// </summary>
    internal static string FiltreAPoser(string? filtreExplicite, string filtreLocalise)
        => filtreExplicite != null && filtreExplicite.Length <= MaxLongueurFiltre
            ? filtreExplicite
            : filtreLocalise;

    /// <summary>
    /// Titre à poser, ou null = ne pas poser (titre absurde : le
    /// dialogue garde son titre par défaut). "" reste posé
    /// (dialogue sans titre, sémantique établie de DialogTitle).
    /// </summary>
    internal static string? TitreAPoser(string titreEffectif)
        => titreEffectif.Length <= MaxLongueurTitre ? titreEffectif : null;

    /// <summary>
    /// Extension DefaultExt assainie, ou null = ne pas poser.
    /// Espaces de bord retirés, points de tête retirés (« .json »
    /// et « json » marchent, comme avant) ; refusée si vide, trop
    /// longue, à caractères interdits dans un nom de fichier, à
    /// espaces intérieurs, ou terminée/doublée de points
    /// (« gz. », « tar..gz » donneraient des noms bizarres). Un
    /// point intérieur simple (« tar.gz ») reste permis.
    /// </summary>
    internal static string? ExtensionSure(string? extension)
    {
        if (string.IsNullOrWhiteSpace(extension)) return null;
        string ext = extension.Trim().TrimStart('.');
        if (ext.Length == 0 || ext.Length > MaxLongueurExtension) return null;
        foreach (char c in ext)
        {
            if (EstInterditNomFichier(c) || char.IsWhiteSpace(c)) return null;
        }
        if (ext.EndsWith(".", StringComparison.Ordinal)
            || ext.Contains("..", StringComparison.Ordinal)) return null;
        return ext;
    }

    /// <summary>
    /// Nom de fichier à proposer (dialog.FileName), ou null = ne
    /// pas poser. Dernier segment du chemin (extraction
    /// manuelle) ; refusé si vide, plus long que la limite NTFS
    /// d'un segment, à caractères interdits (dont le « : » d'un
    /// flux alternatif NTFS, « fichier.txt:hidden »), ou égal à
    /// « . » / « .. ». Un nom réservé (CON, NUL...) reste
    /// proposé : c'est le dialogue Windows qui le refuse à la
    /// confirmation (ValidateNames, défaut intact).
    /// </summary>
    internal static string? NomFichierPropose(string? chemin)
    {
        if (string.IsNullOrEmpty(chemin)) return null;
        int sep = chemin.LastIndexOfAny(Separateurs);
        string nom = sep >= 0 ? chemin.Substring(sep + 1) : chemin;
        if (nom.Length == 0 || nom.Length > MaxLongueurNomFichier) return null;
        if (nom == "." || nom == "..") return null;
        foreach (char c in nom)
        {
            if (EstInterditNomFichier(c)) return null;
        }
        return nom;
    }

    /// <summary>
    /// Dossier de départ dérivé du chemin choisi, ou null =
    /// laisser Windows choisir. Extraction manuelle du dossier
    /// (tout avant le dernier séparateur ; un chemin qui est
    /// déjà un dossier avec séparateur final donne ce dossier).
    /// Aucune sonde disque ou réseau : le dossier local est posé
    /// tel quel, Windows retombe sur son défaut s'il n'existe
    /// plus. Un dossier réseau (UNC) dérivé des données n'est
    /// jamais posé : la librairie ne doit pas initier de
    /// connexion SMB (gel, fuite d'authentification possible).
    /// </summary>
    internal static string? DossierDerive(string? chemin)
    {
        if (string.IsNullOrEmpty(chemin) || chemin.Length > MaxLongueurChemin) return null;
        int sep = chemin.LastIndexOfAny(Separateurs);
        if (sep < 0) return null;
        string dossier = chemin.Substring(0, sep + 1);
        // Racine lecteur (« C:\ », « \ ») : garder le séparateur
        // final, il fait partie de la racine ; sinon le retirer
        // (« C:\a\ » -> « C:\a »).
        if (dossier.Length > 3) dossier = dossier.TrimEnd(Separateurs);
        if (dossier.Length == 0) return null;
        if (BornesSecurite.EstCheminReseau(dossier)) return null;
        return dossier;
    }

    /// <summary>
    /// Dossier initial explicite à poser, ou null = ne pas poser
    /// (vide/blanc, ou plus long que la limite des chemins longs
    /// Windows). Un dossier réseau explicite reste honoré tel
    /// quel : c'est le choix de l'app hôte, pas une sonde de la
    /// librairie (décision du lot 2, conservée).
    /// </summary>
    internal static string? DossierExpliciteAPoser(string? dossier)
        => !string.IsNullOrWhiteSpace(dossier) && dossier.Length <= MaxLongueurChemin
            ? dossier
            : null;

    // Caractères interdits dans un segment de nom de fichier
    // Windows : contrôles (0-31) + < > : " / \ | ? *. Jeu
    // explicite (pas Path.GetInvalidFileNameChars, qui dépend
    // de la plateforme d'exécution) : même verdict sous Windows
    // et dans les tests console sous Linux.
    private static bool EstInterditNomFichier(char c)
        => c < 32 || c == '<' || c == '>' || c == ':' || c == '"'
            || c == '/' || c == '\\' || c == '|' || c == '?' || c == '*';
}

/// <summary>
/// Peer d'accessibilité (UIA) de <see cref="FilePickerCustom"/> :
/// motif Value sur le chemin choisi (SelectedFilePath). SetValue
/// pose le chemin directement, comme une pose en code.
/// </summary>
public class FilePickerCustomAutomationPeer : FrameworkElementAutomationPeer, IValueProvider
{
    /// <summary>Crée le peer pour le FilePicker donné.</summary>
    public FilePickerCustomAutomationPeer(FilePickerCustom owner) : base(owner) { }

    private FilePickerCustom Controle => (FilePickerCustom)Owner;

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Edit;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(FilePickerCustom);

    // GetPattern est le chemin des vrais clients UIA
    // (GetPatternProvider → GetWrappedPattern → GetPattern) :
    // sans cette surcharge, le GetPattern de base rend null
    // et le motif implémenté par ce peer est invisible aux
    // lecteurs d'écran (audit 2026-12-05 — les scénarios
    // testaient par cast direct, ce qui masquait le trou).
    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.Value ? this : base.GetPattern(patternInterface);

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
    protected override List<AutomationPeer> GetChildrenCore() => new List<AutomationPeer>();

    /// <inheritdoc/>
    public bool IsReadOnly => !Controle.IsEnabled;

    /// <inheritdoc/>
    public string Value => Controle.SelectedFilePath ?? string.Empty;

    /// <inheritdoc/>
    public void SetValue(string value)
    {
        if (!Controle.IsEnabled) throw new ElementNotEnabledException();
        Controle.SelectedFilePath = value ?? string.Empty;
    }
}
