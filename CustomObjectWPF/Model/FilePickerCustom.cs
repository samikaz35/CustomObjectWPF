// CustomObjectWPF — FilePickerCustom
//
// Langue : les textes par défaut (bouton, titre et filtre du
// dialogue, texte d'aide) suivent UiLanguage (ou la Language
// héritée), textes FR/EN/DE/ES embarqués, repli anglais hors
// des 4 langues — même mécanisme que RichTextBoxCustom.
// FilePicked transporte le chemin choisi (e.FilePath, v56).
// Template en XAML : Model/FilePickerCustom.xaml, fusionne
// par Themes/Generic.xaml ; parties PART_... documentees sur
// la classe. Dialogue durci : valeurs posees bornees par
// FilePickerDialogue (logique pure, fin de fichier).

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
/// Arguments de l'événement FilePicked : le chemin complet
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
    // Invocation typée (VAL-13) : sans cette surcharge, WPF
    // appelle le handler par DynamicInvoke et emballe son
    // exception dans TargetInvocationException ; l'appel
    // direct la laisse remonter telle quelle (parité WPF :
    // ses EventArgs typés font pareil). Repli sur la base
    // pour un handler d'un autre type de délégué (ex. :
    // RoutedEventHandler posé par AddHandler).
    /// <summary>InvokeEventHandler : appel direct du handler typé, exception du handler remontée telle quelle (VAL-13).</summary>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        if (genericHandler is FilePickedEventHandler handler)
            handler(genericTarget, this);
        else
            base.InvokeEventHandler(genericHandler, genericTarget);
    }
}

/// <summary>
/// Handler de l'événement FilePicked : reçoit des
/// FilePickedEventArgs, donc e.FilePath est directement lisible.
/// Les handlers existants en (object, RoutedEventArgs) et les
/// lambdas (s, e) =&gt; continuent de compiler (contravariance :
/// FilePickedEventArgs dérive de RoutedEventArgs) ; seul du code
/// qui typerait explicitement un RoutedEventHandler pour cet
/// événement devrait passer à FilePickedEventHandler.
/// </summary>
public delegate void FilePickedEventHandler(object sender, FilePickedEventArgs e);

/// <summary>
/// Arguments de l'événement FilesDropped : les chemins
/// déposés sur le FilePickerCustom (glisser-déposer,
/// nouveau v61), levé AVANT la pose de SelectedFilePath.
/// Poser e.Handled = true dans le handler = veto : aucun
/// chemin n'est posé (c'est le point de validation de
/// l'app hôte : extensions, dossiers, politique maison —
/// la librairie ne filtre rien et ne touche pas au
/// disque). Sans veto, le premier chemin de FilePaths
/// devient SelectedFilePath. Pour poser un autre chemin
/// que le premier, veto d'abord, puis pose ton chemin.
/// </summary>
public class FilesDroppedEventArgs : RoutedEventArgs
{
    /// <summary>FilesDroppedEventArgs(RoutedEvent, object, IReadOnlyList&lt;string&gt;, int, bool).</summary>
    public FilesDroppedEventArgs(RoutedEvent routedEvent, object source,
        IReadOnlyList<string> filePaths, int totalCount, bool wasTruncated)
        : base(routedEvent, source)
    {
        if (filePaths == null) throw new ArgumentNullException(nameof(filePaths));
        // Copie défensive figée : la liste remise à l'app ne
        // peut pas être modifiée après coup (ni par l'app, ni
        // par un dépôt suivant).
        var copie = new string[filePaths.Count];
        for (int i = 0; i < copie.Length; i++) copie[i] = filePaths[i];
        FilePaths = new ReadOnlyCollection<string>(copie);
        TotalCount = totalCount;
        WasTruncated = wasTruncated;
    }

    /// <summary>
    /// Chemins acceptés du dépôt (jamais vide quand
    /// l'événement part) : chaînes brutes non validées,
    /// chacune d'au plus 32 767 caractères, 1 024 au
    /// maximum. Sans veto, FilePaths[0] devient
    /// SelectedFilePath.
    /// </summary>
    public IReadOnlyList<string> FilePaths { get; }

    /// <summary>
    /// Nombre de chemins reçus du dépôt avant bornage
    /// (entrées nulles ou vides exclues).
    /// </summary>
    public int TotalCount { get; }

    /// <summary>
    /// Vrai si TotalCount dépasse le plafond de 1 024
    /// chemins acceptés : FilePaths est alors tronquée
    /// (la troncature n'est jamais silencieuse).
    /// </summary>
    public bool WasTruncated { get; }

    // Invocation typée (VAL-13) : même patron que
    // FilePickedEventArgs — appel direct du handler typé,
    // exception du handler remontée telle quelle (le
    // contrôle la traite en échec fermé : pas de pose).
    /// <summary>InvokeEventHandler : appel direct du handler typé, exception du handler remontée telle quelle (VAL-13).</summary>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        if (genericHandler is FilesDroppedEventHandler handler)
            handler(genericTarget, this);
        else
            base.InvokeEventHandler(genericHandler, genericTarget);
    }
}

/// <summary>
/// Handler de l'événement FilesDropped : reçoit des
/// FilesDroppedEventArgs (e.FilePaths, e.TotalCount,
/// e.WasTruncated). Poser e.Handled = true = veto (aucun
/// chemin posé).
/// </summary>
public delegate void FilesDroppedEventHandler(object sender, FilesDroppedEventArgs e);

/// <summary>
/// Champ en lecture seule qui affiche le chemin d'un fichier + bouton
/// « Parcourir… » qui ouvre la boîte de dialogue Windows.
/// Le chemin choisi est dans SelectedFilePath (TwoWay : lisible et
/// modifiable en code, bindable en XAML) et l'événement FilePicked
/// est déclenché quand l'utilisateur choisit un fichier, avec le
/// chemin dans e.FilePath.
/// Si l'utilisateur annule la boîte de dialogue, rien ne change.
/// Ses textes par défaut (bouton, titre et filtre du dialogue,
/// texte d'aide) suivent UiLanguage (ou la Language héritée),
/// textes FR/EN/DE/ES embarqués ; une valeur explicite
/// (Filter, DialogTitle, ButtonContent, Watermark) gagne toujours.
/// Glisser-déposer (nouveau v61) : pose AllowDrop="True"
/// (propriété WPF héritée) et le contrôle accepte les
/// dépôts de fichiers (FileDrop) : FilesDropped part avant
/// la pose (e.Handled = true = veto, le point de
/// validation de l'app hôte), puis le premier chemin
/// accepté devient SelectedFilePath. FilePicked reste
/// réservé au dialogue. En mode Save, le dépôt est refusé.
/// Bornes : 1 024 chemins par dépôt, 32 767 caractères par
/// chemin, aucune E/S disque, aucun filtrage d'extension
/// par la librairie.
/// Template en XAML (Model/FilePickerCustom.xaml, fusionné par
/// Themes/Generic.xaml, v59) : les parties nommées PART_... sont
/// le contrat du template (voir [TemplatePart] ci-dessous). Le
/// sous-template du bouton « Parcourir… » est une ressource XAML
/// du même dictionnaire, entièrement déclaratif (fond, survol et
/// coins par bindings et triggers du sous-template, patron
/// Expander lot 2) : le code n'accède jamais au template du
/// bouton enfant, il ne pose que son contenu (langue) et écoute
/// son clic.
/// Sécurité : le contrôle ne fait aucune E/S fichier et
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
[TemplatePart(Name = "PART_ValidationText", Type = typeof(ValidationTextBlock))]
public class FilePickerCustom : Control
{
    // Le template vit en XAML (Model/FilePickerCustom.xaml,
    // fusionné par Themes/Generic.xaml). DefaultStyleKey pointe
    // sur FilePickerCustom pour que WPF trouve le style par
    // défaut dans le dictionnaire générique de la librairie.
    static FilePickerCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(FilePickerCustom),
            new FrameworkPropertyMetadata(typeof(FilePickerCustom)));
        // Espace Expander (Samuel 2026-12-18) : Height =
        // taille du champ, l'espace ValidationState s'ajoute
        // en dessous, champ jamais écrasé.
        ValidationHelper.BrancherEspaceExpander(typeof(FilePickerCustom));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(FilePickerCustom));
    }

    #region Dependency Properties

    /// <summary>
    /// Le chemin complet du fichier choisi. "" (défaut) = aucun fichier.
    /// TwoWay : tu peux le lire, le modifier en code, ou le binder
    /// (ex. : SelectedFilePath="{Binding CheminRapport}").
    /// null est ramené à "" (coercition) : la propriété n'est jamais null.
    /// Un chemin de plus de 32767 caractères (limite des chemins
    /// longs Windows) est ramené à "" (coercition, audit v59) :
    /// il ne peut désigner aucun fichier et sa mesure gèlerait
    /// le champ. SÉCURITÉ : c'est une chaîne brute, NON validée (ni extension,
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
        string chemin = (string?)baseValue ?? string.Empty;
        // Borne anti-abus : au-delà de la limite des chemins longs
        // Windows, la chaîne ne peut désigner aucun fichier ;
        // ramenée à "" (échec fermé, jamais tronquée : un chemin
        // tronqué pointerait ailleurs).
        return chemin.Length <= FilePickerDialogue.MaxLongueurChemin ? chemin : string.Empty;
    }

    // Coercition du Filter (correctif SEC-08, v59 ; segments
    // vides : audit v59) : FileDialog valide son Filter au
    // setter et lève ArgumentException quand le nombre de
    // segments séparés par « | » est impair (« a|b|c », « *.txt »
    // seul...) — avant ce correctif, la valeur mal formée
    // restait stockée telle quelle et seul le catch de
    // BrowseButton_Click évitait le plantage du clic
    // « Parcourir ». Ici, un filtre non vide à segments
    // impairs est ramené à null dès la pose : la valeur relue
    // est null, donc le filtre localisé « tous les fichiers »
    // à l'ouverture (sémantique v56 du null), et aucune pose
    // ultérieure de dialog.Filter ne peut lever pour cette
    // valeur. Même verdict pour un segment VIDE (« |*.txt »,
    // « Images| », « ||| », « A|*.txt|B| » — audit v59) : le
    // setter de FileDialog les accepte (segments pairs), mais
    // FileDialog.GetFilterExtensions découpe le filtre avec
    // RemoveEmptyEntries et lève InvalidOperationException
    // (FileDialogInvalidFilterIndex) dans ProcessFileNames
    // quand l'utilisateur confirme — l'exception remonte de
    // HandleItemOk jusqu'à ShowDialog, notre catch la
    // traitait en annulation silencieuse : le fichier choisi
    // était perdu sans aucun signal. Un segment vide n'est
    // jamais un filtre légitime (chaque paire exige un libellé
    // ET un motif) : ramené à null dès la pose. null et ""
    // passent inchangés ("" = posé tel quel, repli au setter
    // gardé par le catch, contrat console TestsFilePicker) ;
    // tout filtre à segments pairs et non vides est conservé
    // au caractère près, quelle que soit sa longueur (le
    // repli de longueur reste à l'ouverture,
    // FilePickerDialogue.FiltreAPoser). Un Binding n'est pas
    // détruit : seule la valeur effective est assainie, comme
    // les autres coercitions.
    private static object CoerceFilter(DependencyObject d, object baseValue)
    {
        if (baseValue is not string filtre || filtre.Length == 0) return baseValue;
        int segments = 1;
        int longueurSegment = 0;
        foreach (char c in filtre)
        {
            if (c == '|')
            {
                if (longueurSegment == 0) return null!;
                segments++;
                longueurSegment = 0;
            }
            else
            {
                longueurSegment++;
            }
        }
        if (longueurSegment == 0) return null!;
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
    /// à l'ouverture, le dialogue retombe sur le filtre
    /// localisé « tous les fichiers » au lieu de lever
    /// ArgumentException comme un OpenFileDialog classique.
    /// Correctif SEC-08 : un filtre non vide au nombre
    /// impair de segments « | » (« a|b|c », « *.txt » seul) ou
    /// à segment vide (« |*.txt », « Images| », « ||| » —
    /// audit v59 : FileDialog lève à la confirmation, pas au
    /// setter) est de plus ramené à null dès la pose
    /// (coercition, voir CoerceFilter) — la valeur relue est
    /// null et le dialogue s'ouvre sur le filtre localisé ; la
    /// protection à l'ouverture reste en place en second filet.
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
            new PropertyMetadata(null, OnButtonContentChanged, FreezableHelper.CoercerContenuPour(() => ButtonContentProperty)));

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
    /// Même mécanisme que RichTextBoxCustom, étendu ici
    /// en v56.
    /// </summary>
    public static readonly DependencyProperty UiLanguageProperty =
        DependencyProperty.Register(
            nameof(UiLanguage),
            typeof(string),
            typeof(FilePickerCustom),
            new PropertyMetadata("", OnUiLanguageChanged, CoerceUiLanguage));

    /// <summary>
    /// Vrai (défaut, v0.2.2) = l'utilisateur peut aussi taper /
    /// coller un chemin à la main dans le champ (SelectedFilePath
    /// se met à jour à chaque lettre), comme les autres champs
    /// de la librairie — le verrouillage par défaut était un bug
    /// (rapport Samuel v0.2.1 : « texte impossible »). Faux = le
    /// champ est en lecture seule, le choix passe par la boîte
    /// de dialogue seulement : mets IsEditable="False" pour
    /// verrouiller. Un chemin tapé peut ne correspondre à aucun
    /// fichier ; la boîte de dialogue, elle, ne rend que des
    /// chemins valides.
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
            new PropertyMetadata(true, OnIsEditableChanged));

    // Coins sains (audit v59, harmonisation TagBoxCustom) :
    // chaque composante non finie ou négative devient 0,
    // plafond 10000 (un rayon fini énorme ne change plus
    // rien visuellement mais coûte une géométrie démesurée).
    private static double CoinSain(double valeur) =>
        Math.Min(10000, Math.Max(0, BornesSecurite.MargeFinie(valeur)));

    private static object CoerceCoins(DependencyObject d, object baseValue)
    {
        CornerRadius coins = (CornerRadius)baseValue;
        return new CornerRadius(
            CoinSain(coins.TopLeft), CoinSain(coins.TopRight),
            CoinSain(coins.BottomRight), CoinSain(coins.BottomLeft));
    }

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
            new PropertyMetadata(new CornerRadius(10), null, CoerceCoins));

    /// <summary>
    /// Couleur de la bordure quand le champ a le focus (clavier).
    /// null (défaut) = garde BorderBrush.
    /// </summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty =
        DependencyProperty.Register(
            nameof(FocusedBorderBrush),
            typeof(Brush),
            typeof(FilePickerCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => FocusedBorderBrushProperty)));

    /// <summary>
    /// Texte d'aide affiché quand aucun fichier n'est choisi.
    /// null (défaut, v56) = texte localisé selon UiLanguage (FR
    /// "Aucun fichier choisi", EN "No file selected", DE "Keine
    /// Datei ausgewählt", ES "Ningún archivo seleccionado") ;
    /// une valeur explicite gagne toujours. Vide = pas de texte
    /// d'aide. Plafond de sécurité : la valeur
    /// effective est tronquée à 256 caractères (comme
    /// TagBoxCustom) ; un texte d'aide légitime tient en
    /// quelques dizaines de caractères.
    /// </summary>
    public static readonly DependencyProperty WatermarkProperty =
        DependencyProperty.Register(
            nameof(Watermark),
            typeof(string),
            typeof(FilePickerCustom),
            new PropertyMetadata(null, OnWatermarkChanged, CoerceWatermark));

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
                (Color)ColorConverter.ConvertFromString("#FF808080")), null, FreezableHelper.CoercerPour(() => WatermarkColorProperty)));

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
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => HoverBackgroundProperty)));

    /// <summary>
    /// Bordure du champ quand la souris est dessus.
    /// null (défaut) = garde BorderBrush.
    /// </summary>
    public static readonly DependencyProperty HoverBorderBrushProperty =
        DependencyProperty.Register(
            nameof(HoverBorderBrush),
            typeof(Brush),
            typeof(FilePickerCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => HoverBorderBrushProperty)));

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
                PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFF0F0F0")), null, FreezableHelper.CoercerPour(() => ButtonBackgroundProperty)));

    /// <summary>
    /// Fond du bouton « Parcourir… » quand la souris est dessus.
    /// null (défaut) = garde ButtonBackground (défaut neutre,
    /// RA5.1 : aucun assombrissement imposé au survol, comme
    /// HoverBackground garde Background). Pose un pinceau
    /// pour un effet de survol.
    /// </summary>
    public static readonly DependencyProperty ButtonHoverBackgroundProperty =
        DependencyProperty.Register(
            nameof(ButtonHoverBackground),
            typeof(Brush),
            typeof(FilePickerCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => ButtonHoverBackgroundProperty)));

    /// <summary>
    /// Couleur du texte du bouton « Parcourir… ».
    /// null (défaut) = Foreground du contrôle (noir par défaut).
    /// </summary>
    public static readonly DependencyProperty ButtonForegroundProperty =
        DependencyProperty.Register(
            nameof(ButtonForeground),
            typeof(Brush),
            typeof(FilePickerCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => ButtonForegroundProperty)));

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

    // Validation (nouveau v61) : verdict de l'app + message,
    // mécanisme partagé ValidationHelper (Common.cs), miroir
    // du Badge. ValidationState null = éteint (aucun espace) ;
    // état non null = espace du message alloué immédiatement,
    // hauteur constante ensuite (aucun saut de layout).
    /// <summary>
    /// Verdict de validation posé par l'application : Normal,
    /// Error ou Success. null (défaut) = validation éteinte :
    /// aucun espace réservé, aucune bordure spéciale. Dès
    /// qu'un état non null est posé, l'espace du message est
    /// alloué immédiatement et ne change plus de hauteur
    /// entre Normal, Error et Success. La librairie ne
    /// produit jamais ce verdict : les règles (« champ
    /// requis », « pas de négatifs ») restent à l'app ; elle
    /// combine seulement ce verdict avec ses règles internes
    /// opt-in existantes dans EffectiveValidationState.
    /// </summary>
    public static readonly DependencyProperty ValidationStateProperty =
        DependencyProperty.Register(
            nameof(ValidationState),
            typeof(ValidationState?),
            typeof(FilePickerCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged, ValidationHelper.CoercerEtat));

    /// <summary>
    /// Message affiché dans la rangée réservée quand l'état
    /// effectif est Error ou Success. null ou vide (défaut) =
    /// bordure seule (sauf message interne du masque/regex en
    /// Error). Un message plus long que ValidationMessageLines
    /// lignes est tronqué « … » : la hauteur ne grandit
    /// jamais. L'affichage est borné à 1 000 caractères
    /// (la propriété, elle, n'est jamais modifiée).
    /// </summary>
    public static readonly DependencyProperty ValidationMessageProperty =
        DependencyProperty.Register(
            nameof(ValidationMessage),
            typeof(string),
            typeof(FilePickerCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged));

    /// <summary>
    /// État réellement rendu : verdict de l'app combiné aux
    /// règles internes existantes (Error interne gagne sur
    /// Success de l'app ; un Succès ne vient jamais d'une
    /// règle interne seule). null = validation éteinte.
    /// Lecture seule : l'app le lit (ex. bouton « Envoyer »
    /// actif seulement si aucun champ n'est en Error).
    /// </summary>
    private static readonly DependencyPropertyKey EffectiveValidationStatePropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(EffectiveValidationState),
            typeof(ValidationState?),
            typeof(FilePickerCustom),
            new PropertyMetadata(null));

    /// <summary>Identifie la propriété de dépendance EffectiveValidationState.</summary>
    public static readonly DependencyProperty EffectiveValidationStateProperty =
        EffectiveValidationStatePropertyKey.DependencyProperty;

    /// <summary>
    /// Position du message par rapport au champ : Below
    /// (défaut, sous le champ) ou Above (au-dessus). La
    /// hauteur réservée est la même dans les deux cas.
    /// </summary>
    public static readonly DependencyProperty ValidationMessagePositionProperty =
        DependencyProperty.Register(
            nameof(ValidationMessagePosition),
            typeof(ValidationMessagePosition),
            typeof(FilePickerCustom),
            new PropertyMetadata(ValidationMessagePosition.Below, OnValidationPropertyChanged, ValidationHelper.CoercerPosition));

    /// <summary>
    /// Hauteur réservée du message, en lignes de la police du
    /// champ. Défaut 1, borné [1, 5] : au-delà, le message
    /// est tronqué « … », jamais de croissance.
    /// </summary>
    public static readonly DependencyProperty ValidationMessageLinesProperty =
        DependencyProperty.Register(
            nameof(ValidationMessageLines),
            typeof(int),
            typeof(FilePickerCustom),
            new PropertyMetadata(1, OnValidationPropertyChanged, ValidationHelper.CoercerLignes));

    /// <summary>
    /// Couleur d'erreur (bordure + message). null (défaut) =
    /// rouge classique gelé #FFE53935. Aucun câblage
    /// automatique au thème : pour suivre le thème, lier
    /// soi-même {DynamicResource ThemeError}.
    /// </summary>
    public static readonly DependencyProperty ValidationErrorBrushProperty =
        DependencyProperty.Register(
            nameof(ValidationErrorBrush),
            typeof(Brush),
            typeof(FilePickerCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged, FreezableHelper.CoercerPour(() => ValidationErrorBrushProperty)));

    /// <summary>
    /// Couleur de succès (bordure + message). null (défaut) =
    /// vert classique gelé #FF43A047. Pour suivre le thème,
    /// lier soi-même {DynamicResource ThemeSuccess}.
    /// </summary>
    public static readonly DependencyProperty ValidationSuccessBrushProperty =
        DependencyProperty.Register(
            nameof(ValidationSuccessBrush),
            typeof(Brush),
            typeof(FilePickerCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged, FreezableHelper.CoercerPour(() => ValidationSuccessBrushProperty)));

    /// <summary>
    /// Couleur du texte du message. null (défaut) = le
    /// pinceau de l'état effectif (erreur ou succès).
    /// </summary>
    public static readonly DependencyProperty ValidationMessageForegroundProperty =
        DependencyProperty.Register(
            nameof(ValidationMessageForeground),
            typeof(Brush),
            typeof(FilePickerCustom),
            new PropertyMetadata(null, OnValidationPropertyChanged, FreezableHelper.CoercerPour(() => ValidationMessageForegroundProperty)));

    /// <summary>
    /// Affiche le glyphe d'état (« ⚠ » en Error, « ✓ » en
    /// Success) devant le message. Vrai par défaut : la
    /// couleur seule ne doit pas porter l'information.
    /// </summary>
    public static readonly DependencyProperty ShowValidationIconProperty =
        DependencyProperty.Register(
            nameof(ShowValidationIcon),
            typeof(bool),
            typeof(FilePickerCustom),
            new PropertyMetadata(true, OnValidationPropertyChanged));

    /// <summary>
    /// Affiche ValidationMessage aussi en état Normal. Faux
    /// par défaut (rapport Samuel v0.1.87) : en Normal, aucun
    /// message ne s'affiche — la rangée reste réservée
    /// (Hidden, aucun saut de layout entre Normal, Error et
    /// Success), seul le texte est masqué. Vrai = l'app qui
    /// veut un message en Normal l'affiche, sans glyphe.
    /// </summary>
    public static readonly DependencyProperty ShowNormalValidationMessageProperty =
        DependencyProperty.Register(
            nameof(ShowNormalValidationMessage),
            typeof(bool),
            typeof(FilePickerCustom),
            new PropertyMetadata(false, OnValidationPropertyChanged));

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
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBackgroundProperty)));

    /// <summary>
    /// Couleur du texte de la pastille badge. null (défaut) = blanc.
    /// </summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(FilePickerCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(FilePickerCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBorderBrushProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(FilePickerCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged, CoerceBadgeBorderThickness));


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
    /// est choisi dans la boîte de dialogue.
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

    /// <summary>Verdict de validation de l'app (null = éteint).</summary>
    [Category("Validation")]
    [Description("Verdict de validation posé par l'application : Normal, Error ou Success. null = validation éteinte, aucun espace réservé.")]
    public ValidationState? ValidationState
    {
        get => (ValidationState?)GetValue(ValidationStateProperty);
        set => SetValue(ValidationStateProperty, value);
    }

    /// <summary>Message affiché quand l'état effectif est Error ou Success.</summary>
    [Category("Validation")]
    [Description("Message affiché dans la rangée réservée quand l'état effectif est Error ou Success. null = bordure seule.")]
    public string? ValidationMessage
    {
        get => (string?)GetValue(ValidationMessageProperty);
        set => SetValue(ValidationMessageProperty, value);
    }

    /// <summary>État effectif rendu (app + règles internes). Lecture seule.</summary>
    [Category("Validation")]
    [Description("État réellement rendu : verdict de l'app combiné aux règles internes. Lecture seule.")]
    public ValidationState? EffectiveValidationState
        => (ValidationState?)GetValue(EffectiveValidationStateProperty);

    /// <summary>Position du message (Below par défaut, ou Above).</summary>
    [Category("Validation")]
    [Description("Position du message par rapport au champ : Below (défaut) ou Above.")]
    public ValidationMessagePosition ValidationMessagePosition
    {
        get => (ValidationMessagePosition)GetValue(ValidationMessagePositionProperty);
        set => SetValue(ValidationMessagePositionProperty, value);
    }

    /// <summary>Hauteur réservée du message, en lignes (1 par défaut, borné [1, 5]).</summary>
    [Category("Validation")]
    [Description("Hauteur réservée du message, en lignes de la police du champ. Borné [1, 5], troncature au-delà.")]
    public int ValidationMessageLines
    {
        get => (int)GetValue(ValidationMessageLinesProperty);
        set => SetValue(ValidationMessageLinesProperty, value);
    }

    /// <summary>Couleur d'erreur (null = rouge classique #FFE53935).</summary>
    [Category("Validation")]
    [Description("Couleur d'erreur (bordure + message). null = rouge classique gelé #FFE53935.")]
    public Brush? ValidationErrorBrush
    {
        get => (Brush?)GetValue(ValidationErrorBrushProperty);
        set => SetValue(ValidationErrorBrushProperty, value);
    }

    /// <summary>Couleur de succès (null = vert classique #FF43A047).</summary>
    [Category("Validation")]
    [Description("Couleur de succès (bordure + message). null = vert classique gelé #FF43A047.")]
    public Brush? ValidationSuccessBrush
    {
        get => (Brush?)GetValue(ValidationSuccessBrushProperty);
        set => SetValue(ValidationSuccessBrushProperty, value);
    }

    /// <summary>Couleur du texte du message (null = pinceau de l'état).</summary>
    [Category("Validation")]
    [Description("Couleur du texte du message. null = le pinceau de l'état effectif.")]
    public Brush? ValidationMessageForeground
    {
        get => (Brush?)GetValue(ValidationMessageForegroundProperty);
        set => SetValue(ValidationMessageForegroundProperty, value);
    }

    /// <summary>Affiche le glyphe « ⚠ »/« ✓ » devant le message (vrai par défaut).</summary>
    [Category("Validation")]
    [Description("Affiche le glyphe d'état devant le message. Vrai par défaut.")]
    public bool ShowValidationIcon
    {
        get => (bool)GetValue(ShowValidationIconProperty);
        set => SetValue(ShowValidationIconProperty, value);
    }

    /// <summary>Affiche ValidationMessage aussi en état Normal (faux par défaut : aucun message en Normal, rangée réservée gardée).</summary>
    [Category("Validation")]
    [Description("Affiche ValidationMessage aussi en état Normal. Faux par défaut : aucun message en Normal, la rangée réservée reste allouée.")]
    public bool ShowNormalValidationMessage
    {
        get => (bool)GetValue(ShowNormalValidationMessageProperty);
        set => SetValue(ShowNormalValidationMessageProperty, value);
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

    /// <summary>
    /// Vrai pendant qu'un dépôt de fichiers accepté survole
    /// le contrôle (glisser-déposer, nouveau v61) : la
    /// bordure du champ prend FocusedBorderBrush. Lecture
    /// seule (posé par le contrôle) : retombe à faux au
    /// dépôt, à la sortie du survol, à la désactivation et
    /// quand AllowDrop repasse à faux. Sert aux styles
    /// consommateurs qui veulent leur propre visuel de
    /// survol.
    /// </summary>
    private static readonly DependencyPropertyKey IsFileDragOverPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(IsFileDragOver),
            typeof(bool),
            typeof(FilePickerCustom),
            new PropertyMetadata(false));

    /// <summary>IsFileDragOver (lecture seule).</summary>
    public static readonly DependencyProperty IsFileDragOverProperty =
        IsFileDragOverPropertyKey.DependencyProperty;

    /// <summary>Vrai pendant qu'un dépôt de fichiers accepté survole le contrôle (lecture seule).</summary>
    [Category("Comportement")]
    [Description("Vrai pendant qu'un dépôt de fichiers accepté survole le contrôle (lecture seule).")]
    public bool IsFileDragOver => (bool)GetValue(IsFileDragOverProperty);

    #endregion

    #region Constructeur

    /// <summary>FilePickerCustom().</summary>
    public FilePickerCustom()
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
        _ = new ThemeBrushFallback(this, ButtonHoverBackgroundProperty, ThemeManager.BorderKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFE5F1FB")));
        _ = new ThemeBrushFallback(this, HoverBorderBrushProperty, ThemeManager.AccentKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FF00D1FF")));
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

        // Navigation clavier : le contrôle n'est pas un arrêt Tab
        // (IsTabStop faux) — Tab va droit au champ du chemin puis au
        // bouton « Parcourir… » (rendu focusable, il ne l'était pas
        // : le dialogue était inatteignable au clavier seul).
        // Focusable reste vrai (défaut Control) : un Focus()
        // programmatique sur le contrôle est redirigé vers le champ
        // ou le bouton (OnGotKeyboardFocus), comme TagBoxCustom.
        IsTabStop = false;

        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué

        // Langue : le texte du bouton et le texte d'aide suivent
        // UiLanguage (ou la Language héritée). Au Loaded, l'héritage
        // de Language est résolu : on rafraîchit une fois ; ensuite
        // OnPropertyChanged (LanguageProperty) et le callback de
        // UiLanguage gardent tout à jour. Aucun abonnement statique
        // : le contrôle se suffit à lui-même.
        Loaded += (_, _) => RefreshLangueUi();

        // Glisser-déposer (v61) : handlers branchés seulement
        // quand AllowDrop est vrai (voir BrancherDepot) ;
        // l'appel couvre un AllowDrop déjà vrai à la
        // construction, OnPropertyChanged suit les bascules.
        BrancherDepot(AllowDrop);
        Unloaded += (_, _) => PoserSurvolDepot(false);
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

    // Épaisseur de bordure de pastille saine : chaque côté non
    // fini ou négatif devient 0 (plafond 10000) — BadgeHelper
    // bornait déjà les négatifs, mais une épaisseur infinie
    // traversait jusqu'à la mesure.
    private static object CoerceBadgeBorderThickness(DependencyObject d, object baseValue)
    {
        Thickness epaisseur = (Thickness)baseValue;
        return new Thickness(
            CoinSain(epaisseur.Left), CoinSain(epaisseur.Top),
            CoinSain(epaisseur.Right), CoinSain(epaisseur.Bottom));
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FilePickerCustom picker)
        {
            picker.RefreshBadge();
            if (e.Property == BadgeTextProperty)
                UiaHelper.LeverChangementStatutBadge(picker, e.OldValue as string, e.NewValue as string, picker.UiLanguage);
        }
    }

    private static void OnUiLanguageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FilePickerCustom picker)
        {
            picker.RefreshLangueUi();
            // Mot du point badge dans la nouvelle langue.
            UiaHelper.LeverChangementStatutBadgeLangue(
                picker, picker.BadgeText, e.OldValue as string, e.NewValue as string);
        }
    }

    // Étiquette de langue saine : null -> "" (sémantique « suit
    // la Language héritée »), plafond 128 caractères — une
    // étiquette BCP 47 légitime tient en quelques dizaines de
    // caractères et seule la sous-étiquette principale (avant le
    // premier « - ») décide de la table : la troncature ne
    // change aucune résolution, elle borne le coût des
    // Trim/Replace de LanguageResolver sur une valeur venue de
    // données.
    private static object CoerceUiLanguage(DependencyObject d, object baseValue)
    {
        string langue = (string?)baseValue ?? string.Empty;
        return langue.Length <= 128 ? langue : langue.Substring(0, 128);
    }

    private static void OnButtonContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FilePickerCustom picker) picker.RefreshButtonContent();
    }

    private static void OnWatermarkChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FilePickerCustom picker) picker.RefreshWatermarkText();
    }

    // Plafond du texte d'aide : 256 caractères, coupe sans
    // casser une paire de substitution. null reste null
    // (sémantique « texte localisé »).
    private static object CoerceWatermark(DependencyObject d, object baseValue)
    {
        if (baseValue is not string texte || texte.Length <= 256) return baseValue;
        return texte.Substring(0, char.IsHighSurrogate(texte[255]) ? 255 : 256);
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

    #region Validation (nouveau v61)

    private static void OnValidationPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is FilePickerCustom control) control.RefreshValidation();
    }

    // TextBlock du message (PART_ValidationText), retrouvé à
    // OnApplyTemplate ; null tant que le template n'est pas
    // appliqué ou si un template consommateur ne fournit pas
    // la partie (dégradation gracieuse RA6.1 : bordure et
    // HelpText fonctionnent quand même).
    private Controls.TextBlock? _validationText;

    // Message de validation effectif servi en HelpText UIA
    // (borné, sans glyphe), recalculé par RefreshValidation.
    // Le peer le rend quand l'app n'a pas posé d'aide
    // (priorité : aide de l'app > message).
    private string _messageValidationUia = string.Empty;

    /// <summary>Message de validation effectif (pour le peer UIA : HelpText).</summary>
    internal string MessageValidationUia => _messageValidationUia;

    // Garde de réentrance (même patron que ValidateText de
    // TextBoxCustom) : poser EffectiveValidationState peut
    // déclencher un handler consommateur qui repose un état
    // ou un texte, donc RefreshValidation en pleine passe.
    // La réentrance devient une passe unique sur l'état
    // courant, après la passe en cours.
    private bool _enRefreshValidation;
    private bool _refreshValidationEnAttente;

    private void RefreshValidation()
    {
        if (_enRefreshValidation)
        {
            _refreshValidationEnAttente = true;
            return;
        }
        _enRefreshValidation = true;
        try
        {
            do
            {
                _refreshValidationEnAttente = false;
                RefreshValidationUneFois();
            }
            while (_refreshValidationEnAttente);
        }
        finally
        {
            _enRefreshValidation = false;
        }
    }

    private void RefreshValidationUneFois()
    {
        var (effectif, messageAffiche, messageUia, espaceArme) = ValidationHelper.Calculer(
            ValidationState, ValidationMessage,
            regleInterneActive: false,
            regleInterneInvalide: false,
            messageInterne: null,
            afficherMessageInterne: true,
            afficherMessageNormal: ShowNormalValidationMessage);
        ValidationState? ancienEffectif = EffectiveValidationState;
        string ancienUia = _messageValidationUia;
        if (ancienEffectif != effectif) SetValue(EffectiveValidationStatePropertyKey, effectif);
        _messageValidationUia = messageUia == null ? string.Empty : ValidationHelper.TexteUiaValidation(messageUia);
        Brush? pinceau = ValidationHelper.PinceauMessage(
            effectif, ValidationMessageForeground, ValidationErrorBrush, ValidationSuccessBrush);
        ValidationHelper.UpdateValidation(
            _validationText, this, effectif, messageAffiche, espaceArme,
            ValidationMessagePosition, ValidationMessageLines, pinceau, ShowValidationIcon);
        // Notification UIA seulement sur changement du HelpText
        // effectif (aide de l'app prioritaire) : revalider à
        // chaque frappe ne spamme pas le lecteur d'écran.
        if (ancienEffectif != effectif || !string.Equals(ancienUia, _messageValidationUia, StringComparison.Ordinal))
            ValidationHelper.NotifierUia(this, ancienUia, _messageValidationUia);
    }

    #endregion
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

    // Lecture seule seulement si IsEditable est faux. Le champ interne est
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

    // --- Langue de l'interface du contrôle ---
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
        // Table partagée : StringTable (Common.cs) porte les textes
        // FR/EN/DE/ES des trois contrôles à textes embarqués ;
        // résolution et replis inchangés.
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
        object contenu = ButtonContent ?? TexteLangue("FilePicker_Button_Browse", "Browse…");
        // Plafond d'affichage : un contenu texte géant venu de
        // données coûterait une mesure démesurée du bouton ; seul
        // l'affichage est borné à 256 caractères (coupe sans casser
        // une paire de substitution), la valeur de ButtonContent
        // n'est jamais touchée. Un contenu non texte (Image...)
        // passe tel quel.
        if (contenu is string texte && texte.Length > 256)
            contenu = texte.Substring(0, char.IsHighSurrogate(texte[255]) ? 255 : 256);
        _browseButton.Content = contenu;
        // Nom UIA du bouton : un ButtonContent non texte (Image)
        // laissait le peer du bouton sans nom — et un contenu objet
        // hostile faisait lever son GetNameCore (Content.ToString).
        // Contenu texte : le nom vient du contenu, comme un bouton
        // natif ; sinon nom localisé « Parcourir… » (sans écraser un
        // nom du consommateur).
        if (contenu is string)
        {
            string actuel = AutomationProperties.GetName(_browseButton);
            bool connu = false;
            foreach (string table in new[] { "fr", "en", "de", "es" })
                if (StringTable.Resolve(table, "FilePicker_Button_Browse", "Browse…") == actuel) connu = true;
            if (connu) _browseButton.ClearValue(AutomationProperties.NameProperty);
        }
        else
        {
            UiaHelper.PoserNomLocaliseUia(_browseButton, "FilePicker_Button_Browse", "Browse…",
                TexteLangue("FilePicker_Button_Browse", "Browse…"));
        }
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

    /// <summary>
    /// Événement levé quand des fichiers sont déposés sur le
    /// contrôle (glisser-déposer, nouveau v61 — AllowDrop
    /// doit valoir vrai), AVANT la pose de SelectedFilePath :
    /// e.FilePaths porte les chemins acceptés (copie figée,
    /// 1 024 max, chacun ≤ 32 767 caractères), e.TotalCount
    /// le nombre reçu avant bornage, e.WasTruncated signale
    /// une troncature. Poser e.Handled = true = veto : aucun
    /// chemin n'est posé (validation côté app : extensions,
    /// dossiers...). Un handler qui lève = pas de pose non
    /// plus (échec fermé, exception tracée). Sans veto, le
    /// premier chemin devient SelectedFilePath (Binding
    /// TwoWay mis à jour) ; FilePicked n'est PAS levé (il
    /// reste réservé au dialogue, comme le chemin tapé à la
    /// main). En mode Save, le dépôt est refusé et
    /// l'événement ne part pas.
    /// En XAML : FilesDropped="MonFichier_FilesDropped".
    /// En code : monFichier.FilesDropped += (s, e) =&gt; { if (e.FilePaths[0].EndsWith(".exe")) e.Handled = true; };
    /// </summary>
    public static readonly RoutedEvent FilesDroppedEvent = EventManager.RegisterRoutedEvent(
        nameof(FilesDropped), RoutingStrategy.Bubble, typeof(FilesDroppedEventHandler), typeof(FilePickerCustom));

    /// <summary>FilesDropped.</summary>
    public event FilesDroppedEventHandler FilesDropped
    {
        add => AddHandler(FilesDroppedEvent, value);
        remove => RemoveHandler(FilesDroppedEvent, value);
    }

    // La Language héritée change (xml:lang de la fenêtre, bascule
    // de langue de l'app hôte) : les textes par défaut suivent,
    // comme au changement de UiLanguage. Les méthodes de
    // rafraîchissement gardent leurs champs null (template pas
    // encore appliqué pendant le chargement : aucun plantage).
    /// <summary>OnPropertyChanged(DependencyPropertyChangedEventArgs).</summary>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        FreezableHelper.TransfertHeriteSurChangement(this, e);
        base.OnPropertyChanged(e);
        // La réserve du message suit la police du champ.
        if (e.Property == FontSizeProperty || e.Property == FontFamilyProperty
            || e.Property == FontStyleProperty || e.Property == FontWeightProperty
            || e.Property == FontStretchProperty)
            RefreshValidation();
        if (e.Property == LanguageProperty) RefreshLangueUi();
        // Glisser-déposer (v61) : les handlers n'existent que
        // quand AllowDrop est vrai (à faux, comportement
        // d'avant la v61 au caractère près, sonde texte du
        // champ comprise). Désactivation ou passage en Save
        // pendant un survol : le visuel de survol retombe.
        if (e.Property == AllowDropProperty) BrancherDepot(AllowDrop);
        else if (e.Property == IsEnabledProperty && !IsEnabled) PoserSurvolDepot(false);
        else if (e.Property == ModeProperty && Mode == FilePickerMode.Save) PoserSurvolDepot(false);
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new FilePickerCustomAutomationPeer(this);

    // Accessibilité (UIA) : lève le changement de valeur pour
    // les clients d'accessibilité, seulement si un client
    // écoute. FromElement : ne pas créer le peer pour un
    // contrôle qu'aucun client n'a encore visité.
    private void LeverChangementValeurUIA(object? ancienneValeur, object? nouvelleValeur)
    {
        UiaHelper.LeverProprieteConnecteeUia(FrameworkElementAutomationPeer.FromElement(this), 
            ValuePatternIdentifiers.ValueProperty, ancienneValeur, nouvelleValeur);
    }

    // Accessibilité (UIA, audit 2026-12-05) : les enfants du
    // peer changent à la (ré)application du template —
    // invalider le peer.
    private void InvaliderPeerUIA()
        => FrameworkElementAutomationPeer.FromElement(this)?.InvalidatePeer();


    // Focus clavier sur le contrôle (Focus() programmatique,
    // UIA SetFocus) : il va au champ du chemin (ou au bouton
    // en mode bouton seul), pour taper ou confirmer tout de
    // suite — même patron que TagBoxCustom. Si le focus est
    // déjà sur le champ ou le bouton (Tab entre les deux),
    // on ne touche à rien.
    /// <summary>OnGotKeyboardFocus(KeyboardFocusChangedEventArgs).</summary>
    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);
        if (_pathTextBox?.IsKeyboardFocused == true || _browseButton?.IsKeyboardFocused == true) return;
        FocuserCibleClavier();
    }

    // Cible du focus clavier pour le peer UIA (SetFocus,
    // audit UIA 2026-12-05 équipe D) : le champ du chemin,
    // ou le bouton en mode bouton seul.
    internal FrameworkElement? CibleFocusUIA =>
        ShowTextBox && _pathTextBox != null ? _pathTextBox : _browseButton;

    private void FocuserCibleClavier()
    {
        if (ShowTextBox && _pathTextBox != null) _pathTextBox.Focus();
        else _browseButton?.Focus();
    }

    /// <summary>OnApplyTemplate().</summary>
    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        // Restauration de focus : si le champ, le bouton ou le
        // contrôle avait le focus clavier, la réapplication du
        // template (changement de Style en cours d'édition) ne doit
        // pas le perdre — les anciennes instances partent avec
        // l'ancien arbre.
        bool focusChemin = _pathTextBox?.IsKeyboardFocused == true;
        bool focusBouton = _browseButton?.IsKeyboardFocused == true;
        bool focusControle = IsKeyboardFocused;

        // RA6.3 : on se désabonne d'abord (sécurité si le template
        // est réappliqué).
        if (_browseButton != null)
        {
            _browseButton.Click -= BrowseButton_Click;
        }

        _glowBorder = GetTemplateChild("PART_GlowBorder") as Border;
        _validationText = GetTemplateChild("PART_ValidationText") as Controls.TextBlock;
        RefreshValidation();
        _pathTextBox = GetTemplateChild("PART_PathTextBox") as Controls.TextBox;
        // Dépôt hostile : sonde PreviewDrop partagée
        // (CollageTextePlain) ; ProtegerDepot est idempotent
        // (RA6.3).
        if (_pathTextBox != null) CollageTextePlain.ProtegerDepot(_pathTextBox);
        // Nom UIA du composite transmis au champ focalisé.
        UiaHelper.TransmettreNomUia(_pathTextBox);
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
        InvaliderPeerUIA();

        if (focusChemin && _pathTextBox != null) _pathTextBox.Focus();
        else if (focusBouton && _browseButton != null) _browseButton.Focus();
        else if (focusControle) FocuserCibleClavier();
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
            // Lot 4 : bouton rentré de 1 px (haut/bas/droite),
            // centré dans le champ — avant il couvrait la
            // bordure et paraissait 1-2 px trop gros.
            _browseButton.Margin = new Thickness(8, 1, 1, 1);
        }
        else
        {
            // Focus orphelin : masquer le champ qui a le focus clavier
            // le perdrait — le bouton prend le relais (mode bouton
            // seul).
            bool focusChemin = _pathTextBox.IsKeyboardFocused;
            _pathTextBox.Visibility = Visibility.Collapsed;
            if (_glowBorder != null) _glowBorder.Visibility = Visibility.Collapsed;
            if (focusChemin) _browseButton.Focus();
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
    // Handler d'entrée utilisateur après chargement : pas de
    // null guard ici (RA6.1 — le clic n'arrive qu'une fois le
    // contrôle chargé). Le clic est ignoré si IsEnabled est faux
    // (RA7.3 : le bouton interne hérite IsEnabled, le Click
    // n'arrive pas ; le test reste là en sécurité). Garde de
    // réentrance : ShowDialog est modal pour sa fenêtre
    // propriétaire, mais un Click levé par code ou par UIA
    // pendant la boucle modale (pompage de messages) ouvrirait
    // un second dialogue imbriqué — un seul dialogue à la fois.
    private bool _dialogueEnCours;

    private void BrowseButton_Click(object sender, RoutedEventArgs e)
    {
        if (!IsEnabled || _dialogueEnCours) return;
        _dialogueEnCours = true;
        try
        {
            OuvrirDialogue();
        }
        finally
        {
            _dialogueEnCours = false;
        }
    }

    private void OuvrirDialogue()
    {
        string filtreLocalise = TexteLangue("FilePicker_Dialog_FilterAllFiles", "All files") + "|*.*";
        // Dossier de départ : InitialDirectory explicite s'il est
        // posable, sinon le dossier du fichier déjà choisi (pour
        // rester à côté). Aucune sonde disque ou réseau PAR LA
        // LIBRAIRIE — mais la résolution du dossier posé est faite
        // par le shell dans PrepareDialog
        // (SHCreateItemFromParsingName, synchrone, sur le thread
        // d'interface) : un dossier local inexistant y rend un item
        // null et Windows retombe sur son défaut, un dossier réseau
        // dérivé des données n'est jamais posé (connexion SMB
        // initiée par la librairie), un InitialDirectory réseau
        // explicite reste honoré (choix de l'app hôte). Résidu
        // documenté : un dossier dérivé sur un lecteur réseau MAPPÉ
        // déconnecté bloque cette résolution shell jusqu'au délai
        // SMB — indétectable sans sonder, donc sans causer le mal.
        string? dossierInitial = FilePickerDialogue.DossierExpliciteAPoser(InitialDirectory)
            ?? FilePickerDialogue.DossierDerive(SelectedFilePath);
        // Nom proposé : celui du fichier déjà choisi (utile en Save
        // : « Enregistrer sous... » propose le même nom). Nom borné
        // et assaini : un segment trop long, à caractères interdits
        // (dont le « : » d'un flux alternatif NTFS), réservé ou
        // terminé par point/espace n'est pas proposé, le dialogue
        // s'ouvre sans nom.
        string? nomPropose = FilePickerDialogue.NomFichierPropose(SelectedFilePath);

        // Mode hors énumération (cast venu de données) : seul Save
        // donne le dialogue d'enregistrement, tout le reste retombe
        // sur Open (échec fermé, comportement établi). Résolution à
        // l'usage + bornes : les valeurs posées sur le dialogue
        // passent par FilePickerDialogue (logique pure bornée, fin
        // de fichier), et chaque pose reste gardée (RA5.8) : une
        // valeur venue de données hostiles ne doit ni empêcher
        // l'ouverture ni planter le handler de clic.
        FileDialog CreerDialogue(bool poserDossierEtNom)
        {
            FileDialog dialog = Mode == FilePickerMode.Save
                ? new SaveFileDialog()
                : new OpenFileDialog();
            try
            {
                dialog.Filter = FilePickerDialogue.FiltreAPoser(Filter, filtreLocalise);
            }
            catch (Exception)
            {
                // Second filet : la coercition SEC-08 a déjà ramené tout
                // filtre mal formé à null, mais si le setter de Filter lève
                // malgré tout, on retombe sur le filtre localisé « tous les
                // fichiers » au lieu de planter l'ouverture.
                try { dialog.Filter = filtreLocalise; } catch (Exception) { }
            }
            try
            {
                string? titre = FilePickerDialogue.TitreAPoser(TitreEffectif());
                if (titre != null) dialog.Title = titre;
            }
            catch (Exception) { }
            // Extension par défaut (Save surtout) : si l'utilisateur
            // tape un nom sans extension, Windows ajoute celle-ci (si
            // AddExtension est vrai). Extension assainie : une extension
            // absurde (trop longue, caractères interdits) n'est pas
            // posée, le dialogue garde son défaut.
            try
            {
                string? ext = FilePickerDialogue.ExtensionSure(DefaultExt);
                if (ext != null) dialog.DefaultExt = ext;
                dialog.AddExtension = AddExtension;
            }
            catch (Exception) { }
            if (poserDossierEtNom)
            {
                try
                {
                    if (dossierInitial != null)
                    {
                        dialog.InitialDirectory = dossierInitial;
                    }
                }
                catch (Exception) { }
                try
                {
                    if (nomPropose != null)
                    {
                        dialog.FileName = nomPropose;
                    }
                }
                catch (Exception) { }
            }
            return dialog;
        }

        // Propriétaire explicite : ShowDialog() sans argument prend
        // la fenêtre ACTIVE du thread, qui peut être une autre
        // fenêtre de l'app (dialogues modeless) — le dialogue serait
        // modal pour la mauvaise fenêtre et celle-ci resterait
        // cliquable. On passe la fenêtre du contrôle quand elle a un
        // handle ; sinon repli sur ShowDialog() (fenêtre de parking
        // WPF).
        bool? Afficher(FileDialog dialog)
        {
            Window? fenetre = Window.GetWindow(this);
            if (fenetre != null
                && new System.Windows.Interop.WindowInteropHelper(fenetre).Handle != IntPtr.Zero)
            {
                return dialog.ShowDialog(fenetre);
            }
            return dialog.ShowDialog();
        }

        FileDialog dialogue = CreerDialogue(true);
        bool? resultat;
        try
        {
            resultat = Afficher(dialogue);
        }
        catch (Exception)
        {
            // Repli sans dossier ni nom : PrepareDialog résout
            // InitialDirectory par SHCreateItemFromParsingName et laisse
            // remonter tout HRESULT autre que FILE_NOT_FOUND /
            // PATH_NOT_FOUND (dossier réseau injoignable, chemin refusé
            // par le shell...) — sans ce repli, un dossier hostile ou
            // simplement débranché rendait le bouton « Parcourir » muet
            // (exception traitée en annulation, dialogue jamais ouvert).
            // Un seul réessai, sans les valeurs suspectes : le dialogue
            // s'ouvre sur le dossier par défaut de Windows. Si rien de
            // suspect n'était posé, ou si le réessai lève aussi (thread
            // non interactif, état refusé par Windows), traité comme une
            // annulation — rien ne change, aucun événement, pas de crash
            // dans le handler de clic.
            if (dossierInitial == null && nomPropose == null) return;
            dialogue = CreerDialogue(false);
            try
            {
                resultat = Afficher(dialogue);
            }
            catch (Exception)
            {
                return;
            }
        }
        if (resultat == true && !string.IsNullOrEmpty(dialogue.FileName))
        {
            // SetCurrentValue : le choix met à jour la source du
            // Binding TwoWay au lieu de le détruire (RA2.5).
            SetCurrentValue(SelectedFilePathProperty, dialogue.FileName);
            RaiseEvent(new FilePickedEventArgs(FilePickedEvent, this, dialogue.FileName));
        }
        // Annulé (resultat != true) : rien ne change, pas d'événement.
    }

    // ---- Glisser-déposer de fichiers (nouveau v61) ----
    //
    // Activation : AllowDrop hérité de WPF (défaut faux, pas
    // de doublon maison). Les handlers sont en TUNNEL
    // (PreviewDragOver/PreviewDrop) au niveau du contrôle :
    // ils voient le dépôt AVANT la sonde texte
    // ProtegerDepot du champ (CollageTextePlain), qui
    // refuse les dépôts non-texte — un FileDrop intercepté
    // ici n'atteint jamais la sonde, et tout dépôt sans
    // FileDrop la laisse travailler comme avant (texte
    // légitime accepté par le natif, texte hostile refusé).
    // Aucune E/S disque, aucune canonisation, aucun
    // filtrage d'extension : les chemins sont des chaînes
    // brutes bornées (1 024 par dépôt, 32 767 caractères
    // par chemin — la borne de SelectedFilePath), la
    // validation est le veto FilesDropped de l'app hôte.
    private bool _depotBranche;
    private bool _depotEnCours;

    private void BrancherDepot(bool brancher)
    {
        if (brancher == _depotBranche)
        {
            if (!brancher) PoserSurvolDepot(false);
            return;
        }
        _depotBranche = brancher;
        if (brancher)
        {
            AddHandler(DragDrop.PreviewDragOverEvent, new DragEventHandler(SurPreviewDragOverDepot));
            AddHandler(DragDrop.PreviewDropEvent, new DragEventHandler(SurPreviewDropDepot));
            // DragLeave en handledEventsToo : le TextEditor du
            // champ marque DragLeave Handled (journal 278,
            // DRP-09) — sans handledEventsToo, le contrôle ne
            // voyait jamais la sortie du survol quand le
            // glisser quittait par le champ, et IsFileDragOver
            // restait vrai. Le DragOver continu repose le
            // survol aux transitions entre enfants.
            AddHandler(DragDrop.DragLeaveEvent, new DragEventHandler(SurDragLeaveDepot), true);
        }
        else
        {
            RemoveHandler(DragDrop.PreviewDragOverEvent, new DragEventHandler(SurPreviewDragOverDepot));
            RemoveHandler(DragDrop.PreviewDropEvent, new DragEventHandler(SurPreviewDropDepot));
            RemoveHandler(DragDrop.DragLeaveEvent, new DragEventHandler(SurDragLeaveDepot));
            PoserSurvolDepot(false);
        }
    }

    private void PoserSurvolDepot(bool survol)
        => SetValue(IsFileDragOverPropertyKey, survol);

    // Présence du format FileDrop, gardée : le DataObject
    // d'un dépôt est non fiable (GetDataPresent peut lever,
    // Securite.cs). Pendant le survol on ne lit JAMAIS
    // GetData (coûteux et hostile) : seule la présence du
    // format décide de l'effet affiché.
    private static bool ContientFichiers(IDataObject? donnees)
    {
        if (donnees == null) return false;
        try { return donnees.GetDataPresent(DataFormats.FileDrop); }
        catch { return false; }
    }

    private void SurPreviewDragOverDepot(object sender, DragEventArgs e)
    {
        if (!ContientFichiers(e.Data))
        {
            PoserSurvolDepot(false);
            return; // dépôt texte : le chemin actuel continue
        }
        // Mode Save : le contrôle choisit une destination —
        // écraser silencieusement le chemin par un fichier
        // déposé serait un piège, le dépôt est refusé. Mode
        // hors énumération = Open (même repli que le
        // dialogue). Désactivé : refusé aussi.
        if (!IsEnabled || Mode == FilePickerMode.Save)
        {
            PoserSurvolDepot(false);
            e.Effects = DragDropEffects.None;
            e.Handled = true;
            return;
        }
        PoserSurvolDepot(true);
        e.Effects = DragDropEffects.Copy;
        e.Handled = true;
    }

    private void SurPreviewDropDepot(object sender, DragEventArgs e)
    {
        PoserSurvolDepot(false);
        if (!ContientFichiers(e.Data)) return; // dépôt texte : sonde ProtegerDepot, comme avant
        // FileDrop : notre dépôt, consommé dans tous les cas
        // (refus propre plutôt que la sonde texte).
        e.Handled = true;
        // Réentrance : un handler FilesDropped qui redépose
        // (RaiseEvent synchrone) ne relance pas le mécanisme.
        if (!IsEnabled || Mode == FilePickerMode.Save || _depotEnCours)
        {
            e.Effects = DragDropEffects.None;
            return;
        }
        // Extraction gardée, échec fermé : GetData peut
        // lever, rendre autre chose qu'un string[] — dans
        // tous ces cas aucun événement, aucune pose.
        string[]? cheminsBruts;
        try { cheminsBruts = e.Data.GetData(DataFormats.FileDrop) as string[]; }
        catch { cheminsBruts = null; }
        if (cheminsBruts == null)
        {
            e.Effects = DragDropEffects.None;
            return;
        }
        // Bornage : entrées nulles/vides ignorées, chemins
        // au-delà de 32 767 caractères écartés (jamais
        // tronqués), 1 024 acceptés au maximum. Aucun
        // File.Exists, aucun Path.GetFullPath : la librairie
        // ne touche pas au disque.
        var acceptes = new List<string>();
        int total = 0;
        foreach (string? chemin in cheminsBruts)
        {
            if (string.IsNullOrEmpty(chemin)) continue;
            total++;
            if (chemin.Length > FilePickerDialogue.MaxLongueurChemin) continue;
            if (acceptes.Count < BornesSecurite.MaxFichiersDeposes) acceptes.Add(chemin);
        }
        if (acceptes.Count == 0)
        {
            e.Effects = DragDropEffects.None;
            return;
        }
        var args = new FilesDroppedEventArgs(FilesDroppedEvent, this,
            acceptes, total, total > BornesSecurite.MaxFichiersDeposes);
        _depotEnCours = true;
        try
        {
            RaiseEvent(args);
        }
        catch (Exception ex)
        {
            // Handler qui lève = échec fermé (pas de pose),
            // exception tracée — même patron que le handler
            // PasteRefused qui lève (Securite.cs).
            System.Diagnostics.Trace.TraceWarning(
                "FilePickerCustom : handler FilesDropped en exception ({0} : {1}) — dépôt refusé, aucun chemin posé.",
                ex.GetType().Name, ex.Message);
            e.Effects = DragDropEffects.None;
            return;
        }
        finally
        {
            _depotEnCours = false;
        }
        if (args.Handled)
        {
            // Veto de l'app hôte : rien n'est posé.
            e.Effects = DragDropEffects.None;
            return;
        }
        // SetCurrentValue : le dépôt met à jour la source du
        // Binding TwoWay au lieu de le détruire (RA2.5, même
        // geste que le choix au dialogue). FilePicked n'est
        // pas levé : il reste réservé au dialogue.
        SetCurrentValue(SelectedFilePathProperty, acceptes[0]);
        e.Effects = DragDropEffects.Copy;
    }

    private void SurDragLeaveDepot(object sender, DragEventArgs e)
        => PoserSurvolDepot(false);

    #endregion

}

/// <summary>
/// Convertisseur des coins du bouton « Parcourir… » du
/// FilePickerCustom : ne garde que les coins de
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
// . Logique pure : chaînes seulement, aucun type WPF,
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
            || Compat.Contient(ext, "..", StringComparison.Ordinal)) return null;
        return ext;
    }

    /// <summary>
    /// Nom de fichier à proposer (dialog.FileName), ou null = ne
    /// pas poser. Dernier segment du chemin (extraction
    /// manuelle) ; refusé si vide, plus long que la limite NTFS
    /// d'un segment, à caractères interdits (dont le « : » d'un
    /// flux alternatif NTFS, « fichier.txt:hidden »), égal à
    /// « . » / « .. », terminé par un point ou un espace
    /// (Windows les rogne : le nom confirmé différerait du nom
    /// proposé, audit v59), ou nom réservé Windows (CON, PRN,
    /// AUX, NUL, COM1-9, LPT1-9, avec ou sans extension — le
    /// dialogue le refuserait à la confirmation ; ne pas le
    /// proposer évite un aller-retour d'erreur).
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
        if (nom.EndsWith(".", StringComparison.Ordinal)
            || nom.EndsWith(" ", StringComparison.Ordinal)) return null;
        if (EstNomReserve(nom)) return null;
        return nom;
    }

    /// <summary>
    /// Dossier de départ dérivé du chemin choisi, ou null =
    /// laisser Windows choisir. Extraction manuelle du dossier
    /// (tout avant le dernier séparateur ; un chemin qui est
    /// déjà un dossier avec séparateur final donne ce dossier).
    /// La librairie ne sonde rien elle-même : le dossier local
    /// est posé tel quel et sa résolution par le shell
    /// (SHCreateItemFromParsingName dans PrepareDialog) rend
    /// un item null si le dossier n'existe plus — Windows
    /// retombe alors sur son défaut. Un dossier réseau (UNC,
    /// séparateurs mixtes compris) dérivé des données n'est
    /// jamais posé : la librairie ne doit pas initier de
    /// connexion SMB (gel, fuite d'authentification possible).
    /// Un dossier à caractères interdits dans un chemin
    /// Windows n'est pas posé non plus (audit v59 : le shell
    /// peut lever dessus au lieu de rendre un item null).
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
        // Racine lecteur après rognage (« C:\\f.txt » ->
        // « C: ») : restaurer le séparateur, sinon « C: »
        // désigne le dossier courant du lecteur C: (relatif
        // lecteur), pas sa racine (audit v59).
        if (dossier.Length == 2 && dossier[1] == ':') dossier += "\\";
        if (BornesSecurite.EstCheminReseau(dossier)) return null;
        if (!DossierPosable(dossier)) return null;
        return dossier;
    }

    /// <summary>
    /// Dossier initial explicite à poser, ou null = ne pas poser
    /// (vide/blanc, plus long que la limite des chemins longs
    /// Windows, ou à caractères interdits dans un chemin
    /// Windows — audit v59 : PrepareDialog laisse remonter
    /// les refus du shell autres que « introuvable », un
    /// dossier absurde rendait le bouton muet ; le repli sans
    /// dossier de BrowseButton_Click reste en second filet).
    /// Un dossier réseau explicite reste honoré tel quel :
    /// c'est le choix de l'app hôte, pas une sonde de la
    /// librairie (décision du lot 2, conservée).
    /// </summary>
    internal static string? DossierExpliciteAPoser(string? dossier)
        => !string.IsNullOrWhiteSpace(dossier) && dossier.Length <= MaxLongueurChemin && DossierPosable(dossier)
            ? dossier
            : null;

    // Un dossier est-il posable sur le dialogue ? Refuse les
    // caractères interdits dans un chemin Windows (contrôles
    // 0-31, < > " | ? *) : SHCreateItemFromParsingName peut
    // lever dessus (HRESULT autre que FILE_NOT_FOUND /
    // PATH_NOT_FOUND, que PrepareDialog laisse remonter).
    // Le « ? » du préfixe de chemin long \\?\ reste permis,
    // et le « : » n'est pas refusé (lettre de lecteur,
    // « shell:Downloads », GUID shell « ::{...} » légitimes).
    private static bool DossierPosable(string dossier)
    {
        int debut = 0;
        if (dossier.Length >= 4
            && (dossier[0] == '\\' || dossier[0] == '/')
            && (dossier[1] == '\\' || dossier[1] == '/')
            && dossier[2] == '?'
            && (dossier[3] == '\\' || dossier[3] == '/'))
        {
            debut = 4;
        }
        for (int i = debut; i < dossier.Length; i++)
        {
            char c = dossier[i];
            if (c < 32 || c == '<' || c == '>' || c == '"' || c == '|' || c == '?' || c == '*')
                return false;
        }
        return true;
    }

    // Nom de fichier réservé Windows (CON, PRN, AUX, NUL,
    // COM1-9, LPT1-9 et variantes en exposant ¹²³ que Windows
    // réserve aussi) : la réservation porte sur le nom de
    // base, avant le premier point (« CON.txt » est réservé),
    // insensible à la casse, points et espaces finaux du nom
    // de base rognés comme Windows le fait.
    private static bool EstNomReserve(string nom)
    {
        int point = nom.IndexOf('.');
        string baseNom = (point >= 0 ? nom.Substring(0, point) : nom).TrimEnd('.', ' ');
        switch (baseNom.ToUpperInvariant())
        {
            case "CON":
            case "PRN":
            case "AUX":
            case "NUL":
            case "COM1":
            case "COM2":
            case "COM3":
            case "COM4":
            case "COM5":
            case "COM6":
            case "COM7":
            case "COM8":
            case "COM9":
            case "COM\u00B9":
            case "COM\u00B2":
            case "COM\u00B3":
            case "LPT1":
            case "LPT2":
            case "LPT3":
            case "LPT4":
            case "LPT5":
            case "LPT6":
            case "LPT7":
            case "LPT8":
            case "LPT9":
            case "LPT\u00B9":
            case "LPT\u00B2":
            case "LPT\u00B3":
                return true;
            default:
                return false;
        }
    }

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
    public FilePickerCustomAutomationPeer(FilePickerCustom owner) : base(owner)
    {
        owner.IsEnabledChanged += OnOwnerIsEnabledChanged;
    }

    // GetAccessKeyCore de base passe par
    // AccessKeyManager.GetAccessKeyCharacter, qui lève
    // l'événement AccessKeyPressed sur l'élément : le
    // handler du consommateur s'exécute pendant la lecture
    // UIA — un handler qui lève
    // cassait la lecture de la propriété AccessKey. Repli :
    // la valeur AutomationProperties.AccessKey posée.
    // (Balayage anomalies latentes 2026-12-05 : garde
    // étendue aux peers que l'audit n'avait pas couverts.)
    /// <inheritdoc/>
    protected override string GetAccessKeyCore()
    {
        try { return base.GetAccessKeyCore(); }
        catch { return AutomationProperties.GetAccessKey(Owner) ?? string.Empty; }
    }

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
        string? langue = null;
        try { pose = base.GetItemStatusCore(); }
        catch { /* repli badge ci-dessous */ }
        // Lecture DP gardée : un peer ne lève jamais
        // (appel hors thread d'interface = repli, pas
        // de renvoi synchrone pendant une lecture UIA).
        try
        {
            if (Owner is FilePickerCustom controle)
            {
                texte = controle.BadgeText;
                langue = controle.UiLanguage;
            }
        }
        catch { /* repli : aucun statut de badge */ }
        return UiaHelper.StatutBadge(Owner, texte, pose, langue);
    }

    private void OnOwnerIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        bool ancienReadOnly = !(bool)e.OldValue;
        bool readOnly = IsReadOnly;
        if (ancienReadOnly == readOnly) return;
        UiaHelper.LeverProprieteConnecteeUia(this, ValuePatternIdentifiers.IsReadOnlyProperty, ancienReadOnly, readOnly);
    }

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
        string aide;
        try { aide = base.GetHelpTextCore(); }
        catch { aide = AutomationProperties.GetHelpText(Controle) ?? string.Empty; }
        // Message de validation (ValidationState) : sans aide
        // posée par l'app, le message effectif est l'aide utile
        // pour un lecteur d'écran (canal HelpText, ItemStatus
        // reste au badge). Lecture gardée : un peer ne lève
        // jamais (TPL-05).
        if (string.IsNullOrEmpty(aide) && Owner is FilePickerCustom champ)
        {
            try { return champ.MessageValidationUia; }
            catch { return string.Empty; }
        }
        return aide;
    }

    // Enfants visuels : le
    // champ du chemin (Edit + Text) et le bouton
    // « Parcourir… » (Invoke ouvre le dialogue) doivent être
    // atteignables au lecteur d'écran — avec GetChildrenCore
    // vide, l'action principale du contrôle n'avait aucun
    // chemin UIA.
    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
        => UiaHelper.CollecterPeersVisuels(Controle);

    // Focus composite : OnGotKeyboardFocus redirige le focus
    // vers le champ ou le bouton, donc UIElement.Focus()
    // rend faux et le SetFocusCore de base levait
    // « SetFocusFailed » après un focus réussi. Le focus UIA
    // va directement à la cible clavier ; HasKeyboardFocus
    // rapporte le focus du composite.
    /// <inheritdoc/>
    protected override void SetFocusCore() => UiaHelper.FocaliserCible(Controle, Controle.CibleFocusUIA);

    /// <inheritdoc/>
    protected override bool HasKeyboardFocusCore() => Controle.IsKeyboardFocusWithin;

    /// <inheritdoc/>
    public bool IsReadOnly => !Controle.IsEnabled;

    /// <inheritdoc/>
    public string Value => Controle.SelectedFilePath ?? string.Empty;

    /// <inheritdoc/>
    public void SetValue(string value)
    {
        if (!Controle.IsEnabled) throw new ElementNotEnabledException();
        // ArgumentNullException : null vidait le chemin en silence
        // (parité TextBoxAutomationPeer.SetValue). SetCurrentValue :
        // un Binding TwoWay sur SelectedFilePath survit à l'écriture
        // UIA (RA2.5). Contrat documenté inchangé : pose directe
        // même si IsEditable est faux (UIA-08).
        Compat.ThrowIfNull(value);
        Controle.SetCurrentValue(FilePickerCustom.SelectedFilePathProperty, value);
    }
}
