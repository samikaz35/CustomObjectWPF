// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de Common.cs:630 le 2026-12-01 — adaptations : verbatim sauf visibilité.
// Extrait de Common.cs:637 le 2026-12-01 — adaptations : verbatim sauf visibilité.
// Extrait de Common.cs:649 le 2026-12-01 — adaptations : verbatim sauf visibilité.
// Extrait de Common.cs:661 le 2026-12-01 — adaptations : verbatim sauf visibilité.
// Extrait de Common.cs:671 le 2026-12-01 — adaptations : verbatim sauf visibilité (membre à corps d'expression).
// Extrait de Common.cs:682 le 2026-12-01 — adaptations : verbatim sauf visibilité.
// Extrait de Common.cs:700 le 2026-12-01 — adaptations : XmlLanguage -> son IetfLanguageTag (chaîne) : GetLanguage(x) -> x, l'instance héritée retournée telle quelle hors des 4 langues -> inheritedTag tel quel. La logique de choix est inchangée.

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
            _ => string.IsNullOrWhiteSpace(inheritedTag) ? FallbackTag : inheritedTag.Trim(),
        };
    }
    public static string SpellCheckLanguageTag(string? uiLanguage, string? inheritedTag)
    {
        return PrimarySubtag(EffectiveTag(uiLanguage, inheritedTag)) switch
        {
            "fr" => "fr-FR",
            "de" => "de-DE",
            "es" => "es-ES",
            "en" => "en-US",
            _ => inheritedTag ?? FallbackTag,
        };
    }
}
