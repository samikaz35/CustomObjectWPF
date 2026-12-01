using StressConsole.Extractions;

namespace StressConsole.Tests;

/// <summary>
/// Common.LanguageResolver : UiLanguage explicite > Language héritée >
/// en-US ; clé de table fr/de/es sinon en ; correcteur : 4 langues
/// canoniques, hors des 4 on garde l'héritée.
/// </summary>
public static class TestsLangue
{
    public static void Test_Langue_TableResolution()
    {
        (string? ui, string? herite, string attendu)[] cas =
        {
            ("fr-FR", null, "fr"), ("fr", "de-DE", "fr"), ("en", "fr-FR", "en"),
            ("de-DE", null, "de"), ("es", null, "es"), ("it-IT", null, "en"),
            ("", "fr-CA", "fr"), (null, null, "en"), ("FR-fr", null, "fr"),
            ("fr_CA", null, "fr"), ("  de  ", null, "de"), ("fra", null, "en"),
            ("", "  ", "en"), ("es-MX", "fr-FR", "es"), ("deu", null, "en"),
        };
        foreach (var (ui, herite, attendu) in cas)
        {
            Cadre.VerifierEgal(attendu, LangueExtrait.ResolveTableKey(ui, herite),
                $"ResolveTableKey(ui={ui ?? "null"}, héritée={herite ?? "null"})");
        }
    }

    public static void Test_Langue_EffectiveTag()
    {
        Cadre.VerifierEgal("fr-CA", LangueExtrait.EffectiveTag(" fr-CA ", "de-DE"), "UiLanguage gagne, espaces rognés");
        Cadre.VerifierEgal("de-DE", LangueExtrait.EffectiveTag("", " de-DE "), "UiLanguage vide : héritée rognée");
        Cadre.VerifierEgal("en-US", LangueExtrait.EffectiveTag(null, null), "Rien : repli en-US");
        Cadre.VerifierEgal("en-US", LangueExtrait.EffectiveTag("  ", ""), "Espaces partout : repli en-US");
        Cadre.VerifierEgal("FR-fr", LangueExtrait.EffectiveTag("FR-fr", null), "Casse préservée dans l'étiquette effective");
    }

    public static void Test_Langue_CorrecteurQuatreLangues()
    {
        Cadre.VerifierEgal("fr-FR", LangueExtrait.SpellCheckTag("fr-CA", null), "fr-CA -> correcteur fr-FR");
        Cadre.VerifierEgal("de-DE", LangueExtrait.SpellCheckTag("de", null), "de -> de-DE");
        Cadre.VerifierEgal("es-ES", LangueExtrait.SpellCheckTag("es-MX", null), "es-MX -> es-ES");
        Cadre.VerifierEgal("en-US", LangueExtrait.SpellCheckTag("en-GB", null), "en-GB -> en-US");
        Cadre.VerifierEgal("it-IT", LangueExtrait.SpellCheckTag(null, "it-IT"),
            "Correcteur italien hérité conservé (documenté)");
        Cadre.VerifierEgal("it-IT", LangueExtrait.SpellCheckTag("it-IT", "it-IT"), "Italien partout -> it-IT");
        // Règle tranchée par Samuel (v55, confirmée v57 C12) :
        // « UiLanguage posée gagne » pour le correcteur, y compris
        // hors des 4 langues des tables. L'attendu est donc it-IT,
        // pas le repli en-US qu'une ancienne version de ce test
        // affirmait (mise à jour documentée, pas un affaiblissement :
        // le test suit la règle décidée).
        Cadre.VerifierEgal("it-IT", LangueExtrait.SpellCheckTag("it-IT", null),
            "Italien explicite sans héritée : UiLanguage posée gagne -> it-IT");
        Cadre.VerifierEgal("it-IT", LangueExtrait.SpellCheckLanguageTag("it-IT", null),
            "SpellCheckLanguage : même règle (it-IT explicite gagne)");
        Cadre.VerifierEgal("en-US", LangueExtrait.SpellCheckLanguageTag(null, null),
            "Rien de posé : repli en-US");
        Cadre.VerifierEgal("it-IT", LangueExtrait.SpellCheckLanguageTag(null, "it-IT"),
            "Sans UiLanguage : héritée telle quelle, sans reconstruction");
        Cadre.VerifierEgal("fr-FR", LangueExtrait.SpellCheckLanguageTag("fr", "de-DE"),
            "SpellCheckLanguage : même règle que SpellCheckTag");
    }

    public static void Test_Langue_CorrecteurUiItalienHeriteFrancais()
    {
        string tag = LangueExtrait.SpellCheckTag("it-IT", "fr-FR");
        string lang = LangueExtrait.SpellCheckLanguageTag("it-IT", "fr-FR");
        Cadre.VerifierEgal("it-IT", tag,
            $"UiLanguage=\"it-IT\" (langue effective italienne), Language héritée=\"fr-FR\" : " +
            $"attendu correcteur it-IT, obtenu SpellCheckTag=[{tag}] SpellCheckLanguage=[{lang}] " +
            "— la branche « hors des 4 » retourne l'héritée en ignorant UiLanguage");
    }

    public static void Test_Langue_PrimarySubtag()
    {
        Cadre.VerifierEgal("fr", LangueExtrait.PrimarySubtag("fr-CA"), "\"fr-CA\" -> fr");
        Cadre.VerifierEgal("fr", LangueExtrait.PrimarySubtag("FR_fr"), "\"FR_fr\" -> fr");
        Cadre.VerifierEgal("", LangueExtrait.PrimarySubtag(""), "\"\" -> \"\"");
        Cadre.VerifierEgal("", LangueExtrait.PrimarySubtag(null), "null -> \"\"");
        Cadre.VerifierEgal("", LangueExtrait.PrimarySubtag("-fr"), "\"-fr\" -> \"\"");
        Cadre.VerifierEgal("fr", LangueExtrait.PrimarySubtag("fr-"), "\"fr-\" -> fr");
        Cadre.VerifierEgal("zh", LangueExtrait.PrimarySubtag("zh-Hans-CN"), "\"zh-Hans-CN\" -> zh");
        Cadre.VerifierEgal("en", LangueExtrait.TableKey("zh-Hans-CN"), "zh -> table en (repli)");
    }
}
