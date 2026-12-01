// CustomObjectWPF — FilePickerCustom
//
// Langue (v56) : les textes par défaut (bouton, titre et filtre
// du dialogue, texte d'aide) suivent UiLanguage (ou la Language
// héritée), textes FR/EN/DE/ES embarqués, repli anglais hors
// des 4 langues — même mécanisme que RichTextBoxCustom (v55).
// FilePicked transporte le chemin choisi (e.FilePath, v56).

using Microsoft.Win32;
using System;
using System.Collections.Generic;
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
/// Sens de la boîte de dialogue du FilePickerCustom
/// (comme Visibility en WPF : des options prédéfinies, pas du texte
/// libre). Open = choisir un fichier qui existe (OpenFileDialog),
/// Save = choisir où enregistrer (SaveFileDialog).
/// </summary>
public enum FilePickerMode
{
    Open, // Ouvrir un fichier existant (défaut)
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
/// </summary>
public class FilePickerCustom : Control
{
    #region Dependency Properties

    /// <summary>
    /// Le chemin complet du fichier choisi. "" (défaut) = aucun fichier.
    /// TwoWay : tu peux le lire, le modifier en code, ou le binder
    /// (ex. : SelectedFilePath="{Binding CheminRapport}").
    /// null est ramené à "" (coercition) : la propriété n'est jamais null.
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
        }
    }

    private static object CoerceSelectedFilePath(DependencyObject d, object baseValue)
    {
        return (string?)baseValue ?? string.Empty;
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
    /// </summary>
    public static readonly DependencyProperty FilterProperty =
        DependencyProperty.Register(
            nameof(Filter),
            typeof(string),
            typeof(FilePickerCustom),
            new PropertyMetadata(null));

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
            new PropertyMetadata(new CornerRadius(10), OnCornerRadiusChanged));

    private static void OnCornerRadiusChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FilePickerCustom picker) picker.RefreshButtonCornerRadius();
    }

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
            new PropertyMetadata(new SolidColorBrush(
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
                new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFF0F0F0")),
                OnButtonBackgroundChanged));

    private static void OnButtonBackgroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FilePickerCustom picker) picker.RefreshButtonBackground();
    }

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
            new PropertyMetadata(null, OnButtonBackgroundChanged));

    /// <summary>
    /// Couleur du texte du bouton « Parcourir… ».
    /// null (défaut) = Foreground du contrôle (noir par défaut).
    /// </summary>
    public static readonly DependencyProperty ButtonForegroundProperty =
        DependencyProperty.Register(
            nameof(ButtonForeground),
            typeof(Brush),
            typeof(FilePickerCustom),
            new PropertyMetadata(null, OnButtonForegroundChanged));

    private static void OnButtonForegroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FilePickerCustom picker) picker.RefreshButtonForeground();
    }

    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(FilePickerCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(FilePickerCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(FilePickerCustom),
            new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

    /// <summary>
    /// Texte de la pastille badge (ex. : "3", "Nouveau"). null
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

    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(FilePickerCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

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

    public event RoutedPropertyChangedEventHandler<string> SelectedFilePathChanged
    {
        add => AddHandler(SelectedFilePathChangedEvent, value);
        remove => RemoveHandler(SelectedFilePathChangedEvent, value);
    }

    #endregion

    #region Propriétés

    public string SelectedFilePath
    {
        get => (string)GetValue(SelectedFilePathProperty);
        set => SetValue(SelectedFilePathProperty, value);
    }

    public string? Filter
    {
        get => (string?)GetValue(FilterProperty);
        set => SetValue(FilterProperty, value);
    }

    public string? DialogTitle
    {
        get => (string?)GetValue(DialogTitleProperty);
        set => SetValue(DialogTitleProperty, value);
    }

    public FilePickerMode Mode
    {
        get => (FilePickerMode)GetValue(ModeProperty);
        set => SetValue(ModeProperty, value);
    }

    public object ButtonContent
    {
        get => GetValue(ButtonContentProperty);
        set => SetValue(ButtonContentProperty, value);
    }

    public string? InitialDirectory
    {
        get => (string?)GetValue(InitialDirectoryProperty);
        set => SetValue(InitialDirectoryProperty, value);
    }

    public string UiLanguage
    {
        get => (string)GetValue(UiLanguageProperty);
        set => SetValue(UiLanguageProperty, value);
    }

    public bool IsEditable
    {
        get => (bool)GetValue(IsEditableProperty);
        set => SetValue(IsEditableProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public Brush? FocusedBorderBrush
    {
        get => (Brush?)GetValue(FocusedBorderBrushProperty);
        set => SetValue(FocusedBorderBrushProperty, value);
    }

    public string? Watermark
    {
        get => (string?)GetValue(WatermarkProperty);
        set => SetValue(WatermarkProperty, value);
    }

    public Brush WatermarkColor
    {
        get => (Brush)GetValue(WatermarkColorProperty);
        set => SetValue(WatermarkColorProperty, value);
    }

    public Brush? HoverBackground
    {
        get => (Brush?)GetValue(HoverBackgroundProperty);
        set => SetValue(HoverBackgroundProperty, value);
    }

    public Brush? HoverBorderBrush
    {
        get => (Brush?)GetValue(HoverBorderBrushProperty);
        set => SetValue(HoverBorderBrushProperty, value);
    }

    public Brush ButtonBackground
    {
        get => (Brush)GetValue(ButtonBackgroundProperty);
        set => SetValue(ButtonBackgroundProperty, value);
    }

    public Brush? ButtonHoverBackground
    {
        get => (Brush?)GetValue(ButtonHoverBackgroundProperty);
        set => SetValue(ButtonHoverBackgroundProperty, value);
    }

    public Brush? ButtonForeground
    {
        get => (Brush?)GetValue(ButtonForegroundProperty);
        set => SetValue(ButtonForegroundProperty, value);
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

    public string? BadgeText
    {
        get => (string?)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    public Brush? BadgeBackground
    {
        get => (Brush?)GetValue(BadgeBackgroundProperty);
        set => SetValue(BadgeBackgroundProperty, value);
    }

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
    public bool ShowTextBox
    {
        get => (bool)GetValue(ShowTextBoxProperty);
        set => SetValue(ShowTextBoxProperty, value);
    }

    #endregion

    #region Constructeur

    public FilePickerCustom()
    {
        // Défauts neutres posés avec SetCurrentValue (RA5.3) : un
        // Style qui définit Background ou BorderBrush reprend le
        // dessus normalement. Taille de base 200 x 32 (RA5.7),
        // bordure #FFABADB3 (thème blanc), Padding 8,2 : le chemin
        // ne touche pas les coins arrondis.
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        SetCurrentValue(BorderBrushProperty, new SolidColorBrush(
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

        Template = BuildTemplate();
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

    // La lueur est appliquée sur la bordure du champ ("glowBorder"),
    // PAS sur le contrôle entier : le texte reste net (sinon ClearType
    // désactivé + flou). RA8.1 / RA8.2.
    private Border? _glowBorder;
    private Controls.TextBox? _pathTextBox;
    private Controls.TextBlock? _watermarkText;
    private Controls.Button? _browseButton;
    private Controls.Border? _browseButtonBorder;
    private bool _isBrowseHovered;

    // Fond du bouton au survol quand ButtonHoverBackground vaut null
    // (gris un peu plus foncé que ButtonBackground, visible sur fond
    // clair comme sur fond sombre).
    private static readonly Brush DefaultButtonHoverBackground =
        new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFE0E0E0"));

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

    // La bordure du bouton vit dans le template du bouton : elle
    // n'est pas encore créée quand OnApplyTemplate du contrôle tourne
    // (le template du bouton s'applique après). On la retrouve à la
    // demande (même piège que SearchBoxCustom, v24).
    private void EnsureBrowseButtonBorder()
    {
        _browseButtonBorder ??= _browseButton?.Template?.FindName("browseButtonBorder", _browseButton) as Controls.Border;
    }

    // Le bouton suit les coins du champ. En mode normal, juste les coins
    // de DROITE (coins de gauche à 0 : il est collé au champ, pas au bord
    // extérieur). En mode bouton seul (ShowTextBox = faux), le CornerRadius
    // COMPLET : le bouton est tout seul, il doit avoir les 4 coins arrondis
    // (sinon il paraissait carré, alors que le champ est arrondi).
    private void RefreshButtonCornerRadius()
    {
        EnsureBrowseButtonBorder();
        if (_browseButtonBorder != null)
        {
            _browseButtonBorder.CornerRadius = ShowTextBox
                ? new CornerRadius(0, CornerRadius.TopRight, CornerRadius.BottomRight, 0)
                : CornerRadius;
        }
    }

    // Fond du bouton : au survol, ButtonHoverBackground (ou le gris
    // de repli) ; sinon ButtonBackground.
    private void RefreshButtonBackground()
    {
        RefreshButtonCornerRadius();
        if (_browseButtonBorder == null) return;
        _browseButtonBorder.Background = _isBrowseHovered
            ? (ButtonHoverBackground ?? DefaultButtonHoverBackground)
            : ButtonBackground;
    }

    // Texte du bouton : ButtonForeground, ou Foreground du contrôle.
    private void RefreshButtonForeground()
    {
        if (_browseButton == null) return;
        _browseButton.Foreground = ButtonForeground ?? Foreground;
    }

    // Le template du bouton s'applique après celui du contrôle : au
    // OnApplyTemplate, la bordure du bouton n'existe pas encore, donc
    // RefreshButtonBackground (fond + coins) ne fait rien. Au Loaded,
    // le template est appliqué : on pose le fond et les coins, sans
    // attendre un premier survol.
    private void BrowseButton_Loaded(object sender, RoutedEventArgs e)
    {
        RefreshButtonBackground();
    }

    private void BrowseButton_MouseEnter(object sender, MouseEventArgs e)
    {
        _isBrowseHovered = true;
        RefreshButtonBackground();
    }

    private void BrowseButton_MouseLeave(object sender, MouseEventArgs e)
    {
        _isBrowseHovered = false;
        RefreshButtonBackground();
    }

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
    // logique que RichTextBoxCustom, les tables restent ici.

    private static readonly Dictionary<string, string> TextesFr = new()
    {
        { "FilePicker_Button_Browse", "Parcourir…" },
        { "FilePicker_Dialog_Title", "Choisir un fichier" },
        { "FilePicker_Dialog_FilterAllFiles", "Tous les fichiers" },
        { "FilePicker_Watermark_NoFile", "Aucun fichier choisi" },
    };

    private static readonly Dictionary<string, string> TextesEn = new()
    {
        { "FilePicker_Button_Browse", "Browse…" },
        { "FilePicker_Dialog_Title", "Choose a file" },
        { "FilePicker_Dialog_FilterAllFiles", "All files" },
        { "FilePicker_Watermark_NoFile", "No file selected" },
    };

    private static readonly Dictionary<string, string> TextesDe = new()
    {
        { "FilePicker_Button_Browse", "Durchsuchen…" },
        { "FilePicker_Dialog_Title", "Datei auswählen" },
        { "FilePicker_Dialog_FilterAllFiles", "Alle Dateien" },
        { "FilePicker_Watermark_NoFile", "Keine Datei ausgewählt" },
    };

    private static readonly Dictionary<string, string> TextesEs = new()
    {
        { "FilePicker_Button_Browse", "Examinar…" },
        { "FilePicker_Dialog_Title", "Elegir un archivo" },
        { "FilePicker_Dialog_FilterAllFiles", "Todos los archivos" },
        { "FilePicker_Watermark_NoFile", "Ningún archivo seleccionado" },
    };

    // Texte d'interface dans la langue effective : table
    // embarquée choisie par LanguageResolver (UiLanguage, sinon
    // Language héritée ; hors fr/de/es -> anglais), sinon le
    // repli anglais du site d'appel si la clé est absente.
    private string TexteLangue(string cle, string repliAnglais)
    {
        Dictionary<string, string> table =
            LanguageResolver.ResolveTableKey(UiLanguage, Language.IetfLanguageTag) switch
            {
                "fr" => TextesFr,
                "de" => TextesDe,
                "es" => TextesEs,
                _ => TextesEn,
            };
        return table.TryGetValue(cle, out string? valeur) ? valeur : repliAnglais;
    }

    // Rafraîchit tout ce qui dépend de la langue et qui est
    // affiché en continu : contenu du bouton et texte d'aide.
    // Le titre et le filtre du dialogue sont résolus à
    // l'ouverture (FiltreEffectif / TitreEffectif), pas ici.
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

    // Filtre effectif du dialogue : Filter explicite, ou le
    // filtre localisé « tous les fichiers » (libellé de la
    // table + pattern *.*).
    private string FiltreEffectif()
    {
        return Filter ?? (TexteLangue("FilePicker_Dialog_FilterAllFiles", "All files") + "|*.*");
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
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.Property == LanguageProperty) RefreshLangueUi();
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // RA6.3 : on se désabonne d'abord (sécurité si le template
        // est réappliqué).
        if (_browseButton != null)
        {
            _browseButton.Click -= BrowseButton_Click;
            _browseButton.MouseEnter -= BrowseButton_MouseEnter;
            _browseButton.MouseLeave -= BrowseButton_MouseLeave;
            _browseButton.Loaded -= BrowseButton_Loaded;
        }

        _glowBorder = Template.FindName("glowBorder", this) as Border;
        _pathTextBox = Template.FindName("pathTextBox", this) as Controls.TextBox;
        _watermarkText = Template.FindName("watermark", this) as Controls.TextBlock;
        _browseButton = Template.FindName("browseButton", this) as Controls.Button;
        Grid? fieldGrid = Template.FindName("fieldGrid", this) as Grid;
        // La bordure du bouton n'existe pas encore ici (son template
        // s'applique après) : EnsureBrowseButtonBorder la retrouve
        // à la demande, la première fois qu'on en a besoin.
        _browseButtonBorder = null;

        if (_browseButton != null)
        {
            _browseButton.Click += BrowseButton_Click;
            _browseButton.MouseEnter += BrowseButton_MouseEnter;
            _browseButton.MouseLeave += BrowseButton_MouseLeave;
            _browseButton.Loaded += BrowseButton_Loaded;
        }

        // RA6.2 : état visuel initial, à partir des valeurs actuelles
        // (les triggers ne se déclenchent que sur une transition).
        RefreshReadOnly();
        RefreshButtonBackground();
        RefreshButtonForeground();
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
    // du champ (glowBorder) est masqué : il ne reste vraiment que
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
        // Le rayon des coins suit le mode : complet en bouton seul.
        RefreshButtonCornerRadius();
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

        FileDialog dialog = Mode == FilePickerMode.Save
            ? new SaveFileDialog()
            : new OpenFileDialog();
        // Résolution à l'usage (v56) : valeur explicite si
        // l'app en a posé une, sinon le texte localisé de la
        // table (les DPs ne sont jamais réécrits).
        // Filtre mal formé (v57, W12) : le setter de Filter lève
        // ArgumentException — on retombe alors sur le filtre localisé
        // « tous les fichiers » au lieu de planter l'ouverture du
        // dialogue.
        try
        {
            dialog.Filter = FiltreEffectif();
        }
        catch (ArgumentException)
        {
            dialog.Filter = TexteLangue("FilePicker_Dialog_FilterAllFiles", "All files") + "|*.*";
        }
        dialog.Title = TitreEffectif();
        // Extension par défaut (Save surtout) : si l'utilisateur tape
        // un nom sans extension, Windows ajoute celle-ci (si
        // AddExtension est vrai). Sans le point : « json », pas « .json ».
        if (!string.IsNullOrEmpty(DefaultExt))
            dialog.DefaultExt = DefaultExt.TrimStart('.');
        dialog.AddExtension = AddExtension;

        // Dossier de départ : InitialDirectory si défini, sinon le
        // dossier du fichier déjà choisi (pour rester à côté).
        string? dossierInitial = InitialDirectory;
        if (string.IsNullOrWhiteSpace(dossierInitial)
            && !string.IsNullOrEmpty(SelectedFilePath))
        {
            try
            {
                string? dossier = System.IO.Path.GetDirectoryName(SelectedFilePath);
                if (!string.IsNullOrEmpty(dossier) && System.IO.Directory.Exists(dossier))
                {
                    dossierInitial = dossier;
                }
            }
            catch (Exception)
            {
                // Chemin invalide : on laisse Windows choisir.
            }
        }
        if (!string.IsNullOrWhiteSpace(dossierInitial))
        {
            dialog.InitialDirectory = dossierInitial;
        }

        // Nom proposé : celui du fichier déjà choisi (utile en Save :
        // « Enregistrer sous... » propose le même nom).
        if (!string.IsNullOrEmpty(SelectedFilePath))
        {
            dialog.FileName = System.IO.Path.GetFileName(SelectedFilePath);
        }

        bool? resultat = dialog.ShowDialog();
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

    #region Template

    private Controls.ControlTemplate BuildTemplate()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        // Grille racine : DEUX couches superposées.
        // - "glowBorder" : le fond + la bordure du champ (c'est elle
        //   qui porte la lueur néon).
        // - la grille de contenu (chemin + bouton), SANS effet
        //   -> reste nette et lisible.
        FrameworkElementFactory rootGrid = new(typeof(Controls.Grid));
        rootGrid.Name = "fieldGrid";

        FrameworkElementFactory colField = new(typeof(ColumnDefinition));
        colField.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
        FrameworkElementFactory colButton = new(typeof(ColumnDefinition));
        colButton.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        rootGrid.AppendChild(colField);
        rootGrid.AppendChild(colButton);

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

        // Grille de contenu : [chemin | bouton].
        // Marge = le Padding du contrôle (rien ne touche les coins arrondis).
        FrameworkElementFactory grid = new(typeof(Controls.Grid));
        grid.SetValue(Controls.Grid.ColumnSpanProperty, 2);
        grid.SetBinding(
            FrameworkElement.MarginProperty,
            new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });

        FrameworkElementFactory colText = new(typeof(ColumnDefinition));
        colText.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
        FrameworkElementFactory colBrowse = new(typeof(ColumnDefinition));
        colBrowse.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
        grid.AppendChild(colText);
        grid.AppendChild(colBrowse);

        // Champ du chemin : un vrai TextBox, sans sa propre bordure
        // (la bordure, c'est glowBorder). Son texte est lié en TwoWay
        // à SelectedFilePath, mis à jour à chaque lettre : quand
        // IsEditable est vrai, taper met à jour la propriété tout de
        // suite ; quand il est faux, le champ est en lecture seule et
        // seul le dialogue (ou le code) change le chemin.
        FrameworkElementFactory pathTextBox = new(typeof(Controls.TextBox));
        pathTextBox.Name = "pathTextBox";
        pathTextBox.SetValue(Controls.Grid.ColumnProperty, 0);
        pathTextBox.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        pathTextBox.SetValue(Controls.Control.BorderThicknessProperty, new Thickness(0));
        pathTextBox.SetValue(Controls.Control.BackgroundProperty, Media.Brushes.Transparent);
        pathTextBox.SetValue(Controls.Control.PaddingProperty, new Thickness(0));
        pathTextBox.SetBinding(
            Controls.Control.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
        pathTextBox.SetBinding(
            Controls.Control.FontSizeProperty,
            new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });
        pathTextBox.SetBinding(
            Controls.TextBox.TextProperty,
            new WPF.Data.Binding(nameof(SelectedFilePath))
            {
                RelativeSource = templatedParent,
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
            });

        // Texte d'aide : visible seulement quand aucun fichier n'est
        // choisi (trigger sur SelectedFilePath = ""). Ne capte pas les
        // clics : on peut cliquer "à travers" pour mettre le focus
        // dans le champ. Opacité fixe 0,6, comme un vrai placeholder.
        FrameworkElementFactory watermark = new(typeof(Controls.TextBlock));
        watermark.Name = "watermark";
        watermark.SetValue(Controls.Grid.ColumnProperty, 0);
        watermark.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        watermark.SetValue(UIElement.IsHitTestVisibleProperty, false);
        watermark.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        watermark.SetValue(UIElement.OpacityProperty, 0.6);
        // Texte posé en code (RefreshWatermarkText, v56) : la
        // valeur effective dépend de la langue (Watermark null
        // = texte localisé), un Binding direct sur la DP ne
        // peut pas l'exprimer.
        watermark.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            new WPF.Data.Binding(nameof(WatermarkColor)) { RelativeSource = templatedParent });
        watermark.SetBinding(
            Controls.TextBlock.FontSizeProperty,
            new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });

        // Bouton « Parcourir… » : un vrai bouton, cliquable, avec un
        // fond de survol posé en code (RefreshButtonBackground).
        // Focusable = faux : le focus reste dans le champ (et le
        // clic ne fait pas perdre le focus au champ).
        FrameworkElementFactory browseButton = new(typeof(Controls.Button));
        browseButton.Name = "browseButton";
        browseButton.SetValue(Controls.Grid.ColumnProperty, 1);
        browseButton.SetValue(FrameworkElement.FocusableProperty, false);
        browseButton.SetValue(FrameworkElement.MinWidthProperty, 90.0);
        browseButton.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch);
        browseButton.SetValue(FrameworkElement.MarginProperty, new Thickness(8, 0, 0, 0));
        browseButton.SetValue(FrameworkElement.CursorProperty, Cursors.Hand);
        browseButton.SetValue(Controls.Control.TemplateProperty, BuildBrowseButtonTemplate());
        // Contenu posé en code (RefreshButtonContent, v56) :
        // même raison que le texte d'aide (ButtonContent null
        // = texte localisé selon la langue effective).

        grid.AppendChild(pathTextBox);
        grid.AppendChild(watermark);
        grid.AppendChild(browseButton);
        rootGrid.AppendChild(border);
        rootGrid.AppendChild(grid);

        Controls.ControlTemplate template = new(typeof(FilePickerCustom));
        template.VisualTree = rootGrid;

        // Survol : fond HoverBackground, ou Background si non défini
        // (FirstNonNullBrushConverter : premier Brush non nul).
        Trigger hoverBackgroundTrigger = new()
        {
            Property = UIElement.IsMouseOverProperty,
            Value = true
        };
        MultiBinding hoverBackgroundBinding = new() { Converter = new FirstNonNullBrushConverter() };
        hoverBackgroundBinding.Bindings.Add(new WPF.Data.Binding(nameof(HoverBackground)) { RelativeSource = templatedParent });
        hoverBackgroundBinding.Bindings.Add(new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
        hoverBackgroundTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "glowBorder",
            Value = hoverBackgroundBinding
        });
        template.Triggers.Add(hoverBackgroundTrigger);

        // Survol : bordure HoverBorderBrush, ou BorderBrush si non définie.
        // (Ajouté AVANT le focus : quand le champ a le focus ET la souris
        // dessus, c'est le focus qui gagne, comme sur les autres champs.)
        Trigger hoverBorderTrigger = new()
        {
            Property = UIElement.IsMouseOverProperty,
            Value = true
        };
        MultiBinding hoverBorderBinding = new() { Converter = new FirstNonNullBrushConverter() };
        hoverBorderBinding.Bindings.Add(new WPF.Data.Binding(nameof(HoverBorderBrush)) { RelativeSource = templatedParent });
        hoverBorderBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
        hoverBorderTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BorderBrushProperty,
            TargetName = "glowBorder",
            Value = hoverBorderBinding
        });
        template.Triggers.Add(hoverBorderTrigger);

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

        // Aucun fichier choisi ET zone de texte affichée : le texte
        // d'aide apparaît. (Si ShowTextBox est faux, il n'y a pas de
        // zone de texte, donc pas de texte d'aide non plus.)
        MultiTrigger emptyTrigger = new();
        emptyTrigger.Conditions.Add(new Condition
        {
            Property = SelectedFilePathProperty,
            Value = ""
        });
        emptyTrigger.Conditions.Add(new Condition
        {
            Property = ShowTextBoxProperty,
            Value = true
        });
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

    /// <summary>
    /// Template du bouton « Parcourir… » : une bordure (le fond de
    /// survol est posé en code, RefreshButtonBackground) + le contenu
    /// (contenu effectif du bouton, posé par RefreshButtonContent,
    /// affiché par le ContentPresenter). Les coins de
    /// gauche sont à 0, ceux de droite suivent le CornerRadius du
    /// champ (RefreshButtonCornerRadius).
    /// </summary>
    private static Controls.ControlTemplate BuildBrowseButtonTemplate()
    {
        FrameworkElementFactory border = new(typeof(Controls.Border));
        border.Name = "browseButtonBorder";
        border.SetValue(Controls.Border.BackgroundProperty, Media.Brushes.Transparent);

        // NOTE : "Content" en chaîne, pas nameof(Content) : la classe
        // FilePickerCustom n'a pas de propriété Content (c'est le
        // Button, le TemplatedParent de ce template, qui l'a).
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

    #endregion
}
