// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de Securite.cs:2216 le 2026-12-07 — adaptations : verbatim sauf visibilité (plafond SecureString 65536, SEC-20).
// Extrait de Securite.cs:2222 le 2026-12-07 — adaptations : verbatim sauf visibilité (null = vide).
// Extrait de Securite.cs:2251 le 2026-12-07 — adaptations : verbatim sauf visibilité (comparaison BSTR, tampons effacés).
// Extrait de Securite.cs:2279 le 2026-12-07 — adaptations : verbatim sauf visibilité (copie défensive).
// Extrait de Securite.cs:2317 le 2026-12-07 — adaptations : verbatim sauf visibilité (préfixe borné).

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
        if (string.IsNullOrEmpty(valeur)) return new SecureString();
        int limite = Math.Min(valeur.Length, LongueurMaxSecureString);
        // Construction en une passe (mandat lents 2026-12-05,
        // SEC-20/SEC-36) : AppendChar en boucle re-chiffre le
        // tampon DPAPI entier à chaque caractère sous Windows
        // (O(n²) : ~2 G opérations pour 65 536 caractères — le
        // coût dominant des poses géantes). Le constructeur
        // (char*, longueur) copie et chiffre en une passe :
        // même SecureString résultant, tronqué pareil.
        unsafe
        {
            fixed (char* caracteres = valeur)
            {
                return new SecureString(caracteres, limite);
            }
        }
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
        // Copie en une passe (mandat lents 2026-12-05) :
        // SecureString.Copy copie le tampon chiffré en O(n),
        // là où la boucle AppendChar re-chiffrait tout à
        // chaque caractère sous Windows (O(n²)). Copy
        // préserve l'état lecture seule : repli boucle si la
        // source est en lecture seule (la copie doit rester
        // modifiable, comme avant).
        if (!source.IsReadOnly()) return source.Copy();
        if (source.Length == 0) return new SecureString();
        IntPtr tampon = Marshal.SecureStringToBSTR(source);
        try
        {
            // Copie RO en une passe (re-vérification
            // 2026-12-06) : le SecurePassword du PasswordBox
            // natif est lecture seule, donc chaque lecture
            // après frappe retombait sur la boucle
            // AppendChar O(n²) — le coût que la passe unique
            // avait retiré des poses. Le constructeur
            // (char*, longueur) copie le BSTR en une passe
            // (source.Length ≤ 65 536 par construction de
            // SecureString) et rend une copie modifiable.
            unsafe
            {
                return new SecureString((char*)tampon, source.Length);
            }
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
