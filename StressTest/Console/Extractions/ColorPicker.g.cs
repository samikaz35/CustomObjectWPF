// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de ColorPickerCustom.cs:1302 le 2026-12-01 — adaptations : Media.Color -> uint ARGB (0xAARRGGBB) : Colors.Black -> 0xFF000000, Color.FromRgb(r,g,b) -> 0xFF000000 | r<<16 | g<<8 | b avec les mêmes décalages que l'original. Le reste (Trim, #, expansion 3 chiffres, TryParse HexNumber invariant) est inchangé.
// Extrait de ColorPickerCustom.cs:1290 le 2026-12-01 — adaptations : Media.Color -> uint ARGB : .R/.G/.B -> extractions par décalage. L'alpha est ignoré, comme l'original (format #RRGGBB).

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
        if (hex.Length != 6) return false;
        if (!int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int valeur))
            return false;
        argb = 0xFF000000u
            | ((uint)((valeur >> 16) & 0xFF) << 16)
            | ((uint)((valeur >> 8) & 0xFF) << 8)
            | (uint)(valeur & 0xFF);
        return true;
    }
    public static string ToHex(uint argb)
    {
        return string.Create(CultureInfo.InvariantCulture,
            $"#{((argb >> 16) & 0xFF):X2}{((argb >> 8) & 0xFF):X2}{(argb & 0xFF):X2}");
    }
}
