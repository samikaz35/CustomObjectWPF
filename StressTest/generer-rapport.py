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
    python generer-rapport.py        (requiert python-docx : pip install python-docx==1.1.0)

À mettre à jour à chaque version, avant de régénérer :
  - (VERSION_LIBRAIRIE est lue depuis CustomObjectWPF/Model/Version.cs,
    source unique : rien à mettre à jour ici pour la version) ;
  - ATTENDUS (nouveaux scénarios), W_ITEMS et C_ITEMS (repris de
    RAPPORT-STRESS.md) : chaque ajout à la librairie (propriété,
    événement, effet, comportement) est ajouté dans la même version à
    MesFilms (usage normal) et au StressTest (scénario à bout), et ce
    rapport est mis à jour en conséquence. Le rapport n'est jamais
    édité à la main : on régénère.
"""

from __future__ import annotations

import datetime
import re
import sys
from pathlib import Path

def _version_librairie():
    """Version courante lue depuis Version.cs (source unique).

    Avant (audit 2027-01-01, PKG-12) : constante figée à « v59 »
    alors que la librairie était en 0.2.10 — la preuve de passe
    visuelle était rattachée à une mauvaise version. Échec bruyant
    si Version.cs est introuvable ou illisible, jamais de repli sur
    une version périmée."""
    chemin = (Path(__file__).resolve().parent.parent
              / "CustomObjectWPF" / "Model" / "Version.cs")
    m = re.search(r"VERSION\s*:\s*(\d+\.\d+\.\d+)",
                  chemin.read_text(encoding="utf-8-sig"))
    if not m:
        raise SystemExit(f"Version introuvable dans {chemin}")
    return "v" + m.group(1)


VERSION_LIBRAIRIE = _version_librairie()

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
    # Métadonnées neutres (audit 2027-01-01, PKG-13) : identité
    # publique du projet seulement, jamais un nom complet. Sans ça,
    # le gabarit python-docx laisse son propre auteur, et un passage
    # ultérieur dans Word inscrirait le nom du compte Office dans
    # lastModifiedBy des copies éditées à la main.
    doc.core_properties.author = "samikaz35"
    doc.core_properties.last_modified_by = "samikaz35"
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


# Mots-clés des mécanismes touchés en v59 (bleu = potentiellement
# affecté) : transfert XAML, popups partagés, DataHelper JSON, collage,
# Markdown, mots de passe, sélection, molette, badges, thèmes,
# ItemsSource, designer, accessibilité UIA.
MOTS_AFFECTES_V59 = (
    "template", "xaml", "popup", "json", "collage", "markdown",
    "mot de passe", "password", "sélection", "molette", "badge",
    "thème", "itemsource", "designer", "accessibilité", "uia",
)

# Jaune = nouveau jamais validé sous Windows. Accumulation (Samuel,
# 2026-12-02) : aucun rapport rempli depuis la v57, donc les nouveaux
# v58 restent jaunes et s'ajoutent aux nouveaux v59 (Ids présents dans
# Models/Scenarios/*.cs v59, absents de l'arbre v58).
IDS_NOUVEAUX_V58 = {
    "VAL-34", "VAL-35", "VAL-36", "VAL-37", "VAL-38", "VAL-39", "VAL-40",
    "VAL-41", "VAL-42", "VAL-43", "TXT-15", "TXT-16", "TXT-17", "TXT-18",
    "VIE-12", "PERSO-13", "VAL-44", "VIE-13",
}
IDS_NOUVEAUX_V59 = IDS_NOUVEAUX_V58 | {
    "MAX-01", "MAX-02", "MAX-03", "MAX-04", "MAX-05", "MAX-06", "MAX-07", "MAX-08", "MAX-09", "MAX-10",
    "DAT-01", "DAT-02", "DAT-03", "DAT-04", "DAT-05", "DSG-01",
    "L2A-01", "L2A-02", "L2A-03", "L2A-04", "L2A-05", "L4B-01",
    "L4B-02", "L4B-03", "L4B-04", "L4B-05", "L4B-06", "L4C-01",
    "L4C-02", "L4C-03", "L4C-04", "L4D-01", "L4D-02", "L4D-03",
    "L5F-01", "L5F-02", "L5F-03", "L5F-04", "L5F-05", "MD-01",
    "MD-02", "MD-03", "MD-04", "MD-05", "SEC-18", "SEC-19",
    "SEC-20", "SEC-21", "SEC-22", "SEC-23", "SEC-24", "SEC-25",
    "SEC-26", "SEC-27", "SEC-28", "SEC-29", "SEC-30", "SEC-31", "SEC-34",
    "SEC-32", "SEC-33", "TPL-01", "TPL-02", "TPL-03", "TPL-04",
    "TPL-05", "TPL-06", "TPL-07", "TPL-08", "TPL-09", "TPL-10",
    "TPL-11", "TPL-12", "TPL-13", "TPL-14", "TPL-15", "TPL-16",
    "TPL-17", "TXT-19", "TXT-20", "UIA-01", "UIA-02", "UIA-03",
    "UIA-04", "UIA-05", "UIA-06", "UIA-07", "UIA-08", "UIA-09",
    "UIA-10", "UIA-11", "UIA-12", "UIA-13", "UIA-14"
    "TXT-21",
    "TXT-22",
    "THM-01", "THM-02",
    "HORM-01", "HORM-02", "HORM-03", "HORM-04", "HORM-05", "HORM-06",
    "HORM-07", "HORM-08", "HORM-09", "HORM-10", "HORM-11", "HORM-12",
    "HORM-13", "HORM-14", "HORM-15", "HORM-16", "HORM-17", "HORM-18",
    "HORM-19", "VAL-62", "SEC-38", "SEC-39", "VIE-17", "VAL-63", "VAL-64",
    "VAL-65", "UIA-19", "SEC-40",
}

# Orange = à revoir en premier : confirmations W, retests C, VIE-02,
# et les demandes de Samuel du 2026-12-04 (TXT-19 surligneur couleur
# courante, TXT-20 bouton unique/bascules). Orange prime sur jaune.
IDS_ORANGE_V59 = {"VIE-02", "TXT-19", "TXT-20", "TXT-21", "TXT-22", "THM-01", "HORM-17",
                  "VAL-08", "L4B-01", "L4B-02", "L4B-06", "TXT-05", "MAX-03", "MAX-04",
                  "MAX-07", "SEC-25", "TPL-10", "HORM-09", "HORM-19", "VIE-16", "VAL-62",
                  "UIA-09", "UIA-10", "UIA-11", "UIA-12", "UIA-13", "UIA-14", "SEC-34",
                  "VAL-45", "VAL-46", "VAL-47", "VIE-14", "VIE-15", "TXT-23", "TXT-24",
                  "TXT-25", "TXT-26", "TXT-27", "PERSO-14", "PERSO-15", "PERSO-16"}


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
        # Surlignage (demande de Samuel, 2026-12-02) : orange = à
        # revoir (W, C, VIE-02, TXT-19/20) ; jaune = nouveau jamais
        # validé (v58 accumulés + v59) ; bleu = potentiellement
        # affecté (mécanisme v59). Précédence orange > jaune > bleu.
        _id0 = str(ligne[0]).strip() if ligne else ""
        _couleur = None
        if _id0 in IDS_ORANGE_V59 or (_id0.startswith("W") and _id0[1:].isdigit()):
            _couleur = "FCE4D6"
        elif _id0.startswith("C") and _id0[1:].isdigit():
            _couleur = "FCE4D6"
        elif _id0 in IDS_NOUVEAUX_V59:
            _couleur = "FFF2CC"
        elif any(m in " ".join(str(x) for x in ligne).lower() for m in MOTS_AFFECTES_V59):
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
_RANG_PREFIXE = {"VAL": 0, "TXT": 1, "PERF": 2, "VIE": 3, "SEC": 4, "PERSO": 5, "FUZZ": 6}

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
    # Classes imbriquées : Assembly.GetTypes() ne rend que les
    # types de premier niveau, donc le registre ne les découvre
    # jamais (types cassés simulés de DEM-03). L'extraction les
    # saute, et leurs corps sont blanchis avant le balayage des
    # propriétés de la classe englobante (leurs overrides ne
    # doivent pas écraser ceux du scénario réel).
    correspondances = list(_MOTIF_CLASSE.finditer(masque))
    spans: list[tuple[int, int, int]] = []  # (début match, début corps, fin corps)
    for m in correspondances:
        d, f = _corps_classe(masque, m.end(), f"{chemin.name}::{m.group(1)}")
        spans.append((m.start(), d, f))
    for m, (debut_match, debut_corps, fin_corps) in zip(correspondances, spans):
        nom_classe = m.group(1)
        contexte = f"{chemin.name}::{nom_classe}"
        if any(d <= debut_match < f for (_dm, d, f) in spans if d != debut_corps or f != fin_corps):
            continue  # classe imbriquée dans une autre classe de scénario
        # Classe abstraite (base intermédiaire) : pas un scénario exécutable.
        avant = masque[max(0, m.start() - 200):m.start()]
        segment = avant[avant.rfind("}") + 1:]
        if re.search(r"\babstract\b", segment):
            continue
        masque_local = list(masque)
        for (dm, d, f) in spans:
            if debut_corps <= dm < fin_corps:
                for i in range(dm, f):
                    if masque_local[i] != "\n":
                        masque_local[i] = " "
        masque = "".join(masque_local)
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

# Décisions 17/18 (v59, approuvées Samuel 2026-12-06) : molette.
ATTENDUS.update({
    'VAL-63': "Parité témoin natif : fermé+focusé bas/haut changent la sélection comme le ComboBox WPF (borné, page immobile bornes incluses), sans sélection bas = premier / haut = rien, non focusé = page défile, ouvert = liste défile sans changer la sélection, éditable focusé = sélection change, désactivé = page défile, source vide sans crash, items hostiles sélectionnés par index. Delta=0 : custom inchangé (déviation documentée, le natif choisit le précédent — journalisé).",
    'VAL-64': "WheelScrollEnabled : vrai = Preview seul défile déjà (tunnel maison) ; faux = Preview seul ne bouge rien, bulle seule défile (natif de base), relais à la page aux bouts, bascule runtime suivie ; Delta=0 vrai avalé sans bouger, faux ScrollViewerCustom = cran haut natif ; ComboBox fermé+focusé change toujours la sélection sous faux ; Shift+molette réel : vrai défile en horizontal, faux rien (natif ignore Shift).",
})

# VAL-43 (v58) : attendu manquant comblé depuis sa Description.
ATTENDUS.update({
    'VAL-44': 'Pose hors bornes à valeur effective inchangée (150 à effective 100, 24:00 à 00:00, 99999 à la dernière page) : la source TwoWay relit la valeur coercée sur NumericUpDown, RangeSlider, Rating, Pagination et TimePicker. Slider exclu (parité RangeBase de base, décision à confirmer).',
    'VIE-13': 'Bouton IsLoading retiré de l\'arbre : l\'horloge du spinner s\'arrête au Unloaded et l\'instance est collectée (WeakReference morte après deux collectes).',
    'VAL-43': 'Précision de Samuel (2026-12-01) : « dans le background ya des ligne blanche sur le background color » — les cellules du Calendar WPF peignaient avec le style du thème Windows (fond/bordure blancs) par-dessus CalendarBackground. Correctif : styles explicites transparents sans bordure (jour, mois/année, CalendarItem). Le scénario vérifie les valeurs résolues sur de vraies cellules, en vue mois et en vue année, et que la sélection fonctionne toujours.',
})

# --- v59 : attendus des nouveaux scénarios (repris de leur
# Description du code du harnais, lots 1-5 + durcissement). ---
ATTENDUS.update({
    'DAT-01': "SetData avec une chaîne ancien format (comme en XAML) : GetDataValue relit groupe/priorite, et l'échappement \\; de « Drame; comédie » (cas MesFilms) reste décodé par l'ancien parseur inchangé.",
    'DAT-02': 'SetDataValue avec des valeurs à ; / = et espaces de bord : GetData commence par le marqueur JSON v1, GetDataValue relit les valeurs au caractère près, y compris la clé « a=b ».',
    'DAT-03': 'Pose ancien format (événement), puis SetDataValue de la même valeur : la chaîne devient du JSON mais le dictionnaire ne change pas, donc aucun DataChanged. Un vrai changement ensuite = 1 événement précis.',
    'DAT-04': 'SetData avec JSON tronqué, version v99, déchets après le JSON, puis une chaîne ancien format de plus de 1 000 000 caractères : GetAllData vide et GetDataValue null à chaque fois (échec propre), puis SetDataValue repart.',
    'DAT-05': 'Trois boutons sous un panneau : deux du groupe menu (un en ancien format, un en JSON), un du groupe autre. FindByData(menu) = 2 en pré-ordre, FindByDataName(groupe) = 3, valeur sensible à la casse (Menu = 0).',
    'DSG-01': 'Chaque contrôle instancié sans taille posée mesure une DesiredSize strictement positive (800x600) ; Button/CheckBox/RadioButton/Card portent leur contenu par défaut.',
    'L2A-01': 'PresetColors de 600 couleurs : la Popup affiche au plus 512 pastilles (plafond v59) au lieu de 600 Button + 600 templates. PresetSwatchSize=+Infini et PresetSwatchSpacing=NaN : aucun crash, pastilles à la taille par défaut (24). Le clic sur une pastille choisit toujours la couleur et ferme la Popup (fonctionnalité préservée).',
    'L2A-02': "Items IDictionary dont Contains et l'indexeur lèvent : SelectedValue et l'affichage rendent null/vide au lieu de planter (garde dictionnaire v59). DisplayMemberPath/SelectedValuePath de 600 caractères ou 40 segments : résolution refusée (bornes 512/32), aucun coût par élément. Les items normaux continuent de fonctionner (suggestions, sélection).",
    'L2A-03': "Rafale de 12 ToastCustom.Show persistants (durée 0) sur le même Panel et le même coin : la pile est plafonnée à 10 (v59) — les toasts T0 et T1 (les plus anciens) sont fermés et retirés de l'arbre, T2..T11 restent ouverts et empilés sans recouvrement.",
    'L2A-04': "ListBoxCustom de 5000 items dans 200 px de haut : seuls les conteneurs visibles sont réalisés (compteur d'items réalisés très inférieur à 5000). Idem pour la liste déroulée du ComboBoxCustom. VirtualizingStackPanel.IsVirtualizing et VirtualizationMode=Recycling sont posés explicitement par la librairie (pas hérités du style de l'hôte).",
    'L2A-05': "Extension de VIE-02 aux mécanismes de suivi du Lot 2A (PopupFollowHelper) : ComboBox ouvert, le panneau parent est déplacé (Margin) -> la Popup suit (position écran déplacée d'autant, toujours ouverte). Toast avec Host : retrait du parent -> suivi arrêté et RenderTransform rendue ; ré-ajout -> le suivi repart et le toast se replace sur le coin de l'hôte.",
    'L4B-01': 'Deux ComboBoxCustom éditables et une ListBox WPF hôte partagent la même ObservableCollection. Taper « Po » dans le premier filtre sa seule liste (2 items) : le second combo garde ses 5 items et sa sélection, la ListBox hôte garde ses 5 items, et la vue par défaut de la source reste sans filtre (avant le lot 4B, le filtre vivait sur cette vue partagée).',
    'L4B-02': "L'hôte pose un filtre « commence par P » sur la vue par défaut de la source (sa ListBox montre 3 items). Le combo éditable sur la même source montre les 4 items (vue dédiée : le filtre hôte ne s'applique plus au dropdown, changement signalé du lot 4B), sa frappe « Ba » filtre sa seule liste, et après fermeture le filtre hôte est toujours là (avant le lot 4B, ClearFilter le détruisait).",
    'L4B-03': "Sur une ObservableCollection : insertion avant l'élément choisi (l'index suit), Move de l'élément choisi, Replace de l'élément choisi (effacée), retraits (index suit puis effacée), surlignage du doublon à l'index 1 à l'ouverture, et demande d'index en attente résolue par ajouts successifs.",
    'L4B-04': "Chargement de 10 000 items par Add un par un sur une ObservableCollection liée (le cas normal d'un chargement de données) : durée bornée par une garde généreuse (avant le lot 4B, chaque Add re-matérialisait toute la source, O(n²) copies), puis sélection du dernier item, ouverture (10 000 lignes) et insertion pendant l'ouverture suivie par l'index.",
    'L4B-05': "Le template XAML est appliqué (style par défaut Generic) : les 8 parties PART_ existent avec leurs types, le sous-template du bouton porte PART_FieldButtonBorder, la ListBox interne reçoit une ListCollectionView dédiée (pas la source hôte) avec virtualisation Recycling, le dropdown s'ouvre et le surlignage vise la 2e occurrence de [a, a, b] à l'index 1.",
    'L4B-06': 'Mode éditable : taper « Rock » ouvre et filtre (2 items) sans changer la sélection (Jazz, index 1) ; Entrée valide le premier visible (Rock, index 0) et ferme ; taper « garbage » puis Échap annule la frappe (Text resynchronisé sur Rock, sélection intacte) ; réouverture : filtre retiré, 4 items.',
    'L4C-01': 'Templates XAML du Lot 4C : toutes les parties PART_ des deux contrôles sont trouvées (dont PART_ContentHost, obligatoire pour TextBoxBase). Le focus ouvre la liste (champ vide = toutes les suggestions), la frappe filtre, un filtre sans match ferme la Popup.',
    'L4C-02': 'Entrée sur liste ouverte choisit la suggestion surlignée (la première), pose Text, lève SuggestionSelected/SuggestionChosen et ferme — et la liste reste fermée après pompage (garde anti-réouverture du Focus du choix). Bas rouvre, Échap ferme sans changer Text. SearchBox : Entrée liste fermée lève Search ; le choix, lui, ne lève pas Search.',
    'L4C-03': 'Changement de comportement du Lot 4C, prouvé ici : MaxSuggestions = 0 ne veut plus dire illimité — la liste affichée plafonne à 1000 (source de 5000, filtre vide). Un MaxSuggestions positif reste respecté tel quel. La ListBox de suggestions porte la virtualisation explicite (IsVirtualizing + Recycling, posée en XAML).',
    'L4C-04': "Le helper partagé observe INotifyCollectionChanged : ajouter/retirer un élément d'une ObservableCollection met les suggestions à jour sans reposer ItemsSource. Changer DisplayMemberPath invalide les textes cachés : le filtrage suit le nouveau chemin.",
    'L4D-01': 'Le nouveau template XAML (BasedOn ListBox) expose PART_ListBorder, PART_RootGrid, PART_Scroll (ScrollViewerCustom) et PART_EmptyText ; CornerRadius, Background et les propriétés ScrollBar* sont relayées par TemplateBinding ; le texte « liste vide » suit Items.Count et EmptyText (piloté en code, comme avant) ; la pastille Badge du contrôle est ajoutée à PART_RootGrid et suit BadgeText.',
    'L4D-02': 'Le style de ligne (gardé en code au lot 4D) se comporte comme avant la conversion : ItemBadgeTextPath affiche la pastille de chaque ligne (3, rien si null, 7), un clic réel sélectionne la ligne cliquée (SelectedItem/SelectedIndex/IsSelected) et son fond devient SelectedItemBackground ; la sélection programmatique suit ; retirer le chemin masque les pastilles.',
    'L4D-03': 'Sécurité §2.8 : la virtualisation est posée par le style de la librairie (IsVirtualizing, Recycling, VirtualizingStackPanel, CanContentScroll). Avec 100 000 items, le nombre de conteneurs réalisés reste celui de la fenêtre visible (+ cache du panneau), ScrollIntoView atteint le dernier item puis le milieu sans réaliser la source, les conteneurs du haut sont recyclés, et la sélection reste exacte à cette échelle.',
    'L5F-01': "Le template XAML déclare les 26 éléments de la barre (2 combos, 17 boutons, 7 séparateurs) dans l'ordre historique ; hors mode Markdown la bascule est hors panneau. Infobulles françaises posées au branchement, ItemsSource des combos posés en code, style des boutons lié aux DPs ToolbarButton* par AncestorType (coins, fond, fond actif avec retombée), Foreground relayé aux icônes, barres de couleur initiales noir/jaune.",
    'L5F-02': "Les parties reflètent l'état du document comme les anciens boutons en code : gras coché suit la sélection, alignement centré coche le bon bouton et décoche les autres, Annuler/Rétablir suivent CanUndo/CanRedo et agissent, en aperçu Markdown seuls la bascule et la recherche restent actifs, la bascule devient visible et le reste au retour en source.",
    'L5F-03': 'À 320 px, les parties qui dépassent partent dans le menu hamburger (mêmes instances, ordre déclaré gardé, séparateurs masqués, boutons étirés) ; le total barre + menu reste 25 hors mode Markdown, puis 26 avec la bascule épinglée dans la barre en mode Markdown ; retour à 900 px : tout revient, hamburger masqué.',
    'L5F-04': "La popup de recherche s'ouvre depuis PART_BtnRecherche ancrée sur le bouton à 900 px, puis depuis le menu hamburger à 320 px réancrée sur le hamburger (CiblePopup) avec fermeture du menu ; la frappe y sélectionne l'occurrence. La popup couleur s'ouvre depuis PART_BtnCouleurTexte, le picker recolore la sélection et la barre de couleur, la fermeture réduit la sélection.",
    'L5F-05': 'Un Style consommateur remplace le template : PART_BtnEffacer omis (absent sans crash), PART_BtnRecherche déclaré en premier (ordre respecté), un TextBlock étranger dans le panneau survit au débordement (retrait ciblé), gras et recherche fonctionnent sur les nouvelles parties ; le retour au style par défaut réapplique le template et restaure les états (gras coché, infobulles, ItemsSource).',
    'MD-01': "Render d'un document riche : 9 blocs WPF (Paragraph/List/BlockUIContainer), titres gras 24/20/16, marge basse de paragraphe 8, citation italique à bordure gauche 3, listes Disc/Decimal, code littéral, règle en BlockUIContainer, inlines gras/italique/code/lien. Parse puis Render(document) = Render(texte).",
    'MD-02': "https et mailto deviennent des Hyperlink avec NavigateUri ; javascript:, file: et les liens relatifs restent du texte (aucun Hyperlink). Le handler RequestNavigate est prouvé sans navigation réelle : levé avec un URI javascript:, il doit marquer l'événement Handled (schéma bloqué, aucun Process.Start).",
    'MD-03': "Le FlowDocument de MarkdownRenderer.Render(md) a la même structure (types de blocs, textes des Run concaténés, liens) que l'aperçu d'un RichTextBoxCustom avec MarkdownPreview sur le même texte : l'extraction publique ne change pas le rendu établi.",
    'MD-04': 'MarkdownOptions personnalisées appliquées au rendu : LinkBrush sur les Hyperlink, Heading1/2/3FontSize, ParagraphSpacing (marges basses), CodeBlockBackground, InlineCodeBackground, QuoteBorderBrush, RuleBrush, CodeFontFamily ; MaxBlocks borne aussi Render(texte, options).',
    'MD-05': "200 000 '[' rendus sans gel (scan linéaire), 5000 emphases imbriquées rendues sans crash, « ** » x5000 littéral, 2M caractères bornés au préfixe de 1M, 20 000 paragraphes bornés à 10 000 blocs. Render(null texte) = document vide ; Render(document null) = ArgumentNullException.",
    'SEC-18': 'Collage presse-papiers de 50000 tags : 1000 ajouts seulement, durée bornée, champ sans résidu géant. Collage de 50000 doublons : 1 tag, refusés remis dans le champ bornés. Lots répétés : arrêt au plafond total de 5000. Tag de 1025 caractères refusé, 1024 accepté. Collection de 6000 tags posée par Binding : données intactes mais 5000 pastilles au plus dessinées (pas de gel de layout).',
    'SEC-19': "Un faux BitmapSource annonce 100000x100000 pixels et lève si on lit ses pixels : posé comme icône de bouton, X de TextBox et œil de PasswordReveal avec une couleur de teinte, il doit s'afficher non teinté sans crash ni allocation géante (garde de dimensions). Une petite icône monochrome se teinte comme avant (pixels vérifiés, alpha gardé), la deuxième teinte de même couleur vient du cache (même instance). Frontière : 2000x2000 teinté, 2001x2000 non teinté.",
    'SEC-20': 'Pattern de 100000 caractères : invalide proprement (Masque invalide / RegexError explicite), sans compilation. Pattern de 4096 caractères : fonctionne. Texte de 100001 caractères qui matcherait : invalide sans lancer le regex ; 100000 : valide. Champ vide avec masque : valide (sémantique documentée, inchangée). Pattern catastrophique : toujours borné par le timeout de 100 ms.',
    'SEC-21': 'Format de 300 caractères : valeur effective tronquée à 256, affichage égal au format tronqué. Format légitime « 0.00 » inchangé. Littéral coupé par la troncature : émis borné sans crash (.NET le tolère) ; format invalide « x » : repli sur le nombre brut.',
    'SEC-22': 'Presse-papiers réel : fragment XAML avec Button (instanciation si parsé) seul -> document inchangé ; XAML + texte sûr -> seul le texte colle ; XamlPackage réel seul -> refusé ; Annuler/Rétablir ne ramènent aucun XAML. Aperçu Markdown : collage refusé ; éditeur de bloc : texte seul, géant refusé.',
    'SEC-23': 'Contrepartie fonctionnelle de SEC-22 : texte Unicode collé tel quel, RTF réel (Run gras) collé avec sa mise en forme, image 8x8 collée en InlineUIContainer. La sécurité ne casse pas le collage normal.',
    'SEC-24': 'AllowXamlPaste=true : fragment XAML gras collé avec sa mise en forme, XamlPackage réel collé ; retour à faux : le même fragment est de nouveau refusé.',
    'SEC-25': 'Texte de 10 000 001 caractères (plafond + 1) : refusé vite, document borné. RTF de 20 000 001 caractères + texte : repli texte brut. Texte de 1 000 000 caractères : accepté (borne exacte prouvée en console, TestsPastePolicy). Événement PasteRefused (nouveau v59) : levé exactement une fois par refus entier (raison et tailles vérifiées), jamais sur un collage accepté, un repli assaini ou la troncature native d\'un champ plain.',
    'SEC-26': 'Événements DragDrop routés réels : XAML seul refusé dès PreviewDragOver (Effects=None) ; XAML + texte déposé au point de dépôt en texte pur (aucun Button) ; RTF sans XAML déposé avec son gras (base) ; dépôt géant refusé en PreviewDrop sans perdre la sélection source.',
    'SEC-27': "Repli natif contenu : RTF hostile refusé sans crash, contenu imbriqué assaini, aucun élément d'interface créé depuis le texte collé.",
    'SEC-28': 'SecurePassword retourne le mot de passe (égalité booléenne, jamais journalisée) ; modifier ou disposer la copie ne touche pas le contrôle ; deux lectures donnent deux instances ; Clear vide propriété, SecurePassword et champs internes, avec un seul PasswordChanged, et Clear sur vide ne lève rien.',
    'SEC-29': 'Password n\'est plus une DependencyProperty (réflexion : aucun champ PasswordProperty) : un XAML qui tente Password="{Binding ...}" est refusé au chargement comme sur le PasswordBox natif, sans crash du harnais et sans effet sur un contrôle existant ; un Binding posé sur une vraie DP (Watermark) continue de fonctionner.',
    'SEC-30': 'Révélé : le TextBox interne porte le clair (longueur et égalité booléenne). Remasqué : son texte est vide et CanUndo est faux (historique purgé), le mot de passe est intact. Clear pendant la révélation vide les deux champs. RevealOnHover suit le même chemin (masquage = purge).',
    'SEC-31': "Précédent WPF (W14) préservé par le nouveau contrat : poser en code plus long que MaxLength conserve la valeur entière dans la propriété et le champ interne ; baisser MaxLength resynchronise l'affichage (PasswordBoxCustom) ; MaxLength négatif est coercé à 0 ; SecurePassword suit la même longueur.",
    'SEC-32': "Les parties PART_ du nouveau template XAML existent ; le watermark (piloté en code depuis la longueur du SecureString, l'ancien trigger lisait la DP disparue) est visible champ vide et masqué dès le premier caractère, dans les deux contrôles et les deux modes ; PasswordChar est relayé au champ interne.",
    'SEC-33': 'NeonRadius énorme (1e9) : BlurRadius effectif borné à 256 ; rayon normal (20) inchangé ; NaN retombe sur 20. BadgeText de 10 000 caractères : texte affiché borné à 256, valeur de la propriété intacte ; badge court inchangé ; coupe sans casser une paire de substitution.',
    'TPL-01': 'Divider : style par défaut (Generic.xaml) appliqué, parties PART_ trouvées, trait pleine largeur, texte/pastille, TextLineGap (2e segment), tirets/couleur/épaisseur, vertical, IsEnabled -> opacité 0.5, CornerRadius sur la pastille. Card : TemplateBinding (Background/Border/CornerRadius/Titre/HeaderBackground), trigger titre vide (PART_Title masqué, bandeau conservé — parité), titre null sans crash, contenu affiché, Néon sur PART_GlowBorder (pas sur le contrôle), badge attaché à PART_RootGrid. Restylage : Style BasedOn le défaut avec template consommateur (mêmes PART_) -> le code pilote le nouveau template ; template sans parties -> aucun crash (gardes null, fallback Néon sur le contrôle).',
    'TPL-02': 'Toggle : parties, pastille gauche/droite (marge 3 / 23 sans bordure), fonds On/Off, libellés On/Off, InvertOnOff (ordre + bord), Néon sur PART_Track, badge. TextBox : PART_ContentHost ScrollViewer, watermark vide/non-vide, bouton X (affiche/efface), validation InputMask (bordure rouge + message), focus (FocusedBorderBrush), Néon, désactivé 0.5. Button : icône null/posée, sélection (fond/texte/bordure + cyan par défaut), pressé tenu, sélection+pressé, IsLoading (spinner + rotation code), badge, clic, survol (preuve structurelle du trigger + runtime si IsMouseOver suit). Slider : position par Value, drag (DragDelta + relais DragCompleted), clavier, vertical par trigger (aller-retour), CornerRadius piste/pastille, Néon. Restylage BasedOn pour chaque pilote ; template sans parties sans crash.',
    'TPL-03': "Template XAML appliqué (Generic.xaml) : les 13 parties PART_ trouvées, barre d'outils construite en code dans PART_ToolbarPanel, ShowToolbar/ShowStatusBar masquent leurs bordures (triggers), MarkdownPreview bascule PART_InnerBox/PART_PreviewBox et rend le Markdown (parseur/renderer publics), frappe -> Text remonte et compteurs vivent, Néon sur PART_GlowBorder, IsEnabled -> opacité 0.5 sur PART_FieldGrid. Restylage BasedOn avec template consommateur minimal (PART_InnerBox seul) -> frappe toujours fonctionnelle ; template sans parties -> aucun crash (gardes null).",
    'TPL-04': 'Chaque contrôle : style par défaut (Generic.xaml) appliqué, parties PART_ trouvées, état de base fonctionnel. CheckBox : coché -> PART_OptionMark opacité 1, décoché -> 0, BoxSize/BoxSpacing suivis, coercitions finies (NaN -> défauts, négatif -> 0, v59), Néon sur PART_CheckBoxBorder, badge dans PART_ContentPanel. Radio : coché -> PART_OptionDot visible, taille du point = BoxSize/2, désactivé -> opacité 0,5 sur PART_RootGrid, badge en colonne 2. ProgressBar : Value 50/100 -> remplissage moitié largeur, pourcentage « 50 % », indéterminé -> bloc visible + animation, Néon sur PART_TrackBorder. Circular : Value 25 -> arc présent, pourcentage, indéterminé -> rotation, Néon sur PART_TrackEllipse. Restylage sans parties sur CheckBox : aucun crash (gardes null).',
    'TPL-05': 'Expander : parties PART_, clic en-tête déplie/replie (Expanded/Collapsed), flèche, voile de survol conditionnel du sous-template XAML (MultiTrigger : présent sans HeaderHoverBackground, absent avec — remplace la reconstruction en code v56), fond du bandeau au survol, direction Up. Rating : 5 icônes générées dans PART_StarsPanel, Value 3, Maximum=1000000 plafonné à 100 (v59), clic -> valeur. Pagination : boutons générés dans PART_ButtonsPanel, clic page 3, MaxVisiblePages/TotalPages géants bornés (<= 102 boutons, v59). Segmented : 3 segments générés, clic sélectionne, ItemsSource qui lève absorbé (v59), plafond 100 items, ImageSize=+Infini sans crash, DisplayMemberPath sur getter qui lève absorbé. Restylage : Style consommateur SANS BasedOn sur Rating remplace tout le défaut (comportement WPF standard, lot 1 §8.1) : le panneau hôte du nouveau template reçoit les icônes ; style sans parties sur Segmented : aucun crash.',
    'TPL-06': 'Correctif lot 2 v59 : le ContentPresenter du template Card transmet ContentTemplate, ContentTemplateSelector et ContentStringFormat (TemplateBinding, contrat ContentControl). Preuves : liaisons TemplateBinding sur le présentateur (structure), objet + ContentTemplate rendu par le template (posé après affichage, contenu changé, template retiré), sélecteur choisi selon le contenu (objet -> template film, texte -> template texte), ContentStringFormat appliqué (42 -> 0042, retiré -> 42), parité sans template (texte brut, élément direct, contenu null) et bandeau à titre vide conservé (quirk préservé).',
    'TPL-07': "Harmonisation lot 2 v59 : les présentateurs de CheckBox, Radio et du contenu d'Expander transmettent ContentTemplate/Selector/StringFormat (TemplateBinding, comme Card TPL-06) ; Button applique son ContentTemplate via ContentSource automatique. Preuves : liaisons TemplateBinding (structure), objet + template rendu par le template sur chaque contrôle, StringFormat appliqué, parité sans template. Radio : BoxSize/BoxSpacing NaN/Infini -> défauts (16/5), négatifs -> 0.",
    'TPL-08': "Style par défaut (Generic.xaml, BasedOn Control, DefaultStyleKey) et parties PART_ trouvées ; liaisons TemplateBinding (fond/bordure/coins) et Text TwoWay PropertyChanged vers SelectedFilePath ; texte d'aide visible si chemin vide, masqué sinon et en mode bouton seul ; langue FR/EN/DE (bouton + aide, valeurs explicites gagnantes) ; IsEditable pilote IsReadOnly et la frappe met à jour SelectedFilePath sans lever FilePicked ; ShowTextBox faux = bouton seul (2 colonnes, coins complets, cadre masqué) ; fond/coins/avant-plan du bouton déclaratifs (sous-template XAML : bindings + triggers IsMouseOver/ShowTextBox, aucun accès code au template enfant) ; triggers survol/focus/désactivé (structure + opacité 0,5) ; Néon sur PART_GlowBorder ; badge en surimpression ; restylage sans parties sans crash ; poses hostiles des propriétés du dialogue sans crash (dialogue natif jamais ouvert).",
    'TPL-09': 'Conversion XAML lot 3B : parties PART_ (racine, bordure, champ, préfixe/suffixe, boutons +/− et symboles), TemplateBinding fond/bordure/coins, synchronisation Value <-> texte (Format), commit valide/invalide, clics +/−, visibilité des boutons, symboles Triangles/PlusMinus/Chevrons/Arrows, sous-template XAML des boutons (survol), focus (bordure FocusedBorderBrush), désactivé 0,5, Néon sur la bordure, badge. Durcissements : MaxLength=256, saisie programmatique > 256 refusée sans parse (restauration), CornerRadius assaini, Prefix/Suffix plafonnés à 256. Restylage sans BasedOn : le code pilote le nouveau template ; sans parties : aucun crash, Néon en repli.',
    'TPL-10': 'Conversion XAML lot 3B : parties PART_ (racine, bordure, watermark, défilement, panneau, champ PART_InputBox devenu partie de template), watermark visible/masqué, pastilles rendues (libellé, X, espacement, coins), clavier Entrée/virgule/Backspace sur PART_InputBox, collage Excel converti, bindings scrollbar, focus, désactivé 0,5, Néon, badge. Durcissements : MaxLength=8192 (collage sans séparateur tronqué dans le champ), Watermark plafonné à 256, template du bouton X partagé, collage borné avant allocation (morceau de 200 000 caractères : casse sans matérialiser, sémantique lot 2C). Restylage sans BasedOn : pastilles dans le nouveau panneau ; sans parties : données intactes, aucun crash.',
    'TPL-11': 'Le template XAML est appliqué (style par défaut Generic) : les 9 parties PART_ existent avec leurs types, le sous-template du bouton porte PART_CalendarButtonBorder, les styles de cellules du calendrier (ressources XAML du correctif v58) se résolvent transparents sans bordure en vue mois et en vue année, la sélection dans le Calendar ferme le popup et pose SelectedDate, le cadre suit la largeur du champ et les fonds CalendarBackground / repli blanc, le watermark suit le vide, la saisie tapée se valide.',
    'TPL-12': 'Le template XAML unique est appliqué : les parties PART_ existent (sections secondes et millisecondes comprises, masquées par défaut), TimeFormat montre les sections par DataTrigger (ss -> secondes, fff -> millisecondes, indépendantes) SANS reconstruire le template (mêmes éléments avant/après), les steppers ▲ / ▼ posent les pas et bouclent sur la journée, le clavier haut/bas suit MinuteStep, le template des boutons gardé en code applique ButtonCornerRadius, PopupForeground colore le sélecteur.',
    'TPL-13': "Le template XAML est appliqué (style par défaut Generic) : les parties PART_ existent avec leurs types, les sous-templates portent PART_FieldButtonBorder et PART_PresetBorder, les pastilles partagent la ressource XAML (coins et survol de l'instance via DynamicResource), 600 presets donnent 512 pastilles, les tailles non finies ne plantent pas, un hex invalide restaure la couleur sans confirmer, un hex alpha est confirmé, les curseurs RGB préservent l'alpha, l'état vide montre le damier, la Popup suit IsDropDownOpen.",
    'TPL-14': "Le template XAML est appliqué : les 7 parties PART_ existent, les pastilles partagent la ressource XAML avec taille explicite, l'orientation bascule par trigger (aller-retour : alignements et dimensions de la plage reposées, pastilles fidèles aux valeurs dans les deux sens), le croisement est bloqué à l'autre pastille, NaN/infinis sont bornés (Minimum +infini -> Maximum, C6), un glissement à delta NaN (plage infinie) est ignoré, les coins non finis sont coercés, le clavier et le label suivent.",
    'TPL-15': "Le template XAML (BasedOn TabControl) expose PART_RootGrid, PART_TabPanel (TabPanel, IsItemsHost), PART_ContentBorder et PART_SelectedContentHost (ContentSource SelectedContent) ; la sélection s'affiche dans le host, les couleurs d'onglet et le chevauchement de 1 px suivent les propriétés, un ItemContainerStyle consommateur (valeur locale ou Style) n'est jamais écrasé, TabPosition re-docke la barre aux 4 positions (TabStripPlacement synchronisée, onglets contre le contenu), le Néon est sur PART_ContentBorder sans toucher au presenter.",
    'TPL-16': 'Le template XAML (BasedOn ScrollViewer) expose PART_RootBorder, PART_RootGrid, PART_Corner, PART_ScrollContentPresenter, PART_VerticalScrollBar et PART_HorizontalScrollBar (contrat natif) ; chaque barre porte son PART_Track déclaratif (pastille Min 20 + zones de page), les liaisons ScrollBar* (largeur, opacité, couleurs, flèches, rayons avec repli CornerRadius) suivent, Value suit les offsets, le cadre CornerRadius détoure le contenu, la molette garde son arbitrage (propriétaire unique, relais au bout), et un template consommateur sans pastille est complété par le filet ConfigureScrollBarTrack.',
    'TPL-17': "Le template XAML expose PART_RootGrid, PART_GlowBorder, PART_TitleText, PART_MessageText, PART_CloseButton, PART_ProgressTrack et PART_ProgressFill ; les lignes vides sont masquées, le X ferme sans lever Click, le clic lève Click puis ferme, IsOpen pilote la visibilité par trigger, la progression suit Duration (ScaleX décroissant, couleurs, hauteur, coins), Type colore sans écraser un pinceau consommateur, le Néon est sur PART_GlowBorder, la pastille Badge est ajoutée à PART_RootGrid, et l'empilement Show (écart 8 px) tient après conversion.",
    'TXT-19': 'Sélection, ouverture du surligneur, clic sur la pastille jaune (couleur déjà courante) : le fond doit devenir jaune. Puis pastille cyan (changement de couleur) : fond cyan. Même chemin pour la couleur de texte : pastille de la couleur courante appliquée (session marquée).',
    'TXT-21': 'Template retiré puis restauré deux fois : aucun crash « document appartient déjà à un autre RichTextBox », même instance de Document, texte préservé.',
    'TXT-22': 'ScrollBarWidth NaN -> 12, négative -> 0, opacité bornée 0..1 ; barre interne à 18 px, pastille orange, flèches visibles avec ShowArrowButtons ; aperçu Markdown suit les mêmes propriétés.',
    'HORM-01': "Boucle mixte 60 s (poses, popups, thèmes, éphémères) : mémoire bornée (+16 Mio max), aucune fuite d'abonnement après GC.",
    'HORM-02': "Popups simultanés dans 3 fenêtres, fermeture croisée et retrait de parent pendant popup ouvert dans une autre fenêtre : aucun orphelin.",
    'HORM-03': "LayoutTransform 0,5/1,5/2,0/3,0 : tailles finies >= 0, popup borné à l'échelle 2,0, aucun NaN de taille.",
    'HORM-04': "Clic, frappe et molette SendInput réels : pipeline d'entrée Windows complet (focus, saisie, défilement), curseur restauré. Échec propre si la fenêtre perd le premier plan.",
    'HORM-05': "Traversée bornée de l'arbre UIA des 31 contrôles ; patterns exercés pour vrai (RangeValue.SetValue, Value.SetValue, Toggle, Invoke).",
    'HORM-06': "Cultures ar-EG/th-TH/tr-TR/fa-IR : date affichée invariante (29/02/2024, jamais 2567), heure 23:59, nombre relisible dans la culture (W13).",
    'HORM-07': "DateTime.MinValue/MaxValue, 29 février 2000/1900/2024, 23:59:59 + pas : poses hors bornes coercées, relectures journalisées.",
    'HORM-08': "5 000 contrôles (31 types en rotation) créés, mesurés et basculés de thème sous le seuil ; mémoire journalisée.",
    'HORM-09': "1 000 ouvertures de popups en rafale : aucun orphelin, durée par bloc de 100 journalisée (dérive visible).",
    'HORM-10': "Texte de 5 M caractères posé < 30 s, marqueur de fin présent, 100 FindNext < 20 s ; longueur relue journalisée si plafonnée.",
    'HORM-11': "100 000 bindings TwoWay entrelacés : notifications exactement 100 000, valeurs finales cohérentes.",
    'HORM-12': "1 000 bascules de thème sur page pleine : mémoire +8 Mio max, thème final exact.",
    'HORM-13': "100 threads × 100 poses via Dispatcher : 10 000 poses exécutées, 0 exception de thread, valeurs finales cohérentes.",
    'HORM-14': "Markdown pathologique (citations ×500, listes ×200, liens malformés ×10 000) : parse < 10 s, aucun lien javascript: instancié, aucun débordement de pile.",
    'HORM-15': "Undo/Redo ×10 000 sur texte de 100k : intégrité par longueur et marqueurs après les deux rafales.",
    'HORM-16': "Fenêtre 1×1 → 4000×3000, 3 rondes : tailles finies >= 0 à chaque extrême, contrôles survivent.",
    'HORM-17': "Presse-papiers multi-formats (XAML+RTF+HTML+texte+image) ×50 : aucun Button instancié, contenu sain présent, presse-papiers restauré.",
    'HORM-18': "Tempête de 10 000 poses sur 8 contrôles : compteurs d'événements exacts par contrôle (tolérance 1 documentée pour les sélecteurs).",
    'HORM-19': "ColorPicker/TimePicker : 200 ouvertures en rafale ×2 — DP vrai, Popup connecté, capture tenue par le contrôle ou son sous-arbre après pompes, fermeture vérifiée (capture relâchée) ; capture Element dans le contenu recapturée, capture hors sous-arbre et MouseDown capturé sur le contrôle ferment. État complet journalisé à chaque échec.",
    'THM-01': 'Les 4 thèmes intégrés (Light, Dark, Green, Sunset) sont au registre sans RegisterTheme ; ApplyTheme par nom change CurrentName et la ressource ThemeBackground ; UnregisterTheme refuse les intégrés ; CloneTheme modifiable sans toucher l’original.',
    'THM-02': 'HORM-08 adverse : rafale de 100 bascules sans fuite de dictionnaires (slot unique) ; casse canonique de CurrentName et refus propres ; slot réparé après retrait manuel du dictionnaire de thème ; clé étrangère à clé Type recopiée ; ApplyTheme pendant un BeginInit consommateur sans throw ; ApplyTheme depuis SizeChanged ; réentrance ThemeChanged en file bornée (même thème = no-op, ordre des événements prouvé) ; handler qui lève sans priver les suivants ; lecture unique type StaticResource figée contre DynamicResource ; mutation d’un thème enregistré sans effet avant réapplication ; clone actif non éjecté par UnregisterTheme.',
    'DRG-01': 'Glisser-déposer hostile : un IDataObject dont GetDataPresent/GetData lève est refusé proprement au PreviewDrop sur tous les champs plain (Effects=None, Handled, PasteRefused/FormatRefused sur champs gardés) ; aucun crash de l’hôte ; dépôt de fichiers et dépôt valide refusés ou acceptés selon le champ, jamais d’exception.',
    'CLV-01': 'ComboBox clavier parité native : fermé+focusé, Bas/Haut changent la sélection sans ouvrir, Début/Fin sautent aux bornes, F4 et Alt+flèches ouvrent/ferment, recherche par frappe culture-sensible ; Tab entre dans le champ éditable sans ouvrir automatiquement ; arrêt Tab unique.',
    'CLV-02': 'DatePicker/TimePicker clavier : un seul arrêt Tab, focus direct dans le champ, frappe immédiate, F4 ouvre le calendrier/l’horloge, Échap ferme sans perdre la valeur committée.',
    'CLV-03': 'ColorPicker clavier : un seul arrêt Tab, focus direct dans le champ hex, F4 ouvre le sélecteur, Échap annule le choix et restaure la couleur d’origine.',
    'AK-01': 'Mnemonics : CheckBox/RadioButton/ToggleSwitch avec en-tête « _Fichier » répondent à Alt+F (RecognizesAccessKey), soulignement affiché quand Alt est pressé, aucun double déclenchement.',
    'CUL-01': 'Chiffres natifs : sous cultures à chiffres non latins (ar-EG, fa-IR), la saisie de chiffres natifs est normalisée avant parse dans Numeric/Date/Time/Hex et UIA SetValue (١٢٣٤٫٥ → 1234.5) ; l’affichage reste en chiffres natifs.',
    'CUL-02': 'Comparaisons culture-sensibles : filtre et recherche par frappe suivent CompareInfo de la culture courante (tr-TR : I trouve ıspanak) ; marques combinantes sans prolongement abusif ; th-TH reste grégorien (parité native).',
    'DPI-01': 'Popup suivi multi-DPI : l’écart popup↔champ est capturé en DIP et recalculé à l’échelle courante ; après déplacement de la fenêtre vers un écran à DPI différent, le popup reste aligné sur le champ (aucun décalage d’échelle).',
    'IMP-01': 'Impression : PrintVisual d’une fenêtre avec popup ouverte ne crashe pas, n’imprime pas le popup (parité native) et le referme proprement ; document de 5 000 paragraphes rendu sans crash.',
    'TXT-20': "Clic principal surligneur : fond jaune ; deuxième clic : fond retiré ; troisième : fond jaune. Zone chevron : la palette s'ouvre ; clic intérieur : reste ouverte ; clic extérieur : se ferme ; Échap annule le choix et ferme ; glisser-dehors désarme la zone. Bouton principal couleur de texte : dernière couleur appliquée sans palette.",
    'UIA-01': 'Le peer offre IRangeValueProvider (bornes, SetValue) et IValueProvider (texte invariant).',
    'UIA-02': 'Le peer offre IRangeValueProvider (0..Maximum) et IValueProvider ; SetValue pose la note.',
    'UIA-03': 'Les peers offrent IRangeValueProvider en lecture seule : bornes et valeur suivent le contrôle, SetValue est refusé.',
    'UIA-04': 'IRangeValueProvider pilote la borne basse ; IValueProvider lit et pose la plage « bas - haut ».',
    'UIA-05': 'IRangeValueProvider expose la page courante (1..TotalPages) ; SetValue change de page.',
    'UIA-06': "ISelectionProvider sur le contrôle ; les peers d'items offrent ISelectionItemProvider et Select() change la sélection.",
    'UIA-07': "Chaque peer ouvre/ferme son menu (Expand/Collapse) et pose sa valeur par SetValue (texte d'élément, hex, date, heure).",
    'UIA-08': 'Value sur chemin et tags ; champs mot de passe IsPassword avec valeur toujours vide ; Expander Expand/Collapse ; RichTextBox Document avec motif Text (enfants promus, RangeFromChild, attributs, sélection, Scroll, SetFocus, aperçu Markdown, événement TextChanged unique).',
    'UIA-09': 'Chemin client : Button Invoke (désactivé et IsLoading refusent), CheckBox 3 états Toggle, RadioButton SelectionItem sans Toggle, ToggleSwitch 3 états ; nom sans marqueur d\'accès.',
    'UIA-10': 'Chemin client : TextBox Value/Text/SetValue (null et lecture seule refusés), Scroll SetScrollPercent NaN rejeté avec ParamName, bouton X nommé et invocable ; SearchBox/AutoComplete ExpandCollapse.',
    'UIA-11': 'Chemin client : ListBox Selection (positions, FindItemByProperty, Add/Remove multiple, item hostile gardé), TabControl IsSelectionRequired vrai et Select ; nom d\'item = libellé affiché.',
    'UIA-12': 'Chemin client : Expander nommé par Header avec bouton d\'en-tête invocable, Card nommée par Title, Divider Text/Orientation, ScrollViewer SetScrollPercent borné, Toast fermé hors vue Control et X nommé, Segmented positions et peer périmé ElementNotAvailable, badge Raw-only (pastille et texte hors vues Control/Content, aucun enfant orphelin) et badge annoncé en ItemStatus par le chemin client (Button, Card, ListBox + items : texte, point localisé, null, plafond 256, ItemStatus posé prioritaire, événement).',
    'UIA-13': 'Transverse : LabeledBy honoré dans le nom, SetFocus des façades composites, ComboBox fermée Selection + items par index (doublons distingués), enfants FilePicker/TagBox, RichTextBox sans double Document, Progress non focalisables.',
    'UIA-14': 'Contrats fins valeur/range : exceptions désactivé/NaN/null du bon type, « 1,5 » fr-CA accepté, Progress indéterminé sans RangeValue, Pagination TotalPages=0 bornée [1,1], RangeSlider Maximum=UpperValue strict, événements Value/Name/IsReadOnly reçus par un vrai AutomationElement, TagBox un seul événement, Combo Binding préservé et SetValue insensible à la casse, Password Text/Scroll et SetFocus.',
    'SEC-34': "Pose code différente = 1 événement ; même valeur = 0 ; null après non-vide = 1 et champ vide ; frappe simulée par le champ interne = 1 par changement ; SilentUpdate supprime l'événement mais pas la synchronisation. Aucune valeur journalisée : compteurs et longueurs seulement.",
    'SEC-37': "DataHelper hostile poussé à bout : bornes exactes (1 000 000 relu, 1 000 001 rejeté avec TraceWarning, valeur 1 000 000 écrite mais relue vide, 100 000 paires sous la borne) ; JSON hostile rejeté en bloc sans résultat partiel (profondeur 10 000, tronqué, types et format non-chaîne/malformé, doublons exacts, format forgé, marqueur espacé et format non-chaîne rejetés proprement sans relecture legacy) ; unicode exact (RTL, ZWJ, C0/C1, surrogates normalisés JSON / gardés legacy) ; aucune injection par SetDataValue ; 31 types + FindByData (valeur null = aucun match), Binding TwoWay ×1 000 cohérent, poses Dispatcher sans lecture déchirée ; perf : GetDataValue ×10 000 rapide (cache de parse), SetData/GetAllData 100 000 paires sous les seuils.",
})
ATTENDUS.update({
    "MAX-01": "1 000 contrôles (31 types) créés et mesurés sans crash ; bascule de thème complète ; total sous le seuil Lent de 30 s.",
    "MAX-02": "100 cycles de thème sans crash ; compteur ThemeChanged = 100 exact ; ThemeBackground final = couleur du dernier thème.",
    "MAX-03": "200 ouvertures/fermetures de popups cohérentes ; aucun popup orphelin à la fin.",
    "MAX-04": "Markdown ~999 000 caractères rendu et défilé ; document 1,2M borné au plafond 1M sans crash ni gel.",
    "MAX-05": "100 000 items : ScrollIntoView début/milieu/fin, sélection du dernier, 2 000 sélections aléatoires bornées.",
    "MAX-06": "10 000 cycles bidirectionnels entrelacés : notifications source = 10 000 exactes, 4 contrôles cohérents.",
    "MAX-07": "50 fenêtres créées/fermées : 0 instance vivante après GC ; mémoire ≤ 50 Mio.",
    "MAX-08": "Cultures fr-CA/en-US/de-DE : date dd/MM/yyyy et heure HH:mm invariantes, nombre suit CurrentCulture, aucun crash.",
    "MAX-09": "100 collages hostiles : XAML refusé 25/25, autres charges acceptées, chaque collage < 3 s.",
    "MAX-10": "200 redimensionnements : hamburger visible et dans les bornes à 300 px, replié à 1200 px, 31 contrôles survivants.",
})

# Audit exhaustif 2026-12-05, équipe 3 (affichage/conteneurs/défilement).
ATTENDUS.update({
    "VAL-45": "Progress/Circular : bornes ±1e308 et Minimum=+Infini relues finies, peer RangeValue fini, « 100 % » sur débordement (jamais -2147483648 %), Maximum==Minimum = pleine ; animation DoubleAnimation de Value retirée -> source et barre reviennent à la valeur de base ; swaps de template ×2 sans crash, clip indéterminé non vide après swap à taille égale.",
    "VAL-46": "Magnitudes molette : un cran déplace ~48 px dans l'éditeur RichTextBox, dans un ScrollViewerCustom CanContentScroll+Grid et dans une ListBox ScrollUnit=Pixel ; en Item, exactement WheelScrollLines items ; Delta=0 sans effet.",
    "VAL-47": "Relais molette : ScrollViewerCustom au bout relaie à l'ancêtre WPF plain (l'externe défile), sans toucher l'externe quand l'interne peut défiler ; Shift horizontal prouvé en console (Keyboard.Modifiers non simulable par RaiseEvent).",
    "VIE-14": "Toast fermé : DesiredSize ~0 dans un StackPanel ; Margin consommateur 40 préservée après réapplication de template ; timer en pause pendant 1,5 s hors arbre puis reprise et fermeture ; toast Show fermé sous SilentUpdate retiré de l'arbre.",
    "VIE-15": "ScrollViewer Height=80 rend 80 (plus de minimum 120 imposé) ; molette d'une source détachée ou d'un popup ComboBox au bout ne défile pas la page derrière.",
    "VIE-16": "Collections partagées gardées vivantes : ComboBox/Segmented/Search/AutoComplete/TagBox (+ ListBox témoin) retirés puis GC forcé -> 0 instance vivante (abonnement INCC lié à l'arbre, désabonné au Unloaded) ; resynchronisation au retour prouvée (item ajouté hors arbre sélectionnable ComboBox/Segmented, tag retiré hors arbre ré-ajoutable TagBox).",
    "VAL-48": "NumericUpDown en fr-CA : « 1.5 » tapé vaut 1,5 (repli InvariantCulture après échec de la culture courante) ; « 1,5 » vaut aussi 1,5 (la culture courante gagne) ; « 1,000 » en fr-CA vaut 1,0.",
    "VAL-49": "NumericUpDown : Value=NaN refusé (parité RangeBase, ancienne valeur gardée) ; bornes Minimum/Maximum ±Infini refusées ; pas (PageUp) avec Increment=1e308 ne lève pas et reste borné ; pose NaN par Binding : refus DP, aucune valeur NaN effective.",
    "VAL-50": "NumericUpDown : boutons haut/bas en Hidden hors survol/focus (la place est gardée, pas de saut de layout), visibles au survol et au focus clavier ; ShowUpDownButtons=false reste Collapsed.",
    "VAL-51": "DatePicker : repose de SelectedDate dans le handler SelectedDateChanged sans boucle ni événement périmé (pilote unique, dernière repose gagnante, chaîne ancre->effective cohérente, borne 10 levées).",
    "VAL-52": "TagBox : roving tabindex — exactement une pastille arrêt Tab, flèches déplacent le focus entre pastilles (RTL inversé), Suppr/Backspace retire par index et refocalise la voisine, Entrée/F2/Échap et frappe reviennent au champ (frappe = champ + caractère).",
    "SEC-35": "Regex de validation en NonBacktracking (net8/10) avec repli classique sur motif incompatible (backreference/lookahead) et timeout généreux 2 s : motif ReDoS borné, textes légitimes de 100k caractères acceptés.",
    "L2A-06": "SearchBox : frappe ouvre la liste -> DropDownOpened levé une fois ; choix et Échap -> DropDownClosed ; pose directe d'IsDropDownOpen lève aussi ; aucun événement sous SilentUpdate ; événements en Bubble.",
    "UIA-15": "Peers hostiles (chemins cousins) : GetLabeledByCore, GetAccessKeyCore, cores hérités des peers d'items, ScrollItem et Scroll délégué (ParamName correct sur NaN) ne lèvent jamais sur un objet consommateur hostile.",
    "UIA-16": "Poses UIA SetValue (Value/RangeValue) sur TextBox/SearchBox/AutoComplete/Slider en SetCurrentValue : les Bindings TwoWay survivent à l'interaction lecteur d'écran (les peers natifs finissent sur le setter CLR).",
    "UIA-17": "Enfants UIA exposés : listes de suggestions SearchBox/AutoComplete ouvertes, boutons ± NumericUpDown et de Pagination atteignables, bouton du champ ComboBox via EventsSource.",
    "UIA-18": "Noms UIA localisés (FR/EN/DE/ES) des boutons internes : ± NumericUpDown, curseurs RVB et bouton ColorPicker, pastilles RangeSlider, Parcourir FilePicker, boutons de champ ComboBox/ColorPicker ; rafraîchis au changement de langue.",
    "TXT-23": "Splice cache texte : frappe « b » au milieu d'un item de puce de 500 « a » -> Text exact (marqueur préservé, aucun « a » perdu) ; document de 20 000 caractères : frappes milieu/fin et suppression -> égalité exacte.",
    "TXT-24": "Lecture seule : IsReadOnly désactive la mise en forme de la barre (gras désactivé, Click forcé et bascule inertes, ClearFormatting inerte, Undo inchangé) ; retour en édition réactive.",
    "TXT-25": "Append externe préserve la sélection (texte et décalage) ; FindNext repart du curseur (7->12, wrap 0, 3->6) et trouve les occurrences chevauchantes (« aa » dans « aaa » : 0, 1, précédent 0, wrap 1).",
    "TXT-26": "Document partagé entre deux RichTextBoxCustom : aucun crash, le second affiche un clone distinct, le premier garde l'original ; retrait/repose du template -> sélection restaurée aux mêmes offsets symboles.",
    "TXT-27": "Combo police dans le hamburger (largeur 420) : la liste s'ouvre sans fermer le débordement, le choix « Courier New » s'applique à la sélection. À valider visuellement.",
    "PERSO-14": "Button : transform consommateur 1.2 survit au survol/clic (échelle 0.97 sur PART_RootGrid) ; chip SelectedForeground blanc lu sur le présentateur ; IsLoading -> IsEnabled faux et Invoke UIA lève ElementNotEnabled ; coercitions IconWidth/IconSpacing/CornerRadius.",
    "PERSO-15": "Expander : bouton imbriqué dans Header ne bascule pas, clic en-tête bascule ; Expand/Collapse UIA préserve le Binding TwoWay ; HeaderStringFormat transmis, RecognizesAccessKey actif ; template sans PART_ArrowText fonctionnel ; swaps de Template ×2 avec badge sans crash.",
    "PERSO-16": "Divider par défaut : Opacity 1 malgré IsEnabled faux ; Card sans titre : bandeau Collapsed hauteur 0, Title null coercé ; Padding 40 décale le contenu de 40+bordure ; template Divider sans PART_Line2 rend le trait avec Text+TextLineGap.",
})

ATTENDUS.update({
    "VAL-60": "ListBox DisplayMemberPath gardé : item IDictionary hostile (énumérateur qui lève) affiché sans crash au Measure, items normaux résolus (« Alpha », « Beta ») ; ItemStringFormat « N° {0} » appliqué ; DisplayMemberPath+ItemTemplate, ItemTemplateSelector+DisplayMemberPath et ItemTemplate+ItemTemplateSelector lèvent InvalidOperationException (parité natif).",
    "VAL-61": "TabControl DisplayMemberPath gardé : en-tête « OngletA » affiché malgré un item dictionnaire hostile, sélection fonctionnelle ; DisplayMemberPath+ItemTemplate lève InvalidOperationException.",
    "VAL-62": "Traces Data propres : écouteur Trace sur DataBindingSource — zéro Error 5/25/26 et Warning 40 sur ListBox ItemTemplate, ListBox DisplayMemberPath hostile, TabControl TabItems explicites, Button ContentTemplate dynamique et TextBox Padding négatif.",
    "SEC-38": "Tailles extrêmes assainies : ScrollBarWidth/MaxDropDownHeight/IconSize/TabHeight/TabFontSize/TextSpacing/StartAngle posés à NaN, ±infini, 1e308, négatifs -> valeurs relues finies bornées, layout (Measure/Arrange) sans exception, DesiredSize fini ; CornerRadius NaN -> coins 0, géométrie ProgressBar finie ; Expander ContentPadding 1e308 -> marge finie.",
    "SEC-39": "Collage plain borné : collage de 10 000 001 caractères refusé en entier (champ inchangé) sur TextBox, SearchBox, AutoCompleteBox et champ d'édition ComboBox ; collage légitime accepté ; matérialisation ComboBox d'une source énorme/infinie bornée à 100 000 items, sélection cohérente, durée bornée.",
    "VIE-17": "Minuteur ColorPicker : après retrait de l'arbre, aucun Tick ne repose le texte de copie hors arbre (le minuteur est arrêté au Unloaded) ; témoin dans l'arbre intact ; au retour (Loaded), le libellé « Copier » est restauré.",
    "VAL-63": "Molette ComboBox fermé + focusé : un ComboBoxCustom et un ComboBox WPF natif côte à côte dans une page défilante reçoivent les mêmes gestes molette synthétiques et produisent les mêmes effets (parité native, décision 17) : sélection/défilement identiques aux deux témoins.",
    "VAL-64": "WheelScrollEnabled=false : l'interception molette en tunnel maison est éteinte sur les 7 contrôles concernés (ScrollViewer, ListBox, ComboBox, RichTextBox, SearchBox, AutoCompleteBox, TagBox) — levée Preview seule sans défilement maison, comportement natif de base en bulle conservé (décision 18) ; Delta = 0 avalé sans défilement dans les deux états (doctrine VAL-34).",
    "VAL-65": "Molette imbriquée : ScrollViewerCustom, NumericUpDownCustom et ListBoxCustom hébergés dans un item de liste (et ListBoxCustom dans un bloc RichTextBox) reçoivent la molette en priorité (le tunnel de l'ancêtre défère), relais à l'ancêtre au bout ; molette ComboBox fermé + focusé saute les lignes désactivées ; ComboBox ouvert + désactivé avale la molette au bout de la liste.",
    "UIA-19": "Badge point : changer UiLanguage (RichTextBox, ColorPicker, FilePicker) ou la Language héritée (RichTextBox) lève l'événement UIA ItemStatus chez le client attaché (mot « notification » -> « Benachrichtigung » / « notificación ») ; badge texte : aucun événement au changement de langue.",
    "SEC-40": "PasteRefused robuste : RTF de 11M de caractères collé puis édition intercalée immédiate — l'édition survit, aucun refus (mesure différée désarmée) ; sans intercalation : Undo + un PasteRefused GlobalLimit ; handler PasteRefused qui lève : Paste() ne propage rien, contenu inchangé (TextBox et RichTextBox).",
    "VAL-53": "Slider : snap sur Ticks {0,25,50,75,100} (30->25, 37,5->50, TickFrequency ignoré), drag 30 % -> 25 ; IsDirectionReversed : marge pastille miroir (somme = travel) et drag inversé (+10 % -> 40, normal -> 60) ; bornes ±1e308 : marge et DesiredSize finis, pastille à 0 sur -1e308.",
    "VAL-54": "Pagination : focus sur le bouton 7 restauré (Tag 7) après changement de page ; TotalPages réduit à 3 -> focus replié sur le bouton de la page courante (3), jamais orphelin.",
    "VAL-55": "RadioButton : deux radios sous le même parent logique mais des hôtes visuels différents se décochent mutuellement, flèche droite déplace sélection et focus ; arbre de 1 200 Border imbriqués : flèche fonctionnelle sans débordement de pile.",
    "VAL-56": "Segmented : item dont Equals lève — SelectedIndex=1 sélectionne l'instance, pose d'une autre instance hostile absorbée sans crash, flèche gauche 2->1, SelectionChanged levés.",
    "VAL-57": "ComboBox : IList au Count croissant matérialisé en 3 items (Count lu une fois), ouverture sans gel ; SetValue UIA « Vert » met à jour la source TwoWay et le Binding survit (source « Bleu » pilote encore le contrôle).",
    "VAL-58": "Badge : BadgeBorderThickness=NaN -> bordure pastille 0 finie, =1e308 -> 10000, DesiredSize fini ; ListBox : valeur relue bornée (NaN fini, 1e308 -> 10000).",
    "VAL-59": "DatePicker : flèche droite laisse le calendrier ouvert, sélection synchronisée sans fermeture ; Click d'un jour ferme et confirme ; Échap ferme en restaurant la date d'ouverture.",
    "MD-06": "Markdown : *a* ×100 000 -> Truncated vrai, inlines ≤ 100 000 ; MaxInlines=10 tronque avec texte brut rendu ; Heading1FontSize=1e9 rendu à 100 000, NaN fini ; URL > 8 192 et mailto attach= sans LinkInline, URL courte et mailto subject= avec lien.",
    "SEC-36": "Mot de passe : pose 200 000 tronquée à 65 536 sans exception, IsValid faux (regex non lancé sur le préfixe) ; champ interne MaxLength 65 536 ; collage 100 000 tronqué à 65 536 ; reprise « aaa » valide ; PasswordReveal même plafond et même verdict.",
})

ATTENDUS.update({
    "DEM-01": "Réplique du démarrage sans exception : fenêtre jumelle de MainWindow chargée (XAML + bindings groupés + Show), templates des 6 contrôles appliqués, sélection/filtre/journal/progression relus conformes, fermeture propre.",
    "DEM-02": "La chaîne formatée d'une XamlParseException enveloppée contient les trois types, les deux messages internes et ligne/position XAML ; ExceptionLaPlusInterne rend la racine, y compris sous AggregateException.",
    "DEM-03": "Registre résilient : la ReflectionTypeLoadException simulée rend types chargeables + LoaderExceptions ; le type illisible, le constructeur qui lève et la clé de tri qui lève deviennent 3 scénarios REG-xx classés Anomalie, les valides chargent triés Groupe/Id, le registre réel affiche zéro rejet.",
})

ATTENDUS.update({
    "FUZZ-01": "Poses extrêmes seedées (graine 20261206 + index) sur toutes les DP librairie des 31 contrôles : aucun throw inattendu ni throw de layout (DesiredSize fini après chaque pose) ; seuls les refus de validateurs en parité native (ArgumentException/InvalidOperationException synchrones) sont journalisés comme refus documentés.",
    "FUZZ-02": "Suspects statiques fermés : épaisseurs 1e308 relues ≤ 10000 (CoteSur), Spacing/TabPadding bornés sans throw de mesure, DropdownCornerRadius NaN assaini, BadgeBorderThickness coercé, Padding 1e308 sans DesiredSize infini (Expander/ComboBox/Button), Margin Toast bornée ±1e6 à l'ouverture, ProgressBar indéterminée + transform NaN sans ArgumentException au resize, TabSpacing 1e308 borné, ItemBadgeTextPath géant ignoré, Watermarks/Placeholder/HexWatermark tronqués à 256 sans surrogate orphelin, Pagination int.MaxValue stable.",
    "FUZZ-03": "120 pas seedés sur listes hostiles : aucun throw, sélection ComboBox cohérente à chaque pas (index ≥ -1, item présent quand index ≥ 0), suppressions/Clear pendant dropdown absorbés, ComboBox libéré après nettoyage du cadre (pas de fuite de conteneur).",
    "FUZZ-04": "80 pas texte seedés : insertions/suppressions/collages hostiles sans throw, Undo restaure le texte de départ, FindNext/FindPrevious bornés sur motifs pathologiques (vide, texte entier, chevauchements, géant, surrogates), WordCount égal au comptage indépendant à chaque contrôle.",
    "FUZZ-05": "40 bascules de thème (dont thème au pinceau hostile, handler qui lève et handler qui re-bascule) sans propagation d'exception et thème initial restauré ; 30 pas DatePicker (Min/Max/null, calendrier ouvert/fermé) et 30 pas TimePicker (Min/Max/25 h/-5 h, pas extrêmes) sans throw.",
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
    puce(doc, "surlignage (accumulé depuis le dernier rapport rempli, v57) : "
              "orange = à revoir en premier (VIE-02, TXT-19/20 — surligneur et "
              "bouton unique, demandes du 2026-12-04 — confirmations W1–W17 et "
              "retests C1–C27) ; jaune = scénario nouveau jamais validé sous "
              "Windows (v58 accumulés + v59 : transfert XAML, sécurité, "
              "accessibilité UIA, designer) ; bleu = scénario existant qui "
              "exerce un mécanisme modifié en v59 (potentiellement affecté).",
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
