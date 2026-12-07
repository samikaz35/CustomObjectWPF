// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de TagBoxCustom.cs:1263 le 2026-12-07 — adaptations : plafonds de sécurité (v59, lot 2C : tag 1024, lot 1000 ajouts / 10000 morceaux, total 5000 ; lot 3B : refusés 100000), verbatim.
// Extrait de TagBoxCustom.cs:1293 le 2026-12-07 — adaptations : verbatim (miroir de présence O(1), v59 lot 2C).
// Extrait de TagBoxCustom.cs:1306 le 2026-12-07 — adaptations : verbatim.
// Extrait de TagBoxCustom.cs:1313 le 2026-12-07 — adaptations : verbatim.
// Extrait de TagBoxCustom.cs:1325 le 2026-12-07 — adaptations : verbatim (présence O(1) + filet de resynchronisation).
// Extrait de TagBoxCustom.cs:1359 le 2026-12-07 — adaptations : verbatim sauf visibilité (rognage par indices + longueur max, v59 lots 2C/3B : aucun candidat géant matérialisé).
// Extrait de TagBoxCustom.cs:1393 le 2026-12-07 — adaptations : verbatim sauf visibilité (MaxTags borné au plafond total).
// Extrait de TagBoxCustom.cs:1402 le 2026-12-07 — adaptations : verbatim sauf visibilité (plages des morceaux sans matérialisation, v59 lot 3B : bornage avant allocation).
// Extrait de TagBoxCustom.cs:1429 le 2026-12-07 — adaptations : verbatim sauf visibilité (découpage paresseux borné, v59 lot 2C : même résultat que Split, sans le tableau complet ; réimplémenté sur DecouperEnPlages au lot 3B).
// Extrait de TagBoxCustom.cs:1545 le 2026-12-07 — adaptations : verbatim sauf visibilité (texte de pastille plafonné).
// Extrait de TagBoxCustom.cs:1442 le 2026-12-07 — adaptations : verbatim sauf visibilité (séparateur du candidat de collage virtuel, v59 lot 3B).
// Extrait de TagBoxCustom.cs:1466 le 2026-12-07 — adaptations : verbatim sauf visibilité (morceaux du collage bornés avant allocation, v59 lot 3B : candidat jamais matérialisé).
// Extrait de TagBoxCustom.cs:2144 le 2026-12-07 — adaptations : corps UI TryAddTagCore (TPL-10 : le TryAddTag public renvoie en synchrone sur le Dispatcher ; le simulateur n'a pas de Dispatcher, il extrait le corps UI) + MiroirAjouter(tag) et RebuildTags() après l'ajout : simule le CollectionChanged réel (Tags_CollectionChanged met le miroir à jour puis RebuildTags, suspendu pendant un lot v58). Le renvoi inter-thread est prouvé par le scénario harnais TPL-10.
// Extrait de TagBoxCustom.cs:2284 le 2026-12-07 — adaptations : corps UI AddTagsFromTextCore (TPL-10, même principe que TryAddTag) : séparateurs , ; tabulation et retours, rebuild regroupé en lot ; v59 lot 2C : plafonds par lot ; lot 3B : plages bornées avant allocation via DecouperEnPlages.
// Extrait de TagBoxCustom.cs:2412 le 2026-12-07 — adaptations : corps UI RemoveTagCore (TPL-10, même principe que TryAddTag) + MiroirRetirer(tag) quand le retrait réussit : simule le CollectionChanged réel (v59, lot 2C).
// Extrait de TagBoxCustom.cs:398 le 2026-12-07 — adaptations : verbatim sauf visibilité (NaN/infini/négatif -> 0, v58).
// Extrait de TagBoxCustom.cs:3826 le 2026-12-07 — adaptations : verbatim sauf visibilité (largeur cible stable : reste - 1 px de jeu, v58 anti-oscillation).
// Extrait de TagBoxCustom.cs:281 le 2026-12-07 — adaptations : plafond du texte d'aide (v59, lot 3B : 256 caractères), verbatim sauf visibilité.
// Extrait de TagBoxCustom.cs:287 le 2026-12-07 — adaptations : verbatim sauf visibilité (watermark plafonné, v59 lot 3B).

#nullable enable

using System;
using System.Collections.Generic;
using System.Text;

namespace StressConsole.Extractions;

// Simulateur TagBox : ObservableCollection<string> -> List<string>
// (Contains/Add/Remove/Count ont la même sémantique pour des
// chaînes : égalité ordinale par défaut dans les deux cas).
// RebuildTags est un compteur : il prouve le regroupement
// des rebuilds en lot (v58, W8 : un seul rebuild par collage).
public sealed class TagBoxSim
{
    public List<string>? Tags { get; set; } = new();
    public bool AllowDuplicates { get; set; }
    public int MaxTags { get; set; }
    public int NombreRebuilds { get; private set; }
    public int NombreSyncsIncrementales { get; private set; }
    private static readonly char[] SeparateursTags = { ',', ';', '\t', '\r', '\n' };
    private int _suspensionsRebuild;
    private bool _rebuildEnAttente;
    private readonly Dictionary<string, int> _miroirTags = new(StringComparer.Ordinal);
    private int _miroirTotal;
    // Simulateur sans abonnement INCC : toujours faux, ContientTag reconstruit le miroir (résultats identiques, CS0649 évité par l'initialisation explicite).
    private bool _tagsAbonnee = false;
    private void RebuildTags() { if (_suspensionsRebuild > 0) { _rebuildEnAttente = true; return; } NombreRebuilds++; }
    // Fin de lot (SEC-18) : les lots du simulateur sont des
    // ajouts en fin seulement (TryAddTag) — la sync
    // incrémentale réelle s'applique, aucun rebuild.
    private void TerminerLotPastilles() { NombreSyncsIncrementales++; }
    internal const int LongueurMaxTag = 1024;
    internal const int PlafondAjoutsParLot = 1000;
    internal const int PlafondMorceauxParLot = 10000;
    // PlafondCaracteresRefuses : borne le texte des morceaux
    // refusés remis dans le champ après un collage — le champ ne
    // devient pas un dépôt de texte géant (constante du lot 3B ;
    // le littéral 100000 du lot 2C, valeur inchangée).
    internal const int PlafondCaracteresRefuses = 100000;
    internal const int PlafondTotalTags = 5000;
    private void ReconstruireMiroir()
    {
        _miroirTags.Clear();
        _miroirTotal = 0;
        if (Tags == null) return;
        foreach (string? tag in Tags)
        {
            _miroirTotal++;
            if (tag == null) continue;
            _miroirTags[tag] = _miroirTags.TryGetValue(tag, out int n) ? n + 1 : 1;
        }
    }
    private void MiroirAjouter(object? item)
    {
        _miroirTotal++;
        if (item is string tag)
            _miroirTags[tag] = _miroirTags.TryGetValue(tag, out int n) ? n + 1 : 1;
    }
    private void MiroirRetirer(object? item)
    {
        _miroirTotal--;
        if (item is string tag && _miroirTags.TryGetValue(tag, out int n))
        {
            if (n <= 1) _miroirTags.Remove(tag);
            else _miroirTags[tag] = n - 1;
        }
    }
    private bool ContientTag(string tag)
    {
        if (Tags == null) return false;
        // Hors arbre (re-vérification INCC faible) : désabonné,
        // le miroir n'est plus tenu à jour et le filet de compte
        // ne suffit pas — des mutations directes à compte net
        // nul (Replace, Add + Remove) le laissent périmé à
        // compte égal (doublon accepté, tag disparu refusé).
        // Reconstruction avant de répondre tant que
        // l'abonnement ne tient pas le miroir ; coût O(n) par
        // appel détaché, borné au plafond de tags.
        if (!_tagsAbonnee || _miroirTotal != Tags.Count) ReconstruireMiroir();
        return _miroirTags.ContainsKey(tag);
    }
    public static string? NormaliserTag(string? texte)
    {
        if (texte == null) return null;
        int debut = 0;
        int fin = texte.Length;
        while (debut < fin && char.IsWhiteSpace(texte[debut])) debut++;
        while (fin > debut && char.IsWhiteSpace(texte[fin - 1])) fin--;
        int longueur = fin - debut;
        if (longueur == 0 || longueur > LongueurMaxTag) return null;
        for (int i = debut; i < fin; i++)
        {
            char c = texte[i];
            if (c == ',' || c == ';' || c < 32
                || (c >= '\u007F' && c <= '\u009F')
                || (c >= '\u202A' && c <= '\u202E')
                || (c >= '\u2066' && c <= '\u2069'))
                return null;
            if (char.IsHighSurrogate(c))
            {
                if (i + 1 >= fin || !char.IsLowSurrogate(texte[i + 1])) return null;
                i++;
            }
            else if (char.IsLowSurrogate(c))
            {
                return null;
            }
        }
        return texte.Substring(debut, longueur);
    }
    public static int LimiteEffectiveTags(int maxTags) =>
        maxTags > 0 ? Math.Min(maxTags, PlafondTotalTags) : PlafondTotalTags;
    public static IEnumerable<(int Debut, int Longueur)> DecouperEnPlages(string texte, int maxMorceaux)
    {
        int debut = 0;
        int produits = 0;
        while (produits < maxMorceaux)
        {
            int sep = texte.IndexOfAny(SeparateursTags, debut);
            if (sep < 0)
            {
                yield return (debut, texte.Length - debut);
                yield break;
            }
            yield return (debut, sep - debut);
            produits++;
            debut = sep + 1;
        }
    }
    public static IEnumerable<string> DecouperEnMorceaux(string texte, int maxMorceaux)
    {
        foreach ((int debut, int longueur) in DecouperEnPlages(texte, maxMorceaux))
            yield return texte.Substring(debut, longueur);
    }
    public static string TextePastille(string? tag)
    {
        if (tag == null) return string.Empty;
        int longueur = Math.Min(tag.Length, LongueurMaxTag);
        bool tronque = tag.Length > LongueurMaxTag;
        if (tronque && longueur > 0 && char.IsHighSurrogate(tag[longueur - 1])) longueur--;
        StringBuilder? propre = null;
        for (int i = 0; i < longueur; i++)
        {
            char c = tag[i];
            bool paireValide = char.IsHighSurrogate(c)
                && i + 1 < longueur && char.IsLowSurrogate(tag[i + 1]);
            bool hostile = c < 32
                || (c >= '\u007F' && c <= '\u009F')
                || (c >= '\u202A' && c <= '\u202E')
                || (c >= '\u2066' && c <= '\u2069')
                || (char.IsSurrogate(c) && !paireValide);
            if (hostile)
            {
                propre ??= new StringBuilder(longueur + 1).Append(tag, 0, i);
                propre.Append('\uFFFD');
            }
            else
            {
                propre?.Append(c);
                if (paireValide)
                {
                    propre?.Append(tag[i + 1]);
                    i++;
                }
            }
        }
        string affiche = propre?.ToString() ?? tag.Substring(0, longueur);
        return tronque ? affiche + "…" : affiche;
    }
    public static bool ContientSeparateurCollage(string actuel, string colle, int debut, int longueurSelection)
    {
        if (actuel.IndexOfAny(SeparateursTags, 0, debut) >= 0) return true;
        if (colle.IndexOfAny(SeparateursTags) >= 0) return true;
        int reprise = debut + longueurSelection;
        return actuel.IndexOfAny(SeparateursTags, reprise, actuel.Length - reprise) >= 0;
    }
    public static IEnumerable<(string? Texte, int LongueurRognee)> MorceauxCollage(
        string actuel, string colle, int debut, int longueurSelection, int maxMorceaux)
    {
        int finPrefixe = debut;
        int finColle = debut + colle.Length;
        int reprise = debut + longueurSelection;
        int longueur = finColle + (actuel.Length - reprise);

        char Caractere(int i) =>
            i < finPrefixe ? actuel[i]
            : i < finColle ? colle[i - finPrefixe]
            : actuel[reprise + (i - finColle)];

        int SeparateurSuivant(int depuis)
        {
            if (depuis < finPrefixe)
            {
                int i = actuel.IndexOfAny(SeparateursTags, depuis, finPrefixe - depuis);
                if (i >= 0) return i;
            }
            if (depuis < finColle)
            {
                int i = colle.IndexOfAny(SeparateursTags, Math.Max(depuis, finPrefixe) - finPrefixe);
                if (i >= 0) return finPrefixe + i;
            }
            int j = actuel.IndexOfAny(SeparateursTags, reprise + Math.Max(0, depuis - finColle));
            return j >= 0 ? finColle + (j - reprise) : -1;
        }

        string Materialiser(int debutRogne, int finRognee)
        {
            var sb = new StringBuilder(finRognee - debutRogne);
            if (debutRogne < finPrefixe)
                sb.Append(actuel, debutRogne, Math.Min(finRognee, finPrefixe) - debutRogne);
            int debutColle = Math.Max(debutRogne, finPrefixe);
            if (debutColle < Math.Min(finRognee, finColle))
                sb.Append(colle, debutColle - finPrefixe, Math.Min(finRognee, finColle) - debutColle);
            int debutSuffixe = Math.Max(debutRogne, finColle);
            if (debutSuffixe < finRognee)
                sb.Append(actuel, reprise + (debutSuffixe - finColle), finRognee - debutSuffixe);
            return sb.ToString();
        }

        int debutMorceau = 0;
        int produits = 0;
        while (produits < maxMorceaux)
        {
            int sep = SeparateurSuivant(debutMorceau);
            int finMorceau = sep < 0 ? longueur : sep;
            int debutRogne = debutMorceau;
            int finRognee = finMorceau;
            while (debutRogne < finRognee && char.IsWhiteSpace(Caractere(debutRogne))) debutRogne++;
            while (finRognee > debutRogne && char.IsWhiteSpace(Caractere(finRognee - 1))) finRognee--;
            int longueurRognee = finRognee - debutRogne;
            yield return (
                longueurRognee <= PlafondCaracteresRefuses ? Materialiser(debutRogne, finRognee) : null,
                longueurRognee);
            if (sep < 0) yield break;
            produits++;
            debutMorceau = sep + 1;
        }
    }
    public bool TryAddTag(string? texte)
    {
        if (Tags == null) return false;
        string? tag = NormaliserTag(texte);
        if (tag == null) return false;
        if (!AllowDuplicates && ContientTag(tag)) return false;
        if (Tags.Count >= LimiteEffectiveTags(MaxTags)) return false;
        Tags.Add(tag); MiroirAjouter(tag); RebuildTags();
        return true;
    }
    public int AddTagsFromText(string? texte)
    {
        if (string.IsNullOrEmpty(texte)) return 0;
        int ajoutes = 0;
        _suspensionsRebuild++;
        try
        {
            foreach ((int debutMorceau, int longueurMorceau) in DecouperEnPlages(texte, PlafondMorceauxParLot))
            {
                if (ajoutes >= PlafondAjoutsParLot) break;
                // Bornage avant allocation (v59, lot 3B) : la plage
                // rognée est calculée par indices ; seul un candidat
                // de longueur acceptable est matérialisé. TryAddTag
                // refuserait les autres de toute façon (NormaliserTag),
                // sans effet de bord : comptes inchangés.
                int debutRogne = debutMorceau;
                int finRognee = debutMorceau + longueurMorceau;
                while (debutRogne < finRognee && char.IsWhiteSpace(texte[debutRogne])) debutRogne++;
                while (finRognee > debutRogne && char.IsWhiteSpace(texte[finRognee - 1])) finRognee--;
                int longueurRognee = finRognee - debutRogne;
                if (longueurRognee == 0 || longueurRognee > LongueurMaxTag) continue;
                if (TryAddTag(texte.Substring(debutRogne, longueurRognee))) ajoutes++;
            }
        }
        finally
        {
            _suspensionsRebuild--;
            if (_suspensionsRebuild == 0 && _rebuildEnAttente)
            {
                _rebuildEnAttente = false;
                TerminerLotPastilles();
            }
        }
        return ajoutes;
    }
    public bool RemoveTag(string tag)
    {
        if (Tags == null) return false;
        bool retire = Tags.Remove(tag); if (retire) MiroirRetirer(tag); return retire;
    }
    public static double AssainirEspacement(double valeur)
    {
        return double.IsNaN(valeur) || double.IsInfinity(valeur) || valeur < 0 ? 0.0 : Math.Min(valeur, 10000);
    }
    public static double CalculerLargeurSaisie(double largeurPanneau, double ligneOccupee)
    {
        if (double.IsNaN(largeurPanneau) || double.IsInfinity(largeurPanneau) || largeurPanneau <= 0)
            return -1;
        double ligne = double.IsNaN(ligneOccupee) || ligneOccupee < 0 ? 0 : ligneOccupee;
        double reste = largeurPanneau - ligne;
        return reste >= 80
            ? Math.Max(80, reste - 1)
            : Math.Max(80, largeurPanneau - 1);
    }
    public const int LongueurMaxWatermark = 256;
    public static string? PlafonnerWatermark(string? texte) =>
        texte == null || texte.Length <= LongueurMaxWatermark
            ? texte
            : texte.Substring(0, char.IsHighSurrogate(texte[LongueurMaxWatermark - 1])
                ? LongueurMaxWatermark - 1
                : LongueurMaxWatermark);
}
