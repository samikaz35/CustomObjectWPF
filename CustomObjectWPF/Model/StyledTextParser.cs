using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace CustomObjectWPF.Model;

// Modèle intermédiaire pur de StyledText (v60, étapes 1-2) :
// aucun type WPF, aucune exception possible à la lecture.
// Types internes jumeaux du modèle Markdown public — l'API
// publique ne change pas (décision étape 0 : le modèle
// Markdown ne porte ni les titres 4-6, ni les citations
// multi-paragraphes, ni les sous-listes, ni les styles
// police/taille/couleur/surlignage/souligné/barré/sup/sub).

/// <summary>Alignement d'un paragraphe StyledText.</summary>
internal enum StyledAlignement
{
    Gauche,
    Centre,
    Droite,
    Justifie,
}

/// <summary>Exposant / indice d'un run.</summary>
internal enum StyledPosition
{
    Normale,
    Exposant,
    Indice,
}

/// <summary>
/// Style explicite d'un run. Une valeur null (police, taille,
/// couleurs, lien) ou fausse = défaut du paragraphe/document :
/// le sérialiseur n'émet aucune balise pour un défaut.
/// </summary>
internal sealed class StyledStyle : IEquatable<StyledStyle>
{
    internal bool Gras;
    internal bool Italique;
    internal bool Souligne;
    internal bool Barre;
    internal bool Code;
    internal StyledPosition Position = StyledPosition.Normale;
    internal string? Police;
    internal double? Taille;
    internal string? Couleur;    // canonique #RRGGBB ou #AARRGGBB
    internal string? Surlignage; // canonique #RRGGBB ou #AARRGGBB
    internal string? Lien;

    internal StyledStyle Clone() => (StyledStyle)MemberwiseClone();

    internal bool EstDefaut =>
        !Gras && !Italique && !Souligne && !Barre && !Code
        && Position == StyledPosition.Normale
        && Police == null && Taille == null
        && Couleur == null && Surlignage == null && Lien == null;

    public bool Equals(StyledStyle? autre)
    {
        if (autre == null) return false;
        return Gras == autre.Gras
            && Italique == autre.Italique
            && Souligne == autre.Souligne
            && Barre == autre.Barre
            && Code == autre.Code
            && Position == autre.Position
            && string.Equals(Police, autre.Police, StringComparison.Ordinal)
            && Taille == autre.Taille
            && string.Equals(Couleur, autre.Couleur, StringComparison.Ordinal)
            && string.Equals(Surlignage, autre.Surlignage, StringComparison.Ordinal)
            && string.Equals(Lien, autre.Lien, StringComparison.Ordinal);
    }

    public override bool Equals(object? obj) => Equals(obj as StyledStyle);

    public override int GetHashCode() => Compat.HashCombine(
        Gras, Italique, Souligne, Barre, Code, Position, Police, Taille);
}

/// <summary>Un élément inline : run stylé ou saut de ligne.</summary>
internal abstract class StyledInline
{
    internal static readonly StyledInline SautDeLigne = new SautInline();

    private sealed class SautInline : StyledInline { }
}

/// <summary>Run de texte avec son style explicite.</summary>
internal sealed class StyledRun : StyledInline
{
    internal StyledRun(string texte, StyledStyle style)
    {
        Texte = texte;
        Style = style;
    }

    internal string Texte { get; }
    internal StyledStyle Style { get; }
}

/// <summary>Un bloc StyledText.</summary>
internal abstract class StyledBlock { }

/// <summary>
/// Paragraphe : niveau de titre 0 (texte) à 6, alignement,
/// inlines. Un paragraphe vide n'existe pas dans le modèle :
/// les lignes vides séparent, elles ne produisent rien.
/// </summary>
internal sealed class StyledParagraphe : StyledBlock
{
    internal int NiveauTitre; // 0 = paragraphe, 1..6 = [h1]..[h6]
    internal StyledAlignement Alignement = StyledAlignement.Gauche;
    internal List<StyledInline> Inlines = new();
}

/// <summary>Citation : blocs internes (paragraphes, listes…).</summary>
internal sealed class StyledCitation : StyledBlock
{
    internal List<StyledBlock> Blocs = new();
}

/// <summary>Élément de liste : inlines + sous-listes éventuelles.</summary>
internal sealed class StyledItem
{
    internal List<StyledInline> Inlines = new();
    internal List<StyledListe> SousListes = new();
}

/// <summary>Liste à puces ou numérotée ([list=ordered], D1).</summary>
internal sealed class StyledListe : StyledBlock
{
    internal bool Ordonnee;
    internal List<StyledItem> Items = new();
}

/// <summary>Bloc de code : texte littéral, lignes jointes par \n.</summary>
internal sealed class StyledCodeBlock : StyledBlock
{
    internal string Texte = string.Empty;
}

/// <summary>Ligne horizontale ([hr]).</summary>
internal sealed class StyledRegle : StyledBlock { }

/// <summary>
/// Tableau (v60 étape 5, forme GFM dans StyledText depuis le
/// rapport v0.1.84) : en-tête, rangées et alignements par
/// colonne, cellules en inlines stylés. LireModele en crée
/// depuis un document ; le parseur StyledText reconnaît le
/// bloc GFM émis par le sérialiseur (styles des cellules en
/// balises StyledText) et reconstruit le même modèle.
/// </summary>
internal sealed class StyledTableau : StyledBlock
{
    internal List<List<StyledInline>> Entete = new();
    internal List<List<List<StyledInline>>> Rangees = new();
    internal List<StyledAlignement> Alignements = new();
}

/// <summary>Document StyledText : blocs dans l'ordre.</summary>
internal sealed class StyledDocument
{
    internal List<StyledBlock> Blocs = new();
}

/// <summary>
/// Parseur StyledText pur (chaîne → modèle). Manuel, linéaire,
/// sans regex sur l'entrée entière. Toute entrée produit un
/// modèle : balise inconnue ou mal formée = texte littéral,
/// jamais d'exception (spec §5).
/// </summary>
internal static class StyledTextParser
{
    // Bornes (spec §5) : profondeur d'imbrication et budget
    // d'inlines (même valeur que MarkdownOptions.MaxInlines).
    internal const int ProfondeurMax = 64;
    internal const int MaxInlines = 100_000;

    internal static StyledDocument Parse(string? texte)
    {
        var doc = new StyledDocument();
        if (string.IsNullOrEmpty(texte)) return doc;
        string source = NormaliserRetours(texte);
        var lecteur = new Lecteur(source);
        lecteur.LireBlocs(doc.Blocs, baliseFin: null, profondeur: 0);
        return doc;
    }

    // Nom de police sûr (F06) : un nom de famille, pas une
    // URI — le constructeur FontFamily(string) de WPF
    // accepte aussi des URI (pack/file/http) comme source
    // de police, qu'un [font=http://attaquant/police.ttf#X]
    // hostile ferait charger au rendu. Refus de '/', '\\',
    // ':' et '#' (toute forme d'URI/chemin), des contrôles
    // et des noms de plus de 256 caractères. Les noms
    // légitimes (« Segoe UI », listes « Arial, Consolas »)
    // passent. Logique pure ici (fichier lié en console) ;
    // BornesSecurite.NomPoliceSur délègue pour les sites WPF.
    internal static bool NomPoliceSur(string? nom)
    {
        if (string.IsNullOrWhiteSpace(nom)) return false;
        string n = nom!.Trim();
        if (n.Length == 0 || n.Length > 256) return false;
        foreach (char c in n)
        {
            if (c == '/' || c == '\\' || c == ':' || c == '#'
                || c < 0x20 || c == 0x7F)
                return false;
        }
        return true;
    }

    private static string NormaliserRetours(string texte)
    {
        if (texte.IndexOf('\r') < 0) return texte;
        var sb = new StringBuilder(texte.Length);
        for (int i = 0; i < texte.Length; i++)
        {
            char c = texte[i];
            if (c == '\r')
            {
                sb.Append('\n');
                if (i + 1 < texte.Length && texte[i + 1] == '\n') i++;
            }
            else
            {
                sb.Append(c);
            }
        }
        return sb.ToString();
    }

    // Une balise reconnue au point de lecture.
    private sealed class Balise
    {
        internal string Nom = string.Empty;
        internal bool Fermeture;
        internal string? Valeur; // null = pas de '='
        internal int Longueur;   // caractères consommés, '['..']' inclus
        internal string Brut = string.Empty; // texte source complet
    }

    private sealed class Lecteur
    {
        private readonly string _s;
        private int _pos;
        private int _inlinesRestants = MaxInlines;

        internal Lecteur(string source) => _s = source;

        private bool Fin => _pos >= _s.Length;

        // Lit des blocs jusqu'à la fin ou la balise de fermeture
        // demandée (consommée si trouvée). Les lignes vides
        // séparent les paragraphes.
        internal void LireBlocs(List<StyledBlock> blocs, string? baliseFin, int profondeur)
        {
            while (true)
            {
                SauterLignesVides();
                SauterBlancsAvantBaliseDeBloc(baliseFin);
                if (Fin) return;
                if (baliseFin != null && EssayerBalise(out Balise? fin)
                    && fin!.Fermeture && fin.Nom == baliseFin)
                {
                    _pos += fin.Longueur;
                    return;
                }
                if (profondeur <= ProfondeurMax && EssayerBalise(out Balise? b) && !b!.Fermeture)
                {
                    switch (b.Nom)
                    {
                        case "codeblock":
                            _pos += b.Longueur;
                            blocs.Add(LireCodeBlock());
                            continue;
                        case "quote":
                            _pos += b.Longueur;
                            var citation = new StyledCitation();
                            LireBlocs(citation.Blocs, "quote", profondeur + 1);
                            if (citation.Blocs.Count > 0) blocs.Add(citation);
                            continue;
                        case "list":
                            _pos += b.Longueur;
                            StyledListe? liste = LireListe(b, profondeur + 1);
                            if (liste != null) blocs.Add(liste);
                            continue;
                        case "hr":
                            _pos += b.Longueur;
                            blocs.Add(new StyledRegle());
                            continue;
                    }
                }
                // Tableau GFM (forme émise par le sérialiseur) :
                // reconnu en début de bloc, y compris dans une
                // citation — sinon la relecture dégradait le
                // tableau en paragraphe de pipes.
                if (EssayerLireTableau(out StyledTableau? tableau))
                {
                    blocs.Add(tableau!);
                    continue;
                }
                int posAvant = _pos;
                StyledParagraphe? p = LireParagraphe(baliseFin, profondeur);
                if (p != null) blocs.Add(p);
                else if (!Fin && _pos == posAvant) _pos++;
                // Sécurité anti-boucle seulement si la lecture
                // n'a pas progressé (push 238, STY-21) : un
                // paragraphe vide fait de balises ([h1][/h1],
                // [align=center][/align], [bold][/bold]) suivi
                // d'exactement une ligne vide rend null après
                // avoir consommé la séparation — avancer quand
                // même mangeait le premier caractère du
                // paragraphe suivant (« [h1][/h1]\n\nCorps »
                // relu « orps »). La lecture ayant progressé,
                // la boucle ne peut pas tourner à vide.
            }
        }

        // Un blanc simple (un seul \n, espaces) devant une
        // balise de bloc ou la fermeture attendue est un
        // séparateur, pas le début d'un paragraphe : la forme
        // canonique émet [quote]\n[hr]\n[/quote], et sans
        // cette règle le [hr] partait dans un paragraphe comme
        // texte littéral (fuzz v60, vérification exhaustive
        // 2026-12-11). Devant tout autre contenu, le blanc
        // reste au paragraphe (saut de ligne de tête, élagué
        // ensuite par ElaguerInlines).
        private void SauterBlancsAvantBaliseDeBloc(string? baliseFin)
        {
            int j = _pos;
            while (j < _s.Length && (_s[j] == ' ' || _s[j] == '\t' || _s[j] == '\n')) j++;
            if (j == _pos || j >= _s.Length || _s[j] != '[') return;
            int sauvegarde = _pos;
            _pos = j;
            bool bloc = EssayerBalise(out Balise? b)
                && (b!.Fermeture
                    ? baliseFin != null && b.Nom == baliseFin
                    : b.Nom is "codeblock" or "quote" or "list" or "hr");
            _pos = bloc ? j : sauvegarde;
        }

        private void SauterLignesVides()
        {
            // Une ligne vide = suite de \n et d'espaces/tabulations
            // sans autre contenu. On saute tout blanc qui contient
            // au moins deux \n, ou le blanc de fin de source.
            while (!Fin)
            {
                int debut = _pos;
                int sauts = 0;
                while (!Fin && (_s[_pos] == ' ' || _s[_pos] == '\t' || _s[_pos] == '\n'))
                {
                    if (_s[_pos] == '\n') sauts++;
                    _pos++;
                }
                if (Fin) return;
                if (sauts >= 2) return; // séparation consommée, prochain bloc
                _pos = debut; // blanc simple : fait partie du paragraphe
                return;
            }
        }

        // Tableau GFM en début de bloc (rapport v0.1.84) :
        // ligne d'en-tête | … |, ligne séparatrice | --- |,
        // rangées | … |. Strict : sans séparatrice valide du
        // même nombre de colonnes, rien n'est consommé et le
        // texte reste un paragraphe (un pipe tapé à la main ne
        // devient pas un tableau par accident). Cellules lues
        // comme fragments StyledText (styles conservés), pipe
        // échappé \| respecté au découpage. Bornes : 64
        // colonnes, 10 000 cellules.
        private bool EssayerLireTableau(out StyledTableau? tableau)
        {
            tableau = null;
            // Blanc de tête toléré : la forme canonique d'une
            // citation émet [quote]\n| … | — le saut simple
            // après la balise ne doit pas masquer le tableau.
            int debut = _pos;
            while (debut < _s.Length && (_s[debut] == ' ' || _s[debut] == '\t')) debut++;
            if (debut < _s.Length && _s[debut] == '\n')
            {
                debut++;
                while (debut < _s.Length && (_s[debut] == ' ' || _s[debut] == '\t')) debut++;
            }
            string? ligneEntete = LireLigneBrute(debut, out int apresEntete);
            if (ligneEntete == null || !EstLigneTableau(ligneEntete)) return false;
            string? ligneSep = LireLigneBrute(apresEntete, out int apresSep);
            if (ligneSep == null || !EstLigneTableau(ligneSep)) return false;
            List<string> cellulesEntete = DecouperCellules(ligneEntete);
            List<string> cellulesSep = DecouperCellules(ligneSep);
            if (cellulesEntete.Count == 0 || cellulesEntete.Count > 64
                || cellulesSep.Count != cellulesEntete.Count)
                return false;
            var alignements = new List<StyledAlignement>();
            foreach (string cellule in cellulesSep)
            {
                string sep = cellule.Trim();
                bool gauche = sep.StartsWith(":", StringComparison.Ordinal);
                bool droite = sep.EndsWith(":", StringComparison.Ordinal);
                string tirets = sep.Trim(':');
                if (tirets.Length < 3) return false;
                foreach (char c in tirets)
                    if (c != '-') return false;
                alignements.Add(gauche && droite ? StyledAlignement.Centre
                    : droite ? StyledAlignement.Droite
                    : StyledAlignement.Gauche);
            }
            var modele = new StyledTableau { Alignements = alignements };
            foreach (string cellule in cellulesEntete)
                modele.Entete.Add(LireCelluleFragment(cellule));
            int cellulesLues = cellulesEntete.Count;
            int pos = apresSep;
            while (cellulesLues < 10_000)
            {
                string? ligne = LireLigneBrute(pos, out int apres);
                if (ligne == null || !EstLigneTableau(ligne)) break;
                List<string> cellules = DecouperCellules(ligne);
                if (cellules.Count == 0) break;
                var rangee = new List<List<StyledInline>>();
                for (int c = 0; c < cellulesEntete.Count; c++)
                    rangee.Add(c < cellules.Count
                        ? LireCelluleFragment(cellules[c])
                        : new List<StyledInline>());
                modele.Rangees.Add(rangee);
                cellulesLues += cellulesEntete.Count;
                pos = apres;
            }
            _pos = pos;
            tableau = modele;
            return true;
        }

        private string? LireLigneBrute(int debut, out int apres)
        {
            apres = debut;
            if (debut >= _s.Length) return null;
            int fin = _s.IndexOf('\n', debut);
            if (fin < 0) fin = _s.Length;
            apres = fin < _s.Length ? fin + 1 : fin;
            return _s.Substring(debut, fin - debut);
        }

        private static bool EstLigneTableau(string ligne)
        {
            string t = ligne.Trim();
            return t.Length >= 2 && t[0] == '|' && t[t.Length - 1] == '|';
        }

        // Découpe | a | b \| c | en cellules brutes (le pipe
        // échappé reste dans la cellule, le fragment le
        // déséchappera).
        private static List<string> DecouperCellules(string ligne)
        {
            var cellules = new List<string>();
            string t = ligne.Trim();
            var courante = new StringBuilder();
            for (int i = 1; i < t.Length - 1; i++)
            {
                char c = t[i];
                if (c == '\\' && i + 1 < t.Length && t[i + 1] == '|')
                {
                    courante.Append("\\|");
                    i++;
                    continue;
                }
                if (c == '|')
                {
                    cellules.Add(courante.ToString());
                    courante.Clear();
                    continue;
                }
                courante.Append(c);
            }
            cellules.Add(courante.ToString());
            return cellules;
        }

        private List<StyledInline> LireCelluleFragment(string cellule)
        {
            string fragment = cellule.Trim();
            if (fragment.Length == 0) return new List<StyledInline>();
            var lecteur = new Lecteur(fragment)
            {
                _inlinesRestants = _inlinesRestants
            };
            StyledParagraphe? p = lecteur.LireParagraphe(null, 0);
            _inlinesRestants = lecteur._inlinesRestants;
            return p?.Inlines ?? new List<StyledInline>();
        }

        private StyledCodeBlock LireCodeBlock()
        {
            // Un \n juste après [codeblock] est le séparateur de
            // ligne, pas du contenu (forme canonique §4).
            if (!Fin && _s[_pos] == '\n') _pos++;
            var sb = new StringBuilder();
            while (!Fin)
            {
                char c = _s[_pos];
                if (c == '\\' && _pos + 1 < _s.Length && (_s[_pos + 1] == '\\' || _s[_pos + 1] == '['))
                {
                    sb.Append(_s[_pos + 1]);
                    _pos += 2;
                    continue;
                }
                if (c == '[' && EssayerBalise(out Balise? b)
                    && b!.Fermeture && b.Nom == "codeblock")
                {
                    _pos += b.Longueur;
                    break;
                }
                sb.Append(c);
                _pos++;
            }
            string contenu = sb.ToString();
            // La fermeture sur sa propre ligne : le \n qui la
            // précède est le séparateur, pas du contenu.
            if (contenu.EndsWith("\n", StringComparison.Ordinal))
                contenu = contenu.Substring(0, contenu.Length - 1);
            return new StyledCodeBlock { Texte = contenu };
        }

        private StyledListe? LireListe(Balise ouverture, int profondeur)
        {
            var liste = new StyledListe { Ordonnee = ouverture.Valeur == "ordered" };
            StyledItem? itemCourant = null;
            while (true)
            {
                // Blanc entre balises de structure : ignoré.
                while (!Fin && (_s[_pos] == ' ' || _s[_pos] == '\t' || _s[_pos] == '\n')) _pos++;
                if (Fin) break;
                if (EssayerBalise(out Balise? b))
                {
                    if (b!.Fermeture && b.Nom == "list")
                    {
                        _pos += b.Longueur;
                        break;
                    }
                    if (!b.Fermeture && b.Nom == "item" && profondeur <= ProfondeurMax)
                    {
                        _pos += b.Longueur;
                        itemCourant = new StyledItem();
                        liste.Items.Add(itemCourant);
                        LireItem(itemCourant, profondeur);
                        itemCourant = null;
                        continue;
                    }
                }
                // Texte hors [item] : item implicite (le texte
                // survit, la sérialisation émettra un [item]).
                itemCourant = new StyledItem();
                liste.Items.Add(itemCourant);
                LireItem(itemCourant, profondeur, implicite: true);
                itemCourant = null;
            }
            return liste.Items.Count > 0 ? liste : null;
        }

        private void LireItem(StyledItem item, int profondeur, bool implicite = false)
        {
            var pile = new List<BaliseOuverte>();
            var texte = new StringBuilder();
            StyledStyle styleCourant = new StyledStyle();

            void ViderTexte()
            {
                if (texte.Length == 0) return;
                AjouterRun(item.Inlines, texte.ToString(), styleCourant);
                texte.Clear();
            }

            while (!Fin)
            {
                char c = _s[_pos];
                if (c == '\\' && _pos + 1 < _s.Length && (_s[_pos + 1] == '\\' || _s[_pos + 1] == '[' || _s[_pos + 1] == '|'))
                {
                    texte.Append(_s[_pos + 1]);
                    _pos += 2;
                    continue;
                }
                if (c == '[' && EssayerBalise(out Balise? b))
                {
                    if (b!.Fermeture && b.Nom == "item" && !implicite)
                    {
                        _pos += b.Longueur;
                        break;
                    }
                    if (b.Fermeture && b.Nom == "list")
                    {
                        if (implicite) break; // la liste fermera dans LireListe
                        texte.Append(b.Brut);
                        _pos += b.Longueur;
                        continue;
                    }
                    if (!b.Fermeture && b.Nom == "item")
                    {
                        if (implicite) break;
                        texte.Append(b.Brut);
                        _pos += b.Longueur;
                        continue;
                    }
                    if (!b.Fermeture && b.Nom == "list" && profondeur <= ProfondeurMax)
                    {
                        ViderTexte();
                        _pos += b.Longueur;
                        StyledListe? sous = LireListe(b, profondeur + 1);
                        if (sous != null) item.SousListes.Add(sous);
                        continue;
                    }
                    if (AppliquerBaliseInline(b, pile, ref styleCourant, ViderTexte))
                    {
                        _pos += b.Longueur;
                        continue;
                    }
                    texte.Append(b.Brut);
                    _pos += b.Longueur;
                    continue;
                }
                if (c == '\n')
                {
                    // Dans un item, un saut simple = LineBreak ;
                    // la fin d'item implicite s'arrête à la ligne vide.
                    if (implicite && _pos + 1 < _s.Length && _s[_pos + 1] == '\n') break;
                    ViderTexte();
                    AjouterSaut(item.Inlines);
                    _pos++;
                    continue;
                }
                texte.Append(c);
                _pos++;
            }
            ViderTexte();
            ViderRunEnAttente(item.Inlines);
            ElaguerInlines(item.Inlines);
        }

        private StyledParagraphe? LireParagraphe(string? baliseFin, int profondeur)
        {
            var p = new StyledParagraphe();
            var pile = new List<BaliseOuverte>();
            var texte = new StringBuilder();
            StyledStyle styleCourant = new StyledStyle();
            bool contenu = false;
            bool titreOuvert = false;
            bool alignOuvert = false;

            void ViderTexte()
            {
                if (texte.Length == 0) return;
                AjouterRun(p.Inlines, texte.ToString(), styleCourant);
                texte.Clear();
                contenu = true;
            }

            while (!Fin)
            {
                char c = _s[_pos];
                if (c == '\n')
                {
                    // Ligne vide = fin du paragraphe.
                    int j = _pos + 1;
                    while (j < _s.Length && (_s[j] == ' ' || _s[j] == '\t')) j++;
                    if (j >= _s.Length || _s[j] == '\n')
                    {
                        // Consommer la ligne vide entière (le \n final
                        // inclus) : le bloc suivant doit être reconnu
                        // à sa première balise.
                        _pos = j < _s.Length ? j + 1 : j;
                        break;
                    }
                    ViderTexte();
                    ViderRunEnAttente(p.Inlines);
                    // Deux sauts consécutifs (une ligne ne
                    // contenant que des balises entre les deux
                    // \n) = ligne vide rendue : séparation de
                    // paragraphes (spec §2.3). Sans cette règle,
                    // le modèle porterait deux sauts que la
                    // forme canonique émet en \n\n — relu comme
                    // une séparation, l'aller-retour changerait
                    // le texte (fuzz v60, verification
                    // exhaustive 2026-12-11).
                    if (SautPrecedentMalgreBlancs(p.Inlines))
                    {
                        _pos++;
                        break;
                    }
                    AjouterSaut(p.Inlines);
                    contenu = true;
                    _pos++;
                    continue;
                }
                if (c == '\\' && _pos + 1 < _s.Length && (_s[_pos + 1] == '\\' || _s[_pos + 1] == '[' || _s[_pos + 1] == '|'))
                {
                    texte.Append(_s[_pos + 1]);
                    _pos += 2;
                    continue;
                }
                if (c == '[' && EssayerBalise(out Balise? b))
                {
                    if (baliseFin != null && b!.Fermeture && b.Nom == baliseFin)
                    {
                        break; // LireBlocs consommera la fermeture
                    }
                    // Balises de paragraphe entier (spec §2.3) :
                    // [hN] et [align=] s'appliquent au paragraphe
                    // même si elles n'en entourent qu'une partie.
                    if (!b!.Fermeture && EstTitre(b.Nom))
                    {
                        p.NiveauTitre = b.Nom[1] - '0';
                        titreOuvert = true;
                        _pos += b.Longueur;
                        continue;
                    }
                    if (b.Fermeture && EstTitre(b.Nom) && titreOuvert)
                    {
                        titreOuvert = false;
                        _pos += b.Longueur; // fermeture de titre : consommée
                        continue;
                    }
                    if (!b.Fermeture && b.Nom == "align")
                    {
                        p.Alignement = LireAlignement(b.Valeur);
                        alignOuvert = true;
                        _pos += b.Longueur;
                        continue;
                    }
                    if (b.Fermeture && b.Nom == "align" && alignOuvert)
                    {
                        alignOuvert = false;
                        _pos += b.Longueur;
                        continue;
                    }
                    if (AppliquerBaliseInline(b, pile, ref styleCourant, ViderTexte))
                    {
                        _pos += b.Longueur;
                        continue;
                    }
                    texte.Append(b.Brut);
                    _pos += b.Longueur;
                    continue;
                }
                texte.Append(c);
                _pos++;
            }
            ViderTexte();
            ViderRunEnAttente(p.Inlines);
            ElaguerInlines(p.Inlines);
            ElaguerEspacesDeBord(p.Inlines);
            if (!contenu && p.Inlines.Count == 0) return null;
            // Un paragraphe fait uniquement de sauts/blancs ne
            // produit rien (les séparations sont déjà consommées).
            bool queDuBlanc = true;
            foreach (StyledInline inline in p.Inlines)
            {
                if (inline is StyledRun r && r.Texte.Trim().Length > 0) { queDuBlanc = false; break; }
            }
            return queDuBlanc ? null : p;
        }

        private sealed class BaliseOuverte
        {
            internal string Nom = string.Empty;
            internal StyledStyle StyleAvant = new StyledStyle();
        }

        // Applique une balise inline à la pile de styles.
        // Retourne faux si la balise doit rester littérale
        // (inconnue, valeur invalide, fermeture orpheline,
        // profondeur dépassée, budget épuisé).
        private bool AppliquerBaliseInline(
            Balise b, List<BaliseOuverte> pile,
            ref StyledStyle styleCourant, Action viderTexte)
        {
            if (b.Fermeture)
            {
                for (int i = pile.Count - 1; i >= 0; i--)
                {
                    if (pile[i].Nom == b.Nom)
                    {
                        // Fermer ferme aussi tout ce qui a été
                        // ouvert dedans (balises croisées, §5).
                        viderTexte();
                        styleCourant = pile[i].StyleAvant;
                        pile.RemoveRange(i, pile.Count - i);
                        return true;
                    }
                }
                return false; // fermeture sans ouverture : littéral
            }
            if (pile.Count >= ProfondeurMax || _inlinesRestants <= 0) return false;
            StyledStyle nouveau = styleCourant.Clone();
            switch (b.Nom)
            {
                case "bold": if (b.Valeur != null) return false; nouveau.Gras = true; break;
                case "italic": if (b.Valeur != null) return false; nouveau.Italique = true; break;
                case "underline": if (b.Valeur != null) return false; nouveau.Souligne = true; break;
                case "strikethrough": if (b.Valeur != null) return false; nouveau.Barre = true; break;
                case "code": if (b.Valeur != null) return false; nouveau.Code = true; break;
                case "sup": if (b.Valeur != null) return false; nouveau.Position = StyledPosition.Exposant; break;
                case "sub": if (b.Valeur != null) return false; nouveau.Position = StyledPosition.Indice; break;
                case "font":
                    {
                        // F06 : nom de famille seulement, jamais
                        // une URI — FontFamily(string) chargerait
                        // une police distante/locale au rendu.
                        // Valeur refusée = balise littérale,
                        // comme les autres valeurs invalides.
                        string? police = b.Valeur?.Trim();
                        if (!NomPoliceSur(police)) return false;
                        nouveau.Police = police;
                        break;
                    }
                case "size":
                    {
                        if (!EssayerTaille(b.Valeur, out double taille)) return false;
                        nouveau.Taille = taille;
                        break;
                    }
                case "color":
                    {
                        if (!EssayerCouleur(b.Valeur, out string? couleur)) return false;
                        nouveau.Couleur = couleur;
                        break;
                    }
                case "highlight":
                    {
                        if (!EssayerCouleur(b.Valeur, out string? fond)) return false;
                        nouveau.Surlignage = fond;
                        break;
                    }
                case "link":
                    {
                        // Schéma non permis : balise reconnue, lien
                        // abandonné, texte intérieur conservé (§5).
                        nouveau.Lien = LienPermis(b.Valeur) ? b.Valeur!.Trim() : null;
                        break;
                    }
                default:
                    return false;
            }
            viderTexte();
            pile.Add(new BaliseOuverte { Nom = b.Nom, StyleAvant = styleCourant });
            styleCourant = nouveau;
            return true;
        }

        // Run en cours de fusion, par liste d'inlines (F05) :
        // la fusion des runs adjacents de même style par
        // concaténation de chaînes était quadratique
        // (« [font=X]a[/font] » répété 100 000 fois : 100 000
        // copies d'une chaîne croissante). Le texte s'accumule
        // en StringBuilder et ne se matérialise qu'à la
        // fermeture du run (style différent, saut, fin de
        // paragraphe/item) — forme canonique identique, temps
        // linéaire. Par liste, car un item et sa sous-liste
        // s'entrelacent : le run de l'item survit à la
        // sous-liste et fusionne avec la suite, comme avant.
        private sealed class RunEnAttente
        {
            internal StyledStyle Style = new StyledStyle();
            internal readonly StringBuilder Texte = new StringBuilder();
        }

        private readonly Dictionary<List<StyledInline>, RunEnAttente> _runsEnAttente = new();

        private void AjouterRun(List<StyledInline> inlines, string texte, StyledStyle style)
        {
            if (texte.Length == 0) return;
            if (_inlinesRestants > 0) _inlinesRestants--;
            if (_runsEnAttente.TryGetValue(inlines, out RunEnAttente? attente)
                && attente.Style.Equals(style))
            {
                attente.Texte.Append(texte);
                return;
            }
            ViderRunEnAttente(inlines);
            var nouveau = new RunEnAttente { Style = style.Clone() };
            nouveau.Texte.Append(texte);
            _runsEnAttente[inlines] = nouveau;
        }

        // Matérialise le run en attente de cette liste (une
        // seule chaîne, une seule copie) avant toute lecture
        // de la liste ou tout inline qui casse l'adjacence.
        private void ViderRunEnAttente(List<StyledInline> inlines)
        {
            if (_runsEnAttente.TryGetValue(inlines, out RunEnAttente? attente))
            {
                _runsEnAttente.Remove(inlines);
                inlines.Add(new StyledRun(attente.Texte.ToString(), attente.Style));
            }
        }

        // Le dernier contenu significatif est-il un saut,
        // suivi seulement de runs d'espaces/tabulations ?
        // Une ligne d'espaces entre deux sauts est une ligne
        // vide rendue : la forme canonique émettrait
        // \n + espaces + \n, relu comme séparation par
        // l'anticipation ci-dessus (push 237, fuzz étendu
        // seed 1 cas 530 : le run d'espaces défaisait la
        // garde des deux sauts consécutifs).
        private static bool SautPrecedentMalgreBlancs(List<StyledInline> inlines)
        {
            for (int i = inlines.Count - 1; i >= 0; i--)
            {
                if (inlines[i] is StyledRun run && run.Texte.Trim(' ', '\t').Length == 0)
                    continue;
                return ReferenceEquals(inlines[i], StyledInline.SautDeLigne);
            }
            return false;
        }

        private void AjouterSaut(List<StyledInline> inlines)
        {
            ViderRunEnAttente(inlines);
            if (_inlinesRestants > 0) _inlinesRestants--;
            inlines.Add(StyledInline.SautDeLigne);
        }

        // Retire les sauts de ligne de tête/queue d'un paragraphe
        // ou d'un item (les séparations sont structurelles).
        private static void ElaguerInlines(List<StyledInline> inlines)
        {
            while (inlines.Count > 0 && inlines[0] is not StyledRun) inlines.RemoveAt(0);
            while (inlines.Count > 0 && inlines[inlines.Count - 1] is not StyledRun)
                inlines.RemoveAt(inlines.Count - 1);
        }

        // Espaces de bord d'un paragraphe : invisibles et
        // irreprésentables en forme canonique — un espace de
        // tête après une séparation de blocs est consommé par
        // SauterLignesVides à la relecture, une ligne finale
        // faite d'espaces devient une ligne vide. Les bords
        // sont élagués (espaces et tabulations du premier et
        // du dernier run, runs vidés et sauts exposés retirés)
        // pour que serialize(parse(serialize(m))) == serialize(m)
        // (fuzz v60, vérification exhaustive 2026-12-11).
        private static void ElaguerEspacesDeBord(List<StyledInline> inlines)
        {
            while (inlines.Count > 0 && inlines[0] is StyledRun premier)
            {
                string elague = premier.Texte.TrimStart(' ', '\t');
                if (elague.Length == premier.Texte.Length) break;
                if (elague.Length == 0) { inlines.RemoveAt(0); ElaguerInlines(inlines); continue; }
                inlines[0] = new StyledRun(elague, premier.Style);
                break;
            }
            while (inlines.Count > 0 && inlines[inlines.Count - 1] is StyledRun dernier)
            {
                string elague = dernier.Texte.TrimEnd(' ', '\t');
                if (elague.Length == dernier.Texte.Length) break;
                if (elague.Length == 0)
                {
                    inlines.RemoveAt(inlines.Count - 1);
                    ElaguerInlines(inlines);
                    continue;
                }
                inlines[inlines.Count - 1] = new StyledRun(elague, dernier.Style);
                break;
            }
        }

        private static bool EstTitre(string nom) =>
            nom.Length == 2 && nom[0] == 'h' && nom[1] >= '1' && nom[1] <= '6';

        private static StyledAlignement LireAlignement(string? valeur) => valeur switch
        {
            "center" => StyledAlignement.Centre,
            "right" => StyledAlignement.Droite,
            "justify" => StyledAlignement.Justifie,
            _ => StyledAlignement.Gauche,
        };

        private static bool EssayerTaille(string? valeur, out double taille)
        {
            taille = 0;
            if (valeur == null) return false;
            if (!double.TryParse(valeur.Trim(), NumberStyles.Float,
                    CultureInfo.InvariantCulture, out double lu))
                return false;
            if (double.IsNaN(lu) || double.IsInfinity(lu)) return false;
            taille = lu < 1 ? 1 : lu > 512 ? 512 : lu; // clamp D4
            return true;
        }

        private static bool EssayerCouleur(string? valeur, out string? canonique)
        {
            canonique = null;
            if (valeur == null) return false;
            string v = valeur.Trim();
            if (v.Length != 7 && v.Length != 9) return false;
            if (v[0] != '#') return false;
            for (int i = 1; i < v.Length; i++)
            {
                char c = v[i];
                bool hex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
                if (!hex) return false;
            }
            string maj = v.ToUpperInvariant();
            canonique = maj.Length == 9 && maj.StartsWith("#FF", StringComparison.Ordinal)
                ? "#" + maj.Substring(3)
                : maj;
            return true;
        }

        // Même contrat que le parseur Markdown
        // (EssayerUriAutorisee) : schéma http/https/mailto,
        // URI absolue valide, hôte non vide pour http/https.
        // Un [link=http://] accepté ici mais refusé par
        // MarkdownText casserait la conversion croisee
        // (fuzz v60, vérification exhaustive 2026-12-11).
        private static bool LienPermis(string? valeur)
        {
            if (string.IsNullOrWhiteSpace(valeur)) return false;
            string v = valeur.Trim();
            if (v.Length > 8192) return false;
            foreach (char c in v)
            {
                if (c < 0x20 || c == 0x7F || c == ' ') return false;
            }
            bool mailto = v.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase);
            if (!mailto
                && !v.StartsWith("http:", StringComparison.OrdinalIgnoreCase)
                && !v.StartsWith("https:", StringComparison.OrdinalIgnoreCase)) return false;
            if (!Uri.TryCreate(v, UriKind.Absolute, out Uri? uri) || uri == null) return false;
            if (uri.Scheme is not ("http" or "https" or "mailto")) return false;
            return mailto ? v.Length > "mailto:".Length : uri.Host.Length > 0;
        }

        // Reconnaît une balise à _pos sans la consommer.
        // Candidat borné : un '[' ou un '\n' avant le ']' rend
        // le '[' littéral — balayage linéaire, aucun retour
        // arrière quadratique (spec §5).
        private bool EssayerBalise(out Balise? balise)
        {
            balise = null;
            if (Fin || _s[_pos] != '[') return false;
            int i = _pos + 1;
            bool fermeture = false;
            if (i < _s.Length && _s[i] == '/') { fermeture = true; i++; }
            int debutNom = i;
            while (i < _s.Length && ((_s[i] >= 'a' && _s[i] <= 'z') || (_s[i] >= '0' && _s[i] <= '9'))) i++;
            if (i == debutNom) return false;
            string nom = _s.Substring(debutNom, i - debutNom);
            string? valeur = null;
            if (i < _s.Length && _s[i] == '=')
            {
                i++;
                int debutValeur = i;
                while (i < _s.Length && _s[i] != ']' && _s[i] != '[' && _s[i] != '\n') i++;
                if (i >= _s.Length || _s[i] != ']') return false;
                valeur = _s.Substring(debutValeur, i - debutValeur);
            }
            if (i >= _s.Length || _s[i] != ']') return false;
            i++;
            if (!EstNomConnu(nom, fermeture, valeur)) return false;
            balise = new Balise
            {
                Nom = nom,
                Fermeture = fermeture,
                Valeur = valeur,
                Longueur = i - _pos,
                Brut = _s.Substring(_pos, i - _pos),
            };
            return true;
        }

        private static bool EstNomConnu(string nom, bool fermeture, string? valeur)
        {
            switch (nom)
            {
                case "bold":
                case "italic":
                case "underline":
                case "strikethrough":
                case "sup":
                case "sub":
                case "code":
                case "item":
                case "quote":
                case "codeblock":
                    return valeur == null;
                case "font":
                case "size":
                case "color":
                case "highlight":
                case "link":
                    return !fermeture ? valeur != null : valeur == null;
                case "align":
                    if (fermeture) return valeur == null;
                    return valeur == "left" || valeur == "center"
                        || valeur == "right" || valeur == "justify";
                case "list":
                    if (fermeture) return valeur == null;
                    return valeur == null || valeur == "ordered";
                case "hr":
                    return !fermeture && valeur == null;
                default:
                    if (EstTitre(nom)) return valeur == null;
                    return false;
            }
        }
    }
}
