// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de Common.cs:945 le 2026-12-02 — adaptations : verbatim sauf visibilité.
// Extrait de Common.cs:952 le 2026-12-02 — adaptations : verbatim sauf visibilité.
// Extrait de Common.cs:964 le 2026-12-02 — adaptations : verbatim sauf visibilité.
// Extrait de Common.cs:976 le 2026-12-02 — adaptations : verbatim sauf visibilité.
// Extrait de Common.cs:986 le 2026-12-02 — adaptations : verbatim sauf visibilité (membre à corps d'expression).
// Extrait de Common.cs:1000 le 2026-12-02 — adaptations : verbatim sauf visibilité (hors des 4 : EffectiveTag — UiLanguage posée gagne, v57 C12).
// Extrait de Common.cs:1021 le 2026-12-02 — adaptations : XmlLanguage -> son IetfLanguageTag (chaîne) : GetLanguage(x) -> x, l'instance héritée retournée telle quelle -> inheritedTag tel quel. La logique v57 (switch statement ; hors des 4, l'étiquette effective gagne — UiLanguage posée d'abord, C12 — avec repli héritée si l'étiquette est illisible) est dans le corps verbatim.

#nullable enable

using System;

namespace StressConsole.Extractions;

public static class LangueExtrait
{
    public const string FallbackTag = "en-US";
    public static string EffectiveTag(string? uiLanguage, string? inheritedTag)
    {
        string etiquette = (uiLanguage ?? "").Trim();
        if (etiquette.Length == 0) etiquette = (inheritedTag ?? "").Trim();
        if (etiquette.Length == 0) etiquette = FallbackTag;
        return etiquette;
    }
    public static string PrimarySubtag(string? tag)
    {
        string t = (tag ?? "").Trim().Replace('_', '-').ToLowerInvariant();
        int tiret = t.IndexOf('-');
        return tiret >= 0 ? t.Substring(0, tiret) : t;
    }
    public static string TableKey(string? tag)
    {
        string code = PrimarySubtag(tag);
        return code is "fr" or "de" or "es" ? code : "en";
    }
    public static string ResolveTableKey(string? uiLanguage, string? inheritedTag)
        => TableKey(EffectiveTag(uiLanguage, inheritedTag));
    public static string SpellCheckTag(string? uiLanguage, string? inheritedTag)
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
    public static string SpellCheckLanguageTag(string? uiLanguage, string? inheritedTag)
    {
        switch (PrimarySubtag(EffectiveTag(uiLanguage, inheritedTag)))
        {
            case "fr": return "fr-FR";
            case "de": return "de-DE";
            case "es": return "es-ES";
            case "en": return "en-US";
        }
        // Hors des 4 : l'étiquette effective gagne (UiLanguage
        // posée, sinon héritée — EffectiveTag). Sans UiLanguage,
        // l'héritée telle quelle, sans rien reconstruire.
        if (string.IsNullOrWhiteSpace(uiLanguage))
            return inheritedTag ?? FallbackTag;
        try
        {
            return EffectiveTag(uiLanguage, inheritedTag);
        }
        catch (ArgumentException)
        {
            // Étiquette illisible : on retombe sur l'héritée,
            // jamais de plantage (même garde que le site
            // d'appel RichTextBoxCustom, v57 lot D).
            return inheritedTag ?? FallbackTag;
        }
    }
}
