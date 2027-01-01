// CustomObjectWPF — RichTextBoxCustom
//
// Réinvention du RichTextBox, mode « Word » : une barre
// d'outils de mise en forme (police, taille,
// gras/italique/souligné/barré, couleurs, alignement, puces,
// numéros, annuler/rétablir, effacer la mise en forme)
// au-dessus de la zone de texte, affichée par ShowToolbar,
// qui se replie dans un menu hamburger (≡) quand le contrôle
// est trop étroit (comme le collapse d'une navbar
// Bootstrap). Mode lecture Markdown (MarkdownPreview, comme
// Obsidian) : le texte source s'affiche mis en forme, avec
// un bouton de bascule visible « Source ⇄ Aperçu » dans la
// barre. En aperçu, un clic sur un bloc rendu révèle sa
// source Markdown pour l'éditer sur place : en sortant du
// bloc, il se re-rend et Text est mis à jour. Une barre de
// statut en bas affiche les compteurs (ShowStatusBar, vrai
// par défaut, v53) : elle reste visible avec la barre
// d'outils, dans tous les modes (source, aperçu, édition de
// bloc), et les compteurs suivent la frappe en direct, y
// compris pendant l'édition d'un bloc. Les textes du
// contrôle (infobulles, barre de statut, correcteur) sont
// embarqués en FR/EN/DE/ES : la langue suit UiLanguage (ou
// la Language héritée), repli anglais hors des 4 langues. La
// résolution de langue vit dans LanguageResolver (Common.cs,
// v56) ; Text est lié TwoWay par défaut et les poses
// silencieuses passent par SilentUpdate (Common.cs, v56).
// Wrapper Control (comme PasswordBoxCustom) autour d'un vrai
// RichTextBox : la barre d'outils et l'aperçu imposent un
// conteneur, et on garde le Document / la sélection du
// RichTextBox d'origine. UNE seule série de propriétés pour
// TOUS les boutons de la barre (ToolbarButtonBackground /
// Hover / Pressed / Active / Foreground / CornerRadius) : le
// même réglage pour chaque bouton, pas 60 propriétés. Depuis
// le lot 5F, les boutons, combos, séparateurs et icônes de
// la barre sont déclarés dans le template XAML (parties
// PART_*, restylables et réordonnables par un template
// consommateur) ; le code câble les parties du template
// courant (handlers, états actifs, infobulles localisées,
// ItemsSource des combos, débordement hamburger). Les trois
// popups de la barre (couleur du texte, surligneur,
// recherche) restent construites en code et ancrées sur les
// parties. La couleur des icônes suit le Foreground du
// bouton (liaisons AncestorType ButtonBase).

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Reflection;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;
using Controls = System.Windows.Controls;
using Media = System.Windows.Media;
using WPF = System.Windows;
using System.ComponentModel;

namespace CustomObjectWPF.Model;

/// <summary>
/// Zone de texte riche avec barre d'outils « Word » (ShowToolbar) et
/// lecture Markdown (MarkdownPreview). Le texte brut (ou la source
/// Markdown) passe par Text ; le document mis en forme par Document.
/// Ses propres textes (infobulles, statut, correcteur) suivent
/// UiLanguage (ou la Language héritée), textes FR/EN/DE/ES embarqués.
/// </summary>
[TemplatePart(Name = "PART_FieldGrid", Type = typeof(Controls.Grid))]
[TemplatePart(Name = "PART_GlowBorder", Type = typeof(Controls.Border))]
[TemplatePart(Name = "PART_ToolbarBorder", Type = typeof(Controls.Border))]
[TemplatePart(Name = "PART_ToolbarPanel", Type = typeof(Controls.StackPanel))]
[TemplatePart(Name = "PART_HamburgerBtn", Type = typeof(Controls.Button))]
[TemplatePart(Name = "PART_EditorGrid", Type = typeof(Controls.Grid))]
[TemplatePart(Name = "PART_InnerBox", Type = typeof(Controls.RichTextBox))]
[TemplatePart(Name = "PART_PreviewBox", Type = typeof(Controls.RichTextBox))]
[TemplatePart(Name = "PART_Watermark", Type = typeof(Controls.TextBlock))]
[TemplatePart(Name = "PART_StatusBorder", Type = typeof(Controls.Border))]
[TemplatePart(Name = "PART_StatusText", Type = typeof(Controls.TextBlock))]
[TemplatePart(Name = "PART_OverflowPopup", Type = typeof(Controls.Primitives.Popup))]
[TemplatePart(Name = "PART_OverflowPanel", Type = typeof(Controls.StackPanel))]
// Barre d'outils : parties déclarées dans PART_ToolbarPanel,
// dans l'ordre d'affichage. Toutes sont optionnelles : une
// partie absente du template consommateur est simplement
// absente de la barre (le code garde le null).
[TemplatePart(Name = "PART_ComboPolice", Type = typeof(Controls.ComboBox))]
[TemplatePart(Name = "PART_ComboTaille", Type = typeof(Controls.ComboBox))]
[TemplatePart(Name = "PART_BtnGras", Type = typeof(Controls.Primitives.ToggleButton))]
[TemplatePart(Name = "PART_BtnItalique", Type = typeof(Controls.Primitives.ToggleButton))]
[TemplatePart(Name = "PART_BtnSouligne", Type = typeof(Controls.Primitives.ToggleButton))]
[TemplatePart(Name = "PART_BtnBarre", Type = typeof(Controls.Primitives.ToggleButton))]
[TemplatePart(Name = "PART_BtnCouleurTexte", Type = typeof(Controls.Button))]
[TemplatePart(Name = "PART_BtnSurligneur", Type = typeof(Controls.Primitives.ToggleButton))]
[TemplatePart(Name = "PART_BtnAlignGauche", Type = typeof(Controls.Primitives.ToggleButton))]
[TemplatePart(Name = "PART_BtnAlignCentre", Type = typeof(Controls.Primitives.ToggleButton))]
[TemplatePart(Name = "PART_BtnAlignDroite", Type = typeof(Controls.Primitives.ToggleButton))]
[TemplatePart(Name = "PART_BtnAlignJustifie", Type = typeof(Controls.Primitives.ToggleButton))]
[TemplatePart(Name = "PART_BtnPuces", Type = typeof(Controls.Primitives.ToggleButton))]
[TemplatePart(Name = "PART_BtnNumeros", Type = typeof(Controls.Primitives.ToggleButton))]
[TemplatePart(Name = "PART_BtnAnnuler", Type = typeof(Controls.Button))]
[TemplatePart(Name = "PART_BtnRetablir", Type = typeof(Controls.Button))]
[TemplatePart(Name = "PART_BtnEffacer", Type = typeof(Controls.Button))]
[TemplatePart(Name = "PART_BtnRecherche", Type = typeof(Controls.Button))]
[TemplatePart(Name = "PART_BtnBasculeApercu", Type = typeof(Controls.Primitives.ToggleButton))]
[TemplatePart(Name = "PART_TexteBasculeApercu", Type = typeof(Controls.TextBlock))]
[TemplatePart(Name = "PART_BarreCouleurTexte", Type = typeof(System.Windows.Shapes.Rectangle))]
[TemplatePart(Name = "PART_BarreSurligneur", Type = typeof(System.Windows.Shapes.Rectangle))]
[TemplatePart(Name = "PART_Separateur1", Type = typeof(Controls.Border))]
[TemplatePart(Name = "PART_Separateur2", Type = typeof(Controls.Border))]
[TemplatePart(Name = "PART_Separateur3", Type = typeof(Controls.Border))]
[TemplatePart(Name = "PART_Separateur4", Type = typeof(Controls.Border))]
[TemplatePart(Name = "PART_Separateur5", Type = typeof(Controls.Border))]
[TemplatePart(Name = "PART_Separateur6", Type = typeof(Controls.Border))]
[TemplatePart(Name = "PART_Separateur7", Type = typeof(Controls.Border))]
public class RichTextBoxCustom : Control
{
    static RichTextBoxCustom()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(RichTextBoxCustom),
            new FrameworkPropertyMetadata(typeof(RichTextBoxCustom)));
        // Transfert inter-thread des Freezables hérités (FUZZ-01) :
        // Background/BorderBrush/Foreground/OpacityMask/Effect/
        // RenderTransform/Clip coercés comme les DP librairie.
        FreezableHelper.AppliquerCoercitionHeritees(typeof(RichTextBoxCustom));
    }

    #region Dependency Properties

    /// <summary>
    /// Texte brut du contrôle (ou source Markdown quand MarkdownPreview
    /// est vrai). Lecture/écriture dans les deux sens avec la zone
    /// interne. Poser Text remplace le document (mise en forme
    /// perdue) — sauf si le texte posé est le même que le texte
    /// actuel à retours de ligne près : le document, et son
    /// historique Undo/Redo, sont alors conservés.
    /// Lié TwoWay par défaut (BindsTwoWayByDefault, v56) : un Binding
    /// sans Mode explicite remonte la frappe dans la source, comme
    /// le TextBox de WPF — avant, il fallait écrire Mode=TwoWay ou
    /// relire Text en code (constat MesFilms). La remontée se fait
    /// à chaque changement (UpdateSourceTrigger PropertyChanged,
    /// le défaut de la métadonnée), pas seulement à la perte de
    /// focus comme le TextBox de WPF : les compteurs et les
    /// aperçus liés suivent la frappe en direct.
    ///   &lt;custom:RichTextBoxCustom Text="{Binding Critique}" /&gt;
    /// Le texte relu depuis un Document suit TextRange.Text :
    /// les marqueurs de liste (puces, numéros) y figurent comme
    /// caractères, et un objet embarqué (image) y vaut une
    /// espace (GetTextInternal, TextRangeBase.cs).
    /// Pour charger un texte sans lever TextChanged, poser dans
    /// un scope SilentUpdate (Common.cs) : la valeur et le Binding
    /// circulent, l'événement est retenu. null est ramené à ""
    /// (coercition, comme le TextBox de WPF : un Binding peut
    /// pousser null, Text ne vaut jamais null).
    /// </summary>
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(
            nameof(Text),
            typeof(string),
            typeof(RichTextBoxCustom),
            new FrameworkPropertyMetadata(
                string.Empty,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnTextChanged,
                CoerceTextValue));

    /// <summary>
    /// Document mis en forme (FlowDocument du RichTextBox interne).
    /// null (défaut) = un document vide tout neuf, créé au chargement.
    /// Lié TwoWay par défaut (BindsTwoWayByDefault, v57,
    /// décision 5.3) : un Binding sans Mode explicite reçoit le
    /// document courant quand il change (frappe, pose de Text),
    /// comme Text. SearchText, lui, reste non-TwoWay (état
    /// d'interface transitoire).
    /// </summary>
    public static readonly DependencyProperty DocumentProperty =
        DependencyProperty.Register(
            nameof(Document),
            typeof(FlowDocument),
            typeof(RichTextBoxCustom),
            new FrameworkPropertyMetadata(
                null,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnDocumentChanged,
                CoerceDocumentValue));

    /// <summary>
    /// Vue stylée du document en balises courtes (nouveau v60) :
    /// [bold], [italic], [underline], [strikethrough],
    /// [font=Arial], [size=14], [color=#FF0000], [highlight=],
    /// [sup], [sub], [link=], [code], blocs [h1]–[h6], [quote],
    /// [list]/[item], [align=], [codeblock], [hr]. Poser
    /// StyledText remplace le document par le contenu décrit
    /// (une unité Undo, comme poser Text) ; la lecture rend la
    /// forme canonique du document courant — poser puis relire
    /// peut donc normaliser la chaîne (ordre des balises, runs
    /// fusionnés, couleurs #RRGGBB majuscules), et
    /// poser(relire) est stable. Lié TwoWay par défaut : un
    /// Binding reçoit la forme canonique à chaque mutation du
    /// document (frappe, barre d'outils, pose de Text ou de
    /// Document) ; sans Binding, la lecture recalcule à la
    /// demande (cache). Règles : balise inconnue ou mal formée =
    /// texte littéral, jamais d'exception ; couleurs en hex
    /// seulement (#RRGGBB ou #AARRGGBB, un nom de couleur reste
    /// littéral) ; [size=] ramené dans 1–512 ; liens http,
    /// https et mailto seulement (un autre schéma perd le lien,
    /// le texte reste) ; l'entrée est tronquée à
    /// MaxPasteTextChars avant lecture. Un tableau se lit en
    /// Markdown (GFM) dans le StyledText, styles des cellules
    /// en balises, et se relit comme tableau ; les styles
    /// posés sur un paragraphe entier (taille, police,
    /// couleur, gras…) se récupèrent en balises. Pertes
    /// documentées : les objets embarqués (images) se lisent
    /// en texte seul ; [code] impose police et fond de code.
    /// null est ramené à "" (coercition, comme Text).
    /// </summary>
    public static readonly DependencyProperty StyledTextProperty =
        DependencyProperty.Register(
            nameof(StyledText),
            typeof(string),
            typeof(RichTextBoxCustom),
            new FrameworkPropertyMetadata(
                string.Empty,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnStyledTextChanged,
                CoerceTextValue));

    /// <summary>
    /// Vue Markdown standard du document (nouveau v60) :
    /// titres #, gras/italique/barré, code, listes
    /// imbriquées, citations, liens, règles --- et tableaux
    /// GFM affichés pour vrai. Poser MarkdownText remplace
    /// le document par le Markdown décrit (une unité Undo,
    /// comme poser Text) ; la lecture rend la forme
    /// canonique du document courant — poser puis relire
    /// peut donc normaliser la chaîne (titres en #, listes
    /// renumérotées, tableaux ré-émis avec leurs
    /// alignements), et poser(relire) est stable. En mode
    /// aperçu Markdown, la lecture rend la source courante
    /// (Text) et la pose remplace la source puis re-rend
    /// l'aperçu : une seule vérité. Lié TwoWay par défaut,
    /// même mécanisme que StyledText. Règles : jamais
    /// d'exception ; liens http, https et mailto seulement
    /// (un autre schéma perd le lien, le texte reste) ; HTML
    /// inline lu comme texte littéral ; images dégradées en
    /// texte alternatif ; l'entrée est tronquée à
    /// MaxPasteTextChars avant lecture. Pertes documentées :
    /// police, couleur, taille, souligné, surlignage,
    /// exposant/indice et alignement ne survivent pas à
    /// MarkdownText (StyledText les conserve) ; un saut de
    /// ligne dans un paragraphe devient un espace. null est
    /// ramené à "" (coercition, comme Text).
    /// </summary>
    public static readonly DependencyProperty MarkdownTextProperty =
        DependencyProperty.Register(
            nameof(MarkdownText),
            typeof(string),
            typeof(RichTextBoxCustom),
            new FrameworkPropertyMetadata(
                string.Empty,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnMarkdownTextChanged,
                CoerceTextValue));

    /// <summary>
    /// Affiche la barre d'outils de mise en forme au-dessus du texte.
    /// Faux par défaut : le contrôle ressemble à un RichTextBox normal.
    /// </summary>
    public static readonly DependencyProperty ShowToolbarProperty =
        DependencyProperty.Register(
            nameof(ShowToolbar),
            typeof(bool),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(false));

    /// <summary>
    /// Mode lecture Markdown (comme Obsidian) : le texte s'affiche mis
    /// en forme au lieu de la zone d'édition. Les boutons de mise en
    /// forme sont désactivés dans ce mode, sauf le bouton de bascule
    /// « Source ⇄ Aperçu » qui permet de revenir à l'édition
    /// et le bouton de recherche (v58 : la recherche agit alors sur
    /// le texte rendu de l'aperçu). La bascule n'apparaît qu'en mode
    /// Markdown (demande Samuel v58) : cachée tant que l'aperçu n'a
    /// jamais été activé (contrôle texte riche ordinaire), visible
    /// dès la première activation de l'aperçu et ensuite aussi en
    /// vue Source (pour pouvoir retourner à l'aperçu), épinglée dans
    /// la barre (jamais reléguée au menu hamburger).
    /// En aperçu, chaque bloc rendu (paragraphe, titre, liste,
    /// citation, bloc de code, règle) est éditable par révélation de
    /// sa source : un clic sur le bloc affiche sa source
    /// Markdown dans un champ d'édition, et en sortant du bloc (clic
    /// ailleurs, Tab, Ctrl+Entrée) le bloc se re-rend et Text est mis
    /// à jour (TextChanged est levé). Échap annule l'édition du bloc.
    /// Un clic sous le dernier bloc ajoute un nouveau bloc à la fin.
    /// Honnêteté : ce n'est PAS du WYSIWYG caractère par caractère
    /// dans le rendu — on édite la source du bloc, pas le texte mis
    /// en forme. IsReadOnly = true désactive aussi l'édition de bloc
    /// (l'aperçu redevient une lecture seule, sélection et copie
    /// restent possibles) ; MarkdownBlockEditingEnabled = false
    /// la désactive aussi, sans rendre le mode source en
    /// lecture seule. Faux par défaut.
    /// </summary>
    public static readonly DependencyProperty MarkdownPreviewProperty =
        DependencyProperty.Register(
            nameof(MarkdownPreview),
            typeof(bool),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(false, OnMarkdownPreviewChanged));

    /// <summary>
    /// Édition de bloc dans l'aperçu Markdown :
    /// vrai (défaut) = un clic (ou Entrée / F2) sur un bloc rendu
    /// révèle sa source pour l'éditer sur place, comme depuis la
    /// v54, et un clic dans le vide sous le document commence un
    /// nouveau bloc. Faux = l'aperçu reste en lecture : les blocs
    /// ne passent plus en édition (ni au clic, ni au clavier),
    /// mais la sélection et la copie du texte rendu restent
    /// possibles. Contrairement à IsReadOnly, le mode source
    /// reste éditable : seul le geste d'édition dans l'aperçu est
    /// coupé. Passer à faux pendant une édition de bloc la
    /// confirme (le travail tapé n'est pas perdu), comme
    /// IsReadOnly. En XAML : MarkdownBlockEditingEnabled="False".
    /// </summary>
    public static readonly DependencyProperty MarkdownBlockEditingEnabledProperty =
        DependencyProperty.Register(
            nameof(MarkdownBlockEditingEnabled),
            typeof(bool),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(true, OnMarkdownBlockEditingEnabledChanged));

    /// <summary>
    /// Zoom de la zone d'édition (éditeur + aperçu). 1,0 par défaut,
    /// borné entre 0,5 et 3,0.
    /// </summary>
    public static readonly DependencyProperty ZoomProperty =
        DependencyProperty.Register(
            nameof(Zoom),
            typeof(double),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(1.0, OnZoomChanged, CoerceZoom));

    /// <summary>
    /// Texte recherché par FindNext / FindPrevious (recherche
    /// insensible à la casse, avec retour au début en fin de document).
    /// Vide par défaut : FindNext / FindPrevious ne font rien.
    /// </summary>
    public static readonly DependencyProperty SearchTextProperty =
        DependencyProperty.Register(
            nameof(SearchText),
            typeof(string),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(string.Empty, OnSearchTextChanged, CoerceTextValue));

    private static readonly DependencyPropertyKey WordCountPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(WordCount),
            typeof(int),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(0));

    /// <summary>Identifie la propriété de dépendance WordCount.</summary>
    public static readonly DependencyProperty WordCountProperty =
        WordCountPropertyKey.DependencyProperty;

    private static readonly DependencyPropertyKey CharacterCountPropertyKey =
        DependencyProperty.RegisterReadOnly(
            nameof(CharacterCount),
            typeof(int),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(0));

    /// <summary>Identifie la propriété de dépendance CharacterCount.</summary>
    public static readonly DependencyProperty CharacterCountProperty =
        CharacterCountPropertyKey.DependencyProperty;

    /// <summary>
    /// Lecture seule (le texte ne s'édite plus, la sélection reste
    /// possible). Relayé au RichTextBox interne. Faux par défaut.
    /// </summary>
    public static readonly DependencyProperty IsReadOnlyProperty =
        DependencyProperty.Register(
            nameof(IsReadOnly),
            typeof(bool),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(false, OnIsReadOnlyChanged));

    /// <summary>
    /// Correcteur orthographique du RichTextBox interne (soulignés
    /// rouges). Relayé via SpellCheck.SetIsEnabled. Faux par défaut.
    /// </summary>
    public static readonly DependencyProperty SpellCheckEnabledProperty =
        DependencyProperty.Register(
            nameof(SpellCheckEnabled),
            typeof(bool),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(false, OnSpellCheckChanged));

    /// <summary>
    /// Autorise le collage et le dépôt des formats XAML
    /// (Xaml / XamlPackage) du presse-papiers. Faux par défaut :
    /// ces formats sont refusés, car le lecteur XAML de WPF
    /// instancie les types nommés dans le markup collé (éléments
    /// d'interface, ObjectDataProvider — famille CVE-2026-50646) ;
    /// un presse-papiers piégé pourrait faire exécuter du code
    /// dans l'application hôte. Le texte, le RTF et les images
    /// continuent de coller, bornés en taille (texte :
    /// 10 000 000 caractères ; RTF : 20 000 000 ; image :
    /// 16 000 000 pixels ; au-delà, le format est refusé, avec
    /// repli du RTF vers le texte brut). Vrai restaure le
    /// comportement du RichTextBox de base (collage XAML accepté,
    /// mise en forme WPF parfaite entre RichTextBox), plafonds de
    /// taille toujours appliqués : à n'activer que si la source
    /// du presse-papiers est de confiance. Ne concerne pas la
    /// propriété Document, qui reste du contenu de confiance
    /// construit par l'hôte.
    /// </summary>
    public static readonly DependencyProperty AllowXamlPasteProperty =
        DependencyProperty.Register(
            nameof(AllowXamlPaste),
            typeof(bool),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(false));

    /// <summary>
    /// Plafond du texte inséré par un collage/dépôt dans
    /// l'éditeur (caractères du texte résultant mesuré par
    /// TextRange.Text, retours de paragraphe \r\n inclus) :
    /// au-delà, le collage est refusé en entier
    /// (PasteRefused GlobalLimit) — avant insertion quand la
    /// borne inférieure le prouve, sinon après mesure du
    /// contenu dans un document détaché, sinon (dernier
    /// filet) annulé après insertion par la mesure différée.
    /// Défaut : 10 000 000, le plafond de sécurité de la
    /// librairie ; la valeur est coercée dans
    /// [0, 10 000 000] : on peut resserrer le plafond, jamais
    /// relever le plafond de sécurité (insérer plus de 10M de
    /// caractères formate des minutes dans le PTS natif,
    /// SEC-40). 0 refuse tout collage insérant du texte. Ne
    /// concerne ni la frappe ni la propriété Document
    /// (contenu de confiance construit par l'hôte), ni les
    /// champs plain imbriqués dans un Document externe (leur
    /// MaxLength et le plafond global les gouvernent).
    /// </summary>
    public static readonly DependencyProperty MaxPasteTextCharsProperty =
        DependencyProperty.Register(
            nameof(MaxPasteTextChars),
            typeof(int),
            typeof(RichTextBoxCustom),
            new FrameworkPropertyMetadata(
                PastePolicy.MaxTextChars,
                FrameworkPropertyMetadataOptions.None,
                null,
                CoerceMaxPasteTextChars));

    private static object CoerceMaxPasteTextChars(
        DependencyObject d, object baseValue)
        => PastePolicy.PlafondTexteBorne((int)baseValue);

    /// <summary>
    /// Langue des textes du contrôle (infobulles de la barre
    /// d'outils, barre de statut, correcteur orthographique) :
    /// une étiquette BCP 47 ("fr-FR", "en-US", "de-DE",
    /// "es-ES"...). Vide (défaut) = suit la Language héritée
    /// (celle de la fenêtre). Textes embarqués FR/EN/DE/ES ;
    /// une autre langue retombe en anglais pour les textes, et
    /// le correcteur suit UiLanguage (v57, C12 ; sans
    /// UiLanguage, il garde la Language héritée telle quelle).
    /// La résolution (langue effective, table, correcteur) est
    /// partagée : LanguageResolver (Common.cs, v56).
    /// </summary>
    public static readonly DependencyProperty UiLanguageProperty =
        DependencyProperty.Register(
            nameof(UiLanguage),
            typeof(string),
            typeof(RichTextBoxCustom),
            new PropertyMetadata("", OnUiLanguageChanged));

    /// <summary>
    /// Coins arrondis du champ. 0 = rectangle vif. Défaut : 10.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(new CornerRadius(10), null, CoerceCornerRadius));
    // Coercition des coins (re-vérification cycle de
    // vie/hostiles 2026-12-06, harmonisation RA5.8 avec les
    // contrôles déjà coercés) : rayons NaN/infinis/négatifs
    // assainis par BornesSecurite.CoinsSurs.
    private static object CoerceCornerRadius(DependencyObject d, object baseValue)
    {
        return baseValue is CornerRadius coins ? BornesSecurite.CoinsSurs(coins) : baseValue;
    }


    /// <summary>
    /// Couleur de la bordure quand le champ a le focus (clavier).
    /// null (défaut) = garde BorderBrush.
    /// </summary>
    public static readonly DependencyProperty FocusedBorderBrushProperty =
        DependencyProperty.Register(
            nameof(FocusedBorderBrush),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => FocusedBorderBrushProperty)));

    /// <summary>
    /// Texte d'aide affiché quand le document est vide (ex. « Écris ici… »). « Écris
    /// ton texte... »). Vide (défaut) = pas de texte d'aide.
    /// </summary>
    public static readonly DependencyProperty WatermarkProperty =
        DependencyProperty.Register(
            nameof(Watermark),
            typeof(string),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(string.Empty, null, CoerceWatermark));
    // Coercition Watermark (fuzz équipe 4, 2026-12-06) :
    // harmonisée avec PasswordBox/FilePicker/TagBox — un
    // watermark géant (1M de caractères) partait en mesure de
    // TextBlock à chaque layout. Troncature à 256 sans couper
    // une paire de surrogates ; null préservé.
    private static object CoerceWatermark(DependencyObject d, object baseValue)
    {
        if (baseValue is not string texte || texte.Length <= 256) return baseValue;
        return texte.Substring(0, char.IsHighSurrogate(texte[255]) ? 255 : 256);
    }

    /// <summary>
    /// Couleur du texte d'aide. Défaut : gris #FF808080.
    /// </summary>
    public static readonly DependencyProperty WatermarkColorProperty =
        DependencyProperty.Register(
            nameof(WatermarkColor),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FF808080")), null, FreezableHelper.CoercerPour(() => WatermarkColorProperty)));

    /// <summary>Identifie la propriété de dépendance Neon.</summary>
    public static readonly DependencyProperty NeonProperty =
        DependencyProperty.Register(
            nameof(Neon),
            typeof(bool),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(false, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonRadius.</summary>
    public static readonly DependencyProperty NeonRadiusProperty =
        DependencyProperty.Register(
            nameof(NeonRadius),
            typeof(double),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(20.0, OnNeonPropertyChanged));

    /// <summary>Identifie la propriété de dépendance NeonColor.</summary>
    public static readonly DependencyProperty NeonColorProperty =
        DependencyProperty.Register(
            nameof(NeonColor),
            typeof(Media.Color),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

    // Scrollbar : mêmes noms, mêmes types, mêmes défauts que
    // ScrollViewerCustom et ListBoxCustom (un seul design de
    // scrollbar, RA5.8). Appliquées aux deux champs internes
    // (éditeur et aperçu Markdown) par le style
    // RichTextBoxScrollBarStyle du template.

    /// <summary>
    /// Couleur de la pastille de la scrollbar. Défaut : gris clair
    /// #FFC8C8C8 (voir ScrollViewerCustom.DefaultScrollBarThumbBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarThumbBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarThumbBrush),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarThumbBrush, null, FreezableHelper.CoercerPour(() => ScrollBarThumbBrushProperty)));

    /// <summary>
    /// Couleur de la piste de la scrollbar. Défaut : gris très clair
    /// #FFF0F0F0 (voir ScrollViewerCustom.DefaultScrollBarTrackBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarTrackBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarTrackBrush),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarTrackBrush, null, FreezableHelper.CoercerPour(() => ScrollBarTrackBrushProperty)));

    /// <summary>
    /// Couleur de la pastille de la scrollbar au survol. Défaut :
    /// gris moyen #FFA8A8A8 (voir ScrollViewerCustom.DefaultScrollBarHoverBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarHoverBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarHoverBrush),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarHoverBrush, null, FreezableHelper.CoercerPour(() => ScrollBarHoverBrushProperty)));

    /// <summary>
    /// Couleur de la pastille de la scrollbar pendant le drag.
    /// Défaut : gris foncé #FF808080 (voir
    /// ScrollViewerCustom.DefaultScrollBarPressedBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarPressedBrushProperty =
        DependencyProperty.Register(
            nameof(ScrollBarPressedBrush),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarPressedBrush, null, FreezableHelper.CoercerPour(() => ScrollBarPressedBrushProperty)));

    /// <summary>
    /// Largeur de la scrollbar, en px. Défaut : 12 (voir
    /// ScrollViewerCustom.DefaultScrollBarWidth). Non finie =
    /// ramenée à 12, négative = 0 (même coercition que
    /// ScrollViewerCustom).
    /// </summary>
    public static readonly DependencyProperty ScrollBarWidthProperty =
        DependencyProperty.Register(
            nameof(ScrollBarWidth),
            typeof(double),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarWidth, null, CoerceScrollBarWidth));

    private static object CoerceScrollBarWidth(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return Compat.EstFini(v) ? Compat.Borner(v, 0.0, 200.0) : ScrollViewerCustom.DefaultScrollBarWidth;
    }

    /// <summary>
    /// Coins arrondis de la pastille de la scrollbar. Défaut : 6
    /// (voir ScrollViewerCustom.DefaultScrollBarCornerRadius).
    /// </summary>
    public static readonly DependencyProperty ScrollBarCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ScrollBarCornerRadius),
            typeof(CornerRadius),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarCornerRadius, null, CoerceCornerRadius));

    /// <summary>
    /// Opacité de la scrollbar (0 = invisible, 1 = opaque).
    /// Défaut : 1 (voir ScrollViewerCustom.DefaultScrollBarOpacity).
    /// </summary>
    public static readonly DependencyProperty ScrollBarOpacityProperty =
        DependencyProperty.Register(
            nameof(ScrollBarOpacity),
            typeof(double),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarOpacity, null, CoerceScrollBarOpacity));

    private static object CoerceScrollBarOpacity(DependencyObject d, object baseValue)
    {
        double v = (double)baseValue;
        return double.IsNaN(v) ? ScrollViewerCustom.DefaultScrollBarOpacity : Compat.Borner(v, 0.0, 1.0);
    }

    /// <summary>
    /// Affiche des flèches aux deux bouts de la scrollbar (haut /
    /// bas) pour défiler ligne par ligne. Faux par défaut.
    /// </summary>
    public static readonly DependencyProperty ShowArrowButtonsProperty =
        DependencyProperty.Register(
            nameof(ShowArrowButtons),
            typeof(bool),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(false));

    /// <summary>
    /// Coins arrondis de la PISTE de la scrollbar (la barre
    /// extérieure, pas la pastille). Défaut : 6, comme la pastille
    /// (voir ScrollViewerCustom.DefaultScrollBarCornerRadius) :
    /// la barre forme une pilule.
    /// </summary>
    public static readonly DependencyProperty ScrollBarTrackCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ScrollBarTrackCornerRadius),
            typeof(CornerRadius),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(ScrollViewerCustom.DefaultScrollBarCornerRadius, null, CoerceCornerRadius));

    /// <summary>
    /// Fond des flèches de la scrollbar (quand ShowArrowButtons
    /// est vrai). null (défaut) = transparent.
    /// </summary>
    public static readonly DependencyProperty ScrollBarArrowBackgroundProperty =
        DependencyProperty.Register(
            nameof(ScrollBarArrowBackground),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => ScrollBarArrowBackgroundProperty)));

    /// <summary>
    /// Fond des flèches de la scrollbar quand la souris est
    /// dessus. null (défaut) = garde ScrollBarArrowBackground.
    /// </summary>
    public static readonly DependencyProperty ScrollBarArrowHoverBackgroundProperty =
        DependencyProperty.Register(
            nameof(ScrollBarArrowHoverBackground),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => ScrollBarArrowHoverBackgroundProperty)));

    /// <summary>
    /// Couleur des triangles des flèches de la scrollbar (quand
    /// ShowArrowButtons est vrai). null (défaut) = la couleur de
    /// la pastille (ScrollBarThumbBrush).
    /// </summary>
    public static readonly DependencyProperty ScrollBarArrowForegroundProperty =
        DependencyProperty.Register(
            nameof(ScrollBarArrowForeground),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, null, FreezableHelper.CoercerPour(() => ScrollBarArrowForegroundProperty)));

    /// <summary>
    /// L'arbitrage molette maison est-il actif (éditeur, aperçu
    /// Markdown et listes déroulantes de la barre d'outils) ?
    /// Vrai par défaut (comportement actuel, nouveau v59) : la
    /// molette défile le texte en tunnel (WheelScrollHelper :
    /// lignes par cran, Shift+molette horizontal) et, aux bouts,
    /// est relayée une fois à la page. Faux : notre interception
    /// tunnel ne fait rien et le comportement natif de base
    /// s'applique — le ScrollViewer interne de l'éditeur ou de
    /// l'aperçu défile en bulle comme un RichTextBox WPF plain
    /// (molette verticale seulement, événement consommé aux
    /// bouts, aucun relais maison) ; un ancêtre
    /// ScrollViewerCustom peut encore relayer aux bouts par son
    /// propre arbitrage. Les listes police/taille ouvertes
    /// défilent alors par leur ScrollViewer natif, qui consomme
    /// aux bouts (la page derrière la Popup ne défile pas, comme
    /// le natif). L'opt-out vise notre arbitrage tunnel, pas le
    /// défilement natif du texte.
    /// </summary>
    public static readonly DependencyProperty WheelScrollEnabledProperty =
        DependencyProperty.Register(
            nameof(WheelScrollEnabled),
            typeof(bool),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(true));

    // Badge (pastille sur un coin, comme le Néon) : les 6 DPs sont
    // déclarés ici, le rendu est factorisé dans BadgeHelper (Common.cs).
    /// <summary>Identifie la propriété de dépendance BadgeText.</summary>
    public static readonly DependencyProperty BadgeTextProperty =
        DependencyProperty.Register(
            nameof(BadgeText),
            typeof(string),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgePosition.</summary>
    public static readonly DependencyProperty BadgePositionProperty =
        DependencyProperty.Register(
            nameof(BadgePosition),
            typeof(BadgePosition),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(BadgePosition.TopRight, OnBadgePropertyChanged));

    /// <summary>Identifie la propriété de dépendance BadgeBackground.</summary>
    public static readonly DependencyProperty BadgeBackgroundProperty =
        DependencyProperty.Register(
            nameof(BadgeBackground),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBackgroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeForeground.</summary>
    public static readonly DependencyProperty BadgeForegroundProperty =
        DependencyProperty.Register(
            nameof(BadgeForeground),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeForegroundProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderBrush.</summary>
    public static readonly DependencyProperty BadgeBorderBrushProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderBrush),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnBadgePropertyChanged, FreezableHelper.CoercerPour(() => BadgeBorderBrushProperty)));

    /// <summary>Identifie la propriété de dépendance BadgeBorderThickness.</summary>
    public static readonly DependencyProperty BadgeBorderThicknessProperty =
        DependencyProperty.Register(
            nameof(BadgeBorderThickness),
            typeof(Thickness),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(new Thickness(2), OnBadgePropertyChanged, CoerceBadgeBorderThickness));
    // Coercition BadgeBorderThickness (fuzz équipe 4,
    // 2026-12-06) : harmonisée avec les contrôles frères déjà
    // coercés — le rendu bornait déjà (BadgeHelper), mais la
    // valeur effective restait 1e308/NaN.
    private static object CoerceBadgeBorderThickness(DependencyObject d, object baseValue)
        => baseValue is Thickness epaisseur ? BornesSecurite.EpaisseurBordureSure(epaisseur) : baseValue;

    // --- Barre d'outils : UNE seule série pour TOUS les boutons ---
    // (demande de Samuel : le même réglage pour chaque bouton, pour
    // éviter 60 propriétés). null = retombée neutre (voir
    // RefreshBarreOutils : transparent / survol et appuyé semi-
    // transparents / actif bleu pâle).

    /// <summary>
    /// Fond de la barre d'outils. null (défaut) = transparent (le fond
    /// du contrôle passe à travers).
    /// </summary>
    public static readonly DependencyProperty ToolbarBackgroundProperty =
        DependencyProperty.Register(
            nameof(ToolbarBackground),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnToolbarPropertyChanged, FreezableHelper.CoercerPour(() => ToolbarBackgroundProperty)));

    /// <summary>
    /// Fond de chaque bouton de la barre. null (défaut) = transparent
    /// (boutons plats, comme dans Word).
    /// </summary>
    public static readonly DependencyProperty ToolbarButtonBackgroundProperty =
        DependencyProperty.Register(
            nameof(ToolbarButtonBackground),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnToolbarPropertyChanged, FreezableHelper.CoercerPour(() => ToolbarButtonBackgroundProperty)));

    /// <summary>
    /// Fond d'un bouton de la barre au survol. null (défaut) = noir à
    /// 8 % (visible sur fond clair comme sur fond sombre).
    /// </summary>
    public static readonly DependencyProperty ToolbarButtonHoverBackgroundProperty =
        DependencyProperty.Register(
            nameof(ToolbarButtonHoverBackground),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnToolbarPropertyChanged, FreezableHelper.CoercerPour(() => ToolbarButtonHoverBackgroundProperty)));

    /// <summary>
    /// Fond d'un bouton de la barre quand on appuie dessus. null
    /// (défaut) = noir à 16 %.
    /// </summary>
    public static readonly DependencyProperty ToolbarButtonPressedBackgroundProperty =
        DependencyProperty.Register(
            nameof(ToolbarButtonPressedBackground),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnToolbarPropertyChanged, FreezableHelper.CoercerPour(() => ToolbarButtonPressedBackgroundProperty)));

    /// <summary>
    /// Fond d'un bouton de la barre quand il est actif (ex. fond violet). : gras
    /// activé sur la sélection). null (défaut) = bleu pâle #FFC7E8F3.
    /// </summary>
    public static readonly DependencyProperty ToolbarButtonActiveBackgroundProperty =
        DependencyProperty.Register(
            nameof(ToolbarButtonActiveBackground),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnToolbarPropertyChanged, FreezableHelper.CoercerPour(() => ToolbarButtonActiveBackgroundProperty)));

    /// <summary>
    /// Couleur des icônes et du texte des boutons de la barre. null
    /// (défaut) = hérite du Foreground du contrôle.
    /// </summary>
    public static readonly DependencyProperty ToolbarButtonForegroundProperty =
        DependencyProperty.Register(
            nameof(ToolbarButtonForeground),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnToolbarPropertyChanged, FreezableHelper.CoercerPour(() => ToolbarButtonForegroundProperty)));

    /// <summary>
    /// Coins arrondis des boutons de la barre. Défaut : 4.
    /// </summary>
    public static readonly DependencyProperty ToolbarButtonCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ToolbarButtonCornerRadius),
            typeof(CornerRadius),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(new CornerRadius(4), null, CoerceCornerRadius));

    /// <summary>
    /// Affiche la barre de statut en bas du controle (nombre de mots
    /// et de caracteres, comme dans Word). Les compteurs restent
    /// lisibles par les proprietes WordCount / CharacterCount, meme
    /// quand la barre est cachee. Vrai par defaut.
    /// Visible dans tous les modes (barre d'outils affichee ou
    /// non, apercu Markdown, edition de bloc) : seul
    /// ShowStatusBar = faux la cache.
    /// </summary>
    public static readonly DependencyProperty ShowStatusBarProperty =
        DependencyProperty.Register(
            nameof(ShowStatusBar),
            typeof(bool),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(true, OnShowStatusBarChanged));

    /// <summary>
    /// Fond de la liste deroulante de la police et de la taille
    /// (barre d'outils). null (defaut) = fond systeme de la liste.
    /// </summary>
    public static readonly DependencyProperty ToolbarDropDownBackgroundProperty =
        DependencyProperty.Register(
            nameof(ToolbarDropDownBackground),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnToolbarPropertyChanged, FreezableHelper.CoercerPour(() => ToolbarDropDownBackgroundProperty)));

    /// <summary>
    /// Couleur du texte de la liste deroulante de la police et de la
    /// taille (barre d'outils). null (defaut) = couleur systeme.
    /// </summary>
    public static readonly DependencyProperty ToolbarDropDownForegroundProperty =
        DependencyProperty.Register(
            nameof(ToolbarDropDownForeground),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnToolbarPropertyChanged, FreezableHelper.CoercerPour(() => ToolbarDropDownForegroundProperty)));

    /// <summary>
    /// Couleur de la bordure de la liste deroulante de la police et
    /// de la taille (barre d'outils). null (defaut) = bordure systeme.
    /// (Pose aussi la bordure du champ ferme de la liste.)
    /// </summary>
    public static readonly DependencyProperty ToolbarDropDownBorderBrushProperty =
        DependencyProperty.Register(
            nameof(ToolbarDropDownBorderBrush),
            typeof(Brush),
            typeof(RichTextBoxCustom),
            new PropertyMetadata(null, OnToolbarPropertyChanged, FreezableHelper.CoercerPour(() => ToolbarDropDownBorderBrushProperty)));

    #endregion

    #region Propriétés

    /// <summary>Texte brut du contrôle (ou source Markdown quand MarkdownPreview est vrai).</summary>
    [Category("Données")]
    [Description("Texte brut du contrôle (ou source Markdown quand MarkdownPreview est vrai).")]
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value ?? string.Empty);
    }

    /// <summary>Document mis en forme (FlowDocument du RichTextBox interne).</summary>
    [Category("Données")]
    [Description("Document mis en forme (FlowDocument du RichTextBox interne).")]
    public FlowDocument? Document
    {
        get => (FlowDocument?)GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }

    /// <summary>Vue stylée du document en balises courtes (nouveau v60) : poser remplace le document (une unité Undo), lire rend la forme canonique du document courant.</summary>
    [Category("Données")]
    [Description("Vue stylée du document en balises courtes (nouveau v60) : poser remplace le document (une unité Undo), lire rend la forme canonique du document courant.")]
    public string StyledText
    {
        get
        {
            string canonique = LireStyledTextCanonique();
            // Aligner la valeur DP (lecture GetValue, Binding
            // attaché après coup) sur la forme canonique, sans
            // détruire un Binding (SetCurrentValue).
            AlignerValeurStyledText(canonique);
            return canonique;
        }
        set
        {
            string valeur = value ?? string.Empty;
            // Push 235 (STY-08, contournement DP) : reposer
            // la valeur déjà portée par la DP ne lève aucun
            // callback (le moteur DP ne notifie pas une
            // valeur égale) — or la DP est alignée sur la
            // forme canonique après chaque pose et chaque
            // lecture, donc la repose get→set de la
            // canonique contournait AppliquerStyledTextInterne
            // et son court-circuit durci (un document tableau
            // gardait son tableau sous sa dégradation D2).
            // La pose explicite laisse le court-circuit
            // interne décider : remplacement si les modèles
            // diffèrent, aucun remplacement s'ils sont
            // vraiment égaux. Une valeur différente passe
            // par SetValue : un seul callback, une seule
            // application. Sous _isSyncing, le garde du
            // callback s'applique : aucune réentrance.
            // Avant le template, AppliquerStyledText suit
            // le même chemin
            // d'attente que le callback. Limite nommée : une
            // poussée Binding égale à la DP reste sans
            // callback (parité du moteur DP).
            if (!_isSyncing && string.Equals(valeur,
                    GetValue(StyledTextProperty) as string,
                    StringComparison.Ordinal))
            {
                AppliquerStyledText(valeur);
                return;
            }
            SetValue(StyledTextProperty, valeur);
        }
    }

    /// <summary>Vue Markdown standard du document (nouveau v60) : poser remplace le document (une unité Undo), lire rend la forme canonique du document courant (la source courante en mode aperçu Markdown).</summary>
    [Category("Données")]
    [Description("Vue Markdown standard du document (nouveau v60) : poser remplace le document (une unité Undo), lire rend la forme canonique du document courant (la source courante en mode aperçu Markdown).")]
    public string MarkdownText
    {
        get
        {
            string canonique = LireMarkdownTextCanonique();
            AlignerValeurMarkdownText(canonique);
            return canonique;
        }
        set
        {
            string valeur = value ?? string.Empty;
            // Push 235 (STY-08, contournement DP) : reposer
            // la valeur déjà portée par la DP ne lève aucun
            // callback (le moteur DP ne notifie pas une
            // valeur égale) — or la DP est alignée sur la
            // forme canonique après chaque pose et chaque
            // lecture, donc la repose get→set de la
            // canonique dégradée contournait
            // AppliquerMarkdownTextInterne et son
            // court-circuit durci : le Run code de la
            // première pose survivait (journal 269). La pose
            // explicite laisse le court-circuit interne
            // décider : remplacement si les modèles
            // diffèrent, aucun remplacement s'ils sont
            // vraiment égaux. Une valeur différente passe
            // par SetValue : un seul callback, une seule
            // application. Sous _isSyncing, le garde du
            // callback s'applique : aucune réentrance.
            // Avant le template, AppliquerMarkdownText suit
            // le même chemin
            // d'attente que le callback. Limite nommée : une
            // poussée Binding égale à la DP reste sans
            // callback (parité du moteur DP).
            if (!_isSyncing && string.Equals(valeur,
                    GetValue(MarkdownTextProperty) as string,
                    StringComparison.Ordinal))
            {
                AppliquerMarkdownText(valeur);
                return;
            }
            SetValue(MarkdownTextProperty, valeur);
        }
    }

    /// <summary>Affiche la barre d'outils de mise en forme au-dessus du texte.</summary>
    [Category("Comportement")]
    [Description("Affiche la barre d'outils de mise en forme au-dessus du texte.")]
    public bool ShowToolbar
    {
        get => (bool)GetValue(ShowToolbarProperty);
        set => SetValue(ShowToolbarProperty, value);
    }

    /// <summary>Mode lecture Markdown (comme Obsidian) : le texte s'affiche mis en forme au lieu de la zone d'édition.</summary>
    [Category("Comportement")]
    [Description("Mode lecture Markdown (comme Obsidian) : le texte s'affiche mis en forme au lieu de la zone d'édition.")]
    public bool MarkdownPreview
    {
        get => (bool)GetValue(MarkdownPreviewProperty);
        set => SetValue(MarkdownPreviewProperty, value);
    }

    /// <summary>Édition de bloc dans l'aperçu Markdown : vrai (défaut) = un clic (ou Entrée / F2) sur un bloc rendu révèle sa source pour l'éditer sur place, comme depuis la v54, et un clic dans le vide sous le document commence un nouveau bloc.</summary>
    [Category("Comportement")]
    [Description("Édition de bloc dans l'aperçu Markdown (nouveau v57) : vrai (défaut) = un clic (ou Entrée / F2) sur un bloc rendu révèle sa source pour l'éditer sur place, comme depuis la v54, et un clic dans le vide sous le document commence un nouveau bloc.")]
    public bool MarkdownBlockEditingEnabled
    {
        get => (bool)GetValue(MarkdownBlockEditingEnabledProperty);
        set => SetValue(MarkdownBlockEditingEnabledProperty, value);
    }

    /// <summary>Zoom de la zone d'édition (éditeur + aperçu).</summary>
    [Category("Comportement")]
    [Description("Zoom de la zone d'édition (éditeur + aperçu).")]
    public double Zoom
    {
        get => (double)GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, value);
    }

    /// <summary>Texte recherché par FindNext / FindPrevious (recherche insensible à la casse, avec retour au début en fin de document).</summary>
    [Category("Comportement")]
    [Description("Texte recherché par FindNext / FindPrevious (recherche insensible à la casse, avec retour au début en fin de document).")]
    public string SearchText
    {
        get => (string)GetValue(SearchTextProperty);
        set => SetValue(SearchTextProperty, value ?? string.Empty);
    }

    /// <summary>Nombre de mots du texte (lecture seule, recalculé à chaque frappe, en direct aussi pendant l'édition d'un bloc de l'aperçu).</summary>
    [Category("Comportement")]
    [Description("Nombre de mots du texte (lecture seule, recalculé à chaque frappe, en direct aussi pendant l'édition d'un bloc de l'aperçu).")]
    public int WordCount
    {
        get => (int)GetValue(WordCountProperty);
        private set => SetValue(WordCountPropertyKey, value);
    }

    /// <summary>Nombre de caractères du texte (lecture seule, recalculé à chaque frappe, en direct aussi pendant l'édition d'un bloc de l'aperçu).</summary>
    [Category("Comportement")]
    [Description("Nombre de caractères du texte (lecture seule, recalculé à chaque frappe, en direct aussi pendant l'édition d'un bloc de l'aperçu).")]
    public int CharacterCount
    {
        get => (int)GetValue(CharacterCountProperty);
        private set => SetValue(CharacterCountPropertyKey, value);
    }

    /// <summary>Lecture seule (le texte ne s'édite plus, la sélection reste possible).</summary>
    [Category("Comportement")]
    [Description("Lecture seule (le texte ne s'édite plus, la sélection reste possible).")]
    public bool IsReadOnly
    {
        get => (bool)GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    /// <summary>Correcteur orthographique du RichTextBox interne (soulignés rouges).</summary>
    [Category("Comportement")]
    [Description("Correcteur orthographique du RichTextBox interne (soulignés rouges).")]
    public bool SpellCheckEnabled
    {
        get => (bool)GetValue(SpellCheckEnabledProperty);
        set => SetValue(SpellCheckEnabledProperty, value);
    }

    /// <summary>
    /// Autorise le collage/dépôt XAML (faux par défaut : le XAML
    /// collé instancierait des types arbitraires, voir
    /// AllowXamlPasteProperty).
    /// </summary>
    [Category("Comportement")]
    [Description("Autorise le collage/dépôt XAML (faux par défaut : le XAML collé instancierait des types arbitraires, voir AllowXamlPasteProperty).")]
    public bool AllowXamlPaste
    {
        get => (bool)GetValue(AllowXamlPasteProperty);
        set => SetValue(AllowXamlPasteProperty, value);
    }

    /// <summary>Plafond du texte inséré par un collage/dépôt, en caractères (voir MaxPasteTextCharsProperty).</summary>
    [Category("Comportement")]
    [Description("Plafond du texte inséré par un collage ou un dépôt, en caractères mesurés par TextRange.Text (défaut 10 000 000, coercé dans [0, 10 000 000] : resserrable, jamais relevable). Au-delà, le collage est refusé en entier (PasteRefused GlobalLimit).")]
    public int MaxPasteTextChars
    {
        get => (int)GetValue(MaxPasteTextCharsProperty);
        set => SetValue(MaxPasteTextCharsProperty, value);
    }

    /// <summary>Langue des textes du contrôle (infobulles de la barre d'outils, barre de statut, correcteur orthographique) : une étiquette BCP 47 ("fr-FR", "en-US", "de-DE", "es-ES"...).</summary>
    [Category("Comportement")]
    [Description("Langue des textes du contrôle (infobulles de la barre d'outils, barre de statut, correcteur orthographique) : une étiquette BCP 47 (\"fr-FR\", \"en-US\", \"de-DE\", \"es-ES\"...).")]
    public string UiLanguage
    {
        get => (string)GetValue(UiLanguageProperty);
        set => SetValue(UiLanguageProperty, value);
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
    public Brush FocusedBorderBrush
    {
        get => (Brush)GetValue(FocusedBorderBrushProperty);
        set => SetValue(FocusedBorderBrushProperty, value);
    }

    /// <summary>Texte d'aide affiché quand le document est vide (ex. « Écris ici… »).</summary>
    [Category("Texte")]
    [Description("Texte d'aide affiché quand le document est vide (ex. « Écris ici… »).")]
    public string Watermark
    {
        get => (string)GetValue(WatermarkProperty);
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

    /// <summary>Couleur de la pastille de la scrollbar.</summary>
    [Category("Apparence")]
    [Description("Couleur de la pastille de la scrollbar.")]
    public Brush ScrollBarThumbBrush
    {
        get => (Brush)GetValue(ScrollBarThumbBrushProperty);
        set => SetValue(ScrollBarThumbBrushProperty, value);
    }

    /// <summary>Couleur de la piste de la scrollbar.</summary>
    [Category("Apparence")]
    [Description("Couleur de la piste de la scrollbar.")]
    public Brush ScrollBarTrackBrush
    {
        get => (Brush)GetValue(ScrollBarTrackBrushProperty);
        set => SetValue(ScrollBarTrackBrushProperty, value);
    }

    /// <summary>Couleur de la pastille de la scrollbar au survol.</summary>
    [Category("Apparence")]
    [Description("Couleur de la pastille de la scrollbar au survol.")]
    public Brush ScrollBarHoverBrush
    {
        get => (Brush)GetValue(ScrollBarHoverBrushProperty);
        set => SetValue(ScrollBarHoverBrushProperty, value);
    }

    /// <summary>Couleur de la pastille de la scrollbar pendant le drag.</summary>
    [Category("Apparence")]
    [Description("Couleur de la pastille de la scrollbar pendant le drag.")]
    public Brush ScrollBarPressedBrush
    {
        get => (Brush)GetValue(ScrollBarPressedBrushProperty);
        set => SetValue(ScrollBarPressedBrushProperty, value);
    }

    /// <summary>Largeur de la scrollbar, en px.</summary>
    [Category("Apparence")]
    [Description("Largeur de la scrollbar, en px.")]
    public double ScrollBarWidth
    {
        get => (double)GetValue(ScrollBarWidthProperty);
        set => SetValue(ScrollBarWidthProperty, value);
    }

    /// <summary>Coins arrondis de la pastille de la scrollbar.</summary>
    [Category("Apparence")]
    [Description("Coins arrondis de la pastille de la scrollbar.")]
    public CornerRadius ScrollBarCornerRadius
    {
        get => (CornerRadius)GetValue(ScrollBarCornerRadiusProperty);
        set => SetValue(ScrollBarCornerRadiusProperty, value);
    }

    /// <summary>Opacité de la scrollbar (0 = invisible, 1 = opaque).</summary>
    [Category("Apparence")]
    [Description("Opacité de la scrollbar (0 = invisible, 1 = opaque).")]
    public double ScrollBarOpacity
    {
        get => (double)GetValue(ScrollBarOpacityProperty);
        set => SetValue(ScrollBarOpacityProperty, value);
    }

    /// <summary>Affiche des flèches aux deux bouts de la scrollbar.</summary>
    [Category("Apparence")]
    [Description("Affiche des flèches aux deux bouts de la scrollbar.")]
    public bool ShowArrowButtons
    {
        get => (bool)GetValue(ShowArrowButtonsProperty);
        set => SetValue(ShowArrowButtonsProperty, value);
    }

    /// <summary>Coins arrondis de la piste de la scrollbar.</summary>
    [Category("Apparence")]
    [Description("Coins arrondis de la piste de la scrollbar.")]
    public CornerRadius ScrollBarTrackCornerRadius
    {
        get => (CornerRadius)GetValue(ScrollBarTrackCornerRadiusProperty);
        set => SetValue(ScrollBarTrackCornerRadiusProperty, value);
    }

    /// <summary>Fond des flèches de la scrollbar.</summary>
    [Category("Apparence")]
    [Description("Fond des flèches de la scrollbar.")]
    public Brush ScrollBarArrowBackground
    {
        get => (Brush)GetValue(ScrollBarArrowBackgroundProperty);
        set => SetValue(ScrollBarArrowBackgroundProperty, value);
    }

    /// <summary>Fond des flèches de la scrollbar au survol.</summary>
    [Category("Apparence")]
    [Description("Fond des flèches de la scrollbar au survol.")]
    public Brush ScrollBarArrowHoverBackground
    {
        get => (Brush)GetValue(ScrollBarArrowHoverBackgroundProperty);
        set => SetValue(ScrollBarArrowHoverBackgroundProperty, value);
    }

    /// <summary>Couleur des triangles des flèches de la scrollbar.</summary>
    [Category("Apparence")]
    [Description("Couleur des triangles des flèches de la scrollbar.")]
    public Brush ScrollBarArrowForeground
    {
        get => (Brush)GetValue(ScrollBarArrowForegroundProperty);
        set => SetValue(ScrollBarArrowForegroundProperty, value);
    }

    /// <summary>L'arbitrage molette maison est-il actif (éditeur, aperçu, listes de la barre d'outils) ? Vrai par défaut ; faux = défilement natif WPF du texte, sans relais maison aux bouts.</summary>
    [Category("Comportement")]
    [Description("L'arbitrage molette maison est-il actif (éditeur, aperçu, listes de la barre d'outils) ? Vrai par défaut (nouveau v59) ; faux = défilement natif WPF du texte, sans relais maison aux bouts.")]
    public bool WheelScrollEnabled
    {
        get => (bool)GetValue(WheelScrollEnabledProperty);
        set => SetValue(WheelScrollEnabledProperty, value);
    }

    /// <summary>
    /// Texte de la pastille de badge (ex. « 3 »). : "3"). null par défaut
    /// (pas de pastille) ; chaîne vide = pastille sans texte (point).
    /// </summary>
    [Category("Badge")]
    [Description("Texte de la pastille de badge (ex. « 3 »).")]
    public string? BadgeText
    {
        get => (string?)GetValue(BadgeTextProperty);
        set => SetValue(BadgeTextProperty, value);
    }

    /// <summary>Coin où se pose la pastille. Défaut : TopRight.</summary>
    [Category("Badge")]
    [Description("Coin où se pose la pastille.")]
    public BadgePosition BadgePosition
    {
        get => (BadgePosition)GetValue(BadgePositionProperty);
        set => SetValue(BadgePositionProperty, value);
    }

    /// <summary>Fond de la pastille. null par défaut = rouge vif #FFE53935.</summary>
    [Category("Badge")]
    [Description("Fond de la pastille.")]
    public Brush? BadgeBackground
    {
        get => (Brush?)GetValue(BadgeBackgroundProperty);
        set => SetValue(BadgeBackgroundProperty, value);
    }

    /// <summary>Couleur du texte de la pastille. null par défaut = blanc.</summary>
    [Category("Badge")]
    [Description("Couleur du texte de la pastille.")]
    public Brush? BadgeForeground
    {
        get => (Brush?)GetValue(BadgeForegroundProperty);
        set => SetValue(BadgeForegroundProperty, value);
    }

    /// <summary>Couleur de la bordure de la pastille. null par défaut = blanc.</summary>
    [Category("Badge")]
    [Description("Couleur de la bordure de la pastille.")]
    public Brush? BadgeBorderBrush
    {
        get => (Brush?)GetValue(BadgeBorderBrushProperty);
        set => SetValue(BadgeBorderBrushProperty, value);
    }

    /// <summary>Épaisseur de la bordure de la pastille. Défaut : 2.</summary>
    [Category("Badge")]
    [Description("Épaisseur de la bordure de la pastille.")]
    public Thickness BadgeBorderThickness
    {
        get => (Thickness)GetValue(BadgeBorderThicknessProperty);
        set => SetValue(BadgeBorderThicknessProperty, value);
    }

    /// <summary>Fond de la barre d'outils.</summary>
    [Category("Apparence")]
    [Description("Fond de la barre d'outils.")]
    public Brush? ToolbarBackground
    {
        get => (Brush?)GetValue(ToolbarBackgroundProperty);
        set => SetValue(ToolbarBackgroundProperty, value);
    }

    /// <summary>Fond de chaque bouton de la barre.</summary>
    [Category("Apparence")]
    [Description("Fond de chaque bouton de la barre.")]
    public Brush? ToolbarButtonBackground
    {
        get => (Brush?)GetValue(ToolbarButtonBackgroundProperty);
        set => SetValue(ToolbarButtonBackgroundProperty, value);
    }

    /// <summary>Fond d'un bouton de la barre au survol.</summary>
    [Category("Apparence")]
    [Description("Fond d'un bouton de la barre au survol.")]
    public Brush? ToolbarButtonHoverBackground
    {
        get => (Brush?)GetValue(ToolbarButtonHoverBackgroundProperty);
        set => SetValue(ToolbarButtonHoverBackgroundProperty, value);
    }

    /// <summary>Fond d'un bouton de la barre quand on appuie dessus.</summary>
    [Category("Apparence")]
    [Description("Fond d'un bouton de la barre quand on appuie dessus.")]
    public Brush? ToolbarButtonPressedBackground
    {
        get => (Brush?)GetValue(ToolbarButtonPressedBackgroundProperty);
        set => SetValue(ToolbarButtonPressedBackgroundProperty, value);
    }

    /// <summary>Fond d'un bouton de la barre quand il est actif (ex. fond violet).</summary>
    [Category("Apparence")]
    [Description("Fond d'un bouton de la barre quand il est actif (ex. fond violet).")]
    public Brush? ToolbarButtonActiveBackground
    {
        get => (Brush?)GetValue(ToolbarButtonActiveBackgroundProperty);
        set => SetValue(ToolbarButtonActiveBackgroundProperty, value);
    }

    /// <summary>Couleur des icônes et du texte des boutons de la barre.</summary>
    [Category("Apparence")]
    [Description("Couleur des icônes et du texte des boutons de la barre.")]
    public Brush? ToolbarButtonForeground
    {
        get => (Brush?)GetValue(ToolbarButtonForegroundProperty);
        set => SetValue(ToolbarButtonForegroundProperty, value);
    }

    /// <summary>Coins arrondis des boutons de la barre.</summary>
    [Category("Apparence")]
    [Description("Coins arrondis des boutons de la barre.")]
    public CornerRadius ToolbarButtonCornerRadius
    {
        get => (CornerRadius)GetValue(ToolbarButtonCornerRadiusProperty);
        set => SetValue(ToolbarButtonCornerRadiusProperty, value);
    }

    /// <summary>
    /// Affiche la barre de statut en bas du controle (WordCount /
    /// CharacterCount, comme dans Word). Vrai par defaut.
    /// </summary>
    [Category("Comportement")]
    [Description("Affiche la barre de statut en bas du controle (WordCount / CharacterCount, comme dans Word).")]
    public bool ShowStatusBar
    {
        get => (bool)GetValue(ShowStatusBarProperty);
        set => SetValue(ShowStatusBarProperty, value);
    }

    /// <summary>Fond de la liste deroulante police/taille. null (defaut) = fond systeme.</summary>
    [Category("Apparence")]
    [Description("Fond de la liste deroulante police/taille.")]
    public Brush? ToolbarDropDownBackground
    {
        get => (Brush?)GetValue(ToolbarDropDownBackgroundProperty);
        set => SetValue(ToolbarDropDownBackgroundProperty, value);
    }

    /// <summary>Couleur du texte de la liste deroulante police/taille. null (defaut) = couleur systeme.</summary>
    [Category("Apparence")]
    [Description("Couleur du texte de la liste deroulante police/taille.")]
    public Brush? ToolbarDropDownForeground
    {
        get => (Brush?)GetValue(ToolbarDropDownForegroundProperty);
        set => SetValue(ToolbarDropDownForegroundProperty, value);
    }

    /// <summary>Couleur de la bordure de la liste deroulante police/taille. null (defaut) = bordure systeme.</summary>
    [Category("Apparence")]
    [Description("Couleur de la bordure de la liste deroulante police/taille.")]
    public Brush? ToolbarDropDownBorderBrush
    {
        get => (Brush?)GetValue(ToolbarDropDownBorderBrushProperty);
        set => SetValue(ToolbarDropDownBorderBrushProperty, value);
    }

    /// <summary>
    /// Sélection courante de la zone visible (lecture seule) :
    /// l'aperçu rendu en mode Markdown, sinon l'éditeur — même
    /// boîte que la recherche et le peer UIA (audit C,
    /// 2026-12-05 : avant, Selection exposait toujours
    /// l'éditeur caché en aperçu, donc FindNext sélectionnait
    /// dans l'aperçu pendant que Selection.Text lisait "").
    /// En aperçu, la sélection est en lecture seule (le
    /// TextSelection.Text en écriture y lève, comme le
    /// RichTextBox de base en IsReadOnly).
    /// </summary>
    public TextSelection? Selection => BoiteRecherche()?.Selection;

    /// <summary>Position du curseur de la zone visible (lecture seule, même boîte que Selection).</summary>
    public TextPointer? CaretPosition => BoiteRecherche()?.CaretPosition;

    /// <summary>
    /// Texte de la sélection courante de la zone visible
    /// (aperçu rendu en mode Markdown, sinon éditeur — même
    /// boîte que Selection). "" quand rien n'est sélectionné
    /// ou que le contrôle n'est pas encore chargé. Jamais
    /// null. Lecture seulement : pour réagir, écouter
    /// SelectionChanged puis lire cette propriété. En aperçu,
    /// c'est le texte RENDU sélectionné (ce que l'utilisateur
    /// voit et ce que Ctrl+C copierait), pas le morceau de
    /// source Markdown correspondant. Pendant l'édition d'un
    /// bloc, la sélection du champ d'édition du bloc n'y est
    /// pas reflétée (l'aperçu reste la boîte visible).
    /// Propriété CLR (pas une DependencyProperty) : la
    /// sélection change à chaque déplacement du curseur.
    /// Lire SelectedText alloue une chaîne de la taille de la
    /// sélection : le lire au besoin, pas à chaque
    /// SelectionChanged sur une sélection géante. Appelable
    /// depuis n'importe quel thread (renvoi synchrone TPL-10 ;
    /// Dispatcher en arrêt = "").
    /// </summary>
    public string SelectedText
        => RenvoiUI.Executer(this,
            () => BoiteRecherche()?.Selection?.Text ?? string.Empty,
            string.Empty, "RichTextBoxCustom.SelectedText");

    /// <summary>
    /// Vrai si la zone visible (même boîte que SelectedText)
    /// a une sélection non vide. Faux quand le contrôle n'est
    /// pas encore chargé. Appelable depuis n'importe quel
    /// thread (TPL-10).
    /// </summary>
    public bool HasSelection
        => RenvoiUI.Executer(this,
            () => BoiteRecherche()?.Selection is { IsEmpty: false },
            false, "RichTextBoxCustom.HasSelection");

    /// <summary>
    /// État gras de la sélection de la zone visible (même
    /// boîte que SelectedText) : true = tout est gras,
    /// false = rien n'est gras (ou contrôle pas encore
    /// chargé), null = mixte. Sert à cocher un bouton de
    /// barre d'outils externe (voir ToggleBold). Appelable
    /// depuis n'importe quel thread (TPL-10).
    /// </summary>
    public bool? SelectionIsBold
        => RenvoiUI.Executer<bool?>(this, () =>
        {
            TextSelection? sel = BoiteRecherche()?.Selection;
            if (sel == null) return false;
            object valeur = sel.GetPropertyValue(TextElement.FontWeightProperty);
            if (valeur is FontWeight poids) return poids == FontWeights.Bold;
            return null; // UnsetValue : mixte
        }, false, "RichTextBoxCustom.SelectionIsBold");

    /// <summary>
    /// État italique de la sélection de la zone visible :
    /// true = tout est en italique (Italic ou Oblique),
    /// false = rien (ou pas encore chargé), null = mixte.
    /// Voir ToggleItalic. Appelable depuis n'importe quel
    /// thread (TPL-10).
    /// </summary>
    public bool? SelectionIsItalic
        => RenvoiUI.Executer<bool?>(this, () =>
        {
            TextSelection? sel = BoiteRecherche()?.Selection;
            if (sel == null) return false;
            object valeur = sel.GetPropertyValue(TextElement.FontStyleProperty);
            if (valeur is FontStyle style)
                return style == FontStyles.Italic || style == FontStyles.Oblique;
            return null; // UnsetValue : mixte
        }, false, "RichTextBoxCustom.SelectionIsItalic");

    /// <summary>
    /// État souligné de la sélection de la zone visible :
    /// true = tout est souligné, false = rien (ou pas encore
    /// chargé), null = mixte. Voir ToggleUnderline.
    /// Appelable depuis n'importe quel thread (TPL-10).
    /// </summary>
    public bool? SelectionIsUnderline
        => RenvoiUI.Executer<bool?>(this,
            () => EtatDecorationSelection(TextDecorationLocation.Underline),
            false, "RichTextBoxCustom.SelectionIsUnderline");

    /// <summary>
    /// État barré de la sélection de la zone visible :
    /// true = tout est barré, false = rien (ou pas encore
    /// chargé), null = mixte. Voir ToggleStrikethrough.
    /// Appelable depuis n'importe quel thread (TPL-10).
    /// </summary>
    public bool? SelectionIsStrikethrough
        => RenvoiUI.Executer<bool?>(this,
            () => EtatDecorationSelection(TextDecorationLocation.Strikethrough),
            false, "RichTextBoxCustom.SelectionIsStrikethrough");

    // État d'une décoration (souligné/barré) sur la sélection
    // de la zone visible : vrai si TOUS les segments texte la
    // portent, faux si aucun, null si mixte ; pas de boîte ->
    // false. Même lecture que la barre interne
    // (DecorationPresente).
    // Journal 289 (FMT-18) : l'ancienne lecture reposait sur
    // GetPropertyValue de la sélection entière, qui rend
    // UnsetValue dès que les COLLECTIONS diffèrent entre
    // segments — or une moitié soulignée+barrée et l'autre
    // soulignée seule portent le souligné partout avec des
    // collections différentes ([barré, souligné] vs
    // [souligné]) : la lecture répondait « mixte » (null)
    // après une uniformisation pourtant réussie. La présence
    // se juge donc segment par segment, comme la bascule
    // (BasculerSoulignement) l'applique.
    private bool? EtatDecorationSelection(TextDecorationLocation emplacement)
    {
        TextSelection? sel = BoiteRecherche()?.Selection;
        if (sel == null) return false;
        return EtatDecorationPlage(sel, emplacement);
    }

    private static bool? EtatDecorationPlage(
        TextRange plage, TextDecorationLocation emplacement)
    {
        if (plage.IsEmpty)
        {
            // Curseur seul : la mise en forme de frappe armée
            // au curseur (ou héritée) fait foi.
            object valeur = plage.GetPropertyValue(
                Inline.TextDecorationsProperty);
            if (valeur is TextDecorationCollection decosCurseur)
            {
                foreach (TextDecoration deco in decosCurseur)
                    if (deco.Location == emplacement) return true;
                return false;
            }
            return valeur == null ? false : null;
        }
        bool vu = false;
        bool tous = true;
        bool aucun = true;
        TextPointer pointeur = plage.Start;
        const int PlafondPas = 100_000;
        for (int pas = 0; pas < PlafondPas && pointeur.CompareTo(plage.End) < 0; pas++)
        {
            TextPointerContext contexte =
                pointeur.GetPointerContext(LogicalDirection.Forward);
            TextPointer? suivant =
                pointeur.GetNextContextPosition(LogicalDirection.Forward);
            if (suivant == null) break;
            if (contexte == TextPointerContext.Text)
            {
                TextPointer finSegment =
                    suivant.CompareTo(plage.End) > 0 ? plage.End : suivant;
                var segment = new TextRange(pointeur, finSegment);
                bool ont = false;
                if (segment.GetPropertyValue(Inline.TextDecorationsProperty)
                        is TextDecorationCollection decos)
                {
                    foreach (TextDecoration deco in decos)
                        if (deco.Location == emplacement) ont = true;
                }
                vu = true;
                if (ont) aucun = false;
                else tous = false;
            }
            pointeur = suivant;
        }
        if (!vu)
        {
            // Aucun segment texte (bornes, éléments embarqués
            // seuls) : repli sur la valeur de la plage entière.
            object valeur = plage.GetPropertyValue(
                Inline.TextDecorationsProperty);
            if (valeur is TextDecorationCollection decosPlage)
            {
                foreach (TextDecoration deco in decosPlage)
                    if (deco.Location == emplacement) return true;
                return false;
            }
            return valeur == null ? false : null;
        }
        return tous ? true : aucun ? false : null;
    }

    #endregion

    #region Événements

    /// <summary>
    /// Levé quand le texte change : frappe ou collage dans la
    /// zone interne, confirmation d'un bloc de l'aperçu, et pose
    /// externe de Text ou de Document (code, XAML, Binding —
    /// v56 : avant, poser Text en code ne levait rien, un projet
    /// externe ne pouvait pas observer le changement). Retenu
    /// pendant un scope SilentUpdate (Common.cs) : charger un
    /// texte silencieusement ne déclenche pas les handlers.
    /// Au chargement XAML, il peut partir pendant
    /// InitializeComponent, avant que les contrôles suivants
    /// existent : garder les champs null dans le handler (RA6.1).
    /// </summary>
    public event EventHandler? TextChanged;

    /// <summary>
    /// Levé quand la sélection change (re-levé du RichTextBox
    /// interne : geste de l'utilisateur ou resynchronisation
    /// après une pose de Text / Document). Retenu pendant un
    /// scope SilentUpdate (Common.cs).
    /// </summary>
    public event EventHandler? SelectionChanged;

    /// <summary>
    /// Se déclenche quand un collage ou un dépôt est refusé EN
    /// ENTIER par un plafond de la librairie :
    /// capacité d'un champ plain descendant dépassée (combo
    /// taille, recherche, champ de bloc — e.Reason =
    /// FieldCapacity, e.AttemptedLength = longueur résultante
    /// tentée, e.Capacity = MaxLength), plafond global ou de
    /// format dépassé (GlobalLimit), format bloqué ou illisible
    /// (FormatRefused). Rien n'est inséré. Un collage assaini
    /// qui insère un repli (texte brut à la place d'un RTF
    /// refusé, par exemple) ne lève PAS cet événement : seul le
    /// refus entier le lève, exactement une fois par tentative.
    /// L'aperçu Markdown en lecture seule ne le lève pas non
    /// plus (refus de lecture seule, pas de plafond). Événement
    /// de geste : non retenu pendant un scope SilentUpdate.
    /// Remonte (Bubble) : un ancêtre peut l'observer.
    /// En XAML : PasteRefused="MonEditeur_PasteRefused".
    /// En code : monEditeur.PasteRefused += (s, e) => Avertir(e.Reason);
    /// </summary>
    public static readonly RoutedEvent PasteRefusedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(PasteRefused),
            RoutingStrategy.Bubble,
            typeof(PasteRefusedEventHandler),
            typeof(RichTextBoxCustom));

    /// <summary>PasteRefused.</summary>
    public event PasteRefusedEventHandler PasteRefused
    {
        add => AddHandler(PasteRefusedEvent, value);
        remove => RemoveHandler(PasteRefusedEvent, value);
    }

    /// <summary>
    /// Levé quand un vrai lien (Hyperlink) dont l'URL est
    /// autorisée est cliqué dans la surface du contrôle :
    /// lien Markdown de l'aperçu, lien StyledText ([link=]),
    /// ou lien d'un Document posé par l'hôte. Validation au
    /// clic : URL absolue, schéma http, https ou mailto
    /// seulement, longueur ≤ 8 192, aucun caractère de
    /// contrôle, mailto sans paramètre attach. Un texte qui
    /// ressemble à une adresse (https://… tapé en texte brut)
    /// ne déclenche jamais rien : aucune auto-détection.
    /// e.Uri donne la destination réelle, e.Text le libellé
    /// visible (borné à 8 192 caractères, e.IsTextTruncated
    /// dit s'il a été coupé). Poser e.Handled = true empêche
    /// l'ouverture du navigateur par défaut : l'application
    /// prend le relais (routeur interne, confirmation...).
    /// Sans handler, ou Handled = false, le lien s'ouvre dans
    /// le navigateur comme avant. Si un handler lève une
    /// exception, elle se propage telle quelle et le
    /// navigateur n'est pas ouvert (échec fermé) : le handler
    /// doit protéger son propre code. Événement de geste :
    /// non retenu pendant un scope SilentUpdate. Remonte
    /// (Bubble) : un ancêtre peut l'observer. Ne part pas
    /// pour un document rendu par MarkdownRenderer.Render
    /// posé dans un autre contrôle (ce chemin garde son
    /// ouverture directe). En XAML :
    /// LinkClicked="MonEditeur_LinkClicked".
    /// En code : monEditeur.LinkClicked += (s, e) => { e.Handled = true; Router(e.Uri); };
    /// </summary>
    public static readonly RoutedEvent LinkClickedEvent =
        EventManager.RegisterRoutedEvent(
            nameof(LinkClicked),
            RoutingStrategy.Bubble,
            typeof(LinkClickedEventHandler),
            typeof(RichTextBoxCustom));

    /// <summary>LinkClicked.</summary>
    public event LinkClickedEventHandler LinkClicked
    {
        add => AddHandler(LinkClickedEvent, value);
        remove => RemoveHandler(LinkClickedEvent, value);
    }

    #endregion

    #region Champs

    private Controls.RichTextBox? _innerBox;
    private Controls.RichTextBox? _previewBox;

    // Décision de dépôt (v59, Lot 2E ; audit B : présence au
    // survol, lecture complète au Drop — voir DecisionDepot).
    private Controls.Grid? _editorGrid;
    private Controls.Border? _toolbarBorder;
    private Controls.StackPanel? _toolbarPanel;
    private Controls.Button? _hamburgerBtn;
    private Controls.Primitives.Popup? _overflowPopup;
    private Controls.StackPanel? _overflowPanel;
    private Controls.TextBlock? _watermark;
    private Controls.TextBlock? _statusText;

    // Bordure du champ, pour la lueur néon (voir RefreshNeon).
    private Border? _glowBorder;

    // Pastille du badge (voir AttachBadge).
    private Border? _badge;

    // Garde anti-boucle : quand on copie Text dans le champ interne,
    // TextChanged se redéclenche — sans ce flag, ça se recopierait
    // en boucle (voir PasswordBoxCustom).
    private bool _isSyncing;
    // Profondeur d'armement de mise en forme au curseur seul
    // (journal 289, FMT-07) : ApplyPropertyValue sur une
    // sélection vide ne change aucun caractère existant, il
    // arme la mise en forme du prochain texte tapé — mais le
    // conteneur lève quand même un changement (scission /
    // attributs au curseur) que InnerBox_TextChanged
    // remontait en TextChanged fantôme avant toute frappe.
    // Pendant l'application armée, LeverTextChanged retient
    // la levée « formatage seul » (texteChange=false) ; un
    // vrai changement de texte imbriqué (texteChange=true)
    // part toujours. Les invalidations de caches, elles,
    // ont lieu dans tous les cas.
    private int _armementCurseurProfondeur;
    // Le document interne est le « texte brut » posé par
    // SyncTextToInner (1 paragraphe, 1 Run) et n'a subi aucune
    // édition ni mise en forme depuis : une pose externe qui ne
    // fait qu'ajouter à la fin peut alors étendre le Run au lieu
    // de reconstruire le document. Retombé à toute édition
    // interne et à toute pose de Document étranger.
    private bool _documentTexteBrut;
    // Le document interne appartient au contrôle (créé par
    // SyncTextToInner, par le champ natif, ou clone d'un
    // document hébergé ailleurs) plutôt qu'au consommateur
    // (instance posée via Document). TXT-07 : une pose de texte
    // différent remplace le CONTENU en place sous
    // BeginChange/EndChange (une unité Undo, historique
    // préservé, parité TextRange.Text natif) quand le document
    // est le nôtre ; un document consommateur n'est jamais muté
    // — l'instance est remplacée comme avant (parité
    // RichTextBox.Document = : historique perdu). Vrai par
    // défaut : avant toute pose, le document du champ interne
    // est celui du RichTextBox natif.
    private bool _documentInterne = true;
    // Première synchronisation du template faite (TXT-07) :
    // le texte posé en XAML/code avant l'application du
    // template (« début ») est la base initiale, pas une
    // édition — son remplacement en place ne doit pas
    // créer d'unité Undo (1000 Undo après frappe doivent
    // s'arrêter à « début », pas rendre « »). Toute pose
    // différente ultérieure est une unité Undo (contrat
    // TXT-07). Posé à la fin du premier OnApplyTemplate et
    // à toute édition interne non synchronisée.
    private bool _premiereSynchronisationFaite;

    // Cache du texte brut du champ interne : LireTexteInner
    // relisait tout le document (TextRange.Text, marche de
    // l'arbre des symboles) à chaque frappe et à chaque pose
    // externe — O(n) par frappe, O(n²) sur une rafale, et le
    // coût par symbole grimpe avec le nombre de Run (document
    // collé ou fragmenté : 4 000 Run ≈ 4 ms/frappe mesurés).
    // Invariant : quand _texteCache est non-null, il vaut
    // LireTexteDocument(_innerBox.Document) au dernier point de
    // synchronisation. Alimenté par lecture complète
    // (LireTexteInner), par les poses (SyncTextToInner,
    // AppliquerTexteDepuisDocument) et par le splice vérifié de
    // InnerBox_TextChanged (changement unique) ; invalidé (null)
    // à la réapplication du template et dès qu'un chemin de
    // mutation n'est pas couvert par le splice (repli = lecture
    // complète, toujours juste).
    private string? _texteCache;

    // Cache de la vue StyledText (v60) : forme canonique du
    // document au dernier point de synchronisation. Même
    // discipline que _texteCache, sans splice : invalidé
    // (null) à toute mutation du document (frappe, formatage,
    // poses Text/Document/StyledText, réapplication du
    // template), recalculé à la demande par
    // LireStyledTextCanonique — une lecture répétée sans
    // mutation coûte O(1), jamais de valeur périmée.
    private string? _styledCache;

    // Cache de la vue MarkdownText (v60) : même discipline
    // que _styledCache, invalidé aux mêmes points. En mode
    // aperçu Markdown, la valeur cachée est la source
    // courante (Text) ; hors aperçu, la forme canonique du
    // document.
    private string? _markdownCache;

    // Poses StyledText/MarkdownText avant l'application du
    // template (XAML, leçon v52 : le callback part avant
    // _innerBox) : gardées ici et appliquées à la fin du
    // premier OnApplyTemplate, comme la base initiale de
    // Text. _poseEnAttente retient l'ordre des poses
    // d'avant template : la dernière pose gagne (0 = Text
    // ou Document, 1 = StyledText, 2 = MarkdownText).
    private string? _styledEnAttente;
    private string? _markdownEnAttente;
    private int _poseEnAttente;

    // Carte des bords du splice : positions symboles et deltas
    // caractères (chars - 1) des bords non-texte du document
    // interne, avec sommes préfixes. Elle donne
    // debutChars/supprimesChars en O(log n) au lieu des marches
    // O(n) par frappe (CompterCharsRestants supprimée) ;
    // reconstruite à chaque lecture complète, mise à jour
    // incrémentalement par chaque splice vérifié, invalidée avec
    // _texteCache. _spliceAutorise tombe dès que la marche
    // rencontre un élément dont GetTextInternal produit des
    // caractères hors Paragraph-end/LineBreak (listes, tableaux,
    // éléments embarqués...) : repli lecture complète. L'ancre
    // (fin du dernier splice) rend la résolution du pointeur de
    // début quasi O(1) en frappe séquentielle.
    private List<(int Symbole, int Delta)>? _carteBords;
    private List<int> _carteBordsPrefixe = new();
    private int _totalSymbolesCache;
    private bool _spliceAutorise;
    private TextPointer? _ancreSplice;
    private int _ancreSpliceSymboles;
    private FlowDocument? _ancreSpliceDoc;

    // --- Barre d'outils ---
    private bool _barreBranchee; // parties de la barre du template courant câblées
    private bool _dejaCharge; // premier Loaded passé : distingue premier affichage et rechargement (voir PreparerBarrePourGrosDocument)
    private bool _popupsBarreCreees; // popups de la barre construites (une fois ; elles survivent aux réapplications du template)
    private bool _majBarre; // garde : RefreshBarreOutils ne doit pas redéclencher les handlers des combos
    private bool _syncPicker; // garde : ne pas appliquer la couleur quand on synchronise le picker en code
    private readonly List<FrameworkElement> _barreItems = new();
    // Ordre déclaré du panneau à l'application du template
    // (éléments gérés ET étrangers d'un template consommateur) :
    // le débordement réordonne les panneaux selon cet ordre au
    // lieu de ré-ajouter les éléments gérés en fin de panneau
    // (correctif 2026-12-04, L5F-05 : un élément étranger resté
    // en place se retrouvait en tête de barre).
    private readonly List<UIElement> _ordrePanneau = new();
    private readonly List<FrameworkElement> _separateurs = new();

    private Controls.ComboBox? _comboPolice;
    private Controls.ComboBox? _comboTaille;
    private Controls.Primitives.ToggleButton? _btnGras;
    private Controls.Primitives.ToggleButton? _btnItalique;
    private Controls.Primitives.ToggleButton? _btnSouligne;
    private Controls.Primitives.ToggleButton? _btnBarre;
    private Controls.Button? _btnCouleurTexte;
    private Controls.Primitives.ToggleButton? _btnSurligneur;
    // Zone chevron des boutons couleur uniques : le bouton
    // pressé est noté au PreviewMouseLeftButtonDown, la zone est
    // tranchée à la position du relâchement
    // (PreviewMouseLeftButtonUp, capture du bouton : un
    // glisser-dehors annule la zone), consommée au Click. Un
    // clic clavier ne passe pas par la souris : zone principale,
    // donc application directe.
    private bool _clicZoneChevron;
    private FrameworkElement? _boutonCouleurPresse;
    // Fenêtre surveillée pour fermer les popups de couleur au
    // clic extérieur ; null quand aucune popup de couleur n'est
    // ouverte.
    private Window? _fenetreSuiviPopups;
    private Controls.Primitives.ToggleButton? _btnAlignGauche;
    private Controls.Primitives.ToggleButton? _btnAlignCentre;
    private Controls.Primitives.ToggleButton? _btnAlignDroite;
    private Controls.Primitives.ToggleButton? _btnAlignJustifie;
    private Controls.Primitives.ToggleButton? _btnPuces;
    private Controls.Primitives.ToggleButton? _btnNumeros;
    private Controls.Button? _btnAnnuler;
    private Controls.Button? _btnRetablir;
    private Controls.Button? _btnEffacer;
    private Controls.Button? _btnRecherche;
    private Controls.Primitives.ToggleButton? _btnBasculeApercu;
    private TextBlock? _texteBasculeApercu;
    private Controls.Primitives.Popup? _popupRecherche;
    private Controls.TextBox? _champRecherche;
    private TextBlock? _texteTitreRecherche;
    private Controls.Button? _btnRechercheSuivant;
    private Controls.Button? _btnRecherchePrecedent;
    private TextBlock? _texteResultatRecherche;

    private Controls.Primitives.Popup? _popupCouleurTexte;
    private Controls.Primitives.Popup? _popupSurligneur;
    private ColorPickerCustom? _pickerCouleurTexte;
    private ColorPickerCustom? _pickerSurligneur;
    private Rectangle? _barreCouleurTexte; // petite barre sous le A (couleur courante)
    private Rectangle? _barreSurligneur;   // petite barre sous le A (surligneur courant)
    private Media.Color _derniereCouleurTexte = Media.Colors.Black;
    private Media.Color _dernierSurligneur = Media.Colors.Yellow;


    // Position (en caracteres de texte brut) du debut de la
    // derniere occurrence trouvee par FindNext / FindPrevious (-1 =
    // aucune). Sert de point de depart a la recherche suivante.
    private int _positionRecherche = -1;

    // Reconnaissance de la dernière occurrence : motif pour
    // lequel _positionRecherche vaut, et pointeurs exacts de la
    // sélection posée par SelectionnerOccurrence (document +
    // version de carte). La reconnaissance par
    // IndexDepuisPointer(selDebut) == _positionRecherche ratait
    // au runtime (chat : première occurrence sautée ;
    // FindPrevious chevauchant : même occurrence rendue) ; la
    // comparaison de pointeurs (positions symboles, insensible à
    // la gravité) et le motif mémorisé rendent la machine à
    // états indépendante du recalcul d'index et du moment du
    // reset par OnSearchTextChanged.
    private string? _motifPositionRecherche;
    private TextPointer? _debutOccurrenceRecherche;
    private TextPointer? _finOccurrenceRecherche;
    private FlowDocument? _documentOccurrenceRecherche;
    private int _versionOccurrenceRecherche = -1;

    // Cache de cartographie de recherche (optimisation
    // 2026-12-04, TXT-05) : FindNext/FindPrevious reconstruisaient
    // le texte brut complet à chaque appel (5000 FindNext =
    // 5000 balayages du document). La carte est réutilisée tant
    // que le texte ne change pas (version incrémentée à chaque
    // LeverTextChanged) et que la boîte visée est la même
    // (éditeur vs aperçu).
    private int _carteVersion;
    private Controls.RichTextBox? _carteBoite;
    private FlowDocument? _carteDocument; // instance du document cartographié
    private int _carteVersionCache = -1;
    private string _carteTexteCache = string.Empty;
    private List<SegmentTexte> _carteSegmentsCache = new();

    // Cache incrémental PointerVersIndex (mandat lents
    // 2026-12-05, TXT-05) : en rafale FindNext, résoudre
    // chaque borne depuis le début du segment coûtait
    // O(n²) pas de symboles sur un long Run. Le dernier
    // pointeur résolu sert de base quand il est dans le
    // même segment et avant l'index visé ; la clé
    // (version de carte + instance du document) couvre
    // éditions et remplacements de document.
    private TextPointer? _pointeurResolu;
    private int _indexPointeurResolu;
    private int _versionPointeurResolu = -1;
    private FlowDocument? _documentPointeurResolu;

    // ScrollViewer interne de chaque zone (editeur / apercu),
    // trouve paresseusement pour la molette.
    private ScrollViewer? _scrollEditeur;
    private ScrollViewer? _scrollApercu;

    // ScrollViewers des listes deroulantes police/taille deja
    // branches sur la molette : une seule fois chacun.
    private readonly HashSet<ScrollViewer> _moletteListesAttachee = new();

    // --- Aperçu Markdown éditable ---
    // Entrée en aperçu depuis un document riche (STY-25,
    // journal 273) : l'aperçu rend la source Markdown, or
    // Text porte alors le texte brut du document (un
    // tableau y perd ses pipes, l'aperçu ne rendait aucun
    // Table). À l'entrée, Text devient la forme canonique
    // MarkdownText du document (source de l'aperçu, le
    // document riche reste intact dans le champ interne) ;
    // à la sortie, si la source n'a pas bougé, Text
    // redevient le texte brut du document riche — vues
    // intactes, aucune unité Undo. Source modifiée en
    // aperçu (édition de bloc, pose) : les chemins
    // existants ont déjà converti le document en source,
    // la sortie garde la sémantique source (STY-06).
    private bool _apercuDepuisRiche;
    private string? _sourceApercuEntree;

    // Correspondance bloc rendu ↔ source du dernier rendu de
    // l'aperçu (remplie par RendreApercu via MarkdownParser/MarkdownRenderer).
    private List<BlocSource> _blocsApercu = new();

    // État de l'édition d'un bloc de l'aperçu : un seul bloc à la
    // fois. _editionDebut / _editionLongueur = bornes du bloc dans
    // Text au moment du rendu ; _editionSourceOriginale sert à
    // annuler (Échap) et à détecter un changement externe de Text
    // pendant l'édition ; _editionPrefixe = retours à la ligne à
    // insérer avant un nouveau bloc ajouté en fin de document.
    private bool _editionEnCours;
    // Établissement de l'ouverture : vrai seulement après un
    // cycle Dispatcher complet à priorité Background suivant la
    // focalisation différée de l'éditeur. Avant l'établissement,
    // une perte de focus clavier ne confirme pas : en session
    // complète, la réévaluation de focus WPF
    // (ReevaluateFocusCallback, priorité Input) et les
    // re-layouts du document d'aperçu pendant l'ouverture
    // déplaçaient le focus (vers l'aperçu, la racine ou null)
    // avant que l'éditeur soit stable, et l'édition rouverte se
    // confirmait toute seule avant d'être lue. Après
    // l'établissement, la sémantique habituelle s'applique
    // (NewFocus non-null confirme).
    private bool _editionEtablie;
    private Controls.TextBox? _editeurBloc;
    private int _editionDebut;
    private int _editionLongueur;
    private int _editionIndexBloc = -1;
    private string _editionSourceOriginale = string.Empty;
    private string _editionPrefixe = string.Empty;

    // Point du bouton gauche enfoncé dans l'aperçu : l'édition d'un
    // bloc part au relâchement seulement si le pointeur n'a pas
    // glissé (sinon l'utilisateur sélectionne du texte pour le
    // copier, on ne le dérange pas).
    private Point _pointSourisApercu;
    private bool _sourisApercuEnfoncee;
    // Lien pressé au bouton enfoncé pendant une édition de
    // bloc (journal 289, LNK-12) : la confirmation de
    // l'édition re-rend l'aperçu — le lien visé au Down est
    // détaché, le nouveau rendu peut décaler le lien (le
    // champ d'édition n'a pas la hauteur du paragraphe), la
    // confirmation peut partir dès le Down (perte de focus)
    // et la sélection d'aperçu peut ne plus être vide au Up.
    // Le correctif journal 288 ne dispatchait qu'au Up, sur
    // le lien retrouvé au même point du nouveau rendu et
    // seulement si l'édition était encore en cours à cet
    // instant : au journal 289, 0 levée malgré un clic OS
    // prouvé dans le lien. L'intention est donc capturée au
    // Down (Uri + libellé du lien pressé) et honorée au Up
    // sur le lien correspondant du rendu courant, une seule
    // fois, sans dépendre du point après re-rendu ni de
    // l'instant de confirmation.
    private Uri? _lienApercuPresseUri;
    private string? _lienApercuPresseTexte;

    // Bascule Source/Aperçu (demande Samuel v58) : visible
    // seulement en mode Markdown. « Mode Markdown » = l'aperçu a
    // été activé au moins une fois (_basculeMarkdownVisible passe
    // à vrai dès que MarkdownPreview devient vrai et le reste) :
    // un contrôle texte riche ordinaire (MarkdownPreview jamais
    // vrai) ne montre jamais la bascule, et un contrôle Markdown
    // revenu en vue Source garde sa bascule pour retourner à
    // l'aperçu (sinon le retour serait impossible depuis la
    // barre). En mode Markdown, la bascule est épinglée dans la
    // barre (jamais dans le menu hamburger, voir
    // RefreshDebordement).
    private bool _basculeMarkdownVisible;

    // Plage de sélection capturée à l'ouverture d'une popup de
    // couleur : les couleurs s'appliquent à cette plage pendant
    // tout le choix (curseurs, pastilles répétées), sans réduire
    // la sélection à chaque application — avant, la première
    // application réduisait la sélection au curseur et les choix
    // suivants ne recoloriaient plus le texte. La réduction
    // (pour voir le résultat sans le bleu de sélection) se fait
    // à la fermeture finale des popups de couleur.
    private TextPointer? _plageCouleurDebut;
    private TextPointer? _plageCouleurFin;
    private FlowDocument? _plageCouleurDoc;
    private bool _changementPopupCouleur; // bascule d'une popup de couleur à l'autre : pas de finalisation entre les deux
    private bool _couleurAppliqueeSession; // au moins une couleur appliquée depuis l'ouverture : la fermeture réduit alors la sélection pour voir le résultat
    private bool _groupeCouleurOuvert; // session de choix de couleur : une seule unité Undo (audit 2026-12-05, équipe 3 ; mécanisme revu au gel L5F-04 round 3)
    private FlowDocument? _groupeCouleurDoc; // document de la session : un remplacement externe réinitialise la pile Undo, l'effondrement est alors sauté
    private TextPointer? _groupePlageDebut; // plage de la session, copiée à l'ouverture (PopupCouleur_Closed annule _plageCouleur* avant FermerGroupeCouleur)
    private TextPointer? _groupePlageFin;
    private int _ticksCouleurTexte; // applications de session ayant créé une unité Undo (plage non vide), par propriété
    private int _ticksSurligneur;
    private string? _debordementCle; // signature du dernier placement de débordement
    private double _debordementLargeur = double.NaN;
    // Largeurs naturelles des éléments de barre, mesurées une
    // fois (gel L5F-04 round 2, 2026-12-05) : remesurer à
    // chaque refresh basculait la visibilité des séparateurs
    // repliés et appelait Measure(Infinity) sur chaque élément,
    // ce qui re-salissait le layout à chaque cycle. Le cache
    // est vidé à la réapplication du template et aux
    // changements de langue/police (RefreshLangueUi,
    // OnPropertyChanged).
    private readonly Dictionary<FrameworkElement, double> _largeursBarreCache = new();
    // Garde anti-boucle dure du débordement (gel L5F-04 round 2) :
    // si le placement change plus de 6 fois en 2 s à largeur
    // quasi constante, le placement est gelé jusqu'à un vrai
    // changement de largeur (> 4 px) — une oscillation
    // résiduelle ne peut plus entretenir un layout perpétuel.
    private int _debordementCompteur;
    private long _debordementFenetreDebut;
    private double _debordementFenetreLargeur = double.NaN;
    private bool _debordementGele;
    private double _debordementLargeurGelee = double.NaN;

    // Compteurs de base (ceux de Text) capturés au début de
    // l'édition d'un bloc : pendant la frappe dans le bloc, les
    // compteurs provisoires se calculent par delta sur la
    // fenêtre du bloc (CompteursEditionBloc) au lieu de recopier
    // et recompter tout le document à chaque touche.
    private int _compteursBaseMots;
    private int _compteursBaseCaracteres;

    // Format de la barre de statut mis en cache : la résolution
    // de langue (TexteLangue) ne se refait qu'au changement de
    // langue, pas à chaque frappe.
    private string? _formatStatutCache;
    // Mention « aperçu tronqué » mise en cache comme le format.
    private string? _texteTronqueCache;

    // Retombées neutres des boutons de la barre (DPs
    // ToolbarButton* null) : ressources XAML du template
    // (RichTextBoxToolbar*FallbackBrush, mêmes valeurs que
    // les anciens pinceaux en code, lot 5F).

    #endregion

    #region Constructeur

    /// <summary>RichTextBoxCustom().</summary>
    public RichTextBoxCustom()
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
        _ = new ThemeBrushFallback(this, ToolbarButtonHoverBackgroundProperty, ThemeManager.BorderKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFE5F1FB")));
        _ = new ThemeBrushFallback(this, ScrollBarHoverBrushProperty, ThemeManager.BorderKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFA8A8A8")));
        _ = new ThemeBrushFallback(this, ScrollBarArrowHoverBackgroundProperty, ThemeManager.BorderKey, PinceauHelper.Gele((Color)ColorConverter.ConvertFromString("#FFE5F1FB")));
        // Le champ interne est l'arrêt Tab (pas le wrapper) : une
        // seule tabulation pour entrer dans le champ, comme un
        // RichTextBox normal. (Affectation directe : c'est du
        // comportement, pas une valeur qu'un Style devrait poser.)
        Focusable = false;

        // Taille de base + bordure + fond comme les autres champs de
        // la librairie (Control n'a pas de BorderBrush/BorderThickness/
        // Background par défaut). Une zone de texte riche est plus
        // large et plus haute qu'un champ d'une ligne : 300 x 150.
        // Posés avec SetCurrentValue : un Style ou une valeur en XAML
        // reprend le dessus normalement.
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        SetCurrentValue(BorderBrushProperty, PinceauHelper.Gele(
            (Color)ColorConverter.ConvertFromString("#FFABADB3")));
        SetCurrentValue(BorderThicknessProperty, new Thickness(1));
        SetCurrentValue(MinWidthProperty, 300.0);
        SetCurrentValue(MinHeightProperty, 150.0);

        // Mêmes défauts neutres que TextBoxCustom / PasswordBoxCustom.
        SetCurrentValue(PaddingProperty, new Thickness(8, 6, 8, 6));
        // Texte noir par défaut : le fond du champ est blanc par défaut,
        // donc le texte doit être sombre, sinon il est invisible dans
        // une fenêtre sombre (Foreground clair hérité sur fond blanc).
        // Posé avec SetValue (valeur locale) : SetCurrentValue perd
        // contre l'héritage. Un attribut en XAML reprend le dessus
        // (posé après le constructeur) ; un Setter de Style, non.
        SetValue(ForegroundProperty, Media.Brushes.Black);

        // Template par défaut en XAML (Themes/Generic.xaml ->
        // Model/RichTextBoxCustom.xaml, v59) : plus de
        // Template = BuildTemplate() en code.
        RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué

        // Langue : les infobulles, la barre de statut et le
        // correcteur suivent UiLanguage (ou la Language héritée). Au
        // Loaded, l'héritage de Language est résolu : on rafraîchit
        // une fois ; ensuite OnPropertyChanged (LanguageProperty) et
        // le callback de UiLanguage gardent tout à jour. Aucun
        // abonnement statique : le contrôle se suffit à lui-même :
        // le gestionnaire de langue reste à la vitrine.
        Loaded += (_, _) =>
        {
            EntrerFenetrePose();
            try
            {
                PlanifierRefreshLangueUi();
                // MAX-04 : déchargement/rechargement sans réapplication du
                // template — le ScrollViewer repart sans barre calculée ;
                // re-préparer si le document affiché est gros (le saut «
                // déjà Visible » rend l'appel gratuit en régime établi).
                // Premier Loaded (journal 188) : Loaded part une fois
                // l'élément connecté à la source de présentation
                // (IsLoaded), après la première passe de layout de la
                // fenêtre — les dimensions sont alors fiables et la
                // preuve A1 y engageait la barre Visible stable dès le
                // premier affichage, là où le contrat approuvé garde
                // Auto restaurée (cas premier affichage / document qui
                // tient). Le premier Loaded re-prépare donc sans
                // engagement stable ; au rechargement (Loaded après un
                // Unloaded), l'engagement reste permis : les
                // dimensions sont connues et la re-mesure du
                // rechargement est sauvée comme avant.
                // Garde stable A1 : ré-attacher les abonnements
                // détachés au Unloaded (voir DetacherGardesA1).
                // La ré-attachment re-joue la discrimination en
                // Background : une intervention consommateur
                // pendant le déchargement est rattrapée par les
                // mêmes discriminants que surLayout.
                ReattacherGardesA1();
                bool premierChargement = !_dejaCharge;
                _dejaCharge = true;
                if (_innerBox != null && DocumentEstGros(_innerBox.Document))
                {
                    PiegeMax04Chemin = premierChargement ? "Loaded-premier" : "Loaded-rechargement";
                    try
                    {
                        PreparerBarrePourGrosDocument(_innerBox,
                            stablePermis: !premierChargement);
                    }
                    finally { PiegeMax04Chemin = ""; }
                }
            }
            finally { SortirFenetrePose(); }
        };

        // Entonnoir unique des liens : dans la surface du
        // contrôle, aucun Hyperlink ne porte de handler
        // d'ouverture par lien (le rendu d'aperçu interne et la
        // construction StyledText n'en abonnent pas) — tous les
        // RequestNavigate (aperçu Markdown, document StyledText,
        // Document posé par l'hôte) remontent jusqu'ici.
        // Lien_RequestNavigate valide l'URL au clic, lève
        // LinkClicked, puis ouvre le navigateur si le handler
        // n'a pas posé Handled. Sans cet entonnoir, un hôte
        // Frame/NavigationWindow ou un pattern « RequestNavigate
        // -> Process.Start » contournerait la garde.
        AddHandler(Hyperlink.RequestNavigateEvent,
            new RequestNavigateEventHandler(Lien_RequestNavigate));

        // Déchargement : les popups de la barre (couleurs en
        // StaysOpen=true, recherche, débordement) et le suivi de
        // fenêtre ne survivent pas au retrait du contrôle de
        // l'arbre.
        Unloaded += (_, _) =>
        {
            // Garde stable A1 : détacher ses abonnements
            // (descripteur + LayoutUpdated) — le handler du
            // descripteur est tenu par la table du descripteur
            // et capture la boîte : sans détachement, fermer
            // une fenêtre à gros document en mode stable
            // racine le contrôle. État visuel inchangé (barre
            // Visible + liaison sentinelle intacts) ; la garde
            // se ré-attache au Loaded suivant.
            DetacherGardesA1();
            FermerPopupsCouleur();
            if (_popupRecherche != null) _popupRecherche.IsOpen = false;
            FermerPopupDebordement();
            DetacherSuiviPopups();
            FermerGroupeCouleur();
        };

        // Surfaces texte secondaires : le champ de recherche et le
        // champ éditable de la combo taille sont des TextBox plain —
        // leur collage ne traversait aucun plafond (un texte géant y
        // gelait la recherche et la barre). Le Pasting bouillonne
        // jusqu'ici : même plafond de texte que les autres champs
        // plain. Les RichTextBox (éditeur, aperçu, imbriqués) sont
        // exclus : leur politique complète s'applique déjà en amont.
        AddHandler(DataObject.PastingEvent,
            new DataObjectPastingEventHandler(DescendantTexte_Pasting));
        AddHandler(DragDrop.PreviewDragOverEvent,
            new DragEventHandler(DescendantTexte_PreviewDragOver));
        AddHandler(DragDrop.PreviewDropEvent,
            new DragEventHandler(DescendantTexte_PreviewDrop));
    }

    private void DescendantTexte_Pasting(object sender, DataObjectPastingEventArgs e)
    {
        // Déjà annulé en amont (EditeurBloc_Pasting sur le
        // champ de bloc/recherche, ou InnerBox_Pasting pour un
        // TextBox imbriqué) : ne pas re-refuser — PasteRefused
        // doit partir exactement une fois par tentative.
        if (e.CommandCancelled) return;
        // OriginalSource, jamais Source : AdjustEventSource
        // remplace Source par le RichTextBoxCustom au
        // franchissement du template (le champ de recherche
        // n'est pas un descendant logique du contrôle), donc
        // le test sur Source rejetait tous les collages et
        // le plafond ne s'appliquait jamais (même famille
        // que TPL-10, 2026-12-05). Même test que les
        // handlers de glisser-déposer ci-dessous.
        Controls.TextBox? champ = ChampTextePlain(e.OriginalSource);
        if (champ == null) return;
        if (CollagePlainRefuse(champ, LireTexteBrut(e.DataObject),
                remplaceSelection: true, out RefusCollage refus))
        {
            e.CancelCommand();
            LeverPasteRefused(refus, e.IsDragDrop);
        }
    }

    private void DescendantTexte_PreviewDragOver(object sender, DragEventArgs e)
    {
        if (!CibleTextePlain(e.OriginalSource)) return;
        if (e.Data == null
            || (!EstPresent(e.Data, DataFormats.UnicodeText)
                && !EstPresent(e.Data, DataFormats.Text)))
        {
            e.Effects = DragDropEffects.None;
            e.Handled = true;
        }
    }

    private void DescendantTexte_PreviewDrop(object sender, DragEventArgs e)
    {
        Controls.TextBox? champ = ChampTextePlain(e.OriginalSource);
        if (champ == null) return;
        string? texteDepose = LireTexteBrut(e.Data);
        if (CollagePlainRefuse(champ, texteDepose,
                remplaceSelection: EstDeplacementInterne(champ, e, texteDepose),
                out RefusCollage refus))
        {
            e.Effects = DragDropEffects.None;
            e.Handled = true;
            LeverPasteRefused(refus, isDragDrop: true);
        }
    }

    // Vrai si l'événement vise un TextBox plain descendant
    // (recherche, combo éditable, champ de bloc) plutôt qu'un
    // RichTextBox ou une zone non texte.
    private static bool CibleTextePlain(object? source)
        => ChampTextePlain(source) != null;

    // TextBox plain visé par l'événement, ou null (RichTextBox
    // ou zone non texte) : même remontée que CibleTextePlain,
    // mais rend le champ pour appliquer son plafond propre.
    private static Controls.TextBox? ChampTextePlain(object? source)
    {
        DependencyObject? courant = source as DependencyObject;
        while (courant != null)
        {
            if (courant is Controls.TextBox champ) return champ;
            if (courant is TextBoxBase) return null;
            courant = courant is Visual || courant is Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(courant)
                : LogicalTreeHelper.GetParent(courant);
        }
        return null;
    }

    // Déplacement interne : glisser la sélection du champ vers
    // un autre point du même champ déduit la sélection source
    // (longueur nette inchangée) — calculer le dépôt sans cette
    // déduction refusait un déplacement que le natif accepte dès
    // que texte + sélection dépassait MaxLength. Signature du
    // déplacement interne : le texte déposé égale la sélection
    // courante du champ et Move est permis. Un dépôt externe au
    // texte identique par coïncidence déduit à tort : le natif
    // tronquerait alors l'insertion à MaxLength au lieu du refus
    // — écart borné à cette coïncidence.
    private static bool EstDeplacementInterne(
        Controls.TextBox champ, DragEventArgs e, string? texte)
        => CollageTextePlain.EstDeplacementInterne(champ, e, texte);

    // Plafond des surfaces plain (SEC-25, run 0f2d321) : un
    // collage/dépôt qui ferait dépasser la capacité du champ
    // (MaxLength, sélection remplacée déduite au collage) ou le
    // plafond global de texte est refusé en entier — rien n'est
    // collé. Sans cette garde, le TextBox natif tronquait
    // silencieusement à MaxLength : 1 000 001 caractères collés
    // dans la combo taille (MaxLength=10) donnaient « dddddddddd
    // » au lieu d'un refus, et le plafond global (10 M) ne
    // voyait rien. Logique partagée (CollageTextePlain,
    // Securite.cs) : même contrat sur toutes les surfaces plain
    // de la librairie. Surfaces gardées du RichTextBox : la
    // capacité MaxLength refuse en entier (SEC-40 C, inchangé
    // par le verdict plain du 2026-12-08 19:03).
    private static bool CollagePlainRefuse(
        Controls.TextBox champ, string? texte, bool remplaceSelection,
        out RefusCollage refus)
        => CollageTextePlain.Refuse(champ, texte, remplaceSelection,
            refuserCapacite: true, out refus);

    // Refus d'un TextBoxBase qui n'est pas un TextBox (pas de
    // MaxLength à appliquer) : plafond global seul, avec le
    // détail pour l'événement PasteRefused.
    private static bool RefusTexteBase(string? texte, out RefusCollage refus)
    {
        refus = default;
        if (texte == null)
        {
            refus = new RefusCollage(PasteRefusedReason.FormatRefused, -1, -1);
            return true;
        }
        if (texte.Length > PastePolicy.MaxTextChars)
        {
            refus = new RefusCollage(
                PasteRefusedReason.GlobalLimit, texte.Length, PastePolicy.MaxTextChars);
            return true;
        }
        return false;
    }

    // Lève l'événement public PasteRefused : exactement une fois
    // par tentative refusée en entier, sur le contrôle (les
    // champs descendants ne sont pas le contrôle public). Jamais
    // pendant Measure/layout : les points d'appel sont des
    // gestes de collage/dépôt, plus la mesure différée qui
    // annule un collage hors plafond.
    private void LeverPasteRefused(RefusCollage refus, bool isDragDrop)
        => LeverPasteRefused(refus.Reason, refus.AttemptedLength, refus.Capacity, isDragDrop);

    private void LeverPasteRefused(PasteRefusedReason reason,
        long attemptedLength, long capacity, bool isDragDrop)
    {
        try
        {
            RaiseEvent(new PasteRefusedEventArgs(
                PasteRefusedEvent, reason, attemptedLength, capacity, isDragDrop));
        }
        catch (Exception ex)
        {
            // Un handler consommateur qui lève ne doit pas casser le
            // geste de collage en cours : le refus est déjà appliqué
            // (CancelCommand ou Undo posé avant la levée sur tous les
            // chemins), l'exception du handler est tracée, pas propagée
            // dans la pile du TextEditor.
            System.Diagnostics.Trace.TraceWarning(
                "RichTextBoxCustom : handler PasteRefused en exception ({0} : {1}) — refus déjà appliqué, geste terminé proprement.",
                ex.GetType().Name, ex.Message);
        }
    }

    #endregion

    #region Callbacks

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichTextBoxCustom c)
        {
            // Pose externe (code, XAML, Binding) : _isSyncing est
            // faux, et c'est ici que TextChanged part (v56 —
            // avant, poser Text en code ne levait rien). Pose
            // interne (frappe recopiée dans Text, Document relu,
            // bloc d'aperçu confirmé) : _isSyncing est vrai et
            // l'appelant lève TextChanged lui-même, une seule
            // fois — sans cette garde, chaque frappe lèverait
            // deux fois (ici pendant le SetCurrentValue, puis
            // dans InnerBox_TextChanged).
            bool poseExterne = !c._isSyncing;
            // Pose d'avant template : Text gagne sur un
            // StyledText posé avant lui (ordre des poses,
            // appliqué au premier OnApplyTemplate) et le cache
            // StyledText suit le nouveau texte.
            if (poseExterne && c._innerBox == null)
            {
                c._poseEnAttente = 0;
                c._styledCache = null;
                c._markdownCache = null;
            }
            bool compteursFaits = c.SyncTextToInner();
            // Les compteurs viennent de Text : on les recalcule meme si
            // le template n'est pas encore applique (Text pose en
            // XAML/code avant le chargement) — sinon WordCount /
            // CharacterCount resteraient a 0 jusqu'a OnApplyTemplate.
            // Pose interne : l'appelant recalcule lui-meme (incremental
            // a la frappe, complet a la confirmation d'un bloc et a la
            // pose de Document) — recalculer ici aussi comptait les mots
            // deux fois par touche.
            if (poseExterne && !compteursFaits) c.RefreshCounts();
            if (poseExterne) c.LeverTextChanged();
        }
    }

    // Document vide coercé : poser Document=null quand la valeur
    // effective est déjà null (défaut, avant template) ne
    // déclenchait aucun callback — Text gardait l'ancien texte
    // (« avant template » relu après Document=null). La
    // coercition rend un document vide neuf quand null est posé
    // sur un état non vide (Text ou document courant non vide) :
    // le callback part et Text suit le vide. État déjà vide :
    // l'instance coercée courante est rendue telle quelle
    // (aucune re-coercition ne remplace le document pour rien).
    private FlowDocument? _docVideCoerce;

    private static object? CoerceDocumentValue(DependencyObject d, object? baseValue)
    {
        if (baseValue is FlowDocument document)
        {
            // Document inter-thread (FUZZ-01) : un
            // FlowDocument étranger levait VerifyAccess
            // au premier accès TextContainer. Transfert
            // par XamlPackage sur le thread propriétaire
            // (borné 20 Mo, comme le clone des documents
            // déjà hébergés), sinon refus propre
            // (document courant conservé).
            if (!FreezableHelper.EstEtranger(document)) return baseValue;
            return TransfererDocumentEtranger(document) ?? DependencyProperty.UnsetValue;
        }
        if (d is not RichTextBoxCustom c) return baseValue;
        FlowDocument? actuel = c.GetValue(DocumentProperty) as FlowDocument;
        bool etatVide = string.IsNullOrEmpty(c.Text)
            && (actuel == null || LireTexteDocument(actuel).Length == 0);
        if (etatVide && actuel != null) return actuel;
        c._docVideCoerce = new FlowDocument(new Paragraph());
        return c._docVideCoerce;
    }

    // MemoryStream plafonné : Write lève au-delà du
    // plafond (borne pendant l'écriture, pas après).
    private sealed class FluxPlafonne : System.IO.MemoryStream
    {
        private readonly long _plafond;
        internal FluxPlafonne(long plafond) => _plafond = plafond;
        public override void Write(byte[] buffer, int offset, int count)
        {
            if (Length + count > _plafond)
                throw new System.IO.IOException("XamlPackage inter-thread trop gros");
            base.Write(buffer, offset, count);
        }
        public override void WriteByte(byte value)
        {
            if (Length + 1 > _plafond)
                throw new System.IO.IOException("XamlPackage inter-thread trop gros");
            base.WriteByte(value);
        }
    }

    private static FlowDocument? TransfererDocumentEtranger(FlowDocument document)
    {
        System.Windows.Threading.Dispatcher? proprietaire = document.Dispatcher;
        if (proprietaire == null
            || proprietaire.HasShutdownStarted
            || proprietaire.Thread is not { IsAlive: true })
            return null;
        try
        {
            // THR-05 : marshal borné partagé + quarantaine
            // 30 s du Dispatcher qui ne pompe pas (le premier
            // timeout de 1 000 ms n'est plus repayé par
            // document distinct).
            if (!FreezableHelper.MarshalBorne(proprietaire, new Func<byte[]?>(() =>
            {
                try
                {
                    // Plafond pendant le Save (P17) : le flux
                    // lève au-delà de 20 Mo au lieu d'allouer
                    // sans borne puis de vérifier après coup.
                    using var flux = new FluxPlafonne(20L * 1024 * 1024);
                    new TextRange(document.ContentStart, document.ContentEnd)
                        .Save(flux, DataFormats.XamlPackage);
                    return flux.ToArray();
                }
                catch { return null; }
            }), 1000, out byte[]? paquet) || paquet == null)
                return null;
            // Borne décompressée avant Load (P17, même
            // plafond que le collage XamlPackage) : somme
            // des tailles d'entrées OPC.
            try
            {
                using var archive = new System.IO.Compression.ZipArchive(
                    new System.IO.MemoryStream(paquet), System.IO.Compression.ZipArchiveMode.Read);
                long decompresse = 0;
                foreach (System.IO.Compression.ZipArchiveEntry entree in archive.Entries)
                {
                    decompresse += entree.Length;
                    if (decompresse > 96L * 1024 * 1024) return null;
                }
            }
            catch { return null; }
            var copie = new FlowDocument();
            using var fluxLecture = new System.IO.MemoryStream(paquet);
            new TextRange(copie.ContentStart, copie.ContentEnd)
                .Load(fluxLecture, DataFormats.XamlPackage);
            return copie;
        }
        catch { return null; }
    }

    // Coercition de Text : null -> "". Le setter CLR faisait
    // déjà ce ménage, mais un Binding pose la valeur sans passer
    // par le setter : sans coercition, Text pouvait valoir null
    // pendant que le champ affichait "".
    private static object CoerceTextValue(DependencyObject d, object baseValue)
        => baseValue as string ?? string.Empty;

    // Pose externe de StyledText (code, XAML, Binding) : le
    // document est remplacé par le contenu décrit. Pose
    // interne (forme canonique remontée sous _isSyncing) :
    // l'appelant a déjà synchronisé, rien à faire.
    private static void OnStyledTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not RichTextBoxCustom c) return;
        if (c._isSyncing) return;
        c.AppliquerStyledText(e.NewValue as string ?? string.Empty);
    }

    private void AppliquerStyledText(string valeur)
    {
        EntrerFenetrePose();
        try { AppliquerStyledTextInterne(valeur); }
        finally { SortirFenetrePose(); }
    }

    // Remplace le document par le contenu StyledText posé :
    // même patron que SyncTextToInner (contenu remplacé en
    // place sous BeginChange quand le document est le nôtre —
    // une unité Undo, historique préservé ; instance remplacée
    // quand le document est au consommateur ; pose initiale
    // non enregistrée). Entrée tronquée à MaxPasteTextChars
    // (frontière de paire de substitution) avant le parseur,
    // qui ne lève jamais. Même contenu canonique que le
    // document courant : aucun remplacement (l'historique
    // survit, comme poser le même Text).
    private void AppliquerStyledTextInterne(string valeur)
    {
        if (_innerBox == null)
        {
            // Avant le template (leçon v52) : la pose est
            // gardée et appliquée au premier OnApplyTemplate.
            _styledEnAttente = valeur;
            _poseEnAttente = 1;
            _styledCache = null;
            _markdownCache = null;
            return;
        }
        string tronquee = TronquerStyledText(valeur, MaxPasteTextChars);
        StyledDocument modele = StyledTextParser.Parse(tronquee);
        string canoniqueModele = StyledTextSerializer.Serialize(modele);
        // Même canonique ET même modèle (push 234, jumeau
        // STY-08) : des documents différents peuvent partager
        // la même chaîne canonique (pertes de sérialisation,
        // anciennes chaînes tableau dégradées) ; le
        // court-circuit exige aussi des modèles
        // égaux, normalisés symétriquement (push 235,
        // STY-10 : ModelesEgauxNormalises).
        // Porte chaîne canonique (push 236, STY-11) : la
        // sérialisation est une fonction pure et
        // déterministe du modèle (même modèle => même
        // chaîne), donc des chaînes différentes prouvent
        // des modèles différents — aucune construction ni
        // lecture détachée n'est payée dans ce cas (le
        // document de remplacement n'est construit
        // qu'après la porte). Chaînes égales : la
        // comparaison de modèles décide, en comparant le
        // modèle vivant relu au modèle parsé — l'ancien
        // code comparait à LireModele(Construire(modele)),
        // c'est-à-dire à la normalisation du modèle parsé,
        // puis normalisait encore des deux côtés ; sous la
        // porte chaîne, les deux formes concluent pareil
        // (la normalisation ne change que des champs que
        // la sérialisation émet, et elle préserve la
        // dégradation tableau/code de STY-08 des deux
        // côtés).
        if (string.Equals(LireStyledTextCanonique(), canoniqueModele,
                StringComparison.Ordinal)
            && StyledTextFlowDocument.ModelesEgauxNormalises(
                StyledTextFlowDocument.LireModele(_innerBox.Document),
                modele))
        {
            if (_editionEnCours)
            {
                _editionEnCours = false;
                _editeurBloc = null;
            }
            AlignerValeurStyledText(canoniqueModele);
            if (MarkdownPreview) RendreApercu();
            return;
        }
        // Porte franchie (contenu différent) : le document
        // de remplacement est construit maintenant, une
        // seule fois (push 236, STY-11).
        var nouveauDoc = new FlowDocument();
        foreach (Block bloc in StyledTextFlowDocument.ConstruireBlocs(modele))
            nouveauDoc.Blocks.Add(bloc);
        if (nouveauDoc.Blocks.Count == 0)
            nouveauDoc.Blocks.Add(new Paragraph());
        string nouveauTexte = LireTexteDocument(nouveauDoc);
        string ancienTexte = LireTexteInner();
        bool texteChange = ancienTexte != nouveauTexte;
        _positionRecherche = -1;
        if (_editionEnCours)
        {
            _editionEnCours = false;
            _editeurBloc = null;
        }
        _isSyncing = true;
        try
        {
            if (nouveauTexte.Length > 50000)
                PreparerBarrePourGrosDocument(_innerBox, texteEntrant: nouveauTexte);
            DebutRemplacementPilote(_innerBox);
            try
            {
                if (_documentInterne)
                {
                    FlowDocument document = _innerBox.Document;
                    bool documentVierge =
                        ancienTexte.TrimEnd('\r', '\n').Length == 0
                        && !_innerBox.CanUndo && !_innerBox.CanRedo;
                    bool poseInitiale = !_premiereSynchronisationFaite
                        || documentVierge;
                    bool undoAvant = _innerBox.IsUndoEnabled;
                    if (poseInitiale) _innerBox.IsUndoEnabled = false;
                    _innerBox.BeginChange();
                    try
                    {
                        document.Blocks.Clear();
                        var blocs = new List<Block>(nouveauDoc.Blocks);
                        nouveauDoc.Blocks.Clear();
                        foreach (Block bloc in blocs)
                            document.Blocks.Add(bloc);
                    }
                    finally
                    {
                        _innerBox.EndChange();
                        if (poseInitiale) _innerBox.IsUndoEnabled = undoAvant;
                    }
                    _innerBox.CaretPosition =
                        document.ContentStart.GetInsertionPosition(LogicalDirection.Forward)
                        ?? document.ContentStart;
                }
                else
                {
                    _innerBox.Document = nouveauDoc;
                    _documentInterne = true;
                }
            }
            finally
            {
                FinRemplacementPilote(_innerBox);
            }
            _documentTexteBrut = false;
            _texteCache = nouveauTexte;
            _styledCache = null;
            _markdownCache = null;
            _positionRecherche = -1;
            ReconstruireCarteBords();
            // SetCurrentValue : les Bindings Text/Document
            // survivent et reçoivent le nouveau contenu.
            if (texteChange) SetCurrentValue(TextProperty, nouveauTexte);
        }
        finally
        {
            _isSyncing = false;
        }
        SetCurrentValue(DocumentProperty, _innerBox.Document);
        InvaliderCarteRecherche();
        RefreshCounts();
        RefreshWatermark();
        if (MarkdownPreview) RendreApercu();
        // La source liée reçoit la forme canonique relue du
        // document posé (poser(relire) est stable).
        AlignerValeurStyledText(LireStyledTextCanonique());
        // Audit caches STY-06 (push 233) : la pose StyledText
        // remplace le document mais ne remontait pas la vue
        // Markdown aux consommateurs liés — le cache était
        // invalidé (lecture CLR juste) mais la source TwoWay
        // MarkdownText gardait l'ancienne valeur. Même
        // remontée que la pose MarkdownText vers StyledText.
        PousserMarkdownTextSiLie();
        LeverTextChanged(texteChange: texteChange);
    }

    // Troncature d'entrée StyledText : MaxPasteTextChars
    // caractères au plus, jamais au milieu d'une paire de
    // substitution (un emoji coupé en deux deviendrait un
    // caractère de remplacement).
    private static string TronquerStyledText(string texte, int max)
    {
        if (max < 0) max = 0;
        if (texte.Length <= max) return texte;
        int n = max;
        if (n > 0 && char.IsHighSurrogate(texte[n - 1])) n--;
        return texte.Substring(0, n);
    }

    // Forme canonique StyledText du document courant, cachée
    // dans _styledCache (invalidé à chaque mutation). Ne lève
    // jamais : une lecture qui échoue rend "" plutôt que de
    // casser un Binding ou un layout.
    private string LireStyledTextCanonique()
    {
        if (_styledCache != null) return _styledCache;
        string canonique;
        try
        {
            FlowDocument? doc = _innerBox?.Document ?? Document;
            if (doc != null)
            {
                canonique = StyledTextSerializer.Serialize(
                    StyledTextFlowDocument.LireModele(doc));
            }
            else if (_poseEnAttente == 2 && _markdownEnAttente != null)
            {
                // Audit caches STY-06 (push 233) : la dernière
                // pose d'avant template est MarkdownText — la
                // vue StyledText se calcule depuis elle (même
                // conversion que la lecture Markdown), pas
                // depuis un StyledText posé avant elle.
                canonique = StyledTextSerializer.Serialize(
                    StyledTextFlowDocument.LireModele(
                        MarkdownRenderer.RenderInterne(MarkdownParser.Parse(
                            TronquerStyledText(_markdownEnAttente, MaxPasteTextChars)))));
            }
            else if (_styledEnAttente != null)
            {
                canonique = StyledTextSerializer.Serialize(
                    StyledTextParser.Parse(
                        TronquerStyledText(_styledEnAttente, MaxPasteTextChars)));
            }
            else
            {
                // Avant le template, sans document : la vue
                // stylée du texte posé (un paragraphe brut).
                string texte = Text ?? string.Empty;
                var modele = new StyledDocument();
                if (texte.Length > 0)
                {
                    var paragraphe = new StyledParagraphe();
                    paragraphe.Inlines.Add(new StyledRun(texte, new StyledStyle()));
                    modele.Blocs.Add(paragraphe);
                }
                canonique = StyledTextSerializer.Serialize(modele);
            }
        }
        catch (Exception)
        {
            canonique = string.Empty;
        }
        _styledCache = canonique;
        return canonique;
    }

    // Pose la forme canonique dans la DP sans détruire un
    // Binding (SetCurrentValue sous _isSyncing : le callback
    // voit une pose interne et ne réapplique rien).
    private void AlignerValeurStyledText(string canonique)
    {
        if (string.Equals(canonique, (string)GetValue(StyledTextProperty),
                StringComparison.Ordinal))
            return;
        bool avant = _isSyncing;
        _isSyncing = true;
        try { SetCurrentValue(StyledTextProperty, canonique); }
        finally { _isSyncing = avant; }
    }

    // Remontée StyledText après une mutation du document :
    // seulement quand un Binding observe la propriété (sans
    // Binding, la lecture CLR recalcule à la demande — la
    // sérialisation O(n) n'est pas payée à chaque frappe).
    // Rapport Samuel 2026-12-16 : un Binding OneWay depuis la
    // source (Text="{Binding StyledText, ElementName=...}")
    // ne pose AUCUNE BindingExpression sur ce contrôle — le
    // test SiLie ne voyait jamais ces observateurs et la vue
    // croisée récupérée restait vide. On pousse donc toujours,
    // mais coalescé à priorité Render : une rafale de frappes
    // ne paie qu'une sérialisation par rendu.
    private bool _pousseeVuesPlanifiee;

    private void PlanifierPousseeVues()
    {
        if (_innerBox == null || _pousseeVuesPlanifiee) return;
        _pousseeVuesPlanifiee = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Render, () =>
        {
            _pousseeVuesPlanifiee = false;
            if (_innerBox == null) return;
            // Un seul LireModele pour les deux vues
            // (v0.1.84, TXT-01 journal 355) : chaque vue
            // relisait le document entier, donc deux
            // lectures + deux sérialisations par rendu
            // sur un gros document. Hors aperçu et
            // document présent, le modèle partagé remplit
            // les deux caches ; sinon les lectures
            // canoniques habituelles décident (aperçu :
            // MarkdownText = source, caches déjà chauds).
            FlowDocument? doc = _innerBox.Document;
            if (!MarkdownPreview && doc != null
                && (_styledCache == null || _markdownCache == null))
            {
                try
                {
                    StyledDocument modele = StyledTextFlowDocument.LireModele(doc);
                    if (_styledCache == null)
                        _styledCache = StyledTextSerializer.Serialize(modele);
                    if (_markdownCache == null)
                        _markdownCache = MarkdownSerializer.Serialize(modele);
                }
                catch (Exception)
                {
                    // Repli : les lectures canoniques
                    // ci-dessous rendent "" sans lever.
                    _styledCache ??= string.Empty;
                    _markdownCache ??= string.Empty;
                }
            }
            AlignerValeurStyledText(LireStyledTextCanonique());
            AlignerValeurMarkdownText(LireMarkdownTextCanonique());
        });
    }

    private void PousserStyledTextSiLie() => PlanifierPousseeVues();

    // Pose externe de MarkdownText (code, XAML, Binding) : le
    // document est remplacé par le Markdown décrit. Pose
    // interne (forme canonique remontée sous _isSyncing) :
    // l'appelant a déjà synchronisé, rien à faire.
    private static void OnMarkdownTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not RichTextBoxCustom c) return;
        if (c._isSyncing) return;
        c.AppliquerMarkdownText(e.NewValue as string ?? string.Empty);
    }

    private void AppliquerMarkdownText(string valeur)
    {
        EntrerFenetrePose();
        try { AppliquerMarkdownTextInterne(valeur); }
        finally { SortirFenetrePose(); }
    }

    // Remplace le document par le Markdown posé : même patron
    // que AppliquerStyledTextInterne (contenu remplacé en
    // place sous BeginChange — une unité Undo, historique
    // préservé ; pose initiale non enregistrée). En mode
    // aperçu Markdown, la source (Text) est remplacée et
    // l'aperçu re-rendu : une seule vérité. Même contenu
    // canonique que le document courant : aucun remplacement
    // (l'historique survit). Entrée tronquée à
    // MaxPasteTextChars avant le parseur, qui ne lève jamais.
    private void AppliquerMarkdownTextInterne(string valeur)
    {
        if (_innerBox == null)
        {
            // Avant le template (leçon v52) : la pose est
            // gardée et appliquée au premier OnApplyTemplate.
            _markdownEnAttente = valeur;
            _poseEnAttente = 2;
            _markdownCache = null;
            // Audit caches STY-06 (push 233) : sans cette
            // invalidation, une lecture StyledText d'avant
            // template déjà cachée (repli sur Text) survivait
            // à la pose MarkdownText et servait l'ancienne vue.
            _styledCache = null;
            return;
        }
        string tronquee = TronquerStyledText(valeur, MaxPasteTextChars);
        if (MarkdownPreview)
        {
            AppliquerMarkdownSource(tronquee);
            return;
        }
        FlowDocument nouveauDoc;
        StyledDocument modeleNouveau;
        string canoniqueModele;
        try
        {
            // RenderInterne : ce document devient celui de
            // l'éditeur — ses liens passent par l'entonnoir
            // unique (LinkClicked), sans handler par lien.
            nouveauDoc = MarkdownRenderer.RenderInterne(MarkdownParser.Parse(tronquee));
            modeleNouveau = StyledTextFlowDocument.LireModele(nouveauDoc);
            canoniqueModele = MarkdownSerializer.Serialize(modeleNouveau);
        }
        catch (Exception)
        {
            // Le parseur et le rendu ne lèvent pas sur une
            // entrée string ; repli défensif : document vide.
            nouveauDoc = new FlowDocument();
            modeleNouveau = new StyledDocument();
            canoniqueModele = string.Empty;
        }
        if (nouveauDoc.Blocks.Count == 0)
            nouveauDoc.Blocks.Add(new Paragraph());
        // Même canonique ET même modèle (push 234, STY-08) :
        // la sérialisation Markdown est perteuse (code de
        // cellule dégradé en texte échappé, styles non
        // exprimables), donc une chaîne égale ne prouve pas
        // un document égal — au journal 268, la repose de la
        // forme dégradée laissait le Run code de la première
        // pose dans le document. Le court-circuit exige les
        // deux égalités ; modèles relus des deux côtés par
        // LireModele et normalisés symétriquement (push
        // 235, STY-10 : ModelesEgauxNormalises — la lecture
        // du document vivant hébergé, après Undo/Redo
        // natifs, ne normalisait pas comme celle du
        // document détaché de la pose).
        if (string.Equals(LireMarkdownTextCanonique(), canoniqueModele,
                StringComparison.Ordinal)
            && StyledTextFlowDocument.ModelesEgauxNormalises(
                StyledTextFlowDocument.LireModele(_innerBox.Document),
                modeleNouveau))
        {
            if (_editionEnCours)
            {
                _editionEnCours = false;
                _editeurBloc = null;
            }
            AlignerValeurMarkdownText(canoniqueModele);
            return;
        }
        string nouveauTexte = LireTexteDocument(nouveauDoc);
        string ancienTexte = LireTexteInner();
        bool texteChange = ancienTexte != nouveauTexte;
        _positionRecherche = -1;
        if (_editionEnCours)
        {
            _editionEnCours = false;
            _editeurBloc = null;
        }
        _isSyncing = true;
        try
        {
            if (nouveauTexte.Length > 50000)
                PreparerBarrePourGrosDocument(_innerBox, texteEntrant: nouveauTexte);
            DebutRemplacementPilote(_innerBox);
            try
            {
                if (_documentInterne)
                {
                    FlowDocument document = _innerBox.Document;
                    bool documentVierge =
                        ancienTexte.TrimEnd('\r', '\n').Length == 0
                        && !_innerBox.CanUndo && !_innerBox.CanRedo;
                    bool poseInitiale = !_premiereSynchronisationFaite
                        || documentVierge;
                    bool undoAvant = _innerBox.IsUndoEnabled;
                    if (poseInitiale) _innerBox.IsUndoEnabled = false;
                    _innerBox.BeginChange();
                    try
                    {
                        document.Blocks.Clear();
                        var blocs = new List<Block>(nouveauDoc.Blocks);
                        nouveauDoc.Blocks.Clear();
                        foreach (Block bloc in blocs)
                            document.Blocks.Add(bloc);
                    }
                    finally
                    {
                        _innerBox.EndChange();
                        if (poseInitiale) _innerBox.IsUndoEnabled = undoAvant;
                    }
                    _innerBox.CaretPosition =
                        document.ContentStart.GetInsertionPosition(LogicalDirection.Forward)
                        ?? document.ContentStart;
                }
                else
                {
                    _innerBox.Document = nouveauDoc;
                    _documentInterne = true;
                }
            }
            finally
            {
                FinRemplacementPilote(_innerBox);
            }
            _documentTexteBrut = false;
            _texteCache = nouveauTexte;
            _styledCache = null;
            _markdownCache = null;
            _positionRecherche = -1;
            ReconstruireCarteBords();
            if (texteChange) SetCurrentValue(TextProperty, nouveauTexte);
        }
        finally
        {
            _isSyncing = false;
        }
        SetCurrentValue(DocumentProperty, _innerBox.Document);
        InvaliderCarteRecherche();
        RefreshCounts();
        RefreshWatermark();
        AlignerValeurMarkdownText(LireMarkdownTextCanonique());
        PousserStyledTextSiLie();
        LeverTextChanged(texteChange: texteChange);
    }

    // Branche aperçu : MarkdownText est la source. Même
    // contenu canonique que la source courante : la source
    // n'est pas touchée (aucune unité Undo), l'aperçu est
    // re-rendu. Sinon la source est remplacée en place (une
    // unité Undo dans l'éditeur source, comme une pose de
    // Text) et l'aperçu suit.
    private void AppliquerMarkdownSource(string tronquee)
    {
        if (_innerBox == null) return;
        string sourceActuelle = Text ?? string.Empty;
        if (string.Equals(
                CanoniqueMarkdownDepuisSource(tronquee),
                CanoniqueMarkdownDepuisSource(sourceActuelle),
                StringComparison.Ordinal))
        {
            if (_editionEnCours)
            {
                _editionEnCours = false;
                _editeurBloc = null;
            }
            AlignerValeurMarkdownText(sourceActuelle);
            RendreApercu();
            return;
        }
        string ancienTexte = LireTexteInner();
        bool texteChange = ancienTexte != tronquee;
        _positionRecherche = -1;
        if (_editionEnCours)
        {
            _editionEnCours = false;
            _editeurBloc = null;
        }
        _isSyncing = true;
        try
        {
            if (tronquee.Length > 50000)
                PreparerBarrePourGrosDocument(_innerBox, texteEntrant: tronquee);
            DebutRemplacementPilote(_innerBox);
            try
            {
                if (_documentInterne)
                {
                    FlowDocument document = _innerBox.Document;
                    bool documentVierge =
                        ancienTexte.TrimEnd('\r', '\n').Length == 0
                        && !_innerBox.CanUndo && !_innerBox.CanRedo;
                    bool poseInitiale = !_premiereSynchronisationFaite
                        || documentVierge;
                    bool undoAvant = _innerBox.IsUndoEnabled;
                    if (poseInitiale) _innerBox.IsUndoEnabled = false;
                    _innerBox.BeginChange();
                    try
                    {
                        document.Blocks.Clear();
                        document.Blocks.Add(new Paragraph(new Run(tronquee)));
                    }
                    finally
                    {
                        _innerBox.EndChange();
                        if (poseInitiale) _innerBox.IsUndoEnabled = undoAvant;
                    }
                    _innerBox.CaretPosition =
                        document.ContentStart.GetInsertionPosition(LogicalDirection.Forward)
                        ?? document.ContentStart;
                }
                else
                {
                    _innerBox.Document = new FlowDocument(new Paragraph(new Run(tronquee)));
                    _documentInterne = true;
                }
            }
            finally
            {
                FinRemplacementPilote(_innerBox);
            }
            _documentTexteBrut = true;
            _texteCache = tronquee;
            _styledCache = null;
            _markdownCache = null;
            _positionRecherche = -1;
            ReconstruireCarteBords();
            if (texteChange) SetCurrentValue(TextProperty, tronquee);
        }
        finally
        {
            _isSyncing = false;
        }
        SetCurrentValue(DocumentProperty, _innerBox.Document);
        InvaliderCarteRecherche();
        RefreshCounts();
        RefreshWatermark();
        RendreApercu();
        AlignerValeurMarkdownText(tronquee);
        PousserStyledTextSiLie();
        LeverTextChanged(texteChange: texteChange);
    }

    // Forme canonique Markdown d'une source (parse -> rendu
    // -> lecture -> sérialisation) : la comparaison de
    // contenu de la branche aperçu. Ne lève jamais.
    private static string CanoniqueMarkdownDepuisSource(string source)
    {
        try
        {
            return MarkdownSerializer.Serialize(
                StyledTextFlowDocument.LireModele(
                    MarkdownRenderer.RenderInterne(MarkdownParser.Parse(source))));
        }
        catch (Exception)
        {
            return string.Empty;
        }
    }

    // Forme canonique MarkdownText du document courant,
    // cachée dans _markdownCache (invalidé à chaque
    // mutation). En mode aperçu, c'est la source courante
    // (Text). Ne lève jamais.
    private string LireMarkdownTextCanonique()
    {
        if (_markdownCache != null) return _markdownCache;
        string canonique;
        try
        {
            if (MarkdownPreview && _innerBox != null)
            {
                canonique = Text ?? string.Empty;
            }
            else
            {
                FlowDocument? doc = _innerBox?.Document ?? Document;
                if (doc != null)
                {
                    canonique = MarkdownSerializer.Serialize(
                        StyledTextFlowDocument.LireModele(doc));
                }
                else if (_poseEnAttente == 1 && _styledEnAttente != null)
                {
                    // Audit caches STY-06 (push 233) : la
                    // dernière pose d'avant template est
                    // StyledText — elle gagne sur un
                    // MarkdownText posé avant elle (ordre des
                    // poses, comme OnApplyTemplate).
                    canonique = MarkdownSerializer.Serialize(
                        StyledTextParser.Parse(
                            TronquerStyledText(_styledEnAttente, MaxPasteTextChars)));
                }
                else if (_markdownEnAttente != null)
                {
                    canonique = CanoniqueMarkdownDepuisSource(
                        TronquerStyledText(_markdownEnAttente, MaxPasteTextChars));
                }
                else if (_styledEnAttente != null)
                {
                    canonique = MarkdownSerializer.Serialize(
                        StyledTextParser.Parse(
                            TronquerStyledText(_styledEnAttente, MaxPasteTextChars)));
                }
                else
                {
                    // Avant le template, sans document : la vue
                    // Markdown du texte posé (un paragraphe brut).
                    string texte = Text ?? string.Empty;
                    var modele = new StyledDocument();
                    if (texte.Length > 0)
                    {
                        var paragraphe = new StyledParagraphe();
                        paragraphe.Inlines.Add(new StyledRun(texte, new StyledStyle()));
                        modele.Blocs.Add(paragraphe);
                    }
                    canonique = MarkdownSerializer.Serialize(modele);
                }
            }
        }
        catch (Exception)
        {
            canonique = string.Empty;
        }
        _markdownCache = canonique;
        return canonique;
    }

    // Pose la forme canonique dans la DP sans détruire un
    // Binding (SetCurrentValue sous _isSyncing).
    private void AlignerValeurMarkdownText(string canonique)
    {
        if (string.Equals(canonique, (string)GetValue(MarkdownTextProperty),
                StringComparison.Ordinal))
            return;
        bool avant = _isSyncing;
        _isSyncing = true;
        try { SetCurrentValue(MarkdownTextProperty, canonique); }
        finally { _isSyncing = avant; }
    }

    // Remontée MarkdownText après une mutation du document :
    // seulement quand un Binding observe la propriété.
    private void PousserMarkdownTextSiLie() => PlanifierPousseeVues();

    private bool _depuisChampRecherche;

    private static void OnSearchTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Le texte recherché a changé : la prochaine recherche repart
        // du début (l'ancienne position ne veut plus rien dire).
        if (d is RichTextBoxCustom c)
        {
            c._positionRecherche = -1;
            c._motifPositionRecherche = null;
            c._debutOccurrenceRecherche = null;
            c._finOccurrenceRecherche = null;
            c._documentOccurrenceRecherche = null;
            // Poser SearchText sélectionne/surligne la première
            // occurrence (rapport Samuel 2026-12-16 : posé seul,
            // rien ne se voyait). Depuis le champ de recherche
            // interne, Recherche_TextChanged appelle déjà
            // FindNext : le drapeau évite d'avancer deux fois.
            // Sans focus volé ; le surlignage inactif est activé
            // dans le template (IsInactiveSelectionHighlightEnabled).
            if (!c._depuisChampRecherche && c._innerBox != null
                && !string.IsNullOrEmpty(c.SearchText))
            {
                c.FindNextCore(focus: false);
            }
        }
    }

    private static void OnShowStatusBarChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichTextBoxCustom c)
        {
            c.RefreshStatusBar();
        }
    }

    private static void OnDocumentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not RichTextBoxCustom c) return;
        // Pose d'avant template : Document gagne sur un
        // StyledText/MarkdownText posé avant lui (ordre des
        // poses).
        if (!c._isSyncing && c._innerBox == null)
        {
            c._poseEnAttente = 0;
            // Audit caches STY-06 (push 233) : Document gagne
            // sur une pose StyledText/MarkdownText d'avant
            // template, mais les caches remplis depuis la pose
            // perdante n'étaient pas invalidés — la lecture
            // servait la vue de la pose perdante.
            c._styledCache = null;
            c._markdownCache = null;
        }
        if (e.NewValue is not FlowDocument doc)
        {
            // Document mis a null : effacement (TXT-07 R).
            // AppliquerTexteDepuisDocument tranche : document
            // à nous = contenu effacé en place (une unité
            // Undo, historique préservé, Document reposé sur
            // l'instance conservée sans détruire un Binding
            // — v56) ; document consommateur = instance vide
            // à nous. Avant le template, Text suit le vide.
            c.AppliquerTexteDepuisDocument(null);
            return;
        }
        // Meme instance que celle deja dans le champ interne (ex.
        // OnApplyTemplate pose Document = _innerBox.Document) :
        // rien a synchroniser, Text garde sa valeur.
        if (c._innerBox != null && ReferenceEquals(c._innerBox.Document, doc)) return;
        // Document déjà hébergé par un autre RichTextBox :
        // AppliquerTexteDepuisDocument clone le document
        // (XamlPackage borné) au lieu de lever — poser le même
        // FlowDocument sur deux contrôles affiche le texte des deux
        // côtés, chacun sur son clone. Avant le template, le clonage
        // se fait dans OnApplyTemplate.
        c.AppliquerTexteDepuisDocument(doc);
    }

    /// <summary>
    /// Document pose de l'exterieur (code, Binding, XAML) : le champ
    /// interne prend le document et Text est relu depuis lui.
    /// Remplacer RichTextBox.Document leve TextChanged du champ
    /// interne avec UndoAction.Clear et zero changement
    /// (RichTextBox.cs:435-448) : InnerBox_TextChanged le voit
    /// sous _isSyncing et ne synchronise rien, d'ou cette
    /// relecture — sans elle, Text, WordCount /
    /// CharacterCount et l'apercu Markdown resteraient sur
    /// l'ancien texte. Une edition de bloc en cours
    /// est abandonnee (ses bornes ne correspondent plus).
    /// </summary>
    private void AppliquerTexteDepuisDocument(FlowDocument? doc)
    {
        EntrerFenetrePose();
        try { AppliquerTexteDepuisDocumentInterne(doc); }
        finally { SortirFenetrePose(); }
    }

    private void AppliquerTexteDepuisDocumentInterne(FlowDocument? doc)
    {
        // Document étranger posé de l'extérieur : plus le texte brut
        // de SyncTextToInner.
        _documentTexteBrut = false;
        if (_editionEnCours)
        {
            _editionEnCours = false;
            _editeurBloc = null;
        }
        _positionRecherche = -1;
        // Document étranger : plus le nôtre (TXT-07). Le clone
        // d'un document hébergé ailleurs redevient le nôtre.
        // Document null : aucun document consommateur, celui du
        // champ reste le nôtre (la pose null→vide efface en
        // place, une unité Undo).
        bool proprieteAvant = _documentInterne;
        // Effacement (Document=null, TXT-07 R) : la
        // coercition a remplacé null par un document vide
        // neuf (_docVideCoerce) — sans ce test, l'effacement
        // remplaçait l'instance et perdait tout l'historique
        // Undo (CanUndo faux après Document=null).
        bool effacement = doc == null
            || ReferenceEquals(doc, _docVideCoerce);
        _documentInterne = effacement ? proprieteAvant : doc == null;
        // Le document interne change d'instance : la carte de
        // recherche pointe dans l'ancien document. A invalider meme
        // si le texte est le meme (texteChange faux ne leve pas
        // LeverTextChanged, seul increment de _carteVersion avant ce
        // correctif) : Selection.Select avec des pointeurs d'un
        // autre conteneur leve ArgumentException (ValidateAndThrow).
        InvaliderCarteRecherche();
        string nouveauTexte = LireTexteDocument(doc);
        bool texteChange = false;
        // Instance de document effectivement remplacée dans le champ
        // : une pose de Document au même texte mais à la mise en
        // forme différente ne levait rien — ni TextChanged ni
        // l'événement UIA — alors qu'une frappe formatage-seul lève
        // les deux (InnerBox_TextChanged, texteChange: false). Le
        // remplacement d'instance lève donc aussi, en
        // formatage-seul. Avant le template, l'instance posée compte
        // comme remplacée (elle sera posée au champ à
        // l'application).
        bool documentRemplace = _innerBox == null && doc != null;
        _isSyncing = true;
        try
        {
            if (effacement && _innerBox != null && proprieteAvant)
            {
                // Document à nous : effacer le CONTENU en
                // place — une unité Undo, l'historique survit
                // (TXT-07 R : Undo après Document=null
                // restaure le texte d'avant l'effacement).
                DebutRemplacementPilote(_innerBox);
                try
                {
                    FlowDocument document = _innerBox.Document;
                    _innerBox.BeginChange();
                    try
                    {
                        document.Blocks.Clear();
                        document.Blocks.Add(new Paragraph(new Run(string.Empty)));
                    }
                    finally
                    {
                        _innerBox.EndChange();
                    }
                    _innerBox.CaretPosition =
                        document.ContentStart.GetInsertionPosition(LogicalDirection.Forward)
                        ?? document.ContentStart;
                    documentRemplace = true;
                    _documentTexteBrut = true;
                }
                finally
                {
                    FinRemplacementPilote(_innerBox);
                }
                // Document suit l'instance conservée (la
                // coercition avait posé son instance vide ;
                // le callback voit la même instance que le
                // champ et ne fait rien).
                SetCurrentValue(DocumentProperty, _innerBox.Document);
            }
            else if (effacement && _innerBox != null)
            {
                // Document consommateur affiché : jamais muté
                // — une instance vide à nous prend la place
                // (historique perdu, parité Document =).
                DebutRemplacementPilote(_innerBox);
                try
                {
                    _innerBox.Document = new FlowDocument(new Paragraph(new Run(string.Empty)));
                    _documentInterne = true;
                    _documentTexteBrut = true;
                    documentRemplace = true;
                }
                finally
                {
                    FinRemplacementPilote(_innerBox);
                }
                SetCurrentValue(DocumentProperty, _innerBox.Document);
            }
            else if (_innerBox != null && doc != null
                && !ReferenceEquals(_innerBox.Document, doc))
            {
                // UIA-08 : détacher l'adaptateur avant le
                // remplacement (levées natives du détachement
                // de l'ancien document, voir le peer).
                DebutRemplacementPilote(_innerBox);
                try
                {
                    // MAX-04 chemin Document : préparer la barre avant la pose,
                    // sinon double formatage.
                    if (DocumentEstGros(doc)) PreparerBarrePourGrosDocument(_innerBox, doc);
                    _innerBox.Document = doc;
                    documentRemplace = true;
                }
                catch (ArgumentException)
                {
                    // Document déjà hébergé par un autre RichTextBox : cloner
                    // (XamlPackage borné) et afficher le clone — poser le même
                    // FlowDocument sur deux contrôles ne lève plus. Repli si le
                    // clonage échoue : garder le document interne affiché,
                    // Document et le cache suivent le réel affiché.
                    FlowDocument? clone = ClonerDocumentBorne(doc);
                    bool clonePose = false;
                    if (clone != null)
                    {
                        try
                        {
                            _innerBox.Document = clone;
                            _documentInterne = true;
                            documentRemplace = true;
                            SetCurrentValue(DocumentProperty, clone);
                            clonePose = true;
                        }
                        catch (ArgumentException)
                        {
                            clonePose = false;
                        }
                    }
                    if (!clonePose)
                    {
                        // Le document affiché reste l'ancien :
                        // sa propriété ne change pas.
                        _documentInterne = proprieteAvant;
                        SetCurrentValue(DocumentProperty, _innerBox.Document);
                        nouveauTexte = LireTexteDocument(_innerBox.Document);
                    }
                }
                finally
                {
                    // Fenêtre fermée même si l'affectation lève
                    // autre chose qu'ArgumentException : une
                    // profondeur coincée > 0 tuerait les
                    // événements UIA pour toujours.
                    FinRemplacementPilote(_innerBox);
                }
            }
            // Cache alimenté après l'assignation réussie : avant, il
            // était posé avant l'assignation et restait faux si elle
            // levait.
            _texteCache = doc != null || effacement ? nouveauTexte : null;
            _styledCache = null;
            _markdownCache = null;
            ReconstruireCarteBords();
            texteChange = Text != nouveauTexte;
            // SetCurrentValue : Text est TwoWay par défaut, un SetValue
            // détruirait le Binding de l'app dès le premier Document
            // posé. La valeur effective change et la source liée reçoit
            // le nouveau texte.
            if (texteChange) SetCurrentValue(TextProperty, nouveauTexte);
        }
        finally
        {
            _isSyncing = false;
        }
        // Mutation imbriquee pendant la fenetre _isSyncing (setter
        // de Binding qui touche Document pendant la remontee de
        // Text) : InnerBox_TextChanged a invalide le cache au lieu
        // de synchroniser. On relit le champ et on adopte son texte
        // pour ne pas laisser Text/compteurs perimes.
        if (_texteCache == null && _innerBox != null)
        {
            string relu = LireTexteInner();
            if (Text != relu)
            {
                _isSyncing = true;
                try
                {
                    SetCurrentValue(TextProperty, relu);
                }
                finally
                {
                    _isSyncing = false;
                }
                texteChange = true;
            }
        }
        RefreshCounts();
        RefreshWatermark();
        if (MarkdownPreview) RendreApercu();
        PousserStyledTextSiLie();
        PousserMarkdownTextSiLie();
        if (texteChange) LeverTextChanged();
        else if (documentRemplace) LeverTextChanged(texteChange: false);
        if (_innerBox != null) PiegeMax04Noter(_innerBox, "finCallbackDocument");
    }

    // Clone borné d'un FlowDocument déjà hébergé : XamlPackage
    // Save/Load interne, plafond 20 Mo ; null si le Save/Load
    // échoue (l'appelant garde alors le document affiché). Le
    // package est produit par notre Save depuis un document
    // construit par l'app hôte (types déjà instanciés par elle),
    // jamais depuis le presse-papiers.
    private static FlowDocument? ClonerDocumentBorne(FlowDocument doc)
    {
        try
        {
            using var flux = new MemoryStream();
            new TextRange(doc.ContentStart, doc.ContentEnd)
                .Save(flux, DataFormats.XamlPackage);
            if (flux.Length > 20_000_000) return null;
            flux.Position = 0;
            var clone = new FlowDocument();
            new TextRange(clone.ContentStart, clone.ContentEnd)
                .Load(flux, DataFormats.XamlPackage);
            return clone;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static void OnMarkdownPreviewChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichTextBoxCustom c)
        {
            c.RefreshModeAffichage();
        }
    }

    private static void OnMarkdownBlockEditingEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Édition de bloc coupée pendant une édition en cours : on
        // confirme l'édition (le travail tapé n'est pas perdu),
        // comme IsReadOnly, puis l'aperçu redevient une lecture
        // (sélection et copie restent possibles).
        if (d is RichTextBoxCustom c && !c.MarkdownBlockEditingEnabled)
            c.TerminerEditionBloc(annuler: false);
    }

    // Coercition de Zoom : la valeur effective est toujours
    // bornée, sans SetCurrentValue réentrant dans le callback de
    // changement (l'ancien mécanisme redéclenchait OnZoomChanged
    // et, en Binding TwoWay, pouvait ping-ponguer avec une
    // source qui réécrit NaN). NaN (binding erroné) -> 1,0
    // (Compat.Borner(NaN) = NaN) ; ±Infini -> bornes (Clamp).
    private static object CoerceZoom(DependencyObject d, object baseValue)
    {
        double z = baseValue is double v ? v : 1.0;
        return double.IsNaN(z) ? 1.0 : Compat.Borner(z, 0.5, 3.0);
    }

    private static void OnZoomChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichTextBoxCustom c) c.RefreshZoom();
    }

    private static void OnIsReadOnlyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichTextBoxCustom c)
        {
            if (c._innerBox != null) c._innerBox.IsReadOnly = c.IsReadOnly;
            // Lecture seule activée pendant l'édition d'un bloc de
            // l'aperçu : on confirme l'édition en cours (le travail tapé
            // n'est pas perdu), puis l'aperçu redevient une lecture
            // seule.
            if (c.IsReadOnly) c.TerminerEditionBloc(annuler: false);
            // Barre d'outils : la lecture seule désactive la mise en
            // forme.
            c.RefreshEtatModeAffichage();
            c.RefreshBarreOutils();
        }
    }

    private static void OnSpellCheckChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichTextBoxCustom c && c._innerBox != null)
        {
            SpellCheck.SetIsEnabled(c._innerBox, c.SpellCheckEnabled);
        }
    }

    private static void OnUiLanguageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichTextBoxCustom c)
        {
            c.PlanifierRefreshLangueUi();
            // Mot du point badge dans la nouvelle langue.
            UiaHelper.LeverChangementStatutBadgeLangue(
                c, c.BadgeText, e.OldValue as string, e.NewValue as string);
        }
    }

    private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichTextBoxCustom c)
        {
            c.RefreshNeon();
        }
    }

    private static void OnBadgePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichTextBoxCustom c)
        {
            c.RefreshBadge();
            if (e.Property == BadgeTextProperty)
                UiaHelper.LeverChangementStatutBadge(c, e.OldValue as string, e.NewValue as string, c.UiLanguage);
        }
    }

    private static void OnToolbarPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is RichTextBoxCustom c)
        {
            // Les DPs ToolbarButton*/ToolbarDropDown* pilotent les
            // styles (couleurs des boutons, listes déroulantes) :
            // c'est le seul chemin qui les réapplique (v58, voir
            // AppliquerStylesBarre) ; RefreshBarreOutils ne pose
            // plus que les états de sélection, à chaque frappe.
            c.AppliquerStylesBarre();
            c.RefreshBarreOutils();
        }
    }

    #endregion

    #region Synchronisation texte / document

    /// <summary>
    /// Lit le texte brut du champ interne. Le RichTextBox ajoute
    /// toujours un retour à la ligne final (\r\n) : on l'enlève,
    /// sinon Text se terminerait par une ligne vide.
    /// </summary>
    private string LireTexteInner()
    {
        if (_texteCache != null) return _texteCache;
        string lu = LireTexteDocument(_innerBox?.Document);
        if (_innerBox != null)
        {
            _texteCache = lu;
            ReconstruireCarteBords();
        }
        return lu;
    }

    // Retours de ligne ramenes a \n : sert a comparer
    // Text et le texte du champ sans qu'un simple \r\n <-> \n
    // passe pour un changement de contenu.
    private static string NormaliserRetoursLigne(string texte)
        => texte.Replace("\r\n", "\n").Replace("\r", "\n");

    // Comparaison sans allocation, insensible aux retours de
    // ligne : même sémantique que NormaliserRetoursLigne des
    // deux côtés (\r\n, \n et \r comptent pour un retour), sans
    // créer les deux copies normalisées — 200 Ko chacune sur un
    // journal affiché, à chaque pose de Text.
    private static bool TextesEgauxARetoursPres(string a, string b)
    {
        int i = 0, j = 0;
        while (i < a.Length && j < b.Length)
        {
            char ca = a[i], cb = b[j];
            bool retourA = ca == '\r' || ca == '\n';
            bool retourB = cb == '\r' || cb == '\n';
            if (retourA && retourB)
            {
                i += ca == '\r' && i + 1 < a.Length && a[i + 1] == '\n' ? 2 : 1;
                j += cb == '\r' && j + 1 < b.Length && b[j + 1] == '\n' ? 2 : 1;
                continue;
            }
            if (ca != cb) return false;
            i++; j++;
        }
        return i == a.Length && j == b.Length;
    }

    // Suffixe d'ajout : si « nouveau » prolonge « ancien » (à
    // retours de ligne près), rend le suffixe brut de « nouveau
    // » après le préfixe commun. Sert au chemin d'ajout
    // incrémental de SyncTextToInner.
    private static bool EssayerSuffixeAjout(string ancien, string nouveau, out string suffixe)
    {
        suffixe = string.Empty;
        if (ancien.Length == 0) return false;
        // Préfixe ordinal exact : la marche à retours près
        // ci-dessous consommerait tout « ancien » et rendrait
        // le même suffixe — StartsWith vectorisé d'abord
        // (TXT-08 : 4 000 poses, marche O(n) par pose).
        if (nouveau.Length > ancien.Length
            && nouveau.StartsWith(ancien, StringComparison.Ordinal))
        {
            suffixe = nouveau[ancien.Length..];
            return suffixe.Length > 0;
        }
        int i = 0, j = 0;
        while (i < ancien.Length && j < nouveau.Length)
        {
            char ca = ancien[i], cb = nouveau[j];
            bool retourA = ca == '\r' || ca == '\n';
            bool retourB = cb == '\r' || cb == '\n';
            if (retourA && retourB)
            {
                i += ca == '\r' && i + 1 < ancien.Length && ancien[i + 1] == '\n' ? 2 : 1;
                j += cb == '\r' && j + 1 < nouveau.Length && nouveau[j + 1] == '\n' ? 2 : 1;
                continue;
            }
            if (ca != cb) return false;
            i++; j++;
        }
        if (i != ancien.Length || j >= nouveau.Length) return false;
        suffixe = nouveau[j..];
        return suffixe.Length > 0;
    }

    // Texte brut d'un document (meme lecture que LireTexteInner,
    // pour un document pas encore pose dans le champ interne).
    // Forme brute (lot correctif STY-07, journal 262) : deux
    // paragraphes sont joints par une ligne vide (\r\n\r\n),
    // comme le texte pose par Text (« a\r\n\r\nb ») — TextRange
    // ne met qu'un \r\n par fin de paragraphe, donc le meme
    // texte brut donne par Text, StyledText ou Document
    // rendait deux Text differents (28 vs 26 caracteres) et
    // des compteurs differents selon le chemin de pose. La
    // marche ci-dessous produit la forme brute : fin de
    // paragraphe = \r\n\r\n, LineBreak = \r\n, autres bords
    // triviaux = 0 ; le bord final est retire comme avant.
    // Element non trivial (liste, tableau, embarque...) :
    // repli sur la lecture TextRange historique, inchangee
    // pour ces documents. Les compteurs suivent Text
    // (RefreshCounts), donc la meme source partout.
    private static string LireTexteDocument(FlowDocument? doc)
    {
        if (doc == null) return string.Empty;
        string? brut = LireTexteBrut(doc);
        if (brut != null) return brut;
        string t = new TextRange(doc.ContentStart, doc.ContentEnd).Text;
        if (t.EndsWith("\r\n", StringComparison.Ordinal)) return t[..^2];
        if (t.EndsWith("\n", StringComparison.Ordinal)) return t[..^1];
        return t;
    }

    // Marche des symboles produisant la forme brute de
    // LireTexteDocument ; null si un element non trivial est
    // rencontre (l'appelant replie sur TextRange) ou si le
    // plafond de pas est depasse.
    private static string? LireTexteBrut(FlowDocument doc)
    {
        var sb = new StringBuilder();
        TextPointer pointeur = doc.ContentStart;
        const int PlafondPas = 4_000_000;
        for (int pas = 0; pas < PlafondPas; pas++)
        {
            TextPointerContext contexte =
                pointeur.GetPointerContext(LogicalDirection.Forward);
            if (contexte == TextPointerContext.None)
            {
                string t = sb.ToString();
                if (t.EndsWith("\r\n\r\n", StringComparison.Ordinal)) return t[..^4];
                if (t.EndsWith("\r\n", StringComparison.Ordinal)) return t[..^2];
                return t;
            }
            if (contexte == TextPointerContext.Text)
            {
                string run = pointeur.GetTextInRun(LogicalDirection.Forward);
                if (run.Length == 0) return null;
                sb.Append(run);
            }
            else
            {
                if (ContexteNonTrivial(pointeur, contexte, LogicalDirection.Forward))
                    return null;
                int bord = CharsContexteAvant(pointeur, contexte);
                if (bord == 4) sb.Append("\r\n\r\n");
                else if (bord == 2) sb.Append("\r\n");
            }
            TextPointer? suivant =
                pointeur.GetNextContextPosition(LogicalDirection.Forward);
            if (suivant == null) return null;
            pointeur = suivant;
        }
        return null;
    }

    // Texte brut entre deux pointeurs (fenetres de controle et
    // segment ajoute du splice) : meme production que
    // LireTexteBrut, bornee a [debut, fin). Null si la marche
    // sort des bornes ou rencontre un element non trivial.
    private static string? LireTexteBrutEntre(TextPointer debut, TextPointer fin)
    {
        var sb = new StringBuilder();
        TextPointer pointeur = debut;
        const int PlafondPas = 1_000_000;
        for (int pas = 0; pas < PlafondPas; pas++)
        {
            if (pointeur.CompareTo(fin) >= 0) return sb.ToString();
            TextPointerContext contexte =
                pointeur.GetPointerContext(LogicalDirection.Forward);
            if (contexte == TextPointerContext.None) return null;
            if (contexte == TextPointerContext.Text)
            {
                string run = pointeur.GetTextInRun(LogicalDirection.Forward);
                if (run.Length == 0) return null;
                TextPointer? suivantRun =
                    pointeur.GetNextContextPosition(LogicalDirection.Forward);
                if (suivantRun == null) return null;
                if (suivantRun.CompareTo(fin) <= 0)
                {
                    sb.Append(run);
                    pointeur = suivantRun;
                }
                else
                {
                    int symboles = pointeur.GetOffsetToPosition(fin);
                    if (symboles < 0 || symboles > run.Length) return null;
                    sb.Append(run, 0, symboles);
                    return sb.ToString();
                }
            }
            else
            {
                if (ContexteNonTrivial(pointeur, contexte, LogicalDirection.Forward))
                    return null;
                TextPointer? suivant =
                    pointeur.GetNextContextPosition(LogicalDirection.Forward);
                if (suivant == null || suivant.CompareTo(fin) > 0) return null;
                int bord = CharsContexteAvant(pointeur, contexte);
                if (bord == 4) sb.Append("\r\n\r\n");
                else if (bord == 2) sb.Append("\r\n");
                pointeur = suivant;
            }
        }
        return null;
    }

    // Splice vérifié du cache de texte : après un changement
    // unique du champ interne, le nouveau texte = préfixe du
    // cache + segment ajouté relu dans l'arbre + suffixe du
    // cache. Les offsets de TextChange sont en symboles : la
    // carte des bords (reconstruite à chaque lecture complète)
    // les convertit en caractères en O(log n) — debutChars et
    // supprimesChars sans marche O(n), et le total de symboles
    // vérifié borne les offsets. Le splice est interdit dès que
    // le document contient un élément dont GetTextInternal
    // produit des caractères hors du modèle
    // Paragraph-end = 4 / LineBreak = 2 en forme brute
    // (marqueurs de liste, \t de
    // cellule, éléments embarqués, BlockUIContainer,
    // AnchoredBlock, AccessText) : la carte tombe alors et la
    // lecture complète prend le relais. Deux fenêtres de
    // contrôle relues dans l'arbre (64 caractères avant et
    // après) épinglent l'offset : toute divergence retombe sur
    // la lecture complète.
    private bool EssayerSpliceTexte(
        ICollection<TextChange> changements,
        out string texte, out int offsetChars,
        out int supprimesChars, out int ajoutesChars)
    {
        texte = string.Empty;
        offsetChars = -1;
        supprimesChars = 0;
        ajoutesChars = 0;
        if (_texteCache == null || _innerBox == null) return false;
        if (!_spliceAutorise || _carteBords == null) return false;
        if (changements.Count != 1) return false;
        TextChange changement = null!;
        foreach (TextChange c in changements) changement = c;
        FlowDocument doc = _innerBox.Document;
        string ancien = _texteCache;
        // Espace document : le cache retire le retour final du
        // document (LireTexteDocument), mais les offsets de la carte
        // des bords comptent ce retour (fin de paragraphe = 2
        // caractères). Une insertion en fin de document (Offset
        // après le symbole de fin de paragraphe, ex. Selection.Text
        // à ContentEnd) donnait debutChars = cache.Length + 2 et un
        // suffixe négatif : le splice échouait à chaque frappe et
        // chaque frappe retombait sur lecture complète +
        // reconstruction de carte O(n), soit O(n²) sur 4 000 frappes
        // (gel TXT-08). Le splice travaille donc en espace document
        // (retour final inclus, longueur déduite de la carte des
        // bords vérifiée), puis retire le retour final comme
        // LireTexteDocument. Longueur de retour hors 0..2 = cache et
        // carte incohérents : repli lecture complète, comme avant.
        int caracteresDoc = CharsAvantSymboles(_totalSymbolesCache);
        int suffixeRetire = caracteresDoc - ancien.Length;
        // Forme brute (STY-07) : la fin de paragraphe finale
        // vaut 4 caractères (\r\n\r\n) en espace document.
        if (suffixeRetire < 0 || suffixeRetire > 4) return false;
        string ancienDoc = suffixeRetire switch
        {
            0 => ancien,
            4 => ancien + "\r\n\r\n",
            2 => ancien + "\r\n",
            1 => ancien + "\n",
            _ => string.Empty,
        };
        if (ancienDoc.Length == 0 && ancien.Length > 0) return false;
        if (changement.Offset < 0 || changement.Offset > _totalSymbolesCache
            || changement.RemovedLength < 0
            || changement.Offset + changement.RemovedLength > _totalSymbolesCache
            || changement.AddedLength < 0)
            return false;

        int debutChars = CharsAvantSymboles(changement.Offset);
        TextPointer? debut = PointerPourSymboles(doc, changement);
        if (debut == null) return false;
        // Vérification d'offset du pointeur de début (lot
        // correctif TXT-07, journal 263) : l'ancre du splice
        // précédent est un TextPointer vivant — une insertion
        // exactement à sa position le déplace selon sa
        // gravité, et les fenêtres de contrôle ne rattrapent
        // pas un début décalé quand le texte est homogène
        // (500 « x » : toute fenêtre de 64 « x » concorde).
        // Le segment relu partait alors un symbole trop loin
        // (le bord de fin de paragraphe relu comme segment
        // ajouté) et le cache gagnait un retour de ligne
        // fantôme (500 Redo : longueur 502). GetOffsetToPosition
        // est en O(log n) (arbre splay du TextContainer) :
        // tout début qui ne tombe pas exactement sur
        // l'offset du changement fait échouer le splice
        // (repli lecture complète, toujours correct).
        if (doc.ContentStart.GetOffsetToPosition(debut) != changement.Offset)
            return false;
        TextPointer? fin = debut.GetPositionAtOffset(
            changement.AddedLength, LogicalDirection.Forward);
        if (fin == null) return false;
        // Segment ajouté relu en forme brute (STY-07) : un
        // TextRange rendrait un seul \r\n par fin de
        // paragraphe, incohérent avec le cache.
        string? ajouteBrut = LireTexteBrutEntre(debut, fin);
        if (ajouteBrut == null) return false;
        string ajoute = ajouteBrut;

        // Bords du segment ajouté : marche bornée au segment ;
        // tout élément non trivial fait échouer le splice.
        if (!MarcherSegmentAjoute(debut, changement.AddedLength,
                out List<(int Symbole, int Delta)> bordsAjoutes))
            return false;
        // Cohérence segment relu / bords marches : la longueur
        // du segment relu doit égaler symboles ajoutés +
        // deltas de ses bords (même marche, deux lectures —
        // un désaccord nomme un début faux).
        int ajoutesAttendus = changement.AddedLength;
        foreach ((int _, int deltaBord) in bordsAjoutes) ajoutesAttendus += deltaBord;
        if (ajoute.Length != ajoutesAttendus) return false;

        int supprimes = changement.RemovedLength
            + SommeDeltasBords(changement.Offset,
                changement.Offset + changement.RemovedLength);
        int suffixeChars = ancienDoc.Length - debutChars - supprimes;
        if (supprimes < 0 || suffixeChars < 0) return false;
        int totalChars = debutChars + ajoute.Length + suffixeChars;

        // Fenêtre avant : le texte de l'arbre juste avant le
        // changement égale le cache au même endroit.
        int kAvant = Math.Min(64, debutChars);
        if (kAvant > 0)
        {
            TextPointer? debutFenetre = ReculerChars(debut, kAvant, out int recule);
            if (debutFenetre == null || recule != kAvant) return false;
            string? fenetre = LireTexteBrutEntre(debutFenetre, debut);
            if (fenetre == null) return false;
            if (!ancienDoc.AsSpan(debutChars - kAvant, kAvant).SequenceEqual(fenetre.AsSpan()))
                return false;
        }
        // Fenêtre après : idem juste après le segment ajouté,
        // en espace document (le retour final y est un texte
        // comme un autre, plus d'élagage spécial).
        TextPointer? finFenetre = AvancerChars(fin, 64, out int avance);
        if (finFenetre == null) return false;
        if (avance > 0)
        {
            string? fenetre = LireTexteBrutEntre(fin, finFenetre);
            if (fenetre == null || fenetre.Length != avance) return false;
            if (debutChars + supprimes + avance > ancienDoc.Length) return false;
            if (!ancienDoc.AsSpan(debutChars + supprimes, avance).SequenceEqual(fenetre.AsSpan()))
                return false;
        }

        string texteDoc = string.Concat(
            ancienDoc.AsSpan(0, debutChars).ToString(), ajoute,
            ancienDoc.AsSpan(debutChars + supprimes).ToString());
        if (texteDoc.Length != totalChars) return false;
        // Retour à l'espace cache : même retrait du retour
        // final que LireTexteDocument.
        texte = texteDoc.EndsWith("\r\n\r\n", StringComparison.Ordinal)
            ? texteDoc[..^4]
            : texteDoc.EndsWith("\r\n", StringComparison.Ordinal)
                ? texteDoc[..^2]
                : texteDoc.EndsWith("\n", StringComparison.Ordinal)
                    ? texteDoc[..^1]
                    : texteDoc;
        MettreAJourCarteBords(changement, bordsAjoutes);
        _texteCache = texte;
        // Ancre à gravité arrière (lot correctif TXT-07,
        // journal 263) : une insertion exactement à la
        // position de l'ancre (frappe/Redo séquentiels en fin
        // de document) ne la déplace pas — le prochain début
        // calculé depuis l'ancre tombe avant le texte inséré,
        // là où le changement le déclare. À gravité avant,
        // l'ancre glissait après le texte inséré et le
        // splice relisait le bord suivant comme segment.
        _ancreSplice = fin.GetPositionAtOffset(0, LogicalDirection.Backward) ?? fin;
        _ancreSpliceSymboles = changement.Offset + changement.AddedLength;
        _ancreSpliceDoc = doc;
        // Offsets rendus en espace cache : les compteurs
        // incrémentaux travaillent sur les textes cache (retour
        // final retiré). En espace document, une insertion en fin
        // donnait offset+supprimes > ancien.Length : le garde de
        // CompterMotsIncremental retombait sur le comptage complet
        // O(n) à chaque frappe en fin de document — le chemin chaud
        // de TXT-08. Conversion : la partie du changement qui tombe
        // dans le suffixe retiré (retour final) ne compte pas en
        // espace cache, et les ajoutés se déduisent des longueurs
        // pour garder l'équation exacte (les fenêtres de contrôle du
        // comptage incrémental vérifient ensuite l'alignement et
        // replient en comptage complet au moindre doute).
        int offsetCache = Math.Min(debutChars, ancien.Length);
        int chevauchement = Math.Max(0,
            Math.Min(debutChars + supprimes, ancienDoc.Length)
            - Math.Max(debutChars, ancien.Length));
        int supprimesCache = supprimes - chevauchement;
        int ajoutesCache = texte.Length - (ancien.Length - supprimesCache);
        if (ajoutesCache < 0)
        {
            offsetChars = -1;
            supprimesChars = 0;
            ajoutesChars = 0;
        }
        else
        {
            offsetChars = offsetCache;
            supprimesChars = supprimesCache;
            ajoutesChars = ajoutesCache;
        }
        return true;
    }

    // Élément dont GetTextInternal produit des caractères hors
    // du modèle Paragraph-end = 4 / LineBreak = 2 (forme
    // brute), autres bords = 0 :
    // marqueurs de liste (longueur variable), \t de fin de
    // cellule mono-paragraphe, espace d'élément embarqué,
    // \r\n de BlockUIContainer et d'AnchoredBlock, marqueur
    // AccessText. Le splice ne sait pas les compter : il
    // échoue et la lecture complète prend le relais.
    private static bool ContexteNonTrivial(
        TextPointer pointeur, TextPointerContext contexte, LogicalDirection direction)
    {
        if (contexte == TextPointerContext.EmbeddedElement) return true;
        // Patterns séparés (pas de or-pattern) : le scrutinee
        // DependencyObject n'est pas implicitement convertible
        // en TextElement, et AccessText n'est pas un TextElement
        // (CS0266/CS8121 avec le or-pattern mixte).
        DependencyObject? parent = pointeur.Parent;
        if (parent is ListItem || parent is List || parent is Table
            || parent is TableCell || parent is TableRow
            || parent is TableRowGroup || parent is AnchoredBlock
            || parent is BlockUIContainer || parent is AccessText)
            return true;
        DependencyObject? adjacent = pointeur.GetAdjacentElement(direction);
        return adjacent is ListItem || adjacent is List
            || adjacent is Table || adjacent is TableCell
            || adjacent is TableRow || adjacent is TableRowGroup
            || adjacent is AnchoredBlock || adjacent is BlockUIContainer
            || adjacent is AccessText;
    }

    private void InvaliderCarteBords()
    {
        _carteBords = null;
        _carteBordsPrefixe.Clear();
        _totalSymbolesCache = 0;
        _spliceAutorise = false;
        _ancreSplice = null;
        _ancreSpliceDoc = null;
    }

    // Marche complète des symboles (lecture complète seulement) :
    // remplit la carte des bords et le total de symboles
    // vérifié, ou interdit le splice si un élément non trivial
    // est rencontré (la carte reste invalidée).
    private void ReconstruireCarteBords()
    {
        InvaliderCarteBords();
        if (_innerBox == null) return;
        FlowDocument doc = _innerBox.Document;
        var bords = new List<(int Symbole, int Delta)>();
        var prefixe = new List<int>();
        int symboles = 0;
        int somme = 0;
        TextPointer pointeur = doc.ContentStart;
        const int PlafondPas = 4_000_000;
        for (int pas = 0; pas < PlafondPas; pas++)
        {
            TextPointerContext contexte =
                pointeur.GetPointerContext(LogicalDirection.Forward);
            if (contexte == TextPointerContext.None)
            {
                _carteBords = bords;
                _carteBordsPrefixe = prefixe;
                _totalSymbolesCache = symboles;
                _spliceAutorise = true;
                return;
            }
            if (contexte == TextPointerContext.Text)
            {
                int run = pointeur.GetTextRunLength(LogicalDirection.Forward);
                if (run <= 0) return;
                symboles += run;
            }
            else
            {
                if (ContexteNonTrivial(pointeur, contexte, LogicalDirection.Forward))
                    return;
                int delta = CharsContexteAvant(pointeur, contexte) - 1;
                somme += delta;
                bords.Add((symboles, delta));
                prefixe.Add(somme);
                symboles++;
            }
            TextPointer? suivant =
                pointeur.GetNextContextPosition(LogicalDirection.Forward);
            if (suivant == null) return;
            pointeur = suivant;
        }
        // Plafond dépassé : splice interdit (repli lecture complète).
    }

    // Caractères avant un offset symboles : symboles + somme des
    // deltas des bords strictement avant lui.
    private int CharsAvantSymboles(int symboles)
    {
        int idx = PremierBordDepuis(symboles);
        int somme = idx > 0 ? _carteBordsPrefixe[idx - 1] : 0;
        return symboles + somme;
    }

    private int SommeDeltasBords(int debutSymboles, int finSymboles)
    {
        int i0 = PremierBordDepuis(debutSymboles);
        int i1 = PremierBordDepuis(finSymboles);
        int s1 = i1 > 0 ? _carteBordsPrefixe[i1 - 1] : 0;
        int s0 = i0 > 0 ? _carteBordsPrefixe[i0 - 1] : 0;
        return s1 - s0;
    }

    // Index du premier bord de symbole >= « symboles ».
    private int PremierBordDepuis(int symboles)
    {
        List<(int Symbole, int Delta)> bords = _carteBords!;
        int bas = 0, haut = bords.Count;
        while (bas < haut)
        {
            int milieu = bas + (haut - bas) / 2;
            if (bords[milieu].Symbole < symboles) bas = milieu + 1;
            else haut = milieu;
        }
        return bas;
    }

    // Pointeur d'un offset symboles : depuis l'ancre du dernier
    // splice quand elle est dans le même document (frappe
    // séquentielle quasi O(1)), sinon depuis ContentStart.
    // L'offset de l'ancre est ajusté du changement courant :
    // un changement strictement avant l'ancre la décale de
    // (ajoutés - supprimés) ; un changement exactement à
    // l'ancre ne la décale pas (gravité arrière). Le début
    // obtenu est de toute façon vérifié par offset exact
    // dans EssayerSpliceTexte (lot correctif TXT-07,
    // journal 263) : les fenêtres de contrôle seules ne
    // rattrapent pas un début décalé sur texte homogène.
    private TextPointer? PointerPourSymboles(FlowDocument doc, TextChange changement)
    {
        int symboles = changement.Offset;
        if (_ancreSplice != null && ReferenceEquals(_ancreSpliceDoc, doc))
        {
            int ancreApres = _ancreSpliceSymboles
                + (changement.Offset < _ancreSpliceSymboles
                    ? changement.AddedLength - changement.RemovedLength
                    : 0);
            int delta = symboles - ancreApres;
            TextPointer? p = _ancreSplice.GetPositionAtOffset(
                delta, delta >= 0 ? LogicalDirection.Forward : LogicalDirection.Backward);
            if (p != null) return p;
        }
        return doc.ContentStart.GetPositionAtOffset(symboles, LogicalDirection.Forward);
    }

    // Bords du segment ajouté (positions locales) ; faux si un
    // élément non trivial y apparaît ou si la marche sort.
    private static bool MarcherSegmentAjoute(
        TextPointer debut, int symbolesAjoutes,
        out List<(int Symbole, int Delta)> bords)
    {
        bords = new List<(int Symbole, int Delta)>();
        TextPointer pointeur = debut;
        int restants = symbolesAjoutes;
        int local = 0;
        while (restants > 0)
        {
            TextPointerContext contexte =
                pointeur.GetPointerContext(LogicalDirection.Forward);
            if (contexte == TextPointerContext.None) return false;
            if (contexte == TextPointerContext.Text)
            {
                int run = pointeur.GetTextRunLength(LogicalDirection.Forward);
                int prendre = Math.Min(run, restants);
                if (prendre <= 0) return false;
                TextPointer? suivant = prendre == run
                    ? pointeur.GetNextContextPosition(LogicalDirection.Forward)
                    : pointeur.GetPositionAtOffset(prendre, LogicalDirection.Forward);
                if (suivant == null) return false;
                pointeur = suivant;
                local += prendre;
                restants -= prendre;
            }
            else
            {
                if (ContexteNonTrivial(pointeur, contexte, LogicalDirection.Forward))
                    return false;
                bords.Add((local, CharsContexteAvant(pointeur, contexte) - 1));
                TextPointer? suivant =
                    pointeur.GetNextContextPosition(LogicalDirection.Forward);
                if (suivant == null) return false;
                pointeur = suivant;
                local++;
                restants--;
            }
        }
        return true;
    }

    // Mise à jour incrémentale de la carte après un splice
    // vérifié : bords supprimés retirés, bords ajoutés insérés,
    // bords suivants décalés, sommes préfixes recalculées à
    // partir du point de changement (entiers seulement).
    private void MettreAJourCarteBords(
        TextChange changement, List<(int Symbole, int Delta)> bordsAjoutes)
    {
        int i0 = PremierBordDepuis(changement.Offset);
        int i1 = PremierBordDepuis(changement.Offset + changement.RemovedLength);
        _totalSymbolesCache = FusionnerBordsCarte(
            _carteBords!, _carteBordsPrefixe, i0, i1,
            changement.Offset, changement.RemovedLength,
            changement.AddedLength, bordsAjoutes, _totalSymbolesCache);
    }

    // Fusion pure des bords d'un splice vérifié (SEC-40
    // A2/B, 2026-12-06) : retire les bords [i0, i1), décale
    // les suivants, insère les bords ajoutés en UN
    // InsertRange par liste, recalcule les sommes préfixes
    // depuis i0. Rend le nouveau total de symboles. L'ancien
    // code insérait les bords ajoutés un par un à i0 :
    // chaque Insert déplace toute la queue déjà insérée,
    // soit O(N²/2) déplacements pour N bords ajoutés —
    // 2 000 000 de bords (500 000 paragraphes collés, le
    // RTF \par-lourd de SEC-40 A2) = ~2×10^12 déplacements
    // par liste, des minutes de gel dans notre propre
    // TextChanged avant même le formatage natif. Ici :
    // O(N + queue), un seul déplacement de queue par liste.
    // Fonction pure (listes et entiers), testée en console
    // à 2 000 000 de bords.
    internal static int FusionnerBordsCarte(
        List<(int Symbole, int Delta)> bords, List<int> prefixe,
        int i0, int i1, int offset, int supprimes, int ajoutes,
        List<(int Symbole, int Delta)> bordsAjoutes, int totalSymboles)
    {
        int decalage = ajoutes - supprimes;
        bords.RemoveRange(i0, i1 - i0);
        prefixe.RemoveRange(i0, i1 - i0);
        for (int i = i0; i < bords.Count; i++)
            bords[i] = (bords[i].Symbole + decalage, bords[i].Delta);
        if (bordsAjoutes.Count > 0)
        {
            var transformes = new List<(int Symbole, int Delta)>(bordsAjoutes.Count);
            foreach ((int symbole, int delta) in bordsAjoutes)
                transformes.Add((offset + symbole, delta));
            bords.InsertRange(i0, transformes);
            prefixe.InsertRange(i0, new int[bordsAjoutes.Count]);
        }
        int somme = i0 > 0 ? prefixe[i0 - 1] : 0;
        for (int i = i0; i < bords.Count; i++)
        {
            somme += bords[i].Delta;
            prefixe[i] = somme;
        }
        return totalSymboles + decalage;
    }

    // Caractères d'un contexte non-texte en marche avant, en
    // forme brute (lot correctif STY-07, journal 262) : fin
    // de paragraphe vaut 4 (\r\n\r\n, ligne vide entre
    // paragraphes), LineBreak vaut 2 (\r\n), tout autre bord
    // trivial vaut 0. La carte des bords, le splice et
    // LireTexteDocument comptent tous dans cette forme.
    private static int CharsContexteAvant(TextPointer pointeur, TextPointerContext contexte)
    {
        if (contexte == TextPointerContext.ElementEnd
            && pointeur.Parent is Paragraph) return 4;
        if (contexte == TextPointerContext.ElementStart
            && pointeur.GetAdjacentElement(LogicalDirection.Forward) is LineBreak) return 2;
        return 0;
    }

    // Idem en marche arrière : miroir exact de la marche
    // avant (2026-12-05, TXT-08 — l'ancien miroir comptait
    // le début de paragraphe et la fin de LineBreak, soit
    // les symboles qui ne produisent aucun caractère : la
    // fenêtre arrière franchissant une fin de paragraphe
    // comptait 0 pour le \r\n relu, sa longueur ne collait
    // plus et le splice échouait). Franchir en arrière une
    // fin de paragraphe ou un début de LineBreak traverse
    // les 2 caractères que ces symboles produisent.
    private static int CharsContexteArriere(TextPointer pointeur, TextPointerContext contexte)
    {
        // Miroir de la marche avant en forme brute : fin de
        // paragraphe franchie en arrière = 4 caractères.
        if (contexte == TextPointerContext.ElementEnd
            && pointeur.GetAdjacentElement(LogicalDirection.Backward) is Paragraph) return 4;
        if (contexte == TextPointerContext.ElementStart
            && pointeur.GetAdjacentElement(LogicalDirection.Backward) is LineBreak) return 2;
        return 0;
    }

    // Avance d'au plus « maxChars » caractères (fenêtre de
    // contrôle) ; rend le nombre de caractères réellement
    // traversés (moins à la fin du document).
    private static TextPointer? AvancerChars(
        TextPointer depart, int maxChars, out int chars)
    {
        chars = 0;
        TextPointer pointeur = depart;
        while (chars < maxChars)
        {
            TextPointerContext contexte =
                pointeur.GetPointerContext(LogicalDirection.Forward);
            if (contexte == TextPointerContext.None) break;
            if (contexte == TextPointerContext.Text)
            {
                int run = pointeur.GetTextRunLength(LogicalDirection.Forward);
                int prendre = Math.Min(run, maxChars - chars);
                TextPointer? suivant = prendre == run
                    ? pointeur.GetNextContextPosition(LogicalDirection.Forward)
                    : pointeur.GetPositionAtOffset(prendre, LogicalDirection.Forward);
                if (suivant == null) return null;
                pointeur = suivant;
                chars += prendre;
            }
            else
            {
                if (ContexteNonTrivial(pointeur, contexte, LogicalDirection.Forward)) return null;
                int bord = CharsContexteAvant(pointeur, contexte);
                if (chars + bord > maxChars) break;
                TextPointer? suivant =
                    pointeur.GetNextContextPosition(LogicalDirection.Forward);
                if (suivant == null) return null;
                pointeur = suivant;
                chars += bord;
            }
        }
        return pointeur;
    }

    // Recule d'au plus « maxChars » caractères (fenêtre de
    // contrôle avant le changement).
    private static TextPointer? ReculerChars(
        TextPointer depart, int maxChars, out int chars)
    {
        chars = 0;
        TextPointer pointeur = depart;
        while (chars < maxChars)
        {
            TextPointerContext contexte =
                pointeur.GetPointerContext(LogicalDirection.Backward);
            if (contexte == TextPointerContext.None) break;
            if (contexte == TextPointerContext.Text)
            {
                int run = pointeur.GetTextRunLength(LogicalDirection.Backward);
                int prendre = Math.Min(run, maxChars - chars);
                TextPointer? suivant = prendre == run
                    ? pointeur.GetNextContextPosition(LogicalDirection.Backward)
                    : pointeur.GetPositionAtOffset(-prendre, LogicalDirection.Backward);
                if (suivant == null) return null;
                pointeur = suivant;
                chars += prendre;
            }
            else
            {
                if (ContexteNonTrivial(pointeur, contexte, LogicalDirection.Backward)) return null;
                int bord = CharsContexteArriere(pointeur, contexte);
                if (chars + bord > maxChars) break;
                TextPointer? suivant =
                    pointeur.GetNextContextPosition(LogicalDirection.Backward);
                if (suivant == null) return null;
                pointeur = suivant;
                chars += bord;
            }
        }
        return pointeur;
    }

    /// <summary>
    /// Copie Text dans le champ interne (si différent). Appelé quand
    /// Text change en code et au chargement du template. Remplace le
    /// contenu : la mise en forme est perdue (c'est le contrat de
    /// Text, comme sur un TextBox) — mais seulement si le texte
    /// diffère vraiment : poser le même texte, à
    /// retours de ligne près, conserve le document et son
    /// historique Undo/Redo. Une pose différente est une unité
    /// Undo (TXT-07) : l'historique survit quand le document
    /// appartient au contrôle.
    /// </summary>
    // Rend vrai si les compteurs ont deja ete recalcules sur
    // ce chemin (audit C, 2026-12-05 : OnTextChanged
    // recomptait les mots une deuxieme fois apres le
    // remplacement complet et l'ajout incremental).
    private bool SyncTextToInner()
    {
        EntrerFenetrePose();
        try { return SyncTextToInnerInterne(); }
        finally { SortirFenetrePose(); }
    }

    private bool SyncTextToInnerInterne()
    {
        if (_isSyncing || _innerBox == null) return false;
        string texte = Text ?? string.Empty;
        // Pose du même texte (à retours de ligne près) : on ne
        // remplace PAS le document — le remplacer détruirait
        // l'historique Undo/Redo du champ pour rien. Un Binding
        // TwoWay qui re-pousse le texte avec d'autres retours (\n au
        // lieu de \r\n) ne coûte donc plus l'annulation. TextChanged
        // reste levé par OnTextChanged : seule la destruction du
        // document est évitée. Les bornes de blocs de l'aperçu sont
        // recalculées sur le nouveau Text (RendreApercu), et une
        // édition de bloc en cours est abandonnée comme pour toute
        // pose externe (ses bornes ne correspondent plus).
        string actuel = LireTexteInner();
        // Comparaison ordinale d'abord : le cas courant (même texte
        // au caractère près) évite les deux normalisations
        // (allocations) ; la comparaison à retours près ne sert
        // qu'au re-push TwoWay en \n contre \r\n (W10). Prolongement
        // strict : si le nouveau texte prolonge l'ancien au
        // caractère près, ils ne peuvent pas être égaux à retours
        // près (le suffixe ajoute au moins un jeton normalisé, la
        // garde !EndsWith('\r') exclut la paire \r\n à la frontière)
        // — StartsWith vectorisé remplace la marche caractère par
        // caractère O(n) à chaque pose.
        bool prolongeStrict = texte.Length > actuel.Length
            && !actuel.EndsWith("\r", StringComparison.Ordinal)
            && texte.StartsWith(actuel, StringComparison.Ordinal);
        if (actuel == texte
            || (!prolongeStrict && TextesEgauxARetoursPres(actuel, texte)))
        {
            if (_editionEnCours)
            {
                _editionEnCours = false;
                _editeurBloc = null;
            }
            if (MarkdownPreview) RendreApercu();
            return false;
        }
        // Le texte change vraiment : la position de recherche
        // memorisee ne veut plus rien dire (audit C,
        // 2026-12-05 : le remplacement complet de Document ne
        // passait pas par _positionRecherche = -1, FindNext
        // repartait d'un offset de l'ancien texte).
        _positionRecherche = -1;
        // Text vient de changer de l'extérieur pendant l'édition
        // d'un bloc de l'aperçu : les bornes du bloc ne
        // correspondent plus au nouveau texte, l'édition en cours
        // est abandonnée (le changement externe gagne) et l'aperçu
        // est re-rendu plus bas.
        bool editionAbandonnee = _editionEnCours;
        if (_editionEnCours)
        {
            _editionEnCours = false;
            _editeurBloc = null;
        }
        // Ajout incrémental : si le nouveau texte prolonge l'ancien
        // et que le document interne est encore le texte brut posé
        // ici, on étend le Run existant au lieu de remplacer le
        // document. Remplacer reformatait tout le texte à chaque
        // pose ; étendre le Run ne reformate que la queue ajoutée.
        // Changements assumés sur ce chemin : l'instance Document
        // est conservée et le curseur n'est plus réinitialisé par
        // une pose qui ne fait qu'ajouter à la fin. Dès qu'il existe
        // un historique Undo/Redo ou une mise en forme, le
        // remplacement complet ci-dessous s'applique comme avant.
        if (EssayerAjoutIncremental(texte, editionAbandonnee))
        {
            RefreshWatermark();
            if (MarkdownPreview) RendreApercu();
            return true;
        }
        _isSyncing = true;
        try
        {
            // Gros texte : même préparation que l'aperçu
            // (un seul formatage au premier affichage).
            if (texte.Length > 50000)
                PreparerBarrePourGrosDocument(_innerBox, texteEntrant: texte);
            DebutRemplacementPilote(_innerBox);
            try
            {
                // Remplacement de CONTENU en place : poser un texte
                // différent est UNE unité Undo et l'historique survit —
                // parité TextRange.Text natif (l'UndoManager vit sur le
                // conteneur de texte, pas sur l'instance FlowDocument).
                // Remplacer l'instance perdait tout l'historique (Undo après
                // A/AB/ABC rendait « AB » au lieu de revenir dans
                // l'historique). Document consommateur : jamais muté,
                // l'instance est remplacée comme avant (parité
                // RichTextBox.Document =).
                if (_documentInterne)
                {
                    FlowDocument document = _innerBox.Document;
                    // Pose initiale (TXT-07) : la première
                    // synchronisation établit la base — elle
                    // n'est pas enregistrée dans l'historique
                    // (IsUndoEnabled basculé le temps du
                    // remplacement, valeur précédente
                    // restaurée). Les poses différentes
                    // ultérieures restent une unité Undo
                    // chacune, historique préservé.
                    // Base vierge (HORM-15) : la première pose
                    // sur un document encore vide et sans
                    // historique établit la base, comme la
                    // pose d'avant template — le moment du
                    // template est un détail d'implémentation,
                    // pas un contrat visible : poser le texte
                    // initial dans Loaded ne doit pas le
                    // rendre annulable alors que le poser en
                    // XAML ne l'est pas. Dès qu'un historique
                    // existe, toute pose différente est une
                    // unité Undo (contrat TXT-07 inchangé).
                    bool documentVierge =
                        actuel.TrimEnd('\r', '\n').Length == 0
                        && !_innerBox.CanUndo && !_innerBox.CanRedo;
                    bool poseInitiale = !_premiereSynchronisationFaite
                        || documentVierge;
                    bool undoAvant = _innerBox.IsUndoEnabled;
                    if (poseInitiale) _innerBox.IsUndoEnabled = false;
                    _innerBox.BeginChange();
                    try
                    {
                        document.Blocks.Clear();
                        document.Blocks.Add(new Paragraph(new Run(texte)));
                    }
                    finally
                    {
                        _innerBox.EndChange();
                        if (poseInitiale) _innerBox.IsUndoEnabled = undoAvant;
                    }
                    // La sélection de l'ancien contenu ne
                    // survit pas au remplacement (TXT-07 R) :
                    // ses pointeurs suivaient le changement
                    // et restaient non vides sur le nouveau
                    // texte. Curseur au début, comme un
                    // remplacement d'instance.
                    _innerBox.CaretPosition =
                        document.ContentStart.GetInsertionPosition(LogicalDirection.Forward)
                        ?? document.ContentStart;
                }
                else
                {
                    _innerBox.Document = new FlowDocument(new Paragraph(new Run(texte)));
                    _documentInterne = true;
                }
            }
            finally
            {
                FinRemplacementPilote(_innerBox);
            }
            _documentTexteBrut = true;
            _texteCache = texte;
            _styledCache = null;
            _markdownCache = null;
            _positionRecherche = -1;
            ReconstruireCarteBords();
        }
        finally
        {
            _isSyncing = false;
        }
        // Le document interne vient d'etre remplace : Document suit
        // (sinon la propriete pointerait sur l'ancien document).
        // OnDocumentChanged voit la meme instance et ne fait rien.
        // SetCurrentValue : un Binding sur Document survit.
        SetCurrentValue(DocumentProperty, _innerBox.Document);
        // Nouvelle instance de document : carte de recherche
        // perimee (audit C, 2026-12-05 ; LeverTextChanged
        // couvre la pose externe, pas l'appel depuis
        // OnApplyTemplate).
        InvaliderCarteRecherche();
        RefreshCounts();
        RefreshWatermark();
        // En aperçu, le rendu suit Text.
        if (MarkdownPreview) RendreApercu();
        PousserStyledTextSiLie();
        PousserMarkdownTextSiLie();
        return true;
    }

    // Ajout incrémental : étend le Run du document texte brut
    // quand le nouveau Text prolonge l'ancien. Conditions
    // strictes : document posé par SyncTextToInner et intact
    // (_documentTexteBrut), forme 1 paragraphe / 1 Run.
    // L'insertion est une vraie édition (FUZZ-04, run 87032df :
    // IsUndoEnabled=false rendait la pose externe non annulable
    // — Undo après Text = départ + « AJOUT » ne restaurait rien)
    // : elle crée une unité Undo, l'historique est préservé, et
    // les ajouts suivants restent incrémentaux (le journal de
    // 200 Ko du round 3 ne repaie pas un remplacement complet à
    // chaque ligne).
    private bool EssayerAjoutIncremental(string texte, bool editionAbandonnee = false)
    {
        if (_innerBox == null || !_documentTexteBrut) return false;
        FlowDocument doc = _innerBox.Document;
        if (doc.Blocks.Count != 1) return false;
        if (doc.Blocks.FirstBlock is not Paragraph paragraphe) return false;
        if (paragraphe.Inlines.Count != 1) return false;
        if (paragraphe.Inlines.FirstInline is not Run run) return false;
        // Le texte courant vient du cache quand il est valide
        // (même contenu que run.Text sur ce chemin : document
        // texte brut intact) — run.Text reconstruisait la
        // chaîne complète à chaque pose.
        string ancien = _texteCache ?? run.Text;
        if (!EssayerSuffixeAjout(ancien, texte, out string suffixe)) return false;
        // Carte des bords capturée avant insertion (TXT-08,
        // journal 105 : 19 133 ms pour 4 000 poses, attendu
        // < 15 000) : le handler imbriqué invalide la carte
        // pendant InsertTextInRun, et ReconstruireCarteBords
        // marchait ensuite tout le document à chaque pose —
        // marche par nœuds de texte (GetNextContextPosition)
        // dont le nombre de pas croît avec les insertions,
        // soit un coût par pose croissant avec le document.
        // L'ajout est du texte pur dans le Run existant :
        // aucun bord nouveau, les bords au point d'insertion
        // et après décalent de suffixe.Length symboles, le
        // total aussi — exactement le résultat de la marche,
        // en O(bords). Le préfixe est copié (InvaliderCarteBords
        // le vide) ; la liste des bords survit (référence
        // seulement mise à null). Carte absente ou marche
        // d'après-Run non triviale : repli marche complète.
        List<(int Symbole, int Delta)>? bordsAvant =
            _spliceAutorise ? _carteBords : null;
        List<int>? prefixeAvant = bordsAvant != null
            ? new List<int>(_carteBordsPrefixe) : null;
        int totalAvant = _totalSymbolesCache;
        int symbolesInsertion = -1;
        if (bordsAvant != null)
        {
            int apres = CompterSymbolesApres(run.ContentEnd, doc.ContentEnd);
            if (apres >= 0) symbolesInsertion = totalAvant - apres;
        }
        // UIA-08 : insertion pilotée par le contrôle —
        // adaptateur détaché avant, une seule levée par
        // LeverTextChanged (le natif lèverait aussi, et
        // l'aperçu re-rendu lèverait la sienne).
        DebutRemplacementPilote(_innerBox);
        _isSyncing = true;
        try
        {
            // InsertTextInRun plutot que run.Text += : aucun
            // aller-retour par la chaine complete (run.Text allouait
            // O(n) par pose), et les retours du suffixe restent des
            // caracteres du Run (TextRange.Text les scinderait en
            // paragraphes, ce qui casserait la forme 1 Run).
            run.ContentEnd.InsertTextInRun(suffixe);
        }
        finally
        {
            _isSyncing = false;
            FinRemplacementPilote(_innerBox);
        }
        _texteCache = texte;
        _styledCache = null;
        _markdownCache = null;
        if (bordsAvant != null && prefixeAvant != null && symbolesInsertion >= 0)
        {
            for (int i = 0; i < bordsAvant.Count; i++)
            {
                if (bordsAvant[i].Symbole >= symbolesInsertion)
                    bordsAvant[i] = (bordsAvant[i].Symbole + suffixe.Length, bordsAvant[i].Delta);
            }
            _carteBords = bordsAvant;
            _carteBordsPrefixe.Clear();
            _carteBordsPrefixe.AddRange(prefixeAvant);
            _totalSymbolesCache = totalAvant + suffixe.Length;
            _spliceAutorise = true;
            // L'ancre du dernier splice pointe dans l'ancien
            // espace symboles : invalidée, le prochain splice
            // repart de ContentStart (fenêtres de contrôle
            // inchangées, repli lecture complète au doute).
            _ancreSplice = null;
            _ancreSpliceDoc = null;
        }
        else
        {
            ReconstruireCarteBords();
        }
        // Le document reste le texte brut (un Run etendu) :
        // InnerBox_TextChanged imbrique a pu retomber
        // _documentTexteBrut pendant l'insertion.
        _documentTexteBrut = true;
        // Même instance : OnDocumentChanged ne fait rien, mais
        // la pose garde le même contrat que le remplacement.
        SetCurrentValue(DocumentProperty, _innerBox.Document);
        // Compteurs par delta sur la fenêtre (dernier
        // caractère + suffixe) au lieu du comptage complet
        // O(n) par pose (TXT-08) : même fenêtre que
        // CompterMotsIncremental, base = WordCount courant
        // (invariant : compteurs appliqués à chaque pose).
        // Édition de bloc abandonnée : WordCount porte le
        // compte provisoire du bloc, pas celui de « ancien »
        // — comptage complet, comme avant.
        if (editionAbandonnee) RefreshCounts();
        else AppliquerCompteursAjout(ancien, texte, suffixe);
        PousserStyledTextSiLie();
        PousserMarkdownTextSiLie();
        return true;
    }

    // Symboles entre deux pointeurs (marche bornée, contextes
    // triviaux seulement) : sert à situer le point
    // d'insertion de l'ajout incrémental dans l'espace
    // symboles de la carte des bords. -1 = contexte non
    // trivial ou borne dépassée (repli marche complète).
    private static int CompterSymbolesApres(TextPointer debut, TextPointer fin)
    {
        int symboles = 0;
        TextPointer pointeur = debut;
        for (int pas = 0; pas < 10000; pas++)
        {
            if (pointeur.CompareTo(fin) >= 0) return symboles;
            TextPointerContext contexte =
                pointeur.GetPointerContext(LogicalDirection.Forward);
            if (contexte == TextPointerContext.None) return symboles;
            if (contexte == TextPointerContext.Text)
            {
                int run = pointeur.GetTextRunLength(LogicalDirection.Forward);
                if (run <= 0) return -1;
                symboles += run;
            }
            else
            {
                if (ContexteNonTrivial(pointeur, contexte, LogicalDirection.Forward))
                    return -1;
                symboles++;
            }
            TextPointer? suivant =
                pointeur.GetNextContextPosition(LogicalDirection.Forward);
            if (suivant == null) return -1;
            pointeur = suivant;
        }
        return -1;
    }

    // Compteurs après un ajout de suffixe en fin de texte :
    // CharacterCount = longueur, WordCount par delta sur la
    // fenêtre (dernier caractère de l'ancien texte +
    // suffixe) — l'état « dans un mot » à la frontière ne
    // dépend que de ce dernier caractère, donc le delta de
    // fenêtre égale le delta du comptage complet.
    private void AppliquerCompteursAjout(string ancien, string texte, string suffixe)
    {
        CharacterCount = texte.Length;
        string gauche = ancien.Length > 0 ? ancien[^1..] : string.Empty;
        int delta = CompterMots(gauche + suffixe) - CompterMots(gauche);
        int mots = WordCount + delta;
        WordCount = mots >= 0 ? mots : CompterMots(texte);
        RefreshStatusBar();
    }

    private void InnerBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        // Le document a changé : l'ancienne position de recherche ne
        // veut plus rien dire. Capturee pour la branche
        // mise-en-forme-seule, qui la restaure (audit C, 2026-12-05
        // : gras/couleur ne doit pas faire repartir FindNext du
        // debut, le texte n'a pas bouge).
        int positionAvant = _positionRecherche;
        _positionRecherche = -1;
        if (_isSyncing)
        {
            // Changement imbrique pendant une fenetre de synchronisation
            // : un vrai changement de contenu (Changes non vide) venu
            // d'un setter de Binding ou d'un handler pendant
            // SetCurrentValue(Text) ne doit pas laisser le cache perime
            // — on l'invalide, l'appelant relit. L'evenement de
            // remplacement de Document (UndoAction.Clear, zero
            // changement, RichTextBox.cs:435-448) garde le cache que
            // l'appelant pose lui-meme.
            if (e.Changes.Count > 0)
            {
                // Formatage seul imbriqué : un handler consommateur qui
                // applique du gras pendant un SetCurrentValue imbriqué
                // perdait la position de recherche (FindNext repartait du
                // curseur). Même verdict que le chemin principal : texte
                // relu identique au cache = formatage seul (une scission de
                // Run compte des symboles en AddedLength, le texte relu fait
                // foi), la position est restaurée — la carte, elle, reste
                // invalidée (les symboles ont bougé).
                string? texteAvantSync = _texteCache;
                _texteCache = null;
                _styledCache = null;
                _markdownCache = null;
                InvaliderCarteBords();
                // Mutation imbriquée (formatage inclus) : la
                // carte de recherche et le cache pointeur P1
                // sont périmés même sous synchronisation —
                // sans cette invalidation, PointerVersIndex
                // réutilisait un pointeur d'avant la scission
                // de Run (TXT-05).
                InvaliderCarteRecherche();
                _documentTexteBrut = false;
                if (positionAvant >= 0 && texteAvantSync != null && _innerBox != null)
                {
                    string reluSync = LireTexteInner();
                    if (string.Equals(reluSync.TrimEnd('\r', '\n'),
                            texteAvantSync.TrimEnd('\r', '\n'), StringComparison.Ordinal))
                        _positionRecherche = positionAvant;
                }
            }
            return;
        }
        // Édition ou mise en forme par l'utilisateur : le document
        // n'est plus le texte brut intact.
        _documentTexteBrut = false;
        // Une édition réelle établit aussi la base (TXT-07) :
        // aucune pose externe ultérieure ne sera traitée
        // comme pose initiale non enregistrée.
        _premiereSynchronisationFaite = true;

        // Changement de mise en forme seulement (gras, couleur...) :
        // aucun caractère ajouté ni retiré, le texte est identique.
        // Avant : chaque application de format relisait tout le
        // document (TextRange.Text), recomptait les mots et
        // renormalisait les retours de ligne, deux fois. Ici : seuls
        // les états de la barre suivent la mise en forme, et
        // TextChanged part comme avant (l'app observe le document).
        // Remplacement de Document hors synchronisation : le setter
        // RichTextBox.Document leve TextChanged avec
        // UndoAction.Clear et zero changement
        // (RichTextBox.cs:435-448). Nos poses passent sous
        // _isSyncing, mais un template consommateur peut poser
        // PART_InnerBox.Document en code : sans cette branche, Text,
        // le cache et les compteurs restaient sur l'ancien document.
        if (e.Changes.Count == 0 && e.UndoAction == UndoAction.Clear)
        {
            _documentTexteBrut = false;
            // Document posé directement sur la boîte interne
            // par un template consommateur : instance
            // étrangère, jamais mutée en place (TXT-07).
            _documentInterne = false;
            _texteCache = null;
            _styledCache = null;
            _markdownCache = null;
            string relu = LireTexteInner();
            _isSyncing = true;
            try
            {
                if (Text != relu) SetCurrentValue(TextProperty, relu);
            }
            finally
            {
                _isSyncing = false;
            }
            SetCurrentValue(DocumentProperty, _innerBox!.Document);
            // Document posé directement sur la boîte interne
            // (template consommateur) : l'adaptateur pointe
            // l'ancien conteneur — le détacher pour que les
            // lectures suivantes relisent le nouveau document
            // (les levées natives du détachement, pendant le
            // setter du consommateur, sont la parité base).
            RichTextBoxCustomAutomationPeer.RafraichirAdaptateurSiPerime(_innerBox!);
            InvaliderCarteRecherche();
            RefreshCounts();
            RefreshWatermark();
            RefreshBarreOutils();
            if (MarkdownPreview) RendreApercu();
            PousserStyledTextSiLie();
            PousserMarkdownTextSiLie();
            LeverTextChanged();
            return;
        }

        bool texteModifie = false;
        foreach (TextChange changement in e.Changes)
        {
            if (changement.AddedLength > 0 || changement.RemovedLength > 0)
            {
                texteModifie = true;
                break;
            }
        }
        if (!texteModifie)
        {
            // Le texte ne bouge pas, la vue stylée si (gras,
            // couleur...) : cache invalidé et remontée.
            _styledCache = null;
            _markdownCache = null;
            _positionRecherche = positionAvant;
            RefreshBarreOutils();
            PousserStyledTextSiLie();
            PousserMarkdownTextSiLie();
            LeverTextChanged(texteChange: false);
            return;
        }

        // Mutation du champ interne pendant l'edition d'un bloc :
        // Undo()/Selection en code pendant l'aperçu. Les bornes du
        // bloc et la base des compteurs provisoires ne valent plus :
        // on abandonne l'edition (le re-rendu plus bas remplace le
        // document d'aperçu) et les compteurs repartent en comptage
        // complet (anciensMots est le provisoire du bloc, pas celui
        // de Text).
        bool editionInterrompue = _editionEnCours;
        if (editionInterrompue)
        {
            _editionEnCours = false;
            _editeurBloc = null;
        }
        // Le document a muté (splice ou relecture, formatage
        // par scission de Run inclus) : la vue stylée est à
        // recalculer, remontée en fin de chemin.
        _styledCache = null;
        _markdownCache = null;

        string ancienTexte = Text ?? string.Empty;
        int anciensMots = WordCount;
        // Texte après changement : splice vérifié sur le cache quand
        // le changement est unique (frappe, collage simple,
        // Undo/Redo simple) — on ne relit en chaine que le segment
        // ajouté et deux fenêtres de contrôle, au lieu de marcher
        // tout l'arbre des symboles en TextRange.Text complet (la
        // marche de verification des symboles reste O(n), sans
        // allocation de chaine). Repli : lecture complète, toujours
        // juste. Les offsets caractères du splice alimentent aussi
        // les compteurs incrémentaux (les offsets de TextChange sont
        // en symboles, pas en caractères : l'ancien appel les
        // passait tels quels et le comptage incrémental retombait
        // toujours sur le comptage complet).
        string t;
        int offsetChars, supprimesChars, ajoutesChars;
        if (EssayerSpliceTexte(e.Changes, out string splice,
                out offsetChars, out supprimesChars, out ajoutesChars))
        {
            t = splice;
        }
        else
        {
            _texteCache = null;
            InvaliderCarteBords();
            t = LireTexteInner();
            offsetChars = -1;
        }
        _isSyncing = true;
        try
        {
            // Le texte vient du champ : on le recopie dans Text (la
            // garde empêche OnTextChanged de le recopier en retour).
            // SetCurrentValue : la frappe remonte dans la source du
            // Binding TwoWay sans détruire le Binding (un SetValue le
            // remplacerait par une valeur locale dès la première
            // lettre). OnTextChanged ne recompte plus les mots sur cette
            // pose interne : les compteurs incrémentaux ci-dessous s'en
            // chargent.
            if (ancienTexte != t) SetCurrentValue(TextProperty, t);
            RefreshWatermark();
        }
        finally
        {
            _isSyncing = false;
        }
        // Mutation imbriquee pendant la remontee du Binding : le
        // cache a ete invalide par le handler imbrique, t est
        // perime. Le document gagne : on adopte son texte relu et
        // les compteurs repartent en comptage complet.
        if (_texteCache == null)
        {
            string relu = LireTexteInner();
            if (relu != t)
            {
                _isSyncing = true;
                try
                {
                    SetCurrentValue(TextProperty, relu);
                }
                finally
                {
                    _isSyncing = false;
                }
                t = relu;
                offsetChars = -1;
            }
        }
        if (editionInterrompue) offsetChars = -1;
        // Formatage seul passé par le chemin « texte modifié »
        // (TXT-05, run 0f2d321) : TextChange.AddedLength compte
        // des SYMBOLES — scinder un Run (Gras sur une partie)
        // ajoute ElementEnd/ElementStart, donc texteModifie
        // valait vrai alors qu'aucun caractère n'a bougé. La
        // position de recherche était perdue et FindNext
        // repartait du début (occurrence 10 re-trouvée au lieu
        // de 50). Le texte relu fait foi : identique à
        // l'ancien = formatage seul, la position est restaurée
        // et LeverTextChanged(texteChange: false) ré-aligne la
        // version d'occurrence sur la carte invalidée.
        bool formatageSeul = t == ancienTexte;
        if (formatageSeul) _positionRecherche = positionAvant;
        // Réconciliation : si la source du Binding TwoWay a
        // transformé la valeur pendant la remontée (setter qui
        // réécrit, ex. : tout en majuscules), Text diffère du
        // champ — la source gagne, le champ est resynchronisé.
        // Frappe normale : Text == champ (comparaison ordinale
        // d'abord, v58), aucun effet, le curseur ne bouge pas.
        // Comparaison à retours de ligne près : une
        // source qui ne change que \r\n <-> \n ne resynchronise
        // pas et ne coûte pas l'Undo ; les mots sont les mêmes,
        // seul le nombre de caractères suit Text.
        string texteActuel = Text ?? string.Empty;
        if (texteActuel == t
            || TextesEgauxARetoursPres(texteActuel, t))
        {
            // Texte inchange (mise en forme passee par le splice) :
            // compteurs deja exacts, on evite les comparaisons O(n) du
            // delta.
            if (t != ancienTexte)
            {
                AppliquerCompteursIncremental(ancienTexte, t, anciensMots,
                    offsetChars, supprimesChars, ajoutesChars);
            }
        }
        else
        {
            SyncTextToInner();
        }
        RefreshBarreOutils();
        if (MarkdownPreview) RendreApercu();
        PousserStyledTextSiLie();
        PousserMarkdownTextSiLie();
        LeverTextChanged(texteChange: !formatageSeul);
    }

    // Compteurs après une frappe : CharacterCount suit Text
    // (longueur, O(1)) ; WordCount se calcule par delta sur la
    // fenêtre du changement unique (CompterMotsIncremental) au
    // lieu de recompter tout le document. Changement multiple ou
    // delta inapplicable (offsets incohérents) : repli sur le
    // comptage complet, toujours juste.
    private void AppliquerCompteursIncremental(
        string ancienTexte, string nouveauTexte, int anciensMots,
        int offsetChars, int supprimesChars, int ajoutesChars)
    {
        // offsetChars < 0 : pas de splice vérifié (changement
        // multiple ou repli) — comptage complet.
        int mots = offsetChars >= 0
            ? CompterMotsIncremental(
                ancienTexte, nouveauTexte, anciensMots,
                offsetChars, supprimesChars, ajoutesChars)
            : -1;
        CharacterCount = (Text ?? string.Empty).Length;
        WordCount = mots >= 0 ? mots : CompterMots(nouveauTexte);
        RefreshStatusBar();
    }

    // Nombre de mots après un changement unique : seuls les mots
    // de la fenêtre touchée sont recomptés. La fenêtre inclut un
    // caractère de contexte de chaque côté : un mot coupé par la
    // fenêtre y compte pour un, comme dans le texte complet,
    // donc le delta est exact (les fusions/séparations de mots
    // aux bords sont couvertes). Retourne -1 si le changement ne
    // colle pas aux deux textes (longueurs, préfixe/suffixe,
    // caractères de contexte) : l'appelant retombe alors sur le
    // comptage complet.
    private static int CompterMotsIncremental(
        string ancien, string nouveau, int anciensMots,
        int offset, int supprimes, int ajoutes)
    {
        if (offset < 0 || supprimes < 0 || ajoutes < 0) return -1;
        if (offset + supprimes > ancien.Length) return -1;
        if (offset + ajoutes > nouveau.Length) return -1;
        if (ancien.Length - supprimes + ajoutes != nouveau.Length) return -1;
        // Préfixe et suffixe inchangés, vérifiés par fenêtres
        // bornées autour du changement (audit 2026-12-05,
        // équipe 3) : les offsets viennent du splice vérifié
        // (fenêtres arbre/cache de 64 caractères) et l'équation
        // de longueurs ci-dessus est exacte ; comparer tout le
        // préfixe/suffixe coûtait O(n) par frappe. 64 caractères
        // de chaque côté épinglent l'alignement pour le delta de
        // mots ; en cas de divergence, repli comptage complet.
        int prefixeDebut = Math.Max(0, offset - 64);
        if (string.Compare(ancien, prefixeDebut, nouveau, prefixeDebut,
                offset - prefixeDebut, StringComparison.Ordinal) != 0)
            return -1;
        int suffixeAncien = ancien.Length - (offset + supprimes);
        int suffixeNouveau = nouveau.Length - (offset + ajoutes);
        if (suffixeAncien != suffixeNouveau) return -1;
        int suffixeFenetre = Math.Min(64, suffixeAncien);
        if (string.Compare(ancien, offset + supprimes, nouveau, offset + ajoutes,
                suffixeFenetre, StringComparison.Ordinal) != 0)
            return -1;
        int gauche = offset > 0 ? offset - 1 : offset;
        int ancienneFin = offset + supprimes;
        int nouvelleFin = offset + ajoutes;
        int ancienneFenetreFin = ancienneFin < ancien.Length ? ancienneFin + 1 : ancienneFin;
        int nouvelleFenetreFin = nouvelleFin < nouveau.Length ? nouvelleFin + 1 : nouvelleFin;
        string fenetreAncienne = ancien[gauche..ancienneFenetreFin];
        string fenetreNouvelle = nouveau[gauche..nouvelleFenetreFin];
        int mots = anciensMots
            - CompterMots(fenetreAncienne)
            + CompterMots(fenetreNouvelle);
        return mots >= 0 ? mots : -1;
    }

    private void InnerBox_SelectionChanged(object sender, RoutedEventArgs e)
    {
        RefreshBarreOutils();
        LeverSelectionChanged();
    }

    // Levées des événements CLR du contrôle : un seul endroit
    // par événement, gardé par SilentUpdate. Pendant un scope
    // silencieux (chargement d'une fiche, pose en code), les
    // valeurs et les Bindings circulent mais les handlers de
    // l'app ne sont pas déclenchés. Hors scope — frappe, clics,
    // poses normales — tout part comme avant. La synchronisation
    // interne (compteurs, aperçu, barre d'outils) n'est jamais
    // retenue : seul l'événement l'est. Invalide la cartographie
    // de recherche : a appeler a chaque remplacement d'instance
    // de document (interne ou aperçu) et a chaque mutation du
    // document d'aperçu, pas seulement via LeverTextChanged —
    // les segments gardent des TextPointer dans l'ancien
    // document, et Selection.Select avec des pointeurs d'un
    // autre conteneur leve ArgumentException (ValidateAndThrow,
    // TextSelection.cs) ou tombe sur des pointeurs morts.
    private void InvaliderCarteRecherche()
    {
        _carteVersion++;
        // Cache pointeur P1 : aucun pointeur d'une carte
        // périmée ne survit à l'invalidation (défense en
        // profondeur — la clé de version le rejetait déjà,
        // mais un pointeur gardé après une scission de Run
        // non invalidée résolvait des positions décalées).
        _pointeurResolu = null;
        _versionPointeurResolu = -1;
        _documentPointeurResolu = null;
    }

    // Fenêtre de remplacement piloté (UIA-08, round 5) : pendant
    // un remplacement de Document (ou une mutation de plage)
    // piloté par le contrôle, l'adaptateur natif est détaché et
    // ne doit pas être recréé — une recréation au milieu du
    // remplacement (lecture client pendant le layout)
    // réabonnerait l'adaptateur au conteneur pendant que les
    // propriétés héritées retombent/fluent, et chaque
    // TextContainer.Changed lèverait un TextChanged UIA natif.
    // Les levées UIA demandées pendant la fenêtre sont
    // accumulées et levées une seule fois à la fermeture, par
    // le mécanisme coalescé existant. Les levées CLR
    // (TextChanged) ne sont pas touchées : elles partent comme
    // avant, hors fenêtre, par LeverTextChanged.
    private int _remplacementPiloteProfondeur;
    private bool _uiaTexteEnAttente;
    private bool _uiaSelectionEnAttente;

    internal bool RemplacementPiloteEnCours => _remplacementPiloteProfondeur > 0;

    private void DebutRemplacementPilote(Controls.RichTextBox boite)
    {
        _remplacementPiloteProfondeur++;
        RichTextBoxCustomAutomationPeer.DetacherAdaptateurAvantRemplacement(boite);
    }

    private void FinRemplacementPilote(Controls.RichTextBox boite)
    {
        RichTextBoxCustomAutomationPeer.RafraichirAdaptateurSiPerime(boite);
        // Le document de la boîte vient d'être remplacé :
        // les enfants promus doivent suivre (UIA-08).
        RichTextBoxCustomAutomationPeer.InvaliderCachesEnfants(boite, this);
        if (--_remplacementPiloteProfondeur > 0) return;
        _remplacementPiloteProfondeur = 0;
        if (_uiaTexteEnAttente)
        {
            _uiaTexteEnAttente = false;
            LeverEvenementUiaSiNonCouvert(AutomationEvents.TextPatternOnTextChanged);
        }
        if (_uiaSelectionEnAttente)
        {
            _uiaSelectionEnAttente = false;
            LeverEvenementUiaSiNonCouvert(AutomationEvents.TextPatternOnTextSelectionChanged);
        }
    }

    private void LeverTextChanged(bool texteChange = true)
    {
        // Mise en forme seule (texteChange=false) : le texte
        // ne bouge pas, mais les SYMBOLES bougent — appliquer
        // Gras à une partie de Run scinde le Run
        // (ElementEnd/ElementStart, 2 symboles par scission).
        // La carte et le cache pointeur P1, clés sur
        // _carteVersion, résolvaient alors des pointeurs
        // décalés de 2 caractères par scission franchie
        // (re-vérification 2026-12-06, P1 majeur : FindNext
        // sélectionnait « bcde » au lieu du motif). La carte
        // est donc invalidée aussi sur formatage seul ; les
        // pointeurs d'occurrence restent valides (positions
        // logiques suivies par le conteneur, indices
        // caractères inchangés), on ré-aligne leur version
        // pour que FindNext continue après l'occurrence
        // formatée au lieu de la re-trouver.
        InvaliderCarteRecherche();
        // Enfants UIA promus (liens, éléments embarqués) :
        // le changement peut ajouter ou retirer des peers
        // texte (remplacement de Document, collage riche,
        // lien posé sur du texte existant) — caches
        // réinitialisés avant la levée UIA ci-dessous pour
        // que les clients relisent l'arbre frais (UIA-08).
        RichTextBoxCustomAutomationPeer.InvaliderCachesEnfants(BoiteActiveUIA, this);
        if (!texteChange && _versionOccurrenceRecherche >= 0)
            _versionOccurrenceRecherche = _carteVersion;
        // Armement au curseur seul (journal 289, FMT-07) : la
        // levée « formatage seul » née de l'application armée
        // est retenue — aucun caractère existant n'a changé,
        // le prochain texte tapé lèvera le vrai TextChanged.
        // Un changement de texte (texteChange=true), même
        // imbriqué pendant l'armement, n'est jamais retenu.
        bool armementFantome = !texteChange && _armementCurseurProfondeur > 0;
        if (!armementFantome && !SilentUpdate.IsSilent)
            TextChanged?.Invoke(this, EventArgs.Empty);
        // Accessibilité (UIA) : le texte du document a changé. Le
        // TextAdaptor natif lève déjà TextPatternOnTextChanged sur
        // chaque changement du conteneur (TextAdaptor.cs:316) et son
        // peer de boîte est agrégé sur celui-ci (EventsSource) :
        // lever aussi ici doublait chaque frappe pour les lecteurs
        // d'écran. On ne lève donc que quand l'adaptateur ne couvre
        // pas le conteneur actif (remplacement de Document,
        // adaptateur pas encore créé) — les cas où aucun événement
        // natif ne part.
        if (!armementFantome)
            LeverEvenementUiaSiNonCouvert(AutomationEvents.TextPatternOnTextChanged);
    }

    private void LeverSelectionChanged()
    {
        if (!SilentUpdate.IsSilent) SelectionChanged?.Invoke(this, EventArgs.Empty);
        // Accessibilité (UIA) : la sélection du document a
        // changé. Même déduplication que LeverTextChanged :
        // l'adaptateur natif lève déjà l'événement
        // (TextAdaptor.cs:324), en plus du relais hérité de
        // TextBoxBase (parité RichTextBox de base) ; notre
        // levée ne sert que quand l'adaptateur ne couvre pas.
        LeverEvenementUiaSiNonCouvert(AutomationEvents.TextPatternOnTextSelectionChanged);
    }

    // Une seule levée UIA texte par changement logique
    // (UIA-08, round 5). Mécanisme compté des 7 levées pour
    // une pose de Text : le setter RichTextBox.Document
    // détache l'ancien FlowDocument de l'arbre logique
    // (RemoveLogicalChild, RichTextBox.cs:385) — chaque
    // propriété héritée qui retombe à son défaut sur
    // l'ancien document lève TextContainer.Changed, et
    // l'adaptateur encore abonné à l'ancien conteneur
    // levait TextPatternOnTextChanged à chaque propriété
    // (6 levées natives), plus la nôtre. La coalescence
    // Background ci-dessous ne coalesçait que NOS levées.
    // Correctif racine : DetacherAdaptateurAvantRemplacement
    // détache l'adaptateur AVANT chaque affectation de
    // Document et chaque mutation de plage pilotée par le
    // contrôle — pendant le remplacement, aucun adaptateur
    // ne lève ; il ne reste que notre levée, coalescée par
    // cycle Dispatcher (RaiseAutomationEvent n'est pas
    // virtuel, sources WPF : la coalescence vit dans nos
    // points de levée). Quand l'adaptateur couvre
    // (frappe : conteneur inchangé, adaptateur recréé par
    // la lecture client), le natif lève seul, une fois par
    // bloc de changement — inchangé.
    private bool _uiaTextePlanifie;
    private bool _uiaSelectionPlanifiee;

    private void LeverEvenementUiaSiNonCouvert(AutomationEvents evenement)
    {
        if (!AutomationPeer.ListenerExists(evenement)) return;
        if (RemplacementPiloteEnCours)
        {
            if (evenement == AutomationEvents.TextPatternOnTextChanged)
                _uiaTexteEnAttente = true;
            else
                _uiaSelectionEnAttente = true;
            return;
        }
        if (UIElementAutomationPeer.CreatePeerForElement(this)
            is not RichTextBoxCustomAutomationPeer peer) return;
        peer.LierBoites();
        if (RichTextBoxCustomAutomationPeer.AdaptateurCouvreEvenements(BoiteActiveUIA, peer))
            return;
        bool texte = evenement == AutomationEvents.TextPatternOnTextChanged;
        if (texte ? _uiaTextePlanifie : _uiaSelectionPlanifiee) return;
        if (texte) _uiaTextePlanifie = true; else _uiaSelectionPlanifiee = true;
        Dispatcher.BeginInvoke(
            System.Windows.Threading.DispatcherPriority.Background,
            new Action(() =>
            {
                if (texte) _uiaTextePlanifie = false; else _uiaSelectionPlanifiee = false;
                if (AutomationPeer.ListenerExists(evenement))
                    UiaHelper.LeverEvenementConnecteUia(peer, evenement, differerSiPorteFermee: false);
            }));
    }

    /// <summary>
    /// Recalcule WordCount / CharacterCount depuis Text. Mots = blocs
    /// séparés par des espaces (tirets et apostrophes gardés dans le
    /// mot, comme dans Word) ; caractères = longueur du texte.
    /// </summary>
    private void RefreshCounts() => AppliquerCompteurs(Text ?? string.Empty);

    // Pose WordCount / CharacterCount depuis un texte donne et
    // rafraichit la barre de statut. RefreshCounts l'appelle
    // avec Text ; pendant l'edition d'un bloc de l'apercu, on
    // l'appelle avec le texte provisoire (bloc en cours de
    // frappe splicé dans Text) pour que les compteurs suivent en
    // direct, sans toucher Text avant la confirmation.
    private void AppliquerCompteurs(string texte)
    {
        CharacterCount = texte.Length;
        WordCount = CompterMots(texte);
        RefreshStatusBar();
    }

    // Mots = blocs separes par un blanc Unicode
    // (char.IsWhiteSpace : espace, tabulation, retours,
    // U+00A0/U+202F de la ponctuation francaise, U+000B,
    // U+0085, U+2000-U+200A, U+3000...). Audit C,
    // 2026-12-05 : l'ancienne liste fermee comptait
    // "a\u2009b" (espace fine) pour un seul mot ; IsWhiteSpace
    // couvre les memes cas qu'avant plus les autres blancs.
    private static int CompterMots(string texte)
    {
        int mots = 0;
        bool dansMot = false;
        foreach (char ch in texte)
        {
            bool separateur = char.IsWhiteSpace(ch);
            if (!separateur && !dansMot)
            {
                mots++;
                dansMot = true;
            }
            else if (separateur)
            {
                dansMot = false;
            }
        }
        return mots;
    }

    // Texte provisoire pendant l'edition d'un bloc : la source en
    // cours de frappe remplace l'ancienne aux bornes du bloc
    // (meme splice que TerminerEditionBloc a la confirmation, donc
    // les compteurs provisoires sont exactement ceux d'apres
    // confirmation). Bornes invalides (Text change de l'exterieur)
    // ou nouveau bloc laisse blanc : le texte actuel, tel quel.
    private static string TexteAvecEditionBloc(
        string texteActuel, int debut, int longueur, string prefixe, string texteEdite)
    {
        if (debut < 0 || longueur < 0 || debut + longueur > texteActuel.Length)
            return texteActuel;
        if (longueur == 0 && string.IsNullOrWhiteSpace(texteEdite))
            return texteActuel;
        return texteActuel[..debut] + prefixe + texteEdite
            + texteActuel[(debut + longueur)..];
    }

    // Compteurs provisoires pendant l'édition d'un bloc : même
    // résultat que
    // AppliquerCompteurs(TexteAvecEditionBloc(...)), mais par
    // delta sur la fenêtre du bloc au lieu de recopier et
    // recompter tout le document à chaque touche. baseMots /
    // baseCaracteres = compteurs de texte au début de l'édition
    // (Text ne change pas pendant l'édition). Mêmes gardes que
    // TexteAvecEditionBloc : bornes invalides ou nouveau bloc
    // laissé blanc = compteurs de base, tels quels.
    private static (int Mots, int Caracteres) CompteursEditionBloc(
        string texte, int baseMots, int baseCaracteres,
        int debut, int longueur, string prefixe, string texteEdite)
    {
        if (debut < 0 || longueur < 0 || debut + longueur > texte.Length)
            return (baseMots, baseCaracteres);
        if (longueur == 0 && string.IsNullOrWhiteSpace(texteEdite))
            return (baseMots, baseCaracteres);
        int caracteres = baseCaracteres - longueur + prefixe.Length + texteEdite.Length;
        int gauche = debut > 0 ? debut - 1 : debut;
        int ancienneFin = debut + longueur;
        int ancienneFenetreFin = ancienneFin < texte.Length ? ancienneFin + 1 : ancienneFin;
        string fenetreAncienne = texte[gauche..ancienneFenetreFin];
        var fenetreNouvelle = new StringBuilder();
        if (debut > 0) fenetreNouvelle.Append(texte[debut - 1]);
        fenetreNouvelle.Append(prefixe);
        fenetreNouvelle.Append(texteEdite);
        if (ancienneFin < texte.Length) fenetreNouvelle.Append(texte[ancienneFin]);
        int mots = baseMots
            - CompterMots(fenetreAncienne)
            + CompterMots(fenetreNouvelle.ToString());
        return (mots >= 0 ? mots : baseMots, caracteres);
    }

    // Retours de ligne du texte édité dans un bloc ramenés au
    // style de la référence : le champ d'édition (TextBox) rend
    // toujours \r\n, alors que la source du bloc peut être en \n
    // (texte posé en XAML/code). Sans ça, un bloc multi-lignes
    // confirmé sans changement paraissait modifié (\r\n contre
    // \n) : TextChanged partait pour rien et le bloc était
    // réécrit dans l'autre style. Référence en \r\n (ou nouveau
    // bloc dans un texte en \r\n) : le \r\n du champ est gardé ;
    // sinon \r\n et \r deviennent \n.
    private static string NormaliserRetoursEdition(string texteEdite, string reference)
    {
        if (Compat.Contient(reference, "\r\n", StringComparison.Ordinal)) return texteEdite;
        return texteEdite.Replace("\r\n", "\n").Replace("\r", "\n");
    }

    /// <summary>
    /// Watermark visible seulement quand le document est vide ET qu'on
    /// n'est pas en aperçu Markdown (l'aperçu montre le document rendu,
    /// un texte d'aide par-dessus n'aurait pas de sens).
    /// </summary>
    private void RefreshWatermark()
    {
        if (_watermark == null) return;
        Visibility visibilite = (string.IsNullOrEmpty(Text) && !MarkdownPreview)
            ? Visibility.Visible
            : Visibility.Collapsed;
        // Pose seulement si ça change : RefreshWatermark part à
        // chaque frappe, une pose identique invalide pour rien.
        if (_watermark.Visibility != visibilite) _watermark.Visibility = visibilite;
    }

    /// <summary>
    /// Bascule édition / aperçu : en aperçu, on re-rend le document
    /// depuis le texte source (la visibilité des deux zones est gérée
    /// par un trigger du template sur MarkdownPreview).
    /// </summary>
    private void RefreshModeAffichage()
    {
        EntrerFenetrePose();
        try { RefreshModeAffichageInterne(); }
        finally { SortirFenetrePose(); }
    }

    private void RefreshModeAffichageInterne()
    {
        // Bascule pendant l'édition d'un bloc : on confirme
        // l'édition d'abord, le travail tapé n'est pas perdu.
        if (_editionEnCours) TerminerEditionBloc(annuler: false);
        // Le sens du cache MarkdownText change avec le mode
        // (en aperçu : la source Text ; hors aperçu : la
        // forme canonique du document) : sans invalidation,
        // la bascule servait la valeur de l'autre mode —
        // au retour en aperçu, la forme canonique périmée
        // au lieu de la source (STY-16, journal 266). On
        // invalide après la confirmation d'édition (la
        // source confirmée est finale) et on remonte la
        // valeur recalculée aux consommateurs liés.
        _markdownCache = null;
        // Conversion aperçu-depuis-riche (STY-25) : voir les
        // champs _apercuDepuisRiche. À l'entrée, la source
        // canonique du document riche remplace Text (sous
        // _isSyncing : le champ interne garde le document
        // riche, seul le DP Text porte la source, comme en
        // mode aperçu ordinaire). À la sortie sans
        // modification de source, Text redevient le texte
        // brut du document riche.
        if (MarkdownPreview && !_apercuDepuisRiche
            && !_documentTexteBrut && _innerBox != null)
        {
            string source = MarkdownSerializer.Serialize(
                StyledTextFlowDocument.LireModele(_innerBox.Document));
            _sourceApercuEntree = source;
            _apercuDepuisRiche = true;
            // TXT-12 (push 240) : la conversion ne lève
            // TextChanged que si la valeur Text change
            // vraiment. Document riche dont la forme
            // canonique égale le texte brut (ex. un
            // paragraphe nu) : SetCurrentValue est un
            // no-op, lever quand même comptait un
            // changement fantôme (même précédent que la
            // confirmation de bloc sans changement,
            // TerminerEditionBloc). Source différente
            // (tableau, styles) : la valeur Text change
            // de représentation, une levée, comme une
            // pose externe qui change la DP.
            bool sourceChange = !string.Equals(
                Text ?? string.Empty, source,
                StringComparison.Ordinal);
            _isSyncing = true;
            try { SetCurrentValue(TextProperty, source); }
            finally { _isSyncing = false; }
            if (sourceChange) LeverTextChanged(texteChange: true);
        }
        else if (!MarkdownPreview && _apercuDepuisRiche)
        {
            bool sourceIntacte = string.Equals(
                Text ?? string.Empty, _sourceApercuEntree,
                StringComparison.Ordinal);
            _apercuDepuisRiche = false;
            _sourceApercuEntree = null;
            if (sourceIntacte)
            {
                // TXT-12 (push 240) : symétrique de
                // l'entrée — restauration du texte brut
                // sans levée quand il égale déjà la source
                // (aller-retour sans aucun changement de
                // valeur : aucune levée CLR, contrat
                // TXT-12). Brut différent de la source :
                // la valeur Text change, une levée.
                string texteBrut = LireTexteInner();
                bool brutChange = !string.Equals(
                    Text ?? string.Empty, texteBrut,
                    StringComparison.Ordinal);
                _isSyncing = true;
                try { SetCurrentValue(TextProperty, texteBrut); }
                finally { _isSyncing = false; }
                if (brutChange) LeverTextChanged(texteChange: true);
            }
        }
        PousserMarkdownTextSiLie();
        // Source et aperçu ne partagent pas les mêmes offsets de
        // recherche (la source porte les marqueurs Markdown, le
        // rendu non) : la position mémorisée repart de zéro.
        _positionRecherche = -1;
        // Retour en source sur un gros texte : l'éditeur
        // redevient visible et serait remesuré en deux
        // passes (voir PreparerBarrePourGrosDocument).
        if (!MarkdownPreview && _innerBox != null && (Text?.Length ?? 0) > 50000)
            PreparerBarrePourGrosDocument(_innerBox);
        // Cache-hit strict de bascule (push 259, MAX-04) :
        // même instance de document rendu + même source,
        // aucun rendu à venir — les enfants UIA promus
        // sont déjà ceux du document servi, un
        // ResetChildrenCache synchrone paierait une marche
        // client doublée. Capturé avant RendreApercu ;
        // dès qu'un rendu a eu lieu (instance changée) ou
        // au retour source, le reset gardé s'applique.
        FlowDocument? docApercuAvantBascule = _previewBox?.Document;
        bool cacheHitStrictBascule = MarkdownPreview
            && _previewBox != null
            && !_editionEnCours && !_apercuEditionTouchee
            && _apercuDocCache != null
            && ReferenceEquals(_previewBox.Document, _apercuDocCache)
            && string.Equals(Text ?? string.Empty, _apercuSourceCache,
                StringComparison.Ordinal);
        RendreApercu();
        bool renduBascule = !ReferenceEquals(
            docApercuAvantBascule, _previewBox?.Document);
        // Bascule Source <-> Apercu : compteurs et barre de statut
        // reposes (v54, lot J — visibles et justes dans les deux
        // modes, barre d'outils affichee ou non).
        RefreshCounts();
        RefreshWatermark();
        // Bascule Source ⇄ Aperçu : on referme les popups de la
        // barre et on (dés)active les boutons de mise en forme
        // (seule la bascule reste active, voir
        // RefreshEtatModeAffichage).
        FermerPopupsCouleur();
        if (_popupRecherche != null) _popupRecherche.IsOpen = false;
        RefreshEtatModeAffichage();
        RefreshBarreOutils();
        // Accessibilité (UIA) : le document servi par le motif
        // Text vient de changer de boîte (source <-> rendu) —
        // les enfants promus (liens) et les plages des clients
        // doivent être relus. Sans ça, l'arbre UIA gardait les
        // liens de l'autre document jusqu'à la prochaine
        // invalidation visuelle (audit UIA 2026-12-05,
        // équipe C). Gardé : un échec UIA ne doit jamais
        // empêcher la bascule d'affichage.
        try
        {
            if (UIElementAutomationPeer.FromElement(this)
                is RichTextBoxCustomAutomationPeer peerUia)
            {
                // Reset gardé (push 259) : auditeur structure
                // présent ET enfants peer matérialisés ET pas
                // cache-hit strict sans rendu ; sinon
                // invalidation paresseuse (ChildrenValid
                // =false), la prochaine lecture reconstruit.
                RichTextBoxCustomAutomationPeer
                    .InvaliderCacheEnfantsBascule(peerUia,
                        changementDocument: !MarkdownPreview
                            || renduBascule
                            || !cacheHitStrictBascule);
                // Re-vérification 2026-12-05 (UIA-08) : bascule
                // pendant une édition de bloc modifiée —
                // TerminerEditionBloc ci-dessus a déjà planifié
                // la levée coalescée (Background) via
                // LeverTextChanged ; lever aussi ici en direct
                // donnait 2 TextChanged UIA pour un seul
                // changement logique. La levée planifiée suffit
                // (elle part après le re-rendu de l'aperçu).
                if (!_uiaTextePlanifie
                    && AutomationPeer.ListenerExists(AutomationEvents.TextPatternOnTextChanged))
                    UiaHelper.LeverEvenementConnecteUia(peerUia, AutomationEvents.TextPatternOnTextChanged, differerSiPorteFermee: false);
                if (!_uiaSelectionPlanifiee
                    && AutomationPeer.ListenerExists(AutomationEvents.TextPatternOnTextSelectionChanged))
                    UiaHelper.LeverEvenementConnecteUia(peerUia, AutomationEvents.TextPatternOnTextSelectionChanged, differerSiPorteFermee: false);
            }
        }
        catch
        {
        }
    }

    /// <summary>Applique le zoom (ScaleTransform sur la zone d'édition : éditeur + aperçu).</summary>
    private void RefreshZoom()
    {
        // Le zoom change les rectangles : le paragraphe memorise
        // comme visible par la recherche ne l'est peut-etre plus.
        _ameneParagrapheVisible = false;
        if (_editorGrid == null) return;
        _editorGrid.LayoutTransform = Math.Abs(Zoom - 1.0) < 0.001
            ? null
            : new ScaleTransform(Zoom, Zoom);
    }

    #endregion

    #region Aperçu Markdown éditable (v54)

    /// <summary>
    /// Re-rend l'aperçu Markdown depuis Text et reconstruit la
    /// correspondance bloc rendu ↔ source (bornes de chaque bloc
    /// dans Text). La position de défilement de l'aperçu est
    /// conservée : après l'édition d'un bloc au milieu d'un long
    /// document, on ne repart pas en haut.
    /// </summary>
    // Entonnoir unique des liens de la surface du contrôle.
    // Handled = true toujours : la librairie possède la
    // politique de liens dans sa surface (un hôte
    // Frame/NavigationWindow ne navigue jamais à sa place).
    // Séquence : (1) validation de l'URL au clic — échec =
    // rien d'autre (pas de LinkClicked, pas d'ouverture) ;
    // (2) copies Uri + libellé borné ; (3) levée de
    // LinkClicked ; (4) ouverture du navigateur seulement si
    // Handled est resté faux. Si un handler LinkClicked lève,
    // l'exception se propage telle quelle et l'étape (4) n'a
    // pas lieu (échec fermé). Aucun état du document n'est
    // tenu à travers la levée : seuls Uri (immuable) et la
    // chaîne du libellé survivent au handler, donc un handler
    // qui pose Document = null ou retire le contrôle ne peut
    // pas casser l'entonnoir.
    private void Lien_RequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        e.Handled = true;
        Uri? uri = e.Uri;
        if (uri == null || !UriLienAutorisee(uri)) return;
        Hyperlink? lien = LienDepuisSource(e.OriginalSource);
        if (lien == null) return;
        string texte = TexteLienBorne(lien, out bool tronque);
        var args = new LinkClickedEventArgs(LinkClickedEvent, uri, texte, tronque);
        RaiseEvent(args);
        if (!args.Handled) OuvrirLienNavigateur(uri);
    }

    // Validation d'une URL de lien au clic, même règle que le
    // parseur Markdown (EssayerUriAutorisee) appliquée à l'Uri
    // déjà parsée : absolue, schéma http/https/mailto,
    // longueur bornée (forme absolue ET forme d'origine),
    // aucun caractère de contrôle brut (C0/DEL) dans la forme
    // d'origine (TryCreate les échapperait, mais une URL
    // légitime n'en contient jamais), mailto sans paramètre
    // attach (un client courriel pourrait l'interpréter
    // comme une pièce jointe locale). Couvre les Hyperlink
    // d'un Document posé par l'hôte : les parseurs de la
    // librairie ne créent jamais de lien hostile, mais la
    // librairie ne réécrit pas le document de l'hôte — la
    // validation au clic est la défense en profondeur.
    private static bool UriLienAutorisee(Uri uri)
    {
        if (!uri.IsAbsoluteUri) return false;
        if (uri.Scheme is not ("http" or "https" or "mailto")) return false;
        string absolue = uri.AbsoluteUri;
        string origine = uri.OriginalString;
        if (absolue.Length > 8192 || origine.Length > 8192) return false;
        foreach (char c in origine)
        {
            if (c < 0x20 || c == 0x7F) return false;
        }
        if (uri.Scheme == "mailto" && ContientParametreAttach(absolue)) return false;
        return true;
    }

    // Vrai si la requête mailto (après '?') contient un
    // paramètre nommé « attach » (séparateurs '&' et ';',
    // casse ignorée) — même règle que le parseur Markdown.
    private static bool ContientParametreAttach(string url)
    {
        int question = url.IndexOf('?');
        if (question < 0) return false;
        ReadOnlySpan<char> requete = url.AsSpan(question + 1);
        while (true)
        {
            int separateur = requete.IndexOfAny('&', ';');
            ReadOnlySpan<char> parametre = separateur < 0 ? requete : requete.Slice(0, separateur);
            int egal = parametre.IndexOf('=');
            ReadOnlySpan<char> nom = egal < 0 ? parametre : parametre.Slice(0, egal);
            if (nom.Equals("attach".AsSpan(), StringComparison.OrdinalIgnoreCase)) return true;
            if (separateur < 0) return false;
            requete = requete.Slice(separateur + 1);
        }
    }

    // Retrouve le Hyperlink cliqué depuis la source d'origine
    // du RequestNavigate (le lien lui-même ou un Inline
    // imbriqué : Run, Span...). Remonte les parents logiques ;
    // null si la source n'est dans aucun lien (RequestNavigate
    // ne vient normalement que d'un Hyperlink).
    private static Hyperlink? LienDepuisSource(object? source)
    {
        DependencyObject? courant = source as DependencyObject;
        while (courant != null)
        {
            if (courant is Hyperlink lien) return lien;
            courant = courant switch
            {
                TextElement element => element.Parent,
                FrameworkContentElement element => element.Parent,
                _ => LogicalTreeHelper.GetParent(courant)
            };
        }
        return null;
    }

    // Libellé visible du lien, borné à 8 192 caractères (même
    // borne que les URL) : un Hyperlink d'hôte couvrant des
    // centaines de milliers de caractères ne doit pas allouer
    // une chaîne géante au clic. Lecture par segments
    // GetTextInRun, arrêt dès la borne dépassée.
    private static string TexteLienBorne(Hyperlink lien, out bool tronque)
    {
        tronque = false;
        var sb = new StringBuilder();
        TextPointer pointeur = lien.ContentStart;
        TextPointer fin = lien.ContentEnd;
        const int PlafondPas = 100_000;
        for (int pas = 0; pas < PlafondPas && pointeur.CompareTo(fin) < 0; pas++)
        {
            TextPointerContext contexte =
                pointeur.GetPointerContext(LogicalDirection.Forward);
            if (contexte == TextPointerContext.Text)
            {
                string segment = pointeur.GetTextInRun(LogicalDirection.Forward);
                int restant = 8192 - sb.Length;
                if (segment.Length > restant)
                {
                    sb.Append(segment, 0, restant);
                    tronque = true;
                    return sb.ToString();
                }
                sb.Append(segment);
            }
            TextPointer? suivant =
                pointeur.GetNextContextPosition(LogicalDirection.Forward);
            if (suivant == null) break;
            pointeur = suivant;
        }
        return sb.ToString();
    }

    // Compteur de tentatives d'ouverture de lien et mode
    // simulé (test, patron des pièges PiegeMax04 : champs
    // internes lus/posés par réflexion depuis StressTest).
    // En mode simulé, aucune navigation réelle n'a lieu : le
    // compteur compte les ouvertures que l'entonnoir aurait
    // faites — c'est la preuve des scénarios LNK en CI.
    internal static int CompteurTentativesOuvertureLien;
    // Posé par réflexion depuis StressTest (jamais assigné en
    // code librairie : CS0649 assumé et documenté ici).
#pragma warning disable CS0649
    internal static bool OuvertureLienSimulee;
#pragma warning restore CS0649

    // Ouverture du navigateur par défaut (AbsoluteUri
    // échappée, aucun Arguments, échec absorbé : un navigateur
    // indisponible ne plante pas l'app).
    private static void OuvrirLienNavigateur(Uri uri)
    {
        CompteurTentativesOuvertureLien++;
        if (OuvertureLienSimulee) return;
        try
        {
            Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch
        {
        }
    }

    // Cache du dernier rendu d'aperçu (optimisation 2026-12-04,
    // TXT-03) : basculer Source/Aperçu sans changement de texte
    // re-parsait et re-rendait tout le document (10 000 blocs :
    // le parse + la création du FlowDocument dominent). Le
    // cache est clé sur la source EXACTE (égalité ordinale) et
    // sur l'instance du document encore en place ; toute
    // édition de bloc l'invalide (le document d'aperçu est
    // muté par le conteneur d'édition), donc aucun rendu
    // périmé ne peut être servi après une édition.
    private string? _apercuSourceCache;
    private FlowDocument? _apercuDocCache;
    private bool _apercuEditionTouchee;
    // Dernier rendu d'aperçu tronqué par les plafonds du parseur
    // : la barre de statut le signale, sinon des blocs
    // invisibles et non éditables passaient inaperçus.
    private bool _apercuTronque;

    // MAX-04 : ScrollViewer.MeasureOverride (sources WPF) mesure
    // le contenu une première fois, puis, si la barre Auto
    // devient visible, invalide et remesure à la largeur réduite
    // — pour un RichTextBox, chaque mesure reformate tout le
    // document. Un gros document paie donc DEUX formatages
    // complets au premier affichage (coût dominant de MAX-04 :
    // ~28 s de formatage sur 31 s au run du 2026-12-05). Poser
    // la barre Visible AVANT la première mesure donne la largeur
    // finale d'emblée : un seul formatage. Auto est restauré
    // après le premier layout (Loaded) : gros document = barre
    // toujours visible (remesure sur lignes en cache, même
    // largeur), petit document = barre masquée comme avant. État
    // stable identique, aucun changement de contrat. CORRECTION
    // TXT-06 (2026-12-09, mécanisme prouvé par source
    // ScrollViewer.MeasureOverride + journal 127) : la prémisse
    // « remesure sur lignes en cache, même largeur » est fausse.
    // Une mesure Auto réimpose la barre Collapsed en début de
    // mesure, mesure le contenu à pleine largeur, puis le
    // remesure à largeur finale si l'extent déborde : DEUX
    // mesures de contenu à deux largeurs, chacune reformatant
    // (le cache PTS est par largeur). Le transitoire Visible
    // restauré au premier LayoutUpdated ajoute donc une
    // TROISIÈME mesure (Visible à largeur finale) avant les deux
    // mesures Auto : 3 formatages contre 2 pour un RichTextBox
    // natif en Auto. La restauration part donc dès la sortie de
    // la fenêtre de pose, différée à priorité Send : après le
    // segment synchrone de la pose (la lecture « barre préparée
    // dès la pose » du contrat MAX-04 voit toujours Visible),
    // mais avant la première passe de layout (priorité Render) —
    // la première passe est la mesure Auto unique, au coût du
    // témoin natif. Le LayoutUpdated hors fenêtre et le repli
    // Background restent en filet idempotent. MAX-04 (nuit
    // 2026-12-08, it.2) : source sentinelle du transitoire
    // Visible. La liaison OneWay vers cette source sert de
    // discriminant : un SetValue consommateur pendant la fenêtre
    // retire la liaison, ce qui rend l'intervention détectable
    // même à valeur égale (voir RestaurerBarre). Chemin CLR
    // simple (nom de propriété, mode source standard) : le
    // chemin PropertyPath(DependencyProperty) de l'it.1 est une
    // convention cible/animation — en mode source il ne résout
    // pas la DP attachée sur la boîte et le transfert ne
    // poussait jamais Visible. Valeur constante, aucune
    // notification : la source ne re-transfère jamais
    // d'elle-même.
    private sealed class SentinelleBarre
    {
        public ScrollBarVisibility Valeur => ScrollBarVisibility.Visible;
    }

    // Piège MAX-04 it.4 : journaux 94-96 identiques (barre Auto
    // dès la pose synchrone du Document) ; le piège it.3 a
    // réfuté la restauration par déclencheur (layouts = 0, pompe
    // = faux) sans discriminer « pose jamais effective » et «
    // pose écrasée synchroniquement ». État de la pose consigné
    // ici, relu par le scénario (réflexion) : gardes franchies,
    // état après SetBinding, après SetCurrentValue, en fin de
    // callback Document. Aucun comportement changé : écritures
    // de chaînes seulement, à retirer à la fermeture de MAX-04.
    internal static string PiegeMax04EtatPose = "";
    private static string PiegeMax04Chemin = ""; // chemin d'appel courant (Loaded-premier / Loaded-rechargement), journal-seul

    // Piège MAX-04 it.5 : entrées de l'estimation « tient sans
    // défilement » consignées à chaque appel — viewport lu,
    // taille réelle disposée de la boîte, hauteur utile retenue,
    // hauteur estimée et blocs comptés. Le journal 97 a prouvé
    // tient=True sans nommer ces entrées ; le journal 98 les
    // nomme.
    private static double PiegeMax04ViewportLargeur;
    private static double PiegeMax04ViewportHauteur;
    private static double PiegeMax04BoiteLargeur;
    private static double PiegeMax04BoiteHauteur;
    private static double PiegeMax04HauteurUtile;
    private static double PiegeMax04PaddingHaut;
    private static double PiegeMax04PaddingBas;
    private static double PiegeMax04HauteurEstimee;
    private static int PiegeMax04BlocsComptes;
    // A1 engagement (journal 186 : MAX-04 Anomalie, barre
    // Auto obtenue — la preuve ne s'engageait pas sans
    // que le journal nomme la porte) : raison de la
    // dernière preuve de débordement et source des
    // dimensions utilisées, journalisées par le harnais
    // (PIEGE-MAX04-A1 / PIEGE-TXT03-A1) pour que le
    // journal suivant prouve l'engagement ou nomme la
    // porte refusée, par chemin.
    private static string PiegeMax04RaisonPreuve = "";
    private static string PiegeMax04SourceDimensions = "";
    // Compteurs engagement A1 (journal 187) : le journal
    // 187 a prouve scroll == null au rendu froid
    // (computed vide, vp=-1) — le ScrollViewer interne de
    // PART_PreviewBox n'existe pas encore (template non
    // applique, boite Collapsed jamais mesuree) et le
    // retour anticipe sur scroll null court-circuitait le
    // repli slot-soeur du push 187. Ces compteurs nomment
    // scrollNull et les dimensions de la soeur pour que le
    // journal 188 prouve le chemin pris.
    private static bool PiegeMax04ScrollBoiteNull;
    private static bool PiegeMax04ScrollSoeurNull;
    private static double PiegeMax04SoeurViewportLargeur;
    private static double PiegeMax04SoeurViewportHauteur;
    private static double PiegeMax04SoeurBoiteLargeur;
    private static double PiegeMax04SoeurBoiteHauteur;

    private static string PiegeMax04Nombre(double valeur)
        => valeur.ToString("0.0", CultureInfo.InvariantCulture);

    private static void PiegeMax04Noter(Controls.RichTextBox boite, string etape)
    {
        var source = DependencyPropertyHelper.GetValueSource(boite,
            ScrollViewer.VerticalScrollBarVisibilityProperty);
        var expression = BindingOperations.GetBindingExpression(boite,
            ScrollViewer.VerticalScrollBarVisibilityProperty);
        PiegeMax04EtatPose +=
            $" [{etape}: hash={boite.GetHashCode()} effectif={boite.VerticalScrollBarVisibility}" +
            $" local={boite.ReadLocalValue(ScrollViewer.VerticalScrollBarVisibilityProperty)}" +
            $" source={source.BaseValueSource}/expr={source.IsExpression}" +
            $" liaison={(expression == null ? "aucune" : expression.Status.ToString())}]";
    }

    // Fenêtre de pose synchrone (MAX-04 it.3, nuit
    // 2026-12-08) : profondeur > 0 pendant toute séquence
    // synchrone qui pose un transitoire puis pose le
    // contenu (callback Document, OnApplyTemplate,
    // SyncTextToInner, RendreApercu, RefreshModeAffichage,
    // Loaded). La restauration du transitoire est différée
    // tant que la profondeur est > 0 : une lecture
    // synchrone juste après le retour de la pose (contrat
    // « barre préparée dès la pose ») voit donc toujours
    // Visible, quel que soit le chemin natif qui a forcé
    // une passe de layout ou pompé le Dispatcher pendant
    // la fenêtre. Journaux 94/95 : la restauration
    // survenait pendant la fenêtre (barre lue Auto dès la
    // pose synchrone du Document) ; le déclencheur natif
    // exact n'a pas été nommé après lecture des sources
    // WPF (chaîne Document : aucun UpdateLayout ni pompe
    // synchrone trouvé) — la porte ne dépend pas de son
    // identité, seulement de la fenêtre prouvée par le
    // scénario (pose et lecture dans le même segment
    // synchrone, StressMaximal.cs:676-678). Le piège
    // PIEGE-MAX04 du scénario nomme le déclencheur au
    // prochain journal.
    private int _fenetrePoseProfondeur;

    // Restaurations de transitoire barre en attente de sortie de
    // fenêtre : chaque PreparerBarrePourGrosDocument y inscrit
    // sa RestaurerBarre (idempotente) ; à profondeur 0, la file
    // part en BeginInvoke Send — après le segment synchrone de
    // pose (contrat MAX-04), avant la première passe de layout
    // (voir le commentaire du mécanisme ci-dessus).
    private readonly List<Action> _restaurationsBarreEnAttente = new();

    // Garde stable A1, abonnements détachables : chaque
    // PreparerBarrePourGrosDocument en mode stable inscrit
    // son couple détacher/ré-attacher (abonnements seulement :
    // descripteur AddValueChanged + LayoutUpdated). Au
    // Unloaded, DetacherGardesA1 retire les abonnements —
    // le handler du descripteur, tenu par la table du
    // descripteur, capture la boîte et le contrôle : c'est
    // lui qui racinait un RichTextBoxCustom à gros document
    // après fermeture de fenêtre (fuite latente, rapport
    // VIE-04 2026-12-10 §3.6). LayoutUpdated est tenu
    // faiblement par le LayoutManager ; il est détaché par
    // symétrie. La désinscription (RestaurerBarre /
    // detacherStable) retire le couple des listes : une
    // garde terminée ne se ré-attache jamais. Listes
    // d'instance : cycle collectable avec le contrôle.
    private readonly List<Action> _detachGardesA1 = new();
    private readonly List<Action> _reattachGardesA1 = new();

    private void DetacherGardesA1()
    {
        foreach (Action detacher in _detachGardesA1.ToArray()) detacher();
    }

    private void ReattacherGardesA1()
    {
        foreach (Action reattacher in _reattachGardesA1.ToArray()) reattacher();
    }

    private void EntrerFenetrePose() => _fenetrePoseProfondeur++;

    private void SortirFenetrePose()
    {
        _fenetrePoseProfondeur--;
        if (_fenetrePoseProfondeur == 0) PlanifierRestaurationsBarre();
    }

    private void PlanifierRestaurationsBarre()
    {
        if (_restaurationsBarreEnAttente.Count == 0) return;
        Action[] enAttente = _restaurationsBarreEnAttente.ToArray();
        _restaurationsBarreEnAttente.Clear();
        foreach (Action restaurer in enAttente)
            Dispatcher.BeginInvoke(DispatcherPriority.Send, restaurer);
    }

    private void PreparerBarrePourGrosDocument(Controls.RichTextBox boite,
        FlowDocument? documentEntrant = null, string? texteEntrant = null,
        bool stablePermis = true)
    {
        // Retour anticipé entrée non-Auto : ne pas écraser l'état
        // du piège — au journal 188, l'appel Document du premier
        // affichage (entrée Visible, stable déjà engagée par le
        // Loaded) effaçait la trace de l'engagement. L'appel est
        // consigné dans l'état existant, journal-seul.
        if (boite.VerticalScrollBarVisibility != ScrollBarVisibility.Auto)
        {
            PiegeMax04EtatPose += $" [appelRetourAnticipe chemin={PiegeMax04Chemin}]";
            PiegeMax04Noter(boite, "entreeIgnoree");
            return;
        }
        PiegeMax04EtatPose = "";
        PiegeMax04Noter(boite, "entree");
        // Régime établi (mandat lents 2026-12-05, TXT-02/03) :
        // si la barre calculée est déjà visible, la largeur
        // de formatage est déjà finale — poser Visible puis
        // restaurer Auto ne ferait que payer deux mesures
        // complètes de plus à chaque bascule. Le bénéfice
        // MAX-04 ne vaut qu'à la première mesure, où la
        // barre n'est pas encore calculée visible.
        ScrollViewer? scroll = ReferenceEquals(boite, _previewBox)
            ? ObtenirScrollViewerInterne(boite, ref _scrollApercu)
            : ObtenirScrollViewerInterne(boite, ref _scrollEditeur);
        PiegeMax04EtatPose += $" [computed={scroll?.ComputedVerticalScrollBarVisibility}]";
        // A1 engagement (journal 186) : le retour
        // « régime établi » (barre déjà calculée visible)
        // partait AVANT l'estimation et la preuve — sur
        // les bascules chaudes (TXT-03 : aperçu déjà
        // rendu, Computed=Visible), A1 n'était jamais
        // évalué et l'effectif restait Auto, donc le
        // double formatage revenait à chaque document
        // frais. L'estimation « tient » et la preuve
        // partent maintenant d'abord : document tenant
        // -> retour (Auto, inchangé) ; débordement
        // prouvé -> Visible stable engagée même en
        // régime établi (la largeur est déjà finale :
        // poser Visible ne reformate pas, et l'état
        // stable supprime le double formatage des
        // documents frais suivants) ; ni l'un ni
        // l'autre -> retour régime établi ci-dessous,
        // inchangé.
        // Document tenant sans défilement (résiduels
        // 2026-12-06) : le transitoire Visible fait payer
        // un formatage de plus aux gros documents qui
        // tiennent en hauteur — mesure à largeur réduite,
        // puis restauration Auto, barre disparue, largeur
        // regagnée, second formatage. Sans transitoire,
        // Auto ne montre jamais la barre : un seul
        // formatage. Quantification : au seuil (50 000
        // caractères), un formatage vaut ~0,75 s (échelle
        // MAX-04 : ~15 s de formatage pour ~1M de
        // caractères, soit ~15 µs/caractère) ; tenir
        // 50 000 caractères exige un viewport géant
        // (largeur × hauteur ≳ 6M px²), donc le cas est
        // rare mais le surcoût est réel quand il arrive.
        // Raffinement : si le viewport est déjà connu
        // (boîte déjà disposée — remplacement runtime,
        // bascule, Loaded) et qu'une estimation bornée et
        // conservatrice de la hauteur tient dedans, on ne
        // pose pas le transitoire. Viewport inconnu
        // (premier affichage, avant la première mesure :
        // la hauteur de la boîte n'existe pas encore sans
        // mesurer, et mesurer EST le formatage évité) ou
        // estimation non fiable (tableaux, conteneurs
        // d'interface, figures : hauteurs imprévisibles
        // sans formatage) -> transitoire posé comme
        // avant. L'erreur d'estimation ne peut donc
        // coûter que dans le sens borné : un document
        // estimé tenant mais défilant paie le double
        // formatage d'origine (~0,75 s au seuil), jamais
        // pire que sans le mécanisme.
        bool tientSansDefilement = DocumentTientSansDefilement(boite, scroll, documentEntrant, texteEntrant);
        PiegeMax04EtatPose += $" [tient={tientSansDefilement}]";
        PiegeMax04EtatPose += $" [vp={PiegeMax04Nombre(PiegeMax04ViewportLargeur)}x{PiegeMax04Nombre(PiegeMax04ViewportHauteur)}" +
            $" reel={PiegeMax04Nombre(PiegeMax04BoiteLargeur)}x{PiegeMax04Nombre(PiegeMax04BoiteHauteur)}" +
            $" hUtile={PiegeMax04Nombre(PiegeMax04HauteurUtile)} pad={PiegeMax04Nombre(PiegeMax04PaddingHaut)}/{PiegeMax04Nombre(PiegeMax04PaddingBas)} hEst={PiegeMax04Nombre(PiegeMax04HauteurEstimee)}" +
            $" blocs={PiegeMax04BlocsComptes}]";
        if (tientSansDefilement) return;
        // A1 (décision Samuel 2026-12-10, piège TXT-03 du
        // journal 185 : Auto 4 156 ms contre Visible forcée
        // 2 214 ms, écart 46,7 % ; témoin natif 38,4 %) : le
        // ScrollViewer en barre Auto formate chaque gros
        // document deux fois à la première mesure (pleine
        // largeur, puis largeur finale quand la barre
        // apparaît ; cache PTS par largeur). Restaurer Auto
        // avant la première passe (TXT-06) paie donc le
        // double formatage natif à chaque rendu frais. Quand
        // une borne inférieure de hauteur (estimation
        // optimiste, voir DebordementProuve) dépasse
        // nettement le viewport, le débordement est prouvé :
        // la barre reste Visible de façon stable, une seule
        // mesure à largeur finale, état visuel identique à
        // Auto pour un document qui défile. Estimation non
        // fiable (viewport inconnu, blocs imprévisibles) ou
        // débordement non prouvé : comportement d'avant
        // inchangé (Auto restaurée à la sortie de fenêtre).
        // Auto-correction : après le premier layout en
        // Visible, si l'étendue réelle tient dans le
        // viewport, Auto est restaurée (voir surLayout) —
        // le pire cas d'une preuve trop optimiste est un
        // reformatage ponctuel, jamais un visuel faux
        // durable. La visibilité posée par le consommateur
        // reste respectée par les mêmes discriminants que
        // le transitoire (descripteur + liaison sentinelle).
        bool debordementProuve = DebordementProuve(boite, scroll, documentEntrant, texteEntrant);
        PiegeMax04EtatPose += $" [prouve={debordementProuve} raison={PiegeMax04RaisonPreuve} dims={PiegeMax04SourceDimensions}" +
            $" scrollNull={PiegeMax04ScrollBoiteNull} soeurScrollNull={PiegeMax04ScrollSoeurNull} soeurVp={PiegeMax04Nombre(PiegeMax04SoeurViewportLargeur)}x{PiegeMax04Nombre(PiegeMax04SoeurViewportHauteur)}" +
            $" soeurReel={PiegeMax04Nombre(PiegeMax04SoeurBoiteLargeur)}x{PiegeMax04Nombre(PiegeMax04SoeurBoiteHauteur)}]";
        // Premier affichage (stablePermis=false, premier Loaded) :
        // le contrat approuvé garde Auto restaurée même quand le
        // débordement est prouvé — la preuve est évaluée et
        // journalisée, mais la suite traite le cas comme non
        // prouvé (régime établi : Computed=Visible -> retour Auto
        // inchangé ; sinon transitoire + restauration
        // Send/Background comme avant A1). Aucun seuil ni facteur
        // touché : seule l'engagement stable est refusé, et
        // seulement depuis le premier Loaded.
        bool stableEngage = debordementProuve && stablePermis;
        PiegeMax04EtatPose += $" [chemin={PiegeMax04Chemin} stablePermis={stablePermis}" +
            $" stable={(stableEngage ? "engagee" : debordementProuve ? "refusee-premier-affichage" : "non-prouvee")}]";
        if (!stableEngage
            && scroll?.ComputedVerticalScrollBarVisibility == Visibility.Visible) return;
        // Restauration non aveugle, sans le piège ReadLocalValue
        // (MAX-04, run 0f2d321) : l'ancienne garde lisait
        // ReadLocalValue == Visible pour détecter un Visible
        // posé par le consommateur — mais notre propre
        // SetCurrentValue(Visible), sur une propriété dont la
        // valeur de base locale est Auto (attribut XAML du
        // template), rend aussi ReadLocalValue == Visible :
        // la garde se déclenchait sur notre pose et la
        // restauration n'avait jamais lieu. L'intervention du
        // consommateur se détecte donc par l'événement de
        // changement de valeur pendant la fenêtre transitoire
        // (nos propres poses sont marquées et ignorées) ; un
        // Binding est re-poussé depuis sa source.
        bool interventionConsommateur = false;
        bool poseParNous = false;
        bool restaurationFaite = false;
        DependencyPropertyDescriptor? descripteurBarre =
            DependencyPropertyDescriptor.FromProperty(
                ScrollViewer.VerticalScrollBarVisibilityProperty, boite.GetType());
        Action? detacherStable = null;
        EventHandler surChangementBarre = (_, _) =>
        {
            if (!poseParNous)
            {
                interventionConsommateur = true;
                // A1 : en mode stable, l'intervention du
                // consommateur met fin à la garde d'auto-
                // correction (sa valeur gagne, comme à la
                // restauration du transitoire). Détachement
                // différé en Background : retirer le handler
                // du descripteur depuis son propre callback
                // est évité ; en attendant, le garde-layout
                // voit interventionConsommateur et détache
                // par RestaurerBarre.
                if (stableEngage)
                    Dispatcher.BeginInvoke(DispatcherPriority.Background,
                        () => detacherStable?.Invoke());
            }
        };
        descripteurBarre?.AddValueChanged(boite, surChangementBarre);
        // Pose sentinelle (MAX-04, nuit 2026-12-08, it.2) :
        // sans liaison consommateur préexistante, le
        // transitoire est une liaison OneWay vers la source
        // sentinelle (Visible), doublée d'un SetCurrentValue
        // (Visible) qui rend la pose effective de façon
        // synchrone dès la pose — le contrat du mécanisme
        // (barre préparée dès la pose, avant la première
        // mesure) ne peut pas dépendre du moment du
        // transfert de liaison. SetCurrentValue ne retire
        // pas la liaison : le discriminant tient. Un
        // SetValue consommateur pendant la fenêtre retire
        // la liaison : l'intervention est détectable à la
        // restauration même quand la valeur effective ne
        // change pas (SetValue(Visible) sur notre Visible).
        // Avec une liaison consommateur préexistante, on ne
        // l'écrase pas : pose SetCurrentValue comme avant,
        // restauration par UpdateTarget (voir
        // RestaurerBarre).
        bool liaisonConsommateurPreexistante =
            BindingOperations.GetBindingExpressionBase(boite,
                ScrollViewer.VerticalScrollBarVisibilityProperty) != null;
        Binding? liaisonSentinelle = null;
        poseParNous = true;
        try
        {
            if (liaisonConsommateurPreexistante)
            {
                boite.SetCurrentValue(ScrollViewer.VerticalScrollBarVisibilityProperty,
                    ScrollBarVisibility.Visible);
                PiegeMax04Noter(boite, "apresSetCurrentValueLiaisonConsommateur");
            }
            else
            {
                liaisonSentinelle = new Binding
                {
                    Source = new SentinelleBarre(),
                    Path = new PropertyPath(nameof(SentinelleBarre.Valeur)),
                    Mode = BindingMode.OneWay
                };
                BindingOperations.SetBinding(boite,
                    ScrollViewer.VerticalScrollBarVisibilityProperty, liaisonSentinelle);
                PiegeMax04Noter(boite, "apresSetBinding");
                boite.SetCurrentValue(ScrollViewer.VerticalScrollBarVisibilityProperty,
                    ScrollBarVisibility.Visible);
                PiegeMax04Noter(boite, "apresSetCurrentValue");
            }
        }
        finally { poseParNous = false; }

        EventHandler? surLayout = null;
        // Garde stable A1 : détachement des abonnements au
        // Unloaded (assignés après l'abonnement, plus bas ;
        // RestaurerBarre et detacherStable les invoquent en
        // plus de leurs retraits existants, idempotents).
        Action? detacherAbonnementsGarde = null;
        Action? desinscrireGarde = null;
        void RestaurerBarre()
        {
            PiegeMax04EtatPose += $" [restaurerAppele fenetre={_fenetrePoseProfondeur}]";
            if (restaurationFaite) return;
            restaurationFaite = true;
            detacherAbonnementsGarde?.Invoke();
            desinscrireGarde?.Invoke();
            if (surLayout != null) boite.LayoutUpdated -= surLayout;
            descripteurBarre?.RemoveValueChanged(boite, surChangementBarre);
            // Le consommateur a touché la propriété pendant la
            // fenêtre (SetValue, SetCurrentValue, poussée de
            // Binding) : sa valeur gagne, on ne restaure pas.
            if (interventionConsommateur) return;
            if (boite.VerticalScrollBarVisibility != ScrollBarVisibility.Visible) return;
            // Intervention à valeur égale (MAX-04, nuit
            // 2026-12-08) : un SetValue(Visible) du
            // consommateur alors que l'effectif vaut déjà
            // Visible (notre transitoire) ne lève aucun
            // événement — interventionConsommateur reste
            // faux. L'ancienne garde lisait
            // ReadLocalValue == Visible pour la détecter,
            // mais notre propre SetCurrentValue(Visible)
            // rend aussi ReadLocalValue == Visible (fait
            // établi au run 0f2d321) : elle se déclenchait
            // sur notre transitoire et la restauration ne
            // partait jamais (barre aperçu Visible aux
            // journaux 84-89). Discriminant par la liaison
            // sentinelle : encore en place = personne n'a
            // touché, on restaure ; retirée ou remplacée =
            // SetValue/SetBinding consommateur, sa valeur
            // gagne. Un SetCurrentValue(Visible)
            // consommateur pendant la fenêtre reste
            // indiscernable (liaison intacte, aucun
            // événement) : limite nommée, le SetValue est
            // la pose du contrat (XAML).
            var expression = BindingOperations.GetBindingExpressionBase(boite,
                ScrollViewer.VerticalScrollBarVisibilityProperty);
            if (liaisonSentinelle != null)
            {
                if (expression?.ParentBindingBase != liaisonSentinelle) return;
                poseParNous = true;
                try
                {
                    BindingOperations.ClearBinding(boite,
                        ScrollViewer.VerticalScrollBarVisibilityProperty);
                    boite.SetCurrentValue(ScrollViewer.VerticalScrollBarVisibilityProperty,
                        ScrollBarVisibility.Auto);
                }
                finally { poseParNous = false; }
                PiegeMax04EtatPose += " [restaurationFaite]";
                return;
            }
            // Liaison consommateur préexistante : encore là
            // = sa source décide (UpdateTarget) ; disparue
            // = SetValue consommateur pendant la fenêtre,
            // sa locale gagne.
            if (expression != null) { expression.UpdateTarget(); return; }
            return;
        }

        // Restauration à la sortie de la fenêtre de pose
        // (TXT-06, 2026-12-09 ; remplace le déclencheur
        // LayoutUpdated de MAX-04 it.3, conservé en filet
        // ci-dessous) : la file part en Send dès la
        // profondeur 0 — segment synchrone de pose
        // terminé (lecture MAX-04 = Visible), première
        // passe de layout pas encore partie (la passe
        // froide est la mesure Auto, coût témoin). Porte
        // de fenêtre : pendant la
        // fenêtre synchrone de pose, une passe de layout
        // ou une pompe ne restaure pas — elle ré-assert
        // Visible si le transitoire est encore le nôtre
        // (sentinelle en place, aucune intervention
        // consommateur) et diffère la restauration à la
        // première passe hors fenêtre. Repli Background :
        // si aucun layout ne suit (boîte détachée, cycle
        // manqué), la restauration part quand même —
        // l'état stable Auto est garanti, jamais un
        // Visible transitoire oublié ; pendant la fenêtre,
        // le repli se re-queue (borné : la fenêtre est un
        // cadre d'appel, elle ne survit pas à 200 tours
        // Background).
        int requuesFenetre = 0;
        void ReassertVisibleSiNotreTransitoire()
        {
            if (interventionConsommateur) return;
            if (boite.VerticalScrollBarVisibility == ScrollBarVisibility.Visible) return;
            var expressionActuelle = BindingOperations.GetBindingExpressionBase(boite,
                ScrollViewer.VerticalScrollBarVisibilityProperty);
            if (liaisonSentinelle != null && expressionActuelle?.ParentBindingBase != liaisonSentinelle) return;
            if (liaisonSentinelle == null && expressionActuelle == null) return;
            poseParNous = true;
            try
            {
                boite.SetCurrentValue(ScrollViewer.VerticalScrollBarVisibilityProperty,
                    ScrollBarVisibility.Visible);
            }
            finally { poseParNous = false; }
        }
        // A1 : détache la garde d'auto-correction du mode
        // stable quand le consommateur a pris la main. Si
        // notre liaison sentinelle est encore en place alors
        // que l'effectif n'est plus Visible (SetCurrentValue
        // consommateur), la liaison est retirée en
        // ré-appliquant l'effectif du consommateur : sa
        // valeur devient durable, la sentinelle ne peut plus
        // re-pousser Visible. Un SetValue consommateur a
        // déjà retiré la liaison (discriminant inchangé).
        detacherStable = () =>
        {
            detacherAbonnementsGarde?.Invoke();
            desinscrireGarde?.Invoke();
            if (surLayout != null) boite.LayoutUpdated -= surLayout;
            descripteurBarre?.RemoveValueChanged(boite, surChangementBarre);
            if (liaisonSentinelle != null)
            {
                var expressionActuelle = BindingOperations.GetBindingExpressionBase(boite,
                    ScrollViewer.VerticalScrollBarVisibilityProperty);
                if (expressionActuelle?.ParentBindingBase == liaisonSentinelle
                    && boite.VerticalScrollBarVisibility != ScrollBarVisibility.Visible)
                {
                    ScrollBarVisibility valeurConsommateur = boite.VerticalScrollBarVisibility;
                    poseParNous = true;
                    try
                    {
                        BindingOperations.ClearBinding(boite,
                            ScrollViewer.VerticalScrollBarVisibilityProperty);
                        boite.SetCurrentValue(ScrollViewer.VerticalScrollBarVisibilityProperty,
                            valeurConsommateur);
                    }
                    finally { poseParNous = false; }
                }
            }
        };
        surLayout = (_, _) =>
        {
            if (_fenetrePoseProfondeur > 0)
            {
                ReassertVisibleSiNotreTransitoire();
                return;
            }
            if (!stableEngage)
            {
                RestaurerBarre();
                return;
            }
            // A1, auto-correction : le consommateur a touché
            // la propriété (sentinelle retirée ou effectif
            // changé) -> RestaurerBarre détache la garde et
            // respecte sa valeur. Sinon, si l'étendue réelle
            // tient dans le viewport à largeur réduite (donc
            // aussi à pleine largeur : aucun aller-retour
            // possible), la preuve était trop optimiste :
            // Auto est restaurée. Étendue défilante : la
            // garde reste abonnée — un redimensionnement ou
            // un remplacement de document qui ferait tenir
            // le contenu restaurera Auto au layout suivant.
            // Lectures d'étendue seulement (DP déjà posées
            // par le layout) : aucun throw, aucune mesure
            // forcée pendant le layout.
            var expressionStable = BindingOperations.GetBindingExpressionBase(boite,
                ScrollViewer.VerticalScrollBarVisibilityProperty);
            if (interventionConsommateur
                || boite.VerticalScrollBarVisibility != ScrollBarVisibility.Visible
                || (liaisonSentinelle != null && expressionStable?.ParentBindingBase != liaisonSentinelle))
            {
                RestaurerBarre();
                return;
            }
            ScrollViewer? scrollActuel = ReferenceEquals(boite, _previewBox)
                ? ObtenirScrollViewerInterne(boite, ref _scrollApercu)
                : ObtenirScrollViewerInterne(boite, ref _scrollEditeur);
            if (scrollActuel != null
                && Compat.EstFini(scrollActuel.ExtentHeight)
                && Compat.EstFini(scrollActuel.ViewportHeight)
                && scrollActuel.ViewportHeight > 0
                && scrollActuel.ExtentHeight <= scrollActuel.ViewportHeight + 0.5)
            {
                RestaurerBarre();
            }
        };
        boite.LayoutUpdated += surLayout;
        if (stableEngage)
        {
            // Garde stable A1 : inscrire le couple
            // détacher/ré-attacher des abonnements. Le
            // détachement (Unloaded) ne touche ni la barre
            // Visible ni la liaison sentinelle : aucun
            // comportement visible ne change. La
            // ré-attachment (Loaded) re-abonne puis re-joue
            // la discrimination de surLayout en Background —
            // une intervention consommateur pendant le
            // déchargement (effectif changé ou sentinelle
            // remplacée) est rattrapée par les mêmes
            // discriminants, et une étendue devenue tenante
            // restaure Auto au premier layout, comme sans
            // déchargement (LayoutUpdated ne tire pas hors
            // arbre : la correction attendait déjà le
            // rechargement). Idempotent par gardeAttachee :
            // aucun double AddValueChanged possible.
            bool gardeAttachee = true;
            Action detacher = () =>
            {
                if (!gardeAttachee) return;
                gardeAttachee = false;
                if (surLayout != null) boite.LayoutUpdated -= surLayout;
                descripteurBarre?.RemoveValueChanged(boite, surChangementBarre);
            };
            Action reattacher = () =>
            {
                if (gardeAttachee) return;
                gardeAttachee = true;
                descripteurBarre?.AddValueChanged(boite, surChangementBarre);
                if (surLayout != null) boite.LayoutUpdated += surLayout;
                Dispatcher.BeginInvoke(DispatcherPriority.Background,
                    () => surLayout?.Invoke(boite, EventArgs.Empty));
            };
            detacherAbonnementsGarde = detacher;
            desinscrireGarde = () =>
            {
                _detachGardesA1.Remove(detacher);
                _reattachGardesA1.Remove(reattacher);
            };
            _detachGardesA1.Add(detacher);
            _reattachGardesA1.Add(reattacher);
        }
        if (!stableEngage)
        {
            _restaurationsBarreEnAttente.Add(RestaurerBarre);
            if (_fenetrePoseProfondeur == 0) PlanifierRestaurationsBarre();
            void RepliBackground()
            {
                if (_fenetrePoseProfondeur > 0 && requuesFenetre < 200)
                {
                    requuesFenetre++;
                    Dispatcher.BeginInvoke(DispatcherPriority.Background, RepliBackground);
                    return;
                }
                RestaurerBarre();
            }
            Dispatcher.BeginInvoke(DispatcherPriority.Background, RepliBackground);
        }
        // A1, débordement prouvé : aucune restauration Send
        // ni repli Background — la barre Visible est l'état
        // stable, seule l'auto-correction par layout (ou
        // l'intervention du consommateur) peut la quitter.
    }

    // Chemin Document : la préparation MAX-04 ne partait que des
    // poses de texte (SyncTextToInner, aperçu) — un gros
    // FlowDocument posé par Document (runtime ou XAML au premier
    // affichage) payait le double formatage que le mécanisme
    // devait supprimer. Même seuil que les chemins texte : > 200
    // blocs ou > 50 000 caractères estimés (parcours borné,
    // sortie dès le seuil).
    private static bool DocumentEstGros(FlowDocument? doc)
    {
        if (doc == null) return false;
        if (doc.Blocks.Count > 200) return true;
        // Bloc unique géant (push 234, STY-15) : un tableau
        // de 20 000 cellules ne compte qu'un bloc et peut
        // rester sous les 50 000 caractères (cellules d'un
        // caractère), mais sa masse de formatage est celle
        // de 20 000 paragraphes. Même seuil que les blocs
        // (> 200), compté récursivement avec sortie dès le
        // seuil : cellules, items de liste et sections
        // compris.
        int paragraphes = 0;
        if (CompterParagraphesBlocs(doc.Blocks, ref paragraphes)) return true;
        long caracteres = 0;
        return CompterCaracteresBlocs(doc.Blocks, ref caracteres);
    }

    private static bool CompterParagraphesBlocs(BlockCollection blocs, ref int paragraphes)
    {
        foreach (Block bloc in blocs)
        {
            switch (bloc)
            {
                case Paragraph:
                    if (++paragraphes > 200) return true;
                    break;
                case List liste:
                    foreach (ListItem item in liste.ListItems)
                        if (CompterParagraphesBlocs(item.Blocks, ref paragraphes)) return true;
                    break;
                case Table tableau:
                    foreach (TableRowGroup groupe in tableau.RowGroups)
                        foreach (TableRow ligne in groupe.Rows)
                            foreach (TableCell cellule in ligne.Cells)
                                if (CompterParagraphesBlocs(cellule.Blocks, ref paragraphes)) return true;
                    break;
                case Section section:
                    if (CompterParagraphesBlocs(section.Blocks, ref paragraphes)) return true;
                    break;
            }
        }
        return false;
    }

    // Estimation bornée de la hauteur formatée, pour le
    // raffinement ci-dessus. Facteurs conservateurs
    // (surestiment la hauteur d'environ 15 % sur du texte
    // ordinaire) : largeur moyenne de caractère =
    // 0,54 × police (texte proportionnel mixte ≈ 0,46 ×,
    // capitales ≈ 0,55 ×), hauteur de ligne = 1,4 ×
    // police (Segoe UI ≈ 1,33 ×). La police retenue par
    // paragraphe est la plus grande vue (paragraphe et
    // inlines), LineHeight explicite plus grand honoré,
    // marges de bloc fusionnées entre voisins (marge
    // « auto » = une hauteur de ligne, voir
    // MargeBlocEffective — journal 121). Traversée
    // bornée : sortie
    // dès que la hauteur estimée dépasse le viewport
    // utile — compter des caractères coûte des
    // microsecondes là où le formatage coûte des
    // millisecondes par millier de caractères.
    private bool DocumentTientSansDefilement(Controls.RichTextBox boite, ScrollViewer? scroll,
        FlowDocument? documentEntrant, string? texteEntrant)
    {
        // Compteurs du piège it.5 : entrées de l'estimation,
        // consignées avant toute garde.
        PiegeMax04ViewportLargeur = scroll?.ViewportWidth ?? -1;
        PiegeMax04ViewportHauteur = scroll?.ViewportHeight ?? -1;
        PiegeMax04BoiteLargeur = boite.ActualWidth;
        PiegeMax04BoiteHauteur = boite.ActualHeight;
        PiegeMax04HauteurUtile = -1;
        PiegeMax04HauteurEstimee = -1;
        PiegeMax04BlocsComptes = -1;
        FlowDocument? doc = documentEntrant ?? boite.Document;
        if (!EssayerDimensionsUtiles(boite, scroll, doc, out double largeurUtile, out double hauteurUtile))
            return false;
        if (texteEntrant != null)
            return EstimerTexteTient(texteEntrant, boite.FontSize, largeurUtile, hauteurUtile);
        if (doc == null) return false;
        double hauteur = 0;
        int blocs = 0;
        bool tient = EstimerHauteurBlocs(doc.Blocks, ref hauteur, largeurUtile, hauteurUtile, ref blocs);
        PiegeMax04HauteurEstimee = hauteur;
        PiegeMax04BlocsComptes = blocs;
        return tient;
    }

    // Dimensions utiles du viewport (hauteur/largeur
    // disponibles pour le contenu, padding de page retiré),
    // partagées par l'estimation « tient » et par la preuve
    // de débordement A1 : mêmes gardes, mêmes compteurs.
    // Faux = dimensions non fiables (viewport inconnu ou
    // incohérent) — les deux estimations rendent alors le
    // comportement d'avant (transitoire + Auto restaurée).
    private bool EssayerDimensionsUtiles(Controls.RichTextBox boite, ScrollViewer? scroll,
        FlowDocument? doc, out double largeurUtile, out double hauteurUtile)
    {
        largeurUtile = -1;
        hauteurUtile = -1;
        PiegeMax04SourceDimensions = "boite";
        PiegeMax04ScrollBoiteNull = scroll == null;
        PiegeMax04ScrollSoeurNull = true;
        PiegeMax04SoeurViewportLargeur = -1;
        PiegeMax04SoeurViewportHauteur = -1;
        PiegeMax04SoeurBoiteLargeur = -1;
        PiegeMax04SoeurBoiteHauteur = -1;
        // Journal 187 : au rendu froid, le ScrollViewer
        // interne de la boite n'existe pas encore
        // (PART_PreviewBox Collapsed, template jamais
        // applique faute de mesure : TrouverScrollViewerInterne
        // parcourt un arbre visuel vide et rend null —
        // computed vide et vp=-1 au journal). L'ancien
        // retour anticipe sur scroll null partait AVANT le
        // repli slot-soeur du push 187, qui n'etait donc
        // jamais atteint sur ce chemin. scroll null est
        // maintenant traite comme des dimensions boite non
        // fiables : le repli ci-dessous decide (soeur
        // disposee -> dimensions du slot ; aucune boite
        // disposee -> faux, comportement d'avant).
        // MAX-04 it.5 : tient=True pour docGros (3 000 paragraphes,
        // boîte 520x320) — arithmétiquement impossible avec un
        // viewport réel (~253 px : l'estimation vaut au moins 3 000
        // x 16,8 = 50 400 px, police >= 12 par PoliceSure, au moins
        // une ligne par paragraphe) ; le ViewportHeight lu valait
        // donc >= 50 410, ou NaN (toute comparaison contre NaN est
        // fausse : « hauteur > hauteurUtile » ne part jamais et
        // l'estimation rend « tient »). Sources WPF :
        // ScrollViewer.ViewportHeight n'est posé que dans
        // OnLayoutUpdated, depuis ScrollInfo.ViewportHeight
        // (ScrollViewer.cs) ; ScrollInfo est le FlowDocumentView
        // (CanContentScroll posé par TextBoxBase,
        // HookupScrollingComponents de ScrollContentPresenter), dont
        // le viewport est sa taille d'arrangement (FlowDocumentView.
        // ArrangeOverride) — aucune chaîne d'arrangement ne produit
        // un viewport plus grand que la boîte disposée, mais le
        // journal prouve qu'une valeur incohérente avec la boîte a
        // été lue. La garde ne fait donc plus confiance au viewport
        // seul : viewport fini exigé, hauteur utile bornée par la
        // hauteur réelle disposée de la boîte (ActualHeight — le
        // viewport vit dedans, il ne peut pas légitimement la
        // dépasser), largeur bornée de même. Viewport non fini ou
        // boîte non disposée (ActualHeight = 0, premier affichage)
        // -> transitoire posé, sens borné documenté ci-dessus. Le
        // cas légitime survit : un viewport géant réel a un
        // ActualHeight géant.
        double viewportLargeur = scroll?.ViewportWidth ?? double.NaN;
        double viewportHauteur = scroll?.ViewportHeight ?? double.NaN;
        double boiteLargeur = boite.ActualWidth;
        double boiteHauteur = boite.ActualHeight;
        bool dimensionsBoiteFiables =
            scroll != null
            && Compat.EstFini(viewportHauteur) && Compat.EstFini(viewportLargeur)
            && viewportHauteur > 0 && viewportLargeur > 0
            && Compat.EstFini(boiteHauteur) && Compat.EstFini(boiteLargeur)
            && boiteHauteur > 0 && boiteLargeur > 0;
        if (!dimensionsBoiteFiables)
        {
            // A1 engagement (journal 186, porte nommée
            // par les sources) : le rendu froid de
            // l'aperçu part synchrone dans le callback
            // MarkdownPreview, AVANT la passe de layout
            // qui dispose PART_PreviewBox (Collapsed
            // jusque-là, template RichTextBoxCustom.xaml
            // : Visibility Collapsed, trigger Visible) —
            // son ScrollViewer n'a jamais été arrangé,
            // ViewportHeight = 0, et la preuve rendait
            // faux sur tous les rendus froids d'aperçu
            // (MAX-04, TXT-03). Mesurer pour obtenir le
            // viewport EST le formatage à éviter ; mais
            // PART_InnerBox et PART_PreviewBox partagent
            // la même cellule du template (même Margin
            // Padding, Padding 0, BorderThickness 0) :
            // la boîte sœur déjà disposée donne le
            // viewport exact du slot que l'aperçu va
            // recevoir. Repli borné : dimensions de la
            // sœur seulement si elles sont finies et
            // positives ; premier affichage (aucune
            // boîte disposée) -> faux, comportement
            // d'avant. La preuve garde son seuil 1,5x et
            // l'auto-correction après layout corrige un
            // slot estimé trop petit (hauteur auto) :
            // pire cas = un reformatage ponctuel.
            Controls.RichTextBox? soeur = ReferenceEquals(boite, _previewBox) ? _innerBox : _previewBox;
            if (soeur == null)
            {
                PiegeMax04SourceDimensions = "slot-soeur-absente";
                return false;
            }
            ScrollViewer? scrollSoeur = ReferenceEquals(soeur, _previewBox)
                ? ObtenirScrollViewerInterne(soeur, ref _scrollApercu)
                : ObtenirScrollViewerInterne(soeur, ref _scrollEditeur);
            PiegeMax04ScrollSoeurNull = scrollSoeur == null;
            viewportLargeur = scrollSoeur?.ViewportWidth ?? double.NaN;
            viewportHauteur = scrollSoeur?.ViewportHeight ?? double.NaN;
            boiteLargeur = soeur.ActualWidth;
            boiteHauteur = soeur.ActualHeight;
            PiegeMax04SoeurViewportLargeur = viewportLargeur;
            PiegeMax04SoeurViewportHauteur = viewportHauteur;
            PiegeMax04SoeurBoiteLargeur = boiteLargeur;
            PiegeMax04SoeurBoiteHauteur = boiteHauteur;
            if (!Compat.EstFini(viewportLargeur) || viewportLargeur <= 0) viewportLargeur = boiteLargeur;
            if (!Compat.EstFini(viewportHauteur) || viewportHauteur <= 0) viewportHauteur = boiteHauteur;
            if (!Compat.EstFini(viewportHauteur) || !Compat.EstFini(viewportLargeur)
                || viewportHauteur <= 0 || viewportLargeur <= 0
                || !Compat.EstFini(boiteHauteur) || !Compat.EstFini(boiteLargeur)
                || boiteHauteur <= 0 || boiteLargeur <= 0)
            {
                PiegeMax04SourceDimensions = "slot-soeur-inconnu";
                return false;
            }
            PiegeMax04SourceDimensions = "slot-soeur";
        }
        Thickness padding = doc?.PagePadding ?? new Thickness(5);
        // MAX-04 it.6 : les compteurs it.5 ont
        // nommé la valeur fautive — vp=504x288,4 et
        // reel=504x288,4 finis, mais hUtile=NaN, et
        // tient=True avec hEst=134 400. Le terme NaN est
        // padding.Top/Bottom : le défaut métadonnées de
        // FlowDocument.PagePaddingProperty est
        // new Thickness(Double.NaN) (FlowDocument.cs,
        // « auto »), donc tout document sans PagePadding
        // explicite — le cas normal — rend NaN ici, et
        // Min(288,4 ; 288,4) - NaN - NaN = NaN. tient=True
        // suivait des deux comparaisons contre NaN, toujours
        // fausses : « hauteurUtile <= 0 » ne rejetait pas et
        // « hauteur > hauteurUtile » (EstimerHauteurBlocs)
        // ne partait jamais — les 3 000 blocs comptés sans
        // sortie anticipée le prouvent. WPF ne formate
        // jamais avec ce NaN : ComputePageMargin
        // (FlowDocument.cs) remplace chaque composante
        // « auto » par 1 × la hauteur de ligne du document.
        // La garde fait de même (substitut conservateur :
        // police du document × 1,4, le facteur d'estimation
        // ci-dessous), soustrait aussi le padding horizontal
        // (largeur symétrique de la hauteur), puis exige
        // hauteur et largeur utiles finies : tout NaN ou
        // Infini résiduel (taille réelle, viewport, padding
        // hostile) rend tient=False et le transitoire est
        // posé — jamais « tient » sur une valeur incohérente.
        // Le tenant légitime survit : ses valeurs sont
        // finies et réelles une fois le « auto » remplacé
        // comme WPF le remplace au formatage.
        double hauteurLignePage = PoliceSure(doc?.FontSize ?? boite.FontSize) * 1.4;
        PiegeMax04PaddingHaut = padding.Top;
        PiegeMax04PaddingBas = padding.Bottom;
        hauteurUtile = Math.Min(viewportHauteur, boiteHauteur)
            - ComposantePaddingSure(padding.Top, hauteurLignePage)
            - ComposantePaddingSure(padding.Bottom, hauteurLignePage);
        largeurUtile = Math.Min(viewportLargeur, boiteLargeur)
            - ComposantePaddingSure(padding.Left, hauteurLignePage)
            - ComposantePaddingSure(padding.Right, hauteurLignePage);
        PiegeMax04HauteurUtile = hauteurUtile;
        if (!Compat.EstFini(hauteurUtile) || !Compat.EstFini(largeurUtile)) return false;
        if (hauteurUtile <= 0 || largeurUtile <= 0) return false;
        return true;
    }

    // A1 (décision Samuel 2026-12-10) : preuve de
    // débordement par borne inférieure de hauteur. Là où
    // l'estimation « tient » surestime prudemment (0,54 ×
    // police par caractère, ligne 1,4 ×), la borne
    // inférieure sous-estime : caractères par ligne à
    // 0,30 × police (texte réel ≈ 0,46 ×), hauteur de
    // ligne 1,0 × police (Segoe UI ≈ 1,33 ×), marges auto
    // de paragraphe à 1,0 × police (réel : LineSpacing ×
    // police, ou LineHeight explicite exact), marges auto
    // des autres blocs à 0. La hauteur réelle formatée
    // vaut donc au moins la borne (à la marge de sécurité
    // près : polices exotiques à interligne < 1,0 ×) ; le
    // débordement n'est « prouvé » que si la borne dépasse
    // 1,5 × la hauteur utile — nettement au-delà, pas à
    // la limite. Traversée complète sans sortie anticipée
    // (compter des caractères coûte des microsecondes) :
    // tout bloc ou inline à hauteur imprévisible
    // (Table, BlockUIContainer, InlineUIContainer,
    // Figure, Floater), toute marge négative explicite et
    // tout viewport non fiable rendent la preuve fausse —
    // le comportement d'avant s'applique. La largeur
    // retenue est la pleine largeur utile : à largeur
    // réduite (barre Visible), la hauteur réelle ne peut
    // qu'augmenter, la borne reste une borne. Une preuve
    // trop optimiste résiduelle (espaces multiples
    // collapsées au formatage, interligne exotique) est
    // corrigée après le premier layout par
    // l'auto-correction de surLayout.
    private bool DebordementProuve(Controls.RichTextBox boite, ScrollViewer? scroll,
        FlowDocument? documentEntrant, string? texteEntrant)
    {
        FlowDocument? doc = documentEntrant ?? boite.Document;
        if (!EssayerDimensionsUtiles(boite, scroll, doc, out double largeurUtile, out double hauteurUtile))
        {
            PiegeMax04RaisonPreuve = "dimensions-inconnues";
            return false;
        }
        double seuil = hauteurUtile * 1.5;
        if (!Compat.EstFini(seuil) || seuil <= 0)
        {
            PiegeMax04RaisonPreuve = "seuil-invalide";
            return false;
        }
        if (texteEntrant != null)
        {
            double hauteurTexte = EstimerTexteHauteurMin(texteEntrant, boite.FontSize, largeurUtile);
            bool prouveTexte = hauteurTexte > seuil;
            PiegeMax04RaisonPreuve = prouveTexte
                ? $"texte-borne={PiegeMax04Nombre(hauteurTexte)}>seuil={PiegeMax04Nombre(seuil)}"
                : $"texte-borne={PiegeMax04Nombre(hauteurTexte)}<=seuil={PiegeMax04Nombre(seuil)}";
            return prouveTexte;
        }
        if (doc == null)
        {
            PiegeMax04RaisonPreuve = "document-absent";
            return false;
        }
        double hauteurMin = 0;
        if (!EstimerHauteurMinBlocs(doc.Blocks, ref hauteurMin, largeurUtile, seuil))
        {
            PiegeMax04RaisonPreuve = "estimation-non-fiable";
            return false;
        }
        bool prouve = Compat.EstFini(hauteurMin) && hauteurMin > seuil;
        PiegeMax04RaisonPreuve = prouve
            ? $"borne={PiegeMax04Nombre(hauteurMin)}>seuil={PiegeMax04Nombre(seuil)}"
            : $"borne={PiegeMax04Nombre(hauteurMin)}<=seuil={PiegeMax04Nombre(seuil)}";
        return prouve;
    }

    // Borne inférieure de hauteur du texte brut posé en un
    // paragraphe (même modèle que EstimerTexteTient,
    // facteurs optimistes) ; -1 si non fiable.
    private static double EstimerTexteHauteurMin(string texte, double police, double largeur)
    {
        if (!Compat.EstFini(police) || police <= 0) police = 12;
        double caracteresParLigne = Math.Max(1, largeur / (police * 0.30));
        if (!Compat.EstFini(caracteresParLigne)) return -1;
        long lignes = 0;
        int longueurSegment = 0;
        for (int i = 0; i <= texte.Length; i++)
        {
            if (i == texte.Length || texte[i] == '\n')
            {
                lignes += Math.Max(1, (long)Math.Ceiling(longueurSegment / caracteresParLigne));
                longueurSegment = 0;
            }
            else longueurSegment++;
        }
        // Marges auto du paragraphe unique : 2 × hauteur de
        // ligne, bornée à 1,0 × police par marge.
        return lignes * police + 2 * police;
    }

    // Borne inférieure de hauteur d'une collection de
    // blocs : fusion des marges comme l'estimation
    // « tient », facteurs optimistes. Faux = estimation
    // non fiable (bloc imprévisible, marge négative,
    // hauteur non finie) — aucune preuve n'est tirée.
    // seuil (optimisation STY-15, 2026-12-14) : la borne
    // ne sert qu'à la comparaison « > seuil » de
    // DebordementProuve — dès qu'elle le dépasse, le
    // verdict est acquis et le parcours s'arrête (borne
    // partielle toujours valide : les hauteurs ajoutées
    // sont positives ou nulles, marges négatives déjà
    // refusées ci-dessous). Sans lui, un tableau de
    // 20 000 cellules était traversé en entier à chaque
    // rendu d'aperçu alors que les premières rangées
    // prouvent déjà le débordement.
    private static bool EstimerHauteurMinBlocs(BlockCollection blocs, ref double hauteurMin, double largeur,
        double seuil = double.PositiveInfinity)
    {
        double margeBasPrecedente = 0;
        bool premier = true;
        foreach (Block bloc in blocs)
        {
            Thickness marge = bloc.Margin;
            if ((Compat.EstFini(marge.Top) && marge.Top < 0)
                || (Compat.EstFini(marge.Bottom) && marge.Bottom < 0))
                return false;
            double margeHaut = MargeBlocEffectiveMin(bloc, haut: true);
            double margeBas = MargeBlocEffectiveMin(bloc, haut: false);
            hauteurMin += premier ? margeHaut : Math.Max(margeBasPrecedente, margeHaut);
            premier = false;
            margeBasPrecedente = margeBas;
            switch (bloc)
            {
                case Paragraph paragraphe:
                    if (!EstimerHauteurMinParagraphe(paragraphe, ref hauteurMin, largeur)) return false;
                    break;
                case List liste:
                    foreach (ListItem item in liste.ListItems)
                    {
                        hauteurMin += MargeSure(item.Padding.Top) + MargeSure(item.Padding.Bottom);
                        if (!EstimerHauteurMinBlocs(item.Blocks, ref hauteurMin, largeur, seuil)) return false;
                        if (hauteurMin > seuil) return true;
                    }
                    break;
                case Section section:
                    if (!EstimerHauteurMinBlocs(section.Blocks, ref hauteurMin, largeur, seuil)) return false;
                    break;
                case Table tableau:
                    if (!EstimerHauteurMinTableau(tableau, ref hauteurMin, seuil)) return false;
                    break;
                default:
                    return false;
            }
            if (!Compat.EstFini(hauteurMin)) return false;
            if (hauteurMin > seuil) return true;
        }
        hauteurMin += margeBasPrecedente;
        return Compat.EstFini(hauteurMin);
    }

    // Borne inférieure de hauteur d'un tableau (push 234,
    // STY-15) : sans elle, DebordementProuve rendait
    // « estimation-non-fiable » sur tout document à
    // tableau, la barre restait au transitoire restauré
    // avant la passe froide, et un tableau géant payait
    // le double formatage Auto à chaque rendu frais.
    // Borne par rangée : le maximum, sur ses cellules, de
    // (borne des blocs de la cellule + padding vertical
    // de la cellule) — la hauteur réelle d'une rangée
    // vaut au moins celle de chacune de ses cellules.
    // Les paragraphes de cellule sont bornés à largeur
    // infinie (une ligne par paragraphe, plus les sauts
    // explicites) : aucune hypothèse sur les largeurs de
    // colonne (étoile, fixe ou auto), la borne ne peut
    // que sous-estimer. Bordures et CellSpacing ignorés
    // (ils n'ajoutent que de la hauteur réelle). Padding
    // négatif ou non fini, bloc imprévisible dans une
    // cellule : non fiable, aucune preuve. Parcours
    // borné : au-delà du plafond de cellules, la borne
    // partielle accumulée reste une borne inférieure
    // valide. Une preuve trop optimiste résiduelle est
    // corrigée par l'auto-correction de surLayout, comme
    // pour les paragraphes.
    private static bool EstimerHauteurMinTableau(Table tableau, ref double hauteurMin,
        double seuil = double.PositiveInfinity)
    {
        const int PlafondCellules = 200_000;
        int cellulesVues = 0;
        foreach (TableRowGroup groupe in tableau.RowGroups)
        {
            foreach (TableRow ligne in groupe.Rows)
            {
                double borneRangee = 0;
                foreach (TableCell cellule in ligne.Cells)
                {
                    if (++cellulesVues > PlafondCellules) return Compat.EstFini(hauteurMin);
                    Thickness pad = cellule.Padding;
                    if (!Compat.EstFini(pad.Top) || !Compat.EstFini(pad.Bottom)
                        || pad.Top < 0 || pad.Bottom < 0) return false;
                    double borneCellule = 0;
                    if (!EstimerHauteurMinBlocs(cellule.Blocks, ref borneCellule, 1e12))
                        return false;
                    borneRangee = Math.Max(borneRangee, borneCellule + pad.Top + pad.Bottom);
                }
                hauteurMin += borneRangee;
                if (!Compat.EstFini(hauteurMin)) return false;
                // Sortie dès le seuil (voir
                // EstimerHauteurMinBlocs) : la borne
                // partielle dépasse déjà le seuil, les
                // rangées restantes ne peuvent que
                // l'augmenter.
                if (hauteurMin > seuil) return true;
            }
        }
        return Compat.EstFini(hauteurMin);
    }

    // Marge verticale bornée inférieurement : marge auto
    // de paragraphe = hauteur de ligne du formatage
    // (LineHeight explicite exact, sinon LineSpacing ×
    // police, bornée à 1,0 × police) ; marge auto des
    // autres blocs = 0 (leur défaut formaté peut valoir
    // 0) ; marge explicite = sa valeur sûre.
    private static double MargeBlocEffectiveMin(Block bloc, bool haut)
    {
        Thickness marge = bloc.Margin;
        bool auto = double.IsNaN(marge.Left) && double.IsNaN(marge.Right)
            && double.IsNaN(marge.Top) && double.IsNaN(marge.Bottom);
        if (!auto) return MargeSure(haut ? marge.Top : marge.Bottom);
        if (bloc is Paragraph paragraphe)
        {
            if (Compat.EstFini(paragraphe.LineHeight) && paragraphe.LineHeight >= 0)
                return paragraphe.LineHeight;
            return PoliceSure(paragraphe.FontSize);
        }
        return 0;
    }

    private static bool EstimerHauteurMinParagraphe(Paragraph paragraphe, ref double hauteurMin, double largeur)
    {
        double police = PoliceSure(paragraphe.FontSize);
        long caracteres = 0;
        int sauts = 0;
        if (!CompterInlinesEstimation(paragraphe.Inlines, ref caracteres, ref sauts, ref police)) return false;
        double caracteresParLigne = Math.Max(1, largeur / (police * 0.30));
        if (!Compat.EstFini(caracteresParLigne)) return false;
        long lignes = Math.Max(1, (long)Math.Ceiling(caracteres / caracteresParLigne)) + sauts;
        hauteurMin += lignes * police;
        return Compat.EstFini(hauteurMin);
    }

    private static bool EstimerTexteTient(string texte, double police, double largeur, double hauteurUtile)
    {
        if (!Compat.EstFini(police) || police <= 0) police = 12;
        double caracteresParLigne = Math.Max(1, largeur / (police * 0.54));
        if (!Compat.EstFini(caracteresParLigne)) return false;
        double hauteurLigne = police * 1.4;
        // MAX-04 attribution : le texte brut est posé en UN
        // paragraphe (SyncTextToInner) dont les marges auto valent
        // une hauteur de ligne en haut et en bas au formatage (voir
        // MargeBlocEffective) — 2 lignes de marge que l'estimation
        // ignorait. Négligeable sur un gros texte, compté pour la
        // fidélité du modèle.
        double margesParagraphe = 2 * hauteurLigne;
        long lignes = 0;
        int longueurSegment = 0;
        for (int i = 0; i <= texte.Length; i++)
        {
            if (i == texte.Length || texte[i] == '\n')
            {
                lignes += Math.Max(1, (long)Math.Ceiling(longueurSegment / caracteresParLigne));
                longueurSegment = 0;
                PiegeMax04HauteurEstimee = lignes * hauteurLigne + margesParagraphe;
                PiegeMax04BlocsComptes = (int)Math.Min(lignes, int.MaxValue);
                if (lignes * hauteurLigne + margesParagraphe > hauteurUtile) return false;
            }
            else longueurSegment++;
        }
        return lignes * hauteurLigne + margesParagraphe <= hauteurUtile;
    }

    private static bool EstimerHauteurBlocs(BlockCollection blocs, ref double hauteur, double largeur, double hauteurUtile, ref int blocsComptes)
    {
        // MAX-04 attribution : les marges verticales de blocs
        // adjacents ne s'additionnent pas au formatage WPF —
        // l'espacement entre deux blocs vaut la plus grande des deux
        // marges en regard (fusion des marges), la marge du haut du
        // premier bloc et celle du bas du dernier comptent en
        // entier. L'ancienne addition Top+Bottom par bloc
        // surestimait les marges explicites, et MargeSure(NaN)=0
        // sous-estimait les marges « auto » (voir
        // MargeBlocEffective) : les deux erreurs se compensent par
        // hasard sur certains documents et se cumulent sur d'autres
        // — le journal 121 mesure la sous-estimation (hEst 5 040
        // contre extent réel 9 560). Ici : espacement fusionné entre
        // blocs voisins de cette collection, bords en entier ; les
        // collections imbriquées (Section, ListItem) ajoutent leurs
        // bords en entier sans fusionner avec le parent —
        // surestimation bornée d'au plus une marge par frontière,
        // sens conservateur (transitoire posé).
        double margeBasPrecedente = 0;
        bool premier = true;
        foreach (Block bloc in blocs)
        {
            blocsComptes++;
            double margeHaut = MargeBlocEffective(bloc, haut: true);
            double margeBas = MargeBlocEffective(bloc, haut: false);
            hauteur += premier ? margeHaut : Math.Max(margeBasPrecedente, margeHaut);
            premier = false;
            margeBasPrecedente = margeBas;
            switch (bloc)
            {
                case Paragraph paragraphe:
                    if (!EstimerHauteurParagraphe(paragraphe, ref hauteur, largeur)) return false;
                    break;
                case List liste:
                    foreach (ListItem item in liste.ListItems)
                    {
                        hauteur += MargeSure(item.Padding.Top) + MargeSure(item.Padding.Bottom);
                        if (!EstimerHauteurBlocs(item.Blocks, ref hauteur, largeur, hauteurUtile, ref blocsComptes)) return false;
                    }
                    break;
                case Section section:
                    if (!EstimerHauteurBlocs(section.Blocks, ref hauteur, largeur, hauteurUtile, ref blocsComptes)) return false;
                    break;
                default:
                    // Table, BlockUIContainer et tout bloc
                    // inconnu : hauteur imprévisible sans
                    // formatage — estimation non fiable, le
                    // transitoire sera posé (comportement
                    // d'avant le raffinement).
                    return false;
            }
            // Borne inférieure de la hauteur finale : la
            // marge du bas en attente comptera au moins en
            // entier si ce bloc est le dernier, et au moins
            // autant via la fusion sinon.
            if (!Compat.EstFini(hauteur) || hauteur + margeBasPrecedente > hauteurUtile) return false;
        }
        hauteur += margeBasPrecedente;
        return Compat.EstFini(hauteur) && hauteur <= hauteurUtile;
    }

    // Marge verticale effective d'un bloc au formatage
    // (MAX-04 attribution, journal 121). Le défaut de
    // Block.Margin est « auto » (Thickness NaN — le
    // journal 121 lit marge=Auto,Auto,Auto,Auto sur le
    // paragraphe tenant) et WPF ne formate pas avec 0 :
    // Paragraph.GetDefaultMarginValue (Paragraph.cs)
    // remplace une marge auto par Thickness(0, ligne, 0,
    // ligne), ligne = LineHeight explicite sinon
    // FontFamily.LineSpacing x FontSize (Segoe UI
    // 1,33 x 12 = 15,9). MargeSure(NaN)=0 rendait donc
    // l'estimation aveugle à ~16 px par paragraphe :
    // 300 paragraphes tenant estimés 5 040, formatés
    // 9 560 (300 lignes + 301 marges fusionnées, à
    // 15,86 près — journal 121 : ScrollableHeight 3 592
    // sur viewport 5 968,4). Ici, marge auto (les
    // quatre composantes NaN, IsMarginAuto de
    // Paragraph.cs) -> hauteur de ligne d'estimation du
    // bloc (1,4 x police, LineHeight explicite plus
    // grand honoré — le facteur 1,4 reste conservateur
    // face au 1,33 réel) ; marge partiellement NaN ou
    // explicite -> MargeSure par composante, comme
    // avant. Pour un bloc autre que Paragraph, le même
    // substitut s'applique : le défaut auto y est le
    // même, et le sens reste conservateur (transitoire
    // posé plutôt que « tient » faux).
    private static double MargeBlocEffective(Block bloc, bool haut)
    {
        Thickness marge = bloc.Margin;
        bool auto = double.IsNaN(marge.Left) && double.IsNaN(marge.Right)
            && double.IsNaN(marge.Top) && double.IsNaN(marge.Bottom);
        if (!auto) return MargeSure(haut ? marge.Top : marge.Bottom);
        double police = PoliceSure(bloc.FontSize);
        double hauteurLigne = police * 1.4;
        if (bloc is Paragraph paragraphe
            && Compat.EstFini(paragraphe.LineHeight) && paragraphe.LineHeight > 0)
            hauteurLigne = Math.Max(hauteurLigne, paragraphe.LineHeight);
        return hauteurLigne;
    }

    private static bool EstimerHauteurParagraphe(Paragraph paragraphe, ref double hauteur, double largeur)
    {
        double police = PoliceSure(paragraphe.FontSize);
        long caracteres = 0;
        int sauts = 0;
        if (!CompterInlinesEstimation(paragraphe.Inlines, ref caracteres, ref sauts, ref police)) return false;
        double caracteresParLigne = Math.Max(1, largeur / (police * 0.54));
        if (!Compat.EstFini(caracteresParLigne)) return false;
        long lignes = Math.Max(1, (long)Math.Ceiling(caracteres / caracteresParLigne)) + sauts;
        double hauteurLigne = police * 1.4;
        if (Compat.EstFini(paragraphe.LineHeight) && paragraphe.LineHeight > 0)
            hauteurLigne = Math.Max(hauteurLigne, paragraphe.LineHeight);
        hauteur += lignes * hauteurLigne;
        return true;
    }

    private static bool CompterInlinesEstimation(InlineCollection inlines, ref long caracteres, ref int sauts, ref double police)
    {
        foreach (Inline inline in inlines)
        {
            police = Math.Max(police, PoliceSure(inline.FontSize));
            switch (inline)
            {
                case Run run:
                    caracteres += run.Text.Length;
                    break;
                case LineBreak:
                    sauts++;
                    break;
                case Span span:
                    if (!CompterInlinesEstimation(span.Inlines, ref caracteres, ref sauts, ref police)) return false;
                    break;
                default:
                    // InlineUIContainer, Figure, Floater :
                    // hauteur d'interface imprévisible.
                    return false;
            }
        }
        return true;
    }

    private static double PoliceSure(double police)
        => Compat.EstFini(police) && police > 0 ? police : 12;

    private static double MargeSure(double marge)
        => Compat.EstFini(marge) && marge > 0 ? marge : 0;

    // Composante de PagePadding pour l'estimation : finie et >=
    // 0 -> telle quelle (IsValidPagePadding n'admet que NaN «
    // auto » ou fini >= 0) ; NaN ou toute valeur non
    // finie/négative -> substitut 1 × hauteur de ligne, comme
    // ComputePageMargin au formatage WPF.
    private static double ComposantePaddingSure(double composante, double substitut)
        => Compat.EstFini(composante) && composante >= 0 ? composante : substitut;

    private static bool CompterCaracteresBlocs(BlockCollection blocs, ref long caracteres)
    {
        foreach (Block bloc in blocs)
        {
            switch (bloc)
            {
                case Paragraph paragraphe:
                    if (CompterCaracteresInlines(paragraphe.Inlines, ref caracteres)) return true;
                    break;
                case List liste:
                    foreach (ListItem item in liste.ListItems)
                        if (CompterCaracteresBlocs(item.Blocks, ref caracteres)) return true;
                    break;
                case Table tableau:
                    foreach (TableRowGroup groupe in tableau.RowGroups)
                        foreach (TableRow ligne in groupe.Rows)
                            foreach (TableCell cellule in ligne.Cells)
                                if (CompterCaracteresBlocs(cellule.Blocks, ref caracteres)) return true;
                    break;
                case Section section:
                    if (CompterCaracteresBlocs(section.Blocks, ref caracteres)) return true;
                    break;
            }
        }
        return caracteres > 50000;
    }

    private static bool CompterCaracteresInlines(InlineCollection inlines, ref long caracteres)
    {
        foreach (Inline inline in inlines)
        {
            if (inline is Run run) caracteres += run.Text.Length;
            else if (inline is LineBreak) caracteres++;
            else if (inline is Span span && CompterCaracteresInlines(span.Inlines, ref caracteres)) return true;
            if (caracteres > 50000) return true;
        }
        return false;
    }

    private void RendreApercu()
    {
        EntrerFenetrePose();
        try { RendreApercuInterne(); }
        finally { SortirFenetrePose(); }
    }

    private void RendreApercuInterne()
    {
        if (_previewBox == null || !MarkdownPreview) return;
        ScrollViewer? scroll = ObtenirScrollViewerInterne(_previewBox, ref _scrollApercu);
        double offset = scroll?.VerticalOffset ?? 0;
        string sourceActuelle = Text ?? string.Empty;
        if (!_editionEnCours && !_apercuEditionTouchee
            && _apercuDocCache != null
            && ReferenceEquals(_previewBox.Document, _apercuDocCache)
            && string.Equals(sourceActuelle, _apercuSourceCache, StringComparison.Ordinal))
        {
            if (scroll != null && offset > 0)
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded,
                    () => scroll.ScrollToVerticalOffset(offset));
            }
            return;
        }
        // Rendu via le même parseur et le même renderer que les
        // consommateurs de la librairie, mais par la variante
        // interne sans handler d'ouverture par lien : dans la
        // surface du contrôle, l'entonnoir unique
        // (Lien_RequestNavigate) possède le clic et lève
        // LinkClicked avant toute ouverture. La
        // correspondance bloc rendu ↔ source se reconstruit en
        // zippant les blocs du modèle et ceux du document rendu
        // (un Block WPF par bloc du modèle, dans l'ordre — sauf
        // grand tableau découpé en morceaux, lot 274 : chaque
        // morceau se relie à la source entière du tableau, les
        // comptes par bloc du modèle donnent le zip exact).
        string source = Text ?? string.Empty;
        MarkdownDocument modele = MarkdownParser.Parse(source);
        // Troncature signalée : au-delà des plafonds
        // (MaxBlocks/MaxInlines), des blocs manquent à l'aperçu sans
        // le dire — la barre de statut porte la mention tant que le
        // rendu est tronqué. Le chemin cache ci-dessus garde la même
        // source, donc le même état.
        if (modele.Truncated != _apercuTronque)
        {
            _apercuTronque = modele.Truncated;
            RefreshStatusBar();
        }
        FlowDocument rendu = MarkdownRenderer.RenderInterneAvecCorrespondance(
            modele, out int[] blocsParBlocModele);
        _blocsApercu = new List<BlocSource>(rendu.Blocks.Count);
        using IEnumerator<Block> enumRendu = rendu.Blocks.GetEnumerator();
        for (int i = 0; i < modele.Blocks.Count && i < blocsParBlocModele.Length; i++)
        {
            MarkdownBlock blocModele = modele.Blocks[i];
            string sourceBloc = source.Substring(
                blocModele.SourceStart, blocModele.SourceLength);
            for (int k = 0; k < blocsParBlocModele[i] && enumRendu.MoveNext(); k++)
            {
                _blocsApercu.Add(new BlocSource(
                    enumRendu.Current,
                    blocModele.SourceStart,
                    blocModele.SourceLength,
                    sourceBloc));
            }
        }
        // Gros rendu : barre préparée avant la première
        // mesure (voir PreparerBarrePourGrosDocument). Le
        // critère porte sur le document rendu (push 234,
        // STY-15) : un tableau géant ne compte qu'un bloc
        // modèle, le compte de blocs manquait sa masse de
        // formatage et l'aperçu payait le double formatage
        // Auto (pleine largeur, puis largeur finale quand
        // la barre apparaît).
        if (DocumentEstGros(rendu))
            PreparerBarrePourGrosDocument(_previewBox, rendu);
        DebutRemplacementPilote(_previewBox);
        try
        {
            _previewBox.Document = rendu;
            // Le document rendu vient d'être parenté à
            // l'aperçu : forcer la coercion IsEnabled pour
            // que FlowDocument.IsEnabledCore relise
            // IsDocumentEnabled de l'aperçu (liens invocables
            // souris/UIA, journal 288 LNK-11/12/13) au lieu
            // d'une valeur coercée avant parentage.
            rendu.CoerceValue(ContentElement.IsEnabledProperty);
        }
        finally
        {
            FinRemplacementPilote(_previewBox);
        }
        // Nouvelle instance : les segments de la carte de recherche
        // pointent dans l'ancien rendu. Le chemin cache ci-dessus
        // garde la meme instance et n'invalide pas.
        InvaliderCarteRecherche();
        _apercuSourceCache = source;
        _apercuDocCache = rendu;
        _apercuEditionTouchee = false;
        if (scroll != null && offset > 0)
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded,
                () => scroll.ScrollToVerticalOffset(offset));
        }
    }

    // Bouton gauche enfoncé dans l'aperçu : on note le point. L'édition
    // d'un bloc part au relâchement (voir PreviewBox_PreviewMouseLeftButtonUp),
    // pour laisser la sélection de texte (glisser-copier) fonctionner.
    private void PreviewBox_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_previewBox == null || sender != _previewBox) return;
        _pointSourisApercu = e.GetPosition(_previewBox);
        _sourisApercuEnfoncee = true;
        _lienApercuPresseUri = null;
        _lienApercuPresseTexte = null;
        // Édition de bloc en cours + pression sur un lien :
        // capturer l'intention avant tout re-rendu de
        // confirmation (journal 289, LNK-12, voir les champs
        // _lienApercuPresse*). Même test de point que le Up
        // (accrochage inclus) : un clic que le Up traiterait
        // comme lien est capturé, un clic de bloc ne l'est
        // pas. Hors édition, rien n'est capturé : le natif
        // navigue tout seul (LNK-11).
        if (_editionEnCours && MarkdownPreview && !IsReadOnly
            && MarkdownBlockEditingEnabled)
        {
            TextPointer? position =
                _previewBox.GetPositionFromPoint(_pointSourisApercu, true);
            if (position != null && LienAuPoint(position) is Hyperlink lien
                && lien.NavigateUri != null)
            {
                _lienApercuPresseUri = lien.NavigateUri;
                _lienApercuPresseTexte = TexteLienBorne(lien, out _);
            }
        }
    }

    // Lien du rendu courant correspondant à l'intention
    // capturée au Down (même Uri et même libellé), ou null
    // si la confirmation l'a fait disparaître. Parcours de
    // l'arbre logique du document d'aperçu, borné.
    private Hyperlink? ChercherLienApercuPresse()
    {
        if (_previewBox?.Document == null || _lienApercuPresseUri == null)
            return null;
        var pile = new Stack<DependencyObject>();
        pile.Push(_previewBox.Document);
        int pas = 0;
        while (pile.Count > 0 && pas < 100_000)
        {
            pas++;
            DependencyObject courant = pile.Pop();
            if (courant is Hyperlink lien
                && lien.NavigateUri != null
                && lien.NavigateUri.Equals(_lienApercuPresseUri)
                && string.Equals(TexteLienBorne(lien, out _),
                    _lienApercuPresseTexte, StringComparison.Ordinal))
            {
                return lien;
            }
            foreach (object enfant in LogicalTreeHelper.GetChildren(courant))
            {
                if (enfant is DependencyObject dep) pile.Push(dep);
            }
        }
        return null;
    }

    /// <summary>
    /// Relâchement du bouton gauche dans l'aperçu : un clic simple
    /// (sans glissement, sans sélection) sur un bloc rendu révèle sa
    /// source Markdown pour l'éditer. Un clic sous le dernier bloc
    /// (ou dans un aperçu vide) commence un nouveau bloc à la fin du
    /// document. Les liens restent des liens : un clic sur un lien
    /// navigue, il n'édite pas. IsReadOnly désactive tout ça.
    /// </summary>
    private void PreviewBox_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_previewBox == null || sender != _previewBox) return;
        // Down non vu : si le PreviewMouseLeftButtonDown a été
        // marqué traité avant notre handler malgré handledEventsToo
        // (capture prise par un autre élément), on traite quand même
        // le relâchement comme un clic (pas de test de glissement,
        // faute de point de départ) au lieu de ne rien faire.
        bool pointDepartConnu = _sourisApercuEnfoncee;
        _sourisApercuEnfoncee = false;
        // Intention de lien capturée au Down (journal 289,
        // LNK-12) : consommée ici, une seule fois, quel que
        // soit le chemin de sortie ci-dessous.
        Uri? lienPresseUri = _lienApercuPresseUri;
        string? lienPresseTexte = _lienApercuPresseTexte;
        _lienApercuPresseUri = null;
        _lienApercuPresseTexte = null;
        if (!MarkdownPreview || IsReadOnly || !MarkdownBlockEditingEnabled) return;

        // Clic dans le champ d'édition du bloc : le TextBox gère
        // lui-même (curseur, sélection), on ne touche à rien.
        if (_editeurBloc != null
            && e.OriginalSource is DependencyObject source
            && EstDescendantDe(source, _editeurBloc)) return;

        // Clic sur la barre de défilement de l'aperçu : défilement
        // seulement, jamais d'édition de bloc.
        if (e.OriginalSource is DependencyObject sourceScroll
            && EstDansBarreDefilement(sourceScroll)) return;

        Point point = e.GetPosition(_previewBox);

        // Point hors des bornes de l'aperçu (position d'appareil
        // périmée d'un clic synthétique, capture perdue) : aucun
        // bloc ne peut être visé, on ne fait rien plutôt que
        // d'éditer un bloc au hasard (TXT-17).
        if (point.X < 0 || point.Y < 0
            || point.X > _previewBox.ActualWidth
            || point.Y > _previewBox.ActualHeight) return;

        // Glissement : l'utilisateur sélectionne du texte rendu pour
        // le copier, pas d'édition. Même chose si une sélection
        // existe déjà (double-clic = mot sélectionné). Sans point de
        // départ connu (Down non vu), pas de test de glissement.
        if (pointDepartConnu
            && (Math.Abs(point.X - _pointSourisApercu.X) > 5
                || Math.Abs(point.Y - _pointSourisApercu.Y) > 5)) return;
        // Sélection non vide : glisser-copier, pas d'édition.
        // Exception : une pression capturée sur un lien
        // pendant une édition — le Down dans l'aperçu a pu
        // poser une sélection (ancre du TextEditor) alors que
        // le geste est un clic de lien, pas une sélection
        // (journal 289, LNK-12) ; le test de glissement
        // ci-dessus reste la garde du geste.
        if (lienPresseUri == null
            && _previewBox.Selection != null && !_previewBox.Selection.IsEmpty) return;

        // Confirmation du clic dans l'aperçu : la perte de focus
        // clavier vers l'aperçu ne confirme PAS — NewFocus
        // aperçu/fenêtre/ null est la signature du vol de focus WPF
        // (réévaluation pendant les re-layouts d'ouverture, TXT-17)
        // et EditeurBloc_LostKeyboardFocus refocalise l'éditeur.
        // C'est donc ce gestionnaire souris qui confirme un vrai
        // clic dans l'aperçu, puis rouvre le bloc cliqué ; un geste
        // vers un autre contrôle focalisable confirme par la perte
        // de focus. On confirme ici, puis on refait le test de
        // position sur le nouveau rendu.
        bool editionConfirmee = _editionEnCours;
        if (_editionEnCours) TerminerEditionBloc(annuler: false);
        _previewBox.UpdateLayout();

        // Lien pressé pendant l'édition (journal 289,
        // LNK-12) : honorer l'intention capturée au Down sur
        // le lien correspondant du rendu courant. Ni le
        // point du Up (le re-rendu a pu décaler le lien : le
        // champ d'édition n'a pas la hauteur du paragraphe
        // confirmé), ni l'état d'édition au Up (la
        // confirmation a pu partir dès le Down, par perte de
        // focus) ne décident — c'était le trou du correctif
        // journal 288 (0 levée au journal 289 malgré un clic
        // OS prouvé dans le lien). Handled supprime la
        // navigation native du lien détaché / jamais pressé :
        // une seule levée. Lien disparu à la confirmation :
        // rien à activer, et surtout pas d'éditeur de bloc
        // sur le bloc du lien cliqué.
        if (lienPresseUri != null)
        {
            _lienApercuPresseUri = lienPresseUri;
            _lienApercuPresseTexte = lienPresseTexte;
            Hyperlink? cible = ChercherLienApercuPresse();
            _lienApercuPresseUri = null;
            _lienApercuPresseTexte = null;
            e.Handled = true;
            if (cible != null && cible.IsEnabled) cible.DoClick();
            return;
        }

        TextPointer? position = _previewBox.GetPositionFromPoint(point, true);
        if (position != null && EstDansLien(position))
        {
            // Clic sur un lien d'un autre bloc pendant une
            // édition : la confirmation ci-dessus a re-rendu
            // l'aperçu, le Hyperlink visé au Down n'existe
            // plus dans le document — la route du
            // MouseLeftButtonUp natif part d'un élément
            // détaché et n'atteint jamais l'entonnoir
            // LinkClicked (journal 288, LNK-12 : 0 levée).
            // On dispatche donc nous-mêmes le clic sur le
            // lien du NOUVEAU rendu au même point (DoClick,
            // même chemin que UIA Invoke), et Handled
            // supprime la navigation native détachée (une
            // seule levée). Sans édition en cours, rien ne
            // change : le natif navigue tout seul.
            if (editionConfirmee && LienAuPoint(position) is Hyperlink lien
                && lien.IsEnabled)
            {
                e.Handled = true;
                lien.DoClick();
            }
            return;
        }

        // Zone d'ajout d'abord (TXT-17) : sous le dernier bloc,
        // la position accrochée tombe à la fin du dernier bloc —
        // sans cette priorité, le test de bloc l'éditerait au
        // lieu d'en commencer un nouveau.
        if (EstZoneAjout(point))
        {
            CommencerEditionNouveauBloc();
            e.Handled = true;
            return;
        }

        BlocSource? bloc = BlocAuPoint(point, out int offsetRendu);
        if (bloc != null)
        {
            CommencerEditionBloc(bloc, offsetRendu);
            e.Handled = true;
        }
    }

    /// <summary>
    /// Clavier dans l'aperçu : Entrée ou F2 sur le bloc du curseur
    /// révèle sa source (chemin clavier de l'édition de bloc, sans
    /// souris). Le reste du clavier garde le comportement normal du
    /// RichTextBox en lecture seule (flèches, sélection, copie).
    /// </summary>
    private void PreviewBox_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_previewBox == null || sender != _previewBox) return;
        if (!MarkdownPreview || IsReadOnly || !MarkdownBlockEditingEnabled || _editionEnCours) return;
        if (e.Key != Key.Enter && e.Key != Key.F2) return;
        TextPointer? curseur = _previewBox.CaretPosition;
        if (curseur == null) return;
        foreach (BlocSource bloc in _blocsApercu)
        {
            if (curseur.CompareTo(bloc.Bloc.ContentStart) >= 0
                && curseur.CompareTo(bloc.Bloc.ContentEnd) <= 0)
            {
                int offset = new TextRange(bloc.Bloc.ContentStart, curseur).Text.Length;
                CommencerEditionBloc(bloc, offset);
                e.Handled = true;
                return;
            }
        }
    }

    // Retrouve le bloc rendu sous un point de l'aperçu. Le point doit
    // être dans la hauteur du bloc : un clic dans le vide sous le
    // document ne doit pas éditer le dernier bloc (c'est la zone
    // d'ajout, voir EstZoneAjout). offsetRendu = position du clic en
    // caractères de texte rendu dans le bloc (sert à placer le
    // curseur dans la source, approximativement : les marqueurs
    // Markdown **, #, - décalent le compte).
    private BlocSource? BlocAuPoint(Point point, out int offsetRendu)
    {
        offsetRendu = 0;
        if (_previewBox == null) return null;
        TextPointer? position = _previewBox.GetPositionFromPoint(point, true);
        if (position == null) return null;
        // Le bloc est choisi par la position accrochée seule
        // (TXT-17) : GetPositionFromPoint(snap) a déjà tranché
        // le bloc le plus proche du point. L'ancien test de
        // tolérance verticale rendait null dès que le point
        // sortait des bornes du bloc accrochée (marges,
        // écarts d'espace de coordonnées bordure/padding,
        // position d'appareil légèrement décalée) et le clic
        // ne faisait rien — en session complète, aucun bloc
        // ne s'ouvrait. Le vide sous le dernier bloc reste
        // la zone d'ajout, testée avant par l'appelant.
        foreach (BlocSource bloc in _blocsApercu)
        {
            if (position.CompareTo(bloc.Bloc.ContentStart) < 0
                || position.CompareTo(bloc.Bloc.ContentEnd) > 0) continue;
            offsetRendu = new TextRange(bloc.Bloc.ContentStart, position).Text.Length;
            return bloc;
        }
        // Position entre deux blocs (frontière de structure) :
        // le bloc le plus proche verticalement, pour qu'un
        // clic dans un interligne édite quand même un bloc.
        BlocSource? proche = null;
        double distanceProche = double.MaxValue;
        foreach (BlocSource bloc in _blocsApercu)
        {
            Rect haut = bloc.Bloc.ContentStart.GetCharacterRect(LogicalDirection.Forward);
            Rect bas = bloc.Bloc.ContentEnd.GetCharacterRect(LogicalDirection.Backward);
            if (haut.IsEmpty || bas.IsEmpty) continue;
            double distance = point.Y < haut.Top
                ? haut.Top - point.Y
                : point.Y > bas.Bottom ? point.Y - bas.Bottom : 0;
            if (distance < distanceProche)
            {
                distanceProche = distance;
                proche = bloc;
            }
        }
        if (proche != null)
        {
            // Garde : TextRange lève ArgumentException si la position
            // accrochée est avant le début du bloc le plus proche
            // (frontière de structure, liste, conteneur) — un clic dans
            // un interligne crashait le handler souris. Position avant
            // le bloc : caret au début.
            offsetRendu = position.CompareTo(proche.Bloc.ContentStart) < 0
                ? 0
                : new TextRange(proche.Bloc.ContentStart, position).Text.Length;
        }
        return proche;
    }

    // Zone d'ajout : le vide sous le dernier bloc rendu (ou tout
    // l'aperçu quand le document est vide). Un clic là commence un
    // nouveau bloc à la fin du document, comme dans Obsidian.
    private bool EstZoneAjout(Point point)
    {
        if (_blocsApercu.Count == 0) return true;
        Rect bas = _blocsApercu[^1].Bloc.ContentEnd.GetCharacterRect(LogicalDirection.Backward);
        if (bas.IsEmpty) return false;
        return point.Y > bas.Bottom + 2 + _blocsApercu[^1].Bloc.Margin.Bottom;
    }

    // Vrai si la position est dans un lien Markdown rendu : le clic
    // doit naviguer (comportement d'origine), pas éditer le bloc.
    private static bool EstDansLien(TextPointer position)
        => LienAuPoint(position) != null;

    // Hyperlink contenant la position, ou null (même remontée
    // que l'ancien EstDansLien, qui en est maintenant le test).
    private static Hyperlink? LienAuPoint(TextPointer position)
    {
        DependencyObject? courant = position.Parent;
        while (courant is Inline inline)
        {
            if (inline is Hyperlink lien) return lien;
            courant = inline.Parent;
        }
        return null;
    }

    // Vrai si l'élément est dans une barre de défilement (piste,
    // flèches, curseur) : un clic là fait défiler, il n'édite pas.
    private static bool EstDansBarreDefilement(DependencyObject? element)
    {
        DependencyObject? courant = element;
        while (courant != null)
        {
            if (courant is Controls.Primitives.ScrollBar) return true;
            courant = courant is Visual || courant is Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(courant)
                : LogicalTreeHelper.GetParent(courant);
        }
        return false;
    }

    // Vrai si element est ancetre ou un de ses descendants visuels
    // (sert à reconnaître un clic dans le champ d'édition du bloc).
    private static bool EstDescendantDe(DependencyObject? element, DependencyObject ancetre)
    {
        DependencyObject? courant = element;
        while (courant != null)
        {
            if (courant == ancetre) return true;
            courant = courant is Visual || courant is Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(courant)
                : LogicalTreeHelper.GetParent(courant);
        }
        return false;
    }

    /// <summary>
    /// Révèle la source d'un bloc rendu : le bloc est remplacé, dans
    /// l'aperçu, par un champ d'édition (TextBox) pré-rempli avec la
    /// source Markdown du bloc. Un seul bloc en édition à la fois.
    /// Le curseur est placé près du point cliqué (exact pour un
    /// paragraphe simple, approximatif quand des marqueurs Markdown
    /// précèdent le clic dans le bloc).
    /// </summary>
    private void CommencerEditionBloc(BlocSource bloc, int offsetRendu)
    {
        if (_previewBox == null || !MarkdownPreview || IsReadOnly || !MarkdownBlockEditingEnabled) return;
        if (_editionEnCours) TerminerEditionBloc(annuler: false);
        FlowDocument doc = _previewBox.Document;
        if (!doc.Blocks.Contains(bloc.Bloc)) return; // rendu périmé

        _editionIndexBloc = _blocsApercu.IndexOf(bloc);
        _editionDebut = bloc.Debut;
        _editionLongueur = bloc.Longueur;
        _editionSourceOriginale = bloc.Source;
        _editionPrefixe = string.Empty;
        _compteursBaseMots = CompterMots(Text ?? string.Empty);
        _compteursBaseCaracteres = (Text ?? string.Empty).Length;

        Controls.TextBox editeur = CreerEditeurBloc(bloc.Source);
        var conteneur = new BlockUIContainer(editeur) { Margin = bloc.Bloc.Margin };
        doc.Blocks.InsertBefore(bloc.Bloc, conteneur);
        doc.Blocks.Remove(bloc.Bloc);
        _editeurBloc = editeur;
        _editionEnCours = true;
        _editionEtablie = false;
        _apercuEditionTouchee = true; // le document d'aperçu va être muté (cache TXT-03)
        // Le bloc rendu vient de quitter le document : la carte de
        // recherche contient ses pointeurs morts.
        InvaliderCarteRecherche();
        _positionRecherche = -1;

        int caret = Compat.Borner(offsetRendu, 0, editeur.Text.Length);
        FocaliserEditeurBloc(editeur, conteneur, caret);
    }

    /// <summary>
    /// Commence un nouveau bloc à la fin du document (clic dans le
    /// vide sous le dernier bloc, ou aperçu vide) : un champ
    /// d'édition vide est ajouté à la fin de l'aperçu. À la
    /// confirmation, le texte tapé est ajouté à Text, précédé des
    /// retours à la ligne qu'il faut pour en faire un nouveau bloc
    /// Markdown. Un champ laissé vide (ou que des espaces) ne change
    /// rien.
    /// </summary>
    private void CommencerEditionNouveauBloc()
    {
        if (_previewBox == null || !MarkdownPreview || IsReadOnly || !MarkdownBlockEditingEnabled) return;
        if (_editionEnCours) TerminerEditionBloc(annuler: false);
        string texte = Text ?? string.Empty;
        _editionIndexBloc = _blocsApercu.Count;
        _editionDebut = texte.Length;
        _editionLongueur = 0;
        _editionSourceOriginale = string.Empty;
        // Ligne vide deja presente, en \n ou \r\n.
        bool ligneVide = texte.EndsWith("\n\n", StringComparison.Ordinal)
            || texte.EndsWith("\r\n\r\n", StringComparison.Ordinal)
            || texte.EndsWith("\n\r\n", StringComparison.Ordinal)
            || texte.EndsWith("\r\n\n", StringComparison.Ordinal);
        _editionPrefixe =
            texte.Length == 0 || ligneVide
                ? string.Empty
                : texte.EndsWith("\n", StringComparison.Ordinal) ? "\n" : "\n\n";
        _compteursBaseMots = CompterMots(texte);
        _compteursBaseCaracteres = texte.Length;

        Controls.TextBox editeur = CreerEditeurBloc(string.Empty);
        var conteneur = new BlockUIContainer(editeur) { Margin = new Thickness(0, 0, 0, 8) };
        _previewBox.Document.Blocks.Add(conteneur);
        _editeurBloc = editeur;
        _editionEnCours = true;
        _editionEtablie = false;
        _apercuEditionTouchee = true; // le document d'aperçu va être muté (cache TXT-03)
        InvaliderCarteRecherche();
        _positionRecherche = -1;

        FocaliserEditeurBloc(editeur, conteneur, 0);
    }

    // Champ d'édition de la source d'un bloc : texte brut en police
    // à chasse fixe (on voit qu'on édite de la source, pas du rendu),
    // couleurs du contrôle (fond et texte suivent le thème de la
    // fenêtre hôte, pas un blanc forcé). Entrée = nouvelle ligne
    // dans la source ; Ctrl+Entrée confirme ; Échap annule.
    private Controls.TextBox CreerEditeurBloc(string source)
    {
        var editeur = new Controls.TextBox
        {
            Text = source.Replace("\r\n", "\n").Replace("\n", "\r\n"),
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            FontFamily = new FontFamily("Consolas"),
            FontSize = FontSize,
            Foreground = Foreground,
            Background = Background,
            BorderBrush = FocusedBorderBrush ?? BorderBrush,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(4),
            ToolTip = TexteLangue("RichTextBox_BlockEdit_Tooltip",
                "Markdown source — Esc cancels, Ctrl+Enter confirms")
        };
        editeur.PreviewKeyDown += EditeurBloc_PreviewKeyDown;
        editeur.LostKeyboardFocus += EditeurBloc_LostKeyboardFocus;
        // Compteurs en direct pendant la frappe dans le bloc :
        // branche apres la pose du Text initial, donc pas de
        // recalcul parasite a la creation.
        editeur.TextChanged += EditeurBloc_TextChanged;
        // Collage/dépôt bornés : le TextBox ne lit que du texte,
        // mais un collage géant gèlerait l'aperçu.
        DataObject.AddPastingHandler(editeur, EditeurBloc_Pasting);
        editeur.PreviewDragOver += EditeurBloc_PreviewDragOver;
        editeur.PreviewDrop += EditeurBloc_PreviewDrop;
        return editeur;
    }

    // Frappe dans le champ d'edition d'un bloc (tape, colle,
    // efface, Ctrl+Z du TextBox...) : les compteurs suivent le
    // texte provisoire. Text ne change qu'a la confirmation ;
    // Echap / annulation repasse par RefreshCounts (voir
    // TerminerEditionBloc).
    private void EditeurBloc_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (!_editionEnCours || sender != _editeurBloc) return;
        // Compteurs provisoires par delta sur la fenêtre du bloc :
        // même résultat que le splice complet (TexteAvecEditionBloc
        // + comptage), sans recopier tout le document à chaque
        // touche. Le texte édité est d'abord ramené au style de
        // retours de la source (le champ rend \r\n) pour que les
        // compteurs provisoires soient exactement ceux d'après
        // confirmation.
        string texte = Text ?? string.Empty;
        string edite = NormaliserRetoursEdition(
            _editeurBloc.Text ?? string.Empty,
            _editionLongueur > 0 ? _editionSourceOriginale : texte);
        (int mots, int caracteres) = CompteursEditionBloc(
            texte, _compteursBaseMots, _compteursBaseCaracteres,
            _editionDebut, _editionLongueur, _editionPrefixe, edite);
        WordCount = mots;
        CharacterCount = caracteres;
        RefreshStatusBar();
    }

    private void EditeurBloc_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!_editionEnCours || sender != _editeurBloc) return;
        if (e.Key == Key.Escape)
        {
            TerminerEditionBloc(annuler: true);
            RefocusApercu();
            e.Handled = true;
        }
        else if (e.Key == Key.Enter
            && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            TerminerEditionBloc(annuler: false);
            RefocusApercu();
            e.Handled = true;
        }
    }

    // Sortie du champ d'édition (clic ailleurs, Tab, bouton de
    // la barre...) : l'édition est confirmée et le bloc se
    // re-rend. Perte de focus TRANSITOIRE (NewFocus null :
    // fermeture d'une popup ailleurs, désactivation de la
    // fenêtre, retrait du champ par un re-rendu externe) :
    // l'utilisateur n'a pas quitté l'édition, on ne confirme
    // pas. Un clic vers un élément focalisable donne toujours un
    // NewFocus non-null et confirme comme avant ; les chemins
    // qui retirent le champ (pose externe, re-rendu) remettent
    // _editionEnCours à false eux-mêmes. Focalisation différée
    // de l'éditeur de bloc : Focus() à priorité Input (après le
    // layout qui connecte le champ dans l'arbre), réessai unique
    // à priorité Loaded si le premier Focus() échoue (champ pas
    // encore focalisable), puis établissement vérifié
    // (PlanifierEtablissement : deux cycles Background
    // consécutifs où l'éditeur tient le focus) : passé là, les
    // réévaluations de focus de l'ouverture sont derrière nous
    // et une perte de focus vers un autre contrôle redevient un
    // geste utilisateur. Toutes les étapes sont gardées par
    // l'identité de l'éditeur : une édition terminée ou
    // remplacée entre-temps rend les callbacks inertes.
    private void FocaliserEditeurBloc(Controls.TextBox editeur, BlockUIContainer conteneur, int caret)
    {
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            if (!_editionEnCours || _editeurBloc != editeur) return;
            if (!editeur.Focus())
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
                {
                    if (!_editionEnCours || _editeurBloc != editeur) return;
                    editeur.Focus();
                    editeur.CaretIndex = Compat.Borner(caret, 0, editeur.Text.Length);
                    conteneur.BringIntoView();
                });
            }
            else
            {
                editeur.CaretIndex = Compat.Borner(caret, 0, editeur.Text.Length);
                conteneur.BringIntoView();
            }
            // Établissement vérifié : un seul cycle Background ne
            // suffisait pas — une réévaluation de focus WPF après ce
            // cycle volait le focus de l'éditeur ouvert au clic et la
            // perte confirmait l'édition aussitôt (focus relu
            // MainWindow, éditeur fermé). On n'établit qu'après deux
            // vérifications Background consécutives où l'éditeur tient
            // le focus ; toute perte avant refocalise
            // (EditeurBloc_LostKeyboardFocus).
            PlanifierEtablissement(editeur, 0);
        });
    }

    private void PlanifierEtablissement(Controls.TextBox editeur, int verifications)
        => PlanifierEtablissement(editeur, verifications, 0);

    // verifications = cycles Background CONSÉCUTIFS où
    // l'éditeur tenait le focus (re-vérification cce4f8a :
    // l'ancien compteur unique incrémentait aussi après une
    // perte, donc une seule vérification focalisée après
    // refocus établissait) ; tentatives = plafond total.
    private void PlanifierEtablissement(Controls.TextBox editeur, int verifications, int tentatives)
    {
        Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
        {
            if (!_editionEnCours || _editeurBloc != editeur || _editionEtablie) return;
            if (tentatives > 20)
            {
                // Plafond (TXT-17) : l'éditeur ne prend pas le
                // focus (état transitoire persistant) — on
                // établit quand même plutôt que de refocaliser
                // en boucle à chaque cycle du Dispatcher ;
                // l'édition reste ouverte et un clic de
                // l'utilisateur la focalisera.
                _editionEtablie = true;
                return;
            }
            if (!editeur.IsKeyboardFocused)
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
                {
                    if (_editionEnCours && _editeurBloc == editeur && !editeur.IsKeyboardFocused)
                        editeur.Focus();
                    PlanifierEtablissement(editeur, 0, tentatives + 1);
                });
                return;
            }
            if (verifications >= 2)
            {
                _editionEtablie = true;
                return;
            }
            PlanifierEtablissement(editeur, verifications + 1, tentatives + 1);
        });
    }

    private void EditeurBloc_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (!_editionEnCours || sender != _editeurBloc) return;
        // Vol de focus : la réévaluation de focus WPF pendant les
        // re-layouts rend le focus à l'aperçu ou à la fenêtre — ce
        // n'est pas un geste utilisateur, on refocalise l'éditeur au
        // lieu de confirmer. Un clic dans l'aperçu passe par
        // PreviewBox_PreviewMouseLeftButtonUp, qui confirme et
        // rouvre le bloc cliqué (ce refocus gardé par l'identité de
        // l'éditeur devient alors inerte). Un vrai geste vers un
        // autre contrôle (barre d'outils, autre champ) confirme
        // comme avant.
        if (e.NewFocus == _previewBox || e.NewFocus is Window)
        {
            Controls.TextBox editeurVol = _editeurBloc;
            Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
            {
                if (_editionEnCours && _editeurBloc == editeurVol && !editeurVol.IsKeyboardFocused)
                    editeurVol.Focus();
            });
            return;
        }
        if (!_editionEtablie)
        {
            // Perte de focus pendant l'établissement de
            // l'ouverture : pas un geste utilisateur (voir
            // _editionEtablie). On refocalise l'éditeur au lieu
            // de confirmer ; si le geste était un clic dans
            // l'aperçu, le gestionnaire de clic confirme et
            // rouvre le bloc cliqué, et ce refocus gardé par
            // l'identité de l'éditeur devient inerte.
            Controls.TextBox editeur = _editeurBloc;
            Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
            {
                if (_editionEnCours && _editeurBloc == editeur && !editeur.IsKeyboardFocused)
                    editeur.Focus();
            });
            return;
        }
        if (e.NewFocus != null)
        {
            TerminerEditionBloc(annuler: false);
        }
    }

    // Après Échap / Ctrl+Entrée, le focus clavier revient à l'aperçu,
    // curseur au début du bloc qui vient d'être édité.
    private void RefocusApercu()
    {
        if (_previewBox == null) return;
        _previewBox.Focus();
        if (_editionIndexBloc >= 0 && _editionIndexBloc < _blocsApercu.Count)
        {
            _previewBox.CaretPosition = _blocsApercu[_editionIndexBloc].Bloc.ContentStart;
        }
    }

    /// <summary>
    /// Termine l'édition du bloc en cours. Confirmation (annuler =
    /// faux) : la source modifiée remplace l'ancienne aux bornes du
    /// bloc dans Text, le champ interne est resynchronisé, les
    /// compteurs sont recalculés, l'aperçu se re-rend et TextChanged
    /// est levé. Annulation (Échap) : Text ne change pas, l'aperçu
    /// se re-rend tel quel. Si Text a changé de l'extérieur pendant
    /// l'édition, les bornes ne correspondent plus : l'édition est
    /// abandonnée plutôt que d'écraser le nouveau texte.
    /// </summary>
    private void TerminerEditionBloc(bool annuler)
    {
        if (!_editionEnCours) return;
        _editionEnCours = false;
        _editionEtablie = false;
        Controls.TextBox? editeur = _editeurBloc;
        _editeurBloc = null;
        if (editeur != null)
        {
            // Le champ est jete avec le re-rendu : on se desabonne
            // quand meme (RA6.3), aucun handler orphelin ne peut
            // recalculer les compteurs apres coup.
            editeur.TextChanged -= EditeurBloc_TextChanged;
            editeur.PreviewKeyDown -= EditeurBloc_PreviewKeyDown;
            editeur.LostKeyboardFocus -= EditeurBloc_LostKeyboardFocus;
            DataObject.RemovePastingHandler(editeur, EditeurBloc_Pasting);
            editeur.PreviewDragOver -= EditeurBloc_PreviewDragOver;
            editeur.PreviewDrop -= EditeurBloc_PreviewDrop;
        }

        // Le champ rend \r\n ; la source confirmée reprend le style
        // de retours du bloc d'origine (v58, voir
        // NormaliserRetoursEdition) : un bloc multi-lignes confirmé
        // sans changement n'est plus réécrit pour rien.
        string texteEdite = NormaliserRetoursEdition(
            editeur?.Text ?? _editionSourceOriginale,
            _editionLongueur > 0 ? _editionSourceOriginale : (Text ?? string.Empty));
        bool sansChangement = annuler
            || (_editionLongueur == 0 && string.IsNullOrWhiteSpace(texteEdite));
        string nouvelleSource = _editionPrefixe + texteEdite;
        // A retours de ligne pres : un bloc aux retours mixtes (\n
        // et \r\n) confirme sans changement ressortait en \r\n
        // uniforme du champ et paraissait modifie (TextChanged pour
        // rien).
        if (!sansChangement
            && (nouvelleSource == _editionSourceOriginale
                || TextesEgauxARetoursPres(nouvelleSource, _editionSourceOriginale)))
        {
            sansChangement = true;
        }
        if (sansChangement)
        {
            // Annulation ou aucun changement : les compteurs provisoires
            // de la frappe sont remplaces par ceux de Text, inchange.
            RefreshCounts();
            RendreApercu();
            return;
        }

        string texteActuel = Text ?? string.Empty;
        if (_editionDebut < 0
            || _editionDebut + _editionLongueur > texteActuel.Length
            || texteActuel.Substring(_editionDebut, _editionLongueur) != _editionSourceOriginale)
        {
            RefreshCounts();
            RendreApercu();
            return;
        }

        string nouveauTexte = texteActuel[.._editionDebut]
            + nouvelleSource
            + texteActuel[(_editionDebut + _editionLongueur)..];
        _positionRecherche = -1;
        // Confirmation annulable : appliquer d'abord la plage du
        // bloc dans le champ interne (une unité Undo, historique
        // conservé) ; SyncTextToInner ci-dessous verra alors le même
        // texte à retours près et ne remplacera pas le document.
        // Contexte non trivial ou échec : repli sur le remplacement
        // complet, comme avant.
        EssayerAppliquerEditionParPlage(texteActuel, nouvelleSource);
        _isSyncing = true;
        try
        {
            // SetCurrentValue : le texte confirmé remonte dans la source
            // du Binding TwoWay, Binding intact.
            SetCurrentValue(TextProperty, nouveauTexte);
        }
        finally
        {
            _isSyncing = false;
        }
        SyncTextToInner();
        RefreshCounts();
        RefreshWatermark();
        RendreApercu();
        // Audit caches STY-06 (push 233) : quand la plage du
        // bloc s'applique en place, SyncTextToInner voit le
        // même texte et retourne sans remonter les vues —
        // les caches sont invalidés par le handler imbriqué
        // (lecture CLR juste) mais les sources TwoWay
        // StyledText/MarkdownText gardaient l'ancienne
        // valeur. Remontées idempotentes : sur le chemin de
        // remplacement complet, SyncTextToInner les a déjà
        // faites et Aligner ne repose rien.
        PousserStyledTextSiLie();
        PousserMarkdownTextSiLie();
        LeverTextChanged();
    }

    // Confirmation de bloc annulable : remplace la plage du bloc
    // dans le document interne par Selection.Text (chemin
    // TextEditor : une seule unité Undo, Ctrl+Z restaure le
    // texte d'origine du bloc, Ctrl+Y réapplique). Avant, la
    // confirmation remplaçait tout le FlowDocument via
    // SyncTextToInner et détruisait l'historique Undo/Redo.
    // Conditions : le texte interne correspond à Text à retours
    // près, les offsets du bloc se traduisent dans le texte
    // cartographié, la plage relue vaut la source d'origine, et
    // tout le contexte de la plage est trivial (même critère
    // ContexteNonTrivial que le cache texte : aucun élément
    // embarqué, tableau, liste ou BlockUIContainer dans la
    // plage). L'édition part sous _isSyncing :
    // InnerBox_TextChanged invalide le cache et laisse
    // l'appelant poser Text exact et lever TextChanged une seule
    // fois. Tout échec rend faux et l'appelant retombe sur le
    // remplacement complet, qui répare aussi un document interne
    // déjà touché.
    private bool EssayerAppliquerEditionParPlage(string texteActuel, string nouvelleSource)
    {
        if (_innerBox == null) return false;
        try
        {
            (string carto, List<SegmentTexte> segments) = CartographierTexte(_innerBox);
            // Retours finaux tolérés : la carte se termine par le \r\n
            // du dernier paragraphe (TextRange.Text), Text non —
            // l'égalité stricte échouait, le repli remplacement complet
            // détruisait l'historique Undo et Ctrl+Z ne restaurait rien.
            // Les offsets du bloc sont avant ces retours finaux : le
            // mapping n'est pas affecté.
            if (!TextesEgauxARetoursPres(
                    texteActuel.TrimEnd('\r', '\n'), carto.TrimEnd('\r', '\n')))
                return false;
            int debutCarto = MapperOffsetRetours(texteActuel, carto, _editionDebut);
            int finCarto = MapperOffsetRetours(
                texteActuel, carto, _editionDebut + _editionLongueur);
            if (debutCarto < 0 || finCarto < debutCarto) return false;
            TextPointer? debut = PointerVersIndex(_innerBox, segments, debutCarto, carto);
            TextPointer? fin = PointerVersIndex(_innerBox, segments, finCarto, carto);
            if (debut == null || fin == null || debut.CompareTo(fin) > 0) return false;

            TextPointer pointeur = debut;
            int pas = 0;
            while (pointeur.CompareTo(fin) < 0 && pas < 4_000_000)
            {
                TextPointerContext contexte =
                    pointeur.GetPointerContext(LogicalDirection.Forward);
                if (contexte == TextPointerContext.None) break;
                if (ContexteNonTrivial(pointeur, contexte, LogicalDirection.Forward))
                    return false;
                TextPointer? suivant =
                    pointeur.GetNextContextPosition(LogicalDirection.Forward);
                if (suivant == null) break;
                pointeur = suivant;
                pas++;
            }
            if (ContexteNonTrivial(fin,
                    fin.GetPointerContext(LogicalDirection.Backward),
                    LogicalDirection.Backward))
                return false;

            string plageTexte = new TextRange(debut, fin).Text;
            if (!TextesEgauxARetoursPres(plageTexte, _editionSourceOriginale))
                return false;

            DebutRemplacementPilote(_innerBox);
            _isSyncing = true;
            try
            {
                _innerBox.Selection.Select(debut, fin);
                _innerBox.Selection.Text = nouvelleSource;
            }
            finally
            {
                _isSyncing = false;
                FinRemplacementPilote(_innerBox);
            }

            string attendu = texteActuel[.._editionDebut]
                + nouvelleSource
                + texteActuel[(_editionDebut + _editionLongueur)..];
            return TextesEgauxARetoursPres(
                LireTexteInner().TrimEnd('\r', '\n'), attendu.TrimEnd('\r', '\n'));
        }
        catch (Exception)
        {
            return false;
        }
    }

    // Traduit un offset caractère de « source » en offset de
    // « cible », les deux textes étant égaux à retours de
    // ligne près (même marche que TextesEgauxARetoursPres).
    // -1 si les textes divergent avant l'offset ou si
    // l'offset tombe au milieu d'un retour \r\n.
    private static int MapperOffsetRetours(string source, string cible, int offsetSource)
    {
        if (offsetSource < 0 || offsetSource > source.Length) return -1;
        int i = 0, j = 0;
        while (i < offsetSource)
        {
            if (j >= cible.Length) return -1;
            int retourSource = LongueurRetour(source, i);
            int retourCible = LongueurRetour(cible, j);
            if (retourSource > 0 || retourCible > 0)
            {
                if (retourSource == 0 || retourCible == 0) return -1;
                if (i + retourSource > offsetSource) return -1;
                i += retourSource;
                j += retourCible;
                continue;
            }
            if (source[i] != cible[j]) return -1;
            i++;
            j++;
        }
        return j;
    }

    private static int LongueurRetour(string texte, int index)
    {
        if (texte[index] == '\r')
            return index + 1 < texte.Length && texte[index + 1] == '\n' ? 2 : 1;
        return texte[index] == '\n' ? 1 : 0;
    }

    #endregion

    #region Méthodes publiques

    /// <summary>Undo(). Appelable depuis n'importe quel thread : renvoyé en synchrone sur le thread d'interface (TPL-10).
    /// Threads : renvoi synchrone sur le thread d'interface —
    /// ne jamais attendre ce travail en blocage synchrone
    /// (Wait/Result) depuis le thread d'interface (deadlock) :
    /// utiliser await. Dispatcher en arrêt : repli documenté
    /// (aucun effet / valeur de repli) + TraceWarning.</summary>
    public void Undo()
    {
        RenvoiUI.Executer(this, () => _innerBox?.Undo(), "RichTextBoxCustom.Undo");
    }

    /// <summary>Redo(). Appelable depuis n'importe quel thread : renvoyé en synchrone sur le thread d'interface (TPL-10).
    /// Threads : renvoi synchrone — ne jamais attendre ce travail en
    /// blocage synchrone (Wait/Result) depuis le thread d'interface
    /// (deadlock) : utiliser await. Dispatcher en arrêt : repli
    /// documenté (aucun effet) + TraceWarning.</summary>
    public void Redo()
    {
        RenvoiUI.Executer(this, () => _innerBox?.Redo(), "RichTextBoxCustom.Redo");
    }

    /// <summary>SelectAll(). Appelable depuis n'importe quel thread : renvoyé en synchrone sur le thread d'interface (TPL-10).
    /// Threads : renvoi synchrone sur le thread d'interface —
    /// ne jamais attendre ce travail en blocage synchrone
    /// (Wait/Result) depuis le thread d'interface (deadlock) :
    /// utiliser await. Dispatcher en arrêt : repli documenté
    /// (aucun effet / valeur de repli) + TraceWarning.</summary>
    public void SelectAll()
    {
        RenvoiUI.Executer(this, () => _innerBox?.SelectAll(), "RichTextBoxCustom.SelectAll");
    }

    /// <summary>
    /// Efface la mise en forme de la sélection (ou du point
    /// d'insertion) : police, taille, gras, italique, soulignés,
    /// couleurs, surligneur — puis remet l'alignement à gauche.
    /// Les listes ne sont pas touchées (désactiver puces/numéros
    /// se fait avec leurs boutons). Appelable depuis
    /// n'importe quel thread : renvoyé en synchrone sur le
    /// thread d'interface (TPL-10).
    /// Threads : renvoi synchrone sur le thread d'interface —
    /// ne jamais attendre ce travail en blocage synchrone
    /// (Wait/Result) depuis le thread d'interface (deadlock) :
    /// utiliser await. Dispatcher en arrêt : repli documenté
    /// (aucun effet / valeur de repli) + TraceWarning.
    /// </summary>
    public void ClearFormatting()
    {
        RenvoiUI.Executer(this, ClearFormattingCore, "RichTextBoxCustom.ClearFormatting");
    }

    private void ClearFormattingCore()
    {
        // C1 : ApplyPropertyValue(...,
        // DependencyProperty.UnsetValue) plantait (ArgumentException
        // : le type 'NamedObject' n'est pas valide pour FontWeight,
        // voir image15 du rapport) — UnsetValue n'est pas une valeur
        // valide pour ApplyPropertyValue. La méthode prévue pour ça
        // est ClearAllProperties : elle efface toutes les propriétés
        // de mise en forme de la sélection (police, taille, gras,
        // italique, soulignés, couleurs, surligneur), sans toucher
        // aux listes ni au texte. Lecture seule : retour silencieux,
        // la barre ne contourne plus IsReadOnly.
        if (_innerBox == null || IsReadOnly) return;
        TextSelection sel = _innerBox.Selection;
        _innerBox.BeginChange();
        try
        {
            sel.ClearAllProperties();
            // Alignement : tous les paragraphes touchés par la
            // sélection, pas seulement celui du début, dans le même bloc
            // d'annulation.
            var vus = new HashSet<Paragraph>();
            TextPointer pointeur = sel.Start;
            const int PlafondPas = 100_000;
            for (int pas = 0; pas < PlafondPas; pas++)
            {
                Paragraph? para = pointeur.Paragraph;
                if (para != null && vus.Add(para))
                    para.TextAlignment = TextAlignment.Left;
                if (pointeur.CompareTo(sel.End) >= 0) break;
                TextPointer? suivant =
                    pointeur.GetNextContextPosition(LogicalDirection.Forward);
                if (suivant == null) break;
                pointeur = suivant;
            }
            Paragraph? paraFin = sel.End.Paragraph;
            if (paraFin != null && vus.Add(paraFin))
                paraFin.TextAlignment = TextAlignment.Left;
        }
        finally
        {
            _innerBox.EndChange();
        }
        _innerBox.Focus();
    }

    // ----- Formatage externe (barre d'outils de l'application) -----
    // Toutes ces méthodes passent par le même chemin gardé que
    // la barre interne (AppliquerProprieteCaractere et les
    // bascules privées) : un seul mécanisme, aucun
    // contournement par le code ou par UIA. Gardes communes
    // (PeutFormater) : retour false sans rien faire si le
    // contrôle n'est pas chargé, si IsReadOnly est vrai, en
    // aperçu Markdown (le formatage y est désactivé, comme les
    // boutons de la barre : formater le rendu serait perdu au
    // prochain rendu, formater l'éditeur caché serait
    // invisible), ou pendant une édition de bloc (le champ
    // d'édition est un TextBox plain, sans formatage). Après
    // application, l'éditeur reprend le focus (comme la barre
    // interne) et la barre interne, si visible, se
    // resynchronise. Un appel = une unité Undo. Les noms
    // Toggle* disent la vérité du mécanisme (bascule, comme
    // Ctrl+B natif) ; Apply* pose la valeur donnée. Les
    // lectures SelectionIs* donnent l'état pour cocher les
    // boutons d'une barre externe.

    private bool PeutFormater()
        => _innerBox != null && !IsReadOnly && !MarkdownPreview && !_editionEnCours;

    /// <summary>
    /// Bascule le gras sur la sélection de l'éditeur (même
    /// mécanisme que le bouton Gras de la barre interne et que
    /// Ctrl+B) : sélection mixte ou normale → gras partout ;
    /// déjà tout gras → normal. Curseur seul (sélection vide) :
    /// arme/désarme le gras pour le prochain texte tapé, comme
    /// la barre interne. Retourne false sans rien faire si le
    /// contrôle n'est pas chargé, si IsReadOnly est vrai, en
    /// aperçu Markdown ou pendant une édition de bloc.
    /// Refocalise l'éditeur après application. Une bascule =
    /// une unité Undo. Appelable depuis n'importe quel thread
    /// (renvoi synchrone TPL-10 ; Dispatcher en arrêt = false).
    /// </summary>
    public bool ToggleBold()
        => RenvoiUI.Executer(this, () =>
        {
            if (!PeutFormater()) return false;
            BasculerGras();
            return true;
        }, false, "RichTextBoxCustom.ToggleBold");

    /// <summary>
    /// Bascule l'italique sur la sélection de l'éditeur (même
    /// contrat que ToggleBold).
    /// </summary>
    public bool ToggleItalic()
        => RenvoiUI.Executer(this, () =>
        {
            if (!PeutFormater()) return false;
            BasculerItalique();
            return true;
        }, false, "RichTextBoxCustom.ToggleItalic");

    /// <summary>
    /// Bascule le souligné sur la sélection de l'éditeur :
    /// si tout est déjà souligné, le souligné est retiré
    /// partout ; sinon il est ajouté aux segments qui ne l'ont
    /// pas (les autres décorations sont conservées). Même
    /// contrat de gardes et de retour que ToggleBold.
    /// </summary>
    public bool ToggleUnderline()
        => RenvoiUI.Executer(this, () =>
        {
            if (!PeutFormater()) return false;
            BasculerSouligne();
            return true;
        }, false, "RichTextBoxCustom.ToggleUnderline");

    /// <summary>
    /// Bascule le barré sur la sélection de l'éditeur (même
    /// contrat que ToggleUnderline).
    /// </summary>
    public bool ToggleStrikethrough()
        => RenvoiUI.Executer(this, () =>
        {
            if (!PeutFormater()) return false;
            BasculerBarre();
            return true;
        }, false, "RichTextBoxCustom.ToggleStrikethrough");

    /// <summary>
    /// Applique à la sélection la dernière couleur de texte
    /// choisie (mémoire du contrôle : dernière couleur
    /// appliquée par la barre interne ou par
    /// ApplyColor(Color) ; noir au départ). Pas de bascule :
    /// retirer une couleur de texte n'a pas d'équivalent
    /// Word. Retourne false sans rien faire sous les mêmes
    /// gardes que ToggleBold. Une application = une unité
    /// Undo (aucune si la sélection porte déjà uniformément
    /// cette couleur). Appelable depuis n'importe quel thread
    /// (TPL-10).
    /// </summary>
    public bool ApplyColor()
        => RenvoiUI.Executer(this, () => AppliquerCouleurTexteExterne(_derniereCouleurTexte),
            false, "RichTextBoxCustom.ApplyColor");

    /// <summary>
    /// Applique la couleur de texte donnée à la sélection et
    /// la mémorise comme dernière couleur choisie (la barre
    /// interne et ApplyColor() la réutilisent). Même contrat
    /// de gardes, de retour et d'Undo que ApplyColor().
    /// </summary>
    public bool ApplyColor(Media.Color couleur)
        => RenvoiUI.Executer(this, () => AppliquerCouleurTexteExterne(couleur),
            false, "RichTextBoxCustom.ApplyColor");

    private bool AppliquerCouleurTexteExterne(Media.Color couleur)
    {
        if (!PeutFormater()) return false;
        _derniereCouleurTexte = couleur;
        if (_barreCouleurTexte != null)
            _barreCouleurTexte.Fill = PinceauHelper.Gele(couleur);
        // Garde même-valeur : appliquer la couleur déjà portée
        // uniformément créerait une unité Undo fantôme.
        if (_innerBox!.Selection.GetPropertyValue(TextElement.ForegroundProperty)
                is SolidColorBrush actuel && actuel.Color == couleur)
        {
            _innerBox.Focus();
            RefreshBarreOutils();
            return true;
        }
        AppliquerCouleurTexteDirecte();
        return true;
    }

    /// <summary>
    /// Bascule le surlignage de la sélection avec la dernière
    /// couleur de surligneur choisie (mémoire du contrôle ;
    /// jaune au départ) — même comportement que le bouton
    /// Surligneur de la barre interne : sélection déjà
    /// surlignée uniformément de cette couleur → fond retiré ;
    /// sinon → couleur appliquée. Retourne false sans rien
    /// faire sous les mêmes gardes que ToggleBold. Une
    /// bascule = une unité Undo. Appelable depuis n'importe
    /// quel thread (TPL-10).
    /// </summary>
    public bool ApplyHighlight()
        => RenvoiUI.Executer(this, () =>
        {
            if (!PeutFormater()) return false;
            BasculerSurligneur();
            return true;
        }, false, "RichTextBoxCustom.ApplyHighlight");

    /// <summary>
    /// Applique la couleur de surlignage donnée à la
    /// sélection (pose, sans bascule) et la mémorise comme
    /// dernière couleur de surligneur. Pour retirer un
    /// surlignage, appeler ApplyHighlight() quand c'est la
    /// couleur courante. Même contrat de gardes, de retour et
    /// d'Undo que ApplyHighlight().
    /// </summary>
    public bool ApplyHighlight(Media.Color couleur)
        => RenvoiUI.Executer(this, () =>
        {
            if (!PeutFormater()) return false;
            _dernierSurligneur = couleur;
            if (_barreSurligneur != null)
                _barreSurligneur.Fill = PinceauHelper.Gele(couleur);
            if (_innerBox!.Selection.GetPropertyValue(TextElement.BackgroundProperty)
                    is SolidColorBrush actuel && actuel.Color == couleur)
            {
                _innerBox.Focus();
                RefreshBarreOutils();
                return true;
            }
            FermerPopupsCouleur();
            PoserProprieteSelection(
                TextElement.BackgroundProperty, PinceauHelper.Gele(couleur));
            _innerBox.Focus();
            RefreshBarreOutils();
            return true;
        }, false, "RichTextBoxCustom.ApplyHighlight");

    /// <summary>
    /// Applique la police nommée à la sélection (nom de
    /// famille, ex. "Georgia"). Retourne false sans rien
    /// faire si le nom est nul, vide, plus long que 256
    /// caractères ou refusé par WPF, et sous les mêmes gardes
    /// que ToggleBold. Une application = une unité Undo.
    /// Appelable depuis n'importe quel thread (TPL-10).
    /// </summary>
    public bool ApplyFontFamily(string nomPolice)
        => RenvoiUI.Executer(this, () =>
        {
            if (!PeutFormater()) return false;
            // F06 : nom de famille seulement (≤ 256, ni URI ni
            // chemin) — FontFamily(string) chargerait sinon une
            // police distante/locale.
            if (!BornesSecurite.NomPoliceSur(nomPolice))
                return false;
            FontFamily police;
            try { police = new FontFamily(nomPolice.Trim()); }
            catch (Exception) { return false; }
            AppliquerProprieteCaractere(TextElement.FontFamilyProperty, police);
            return true;
        }, false, "RichTextBoxCustom.ApplyFontFamily");

    /// <summary>
    /// Applique la taille de police donnée (en points WPF) à
    /// la sélection. La valeur est ramenée dans [6, 200],
    /// comme la saisie manuelle de la combo taille de la barre
    /// interne ; NaN ou infinie retourne false sans rien
    /// faire. Mêmes gardes et retour que ToggleBold ; aucune
    /// unité Undo si la sélection porte déjà uniformément
    /// cette taille. Appelable depuis n'importe quel thread
    /// (TPL-10).
    /// </summary>
    public bool ApplyFontSize(double taille)
        => RenvoiUI.Executer(this, () =>
        {
            if (!PeutFormater()) return false;
            if (!Compat.EstFini(taille)) return false;
            double bornee = Compat.Borner(taille, 6, 200);
            if (_innerBox!.Selection.GetPropertyValue(TextElement.FontSizeProperty)
                    is double actuelle && actuelle == bornee)
            {
                _innerBox.Focus();
                RefreshBarreOutils();
                return true;
            }
            AppliquerProprieteCaractere(TextElement.FontSizeProperty, bornee);
            return true;
        }, false, "RichTextBoxCustom.ApplyFontSize");

    /// <summary>
    /// Applique l'alignement donné aux paragraphes touchés
    /// par la sélection (même mécanisme que les boutons
    /// d'alignement de la barre interne). Retourne false sans
    /// rien faire pour une valeur hors de l'énumération et
    /// sous les mêmes gardes que ToggleBold. Une application
    /// = une unité Undo (aucune si déjà aligné ainsi).
    /// Appelable depuis n'importe quel thread (TPL-10).
    /// </summary>
    public bool ApplyAlignment(TextAlignment alignement)
        => RenvoiUI.Executer(this, () =>
        {
            if (!PeutFormater()) return false;
            if (!Compat.EnumDefini(alignement)) return false;
            _alignementEnAttente = null;
            AppliquerAlignement(alignement);
            return true;
        }, false, "RichTextBoxCustom.ApplyAlignment");

    /// <summary>
    /// Bascule la liste à puces sur les paragraphes touchés
    /// par la sélection (même mécanisme que le bouton Puces
    /// de la barre interne). Retourne false sans rien faire
    /// sous les mêmes gardes que ToggleBold. Une bascule =
    /// une unité Undo. Appelable depuis n'importe quel thread
    /// (TPL-10).
    /// </summary>
    public bool ToggleBulletedList()
        => RenvoiUI.Executer(this, () =>
        {
            if (!PeutFormater()) return false;
            BasculerPuces();
            return true;
        }, false, "RichTextBoxCustom.ToggleBulletedList");

    /// <summary>
    /// Bascule la liste numérotée sur les paragraphes touchés
    /// par la sélection (même contrat que ToggleBulletedList).
    /// </summary>
    public bool ToggleNumberedList()
        => RenvoiUI.Executer(this, () =>
        {
            if (!PeutFormater()) return false;
            BasculerNumeros();
            return true;
        }, false, "RichTextBoxCustom.ToggleNumberedList");

    /// <summary>
    /// Sélectionne la prochaine occurrence de SearchText après le
    /// curseur (retour au début en fin de document). Insensible à
    /// la casse. Faux si SearchText est vide ou introuvable. En
    /// aperçu Markdown, la recherche agit sur le texte rendu de
    /// l'aperçu ; sinon sur le texte de la zone d'édition.
    /// L'occurrence trouvée est ramenée dans la vue.
    /// Appelable depuis n'importe quel thread : renvoyé en
    /// synchrone sur le thread d'interface, le retour est
    /// celui de la vraie recherche (TPL-10).
    /// Threads : renvoi synchrone sur le thread d'interface —
    /// ne jamais attendre ce travail en blocage synchrone
    /// (Wait/Result) depuis le thread d'interface (deadlock) :
    /// utiliser await. Dispatcher en arrêt : repli documenté
    /// (aucun effet / valeur de repli) + TraceWarning.
    /// </summary>
    public bool FindNext()
    {
        return RenvoiUI.Executer(this, () => FindNextCore(focus: true), false, "RichTextBoxCustom.FindNext");
    }

    /// <summary>
    /// Sélectionne l'occurrence précédente de SearchText avant le
    /// curseur (retour à la fin en début de document). Insensible
    /// à la casse. Faux si SearchText est vide ou introuvable.
    /// Appelable depuis n'importe quel thread : renvoyé en
    /// synchrone sur le thread d'interface, le retour est
    /// celui de la vraie recherche (TPL-10).
    /// Threads : renvoi synchrone sur le thread d'interface —
    /// ne jamais attendre ce travail en blocage synchrone
    /// (Wait/Result) depuis le thread d'interface (deadlock) :
    /// utiliser await. Dispatcher en arrêt : repli documenté
    /// (aucun effet / valeur de repli) + TraceWarning.
    /// </summary>
    public bool FindPrevious()
    {
        return RenvoiUI.Executer(this, () => FindPreviousCore(focus: true), false, "RichTextBoxCustom.FindPrevious");
    }

    // Zone visée par la recherche : l'aperçu rendu en mode
    // Markdown (c'est le texte que l'utilisateur voit), sinon la
    // zone d'édition. Avant, la recherche en aperçu
    // sélectionnait dans le champ interne caché : résultat
    // invisible, et le bouton de recherche était désactivé en
    // aperçu.
    private Controls.RichTextBox? BoiteRecherche()
        => MarkdownPreview && _previewBox != null ? _previewBox : _innerBox;

    /// <summary>Focus() redirige vers la boite visible (editeur
    /// ou apercu Markdown). Le wrapper est Focusable=false
    /// (l'arret Tab est la boite interne), donc le Focus() de
    /// base rendait faux sans rien focaliser : parite
    /// RichTextBox natif, meme constat que PasswordBoxCustom
    /// (audit 2026-12-05), trou CI415 ANIM-61. Les evenements
    /// de focus de la boite traversent le wrapper
    /// (tunnel/bulle) : FieldFocus et les handlers
    /// consommateur les voient comme un focus du controle.
    /// Avant l'application du template, rend false.
    /// UIElement.Focus n'est pas virtuel : masquage (new),
    /// l'appel type RichTextBoxCustom est redirige, Tab et
    /// clic inchanges (pas d'arret Tab supplementaire).</summary>
    public new bool Focus() => BoiteRecherche()?.Focus() ?? false;

    // La sélection courante est-elle exactement la dernière
    // occurrence trouvée pour le motif courant, dans le même
    // document non modifié depuis ? Comparaison par
    // pointeurs (positions symboles) : aucun recalcul
    // d'index, donc aucun décalage possible.
    private bool OccurrenceReconnue(Controls.RichTextBox boite)
        => _positionRecherche >= 0
            && string.Equals(_motifPositionRecherche, SearchText, StringComparison.Ordinal)
            && ReferenceEquals(_documentOccurrenceRecherche, boite.Document)
            && _versionOccurrenceRecherche == _carteVersion
            && _debutOccurrenceRecherche != null
            && _finOccurrenceRecherche != null
            && boite.Selection.Start.CompareTo(_debutOccurrenceRecherche) == 0
            && boite.Selection.End.CompareTo(_finOccurrenceRecherche) == 0;

    // Motif frais : aucune occurrence mémorisée pour le
    // motif courant (motif changé, texte remplacé, échec
    // précédent). Le motif mémorisé fait foi, pas le seul
    // _positionRecherche : un reset manqué ou tardif ne
    // peut plus faire repartir la recherche d'une position
    // de l'ancien motif.
    private bool MotifRechercheFrais
        => _positionRecherche < 0
            || !string.Equals(_motifPositionRecherche, SearchText, StringComparison.Ordinal);

    private void EffacerEtatRecherche()
    {
        _positionRecherche = -1;
        _motifPositionRecherche = null;
        _debutOccurrenceRecherche = null;
        _finOccurrenceRecherche = null;
        _documentOccurrenceRecherche = null;
    }

    private bool FindNextCore(bool focus)
    {
        Controls.RichTextBox? boite = BoiteRecherche();
        if (boite == null || string.IsNullOrEmpty(SearchText)) return false;
        (string texte, List<SegmentTexte> segments) = CartographierTexte(boite);
        // Départ :
        // - occurrence reconnue : avancer d'UN caractère
        //   après son début (chevauchements, décision D9 :
        //   « aa » dans « aaa » se trouve en 0 puis en 1) ;
        // - motif frais, sélection non vide (occurrence
        //   périmée de l'ancien motif, sélection manuelle) :
        //   repartir du début du document — partir de la
        //   fin de sélection sautait la première occurrence
        //   (TXT-05 chat) ; l'absence de sélection se lit
        //   sur Selection.IsEmpty (pointeurs), pas sur des
        //   index recalculés ;
        // - motif frais, curseur posé (sélection vide) :
        //   partir du curseur (TXT-25) ;
        // - sinon (curseur/sélection déplacés à la main,
        //   même motif) : partir de la fin de la sélection.
        int depart;
        if (OccurrenceReconnue(boite))
        {
            depart = _positionRecherche + 1;
        }
        else if (MotifRechercheFrais)
        {
            depart = boite.Selection.IsEmpty
                ? IndexDepuisPointer(boite, segments, boite.Selection.End)
                : 0;
        }
        else
        {
            depart = IndexDepuisPointer(boite, segments, boite.Selection.End);
        }
        int index = depart <= texte.Length
            ? texte.IndexOf(SearchText, depart, StringComparison.OrdinalIgnoreCase)
            : -1;
        if (index < 0)
        {
            index = texte.IndexOf(SearchText, StringComparison.OrdinalIgnoreCase);
        }
        if (index < 0)
        {
            EffacerEtatRecherche();
            return false;
        }
        return SelectionnerOccurrence(boite, segments, texte, index, focus);
    }

    private bool FindPreviousCore(bool focus)
    {
        Controls.RichTextBox? boite = BoiteRecherche();
        if (boite == null || string.IsNullOrEmpty(SearchText)) return false;
        (string texte, List<SegmentTexte> segments) = CartographierTexte(boite);
        int index;
        // LastIndexOf borne par la FIN du match : un match
        // commençant en s n'est trouvé que si
        // s + longueur - 1 <= startIndex (« aaa ».LastIndexOf(
        // « aa », 1) = 0, vérifié). Pour la dernière
        // occurrence commençant strictement avant la borne B
        // (chevauchements inclus), startIndex vaut donc
        // B + longueur - 2.
        int BornePrecedente(int borne)
        {
            if (borne <= 0 || texte.Length == 0) return -1;
            int startIndex = Math.Min(texte.Length - 1, borne + SearchText.Length - 2);
            return startIndex >= 0
                ? texte.LastIndexOf(SearchText, startIndex, StringComparison.OrdinalIgnoreCase)
                : -1;
        }
        // Miroir de FindNextCore : occurrence reconnue ->
        // strictement avant son début ; motif frais + sélection non
        // vide -> retour à la fin (wrap) ; motif frais + curseur ->
        // avant le curseur ; sinon avant le début de sélection.
        if (OccurrenceReconnue(boite))
        {
            index = BornePrecedente(_positionRecherche);
        }
        else if (MotifRechercheFrais)
        {
            index = boite.Selection.IsEmpty
                ? BornePrecedente(IndexDepuisPointer(boite, segments, boite.Selection.Start))
                : -1;
        }
        else
        {
            index = BornePrecedente(IndexDepuisPointer(boite, segments, boite.Selection.Start));
        }
        if (index < 0)
        {
            index = texte.LastIndexOf(SearchText, StringComparison.OrdinalIgnoreCase);
        }
        if (index < 0)
        {
            EffacerEtatRecherche();
            return false;
        }
        return SelectionnerOccurrence(boite, segments, texte, index, focus);
    }

    // Index caractère d'un pointeur dans le texte cartographié :
    // segment contenant le pointeur par recherche binaire sur
    // les débuts de segments ; un segment marqueur compte ses
    // caractères dès son premier symbole franchi ; un pointeur
    // entre segments relit l'écart borné en chaîne.
    private static int IndexDepuisPointer(
        Controls.RichTextBox boite, List<SegmentTexte> segments, TextPointer pointeur)
    {
        if (segments.Count == 0)
            return new TextRange(boite.Document.ContentStart, pointeur).Text.Length;
        int bas = 0, haut = segments.Count - 1, candidat = -1;
        while (bas <= haut)
        {
            int milieu = bas + (haut - bas) / 2;
            if (segments[milieu].Debut.CompareTo(pointeur) <= 0)
            {
                candidat = milieu;
                bas = milieu + 1;
            }
            else haut = milieu - 1;
        }
        if (candidat < 0)
            return new TextRange(boite.Document.ContentStart, pointeur).Text.Length;
        SegmentTexte segment = segments[candidat];
        int offsetSymboles = segment.Debut.GetOffsetToPosition(pointeur);
        if (offsetSymboles <= segment.Symboles)
        {
            if (segment.Symboles == segment.Texte.Length)
                return segment.IndexDebut + Math.Max(0, offsetSymboles);
            return segment.IndexDebut + (offsetSymboles <= 0 ? 0 : segment.Texte.Length);
        }
        TextPointer finSegment = segment.Debut.GetPositionAtOffset(segment.Symboles)
            ?? segment.Debut;
        return segment.IndexDebut + segment.Texte.Length
            + new TextRange(finSegment, pointeur).Text.Length;
    }

    private bool SelectionnerOccurrence(
        Controls.RichTextBox boite, List<SegmentTexte> segments, string texte, int index, bool focus)
    {
        TextPointer? debut = PointerVersIndex(boite, segments, index, texte);
        TextPointer? fin = PointerVersIndex(boite, segments, index + SearchText.Length, texte);
        if (debut == null || fin == null) return false;
        EtablirVueOccurrence(boite, debut, focus);
        boite.Selection.Select(debut, fin);
        _positionRecherche = index;
        _motifPositionRecherche = SearchText;
        // Pointeurs relus après Select : ce sont les bornes
        // normalisées que la prochaine reconnaissance
        // comparera (CompareTo = positions symboles).
        _debutOccurrenceRecherche = boite.Selection.Start;
        _finOccurrenceRecherche = boite.Selection.End;
        _documentOccurrenceRecherche = boite.Document;
        _versionOccurrenceRecherche = _carteVersion;
        // Ramener l'occurrence dans la vue : sélectionner un texte
        // hors écran ne faisait rien voir (constat v57 : « le bouton
        // rechercher ne fait rien » quand le résultat était plus bas
        // dans le document). Défilement calculé depuis le rectangle
        // du caractère (correctif 2026-12-04) :
        // Paragraph.BringIntoView ne défilait pas de façon fiable
        // dans le ScrollViewer interne (offset resté à 0, TXT-16).
        // Le défilement est planifié, pas synchrone : voir
        // PlanifierAmenerOccurrenceEnVue.
        PlanifierAmenerOccurrenceEnVue(boite, debut);
        if (focus && !boite.IsKeyboardFocusWithin) boite.Focus();
        return true;
    }

    // Dernier paragraphe amené en vue et état associé
    // (optimisation 2026-12-04, TXT-05) : en rafale FindNext
    // dans un même paragraphe entièrement visible, le
    // GetCharacterRect par occurrence est du travail répété —
    // si le paragraphe, la version du texte et l'offset de
    // défilement n'ont pas changé, l'occurrence est encore
    // visible. Toute édition (_carteVersion), tout défilement
    // manuel (offset différent) ou tout changement de
    // paragraphe repasse par le calcul complet.
    private Paragraph? _ameneParagraphe;
    private long _ameneVersion = -1;
    private double _ameneOffset;
    // Hauteur de vue au moment de la memorisation : un
    // redimensionnement de fenetre change le viewport sans
    // changer version ni offset, le paragraphe memorise comme
    // visible peut ne plus tenir.
    private double _ameneViewport;
    private bool _ameneParagrapheVisible;
    private double _ameneZoom; // clé du cache d'occurrence visible

    // Défilement d'occurrence planifié et coalescé (TXT-05,
    // journal 83 : GEL, rafale 206 145 ms). Mécanisme prouvé :
    // AmenerOccurrenceEnVue lisait la géométrie en synchrone à
    // chaque FindNext (GetCharacterRect, offsets du
    // ScrollViewer). Or GetCharacterRect lève
    // InvalidOperationException quand le layout du TextView
    // est invalide (garde IsValid de TextDocumentView /
    // DocumentPageTextView, sources WPF), et
    // ScrollToVerticalOffset invalide l'arrange sans qu'aucune
    // passe de layout ne tourne entre deux FindNext d'une
    // rafale synchrone : chaque appel retombait sur le repli
    // BringIntoView du catch, qui force un layout complet
    // synchrone (Measure/Arrange, formatage PtsHost du
    // paragraphe) et ré-invalide — un layout complet par
    // FindNext (~41 ms mesurés, 5 000 appels). Le cache de
    // paragraphe visible ne sauvait rien : un paragraphe plus
    // haut que le viewport n'est jamais « entièrement
    // visible » (MemoriserParagrapheVisible). Correctif :
    // même patron que RefreshBarreOutils — le défilement est
    // planifié une seule fois par cycle Dispatcher, à
    // priorité Render (après la passe de layout, géométrie
    // valide) ; une rafale ne paie qu'un défilement, vers la
    // dernière occurrence. La sélection, elle, reste posée
    // en synchrone par SelectionnerOccurrence : seul le
    // défilement attend le prochain rendu, comme tout
    // BringIntoView WPF. Gardes à l'exécution différée :
    // texte inchangé (version de carte), même document,
    // sélection toujours égale à l'occurrence planifiée (un
    // clic ou une frappe entre-temps annule le défilement au
    // lieu de ramener la vue sur une occurrence périmée),
    // boîte chargée.
    private bool _vueOccurrencePlanifiee;
    private Controls.RichTextBox? _vueOccurrenceBoite;
    private TextPointer? _vueOccurrenceDebut;
    private int _vueOccurrenceVersion = -1;

    // Établissement synchrone unique de la vue d'occurrence
    // (TXT-05, journal 112 : piège it.3 E1-E4). Mécanisme
    // prouvé par le journal et les sources WPF :
    // Selection.Select descend dans TextSelection.NotifyChanged
    // (TextStore.OnSelectionChanged, FireChanged,
    // ValidateLayout, UpdateCaretState). Tant que l'état
    // caret/layout n'est pas établi (focus + passe de layout
    // complétée), chaque Select au-delà de la région formatée
    // retenue repaie un coût natif synchrone uniforme
    // (~4,5 ms/appel mesurés, 500/500 appels > 1 ms aux
    // boucles E1/E2 sans focus) ; après établissement
    // (boucle E3 : Focus + pompe), le même Select coûte
    // ~0,04 ms/appel aux mêmes positions. Le Select brut
    // (E1/E2) contourne la librairie : le coût est natif,
    // mais son déclencheur est l'absence d'établissement,
    // que SelectionnerOccurrence peut poser une fois par
    // fenêtre de viewport au lieu de le laisser se repayer
    // à chaque appel d'une rafale synchrone (la pompe
    // Dispatcher ne tourne pas entre deux FindNext).
    // Établissement, chemin focus seulement (FindNext /
    // FindPrevious publics, qui focalisent déjà la boîte —
    // le focus est posé avant le Select au lieu d'après,
    // état final identique) : Focus, puis si le rectangle
    // de l'occurrence est invalide ou hors viewport,
    // défilement synchrone vers l'occurrence (même formule
    // rect que AmenerOccurrenceEnVue, prouvée fiable par
    // TXT-16) et UpdateLayout unique — le paragraphe cible
    // devient paragraphe de viewport, formaté et retenu,
    // et la mise à jour caret en attente se complète sur
    // la passe de layout. Bornes anti-journal-83 : lecture
    // du rectangle seulement layout valide (GetCharacterRect
    // lève sinon) et sous try/catch ; au plus deux
    // UpdateLayout par établissement ; un établissement qui
    // ne ramène pas l'occurrence dans le viewport est
    // mémorisé par (boîte, paragraphe, version, offset,
    // viewport, zoom) et jamais retenté à clé égale — le
    // défilement différé existant garde le dernier mot sur
    // la position finale. Chemin sans focus (recherche de
    // la barre d'outils, focus:false) : aucun établissement,
    // comportement inchangé, le focus de la boîte de
    // recherche n'est jamais volé.
    private Controls.RichTextBox? _etabliBoite;
    private Paragraph? _etabliParagraphe;
    private long _etabliVersion = -1;
    private double _etabliOffset;
    private double _etabliViewport;
    private double _etabliZoom;
    private double _etabliRectTop;
    private bool _etabliReussi = true;

    private void EtablirVueOccurrence(Controls.RichTextBox boite, TextPointer debut, bool focus)
    {
        if (!focus || !boite.IsLoaded) return;
        try
        {
            if (!boite.IsKeyboardFocusWithin) boite.Focus();
            ScrollViewer? scroll = boite == _previewBox
                ? ObtenirScrollViewerInterne(boite, ref _scrollApercu)
                : ObtenirScrollViewerInterne(boite, ref _scrollEditeur);
            if (scroll == null) return;
            double viewport = scroll.ViewportHeight > 0 ? scroll.ViewportHeight : boite.ActualHeight;
            if (viewport <= 0) return;
            if (boite.IsMeasureValid && boite.IsArrangeValid)
            {
                Rect rect = debut.GetCharacterRect(LogicalDirection.Forward);
                if (!rect.IsEmpty && rect.Top >= -0.5 && rect.Bottom <= viewport + 0.5)
                    return; // déjà établi : occurrence dans le viewport
            }
            Paragraph? paragraphe = debut.Paragraph;
            double rectTop = double.NaN;
            if (boite.IsMeasureValid && boite.IsArrangeValid)
            {
                Rect rectLu = debut.GetCharacterRect(LogicalDirection.Forward);
                if (!rectLu.IsEmpty) rectTop = rectLu.Top;
            }
            // Borne anti-répétition : seul un établissement
            // resté sans effet (occurrence toujours hors
            // viewport après les passes) bloque une nouvelle
            // tentative, et seulement tant que l'occurrence
            // reste dans la même fenêtre d'échec — un caret
            // qui sort du viewport après un établissement
            // réussi, ou qui revient au début (wrap), réétablit.
            if (!_etabliReussi
                && ReferenceEquals(boite, _etabliBoite)
                && ReferenceEquals(paragraphe, _etabliParagraphe)
                && _etabliVersion == _carteVersion
                && _etabliOffset == scroll.VerticalOffset
                && _etabliViewport == viewport
                && _etabliZoom == Zoom
                && !double.IsNaN(rectTop)
                && Math.Abs(rectTop - _etabliRectTop) <= viewport)
                return;
            bool reussi = false;
            for (int passe = 0; passe < 2 && !reussi; passe++)
            {
                boite.UpdateLayout();
                Rect rect = debut.GetCharacterRect(LogicalDirection.Forward);
                if (rect.IsEmpty || double.IsNaN(rect.Top) || double.IsInfinity(rect.Top))
                {
                    paragraphe?.BringIntoView();
                    continue;
                }
                rectTop = rect.Top;
                if (rect.Top >= -0.5 && rect.Bottom <= viewport + 0.5)
                {
                    reussi = true;
                    break;
                }
                double cible = scroll.VerticalOffset + rect.Top
                    - Math.Max(0, (viewport - rect.Height) / 3);
                if (cible < 0) cible = 0;
                if (Math.Abs(cible - scroll.VerticalOffset) <= 0.5)
                    break; // défilement sans effet : borne atteinte
                scroll.ScrollToVerticalOffset(cible);
            }
            _etabliBoite = boite;
            _etabliParagraphe = paragraphe;
            _etabliVersion = _carteVersion;
            _etabliOffset = scroll.VerticalOffset;
            _etabliViewport = viewport;
            _etabliZoom = Zoom;
            _etabliRectTop = rectTop;
            _etabliReussi = reussi;
        }
        catch (Exception)
        {
            // Repli : comportement antérieur (Select puis
            // défilement différé), jamais de crash de recherche.
        }
    }

    private void PlanifierAmenerOccurrenceEnVue(Controls.RichTextBox boite, TextPointer debut)
    {
        _vueOccurrenceBoite = boite;
        _vueOccurrenceDebut = debut;
        _vueOccurrenceVersion = _carteVersion;
        if (_vueOccurrencePlanifiee) return;
        _vueOccurrencePlanifiee = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Render, () =>
        {
            _vueOccurrencePlanifiee = false;
            Controls.RichTextBox? boiteVue = _vueOccurrenceBoite;
            TextPointer? debutVue = _vueOccurrenceDebut;
            int versionVue = _vueOccurrenceVersion;
            _vueOccurrenceBoite = null;
            _vueOccurrenceDebut = null;
            if (boiteVue == null || debutVue == null || !boiteVue.IsLoaded) return;
            if (versionVue != _carteVersion) return;
            if (!ReferenceEquals(boiteVue.Document, _documentOccurrenceRecherche)) return;
            if (_debutOccurrenceRecherche == null || _finOccurrenceRecherche == null) return;
            if (boiteVue.Selection.Start.CompareTo(_debutOccurrenceRecherche) != 0
                || boiteVue.Selection.End.CompareTo(_finOccurrenceRecherche) != 0) return;
            AmenerOccurrenceEnVue(boiteVue, debutVue);
        });
    }

    // Fait défiler le ScrollViewer interne pour amener le
    // caractère visé dans le tiers supérieur de la vue. Repli
    // sur BringIntoView si la géométrie n'est pas encore prête.
    // Appelé seulement depuis l'action différée ci-dessus
    // (layout valide) : aucun appel synchrone depuis FindNext /
    // FindPrevious.
    private void AmenerOccurrenceEnVue(Controls.RichTextBox boite, TextPointer debut)
    {
        try
        {
            // ScrollViewer en cache (ObtenirScrollViewerInterne) :
            // TrouverScrollViewerInterne refaisait un parcours
            // d'arbre visuel à chaque FindNext (TXT-05).
            ScrollViewer? scroll = boite == _previewBox
                ? ObtenirScrollViewerInterne(boite, ref _scrollApercu)
                : ObtenirScrollViewerInterne(boite, ref _scrollEditeur);
            Paragraph? paragraphe = debut.Paragraph;
            if (scroll != null && paragraphe != null && _ameneParagrapheVisible
                && ReferenceEquals(paragraphe, _ameneParagraphe)
                && _ameneVersion == _carteVersion
                && scroll.VerticalOffset == _ameneOffset
                && scroll.ViewportHeight == _ameneViewport
                && _ameneZoom == Zoom)
            {
                return;
            }
            Rect rect = debut.GetCharacterRect(LogicalDirection.Forward);
            if (scroll == null || rect.IsEmpty
                || double.IsNaN(rect.Top) || double.IsInfinity(rect.Top))
            {
                debut.Paragraph?.BringIntoView();
                return;
            }
            double viewport = scroll.ViewportHeight > 0 ? scroll.ViewportHeight : boite.ActualHeight;
            // Déjà entièrement visible : aucun défilement (évite un
            // ScrollToVerticalOffset + relayout par FindNext en
            // rafale, optimisation 2026-12-04 TXT-05).
            if (rect.Top >= 0 && rect.Bottom <= viewport)
            {
                MemoriserParagrapheVisible(paragraphe, scroll, viewport);
                return;
            }
            double cible = scroll.VerticalOffset + rect.Top
                - Math.Max(0, (viewport - rect.Height) / 3);
            if (cible < 0) cible = 0;
            if (Math.Abs(cible - scroll.VerticalOffset) > 0.5)
                scroll.ScrollToVerticalOffset(cible);
            // Après défilement, la visibilité du paragraphe entier
            // n'est pas prouvée : le prochain FindNext recalcule
            // une fois, puis le cache prend le relais si le
            // paragraphe tient dans la vue.
            _ameneParagraphe = paragraphe;
            _ameneVersion = _carteVersion;
            _ameneOffset = scroll.VerticalOffset;
            _ameneViewport = scroll.ViewportHeight;
            _ameneZoom = Zoom;
            _ameneParagrapheVisible = false;
        }
        catch (Exception)
        {
            debut.Paragraph?.BringIntoView();
        }
    }

    // Mémorise qu'un paragraphe tient entièrement dans la vue
    // (bornes ContentStart/ContentEnd dans le viewport) : les
    // FindNext suivants dans ce paragraphe, sans édition ni
    // défilement, n'ont aucun calcul de géométrie à refaire.
    private void MemoriserParagrapheVisible(Paragraph? paragraphe, ScrollViewer scroll, double viewport)
    {
        _ameneParagraphe = paragraphe;
        _ameneVersion = _carteVersion;
        _ameneOffset = scroll.VerticalOffset;
        _ameneViewport = scroll.ViewportHeight;
        _ameneZoom = Zoom;
        _ameneParagrapheVisible = false;
        if (paragraphe == null) return;
        Rect haut = paragraphe.ContentStart.GetCharacterRect(LogicalDirection.Forward);
        Rect bas = paragraphe.ContentEnd.GetCharacterRect(LogicalDirection.Backward);
        if (!haut.IsEmpty && !bas.IsEmpty
            && haut.Top >= 0 && bas.Bottom <= viewport)
        {
            _ameneParagrapheVisible = true;
        }
    }

    // Un segment de texte brut : texte d'un Run ou marqueur
    // produit par un symbole (\r\n, marqueur de liste, \t,
    // espace d'élément embarqué), son index de premier caractère
    // dans le texte brut reconstruit et le nombre de symboles
    // qu'il couvre.
    private sealed record SegmentTexte(TextPointer Debut, int IndexDebut, string Texte, int Symboles);

    /// <summary>
    /// Un bloc rendu de l'aperçu et sa source : bornes dans Text
    /// (début, longueur, texte source). C'est la correspondance qui
    /// permet d'éditer un bloc de l'aperçu en révélant sa source
    /// reconstruite à chaque rendu depuis le modèle public
    /// .
    /// </summary>
    private sealed class BlocSource
    {
        public BlocSource(Block bloc, int debut, int longueur, string source)
        {
            Bloc = bloc;
            Debut = debut;
            Longueur = longueur;
            Source = source;
        }

        public Block Bloc { get; }
        public int Debut { get; }
        public int Longueur { get; }
        public string Source { get; }
    }

    /// <summary>
    /// Reconstruit le texte brut du document, Run par Run, dans
    /// l'ordre, avec "\r\n" entre les blocs (comme TextRange.Text).
    /// Chaque Run est repéré par son TextPointer de début : on peut
    /// ensuite retrouver la position exacte d'un index de caractère.
    /// </summary>
    private (string Texte, List<SegmentTexte> Segments) CartographierTexte(Controls.RichTextBox boite)
    {
        // Clé de carte : l'instance du document fait partie de la
        // clé — un Document remplacé sans LeverTextChanged ne sert
        // plus des segments périmés.
        if (ReferenceEquals(_carteBoite, boite)
            && ReferenceEquals(_carteDocument, boite.Document)
            && _carteVersionCache == _carteVersion)
            return (_carteTexteCache, _carteSegmentsCache);
        var segments = new List<SegmentTexte>();
        var texte = new StringBuilder();
        // Marche des symboles alignée sur GetTextInternal : chaque
        // symbole non-texte contribue exactement les caractères que
        // TextRange.Text produit pour lui (\t de cellule, \r\n de
        // LineBreak/BlockUIContainer/AnchoredBlock, espace
        // d'élément embarqué). La conversion passe par
        // MarqueurSymbole : un TextRange borné au symbole suffit
        // hors fins de paragraphe/LineBreak, dont la normalisation
        // WPF écrase le segment à "" (voir MarqueurSymbole). La
        // marche est itérative (aucune récursion sur la profondeur)
        // et plafonnée : au-delà, la carte couvre le préfixe mappé.
        const int PlafondElements = 1_000_000;
        int elements = 0;
        TextPointer pointeur = boite.Document.ContentStart;
        while (elements < PlafondElements)
        {
            TextPointerContext contexte =
                pointeur.GetPointerContext(LogicalDirection.Forward);
            if (contexte == TextPointerContext.None) break;
            elements++;
            TextPointer? suivant =
                pointeur.GetNextContextPosition(LogicalDirection.Forward);
            if (suivant == null) break;
            if (contexte == TextPointerContext.Text)
            {
                string run = pointeur.GetTextInRun(LogicalDirection.Forward);
                if (run.Length > 0)
                {
                    segments.Add(new SegmentTexte(pointeur, texte.Length, run, run.Length));
                    texte.Append(run);
                }
            }
            else
            {
                string marqueur = MarqueurSymbole(pointeur, suivant, contexte);
                if (marqueur.Length > 0)
                {
                    segments.Add(new SegmentTexte(pointeur, texte.Length, marqueur, 1));
                    texte.Append(marqueur);
                }
            }
            pointeur = suivant;
        }
        _carteBoite = boite;
        _carteDocument = boite.Document;
        _carteVersionCache = _carteVersion;
        _carteTexteCache = texte.ToString();
        _carteSegmentsCache = segments;
        return (_carteTexteCache, segments);
    }

    // Marqueur plain-text d'un symbole non-texte. Un TextRange
    // borné au symbole ne suffit pas : sa normalisation
    // (CreateNormalizedTextSegment) écrase le segment des fins
    // de paragraphe/LineBreak (début normalisé Forward >= fin
    // normalisée Backward -> segment vide), donc aucun
    // séparateur \t/\r\n n'entrait dans la carte et la fin
    // d'une occurrence en fin de cellule/paragraphe retombait
    // sur le Run suivant (sélection de cellule entière,
    // Selection.Text = "chat\t"). Les fins
    // Paragraph/BlockUIContainer/LineBreak sont donc
    // converties directement, comme GetTextInternal
    // (PlainConvertParagraphEnd) ; les symboles de structure
    // de tableau (Table/TableRowGroup/TableRow/TableCell,
    // débuts et fins) rendent "" directement, comme
    // GetTextInternal les saute : relus par un TextRange
    // borné au symbole, ils ne sont pas locaux — le
    // constructeur passe par SelectPrivate ->
    // BuildTableRange, qui normalise les bornes vers les
    // cellules voisines et construit une sélection de
    // cellules ; le .Text relu duplique alors le texte des
    // cellules (segment marqueur Symboles=1 au texte long,
    // occurrences trouvées dans du texte dupliqué, bornes
    // écrasées par PointerVersIndex sur les arêtes du
    // symbole). Les autres symboles gardent
    // la relecture TextRange (espace d'élément embarqué,
    // \r\n d'AnchoredBlock, "" structurel).
    private static string MarqueurSymbole(
        TextPointer pointeur, TextPointer suivant, TextPointerContext contexte)
    {
        if (contexte == TextPointerContext.ElementEnd)
        {
            if (pointeur.Parent is Paragraph paragraphe)
                return SeparateurFinParagraphe(paragraphe, suivant);
            if (pointeur.Parent is BlockUIContainer bloc)
                return SeparateurFinParagraphe(bloc, suivant);
            if (pointeur.Parent is LineBreak)
                return "\r\n";
            if (pointeur.Parent is Table or TableRowGroup or TableRow or TableCell)
                return "";
        }
        else if (contexte == TextPointerContext.ElementStart)
        {
            if (pointeur.GetAdjacentElement(LogicalDirection.Forward)
                is Table or TableRowGroup or TableRow or TableCell)
                return "";
        }
        return new TextRange(pointeur, suivant).Text;
    }

    private static string SeparateurFinParagraphe(TextElement bloc, TextPointer apresFin)
    {
        // Premier bloc de sa collection et fin de cellule juste
        // après : \t si une cellule suit, \r\n si la rangée
        // finit (PlainConvertParagraphEnd).
        if (apresFin.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.ElementEnd
            && apresFin.Parent is TableCell cellule
            && cellule.Blocks.FirstBlock == bloc)
        {
            TextPointer? apresCellule =
                apresFin.GetNextContextPosition(LogicalDirection.Forward);
            return apresCellule != null
                && apresCellule.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.ElementStart
                ? "\t"
                : "\r\n";
        }
        return "\r\n";
    }

    /// <summary>
    /// TextPointer du caractère d'index donné dans le texte brut.
    /// P9 : l'ancien code faisait
    /// Document.ContentStart.GetPositionAtOffset(index) — or un
    /// décalage de TextPointer compte aussi les balises (début de
    /// paragraphe, début de Run : 2 symboles avant le premier
    /// caractère), pas seulement les caractères. La sélection
    /// tombait 2 caractères trop tôt (« y d » au lieu de « dog »,
    /// image14 du rapport). Ici on ne déplace le pointeur qu'à
    /// l'intérieur d'un seul Run, où les décalages sont de purs
    /// caractères : la sélection tombe exactement sur l'occurrence.
    /// </summary>
    private TextPointer? PointerVersIndex(
        Controls.RichTextBox boite, List<SegmentTexte> segments, int index, string texte)
    {
        if (index >= texte.Length) return boite.Document.ContentEnd;
        if (index <= 0) return boite.Document.ContentStart;
        // Recherche binaire (optimisation 2026-12-04, TXT-05) :
        // les segments sont triés par IndexDebut ; l'ancien
        // balayage linéaire coûtait O(segments) par FindNext.
        int bas = 0, haut = segments.Count - 1, candidat = -1;
        while (bas <= haut)
        {
            int milieu = bas + (haut - bas) / 2;
            if (segments[milieu].IndexDebut <= index)
            {
                candidat = milieu;
                bas = milieu + 1;
            }
            else haut = milieu - 1;
        }
        if (candidat >= 0)
        {
            SegmentTexte segment = segments[candidat];
            int fin = segment.IndexDebut + segment.Texte.Length;
            if (index <= fin)
            {
                int delta = index - segment.IndexDebut;
                TextPointer? resultat;
                int indexResultat;
                if (segment.Symboles == segment.Texte.Length)
                {
                    // Base incrémentale : le pointeur mémorisé
                    // est dans ce segment (index entre son
                    // début et l'index visé) et la carte n'a
                    // pas changé — avancer depuis lui coûte
                    // seulement le delta restant.
                    // Le pointeur doit aussi être à l'intérieur
                    // du segment (CompareTo) : un pointeur
                    // résolu sur un segment marqueur précédent
                    // (fin d'un \r\n de fin de rangée) porte
                    // l'index du début du segment suivant tout
                    // en étant avant son Debut de plusieurs
                    // symboles structurels ; avancer en
                    // symboles depuis lui tomberait dans la
                    // structure du tableau, pas dans le texte.
                    resultat = _pointeurResolu != null
                        && _versionPointeurResolu == _carteVersion
                        && ReferenceEquals(_documentPointeurResolu, boite.Document)
                        && _indexPointeurResolu >= segment.IndexDebut
                        && _indexPointeurResolu <= index
                        && _pointeurResolu.CompareTo(segment.Debut) >= 0
                        ? _pointeurResolu.GetPositionAtOffset(index - _indexPointeurResolu)
                        : segment.Debut.GetPositionAtOffset(delta);
                    indexResultat = index;
                }
                else
                {
                    // Segment marqueur : début du marqueur, ou juste après lui
                    // si l'index vise sa fin.
                    resultat = delta <= 0
                        ? segment.Debut
                        : segment.Debut.GetPositionAtOffset(segment.Symboles);
                    indexResultat = delta <= 0 ? segment.IndexDebut : fin;
                }
                if (resultat != null)
                {
                    _pointeurResolu = resultat;
                    _indexPointeurResolu = indexResultat;
                    _versionPointeurResolu = _carteVersion;
                    _documentPointeurResolu = boite.Document;
                }
                return resultat;
            }
            // Index dans un séparateur : début du segment suivant.
            if (candidat + 1 < segments.Count) return segments[candidat + 1].Debut;
        }
        else if (segments.Count > 0)
        {
            return segments[0].Debut;
        }
        return boite.Document.ContentEnd;
    }

    #endregion

    #region Néon (lueur sur la bordure, texte net)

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

    #region Badge (pastille sur un coin)

    // Pastille du badge : créée une seule fois par grille racine et
    // réutilisée tant que le template ne change pas. Si le template
    // est réappliqué, la grille est une nouvelle instance : on recrée
    // la pastille pour la nouvelle grille (l'ancienne part avec
    // l'ancien arbre visuel). IsHitTestVisible = false (posé par
    // BadgeHelper.CreateBadge) : la pastille ne bloque jamais les clics.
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
    // appliqué, ex. : BadgeText posé avant le chargement ; la pose
    // est rattrapée par AttachBadge dans OnApplyTemplate).
    private void RefreshBadge()
    {
        if (_badge == null) return;
        BadgeHelper.UpdateBadge(_badge, BadgeText, BadgeBackground, BadgeForeground, BadgeBorderBrush, BadgeBorderThickness);
        BadgeHelper.PositionBadge(_badge, BadgePosition);
    }

    #endregion

    #region Template

    // La Language héritée change (xml:lang de la fenêtre, bascule
    // de langue de l'app hôte) : les textes du contrôle suivent,
    // comme au changement de UiLanguage. Les méthodes de
    // rafraîchissement gardent leurs champs null (template pas
    // encore appliqué pendant le chargement : aucun plantage).
    /// <summary>OnPropertyChanged(DependencyPropertyChangedEventArgs).</summary>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        FreezableHelper.TransfertHeriteSurChangement(this, e);
        base.OnPropertyChanged(e);
        if (e.Property == LanguageProperty)
        {
            PlanifierRefreshLangueUi();
            // Mot du point badge dans la nouvelle Language héritée :
            // sans effet si UiLanguage décide déjà.
            UiaHelper.LeverChangementStatutBadgeLangue(
                this, BadgeText, UiLanguage, UiLanguage,
                (e.OldValue as System.Windows.Markup.XmlLanguage)?.IetfLanguageTag,
                (e.NewValue as System.Windows.Markup.XmlLanguage)?.IetfLanguageTag);
        }
        // Largeurs de barre dépendantes de la police héritée
        // (libellé de la bascule) : cache vidé (gel L5F-04
        // round 2).
        if (e.Property == FontFamilyProperty || e.Property == FontSizeProperty)
            _largeursBarreCache.Clear();
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new RichTextBoxCustomAutomationPeer(this);

    // Accessibilité (UIA) : boîte interne exposée au peer pour
    // déléguer le motif Text au peer du RichTextBox d'origine.
    internal Controls.RichTextBox? BoiteInterneUIA => _innerBox;

    // Boîte servie par le peer UIA : l'aperçu rendu en mode
    // Markdown (c'est le document que l'utilisateur voit et
    // sélectionne), sinon l'éditeur — même choix que la
    // recherche (BoiteRecherche). Avant l'audit UIA 2026-12-05,
    // le peer servait toujours l'éditeur, donc la source
    // Markdown avec ses marqueurs pendant que l'écran montrait
    // le rendu.
    internal Controls.RichTextBox? BoiteActiveUIA => BoiteRecherche();

    // Boîte non servie (l'autre zone) : agrégée par le peer
    // (EventsSource) mais ses enfants texte ne sont pas
    // promus dans l'arbre UIA tant qu'elle est invisible.
    internal Controls.RichTextBox? BoiteInactiveUIA =>
        MarkdownPreview && _previewBox != null ? _innerBox : _previewBox;

    /// <summary>OnApplyTemplate(). À la réapplication, la sélection
    /// est restaurée en offsets symboles ; l'historique Undo/Redo
    /// appartient au TextEditor de l'ancien champ interne et ne se
    /// transfère pas (perte documentée).</summary>
    public override void OnApplyTemplate()
    {
        EntrerFenetrePose();
        try { OnApplyTemplateInterne(); }
        finally { SortirFenetrePose(); }
    }

    private void OnApplyTemplateInterne()
    {
        base.OnApplyTemplate();
        // Réapplication du template : l'ancien champ interne
        // détient encore le Document (un FlowDocument ne peut
        // appartenir qu'à un seul RichTextBox) ; on le libère
        // avant de le poser sur le nouveau champ, sinon
        // ArgumentException « Le document appartient déjà à un
        // autre RichTextBox » (constat test v59).
        Controls.RichTextBox? ancienInner = _innerBox;
        // Sélection sauvegardée en symboles : le Document déménage
        // vers le nouveau champ interne ; sans restauration, le
        // curseur repartait au début. L'historique Undo/Redo, lui,
        // appartient au TextEditor de l'ancien champ et ne se
        // transfère pas : perte documentée, seule la sélection est
        // restaurée.
        FlowDocument? docSauve = ancienInner?.Document;
        int selDebutSymboles = -1;
        int selFinSymboles = -1;
        if (ancienInner != null && docSauve != null)
        {
            try
            {
                selDebutSymboles = docSauve.ContentStart
                    .GetOffsetToPosition(ancienInner.Selection.Start);
                selFinSymboles = docSauve.ContentStart
                    .GetOffsetToPosition(ancienInner.Selection.End);
            }
            catch (Exception)
            {
                selDebutSymboles = -1;
                selFinSymboles = -1;
            }
        }

        // On se désabonne d'abord (sécurité si le template est réappliqué).
        if (_innerBox != null)
        {
            _innerBox.TextChanged -= InnerBox_TextChanged;
            _innerBox.SelectionChanged -= InnerBox_SelectionChanged;
            _innerBox.PreviewMouseWheel -= Editeur_PreviewMouseWheel;
            _innerBox.PreviewMouseLeftButtonDown -= Editeur_PreviewMouseLeftButtonDown;
            DataObject.RemovePastingHandler(_innerBox, InnerBox_Pasting);
            _innerBox.PreviewDragOver -= Editeur_PreviewDragOver;
            _innerBox.PreviewDrop -= Editeur_PreviewDrop;
        }
        if (_previewBox != null)
        {
            _previewBox.PreviewMouseWheel -= Editeur_PreviewMouseWheel;
            _previewBox.PreviewMouseLeftButtonDown -= Editeur_PreviewMouseLeftButtonDown;
            _previewBox.RemoveHandler(UIElement.PreviewMouseLeftButtonDownEvent,
                new MouseButtonEventHandler(PreviewBox_PreviewMouseLeftButtonDown));
            _previewBox.RemoveHandler(UIElement.PreviewMouseLeftButtonUpEvent,
                new MouseButtonEventHandler(PreviewBox_PreviewMouseLeftButtonUp));
            _previewBox.RemoveHandler(Keyboard.PreviewKeyDownEvent,
                new KeyEventHandler(PreviewBox_PreviewKeyDown));
            DataObject.RemovePastingHandler(_previewBox, Apercu_Pasting);
            _previewBox.PreviewDragOver -= Apercu_PreviewDragOver;
            _previewBox.PreviewDrop -= Apercu_PreviewDrop;
        }
        if (_hamburgerBtn != null) _hamburgerBtn.Click -= HamburgerBtn_Click;
        // Parties de la barre du template précédent : décâblées
        // avant remplacement. _barreBranchee retombe jusqu'au
        // branchement des nouvelles parties : les rafraîchissements
        // intermédiaires (RefreshModeAffichage) ne touchent pas les
        // anciennes instances abandonnées.
        DesabonnerBarreOutils();
        _barreBranchee = false;
        // Popups de couleur et groupe Undo de session : fermés avant
        // le remplacement du champ interne, le groupe ne doit pas
        // rester ouvert sur l'ancienne boîte.
        FermerPopupsCouleur();
        FermerGroupeCouleur();

        _innerBox = GetTemplateChild("PART_InnerBox") as Controls.RichTextBox;
        _previewBox = GetTemplateChild("PART_PreviewBox") as Controls.RichTextBox;
        // Nom UIA du composite transmis aux boîtes focalisées :
        // l'événement de focus part du peer de la boîte active.
        UiaHelper.TransmettreNomUia(_innerBox);
        UiaHelper.TransmettreNomUia(_previewBox);
        _editorGrid = GetTemplateChild("PART_EditorGrid") as Controls.Grid;
        // Désabonnement de l'ancien cadre avant réassignation.
        if (_toolbarBorder != null)
            _toolbarBorder.IsVisibleChanged -= ToolbarBorder_IsVisibleChanged;
        _toolbarBorder = GetTemplateChild("PART_ToolbarBorder") as Controls.Border;
        if (_toolbarBorder != null)
        {
            _toolbarBorder.IsVisibleChanged += ToolbarBorder_IsVisibleChanged;
        }
        _toolbarPanel = GetTemplateChild("PART_ToolbarPanel") as Controls.StackPanel;
        _hamburgerBtn = GetTemplateChild("PART_HamburgerBtn") as Controls.Button;
        if (_overflowPopup != null)
        {
            _overflowPopup.Closed -= OverflowPopup_Closed;
            _overflowPopup.Opened -= OverflowPopup_Opened;
        }
        _overflowPopup = GetTemplateChild("PART_OverflowPopup") as Controls.Primitives.Popup;
        if (_overflowPopup != null)
        {
            _overflowPopup.Closed += OverflowPopup_Closed;
            _overflowPopup.Opened += OverflowPopup_Opened;
        }
        _overflowPanel = GetTemplateChild("PART_OverflowPanel") as Controls.StackPanel;
        _watermark = GetTemplateChild("PART_Watermark") as Controls.TextBlock;
        _glowBorder = GetTemplateChild("PART_GlowBorder") as Border;
        _statusText = GetTemplateChild("PART_StatusText") as Controls.TextBlock;
        _comboPolice = GetTemplateChild("PART_ComboPolice") as Controls.ComboBox;
        _comboTaille = GetTemplateChild("PART_ComboTaille") as Controls.ComboBox;
        _btnGras = GetTemplateChild("PART_BtnGras") as Controls.Primitives.ToggleButton;
        _btnItalique = GetTemplateChild("PART_BtnItalique") as Controls.Primitives.ToggleButton;
        _btnSouligne = GetTemplateChild("PART_BtnSouligne") as Controls.Primitives.ToggleButton;
        _btnBarre = GetTemplateChild("PART_BtnBarre") as Controls.Primitives.ToggleButton;
        _btnCouleurTexte = GetTemplateChild("PART_BtnCouleurTexte") as Controls.Button;
        _btnSurligneur = GetTemplateChild("PART_BtnSurligneur") as Controls.Primitives.ToggleButton;
        _btnAlignGauche = GetTemplateChild("PART_BtnAlignGauche") as Controls.Primitives.ToggleButton;
        _btnAlignCentre = GetTemplateChild("PART_BtnAlignCentre") as Controls.Primitives.ToggleButton;
        _btnAlignDroite = GetTemplateChild("PART_BtnAlignDroite") as Controls.Primitives.ToggleButton;
        _btnAlignJustifie = GetTemplateChild("PART_BtnAlignJustifie") as Controls.Primitives.ToggleButton;
        _btnPuces = GetTemplateChild("PART_BtnPuces") as Controls.Primitives.ToggleButton;
        _btnNumeros = GetTemplateChild("PART_BtnNumeros") as Controls.Primitives.ToggleButton;
        _btnAnnuler = GetTemplateChild("PART_BtnAnnuler") as Controls.Button;
        _btnRetablir = GetTemplateChild("PART_BtnRetablir") as Controls.Button;
        _btnEffacer = GetTemplateChild("PART_BtnEffacer") as Controls.Button;
        _btnRecherche = GetTemplateChild("PART_BtnRecherche") as Controls.Button;
        _btnBasculeApercu = GetTemplateChild("PART_BtnBasculeApercu") as Controls.Primitives.ToggleButton;
        _texteBasculeApercu = GetTemplateChild("PART_TexteBasculeApercu") as TextBlock;
        _barreCouleurTexte = GetTemplateChild("PART_BarreCouleurTexte") as Rectangle;
        _barreSurligneur = GetTemplateChild("PART_BarreSurligneur") as Rectangle;

        if (_innerBox != null)
        {
            _innerBox.TextChanged += InnerBox_TextChanged;
            _innerBox.SelectionChanged += InnerBox_SelectionChanged;
            // Molette : l'éditeur fait défiler son propre texte au lieu
            // de la page derrière (voir Editeur_PreviewMouseWheel). Clic
            // : referme les popups de couleur.
            _innerBox.PreviewMouseWheel += Editeur_PreviewMouseWheel;
            _innerBox.PreviewMouseLeftButtonDown += Editeur_PreviewMouseLeftButtonDown;
            // Collage sécurisé : Pasting assainit collage et dépôt (le
            // TextEditor lève Pasting pour les deux) ;
            // PreviewDragOver/PreviewDrop refusent tôt ce que la
            // politique rejette (voir la région Collage sécurisé).
            // Historique d'annulation relevé : le défaut WPF (100)
            // tronquait l'Undo d'une longue session d'édition (500
            // frappes + 500 Undo laissaient 401 caractères, TXT-07).
            // 1000 entrées bornent la mémoire (deltas de texte
            // seulement).
            _innerBox.UndoLimit = 1000;
            DataObject.AddPastingHandler(_innerBox, InnerBox_Pasting);
            _innerBox.PreviewDragOver += Editeur_PreviewDragOver;
            _innerBox.PreviewDrop += Editeur_PreviewDrop;
            _innerBox.IsReadOnly = IsReadOnly;
            // Document interactif dans l'éditeur aussi : sans
            // IsDocumentEnabled, FlowDocument.IsEnabledCore
            // coerce tout le document à désactivé — les liens
            // de l'éditeur (Document d'hôte, StyledText,
            // MarkdownText) ne répondaient ni au Ctrl+clic ni
            // à UIA Invoke (ElementNotEnabledException,
            // journal 288 LNK-13), alors que LinkClicked les
            // promet. Le clic simple continue d'éditer
            // (Hyperlink natif : navigation seulement si
            // Ctrl en contenu éditable). Coercion forcée :
            // un document assigné avant cette pose garde
            // sinon sa valeur coercée périmée.
            _innerBox.IsDocumentEnabled = true;
            _innerBox.Document?.CoerceValue(ContentElement.IsEnabledProperty);
            _innerBox.Language = LangueCorrecteur();
            SpellCheck.SetIsEnabled(_innerBox, SpellCheckEnabled);
        }
        if (_previewBox != null)
        {
            _previewBox.PreviewMouseWheel += Editeur_PreviewMouseWheel;
            _previewBox.PreviewMouseLeftButtonDown += Editeur_PreviewMouseLeftButtonDown;
            // Édition de bloc : clic simple = révéler la source du bloc
            // ; Entrée / F2 = même chose au clavier. handledEventsToo :
            // le TextEditor du RichTextBox peut marquer ces événements
            // Preview comme traités (capture de la souris, pose du
            // curseur) avant que nos handlers ne passent ; avec += ils
            // seraient sautés et le clic n'ouvrirait jamais l'édition
            // (constat v57 : « MarkdownBlockEditingEnabled fonctionne
            // absolument pas » au clic, alors que F2 marchait).
            // AddHandler avec handledEventsToo garantit notre passage ;
            // nos handlers ne marquent Handled que quand ils ouvrent
            // l'édition.
            _previewBox.AddHandler(UIElement.PreviewMouseLeftButtonDownEvent,
                new MouseButtonEventHandler(PreviewBox_PreviewMouseLeftButtonDown), true);
            _previewBox.AddHandler(UIElement.PreviewMouseLeftButtonUpEvent,
                new MouseButtonEventHandler(PreviewBox_PreviewMouseLeftButtonUp), true);
            _previewBox.AddHandler(Keyboard.PreviewKeyDownEvent,
                new KeyEventHandler(PreviewBox_PreviewKeyDown), true);
            // Aperçu en lecture seule : garde explicite contre tout
            // collage/dépôt, même si un consommateur restyle la partie ;
            // seul le champ d'édition de bloc reçoit du texte (borné).
            DataObject.AddPastingHandler(_previewBox, Apercu_Pasting);
            _previewBox.PreviewDragOver += Apercu_PreviewDragOver;
            _previewBox.PreviewDrop += Apercu_PreviewDrop;
            // Lecture seule forcée en code : un template consommateur
            // qui oublie IsReadOnly sur PART_PreviewBox rendrait
            // l'aperçu éditable au clavier, hors de tout handler (aucun
            // TextChanged branché sur _previewBox : bornes de blocs et
            // carte périmées en silence). IsDocumentEnabled garde liens
            // et sélection actifs en lecture seule.
            _previewBox.IsReadOnly = true;
            _previewBox.IsDocumentEnabled = true;
            _previewBox.Document?.CoerceValue(ContentElement.IsEnabledProperty);
            _previewBox.Language = LangueCorrecteur();
        }
        // Template (ré)appliqué : aucun bloc en édition, la
        // correspondance bloc ↔ source sera reconstruite au rendu.
        _editionEnCours = false;
        _editeurBloc = null;
        _sourisApercuEnfoncee = false;
        _lienApercuPresseUri = null;
        _lienApercuPresseTexte = null;
        _blocsApercu = new List<BlocSource>();
        _scrollEditeur = null;
        _scrollApercu = null;
        if (_hamburgerBtn != null) _hamburgerBtn.Click += HamburgerBtn_Click;
        if (_overflowPopup != null && _hamburgerBtn != null)
        {
            _overflowPopup.PlacementTarget = _hamburgerBtn;
            _overflowPopup.Placement = PlacementMode.Bottom;
            // StaysOpen=true : à false, l'ouverture de la liste d'une
            // combo du menu (sa propre Popup, capture native) fermait le
            // débordement pendant le choix de police. La fermeture
            // extérieure est manuelle, comme les popups de couleur
            // (suivi de fenêtre : clic extérieur, Échap, désactivation).
            _overflowPopup.StaysOpen = true;
        }

        // Nouvelle boîte interne possible : le cache de texte
        // repart de zéro (SyncTextToInner le réalimente).
        _texteCache = null;
        _styledCache = null;
        _markdownCache = null;
        InvaliderCarteBords();
        // État initial : le document et le texte posés en XAML/code
        // avant le chargement doivent remplir le champ interne.
        if (_innerBox != null)
        {
            if (Document == null)
            {
                // SetCurrentValue : adopter le document du champ interne
                // sans détruire un Binding.
                _documentInterne = true;
                SetCurrentValue(DocumentProperty, _innerBox.Document);
            }
            else if (!ReferenceEquals(_innerBox.Document, Document))
            {
                if (ancienInner != null
                    && !ReferenceEquals(ancienInner, _innerBox)
                    && ReferenceEquals(ancienInner.Document, Document))
                {
                    DebutRemplacementPilote(ancienInner);
                    ancienInner.Document = new FlowDocument();
                    FinRemplacementPilote(ancienInner);
                }
                DebutRemplacementPilote(_innerBox);
                try
                {
                    // MAX-04 chemin Document : Document gros posé en XAML au
                    // premier affichage — SyncTextToInner prendra la branche «
                    // texte égal » sans préparer ; préparer ici, avant la pose.
                    if (DocumentEstGros(Document)) PreparerBarrePourGrosDocument(_innerBox, Document);
                    _innerBox.Document = Document;
                    _documentInterne = false;
                }
                catch (ArgumentException)
                {
                    // Document hébergé par un autre RichTextBox : cloner
                    // (XamlPackage borné) plutôt que perdre le texte ;
                    // OnApplyTemplate tourne pendant le layout, il ne doit pas
                    // lever. Repli : le champ garde son document, Document suit.
                    FlowDocument? clone = ClonerDocumentBorne(Document);
                    bool clonePose = false;
                    if (clone != null)
                    {
                        try
                        {
                            _innerBox.Document = clone;
                            _documentInterne = true;
                            SetCurrentValue(DocumentProperty, clone);
                            clonePose = true;
                        }
                        catch (ArgumentException)
                        {
                            clonePose = false;
                        }
                    }
                    if (!clonePose)
                    {
                        // Clonage échoué : le document affiché
                        // reste celui du champ interne — le
                        // nôtre (TXT-07), ses poses de texte
                        // remplacent le contenu en place.
                        _documentInterne = true;
                        SetCurrentValue(DocumentProperty, _innerBox.Document);
                    }
                }
                finally
                {
                    FinRemplacementPilote(_innerBox);
                }
            }
        }
        SyncTextToInner();
        // Poses StyledText/MarkdownText d'avant template
        // (v60) : appliquée seulement si c'était la dernière
        // pose (Text ou Document posé après gagne) et avant
        // l'établissement de la base — la pose initiale n'est
        // pas une unité Undo, comme celle de Text.
        if (_styledEnAttente != null)
        {
            string enAttente = _styledEnAttente;
            _styledEnAttente = null;
            if (_poseEnAttente == 1) AppliquerStyledText(enAttente);
        }
        if (_markdownEnAttente != null)
        {
            string enAttente = _markdownEnAttente;
            _markdownEnAttente = null;
            if (_poseEnAttente == 2) AppliquerMarkdownText(enAttente);
        }
        // La base initiale est établie (TXT-07) : les poses
        // différentes suivantes sont des unités Undo.
        _premiereSynchronisationFaite = true;
        // Restauration de la sélection sauvegardée, seulement si le
        // même document est toujours affiché (SyncTextToInner a pu
        // le remplacer si Text différait).
        if (_innerBox != null && docSauve != null
            && ReferenceEquals(_innerBox.Document, docSauve)
            && selDebutSymboles >= 0 && selFinSymboles >= selDebutSymboles)
        {
            try
            {
                int totalSymboles = docSauve.ContentStart
                    .GetOffsetToPosition(docSauve.ContentEnd);
                TextPointer? pDebut = docSauve.ContentStart.GetPositionAtOffset(
                    Math.Min(selDebutSymboles, totalSymboles), LogicalDirection.Forward);
                TextPointer? pFin = docSauve.ContentStart.GetPositionAtOffset(
                    Math.Min(selFinSymboles, totalSymboles), LogicalDirection.Forward);
                if (pDebut != null && pFin != null)
                    _innerBox.Selection.Select(pDebut, pFin);
            }
            catch (Exception)
            {
                // Sélection non restaurable : le curseur reste où
                // le nouveau champ l'a mis, jamais de crash en layout.
            }
        }
        // Accessibilité (UIA) : si un lecteur d'écran a déjà
        // créé le peer, les nouvelles boîtes du template sont
        // agrégées tout de suite (EventsSource), avant tout
        // événement de focus sur elles.
        try
        {
            (UIElementAutomationPeer.FromElement(this)
                as RichTextBoxCustomAutomationPeer)?.LierBoites();
        }
        catch
        {
        }
        RefreshNeon();
        AttachBadge(GetTemplateChild("PART_FieldGrid") as Controls.Grid);
        RefreshWatermark();
        RefreshCounts();
        RefreshZoom();
        RefreshModeAffichage();
        BrancherBarreOutils();
        RefreshStatusBar();
    }

    // Bascule de popup différée hors passage de layout
    // (gel L5F-04) : ouvrir/fermer une Popup crée/détruit un
    // HWND et envoie des messages synchrones ; déclenché
    // pendant un layout (DisableProcessing), chaque message
    // livré lève « Dispatcher processing has been
    // suspended ». Différé à priorité Input, l'état est relu
    // à l'exécution (sémantique de bascule préservée).
    private void DiffererBasculePopup(Action bascule)
    {
        Dispatcher.BeginInvoke(DispatcherPriority.Input, bascule);
    }

    private void HamburgerBtn_Click(object sender, RoutedEventArgs e)
    {
        DiffererBasculePopup(() =>
        {
            if (_overflowPopup != null)
            {
                _overflowPopup.IsOpen = !_overflowPopup.IsOpen;
            }
        });
    }

    /// <summary>
    /// Largeur désirée : si le conteneur ne donne pas de largeur
    /// (Canvas, colonne Auto, StackPanel...), la largeur désirée
    /// serait celle du texte et le champ grandirait à chaque lettre
    /// tapée. On plafonne à MinWidth (300 par défaut) : le champ
    /// garde sa taille et le texte défile dedans, comme un
    /// RichTextBox classique dans une grille.
    /// </summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        Size size = base.MeasureOverride(availableSize);

        if (double.IsInfinity(availableSize.Width))
        {
            // MinWidth NaN : traité comme 0, jamais propagé en largeur
            // désirée NaN ; fini énorme plafonné à
            // TailleLayoutMax (F07).
            size.Width = BornesSecurite.TailleLayout(MinWidth, 0.0);
        }
        if (double.IsNaN(size.Width))
            size.Width = BornesSecurite.TailleLayout(MinWidth, 0.0);
        return size;
    }


    #endregion

    #region Collage sécurisé (v59, Lot 2E)

    // -----------------------------------------------------------------
    // Politique de collage / dépôt (sécurité, v59 Lot 2E).
    //
    // Le RichTextBox de base accepte les formats presse-papiers Xaml
    // et XamlPackage : son TextEditor charge le fragment avec le
    // lecteur XAML de WPF, qui instancie les types nommés dans le
    // markup (éléments d'interface, ObjectDataProvider -> invocation
    // de méthode ; chemins presse-papiers et annulation visés par
    // CVE-2026-50646 sur les runtimes non corrigés). Une librairie
    // publique ne contrôle pas le runtime de ses consommateurs :
    // AllowXamlPaste vaut faux par défaut et les formats XAML sont
    // retirés avant tout collage ou dépôt. Le chemin Annuler est
    // fermé par construction : aucun XAML n'entre dans le document,
    // donc aucune unité d'annulation ne peut le re-désérialiser.
    //
    // Le dépôt passe par le même point d'entrée : le TextEditor
    // appelle _DoPaste(isDragDrop: true) au Drop, qui lève
    // DataObject.Pasting comme un collage clavier. Un seul handler
    // (InnerBox_Pasting) assainit donc les deux chemins, avec la
    // sémantique de déplacement et les unités d'annulation du
    // TextEditor. PreviewDragOver/PreviewDrop ne servent qu'à
    // refuser tôt (curseur honnête) et à protéger la sélection
    // source d'un déplacement interne refusé : le TextEditor
    // efface la source avant _DoPaste, donc un refus décidé
    // seulement au Pasting perdrait le texte déplacé.
    //
    // Plafonds par format source, appliqués aussi quand
    // AllowXamlPaste est vrai :
    // - texte : 10 000 000 caractères (~20 Mo en UTF-16, environ
    //   2 000 pages) — borne l'insertion et l'historique Undo ;
    // - RTF : 20 000 000 caractères source (le balisage RTF gonfle
    //   le texte de 2 à 5 fois) — borne le travail du parseur ;
    //   au-delà, repli sur le texte brut s'il est présent ;
    // - image : 16 000 000 pixels (4 000 x 4 000, ~64 Mo décodés
    //   en BGRA) — au-delà, l'image est refusée, le texte reste ;
    // - XAML (seulement si AllowXamlPaste) : 20 000 000
    //   caractères/octets — borne le lecteur XAML même en mode
    //   relâché.
    // Une taille inconnue (lecture impossible) vaut refus du
    // format (échec fermé), jamais acceptation aveugle. La frappe
    // au clavier n'est pas plafonnée (pas de MaxLength : la parité
    // API du Lot 2E n'ajoute que AllowXamlPaste) ; seuls le
    // collage et le dépôt, entrées non fiables, sont bornés.
    // -----------------------------------------------------------------

    /// <summary>Action décidée par PastePolicy pour un collage ou un dépôt.</summary>
    internal enum PasteAction
    {
        /// <summary>Coller l'objet d'origine tel quel (comportement de base).</summary>
        PasteAsIs,

        /// <summary>Coller un objet reconstruit ne contenant que les formats retenus.</summary>
        PasteSanitized,

        /// <summary>Refuser le collage (CancelCommand) : rien de sûr ne reste.</summary>
        Reject
    }

    /// <summary>
    /// Entrée pure de la politique de collage : formats présents et
    /// tailles estimées (-1 = taille inconnue). Aucun type WPF :
    /// la politique se teste en console (TestsPastePolicy).
    /// </summary>
    internal readonly struct PasteInput
    {
        public PasteInput(
            bool hasUnicodeText, long unicodeTextChars,
            bool hasText, long textChars,
            bool hasRtf, long rtfChars,
            bool hasBitmap, long bitmapPixels,
            bool hasXaml, long xamlChars,
            bool hasXamlPackage, long xamlPackageBytes,
            bool hasOtherFormats)
        {
            HasUnicodeText = hasUnicodeText;
            UnicodeTextChars = unicodeTextChars;
            HasText = hasText;
            TextChars = textChars;
            HasRtf = hasRtf;
            RtfChars = rtfChars;
            HasBitmap = hasBitmap;
            BitmapPixels = bitmapPixels;
            HasXaml = hasXaml;
            XamlChars = xamlChars;
            HasXamlPackage = hasXamlPackage;
            XamlPackageBytes = xamlPackageBytes;
            HasOtherFormats = hasOtherFormats;
        }

        public bool HasUnicodeText { get; }
        public long UnicodeTextChars { get; }
        public bool HasText { get; }
        public long TextChars { get; }
        public bool HasRtf { get; }
        public long RtfChars { get; }
        public bool HasBitmap { get; }
        public long BitmapPixels { get; }
        public bool HasXaml { get; }
        public long XamlChars { get; }
        public bool HasXamlPackage { get; }
        public long XamlPackageBytes { get; }

        /// <summary>Formats présents hors de l'ensemble connu (HTML, FileDrop, formats applicatifs...).</summary>
        public bool HasOtherFormats { get; }
    }

    /// <summary>Décision pure : action, formats retenus et raisons de refus.</summary>
    internal readonly struct PasteDecision
    {
        public PasteDecision(
            PasteAction action,
            bool keepUnicodeText, bool keepText, bool keepRtf,
            bool keepBitmap, bool keepXaml, bool keepXamlPackage,
            bool xamlRefused, bool textRefusedTooLarge,
            bool rtfRefusedTooLarge, bool bitmapRefused)
        {
            Action = action;
            KeepUnicodeText = keepUnicodeText;
            KeepText = keepText;
            KeepRtf = keepRtf;
            KeepBitmap = keepBitmap;
            KeepXaml = keepXaml;
            KeepXamlPackage = keepXamlPackage;
            XamlRefused = xamlRefused;
            TextRefusedTooLarge = textRefusedTooLarge;
            RtfRefusedTooLarge = rtfRefusedTooLarge;
            BitmapRefused = bitmapRefused;
        }

        public PasteAction Action { get; }
        public bool KeepUnicodeText { get; }
        public bool KeepText { get; }
        public bool KeepRtf { get; }
        public bool KeepBitmap { get; }
        public bool KeepXaml { get; }
        public bool KeepXamlPackage { get; }

        /// <summary>Un format XAML présent n'est pas retenu (interdit ou trop gros).</summary>
        public bool XamlRefused { get; }

        /// <summary>Texte présent mais au-delà du plafond (ou taille inconnue).</summary>
        public bool TextRefusedTooLarge { get; }

        /// <summary>RTF présent mais au-delà du plafond (ou taille inconnue).</summary>
        public bool RtfRefusedTooLarge { get; }

        /// <summary>Image présente mais au-delà du plafond ou de taille inconnue.</summary>
        public bool BitmapRefused { get; }
    }

    /// <summary>
    /// Politique pure de collage/dépôt : décide quels formats
    /// survivent. Sans AllowXamlPaste, Xaml/XamlPackage ne sont
    /// jamais retenus et tout format inconnu force une
    /// reconstruction (l'objet assaini ne contient que des formats
    /// explicitement copiés : aucun alias XAML ne peut passer).
    /// Avec AllowXamlPaste, le comportement de base revient, mais
    /// les plafonds de taille restent appliqués.
    /// </summary>
    internal static class PastePolicy
    {
        internal const int MaxTextChars = 10_000_000;
        internal const int MaxRtfChars = 20_000_000;

        // Profondeur maximale de groupes RTF « {…{…}…} »
        // (audit entrées hostiles 2027-01-01, F02) : sans
        // borne, un RTF de 20 M d'accolades ouvrantes empilait
        // 20 M d'objets groupe (plus d'1 Go d'allocations) au
        // collage par défaut, avant le parseur WPF. Au-delà de
        // 512 — très au-delà du RTF réel de Word — le RTF est
        // refusé (repli texte, échec fermé comme les autres
        // gardes). Même borne dans l'estimateur de texte.
        internal const int MaxProfondeurGroupesRtf = 512;

        /// <summary>
        /// Plafond de texte d'instance borné (MaxPasteTextChars,
        /// SEC-40 2026-12-06) : coercé dans [0, MaxTextChars].
        /// Le plafond de sécurité de la librairie ne se relève
        /// pas ; un hôte peut seulement resserrer. Fonction
        /// pure, testée en console.
        /// </summary>
        internal static int PlafondTexteBorne(int valeur)
            => valeur < 0 ? 0 : valeur > MaxTextChars ? MaxTextChars : valeur;
        internal const long MaxImagePixels = 16_000_000;
        internal const int MaxXamlChars = 20_000_000;

        // XamlPackage décompressé (audit B) : le plafond de
        // 20 000 000 borne le paquet compressé, pas son contenu
        // décompressé (zip bomb OPC). Total décompressé borné à
        // ~96 Mo : une image BMP de 16 000 000 pixels fait
        // ~64 Mo, plus le XAML (20 Mo) et les parties annexes.
        internal const long MaxXamlPackageDecompressedBytes = 96_000_000;

        // Taille d'affichage maximale d'une image collée, en DIP
        // (audit B) : le plafond de pixels ne borne pas la taille
        // d'affichage (DPI mensonger d'un DIB, \picwgoal RTF
        // géant) et une image de millions de DIP gèle la mise
        // en page. 4 000 DIP reste très au-delà d'une page.
        internal const int MaxImageDip = 4000;

        internal static PasteDecision Decide(PasteInput input, bool allowXamlPaste)
        {
            // Texte : chaque format texte est jugé sur sa propre
            // taille (audit B, 2026-12-05). UnicodeText et Text
            // peuvent diverger (objet hostile, conversion OLE
            // partielle) : juger les deux sur la seule taille
            // Unicode retenait un Text géant derrière un Unicode
            // petit, et refusait un Text petit derrière un Unicode
            // géant ou illisible. PreferredFormat garde la
            // priorité Unicode du TextEditor.
            bool keepUnicode = input.HasUnicodeText
                && input.UnicodeTextChars >= 0
                && input.UnicodeTextChars <= MaxTextChars;
            bool keepText = input.HasText
                && input.TextChars >= 0
                && input.TextChars <= MaxTextChars;
            bool textRefused = (input.HasUnicodeText && !keepUnicode)
                || (input.HasText && !keepText);

            bool rtfRefused = input.HasRtf
                && (input.RtfChars < 0 || input.RtfChars > MaxRtfChars);
            bool keepRtf = input.HasRtf && !rtfRefused;

            bool bitmapRefused = input.HasBitmap
                && (input.BitmapPixels < 0 || input.BitmapPixels > MaxImagePixels);
            bool keepBitmap = input.HasBitmap && !bitmapRefused;

            bool keepXaml = allowXamlPaste && input.HasXaml
                && input.XamlChars >= 0 && input.XamlChars <= MaxXamlChars;
            bool keepXamlPackage = allowXamlPaste && input.HasXamlPackage
                && input.XamlPackageBytes >= 0
                && input.XamlPackageBytes <= MaxXamlChars;
            bool xamlRefused = (input.HasXaml && !keepXaml)
                || (input.HasXamlPackage && !keepXamlPackage);

            bool anyKept = keepUnicode || keepText || keepRtf
                || keepBitmap || keepXaml || keepXamlPackage;
            if (!anyKept)
            {
                return new PasteDecision(
                    PasteAction.Reject,
                    false, false, false, false, false, false,
                    xamlRefused, textRefused, rtfRefused, bitmapRefused);
            }

            // Reconstruction dès qu'un format présent est écarté.
            // Sans AllowXamlPaste, un format inconnu force aussi la
            // reconstruction : l'objet d'origine ne passe jamais
            // tel quel avec un format non examiné. Avec
            // AllowXamlPaste et aucun dépassement, l'objet passe
            // tel quel (comportement de base restauré).
            bool dropped = textRefused || rtfRefused || bitmapRefused
                || xamlRefused
                || (input.HasOtherFormats && !allowXamlPaste);
            return new PasteDecision(
                dropped ? PasteAction.PasteSanitized : PasteAction.PasteAsIs,
                keepUnicode, keepText, keepRtf,
                keepBitmap, keepXaml, keepXamlPackage,
                xamlRefused, textRefused, rtfRefused, bitmapRefused);
        }

        /// <summary>
        /// Vrai si déléguer le collage au TextEditor peut
        /// ressusciter un format refusé (audit B, 2026-12-05) :
        /// PasteContentData de WPF, quand le format appliqué
        /// échoue, revient à l'objet SOURCE
        /// (dataObjectToApply = dataObject) et essaie les formats
        /// suivants dans l'ordre XamlPackage, Xaml, RTF,
        /// UnicodeText, Text. Un format présent mais non retenu
        /// situé après le format préféré dans cette chaîne peut
        /// donc passer sans plafond (RTF malformé + texte géant :
        /// le repli colle le texte géant). L'appelant insère
        /// alors lui-même depuis la charge assainie
        /// (Selection.Load), sans jamais passer l'objet source
        /// au TextEditor.
        /// </summary>
        internal static bool RepliRisque(PasteInput input, PasteDecision decision)
        {
            bool texteRefuse = (input.HasUnicodeText && !decision.KeepUnicodeText)
                || (input.HasText && !decision.KeepText);
            bool rtfRefuse = input.HasRtf && !decision.KeepRtf;
            bool xamlRefuse = input.HasXaml && !decision.KeepXaml;
            string prefere = PreferredFormat(decision);
            if (prefere == "XamlPackage") return xamlRefuse || rtfRefuse || texteRefuse;
            if (prefere == "Xaml") return rtfRefuse || texteRefuse;
            if (prefere == "Rich Text Format") return texteRefuse;
            return false;
        }

        /// <summary>
        /// Raison publique d'une décision Reject (événement
        /// PasteRefused, nouveau v59) : le premier format refusé
        /// qui explique le rejet, dans l'ordre texte, RTF, image,
        /// XAML. Une taille connue au-delà du plafond donne
        /// GlobalLimit ; une taille inconnue (-1 : illisible,
        /// dangereux, écarté avant lecture complète) donne
        /// FormatRefused. Sans AllowXamlPaste, le XAML bloqué par
        /// politique donne FormatRefused sans plafond chiffré
        /// (capacity = -1). Fonction pure, testée en console.
        /// </summary>
        internal static PasteRefusedReason RaisonRefus(
            PasteInput input, PasteDecision decision, bool allowXamlPaste,
            out long attemptedLength, out long capacity)
        {
            if (decision.TextRefusedTooLarge)
            {
                long texteMax = Math.Max(
                    input.HasUnicodeText ? input.UnicodeTextChars : -1,
                    input.HasText ? input.TextChars : -1);
                attemptedLength = texteMax;
                capacity = MaxTextChars;
                return texteMax > MaxTextChars
                    ? PasteRefusedReason.GlobalLimit
                    : PasteRefusedReason.FormatRefused;
            }
            if (decision.RtfRefusedTooLarge)
            {
                attemptedLength = input.RtfChars;
                capacity = MaxRtfChars;
                return input.RtfChars > MaxRtfChars
                    ? PasteRefusedReason.GlobalLimit
                    : PasteRefusedReason.FormatRefused;
            }
            if (decision.BitmapRefused)
            {
                attemptedLength = input.BitmapPixels;
                capacity = MaxImagePixels;
                return input.BitmapPixels > MaxImagePixels
                    ? PasteRefusedReason.GlobalLimit
                    : PasteRefusedReason.FormatRefused;
            }
            if (decision.XamlRefused)
            {
                long xamlMax = Math.Max(
                    input.HasXaml ? input.XamlChars : -1,
                    input.HasXamlPackage ? input.XamlPackageBytes : -1);
                attemptedLength = xamlMax;
                if (allowXamlPaste && xamlMax > MaxXamlChars)
                {
                    capacity = MaxXamlChars;
                    return PasteRefusedReason.GlobalLimit;
                }
                capacity = allowXamlPaste ? MaxXamlChars : -1;
                return PasteRefusedReason.FormatRefused;
            }
            attemptedLength = -1;
            capacity = -1;
            return PasteRefusedReason.FormatRefused;
        }

        /// <summary>
        /// Vrai si le RTF contient un champ INCLUDEPICTURE
        /// (audit B) : le convertisseur RTF de WPF remplace
        /// alors l'UriSource de l'image par l'URI http du champ
        /// (RtfToXamlReader.GetIncludePictureUri) et le
        /// BitmapImage OnLoad télécharge l'image distante dès
        /// le collage (requête réseau vers le serveur de
        /// l'émetteur, sans clic). Le RTF concerné est refusé,
        /// avec repli sur le texte brut. La recherche se fait
        /// sur le RTF normalisé (échappements \'xx et \uN
        /// décodés, mots de contrôle et accolades retirés) :
        /// le convertisseur concatène les nœuds texte décodés,
        /// un scan du texte brut serait contournable.
        /// </summary>
        internal static bool RtfContientIncludePicture(string rtf)
        {
            string normalise = NormaliserRtfPourRecherche(rtf);
            return Compat.Contient(normalise, "INCLUDEPICTURE", StringComparison.Ordinal);
        }

        private static string NormaliserRtfPourRecherche(string rtf)
        {
            var sb = new System.Text.StringBuilder(rtf.Length);
            int sautUnicode = 1;
            int i = 0;
            while (i < rtf.Length)
            {
                char c = rtf[i];
                if (c == '{' || c == '}')
                {
                    i++;
                    continue;
                }
                if (c != '\\')
                {
                    sb.Append(c);
                    i++;
                    continue;
                }
                if (i + 1 >= rtf.Length) break;
                char suivant = rtf[i + 1];
                if (suivant == '\'' && i + 3 < rtf.Length
                    && EstHex(rtf[i + 2]) && EstHex(rtf[i + 3]))
                {
                    sb.Append((char)(ValeurHex(rtf[i + 2]) * 16 + ValeurHex(rtf[i + 3])));
                    i += 4;
                    continue;
                }
                if (suivant == '\\' || suivant == '{' || suivant == '}')
                {
                    sb.Append(suivant);
                    i += 2;
                    continue;
                }
                if (!EstLettre(suivant))
                {
                    i += 2;
                    continue;
                }
                int debutMot = i + 1;
                int j = debutMot;
                while (j < rtf.Length && EstLettre(rtf[j])) j++;
                string mot = rtf.Substring(debutMot, j - debutMot);
                int k = j;
                bool negatif = false;
                if (k < rtf.Length && rtf[k] == '-')
                {
                    negatif = true;
                    k++;
                }
                long parametre = 0;
                bool aParametre = false;
                while (k < rtf.Length && rtf[k] >= '0' && rtf[k] <= '9')
                {
                    parametre = parametre * 10 + (rtf[k] - '0');
                    if (parametre > 1_000_000) parametre = 1_000_001;
                    aParametre = true;
                    k++;
                }
                if (k < rtf.Length && rtf[k] == ' ') k++;
                if (mot == "uc" && aParametre)
                {
                    sautUnicode = (int)Math.Min(parametre, 10);
                }
                else if (mot == "u" && aParametre)
                {
                    long code = negatif ? parametre + 65536 : parametre;
                    sb.Append((char)(code & 0xFFFF));
                    int sauts = sautUnicode;
                    while (sauts > 0 && k < rtf.Length)
                    {
                        if (rtf[k] == '\\' && k + 3 < rtf.Length
                            && rtf[k + 1] == '\'' && EstHex(rtf[k + 2]) && EstHex(rtf[k + 3]))
                        {
                            k += 4;
                            sauts--;
                        }
                        else if (rtf[k] != '\\' && rtf[k] != '{' && rtf[k] != '}')
                        {
                            k++;
                            sauts--;
                        }
                        else
                        {
                            break;
                        }
                    }
                }
                i = k;
            }
            return sb.ToString();
        }

        private static bool EstLettre(char c)
            => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');

        private static bool EstHex(char c)
            => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');

        private static int ValeurHex(char c)
            => c <= '9' ? c - '0' : (c <= 'F' ? c - 'A' + 10 : c - 'a' + 10);

        /// <summary>
        /// Vrai si toutes les images \pict du RTF respectent le
        /// plafond de pixels, cumulées (audit B) : le plafond
        /// Bitmap ne couvrait pas les images RTF, décodées par
        /// WIC/GDI+ dès le collage (PNG/JPEG compressés à
        /// dimensions géantes, WMF rendu par GDI+). Les
        /// dimensions sont lues dans les en-têtes (PNG IHDR,
        /// JPEG SOF, WMF placeable, DIB, EMF) avant tout
        /// décodage ; un \pict sans format explicite vaut
        /// métafichier par défaut RTF. Un
        /// en-tête illisible, un WMF non placeable (dimensions
        /// non bornables sans le rendre) ou un cumul au-delà
        /// du plafond refusent le RTF (repli texte). Les
        /// images \shppict, filtrées par le convertisseur de
        /// WPF (picture redondante de Word), ne comptent pas.
        /// </summary>
        internal static bool RtfImagesDansPlafond(string rtf)
        {
            long totalPixels = 0;
            // Pile de groupes : [0] = groupe racine implicite.
            // F02 : profondeur bornée (MaxProfondeurGroupesRtf,
            // dépassement = RTF refusé) et groupes recyclés —
            // des millions de groupes peu profonds en séquence
            // réutilisent les mêmes objets au lieu d'allouer un
            // groupe (et sa liste d'octets) par accolade.
            var pile = new System.Collections.Generic.List<GroupeRtf> { new GroupeRtf() };
            var libres = new System.Collections.Generic.List<GroupeRtf>();
            int i = 0;
            while (i < rtf.Length)
            {
                char c = rtf[i];
                GroupeRtf courant = pile[pile.Count - 1];
                if (c == '{')
                {
                    if (pile.Count > MaxProfondeurGroupesRtf) return false;
                    GroupeRtf groupe;
                    if (libres.Count > 0)
                    {
                        groupe = libres[libres.Count - 1];
                        libres.RemoveAt(libres.Count - 1);
                    }
                    else groupe = new GroupeRtf();
                    pile.Add(groupe);
                    i++;
                    continue;
                }
                if (c == '}')
                {
                    if (pile.Count > 1)
                    {
                        if (!EvaluerPict(courant, ref totalPixels)) return false;
                        pile.RemoveAt(pile.Count - 1);
                        courant.Reinitialiser();
                        if (libres.Count < MaxProfondeurGroupesRtf)
                            libres.Add(courant);
                    }
                    i++;
                    continue;
                }
                if (c == '\\')
                {
                    if (!LireMotControle(rtf, ref i, out string mot, out long parametre, out bool aParametre))
                        continue;
                    if (mot == "shppict") courant.ShpPict = true;
                    else if (mot == "shpinst") courant.ShpInst = true;
                    else if (mot == "pict")
                    {
                        GroupeRtf parent = pile.Count > 1 ? pile[pile.Count - 2] : courant;
                        courant.Pict = true;
                        courant.PictFiltre = parent.ShpPict || parent.ShpInst;
                    }
                    else if (courant.Pict && !courant.PictFiltre)
                    {
                        if (mot == "pngblip") courant.Format = 1;
                        else if (mot == "jpegblip") courant.Format = 2;
                        else if (mot == "wmetafile") courant.Format = 3;
                        else if (mot == "dibitmap" || mot == "wbitmap") courant.Format = 4;
                        else if (mot == "emfblip") courant.Format = 5;
                        else if (mot == "bin" && aParametre)
                        {
                            long restant = parametre;
                            while (restant > 0 && i < rtf.Length)
                            {
                                AjouterOctetImage(courant, (byte)rtf[i]);
                                i++;
                                restant--;
                            }
                        }
                    }
                    continue;
                }
                if (courant.Pict && !courant.PictFiltre && EstHex(c))
                {
                    if (courant.Nibble < 0)
                    {
                        courant.Nibble = ValeurHex(c);
                    }
                    else
                    {
                        AjouterOctetImage(courant, (byte)(courant.Nibble * 16 + ValeurHex(c)));
                        courant.Nibble = -1;
                    }
                }
                i++;
            }
            foreach (GroupeRtf groupe in pile)
            {
                if (!EvaluerPict(groupe, ref totalPixels)) return false;
            }
            return true;
        }

        private sealed class GroupeRtf
        {
            public bool ShpPict;
            public bool ShpInst;
            public bool Pict;
            public bool PictFiltre;
            public int Format; // 0 inconnu, 1 PNG, 2 JPEG, 3 WMF
            public int Nibble = -1;
            public bool Tronque;
            // F02 : allocation paresseuse — la liste d'octets ne
            // naît qu'au premier octet d'image ; un groupe sans
            // \pict (l'immense majorité, et l'attaque par
            // accolades) n'alloue aucune liste.
            public System.Collections.Generic.List<byte>? Octets;

            public void Reinitialiser()
            {
                ShpPict = false;
                ShpInst = false;
                Pict = false;
                PictFiltre = false;
                Format = 0;
                Nibble = -1;
                Tronque = false;
                if (Octets != null)
                {
                    // Une grosse capacité d'image ne reste pas
                    // retenue dans le groupe recyclé.
                    if (Octets.Capacity > 65_536) Octets = null;
                    else Octets.Clear();
                }
            }
        }

        private static void AjouterOctetImage(GroupeRtf groupe, byte octet)
        {
            // Les en-têtes PNG/JPEG/WMF vivent au début ; 4 Mo
            // suffisent largement (un SOF JPEG après segments
            // APP géants reste borné par la taille des segments).
            groupe.Octets ??= new System.Collections.Generic.List<byte>();
            if (groupe.Octets.Count < 4_000_000) groupe.Octets.Add(octet);
            else groupe.Tronque = true;
        }

        private static readonly System.Collections.Generic.List<byte> OctetsVides = new();

        private static bool EvaluerPict(GroupeRtf groupe, ref long totalPixels)
        {
            if (!groupe.Pict || groupe.PictFiltre) return true;
            // Échec fermé (décision D2, 2026-12-05) : un \pict
            // sans format explicite vaut métafichier par défaut
            // RTF et passe par l'en-tête placeable ; aucun
            // format ne contourne le plafond pixels.
            long pixels;
            var octets = groupe.Octets ?? OctetsVides;
            if (groupe.Format == 1) pixels = PixelsPng(octets);
            else if (groupe.Format == 2) pixels = PixelsJpeg(octets);
            else if (groupe.Format == 4) pixels = PixelsDib(octets);
            else if (groupe.Format == 5) pixels = PixelsEmf(octets);
            else pixels = PixelsWmf(octets);
            if (pixels < 0) return false;
            totalPixels += pixels;
            return totalPixels <= MaxImagePixels;
        }

        private static long PixelsDib(System.Collections.Generic.List<byte> o)
        {
            // BITMAPINFOHEADER (>= 40 octets) : largeur int32
            // à 4, hauteur int32 à 8 (négative = top-down).
            // BITMAPCOREHEADER (12 octets) : int16 à 4 et 6.
            if (o.Count < 12) return -1;
            long tailleEntete = (long)o[0] | ((long)o[1] << 8) | ((long)o[2] << 16) | ((long)o[3] << 24);
            long largeur, hauteur;
            if (tailleEntete == 12)
            {
                largeur = o[4] | (o[5] << 8);
                hauteur = o[6] | (o[7] << 8);
            }
            else if (tailleEntete >= 40)
            {
                largeur = (int)((long)o[4] | ((long)o[5] << 8) | ((long)o[6] << 16) | ((long)o[7] << 24));
                hauteur = (int)((long)o[8] | ((long)o[9] << 8) | ((long)o[10] << 16) | ((long)o[11] << 24));
                if (largeur < 0) largeur = -largeur;
                if (hauteur < 0) hauteur = -hauteur;
            }
            else return -1;
            if (largeur <= 0 || hauteur <= 0) return -1;
            return largeur * hauteur;
        }

        private static long PixelsEmf(System.Collections.Generic.List<byte> o)
        {
            // En-tête EMF (88 octets) : iType = 1 à 0,
            // rclBounds (unités device) à 8, rclFrame
            // (0,01 mm) à 24. Les pixels de rendu viennent de
            // rclFrame ; repli sur rclBounds si le cadre est
            // dégénéré. En-tête illisible : refus.
            if (o.Count < 40) return -1;
            long type = (long)o[0] | ((long)o[1] << 8) | ((long)o[2] << 16) | ((long)o[3] << 24);
            if (type != 1) return -1;
            long LireI32(int pos) =>
                (int)((long)o[pos] | ((long)o[pos + 1] << 8) | ((long)o[pos + 2] << 16) | ((long)o[pos + 3] << 24));
            double largeurDip = (LireI32(32) - LireI32(24)) / 100.0 * 96.0 / 25.4;
            double hauteurDip = (LireI32(36) - LireI32(28)) / 100.0 * 96.0 / 25.4;
            if (largeurDip <= 0 || hauteurDip <= 0)
            {
                largeurDip = LireI32(16) - LireI32(8) + 1;
                hauteurDip = LireI32(20) - LireI32(12) + 1;
            }
            if (largeurDip <= 0 || hauteurDip <= 0) return -1;
            return (long)Math.Ceiling(largeurDip) * (long)Math.Ceiling(hauteurDip);
        }

        private static long PixelsPng(System.Collections.Generic.List<byte> o)
        {
            if (o.Count < 24) return -1;
            if (o[0] != 0x89 || o[1] != 0x50 || o[2] != 0x4E || o[3] != 0x47
                || o[4] != 0x0D || o[5] != 0x0A || o[6] != 0x1A || o[7] != 0x0A)
                return -1;
            if (o[12] != (byte)'I' || o[13] != (byte)'H' || o[14] != (byte)'D' || o[15] != (byte)'R')
                return -1;
            long largeur = ((long)o[16] << 24) | ((long)o[17] << 16) | ((long)o[18] << 8) | o[19];
            long hauteur = ((long)o[20] << 24) | ((long)o[21] << 16) | ((long)o[22] << 8) | o[23];
            if (largeur <= 0 || hauteur <= 0) return -1;
            return largeur * hauteur;
        }

        private static long PixelsJpeg(System.Collections.Generic.List<byte> o)
        {
            if (o.Count < 4 || o[0] != 0xFF || o[1] != 0xD8) return -1;
            int pos = 2;
            while (pos + 3 < o.Count)
            {
                if (o[pos] != 0xFF) return -1;
                int marqueurPos = pos + 1;
                while (marqueurPos < o.Count && o[marqueurPos] == 0xFF) marqueurPos++;
                if (marqueurPos >= o.Count) return -1;
                byte marqueur = o[marqueurPos];
                if (marqueur == 0xD9 || marqueur == 0xDA) return -1;
                if (marqueur >= 0xD0 && marqueur <= 0xD8)
                {
                    pos = marqueurPos + 1;
                    continue;
                }
                if (marqueurPos + 2 >= o.Count) return -1;
                int longueur = (o[marqueurPos + 1] << 8) | o[marqueurPos + 2];
                if (longueur < 2) return -1;
                bool sof = marqueur == 0xC0 || marqueur == 0xC1 || marqueur == 0xC2
                    || marqueur == 0xC3 || marqueur == 0xC5 || marqueur == 0xC6
                    || marqueur == 0xC7 || marqueur == 0xC9 || marqueur == 0xCA
                    || marqueur == 0xCB || marqueur == 0xCD || marqueur == 0xCE
                    || marqueur == 0xCF;
                if (sof)
                {
                    if (marqueurPos + 7 >= o.Count) return -1;
                    long hauteur = (o[marqueurPos + 4] << 8) | o[marqueurPos + 5];
                    long largeur = (o[marqueurPos + 6] << 8) | o[marqueurPos + 7];
                    if (largeur <= 0 || hauteur <= 0) return -1;
                    return largeur * hauteur;
                }
                pos = marqueurPos + 1 + longueur;
            }
            return -1;
        }

        private static long PixelsWmf(System.Collections.Generic.List<byte> o)
        {
            // En-tête placeable (APM) seulement : ses bornes
            // donnent la taille de rendu GDI+. Sans lui, la
            // taille ne se borne pas sans rendre le métafichier.
            if (o.Count < 22) return -1;
            if (o[0] != 0xD7 || o[1] != 0xCD || o[2] != 0xC6 || o[3] != 0x9A) return -1;
            int gauche = (short)(o[6] | (o[7] << 8));
            int haut = (short)(o[8] | (o[9] << 8));
            int droite = (short)(o[10] | (o[11] << 8));
            int bas = (short)(o[12] | (o[13] << 8));
            int pouce = o[14] | (o[15] << 8);
            if (pouce <= 0) return -1;
            double largeurDip = (droite - gauche) * 96.0 / pouce;
            double hauteurDip = (bas - haut) * 96.0 / pouce;
            if (largeurDip <= 0 || hauteurDip <= 0) return -1;
            return (long)Math.Ceiling(largeurDip) * (long)Math.Ceiling(hauteurDip);
        }

        private static bool LireMotControle(
            string rtf, ref int i, out string mot, out long parametre, out bool aParametre)
        {
            mot = string.Empty;
            parametre = 0;
            aParametre = false;
            if (i + 1 >= rtf.Length)
            {
                i = rtf.Length;
                return false;
            }
            char suivant = rtf[i + 1];
            if (suivant == '\'' )
            {
                i = Math.Min(i + 4, rtf.Length);
                return false;
            }
            if (!EstLettre(suivant))
            {
                i += 2;
                return false;
            }
            int debutMot = i + 1;
            int j = debutMot;
            while (j < rtf.Length && EstLettre(rtf[j])) j++;
            mot = rtf.Substring(debutMot, j - debutMot);
            int k = j;
            bool negatif = false;
            if (k < rtf.Length && rtf[k] == '-')
            {
                negatif = true;
                k++;
            }
            while (k < rtf.Length && rtf[k] >= '0' && rtf[k] <= '9')
            {
                parametre = parametre * 10 + (rtf[k] - '0');
                if (parametre > 1_000_000_000) parametre = 1_000_000_001;
                aParametre = true;
                k++;
            }
            if (negatif) parametre = -parametre;
            if (k < rtf.Length && rtf[k] == ' ') k++;
            i = k;
            return true;
        }

        /// <summary>
        /// Borne la taille d'affichage des images RTF
        /// (audit B) : \picwgoal/\pichgoal (twips) plafonnés à
        /// MaxImageDip (4 000 DIP = 60 000 twips) et
        /// \picscalex/\picscaley à 100. Sans cela, une image
        /// de quelques pixels affichée à des millions de DIP
        /// gèle la mise en page malgré le plafond de pixels.
        /// Les données \bin sont recopiées telles quelles
        /// (un remplacement dans les octets binaires
        /// corromprait l'image).
        /// </summary>
        internal static string ClamperDimensionsRtf(string rtf)
        {
            var sb = new System.Text.StringBuilder(rtf.Length);
            int i = 0;
            while (i < rtf.Length)
            {
                char c = rtf[i];
                if (c != '\\')
                {
                    sb.Append(c);
                    i++;
                    continue;
                }
                int debut = i;
                if (!LireMotControle(rtf, ref i, out string mot, out long parametre, out bool aParametre))
                {
                    sb.Append(rtf, debut, i - debut);
                    continue;
                }
                if (mot == "bin" && aParametre)
                {
                    sb.Append(rtf, debut, i - debut);
                    long restant = parametre;
                    while (restant > 0 && i < rtf.Length)
                    {
                        sb.Append(rtf[i]);
                        i++;
                        restant--;
                    }
                    continue;
                }
                if (aParametre && (mot == "picwgoal" || mot == "pichgoal") && parametre > MaxImageDip * 15)
                {
                    sb.Append('\\').Append(mot).Append(MaxImageDip * 15).Append(' ');
                }
                else if (aParametre && (mot == "picscalex" || mot == "picscaley") && parametre > 100)
                {
                    sb.Append('\\').Append(mot).Append(100).Append(' ');
                }
                else
                {
                    sb.Append(rtf, debut, i - debut);
                }
            }
            return sb.ToString();
        }

        /// <summary>
        /// Format à appliquer dans l'objet assaini, dans l'ordre de
        /// préférence du TextEditor de base (XamlPackage, Xaml,
        /// RTF, image, texte Unicode, texte). Les littéraux
        /// miroirent DataFormats (mêmes chaînes) pour garder la
        /// politique sans dépendance WPF.
        /// </summary>
        internal static string PreferredFormat(PasteDecision decision)
        {
            if (decision.KeepXamlPackage) return "XamlPackage";
            if (decision.KeepXaml) return "Xaml";
            if (decision.KeepRtf) return "Rich Text Format";
            if (decision.KeepBitmap) return "Bitmap";
            if (decision.KeepUnicodeText) return "UnicodeText";
            return "Text";
        }

        /// <summary>
        /// Bornes du texte qu'un RTF insérera (SEC-40,
        /// 2026-12-06 ; resserrement \par/\line et plafond
        /// d'estimation le même jour, phases A2/B). La
        /// quantité mesurée par la mesure différée est
        /// TextRange.Text.Length du document entier
        /// (LongueurTexteCible, sans le retrait du \r\n
        /// final que LireTexteDocument applique à la
        /// propriété Text) : chaque fin de paragraphe y
        /// vaut \r\n (2 caractères, modèle du splice
        /// CharsContexteAvant, prouvé TXT-08) et chaque
        /// LineBreak aussi.
        ///
        /// Borne (inférieure, le réel est toujours >=) :
        /// littéraux hors destinations non-texte, \'xx,
        /// \uN sans leurs caractères de repli, symboles
        /// \~ \_ \\ \{ \}, plus les sauts prouvés :
        /// \line = 2 (un LineBreak inline ne fusionne
        /// jamais à l'insertion) et \par = 2k-2 pour k
        /// \par hors destinations ignorées. Preuve \par :
        /// le fragment compte k+1 segments ; inséré au
        /// curseur, le premier segment fusionne avec le
        /// paragraphe du curseur et le dernier avec la
        /// suite, donc les fins de paragraphe du document
        /// augmentent d'exactement k (2k caractères), sauf
        /// au plus une fin perdue si le convertisseur
        /// abandonne le segment final vide ou si la
        /// sélection remplacée couvrait une fin de
        /// paragraphe (2k-2) ; les \par consécutifs
        /// (paragraphes vides) comptent chacun, le \par
        /// final est couvert par le -2, \pard ne compte
        /// pas (pas de saut), et les \par des destinations
        /// sautées par le convertisseur (\* et la liste
        /// EstDestinationNonTexte, héritées par les groupes
        /// imbriqués) sont exclus comme les littéraux.
        /// Un collage dont la borne dépasse le plafond est
        /// refusé AVANT insertion : insérer d'abord un
        /// document de plus de 10M de caractères gelait
        /// l'application des minutes dans le formatage
        /// natif PTS (la machinerie du curseur formate
        /// jusqu'au curseur) avant que la mesure différée
        /// puisse annuler.
        ///
        /// Plafond (supérieure, le réel est toujours ≤,
        /// producteurs énumérés) : borne + 2 (le -2 des
        /// \par) + les producteurs non comptés dans la
        /// borne à leur maximum : \- (trait d'union
        /// optionnel, 1), \tab (1), \cell/\row/\sect/
        /// \page/\column (2 chacun : séparateur et fin
        /// de paragraphe possibles), marqueurs de liste
        /// (par paragraphe \ls : numéro généré ≤ 16
        /// caractères, plus le terme quadratique des
        /// numérotations romaines N²/2000 pour N items —
        /// le M romain répété est le format le plus long)
        /// et texte \pntextb/\pntexta répété par item.
        /// Quand le plafond dépasse le plafond de texte,
        /// le réel peut le dépasser : l'appelant mesure
        /// alors le contenu dans un document détaché
        /// (aucun formatage) avant toute insertion.
        /// Sortie anticipée dès que la borne dépasse le
        /// plafond (le plafond d'estimation vaut alors la
        /// borne). Fonction pure, testée en console
        /// (bornes contre un parseur de référence).
        /// </summary>
        internal static (long Borne, long Plafond) EstimerTexteRtfBornes(
            string rtf, long plafond)
            => EstimerTexteRtfCore(rtf, plafond, false, out _, out _);

        /// <summary>
        /// Compte réel exact du texte qu'un RTF insère, par
        /// balayage pur du RTF (SEC-40 A3/D, 2026-12-08) :
        /// littéraux, \'xx (paires DBCS = 1 caractère),
        /// \uN, \tab = 1, \cell = 1, \row/\sect/\page/
        /// \column = 2, \- = 1, \par/\line comme la borne ;
        /// le texte \pntextb/\pntexta et \listtext ne sont
        /// pas du texte de document (définitions de
        /// marqueur, absents du TextRange.Text) : 0. Sert
        /// d'arbitre quand la mesure détachée par Load
        /// échoue ou sous-compte (le convertisseur RTF de
        /// WPF lève ou perd les tabulations sur ces
        /// entrées : A3 refusait en silence sans événement,
        /// D refusait à tort sur la borne). Rend aussi le
        /// texte extrait (secours d'insertion quand Load
        /// échoue mais que le réel tient dans le plafond),
        /// ou null si l'extraction dépasse plafond + 8.
        /// Fonction pure, testée en console.
        /// </summary>
        internal static long EstimerTexteRtfReel(
            string rtf, long plafond, out string? texteExtrait)
        {
            EstimerTexteRtfCore(rtf, plafond, true,
                out long reel, out texteExtrait);
            return reel;
        }

        /// <summary>
        /// Arbitrage mesure détachée / compte réel pur
        /// (SEC-40 D itération 2, journal 85) : la mesure
        /// par Load et le réel pur peuvent diverger dans
        /// les deux sens. Load sous-compte (A3 : les
        /// \tab perdus) : le réel plancherise, refus si
        /// même l'insertion minimale estimée (max - 2)
        /// dépasse le plafond. Load surcompte (D : le
        /// convertisseur matérialise le texte \pntextb
        /// « ( » — mesure 4 pour un réel pur de 3,
        /// plafond 3) : laisser le Load natif insérer
        /// 4 caractères ferait annuler le collage par la
        /// mesure différée (journal 85 : refus 1, texte
        /// vide, alors que le réel tient) — le texte
        /// pur extrait, borné au plafond, est inséré en
        /// secours à la place du Load. La garde sur la
        /// longueur extraite bloque le secours quand
        /// l'extraction dépasse le plafond (B : extrait
        /// 100 002 pour un plafond de 100 000 — le natif
        /// passe et la mesure différée tranche, A2/B
        /// inchangés). Fonction pure, testée en console.
        /// </summary>
        internal enum ArbitrageRtf { Natif, Secours, Refuser }

        internal static ArbitrageRtf ArbitrerMesureRtf(
            long mesure, long reel, long extraitLongueur, long plafond)
        {
            bool secoursUtilisable = reel <= plafond
                && extraitLongueur >= 0 && extraitLongueur <= plafond;
            if (mesure > plafond && secoursUtilisable)
                return ArbitrageRtf.Secours;
            long effectif = Math.Max(mesure, reel);
            if (effectif - 2 > plafond)
                return ArbitrageRtf.Refuser;
            return ArbitrageRtf.Natif;
        }

        // Décode un octet \'xx selon la page de code du RTF
        // (\ansicpg, défaut 1252). Repli identité Latin1 si
        // la page est inconnue du runtime (le fournisseur
        // de pages de code peut être absent hors WPF) : le
        // compte réel ne dépend pas du décodage, seul le
        // texte de secours peut différer — borné par le
        // plafond avant insertion.
        private static string DecoderOctetRtf(int page, byte octet)
        {
            try
            {
                return System.Text.Encoding.GetEncoding(page)
                    .GetString(new[] { octet });
            }
            catch (Exception)
            {
                return ((char)octet).ToString();
            }
        }

        private static string DecoderPaireRtf(int page, byte haut, byte bas)
        {
            try
            {
                return System.Text.Encoding.GetEncoding(page)
                    .GetString(new[] { haut, bas });
            }
            catch (Exception)
            {
                return ((char)haut).ToString() + (char)bas;
            }
        }

        private static (long Borne, long Plafond) EstimerTexteRtfCore(
            string rtf, long plafond, bool complet,
            out long reel, out string? texteExtrait)
        {
            reel = 0;
            texteExtrait = null;
            long compte = 0;
            long nbPar = 0;
            long nbLine = 0;
            long residus = 0;
            long nbLs = 0;
            long pnTexteChars = 0;
            // Compte réel (SEC-40 A3/D) : composantes que la
            // borne laisse aux résidus ou surcompte.
            long nbTab = 0;
            long nbCell = 0;
            long nbSauts = 0;
            long nbSoft = 0;
            long nbDbcsTrails = 0;
            int pageCode = 1252;
            bool pageDbcs = false;
            bool dbcsAttente = false;
            byte dbcsHaut = 0;
            System.Text.StringBuilder? extrait = complet
                ? new System.Text.StringBuilder() : null;
            bool extraitDepasse = false;
            long plafondExtrait = plafond + 8;
            void AjouterExtrait(string morceau)
            {
                if (extrait == null || extraitDepasse) return;
                if (extrait.Length + morceau.Length > plafondExtrait)
                {
                    extraitDepasse = true;
                    return;
                }
                extrait.Append(morceau);
            }
            long BorneCourante() => compte + 2 * nbLine
                + (nbPar <= 1 ? 0 : 2 * nbPar - 2);
            var pile = new System.Collections.Generic.List<GroupeEstimation>
            {
                new GroupeEstimation()
            };
            int i = 0;
            while (i < rtf.Length)
            {
                char c = rtf[i];
                GroupeEstimation courant = pile[pile.Count - 1];
                if (c == '{')
                {
                    // F02 : même borne de profondeur que
                    // RtfImagesDansPlafond — au-delà, estimation
                    // « au-delà du plafond » (l'appelant refuse
                    // ou arbitre, jamais une pile géante). Le
                    // chemin de collage a déjà refusé ce RTF
                    // en amont ; défense en profondeur.
                    if (pile.Count > MaxProfondeurGroupesRtf)
                    {
                        reel = plafond + 1;
                        texteExtrait = null;
                        return (plafond + 1, plafond + 1);
                    }
                    pile.Add(new GroupeEstimation
                    {
                        Ignore = courant.Ignore,
                        Uc = courant.Uc,
                        PnTexte = courant.PnTexte,
                        ListeTexte = courant.ListeTexte
                    });
                    i++;
                    continue;
                }
                if (c == '}')
                {
                    if (pile.Count > 1) pile.RemoveAt(pile.Count - 1);
                    i++;
                    continue;
                }
                if (c == '\\')
                {
                    if (i + 3 < rtf.Length && rtf[i + 1] == '\''
                        && EstHex(rtf[i + 2]) && EstHex(rtf[i + 3]))
                    {
                        if (!courant.Ignore)
                        {
                            if (courant.ListeTexte) residus++;
                            else
                            {
                                compte++;
                                if (courant.PnTexte) pnTexteChars++;
                                byte octet = (byte)(ValeurHex(rtf[i + 2]) * 16
                                    + ValeurHex(rtf[i + 3]));
                                if (pageDbcs && dbcsAttente)
                                {
                                    nbDbcsTrails++;
                                    dbcsAttente = false;
                                    if (!courant.PnTexte)
                                        AjouterExtrait(DecoderPaireRtf(
                                            pageCode, dbcsHaut, octet));
                                }
                                else if (pageDbcs
                                    && octet >= 0x81 && octet <= 0xFE)
                                {
                                    dbcsAttente = true;
                                    dbcsHaut = octet;
                                }
                                else if (!courant.PnTexte)
                                {
                                    AjouterExtrait(DecoderOctetRtf(
                                        pageCode, octet));
                                }
                                long b = BorneCourante();
                                if (!complet && b > plafond) return (b, b);
                            }
                        }
                        courant.PremierJetonVu = true;
                        i += 4;
                        continue;
                    }
                    if (i + 1 >= rtf.Length) break;
                    char suivant = rtf[i + 1];
                    if (!EstLettre(suivant))
                    {
                        dbcsAttente = false;
                        if (!courant.PremierJetonVu && suivant == '*')
                        {
                            // Destination ignorable : le lecteur
                            // RTF de WPF la saute entièrement.
                            courant.Ignore = true;
                        }
                        else if (!courant.Ignore
                            && (suivant == '~' || suivant == '_'
                                || suivant == '\\' || suivant == '{'
                                || suivant == '}'))
                        {
                            if (courant.ListeTexte) residus++;
                            else
                            {
                                compte++;
                                if (courant.PnTexte) pnTexteChars++;
                                else AjouterExtrait(suivant == '~' ? "\u00A0"
                                    : suivant == '_' ? "\u2011"
                                    : suivant.ToString());
                                long b = BorneCourante();
                                if (!complet && b > plafond) return (b, b);
                            }
                        }
                        else if (!courant.Ignore && suivant == '-')
                        {
                            // \- : trait d'union optionnel —
                            // au plus un caractère (U+00AD),
                            // compté au plafond seulement.
                            residus++;
                            if (!courant.ListeTexte && !courant.PnTexte)
                            {
                                nbSoft++;
                                AjouterExtrait("\u00AD");
                            }
                        }
                        courant.PremierJetonVu = true;
                        i += 2;
                        continue;
                    }
                    int debutMot = i + 1;
                    int j = debutMot;
                    while (j < rtf.Length && EstLettre(rtf[j])) j++;
                    string mot = rtf.Substring(debutMot, j - debutMot);
                    int k = j;
                    bool negatif = false;
                    if (k < rtf.Length && rtf[k] == '-')
                    {
                        negatif = true;
                        k++;
                    }
                    long parametre = 0;
                    bool aParametre = false;
                    while (k < rtf.Length && rtf[k] >= '0' && rtf[k] <= '9')
                    {
                        parametre = parametre * 10 + (rtf[k] - '0');
                        if (parametre > 1_000_000_000) parametre = 1_000_000_001;
                        aParametre = true;
                        k++;
                    }
                    if (negatif) parametre = -parametre;
                    if (k < rtf.Length && rtf[k] == ' ') k++;
                    i = k;
                    dbcsAttente = false;
                    if (!courant.PremierJetonVu)
                    {
                        courant.PremierJetonVu = true;
                        if (EstDestinationNonTexte(mot)) courant.Ignore = true;
                        else if (mot == "pntextb" || mot == "pntexta")
                            courant.PnTexte = true;
                        else if (mot == "listtext")
                            courant.ListeTexte = true;
                    }
                    if (mot == "bin" && aParametre)
                    {
                        // Données binaires : peuvent contenir des
                        // accolades, à sauter même en groupe ignoré.
                        long restant = parametre;
                        while (restant > 0 && i < rtf.Length)
                        {
                            i++;
                            restant--;
                        }
                        continue;
                    }
                    if (courant.Ignore) continue;
                    if (mot == "ansicpg" && aParametre)
                    {
                        pageCode = (int)Math.Min(Math.Max(parametre, 0), 65535);
                        pageDbcs = pageCode is 932 or 936 or 949
                            or 950 or 1361;
                    }
                    if (courant.ListeTexte)
                    {
                        // Marqueur : seule la tabulation du
                        // marqueur produit un caractère réel.
                        if (mot == "tab") residus++;
                        if (mot != "u" && mot != "uc") continue;
                    }
                    if (mot == "par")
                    {
                        nbPar++;
                        if (!courant.PnTexte) AjouterExtrait("\r\n");
                        long b = BorneCourante();
                        if (!complet && b > plafond) return (b, b);
                    }
                    else if (mot == "line")
                    {
                        nbLine++;
                        if (!courant.PnTexte) AjouterExtrait("\r\n");
                        long b = BorneCourante();
                        if (!complet && b > plafond) return (b, b);
                    }
                    else if (mot == "tab")
                    {
                        residus += 1;
                        if (!courant.PnTexte)
                        {
                            nbTab++;
                            AjouterExtrait("\t");
                        }
                    }
                    else if (mot == "cell")
                    {
                        residus += 2;
                        if (!courant.PnTexte)
                        {
                            nbCell++;
                            AjouterExtrait("\t");
                        }
                    }
                    else if (mot == "row" || mot == "sect"
                        || mot == "page" || mot == "column")
                    {
                        residus += 2;
                        if (!courant.PnTexte)
                        {
                            nbSauts++;
                            AjouterExtrait("\r\n");
                        }
                    }
                    else if (mot == "ls") nbLs++;
                    else if (mot == "uc" && aParametre)
                    {
                        courant.Uc = (int)Math.Min(Math.Max(parametre, 0), 10);
                    }
                    else if (mot == "u" && aParametre)
                    {
                        if (courant.ListeTexte) residus++;
                        else
                        {
                            compte++;
                            if (courant.PnTexte) pnTexteChars++;
                            else AjouterExtrait(
                                ((char)(ushort)parametre).ToString());
                            long b = BorneCourante();
                            if (!complet && b > plafond) return (b, b);
                        }
                        int sauts = courant.Uc;
                        while (sauts > 0 && i < rtf.Length)
                        {
                            if (rtf[i] == '\\' && i + 3 < rtf.Length
                                && rtf[i + 1] == '\'' && EstHex(rtf[i + 2])
                                && EstHex(rtf[i + 3]))
                            {
                                i += 4;
                                sauts--;
                            }
                            else if (rtf[i] != '\\' && rtf[i] != '{'
                                && rtf[i] != '}')
                            {
                                i++;
                                sauts--;
                            }
                            else
                            {
                                break;
                            }
                        }
                    }
                    continue;
                }
                // Caractère littéral : texte, sauf les retours de
                // ligne de la source RTF (ignorés par le format).
                courant.PremierJetonVu = true;
                dbcsAttente = false;
                if (!courant.Ignore && c != '\r' && c != '\n')
                {
                    if (courant.ListeTexte) residus++;
                    else
                    {
                        compte++;
                        if (courant.PnTexte) pnTexteChars++;
                        else AjouterExtrait(c.ToString());
                        long b = BorneCourante();
                        if (!complet && b > plafond) return (b, b);
                    }
                }
                i++;
            }
            long borne = BorneCourante();
            long plafondU = borne + (nbPar > 0 ? 2 : 0) + residus
                + nbLs * nbLs / 2000 + 16 * nbLs
                + pnTexteChars * nbLs;
            reel = compte - pnTexteChars - nbDbcsTrails
                + 2 * nbLine
                + (nbPar <= 1 ? 0 : 2 * nbPar - 2)
                + nbTab + nbCell + 2 * nbSauts + nbSoft;
            texteExtrait = complet && !extraitDepasse && extrait != null
                ? extrait.ToString() : null;
            return (borne, plafondU);
        }

        /// <summary>
        /// Borne inférieure seule (voir EstimerTexteRtfBornes).
        /// </summary>
        internal static long EstimerTexteRtfBorneInferieure(string rtf, long plafond)
            => EstimerTexteRtfBornes(rtf, plafond).Borne;

        private sealed class GroupeEstimation
        {
            public bool Ignore;
            public int Uc = 1;
            public bool PremierJetonVu;
            // Groupe \pntextb/\pntexta : son texte est répété
            // dans le marqueur de chaque item de liste (compté
            // une fois dans la borne, répété au plafond).
            public bool PnTexte;
            // Groupe \listtext : texte du marqueur de
            // l'item courant. Ses caractères comptent au
            // plafond seulement (le marqueur réel les
            // reprend, la source les répète par item) et
            // \par/\line dedans ne créent aucun paragraphe.
            public bool ListeTexte;
        }

        // Destinations RTF dont le contenu ne produit aucun
        // texte document chez le lecteur RTF de WPF (tables,
        // images, objets, en-têtes, champs d'instruction...).
        // Un groupe dont le premier mot de contrôle est une de
        // ces destinations est sauté en entier par
        // l'estimateur ; sauter une destination qui produirait
        // du texte ne fait que baisser la borne (sûr : la
        // mesure différée tranche les cas restants).
        private static bool EstDestinationNonTexte(string mot) => mot switch
        {
            "fonttbl" or "colortbl" or "stylesheet" or "info"
            or "pict" or "object" or "objdata" or "objclass"
            or "header" or "headerl" or "headerr" or "headerf"
            or "footer" or "footerl" or "footerr" or "footerf"
            or "footnote" or "annotation" or "atnauthor"
            or "themedata" or "colorschememapping" or "latentstyles"
            or "listtable" or "listoverridetable" or "rsidtbl"
            or "generator" or "filetbl" or "revtbl" or "datastore"
            or "xmlnstbl" or "fldinst" or "datafield" or "formfield"
            or "shpinst" or "shptxt" or "shppict" or "nonshppict"
            or "do" or "background" or "mmathPr" or "pgptbl"
            or "protusertbl" or "wgrffmtfilter" or "blipuid"
            or "picprop" or "bkmkstart" or "bkmkend" or "xe"
            or "tc" or "rx" or "keywords" or "subject" or "title"
            or "author" or "operator" or "company" or "category"
            or "comment" or "doccomm" or "hlinkbase" => true,
            _ => false
        };

        /// <summary>
        /// Bornes du texte qu'un XAML FlowDocument insérera
        /// (SEC-40, 2026-12-06 ; resserrement paragraphes et
        /// plafond d'estimation le même jour). Même quantité
        /// mesurée que le RTF : TextRange.Text.Length, fin
        /// de paragraphe et LineBreak = 2 caractères.
        ///
        /// Borne : longueurs des Run (attribut Text et
        /// contenu texte, entités décodées par le lecteur
        /// XML comme par le lecteur XAML), plus les sauts
        /// prouvés : LineBreak = 2 chacun (élément inline,
        /// jamais fusionné) et Paragraph = 2k-2 pour k
        /// éléments Paragraph (même preuve que \par : le
        /// premier paragraphe du fragment fusionne avec
        /// celui du curseur et le dernier avec la suite,
        /// au plus une fin de paragraphe perdue dans les
        /// fusions ou une sélection couvrant une fin).
        /// Les blancs entre éléments et le texte hors Run
        /// valent 0 dans la borne (le lecteur XAML peut
        /// les écarter : jamais de refus à tort).
        ///
        /// Plafond : borne + 2 (le -2 des paragraphes) +
        /// les producteurs non comptés à leur maximum :
        /// marqueurs de liste (par ListItem : numéro généré
        /// ≤ 16, plus le terme romain N²/2000), séparateurs
        /// de cellule (2 par TableCell), \r\n des
        /// BlockUIContainer/Figure/Floater (2), espace des
        /// InlineUIContainer (1), marqueur AccessText (1)
        /// et texte hors Run (longueur lue, au cas où le
        /// lecteur XAML le conserve). XAML illisible par le
        /// lecteur XML : borne 0 et plafond infini — pas
        /// de pré-refus sur la borne, mais la mesure
        /// détachée est déclenchée (le lecteur XAML peut
        /// lire ce que le lecteur XML refuse). Sortie
        /// anticipée dès que la borne dépasse le plafond.
        /// Fonction pure, testée en console.
        /// </summary>
        internal static (long Borne, long Plafond) EstimerTexteXamlBornes(
            string xaml, long plafond)
        {
            long compte = 0;
            long nbPara = 0;
            long nbLineBreak = 0;
            long nbItems = 0;
            long nbCellules = 0;
            long residus = 0;
            long texteHorsRun = 0;
            long BorneCourante() => compte + 2 * nbLineBreak
                + (nbPara <= 1 ? 0 : 2 * nbPara - 2);
            try
            {
                var reglages = new System.Xml.XmlReaderSettings
                {
                    DtdProcessing = System.Xml.DtdProcessing.Prohibit,
                    XmlResolver = null,
                    IgnoreWhitespace = false,
                    IgnoreComments = true,
                    IgnoreProcessingInstructions = true
                };
                using var lecteur = System.Xml.XmlReader.Create(
                    new System.IO.StringReader(xaml), reglages);
                var pile = new System.Collections.Generic.List<string>();
                // Compteur d'imbrication Inline/BlockUIContainer
                // (audit 2027-01-01, F08) : pile.Contains par
                // élément rendait l'estimation quadratique en
                // profondeur sur un XAML profondément imbriqué.
                int embarques = 0;
                while (lecteur.Read())
                {
                    switch (lecteur.NodeType)
                    {
                        case System.Xml.XmlNodeType.Element:
                            string nom = lecteur.LocalName;
                            // Contenu embarqué : le texte réel
                            // d'un InlineUIContainer vaut un
                            // espace et celui d'un
                            // BlockUIContainer \r\n — les Run
                            // et Paragraph qu'ils contiennent
                            // (texte d'un Button...) ne font
                            // pas partie du texte du document.
                            bool embarque = embarques > 0;
                            if (nom == "Run")
                            {
                                string? texte = lecteur.GetAttribute("Text");
                                if (texte != null)
                                {
                                    if (embarque)
                                    {
                                        texteHorsRun += texte.Length;
                                    }
                                    else
                                    {
                                        compte += texte.Length;
                                        long b = BorneCourante();
                                        if (b > plafond) return (b, b);
                                    }
                                }
                            }
                            else if (nom == "Paragraph" && !embarque)
                            {
                                nbPara++;
                                long b = BorneCourante();
                                if (b > plafond) return (b, b);
                            }
                            else if (nom == "LineBreak" && !embarque)
                            {
                                nbLineBreak++;
                                long b = BorneCourante();
                                if (b > plafond) return (b, b);
                            }
                            else if (nom == "ListItem") nbItems++;
                            else if (nom == "TableCell") nbCellules++;
                            else if (nom == "BlockUIContainer"
                                || nom == "Figure" || nom == "Floater")
                                residus += 2;
                            else if (nom == "InlineUIContainer"
                                || nom == "AccessText")
                                residus += 1;
                            if (!lecteur.IsEmptyElement)
                            {
                                // Profondeur bornée (F08) : au-delà,
                                // XAML traité illisible (borne 0,
                                // plafond infini, mesure détachée)
                                // plutôt qu'une pile géante.
                                if (pile.Count >= 1024)
                                    return (0, long.MaxValue);
                                pile.Add(nom);
                                if (nom == "InlineUIContainer"
                                    || nom == "BlockUIContainer")
                                    embarques++;
                            }
                            break;
                        case System.Xml.XmlNodeType.EndElement:
                            if (pile.Count > 0)
                            {
                                string ferme = pile[pile.Count - 1];
                                if (ferme == "InlineUIContainer"
                                    || ferme == "BlockUIContainer")
                                    embarques--;
                                pile.RemoveAt(pile.Count - 1);
                            }
                            break;
                        case System.Xml.XmlNodeType.Text:
                        case System.Xml.XmlNodeType.CDATA:
                            if (pile.Count > 0 && pile[pile.Count - 1] == "Run"
                                && embarques == 0)
                            {
                                compte += lecteur.Value.Length;
                                long b = BorneCourante();
                                if (b > plafond) return (b, b);
                            }
                            else
                            {
                                texteHorsRun += lecteur.Value.Length;
                            }
                            break;
                    }
                }
            }
            catch (System.Xml.XmlException)
            {
                return (0, long.MaxValue);
            }
            long borne = BorneCourante();
            long plafondU = borne + (nbPara > 0 ? 2 : 0)
                + nbItems * nbItems / 2000 + 16 * nbItems
                + 2 * nbCellules + residus + texteHorsRun;
            return (borne, plafondU);
        }

        /// <summary>
        /// Borne inférieure seule (voir EstimerTexteXamlBornes).
        /// </summary>
        internal static long EstimerTexteXamlBorneInferieure(string xaml, long plafond)
            => EstimerTexteXamlBornes(xaml, plafond).Borne;
    }

    // Contenu lu d'un objet de collage/dépôt : les valeurs sont
    // réutilisées pour reconstruire l'objet assaini sans relire
    // la source (un presse-papiers géant n'est matérialisé qu'une
    // fois, et le XAML refusé n'est jamais matérialisé).
    private sealed class PastePayload
    {
        public string? UnicodeText;
        public string? Text;
        public string? Rtf;
        public BitmapSource? Bitmap;
        public string? Xaml;
        public byte[]? XamlPackage;
    }

    // Point d'assainissement unique : collage clavier/menu et
    // dépôt (le TextEditor lève Pasting pour les deux, avec
    // IsDragDrop pour le dépôt). Le Pasting est un événement
    // routé bouillonnant : un collage dans un TextBoxBase
    // imbriqué d'un Document externe le traverse aussi, et
    // l'objet assaini contient le texte qu'il attend.
    private void InnerBox_Pasting(object sender, DataObjectPastingEventArgs e)
    {
        // Déjà annulé en amont (garde du champ imbriqué, ex.
        // TextBoxCustom hébergé dans un Document externe : son
        // Champ_Pasting a annulé et levé SON PasteRefused) : ne
        // pas re-refuser — un seul événement par tentative
        // (re-vérification adverse 2026-12-06 ; sans cette
        // garde, le chemin imbriqué levait un second PasteRefused
        // sur le RichTextBoxCustom).
        if (e.CommandCancelled) return;
        // Pasting bouillonne : un collage dans un TextBoxBase
        // imbriqué (contrôle d'un Document externe) traverse ce
        // handler. Un TextBox imbriqué ne lit que du texte :
        // plafond de texte seul. Un RichTextBox imbriqué a le
        // même TextEditor riche que l'éditeur principal : il
        // appliquerait Xaml/XamlPackage/RTF sans plafond si on
        // ne bornait que le texte (audit B, 2026-12-05 — le
        // commentaire d'origine supposait à tort « texte
        // seulement » pour tout TextBoxBase). Il reçoit donc
        // la politique complète.
        if (e.Source is TextBoxBase boite && boite != _innerBox)
        {
            if (boite is Controls.RichTextBox boiteRiche)
            {
                AppliquerPolitiqueCollage(e, boiteRiche);
                return;
            }
            string? texte = LireTexteBrut(e.DataObject);
            RefusCollage refus;
            bool refuse = boite is Controls.TextBox champImbrique
                ? CollagePlainRefuse(champImbrique, texte,
                    remplaceSelection: true, out refus)
                : RefusTexteBase(texte, out refus);
            if (refuse)
            {
                e.CancelCommand();
                LeverPasteRefused(refus, e.IsDragDrop);
            }
            return;
        }
        if (_innerBox != null) AppliquerPolitiqueCollage(e, _innerBox);
    }

    private void AppliquerPolitiqueCollage(
        DataObjectPastingEventArgs e, Controls.RichTextBox cible)
    {
        try
        {
            PasteInput input = LireCollage(
                e.DataObject, AllowXamlPaste, out PastePayload payload);
            PasteDecision decision = PastePolicy.Decide(input, AllowXamlPaste);
            if (decision.Action == PasteAction.Reject)
            {
                e.CancelCommand();
                PasteRefusedReason raison = PastePolicy.RaisonRefus(
                    input, decision, AllowXamlPaste,
                    out long tente, out long capacite);
                LeverPasteRefused(raison, tente, capacite, e.IsDragDrop);
                return;
            }
            string formatPrefere = PastePolicy.PreferredFormat(decision);
            // Plafond de texte d'instance avant insertion
            // (SEC-40, 2026-12-06 ; mesure détachée phases
            // A2/B le même jour) : borne inférieure prouvée,
            // longueur exacte des formats texte, puis mesure
            // dans un document détaché quand le plafond
            // d'estimation laisse le réel possiblement
            // au-dessus. Insérer d'abord puis annuler après
            // mesure gelait l'application des minutes : la
            // machinerie du curseur formate le document
            // géant (PTS, ~15 µs/caractère à l'échelle
            // MAX-04, coût par paragraphe dominant sur les
            // paragraphes courts) avant que la mesure
            // différée puisse trancher. Aucun refus à tort :
            // borne inférieure, longueur exacte, et mesure
            // détachée refusée seulement quand même
            // l'insertion minimale estimée dépasse le
            // plafond ; la mesure différée reste le filet
            // des cas restants (édition intercalée comprise).
            if (RefusPlafondInstance(payload, formatPrefere,
                    out long tenteInstance, out string? secoursInstance))
            {
                e.CancelCommand();
                LeverPasteRefused(PasteRefusedReason.GlobalLimit,
                    tenteInstance, MaxPasteTextChars, e.IsDragDrop);
                return;
            }
            if (secoursInstance != null)
            {
                // Secours SEC-40 A3/D : le Load détaché a
                // échoué (le Load natif échouerait aussi et
                // le collage disparaîtrait en silence), mais
                // le compte réel pur tient dans le plafond :
                // insertion du texte extrait du RTF, avant
                // tout formatage, une seule unité
                // d'annulation comme le collage natif.
                e.CancelCommand();
                InsererTextePlainAssaini(cible, secoursInstance);
                return;
            }
            if (decision.KeepBitmap && payload.Bitmap != null
                && formatPrefere == DataFormats.Bitmap)
            {
                // Image seule retenue : insertion directe plutôt
                // que le chemin natif Bitmap -> XamlPackage ->
                // LoadElement, qui échoue en silence sur le
                // presse-papiers natif (SEC-23, rounds 1-3 :
                // image lisible, aucun conteneur inséré, aucune
                // erreur). Même résultat que le natif (un
                // InlineUIContainer/Image), un seul bloc
                // d'annulation, politique inchangée.
                e.CancelCommand();
                InsererImageCollee(cible, payload.Bitmap);
                return;
            }
            if (PastePolicy.RepliRisque(input, decision))
            {
                // Le repli natif de PasteContentData reviendrait à l'objet
                // source et ressusciterait un format refusé : insertion
                // manuelle depuis la charge assainie mesurée, même chaîne de
                // repli (XamlPackage, Xaml, RTF, texte, image) mais sans
                // jamais relire la source.
                e.CancelCommand();
                // Plafond de texte d'instance avant insertion manuelle
                // (SEC-40 A2/B, 2026-12-06) : chaque format riche gardé est
                // borné puis, au besoin, mesuré en détaché ; un format
                // refusé est sauté dans la chaîne de repli, le texte
                // (longueur exacte) reste le dernier recours. Si rien ne
                // peut passer, refus entier avant insertion. La mesure après
                // insertion reste le filet.
                var formatsRefuses = new System.Collections.Generic.HashSet<string>();
                long tenteRefus = -1;
                string? secoursRtf = null;
                foreach (string format in new[]
                {
                    DataFormats.XamlPackage, DataFormats.Xaml, DataFormats.Rtf
                })
                {
                    bool garde = format == DataFormats.XamlPackage
                        ? decision.KeepXamlPackage && payload.XamlPackage != null
                        : format == DataFormats.Xaml
                        ? decision.KeepXaml && payload.Xaml != null
                        : decision.KeepRtf && payload.Rtf != null;
                    string? secoursFormat = null;
                    if (garde && RefusPlafondInstance(payload, format,
                            out long tenteFormat, out secoursFormat))
                    {
                        formatsRefuses.Add(format);
                        if (tenteRefus < 0) tenteRefus = tenteFormat;
                    }
                    else if (garde && format == DataFormats.Rtf)
                    {
                        secoursRtf = secoursFormat;
                        if (secoursRtf != null)
                        {
                            // Secours présent (D it.2) : le
                            // Load RTF insérerait le
                            // surcompte du convertisseur
                            // (\pntextb) et le contrôle
                            // après insertion annulerait —
                            // on saute le Load, le secours
                            // borné s'insère à la place.
                            formatsRefuses.Add(format);
                        }
                    }
                }
                bool richeGarde = (decision.KeepXamlPackage && payload.XamlPackage != null
                        && !formatsRefuses.Contains(DataFormats.XamlPackage))
                    || (decision.KeepXaml && payload.Xaml != null
                        && !formatsRefuses.Contains(DataFormats.Xaml))
                    || (decision.KeepRtf && payload.Rtf != null
                        && !formatsRefuses.Contains(DataFormats.Rtf));
                bool texteGarde = (decision.KeepUnicodeText && payload.UnicodeText != null
                        && payload.UnicodeText.Length <= MaxPasteTextChars)
                    || (decision.KeepText && payload.Text != null
                        && payload.Text.Length <= MaxPasteTextChars);
                bool imageGardee = decision.KeepBitmap && payload.Bitmap != null;
                if (!richeGarde && !texteGarde && !imageGardee
                    && secoursRtf == null)
                {
                    LeverPasteRefused(PasteRefusedReason.GlobalLimit,
                        tenteRefus, MaxPasteTextChars, e.IsDragDrop);
                    return;
                }
                int avantManuel = LongueurTexteCible(cible);
                int supprimesManuel = cible.Selection.Text.Length;
                InsererColleAssaini(cible, payload, decision,
                    formatsRefuses, MaxPasteTextChars);
                int insereManuel = LongueurTexteCible(cible)
                    - avantManuel + supprimesManuel;
                if (insereManuel == 0 && secoursRtf != null)
                {
                    // Secours SEC-40 A3/D : aucun format n'a
                    // pu s'insérer (Load RTF en échec des deux
                    // côtés) mais le compte réel pur tient
                    // dans le plafond : texte extrait du RTF.
                    InsererTextePlainAssaini(cible, secoursRtf);
                    insereManuel = LongueurTexteCible(cible)
                        - avantManuel + supprimesManuel;
                }
                if (insereManuel > MaxPasteTextChars && cible.CanUndo)
                {
                    cible.Undo();
                    LeverPasteRefused(PasteRefusedReason.GlobalLimit,
                        insereManuel, MaxPasteTextChars, e.IsDragDrop);
                }
                return;
            }
            // Repli texte après écart d'un format riche
            // (STY-25, journal 273) : le collage natif du
            // texte assaini héritait du formatage du run au
            // curseur — coller le repli texte d'un XAML refusé
            // après un [bold] absorbait le texte collé dans
            // le gras ([bold]protégéTEXTE[/bold]). L'insertion
            // assainie pose le texte sans formatage hérité :
            // le contenu stylé d'origine garde ses bornes.
            // Un collage texte-seul sans format riche écarté
            // garde le chemin natif (parité frappe).
            bool richeEcarte = decision.XamlRefused
                || (input.HasRtf && !decision.KeepRtf)
                || (input.HasXamlPackage && !decision.KeepXamlPackage);
            bool prefereTexte = formatPrefere == DataFormats.UnicodeText
                || formatPrefere == DataFormats.Text;
            if (richeEcarte && prefereTexte)
            {
                string? texteRepli = formatPrefere == DataFormats.UnicodeText
                    ? payload.UnicodeText : payload.Text;
                if (texteRepli != null)
                {
                    e.CancelCommand();
                    InsererTextePlainAssaini(cible, texteRepli);
                    return;
                }
            }
            // Toujours reconstruire : même sans format écarté, l'objet
            // d'origine ne passe plus tel quel. Le TextEditor relisait
            // la source (presse-papiers OLE à rendu différé,
            // presse-papiers remplacé entre la lecture et le collage)
            // sans repasser par les plafonds. La reconstruction contient
            // exactement les formats retenus, déjà matérialisés et
            // mesurés ; pour l'éditeur, le résultat est celui de la
            // base.
            bool formatRiche = formatPrefere == DataFormats.XamlPackage
                || formatPrefere == DataFormats.Xaml
                || formatPrefere == DataFormats.Rtf;
            TextPointer? debut = formatRiche
                ? cible.Selection.Start.GetPositionAtOffset(0, LogicalDirection.Backward)
                : null;
            TextPointer? fin = formatRiche
                ? cible.Selection.End.GetPositionAtOffset(0, LogicalDirection.Forward)
                : null;
            int avantNatif = formatRiche ? LongueurTexteCible(cible) : 0;
            int supprimesNatif = formatRiche ? cible.Selection.Text.Length : 0;
            e.DataObject = ConstruireAssaini(payload, decision);
            e.FormatToApply = formatPrefere;
            if (debut != null && fin != null)
            {
                PlanifierClampImages(cible, debut, fin);
                PlanifierMesureCollage(cible, avantNatif, supprimesNatif, e.IsDragDrop,
                    MaxPasteTextChars);
            }
        }
        catch (Exception)
        {
            // Échec fermé : un collage qui n'a pas pu être examiné
            // ne passe jamais (le document reste inchangé).
            e.CancelCommand();
            LeverPasteRefused(PasteRefusedReason.FormatRefused, -1, -1, e.IsDragDrop);
        }
    }

    private static int LongueurTexteCible(Controls.RichTextBox cible)
        => new TextRange(cible.Document.ContentStart, cible.Document.ContentEnd).Text.Length;

    // Bornes du texte d'un XamlPackage : lit la partie
    // /Xaml/Document.xaml du paquet déjà borné en décompression
    // par LireCollage et applique l'estimateur XAML. Paquet
    // illisible : borne 0 et plafond infini (pas de pré-refus
    // sur la borne, mais la mesure détachée est déclenchée).
    private static (long Borne, long Plafond) EstimerTextePaquetBornes(
        byte[] paquet, long plafond)
    {
        try
        {
            using var flux = new System.IO.MemoryStream(paquet);
            using System.IO.Packaging.Package package =
                System.IO.Packaging.Package.Open(
                    flux, System.IO.FileMode.Open, System.IO.FileAccess.Read);
            var uri = new Uri("/Xaml/Document.xaml", UriKind.Relative);
            if (!package.PartExists(uri)) return (0, long.MaxValue);
            using System.IO.Stream partie = package.GetPart(uri).GetStream();
            using var lecteur = new System.IO.StreamReader(
                partie, System.Text.Encoding.UTF8);
            string xaml = lecteur.ReadToEnd();
            return PastePolicy.EstimerTexteXamlBornes(xaml, plafond);
        }
        catch (Exception)
        {
            return (0, long.MaxValue);
        }
    }

    // Bornes d'un format riche de la charge assainie.
    private static (long Borne, long Plafond) BornesFormat(
        PastePayload payload, string format, int plafond)
        => format == DataFormats.Rtf && payload.Rtf != null
            ? PastePolicy.EstimerTexteRtfBornes(payload.Rtf, plafond)
            : format == DataFormats.Xaml && payload.Xaml != null
            ? PastePolicy.EstimerTexteXamlBornes(payload.Xaml, plafond)
            : format == DataFormats.XamlPackage && payload.XamlPackage != null
            ? EstimerTextePaquetBornes(payload.XamlPackage, plafond)
            : (0, 0);

    // Refus au plafond d'instance MaxPasteTextChars pour un
    // format (SEC-40 A2/B, 2026-12-06 ; arbitrage réel pur
    // A3/D, 2026-12-08) : longueur exacte des formats
    // texte ; formats riches acceptés quand le plafond
    // d'estimation tient dans le plafond, sinon arbitrage
    // (mesure détachée plancherée par le compte réel pur
    // du RTF, compte réel pur seul si Load échoue, texte
    // de secours extrait si le réel tient). Vrai + taille
    // tentée = refus entier avant insertion. Jamais de
    // refus à tort : refus seulement si même l'insertion
    // minimale estimée (estimation - 2) dépasse le
    // plafond.
    private bool RefusPlafondInstance(PastePayload payload, string format,
        out long tente, out string? texteSecours)
    {
        tente = -1;
        texteSecours = null;
        int plafond = MaxPasteTextChars;
        if (format == DataFormats.UnicodeText && payload.UnicodeText != null)
        {
            if (payload.UnicodeText.Length <= plafond) return false;
            tente = payload.UnicodeText.Length;
            return true;
        }
        if (format == DataFormats.Text && payload.Text != null)
        {
            if (payload.Text.Length <= plafond) return false;
            tente = payload.Text.Length;
            return true;
        }
        (long borne, long plafondU) = BornesFormat(payload, format, plafond);
        if (plafondU <= plafond) return false;
        // Arbitrage (R-10, re-vérification adverse
        // 2026-12-07 ; SEC-40 A3/D, 2026-12-08) : la borne
        // peut surcompter (texte \pntextb sans item de
        // numérotation, paires \'xx DBCS comptées double,
        // blancs XAML écartés par le lecteur) et le plafond
        // d'estimation peut sous-compter le réel (\tab) —
        // ni l'un ni l'autre ne tranche seul. La mesure
        // détachée par Load tranche quand elle réussit,
        // plancherée par le compte réel pur du RTF : le
        // convertisseur WPF lève ou perd les tabulations
        // sur ces entrées (A3 : Load en échec des deux
        // côtés, collage annulé en silence sans
        // PasteRefused ; D : refus à tort sur la borne).
        // Mesure impossible : le compte réel pur tranche —
        // refus si même l'insertion minimale estimée
        // dépasse le plafond ; sinon texte de secours
        // extrait du RTF (le Load natif échouerait aussi :
        // sans secours, un collage légitime disparaît en
        // silence). Le refus reste avant insertion, sans
        // formatage ; la mesure différée reste le filet.
        bool estRtf = format == DataFormats.Rtf && payload.Rtf != null;
        long reel = -1;
        string? extrait = null;
        if (estRtf)
            reel = PastePolicy.EstimerTexteRtfReel(
                payload.Rtf!, plafond, out extrait);
        if (MesurerTexteDetache(payload, format, out long mesure))
        {
            if (estRtf)
            {
                // Arbitrage D itération 2 : mesure Load 4 (\pntextb
                // matérialisé), réel pur 3, plafond 3 — le natif insérerait
                // 4 et la mesure différée annulerait (refus à tort). Le
                // secours insère le texte pur extrait (« abc »), borné au
                // plafond. Plancher A3 et marge -2 (A2/B, D plafond 0)
                // inchangés : voir ArbitrerMesureRtf.
                switch (PastePolicy.ArbitrerMesureRtf(
                    mesure, reel, extrait?.Length ?? -1, plafond))
                {
                    case PastePolicy.ArbitrageRtf.Secours:
                        texteSecours = extrait;
                        return false;
                    case PastePolicy.ArbitrageRtf.Refuser:
                        tente = Math.Max(mesure, reel);
                        return true;
                    default:
                        return false;
                }
            }
            if (mesure - 2 > plafond)
            {
                tente = mesure;
                return true;
            }
            return false;
        }
        if (estRtf)
        {
            if (reel - 2 > plafond)
            {
                tente = reel;
                return true;
            }
            if (extrait != null && extrait.Length <= plafond)
            {
                texteSecours = extrait;
                return false;
            }
            if (borne > plafond)
            {
                tente = borne;
                return true;
            }
            return false;
        }
        if (borne > plafond)
        {
            tente = borne;
            return true;
        }
        return false;
    }

    // Mesure du texte inséré par un format riche, dans un
    // FlowDocument détaché (SEC-40 A2/B, 2026-12-06) : le
    // même Load que le collage natif (convertisseur RTF,
    // lecteur XAML restrictif via paquet), mais sans
    // TextView — le document détaché n'est jamais disposé,
    // aucun formatage PTS n'est payé (seuls le parse et la
    // construction du document coûtent, quelques secondes
    // au pire sur les sources plafonnées à 20M). Rend
    // l'insertion estimée au curseur : longueur
    // TextRange.Text du document détaché moins 2 (le
    // document détaché vide compte son \r\n final ;
    // l'insertion réelle vaut cette estimation, ou 2 de
    // moins quand la sélection remplacée couvrait une fin
    // de paragraphe — l'appelant refuse seulement si
    // estimation - 2 dépasse le plafond). Échec de
    // lecture : faux (pas de pré-refus ; le chemin natif
    // échouera ou la mesure différée tranchera).
    private static bool MesurerTexteDetache(
        PastePayload payload, string format, out long insereEstime)
    {
        insereEstime = -1;
        try
        {
            var document = new FlowDocument();
            var plage = new TextRange(
                document.ContentStart, document.ContentEnd);
            if (format == DataFormats.Rtf && payload.Rtf != null)
            {
                using var flux = new System.IO.MemoryStream(
                    Encoding.UTF8.GetBytes(payload.Rtf));
                plage.Load(flux, DataFormats.Rtf);
            }
            else if (format == DataFormats.XamlPackage
                && payload.XamlPackage != null)
            {
                using var flux = new System.IO.MemoryStream(payload.XamlPackage);
                plage.Load(flux, DataFormats.XamlPackage);
            }
            else if (format == DataFormats.Xaml && payload.Xaml != null)
            {
                System.IO.MemoryStream? paquet = CreerPaquetDepuisXaml(payload.Xaml);
                if (paquet == null) return false;
                using (paquet) plage.Load(paquet, DataFormats.XamlPackage);
            }
            else
            {
                return false;
            }
            insereEstime = new TextRange(
                document.ContentStart, document.ContentEnd).Text.Length - 2;
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    // Mesure différée du texte inséré par le collage natif
    // reconstruit : un RTF/XAML gardé peut insérer plus de texte
    // que le plafond de texte. Annulation seulement si le
    // dépassement est constaté et qu'aucune frappe intercalée
    // n'a pu créer une autre unité (le dépassement reste borné
    // par les plafonds RTF/XAML).
    private void PlanifierMesureCollage(Controls.RichTextBox cible, int avant, int supprimes,
        bool isDragDrop, int plafondTexte)
    {
        // Désarmement si une édition s'intercale : la mesure
        // différée Undo() la dernière unité d'annulation — si
        // l'utilisateur a tapé (ou annulé, ou si l'hôte a remplacé
        // le Document) entre le collage et ce rappel Background,
        // Undo() déferait SON édition et PasteRefused accuserait le
        // collage à tort. Le premier TextChanged après la
        // planification est celui de l'insertion native elle-même
        // (synchrone dans _DoPaste, avant ce rappel) ; tout
        // TextChanged suivant, un Document remplacé, ou aucun
        // TextChanged (collage annulé par un handler Pasting
        // ultérieur : rien n'a été inséré, la formule de mesure
        // accuserait la sélection capturée) désarment la mesure — le
        // collage reste alors borné par les plafonds RTF/XAML.
        FlowDocument documentCapture = cible.Document;
        int changements = 0;
        void SurChangement(object? s, TextChangedEventArgs e) => changements++;
        cible.TextChanged += SurChangement;
        // Priorité Normal, pas Background (SEC-40, preuve
        // terrain 2026-12-06 : 10 min sans finir) : à
        // Background, le formatage Render du document géant
        // (11M de caractères ≈ 165 s machine en forme à
        // l'échelle MAX-04, ~500 s machine lente) passait
        // AVANT la mesure — le Undo arrivait après le
        // formatage complet du document condamné. À Normal,
        // la mesure tranche avant la première passe de
        // layout : insertion native synchrone déjà terminée
        // (changements comptés), Undo avant formatage.
        Dispatcher.BeginInvoke(DispatcherPriority.Normal, new Action(() =>
        {
            cible.TextChanged -= SurChangement;
            try
            {
                if (changements != 1) return;
                if (!ReferenceEquals(cible.Document, documentCapture)) return;
                int insere = LongueurTexteCible(cible) - avant + supprimes;
                if (insere > plafondTexte
                    && insere <= PastePolicy.MaxRtfChars && cible.CanUndo)
                {
                    cible.Undo();
                    LeverPasteRefused(PasteRefusedReason.GlobalLimit,
                        insere, plafondTexte, isDragDrop);
                }
            }
            catch (Exception)
            {
                // Mesure impossible : le collage reste borné par
                // les plafonds RTF/XAML, jamais de crash différé.
            }
        }));
    }

    // Insertion manuelle d'un collage assaini (repli risqué) :
    // même chaîne que PasteContentData de WPF, mais chaque
    // format vient de la charge déjà mesurée. Selection.Load
    // charge l'élément avant de remplacer la sélection (un
    // échec laisse le document intact, le format suivant est
    // essayé). Le bloc de changement de l'appelant (Paste ou
    // dépôt) groupe l'annulation ; le curseur finit après le
    // contenu inséré, comme le collage natif.
    // Insertion d'un texte assaini sans héritage de
    // formatage (STY-25, journal 273) : Selection.Text
    // insère dans le run au curseur et le texte collé
    // prenait son formatage (gras absorbé). Ici le texte
    // est inséré puis la plage insérée est découpée aux
    // bornes (ApplyPropertyValue) et chaque run inséré
    // perd ses locaux de formatage : il hérite du
    // paragraphe (un titre reste gras visuellement, sans
    // [bold] explicite), sauf quand un Inline ancêtre
    // (Span gras du rendu Markdown, Hyperlink) imposerait
    // le sien — un local neutre le contre alors. Une
    // seule unité Undo (BeginChange). Échec de la
    // neutralisation : le texte reste inséré (repli
    // natif), jamais de perte de contenu.
    private static void InsererTextePlainAssaini(
        Controls.RichTextBox cible, string texte)
    {
        cible.BeginChange();
        try
        {
            TextPointer debut = cible.Selection.Start
                .GetPositionAtOffset(0, LogicalDirection.Backward);
            cible.Selection.Text = texte;
            TextPointer fin = cible.Selection.End
                .GetPositionAtOffset(0, LogicalDirection.Forward);
            if (fin.CompareTo(debut) <= 0)
                fin = cible.CaretPosition
                    .GetPositionAtOffset(0, LogicalDirection.Forward);
            if (fin.CompareTo(debut) > 0)
                NeutraliserFormatagePlage(debut, fin);
            cible.CaretPosition = fin;
        }
        finally
        {
            cible.EndChange();
        }
    }

    private static void NeutraliserFormatagePlage(
        TextPointer debut, TextPointer fin)
    {
        try
        {
            var plage = new TextRange(debut, fin);
            // Découpe les runs aux bornes de la plage : le
            // texte inséré devient des runs isolés, les runs
            // voisins gardent leur formatage.
            plage.ApplyPropertyValue(
                TextElement.FontWeightProperty, FontWeights.Normal);
            var runs = new System.Collections.Generic.List<Run>();
            TextPointer? pointeur = debut
                .GetPositionAtOffset(0, LogicalDirection.Forward);
            while (pointeur != null && pointeur.CompareTo(fin) < 0)
            {
                if (pointeur.GetPointerContext(LogicalDirection.Forward)
                        == TextPointerContext.Text
                    && pointeur.Parent is Run run)
                {
                    runs.Add(run);
                }
                pointeur = pointeur.GetNextContextPosition(
                    LogicalDirection.Forward);
            }
            DependencyProperty[] proprietes =
            {
                TextElement.FontWeightProperty,
                TextElement.FontStyleProperty,
                TextElement.FontFamilyProperty,
                TextElement.FontSizeProperty,
                TextElement.ForegroundProperty,
                TextElement.BackgroundProperty,
                Inline.TextDecorationsProperty,
                Inline.BaselineAlignmentProperty
            };
            foreach (Run run in runs)
            {
                Paragraph? paragraphe = run.Parent is Paragraph p
                    ? p : AncetreParagraphe(run);
                foreach (DependencyProperty propriete in proprietes)
                {
                    if (AncetreInlineLocal(run, propriete))
                    {
                        object? neutre = ValeurNeutre(propriete, paragraphe);
                        if (neutre != null) run.SetValue(propriete, neutre);
                        else run.ClearValue(propriete);
                    }
                    else
                    {
                        run.ClearValue(propriete);
                    }
                }
            }
        }
        catch (Exception)
        {
            // Plage périmée ou document hostile : le texte
            // inséré reste, formatage natif conservé.
        }
    }

    private static Paragraph? AncetreParagraphe(DependencyObject element)
    {
        DependencyObject? courant = element;
        while (courant != null)
        {
            if (courant is Paragraph paragraphe) return paragraphe;
            courant = courant is FrameworkContentElement fce
                ? fce.Parent
                : courant is FrameworkElement fe ? fe.Parent : null;
        }
        return null;
    }

    // Vrai si un Inline ancêtre du run (Span, Hyperlink,
    // Bold...) porte un local pour la propriété : sans
    // local neutre sur le run, l'héritage de l'ancêtre
    // formaterait le texte assaini.
    private static bool AncetreInlineLocal(
        Run run, DependencyProperty propriete)
    {
        DependencyObject? courant = run.Parent;
        while (courant is Inline element)
        {
            if (element.ReadLocalValue(propriete)
                    != DependencyProperty.UnsetValue)
                return true;
            courant = element.Parent;
        }
        return false;
    }

    private static object? ValeurNeutre(
        DependencyProperty propriete, Paragraph? paragraphe)
    {
        if (propriete == TextElement.FontWeightProperty)
            return FontWeights.Normal;
        if (propriete == TextElement.FontStyleProperty)
            return FontStyles.Normal;
        if (propriete == Inline.TextDecorationsProperty)
            return new TextDecorationCollection();
        if (propriete == Inline.BaselineAlignmentProperty)
            return BaselineAlignment.Baseline;
        return paragraphe?.GetValue(propriete);
    }

    private static void InsererColleAssaini(
        Controls.RichTextBox cible, PastePayload payload, PasteDecision decision,
        System.Collections.Generic.HashSet<string> formatsRefuses, int plafondTexte)
    {
        bool insere = false;
        if (decision.KeepXamlPackage && payload.XamlPackage != null
            && !formatsRefuses.Contains(DataFormats.XamlPackage))
        {
            insere = EssayerCharger(cible,
                new System.IO.MemoryStream(payload.XamlPackage),
                DataFormats.XamlPackage);
        }
        if (!insere && decision.KeepXaml && payload.Xaml != null
            && !formatsRefuses.Contains(DataFormats.Xaml))
        {
            // Jamais Selection.Load(Xaml) : TextRange.Xml charge avec le
            // lecteur XAML NON restrictif (_useRestrictiveXamlXmlReader
            // faux hors StickyNotes), alors que PasteXaml de WPF utilise
            // le lecteur restrictif. Le fragment est emballé en
            // XamlPackage minimal : LoadElement charge alors en
            // restrictif, comme le collage natif.
            System.IO.MemoryStream? paquet = CreerPaquetDepuisXaml(payload.Xaml);
            if (paquet != null)
            {
                insere = EssayerCharger(cible, paquet, DataFormats.XamlPackage);
            }
        }
        if (!insere && decision.KeepRtf && payload.Rtf != null
            && !formatsRefuses.Contains(DataFormats.Rtf))
        {
            // UTF-8 : StreamReader de TextRange.Load décode en
            // UTF-8, l'aller-retour rend la chaîne RTF exacte
            // (Latin1 corromprait les caractères > 127).
            insere = EssayerCharger(cible,
                new System.IO.MemoryStream(Encoding.UTF8.GetBytes(payload.Rtf)),
                DataFormats.Rtf);
        }
        if (!insere && decision.KeepUnicodeText && payload.UnicodeText != null
            && payload.UnicodeText.Length <= plafondTexte)
        {
            InsererTextePlainAssaini(cible, payload.UnicodeText);
            insere = true;
        }
        else if (!insere && decision.KeepText && payload.Text != null
            && payload.Text.Length <= plafondTexte)
        {
            InsererTextePlainAssaini(cible, payload.Text);
            insere = true;
        }
        if (!insere && decision.KeepBitmap && payload.Bitmap != null)
        {
            InsererImageCollee(cible, payload.Bitmap);
            return;
        }
        if (insere)
        {
            ClamperImagesPlage(cible.Selection.Start, cible.Selection.End);
            cible.CaretPosition = cible.Selection.End;
        }
    }

    // Paquet WPF minimal autour d'un fragment XAML (même
    // structure que WpfPayload.CreateWpfEntryPart : partie
    // /Xaml/Document.xaml, type application/vnd.ms-wpf.xaml+xml,
    // relation d'entrée du paquet). Sert uniquement à charger
    // le fragment par LoadElement (lecteur restrictif).
    private static System.IO.MemoryStream? CreerPaquetDepuisXaml(string xaml)
    {
        try
        {
            var flux = new System.IO.MemoryStream();
            using (System.IO.Packaging.Package package =
                System.IO.Packaging.Package.Open(
                    flux, System.IO.FileMode.Create, System.IO.FileAccess.ReadWrite))
            {
                var uriEntree = new Uri("/Xaml/Document.xaml", UriKind.Relative);
                System.IO.Packaging.PackagePart partie = package.CreatePart(
                    uriEntree, "application/vnd.ms-wpf.xaml+xml",
                    System.IO.Packaging.CompressionOption.Normal);
                package.CreateRelationship(
                    uriEntree, System.IO.Packaging.TargetMode.Internal,
                    "http://schemas.microsoft.com/wpf/2005/10/xaml/entry");
                using System.IO.Stream fluxPartie = partie.GetStream();
                byte[] octets = Encoding.UTF8.GetBytes(xaml);
                fluxPartie.Write(octets, 0, octets.Length);
            }
            flux.Position = 0;
            return flux;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static bool EssayerCharger(
        Controls.RichTextBox cible, System.IO.Stream flux, string format)
    {
        try
        {
            using (flux)
            {
                cible.Selection.Load(flux, format);
            }
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    // Borne la taille d'affichage des images d'une plage collée
    // : une image de quelques pixels peut s'afficher à des
    // millions de DIP (DPI mensonger, XAML Width géant) et geler
    // la mise en page malgré le plafond de pixels. Planifié
    // après le collage délégué (priorité Normal, avant le rendu)
    // ; les pointeurs capturés encadrent le contenu inséré. Un
    // échec (document remplacé entre-temps) laisse l'image telle
    // quelle.
    private static void PlanifierClampImages(
        Controls.RichTextBox cible, TextPointer debut, TextPointer fin)
    {
        cible.Dispatcher.BeginInvoke(
            System.Windows.Threading.DispatcherPriority.Normal,
            new Action(() => ClamperImagesPlage(debut, fin)));
    }

    private static void ClamperImagesPlage(TextPointer debut, TextPointer fin)
    {
        try
        {
            TextPointer? pointeur = debut.GetPositionAtOffset(0, LogicalDirection.Forward);
            while (pointeur != null && pointeur.CompareTo(fin) < 0)
            {
                if (pointeur.GetPointerContext(LogicalDirection.Forward)
                        == TextPointerContext.EmbeddedElement
                    && pointeur.GetAdjacentElement(LogicalDirection.Forward)
                        is Controls.Image image)
                {
                    ClamperImage(image);
                }
                pointeur = pointeur.GetNextContextPosition(LogicalDirection.Forward);
            }
        }
        catch (Exception)
        {
            // Plage périmée (document remplacé) : rien à borner.
        }
    }

    private static void ClamperImage(Controls.Image image)
    {
        double largeur = image.Width;
        double hauteur = image.Height;
        if (double.IsNaN(largeur)) largeur = image.Source?.Width ?? double.NaN;
        if (double.IsNaN(hauteur)) hauteur = image.Source?.Height ?? double.NaN;
        if (!Compat.EstFini(largeur) || !Compat.EstFini(hauteur)
            || largeur <= 0 || hauteur <= 0)
        {
            if (image.Source is BitmapSource bitmap)
            {
                largeur = bitmap.PixelWidth;
                hauteur = bitmap.PixelHeight;
            }
            else
            {
                return;
            }
        }
        double max = Math.Max(largeur, hauteur);
        if (max <= PastePolicy.MaxImageDip) return;
        double echelle = PastePolicy.MaxImageDip / max;
        image.Width = largeur * echelle;
        image.Height = hauteur * echelle;
    }

    private void Editeur_PreviewDragOver(object sender, DragEventArgs e)
    {
        if (_innerBox == null || sender != _innerBox) return;
        // TextBox imbriqué : son éditeur plain gère le dépôt
        // (plafond texte au Pasting). RichTextBox imbriqué : même
        // refus précoce que l'éditeur principal, sinon son
        // TextEditor efface la source d'un déplacement interne avant
        // le Pasting qui refuserait.
        TextBoxBase? imbriquee = BoiteImbriquee(e.OriginalSource, _innerBox);
        if (imbriquee != null && imbriquee is not Controls.RichTextBox) return;
        if (_innerBox.IsReadOnly
            || DecisionDepot(e.Data, complet: false).Action == PasteAction.Reject)
        {
            e.Effects = DragDropEffects.None;
            e.Handled = true;
        }
        // Sinon, le TextEditor pose Copy/Move et le dépôt est
        // assaini par InnerBox_Pasting (même politique) : la mise
        // en forme RTF et le déplacement interne survivent, seul
        // le XAML est retiré.
    }

    private void Editeur_PreviewDrop(object sender, DragEventArgs e)
    {
        if (_innerBox == null || sender != _innerBox) return;
        TextBoxBase? imbriquee = BoiteImbriquee(e.OriginalSource, _innerBox);
        if (imbriquee != null && imbriquee is not Controls.RichTextBox) return;
        PasteDecision decision = DecisionDepot(e.Data, complet: true,
            out PasteInput input, out PastePayload? payloadDepot);
        // Plafond d'instance au dépôt (SEC-40 A2/B,
        // 2026-12-06) : même refus avant le Drop que le
        // Pasting appliquerait — sans lui, un déplacement
        // interne refusé au Pasting perdrait le texte
        // déplacé (le TextEditor efface la sélection source
        // avant _DoPaste).
        long tenteDepot = -1;
        bool refusInstanceDepot = !_innerBox.IsReadOnly
            && decision.Action != PasteAction.Reject
            && payloadDepot != null
            && RefusPlafondInstance(payloadDepot,
                PastePolicy.PreferredFormat(decision), out tenteDepot,
                out _);
        if (refusInstanceDepot)
        {
            e.Effects = DragDropEffects.None;
            e.Handled = true;
            LeverPasteRefused(PasteRefusedReason.GlobalLimit,
                tenteDepot, MaxPasteTextChars, isDragDrop: true);
            return;
        }
        if (_innerBox.IsReadOnly || decision.Action == PasteAction.Reject)
        {
            // Refus avant le Drop du TextEditor : il efface la
            // sélection source d'un déplacement interne avant
            // _DoPaste, donc un refus décidé seulement au Pasting
            // perdrait le texte déplacé.
            e.Effects = DragDropEffects.None;
            e.Handled = true;
            // PasteRefused seulement pour un refus de plafond :
            // un éditeur en lecture seule refuse sans événement.
            // Au survol (PreviewDragOver), aucun événement non
            // plus : seul le dépôt tenté le lève, une fois.
            if (!_innerBox.IsReadOnly)
            {
                PasteRefusedReason raison = PastePolicy.RaisonRefus(
                    input, decision, AllowXamlPaste,
                    out long tente, out long capacite);
                LeverPasteRefused(raison, tente, capacite, isDragDrop: true);
            }
        }
    }

    // Décision de dépôt. Au survol (complet: false), présence
    // des formats seulement, sans matérialiser les données :
    // PreviewDragOver se répète à chaque mouvement de souris et
    // GetData sur un objet OLE à rendu différé forçait la source
    // à rendre un contenu géant (gel au simple survol, et
    // certaines sources refusent GetData avant le Drop). Le
    // refus précoce reste honnête pour les cas décidables sans
    // taille (XAML seul, format inconnu seul). Au Drop (complet:
    // true), lecture complète et fraîche : c'est elle qui
    // protège la sélection source d'un déplacement interne
    // refusé, sans cache périmé.
    private PasteDecision DecisionDepot(IDataObject? donnees, bool complet)
        => DecisionDepot(donnees, complet, out _, out _);

    private PasteDecision DecisionDepot(IDataObject? donnees, bool complet,
        out PasteInput input, out PastePayload? payload)
    {
        input = default;
        payload = null;
        if (donnees == null)
        {
            return PastePolicy.Decide(default, AllowXamlPaste);
        }
        try
        {
            if (complet)
            {
                input = LireCollage(donnees, AllowXamlPaste, out PastePayload charge);
                payload = charge;
            }
            else
            {
                input = LirePresence(donnees, AllowXamlPaste);
            }
            return PastePolicy.Decide(input, AllowXamlPaste);
        }
        catch (Exception)
        {
            // Échec fermé : dépôt refusé (curseur « interdit »).
            input = default;
            payload = null;
            return PastePolicy.Decide(default, AllowXamlPaste);
        }
    }

    // Sonde de dépôt au survol : PRÉSENCE des formats
    // seulement, aucun GetData (audit entrées hostiles
    // 2027-01-01, F03 — l'ancienne sonde matérialisait texte,
    // RTF, bitmap et XAML puis relançait trois balayages RTF
    // complets à chaque mouvement de souris, sans plafond de
    // longueur préalable : gel/OOM au simple survol d'un
    // contenu hostile, sans dépôt). Les tailles sont
    // provisoirement 0 (dans les plafonds) : le curseur dit
    // « déposable » dès qu'un format retenable est présent, et
    // la décision complète — tailles, plafonds, balayages RTF
    // — se prend une seule fois au Drop/Pasting
    // (LireCollage), avec refus + PasteRefused si le contenu
    // dépasse. Les cas décidables sans taille restent refusés
    // au survol : XAML seul sans AllowXamlPaste, format
    // inconnu seul, aucun format. Même patron que
    // EditeurBloc_PreviewDragOver.
    private static PasteInput LirePresence(IDataObject source, bool allowXamlPaste)
    {
        bool hasUnicode = EstPresent(source, DataFormats.UnicodeText);
        bool hasText = EstPresent(source, DataFormats.Text);
        bool hasRtf = EstPresent(source, DataFormats.Rtf);
        bool hasBitmap = EstPresent(source, DataFormats.Bitmap)
            || EstPresent(source, "DeviceIndependentBitmap")
            || EstPresent(source, "System.Drawing.Bitmap");
        bool hasXaml = EstPresent(source, DataFormats.Xaml);
        bool hasXamlPackage = EstPresent(source, DataFormats.XamlPackage);
        bool hasOther = AFormatsInconnus(source);
        _ = allowXamlPaste; // la politique (Decide) tranche

        return new PasteInput(
            hasUnicode, 0,
            hasText, 0,
            hasRtf, 0,
            hasBitmap, 0,
            hasXaml, 0,
            hasXamlPackage, 0,
            hasOther);
    }

    // Aperçu Markdown : lecture seule (IsReadOnly dans le
    // template), le TextEditor y refuse déjà collage et dépôt.
    // Aucun événement PasteRefused ici : refus de lecture seule,
    // pas de plafond (le champ de bloc, lui, lève l'événement
    // via EditeurBloc_Pasting).
    // Garde explicite en défense en profondeur : même restylé par
    // un consommateur, l'aperçu ne colle jamais ; seul le champ
    // d'édition de bloc (TextBox) reçoit du texte, borné par
    // EditeurBloc_Pasting.
    private void Apercu_Pasting(object sender, DataObjectPastingEventArgs e)
    {
        // Pasting bouillonne depuis le champ d'édition de bloc
        // (TextBox imbriqué) : son propre handler
        // (EditeurBloc_Pasting) borne le texte, on ne l'annule
        // pas ici.
        if (e.Source is TextBoxBase boite && boite != _previewBox
            && boite is not Controls.RichTextBox) return;
        e.CancelCommand();
    }

    private void Apercu_PreviewDragOver(object sender, DragEventArgs e)
    {
        if (_previewBox == null || sender != _previewBox) return;
        TextBoxBase? imbriquee = BoiteImbriquee(e.OriginalSource, _previewBox);
        if (imbriquee != null && imbriquee is not Controls.RichTextBox) return;
        e.Effects = DragDropEffects.None;
        e.Handled = true;
    }

    private void Apercu_PreviewDrop(object sender, DragEventArgs e)
    {
        if (_previewBox == null || sender != _previewBox) return;
        TextBoxBase? imbriquee = BoiteImbriquee(e.OriginalSource, _previewBox);
        if (imbriquee != null && imbriquee is not Controls.RichTextBox) return;
        e.Effects = DragDropEffects.None;
        e.Handled = true;
    }

    // Champ d'édition de bloc (TextBox) : il ne lit que les
    // formats texte (aucun XAML ne peut y être instancié), mais un
    // collage ou un dépôt géant y gèlerait l'aperçu : même
    // plafond de texte que l'éditeur principal.
    private void EditeurBloc_Pasting(object sender, DataObjectPastingEventArgs e)
    {
        // Déjà annulé en amont : ne pas re-refuser (même garde
        // que DescendantTexte_Pasting, re-vérification adverse
        // 2026-12-06).
        if (e.CommandCancelled) return;
        string? texte = LireTexteBrut(e.DataObject);
        RefusCollage refus;
        bool refuse = sender is Controls.TextBox champ
            ? CollagePlainRefuse(champ, texte, remplaceSelection: true, out refus)
            : RefusTexteBase(texte, out refus);
        if (refuse)
        {
            e.CancelCommand();
            LeverPasteRefused(refus, e.IsDragDrop);
        }
    }

    private void EditeurBloc_PreviewDragOver(object sender, DragEventArgs e)
    {
        // Présence seulement au survol : LireTexteBrut à chaque
        // mouvement de souris relisait le texte entier de la source
        // OLE. Le plafond de taille s'applique au Drop et au
        // Pasting, une seule fois.
        if (e.Data == null
            || (!EstPresent(e.Data, DataFormats.UnicodeText)
                && !EstPresent(e.Data, DataFormats.Text)))
        {
            e.Effects = DragDropEffects.None;
            e.Handled = true;
        }
    }

    private void EditeurBloc_PreviewDrop(object sender, DragEventArgs e)
    {
        string? texte = LireTexteBrut(e.Data);
        RefusCollage refus;
        bool refuse = sender is Controls.TextBox champ
            ? CollagePlainRefuse(champ, texte,
                remplaceSelection: EstDeplacementInterne(champ, e, texte), out refus)
            : RefusTexteBase(texte, out refus);
        if (refuse)
        {
            e.Effects = DragDropEffects.None;
            e.Handled = true;
            LeverPasteRefused(refus, isDragDrop: true);
        }
    }

    private static string? LireTexteBrut(IDataObject? source)
    {
        if (source == null) return null;
        try
        {
            if (source.GetDataPresent(DataFormats.UnicodeText)
                && source.GetData(DataFormats.UnicodeText) is string unicode)
            {
                return unicode;
            }
            if (source.GetDataPresent(DataFormats.Text)
                && source.GetData(DataFormats.Text) is string texte)
            {
                return texte;
            }
        }
        catch (Exception)
        {
            return null;
        }
        return null;
    }

    // TextBoxBase imbriqué visé par un dépôt (champ d'édition de
    // bloc dans l'aperçu, contrôle d'un Document externe), ou
    // null si le dépôt vise l'éditeur lui-même. Un TextBox
    // imbriqué gère son dépôt (texte borné) ; un RichTextBox
    // imbriqué reçoit les mêmes gardes que l'éditeur.
    private static TextBoxBase? BoiteImbriquee(object? source, TextBoxBase editeur)
    {
        DependencyObject? courant = source as DependencyObject;
        while (courant != null)
        {
            if (courant is TextBoxBase boite) return boite == editeur ? null : boite;
            courant = courant is Visual || courant is Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(courant)
                : LogicalTreeHelper.GetParent(courant);
        }
        return null;
    }

    // Lit un objet de collage/dépôt : présence des formats, puis
    // valeurs (une seule matérialisation par format, réutilisée
    // par ConstruireAssaini). Le XAML n'est lu que si l'hôte
    // l'autorise : refusé par défaut, son contenu n'est même pas
    // matérialisé. Toute lecture en échec laisse la taille à -1,
    // que la politique traite en refus du format.
    private static PasteInput LireCollage(
        IDataObject source, bool allowXamlPaste, out PastePayload payload)
    {
        payload = new PastePayload();

        bool hasUnicode = EstPresent(source, DataFormats.UnicodeText);
        bool hasText = EstPresent(source, DataFormats.Text);
        bool hasRtf = EstPresent(source, DataFormats.Rtf);
        bool hasBitmap = EstPresent(source, DataFormats.Bitmap)
            || EstPresent(source, "DeviceIndependentBitmap")
            || EstPresent(source, "System.Drawing.Bitmap");
        bool hasXaml = EstPresent(source, DataFormats.Xaml);
        bool hasXamlPackage = EstPresent(source, DataFormats.XamlPackage);
        bool hasOther = AFormatsInconnus(source);

        long unicodeChars = -1;
        if (hasUnicode)
        {
            payload.UnicodeText = LireDonnee(source, DataFormats.UnicodeText) as string;
            if (payload.UnicodeText != null) unicodeChars = payload.UnicodeText.Length;
        }
        long textChars = -1;
        if (hasText)
        {
            payload.Text = LireDonnee(source, DataFormats.Text) as string;
            if (payload.Text != null) textChars = payload.Text.Length;
        }
        long rtfChars = -1;
        if (hasRtf)
        {
            payload.Rtf = LireRtf(LireDonnee(source, DataFormats.Rtf));
            if (payload.Rtf != null
                && payload.Rtf.Length <= PastePolicy.MaxRtfChars)
            {
                // Gardes RTF : champ INCLUDEPICTURE (téléchargement distant
                // au collage) et images \pict hors plafond de pixels
                // refusent le RTF (rtfChars reste -1 : repli texte).
                // Dimensions d'affichage bornées ensuite.
                if (PastePolicy.RtfContientIncludePicture(payload.Rtf)
                    || !PastePolicy.RtfImagesDansPlafond(payload.Rtf)
                    || (!allowXamlPaste && RtfContientObjet(payload.Rtf)))
                {
                    payload.Rtf = null;
                }
                else
                {
                    payload.Rtf = PastePolicy.ClamperDimensionsRtf(payload.Rtf);
                }
            }
            if (payload.Rtf != null) rtfChars = payload.Rtf.Length;
        }
        long bitmapPixels = -1;
        if (hasBitmap)
        {
            // Lecture robuste : selon la source, le
            // presse-papiers livre l'image en BitmapSource, en
            // DIB, ou en System.Drawing.Bitmap (presse-papiers
            // natif : formats [Bitmap, System.Drawing.Bitmap] au
            // journal SEC-23 — GetData("Bitmap") non générique
            // rend alors un Bitmap GDI, pas un BitmapSource, et
            // DataObject.GetImage fait le même cast : les deux
            // rendaient null et l'image légitime était refusée).
            // On convertit donc aussi le Bitmap GDI (par
            // réflexion, sans référence compile-time à
            // System.Drawing : encodage PNG en mémoire, plafond
            // de pixels vérifié AVANT conversion).
            payload.Bitmap = ConvertirEnBitmapSource(LireDonnee(source, DataFormats.Bitmap))
                ?? ConvertirEnBitmapSource(LireDonnee(source, "DeviceIndependentBitmap"))
                ?? ConvertirEnBitmapSource(LireDonnee(source, "System.Drawing.Bitmap"));
            if (payload.Bitmap == null && source is DataObject objetImage)
            {
                try { payload.Bitmap = objetImage.GetImage(); }
                catch (Exception) { payload.Bitmap = null; }
            }
            if (payload.Bitmap != null)
            {
                // Garde : une BitmapSource illisible (InteropBitmap
                // dont le HBITMAP a disparu) ne doit pas faire
                // échouer tout le collage — taille inconnue (-1),
                // la politique refuse le format (échec fermé par
                // format, comme les autres lectures).
                try
                {
                    bitmapPixels = (long)payload.Bitmap.PixelWidth
                        * payload.Bitmap.PixelHeight;
                }
                catch (Exception)
                {
                    payload.Bitmap = null;
                    bitmapPixels = -1;
                }
            }
        }
        long xamlChars = -1;
        if (hasXaml && allowXamlPaste)
        {
            payload.Xaml = LireDonnee(source, DataFormats.Xaml) as string;
            if (payload.Xaml != null) xamlChars = payload.Xaml.Length;
        }
        long xamlPackageBytes = -1;
        if (hasXamlPackage && allowXamlPaste)
        {
            payload.XamlPackage = LireXamlPackage(
                LireDonnee(source, DataFormats.XamlPackage), out xamlPackageBytes);
            if (payload.XamlPackage != null
                && !PaquetXamlDansPlafonds(payload.XamlPackage))
            {
                // Zip bomb OPC ou partie XAML décompressée géante : format
                // refusé.
                payload.XamlPackage = null;
                xamlPackageBytes = -1;
            }
        }

        return new PasteInput(
            hasUnicode, unicodeChars,
            hasText, textChars,
            hasRtf, rtfChars,
            hasBitmap, bitmapPixels,
            hasXaml, xamlChars,
            hasXamlPackage, xamlPackageBytes,
            hasOther);
    }

    private static bool EstPresent(IDataObject source, string format)
    {
        try
        {
            return source.GetDataPresent(format);
        }
        catch (Exception)
        {
            // Échec fermé : format supposé présent, sa taille
            // restera inconnue et la politique le refusera.
            return true;
        }
    }

    private static object? LireDonnee(IDataObject source, string format)
    {
        try
        {
            return source.GetData(format);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static bool AFormatsInconnus(IDataObject source)
    {
        try
        {
            // Énumération bornée : un objet hostile qui rend
            // des millions de noms de formats ne doit pas faire
            // payer la liste entière à chaque DragOver — au-delà
            // de 256 formats, « inconnu présent » (reconstruction
            // forcée, échec fermé).
            int comptes = 0;
            foreach (string format in source.GetFormats(false))
            {
                if (++comptes > 256) return true;
                if (!EstFormatConnu(format)) return true;
            }
            return false;
        }
        catch (Exception)
        {
            // Échec fermé : reconstruction forcée.
            return true;
        }
    }

    // Convertit une donnée image du presse-papiers en
    // BitmapSource : BitmapSource tel quel ; System.Drawing
    // .Bitmap/.Image par réflexion (Save PNG en mémoire puis
    // BitmapImage OnLoad gelée). Le plafond de pixels est
    // vérifié sur Width/Height avant toute conversion (une
    // image géante ne doit pas coûter un encodage). Échec
    // fermé : null, la politique refusera le format.
    private static BitmapSource? ConvertirEnBitmapSource(object? donnee)
    {
        if (donnee is BitmapSource source) return source;
        if (donnee == null) return null;
        Type type = donnee.GetType();
        if (type.FullName != "System.Drawing.Bitmap"
            && type.FullName != "System.Drawing.Image")
            return null;
        try
        {
            int largeur = (int)(type.GetProperty("Width")?.GetValue(donnee) ?? 0);
            int hauteur = (int)(type.GetProperty("Height")?.GetValue(donnee) ?? 0);
            if (largeur <= 0 || hauteur <= 0
                || (long)largeur * hauteur > PastePolicy.MaxImagePixels)
                return null;
            Type? typeFormat = type.Assembly.GetType("System.Drawing.Imaging.ImageFormat");
            object? png = typeFormat?.GetProperty("Png")?.GetValue(null);
            var sauver = type.GetMethod("Save",
                new[] { typeof(System.IO.Stream), typeFormat! });
            if (png == null || sauver == null) return null;
            using var flux = new System.IO.MemoryStream();
            sauver.Invoke(donnee, new[] { flux, png });
            flux.Position = 0;
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = flux;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static bool EstFormatConnu(string format)
        => string.Equals(format, DataFormats.UnicodeText, StringComparison.OrdinalIgnoreCase)
            || string.Equals(format, DataFormats.Text, StringComparison.OrdinalIgnoreCase)
            || string.Equals(format, DataFormats.Rtf, StringComparison.OrdinalIgnoreCase)
            || string.Equals(format, DataFormats.Bitmap, StringComparison.OrdinalIgnoreCase)
            || string.Equals(format, "DeviceIndependentBitmap", StringComparison.OrdinalIgnoreCase)
            || string.Equals(format, "System.Drawing.Bitmap", StringComparison.OrdinalIgnoreCase)
            || string.Equals(format, DataFormats.Xaml, StringComparison.OrdinalIgnoreCase)
            || string.Equals(format, DataFormats.XamlPackage, StringComparison.OrdinalIgnoreCase);

    // RTF lu en chaîne : le presse-papiers WPF le livre en
    // chaîne ; un flux ou des octets sont décodés en Latin1
    // (bijection octet <-> caractère : le RTF échappe tout
    // non-ASCII en \'xx ou \u, aucun octet ne se perd).
    // Objet OLE RTF (audit 2026-12-05, équipe 3 ; décision
    // D2, 2026-12-05) : hors mode AllowXamlPaste, un RTF
    // contenant \object est refusé comme format (repli texte
    // gardé). Le \wmetafile, lui, passe : ses dimensions
    // sont bornées par le plafond pixels (en-tête placeable
    // lu par RtfImagesDansPlafond) — refuser les deux
    // cassait la copie d'image Word/WPF via RTF.
    // Balayage des mots de contrôle (\'xx et symboles ignorés),
    // pas du texte : un \object littéral dans le texte ne
    // déclenche pas la garde.
    private static bool RtfContientObjet(string rtf)
    {
        for (int i = 0; i < rtf.Length; i++)
        {
            if (rtf[i] != '\\') continue;
            if (i + 1 >= rtf.Length) break;
            char suivant = rtf[i + 1];
            if (suivant == '\'')
            {
                i += 3; // 'xx : deux chiffres hexadécimaux
                continue;
            }
            if (!char.IsLetter(suivant)) { i++; continue; }
            int debutMot = i + 1;
            int finMot = debutMot;
            while (finMot < rtf.Length && char.IsLetter(rtf[finMot])) finMot++;
            string mot = rtf[debutMot..finMot];
            if (mot == "object") return true;
            i = finMot - 1;
        }
        return false;
    }

    private static string? LireRtf(object? donnee)
    {
        if (donnee is string texte) return texte;
        if (donnee is byte[] octets) return Compat.Latin1.GetString(octets);
        if (donnee is System.IO.Stream flux)
        {
            byte[]? lu = LireFluxBorne(flux, PastePolicy.MaxRtfChars + 1);
            return lu == null ? null : Compat.Latin1.GetString(lu);
        }
        return null;
    }

    private static byte[]? LireXamlPackage(object? donnee, out long octets)
    {
        octets = -1;
        if (donnee is byte[] tableau)
        {
            octets = tableau.Length;
            return tableau.Length <= PastePolicy.MaxXamlChars ? tableau : null;
        }
        if (donnee is System.IO.Stream flux)
        {
            if (flux.CanSeek && flux.Length > PastePolicy.MaxXamlChars)
            {
                octets = flux.Length;
                return null;
            }
            byte[]? lu = LireFluxBorne(flux, PastePolicy.MaxXamlChars + 1);
            if (lu == null) return null;
            octets = lu.Length;
            return lu.Length <= PastePolicy.MaxXamlChars ? lu : null;
        }
        return null;
    }

    // Paquet XAML dans les plafonds décompressés : le plafond de
    // 20 000 000 borne le paquet compressé, pas le contenu OPC
    // décompressé (zip bomb : le lecteur XAML et WIC
    // décompresseraient des gigaoctets). Total décompressé borné
    // (MaxXamlPackageDecompressedBytes) et partie XAML bornée à
    // MaxXamlChars octets, comptés en flux avec arrêt dès le
    // dépassement. Paquet illisible : refus (échec fermé).
    private static bool PaquetXamlDansPlafonds(byte[] paquet)
    {
        try
        {
            using var flux = new System.IO.MemoryStream(paquet);
            using System.IO.Packaging.Package package =
                System.IO.Packaging.Package.Open(
                    flux, System.IO.FileMode.Open, System.IO.FileAccess.Read);
            byte[] tampon = new byte[81920];
            long total = 0;
            foreach (System.IO.Packaging.PackagePart partie in package.GetParts())
            {
                long taillePartie = 0;
                using (System.IO.Stream fluxPartie = partie.GetStream())
                {
                    int lu;
                    while ((lu = fluxPartie.Read(tampon, 0, tampon.Length)) > 0)
                    {
                        taillePartie += lu;
                        total += lu;
                        if (total > PastePolicy.MaxXamlPackageDecompressedBytes)
                            return false;
                    }
                }
                bool partieXaml = partie.Uri.OriginalString.EndsWith(
                        ".xaml", StringComparison.OrdinalIgnoreCase)
                    || (partie.ContentType != null
                        && (Compat.Contient(partie.ContentType,
                                "xaml", StringComparison.OrdinalIgnoreCase)
                            || Compat.Contient(partie.ContentType,
                                "x+xml", StringComparison.OrdinalIgnoreCase)));
                if (partieXaml && taillePartie > PastePolicy.MaxXamlChars)
                    return false;
            }
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    // Lit au plus maxOctets d'un flux (plafond + 1 suffit à
    // prouver le dépassement sans matérialiser un flux géant).
    // La position d'un flux seekable est restaurée : LireCollage
    // est appelé au Drop puis au Pasting sur le même objet — un
    // flux consommé sans restauration rendait un paquet vide à
    // la seconde lecture.
    private static byte[]? LireFluxBorne(System.IO.Stream flux, int maxOctets)
    {
        long positionInitiale = 0;
        bool restaurer = false;
        try
        {
            if (flux.CanSeek)
            {
                positionInitiale = flux.Position;
                restaurer = true;
            }
            using var memoire = new System.IO.MemoryStream();
            byte[] tampon = new byte[81920];
            int lu;
            while (memoire.Length < maxOctets
                && (lu = flux.Read(
                    tampon, 0,
                    (int)Math.Min(tampon.Length, maxOctets - memoire.Length))) > 0)
            {
                memoire.Write(tampon, 0, lu);
            }
            return memoire.ToArray();
        }
        catch (Exception)
        {
            return null;
        }
        finally
        {
            if (restaurer)
            {
                try { flux.Position = positionInitiale; }
                catch (Exception) { /* flux fermé par la source */ }
            }
        }
    }

    // Objet assaini : seuls les formats retenus sont copiés, rien
    // d'autre ne transite (c'est ce qui ferme les alias XAML et
    // les formats applicatifs inconnus).
    // Insère l'image collée à la place de la sélection, comme
    // le ferait le TextEditor de base (InlineUIContainer avec
    // une Image à la taille DIP naturelle), dans un seul bloc
    // d'annulation. Le curseur finit après l'image.
    private static void InsererImageCollee(
        Controls.RichTextBox cible, BitmapSource bitmap)
    {
        var image = new Controls.Image
        {
            Source = bitmap,
            Width = bitmap.Width,
            Height = bitmap.Height
        };
        // Taille d'affichage bornée : un DPI mensonger (DIB à 1
        // pels/mètre) donne une Width de millions de DIP malgré le
        // plafond de pixels.
        ClamperImage(image);
        cible.BeginChange();
        try
        {
            if (!cible.Selection.IsEmpty)
                cible.Selection.Text = string.Empty;
            var conteneur = new InlineUIContainer(image, cible.CaretPosition);
            cible.CaretPosition = conteneur.ElementEnd;
        }
        finally
        {
            cible.EndChange();
        }
    }

    private static DataObject ConstruireAssaini(PastePayload payload, PasteDecision decision)
    {
        var data = new DataObject();
        if (decision.KeepXamlPackage && payload.XamlPackage != null)
        {
            data.SetData(DataFormats.XamlPackage, new System.IO.MemoryStream(payload.XamlPackage));
        }
        if (decision.KeepXaml && payload.Xaml != null)
        {
            data.SetData(DataFormats.Xaml, payload.Xaml);
        }
        if (decision.KeepRtf && payload.Rtf != null)
        {
            data.SetData(DataFormats.Rtf, payload.Rtf);
        }
        if (decision.KeepBitmap && payload.Bitmap != null)
        {
            data.SetData(DataFormats.Bitmap, payload.Bitmap);
        }
        if (decision.KeepUnicodeText && payload.UnicodeText != null)
        {
            data.SetData(DataFormats.UnicodeText, payload.UnicodeText);
        }
        if (decision.KeepText && payload.Text != null)
        {
            data.SetData(DataFormats.Text, payload.Text);
        }
        return data;
    }

    #endregion

    #region Barre d'outils (parties du template, commandes, hamburger)

    private static readonly double[] TaillesPolice =
        { 8, 9, 10, 11, 12, 14, 16, 18, 20, 24, 28, 32, 36, 48, 72 };

    // Câble les parties de la barre du template courant :
    // boutons, combos, séparateurs et icônes sont déclarés dans
    // RichTextBoxCustom.xaml (PART_*) ; ici on pose ce qui reste
    // dynamique — ItemsSource des combos (polices du système),
    // handlers, popups (construites une fois, voir
    // CreerPopupsBarre), placement initial et rafraîchissements
    // d'état. Appelé dans OnApplyTemplate, à l'endroit exact où
    // l'ancienne construction en code était appelée (document
    // synchronisé, avant RefreshStatusBar), avec les mêmes
    // rafraîchissements dans le même ordre. Une partie absente
    // du template consommateur donne un champ null : tous les
    // usages gardent le null (états, infobulles, débordement),
    // le bouton manquant est simplement absent de la barre.
    private void BrancherBarreOutils()
    {
        // Bascule Source/Aperçu : visible dès que l'aperçu est
        // actif (posé en XAML avant le chargement) et ensuite
        // pour toujours (voir _basculeMarkdownVisible).
        if (MarkdownPreview) _basculeMarkdownVisible = true;

        CollecterItemsBarre();

        // Police : toutes les polices du système, triées par nom.
        // MaxDropDownHeight : la liste est bornée, avec sa propre
        // barre de défilement (déclaré en XAML). ItemsSource posé
        // avant le branchement des handlers (même ordre que
        // l'ancienne construction : poser ItemsSource ne doit pas
        // déclencher SelectionChanged).
        if (_comboPolice != null)
        {
            _comboPolice.ItemsSource =
                Fonts.SystemFontFamilies.OrderBy(f => f.Source).ToList();
            _comboPolice.SelectionChanged += ComboPolice_SelectionChanged;
            _comboPolice.DropDownOpened += Combo_DropDownOpened;
            _comboPolice.DropDownClosed += Combo_DropDownClosed;
            _comboPolice.PreviewMouseLeftButtonDown += Combo_CapturePlage;
            _comboPolice.GotKeyboardFocus += Combo_CapturePlage;
        }

        // Taille : liste + saisie libre (IsEditable déclaré en XAML).
        if (_comboTaille != null)
        {
            _comboTaille.ItemsSource = TaillesPolice.ToList();
            _comboTaille.SelectionChanged += ComboTaille_SelectionChanged;
            _comboTaille.LostFocus += ComboTaille_LostFocus;
            _comboTaille.DropDownOpened += Combo_DropDownOpened;
            _comboTaille.DropDownClosed += Combo_DropDownClosed;
            _comboTaille.PreviewMouseLeftButtonDown += Combo_CapturePlage;
            _comboTaille.GotKeyboardFocus += Combo_CapturePlage;
            _comboTaille.PreviewKeyDown += ComboTaille_PreviewKeyDown;
            // Champ éditable borné : une taille de police tient en 10
            // caractères ; le collage y est filtré par MaxLength en plus
            // du plafond Pasting.
            try
            {
                _comboTaille.ApplyTemplate();
                if (_comboTaille.Template.FindName(
                        "PART_EditableTextBox", _comboTaille) is Controls.TextBox champTaille)
                {
                    champTaille.MaxLength = 10;
                }
            }
            catch (Exception)
            {
                // Template consommateur sans champ éditable :
                // le plafond Pasting du contrôle reste la garde.
            }
        }

        if (_btnGras != null) _btnGras.Click += BtnGras_Click;
        if (_btnItalique != null) _btnItalique.Click += BtnItalique_Click;
        if (_btnSouligne != null) _btnSouligne.Click += BtnSouligne_Click;
        if (_btnBarre != null) _btnBarre.Click += BtnBarre_Click;
        if (_btnCouleurTexte != null)
        {
            _btnCouleurTexte.Click += BtnCouleurTexte_Click;
            _btnCouleurTexte.PreviewMouseLeftButtonDown += BoutonCouleur_PreviewMouseLeftButtonDown;
            _btnCouleurTexte.PreviewMouseLeftButtonUp += BoutonCouleur_PreviewMouseLeftButtonUp;
        }
        if (_btnSurligneur != null)
        {
            _btnSurligneur.Click += BtnSurligneur_Click;
            _btnSurligneur.PreviewMouseLeftButtonDown += BoutonCouleur_PreviewMouseLeftButtonDown;
            _btnSurligneur.PreviewMouseLeftButtonUp += BoutonCouleur_PreviewMouseLeftButtonUp;
        }
        if (_btnAlignGauche != null) _btnAlignGauche.Click += BtnAlignGauche_Click;
        if (_btnAlignCentre != null) _btnAlignCentre.Click += BtnAlignCentre_Click;
        if (_btnAlignDroite != null) _btnAlignDroite.Click += BtnAlignDroite_Click;
        if (_btnAlignJustifie != null) _btnAlignJustifie.Click += BtnAlignJustifie_Click;
        if (_btnPuces != null) _btnPuces.Click += BtnPuces_Click;
        if (_btnNumeros != null) _btnNumeros.Click += BtnNumeros_Click;
        if (_btnAnnuler != null) _btnAnnuler.Click += BtnAnnuler_Click;
        if (_btnRetablir != null) _btnRetablir.Click += BtnRetablir_Click;
        if (_btnEffacer != null) _btnEffacer.Click += BtnEffacer_Click;
        if (_btnRecherche != null) _btnRecherche.Click += BtnRecherche_Click;
        if (_btnBasculeApercu != null) _btnBasculeApercu.Click += BtnBasculeApercu_Click;

        // Bascules via UIA (correctif 2026-12-04) : le Toggle()
        // d'automatisation appelle OnToggle (Checked/Unchecked)
        // sans lever Click — les lecteurs d'écran basculaient
        // l'état sans appliquer le formatage. Checked/Unchecked
        // planifient l'action en différé ; le Click souris/clavier
        // marque son passage et annule le différé (pas de double
        // application). PoserCoche passe sous _majBarre : ignoré.
        BrancherBasculeUIA(_btnGras);
        BrancherBasculeUIA(_btnItalique);
        BrancherBasculeUIA(_btnSouligne);
        BrancherBasculeUIA(_btnBarre);
        BrancherBasculeUIA(_btnSurligneur);
        BrancherBasculeUIA(_btnAlignGauche);
        BrancherBasculeUIA(_btnAlignCentre);
        BrancherBasculeUIA(_btnAlignDroite);
        BrancherBasculeUIA(_btnAlignJustifie);
        BrancherBasculeUIA(_btnPuces);
        BrancherBasculeUIA(_btnNumeros);
        BrancherBasculeUIA(_btnBasculeApercu);

        CreerPopupsBarre();

        // Placement initial : les parties sont déjà enfants du
        // panneau (template frais), dans l'ordre déclaré ; on pose
        // l'alignement et la visibilité comme l'ancienne
        // construction, puis le débordement remesurera au Loaded.
        // Bascule Source/Aperçu : hors mode Markdown, elle reste
        // cachée et hors des panneaux (RefreshDebordement la
        // ré-épingle dès que le mode Markdown est actif).
        foreach (FrameworkElement item in _barreItems)
        {
            item.HorizontalAlignment = HorizontalAlignment.Left;
            if (item == _btnBasculeApercu && !_basculeMarkdownVisible)
            {
                _toolbarPanel?.Children.Remove(item);
                item.Visibility = Visibility.Collapsed;
                continue;
            }
            item.Visibility = Visibility.Visible;
        }
        if (_toolbarPanel != null) _toolbarPanel.SizeChanged += PanneauBarre_SizeChanged;

        _barreBranchee = true;
        AppliquerStylesBarre();
        RefreshBarreOutils();
        RefreshEtatModeAffichage();
        RefreshTextesBarreOutils();
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(RefreshDebordement));
    }

    private bool _refreshDebordementPlanifie;

    // Le SizeChanged part pendant l'Arrange : déplacer des
    // enfants entre panneaux à ce moment invalide le layout
    // en cours, LayoutManager reboucle (153 itérations puis
    // requeue Background) et les messages livrés pendant le
    // DisableProcessing lèvent « Dispatcher processing has
    // been suspended » en boucle (gel L5F-04, round 5). Le
    // placement est donc différé hors passage de layout,
    // coalescé : un seul RefreshDebordement par cycle.
    private void PlanifierRefreshDebordement()
    {
        if (_refreshDebordementPlanifie) return;
        _refreshDebordementPlanifie = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
        {
            _refreshDebordementPlanifie = false;
            RefreshDebordement();
        }));
    }

    private void PanneauBarre_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        // Placement horizontal seulement (gel L5F-04 round 2) :
        // un changement de hauteur seul (police, contenu) ne
        // change aucun placement et ne doit pas re-planifier un
        // refresh — chaque refresh re-salit le layout.
        if (!e.WidthChanged) return;
        PlanifierRefreshDebordement();
    }

    // Décâble les parties du template précédent avant de les
    // remplacer (réapplication du template) : les anciennes
    // instances sont abandonnées avec l'ancien arbre, mais on
    // se désabonne explicitement, comme pour _innerBox et
    // _hamburgerBtn, pour qu'aucun handler ne survive à son
    // instance. Les popups, elles, survivent (voir
    // CreerPopupsBarre) : leurs handlers restent branchés.
    private void DesabonnerBarreOutils()
    {
        // Listes déroulantes de l'ancien template : leurs
        // ScrollViewer ne doivent pas garder le handler molette ni
        // bloquer le ré-attachement des nouvelles combos.
        foreach (ScrollViewer scroll in _moletteListesAttachee)
            scroll.PreviewMouseWheel -= ListeDeroulante_PreviewMouseWheel;
        _moletteListesAttachee.Clear();
        if (_toolbarPanel != null) _toolbarPanel.SizeChanged -= PanneauBarre_SizeChanged;
        if (_comboPolice != null)
        {
            _comboPolice.SelectionChanged -= ComboPolice_SelectionChanged;
            _comboPolice.DropDownOpened -= Combo_DropDownOpened;
            _comboPolice.DropDownClosed -= Combo_DropDownClosed;
            _comboPolice.PreviewMouseLeftButtonDown -= Combo_CapturePlage;
            _comboPolice.GotKeyboardFocus -= Combo_CapturePlage;
        }
        if (_comboTaille != null)
        {
            _comboTaille.SelectionChanged -= ComboTaille_SelectionChanged;
            _comboTaille.LostFocus -= ComboTaille_LostFocus;
            _comboTaille.DropDownOpened -= Combo_DropDownOpened;
            _comboTaille.DropDownClosed -= Combo_DropDownClosed;
            _comboTaille.PreviewMouseLeftButtonDown -= Combo_CapturePlage;
            _comboTaille.GotKeyboardFocus -= Combo_CapturePlage;
            _comboTaille.PreviewKeyDown -= ComboTaille_PreviewKeyDown;
        }
        if (_btnGras != null) _btnGras.Click -= BtnGras_Click;
        if (_btnItalique != null) _btnItalique.Click -= BtnItalique_Click;
        if (_btnSouligne != null) _btnSouligne.Click -= BtnSouligne_Click;
        if (_btnBarre != null) _btnBarre.Click -= BtnBarre_Click;
        if (_btnCouleurTexte != null)
        {
            _btnCouleurTexte.Click -= BtnCouleurTexte_Click;
            _btnCouleurTexte.PreviewMouseLeftButtonDown -= BoutonCouleur_PreviewMouseLeftButtonDown;
            _btnCouleurTexte.PreviewMouseLeftButtonUp -= BoutonCouleur_PreviewMouseLeftButtonUp;
        }
        if (_btnSurligneur != null)
        {
            _btnSurligneur.Click -= BtnSurligneur_Click;
            _btnSurligneur.PreviewMouseLeftButtonDown -= BoutonCouleur_PreviewMouseLeftButtonDown;
            _btnSurligneur.PreviewMouseLeftButtonUp -= BoutonCouleur_PreviewMouseLeftButtonUp;
        }
        if (_btnAlignGauche != null) _btnAlignGauche.Click -= BtnAlignGauche_Click;
        if (_btnAlignCentre != null) _btnAlignCentre.Click -= BtnAlignCentre_Click;
        if (_btnAlignDroite != null) _btnAlignDroite.Click -= BtnAlignDroite_Click;
        if (_btnAlignJustifie != null) _btnAlignJustifie.Click -= BtnAlignJustifie_Click;
        if (_btnPuces != null) _btnPuces.Click -= BtnPuces_Click;
        if (_btnNumeros != null) _btnNumeros.Click -= BtnNumeros_Click;
        if (_btnAnnuler != null) _btnAnnuler.Click -= BtnAnnuler_Click;
        if (_btnRetablir != null) _btnRetablir.Click -= BtnRetablir_Click;
        if (_btnEffacer != null) _btnEffacer.Click -= BtnEffacer_Click;
        if (_btnRecherche != null) _btnRecherche.Click -= BtnRecherche_Click;
        if (_btnBasculeApercu != null) _btnBasculeApercu.Click -= BtnBasculeApercu_Click;
        DecablerBasculeUIA(_btnGras);
        DecablerBasculeUIA(_btnItalique);
        DecablerBasculeUIA(_btnSouligne);
        DecablerBasculeUIA(_btnBarre);
        DecablerBasculeUIA(_btnSurligneur);
        DecablerBasculeUIA(_btnAlignGauche);
        DecablerBasculeUIA(_btnAlignCentre);
        DecablerBasculeUIA(_btnAlignDroite);
        DecablerBasculeUIA(_btnAlignJustifie);
        DecablerBasculeUIA(_btnPuces);
        DecablerBasculeUIA(_btnNumeros);
        DecablerBasculeUIA(_btnBasculeApercu);
    }

    // Les 19 parties interactives de la barre (2 combos +
    // 17 boutons), nullables : une partie absente du template
    // consommateur vaut null.
    private FrameworkElement?[] PartiesBarre() => new FrameworkElement?[]
    {
        _comboPolice, _comboTaille,
        _btnGras, _btnItalique, _btnSouligne, _btnBarre,
        _btnCouleurTexte, _btnSurligneur,
        _btnAlignGauche, _btnAlignCentre, _btnAlignDroite, _btnAlignJustifie,
        _btnPuces, _btnNumeros,
        _btnAnnuler, _btnRetablir, _btnEffacer,
        _btnRecherche, _btnBasculeApercu
    };

    // Collecte les éléments gérés de la barre : les parties
    // PART_* reconnues qui sont enfants directs de
    // PART_ToolbarPanel, dans l'ordre déclaré du template
    // (l'ordre du panneau à l'application du template). Le
    // débordement déplace ces éléments, et eux seuls, entre le
    // panneau et le menu hamburger ; un élément étranger
    // déclaré dans le panneau par un template consommateur
    // n'est ni déplacé ni retiré (sa largeur n'est pas mesurée
    // par le débordement : elle reste à la charge du
    // consommateur). Une partie déclarée hors du panneau est
    // câblée (handlers, états, infobulles) mais hors
    // débordement et hors activation par mode d'affichage.
    private void CollecterItemsBarre()
    {
        _barreItems.Clear();
        _ordrePanneau.Clear();
        _separateurs.Clear();
        _debordementCle = null;
        _debordementLargeur = double.NaN;
        _largeursBarreCache.Clear();
        _debordementCompteur = 0;
        _debordementFenetreLargeur = double.NaN;
        _debordementGele = false;
        _debordementLargeurGelee = double.NaN;
        var separateurs = new HashSet<FrameworkElement>();
        for (int i = 1; i <= 7; i++)
        {
            if (GetTemplateChild($"PART_Separateur{i}") is Border separateur)
                separateurs.Add(separateur);
        }
        if (_toolbarPanel == null) return;
        var reconnus = new HashSet<FrameworkElement>(separateurs);
        foreach (FrameworkElement? partie in PartiesBarre())
        {
            if (partie != null) reconnus.Add(partie);
        }
        foreach (UIElement enfant in _toolbarPanel.Children)
        {
            _ordrePanneau.Add(enfant);
            if (enfant is FrameworkElement element && reconnus.Contains(element))
            {
                _barreItems.Add(element);
                if (separateurs.Contains(element)) _separateurs.Add(element);
            }
        }
    }

    // Popups de la barre (recherche, couleur du texte,
    // surligneur) : construites en code, une seule fois, et
    // conservées d'une réapplication du template à l'autre
    // (état du picker, texte de recherche). Frontière du lot
    // 5F : leur contenu (ColorPickerCustom, champ de
    // recherche) et leurs règles d'ouverture/fermeture
    // (StaysOpen, focus différé, finalisation à la fermeture)
    // restent en code ; seul leur ancrage suit les parties
    // (CiblePopup repose la cible à chaque ouverture, comme
    // avant). À la réapplication, on repose la cible initiale
    // sur la nouvelle instance du bouton.
    private void CreerPopupsBarre()
    {
        if (!_popupsBarreCreees)
        {
            // Popup de recherche.
            CreerPopupRecherche();

            // Popups de couleur (ColorPickerCustom de la librairie, règle 8 de Samuel).
            _popupCouleurTexte = CreerPopupCouleur(
                _btnCouleurTexte, Media.Colors.Black,
                c => AppliquerCouleurTexte(c), out _pickerCouleurTexte);
            _popupSurligneur = CreerPopupCouleur(
                _btnSurligneur, Media.Colors.Yellow,
                c => AppliquerSurligneur(c), out _pickerSurligneur);
            _popupsBarreCreees = true;
            return;
        }
        if (_popupRecherche != null) _popupRecherche.PlacementTarget = _btnRecherche;
        if (_popupCouleurTexte != null) _popupCouleurTexte.PlacementTarget = _btnCouleurTexte;
        if (_popupSurligneur != null) _popupSurligneur.PlacementTarget = _btnSurligneur;
    }

    // Handlers des boutons de la barre : mêmes corps que les
    // anciennes lambdas de construction, en méthodes nommées
    // pour pouvoir se désabonner à la réapplication du template.
    // Vrai Click (souris ou clavier) sur un bouton bascule :
    // ToggleButton.OnClick lève Checked/Unchecked (OnToggle)
    // AVANT Click (sources WPF, ToggleButton.cs) — le Click
    // décrémente donc le compteur différé de SON bouton :
    // l'action de ce Click est déjà appliquée en synchrone par
    // son handler Btn*_Click. L'ancien marqueur unique
    // _basculeClicRecu était écrasé par le second bouton cliqué
    // dans la même frame Render : le différé du premier bouton
    // réappliquait sa bascule et annulait son clic. Le décrément
    // par bouton garde la parité exacte dans tous les
    // entrelacements clic/UIA.

    private void BrancherBasculeUIA(Controls.Primitives.ToggleButton? bouton)
    {
        if (bouton == null) return;
        bouton.Checked += Bascule_CheckedUnchecked;
        bouton.Unchecked += Bascule_CheckedUnchecked;
        bouton.Click += Bascule_ClickMarqueur;
    }

    private void DecablerBasculeUIA(Controls.Primitives.ToggleButton? bouton)
    {
        if (bouton == null) return;
        bouton.Checked -= Bascule_CheckedUnchecked;
        bouton.Unchecked -= Bascule_CheckedUnchecked;
        bouton.Click -= Bascule_ClickMarqueur;
    }

    private void Bascule_ClickMarqueur(object sender, RoutedEventArgs e)
    {
        if (sender is Controls.Primitives.ToggleButton bouton
            && _basculesEnAttente.TryGetValue(bouton, out int n) && n > 0)
            _basculesEnAttente[bouton] = n - 1;
    }

    // Bascules UIA en attente par bouton (coalescence,
    // optimisation 2026-12-04, TXT-10) : chaque Checked/Unchecked
    // planifiait son propre callback Render — 1 800 callbacks
    // pour 200 rondes de martelage, chacun appliquant la mise
    // en forme et levant TextChanged. On compte les bascules en
    // attente par bouton et on n'exécute que la parité (les
    // bascules sont des inversions : deux = retour à l'état
    // initial, aucun rendu intermédiaire n'a lieu entre elles
    // puisque tout se joue avant le prochain Render). Les
    // alignements, idempotents, s'appliquent une fois. Un
    // vrai Click décrémente le compte de son bouton (son
    // action est déjà appliquée en synchrone) : le différé
    // n'applique que la parité des bascules restantes
    // (UIA), jamais un clic déjà fait.
    private readonly Dictionary<Controls.Primitives.ToggleButton, int> _basculesEnAttente = new();

    // Alignement différé « dernier gagne » (mandat lents
    // 2026-12-05, TXT-10) : les alignements sont idempotents
    // et s'écrasent — appliquer chaque bascule UIA d'une
    // rafale paie une EditingCommand + unité Undo par
    // bouton, là où seul le dernier compte. Le chemin Click
    // réel reste synchrone (BtnAlign*_Click).
    private TextAlignment? _alignementEnAttente;
    private bool _alignementPlanifie;

    private void PlanifierAlignement(TextAlignment alignement)
    {
        _alignementEnAttente = alignement;
        if (_alignementPlanifie) return;
        _alignementPlanifie = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Render, () =>
        {
            _alignementPlanifie = false;
            if (_alignementEnAttente is TextAlignment enAttente)
            {
                _alignementEnAttente = null;
                AppliquerAlignement(enAttente);
            }
        });
    }

    private void Bascule_CheckedUnchecked(object sender, RoutedEventArgs e)
    {
        if (_majBarre || sender is not Controls.Primitives.ToggleButton bouton) return;
        int enAttente = _basculesEnAttente.TryGetValue(bouton, out int n) ? n + 1 : 1;
        _basculesEnAttente[bouton] = enAttente;
        if (enAttente > 1) return;
        Dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(() =>
        {
            int compte = _basculesEnAttente.TryGetValue(bouton, out int c) ? c : 0;
            _basculesEnAttente.Remove(bouton);
            // Compte 0 : seuls des vrais Clicks ont basculé
            // ce bouton (chacun décrémenté par son Click) —
            // tout est déjà appliqué en synchrone.
            if (compte <= 0) return;
            bool impair = compte % 2 == 1;
            if (bouton == _btnGras) { if (impair) BasculerGras(); }
            else if (bouton == _btnItalique) { if (impair) BasculerItalique(); }
            else if (bouton == _btnSouligne) { if (impair) BasculerSouligne(); }
            else if (bouton == _btnBarre) { if (impair) BasculerBarre(); }
            else if (bouton == _btnSurligneur) { if (impair) BasculerSurligneur(); }
            else if (bouton == _btnAlignGauche) PlanifierAlignement(TextAlignment.Left);
            else if (bouton == _btnAlignCentre) PlanifierAlignement(TextAlignment.Center);
            else if (bouton == _btnAlignDroite) PlanifierAlignement(TextAlignment.Right);
            else if (bouton == _btnAlignJustifie) PlanifierAlignement(TextAlignment.Justify);
            else if (bouton == _btnPuces) { if (impair) BasculerPuces(); }
            else if (bouton == _btnNumeros) { if (impair) BasculerNumeros(); }
            else if (bouton == _btnBasculeApercu) { if (impair) MarkdownPreview = !MarkdownPreview; }
        }));
    }

    private void BtnGras_Click(object sender, RoutedEventArgs e) => BasculerGras();

    private void BtnItalique_Click(object sender, RoutedEventArgs e) => BasculerItalique();

    private void BtnSouligne_Click(object sender, RoutedEventArgs e) => BasculerSouligne();

    private void BtnBarre_Click(object sender, RoutedEventArgs e) => BasculerBarre();

    // Boutons couleur uniques : un seul bouton par couleur, deux
    // zones — la principale applique la couleur courante d'un
    // clic (surligneur en bascule, comme gras/italique :
    // réappliquer la même couleur la retire), la zone chevron
    // (15 derniers pixels) ouvre la palette. La zone est
    // tranchée à la position du relâchement et consommée au
    // Click ; au clavier, pas de souris donc zone principale.
    private static bool ZoneChevron(Point position, double largeur)
        => position.X >= largeur - 13;

    private void BoutonCouleur_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _boutonCouleurPresse = sender as FrameworkElement;
        _clicZoneChevron = false;
    }

    private void BoutonCouleur_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (sender is not FrameworkElement bouton
            || !ReferenceEquals(bouton, _boutonCouleurPresse)) return;
        _boutonCouleurPresse = null;
        Point position = Mouse.GetPosition(bouton);
        bool dedans = position.X >= 0 && position.X <= bouton.ActualWidth
            && position.Y >= 0 && position.Y <= bouton.ActualHeight;
        _clicZoneChevron = dedans && ZoneChevron(position, bouton.ActualWidth);
    }

    private bool ConsommerZoneChevron()
    {
        bool chevron = _clicZoneChevron;
        _clicZoneChevron = false;
        return chevron;
    }

    private void BtnCouleurTexte_Click(object sender, RoutedEventArgs e)
    {
        if (ConsommerZoneChevron()) BasculerPopupCouleurTexte();
        else AppliquerCouleurTexteDirecte();
    }

    private void BtnSurligneur_Click(object sender, RoutedEventArgs e)
    {
        if (ConsommerZoneChevron())
        {
            // Zone chevron : le ToggleButton a déjà basculé son état
            // coché avant Click, mais ouvrir la palette ne bascule pas
            // le surligneur — reposer l'état depuis la sélection.
            RestaurerCocheSurligneur();
            BasculerPopupSurligneur();
        }
        else BasculerSurligneur();
    }

    private void RestaurerCocheSurligneur()
    {
        if (_btnSurligneur == null || _innerBox == null) return;
        _majBarre = true;
        try
        {
            PoserCoche(_btnSurligneur,
                _innerBox.Selection.GetPropertyValue(TextElement.BackgroundProperty)
                    is SolidColorBrush fond && fond.Color == _dernierSurligneur);
        }
        finally
        {
            _majBarre = false;
        }
    }

    // Surligneur en bascule : sélection déjà surlignée
    // uniformément de la couleur courante -> fond retiré ;
    // sinon (aucun fond, autre couleur, mixte) -> couleur
    // courante appliquée. Curseur seul : la bascule règle la
    // mise en forme du prochain texte tapé.
    private void BasculerSurligneur()
    {
        if (_innerBox == null || IsReadOnly) return;
        FermerPopupsCouleur();
        object actuel = _innerBox.Selection.GetPropertyValue(TextElement.BackgroundProperty);
        bool deja = actuel is SolidColorBrush pinceau && pinceau.Color == _dernierSurligneur;
        PoserProprieteSelection(
            TextElement.BackgroundProperty,
            deja ? null : PinceauHelper.Gele(_dernierSurligneur));
        _innerBox.Focus();
        RefreshBarreOutils();
    }

    // Couleur de texte directe : applique la dernière couleur
    // choisie sans ouvrir la palette (pas de bascule : retirer
    // une couleur de texte n'a pas d'équivalent Word).
    private void AppliquerCouleurTexteDirecte()
    {
        if (_innerBox == null || IsReadOnly) return;
        FermerPopupsCouleur();
        PoserProprieteSelection(
            TextElement.ForegroundProperty, PinceauHelper.Gele(_derniereCouleurTexte));
        _innerBox.Focus();
        RefreshBarreOutils();
    }

    // Un Click réel d'alignement purge l'alignement différé en
    // attente : sans purge, une bascule UIA AlignCenter
    // planifiée (Render) écrasait un Click AlignLeft synchrone
    // survenu entre les deux hops Render — l'action la plus
    // récente perdait. Le compte _basculesEnAttente ne
    // protégeait que le même bouton.
    private void BtnAlignGauche_Click(object sender, RoutedEventArgs e)
    {
        _alignementEnAttente = null;
        AppliquerAlignement(TextAlignment.Left);
    }

    private void BtnAlignCentre_Click(object sender, RoutedEventArgs e)
    {
        _alignementEnAttente = null;
        AppliquerAlignement(TextAlignment.Center);
    }

    private void BtnAlignDroite_Click(object sender, RoutedEventArgs e)
    {
        _alignementEnAttente = null;
        AppliquerAlignement(TextAlignment.Right);
    }

    private void BtnAlignJustifie_Click(object sender, RoutedEventArgs e)
    {
        _alignementEnAttente = null;
        AppliquerAlignement(TextAlignment.Justify);
    }

    private void BtnPuces_Click(object sender, RoutedEventArgs e) => BasculerPuces();

    private void BtnNumeros_Click(object sender, RoutedEventArgs e) => BasculerNumeros();

    private void BtnAnnuler_Click(object sender, RoutedEventArgs e)
    {
        if (IsReadOnly) return;
        _innerBox?.Undo();
        RefreshBarreOutils();
    }

    private void BtnRetablir_Click(object sender, RoutedEventArgs e)
    {
        if (IsReadOnly) return;
        _innerBox?.Redo();
        RefreshBarreOutils();
    }

    private void BtnEffacer_Click(object sender, RoutedEventArgs e)
    {
        ClearFormatting();
        RefreshBarreOutils();
    }

    private void BtnRecherche_Click(object sender, RoutedEventArgs e) => BasculerPopupRecherche();

    // Bascule Markdown : le clic inverse MarkdownPreview ;
    // l'état coché suit la propriété (RefreshBarreOutils).
    private void BtnBasculeApercu_Click(object sender, RoutedEventArgs e)
    {
        MarkdownPreview = !MarkdownPreview;
    }

    // Popup de couleur : un ColorPickerCustom dans un cadre arrondi.
    // Le picker applique la couleur dès qu'elle change (clic sur une
    // pastille, curseur, champ Hex) ; la Popup se ferme au clic dehors.
    private Controls.Primitives.Popup CreerPopupCouleur(
        FrameworkElement? cible, Media.Color initiale,
        Action<Media.Color> appliquer, out ColorPickerCustom picker)
    {
        // Poser SelectedColor lève ColorChanged (noir -> initiale) :
        // sans la garde, la création de la Popup appliquerait la
        // couleur à la sélection sans que l'utilisateur ait rien choisi.
        _syncPicker = true;
        ColorPickerCustom nouveauPicker;
        try
        {
            nouveauPicker = new ColorPickerCustom
            {
                Width = 260,
                SelectedColor = initiale
            };
        }
        finally
        {
            _syncPicker = false;
        }
        picker = nouveauPicker;
        picker.ColorChanged += (s, e) =>
        {
            if (_syncPicker) return;
            appliquer(e.NewColor);
        };
        // Choix explicite de la couleur déjà courante (correctif
        // 2026-12-04) : cliquer la pastille jaune quand le
        // surligneur est déjà jaune ne change pas SelectedColor,
        // donc ColorChanged ne se déclenche pas et rien ne
        // s'appliquait (« je veux surligner, ça fonctionne pas »).
        // ColorConfirmed couvre le choix explicite (pastille,
        // Hex) même sans changement de valeur ; l'application
        // est idempotente, le doublon avec ColorChanged est sans
        // effet visible.
        picker.ColorConfirmed += (s, e) =>
        {
            if (_syncPicker) return;
            appliquer(e.NewColor);
        };
        var cadre = new Border
        {
            Background = Media.Brushes.White,
            BorderBrush = PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FFABADB3")),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(6),
            Child = picker
        };
        var popup = new Controls.Primitives.Popup
        {
            PlacementTarget = cible,
            Placement = PlacementMode.Bottom,
            // StaysOpen = true : à false, la Popup capte la souris et
            // avale les clics sur la Popup du ColorPicker (ses pastilles
            // sont dans leur propre Popup) — on ne pouvait jamais
            // choisir de couleur, le surligneur (et la couleur de texte)
            // semblaient ne pas marcher. Fermeture : bouton de la barre
            // (bascule), clic dans l'éditeur, ou ouverture de l'autre
            // popup.
            StaysOpen = true,
            AllowsTransparency = true,
            Child = cadre
        };
        // Fermeture finale : focus rendu à l'éditeur et sélection
        // réduite pour voir la couleur appliquée (voir
        // PopupCouleur_Closed). La cible d'ancrage est reposée à
        // chaque ouverture (CiblePopup) : ancrer sur un bouton
        // relégué au menu hamburger fermé perdait la popup.
        popup.Closed += PopupCouleur_Closed;
        popup.Opened += PopupCouleur_Opened;
        cadre.PreviewKeyDown += PopupCouleurContenu_PreviewKeyDown;
        return popup;
    }

    // Cible d'ancrage d'une popup de la barre : le bouton
    // lui-même s'il est dans la barre visible, sinon le bouton
    // hamburger. Cause racine v57 (surligneur, couleur de texte
    // et recherche « ne font rien ») : à 400 px de large, les
    // boutons couleur/surligneur/recherche débordent dans le
    // menu hamburger ; les handlers refermaient le hamburger
    // puis ouvraient leur popup ancrée sur le bouton, devenu
    // invisible dans une popup fermée (sans source de
    // présentation) — la popup s'ouvrait hors de portée (coin de
    // l'écran) ou pas du tout. Ancrée sur le hamburger (toujours
    // dans l'arbre principal quand un débordement existe), la
    // popup s'ouvre sous la barre, visible. Ancrage partagé :
    // PopupAnchorHelper (Common.cs) généralise l'ancienne
    // CiblePopup — bouton préféré seulement s'il vit encore dans
    // le panneau de la barre, sinon le hamburger, sinon le
    // cadre, sinon ce contrôle. Même décision, un seul endroit.
    private FrameworkElement CiblePopup(FrameworkElement? bouton)
    {
        return PopupAnchorHelper.ChoisirCible(
            bouton, _toolbarPanel, _hamburgerBtn, _toolbarBorder) ?? this;
    }

    // Capture la sélection à colorier : appelée à l'ouverture
    // d'une popup de couleur quand aucune plage n'est active. En
    // bascule d'une popup de couleur à l'autre, la plage
    // capturée est gardée (le texte choisi reste le même).
    private void CapturerPlageCouleur()
    {
        if (_innerBox == null) return;
        if (_plageCouleurDoc != null
            && ReferenceEquals(_plageCouleurDoc, _innerBox.Document)
            && _plageCouleurDebut != null && _plageCouleurFin != null)
            return;
        _plageCouleurDebut = _innerBox.Selection.Start
            .GetInsertionPosition(LogicalDirection.Forward);
        _plageCouleurFin = _innerBox.Selection.End
            .GetInsertionPosition(LogicalDirection.Backward);
        _plageCouleurDoc = _innerBox.Document;
    }

    // Fermeture d'une popup de couleur : si c'est la fermeture
    // finale (pas une bascule vers l'autre popup, et l'autre
    // popup est fermée), le focus revient à l'éditeur et la
    // sélection est réduite à son extrémité pour voir la couleur
    // appliquée sans le bleu de sélection (intention v53 P10,
    // déplacée de chaque application vers la fermeture : pendant
    // le choix, la plage reste sélectionnée et chaque
    // curseur/pastille recolore le même texte). Fermeture des
    // popups de couleur au clic extérieur : les popups restent
    // StaysOpen=true (v53, P10 : à false, la popup parente
    // avalait les clics sur les pastilles du ColorPicker), donc
    // la fermeture extérieure est manuelle — surveillance des
    // PreviewMouseDown de la fenêtre pendant qu'une popup de
    // couleur est ouverte, test par bornes écran (popup, palette
    // interne du picker, boutons couleur exclus pour laisser la
    // bascule au Click). Échap ferme aussi. Échap dans le
    // contenu d'une popup de couleur : le suivi fenêtre ne
    // reçoit pas les touches de la fenêtre de la popup. Premier
    // Échap : annule la palette interne du picker si elle est
    // ouverte (comme son propre Échap) ; second Échap : ferme la
    // popup externe.
    private void PopupCouleurContenu_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        if (sender is Border cadre && cadre.Child is ColorPickerCustom picker
            && picker.IsDropDownOpen)
        {
            picker.AnnulerChoix();
        }
        else
        {
            FermerPopupsCouleur();
        }
        e.Handled = true;
    }

    // Fenêtre désactivée : les popups de couleur StaysOpen=true
    // ne se ferment pas toutes seules quand l'utilisateur change
    // d'application. Transfert d'activation interne (TXT-27) :
    // l'ouverture d'une liste déroulante native (combo
    // police/taille, palette du picker) active sa propre fenêtre
    // Popup et désactive la fenêtre hôte le temps du choix —
    // fermer le débordement à ce moment arrachait le menu
    // pendant le choix de police. La fermeture est donc différée
    // d'un cycle et sautée si la fenêtre est redevenue active ou
    // si une liste interne est ouverte ; un vrai changement
    // d'application (aucune liste interne, fenêtre toujours
    // inactive au cycle suivant) ferme comme avant.
    private void Fenetre_DeactivatedPopups(object? sender, EventArgs e)
        => PlanifierFermetureSiInactive();

    private void PlanifierFermetureSiInactive()
    {
        Dispatcher.BeginInvoke(DispatcherPriority.Background, () =>
        {
            if (_fenetreSuiviPopups == null) return;
            if (_fenetreSuiviPopups.IsActive) return;
            if (ListeInterneOuverte()) return;
            FermerPopupsCouleur();
            FermerPopupDebordement();
        });
    }

    private bool ListeInterneOuverte()
        => (_comboPolice?.IsDropDownOpen ?? false)
            || (_comboTaille?.IsDropDownOpen ?? false)
            || (_popupRecherche?.IsOpen ?? false)
            || PalettePickerOuverte(_popupCouleurTexte)
            || PalettePickerOuverte(_popupSurligneur);

    private static bool PalettePickerOuverte(Controls.Primitives.Popup? popup)
        => popup?.IsOpen == true
            && popup.Child is Border cadre
            && cadre.Child is ColorPickerCustom picker
            && picker.IsDropDownOpen;

    private void PopupCouleur_Opened(object? sender, EventArgs e)
        => AttacherSuiviPopups();

    private void AttacherSuiviPopups()
    {
        if (_fenetreSuiviPopups != null) return;
        _fenetreSuiviPopups = Window.GetWindow(this);
        if (_fenetreSuiviPopups == null) return;
        _fenetreSuiviPopups.AddHandler(UIElement.PreviewMouseDownEvent,
            new MouseButtonEventHandler(Fenetre_PreviewMouseDownPopups), true);
        _fenetreSuiviPopups.AddHandler(UIElement.PreviewKeyDownEvent,
            new KeyEventHandler(Fenetre_PreviewKeyDownPopups), true);
        _fenetreSuiviPopups.Deactivated += Fenetre_DeactivatedPopups;
    }

    private void DetacherSuiviPopups()
    {
        if (_fenetreSuiviPopups == null) return;
        _fenetreSuiviPopups.RemoveHandler(UIElement.PreviewMouseDownEvent,
            new MouseButtonEventHandler(Fenetre_PreviewMouseDownPopups));
        _fenetreSuiviPopups.RemoveHandler(UIElement.PreviewKeyDownEvent,
            new KeyEventHandler(Fenetre_PreviewKeyDownPopups));
        _fenetreSuiviPopups.Deactivated -= Fenetre_DeactivatedPopups;
        _fenetreSuiviPopups = null;
    }

    private void Fenetre_PreviewMouseDownPopups(object sender, MouseButtonEventArgs e)
    {
        if (_fenetreSuiviPopups == null) return;
        Point point = _fenetreSuiviPopups.PointToScreen(e.GetPosition(_fenetreSuiviPopups));
        FermerPopupsSiClicExterieur(point);
    }

    private void Fenetre_PreviewKeyDownPopups(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape) return;
        // Échap = annuler, comme dans le ColorPicker : si une
        // palette interne est ouverte, on annule son choix
        // (restaure la couleur d'ouverture) avant de fermer —
        // fermer directement confirmerait les changements faits
        // aux curseurs. Focus dans la palette : son propre Échap
        // (fenêtre séparée) a déjà annulé, ce handler ne reçoit
        // que les Échap de la fenêtre principale.
        AnnulerPaletteInterne(_popupCouleurTexte);
        AnnulerPaletteInterne(_popupSurligneur);
        FermerPopupsCouleur();
        FermerPopupDebordement();
    }

    private static void AnnulerPaletteInterne(Controls.Primitives.Popup? popup)
    {
        if (popup?.IsOpen == true
            && popup.Child is Border cadre && cadre.Child is ColorPickerCustom picker
            && picker.IsDropDownOpen)
            picker.AnnulerChoix();
    }

    // Ferme chaque popup de couleur ouverte dont les bornes (et
    // celles de la palette interne de son picker) ne contiennent
    // pas le point écran. Les boutons couleur sont exclus : leur
    // Click bascule la popup lui-même.
    private void FermerPopupsSiClicExterieur(Point pointEcran)
    {
        if (PointDansBoutonCouleur(pointEcran)) return;
        FermerPopupSiExterieur(_popupCouleurTexte, pointEcran);
        FermerPopupSiExterieur(_popupSurligneur, pointEcran);
        // Débordement StaysOpen=true (TXT-27) : clic hors du
        // menu et hors du hamburger = fermeture manuelle. Un
        // clic dans la liste d'une combo du menu ne passe pas
        // par cette fenêtre (Popup séparée) : le menu reste
        // ouvert pendant le choix. Le hamburger est exclu :
        // son Click bascule lui-même.
        if (!PointDansElement(_hamburgerBtn, pointEcran))
            FermerPopupSiExterieur(_overflowPopup, pointEcran);
    }

    private bool PointDansBoutonCouleur(Point pointEcran)
    {
        return PointDansElement(_btnCouleurTexte, pointEcran)
            || PointDansElement(_btnSurligneur, pointEcran);
    }

    private void FermerPopupSiExterieur(Controls.Primitives.Popup? popup, Point pointEcran)
    {
        if (popup?.IsOpen != true) return;
        if (PointDansElement(popup.Child as FrameworkElement, pointEcran)) return;
        // Palette interne du ColorPicker (sa propre Popup) : un
        // clic sur une pastille est intérieur.
        if (popup.Child is Border cadre && cadre.Child is ColorPickerCustom picker
            && picker.IsDropDownOpen)
        {
            Controls.Primitives.Popup? palette = TrouverPopupDescendante(picker);
            if (PointDansElement(palette?.Child as FrameworkElement, pointEcran)) return;
        }
        popup.IsOpen = false;
    }

    private static Controls.Primitives.Popup? TrouverPopupDescendante(DependencyObject racine)
    {
        int enfants = VisualTreeHelper.GetChildrenCount(racine);
        for (int i = 0; i < enfants; i++)
        {
            DependencyObject enfant = VisualTreeHelper.GetChild(racine, i);
            if (enfant is Controls.Primitives.Popup popup) return popup;
            Controls.Primitives.Popup? trouvee = TrouverPopupDescendante(enfant);
            if (trouvee != null) return trouvee;
        }
        return null;
    }

    // Point écran dans un élément : conversion en DIP par
    // PointFromScreen — l'ancien calcul mélangeait coin écran en
    // pixels physiques et taille en DIP, faux dès que le DPI
    // diffère de 96. Garde VIE-02 : jamais de conversion sur un
    // visuel déconnecté.
    private static bool PointDansElement(FrameworkElement? element, Point pointEcran)
    {
        if (element == null || !element.IsVisible) return false;
        if (PresentationSource.FromVisual(element) == null) return false;
        try
        {
            Point local = element.PointFromScreen(pointEcran);
            return local.X >= 0 && local.Y >= 0
                && local.X <= element.ActualWidth
                && local.Y <= element.ActualHeight;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private bool FocusDansPopupCouleur(IInputElement? focus)
    {
        if (focus is not DependencyObject objet) return false;
        DependencyObject? courant = objet;
        while (courant != null)
        {
            if (ReferenceEquals(courant, _popupCouleurTexte?.Child)
                || ReferenceEquals(courant, _popupSurligneur?.Child))
                return true;
            courant = courant is Visual || courant is Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(courant)
                : LogicalTreeHelper.GetParent(courant);
        }
        return false;
    }

    private void PopupCouleur_Closed(object? sender, EventArgs e)
    {
        if ((_popupCouleurTexte?.IsOpen ?? false) == false
            && (_popupSurligneur?.IsOpen ?? false) == false
            && (_overflowPopup?.IsOpen ?? false) == false)
            DetacherSuiviPopups();
        if (_changementPopupCouleur) return;
        if ((_popupCouleurTexte?.IsOpen ?? false)
            || (_popupSurligneur?.IsOpen ?? false)) return;
        bool plageValide = _plageCouleurDoc != null
            && _innerBox != null
            && ReferenceEquals(_plageCouleurDoc, _innerBox.Document)
            && _plageCouleurDebut != null && _plageCouleurFin != null;
        bool appliquee = _couleurAppliqueeSession;
        _plageCouleurDebut = null;
        _plageCouleurFin = null;
        _plageCouleurDoc = null;
        _couleurAppliqueeSession = false;
        FermerGroupeCouleur();
        // États de la barre à jour même sans application : fermeture
        // par chevron/Échap.
        RefreshBarreOutils();
        if (_innerBox == null || MarkdownPreview) return;
        // Focus seulement s'il est orphelin : fermer la popup ne
        // doit pas voler le focus à un autre contrôle qui l'a pris
        // entre-temps.
        IInputElement? focusActuel = Keyboard.FocusedElement;
        if (focusActuel == null || FocusDansPopupCouleur(focusActuel))
            _innerBox.Focus();
        // Réduction seulement si une couleur a été appliquée :
        // ouvrir puis refermer sans choisir garde la sélection.
        if (plageValide && appliquee) ReduireSelectionPourVoirResultat();
    }

    // Ouvre la palette du picker dès l'ouverture de la popup de
    // couleur : avant, il fallait cliquer le A, puis le champ du
    // ColorPicker, puis une pastille — le premier clic semblait
    // ne rien faire. Le dropdown du picker s'ouvre en différé
    // (la popup parente doit exister à l'écran d'abord).
    private void OuvrirPalettePicker(ColorPickerCustom? picker, Controls.Primitives.Popup popup)
    {
        if (picker == null) return;
        Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
        {
            if (popup.IsOpen) picker.IsDropDownOpen = true;
        });
    }

    private void BasculerPopupCouleurTexte()
    {
        DiffererBasculePopup(BasculerPopupCouleurTexteInterne);
    }

    private void BasculerPopupCouleurTexteInterne()
    {
        if (_popupCouleurTexte == null) return;
        bool ouverture = !_popupCouleurTexte.IsOpen;
        // Le menu hamburger (StaysOpen=false) capte la souris : on
        // le referme avant d'ouvrir la popup de couleur.
        FermerPopupDebordement();
        _changementPopupCouleur = true;
        try
        {
            if (_popupSurligneur != null) _popupSurligneur.IsOpen = false;
        }
        finally
        {
            _changementPopupCouleur = false;
        }
        if (ouverture && _pickerCouleurTexte != null)
        {
            CapturerPlageCouleur();
            // Le picker s'ouvre sur la couleur de la sélection (ou la dernière).
            // Garde : poser SelectedColor ne doit pas appliquer la couleur.
            _syncPicker = true;
            try
            {
                _pickerCouleurTexte.SelectedColor =
                    CouleurSelection(TextElement.ForegroundProperty, _derniereCouleurTexte);
            }
            finally
            {
                _syncPicker = false;
            }
            OuvrirGroupeCouleur();
            _popupCouleurTexte.PlacementTarget = CiblePopup(_btnCouleurTexte);
        }
        _popupCouleurTexte.IsOpen = ouverture;
        if (ouverture) OuvrirPalettePicker(_pickerCouleurTexte, _popupCouleurTexte);
    }

    private void BasculerPopupSurligneur()
    {
        DiffererBasculePopup(BasculerPopupSurligneurInterne);
    }

    private void BasculerPopupSurligneurInterne()
    {
        if (_popupSurligneur == null) return;
        bool ouverture = !_popupSurligneur.IsOpen;
        // Le menu hamburger (StaysOpen=false) capte la souris : on
        // le referme avant d'ouvrir la popup de couleur.
        FermerPopupDebordement();
        _changementPopupCouleur = true;
        try
        {
            if (_popupCouleurTexte != null) _popupCouleurTexte.IsOpen = false;
        }
        finally
        {
            _changementPopupCouleur = false;
        }
        if (ouverture && _pickerSurligneur != null)
        {
            CapturerPlageCouleur();
            // Garde : poser SelectedColor ne doit pas appliquer la couleur.
            _syncPicker = true;
            try
            {
                _pickerSurligneur.SelectedColor =
                    CouleurSelection(TextElement.BackgroundProperty, _dernierSurligneur);
            }
            finally
            {
                _syncPicker = false;
            }
            OuvrirGroupeCouleur();
            _popupSurligneur.PlacementTarget = CiblePopup(_btnSurligneur);
        }
        _popupSurligneur.IsOpen = ouverture;
        if (ouverture) OuvrirPalettePicker(_pickerSurligneur, _popupSurligneur);
    }

    // Icônes de la barre : déclarées en XAML dans le template —
    // formes géométriques et lettres, Fill / Stroke liés au
    // Foreground du bouton englobant (AncestorType ButtonBase),
    // barres de couleur PART_BarreCouleurTexte /
    // PART_BarreSurligneur repeintes par RefreshBarreOutils et
    // AppliquerCouleurTexte / AppliquerSurligneur.

    #region Commandes de mise en forme

    // Pose une propriété de caractère sur la sélection.
    // Sélection vide (curseur seul) : l'application arme la
    // mise en forme de frappe sous la garde
    // _armementCurseurProfondeur (aucun TextChanged fantôme,
    // journal 289 FMT-07) ; sélection non vide : le
    // formatage de texte existant lève TextChanged comme
    // avant (l'application observe le document).
    private void PoserProprieteSelection(
        DependencyProperty propriete, object? valeur)
    {
        if (_innerBox == null) return;
        PoserProprietePlage(_innerBox.Selection, propriete, valeur);
    }

    private void PoserProprietePlage(
        TextRange plage, DependencyProperty propriete, object? valeur)
    {
        if (!plage.IsEmpty)
        {
            plage.ApplyPropertyValue(propriete, valeur);
            return;
        }
        _armementCurseurProfondeur++;
        try
        {
            plage.ApplyPropertyValue(propriete, valeur);
        }
        finally
        {
            _armementCurseurProfondeur--;
        }
    }

    private void AppliquerProprieteCaractere(
        DependencyProperty propriete, object valeur, bool refocaliser = true)
    {
        // Lecture seule : garde silencieuse — les boutons sont
        // désactivés, mais les chemins UIA/programmatiques ne
        // doivent pas contourner.
        if (_innerBox == null || IsReadOnly) return;
        PoserProprieteSelection(propriete, valeur);
        if (refocaliser) _innerBox.Focus();
        RefreshBarreOutils();
    }

    private void BasculerGras()
    {
        if (_innerBox == null) return;
        object actuel = _innerBox.Selection.GetPropertyValue(TextElement.FontWeightProperty);
        FontWeight nouveau = actuel is FontWeight poids && poids == FontWeights.Bold
            ? FontWeights.Normal
            : FontWeights.Bold;
        AppliquerProprieteCaractere(TextElement.FontWeightProperty, nouveau);
    }

    private void BasculerItalique()
    {
        if (_innerBox == null) return;
        object actuel = _innerBox.Selection.GetPropertyValue(TextElement.FontStyleProperty);
        FontStyle nouveau = actuel is FontStyle style && style == FontStyles.Italic
            ? FontStyles.Normal
            : FontStyles.Italic;
        AppliquerProprieteCaractere(TextElement.FontStyleProperty, nouveau);
    }

    private void BasculerSouligne() => BasculerSoulignement(TextDecorationLocation.Underline);

    private void BasculerBarre() => BasculerSoulignement(TextDecorationLocation.Strikethrough);

    // Bascule un soulignement (souligné ou barré) : on reconstruit la
    // collection sans la décoration visée (si elle y était) ou avec
    // (si elle n'y était pas). Une sélection mixte repart de zéro.
    private void BasculerSoulignement(TextDecorationLocation emplacement)
    {
        if (_innerBox == null || IsReadOnly) return;
        TextSelection sel = _innerBox.Selection;
        if (sel.IsEmpty)
        {
            var actuelleVide = sel.GetPropertyValue(
                Inline.TextDecorationsProperty) as TextDecorationCollection;
            var nouvelleVide = new TextDecorationCollection();
            bool presentVide = false;
            if (actuelleVide != null)
            {
                foreach (TextDecoration deco in actuelleVide)
                {
                    if (deco.Location == emplacement) presentVide = true;
                    else nouvelleVide.Add(deco);
                }
            }
            if (!presentVide)
            {
                nouvelleVide.Add(emplacement == TextDecorationLocation.Underline
                    ? TextDecorations.Underline[0]
                    : TextDecorations.Strikethrough[0]);
            }
            AppliquerProprieteCaractere(Inline.TextDecorationsProperty, nouvelleVide);
            return;
        }
        // Sélection mixte : bascule par segments uniformes — chaque
        // segment garde ses autres décorations ; si tous portent
        // déjà la décoration visée, elle est retirée partout, sinon
        // elle est ajoutée aux segments qui ne l'ont pas. L'ancien
        // code repartait d'une collection neuve sur sélection mixte
        // et perdait les autres décorations. Seuls les segments
        // texte comptent (les bords ne portent pas de décoration).
        var segments = new List<(TextRange Plage, TextDecorationCollection Decorations)>();
        TextPointer pointeur = sel.Start;
        const int PlafondPas = 100_000;
        bool tousOnt = true;
        for (int pas = 0; pas < PlafondPas && pointeur.CompareTo(sel.End) < 0; pas++)
        {
            TextPointerContext contexte =
                pointeur.GetPointerContext(LogicalDirection.Forward);
            TextPointer? suivant =
                pointeur.GetNextContextPosition(LogicalDirection.Forward);
            if (suivant == null) break;
            if (contexte == TextPointerContext.Text)
            {
                TextPointer finSegment = suivant.CompareTo(sel.End) > 0 ? sel.End : suivant;
                var plage = new TextRange(pointeur, finSegment);
                var decos = plage.GetPropertyValue(
                    Inline.TextDecorationsProperty) as TextDecorationCollection;
                bool ont = false;
                if (decos != null)
                {
                    foreach (TextDecoration deco in decos)
                        if (deco.Location == emplacement) ont = true;
                }
                if (!ont) tousOnt = false;
                segments.Add((plage, decos ?? new TextDecorationCollection()));
            }
            pointeur = suivant;
        }
        if (segments.Count == 0) return;
        _innerBox.BeginChange();
        try
        {
            foreach ((TextRange plage, TextDecorationCollection decos) in segments)
            {
                var nouvelle = new TextDecorationCollection();
                foreach (TextDecoration deco in decos)
                {
                    if (deco.Location != emplacement) nouvelle.Add(deco);
                }
                // Uniformisation (!tousOnt) : la décoration est
                // (re)posée sur TOUS les segments, y compris ceux
                // qui la portaient déjà — l'ancien garde !ont la
                // leur retirait (collection reconstruite sans
                // elle), donc une sélection mixte ne devenait
                // jamais uniformément soulignée (journal 288,
                // FMT-18 : « Souligné uniformisé » faux).
                if (!tousOnt)
                {
                    nouvelle.Add(emplacement == TextDecorationLocation.Underline
                        ? TextDecorations.Underline[0]
                        : TextDecorations.Strikethrough[0]);
                }
                plage.ApplyPropertyValue(Inline.TextDecorationsProperty, nouvelle);
            }
        }
        finally
        {
            _innerBox.EndChange();
        }
        _innerBox.Focus();
        RefreshBarreOutils();
    }

    // Application d'une couleur pendant le choix : la plage
    // capturée à l'ouverture est recoloriée à chaque curseur et
    // chaque pastille, sans prendre le focus (le focus reste au
    // picker : curseurs et champ Hex gardent la main) et sans
    // réduire la sélection (la réduction se fait à la fermeture,
    // PopupCouleur_Closed). Avant : AppliquerProprieteCaractere
    // prenait le focus puis ReduireSelectionPourVoirResultat
    // réduisait la sélection au curseur — le premier choix
    // marchait, tous les suivants ne recoloriaient plus le texte
    // (« je ne peux plus changer la couleur »). Plage vide
    // (curseur seul) : la sélection courante reçoit la couleur,
    // qui devient la mise en forme du prochain texte tapé.
    private void AppliquerCouleurPlage(DependencyProperty propriete, Media.Color couleur)
    {
        if (_innerBox == null || IsReadOnly) return;
        var pinceau = PinceauHelper.Gele(couleur);
        bool plageCapturee = _plageCouleurDoc != null
            && ReferenceEquals(_plageCouleurDoc, _innerBox.Document)
            && _plageCouleurDebut != null && _plageCouleurFin != null
            && _plageCouleurDebut.CompareTo(_plageCouleurFin) < 0;
        TextRange plage = plageCapturee
            ? new TextRange(_plageCouleurDebut, _plageCouleurFin)
            : _innerBox.Selection;
        // Garde même-valeur : la plage porte déjà uniformément cette
        // couleur — appliquer quand même créait une unité Undo par
        // tick de curseur.
        if (plage.GetPropertyValue(propriete) is SolidColorBrush actuel
            && actuel.Color == couleur)
        {
            _couleurAppliqueeSession = true;
            RefreshBarreOutils();
            return;
        }
        // Bloc d'annulation COURT, fermé aussitôt (gel
        // L5F-04 round 3) : TextContainer.BeginChange tient
        // Dispatcher.DisableProcessing() jusqu'à EndChange
        // (sources WPF, TextContainer.cs) — un bloc tenu
        // ouvert pendant toute la session du picker suspend
        // le Dispatcher en permanence et chaque message
        // pompé lève « Dispatcher processing has been
        // suspended ». Chaque tick crée donc sa propre unité
        // Undo, comptée ici ; FermerGroupeCouleur les
        // effondre en une seule unité à la fermeture.
        // Plage vide (curseur seul) : ApplyPropertyValue ne
        // règle que la mise en forme de frappe, aucune unité
        // Undo documentaire n'est créée — pas de comptage.
        bool nonVide = !plage.IsEmpty;
        _innerBox.BeginChange();
        try
        {
            // Plage vide : armement au curseur, sans
            // TextChanged fantôme (journal 289, FMT-07).
            PoserProprietePlage(plage, propriete, pinceau);
        }
        finally
        {
            _innerBox.EndChange();
        }
        if (nonVide && _groupeCouleurOuvert)
        {
            if (propriete == TextElement.ForegroundProperty) _ticksCouleurTexte++;
            else if (propriete == TextElement.BackgroundProperty) _ticksSurligneur++;
        }
        if (plageCapturee)
            _innerBox.Selection.Select(_plageCouleurDebut, _plageCouleurFin);
        _couleurAppliqueeSession = true;
        RefreshBarreOutils();
    }

    // Session de choix de couleur : une seule unité d'annulation
    // pour toute la session (curseurs, pastilles répétées) au
    // lieu d'une unité Undo par tick. Ouverte à l'ouverture
    // d'une popup de couleur, fermée à la fermeture finale
    // (PopupCouleur_Closed) ; l'annulation Échap restaure la
    // couleur d'ouverture. Mécanisme revu (gel L5F-04 round 3,
    // 2026-12-05) : l'ancien code tenait BeginChange ouvert
    // pendant toute la session — or TextContainer.BeginChange
    // appelle Dispatcher.DisableProcessing() et le tient jusqu'à
    // EndChange (sources WPF, TextContainer.cs :3303/360) : le
    // Dispatcher restait suspendu popup ouverte et chaque
    // message pompé (popup, pompes du harnais) levait «
    // Dispatcher processing has been suspended » en boucle.
    // Désormais aucun bloc n'est tenu ouvert : chaque tick
    // applique dans un bloc court compté
    // (AppliquerCouleurPlage), et la fermeture effondre les
    // ticks — annulation des unités de session, puis une seule
    // application finale (avant-plan et/ou fond dans le même
    // bloc court) : Ctrl+Z ramène à l'état d'ouverture exact,
    // Ctrl+Y à la couleur finale, comme avec l'ancien bloc
    // unique.
    private void OuvrirGroupeCouleur()
    {
        if (_groupeCouleurOuvert || _innerBox == null) return;
        _groupeCouleurDoc = _innerBox.Document;
        _groupePlageDebut = _plageCouleurDebut;
        _groupePlageFin = _plageCouleurFin;
        _ticksCouleurTexte = 0;
        _ticksSurligneur = 0;
        _groupeCouleurOuvert = true;
    }

    private void FermerGroupeCouleur()
    {
        if (!_groupeCouleurOuvert) return;
        _groupeCouleurOuvert = false;
        int ticksTexte = _ticksCouleurTexte;
        int ticksSurligneur = _ticksSurligneur;
        _ticksCouleurTexte = 0;
        _ticksSurligneur = 0;
        TextPointer? debut = _groupePlageDebut;
        TextPointer? fin = _groupePlageFin;
        FlowDocument? doc = _groupeCouleurDoc;
        _groupePlageDebut = null;
        _groupePlageFin = null;
        _groupeCouleurDoc = null;
        int ticks = ticksTexte + ticksSurligneur;
        if (ticks <= 0 || _innerBox == null) return;
        // Document remplacé pendant la session : la pile Undo
        // a été réinitialisée par le remplacement, les unités
        // de session n'existent plus — rien à effondrer.
        if (!ReferenceEquals(_innerBox.Document, doc)) return;
        try
        {
            // Annule les unités de session : retour à l'état
            // d'ouverture exact (y compris l'absence de
            // couleur explicite, qu'une simple réapplication
            // de l'ancienne couleur ne restaurerait pas).
            for (int i = 0; i < ticks && _innerBox.CanUndo; i++)
                _innerBox.Undo();
            bool plageValide = debut != null && fin != null
                && debut.CompareTo(fin) < 0;
            TextRange plage = plageValide
                ? new TextRange(debut, fin)
                : _innerBox.Selection;
            if (plage.IsEmpty) return;
            bool appliquerTexte = ticksTexte > 0
                && !(plage.GetPropertyValue(TextElement.ForegroundProperty)
                    is SolidColorBrush avantPlan && avantPlan.Color == _derniereCouleurTexte);
            bool appliquerSurligneur = ticksSurligneur > 0
                && !(plage.GetPropertyValue(TextElement.BackgroundProperty)
                    is SolidColorBrush fond && fond.Color == _dernierSurligneur);
            if (!appliquerTexte && !appliquerSurligneur)
            {
                // Session annulée ou couleur finale déjà
                // l'état d'ouverture : le document est revenu
                // à l'original, aucune unité ne subsiste.
                if (plageValide) _innerBox.Selection.Select(debut, fin);
                return;
            }
            _innerBox.BeginChange();
            try
            {
                if (appliquerTexte)
                    plage.ApplyPropertyValue(
                        TextElement.ForegroundProperty,
                        PinceauHelper.Gele(_derniereCouleurTexte));
                if (appliquerSurligneur)
                    plage.ApplyPropertyValue(
                        TextElement.BackgroundProperty,
                        PinceauHelper.Gele(_dernierSurligneur));
            }
            finally
            {
                _innerBox.EndChange();
            }
            if (plageValide) _innerBox.Selection.Select(debut, fin);
        }
        catch (Exception)
        {
            // Boîte abandonnée ou plage périmée : la couleur
            // finale reste appliquée par les ticks, seule
            // l'unité Undo unique peut être perdue.
        }
    }

    private void AppliquerCouleurTexte(Media.Color couleur)
    {
        _derniereCouleurTexte = couleur;
        if (_barreCouleurTexte != null)
        {
            _barreCouleurTexte.Fill = PinceauHelper.Gele(couleur);
        }
        AppliquerCouleurPlage(TextElement.ForegroundProperty, couleur);
    }

    private void AppliquerSurligneur(Media.Color couleur)
    {
        _dernierSurligneur = couleur;
        if (_barreSurligneur != null)
        {
            _barreSurligneur.Fill = PinceauHelper.Gele(couleur);
        }
        AppliquerCouleurPlage(TextElement.BackgroundProperty, couleur);
    }

    private void AppliquerAlignement(TextAlignment alignement)
    {
        if (_innerBox == null || IsReadOnly) return;
        // Déjà aligné (mandat lents 2026-12-05, TXT-10) :
        // l'EditingCommand serait un no-op payé en unité
        // Undo + TextChanged + invalidation. Valeur mixte
        // (UnsetValue) ou différente : on exécute.
        if (_innerBox.Selection.GetPropertyValue(Paragraph.TextAlignmentProperty)
            is TextAlignment actuel && actuel == alignement)
        {
            _innerBox.Focus();
            RefreshBarreOutils();
            return;
        }
        switch (alignement)
        {
            case TextAlignment.Center:
                EditingCommands.AlignCenter.Execute(null, _innerBox);
                break;
            case TextAlignment.Right:
                EditingCommands.AlignRight.Execute(null, _innerBox);
                break;
            case TextAlignment.Justify:
                EditingCommands.AlignJustify.Execute(null, _innerBox);
                break;
            default:
                EditingCommands.AlignLeft.Execute(null, _innerBox);
                break;
        }
        _innerBox.Focus();
        RefreshBarreOutils();
    }

    private void BasculerPuces()
    {
        if (_innerBox == null || IsReadOnly) return;
        EditingCommands.ToggleBullets.Execute(null, _innerBox);
        _innerBox.Focus();
        RefreshBarreOutils();
    }

    private void BasculerNumeros()
    {
        if (_innerBox == null || IsReadOnly) return;
        EditingCommands.ToggleNumbering.Execute(null, _innerBox);
        _innerBox.Focus();
        RefreshBarreOutils();
    }

    // Choix police/taille en attente d'application (rapport
    // v0.1.84 : « la taille de police ne s'effectue pas »,
    // toujours). Appliquer + refocaliser l'éditeur DANS
    // SelectionChanged, pendant que la combo éditable termine
    // son commit (fermeture de la liste, pose du Text), laissait
    // la combo reprendre la main et ré-émettre l'ancienne
    // valeur — l'application était défaite aussitôt. Le choix
    // est donc noté ici et appliqué en différé (Loaded), sur la
    // plage capturée ; la garde même-valeur évite le doublon
    // quand LostFocus a déjà appliqué la saisie. Correctif
    // CI 358 (TXT-27) : la police (combo NON éditable, aucun
    // commit de Text à protéger) s'applique même liste encore
    // ouverte — choix dans le débordement hamburger, flèches
    // dans la liste — sans refocaliser l'éditeur, ce qui
    // fermerait la liste ; le retour de focus attend la
    // fermeture. Seule la taille (combo éditable) attend la
    // fermeture de sa liste, le temps que son commit finisse.
    private FontFamily? _policeComboEnAttente;
    private double? _tailleComboEnAttente;
    private bool _applicationComboPlanifiee;
    private bool _refocaliserApresFermetureCombo;

    private void ComboPolice_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_majBarre || _comboPolice == null) return;
        if (_comboPolice.SelectedItem is FontFamily police)
        {
            _policeComboEnAttente = police;
            PlanifierApplicationCombo();
        }
    }

    private void ComboTaille_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_majBarre || _comboTaille == null) return;
        if (_comboTaille.SelectedItem is double taille)
        {
            _tailleComboEnAttente = taille;
            PlanifierApplicationCombo();
        }
    }

    private void PlanifierApplicationCombo()
    {
        if (_applicationComboPlanifiee) return;
        _applicationComboPlanifiee = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(AppliquerComboEnAttente));
    }

    private void AppliquerComboEnAttente()
    {
        _applicationComboPlanifiee = false;
        if (_innerBox == null || IsReadOnly)
        {
            _policeComboEnAttente = null;
            _tailleComboEnAttente = null;
            return;
        }
        bool listePoliceOuverte = _comboPolice?.IsDropDownOpen ?? false;
        bool listeTailleOuverte = _comboTaille?.IsDropDownOpen ?? false;
        FontFamily? police = _policeComboEnAttente;
        _policeComboEnAttente = null;
        // Taille éditable, liste encore ouverte : le choix
        // continue d'évoluer et le commit du Text n'est pas
        // fini — la taille reste en attente, DropDownClosed
        // replanifiera. La police, elle, part tout de suite
        // (TXT-27 : avant, le bail « une liste est ouverte »
        // retenait aussi la police et le choix fait dans le
        // débordement ne s'appliquait qu'à la fermeture).
        double? taille = null;
        if (!listeTailleOuverte)
        {
            taille = _tailleComboEnAttente;
            _tailleComboEnAttente = null;
        }
        if (police == null && taille == null) return;
        RestaurerPlageCombo();
        bool applique = false;
        if (police != null
            && !string.Equals(
                (_innerBox.Selection.GetPropertyValue(TextElement.FontFamilyProperty) as FontFamily)?.Source,
                police.Source, StringComparison.OrdinalIgnoreCase))
        {
            PoserProprieteSelection(TextElement.FontFamilyProperty, police);
            applique = true;
        }
        if (taille.HasValue
            && !(_innerBox.Selection.GetPropertyValue(TextElement.FontSizeProperty)
                is double actuelleTaille && actuelleTaille == taille.Value))
        {
            PoserProprieteSelection(TextElement.FontSizeProperty, taille.Value);
            applique = true;
        }
        if (listePoliceOuverte || listeTailleOuverte)
        {
            // Liste encore ouverte : appliquer sans voler le
            // focus (Focus() fermerait la liste et le
            // débordement). Le retour à l'éditeur se fera à la
            // fermeture, si le focus est toujours dans la combo.
            if (applique) _refocaliserApresFermetureCombo = true;
        }
        else
        {
            _refocaliserApresFermetureCombo = false;
            _innerBox.Focus();
        }
        if (applique) RefreshBarreOutils();
    }

    // Entrée dans la combo taille éditable : la saisie
    // s'applique tout de suite à la plage capturée (avant, seul
    // LostFocus appliquait — cliquer l'éditeur réduisait la
    // sélection d'abord et la taille partait sur un curseur).
    private void ComboTaille_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Return || _comboTaille == null || _innerBox == null) return;
        if (!EssayerLireTailleSaisie(out double taille)) return;
        e.Handled = true;
        _tailleComboEnAttente = null;
        RestaurerPlageCombo();
        if (!(_innerBox.Selection.GetPropertyValue(TextElement.FontSizeProperty)
                is double actuelle && actuelle == taille))
            PoserProprieteSelection(TextElement.FontSizeProperty, taille);
        _innerBox.Focus();
        RefreshBarreOutils();
    }

    private bool EssayerLireTailleSaisie(out double taille)
    {
        taille = 0;
        string saisie = _comboTaille?.Text ?? string.Empty;
        if (!double.TryParse(saisie, NumberStyles.Float,
                CultureInfo.CurrentCulture, out taille)
            && !double.TryParse(saisie, NumberStyles.Float,
                CultureInfo.InvariantCulture, out taille))
            return false;
        return taille >= 6 && taille <= 200;
    }

    private void ComboTaille_LostFocus(object sender, RoutedEventArgs e)
    {
        // Taille tapée à la main (la combo est éditable) : on
        // l'applique à la perte de focus. Bornée 6 à 200. Culture
        // courante d'abord, invariante en repli ; pas de
        // refocalisation de l'éditeur sur ce chemin (le focus part
        // ailleurs) et garde même-valeur.
        if (_majBarre || _comboTaille == null || _innerBox == null) return;
        if (!EssayerLireTailleSaisie(out double taille)) return;
        // Plage capturée restaurée AVANT de comparer/appliquer :
        // le clic de sortie a pu réduire la sélection, et la
        // taille tapée partait sur un curseur seul.
        RestaurerPlageCombo();
        if (_innerBox.Selection.GetPropertyValue(TextElement.FontSizeProperty)
                is double actuelle && actuelle == taille)
            return;
        _tailleComboEnAttente = null;
        AppliquerProprieteCaractere(TextElement.FontSizeProperty, taille, refocaliser: false);
    }

    #endregion

    #region États actifs de la barre

    // Styles partagés de la barre : couleurs des boutons et des
    // combos (DP ToolbarButtonForeground), style des listes
    // déroulantes. Ne dépendent que des DPs Toolbar* : appliqués
    // à le branchement de la barre et au changement d'un DP
    // Toolbar*, plus à chaque frappe (avant, chaque touche
    // refaisait des ClearValue et des retraits de ressources sur
    // tous les boutons — invalidations en cascade, lag à la
    // frappe).
    private void AppliquerStylesBarre()
    {
        if (!_barreBranchee) return;
        foreach (Control bouton in TousLesBoutonsBarre())
        {
            if (ToolbarButtonForeground != null) bouton.Foreground = ToolbarButtonForeground;
            else bouton.ClearValue(Control.ForegroundProperty);
        }
        if (_comboPolice != null)
        {
            if (ToolbarButtonForeground != null) _comboPolice.Foreground = ToolbarButtonForeground;
            else _comboPolice.ClearValue(Control.ForegroundProperty);
        }
        if (_comboTaille != null)
        {
            if (ToolbarButtonForeground != null) _comboTaille.Foreground = ToolbarButtonForeground;
            else _comboTaille.ClearValue(Control.ForegroundProperty);
        }
        AppliquerStyleListesDeroulantes();
    }

    // Pose un état coché seulement s'il change : poser la même
    // valeur à chaque frappe invalide le bouton pour rien.
    private static void PoserCoche(Controls.Primitives.ToggleButton? bouton, bool valeur)
    {
        if (bouton != null && bouton.IsChecked != valeur) bouton.IsChecked = valeur;
    }

    // Met à jour les états actifs de la barre (gras,
    // alignement...) depuis la sélection courante. Appelé quand
    // le texte change et quand la sélection change (donc à
    // chaque frappe) : chaque pose est gardée par un test
    // d'égalité pour ne pas invalider boutons et combos quand
    // rien n'a changé. La garde _majBarre empêche les handlers
    // des combos de se redéclencher pendant la mise à jour. Les
    // styles (couleurs partagées) vivent dans
    // AppliquerStylesBarre ; l'activation selon le mode
    // d'affichage dans RefreshEtatModeAffichage.
    // Rafraîchissement de la barre coalescé (optimisation
    // 2026-12-04, TXT-08/10) : RefreshBarreOutils est appelée à
    // chaque frappe (TextChanged + SelectionChanged, soit ~2×
    // par caractère) et relit ~9 propriétés de sélection. On la
    // planifie une seule fois par cycle de Dispatcher, à
    // priorité Render : une rafale de frappes sans pompe ne paie
    // qu'un seul rafraîchissement, et l'état affiché reste juste
    // avant le prochain rendu (les lectures après PomperAsync,
    // priorité Background, voient l'état à jour).
    private bool _barreRafraichissementPlanifie;
    // Rafraîchissement de langue coalescé (mandat lents
    // 2026-12-05, TXT-09) : même patron Render que la barre.
    private bool _langueUiPlanifiee;
    // États de barre périmés pendant qu'elle était masquée
    // (ShowToolbar=false) : recalculés à sa réapparition.
    private bool _barreSale;

    private void ToolbarBorder_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_barreSale && _toolbarBorder?.Visibility == Visibility.Visible)
        {
            _barreSale = false;
            RefreshBarreOutils();
        }
    }

    private void RefreshBarreOutils()
    {
        if (!_barreBranchee || _innerBox == null) return;
        if (_barreRafraichissementPlanifie) return;
        _barreRafraichissementPlanifie = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Render, () =>
        {
            _barreRafraichissementPlanifie = false;
            RefreshBarreOutilsImmediate();
        });
    }

    private void RefreshBarreOutilsImmediate()
    {
        if (!_barreBranchee || _innerBox == null) return;
        // Barre masquée (ShowToolbar=false) : les états sont
        // recalculés à sa réapparition (IsVisibleChanged) ; les
        // recalculer à chaque frappe d'un champ sans barre visible
        // est du travail perdu.
        if (_toolbarBorder != null && _toolbarBorder.Visibility != Visibility.Visible)
        {
            _barreSale = true;
            return;
        }
        _majBarre = true;
        try
        {
            TextSelection sel = _innerBox.Selection;

            // États actifs (valeur mixte = UnsetValue -> décoché).
            PoserCoche(_btnGras, sel.GetPropertyValue(TextElement.FontWeightProperty)
                is FontWeight poidsG && poidsG == FontWeights.Bold);
            PoserCoche(_btnItalique, sel.GetPropertyValue(TextElement.FontStyleProperty)
                is FontStyle styleI && styleI == FontStyles.Italic);
            PoserCoche(_btnSouligne, DecorationPresente(sel, TextDecorationLocation.Underline));
            PoserCoche(_btnBarre, DecorationPresente(sel, TextDecorationLocation.Strikethrough));
            // Surligneur coché quand la sélection porte déjà la
            // couleur courante (même règle que la bascule).
            PoserCoche(_btnSurligneur, sel.GetPropertyValue(TextElement.BackgroundProperty)
                is SolidColorBrush fond && fond.Color == _dernierSurligneur);

            // Alignement du paragraphe sous le curseur.
            Paragraph? para = sel.Start.Paragraph;
            TextAlignment alignement = para?.TextAlignment ?? TextAlignment.Left;
            PoserCoche(_btnAlignGauche, alignement == TextAlignment.Left);
            PoserCoche(_btnAlignCentre, alignement == TextAlignment.Center);
            PoserCoche(_btnAlignDroite, alignement == TextAlignment.Right);
            PoserCoche(_btnAlignJustifie, alignement == TextAlignment.Justify);

            // Puces / numéros : le paragraphe est-il dans une liste ?
            // (Paragraphe -> ListItem -> List : on remonte les parents.)
            List? liste = ListeParente(para);
            PoserCoche(_btnPuces, liste != null && liste.MarkerStyle == TextMarkerStyle.Disc);
            PoserCoche(_btnNumeros, liste != null && liste.MarkerStyle == TextMarkerStyle.Decimal);

            // Annuler / rétablir (désactivés en aperçu et en
            // lecture seule, comme le reste de la mise en forme —
            // audit 2026-12-05, équipe 3).
            bool peutAnnuler = _innerBox.CanUndo && !MarkdownPreview && !IsReadOnly;
            bool peutRetablir = _innerBox.CanRedo && !MarkdownPreview && !IsReadOnly;
            if (_btnAnnuler != null && _btnAnnuler.IsEnabled != peutAnnuler)
                _btnAnnuler.IsEnabled = peutAnnuler;
            if (_btnRetablir != null && _btnRetablir.IsEnabled != peutRetablir)
                _btnRetablir.IsEnabled = peutRetablir;

            // Police / taille de la sélection (posées seulement si
            // elles changent : poser SelectedItem/Text à chaque
            // frappe relançait la machinerie des combos).
            // Combo en cours d'usage (liste ouverte ou focus
            // clavier) : ne pas ré-écrire sa valeur, le refresh
            // luttait contre le choix/saisie de l'utilisateur.
            if (_comboPolice != null && !_comboPolice.IsDropDownOpen
                && !_comboPolice.IsKeyboardFocusWithin)
            {
                FontFamily? police = sel.GetPropertyValue(TextElement.FontFamilyProperty) as FontFamily;
                if (!Equals(_comboPolice.SelectedItem, police))
                    _comboPolice.SelectedItem = police;
            }
            if (_comboTaille != null && !_comboTaille.IsDropDownOpen
                && !_comboTaille.IsKeyboardFocusWithin)
            {
                object taille = sel.GetPropertyValue(TextElement.FontSizeProperty);
                string texteTaille = taille is double tt
                    ? tt.ToString("0.#", CultureInfo.InvariantCulture)
                    : string.Empty;
                if (_comboTaille.Text != texteTaille) _comboTaille.Text = texteTaille;
            }

            // Barres de couleur (couleur de la sélection, sinon
            // dernière couleur) : nouveau pinceau seulement si la
            // couleur affichée change.
            if (_barreCouleurTexte != null)
            {
                Media.Color couleur = CouleurSelection(
                    TextElement.ForegroundProperty, _derniereCouleurTexte);
                if ((_barreCouleurTexte.Fill as SolidColorBrush)?.Color != couleur)
                    _barreCouleurTexte.Fill = PinceauHelper.Gele(couleur);
            }
            if (_barreSurligneur != null)
            {
                Media.Color couleur = CouleurSelection(
                    TextElement.BackgroundProperty, _dernierSurligneur);
                if ((_barreSurligneur.Fill as SolidColorBrush)?.Color != couleur)
                    _barreSurligneur.Fill = PinceauHelper.Gele(couleur);
            }

            // Bascule Markdown : l'état coché suit la propriété.
            PoserCoche(_btnBasculeApercu, MarkdownPreview);
        }
        finally
        {
            _majBarre = false;
        }
        _barreSale = false; // états recalculés : plus rien de périmé
    }

    // Coché seulement si la décoration est portée par tous
    // les segments texte (même lecture par segments que
    // SelectionIsUnderline/Strikethrough, journal 289
    // FMT-18 : des collections différentes entre segments —
    // souligné+barré vs souligné — rendaient UnsetValue et
    // décochaient le bouton alors que tout est souligné).
    private static bool DecorationPresente(TextSelection sel, TextDecorationLocation emplacement)
        => EtatDecorationPlage(sel, emplacement) == true;

    private static List? ListeParente(Paragraph? para)
    {
        DependencyObject? parent = para?.Parent;
        while (parent != null)
        {
            if (parent is List liste) return liste;
            parent = parent switch
            {
                TextElement element => element.Parent,
                FrameworkContentElement element => element.Parent,
                _ => null
            };
        }
        return null;
    }

    private Media.Color CouleurSelection(DependencyProperty propriete, Media.Color defaut)
    {
        if (_innerBox == null) return defaut;
        TextSelection selection = _innerBox.Selection;
        // Curseur réduit en fin de plage colorée (push 234,
        // STY-06) : après la fermeture de la palette, la
        // sélection est réduite au curseur à la frontière
        // entre le texte coloré et le suivant ; lu à cette
        // frontière, GetPropertyValue rend la couleur du
        // caractère suivant (noir hérité), et le
        // rafraîchissement différé écrasait la barre posée
        // en synchrone par AppliquerCouleurTexte. Si le
        // caractère précédant le curseur porte la dernière
        // couleur choisie, c'est elle la couleur courante
        // (celle qu'un clic sur le bouton appliquerait).
        // Sélection vide seulement : une mise en forme de
        // frappe explicite reste lue sur la sélection
        // elle-même quand le caractère précédent ne porte
        // pas la dernière couleur.
        if (selection.IsEmpty)
        {
            TextPointer debut = selection.Start;
            TextPointer? avant = debut.GetNextInsertionPosition(
                LogicalDirection.Backward);
            if (avant != null && avant.CompareTo(debut) < 0
                && new TextRange(avant, debut).GetPropertyValue(propriete)
                    is SolidColorBrush precedent
                && precedent.Color == defaut)
            {
                return defaut;
            }
        }
        if (selection.GetPropertyValue(propriete) is SolidColorBrush pinceau)
        {
            return pinceau.Color;
        }
        return defaut;
    }

    private IEnumerable<Control> TousLesBoutonsBarre()
    {
        Control?[] boutons =
        {
            _btnGras, _btnItalique, _btnSouligne, _btnBarre,
            _btnCouleurTexte, _btnSurligneur,
            _btnAlignGauche, _btnAlignCentre, _btnAlignDroite, _btnAlignJustifie,
            _btnPuces, _btnNumeros, _btnAnnuler, _btnRetablir, _btnEffacer,
            _btnRecherche, _btnBasculeApercu
        };
        foreach (Control? bouton in boutons)
        {
            if (bouton != null) yield return bouton;
        }
    }

    #endregion

    #region Barre d'outils (langue embarquée v55, bascule, recherche, statut, molette)

    // --- Langue de l'interface du contrôle ---
    // Textes embarqués (FR/EN/DE/ES) : le contrôle se suffit à
    // lui-même, sans le gestionnaire de langue (fonctionnalité
    // de la vitrine, déménagée en v55). La résolution — langue
    // effective (UiLanguage, sinon Language héritée), clé de
    // table, langue du correcteur — vit dans LanguageResolver
    // (Common.cs, v56), partagée avec les contrôles qui auront
    // leurs propres textes ; les textes vivent dans la table
    // partagée StringTable (Common.cs, v59, Lot 2A).
    // Hors des 4 langues, les textes retombent en anglais et le
    // correcteur garde la Language héritée telle quelle
    // (Samuel, 2026-12-01).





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

    // Rafraîchit tout ce qui dépend de la langue : infobulles,
    // barre de statut, correcteur. Appelé au changement de
    // UiLanguage, au changement de la Language héritée et au
    // Loaded. Chaque méthode appelée garde ses champs null.
    // Deux vitesses (résiduels 2026-12-06) : les noms UIA,
    // les infobulles et le texte de statut sont posés TOUT
    // DE SUITE — ce sont des poses de propriétés de
    // dépendance (AutomationProperties.Name, ToolTip, Text,
    // Content), sans layout forcé : l'invalidation de
    // mesure est déjà coalescée par WPF, et reposer les
    // mêmes chaînes (instances de la table) est un no-op
    // du moteur de propriétés. Un lecteur d'écran (ou un
    // client UIA) qui lit le nom d'un bouton dans la même
    // pile que la pose de UiLanguage voit donc le nouveau
    // nom, comme le nom d'un Button natif suit son
    // Content de façon synchrone. Le correcteur, lui,
    // reste coalescé au Render : poser Language sur les
    // boîtes + basculer SpellCheck recharge le
    // dictionnaire et rebalaye le document — c'est le
    // coût dominant mesuré de TXT-09 (rafale de 500
    // bascules), et le différer d'une frame ne change
    // rien de visible (les soulignés se recalculent de
    // toute façon en différé). Le RefreshLangueUi
    // différé reste le filet de rattrapage : template
    // appliqué après la pose synchrone (champs encore
    // null), il repose tout au Render.
    private void PlanifierRefreshLangueUi()
    {
        // Caches de la barre de statut invalidés tout de suite :
        // poser UiLanguage puis Text dans la même pile écrivait les
        // compteurs dans l'ancien format jusqu'au Render. Nuller
        // deux champs est gratuit ; le prochain RefreshStatusBar
        // reconstruit dans la nouvelle langue.
        _formatStatutCache = null;
        _texteTronqueCache = null;
        // Noms UIA / infobulles / statut synchrones (voir
        // ci-dessus) : largeurs de barre invalidées aussi
        // tout de suite, la remesure attend le layout.
        _largeursBarreCache.Clear();
        RefreshTextesBarreOutils();
        RefreshStatusBar();
        if (_langueUiPlanifiee) return;
        _langueUiPlanifiee = true;
        Dispatcher.BeginInvoke(DispatcherPriority.Render, () =>
        {
            _langueUiPlanifiee = false;
            RefreshLangueUi();
        });
    }

    private void RefreshLangueUi()
    {
        // Les libellés de barre changent de langue : largeurs
        // naturelles à remesurer (gel L5F-04 round 2).
        _largeursBarreCache.Clear();
        _formatStatutCache = null; // la langue a pu changer
        _texteTronqueCache = null;
        RefreshTextesBarreOutils();
        RefreshStatusBar();
        RefreshLangueCorrecteur();
    }

    // (Ré)applique les textes de la barre dans la langue active :
    // infobulles des boutons et des combos, libellé de la bascule,
    // titres de la popup de recherche. Appelé au branchement de la
    // barre et à chaque changement de langue (RefreshLangueUi).
    private void RefreshTextesBarreOutils()
    {
        // Nom UIA = même libellé localisé que l'infobulle : sans
        // Name, le peer du bouton annonce son glyphe (« B », « I »…)
        // comme nom ; l'infobulle ne voyage qu'en HelpText.
        static void Nommer(FrameworkElement? element, string texte)
        {
            if (element == null) return;
            element.ToolTip = texte;
            // SetName conditionnel (lot 262, rapport
            // anomalies UIA §2/§6.2) : reposer le même nom
            // sur les ~20 éléments de la barre à chaque
            // refresh invalide le sous-arbre et le cadre
            // relève ItemStatus par comparaison de cache
            // UpdateSubtree — doublon prouvé au piège
            // latence (2 livraisons par bascule de langue,
            // ColorPicker sans barre = 1), qui alimente la
            // file du cœur natif. Nom inchangé : aucun
            // SetName, aucun événement ajouté ni retiré
            // (les noms changent réellement à la bascule
            // de langue, ce chemin-là est inchangé).
            if (!string.Equals(AutomationProperties.GetName(element), texte, StringComparison.Ordinal))
                AutomationProperties.SetName(element, texte);
        }
        Nommer(_comboPolice, TexteLangue("RichTextBox_Toolbar_Font", "Font"));
        Nommer(_comboTaille, TexteLangue("RichTextBox_Toolbar_Size", "Size"));
        Nommer(_btnGras, TexteLangue("RichTextBox_Toolbar_Bold", "Bold"));
        Nommer(_btnItalique, TexteLangue("RichTextBox_Toolbar_Italic", "Italic"));
        Nommer(_btnSouligne, TexteLangue("RichTextBox_Toolbar_Underline", "Underline"));
        Nommer(_btnBarre, TexteLangue("RichTextBox_Toolbar_Strikethrough", "Strikethrough"));
        Nommer(_btnCouleurTexte, TexteLangue("RichTextBox_Toolbar_TextColor", "Text color (chevron: choose color)"));
        Nommer(_btnSurligneur, TexteLangue("RichTextBox_Toolbar_Highlight", "Highlight (chevron: choose color)"));
        Nommer(_btnAlignGauche, TexteLangue("RichTextBox_Toolbar_AlignLeft", "Align left"));
        Nommer(_btnAlignCentre, TexteLangue("RichTextBox_Toolbar_AlignCenter", "Align center"));
        Nommer(_btnAlignDroite, TexteLangue("RichTextBox_Toolbar_AlignRight", "Align right"));
        Nommer(_btnAlignJustifie, TexteLangue("RichTextBox_Toolbar_Justify", "Justify"));
        Nommer(_btnPuces, TexteLangue("RichTextBox_Toolbar_Bullets", "Bullets"));
        Nommer(_btnNumeros, TexteLangue("RichTextBox_Toolbar_Numbering", "Numbering"));
        Nommer(_btnAnnuler, TexteLangue("RichTextBox_Toolbar_Undo", "Undo"));
        Nommer(_btnRetablir, TexteLangue("RichTextBox_Toolbar_Redo", "Redo"));
        Nommer(_btnEffacer, TexteLangue("RichTextBox_Toolbar_ClearFormatting", "Clear formatting"));
        Nommer(_btnRecherche, TexteLangue("RichTextBox_Toolbar_Search", "Search"));
        Nommer(_btnBasculeApercu, TexteLangue("RichTextBox_Toolbar_MarkdownTooltip", "Switch between source and preview"));
        if (_texteBasculeApercu != null) _texteBasculeApercu.Text = TexteLangue("RichTextBox_Toolbar_Markdown", "Source ⇄ Preview");
        Nommer(_hamburgerBtn, TexteLangue("RichTextBox_Toolbar_MoreTools", "More tools"));
        if (_texteTitreRecherche != null) _texteTitreRecherche.Text = TexteLangue("RichTextBox_Search_Title", "Search in the text");
        if (_champRecherche != null)
        {
            string nomChampRecherche = TexteLangue("RichTextBox_Search_Title", "Search in the text");
            if (!string.Equals(AutomationProperties.GetName(_champRecherche), nomChampRecherche, StringComparison.Ordinal))
                AutomationProperties.SetName(_champRecherche, nomChampRecherche);
        }
        if (_btnRechercheSuivant != null) _btnRechercheSuivant.Content = TexteLangue("RichTextBox_Search_Next", "Next");
        if (_btnRecherchePrecedent != null) _btnRecherchePrecedent.Content = TexteLangue("RichTextBox_Search_Previous", "Previous");
    }

    /// <summary>
    /// En aperçu Markdown, les boutons de mise en forme
    /// sont désactivés — sauf la bascule Source ⇄ Aperçu, qui doit
    /// rester cliquable pour revenir à l'édition (l'ancien trigger
    /// désactivait toute la barre, bascule comprise), et le bouton
    /// de recherche.
    /// La bascule n'est visible qu'en mode Markdown (v58, demande
    /// Samuel) : cachée tant que l'aperçu n'a jamais été activé,
    /// visible et épinglée ensuite (vue Source comprise, pour
    /// pouvoir retourner à l'aperçu).
    /// </summary>
    private void RefreshEtatModeAffichage()
    {
        if (!_barreBranchee) return;
        if (MarkdownPreview) _basculeMarkdownVisible = true;
        bool basculeVisibleAvant = _btnBasculeApercu?.Visibility == Visibility.Visible;
        if (_btnBasculeApercu != null)
        {
            _btnBasculeApercu.Visibility = _basculeMarkdownVisible
                ? Visibility.Visible
                : Visibility.Collapsed;
        }
        foreach (FrameworkElement item in _barreItems)
        {
            // Lecture seule : la mise en forme est désactivée comme en
            // aperçu ; recherche et bascule restent actives.
            bool actif = item == _btnBasculeApercu
                || item == _btnRecherche
                || (!MarkdownPreview && !IsReadOnly);
            if (item.IsEnabled != actif) item.IsEnabled = actif;
        }
        if (_hamburgerBtn != null) _hamburgerBtn.IsEnabled = true;
        // La bascule vient d'apparaître (première activation de
        // l'aperçu) : la remesurer épinglée dans la barre.
        if (!basculeVisibleAvant && _basculeMarkdownVisible) PlanifierRefreshDebordement();
    }

    /// <summary>
    /// Barre de statut : visibilité (ShowStatusBar) et
    /// texte des compteurs dans la langue effective (UiLanguage ou Language héritée).
    /// </summary>
    private void RefreshStatusBar()
    {
        // Visibilite : le trigger du template sur ShowStatusBar
        // (voir le template XAML) — elle ne depend que de
        // ShowStatusBar, jamais de ShowToolbar ni de MarkdownPreview
        // : barre d'outils et compteurs restent visibles ensemble,
        // dans tous les modes. Ici on ne pose que le texte.
        if (_statusText == null) return;
        // Format mis en cache : RefreshStatusBar part à chaque
        // frappe, la résolution de langue ne se refait qu'au
        // changement de langue (RefreshLangueUi).
        string format = _formatStatutCache ??=
            TexteLangue("RichTextBox_StatusBar", "{0} words · {1} characters");
        string texteStatut;
        try
        {
            texteStatut = string.Format(CultureInfo.CurrentCulture, format, WordCount, CharacterCount);
        }
        catch (FormatException)
        {
            // Format cassé (accolade orpheline...) : repli anglais,
            // jamais de plantage pour un compteur.
            texteStatut = string.Format(CultureInfo.CurrentCulture,
                "{0} words · {1} characters", WordCount, CharacterCount);
        }
        // Aperçu tronqué par les plafonds du parseur : la mention
        // suit les compteurs tant que le rendu est tronqué ; elle
        // disparaît dès que le rendu redevient complet.
        if (MarkdownPreview && _apercuTronque)
        {
            string mention = _texteTronqueCache ??=
                TexteLangue("RichTextBox_PreviewTruncated", "preview truncated");
            texteStatut += " · " + mention;
        }
        _statusText.Text = texteStatut;
    }

    /// <summary>
    /// Repose la langue du correcteur sur la langue effective
    /// et force le rechargement du dictionnaire.
    /// </summary>
    private void RefreshLangueCorrecteur()
    {
        XmlLanguage langue = LangueCorrecteur();
        if (_innerBox != null) _innerBox.Language = langue;
        if (_previewBox != null) _previewBox.Language = langue;
        if (_innerBox != null && SpellCheckEnabled)
        {
            // Le dictionnaire se choisit à l'activation : on
            // réactive pour qu'il recharge dans la nouvelle langue.
            SpellCheck.SetIsEnabled(_innerBox, false);
            SpellCheck.SetIsEnabled(_innerBox, true);
        }
    }

    /// <summary>
    /// Langue du correcteur : culture canonique de la langue
    /// effective pour les 4 langues du correcteur WPF (fr-FR /
    /// en-US / de-DE / es-ES). Hors des 4, une UiLanguage posée
    /// gagne : UiLanguage="it-IT" donne un correcteur
    /// italien même si la Language héritée est fr-FR — avant, la
    /// branche « hors des 4 » du résolveur retournait l'héritée
    /// en ignorant UiLanguage. Sans UiLanguage, l'héritée est
    /// gardée telle quelle (pas de forçage en anglais : un
    /// correcteur italien hérité reste italien). Une étiquette
    /// UiLanguage illisible retombe sur l'héritée, jamais de
    /// plantage. Les textes, eux, restent en anglais hors des
    /// 4 langues (règle v55). Résolution partagée :
    /// LanguageResolver (Common.cs, v56) pour les 4 langues.
    /// </summary>
    private XmlLanguage LangueCorrecteur()
    {
        string ui = (UiLanguage ?? string.Empty).Trim();
        string primaire = LanguageResolver.PrimarySubtag(
            LanguageResolver.EffectiveTag(UiLanguage, Language.IetfLanguageTag));
        if (ui.Length == 0 || primaire is "fr" or "de" or "es" or "en")
            return LanguageResolver.SpellCheckLanguage(UiLanguage, Language);
        try
        {
            return XmlLanguage.GetLanguage(ui);
        }
        catch (ArgumentException)
        {
            return Language;
        }
    }

    /// <summary>
    /// Molette sur l'éditeur ou l'aperçu : elle fait
    /// défiler le texte, pas la page derrière — le contrôle se
    /// suffit à lui-même, sans code dans la fenêtre hôte (A1). Quand
    /// l'éditeur est déjà en haut / en bas, la molette est relayée
    /// à la page (un seul défilement, jamais les deux — v54, lot J).
    /// Même motif que ComboBoxCustom.
    /// </summary>
    private void Editeur_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        // Delta = 0 avalé avant tout, même WheelScrollEnabled =
        // false (doctrine VAL-34, re-vérification adverse
        // 2026-12-06) : le OnMouseWheel natif du ScrollViewer
        // interne ferait MouseWheelUp en bulle (Delta non < 0 =
        // haut) — un Delta 0 ne défile rien, ni ici ni à la page.
        if (e.Delta == 0) { e.Handled = true; return; }
        // WheelScrollEnabled = false : notre interception tunnel ne
        // fait rien — ni défilement maison, ni relais à la page. Le
        // ScrollViewer interne défile en bulle comme un RichTextBox
        // WPF plain ; un ancêtre ScrollViewerCustom relaie encore
        // aux bouts par son propre arbitrage.
        if (!WheelScrollEnabled) return;
        if (sender is not Controls.RichTextBox boite) return;
        ScrollViewer? scroll;
        if (boite == _innerBox)
        {
            scroll = ObtenirScrollViewerInterne(boite, ref _scrollEditeur);
        }
        else if (boite == _previewBox)
        {
            scroll = ObtenirScrollViewerInterne(boite, ref _scrollApercu);
        }
        else return;
        // Template interne pas encore applique (aucun ScrollViewer
        // dans l'arbre) : on laisse la molette suivre son chemin
        // normal, aucun plantage.
        if (scroll == null) return;
        // Déférence aux défilables imbriqués : un ComboBox fermé +
        // focusé, une liste, un viewer ou un NumericUpDown hébergé
        // dans un bloc (BlockUIContainer) consomme sa molette avant
        // le texte — sans cette déférence, le tunnel de l'éditeur
        // défilait le texte par-dessus (le natif, en bulle, donne la
        // priorité au plus profond capable).
        if (WheelScrollHelper.SourceDansDefilableInterne(
                e.OriginalSource as DependencyObject, boite, scroll, e, out bool avale))
        {
            if (avale) e.Handled = true;
            return;
        }
        // Molette sur le champ d'edition d'un bloc : le tunnel passe
        // par previewBox avant d'atteindre le TextBox du bloc, donc
        // c'est l'apercu qui defile (et e.Handled empeche le
        // ScrollViewer interne du TextBox de defiler aussi). Aux
        // bouts, on relaie a la page (voir ci-dessous).
        if (!DefilerMolette(scroll, e)) RelayerMoletteAuParent(e);
    }

    // Arbitrage de la page (VAL-64 D) : vrai si le ScrollViewer
    // de la boîte VISIBLE (aperçu si MarkdownPreview, éditeur
    // sinon) peut défiler dans le sens de e ET si la source de e
    // est dans cette boîte (elle-même comprise). ScrollViewerCustom
    // s'en sert dans sa remontée tunnel : le ScrollViewer interne
    // est un descendant de la boîte, la remontée depuis la boîte
    // ne le rencontre jamais — sans cette réponse, la page
    // défilait et posait Handled avant Editeur_PreviewMouseWheel.
    // Source hors boîte visible (barre d'outils, bord du contrôle) :
    // faux, la page garde son arbitrage actuel. Au bout : faux,
    // la page relaie. WheelScrollEnabled ne gate pas la réponse :
    // à vrai l'éditeur défile en tunnel, à faux la bulle native
    // défile — dans les deux cas la page ne doit pas défiler à la
    // place quand la boîte peut défiler. Boîte ou template absents :
    // faux (aucun défilement possible, la page arbitre).
    internal bool PeutDefilerSensInterne(MouseWheelEventArgs e)
    {
        Controls.RichTextBox? boite = MarkdownPreview ? _previewBox : _innerBox;
        if (boite == null) return false;
        if (!EstDescendantDe(e.OriginalSource as DependencyObject, boite)) return false;
        ScrollViewer? scroll = MarkdownPreview
            ? ObtenirScrollViewerInterne(boite, ref _scrollApercu)
            : ObtenirScrollViewerInterne(boite, ref _scrollEditeur);
        return scroll != null && WheelScrollHelper.PeutDefilerSens(scroll, e);
    }

    // ScrollViewer interne trouve paresseusement, revalide a
    // chaque usage : si le template du RichTextBox interne a ete
    // reapplique (theme/style), l'ancien ScrollViewer n'est plus
    // dans l'arbre de boite — defiler dedans ne ferait rien en
    // avalant la molette. On le re-cherche.
    private static ScrollViewer? ObtenirScrollViewerInterne(
        Controls.RichTextBox boite, ref ScrollViewer? cache)
    {
        if (cache != null && !EstDescendantDe(cache, boite)) cache = null;
        return cache ??= TrouverScrollViewerInterne(boite);
    }

    // Editeur deja en haut / en bas (ou texte trop court pour
    // defiler) : le ScrollViewer interne de WPF avalerait quand
    // meme la molette (il marque l'evenement traite meme sans
    // bouger), la page derriere ne defilerait jamais quand le
    // curseur est sur le controle. On relaie un nouvel evenement
    // MouseWheel depuis le controle : il remonte aux ancetres (le
    // ScrollViewer de la page) sans repasser par l'editeur — un
    // seul defilement, pas de double. Pas de boucle : le nouvel
    // evenement est un MouseWheel (bulle), pas un
    // PreviewMouseWheel, notre handler ne se redeclenche pas.
    private void RelayerMoletteAuParent(MouseWheelEventArgs e)
    {
        if (e.Delta == 0) return;
        var relaye = new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta)
        {
            RoutedEvent = Mouse.MouseWheelEvent,
            Source = this
        };
        RaiseEvent(relaye);
        e.Handled = true;
    }

    private void Editeur_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        // Clic dans le texte : on referme les popups de couleur
        // (StaysOpen=true depuis la v53, P10).
        FermerPopupsCouleur();
    }

    // Fait défiler le ScrollViewer interne à la molette, sans
    // dépasser les bouts. Vrai (e.Handled posé par le helper)
    // quand le viewer a consommé l'événement ; faux quand il
    // est déjà au bout dans le sens voulu — l'appelant décide
    // alors du relais au parent.
    // Délégation complète à WheelScrollHelper.ScrollInnerList
    // (audit v59 équipe 3 C1, RA5.8 : un seul mécanisme) :
    // boucle LineUp/LineDown sans relire l'offset entre les
    // pas — l'IScrollInfo enfile les pas et définit la taille
    // d'une ligne (ligne de texte pour TextBoxView/
    // FlowDocumentView : ~48 px/cran, là où l'ancienne cible
    // directe déduisait le pas de CanContentScroll — 1 pour
    // l'éditeur, donc 3 px/cran). Le helper couvre aussi le
    // mode page (WheelScrollLines = -1), Shift+molette
    // horizontal et l'accumulation haute résolution par
    // viewer ; il consomme (Handled) dès que le viewer peut
    // défiler dans le sens, même avant un cran accumulé
    // complet — pas de relais intempestif à la page. Gardes
    // v57 (W1/W2) : Delta = int.MinValue sûr, itérations
    // bornées avec saut au bout.
    private static bool DefilerMolette(ScrollViewer scroll, MouseWheelEventArgs e)
    {
        WheelScrollHelper.ScrollInnerList(scroll, e);
        return e.Handled;
    }

    // Cherche le ScrollViewer interne dans l'arbre visuel (il
    // n'a pas de nom : on descend depuis la racine). Même helper
    // que dans ComboBoxCustom / ListBoxCustom. Gardes Visual /
    // Visual3D : un FlowDocument (ni l'un ni l'autre) ferait
    // planter VisualTreeHelper.GetChildrenCount.
    private static ScrollViewer? TrouverScrollViewerInterne(DependencyObject? racine)
    {
        if (racine is not Visual && racine is not Media.Media3D.Visual3D) return null;
        int enfants = VisualTreeHelper.GetChildrenCount(racine);
        for (int i = 0; i < enfants; i++)
        {
            DependencyObject enfant = VisualTreeHelper.GetChild(racine, i);
            if (enfant is ScrollViewer scroll) return scroll;
            if (enfant is Visual || enfant is Media.Media3D.Visual3D)
            {
                ScrollViewer? trouve = TrouverScrollViewerInterne(enfant);
                if (trouve != null) return trouve;
            }
        }
        return null;
    }

    /// <summary>
    /// Une liste déroulante police/taille vient de s'ouvrir (v53,
    /// P10) : on branche la molette sur le ScrollViewer de la
    /// liste. Le menu hamburger n'est plus refermé ici (audit
    /// 2026-12-05, équipe 3) : fermer le débordement sur
    /// DropDownOpened arrachait la capture au moment où la liste
    /// s'ouvrait ; le transfert de capture natif des popups
    /// suffit — à valider visuellement sur Windows (TXT-27).
    /// </summary>
    // Sélection capturée à l'ouverture d'une combo de barre :
    // cliquer la combo peut réduire/perdre la sélection de
    // l'éditeur, et la taille/police choisie s'appliquait
    // alors à un curseur seul — « la taille marche pas »
    // (rapport Samuel 2026-12-16). On restaure la plage
    // capturée avant d'appliquer.
    private TextPointer? _plageComboDebut;
    private TextPointer? _plageComboFin;

    // Capture au plus tôt (clic sur la combo, arrivée du focus
    // clavier, ouverture de la liste) : à DropDownOpened seul,
    // le clic/focus avait déjà pu réduire la sélection.
    private void Combo_CapturePlage(object sender, RoutedEventArgs e)
        => CapturerPlageCombo();

    private void CapturerPlageCombo()
    {
        if (_innerBox != null && !_innerBox.Selection.IsEmpty)
        {
            _plageComboDebut = _innerBox.Selection.Start;
            _plageComboFin = _innerBox.Selection.End;
        }
        else
        {
            // Curseur seul : aucune plage à restaurer, le choix
            // arme le format de frappe à la position courante.
            _plageComboDebut = null;
            _plageComboFin = null;
        }
    }

    private void Combo_DropDownOpened(object? sender, EventArgs e)
    {
        CapturerPlageCombo();
        if (sender is Controls.ComboBox combo) AttacherMoletteListeDeroulante(combo);
    }

    private void RestaurerPlageCombo()
    {
        if (_innerBox == null || _plageComboDebut == null || _plageComboFin == null) return;
        try
        {
            if (_plageComboDebut.CompareTo(_plageComboFin) < 0)
                _innerBox.Selection.Select(_plageComboDebut, _plageComboFin);
        }
        catch (Exception) { /* plage périmée : sélection courante gardée */ }
    }

    // Liste interne refermée (TXT-27) : si la désactivation
    // de la fenêtre avait été sautée parce que cette liste
    // était ouverte et que l'utilisateur a réellement changé
    // d'application entre-temps, la fermeture différée part
    // maintenant (fenêtre toujours inactive, plus aucune
    // liste interne ouverte).
    private void Combo_DropDownClosed(object? sender, EventArgs e)
    {
        // Choix fait dans la liste : appliquer maintenant que le
        // commit de la combo est terminé.
        if (_policeComboEnAttente != null || _tailleComboEnAttente != null)
            PlanifierApplicationCombo();
        else if (_refocaliserApresFermetureCombo)
        {
            // Police déjà appliquée liste ouverte (TXT-27) :
            // rendre le focus à l'éditeur, mais seulement s'il
            // est toujours dans une combo au moment différé —
            // un clic extérieur qui a fermé la liste a déjà
            // posé le focus sur sa cible, on ne le lui vole pas.
            _refocaliserApresFermetureCombo = false;
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
            {
                if (_innerBox == null || IsReadOnly || ListeInterneOuverte()) return;
                if ((_comboPolice?.IsKeyboardFocusWithin ?? false)
                    || (_comboTaille?.IsKeyboardFocusWithin ?? false))
                    _innerBox.Focus();
            }));
        }
        PlanifierFermetureSiInactive();
    }

    private void AttacherMoletteListeDeroulante(Controls.ComboBox combo)
    {
        // La liste est dans la Popup PART_Popup du template : on
        // cherche son ScrollViewer (pas de nom, on descend depuis
        // l'enfant de la Popup) et on branche la molette, une seule
        // fois par ScrollViewer (même motif que ComboBoxCustom, v38).
        if (combo.Template?.FindName("PART_Popup", combo) is not Controls.Primitives.Popup popup) return;
        ScrollViewer? scroll = TrouverScrollViewerInterne(popup.Child);
        if (scroll == null || !_moletteListesAttachee.Add(scroll)) return;
        scroll.PreviewMouseWheel += ListeDeroulante_PreviewMouseWheel;
    }

    private void ListeDeroulante_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        // Delta = 0 avalé avant tout, même WheelScrollEnabled =
        // false (doctrine VAL-34, re-vérification adverse
        // 2026-12-06) : le natif ferait MouseWheelUp en bulle.
        if (e.Delta == 0) { e.Handled = true; return; }
        // WheelScrollEnabled = false : le ScrollViewer de la liste
        // défile en bulle comme un ComboBox WPF plain (il consomme
        // aux bouts, la page derrière la Popup ne défile pas).
        if (!WheelScrollEnabled) return;
        // Liste deroulante ouverte : pas de relais a la page (la
        // Popup est ouverte, la page derriere ne doit pas defiler).
        // Aux bouts, la molette est consommée explicitement ici
        // (avant, on comptait sur le OnMouseWheel natif du
        // ScrollViewer de la liste pour l'avaler).
        if (sender is ScrollViewer scroll && !DefilerMolette(scroll, e))
            e.Handled = true;
    }

    /// <summary>
    /// Style des listes déroulantes police/taille : fond
    /// et texte via les pinceaux système de la liste (la Popup du
    /// template les lit en DynamicResource), bordure posée sur la
    /// combo (elle sert aussi au champ fermé — voir le doc de la DP).
    /// </summary>
    private void AppliquerStyleListesDeroulantes()
    {
        foreach (Controls.ComboBox? combo in new[] { _comboPolice, _comboTaille })
        {
            if (combo == null) continue;
            if (ToolbarDropDownBackground != null)
                combo.Resources[SystemColors.WindowBrushKey] = ToolbarDropDownBackground;
            else
                combo.Resources.Remove(SystemColors.WindowBrushKey);
            if (ToolbarDropDownForeground != null)
                combo.Resources[SystemColors.WindowTextBrushKey] = ToolbarDropDownForeground;
            else
                combo.Resources.Remove(SystemColors.WindowTextBrushKey);
            if (ToolbarDropDownBorderBrush != null)
                combo.BorderBrush = ToolbarDropDownBorderBrush;
            else
                combo.ClearValue(Control.BorderBrushProperty);
        }
    }

    private void FermerPopupsCouleur()
    {
        if (_popupCouleurTexte != null) _popupCouleurTexte.IsOpen = false;
        if (_popupSurligneur != null) _popupSurligneur.IsOpen = false;
    }

    private void FermerPopupDebordement()
    {
        if (_overflowPopup != null) _overflowPopup.IsOpen = false;
    }

    // Focus orphelin : les boutons relégués au menu hamburger
    // tiennent le focus clavier pendant l'ouverture ; fermé avec
    // le focus dedans (bascule hamburger, fermeture
    // programmatique avant l'ouverture d'une autre popup), il
    // retombe à null. On rend le focus à la boîte active dans ce
    // seul cas ; les chemins qui focalisent ensuite (recherche,
    // couleurs) posent leur propre focus après.
    private void OverflowPopup_Opened(object? sender, EventArgs e)
        => AttacherSuiviPopups();

    private void OverflowPopup_Closed(object? sender, EventArgs e)
    {
        if ((_popupCouleurTexte?.IsOpen ?? false) == false
            && (_popupSurligneur?.IsOpen ?? false) == false)
            DetacherSuiviPopups();
        if (Keyboard.FocusedElement == null && IsEnabled)
        {
            if (MarkdownPreview) _previewBox?.Focus();
            else _innerBox?.Focus();
        }
    }

    // Mini boîte de dialogue de recherche : un champ, deux
    // boutons Suivant / Précédent (FindNext / FindPrevious) et
    // un message « Introuvable » quand il n'y a pas de match. La
    // recherche est en direct : chaque frappe sélectionne la
    // première occurrence (sans prendre le focus, on tape dans
    // la popup).
    private void CreerPopupRecherche()
    {
        _texteTitreRecherche = new TextBlock
        {
            Text = TexteLangue("RichTextBox_Search_Title", "Search in the text"),
            FontWeight = FontWeights.Bold,
            Margin = new Thickness(0, 0, 0, 6)
        };
        _champRecherche = new Controls.TextBox
        {
            Width = 230,
            Margin = new Thickness(0, 0, 0, 6),
            // Recherche bornée : au-delà de 10 000 caractères, un terme
            // de recherche ne sert plus et le collage filtré par
            // MaxLength ne gèle plus la recherche dans le document.
            MaxLength = 10_000
        };
        // Nom UIA du champ : sans étiquette, le champ focalisé
        // s'annonçait sans nom ; le titre de la popup sert de
        // libellé. Rafraîchi avec les textes de la barre
        // (RefreshTextesBarreOutils).
        AutomationProperties.SetName(_champRecherche,
            TexteLangue("RichTextBox_Search_Title", "Search in the text"));
        // La popup vit dans son propre arbre : les gardes du
        // RichTextBoxCustom n'y descendent pas toujours, le champ
        // porte donc ses propres gardes.
        DataObject.AddPastingHandler(_champRecherche, EditeurBloc_Pasting);
        _champRecherche.PreviewDragOver += EditeurBloc_PreviewDragOver;
        _champRecherche.PreviewDrop += EditeurBloc_PreviewDrop;
        _champRecherche.TextChanged += Recherche_TextChanged;
        _champRecherche.KeyDown += Recherche_KeyDown;

        _btnRechercheSuivant = new Controls.Button
        {
            Content = TexteLangue("RichTextBox_Search_Next", "Next"),
            Width = 105,
            Height = 28,
            Margin = new Thickness(0, 0, 6, 0)
        };
        _btnRechercheSuivant.Click += (s, e) =>
            MettreAJourResultatRecherche(FindNextCore(focus: false));

        _btnRecherchePrecedent = new Controls.Button
        {
            Content = TexteLangue("RichTextBox_Search_Previous", "Previous"),
            Width = 105,
            Height = 28
        };
        _btnRecherchePrecedent.Click += (s, e) =>
            MettreAJourResultatRecherche(FindPreviousCore(focus: false));

        _texteResultatRecherche = new TextBlock
        {
            Margin = new Thickness(0, 6, 0, 0),
            Foreground = PinceauHelper.Gele(Media.Colors.Red)
        };

        var rangee = new StackPanel { Orientation = Orientation.Horizontal };
        rangee.Children.Add(_btnRechercheSuivant);
        rangee.Children.Add(_btnRecherchePrecedent);

        var panneau = new StackPanel();
        panneau.Children.Add(_texteTitreRecherche);
        panneau.Children.Add(_champRecherche);
        panneau.Children.Add(rangee);
        panneau.Children.Add(_texteResultatRecherche);

        var cadre = new Border
        {
            Background = Media.Brushes.White,
            BorderBrush = PinceauHelper.Gele(
                (Color)ColorConverter.ConvertFromString("#FFABADB3")),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(8),
            Child = panneau
        };
        // Échap depuis les boutons aussi : handler sur le contenu de
        // la popup, pas seulement sur le champ.
        cadre.PreviewKeyDown += RecherchePopup_PreviewKeyDown;

        _popupRecherche = new Controls.Primitives.Popup
        {
            PlacementTarget = _btnRecherche,
            Placement = PlacementMode.Bottom,
            StaysOpen = false,
            AllowsTransparency = true,
            Child = cadre
        };
        // Focus orphelin : le champ de recherche tient le focus
        // clavier pendant l'ouverture ; à la fermeture (Échap, clic
        // extérieur, bascule), l'élément focalisé est déconnecté et
        // le focus retombe à null — l'utilisateur ne peut plus taper
        // dans l'éditeur sans cliquer. On rend le focus à la boîte
        // active dans ce seul cas.
        _popupRecherche.Closed += (s, e) =>
        {
            if (Keyboard.FocusedElement == null && IsEnabled)
            {
                if (MarkdownPreview) _previewBox?.Focus();
                else _innerBox?.Focus();
            }
        };
    }

    private void BasculerPopupRecherche()
    {
        DiffererBasculePopup(BasculerPopupRechercheInterne);
    }

    private void BasculerPopupRechercheInterne()
    {
        if (_popupRecherche == null) return;
        if (!_popupRecherche.IsOpen)
        {
            // Le menu hamburger (StaysOpen=false) capte la souris : on
            // le referme avant d'ouvrir la popup.
            FermerPopupDebordement();
            FermerPopupsCouleur();
            if (_champRecherche != null)
            {
                _champRecherche.Text = SearchText ?? string.Empty;
            }
            // Ancrage reposé à chaque ouverture : le bouton de recherche
            // déborde dans le hamburger aux largeurs courantes (400 px)
            // ; ancrée sur le bouton invisible d'une popup fermée, la
            // recherche ne s'ouvrait pas (« le bouton rechercher ne fait
            // rien », v57). Voir CiblePopup.
            _popupRecherche.PlacementTarget = CiblePopup(_btnRecherche);
            _popupRecherche.IsOpen = true;
            if (_champRecherche != null)
            {
                // Focus différé : la fenêtre de la popup doit exister avant
                // de recevoir le focus clavier.
                Controls.TextBox champ = _champRecherche;
                Dispatcher.BeginInvoke(DispatcherPriority.Input, () =>
                {
                    if (_popupRecherche?.IsOpen == true)
                    {
                        champ.Focus();
                        champ.SelectAll();
                    }
                });
            }
        }
        else
        {
            _popupRecherche.IsOpen = false;
        }
    }

    private void Recherche_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_champRecherche == null) return;
        // SetCurrentValue : la frappe dans le champ de recherche
        // recopie SearchText sans détruire un Binding posé dessus
        // par l'app (le setter CLR ferait un SetValue).
        _depuisChampRecherche = true;
        try { SetCurrentValue(SearchTextProperty, _champRecherche.Text ?? string.Empty); }
        finally { _depuisChampRecherche = false; }
        if (string.IsNullOrEmpty(SearchText))
        {
            if (_texteResultatRecherche != null) _texteResultatRecherche.Text = string.Empty;
            return;
        }
        MettreAJourResultatRecherche(FindNextCore(focus: false));
    }

    private void RecherchePopup_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            if (_popupRecherche != null) _popupRecherche.IsOpen = false;
            e.Handled = true;
        }
    }

    private void Recherche_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            // Recherche vide : Entrée ne doit pas afficher « Introuvable
            // » pour rien.
            if (string.IsNullOrEmpty(SearchText))
            {
                if (_texteResultatRecherche != null) _texteResultatRecherche.Text = string.Empty;
                e.Handled = true;
                return;
            }
            bool trouve = (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift
                ? FindPreviousCore(focus: false)
                : FindNextCore(focus: false);
            MettreAJourResultatRecherche(trouve);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            if (_popupRecherche != null) _popupRecherche.IsOpen = false;
            e.Handled = true;
        }
    }

    private void MettreAJourResultatRecherche(bool trouve)
    {
        if (_texteResultatRecherche == null) return;
        if (string.IsNullOrEmpty(SearchText))
        {
            _texteResultatRecherche.Text = string.Empty;
            return;
        }
        _texteResultatRecherche.Text = trouve
            ? string.Empty
            : TexteLangue("RichTextBox_Search_NotFound", "Not found");
    }

    // À la fermeture finale des popups de couleur, on réduit la
    // sélection à son extrémité : tant que le texte est
    // sélectionné, WPF le rend en bleu (couleur de sélection) et
    // la couleur appliquée est masquée — l'utilisateur croit que
    // ça n'a pas marché. Pendant le choix, la sélection reste
    // entière pour que curseurs et pastilles recolorient le même
    // texte.
    private void ReduireSelectionPourVoirResultat()
    {
        if (_innerBox == null) return;
        // Affinité arrière (push 234, STY-06) : le curseur
        // reste à la fin de la plage colorée, rattaché au
        // texte qui précède — la frappe continue dans la
        // couleur appliquée et les lectures de style au
        // curseur voient la plage colorée, pas le caractère
        // suivant.
        TextPointer fin = _innerBox.Selection.End
            .GetInsertionPosition(LogicalDirection.Backward)
            ?? _innerBox.Selection.End;
        _innerBox.Selection.Select(fin, fin);
    }

    #endregion

    #region Débordement (hamburger)

    // Mesure la barre et déplace les boutons qui dépassent dans
    // la Popup du hamburger (mêmes instances, ordre gardé ; les
    // séparateurs sont masqués dans le menu). Appelé sur
    // SizeChanged de la barre et après le premier layout.
    // Bascule Source/Aperçu : hors mode Markdown, elle est
    // exclue (cachée, ni barre ni menu) ; en mode Markdown, elle
    // est épinglée — sa largeur est réservée avant de remplir la
    // barre avec les autres éléments, donc elle reste visible en
    // fin de barre même à 400 px (avant, dernière de la barre,
    // elle partait la première dans le hamburger).
    private void RefreshDebordement()
    {
        if (_toolbarPanel == null || _overflowPanel == null
            || _hamburgerBtn == null || _toolbarBorder == null) return;
        if (!_barreBranchee) return;

        bool basculeEpinglee = _basculeMarkdownVisible && _btnBasculeApercu != null;

        // Garde anti-boucle (gel L5F-04 round 2) : placement
        // gelé après trop de changements rapprochés ; seul un
        // vrai changement de largeur (> 4 px) dégèle.
        double largeurActuelle = _toolbarBorder.ActualWidth;
        if (_debordementGele)
        {
            if (Math.Abs(largeurActuelle - _debordementLargeurGelee) <= 4) return;
            _debordementGele = false;
            _debordementCompteur = 0;
            _debordementFenetreDebut = Compat.TickCount64;
        }

        // Sortie anticipée SANS mesure (gel L5F-04 round 2) :
        // largeur inchangée et placement déjà conforme à la
        // signature stockée → aucun Measure, aucune bascule de
        // visibilité, donc aucune salissure de layout. L'ancien
        // code mesurait tout (bascule des séparateurs repliés +
        // Measure(Infinity) par élément) avant de découvrir que
        // rien ne changeait.
        if (_debordementCle != null
            && Math.Abs(largeurActuelle - _debordementLargeur) < 0.5
            && PlacementConformeCle(_debordementCle, basculeEpinglee, out bool resteReelCle))
        {
            _hamburgerBtn.Visibility = resteReelCle
                ? Visibility.Visible : Visibility.Collapsed;
            return;
        }

        // Placement souhaité calculé sans déplacer : mesures seules,
        // puis seuls les éléments dont le panneau change sont
        // déplacés ; si la signature (largeur + placement) est
        // inchangée et le placement déjà conforme, aucun
        // déplacement. L'ancien code retirait et ré-ajoutait tout à
        // chaque SizeChanged, ce qui perdait le focus clavier de
        // l'élément déplacé.
        double reserveBascule = 0;
        if (basculeEpinglee)
        {
            reserveBascule = MesurerLargeurBarre(_btnBasculeApercu!);
        }
        var largeurs = new Dictionary<FrameworkElement, double>();
        double totalAutres = 0;
        foreach (FrameworkElement item in _barreItems)
        {
            if (item == _btnBasculeApercu) continue;
            double largeur = MesurerLargeurBarre(item);
            largeurs[item] = largeur;
            totalAutres += largeur;
        }

        // Deux passes (correctif 2026-12-04) : si tout tient dans
        // la barre sans hamburger, aucune réserve n'est soustraite ;
        // sinon, la réserve hamburger stabilise la mesure.
        double dispoAutres;
        if (totalAutres + reserveBascule <= _toolbarBorder.ActualWidth - 8)
        {
            dispoAutres = totalAutres;
        }
        else
        {
            double dispo = _toolbarBorder.ActualWidth - 44;
            if (dispo < 40) dispo = 40;
            dispoAutres = dispo - reserveBascule;
            if (dispoAutres < 0) dispoAutres = 0;
        }

        var enDebordement = new HashSet<FrameworkElement>();
        double cumule = 0;
        bool deborde = false;
        foreach (FrameworkElement item in _barreItems)
        {
            if (item == _btnBasculeApercu) continue; // épinglée ou exclue
            double largeur = largeurs[item];
            if (!deborde && cumule + largeur <= dispoAutres)
            {
                cumule += largeur;
            }
            else
            {
                deborde = true;
                enDebordement.Add(item);
            }
        }
        // Un débordement composé uniquement de séparateurs ne
        // justifie pas le hamburger : ils restent dans la barre.
        bool resteReel = enDebordement.Any(i => !_separateurs.Contains(i));
        if (!resteReel) enDebordement.Clear();

        string cle = string.Join(",", _barreItems.Select(
            i => enDebordement.Contains(i) ? "1" : "0"))
            + (basculeEpinglee ? "B" : "-");
        double largeurBarre = _toolbarBorder.ActualWidth;
        if (cle == _debordementCle
            && Math.Abs(largeurBarre - _debordementLargeur) < 0.5
            && PlacementConforme(enDebordement, basculeEpinglee))
        {
            _hamburgerBtn.Visibility = resteReel
                ? Visibility.Visible : Visibility.Collapsed;
            return;
        }

        // Compteur anti-oscillation (gel L5F-04 round 2) : plus
        // de 6 changements de placement en 2 s = cycle anormal ;
        // on gèle le placement au lieu de déplacer en boucle.
        if (cle != _debordementCle)
        {
            long maintenant = Compat.TickCount64;
            // Un vrai redimensionnement (largeur déplacée de
            // plus de 4 px depuis le début de la fenêtre)
            // réinitialise le compteur : seule une oscillation
            // à largeur quasi constante est anormale.
            if (maintenant - _debordementFenetreDebut > 2000
                || Math.Abs(largeurBarre - _debordementFenetreLargeur) > 4)
            {
                _debordementFenetreDebut = maintenant;
                _debordementFenetreLargeur = largeurBarre;
                _debordementCompteur = 0;
            }
            _debordementCompteur++;
            if (_debordementCompteur > 6)
            {
                _debordementGele = true;
                _debordementLargeurGelee = largeurBarre;
                System.Diagnostics.Trace.WriteLine(
                    "RichTextBoxCustom : débordement gelé (oscillation de placement détectée).");
                return;
            }
        }

        IInputElement? focusAvant = Keyboard.FocusedElement;
        bool focusDansBarre = focusAvant is DependencyObject objetFocus
            && (EstDescendantDe(objetFocus, _toolbarPanel)
                || EstDescendantDe(objetFocus, _overflowPanel));
        bool focusDeplace = false;

        foreach (FrameworkElement item in _barreItems)
        {
            Panel? cible;
            if (item == _btnBasculeApercu && !basculeEpinglee) cible = null;
            else if (enDebordement.Contains(item)) cible = _overflowPanel;
            else cible = _toolbarPanel;
            Panel? actuel = item.Parent as Panel;
            if (!ReferenceEquals(actuel, cible))
            {
                actuel?.Children.Remove(item);
                cible?.Children.Add(item);
                if (focusDansBarre && focusAvant is DependencyObject fo
                    && EstDescendantDe(fo, item))
                    focusDeplace = true;
            }
            if (cible == null)
            {
                if (item.Visibility != Visibility.Collapsed)
                    item.Visibility = Visibility.Collapsed;
            }
            else if (ReferenceEquals(cible, _overflowPanel))
            {
                Visibility vis = _separateurs.Contains(item)
                    ? Visibility.Collapsed : Visibility.Visible;
                if (item.Visibility != vis) item.Visibility = vis;
                if (!_separateurs.Contains(item)
                    && item.HorizontalAlignment != HorizontalAlignment.Stretch)
                    item.HorizontalAlignment = HorizontalAlignment.Stretch;
            }
            else
            {
                if (item.Visibility != Visibility.Visible)
                    item.Visibility = Visibility.Visible;
                if (item.HorizontalAlignment != HorizontalAlignment.Left)
                    item.HorizontalAlignment = HorizontalAlignment.Left;
            }
        }
        _hamburgerBtn.Visibility = resteReel
            ? Visibility.Visible
            : Visibility.Collapsed;

        // Ordre déclaré (correctif 2026-12-04, L5F-05) : chaque
        // panneau suit l'ordre du template ; la bascule épinglée
        // reste en fin de barre.
        ReordonnerPanneau(_toolbarPanel, basculeEnFin: true);
        ReordonnerPanneau(_overflowPanel, basculeEnFin: false);
        _debordementCle = cle;
        _debordementLargeur = largeurBarre;

        // Focus restauré si l'élément focalisé a été déplacé (le
        // retrait/ré-ajout déconnecte le focus clavier).
        if (focusDeplace && focusAvant is UIElement elementFocus
            && !ReferenceEquals(Keyboard.FocusedElement, focusAvant)
            && elementFocus.IsVisible)
        {
            elementFocus.Focus();
        }
    }

    // Largeur naturelle d'un élément de barre, marges
    // incluses, mesurée UNE fois puis servie du cache (gel
    // L5F-04 round 2) : les largeurs du template sont
    // explicites ou stables (icônes, libellés de langue), donc
    // indépendantes du panneau courant — le placement calculé
    // depuis ces largeurs ne peut pas osciller. La première
    // mesure d'un élément replié le rend visible le temps de
    // la mesure, sans rendu intermédiaire (même passe
    // synchrone) ; ensuite le cache évite toute bascule de
    // visibilité et tout Measure(Infinity) parasite.
    private double MesurerLargeurBarre(FrameworkElement item)
    {
        if (_largeursBarreCache.TryGetValue(item, out double cachee)) return cachee;
        Visibility visAvant = item.Visibility;
        if (visAvant == Visibility.Collapsed) item.Visibility = Visibility.Visible;
        item.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        double largeur = item.DesiredSize.Width + item.Margin.Left + item.Margin.Right;
        if (visAvant == Visibility.Collapsed) item.Visibility = visAvant;
        _largeursBarreCache[item] = largeur;
        return largeur;
    }

    // Conformité du placement courant à une signature stockée,
    // sans mesure (gel L5F-04 round 2) : resteReel dit si le
    // débordement contient autre chose que des séparateurs
    // (visibilité du hamburger).
    private bool PlacementConformeCle(string cle, bool basculeEpinglee, out bool resteReel)
    {
        resteReel = false;
        if (cle.Length == 0) return false;
        bool suffixeBascule = cle[^1] == 'B';
        if (suffixeBascule != basculeEpinglee) return false;
        string[] bits = cle[..^1].Split(',');
        if (bits.Length != _barreItems.Count) return false;
        for (int i = 0; i < _barreItems.Count; i++)
        {
            FrameworkElement item = _barreItems[i];
            bool enDeb = bits[i] == "1";
            if (enDeb && !_separateurs.Contains(item)) resteReel = true;
            Panel? cible;
            if (item == _btnBasculeApercu && !basculeEpinglee) cible = null;
            else if (enDeb) cible = _overflowPanel;
            else cible = _toolbarPanel;
            if (!ReferenceEquals(item.Parent as Panel, cible)) return false;
        }
        return true;
    }

    private bool PlacementConforme(HashSet<FrameworkElement> enDebordement, bool basculeEpinglee)
    {
        foreach (FrameworkElement item in _barreItems)
        {
            Panel? cible;
            if (item == _btnBasculeApercu && !basculeEpinglee) cible = null;
            else if (enDebordement.Contains(item)) cible = _overflowPanel;
            else cible = _toolbarPanel;
            if (!ReferenceEquals(item.Parent as Panel, cible)) return false;
        }
        return true;
    }

    // Réordonne les enfants d'un panneau de barre selon
    // _ordrePanneau (ordre déclaré au template), sans changer
    // leur panneau : seuls les déplacements internes sont
    // faits. basculeEnFin : la bascule Source/Aperçu épinglée
    // est forcée en dernière position de la barre.
    private void ReordonnerPanneau(Panel panneau, bool basculeEnFin)
    {
        var presents = new HashSet<UIElement>();
        foreach (UIElement enfant in panneau.Children) presents.Add(enfant);
        var souhaite = new List<UIElement>(panneau.Children.Count);
        foreach (UIElement declare in _ordrePanneau)
        {
            if (presents.Contains(declare) && declare != _btnBasculeApercu)
                souhaite.Add(declare);
        }
        foreach (UIElement enfant in panneau.Children)
        {
            if (!souhaite.Contains(enfant) && enfant != _btnBasculeApercu)
                souhaite.Add(enfant);
        }
        if (_btnBasculeApercu != null && presents.Contains(_btnBasculeApercu))
        {
            if (basculeEnFin)
            {
                souhaite.Add(_btnBasculeApercu);
            }
            else
            {
                int rang = _ordrePanneau.IndexOf(_btnBasculeApercu);
                int position = souhaite.Count;
                for (int i = 0; i < souhaite.Count; i++)
                {
                    int rangI = _ordrePanneau.IndexOf(souhaite[i]);
                    if (rangI >= 0 && rang >= 0 && rangI > rang) { position = i; break; }
                }
                souhaite.Insert(position, _btnBasculeApercu);
            }
        }
        for (int i = 0; i < souhaite.Count; i++)
        {
            if (panneau.Children[i] != souhaite[i])
            {
                panneau.Children.Remove(souhaite[i]);
                panneau.Children.Insert(i, souhaite[i]);
            }
        }
    }

    #endregion

    #endregion
}

/// <summary>
/// Rendu Markdown (sous-ensemble, style Obsidian) : titres #/##/###,
/// gras **x**, italique *x*, code `x` et blocs ``` ```, listes - / 1.,
/// citations &gt;, liens [texte](url), règles ---. Les marqueurs sans
/// fermeture restent du texte brut (jamais de plantage, jamais de texte
/// mangé). Pas d'imbrication gras+italique, pas d'échappements : ce
/// n'est pas un parseur Markdown complet, c'est le sous-ensemble utile
/// pour une lecture rapide. Parse le texte source et renvoie un
/// FlowDocument prêt à afficher dans l'aperçu.
/// </summary>

/// <summary>
/// Peer d'accessibilité (UIA) de <see cref="RichTextBoxCustom"/> :
/// type Document, motif Text délégué au peer du RichTextBox
/// actif — l'aperçu rendu en mode Markdown, l'éditeur sinon
/// (même choix que la recherche, BoiteRecherche). Les deux
/// boîtes internes sont agrégées sur ce peer (EventsSource) et
/// ne paraissent pas comme enfants UIA : l'arbre expose la
/// barre d'outils et les enfants texte (liens, éléments
/// embarqués) du document actif, comme un RichTextBox de base
/// expose ses enfants texte. Avant l'application du template,
/// le peer force l'application (style implicite résolu à la
/// demande) ; les méthodes du motif lèvent
/// ElementNotAvailableException avec le diagnostic complet si
/// aucun style n'est résoluble.
/// </summary>
public class RichTextBoxCustomAutomationPeer : FrameworkElementAutomationPeer, ITextProvider
{
    /// <summary>Crée le peer pour le RichTextBox donné.</summary>
    public RichTextBoxCustomAutomationPeer(RichTextBoxCustom owner) : base(owner) { }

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
            if (Owner is RichTextBoxCustom controle)
            {
                texte = controle.BadgeText;
                langue = controle.UiLanguage;
            }
        }
        catch { /* repli : aucun statut de badge */ }
        return UiaHelper.StatutBadge(Owner, texte, pose, langue);
    }

    private RichTextBoxCustom Controle => (RichTextBoxCustom)Owner;

    // Boîte servie par le motif Text (aperçu en mode Markdown,
    // éditeur sinon). Avant l'audit UIA 2026-12-05, le peer
    // servait toujours l'éditeur : en aperçu, un lecteur d'écran
    // lisait la source Markdown (marqueurs **, #, [](...)
    // compris) et la sélection d'un champ invisible, pendant que
    // l'écran montrait le rendu.
    private Controls.RichTextBox? BoiteActive => Controle.BoiteActiveUIA;

    // Applique le template à la demande quand la boîte interne
    // n'existe pas encore (client UIA avant le premier layout,
    // crash UIA-08 d'origine). Retourne vrai si une boîte
    // active est disponible après l'essai.
    private bool AssurerBoiteActive()
    {
        // Un client UIA peut interroger le peer avant le premier
        // layout (template pas encore appliqué) : on applique le
        // template à la demande plutôt que de lever (crash UIA-08).
        // ApplyTemplate seul ne suffit pas sur un contrôle détaché :
        // FrameworkElement.ApplyTemplate ne fait rien tant que
        // TemplateInternal est null, et le style de thème (qui pose
        // Template) n'est appliqué qu'à la connexion à l'arbre. On
        // résout donc le style implicite (celui que WPF appliquerait
        // : ressources de l'app, sinon Generic.xaml via
        // DefaultStyleKey) et on le pose comme Style seulement si
        // aucun Style local n'existe — un Style explicite du
        // consommateur, posé avant ou après, garde toujours la main.
        // Toute la résolution est gardée : un template consommateur
        // brisé (StaticResource manquante, élément qui lève à la
        // construction) ne doit pas faire lever le peer avec
        // l'exception brute ; l'échec est conservé et les méthodes
        // du motif lèvent ElementNotAvailableException avec le
        // diagnostic complet de chaque maillon.
        try
        {
            if (Controle.BoiteInterneUIA == null)
            {
                Style? stylePose = null;
                bool templatePose = false;
                if (Controle.ReadLocalValue(FrameworkElement.StyleProperty)
                        == DependencyProperty.UnsetValue)
                {
                    // Résolution du style (sources WPF relues au
                    // round 5) : TryFindResource(type) explicite
                    // descend jusqu'à SystemResources, qui sert le
                    // dictionnaire générique de l'assembly
                    // (SystemResources.FindDictionaryResource →
                    // LoadGenericDictionary) — seul le lookup de
                    // style IMPLICITE (FindImplicitStyleResource)
                    // s'arrête à l'app. Le style de thème est donc
                    // normalement trouvé dès la première branche ;
                    // le chargement pack URI reste un repli
                    // déterministe si le ThemeInfo de l'assembly
                    // hôte empêchait la résolution système.
                    Style? styleImplicite =
                        Controle.TryFindResource(typeof(RichTextBoxCustom)) as Style
                        ?? StyleThemeLibrairie();
                    if (styleImplicite != null)
                    {
                        Controle.Style = styleImplicite;
                        stylePose = styleImplicite;
                        // Filet déterministe (UIA-08, round 4 encore
                        // en crash) : si le cache de style n'a pas
                        // alimenté TemplateInternal au moment de
                        // l'appel, ApplyTemplate reste un no-op.
                        // On pose alors le Template du style
                        // directement (valeur du setter Template) :
                        // TemplateInternal devient non-null à coup
                        // sûr et ApplyTemplate construit l'arbre.
                        // Le Style posé ci-dessus continue de
                        // fournir les autres setters.
                        if (Controle.BoiteInterneUIA == null
                            && Controle.ReadLocalValue(Control.TemplateProperty)
                                == DependencyProperty.UnsetValue)
                        {
                            foreach (SetterBase sb in styleImplicite.Setters)
                            {
                                if (sb is Setter setter
                                    && setter.Property == Control.TemplateProperty
                                    && setter.Value is ControlTemplate modele)
                                {
                                    Controle.Template = modele;
                                    templatePose = true;
                                    break;
                                }
                            }
                        }
                    }
                }
                _dernierApplyTemplate = Controle.ApplyTemplate();
                // Les valeurs locales posées ci-dessus ne servent qu'à
                // forcer la construction pré-connexion : on les retire dès
                // que la boîte existe, pour que le style implicite (app,
                // thème dynamique) reprenne la main à la connexion au lieu
                // de rester figé sur l'instantané résolu ici. L'arbre
                // construit reste en place jusqu'à la réapplication au
                // layout, et OnApplyTemplate transfère le Document. En cas
                // d'échec on garde les valeurs posées : ApplyTemplate reste
                // alors un no-op aux appels suivants au lieu de reconstruire
                // en boucle.
                if (Controle.BoiteInterneUIA != null)
                {
                    if (templatePose) Controle.ClearValue(Control.TemplateProperty);
                    if (stylePose != null) Controle.ClearValue(FrameworkElement.StyleProperty);
                }
            }
        }
        catch (Exception ex)
        {
            _erreurApplication = $"{ex.GetType().Name} : {ex.Message}";
            _dernierApplyTemplate = false;
        }
        return BoiteActive != null;
    }

    private ITextProvider? FournisseurInterne
    {
        get
        {
            if (!AssurerBoiteActive())
                return null;
            Controls.RichTextBox boite = BoiteActive!;
            // Fenêtre de remplacement piloté (UIA-08) : ne pas
            // recréer l'adaptateur au milieu du remplacement —
            // servir l'existant (nul pendant la fenêtre : les
            // lectures client sont marshalisées après le travail
            // synchrone en cours, la fenêtre est fermée avant).
            if (Controle.RemplacementPiloteEnCours)
                return AdaptateurExistant(boite);
            RafraichirAdaptateurSiPerime(boite);
            // Le fournisseur s'obtient par GetPattern(Text) sur le peer
            // natif, JAMAIS par cast du peer : RichTextBoxAutomationPeer
            // (sources WPF) étend TextAutomationPeer, qui n'implémente
            // pas ITextProvider — GetPattern(PatternInterface.Text) rend
            // un TextAdaptor séparé. Le cast direct « peer as
            // ITextProvider » rendait toujours null, quel que soit
            // l'état du template : les correctifs template des rounds
            // précédents traitaient un maillon réel mais pas celui qui
            // levait.
            try
            {
                return LierBoite(boite)?.GetPattern(PatternInterface.Text) as ITextProvider;
            }
            catch (Exception ex)
            {
                _erreurApplication = $"{ex.GetType().Name} : {ex.Message}";
                return null;
            }
        }
    }

    // Agrège une boîte interne sur ce peer : ses événements
    // (TextChanged de l'adaptateur, focus) sont attribués à cet
    // élément UIA, et ProviderFromPeer la remplace par ce peer
    // (GetEnclosingElement d'une plage rend donc ce Document,
    // pas le RichTextBox interne). Sans agrégation, l'arbre UIA
    // montrait deux Documents imbriqués et le focus partait sur
    // l'interne.
    private AutomationPeer? LierBoite(Controls.RichTextBox? boite)
    {
        if (boite == null) return null;
        try
        {
            AutomationPeer? peer = UIElementAutomationPeer.CreatePeerForElement(boite);
            if (peer != null && !ReferenceEquals(peer.EventsSource, this))
                peer.EventsSource = this;
            return peer;
        }
        catch (Exception ex)
        {
            _erreurApplication = $"{ex.GetType().Name} : {ex.Message}";
            return null;
        }
    }

    // Lie les deux boîtes (appelée par le contrôle quand le
    // peer existe déjà : fin d'OnApplyTemplate, levées
    // d'événements UIA).
    internal void LierBoites()
    {
        LierBoite(Controle.BoiteActiveUIA);
        LierBoite(Controle.BoiteInactiveUIA);
    }

    // Adaptateur texte périmé après remplacement du Document :
    // le setter RichTextBox.Document de WPF remplace le
    // TextContainer (RichTextBox.cs:415,
    // InitializeTextContainer), mais le peer natif met en cache
    // son TextAdaptor lié au conteneur de sa création et ne le
    // recrée que s'il est null (RichTextBoxAutomationPeer.cs:18,
    // :40-43) — après un remplacement de Document, l'adaptateur
    // lit l'ancien conteneur et rend un texte périmé. Le
    // RichTextBox de base a le même défaut ; la librairie
    // remplace le Document plus souvent (chaque pose externe de
    // Text différente, chaque rendu d'aperçu), donc on force la
    // recréation quand le conteneur de l'adaptateur n'est plus
    // celui de la boîte : on remet le champ privé _textPattern
    // du peer natif à null (GetPattern recrée l'adaptateur sur
    // le conteneur courant).
    //
    // Le contrôle appelle cette méthode après chaque pose de
    // Document (éditeur et aperçu) : le correctif couvre
    // donc aussi les clients qui interrogent directement le
    // peer de la boîte (focus, navigation), pas seulement
    // ceux qui passent par ce peer. La comparaison porte sur
    // l'identité des conteneurs, pas sur un Document « vu » :
    // la première observation après un remplacement ne peut
    // plus laisser passer un adaptateur créé avant lui
    // (défaut du suivi par Document, audit UIA 2026-12-05,
    // équipe C). Réflexion gardée : si les champs sont
    // absents (autre version de WPF), on garde l'adaptateur
    // périmé, parité avec le RichTextBox de base.
    internal static void RafraichirAdaptateurSiPerime(Controls.RichTextBox boite)
    {
        try
        {
            AutomationPeer? peer = UIElementAutomationPeer.FromElement(boite);
            if (peer == null) return;
            FieldInfo? champ = ChampTextPattern(peer.GetType());
            if (champ == null) return;
            object? adaptateur = champ.GetValue(peer);
            if (adaptateur == null) return;
            object? conteneurAdaptateur = ConteneurAdaptateur(adaptateur);
            object? conteneurActuel = ConteneurBoite(boite);
            if (conteneurAdaptateur != null && conteneurActuel != null
                && ReferenceEquals(conteneurAdaptateur, conteneurActuel))
                return;
            RetirerAdaptateur(peer, champ, adaptateur);
        }
        catch
        {
            // Repli : adaptateur périmé conservé (parité base).
        }
    }

    // Caches d'enfants UIA périmés après un changement de
    // document (UIA-08) : AutomationPeer.GetChildren sert
    // son cache tant que ResetChildrenCache n'est pas
    // appelé, et un remplacement de Document ne change
    // aucun enfant visuel du contrôle — rien n'invalidait
    // donc le cache du peer externe ni celui du peer de
    // la boîte, et les enfants promus (liens) restaient
    // ceux de l'ancien document. Le peer natif expose ses
    // enfants texte depuis le TextContainer courant
    // (RichTextBoxAutomationPeer.cs:69-73), mais la
    // promotion de ce peer lit le cache du peer de boîte
    // via GetChildren : les deux caches sont réinitialisés
    // à chaque changement de texte/document, boîte
    // d'abord (la recomputation externe lit ensuite les
    // enfants frais de la boîte). FromElement : aucun
    // peer créé pour un contrôle qu'aucun client n'a
    // visité.
    internal static void InvaliderCachesEnfants(
        Controls.RichTextBox? boite, RichTextBoxCustom? controle)
    {
        try
        {
            if (boite != null)
                InvaliderCacheEnfantsPeer(
                    UIElementAutomationPeer.FromElement(boite));
            if (controle != null
                && UIElementAutomationPeer.FromElement(controle)
                    is RichTextBoxCustomAutomationPeer peer)
                InvaliderCacheEnfantsPeer(peer);
        }
        catch
        {
            // Repli : caches conservés ; la prochaine
            // invalidation visuelle les rafraîchira.
        }
    }

    // Invalidation du cache d'enfants d'un peer :
    // ResetChildrenCache recompute les enfants de façon
    // synchrone (AutomationPeer.UpdateChildrenInternal ->
    // EnsureChildren -> GetChildrenCore) puis ne lève
    // StructureChanged que si un auditeur est enregistré
    // (AutomationPeer.cs, UpdateChildrenInternal : retour
    // immédiat après le recompute quand
    // HasRegisteredEvent(StructureChanged) est faux). Pour le
    // peer de la boîte, GetChildrenCore marche tout le conteneur
    // (RichTextBoxAutomationPeer.cs:69-73 ->
    // TextContainerHelper.GetAutomationPeersFromRange) et le
    // saut de contexte parcourt les nœuds de texte un par un
    // (TextPointer.GetNextNodeAndEdge, boucle
    // startedAdjacentToTextNode/endedAdjacentToTextNode) : les
    // poses incrémentales fragmentent les nœuds (le pointeur
    // d'insertion référence le bord AfterEnd, le compteur de
    // références fuit faute de finaliseur — TextPointer.cs,
    // REFCOUNT_DEAD_TEXTPOINTERS désactivé — et
    // InsertTextInternal ne réutilise plus le nœud), donc chaque
    // recompute coûte O(nœuds) et les poses coûtent O(L) sans
    // aucun auditeur à servir. Sans auditeur StructureChanged,
    // on invalide paresseusement (ChildrenValid=false, même
    // sémantique que AutomationPeer.InvalidatePeer) : le
    // prochain GetChildren recompute des enfants frais, résultat
    // identique, et aucun événement n'était levé de toute façon.
    // Avec un auditeur, le chemin synchrone d'origine est
    // conservé tel quel (diff + StructureChanged immédiats).
    // Bascule aperçu/source (push 259, MAX-04) : le
    // ResetChildrenCache synchrone ne part que si un
    // auditeur StructureChanged existe, si les enfants du
    // peer sont matérialisés (ChildrenValid vrai = cache
    // calculé et servi) et si le document servi change
    // vraiment (pas un cache-hit strict sans rendu).
    // Sinon invalidation paresseuse : ChildrenValid=false,
    // la prochaine lecture client recompute — même
    // résultat, aucune marche doublée. Repli
    // ResetChildrenCache si ChildrenValid est illisible
    // et qu'un auditeur attend.
    internal static void InvaliderCacheEnfantsBascule(
        AutomationPeer? peer, bool changementDocument)
    {
        if (peer == null) return;
        bool auditeurStructure = AutomationPeer.ListenerExists(
            AutomationEvents.StructureChanged);
        if (auditeurStructure && changementDocument
            && EnfantsMaterialises(peer))
        {
            peer.ResetChildrenCache();
            return;
        }
        if (!EssayerInvaliderEnfantsParesseusement(peer)
            && auditeurStructure)
            peer.ResetChildrenCache();
    }

    // Enfants matérialisés : ChildrenValid vrai signifie
    // que GetChildren a déjà calculé et sert son cache.
    // Illisible : vrai (chemin d'origine).
    private static bool EnfantsMaterialises(AutomationPeer peer)
    {
        try
        {
            PropertyInfo? propriete = typeof(AutomationPeer).GetProperty(
                "ChildrenValid",
                BindingFlags.Instance | BindingFlags.NonPublic);
            return propriete?.GetValue(peer) is not false;
        }
        catch { return true; }
    }

    private static void InvaliderCacheEnfantsPeer(AutomationPeer? peer)
    {
        if (peer == null) return;
        if (AutomationPeer.ListenerExists(AutomationEvents.StructureChanged))
        {
            peer.ResetChildrenCache();
            return;
        }
        if (!EssayerInvaliderEnfantsParesseusement(peer))
            peer.ResetChildrenCache();
    }

    // ChildrenValid est interne à AutomationPeer : pose
    // gardée par réflexion, repli ResetChildrenCache si la
    // propriété est absente ou non inscriptible (autre
    // version de WPF) — même patron que ChampTextPattern.
    private static bool EssayerInvaliderEnfantsParesseusement(AutomationPeer peer)
    {
        try
        {
            PropertyInfo? propriete = typeof(AutomationPeer).GetProperty(
                "ChildrenValid",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (propriete == null || !propriete.CanWrite) return false;
            propriete.SetValue(peer, false);
            return true;
        }
        catch
        {
            return false;
        }
    }

    // Adaptateur déjà créé du peer natif, sans création
    // (fenêtre de remplacement piloté, UIA-08) : GetPattern(Text)
    // recréerait l'adaptateur et le réabonnerait au conteneur
    // au milieu du remplacement.
    internal static ITextProvider? AdaptateurExistant(Controls.RichTextBox boite)
    {
        try
        {
            AutomationPeer? peer = UIElementAutomationPeer.FromElement(boite);
            if (peer == null) return null;
            FieldInfo? champ = ChampTextPattern(peer.GetType());
            return champ?.GetValue(peer) as ITextProvider;
        }
        catch
        {
            return null;
        }
    }

    // Retire l'adaptateur du peer natif : champ _textPattern
    // remis à null (GetPattern(Text) recrée l'adaptateur sur
    // le conteneur courant à la prochaine lecture client),
    // abonnement TextContainer.Changed retiré (Dispose ne
    // retire que TextSelection.Changed, TextAdaptor.cs:54-61).
    private static void RetirerAdaptateur(AutomationPeer peer, FieldInfo champ, object adaptateur)
    {
        champ.SetValue(peer, null);
        DetacherAdaptateur(adaptateur);
        (adaptateur as IDisposable)?.Dispose();
    }

    // Détache l'adaptateur AVANT un remplacement de Document
    // ou une mutation de plage pilotée par le contrôle
    // (UIA-08, round 5) : pendant le remplacement, le setter
    // RichTextBox.Document détache l'ancien FlowDocument de
    // l'arbre logique — chaque propriété héritée qui
    // retombe lève TextContainer.Changed sur l'ancien
    // conteneur, et l'adaptateur encore abonné levait
    // TextPatternOnTextChanged à chaque propriété (6 levées
    // natives mesurées pour une pose de Text). Détaché
    // avant l'affectation, l'adaptateur ne lève plus rien ;
    // LeverTextChanged lève ensuite une seule fois
    // (l'adaptateur ne couvre pas, il est nul). La frappe
    // ne passe pas par ici : l'adaptateur couvre et lève
    // seul, comme le RichTextBox de base. FromElement (pas
    // CreatePeerForElement) : aucun peer créé pour un
    // contrôle qu'aucun client n'a visité.
    internal static void DetacherAdaptateurAvantRemplacement(Controls.RichTextBox boite)
    {
        try
        {
            AutomationPeer? peer = UIElementAutomationPeer.FromElement(boite);
            if (peer == null) return;
            FieldInfo? champ = ChampTextPattern(peer.GetType());
            if (champ == null) return;
            object? adaptateur = champ.GetValue(peer);
            if (adaptateur == null) return;
            RetirerAdaptateur(peer, champ, adaptateur);
        }
        catch
        {
            // Repli : adaptateur conservé (parité base) ;
            // RafraichirAdaptateurSiPerime après
            // l'affectation détache l'adaptateur périmé.
        }
    }

    // Vrai si l'adaptateur de la boîte lève déjà les
    // événements texte/sélection pour le conteneur courant
    // et les attribue au peer externe donné (EventsSource).
    // Le contrôle s'en sert pour ne pas doubler les
    // événements que le TextAdaptor natif lève déjà
    // (TextAdaptor.cs:316, :324).
    internal static bool AdaptateurCouvreEvenements(
        Controls.RichTextBox? boite, AutomationPeer sourceAttendue)
    {
        if (boite == null) return false;
        try
        {
            AutomationPeer? peer = UIElementAutomationPeer.FromElement(boite);
            if (peer == null || !ReferenceEquals(peer.EventsSource, sourceAttendue))
                return false;
            FieldInfo? champ = ChampTextPattern(peer.GetType());
            if (champ == null) return false;
            object? adaptateur = champ.GetValue(peer);
            if (adaptateur == null) return false;
            object? conteneurAdaptateur = ConteneurAdaptateur(adaptateur);
            object? conteneurActuel = ConteneurBoite(boite);
            return conteneurAdaptateur != null && conteneurActuel != null
                && ReferenceEquals(conteneurAdaptateur, conteneurActuel);
        }
        catch
        {
            return false;
        }
    }

    // Identité du conteneur actif : ITextContainer et
    // ITextPointer sont internes à WPF, mais la sélection
    // publique de la boîte change exactement quand le
    // conteneur change (nouvel éditeur à chaque
    // InitializeTextContainer) — elle sert donc de témoin
    // d'identité du conteneur.
    private static object? ConteneurBoite(Controls.RichTextBox boite) => boite.Selection;

    private static object? ConteneurAdaptateur(object adaptateur)
    {
        // Sélection du conteneur de l'adaptateur (même témoin
        // d'identité que ConteneurBoite).
        try
        {
            object? conteneur = ChampConteneurAdaptateur(adaptateur.GetType())?.GetValue(adaptateur);
            return conteneur == null ? null : ProprieteParNom(conteneur, "TextSelection");
        }
        catch
        {
            return null;
        }
    }

    private static object? ProprieteParNom(object cible, string nom)
    {
        foreach (PropertyInfo propriete in cible.GetType().GetProperties(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
        {
            if (propriete.Name == nom || propriete.Name.EndsWith("." + nom, StringComparison.Ordinal))
                return propriete.GetValue(cible);
        }
        return null;
    }

    // TextAdaptor.Dispose ne désabonne que TextSelection.Changed
    // (TextAdaptor.cs:54-61), pas TextContainer.Changed posé au
    // constructeur (:47) : l'adaptateur disposé continuerait de
    // lever TextChanged pour l'ancien conteneur et retiendrait
    // le peer (donc la boîte et son arbre) tant qu'un
    // consommateur garde l'ancien FlowDocument. On retire donc
    // aussi l'abonnement Changed, par réflexion gardée.
    private static void DetacherAdaptateur(object adaptateur)
    {
        try
        {
            object? conteneur = ChampConteneurAdaptateur(adaptateur.GetType())?.GetValue(adaptateur);
            if (conteneur == null) return;
            // Retrait par le champ délégué ChangedHandler du conteneur :
            // l'ancien retrait passait par Delegate.CreateDelegate sur
            // TextContainerChangedEventHandler, type de délégué interne
            // à PresentationFramework — la création levait en silence
            // (catch), l'adaptateur restait abonné à l'ancien conteneur
            // et levait TextPatternOnTextChanged à chaque propriété
            // héritée retombée pendant le détachement du document (6
            // levées natives + la nôtre = 7 pour une pose de Text).
            // Manipuler le champ délégué directement ne nomme jamais le
            // type interne : on filtre la liste d'invocation par cible.
            FieldInfo? champ = null;
            for (Type? courant = conteneur.GetType(); courant != null && champ == null; courant = courant.BaseType)
                champ = courant.GetField("ChangedHandler",
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (champ?.GetValue(conteneur) is Delegate abonnements)
            {
                Delegate[] restants = abonnements.GetInvocationList()
                    .Where(d => !ReferenceEquals(d.Target, adaptateur))
                    .ToArray();
                champ.SetValue(conteneur,
                    restants.Length == 0 ? null : Delegate.Combine(restants));
                return;
            }
            EventInfo? evenement = conteneur.GetType().GetEvent(
                "Changed", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            MethodInfo? methode = adaptateur.GetType().GetMethod(
                "OnTextContainerChanged", BindingFlags.Instance | BindingFlags.NonPublic);
            if (evenement == null || methode == null) return;
            Delegate gestionnaire = Delegate.CreateDelegate(
                evenement.EventHandlerType!, adaptateur, methode);
            evenement.RemoveEventHandler(conteneur, gestionnaire);
        }
        catch
        {
            // Repli : le Dispose de l'adaptateur suit quand même.
        }
    }

    private static readonly object _verrouChamps = new();
    private static readonly Dictionary<Type, FieldInfo?> _champsTextPattern = new();
    private static readonly Dictionary<Type, FieldInfo?> _champsConteneur = new();

    private static FieldInfo? ChampTextPattern(Type typePeer) =>
        ChampEnCache(_champsTextPattern, typePeer, "_textPattern");

    private static FieldInfo? ChampConteneurAdaptateur(Type typeAdaptateur) =>
        ChampEnCache(_champsConteneur, typeAdaptateur, "_textContainer");

    private static FieldInfo? ChampEnCache(
        Dictionary<Type, FieldInfo?> cache, Type type, string nom)
    {
        lock (_verrouChamps)
        {
            if (!cache.TryGetValue(type, out FieldInfo? champ))
            {
                // Remonter la hiérarchie : un champ privé de la
                // classe de base (peer ou adaptateur dérivé par
                // un consommateur) n'est pas rendu par GetField
                // sur le type dérivé.
                for (Type? courant = type; courant != null && champ == null; courant = courant.BaseType)
                    champ = courant.GetField(nom, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                cache[type] = champ;
            }
            return champ;
        }
    }

    // Dictionnaire de thème de la librairie, chargé une seule
    // fois (repli UIA pré-connexion ci-dessus). Le style pris
    // dans cette copie est celui de Generic.xaml ; ses
    // StaticResource internes se résolvent dans la copie.
    private static ResourceDictionary? _dictionnaireTheme;

    // Diagnostics des derniers échecs (UIA-08) : le message
    // d'exception nomme chaque maillon au lieu d'avaler
    // l'erreur en silence.
    private static string? _erreurStyleTheme;
    private string? _erreurApplication;
    private bool? _dernierApplyTemplate;

    private string DiagnosticFournisseur() =>
        "Le fournisseur texte du RichTextBoxCustom est indisponible "
        + $"(mode aperçu : {Controle.MarkdownPreview}, "
        + $"Style local : {Controle.ReadLocalValue(FrameworkElement.StyleProperty) != DependencyProperty.UnsetValue}, "
        + $"Template local : {Controle.ReadLocalValue(Control.TemplateProperty) != DependencyProperty.UnsetValue}, "
        + $"ApplyTemplate : {(_dernierApplyTemplate?.ToString() ?? "non appelé")}, "
        + $"boîte interne : {Controle.BoiteInterneUIA != null}, "
        + $"boîte active : {BoiteActive != null}, "
        + $"erreur d'application : {_erreurApplication ?? "aucune"}, "
        + $"erreur style de thème : {_erreurStyleTheme ?? "aucune"}).";

    private static Style? StyleThemeLibrairie()
    {
        try
        {
            _dictionnaireTheme ??= new ResourceDictionary
            {
                Source = new Uri(
                    "pack://application:,,,/CustomObjectWPF;component/Themes/Generic.xaml",
                    UriKind.Absolute)
            };
            Style? style = _dictionnaireTheme[typeof(RichTextBoxCustom)] as Style;
            if (style == null)
                _erreurStyleTheme = "style RichTextBoxCustom absent du dictionnaire chargé";
            return style;
        }
        catch (Exception ex)
        {
            // Échec fermé mais jamais silencieux : l'erreur est
            // conservée pour le diagnostic des méthodes du motif.
            _erreurStyleTheme = $"{ex.GetType().Name} : {ex.Message}";
            return null;
        }
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Document;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(RichTextBoxCustom);

    // Enfants UIA : la barre d'outils et les parties visuelles
    // (héritage UIElementAutomationPeer), moins les deux
    // boîtes texte — agrégées sur ce peer — plus les enfants
    // texte du document actif (liens Hyperlink, éléments
    // embarqués), promus à la place de la boîte active comme
    // le RichTextBox de base expose les siens
    // (RichTextBoxAutomationPeer.cs:69-73). Sans cette
    // promotion, l'arbre montrait un Document contenant un
    // Document (et un second, caché) : le lecteur d'écran
    // naviguait dans l'interne, le motif Text de l'externe
    // décrivait un autre élément que celui focalisé.
    // GetChildrenCore est appelé pendant le layout
    // (ContextLayoutManager.fireAutomationEvents →
    // UpdateSubtree, sans filet d'exception : LayoutManager.cs:670,
    // AutomationPeer.cs:2022) : il ne doit jamais lever. En
    // cas d'échec du balayage texte (peer d'élément embarqué
    // hostile), on expose la structure visuelle sans les
    // enfants texte plutôt que de faire échouer le layout.
    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var resultat = new List<AutomationPeer>();
        try
        {
            AssurerBoiteActive();
            // Marche visuelle gardée par peer (UiaHelper,
            // audit UIA équipe D) : un OnCreateAutomationPeer
            // d'hôte qui lève écarte sa branche au lieu de
            // faire échouer tout GetChildrenCore.
            List<AutomationPeer>? enfantsVisuels = null;
            try
            {
                enfantsVisuels = UiaHelper.CollecterPeersVisuels(Controle);
            }
            catch (Exception ex)
            {
                _erreurApplication = $"{ex.GetType().Name} : {ex.Message}";
            }
            Controls.RichTextBox? boiteActive = BoiteActive;
            Controls.RichTextBox? boiteInactive = Controle.BoiteInactiveUIA;
            bool promotionFaite = false;
            if (enfantsVisuels != null)
            {
                foreach (AutomationPeer enfant in enfantsVisuels)
                {
                    if (EstBoite(enfant, boiteActive))
                    {
                        enfant.EventsSource = this;
                        PromouvoirEnfantsTexte(enfant, resultat);
                        // Tentée (même en échec) : ne pas la
                        // retenter par le repli ci-dessous.
                        promotionFaite = true;
                    }
                    else if (EstBoite(enfant, boiteInactive))
                    {
                        // Agrégée mais invisible : ses enfants
                        // texte ne sont pas promus (ils
                        // décrivent l'autre document).
                        enfant.EventsSource = this;
                    }
                    else
                    {
                        resultat.Add(enfant);
                    }
                }
            }
            if (!promotionFaite && boiteActive != null)
            {
                // Boîte absente de l'arbre visuel (template
                // exotique) : promouvoir quand même ses
                // enfants texte.
                AutomationPeer? peerBoite = LierBoite(boiteActive);
                if (peerBoite != null)
                    PromouvoirEnfantsTexte(peerBoite, resultat);
            }
        }
        catch
        {
            // Filet layout : structure vide plutôt qu'exception.
            return new List<AutomationPeer>();
        }
        return UiaHelper.SansPastillesBadge(resultat);
    }

    private bool PromouvoirEnfantsTexte(AutomationPeer peerBoite, List<AutomationPeer> resultat)
    {
        try
        {
            List<AutomationPeer>? enfantsTexte = peerBoite.GetChildren();
            if (enfantsTexte != null)
                resultat.AddRange(enfantsTexte);
            return true;
        }
        catch (Exception ex)
        {
            _erreurApplication = $"{ex.GetType().Name} : {ex.Message}";
            return false;
        }
    }

    private static bool EstBoite(AutomationPeer peer, Controls.RichTextBox? boite) =>
        boite != null
        && peer is UIElementAutomationPeer peerElement
        && ReferenceEquals(peerElement.Owner, boite);

    // GetPattern est le chemin des vrais clients UIA
    // (GetPatternProvider → GetWrappedPattern → GetPattern) :
    // sans cette surcharge, le GetPattern de base rend null
    // et le motif implémenté par ce peer est invisible aux
    // lecteurs d'écran (audit 2026-12-05 — les scénarios
    // testaient par cast direct, ce qui masquait le trou).
    // Scroll est délégué à la boîte active comme le fait le
    // peer natif (RichTextBoxAutomationPeer.cs:50-58), avec
    // EventsSource repointé ici.
    /// <inheritdoc/>
    public override object? GetPattern(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.Text)
            return this;
        if (patternInterface == PatternInterface.Scroll)
        {
            try
            {
                if (!AssurerBoiteActive())
                    return null;
                Controls.RichTextBox boite = BoiteActive!;
                RafraichirAdaptateurSiPerime(boite);
                object? scroll = LierBoite(boite)?.GetPattern(PatternInterface.Scroll);
                if (scroll is AutomationPeer peerScroll)
                    peerScroll.EventsSource = this;
                // Scroll gardé : le ScrollViewer de la boîte rend son
                // SetScrollPercent tel quel — NaN y passe les bornes (voir
                // FournisseurScrollGarde).
                return scroll is IScrollProvider fournisseur
                    ? new FournisseurScrollGarde(fournisseur)
                    : scroll;
            }
            catch (Exception ex)
            {
                _erreurApplication = $"{ex.GetType().Name} : {ex.Message}";
                return null;
            }
        }
        return base.GetPattern(patternInterface);
    }

    // Le contrôle lui-même n'est pas focusable (Focusable =
    // false, l'arrêt Tab est la boîte interne) : le focus UIA
    // doit aller à la boîte active, sinon SetFocus lève
    // « SetFocusFailed » sur un Document que le lecteur
    // d'écran croit focalisable (audit UIA 2026-12-05,
    // équipe C).
    /// <inheritdoc/>
    protected override void SetFocusCore()
    {
        AssurerBoiteActive();
        UiaHelper.FocaliserCible(Controle, BoiteActive);
    }

    /// <inheritdoc/>
    protected override bool IsKeyboardFocusableCore()
    {
        try
        {
            AssurerBoiteActive();
            return UiaHelper.EstFocusableClavier(BoiteActive);
        }
        catch
        {
            return false;
        }
    }

    /// <inheritdoc/>
    protected override bool HasKeyboardFocusCore()
    {
        try
        {
            return BoiteActive?.IsKeyboardFocused == true;
        }
        catch
        {
            return false;
        }
    }

    // Un peer ne doit jamais lever sur un objet consommateur
    // hostile (TPL-05) : le GetNameCore de base passe par
    // LabeledBy (GetName du peer étiquette) et GetPlainText
    // (Content.ToString d'un ContentControl), le GetHelpTextCore
    // de base par le ToolTip FrameworkElement et son
    // GetPlainText. Comme TextAutomationPeer (sources WPF),
    // le nom d'un Document ne vient jamais du texte du
    // document : AutomationProperties.Name, sinon étiquette,
    // sinon vide. Repli gardé sur AutomationProperties.
    /// <inheritdoc/>
    protected override string GetNameCore()
    {
        try
        {
            string nom = AutomationProperties.GetName(Controle);
            if (string.IsNullOrEmpty(nom))
            {
                AutomationPeer? etiquette = GetLabeledByCore();
                if (etiquette != null)
                    nom = etiquette.GetName();
            }
            return nom ?? string.Empty;
        }
        catch
        {
            return AutomationProperties.GetName(Controle) ?? string.Empty;
        }
    }

    /// <inheritdoc/>
    protected override string GetHelpTextCore()
    {
        try { return base.GetHelpTextCore(); }
        catch { return AutomationProperties.GetHelpText(Controle) ?? string.Empty; }
    }

    /// <inheritdoc/>
    public ITextRangeProvider DocumentRange => FournisseurInterne?.DocumentRange
        ?? throw new ElementNotAvailableException(DiagnosticFournisseur());

    /// <inheritdoc/>
    public SupportedTextSelection SupportedTextSelection =>
        FournisseurInterne?.SupportedTextSelection ?? SupportedTextSelection.None;

    /// <inheritdoc/>
    public ITextRangeProvider[] GetSelection() =>
        FournisseurInterne?.GetSelection() ?? Array.Empty<ITextRangeProvider>();

    /// <inheritdoc/>
    public ITextRangeProvider[] GetVisibleRanges() =>
        FournisseurInterne?.GetVisibleRanges() ?? Array.Empty<ITextRangeProvider>();

    /// <inheritdoc/>
    public ITextRangeProvider RangeFromChild(IRawElementProviderSimple childElement)
    {
        Compat.ThrowIfNull(childElement);
        ITextProvider fournisseur = FournisseurInterne
            ?? throw new ElementNotAvailableException(DiagnosticFournisseur());
        VerifierEnfantDuConteneurActif(childElement);
        return fournisseur.RangeFromChild(childElement);
    }

    /// <inheritdoc/>
    public ITextRangeProvider RangeFromPoint(Point point) =>
        FournisseurInterne?.RangeFromPoint(point)
        ?? throw new ElementNotAvailableException(DiagnosticFournisseur());

    // Un enfant texte de l'autre boîte (lien de l'aperçu
    // pendant l'édition, ou l'inverse) n'appartient pas au
    // conteneur servi : l'adaptateur natif construirait une
    // plage sur les pointeurs étrangers, puis Select /
    // Compare lèveraient ArgumentException (ValidateAndThrow,
    // TextRangeAdaptor.cs:505) au lieu de l'
    // InvalidOperationException attendue pour un enfant
    // invalide. On refuse donc tôt, avec le bon type. Les
    // enfants UIElement étrangers restent tranchés par
    // l'adaptateur natif (même InvalidOperationException
    // après balayage, parité base).
    private void VerifierEnfantDuConteneurActif(IRawElementProviderSimple childElement)
    {
        Controls.RichTextBox? boite = BoiteActive;
        if (boite?.Document == null) return;
        TextPointer? positionEnfant = null;
        try
        {
            AutomationPeer? peer = PeerFromProvider(childElement);
            object? proprietaire = peer switch
            {
                ContentElementAutomationPeer peerContenu => peerContenu.Owner,
                UIElementAutomationPeer peerElement => peerElement.Owner,
                _ => null
            };
            if (proprietaire is TextElement elementTexte)
            {
                positionEnfant = elementTexte.ElementStart;
            }
            else if (proprietaire is DependencyObject objet)
            {
                if (LogicalTreeHelper.GetParent(objet) is TextElement parentTexte)
                    positionEnfant = parentTexte.ContentStart;
            }
        }
        catch
        {
            // Vérification au mieux : en cas d'échec, laisser
            // l'adaptateur natif décider.
            return;
        }
        if (positionEnfant == null) return;
        // Sonde publique d'appartenance : CompareTo lève
        // ArgumentException entre deux arbres de texte
        // (ValidationHelper.VerifyPosition, TextPointer.cs:454).
        try
        {
            _ = boite.Document.ContentStart.CompareTo(positionEnfant);
        }
        catch (ArgumentException)
        {
            throw new InvalidOperationException(
                "L'élément enfant n'appartient pas au document actif du RichTextBoxCustom.");
        }
    }
}
