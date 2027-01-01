// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de Securite.cs:4761 le 2027-01-01 — adaptations : verbatim (raison publique du refus, événement PasteRefused v59).
// Extrait de RichTextBoxCustom.cs:10209 le 2027-01-01 — adaptations : verbatim sauf visibilité (actions de collage, v59 Lot 2E).
// Extrait de RichTextBoxCustom.cs:10226 le 2027-01-01 — adaptations : verbatim sauf visibilité (entrée pure : formats présents + tailles estimées).
// Extrait de RichTextBoxCustom.cs:10270 le 2027-01-01 — adaptations : verbatim sauf visibilité (décision pure : formats retenus + raisons de refus).
// Extrait de RichTextBoxCustom.cs:10322 le 2027-01-01 — adaptations : verbatim sauf visibilité (XAML refusé par défaut, plafonds texte/RTF/image/XAML, repli RTF géant -> texte brut).

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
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

        // Profondeur maximale de groupes RTF « {…{…}…} »
        // (audit entrées hostiles 2027-01-01, F02) : sans
        // borne, un RTF de 20 M d'accolades ouvrantes empilait
        // 20 M d'objets groupe (plus d'1 Go d'allocations) au
        // collage par défaut, avant le parseur WPF. Au-delà de
        // 512 — très au-delà du RTF réel de Word — le RTF est
        // refusé (repli texte, échec fermé comme les autres
        // gardes). Même borne dans l'estimateur de texte.
        public const int MaxProfondeurGroupesRtf = 512;

        /// <summary>
        /// Plafond de texte d'instance borné (MaxPasteTextChars,
        /// SEC-40 2026-12-06) : coercé dans [0, MaxTextChars].
        /// Le plafond de sécurité de la librairie ne se relève
        /// pas ; un hôte peut seulement resserrer. Fonction
        /// pure, testée en console.
        /// </summary>
        public static int PlafondTexteBorne(int valeur)
            => valeur < 0 ? 0 : valeur > MaxTextChars ? MaxTextChars : valeur;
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
            return Compat.Contient(normalise, "INCLUDEPICTURE", StringComparison.Ordinal);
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
            // F02 : profondeur bornée (MaxProfondeurGroupesRtf,
            // dépassement = RTF refusé) et groupes recyclés —
            // des millions de groupes peu profonds en séquence
            // réutilisent les mêmes objets au lieu d'allouer un
            // groupe (et sa liste d'octets) par accolade.
            var pile = new System.Collections.Generic.List<GroupeRtf> { new GroupeRtf() };
            var libres = new System.Collections.Generic.List<GroupeRtf>();
            int i = 0;
            while (i < rtf.Length)
            {
                char c = rtf[i];
                GroupeRtf courant = pile[pile.Count - 1];
                if (c == '{')
                {
                    if (pile.Count > MaxProfondeurGroupesRtf) return false;
                    GroupeRtf groupe;
                    if (libres.Count > 0)
                    {
                        groupe = libres[libres.Count - 1];
                        libres.RemoveAt(libres.Count - 1);
                    }
                    else groupe = new GroupeRtf();
                    pile.Add(groupe);
                    i++;
                    continue;
                }
                if (c == '}')
                {
                    if (pile.Count > 1)
                    {
                        if (!EvaluerPict(courant, ref totalPixels)) return false;
                        pile.RemoveAt(pile.Count - 1);
                        courant.Reinitialiser();
                        if (libres.Count < MaxProfondeurGroupesRtf)
                            libres.Add(courant);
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
            // F02 : allocation paresseuse — la liste d'octets ne
            // naît qu'au premier octet d'image ; un groupe sans
            // \pict (l'immense majorité, et l'attaque par
            // accolades) n'alloue aucune liste.
            public System.Collections.Generic.List<byte>? Octets;

            public void Reinitialiser()
            {
                ShpPict = false;
                ShpInst = false;
                Pict = false;
                PictFiltre = false;
                Format = 0;
                Nibble = -1;
                Tronque = false;
                if (Octets != null)
                {
                    // Une grosse capacité d'image ne reste pas
                    // retenue dans le groupe recyclé.
                    if (Octets.Capacity > 65_536) Octets = null;
                    else Octets.Clear();
                }
            }
        }

        private static void AjouterOctetImage(GroupeRtf groupe, byte octet)
        {
            // Les en-têtes PNG/JPEG/WMF vivent au début ; 4 Mo
            // suffisent largement (un SOF JPEG après segments
            // APP géants reste borné par la taille des segments).
            groupe.Octets ??= new System.Collections.Generic.List<byte>();
            if (groupe.Octets.Count < 4_000_000) groupe.Octets.Add(octet);
            else groupe.Tronque = true;
        }

        private static readonly System.Collections.Generic.List<byte> OctetsVides = new();

        private static bool EvaluerPict(GroupeRtf groupe, ref long totalPixels)
        {
            if (!groupe.Pict || groupe.PictFiltre) return true;
            // Échec fermé (décision D2, 2026-12-05) : un \pict
            // sans format explicite vaut métafichier par défaut
            // RTF et passe par l'en-tête placeable ; aucun
            // format ne contourne le plafond pixels.
            long pixels;
            var octets = groupe.Octets ?? OctetsVides;
            if (groupe.Format == 1) pixels = PixelsPng(octets);
            else if (groupe.Format == 2) pixels = PixelsJpeg(octets);
            else if (groupe.Format == 4) pixels = PixelsDib(octets);
            else if (groupe.Format == 5) pixels = PixelsEmf(octets);
            else pixels = PixelsWmf(octets);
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
        /// Bornes du texte qu'un RTF insérera (SEC-40,
        /// 2026-12-06 ; resserrement \par/\line et plafond
        /// d'estimation le même jour, phases A2/B). La
        /// quantité mesurée par la mesure différée est
        /// TextRange.Text.Length du document entier
        /// (LongueurTexteCible, sans le retrait du \r\n
        /// final que LireTexteDocument applique à la
        /// propriété Text) : chaque fin de paragraphe y
        /// vaut \r\n (2 caractères, modèle du splice
        /// CharsContexteAvant, prouvé TXT-08) et chaque
        /// LineBreak aussi.
        ///
        /// Borne (inférieure, le réel est toujours >=) :
        /// littéraux hors destinations non-texte, \'xx,
        /// \uN sans leurs caractères de repli, symboles
        /// \~ \_ \\ \{ \}, plus les sauts prouvés :
        /// \line = 2 (un LineBreak inline ne fusionne
        /// jamais à l'insertion) et \par = 2k-2 pour k
        /// \par hors destinations ignorées. Preuve \par :
        /// le fragment compte k+1 segments ; inséré au
        /// curseur, le premier segment fusionne avec le
        /// paragraphe du curseur et le dernier avec la
        /// suite, donc les fins de paragraphe du document
        /// augmentent d'exactement k (2k caractères), sauf
        /// au plus une fin perdue si le convertisseur
        /// abandonne le segment final vide ou si la
        /// sélection remplacée couvrait une fin de
        /// paragraphe (2k-2) ; les \par consécutifs
        /// (paragraphes vides) comptent chacun, le \par
        /// final est couvert par le -2, \pard ne compte
        /// pas (pas de saut), et les \par des destinations
        /// sautées par le convertisseur (\* et la liste
        /// EstDestinationNonTexte, héritées par les groupes
        /// imbriqués) sont exclus comme les littéraux.
        /// Un collage dont la borne dépasse le plafond est
        /// refusé AVANT insertion : insérer d'abord un
        /// document de plus de 10M de caractères gelait
        /// l'application des minutes dans le formatage
        /// natif PTS (la machinerie du curseur formate
        /// jusqu'au curseur) avant que la mesure différée
        /// puisse annuler.
        ///
        /// Plafond (supérieure, le réel est toujours ≤,
        /// producteurs énumérés) : borne + 2 (le -2 des
        /// \par) + les producteurs non comptés dans la
        /// borne à leur maximum : \- (trait d'union
        /// optionnel, 1), \tab (1), \cell/\row/\sect/
        /// \page/\column (2 chacun : séparateur et fin
        /// de paragraphe possibles), marqueurs de liste
        /// (par paragraphe \ls : numéro généré ≤ 16
        /// caractères, plus le terme quadratique des
        /// numérotations romaines N²/2000 pour N items —
        /// le M romain répété est le format le plus long)
        /// et texte \pntextb/\pntexta répété par item.
        /// Quand le plafond dépasse le plafond de texte,
        /// le réel peut le dépasser : l'appelant mesure
        /// alors le contenu dans un document détaché
        /// (aucun formatage) avant toute insertion.
        /// Sortie anticipée dès que la borne dépasse le
        /// plafond (le plafond d'estimation vaut alors la
        /// borne). Fonction pure, testée en console
        /// (bornes contre un parseur de référence).
        /// </summary>
        public static (long Borne, long Plafond) EstimerTexteRtfBornes(
            string rtf, long plafond)
            => EstimerTexteRtfCore(rtf, plafond, false, out _, out _);

        /// <summary>
        /// Compte réel exact du texte qu'un RTF insère, par
        /// balayage pur du RTF (SEC-40 A3/D, 2026-12-08) :
        /// littéraux, \'xx (paires DBCS = 1 caractère),
        /// \uN, \tab = 1, \cell = 1, \row/\sect/\page/
        /// \column = 2, \- = 1, \par/\line comme la borne ;
        /// le texte \pntextb/\pntexta et \listtext ne sont
        /// pas du texte de document (définitions de
        /// marqueur, absents du TextRange.Text) : 0. Sert
        /// d'arbitre quand la mesure détachée par Load
        /// échoue ou sous-compte (le convertisseur RTF de
        /// WPF lève ou perd les tabulations sur ces
        /// entrées : A3 refusait en silence sans événement,
        /// D refusait à tort sur la borne). Rend aussi le
        /// texte extrait (secours d'insertion quand Load
        /// échoue mais que le réel tient dans le plafond),
        /// ou null si l'extraction dépasse plafond + 8.
        /// Fonction pure, testée en console.
        /// </summary>
        public static long EstimerTexteRtfReel(
            string rtf, long plafond, out string? texteExtrait)
        {
            EstimerTexteRtfCore(rtf, plafond, true,
                out long reel, out texteExtrait);
            return reel;
        }

        /// <summary>
        /// Arbitrage mesure détachée / compte réel pur
        /// (SEC-40 D itération 2, journal 85) : la mesure
        /// par Load et le réel pur peuvent diverger dans
        /// les deux sens. Load sous-compte (A3 : les
        /// \tab perdus) : le réel plancherise, refus si
        /// même l'insertion minimale estimée (max - 2)
        /// dépasse le plafond. Load surcompte (D : le
        /// convertisseur matérialise le texte \pntextb
        /// « ( » — mesure 4 pour un réel pur de 3,
        /// plafond 3) : laisser le Load natif insérer
        /// 4 caractères ferait annuler le collage par la
        /// mesure différée (journal 85 : refus 1, texte
        /// vide, alors que le réel tient) — le texte
        /// pur extrait, borné au plafond, est inséré en
        /// secours à la place du Load. La garde sur la
        /// longueur extraite bloque le secours quand
        /// l'extraction dépasse le plafond (B : extrait
        /// 100 002 pour un plafond de 100 000 — le natif
        /// passe et la mesure différée tranche, A2/B
        /// inchangés). Fonction pure, testée en console.
        /// </summary>
        public enum ArbitrageRtf { Natif, Secours, Refuser }

        public static ArbitrageRtf ArbitrerMesureRtf(
            long mesure, long reel, long extraitLongueur, long plafond)
        {
            bool secoursUtilisable = reel <= plafond
                && extraitLongueur >= 0 && extraitLongueur <= plafond;
            if (mesure > plafond && secoursUtilisable)
                return ArbitrageRtf.Secours;
            long effectif = Math.Max(mesure, reel);
            if (effectif - 2 > plafond)
                return ArbitrageRtf.Refuser;
            return ArbitrageRtf.Natif;
        }

        // Décode un octet \'xx selon la page de code du RTF
        // (\ansicpg, défaut 1252). Repli identité Latin1 si
        // la page est inconnue du runtime (le fournisseur
        // de pages de code peut être absent hors WPF) : le
        // compte réel ne dépend pas du décodage, seul le
        // texte de secours peut différer — borné par le
        // plafond avant insertion.
        private static string DecoderOctetRtf(int page, byte octet)
        {
            try
            {
                return System.Text.Encoding.GetEncoding(page)
                    .GetString(new[] { octet });
            }
            catch (Exception)
            {
                return ((char)octet).ToString();
            }
        }

        private static string DecoderPaireRtf(int page, byte haut, byte bas)
        {
            try
            {
                return System.Text.Encoding.GetEncoding(page)
                    .GetString(new[] { haut, bas });
            }
            catch (Exception)
            {
                return ((char)haut).ToString() + (char)bas;
            }
        }

        private static (long Borne, long Plafond) EstimerTexteRtfCore(
            string rtf, long plafond, bool complet,
            out long reel, out string? texteExtrait)
        {
            reel = 0;
            texteExtrait = null;
            long compte = 0;
            long nbPar = 0;
            long nbLine = 0;
            long residus = 0;
            long nbLs = 0;
            long pnTexteChars = 0;
            // Compte réel (SEC-40 A3/D) : composantes que la
            // borne laisse aux résidus ou surcompte.
            long nbTab = 0;
            long nbCell = 0;
            long nbSauts = 0;
            long nbSoft = 0;
            long nbDbcsTrails = 0;
            int pageCode = 1252;
            bool pageDbcs = false;
            bool dbcsAttente = false;
            byte dbcsHaut = 0;
            System.Text.StringBuilder? extrait = complet
                ? new System.Text.StringBuilder() : null;
            bool extraitDepasse = false;
            long plafondExtrait = plafond + 8;
            void AjouterExtrait(string morceau)
            {
                if (extrait == null || extraitDepasse) return;
                if (extrait.Length + morceau.Length > plafondExtrait)
                {
                    extraitDepasse = true;
                    return;
                }
                extrait.Append(morceau);
            }
            long BorneCourante() => compte + 2 * nbLine
                + (nbPar <= 1 ? 0 : 2 * nbPar - 2);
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
                    // F02 : même borne de profondeur que
                    // RtfImagesDansPlafond — au-delà, estimation
                    // « au-delà du plafond » (l'appelant refuse
                    // ou arbitre, jamais une pile géante). Le
                    // chemin de collage a déjà refusé ce RTF
                    // en amont ; défense en profondeur.
                    if (pile.Count > MaxProfondeurGroupesRtf)
                    {
                        reel = plafond + 1;
                        texteExtrait = null;
                        return (plafond + 1, plafond + 1);
                    }
                    pile.Add(new GroupeEstimation
                    {
                        Ignore = courant.Ignore,
                        Uc = courant.Uc,
                        PnTexte = courant.PnTexte,
                        ListeTexte = courant.ListeTexte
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
                            if (courant.ListeTexte) residus++;
                            else
                            {
                                compte++;
                                if (courant.PnTexte) pnTexteChars++;
                                byte octet = (byte)(ValeurHex(rtf[i + 2]) * 16
                                    + ValeurHex(rtf[i + 3]));
                                if (pageDbcs && dbcsAttente)
                                {
                                    nbDbcsTrails++;
                                    dbcsAttente = false;
                                    if (!courant.PnTexte)
                                        AjouterExtrait(DecoderPaireRtf(
                                            pageCode, dbcsHaut, octet));
                                }
                                else if (pageDbcs
                                    && octet >= 0x81 && octet <= 0xFE)
                                {
                                    dbcsAttente = true;
                                    dbcsHaut = octet;
                                }
                                else if (!courant.PnTexte)
                                {
                                    AjouterExtrait(DecoderOctetRtf(
                                        pageCode, octet));
                                }
                                long b = BorneCourante();
                                if (!complet && b > plafond) return (b, b);
                            }
                        }
                        courant.PremierJetonVu = true;
                        i += 4;
                        continue;
                    }
                    if (i + 1 >= rtf.Length) break;
                    char suivant = rtf[i + 1];
                    if (!EstLettre(suivant))
                    {
                        dbcsAttente = false;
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
                            if (courant.ListeTexte) residus++;
                            else
                            {
                                compte++;
                                if (courant.PnTexte) pnTexteChars++;
                                else AjouterExtrait(suivant == '~' ? "\u00A0"
                                    : suivant == '_' ? "\u2011"
                                    : suivant.ToString());
                                long b = BorneCourante();
                                if (!complet && b > plafond) return (b, b);
                            }
                        }
                        else if (!courant.Ignore && suivant == '-')
                        {
                            // \- : trait d'union optionnel —
                            // au plus un caractère (U+00AD),
                            // compté au plafond seulement.
                            residus++;
                            if (!courant.ListeTexte && !courant.PnTexte)
                            {
                                nbSoft++;
                                AjouterExtrait("\u00AD");
                            }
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
                    dbcsAttente = false;
                    if (!courant.PremierJetonVu)
                    {
                        courant.PremierJetonVu = true;
                        if (EstDestinationNonTexte(mot)) courant.Ignore = true;
                        else if (mot == "pntextb" || mot == "pntexta")
                            courant.PnTexte = true;
                        else if (mot == "listtext")
                            courant.ListeTexte = true;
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
                    if (mot == "ansicpg" && aParametre)
                    {
                        pageCode = (int)Math.Min(Math.Max(parametre, 0), 65535);
                        pageDbcs = pageCode is 932 or 936 or 949
                            or 950 or 1361;
                    }
                    if (courant.ListeTexte)
                    {
                        // Marqueur : seule la tabulation du
                        // marqueur produit un caractère réel.
                        if (mot == "tab") residus++;
                        if (mot != "u" && mot != "uc") continue;
                    }
                    if (mot == "par")
                    {
                        nbPar++;
                        if (!courant.PnTexte) AjouterExtrait("\r\n");
                        long b = BorneCourante();
                        if (!complet && b > plafond) return (b, b);
                    }
                    else if (mot == "line")
                    {
                        nbLine++;
                        if (!courant.PnTexte) AjouterExtrait("\r\n");
                        long b = BorneCourante();
                        if (!complet && b > plafond) return (b, b);
                    }
                    else if (mot == "tab")
                    {
                        residus += 1;
                        if (!courant.PnTexte)
                        {
                            nbTab++;
                            AjouterExtrait("\t");
                        }
                    }
                    else if (mot == "cell")
                    {
                        residus += 2;
                        if (!courant.PnTexte)
                        {
                            nbCell++;
                            AjouterExtrait("\t");
                        }
                    }
                    else if (mot == "row" || mot == "sect"
                        || mot == "page" || mot == "column")
                    {
                        residus += 2;
                        if (!courant.PnTexte)
                        {
                            nbSauts++;
                            AjouterExtrait("\r\n");
                        }
                    }
                    else if (mot == "ls") nbLs++;
                    else if (mot == "uc" && aParametre)
                    {
                        courant.Uc = (int)Math.Min(Math.Max(parametre, 0), 10);
                    }
                    else if (mot == "u" && aParametre)
                    {
                        if (courant.ListeTexte) residus++;
                        else
                        {
                            compte++;
                            if (courant.PnTexte) pnTexteChars++;
                            else AjouterExtrait(
                                ((char)(ushort)parametre).ToString());
                            long b = BorneCourante();
                            if (!complet && b > plafond) return (b, b);
                        }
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
                dbcsAttente = false;
                if (!courant.Ignore && c != '\r' && c != '\n')
                {
                    if (courant.ListeTexte) residus++;
                    else
                    {
                        compte++;
                        if (courant.PnTexte) pnTexteChars++;
                        else AjouterExtrait(c.ToString());
                        long b = BorneCourante();
                        if (!complet && b > plafond) return (b, b);
                    }
                }
                i++;
            }
            long borne = BorneCourante();
            long plafondU = borne + (nbPar > 0 ? 2 : 0) + residus
                + nbLs * nbLs / 2000 + 16 * nbLs
                + pnTexteChars * nbLs;
            reel = compte - pnTexteChars - nbDbcsTrails
                + 2 * nbLine
                + (nbPar <= 1 ? 0 : 2 * nbPar - 2)
                + nbTab + nbCell + 2 * nbSauts + nbSoft;
            texteExtrait = complet && !extraitDepasse && extrait != null
                ? extrait.ToString() : null;
            return (borne, plafondU);
        }

        /// <summary>
        /// Borne inférieure seule (voir EstimerTexteRtfBornes).
        /// </summary>
        public static long EstimerTexteRtfBorneInferieure(string rtf, long plafond)
            => EstimerTexteRtfBornes(rtf, plafond).Borne;

        private sealed class GroupeEstimation
        {
            public bool Ignore;
            public int Uc = 1;
            public bool PremierJetonVu;
            // Groupe \pntextb/\pntexta : son texte est répété
            // dans le marqueur de chaque item de liste (compté
            // une fois dans la borne, répété au plafond).
            public bool PnTexte;
            // Groupe \listtext : texte du marqueur de
            // l'item courant. Ses caractères comptent au
            // plafond seulement (le marqueur réel les
            // reprend, la source les répète par item) et
            // \par/\line dedans ne créent aucun paragraphe.
            public bool ListeTexte;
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
        /// Bornes du texte qu'un XAML FlowDocument insérera
        /// (SEC-40, 2026-12-06 ; resserrement paragraphes et
        /// plafond d'estimation le même jour). Même quantité
        /// mesurée que le RTF : TextRange.Text.Length, fin
        /// de paragraphe et LineBreak = 2 caractères.
        ///
        /// Borne : longueurs des Run (attribut Text et
        /// contenu texte, entités décodées par le lecteur
        /// XML comme par le lecteur XAML), plus les sauts
        /// prouvés : LineBreak = 2 chacun (élément inline,
        /// jamais fusionné) et Paragraph = 2k-2 pour k
        /// éléments Paragraph (même preuve que \par : le
        /// premier paragraphe du fragment fusionne avec
        /// celui du curseur et le dernier avec la suite,
        /// au plus une fin de paragraphe perdue dans les
        /// fusions ou une sélection couvrant une fin).
        /// Les blancs entre éléments et le texte hors Run
        /// valent 0 dans la borne (le lecteur XAML peut
        /// les écarter : jamais de refus à tort).
        ///
        /// Plafond : borne + 2 (le -2 des paragraphes) +
        /// les producteurs non comptés à leur maximum :
        /// marqueurs de liste (par ListItem : numéro généré
        /// ≤ 16, plus le terme romain N²/2000), séparateurs
        /// de cellule (2 par TableCell), \r\n des
        /// BlockUIContainer/Figure/Floater (2), espace des
        /// InlineUIContainer (1), marqueur AccessText (1)
        /// et texte hors Run (longueur lue, au cas où le
        /// lecteur XAML le conserve). XAML illisible par le
        /// lecteur XML : borne 0 et plafond infini — pas
        /// de pré-refus sur la borne, mais la mesure
        /// détachée est déclenchée (le lecteur XAML peut
        /// lire ce que le lecteur XML refuse). Sortie
        /// anticipée dès que la borne dépasse le plafond.
        /// Fonction pure, testée en console.
        /// </summary>
        public static (long Borne, long Plafond) EstimerTexteXamlBornes(
            string xaml, long plafond)
        {
            long compte = 0;
            long nbPara = 0;
            long nbLineBreak = 0;
            long nbItems = 0;
            long nbCellules = 0;
            long residus = 0;
            long texteHorsRun = 0;
            long BorneCourante() => compte + 2 * nbLineBreak
                + (nbPara <= 1 ? 0 : 2 * nbPara - 2);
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
                // Compteur d'imbrication Inline/BlockUIContainer
                // (audit 2027-01-01, F08) : pile.Contains par
                // élément rendait l'estimation quadratique en
                // profondeur sur un XAML profondément imbriqué.
                int embarques = 0;
                while (lecteur.Read())
                {
                    switch (lecteur.NodeType)
                    {
                        case System.Xml.XmlNodeType.Element:
                            string nom = lecteur.LocalName;
                            // Contenu embarqué : le texte réel
                            // d'un InlineUIContainer vaut un
                            // espace et celui d'un
                            // BlockUIContainer \r\n — les Run
                            // et Paragraph qu'ils contiennent
                            // (texte d'un Button...) ne font
                            // pas partie du texte du document.
                            bool embarque = embarques > 0;
                            if (nom == "Run")
                            {
                                string? texte = lecteur.GetAttribute("Text");
                                if (texte != null)
                                {
                                    if (embarque)
                                    {
                                        texteHorsRun += texte.Length;
                                    }
                                    else
                                    {
                                        compte += texte.Length;
                                        long b = BorneCourante();
                                        if (b > plafond) return (b, b);
                                    }
                                }
                            }
                            else if (nom == "Paragraph" && !embarque)
                            {
                                nbPara++;
                                long b = BorneCourante();
                                if (b > plafond) return (b, b);
                            }
                            else if (nom == "LineBreak" && !embarque)
                            {
                                nbLineBreak++;
                                long b = BorneCourante();
                                if (b > plafond) return (b, b);
                            }
                            else if (nom == "ListItem") nbItems++;
                            else if (nom == "TableCell") nbCellules++;
                            else if (nom == "BlockUIContainer"
                                || nom == "Figure" || nom == "Floater")
                                residus += 2;
                            else if (nom == "InlineUIContainer"
                                || nom == "AccessText")
                                residus += 1;
                            if (!lecteur.IsEmptyElement)
                            {
                                // Profondeur bornée (F08) : au-delà,
                                // XAML traité illisible (borne 0,
                                // plafond infini, mesure détachée)
                                // plutôt qu'une pile géante.
                                if (pile.Count >= 1024)
                                    return (0, long.MaxValue);
                                pile.Add(nom);
                                if (nom == "InlineUIContainer"
                                    || nom == "BlockUIContainer")
                                    embarques++;
                            }
                            break;
                        case System.Xml.XmlNodeType.EndElement:
                            if (pile.Count > 0)
                            {
                                string ferme = pile[pile.Count - 1];
                                if (ferme == "InlineUIContainer"
                                    || ferme == "BlockUIContainer")
                                    embarques--;
                                pile.RemoveAt(pile.Count - 1);
                            }
                            break;
                        case System.Xml.XmlNodeType.Text:
                        case System.Xml.XmlNodeType.CDATA:
                            if (pile.Count > 0 && pile[pile.Count - 1] == "Run"
                                && embarques == 0)
                            {
                                compte += lecteur.Value.Length;
                                long b = BorneCourante();
                                if (b > plafond) return (b, b);
                            }
                            else
                            {
                                texteHorsRun += lecteur.Value.Length;
                            }
                            break;
                    }
                }
            }
            catch (System.Xml.XmlException)
            {
                return (0, long.MaxValue);
            }
            long borne = BorneCourante();
            long plafondU = borne + (nbPara > 0 ? 2 : 0)
                + nbItems * nbItems / 2000 + 16 * nbItems
                + 2 * nbCellules + residus + texteHorsRun;
            return (borne, plafondU);
        }

        /// <summary>
        /// Borne inférieure seule (voir EstimerTexteXamlBornes).
        /// </summary>
        public static long EstimerTexteXamlBorneInferieure(string xaml, long plafond)
            => EstimerTexteXamlBornes(xaml, plafond).Borne;
    }
