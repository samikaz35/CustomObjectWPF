// CustomObjectWPF — MarkdownRenderer
//
// Rendu public du modèle Markdown (MarkdownParser) en
// FlowDocument WPF, extrait de l'ancien MarkdownHelper
// interne de RichTextBoxCustom : mêmes marges, mêmes
// couleurs, mêmes polices et même comportement de liens
// qu'avant, mais le rendu lit le modèle public
// (MarkdownDocument) au lieu de parser le texte. Un bloc du
// modèle donne exactement un Block WPF, dans le même ordre :
// c'est la correspondance bloc↔source dont le RichTextBox se
// sert pour révéler la source d'un bloc de l'aperçu. Les
// valeurs visuelles passent par MarkdownOptions (défauts =
// anciens visuels). Aucune interprétation HTML : le modèle
// ne contient que du texte, affiché tel quel dans des Run.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Navigation;

namespace CustomObjectWPF.Model;

/// <summary>
/// Rend un <see cref="MarkdownDocument"/> (produit par
/// <see cref="MarkdownParser"/>) en <see cref="FlowDocument"/> WPF
/// prêt à afficher (aperçu Markdown, lecture seule, etc.).
/// </summary>
/// <remarks>
/// <para>
/// Correspondance bloc à bloc : chaque <see cref="MarkdownBlock"/>
/// du modèle produit exactement un <see cref="Block"/> WPF (un
/// tableau GFM produit un <see cref="Table"/>), dans
/// le même ordre, sans ajout ni retrait. Un appelant peut donc
/// relier le i-ème bloc rendu au i-ème bloc du modèle (et, par
/// <see cref="MarkdownBlock.SourceStart"/> et
/// <see cref="MarkdownBlock.SourceLength"/>, à sa source) — c'est
/// ce dont le RichTextBox se sert pour éditer un bloc de l'aperçu
/// en révélant sa source. Un bloc de type inconnu (ou nul dans la
/// liste) produit un paragraphe vide pour préserver cette
/// correspondance au lieu de planter.
/// </para>
/// <para>
/// Avec les options par défaut, le rendu reproduit exactement
/// l'ancien aperçu Markdown du RichTextBox : mêmes marges, mêmes
/// couleurs, mêmes polices. Le drapeau
/// <see cref="MarkdownDocument.Truncated"/> n'a aucun effet sur le
/// rendu : le document partiel est rendu tel quel.
/// </para>
/// <para>
/// Aucune interprétation HTML : le modèle ne contient que du
/// texte, les <see cref="Run"/> l'affichent tel quel, rien à
/// échapper. Les liens ne s'ouvrent que pour les schémas http,
/// https et mailto (revérifié au clic, défense en profondeur) :
/// un schéma non autorisé ne lance jamais de programme.
/// </para>
/// <para>
/// Le <see cref="FlowDocument"/> produit est un objet WPF lié au
/// fil d'exécution courant : appeler Render depuis le fil
/// d'interface (UI), comme pour tout élément WPF.
/// </para>
/// </remarks>
public static class MarkdownRenderer
{
    /// <summary>
    /// Rend le modèle <paramref name="document"/> en un nouveau
    /// <see cref="FlowDocument"/> : exactement un
    /// <see cref="Block"/> WPF par <see cref="MarkdownBlock"/>,
    /// dans le même ordre.
    /// </summary>
    /// <param name="document">Le document à rendre. Ne doit pas
    /// être nul.</param>
    /// <param name="options">Réglages visuels du rendu (couleurs,
    /// polices, tailles, espacement). Nul = valeurs par défaut,
    /// c'est-à-dire les anciens visuels de l'aperçu Markdown du
    /// RichTextBox.</param>
    /// <returns>Un nouveau <see cref="FlowDocument"/> prêt à
    /// afficher. Un document sans bloc donne un
    /// <see cref="FlowDocument"/> vide.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="document"/> est nul (erreur de
    /// programmeur).</exception>
    public static FlowDocument Render(MarkdownDocument document, MarkdownOptions? options = null)
        => RenderCore(document, options, abonnerOuvertureLien: true);

    // Rendu interne pour la surface de RichTextBoxCustom
    // (aperçu Markdown) : mêmes Hyperlink, mais SANS le handler
    // d'ouverture par lien. Dans la surface du contrôle, un
    // seul entonnoir traite le clic (validation au clic ->
    // événement LinkClicked -> ouverture si non annulée) ; le
    // handler par lien poserait Handled avant que le contrôle
    // voie l'événement et LinkClicked ne partirait jamais
    // pour les liens Markdown. Le Render public garde
    // l'ouverture par lien : un document rendu par un
    // consommateur et posé dans un autre contrôle ouvre ses
    // liens comme avant.
    internal static FlowDocument RenderInterne(MarkdownDocument document, MarkdownOptions? options = null)
        => RenderCore(document, options, abonnerOuvertureLien: false);

    private static FlowDocument RenderCore(MarkdownDocument document, MarkdownOptions? options,
        bool abonnerOuvertureLien)
    {
        ArgumentNullException.ThrowIfNull(document);

        var effectives = new OptionsEffectives(options ?? new MarkdownOptions(), abonnerOuvertureLien);
        var doc = new FlowDocument
        {
            // Épinglage d'héritage (STY-10, push 237) :
            // TextAlignment hérite et son défaut WPF sur un
            // document détaché est Justify ; posé une fois sur
            // le FlowDocument, il donne Left (le défaut Gauche
            // du modèle) à tous les paragraphes sans local,
            // hébergé ou non — la lecture du modèle lit la
            // valeur effective, elle ne dépend plus du
            // contexte d'hébergement. Les alignements
            // Centre/Droite des cellules gardent leur local,
            // qui gagne sur l'hérité.
            TextAlignment = TextAlignment.Left
        };

        IReadOnlyList<MarkdownBlock>? blocs = document.Blocks;
        if (blocs is null) return doc;

        foreach (MarkdownBlock bloc in blocs)
        {
            doc.Blocks.Add(CreerBloc(bloc, effectives));
        }
        return doc;
    }

    /// <summary>
    /// Parse la source Markdown puis la rend : équivalent de
    /// <c>Render(MarkdownParser.Parse(markdown, options), options)</c>.
    /// </summary>
    /// <param name="markdown">Source Markdown à rendre. Nulle ou
    /// vide = document vide.</param>
    /// <param name="options">Réglages du parseur et du rendu.
    /// Nul = valeurs par défaut.</param>
    /// <returns>Un nouveau <see cref="FlowDocument"/> prêt à
    /// afficher, avec exactement un <see cref="Block"/> WPF par
    /// bloc du modèle parsé, dans le même ordre.</returns>
    public static FlowDocument Render(string? markdown, MarkdownOptions? options = null)
    {
        return Render(MarkdownParser.Parse(markdown, options), options);
    }

    private static Block CreerBloc(MarkdownBlock? bloc, OptionsEffectives options)
    {
        return bloc switch
        {
            ParagraphBlock paragraphe => CreerParagraphe(paragraphe, options),
            HeadingBlock titre => CreerTitre(titre, options),
            QuoteBlock citation => CreerCitation(citation, options),
            RuleBlock => CreerRegle(options),
            CodeBlock code => CreerBlocCode(code, options),
            ListBlock liste => CreerListe(liste, options),
            TableBlock tableau => CreerTableau(tableau, options),
            // Bloc inconnu ou nul : paragraphe vide plutôt qu'un
            // plantage, pour garder exactement un Block par bloc
            // du modèle (correspondance bloc↔source).
            _ => new Paragraph()
        };
    }

    private static Paragraph CreerParagraphe(ParagraphBlock bloc, OptionsEffectives options)
    {
        var para = new Paragraph { Margin = new Thickness(0, 0, 0, options.EspacementParagraphe) };
        AjouterInlines(para.Inlines, bloc.Inlines, options, 0);
        return para;
    }

    private static Paragraph CreerTitre(HeadingBlock bloc, OptionsEffectives options)
    {
        // Niveaux 4-6 (étape 5) : tailles fixes décroissantes,
        // sous la taille du niveau 3 par défaut — un ######
        // reste sous 20 (scénario TXT existant).
        double taille = bloc.Level switch
        {
            1 => options.TailleTitre1,
            2 => options.TailleTitre2,
            3 => options.TailleTitre3,
            4 => 14,
            5 => 13,
            _ => 12
        };
        var para = new Paragraph
        {
            FontWeight = FontWeights.Bold,
            FontSize = taille,
            Margin = new Thickness(0, bloc.Level == 1 ? 12 : 10, 0, 4)
        };
        AjouterInlines(para.Inlines, bloc.Inlines, options, 0);
        return para;
    }

    private static Paragraph CreerCitation(QuoteBlock bloc, OptionsEffectives options)
    {
        var para = new Paragraph
        {
            FontStyle = FontStyles.Italic,
            Margin = new Thickness(12, 0, 0, 8),
            Padding = new Thickness(8, 0, 0, 0),
            BorderThickness = new Thickness(3, 0, 0, 0),
            BorderBrush = options.BordureCitation
        };
        AjouterInlines(para.Inlines, bloc.Inlines, options, 0);
        return para;
    }

    private static BlockUIContainer CreerRegle(OptionsEffectives options)
    {
        return new BlockUIContainer(new Border
        {
            Height = 1,
            Background = options.Regle,
            Margin = new Thickness(0, 8, 0, 8)
        });
    }

    private static Paragraph CreerBlocCode(CodeBlock bloc, OptionsEffectives options)
    {
        var para = new Paragraph
        {
            FontFamily = options.PoliceCode,
            Background = options.FondBlocCode,
            Margin = new Thickness(0, 0, 0, options.EspacementParagraphe),
            Padding = new Thickness(8)
        };
        para.Inlines.Add(new Run(string.Join("\n", bloc.Lines ?? Array.Empty<string>())));
        return para;
    }

    private static List CreerListe(ListBlock bloc, OptionsEffectives options)
        => CreerListeNiveau(bloc, options, 0);

    // Liste imbriquée (étape 5) : Elements porte la
    // structure ; un ListItem contient son paragraphe puis
    // ses sous-listes, comme ConstruireListe du modèle
    // StyledText — LireModele relit les niveaux. Repli plat
    // sur Items quand Elements est absent (modèle construit
    // autrement). Profondeur bornée comme les inlines.
    private static List CreerListeNiveau(ListBlock bloc, OptionsEffectives options, int profondeur)
    {
        var liste = new List
        {
            MarkerStyle = bloc.Ordered ? TextMarkerStyle.Decimal : TextMarkerStyle.Disc
        };
        if (bloc.Elements != null && profondeur < ProfondeurMax)
        {
            foreach (ElementListe element in bloc.Elements)
            {
                var para = new Paragraph();
                AjouterInlines(para.Inlines, element.Inlines, options, 0);
                var item = new ListItem(para);
                foreach (ListBlock sous in element.SousListes)
                    item.Blocks.Add(CreerListeNiveau(sous, options, profondeur + 1));
                liste.ListItems.Add(item);
            }
            return liste;
        }
        IReadOnlyList<IReadOnlyList<MarkdownInline>>? elements = bloc.Items;
        if (elements is null) return liste;
        foreach (IReadOnlyList<MarkdownInline> element in elements)
        {
            var para = new Paragraph();
            AjouterInlines(para.Inlines, element, options, 0);
            liste.ListItems.Add(new ListItem(para));
        }
        return liste;
    }

    // Plafond de cellules rendues par tableau : le parseur
    // borne déjà ses tableaux (20 000 cellules), ceci couvre un
    // modèle construit autrement (réflexion, futur code) — le
    // layout d'un Table WPF croît avec le nombre de cellules,
    // un tableau sans borne gèlerait la mesure. Au-delà, les
    // rangées excédentaires sont omises (l'en-tête toujours
    // rendu).
    private const int CellulesMaxRendu = 20_000;

    // Tableau GFM en vrai Table WPF (D2) : colonnes de largeur
    // égale (étoile), en-tête gras sur le fond des blocs de
    // code, alignement par colonne porté par le paragraphe de
    // chaque cellule, grille sobre dans le pinceau des règles.
    // Un seul Block WPF pour le bloc tableau : la
    // correspondance bloc↔source de l'aperçu tient, et
    // l'édition par bloc révèle la source Markdown entière du
    // tableau (dégradation documentée : on édite la source,
    // jamais une cellule à la fois, aucune corruption).
    // Épaisseurs de cellule partagées (push 234, levier
    // build STY-15) : mêmes valeurs qu'avant, construites
    // une fois au lieu de 20 000 fois par tableau géant.
    private static readonly Thickness PaddingCellule = new(6, 3, 6, 3);
    private static readonly Thickness BordureCellule = new(0, 0, 1, 1);

    private static Table CreerTableau(TableBlock bloc, OptionsEffectives options)
    {
        var tableau = new Table
        {
            CellSpacing = 0,
            BorderThickness = new Thickness(1, 1, 0, 0),
            BorderBrush = options.Regle,
            Margin = new Thickness(0, 0, 0, options.EspacementParagraphe),
            // Épinglage d'héritage (push 236, levier build
            // STY-15) : TextAlignment hérite — posé une fois
            // sur le Table, il donne Left à toutes les
            // cellules sans local par paragraphe (les
            // alignements Centre/Droite gardent leur local,
            // qui gagne sur l'hérité). La lecture
            // (LireAlignementCellule) lit la valeur
            // effective : inchangée.
            TextAlignment = TextAlignment.Left
        };
        IReadOnlyList<IReadOnlyList<MarkdownInline>>? entete = bloc.Header;
        int colonnes = entete?.Count ?? 0;
        for (int c = 0; c < colonnes; c++)
        {
            tableau.Columns.Add(new TableColumn
            {
                Width = new GridLength(1, GridUnitType.Star)
            });
        }
        // Alignements résolus une fois par colonne (push
        // 234) : le rendu les re-résolvait par cellule
        // (test de nullité, borne et switch × 20 000) pour
        // un résultat identique par colonne. Push 236
        // (levier build STY-15) : Left n'est plus posé en
        // local par paragraphe — l'épinglage sur le Table
        // ci-dessus le fournit par héritage, et la lecture
        // lit la valeur effective.
        IReadOnlyList<AlignementColonne>? alignements = bloc.Alignments;
        int colonnesRangee = alignements?.Count ?? colonnes;
        var alignementsResolus = new TextAlignment[colonnesRangee];
        for (int c = 0; c < colonnesRangee; c++)
        {
            alignementsResolus[c] = (alignements != null && c < alignements.Count
                ? alignements[c]
                : AlignementColonne.Aucun) switch
            {
                AlignementColonne.Centre => TextAlignment.Center,
                AlignementColonne.Droite => TextAlignment.Right,
                _ => TextAlignment.Left
            };
        }
        // Le groupe est construit détaché et ajouté au
        // tableau en dernier (push 237, levier build
        // STY-15) : ajouter chaque rangée à un groupe
        // déjà parenté au Table paie la notification
        // Table par rangée (2 000 fois sur un tableau
        // géant) ; le témoin structure égale du piège
        // STY-15 v3, qui ajoute le groupe en dernier,
        // construit la même structure en 767 ms contre
        // 1 300 ms pour le rendu (journal 271). Structure
        // produite identique : mêmes locaux, même grille.
        var groupe = new TableRowGroup();
        int cellulesRendues = 0;
        if (entete != null)
        {
            groupe.Rows.Add(CreerRangee(entete, alignementsResolus, options, enteteVrai: true));
            cellulesRendues += colonnes;
        }
        IReadOnlyList<IReadOnlyList<IReadOnlyList<MarkdownInline>>>? rangees = bloc.Rows;
        if (rangees != null)
        {
            foreach (IReadOnlyList<IReadOnlyList<MarkdownInline>> rangee in rangees)
            {
                if (rangee is null) continue;
                if (cellulesRendues + colonnes > CellulesMaxRendu) break;
                groupe.Rows.Add(CreerRangee(rangee, alignementsResolus, options, enteteVrai: false));
                cellulesRendues += colonnes;
            }
        }
        tableau.RowGroups.Add(groupe);
        return tableau;
    }

    private static TableRow CreerRangee(
        IReadOnlyList<IReadOnlyList<MarkdownInline>> cellules,
        TextAlignment[] alignementsResolus,
        OptionsEffectives options,
        bool enteteVrai)
    {
        var rangee = new TableRow();
        // Pinceaux résolus une fois par rangée (push 237) :
        // la boucle cellule ne relit plus les propriétés
        // d'options à chaque cellule.
        Brush pinceauRegle = options.Regle;
        Brush fondEntete = options.FondBlocCode;
        // Bornée aux colonnes du tableau : une rangée d'un
        // modèle construit autrement, plus longue que les
        // colonnes, est tronquée ; plus courte, complétée de
        // cellules vides (le parseur garantit déjà la
        // cohérence, ceci est la défense du rendu).
        int colonnes = alignementsResolus.Length;
        int nbCellules = cellules.Count;
        for (int c = 0; c < colonnes; c++)
        {
            // Push 236 (levier build STY-15) : Margin = 0
            // est le défaut de Paragraph (non hérité) et
            // Left arrive par l'épinglage du Table — les
            // poser en locaux coûtait 40 000 entrées de
            // propriété par tableau géant pour des valeurs
            // effectives identiques. Padding, bordures et
            // fond d'en-tête restent posés : ce ne sont pas
            // des défauts (grille D2).
            Paragraph para;
            IReadOnlyList<MarkdownInline>? modeles = c < nbCellules ? cellules[c] : null;
            if (modeles is { Count: 1 } && modeles[0] is TextInline texteSeul)
            {
                // Cellule typique à un seul inline texte : le
                // Paragraph naît avec son Run, sans l'accès
                // para.Inlines ni un appel d'aide par cellule
                // (chemin rapide du push 234, resserré au 237).
                para = new Paragraph(new Run(texteSeul.Text ?? string.Empty));
            }
            else
            {
                para = new Paragraph();
                if (modeles != null) AjouterInlines(para.Inlines, modeles, options, 0);
            }
            if (enteteVrai) para.FontWeight = FontWeights.Bold;
            if (alignementsResolus[c] != TextAlignment.Left)
                para.TextAlignment = alignementsResolus[c];
            var cellule = new TableCell(para)
            {
                Padding = PaddingCellule,
                BorderThickness = BordureCellule,
                BorderBrush = pinceauRegle
            };
            if (enteteVrai) cellule.Background = fondEntete;
            rangee.Cells.Add(cellule);
        }
        return rangee;
    }

    // Profondeur maximale d'imbrication gras/italique rendue en
    // récursion. Alignée sur le maximum du parseur
    // (MarkdownOptions.MaxInlineDepth borné à 64) : un modèle
    // parsé ne perd donc jamais son formatage au rendu.
    // Au-delà (modèle construit à la main, hostile), le contenu
    // est aplati sans récursion (voir Aplatir) : tout le texte
    // survit, sans risquer un dépassement de pile.
    private const int ProfondeurMax = 64;

    private static void AjouterInlines(
        InlineCollection inlines,
        IReadOnlyList<MarkdownInline>? modeles,
        OptionsEffectives options,
        int profondeur)
    {
        if (modeles is null) return;
        // Boucle indexée sur la liste concrète du parseur
        // (push 234) : le foreach sur IReadOnlyList boxe un
        // énumérateur par liste traversée — 20 000 cellules
        // sur un tableau géant.
        if (modeles is List<MarkdownInline> liste)
        {
            for (int i = 0; i < liste.Count; i++)
            {
                MarkdownInline modele = liste[i];
                if (modele is null) continue;
                inlines.Add(CreerInline(modele, options, profondeur));
            }
            return;
        }
        foreach (MarkdownInline modele in modeles)
        {
            if (modele is null) continue;
            inlines.Add(CreerInline(modele, options, profondeur));
        }
    }

    private static Inline CreerInline(MarkdownInline modele, OptionsEffectives options, int profondeur)
    {
        switch (modele)
        {
            case TextInline texte:
                return new Run(texte.Text ?? string.Empty);

            case CodeInline code:
                return new Run(code.Text ?? string.Empty)
                {
                    FontFamily = options.PoliceCode,
                    Background = options.FondCodeInline
                };

            case BoldInline gras:
            {
                if (profondeur >= ProfondeurMax) return Aplatir(gras, options);
                var span = new Span { FontWeight = FontWeights.Bold };
                AjouterInlines(span.Inlines, gras.Inlines, options, profondeur + 1);
                return span;
            }

            case ItalicInline italique:
            {
                if (profondeur >= ProfondeurMax) return Aplatir(italique, options);
                var span = new Span { FontStyle = FontStyles.Italic };
                AjouterInlines(span.Inlines, italique.Inlines, options, profondeur + 1);
                return span;
            }

            case StrikeInline barre:
            {
                if (profondeur >= ProfondeurMax) return Aplatir(barre, options);
                var span = new Span { TextDecorations = TextDecorations.Strikethrough };
                AjouterInlines(span.Inlines, barre.Inlines, options, profondeur + 1);
                return span;
            }

            case LinkInline lien:
                return CreerLien(lien, options);

            default:
                // Type d'inline inconnu : rien à afficher, pas de
                // plantage.
                return new Run(string.Empty);
        }
    }

    // Rend le contenu d'un inline sans récursion (pile
    // explicite) : utilisé quand l'imbrication dépasse
    // ProfondeurMax. Seule l'emphase profonde est perdue : le
    // texte, le style du code et les liens (avec leur garde
    // de schéma) sont préservés.
    private static Span Aplatir(MarkdownInline racine, OptionsEffectives options)
    {
        var span = new Span();
        var pile = new Stack<MarkdownInline>();
        pile.Push(racine);
        // Garde de terminaison : un modèle cyclique (gras
        // contenant lui-même, impossible depuis le parseur,
        // constructible seulement par réflexion) bouclerait
        // sans fin. Le plafond est très au-delà de tout modèle
        // parsé (budget MaxInlines du parseur).
        long garde = 0;
        while (pile.Count > 0 && ++garde <= 10_000_000)
        {
            MarkdownInline courant = pile.Pop();
            switch (courant)
            {
                case TextInline texte:
                    span.Inlines.Add(new Run(texte.Text ?? string.Empty));
                    break;
                case CodeInline code:
                    span.Inlines.Add(new Run(code.Text ?? string.Empty)
                    {
                        FontFamily = options.PoliceCode,
                        Background = options.FondCodeInline
                    });
                    break;
                case LinkInline lien:
                    span.Inlines.Add(CreerLien(lien, options));
                    break;
                case BoldInline gras:
                    Empiler(pile, gras.Inlines);
                    break;
                case ItalicInline italique:
                    Empiler(pile, italique.Inlines);
                    break;
                case StrikeInline barre:
                    Empiler(pile, barre.Inlines);
                    break;
            }
        }
        return span;
    }

    private static void Empiler(Stack<MarkdownInline> pile, IReadOnlyList<MarkdownInline>? modeles)
    {
        if (modeles is null) return;
        // Ordre inverse : la pile dépile le premier élément en
        // premier, l'ordre du texte est préservé.
        for (int i = modeles.Count - 1; i >= 0; i--)
        {
            MarkdownInline modele = modeles[i];
            if (modele is not null) pile.Push(modele);
        }
    }

    private static Inline CreerLien(LinkInline lien, OptionsEffectives options)
    {
        string texte = lien.Text ?? string.Empty;
        Uri? uri = lien.Uri;
        // Sans destination autorisée, un lien n'a rien à
        // ouvrir : texte brut plutôt qu'un lien mort. La garde
        // de schéma s'applique dès la création, pas seulement
        // au clic : un NavigateUri hostile ne doit jamais
        // exister dans le document produit (un hôte qui
        // sérialise le FlowDocument en XAML puis le recharge
        // perd le handler du clic ; sans lui, un
        // NavigationService naviguerait vers l'URI, y compris
        // un XAML distant). Le parseur garantit déjà
        // http/https/mailto absolus ; ceci couvre les modèles
        // construits autrement.
        if (uri is null || !uri.IsAbsoluteUri || !EstSchemaAutorise(uri)) return new Run(texte);

        var hyperlien = new Hyperlink(new Run(texte))
        {
            NavigateUri = uri,
            Foreground = options.Lien,
            // Destination inspectable avant le clic : le
            // libellé Markdown est libre (« cliquez ici » vers
            // un autre hôte), l'infobulle montre l'URL réelle.
            ToolTip = uri.AbsoluteUri
        };
        // Handler d'ouverture par lien seulement hors surface
        // RichTextBoxCustom (voir RenderInterne) : dans le
        // contrôle, l'entonnoir unique du contrôle possède le
        // clic et lève LinkClicked avant toute ouverture.
        if (options.AbonnerOuvertureLien)
            hyperlien.RequestNavigate += OuvrirLien;
        return hyperlien;
    }

    // Schémas de lien autorisés : http, https et mailto
    // seulement. Tout le reste (javascript:, file:, data:,
    // schémas d'applications...) est refusé au clic (défense en
    // profondeur : même un LinkInline construit à la main avec
    // un schéma hostile ne lance jamais de programme).
    private static bool EstSchemaAutorise(Uri uri)
        => uri.Scheme is "http" or "https" or "mailto";

    // Clic sur un lien Markdown : ouvre l'URL dans le navigateur
    // par défaut. Une URL invalide ou un navigateur indisponible
    // ne plante pas l'app. Réplique exacte de l'ancien OuvrirLien
    // du MarkdownHelper interne.
    private static void OuvrirLien(object sender, RequestNavigateEventArgs e)
    {
        try
        {
            // IsAbsoluteUri d'abord : Uri.Scheme lève sur un URI
            // relatif (l'exception serait absorbée par le catch,
            // mais la garde explicite ne dépend pas de lui).
            if (e.Uri is { IsAbsoluteUri: true } && EstSchemaAutorise(e.Uri))
                Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch
        {
        }
        e.Handled = true;
    }

    // Options résolues une fois par rendu : chaque valeur nulle
    // ou invalide retombe sur l'ancien visuel (mêmes constantes
    // que l'ancien MarkdownHelper), pour qu'une option hostile
    // ou incomplète ne plante jamais le rendu. Avec des options
    // saines (dont les défauts), rien ne change.
    private sealed class OptionsEffectives
    {
        private static readonly Brush LienDefaut = PinceauHelper.Gele(Color.FromRgb(0x00, 0x66, 0xCC));
        private static readonly Brush FondBlocCodeDefaut = PinceauHelper.Gele(Color.FromRgb(0xF5, 0xF5, 0xF5));
        private static readonly Brush FondCodeInlineDefaut = PinceauHelper.Gele(Color.FromRgb(0xF0, 0xF0, 0xF0));
        private static readonly Brush BordureCitationDefaut = PinceauHelper.Gele(Color.FromRgb(0xCC, 0xCC, 0xCC));
        private static readonly Brush RegleDefaut = PinceauHelper.Gele(Color.FromRgb(0xCC, 0xCC, 0xCC));
        private static readonly FontFamily PoliceCodeDefaut = new("Consolas");

        public OptionsEffectives(MarkdownOptions options, bool abonnerOuvertureLien = true)
        {
            AbonnerOuvertureLien = abonnerOuvertureLien;
            Lien = options.LinkBrush ?? LienDefaut;
            FondBlocCode = options.CodeBlockBackground ?? FondBlocCodeDefaut;
            FondCodeInline = options.InlineCodeBackground ?? FondCodeInlineDefaut;
            BordureCitation = options.QuoteBorderBrush ?? BordureCitationDefaut;
            Regle = options.RuleBrush ?? RegleDefaut;
            PoliceCode = options.CodeFontFamily ?? PoliceCodeDefaut;
            TailleTitre1 = TailleValide(options.Heading1FontSize, 24);
            TailleTitre2 = TailleValide(options.Heading2FontSize, 20);
            TailleTitre3 = TailleValide(options.Heading3FontSize, 16);
            EspacementParagraphe = double.IsFinite(options.ParagraphSpacing)
                ? Math.Clamp(options.ParagraphSpacing, -100_000, 100_000)
                : 8;
        }

        // Vrai : chaque Hyperlink créé porte le handler
        // d'ouverture OuvrirLien (rendu public autonome).
        // Faux : aucun handler par lien (surface
        // RichTextBoxCustom, entonnoir unique du contrôle).
        public bool AbonnerOuvertureLien { get; }
        public Brush Lien { get; }
        public Brush FondBlocCode { get; }
        public Brush FondCodeInline { get; }
        public Brush BordureCitation { get; }
        public Brush Regle { get; }
        public FontFamily PoliceCode { get; }
        public double TailleTitre1 { get; }
        public double TailleTitre2 { get; }
        public double TailleTitre3 { get; }
        public double EspacementParagraphe { get; }

        // Une taille de police doit tenir dans les bornes que
        // WPF valide à l'affectation (TextElement.IsValidFontSize :
        // ni NaN, ni sous TextDpi.MinWidth, ni au-delà de
        // min(1 000 000, PTS.MaxFontSize)) — hors bornes,
        // SetValue lève ArgumentException et le rendu plante.
        // La valeur est donc ramenée dans [0,1 ; 100 000],
        // très à l'intérieur des bornes WPF.
        private static double TailleValide(double valeur, double defaut)
            => double.IsFinite(valeur) && valeur > 0 ? Math.Clamp(valeur, 0.1, 100_000) : defaut;
    }
}
