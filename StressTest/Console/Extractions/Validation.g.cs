// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de Common.cs:2746 le 2026-12-11 — adaptations : verbatim (enum pur, aucun type WPF) : Normal/Error/Success.
// Extrait de Common.cs:2762 le 2026-12-11 — adaptations : verbatim (enum pur) : Below/Above.
// Extrait de Common.cs:2849 le 2026-12-11 — adaptations : verbatim sauf visibilité (plafonds affichage 1 000 / UIA 4 000).
// Extrait de Common.cs:2876 le 2026-12-11 — adaptations : verbatim sauf visibilité (borné [1,5]).
// Extrait de Common.cs:2929 le 2026-12-11 — adaptations : verbatim sauf visibilité (état effectif : Error interne gagne, Succès app seulement, null = éteint, espace armé par état ou règle interne affichée).
// Extrait de Common.cs:2966 le 2026-12-11 — adaptations : verbatim sauf visibilité (plafond affichage 1 000 + « … »).
// Extrait de Common.cs:2971 le 2026-12-11 — adaptations : verbatim sauf visibilité (plafond HelpText 4 000 + « … »).
// Extrait de Common.cs:2974 le 2026-12-11 — adaptations : verbatim sauf visibilité (coupe sans casser une paire de substitution).
// Extrait de Common.cs:2988 le 2026-12-11 — adaptations : verbatim sauf visibilité (⚠ Error / ✓ Success / rien).
// Extrait de Common.cs:3007 le 2026-12-11 — adaptations : verbatim sauf visibilité (ligne × lignes, plafond entier, repli 16 px/ligne).

#nullable enable

using System;

namespace StressConsole.Extractions;
public enum ValidationState
{
    /// <summary>Normal.</summary>
    Normal,   // Aucune bordure spéciale, aucun message par défaut (ShowNormalValidationMessage=True pour l'afficher, sans glyphe ; espace réservé si l'état est posé)
    /// <summary>Error.</summary>
    Error,    // Bordure + message d'erreur
    /// <summary>Success.</summary>
    Success   // Bordure + message de succès
}

public enum ValidationMessagePosition
{
    /// <summary>Below.</summary>
    Below,  // Sous le champ (défaut)
    /// <summary>Above.</summary>
    Above   // Au-dessus du champ
}

public static class ValidationExtrait
{
    public const int PlafondMessageAffiche = 1000;
    public const int PlafondMessageUia = 4000;
    public static int BornerLignes(int lignes) => Math.Clamp(lignes, 1, 5);
    public static (ValidationState? Effectif, string? MessageAffiche, string? MessageUia, bool EspaceArme) Calculer(
        ValidationState? etatApp, string? messageApp,
        bool regleInterneActive, bool regleInterneInvalide, string? messageInterne, bool afficherMessageInterne,
        bool afficherMessageNormal = false)
    {
        if (etatApp == null && !regleInterneActive)
            return (null, null, null, false);

        ValidationState effectif =
            (regleInterneInvalide || etatApp == ValidationState.Error) ? ValidationState.Error
            : etatApp == ValidationState.Success ? ValidationState.Success
            : ValidationState.Normal;

        bool espaceArme = etatApp != null || afficherMessageInterne;

        string? messageUia = effectif switch
        {
            ValidationState.Error => !string.IsNullOrEmpty(messageApp) ? messageApp
                : !string.IsNullOrEmpty(messageInterne) ? messageInterne : null,
            ValidationState.Success => string.IsNullOrEmpty(messageApp) ? null : messageApp,
            _ => null
        };

        string? messageAffiche = !espaceArme ? null : effectif switch
        {
            ValidationState.Error => !string.IsNullOrEmpty(messageApp) ? messageApp
                : (afficherMessageInterne && !string.IsNullOrEmpty(messageInterne)) ? messageInterne : null,
            ValidationState.Success => string.IsNullOrEmpty(messageApp) ? null : messageApp,
            ValidationState.Normal => afficherMessageNormal
                && etatApp == ValidationState.Normal
                && !string.IsNullOrEmpty(messageApp) ? messageApp : null,
            _ => null
        };

        return (effectif, messageAffiche, messageUia, espaceArme);
    }
    public static string TexteAfficheValidation(string texte)
        => BornerTexte(texte, PlafondMessageAffiche);
    public static string TexteUiaValidation(string texte)
        => BornerTexte(texte, PlafondMessageUia);
    public static string BornerTexte(string texte, int plafond)
    {
        if (texte.Length <= plafond) return texte;
        int coupe = char.IsHighSurrogate(texte[plafond - 1]) ? plafond - 1 : plafond;
        return texte.Substring(0, coupe) + "…";
    }
    public static string GlypheValidation(ValidationState effectif, bool icone)
    {
        if (!icone) return string.Empty;
        return effectif switch
        {
            ValidationState.Error => "⚠",
            ValidationState.Success => "✓",
            _ => string.Empty
        };
    }
    public static double HauteurReservePure(double hauteurLigne, int lignes)
    {
        int bornees = BornerLignes(lignes);
        double hauteur = hauteurLigne * bornees;
        if (!double.IsFinite(hauteur) || hauteur <= 0) hauteur = bornees * 16.0;
        return Math.Ceiling(hauteur);
    }
}
