// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de RichTextBoxCustom.cs:1521 le 2026-12-02 — adaptations : verbatim sauf visibilité (séparateurs v57 W11 : espace, tabulation, retours, U+00A0, U+202F).
// Extrait de RichTextBoxCustom.cs:1243 le 2026-12-02 — adaptations : verbatim sauf visibilité (comparaison à retours près de la pose externe identique, v57 W10).

#nullable enable

using System;

namespace StressConsole.Extractions;

public static class MarkdownExtrait
{
    public static int CompterMots(string texte)
    {
        int mots = 0;
        bool dansMot = false;
        foreach (char ch in texte)
        {
            bool separateur = ch is ' ' or '\t' or '\r' or '\n' or '\u00A0' or '\u202F';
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
    public static string NormaliserRetoursLigne(string texte)
        => texte.Replace("\r\n", "\n").Replace("\r", "\n");
}
