// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de RichTextBoxCustom.cs:3460 le 2026-12-04 — adaptations : verbatim sauf visibilité (actions de collage, v59 Lot 2E).
// Extrait de RichTextBoxCustom.cs:3477 le 2026-12-04 — adaptations : verbatim sauf visibilité (entrée pure : formats présents + tailles estimées).
// Extrait de RichTextBoxCustom.cs:3521 le 2026-12-04 — adaptations : verbatim sauf visibilité (décision pure : formats retenus + raisons de refus).
// Extrait de RichTextBoxCustom.cs:3573 le 2026-12-04 — adaptations : verbatim sauf visibilité (XAML refusé par défaut, plafonds texte/RTF/image/XAML, repli RTF géant -> texte brut).

#nullable enable

using System;

namespace StressConsole.Extractions;
public enum PasteAction
    {
        /// <summary>Coller l'objet d'origine tel quel (comportement de base).</summary>
        PasteAsIs,

        /// <summary>Coller un objet reconstruit ne contenant que les formats retenus.</summary>
        PasteSanitized,

        /// <summary>Refuser le collage (CancelCommand) : rien de sûr ne reste.</summary>
        Reject
    }
public readonly struct PasteInput
    {
        public PasteInput(
            bool hasUnicodeText, long unicodeTextChars,
            bool hasText, long textChars,
            bool hasRtf, long rtfChars,
            bool hasBitmap, long bitmapPixels,
            bool hasXaml, long xamlChars,
            bool hasXamlPackage, long xamlPackageBytes,
            bool hasOtherFormats)
        {
            HasUnicodeText = hasUnicodeText;
            UnicodeTextChars = unicodeTextChars;
            HasText = hasText;
            TextChars = textChars;
            HasRtf = hasRtf;
            RtfChars = rtfChars;
            HasBitmap = hasBitmap;
            BitmapPixels = bitmapPixels;
            HasXaml = hasXaml;
            XamlChars = xamlChars;
            HasXamlPackage = hasXamlPackage;
            XamlPackageBytes = xamlPackageBytes;
            HasOtherFormats = hasOtherFormats;
        }

        public bool HasUnicodeText { get; }
        public long UnicodeTextChars { get; }
        public bool HasText { get; }
        public long TextChars { get; }
        public bool HasRtf { get; }
        public long RtfChars { get; }
        public bool HasBitmap { get; }
        public long BitmapPixels { get; }
        public bool HasXaml { get; }
        public long XamlChars { get; }
        public bool HasXamlPackage { get; }
        public long XamlPackageBytes { get; }

        /// <summary>Formats présents hors de l'ensemble connu (HTML, FileDrop, formats applicatifs...).</summary>
        public bool HasOtherFormats { get; }
    }
public readonly struct PasteDecision
    {
        public PasteDecision(
            PasteAction action,
            bool keepUnicodeText, bool keepText, bool keepRtf,
            bool keepBitmap, bool keepXaml, bool keepXamlPackage,
            bool xamlRefused, bool textRefusedTooLarge,
            bool rtfRefusedTooLarge, bool bitmapRefused)
        {
            Action = action;
            KeepUnicodeText = keepUnicodeText;
            KeepText = keepText;
            KeepRtf = keepRtf;
            KeepBitmap = keepBitmap;
            KeepXaml = keepXaml;
            KeepXamlPackage = keepXamlPackage;
            XamlRefused = xamlRefused;
            TextRefusedTooLarge = textRefusedTooLarge;
            RtfRefusedTooLarge = rtfRefusedTooLarge;
            BitmapRefused = bitmapRefused;
        }

        public PasteAction Action { get; }
        public bool KeepUnicodeText { get; }
        public bool KeepText { get; }
        public bool KeepRtf { get; }
        public bool KeepBitmap { get; }
        public bool KeepXaml { get; }
        public bool KeepXamlPackage { get; }

        /// <summary>Un format XAML présent n'est pas retenu (interdit ou trop gros).</summary>
        public bool XamlRefused { get; }

        /// <summary>Texte présent mais au-delà du plafond (ou taille inconnue).</summary>
        public bool TextRefusedTooLarge { get; }

        /// <summary>RTF présent mais au-delà du plafond (ou taille inconnue).</summary>
        public bool RtfRefusedTooLarge { get; }

        /// <summary>Image présente mais au-delà du plafond ou de taille inconnue.</summary>
        public bool BitmapRefused { get; }
    }
public static class PastePolicy
    {
        public const int MaxTextChars = 10_000_000;
        public const int MaxRtfChars = 20_000_000;
        public const long MaxImagePixels = 16_000_000;
        public const int MaxXamlChars = 20_000_000;

        public static PasteDecision Decide(PasteInput input, bool allowXamlPaste)
        {
            // Texte : UnicodeText prime sur Text quand les deux
            // sont présents (même contenu, encodage le plus riche).
            bool textPresent = input.HasUnicodeText || input.HasText;
            long textChars = input.HasUnicodeText
                ? input.UnicodeTextChars
                : input.TextChars;
            bool textRefused = textPresent
                && (textChars < 0 || textChars > MaxTextChars);
            bool keepUnicode = input.HasUnicodeText && !textRefused;
            bool keepText = input.HasText && !textRefused;

            bool rtfRefused = input.HasRtf
                && (input.RtfChars < 0 || input.RtfChars > MaxRtfChars);
            bool keepRtf = input.HasRtf && !rtfRefused;

            bool bitmapRefused = input.HasBitmap
                && (input.BitmapPixels < 0 || input.BitmapPixels > MaxImagePixels);
            bool keepBitmap = input.HasBitmap && !bitmapRefused;

            bool keepXaml = allowXamlPaste && input.HasXaml
                && input.XamlChars >= 0 && input.XamlChars <= MaxXamlChars;
            bool keepXamlPackage = allowXamlPaste && input.HasXamlPackage
                && input.XamlPackageBytes >= 0
                && input.XamlPackageBytes <= MaxXamlChars;
            bool xamlRefused = (input.HasXaml && !keepXaml)
                || (input.HasXamlPackage && !keepXamlPackage);

            bool anyKept = keepUnicode || keepText || keepRtf
                || keepBitmap || keepXaml || keepXamlPackage;
            if (!anyKept)
            {
                return new PasteDecision(
                    PasteAction.Reject,
                    false, false, false, false, false, false,
                    xamlRefused, textRefused, rtfRefused, bitmapRefused);
            }

            // Reconstruction dès qu'un format présent est écarté.
            // Sans AllowXamlPaste, un format inconnu force aussi la
            // reconstruction : l'objet d'origine ne passe jamais
            // tel quel avec un format non examiné. Avec
            // AllowXamlPaste et aucun dépassement, l'objet passe
            // tel quel (comportement de base restauré).
            bool dropped = textRefused || rtfRefused || bitmapRefused
                || xamlRefused
                || (input.HasOtherFormats && !allowXamlPaste);
            return new PasteDecision(
                dropped ? PasteAction.PasteSanitized : PasteAction.PasteAsIs,
                keepUnicode, keepText, keepRtf,
                keepBitmap, keepXaml, keepXamlPackage,
                xamlRefused, textRefused, rtfRefused, bitmapRefused);
        }

        /// <summary>
        /// Format à appliquer dans l'objet assaini, dans l'ordre de
        /// préférence du TextEditor de base (XamlPackage, Xaml,
        /// RTF, image, texte Unicode, texte). Les littéraux
        /// miroirent DataFormats (mêmes chaînes) pour garder la
        /// politique sans dépendance WPF.
        /// </summary>
        public static string PreferredFormat(PasteDecision decision)
        {
            if (decision.KeepXamlPackage) return "XamlPackage";
            if (decision.KeepXaml) return "Xaml";
            if (decision.KeepRtf) return "Rich Text Format";
            if (decision.KeepBitmap) return "Bitmap";
            if (decision.KeepUnicodeText) return "UnicodeText";
            return "Text";
        }
    }
