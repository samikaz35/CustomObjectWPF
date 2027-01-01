# -*- coding: utf-8 -*-
"""Générateur du rapport de test MesFilms (CustomObjectWPF).

Produit Rapport-de-test-MesFilms.docx dans ce dossier (TestApp/) :
un rapport à remplir pendant un run Windows de MesFilms (verdict
OK / Problème par ligne, notes, captures, récapitulatif).

Régénération (à chaque version de la librairie) :
    python generer-rapport.py        (requiert python-docx : pip install python-docx==1.1.0)

À mettre à jour à chaque version, avant de régénérer :
  - (VERSION_LIBRAIRIE est lue depuis CustomObjectWPF/Model/Version.cs,
    source unique : rien à mettre à jour ici pour la version) ;
  - les tables SECTIONS et COUVERTURE : chaque ajout à la librairie
    (propriété, événement, effet, comportement) est ajouté dans la même
    version à MesFilms (usage normal) et au StressTest (scénario à bout),
    et les lignes correspondantes sont ajoutées ici (retirées si l'ajout
    disparaît). Le rapport n'est jamais édité à la main : on régénère.
"""

from __future__ import annotations

import datetime
import re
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


def _couleur_ligne_mf(texte, section_titre):
    # Surlignage (demande de Samuel, 2026-12-02 ; v59) : orange = à
    # revoir (mot de passe, surligneur, aucune couleur — demandes et
    # correctifs v59) ; jaune = nouveau (section v59 ; les nouveautés
    # v58 jamais validées restent jaunes par accumulation) ; bleu =
    # potentiellement affecté (template/xaml/popup/thème/molette/
    # calendrier/empilement — chemins modifiés en v59).
    tx = texte.lower()
    if any(m in tx for m in ("mot de passe", "surligneur", "aucune couleur")):
        return "FCE4D6"
    if "v59" in section_titre or "v58" in section_titre:
        return "FFF2CC"
    if any(m in tx for m in ("template", "xaml", "popup", "thème", "molette",
                             "calendrier", "empilement")):
        return "DDEBF7"
    return None


def tableau(doc, en_tetes, lignes, largeurs_cm=None, taille=9.5, couleur=None, couleurs=None):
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
    for idx_ligne, ligne in enumerate(lignes):
        cellules = t.add_row().cells
        _coul = couleurs[idx_ligne] if couleurs else couleur
        if _coul:
            for _c in cellules:
                _ombrer(_c, _coul)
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
# Données du rapport — À METTRE À JOUR À CHAQUE VERSION (voir l'en-tête)
# ---------------------------------------------------------------------------

SECTIONS = [{'lignes': [{'a_tester': 'Supprimer donnees.json (app fermée), puis lancer MesFilms et se connecter avec un nom et un mot de passe quelconques', 'attendu': "La fenêtre de connexion s'affiche en français sur thème clair ; après connexion, la liste contient les 12 films d'exemple semés au premier lancement."}, {'a_tester': "Remplacer le contenu de donnees.json par du texte illisible (app fermée), puis relancer l'app et se connecter", 'attendu': "Aucun plantage : l'app repart des 12 films d'exemple et des paramètres par défaut (français, thème clair, 6 films par page, tri Année)."}, {'a_tester': "À la fenêtre de connexion, laisser les deux champs vides, constater l'état du bouton Connexion, puis appuyer sur Entrée dans un champ", 'attendu': "Le bouton Connexion est désactivé ; Entrée affiche un toast d'erreur rouge « Entre ton nom d'utilisateur et ton mot de passe. » qui reste affiché jusqu'à sa fermeture manuelle (durée 0)."}, {'a_tester': "Saisir un nom d'utilisateur en laissant le mot de passe vide", 'attendu': 'Le bouton Connexion reste désactivé tant que le mot de passe est vide.'}, {'a_tester': "Saisir uniquement des espaces comme nom d'utilisateur avec un mot de passe rempli, puis inverser (nom rempli, mot de passe composé uniquement d'espaces)", 'attendu': 'Nom en espaces seuls : bouton désactivé (espaces refusés pour le nom). Mot de passe en espaces seuls : bouton activé et connexion acceptée (seul le vide strict est refusé pour le mot de passe).'}, {'a_tester': 'Saisir « Samuel » et un mot de passe quelconque non vide, puis cliquer sur Connexion', 'attendu': "La fenêtre principale s'ouvre sur la page Films, un toast de succès vert « Bienvenue, Samuel ! » s'affiche, et la barre latérale indique « Connecté : Samuel »."}, {'a_tester': "Saisir un mot de passe dans le champ de connexion, puis cliquer sur l'œil du champ", 'attendu': "Le mot de passe devient lisible en clair ; un second clic sur l'œil le masque de nouveau, sans effacer la saisie."}, {'a_tester': "Cocher « Se souvenir de moi », se connecter, fermer l'app complètement, puis la relancer", 'attendu': "Le nom d'utilisateur est prérempli et la case « Se souvenir de moi » est cochée ; le bouton Connexion reste désactivé car le mot de passe n'est jamais prérempli."}, {'a_tester': "Après une connexion mémorisée, se déconnecter, décocher « Se souvenir de moi », se reconnecter, fermer et relancer l'app", 'attendu': "L'ancien nom mémorisé reste prérempli : décocher la case n'efface pas le nom déjà enregistré, le code n'écrit le nom que lorsque la case est cochée."}], 'titre': '1. Démarrage et connexion'}, {'lignes': [{'a_tester': "Se connecter avec les données d'exemple et observer la page Films sans toucher aux filtres", 'attendu': 'Le compteur affiche « 12 film(s) », 6 cartes sont visibles (6 par page par défaut), triées par année décroissante : Dune (2021) est la première carte, suivi de Parasite, Intouchables, Inception, Amélie et Le Seigneur des anneaux.'}, {'a_tester': 'Saisir « matrix » en minuscules dans la recherche de la page Films', 'attendu': 'Seul Matrix reste affiché et le compteur passe à « 1 film(s) » : la recherche ignore la casse et filtre à chaque frappe.'}, {'a_tester': 'Saisir « amelie » sans accent dans la recherche, puis corriger en « amélie »', 'attendu': '« amelie » ne donne aucun résultat (les accents comptent dans la comparaison) ; « amélie » affiche Amélie.'}, {'a_tester': 'Saisir « nolan » dans la recherche de la page Films', 'attendu': 'Inception est affiché : la recherche couvre aussi le réalisateur, pas seulement le titre.'}, {'a_tester': 'Saisir « Omar Sy » dans la recherche de la page Films', 'attendu': "Intouchables est affiché : la recherche couvre aussi les acteurs (étiquettes), même s'ils ne sont pas montrés sur les cartes."}, {'a_tester': 'Saisir « zzzz » dans la recherche, constater le résultat, puis effacer complètement la recherche', 'attendu': 'Avec « zzzz » : aucune carte, le message « Aucun film trouvé. », compteur « 0 film(s) » et pagination vide. Après effacement : les 12 films reviennent, à la page 1.'}, {'a_tester': 'Taper « Par » dans la recherche de la page Films et choisir la suggestion « Parasite » dans la liste proposée', 'attendu': 'Les suggestions proposent les titres des films ; le choix de « Parasite » remplit la recherche et ne laisse que Parasite affiché.'}, {'a_tester': 'Cliquer sur le segment « Vus », puis sur le segment « À voir »', 'attendu': 'Segment Vus : compteur « 9 film(s) », uniquement des films vus. Segment À voir : compteur « 3 film(s) » (Titanic, Parasite, Le Silence des agneaux).'}, {'a_tester': 'Cliquer sur « Vus » dans le menu de gauche, puis sur « Films » dans le menu', 'attendu': 'Le menu Vus arrive sur la liste avec le segment « Vus » déjà sélectionné ; le menu Films ramène le segment « Tous » sélectionné.'}, {'a_tester': 'Cliquer sur le chip genre « Crime », puis ouvrir les filtres avancés et choisir « Comédie » dans le ComboBox Genre', 'attendu': 'Chip Crime : 2 films (Pulp Fiction, Le Parrain), chip surligné et ComboBox Genre synchronisé sur Crime. ComboBox Comédie : 1 film (Amélie Poulain) et le chip Comédie devient le chip surligné ; Intouchables est passé au genre hybride « Drame; comédie » en v57 — un seul état de genre partagé.'}, {'a_tester': "Cliquer sur l'en-tête « Filtres avancés », cocher « Vus seulement », puis refermer les filtres avancés", 'attendu': 'Le panneau déploie les 4 filtres (Genre, Sortis après le, Note, Vus seulement) ; une fois refermé, le filtre « Vus seulement » reste appliqué (9 films) même si le panneau est masqué.'}, {'a_tester': 'Dans les filtres avancés, régler « Sortis après le » au 2010-01-01, puis au 2021-10-22', 'attendu': 'Au 2010-01-01 : 4 films (Inception, Intouchables, Parasite, Dune). Au 2021-10-22 : Dune seul reste, car un film sorti le jour même est inclus (seuls les films antérieurs à la date sont exclus).'}, {'a_tester': 'Dans les filtres avancés, monter la pastille gauche du curseur Note à 4,5', 'attendu': "L'étiquette du curseur affiche « 4,5 – 5,0 » et 7 films restent (notes de 4,5 ou 5) ; la liste se refiltre en direct pendant le glissement et revient à la page 1."}, {'a_tester': 'Cocher « Vus seulement » dans les filtres avancés pendant que le segment « À voir » est actif', 'attendu': 'Aucun film ne passe les deux conditions à la fois : message « Aucun film trouvé. », compteur « 0 film(s) », pagination vide.'}, {'a_tester': 'Cliquer sur la page 2 de la pagination sous les cartes', 'attendu': "Les 6 autres films s'affichent dans l'ordre d'année décroissante (Matrix, Titanic, Toy Story, Pulp Fiction, Le Silence des agneaux, Le Parrain) et le compteur reste « 12 film(s) »."}, {'a_tester': "Avec le segment « Vus » actif, décocher l'interrupteur « Vu » sur la carte Dune", 'attendu': "La sauvegarde est immédiate : la pastille du menu Vus passe de 9 à 8, mais la carte Dune reste affichée jusqu'au prochain rafraîchissement ; en changeant de segment puis en revenant, elle a disparu de Vus."}, {'a_tester': 'Changer la note en étoiles directement sur la carte Titanic (par exemple 5 étoiles), puis ouvrir sa fiche avec Détails', 'attendu': 'La fiche montre la nouvelle note : le changement sur la carte est sauvegardé immédiatement, sans que la carte bouge pendant le clic sur les étoiles ; les demi-étoiles sont conservées (4,5 reste 4,5).'}, {'a_tester': 'Depuis la page Statistiques, saisir « dune » dans la recherche globale de la barre latérale', 'attendu': "L'app bascule sur la page Films (menu Films synchronisé, segment Tous), le texte « dune » est repris dans la recherche de la page et seul Dune est affiché."}], 'titre': '2. Liste des films'}, {'lignes': [{'a_tester': 'Cliquer sur « Nouveau film » dans la page Films', 'attendu': "La fiche s'ouvre avec le titre de page « Nouveau film », genre Drame, durée 90, note 0, case Vu décochée, date de sortie du jour, acteurs et critique vides ; le bouton Supprimer est absent et aucune pastille « * » n'apparaît sur Sauvegarder."}, {'a_tester': 'Ouvrir la fiche du Parrain avec le bouton Détails de sa carte', 'attendu': 'Le titre de page est « Modifier le film », tous les champs montrent les valeurs du film (Crime, Francis Ford Coppola, Marlon Brando et Al Pacino, note 5, Vu coché, 1972-03-24, 175 minutes, critique Markdown) et le bouton Supprimer est visible, sans pastille « * » au chargement.'}, {'a_tester': 'Dans une fiche ouverte, ajouter une lettre au titre du film', 'attendu': "Une pastille « * » rouge apparaît sur le bouton Sauvegarder dès la première modification ; elle n'apparaît jamais au simple chargement de la fiche."}, {'a_tester': 'Effacer complètement le titre (puis essayer avec uniquement des espaces) et cliquer sur Sauvegarder', 'attendu': "Un toast d'erreur rouge « Le titre est requis. » s'affiche, le focus revient dans le champ Titre, la fiche reste ouverte et le film n'est pas modifié dans la liste."}, {'a_tester': 'Saisir un titre avec des espaces au début et à la fin (par exemple «  Mon film  »), sauvegarder, puis rouvrir la fiche', 'attendu': 'Le titre rouvert est « Mon film » sans les espaces de bord : le titre et le réalisateur sont nettoyés (trim) à la sauvegarde.'}, {'a_tester': 'Saisir un titre très long (environ 200 caractères), sauvegarder, puis rouvrir la fiche', 'attendu': 'La sauvegarde est acceptée (aucune longueur maximale dans le code) et le titre complet est retrouvé à la réouverture.'}, {'a_tester': 'Changer le genre dans le ComboBox Genre (par exemple Thriller), sauvegarder, puis filtrer la liste par le chip Thriller', 'attendu': 'La pastille « * » apparaît au changement ; après sauvegarde, la carte affiche le nouveau genre et le film est retrouvé par le filtre du genre choisi parmi les 9 genres fixes.'}, {'a_tester': 'Dans le champ Réalisateur, taper « Nol » et choisir la suggestion proposée', 'attendu': 'Les suggestions proposent les réalisateurs distincts des films existants ; choisir « Christopher Nolan » remplit le champ avec ce nom.'}, {'a_tester': 'Saisir un réalisateur inconnu en texte libre (par exemple « Réalisatrice Test »), sauvegarder, puis le chercher dans la recherche de la liste', 'attendu': 'Le texte libre est accepté sans sélection forcée ; après sauvegarde, la recherche par ce nom retrouve le film et le nom apparaît ensuite dans les suggestions du champ Réalisateur.'}, {'a_tester': 'Effacer le réalisateur et sauvegarder', 'attendu': 'La sauvegarde est acceptée : seul le titre est obligatoire, le réalisateur peut rester vide.'}, {'a_tester': 'Ajouter un acteur dans le champ Acteurs (étiquettes), sauvegarder, rouvrir la fiche, puis chercher cet acteur dans la liste', 'attendu': "La pastille « * » apparaît à l'ajout ; l'acteur est conservé à la réouverture et la recherche de la liste retrouve le film par cet acteur."}, {'a_tester': 'Retirer un acteur du champ Acteurs, sauvegarder, puis rouvrir la fiche', 'attendu': "L'acteur retiré a disparu de la fiche et la recherche par son nom ne retrouve plus le film (sauf s'il joue dans un autre)."}, {'a_tester': "Dans la critique, taper un titre Markdown « ## Mon avis », du gras « **excellent** » et une liste « - point », puis regarder l'aperçu", 'attendu': "L'aperçu Markdown rend le titre, le gras et la liste formatés ; la barre d'outils de l'éditeur est visible au-dessus du champ."}, {'a_tester': "Dans l'aperçu de la critique, cliquer sur un bloc rendu, modifier sa source, annuler avec Échap, puis recommencer et confirmer avec Ctrl+Entrée", 'attendu': "Le clic ouvre l'édition de la source Markdown du bloc ; Échap annule sans changer le texte, Ctrl+Entrée (ou un clic ailleurs) confirme la modification dans le bloc."}, {'a_tester': "Taper plusieurs mots dans la critique en observant la barre de statut de l'éditeur", 'attendu': 'Les compteurs de mots et de caractères de la critique se mettent à jour en direct pendant la frappe.'}, {'a_tester': 'Sur un nouveau film au titre vide, utiliser le sélecteur de fichier sous la fiche pour importer un fichier .txt contenant du texte', 'attendu': "Le contenu du fichier remplace la critique, le titre prend le nom du fichier sans l'extension .txt, un toast de succès « Fichier importé : nom.txt » s'affiche et la pastille « * » marque la fiche modifiée."}, {'a_tester': 'Sur une fiche dont le titre est déjà rempli, importer un autre fichier .txt', 'attendu': 'La critique est remplacée par le contenu du fichier, mais le titre déjà rempli ne change pas.'}, {'a_tester': "Ouvrir le dialogue d'import de synopsis et l'annuler", 'attendu': "Rien ne change : critique et titre intacts, aucun toast (l'annulation du dialogue est silencieuse)."}, {'a_tester': "Cliquer la note à 4,5 étoiles, puis à 5 étoiles, puis à 0 étoile, en lisant l'étiquette au-dessus des étoiles", 'attendu': "L'étiquette suit en direct : « Note : 4,5 / 5 », puis « Note : 5 / 5 », puis « Note : 0 / 5 » (format selon la culture du système) ; les demi-étoiles sont acceptées et la pastille « * » apparaît."}, {'a_tester': "Cocher la case « Vu » d'un film non vu (par exemple Titanic) et sauvegarder", 'attendu': 'La pastille du menu Vus augmente de 1, le film apparaît dans le segment Vus et les statistiques le comptent comme vu.'}, {'a_tester': 'Ouvrir la fiche du Parrain et déployer le calendrier de la date de sortie', 'attendu': "Le calendrier s'ouvre sur mars 1972, le mois de la date du film, et non sur le mois courant : l'affichage du calendrier suit la date sélectionnée."}, {'a_tester': 'Effacer la date de sortie, sauvegarder, puis rouvrir la fiche et regarder la carte dans la liste', 'attendu': "La date effacée est remplacée par la date du jour à la sauvegarde, et l'année affichée sur la carte devient l'année courante (l'année suit toujours la date de sortie)."}, {'a_tester': 'Régler la date de sortie au 1900-01-01, sauvegarder, puis regarder la carte', 'attendu': "La date ancienne est acceptée (aucune borne dans le code) et la carte affiche l'année 1900."}, {'a_tester': 'Régler la date de sortie à une date future (par exemple 2030-01-01) et sauvegarder', 'attendu': 'La date future est acceptée et la carte affiche 2030 ; ce film devient aussi la date de référence des périodes Semaine/Mois des statistiques.'}, {'a_tester': 'Saisir 150 dans la durée (minutes), sauvegarder, puis rouvrir la fiche', 'attendu': 'La durée rouverte vaut exactement 150, affichée en entier sans décimale (aller-retour du binding double vers entier à valider).'}, {'a_tester': 'Essayer de saisir 601, puis -5, puis 0 dans la durée, en sauvegardant à chaque fois', 'attendu': "La durée est bornée entre 0 et 600 : 601 devient 600, -5 devient 0, et 0 est accepté tel quel ; aucune valeur hors bornes n'est sauvegardée."}, {'a_tester': 'Modifier le titre et ajouter un acteur, puis cliquer sur Retour sans sauvegarder, et rouvrir la fiche', 'attendu': 'Retour abandonne la copie de travail sans confirmation et sans toast : la liste et la fiche rouverte montrent les valeurs originales, acteurs compris.'}, {'a_tester': 'Faire une modification valide et cliquer sur Sauvegarder', 'attendu': "La zone « Sauvegarde en cours... » avec barre indéterminée apparaît brièvement et les trois boutons se désactivent pendant l'écriture ; ensuite retour à la liste, toast de succès « Film sauvegardé. », pastille « * » retirée et carte à jour."}, {'a_tester': 'Sur un nouveau film valide, double-cliquer rapidement sur Sauvegarder', 'attendu': 'Un seul film est ajouté à la liste : le bouton se désactive dès la première sauvegarde et les clics suivants sont ignorés.'}, {'a_tester': "Ouvrir la fiche d'un film existant et cliquer sur Supprimer", 'attendu': 'Le film est supprimé immédiatement, sans aucune demande de confirmation : retour à la liste, toast de succès « Film supprimé. », pastille du menu Vus et statistiques recalculées.'}], 'titre': '3. Fiche film'}, {'lignes': [{'a_tester': 'Réinitialiser les données (Paramètres), ouvrir Statistiques et laisser la période sur « Tout »', 'attendu': 'Films au total 12, Vus 9, jauge circulaire à 75 % avec le texte « 75 % de films vus », note moyenne 4,3 (moyenne des 12 notes semées, format culture système).'}, {'a_tester': 'Cliquer sur le segment de période « Semaine »', 'attendu': 'Total 1, Vus 1, jauge 100 %, note moyenne 4,0 : seule la fenêtre des 7 jours avant la date de sortie la plus récente (Dune, 2021-10-22) compte, donc Dune seul.'}, {'a_tester': 'Cliquer sur le segment de période « Mois »', 'attendu': 'Total 1, Vus 1, jauge 100 %, note moyenne 4,0 : avec les données semées, Mois donne le même résultat que Semaine (seul Dune tombe dans le mois avant la date maximale).'}, {'a_tester': "Ouvrir l'onglet « Par genre » avec la période « Tout »", 'attendu': '9 sections de genre triées par nom, chacune avec une barre en pourcentage de la période et un compteur : Science-fiction 3 film(s), Crime 2, Animation 1, Comédie 1, Drame 1, Drame; comédie 1, Fantastique 1, Romance 1, Thriller 1 (somme 12).'}, {'a_tester': "Régler la période sur « Semaine », puis ouvrir l'onglet « Par genre »", 'attendu': "Une seule section Science-fiction, 1 film(s), barre à 100 % : l'onglet par genre suit la même période que la vue d'ensemble."}, {'a_tester': 'Ajouter un film vu, note 5, genre Drame, date de sortie 2020-01-01, puis ouvrir Statistiques en période « Tout »', 'attendu': "Total 13, Vus 10, jauge 77 %, note moyenne 4,3 ; dans l'onglet Par genre, Drame passe à 2 film(s) ; la période Semaine reste inchangée (Dune seul)."}, {'a_tester': 'Modifier la note de Dune de 4 à 2 dans sa fiche, sauvegarder, puis ouvrir Statistiques', 'attendu': 'En période Tout, la note moyenne passe à 4,1 ; en période Semaine, elle affiche 2,0 (Dune est le seul film de la fenêtre).'}, {'a_tester': 'Supprimer Toy Story (seul film Animation) depuis sa fiche, puis ouvrir Statistiques', 'attendu': "Total 11, Vus 8, jauge 73 % ; la section Animation a complètement disparu de l'onglet Par genre."}, {'a_tester': "Basculer l'interrupteur « Vu » de Titanic sur sa carte, puis ouvrir Statistiques", 'attendu': "Le compteur Vus et la jauge ont augmenté d'un film vu (les statistiques se recalculent à chaque ouverture de la page)."}, {'a_tester': 'Supprimer tous les films un par un, puis ouvrir Statistiques', 'attendu': "Total 0, Vus 0, jauge 0 %, note moyenne 0,0 sans plantage ; l'onglet Par genre affiche « Aucun film trouvé. » au lieu des barres."}, {'a_tester': "Glisser le curseur « Taille de police » de l'aperçu des Statistiques jusqu'à 28, fermer l'app, la relancer et revenir aux Statistiques", 'attendu': "Le texte d'aperçu grandit en direct pendant le glissement (curseur 10 à 28), mais au redémarrage la taille revient à celle des Paramètres : ce curseur d'aperçu n'est pas sauvegardé."}, {'a_tester': "Régler l'« Heure de séance » à 20:30, redémarrer l'app, revenir aux Statistiques, puis effacer le champ de l'heure", 'attendu': "L'heure 20:30 est conservée après redémarrage (sauvegarde immédiate à chaque changement) ; effacer le champ repose automatiquement l'heure enregistrée, le champ ne peut pas rester vide."}], 'titre': '4. Statistiques'}, {'lignes': [{'a_tester': "Activer l'interrupteur « Thème sombre », parcourir Films, Fiche, Statistiques et Paramètres, puis le désactiver", 'attendu': "Toute l'interface bascule en sombre (fond, cartes, champs, menus) en restant lisible, puis revient en clair à la désactivation ; l'application du thème est immédiate."}, {'a_tester': "Activer le thème sombre, fermer complètement l'app, puis la relancer", 'attendu': "La fenêtre de connexion elle-même s'ouvre déjà en thème sombre : le thème enregistré est appliqué dès le démarrage."}, {'a_tester': 'Choisir « English » dans le ComboBox Langue, puis parcourir le menu, la liste, une fiche, les statistiques et les paramètres', 'attendu': "Tout le texte de l'interface bascule en anglais : Movies / Watched / Statistics / Settings, titres de pages, boutons, étiquettes de champs, compteurs et messages."}, {'a_tester': 'En mode English, vérifier les segments de la liste (All / Watched / To watch), les périodes des statistiques (Week / Month / All), puis sauvegarder un film', 'attendu': "Les segments et périodes sont en anglais et le toast de sauvegarde s'affiche en anglais (« Movie saved. ») : les textes posés en code suivent aussi la langue."}, {'a_tester': 'En mode English, regarder les chips genre, le ComboBox Genre et le genre dans une fiche', 'attendu': 'Les noms de genres restent en français (Comédie, Fantastique, Science-fiction...) car ce sont des valeurs de données ; seul le sentinel « Tous » devient « All ».'}, {'a_tester': "En mode English, survoler les boutons de la barre d'outils de la critique dans une fiche et ouvrir le sélecteur d'import de synopsis", 'attendu': "Les infobulles et le statut de l'éditeur de critique sont en anglais et le bouton du sélecteur dit « Browse... » ; le libellé de filtre « Fichiers texte (*.txt) » reste en français (limite documentée, le filtre explicite appartient à l'app)."}, {'a_tester': "Passer en English, fermer complètement l'app, puis la relancer", 'attendu': "La fenêtre de connexion s'affiche en anglais (« Sign in », « User name », « Password ») et toute l'app reste en anglais : la langue est persistée."}, {'a_tester': "Ouvrir le sélecteur « Couleur d'accent », choisir un rouge vif et confirmer le choix", 'attendu': "Les éléments d'accent deviennent rouges partout : boutons principaux, segment et chip sélectionnés, pastille du menu Vus, étoiles remplies, curseurs et jauge des statistiques (thème personnalisé = base + accent)."}, {'a_tester': "Ouvrir le sélecteur d'accent, glisser les curseurs vers une autre couleur sans confirmer, puis annuler avec Échap et redémarrer l'app", 'attendu': "Pendant le glissement, le thème suit la couleur en aperçu direct ; Échap referme et restaure le thème enregistré, et après redémarrage c'est toujours l'ancien accent (l'aperçu n'est jamais sauvegardé)."}, {'a_tester': "Effacer la couleur d'accent dans le sélecteur (état « aucune couleur ») et confirmer", 'attendu': "L'accent personnalisé disparaît et l'accent du thème de base (clair ou sombre) revient partout ; le sélecteur montre l'état vide plutôt qu'une couleur inventée."}, {'a_tester': 'Avec un accent personnalisé confirmé, activer puis désactiver le thème sombre', 'attendu': "La base passe en sombre puis en clair, mais la couleur d'accent choisie reste exactement la même dans les deux cas."}, {'a_tester': "Régler la « Taille de police » des Paramètres à 20, ouvrir une fiche, puis redémarrer l'app et rouvrir une fiche", 'attendu': "Le texte de la critique s'affiche en taille 20 (éditeur et aperçu) alors que le reste de l'interface ne change pas ; la valeur 20 est conservée après redémarrage (curseur borné de 10 à 24)."}, {'a_tester': "Régler « Films par page » à 24, regarder la liste, puis le régler à 1 et redémarrer l'app", 'attendu': "À 24 : les 12 films tiennent sur une seule page sans pagination utile. À 1 : 12 pages d'une carte. La valeur choisie est conservée après redémarrage."}, {'a_tester': "Choisir le tri par défaut « Titre », regarder la liste, puis choisir « Note » et redémarrer l'app", 'attendu': "Tri Titre : ordre alphabétique croissant (Amélie en premier). Tri Note : notes décroissantes d'abord (les 5 étoiles en tête, départagées par titre). Le tri choisi est conservé après redémarrage."}, {'a_tester': "Désactiver l'interrupteur « Notifications », puis sauvegarder un film depuis sa fiche", 'attendu': "Le toast « Film sauvegardé. » apparaît quand même : le réglage Notifications est sauvegardé mais aucun code de l'app ne le lit, il n'a donc aucun effet visible (comportement réel à confirmer)."}, {'a_tester': 'Cliquer sur « Changer le mot de passe » avec le champ vide, puis saisir un mot de passe et recliquer, puis se déconnecter et se reconnecter avec un autre mot de passe', 'attendu': "Champ vide : toast d'erreur « Entre un nouveau mot de passe. » et focus dans le champ. Champ rempli : toast de succès « Mot de passe changé. » et champ vidé ; la reconnexion avec n'importe quel mot de passe non vide reste acceptée (le mot de passe n'est stocké nulle part, démo)."}, {'a_tester': "Utiliser le sélecteur d'export des Paramètres pour enregistrer un fichier JSON, l'ouvrir dans un éditeur de texte, puis recommencer un export et annuler le dialogue", 'attendu': "Le fichier créé contient le tableau JSON des films seuls (12 films avec leurs champs, sans les paramètres) et un toast de succès affiche le chemin complet exporté ; l'annulation du dialogue ne crée aucun fichier et n'affiche aucun toast."}, {'a_tester': 'Ajouter un film de test, puis cliquer sur « Réinitialiser les données »', 'attendu': "Sans aucune demande de confirmation, les 12 films d'exemple reviennent (le film ajouté a disparu), la pastille Vus revient à 9 et un toast « Données réinitialisées. » s'affiche ; les paramètres (thème, langue, accent, tri...) sont conservés."}, {'a_tester': "Ouvrir la page Paramètres, n'y toucher à rien, fermer l'app et la relancer", 'attendu': "Aucune valeur n'a changé (thème, accent, langue, police, tri identiques) : le simple affichage de la page ne déclenche aucune sauvegarde en cascade."}], 'titre': '5. Paramètres'}, {'lignes': [{'a_tester': 'Ouvrir une fiche film et faire rouler la molette de la souris sur la zone de contenu de droite', 'attendu': 'La page défile verticalement dans la zone de contenu ; la barre latérale de navigation, elle, ne défile pas.'}, {'a_tester': "Placer la souris sur la critique (éditeur Markdown) d'une fiche au texte long et faire rouler la molette, jusqu'au bout du texte", 'attendu': "La critique défile d'abord dans son propre éditeur ; arrivée au bout de son texte, la molette relaie le défilement à la page — aucun code de molette dans l'app, l'arbitrage vient de la librairie."}, {'a_tester': 'Réduire la fenêtre principale en largeur et en hauteur, puis faire défiler le contenu de la liste des films', 'attendu': 'Les cartes se réorganisent en moins de colonnes (panneau enroulable) et tout le contenu reste accessible par le défilement vertical, sans contrôle coupé ni inaccessible.'}, {'a_tester': 'Maximiser la fenêtre principale sur la page Films', 'attendu': 'Plus de cartes tiennent par ligne, la barre latérale garde sa largeur fixe de 240 et la zone de contenu occupe le reste sans zone morte.'}, {'a_tester': "À la fenêtre de connexion, naviguer uniquement au clavier : Tab pour passer d'un champ à l'autre, saisir nom et mot de passe, puis Entrée", 'attendu': "Tab parcourt nom, mot de passe, case « Se souvenir de moi » et bouton Connexion dans l'ordre visuel ; Entrée dans un champ lance la connexion."}, {'a_tester': 'Dans une fiche film, parcourir tous les champs avec Tab et cocher la case « Vu » avec Espace, sans toucher la souris', 'attendu': "Tab atteint chaque champ dans l'ordre visuel sans piège de focus, Espace bascule la case Vu et la pastille « * » apparaît sur Sauvegarder."}, {'a_tester': 'Dans les filtres avancés, donner le focus au curseur de note et le régler avec les flèches du clavier', 'attendu': 'Les flèches déplacent les pastilles par pas de 0,5 et la liste se refiltre en direct, comme avec la souris.'}, {'a_tester': "Ouvrir tour à tour le ComboBox Genre, le calendrier de la date de sortie et le sélecteur de couleur d'accent, en refermant chacun avec Échap", 'attendu': "Échap referme chaque liste ou popup sans appliquer de changement : genre, date et accent enregistré restent inchangés (l'aperçu de couleur est effacé)."}, {'a_tester': 'Sauvegarder un film et observer le toast, puis déclencher deux actions à toast en succession rapide', 'attendu': "Le toast de succès vert apparaît en bas à gauche et disparaît tout seul après environ 4 secondes ; deux toasts rapprochés s'empilent dans le même coin, décalés l'un au-dessus de l'autre (empilement v57, section 7)."}, {'a_tester': "Cliquer sur Déconnexion, puis se reconnecter avec un autre nom d'utilisateur", 'attendu': 'La fenêtre de connexion réapparaît, les données sont intactes ; après reconnexion, la barre latérale affiche « Connecté : » suivi du nouveau nom et le toast de bienvenue utilise ce nom.'}, {'a_tester': "Fermer complètement l'app après plusieurs modifications (film ajouté, thème sombre, langue English), puis la relancer", 'attendu': "L'app redémarre toujours sur la fenêtre de connexion (la session n'est pas persistée), mais les films, le thème et la langue modifiés sont retrouvés tels quels (donnees.json)."}, {'a_tester': 'Taper rapidement dans la recherche de la liste tout en glissant le curseur de note des filtres avancés', 'attendu': "La liste suit la frappe et le glissement en direct, sans gel ni saccade visible avec les 12 films d'exemple."}], 'titre': '6. Transversal'}, {'titre': '7. Nouveautés v57', 'lignes': [{'a_tester': "Dans la fiche d'un film, activer l'aperçu Markdown de la critique, cliquer dans un bloc pour l'éditer, puis couper l'interrupteur « Édition par bloc » et cliquer à nouveau dans un bloc", 'attendu': "Interrupteur actif : le clic ouvre l'éditeur du bloc. Interrupteur coupé : aucun éditeur ne s'ouvre, l'aperçu reste en lecture seule et le texte de la critique ne change pas (MarkdownBlockEditingEnabled v57)."}, {'a_tester': "Basculer la langue de l'app en English, ouvrir Paramètres et ouvrir le sélecteur de couleur d'accent ; répéter en Français", 'attendu': "Les textes du sélecteur de couleur suivent la langue de l'app : « No color »/« Copy » et lettres R/G/B en anglais, « Aucune couleur »/« Copier » et R/V/B en français (UiLanguage du ColorPicker, v57)."}, {'a_tester': "Dans Paramètres, saisir l'heure de rappel « 14h30 », sauvegarder, puis essayer « 25:00 », « 24:00 » et « -01:00 »", 'attendu': "« 14h30 » est accepté et relu 14:30 ; les trois autres saisies sont rejetées : l'heure précédente est gardée et réaffichée (rejet hors journée v57)."}, {'a_tester': 'Dans les filtres avancés, saisir la note minimale « 1 000 » puis « 9,99 » (culture française)', 'attendu': "« 1 000 » est lu 1000 puis borné à 5 (séparateurs de milliers v57) ; « 9,99 » est lu 9.99 puis borné à 5 : aucune saisie n'est rejetée comme avant."}, {'a_tester': 'Dans une fiche, saisir la date de sortie « 18/11/2026 14:30 » et sauvegarder', 'attendu': "La date est acceptée et reluée 18/11/2026 : l'heure est abandonnée au commit, SelectedDate reste à minuit (v57)."}, {'a_tester': "Dans la critique d'un film, écrire « [site](javascript:alert(1)) », « [notes](notes.md) » et « [vrai](https://example.com) », puis activer l'aperçu Markdown", 'attendu': 'Seul le lien https est cliquable ; javascript: et le relatif notes.md restent du texte brut visible, source préservée (liste blanche v57).'}, {'a_tester': "Dans la critique, écrire « Bonjour ! Ça va ? » avec des espaces insécables avant la ponctuation, taper quelques caractères, puis coller le même texte depuis l'extérieur et faire Ctrl+Z", 'attendu': "Le compteur affiche 5 mots (insécables = séparateurs, v57) ; après le collage du texte identique, Ctrl+Z annule encore la frappe : l'historique n'est pas effacé par une pose externe identique (W10)."}, {'a_tester': "Dans la liste des films, cliquer le chip « Drame; comédie », puis ouvrir la fiche d'Intouchables et regarder les statistiques par genre", 'attendu': "Le chip filtre Intouchables seul et reste surligné ; le genre « Drame; comédie » est retrouvé tel quel dans le ComboBox de la fiche et dans les statistiques (échappement DataHelper v57 : le point-virgule du genre survit à l'aller-retour)."}, {'a_tester': 'Déclencher trois sauvegardes rapprochées pour faire apparaître trois toasts, puis fermer le premier avec son X', 'attendu': "Les trois toasts s'empilent décalés dans le coin bas-gauche sans se recouvrir ; fermer le premier fait redescendre les deux autres contre le coin (empilement v57)."}, {'a_tester': 'Dans les statistiques, vérifier les jauges avec des périodes extrêmes (Semaine, Mois, Tout) et regarder les barres par genre', 'attendu': 'Les jauges restent bornées entre 0 et 100 % en tout temps, aucun affichage impossible (coercition ProgressBar v57, invisible en usage normal).'}]}]

COUVERTURE = [{'controle': 'ButtonCustom', 'ou': 'Login (Connexion, Néon), barre latérale (Déconnexion), PageFilms (Nouveau film, chips genre avec IsSelected, Détails des cartes), Fiche (Sauvegarder avec Badge « * » et Néon, Supprimer, Retour), Paramètres (Changer le mot de passe, Réinitialiser les données)'}, {'controle': 'CheckBoxCustom', 'ou': 'Login (Se souvenir de moi), PageFilms filtres avancés (Vus seulement), Fiche (Vu)'}, {'controle': 'ToggleSwitchCustom', 'ou': 'Cartes de films PageFilms (Vu, sauvegarde immédiate), Paramètres (Thème sombre, Notifications)'}, {'controle': 'CardCustom', 'ou': 'Cartes de films de PageFilms (titre du film, genre · année, note, interrupteur Vu, bouton Détails)'}, {'controle': 'SliderCustom', 'ou': 'Statistiques (aperçu de taille de police 10–28, non sauvegardé), Paramètres (taille de police 10–24, sauvegardée)'}, {'controle': 'ListBoxCustom', 'ou': 'Navigation principale de MainWindow (Films, Vus, Statistiques, Paramètres) avec badge par item ItemBadgeTextPath affichant le nombre de films vus'}, {'controle': 'TextBoxCustom', 'ou': "Login (nom d'utilisateur), Fiche (titre du film)"}, {'controle': 'PasswordBoxCustom', 'ou': 'Paramètres (nouveau mot de passe)'}, {'controle': 'PasswordRevealCustom', 'ou': 'Login (mot de passe avec œil pour révéler/masquer)'}, {'controle': 'SearchBoxCustom', 'ou': 'Barre latérale de MainWindow (recherche globale), PageFilms (filtre vivant avec suggestions de titres)'}, {'controle': 'NumericUpDownCustom', 'ou': 'Fiche (durée en minutes, bornée 0–600), Paramètres (films par page, borné 1–24)'}, {'controle': 'ComboBoxCustom', 'ou': 'PageFilms filtres avancés (genre, par SelectedIndex), Fiche (genre du film), Paramètres (langue)'}, {'controle': 'RadioButtonCustom', 'ou': 'Paramètres (tri par défaut : Titre, Année, Note)'}, {'controle': 'ProgressBarCustom', 'ou': 'Fiche (barre indéterminée pendant la sauvegarde), Statistiques (barres de pourcentage par genre, générées en code)'}, {'controle': 'DatePickerCustom', 'ou': 'PageFilms filtres avancés (sortis après le), Fiche (date de sortie, calendrier qui suit la date)'}, {'controle': 'TabControlCustom', 'ou': "Statistiques (onglets Vue d'ensemble et Par genre)"}, {'controle': 'ExpanderCustom', 'ou': 'PageFilms (panneau Filtres avancés : genre, date, note, vus seulement)'}, {'controle': 'RatingCustom', 'ou': 'Cartes de films PageFilms (note modifiable en direct, demi-étoiles), Fiche (note du film avec étiquette)'}, {'controle': 'CircularProgressBarCustom', 'ou': 'Statistiques (jauge du pourcentage de films vus)'}, {'controle': 'FilePickerCustom', 'ou': "Fiche (import d'un synopsis .txt dans la critique), Paramètres (export JSON en mode Save)"}, {'controle': 'ColorPickerCustom', 'ou': "Paramètres (couleur d'accent, AllowEmpty, aperçu en direct et confirmation) ; UiLanguage suit la langue de l'app fr/en (v57)"}, {'controle': 'TimePickerCustom', 'ou': 'Statistiques (heure de séance, sauvegardée, jamais vide)'}, {'controle': 'TagBoxCustom', 'ou': 'Fiche (acteurs en étiquettes)'}, {'controle': 'ToastCustom', 'ou': 'ToastCustom.Show depuis Login (erreur champs vides, durée 0) et MainWindow (succès vert / erreur rouge, environ 4 s, coin bas-gauche) ; empilement automatique par coin quand plusieurs toasts coexistent (v57)'}, {'controle': 'AutoCompleteBoxCustom', 'ou': 'Fiche (réalisateur, suggestions des réalisateurs existants, texte libre accepté)'}, {'controle': 'SegmentedControlCustom', 'ou': 'PageFilms (Tous / Vus / À voir), Statistiques (période Semaine / Mois / Tout)'}, {'controle': 'ScrollViewerCustom', 'ou': 'Zone de contenu principale de MainWindow (défilement vertical des pages)'}, {'controle': 'RangeSliderCustom', 'ou': 'PageFilms filtres avancés (note minimale et maximale, 0 à 5 par pas de 0,5)'}, {'controle': 'PaginationCustom', 'ou': 'PageFilms (pagination des cartes de films)'}, {'controle': 'DividerCustom', 'ou': 'Barre latérale de MainWindow, Statistiques (séparateur Aperçu et séparateurs par genre générés en code), Paramètres'}, {'controle': 'RichTextBoxCustom', 'ou': "Fiche (critique en Markdown : barre d'outils, aperçu éditable par bloc, compteurs, UiLanguage fr/en) ; interrupteur « Édition par bloc » (MarkdownBlockEditingEnabled v57)"}]


# ---------------------------------------------------------------------------
# Construction du rapport
# ---------------------------------------------------------------------------

def _gabarit_probleme(doc, numero):
    doc.add_heading(f"Problème {numero} — (titre court)", level=3)
    tableau(doc, ["Élément", "Détail"], [
        ["Sévérité", "☐ Crash   ☐ Gel   ☐ Résultat faux   ☐ Visuel   ☐ Lent   ☐ Autre"],
        ["Où (section + N° de ligne)", ""],
        ["Étapes de reproduction", "1.\n2.\n3."],
        ["Résultat attendu", ""],
        ["Résultat obtenu", ""],
        ["Capture d'écran", "(coller l'image ici)"],
    ], largeurs_cm=[5.5, 12.9])



# --- v58 : section ajoutée (règle 11.8 : lignes des nouveautés) ---
SECTIONS.append({
    "titre": "8. Nouveautés v58",
    "lignes": [
        {"a_tester": "Ouvrir la fiche d'un film et observer la critique au démarrage, puis basculer Source/Aperçu",
         "attendu": "La critique démarre en aperçu Markdown rendu ; la bascule Source/Aperçu est visible dans la barre et reste visible en vue Source."},
        {"a_tester": "En vue Source de la critique, sélectionner un passage, ouvrir le surligneur, appliquer une pastille puis une 2e, fermer la palette",
         "attendu": "Le fond s'applique au passage ; la 2e pastille recolore le même passage ; à la fermeture, la sélection se réduit et la couleur se voit."},
        {"a_tester": "Sélectionner un passage, ouvrir la couleur de texte, bouger les curseurs R/V/B plusieurs fois, puis Échap dans la palette",
         "attendu": "Le même passage suit les curseurs ; Échap restaure la couleur qu'avait le passage à l'ouverture de la palette."},
        {"a_tester": "Rechercher un mot de la critique (bouton rechercher, Entrée pour la suivante), puis refaire la recherche en aperçu Markdown",
         "attendu": "La première occurrence est sélectionnée, Entrée avance ; en aperçu, la sélection se fait dans le texte rendu ; une occurrence hors écran est amenée à l'écran."},
        {"a_tester": "En aperçu, cliquer un paragraphe, taper une modification, passer « Édition par bloc » à faux pendant l'édition ; à faux, cliquer un bloc",
         "attendu": "Le clic ouvre l'éditeur du bloc ; le passage à faux confirme le texte tapé (pas perdu) ; à faux, le clic ne fait rien."},
        {"a_tester": "Observer la note de la fiche (étoiles, demi-étoile)",
         "attendu": "La partie remplie est rouge (IconColor = couleur d'erreur du thème), la partie vide reste grise."},
        {"a_tester": "Taper un genre hors liste (« Western ») dans le champ Genre, sauvegarder, rouvrir la fiche ; choisir ensuite un genre de la liste",
         "attendu": "Le genre tapé est conservé après sauvegarde ; le badge « * » apparaît dès la frappe ; le choix dans la liste fonctionne comme avant."},
        {"a_tester": "Taper un réalisateur avec des espaces en trop («  Jean   Dupont ») et fermer les suggestions",
         "attendu": "À la fermeture (DropDownClosed), le nom est normalisé en « Jean Dupont »."},
        {"a_tester": "Coller une colonne ou une grille Excel de noms d'acteurs dans le champ Acteurs (avec un doublon)",
         "attendu": "Un tag par cellule est créé ; le doublon refusé reste dans le champ pour correction."},
        {"a_tester": "Modifier la fiche et observer le badge « * » de Sauvegarder ; ouvrir le calendrier de la date de sortie",
         "attendu": "La pastille « * » est au coin bas-droit du bouton (Badge BottomRight) ; les coins du calendrier sont arrondis, aucun coin carré."},
        {"a_tester": "Sur la page Films, donner des crans de molette sur la liste et dans le dropdown du filtre Genre ; filtrer jusqu'à 0 résultat puis retirer le filtre",
         "attendu": "1 cran = un pas normal (pas la fin) ; dropdown ouvert : 1 cran = 3 items ; à 0 résultat la pagination disparaît, au retour elle repart à la page 1."},
        {"a_tester": "Survoler les items de navigation de la barre latérale ; marquer un film comme vu et revenir à la navigation",
         "attendu": "Le fond de survol suit le thème (ItemHoverBackground) ; la pastille du nombre de films vus se met à jour (ItemBadgeTextPath)."},
        {"a_tester": "Dans Paramètres, observer l'interrupteur Notifications et le basculer ; observer le curseur de police",
         "attendu": "Le libellé Notifications est à gauche, pastille ON à gauche (InvertOnOff) ; le curseur a piste et pastille arrondies (CornerRadius 6)."},
        {"a_tester": "Dans la couleur d'accent, taper « #80FF0000 » dans le champ hex, valider, bouger les curseurs R/V/B",
         "attendu": "Le hex 9 caractères est accepté ; l'accent devient rouge translucide et l'alpha survit aux curseurs."},
        {"a_tester": "Observer le champ Mot de passe de Paramètres (20 points malgré MaxLength 8), taper un caractère, effacer un caractère",
         "attendu": "La valeur posée en code (20 caractères) est affichée en entier ; la frappe n'ajoute rien, l'effacement fonctionne (précédent WPF, W14)."},
        {"a_tester": "Ouvrir Statistiques et observer la barre d'onglets, le séparateur « Aperçu » et le curseur de police",
         "attendu": "La barre d'onglets est transparente (fond de page visible), onglets arrondis ; séparateur et curseur arrondis."},
        {"a_tester": "À la connexion, taper un mot de passe de plus de 100 caractères, révéler avec l'œil, remasquer",
         "attendu": "Le champ défile sans s'élargir, les segments de force restent alignés ; révélation et remasquage sans perte."},
        {"a_tester": "Déclencher deux toasts rapprochés (deux sauvegardes) et redimensionner la fenêtre pendant qu'ils sont affichés",
         "attendu": "Les toasts s'empilent sans se recouvrir et restent stables au redimensionnement (pas de glitch)."},
    ],
})

# --- v59 : section ajoutée (règle 11.8 : lignes des nouveautés) ---
SECTIONS.append({
    "titre": "9. Nouveautés v59",
    "lignes": [
        {"a_tester": "Lancer MesFilms et parcourir tous les écrans (connexion, Films, fiche, Statistiques, Paramètres)",
         "attendu": "Tous les écrans s'affichent comme en v58 (templates XAML des 31 contrôles) : aucun contrôle manquant, aucun visuel cassé, défilement fluide."},
        {"a_tester": "À la connexion, taper un mot de passe, révéler avec l'œil, remasquer, puis se connecter",
         "attendu": "Révélation et masquage nets ; au masquage, aucun texte clair résiduel (champ interne vidé, annulation purgée) ; connexion normale (mot de passe aligné WPF v59)."},
        {"a_tester": "Dans Paramètres, changer le mot de passe puis le vider (Clear)",
         "attendu": "Le champ se vide complètement, aucun résidu ; le toast de succès s'affiche comme avant."},
        {"a_tester": "Dans la critique d'un film (vue Source), sélectionner un passage et cliquer le bouton surligneur une fois, puis une deuxième fois",
         "attendu": "Premier clic : fond jaune appliqué directement (bascule) ; deuxième clic : fond retiré. Aucune palette à ouvrir pour la couleur courante."},
        {"a_tester": "Cliquer la zone chevron du bouton surligneur, choisir une autre couleur, puis cliquer à l'extérieur de la palette ; rouvrir et annuler avec Échap",
         "attendu": "La palette s'ouvre depuis le chevron ; le clic extérieur la ferme ; Échap annule le choix (couleur d'ouverture restaurée) ; la pastille de la couleur déjà courante applique aussi."},
        {"a_tester": "Ouvrir le ComboBox Genre des filtres et la liste des films, comparer l'ordre affiché à l'ordre des données",
         "attendu": "L'ordre du dropdown et des listes suit l'ordre de la source (vue dédiée v59) ; filtrer dans un ComboBox ne modifie pas les autres listes."},
        {"a_tester": "Basculer le thème sombre puis revenir au clair, ouvrir la couleur d'accent et confirmer « aucune couleur »",
         "attendu": "La bascule de thème reste instantanée partout ; « aucune couleur » retire l'accent personnalisé et l'accent du thème de base revient."},
        {"a_tester": "Faire défiler une critique longue (vue Source puis aperçu) et regarder la barre de défilement",
         "attendu": "La barre suit l'accent du thème (pastille colorée), largeur 10, flèches haut/bas visibles et fonctionnelles — propriétés ScrollBar* du RichTextBox (nouveau v59)."},
        {"a_tester": "Coller du texte formaté (RTF) dans la critique, puis coller un gros texte",
         "attendu": "Le RTF colle avec sa mise en forme ; le gros texte colle sans gel (collage XAML bloqué par défaut, repli sûr — v59)."},
        {"a_tester": "Audit 2026-12-05 : regarder l'en-tête « Filtres avancés » de la page Films, puis ouvrir et refermer les filtres",
         "attendu": "L'en-tête « Filtres avancés » s'affiche dans le thème ; ouverture/fermeture normales, filtre « Vus seulement » toujours appliqué après fermeture."},
        {"a_tester": "Audit 2026-12-05 : molette sur la critique d'une fiche au texte long, puis Shift+molette sur une zone plus large que la fenêtre (fenêtre réduite)",
         "attendu": "La critique défile d'environ 3 lignes par cran (avant : presque rien) ; Shift+molette défile horizontalement là où une barre horizontale existe."},
        {"a_tester": "Décision 17 (v59) : sur la page Films, Tab jusqu'au filtre Genre (liste fermée), puis molette bas et molette haut ; cliquer ensuite dans la page et rouler encore",
         "attendu": "Focus dans le filtre : la molette change le genre (bas = suivant, haut = précédent, borné sans rebouclage) et la page ne défile pas ; focus ailleurs : la molette défile la page, le genre ne change pas (parité ComboBox WPF)."},
        {"a_tester": "Audit 2026-12-05 : sauvegarder un film et observer le bouton Sauvegarder pendant la sauvegarde, puis les toasts",
         "attendu": "Pendant la sauvegarde, le bouton est vraiment désactivé (estompé, non cliquable) avec son spinner ; les toasts fermés ne laissent aucun trou dans la mise en page."},
        {"a_tester": "Audit 2026-12-05 : naviguer au clavier (Tab) dans la page Films et les Statistiques",
         "attendu": "Tab ne s'arrête plus sur les cartes, barres de progression ni jauges (arrêts invisibles retirés) ; il parcourt les champs et boutons seulement."},
        {"a_tester": "Audit 2026-12-05 : basculer le thème sombre et regarder les textes des boutons, cartes et filtres",
         "attendu": "Tous les textes suivent le thème (plus de noir figé sur fond sombre) ; le chip genre sélectionné reste lisible (texte clair sur accent)."},
    ],
})

# Couvertures v58 précisées (mêmes 31 contrôles, usages nouveaux).
for _c in COUVERTURE:
    if _c["controle"] == "RatingCustom":
        _c["ou"] += " ; v58 : IconColor rouge (couleur d'erreur du thème) sur la note de la fiche"
    if _c["controle"] == "ToggleSwitchCustom":
        _c["ou"] += " ; v58 : InvertOnOff sur Notifications (Paramètres)"
    if _c["controle"] == "RichTextBoxCustom":
        _c["ou"] += " ; v58 : MarkdownPreview=True au démarrage, surlignage/couleur/recherche, clic d'édition de bloc"
    if _c["controle"] == "ListBoxCustom":
        _c["ou"] += " ; v58 : ItemHoverBackground du thème sur la navigation"
    if _c["controle"] == "ComboBoxCustom":
        _c["ou"] += " ; v58 : Text éditable TwoWay du genre (tapé ou choisi) ; v59 : molette fermé + focusé change le genre du filtre (décision 17)"
    if _c["controle"] == "AutoCompleteBoxCustom":
        _c["ou"] += " ; v58 : DropDownClosed normalise le réalisateur"
    if _c["controle"] == "TagBoxCustom":
        _c["ou"] += " ; v58 : collage Excel (un tag par cellule)"
    if _c["controle"] == "ButtonCustom":
        _c["ou"] += " ; v58 : badge « * » en BottomRight sur Sauvegarder"
    if _c["controle"] == "SliderCustom":
        _c["ou"] += " ; v58 : CornerRadius=6 (police, Paramètres et Statistiques)"
    if _c["controle"] == "TabControlCustom":
        _c["ou"] += " ; v58 : sans TabBackground (transparent par défaut), CornerRadius=12"
    if _c["controle"] == "DividerCustom":
        _c["ou"] += " ; v58 : CornerRadius=14 (Mot de passe, Aperçu)"
    if _c["controle"] == "ScrollViewerCustom":
        _c["ou"] += " ; v58 : CornerRadius=12 + bordure du thème sur le contenu principal"
    if _c["controle"] == "ColorPickerCustom":
        _c["ou"] += " ; v58 : hex #AARRGGBB et alpha préservé"
    if _c["controle"] == "PasswordBoxCustom":
        _c["ou"] += " ; v58 : MaxLength=8, mot de passe code de 20 caractères (W14)"
    if _c["controle"] == "PasswordRevealCustom":
        _c["ou"] += " ; v58 : frappe très longue à largeur fixe (connexion)"
    if _c["controle"] == "PaginationCustom":
        _c["ou"] += " ; v58 : TotalPages 0 → retour propre à la page 1 (W5)"
    if _c["controle"] == "ToastCustom":
        _c["ou"] += " ; v58 : empilement stable au redimensionnement"

def construire(chemin_sortie):
    doc = nouveau_document()
    aujourdhui = datetime.date.today().isoformat()
    titre(doc, "Rapport de test — MesFilms",
          f"CustomObjectWPF {VERSION_LIBRAIRIE} — projet de test TestApp/ — "
          f"généré le {aujourdhui}")
    tableau(doc, ["Champ", "À remplir"], [
        ["Version de la librairie testée", VERSION_LIBRAIRIE],
        ["Date du test", ""],
        ["Testeur", ""],
        ["Windows (version)", ""],
        ["Visual Studio (version)", ""],
        ["Commit testé (si connu)", ""],
    ], largeurs_cm=[5.5, 12.9])

    doc.add_heading("Comment remplir ce rapport", level=1)
    puce(doc, "Ouvre la solution principale CustomObject.slnx, définis MesFilms comme "
              "projet de démarrage (clic droit sur MesFilms → « Définir comme projet de "
              "démarrage »), puis F5.", "Lancement : ")
    puce(doc, "n'importe quel nom et n'importe quel mot de passe non vides sont acceptés.",
         "Connexion : ")
    puce(doc, "pour chaque ligne, coche un verdict : OK si le résultat obtenu correspond "
              "au résultat attendu, Problème sinon.", "Verdict : ")
    puce(doc, "décris ce que tu as vu (ce qui diffère de l'attendu). Les captures "
              "d'écran sont bienvenues : colle-les dans la section « Problèmes détaillés ».",
         "Notes : ")
    puce(doc, "surlignage (accumulé depuis le dernier rapport rempli, v57) : "
              "orange = à revoir (mot de passe, surligneur, aucune couleur — "
              "demandes et correctifs v59) ; jaune = nouveautés (sections 8 "
              "v58 et 9 v59, jamais validées) ; bleu = potentiellement "
              "affecté (templates XAML, popups, thèmes, molette, calendrier, "
              "empilement — chemins modifiés en v59).",
         "Surlignage : ")
    puce(doc, "à la fin, remplis le tableau récapitulatif (compte les OK et les Problèmes "
              "de chaque section).", "Récapitulatif : ")
    paragraphe(doc, REGLE_PERMANENTE, italique=True, taille=9.5)

    numero = 0
    comptes = []
    for section in SECTIONS:
        doc.add_heading(section["titre"], level=1)
        lignes = []
        for ligne in section["lignes"]:
            numero += 1
            lignes.append([str(numero), ligne["a_tester"], ligne["attendu"],
                           "☐ OK\n☐ Problème", ""])
        comptes.append((section["titre"], len(section["lignes"])))
        # Surlignage (demande de Samuel, 2026-12-02 ; v59) : orange
        # prime sur jaune, jaune prime sur bleu (accumulation v57).
        tableau(doc, ["N°", "À tester", "Résultat attendu", "Verdict", "Notes"],
                lignes, largeurs_cm=[0.9, 6.2, 6.2, 2.3, 2.8],
                couleurs=[_couleur_ligne_mf(l["a_tester"], section["titre"])
                          for l in section["lignes"]])

    doc.add_heading("Couverture des 31 contrôles", level=1)
    paragraphe(doc, "Chaque contrôle de la librairie apparaît dans MesFilms. "
                    "Verdict : le contrôle se comporte correctement là où il est utilisé.")
    lignes = [[c["controle"], c["ou"], "☐ OK\n☐ Problème", ""]
              for c in COUVERTURE]
    tableau(doc, ["Contrôle", "Où il apparaît dans MesFilms", "Verdict", "Notes"],
            lignes, largeurs_cm=[4.2, 8.6, 2.3, 3.3])

    doc.add_heading("Problèmes détaillés", level=1)
    paragraphe(doc, "Un bloc par problème rencontré (copie le gabarit au besoin). "
                    "Référence la ligne du rapport concernée (section + N°).")
    for n in range(1, 4):
        _gabarit_probleme(doc, n)

    doc.add_heading("Récapitulatif", level=1)
    lignes = [[titre_section, str(compte), "", ""] for titre_section, compte in comptes]
    lignes.append(["Couverture des 31 contrôles", str(len(COUVERTURE)), "", ""])
    lignes.append(["TOTAL", str(numero + len(COUVERTURE)), "", ""])
    tableau(doc, ["Section", "Lignes", "OK", "Problème"], lignes,
            largeurs_cm=[9.4, 3, 3, 3])
    paragraphe(doc, "Verdict global : ☐ Tout est OK   ☐ Problèmes mineurs   "
                    "☐ Problèmes bloquants")
    paragraphe(doc, "Commentaires généraux :", gras=True)
    paragraphe(doc, "(écrire ici)")

    pied_de_page(doc, f"Rapport de test — MesFilms — CustomObjectWPF {VERSION_LIBRAIRIE}")
    doc.save(chemin_sortie)
    return numero


def main():
    dossier = Path(__file__).resolve().parent
    sortie = dossier / "Rapport-de-test-MesFilms.docx"
    nb = construire(sortie)
    print(f"{sortie.name} généré : {nb} lignes de test, {len(COUVERTURE)} contrôles.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
