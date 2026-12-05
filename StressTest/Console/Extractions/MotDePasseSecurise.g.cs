// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de Securite.cs:214 le 2026-12-05 — adaptations : verbatim sauf visibilité (plafond SecureString 65536, SEC-20).
// Extrait de Securite.cs:220 le 2026-12-05 — adaptations : verbatim sauf visibilité (null = vide).
// Extrait de Securite.cs:240 le 2026-12-05 — adaptations : verbatim sauf visibilité (comparaison BSTR, tampons effacés).
// Extrait de Securite.cs:268 le 2026-12-05 — adaptations : verbatim sauf visibilité (copie défensive).
// Extrait de Securite.cs:289 le 2026-12-05 — adaptations : verbatim sauf visibilité (préfixe borné).

#nullable enable

using System;
using System.Runtime.InteropServices;
using System.Security;

namespace StressConsole.Extractions;

// SecurePasswordHelper de Common.cs (v59, lot 3).
public static class MotDePasseSecuriseExtrait
{
    public const int LongueurMaxSecureString = 65536;
    public static SecureString CreerSecureString(string? valeur)
    {
        SecureString securise = new();
        if (valeur != null)
        {
            int limite = Math.Min(valeur.Length, LongueurMaxSecureString);
            for (int i = 0; i < limite; i++) securise.AppendChar(valeur[i]);
        }
        return securise;
    }
    public static bool SecureStringsEgaux(SecureString a, SecureString b)
    {
        if (a.Length != b.Length) return false;
        if (a.Length == 0) return true;
        IntPtr tamponA = Marshal.SecureStringToBSTR(a);
        try
        {
            IntPtr tamponB = Marshal.SecureStringToBSTR(b);
            try
            {
                int difference = 0;
                for (int i = 0; i < a.Length; i++)
                    difference |= Marshal.ReadInt16(tamponA, i * 2) ^ Marshal.ReadInt16(tamponB, i * 2);
                return difference == 0;
            }
            finally
            {
                Marshal.ZeroFreeBSTR(tamponB);
            }
        }
        finally
        {
            Marshal.ZeroFreeBSTR(tamponA);
        }
    }
    public static SecureString CopierSecureString(SecureString source)
    {
        SecureString copie = new();
        if (source.Length == 0) return copie;
        IntPtr tampon = Marshal.SecureStringToBSTR(source);
        try
        {
            for (int i = 0; i < source.Length; i++)
                copie.AppendChar((char)Marshal.ReadInt16(tampon, i * 2));
            return copie;
        }
        finally
        {
            Marshal.ZeroFreeBSTR(tampon);
        }
    }
    public static string ExtrairePrefixe(SecureString source, int maxCaracteres)
    {
        int nombre = Math.Min(source.Length, Math.Max(0, maxCaracteres));
        if (nombre == 0) return string.Empty;
        IntPtr tampon = Marshal.SecureStringToBSTR(source);
        try
        {
            return Marshal.PtrToStringUni(tampon, nombre) ?? string.Empty;
        }
        finally
        {
            Marshal.ZeroFreeBSTR(tampon);
        }
    }
}
