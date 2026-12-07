// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de Securite.cs:480 le 2026-12-07 — adaptations : verbatim (raison publique du refus, événement PasteRefused v59).
// Extrait de RichTextBoxCustom.cs:6324 le 2026-12-07 — adaptations : verbatim sauf visibilité (actions de collage, v59 Lot 2E).
// Extrait de RichTextBoxCustom.cs:6341 le 2026-12-07 — adaptations : verbatim sauf visibilité (entrée pure : formats présents + tailles estimées).
// Extrait de RichTextBoxCustom.cs:6385 le 2026-12-07 — adaptations : verbatim sauf visibilité (décision pure : formats retenus + raisons de refus).
// Extrait de RichTextBoxCustom.cs:6437 le 2026-12-07 — adaptations : verbatim sauf visibilité (XAML refusé par défaut, plafonds texte/RTF/image/XAML, repli RTF géant -> texte brut).

#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;

namespace StressConsole.Extractions;
public enum PasteRefusedReason
{
    /// <summary>
    /// Le texte résultant dépasserait la capacité du champ
    /// (MaxLength, sélection remplacée déduite) : refusé en entier
    /// plutôt que tronqué en silence.
    /// </summary>
    FieldCapacity,

    /// <summary>
    /// Le contenu dépasse un plafond de taille de la librairie
    /// (plafond global de texte, ou plafond du format collé).
    /// </summary>
    GlobalLimit,

    /// <summary>
    /// Le format collé n'est pas accepté (XAML bloqué par
    /// AllowXamlPaste, RTF dangereux ou illisible, contenu
    /// illisible) et aucun format sûr ne reste à insérer.
    /// </summary>
    FormatRefused
}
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

        // XamlPackage décompressé (audit B) : le plafond de
        // 20 000 000 borne le paquet compressé, pas son contenu
        // décompressé (zip bomb OPC). Total décompressé borné à
        // ~96 Mo : une image BMP de 16 000 000 pixels fait
        // ~64 Mo, plus le XAML (20 Mo) et les parties annexes.
        public const long MaxXamlPackageDecompressedBytes = 96_000_000;

        // Taille d'affichage maximale d'une image collée, en DIP
        // (audit B) : le plafond de pixels ne borne pas la taille
        // d'affichage (DPI mensonger d'un DIB, \picwgoal RTF
        // géant) et une image de millions de DIP gèle la mise
        // en page. 4 000 DIP reste très au-delà d'une page.
        public const int MaxImageDip = 4000;

        public static PasteDecision Decide(PasteInput input, bool allowXamlPaste)
        {
            // Texte : chaque format texte est jugé sur sa propre
            // taille (audit B, 2026-12-05). UnicodeText et Text
            // peuvent diverger (objet hostile, conversion OLE
            // partielle) : juger les deux sur la seule taille
            // Unicode retenait un Text géant derrière un Unicode
            // petit, et refusait un Text petit derrière un Unicode
            // géant ou illisible. PreferredFormat garde la
            // priorité Unicode du TextEditor.
            bool keepUnicode = input.HasUnicodeText
                && input.UnicodeTextChars >= 0
                && input.UnicodeTextChars <= MaxTextChars;
            bool keepText = input.HasText
                && input.TextChars >= 0
                && input.TextChars <= MaxTextChars;
            bool textRefused = (input.HasUnicodeText && !keepUnicode)
                || (input.HasText && !keepText);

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
        /// Vrai si déléguer le collage au TextEditor peut
        /// ressusciter un format refusé (audit B, 2026-12-05) :
        /// PasteContentData de WPF, quand le format appliqué
        /// échoue, revient à l'objet SOURCE
        /// (dataObjectToApply = dataObject) et essaie les formats
        /// suivants dans l'ordre XamlPackage, Xaml, RTF,
        /// UnicodeText, Text. Un format présent mais non retenu
        /// situé après le format préféré dans cette chaîne peut
        /// donc passer sans plafond (RTF malformé + texte géant :
        /// le repli colle le texte géant). L'appelant insère
        /// alors lui-même depuis la charge assainie
        /// (Selection.Load), sans jamais passer l'objet source
        /// au TextEditor.
        /// </summary>
        internal static bool RepliRisque(PasteInput input, PasteDecision decision)
        {
            bool texteRefuse = (input.HasUnicodeText && !decision.KeepUnicodeText)
                || (input.HasText && !decision.KeepText);
            bool rtfRefuse = input.HasRtf && !decision.KeepRtf;
            bool xamlRefuse = input.HasXaml && !decision.KeepXaml;
            string prefere = PreferredFormat(decision);
            if (prefere == "XamlPackage") return xamlRefuse || rtfRefuse || texteRefuse;
            if (prefere == "Xaml") return rtfRefuse || texteRefuse;
            if (prefere == "Rich Text Format") return texteRefuse;
            return false;
        }

        /// <summary>
        /// Raison publique d'une décision Reject (événement
        /// PasteRefused, nouveau v59) : le premier format refusé
        /// qui explique le rejet, dans l'ordre texte, RTF, image,
        /// XAML. Une taille connue au-delà du plafond donne
        /// GlobalLimit ; une taille inconnue (-1 : illisible,
        /// dangereux, écarté avant lecture complète) donne
        /// FormatRefused. Sans AllowXamlPaste, le XAML bloqué par
        /// politique donne FormatRefused sans plafond chiffré
        /// (capacity = -1). Fonction pure, testée en console.
        /// </summary>
        public static PasteRefusedReason RaisonRefus(
            PasteInput input, PasteDecision decision, bool allowXamlPaste,
            out long attemptedLength, out long capacity)
        {
            if (decision.TextRefusedTooLarge)
            {
                long texteMax = Math.Max(
                    input.HasUnicodeText ? input.UnicodeTextChars : -1,
                    input.HasText ? input.TextChars : -1);
                attemptedLength = texteMax;
                capacity = MaxTextChars;
                return texteMax > MaxTextChars
                    ? PasteRefusedReason.GlobalLimit
                    : PasteRefusedReason.FormatRefused;
            }
            if (decision.RtfRefusedTooLarge)
            {
                attemptedLength = input.RtfChars;
                capacity = MaxRtfChars;
                return input.RtfChars > MaxRtfChars
                    ? PasteRefusedReason.GlobalLimit
                    : PasteRefusedReason.FormatRefused;
            }
            if (decision.BitmapRefused)
            {
                attemptedLength = input.BitmapPixels;
                capacity = MaxImagePixels;
                return input.BitmapPixels > MaxImagePixels
                    ? PasteRefusedReason.GlobalLimit
                    : PasteRefusedReason.FormatRefused;
            }
            if (decision.XamlRefused)
            {
                long xamlMax = Math.Max(
                    input.HasXaml ? input.XamlChars : -1,
                    input.HasXamlPackage ? input.XamlPackageBytes : -1);
                attemptedLength = xamlMax;
                if (allowXamlPaste && xamlMax > MaxXamlChars)
                {
                    capacity = MaxXamlChars;
                    return PasteRefusedReason.GlobalLimit;
                }
                capacity = allowXamlPaste ? MaxXamlChars : -1;
                return PasteRefusedReason.FormatRefused;
            }
            attemptedLength = -1;
            capacity = -1;
            return PasteRefusedReason.FormatRefused;
        }

        /// <summary>
        /// Vrai si le RTF contient un champ INCLUDEPICTURE
        /// (audit B) : le convertisseur RTF de WPF remplace
        /// alors l'UriSource de l'image par l'URI http du champ
        /// (RtfToXamlReader.GetIncludePictureUri) et le
        /// BitmapImage OnLoad télécharge l'image distante dès
        /// le collage (requête réseau vers le serveur de
        /// l'émetteur, sans clic). Le RTF concerné est refusé,
        /// avec repli sur le texte brut. La recherche se fait
        /// sur le RTF normalisé (échappements \'xx et \uN
        /// décodés, mots de contrôle et accolades retirés) :
        /// le convertisseur concatène les nœuds texte décodés,
        /// un scan du texte brut serait contournable.
        /// </summary>
        internal static bool RtfContientIncludePicture(string rtf)
        {
            string normalise = NormaliserRtfPourRecherche(rtf);
            return normalise.Contains("INCLUDEPICTURE", StringComparison.Ordinal);
        }

        private static string NormaliserRtfPourRecherche(string rtf)
        {
            var sb = new System.Text.StringBuilder(rtf.Length);
            int sautUnicode = 1;
            int i = 0;
            while (i < rtf.Length)
            {
                char c = rtf[i];
                if (c == '{' || c == '}')
                {
                    i++;
                    continue;
                }
                if (c != '\\')
                {
                    sb.Append(c);
                    i++;
                    continue;
                }
                if (i + 1 >= rtf.Length) break;
                char suivant = rtf[i + 1];
                if (suivant == '\'' && i + 3 < rtf.Length
                    && EstHex(rtf[i + 2]) && EstHex(rtf[i + 3]))
                {
                    sb.Append((char)(ValeurHex(rtf[i + 2]) * 16 + ValeurHex(rtf[i + 3])));
                    i += 4;
                    continue;
                }
                if (suivant == '\\' || suivant == '{' || suivant == '}')
                {
                    sb.Append(suivant);
                    i += 2;
                    continue;
                }
                if (!EstLettre(suivant))
                {
                    i += 2;
                    continue;
                }
                int debutMot = i + 1;
                int j = debutMot;
                while (j < rtf.Length && EstLettre(rtf[j])) j++;
                string mot = rtf.Substring(debutMot, j - debutMot);
                int k = j;
                bool negatif = false;
                if (k < rtf.Length && rtf[k] == '-')
                {
                    negatif = true;
                    k++;
                }
                long parametre = 0;
                bool aParametre = false;
                while (k < rtf.Length && rtf[k] >= '0' && rtf[k] <= '9')
                {
                    parametre = parametre * 10 + (rtf[k] - '0');
                    if (parametre > 1_000_000) parametre = 1_000_001;
                    aParametre = true;
                    k++;
                }
                if (k < rtf.Length && rtf[k] == ' ') k++;
                if (mot == "uc" && aParametre)
                {
                    sautUnicode = (int)Math.Min(parametre, 10);
                }
                else if (mot == "u" && aParametre)
                {
                    long code = negatif ? parametre + 65536 : parametre;
                    sb.Append((char)(code & 0xFFFF));
                    int sauts = sautUnicode;
                    while (sauts > 0 && k < rtf.Length)
                    {
                        if (rtf[k] == '\\' && k + 3 < rtf.Length
                            && rtf[k + 1] == '\'' && EstHex(rtf[k + 2]) && EstHex(rtf[k + 3]))
                        {
                            k += 4;
                            sauts--;
                        }
                        else if (rtf[k] != '\\' && rtf[k] != '{' && rtf[k] != '}')
                        {
                            k++;
                            sauts--;
                        }
                        else
                        {
                            break;
                        }
                    }
                }
                i = k;
            }
            return sb.ToString();
        }

        private static bool EstLettre(char c)
            => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');

        private static bool EstHex(char c)
            => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');

        private static int ValeurHex(char c)
            => c <= '9' ? c - '0' : (c <= 'F' ? c - 'A' + 10 : c - 'a' + 10);

        /// <summary>
        /// Vrai si toutes les images \pict du RTF respectent le
        /// plafond de pixels, cumulées (audit B) : le plafond
        /// Bitmap ne couvrait pas les images RTF, décodées par
        /// WIC/GDI+ dès le collage (PNG/JPEG compressés à
        /// dimensions géantes, WMF rendu par GDI+). Les
        /// dimensions sont lues dans les en-têtes (PNG IHDR,
        /// JPEG SOF, WMF placeable, DIB, EMF) avant tout
        /// décodage ; un \pict sans format explicite vaut
        /// métafichier par défaut RTF. Un
        /// en-tête illisible, un WMF non placeable (dimensions
        /// non bornables sans le rendre) ou un cumul au-delà
        /// du plafond refusent le RTF (repli texte). Les
        /// images \shppict, filtrées par le convertisseur de
        /// WPF (picture redondante de Word), ne comptent pas.
        /// </summary>
        internal static bool RtfImagesDansPlafond(string rtf)
        {
            long totalPixels = 0;
            // Pile de groupes : [0] = groupe racine implicite.
            var pile = new System.Collections.Generic.List<GroupeRtf> { new GroupeRtf() };
            int i = 0;
            while (i < rtf.Length)
            {
                char c = rtf[i];
                GroupeRtf courant = pile[pile.Count - 1];
                if (c == '{')
                {
                    pile.Add(new GroupeRtf());
                    i++;
                    continue;
                }
                if (c == '}')
                {
                    if (pile.Count > 1)
                    {
                        if (!EvaluerPict(courant, ref totalPixels)) return false;
                        pile.RemoveAt(pile.Count - 1);
                    }
                    i++;
                    continue;
                }
                if (c == '\\')
                {
                    if (!LireMotControle(rtf, ref i, out string mot, out long parametre, out bool aParametre))
                        continue;
                    if (mot == "shppict") courant.ShpPict = true;
                    else if (mot == "shpinst") courant.ShpInst = true;
                    else if (mot == "pict")
                    {
                        GroupeRtf parent = pile.Count > 1 ? pile[pile.Count - 2] : courant;
                        courant.Pict = true;
                        courant.PictFiltre = parent.ShpPict || parent.ShpInst;
                    }
                    else if (courant.Pict && !courant.PictFiltre)
                    {
                        if (mot == "pngblip") courant.Format = 1;
                        else if (mot == "jpegblip") courant.Format = 2;
                        else if (mot == "wmetafile") courant.Format = 3;
                        else if (mot == "dibitmap" || mot == "wbitmap") courant.Format = 4;
                        else if (mot == "emfblip") courant.Format = 5;
                        else if (mot == "bin" && aParametre)
                        {
                            long restant = parametre;
                            while (restant > 0 && i < rtf.Length)
                            {
                                AjouterOctetImage(courant, (byte)rtf[i]);
                                i++;
                                restant--;
                            }
                        }
                    }
                    continue;
                }
                if (courant.Pict && !courant.PictFiltre && EstHex(c))
                {
                    if (courant.Nibble < 0)
                    {
                        courant.Nibble = ValeurHex(c);
                    }
                    else
                    {
                        AjouterOctetImage(courant, (byte)(courant.Nibble * 16 + ValeurHex(c)));
                        courant.Nibble = -1;
                    }
                }
                i++;
            }
            foreach (GroupeRtf groupe in pile)
            {
                if (!EvaluerPict(groupe, ref totalPixels)) return false;
            }
            return true;
        }

        private sealed class GroupeRtf
        {
            public bool ShpPict;
            public bool ShpInst;
            public bool Pict;
            public bool PictFiltre;
            public int Format; // 0 inconnu, 1 PNG, 2 JPEG, 3 WMF
            public int Nibble = -1;
            public bool Tronque;
            public readonly System.Collections.Generic.List<byte> Octets = new();
        }

        private static void AjouterOctetImage(GroupeRtf groupe, byte octet)
        {
            // Les en-têtes PNG/JPEG/WMF vivent au début ; 4 Mo
            // suffisent largement (un SOF JPEG après segments
            // APP géants reste borné par la taille des segments).
            if (groupe.Octets.Count < 4_000_000) groupe.Octets.Add(octet);
            else groupe.Tronque = true;
        }

        private static bool EvaluerPict(GroupeRtf groupe, ref long totalPixels)
        {
            if (!groupe.Pict || groupe.PictFiltre) return true;
            // Échec fermé (décision D2, 2026-12-05) : un \pict
            // sans format explicite vaut métafichier par défaut
            // RTF et passe par l'en-tête placeable ; aucun
            // format ne contourne le plafond pixels.
            long pixels;
            if (groupe.Format == 1) pixels = PixelsPng(groupe.Octets);
            else if (groupe.Format == 2) pixels = PixelsJpeg(groupe.Octets);
            else if (groupe.Format == 4) pixels = PixelsDib(groupe.Octets);
            else if (groupe.Format == 5) pixels = PixelsEmf(groupe.Octets);
            else pixels = PixelsWmf(groupe.Octets);
            if (pixels < 0) return false;
            totalPixels += pixels;
            return totalPixels <= MaxImagePixels;
        }

        private static long PixelsDib(System.Collections.Generic.List<byte> o)
        {
            // BITMAPINFOHEADER (>= 40 octets) : largeur int32
            // à 4, hauteur int32 à 8 (négative = top-down).
            // BITMAPCOREHEADER (12 octets) : int16 à 4 et 6.
            if (o.Count < 12) return -1;
            long tailleEntete = (long)o[0] | ((long)o[1] << 8) | ((long)o[2] << 16) | ((long)o[3] << 24);
            long largeur, hauteur;
            if (tailleEntete == 12)
            {
                largeur = o[4] | (o[5] << 8);
                hauteur = o[6] | (o[7] << 8);
            }
            else if (tailleEntete >= 40)
            {
                largeur = (int)((long)o[4] | ((long)o[5] << 8) | ((long)o[6] << 16) | ((long)o[7] << 24));
                hauteur = (int)((long)o[8] | ((long)o[9] << 8) | ((long)o[10] << 16) | ((long)o[11] << 24));
                if (largeur < 0) largeur = -largeur;
                if (hauteur < 0) hauteur = -hauteur;
            }
            else return -1;
            if (largeur <= 0 || hauteur <= 0) return -1;
            return largeur * hauteur;
        }

        private static long PixelsEmf(System.Collections.Generic.List<byte> o)
        {
            // En-tête EMF (88 octets) : iType = 1 à 0,
            // rclBounds (unités device) à 8, rclFrame
            // (0,01 mm) à 24. Les pixels de rendu viennent de
            // rclFrame ; repli sur rclBounds si le cadre est
            // dégénéré. En-tête illisible : refus.
            if (o.Count < 40) return -1;
            long type = (long)o[0] | ((long)o[1] << 8) | ((long)o[2] << 16) | ((long)o[3] << 24);
            if (type != 1) return -1;
            long LireI32(int pos) =>
                (int)((long)o[pos] | ((long)o[pos + 1] << 8) | ((long)o[pos + 2] << 16) | ((long)o[pos + 3] << 24));
            double largeurDip = (LireI32(32) - LireI32(24)) / 100.0 * 96.0 / 25.4;
            double hauteurDip = (LireI32(36) - LireI32(28)) / 100.0 * 96.0 / 25.4;
            if (largeurDip <= 0 || hauteurDip <= 0)
            {
                largeurDip = LireI32(16) - LireI32(8) + 1;
                hauteurDip = LireI32(20) - LireI32(12) + 1;
            }
            if (largeurDip <= 0 || hauteurDip <= 0) return -1;
            return (long)Math.Ceiling(largeurDip) * (long)Math.Ceiling(hauteurDip);
        }

        private static long PixelsPng(System.Collections.Generic.List<byte> o)
        {
            if (o.Count < 24) return -1;
            if (o[0] != 0x89 || o[1] != 0x50 || o[2] != 0x4E || o[3] != 0x47
                || o[4] != 0x0D || o[5] != 0x0A || o[6] != 0x1A || o[7] != 0x0A)
                return -1;
            if (o[12] != (byte)'I' || o[13] != (byte)'H' || o[14] != (byte)'D' || o[15] != (byte)'R')
                return -1;
            long largeur = ((long)o[16] << 24) | ((long)o[17] << 16) | ((long)o[18] << 8) | o[19];
            long hauteur = ((long)o[20] << 24) | ((long)o[21] << 16) | ((long)o[22] << 8) | o[23];
            if (largeur <= 0 || hauteur <= 0) return -1;
            return largeur * hauteur;
        }

        private static long PixelsJpeg(System.Collections.Generic.List<byte> o)
        {
            if (o.Count < 4 || o[0] != 0xFF || o[1] != 0xD8) return -1;
            int pos = 2;
            while (pos + 3 < o.Count)
            {
                if (o[pos] != 0xFF) return -1;
                int marqueurPos = pos + 1;
                while (marqueurPos < o.Count && o[marqueurPos] == 0xFF) marqueurPos++;
                if (marqueurPos >= o.Count) return -1;
                byte marqueur = o[marqueurPos];
                if (marqueur == 0xD9 || marqueur == 0xDA) return -1;
                if (marqueur >= 0xD0 && marqueur <= 0xD8)
                {
                    pos = marqueurPos + 1;
                    continue;
                }
                if (marqueurPos + 2 >= o.Count) return -1;
                int longueur = (o[marqueurPos + 1] << 8) | o[marqueurPos + 2];
                if (longueur < 2) return -1;
                bool sof = marqueur == 0xC0 || marqueur == 0xC1 || marqueur == 0xC2
                    || marqueur == 0xC3 || marqueur == 0xC5 || marqueur == 0xC6
                    || marqueur == 0xC7 || marqueur == 0xC9 || marqueur == 0xCA
                    || marqueur == 0xCB || marqueur == 0xCD || marqueur == 0xCE
                    || marqueur == 0xCF;
                if (sof)
                {
                    if (marqueurPos + 7 >= o.Count) return -1;
                    long hauteur = (o[marqueurPos + 4] << 8) | o[marqueurPos + 5];
                    long largeur = (o[marqueurPos + 6] << 8) | o[marqueurPos + 7];
                    if (largeur <= 0 || hauteur <= 0) return -1;
                    return largeur * hauteur;
                }
                pos = marqueurPos + 1 + longueur;
            }
            return -1;
        }

        private static long PixelsWmf(System.Collections.Generic.List<byte> o)
        {
            // En-tête placeable (APM) seulement : ses bornes
            // donnent la taille de rendu GDI+. Sans lui, la
            // taille ne se borne pas sans rendre le métafichier.
            if (o.Count < 22) return -1;
            if (o[0] != 0xD7 || o[1] != 0xCD || o[2] != 0xC6 || o[3] != 0x9A) return -1;
            int gauche = (short)(o[6] | (o[7] << 8));
            int haut = (short)(o[8] | (o[9] << 8));
            int droite = (short)(o[10] | (o[11] << 8));
            int bas = (short)(o[12] | (o[13] << 8));
            int pouce = o[14] | (o[15] << 8);
            if (pouce <= 0) return -1;
            double largeurDip = (droite - gauche) * 96.0 / pouce;
            double hauteurDip = (bas - haut) * 96.0 / pouce;
            if (largeurDip <= 0 || hauteurDip <= 0) return -1;
            return (long)Math.Ceiling(largeurDip) * (long)Math.Ceiling(hauteurDip);
        }

        private static bool LireMotControle(
            string rtf, ref int i, out string mot, out long parametre, out bool aParametre)
        {
            mot = string.Empty;
            parametre = 0;
            aParametre = false;
            if (i + 1 >= rtf.Length)
            {
                i = rtf.Length;
                return false;
            }
            char suivant = rtf[i + 1];
            if (suivant == '\'' )
            {
                i = Math.Min(i + 4, rtf.Length);
                return false;
            }
            if (!EstLettre(suivant))
            {
                i += 2;
                return false;
            }
            int debutMot = i + 1;
            int j = debutMot;
            while (j < rtf.Length && EstLettre(rtf[j])) j++;
            mot = rtf.Substring(debutMot, j - debutMot);
            int k = j;
            bool negatif = false;
            if (k < rtf.Length && rtf[k] == '-')
            {
                negatif = true;
                k++;
            }
            while (k < rtf.Length && rtf[k] >= '0' && rtf[k] <= '9')
            {
                parametre = parametre * 10 + (rtf[k] - '0');
                if (parametre > 1_000_000_000) parametre = 1_000_000_001;
                aParametre = true;
                k++;
            }
            if (negatif) parametre = -parametre;
            if (k < rtf.Length && rtf[k] == ' ') k++;
            i = k;
            return true;
        }

        /// <summary>
        /// Borne la taille d'affichage des images RTF
        /// (audit B) : \picwgoal/\pichgoal (twips) plafonnés à
        /// MaxImageDip (4 000 DIP = 60 000 twips) et
        /// \picscalex/\picscaley à 100. Sans cela, une image
        /// de quelques pixels affichée à des millions de DIP
        /// gèle la mise en page malgré le plafond de pixels.
        /// Les données \bin sont recopiées telles quelles
        /// (un remplacement dans les octets binaires
        /// corromprait l'image).
        /// </summary>
        internal static string ClamperDimensionsRtf(string rtf)
        {
            var sb = new System.Text.StringBuilder(rtf.Length);
            int i = 0;
            while (i < rtf.Length)
            {
                char c = rtf[i];
                if (c != '\\')
                {
                    sb.Append(c);
                    i++;
                    continue;
                }
                int debut = i;
                if (!LireMotControle(rtf, ref i, out string mot, out long parametre, out bool aParametre))
                {
                    sb.Append(rtf, debut, i - debut);
                    continue;
                }
                if (mot == "bin" && aParametre)
                {
                    sb.Append(rtf, debut, i - debut);
                    long restant = parametre;
                    while (restant > 0 && i < rtf.Length)
                    {
                        sb.Append(rtf[i]);
                        i++;
                        restant--;
                    }
                    continue;
                }
                if (aParametre && (mot == "picwgoal" || mot == "pichgoal") && parametre > MaxImageDip * 15)
                {
                    sb.Append('\\').Append(mot).Append(MaxImageDip * 15).Append(' ');
                }
                else if (aParametre && (mot == "picscalex" || mot == "picscaley") && parametre > 100)
                {
                    sb.Append('\\').Append(mot).Append(100).Append(' ');
                }
                else
                {
                    sb.Append(rtf, debut, i - debut);
                }
            }
            return sb.ToString();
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

        /// <summary>
        /// Borne inférieure du texte qu'un RTF insérera
        /// (SEC-40, 2026-12-06) : compte seulement les
        /// caractères qui produisent à coup sûr du texte
        /// document (littéraux hors destinations non-texte,
        /// \'xx, \uN sans leurs caractères de repli,
        /// symboles \~ \_ \\ \{ \}). Les sauts (\par, \line,
        /// \tab...) valent 0 : le texte réel mesuré par
        /// TextRange.Text (qui compte \r\n par fin de
        /// paragraphe) est donc toujours >= la borne. Un
        /// collage dont la borne dépasse MaxTextChars est
        /// refusé AVANT insertion : insérer d'abord un
        /// document de plus de 10M de caractères gelait
        /// l'application des minutes dans le formatage
        /// natif PTS (déclenché par la machinerie du curseur
        /// et les passes de mise en page) avant que la
        /// mesure différée puisse annuler. Sortie anticipée
        /// dès que le plafond est dépassé. Fonction pure,
        /// testée en console.
        /// </summary>
        public static long EstimerTexteRtfBorneInferieure(string rtf, long plafond)
        {
            long compte = 0;
            var pile = new System.Collections.Generic.List<GroupeEstimation>
            {
                new GroupeEstimation()
            };
            int i = 0;
            while (i < rtf.Length)
            {
                char c = rtf[i];
                GroupeEstimation courant = pile[pile.Count - 1];
                if (c == '{')
                {
                    pile.Add(new GroupeEstimation
                    {
                        Ignore = courant.Ignore,
                        Uc = courant.Uc
                    });
                    i++;
                    continue;
                }
                if (c == '}')
                {
                    if (pile.Count > 1) pile.RemoveAt(pile.Count - 1);
                    i++;
                    continue;
                }
                if (c == '\\')
                {
                    if (i + 3 < rtf.Length && rtf[i + 1] == '\''
                        && EstHex(rtf[i + 2]) && EstHex(rtf[i + 3]))
                    {
                        if (!courant.Ignore)
                        {
                            compte++;
                            if (compte > plafond) return compte;
                        }
                        courant.PremierJetonVu = true;
                        i += 4;
                        continue;
                    }
                    if (i + 1 >= rtf.Length) break;
                    char suivant = rtf[i + 1];
                    if (!EstLettre(suivant))
                    {
                        if (!courant.PremierJetonVu && suivant == '*')
                        {
                            // Destination ignorable : le lecteur
                            // RTF de WPF la saute entièrement.
                            courant.Ignore = true;
                        }
                        else if (!courant.Ignore
                            && (suivant == '~' || suivant == '_'
                                || suivant == '\\' || suivant == '{'
                                || suivant == '}'))
                        {
                            compte++;
                            if (compte > plafond) return compte;
                        }
                        courant.PremierJetonVu = true;
                        i += 2;
                        continue;
                    }
                    int debutMot = i + 1;
                    int j = debutMot;
                    while (j < rtf.Length && EstLettre(rtf[j])) j++;
                    string mot = rtf.Substring(debutMot, j - debutMot);
                    int k = j;
                    bool negatif = false;
                    if (k < rtf.Length && rtf[k] == '-')
                    {
                        negatif = true;
                        k++;
                    }
                    long parametre = 0;
                    bool aParametre = false;
                    while (k < rtf.Length && rtf[k] >= '0' && rtf[k] <= '9')
                    {
                        parametre = parametre * 10 + (rtf[k] - '0');
                        if (parametre > 1_000_000_000) parametre = 1_000_000_001;
                        aParametre = true;
                        k++;
                    }
                    if (negatif) parametre = -parametre;
                    if (k < rtf.Length && rtf[k] == ' ') k++;
                    i = k;
                    if (!courant.PremierJetonVu)
                    {
                        courant.PremierJetonVu = true;
                        if (EstDestinationNonTexte(mot)) courant.Ignore = true;
                    }
                    if (mot == "bin" && aParametre)
                    {
                        // Données binaires : peuvent contenir des
                        // accolades, à sauter même en groupe ignoré.
                        long restant = parametre;
                        while (restant > 0 && i < rtf.Length)
                        {
                            i++;
                            restant--;
                        }
                        continue;
                    }
                    if (courant.Ignore) continue;
                    if (mot == "uc" && aParametre)
                    {
                        courant.Uc = (int)Math.Min(Math.Max(parametre, 0), 10);
                    }
                    else if (mot == "u" && aParametre)
                    {
                        compte++;
                        if (compte > plafond) return compte;
                        int sauts = courant.Uc;
                        while (sauts > 0 && i < rtf.Length)
                        {
                            if (rtf[i] == '\\' && i + 3 < rtf.Length
                                && rtf[i + 1] == '\'' && EstHex(rtf[i + 2])
                                && EstHex(rtf[i + 3]))
                            {
                                i += 4;
                                sauts--;
                            }
                            else if (rtf[i] != '\\' && rtf[i] != '{'
                                && rtf[i] != '}')
                            {
                                i++;
                                sauts--;
                            }
                            else
                            {
                                break;
                            }
                        }
                    }
                    continue;
                }
                // Caractère littéral : texte, sauf les retours de
                // ligne de la source RTF (ignorés par le format).
                courant.PremierJetonVu = true;
                if (!courant.Ignore && c != '\r' && c != '\n')
                {
                    compte++;
                    if (compte > plafond) return compte;
                }
                i++;
            }
            return compte;
        }

        private sealed class GroupeEstimation
        {
            public bool Ignore;
            public int Uc = 1;
            public bool PremierJetonVu;
        }

        // Destinations RTF dont le contenu ne produit aucun
        // texte document chez le lecteur RTF de WPF (tables,
        // images, objets, en-têtes, champs d'instruction...).
        // Un groupe dont le premier mot de contrôle est une de
        // ces destinations est sauté en entier par
        // l'estimateur ; sauter une destination qui produirait
        // du texte ne fait que baisser la borne (sûr : la
        // mesure différée tranche les cas restants).
        private static bool EstDestinationNonTexte(string mot) => mot switch
        {
            "fonttbl" or "colortbl" or "stylesheet" or "info"
            or "pict" or "object" or "objdata" or "objclass"
            or "header" or "headerl" or "headerr" or "headerf"
            or "footer" or "footerl" or "footerr" or "footerf"
            or "footnote" or "annotation" or "atnauthor"
            or "themedata" or "colorschememapping" or "latentstyles"
            or "listtable" or "listoverridetable" or "rsidtbl"
            or "generator" or "filetbl" or "revtbl" or "datastore"
            or "xmlnstbl" or "fldinst" or "datafield" or "formfield"
            or "shpinst" or "shptxt" or "shppict" or "nonshppict"
            or "do" or "background" or "mmathPr" or "pgptbl"
            or "protusertbl" or "wgrffmtfilter" or "blipuid"
            or "picprop" or "bkmkstart" or "bkmkend" or "xe"
            or "tc" or "rx" or "keywords" or "subject" or "title"
            or "author" or "operator" or "company" or "category"
            or "comment" or "doccomm" or "hlinkbase" => true,
            _ => false
        };

        /// <summary>
        /// Borne inférieure du texte qu'un XAML FlowDocument
        /// insérera (SEC-40, 2026-12-06) : somme des
        /// longueurs des Run (attribut Text et contenu
        /// texte). Les blancs entre éléments, les sauts de
        /// paragraphe et les éléments non-Run valent 0 : le
        /// texte réel mesuré par TextRange.Text est toujours
        /// >= la borne. XAML illisible : borne 0 (pas de
        /// pré-refus, la mesure différée tranche). Sortie
        /// anticipée dès que le plafond est dépassé.
        /// Fonction pure, testée en console.
        /// </summary>
        public static long EstimerTexteXamlBorneInferieure(string xaml, long plafond)
        {
            long compte = 0;
            try
            {
                var reglages = new System.Xml.XmlReaderSettings
                {
                    DtdProcessing = System.Xml.DtdProcessing.Prohibit,
                    XmlResolver = null,
                    IgnoreWhitespace = false,
                    IgnoreComments = true,
                    IgnoreProcessingInstructions = true
                };
                using var lecteur = System.Xml.XmlReader.Create(
                    new System.IO.StringReader(xaml), reglages);
                var pile = new System.Collections.Generic.List<string>();
                while (lecteur.Read())
                {
                    switch (lecteur.NodeType)
                    {
                        case System.Xml.XmlNodeType.Element:
                            string nom = lecteur.LocalName;
                            if (nom == "Run")
                            {
                                string? texte = lecteur.GetAttribute("Text");
                                if (texte != null)
                                {
                                    compte += texte.Length;
                                    if (compte > plafond) return compte;
                                }
                            }
                            if (!lecteur.IsEmptyElement) pile.Add(nom);
                            break;
                        case System.Xml.XmlNodeType.EndElement:
                            if (pile.Count > 0)
                                pile.RemoveAt(pile.Count - 1);
                            break;
                        case System.Xml.XmlNodeType.Text:
                        case System.Xml.XmlNodeType.CDATA:
                            if (pile.Count > 0 && pile[pile.Count - 1] == "Run")
                            {
                                compte += lecteur.Value.Length;
                                if (compte > plafond) return compte;
                            }
                            break;
                    }
                }
            }
            catch (System.Xml.XmlException)
            {
                return 0;
            }
            return compte;
        }
    }
