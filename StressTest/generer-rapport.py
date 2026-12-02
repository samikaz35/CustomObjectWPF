# -*- coding: utf-8 -*-
"""Générateur du rapport de test StressTest (CustomObjectWPF).

Produit Rapport-de-test-StressTest.docx dans ce dossier (StressTest/) :
un rapport à remplir pendant un run Windows du harnais de stress
(verdict par scénario : OK / Crash / Gel / Lent / Anomalie, mesures,
confirmations W1-W17, constats C déjà prouvés, récapitulatif).

Le registre des scénarios est PARSE depuis les sources du harnais
(Models/Scenarios/*.cs) à chaque génération : aucun scénario n'est recopié à
la main, donc le rapport suit automatiquement les ajouts et retraits.
La table ATTENDUS donne, par ID de scénario, le résultat sain attendu ;
un scénario sans attendu curé retombe sur sa Description du code (et le
générateur le signale), un attendu sans scénario est signalé aussi.

Régénération (à chaque version de la librairie) :
    python generer-rapport.py        (requiert python-docx : pip install python-docx)

À mettre à jour à chaque version, avant de régénérer :
  - VERSION_LIBRAIRIE ci-dessous ;
  - ATTENDUS (nouveaux scénarios), W_ITEMS et C_ITEMS (repris de
    RAPPORT-STRESS.md) : chaque ajout à la librairie (propriété,
    événement, effet, comportement) est ajouté dans la même version à
    MesFilms (usage normal) et au StressTest (scénario à bout), et ce
    rapport est mis à jour en conséquence. Le rapport n'est jamais
    édité à la main : on régénère.
"""

from __future__ import annotations

import datetime
import sys
from pathlib import Path

VERSION_LIBRAIRIE = "v58"

REGLE_PERMANENTE = (
    "Règle permanente : chaque ajout futur à la librairie (propriété, événement, "
    "effet, comportement) est ajouté dans la même version à MesFilms (usage normal) "
    "et au StressTest (scénario à bout). Les deux rapports de test sont mis à jour en "
    "conséquence (lignes ajoutées ou retirées, date de version inscrite). Les rapports "
    "sont régénérés par script (generer-rapport.py), jamais édités à la main."
)

# ---------------------------------------------------------------------------
# Mise en forme (intégrée pour garder ce générateur autonome)
# ---------------------------------------------------------------------------

from docx import Document
from docx.shared import Pt, Cm, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.oxml.ns import qn
from docx.oxml import OxmlElement

COULEUR_EN_TETE = "D9E2F3"   # bleu-gris clair, imprimable
COULEUR_TITRE = RGBColor(0x1F, 0x3A, 0x5F)
COULEUR_SECTION = RGBColor(0x1F, 0x3A, 0x5F)


def nouveau_document():
    doc = Document()
    section = doc.sections[0]
    section.top_margin = Cm(1.27)
    section.bottom_margin = Cm(1.27)
    section.left_margin = Cm(1.27)
    section.right_margin = Cm(1.27)
    normal = doc.styles["Normal"]
    normal.font.name = "Calibri"
    normal.font.size = Pt(10.5)
    normal.paragraph_format.space_after = Pt(4)
    normal.paragraph_format.space_before = Pt(0)
    for nom, taille in (("Heading 1", 14), ("Heading 2", 12), ("Heading 3", 11)):
        style = doc.styles[nom]
        style.font.name = "Calibri"
        style.font.size = Pt(taille)
        style.font.bold = True
        style.font.color.rgb = COULEUR_SECTION
        style.paragraph_format.space_before = Pt(12)
        style.paragraph_format.space_after = Pt(4)
        style.paragraph_format.keep_with_next = True
    return doc


def titre(doc, texte, sous_titre=None):
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    r = p.add_run(texte)
    r.bold = True
    r.font.size = Pt(20)
    r.font.color.rgb = COULEUR_TITRE
    p.paragraph_format.space_after = Pt(2)
    if sous_titre:
        p2 = doc.add_paragraph()
        p2.alignment = WD_ALIGN_PARAGRAPH.CENTER
        r2 = p2.add_run(sous_titre)
        r2.font.size = Pt(11)
        r2.font.color.rgb = RGBColor(0x40, 0x40, 0x40)
        p2.paragraph_format.space_after = Pt(10)


def paragraphe(doc, texte, gras=False, italique=False, taille=None):
    p = doc.add_paragraph()
    r = p.add_run(texte)
    r.bold = gras
    r.italic = italique
    if taille:
        r.font.size = Pt(taille)
    return p


def puce(doc, texte, gras_prefixe=None):
    p = doc.add_paragraph(style="List Bullet")
    if gras_prefixe:
        r = p.add_run(gras_prefixe)
        r.bold = True
    p.add_run(texte)
    return p


def _ombrer(cellule, couleur_hex):
    tcPr = cellule._tc.get_or_add_tcPr()
    shd = OxmlElement("w:shd")
    shd.set(qn("w:val"), "clear")
    shd.set(qn("w:fill"), couleur_hex)
    tcPr.append(shd)


def _repeter_en_tete(ligne):
    trPr = ligne._tr.get_or_add_trPr()
    tblHeader = OxmlElement("w:tblHeader")
    tblHeader.set(qn("w:val"), "true")
    trPr.append(tblHeader)


MOTS_AFFECTES_V58 = (
    "molette", "popup", "badge", "bordure", "thème", "theme",
    "maxlength", "itemssource", "survol", "hover", "empil",
    "calendrier", "calendar", "gelé", "freeze", "défilement",
)

IDS_NOUVEAUX_V58 = {
    "VAL-34", "VAL-35", "VAL-36", "VAL-37", "VAL-38", "VAL-39", "VAL-40",
    "VAL-41", "VAL-42", "VAL-43", "TXT-15", "TXT-16", "TXT-17", "TXT-18",
    "VIE-12", "PERSO-13",
}


def tableau(doc, en_tetes, lignes, largeurs_cm=None, taille=9.5):
    """Tableau à en-tête ombragé répété sur chaque page.

    en_tetes : liste de chaînes. lignes : liste de listes de chaînes.
    largeurs_cm : largeurs de colonnes en cm (optionnel).
    """
    t = doc.add_table(rows=1, cols=len(en_tetes))
    t.style = "Table Grid"
    t.alignment = WD_TABLE_ALIGNMENT.CENTER
    t.autofit = False
    en_tete = t.rows[0]
    _repeter_en_tete(en_tete)
    for i, texte in enumerate(en_tetes):
        cellule = en_tete.cells[i]
        _ombrer(cellule, COULEUR_EN_TETE)
        cellule.text = ""
        p = cellule.paragraphs[0]
        r = p.add_run(texte)
        r.bold = True
        r.font.size = Pt(taille)
        p.paragraph_format.space_after = Pt(1)
        p.paragraph_format.space_before = Pt(1)
    for ligne in lignes:
        cellules = t.add_row().cells
        # Surlignage (demande de Samuel, 2026-12-02) : jaune =
        # scénario nouveau v58 ; orange = à revoir (confirmations
        # W et retests C, jamais validés sous Windows).
        _id0 = str(ligne[0]).strip() if ligne else ""
        _couleur = None
        if _id0 in IDS_NOUVEAUX_V58:
            _couleur = "FFF2CC"
        elif _id0 == "VIE-02" or (_id0.startswith("W") and _id0[1:].isdigit()):
            _couleur = "FCE4D6"
        elif _id0.startswith("C") and _id0[1:].isdigit():
            _couleur = "FCE4D6"
        elif any(m in " ".join(str(x) for x in ligne).lower() for m in MOTS_AFFECTES_V58):
            # Bleu : scénario existant qui exerce un mécanisme
            # modifié en v58 (molette, popups, badges, bordures,
            # thèmes, ItemsSource...) sans être nouveau.
            _couleur = "DDEBF7"
        if _couleur:
            for _c in cellules:
                _ombrer(_c, _couleur)
        for i, texte in enumerate(ligne):
            cellules[i].text = ""
            p = cellules[i].paragraphs[0]
            r = p.add_run(str(texte))
            r.font.size = Pt(taille)
            p.paragraph_format.space_after = Pt(1)
            p.paragraph_format.space_before = Pt(1)
    if largeurs_cm:
        for i, largeur in enumerate(largeurs_cm):
            for cellule in t.columns[i].cells:
                cellule.width = Cm(largeur)
    doc.add_paragraph().paragraph_format.space_after = Pt(2)
    return t


def pied_de_page(doc, texte):
    section = doc.sections[0]
    pied = section.footer
    pied.is_linked_to_previous = False
    p = pied.paragraphs[0]
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    r = p.add_run(texte + " — page ")
    r.font.size = Pt(8)
    r.font.color.rgb = RGBColor(0x60, 0x60, 0x60)
    # Champ PAGE (numéro de page automatique)
    champ = OxmlElement("w:fldSimple")
    champ.set(qn("w:instr"), "PAGE")
    run = OxmlElement("w:r")
    rPr = OxmlElement("w:rPr")
    sz = OxmlElement("w:sz")
    sz.set(qn("w:val"), "16")
    rPr.append(sz)
    run.append(rPr)
    t = OxmlElement("w:t")
    t.text = "1"
    run.append(t)
    champ.append(run)
    p._p.append(champ)

# ---------------------------------------------------------------------------
# Parseur du registre des scénarios (intégré — lit Models/Scenarios/*.cs du harnais)
# ---------------------------------------------------------------------------


import json
import re
import sys
from pathlib import Path

__all__ = ["extraire_scenarios", "ErreurParse"]

# Ordre canonique des groupes (celui du RAPPORT-STRESS.md, partie 4, et du
# commentaire de ScenarioBase.Id : VAL-, TXT-, PERF-, VIE-, SEC-, PERSO-).
# Sert uniquement au tri de la liste retournée ; les libellés de groupe
# viennent toujours du code source.
_RANG_PREFIXE = {"VAL": 0, "TXT": 1, "PERF": 2, "VIE": 3, "SEC": 4, "PERSO": 5}

_PROPRIETES_TEXTE = ("Id", "Groupe", "Titre", "Controle", "Description")
_PROPRIETES_REQUISES = ("Id", "Groupe", "Titre")


class ErreurParse(Exception):
    """Levée quand une source du harnais ne peut pas être extraite proprement."""


# --------------------------------------------------------------------------
# Masquage : neutralise commentaires et littéraux pour l'analyse structurelle
# --------------------------------------------------------------------------

def _fin_chaine_reguliere(texte: str, debut: int) -> int:
    """Indice juste après la chaîne régulière qui commence à `debut` (guillemet)."""
    i = debut + 1
    n = len(texte)
    while i < n:
        c = texte[i]
        if c == "\\":
            i += 2
            continue
        if c == '"':
            return i + 1
        if c == "\n":
            break  # chaîne régulière non terminée : on s'arrête à la ligne
        i += 1
    return i


def _fin_chaine_verbatim(texte: str, debut: int) -> int:
    """Indice juste après la chaîne verbatim qui commence à `debut` (guillemet)."""
    i = debut + 1
    n = len(texte)
    while i < n:
        if texte[i] == '"':
            if i + 1 < n and texte[i + 1] == '"':
                i += 2
                continue
            return i + 1
        i += 1
    return i


def _fin_chaine_brute(texte: str, debut: int, nb_guillemets: int) -> int:
    """Indice juste après la chaîne brute (raw string) qui commence à `debut`."""
    i = debut + nb_guillemets
    n = len(texte)
    while i < n:
        if texte[i] == '"':
            j = i
            while j < n and texte[j] == '"':
                j += 1
            if j - i >= nb_guillemets:
                return i + nb_guillemets
            i = j
        else:
            i += 1
    return i


def _fin_caractere(texte: str, debut: int) -> int:
    """Indice juste après le littéral caractère qui commence à `debut` (apostrophe)."""
    i = debut + 1
    n = len(texte)
    while i < n:
        c = texte[i]
        if c == "\\":
            i += 2
            continue
        if c == "'":
            return i + 1
        if c == "\n":
            break
        i += 1
    return i


def _masquer(texte: str) -> str:
    """
    Retourne une copie de même longueur où commentaires et littéraux
    (chaînes, caractères) sont remplacés par des espaces (sauts de ligne
    conservés). L'analyse structurelle (accolades, points-virgules, motifs
    de propriétés) se fait sur ce masque sans risque d'être trompée par un
    « ; », un « { » ou un « // » à l'intérieur d'une chaîne.
    """
    sortie = list(texte)
    i = 0
    n = len(texte)

    def blanchir(debut: int, fin: int) -> None:
        for k in range(debut, fin):
            if sortie[k] not in "\n\r":
                sortie[k] = " "

    while i < n:
        c = texte[i]
        suivant = texte[i + 1] if i + 1 < n else ""
        if c == "/" and suivant == "/":
            fin = texte.find("\n", i)
            fin = n if fin == -1 else fin
            blanchir(i, fin)
            i = fin
        elif c == "/" and suivant == "*":
            fin = texte.find("*/", i + 2)
            fin = n if fin == -1 else fin + 2
            blanchir(i, fin)
            i = fin
        elif c == '"' or (c in "$@") and suivant == '"':
            # Chaîne : régulière, verbatim (@"..."), interpolée ($"..."),
            # verbatim interpolée ($@"..." / @$"...") ou brute ("""...""").
            debut = i
            verbatim = False
            j = i
            while j < n and texte[j] in "$@":
                if texte[j] == "@":
                    verbatim = True
                j += 1
            nb_guillemets = 0
            while j + nb_guillemets < n and texte[j + nb_guillemets] == '"':
                nb_guillemets += 1
            if nb_guillemets >= 3:
                fin = _fin_chaine_brute(texte, j, nb_guillemets)
            elif verbatim:
                fin = _fin_chaine_verbatim(texte, j)
            else:
                fin = _fin_chaine_reguliere(texte, j)
            blanchir(debut, fin)
            i = fin
        elif c == "'":
            fin = _fin_caractere(texte, i)
            blanchir(i, fin)
            i = fin
        else:
            i += 1
    return "".join(sortie)


# --------------------------------------------------------------------------
# Décodage des littéraux chaînes C#
# --------------------------------------------------------------------------

_ECHAPPEMENTS = {
    "0": "\0", "a": "\a", "b": "\b", "f": "\f", "n": "\n",
    "r": "\r", "t": "\t", "v": "\v", "\\": "\\", '"': '"', "'": "'",
}


def _decoder_reguliere(contenu: str) -> str:
    """Décode le contenu (sans guillemets) d'une chaîne régulière C#."""
    morceaux: list[str] = []
    i = 0
    n = len(contenu)
    while i < n:
        c = contenu[i]
        if c != "\\":
            morceaux.append(c)
            i += 1
            continue
        if i + 1 >= n:
            morceaux.append("\\")
            break
        e = contenu[i + 1]
        if e in _ECHAPPEMENTS:
            morceaux.append(_ECHAPPEMENTS[e])
            i += 2
        elif e == "u":
            morceaux.append(chr(int(contenu[i + 2:i + 6], 16)))
            i += 6
        elif e == "U":
            morceaux.append(chr(int(contenu[i + 2:i + 10], 16)))
            i += 10
        elif e == "x":
            j = i + 2
            while j < n and j < i + 6 and contenu[j] in "0123456789abcdefABCDEF":
                j += 1
            morceaux.append(chr(int(contenu[i + 2:j], 16)))
            i = j
        else:
            # Échappement inconnu : on garde le caractère tel quel plutôt
            # que d'échouer (le code du harnais n'en contient pas).
            morceaux.append(e)
            i += 2
    return "".join(morceaux)


def _lire_litteral(texte: str, debut: int) -> tuple[str, int]:
    """
    Lit le littéral chaîne C# qui commence à `debut` dans le texte original.
    Retourne (valeur décodée, indice juste après le littéral).
    Pour une chaîne interpolée, seuls les segments littéraux sont gardés
    (les trous {…} sont omis) : les métadonnées du harnais n'en contiennent
    pas, et une valeur interpolée ne serait de toute façon pas extractible
    statiquement de façon fiable.
    """
    n = len(texte)
    verbatim = False
    interpolee = False
    j = debut
    while j < n and texte[j] in "$@":
        if texte[j] == "@":
            verbatim = True
        if texte[j] == "$":
            interpolee = True
        j += 1
    if j >= n or texte[j] != '"':
        raise ErreurParse(f"littéral chaîne attendu à la position {debut}")
    nb_guillemets = 0
    while j + nb_guillemets < n and texte[j + nb_guillemets] == '"':
        nb_guillemets += 1
    if nb_guillemets >= 3:
        fin = _fin_chaine_brute(texte, j, nb_guillemets)
        contenu = texte[j + nb_guillemets:fin - nb_guillemets]
        # Chaîne brute multiligne : C# retire l'indentation commune et les
        # sauts de ligne de bord ; on approxime par un strip des bords.
        return contenu.strip("\n\r"), fin
    if verbatim:
        fin = _fin_chaine_verbatim(texte, j)
        contenu = texte[j + 1:fin - 1].replace('""', '"')
        return contenu, fin
    fin = _fin_chaine_reguliere(texte, j)
    contenu = texte[j + 1:fin - 1]
    if interpolee:
        contenu = re.sub(r"\{[^{}]*\}", "", contenu)
        contenu = contenu.replace("{{", "{").replace("}}", "}")
    return _decoder_reguliere(contenu), fin


def _evaluer_expression_chaine(expression: str, contexte: str) -> str:
    """
    Évalue une expression C# composée uniquement de littéraux chaînes
    concaténés par « + » (parenthèses permises). Tout autre élément
    (identifiant, appel, interpolation réelle…) lève ErreurParse :
    l'extraction mécanique ne devine jamais une valeur.
    """
    morceaux: list[str] = []
    i = 0
    n = len(expression)
    attendu_litteral = True
    while i < n:
        c = expression[i]
        if c.isspace() or c in "()":
            i += 1
            continue
        if c == "+":
            if attendu_litteral:
                raise ErreurParse(f"{contexte} : « + » inattendu dans l'expression")
            attendu_litteral = True
            i += 1
            continue
        if c == '"' or (c in "$@" and i + 1 < n and (expression[i + 1] == '"' or expression[i + 1] in "$@")):
            if not attendu_litteral:
                raise ErreurParse(f"{contexte} : deux littéraux sans « + » entre eux")
            valeur, i = _lire_litteral(expression, i)
            morceaux.append(valeur)
            attendu_litteral = False
            continue
        raise ErreurParse(
            f"{contexte} : expression non extractible mécaniquement "
            f"(caractère « {c} ») — seuls les littéraux concaténés sont pris en charge"
        )
    if attendu_litteral:
        raise ErreurParse(f"{contexte} : expression de chaîne vide ou tronquée")
    return "".join(morceaux)


# --------------------------------------------------------------------------
# Extraction des classes de scénarios
# --------------------------------------------------------------------------

_MOTIF_CLASSE = re.compile(r"\bclass\s+(\w+)\s*:\s*ScenarioBase\b")
_MOTIF_PROPRIETE = re.compile(
    r"\boverride\s+(string|bool)\s+(" + "|".join(_PROPRIETES_TEXTE + ("Dangereux",)) + r")\b"
)


def _corps_classe(masque: str, debut: int, contexte: str) -> tuple[int, int]:
    """Retourne (début, fin) du corps {…} de la classe déclarée à `debut`."""
    ouvrante = masque.find("{", debut)
    if ouvrante == -1:
        raise ErreurParse(f"{contexte} : accolade ouvrante de classe introuvable")
    profondeur = 0
    for i in range(ouvrante, len(masque)):
        if masque[i] == "{":
            profondeur += 1
        elif masque[i] == "}":
            profondeur -= 1
            if profondeur == 0:
                return ouvrante + 1, i
    raise ErreurParse(f"{contexte} : accolade fermante de classe introuvable")


def _expression_propriete(masque: str, texte: str, fin_nom: int, contexte: str) -> str:
    """
    Retourne le texte original de l'expression d'une propriété dont le nom
    se termine à `fin_nom`. Prend en charge les formes « => expr; » et
    « { get { return expr; } } » / « { get => expr; } ».
    """
    reste = masque[fin_nom:fin_nom + 400]
    fleche = re.match(r"\s*=>", reste)
    if fleche:
        debut_expr = fin_nom + fleche.end()
        fin_expr = masque.find(";", debut_expr)
        if fin_expr == -1:
            raise ErreurParse(f"{contexte} : point-virgule de fin d'expression introuvable")
        return texte[debut_expr:fin_expr]
    # Forme accesseur : chercher « return … ; » ou « get => … ; » dans le bloc.
    ouvrante = masque.find("{", fin_nom)
    if ouvrante == -1:
        raise ErreurParse(f"{contexte} : ni « => » ni bloc d'accesseur après la propriété")
    profondeur = 0
    fermante = -1
    for i in range(ouvrante, len(masque)):
        if masque[i] == "{":
            profondeur += 1
        elif masque[i] == "}":
            profondeur -= 1
            if profondeur == 0:
                fermante = i
                break
    if fermante == -1:
        raise ErreurParse(f"{contexte} : bloc d'accesseur non fermé")
    bloc = masque[ouvrante:fermante]
    retour = re.search(r"\breturn\b", bloc)
    if retour:
        debut_expr = ouvrante + retour.end()
        fin_expr = masque.find(";", debut_expr)
        return texte[debut_expr:fin_expr]
    fleche = re.search(r"=>", bloc)
    if fleche:
        debut_expr = ouvrante + fleche.end()
        fin_expr = masque.find(";", debut_expr)
        return texte[debut_expr:fin_expr]
    raise ErreurParse(f"{contexte} : accesseur sans « return » ni « => »")


def _extraire_fichier(chemin: Path) -> list[dict]:
    texte = chemin.read_text(encoding="utf-8-sig")
    masque = _masquer(texte)
    scenarios: list[dict] = []
    for m in _MOTIF_CLASSE.finditer(masque):
        nom_classe = m.group(1)
        contexte = f"{chemin.name}::{nom_classe}"
        # Classe abstraite (base intermédiaire) : pas un scénario exécutable.
        avant = masque[max(0, m.start() - 200):m.start()]
        segment = avant[avant.rfind("}") + 1:]
        if re.search(r"\babstract\b", segment):
            continue
        debut_corps, fin_corps = _corps_classe(masque, m.end(), contexte)
        corps_masque = masque[debut_corps:fin_corps]
        valeurs: dict[str, str] = {}
        dangereux = False
        for pm in _MOTIF_PROPRIETE.finditer(corps_masque):
            type_prop, nom_prop = pm.group(1), pm.group(2)
            expr = _expression_propriete(
                masque, texte, debut_corps + pm.end(), f"{contexte}.{nom_prop}"
            )
            if type_prop == "bool":
                valeur_bool = expr.strip()
                if valeur_bool not in ("true", "false"):
                    raise ErreurParse(
                        f"{contexte}.{nom_prop} : valeur booléenne non littérale « {valeur_bool} »"
                    )
                dangereux = valeur_bool == "true"
            else:
                valeurs[nom_prop] = _evaluer_expression_chaine(
                    expr, f"{contexte}.{nom_prop}"
                )
        for requise in _PROPRIETES_REQUISES:
            if requise not in valeurs:
                raise ErreurParse(f"{contexte} : propriété {requise} manquante")
        scenarios.append({
            "id": valeurs["Id"],
            "titre": valeurs["Titre"],
            "groupe": valeurs["Groupe"],
            "controle": valeurs.get("Controle", ""),
            "description": valeurs.get("Description", ""),
            "dangereux": dangereux,
            "classe": nom_classe,
            "fichier": chemin.name,
        })
    return scenarios


def _cle_tri(scenario: dict) -> tuple:
    m = re.match(r"^([A-Z]+)-(\d+)$", scenario["id"])
    if m:
        return (_RANG_PREFIXE.get(m.group(1), 99), int(m.group(2)), scenario["id"])
    return (99, 0, scenario["id"])


def extraire_scenarios(dossier_stress) -> list[dict]:
    """
    Extrait le registre des scénarios du harnais StressTest.

    Paramètre : chemin du dossier StressTest/ (str ou Path), quel que soit
    le dossier de travail courant. Les sources lues sont
    Models/Scenarios/*.cs sous ce dossier (structure MVVM ; replis :
    Scenarios/*.cs, puis les *.cs directement sous le dossier).

    Retourne la liste des scénarios triée par groupe (ordre canonique
    VAL, TXT, PERF, VIE, SEC, PERSO) puis par numéro. Chaque scénario est
    un dict : id, titre, groupe, controle, description, dangereux (bool),
    classe (nom de la classe C#), fichier (nom du fichier source).

    Lève ErreurParse si une classe de scénario est mal formée (propriété
    requise manquante, expression non littérale) ou si deux scénarios
    partagent le même Id.
    """
    dossier = Path(dossier_stress)
    if not dossier.is_dir():
        raise ErreurParse(f"dossier StressTest introuvable : {dossier}")
    dossier_scenarios = dossier / "Models" / "Scenarios"
    if not dossier_scenarios.is_dir():
        dossier_scenarios = dossier / "Scenarios"
    if not dossier_scenarios.is_dir():
        dossier_scenarios = dossier
    fichiers = sorted(dossier_scenarios.glob("*.cs"))
    if not fichiers:
        raise ErreurParse(f"aucun fichier .cs dans {dossier_scenarios}")
    scenarios: list[dict] = []
    for fichier in fichiers:
        scenarios.extend(_extraire_fichier(fichier))
    vus: dict[str, str] = {}
    for s in scenarios:
        if s["id"] in vus:
            raise ErreurParse(
                f"Id en double : {s['id']} ({vus[s['id']]} et {s['fichier']}::{s['classe']})"
            )
        vus[s["id"]] = f"{s['fichier']}::{s['classe']}"
    scenarios.sort(key=_cle_tri)
    return scenarios

# ---------------------------------------------------------------------------
# Données curées — À METTRE À JOUR À CHAQUE VERSION (voir l'en-tête)
# ---------------------------------------------------------------------------

ATTENDUS = {'VAL-00': 'Value posée à NaN, +∞ puis −∞ est relue finie et dans [Minimum, Maximum] à chaque '
           'fois, sans crash.',
 'VAL-01': 'Value reste finie dans [Minimum, Maximum] malgré bornes NaN, inversées ou égales et '
           'pas invalides ; les rejets RangeBase sont journalisés sans crash ; clavier exact '
           '(flèches = SmallChange, PageUp = LargeChange, Home/End = bornes) ; aucun snap quand '
           'TickFrequency=0.',
 'VAL-02': 'LowerValue ≤ UpperValue et valeurs finies en tout temps : Minimum=+∞ relu égal à Maximum (pastilles rejointes, v57 C6), Maximum=−∞ remonté à Minimum, bornes inversées corrigées ; SmallChange 0 respecté (immobile), négatif inversé, NaN remplacé par le défaut ; pas clavier exacts.',
 'VAL-03': 'Value bornée dans [Minimum, Maximum] (Minimum > Maximum ou borne NaN : W4 encore ouvert, Anomalie attendue possible) ; Increment 0 immobile, négatif inversé, NaN ignoré sans téléportation, +∞ borné ; saisies « 1e999 », « NaN », « abc » refusées proprement ; milliers acceptés (« 1 000 » → 1000, v57 C17) ; Format « Q » ou guillemet non fermé : champ relu = nombre brut (repli v57 C5), aucun crash.',
 'VAL-04': 'Arrondis exacts aux frontières 4.24/4.25/4.5/4.75 (entier et demi-icône), un seul '
           'ValueChanged par vrai changement ; Maximum 0 ou négatif coercé à 1, Value re-bornée '
           'quand Maximum descend ; Maximum=1000 reconstruit en < 5 s ; IconSize/IconSpacing NaN '
           'ou négatifs sans DesiredSize NaN ni crash.',
 'VAL-05': 'Value coercée dans les bornes effectives (v57 W3) : 150→100, −20→0, NaN→0, +∞→100, −∞→0 ; Minimum>Maximum → Value=Minimum (bornes relues telles quelles) ; Minimum NaN → lo effectif 0, Maximum NaN → hi=lo ; ValueChanged seulement sur vrai changement ; BarHeight/RingThickness/StartAngle extrêmes sans géométrie NaN.',
 'VAL-06': 'CurrentPage toujours dans [1, TotalPages] — et 1 quand TotalPages=0 (W5 encore ouvert, Anomalie attendue possible) — pour TotalPages 0/1/2/100 000/int.MaxValue et MaxVisiblePages 0/1/2/3/1000/négatif ; fenêtre sans débordement à TotalPages=2 000 000 000 (boutons {1, 1500000000}, v57 C26) ; PageChanged cohérent ; nombre de boutons numérotés exact ; clavier Home/End/flèches exact.',
 'VAL-07': 'SelectedIndex/SelectedItem/SelectedValue toujours cohérents : index −2 ou 99999 → '
           '−1/null/null, SelectedValue introuvable ou de mauvais type → −1 et valeur effacée ; '
           'chemins inexistants sans crash, chemins imbriqués résolus (Nom.Length) ; doublons '
           "Equals : l'index explicite est conservé et SelectionChanged part quand l'index change.",
 'VAL-08': 'ItemsSource null/vide → sélection effacée ; demandes posées avant les items appliquées '
           'à leur arrivée (croissance ObservableCollection incluse) ; 50 000 items posés et '
           'dropdown ouvert en < 5 s ; remplacement dropdown ouvert : liste et sélection à jour ; '
           "énumérateur qui lève : aucun item de l'ancien cache ne reste sélectionnable ; "
           'ItemsSource chaîne traitée en caractères.',
 'VAL-09': '50 000 items chargés en < 5 s, ScrollIntoView du dernier exact ; SelectedIndex '
           '−2/99999 → −1/null ; 1000 ajouts SelectedItems en mode Multiple en < 5 s ; retrait '
           "d'un item sélectionné cohérent ; remplacement de source efface la sélection ; "
           'ItemBadgeTextPath invalide/imbriqué sans crash.',
 'VAL-10': "50 changements de texte sur 20 000 objets en < 10 s ; DisplayMemberPath pointé « Nom.Length » résolu en longueurs (v57 C8 : « Produit » ne matche rien, « 9 » ouvre) ; dropdown ouvert seulement quand des suggestions existent (fermé sur texte absent ou chemin inexistant, ouvert sur filtre vide) ; choix clavier (flèche + Entrée) lève SuggestionSelected une fois et pose le texte ; MaxSuggestions respecté ; ItemsSource null ou remplacée pendant l'ouverture sans état incohérent.",
 'VAL-11': 'SelectedDate MinValue/MaxValue affichés sans crash, DisplayDate suit SelectedDate ; saisies invalides (« 32/13/2025 », « 29/02/2025 », « abc ») refusées avec champ restauré et date inchangée, « 29/02/2024 » acceptée, vide → null ; saisie avec heure (« 18/11/2026 14:30 ») → SelectedDate à minuit (v57 C15) ; DateFormat « Q » : champ relu en repli dd/MM/yyyy et saisie acceptée par analyse libre (v57 C4).',
 'VAL-12': 'Poses en code hors journée (24:00/25:30/−1 h/48:15, TimeSpan.MaxValue/MinValue) : propriété relue telle quelle, champ = heure du jour modulo 24 h, aucun crash (v57 C14) ; saisies « 23:60 », « 24:00 », « 25:00 », « −01:00 », « 1.14:30 » rejetées avec champ restauré (C10) ; « 14h30 », « 9h05 », « 14h » acceptées (C11b) ; MinuteStep 0 immobile, négatif inversé, 90 et int.MaxValue sans débordement ; TimeFormat invalide protégé.',
 'VAL-13': 'TryAddTag rogne, refuse vide/null/doublon (selon AllowDuplicates) et respecte MaxTags '
           '; AddTagsFromText compte juste et ne crée pas de tags fantômes ; collages multiligne, '
           'point-virgule ou tabulation sans tags à caractères de contrôle embarqués ; Tags.Add '
           'direct et Tags null sans état incohérent ; événements exacts.',
 'VAL-14': "1000 tags posés d'un coup relus 1000, rendus (1000 pastilles + champ) en < 5 s ; 1000 "
           'ajouts puis 1000 retraits en rafale : comptes finaux exacts, 1000 TagsChanged par '
           'rafale, chaque rafale < 8 s.',
 'VAL-15': 'TryParseHex accepte les formes valides et refuse « #GGGGGG », « #12 », « rouge », vide '
           'sans crash ; hex invalide au champ : couleur inchangée et champ restauré ; hex valide '
           '+ Entrée lève ColorConfirmed une fois ; alpha 0/128 conservé au round-trip hex et aux '
           'curseurs RGB ; #AARRGGBB traité de façon cohérente ; 500 préréglages en < 3 s.',
 'VAL-16': "20 cycles : Échap restaure la couleur d'ouverture sans ColorConfirmed, fermeture "
           'confirme une fois avec anciennes/nouvelles valeurs justes ; DropDownOpened/Closed = '
           '20/20, ColorConfirmed total = 10 ; IsEmpty coercé à False sans AllowEmpty, pose de '
           "couleur pendant l'état vide sort de l'état vide ; Échap après IsEmpty restaure l'état "
           "d'ouverture.",
 'VAL-17': '20 niveaux dépliés/repliés en cascade en < 5 s avec comptes Expanded/Collapsed exacts '
           '; replier la racine ne replie pas les enfants (état conservé, 1 seul Collapsed) ; 100 '
           'bascules de la racine : parité et hauteur finie > 0 ; Header/Content null et '
           'directions de dépliage sans crash.',
 'VAL-18': "200 onglets ajoutés en < 5 s ; retrait de l'onglet sélectionné replie la sélection sur "
           'un voisin valide, retrait de tous → −1/null ; SelectedIndex 999/−5 borné, SelectedItem '
           'absent → −1 ; SelectionChanged seulement sur vrai changement ; '
           'TabHeight/TabFontSize/TabSpacing NaN sans DesiredSize NaN.',
 'VAL-19': 'SelectedIndex toujours borné (jamais « aucun » quand il y a des items, −1/null quand '
           "la liste est vide) ; demande posée pendant liste vide appliquée à l'arrivée des items "
           '; source remplacée plus courte re-bornée ; ItemsSource chaîne et items null sans '
           'incohérence Item/Index ; 100 segments en < 3 s ; SelectionChanged seulement sur vrai '
           'changement.',
 'VAL-20': 'Aucune DesiredSize NaN : Card avec Content/Title null, titre de 100 000 caractères (< '
           '5 s), 50 cartes imbriquées (< 5 s), TitleFontSize NaN/négatif ; Divider avec '
           'LinePattern « abc », « 0,0 », « 1e999 », 10 000 nombres (< 5 s), Thickness NaN/−5/+∞, '
           'TextSpacing NaN, Spacing négatif — le tout sans crash.',
 'VAL-21': 'Text null relu vide, 100 000 caractères relus intacts en < 5 s, CaretIndex à la fin ; Watermark géant sans géométrie NaN ; InputMask invalide → IsValid=False, masque \\d{3} exact ; masque catastrophique « (a+)+$ » coupé par le timeout 100 ms v57 (< 1 s, IsValid=False, plus de gel calibré) ; MaxLength ne tronque pas une pose en code ; SearchBox : 100 frappes < 10 s, Entrée lève Search.',
 'VAL-22': 'Mot de passe de 10 000 caractères relu intact en < 3 s avec un seul PasswordChanged ; '
           'unicode/emoji/combinants exacts ; MaxLength ne tronque que la frappe et la propriété '
           'reste synchronisée avec le champ interne ; CustomRegex invalide → IsValid/IsRegexValid '
           'False avec message, \\d+ exact ; regex catastrophique évaluée en < 3 s ; 1000 bascules '
           'de révélation = 1000 événements, état final juste ; force : les lettres accentuées '
           'comptent comme lettres.',
 'VAL-23': 'Cycle trois états exact (999 bascules = 333/333/333, retour à False) ; IsChecked null '
           'permis sans IsThreeState, bascule depuis null cohérente ; InvertOnOff sans effet sur '
           'IsChecked ni événements ; 1000 bascules ToggleSwitch : parité exacte ; RadioButton '
           'GroupName partagé entre panneaux : exactement un coché en tout temps sur 500 '
           'alternances.',
 'TXT-01': 'Text de 1 Mo puis 5 Mo relu caractère pour caractère, WordCount/CharacterCount exacts '
           '; pose + layout < 30 s (1 Mo), < 60 s (5 Mo), < 30 s (1 Mo sur une seule ligne) ; '
           'après vidage, compteurs à 0/0.',
 'TXT-02': 'Aperçu rendu en < 8 s pour chaque charge (emphase imbriquée, 60 000 crochets, 50 000 '
           'marqueurs) ; constructions non fermées affichées en texte brut (bloc code non fermé '
           'visible, lien non fermé = 0 lien, texte conservé) ; titres sans espace ou à 7 # rendus '
           'en paragraphes, « # Vrai titre » en titre niveau 1 ; texte source toujours intact '
           "après l'aperçu.",
 'TXT-03': '10 000 paragraphes, 10 000 titres et listes de 10 000 éléments rendus avec le nombre '
           'de blocs exact (10 000 / 10 000 / 10 000, numérotée 5 000, citations+règles 4 000), '
           'chaque aperçu < 20 s et 3 bascules < 30 s ; liste indentée complète, texte source '
           'inchangé.',
 'TXT-04': 'Sur 10 000 blocs : modifier Text en aperçu re-rend le bloc modifié (10 000 blocs, < 20 '
           's) ; édition F2 : compteurs provisoires exacts, confirmation par perte de focus '
           '(TextChanged levé une fois, aperçu re-rendu), Échap annule sans trace ; Document ou '
           "Text remplacé pendant l'édition : le changement externe gagne et l'édition est "
           'abandonnée proprement.',
 'TXT-05': 'Recherche littérale : « .* » ne trouve que le littéral, « (a+)+$ » répond en < 100 ms, '
           '« ( » trouvé avec retour au début (wrap) ; casse insensible, positions exactes, '
           'FindPrevious symétrique ; recherche fonctionnelle en aperçu Markdown ; 5000 FindNext '
           'en rafale < 5 s avec 5000 trouvés.',
 'TXT-06': 'Zoom relu borné dans [0,5 ; 3,0] pour 0,1/100/NaN/±∞/−5, sans DesiredSize NaN ; pose '
           'avant template conservée après template ; zoom 3× sur 10 000 blocs en aperçu < 20 s '
           'avec 10 000 blocs.',
 'TXT-07': 'Frappe réelle annulée/rétablie exactement (Undo → texte initial, Redo → texte frappé, pile épuisée sans crash) ; poses externes différentes : le document est remplacé, Undo sans effet sur le nouveau document (ancien Undo perdu, documenté — la pose identique le préserve, TXT-13) ; Undo en aperçu met à jour texte et aperçu ; 500 frappes + 500 Undo + 500 Redo : longueurs 500/0/500 en < 10 s.',
 'TXT-08': '4000 poses externes incrémentales : longueur 16 000 et 4000 mots, 4000 TextChanged '
           '(une par pose), < 15 s ; frappe réelle au curseur : mêmes totaux en < 15 s.',
 'TXT-09': 'SpellCheck sur 1 Mo activé en < 15 s sans modifier le texte ; 20 bascules SpellCheckEnabled sans altération ; infobulles fr/en réellement différentes (« Gras »/« Bold ») ; UiLanguage cyclée (fr/de/es/it/en/xx/fr-FR/vide/« !!! »/null) pendant 500 frappes : WordCount final 501 intact, < 15 s ; correcteur : Language interne suit UiLanguage (de→de-DE, it-IT→it-IT telle quelle, vide→héritée fr-FR, v57 C12).',
 'TXT-10': "200 rondes de bascules gras/italique/etc. via les pairs d'automatisation en < 15 s : "
           'texte et compteurs inchangés, parité des mises en forme exacte (pair = Normal) ; '
           'ClearFormatting remet Normal sans toucher au texte ; en aperçu, boutons de mise en '
           "forme désactivés sauf la bascule d'aperçu ; retour en source réactive tout.",
 'TXT-11': 'https et mailto rendus cliquables, lien dans un gras présent, URL de 10 000 caractères '
           'intacte ; javascript:, data:, file: et liens relatifs rendus en texte brut (aucun '
           'Hyperlink) ; « [[x]] » en texte brut ; aucun lien créé dans un bloc de code.',
 'TXT-12': 'WordCount/CharacterCount exacts sur les cas témoins, espaces insécables U+00A0/U+202F '
           'comptés comme séparateurs de mots ; accolades {0} {1} sans effet sur la barre de '
           'statut (nombre de mots affiché juste) ; emoji comptés en unités UTF-16 ; TextChanged '
           'seulement sur vrai changement (poses a,a,b = 2) ; Text/Document null → vide '
           'coercé/nouveau document vide, compteurs justes avant template.',
 'PERF-00': '200 contrôles mixtes créés et disposés (layout) sans crash, mesures '
            'création/layout/mémoire journalisées, retrait propre.',
 'PERF-01': '50 000 éléments chargés (virtualisation), ScrollIntoView début/milieu/fin avec '
            'offsets dans [0, ScrollableHeight] sans NaN ; 1000 sélections aléatoires : '
            'SelectedIndex final juste, SelectionChanged entre 990 et 1000 ; durée sous le seuil '
            'Lent du scénario (20 s).',
 'PERF-02': 'Dropdown de 50 000 éléments ouvert, filtre tapé frappe par frappe sans fermeture du '
            "dropdown, sélection de l'index 49999 puis réouverture réussie ; DropDownClosed levé à "
            'la fermeture ; durée sous le seuil Lent du scénario (20 s).',
 'PERF-03': '« Suggestion 49999 » tapé caractère par caractère sur 50 000 suggestions : texte '
            'final exact, frappe sans résultat (« zzz ») puis effacement propres, chaque frappe '
            'chronométrée dans le journal.',
 'PERF-04': '500 contrôles de tous les types créés et disposés, bascule de thème et bascule '
            'UiLanguage appliquées à tous les RichTextBox présents, sans crash ; mesures '
            'création/layout journalisées.',
 'PERF-05': '100 bascules de thème sur 100 contrôles : ThemeChanged levé exactement 100 fois, '
            'croissance mémoire nette après GC forcé ≤ 8 Mio.',
 'PERF-06': '100 bascules UiLanguage (fr/en/de/es + « xx » → repli anglais) sur 10 RichTextBox et '
            '10 FilePicker : langue finale appliquée partout, retour au français complet, mémoire '
            '≤ 8 Mio après GC.',
 'PERF-07': 'Néon activé sur 200 contrôles (200 effets appliqués), layout sans crash, extinction '
            'complète ; mémoire redescendue (≤ 8 Mio après extinction + GC).',
 'PERF-08': '200 redimensionnements 200×150 ↔ 1600×1200 : taille finale 1600×1200 (±8) atteinte, '
            '100 contrôles survivants, aucun crash de layout.',
 'PERF-09': '10 000 mises à jour TwoWay : valeurs finales exactes sur Slider/Rating/NumericUpDown, '
            'événements bornés (≤ 31 000, pas de boucle de coercition) ; sens inverse ×1000 '
            'synchronisé partout ; boucle texte ×10 000 : texte final « v9999 », TextChanged ≈ 10 '
            '000 (borne 10 010).',
 'PERF-10': '3 cycles de 1000 contrôles créés/affichés/détruits : 0 instance vivante après GC '
            'forcé à chaque cycle, croissance mémoire cycle 3 − cycle 1 ≤ 16 Mio.',
 'PERF-11': '100 Toast en rafale (0,3 s, 4 types) : tous affichés (jamais plus de toasts que '
            "d'appels Show), tous disparus et retirés de l'arbre visuel ; rafale persistante "
            'fermée à la main complètement ; mémoire ≤ 8 Mio.',
 'PERF-12': '75 barres indéterminées retirées : 0 instance vivante après GC (horloges arrêtées au '
            'déchargement) ; ré-ajout des mêmes instances : animation repartie, toujours '
            'indéterminées et chargées, sans crash.',
 'PERF-13': '10 ScrollViewer imbriqués : défilement milieu/fin/retour à chaque niveau avec offsets '
            'exacts (±2) dans [0, ScrollableHeight], aucun NaN.',
 'PERF-14': '10 000 paragraphes posés (WordCount > 50 000, dernier paragraphe présent) ; 20 '
            'bascules Source ⇄ Aperçu : texte intact caractère pour caractère, aperçu toujours '
            'actif à la fin, durées journalisées bascule par bascule.',
 'VIE-01': '50 navigations de pages de 30 contrôles avec bascules de thème : 0 instance vivante '
           'par WeakReference après GC forcé, croissance mémoire ≤ 16 Mio.',
 'VIE-02': 'Pour les 5 contrôles à popup : retrait du parent popup ouvert → IsDropDownOpen '
           'retombé, événement de fermeture levé, contrôle déchargé (aucun popup orphelin) ; '
           'ré-ajout du même contrôle : réouverture et fermeture propres.',
 'VIE-03': 'Bascule de thème popup ouvert (ComboBox, ColorPicker) : sélection/couleur préservées, '
           'popup ouvert ou fermé proprement (jamais orphelin), fermeture toujours possible ; '
           'bascules de langue aperçu Markdown actif : aperçu toujours actif, texte et WordCount '
           'intacts, bascule Source/Aperçu post-langues sans perte.',
 'VIE-04': 'Fenêtre fermée brutalement pendant Toast persistant et 10 animations : aucune '
           'exception, fenêtre invisible après Close(), bascules de thème post-fermeture sans '
           'crash, 0 instance vivante après GC.',
 'VIE-05': '1000 invocations Button : 1000 Click et 1000 exécutions de Command ; 1000 bascules '
           'CheckBox et ToggleSwitch : 500 Checked + 500 Unchecked chacun, état final = état '
           'initial.',
 'VIE-06': '500 événements molette sur scrollers imbriqués : offsets finaux bornés dans [0, '
           'ScrollableHeight] sans NaN, liste jamais au-delà de ses bouts, relais au parent quand '
           'la liste est au bout, Delta=0 sans effet ; Delta énorme (−12 000 000) terminé avec la '
           'liste au bout bas ; Delta=int.MinValue sans exception (0 exception pendant la '
           'tempête).',
 'VIE-07': "2000 poses fractionnaires pendant réécriture d'arrondi du Binding : ValueChanged "
           'bornés (≤ 6000, aucune boucle), Slider et source synchronisés sur un entier à la fin, '
           "réécritures d'arrondi réellement exercées.",
 'VIE-08': "Retrait de l'onglet sélectionné focus dans son TextBox : sélection toujours valide, "
           "focus retiré de l'élément détaché (le champ retiré ne se croit plus focalisé), aucun "
           'crash ; vidage complet → SelectedIndex sans onglet cohérent ; ré-ajout des onglets et '
           'sélection fonctionnels.',
 'VIE-09': '500 bascules Expander : 250 Expanded + 250 Collapsed exacts, état final fermé (parité) '
           '; 1000 sélections SegmentedControl : 1000 SelectionChanged exacts, SelectedIndex final '
           'juste.',
 'VIE-10': '100 retraits/ré-ajouts des mêmes instances : Loaded ×101 / Unloaded ×100 exacts, '
           'texte/sélection/texte riche préservés ; après les cycles, un clic = exactement 1 Click '
           'et une bascule = exactement 1 événement (aucun abonnement doublé).',
 'VIE-11': '20 fenêtres secondaires ouvertes/fermées avec bascule de thème à chaque fois : '
           'fenêtres visibles après Show(), invisibles après Close(), 0 instance vivante après GC '
           "forcé (aucune fuite d'abonnement statique).",
 'SEC-00': 'Chaînes Data malformées (« =x », « k », « k==v », doublons, vides) : aucun crash, '
           'GetAllData jamais null, lectures cohérentes ; doublon « a=1;a=2 » relu « 2 » (dernière '
           'valeur gagnante).',
 'SEC-01': "Motifs (a+)+$ et (x+x+)+y contre entrées qui échouent de peu : le timeout Regex de 100 ms v57 coupe chaque évaluation (< 1 s, aucun gel), entrées d'attaque rejetées (IsValid=False) ; ancrage strict : « 123\\n » rejeté sous masque [0-9]+ (\\A…\\z).",
 'SEC-02': "CustomRegex catastrophiques sur les deux champs mot de passe : chaque pose de Password coupée par le timeout 100 ms v57 (< 1 s, aucun gel), entrées d'attaque rejetées avec IsRegexValid toujours vrai (le motif est valide, c'est l'évaluation qui expire).",
 'SEC-03': 'Motifs mal formés (« ( », « [a- », « {3} ») : IsValid=False (et IsRegexValid=False '
           'avec RegexError explicatif côté mot de passe), sans crash ; motif de 10 000 caractères '
           'fonctionnel, masque « .* » accepte tout ; 100 000 caractères validés rapidement (match '
           'et échec).',
 'SEC-04': '100 000 paires relues au complet (dernière paire exacte), clés avec espaces/accents/emoji et insensibilité à la casse du nom ; valeur contenant « = » relue intacte ; noms null/vide/espaces rejetés sans rien poser ; échappement v57 : espaces de bord préservés (« v »), anciennes chaînes sans échappement relues telles quelles (rétrocompatibilité) ; aucune injection : valeur « x;admin=oui » relue intacte sans clé admin, noms « = » et « a;b » sans clé fantôme.',
 'SEC-05': "Cible trouvée au fond d'un arbre de 100 niveaux, recherche sur tout l'arbre exacte, "
           'valeur sensible à la casse (PROFOND ne trouve rien) ; nom vide ou espaces → liste vide '
           '; racine null et élément null → ArgumentNullException ; recherche sur 101 niveaux '
           'rapide.',
 'SEC-06': '10 000 changements alternés = 10 000 événements DataChanged, Name du dernier événement '
           '= la clé changée ; reposer la même valeur ne lève rien ; changement de 2 clés = 1 seul '
           "événement avec Name=null ; RemoveDataValue retourne True et lève l'événement Name=clé, "
           'NewValue=null.',
 'SEC-07': 'SelectedFilePath posé à CON, NUL, un dossier, 1000 caractères, caractères interdits '
           '(<, >, |, guillemet, ?, *) : chemin relu tel quel à chaque pose, contrôle toujours '
           'visible, aucun fichier créé ; null ramené à chaîne vide ; chaque pose distincte lève '
           'SelectedFilePathChanged.',
 'SEC-08': "Fichier sélectionné supprimé de l'extérieur : chemin toujours affiché, contrôle "
           'vivant, aucun effacement silencieux ; dossier comme « fichier » relu tel quel ; aucun '
           'fichier créé sans confirmation ; Filter malformés (« ||| », « *.txt| ») validés à la '
           'pose ou ouverture du dialogue protégée (aucune exception non gérée au clic « Parcourir '
           '»).',
 'SEC-09': 'Sous tr-TR, ar-EG, de-DE, fr-FR : affichage NumericUpDown relu en 1234.5 (aller-retour '
           'exact), saisie locale relue en même valeur, bulle du Slider relue en 1234.5, '
           "Rating.Value inchangée par la culture ; culture d'origine restaurée après.",
 'SEC-10': 'Sous fr-FR, en-US, tr-TR, de-DE : « 31/12/2025 » (format exact) donne 2025-12-31, « '
           '12/31/2025 » et « 11:59 PM » donnent des valeurs cohérentes, aller-retours date et '
           'heure exacts ; culture restaurée après.',
 'SEC-11': 'Sur les 10 contrôles à propriétés texte : null, chaîne vide puis espaces posés partout '
           'sans crash, contrôles toujours visibles, valeurs relues cohérentes (Text jamais null '
           "après pose) ; sans masque IsValid reste True, un texte d'espaces ne matche pas [a-z]+, "
           'un champ vide reste valide.',
 'SEC-12': 'ItemsSource/Tags à null après des items : SelectedItem retombe à null, Segmenté '
           'cohérent (index/item), AddTagsFromText après Tags=null recrée la collection ou '
           "n'ajoute rien (pas d'état fantôme) ; pinceaux null et FontFamily=null : contrôles "
           'visibles et vivants, aucun crash.',
 'SEC-13': 'Charges XAML/HTML (balise Button avec Content, <script>, <img onerror>, entités) '
           'posées comme texte : texte littéral conservé dans TextBox, TagBox et aperçu Markdown, '
           "aucun élément Button créé dans l'arbre, aucune navigation.",
 'SEC-14': 'Liens https et mailto créés ; javascript:, data:, file: et relatifs (notes.md) ne créent aucun Hyperlink — texte brut visible, source préservée (liste blanche v57) ; URL de 10 000 caractères traitée sans crash.',
 'SEC-15': 'Collage de 1 Mo avec InputMask accepté et valide (« ! » final invalide), validation '
           'rapide ; caractères de contrôle (\\0, \\x1B) et surrogates isolés (\\uD800/\\uDC00) : '
           'TextBox, RichTextBox et TagBox survivent, chaîne exacte préservée dans le TextBox.',
 'SEC-16': 'MaxLength=−5 sans crash ; Password posé en code plus long que MaxLength : propriété et '
           'champ interne synchronisés (le mot de passe lu = le mot de passe affiché) ; '
           'PasswordChar nul (\\0) sans crash ; bascule révélation sans altérer le mot de passe ; '
           'force de « Visible123! » au moins Good.',
 'PERSO-01': '10 contrôles tout transparents (pinceaux + Néon) : toujours visibles et '
             'dimensionnés, fond Transparent hit-testable, TextBox focalisable, aucun crash.',
 'PERSO-02': 'Width/Height=0, Min>Max, CornerRadius=1000, bordures 100, FontSize 1 et 200, '
             'Padding/Margin négatifs, Opacity 0→1 : dimensions finales cohérentes et finies, '
             'retour à un état sain, aucun crash de layout.',
 'PERSO-03': 'Badge de 100 caractères aux 4 coins : layout intact à chaque position ; NeonRadius 0 '
             'et 1000, NeonColor transparent puis opaque : bouton vivant, aucun débordement fatal.',
 'PERSO-04': 'Style implicite extrême appliqué aux contrôles sans valeurs locales (fond rouge, '
             'FontSize 40) ; les valeurs locales battent le style (précédence WPF, ex. FontSize 12 '
             'local conservé) ; contrôles rendus sans crash de template.',
 'PERSO-05': 'Storyboards terminés sur leurs cibles : Slider Value → 100, Width/Opacity atteints, '
             'CornerRadius discret → 50 ; les 2 contrôles partageant le pinceau suivent '
             "l'animation de couleur ; interaction possible pendant l'animation.",
 'PERSO-06': 'Panneau complet en RightToLeft : chaque contrôle hérite du RTL et reste rendu, '
             'valeurs inchangées ; retour en LeftToRight propre, aucun crash.',
 'PERSO-07': 'Les 31 contrôles chargés dans une fenêtre 200×150 défilante puis 120×90 : dimensions '
             'cohérentes pour chacun, aucun crash de layout.',
 'PERSO-08': 'Traversée Tab sur 100 contrôles : focus initial sur le premier, les 100 contrôles '
             "visités dans l'ordre visuel, aucun piège ni saut de focus, boucle refermée "
             'proprement.',
 'PERSO-09': 'ComboBox, DatePicker, ColorPicker : popups ouverts puis fermés (Échap/confirmation), '
             "focus revenu dans le contrôle d'origine à chaque fois ; choix confirmé conservé, "
             'Échap du DatePicker sans changer la date.',
 'PERSO-10': 'Flèche droite Slider = exactement 1 pas (pas de double pas), gauche revient ; Rating '
             ': flèche → 3, End → 5, Home → 0 ; flèche bas déplace la sélection radio ; Segmenté '
             "droite/End/Home cohérents ; Espace déplie et Entrée replie l'Expander ; Entrée et "
             'Espace sur Button = 1 Click chacun.',
 'PERSO-11': 'RegisterTheme nom vide → ArgumentException ; thème invisible appliqué (ressources '
             'suivies) ; réenregistrer un nom remplace le thème ; ApplyTheme inexistant retourne '
             "False sans changer l'actif ; CloneTheme muté sans toucher l'original ; thèmes "
             'fournis non désinscriptibles ; désinscription du thème actif personnalisé réussie '
             "avec témoin vivant ; thème d'origine restauré.",
 'PERSO-12': 'FindByData exact sur 200 éléments (groupe=stress, pair=oui) et chronométré ; handler '
             'DataChanged réentrant : imbrication réelle (profondeur ≥ 2) mais bornée (pas de '
             'débordement de pile), compteur final exact (5), aucun événement quand la valeur ne '
             'change pas.',
 'VAL-24': 'Modèle TwoWay : 150/NaN/+∞ posés par le modèle relus bornés (100/0/100) ; SetCurrentValue(150) remonte 100 au modèle ; Maximum descendu sous Value re-coerce et propage ; ValueChanged en valeurs effectives (50→100) ; anneau identique (v57 W3).',
 'VAL-25': 'DisplayMemberPath « Genre.Nom » : « roc » trouve les 2 Rock (AutoComplete et SearchBox) ; getter qui lève : aucun crash, filtre « roc » fermé, filtre vide ouvert avec 3 suggestions ; retour au chemin sain : « jazz » → 1 (v57 C8/C18).',
 'VAL-26': "Items [a, a, b] : SelectedIndex 0→1 lève SelectionChanged exactement une fois et garde l'index 1 (pas de retombée sur le premier égal) ; repose du même index sans événement ; sélection de la 2e ligne dans la ListBox interne vise l'index 1 (v57 C19).",
 'VAL-27': "fr-FR : « 1\\u202F000 » → 1000, « 9,99 » → 9.99 ; en-US : « 1,000 » → 1000, « 9,99 » → 999 (virgule = milliers, conséquence C17 documentée), « 1,234.5 » → 1234.5 ; culture d'origine restaurée (v57).",
 'VAL-28': 'Minimum=+∞ → relu Maximum, Lower=Upper=Maximum ; Maximum=−∞ → relu Minimum (0) ; Minimum=−∞ gardé avec Lower/Upper finis inchangés ; NaN → défauts 0/100 ; pastilles rejointes et Lower=+∞ borné à Upper ; DesiredSize fini partout (v57 C6).',
 'VAL-29': 'DisplayDate lié sans Mode : le modèle déplace le mois, SetCurrentValue remonte le mois au modèle (TwoWay par défaut v57) ; SelectedDate aligne DisplayDate et le modèle suit ; saisie « 18/11/2026 14:30 » → minuit (C15).',
 'VAL-30': "UiLanguage fr/de/es/en : texte vide, bouton Copier et lettre du curseur vert suivent (« Aucune couleur »/« Keine Farbe »/« Sin color »/« No color », V en fr, G ailleurs) ; it-IT → anglais d'office ; fr-CA → français ; UiLanguage vide + Language fr-FR → français (v57).",
 'VAL-31': 'Trois Show même coin (durée 0) : Margin.Bottom 16, puis 16+hauteur+8 par toast précédent (strictement croissantes) ; fermer le premier fait redescendre le deuxième à 16 et le troisième suit (v57).',
 'VAL-32': "« ÉÉÉÉÉÉÉÉÉé1! » (12 scalaires, 4 types) → Strong ; « aA1! » + 4 cadenas emoji (8 scalaires) → Fair ; ASCII 12/4 types → Strong ; 8 lettres accentuées d'un seul type → Weak ; « Motdepasse1 » → Good (v57 C21/C22).",
 'VAL-33': 'Delta int.MinValue : aucun crash, offset dans [0, ScrollableHeight] ; Delta −12 000 000 : < 2 s et offset borné (itérations limitées à la distance restante) ; Delta +120 défile toujours vers le haut (v57 W1/W2).',
 'TXT-13': "Frappe « ! » puis pose externe identique (CRLF) : CanUndo reste vrai, Undo annule la frappe (W10 corrigé) ; pose différente : CanUndo faux (document remplacé, documenté) ; Document lié sans Mode : texte tapé remonte au modèle, Document du modèle s'affiche, 2e aller-retour OK (TwoWay v57).",
 'TXT-14': "Défaut true : F2 ouvre l'éditeur de bloc, Échap annule ; false : F2 sans effet, texte et aperçu intacts ; passage à false pendant une édition : éditeur abandonné sans rien appliquer ; retour à true : l'édition refonctionne (v57).",
 'SEC-17': 'Aller-retours échappés exacts : valeurs et clés avec ; = \\ retours, tabulations, espaces de bord, genre « Drame; comédie », clés « = » et « ; » ; forme sérialisée \\; \\= \\s présente ; injection « x;admin=oui » sans clé admin ; anciennes chaînes (k=a\\path, a=1;b=2, k==v…) relues telles quelles ; FindByData retrouve « Drame; comédie » (v57 C7/C16/C27).',
}

W_ITEMS = [{'id': 'W1', 'question': "Corrigé en v57 (garde int.MinValue + itérations bornées) : le Delta int.MinValue défile sans crash et l'offset reste dans [0, ScrollableHeight] ?", 'scenario': 'VAL-33', 'controle': 'WheelScrollHelper (molette ListBoxCustom/ScrollViewerCustom)', 'scenarios_lies': ['VIE-06']}, {'id': 'W2', 'question': "Corrigé en v57 : un Delta énorme (−12 000 000) s'arrête au bout de la liste en < 2 s (itérations bornées à la distance restante) au lieu de boucler ?", 'scenario': 'VAL-33', 'controle': 'WheelScrollHelper (molette ListBoxCustom/ScrollViewerCustom)', 'scenarios_lies': ['VIE-06']}, {'id': 'W3', 'question': 'Corrigé en v57 (décision section 5) : Value est coercée dans les bornes effectives (150→100, NaN→Minimum, bornes inversées→Minimum) et le Binding TwoWay reçoit la valeur effective ?', 'scenario': 'VAL-24', 'controle': 'ProgressBarCustom, CircularProgressBarCustom', 'scenarios_lies': ['VAL-05']}, {'id': 'W4', 'question': 'Avec Minimum > Maximum ou une borne NaN, le Clamp renonce-t-il à borner Value, et Increment=NaN + flèche haut téléporte-t-il Value à 0 ?', 'scenario': 'VAL-03', 'controle': 'NumericUpDownCustom'}, {'id': 'W5', 'question': 'À TotalPages=0, CurrentPage reste-t-elle non bornée (relue −5 ou 99999 telle quelle) au lieu de rester à 1 comme le promet la documentation ?', 'scenario': 'VAL-06', 'controle': 'PaginationCustom'}, {'id': 'W6', 'question': "Si l'énumérateur de ItemsSource lève en cours d'énumération, l'ancien cache d'items survit-il (un item absent de la source reste sélectionnable) ?", 'scenario': 'VAL-08', 'controle': 'ComboBoxCustom'}, {'id': 'W7', 'question': 'Le filtrage refait-il un GetProperty par réflexion pour chaque item à chaque frappe (sans cache), et le chemin imbriqué « Nom.Length » reste-t-il non résolu ?', 'scenario': 'VAL-10', 'controle': 'AutoCompleteBoxCustom, SearchBoxCustom', 'scenarios_lies': ['VAL-21']}, {'id': 'W8', 'question': 'AddTagsFromText sépare-t-il sur la virgule seulement (tags avec retours ligne/tabulations embarqués après un collage multiligne), RebuildTags reconstruit-il tout à chaque changement (rafales O(n²)), et TagSpacing=NaN produit-il un Thickness NaN ? Même piège Math.Max(0, NaN) : IconSpacing (Rating, VAL-04) et TextSpacing/LinePattern (Divider, VAL-20) donnent-ils des marges ou un DashArray NaN/infinis ?', 'scenario': 'VAL-13', 'controle': 'TagBoxCustom (+ RatingCustom, DividerCustom)', 'scenarios_lies': ['VAL-14', 'VAL-04', 'VAL-20']}, {'id': 'W9', 'question': "TryParseHex refuse-t-il #AARRGGBB (8 chiffres) et l'alpha est-il perdu au round-trip hex et aux curseurs RGB (FromRgb/ToHex sans alpha) ? Échap restaure-t-il couleur et IsEmpty d'ouverture sans ColorConfirmed (VAL-16) ?", 'scenario': 'VAL-15', 'controle': 'ColorPickerCustom', 'scenarios_lies': ['VAL-16']}, {'id': 'W10', 'question': "Corrigé en v57 (décision section 5) : une pose externe de Text identique (à retours ligne près) préserve l'historique Undo/Redo de la frappe réelle ?", 'scenario': 'TXT-13', 'controle': 'RichTextBoxCustom', 'scenarios_lies': ['TXT-07']}, {'id': 'W11', 'question': 'Corrigé en v57 : U+00A0 et U+202F comptent comme séparateurs de mots (« Bonjour ! Ça va ? » = 5 mots) ?', 'scenario': 'TXT-12', 'controle': 'RichTextBoxCustom'}, {'id': 'W12', 'question': "Corrigé en v57 : un Filter mal formé retombe sur un filtre valide au lieu de lever à l'ouverture du dialogue ?", 'scenario': 'SEC-08', 'controle': 'FilePickerCustom'}, {'id': 'W13', 'question': "Les cultures sont-elles incohérentes entre contrôles : NumericUpDown suit CurrentCulture pendant que la bulle du Slider et les formats Date/Time utilisent InvariantCulture (ex. « 1234,5 » d'un côté, « 1234.5 » de l'autre sous fr-FR) ?", 'scenario': 'SEC-09', 'controle': 'NumericUpDownCustom, SliderCustom, DatePickerCustom, TimePickerCustom', 'scenarios_lies': ['SEC-10']}, {'id': 'W14', 'question': 'MaxLength ne contraint-il que la frappe : un Password posé en code plus long que MaxLength désynchronise-t-il la propriété du champ interne (mot de passe lu par Binding différent du mot de passe affiché) ?', 'scenario': 'SEC-16', 'controle': 'PasswordBoxCustom, PasswordRevealCustom'}, {'id': 'W15', 'question': "UnregisterTheme du thème actif laisse-t-il Current et les ressources sur le thème retiré jusqu'au prochain ApplyTheme (les 4 thèmes fournis restant protégés et CloneTheme copiant profondément) ?", 'scenario': 'PERSO-11', 'controle': 'ThemeManager'}, {'id': 'W16', 'question': "Les asymétries d'API se confirment-elles : AutoCompleteBoxCustom sans événement DropDownClosed public, et ComboBoxCustom éditable sans propriété Text publique (filtre pilotable seulement via le TextBox interne, comme le fait PERF-02) ?", 'scenario': 'PERF-02', 'controle': 'AutoCompleteBoxCustom, ComboBoxCustom'}, {'id': 'W17', 'question': "Les limites de simulation tiennent-elles : édition de bloc par clic et Shift+molette non simulables sans souris/clavier réels (à valider à la main), popup orphelin vérifié seulement par IsDropDownOpen/événements/IsLoaded, SEC-14 n'activant que le lien javascript: (file:/data: documentés sans clic) ?", 'scenario': 'VIE-03', 'controle': 'RichTextBoxCustom, ScrollViewerCustom (limites de simulation)', 'scenarios_lies': ['VIE-06', 'SEC-14']}]

C_ITEMS = [{'id': 'C1',
  'severite': 'Gel',
  'resume': 'InputMask « (a+)+$ » sur 26 « a » + « b » gèle la validation plus de 3 s : la Regex '
            'est créée sans timeout et évaluée à chaque frappe sur le thread UI.'},
 {'id': 'C2',
  'severite': 'Gel',
  'resume': 'CustomRegex « (x+x+)+y » sur 38 « x » gèle la validation du mot de passe plus de 3 s, '
            'même cause que C1 (Regex sans timeout).'},
 {'id': 'C3',
  'severite': 'Résultat faux',
  'resume': 'Les liens Markdown acceptent tout schéma absolu (javascript:, data:, file:) et '
            'OuvrirLien les lance via Process.Start sans liste blanche.'},
 {'id': 'C4',
  'severite': 'Crash',
  'resume': 'DateFormat="x" lève FormatException au premier affichage/commit du DatePicker '
            '(TryParseDate et SyncText sans garde).'},
 {'id': 'C5',
  'severite': 'Crash',
  'resume': 'Format="x" lève FormatException dans SyncTextFromValue du NumericUpDown, sans repli.'},
 {'id': 'C6',
  'severite': 'Résultat faux',
  'resume': "RangeSlider avec Minimum=+∞ casse l'invariant Lower ≤ Upper (Lower=∞, Upper=100) car "
            'CoerceMaximum ignore les Minimum non finis.'},
 {'id': 'C7',
  'severite': 'Résultat faux',
  'resume': 'DataHelper corrompt en silence toute valeur contenant « ; » (relue tronquée + clé '
            "parasite), faute d'échappement dans le format k=v;k=v."},
 {'id': 'C8',
  'severite': 'Crash',
  'resume': 'AutoCompleteBox crashe à chaque frappe (TargetInvocationException) quand le getter de '
            'DisplayMemberPath lève, là où ComboBox retourne une chaîne vide via try/catch.'},
 {'id': 'C9',
  'severite': 'Résultat faux',
  'resume': 'La validation regex est contournée par un saut de ligne final (« 123 » suivi de \\n '
            'passe le masque [0-9]+) car le $ de .NET matche avant le saut de ligne final.'},
 {'id': 'C10',
  'severite': 'Résultat faux',
  'resume': 'TimePicker accepte des heures hors journée (« −01:00 », « 1.14:30 ») via le secours '
            'TimeSpan.TryParse : SelectedTime sort de [0, 24 h).'},
 {'id': 'C11b',
  'severite': 'Crash',
  'resume': 'Formater TimeSpan.MaxValue plante le TimePicker (ArgumentOutOfRangeException : '
            "DateTime.Today.Add déborde, catch limité à FormatException) ; 25 h s'affiche « 01:00 "
            '» en silence.'},
 {'id': 'C12',
  'severite': 'Résultat faux',
  'resume': 'Avec UiLanguage hors des 4 langues embarquées (ex. it-IT), le correcteur retombe sur '
            'la Language héritée (fr-FR) au lieu de suivre UiLanguage.'},
 {'id': 'C13',
  'severite': 'Lent',
  'resume': 'Le scanner inline Markdown est quadratique sur les crochets ouverts (200 000 « [ » ≈ '
            "1 s, ~25 s estimées à 1 M) car chaque « [ » relance IndexOf(']') jusqu'à la fin."},
 {'id': 'C14',
  'severite': 'Résultat faux',
  'resume': '« 14h30 » et « 14 h 30 », pourtant cités en exemple dans le code, sont refusés par le '
            "parse d'heure du TimePicker."},
 {'id': 'C15',
  'severite': 'Résultat faux',
  'resume': '« 18/11/2026 14:30 » est accepté par le DatePicker et SelectedDate porte 14:30 au '
            'lieu de minuit.'},
 {'id': 'C16',
  'severite': 'Résultat faux',
  'resume': 'DataHelper corrompt en silence toute clé contenant « = » (SetDataValue « a=b » relu '
            'null), même famille que C7.'},
 {'id': 'C17',
  'severite': 'Résultat faux',
  'resume': 'Le commit NumericUpDown refuse les séparateurs de milliers (« 1,000 » en-US, « 1 000 '
            "» fr-FR) car le parse n'autorise pas AllowThousands."},
 {'id': 'C18',
  'severite': 'Résultat faux',
  'resume': 'AutoCompleteBox ne résout pas les DisplayMemberPath pointés (« Genre.Nom » donne une '
            'chaîne vide) alors que ComboBox les résout.'},
 {'id': 'C19',
  'severite': 'Résultat faux',
  'resume': "ComboBox ne lève pas SelectionChanged quand l'index change entre deux items Equals "
            '(0→1 sur a/a/b) car la comparaison porte sur les items, pas les index.'},
 {'id': 'C20',
  'severite': 'Résultat faux',
  'resume': 'SilentUpdate disposé sur un autre thread que son créateur termine le scope du mauvais '
            'thread et laisse le créateur silencieux pour toujours (un await entre Begin et '
            'Dispose suffit).'},
 {'id': 'C21',
  'severite': 'Résultat faux',
  'resume': 'La force du mot de passe compte les lettres accentuées (É, é) comme des caractères '
            'spéciaux : les regex [a-z]/[A-Z] sont ASCII seulement, les mots de passe français '
            'sont sous-estimés.'},
 {'id': 'C22',
  'severite': 'Résultat faux',
  'resume': 'La force du mot de passe compte chaque emoji double (longueur en unités UTF-16) : '
            'aA1! suivi de 4 cadenas (8 caractères visibles) est jugé Strong au lieu de Fair.'},
 {'id': 'C23',
  'severite': 'Résultat faux',
  'resume': "ApplySnap(NaN) donne NaN et TickFrequency=+∞ donne NaN au niveau de l'extraction "
            'console ; reste à confirmer côté WPF si RangeBase borne déjà ces cas (scénario '
            'VAL-01).'},
 {'id': 'C24',
  'severite': 'Résultat faux',
  'resume': 'Le segmenter Markdown classe « -1. x », « +1. x », «  1. x » et « 1 . x » comme '
            'listes numérotées car int.TryParse accepte signe et espaces.'},
 {'id': 'C25',
  'severite': 'Résultat faux',
  'resume': 'Le segmenter Markdown inclut le retour de ligne final dans Longueur (bloc code non '
            "fermé : 9 au lieu de 8), décalant la correspondance bloc↔source d'un caractère."},
 {'id': 'C26',
  'severite': 'Résultat faux',
  'resume': 'Pagination déborde en int sur cur*2 (page 1 500 000 000 / 2 000 000 000, '
            'MaxVisiblePages=2) et produit une fenêtre fausse.'},
 {'id': 'C27',
  'severite': 'Résultat faux',
  'resume': 'DataHelper rogne les espaces de début/fin des valeurs à la relecture (une valeur « v '
            "» entourée d'espaces revient « v ») : l'aller-retour n'est pas fidèle pour les "
            'valeurs à espaces significatifs.'}]

RETESTS_C = {'C1': 'SEC-01, VAL-21',
 'C2': 'SEC-02, VAL-22',
 'C3': 'TXT-11, SEC-14',
 'C13': 'TXT-02',
 'C23': 'VAL-01'}


# ---------------------------------------------------------------------------
# Construction du rapport
# ---------------------------------------------------------------------------

def _gabarit_probleme(doc, numero):
    doc.add_heading(f"Problème {numero} — (titre court)", level=3)
    tableau(doc, ["Élément", "Détail"], [
        ["Sévérité", "☐ Crash   ☐ Gel   ☐ Résultat faux   ☐ Visuel   ☐ Lent   ☐ Autre"],
        ["Où (ID du scénario)", ""],
        ["Étapes de reproduction", "1.\n2.\n3."],
        ["Résultat attendu", ""],
        ["Résultat obtenu", ""],
        ["Capture d'écran", "(coller l'image ici)"],
    ], largeurs_cm=[5.5, 12.9])



# --- v58 : attendus des nouveaux scénarios + attendus W/TXT-14
# alignés sur les correctifs vague 1 (le registre est parsé des
# sources : 119 scénarios attendus). ---
ATTENDUS.update({
    "VAL-34": "Liste 25 items : 1 cran = +3 items, page immobile ; 9 crans = fin sans relais ; cran suivant = la page défile (relais), relais haut symétrique ; liste au contenu : relais immédiat ; ScrollViewer imbriqué et RichTextBox au bout : un seul relais ; Numeric molette off = page défile, on = valeur seule ; dropdown ComboBox : 1 cran = 3 items ; deltas 60/1 = 1 cran minimum, 0 = rien, int.MinValue borné sans crash.",
    "VAL-35": "BottomRight/BottomLeft : pastille au vrai bas de l'hôte multi-rangées (RichTextBox, TextBox, Rating) ; TopRight inchangé ; bascule de position à chaud suivie immédiatement.",
    "TXT-15": "Surligneur : pastille applique le fond à la plage, 2e pastille recolore la même plage sans resélection, fermeture réduit la sélection ; couleur de texte itérée sur la même plage ; Échap palette restaure la couleur d'ouverture.",
    "TXT-16": "Bascule cachée avant tout aperçu Markdown, visible à 400 px en mode Markdown et conservée en Source ; recherche ouverte depuis le bouton à 400 px, frappe = 1re occurrence, Entrée = suivante, occurrence hors écran amenée à l'écran, recherche en aperçu dans le texte rendu.",
    "TXT-17": "Clic souris réel sur un bloc : true ouvre l'éditeur du bloc cliqué, false sans effet ; passage à false pendant l'édition souris confirme le texte tapé.",
    "TXT-18": "Rafale de 300 insertions + 100 effacements sur ~100 000 caractères : WordCount/CharacterCount égaux au comptage complet, rafale < 15 s.",
    "VAL-36": "Repos 30 s : taille stable, < 30 LayoutUpdated (aucune oscillation) ; collage Excel 3×3 réel : 9 tags, doublon resté dans le champ ; collage 1000 tags < 5 s.",
    "VIE-12": "3 toasts empilés sans recouvrement (écart compact) ; hôte déplacé/redimensionné : positions suivent puis stables au repos ; fermeture du milieu : pile redescendue sans trou.",
    "VAL-37": "InvertOnOff=True en XAML : libellé à gauche et pastille ON à gauche dès le premier affichage ; bascules à chaud suivies ; aucun Checked/Unchecked levé par InvertOnOff, IsChecked inchangé.",
    "VAL-38": "Pastilles initiales exactes ; INPC à chaud suivi ; recyclage : pastille suit l'item après défilement et retour ; chemin imbriqué résolu ; getter piégé = pastille cachée sans crash ; chemin vide = aucune pastille ; ItemsSource remplacé suivi.",
    "VAL-39": "200 caractères : DP et champs à 200, largeur inchangée, 4 segments égaux ; W14 : MaxLength=4 + Password 8 en code synchronisés, bascule œil sans perte.",
    "PERSO-13": "IconColor rouge sur la partie remplie seulement ; FilledBrush prime sur IconColor ; retraits = retour IconColor puis or ; trigger IsMouseOver de ligne lié à ItemHoverBackground présent (survol réel à confirmer visuellement si non forcé).",
    "VAL-40": "CornerRadius relu tel quel (0/6/1000/asymétrique), null = fins conservés, le général prime (bordures au rayon posé) ; TabPosition ×4 sans crash ; ScrollViewer : Clip arrondi (coin détouré, centre plein), asymétrique respecté, cadre BorderThickness=2 dessiné, défaut sans cadre.",
    "VAL-41": "Cadre du calendrier : Clip présent, coins rognés au CornerRadius (FillContains), clip recalculé au changement de rayon et après réouverture ; aucun coin carré à l'œil.",
    "VAL-42": "Text non éditable : pose = sélection par texte, absent = resync, vide = efface, null = vide ; doublon : surlignage sur la 2e occurrence ; binding TwoWay dans les deux sens ; éditable : frappe libre, Entrée confirme, Échap resync ; AutoComplete Opened/Closed comptés sur frappe, choix, Échap, pose directe (3/3).",
    # Alignements v58 des scénarios W existants :
    "VIE-02": "Pour les 6 contrôles à popup (dont SearchBox) : retrait du parent popup ouvert → IsDropDownOpen retombé, événement de fermeture levé (DropDownClosed AutoComplete v58), contrôle déchargé, aucun popup orphelin ni crash PointToScreen ; ré-ajout : réouverture/fermeture propres.",
    "VAL-03": "Bornes inversées corrigées (W4 v58) : Maximum remonte à Minimum (100/0 → 100), Value bornée ; Minimum NaN relu 0, Maximum NaN relu 100 ; Increment NaN/+∞ relu 1 et flèche = +1 ; Increment 0 immobile, négatif inversé ; saisies et Format comme avant (repli nombre brut).",
    "VAL-04": "Arrondis exacts aux frontières, un seul ValueChanged par vrai changement ; Maximum 0/négatif coercé à 1 ; Maximum=1000 < 5 s ; IconSize/IconSpacing non finis coercés (24/4 relus, négatifs bornés 1/0, W8 v58), aucune géométrie NaN.",
    "VAL-06": "CurrentPage toujours dans [1, TotalPages] et 1 quand TotalPages=0 (W5 corrigé v58 : la coercition persiste au retour TotalPages=10, CurrentPage relu 1) ; PageChanged cohérent, boutons numérotés exacts, rebuild 1000 boutons < 3 s, fenêtre C26 sans débordement.",
    "VAL-08": "ItemsSource null/vide → sélection effacée ; demandes en attente appliquées ; 50 000 items < 5 s ; remplacement dropdown ouvert suivi ; énumérateur qui lève (W6 corrigé v58) : aucune exception propagée, cache vidé, sélection effacée, liste interne à 0 ; ItemsSource chaîne = chars.",
    "VAL-10": "50 changements sur 20 000 objets < 10 s (cache PropertyInfo W7 v58, sémantique inchangée) ; chemin imbriqué « Nom.Length » résolu ; getter qui lève = texte vide, seule la suggestion saine passe, sans crash ; choix clavier, MaxSuggestions, remplacements comme avant.",
    "VAL-13": "TryAddTag rogne/refuse/doublon/MaxTags comme avant ; séparateurs Excel (W8 v58) : virgule, point-virgule, tabulation, retours découpent (comptes exacts, grille 3×3 = 9) ; TagSpacing NaN/négatif relu 0 ; Tags.Add direct = contournement documenté ; événements exacts.",
    "VAL-14": "1000 tags posés/rendus < 5 s ; retraits et TryAddTag en rafale exacts < 8 s ; lot AddTagsFromText de 1000 : retour 1000, 1000 TagsChanged (un par un), < 3 s (un seul RebuildTags, W8 v58).",
    "VAL-15": "TryParseHex : formes valides dont #AARRGGBB et #ARGB (W9 v58), invalides refusées sans crash ; round-trip ToHex exact (alpha < 255 → 9 caractères) ; champ hex MaxLength 9, « #80FF0000 » confirmé alpha 128 ; alpha 0/128 conservé au round-trip et aux curseurs ; 500 préréglages < 3 s.",
    "VAL-16": "20 cycles Échap/confirmer comme avant (20/20, 10 confirmés) ; IsEmpty/AllowEmpty comme avant ; alpha restauré à l'Échap (#80102030 relu après changement, 0 confirmé).",
    "VAL-20": "Aucune DesiredSize NaN ; Divider : « 1e999 » ignoré sans DashArray infini (W8 v58), Thickness/TextSpacing non finis assainis (marge automatique), motifs et textes géants < 5 s ; Card comme avant.",
    "VAL-21": "TextBox : null relu vide, 100 000 caractères < 5 s, masques et ReDoS comme avant (timeout 100 ms) ; SearchBox : 100 frappes < 10 s, Entrée = Search, choix clavier ; source piégée (W6 v58) : aucune suggestion, dropdown fermé, sans crash.",
    "SEC-16": "W14 précédent WPF (v58) : MaxLength=-5 relu 0 ; Password code de 20 avec MaxLength 8 : propriété ET champ interne à 20 (affichage complet synchronisé) ; baisse MaxLength à 4 resynchronisée ; PasswordReveal même traitement (8/8, œil sans perte) ; PasswordChar nul sans crash.",
    "PERSO-11": "Nom vide → ArgumentException ; thème invisible suivi ; doublon remplacé ; ApplyTheme inexistant = False ; clone profond ; thèmes fournis protégés ; W15 (v58) : DefaultTheme = Light, retrait de l'actif → Light immédiat + ThemeChanged + ressources Light, deux noms même thème sans événement, ré-enregistrement du nom actif appliqué tout de suite.",
    "TXT-14": "Défaut true : F2 ouvre, Échap annule ; false : F2 sans effet ; passage à false pendant une édition : éditeur fermé et texte CONFIRMÉ appliqué (sémantique librairie v58, arbitrage à valider par Samuel) ; retour à true fonctionnel.",
})

# Questions W tranchées en v58 : reformulées en confirmations du
# comportement corrigé (le verdict du run les confirme ou les rouvre).
for _w in W_ITEMS:
    if _w["id"] == "W4":
        _w["question"] = "W4 corrigé v58 : bornes inversées → Maximum remonte à Minimum, borne NaN → 0/100, Increment non fini → 1 (flèche = +1, pas de téléportation) ?"
    if _w["id"] == "W5":
        _w["question"] = "W5 corrigé v58 : à TotalPages=0, CurrentPage relu 1 (et 1 au retour à TotalPages=10) ?"
    if _w["id"] == "W6":
        _w["question"] = "W6 corrigé v58 : énumérateur qui lève → source vide, sélection effacée, aucune exception propagée (ComboBox, AutoComplete, SearchBox) ?"
    if _w["id"] == "W7":
        _w["question"] = "W7 corrigé v58 : chemins imbriqués résolus avec cache PropertyInfo, sémantique C8 préservée (getter piégé = texte vide), frappe 20 000 items toujours < 10 s ?"
    if _w["id"] == "W8":
        _w["question"] = "W8 corrigé v58 : collages Excel découpés (virgule/point-virgule/tabulation/retours), TagSpacing NaN relu 0, rebuild unique par lot ; Rating IconSpacing NaN relu 4 ; Divider « 1e999 » sans DashArray infini ?"
        _w["scenarios_lies"] = ["VAL-04", "VAL-14", "VAL-20", "VAL-36"]
    if _w["id"] == "W9":
        _w["question"] = "W9 corrigé v58 : #AARRGGBB et #ARGB acceptés, ToHex émet l'alpha, curseurs et Échap préservent/restaurent l'alpha, champ hex 9 caractères ?"
        _w["scenarios_lies"] = ["VAL-16"]
    if _w["id"] == "W14":
        _w["question"] = "W14 aligné WPF v58 : Password code plus long que MaxLength conservé ET affiché en entier (propriété = champ interne), MaxLength négatif relu 0, baisse de MaxLength resynchronisée (PasswordBox et PasswordReveal) ?"
        _w["scenarios_lies"] = ["VAL-39"]
    if _w["id"] == "W15":
        _w["question"] = "W15 corrigé v58 : retrait du thème actif → retour immédiat à Light (DefaultTheme) + ThemeChanged, ré-enregistrement du nom actif appliqué tout de suite, même thème sous deux noms sans événement ?"
    if _w["id"] == "W16":
        _w["question"] = "W16 corrigé v58 : AutoComplete DropDownOpened/DropDownClosed publics sur tous les chemins, ComboBox.Text public bindable TwoWay (sémantique éditable/non éditable) ?"
        _w["scenario"] = "VAL-42"
        _w["scenarios_lies"] = ["VIE-02", "PERF-02"]

def construire(scenarios, chemin_sortie):
    doc = nouveau_document()
    aujourdhui = datetime.date.today().isoformat()
    titre(doc, "Rapport de test — StressTest",
          f"CustomObjectWPF {VERSION_LIBRAIRIE} — harnais de stress "
          f"({len(scenarios)} scénarios) — généré le {aujourdhui}")
    tableau(doc, ["Champ", "À remplir"], [
        ["Version de la librairie testée", VERSION_LIBRAIRIE],
        ["Date du test", ""],
        ["Testeur", ""],
        ["Windows (version)", ""],
        ["Visual Studio (version)", ""],
        ["Nom du fichier journal joint (.txt)", ""],
    ], largeurs_cm=[5.5, 12.9])

    doc.add_heading("Comment remplir ce rapport", level=1)
    puce(doc, "Ouvre la solution principale CustomObject.slnx (ou "
              "StressTest/StressTest.slnx), définis StressTest comme projet de "
              "démarrage, puis F5.", "Lancement : ")
    puce(doc, "« Tout lancer » exécute les scénarios du filtre courant. La case "
              "« Inclure les dangereux » débloque les scénarios à gel calibré (marqués ⚠ "
              "dans ce rapport) — une confirmation est demandée avant leur exécution.",
         "Exécution : ")
    puce(doc, "le harnais écrit son journal en continu dans un fichier (dossier "
              "journaux/ à côté de l'exécutable ; le chemin est affiché dans la fenêtre, "
              "bouton « Ouvrir le dossier du journal »). Joins ce fichier .txt à ce "
              "rapport rempli et inscris son nom dans l'en-tête ci-dessus. Même si le "
              "harnais plante en plein test, le fichier contient tout jusqu'au scénario "
              "fautif (ligne « ▶ … : en cours… » sans verdict après).",
         "Journal : ")
    puce(doc, "reprends le statut affiché par le harnais pour chaque scénario : OK, "
              "Crash, Gel, Lent ou Anomalie. Note la mesure affichée (temps, mémoire) "
              "quand le harnais en donne une.", "Verdict : ")
    puce(doc, "les scénarios dangereux sont calibrés (gels de quelques secondes au plus). "
              "Aucun scénario n'ouvre de dialogue bloquant, ne crée de fichier hors des "
              "dossiers temporaires, ni n'active de lien dangereux.", "Sécurité : ")
    puce(doc, "surlignage : jaune = scénario nouveau v58 ; orange = à revoir "
              "(VIE-02, confirmations W1–W17 et retests C1–C27, jamais validés sous "
              "Windows) ; bleu = scénario existant qui exerce un mécanisme modifié "
              "en v58 (potentiellement affecté).",
         "Surlignage : ")
    paragraphe(doc, REGLE_PERMANENTE, italique=True, taille=9.5)

    groupes = []
    for s in scenarios:
        if s["groupe"] not in groupes:
            groupes.append(s["groupe"])
    for groupe in groupes:
        doc.add_heading(groupe, level=1)
        lignes = []
        for s in [x for x in scenarios if x["groupe"] == groupe]:
            nom = s["titre"]
            if s.get("controle"):
                nom += f" — {s['controle']}"
            if s.get("dangereux"):
                nom += "  ⚠"
            lignes.append([s["id"], nom, s["attendu"],
                           "☐ OK\n☐ Crash\n☐ Gel\n☐ Lent\n☐ Anomalie", "", ""])
        tableau(doc, ["ID", "Scénario", "Attendu", "Verdict",
                      "Mesure (temps/mémoire)", "Notes"],
                lignes, largeurs_cm=[1.6, 4.6, 5.4, 2.2, 2.4, 2.2], taille=9)

    doc.add_heading("Confirmations W1–W17 (à trancher sous Windows)", level=1)
    paragraphe(doc, "Ces points viennent de la lecture du code et des tests console ; "
                    "seul un run Windows les tranche. « Confirmé » = le défaut suspecté "
                    "est reproduit ; « Non reproduit » = le comportement sain tient. "
                    "Pour chaque item, lance le scénario indiqué et réponds à la question. "
                    "État v57 : W1, W2, W3, W10, W11 et W12 sont corrigés (questions "
                    "reformulées en vérification du comportement sain) ; W4–W9 et "
                    "W13–W17 restent ouverts en attente de ce run (lot 4).")
    lignes = []
    for w in W_ITEMS:
        scen = w["scenario"]
        if w.get("scenarios_lies"):
            scen += " (+" + ", ".join(w["scenarios_lies"]) + ")"
        lignes.append([w["id"], w["controle"], w["question"], scen,
                       "☐ Confirmé\n☐ Non reproduit", ""])
    tableau(doc, ["ID", "Contrôle", "Question à trancher", "Scénario", "Verdict", "Notes"],
            lignes, largeurs_cm=[1.1, 3, 7.3, 1.7, 2.5, 2.8], taille=9)

    doc.add_heading(
        f"Constats déjà prouvés par les tests console "
        f"({C_ITEMS[0]['id']}–{C_ITEMS[-1]['id']})", level=1)
    paragraphe(doc, "Ces constats (C1–C27, prouvés en v56 par les tests console) sont "
                    "corrigés en v57 : la suite console passe à 133 OK, 0 échec. "
                    "À retester dans le harnais si tu veux voir le comportement sain "
                    "en vrai (voir RAPPORT-STRESS.md, note d'état v57).", italique=True)
    lignes = [[c["id"], c["severite"], c["resume"],
               RETESTS_C.get(c["id"], "— (tests console)"), "☐ Vu\n☐ Non testé", ""]
              for c in C_ITEMS]
    tableau(doc, ["ID", "Sévérité", "Constat", "Retest dans le harnais", "Retest", "Notes"],
            lignes, largeurs_cm=[1.1, 2.4, 7.6, 2.6, 2.2, 2.5], taille=9)

    doc.add_heading("Problèmes détaillés", level=1)
    paragraphe(doc, "Un bloc par problème nouveau ou confirmé (copie le gabarit au besoin). "
                    "Référence l'ID du scénario et la ligne du journal.")
    for n in range(1, 4):
        _gabarit_probleme(doc, n)

    doc.add_heading("Récapitulatif", level=1)
    lignes = [[g, str(len([s for s in scenarios if s["groupe"] == g])),
               "", "", "", "", ""] for g in groupes]
    lignes.append(["TOTAL", str(len(scenarios)), "", "", "", "", ""])
    tableau(doc, ["Groupe", "Scénarios", "OK", "Crash", "Gel", "Lent", "Anomalie"],
            lignes, largeurs_cm=[6.4, 2.4, 1.8, 1.8, 1.8, 1.8, 2.4])
    paragraphe(doc, "Confirmations W1–W17 : ____ confirmés / ____ non reproduits")
    paragraphe(doc, "Top problèmes (les plus graves d'abord) :", gras=True)
    paragraphe(doc, "1.\n2.\n3.")
    paragraphe(doc, "Verdict global : ☐ Tout est OK   ☐ Problèmes mineurs   "
                    "☐ Problèmes bloquants")

    pied_de_page(doc, f"Rapport de test — StressTest — CustomObjectWPF {VERSION_LIBRAIRIE}")
    doc.save(chemin_sortie)


def main():
    dossier = Path(__file__).resolve().parent
    try:
        scenarios = extraire_scenarios(dossier)
    except ErreurParse as e:
        print(f"Erreur d'extraction du registre : {e}", file=sys.stderr)
        return 1
    ids = {s["id"] for s in scenarios}
    sans_attendu = []
    for s in scenarios:
        if s["id"] in ATTENDUS:
            s["attendu"] = ATTENDUS[s["id"]]
        else:
            s["attendu"] = s.get("description", "")
            sans_attendu.append(s["id"])
    orphelins = sorted(set(ATTENDUS) - ids)
    if sans_attendu:
        print("Avertissement : scénarios sans attendu curé (Description du code "
              f"utilisée) : {', '.join(sans_attendu)}", file=sys.stderr)
    if orphelins:
        print("Avertissement : attendus sans scénario correspondant : "
              f"{', '.join(orphelins)}", file=sys.stderr)
    sortie = dossier / "Rapport-de-test-StressTest.docx"
    construire(scenarios, sortie)
    dangereux = sum(1 for s in scenarios if s.get("dangereux"))
    print(f"{sortie.name} généré : {len(scenarios)} scénarios "
          f"({dangereux} dangereux), {len(W_ITEMS)} confirmations W, "
          f"{len(C_ITEMS)} constats C.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
