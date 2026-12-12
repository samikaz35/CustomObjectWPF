// CustomObjectWPF — Langues — résolution de langue et textes embarqués

using Microsoft.Win32;
using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Controls = System.Windows.Controls;
using Media = System.Windows.Media;
using WPF = System.Windows;

namespace CustomObjectWPF.Model;

/// <summary>
/// Résolution de langue partagée : l'extraction,
/// fidèle, de la logique v55 de RichTextBoxCustom, pour que les
/// contrôles qui auront leurs propres textes (FilePicker en
/// premier) résolvent la langue de la même façon au lieu de
/// recopier le code. Fonctions pures, sans état : une étiquette
/// explicite (UiLanguage) gagne, sinon la Language héritée,
/// sinon en-US. Les tables de textes restent dans chaque
/// contrôle ; ici on ne décide que QUELLE langue.
/// </summary>
internal static class LanguageResolver
{
    /// <summary>Étiquette de repli quand rien n'est renseigné.</summary>
    internal const string FallbackTag = "en-US";

    /// <summary>
    /// Étiquette de langue effective (BCP 47) : uiLanguage si
    /// renseignée (espaces ignorés), sinon l'étiquette héritée
    /// (la Language de la fenêtre), sinon en-US.
    /// </summary>
    internal static string EffectiveTag(string? uiLanguage, string? inheritedTag)
    {
        string etiquette = (uiLanguage ?? "").Trim();
        if (etiquette.Length == 0) etiquette = (inheritedTag ?? "").Trim();
        if (etiquette.Length == 0) etiquette = FallbackTag;
        return etiquette;
    }

    /// <summary>
    /// Sous-étiquette principale normalisée ("fr-CA" -> "fr",
    /// "FR_fr" -> "fr"). Étiquette vide ou null : "".
    /// </summary>
    internal static string PrimarySubtag(string? tag)
    {
        string t = (tag ?? "").Trim().Replace('_', '-').ToLowerInvariant();
        int tiret = t.IndexOf('-');
        return tiret >= 0 ? t.Substring(0, tiret) : t;
    }

    /// <summary>
    /// Clé de table des textes embarqués pour une étiquette :
    /// fr / de / es explicites, tout le reste -> en (repli
    /// anglais d'office, Samuel 2026-12-01).
    /// </summary>
    internal static string TableKey(string? tag)
    {
        string code = PrimarySubtag(tag);
        return code is "fr" or "de" or "es" ? code : "en";
    }

    /// <summary>
    /// Clé de table pour le couple (UiLanguage, Language
    /// héritée) : EffectiveTag puis TableKey, en un appel.
    /// </summary>
    internal static string ResolveTableKey(string? uiLanguage, string? inheritedTag)
        => TableKey(EffectiveTag(uiLanguage, inheritedTag));

    /// <summary>
    /// Étiquette du correcteur orthographique : culture
    /// canonique de la langue effective pour les 4 langues du
    /// correcteur WPF (fr-FR / en-US / de-DE / es-ES). Hors des
    /// 4, l'étiquette effective telle quelle : une
    /// UiLanguage posée gagne (UiLanguage="it-IT" donne un
    /// correcteur italien même si la Language héritée est
    /// fr-FR) ; sans UiLanguage, l'héritée est gardée (pas de
    /// forçage en anglais : un correcteur italien hérité reste
    /// italien même si les textes retombent en anglais).
    /// </summary>
    internal static string SpellCheckTag(string? uiLanguage, string? inheritedTag)
    {
        return PrimarySubtag(EffectiveTag(uiLanguage, inheritedTag)) switch
        {
            "fr" => "fr-FR",
            "de" => "de-DE",
            "es" => "es-ES",
            "en" => "en-US",
            _ => EffectiveTag(uiLanguage, inheritedTag),
        };
    }

    /// <summary>
    /// Langue du correcteur, prête à poser sur
    /// FrameworkElement.Language : même règle que SpellCheckTag.
    /// Hors des 4 langues, une UiLanguage posée gagne (v57,
    /// C12) ; sans UiLanguage, on renvoie la XmlLanguage
    /// héritée telle quelle (la même instance, rien de
    /// reconstruit). Une étiquette UiLanguage illisible
    /// retombe sur l'héritée, jamais de plantage.
    /// </summary>
    internal static XmlLanguage SpellCheckLanguage(string? uiLanguage, XmlLanguage? inherited)
    {
        switch (PrimarySubtag(EffectiveTag(uiLanguage, inherited?.IetfLanguageTag)))
        {
            case "fr": return XmlLanguage.GetLanguage("fr-FR");
            case "de": return XmlLanguage.GetLanguage("de-DE");
            case "es": return XmlLanguage.GetLanguage("es-ES");
            case "en": return XmlLanguage.GetLanguage("en-US");
        }
        // Hors des 4 : l'étiquette effective gagne (UiLanguage
        // posée, sinon héritée — EffectiveTag). Sans UiLanguage,
        // l'héritée telle quelle, sans rien reconstruire.
        if (string.IsNullOrWhiteSpace(uiLanguage))
            return inherited ?? XmlLanguage.GetLanguage(FallbackTag);
        try
        {
            return XmlLanguage.GetLanguage(EffectiveTag(uiLanguage, inherited?.IetfLanguageTag));
        }
        catch (ArgumentException)
        {
            // Étiquette illisible : on retombe sur l'héritée,
            // jamais de plantage (même garde que le site
            // d'appel RichTextBoxCustom, v57 lot D).
            return inherited ?? XmlLanguage.GetLanguage(FallbackTag);
        }
    }
}
/// <summary>
/// Table de chaînes partagée : les textes
/// embarqués FR/EN/DE/ES de RichTextBoxCustom, ColorPickerCustom
/// et FilePickerCustom, fusionnés en un seul registre clé -> texte
/// (les clés sont déjà préfixées par contrôle : RichTextBox_*,
/// ColorPicker_*, FilePicker_*). Avant, chaque contrôle portait
/// ses quatre dictionnaires et sa copie de TexteLangue ; la
/// résolution (quelle table) vivait déjà dans LanguageResolver.
/// Ici on décide aussi QUEL texte : même table choisie, même
/// repli (clé absente -> le repli anglais du site d'appel, jamais
/// la table anglaise en douce), textes caractère pour caractère
/// identiques aux tables v58 (prouvé par script contre la
/// baseline). Hors fr/de/es, la table anglaise gagne (repli
/// anglais d'office, Samuel 2026-12-01).
/// </summary>
internal static class StringTable
{
    private static readonly Dictionary<string, string> Fr = new()
    {
        { "RichTextBox_Toolbar_Font", "Police" },
        { "RichTextBox_Toolbar_Size", "Taille" },
        { "RichTextBox_Toolbar_Bold", "Gras" },
        { "RichTextBox_Toolbar_Italic", "Italique" },
        { "RichTextBox_Toolbar_Underline", "Souligné" },
        { "RichTextBox_Toolbar_Strikethrough", "Barré" },
        { "RichTextBox_Toolbar_TextColor", "Couleur du texte (chevron : choisir la couleur)" },
        { "RichTextBox_Toolbar_Highlight", "Surligneur (chevron : choisir la couleur)" },
        { "RichTextBox_Toolbar_AlignLeft", "Aligner à gauche" },
        { "RichTextBox_Toolbar_AlignCenter", "Centrer" },
        { "RichTextBox_Toolbar_AlignRight", "Aligner à droite" },
        { "RichTextBox_Toolbar_Justify", "Justifier" },
        { "RichTextBox_Toolbar_Bullets", "Puces" },
        { "RichTextBox_Toolbar_Numbering", "Numérotation" },
        { "RichTextBox_Toolbar_Undo", "Annuler" },
        { "RichTextBox_Toolbar_Redo", "Rétablir" },
        { "RichTextBox_Toolbar_ClearFormatting", "Effacer la mise en forme" },
        { "RichTextBox_Toolbar_MoreTools", "Plus d'outils" },
        { "RichTextBox_Toolbar_Search", "Rechercher" },
        { "RichTextBox_Toolbar_Markdown", "Source ⇄ Aperçu" },
        { "RichTextBox_Toolbar_MarkdownTooltip", "Basculer entre la source et l'aperçu" },
        { "RichTextBox_Search_Title", "Rechercher dans le texte" },
        { "RichTextBox_Search_Next", "Suivant" },
        { "RichTextBox_Search_Previous", "Précédent" },
        { "RichTextBox_Search_NotFound", "Introuvable" },
        { "RichTextBox_StatusBar", "{0} mots · {1} caractères" },
        { "RichTextBox_PreviewTruncated", "aperçu tronqué" },
        { "RichTextBox_BlockEdit_Tooltip", "Source Markdown — Échap annule, Ctrl+Entrée confirme" },
        { "ColorPicker_NoColor", "Aucune couleur" },
        { "ColorPicker_Copy", "Copier" },
        { "ColorPicker_Copied", "Copié !" },
        { "ColorPicker_Channel_Red", "R" },
        { "ColorPicker_Channel_Green", "V" },
        { "ColorPicker_Channel_Blue", "B" },
        { "FilePicker_Button_Browse", "Parcourir…" },
        { "FilePicker_Dialog_Title", "Choisir un fichier" },
        { "FilePicker_Dialog_FilterAllFiles", "Tous les fichiers" },
        { "FilePicker_Watermark_NoFile", "Aucun fichier choisi" },
        { "TextBox_Clear", "Effacer le texte" },
        { "SearchBox_Search", "Rechercher" },
        { "Toast_Close", "Fermer" },
        { "TagBox_RemoveTag", "Retirer « {0} »" },
        { "TimePicker_ClockButton", "Sélecteur d'heure" },
        { "TimePicker_HourUp", "Augmenter l'heure" },
        { "TimePicker_HourDown", "Diminuer l'heure" },
        { "TimePicker_MinuteUp", "Augmenter les minutes" },
        { "TimePicker_MinuteDown", "Diminuer les minutes" },
        { "TimePicker_SecondUp", "Augmenter les secondes" },
        { "TimePicker_SecondDown", "Diminuer les secondes" },
        { "TimePicker_MillisecondUp", "Augmenter les millisecondes" },
        { "TimePicker_MillisecondDown", "Diminuer les millisecondes" },
        { "DatePicker_CalendarButton", "Calendrier" },
                { "Pagination_Type", "pagination" },
        { "Pagination_FirstPage", "Première page" },
        { "Pagination_PreviousPage", "Page précédente" },
        { "Pagination_NextPage", "Page suivante" },
        { "Pagination_LastPage", "Dernière page" },
        { "Pagination_PageOf", "Page {0} sur {1}" },
        { "Pagination_Page", "Page {0}" },
        { "Pagination_CurrentPageSuffix", " (page actuelle)" },
        { "Pagination_HiddenPages", "Pages masquées" },
        { "Segmented_Type", "contrôle segmenté" },
        { "Progress_Indeterminate", "Indéterminé" },
        { "NumericUpDown_Up", "Augmenter la valeur" },
        { "NumericUpDown_Down", "Diminuer la valeur" },
        { "ColorPicker_SliderRed", "Canal rouge" },
        { "ColorPicker_SliderGreen", "Canal vert" },
        { "ColorPicker_SliderBlue", "Canal bleu" },
        { "ColorPicker_FieldButton", "Choisir une couleur" },
        { "RangeSlider_LowerThumb", "Borne basse" },
        { "RangeSlider_UpperThumb", "Borne haute" },
        { "Badge_Dot", "notification" },
        { "MessageBox_OK", "OK" },
        { "MessageBox_Cancel", "Annuler" },
        { "MessageBox_Yes", "Oui" },
        { "MessageBox_No", "Non" },
        { "MessageBox_Retry", "Réessayer" },
        { "MessageBox_Abort", "Abandonner" },
        { "MessageBox_Ignore", "Ignorer" },
        { "MessageBox_TryAgain", "Réessayer" },
        { "MessageBox_Continue", "Continuer" },
        { "MessageBox_Truncated", "[texte tronqué à l'affichage]" },
    };

    private static readonly Dictionary<string, string> En = new()
    {
        { "RichTextBox_Toolbar_Font", "Font" },
        { "RichTextBox_Toolbar_Size", "Size" },
        { "RichTextBox_Toolbar_Bold", "Bold" },
        { "RichTextBox_Toolbar_Italic", "Italic" },
        { "RichTextBox_Toolbar_Underline", "Underline" },
        { "RichTextBox_Toolbar_Strikethrough", "Strikethrough" },
        { "RichTextBox_Toolbar_TextColor", "Text color (chevron: choose color)" },
        { "RichTextBox_Toolbar_Highlight", "Highlight (chevron: choose color)" },
        { "RichTextBox_Toolbar_AlignLeft", "Align left" },
        { "RichTextBox_Toolbar_AlignCenter", "Align center" },
        { "RichTextBox_Toolbar_AlignRight", "Align right" },
        { "RichTextBox_Toolbar_Justify", "Justify" },
        { "RichTextBox_Toolbar_Bullets", "Bullets" },
        { "RichTextBox_Toolbar_Numbering", "Numbering" },
        { "RichTextBox_Toolbar_Undo", "Undo" },
        { "RichTextBox_Toolbar_Redo", "Redo" },
        { "RichTextBox_Toolbar_ClearFormatting", "Clear formatting" },
        { "RichTextBox_Toolbar_MoreTools", "More tools" },
        { "RichTextBox_Toolbar_Search", "Search" },
        { "RichTextBox_Toolbar_Markdown", "Source ⇄ Preview" },
        { "RichTextBox_Toolbar_MarkdownTooltip", "Switch between source and preview" },
        { "RichTextBox_Search_Title", "Search in the text" },
        { "RichTextBox_Search_Next", "Next" },
        { "RichTextBox_Search_Previous", "Previous" },
        { "RichTextBox_Search_NotFound", "Not found" },
        { "RichTextBox_StatusBar", "{0} words · {1} characters" },
        { "RichTextBox_PreviewTruncated", "preview truncated" },
        { "RichTextBox_BlockEdit_Tooltip", "Markdown source — Esc cancels, Ctrl+Enter confirms" },
        { "ColorPicker_NoColor", "No color" },
        { "ColorPicker_Copy", "Copy" },
        { "ColorPicker_Copied", "Copied!" },
        { "ColorPicker_Channel_Red", "R" },
        { "ColorPicker_Channel_Green", "G" },
        { "ColorPicker_Channel_Blue", "B" },
        { "FilePicker_Button_Browse", "Browse…" },
        { "FilePicker_Dialog_Title", "Choose a file" },
        { "FilePicker_Dialog_FilterAllFiles", "All files" },
        { "FilePicker_Watermark_NoFile", "No file selected" },
        { "TextBox_Clear", "Clear text" },
        { "SearchBox_Search", "Search" },
        { "Toast_Close", "Close" },
        { "TagBox_RemoveTag", "Remove \u201c{0}\u201d" },
        { "TimePicker_ClockButton", "Time picker" },
        { "TimePicker_HourUp", "Increase hour" },
        { "TimePicker_HourDown", "Decrease hour" },
        { "TimePicker_MinuteUp", "Increase minutes" },
        { "TimePicker_MinuteDown", "Decrease minutes" },
        { "TimePicker_SecondUp", "Increase seconds" },
        { "TimePicker_SecondDown", "Decrease seconds" },
        { "TimePicker_MillisecondUp", "Increase milliseconds" },
        { "TimePicker_MillisecondDown", "Decrease milliseconds" },
        { "DatePicker_CalendarButton", "Calendar" },
                { "Pagination_Type", "pagination" },
        { "Pagination_FirstPage", "First page" },
        { "Pagination_PreviousPage", "Previous page" },
        { "Pagination_NextPage", "Next page" },
        { "Pagination_LastPage", "Last page" },
        { "Pagination_PageOf", "Page {0} of {1}" },
        { "Pagination_Page", "Page {0}" },
        { "Pagination_CurrentPageSuffix", " (current page)" },
        { "Pagination_HiddenPages", "Hidden pages" },
        { "Segmented_Type", "segmented control" },
        { "Progress_Indeterminate", "Indeterminate" },
        { "NumericUpDown_Up", "Increase value" },
        { "NumericUpDown_Down", "Decrease value" },
        { "ColorPicker_SliderRed", "Red channel" },
        { "ColorPicker_SliderGreen", "Green channel" },
        { "ColorPicker_SliderBlue", "Blue channel" },
        { "ColorPicker_FieldButton", "Choose a color" },
        { "RangeSlider_LowerThumb", "Lower bound" },
        { "RangeSlider_UpperThumb", "Upper bound" },
        { "Badge_Dot", "notification" },
        { "MessageBox_OK", "OK" },
        { "MessageBox_Cancel", "Cancel" },
        { "MessageBox_Yes", "Yes" },
        { "MessageBox_No", "No" },
        { "MessageBox_Retry", "Retry" },
        { "MessageBox_Abort", "Abort" },
        { "MessageBox_Ignore", "Ignore" },
        { "MessageBox_TryAgain", "Try Again" },
        { "MessageBox_Continue", "Continue" },
        { "MessageBox_Truncated", "[text truncated for display]" },
    };

    private static readonly Dictionary<string, string> De = new()
    {
        { "RichTextBox_Toolbar_Font", "Schriftart" },
        { "RichTextBox_Toolbar_Size", "Größe" },
        { "RichTextBox_Toolbar_Bold", "Fett" },
        { "RichTextBox_Toolbar_Italic", "Kursiv" },
        { "RichTextBox_Toolbar_Underline", "Unterstrichen" },
        { "RichTextBox_Toolbar_Strikethrough", "Durchgestrichen" },
        { "RichTextBox_Toolbar_TextColor", "Textfarbe (Pfeil: Farbe wählen)" },
        { "RichTextBox_Toolbar_Highlight", "Hervorheben (Pfeil: Farbe wählen)" },
        { "RichTextBox_Toolbar_AlignLeft", "Linksbündig" },
        { "RichTextBox_Toolbar_AlignCenter", "Zentriert" },
        { "RichTextBox_Toolbar_AlignRight", "Rechtsbündig" },
        { "RichTextBox_Toolbar_Justify", "Blocksatz" },
        { "RichTextBox_Toolbar_Bullets", "Aufzählungszeichen" },
        { "RichTextBox_Toolbar_Numbering", "Nummerierung" },
        { "RichTextBox_Toolbar_Undo", "Rückgängig" },
        { "RichTextBox_Toolbar_Redo", "Wiederholen" },
        { "RichTextBox_Toolbar_ClearFormatting", "Formatierung löschen" },
        { "RichTextBox_Toolbar_MoreTools", "Weitere Werkzeuge" },
        { "RichTextBox_Toolbar_Search", "Suchen" },
        { "RichTextBox_Toolbar_Markdown", "Quelle ⇄ Vorschau" },
        { "RichTextBox_Toolbar_MarkdownTooltip", "Zwischen Quelle und Vorschau wechseln" },
        { "RichTextBox_Search_Title", "Im Text suchen" },
        { "RichTextBox_Search_Next", "Weiter" },
        { "RichTextBox_Search_Previous", "Zurück" },
        { "RichTextBox_Search_NotFound", "Nicht gefunden" },
        { "RichTextBox_StatusBar", "{0} Wörter · {1} Zeichen" },
        { "RichTextBox_PreviewTruncated", "Vorschau abgeschnitten" },
        { "RichTextBox_BlockEdit_Tooltip", "Markdown-Quelle — Esc bricht ab, Strg+Eingabe bestätigt" },
        { "ColorPicker_NoColor", "Keine Farbe" },
        { "ColorPicker_Copy", "Kopieren" },
        { "ColorPicker_Copied", "Kopiert!" },
        { "ColorPicker_Channel_Red", "R" },
        { "ColorPicker_Channel_Green", "G" },
        { "ColorPicker_Channel_Blue", "B" },
        { "FilePicker_Button_Browse", "Durchsuchen…" },
        { "FilePicker_Dialog_Title", "Datei auswählen" },
        { "FilePicker_Dialog_FilterAllFiles", "Alle Dateien" },
        { "FilePicker_Watermark_NoFile", "Keine Datei ausgewählt" },
        { "TextBox_Clear", "Text löschen" },
        { "SearchBox_Search", "Suchen" },
        { "Toast_Close", "Schließen" },
        { "TagBox_RemoveTag", "\u201e{0}\u201c entfernen" },
        { "TimePicker_ClockButton", "Zeitauswahl" },
        { "TimePicker_HourUp", "Stunde erhöhen" },
        { "TimePicker_HourDown", "Stunde verringern" },
        { "TimePicker_MinuteUp", "Minuten erhöhen" },
        { "TimePicker_MinuteDown", "Minuten verringern" },
        { "TimePicker_SecondUp", "Sekunden erhöhen" },
        { "TimePicker_SecondDown", "Sekunden verringern" },
        { "TimePicker_MillisecondUp", "Millisekunden erhöhen" },
        { "TimePicker_MillisecondDown", "Millisekunden verringern" },
        { "DatePicker_CalendarButton", "Kalender" },
                { "Pagination_Type", "Seitennavigation" },
        { "Pagination_FirstPage", "Erste Seite" },
        { "Pagination_PreviousPage", "Vorherige Seite" },
        { "Pagination_NextPage", "Nächste Seite" },
        { "Pagination_LastPage", "Letzte Seite" },
        { "Pagination_PageOf", "Seite {0} von {1}" },
        { "Pagination_Page", "Seite {0}" },
        { "Pagination_CurrentPageSuffix", " (aktuelle Seite)" },
        { "Pagination_HiddenPages", "Ausgeblendete Seiten" },
        { "Segmented_Type", "segmentierte Steuerung" },
        { "Progress_Indeterminate", "Unbestimmt" },
        { "NumericUpDown_Up", "Wert erhöhen" },
        { "NumericUpDown_Down", "Wert verringern" },
        { "ColorPicker_SliderRed", "Rotkanal" },
        { "ColorPicker_SliderGreen", "Grünkanal" },
        { "ColorPicker_SliderBlue", "Blaukanal" },
        { "ColorPicker_FieldButton", "Farbe auswählen" },
        { "RangeSlider_LowerThumb", "Untere Grenze" },
        { "RangeSlider_UpperThumb", "Obere Grenze" },
        { "Badge_Dot", "Benachrichtigung" },
        { "MessageBox_OK", "OK" },
        { "MessageBox_Cancel", "Abbrechen" },
        { "MessageBox_Yes", "Ja" },
        { "MessageBox_No", "Nein" },
        { "MessageBox_Retry", "Wiederholen" },
        { "MessageBox_Abort", "Abbrechen" },
        { "MessageBox_Ignore", "Ignorieren" },
        { "MessageBox_TryAgain", "Erneut versuchen" },
        { "MessageBox_Continue", "Weiter" },
        { "MessageBox_Truncated", "[Text zur Anzeige gekürzt]" },
    };

    private static readonly Dictionary<string, string> Es = new()
    {
        { "RichTextBox_Toolbar_Font", "Fuente" },
        { "RichTextBox_Toolbar_Size", "Tamaño" },
        { "RichTextBox_Toolbar_Bold", "Negrita" },
        { "RichTextBox_Toolbar_Italic", "Cursiva" },
        { "RichTextBox_Toolbar_Underline", "Subrayado" },
        { "RichTextBox_Toolbar_Strikethrough", "Tachado" },
        { "RichTextBox_Toolbar_TextColor", "Color del texto (flecha: elegir color)" },
        { "RichTextBox_Toolbar_Highlight", "Resaltar (flecha: elegir color)" },
        { "RichTextBox_Toolbar_AlignLeft", "Alinear a la izquierda" },
        { "RichTextBox_Toolbar_AlignCenter", "Centrar" },
        { "RichTextBox_Toolbar_AlignRight", "Alinear a la derecha" },
        { "RichTextBox_Toolbar_Justify", "Justificar" },
        { "RichTextBox_Toolbar_Bullets", "Viñetas" },
        { "RichTextBox_Toolbar_Numbering", "Numeración" },
        { "RichTextBox_Toolbar_Undo", "Deshacer" },
        { "RichTextBox_Toolbar_Redo", "Rehacer" },
        { "RichTextBox_Toolbar_ClearFormatting", "Borrar formato" },
        { "RichTextBox_Toolbar_MoreTools", "Más herramientas" },
        { "RichTextBox_Toolbar_Search", "Buscar" },
        { "RichTextBox_Toolbar_Markdown", "Fuente ⇄ Vista previa" },
        { "RichTextBox_Toolbar_MarkdownTooltip", "Cambiar entre fuente y vista previa" },
        { "RichTextBox_Search_Title", "Buscar en el texto" },
        { "RichTextBox_Search_Next", "Siguiente" },
        { "RichTextBox_Search_Previous", "Anterior" },
        { "RichTextBox_Search_NotFound", "No encontrado" },
        { "RichTextBox_StatusBar", "{0} palabras · {1} caracteres" },
        { "RichTextBox_PreviewTruncated", "vista previa truncada" },
        { "RichTextBox_BlockEdit_Tooltip", "Fuente Markdown — Esc cancela, Ctrl+Enter confirma" },
        { "ColorPicker_NoColor", "Sin color" },
        { "ColorPicker_Copy", "Copiar" },
        { "ColorPicker_Copied", "¡Copiado!" },
        { "ColorPicker_Channel_Red", "R" },
        { "ColorPicker_Channel_Green", "V" },
        { "ColorPicker_Channel_Blue", "A" },
        { "FilePicker_Button_Browse", "Examinar…" },
        { "FilePicker_Dialog_Title", "Elegir un archivo" },
        { "FilePicker_Dialog_FilterAllFiles", "Todos los archivos" },
        { "FilePicker_Watermark_NoFile", "Ningún archivo seleccionado" },
        { "TextBox_Clear", "Borrar texto" },
        { "SearchBox_Search", "Buscar" },
        { "Toast_Close", "Cerrar" },
        { "TagBox_RemoveTag", "Quitar «{0}»" },
        { "TimePicker_ClockButton", "Selector de hora" },
        { "TimePicker_HourUp", "Aumentar la hora" },
        { "TimePicker_HourDown", "Disminuir la hora" },
        { "TimePicker_MinuteUp", "Aumentar los minutos" },
        { "TimePicker_MinuteDown", "Disminuir los minutos" },
        { "TimePicker_SecondUp", "Aumentar los segundos" },
        { "TimePicker_SecondDown", "Disminuir los segundos" },
        { "TimePicker_MillisecondUp", "Aumentar los milisegundos" },
        { "TimePicker_MillisecondDown", "Disminuir los milisegundos" },
        { "DatePicker_CalendarButton", "Calendario" },
                { "Pagination_Type", "paginación" },
        { "Pagination_FirstPage", "Primera página" },
        { "Pagination_PreviousPage", "Página anterior" },
        { "Pagination_NextPage", "Página siguiente" },
        { "Pagination_LastPage", "Última página" },
        { "Pagination_PageOf", "Página {0} de {1}" },
        { "Pagination_Page", "Página {0}" },
        { "Pagination_CurrentPageSuffix", " (página actual)" },
        { "Pagination_HiddenPages", "Páginas ocultas" },
        { "Segmented_Type", "control segmentado" },
        { "Progress_Indeterminate", "Indeterminado" },
        { "NumericUpDown_Up", "Aumentar el valor" },
        { "NumericUpDown_Down", "Disminuir el valor" },
        { "ColorPicker_SliderRed", "Canal rojo" },
        { "ColorPicker_SliderGreen", "Canal verde" },
        { "ColorPicker_SliderBlue", "Canal azul" },
        { "ColorPicker_FieldButton", "Elegir un color" },
        { "RangeSlider_LowerThumb", "Límite inferior" },
        { "RangeSlider_UpperThumb", "Límite superior" },
        { "Badge_Dot", "notificación" },
        { "MessageBox_OK", "Aceptar" },
        { "MessageBox_Cancel", "Cancelar" },
        { "MessageBox_Yes", "Sí" },
        { "MessageBox_No", "No" },
        { "MessageBox_Retry", "Reintentar" },
        { "MessageBox_Abort", "Anular" },
        { "MessageBox_Ignore", "Omitir" },
        { "MessageBox_TryAgain", "Volver a intentar" },
        { "MessageBox_Continue", "Continuar" },
        { "MessageBox_Truncated", "[texto truncado para mostrar]" },
    };

    /// <summary>
    /// Table des textes pour une clé de table ("fr"/"de"/"es",
    /// tout le reste -> anglais). La table retournée est partagée :
    /// ne pas la modifier.
    /// </summary>
    internal static IReadOnlyDictionary<string, string> Table(string tableKey)
    {
        return tableKey switch
        {
            "fr" => Fr,
            "de" => De,
            "es" => Es,
            _ => En,
        };
    }

    /// <summary>
    /// Texte d'une clé dans la table demandée ; clé absente ->
    /// repliAnglais (le texte anglais du site d'appel, comme
    /// avant la fusion : la table anglaise n'est PAS consultée en
    /// second, un texte manquant dans une langue reste visible
    /// comme repli explicite plutôt que masqué).
    /// </summary>
    internal static string Resolve(string tableKey, string cle, string repliAnglais)
    {
        return Table(tableKey).TryGetValue(cle, out string? valeur) ? valeur : repliAnglais;
    }

    /// <summary>
    /// Texte d'une clé dans la langue effective (UiLanguage,
    /// sinon Language héritée) : LanguageResolver choisit la
    /// table, Resolve choisit le texte.
    /// </summary>
    internal static string Get(string cle, string repliAnglais, string? uiLanguage, string? inheritedTag)
    {
        return Resolve(LanguageResolver.ResolveTableKey(uiLanguage, inheritedTag), cle, repliAnglais);
    }
}
