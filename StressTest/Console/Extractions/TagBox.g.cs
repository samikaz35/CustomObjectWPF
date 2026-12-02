// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de TagBoxCustom.cs:988 le 2026-12-02 — adaptations : verbatim + RebuildTags() après l'ajout : simule le CollectionChanged réel (Tags_CollectionChanged -> RebuildTags, suspendu pendant un lot v58).
// Extrait de TagBoxCustom.cs:1025 le 2026-12-02 — adaptations : verbatim (v58 : séparateurs , ; tabulation et retours, rebuild regroupé en lot).
// Extrait de TagBoxCustom.cs:1053 le 2026-12-02 — adaptations : verbatim.
// Extrait de TagBoxCustom.cs:268 le 2026-12-02 — adaptations : verbatim sauf visibilité (NaN/infini/négatif -> 0, v58).
// Extrait de TagBoxCustom.cs:1736 le 2026-12-02 — adaptations : verbatim sauf visibilité (largeur cible stable : reste - 1 px de jeu, v58 anti-oscillation).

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
    private void RebuildTags() { if (_suspensionsRebuild > 0) { _rebuildEnAttente = true; return; } NombreRebuilds++; }
    public bool TryAddTag(string? texte)
    {
        if (Tags == null) return false;
        string tag = (texte ?? string.Empty).Trim();
        if (tag.Length == 0) return false;
        if (!AllowDuplicates && Tags.Contains(tag)) return false;
        if (MaxTags > 0 && Tags.Count >= MaxTags) return false;
        Tags.Add(tag); RebuildTags();
        return true;
    }
    public int AddTagsFromText(string? texte)
    {
        if (string.IsNullOrEmpty(texte)) return 0;
        int ajoutes = 0;
        _suspensionsRebuild++;
        try
        {
            foreach (string morceau in texte.Split(SeparateursTags))
            {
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
        return Tags.Remove(tag);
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
