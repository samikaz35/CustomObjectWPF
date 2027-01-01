#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
verifier-livraison.py — vérification mécanique de livraison CustomObjectWPF.

Une seule commande exécute la partie mécanique de la checklist §17 du cahier
de règles et rend un verdict lisible : VERT (code de sortie 0) ou ROUGE
(code de sortie 1). Principe (Samuel, plan d'architecture point 8) :
« garder l'or, couper la cérémonie » — chaque contrôle ci-dessous attrape un
vrai défaut de livraison ; ce qui ne peut pas casser la livraison est listé
en AVERTISSEMENT, jamais en échec.

Usage :
    python verifier-livraison.py [--rapide] [--sans-build] [--sans-console]
                                 [--racine CHEMIN]

FRONTIÈRE DE CONFIANCE (audit 2027-01-01, PKG-11) : ce script BUILD
la solution de la racine visée et exécute le binaire désigné par
DOTNET_EXE. Le lancer sur un arbre non fiable = exécuter le code
MSBuild de cet arbre. À ne lancer que sur ce repo (ou un arbre de
même confiance), jamais sur un clone reçu d'ailleurs sans l'avoir lu.

Étapes (dans l'ordre) :
    1. Compilation — librairie sur les 5 cibles (net472, netcoreapp3.1-windows, net6/8/10-windows) puis
       solution complète. 0 erreur exigée. Les warnings distincts sont
       comptés et listés en avertissement (choix documenté : les warnings
       préexistants ne doivent pas bloquer une livraison ; un nouveau warning
       reste visible dans la liste, à trier par l'humain).
    2. Parse XAML — tous les .xaml du repo (hors bin/obj/.verif) bien formés.
    3. Balayage des ressources — StaticResource résolvables (dictionnaire
       local + Generic fusionné pour la librairie, + ressources App pour les
       applications), ordre lexical et placement template (dictionnaires
       Model et XAML d'application), clés en double par portée, clés string
       lues en C# retrouvables par le style de thème (TPL-13/16), BasedOn
       compatibles, ressources orphelines signalées, TargetName/ElementName
       existants, contrat PART_
       ([TemplatePart] == parties du template principal, GetTemplateChild
       dans le template principal, types concordants ; les parties de
       sous-templates sont des avertissements, précédent documenté des
       lots 1 à 4), TemplateBinding vers une DP du contrôle ou une propriété
       héritée de la liste explicite INHERITED, Generic.xaml fusionne le
       dictionnaire de chaque contrôle, aucun « Template = BuildTemplate() »
       triggers correctifs anti-échange de template pour les styles
       BasedOn un type natif à trigger d'échange (Slider, TabControl,
       ComboBox, ScrollBar — relevé dotnet/wpf Aero2+Fluent),
       conditions de DataTrigger de template/style en Self (jamais
       TemplatedParent ni AncestorType du type lui-même), aucun
       Binding TemplatedParent en valeur de setter de style de
       dictionnaire, ni méthode BuildTemplate principale dans Model (les sous-templates
       Build*Template restants sont des avertissements listés), aucune
       référence LanguageManager/LanguageStrings/LanguageResources dans
       CustomObject (vitrine).
    4. Parité UiLanguage — les tables FR/EN/DE/ES de StringTable (Common.cs)
       ont exactement les mêmes clés, sans doublon.
    5. Compteurs — DP, propriétés, événements, méthodes, TemplatePart,
       contrôles convertis, cartes vitrine (définition ci-dessous), scénarios
       harnais (doublons d'Id = échec), tests console. Comparaison aux
       nombres du README quand ils sont extractibles par regex : écart =
       AVERTISSEMENT (le README se met à jour à la livraison), jamais échec.
    6. Gabarit 0 écart — si un fichier *rapport-proprietes*.json existe sous
       le repo, son ensemble de propriétés est comparé à l'extraction API ;
       sinon étape SAUTÉE avec note explicite (pas un échec).
    7. BAML — chaque dictionnaire Model/*.xaml (+ Generic) a son .baml dans
       les DLL des cibles produites à l'étape 1.
    8. Encodages — librairie .cs/.xaml en CRLF sans BOM (.csproj : BOM toléré,
       fins de ligne en avertissement seulement), MainWindow.xaml.cs en LF,
       README.md et cahier en LF.
    12. Doc, template, README et logs (Samuel, 2026-12-20) — parité EN/FR
       des pages Markdown, bouton langue en tête, exemples copiables
       invalides (Theme*, préfixe custom:), badge/statut de version
       concordants avec Version.cs, liens internes, blocs répétés dans une
       page, Log/Updates de la version courante présents, template rapport
       vivant : couleurs comptées ligne par ligne (légende exclue, en-têtes
       de bilan exclus), zéro ligne mixte, en-têtes Commentaire avant les
       anciens commentaires, légende concordante avec les comptes réels,
       namespaces mc:Ignorable déclarés, paraId sans doublon.
    9. Console StressTest — build + exécution, bilan parsé (« N OK, M
       échec(s) ») ; échec si M > 0. Un premier passage en échec est relancé
       une fois (le test de performance Test_Data_GeantPerf a un seuil
       temporel sensible à la charge) ; échec seulement si le second passage
       échoue aussi, les deux sorties étant conservées.

Options :
    --rapide       étapes 1 à 5 seulement (build, parse, balayage, parité,
                   compteurs).
    --sans-build   saute l'étape 1 ; les étapes 7 et 9 (dépendantes du build)
                   sont sautées aussi, avec note.
    --sans-console saute l'étape 9.
    --racine       racine du repo (défaut : dossier de ce script).

Définitions reproductibles (étape 5) :
    - DP / propriétés / événements / méthodes / TemplatePart : extraction
      statique scopée au corps de la classe principale de chaque
      *Custom.cs (même méthode que baseline_api.py des lots 1 à 4, pour que
      les compteurs restent comparables d'une version à l'autre).
    - Contrôle converti : dictionnaire Model/<Contrôle>.xaml présent +
      DefaultStyleKey posé + aucune méthode BuildTemplate principale.
    - Cartes vitrine : éléments de CustomObject/MainWindow.xaml portant
      Style="{StaticResource CarteExemple}" (cartes d'exemple) ; les cartes
      d'accueil (CarteAccueil) sont imprimées à titre secondaire.

Environnement :
    - dotnet : variable DOTNET_EXE, sinon ~/.dotnet/dotnet, sinon PATH.
    - TMPDIR posé à ~/tmp quand ce dossier existe (Linux) ; sans effet
      sous Windows.
    - Aucun fichier source n'est modifié : les artefacts de build et les
      journaux vont dans .verif/ (dossier jetable, à exclure du suivi git).
      Le rapport complet de la dernière exécution est copié dans
      .verif/rapport-verification.txt.
    - Compatible Windows et Linux ; Python 3.8+ ; bibliothèque standard
      seulement.

Codes de sortie : 0 = VERT (avertissements permis), 1 = ROUGE (au moins un
échec), 2 = erreur d'usage (arguments).
"""

import argparse
import json
import os
import pathlib
import re
import shutil
import subprocess
import sys
import time
import traceback
import xml.etree.ElementTree as ET

# --------------------------------------------------------------------------
# Constantes
# --------------------------------------------------------------------------

X_NS = "{http://schemas.microsoft.com/winfx/2006/xaml}"
EXCLUDE_DIRS = {"bin", "obj", ".verif", ".git"}
# Dossier de rapports de Samuel : exclu des balayages généraux (il le modifie
# pendant les validations) ; seule la recherche du gabarit JSON de l'étape 6
# couvre tout le repo, comme demandé, et ne lit que le JSON machine.
RAPPORT_DIR = pathlib.Path("CustomObject") / "Rapport"

# Propriétés héritées acceptées pour TemplateBinding / Binding TemplatedParent,
# groupées par classe de base WPF. Liste explicite : un TemplateBinding vers
# un nom absent d'ici et des DP du contrôle est un échec (typo probable).
INHERITED = {
    # UIElement / FrameworkElement
    "IsEnabled", "IsHitTestVisible", "Opacity", "Visibility", "Cursor",
    "Focusable", "IsFocused", "IsKeyboardFocused", "IsKeyboardFocusWithin",
    "IsMouseOver", "IsMouseCaptured", "IsStylusOver", "ClipToBounds",
    "Width", "Height", "MinWidth", "MinHeight", "MaxWidth", "MaxHeight",
    "ActualWidth", "ActualHeight", "Margin", "HorizontalAlignment",
    "VerticalAlignment", "LayoutTransform", "RenderTransform",
    "RenderTransformOrigin", "FlowDirection", "Language", "Tag", "DataContext",
    "Style", "OverridesDefaultStyle", "FocusVisualStyle", "Clip",
    "SnapsToDevicePixels", "UseLayoutRounding", "ToolTip",
    # Control
    "Background", "BorderBrush", "BorderThickness", "Foreground",
    "FontFamily", "FontSize", "FontStyle", "FontWeight", "FontStretch",
    "Padding", "HorizontalContentAlignment", "VerticalContentAlignment",
    "IsTabStop", "TabIndex", "Template",
    # ContentControl / HeaderedContentControl
    "Content", "ContentTemplate", "ContentTemplateSelector",
    "ContentStringFormat", "HasContent", "Header", "HeaderTemplate",
    "HeaderTemplateSelector", "HeaderStringFormat", "HasHeader",
    # ButtonBase / ToggleButton / CheckBox
    "Command", "CommandParameter", "CommandTarget", "ClickMode", "IsPressed",
    "IsChecked", "IsThreeState",
    # TextBoxBase / TextBox
    "AcceptsReturn", "AcceptsTab", "HorizontalScrollBarVisibility",
    "VerticalScrollBarVisibility", "IsReadOnly", "IsReadOnlyCaretVisible",
    "IsUndoEnabled", "UndoLimit", "SelectionBrush", "SelectionOpacity",
    "SelectionTextBrush", "CaretBrush", "AutoWordSelection",
    "IsInactiveSelectionHighlightEnabled", "Text", "TextAlignment",
    "TextWrapping", "TextDecorations", "MinLines", "MaxLines", "MaxLength",
    "CharacterCasing", "SelectedText", "SelectionStart", "SelectionLength",
    "CaretIndex", "IsSelectionActive",
    # RangeBase / Slider
    "Value", "Minimum", "Maximum", "LargeChange", "SmallChange",
    "IsDirectionReversed", "Orientation", "IsSnapToTickEnabled",
    "TickFrequency", "TickPlacement", "Ticks", "Delay", "Interval",
    "IsSelectionRangeEnabled", "SelectionStart", "SelectionEnd",
    "AutoToolTipPlacement", "AutoToolTipPrecision", "IsMoveToPointEnabled",
    # Selector / ItemsControl / ListBox
    "SelectedIndex", "SelectedItem", "SelectedValue", "SelectedValuePath",
    "IsSynchronizedWithCurrentItem", "ItemsSource", "ItemTemplate",
    "ItemTemplateSelector", "ItemContainerStyle", "ItemContainerStyleSelector",
    "ItemsPanel", "AlternationCount", "DisplayMemberPath", "GroupStyle",
    "GroupStyleSelector", "IsGrouping", "HasItems", "ItemBindingGroup",
    "SelectedItems", "SelectionMode",
    # TabControl
    "SelectedContent", "SelectedContentTemplate",
    "SelectedContentStringFormat", "TabStripPlacement",
    # ScrollViewer
    "CanContentScroll", "HorizontalOffset", "VerticalOffset", "ExtentWidth",
    "ExtentHeight", "ViewportWidth", "ViewportHeight", "ScrollableWidth",
    "ScrollableHeight", "ComputedHorizontalScrollBarVisibility",
    "ComputedVerticalScrollBarVisibility", "PanningMode",
    "PanningDeceleration", "PanningRatio", "IsDeferredScrollingEnabled",
    # ScrollBar (cible des sous-templates de ScrollViewerCustom, Lot 5C :
    # Track ViewportSize="{TemplateBinding ViewportSize}" vise le ScrollBar)
    "ViewportSize",
}

# Types déclarés [TemplatePart] acceptés pour n'importe quel élément XAML
# (types de base génériques ; les types concrets doivent concorder exactement).
PART_BASE_TYPES_OK = {
    "FrameworkElement", "UIElement", "Control", "ContentControl",
    "FrameworkContentElement", "DependencyObject",
}

# Types WPF qui ont un style implicite de thème (fichiers
# Themes/XAML/*.xaml du dépôt dotnet/wpf, relevés le 2026-12-04).
# Un BasedOn="{StaticResource {x:Type X}}" vers un type absent de cette
# liste (Control, FrameworkElement...) lève une XamlParseException au
# chargement : crash v59 du 2026-12-04 (17 styles BasedOn Control).
TYPES_STYLE_THEME = {
    "BrowserWindow", "Button", "Calendar", "CheckBox", "CollectionViewGroup",
    "ComboBox", "ComboBoxItem", "ContentControl", "ContextMenu", "DataGrid",
    "DatePicker", "DocumentViewer", "Expander", "FocusVisual", "Frame",
    "GridSplitter", "GroupBox", "GroupItem", "HeaderedContentControl",
    "HyperLink", "ItemsControl", "Label", "ListBox", "ListBoxItem",
    "ListView", "ListViewItem", "Menu", "MenuItem", "NavigationWindow",
    "Page", "ProgressBar", "RadioButton", "ResizeGrip", "ScrollBar",
    "ScrollViewer", "Separator", "Slider", "StatusBar", "TabControl",
    "TabItem", "TextBox", "Thumb", "ToolBar", "ToolTip", "TreeView",
    "TreeViewItem", "UserControl", "Window",
}

# Types de base WPF sans style implicite de thème : un BasedOn vers eux
# est un crash garanti au chargement, où qu'il apparaisse.
TYPES_SANS_STYLE_THEME = {
    "Control", "FrameworkElement", "UIElement", "DependencyObject",
    "FrameworkContentElement", "Visual", "ContainerVisual", "DrawingVisual",
}

BUILD_TIMEOUT = 1800
CONSOLE_TIMEOUT = 600

# --------------------------------------------------------------------------
# Sortie (tee vers .verif/rapport-verification.txt)
# --------------------------------------------------------------------------

_LINES = []


def out(line=""):
    _LINES.append(line)
    try:
        print(line, flush=True)
    except UnicodeEncodeError:
        print(line.encode("ascii", "replace").decode("ascii"), flush=True)


class Resultat:
    def __init__(self, numero, titre):
        self.numero = numero
        self.titre = titre
        self.statut = "OK"          # OK | ECHEC | SAUTEE
        self.echecs = []
        self.avertissements = []
        self.duree = 0.0

    def echec(self, msg):
        if msg not in self.echecs:
            self.echecs.append(msg)
        self.statut = "ECHEC"

    def avertir(self, msg):
        if msg not in self.avertissements:
            self.avertissements.append(msg)

    def verdict(self):
        if self.statut == "SAUTEE":
            return "SAUTÉE"
        if self.echecs:
            return "ÉCHEC (%d)" % len(self.echecs)
        if self.avertissements:
            return "OK (%d avertissement(s))" % len(self.avertissements)
        return "OK"


# --------------------------------------------------------------------------
# Helpers fichiers / texte
# --------------------------------------------------------------------------

def rel(root, p):
    try:
        return str(pathlib.Path(p).relative_to(root))
    except ValueError:
        return str(p)


def iter_files(root, suffixes, exclure_rapport=True):
    """Fichiers du repo avec les suffixes donnés, hors bin/obj/.verif/.git."""
    root = pathlib.Path(root)
    res = []
    for p in sorted(root.rglob("*")):
        if not p.is_file() or p.suffix.lower() not in suffixes:
            continue
        parts = p.relative_to(root).parts
        if any(part in EXCLUDE_DIRS for part in parts):
            continue
        if exclure_rapport and len(parts) >= 2 and parts[0] == "CustomObject" and parts[1] == "Rapport":
            continue
        res.append(p)
    return res


def read_sig(p):
    return pathlib.Path(p).read_text(encoding="utf-8-sig", errors="replace")


def line_of(text, idx):
    return text.count("\n", 0, idx) + 1


def strip_cs_comments(text):
    """Blanchit les commentaires C# (// et /* */) en préservant les lignes
    et les chaînes. Les numéros de ligne restent exacts."""
    out_chars = []
    i, n = 0, len(text)
    state = "code"  # code | line | block | string | verbatim | char
    while i < n:
        c = text[i]
        nxt = text[i + 1] if i + 1 < n else ""
        if state == "code":
            if c == "/" and nxt == "/":
                state = "line"; out_chars.append("  "); i += 2; continue
            if c == "/" and nxt == "*":
                state = "block"; out_chars.append("  "); i += 2; continue
            if c == "@" and nxt == '"':
                state = "verbatim"; out_chars.append(c); i += 1; continue
            if c == '"':
                state = "string"; out_chars.append(c); i += 1; continue
            if c == "'":
                state = "char"; out_chars.append(c); i += 1; continue
            out_chars.append(c); i += 1; continue
        if state == "line":
            if c == "\n":
                state = "code"; out_chars.append(c)
            else:
                out_chars.append(" ")
            i += 1; continue
        if state == "block":
            if c == "*" and nxt == "/":
                state = "code"; out_chars.append("  "); i += 2; continue
            out_chars.append("\n" if c == "\n" else " "); i += 1; continue
        if state == "string":
            out_chars.append(c)
            if c == "\\" and i + 1 < n:
                out_chars.append(text[i + 1]); i += 2; continue
            if c == '"':
                state = "code"
            i += 1; continue
        if state == "verbatim":
            out_chars.append(c)
            if c == '"' and nxt == '"':
                out_chars.append(nxt); i += 2; continue
            if c == '"':
                state = "code"
            i += 1; continue
        if state == "char":
            out_chars.append(c)
            if c == "\\" and i + 1 < n:
                out_chars.append(text[i + 1]); i += 2; continue
            if c == "'":
                state = "code"
            i += 1; continue
    return "".join(out_chars)


def strip_xml_comments(text):
    def blank(m):
        return "".join("\n" if ch == "\n" else " " for ch in m.group(0))
    return re.sub(r"<!--.*?-->", blank, text, flags=re.S)


# --------------------------------------------------------------------------
# Extraction API (même méthode que baseline_api.py des lots 1 à 4)
# --------------------------------------------------------------------------

def _balanced(text, i, op="(", cl=")"):
    depth = 0
    for j in range(i, len(text)):
        if text[j] == op:
            depth += 1
        elif text[j] == cl:
            depth -= 1
            if depth == 0:
                return text[i + 1:j], j + 1
    return text[i + 1:], len(text)


def _norm(s):
    return re.sub(r"\s+", " ", s).strip()


def _class_span(text, name):
    m = re.search(r"(?:public|internal) (?:sealed |abstract |static )?class " + name + r"\b[^{]*\{", text)
    if not m:
        return None, None, None
    body, _ = _balanced(text, m.end() - 1, "{", "}")
    bm = re.search(r"class " + name + r"\s*:\s*([\w\.]+)", text[m.start():m.end()])
    return body, m.end() - 1, (bm.group(1) if bm else None)


def extract_control(path):
    """Extraction statique d'un *Custom.cs : DP, propriétés, événements,
    méthodes, TemplatePart — scopée au corps de la classe principale."""
    text = read_sig(path)
    ctrl = path.stem
    body, offset, base = _class_span(text, ctrl)
    if body is None:
        body, offset = text, 0
    # Blanc les types imbriqués (leurs membres ne sont pas l'API du contrôle).
    for nm in re.finditer(r"(?:public|private|internal|protected) (?:sealed |static |abstract |readonly )*(?:class|struct|enum|interface) \w+[^{]*\{", body):
        _, nend = _balanced(body, nm.end() - 1, "{", "}")
        seg = body[nm.start():nend]
        body = body[:nm.start()] + re.sub(r"[^\n]", " ", seg) + body[nend:]
    info = {"class": ctrl, "base": base}
    info["template_parts"] = [
        {"name": a, "type": b.rsplit(".", 1)[-1]}
        for a, b in re.findall(r'\[TemplatePart\(Name\s*=\s*"([^"]+)",\s*Type\s*=\s*typeof\(\s*([\w\.]+)\s*\)\)\]', text)
    ]
    stripped = strip_cs_comments(text)
    info["default_style_key"] = "DefaultStyleKeyProperty.OverrideMetadata" in stripped
    info["build_template_lines"] = [
        line_of(stripped, m.start()) for m in re.finditer(r"\bBuildTemplate\s*\(", stripped)
    ]
    info["template_assign_lines"] = [
        line_of(stripped, m.start()) for m in re.finditer(r"\bTemplate\s*=\s*BuildTemplate\s*\(", stripped)
    ]
    info["sub_templates"] = sorted({
        m.group(1)
        for m in re.finditer(r"(?m)^[ \t]*(?:(?:private|public|internal|protected|static|sealed|override|virtual|new|async)\s+)*[\w\.<>\[\]]+\s+(Build\w*Template\w*)\s*\(", stripped)
        if m.group(1) != "BuildTemplate"
    })
    info["get_template_child"] = set(re.findall(r'GetTemplateChild\("([^"]+)"\)', stripped))

    dps = []
    for m in re.finditer(r"DependencyProperty\.(Register|RegisterReadOnly|RegisterAttached|RegisterAttachedReadOnly)\s*\(", body):
        args, _ = _balanced(body, m.end() - 1)
        name = None
        nm = re.match(r"\s*nameof\((\w+)\)", args)
        sm = re.match(r'\s*"([^"]+)"', args)
        if nm:
            name = nm.group(1)
        elif sm:
            name = sm.group(1)
        if name:
            dps.append(name)
    info["dps"] = dps

    props = []
    for m in re.finditer(r"(?m)^[ \t]*public (?!event\b|class\b|enum\b|struct\b|interface\b|static readonly\b|const\b)(?:static )?(?:virtual |override |new )?([\w\.\<\>\[\]\?, ]+?) (\w+)\s*(\{|=>)", body):
        typ, name = _norm(m.group(1)), m.group(2)
        if name.endswith("Property") or name.endswith("Event") or typ == "event":
            continue
        if name not in props:
            props.append(name)
    info["props"] = props

    ev = set()
    for m in re.finditer(r"public event ([\w\.\<\>]+) (\w+)", body):
        ev.add(m.group(2))
    for m in re.finditer(r"EventManager\.RegisterRoutedEvent\(\s*nameof\((\w+)\)", body):
        ev.add(m.group(1))
    info["events"] = sorted(ev)

    methods = []
    for m in re.finditer(r"(?m)^[ \t]*public (?:static )?(?:virtual |override |new |async )?([\w\.\<\>\[\]\?,]+) (\w+)\s*\(([^)]*)\)", body):
        if m.group(2) != ctrl:
            methods.append(m.group(2))
    info["methods"] = methods
    info["proprietes_api"] = sorted(set(props) | set(dps))
    return info


# --------------------------------------------------------------------------
# XAML : parse, clés, noms, dictionnaires fusionnés
# --------------------------------------------------------------------------

def local_name(tag):
    return tag.rsplit("}", 1)[-1] if isinstance(tag, str) else ""


class XamlInfo:
    def __init__(self, path):
        self.path = pathlib.Path(path)
        self.root = None
        self.erreur = None
        self.keys = set()
        self.names = {}       # nom -> élément (premier trouvé)
        self.merged_sources = []
        try:
            self.root = ET.fromstring(self.path.read_bytes())
        except ET.ParseError as e:
            self.erreur = str(e)
            return
        for el in self.root.iter():
            k = el.get(X_NS + "Key")
            if k:
                self.keys.add(k)
            nm = el.get(X_NS + "Name") or el.get("Name")
            if nm and nm not in self.names:
                self.names[nm] = el
            if local_name(el.tag) == "ResourceDictionary":
                src = el.get("Source")
                if src:
                    self.merged_sources.append(src)


def resolve_source(src, current_file, root, cache_paths):
    """Résout un Source de dictionnaire fusionné vers un fichier du repo."""
    src = src.strip()
    candidates = []
    if ";component/" in src:
        tail = src.split(";component/", 1)[1]
        head = src.split(";component/", 1)[0].lstrip("/")
        if head:
            candidates.append(root / head / tail)
        candidates.append(root / tail)
        # Recherche par suffixe (assemblage = projet du fichier courant, etc.)
        for p in cache_paths:
            if str(p).replace("\\", "/").endswith("/" + tail):
                candidates.append(p)
    elif src.startswith("pack://"):
        tail = src.rsplit("/", 1)[-1]
        candidates.append(current_file.parent / tail)
    elif src.startswith("/"):
        candidates.append(root / src.lstrip("/"))
    else:
        candidates.append(current_file.parent / src)
    for c in candidates:
        c = pathlib.Path(c)
        if c.is_file():
            return c
    return None


def keys_closure(xinfo, root, cache, cache_paths, visited=None):
    """Clés du dictionnaire + celles de ses dictionnaires fusionnés (récursif)."""
    if visited is None:
        visited = set()
    if xinfo.path in visited:
        return set()
    visited.add(xinfo.path)
    keys = set(xinfo.keys)
    for src in xinfo.merged_sources:
        target = resolve_source(src, xinfo.path, root, cache_paths)
        if target is not None and target in cache:
            keys |= keys_closure(cache[target], root, cache, cache_paths, visited)
    return keys


def static_refs_in_value(v):
    """Références {StaticResource ...} dans une valeur d'attribut qui est une
    extension de markup (commence par « { »). Les chaînes d'exemple de code
    (Text="...") ne commencent pas par « { » et sont ignorées."""
    if not v:
        return []
    s = v.lstrip()
    if not s.startswith("{") or s.startswith("{}"):
        return []
    refs = []
    i = 0
    while True:
        j = v.find("{StaticResource", i)
        if j < 0:
            break
        depth, k = 0, j
        while k < len(v):
            if v[k] == "{":
                depth += 1
            elif v[k] == "}":
                depth -= 1
                if depth == 0:
                    break
            k += 1
        inner = v[j + len("{StaticResource"):k].strip()
        if inner.startswith("ResourceKey="):
            inner = inner[len("ResourceKey="):].strip()
        if inner and not inner.startswith("{"):
            refs.append(inner)
        i = k + 1
    return refs


def markup_segments(v, mot):
    """Segments {mot ...} équilibrés dans une valeur d'attribut markup."""
    segs = []
    i = 0
    while True:
        j = v.find("{" + mot, i)
        if j < 0:
            break
        depth, k = 0, j
        while k < len(v):
            if v[k] == "{":
                depth += 1
            elif v[k] == "}":
                depth -= 1
                if depth == 0:
                    break
            k += 1
        segs.append(v[j:k + 1])
        i = k + 1
    return segs


# --------------------------------------------------------------------------
# dotnet / build
# --------------------------------------------------------------------------

def find_dotnet():
    env = os.environ.get("DOTNET_EXE")
    if env:
        return env if pathlib.Path(env).is_file() else None
    home_dotnet = pathlib.Path.home() / ".dotnet" / ("dotnet.exe" if os.name == "nt" else "dotnet")
    if home_dotnet.is_file():
        return str(home_dotnet)
    return shutil.which("dotnet")


def build_env():
    env = dict(os.environ)
    env["DOTNET_NOLOGO"] = "1"
    env["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1"
    if os.name != "nt":
        tmp = pathlib.Path.home() / "tmp"
        if tmp.is_dir():
            env["TMPDIR"] = str(tmp)
    return env


def run_cmd(args, cwd, timeout):
    """Exécute une commande ; retourne (code, sortie combinée)."""
    try:
        proc = subprocess.run(
            args, cwd=str(cwd), env=build_env(), timeout=timeout,
            stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
            universal_newlines=True, encoding="utf-8", errors="replace",
        )
        return proc.returncode, proc.stdout or ""
    except subprocess.TimeoutExpired as e:
        sortie = e.stdout.decode("utf-8", "replace") if isinstance(e.stdout, bytes) else (e.stdout or "")
        return None, sortie + "\n[verifier-livraison] DÉLAI DÉPASSÉ (%d s)" % timeout
    except OSError as e:
        return None, "[verifier-livraison] impossible d'exécuter %s : %s" % (args[0], e)


def parse_msbuild(sortie, root):
    """Erreurs et warnings distincts d'une sortie MSBuild."""
    erreurs, warnings = [], set()
    for line in sortie.splitlines():
        line = line.rstrip()
        m = re.search(r": (error|warning) ([A-Z]+\d+): (.*)$", line)
        if not m:
            if re.search(r"\berror\b.*\b(CS|MC|XAML|NETSDK)\d+", line):
                erreurs.append(line.strip())
            continue
        texte = re.sub(r"\s*\[[^\]]*\]\s*$", "", line.strip())
        texte = texte.replace(str(root) + os.sep, "").replace(str(root) + "/", "")
        if m.group(1) == "error":
            erreurs.append(texte)
        else:
            warnings.add(texte)
    return erreurs, sorted(warnings)


# --------------------------------------------------------------------------
# Étapes
# --------------------------------------------------------------------------

class Contexte:
    def __init__(self, root, args):
        self.root = pathlib.Path(root)
        self.args = args
        self.verif = self.root / ".verif"
        self.artifacts = self.verif / "artifacts"
        self.logs = self.verif / "logs"
        self.model_dir = self.root / "CustomObjectWPF" / "Model"
        self.generic = self.root / "CustomObjectWPF" / "Themes" / "Generic.xaml"
        self.dotnet = None
        self.build_ok = False
        self.controls = {}       # nom -> extract_control
        self.xaml_cache = {}     # Path -> XamlInfo
        self.xaml_paths = []


def etape1_build(ctx, res):
    ctx.dotnet = find_dotnet()
    if not ctx.dotnet:
        res.echec("dotnet introuvable (variable DOTNET_EXE, ~/.dotnet/dotnet, PATH) — compilation impossible")
        return
    out("  dotnet : %s" % ctx.dotnet)
    ctx.logs.mkdir(parents=True, exist_ok=True)
    lib_proj = ctx.root / "CustomObjectWPF" / "CustomObjectWPF.csproj"
    slnx = ctx.root / "CustomObject.slnx"
    communs = ["-p:EnableWindowsTargeting=true", "--artifacts-path", str(ctx.artifacts),
               "--nologo", "-v:q"]
    # 1a. Librairie seule, sans incrémental : warnings complets + BAML frais.
    code, sortie = run_cmd([ctx.dotnet, "build", str(lib_proj), "--no-incremental"] + communs,
                           ctx.root, BUILD_TIMEOUT)
    (ctx.logs / "01-build-librairie.log").write_text(sortie, encoding="utf-8")
    erreurs, warnings = parse_msbuild(sortie, ctx.root)
    if code != 0 or erreurs:
        res.echec("librairie : compilation en échec (code %s, %d erreur(s)) — journal : .verif/logs/01-build-librairie.log"
                  % (code, len(erreurs)))
        for e in erreurs[:40]:
            out("    ERREUR %s" % e)
        if len(erreurs) > 40:
            out("    … et %d autres erreurs (voir journal)" % (len(erreurs) - 40))
        return
    out("  librairie : 0 erreur (5 cibles)")
    # 1b. Solution complète (incrémental sur la librairie déjà construite).
    code2, sortie2 = run_cmd([ctx.dotnet, "build", str(slnx)] + communs, ctx.root, BUILD_TIMEOUT)
    (ctx.logs / "01-build-solution.log").write_text(sortie2, encoding="utf-8")
    erreurs2, warnings2 = parse_msbuild(sortie2, ctx.root)
    if code2 != 0 or erreurs2:
        res.echec("solution : compilation en échec (code %s, %d erreur(s)) — journal : .verif/logs/01-build-solution.log"
                  % (code2, len(erreurs2)))
        for e in erreurs2[:40]:
            out("    ERREUR %s" % e)
        if len(erreurs2) > 40:
            out("    … et %d autres erreurs (voir journal)" % (len(erreurs2) - 40))
        return
    out("  solution complète : 0 erreur")
    ctx.build_ok = True
    distincts = sorted(set(warnings) | set(warnings2))
    if distincts:
        res.avertir("%d warning(s) distinct(s) de compilation (informatif, pas un échec — à trier)" % len(distincts))
        for w in distincts[:60]:
            out("    WARNING %s" % w)
        if len(distincts) > 60:
            out("    … et %d autres warnings distincts (voir journaux .verif/logs/)" % (len(distincts) - 60))
    else:
        out("  aucun warning")


def etape2_parse(ctx, res):
    ctx.xaml_paths = iter_files(ctx.root, {".xaml"})
    ctx.xaml_cache = {p: XamlInfo(p) for p in ctx.xaml_paths}
    out("  %d fichier(s) .xaml à parser" % len(ctx.xaml_paths))
    for p in ctx.xaml_paths:
        info = ctx.xaml_cache[p]
        if info.erreur:
            res.echec("%s : XML invalide — %s" % (rel(ctx.root, p), info.erreur))
    if not res.echecs:
        out("  tous les .xaml sont bien formés")


def _pool_pour(ctx, xinfo):
    """Ensemble de clés StaticResource résolvables pour un fichier XAML :
    clés locales + fermeture des dictionnaires fusionnés du fichier +
    (librairie) fermeture de Generic.xaml, (application) fermeture de
    App.xaml du projet."""
    pool = keys_closure(xinfo, ctx.root, ctx.xaml_cache, ctx.xaml_paths)
    parts = xinfo.path.relative_to(ctx.root).parts
    if parts and parts[0] == "CustomObjectWPF":
        if ctx.generic in ctx.xaml_cache:
            pool |= keys_closure(ctx.xaml_cache[ctx.generic], ctx.root, ctx.xaml_cache, ctx.xaml_paths)
    elif parts:
        # App.xaml du projet : dossier du fichier, puis ancêtres
        # jusqu'à la racine. L'ancien calcul (racine/<1er segment>/
        # App.xaml) supposait chaque app à la racine du repo ; les
        # mini-apps fumée vivent dans MiniApps/Shared (source liée
        # dans MiniApps/Net472, NetCore31, Net6, Net8, Net10) et
        # leur App.xaml n'aurait jamais été trouvé. Pour les apps
        # à la racine (CustomObject, StressTest, TestApp), le
        # résultat est identique.
        dossier = xinfo.path.parent
        while dossier != ctx.root.parent:
            app = dossier / "App.xaml"
            if app in ctx.xaml_cache:
                pool |= keys_closure(ctx.xaml_cache[app], ctx.root, ctx.xaml_cache, ctx.xaml_paths)
                break
            if dossier == ctx.root:
                break
            dossier = dossier.parent
    return pool


def _template_principal(root_el, ctrl):
    """ControlTemplate du style par défaut du contrôle, ou None."""
    candidats = []
    for el in root_el.iter():
        if local_name(el.tag) != "Style":
            continue
        tt = el.get("TargetType") or ""
        if not re.search(r"\b" + re.escape(ctrl) + r"\b", tt):
            continue
        for setter in el:
            if local_name(setter.tag) != "Setter" or setter.get("Property") != "Template":
                continue
            for d in setter.iter():
                if local_name(d.tag) == "ControlTemplate":
                    cle = el.get(X_NS + "Key") or ""
                    defaut = (not cle) or (ctrl in cle)
                    candidats.append((0 if defaut else 1, d))
                    break
            else:
                # Template nommé : Setter Value="{StaticResource K}"
                # vers un ControlTemplate x:Key="K" du même
                # dictionnaire (SliderCustom, TPL-02 2026-12-05 —
                # le trigger du thème Slider échangeait le
                # template inline, le nommé est réappliqué par un
                # trigger du style dérivé).
                m = re.search(r"StaticResource\s+([\w\.]+)", setter.get("Value") or "")
                if m:
                    for d in root_el.iter():
                        if local_name(d.tag) == "ControlTemplate" and d.get(X_NS + "Key") == m.group(1):
                            cle = el.get(X_NS + "Key") or ""
                            defaut = (not cle) or (ctrl in cle)
                            candidats.append((0 if defaut else 1, d))
                            break
    if not candidats:
        return None
    candidats.sort(key=lambda c: c[0])
    return candidats[0][1]


def _analyser_parties(ctx, res, ctrl, xinfo, info):
    """Contrat PART_ d'un contrôle converti."""
    principal = _template_principal(xinfo.root, ctrl)
    if principal is None:
        res.echec("%s : style par défaut / template principal introuvable dans le dictionnaire" % ctrl)
        return
    noms_main, noms_sous, noms_hors = {}, {}, {}

    def walk(el, template_courant):
        for ch in el:
            t = template_courant
            if local_name(ch.tag) == "ControlTemplate":
                t = ch
            nm = ch.get(X_NS + "Name") or ch.get("Name")
            if nm:
                if t is None:
                    noms_hors.setdefault(nm, ch)
                elif t is principal:
                    noms_main.setdefault(nm, ch)
                else:
                    noms_sous.setdefault(nm, ch)
            walk(ch, t)

    walk(xinfo.root, None)
    tous_noms = dict(noms_hors); tous_noms.update(noms_sous); tous_noms.update(noms_main)
    attr = {tp["name"]: tp["type"] for tp in info["template_parts"]}
    main_parts = {n for n in noms_main if n.startswith("PART_")}
    sous_parts = {n for n in noms_sous if n.startswith("PART_")}
    hors_parts = {n for n in noms_hors if n.startswith("PART_")}

    for nom in sorted(attr):
        if nom not in tous_noms:
            res.echec("%s : [TemplatePart] %s absente du XAML" % (ctrl, nom))
        else:
            el = tous_noms[nom]
            type_xaml = local_name(el.tag)
            if attr[nom] not in PART_BASE_TYPES_OK and type_xaml != attr[nom]:
                res.echec("%s : partie %s type XAML %s != [TemplatePart] %s" % (ctrl, nom, type_xaml, attr[nom]))
    for nom in sorted(main_parts - set(attr)):
        res.echec("%s : partie %s du template principal non déclarée [TemplatePart]" % (ctrl, nom))
    for nom in sorted(hors_parts - set(attr)):
        res.echec("%s : partie %s hors de tout template et non déclarée [TemplatePart]" % (ctrl, nom))
    for nom in sorted(sous_parts - set(attr)):
        res.avertir("%s : partie %s de sous-template non déclarée (précédent documenté : le sous-template a son propre contrat)" % (ctrl, nom))
    for nom in sorted(sous_parts & set(attr)):
        res.avertir("%s : partie %s de sous-template déclarée [TemplatePart] (précédent des lots 3-4, toléré)" % (ctrl, nom))
    for nom in sorted(info["get_template_child"]):
        if nom not in tous_noms:
            res.echec("%s : GetTemplateChild(\"%s\") sans partie XAML" % (ctrl, nom))
        elif nom not in noms_main:
            res.echec("%s : GetTemplateChild(\"%s\") vise un nom hors du template principal (namescope inaccessible, retournera null)" % (ctrl, nom))
        elif not nom.startswith("PART_"):
            res.avertir("%s : GetTemplateChild(\"%s\") ne suit pas la convention PART_" % (ctrl, nom))
    # BasedOn du style par défaut : un BasedOn {x:Type X} exige un style
    # implicite de thème pour X (TYPES_STYLE_THEME) ; sinon
    # XamlParseException au chargement (crash v59 du 2026-12-04).
    # Sans BasedOn : avertissement seulement si la classe de base a un
    # style de thème à hériter (régression visuelle possible, pas un crash).
    style_defaut = None
    for el in xinfo.root.iter():
        if local_name(el.tag) == "Style" and re.search(r"\b" + re.escape(ctrl) + r"\b", el.get("TargetType") or ""):
            cle = el.get(X_NS + "Key") or ""
            if not cle or ctrl in cle:
                style_defaut = el
                break
    if style_defaut is not None:
        based_on = style_defaut.get("BasedOn")
        if based_on is None:
            base_simple = (info.get("base") or "").rsplit(".", 1)[-1].strip()
            if base_simple in TYPES_STYLE_THEME:
                res.avertir("%s : style par défaut sans BasedOn (le style de base WPF %s n'est pas hérité)" % (ctrl, base_simple))
        else:
            m = re.search(r"\{x:Type\s+([\w\.]+)\}", based_on)
            if m:
                type_simple = m.group(1).rsplit(".", 1)[-1]
                if type_simple not in TYPES_STYLE_THEME and type_simple not in ctx.controls:
                    res.echec("%s : BasedOn {x:Type %s} sans style implicite de thème (XamlParseException au chargement)" % (ctrl, type_simple))
    # Ressources locales au template (leçons designer 2026-12-04) :
    # un StaticResource interne à un template vers un ControlTemplate
    # ou un Style défini au niveau dictionnaire échoue dans le
    # designer VS (XDG0066 StaticResourceHolder : ExpanderHeaderButtonTemplate) ;
    # sous-templates et styles vivent donc dans ControlTemplate.Resources.
    # Les converters et pinceaux, eux, se résolvent par le contexte
    # dictionnaire (designer inclus) et doivent rester au dictionnaire :
    # les déplacer casse les références internes aux styles et
    # sous-templates (XDG0031 : FirstNonNullBrush depuis le style
    # d'item TabControl, RightOnlyCornerRadius depuis le sous-template
    # FilePicker). Une clé présente aux deux endroits (copie locale +
    # original dictionnaire pour le code) doit rester identique.
    cles_dict = {}
    for el in xinfo.root:
        cle = el.get(X_NS + "Key")
        if cle:
            cles_dict[cle] = el
    cles_template = {}
    for el in xinfo.root.iter():
        if local_name(el.tag) == "ControlTemplate.Resources":
            for enfant in el:
                cle = enfant.get(X_NS + "Key")
                if cle:
                    cles_template[cle] = enfant
    def _canon(el):
        return re.sub(r"\s+", " ", ET.tostring(el, encoding="unicode")).strip()
    for cle in sorted(set(cles_dict) & set(cles_template)):
        if _canon(cles_dict[cle]) != _canon(cles_template[cle]):
            res.echec("%s : ressource %s différente entre dictionnaire et ControlTemplate.Resources (copies désynchronisées)" % (ctrl, cle))
    def _cles_ressources(el, nom_prop):
        cles = set()
        for enfant in el:
            if local_name(enfant.tag) == nom_prop:
                for petit in enfant:
                    cle = petit.get(X_NS + "Key")
                    if cle:
                        cles.add(cle)
        return cles
    def _refs_template(el, portee, dans_template):
        nom = local_name(el.tag)
        if nom == "ControlTemplate":
            dans_template = True
            portee = portee | _cles_ressources(el, "ControlTemplate.Resources")
        elif nom == "Style":
            portee = portee | _cles_ressources(el, "Style.Resources")
        for val in el.attrib.values():
            for m in re.finditer(r"\{StaticResource\s+([A-Za-z_]\w*)", val):
                cle = m.group(1)
                if dans_template and cle in cles_dict and cle not in portee and local_name(cles_dict[cle].tag) in ("ControlTemplate", "Style", "DataTemplate", "HierarchicalDataTemplate"):
                    res.echec("%s : StaticResource %s interne à un template vers un %s du dictionnaire (échec designer XDG0066 ; déplacer dans ControlTemplate.Resources)" % (ctrl, cle, local_name(cles_dict[cle].tag)))
                if cle in cles_template and cle not in cles_dict and cle not in portee:
                    res.echec("%s : StaticResource %s hors de portée (défini seulement dans ControlTemplate.Resources d'un autre template ; échec designer XDG0031)" % (ctrl, cle))
        for enfant in el:
            _refs_template(enfant, portee, dans_template)
    # Triggers : MultiTrigger scelle ses conditions en mode Trigger
    # (Property obligatoire) ; une Condition Binding y lève
    # InvalidOperationException « Property » au scellage du template
    # (crash runtime 2026-12-04, Expander/FilePicker). Les conditions
    # Binding vont dans MultiDataTrigger/DataTrigger, et toutes les
    # conditions d'un MultiDataTrigger doivent porter un Binding.
    for el in xinfo.root.iter():
        nom_el = local_name(el.tag)
        if nom_el == "MultiTrigger":
            for ch in el.iter():
                if local_name(ch.tag) == "Condition" and "Binding" in ch.attrib:
                    res.echec("%s : Condition Binding dans un MultiTrigger (scellage runtime en échec ; utiliser MultiDataTrigger)" % ctrl)
        elif nom_el == "MultiDataTrigger":
            for ch in el.iter():
                if local_name(ch.tag) == "Condition" and "Binding" not in ch.attrib:
                    res.echec("%s : Condition sans Binding dans un MultiDataTrigger (scellage runtime en échec)" % ctrl)
        elif nom_el == "Trigger" and "Binding" in el.attrib:
            res.echec("%s : Trigger avec Binding (utiliser DataTrigger)" % ctrl)
        elif nom_el == "DataTrigger" and "Binding" not in el.attrib:
            res.echec("%s : DataTrigger sans Binding" % ctrl)
    _refs_template(xinfo.root, set(), False)
    # Ordre lexical : le designer refuse une référence StaticResource
    # vers une ressource définie plus bas dans le même dictionnaire
    # (référence en avant ; le runtime BAML la tolère, le designer
    # non — XDG0031 FirstNonNullBrush depuis le style d'item
    # TabControl, 2026-12-04). Chaque définition en portée doit
    # précéder la référence dans l'ordre du document.
    _ordre = {id(el): i for i, el in enumerate(xinfo.root.iter())}
    _parent = {id(enfant): el for el in xinfo.root.iter() for enfant in el}
    _defs = {}
    for el in xinfo.root.iter():
        cle = el.get(X_NS + "Key")
        if cle:
            _defs.setdefault(cle, []).append(el)
    def _ancetres(el):
        anc = []
        while id(el) in _parent:
            el = _parent[id(el)]
            anc.append(el)
        return anc
    for el in xinfo.root.iter():
        for val in el.attrib.values():
            for m in re.finditer(r"\{StaticResource\s+([A-Za-z_]\w*)", val):
                cle = m.group(1)
                if cle not in _defs:
                    continue
                anc = _ancetres(el)
                cands = [d for d in _defs[cle] if _parent.get(id(d)) is xinfo.root or any(_parent.get(id(d)) is a for a in anc)]
                if cands and min(_ordre[id(d)] for d in cands) > _ordre[id(el)]:
                    res.echec("%s : StaticResource %s en référence en avant (définition après l'usage ; échec designer XDG0031)" % (ctrl, cle))
    # Bindings de template + triggers hérités BasedOn
    # (re-vérification 2026-12-06, famille bindings/triggers).
    # 1) Échanges de Template par triggers de style natifs : un
    #    style BasedOn un type natif hérite ses Style.Triggers, et
    #    un trigger de base bat le setter Template du style dérivé
    #    (piège Slider prouvé TPL-02). Table relevée dans les
    #    sources dotnet/wpf (Themes/XAML Aero2 + Styles Fluent,
    #    2026-12-06) : Slider Orientation Horizontal (Fluent) et
    #    Vertical (Aero2+Fluent), TabControl TabStripPlacement
    #    Bottom/Left/Right (Fluent), ComboBox IsEditable (Aero2+
    #    Fluent), ScrollBar Orientation Horizontal/Vertical
    #    (Aero2+Fluent). Chaque style BasedOn un de ces types doit
    #    reposer son Template par trigger pour chaque valeur.
    _ECHANGES_TEMPLATE = {
        "Slider": [("Orientation", "Horizontal"), ("Orientation", "Vertical")],
        "TabControl": [("TabStripPlacement", "Bottom"),
                       ("TabStripPlacement", "Left"),
                       ("TabStripPlacement", "Right")],
        "ComboBox": [("IsEditable", "True")],
        "ScrollBar": [("Orientation", "Horizontal"), ("Orientation", "Vertical")],
    }
    def _nom_type(valeur):
        noms = re.findall(r"[A-Za-z_]\w*", valeur or "")
        return noms[-1] if noms else ""
    for el in xinfo.root.iter():
        if local_name(el.tag) != "Style":
            continue
        base = _nom_type(el.get("BasedOn"))
        if base not in _ECHANGES_TEMPLATE:
            continue
        triggers_style = {}
        for ch in el:
            if local_name(ch.tag) != "Style.Triggers":
                continue
            for tr in ch:
                if local_name(tr.tag) != "Trigger":
                    continue
                pose_template = any(
                    local_name(s.tag) == "Setter" and s.get("Property") == "Template"
                    for s in tr.iter())
                triggers_style[(tr.get("Property"), (tr.get("Value") or "").strip().lower())] = pose_template
        for prop, val in _ECHANGES_TEMPLATE[base]:
            if not triggers_style.get((prop, val.lower())):
                res.echec("%s : style BasedOn %s sans trigger correctif %s=%s posant Template (le trigger du thème natif échangerait notre template)" % (ctrl, base, prop, val))
    # 2) Position des bindings de condition : le binding d'un
    #    DataTrigger/MultiDataTrigger de template est attaché au
    #    contrôle templaté lui-même — TemplatedParent vise un
    #    niveau trop haut (ne tire jamais) et AncestorType égal au
    #    type templaté exclut Self (ne tire jamais non plus) ;
    #    Self est le mécanisme correct. Même piège dans les
    #    Style.Triggers d'un style de dictionnaire (attaché à
    #    l'élément stylé). Les bindings de Setter.Value ciblés
    #    (TargetName) et d'éléments du template ne sont PAS
    #    concernés : TemplatedParent/AncestorType y visent le
    #    contrôle correctement.
    def _bindings_condition(el):
        textes = []
        if el.get("Binding"):
            textes.append(el.get("Binding"))
        for ch in el:
            if local_name(ch.tag) in ("DataTrigger.Binding", "Condition.Binding"):
                for b in ch.iter():
                    if local_name(b.tag) == "Binding":
                        textes.append("Path=%s RelativeSource=%s" % (b.get("Path"), b.get("RelativeSource")))
        return textes
    for el in xinfo.root.iter():
        if local_name(el.tag) not in ("DataTrigger", "Condition"):
            continue
        anc = _ancetres(el)
        noms_anc = [local_name(a.tag) for a in anc]
        textes = _bindings_condition(el)
        if not textes:
            continue
        if "ControlTemplate.Triggers" in noms_anc:
            type_temple = ""
            for a in anc:
                if local_name(a.tag) == "ControlTemplate":
                    type_temple = _nom_type(a.get("TargetType"))
                    if not type_temple:
                        for a2 in _ancetres(a):
                            if local_name(a2.tag) == "Style":
                                type_temple = _nom_type(a2.get("TargetType"))
                                break
                    break
            for txt in textes:
                if "TemplatedParent" in txt:
                    res.echec("%s : condition de DataTrigger de template en TemplatedParent (vise trop haut, ne tire jamais ; utiliser Self) : %s" % (ctrl, txt[:90]))
                m = re.search(r"AncestorType\s*=\s*\{x:Type\s+([^}]+)\}", txt)
                if m and _nom_type(m.group(1)) == type_temple:
                    res.echec("%s : condition de DataTrigger de template en AncestorType=%s, type templaté lui-même (Ancestor exclut Self, ne tire jamais ; utiliser Self)" % (ctrl, type_temple))
        elif "Style.Triggers" in noms_anc:
            style_el = next((a for a in anc if local_name(a.tag) == "Style"), None)
            style_interne = style_el is not None and any(
                local_name(a.tag) == "ControlTemplate" for a in _ancetres(style_el))
            if style_el is not None and not style_interne:
                type_style = _nom_type(style_el.get("TargetType"))
                for txt in textes:
                    if "TemplatedParent" in txt:
                        res.echec("%s : condition de DataTrigger de style en TemplatedParent (vise trop haut ; utiliser Self) : %s" % (ctrl, txt[:90]))
                    m = re.search(r"AncestorType\s*=\s*\{x:Type\s+([^}]+)\}", txt)
                    if m and _nom_type(m.group(1)) == type_style:
                        res.echec("%s : condition de DataTrigger de style en AncestorType=%s, type stylé lui-même (Ancestor exclut Self ; utiliser Self)" % (ctrl, type_style))
    # 3) Piège Setter.Value TemplatedParent : dans un setter de
    #    style de dictionnaire (cible = l'élément stylé lui-même),
    #    un Binding TemplatedParent vise le parent templaté de
    #    l'élément stylé (un niveau trop haut, échec silencieux) ;
    #    Self ou AncestorType selon le contexte. Les setters de
    #    triggers de template (TargetName) et les styles internes
    #    à un template (élément stylé = élément interne, dont le
    #    TemplatedParent EST le contrôle) sont corrects et exclus.
    def _contient_templated_parent(el):
        if "TemplatedParent" in (el.get("Value") or ""):
            return True
        for ch in el:
            if local_name(ch.tag) == "ControlTemplate":
                continue
            if local_name(ch.tag) == "Binding" and "TemplatedParent" in (ch.get("RelativeSource") or ""):
                return True
            if _contient_templated_parent(ch):
                return True
        return False
    for el in xinfo.root.iter():
        if local_name(el.tag) != "Setter" or el.get("TargetName"):
            continue
        anc = _ancetres(el)
        noms_anc = [local_name(a.tag) for a in anc]
        if "ControlTemplate.Triggers" in noms_anc or "ControlTemplate" in noms_anc:
            continue
        style_el = next((a for a in anc if local_name(a.tag) == "Style"), None)
        if style_el is None:
            continue
        if any(local_name(a.tag) == "ControlTemplate" for a in _ancetres(style_el)):
            continue
        if _contient_templated_parent(el):
            res.echec("%s : Setter de style (Property=%s) avec Binding TemplatedParent en valeur (vise trop haut, échec silencieux ; utiliser Self/AncestorType)" % (ctrl, el.get("Property")))
    out("  %s : %d partie(s) principale(s), %d de sous-template, %d GetTemplateChild"
        % (ctrl, len(main_parts), len(sous_parts), len(info["get_template_child"])))


def etape3_balayage(ctx, res):
    # --- contrôles et dictionnaires ---
    cs_files = sorted(ctx.model_dir.glob("*Custom.cs"))
    for p in cs_files:
        ctx.controls[p.stem] = extract_control(p)
    dicts = {p.stem: p for p in sorted(ctx.model_dir.glob("*Custom.xaml"))}
    out("  %d contrôle(s), %d dictionnaire(s) XAML" % (len(ctx.controls), len(dicts)))

    # --- Generic : fusionne chaque dictionnaire, chaque contrôle a le sien ---
    if ctx.generic not in ctx.xaml_cache:
        res.echec("Themes/Generic.xaml introuvable ou illisible")
        fusionnes = set()
    else:
        ginfo = ctx.xaml_cache[ctx.generic]
        fusionnes = set()
        for src in ginfo.merged_sources:
            cible = resolve_source(src, ctx.generic, ctx.root, ctx.xaml_paths)
            if cible is None:
                res.echec("Generic.xaml : dictionnaire fusionné introuvable : %s" % src)
            else:
                fusionnes.add(cible.stem)
        for stem in sorted(dicts):
            if stem not in fusionnes:
                res.echec("Generic.xaml : %s.xaml non fusionné" % stem)
    for ctrl in sorted(ctx.controls):
        if ctrl not in dicts:
            res.echec("%s : aucun dictionnaire XAML (contrôle non converti, Generic incomplet)" % ctrl)

    # --- OverrideMetadata en double : le 2e appel lève à
    # l'initialisation du type (crash runtime + XDG0005 au
    # designer sur chaque usage). Un seul par DP et par type.
    for p in sorted(ctx.model_dir.glob("*.cs")):
        texte = p.read_text(encoding="utf-8", errors="replace")
        vus = {}
        for m in re.finditer(r"(\w+)Property\.OverrideMetadata\(\s*typeof\((\w+)\)", texte):
            cle = (m.group(1), m.group(2))
            if cle in vus:
                res.echec("%s : OverrideMetadata en double pour %sProperty sur %s (lève à l'initialisation du type)"
                          % (p.name, cle[0], cle[1]))
            vus[cle] = True

    # --- par contrôle converti : PART_, DefaultStyleKey, TemplateBinding ---
    for ctrl in sorted(ctx.controls):
        info = ctx.controls[ctrl]
        if ctrl in dicts:
            xinfo = ctx.xaml_cache.get(dicts[ctrl])
            if xinfo is None or xinfo.root is None:
                res.echec("%s : dictionnaire illisible (voir étape 2)" % ctrl)
            else:
                if not info["default_style_key"]:
                    res.echec("%s : DefaultStyleKey absent (le style XAML ne s'appliquera jamais)" % ctrl)
                _analyser_parties(ctx, res, ctrl, xinfo, info)
                dps = set(info["dps"])
                props_clr = set(info["props"])
                for el in xinfo.root.iter():
                    ln = local_name(el.tag)
                    if ln == "TemplateBinding":
                        prop = el.get("Property")
                        if prop and prop not in dps and prop not in INHERITED:
                            res.echec("%s : TemplateBinding '%s' introuvable (ni DP ni héritée connue)" % (ctrl, prop))
                    if ln == "Binding":
                        path = el.get("Path")
                        rs = el.get("RelativeSource") or ""
                        templated = "TemplatedParent" in rs
                        if not templated:
                            for ch in el:
                                if local_name(ch.tag) == "Binding.RelativeSource":
                                    for gch in ch:
                                        if local_name(gch.tag) == "RelativeSource" and gch.get("Mode") == "TemplatedParent":
                                            templated = True
                        if templated and path:
                            prop = path.split(".")[0]
                            if prop not in dps and prop not in INHERITED and prop not in props_clr:
                                res.echec("%s : Binding TemplatedParent '%s' introuvable (ni DP, ni héritée, ni propriété CLR)" % (ctrl, path))
                    for attr_val in el.attrib.values():
                        if not attr_val.lstrip().startswith("{"):
                            continue
                        for m in re.finditer(r"\{TemplateBinding\s+(?:Path\s*=\s*)?([A-Za-z_]\w*)", attr_val):
                            prop = m.group(1)
                            if prop not in dps and prop not in INHERITED:
                                res.echec("%s : TemplateBinding '%s' introuvable (ni DP ni héritée connue)" % (ctrl, prop))
                        for seg in markup_segments(attr_val, "Binding"):
                            if "TemplatedParent" not in seg:
                                continue
                            pm = re.search(r"Path\s*=\s*([A-Za-z_]\w*)", seg)
                            prop = None
                            if pm:
                                prop = pm.group(1)
                            else:
                                tm = re.match(r"\{Binding\s+([A-Za-z_]\w*)\s*[,}]", seg)
                                if tm and tm.group(1) not in ("RelativeSource", "Mode", "Converter", "Path"):
                                    prop = tm.group(1)
                            if prop and prop not in dps and prop not in INHERITED and prop not in props_clr:
                                res.echec("%s : Binding TemplatedParent '%s' introuvable (ni DP, ni héritée, ni propriété CLR)" % (ctrl, prop))
        # --- BuildTemplate principal / sous-templates ---
        if info["template_assign_lines"]:
            res.echec("%s : « Template = BuildTemplate() » résiduel (ligne(s) %s)"
                      % (ctrl, ", ".join(str(x) for x in info["template_assign_lines"][:5])))
        elif info["build_template_lines"]:
            res.echec("%s : méthode BuildTemplate principale encore présente (ligne(s) %s)"
                      % (ctrl, ", ".join(str(x) for x in info["build_template_lines"][:5])))
        if info["sub_templates"]:
            res.avertir("%s : sous-template(s) en code restant(s) : %s (précédents documentés, à convertir à terme)"
                        % (ctrl, ", ".join(info["sub_templates"])))

    # --- StaticResource / TargetName / ElementName : tous les XAML ---
    for p in ctx.xaml_paths:
        xinfo = ctx.xaml_cache[p]
        if xinfo.root is None:
            continue
        pool = _pool_pour(ctx, xinfo)
        noms = set(xinfo.names)
        for el in xinfo.root.iter():
            ln = local_name(el.tag)
            if ln == "StaticResource":
                rk = el.get("ResourceKey")
                if rk and not rk.startswith("{") and rk not in pool:
                    res.echec("%s : StaticResource '%s' non résolvable" % (rel(ctx.root, p), rk))
            if ln == "Style":
                based_on = el.get("BasedOn") or ""
                m = re.search(r"\{x:Type\s+([\w\.]+)\}", based_on)
                if m and m.group(1).rsplit(".", 1)[-1] in TYPES_SANS_STYLE_THEME:
                    res.echec("%s : BasedOn {x:Type %s} sans style implicite de thème (XamlParseException au chargement)"
                              % (rel(ctx.root, p), m.group(1).rsplit(".", 1)[-1]))
            if ln == "Binding":
                en = el.get("ElementName")
                if en and en not in noms:
                    res.echec("%s : ElementName '%s' absent des x:Name" % (rel(ctx.root, p), en))
            for attr_nom, attr_val in el.attrib.items():
                an = local_name(attr_nom)
                if an == "TargetName" or attr_nom.endswith(".TargetName"):
                    if attr_val not in noms:
                        res.echec("%s : TargetName '%s' absent des x:Name" % (rel(ctx.root, p), attr_val))
                for ref in static_refs_in_value(attr_val):
                    if ref not in pool:
                        res.echec("%s : StaticResource '%s' non résolvable (local + fusionnés + App)" % (rel(ctx.root, p), ref))
                if attr_val.lstrip().startswith("{"):
                    for m in re.finditer(r"ElementName\s*=\s*([A-Za-z_]\w*)", attr_val):
                        if m.group(1) not in noms:
                            res.echec("%s : ElementName '%s' absent des x:Name" % (rel(ctx.root, p), m.group(1)))

    # --- Portées, ordre lexical, placement (tous XAML ; re-vérification
    # ressources 2026-12-06) ---
    # _analyser_parties couvre l'ordre lexical et le placement pour les
    # dictionnaires Model ; les XAML d'application (MainWindow...) et les
    # clés en double par portée n'étaient pas couverts. Une clé définie
    # deux fois dans la même portée lève au chargement du dictionnaire.
    _portees_cache = {}

    def _portees(xinfo):
        if id(xinfo) in _portees_cache:
            return _portees_cache[id(xinfo)]
        parent = {}
        for el in xinfo.root.iter():
            for ch in el:
                parent[id(ch)] = el
        ordre = {id(el): i for i, el in enumerate(xinfo.root.iter())}
        defs = []
        for el in xinfo.root.iter():
            p = parent.get(id(el))
            if p is not None and local_name(p.tag).endswith(".Resources"):
                owner = parent.get(id(p), xinfo.root)
            elif p is xinfo.root or p is None:
                owner = xinfo.root
            else:
                continue
            cle = el.get(X_NS + "Key")
            if cle:
                defs.append((("str", cle), el, owner))
            elif local_name(el.tag) == "Style" and el.get("TargetType"):
                m = re.search(r"\{x:Type\s+([\w\.\:]+)\}", el.get("TargetType"))
                nom = (m.group(1) if m else el.get("TargetType")).rsplit(":", 1)[-1].rsplit(".", 1)[-1]
                defs.append((("type", nom), el, owner))
        _portees_cache[id(xinfo)] = (parent, ordre, defs)
        return parent, ordre, defs

    def _ancetres(parent, el):
        anc = []
        while id(el) in parent:
            el = parent[id(el)]
            anc.append(el)
        return anc

    for p in ctx.xaml_paths:
        xinfo = ctx.xaml_cache[p]
        if xinfo.root is None:
            continue
        parent, ordre, defs = _portees(xinfo)
        par_portee = {}
        for cle, el, owner in defs:
            par_portee.setdefault((id(owner), cle), []).append(el)
        for (oid, cle), els in par_portee.items():
            if len(els) > 1:
                res.echec("%s : clé %s définie %d fois dans la même portée (crash au chargement)"
                          % (rel(ctx.root, p), cle[1], len(els)))
        if p.parent.name != "CustomObject":
            continue
        for el in xinfo.root.iter():
            refs = []
            for val in el.attrib.values():
                refs += [("str", r) for r in static_refs_in_value(val)]
                if val.lstrip().startswith("{") and not val.lstrip().startswith("{}"):
                    refs += [("type", m.group(1).rsplit(":", 1)[-1].rsplit(".", 1)[-1])
                             for m in re.finditer(r"\{StaticResource\s+\{x:Type\s+([\w\.\:]+)\}", val)]
            if local_name(el.tag) == "StaticResource" and el.get("ResourceKey") and not el.get("ResourceKey").startswith("{"):
                refs.append(("str", el.get("ResourceKey")))
            if not refs:
                continue
            anc = _ancetres(parent, el)
            chaine = {id(el)} | {id(a) for a in anc}
            dans_template = any(local_name(a.tag) in ("ControlTemplate", "DataTemplate", "HierarchicalDataTemplate") for a in anc)
            dans_ressources = any(local_name(a.tag).endswith(".Resources") for a in anc)
            for cle in refs:
                vis = [(e, o) for (c, e, o) in defs if c == cle and id(o) in chaine]
                if vis and all(ordre[id(e)] > ordre[id(el)] for e, o in vis):
                    res.echec("%s : StaticResource %s en référence en avant (définition après l'usage ; échec designer XDG0031)"
                              % (rel(ctx.root, p), cle[1]))
                if cle[0] == "str" and dans_template and not dans_ressources and vis:
                    racines = [e for e, o in vis if o is xinfo.root]
                    if racines and len(racines) == len(vis) and local_name(racines[0].tag) in ("Style", "ControlTemplate", "DataTemplate", "HierarchicalDataTemplate"):
                        res.echec("%s : StaticResource %s interne à un template vers un %s du dictionnaire (échec designer XDG0066 ; déplacer dans ControlTemplate.Resources)"
                                  % (rel(ctx.root, p), cle[1], local_name(racines[0].tag)))

    # --- Clés string lues en C# (patron TPL-13/16) ---
    # SystemResources ne sert que les clés Type/ResourceKey : une clé
    # string d'un dictionnaire de thème (Generic.xaml) est invisible à
    # TryFindResource hors arbre logique ou sans fusion Generic dans
    # Application. Toute clé string de la librairie lue en C# doit donc
    # être retrouvable par le style de thème : définie dans les
    # ControlTemplate.Resources du contrôle lecteur, ou le fichier
    # lecteur contient la voie TryFindResource(typeof(...)). Les clés
    # Theme* sont posées dans Application.Resources par ThemeManager :
    # exemptées.
    cles_generic = set()
    if ctx.generic in ctx.xaml_cache:
        cles_generic = keys_closure(ctx.xaml_cache[ctx.generic], ctx.root, ctx.xaml_cache, ctx.xaml_paths)
    cles_theme = set()
    tm = ctx.model_dir / "ThemeManager.cs"
    if tm.is_file():
        cles_theme = set(re.findall(r'public const string \w+Key = "([^"]+)"', read_sig(tm)))
    for p in sorted(ctx.model_dir.glob("*.cs")):
        corps = strip_cs_comments(read_sig(p))
        lues = set()
        for m in re.finditer(r'(?:TryFindResource|FindResource)\s*\(\s*"([^"]+)"', corps):
            lues.add(m.group(1))
        for m in re.finditer(r'SetResourceReference\s*\([^,]+,\s*"([^"]+)"', corps):
            lues.add(m.group(1))
        # Littéraux égaux à une clé Generic (arguments de helpers de
        # résolution, ex. ResoudreRessourceBarre(barre, "ScrollBarThumbTemplate")).
        lues |= (set(re.findall(r'"((?:[^"\\]|\\.)*)"', corps)) & cles_generic) - cles_theme
        if not lues:
            continue
        voie_type = "TryFindResource(typeof(" in corps
        cles_template = set()
        xaml_ctrl = ctx.model_dir / (p.stem + ".xaml")
        if xaml_ctrl in ctx.xaml_cache and ctx.xaml_cache[xaml_ctrl].root is not None:
            for el in ctx.xaml_cache[xaml_ctrl].root.iter():
                if local_name(el.tag) == "ControlTemplate.Resources":
                    for enfant in el:
                        k = enfant.get(X_NS + "Key")
                        if k:
                            cles_template.add(k)
        for cle in sorted(lues):
            if cle in cles_theme:
                continue
            if cle not in cles_generic:
                res.echec("%s : clé ressource \"%s\" lue en C# absente de la fermeture Generic (introuvable à l'exécution)"
                          % (p.name, cle))
            elif cle not in cles_template and not voie_type:
                res.echec("%s : clé string \"%s\" lue en C# sans voie style de thème (invisible à TryFindResource hors arbre ; patron TPL-13/16)"
                          % (p.name, cle))

    # --- BasedOn : compatibilité TargetType + style implicite {x:Type} ---
    BASES_NATIVES = {
        "DependencyObject": None, "UIElement": "DependencyObject",
        "FrameworkElement": "UIElement", "Control": "FrameworkElement",
        "ContentControl": "Control", "HeaderedContentControl": "ContentControl",
        "ButtonBase": "ContentControl", "Button": "ButtonBase",
        "ToggleButton": "ButtonBase", "CheckBox": "ToggleButton",
        "RadioButton": "ToggleButton", "RepeatButton": "ButtonBase",
        "Thumb": "Control", "RangeBase": "Control", "ScrollBar": "RangeBase",
        "Slider": "RangeBase", "ProgressBar": "RangeBase",
        "TextBoxBase": "Control", "TextBox": "TextBoxBase",
        "ItemsControl": "Control", "Selector": "ItemsControl",
        "ListBox": "Selector", "ComboBox": "Selector", "TabControl": "Selector",
        "ListBoxItem": "ContentControl", "ComboBoxItem": "ContentControl",
        "TabItem": "HeaderedContentControl", "Expander": "HeaderedContentControl",
        "ScrollViewer": "ContentControl", "Calendar": "Control",
        "DatePicker": "Control", "Border": "Decorator", "Decorator": "FrameworkElement",
        "Panel": "FrameworkElement", "Grid": "Panel", "StackPanel": "Panel",
        "WrapPanel": "Panel", "TextBlock": "FrameworkElement",
        "ContentPresenter": "FrameworkElement", "Image": "FrameworkElement",
        "Shape": "FrameworkElement", "UserControl": "ContentControl",
        "Window": "ContentControl", "Label": "ContentControl",
        "GroupBox": "HeaderedContentControl", "ToolTip": "ContentControl",
        "MenuBase": "ItemsControl", "ContextMenu": "MenuBase",
        "MenuItem": "HeaderedContentControl", "Separator": "Control",
    }

    def _chaine(type_simple):
        chaine = []
        vu = set()
        cur = type_simple
        while cur and cur not in vu:
            vu.add(cur)
            chaine.append(cur)
            if cur in ctx.controls:
                cur = (ctx.controls[cur].get("base") or "").rsplit(".", 1)[-1].strip() or None
            else:
                cur = BASES_NATIVES.get(cur)
        return chaine

    def _type_simple(valeur):
        if not valeur:
            return None
        m = re.search(r"\{x:Type\s+([\w\.\:]+)\}", valeur)
        nom = m.group(1) if m else valeur
        return nom.rsplit(":", 1)[-1].rsplit(".", 1)[-1]

    for p in ctx.xaml_paths:
        xinfo = ctx.xaml_cache[p]
        if xinfo.root is None:
            continue
        parent, ordre, defs = _portees(xinfo)
        for el in xinfo.root.iter():
            if local_name(el.tag) != "Style":
                continue
            based_on = el.get("BasedOn") or ""
            if not based_on:
                continue
            derive = _type_simple(el.get("TargetType"))
            anc = {id(el)} | {id(a) for a in _ancetres(parent, el)}
            m = re.search(r"\{x:Type\s+([\w\.\:]+)\}", based_on)
            if m:
                base_t = m.group(1).rsplit(".", 1)[-1]
                if base_t in TYPES_SANS_STYLE_THEME or base_t in TYPES_STYLE_THEME or base_t in ctx.controls:
                    continue
                if not any(c == ("type", base_t) and id(o) in anc for c, e, o in defs):
                    res.echec("%s : BasedOn {x:Type %s} sans style implicite (ni thème ni dictionnaire ; XamlParseException au chargement)"
                              % (rel(ctx.root, p), base_t))
                continue
            for ref in static_refs_in_value(based_on):
                cibles = [e for c, e, o in defs if c == ("str", ref) and id(o) in anc]
                if not cibles:
                    continue
                cible = cibles[0]
                if local_name(cible.tag) != "Style":
                    res.echec("%s : BasedOn %s vise un %s, pas un Style (crash au scellage)"
                              % (rel(ctx.root, p), ref, local_name(cible.tag)))
                    continue
                base_t = _type_simple(cible.get("TargetType"))
                if derive is None or base_t is None or base_t == derive or base_t in _chaine(derive):
                    continue
                if derive in ctx.controls or derive in BASES_NATIVES:
                    res.echec("%s : BasedOn %s (TargetType %s) incompatible avec TargetType %s (crash au scellage)"
                              % (rel(ctx.root, p), ref, base_t, derive))
                else:
                    res.avertir("%s : BasedOn %s (TargetType %s) vs %s : compatibilité non vérifiable (type inconnu)"
                                % (rel(ctx.root, p), ref, base_t, derive))

    # --- Ressources orphelines (signalées, jamais retirées d'office) ---
    ref_xaml = set()
    for p in ctx.xaml_paths:
        xinfo = ctx.xaml_cache[p]
        if xinfo.root is None:
            continue
        for el in xinfo.root.iter():
            if local_name(el.tag) in ("StaticResource", "DynamicResource"):
                rk = el.get("ResourceKey")
                if rk and not rk.startswith("{"):
                    ref_xaml.add(rk)
            for val in el.attrib.values():
                ref_xaml.update(static_refs_in_value(val))
                if val.lstrip().startswith("{") and not val.lstrip().startswith("{}"):
                    for seg in markup_segments(val, "DynamicResource"):
                        inner = seg[len("{DynamicResource"):].strip().rstrip("}").strip()
                        if inner and not inner.startswith("{"):
                            ref_xaml.add(inner.split()[0])
    litteraux_cs = set()
    for p in iter_files(ctx.root, {".cs"}):
        corps_p = strip_cs_comments(read_sig(p))
        litteraux_cs.update(re.findall(r'"((?:[^"\\]|\\.)*)"', corps_p))
        litteraux_cs.update(re.findall(r'@"((?:[^"]|"")*)"', corps_p))
    for p in ctx.xaml_paths:
        parts = p.relative_to(ctx.root).parts
        if parts[0] not in ("CustomObjectWPF", "CustomObject"):
            continue
        xinfo = ctx.xaml_cache[p]
        if xinfo.root is None:
            continue
        _, _, defs = _portees(xinfo)
        for cle, el, owner in defs:
            if cle[0] != "str" or owner is not xinfo.root:
                continue
            k = cle[1]
            if k.startswith("Theme") or k in ref_xaml or k in litteraux_cs:
                continue
            res.avertir("%s : ressource %s définie mais jamais référencée (code mort ?)"
                        % (rel(ctx.root, p), k))

    # --- LanguageManager / LanguageStrings / LanguageResources dans la vitrine ---
    vitrine = ctx.root / "CustomObject"
    for nom_fichier in ("LanguageManager.cs", "LanguageStrings.cs", "LanguageResources.xaml"):
        if (vitrine / nom_fichier).is_file():
            res.echec("CustomObject/%s : fichier encore présent (mode anglais de la vitrine à supprimer)" % nom_fichier)
    for p in iter_files(ctx.root, {".cs", ".xaml", ".csproj"}):
        if p.relative_to(ctx.root).parts[0] != "CustomObject":
            continue
        texte = read_sig(p)
        if p.suffix == ".cs":
            texte = strip_cs_comments(texte)
        elif p.suffix == ".xaml":
            texte = strip_xml_comments(texte)
        refs = [(line_of(texte, m.start()), m.group(1))
                for m in re.finditer(r"\b(LanguageManager|LanguageStrings|LanguageResources)\b", texte)]
        if refs:
            lignes = ", ".join("%s:%d" % (r[1], r[0]) for r in refs[:5])
            res.echec("%s : %d référence(s) Language* (%s%s)"
                      % (rel(ctx.root, p), len(refs), lignes, ", …" if len(refs) > 5 else ""))


def etape4_parite_uilanguage(ctx, res):
    # StringTable vit dans Langues.cs depuis le découpage de
    # Common.cs (v59) ; on la cherche dans les fichiers Model/*.cs.
    texte = None
    for cand in sorted(ctx.model_dir.glob("*.cs")):
        corps = strip_cs_comments(read_sig(cand))
        if re.search(r"class\s+StringTable\b", corps):
            texte = corps
            break
    if texte is None:
        res.echec("StringTable introuvable dans Model/*.cs")
        return
    tables = {}
    for nom in ("Fr", "En", "De", "Es"):
        dm = re.search(r"Dictionary<string,\s*string>\s+" + nom + r"\s*=\s*new\(\)\s*\{", texte)
        if not dm:
            res.echec("StringTable : table %s introuvable" % nom)
            continue
        corps, _ = _balanced(texte, dm.end() - 1, "{", "}")
        cles = [k for k, _v in re.findall(r'\{\s*"((?:[^"\\]|\\.)*)"\s*,\s*"((?:[^"\\]|\\.)*)"\s*\}', corps)]
        doublons = sorted({k for k in cles if cles.count(k) > 1})
        if doublons:
            res.echec("StringTable %s : clé(s) en double (crash à l'initialisation) : %s" % (nom, ", ".join(doublons)))
        tables[nom] = set(cles)
        out("  table %s : %d clé(s)" % (nom, len(cles)))
    if len(tables) == 4:
        union = set().union(*tables.values())
        for nom in ("Fr", "En", "De", "Es"):
            manquantes = sorted(union - tables[nom])
            if manquantes:
                res.echec("StringTable %s : clé(s) manquante(s) : %s" % (nom, ", ".join(manquantes)))
        if not res.echecs:
            out("  parité FR/EN/DE/ES : %d clés identiques" % len(union))


def etape5_compteurs(ctx, res):
    if not ctx.controls:
        for p in sorted(ctx.model_dir.glob("*Custom.cs")):
            ctx.controls[p.stem] = extract_control(p)
    dicts = {p.stem for p in ctx.model_dir.glob("*Custom.xaml")}
    tot_dp = sum(len(c["dps"]) for c in ctx.controls.values())
    tot_props = sum(len(c["props"]) for c in ctx.controls.values())
    tot_ev = sum(len(c["events"]) for c in ctx.controls.values())
    tot_met = sum(len(c["methods"]) for c in ctx.controls.values())
    tot_tp = sum(len(c["template_parts"]) for c in ctx.controls.values())
    convertis = sorted(
        nom for nom, c in ctx.controls.items()
        if nom in dicts and c["default_style_key"] and not c["build_template_lines"]
    )
    out("  contrôles : %d" % len(ctx.controls))
    out("  DP : %d · propriétés CLR : %d · événements : %d · méthodes publiques : %d · TemplatePart : %d"
        % (tot_dp, tot_props, tot_ev, tot_met, tot_tp))
    out("  contrôles convertis XAML : %d/%d" % (len(convertis), len(ctx.controls)))
    non_convertis = sorted(set(ctx.controls) - set(convertis))
    if non_convertis:
        out("  non convertis : %s" % ", ".join(non_convertis))

    # Cartes vitrine (définition : Style CarteExemple dans MainWindow.xaml).
    mw = ctx.root / "CustomObject" / "MainWindow.xaml"
    cartes_exemple = cartes_accueil = 0
    if mw in ctx.xaml_cache and ctx.xaml_cache[mw].root is not None:
        for el in ctx.xaml_cache[mw].root.iter():
            style = el.get("Style") or ""
            if style == "{StaticResource CarteExemple}":
                cartes_exemple += 1
            elif style == "{StaticResource CarteAccueil}":
                cartes_accueil += 1
    out("  cartes vitrine (CarteExemple, MainWindow.xaml) : %d · cartes d'accueil : %d"
        % (cartes_exemple, cartes_accueil))

    # Scénarios harnais + tests console (compteurs d'intégrité).
    scen = []
    scen_dir = ctx.root / "StressTest" / "Models" / "Scenarios"
    if scen_dir.is_dir():
        for p in sorted(scen_dir.glob("*.cs")):
            scen += re.findall(r'string Id => "([^"]+)"', read_sig(p))
    doublons = sorted({s for s in scen if scen.count(s) > 1})
    out("  scénarios harnais : %d" % len(scen))
    if doublons:
        res.echec("scénarios harnais : Id en double : %s" % ", ".join(doublons))
    # Complétude des shards CI : l'union des fichiers shard-*.txt doit
    # couvrir exactement le registre (CI 423 : ANIM-67..71 absents des
    # shards, bilan fusionné 508 au lieu de 513, non détecté avant).
    shards_dir = ctx.root / "StressTest" / "shards"
    ids_shards = []
    if shards_dir.is_dir():
        for p in sorted(shards_dir.glob("shard-*.txt")):
            for ligne in read_sig(p).splitlines():
                ligne = ligne.strip()
                if ligne and not ligne.startswith("#"):
                    ids_shards.append(ligne)
    manquants = sorted(set(scen) - set(ids_shards))
    inconnus = sorted(set(ids_shards) - set(scen))
    doublons_shards = sorted({s for s in ids_shards if ids_shards.count(s) > 1})
    out("  shards CI : %d ID(s) pour %d scénario(s)" % (len(ids_shards), len(scen)))
    if manquants:
        res.echec("shards CI : scénarios absents des shards : %s" % ", ".join(manquants))
    if inconnus:
        res.echec("shards CI : ID inconnus au registre : %s" % ", ".join(inconnus))
    if doublons_shards:
        res.echec("shards CI : ID en double entre shards : %s" % ", ".join(doublons_shards))
    tests = []
    tests_dir = ctx.root / "StressTest" / "Console" / "Tests"
    if tests_dir.is_dir():
        for p in sorted(tests_dir.glob("*.cs")):
            tests += re.findall(r"public static void (Test_\w+)", read_sig(p))
    out("  tests console Test_* : %d (le bilan de l'étape 9 fait foi)" % len(tests))

    # Comparaison README (avertissement seulement).
    readme = ctx.root / "README.md"
    if readme.is_file():
        texte = read_sig(readme)
        comparaisons = [
            (r"(\d+)\s+controls\b", len(ctx.controls), "contrôles"),
            (r"(\d+)\s+properties\b", tot_props, "propriétés"),
            (r"(\d+)\s+events\b", tot_ev, "événements"),
            (r"(\d+)\s+examples\b", cartes_exemple, "exemples (cartes CarteExemple)"),
        ]
        for motif, valeur, etiquette in comparaisons:
            m = re.search(motif, texte)
            if not m:
                out("  README : nombre « %s » non extractible par regex" % etiquette)
            elif int(m.group(1)) != valeur:
                res.avertir("README annonce %s %s, extraction %d (README mis à jour à la livraison, hors lot)"
                            % (m.group(1), etiquette, valeur))
            else:
                out("  README : %s = %d, concordant" % (etiquette, valeur))
    else:
        res.avertir("README.md introuvable : comparaison des compteurs impossible")


def _extraire_proprietes_rapport(data, controles):
    """Extrait l'ensemble de propriétés d'un gabarit JSON, formats tolérés :
    liste de chaînes (« Contrôle.Propriété » ou « Propriété »), liste d'objets
    {controle/control, propriete/property/nom/name}, dict contrôle -> liste,
    dict avec clé proprietes/properties. Retourne (mode, ensemble) ou
    (None, set()) si le format n'est pas reconnu."""
    qualifies, nus = set(), set()

    def visiter(obj):
        if isinstance(obj, str):
            m = re.match(r"^(\w+Custom)\.(\w+)$", obj.strip())
            if m and m.group(1) in controles:
                qualifies.add(obj.strip())
            elif re.match(r"^[A-Z][A-Za-z0-9_]*$", obj.strip()) and obj.strip() not in controles:
                nus.add(obj.strip())
        elif isinstance(obj, list):
            for item in obj:
                visiter(item)
        elif isinstance(obj, dict):
            nom = None
            for cle in ("propriete", "propriété", "property", "nom", "name"):
                if isinstance(obj.get(cle), str):
                    nom = obj[cle].strip()
                    break
            ctrl = None
            for cle in ("controle", "contrôle", "control", "classe", "class"):
                if isinstance(obj.get(cle), str):
                    ctrl = obj[cle].strip()
                    break
            if nom:
                if ctrl and ctrl in controles:
                    qualifies.add("%s.%s" % (ctrl, nom))
                elif re.match(r"^(\w+Custom)\.(\w+)$", nom):
                    qualifies.add(nom)
                else:
                    nus.add(nom)
            for cle, val in obj.items():
                if cle in controles and isinstance(val, list):
                    for item in val:
                        if isinstance(item, str):
                            qualifies.add("%s.%s" % (cle, item.strip()))
                        else:
                            visiter(item)
                elif cle.lower() in ("proprietes", "propriétés", "properties", "proprietes_api"):
                    visiter(val)
                elif isinstance(val, (dict, list)):
                    visiter(val)

    visiter(data)
    if qualifies:
        return "qualifié", qualifies
    if nus:
        return "nu", nus
    return None, set()


def etape6_gabarit(ctx, res):
    candidats = [
        p for p in iter_files(ctx.root, {".json"}, exclure_rapport=False)
        if "rapport-proprietes" in p.name.lower()
    ]
    if not candidats:
        res.statut = "SAUTEE"
        out("  aucun fichier *rapport-proprietes*.json sous le repo : comparaison sautée")
        out("  (le gabarit complet est produit à la livraison de la version, hors lot)")
        return
    if not ctx.controls:
        for p in sorted(ctx.model_dir.glob("*Custom.cs")):
            ctx.controls[p.stem] = extract_control(p)
    api_qualifie = {"%s.%s" % (nom, prop) for nom, c in ctx.controls.items() for prop in c["proprietes_api"]}
    api_nu = {prop for c in ctx.controls.values() for prop in c["proprietes_api"]}
    for p in candidats:
        out("  gabarit : %s" % rel(ctx.root, p))
        try:
            data = json.loads(p.read_text(encoding="utf-8-sig"))
        except (ValueError, OSError) as e:
            res.echec("%s : JSON illisible — %s" % (rel(ctx.root, p), e))
            continue
        mode, ensemble = _extraire_proprietes_rapport(data, set(ctx.controls))
        if mode is None:
            res.echec("%s : format non reconnu, ensemble de propriétés introuvable "
                      "(formats tolérés documentés dans _extraire_proprietes_rapport)" % rel(ctx.root, p))
            continue
        reference = api_qualifie if mode == "qualifié" else api_nu
        manquantes = sorted(reference - ensemble)
        surplus = sorted(ensemble - reference)
        out("  mode %s : gabarit %d propriété(s), extraction API %d" % (mode, len(ensemble), len(reference)))
        if manquantes:
            res.echec("%s : %d propriété(s) API absente(s) du gabarit : %s%s"
                      % (rel(ctx.root, p), len(manquantes), ", ".join(manquantes[:40]),
                         ", …" if len(manquantes) > 40 else ""))
        if surplus:
            res.echec("%s : %d propriété(s) du gabarit absente(s) de l'API : %s%s"
                      % (rel(ctx.root, p), len(surplus), ", ".join(surplus[:40]),
                         ", …" if len(surplus) > 40 else ""))
        if not manquantes and not surplus:
            out("  0 écart")


def etape7_baml(ctx, res):
    if not ctx.build_ok:
        res.statut = "SAUTEE"
        out("  build non effectué ou en échec : BAML non vérifiable sur des artefacts frais")
        return
    attendus = sorted([p.stem.lower() + ".baml" for p in ctx.model_dir.glob("*Custom.xaml")] + ["generic.baml"])
    bin_lib = ctx.artifacts / "bin" / "CustomObjectWPF"
    dlls = sorted(bin_lib.rglob("CustomObjectWPF.dll")) if bin_lib.is_dir() else []
    if not dlls:
        res.echec("aucune CustomObjectWPF.dll sous .verif/artifacts/bin/CustomObjectWPF")
        return
    par_tfm = {}
    for dll in dlls:
        m = re.search(r"(net\d+\.\d+-windows)", str(dll).replace("\\", "/"))
        tfm = m.group(1) if m else "?"
        if tfm not in par_tfm or dll.stat().st_mtime > par_tfm[tfm].stat().st_mtime:
            par_tfm[tfm] = dll
    for tfm in ("net6.0-windows", "net8.0-windows", "net10.0-windows"):
        if tfm not in par_tfm:
            res.echec("%s : DLL absente des artefacts" % tfm)
            continue
        data = par_tfm[tfm].read_bytes().lower()
        manquants = [e for e in attendus if e.encode() not in data and e.encode("utf-16-le") not in data]
        if manquants:
            res.echec("%s : %d/%d BAML présents — manquants : %s"
                      % (tfm, len(attendus) - len(manquants), len(attendus), ", ".join(manquants)))
        else:
            out("  %s : %d/%d BAML présents" % (tfm, len(attendus), len(attendus)))


def _verifier_fins_ligne(res, p, root, mode, bom_interdit):
    """mode CRLF : aucun LF seul ; mode LF : aucun CRLF."""
    data = p.read_bytes()
    bom = data.startswith(b"\xef\xbb\xbf")
    crlf = data.count(b"\r\n")
    lf_seul = data.count(b"\n") - crlf
    cr_seul = data.count(b"\r") - crlf
    nom = rel(root, p)
    if bom and bom_interdit:
        res.echec("%s : BOM UTF-8 présent (interdit)" % nom)
    if mode == "CRLF" and lf_seul:
        res.echec("%s : %d LF seul(s), CRLF attendu" % (nom, lf_seul))
    if mode == "LF" and crlf:
        res.echec("%s : %d CRLF, LF attendu" % (nom, crlf))
    if cr_seul:
        res.echec("%s : %d CR seul(s)" % (nom, cr_seul))
    return bom


def etape8_encodages(ctx, res):
    lib = ctx.root / "CustomObjectWPF"
    fichiers = [p for p in iter_files(ctx.root, {".cs", ".xaml"})
                if p.relative_to(ctx.root).parts[0] == "CustomObjectWPF"]
    for p in fichiers:
        _verifier_fins_ligne(res, p, ctx.root, "CRLF", bom_interdit=True)
    out("  librairie : %d fichier(s) .cs/.xaml vérifiés (CRLF, sans BOM)" % len(fichiers))
    csproj = lib / "CustomObjectWPF.csproj"
    if csproj.is_file():
        data = csproj.read_bytes()
        lf_seul = data.count(b"\n") - data.count(b"\r\n")
        out("  CustomObjectWPF.csproj : BOM %s (toléré), %d LF seul(s)"
            % ("présent" if data.startswith(b"\xef\xbb\xbf") else "absent", lf_seul))
        if lf_seul:
            res.avertir("CustomObjectWPF.csproj : fins de ligne LF (fichier d'outillage, avertissement seulement)")
    mwcs = ctx.root / "CustomObject" / "MainWindow.xaml.cs"
    if mwcs.is_file():
        if _verifier_fins_ligne(res, mwcs, ctx.root, "LF", bom_interdit=False):
            res.avertir("CustomObject/MainWindow.xaml.cs : BOM présent (LF respecté)")
        out("  MainWindow.xaml.cs : LF vérifié")
    else:
        res.echec("CustomObject/MainWindow.xaml.cs introuvable")
    readme = ctx.root / "README.md"
    if readme.is_file():
        if _verifier_fins_ligne(res, readme, ctx.root, "LF", bom_interdit=False):
            res.avertir("README.md : BOM présent (LF respecté)")
        out("  README.md : LF vérifié")
    else:
        res.echec("README.md introuvable")
    cahiers = sorted(ctx.root.glob("Cahier de règles*.md"))
    if not cahiers:
        res.echec("cahier de règles introuvable à la racine (Cahier de règles*.md)")
    for p in cahiers:
        if _verifier_fins_ligne(res, p, ctx.root, "LF", bom_interdit=False):
            res.avertir("%s : BOM présent (LF respecté)" % p.name)
        out("  %s : LF vérifié" % p.name)


def _run_console(ctx, dll, suffixe):
    code, sortie = run_cmd([ctx.dotnet, str(dll)], ctx.root, CONSOLE_TIMEOUT)
    (ctx.logs / ("09-console%s.log" % suffixe)).write_text(sortie, encoding="utf-8")
    m = re.search(r"Bilan\s*:\s*(\d+)\s*OK,\s*(\d+)\s*échec", sortie)
    echecs_lignes = [l.strip() for l in sortie.splitlines() if "[ÉCHEC]" in l or "[CRASH]" in l]
    return code, sortie, m, echecs_lignes


def _console_multi(ctx, res):
    """Console multi-cible 5 cibles (v0.2.3, demande Samuel 2026-12-20) :
    compile les 5 cibles (net472 compile seulement ici, runtime Windows), roule chaque runtime installé. Runtime
    absent = avertissement nommé, jamais un échec silencieux."""
    proj = ctx.root / "StressTest" / "ConsoleMulti" / "StressConsoleMulti.csproj"
    if not proj.is_file():
        res.avertir("console multi-cible : projet introuvable, étape sautée")
        return
    code, sortie = run_cmd([ctx.dotnet, "build", str(proj), "-c", "Release",
                            "--artifacts-path", str(ctx.artifacts), "--nologo", "-v:q"],
                           ctx.root, BUILD_TIMEOUT)
    (ctx.logs / "09-console-multi-build.log").write_text(sortie, encoding="utf-8")
    erreurs, _w = parse_msbuild(sortie, ctx.root)
    if code != 0 or erreurs:
        res.echec("console multi-cible : build en échec (code %s)" % code)
        for e in erreurs[:20]:
            out("    ERREUR %s" % e)
        return
    _c, runtimes = run_cmd([ctx.dotnet, "--list-runtimes"], ctx.root, 60)
    for tfm, majeur in (("netcoreapp3.1", "3."), ("net6.0", "6."), ("net8.0", "8."), ("net10.0", "10.")):
        dlls = sorted((ctx.artifacts / "bin" / "StressConsoleMulti").rglob(
            "StressConsole.dll"), key=lambda p: p.stat().st_mtime)
        dlls = [d for d in dlls if tfm in str(d)]
        if not dlls:
            res.echec("console multi-cible : DLL %s introuvable" % tfm)
            continue
        if ("Microsoft.NETCore.App " + majeur) not in runtimes:
            res.avertir("console multi-cible %s : compilée, runtime absent "
                        "ici, non roulée" % tfm)
            continue
        code, sortie, bilan, _e = _run_console(ctx, dlls[-1], "-multi-" + tfm)
        if bilan and int(bilan.group(2)) == 0 and code == 0:
            out("  console multi-cible %s : %s OK, 0 échec" % (tfm, bilan.group(1)))
        elif tfm == "netcoreapp3.1" and not bilan:
            # Runtime 3.1 sur Linux moderne : ICU/OpenSSL 1.1 absents
            # font avorter le processus avant tout bilan (prouvé
            # 2026-12-20 : 401/403 avec librairies locales, 2 écarts
            # d'environnement). Avertissement nommé, pas silencieux ;
            # la preuve 3.1 complète se fait sur Windows/CI.
            res.avertir("console multi-cible netcoreapp3.1 : runtime "
                        "présent mais environnement incomplet ici "
                        "(code %s, aucun bilan), non jugée" % code)
        else:
            res.echec("console multi-cible %s : bilan en échec (code %s)" % (tfm, code))


def etape9_console(ctx, res):
    if not ctx.build_ok:
        res.statut = "SAUTEE"
        out("  build non effectué ou en échec : console non exécutable sur des artefacts frais")
        return
    ctx.logs.mkdir(parents=True, exist_ok=True)
    proj = ctx.root / "StressTest" / "Console" / "StressConsole.csproj"
    code, sortie = run_cmd([ctx.dotnet, "build", str(proj), "-p:EnableWindowsTargeting=true",
                            "--artifacts-path", str(ctx.artifacts), "--nologo", "-v:q"],
                           ctx.root, BUILD_TIMEOUT)
    (ctx.logs / "09-console-build.log").write_text(sortie, encoding="utf-8")
    erreurs, _w = parse_msbuild(sortie, ctx.root)
    if code != 0 or erreurs:
        res.echec("console : build en échec (code %s) — journal : .verif/logs/09-console-build.log" % code)
        for e in erreurs[:20]:
            out("    ERREUR %s" % e)
        return
    bin_console = ctx.artifacts / "bin" / "StressConsole"
    dlls = sorted(bin_console.rglob("StressConsole.dll"), key=lambda p: p.stat().st_mtime) if bin_console.is_dir() else []
    if not dlls:
        res.echec("StressConsole.dll introuvable sous .verif/artifacts/bin/StressConsole")
        return
    dll = dlls[-1]
    code, sortie, bilan, echecs_lignes = _run_console(ctx, dll, "")
    if bilan and int(bilan.group(2)) == 0 and code == 0:
        out("  bilan : %s OK, 0 échec" % bilan.group(1))
        _console_multi(ctx, res)
        return
    # Premier passage en échec : relance unique (seuil temporel connu).
    out("  premier passage en échec (code %s%s) : relance unique (Test_Data_GeantPerf est sensible à la charge)"
        % (code, ", bilan %s OK / %s échec(s)" % (bilan.group(1), bilan.group(2)) if bilan else ", bilan introuvable"))
    for l in echecs_lignes[:20]:
        out("    %s" % l)
    code2, sortie2, bilan2, echecs2 = _run_console(ctx, dll, "-relance")
    if bilan2 and int(bilan2.group(2)) == 0 and code2 == 0:
        res.avertir("console : premier passage en échec, relance verte (%s OK) — flaky probable, sorties dans .verif/logs/09-console*.log" % bilan2.group(1))
        out("  bilan relance : %s OK, 0 échec" % bilan2.group(1))
        _console_multi(ctx, res)
        return
    if not bilan2:
        res.echec("console : bilan introuvable dans la sortie (code %s) — journal : .verif/logs/09-console-relance.log" % code2)
        for l in sortie2.splitlines()[-15:]:
            out("    %s" % l)
        return
    res.echec("console : bilan %s OK, %s échec(s) après relance — journal : .verif/logs/09-console-relance.log"
              % (bilan2.group(1), bilan2.group(2)))
    for l in echecs2[:30]:
        out("    %s" % l)


# --------------------------------------------------------------------------
# Programme principal
# --------------------------------------------------------------------------

# Bases framework « fermées DUCE » : types abstraits de
# PresentationCore déclarant des membres abstraits INTERNES
# (AddRefOnChannelCore, ReleaseOnChannelCore, GetHandleCore,
# GetChannelCountCore, GetChannelCore — types DUCE internes).
# Le pack de référence les omet (membres internes retirés) :
# un type concret dérivant d'elles compile à 0 erreur mais le
# chargeur CLR du runtime le refuse (TypeLoadException dans
# Assembly.GetTypes() — crash de démarrage du 2026-12-06,
# PinceauHostile : Brush). Preuve : sources dotnet/wpf
# Generated/Brush.cs:246-303 (idem Geometry, Transform,
# Drawing, ImageSource, Effect, CacheMode, bases 3D) et
# inspection des métadonnées du pack de référence (aucun de
# ces membres). Les bases qui implémentent les membres
# (BitmapSource, ShaderEffect, PathGeometry...) sont hors
# liste : dériver d'elles charge.
BASES_FERMEES_DUCE = {
    "System.Windows.Media.Brush",
    "System.Windows.Media.GradientBrush",
    "System.Windows.Media.TileBrush",
    "System.Windows.Media.ImageSource",
    "System.Windows.Media.Geometry",
    "System.Windows.Media.Transform",
    "System.Windows.Media.Drawing",
    "System.Windows.Media.CacheMode",
    "System.Windows.Media.Effects.Effect",
    "System.Windows.Media3D.Geometry3D",
    "System.Windows.Media3D.Transform3D",
    "System.Windows.Media3D.Material",
    "System.Windows.Media3D.Camera",
    "System.Windows.Media3D.Model3D",
    "System.Windows.Media3D.Rotation3D",
    "System.Windows.Media3D.Light",
}

_TYPECHECK_CSPROJ = """<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
</Project>
"""

_TYPECHECK_PROGRAM = """using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
// Usage: TypeCheck <dll> [<dll>...]
// Sortie par type: TYPE <plein nom> BASE <plein nom base ou -> ABSTRACT <0|1>
foreach (string path in args)
{
    using var fs = File.OpenRead(path);
    using var pe = new PEReader(fs);
    var md = pe.GetMetadataReader();
    string NomType(EntityHandle h)
    {
        if (h.IsNil) return "-";
        if (h.Kind == HandleKind.TypeDefinition)
        {
            var t = md.GetTypeDefinition((TypeDefinitionHandle)h);
            string ns = md.GetString(t.Namespace);
            return (ns.Length > 0 ? ns + "." : "") + md.GetString(t.Name);
        }
        if (h.Kind == HandleKind.TypeReference)
        {
            var t = md.GetTypeReference((TypeReferenceHandle)h);
            string ns = md.GetString(t.Namespace);
            return (ns.Length > 0 ? ns + "." : "") + md.GetString(t.Name);
        }
        return "?";
    }
    foreach (var th in md.TypeDefinitions)
    {
        var t = md.GetTypeDefinition(th);
        string ns = md.GetString(t.Namespace);
        string name = md.GetString(t.Name);
        string plein = (ns.Length > 0 ? ns + "." : "") + name;
        int abstrait = (t.Attributes & System.Reflection.TypeAttributes.Abstract) != 0 ? 1 : 0;
        Console.WriteLine($"TYPE {plein} BASE {NomType(t.BaseType)} ABSTRACT {abstrait}");
    }
}
"""

_SYNTHETIQUE_CSPROJ = """<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0-windows</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <FrameworkReference Include="Microsoft.WindowsDesktop.App" />
  </ItemGroup>
</Project>
"""

_SYNTHETIQUE_CODE = """using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows;
// Auto-test de la règle : MauvaisPinceau doit être signalé,
// BonBitmap ne doit pas l'être.
internal sealed class MauvaisPinceau : Brush
{
    protected override Freezable CreateInstanceCore() => new MauvaisPinceau();
}
internal sealed class BonBitmap : BitmapSource
{
    public override int PixelWidth => 1;
    public override int PixelHeight => 1;
    public override double DpiX => 96;
    public override double DpiY => 96;
    public override PixelFormat Format => PixelFormats.Bgra32;
    public override BitmapPalette? Palette => null;
    public override void CopyPixels(Array pixels, int stride, int offset) { }
    public override void CopyPixels(Int32Rect sourceRect, Array pixels, int stride, int offset) { }
    public override void CopyPixels(Int32Rect sourceRect, IntPtr buffer, int bufferSize, int stride) { }
    protected override Freezable CreateInstanceCore() => new BonBitmap();
}
"""


def _scanner_types(ctx, res, dlls):
    """Retourne {plein_nom: (base, abstrait)} ou None en cas d'échec."""
    dossier = ctx.verif / "typecheck"
    dossier.mkdir(parents=True, exist_ok=True)
    (dossier / "TypeCheck.csproj").write_text(_TYPECHECK_CSPROJ, encoding="utf-8")
    (dossier / "Program.cs").write_text(_TYPECHECK_PROGRAM, encoding="utf-8")
    code, sortie = run_cmd([ctx.dotnet, "build", str(dossier / "TypeCheck.csproj"),
                            "--artifacts-path", str(ctx.artifacts), "--nologo", "-v:q"],
                           ctx.root, BUILD_TIMEOUT)
    (ctx.logs / "10-typecheck-build.log").write_text(sortie, encoding="utf-8")
    if code != 0:
        res.echec("typecheck : build de l'aide métadonnées en échec — journal : .verif/logs/10-typecheck-build.log")
        return None
    aide = sorted((ctx.artifacts / "bin" / "TypeCheck").rglob("TypeCheck.dll"),
                  key=lambda p: p.stat().st_mtime)[-1]
    code, sortie = run_cmd([ctx.dotnet, str(aide)] + [str(d) for d in dlls], ctx.root, BUILD_TIMEOUT)
    (ctx.logs / "10-typecheck.log").write_text(sortie, encoding="utf-8")
    if code != 0:
        res.echec("typecheck : scan métadonnées en échec (code %s) — journal : .verif/logs/10-typecheck.log" % code)
        return None
    types = {}
    for ligne in sortie.splitlines():
        m = re.match(r"TYPE (\S+) BASE (\S+) ABSTRACT ([01])", ligne.strip())
        if m:
            types[m.group(1)] = (m.group(2), m.group(3) == "1")
    return types


def _types_refuses(types):
    """Types concrets dont la chaîne de bases atteint une base fermée DUCE."""
    refuses = []
    for nom, (base, abstrait) in sorted(types.items()):
        if abstrait:
            continue
        courant = base
        vus = set()
        while courant and courant != "-" and courant not in vus:
            if courant in BASES_FERMEES_DUCE:
                refuses.append((nom, courant))
                break
            vus.add(courant)
            courant = types.get(courant, (None, False))[0]
    return refuses


def etape10_types_chargeables(ctx, res):
    if not ctx.build_ok:
        res.statut = "SAUTEE"
        out("  build non effectué ou en échec : types non vérifiables sur des artefacts frais")
        return
    ctx.logs.mkdir(parents=True, exist_ok=True)
    dlls = []
    for projet, nom_dll in (("StressTest", "StressTest.dll"), ("CustomObjectWPF", "CustomObjectWPF.dll")):
        bin_dir = ctx.artifacts / "bin" / projet
        trouvees = sorted(bin_dir.rglob(nom_dll), key=lambda p: p.stat().st_mtime) if bin_dir.is_dir() else []
        if not trouvees:
            res.echec("%s : DLL absente des artefacts" % projet)
            return
        # Préférer le TFM net10.0-windows quand le chemin le nomme
        # (librairie multi-cible) ; StressTest (TFM unique) sort
        # sous bin/StressTest/debug/ sans nom de TFM.
        preferees = [d for d in trouvees if "net10.0-windows" in str(d).replace("\\", "/")]
        dlls.append(preferees[-1] if preferees else trouvees[-1])
    types = _scanner_types(ctx, res, dlls)
    if types is None:
        return
    refuses = _types_refuses(types)
    for nom, base in refuses:
        res.echec("%s dérive de %s (base fermée DUCE : membres abstraits internes non "
                  "implémentables hors PresentationCore — le chargeur CLR refusera ce type "
                  "au runtime malgré une compilation verte)" % (nom, base))
    out("  %d type(s) scannés (StressTest + librairie), %d refusé(s) par la règle DUCE"
        % (len(types), len(refuses)))

    # Auto-test discriminant : un mauvais type synthétique doit
    # être signalé, un bon (BitmapSource) ne doit pas l'être.
    dossier = ctx.verif / "typecheck-synthetique"
    dossier.mkdir(parents=True, exist_ok=True)
    (dossier / "Synthetique.csproj").write_text(_SYNTHETIQUE_CSPROJ, encoding="utf-8")
    (dossier / "Synthetique.cs").write_text(_SYNTHETIQUE_CODE, encoding="utf-8")
    code, sortie = run_cmd([ctx.dotnet, "build", str(dossier / "Synthetique.csproj"),
                            "-p:EnableWindowsTargeting=true",
                            "--artifacts-path", str(ctx.artifacts), "--nologo", "-v:q"],
                           ctx.root, BUILD_TIMEOUT)
    (ctx.logs / "10-synthetique-build.log").write_text(sortie, encoding="utf-8")
    if code != 0:
        res.echec("auto-test DUCE : build synthétique en échec — journal : .verif/logs/10-synthetique-build.log")
        return
    dll_synth = sorted((ctx.artifacts / "bin" / "Synthetique").rglob("Synthetique.dll"),
                       key=lambda p: p.stat().st_mtime)[-1]
    types_synth = _scanner_types(ctx, res, [dll_synth])
    if types_synth is None:
        return
    refuses_synth = {nom for nom, _b in _types_refuses(types_synth)}
    if "MauvaisPinceau" not in refuses_synth:
        res.echec("auto-test DUCE : MauvaisPinceau (Brush direct) non signalé — la règle ne discrimine plus")
    if "BonBitmap" in refuses_synth:
        res.echec("auto-test DUCE : BonBitmap (BitmapSource) signalé à tort — la règle sur-signale")
    if "MauvaisPinceau" in refuses_synth and "BonBitmap" not in refuses_synth:
        out("  auto-test DUCE : MauvaisPinceau signalé, BonBitmap épargné (règle discriminante)")


def etape11_coercition_freezable(ctx, res):
    # Transfert inter-thread des Freezables (triage run
    # 97c6278, FUZZ-01) : un Freezable non gelé créé sur un
    # thread d'arrière-plan et posé sur le thread UI lève au
    # premier rendu (EnsureConsistentDispatchers dans le
    # callback MediaContext), pas à la pose. La librairie
    # coerce chaque DP Freezable (FreezableHelper.Coercer)
    # et les DP héritées de chaque contrôle
    # (AppliquerCoercitionHeritees dans le constructeur
    # statique). Cette étape échoue si une DP Brush/
    # ImageSource future oublie la coercition ou si un
    # contrôle perd l'appel hérité.
    manquantes = []
    total = 0
    for p in sorted(ctx.model_dir.glob("*.cs")):
        texte = p.read_text(encoding="utf-8", errors="replace")
        for m in re.finditer(
                r"DependencyProperty\.Register(?:ReadOnly)?\(\s*nameof\((\w+)\),\s*typeof\((?:Media\.)?(Brush|ImageSource)\)",
                texte):
            total += 1
            # Métadonnées de l'enregistrement : jusqu'au
            # premier « )); » suivant (les défauts Gele(...)
            # contiennent des parenthèses imbriquées mais
            # pas de « )); » avant la fin de l'enregistrement
            # de la DP — le Coercer est le dernier argument).
            fin = texte.find("));", m.end())
            segment = texte[m.end():fin] if fin > 0 else ""
            if "FreezableHelper.Coercer" not in segment:
                manquantes.append("%s.%s" % (p.stem, m.group(1)))
    for nom in manquantes:
        res.echec("%s : DP Freezable sans FreezableHelper.Coercer (pose inter-thread = crash au rendu)"
                  % nom)
    out("  %d DP Freezable (Brush/ImageSource), %d sans coercition de transfert"
        % (total, len(manquantes)))

    sans_heritees = []
    for p in sorted(ctx.model_dir.glob("*Custom.cs")):
        texte = p.read_text(encoding="utf-8", errors="replace")
        if "AppliquerCoercitionHeritees(typeof(%s))" % p.stem not in texte:
            sans_heritees.append(p.stem)
    for nom in sans_heritees:
        res.echec("%s : AppliquerCoercitionHeritees absent du constructeur statique "
                  "(Background/BorderBrush/Foreground hérités non coercés)" % nom)
    out("  coercition héritées : %d contrôle(s) sans l'appel" % len(sans_heritees))

    # Gardes inter-thread DO non-Freezable (FUZZ-01,
    # 2026-12-07) : Style/template/sélecteur/contenu
    # étrangers refusés ou transférés à la coercition.
    # Jetons exigés dans Common.cs (AppliquerCoercitionHeritees
    # + coercitions), DP sensibles librairie coercées,
    # conteneurs étrangers écartés, sélecteur gardé
    # conscient de l'étranger. Auto-test discriminant :
    # la regex doit signaler un Media.ImageSource
    # synthétique sans coercition.
    commun = (ctx.model_dir / "Common.cs").read_text(encoding="utf-8", errors="replace")
    jetons = [
        "CoercerHeriteeAvec(FrameworkElement.StyleProperty, type, CoercerStyle)",
        "CoercerHeriteeAvec(FrameworkElement.FocusVisualStyleProperty, type, CoercerStyle)",
        "CoercerHeriteeAvec(FrameworkElement.DataContextProperty, type, CoercerContenu)",
        "CoercerHeriteeAvec(Controls.Control.TemplateProperty, type, CoercerTemplate)",
        "CoercerHeritee(UIElement.CacheModeProperty, type)",
        "CoercerHeritee(FrameworkElement.LayoutTransformProperty, type)",
        "is System.Windows.Threading.DispatcherObject objet && EstEtranger(objet)",
    ]
    for jeton in jetons:
        if jeton not in commun:
            res.echec("Common.cs : garde inter-thread absente : %s" % jeton)
    sensibles = [
        ("ExpanderCustom.cs", "Header", "FreezableHelper.CoercerContenu"),
        ("ExpanderCustom.cs", "HeaderTemplate", "FreezableHelper.CoercerTemplate"),
        ("ExpanderCustom.cs", "HeaderTemplateSelector", "FreezableHelper.CoercerSelecteur"),
        ("FilePickerCustom.cs", "ButtonContent", "FreezableHelper.CoercerContenu"),
        ("ToggleSwitchCustom.cs", "OnContent", "FreezableHelper.CoercerContenu"),
        ("ToggleSwitchCustom.cs", "OffContent", "FreezableHelper.CoercerContenu"),
        ("ToastCustom.cs", "Host", "FreezableHelper.CoercerContenu"),
        ("RichTextBoxCustom.cs", "Document", "CoerceDocumentValue"),
    ]
    for fichier, prop, garde in sensibles:
        texte = (ctx.model_dir / fichier).read_text(encoding="utf-8", errors="replace")
        m = re.search(r"nameof\(%s\).*?\n.*?\n.*?\n.*?\n" % prop, texte, re.S)
        segment = texte[m.start():m.start() + 600] if m else ""
        if garde not in segment:
            res.echec("%s.%s : garde inter-thread %s absente" % (fichier, prop, garde))
    for fichier in ("ListBoxCustom.cs", "TabControlCustom.cs", "HelpersInternes.cs"):
        texte = (ctx.model_dir / fichier).read_text(encoding="utf-8", errors="replace")
        if "IsItemItsOwnContainerOverride" not in texte or "FreezableHelper.EstEtranger" not in texte:
            res.echec("%s : IsItemItsOwnContainerOverride inter-thread absent" % fichier)
    texte_rtb = (ctx.model_dir / "RichTextBoxCustom.cs").read_text(encoding="utf-8", errors="replace")
    if "TransfererDocumentEtranger" not in texte_rtb or "FreezableHelper.EstEtranger(document)" not in texte_rtb:
        res.echec("RichTextBoxCustom.cs : transfert Document inter-thread absent")
    texte_lb = (ctx.model_dir / "ListBoxCustom.cs").read_text(encoding="utf-8", errors="replace")
    if "objetEtranger" not in texte_lb:
        res.echec("ListBoxCustom.cs : branche item étranger du sélecteur gardé absente")
    synth = 'DependencyProperty.Register(nameof(Ic), typeof(Media.ImageSource), typeof(X), new PropertyMetadata(null));'
    m_synth = re.search(
        r"DependencyProperty\.Register\(\s*nameof\((\w+)\),\s*typeof\((?:Media\.)?(Brush|ImageSource)\)",
        synth)
    if not m_synth or "FreezableHelper.Coercer" in synth:
        res.echec("auto-test étape 11 : Media.ImageSource synthétique sans coercition non signalée")
    else:
        out("  auto-test étape 11 : Media.ImageSource sans coercition signalée (règle discriminante)")
    out("  gardes DO non-Freezable : jetons, DP sensibles, conteneurs vérifiés")


def etape12_doc_template(ctx, res):
    """Étape 12 (Samuel, 2026-12-20) : doc, template, README et logs vérifiés
    mécaniquement, pour que les trous attrapés par Samuel (page en double,
    version périmée dans un README, comptes de couleurs faux, liens cassés,
    exemples copiables invalides) soient criés par le script avant le push,
    pas par lui après. Échecs = écarts prouvés ; le reste en avertissement."""
    import collections
    import zipfile
    root = ctx.root
    # Version courante depuis Version.cs (source de vérité code).
    version = None
    vpath = root / "CustomObjectWPF" / "Model" / "Version.cs"
    if vpath.is_file():
        m = re.search(r'Version\s*=\s*"(\d+\.\d+\.\d+)"', read_sig(vpath))
        if not m:
            m = re.search(r'"(\d+\.\d+\.\d+)"', read_sig(vpath))
        version = m.group(1) if m else None
    if not version:
        res.echec("étape 12 : version introuvable dans Version.cs")
        return
    out("  version courante (Version.cs) : %s" % version)
    # Pages Markdown : README EN/FR + docs/ + docs/fr/.
    pages = []
    for nom in ("README.md", "README.fr.md"):
        if (root / nom).is_file():
            pages.append(root / nom)
        else:
            res.echec("étape 12 : %s introuvable" % nom)
    docs = root / "docs"
    if docs.is_dir():
        pages += sorted(p for p in docs.rglob("*.md"))
    else:
        res.echec("étape 12 : dossier docs/ introuvable")
    textes = {}
    for p in pages:
        textes[p] = read_sig(p)
    en = [p for p in pages if "docs/fr" not in p.as_posix() and p.name != "README.fr.md"]
    fr = [p for p in pages if "docs/fr" in p.as_posix() or p.name == "README.fr.md"]
    out("  pages Markdown : %d (EN %d / FR %d)" % (len(pages), len(en), len(fr)))
    if len(en) != len(fr):
        res.echec("étape 12 : parité EN/FR brisée (%d EN / %d FR)" % (len(en), len(fr)))
    for p in en:
        if p.name == "README.md":
            jumelle = root / "README.fr.md"
        else:
            jumelle = root / "docs" / "fr" / p.relative_to(docs)
        if not jumelle.is_file():
            res.echec("étape 12 : jumelle française absente pour %s" % rel(root, p))
    # Bouton langue en tête de chaque page (10 premières lignes).
    for p in pages:
        tete = "\n".join(textes[p].splitlines()[:10])
        est_fr = "docs/fr" in p.as_posix() or p.name == "README.fr.md"
        mot = "English" if est_fr else "Français"
        if mot not in tete:
            res.echec("étape 12 : bouton langue (%s) absent en tête de %s" % (mot, rel(root, p)))
    # Exemples copiables invalides + version périmée.
    for p in pages:
        t = textes[p]
        if "Theme*" in t:
            res.echec("étape 12 : « Theme* » (clé inexistante, copiable invalide) dans %s" % rel(root, p))
        if "custom:" in t:
            res.echec("étape 12 : préfixe « custom: » non déclaré dans %s (liaison automatique sans préfixe)" % rel(root, p))
        for m in re.finditer(r"badge/version-v(\d+\.\d+\.\d+)", t):
            if m.group(1) != version:
                res.echec("étape 12 : badge version v%s != Version.cs %s dans %s" % (m.group(1), version, rel(root, p)))
        m = re.search(r"(?:Current documented version|Version documentée actuelle)\s*:\s*v(\d+\.\d+\.\d+)", t)
        if m and m.group(1) != version:
            res.echec("étape 12 : statut version documentée v%s != %s dans %s" % (m.group(1), version, rel(root, p)))
    # Liens internes (fichiers ; ancres non résolues ici, LICENSE à la racine).
    casses = 0
    for p in pages:
        # retirer les blocs de code et le code inline : [text](url) y est un exemple
        t = re.sub(r"```.*?```", "", textes[p], flags=re.S)
        t = re.sub(r"`[^`]*`", "", t)
        for lien in re.findall(r"\]\(([^)]+)\)", t):
            if lien.startswith(("http://", "https://", "mailto:", "#")):
                continue
            cible = lien.split("#")[0].strip()
            if not cible:
                continue
            dest = (p.parent / cible).resolve()
            try:
                dest.relative_to(root.resolve())
            except ValueError:
                continue
            if not dest.exists():
                casses += 1
                res.echec("étape 12 : lien interne cassé %s -> %s" % (rel(root, p), lien))
    if not casses:
        out("  liens internes : aucun cassé")
    # Doublons exacts de blocs longs dans une même page (page MessageBox 2026-12-20).
    for p in pages:
        blocs = [b.strip() for b in re.split(r"\n\s*\n", textes[p]) if len(b.strip()) > 200]
        vus = collections.Counter(blocs)
        for bloc, n in vus.items():
            if n > 1:
                res.echec("étape 12 : bloc répété %d fois dans %s : %s…" % (n, rel(root, p), bloc[:70].replace("\n", " ")))
    # Logs et Updates de la version courante.
    for chemin in ("CustomObjectWPF/Logs/Log-v%s.txt" % version,
                   "CustomObjectWPF/Updates/Updates-v%s.txt" % version):
        if not (root / chemin).is_file():
            res.echec("étape 12 : %s absent (logs/update à jour à chaque lot)" % chemin)
    # Template rapport vivant : couleurs comptées, légende concordante, OOXML strict.
    tpl = root / "CustomObject" / "Rapport" / "Rapport vXX - CustomObjectWPF (Template).docx"
    if not tpl.is_file():
        res.echec("étape 12 : template rapport introuvable à son emplacement vivant")
        return
    try:
        z = zipfile.ZipFile(tpl)
        if z.testzip() is not None:
            res.echec("étape 12 : template docx, zip corrompu")
            return
        doc = z.read("word/document.xml").decode("utf-8")
    except Exception as e:
        res.echec("étape 12 : template docx illisible (%s)" % e)
        return
    m = re.search(r'mc:Ignorable="([^"]+)"', doc)
    if m:
        for pref in m.group(1).split():
            if ("xmlns:%s=" % pref) not in doc:
                res.echec("étape 12 : template, namespace mc:Ignorable « %s » non déclaré (Word rejette)" % pref)
    paraids = re.findall(r'w14:paraId="([0-9A-Fa-f]+)"', doc)
    if len(paraids) != len(set(paraids)):
        res.echec("étape 12 : template, %d paraId en double" % (len(paraids) - len(set(paraids))))
    NS = {"w": "http://schemas.openxmlformats.org/wordprocessingml/2006/main"}
    W = "{%s}" % NS["w"]
    try:
        racine = ET.fromstring(doc.encode("utf-8"))
    except Exception as e:
        res.echec("étape 12 : template document.xml invalide (%s)" % e)
        return

    def texte_cellule(tc):
        return "".join(n.text or "" for n in tc.findall(".//w:t", NS))

    def fond_cellule(tc):
        tcPr = tc.find("w:tcPr", NS)
        if tcPr is None:
            return None
        sh = tcPr.find("w:shd", NS)
        return sh.get(W + "fill") if sh is not None else None

    comptes = collections.Counter()
    mixtes = 0
    tableaux_test = 0
    for ti, tbl in enumerate(racine.findall(".//w:tbl", NS)):
        lignes = tbl.findall("w:tr", NS)
        if not lignes:
            continue
        entete = [texte_cellule(c) for c in lignes[0].findall("w:tc", NS)]
        est_test = any("OK / Problème" in h for h in entete)
        if est_test:
            tableaux_test += 1
            if not any("Commentaire" in h for h in entete):
                res.echec("étape 12 : template tableau %d sans en-tête Commentaire" % ti)
            ci = [i for i, h in enumerate(entete) if h.strip() == "Commentaire"]
            ai = [i for i, h in enumerate(entete) if "dernière batch" in h]
            if ci and ai and ci[0] > ai[0]:
                res.echec("étape 12 : template tableau %d, Commentaire après les anciens commentaires" % ti)
        if ti == 0:
            continue  # légende : ses lignes colorées sont des exemples, pas des tests
        for r in lignes[1:]:
            fonds = [fond_cellule(c) for c in r.findall("w:tc", NS)]
            fonds = [f.upper() for f in fonds if f and f.upper() not in ("AUTO", "FFFFFF")]
            if not fonds:
                continue
            if len(set(fonds)) > 1:
                mixtes += 1
            else:
                comptes[fonds[0]] += 1
    if mixtes:
        res.echec("étape 12 : template, %d ligne(s) mixte(s)" % mixtes)
    out("  template : %d tableaux de test, couleurs %s" % (tableaux_test, dict(comptes)))
    # Légende concordante : les comptes annoncés doivent égaler les comptes réels.
    texte_tpl = "".join(n.text or "" for n in racine.findall(".//w:t", NS))
    for nom, fond in (("Orange", "F8CBAD"), ("Jaune", "FFE699"), ("Bleu", "BDD7EE")):
        m = re.search(nom + r"[^0-9]{0,80}?(\d[\d\s\u202f]*)\s*lignes", texte_tpl)
        if m:
            annonce = int(re.sub(r"\D", "", m.group(1)))
            if annonce != comptes.get(fond, 0):
                res.echec("étape 12 : template légende %s annonce %d lignes, compté %d"
                          % (nom, annonce, comptes.get(fond, 0)))
        else:
            res.avertir("étape 12 : template, compte %s introuvable dans la légende" % nom)
    if ("Version testée" in texte_tpl) and (version not in texte_tpl):
        res.echec("étape 12 : template, version testée != %s" % version)
    # Garde-fou (Samuel, 2026-12-22) : les binaires nuget-local ne sont
    # jamais commites (repo public, .gitignore *.nupkg/*.snupkg +
    # nuget-local/* sauf LISEZMOI.txt). Un .gitignore ne bloque que les
    # fichiers non suivis : une fois commite, Git suit le binaire pour
    # toujours et chaque repack salit le Git de Samuel. Les pushes par
    # API reconstruisent l'arbre sans appliquer le .gitignore, donc le
    # controle se fait sur l'index Git quand il existe.
    if (root / ".git").exists():
        try:
            proc = subprocess.run(
                ["git", "-C", str(root), "ls-files"],
                stdout=subprocess.PIPE, stderr=subprocess.DEVNULL,
                timeout=60)
            suivis = proc.stdout.decode("utf-8", "replace").splitlines()
        except Exception:
            suivis = []
        # Denylist élargie (audit PKG-09) : clés/secrets en plus des
        # binaires — une clé API NuGet ou un .snk suivi partirait dans
        # le repo public sans broncher. .env.example (sans valeur)
        # reste permis.
        def _interdit(s):
            bas = s.lower()
            nom = bas.rsplit("/", 1)[-1]
            return (bas.endswith((".nupkg", ".snupkg", ".snk", ".key",
                                  ".pem", ".pfx"))
                    or (nom.startswith(".env") and nom != ".env.example")
                    or nom.startswith("credentials")
                    or (s.startswith("nuget-local/")
                        and s != "nuget-local/LISEZMOI.txt"))
        interdits = [s for s in suivis if _interdit(s)]
        if interdits:
            for s in interdits:
                res.echec("étape 12 : binaire suivi par Git interdit "
                          "(retirer du suivi, pas du disque) : %s" % s)
        else:
            out("  suivi Git : aucun binaire nuget-local ni secret suivi")
    else:
        res.avertir("étape 12 : pas de .git ici, suivi Git des binaires "
                    "nuget-local non vérifiable dans cet arbre")
    # Anti-confusion NuGet (audit PKG-01) : le mapping de sources doit
    # rester en place, sinon CustomObjectWPF pourrait être restauré
    # depuis nuget.org (ID non publié, squattable).
    ncfg = root / "nuget.config"
    if ncfg.is_file():
        tcfg = read_sig(ncfg)
        if ("packageSourceMapping" not in tcfg
                or 'pattern="CustomObjectWPF"' not in tcfg):
            res.echec("étape 12 : packageSourceMapping CustomObjectWPF "
                      "absent de nuget.config (PKG-01)")
        else:
            out("  nuget.config : packageSourceMapping présent")
    # Générateurs de rapport (audit PKG-12) : la version affichée doit
    # être lue depuis Version.cs, jamais une constante figée.
    for rel_gen in ("StressTest/generer-rapport.py",
                    "TestApp/generer-rapport.py"):
        gen = root / rel_gen
        if not gen.is_file():
            res.echec("étape 12 : générateur introuvable : %s" % rel_gen)
            continue
        tgen = read_sig(gen)
        if re.search(r'VERSION_LIBRAIRIE\s*=\s*"', tgen):
            res.echec("étape 12 : VERSION_LIBRAIRIE figée en dur dans %s "
                      "(lire Version.cs, PKG-12)" % rel_gen)
        elif "Version.cs" not in tgen:
            res.echec("étape 12 : %s ne lit pas Version.cs (PKG-12)" % rel_gen)
    out("  générateurs rapport : version lue depuis Version.cs")
    # Métadonnées docx (audit PKG-13) : avertissement seulement — les
    # rapports déjà remplis/édités dans Word portent le nom du compte
    # Office ; les régénérés doivent être neutres. Le nom n'est jamais
    # imprimé ici.
    nb_docx_nom = 0
    for docx_path in sorted(root.rglob("*.docx")):
        if any(part in ("bin", "obj", ".verif") for part in docx_path.parts):
            continue
        try:
            with zipfile.ZipFile(docx_path) as z:
                core = z.read("docProps/core.xml").decode("utf-8", "replace")
        except Exception:
            continue
        m = re.search(r"<[^>]*lastModifiedBy[^>]*>([^<]*)", core)
        if m and m.group(1).strip() not in ("", "samikaz35"):
            nb_docx_nom += 1
    if nb_docx_nom:
        res.avertir("étape 12 : %d docx portent un lastModifiedBy non "
                    "neutre (nom du compte Office, PKG-13) — décision "
                    "Samuel : assumer, régénérer ou purger" % nb_docx_nom)
    else:
        out("  docx : métadonnées lastModifiedBy neutres")
    out("  doc/template/README/logs : contrôles terminés")


ETAPES = [
    (1, "Compilation (librairie 5 cibles + solution)", etape1_build),
    (2, "Parse XAML", etape2_parse),
    (3, "Balayage des ressources", etape3_balayage),
    (4, "Parité UiLanguage (StringTable FR/EN/DE/ES)", etape4_parite_uilanguage),
    (5, "Compteurs", etape5_compteurs),
    (6, "Gabarit 0 écart", etape6_gabarit),
    (7, "BAML dans les DLL", etape7_baml),
    (8, "Encodages", etape8_encodages),
    (9, "Console StressTest", etape9_console),
    (10, "Types chargeables (bases fermées DUCE)", etape10_types_chargeables),
    (11, "Coercition Freezable (transfert inter-thread)", etape11_coercition_freezable),
    (12, "Doc, template, README et logs", etape12_doc_template),
]


def main(argv=None):
    try:
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    except Exception:
        pass
    parser = argparse.ArgumentParser(
        prog="verifier-livraison.py",
        description="Vérification mécanique de livraison CustomObjectWPF (checklist §17) : "
                    "une commande, verdict VERT (sortie 0) ou ROUGE (sortie 1).",
    )
    parser.add_argument("--rapide", action="store_true",
                        help="étapes 1 à 5 seulement (build, parse, balayage, parité, compteurs)")
    parser.add_argument("--sans-build", action="store_true",
                        help="saute la compilation ; les étapes BAML et console (dépendantes du build) sont sautées aussi")
    parser.add_argument("--sans-console", action="store_true",
                        help="saute l'étape console StressTest")
    parser.add_argument("--racine", default=None,
                        help="racine du repo (défaut : dossier de ce script)")
    args = parser.parse_args(argv)

    root = pathlib.Path(args.racine).resolve() if args.racine else pathlib.Path(__file__).resolve().parent
    out("=== Vérification de livraison CustomObjectWPF ===")
    out("Racine : %s" % root)
    if not (root / "CustomObjectWPF" / "Model").is_dir() or not (root / "CustomObject.slnx").is_file():
        out("[ÉCHEC] racine invalide : CustomObjectWPF/Model ou CustomObject.slnx introuvable")
        out("Verdict : ROUGE")
        return 1

    actives = {n for n, _t, _f in ETAPES}
    if args.rapide:
        actives = {1, 2, 3, 4, 5}
    if args.sans_build:
        actives -= {1, 7, 9, 10}
    if args.sans_console:
        actives -= {9}

    ctx = Contexte(root, args)
    ctx.verif.mkdir(parents=True, exist_ok=True)
    resultats = []
    debut_total = time.time()
    for numero, titre, fonction in ETAPES:
        res = Resultat(numero, titre)
        out("")
        out("=== Étape %d/%d — %s ===" % (numero, len(ETAPES), titre))
        if numero not in actives:
            res.statut = "SAUTEE"
            raison = "--rapide" if args.rapide else ("--sans-build" if args.sans_build and numero in (1, 7, 9, 10) else "--sans-console")
            out("  sautée (%s)" % raison)
            resultats.append(res)
            continue
        debut = time.time()
        try:
            fonction(ctx, res)
        except Exception:
            res.echec("erreur interne du script (bug à corriger, pas un écart de l'arbre) :")
            for ligne in traceback.format_exc().splitlines()[-12:]:
                out("    %s" % ligne)
        res.duree = time.time() - debut
        for e in res.echecs:
            out("  ÉCHEC : %s" % e)
        for a in res.avertissements:
            out("  AVERTISSEMENT : %s" % a)
        out("[%s] Étape %d — %s (%.1f s)" % (res.verdict(), numero, titre, res.duree))
        resultats.append(res)

    total_echecs = sum(len(r.echecs) for r in resultats)
    total_avert = sum(len(r.avertissements) for r in resultats)
    out("")
    out("=== Résumé ===")
    for r in resultats:
        out("  Étape %d %-48s %s" % (r.numero, r.titre, r.verdict()))
    out("Durée totale : %.1f s" % (time.time() - debut_total))
    if total_echecs:
        out("Verdict : ROUGE — %d échec(s), %d avertissement(s). Code de sortie : 1" % (total_echecs, total_avert))
        code_sortie = 1
    else:
        out("Verdict : VERT — 0 échec, %d avertissement(s) à trier. Code de sortie : 0" % total_avert)
        code_sortie = 0
    try:
        (ctx.verif / "rapport-verification.txt").write_text("\n".join(_LINES) + "\n", encoding="utf-8")
        out("Rapport complet : .verif/rapport-verification.txt")
    except OSError:
        pass
    return code_sortie


if __name__ == "__main__":
    sys.exit(main())
