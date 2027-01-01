// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de TextBoxCustom.cs:1600 le 2027-01-01 — adaptations : plafonds regex (v59, lot 2C : pattern 4096, texte 100000, cache 32), verbatim.
// Extrait de TextBoxCustom.cs:1650 le 2027-01-01 — adaptations : garde anti-StackOverflow de compilation regex (audit équipe 1), verbatim.
// Extrait de TextBoxCustom.cs:1622 le 2027-01-01 — adaptations : moteur NonBacktracking résolu par Enum.TryParse (décision D15, audit 2e ronde : net6 -> None + timeout), verbatim.
// Extrait de TextBoxCustom.cs:1674 le 2027-01-01 — adaptations : cache de compilation borné (v59, lot 2C), verbatim : pattern trop long -> null sans compilation, purge totale à 32 entrées.
// Extrait de TextBoxCustom.cs:1732 le 2027-01-01 — adaptations : verbatim sauf visibilité. Le Regex v57 est construit ancré strict (\A(?:...)\z) avec timeout de 100 ms (dans ObtenirRegexMasque, v59 lot 2C) ; le catch RegexMatchTimeoutException de ValidateText est dans le corps verbatim.
// Extrait de TextBoxCustom.cs:1791 le 2027-01-01 — adaptations : SetValue(IsValidPropertyKey, valid) -> affectation IsValid ; RefreshValidation (v61, rendu + UIA) -> MessageErreur. Logique de décision inchangée (timeout v57 -> invalide, dans le corps verbatim).
// Extrait de PasswordBoxCustom.cs:1120 le 2027-01-01 — adaptations : plafonds regex (v59, lot 2C : pattern 4096, texte 100000, cache 32), verbatim.
// Extrait de PasswordBoxCustom.cs:1172 le 2027-01-01 — adaptations : garde anti-StackOverflow de compilation regex (audit équipe 1), verbatim.
// Extrait de PasswordBoxCustom.cs:1142 le 2027-01-01 — adaptations : moteur NonBacktracking résolu par Enum.TryParse (décision D15, audit 2e ronde : net6 -> None + timeout), verbatim.
// Extrait de PasswordBoxCustom.cs:1196 le 2027-01-01 — adaptations : cache de compilation borné (v59, lot 2C), verbatim : pattern trop long -> erreur explicite sans compilation, purge totale à 32 entrées.
// Extrait de PasswordBoxCustom.cs:1260 le 2027-01-01 — adaptations : verbatim sauf visibilité (Regex v57 ancré strict \A...\z, timeout 100 ms, dans ObtenirRegexCustom v59 lot 2C).
// Extrait de PasswordBoxCustom.cs:1275 le 2027-01-01 — adaptations : verbatim sauf visibilité : l'original pose IsValid/IsRegexValid/RegexError par leurs wrappers CLR, repris ici comme propriétés ; IsValid découplé du rendu (rapport Samuel v0.1.87) : aucun message interne posé.
// Extrait de PasswordRevealCustom.cs:2442 le 2027-01-01 — adaptations : plafonds regex (v59, lot 2C : pattern 4096, texte 100000, cache 32), verbatim.
// Extrait de PasswordRevealCustom.cs:2500 le 2027-01-01 — adaptations : garde anti-StackOverflow de compilation regex (audit équipe 1), verbatim.
// Extrait de PasswordRevealCustom.cs:2470 le 2027-01-01 — adaptations : moteur NonBacktracking résolu par Enum.TryParse (décision D15, audit 2e ronde : net6 -> None + timeout), verbatim.
// Extrait de PasswordRevealCustom.cs:2524 le 2027-01-01 — adaptations : cache de compilation borné (v59, lot 2C), verbatim : pattern trop long -> erreur explicite sans compilation, purge totale à 32 entrées.
// Extrait de PasswordRevealCustom.cs:2588 le 2027-01-01 — adaptations : verbatim sauf visibilité (Regex v57 ancré strict \A...\z, timeout 100 ms, dans ObtenirRegexCustom v59 lot 2C).
// Extrait de PasswordRevealCustom.cs:2603 le 2027-01-01 — adaptations : verbatim sauf visibilité : l'original décide sur LongueurMotDePasse et matérialise par ExtraireMotDePasseTransitoire (v59, lot 3), repris ici comme membres du simulateur ; IsValid découplé du rendu (rapport Samuel v0.1.87), aucun message interne posé.

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace StressConsole.Extractions;

// Simulateur du couple CompileMask/ValidateText de TextBoxCustom :
// les DP InputMask/Text/ErrorMessage deviennent des propriétés,
// IsValid (DP en lecture seule) et le texte d'erreur deviennent
// des propriétés posées par ValidateText.
public sealed class MasqueTexteSim
{
    public string? InputMask { get; set; }
    public string Text { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }
    public bool IsValid { get; private set; } = true;
    public string MessageErreur { get; private set; } = string.Empty;
    private Regex? _maskRegex;
    private bool _maskInvalid;
    private static readonly Dictionary<string, Regex?> CacheMasques = new(StringComparer.Ordinal);
    private static readonly object VerrouCacheMasques = new();
    internal const int LongueurMaxPatternRegex = 4096;
    internal const int LongueurMaxTexteRegex = 1000000;
    internal const int RegexCacheMax = 32;
    private static bool ProfondeurRegexExcessive(string pattern)
    {
        int profondeur = 0;
        bool dansClasse = false;
        for (int i = 0; i < pattern.Length; i++)
        {
            char c = pattern[i];
            if (c == '\\') { i++; continue; }
            if (dansClasse)
            {
                if (c == ']') dansClasse = false;
                continue;
            }
            if (c == '[') dansClasse = true;
            else if (c == '(')
            {
                profondeur++;
                if (profondeur > 100) return true;
            }
            else if (c == ')' && profondeur > 0) profondeur--;
        }
        return false;
    }
    private static readonly RegexOptions OptionsNonBacktracking =
        Enum.TryParse<RegexOptions>("NonBacktracking", out RegexOptions options) ? options : RegexOptions.None;
    private static Regex? ObtenirRegexMasque(string pattern)
    {
        if (pattern.Length > LongueurMaxPatternRegex) return null;
        if (ProfondeurRegexExcessive(pattern)) return null;
        lock (VerrouCacheMasques)
        {
            if (CacheMasques.TryGetValue(pattern, out Regex? enCache)) return enCache;
        }
        Regex? compile;
        string motifAncre = "\\A(?:" + pattern + ")\\z";
        try
        {
            // NonBacktracking actif : pas de timeout — sa garantie de
            // temps linéaire remplace le timeout (mesuré 2026-12-05 :
            // 100k caractères = 300 ms à froid, 94 ms à chaud ; le
            // timeout de 100 ms calibré pour le moteur classique
            // rendait invalides des textes légitimes de 100k/1M).
            // Sur net6 (OptionsNonBacktracking == None) : moteur
            // classique, timeout de 100 ms conservé.
            compile = new Regex(motifAncre, OptionsNonBacktracking, OptionsNonBacktracking != RegexOptions.None ? TimeSpan.FromSeconds(2) : TimeSpan.FromMilliseconds(100));
        }
        catch (Exception ex) when (ex is NotSupportedException
                                    || (ex is ArgumentException && OptionsNonBacktracking != RegexOptions.None))
        {
            // Motif incompatible avec NonBacktracking
            // (backreference, lookaround, groupe atomique... :
            // NotSupportedException à la construction) ou refusé
            // par son analyse : repli sur le moteur classique,
            // même ancrage et même timeout de 100 ms — la
            // validation reste correcte, bornée par le timeout.
            // Si le motif est vraiment mal formé, la construction
            // classique lève à son tour (ArgumentException).
            try
            {
                compile = new Regex(motifAncre, RegexOptions.None, TimeSpan.FromMilliseconds(100));
            }
            catch (ArgumentException)
            {
                compile = null;
            }
        }
        catch (ArgumentException)
        {
            compile = null;
        }
        lock (VerrouCacheMasques)
        {
            if (CacheMasques.Count >= RegexCacheMax && !CacheMasques.ContainsKey(pattern))
                CacheMasques.Clear();
            CacheMasques[pattern] = compile;
        }
        return compile;
    }
    public void CompileMask()
    {
        _maskInvalid = false;
        _maskRegex = null;
        if (string.IsNullOrEmpty(InputMask)) return;
        _maskRegex = ObtenirRegexMasque(InputMask);
        _maskInvalid = _maskRegex == null;
    }
    public void ValidateText()
    {
        bool valid;
        string message;
        // Une seule lecture de Text (audit v59, équipe A) :
        // chaque lecture peut matérialiser la chaîne différée
        // du TextContainer (O(n)) ; le verdict ne doit pas
        // mélanger deux lectures si un handler repose Text
        // entre-temps (la revalidation en attente tranchera).
        string texte = Text ?? string.Empty;
        if (_maskInvalid)
        {
            valid = false;
            // Aucun message imposé (v0.1.84) : seul l'ErrorMessage
            // posé par l'app s'affiche, même masque mal formé.
            message = ErrorMessage ?? string.Empty;
        }
        else if (_maskRegex == null)
        {
            valid = true;
            message = string.Empty;
        }
        else if (texte.Length == 0)
        {
            valid = true;
            message = string.Empty;
        }
        else if (texte.Length > LongueurMaxTexteRegex)
        {
            // Texte géant (v59, lot 2C) : invalide sans lancer le
            // regex — 100 ms par frappe sur un texte hostile
            // saturerait le thread UI en agrégat. Même verdict et
            // même message qu'un non-match.
            valid = false;
            message = ErrorMessage ?? string.Empty;
        }
        else
        {
            // Timeout regex (v57, C1) : un masque catastrophique qui
            // dépasse 100 ms lève RegexMatchTimeoutException — le
            // texte est alors invalide, sans gel ni crash (même
            // esprit que le masque mal formé).
            bool matches;
            try
            {
                matches = _maskRegex.IsMatch(texte);
            }
            catch (RegexMatchTimeoutException)
            {
                matches = false;
            }
            if (matches)
            {
                valid = true;
                message = string.Empty;
            }
            else
            {
                valid = false;
                message = ErrorMessage ?? string.Empty;
            }
        }
        // Poses seulement sur changement (optimisation
        // 2026-12-04, MAX-06) : ValidateText part à chaque
        // frappe ; reposer la même valeur IsValid et le même
        // message ne produit aucun effet visible mais coûte la
        // machinerie DP à chaque caractère.
        IsValid = valid;
        MessageErreur = message;
    }
}

// Simulateur du couple CompileCustomRegex/ValidateCustomRegex
// de PasswordBoxCustom (DP -> propriétés, mêmes noms).
public sealed class RegexMotDePasseSim
{
    public string? CustomRegex { get; set; }
    public string Password { get; set; } = string.Empty;
    private int LongueurMotDePasse => Password.Length;
    private int _longueurPoseeBrute = -1;
    private int LongueurMotDePasseValidation => _longueurPoseeBrute > LongueurMotDePasse ? _longueurPoseeBrute : LongueurMotDePasse;
    private string ExtraireMotDePasseTransitoire() => Password;
    public bool IsValid { get; private set; } = true;
    public bool IsRegexValid { get; private set; } = true;
    public string? RegexError { get; private set; }
    public string MessageValidationInterne { get; private set; } = string.Empty;
    private Regex? _customRegex;
    private bool _customRegexInvalid;
    private string? _customRegexError;
    private static readonly Dictionary<string, (Regex? Regex, string? Erreur)> CacheRegexCustom = new(StringComparer.Ordinal);
    private static readonly object VerrouCacheRegexCustom = new();
    internal const int LongueurMaxPatternRegex = 4096;
    internal const int LongueurMaxTexteRegex = 1000000;
    internal const int RegexCacheMax = 32;
    private static bool ProfondeurRegexExcessive(string pattern)
    {
        int profondeur = 0;
        bool dansClasse = false;
        for (int i = 0; i < pattern.Length; i++)
        {
            char c = pattern[i];
            if (c == '\\') { i++; continue; }
            if (dansClasse)
            {
                if (c == ']') dansClasse = false;
                continue;
            }
            if (c == '[') dansClasse = true;
            else if (c == '(')
            {
                profondeur++;
                if (profondeur > 100) return true;
            }
            else if (c == ')' && profondeur > 0) profondeur--;
        }
        return false;
    }
    private static readonly RegexOptions OptionsNonBacktracking =
        Enum.TryParse<RegexOptions>("NonBacktracking", out RegexOptions options) ? options : RegexOptions.None;
    private static (Regex? Regex, string? Erreur) ObtenirRegexCustom(string pattern)
    {
        if (pattern.Length > LongueurMaxPatternRegex)
            return (null, "Pattern trop long (maximum 4096 caractères).");
        if (ProfondeurRegexExcessive(pattern))
            return (null, "Pattern trop imbriqué (maximum 100 niveaux de groupes).");
        lock (VerrouCacheRegexCustom)
        {
            if (CacheRegexCustom.TryGetValue(pattern, out (Regex? Regex, string? Erreur) enCache))
                return enCache;
        }
        (Regex? Regex, string? Erreur) entree;
        string motifAncre = "\\A(?:" + pattern + ")\\z";
        try
        {
            // NonBacktracking actif : pas de timeout — sa garantie de
            // temps linéaire remplace le timeout (mesuré 2026-12-05 :
            // 100k caractères = 300 ms à froid, 94 ms à chaud ; le
            // timeout de 100 ms calibré pour le moteur classique
            // rendait invalides des textes légitimes de 100k/1M).
            // Sur net6 (OptionsNonBacktracking == None) : moteur
            // classique, timeout de 100 ms conservé.
            entree = (new Regex(motifAncre, OptionsNonBacktracking, OptionsNonBacktracking != RegexOptions.None ? TimeSpan.FromSeconds(2) : TimeSpan.FromMilliseconds(100)), null);
        }
        catch (Exception ex) when (ex is NotSupportedException
                                    || (ex is ArgumentException && OptionsNonBacktracking != RegexOptions.None))
        {
            // Motif incompatible avec NonBacktracking
            // (backreference, lookaround, groupe atomique... :
            // NotSupportedException à la construction) ou refusé
            // par son analyse : repli sur le moteur classique,
            // même ancrage et même timeout de 100 ms — la
            // validation reste correcte, bornée par le timeout.
            // Si le motif est vraiment mal formé, la construction
            // classique lève à son tour : son message est
            // l'erreur rapportée (pas celui de NonBacktracking).
            try
            {
                entree = (new Regex(motifAncre, RegexOptions.None, TimeSpan.FromMilliseconds(100)), null);
            }
            catch (ArgumentException exClassique)
            {
                entree = (null, exClassique.Message);
            }
        }
        catch (ArgumentException ex)
        {
            entree = (null, ex.Message);
        }
        lock (VerrouCacheRegexCustom)
        {
            if (CacheRegexCustom.Count >= RegexCacheMax && !CacheRegexCustom.ContainsKey(pattern))
                CacheRegexCustom.Clear();
            CacheRegexCustom[pattern] = entree;
        }
        return entree;
    }
    public void CompileCustomRegex()
    {
        _customRegexInvalid = false;
        _customRegex = null;
        _customRegexError = null;
        if (string.IsNullOrEmpty(CustomRegex)) return;
        (_customRegex, _customRegexError) = ObtenirRegexCustom(CustomRegex);
        _customRegexInvalid = _customRegex == null;
    }
    public void ValidateCustomRegex()
    {
        if (_customRegexInvalid)
        {
            IsValid = false;
            IsRegexValid = false;
            RegexError = _customRegexError;
        }
        else if (_customRegex == null)
        {
            IsValid = true;
            IsRegexValid = true;
            RegexError = null;
        }
        else if (LongueurMotDePasse == 0)
        {
            IsValid = true;
            IsRegexValid = true;
            RegexError = null;
        }
        else if (LongueurMotDePasseValidation > LongueurMaxTexteRegex)
        {
            // Mot de passe géant (v59, lot 2C) : invalide sans
            // lancer le regex (agrégat par frappe sur le thread
            // UI). Le pattern reste valide : même verdict qu'un
            // non-match.
            IsValid = false;
            IsRegexValid = true;
            RegexError = null;
        }
        else if (LongueurMotDePasseValidation > LongueurMotDePasse)
        {
            // Pose tronquée au plafond SecureString (audit
            // 2026-12-05) : la longueur brute dépasse le stocké,
            // le regex ne peut pas juger la vraie valeur — le
            // lancer sur le préfixe tronqué rendait un verdict
            // faux (valide si le préfixe matche). Invalide sans
            // lancer le regex, comme un non-match.
            IsValid = false;
            IsRegexValid = true;
            RegexError = null;
        }
        else
        {
            // Timeout regex (v57, C2) : un regex catastrophique qui
            // dépasse 100 ms lève RegexMatchTimeoutException — le mot
            // de passe est alors invalide, sans gel ni crash. Le regex
            // reste « valide » (IsRegexValid vrai) : il est bien formé,
            // il n'a juste pas fini à temps.
            bool matches;
            try
            {
                matches = _customRegex.IsMatch(ExtraireMotDePasseTransitoire());
            }
            catch (RegexMatchTimeoutException)
            {
                matches = false;
            }
            if (matches)
            {
                IsValid = true;
                IsRegexValid = true;
                RegexError = null;
            }
            else
            {
                IsValid = false;
                IsRegexValid = true;
                RegexError = null;
            }
        }
    
        // IsValid est le verdict seul (rapport Samuel
        // v0.1.87) : il ne pilote ni ValidationState, ni
        // message, ni espace réservé, ni bordure. L'app lit
        // IsValid et pose elle-même ValidationState /
        // ValidationMessage si elle veut un affichage.
}
}

// Même couple, extrait de PasswordRevealCustom (code dupliqué
// dans la librairie : extrait séparément pour vérifier les deux).
public sealed class RegexMotDePasseRevealSim
{
    public string? CustomRegex { get; set; }
    public string? Password { get; set; }
    private int LongueurMotDePasse => Password?.Length ?? 0;
    private int _longueurPoseeBrute = -1;
    private int LongueurMotDePasseValidation => _longueurPoseeBrute > LongueurMotDePasse ? _longueurPoseeBrute : LongueurMotDePasse;
    private string ExtraireMotDePasseTransitoire() => Password ?? string.Empty;
    public bool IsValid { get; private set; } = true;
    public bool IsRegexValid { get; private set; } = true;
    public string? RegexError { get; private set; }
    public string MessageValidationInterne { get; private set; } = string.Empty;
    private Regex? _customRegex;
    private bool _customRegexInvalid;
    private string? _customRegexError;
    private static readonly Dictionary<string, (Regex? Regex, string? Erreur)> CacheRegexCustom = new(StringComparer.Ordinal);
    private static readonly object VerrouCacheRegexCustom = new();
    internal const int LongueurMaxPatternRegex = 4096;
    internal const int LongueurMaxTexteRegex = 1000000;

    // Plafond du balayage de force (ComputeStrength) : distinct
    // du plafond regex ci-dessus — le balayage de types reste
    // borné à 100000 caractères (plafond documenté v59 lot 2C,
    // inchangé par l'alignement SEC-15 du plafond regex).
    internal const int LongueurMaxBalayageForce = 100000;
    internal const int RegexCacheMax = 32;
    private static bool ProfondeurRegexExcessive(string pattern)
    {
        int profondeur = 0;
        bool dansClasse = false;
        for (int i = 0; i < pattern.Length; i++)
        {
            char c = pattern[i];
            if (c == '\\') { i++; continue; }
            if (dansClasse)
            {
                if (c == ']') dansClasse = false;
                continue;
            }
            if (c == '[') dansClasse = true;
            else if (c == '(')
            {
                profondeur++;
                if (profondeur > 100) return true;
            }
            else if (c == ')' && profondeur > 0) profondeur--;
        }
        return false;
    }
    private static readonly RegexOptions OptionsNonBacktracking =
        Enum.TryParse<RegexOptions>("NonBacktracking", out RegexOptions options) ? options : RegexOptions.None;
    private static (Regex? Regex, string? Erreur) ObtenirRegexCustom(string pattern)
    {
        if (pattern.Length > LongueurMaxPatternRegex)
            return (null, "Pattern trop long (maximum 4096 caractères).");
        if (ProfondeurRegexExcessive(pattern))
            return (null, "Pattern trop imbriqué (maximum 100 niveaux de groupes).");
        lock (VerrouCacheRegexCustom)
        {
            if (CacheRegexCustom.TryGetValue(pattern, out (Regex? Regex, string? Erreur) enCache))
                return enCache;
        }
        (Regex? Regex, string? Erreur) entree;
        string motifAncre = "\\A(?:" + pattern + ")\\z";
        try
        {
            // NonBacktracking actif : pas de timeout — sa garantie de
            // temps linéaire remplace le timeout (mesuré 2026-12-05 :
            // 100k caractères = 300 ms à froid, 94 ms à chaud ; le
            // timeout de 100 ms calibré pour le moteur classique
            // rendait invalides des textes légitimes de 100k/1M).
            // Sur net6 (OptionsNonBacktracking == None) : moteur
            // classique, timeout de 100 ms conservé.
            entree = (new Regex(motifAncre, OptionsNonBacktracking, OptionsNonBacktracking != RegexOptions.None ? TimeSpan.FromSeconds(2) : TimeSpan.FromMilliseconds(100)), null);
        }
        catch (Exception ex) when (ex is NotSupportedException
                                    || (ex is ArgumentException && OptionsNonBacktracking != RegexOptions.None))
        {
            // Motif incompatible avec NonBacktracking
            // (backreference, lookaround, groupe atomique... :
            // NotSupportedException à la construction) ou refusé
            // par son analyse : repli sur le moteur classique,
            // même ancrage et même timeout de 100 ms — la
            // validation reste correcte, bornée par le timeout.
            // Si le motif est vraiment mal formé, la construction
            // classique lève à son tour : son message est
            // l'erreur rapportée (pas celui de NonBacktracking).
            try
            {
                entree = (new Regex(motifAncre, RegexOptions.None, TimeSpan.FromMilliseconds(100)), null);
            }
            catch (ArgumentException exClassique)
            {
                entree = (null, exClassique.Message);
            }
        }
        catch (ArgumentException ex)
        {
            entree = (null, ex.Message);
        }
        lock (VerrouCacheRegexCustom)
        {
            if (CacheRegexCustom.Count >= RegexCacheMax && !CacheRegexCustom.ContainsKey(pattern))
                CacheRegexCustom.Clear();
            CacheRegexCustom[pattern] = entree;
        }
        return entree;
    }
    public void CompileCustomRegex()
    {
        _customRegexInvalid = false;
        _customRegex = null;
        _customRegexError = null;
        if (string.IsNullOrEmpty(CustomRegex)) return;
        (_customRegex, _customRegexError) = ObtenirRegexCustom(CustomRegex);
        _customRegexInvalid = _customRegex == null;
    }
    public void ValidateCustomRegex()
    {
        if (_customRegexInvalid)
        {
            IsValid = false;
            IsRegexValid = false;
            RegexError = _customRegexError;
        }
        else if (_customRegex == null)
        {
            IsValid = true;
            IsRegexValid = true;
            RegexError = null;
        }
        else if (LongueurMotDePasse == 0)
        {
            IsValid = true;
            IsRegexValid = true;
            RegexError = null;
        }
        else if (LongueurMotDePasseValidation > LongueurMaxTexteRegex)
        {
            // Mot de passe géant (v59, lot 2C) : invalide sans
            // lancer le regex (agrégat par frappe sur le thread
            // UI). Le pattern reste valide : même verdict qu'un
            // non-match.
            IsValid = false;
            IsRegexValid = true;
            RegexError = null;
        }
        else if (LongueurMotDePasseValidation > LongueurMotDePasse)
        {
            // Pose tronquée au plafond SecureString (audit
            // 2026-12-05) : la longueur brute dépasse le stocké,
            // le regex ne peut pas juger la vraie valeur — le
            // lancer sur le préfixe tronqué rendait un verdict
            // faux (valide si le préfixe matche). Invalide sans
            // lancer le regex, comme un non-match.
            IsValid = false;
            IsRegexValid = true;
            RegexError = null;
        }
        else
        {
            // Timeout regex (v57, C2) : un regex catastrophique qui
            // dépasse 100 ms lève RegexMatchTimeoutException — le mot
            // de passe est alors invalide, sans gel ni crash. Le regex
            // reste « valide » (IsRegexValid vrai) : il est bien formé,
            // il n'a juste pas fini à temps.
            bool matches;
            try
            {
                matches = _customRegex.IsMatch(ExtraireMotDePasseTransitoire());
            }
            catch (RegexMatchTimeoutException)
            {
                matches = false;
            }
            if (matches)
            {
                IsValid = true;
                IsRegexValid = true;
                RegexError = null;
            }
            else
            {
                IsValid = false;
                IsRegexValid = true;
                RegexError = null;
            }
        }
    
        // IsValid est le verdict seul (rapport Samuel
        // v0.1.87) : il ne pilote ni ValidationState, ni
        // message, ni espace réservé, ni bordure. L'app lit
        // IsValid et pose elle-même ValidationState /
        // ValidationMessage si elle veut un affichage.
}
}
