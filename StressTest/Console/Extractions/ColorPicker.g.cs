// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de ColorPickerCustom.cs:1926 le 2026-12-08 — adaptations : Media.Color -> uint ARGB (0xAARRGGBB) : Colors.Black -> 0xFF000000, Color.FromArgb(a,r,g,b) -> la valeur uint parsée telle quelle (les décalages de l'original recomposent exactement valeur). Le reste (borne d'entrée par span v59 lot 5B : forme trimée > 9 rejetée sans copie, Trim, #, expansions 3/4 chiffres, préfixe FF des 6 chiffres, uint.TryParse HexNumber invariant — v58 W9 : #AARRGGBB accepté, alpha préservé) est inchangé.
// Extrait de ColorPickerCustom.cs:1908 le 2026-12-08 — adaptations : Media.Color -> uint ARGB : .A/.R/.G/.B -> extractions par décalage. Alpha opaque -> #RRGGBB, sinon #AARRGGBB (v58 W9 : aller-retour hex sans perte d'alpha).
// Extrait de ColorPickerCustom.cs:1816 le 2026-12-08 — adaptations : canal RGB sûr (v59, lot 5B) : visibilité public ; corps inchangé (non fini -> 0, fini borné [0, 255] puis tronqué).

#nullable enable

using System;
using System.Globalization;

namespace StressConsole.Extractions;

public static class ColorPickerExtrait
{
    public static bool TryParseHex(string? texte, out uint argb)
    {
        argb = 0xFF000000u;
        if (string.IsNullOrWhiteSpace(texte)) return false;
        // Borne d'entrée (v59, lot 5B) : la forme valide la plus
        // longue fait 9 caractères (« #AARRGGBB ») une fois les
        // espaces retirés. Le contrôle par span rejette une
        // entrée géante sans la recopier (le Trim ci-dessous ne
        // copie alors qu'au plus 9 caractères utiles) ; les
        // espaces autour restent tolérés, sémantique inchangée.
        // Le champ Hex borne déjà la frappe à 9 (MaxLength).
        if (texte.AsSpan().Trim().Length > 9) return false;
        // Chiffres natifs (équipe 3, 2026-12-06) : un code
        // tapé en chiffres arabo-indiens/persans était rejeté
        // par l'analyse hexadécimale invariante.
        string hex = BornesExtrait.NormaliserChiffresNatifs(
            texte.Trim(), CultureInfo.CurrentCulture);
        if (hex.StartsWith("#", StringComparison.Ordinal))
            hex = hex[1..];
        if (hex.Length == 3)
        {
            hex = new string(new[]
            {
                hex[0], hex[0], hex[1], hex[1], hex[2], hex[2]
            });
        }
        else if (hex.Length == 4)
        {
            hex = new string(new[]
            {
                hex[0], hex[0], hex[1], hex[1], hex[2], hex[2], hex[3], hex[3]
            });
        }
        if (hex.Length == 6) hex = "FF" + hex;
        if (hex.Length != 8) return false;
        // uint, pas int : un alpha >= 0x80 dépasse int.MaxValue
        // et int.TryParse refuserait "#80FF0000".
        if (!uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint valeur))
            return false;
        argb = valeur;
        return true;
    }
    public static string ToHex(uint argb)
    {
        return ((argb >> 24) & 0xFF) == 0xFF
            ? string.Create(CultureInfo.InvariantCulture,
                $"#{((argb >> 16) & 0xFF):X2}{((argb >> 8) & 0xFF):X2}{(argb & 0xFF):X2}")
            : string.Create(CultureInfo.InvariantCulture,
                $"#{((argb >> 24) & 0xFF):X2}{((argb >> 16) & 0xFF):X2}{((argb >> 8) & 0xFF):X2}{(argb & 0xFF):X2}");
    }
    public static byte CanalSur(double valeur)
    {
        return double.IsFinite(valeur) ? (byte)Math.Clamp(valeur, 0.0, 255.0) : (byte)0;
    }
}
