// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de TagBoxCustom.cs:964 le 2026-12-01 — adaptations : verbatim.
// Extrait de TagBoxCustom.cs:981 le 2026-12-01 — adaptations : verbatim.
// Extrait de TagBoxCustom.cs:996 le 2026-12-01 — adaptations : verbatim.

#nullable enable

using System;
using System.Collections.Generic;

namespace StressConsole.Extractions;

// Simulateur TagBox : ObservableCollection<string> -> List<string>
// (Contains/Add/Remove/Count ont la même sémantique pour des
// chaînes : égalité ordinale par défaut dans les deux cas).
public sealed class TagBoxSim
{
    public List<string>? Tags { get; set; } = new();
    public bool AllowDuplicates { get; set; }
    public int MaxTags { get; set; }
    public bool TryAddTag(string? texte)
    {
        if (Tags == null) return false;
        string tag = (texte ?? string.Empty).Trim();
        if (tag.Length == 0) return false;
        if (!AllowDuplicates && Tags.Contains(tag)) return false;
        if (MaxTags > 0 && Tags.Count >= MaxTags) return false;
        Tags.Add(tag);
        return true;
    }
    public int AddTagsFromText(string? texte)
    {
        if (string.IsNullOrEmpty(texte)) return 0;
        int ajoutes = 0;
        foreach (string morceau in texte.Split(','))
        {
            if (TryAddTag(morceau)) ajoutes++;
        }
        return ajoutes;
    }
    public bool RemoveTag(string tag)
    {
        if (Tags == null) return false;
        return Tags.Remove(tag);
    }
}
