// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de Langues.cs:162 le 2026-12-08 — adaptations : verbatim sauf visibilité (table FR fusionnée v59).
// Extrait de Langues.cs:238 le 2026-12-08 — adaptations : verbatim sauf visibilité (table EN fusionnée v59).
// Extrait de Langues.cs:314 le 2026-12-08 — adaptations : verbatim sauf visibilité (table DE fusionnée v59).
// Extrait de Langues.cs:390 le 2026-12-08 — adaptations : verbatim sauf visibilité (table ES fusionnée v59).
// Extrait de Langues.cs:471 le 2026-12-08 — adaptations : verbatim sauf visibilité.
// Extrait de Langues.cs:489 le 2026-12-08 — adaptations : verbatim sauf visibilité (clé absente -> repli du site d'appel).
// Extrait de Langues.cs:499 le 2026-12-08 — adaptations : verbatim sauf visibilité ; LanguageResolver -> LangueExtrait (même extraction, Langue.g.cs).
// Extrait de Securite.cs:48 le 2026-12-08 — adaptations : verbatim sauf visibilité.
// Extrait de Securite.cs:51 le 2026-12-08 — adaptations : verbatim sauf visibilité.
// Extrait de Securite.cs:54 le 2026-12-08 — adaptations : verbatim sauf visibilité.
// Extrait de Securite.cs:57 le 2026-12-08 — adaptations : verbatim sauf visibilité.
// Extrait de Securite.cs:60 le 2026-12-08 — adaptations : verbatim sauf visibilité.
// Extrait de Securite.cs:63 le 2026-12-08 — adaptations : verbatim sauf visibilité.
// Extrait de Securite.cs:71 le 2026-12-08 — adaptations : verbatim sauf visibilité.
// Extrait de Securite.cs:80 le 2026-12-08 — adaptations : verbatim sauf visibilité.
// Extrait de Securite.cs:93 le 2026-12-08 — adaptations : verbatim sauf visibilité.
// Extrait de Securite.cs:180 le 2026-12-08 — adaptations : verbatim sauf visibilité (chiffres natifs équipe 3, 2026-12-06).
// Extrait de Securite.cs:112 le 2026-12-08 — adaptations : verbatim sauf visibilité.
// Extrait de Securite.cs:126 le 2026-12-08 — adaptations : verbatim sauf visibilité.
// Extrait de Securite.cs:364 le 2026-12-08 — adaptations : verbatim sauf visibilité.
// Extrait de Securite.cs:380 le 2026-12-08 — adaptations : verbatim sauf visibilité.
// Extrait de Securite.cs:397 le 2026-12-08 — adaptations : verbatim sauf visibilité (plafond des tailles de layout, re-vérification 2026-12-06).
// Extrait de Securite.cs:405 le 2026-12-08 — adaptations : verbatim sauf visibilité (re-vérification 2026-12-06).
// Extrait de Securite.cs:417 le 2026-12-08 — adaptations : verbatim sauf visibilité (plafond de collage plain, re-vérification 2026-12-06).
// Extrait de Securite.cs:461 le 2026-12-08 — adaptations : verbatim sauf visibilité.
// Extrait de Securite.cs:480 le 2026-12-08 — adaptations : verbatim sauf visibilité.
// Extrait de Securite.cs:249 le 2026-12-08 — adaptations : verbatim sauf visibilité (parité TextSearch, équipe 3).
// Extrait de Securite.cs:261 le 2026-12-08 — adaptations : verbatim sauf visibilité (parité TextSearch, équipe 3).
// Extrait de Securite.cs:272 le 2026-12-08 — adaptations : verbatim sauf visibilité (parité TextSearch, équipe 3).
// Extrait de Securite.cs:291 le 2026-12-08 — adaptations : verbatim sauf visibilité (sonde DIB sans OverflowException, équipe 3).
// Extrait de Securite.cs:326 le 2026-12-08 — adaptations : verbatim sauf visibilité (écart popup DIP, équipe 3).
// Extrait de Securite.cs:335 le 2026-12-08 — adaptations : verbatim sauf visibilité (attendu popup DPI, équipe 3).
// Extrait de Securite.cs:344 le 2026-12-08 — adaptations : verbatim sauf visibilité (convergence popup DPI-01).
// Extrait de Securite.cs:355 le 2026-12-08 — adaptations : verbatim sauf visibilité (correction popup bornée DPI-01).
// Extrait de HelpersInternes.cs:4816 le 2026-12-08 — adaptations : verbatim sauf visibilité (marqueur d'accès canonique, AK-01).
// Extrait de HelpersInternes.cs:4848 le 2026-12-08 — adaptations : verbatim sauf visibilité (retrait canonique premier marqueur, AK-01).
// Extrait de HelpersInternes.cs:4835 le 2026-12-08 — adaptations : verbatim sauf visibilité (touche mnemonique canonique, AK-01).

#nullable enable

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;

namespace StressConsole.Extractions;

public static class StringTableExtrait
{
    public static readonly Dictionary<string, string> Fr = new()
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
    };
    public static readonly Dictionary<string, string> En = new()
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
    };
    public static readonly Dictionary<string, string> De = new()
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
    };
    public static readonly Dictionary<string, string> Es = new()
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
    };
    public static IReadOnlyDictionary<string, string> Table(string tableKey)
    {
        return tableKey switch
        {
            "fr" => Fr,
            "de" => De,
            "es" => Es,
            _ => En,
        };
    }
    public static string Resolve(string tableKey, string cle, string repliAnglais)
    {
        return Table(tableKey).TryGetValue(cle, out string? valeur) ? valeur : repliAnglais;
    }
    public static string Get(string cle, string repliAnglais, string? uiLanguage, string? inheritedTag)
    {
        return Resolve(LangueExtrait.ResolveTableKey(uiLanguage, inheritedTag), cle, repliAnglais);
    }
}

public static class BornesExtrait
{
    public const int MaxPastillesAffichees = 512;
    public const int MaxToastsParPile = 10;
    public const int MaxLongueurChemin = 512;
    public const int MaxSegmentsChemin = 32;
    public const int MaxLongueurFormat = 256;
    public const int SeuilPurgeCacheChemin = 1024;
    public static double TaillePastille(double valeur)
    {
        return double.IsFinite(valeur) ? Math.Clamp(valeur, 8.0, 256.0) : 24.0;
    }
    public static double EspacementPastille(double valeur)
    {
        return double.IsFinite(valeur) ? Math.Clamp(valeur, 0.0, 64.0) : 2.0;
    }
    public static bool CheminValide(string? chemin)
    {
        if (string.IsNullOrEmpty(chemin)) return true;
        if (chemin.Length > MaxLongueurChemin) return false;
        int segments = 1;
        foreach (char c in chemin)
        {
            if (c == '.') segments++;
        }
        return segments <= MaxSegmentsChemin;
    }
    public static string NormaliserChiffresNatifs(string? texte, CultureInfo culture)
    {
        if (string.IsNullOrEmpty(texte)) return texte ?? string.Empty;
        string[] natifs = culture.NumberFormat.NativeDigits;
        bool aNatif = false;
        foreach (char c in texte)
        {
            if ((c >= '\u0660' && c <= '\u0669') || (c >= '\u06F0' && c <= '\u06F9')
                || c is '\u066B' or '\u066C' or '\u061C' or '\u200E' or '\u200F' or '\u2212')
            {
                aNatif = true;
                break;
            }
            for (int d = 0; d < natifs.Length; d++)
            {
                if (natifs[d].Length == 1 && c == natifs[d][0] && c != (char)('0' + d))
                {
                    aNatif = true;
                    break;
                }
            }
            if (aNatif) break;
        }
        if (!aNatif) return texte;
        string separateurDecimal = culture.NumberFormat.NumberDecimalSeparator;
        char decimalCible = separateurDecimal.Length == 1 && separateurDecimal[0] != '\u066B'
            ? separateurDecimal[0]
            : '.';
        var resultat = new System.Text.StringBuilder(texte.Length);
        foreach (char c in texte)
        {
            if (c >= '\u0660' && c <= '\u0669') resultat.Append((char)('0' + (c - '\u0660')));
            else if (c >= '\u06F0' && c <= '\u06F9') resultat.Append((char)('0' + (c - '\u06F0')));
            else if (c == '\u066B') resultat.Append(decimalCible);
            else if (c == '\u2212') resultat.Append('-');
            else if (c is '\u066C' or '\u061C' or '\u200E' or '\u200F') { /* retiré */ }
            else
            {
                char remplace = c;
                for (int d = 0; d < natifs.Length; d++)
                {
                    if (natifs[d].Length == 1 && c == natifs[d][0])
                    {
                        remplace = (char)('0' + d);
                        break;
                    }
                }
                resultat.Append(remplace);
            }
        }
        string normalise = resultat.ToString();
        // Minus final (collage en ordre visuel RTL) : ramené
        // en tête si aucun signe ne précède déjà le nombre.
        string rogne = normalise.Trim();
        if (rogne.Length > 1 && rogne[^1] == '-'
            && (char.IsDigit(rogne[0]) || rogne[0] == decimalCible || rogne[0] == '.'))
            normalise = "-" + rogne[..^1];
        return normalise;
    }
    public static string? FormatBorne(string? format, string defaut)
    {
        return format != null && format.Length > MaxLongueurFormat ? defaut : format;
    }
    public static bool EstCheminReseau(string? chemin)
    {
        if (string.IsNullOrWhiteSpace(chemin)) return false;
        string c = chemin.TrimStart();
        // Séparateurs mixtes compris (audit v59) : Windows
        // normalise « / » en « \ », un préfixe de deux
        // séparateurs quelconques (« \/serveur », « /\serveur »)
        // est un UNC — ne tester que « \\ » et « // » le
        // laissait passer.
        return c.Length >= 2
            && (c[0] == '\\' || c[0] == '/')
            && (c[1] == '\\' || c[1] == '/');
    }
    public static int NombreAExpulser(int compte, int plafond)
    {
        if (plafond < 0) return 0;
        return Math.Max(0, compte - plafond);
    }
    public static double MargeFinie(double valeur)
    {
        return double.IsFinite(valeur) ? Math.Clamp(valeur, -1000000.0, 1000000.0) : 0.0;
    }
    public const double TailleLayoutMax = 100000.0;
    public static double TailleLayout(double valeur, double defaut)
    {
        return double.IsFinite(valeur) ? Math.Clamp(valeur, 0.0, TailleLayoutMax) : defaut;
    }
    public const int MaxCaracteresCollage = 10_000_000;
    public static bool EgalSur(object? a, object? b)
    {
        try
        {
            return Equals(a, b);
        }
        catch
        {
            return false;
        }
    }
    public static void PurgerSiPlein<TKey, TValue>(
        ConcurrentDictionary<TKey, TValue> cache, int seuil)
        where TKey : notnull
    {
        if (cache.Count >= seuil) cache.Clear();
    }
    public static bool EgauxCulture(string? a, string? b, CultureInfo culture)
    {
        if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase)) return true;
        if (a == null || b == null) return false;
        return culture.CompareInfo.Compare(a, b, CompareOptions.IgnoreCase) == 0;
    }
    public static bool ContientCulture(string texte, string filtre, CultureInfo culture)
    {
        if (filtre.Length == 0) return true;
        if (texte.IndexOf(filtre, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return culture.CompareInfo.IndexOf(texte, filtre, CompareOptions.IgnoreCase) >= 0;
    }
    public static bool CommenceParCulture(string texte, string prefixe, CultureInfo culture)
    {
        if (prefixe.Length == 0) return true;
        if (texte.StartsWith(prefixe, StringComparison.OrdinalIgnoreCase)) return true;
        return culture.CompareInfo.IsPrefix(texte, prefixe, CompareOptions.IgnoreCase);
    }
    public static long DimensionsDibPx(byte[] octets)
    {
        if (octets.Length < 12) return -1;
        long tailleEntete = (long)octets[0] | ((long)octets[1] << 8)
            | ((long)octets[2] << 16) | ((long)octets[3] << 24);
        long largeur, hauteur;
        if (tailleEntete >= 40)
        {
            largeur = (int)((long)octets[4] | ((long)octets[5] << 8)
                | ((long)octets[6] << 16) | ((long)octets[7] << 24));
            hauteur = (int)((long)octets[8] | ((long)octets[9] << 8)
                | ((long)octets[10] << 16) | ((long)octets[11] << 24));
            if (hauteur < 0) hauteur = -hauteur;
        }
        else if (tailleEntete == 12)
        {
            largeur = octets[4] | (octets[5] << 8);
            hauteur = octets[6] | (octets[7] << 8);
        }
        else return -1;
        return largeur > 0 && hauteur > 0 ? largeur * hauteur : -1;
    }
    public static double EcartDip(double ecartPx, double echelle)
        => ecartPx / (double.IsFinite(echelle) && echelle > 0 ? echelle : 1.0);
    public static double AttenduPopupPx(double positionPx, double ecartDip, double echelle)
        => positionPx + ecartDip * (double.IsFinite(echelle) && echelle > 0 ? echelle : 1.0);
    public static bool ConvergencePopup(double erreurX, double erreurY)
        => double.IsFinite(erreurX) && double.IsFinite(erreurY)
           && Math.Abs(erreurX) < 0.5 && Math.Abs(erreurY) < 0.5;
    public static double CorrectionPopupDip(double erreurPx, double echelle)
    {
        if (!double.IsFinite(erreurPx)) return 0;
        double e = double.IsFinite(echelle) && echelle > 0 ? echelle : 1.0;
        double correction = erreurPx / e;
        if (!double.IsFinite(correction)) return 0;
        return Math.Clamp(correction, -100000.0, 100000.0);
    }
    public static int TrouverMarqueurAcces(string texte)
    {
        int debut = 0;
        while (debut < texte.Length)
        {
            int index = texte.IndexOf('_', debut);
            if (index == -1) return -1;
            if (index + 1 < texte.Length && texte[index + 1] != '_') return index;
            debut = index + 2;
        }
        return -1;
    }
    public static string RetirerMarqueursAcces(string texte)
    {
        int index = TrouverMarqueurAcces(texte);
        if (index >= 0 && index < texte.Length - 1)
            texte = texte.Remove(index, 1);
        return texte.Replace("__", "_");
    }
    public static string? CleMnemoniqueAcces(string? texte)
    {
        if (string.IsNullOrEmpty(texte)) return null;
        int index = TrouverMarqueurAcces(texte);
        if (index < 0 || index + 1 >= texte.Length) return null;
        return char.ToUpperInvariant(texte[index + 1]).ToString();
    }
}
