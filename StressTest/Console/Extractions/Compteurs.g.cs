// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de RichTextBoxCustom.cs:1431 le 2026-12-02 — adaptations : verbatim sauf visibilité ; CompterMots (fenêtres) -> MarkdownExtrait.CompterMots (même fonction verbatim, extraite dans Markdown.g.cs). Compte par delta de fenêtre autour de l'édition, -1 = repli comptage complet (v58, lag à la frappe).
// Extrait de RichTextBoxCustom.cs:1556 le 2026-12-02 — adaptations : verbatim sauf visibilité ; CompterMots -> MarkdownExtrait.CompterMots. Compteurs d'édition de bloc par delta (base capturée au début d'édition, v58).
// Extrait de RichTextBoxCustom.cs:1536 le 2026-12-02 — adaptations : verbatim sauf visibilité. Référence brute-force (splice complet) : la librairie ne l'appelle plus par frappe depuis v58, les tests la gardent comme oracle du delta CompteursEditionBloc.
// Extrait de RichTextBoxCustom.cs:1589 le 2026-12-02 — adaptations : verbatim sauf visibilité. Retours du champ d'édition (CRLF) ramenés au style de la source (v58 : un bloc confirmé sans changement ne paraît plus modifié).

#nullable enable

using System;
using System.Text;

namespace StressConsole.Extractions;

public static class CompteursExtrait
{
    public static int CompterMotsIncremental(
        string ancien, string nouveau, int anciensMots,
        int offset, int supprimes, int ajoutes)
    {
        if (offset < 0 || supprimes < 0 || ajoutes < 0) return -1;
        if (offset + supprimes > ancien.Length) return -1;
        if (offset + ajoutes > nouveau.Length) return -1;
        if (ancien.Length - supprimes + ajoutes != nouveau.Length) return -1;
        // Préfixe et suffixe inchangés (comparaisons ordinales sans
        // allocation) : prouve que les offsets parlent bien des
        // mêmes caractères dans les deux textes.
        if (string.Compare(ancien, 0, nouveau, 0, offset, StringComparison.Ordinal) != 0)
            return -1;
        int suffixe = ancien.Length - (offset + supprimes);
        if (string.Compare(ancien, offset + supprimes, nouveau, offset + ajoutes,
                suffixe, StringComparison.Ordinal) != 0)
            return -1;
        int gauche = offset > 0 ? offset - 1 : offset;
        int ancienneFin = offset + supprimes;
        int nouvelleFin = offset + ajoutes;
        int ancienneFenetreFin = ancienneFin < ancien.Length ? ancienneFin + 1 : ancienneFin;
        int nouvelleFenetreFin = nouvelleFin < nouveau.Length ? nouvelleFin + 1 : nouvelleFin;
        string fenetreAncienne = ancien[gauche..ancienneFenetreFin];
        string fenetreNouvelle = nouveau[gauche..nouvelleFenetreFin];
        int mots = anciensMots
            - MarkdownExtrait.CompterMots(fenetreAncienne)
            + MarkdownExtrait.CompterMots(fenetreNouvelle);
        return mots >= 0 ? mots : -1;
    }
    public static (int Mots, int Caracteres) CompteursEditionBloc(
        string texte, int baseMots, int baseCaracteres,
        int debut, int longueur, string prefixe, string texteEdite)
    {
        if (debut < 0 || longueur < 0 || debut + longueur > texte.Length)
            return (baseMots, baseCaracteres);
        if (longueur == 0 && string.IsNullOrWhiteSpace(texteEdite))
            return (baseMots, baseCaracteres);
        int caracteres = baseCaracteres - longueur + prefixe.Length + texteEdite.Length;
        int gauche = debut > 0 ? debut - 1 : debut;
        int ancienneFin = debut + longueur;
        int ancienneFenetreFin = ancienneFin < texte.Length ? ancienneFin + 1 : ancienneFin;
        string fenetreAncienne = texte[gauche..ancienneFenetreFin];
        var fenetreNouvelle = new StringBuilder();
        if (debut > 0) fenetreNouvelle.Append(texte[debut - 1]);
        fenetreNouvelle.Append(prefixe);
        fenetreNouvelle.Append(texteEdite);
        if (ancienneFin < texte.Length) fenetreNouvelle.Append(texte[ancienneFin]);
        int mots = baseMots
            - MarkdownExtrait.CompterMots(fenetreAncienne)
            + MarkdownExtrait.CompterMots(fenetreNouvelle.ToString());
        return (mots >= 0 ? mots : baseMots, caracteres);
    }
    public static string TexteAvecEditionBloc(
        string texteActuel, int debut, int longueur, string prefixe, string texteEdite)
    {
        if (debut < 0 || longueur < 0 || debut + longueur > texteActuel.Length)
            return texteActuel;
        if (longueur == 0 && string.IsNullOrWhiteSpace(texteEdite))
            return texteActuel;
        return texteActuel[..debut] + prefixe + texteEdite
            + texteActuel[(debut + longueur)..];
    }
    public static string NormaliserRetoursEdition(string texteEdite, string reference)
    {
        if (reference.Contains("\r\n", StringComparison.Ordinal)) return texteEdite;
        return texteEdite.Replace("\r\n", "\n").Replace("\r", "\n");
    }
}
