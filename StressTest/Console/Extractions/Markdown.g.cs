// Fichier généré par extraire.py — ne pas modifier à la main.
// Extrait de RichTextBoxCustom.cs:4266 le 2026-12-01 — adaptations : verbatim sauf visibilité.
// Extrait de RichTextBoxCustom.cs:4276 le 2026-12-01 — adaptations : verbatim sauf visibilité.
// Extrait de RichTextBoxCustom.cs:4287 le 2026-12-01 — adaptations : verbatim sauf visibilité (la segmentation est déjà pure dans l'original : aucun type WPF entre les marqueurs DEBUT/FIN SEGMENTATION PURE).
// Extrait de RichTextBoxCustom.cs:4199 le 2026-12-01 — adaptations : corps de ParseAvecCorrespondance sans la construction FlowDocument : le switch de création de blocs WPF et doc.Blocks.Add sont retirés, BlocSource(bloc, ...) devient un tuple (Debut, Longueur, Source, Genre) avec le même Substring(segment.Debut, segment.Longueur).
// Extrait de RichTextBoxCustom.cs:4558 le 2026-12-01 — adaptations : InlineCollection -> List<MorceauInline> aplatie : Run -> MorceauInline avec les drapeaux gras/italique des Span englobants (la récursion transmet gras:true / italique:true au lieu de créer un Span), Hyperlink -> MorceauInline avec Url = uri.AbsoluteUri (le clic OuvrirLien n'est pas extrait). Le balayage (IndexOf, ordre des marqueurs, récursion) est inchangé : mêmes recherches, même profondeur, même complexité.
// Extrait de RichTextBoxCustom.cs:4653 le 2026-12-01 — adaptations : verbatim.

#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;

namespace StressConsole.Extractions;

public static class MarkdownExtrait
{
    public enum GenreBlocMarkdown
    {
        Paragraphe,
        Titre,
        Citation,
        Regle,
        BlocCode,
        Liste
    }
    public sealed class SegmentMarkdown
    {
        public GenreBlocMarkdown Genre;
        public int Debut;     // offset du bloc dans la source
        public int Longueur;  // longueur de la source du bloc (sans le retour de ligne final)
        public int NiveauTitre;      // Titre seulement (1 à 3)
        public bool ListeNumerotee;  // Liste seulement
        public string Texte = string.Empty; // Paragraphe / Titre / Citation : texte à rendre
        public List<string> Lignes = new(); // BlocCode : lignes de code ; Liste : éléments
    }
    public static List<SegmentMarkdown> Segmenter(string markdown)
    {
        var segments = new List<SegmentMarkdown>();
        if (string.IsNullOrEmpty(markdown)) return segments;

        // Lignes de la source avec leurs offsets. Le contenu d'une
        // ligne exclut son retour de ligne (\n, et le \r d'un \r\n) :
        // c'est la ligne que l'ancien Parse voyait après son
        // Replace("\r\n", "\n").Split('\n').
        var debuts = new List<int>();
        var fins = new List<int>();
        var contenus = new List<string>();
        int debutLigne = 0;
        for (int i = 0; i <= markdown.Length; i++)
        {
            if (i == markdown.Length || markdown[i] == '\n')
            {
                bool terminee = i < markdown.Length;
                string contenu = markdown[debutLigne..i];
                if (terminee && contenu.EndsWith("\r", StringComparison.Ordinal))
                {
                    contenu = contenu[..^1];
                }
                debuts.Add(debutLigne);
                fins.Add(debutLigne + contenu.Length);
                contenus.Add(contenu);
                debutLigne = i + 1;
            }
        }

        var lignesParagraphe = new List<string>();
        int paragraphePremiereLigne = -1;
        int paragrapheDerniereLigne = -1;
        SegmentMarkdown? listeCourante = null;
        bool dansBlocCode = false;
        var lignesCode = new List<string>();
        int codePremiereLigne = -1;

        void ViderParagraphe()
        {
            if (lignesParagraphe.Count == 0) return;
            segments.Add(new SegmentMarkdown
            {
                Genre = GenreBlocMarkdown.Paragraphe,
                Debut = debuts[paragraphePremiereLigne],
                Longueur = fins[paragrapheDerniereLigne] - debuts[paragraphePremiereLigne],
                Texte = string.Join(" ", lignesParagraphe)
            });
            lignesParagraphe.Clear();
            paragraphePremiereLigne = -1;
            paragrapheDerniereLigne = -1;
        }

        void FermerListe()
        {
            listeCourante = null;
        }

        void AjouterElementListe(string texte, bool numerotee, int ligne)
        {
            if (listeCourante == null || listeCourante.ListeNumerotee != numerotee)
            {
                listeCourante = new SegmentMarkdown
                {
                    Genre = GenreBlocMarkdown.Liste,
                    ListeNumerotee = numerotee,
                    Debut = debuts[ligne]
                };
                segments.Add(listeCourante);
            }
            SegmentMarkdown liste = listeCourante!;
            liste.Lignes.Add(texte);
            liste.Longueur = fins[ligne] - liste.Debut;
        }

        void FermerBlocCode(int derniereLigne)
        {
            segments.Add(new SegmentMarkdown
            {
                Genre = GenreBlocMarkdown.BlocCode,
                Debut = debuts[codePremiereLigne],
                Longueur = fins[derniereLigne] - debuts[codePremiereLigne],
                Lignes = new List<string>(lignesCode)
            });
            lignesCode.Clear();
        }

        for (int index = 0; index < contenus.Count; index++)
        {
            string ligne = contenus[index];

            // Bloc de code clôturé par ``` (littéral, pas de formatage dedans).
            if (dansBlocCode)
            {
                if (ligne.TrimStart().StartsWith("```", StringComparison.Ordinal))
                {
                    dansBlocCode = false;
                    FermerBlocCode(index);
                }
                else
                {
                    lignesCode.Add(ligne);
                }
                continue;
            }
            if (ligne.TrimStart().StartsWith("```", StringComparison.Ordinal))
            {
                ViderParagraphe();
                FermerListe();
                dansBlocCode = true;
                codePremiereLigne = index;
                continue;
            }

            string coupe = ligne.TrimEnd();
            if (string.IsNullOrWhiteSpace(coupe))
            {
                ViderParagraphe();
                FermerListe();
                continue;
            }

            // Règle horizontale : ---, *** ou ___ (3 caractères ou plus, rien d'autre).
            string sansEspaces = coupe.Trim();
            if ((sansEspaces.Length >= 3 && sansEspaces.All(c => c == '-'))
                || (sansEspaces.Length >= 3 && sansEspaces.All(c => c == '*'))
                || (sansEspaces.Length >= 3 && sansEspaces.All(c => c == '_')))
            {
                ViderParagraphe();
                FermerListe();
                segments.Add(new SegmentMarkdown
                {
                    Genre = GenreBlocMarkdown.Regle,
                    Debut = debuts[index],
                    Longueur = fins[index] - debuts[index]
                });
                continue;
            }

            // Titres # / ## / ### (espace obligatoire après les #).
            int niveau = 0;
            int i = 0;
            while (i < coupe.Length && coupe[i] == '#') { niveau++; i++; }
            if (niveau >= 1 && niveau <= 3 && i < coupe.Length && coupe[i] == ' ')
            {
                ViderParagraphe();
                FermerListe();
                segments.Add(new SegmentMarkdown
                {
                    Genre = GenreBlocMarkdown.Titre,
                    NiveauTitre = niveau,
                    Debut = debuts[index],
                    Longueur = fins[index] - debuts[index],
                    Texte = coupe[(i + 1)..].Trim()
                });
                continue;
            }

            // Citation > ...
            if (coupe.StartsWith("> ", StringComparison.Ordinal) || coupe == ">")
            {
                ViderParagraphe();
                FermerListe();
                segments.Add(new SegmentMarkdown
                {
                    Genre = GenreBlocMarkdown.Citation,
                    Debut = debuts[index],
                    Longueur = fins[index] - debuts[index],
                    Texte = coupe.Length > 2 ? coupe[2..] : string.Empty
                });
                continue;
            }

            // Puces : - ou * suivis d'un espace.
            if (coupe.StartsWith("- ", StringComparison.Ordinal)
                || coupe.StartsWith("* ", StringComparison.Ordinal))
            {
                ViderParagraphe();
                AjouterElementListe(coupe[2..], false, index);
                continue;
            }

            // Numéros : 1. , 2. ... (n'importe quel nombre, comme en Markdown).
            int point = coupe.IndexOf(". ", StringComparison.Ordinal);
            if (point > 0 && int.TryParse(coupe[..point], out _))
            {
                ViderParagraphe();
                AjouterElementListe(coupe[(point + 2)..], true, index);
                continue;
            }

            // Ligne de texte : suite du paragraphe courant (les lignes
            // consécutives se collent avec un espace, comme en Markdown).
            FermerListe();
            if (lignesParagraphe.Count == 0) paragraphePremiereLigne = index;
            paragrapheDerniereLigne = index;
            lignesParagraphe.Add(coupe.Trim());
        }

        ViderParagraphe();
        if (dansBlocCode)
        {
            // Bloc ``` jamais refermé : on l'affiche quand même.
            FermerBlocCode(contenus.Count - 1);
        }
        return segments;
    }
    public static List<(int Debut, int Longueur, string Source, GenreBlocMarkdown Genre)> Correspondance(string markdown)
    {
        var blocs = new List<(int Debut, int Longueur, string Source, GenreBlocMarkdown Genre)>();
                if (string.IsNullOrEmpty(markdown)) return blocs;
        foreach (SegmentMarkdown segment in Segmenter(markdown))
        {
                        blocs.Add((segment.Debut, segment.Longueur, markdown.Substring(segment.Debut, segment.Longueur), segment.Genre));
        }
        return blocs;
        }

    // Morceau de texte inline aplati : remplace Run/Span/Hyperlink.
    // Gras/Italique = les Span englobants, Code = le Run Consolas,
    // Url = NavigateUri du Hyperlink (null = pas un lien).
    public sealed record MorceauInline(string Texte, bool Gras, bool Italique, bool Code, string? Url);
    public static void AjouterInline(List<MorceauInline> inlines, string texte, bool gras = false, bool italique = false)
    {
        int i = 0;
        while (i < texte.Length)
        {
            // Code `...` (littéral, pas de formatage dedans).
            if (texte[i] == '`')
            {
                int fin = texte.IndexOf('`', i + 1);
                if (fin > i + 1)
                {
                    inlines.Add(new MorceauInline(texte[(i + 1)..fin], gras, italique, true, null));
                    i = fin + 1;
                    continue;
                }
                inlines.Add(new MorceauInline("`", gras, italique, false, null));
                i++;
                continue;
            }

            // Gras **...** (vérifié avant l'italique simple).
            if (i + 1 < texte.Length && texte[i] == '*' && texte[i + 1] == '*')
            {
                int fin = texte.IndexOf("**", i + 2, StringComparison.Ordinal);
                if (fin > i + 2)
                {
                    AjouterInline(inlines, texte[(i + 2)..fin], true, italique);
                    i = fin + 2;
                    continue;
                }
                inlines.Add(new MorceauInline("**", gras, italique, false, null));
                i += 2;
                continue;
            }

            // Italique *...*.
            if (texte[i] == '*')
            {
                int fin = texte.IndexOf('*', i + 1);
                if (fin > i + 1)
                {
                    AjouterInline(inlines, texte[(i + 1)..fin], gras, true);
                    i = fin + 1;
                    continue;
                }
                inlines.Add(new MorceauInline("*", gras, italique, false, null));
                i++;
                continue;
            }

            // Lien [texte](url).
            if (texte[i] == '[')
            {
                int finTexte = texte.IndexOf(']', i + 1);
                if (finTexte > i + 1 && finTexte + 1 < texte.Length && texte[finTexte + 1] == '(')
                {
                    int finUrl = texte.IndexOf(')', finTexte + 2);
                    if (finUrl > finTexte + 2)
                    {
                        string libelle = texte[(i + 1)..finTexte];
                        string url = texte[(finTexte + 2)..finUrl];
                        if (Uri.TryCreate(url, UriKind.Absolute, out Uri? uri))
                        {
                            inlines.Add(new MorceauInline(libelle, gras, italique, false, uri.AbsoluteUri));
                            i = finUrl + 1;
                            continue;
                        }
                    }
                }
                inlines.Add(new MorceauInline("[", gras, italique, false, null));
                i++;
                continue;
            }

            // Texte brut jusqu'au prochain marqueur.
            int prochain = ProchainMarqueur(texte, i);
            inlines.Add(new MorceauInline(texte[i..prochain], gras, italique, false, null));
            i = prochain;
        }
    }
    private static int ProchainMarqueur(string texte, int depart)
    {
        for (int i = depart; i < texte.Length; i++)
        {
            char c = texte[i];
            if (c == '`' || c == '*' || c == '[') return i;
        }
        return texte.Length;
    }
}
