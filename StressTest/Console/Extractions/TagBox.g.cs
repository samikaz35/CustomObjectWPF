// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de TagBoxCustom.cs:930 le 2026-12-02 — adaptations : plafonds de sécurité (v59, lot 2C : tag 1024, lot 1000 ajouts / 10000 morceaux, total 5000), verbatim.
// Extrait de TagBoxCustom.cs:955 le 2026-12-02 — adaptations : verbatim (miroir de présence O(1), v59 lot 2C).
// Extrait de TagBoxCustom.cs:968 le 2026-12-02 — adaptations : verbatim.
// Extrait de TagBoxCustom.cs:975 le 2026-12-02 — adaptations : verbatim.
// Extrait de TagBoxCustom.cs:987 le 2026-12-02 — adaptations : verbatim (présence O(1) + filet de resynchronisation).
// Extrait de TagBoxCustom.cs:998 le 2026-12-02 — adaptations : verbatim sauf visibilité (Trim + longueur max, v59 lot 2C).
// Extrait de TagBoxCustom.cs:1009 le 2026-12-02 — adaptations : verbatim sauf visibilité (MaxTags borné au plafond total).
// Extrait de TagBoxCustom.cs:1020 le 2026-12-02 — adaptations : verbatim sauf visibilité (découpage paresseux borné, v59 lot 2C : même résultat que Split, sans le tableau complet).
// Extrait de TagBoxCustom.cs:1046 le 2026-12-02 — adaptations : verbatim sauf visibilité (texte de pastille plafonné).
// Extrait de TagBoxCustom.cs:1163 le 2026-12-02 — adaptations : verbatim + MiroirAjouter(tag) et RebuildTags() après l'ajout : simule le CollectionChanged réel (Tags_CollectionChanged met le miroir à jour puis RebuildTags, suspendu pendant un lot v58).
// Extrait de TagBoxCustom.cs:1203 le 2026-12-02 — adaptations : verbatim (v58 : séparateurs , ; tabulation et retours, rebuild regroupé en lot ; v59 lot 2C : plafonds par lot via DecouperEnMorceaux).
// Extrait de TagBoxCustom.cs:1232 le 2026-12-02 — adaptations : verbatim + MiroirRetirer(tag) quand le retrait réussit : simule le CollectionChanged réel (v59, lot 2C).
// Extrait de TagBoxCustom.cs:272 le 2026-12-02 — adaptations : verbatim sauf visibilité (NaN/infini/négatif -> 0, v58).
// Extrait de TagBoxCustom.cs:1945 le 2026-12-02 — adaptations : verbatim sauf visibilité (largeur cible stable : reste - 1 px de jeu, v58 anti-oscillation).

#nullable enable

using System;
using System.Collections.Generic;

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
    private static readonly char[] SeparateursTags = { ',', ';', '\t', '\r', '\n' };
    private int _suspensionsRebuild;
    private bool _rebuildEnAttente;
    private readonly Dictionary<string, int> _miroirTags = new(StringComparer.Ordinal);
    private int _miroirTotal;
    private void RebuildTags() { if (_suspensionsRebuild > 0) { _rebuildEnAttente = true; return; } NombreRebuilds++; }
    internal const int LongueurMaxTag = 1024;
    internal const int PlafondAjoutsParLot = 1000;
    internal const int PlafondMorceauxParLot = 10000;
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
        if (_miroirTotal != Tags.Count) ReconstruireMiroir();
        return _miroirTags.ContainsKey(tag);
    }
    public static string? NormaliserTag(string? texte)
    {
        string tag = (texte ?? string.Empty).Trim();
        if (tag.Length == 0 || tag.Length > LongueurMaxTag) return null;
        return tag;
    }
    public static int LimiteEffectiveTags(int maxTags) =>
        maxTags > 0 ? Math.Min(maxTags, PlafondTotalTags) : PlafondTotalTags;
    public static IEnumerable<string> DecouperEnMorceaux(string texte, int maxMorceaux)
    {
        int debut = 0;
        int produits = 0;
        while (produits < maxMorceaux)
        {
            int sep = texte.IndexOfAny(SeparateursTags, debut);
            if (sep < 0)
            {
                yield return texte.Substring(debut);
                yield break;
            }
            yield return texte.Substring(debut, sep - debut);
            produits++;
            debut = sep + 1;
        }
    }
    public static string TextePastille(string? tag) =>
        tag == null ? string.Empty
        : tag.Length <= LongueurMaxTag ? tag
        : tag.Substring(0, LongueurMaxTag) + "…";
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
            foreach (string morceau in DecouperEnMorceaux(texte, PlafondMorceauxParLot))
            {
                if (ajoutes >= PlafondAjoutsParLot) break;
                if (TryAddTag(morceau)) ajoutes++;
            }
        }
        finally
        {
            _suspensionsRebuild--;
            if (_suspensionsRebuild == 0 && _rebuildEnAttente)
            {
                _rebuildEnAttente = false;
                RebuildTags();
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
        return double.IsNaN(valeur) || double.IsInfinity(valeur) || valeur < 0 ? 0.0 : valeur;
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
}
