// CustomObjectWPF — Securite — bornes de sécurité et mot de passe sécurisé

using Microsoft.Win32;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Controls = System.Windows.Controls;
using Media = System.Windows.Media;
using WPF = System.Windows;

namespace CustomObjectWPF.Model;

/// <summary>
/// Bornes de sécurité partagées : les
/// plafonds et gardes pures des surfaces durcies du Lot 2A
/// (presets ColorPicker, chemins Combo/AutoComplete/Search,
/// formats Date/Time, chemins réseau FilePicker, pile Toast,
/// marges des convertisseurs ; la teinte d'icônes SearchBox est
/// déléguée à IconTintHelper, même politique 4 Mpx). Fonctions
/// pures sans état, extraites pour les tests console : les
/// contrôles les appellent, la console les prouve. Chaque borne
/// est large devant tout usage légitime ; elle ne mord que sur
/// des valeurs venues de données hostiles ou d'un binding fou
/// (modèle de menace v59 : la librairie sera publique).
/// </summary>
internal static class BornesSecurite
{
    /// <summary>Pastilles de preset affichées au maximum (ColorPicker).</summary>
    internal const int MaxPastillesAffichees = 512;

    /// <summary>Toasts Show simultanés au maximum par pile (Panel + coin).</summary>
    internal const int MaxToastsParPile = 10;

    /// <summary>Longueur maximale d'un chemin de propriété (DisplayMemberPath/SelectedValuePath).</summary>
    internal const int MaxLongueurChemin = 512;

    /// <summary>Segments pointés maximaux d'un chemin de propriété.</summary>
    internal const int MaxSegmentsChemin = 32;

    /// <summary>Longueur maximale d'un format de date/heure (DateFormat/TimeFormat).</summary>
    internal const int MaxLongueurFormat = 256;

    /// <summary>Seuil de purge des caches de chemins (entrées).</summary>
    internal const int SeuilPurgeCacheChemin = 1024;

    /// <summary>
    /// Chemins acceptés au maximum par dépôt de fichiers
    /// (FilePickerCustom, v61) : au-delà, le dépôt est
    /// tronqué et la troncature est signalée
    /// (FilesDroppedEventArgs.WasTruncated), jamais
    /// silencieuse. Borne le travail du handler Drop et la
    /// taille de la liste remise à l'app hôte.
    /// </summary>
    internal const int MaxFichiersDeposes = 1024;

    /// <summary>
    /// Longueur maximale du texte d'état vide rendu
    /// (ListBoxCustom.EmptyContent, v61) : un objet dont le
    /// texte gardé dépasse cette borne est tronqué avant
    /// mesure — un ToString géant ne doit pas faire payer
    /// sa mesure au layout. Large devant tout message
    /// d'état vide réel.
    /// </summary>
    internal const int MaxLongueurTexteVide = 4096;

    /// <summary>
    /// Taille de pastille sûre : finie bornée à [8, 256], non
    /// finie (NaN, infinis) -> 24 (le défaut). Avant le Lot 2A,
    /// +Infini traversait Math.Max jusqu'à Width = +Infini et
    /// levait dans RefreshPresets.
    /// </summary>
    internal static double TaillePastille(double valeur)
    {
        return Compat.EstFini(valeur) ? Compat.Borner(valeur, 8.0, 256.0) : 24.0;
    }

    /// <summary>
    /// Espacement de pastille sûr : fini borné à [0, 64], non
    /// fini -> 2 (le défaut). Même famille que TaillePastille.
    /// </summary>
    internal static double EspacementPastille(double valeur)
    {
        return Compat.EstFini(valeur) ? Compat.Borner(valeur, 0.0, 64.0) : 2.0;
    }

    /// <summary>
    /// Un chemin de propriété est-il dans les bornes ? Vide/null
    /// = l'élément lui-même (valide, sémantique établie). Au-delà
    /// de 512 caractères ou 32 segments pointés : invalide, la
    /// résolution rend null au lieu de splitter et réfléchir sur
    /// un chemin géant par élément. Comptage prudent par points :
    /// un point dans une clé d'indexeur compte comme segment.
    /// </summary>
    internal static bool CheminValide(string? chemin)
    {
        if (string.IsNullOrEmpty(chemin)) return true;
        if (chemin.Length > MaxLongueurChemin) return false;
        int segments = 1;
        foreach (char c in chemin)
        {
            if (c == '.') segments++;
        }
        return segments <= MaxSegmentsChemin;
    }

    /// <summary>
    /// Format de date/heure borné : au-delà de 256 caractères,
    /// le format par défaut du contrôle gagne (coercition) ;
    /// null et les formats légitimes passent inchangés. Un format
    /// d'un mégaoctet venu de données produisait des sorties
    /// géantes à chaque synchronisation.
    /// </summary>
    internal static string? FormatBorne(string? format, string defaut)
    {
        return format != null && format.Length > MaxLongueurFormat ? defaut : format;
    }

    /// <summary>
    /// Précision maximale d'un format numérique standard
    /// (« F1000 », « {0:F1000} ») : au-delà, le format est
    /// refusé et l'appelant retombe sur le nombre/texte brut.
    /// Borner la seule longueur du format ne suffisait pas :
    /// « F100000000 » (10 caractères) produisait une chaîne de
    /// 100 M de caractères à chaque synchronisation (audit
    /// entrées hostiles 2027-01-01, F01). 1000 décimales est
    /// très au-delà de tout affichage légitime.
    /// </summary>
    internal const int MaxPrecisionFormat = 1000;

    /// <summary>
    /// Alignement maximal d'un format composite
    /// (« {0,-1000} ») : même amplification que la précision,
    /// même borne (F01).
    /// </summary>
    internal const int MaxAlignementFormat = 1000;

    /// <summary>
    /// Longueur maximale d'un format composite examiné
    /// (ItemStringFormat, ContentStringFormat,
    /// HeaderStringFormat) : au-delà, refusé (repli texte
    /// brut) plutôt que scanné et appliqué par item.
    /// </summary>
    internal const int MaxLongueurFormatComposite = 4096;

    /// <summary>
    /// Plafond de la sortie formatée affichée (défense en
    /// profondeur F01) : le texte rendu est tronqué à 4096
    /// caractères, la propriété de l'hôte garde sa valeur.
    /// </summary>
    internal const int MaxLongueurSortieFormat = 4096;

    /// <summary>
    /// Vrai si un format numérique (double.ToString(format))
    /// ne peut pas amplifier la sortie au-delà des bornes :
    /// longueur ≤ 256 et, pour un format standard (une lettre
    /// suivie de chiffres : F, C, P, E, G, N, D, X…), précision
    /// ≤ MaxPrecisionFormat. Un format personnalisé (« 0.00 »,
    /// « #,##0 € ») produit une sortie bornée par sa longueur
    /// plus les chiffres du nombre : la borne de longueur
    /// suffit. Null/vide = sûr (l'appelant décide du repli).
    /// Fonction pure.
    /// </summary>
    internal static bool FormatNumeriqueSur(string? format)
    {
        if (string.IsNullOrEmpty(format)) return true;
        if (format!.Length > MaxLongueurFormat) return false;
        return PrecisionFormatStandard(format) <= MaxPrecisionFormat;
    }

    // Précision d'un format standard (lettre + chiffres, rien
    // d'autre), -1 si le format n'est pas standard (personnalisé
    // ou littéral : pas d'amplification par précision). Le
    // comptage sature au-delà de MaxPrecisionFormat : un
    // « F999999999999999999 » ne déborde pas.
    private static int PrecisionFormatStandard(string format)
    {
        if (format.Length < 2) return -1;
        char lettre = format[0];
        if (!((lettre >= 'a' && lettre <= 'z') || (lettre >= 'A' && lettre <= 'Z')))
            return -1;
        int precision = 0;
        for (int i = 1; i < format.Length; i++)
        {
            char c = format[i];
            if (c < '0' || c > '9') return -1;
            precision = precision * 10 + (c - '0');
            if (precision > MaxPrecisionFormat) return precision;
        }
        return precision;
    }

    /// <summary>
    /// Vrai si un format composite (string.Format : « {0} »,
    /// « {0,-10} », « {0:F2} ») ne peut pas amplifier la sortie
    /// au-delà des bornes : longueur ≤
    /// MaxLongueurFormatComposite, chaque alignement ≤
    /// MaxAlignementFormat, chaque précision standard ≤
    /// MaxPrecisionFormat, et somme des amplifications (un
    /// format peut répéter « {0:F1000} ») ≤
    /// MaxLongueurSortieFormat. Un format mal formé rend faux :
    /// l'appelant retombe sur le texte brut, comme il le
    /// faisait sur la FormatException de string.Format.
    /// Null/vide = sûr. Fonction pure.
    /// </summary>
    internal static bool FormatCompositeSur(string? format)
    {
        if (string.IsNullOrEmpty(format)) return true;
        if (format!.Length > MaxLongueurFormatComposite) return false;
        int amplification = 0;
        int i = 0;
        while (i < format.Length)
        {
            char c = format[i];
            if (c == '{')
            {
                if (i + 1 < format.Length && format[i + 1] == '{')
                {
                    i += 2;
                    continue;
                }
                i++;
                // Index (chiffres, espaces tolérés après).
                int index = 0;
                bool aIndex = false;
                while (i < format.Length && format[i] >= '0' && format[i] <= '9')
                {
                    index = index * 10 + (format[i] - '0');
                    if (index > 1000) return false;
                    aIndex = true;
                    i++;
                }
                if (!aIndex) return false;
                while (i < format.Length && format[i] == ' ') i++;
                // Alignement optionnel « ,-10 ».
                if (i < format.Length && format[i] == ',')
                {
                    i++;
                    while (i < format.Length && format[i] == ' ') i++;
                    if (i < format.Length && format[i] == '-') i++;
                    int alignement = 0;
                    bool aAlignement = false;
                    while (i < format.Length && format[i] >= '0' && format[i] <= '9')
                    {
                        alignement = alignement * 10 + (format[i] - '0');
                        if (alignement > MaxAlignementFormat) return false;
                        aAlignement = true;
                        i++;
                    }
                    if (!aAlignement) return false;
                    amplification += alignement;
                    while (i < format.Length && format[i] == ' ') i++;
                }
                // Composante de format optionnelle « :F2 »,
                // jusqu'au '}' fermant ('}}' = littéral).
                if (i < format.Length && format[i] == ':')
                {
                    i++;
                    int debut = i;
                    while (i < format.Length)
                    {
                        if (format[i] == '}')
                        {
                            if (i + 1 < format.Length && format[i + 1] == '}')
                            {
                                i += 2;
                                continue;
                            }
                            break;
                        }
                        if (format[i] == '{')
                        {
                            if (i + 1 < format.Length && format[i + 1] == '{')
                            {
                                i += 2;
                                continue;
                            }
                            return false;
                        }
                        i++;
                    }
                    if (i >= format.Length) return false;
                    string composante = format.Substring(debut, i - debut);
                    int precision = PrecisionFormatStandard(composante.Trim());
                    if (precision > MaxPrecisionFormat) return false;
                    if (precision > 0) amplification += precision;
                    // Une composante personnalisée longue produit
                    // une sortie de sa longueur : comptée aussi,
                    // pour borner les répétitions « {0:000…} ».
                    amplification += composante.Length;
                }
                if (amplification > MaxLongueurSortieFormat) return false;
                if (i >= format.Length || format[i] != '}') return false;
                i++;
                continue;
            }
            if (c == '}')
            {
                if (i + 1 < format.Length && format[i + 1] == '}')
                {
                    i += 2;
                    continue;
                }
                return false;
            }
            i++;
        }
        return true;
    }

    /// <summary>
    /// Sortie formatée tronquée au plafond d'affichage
    /// (MaxLongueurSortieFormat) : défense en profondeur
    /// derrière FormatNumeriqueSur/FormatCompositeSur, pour
    /// les valeurs dont le texte propre est géant. Fonction
    /// pure.
    /// </summary>
    internal static string TronquerSortieFormat(string texte)
        => texte.Length <= MaxLongueurSortieFormat
            ? texte
            : texte.Substring(0, MaxLongueurSortieFormat);

    /// <summary>
    /// Coercition des formats composites hérités
    /// (ItemStringFormat, ContentStringFormat,
    /// HeaderStringFormat) : un format qui amplifierait la
    /// sortie (F01) devient null en valeur effective — le
    /// présentateur natif, qui applique le format sans passer
    /// par nos gardes, affiche alors le texte brut ; la source
    /// d'un Binding garde sa valeur. Un format légitime passe
    /// inchangé.
    /// </summary>
    internal static object? CoercerFormatComposite(
        DependencyObject d, object? baseValue)
        => baseValue is string format && !FormatCompositeSur(format)
            ? null
            : baseValue;

    /// <summary>
    /// Longueur maximale d'un nom de police accepté depuis du
    /// contenu (StyledText [font=…], ApplyFontFamily).
    /// </summary>
    internal const int MaxLongueurNomPolice = 256;

    /// <summary>
    /// Vrai si un nom de police venu de contenu est un nom de
    /// famille, pas une URI (F06, voir
    /// StyledTextParser.NomPoliceSur pour le mécanisme —
    /// implémentation pure là-bas, déléguée ici pour les sites
    /// WPF : construction du document, ApplyFontFamily).
    /// </summary>
    internal static bool NomPoliceSur(string? nom)
        => StyledTextParser.NomPoliceSur(nom);

    /// <summary>
    /// Chemin réseau (UNC \\serveur\partage ou //serveur) ?
    /// Un Directory.Exists synchrone sur un tel chemin déclenche
    /// une connexion SMB sur le thread d'interface (gel, fuite
    /// d'authentification possible) : on ne sonde jamais un
    /// chemin réseau dérivé des données. Les formes \\?\...
    /// comptent comme réseau (prudence : le dialogue retombe sur
    /// le dossier sûr choisi par Windows).
    /// </summary>
    internal static bool EstCheminReseau(string? chemin)
    {
        if (string.IsNullOrWhiteSpace(chemin)) return false;
        string c = chemin.TrimStart();
        // Séparateurs mixtes compris (audit v59) : Windows
        // normalise « / » en « \ », un préfixe de deux
        // séparateurs quelconques (« \/serveur », « /\serveur »)
        // est un UNC — ne tester que « \\ » et « // » le
        // laissait passer.
        return c.Length >= 2
            && (c[0] == '\\' || c[0] == '/')
            && (c[1] == '\\' || c[1] == '/');
    }

    /// <summary>
    /// Nombre d'éléments à expulser d'une pile plafonnée :
    /// compte - plafond, jamais négatif. Plafond négatif = aucun
    /// plafond (0 expulsion) — les appelants passent un plafond
    /// positif ; la fonction reste honnête sur ses entrées.
    /// </summary>
    /// <summary>
    /// Normalise les chiffres natifs d'une culture en chiffres
    /// ASCII 0-9 : les parseurs.NET
    /// refusent les chiffres arabo-indiens (٠-٩, ar-EG) et
    /// étendus (۰-۹, fa-IR) alors que l'utilisateur les tape
    /// avec son clavier — le champ affichait le nombre dans sa
    /// culture mais rejetait sa propre frappe au commit
    /// (prouvé en console : double.TryParse("١٢٣٤٫٥", ar-EG)
    /// échoue, idem DateTime/int/TimeSpan). On mappe les
    /// NativeDigits de la culture et les deux blocs arabes
    /// avant analyse ; tout autre caractère passe inchangé.
    /// Chaîne sans chiffre natif : rendue telle quelle (aucune
    /// allocation). Logique pure, extraite en console.
    ///
    /// Séparateurs et signes (triage run 97c6278, CUL-01 —
    /// prouvé en console sous ar-EG) : mapper les seuls
    /// chiffres laissait le parse dépendre de la culture
    /// courante. « -١٢٣٤٫٥ » (moins ASCII) était rejeté
    /// partout (le NegativeSign ar-EG est « ؜- », U+061C +
    /// trait) et le minus final (collage en ordre visuel)
    /// aussi. On mappe donc en plus : ٫ (U+066B, séparateur
    /// décimal arabe/persan) vers le séparateur décimal de
    /// la culture cible — ou vers '.' quand ce séparateur
    /// est ٫ lui-même (ar/fa) : « -1234٫5 » ne se parse
    /// alors ni en ar-EG (NegativeSign « ؜- ») ni en
    /// invariant, alors que « -1234.5 » passe par le repli
    /// invariant présent dans toutes nos chaînes d'analyse
    /// (prouvé en console), ٬ (U+066C, séparateur de milliers)
    /// retiré (il ne porte aucune valeur), − (U+2212, signe
    /// moins persan) vers '-', les marques bidi U+061C/
    /// U+200E/U+200F retirées (le séparateur de date ar-EG
    /// est « ‏/ » : sans retrait, le format exact invariant
    /// échoue), et un '-' final ramené en tête.
    /// </summary>
    internal static string NormaliserChiffresNatifs(string? texte, CultureInfo culture)
    {
        if (string.IsNullOrEmpty(texte)) return texte ?? string.Empty;
        string[] natifs = culture.NumberFormat.NativeDigits;
        bool aNatif = false;
        foreach (char c in texte)
        {
            if ((c >= '\u0660' && c <= '\u0669') || (c >= '\u06F0' && c <= '\u06F9')
                || c is '\u066B' or '\u066C' or '\u061C' or '\u200E' or '\u200F' or '\u2212')
            {
                aNatif = true;
                break;
            }
            for (int d = 0; d < natifs.Length; d++)
            {
                if (natifs[d].Length == 1 && c == natifs[d][0] && c != (char)('0' + d))
                {
                    aNatif = true;
                    break;
                }
            }
            if (aNatif) break;
        }
        if (!aNatif) return texte;
        string separateurDecimal = culture.NumberFormat.NumberDecimalSeparator;
        char decimalCible = separateurDecimal.Length == 1 && separateurDecimal[0] != '\u066B'
            ? separateurDecimal[0]
            : '.';
        var resultat = new System.Text.StringBuilder(texte.Length);
        foreach (char c in texte)
        {
            if (c >= '\u0660' && c <= '\u0669') resultat.Append((char)('0' + (c - '\u0660')));
            else if (c >= '\u06F0' && c <= '\u06F9') resultat.Append((char)('0' + (c - '\u06F0')));
            else if (c == '\u066B') resultat.Append(decimalCible);
            else if (c == '\u2212') resultat.Append('-');
            else if (c is '\u066C' or '\u061C' or '\u200E' or '\u200F') { /* retiré */ }
            else
            {
                char remplace = c;
                for (int d = 0; d < natifs.Length; d++)
                {
                    if (natifs[d].Length == 1 && c == natifs[d][0])
                    {
                        remplace = (char)('0' + d);
                        break;
                    }
                }
                resultat.Append(remplace);
            }
        }
        string normalise = resultat.ToString();
        // Minus final (collage en ordre visuel RTL) : ramené
        // en tête si aucun signe ne précède déjà le nombre.
        string rogne = normalise.Trim();
        if (rogne.Length > 1 && rogne[^1] == '-'
            && (char.IsDigit(rogne[0]) || rogne[0] == decimalCible || rogne[0] == '.'))
            normalise = "-" + rogne[..^1];
        return normalise;
    }

    /// <summary>
    /// Égalité insensible à la casse selon la culture (équipe 3,
    /// 2026-12-06) : parité TextSearch de WPF (CompareInfo de
    /// CurrentCulture, sources WPF TextSearch.cs:311) —
    /// OrdinalIgnoreCase refusait « I » pour « ıspanak » en
    /// tr-TR (prouvé en console). Repli ordinal d'abord
    /// (rapide, cas courant), comparaison culture ensuite.
    /// Logique pure, extraite en console.
    /// </summary>
    internal static bool EgauxCulture(string? a, string? b, CultureInfo culture)
    {
        if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase)) return true;
        if (a == null || b == null) return false;
        return culture.CompareInfo.Compare(a, b, CompareOptions.IgnoreCase) == 0;
    }

    /// <summary>
    /// Contient insensible à la casse selon la culture (même
    /// parité TextSearch que EgauxCulture) : ordinal d'abord,
    /// CompareInfo.IndexOf ensuite. Logique pure, extraite.
    /// </summary>
    internal static bool ContientCulture(string texte, string filtre, CultureInfo culture)
    {
        if (filtre.Length == 0) return true;
        if (texte.IndexOf(filtre, StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return culture.CompareInfo.IndexOf(texte, filtre, CompareOptions.IgnoreCase) >= 0;
    }

    /// <summary>
    /// Commence-par insensible à la casse selon la culture
    /// (même parité TextSearch). Logique pure, extraite.
    /// </summary>
    internal static bool CommenceParCulture(string texte, string prefixe, CultureInfo culture)
    {
        if (prefixe.Length == 0) return true;
        if (texte.StartsWith(prefixe, StringComparison.OrdinalIgnoreCase)) return true;
        return culture.CompareInfo.IsPrefix(texte, prefixe, CompareOptions.IgnoreCase);
    }

    /// <summary>
    /// Pixels d'un DIB depuis son en-tête (équipe 3,
    /// 2026-12-06) : BITMAPINFOHEADER (largeur/hauteur int32
    /// aux octets 4/8, hauteur négative = top-down) ou
    /// BITMAPCOREHEADER (uint16 aux octets 4/6), sans
    /// décodage. Arithmétique long : l'ancien Math.Abs(int)
    /// levait OverflowException sur une hauteur int.MinValue
    /// hostile (absorbée par les catch des appelants, mais
    /// une sonde ne doit pas dépendre de son appelant pour
    /// ne pas lever). -1 = en-tête illisible ou dégénéré.
    /// Logique pure, extraite en console.
    /// </summary>
    internal static long DimensionsDibPx(byte[] octets)
    {
        if (octets.Length < 12) return -1;
        long tailleEntete = (long)octets[0] | ((long)octets[1] << 8)
            | ((long)octets[2] << 16) | ((long)octets[3] << 24);
        long largeur, hauteur;
        if (tailleEntete >= 40)
        {
            largeur = (int)((long)octets[4] | ((long)octets[5] << 8)
                | ((long)octets[6] << 16) | ((long)octets[7] << 24));
            hauteur = (int)((long)octets[8] | ((long)octets[9] << 8)
                | ((long)octets[10] << 16) | ((long)octets[11] << 24));
            if (hauteur < 0) hauteur = -hauteur;
        }
        else if (tailleEntete == 12)
        {
            largeur = octets[4] | (octets[5] << 8);
            hauteur = octets[6] | (octets[7] << 8);
        }
        else return -1;
        return largeur > 0 && hauteur > 0 ? largeur * hauteur : -1;
    }

    /// <summary>
    /// Écart popup capturé en DIP depuis un écart en pixels
    /// physiques : l'écart capturé en
    /// pixels physiques devenait faux après un changement
    /// d'échelle DPI (fenêtre déplacée vers un écran à DPI
    /// différent, popup ouverte) — la correction ramenait le
    /// popup à l'ancien écart physique, décalé de la
    /// différence d'échelle. En DIP, l'attendu se recalcule
    /// à l'échelle courante. Échelle non finie ou &lt;= 0 :
    /// repli 1 (même garde que CorrigerPosition). Logique
    /// pure, extraite en console.
    /// </summary>
    internal static double EcartDip(double ecartPx, double echelle)
        => ecartPx / (Compat.EstFini(echelle) && echelle > 0 ? echelle : 1.0);

    /// <summary>
    /// Coordonnée attendue (pixels physiques) d'un popup :
    /// position du propriétaire + écart DIP converti à
    /// l'échelle courante (voir EcartDip). Logique pure,
    /// extraite en console.
    /// </summary>
    internal static double AttenduPopupPx(double positionPx, double ecartDip, double echelle)
        => positionPx + ecartDip * (Compat.EstFini(echelle) && echelle > 0 ? echelle : 1.0);

    /// <summary>
    /// Convergence d'un popup suivi (DPI-01) : l'erreur
    /// mesurée (pixels physiques) est finie et sous le
    /// seuil d'un demi-pixel sur les deux axes. Logique
    /// pure, extraite en console.
    /// </summary>
    internal static bool ConvergencePopup(double erreurX, double erreurY)
        => Compat.EstFini(erreurX) && Compat.EstFini(erreurY)
           && Math.Abs(erreurX) < 0.5 && Math.Abs(erreurY) < 0.5;

    /// <summary>
    /// Correction d'offset (DIP) à appliquer à un popup
    /// suivi (DPI-01) : erreur physique convertie à
    /// l'échelle courante, bornée à ±100 000 DIP ; erreur
    /// ou échelle non finie : 0 (aucune écriture).
    /// Logique pure, extraite en console.
    /// </summary>
    internal static double CorrectionPopupDip(double erreurPx, double echelle)
    {
        if (!Compat.EstFini(erreurPx)) return 0;
        double e = Compat.EstFini(echelle) && echelle > 0 ? echelle : 1.0;
        double correction = erreurPx / e;
        if (!Compat.EstFini(correction)) return 0;
        return Compat.Borner(correction, -100000.0, 100000.0);
    }

    internal static int NombreAExpulser(int compte, int plafond)
    {
        if (plafond < 0) return 0;
        return Math.Max(0, compte - plafond);
    }

    /// <summary>
    /// Marge finie pour les convertisseurs Thickness : NaN et
    /// infinis -> 0 ; les valeurs finies sont bornées à
    /// ±1 000 000 (audit profond 2026-12-05 : une marge finie
    /// extrême, ex. 1e308, additionnée à la taille de l'enfant
    /// donne +Infini au layout, que UIElement.Measure rejette
    /// par InvalidOperationException — sources WPF
    /// UIElement.cs:671). Les marges légitimes, négatives
    /// comprises, sont très loin sous cette borne.
    /// </summary>
    internal static double MargeFinie(double valeur)
    {
        return Compat.EstFini(valeur) ? Compat.Borner(valeur, -1000000.0, 1000000.0) : 0.0;
    }

    /// <summary>
    /// Plafond des tailles de layout issues des DP de taille
    /// (re-vérification cycle de vie/hostiles 2026-12-06) :
    /// 100 000 DIP. Les coercitions de taille bornaient le bas
    /// (Math.Max(0, v)) mais pas le haut : une taille finie
    /// extrême (double.MaxValue) additionnée à un voisin ou à
    /// une marge donne +Infini au layout, que UIElement.Measure
    /// rejette (InvalidOperationException, UIElement.cs:671 —
    /// même famille que MargeFinie). 100 000 DIP (~26 m) est
    /// très loin au-delà de tout élément légitime, et la somme
    /// de quelques tailles plafonnées reste finie.
    /// </summary>
    internal const double TailleLayoutMax = 100000.0;

    /// <summary>
    /// Taille de layout sûre : finie bornée à [0, TailleLayoutMax],
    /// non finie (NaN, infinis) -> le défaut du contrôle. Même
    /// forme que les coercitions existantes (Math.Max(0, v) ou
    /// défaut), plafond haut en plus.
    /// </summary>
    internal static double TailleLayout(double valeur, double defaut)
    {
        return Compat.EstFini(valeur) ? Compat.Borner(valeur, 0.0, TailleLayoutMax) : defaut;
    }

    /// <summary>
    /// Coercition MinWidth/MinHeight hérités : une taille
    /// minimale finie énorme (1e308, Binding hostile) donnait
    /// un DesiredSize qui, additionné aux marges/frères par le
    /// parent, devenait +Infini et levait dans Measure (audit
    /// entrées hostiles 2027-01-01, F07). Valeur effective
    /// bornée à [0, TailleLayoutMax] ; NaN gardé tel quel
    /// (sémantique native, les MeasureOverride le traitent) ;
    /// +Infini ramené au plafond. La source d'un Binding garde
    /// sa valeur.
    /// </summary>
    internal static object? CoercerTailleMinimale(
        DependencyObject d, object? baseValue)
    {
        if (baseValue is not double valeur) return baseValue;
        if (double.IsNaN(valeur)) return baseValue;
        if (double.IsPositiveInfinity(valeur)) return TailleLayoutMax;
        return Compat.Borner(valeur, 0.0, TailleLayoutMax);
    }

    /// <summary>
    /// Largeur désirée fixe des champs (mécanisme RA5.8,
    /// factorisé F07 — les 7 copies locales délèguent ici) :
    /// Width posé = largeur de base (le layout applique Width) ;
    /// Width Auto et MinWidth sain = MinWidth plafonné à
    /// TailleLayoutMax ; MinWidth NaN/infini/≤ 0 = 200. Sans le
    /// plafond, MinWidth=1e308 rendait un DesiredSize énorme
    /// que le parent additionnait jusqu'à +Infini. Fonction
    /// pure.
    /// </summary>
    internal static double LargeurDesireeFixe(
        double width, double minWidth, double largeurBase)
    {
        if (!double.IsNaN(width)) return largeurBase;
        if (double.IsNaN(minWidth) || double.IsInfinity(minWidth) || minWidth <= 0)
            return 200.0;
        return Math.Min(minWidth, TailleLayoutMax);
    }

    /// <summary>
    /// Plafond de texte d'un collage/dépôt dans un champ plain
    /// (caractères) : même borne que PastePolicy.MaxTextChars du
    /// RichTextBox (10 M). Au-delà, le collage est refusé en
    /// entier (CollageTextePlain) : le TextBox natif acceptait
    /// un texte géant et son layout gelait le thread UI.
    /// </summary>
    internal const int MaxCaracteresCollage = 10_000_000;

    /// <summary>
    /// Coins sûrs (re-vérification cycle de vie/hostiles
    /// 2026-12-06) : chaque rayon non fini ou négatif -> 0,
    /// fini borné à TailleLayoutMax. Même politique que les
    /// RayonSur locaux des contrôles déjà coercés (RA5.8) :
    /// un CornerRadius NaN posé en code traversait les DP
    /// non coercées jusqu'aux géométries (ProgressBar :
    /// RadiusX NaN) ou restait en valeur effective hostile.
    /// </summary>
    internal static CornerRadius CoinsSurs(CornerRadius coins)
    {
        return new CornerRadius(
            RayonSur(coins.TopLeft), RayonSur(coins.TopRight),
            RayonSur(coins.BottomRight), RayonSur(coins.BottomLeft));
    }

    private static double RayonSur(double rayon)
        => Compat.EstFini(rayon) ? Compat.Borner(rayon, 0.0, TailleLayoutMax) : 0.0;

    /// <summary>
    /// Épaisseur de bordure sûre : chaque côté non fini ou
    /// négatif -> 0, fini borné à 10000 (même borne que
    /// BadgeHelper.CoteBordureSur : une bordure légitime fait
    /// quelques px ; 1e308 additionné des deux côtés donne
    /// +Infini au layout, que Measure rejette).
    /// </summary>
    internal static Thickness EpaisseurBordureSure(Thickness epaisseur)
    {
        return new Thickness(
            CoteBordureSur(epaisseur.Left), CoteBordureSur(epaisseur.Top),
            CoteBordureSur(epaisseur.Right), CoteBordureSur(epaisseur.Bottom));
    }

    private static double CoteBordureSur(double cote)
        => Compat.EstFini(cote) ? Compat.Borner(cote, 0.0, 10000.0) : 0.0;

    /// <summary>
    /// Égalité gardée détectant les levées (push 144,
    /// UIA-11) : même référence = égal sans appeler
    /// l'override consommateur (parité Equals statique,
    /// qui court-circuite aussi la référence — un Equals
    /// hostile qui lève même sur lui-même ne fausse pas
    /// l'identité), sinon Equals statique gardé : un
    /// Equals hôte qui lève vaut « pas égal » et pose
    /// leve (l'appelant sait qu'un hostile est impliqué).
    /// Point d'entrée unique des comparaisons d'items
    /// consommateurs : quand l'override lève, le premier
    /// cadre librairie sur la pile est BornesSecurite
    /// (compteur FILET-CACHE « gardé »).
    /// </summary>
    internal static bool EgalSurDetecte(object? a, object? b, out bool leve)
    {
        leve = false;
        DiagEgalSurAppels++;
        if (ReferenceEquals(a, b)) return true;
        try
        {
            return Equals(a, b);
        }
        catch
        {
            leve = true;
            DiagEgalSurLeves++;
            return false;
        }
    }

    // Compteurs diag journal-seul (piège Lent 146) : voir
    // UiaHelper.DiagInerteBalayages (HelpersInternes.cs).
    internal static long DiagEgalSurAppels;
    internal static long DiagEgalSurLeves;

    /// <summary>
    /// Égalité gardée pour les boucles de recherche d'index : un
    /// Equals hôte qui lève (item venu de données) vaut « pas
    /// égal » au lieu de planter la recherche. La sémantique
    /// normale (Equals statique, nulls gérés) est inchangée.
    /// Délègue à EgalSurDetecte (une seule implémentation).
    /// </summary>
    internal static bool EgalSur(object? a, object? b)
        => EgalSurDetecte(a, b, out _);

    /// <summary>
    /// Purge un cache de chemins quand il atteint le seuil : les
    /// caches statiques de résolution (segments, propriétés,
    /// indexeurs) retenaient chaque chaîne distincte pour la vie
    /// du processus. Purger ne change aucun résultat (un cache
    /// vide se reconstruit), seulement la mémoire.
    /// </summary>
    internal static void PurgerSiPlein<TKey, TValue>(
        ConcurrentDictionary<TKey, TValue> cache, int seuil)
        where TKey : notnull
    {
        if (cache.Count >= seuil) cache.Clear();
    }
}

/// <summary>
/// Garde de sélection des Selector custom (FUZZ-03, T2
/// 2026-12-06) : les coercitions natives de Selector
/// (CoerceSelectedItem/Index/Value, sources WPF) lisent
/// SelectedIndex (référence différée -> Items.IndexOf ->
/// Equals consommateur), appellent Items.Contains/IndexOf et
/// déclenchent SelectJustThisItem -> SelectionChange.End ->
/// CreateDeltaSelectionChange -> ItemSetIsSelected ->
/// ContainerFromItem (EqualsEx sur l'item cherché) et
/// Object.Equals(SelectedValue, désirée) : un item dont
/// Equals lève fait partir l'exception vers le Dispatcher
/// (crash FUZZ-03 au détachement : GetLocalValueEnumerator
/// évalue la référence différée). Cette garde remplace les
/// trois coercitions (métadonnées recopiées, callback natif
/// conservé par Merge) : recherches par référence puis
/// Equals gardé détectant les levées, jamais de lecture de
/// SelectedIndex différé. Quand un hostile est impliqué
/// (valeur, cible, stockage, différés, ou Equals qui lève
/// sur un conteneur réalisé), la sélection est appliquée
/// par contournement : fenêtre SelectionChange.Begin sans
/// End natif, IsSelected posés par index, stockage natif
/// reconstruit par Clear+Add (jamais Remove/IndexOf),
/// entrées DP réécrites directement (aucun Object.Equals
/// de comparaison DP sur l'ancienne valeur hostile),
/// notification manuelle, Cleanup sans End, puis
/// OnSelectionChanged levé avec les deltas par référence.
/// Le chemin sain garde le natif intact. Critère Samuel
/// 2026-12-06 22:57 : aucune exception d'objet hostile ne
/// doit atteindre le Dispatcher.
/// </summary>
// FUZZ-03 (runs CI 11/12) : la vue native appelle
// Contains/IndexOf sur la source pendant le layout
// (ItemsControl.IsHostForItemContainer -> List.Contains
// -> Equals hostile lève au Dispatcher pendant VSP
// Measure). ListeSure garde chaque égalité (référence
// d'abord, Equals gardé throw=false) : aucun Equals
// consommateur ne peut lever pendant le layout. Modes :
// silencieuse (mutations + Refresh explicite, caches
// ComboBox) ou notifiante (suggestions, vues ItemsSource).
internal sealed class ListeSure : System.Collections.IList,
    System.Collections.Generic.IEnumerable<object?>,
    System.Collections.Specialized.INotifyCollectionChanged,
    System.ComponentModel.INotifyPropertyChanged
{
    private readonly List<object?> _fond = new();
    private readonly bool _silencieuse;

    internal ListeSure(bool silencieuse) => _silencieuse = silencieuse;

    public event System.Collections.Specialized.NotifyCollectionChangedEventHandler? CollectionChanged;
    public event System.ComponentModel.PropertyChangedEventHandler? PropertyChanged;

    public int Count => _fond.Count;
    public bool IsReadOnly => false;
    public bool IsFixedSize => false;
    public bool IsSynchronized => false;
    public object SyncRoot => this;

    public object? this[int index]
    {
        get => _fond[index];
        set
        {
            object? ancien = _fond[index];
            _fond[index] = value;
            Lever(new System.Collections.Specialized.NotifyCollectionChangedEventArgs(
                System.Collections.Specialized.NotifyCollectionChangedAction.Replace, value, ancien, index));
        }
    }

    private void Lever(System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        if (_silencieuse) return;
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(nameof(Count)));
        PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs("Item[]"));
        CollectionChanged?.Invoke(this, e);
    }

    // Égalité sûre élément-d'abord (parité List<T>) :
    // routée par BornesSecurite.EgalSur (push 144,
    // UIA-11) — référence d'abord, Equals statique
    // élément-d'abord gardé (throw = faux) : dispatch
    // et résultats identiques à l'ancien appel direct.
    private static bool EgalElement(object? element, object? cherche)
        => BornesSecurite.EgalSur(element, cherche);

    public int IndexOf(object? value)
    {
        for (int i = 0; i < _fond.Count; i++)
            if (EgalElement(_fond[i], value)) return i;
        return -1;
    }

    public bool Contains(object? value) => IndexOf(value) >= 0;

    public int Add(object? value)
    {
        _fond.Add(value);
        int index = _fond.Count - 1;
        Lever(new System.Collections.Specialized.NotifyCollectionChangedEventArgs(
            System.Collections.Specialized.NotifyCollectionChangedAction.Add, value, index));
        return index;
    }

    internal void AddRange(System.Collections.IEnumerable valeurs)
    {
        foreach (object? valeur in valeurs) _fond.Add(valeur);
        Lever(new System.Collections.Specialized.NotifyCollectionChangedEventArgs(
            System.Collections.Specialized.NotifyCollectionChangedAction.Reset));
    }

    internal void InsertRange(int index, System.Collections.IEnumerable valeurs)
    {
        var copie = new List<object?>();
        foreach (object? valeur in valeurs) copie.Add(valeur);
        _fond.InsertRange(index, copie);
        Lever(new System.Collections.Specialized.NotifyCollectionChangedEventArgs(
            System.Collections.Specialized.NotifyCollectionChangedAction.Reset));
    }

    internal void RemoveRange(int index, int compte)
    {
        _fond.RemoveRange(index, compte);
        Lever(new System.Collections.Specialized.NotifyCollectionChangedEventArgs(
            System.Collections.Specialized.NotifyCollectionChangedAction.Reset));
    }

    internal List<object?> GetRange(int index, int compte) => _fond.GetRange(index, compte);

    public void Insert(int index, object? value)
    {
        _fond.Insert(index, value);
        Lever(new System.Collections.Specialized.NotifyCollectionChangedEventArgs(
            System.Collections.Specialized.NotifyCollectionChangedAction.Add, value, index));
    }

    public void Remove(object? value)
    {
        int index = IndexOf(value);
        if (index >= 0) RemoveAt(index);
    }

    public void RemoveAt(int index)
    {
        object? ancien = _fond[index];
        _fond.RemoveAt(index);
        Lever(new System.Collections.Specialized.NotifyCollectionChangedEventArgs(
            System.Collections.Specialized.NotifyCollectionChangedAction.Remove, ancien, index));
    }

    public void Clear()
    {
        if (_fond.Count == 0) return;
        _fond.Clear();
        Lever(new System.Collections.Specialized.NotifyCollectionChangedEventArgs(
            System.Collections.Specialized.NotifyCollectionChangedAction.Reset));
    }

    internal void Reconstruire(System.Collections.IEnumerable valeurs)
    {
        _fond.Clear();
        foreach (object? valeur in valeurs) _fond.Add(valeur);
        Lever(new System.Collections.Specialized.NotifyCollectionChangedEventArgs(
            System.Collections.Specialized.NotifyCollectionChangedAction.Reset));
    }

    public void CopyTo(Array array, int index)
    {
        for (int i = 0; i < _fond.Count; i++) array.SetValue(_fond[i], index + i);
    }

    public System.Collections.IEnumerator GetEnumerator() =>
        new List<object?>(_fond).GetEnumerator();

    System.Collections.Generic.IEnumerator<object?> System.Collections.Generic.IEnumerable<object?>.GetEnumerator() =>
        new List<object?>(_fond).GetEnumerator();
}

internal static class SelectionSelectorGarde
{
    private sealed class Etat
    {
        // Cache item -> index par identité de référence
        // (VAL-09 : IndexReference balayait les 50 000
        // items pour chaque premier d'EstImplique, à
        // chaque End natif — O(sélection × items) par
        // ajout SelectedItems). Invalidé à chaque
        // OnItemsChanged (PreparerItemsChanged).
        public Dictionary<object, int>? CacheIndexReference;
        public bool PoseEnCours;
        public bool HandlersRemplaces;
        public bool ConteneursEnAttente;
        // Fenêtre SelectionChange laissée active après une
        // coercition : le notify natif post-coercition de SetValue
        // (OnSelectedIndex/ ItemChanged -> SelectJustThisItem -> End
        // -> UpdateSelectedItems, table transitoire au comparateur
        // natif) ne doit pas ré-exécuter Equals/GetHashCode hostile
        // hors de notre Begin.
        public bool DiffereActif;
    }

    // Compteurs diag journal-seul (piège L4B-04 v2 segmenté,
    // 2026-12-10) : appels coercitions gardées, itérations
    // EstImplique (balayage ContainerFromIndex par item),
    // balayages IndexReference/IndexEgal, accès VueSure
    // (IndexOf/Contains/énumérations/GetItemAt) — lus par
    // réflexion par le piège harnais ; aucun effet observable.
    internal static long DiagCoercionIndexAppels;
    internal static long DiagCoercionItemAppels;
    internal static long DiagCoercionValeurAppels;
    internal static long DiagEstImpliqueAppels;
    internal static long DiagEstImpliqueIterations;
    internal static long DiagIndexReferenceAppels;
    internal static long DiagIndexReferenceBalayages;
    internal static long DiagVueIndexOfAppels;
    internal static long DiagVueIndexOfBalayages;
    internal static long DiagVueEnumerations;
    internal static long DiagVueGetItemAtAppels;
    internal static long DiagVueCountAppels;

    private static readonly ConditionalWeakTable<Selector, Etat> Etats = new();
    private static readonly ConditionalWeakTable<ItemContainerGenerator, Selector> Generateurs = new();
    private static readonly ConditionalWeakTable<ItemCollection, Selector> Collections = new();

    private static readonly FieldInfo? ChampStockage =
        typeof(Selector).GetField("_selectedItems", BindingFlags.NonPublic | BindingFlags.Instance);
    private static readonly PropertyInfo? PropChangement =
        typeof(Selector).GetProperty("SelectionChange", BindingFlags.NonPublic | BindingFlags.Instance);
    private static readonly FieldInfo? ChampValeurs =
        typeof(DependencyObject).GetField("_effectiveValues", BindingFlags.NonPublic | BindingFlags.Instance);
    // GlobalIndex est une propriété PUBLIQUE de
    // DependencyProperty (sources WPF) : la sonde
    // NonPublic historique rendait null, EcrireEntree
    // échouait toujours et PoserIndex retombait sur
    // SetCurrentValue — qui ne colle pas sur une
    // entrée différée native (journal 60 :
    // poserIndex(2) par SetCurrentValue, relu=-1 ;
    // les poses sur entrée concrète/absente collent,
    // relu=0). L'écriture d'entrée ci-dessous
    // matérialise l'entier et efface le flag différé.
    private static int IndexGlobal(DependencyProperty dp) => dp.GlobalIndex;
    private static readonly MethodInfo? MethodeNotify = TrouverMethodeNotify();
    // R-01/R-03/R-04 : _clearingContainer (parité
    // NotifyIsSelectedChanged), OnLayoutUpdated natif
    // (AdjustNewContainers), type ItemInfo du stockage natif.
    private static readonly FieldInfo? ChampClearing =
        typeof(Selector).GetField("_clearingContainer", BindingFlags.NonPublic | BindingFlags.Instance);
    private static readonly MethodInfo? MethodeLayoutUpdatedNatif =
        typeof(Selector).GetMethod("OnLayoutUpdated", BindingFlags.NonPublic | BindingFlags.Instance);
    private static readonly Type? TypeItemInfo =
        typeof(ItemsControl).GetNestedType("ItemInfo", BindingFlags.NonPublic);
    private static readonly PropertyInfo? PropItemInfoItem =
        TypeItemInfo?.GetProperty("Item", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
    private static readonly PropertyInfo? PropItemInfoContainer =
        TypeItemInfo?.GetProperty("Container", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
    private static readonly PropertyInfo? PropItemInfoIndex =
        TypeItemInfo?.GetProperty("Index", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);

    private static MethodInfo? TrouverMethodeNotify()
    {
        foreach (MethodInfo m in typeof(DependencyObject).GetMethods(
            BindingFlags.NonPublic | BindingFlags.Instance))
        {
            if (m.Name == "NotifyPropertyChange" && m.GetParameters().Length == 1)
                return m;
        }
        return null;
    }

    private static Etat EtatPour(Selector s) => Etats.GetValue(s, _ => new Etat());

    /// <summary>Remplace les coercitions SelectedItem/Index/Value du type (appelé des constructeurs statiques ListBoxCustom/TabControlCustom).</summary>
    internal static void AppliquerCoercitions(Type type)
    {
        // Remplacer par appel : OverrideMetadata lève
        // TypeMetadataAlreadyRegistered quand les métadonnées du
        // type sont déjà enregistrées (AddOwner de
        // CoercerHeriteeAvec pour ItemsSource) — un échec ne doit
        // pas empêcher les autres coercitions. ItemsSource : la
        // composition vit dans CoercerHeriteeAvec (CoerceItemsSource
        // chaînée après CoercerContenu) ; ici, Remplacer ne réussit
        // que sans enregistrement préalable (ListeSuggestions).
        try { Remplacer(type, Selector.SelectedItemProperty, CoerceSelectedItem); } catch { /* filet OnItemsChanged */ }
        try { Remplacer(type, Selector.SelectedIndexProperty, CoerceSelectedIndex); } catch { /* filet OnItemsChanged */ }
        try { Remplacer(type, Selector.SelectedValueProperty, CoerceSelectedValue); } catch { /* filet OnItemsChanged */ }
        try { Remplacer(type, ItemsControl.ItemsSourceProperty, CoerceItemsSource); } catch { /* composition CoercerHeriteeAvec */ }
    }

    private static void Remplacer(Type type, DependencyProperty dp, CoerceValueCallback coercition)
    {
        PropertyMetadata meta = dp.GetMetadata(type);
        if (meta is FrameworkPropertyMetadata fpm)
        {
            dp.OverrideMetadata(type, new FrameworkPropertyMetadata(
                fpm.DefaultValue, FreezableHelper.LireFlags(fpm), null,
                coercition, fpm.IsAnimationProhibited, fpm.DefaultUpdateSourceTrigger));
        }
        else
        {
            dp.OverrideMetadata(type, new PropertyMetadata(meta.DefaultValue, null, coercition));
        }
    }

    // FUZZ-03 : enveloppe la source consommateur dans
    // une ListeSure synchronisée, affichée par une
    // VueSure (voir ci-dessous) — le natif ne voit que
    // la VueSure (Contains/IndexOf gardés).
    // Déviation documentée : la valeur effective
    // d'ItemsSource est la VueSure (vue sur la
    // ListeSure notifiante) ; les mutations de la
    // collection consommateur sont reflétées
    // (INotifyCollectionChanged, abonnement faible),
    // les mutations via la ListeSure ne remontent pas
    // (le consommateur mute sa collection).
    private sealed class SourceSure : System.Windows.IWeakEventListener
    {
        internal readonly ListeSure Vue = new(silencieuse: false);
        internal readonly VueSure VueAffichee;
        internal readonly System.Collections.IEnumerable Source;
        private readonly System.Collections.IEnumerable _source;

        internal SourceSure(System.Collections.IEnumerable source)
        {
            _source = source;
            Source = source;
            Reconstruire();
            VueAffichee = new VueSure(Vue);
            if (source is System.Collections.Specialized.INotifyCollectionChanged notifiante)
                System.Windows.WeakEventManager<System.Collections.Specialized.INotifyCollectionChanged, System.Collections.Specialized.NotifyCollectionChangedEventArgs>
                    .AddHandler(notifiante, nameof(System.Collections.Specialized.INotifyCollectionChanged.CollectionChanged), SurChangement);
        }

        private void SurChangement(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
            => Reconstruire();

        private void Reconstruire()
        {
            try { Vue.Reconstruire(_source); }
            catch { Vue.Reconstruire(Array.Empty<object>()); }
        }

        public bool ReceiveWeakEvent(Type managerType, object sender, EventArgs e)
        {
            Reconstruire();
            return true;
        }
    }

    // FUZZ-03 it.4 : vue sûre. Le Refresh de SetCollectionView
    // (OnItemsSourceChanged natif) ajuste la devise par
    // ListCollectionView. InternalIndexOf -> List.IndexOf ->
    // Equals consommateur (pile journal 33, R-04/R-09) AVANT
    // tout OnItemsChanged : ni la devise avant-premier ni une
    // réparation post-source ne peuvent intercepter ce chemin,
    // et InternalIndexOf n'est pas virtuel sur
    // ListCollectionView (CS0506). VueSure est donc une
    // CollectionView maison sur la ListeSure : instantané
    // reconstruit sans aucun Equals/GetHashCode consommateur
    // (filtre et tri gardés), devise restaurée par POSITION
    // (jamais par IndexOf d'item : le Refresh natif ne peut plus
    // lever sur un item hostile), IndexOf/ Contains par identité
    // de référence d'abord puis Equals gardé élément-d'abord
    // (parité List.IndexOf, jamais levant). Déviations
    // documentées : devise suit l'item par IndexSure gardé
    // (parité AdjustCurrency natif), repli position bornée sur
    // retrait ; groupement non supporté sur cette vue (les vues
    // consommateur groupées/triées/filtrées passent par la
    // branche ICollectionView de la coercition, qui les
    // préserve) ; prédicat de filtre ou getter de tri qui lève :
    // item exclu / clé nulle (le natif propage).
    private sealed class VueSure : CollectionView
    {
        private readonly ListeSure _liste;
        private List<object?> _instantane = new();

        // Compteurs de réentrance Refresh (it.9, mort dure
        // L4B-06/VAL-42, journaux 37-38 : StackOverflow
        // 0xC00000FD sans exception journalisée, chemin
        // ComboBox éditable frappe/filtre/Entrée sur
        // VueSure). Journalisés par les marqueurs d'étapes
        // des scénarios (DiagVueSure) : une réentrance
        // Refresh>0 au journal 39 prouve le cycle
        // Refresh<->Reset ; 0 l'écarte et les marqueurs
        // nomment la phase de mort.
        private static int _compteurRefresh;
        private static int _profondeurRefresh;
        private static int _profondeurMaxRefresh;
        private static int _reentrancesRefresh;
        private static int _rejeuxRefresh;
        private static int _abandonsRefresh;

        internal static string DiagCompteurs()
            => $"refresh={_compteurRefresh} profondeurMax={_profondeurMaxRefresh} "
               + $"reentrances={_reentrancesRefresh} rejeux={_rejeuxRefresh} abandons={_abandonsRefresh}";

        // Passthrough vivant : sans filtre ni tri, la vue EST la
        // liste source — Count, indexeur et IndexOf lisent la
        // ListeSure vivante (O(1) par Add, aucun Refresh par Add).
        // La ListCollectionView native servait le compte vivant
        // liste fermée (InternalList mutée en place) ; l'instantané
        // VueSure restait périmé à 0 après 10 000 Add liste fermée
        // (Refresh différé par RafraichirVueDediee). Sûreté : liste
        // fermée, le Popup n'est jamais mesuré
        // (Popup.MeasureOverride rend zéro) — un écart
        // carte-générateur/compte vivant est inoffensif ; à
        // l'ouverture, le Refresh (Reset) réinitialise le générateur
        // avant la première mesure. La seule source silencieuse est
        // le cache ComboBox (synchronisation devise désactivée) ;
        // les sources consommatrices notifient (Refresh synchrone
        // via ProcessCollectionChanged).
        private bool PassthroughVivant
        {
            get
            {
                try
                {
                    if (Filter != null) return false;
                    SortDescriptionCollection? tris = SortDescriptions;
                    return tris == null || tris.Count == 0;
                }
                catch { return false; }
            }
        }

        internal VueSure(ListeSure liste) : base(liste)
        {
            _liste = liste;
            _descriptionsGroupe.CollectionChanged += SurDescriptionsGroupeChangees;
            // VAL-09 : VueSure remplace la vue par défaut
            // (une vue consommateur ICollectionView est
            // préservée telle quelle, jamais enveloppée) —
            // la marquer vue par défaut rétablit la
            // parité native de synchronisation devise
            // (Single + vue par défaut = pas de sync ; la
            // devise ne pilote plus la sélection au Reset).
            try
            {
                typeof(CollectionView).GetProperty("IsDefaultView",
                    BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(this, true);
            }
            catch { /* Propriété absente : le recalcul du bit sync couvre. */ }
            ReconstruireInstantane();
            // Devise initiale cohérente (parité vue par
            // défaut : premier item, ou avant-premier si
            // vide) sans aucun IndexOf d'item.
            try { MoveCurrentToPosition(Count > 0 ? 0 : -1); }
            catch { /* Le Refresh de SetCollectionView établira la devise. */ }
        }

        public override bool CanSort => true;

        public override bool CanFilter => true;

        // Groupement gardé : la vue native groupe par
        // PropertyGroupDescription -> PropertyPathWorker ->
        // TypeDescriptor.NodeFor, qui hache l'instance (Hashtable) —
        // un item GetHashCode hostile lève pendant PrepareGroups,
        // avant tout code librairie quand le groupement est posé sur
        // la vue par défaut native. VueSure groupe elle-même :
        // descriptions assainies (DescriptionGroupeGardee résout par
        // réflexion sur le Type, jamais de hachage d'instance),
        // groupes reconstruits à chaque passe Refresh dans l'ordre
        // de première occurrence (parité
        // CollectionViewGroupRoot.AddToSubgroups).
        public override bool CanGroup => true;

        // Journal-seulement : dernier état de reconstruction des
        // groupes, lu par réflexion par les scénarios
        // (DIAG-UIA11-G3).
        internal static string DiagGroupes = "aucun";
        internal static int DiagGroupesPasses;

        // UIA-11 : CollectionView.GroupDescriptions de base rend
        // toujours null (doc Microsoft : la CollectionView de base
        // ne supporte pas le groupement, ListCollectionView la
        // redéfinit) — sans override, ReconstruireGroupes lisait
        // null à chaque passe et Groups restait vide malgré
        // CanGroup. Collection propre, comme ListCollectionView :
        // tout changement reconstruit les groupes par Refresh
        // (coalescence de réentrance incluse,
        // AssainirDescriptionsGroupe remplace les descriptions
        // pendant la passe).
        private readonly ObservableCollection<GroupDescription> _descriptionsGroupe = new();

        public override ObservableCollection<GroupDescription> GroupDescriptions
            => _descriptionsGroupe;

        // THR-06 : Refresh coalescé renvoyé sur le Dispatcher
        // de l'application quand la mutation vient d'un
        // thread d'arrière-plan (RefreshOrDefer hors thread
        // touchait la vue et ses auditeurs UI).
        private int _refreshGroupeEnAttente;

        private void SurDescriptionsGroupeChangees(object? sender,
            System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            System.Windows.Threading.Dispatcher? dispatcher =
                Application.Current?.Dispatcher;
            if (dispatcher != null && !dispatcher.CheckAccess())
            {
                if (System.Threading.Interlocked.Exchange(
                        ref _refreshGroupeEnAttente, 1) != 0) return;
                try
                {
                    dispatcher.BeginInvoke(new Action(() =>
                    {
                        System.Threading.Interlocked.Exchange(
                            ref _refreshGroupeEnAttente, 0);
                        try { RefreshOrDefer(); }
                        catch { /* Refresh au mieux */ }
                    }));
                }
                catch
                {
                    System.Threading.Interlocked.Exchange(
                        ref _refreshGroupeEnAttente, 0);
                }
                return;
            }
            try { RefreshOrDefer(); }
            catch { /* Refresh au mieux : la prochaine passe reconstruira. */ }
        }

        private readonly ObservableCollection<object> _groupes = new();
        private ReadOnlyObservableCollection<object>? _groupesLecture;
        private bool _groupementActif;

        // Parité ListCollectionView : Groups null sans
        // groupement actif — PrepareGrouping du générateur
        // retombe alors sur la vue (items), là où une
        // collection vide non null basculerait en mode
        // groupes avec zéro conteneur (liste blanche sous
        // GroupStyle sans descriptions).
        public override ReadOnlyObservableCollection<object> Groups
            => _groupementActif
                ? (_groupesLecture ??= new ReadOnlyObservableCollection<object>(_groupes))
                : null!;

        // Aucun IsGrouping à poser : CollectionView n'en
        // expose pas (métadonnées de l'assembly de
        // référence : IsGrouping est protected sur
        // ListCollectionView seulement) — le générateur
        // bascule en mode groupes sur Groups non vide,
        // servi par l'override ci-dessus.
        private void PoserGroupementActif(bool actif)
            => _groupementActif = actif;

        private sealed class GroupeSure : CollectionViewGroup
        {
            private readonly bool _dernierNiveau;

            internal GroupeSure(object? nom, List<object> enfants, int compte, bool dernierNiveau)
                : base(nom!)
            {
                foreach (object enfant in enfants) ProtectedItems.Add(enfant);
                ProtectedItemCount = compte;
                _dernierNiveau = dernierNiveau;
            }

            public override bool IsBottomLevel => _dernierNiveau;
        }

        private static bool NomsEgaux(GroupDescription description, object? a, object? b)
        {
            try { return description.NamesMatch(a!, b!); }
            catch
            {
                // Repli routé par BornesSecurite : même référence = égal
                // (l'ancien repli ReferenceEquals après levée donnait aussi
                // vrai, y compris Equals levant sur lui-même), un seul null
                // ou levée sur références distinctes = faux, sinon
                // a.Equals(b) élément-d'abord.
                return BornesSecurite.EgalSur(a, b);
            }
        }

        private List<object> ConstruireGroupes(
            IReadOnlyList<object?> items, int niveau,
            System.Collections.ObjectModel.ObservableCollection<GroupDescription> descriptions)
        {
            var resultat = new List<object>();
            if (niveau >= descriptions.Count)
            {
                foreach (object? item in items) resultat.Add(item!);
                return resultat;
            }
            GroupDescription description = descriptions[niveau];
            var noms = new List<object?>();
            var paquets = new List<List<object?>>();
            foreach (object? item in items)
            {
                object? nom;
                try { nom = description.GroupNameFromItem(item!, niveau, Culture); }
                catch { nom = null; }
                int index = -1;
                for (int i = 0; i < noms.Count; i++)
                    if (NomsEgaux(description, noms[i], nom)) { index = i; break; }
                if (index < 0)
                {
                    noms.Add(nom);
                    paquets.Add(new List<object?>());
                    index = noms.Count - 1;
                }
                paquets[index].Add(item);
            }
            for (int i = 0; i < noms.Count; i++)
            {
                List<object> enfants = ConstruireGroupes(paquets[i], niveau + 1, descriptions);
                resultat.Add(new GroupeSure(noms[i], enfants, paquets[i].Count,
                    niveau == descriptions.Count - 1));
            }
            return resultat;
        }

        private void ReconstruireGroupes()
        {
            System.Collections.ObjectModel.ObservableCollection<GroupDescription>? descriptions = null;
            string? nomExceptionGetter = null;
            try { descriptions = GroupDescriptions; }
            catch (Exception exDescriptions)
            {
                // Journal-seulement : nommer l'exception du
                // getter sans écraser le reste de l'état.
                nomExceptionGetter = exDescriptions.GetType().Name;
            }
            DiagGroupes = "descriptions=" + (descriptions?.Count.ToString() ?? "null")
                + (nomExceptionGetter != null ? " getter=" + nomExceptionGetter : "")
                + " instantane=" + _instantane.Count + " passe=" + (++DiagGroupesPasses);
            if (descriptions == null || descriptions.Count == 0)
            {
                if (_groupementActif || _groupes.Count > 0)
                {
                    _groupes.Clear();
                    PoserGroupementActif(false);
                }
                return;
            }
            AssainirDescriptionsGroupe(descriptions);
            List<object> construits = ConstruireGroupes(_instantane, 0, descriptions);
            DiagGroupes = "descriptions=" + descriptions.Count
                + " instantane=" + _instantane.Count
                + " construits=" + construits.Count;
            _groupes.Clear();
            foreach (object groupe in construits) _groupes.Add(groupe);
            PoserGroupementActif(true);
        }

        public override int Count
        {
            get { DiagVueCountAppels++; return PassthroughVivant ? _liste.Count : _instantane.Count; }
        }

        public override object GetItemAt(int index)
        {
            DiagVueGetItemAtAppels++;
            if (PassthroughVivant)
            {
                if (index < 0 || index >= _liste.Count)
                    throw new ArgumentOutOfRangeException(nameof(index));
                return _liste[index]!;
            }
            if (index < 0 || index >= _instantane.Count)
                throw new ArgumentOutOfRangeException(nameof(index));
            return _instantane[index]!;
        }

        public override bool Contains(object item) => IndexSure(item) >= 0;

        public override int IndexOf(object item) => IndexSure(item);

        protected override IEnumerator GetEnumerator()
        {
            DiagVueEnumerations++;
            // Copie dans les deux modes : une mutation
            // pendant l'énumération (génération de
            // conteneurs) ne doit jamais lever.
            if (PassthroughVivant)
            {
                var copie = new List<object?>(_liste.Count);
                foreach (object? item in _liste) copie.Add(item);
                return copie.GetEnumerator();
            }
            return new List<object?>(_instantane).GetEnumerator();
        }

        private int IndexSure(object item)
        {
            DiagVueIndexOfAppels++;
            // Lecture par la surface vivante (passthrough
            // ou instantané) : IndexOf/Contains suivent
            // Count/GetItemAt dans les deux modes.
            int compte = Count;
            for (int i = 0; i < compte; i++)
            {
                DiagVueIndexOfBalayages++;
                if (ReferenceEquals(GetItemAt(i), item)) return i;
            }
            if (item == null) return -1;
            for (int i = 0; i < compte; i++)
            {
                DiagVueIndexOfBalayages++;
                object? candidat = GetItemAt(i);
                if (candidat == null) continue;
                // Routé par BornesSecurite : Equals statique
                // candidat-d'abord gardé (throw = pas égal) — même dispatch
                // que l'ancien candidat.Equals(item) direct.
                if (BornesSecurite.EgalSur(candidat, item)) return i;
            }
            return -1;
        }

        protected override void ProcessCollectionChanged(
            System.Collections.Specialized.NotifyCollectionChangedEventArgs args)
            => RefreshOrDefer();

        protected override void RefreshOverride()
        {
            // Coalescence de réentrance : le Reset levé en fin de passe
            // est synchrone — un handler qui rappelle Refresh
            // (ItemCollection. RefreshOverride délègue à
            // _collectionView. Refresh() quand NeedsRefresh, sources
            // WPF) ré-entrait RefreshOverride sans borne (signature
            // StackOverflow des journaux 37-38). La passe réentrante est
            // différée en rejeu unique après la passe externe : la
            // reconstruction relit source/Filtre/tri à chaque passe, le
            // rejeu converge sur l'état final ; au-delà de 3 rejeux
            // chaînés, la demande est abandonnée (état déjà reconstruit
            // sur l'état courant, compteur journalisé). Sans réentrance,
            // aucun comportement change.
            _compteurRefresh++;
            _profondeurRefresh++;
            if (_profondeurRefresh > _profondeurMaxRefresh)
                _profondeurMaxRefresh = _profondeurRefresh;
            if (_profondeurRefresh > 1)
            {
                _reentrancesRefresh++;
                _refreshEnAttente = true;
                _profondeurRefresh--;
                return;
            }
            try
            {
                RefreshPasse();
                int rejeux = 0;
                while (_refreshEnAttente)
                {
                    _refreshEnAttente = false;
                    if (rejeux >= 3)
                    {
                        _abandonsRefresh++;
                        break;
                    }
                    rejeux++;
                    _rejeuxRefresh++;
                    RefreshPasse();
                }
            }
            finally
            {
                _profondeurRefresh--;
            }
        }

        private bool _refreshEnAttente;

        private void RefreshPasse()
        {
            int position = CurrentPosition;
            bool avantPremier = IsCurrentBeforeFirst;
            bool apresDernier = IsCurrentAfterLast;
            object? itemCourant = CurrentItem;
            ReconstruireInstantane();
            // Groupes reconstruits sur l'instantané frais,
            // avant le Reset : le générateur lit Groups
            // pendant la réparation des conteneurs.
            try { ReconstruireGroupes(); }
            catch (Exception exGroupes)
            {
                // Journal 70 : groupesVue=0 sans cause — nommer l'exception.
                DiagGroupes = "exception=" + exGroupes.GetType().Name;
            }
            if (Count == 0 || avantPremier)
                MoveCurrentToPosition(-1);
            else if (apresDernier)
                MoveCurrentToPosition(Count);
            else
            {
                // Devise suit l'item (parité
                // ListCollectionView.AdjustCurrency,
                // it.5) : IndexSure (référence puis
                // Equals gardé) ne lève jamais ; repli
                // position bornée si l'item a disparu.
                // La devise par position seule décalait
                // la surbrillance des suggestions quand
                // un Selector synchronisé suit la devise.
                int indexItem = itemCourant != null ? IndexSure(itemCourant) : -1;
                MoveCurrentToPosition(indexItem >= 0
                    ? indexItem
                    : Compat.Borner(position, 0, Count - 1));
            }
            // Notification Reset : le RefreshOverride de base lève
            // OnCollectionChanged(Reset) après l'ajustement de devise —
            // sans elle, ItemCollection/Selector ne réparent ni
            // conteneurs ni stockage (SelectedItem périmé sous le même
            // index).
            OnCollectionChanged(new System.Collections.Specialized.NotifyCollectionChangedEventArgs(
                System.Collections.Specialized.NotifyCollectionChangedAction.Reset));
        }

        private void ReconstruireInstantane()
        {
            var items = new List<object?>();
            try
            {
                foreach (object? item in _liste) items.Add(item);
            }
            catch { /* Liste illisible : instantané partiel, le Refresh suivant réessaiera. */ }

            Predicate<object>? filtre = null;
            try { filtre = Filter; }
            catch { /* Filtre illisible : aucun filtrage. */ }
            if (filtre != null)
            {
                var gardes = new List<object?>(items.Count);
                foreach (object? item in items)
                {
                    bool garde;
                    try { garde = item != null && filtre(item); }
                    catch { garde = false; }
                    if (garde) gardes.Add(item);
                }
                items = gardes;
            }

            SortDescriptionCollection? tris = null;
            try { tris = SortDescriptions; }
            catch { /* Tris illisibles : ordre source. */ }
            if (tris != null && tris.Count > 0)
                items = Trier(items, tris);

            _instantane = items;
        }

        // Tri stable gardé : clés par réflexion gardée
        // (getter qui lève ou propriété absente = clé
        // nulle), comparaison gardée (CompareTo hostile
        // = égalité), départage par index d'origine.
        private static List<object?> Trier(List<object?> items, SortDescriptionCollection tris)
        {
            var decores = new List<(object? Item, int Index, object?[] Cles)>(items.Count);
            for (int i = 0; i < items.Count; i++)
            {
                object? item = items[i];
                var cles = new object?[tris.Count];
                for (int k = 0; k < tris.Count; k++)
                {
                    string? propriete = tris[k].PropertyName;
                    if (item == null || string.IsNullOrEmpty(propriete))
                    {
                        cles[k] = item;
                        continue;
                    }
                    try
                    {
                        PropertyInfo? info = item.GetType().GetProperty(propriete);
                        cles[k] = info?.GetValue(item);
                    }
                    catch { cles[k] = null; }
                }
                decores.Add((item, i, cles));
            }
            decores.Sort((a, b) =>
            {
                for (int k = 0; k < tris.Count; k++)
                {
                    int cmp;
                    try { cmp = System.Collections.Comparer.Default.Compare(a.Cles[k], b.Cles[k]); }
                    catch { cmp = 0; }
                    if (cmp != 0)
                        return tris[k].Direction == ListSortDirection.Descending ? -cmp : cmp;
                }
                return a.Index.CompareTo(b.Index);
            });
            var resultat = new List<object?>(items.Count);
            foreach ((object? item, _, _) in decores) resultat.Add(item);
            return resultat;
        }
    }

    private static readonly ConditionalWeakTable<Selector, VueSure> VuesSures = new();

    /// <summary>
    /// Vue sûre dédiée sur une ListeSure interne (ComboBox,
    /// R-08, journal 36) : la ListCollectionView native
    /// hache les items (PrepareLocalArray construit sa
    /// carte de hachage dès que le premier item a un
    /// GetHashCode fiable ; InternalIndexOf/AdjustCurrency
    /// hachent ensuite l'item cherché) — après retrait de
    /// l'item hostile sélectionné dropdown ouvert, le
    /// premier item devient bénin, la carte s'active et
    /// Refresh lève InvalidOperationException dans
    /// l'ajustement de devise, avant le Reset : la
    /// réparation post-Refresh et la résolution du
    /// ComboBox n'étaient jamais atteintes (sélection
    /// périmée des deux côtés, journal 36). VueSure ne
    /// hache jamais (IndexSure : référence d'abord, Equals
    /// gardé élément-d'abord) et restaure la devise sans
    /// IndexOf natif : le Refresh aboutit, le Reset passe
    /// par la réconciliation gardée.
    /// </summary>
    internal static CollectionView CreerVueSure(ListeSure liste) => new VueSure(liste);

    // Diagnostic journal-seulement : compteurs de réentrance
    // Refresh de VueSure, lus par les marqueurs d'étapes
    // L4B-06/VAL-42.
    internal static string DiagVueSure() => VueSure.DiagCompteurs();

    // Description de groupe gardée : remplace
    // PropertyGroupDescription, dont GroupNameFromItem passe par
    // PropertyPathWorker ->
    // TypeDescriptor.GetProperties(instance) -> NodeFor ->
    // Hashtable[instance] (hachage de l'instance, GetHashCode
    // hostile levant pendant PrepareGroups). Ici : réflexion sur
    // le Type (aucun hachage d'instance), getter gardé,
    // convertisseur gardé, nom de groupe ramené à string/null
    // (NamesMatch ne compare alors que des chaînes). Propriété
    // absente ou getter levant : groupe null, comme le natif sur
    // chemin non résolu.
    private sealed class DescriptionGroupeGardee : GroupDescription
    {
        private readonly string? _propriete;
        private readonly System.Windows.Data.IValueConverter? _convertisseur;

        internal DescriptionGroupeGardee(PropertyGroupDescription source)
        {
            _propriete = source.PropertyName;
            _convertisseur = source.Converter;
        }

        public override object GroupNameFromItem(object item, int level, CultureInfo culture)
        {
            object? valeur = null;
            try
            {
                if (item != null && !string.IsNullOrEmpty(_propriete))
                {
                    PropertyInfo? info = item.GetType().GetProperty(_propriete);
                    valeur = info?.GetValue(item);
                }
                else
                {
                    valeur = item;
                }
            }
            catch { valeur = null; }
            if (_convertisseur != null)
            {
                try
                {
                    valeur = _convertisseur.Convert(valeur, typeof(object), null, culture);
                }
                catch { /* Convertisseur hostile : valeur brute conservée. */ }
            }
            if (valeur == null || valeur is string) return valeur!;
            try { return valeur.ToString() ?? string.Empty; }
            catch { return string.Empty; }
        }
    }

    private static void AssainirDescriptionsGroupe(
        System.Collections.ObjectModel.ObservableCollection<GroupDescription> descriptions)
    {
        for (int i = 0; i < descriptions.Count; i++)
        {
            if (descriptions[i] is PropertyGroupDescription propriete)
            {
                try { descriptions[i] = new DescriptionGroupeGardee(propriete); }
                catch { /* Remplacement au mieux : Refresh gardé couvre la suite. */ }
            }
        }
    }

    // Vue consommateur (ICollectionView groupée/triée/
    // filtrée) : préservée telle quelle (groupement et
    // mise en forme consommateur intacts), devise
    // neutralisée avant le Refresh de SetCollectionView
    // si un item hostile y figure. Preuve embarquée :
    // notre propre Refresh doit réussir ici, avant le
    // chemin natif ; sinon repli sur l'enveloppement
    // VueSure (groupement perdu, jamais de throw).
    private static bool NeutraliserVueConsommateur(ICollectionView vue)
    {
        try
        {
            bool hostile = false;
            int compteur = 0;
            foreach (object? item in vue)
            {
                if (TypeHostileSelection(item)) { hostile = true; break; }
                if (++compteur >= 100000) break;
            }
            if (!hostile) return true;
            if (vue is not CollectionView cv) return false;
            // Groupement consommateur assaini avant notre Refresh de
            // preuve : une PropertyGroupDescription sur item hostile
            // hacherait l'instance dans PrepareGroups.
            try { AssainirDescriptionsGroupe(cv.GroupDescriptions); }
            catch { /* Descriptions illisibles : la preuve Refresh tranchera. */ }
            try
            {
                cv.MoveCurrentToPosition(-1);
                cv.Refresh();
                return true;
            }
            catch { /* Forçage des champs devise ci-dessous. */ }
            try
            {
                typeof(CollectionView).GetField("_currentItem",
                    BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(cv, null);
                typeof(CollectionView).GetField("_currentPosition",
                    BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(cv, -1);
                cv.Refresh();
                return true;
            }
            catch { return false; }
        }
        catch { return false; }
    }

    private static readonly ConditionalWeakTable<Selector, SourceSure> SourcesSures = new();

    internal static object? CoerceItemsSource(DependencyObject d, object? baseValue)
    {
        if (d is not Selector s) return baseValue;
        if (baseValue == null || baseValue is VueSure) return baseValue;
        if (baseValue is ListeSure liste)
        {
            // ListeSure interne (suggestions) : même vue
            // sûre, sans double enveloppement.
            if (VuesSures.TryGetValue(s, out VueSure? vueExistante)
                && ReferenceEquals(vueExistante.SourceCollection, liste))
                return vueExistante;
            var vue = new VueSure(liste);
            VuesSures.AddOrUpdate(s, vue);
            InstallerStockagesSurs(s);
            return vue;
        }
        if (baseValue is ICollectionView vueConsommateur)
        {
            if (NeutraliserVueConsommateur(vueConsommateur))
            {
                InstallerStockagesSurs(s);
                return baseValue;
            }
            // Repli : enveloppement VueSure ci-dessous.
        }
        if (baseValue is not System.Collections.IEnumerable source) return baseValue;
        if (SourcesSures.TryGetValue(s, out SourceSure? existante)
            && ReferenceEquals(existante.Source, baseValue))
        {
            return existante.VueAffichee;
        }
        var sure = new SourceSure(source);
        SourcesSures.AddOrUpdate(s, sure);
        InstallerStockagesSurs(s);
        return sure.VueAffichee;
    }

    // Consomme la fenêtre différée (voir Etat.DiffereActif) :
    // vrai si un changement natif étranger est actif (pose
    // imbriquée dans un End natif : valeur acceptée telle
    // quelle, parité CoerceSelectedValue natif).
    private static bool ChangementEtrangerActif(Selector s)
    {
        Etat etat = EtatPour(s);
        if (etat.DiffereActif)
        {
            etat.DiffereActif = false;
            NettoyerChangement(s);
            return false;
        }
        return ChangementActif(s);
    }

    // Arme la fenêtre différée après une application par
    // coercition : SelectionChange reste actif le temps du
    // notify synchrone de SetValue (OnSelectedIndex/Item
    // Changed retournent sur IsActive), nettoyé au prochain
    // tour Dispatcher ou consommé par la pose suivante.
    private static void ActiverFenetreDifferee(Selector s)
    {
        try
        {
            Etat etat = EtatPour(s);
            if (!CommencerChangement(s, out _)) return;
            etat.DiffereActif = true;
            s.Dispatcher.BeginInvoke(new Action(() =>
            {
                if (etat.DiffereActif)
                {
                    etat.DiffereActif = false;
                    NettoyerChangement(s);
                }
            }));
        }
        catch { /* Fenêtre au mieux : le filet Dispatcher reste. */ }
    }


    // DIAG v3 écriture SelectedIndex (journal 59 :
    // famille AK-01/L4D-02/UIA-11 inchangée, local=
    // UnsetValue, interne correct — le point
    // d'écriture/résolution n'est pas prouvé par les
    // sources : UpdatePublicSelectionProperties natif
    // écrit une DeferredSelectedIndexReference
    // (SetCurrentDeferredValue) quand l'entrée non
    // différée contredit le stockage, la résolution
    // rend InternalSelectedIndex, la coercition
    // native laisse passer les non-int — aucun de ces
    // maillons ne rend -1 sur les valeurs du journal
    // 59). Piège journal-seulement : chaque coercition
    // SelectedIndex, chaque matérialisation et chaque
    // pose d'index sont journalisés avec ordre
    // temporel, et DiagEcritureIndex dump l'entrée DP
    // brute (_value/_baseValue/_valueSource/différé)
    // pour nommer qui écrit, qui efface, et si la
    // résolution différée ou la coercition à la
    // lecture rend -1. Aucun comportement changé.
    private static readonly ConditionalWeakTable<Selector, List<string>> JournauxEcriture = new();
    private static int _compteurEcriture;

    private static void JournaliserEcriture(Selector s, string texte)
    {
        try
        {
            List<string> journal = JournauxEcriture.GetValue(s, _ => new List<string>());
            journal.Add($"#{++_compteurEcriture} {texte}");
            if (journal.Count > 24) journal.RemoveRange(0, journal.Count - 24);
        }
        catch { /* Piège au mieux. */ }
    }

    private static string FormaterValeurDiag(object? valeur)
    {
        if (valeur == null) return "null";
        if (valeur == DependencyProperty.UnsetValue) return "UnsetValue";
        try { return $"{valeur.GetType().Name}:{valeur}"; }
        catch { return valeur.GetType().Name; }
    }

    /// <summary>DIAG v3 : entrée DP SelectedIndex brute + journal d'écriture ordonné.</summary>
    internal static string DiagEcritureIndex(Selector s)
    {
        try
        {
            string entree = "absente";
            int? global = IndexGlobal(Selector.SelectedIndexProperty);
            if (ChampValeurs?.GetValue(s) is Array entrees && global.HasValue)
            {
                foreach (object? e in entrees)
                {
                    if (e == null) continue;
                    Type typeE = e.GetType();
                    object? idx = typeE.GetField("_propertyIndex",
                        BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(e);
                    if (idx == null || Convert.ToInt32(idx) != global.Value) continue;
                    object? valeur = typeE.GetField("_value",
                        BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(e);
                    object? baseValeur = typeE.GetField("_baseValue",
                        BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(e);
                    object? source = typeE.GetField("_source",
                        BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(e);
                    object? differe = typeE.GetProperty("IsDeferredReference",
                        BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance)?.GetValue(e);
                    object? coerced = typeE.GetProperty("IsCoerced",
                        BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance)?.GetValue(e);
                    entree = $"valeur={FormaterValeurDiag(valeur)} base={FormaterValeurDiag(baseValeur)} "
                        + $"source={source} differe={differe} coerced={coerced}";
                    break;
                }
            }
            string journal = JournauxEcriture.TryGetValue(s, out List<string>? lignes)
                ? string.Join(" ; ", lignes) : "";
            return $"ecriture[global={(global.HasValue ? global.Value.ToString() : "introuvable")} "
                + $"entree={entree}] journal=[{journal}]";
        }
        catch { return "ecriture[illisible]"; }
    }

    private static object? CoerceSelectedItem(DependencyObject d, object? baseValue)
    {
        DiagCoercionItemAppels++;
        if (d is not Selector s) return baseValue;
        if (EtatPour(s).PoseEnCours || ChangementEtrangerActif(s)) return baseValue;
        if (baseValue == null)
        {
            if (!EstImplique(s, null, null)) return null;
            AppliquerSelection(s, new List<object?>(), propager: true);
            ActiverFenetreDifferee(s);
            return null;
        }
        int index = IndexEgal(s, baseValue, out bool leve);
        if (index < 0)
        {
            if (!leve && !EstImplique(s, baseValue, null))
                return DependencyProperty.UnsetValue;
            AppliquerSelection(s, new List<object?>(), propager: true);
            ActiverFenetreDifferee(s);
            return null;
        }
        object? cible = ItemAIndex(s, index, out bool ok);
        if (!ok) return DependencyProperty.UnsetValue;
        if (!leve && !EstImplique(s, baseValue, cible)) return baseValue;
        // Instance de la collection (R-01, parité native :
        // CreateDelta résout l'info non résolue sur
        // l'instance de Items, UpdatePublicSelectionProperties
        // repose SelectedItem sur InternalSelectedItem).
        AppliquerSelection(s, new List<object?> { cible }, propager: true);
        ActiverFenetreDifferee(s);
        return cible;
    }

    private static object? CoerceSelectedIndex(DependencyObject d, object? baseValue)
    {
        DiagCoercionIndexAppels++;
        if (d is not Selector s) return baseValue;
        object? resultat = CoerceSelectedIndexInterne(s, baseValue);
        JournaliserEcriture(s,
            $"coerce base={FormaterValeurDiag(baseValue)} -> {FormaterValeurDiag(resultat)} "
            + $"pose={EtatPour(s).PoseEnCours} actif={ChangementActif(s)}");
        return resultat;
    }

    private static object? CoerceSelectedIndexInterne(Selector s, object? baseValue)
    {
        if (EtatPour(s).PoseEnCours || ChangementEtrangerActif(s)) return baseValue;
        // Référence différée native (DeferredSelected-
        // IndexReference, posée par UpdatePublicSelection-
        // Properties via SetCurrentDeferredValue) : le
        // moteur passe la référence elle-même à la
        // coercition (coerceWithDeferredReference, sources
        // DependencyObject/DeferredReference) ; la
        // coercition native la laisse passer telle quelle
        // (non-int -> retour valeur). Notre cast échouait
        // -> UnsetValue -> entrée effacée -> SelectedIndex
        // public figé au défaut -1 malgré une sélection
        // interne correcte (journal 58 : interne=2,
        // local=UnsetValue, entrée absente ; famille
        // L4D-02/UIA-11/AK-01). Passthrough : l'entrée
        // différée est stockée, MaterialiserIndex la
        // matérialise ensuite par identité.
        if (baseValue is not int index)
            return baseValue ?? DependencyProperty.UnsetValue;
        int compte = CompteItems(s);
        if (compte < 0) return DependencyProperty.UnsetValue;
        if (index < -1 || index >= compte)
        {
            if (!EstImplique(s, null, null)) return DependencyProperty.UnsetValue;
            AppliquerSelection(s, new List<object?>(), propager: true);
            ActiverFenetreDifferee(s);
            return -1;
        }
        if (index == -1)
        {
            if (!EstImplique(s, null, null)) return -1;
            AppliquerSelection(s, new List<object?>(), propager: true);
            ActiverFenetreDifferee(s);
            return -1;
        }
        object? cible = ItemAIndex(s, index, out bool ok);
        if (!ok) return DependencyProperty.UnsetValue;
        if (!EstImplique(s, null, cible)) return index;
        AppliquerSelection(s, new List<object?> { cible }, propager: true,
            valeurForcee: null, poserValeur: false, indexDemande: index);
        ActiverFenetreDifferee(s);
        return index;
    }

    private static object? CoerceSelectedValue(DependencyObject d, object? baseValue)
    {
        DiagCoercionValeurAppels++;
        if (d is not Selector s) return baseValue;
        if (EtatPour(s).PoseEnCours || ChangementEtrangerActif(s)) return baseValue;
        int compte = CompteItems(s);
        if (compte <= 0) return baseValue;
        int index = TrouverIndexParValeur(s, baseValue, out bool leve);
        if (index < 0)
        {
            if (!leve && !EstImplique(s, baseValue, null))
            {
                try { s.SetCurrentValue(Selector.SelectedIndexProperty, -1); }
                catch { /* Le retour null ci-dessous efface la valeur. */ }
                return null;
            }
            AppliquerSelection(s, new List<object?>(), propager: true,
                valeurForcee: null, poserValeur: true);
            ActiverFenetreDifferee(s);
            return null;
        }
        object? cible = ItemAIndex(s, index, out bool ok);
        if (!ok) return baseValue;
        if (!leve && !EstImplique(s, baseValue, cible))
        {
            try { s.SetCurrentValue(Selector.SelectedIndexProperty, index); }
            catch { /* La coercition d'index contournera si besoin. */ }
            return baseValue;
        }
        AppliquerSelection(s, new List<object?> { cible }, propager: true,
            valeurForcee: baseValue, poserValeur: true, indexDemande: index);
        ActiverFenetreDifferee(s);
        return baseValue;
    }

    // ---- Lectures gardées (aucune ne compare par Equals natif) ----

    private static int CompteItems(Selector s)
    {
        try { return s.Items.Count; }
        catch { return -1; }
    }

    private static object? ItemAIndex(Selector s, int index, out bool ok)
    {
        try { ok = true; return s.Items[index]; }
        catch { ok = false; return null; }
    }

    private static bool ContientReference(List<object?> liste, object? item)
    {
        foreach (object? candidat in liste)
            if (ReferenceEquals(candidat, item)) return true;
        return false;
    }

    private static int IndexReference(Selector s, object? item)
    {
        DiagIndexReferenceAppels++;
        if (item == null) return -1;
        Etat etat = EtatPour(s);
        Dictionary<object, int> cache = etat.CacheIndexReference ??=
            new Dictionary<object, int>(Compat.ComparateurReference);
        if (cache.TryGetValue(item, out int enCache))
        {
            // Validation O(1) : l'index en cache désigne
            // toujours l'item par référence (mutation
            // silencieuse d'une liste non notifiante).
            object? aIndex = ItemAIndex(s, enCache, out bool okCache);
            if (okCache && ReferenceEquals(aIndex, item)) return enCache;
            cache.Remove(item);
        }
        int compte = CompteItems(s);
        if (compte < 0) return -1;
        for (int i = 0; i < compte; i++)
        {
            DiagIndexReferenceBalayages++;
            object? candidat = ItemAIndex(s, i, out bool ok);
            if (ok && ReferenceEquals(candidat, item))
            {
                cache[item] = i;
                return i;
            }
        }
        return -1;
    }

    // Délègue à BornesSecurite.EgalSurDetecte : même contrat
    // (référence d'abord, Equals statique gardé, leve posé sur
    // levée) — le premier cadre librairie sur la pile d'un
    // Equals hostile devient BornesSecurite, reconnu « gardé ».
    // Pas de court-circuit TypeHostileSelection : un hostile
    // sélectif par valeur peut lever contre la sentinelle de
    // sonde mais rendre vrai sur une paire égale distincte —
    // court-circuiter changerait le verdict et leve.
    private static bool EgalDetecte(object? a, object? b, out bool leve)
        => BornesSecurite.EgalSurDetecte(a, b, out leve);

    private static int IndexEgal(Selector s, object? item, out bool leve)
    {
        leve = false;
        int parReference = IndexReference(s, item);
        if (parReference >= 0) return parReference;
        int compte = CompteItems(s);
        if (compte < 0) return -1;
        for (int i = 0; i < compte; i++)
        {
            object? candidat = ItemAIndex(s, i, out bool ok);
            if (!ok) continue;
            // Bidirectionnel (R-02) : le natif compare
            // élément-d'abord (EqualsEx/IndexOf) et
            // chercheur-d'abord (ItemInfo.Equals) ; un
            // Equals asymétrique qui lève dans un seul sens
            // doit être détecté dans les deux.
            if (EgalDetecte(candidat, item, out bool l1)) return i;
            leve |= l1;
            if (EgalDetecte(item, candidat, out bool l2)) return i;
            leve |= l2;
        }
        return -1;
    }

    /// <summary>Vrai si l'item peut lever dans un chemin natif de sélection (Equals ou GetHashCode hostile, R-02).</summary>
    private static bool ItemHostileSelection(object? item)
        => UiaHelper.ItemEqualsHostile(item) || UiaHelper.HashHostile(item);

    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, bool>
        VerdictsTypeHostile = new();

    // Verdict hostile par type (scan de collection) : une
    // sonde par type suffit à nommer les types Equals/
    // GetHashCode levants (ObjetHostile, HashHostileSeul) ;
    // un hostile sélectif par valeur (asymétrique) reste
    // attrapé par la détection leve des comparaisons
    // stockées et par le filet base->réparation.
    private static bool TypeHostileSelection(object? item)
    {
        if (item == null) return false;
        Type type = item.GetType();
        if (VerdictsTypeHostile.TryGetValue(type, out bool verdict)) return verdict;
        bool hostile = ItemHostileSelection(item);
        VerdictsTypeHostile[type] = hostile;
        return hostile;
    }

    // Déballe un stockage natif InternalSelectedItemsStorage :
    // _list est une List<ItemInfo> (sources WPF), chaque entrée
    // porte l'item dans ItemInfo.Item (R-01 : lire liste[i]
    // comme item rendait des ItemInfo).
    private static List<object?>? LireItemsStockage(object? stockage)
    {
        if (stockage == null) return null;
        FieldInfo? champListe = stockage.GetType().GetField(
            "_list", BindingFlags.NonPublic | BindingFlags.Instance);
        if (champListe?.GetValue(stockage) is not IList liste) return null;
        var resultat = new List<object?>();
        for (int i = 0; i < liste.Count; i++)
        {
            object? entree;
            try { entree = liste[i]; }
            catch { continue; }
            if (entree == null) continue;
            if (TypeItemInfo != null && TypeItemInfo.IsInstanceOfType(entree))
            {
                try { resultat.Add(PropItemInfoItem?.GetValue(entree)); }
                catch { /* Entrée illisible : ignorée. */ }
            }
            else
            {
                resultat.Add(entree);
            }
        }
        return resultat;
    }

    private static List<object?> LireStockage(Selector s)
    {
        var resultat = new List<object?>();
        try
        {
            List<object?>? items = LireItemsStockage(ChampStockage?.GetValue(s));
            if (items != null) return items;
        }
        catch { /* Repli ci-dessous. */ }
        try
        {
            if (s is ListBox liste)
            {
                IList selection = liste.SelectedItems;
                for (int i = 0; i < selection.Count; i++)
                {
                    try { resultat.Add(selection[i]); }
                    catch { /* Entrée illisible : ignorée. */ }
                }
                return resultat;
            }
        }
        catch { /* Repli ci-dessous. */ }
        try
        {
            object? selectionne = s.SelectedItem;
            if (selectionne != null) resultat.Add(selectionne);
        }
        catch { /* Stockage illisible : liste vide. */ }
        return resultat;
    }

    private static List<object?> LireDiffere(Selector s)
    {
        try
        {
            object? changement = PropChangement?.GetValue(s);
            if (changement == null) return new List<object?>();
            FieldInfo? champ = changement.GetType().GetField(
                "_toDeferSelect", BindingFlags.NonPublic | BindingFlags.Instance);
            // _toDeferSelect est aussi un
            // InternalSelectedItemsStorage (ItemInfo, R-01).
            return LireItemsStockage(champ?.GetValue(changement)) ?? new List<object?>();
        }
        catch { return new List<object?>(); }
    }

    /// <summary>Vrai si un chemin natif de sélection peut appeler un Equals/GetHashCode/getter hostile (voir résumé de classe).</summary>
    internal static bool EstImplique(Selector s, object? valeur, object? cible)
    {
        DiagEstImpliqueAppels++;
        try
        {
            if (ItemHostileSelection(valeur)) return true;
            if (ItemHostileSelection(cible)) return true;
            List<object?> stockage = LireStockage(s);
            foreach (object? o in stockage)
                if (ItemHostileSelection(o)) return true;
            List<object?> differe = LireDiffere(s);
            foreach (object? o in differe)
                if (ItemHostileSelection(o)) return true;
            int compte = CompteItems(s);
            if (compte < 0) return true;
            var premiers = new List<object?>();
            var dejaVus = new HashSet<object>(Compat.ComparateurReference);
            void AjouterPremier(object? o)
            {
                if (o != null && dejaVus.Add(o)) premiers.Add(o);
            }
            AjouterPremier(valeur);
            AjouterPremier(cible);
            foreach (object? o in stockage) AjouterPremier(o);
            foreach (object? o in differe) AjouterPremier(o);
            DiagEstImpliqueIterations += compte;
            for (int i = 0; i < compte; i++)
            {
                bool realise;
                try { realise = s.ItemContainerGenerator.ContainerFromIndex(i) != null; }
                catch { realise = false; }
                if (!realise) continue;
                object? candidat = ItemAIndex(s, i, out bool ok);
                if (!ok) continue;
                // Le candidat réalisé lui-même (R-02) : un
                // hostile sélectif élément-d'abord ou
                // hash-hostile lève dans IndexOf/_set natifs
                // même s'il n'est ni valeur, ni cible, ni
                // sélectionné.
                if (ItemHostileSelection(candidat)) return true;
                foreach (object? premier in premiers)
                {
                    EgalDetecte(candidat, premier, out bool leve1);
                    if (leve1) return true;
                    EgalDetecte(premier, candidat, out bool leve2);
                    if (leve2) return true;
                }
            }
            string? chemin = null;
            try { chemin = s.SelectedValuePath; }
            catch { /* Chemin illisible : pas de danger prouvé. */ }
            if (!string.IsNullOrEmpty(chemin) && cible != null
                && cible is IEnumerable && cible is not IList
                && !ListBoxCustom.EssayerResoudreValeurBadge(cible, chemin, out _))
                return true;
            return false;
        }
        catch { return true; }
    }

    private static bool ComparerValeurs(object? a, object? b, out bool leve)
    {
        leve = false;
        if (EgalDetecte(a, b, out leve)) return true;
        if (a == null || b == null) return false;
        try
        {
            TypeConverter convertisseur = TypeDescriptor.GetConverter(b.GetType());
            if (convertisseur.CanConvertFrom(a.GetType()))
            {
                object? converti = convertisseur.ConvertFrom(a);
                if (EgalDetecte(converti, b, out bool l2)) { leve |= l2; return true; }
                leve |= l2;
            }
        }
        catch { /* Conversion refusée : pas égal. */ }
        try
        {
            object? converti = Convert.ChangeType(a, b.GetType(), CultureInfo.InvariantCulture);
            if (EgalDetecte(converti, b, out bool l3)) { leve |= l3; return true; }
            leve |= l3;
        }
        catch { /* Conversion refusée : pas égal. */ }
        return false;
    }

    private static int TrouverIndexParValeur(Selector s, object? valeur, out bool leve)
    {
        leve = false;
        int compte = CompteItems(s);
        if (compte <= 0) return -1;
        string? chemin = null;
        try { chemin = s.SelectedValuePath; }
        catch { /* Chemin illisible : traité vide. */ }
        if (string.IsNullOrEmpty(chemin))
        {
            int parReference = IndexReference(s, valeur);
            if (parReference >= 0) return parReference;
            for (int i = 0; i < compte; i++)
            {
                object? candidat = ItemAIndex(s, i, out bool ok);
                if (!ok) continue;
                object? valeurCandidate = candidat;
                if (candidat is System.Xml.XmlNode noeud)
                {
                    try { valeurCandidate = noeud.InnerText; }
                    catch { valeurCandidate = null; }
                }
                if (ComparerValeurs(valeur, valeurCandidate, out bool l)) return i;
                leve |= l;
            }
            return -1;
        }
        for (int i = 0; i < compte; i++)
        {
            object? candidat = ItemAIndex(s, i, out bool ok);
            if (!ok) continue;
            if (ListBoxCustom.EssayerResoudreValeurBadge(candidat, chemin, out object? resolue))
            {
                if (ComparerValeurs(valeur, resolue, out bool l)) return i;
                leve |= l;
            }
            else if (candidat is IEnumerable && candidat is not IList)
            {
                leve = true;
            }
        }
        return -1;
    }

    private static object? ResoudreValeurSelection(Selector s, object? item, out bool ok)
    {
        ok = true;
        string? chemin = null;
        try { chemin = s.SelectedValuePath; }
        catch { /* Chemin illisible : traité vide. */ }
        if (string.IsNullOrEmpty(chemin)) return item;
        if (item == null) return null;
        if (ListBoxCustom.EssayerResoudreValeurBadge(item, chemin, out object? resolue))
            return resolue;
        ok = false;
        return null;
    }

    // ---- Fenêtre SelectionChange (Begin/Cleanup sans End natif) ----

    private static bool ChangementActif(Selector s)
    {
        try
        {
            object? changement = PropChangement?.GetValue(s);
            if (changement == null) return false;
            PropertyInfo? prop = changement.GetType().GetProperty(
                "IsActive", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
            return prop?.GetValue(changement) is true;
        }
        catch { return false; }
    }

    private static bool CommencerChangement(Selector s, out bool parNous)
    {
        parNous = false;
        if (ChangementActif(s)) return true;
        try
        {
            object? changement = PropChangement?.GetValue(s);
            if (changement == null) return false;
            MethodInfo? begin = changement.GetType().GetMethod(
                "Begin", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
            if (begin == null) return false;
            begin.Invoke(changement, null);
            parNous = ChangementActif(s);
            return parNous;
        }
        catch { return false; }
    }

    private static void NettoyerChangement(Selector s)
    {
        try
        {
            object? changement = PropChangement?.GetValue(s);
            MethodInfo? cleanup = changement?.GetType().GetMethod(
                "Cleanup", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
            cleanup?.Invoke(changement, null);
        }
        catch { /* Au mieux : la fenêtre native se refermera à son End. */ }
    }


    // ---- Application par contournement ----

    private static List<object?> Dedupliquer(List<object?> source)
    {
        var resultat = new List<object?>();
        foreach (object? item in source)
            if (!ContientReference(resultat, item)) resultat.Add(item);
        return resultat;
    }

    private static int IndexPourMaterialisation(Selector s, List<object?> cibles)
    {
        if (cibles.Count == 0) return -1;
        int parReference = IndexReference(s, cibles[0]);
        if (parReference >= 0) return parReference;
        return IndexEgal(s, cibles[0], out _);
    }

    // Occurrence sélectionnée d'un doublon : la matérialisation
    // par premier-match effondrait une sélection posée sur la 2e
    // occurrence (même référence « a » internée ou « Deux »
    // doublon) vers la 1re. Ordre de résolution : index préféré
    // (demande explicite ou entrée concrète) s'il désigne la
    // cible par référence ; occurrence du conteneur IsSelected
    // dont le DataContext est la cible (même garde
    // anti-recyclage que VerifierSelection) ; premier-match
    // existant.
    private static int IndexOccurrenceConteneur(Selector s, object? cible)
    {
        int compte = CompteItems(s);
        if (compte < 0) return -1;
        object? enNettoyage = null;
        try { enNettoyage = ChampClearing?.GetValue(s); }
        catch { /* Champ illisible : pas d'exclusion. */ }
        for (int i = 0; i < compte; i++)
        {
            DependencyObject? conteneur;
            try { conteneur = s.ItemContainerGenerator.ContainerFromIndex(i); }
            catch { continue; }
            if (conteneur == null || ReferenceEquals(conteneur, enNettoyage)) continue;
            bool selectionne;
            try { selectionne = Selector.GetIsSelected(conteneur); }
            catch { continue; }
            if (!selectionne) continue;
            object? item = ItemAIndex(s, i, out bool ok);
            if (!ok || !ReferenceEquals(item, cible)) continue;
            object? contexte = (conteneur as FrameworkElement)?.DataContext;
            if (ReferenceEquals(contexte, item)) return i;
        }
        return -1;
    }

    private static int IndexPourMaterialisationOccurrence(
        Selector s, List<object?> cibles, int indexPrefere)
    {
        if (cibles.Count == 0) return -1;
        if (indexPrefere >= 0)
        {
            object? aPrefere = ItemAIndex(s, indexPrefere, out bool ok);
            if (ok && ReferenceEquals(aPrefere, cibles[0])) return indexPrefere;
        }
        int parConteneur = IndexOccurrenceConteneur(s, cibles[0]);
        if (parConteneur >= 0) return parConteneur;
        return IndexPourMaterialisation(s, cibles);
    }

    /// <summary>Applique une sélection sans End natif (voir résumé de classe). propager : les exceptions de handlers SelectionChanged remontent (poses directes, parité native) ; faux = réparations layout/collection, avalées après réparation.</summary>
    internal static bool AppliquerSelection(Selector s, List<object?> ciblesBrutes, bool propager)
        => AppliquerSelection(s, ciblesBrutes, propager, null, false);

    private static bool AppliquerSelection(
        Selector s, List<object?> ciblesBrutes, bool propager,
        object? valeurForcee, bool poserValeur, int indexDemande = -1)
    {
        Etat etat = EtatPour(s);
        if (etat.PoseEnCours) return false;
        if (etat.DiffereActif)
        {
            etat.DiffereActif = false;
            NettoyerChangement(s);
        }
        InstallerStockagesSurs(s);
        etat.PoseEnCours = true;
        Exception? erreur = null;
        try
        {
            List<object?> cibles = Dedupliquer(ciblesBrutes);
            if (s is ListBox listeMode && listeMode.SelectionMode == SelectionMode.Single
                && cibles.Count > 1)
                cibles = cibles.GetRange(0, 1);
            if (s is TabControl && cibles.Count > 1)
                cibles = cibles.GetRange(0, 1);
            List<object?> anciens = LireStockage(s);
            int entreeActuelle = LireEntreeInt(s, Selector.SelectedIndexProperty, out int actuelEntree)
                ? actuelEntree : -1;
            int ancienIndex = IndexPourMaterialisationOccurrence(s, anciens, entreeActuelle);
            var ajouts = new List<object?>();
            var retraits = new List<object?>();
            foreach (object? c in cibles)
                if (!ContientReference(anciens, c)) ajouts.Add(c);
            foreach (object? a in anciens)
                if (!ContientReference(cibles, a)) retraits.Add(a);
            CommencerChangement(s, out bool parNous);
            try
            {
                foreach (object? r in retraits) PoserIsSelectedParIndex(s, r, false);
                foreach (object? c in cibles)
                    PoserIsSelectedParIndex(s, c, true,
                        cibles.Count > 0 && ReferenceEquals(c, cibles[0]) ? indexDemande : -1);
                ReconstruireStockage(s, cibles);
                SynchroniserSelectionUtilisateur(s, cibles);
                object? premier = cibles.Count > 0 ? cibles[0] : null;
                PoserItem(s, premier);
                int index = IndexPourMaterialisationOccurrence(s, cibles, indexDemande);
                PoserIndex(s, index, ancienIndex);
                if (poserValeur) PoserValeur(s, valeurForcee);
                else ReparerValeurInterne(s, cibles);
                SynchroniserDevise(s, index);
            }
            finally
            {
                if (parNous) NettoyerChangement(s);
            }
            if (ajouts.Count > 0 || retraits.Count > 0)
            {
                try { LeverSelectionChanged(s, retraits, ajouts); }
                catch (Exception ex) { erreur = ex; }
            }
            try { MaterialiserIndexInterne(s); }
            catch { /* Matérialisation au mieux. */ }
        }
        catch (Exception ex)
        {
            erreur ??= ex;
        }
        finally
        {
            etat.PoseEnCours = false;
        }
        if (erreur != null && propager) throw erreur;
        return erreur == null;
    }

    internal static bool AjouterSelection(Selector s, object? item)
    {
        // Sélection unique (ListBox Single, TabControl) :
        // ajouter = remplacer (la troncature d'AppliquerSelection
        // garderait l'ancien premier, R-01).
        if (s is TabControl || (s is ListBox liste && liste.SelectionMode == SelectionMode.Single))
            return AppliquerSelection(s, new List<object?> { item }, propager: false);
        List<object?> cibles = LireStockage(s);
        if (!ContientReference(cibles, item)) cibles.Add(item);
        return AppliquerSelection(s, cibles, propager: false);
    }

    internal static bool RetirerSelection(Selector s, object? item)
    {
        var cibles = new List<object?>();
        foreach (object? candidat in LireStockage(s))
            if (!ReferenceEquals(candidat, item)) cibles.Add(candidat);
        return AppliquerSelection(s, cibles, propager: false);
    }

    private static void PoserIsSelectedParIndex(Selector s, object? item, bool valeur, int indexPrefere = -1)
    {
        try
        {
            int index = -1;
            if (indexPrefere >= 0)
            {
                object? aPrefere = ItemAIndex(s, indexPrefere, out bool okPrefere);
                if (okPrefere && ReferenceEquals(aPrefere, item)) index = indexPrefere;
            }
            // Occurrence : sans index préféré, le conteneur déjà
            // IsSelected de la cible est l'occurrence sélectionnée —
            // poser false sur le premier match laissait le conteneur de
            // la 2e occurrence IsSelected (résurrection par
            // VerifierSelection), poser true y est un no-op correct.
            if (index < 0) index = IndexOccurrenceConteneur(s, item);
            if (index < 0) index = IndexReference(s, item);
            if (index < 0) index = IndexEgal(s, item, out _);
            if (index < 0) return;
            DependencyObject? conteneur = s.ItemContainerGenerator.ContainerFromIndex(index);
            if (conteneur == null) return;
            // Pose no-op évitée : réécrire IsSelected à la
            // même valeur depuis LayoutUpdated invalide la
            // mesure du conteneur et peut entretenir un
            // cycle layout/rendu (famine Background).
            try { if (Selector.GetIsSelected(conteneur) == valeur) return; }
            catch { /* Lecture illisible : poser comme avant. */ }
            try { Selector.SetIsSelected(conteneur, valeur); }
            catch { /* Notify hostile : le stockage reconstruit fait foi. */ }
        }
        catch { /* Conteneur illisible : stockage reconstruit quand même. */ }
    }

    // ---- Stockage natif sûr ----
    // Le stockage natif InternalSelectedItemsStorage hache
    // ItemInfo (Item.GetHashCode) et compare ItemInfo.Equals
    // (EqualsEx) dans son Dictionary _set : un item hostile
    // (Equals/GetHashCode qui lèvent, ObjetHostile) fait
    // lever Contains/Add/Remove natifs (R-04 pose source,
    // R-09 sélection par index, End après retrait). On
    // remplace _set par un Dictionary au comparateur émis
    // qui reproduit ItemInfo.Equals(that, matchUnresolved:
    // false) avec Equals gardé (référence d'abord, throw =
    // faux) et GetHashCode gardé (throw = hachage
    // d'identité) : aucun code consommateur ne lève plus
    // dans un chemin de stockage natif, et la déduplication
    // bénigne (hash/Equals cohérents) est inchangée.
    private static object? _comparateurSur;
    private static object? _comparateurSurNonResolu;
    private static Type? _typeDictionnaireSur;
    private static bool _comparateurTente;
    private static FieldInfo? _champEgaliteStockage;
    private static bool _champEgaliteCherche;

    private static object? ComparateurSur()
    {
        ComparateursSurs();
        return _comparateurSur;
    }

    private static object? ComparateurSurNonResolu()
    {
        ComparateursSurs();
        return _comparateurSurNonResolu;
    }

    // Deux instances du comparateur sûr : le stockage natif
    // porte son comparateur dans le champ _equalityComparer, pas
    // seulement dans le Dictionary _set — la copie
    // ApplyCanSelectMultiple (_toUnselect = new
    // Storage(_selectedItems)) hérite du champ, et
    // Remove/Contains/IndexInList passent par lui. Poser le seul
    // Dictionary laissait le champ natif (GetHashCode hostile
    // dans Dictionary.FindValue, pile journal 35). Le natif
    // distingue deux modes : MatchExplicitEqualityComparer
    // (matchUnresolved faux, _selectedItems) et
    // MatchUnresolvedEqualityComparer (vrai, fenêtre
    // SelectionChange) — seule différence : Key contre
    // Unresolved vaut vrai. Les deux modes sont émis (champ
    // d'instance MatchNonResolu) pour garder la parité native
    // sur les chemins liste.
    private static void ComparateursSurs()
    {
        if (_comparateurTente) return;
        _comparateurTente = true;
        try
        {
            if (TypeItemInfo == null || PropItemInfoItem == null
                || PropItemInfoContainer == null || PropItemInfoIndex == null)
                return;
            object? Sentinelle(string fragment)
            {
                foreach (FieldInfo f in TypeItemInfo!.GetFields(
                    BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static))
                {
                    if (f.Name.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0)
                        return f.GetValue(null);
                }
                return null;
            }
            object? sentCle = Sentinelle("Key");
            object? sentNonResolu = Sentinelle("Unresolved");
            object? sentRetire = Sentinelle("Removed");
            object? sentSentinelle = Sentinelle("Sentinel");
            if (sentCle == null || sentNonResolu == null
                || sentRetire == null || sentSentinelle == null)
                return;

            Type iface = typeof(IEqualityComparer<>).MakeGenericType(TypeItemInfo);
            AssemblyBuilder asm = AssemblyBuilder.DefineDynamicAssembly(
                new AssemblyName("CustomObjectWPF.Dynamic"), AssemblyBuilderAccess.RunAndCollect);
            ModuleBuilder mod = asm.DefineDynamicModule("CustomObjectWPF.Dynamic");
            TypeBuilder tb = mod.DefineType("ComparateurItemInfoSur",
                TypeAttributes.Public | TypeAttributes.Sealed, typeof(object), new[] { iface });
            FieldBuilder fItem = tb.DefineField("PropItem", typeof(PropertyInfo),
                FieldAttributes.Public | FieldAttributes.Static);
            FieldBuilder fCont = tb.DefineField("PropContainer", typeof(PropertyInfo),
                FieldAttributes.Public | FieldAttributes.Static);
            FieldBuilder fIdx = tb.DefineField("PropIndex", typeof(PropertyInfo),
                FieldAttributes.Public | FieldAttributes.Static);
            FieldBuilder fCle = tb.DefineField("SentCle", typeof(object),
                FieldAttributes.Public | FieldAttributes.Static);
            FieldBuilder fNonRes = tb.DefineField("SentNonResolu", typeof(object),
                FieldAttributes.Public | FieldAttributes.Static);
            FieldBuilder fRet = tb.DefineField("SentRetire", typeof(object),
                FieldAttributes.Public | FieldAttributes.Static);
            FieldBuilder fSent = tb.DefineField("SentSentinelle", typeof(object),
                FieldAttributes.Public | FieldAttributes.Static);
            FieldBuilder fMatch = tb.DefineField("MatchNonResolu", typeof(bool),
                FieldAttributes.Public);
            MethodInfo mRefEq = typeof(object).GetMethod("ReferenceEquals",
                BindingFlags.Public | BindingFlags.Static)!;
            MethodInfo mGetVal = typeof(PropertyInfo).GetMethod("GetValue",
                new[] { typeof(object) })!;
            MethodInfo mEquals = typeof(object).GetMethod("Equals",
                new[] { typeof(object) })!;
            MethodInfo mHash = typeof(object).GetMethod("GetHashCode", Type.EmptyTypes)!;
            MethodInfo mHashId = typeof(RuntimeHelpers).GetMethod("GetHashCode",
                new[] { typeof(object) })!;

            // bool Equals(ItemInfo x, ItemInfo y)
            MethodBuilder mbEq = tb.DefineMethod("Equals",
                MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.Final,
                typeof(bool), new[] { TypeItemInfo, TypeItemInfo });
            ILGenerator il = mbEq.GetILGenerator();
            LocalBuilder itemX = il.DeclareLocal(typeof(object));
            LocalBuilder itemY = il.DeclareLocal(typeof(object));
            LocalBuilder contX = il.DeclareLocal(typeof(object));
            LocalBuilder contY = il.DeclareLocal(typeof(object));
            LocalBuilder idxX = il.DeclareLocal(typeof(int));
            LocalBuilder idxY = il.DeclareLocal(typeof(int));
            LocalBuilder tmp = il.DeclareLocal(typeof(bool));
            System.Reflection.Emit.Label lFaux = il.DefineLabel();
            System.Reflection.Emit.Label lVrai = il.DefineLabel();
            System.Reflection.Emit.Label lSuite = il.DefineLabel();
            System.Reflection.Emit.Label lApresTry = il.DefineLabel();
            System.Reflection.Emit.Label lCle = il.DefineLabel();
            System.Reflection.Emit.Label lPasCle = il.DefineLabel();
            System.Reflection.Emit.Label lDiff = il.DefineLabel();
            System.Reflection.Emit.Label lContEq = il.DefineLabel();
            System.Reflection.Emit.Label lNull = il.DefineLabel();
            il.Emit(OpCodes.Ldarg_1); il.Emit(OpCodes.Ldarg_2);
            il.Emit(OpCodes.Call, mRefEq); il.Emit(OpCodes.Brtrue, lVrai);
            il.Emit(OpCodes.Ldsfld, fItem); il.Emit(OpCodes.Ldarg_1);
            il.Emit(OpCodes.Callvirt, mGetVal); il.Emit(OpCodes.Stloc, itemX);
            il.Emit(OpCodes.Ldsfld, fItem); il.Emit(OpCodes.Ldarg_2);
            il.Emit(OpCodes.Callvirt, mGetVal); il.Emit(OpCodes.Stloc, itemY);
            il.Emit(OpCodes.Ldloc, itemX); il.Emit(OpCodes.Ldloc, itemY);
            il.Emit(OpCodes.Call, mRefEq); il.Emit(OpCodes.Brtrue, lSuite);
            il.Emit(OpCodes.Ldloc, itemX); il.Emit(OpCodes.Brfalse, lFaux);
            il.Emit(OpCodes.Ldloc, itemY); il.Emit(OpCodes.Brfalse, lFaux);
            il.BeginExceptionBlock();
            il.Emit(OpCodes.Ldloc, itemX); il.Emit(OpCodes.Ldloc, itemY);
            il.Emit(OpCodes.Callvirt, mEquals); il.Emit(OpCodes.Stloc, tmp);
            il.Emit(OpCodes.Leave, lApresTry);
            il.BeginCatchBlock(typeof(Exception));
            il.Emit(OpCodes.Pop); il.Emit(OpCodes.Ldc_I4_0); il.Emit(OpCodes.Stloc, tmp);
            il.Emit(OpCodes.Leave, lApresTry);
            il.EndExceptionBlock();
            il.MarkLabel(lApresTry);
            il.Emit(OpCodes.Ldloc, tmp); il.Emit(OpCodes.Brfalse, lFaux);
            il.MarkLabel(lSuite);
            il.Emit(OpCodes.Ldsfld, fCont); il.Emit(OpCodes.Ldarg_1);
            il.Emit(OpCodes.Callvirt, mGetVal); il.Emit(OpCodes.Stloc, contX);
            il.Emit(OpCodes.Ldsfld, fCont); il.Emit(OpCodes.Ldarg_2);
            il.Emit(OpCodes.Callvirt, mGetVal); il.Emit(OpCodes.Stloc, contY);
            il.Emit(OpCodes.Ldsfld, fIdx); il.Emit(OpCodes.Ldarg_1);
            il.Emit(OpCodes.Callvirt, mGetVal); il.Emit(OpCodes.Unbox_Any, typeof(int));
            il.Emit(OpCodes.Stloc, idxX);
            il.Emit(OpCodes.Ldsfld, fIdx); il.Emit(OpCodes.Ldarg_2);
            il.Emit(OpCodes.Callvirt, mGetVal); il.Emit(OpCodes.Unbox_Any, typeof(int));
            il.Emit(OpCodes.Stloc, idxY);
            il.Emit(OpCodes.Ldloc, contX); il.Emit(OpCodes.Ldsfld, fRet);
            il.Emit(OpCodes.Call, mRefEq); il.Emit(OpCodes.Brtrue, lFaux);
            il.Emit(OpCodes.Ldloc, contY); il.Emit(OpCodes.Ldsfld, fRet);
            il.Emit(OpCodes.Call, mRefEq); il.Emit(OpCodes.Brtrue, lFaux);
            il.Emit(OpCodes.Ldloc, contX); il.Emit(OpCodes.Ldsfld, fCle);
            il.Emit(OpCodes.Call, mRefEq); il.Emit(OpCodes.Brtrue, lCle);
            il.Emit(OpCodes.Ldloc, contY); il.Emit(OpCodes.Ldsfld, fCle);
            il.Emit(OpCodes.Call, mRefEq); il.Emit(OpCodes.Brfalse, lPasCle);
            il.MarkLabel(lCle);
            // Mode non-résolu (parité MatchUnresolved) :
            // Key contre Unresolved vaut vrai.
            il.Emit(OpCodes.Ldarg_0); il.Emit(OpCodes.Ldfld, fMatch);
            il.Emit(OpCodes.Brtrue, lVrai);
            il.Emit(OpCodes.Ldloc, contX); il.Emit(OpCodes.Ldsfld, fNonRes);
            il.Emit(OpCodes.Call, mRefEq); il.Emit(OpCodes.Brtrue, lFaux);
            il.Emit(OpCodes.Ldloc, contY); il.Emit(OpCodes.Ldsfld, fNonRes);
            il.Emit(OpCodes.Call, mRefEq); il.Emit(OpCodes.Brtrue, lFaux);
            il.Emit(OpCodes.Br, lVrai);
            il.MarkLabel(lPasCle);
            il.Emit(OpCodes.Ldloc, contX); il.Emit(OpCodes.Ldsfld, fNonRes);
            il.Emit(OpCodes.Call, mRefEq); il.Emit(OpCodes.Brtrue, lFaux);
            il.Emit(OpCodes.Ldloc, contY); il.Emit(OpCodes.Ldsfld, fNonRes);
            il.Emit(OpCodes.Call, mRefEq); il.Emit(OpCodes.Brtrue, lFaux);
            il.Emit(OpCodes.Ldloc, contX); il.Emit(OpCodes.Ldloc, contY);
            il.Emit(OpCodes.Call, mRefEq); il.Emit(OpCodes.Brfalse, lDiff);
            il.Emit(OpCodes.Ldloc, contX); il.Emit(OpCodes.Ldsfld, fSent);
            il.Emit(OpCodes.Call, mRefEq); il.Emit(OpCodes.Brfalse, lContEq);
            il.Emit(OpCodes.Ldloc, idxX); il.Emit(OpCodes.Ldloc, idxY);
            il.Emit(OpCodes.Ceq); il.Emit(OpCodes.Ret);
            il.MarkLabel(lContEq);
            il.Emit(OpCodes.Ldloc, idxX); il.Emit(OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Clt); il.Emit(OpCodes.Brtrue, lVrai);
            il.Emit(OpCodes.Ldloc, idxY); il.Emit(OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Clt); il.Emit(OpCodes.Brtrue, lVrai);
            il.Emit(OpCodes.Ldloc, idxX); il.Emit(OpCodes.Ldloc, idxY);
            il.Emit(OpCodes.Ceq); il.Emit(OpCodes.Ret);
            il.MarkLabel(lDiff);
            il.Emit(OpCodes.Ldloc, contX); il.Emit(OpCodes.Ldsfld, fSent);
            il.Emit(OpCodes.Call, mRefEq); il.Emit(OpCodes.Brtrue, lVrai);
            il.Emit(OpCodes.Ldloc, contY); il.Emit(OpCodes.Ldsfld, fSent);
            il.Emit(OpCodes.Call, mRefEq); il.Emit(OpCodes.Brtrue, lVrai);
            il.Emit(OpCodes.Ldloc, contX); il.Emit(OpCodes.Brfalse, lNull);
            il.Emit(OpCodes.Ldloc, contY); il.Emit(OpCodes.Brfalse, lNull);
            il.Emit(OpCodes.Br, lFaux);
            il.MarkLabel(lNull);
            il.Emit(OpCodes.Ldloc, idxX); il.Emit(OpCodes.Ldloc, idxY);
            il.Emit(OpCodes.Ceq); il.Emit(OpCodes.Brtrue, lVrai);
            il.Emit(OpCodes.Ldloc, idxX); il.Emit(OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Clt); il.Emit(OpCodes.Brtrue, lVrai);
            il.Emit(OpCodes.Ldloc, idxY); il.Emit(OpCodes.Ldc_I4_0);
            il.Emit(OpCodes.Clt); il.Emit(OpCodes.Brtrue, lVrai);
            il.Emit(OpCodes.Br, lFaux);
            il.MarkLabel(lVrai);
            il.Emit(OpCodes.Ldc_I4_1); il.Emit(OpCodes.Ret);
            il.MarkLabel(lFaux);
            il.Emit(OpCodes.Ldc_I4_0); il.Emit(OpCodes.Ret);
            tb.DefineMethodOverride(mbEq, iface.GetMethod("Equals")!);

            // int GetHashCode(ItemInfo x)
            MethodBuilder mbHash = tb.DefineMethod("GetHashCode",
                MethodAttributes.Public | MethodAttributes.Virtual | MethodAttributes.Final,
                typeof(int), new[] { TypeItemInfo });
            ILGenerator ih = mbHash.GetILGenerator();
            LocalBuilder itemH = ih.DeclareLocal(typeof(object));
            LocalBuilder h = ih.DeclareLocal(typeof(int));
            System.Reflection.Emit.Label lhRet = ih.DefineLabel();
            System.Reflection.Emit.Label lhZero = ih.DefineLabel();
            ih.Emit(OpCodes.Ldsfld, fItem); ih.Emit(OpCodes.Ldarg_1);
            ih.Emit(OpCodes.Callvirt, mGetVal); ih.Emit(OpCodes.Stloc, itemH);
            ih.Emit(OpCodes.Ldloc, itemH); ih.Emit(OpCodes.Brfalse, lhZero);
            ih.BeginExceptionBlock();
            ih.Emit(OpCodes.Ldloc, itemH); ih.Emit(OpCodes.Callvirt, mHash);
            ih.Emit(OpCodes.Stloc, h); ih.Emit(OpCodes.Leave, lhRet);
            ih.BeginCatchBlock(typeof(Exception));
            ih.Emit(OpCodes.Pop);
            ih.Emit(OpCodes.Ldloc, itemH); ih.Emit(OpCodes.Call, mHashId);
            ih.Emit(OpCodes.Stloc, h); ih.Emit(OpCodes.Leave, lhRet);
            ih.EndExceptionBlock();
            ih.MarkLabel(lhRet);
            ih.Emit(OpCodes.Ldloc, h); ih.Emit(OpCodes.Ret);
            ih.MarkLabel(lhZero);
            ih.Emit(OpCodes.Ldc_I4_0); ih.Emit(OpCodes.Ret);
            tb.DefineMethodOverride(mbHash, iface.GetMethod("GetHashCode")!);

            Type typeComp = tb.CreateType()!;
            typeComp.GetField("PropItem")!.SetValue(null, PropItemInfoItem);
            typeComp.GetField("PropContainer")!.SetValue(null, PropItemInfoContainer);
            typeComp.GetField("PropIndex")!.SetValue(null, PropItemInfoIndex);
            typeComp.GetField("SentCle")!.SetValue(null, sentCle);
            typeComp.GetField("SentNonResolu")!.SetValue(null, sentNonResolu);
            typeComp.GetField("SentRetire")!.SetValue(null, sentRetire);
            typeComp.GetField("SentSentinelle")!.SetValue(null, sentSentinelle);
            _typeDictionnaireSur = typeof(Dictionary<,>).MakeGenericType(TypeItemInfo, TypeItemInfo);
            _comparateurSur = Activator.CreateInstance(typeComp);
            _comparateurSurNonResolu = Activator.CreateInstance(typeComp);
            typeComp.GetField("MatchNonResolu")!.SetValue(_comparateurSurNonResolu, true);
        }
        catch
        {
            _comparateurSur = null;
            _comparateurSurNonResolu = null;
        }
    }

    private static FieldInfo? ChampEgaliteStockage(object stockage)
    {
        if (!_champEgaliteCherche)
        {
            _champEgaliteCherche = true;
            _champEgaliteStockage = stockage.GetType().GetField(
                "_equalityComparer", BindingFlags.NonPublic | BindingFlags.Instance);
        }
        return _champEgaliteStockage;
    }

    // Mode du comparateur natif en place : champ privé
    // _matchUnresolved du comparateur natif, repli sur
    // l'indice d'appelant (_selectedItems explicite,
    // fenêtre SelectionChange non-résolue).
    private static bool ModeNonResolu(object? comparateurActuel, bool indice)
    {
        if (comparateurActuel == null) return indice;
        if (ReferenceEquals(comparateurActuel, _comparateurSur)) return false;
        if (ReferenceEquals(comparateurActuel, _comparateurSurNonResolu)) return true;
        try
        {
            FieldInfo? champ = comparateurActuel.GetType().GetField(
                "_matchUnresolved", BindingFlags.NonPublic | BindingFlags.Instance);
            if (champ?.GetValue(comparateurActuel) is bool mode) return mode;
        }
        catch { /* Indice ci-dessous. */ }
        return indice;
    }

    // Champs du stockage natif résolus une fois par type
    // (Lent 146, P3) : InstallerStockageSur tourne à
    // chaque changement de collection gardé.
    private static Type? _typeStockageSurCache;
    private static FieldInfo? _champSetCache;
    private static FieldInfo? _champListeCache;
    private static FieldInfo? _champUsesItemHashCodesCache;
    private static System.Reflection.MethodInfo? _methodeAddDicoSurCache;

    private static void InstallerStockageSur(object? stockage, bool indiceNonResolu, bool forcer)
    {
        if (stockage == null || TypeItemInfo == null || _typeDictionnaireSur == null) return;
        Type typeStockageSur = stockage.GetType();
        if (!ReferenceEquals(typeStockageSur, _typeStockageSurCache))
        {
            _champSetCache = typeStockageSur.GetField(
                "_set", BindingFlags.NonPublic | BindingFlags.Instance);
            _champListeCache = typeStockageSur.GetField(
                "_list", BindingFlags.NonPublic | BindingFlags.Instance);
            _champUsesItemHashCodesCache = null;
            foreach (FieldInfo f in typeStockageSur.GetFields(
                BindingFlags.NonPublic | BindingFlags.Instance))
            {
                if (f.FieldType == typeof(bool)
                    && f.Name.IndexOf("usesItemHashCodes", StringComparison.OrdinalIgnoreCase) >= 0)
                    _champUsesItemHashCodesCache = f;
            }
            _methodeAddDicoSurCache = _typeDictionnaireSur.GetMethod("Add",
                new[] { TypeItemInfo, TypeItemInfo });
            _typeStockageSurCache = typeStockageSur;
        }
        FieldInfo? champSet = _champSetCache;
        if (champSet == null) return;
        FieldInfo? champEgalite = ChampEgaliteStockage(stockage);
        object? comparateurActuel = null;
        try { comparateurActuel = champEgalite?.GetValue(stockage); }
        catch { /* Mode par indice. */ }
        object? comparateur = ModeNonResolu(comparateurActuel, indiceNonResolu)
            ? ComparateurSurNonResolu()
            : ComparateurSur();
        if (comparateur == null) return;
        if (!forcer)
        {
            object? actuel = champSet.GetValue(stockage);
            object? compDico = actuel?.GetType().GetProperty("Comparer")?.GetValue(actuel);
            if (ReferenceEquals(compDico, comparateur)
                && ReferenceEquals(comparateurActuel, comparateur)) return;
        }
        FieldInfo? champListe = _champListeCache;
        if (champListe?.GetValue(stockage) is not IList liste) return;
        object dico = Activator.CreateInstance(_typeDictionnaireSur, comparateur)!;
        MethodInfo? add = _methodeAddDicoSurCache;
        if (add == null) return;
        for (int i = 0; i < liste.Count; i++)
        {
            object? info = liste[i];
            if (info == null) continue;
            try { add.Invoke(dico, new[] { info, info }); }
            catch { /* Doublon dédupliqué par le comparateur sûr. */ }
        }
        champSet.SetValue(stockage, dico);
        // Le champ _equalityComparer est la source des copies
        // natives (ApplyCanSelectMultiple) et des chemins liste
        // (IndexInList) : posé avec le Dictionary, sinon la copie
        // ré-hache hostile.
        try { champEgalite?.SetValue(stockage, comparateur); }
        catch { /* Dictionary sûr posé : copies couvertes par l'installateur de PreparerItemsChanged. */ }
        _champUsesItemHashCodesCache?.SetValue(stockage, true);
    }

    /// <summary>Installe le comparateur sûr sur les stockages natifs du Selector (principal + fenêtre SelectionChange). Repli : UsesItemHashCodes=false si l'émission est indisponible.</summary>
    internal static void InstallerStockagesSurs(Selector s, bool forcer = false)
    {
        try
        {
            object? comparateur = ComparateurSur();
            if (comparateur == null)
            {
                object? stockageRepli = ChampStockage?.GetValue(s);
                PropertyInfo? prop = stockageRepli?.GetType().GetProperty(
                    "UsesItemHashCodes", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
                if (prop != null && prop.CanWrite) prop.SetValue(stockageRepli, false);
                return;
            }
            InstallerStockageSur(ChampStockage?.GetValue(s), indiceNonResolu: false, forcer);
            object? changement = PropChangement?.GetValue(s);
            if (changement == null) return;
            foreach (string nom in new[] { "_toSelect", "_toUnselect", "_toDeferSelect" })
            {
                FieldInfo? f = changement.GetType().GetField(
                    nom, BindingFlags.NonPublic | BindingFlags.Instance);
                InstallerStockageSur(f?.GetValue(changement), indiceNonResolu: true, forcer);
            }
        }
        catch { /* Au mieux : les gardes par index restent. */ }
    }

    private static void NeutraliserHashSiHostile(Selector s, List<object?> items)
    {
        try
        {
            foreach (object? item in items)
            {
                if (ItemHostileSelection(item))
                {
                    InstallerStockagesSurs(s);
                    return;
                }
            }
        }
        catch { /* Au mieux : Add ci-dessous a son repli liste. */ }
    }

    private static void ReconstruireStockage(Selector s, List<object?> cibles)
    {
        try
        {
            object? stockage = ChampStockage?.GetValue(s);
            if (stockage == null) return;
            NeutraliserHashSiHostile(s, cibles);
            Type type = stockage.GetType();
            MethodInfo? clear = type.GetMethod("Clear",
                BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance,
                null, Type.EmptyTypes, null);
            try { clear?.Invoke(stockage, null); }
            catch { /* Add ci-dessous reste tenté. */ }
            // Add(object, DependencyObject, int) natif
            // (R-01 : aucun Add(object) n'existe, _list
            // contient des ItemInfo).
            MethodInfo? add = type.GetMethod("Add",
                BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance,
                null, new[] { typeof(object), typeof(DependencyObject), typeof(int) }, null);
            FieldInfo? champListe = type.GetField("_list",
                BindingFlags.NonPublic | BindingFlags.Instance);
            foreach (object? cible in cibles)
            {
                int index = IndexReference(s, cible);
                if (index < 0) index = IndexEgal(s, cible, out _);
                if (index < 0) continue;
                DependencyObject? conteneur = null;
                try { conteneur = s.ItemContainerGenerator.ContainerFromIndex(index); }
                catch { /* Conteneur illisible : info sans conteneur. */ }
                bool ajoute = false;
                try
                {
                    if (add != null)
                    {
                        add.Invoke(stockage, new object?[] { cible, conteneur, index });
                        ajoute = true;
                    }
                }
                catch { ajoute = false; }
                if (!ajoute)
                {
                    // Repli : ItemInfo construit directement
                    // dans _list + compteurs résolus (le
                    // conteneur null ou réel = résolu,
                    // IsResolved = Container != Unresolved).
                    try
                    {
                        if (TypeItemInfo != null
                            && champListe?.GetValue(stockage) is IList liste)
                        {
                            object? info = Activator.CreateInstance(
                                TypeItemInfo, cible, conteneur, index);
                            if (info != null)
                            {
                                liste.Add(info);
                                FieldInfo? champResolus = type.GetField("_resolvedCount",
                                    BindingFlags.NonPublic | BindingFlags.Instance);
                                if (champResolus?.GetValue(stockage) is int resolus)
                                    champResolus.SetValue(stockage, resolus + 1);
                            }
                        }
                    }
                    catch { /* Entrée perdue : la matérialisation le montrera. */ }
                }
            }
            // Repli direct dans _list : _set resynchronisé
            // depuis _list (comparateur sûr, déduplication).
            InstallerStockagesSurs(s, forcer: true);
        }
        catch { /* Stockage inaccessible : les DP posées restent cohérentes. */ }
    }

    // Synchronise ListBox.SelectedItems (collection
    // utilisateur) dans la fenêtre Begin (R-01) : le natif le
    // fait dans UpdateSelectedItems pendant End ; notre
    // contournement sans End doit le faire lui-même. Le
    // handler natif OnSelectedItemsCollectionChanged ignore
    // les changements quand SelectionChange.IsActive.
    private static void SynchroniserSelectionUtilisateur(Selector s, List<object?> cibles)
    {
        if (s is not ListBox liste) return;
        IList utilisateur = liste.SelectedItems;
        var actuels = new List<object?>();
        for (int i = 0; i < utilisateur.Count; i++)
        {
            try { actuels.Add(utilisateur[i]); }
            catch { actuels.Add(null); }
        }
        // Ajouts d'abord (parité native : pas d'état vide
        // transitoire), retraits ensuite par index.
        foreach (object? cible in cibles)
            if (!ContientReference(actuels, cible))
                utilisateur.Add(cible);
        for (int i = utilisateur.Count - 1; i >= 0; i--)
        {
            object? actuel;
            try { actuel = utilisateur[i]; }
            catch { continue; }
            if (!ContientReference(cibles, actuel))
                utilisateur.RemoveAt(i);
        }
    }

    // Rafraîchit Container/Index des ItemInfo stockés par
    // index (remplace AdjustItemInfosAfterGeneratorChange
    // natif, dont EqualsEx(info.Item, containerItem) lève
    // sur un item sélectionné hostile, R-03).
    private static void RafraichirInfosStockees(Selector s)
    {
        try
        {
            object? stockage = ChampStockage?.GetValue(s);
            if (stockage == null || TypeItemInfo == null) return;
            FieldInfo? champListe = stockage.GetType().GetField(
                "_list", BindingFlags.NonPublic | BindingFlags.Instance);
            if (champListe?.GetValue(stockage) is not IList liste) return;
            for (int i = 0; i < liste.Count; i++)
            {
                object? entree;
                try { entree = liste[i]; }
                catch { continue; }
                if (entree == null || !TypeItemInfo.IsInstanceOfType(entree)) continue;
                object? item;
                try { item = PropItemInfoItem?.GetValue(entree); }
                catch { continue; }
                int index = IndexReference(s, item);
                if (index < 0) index = IndexEgal(s, item, out _);
                if (index < 0) continue;
                DependencyObject? conteneur = null;
                try { conteneur = s.ItemContainerGenerator.ContainerFromIndex(index); }
                catch { /* Conteneur illisible : index seul. */ }
                try { PropItemInfoIndex?.SetValue(entree, index); }
                catch { /* Index au mieux. */ }
                try { PropItemInfoContainer?.SetValue(entree, conteneur); }
                catch { /* Conteneur au mieux. */ }
            }
        }
        catch { /* Rafraîchissement au mieux. */ }
    }

    private static void LeverSelectionChanged(
        Selector s, List<object?> retraits, List<object?> ajouts)
    {
        MethodInfo? methode = typeof(Selector).GetMethod("OnSelectionChanged",
            BindingFlags.NonPublic | BindingFlags.Instance);
        if (methode == null) return;
        var args = new SelectionChangedEventArgs(
            Selector.SelectionChangedEvent, new ArrayList(retraits), new ArrayList(ajouts))
        {
            Source = s
        };
        try { methode.Invoke(s, new object[] { args }); }
        catch (TargetInvocationException tie)
        {
            throw tie.InnerException ?? tie;
        }
    }

    // Parité native SetSynchronizationWithCurrentItem :
    // synchronisation active si la DP vaut vrai, ou si
    // elle est null avec mode Single et vue non par
    // défaut (VueSure n'est pas la vue par défaut : la
    // devise suit la sélection posée, sinon une
    // activation tardive de la synchronisation
    // comparerait devise hostile et sélection hostile
    // distinctes dans SelectJustThisItem natif). Le bit
    // privé 0x04, calculé par le natif, fait foi quand
    // il est lisible. Le déplacement de devise se fait
    // sous le bit SyncingSelectionAndCurrency (0x01),
    // comme SetCurrentToSelected natif : le
    // OnCurrentChanged natif retourne sans End réentrant.
    // VAL-09 (sources Selector.OnItemsChanged +
    // SetSynchronizationWithCurrentItem) : le natif ne
    // recalcule le bit privé de synchronisation qu'à
    // OnItemsSourceChanged, APRÈS le traitement Reset de
    // OnItemsChanged. Un passage Single -> Multiple avec
    // vue non par défaut laissait donc le bit vrai
    // pendant le Reset : la branche SetSelectedToCurrent
    // écrasait la sélection multiple sur l'item courant
    // (10 items conservés attendus, 1 obtenu). Le
    // recalcul avant le Reset natif (DP null seulement,
    // même formule que le natif) rétablit la branche de
    // conservation par Items.Contains.
    private static void RecalculerSynchronisationDevise(Selector s)
    {
        try
        {
            if (s.IsSynchronizedWithCurrentItem.HasValue) return;
            SelectionMode mode = SelectionMode.Single;
            try { mode = (SelectionMode)s.GetValue(ListBox.SelectionModeProperty); }
            catch { /* Mode par défaut Single. */ }
            System.ComponentModel.ICollectionView? vue =
                System.Windows.Data.CollectionViewSource.GetDefaultView(s.ItemsSource);
            bool sync = mode == SelectionMode.Single
                && vue != null
                && !System.Windows.Data.CollectionViewSource.IsDefaultView(vue);
            PoserBitCache(s, BitSyncPrivee, sync);
        }
        catch { /* Bit illisible : comportement natif conservé. */ }
    }

    private static bool SynchronisationDeviseActive(Selector s)
    {
        try
        {
            if (LireBitCache(s, BitSyncPrivee)) return true;
            bool? dp = s.IsSynchronizedWithCurrentItem;
            if (dp.HasValue) return dp.Value;
            SelectionMode mode = SelectionMode.Single;
            try { mode = (SelectionMode)s.GetValue(ListBox.SelectionModeProperty); }
            catch { /* Mode par défaut Single. */ }
            // Items.CollectionView est interne : la vue
            // effective publique est GetDefaultView sur la
            // source (VueSure/vue consommateur rendues
            // telles quelles, vue par défaut détectée).
            System.ComponentModel.ICollectionView? vue =
                System.Windows.Data.CollectionViewSource.GetDefaultView(s.ItemsSource);
            return mode == SelectionMode.Single
                && vue != null
                && !System.Windows.Data.CollectionViewSource.IsDefaultView(vue);
        }
        catch { return false; }
    }

    private static void SynchroniserDevise(Selector s, int index)
    {
        try
        {
            if (!SynchronisationDeviseActive(s)) return;
            bool syncAvant = LireBitCache(s, BitSyncingDevise);
            PoserBitCache(s, BitSyncingDevise, true);
            try { s.Items.MoveCurrentToPosition(index); }
            catch { /* Devise au mieux : la sélection fait foi. */ }
            finally { PoserBitCache(s, BitSyncingDevise, syncAvant); }
        }
        catch { /* Devise illisible : ignorée. */ }
    }

    // ---- Poses DP sans comparaison Equals sur l'ancienne valeur ----

    private static bool EcrireEntree(Selector s, DependencyProperty dp, object? valeur)
        => EcrireEntreeBrute(s, dp, valeur);

    /// <summary>Écrit une entrée DP sans comparaison Equals sur l'ancienne valeur (généralisé R-03 pour les conteneurs recyclés).</summary>
    internal static bool EcrireEntreeBrute(DependencyObject cible, DependencyProperty dp, object? valeur)
    {
        try
        {
            if (ChampValeurs?.GetValue(cible) is not Array entrees) return false;
            int global = IndexGlobal(dp);
            for (int i = 0; i < entrees.Length; i++)
            {
                object? entree = entrees.GetValue(i);
                if (entree == null) continue;
                Type type = entree.GetType();
                FieldInfo? champIndex = type.GetField("_propertyIndex",
                    BindingFlags.NonPublic | BindingFlags.Instance);
                if (champIndex == null) return false;
                int indexEntree;
                try { indexEntree = Convert.ToInt32(champIndex.GetValue(entree)); }
                catch { continue; }
                if (indexEntree != global) continue;
                FieldInfo? champValeur = type.GetField("_value",
                    BindingFlags.NonPublic | BindingFlags.Instance);
                if (champValeur == null) return false;
                object? ancienne = champValeur.GetValue(entree);
                if (ancienne != null && ancienne.GetType().Name == "ModifiedValue")
                {
                    PoserMembre(ancienne, "CoercedValue", valeur);
                    PoserMembre(ancienne, "BaseValue", valeur);
                    champValeur.SetValue(entree, ancienne);
                }
                else
                {
                    champValeur.SetValue(entree, valeur);
                }
                // Flag différé : propriété IsDeferredReference
                // de l'entrée (FullValueSource.IsDeferredReference,
                // sources EffectiveValueEntry) — sans cet
                // effacement, GetValue résout la référence
                // différée au lieu de l'entier écrit.
                PropertyInfo? propDiffere = type.GetProperty("IsDeferredReference",
                    BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
                if (propDiffere != null && propDiffere.CanWrite)
                    propDiffere.SetValue(entree, false);
                entrees.SetValue(entree, i);
                return true;
            }
            return false;
        }
        catch { return false; }
    }

    private static void PoserMembre(object cible, string nom, object? valeur)
    {
        try
        {
            Type type = cible.GetType();
            PropertyInfo? prop = type.GetProperty(nom,
                BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(cible, valeur);
                return;
            }
            FieldInfo? champ = type.GetField(nom,
                BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
            champ?.SetValue(cible, valeur);
        }
        catch { /* Membre absent : l'écriture _value reste tentée par l'appelant. */ }
    }

    private static bool LireEntreeInt(Selector s, DependencyProperty dp, out int valeur)
    {
        valeur = -1;
        try
        {
            if (ChampValeurs?.GetValue(s) is not Array entrees) return false;
            int global = IndexGlobal(dp);
            for (int i = 0; i < entrees.Length; i++)
            {
                object? entree = entrees.GetValue(i);
                if (entree == null) continue;
                Type type = entree.GetType();
                FieldInfo? champIndex = type.GetField("_propertyIndex",
                    BindingFlags.NonPublic | BindingFlags.Instance);
                if (champIndex == null) return false;
                int indexEntree;
                try { indexEntree = Convert.ToInt32(champIndex.GetValue(entree)); }
                catch { continue; }
                if (indexEntree != global) continue;
                // Entrée différée : non concrète (la
                // matérialisation doit écrire l'entier).
                object? differe = type.GetProperty("IsDeferredReference",
                    BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance)?.GetValue(entree);
                if (differe is true) return false;
                FieldInfo? champValeur = type.GetField("_value",
                    BindingFlags.NonPublic | BindingFlags.Instance);
                object? brut = champValeur?.GetValue(entree);
                if (brut is int entier) { valeur = entier; return true; }
                if (brut != null && brut.GetType().Name == "ModifiedValue")
                {
                    object? coerced = brut.GetType().GetProperty("CoercedValue",
                        BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance)?.GetValue(brut);
                    if (coerced is int entierCoerce) { valeur = entierCoerce; return true; }
                }
                return false;
            }
            return false;
        }
        catch { return false; }
    }

    private static void Notifier(Selector s, DependencyProperty dp, object? ancien, object? nouveau)
    {
        if (MethodeNotify == null) return;
        var args = new DependencyPropertyChangedEventArgs(dp, ancien, nouveau);
        try { MethodeNotify.Invoke(s, new object[] { args }); }
        catch (TargetInvocationException tie)
        {
            throw tie.InnerException ?? tie;
        }
    }

    private static void PoserItem(Selector s, object? item)
    {
        object? actuel = null;
        try { actuel = s.SelectedItem; }
        catch { /* Lecture DP sûre en principe. */ }
        if (ReferenceEquals(actuel, item)) return;
        if (EcrireEntree(s, Selector.SelectedItemProperty, item))
        {
            Notifier(s, Selector.SelectedItemProperty, actuel, item);
            return;
        }
        if (actuel != null)
        {
            try { s.SetCurrentValue(Selector.SelectedItemProperty, null); }
            catch { /* Repli : pose directe ci-dessous. */ }
        }
        s.SetCurrentValue(Selector.SelectedItemProperty, item);
    }

    private static void PoserIndex(Selector s, int index, int ancienIndex)
    {
        if (EcrireEntree(s, Selector.SelectedIndexProperty, index))
        {
            if (ancienIndex != index)
                Notifier(s, Selector.SelectedIndexProperty, ancienIndex, index);
            JournaliserEcriture(s,
                $"poserIndex({index}) par entree, relu={s.SelectedIndex}");
            return;
        }
        s.SetCurrentValue(Selector.SelectedIndexProperty, index);
        JournaliserEcriture(s,
            $"poserIndex({index}) par SetCurrentValue, relu={s.SelectedIndex}");
    }

    // SelectedValueDrivesSelection est un bit CacheBits
    // (0x10) de _cacheValid (BitVector32, sources WPF) :
    // UpdatePublicSelectionProperties ne re-synchronise
    // SelectedValue que si le bit est faux, et
    // CoerceSelectedValue natif SelectItemWithValue hors
    // fenêtre. Nos poses écrivent l'entrée + Notify
    // (callback vide) : le bit protège la valeur posée
    // d'une re-synchronisation native pendant la fenêtre.
    private static FieldInfo? ChampCacheValid;
    private static bool _cacheValidCherche;
    private const int BitDrivesSelection = 0x10;
    // CacheBits natifs (sources WPF, Selector.CacheBits) :
    // SyncingSelectionAndCurrency 0x01 (garde de
    // réentrance devise<->sélection), bit privé de
    // synchronisation 0x04 (calculé par
    // SetSynchronizationWithCurrentItem natif).
    private const int BitSyncingDevise = 0x01;
    private const int BitSyncPrivee = 0x04;

    private static bool LireBitCache(Selector s, int bit)
    {
        try
        {
            if (!_cacheValidCherche)
            {
                _cacheValidCherche = true;
                ChampCacheValid = typeof(Selector).GetField(
                    "_cacheValid", BindingFlags.NonPublic | BindingFlags.Instance);
            }
            if (ChampCacheValid?.GetValue(s) is System.Collections.Specialized.BitVector32 bv)
                return bv[bit];
        }
        catch { /* Bit illisible : pose sans protection. */ }
        return false;
    }

    private static void PoserBitCache(Selector s, int bit, bool valeur)
    {
        try
        {
            if (!_cacheValidCherche) LireBitCache(s, bit);
            if (ChampCacheValid?.GetValue(s) is System.Collections.Specialized.BitVector32 bv)
            {
                bv[bit] = valeur;
                ChampCacheValid.SetValue(s, bv);
            }
        }
        catch { /* Bit illisible : pose sans protection. */ }
    }

    private static bool LireBitDrives(Selector s) => LireBitCache(s, BitDrivesSelection);

    private static void PoserBitDrives(Selector s, bool valeur) => PoserBitCache(s, BitDrivesSelection, valeur);

    private static void PoserValeur(Selector s, object? valeur)
    {
        object? actuel = null;
        try { actuel = s.SelectedValue; }
        catch { /* Lecture DP sûre en principe. */ }
        if (ReferenceEquals(actuel, valeur)) return;
        // OnSelectedValueChanged natif n'a pas de garde
        // IsActive : il appelle SelectItemWithValue, dont
        // FindItemIndexByValue compare Object.Equals sur
        // les items (lève sur un doublon hostile, R-09).
        // Notre sélection est déjà appliquée : le drapeau
        // natif SelectedValueDrivesSelection fait retourner
        // le callback sans re-sélectionner (les bindings
        // restent notifiés par NotifyPropertyChange).
        bool drivesAvant = LireBitDrives(s);
        PoserBitDrives(s, true);
        try
        {
            if (EcrireEntree(s, Selector.SelectedValueProperty, valeur))
            {
                Notifier(s, Selector.SelectedValueProperty, actuel, valeur);
                return;
            }
            if (actuel != null)
            {
                try { s.SetCurrentValue(Selector.SelectedValueProperty, null); }
                catch { /* Repli : pose directe ci-dessous. */ }
            }
            s.SetCurrentValue(Selector.SelectedValueProperty, valeur);
        }
        finally
        {
            PoserBitDrives(s, drivesAvant);
        }
    }

    private static void ReparerValeurInterne(Selector s, List<object?> cibles)
    {
        object? desiree = null;
        if (cibles.Count > 0)
        {
            object? resolue = ResoudreValeurSelection(s, cibles[0], out bool ok);
            desiree = ok ? resolue : null;
        }
        object? actuel = null;
        try { actuel = s.SelectedValue; }
        catch { /* Lecture DP sûre en principe. */ }
        if (!BornesSecurite.EgalSur(actuel, desiree))
            PoserValeur(s, desiree);
    }

    // ---- Matérialisation / réparations (jamais levantes) ----

    private static void MaterialiserIndexInterne(Selector s)
    {
        List<object?> cibles = LireStockage(s);
        NeutraliserHashSiHostile(s, cibles);
        bool concret = LireEntreeInt(s, Selector.SelectedIndexProperty, out int actuel);
        // Occurrence : une entrée concrète qui désigne déjà la cible
        // par référence est l'occurrence sélectionnée — la garder
        // telle quelle au lieu de l'écraser par le premier match
        // (doublon même-référence L4B-03).
        int index = IndexPourMaterialisationOccurrence(s, cibles, concret ? actuel : -1);
        JournaliserEcriture(s,
            $"materialiser cibles={cibles.Count} concret={concret} actuel={actuel} index={index}");
        if (concret && actuel == index) return;
        CommencerChangement(s, out bool parNous);
        try { PoserIndex(s, index, concret ? actuel : index); }
        finally { if (parNous) NettoyerChangement(s); }
    }

    /// <summary>Matérialise SelectedIndex (remplace la référence différée native par l'entier du stockage, sans évaluation Equals).</summary>
    internal static void MaterialiserIndex(Selector s)
    {
        try
        {
            Etat etat = EtatPour(s);
            if (etat.PoseEnCours)
            {
                MaterialiserIndexInterne(s);
                return;
            }
            etat.PoseEnCours = true;
            try { MaterialiserIndexInterne(s); }
            finally { etat.PoseEnCours = false; }
        }
        catch { /* Matérialisation au mieux : le prochain passage réessaiera. */ }
    }

    /// <summary>Répare SelectedValue depuis la sélection (résolution gardée, jamais le binding natif).</summary>
    internal static void ReparerValeur(Selector s)
    {
        try
        {
            Etat etat = EtatPour(s);
            if (etat.PoseEnCours) return;
            etat.PoseEnCours = true;
            try
            {
                CommencerChangement(s, out bool parNous);
                try { ReparerValeurInterne(s, LireStockage(s)); }
                finally { if (parNous) NettoyerChangement(s); }
            }
            finally { etat.PoseEnCours = false; }
        }
        catch { /* Réparation au mieux. */ }
    }

    /// <summary>Avant OnItemsChanged natif : matérialise l'index si un hostile est impliqué (le natif lirait la référence différée).</summary>
    internal static void PreparerItemsChanged(Selector s)
    {
        try
        {
            // Filet R-09 : une copie _toUnselect créée par
            // un End natif précédent hérite du champ
            // _equalityComparer du stockage principal —
            // réinstaller avant le OnItemsChanged natif
            // couvre tout timing de copie, indépendamment
            // de la coercition ItemsSource.
            InstallerStockagesSurs(s);
            EtatPour(s).CacheIndexReference?.Clear();
            RecalculerSynchronisationDevise(s);
            if (EstImplique(s, null, null)) MaterialiserIndex(s);
        }
        catch { /* Préparation au mieux. */ }
    }

    private static bool ListeContientHostile(System.Collections.IList? liste)
    {
        if (liste == null) return false;
        try
        {
            foreach (object? candidat in liste)
                if (ItemHostileSelection(candidat)) return true;
        }
        catch { return true; }
        return false;
    }

    // Un chemin natif de OnItemsChanged peut-il exécuter
    // Equals/GetHashCode hostile ? Stockage/SelectedItem/
    // SelectedValue hostiles, items du changement hostiles,
    // comparaison stockée qui lève (R-04 : « C » cherchée
    // parmi hostileR), ou Reset sur des items hostiles
    // (R-09 : pose source [h1, h2, x], stockage vide).
    private static bool HostileImpliqueCollection(
        Selector s, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        try
        {
            object? sel = null;
            try { sel = s.SelectedItem; } catch { /* DP sûre en principe. */ }
            if (ItemHostileSelection(sel)) return true;
            object? val = null;
            try { val = s.SelectedValue; } catch { /* DP sûre en principe. */ }
            if (ItemHostileSelection(val)) return true;
            foreach (object? stocke in LireStockage(s))
            {
                if (ItemHostileSelection(stocke)) return true;
                IndexEgal(s, stocke, out bool leve);
                if (leve) return true;
            }
            if (ListeContientHostile(e.NewItems) || ListeContientHostile(e.OldItems))
                return true;
            if (e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Reset
                && (LireStockage(s).Count > 0 || sel != null || val != null))
            {
                // Scan seulement quand une sélection existe à
                // protéger : sans sélection ni stockage, le
                // chemin natif (stockages sûrs installés) ne
                // compare rien d'hostile et le scan O(n) par
                // Reset coûtait O(n²) sur les chargements.
                int compte = CompteItems(s);
                if (compte < 0) return true;
                for (int i = 0; i < compte; i++)
                {
                    object? candidat = ItemAIndex(s, i, out bool ok);
                    if (ok && TypeHostileSelection(candidat)) return true;
                }
            }
            return false;
        }
        catch { return true; }
    }

    /// <summary>
    /// Changement de collection impliquant un hostile :
    /// le OnItemsChanged natif Selector est sauté (ses
    /// LocateSelectedItems/SetSelectedToCurrent/End
    /// exécutent Equals/GetHashCode consommateur — throw
    /// à la pose source R-04, sélection doublon R-09) et
    /// remplacé par la réconciliation gardée par
    /// référence (ReparerApresItems : présents par
    /// référence, instance égale bénigne, hostile absent
    /// = effacé, décision 5). Les infos focale/sélection
    /// sont déjà ajustées par OnItemCollectionChanged1
    /// avant OnItemsChanged. Retourne faux si aucun
    /// hostile n'est impliqué (chemin natif inchangé).
    /// </summary>
    internal static bool TraiterItemsChangedGarde(
        Selector s, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        if (!HostileImpliqueCollection(s, e)) return false;
        try
        {
            InstallerStockagesSurs(s);
            if (EtatPour(s).PoseEnCours)
            {
                // Réconciliation différée après la pose en
                // cours (mutation de source depuis un
                // handler SelectionChanged).
                s.Dispatcher.BeginInvoke(new Action(() =>
                {
                    ReparerApresItems(s);
                    VerifierSelection(s);
                }));
                return true;
            }
            ReparerApresItems(s);
            if (s is TabControl)
            {
                // Contrat TabControl : un onglet reste
                // sélectionné tant qu'il y a des items
                // (transfert par index = design natif).
                int compte = CompteItems(s);
                if (LireStockage(s).Count == 0 && compte > 0)
                {
                    int index = e.OldStartingIndex >= 0 ? e.OldStartingIndex : 0;
                    index = Compat.Borner(index, 0, compte - 1);
                    object? item = ItemAIndex(s, index, out bool ok);
                    if (ok)
                        AppliquerSelection(s, new List<object?> { item }, propager: false);
                }
            }
        }
        catch { /* Réconciliation au mieux : VerifierSelection suit dans l'appelant. */ }
        return true;
    }

    /// <summary>
    /// Réparation après un OnItemsSourceChanged natif qui
    /// a levé :
    /// ListCollectionView.RefreshOverride ajuste la devise
    /// par InternalIndexOf sur sa liste interne plain
    /// (List.IndexOf -> ObjectEqualityComparer -> Equals
    /// hostile) pendant ItemCollection.SetCollectionView,
    /// avant tout OnItemsChanged — la pose ItemsSource
    /// lève et le stockage reste périmé (R-04/R-09/R-11).
    /// Réparation : devise ramenée avant-premier (aucun
    /// IndexOf), Refresh rejoué (oldCurrentItem null ->
    /// aucun InternalIndexOf hostile ; le Reset levé passe
    /// par la réconciliation gardée), invariant vérifié.
    /// </summary>
    internal static void ReparerApresSource(Selector s)
    {
        try
        {
            InstallerStockagesSurs(s);
            try
            {
                System.Windows.Data.CollectionView? vue =
                    System.Windows.Data.CollectionViewSource.GetDefaultView(s.ItemsSource)
                        as System.Windows.Data.CollectionView;
                vue?.MoveCurrentToPosition(-1);
                vue?.Refresh();
            }
            catch
            {
                TraiterItemsChangedGarde(s,
                    new System.Collections.Specialized.NotifyCollectionChangedEventArgs(
                        System.Collections.Specialized.NotifyCollectionChangedAction.Reset));
            }
            MaterialiserIndex(s);
            ReparerValeur(s);
            VerifierSelection(s);
        }
        catch { /* Réparation au mieux : le prochain passage réessaiera. */ }
    }

    /// <summary>Après un OnItemsChanged natif qui a levé : sélection ramenée aux items présents (par référence, puis instance égale), SelectedValue réessayée.</summary>
    internal static void ReparerApresItems(Selector s)
    {
        try
        {
            if (EtatPour(s).PoseEnCours) return;
            var cibles = new List<object?>();
            foreach (object? item in LireStockage(s))
            {
                if (IndexReference(s, item) >= 0)
                {
                    if (!ContientReference(cibles, item)) cibles.Add(item);
                }
                else
                {
                    int indexEgal = IndexEgal(s, item, out _);
                    if (indexEgal >= 0)
                    {
                        object? instance = ItemAIndex(s, indexEgal, out bool ok);
                        if (ok && !ContientReference(cibles, instance)) cibles.Add(instance);
                    }
                }
            }
            AppliquerSelection(s, cibles, propager: false);
            try
            {
                if (s.SelectedItem == null && s.SelectedValue != null && CompteItems(s) > 0)
                    s.CoerceValue(Selector.SelectedValueProperty);
            }
            catch { /* Réessai au mieux. */ }
        }
        catch { /* Réparation au mieux. */ }
    }

    /// <summary>
    /// Réparation explicite de la sélection périmée après
    /// un Refresh de vue (R-08, dropdown ouvert) : le
    /// Reset laisse un changement natif pendant (Deselect
    /// du nettoyage de conteneur, fenêtre différée) dont
    /// l'End re-poserait l'index stocké périmé
    /// (LocateSelectedItems natif fait confiance aux
    /// Index >= 0). Le changement pendant est jeté
    /// (Cleanup, jamais End), puis la sélection est
    /// ré-appliquée par référence : présents gardés,
    /// instance égale bénigne survivante gardée
    /// , hostile absent effacé.
    /// </summary>
    internal static void ReparerSelectionPerimeeApresRefresh(Selector s)
    {
        try
        {
            if (EtatPour(s).PoseEnCours) return;
            InstallerStockagesSurs(s);
            EtatPour(s).DiffereActif = false;
            NettoyerChangement(s);
            var cibles = new List<object?>();
            foreach (object? item in LireStockage(s))
            {
                if (IndexReference(s, item) >= 0)
                {
                    if (!ContientReference(cibles, item)) cibles.Add(item);
                }
                else
                {
                    int indexEgal = IndexEgal(s, item, out bool leve);
                    if (indexEgal >= 0 && !leve)
                    {
                        object? instance = ItemAIndex(s, indexEgal, out bool ok);
                        if (ok && !ContientReference(cibles, instance)) cibles.Add(instance);
                    }
                }
            }
            AppliquerSelection(s, cibles, propager: false);
            MaterialiserIndex(s);
            VerifierSelection(s);
        }
        catch { /* Réparation au mieux : le prochain passage réessaiera. */ }
    }

    /// <summary>
    /// Efface la sélection d'un Selector gardé sans End
    /// natif (surlignage interne d'un ComboBox dont la
    /// sélection est vide, R-08) : changement natif
    /// pendant jeté, sélection vide appliquée par le
    /// contournement gardé.
    /// </summary>
    internal static void EffacerSelectionInterne(Selector s)
    {
        try
        {
            if (EtatPour(s).PoseEnCours) return;
            InstallerStockagesSurs(s);
            EtatPour(s).DiffereActif = false;
            NettoyerChangement(s);
            AppliquerSelection(s, new List<object?>(), propager: false);
            MaterialiserIndex(s);
        }
        catch { /* Effacement au mieux : le prochain passage réessaiera. */ }
    }

    /// <summary>
    /// Vérifie l'invariant de sélection après un
    /// changement de collection ou de conteneurs
    /// (R-01/R-04, runs CI 25-28) : tout item stocké
    /// doit être présent par référence, tout conteneur
    /// réalisé IsSelected doit être stocké, et
    /// SelectedIndex doit matérialiser le premier
    /// stocké. Le natif peut laisser un ItemInfo
    /// orphelin après retrait d'un item hostile
    /// (sélection transférée à l'item suivant par
    /// index, R-01) ou perdre l'enregistrement
    /// IsSelected d'un conteneur hostile (R-04) :
    /// l'invariant ré-applique la sélection gardée
    /// par référence, sans Equals consommateur.
    /// </summary>
    internal static void VerifierSelection(Selector s)
    {
        try
        {
            if (EtatPour(s).PoseEnCours) return;
            List<object?> stockage = LireStockage(s);
            var cibles = new List<object?>();
            foreach (object? item in stockage)
            {
                if (IndexReference(s, item) >= 0 && !ContientReference(cibles, item))
                    cibles.Add(item);
            }
            int compte = CompteItems(s);
            if (compte < 0) return;
            object? enNettoyage = null;
            try { enNettoyage = ChampClearing?.GetValue(s); }
            catch { /* Champ illisible : pas d'exclusion. */ }
            for (int i = 0; i < compte; i++)
            {
                DependencyObject? conteneur;
                try { conteneur = s.ItemContainerGenerator.ContainerFromIndex(i); }
                catch { continue; }
                if (conteneur == null || ReferenceEquals(conteneur, enNettoyage)) continue;
                bool selectionne;
                try
                {
                    selectionne = conteneur switch
                    {
                        // ComboBoxItem dérive de ListBoxItem :
                        // un seul bras couvre les deux.
                        ListBoxItem itemListe => itemListe.IsSelected,
                        TabItem onglet => onglet.IsSelected,
                        _ => false,
                    };
                }
                catch { continue; }
                if (!selectionne) continue;
                object? item = ItemAIndex(s, i, out bool ok);
                if (!ok) continue;
                // Conteneur recyclé au IsSelected périmé :
                // son DataContext réel n'est pas l'item de
                // l'index — il ne transfère pas la sélection
                // à l'item suivant (défense en profondeur).
                object? contexte = (conteneur as FrameworkElement)?.DataContext;
                if (!ReferenceEquals(contexte, item)) continue;
                if (!ContientReference(cibles, item))
                    cibles.Add(item);
            }
            bool memeStockage = cibles.Count == stockage.Count;
            if (memeStockage)
            {
                foreach (object? cible in cibles)
                    if (!ContientReference(stockage, cible)) { memeStockage = false; break; }
            }
            // Occurrence : l'index attendu suit l'occurrence
            // sélectionnée (conteneur IsSelected de la boucle ci-dessus
            // ou entrée concrète désignant la cible par référence), pas
            // le premier match — sinon la vérification effondrait le
            // surlignage du 2e doublon vers le 1er à chaque Reset
            // (L4B-03/VAL-42).
            int indexConteneur = cibles.Count > 0 ? IndexOccurrenceConteneur(s, cibles[0]) : -1;
            bool concret = LireEntreeInt(s, Selector.SelectedIndexProperty, out int indexActuel);
            int indexAttendu = IndexPourMaterialisationOccurrence(
                s, cibles, indexConteneur >= 0 ? indexConteneur : concret ? indexActuel : -1);
            bool indexOk = concret && indexActuel == indexAttendu;
            if (!memeStockage || !indexOk)
                AppliquerSelection(s, cibles, propager: false,
                    valeurForcee: null, poserValeur: false, indexDemande: indexAttendu);
        }
        catch { /* Vérification au mieux : le prochain passage réessaiera. */ }
    }

    internal static int CapturerIndex(Selector s)
    {
        try { return IndexPourMaterialisation(s, LireStockage(s)); }
        catch { return -1; }
    }

    // ---- Clavier / texte / souris ----

    private static bool ImpliqueClavier(Selector s)
    {
        try
        {
            if (EstImplique(s, null, null)) return true;
            int compte = CompteItems(s);
            if (compte < 0) return true;
            for (int i = 0; i < compte; i++)
            {
                bool realise;
                try { realise = s.ItemContainerGenerator.ContainerFromIndex(i) != null; }
                catch { realise = false; }
                if (!realise) continue;
                object? candidat = ItemAIndex(s, i, out bool ok);
                if (ok && UiaHelper.ItemEqualsHostile(candidat)) return true;
            }
            return false;
        }
        catch { return true; }
    }

    private static int TaillePage(Selector s)
    {
        int compte = CompteItems(s);
        if (compte <= 0) return 1;
        int realises = 0;
        for (int i = 0; i < compte; i++)
        {
            try
            {
                if (s.ItemContainerGenerator.ContainerFromIndex(i) != null) realises++;
            }
            catch { /* Conteneur illisible : non compté. */ }
        }
        return Compat.Borner(realises, 1, compte);
    }

    private static int TrouverSelectable(Selector s, int depart, int direction)
    {
        int compte = CompteItems(s);
        if (compte <= 0) return -1;
        int pas = direction < 0 ? -1 : 1;
        for (int i = depart; i >= 0 && i < compte; i += pas)
        {
            try
            {
                DependencyObject? conteneur = s.ItemContainerGenerator.ContainerFromIndex(i);
                if (conteneur is UIElement element && !element.IsEnabled) continue;
            }
            catch { /* Conteneur illisible : item supposé sélectionnable. */ }
            return i;
        }
        return -1;
    }

    private static void FocusConteneur(Selector s, int index)
    {
        try
        {
            if (s.ItemContainerGenerator.ContainerFromIndex(index) is FrameworkElement conteneur)
            {
                try { conteneur.BringIntoView(); }
                catch { /* Défilement au mieux. */ }
                try { conteneur.Focus(); }
                catch { /* Focus au mieux. */ }
            }
        }
        catch { /* Focus au mieux. */ }
    }

    private static bool CibleTouche(Selector s, Key touche, int courant, out int cible)
    {
        cible = -1;
        int compte = CompteItems(s);
        if (compte <= 0) return false;
        int direction;
        switch (touche)
        {
            case Key.Down:
            case Key.Right:
                cible = courant + 1; direction = 1; break;
            case Key.Up:
            case Key.Left:
                cible = courant - 1; direction = -1; break;
            case Key.PageDown:
                cible = courant + TaillePage(s); direction = 1; break;
            case Key.PageUp:
                cible = courant - TaillePage(s); direction = -1; break;
            case Key.Home:
                cible = 0; direction = 1; break;
            case Key.End:
                cible = compte - 1; direction = -1; break;
            default:
                return false;
        }
        cible = Compat.Borner(cible, 0, compte - 1);
        cible = TrouverSelectable(s, cible, direction);
        return cible >= 0;
    }

    /// <summary>Navigation clavier gardée quand un hostile est impliqué (le natif appellerait Equals via End/ContainerFromItem). Vrai = touche consommée.</summary>
    internal static bool GererTouche(Selector s, KeyEventArgs e)
    {
        try
        {
            if (!ImpliqueClavier(s)) return false;
            int courant = CapturerIndex(s);
            if (!CibleTouche(s, e.Key, courant, out int cible))
            {
                if (e.Key is Key.Down or Key.Up or Key.Left or Key.Right
                    or Key.PageDown or Key.PageUp or Key.Home or Key.End)
                {
                    e.Handled = true;
                    return true;
                }
                return false;
            }
            object? item = ItemAIndex(s, cible, out bool ok);
            if (!ok) { e.Handled = true; return true; }
            AppliquerSelection(s, new List<object?> { item }, propager: false);
            FocusConteneur(s, cible);
            e.Handled = true;
            return true;
        }
        catch { return false; }
    }

    /// <summary>Après un OnKeyDown natif qui a levé : réparation, puis cible approchée si l'index n'a pas bougé.</summary>
    internal static void ReparerApresTouche(Selector s, KeyEventArgs e, int indexAvant)
    {
        try
        {
            ReparerApresItems(s);
            if (CapturerIndex(s) != indexAvant) return;
            if (!CibleTouche(s, e.Key, indexAvant, out int cible)) return;
            object? item = ItemAIndex(s, cible, out bool ok);
            if (!ok) return;
            AppliquerSelection(s, new List<object?> { item }, propager: false);
            FocusConteneur(s, cible);
            e.Handled = true;
        }
        catch { /* Réparation au mieux. */ }
    }

    /// <summary>Recherche par préfixe gardée (le TextSearch natif résout DisplayMemberPath par binding et ToString sans garde).</summary>
    internal static bool GererTexte(Selector s, TextCompositionEventArgs e)
    {
        try
        {
            if (!ImpliqueClavier(s)) return false;
            string texte = e.Text ?? string.Empty;
            if (texte.Length == 0) return false;
            int compte = CompteItems(s);
            if (compte <= 0) { e.Handled = true; return true; }
            int courant = CapturerIndex(s);
            for (int decalage = 1; decalage <= compte; decalage++)
            {
                int i = (courant + decalage) % compte;
                if (i < 0) i += compte;
                object? item = ItemAIndex(s, i, out bool ok);
                if (!ok) continue;
                // Saut des conteneurs désactivés (VAL-65
                // it.2, famille) : la recherche gardée
                // posait la sélection sans aucun verdict —
                // un conteneur réalisé désactivé était
                // choisi, là où le natif échoue son focus
                // et ne sélectionne rien. Même prédicat
                // que TrouverSelectable (réalisé désactivé
                // sauté, illisible = sélectionnable).
                try
                {
                    if (s.ItemContainerGenerator.ContainerFromIndex(i) is UIElement conteneurTexte
                        && !conteneurTexte.IsEnabled)
                        continue;
                }
                catch { /* Conteneur illisible : item supposé sélectionnable. */ }
                string affiche = ComboBoxCustom.ResoudreTexteAffiche(item, s.DisplayMemberPath);
                if (affiche.StartsWith(texte, StringComparison.CurrentCultureIgnoreCase))
                {
                    AppliquerSelection(s, new List<object?> { item }, propager: false);
                    FocusConteneur(s, i);
                    break;
                }
            }
            e.Handled = true;
            return true;
        }
        catch { return false; }
    }

    /// <summary>Après un OnTextInput natif qui a levé : réparation puis recherche par préfixe gardée.</summary>
    internal static void ReparerApresTexte(Selector s, TextCompositionEventArgs e, int indexAvant)
    {
        try
        {
            ReparerApresItems(s);
            string texte = e.Text ?? string.Empty;
            if (texte.Length == 0) return;
            int compte = CompteItems(s);
            if (compte <= 0) return;
            for (int decalage = 1; decalage <= compte; decalage++)
            {
                int i = (indexAvant + decalage) % compte;
                if (i < 0) i += compte;
                object? item = ItemAIndex(s, i, out bool ok);
                if (!ok) continue;
                // Saut des conteneurs désactivés (VAL-65
                // it.2, famille) : la recherche gardée
                // posait la sélection sans aucun verdict —
                // un conteneur réalisé désactivé était
                // choisi, là où le natif échoue son focus
                // et ne sélectionne rien. Même prédicat
                // que TrouverSelectable (réalisé désactivé
                // sauté, illisible = sélectionnable).
                try
                {
                    if (s.ItemContainerGenerator.ContainerFromIndex(i) is UIElement conteneurTexte
                        && !conteneurTexte.IsEnabled)
                        continue;
                }
                catch { /* Conteneur illisible : item supposé sélectionnable. */ }
                string affiche = ComboBoxCustom.ResoudreTexteAffiche(item, s.DisplayMemberPath);
                if (affiche.StartsWith(texte, StringComparison.CurrentCultureIgnoreCase))
                {
                    AppliquerSelection(s, new List<object?> { item }, propager: false);
                    FocusConteneur(s, i);
                    e.Handled = true;
                    return;
                }
            }
        }
        catch { /* Réparation au mieux. */ }
    }

    private static FrameworkElement? TrouverConteneur(Selector s, DependencyObject? depart)
    {
        DependencyObject? noeud = depart;
        for (int pas = 0; noeud != null && pas < 1000; pas++)
        {
            if (noeud is FrameworkElement element)
            {
                try
                {
                    if (ItemsControl.ItemsControlFromItemContainer(element) == s)
                        return element;
                }
                catch { /* Remontée poursuivie. */ }
            }
            try
            {
                noeud = VisualTreeHelper.GetParent(noeud)
                    ?? LogicalTreeHelper.GetParent(noeud);
            }
            catch { return null; }
        }
        return null;
    }

    /// <summary>Sélection souris gardée quand un hostile est impliqué (le handler natif du conteneur passe par End/ContainerFromItem). Vrai = clic consommé.</summary>
    internal static bool GererSouris(Selector s, MouseButtonEventArgs e, bool droit)
    {
        try
        {
            FrameworkElement? conteneur = TrouverConteneur(s, e.OriginalSource as DependencyObject);
            if (conteneur == null) return false;
            int index;
            try { index = s.ItemContainerGenerator.IndexFromContainer(conteneur); }
            catch { return false; }
            if (index < 0) return false;
            object? item = ItemAIndex(s, index, out bool ok);
            if (!ok) return false;
            if (!EstImplique(s, item, item)) return false;
            List<object?> stockage = LireStockage(s);
            bool deja = ContientReference(stockage, item);
            if (droit && deja) return false;
            List<object?> cibles;
            if (s is ListBox liste && liste.SelectionMode == SelectionMode.Multiple)
            {
                cibles = new List<object?>(stockage);
                if (deja) cibles.RemoveAll(c => ReferenceEquals(c, item));
                else cibles.Add(item);
            }
            else if (s is ListBox listeEtendue && listeEtendue.SelectionMode == SelectionMode.Extended
                && (Keyboard.Modifiers & ModifierKeys.Control) != 0)
            {
                cibles = new List<object?>(stockage);
                if (deja) cibles.RemoveAll(c => ReferenceEquals(c, item));
                else cibles.Add(item);
            }
            else if (s is ListBox listePlage && listePlage.SelectionMode == SelectionMode.Extended
                && (Keyboard.Modifiers & ModifierKeys.Shift) != 0)
            {
                int ancre = CapturerIndex(s);
                if (ancre < 0) ancre = index;
                cibles = new List<object?>();
                int debut = Math.Min(ancre, index);
                int fin = Math.Max(ancre, index);
                for (int i = debut; i <= fin; i++)
                {
                    object? candidat = ItemAIndex(s, i, out bool okPlage);
                    if (okPlage) cibles.Add(candidat);
                }
            }
            else
            {
                cibles = new List<object?> { item };
            }
            AppliquerSelection(s, cibles, propager: false);
            FocusConteneur(s, index);
            e.Handled = true;
            return true;
        }
        catch { return false; }
    }

    // ---- Handlers natifs remplacés (génération + devise) ----

    /// <summary>Remplace OnGeneratorStatusChanged et OnCurrentChanged natifs par des répliques par index (les natifs appellent ItemSetIsSelected/SelectJustThisItem sur les items sélectionnés/courants, Equals hostile -> Dispatcher pendant la génération/layout).</summary>
    internal static void RemplacerHandlersNatifs(Selector s)
    {
        try
        {
            Etat etat = EtatPour(s);
            if (etat.HandlersRemplaces) return;
            etat.HandlersRemplaces = true;
            try
            {
                Generateurs.Add(s.ItemContainerGenerator, s);
                RetirerHandler(s.ItemContainerGenerator, "StatusChanged", s, "OnGeneratorStatusChanged");
                s.ItemContainerGenerator.StatusChanged += SurStatutGenerateur;
            }
            catch { /* Filet partiel : les coercitions et réparations restent. */ }
            try
            {
                Collections.Add(s.Items, s);
                RetirerHandler(s.Items, "CurrentChanged", s, "OnCurrentChanged");
                s.Items.CurrentChanged += SurDeviseChangee;
            }
            catch { /* Filet partiel : les coercitions et réparations restent. */ }
            try
            {
                // Remplace AdjustNewContainers natif sur le
                // chemin LayoutUpdated (R-03) : le handler
                // natif est retiré à chaque Prepare, le nôtre
                // fait le refresh par index.
                s.LayoutUpdated += SurLayoutUpdatedGarde;
            }
            catch { /* Filet partiel : StatusChanged reste. */ }
        }
        catch { /* Remplacement au mieux. */ }
    }

    private static void RetirerHandler(object source, string nomEvenement, Selector cible, string nomMethode)
    {
        try
        {
            MethodInfo? methode = typeof(Selector).GetMethod(nomMethode,
                BindingFlags.NonPublic | BindingFlags.Instance);
            EventInfo? evenement = source.GetType().GetEvent(nomEvenement);
            if (methode != null && evenement?.EventHandlerType != null)
            {
                Delegate delegue = Delegate.CreateDelegate(evenement.EventHandlerType, cible, methode);
                evenement.RemoveEventHandler(source, delegue);
                return;
            }
        }
        catch { /* Repli par champ ci-dessous. */ }
        try
        {
            // Remontée de hiérarchie (R-01) : le champ de
            // sauvegarde de CurrentChanged est privé sur
            // CollectionView, invisible depuis ItemCollection
            // sans DeclaredOnly par niveau.
            for (Type? niveau = source.GetType(); niveau != null; niveau = niveau.BaseType)
            {
                foreach (FieldInfo champ in niveau.GetFields(
                    BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                {
                    if (!typeof(Delegate).IsAssignableFrom(champ.FieldType)) continue;
                    if (champ.GetValue(source) is not Delegate delegue) continue;
                    Delegate? reste = null;
                    bool retire = false;
                    foreach (Delegate invocation in delegue.GetInvocationList())
                    {
                        if (ReferenceEquals(invocation.Target, cible)
                            && invocation.Method.Name == nomMethode)
                        {
                            retire = true;
                            continue;
                        }
                        reste = Delegate.Combine(reste, invocation);
                    }
                    if (retire) champ.SetValue(source, reste);
                }
            }
        }
        catch { /* Retrait au mieux. */ }
    }

    private static void SurStatutGenerateur(object? sender, EventArgs e)
    {
        try
        {
            if (sender is not ItemContainerGenerator generateur) return;
            if (!Generateurs.TryGetValue(generateur, out Selector? s) || s == null) return;
            if (generateur.Status != GeneratorStatus.ContainersGenerated) return;
            Etat etat = EtatPour(s);
            if (etat.PoseEnCours) return;
            etat.PoseEnCours = true;
            try
            {
                CommencerChangement(s, out bool parNous);
                try
                {
                    RafraichirInfosStockees(s);
                    foreach (object? item in LireStockage(s))
                        PoserIsSelectedParIndex(s, item, true);
                    MaterialiserIndexInterne(s);
                }
                finally { if (parNous) NettoyerChangement(s); }
                etat.ConteneursEnAttente = false;
            }
            finally { etat.PoseEnCours = false; }
        }
        catch { /* Réplique au mieux : la prochaine génération réessaiera. */ }
    }

    private static void SurLayoutUpdatedGarde(object? sender, EventArgs e)
    {
        try
        {
            if (sender is not Selector s) return;
            Etat etat = EtatPour(s);
            if (!etat.ConteneursEnAttente || etat.PoseEnCours) return;
            etat.ConteneursEnAttente = false;
            etat.PoseEnCours = true;
            try
            {
                CommencerChangement(s, out bool parNous);
                try
                {
                    RafraichirInfosStockees(s);
                    foreach (object? item in LireStockage(s))
                        PoserIsSelectedParIndex(s, item, true);
                    MaterialiserIndexInterne(s);
                }
                finally { if (parNous) NettoyerChangement(s); }
            }
            finally { etat.PoseEnCours = false; }
        }
        catch { /* Refresh au mieux : la prochaine génération réessaiera. */ }
    }

    /// <summary>Après PrepareContainerForItemOverride natif (R-03) : retire le LayoutUpdated natif (AdjustNewContainers → EqualsEx hostile) et arme le refresh gardé.</summary>
    internal static void ApresPreparationConteneur(Selector s)
    {
        try
        {
            if (MethodeLayoutUpdatedNatif != null)
            {
                Delegate delegue = Delegate.CreateDelegate(
                    typeof(EventHandler), s, MethodeLayoutUpdatedNatif);
                s.LayoutUpdated -= (EventHandler)delegue;
            }
        }
        catch { /* Retrait au mieux : StatusChanged gardé reste. */ }
        EtatPour(s).ConteneursEnAttente = true;
    }

    /// <summary>Avant ClearContainerForItemOverride natif (R-03) : DataContext écrit null en entrée directe, la pose DisconnectedItem du générateur compare alors null→sentinelle (Object.Equals(hostile, sentinelle) lèverait).</summary>
    internal static void AvantNettoyageConteneur(DependencyObject element)
    {
        if (element is FrameworkElement)
            EcrireEntreeBrute(element, FrameworkElement.DataContextProperty, null);
    }

    // ---- SelectedItems consommateur ----
    // Le handler natif OnSelectedItemsCollectionChanged
    // (abonne dans le ctor Selector) exécute Begin/End ;
    // End -> UpdateSelectedItems crée une table transitoire
    // au comparateur natif (UsesItemHashCodes hérité du
    // stockage principal) : GetHashCode/EqualsEx hostile
    // lèvent vers le consommateur qui manipule
    // SelectedItems. On remplace le handler : chemin
    // bénin = handler natif invoqué tel quel (sémantique
    // native, y compris le refus Single) ; chemin hostile
    // = réconciliation gardée par référence depuis la
    // collection utilisateur, sans End natif.
    private static readonly ConditionalWeakTable<Selector, object> HandlersSelectedItemsRemplaces = new();

    internal static void RemplacerHandlerSelectedItems(Selector s)
    {
        try
        {
            if (s is not ListBox liste) return;
            if (HandlersSelectedItemsRemplaces.TryGetValue(s, out _)) return;
            HandlersSelectedItemsRemplaces.Add(s, new object());
            System.Collections.Specialized.INotifyCollectionChanged collection =
                (System.Collections.Specialized.INotifyCollectionChanged)liste.SelectedItems;
            MethodInfo? natif = typeof(Selector).GetMethod(
                "OnSelectedItemsCollectionChanged",
                BindingFlags.NonPublic | BindingFlags.Instance);
            if (natif != null)
            {
                Delegate delegue = Delegate.CreateDelegate(
                    typeof(System.Collections.Specialized.NotifyCollectionChangedEventHandler), s, natif);
                collection.CollectionChanged -=
                    (System.Collections.Specialized.NotifyCollectionChangedEventHandler)delegue;
            }
            collection.CollectionChanged += (sender, e) => SurSelectedItemsUtilisateur(liste, e);
        }
        catch { /* Au mieux : le handler natif reste. */ }
    }

    private static void SurSelectedItemsUtilisateur(
        ListBox liste, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        // THR-06 : réconciliation de sélection (DP, stockage
        // natif) sur le thread UI seulement ; SelectedItems
        // muté en arrière-plan (collection synchronisée)
        // livrait ce handler hors thread.
        if (!liste.Dispatcher.CheckAccess())
        {
            try
            {
                liste.Dispatcher.BeginInvoke(
                    new Action(() => SurSelectedItemsUtilisateur(liste, e)));
            }
            catch { /* Dispatcher en arrêt */ }
            return;
        }
        try
        {
            if (EtatPour(liste).PoseEnCours) return;
            if (ChangementEtrangerActif(liste)) return;
            bool hostile = false;
            foreach (object? item in liste.SelectedItems)
            {
                if (ItemHostileSelection(item)) { hostile = true; break; }
                IndexEgal(liste, item, out bool leve);
                if (leve) { hostile = true; break; }
            }
            if (!hostile)
            {
                foreach (object? stocke in LireStockage(liste))
                    if (ItemHostileSelection(stocke)) { hostile = true; break; }
            }
            if (!hostile || liste.SelectionMode == SelectionMode.Single)
            {
                // Bénin (ou Single : refus natif ChangingCollectionNotSupported
                // avant toute comparaison) : handler natif tel quel.
                MethodInfo? natif = typeof(Selector).GetMethod(
                    "OnSelectedItemsCollectionChanged",
                    BindingFlags.NonPublic | BindingFlags.Instance);
                natif?.Invoke(liste, new object?[] { liste.SelectedItems, e });
                return;
            }
            var cibles = new List<object?>();
            foreach (object? item in liste.SelectedItems)
            {
                if (IndexReference(liste, item) >= 0)
                {
                    if (!ContientReference(cibles, item)) cibles.Add(item);
                }
                else
                {
                    int indexEgal = IndexEgal(liste, item, out _);
                    if (indexEgal >= 0)
                    {
                        object? instance = ItemAIndex(liste, indexEgal, out bool ok);
                        if (ok && !ContientReference(cibles, instance)) cibles.Add(instance);
                    }
                }
            }
            AppliquerSelection(liste, cibles, propager: false);
            VerifierSelection(liste);
        }
        catch
        {
            try { ReparerApresItems(liste); }
            catch { /* Réparation au mieux. */ }
        }
    }

    /// <summary>Enregistre les class handlers Selected/Unselected gardés sur un type Selector custom (R-04, appelés des constructeurs statiques).</summary>
    internal static void EnregistrerHandlersSelection(Type type)
    {
        try
        {
            EventManager.RegisterClassHandler(type, Selector.SelectedEvent,
                new RoutedEventHandler((sender, e) => SurSelectionConteneur(sender, e, true)));
            EventManager.RegisterClassHandler(type, Selector.UnselectedEvent,
                new RoutedEventHandler((sender, e) => SurSelectionConteneur(sender, e, false)));
        }
        catch { /* Au mieux : les autres gardes restent. */ }
    }

    // Préempte NotifyIsSelectedChanged natif quand un
    // hostile est impliqué (R-04) : le class handler du
    // type dérivé court avant celui de Selector ; Handled
    // empêche le End natif. Parité Notify : fenêtre active
    // ou conteneur en nettoyage = Handled sans action.
    private static void SurSelectionConteneur(object sender, RoutedEventArgs e, bool selectionne)
    {
        try
        {
            if (sender is not Selector s) return;
            if (EtatPour(s).PoseEnCours || ChangementEtrangerActif(s))
            {
                e.Handled = true;
                return;
            }
            if (e.OriginalSource is not FrameworkElement conteneur) return;
            try
            {
                if (ReferenceEquals(ChampClearing?.GetValue(s), conteneur))
                {
                    e.Handled = true;
                    return;
                }
            }
            catch { /* Champ illisible : poursuite gardée. */ }
            int index;
            try { index = s.ItemContainerGenerator.IndexFromContainer(conteneur); }
            catch { return; }
            if (index < 0) return;
            object? item = ItemAIndex(s, index, out bool ok);
            if (!ok) return;
            if (!EstImplique(s, item, item)) return;
            if (selectionne)
            {
                if (s is ListBox liste && liste.SelectionMode != SelectionMode.Single)
                    AjouterSelection(s, item);
                else
                    AppliquerSelection(s, new List<object?> { item }, propager: false);
            }
            else
            {
                RetirerSelection(s, item);
            }
            VerifierSelection(s);
            e.Handled = true;
        }
        catch
        {
            // Jamais vers le Dispatcher : réparation puis
            // événement consommé (le natif ne doit pas
            // retenter son End sur le même geste).
            try
            {
                if (sender is Selector s2) ReparerApresItems(s2);
            }
            catch { /* Réparation au mieux. */ }
            e.Handled = true;
        }
    }

    private static void SurDeviseChangee(object? sender, EventArgs e)
    {
        try
        {
            if (sender is not ItemCollection collection) return;
            if (!Collections.TryGetValue(collection, out Selector? s) || s == null) return;
            bool synchronise;
            try { synchronise = s.IsSynchronizedWithCurrentItem == true; }
            catch { return; }
            if (!synchronise) return;
            // Décision 5 : un hostile sélectionné retiré de
            // la source efface la sélection — la devise qui
            // glisse sur l'item suivant ne la transfère pas.
            foreach (object? stocke in LireStockage(s))
            {
                if (ItemHostileSelection(stocke) && IndexReference(s, stocke) < 0)
                {
                    AppliquerSelection(s, new List<object?>(), propager: false);
                    return;
                }
            }
            int position;
            try { position = s.Items.CurrentPosition; }
            catch { return; }
            if (position < 0)
            {
                if (LireStockage(s).Count > 0)
                    AppliquerSelection(s, new List<object?>(), propager: false);
                return;
            }
            object? item = ItemAIndex(s, position, out bool ok);
            if (!ok) return;
            List<object?> stockage = LireStockage(s);
            if (stockage.Count == 1 && ContientReference(stockage, item))
            {
                MaterialiserIndex(s);
                return;
            }
            if (EstImplique(s, item, item))
            {
                AppliquerSelection(s, new List<object?> { item }, propager: false);
            }
            else
            {
                try { s.SetCurrentValue(Selector.SelectedIndexProperty, position); }
                catch { AppliquerSelection(s, new List<object?> { item }, propager: false); }
            }
        }
        catch { /* Réplique au mieux. */ }
    }
}

/// <summary>
/// Garde de collage/dépôt des champs texte plain (re-vérification
/// cycle de vie/hostiles 2026-12-06) : un collage ou un dépôt
/// (le TextEditor lève Pasting pour les deux, IsDragDrop pour le
/// dépôt) dont le texte dépasse BornesSecurite.MaxCaracteresCollage
/// est refusé en entier. Avant, seuls les champs descendants du
/// RichTextBox avaient cette garde (CollagePlainRefuse) : un
/// texte géant collé dans TextBoxCustom / SearchBoxCustom /
/// AutoCompleteBoxCustom / le champ d'édition du ComboBox partait
/// en layout complet et gelait le thread UI. La troncature native
/// à MaxLength reste inchangée sous le plafond (parité TextBox) :
/// seule la borne globale refuse. Lecture du presse-papiers
/// gardée comme RichTextBoxCustom.LireTexteBrut : un IDataObject
/// hostile (autre processus, glisser-déposer) qui lève vaut
/// refus, jamais un crash du champ.
/// </summary>
/// <summary>
/// Raison d'un refus de collage/dépôt (événement PasteRefused des
/// champs de saisie) : le collage a été refusé EN ENTIER par un
/// plafond de la librairie — rien n'a été inséré, le champ est
/// inchangé.
/// </summary>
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

/// <summary>
/// Arguments de l'événement PasteRefused : un
/// collage ou un dépôt (glisser-déposer) vient d'être refusé en
/// entier par un plafond de la librairie. Événement de geste :
/// non retenu pendant un scope SilentUpdate.
/// </summary>
public class PasteRefusedEventArgs : RoutedEventArgs
{
    /// <summary>Crée les arguments du refus.</summary>
    public PasteRefusedEventArgs(RoutedEvent routedEvent, PasteRefusedReason reason,
        long attemptedLength, long capacity, bool isDragDrop)
        : base(routedEvent)
    {
        Reason = reason;
        AttemptedLength = attemptedLength;
        Capacity = capacity;
        IsDragDrop = isDragDrop;
    }

    /// <summary>Pourquoi le collage a été refusé.</summary>
    public PasteRefusedReason Reason { get; }

    /// <summary>
    /// Taille tentée : pour FieldCapacity, la longueur résultante
    /// qu'aurait eue le champ (retours de ligne retirés si le
    /// champ est mono-ligne, comme le natif) ; pour GlobalLimit
    /// et FormatRefused, la taille du contenu refusé (caractères,
    /// ou pixels pour une image). -1 quand la taille est inconnue
    /// (contenu illisible).
    /// </summary>
    public long AttemptedLength { get; }

    /// <summary>
    /// Capacité ou plafond dépassé (MaxLength du champ, plafond
    /// global ou plafond du format). -1 quand aucun plafond
    /// chiffré ne s'applique (format bloqué par politique).
    /// </summary>
    public long Capacity { get; }

    /// <summary>Vrai si le refus vient d'un dépôt (glisser-déposer), faux pour un collage.</summary>
    public bool IsDragDrop { get; }

    /// <summary>
    /// Appelle le handler typé directement (jamais DynamicInvoke :
    /// une exception du handler reste l'exception d'origine, pas
    /// emballée en TargetInvocationException — leçon VAL-13).
    /// </summary>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        if (genericHandler is PasteRefusedEventHandler handler)
            handler(genericTarget, this);
        else
            base.InvokeEventHandler(genericHandler, genericTarget);
    }
}

/// <summary>Handler de l'événement PasteRefused.</summary>
public delegate void PasteRefusedEventHandler(object sender, PasteRefusedEventArgs e);

/// <summary>
/// Arguments de l'événement LinkClicked de RichTextBoxCustom :
/// un vrai lien (Hyperlink) dont l'URL est autorisée vient
/// d'être cliqué dans la surface du contrôle. Uri et Text sont
/// des copies prises avant la levée : le handler peut modifier
/// ou retirer le contrôle sans affecter l'entonnoir. Poser
/// Handled = true empêche l'ouverture du navigateur par
/// défaut (l'application prend le relais) ; Handled = false
/// (ou aucun handler) conserve l'ouverture habituelle. Si le
/// handler lève une exception, elle se propage telle quelle
/// et le navigateur n'est pas ouvert (échec fermé).
/// </summary>
public class LinkClickedEventArgs : RoutedEventArgs
{
    /// <summary>Crée les arguments du clic de lien.</summary>
    public LinkClickedEventArgs(RoutedEvent routedEvent, Uri uri, string text,
        bool isTextTruncated)
        : base(routedEvent)
    {
        Uri = uri;
        Text = text;
        IsTextTruncated = isTextTruncated;
    }

    /// <summary>
    /// Destination du lien : absolue, schéma http, https ou
    /// mailto, validée au clic (longueur ≤ 8 192, aucun
    /// caractère de contrôle, mailto sans paramètre attach).
    /// Jamais null.
    /// </summary>
    public Uri Uri { get; }

    /// <summary>
    /// Texte visible du lien (libellé). "" si le lien ne
    /// contient pas de texte. Borné à 8 192 caractères : un
    /// libellé plus long est coupé et IsTextTruncated vaut
    /// true.
    /// </summary>
    public string Text { get; }

    /// <summary>Vrai si le libellé dépassait 8 192 caractères et a été coupé dans Text.</summary>
    public bool IsTextTruncated { get; }

    /// <summary>
    /// Appelle le handler typé directement (jamais DynamicInvoke :
    /// une exception du handler reste l'exception d'origine, pas
    /// emballée en TargetInvocationException — leçon VAL-13).
    /// </summary>
    protected override void InvokeEventHandler(Delegate genericHandler, object genericTarget)
    {
        if (genericHandler is LinkClickedEventHandler handler)
            handler(genericTarget, this);
        else
            base.InvokeEventHandler(genericHandler, genericTarget);
    }
}

/// <summary>Handler de l'événement LinkClicked.</summary>
public delegate void LinkClickedEventHandler(object sender, LinkClickedEventArgs e);

/// <summary>
/// Détail interne d'un refus de collage (raison + tailles),
/// partagé entre CollageTextePlain et les surfaces du
/// RichTextBox.
/// </summary>
internal readonly struct RefusCollage
{
    internal RefusCollage(PasteRefusedReason reason, long attemptedLength, long capacity)
    {
        Reason = reason;
        AttemptedLength = attemptedLength;
        Capacity = capacity;
    }

    internal PasteRefusedReason Reason { get; }
    internal long AttemptedLength { get; }
    internal long Capacity { get; }
}

internal static class CollageTextePlain
{
    // Cible de l'événement PasteRefused par champ gardé : le
    // handler Pasting reçoit le champ interne, mais l'événement
    // doit partir du contrôle propriétaire (le SearchBox, le
    // ComboBox…) avec SON RoutedEvent. Table faible : un champ
    // détaché sans Retirer ne retient rien.
    private sealed class CibleRefus
    {
        internal CibleRefus(UIElement proprietaire, RoutedEvent evenement)
        {
            Proprietaire = proprietaire;
            Evenement = evenement;
        }

        internal UIElement Proprietaire { get; }
        internal RoutedEvent Evenement { get; }
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Controls.TextBox, CibleRefus> CiblesRefus =
        new System.Runtime.CompilerServices.ConditionalWeakTable<Controls.TextBox, CibleRefus>();

    /// <summary>
    /// Branche la garde sur un champ (une fois, à sa création).
    /// Un refus lève l'événement PasteRefused du propriétaire.
    /// </summary>
    internal static void Garder(Controls.TextBox champ, UIElement proprietaire, RoutedEvent evenementRefus)
    {
        // Retrait avant ajout : Garder deux fois le même champ
        // (template réappliqué sur la même instance) empilait le
        // handler — Champ_Pasting tournait deux fois et PasteRefused
        // partait en double pour une seule tentative.
        DataObject.RemovePastingHandler(champ, Champ_Pasting);
        DataObject.AddPastingHandler(champ, Champ_Pasting);
        ProtegerDepot(champ);
        CiblesRefus.Remove(champ);
        CiblesRefus.Add(champ, new CibleRefus(proprietaire, evenementRefus));
    }

    /// <summary>
    /// Branche la seule garde de dépôt hostile sur un champ
    /// les champs sans événement
    /// PasteRefused (Numeric, Date, Time, FilePicker,
    /// ColorPicker, TagBox) reçoivent la sonde PreviewDrop
    /// sans la garde de collage. Idempotent par champ :
    /// RemoveHandler avant AddHandler (RA6.3).
    /// </summary>
    internal static void ProtegerDepot(Controls.TextBox champ)
    {
        champ.RemoveHandler(DragDrop.PreviewDropEvent,
            new DragEventHandler(Champ_PreviewDrop));
        champ.AddHandler(DragDrop.PreviewDropEvent,
            new DragEventHandler(Champ_PreviewDrop));
    }

    /// <summary>Retire la garde (détachement d'une partie de template, RA6.3).</summary>
    internal static void Retirer(Controls.TextBox champ)
    {
        DataObject.RemovePastingHandler(champ, Champ_Pasting);
        champ.RemoveHandler(DragDrop.PreviewDropEvent,
            new DragEventHandler(Champ_PreviewDrop));
        CiblesRefus.Remove(champ);
    }

    /// <summary>
    /// Lève l'événement PasteRefused sur le contrôle propriétaire
    /// du champ gardé. Points d'appel : gestes de collage/dépôt
    /// seulement, jamais pendant Measure/layout.
    /// </summary>
    internal static void LeverRefus(Controls.TextBox champ, RefusCollage refus, bool isDragDrop)
    {
        if (!CiblesRefus.TryGetValue(champ, out CibleRefus? cible)) return;
        try
        {
            cible.Proprietaire.RaiseEvent(new PasteRefusedEventArgs(
                cible.Evenement, refus.Reason, refus.AttemptedLength, refus.Capacity, isDragDrop));
        }
        catch (Exception ex)
        {
            // Un handler consommateur qui lève ne doit pas casser le
            // geste de collage en cours : le refus est déjà appliqué
            // (CancelCommand posé avant la levée sur tous les chemins),
            // l'exception du handler est tracée, pas propagée dans la
            // pile du TextEditor.
            Trace.TraceWarning(
                "CollageTextePlain : handler PasteRefused en exception ({0} : {1}) — refus déjà appliqué, geste terminé proprement.",
                ex.GetType().Name, ex.Message);
        }
    }

    private static void Champ_Pasting(object sender, DataObjectPastingEventArgs e)
    {
        // Déjà annulé en amont (handler de classe consommateur,
        // ou garde d'un ancêtre) : ne pas re-refuser —
        // PasteRefused doit partir exactement une fois par
        // tentative (re-vérification adverse 2026-12-06, même
        // garde que DescendantTexte_Pasting du RichTextBox).
        if (e.CommandCancelled) return;
        string? texte = LireTexteBrut(e.DataObject);
        // Champs plain autonomes (TextBoxCustom, SearchBox,
        // champ d'édition ComboBox, AutoCompleteBox) :
        // verdict Samuel du 2026-12-08 19:03 — troncature
        // native à MaxLength (parité TextBox WPF : le
        // TextEditor insère ce qui tient, sans PasteRefused).
        // Seuls le plafond global et le texte illisible
        // refusent en entier ici. Les surfaces gardées du
        // RichTextBox gardent le refus entier FieldCapacity
        // (SEC-40 C, CollagePlainRefuse).
        if (sender is Controls.TextBox champ)
        {
            if (Refuse(champ, texte, remplaceSelection: true,
                    refuserCapacite: false, out RefusCollage refus))
            {
                e.CancelCommand();
                LeverRefus(champ, refus, e.IsDragDrop);
            }
        }
        else if (texte == null
            || texte.Length > BornesSecurite.MaxCaracteresCollage)
        {
            e.CancelCommand();
        }
    }

    // Sonde de dépôt hostile : le Drop natif du TextEditor
    // appelle GetPasteApplyFormat, qui lit GetDataPresent SANS
    // garde avant de lever Pasting (sources WPF
    // TextEditorCopyPaste.cs:185/232) — un IDataObject hostile
    // (source de glisser du consommateur dont
    // GetDataPresent/GetData lève) plantait l'hôte avant que
    // notre garde Pasting puisse refuser. PreviewDrop (tunnel)
    // passe avant le Drop natif : on sonde les lectures que le
    // natif fera ; si elles lèvent, dépôt refusé proprement
    // (curseur interdit, PasteRefused si le champ est gardé). Si
    // la sonde passe, on ne touche à rien : le dépôt natif et la
    // garde Pasting appliquent leurs plafonds comme avant. Le
    // DragOver natif, lui, ne lit aucune donnée
    // (TextEditorDragDrop.AllowDragDrop, sources WPF) : pas de
    // sonde au survol.
    private static void Champ_PreviewDrop(object sender, DragEventArgs e)
    {
        if (e.Data == null) return;
        try
        {
            bool unicode = e.Data.GetDataPresent(DataFormats.UnicodeText);
            bool texte = e.Data.GetDataPresent(DataFormats.Text);
            if (unicode) _ = e.Data.GetData(DataFormats.UnicodeText);
            else if (texte) _ = e.Data.GetData(DataFormats.Text);
        }
        catch (Exception)
        {
            Trace.TraceWarning(
                "CollageTextePlain : dépôt refusé, l'objet de données a levé pendant la sonde.");
            e.Effects = DragDropEffects.None;
            e.Handled = true;
            if (sender is Controls.TextBox champ)
                LeverRefus(champ,
                    new RefusCollage(PasteRefusedReason.FormatRefused, -1, -1),
                    isDragDrop: true);
        }
    }

    // Refus des surfaces texte (SEC-25 ; verdict Samuel
    // du 2026-12-08 19:03 : troncature native pour les
    // champs plain, refus entier pour les surfaces
    // gardées du RichTextBox). Plafond global et texte
    // illisible refusent en entier partout. La capacité
    // MaxLength ne refuse en entier que si refuserCapacite
    // (surfaces gardées, SEC-40 C) ; sur les champs plain
    // autonomes, le collage passe et le TextEditor natif
    // tronque à MaxLength (parité TextBox, aucun
    // PasteRefused). Refus tracé : sans trace, le
    // consommateur ne distingue pas « refusé par
    // plafond » de « presse-papiers vide ».
    internal static bool Refuse(
        Controls.TextBox champ, string? texte, bool remplaceSelection,
        bool refuserCapacite, out RefusCollage refus)
    {
        refus = default;
        if (texte == null)
        {
            refus = new RefusCollage(PasteRefusedReason.FormatRefused, -1, -1);
            return true;
        }
        if (texte.Length > BornesSecurite.MaxCaracteresCollage)
        {
            Trace.TraceWarning(
                "CollageTextePlain : collage refusé, {0} caractères > plafond global {1}.",
                texte.Length, BornesSecurite.MaxCaracteresCollage);
            refus = new RefusCollage(PasteRefusedReason.GlobalLimit, texte.Length, BornesSecurite.MaxCaracteresCollage);
            return true;
        }
        int max = champ.MaxLength;
        if (max <= 0) return false;
        // Filtrage natif avant mesure : un champ mono-ligne retire
        // les retours de ligne avant d'appliquer MaxLength — mesurer
        // le texte brut refusait « ab\r\ncd » (6) dans un champ de
        // capacité 4 alors que le natif insère « abcd ».
        long longueurEfficace = texte.Length;
        if (!champ.AcceptsReturn)
        {
            longueurEfficace = 0;
            foreach (char c in texte)
                if (c != '\r' && c != '\n') longueurEfficace++;
        }
        long resultat = (long)champ.Text.Length + longueurEfficace
            - (remplaceSelection ? champ.SelectionLength : 0);
        if (refuserCapacite && resultat > max)
        {
            Trace.TraceWarning(
                "CollageTextePlain : collage refusé, résultat {0} caractères > MaxLength {1} (refus entier, pas de troncature).",
                resultat, max);
            refus = new RefusCollage(PasteRefusedReason.FieldCapacity, resultat, max);
            return true;
        }
        return false;
    }

    // Déplacement interne : glisser la sélection du champ dans
    // le même champ déduit la sélection source (longueur nette
    // inchangée) — sans déduction, un déplacement que le natif
    // accepte était refusé dès que texte + sélection dépassait
    // MaxLength. Signature : texte déposé == sélection courante
    // et Move permis. Un dépôt externe au texte identique par
    // coïncidence déduit à tort : le natif tronquerait alors
    // l'insertion à MaxLength au lieu du refus — écart borné à
    // cette coïncidence.
    internal static bool EstDeplacementInterne(
        Controls.TextBox champ, DragEventArgs e, string? texte)
        => texte != null
            && champ.SelectionLength > 0
            && string.Equals(texte, champ.SelectedText, StringComparison.Ordinal)
            && (e.AllowedEffects & DragDropEffects.Move) != 0;

    private static string? LireTexteBrut(IDataObject? source)
    {
        if (source == null) return null;
        try
        {
            if (source.GetDataPresent(DataFormats.UnicodeText)
                && source.GetData(DataFormats.UnicodeText) is string unicode)
            {
                return unicode;
            }
            if (source.GetDataPresent(DataFormats.Text)
                && source.GetData(DataFormats.Text) is string texte)
            {
                return texte;
            }
        }
        catch (Exception)
        {
            return null;
        }
        return null;
    }
}
/// <summary>
/// Helpers SecureString partagés par PasswordBoxCustom et
/// PasswordRevealCustom (v59, lot 3 — alignement sur le
/// PasswordBox de WPF). Logique pure : création (null = vide),
/// égalité sans matérialiser de chaîne (tampons BSTR effacés),
/// copie défensive, préfixe borné. Aucune valeur n'est jamais
/// journalisée ici.
/// </summary>
internal static class SecurePasswordHelper
{
    // Plafond dur de SecureString : AppendChar lève
    // ArgumentOutOfRangeException au-delà (crash SEC-20 sur un
    // mot de passe de 100001 caractères). Le PasswordBox de base
    // lève aussi dans ce cas ; la librairie tronque plutôt que
    // de planter (durcissement : aucune entrée ne doit crasher
    // l'hôte). Les contrôles retiennent la longueur posée pour
    // que la borne de validation regex (100000) voie toujours
    // le dépassement.
    internal const int LongueurMaxSecureString = 65536;

    // Crée un SecureString depuis une chaîne (null = vide),
    // tronquée à LongueurMaxSecureString. La chaîne source reste
    // celle de l'appelant : inévitable à cette frontière,
    // documentée sur Password.
    internal static SecureString CreerSecureString(string? valeur)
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

    // Égalité de deux SecureString sans créer de chaîne : les
    // tampons BSTR sont comparés caractère par caractère puis
    // effacés (ZeroFreeBSTR). Logique pure, extraite en console.
    // Audit 2026-12-05 : comparaison à temps constant à longueur
    // égale (accumulation XOR sans sortie anticipée : l'ancien
    // retour au premier caractère différent fuyait la longueur
    // du préfixe commun par le temps de réponse) et tampons
    // imbriqués (si le second SecureStringToBSTR levait, le
    // premier tampon en clair n'était jamais effacé).
    internal static bool SecureStringsEgaux(SecureString a, SecureString b)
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

    // Copie défensive : nouveau SecureString, mêmes caractères,
    // tampon intermédiaire effacé. Logique pure, extraite.
    internal static SecureString CopierSecureString(SecureString source)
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

    // Les maxCaracteres premiers caractères en chaîne transitoire
    // (bornée : la validation regex ne matérialise jamais un mot
    // de passe géant). Le tampon BSTR est effacé ; la chaîne
    // retournée, elle, ne peut pas l'être (voir Password).
    internal static string ExtrairePrefixe(SecureString source, int maxCaracteres)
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
