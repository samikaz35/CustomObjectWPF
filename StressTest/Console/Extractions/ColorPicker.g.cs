// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de ColorPickerCustom.cs:1327 le 2026-12-02 — adaptations : Media.Color -> uint ARGB (0xAARRGGBB) : Colors.Black -> 0xFF000000, Color.FromArgb(a,r,g,b) -> la valeur uint parsée telle quelle (les décalages de l'original recomposent exactement valeur). Le reste (Trim, #, expansions 3/4 chiffres, préfixe FF des 6 chiffres, uint.TryParse HexNumber invariant — v58 W9 : #AARRGGBB accepté, alpha préservé) est inchangé.
// Extrait de ColorPickerCustom.cs:1309 le 2026-12-02 — adaptations : Media.Color -> uint ARGB : .A/.R/.G/.B -> extractions par décalage. Alpha opaque -> #RRGGBB, sinon #AARRGGBB (v58 W9 : aller-retour hex sans perte d'alpha).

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
        string hex = texte.Trim();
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
}
