#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Extraction scriptée de la logique pure de CustomObjectWPF vers le
projet console de stress (LOT 5).

Principe : correspondance d'accolades sur les sources Model/*.cs
(lecture seule). Chaque méthode nommée est extraite telle quelle,
puis des adaptations MINIMALES et documentées sont appliquées par
remplacements exacts (chaque remplacement est vérifié : s'il n'est
pas trouvé, le script échoue bruyamment plutôt que de générer une
réplique silencieusement fausse).

Adaptations typiques :
  - un accès DependencyProperty (Maximum, Value...) devient un
    paramètre primitif ;
  - un type WPF (Color, InlineCollection...) devient un tuple /
    une liste de morceaux purs ;
  - SetCurrentValue / SetValue devient un retour de valeur ou une
    affectation de propriété du simulateur ;
  - la visibilité private/internal devient public (tests).

Chaque fichier généré porte en en-tête, pour chaque extraction :
« Extrait de <fichier>:<ligne> le <date> — adaptations : ... ».

Usage : python3 extraire.py   (depuis Console/)
Sortie : Extractions/*.g.cs (CRLF, UTF-8 sans BOM).
"""

import datetime
import pathlib
import re
import sys

ICI = pathlib.Path(__file__).resolve().parent
MODELE = ICI.parents[1] / "CustomObjectWPF" / "Model"
SORTIE = ICI / "Extractions"
DATE = datetime.date.today().isoformat()

_cache = {}


def lire_source(fichier: str) -> str:
    if fichier not in _cache:
        chemin = MODELE / fichier
        _cache[fichier] = chemin.read_text(encoding="utf-8")
    return _cache[fichier]


# ------------------------------------------------------------------
# Correspondance d'accolades (ignore commentaires, chaînes, chars)
# ------------------------------------------------------------------

def _fin_bloc(texte: str, debut: int) -> int:
    """Indice de l'accolade fermante correspondant à texte[debut] == '{'."""
    assert texte[debut] == "{"
    profondeur = 0
    i = debut
    n = len(texte)
    while i < n:
        c = texte[i]
        # Commentaires
        if c == "/" and i + 1 < n and texte[i + 1] == "/":
            j = texte.find("\n", i)
            i = n if j < 0 else j + 1
            continue
        if c == "/" and i + 1 < n and texte[i + 1] == "*":
            j = texte.find("*/", i + 2)
            assert j >= 0, "commentaire bloc non fermé"
            i = j + 2
            continue
        # Chaînes verbatim @"..." / $@"..." / @$"..."
        if c == "@" and i + 1 < n and texte[i + 1] == '"':
            i += 2
            while i < n:
                if texte[i] == '"':
                    if i + 1 < n and texte[i + 1] == '"':
                        i += 2
                        continue
                    i += 1
                    break
                i += 1
            continue
        if c == "$" and i + 2 < n and texte[i + 1] == "@" and texte[i + 2] == '"':
            i += 3
            while i < n:
                if texte[i] == '"':
                    if i + 1 < n and texte[i + 1] == '"':
                        i += 2
                        continue
                    i += 1
                    break
                i += 1
            continue
        # Chaînes ordinaires et interpolées $"..." (les trous { }
        # des cibles extraites ne contiennent ni chaîne ni accolade
        # non équilibrée : sauter la chaîne entière est sûr ici).
        if c == '"' or (c == "$" and i + 1 < n and texte[i + 1] == '"'):
            if c == "$":
                i += 1
            i += 1
            while i < n:
                if texte[i] == "\\":
                    i += 2
                    continue
                if texte[i] == '"':
                    i += 1
                    break
                i += 1
            continue
        # Littéraux char 'x', '\'', '\\', '\n'...
        if c == "'":
            i += 1
            while i < n:
                if texte[i] == "\\":
                    i += 2
                    continue
                if texte[i] == "'":
                    i += 1
                    break
                i += 1
            continue
        if c == "{":
            profondeur += 1
        elif c == "}":
            profondeur -= 1
            if profondeur == 0:
                return i
        i += 1
    raise AssertionError("accolade fermante introuvable")


def _ligne(texte: str, idx: int) -> int:
    return texte.count("\n", 0, idx) + 1


def extraire_declaration(fichier: str, ancre: str, expression: bool = False):
    """Méthode/type nommé : texte de l'ancre à l'accolade fermante.

    expression=True : membre à corps d'expression (=> ...;).
    Retourne (texte, ligne_debut).
    """
    texte = lire_source(fichier)
    idx = texte.find(ancre)
    assert idx >= 0, f"ancre introuvable dans {fichier} : {ancre!r}"
    ligne = _ligne(texte, idx)
    if expression:
        fin = texte.find(";", idx)
        assert fin >= 0
        return texte[idx:fin + 1], ligne
    accolade = texte.find("{", idx)
    assert accolade >= 0, f"pas d'accolade après {ancre!r} dans {fichier}"
    fin = _fin_bloc(texte, accolade)
    return texte[idx:fin + 1], ligne


def extraire_corps(fichier: str, ancre: str):
    """Corps (entre accolades) d'une méthode nommée."""
    texte = lire_source(fichier)
    idx = texte.find(ancre)
    assert idx >= 0, f"ancre introuvable dans {fichier} : {ancre!r}"
    ligne = _ligne(texte, idx)
    accolade = texte.find("{", idx)
    fin = _fin_bloc(texte, accolade)
    return texte[accolade + 1:fin], ligne


def extraire_extrait(fichier: str, debut: str, fin: str):
    """Texte de l'ancre de début à la fin de la ligne de l'ancre de fin."""
    texte = lire_source(fichier)
    idx = texte.find(debut)
    assert idx >= 0, f"ancre début introuvable dans {fichier} : {debut!r}"
    ligne = _ligne(texte, idx)
    j = texte.find(fin, idx)
    assert j >= 0, f"ancre fin introuvable dans {fichier} : {fin!r}"
    fin_ligne = texte.find("\n", j)
    return texte[idx:fin_ligne], ligne


def extraire_extrait_equilibre(fichier: str, debut: str):
    """Extrait commençant à l'ancre, jusqu'au retour de la profondeur
    d'accolades à 0 (inclut le bloc complet ouvert dans l'extrait)."""
    texte = lire_source(fichier)
    idx = texte.find(debut)
    assert idx >= 0, f"ancre introuvable dans {fichier} : {debut!r}"
    ligne = _ligne(texte, idx)
    accolade = texte.find("{", idx)
    fin = _fin_bloc(texte, accolade)
    return texte[idx:fin + 1], ligne


def appliquer(texte: str, remplacements, fichier: str):
    """Remplacements exacts vérifiés : (ancien, nouveau)."""
    for ancien, nouveau in remplacements or []:
        assert ancien in texte, (
            f"remplacement introuvable ({fichier}) : {ancien[:100]!r}")
        texte = texte.replace(ancien, nouveau)
    return texte


def appliquer_regex(texte: str, remplacements, fichier: str):
    """Remplacements par regex vérifiés : (motif, remplacement)."""
    for motif, nouveau in remplacements or []:
        texte, nb = re.subn(motif, nouveau, texte)
        assert nb >= 1, f"regex sans correspondance ({fichier}) : {motif}"
    return texte


def indenter_premiere_ligne(texte: str, espaces: int) -> str:
    if espaces == 0:
        return texte
    return " " * espaces + texte


# ------------------------------------------------------------------
# Blocs d'un fichier généré
#   ("texte", code)                                  : bloc manuel
#   ("methode", fichier, ancre, remp, remp_rx, adaptations, indent)
#   ("expression", fichier, ancre, remp, remp_rx, adaptations, indent)
#   ("corps", fichier, ancre, signature, remp, remp_rx, adaptations)
#   ("extrait", fichier, debut, fin, remp, remp_rx, adaptations, indent)
#   ("extrait_equilibre", fichier, debut, remp, remp_rx, adaptations, indent)
# ------------------------------------------------------------------

def rendre_bloc(bloc):
    genre = bloc[0]
    if genre == "texte":
        return bloc[1], None
    if genre in ("methode", "expression"):
        _, fichier, ancre, remp, remp_rx, adaptations, indent = bloc
        texte, ligne = extraire_declaration(
            fichier, ancre, expression=(genre == "expression"))
        texte = appliquer(texte, remp, fichier)
        texte = appliquer_regex(texte, remp_rx, fichier)
        entete = (f"// Extrait de {fichier}:{ligne} le {DATE} — "
                  f"adaptations : {adaptations}")
        return indenter_premiere_ligne(texte, indent), entete
    if genre == "corps":
        _, fichier, ancre, signature, remp, remp_rx, adaptations = bloc
        corps, ligne = extraire_corps(fichier, ancre)
        corps = appliquer(corps, remp, fichier)
        corps = appliquer_regex(corps, remp_rx, fichier)
        texte = signature + "\n    {" + corps + "    }"
        entete = (f"// Extrait de {fichier}:{ligne} le {DATE} — "
                  f"adaptations : {adaptations}")
        return texte, entete
    if genre == "extrait":
        _, fichier, debut, fin, remp, remp_rx, adaptations, indent = bloc
        texte, ligne = extraire_extrait(fichier, debut, fin)
        texte = appliquer(texte, remp, fichier)
        texte = appliquer_regex(texte, remp_rx, fichier)
        entete = (f"// Extrait de {fichier}:{ligne} le {DATE} — "
                  f"adaptations : {adaptations}")
        return indenter_premiere_ligne(texte, indent), entete
    if genre == "extrait_equilibre":
        _, fichier, debut, remp, remp_rx, adaptations, indent = bloc
        texte, ligne = extraire_extrait_equilibre(fichier, debut)
        texte = appliquer(texte, remp, fichier)
        texte = appliquer_regex(texte, remp_rx, fichier)
        entete = (f"// Extrait de {fichier}:{ligne} le {DATE} — "
                  f"adaptations : {adaptations}")
        return indenter_premiere_ligne(texte, indent), entete
    raise AssertionError(f"genre de bloc inconnu : {genre}")


TRAVAILS = []


def travail(fichier_sortie, usings, blocs):
    TRAVAILS.append((fichier_sortie, usings, blocs))


# ==================================================================
# 1. RatingCustom — ClampAndSnap + CoerceMaximum
# ==================================================================
travail("Rating.g.cs", ["System"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class RatingExtrait\n{\n"),
    ("methode", "RatingCustom.cs", "private double ClampAndSnap(double value)",
     [("private double ClampAndSnap(double value)",
       "public static double ClampAndSnap(double value, int maximum, bool allowHalfIcons)")],
     [(r"\bMaximum\b", "maximum"), (r"\bAllowHalfIcons\b", "allowHalfIcons")],
     "DP Maximum/AllowHalfIcons lus par la méthode -> paramètres primitifs ; "
     "visibilité public. Corps inchangé par ailleurs.", 4),
    ("methode", "RatingCustom.cs",
     "private static object CoerceMaximum(DependencyObject d, object baseValue)",
     [("private static object CoerceMaximum(DependencyObject d, object baseValue)",
       "public static int CoerceMaximum(int baseValue)"),
      ("int v = (int)baseValue;", "int v = baseValue;")],
     None,
     "callback de coercition DP -> fonction pure int->int (le cast (int)baseValue "
     "devient le paramètre) ; corps inchangé.", 4),
    ("texte", "}\n"),
])

# ==================================================================
# 2. RangeSliderCustom — coercitions + SliderCustom — ApplySnap
# ==================================================================
travail("RangeSlider.g.cs", ["System"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class RangeSliderExtrait\n{\n"),
    ("methode", "RangeSliderCustom.cs", "private double ClampLower(double value)",
     [("private double ClampLower(double value)",
       "public static double ClampLower(double value, double minimum, double upperValue, double maximum)")],
     [(r"\bMinimum\b", "minimum"), (r"\bUpperValue\b", "upperValue"),
      (r"\bMaximum\b", "maximum")],
     "DP Minimum/UpperValue/Maximum -> paramètres ; corps inchangé.", 4),
    ("methode", "RangeSliderCustom.cs", "private double ClampUpper(double value)",
     [("private double ClampUpper(double value)",
       "public static double ClampUpper(double value, double minimum, double lowerValue, double maximum)")],
     [(r"\bMinimum\b", "minimum"), (r"\bLowerValue\b", "lowerValue"),
      (r"\bMaximum\b", "maximum")],
     "DP Minimum/LowerValue/Maximum -> paramètres ; corps inchangé.", 4),
    ("methode", "RangeSliderCustom.cs",
     "private static object CoerceMinimum(DependencyObject d, object baseValue)",
     [("private static object CoerceMinimum(DependencyObject d, object baseValue)",
       "public static double CoerceMinimum(double baseValue)"),
      ("double v = (double)baseValue;", "double v = baseValue;")],
     None, "callback DP -> fonction pure double->double ; corps inchangé.", 4),
    ("methode", "RangeSliderCustom.cs",
     "private static object CoerceMaximum(DependencyObject d, object baseValue)",
     [("private static object CoerceMaximum(DependencyObject d, object baseValue)",
       "public static double CoerceMaximum(double baseValue, double minimum)"),
      ("double v = (double)baseValue;", "double v = baseValue;"),
      ("return d is RangeSliderCustom c && double.IsFinite(c.Minimum) && v < c.Minimum\n"
       "            ? c.Minimum\n"
       "            : v;",
       "return double.IsFinite(minimum) && v < minimum ? minimum : v;")],
     None,
     "callback DP -> fonction pure ; le test 'd is RangeSliderCustom c' "
     "(toujours vrai quand le callback roule sur le contrôle) est retiré, "
     "c.Minimum devient le paramètre minimum.", 4),
    ("methode", "RangeSliderCustom.cs",
     "private static object CoerceSmallChange(DependencyObject d, object baseValue)",
     [("private static object CoerceSmallChange(DependencyObject d, object baseValue)",
       "public static double CoerceSmallChange(double baseValue)"),
      ("double v = (double)baseValue;", "double v = baseValue;")],
     None, "callback DP -> fonction pure ; corps inchangé.", 4),
    ("methode", "RangeSliderCustom.cs",
     "private static object CoerceLargeChange(DependencyObject d, object baseValue)",
     [("private static object CoerceLargeChange(DependencyObject d, object baseValue)",
       "public static double CoerceLargeChange(double baseValue)"),
      ("double v = (double)baseValue;", "double v = baseValue;")],
     None, "callback DP -> fonction pure ; corps inchangé.", 4),
    ("methode", "RangeSliderCustom.cs",
     "private static object CoerceThumbSize(DependencyObject d, object baseValue)",
     [("private static object CoerceThumbSize(DependencyObject d, object baseValue)",
       "public static double CoerceThumbSize(double baseValue)"),
      ("double v = (double)baseValue;", "double v = baseValue;")],
     None, "callback DP -> fonction pure ; corps inchangé.", 4),
    ("texte", "}\n"),
])

travail("Slider.g.cs", ["System"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class SliderExtrait\n{\n"),
    ("methode", "SliderCustom.cs", "private double ApplySnap(double value)",
     [("private double ApplySnap(double value)",
       "public static double ApplySnap(double value, bool isSnapToTickEnabled, "
       "double tickFrequency, double minimum, double maximum)")],
     [(r"\bIsSnapToTickEnabled\b", "isSnapToTickEnabled"),
      (r"\bTickFrequency\b", "tickFrequency"),
      (r"\bMinimum\b", "minimum"), (r"\bMaximum\b", "maximum")],
     "propriétés héritées de Slider/RangeBase (IsSnapToTickEnabled, TickFrequency, "
     "Minimum, Maximum) -> paramètres. Le bornage [Minimum, Maximum] de RangeBase "
     "n'est PAS extrait (il vit dans WPF) : ApplySnap seul peut retourner une valeur "
     "hors bornes quand le snap est désactivé ou la fréquence invalide.", 4),
    ("methode", "SliderCustom.cs",
     "private static object CoerceThumbSize(DependencyObject d, object baseValue)",
     [("private static object CoerceThumbSize(DependencyObject d, object baseValue)",
       "public static double CoerceThumbSize(double baseValue)"),
      ("double v = (double)baseValue;", "double v = baseValue;")],
     None, "callback DP -> fonction pure ; corps inchangé.", 4),
    ("methode", "SliderCustom.cs",
     "private static object CoerceTrackHeight(DependencyObject d, object baseValue)",
     [("private static object CoerceTrackHeight(DependencyObject d, object baseValue)",
       "public static double CoerceTrackHeight(double baseValue)"),
      ("double v = (double)baseValue;", "double v = baseValue;")],
     None, "callback DP -> fonction pure ; corps inchangé.", 4),
    ("texte", "}\n"),
])

# ==================================================================
# 3. NumericUpDownCustom — Clamp, CommitText, SyncTextFromValue
# ==================================================================
travail("Numeric.g.cs", ["System", "System.Globalization"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class NumericExtrait\n{\n"),
    ("methode", "NumericUpDownCustom.cs", "private double Clamp(double value)",
     [("private double Clamp(double value)",
       "public static double Clamp(double value, double minimum, double maximum)")],
     [(r"\bMinimum\b", "minimum"), (r"\bMaximum\b", "maximum")],
     "DP Minimum/Maximum -> paramètres ; corps inchangé.", 4),
    ("corps", "NumericUpDownCustom.cs", "private void CommitText()",
     "    public static bool EssayerCommit(string? texte, CultureInfo culture, out double valeur)",
     [("if (_valueBox == null) return;", "valeur = 0;"),
      ("double.TryParse(_valueBox.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out double parsed)",
       "double.TryParse(texte, NumberStyles.Float, culture, out double parsed)"),
      ("SetCurrentValue(ValueProperty, parsed);", "valeur = parsed;\n            return true;"),
      ("SyncTextFromValue();", "return false;")],
     None,
     "corps de CommitText : _valueBox.Text -> paramètre texte ; CurrentCulture -> "
     "paramètre culture (valeur au moment de l'appel) ; SetCurrentValue(ValueProperty, "
     "parsed) -> retour de parsed (l'appelant applique Clamp, comme CoerceValue le "
     "faisait) ; SyncTextFromValue() final (reformatage d'affichage) -> return false "
     "(texte invalide = valeur inchangée)."),
    ("corps", "NumericUpDownCustom.cs", "private void SyncTextFromValue()",
     "    public static string Formater(double valeur, string? format, CultureInfo culture)",
     [("if (_valueBox == null) return;\n", ""),
      ("_valueBox.Text = Format != null\n"
       "            ? Value.ToString(Format, CultureInfo.CurrentCulture)\n"
       "            : Value.ToString(CultureInfo.CurrentCulture);",
       "return format != null\n"
       "            ? valeur.ToString(format, culture)\n"
       "            : valeur.ToString(culture);")],
     None,
     "corps de SyncTextFromValue : affectation _valueBox.Text -> retour ; DP "
     "Value/Format et CurrentCulture -> paramètres. Aucun try/catch ajouté "
     "(l'original n'en a pas)."),
    ("texte", "    public static double Incrementer(double valeur, double increment, "
              "double minimum, double maximum)\n    {\n"),
    ("extrait", "NumericUpDownCustom.cs",
     "SetCurrentValue(ValueProperty, Value + Increment);",
     "SetCurrentValue(ValueProperty, Value + Increment);",
     [("SetCurrentValue(ValueProperty, Value + Increment);",
       "return Clamp(valeur + increment, minimum, maximum);")],
     None,
     "pose du bouton + / flèche haut (SetCurrentValue(Value + Increment), suivie "
     "dans l'original de la coercition Clamp) -> retour de Clamp(valeur + "
     "increment). Le pas négatif (Value - Increment) est le même appel avec un "
     "increment négatif.", 8),
    ("texte", "    }\n}\n"),
])

# ==================================================================
# 4. PaginationCustom — ComputeVisiblePages + coercitions
# ==================================================================
travail("Pagination.g.cs", ["System", "System.Collections.Generic"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class PaginationExtrait\n{\n"),
    ("methode", "PaginationCustom.cs", "private List<int?> ComputeVisiblePages()",
     [("private List<int?> ComputeVisiblePages()",
       "public static List<int?> ComputeVisiblePages(int currentPage, int totalPages, int maxVisiblePages)")],
     [(r"\bTotalPages\b", "totalPages"), (r"\bMaxVisiblePages\b", "maxVisiblePages"),
      (r"\bCurrentPage\b", "currentPage")],
     "DP CurrentPage/TotalPages/MaxVisiblePages -> paramètres ; corps inchangé. "
     "Dans l'original, CurrentPage lu ici est la valeur EFFECTIVE (déjà bornée "
     "par CoerceCurrentPage) : les tests composent les deux.", 4),
    ("methode", "PaginationCustom.cs",
     "private static object CoerceCurrentPage(DependencyObject d, object baseValue)",
     [("private static object CoerceCurrentPage(DependencyObject d, object baseValue)",
       "public static int CoerceCurrentPage(int page, int totalPages)"),
      ("if (d is not PaginationCustom c) return baseValue;\n        int page = (int)baseValue;\n"
       "        return c.TotalPages < 1 ? page : Math.Max(1, Math.Min(c.TotalPages, page));",
       "return totalPages < 1 ? page : Math.Max(1, Math.Min(totalPages, page));")],
     None,
     "callback DP -> fonction pure ; le garde 'd is not PaginationCustom' "
     "(toujours faux quand le callback roule) est retiré.", 4),
    ("methode", "PaginationCustom.cs",
     "private static object CoerceTotalPages(DependencyObject d, object baseValue)",
     [("private static object CoerceTotalPages(DependencyObject d, object baseValue)",
       "public static int CoerceTotalPages(int baseValue)"),
      ("return Math.Max(0, (int)baseValue);", "return Math.Max(0, baseValue);")],
     None, "callback DP -> fonction pure ; corps inchangé.", 4),
    ("methode", "PaginationCustom.cs",
     "private static object CoerceMaxVisiblePages(DependencyObject d, object baseValue)",
     [("private static object CoerceMaxVisiblePages(DependencyObject d, object baseValue)",
       "public static int CoerceMaxVisiblePages(int baseValue)"),
      ("return Math.Max(0, (int)baseValue);", "return Math.Max(0, baseValue);")],
     None, "callback DP -> fonction pure ; corps inchangé.", 4),
    ("texte", "}\n"),
])

# ==================================================================
# 5. DataHelper — ParseData / SerializeData / Get / Set / Remove
# ==================================================================
travail("DataHelper.g.cs", ["System", "System.Collections.Generic"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class DataHelperExtrait\n{\n"),
    ("methode", "DataHelper.cs",
     "private static Dictionary<string, string> ParseData(string? data)",
     [("private static Dictionary<string, string> ParseData(string? data)",
       "public static Dictionary<string, string> ParseData(string? data)")],
     None, "verbatim (visibilité public).", 4),
    ("methode", "DataHelper.cs",
     "private static string? SerializeData(Dictionary<string, string> paires)",
     [("private static string? SerializeData(Dictionary<string, string> paires)",
       "public static string? SerializeData(Dictionary<string, string> paires)")],
     None, "verbatim (visibilité public).", 4),
    ("corps", "DataHelper.cs",
     "public static string? GetDataValue(DependencyObject element, string name)",
     "    public static string? GetDataValue(string? data, string name)",
     [("ArgumentNullException.ThrowIfNull(element);\n", ""),
      ("ParseData(GetData(element))", "ParseData(data)")],
     None,
     "corps de GetDataValue : la chaîne attachée (GetData(element)) devient le "
     "paramètre data ; le garde élément null est retiré (pas d'élément ici)."),
    ("corps", "DataHelper.cs",
     "public static void SetDataValue(DependencyObject element, string name, string value)",
     "    public static string? SetDataValue(string? data, string name, string? value)",
     [("ArgumentNullException.ThrowIfNull(element);\n", ""),
      ("if (string.IsNullOrWhiteSpace(name)) return;",
       "if (string.IsNullOrWhiteSpace(name)) return data;"),
      ("ParseData(GetData(element))", "ParseData(data)"),
      ("SetData(element, SerializeData(paires));", "return SerializeData(paires);")],
     None,
     "corps de SetDataValue : SetData(element, ...) -> retour de la nouvelle "
     "chaîne ; nom vide -> retourne data inchangée (l'original ne touche à rien)."),
    ("corps", "DataHelper.cs",
     "public static bool RemoveDataValue(DependencyObject element, string name)",
     "    public static bool RemoveDataValue(string? data, string name, out string? nouveauData)",
     [("ArgumentNullException.ThrowIfNull(element);", "nouveauData = data;"),
      ("ParseData(GetData(element))", "ParseData(data)"),
      ("SetData(element, SerializeData(paires));", "nouveauData = SerializeData(paires);")],
     None,
     "corps de RemoveDataValue : SetData(element, ...) -> paramètre out "
     "nouveauData (inchangé quand le retour est faux, comme l'original)."),
    ("corps", "DataHelper.cs",
     "public static bool HasDataValue(DependencyObject element, string name)",
     "    public static bool HasDataValue(string? data, string name)",
     [("ArgumentNullException.ThrowIfNull(element);\n", ""),
      ("ParseData(GetData(element))", "ParseData(data)")],
     None, "corps de HasDataValue : GetData(element) -> paramètre data."),
    ("corps", "DataHelper.cs",
     "private static void OnDataChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)",
     "    public static List<string> ClesChangees(string? ancienData, string? nouveauData)",
     [("Dictionary<string, string> ancien = ParseData(e.OldValue as string);",
       "Dictionary<string, string> ancien = ParseData(ancienData);"),
      ("Dictionary<string, string> nouveau = ParseData(e.NewValue as string);",
       "Dictionary<string, string> nouveau = ParseData(nouveauData);"),
      ("if (changees.Count == 0) return;\n"
       "        if (changees.Count == 1)\n"
       "        {\n"
       "            string cle = changees[0];\n"
       "            ancien.TryGetValue(cle, out string? vAncien);\n"
       "            nouveau.TryGetValue(cle, out string? vNouveau);\n"
       "            if (!SilentUpdate.IsSilent) DataChanged?.Invoke(null, new DataChangedEventArgs(d, cle, vAncien, vNouveau));\n"
       "        }\n"
       "        else\n"
       "        {\n"
       "            if (!SilentUpdate.IsSilent) DataChanged?.Invoke(null, new DataChangedEventArgs(d, null, null, null));\n"
       "        }",
       "return changees;")],
     None,
     "corps de OnDataChanged tronqué après le calcul de 'changees' : le "
     "déclenchement de l'événement DataChanged (qui suit dans l'original) est "
     "remplacé par le retour de la liste des clés changées (0 = pas "
     "d'événement, 1 = événement précis, >1 = événement global)."),
    ("texte", "}\n"),
])

# ==================================================================
# 6. ColorPickerCustom — TryParseHex / ToHex
# ==================================================================
travail("ColorPicker.g.cs", ["System", "System.Globalization"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class ColorPickerExtrait\n{\n"),
    ("methode", "ColorPickerCustom.cs",
     "public static bool TryParseHex(string? texte, out Media.Color couleur)",
     [("public static bool TryParseHex(string? texte, out Media.Color couleur)",
       "public static bool TryParseHex(string? texte, out uint argb)"),
      ("couleur = Media.Colors.Black;", "argb = 0xFF000000u;"),
      ("couleur = Media.Color.FromRgb(\n"
       "            (byte)((valeur >> 16) & 0xFF),\n"
       "            (byte)((valeur >> 8) & 0xFF),\n"
       "            (byte)(valeur & 0xFF));",
       "argb = 0xFF000000u\n"
       "            | ((uint)((valeur >> 16) & 0xFF) << 16)\n"
       "            | ((uint)((valeur >> 8) & 0xFF) << 8)\n"
       "            | (uint)(valeur & 0xFF);")],
     None,
     "Media.Color -> uint ARGB (0xAARRGGBB) : Colors.Black -> 0xFF000000, "
     "Color.FromRgb(r,g,b) -> 0xFF000000 | r<<16 | g<<8 | b avec les mêmes "
     "décalages que l'original. Le reste (Trim, #, expansion 3 chiffres, "
     "TryParse HexNumber invariant) est inchangé.", 4),
    ("methode", "ColorPickerCustom.cs", "public static string ToHex(Media.Color couleur)",
     [("public static string ToHex(Media.Color couleur)",
       "public static string ToHex(uint argb)"),
      ("couleur.R", "((argb >> 16) & 0xFF)"),
      ("couleur.G", "((argb >> 8) & 0xFF)"),
      ("couleur.B", "(argb & 0xFF)")],
     None,
     "Media.Color -> uint ARGB : .R/.G/.B -> extractions par décalage. "
     "L'alpha est ignoré, comme l'original (format #RRGGBB).", 4),
    ("texte", "}\n"),
])

# ==================================================================
# 7. AutoCompleteBoxCustom — GetDisplayText / MatchesFilter / filtre
# ==================================================================
travail("AutoComplete.g.cs",
        ["System", "System.Collections.Generic"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"),
    ("methode", "AutoCompleteBoxCustom.cs", "public enum AutoCompleteFilterMode",
     None, None, "verbatim (énumération du mode de filtrage).", 0),
    ("texte", "\npublic static class AutoCompleteExtrait\n{\n"),
    ("methode", "AutoCompleteBoxCustom.cs", "private string GetDisplayText(object? item)",
     [("private string GetDisplayText(object? item)",
       "public static string GetDisplayText(object? item, string? displayMemberPath)")],
     [(r"\bDisplayMemberPath\b", "displayMemberPath")],
     "DP DisplayMemberPath -> paramètre ; la réflexion "
     "(GetType().GetProperty(...).GetValue) est inchangée, sans try/catch "
     "ajouté.", 4),
    ("methode", "AutoCompleteBoxCustom.cs",
     "private bool MatchesFilter(object item, string filtre)",
     [("private bool MatchesFilter(object item, string filtre)",
       "public static bool MatchesFilter(object item, string filtre, "
       "AutoCompleteFilterMode filterMode, string? displayMemberPath)"),
      ("string texte = GetDisplayText(item);",
       "string texte = GetDisplayText(item, displayMemberPath);")],
     [(r"\bFilterMode\b", "filterMode")],
     "DP FilterMode/DisplayMemberPath -> paramètres ; comparaisons "
     "OrdinalIgnoreCase inchangées.", 4),
    ("texte", "    public static List<object?> Filtrer(IEnumerable<object?>? itemsSource, "
              "string filtre, int maxSuggestions, AutoCompleteFilterMode filterMode, "
              "string? displayMemberPath)\n    {\n"),
    ("extrait_equilibre", "AutoCompleteBoxCustom.cs", "_suggestions.Clear();",
     [("_suggestions.Clear();", "var resultats = new List<object?>();"),
      ("if (ItemsSource != null)", "if (itemsSource != null)"),
      ("string filtre = Text ?? string.Empty;\n", ""),
      ("int limite = MaxSuggestions <= 0 ? int.MaxValue : MaxSuggestions;",
       "int limite = maxSuggestions <= 0 ? int.MaxValue : maxSuggestions;"),
      ("foreach (object? item in ItemsSource)",
       "foreach (object? item in itemsSource)"),
      ("if (_suggestions.Count >= limite) break;",
       "if (resultats.Count >= limite) break;"),
      ("if (MatchesFilter(item, filtre)) _suggestions.Add(item);",
       "if (MatchesFilter(item, filtre, filterMode, displayMemberPath)) resultats.Add(item);")],
     None,
     "boucle de filtrage de RefreshSuggestions : _suggestions -> liste "
     "retournée, Text -> paramètre filtre, DP -> paramètres. Les gardes UI "
     "(_listBox == null, _isChoosing) et l'ouverture de la Popup, qui "
     "encadrent la boucle dans l'original, sont hors extraction (affichage).", 8),
    ("texte", "        return resultats;\n    }\n}\n"),
])

# ==================================================================
# 8. Regex : TextBoxCustom.InputMask, PasswordBox/Reveal.CustomRegex
#    + force du mot de passe (PasswordRevealCustom.ComputeStrength)
# ==================================================================
travail("RegexValidation.g.cs",
        ["System", "System.Text.RegularExpressions"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "// Simulateur du couple CompileMask/ValidateText de TextBoxCustom :\n"
              "// les DP InputMask/Text/ErrorMessage deviennent des propriétés,\n"
              "// IsValid (DP en lecture seule) et le texte d'erreur deviennent\n"
              "// des propriétés posées par ValidateText.\n"
              "public sealed class MasqueTexteSim\n{\n"
              "    public string? InputMask { get; set; }\n"
              "    public string Text { get; set; } = string.Empty;\n"
              "    public string? ErrorMessage { get; set; }\n"
              "    public bool IsValid { get; private set; } = true;\n"
              "    public string MessageErreur { get; private set; } = string.Empty;\n"
              "    private Regex? _maskRegex;\n"
              "    private bool _maskInvalid;\n\n"),
    ("methode", "TextBoxCustom.cs", "private void CompileMask()",
     [("private void CompileMask()", "public void CompileMask()")],
     None,
     "verbatim sauf visibilité. Le Regex est construit sans timeout "
     "(RegexOptions.None, comme l'original).", 4),
    ("methode", "TextBoxCustom.cs", "private void ValidateText()",
     [("private void ValidateText()", "public void ValidateText()"),
      ("SetValue(IsValidPropertyKey, valid);", "IsValid = valid;"),
      ("if (_errorTextBlock != null) _errorTextBlock.Text = message;",
       "MessageErreur = message;")],
     None,
     "SetValue(IsValidPropertyKey, valid) -> affectation IsValid ; écriture "
     "dans le TextBlock d'erreur -> MessageErreur. Logique de décision "
     "inchangée.", 4),
    ("texte", "}\n\n"
              "// Simulateur du couple CompileCustomRegex/ValidateCustomRegex\n"
              "// de PasswordBoxCustom (DP -> propriétés, mêmes noms).\n"
              "public sealed class RegexMotDePasseSim\n{\n"
              "    public string? CustomRegex { get; set; }\n"
              "    public string Password { get; set; } = string.Empty;\n"
              "    public bool IsValid { get; private set; } = true;\n"
              "    public bool IsRegexValid { get; private set; } = true;\n"
              "    public string? RegexError { get; private set; }\n"
              "    private Regex? _customRegex;\n"
              "    private bool _customRegexInvalid;\n"
              "    private string? _customRegexError;\n\n"),
    ("methode", "PasswordBoxCustom.cs", "private void CompileCustomRegex()",
     [("private void CompileCustomRegex()", "public void CompileCustomRegex()")],
     None, "verbatim sauf visibilité (Regex sans timeout, comme l'original).", 4),
    ("methode", "PasswordBoxCustom.cs", "private void ValidateCustomRegex()",
     [("private void ValidateCustomRegex()", "public void ValidateCustomRegex()")],
     None,
     "verbatim sauf visibilité : l'original pose IsValid/IsRegexValid/"
     "RegexError par leurs wrappers CLR, repris ici comme propriétés.", 4),
    ("texte", "}\n\n"
              "// Même couple, extrait de PasswordRevealCustom (code dupliqué\n"
              "// dans la librairie : extrait séparément pour vérifier les deux).\n"
              "public sealed class RegexMotDePasseRevealSim\n{\n"
              "    public string? CustomRegex { get; set; }\n"
              "    public string? Password { get; set; }\n"
              "    public bool IsValid { get; private set; } = true;\n"
              "    public bool IsRegexValid { get; private set; } = true;\n"
              "    public string? RegexError { get; private set; }\n"
              "    private Regex? _customRegex;\n"
              "    private bool _customRegexInvalid;\n"
              "    private string? _customRegexError;\n\n"),
    ("methode", "PasswordRevealCustom.cs", "private void CompileCustomRegex()",
     [("private void CompileCustomRegex()", "public void CompileCustomRegex()")],
     None, "verbatim sauf visibilité.", 4),
    ("methode", "PasswordRevealCustom.cs", "private void ValidateCustomRegex()",
     [("private void ValidateCustomRegex()", "public void ValidateCustomRegex()"),
      ("_customRegex.IsMatch(Password)", "_customRegex.IsMatch(Password ?? string.Empty)")],
     None,
     "verbatim sauf visibilité et garde null sur Password (inatteignable à "
     "cet endroit : la branche IsNullOrEmpty précède).", 4),
    ("texte", "}\n"),
])

travail("PasswordStrength.g.cs",
        ["System", "System.Text.RegularExpressions"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"),
    ("methode", "PasswordRevealCustom.cs", "public enum PasswordStrength",
     None, None, "verbatim.", 0),
    ("texte", "\npublic static class ForceMotDePasseExtrait\n{\n"),
    ("extrait", "PasswordRevealCustom.cs",
     "private static readonly Regex LowerRegex",
     "private static readonly Regex SpecialRegex",
     None, None,
     "les 4 regex de types de caractères, verbatim.", 4),
    ("methode", "PasswordRevealCustom.cs",
     "private static PasswordStrength ComputeStrength(string password)",
     [("private static PasswordStrength ComputeStrength(string password)",
       "public static PasswordStrength ComputeStrength(string password)")],
     None, "verbatim sauf visibilité.", 4),
    ("texte", "}\n"),
])

# ==================================================================
# 9. TagBoxCustom — TryAddTag / AddTagsFromText / RemoveTag
# ==================================================================
travail("TagBox.g.cs", ["System", "System.Collections.Generic"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "// Simulateur TagBox : ObservableCollection<string> -> List<string>\n"
              "// (Contains/Add/Remove/Count ont la même sémantique pour des\n"
              "// chaînes : égalité ordinale par défaut dans les deux cas).\n"
              "public sealed class TagBoxSim\n{\n"
              "    public List<string>? Tags { get; set; } = new();\n"
              "    public bool AllowDuplicates { get; set; }\n"
              "    public int MaxTags { get; set; }\n\n"),
    ("methode", "TagBoxCustom.cs", "public bool TryAddTag(string? texte)",
     None, None, "verbatim.", 4),
    ("methode", "TagBoxCustom.cs", "public int AddTagsFromText(string? texte)",
     None, None, "verbatim.", 4),
    ("methode", "TagBoxCustom.cs", "public bool RemoveTag(string tag)",
     None, None, "verbatim.", 4),
    ("texte", "}\n"),
])

# ==================================================================
# 10. RichTextBoxCustom — Segmenter + correspondance + inline
# ==================================================================
travail("Markdown.g.cs", ["System", "System.Collections.Generic", "System.Linq"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class MarkdownExtrait\n{\n"),
    ("methode", "RichTextBoxCustom.cs", "internal enum GenreBlocMarkdown",
     [("internal enum GenreBlocMarkdown", "public enum GenreBlocMarkdown")],
     None, "verbatim sauf visibilité.", 4),
    ("methode", "RichTextBoxCustom.cs", "internal sealed class SegmentMarkdown",
     [("internal sealed class SegmentMarkdown", "public sealed class SegmentMarkdown")],
     None, "verbatim sauf visibilité.", 4),
    ("methode", "RichTextBoxCustom.cs",
     "internal static List<SegmentMarkdown> Segmenter(string markdown)",
     [("internal static List<SegmentMarkdown> Segmenter(string markdown)",
       "public static List<SegmentMarkdown> Segmenter(string markdown)")],
     None,
     "verbatim sauf visibilité (la segmentation est déjà pure dans "
     "l'original : aucun type WPF entre les marqueurs DEBUT/FIN "
     "SEGMENTATION PURE).", 4),
    ("corps", "RichTextBoxCustom.cs",
     "public static FlowDocument ParseAvecCorrespondance(string markdown, out List<BlocSource> blocs)",
     "    public static List<(int Debut, int Longueur, string Source, GenreBlocMarkdown Genre)> "
     "Correspondance(string markdown)",
     [("var doc = new FlowDocument();",
       "var blocs = new List<(int Debut, int Longueur, string Source, GenreBlocMarkdown Genre)>();"),
      ("blocs = new List<BlocSource>();\n", ""),
      ("if (string.IsNullOrEmpty(markdown)) return doc;",
       "if (string.IsNullOrEmpty(markdown)) return blocs;"),
      ("Block bloc = segment.Genre switch\n"
       "            {\n"
       "                GenreBlocMarkdown.Titre => CreerTitre(segment.NiveauTitre, segment.Texte),\n"
       "                GenreBlocMarkdown.Citation => CreerCitation(segment.Texte),\n"
       "                GenreBlocMarkdown.Regle => CreerRegle(),\n"
       "                GenreBlocMarkdown.BlocCode => CreerBlocCode(segment.Lignes),\n"
       "                GenreBlocMarkdown.Liste => CreerListe(segment),\n"
       "                _ => CreerParagraphe(segment.Texte)\n"
       "            };\n"
       "            doc.Blocks.Add(bloc);\n",
       ""),
      ("blocs.Add(new BlocSource(\n"
       "                bloc,\n"
       "                segment.Debut,\n"
       "                segment.Longueur,\n"
       "                markdown.Substring(segment.Debut, segment.Longueur)));",
       "blocs.Add((segment.Debut, segment.Longueur, "
       "markdown.Substring(segment.Debut, segment.Longueur), segment.Genre));"),
      ("return doc;", "return blocs;")],
     None,
     "corps de ParseAvecCorrespondance sans la construction FlowDocument : "
     "le switch de création de blocs WPF et doc.Blocks.Add sont retirés, "
     "BlocSource(bloc, ...) devient un tuple (Debut, Longueur, Source, "
     "Genre) avec le même Substring(segment.Debut, segment.Longueur)."),
    ("texte", "\n    // Morceau de texte inline aplati : remplace Run/Span/Hyperlink.\n"
              "    // Gras/Italique = les Span englobants, Code = le Run Consolas,\n"
              "    // Url = NavigateUri du Hyperlink (null = pas un lien).\n"
              "    public sealed record MorceauInline(string Texte, bool Gras, "
              "bool Italique, bool Code, string? Url);\n\n"),
    ("methode", "RichTextBoxCustom.cs",
     "private static void AjouterInline(InlineCollection inlines, string texte)",
     [("private static void AjouterInline(InlineCollection inlines, string texte)",
       "public static void AjouterInline(List<MorceauInline> inlines, string texte, "
       "bool gras = false, bool italique = false)"),
      ("inlines.Add(new Run(texte[(i + 1)..fin])\n"
       "                    {\n"
       "                        FontFamily = new FontFamily(\"Consolas\"),\n"
       "                        Background = new SolidColorBrush(Color.FromRgb(0xF0, 0xF0, 0xF0))\n"
       "                    });",
       "inlines.Add(new MorceauInline(texte[(i + 1)..fin], gras, italique, true, null));"),
      ("inlines.Add(new Run(\"`\"));",
       "inlines.Add(new MorceauInline(\"`\", gras, italique, false, null));"),
      ("var gras = new Span { FontWeight = FontWeights.Bold };\n"
       "                    AjouterInline(gras.Inlines, texte[(i + 2)..fin]);\n"
       "                    inlines.Add(gras);",
       "AjouterInline(inlines, texte[(i + 2)..fin], true, italique);"),
      ("inlines.Add(new Run(\"**\"));",
       "inlines.Add(new MorceauInline(\"**\", gras, italique, false, null));"),
      ("var italique = new Span { FontStyle = FontStyles.Italic };\n"
       "                    AjouterInline(italique.Inlines, texte[(i + 1)..fin]);\n"
       "                    inlines.Add(italique);",
       "AjouterInline(inlines, texte[(i + 1)..fin], gras, true);"),
      ("inlines.Add(new Run(\"*\"));",
       "inlines.Add(new MorceauInline(\"*\", gras, italique, false, null));"),
      ("var lien = new Hyperlink(new Run(libelle))\n"
       "                            {\n"
       "                                NavigateUri = uri,\n"
       "                                Foreground = new SolidColorBrush(Color.FromRgb(0x00, 0x66, 0xCC))\n"
       "                            };\n"
       "                            lien.RequestNavigate += OuvrirLien;\n"
       "                            inlines.Add(lien);",
       "inlines.Add(new MorceauInline(libelle, gras, italique, false, uri.AbsoluteUri));"),
      ("inlines.Add(new Run(\"[\"));",
       "inlines.Add(new MorceauInline(\"[\", gras, italique, false, null));"),
      ("inlines.Add(new Run(texte[i..prochain]));",
       "inlines.Add(new MorceauInline(texte[i..prochain], gras, italique, false, null));")],
     None,
     "InlineCollection -> List<MorceauInline> aplatie : Run -> MorceauInline "
     "avec les drapeaux gras/italique des Span englobants (la récursion "
     "transmet gras:true / italique:true au lieu de créer un Span), "
     "Hyperlink -> MorceauInline avec Url = uri.AbsoluteUri (le clic "
     "OuvrirLien n'est pas extrait). Le balayage (IndexOf, ordre des "
     "marqueurs, récursion) est inchangé : mêmes recherches, même "
     "profondeur, même complexité.", 4),
    ("methode", "RichTextBoxCustom.cs",
     "private static int ProchainMarqueur(string texte, int depart)",
     None, None, "verbatim.", 4),
    ("texte", "}\n"),
])

# ==================================================================
# 11. Common.cs — LanguageResolver + SilentUpdate
# ==================================================================
travail("Langue.g.cs", ["System"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class LangueExtrait\n{\n"),
    ("extrait", "Common.cs",
     "internal const string FallbackTag",
     "internal const string FallbackTag",
     [("internal const string FallbackTag", "public const string FallbackTag")],
     None, "verbatim sauf visibilité.", 4),
    ("methode", "Common.cs",
     "internal static string EffectiveTag(string? uiLanguage, string? inheritedTag)",
     [("internal static string EffectiveTag", "public static string EffectiveTag")],
     None, "verbatim sauf visibilité.", 4),
    ("methode", "Common.cs", "internal static string PrimarySubtag(string? tag)",
     [("internal static string PrimarySubtag", "public static string PrimarySubtag")],
     None, "verbatim sauf visibilité.", 4),
    ("methode", "Common.cs", "internal static string TableKey(string? tag)",
     [("internal static string TableKey", "public static string TableKey")],
     None, "verbatim sauf visibilité.", 4),
    ("expression", "Common.cs",
     "internal static string ResolveTableKey(string? uiLanguage, string? inheritedTag)",
     [("internal static string ResolveTableKey", "public static string ResolveTableKey")],
     None, "verbatim sauf visibilité (membre à corps d'expression).", 4),
    ("methode", "Common.cs",
     "internal static string SpellCheckTag(string? uiLanguage, string? inheritedTag)",
     [("internal static string SpellCheckTag", "public static string SpellCheckTag")],
     None, "verbatim sauf visibilité.", 4),
    ("methode", "Common.cs",
     "internal static XmlLanguage SpellCheckLanguage(string? uiLanguage, XmlLanguage? inherited)",
     [("internal static XmlLanguage SpellCheckLanguage(string? uiLanguage, XmlLanguage? inherited)",
       "public static string SpellCheckLanguageTag(string? uiLanguage, string? inheritedTag)"),
      ("PrimarySubtag(EffectiveTag(uiLanguage, inherited?.IetfLanguageTag))",
       "PrimarySubtag(EffectiveTag(uiLanguage, inheritedTag))"),
      ('"fr" => XmlLanguage.GetLanguage("fr-FR"),', '"fr" => "fr-FR",'),
      ('"de" => XmlLanguage.GetLanguage("de-DE"),', '"de" => "de-DE",'),
      ('"es" => XmlLanguage.GetLanguage("es-ES"),', '"es" => "es-ES",'),
      ('"en" => XmlLanguage.GetLanguage("en-US"),', '"en" => "en-US",'),
      ("_ => inherited ?? XmlLanguage.GetLanguage(FallbackTag),",
       "_ => inheritedTag ?? FallbackTag,")],
     None,
     "XmlLanguage -> son IetfLanguageTag (chaîne) : GetLanguage(x) -> x, "
     "l'instance héritée retournée telle quelle hors des 4 langues -> "
     "inheritedTag tel quel. La logique de choix est inchangée.", 4),
    ("texte", "}\n"),
])

travail("SilentUpdate.g.cs", ["System"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"),
    ("methode", "Common.cs", "public static class SilentUpdate",
     None, None,
     "verbatim, classe entière (compteur [ThreadStatic], Portee IDisposable "
     "idempotente) : aucun type WPF, testable tel quel.", 0),
    ("texte", "\n"),
])

# ==================================================================
# 12. DatePickerCustom / TimePickerCustom — parse, format, commit, pas
# ==================================================================
travail("DatesHeures.g.cs", ["System", "System.Globalization"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class DateExtrait\n{\n"),
    ("methode", "DatePickerCustom.cs",
     "private bool TryParseDate(string text, out DateTime date)",
     [("private bool TryParseDate(string text, out DateTime date)",
       "public static bool TryParseDate(string text, string? dateFormat, "
       "CultureInfo cultureActuelle, out DateTime date)"),
      ("string format = string.IsNullOrEmpty(DateFormat) ? \"dd/MM/yyyy\" : DateFormat;",
       "string format = string.IsNullOrEmpty(dateFormat) ? \"dd/MM/yyyy\" : dateFormat;"),
      ("CultureInfo.CurrentCulture", "cultureActuelle")],
     None,
     "DP DateFormat et CurrentCulture -> paramètres. Aucun try/catch ajouté "
     "(l'original n'en a pas autour de TryParseExact).", 4),
    ("corps", "DatePickerCustom.cs", "private void SyncText()",
     "    public static string FormaterDate(DateTime? selectedDate, string? dateFormat)",
     [("if (_dateTextBox == null) return;\n", ""),
      ("string format = string.IsNullOrEmpty(DateFormat) ? \"dd/MM/yyyy\" : DateFormat;",
       "string format = string.IsNullOrEmpty(dateFormat) ? \"dd/MM/yyyy\" : dateFormat;"),
      ("_dateTextBox.Text = SelectedDate.HasValue\n"
       "            ? SelectedDate.Value.ToString(format, CultureInfo.InvariantCulture)\n"
       "            : string.Empty;",
       "return selectedDate.HasValue\n"
       "            ? selectedDate.Value.ToString(format, CultureInfo.InvariantCulture)\n"
       "            : string.Empty;"),
      ("RefreshWatermark();\n", "")],
     None,
     "corps de SyncText : affectation du champ -> retour ; RefreshWatermark "
     "(affichage) retiré. Aucun try/catch ajouté (l'original n'en a pas)."),
    ("corps", "DatePickerCustom.cs", "private void CommitText()",
     "    public static DateTime? CommitDate(string? texte, DateTime? actuelle, "
     "string? dateFormat, CultureInfo cultureActuelle)",
     [("if (_dateTextBox == null) return;\n", ""),
      ("string.IsNullOrWhiteSpace(_dateTextBox.Text)",
       "string.IsNullOrWhiteSpace(texte)"),
      ("SetCurrentValue(SelectedDateProperty, null);", "return null;"),
      ("TryParseDate(_dateTextBox.Text, out DateTime date)",
       "TryParseDate(texte ?? string.Empty, dateFormat, cultureActuelle, out DateTime date)"),
      ("SetCurrentValue(SelectedDateProperty, date);", "return date;"),
      ("SyncText();", "return actuelle;")],
     None,
     "corps de CommitText : SetCurrentValue(SelectedDate) -> retour de la "
     "nouvelle valeur ; SyncText() final (reformatage) -> retour de la date "
     "actuelle (frappe invalide jetée)."),
    ("texte", "}\n\npublic static class HeureExtrait\n{\n"),
    ("methode", "TimePickerCustom.cs",
     "private bool TryParseTime(string text, out TimeSpan time)",
     [("private bool TryParseTime(string text, out TimeSpan time)",
       "public static bool TryParseTime(string text, string? timeFormat, "
       "CultureInfo cultureActuelle, out TimeSpan time)"),
      ("string format = string.IsNullOrEmpty(TimeFormat) ? \"HH:mm\" : TimeFormat;",
       "string format = string.IsNullOrEmpty(timeFormat) ? \"HH:mm\" : timeFormat;"),
      ("CultureInfo.CurrentCulture", "cultureActuelle")],
     None,
     "DP TimeFormat et CurrentCulture -> paramètres ; le try/catch "
     "FormatException de l'original est conservé.", 4),
    ("corps", "TimePickerCustom.cs", "private void SyncText()",
     "    public static string FormaterHeure(TimeSpan? selectedTime, string? timeFormat)",
     [("if (_timeTextBox == null) return;\n", ""),
      ("string format = string.IsNullOrEmpty(TimeFormat) ? \"HH:mm\" : TimeFormat;",
       "string format = string.IsNullOrEmpty(timeFormat) ? \"HH:mm\" : timeFormat;"),
      ("if (SelectedTime.HasValue)", "if (selectedTime.HasValue)"),
      ("_timeTextBox.Text = DateTime.Today.Add(SelectedTime.Value)\n"
       "                    .ToString(format, CultureInfo.InvariantCulture);",
       "return DateTime.Today.Add(selectedTime.Value)\n"
       "                    .ToString(format, CultureInfo.InvariantCulture);"),
      ("_timeTextBox.Text = DateTime.Today.Add(SelectedTime.Value)\n"
       "                    .ToString(\"HH:mm\", CultureInfo.InvariantCulture);",
       "return DateTime.Today.Add(selectedTime.Value)\n"
       "                    .ToString(\"HH:mm\", CultureInfo.InvariantCulture);"),
      ("_timeTextBox.Text = string.Empty;", "return string.Empty;"),
      ("RefreshWatermark();\n", "")],
     None,
     "corps de SyncText : affectations -> retours ; le catch (FormatException) "
     "de l'original est conservé tel quel (il ne couvre que ToString, pas "
     "DateTime.Today.Add)."),
    ("corps", "TimePickerCustom.cs", "private void CommitText()",
     "    public static TimeSpan? CommitHeure(string? texte, TimeSpan? actuelle, "
     "string? timeFormat, CultureInfo cultureActuelle)",
     [("if (_timeTextBox == null) return;\n", ""),
      ("string.IsNullOrWhiteSpace(_timeTextBox.Text)",
       "string.IsNullOrWhiteSpace(texte)"),
      ("SetCurrentValue(SelectedTimeProperty, null);", "return null;"),
      ("TryParseTime(_timeTextBox.Text, out TimeSpan time)",
       "TryParseTime(texte ?? string.Empty, timeFormat, cultureActuelle, out TimeSpan time)"),
      ("SetCurrentValue(SelectedTimeProperty, time);", "return time;"),
      ("SyncText();", "return actuelle;")],
     None,
     "corps de CommitText : SetCurrentValue(SelectedTime) -> retour ; "
     "SyncText() final -> retour de l'heure actuelle."),
    ("corps", "TimePickerCustom.cs", "private void StepHour(int delta)",
     "    public static TimeSpan StepHour(TimeSpan? selectedTime, int delta)",
     [("TimeSpan current = SelectedTime ?? TimeSpan.Zero;",
       "TimeSpan current = selectedTime ?? TimeSpan.Zero;"),
      ("SetCurrentValue(SelectedTimeProperty, new TimeSpan(0, hours, current.Minutes, current.Seconds, current.Milliseconds));",
       "return new TimeSpan(0, hours, current.Minutes, current.Seconds, current.Milliseconds);")],
     None, "corps de StepHour : SetCurrentValue -> retour ; arithmétique inchangée."),
    ("corps", "TimePickerCustom.cs", "private void StepMinute(int delta)",
     "    public static TimeSpan StepMinute(TimeSpan? selectedTime, int delta, int minuteStep)",
     [("TimeSpan current = SelectedTime ?? TimeSpan.Zero;",
       "TimeSpan current = selectedTime ?? TimeSpan.Zero;"),
      ("(long)delta * MinuteStep", "(long)delta * minuteStep"),
      ("SetCurrentValue(SelectedTimeProperty, new TimeSpan(0, (int)(total / 60), (int)(total % 60), current.Seconds, current.Milliseconds));",
       "return new TimeSpan(0, (int)(total / 60), (int)(total % 60), current.Seconds, current.Milliseconds);")],
     None, "corps de StepMinute : DP MinuteStep -> paramètre ; SetCurrentValue -> retour."),
    ("corps", "TimePickerCustom.cs", "private void StepSecond(int delta)",
     "    public static TimeSpan StepSecond(TimeSpan? selectedTime, int delta)",
     [("TimeSpan current = SelectedTime ?? TimeSpan.Zero;",
       "TimeSpan current = selectedTime ?? TimeSpan.Zero;"),
      ("SetCurrentValue(SelectedTimeProperty, new TimeSpan(0, totalSeconds / 3600, (totalSeconds / 60) % 60, totalSeconds % 60, current.Milliseconds));",
       "return new TimeSpan(0, totalSeconds / 3600, (totalSeconds / 60) % 60, totalSeconds % 60, current.Milliseconds);")],
     None, "corps de StepSecond : SetCurrentValue -> retour ; arithmétique inchangée."),
    ("corps", "TimePickerCustom.cs", "private void StepMillisecond(int delta)",
     "    public static TimeSpan StepMillisecond(TimeSpan? selectedTime, int delta, int millisecondStep)",
     [("TimeSpan current = SelectedTime ?? TimeSpan.Zero;",
       "TimeSpan current = selectedTime ?? TimeSpan.Zero;"),
      ("(long)delta * MillisecondStep", "(long)delta * millisecondStep"),
      ("SetCurrentValue(SelectedTimeProperty, TimeSpan.FromTicks(totalMs * TimeSpan.TicksPerMillisecond));",
       "return TimeSpan.FromTicks(totalMs * TimeSpan.TicksPerMillisecond);")],
     None, "corps de StepMillisecond : DP MillisecondStep -> paramètre ; SetCurrentValue -> retour."),
    ("texte", "}\n"),
])

# ==================================================================
# 13. ComboBoxCustom — machine à états de sélection (v56)
# ==================================================================
travail("ComboBox.g.cs",
        ["System", "System.Collections.Generic", "System.Reflection"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "// Simulateur de la machine à états de sélection de ComboBoxCustom :\n"
              "// les trois DP SelectedItem/SelectedIndex/SelectedValue deviennent\n"
              "// des propriétés posées par SyncSelection, l'événement\n"
              "// SelectionChanged devient un compteur, RefreshDisplayText\n"
              "// (affichage) est hors extraction. Les méthodes extraites gardent\n"
              "// leurs noms et leurs corps.\n"
              "public sealed class ComboSyncSim\n{\n"
              "    private bool _isSyncingSelection;\n"
              "    private List<object?> _itemsCache = new();\n"
              "    private SelectionRequestKind _pendingKind = SelectionRequestKind.None;\n"
              "    private object? _pendingItemOrValue;\n"
              "    private int _pendingIndex;\n\n"
              "    public object? SelectedItem { get; private set; }\n"
              "    public int SelectedIndex { get; private set; } = -1;\n"
              "    public object? SelectedValue { get; private set; }\n"
              "    public string? SelectedValuePath { get; private set; }\n"
              "    public string? DisplayMemberPath { get; set; }\n"
              "    public IReadOnlyList<object?> ItemsCache => _itemsCache;\n"
              "    public int NombreEvenementsSelection { get; private set; }\n"
              "    public string TypeDemandeEnAttente => _pendingKind.ToString();\n\n"
              "    // Simule le callback DP de SelectedValuePath (la valeur est\n"
              "    // déjà posée quand le callback roule).\n"
              "    public void ChangerSelectedValuePath(string? nouveauChemin)\n"
              "    {\n"
              "        SelectedValuePath = nouveauChemin;\n"
              "        OnSelectedValuePathChangedInternal();\n"
              "    }\n\n"),
    ("extrait", "ComboBoxCustom.cs",
     "private enum SelectionRequestKind",
     "private enum SelectionRequestKind",
     None, None, "verbatim.", 4),
    ("methode", "ComboBoxCustom.cs",
     "private void OnSelectedItemChangedInternal(object? oldItem, object? newItem)",
     [("private void OnSelectedItemChangedInternal",
       "public void OnSelectedItemChangedInternal")],
     None, "verbatim sauf visibilité (point d'entrée du callback DP simulé).", 4),
    ("methode", "ComboBoxCustom.cs",
     "private void OnSelectedIndexChangedInternal(int newIndex)",
     [("private void OnSelectedIndexChangedInternal",
       "public void OnSelectedIndexChangedInternal")],
     None, "verbatim sauf visibilité.", 4),
    ("methode", "ComboBoxCustom.cs",
     "private void OnSelectedValueChangedInternal(object? newValue)",
     [("private void OnSelectedValueChangedInternal",
       "public void OnSelectedValueChangedInternal")],
     None, "verbatim sauf visibilité.", 4),
    ("methode", "ComboBoxCustom.cs", "private void OnSelectedValuePathChangedInternal()",
     None, None, "verbatim.", 4),
    ("methode", "ComboBoxCustom.cs", "private void RequestItem(object? item, object? oldItem)",
     None, None, "verbatim.", 4),
    ("methode", "ComboBoxCustom.cs", "private void RequestIndex(int index)",
     None, None, "verbatim.", 4),
    ("methode", "ComboBoxCustom.cs", "private void RequestValue(object? value)",
     None, None, "verbatim.", 4),
    ("methode", "ComboBoxCustom.cs",
     "private void SyncSelection(object? newItem, object? oldItem, int newIndex, object? newValue)",
     [("SetCurrentValue(SelectedItemProperty, newItem);", "SelectedItem = newItem;"),
      ("SetCurrentValue(SelectedIndexProperty, newIndex);", "SelectedIndex = newIndex;"),
      ("SetCurrentValue(SelectedValueProperty, newValue);", "SelectedValue = newValue;"),
      ("RefreshDisplayText();\n", ""),
      ("if (!SilentUpdate.IsSilent && !Equals(oldItem, newItem))\n"
       "        {\n"
       "            RaiseEvent(new SelectionChangedEventArgs(\n"
       "                Selector.SelectionChangedEvent,\n"
       "                oldItem == null ? new List<object>() : new List<object> { oldItem },\n"
       "                newItem == null ? new List<object>() : new List<object> { newItem }));\n"
       "        }",
       "if (!SilentUpdate.IsSilent && !Equals(oldItem, newItem)) NombreEvenementsSelection++;")],
     None,
     "SetCurrentValue des trois DP -> affectations des propriétés du "
     "simulateur ; RefreshDisplayText (affichage) retiré ; RaiseEvent "
     "SelectionChanged -> compteur NombreEvenementsSelection (même condition "
     "!SilentUpdate.IsSilent && !Equals(oldItem, newItem), SilentUpdate "
     "extrait tel quel).", 4),
    ("corps", "ComboBoxCustom.cs",
     "private void OnItemsSourceChangedInternal(",
     "    public void RemplacerItems(System.Collections.IEnumerable? newSource)",
     [("if (_observedCollection != null)\n"
       "        {\n"
       "            _observedCollection.CollectionChanged -= OnItemsCollectionChanged;\n"
       "            _observedCollection = null;\n"
       "        }\n"
       "        if (newSource is INotifyCollectionChanged observable)\n"
       "        {\n"
       "            _observedCollection = observable;\n"
       "            observable.CollectionChanged += OnItemsCollectionChanged;\n"
       "        }\n",
       ""),
      ("RefreshDisplayText();", "// RefreshDisplayText : affichage, hors extraction.")],
     None,
     "corps de OnItemsSourceChangedInternal : l'abonnement "
     "INotifyCollectionChanged est retiré (les tests appellent "
     "ChangerCollection explicitement pour simuler CollectionChanged) ; "
     "oldSource (inutilisé dans le corps) est retiré de la signature."),
    ("corps", "ComboBoxCustom.cs",
     "private void OnItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)",
     "    public void ChangerCollection(System.Collections.IEnumerable? newSource)",
     [("_itemsCache = MaterializeItems(ItemsSource);",
       "_itemsCache = MaterializeItems(newSource);")],
     None,
     "corps de OnItemsCollectionChanged : la source rematérialisée devient "
     "le paramètre newSource (l'original relit ItemsSource, déjà à jour "
     "quand CollectionChanged roule)."),
    ("methode", "ComboBoxCustom.cs", "private void ResolveOnReplacement()",
     None, None, "verbatim.", 4),
    ("methode", "ComboBoxCustom.cs", "private void ResolveOnGrowth()",
     None, None, "verbatim.", 4),
    ("methode", "ComboBoxCustom.cs", "private void TryResolvePendingLenient()",
     None, None, "verbatim.", 4),
    ("methode", "ComboBoxCustom.cs",
     "private void RevalidateCurrentSelection(List<object?> oldCache)",
     None, None, "verbatim.", 4),
    ("methode", "ComboBoxCustom.cs",
     "private static List<object?> MaterializeItems(System.Collections.IEnumerable? source)",
     None, None, "verbatim.", 4),
    ("methode", "ComboBoxCustom.cs", "private int IndexOfItem(object? item)",
     [("private int IndexOfItem", "public int IndexOfItem")],
     None, "verbatim sauf visibilité (vérification d'invariants).", 4),
    ("methode", "ComboBoxCustom.cs", "private int IndexOfValue(object? value)",
     [("private int IndexOfValue", "public int IndexOfValue")],
     None, "verbatim sauf visibilité (vérification d'invariants).", 4),
    ("methode", "ComboBoxCustom.cs",
     "private static bool ContainsItem(List<object?> cache, object? item)",
     None, None, "verbatim.", 4),
    ("methode", "ComboBoxCustom.cs",
     "private static object? GetPathValue(object? item, string? path)",
     [("private static object? GetPathValue", "public static object? GetPathValue")],
     None, "verbatim sauf visibilité.", 4),
    ("methode", "ComboBoxCustom.cs",
     "private static object? ResolvePathSegment(object current, string segment)",
     None, None, "verbatim.", 4),
    ("methode", "ComboBoxCustom.cs",
     "private static object? ResolvePropertyValue(object current, string name)",
     None, None, "verbatim.", 4),
    ("methode", "ComboBoxCustom.cs",
     "private static object? ResolveIndexerValue(object current, string key)",
     None, None, "verbatim.", 4),
    ("methode", "ComboBoxCustom.cs", "private string GetDisplayText(object? item)",
     [("private string GetDisplayText(object? item)",
       "public static string GetDisplayText(object? item, string? displayMemberPath)")],
     [(r"\bDisplayMemberPath\b", "displayMemberPath")],
     "version ComboBox de GetDisplayText (résolution par GetPathValue, "
     "chemins pointés et indexeurs) : DP -> paramètre. Extraite pour "
     "comparer avec la version AutoCompleteBox.", 4),
    ("texte", "}\n"),
])


# ==================================================================
# Génération
# ==================================================================

def main() -> int:
    assert MODELE.is_dir(), f"sources introuvables : {MODELE}"
    SORTIE.mkdir(parents=True, exist_ok=True)
    for fichier_sortie, usings, blocs in TRAVAILS:
        entetes = []
        morceaux = []
        for bloc in blocs:
            texte, entete = rendre_bloc(bloc)
            morceaux.append(texte)
            if entete:
                entetes.append(entete)
        contenu = "// Fichier généré par extraire.py — ne pas modifier à la main.\n"
        contenu += "\n".join(entetes) + "\n\n"
        contenu += "#nullable enable\n\n"
        contenu += "".join(f"using {u};\n" for u in usings) + "\n"
        contenu += "\n".join(m.rstrip("\n") for m in morceaux) + "\n"
        contenu = contenu.replace("\r\n", "\n").replace("\n", "\r\n")
        chemin = SORTIE / fichier_sortie
        chemin.write_bytes(contenu.encode("utf-8"))
        print(f"{fichier_sortie} : {len(entetes)} extraction(s), "
              f"{len(contenu)} caractères")
    print(f"Total : {len(TRAVAILS)} fichiers dans {SORTIE}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
