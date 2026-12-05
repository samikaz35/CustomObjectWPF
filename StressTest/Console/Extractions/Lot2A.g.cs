// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de Langues.cs:162 le 2026-12-04 — adaptations : verbatim sauf visibilité (table FR fusionnée v59).
// Extrait de Langues.cs:203 le 2026-12-04 — adaptations : verbatim sauf visibilité (table EN fusionnée v59).
// Extrait de Langues.cs:244 le 2026-12-04 — adaptations : verbatim sauf visibilité (table DE fusionnée v59).
// Extrait de Langues.cs:285 le 2026-12-04 — adaptations : verbatim sauf visibilité (table ES fusionnée v59).
// Extrait de Langues.cs:331 le 2026-12-04 — adaptations : verbatim sauf visibilité.
// Extrait de Langues.cs:349 le 2026-12-04 — adaptations : verbatim sauf visibilité (clé absente -> repli du site d'appel).
// Extrait de Langues.cs:359 le 2026-12-04 — adaptations : verbatim sauf visibilité ; LanguageResolver -> LangueExtrait (même extraction, Langue.g.cs).
// Extrait de Securite.cs:45 le 2026-12-04 — adaptations : verbatim sauf visibilité.
// Extrait de Securite.cs:48 le 2026-12-04 — adaptations : verbatim sauf visibilité.
// Extrait de Securite.cs:51 le 2026-12-04 — adaptations : verbatim sauf visibilité.
// Extrait de Securite.cs:54 le 2026-12-04 — adaptations : verbatim sauf visibilité.
// Extrait de Securite.cs:57 le 2026-12-04 — adaptations : verbatim sauf visibilité.
// Extrait de Securite.cs:60 le 2026-12-04 — adaptations : verbatim sauf visibilité.
// Extrait de Securite.cs:68 le 2026-12-04 — adaptations : verbatim sauf visibilité.
// Extrait de Securite.cs:77 le 2026-12-04 — adaptations : verbatim sauf visibilité.
// Extrait de Securite.cs:90 le 2026-12-04 — adaptations : verbatim sauf visibilité.
// Extrait de Securite.cs:109 le 2026-12-04 — adaptations : verbatim sauf visibilité.
// Extrait de Securite.cs:123 le 2026-12-04 — adaptations : verbatim sauf visibilité.
// Extrait de Securite.cs:137 le 2026-12-04 — adaptations : verbatim sauf visibilité.
// Extrait de Securite.cs:150 le 2026-12-04 — adaptations : verbatim sauf visibilité.
// Extrait de Securite.cs:161 le 2026-12-04 — adaptations : verbatim sauf visibilité.
// Extrait de Securite.cs:180 le 2026-12-04 — adaptations : verbatim sauf visibilité.

#nullable enable

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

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
    public static string? FormatBorne(string? format, string defaut)
    {
        return format != null && format.Length > MaxLongueurFormat ? defaut : format;
    }
    public static bool EstCheminReseau(string? chemin)
    {
        if (string.IsNullOrWhiteSpace(chemin)) return false;
        string c = chemin.TrimStart();
        return c.StartsWith("\\\\", StringComparison.Ordinal)
            || c.StartsWith("//", StringComparison.Ordinal);
    }
    public static int NombreAExpulser(int compte, int plafond)
    {
        if (plafond < 0) return 0;
        return Math.Max(0, compte - plafond);
    }
    public static double MargeFinie(double valeur)
    {
        return double.IsFinite(valeur) ? valeur : 0.0;
    }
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
}
