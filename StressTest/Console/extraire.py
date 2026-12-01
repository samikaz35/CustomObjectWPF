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
    ("methode", "RangeSliderCustom.cs", "private double EffectiveMaximum()",
     [("private double EffectiveMaximum()",
       "public static double EffectiveMaximum(double maximum)")],
     [(r"\bMaximum\b", "maximum")],
     "borne effective haute (v57, C6) : DP Maximum -> paramètre ; corps "
     "inchangé (NaN -> défaut 100).", 4),
    ("methode", "RangeSliderCustom.cs", "private double EffectiveMinimum()",
     [("private double EffectiveMinimum()",
       "public static double EffectiveMinimum(double minimum, double maximum)"),
      ("double max = EffectiveMaximum();", "double max = EffectiveMaximum(maximum);")],
     [(r"\bMinimum\b", "minimum")],
     "borne effective basse (v57, C6) : DP Minimum -> paramètre, l'appel "
     "EffectiveMaximum() reçoit le paramètre maximum ; corps inchangé "
     "(NaN -> 0, inversion -> borne haute).", 4),
    ("methode", "RangeSliderCustom.cs", "private double ClampLower(double value)",
     [("private double ClampLower(double value)",
       "public static double ClampLower(double value, double minimum, double upperValue, double maximum)"),
      ("double min = EffectiveMinimum();", "double min = EffectiveMinimum(minimum, maximum);"),
      ("double haut = Math.Min(UpperValue, EffectiveMaximum());",
       "double haut = Math.Min(upperValue, EffectiveMaximum(maximum));")],
     None,
     "DP Minimum/UpperValue/Maximum -> paramètres, passés aux bornes "
     "effectives v57 ; corps inchangé.", 4),
    ("methode", "RangeSliderCustom.cs", "private double ClampUpper(double value)",
     [("private double ClampUpper(double value)",
       "public static double ClampUpper(double value, double minimum, double lowerValue, double maximum)"),
      ("double max = EffectiveMaximum();", "double max = EffectiveMaximum(maximum);"),
      ("double bas = Math.Max(LowerValue, EffectiveMinimum());",
       "double bas = Math.Max(lowerValue, EffectiveMinimum(minimum, maximum));")],
     None,
     "DP Minimum/LowerValue/Maximum -> paramètres, passés aux bornes "
     "effectives v57 ; corps inchangé.", 4),
    ("methode", "RangeSliderCustom.cs",
     "private static object CoerceMinimum(DependencyObject d, object baseValue)",
     [("private static object CoerceMinimum(DependencyObject d, object baseValue)",
       "public static double CoerceMinimum(double baseValue, double maximum)"),
      ("double v = (double)baseValue;", "double v = baseValue;"),
      ("if (d is RangeSliderCustom c && double.IsPositiveInfinity(v) && v > c.Maximum)\n"
       "            return c.Maximum;",
       "if (double.IsPositiveInfinity(v) && v > maximum)\n"
       "            return maximum;")],
     None,
     "callback DP -> fonction pure ; le test 'd is RangeSliderCustom c' "
     "(toujours vrai quand le callback roule) est retiré, c.Maximum devient "
     "le paramètre maximum (v57, C6 : Minimum +infini borné à Maximum).", 4),
    ("methode", "RangeSliderCustom.cs", "private double RatioOf(double value, double range)",
     [("private double RatioOf(double value, double range)",
       "public static double RatioOf(double value, double range, double minimum, double maximum)")],
     [(r"\bMinimum\b", "minimum"), (r"\bMaximum\b", "maximum")],
     "ratio géométrique borné (v57, C6) : DP Minimum/Maximum -> paramètres ; "
     "corps inchangé (range non positif ou NaN -> 0, ratio NaN -> 1 à "
     "Maximum sinon 0).", 4),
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
     "Minimum, Maximum) -> paramètres ; les gardes v57 (valeur NaN -> Minimum, "
     "fréquence non finie/nulle/négative -> valeur, snap NaN -> valeur, borne "
     "NaN -> valeur) sont dans le corps verbatim. Le bornage [Minimum, Maximum] "
     "de RangeBase n'est PAS extrait (il vit dans WPF).", 4),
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
      ("double.TryParse(_valueBox.Text, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out double parsed)",
       "double.TryParse(texte, NumberStyles.Float | NumberStyles.AllowThousands, culture, out double parsed)"),
      ("SetCurrentValue(ValueProperty, parsed);", "valeur = parsed;\n            return true;"),
      ("SyncTextFromValue();", "return false;")],
     None,
     "corps de CommitText (v57, C17 : AllowThousands ajouté) : _valueBox.Text -> paramètre texte ; CurrentCulture -> "
     "paramètre culture (valeur au moment de l'appel) ; SetCurrentValue(ValueProperty, "
     "parsed) -> retour de parsed (l'appelant applique Clamp, comme CoerceValue le "
     "faisait) ; SyncTextFromValue() final (reformatage d'affichage) -> return false "
     "(texte invalide = valeur inchangée)."),
    ("corps", "NumericUpDownCustom.cs", "private void SyncTextFromValue()",
     "    public static string Formater(double valeur, string? format, CultureInfo culture)",
     [("if (_valueBox == null) return;\n", ""),
      ("_valueBox.Text = Format != null\n"
       "                ? Value.ToString(Format, CultureInfo.CurrentCulture)\n"
       "                : Value.ToString(CultureInfo.CurrentCulture);",
       "return format != null\n"
       "                ? valeur.ToString(format, culture)\n"
       "                : valeur.ToString(culture);"),
      ("            _valueBox.Text = Value.ToString(CultureInfo.CurrentCulture);",
       "            return valeur.ToString(culture);")],
     None,
     "corps de SyncTextFromValue : affectations _valueBox.Text -> retours ; DP "
     "Value/Format et CurrentCulture -> paramètres ; le try/catch "
     "FormatException v57 (C5, repli nombre brut) est conservé tel quel."),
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
travail("DataHelper.g.cs", ["System", "System.Collections.Generic", "System.Globalization", "System.Text"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class DataHelperExtrait\n{\n"),
    ("methode", "DataHelper.cs",
     "private static Dictionary<string, string> ParseData(string? data)",
     [("private static Dictionary<string, string> ParseData(string? data)",
       "public static Dictionary<string, string> ParseData(string? data)")],
     None,
     "verbatim (visibilité public) ; SplitUnescaped/IndexOfUnescaped/"
     "UnescapeData sont extraits ci-dessous (v57).", 4),
    ("methode", "DataHelper.cs",
     "private static List<string> SplitUnescaped(string texte, char separateur)",
     [("private static List<string> SplitUnescaped", "public static List<string> SplitUnescaped")],
     None, "verbatim sauf visibilité (échappement v57, C7/C16).", 4),
    ("methode", "DataHelper.cs",
     "private static int IndexOfUnescaped(string texte, char cherche)",
     [("private static int IndexOfUnescaped", "public static int IndexOfUnescaped")],
     None, "verbatim sauf visibilité (échappement v57).", 4),
    ("methode", "DataHelper.cs",
     "private static bool TryEscapeLength(string texte, int i, out int longueur)",
     [("private static bool TryEscapeLength", "public static bool TryEscapeLength")],
     None, "verbatim sauf visibilité (séquences reconnues \\ \\; \\= \\n \\r \\t \\s \\uXXXX).", 4),
    ("methode", "DataHelper.cs", "private static bool IsHex(char c)",
     [("private static bool IsHex", "public static bool IsHex")],
     None, "verbatim sauf visibilité.", 4),
    ("methode", "DataHelper.cs", "private static string UnescapeData(string texte)",
     [("private static string UnescapeData", "public static string UnescapeData")],
     None,
     "verbatim sauf visibilité (décodage v57 : un antislash non reconnu "
     "reste littéral, rétrocompatibilité).", 4),
    ("methode", "DataHelper.cs", "private static string EscapeData(string texte)",
     [("private static string EscapeData", "public static string EscapeData")],
     None,
     "verbatim sauf visibilité (encodage v57 : séparateurs et retours "
     "échappés partout, espaces de bord en \\s / \\uXXXX).", 4),
    ("methode", "DataHelper.cs",
     "private static string? SerializeData(Dictionary<string, string> paires)",
     [("private static string? SerializeData(Dictionary<string, string> paires)",
       "public static string? SerializeData(Dictionary<string, string> paires)")],
     None, "verbatim (visibilité public) ; EscapeData est extrait ci-dessus.", 4),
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
        ["System", "System.Collections.Generic", "System.Reflection"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"),
    ("methode", "AutoCompleteBoxCustom.cs", "public enum AutoCompleteFilterMode",
     None, None, "verbatim (énumération du mode de filtrage).", 0),
    ("texte", "\npublic static class AutoCompleteExtrait\n{\n"),
    ("methode", "AutoCompleteBoxCustom.cs", "private string GetDisplayText(object? item)",
     [("private string GetDisplayText(object? item)",
       "public static string GetDisplayText(object? item, string? displayMemberPath)")],
     [(r"\bDisplayMemberPath\b", "displayMemberPath")],
     "DP DisplayMemberPath -> paramètre ; la résolution passe par "
     "GetPathValue (v57, C8 : chemins pointés, indexeurs, getters gardés), "
     "extrait ci-dessous ; le try/catch de repli est dans le corps verbatim.", 4),
    ("methode", "AutoCompleteBoxCustom.cs",
     "private static object? GetPathValue(object? item, string? path)",
     [("private static object? GetPathValue", "public static object? GetPathValue")],
     None, "verbatim sauf visibilité (même résolution que ComboBoxCustom).", 4),
    ("methode", "AutoCompleteBoxCustom.cs",
     "private static object? ResolvePathSegment(object current, string segment)",
     None, None, "verbatim.", 4),
    ("methode", "AutoCompleteBoxCustom.cs",
     "private static object? ResolvePropertyValue(object current, string name)",
     None, None, "verbatim (getter gardé par try/catch dans l'original).", 4),
    ("methode", "AutoCompleteBoxCustom.cs",
     "private static object? ResolveIndexerValue(object current, string key)",
     None, None, "verbatim.", 4),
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

travail("SearchBox.g.cs",
        ["System", "System.Reflection"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class SearchBoxExtrait\n{\n"),
    ("methode", "SearchBoxCustom.cs", "private string GetSuggestionText(object? item)",
     [("private string GetSuggestionText(object? item)",
       "public static string GetSuggestionText(object? item, string? displayMemberPath)")],
     [(r"\bDisplayMemberPath\b", "displayMemberPath")],
     "DP DisplayMemberPath -> paramètre ; résolution par GetPathValue "
     "(v57, C18 : chemins pointés, indexeurs, getters gardés), extrait "
     "ci-dessous.", 4),
    ("methode", "SearchBoxCustom.cs",
     "private static object? GetPathValue(object? item, string? path)",
     [("private static object? GetPathValue", "public static object? GetPathValue")],
     None, "verbatim sauf visibilité (même résolution que ComboBoxCustom).", 4),
    ("methode", "SearchBoxCustom.cs",
     "private static object? ResolvePathSegment(object current, string segment)",
     None, None, "verbatim.", 4),
    ("methode", "SearchBoxCustom.cs",
     "private static object? ResolvePropertyValue(object current, string name)",
     None, None, "verbatim (getter gardé par try/catch dans l'original).", 4),
    ("methode", "SearchBoxCustom.cs",
     "private static object? ResolveIndexerValue(object current, string key)",
     None, None, "verbatim.", 4),
    ("methode", "SearchBoxCustom.cs",
     "private bool MatchesSuggestionFilter(object item, string filtre)",
     [("private bool MatchesSuggestionFilter(object item, string filtre)",
       "public static bool MatchesSuggestionFilter(object item, string filtre, "
       "AutoCompleteFilterMode filterMode, string? displayMemberPath)"),
      ("string texte = GetSuggestionText(item);",
       "string texte = GetSuggestionText(item, displayMemberPath);")],
     [(r"\bFilterMode\b", "filterMode")],
     "DP FilterMode/DisplayMemberPath -> paramètres ; comparaisons "
     "OrdinalIgnoreCase inchangées. AutoCompleteFilterMode vient de "
     "AutoComplete.g.cs (même assembly d'extractions).", 4),
    ("texte", "}\n"),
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
     "verbatim sauf visibilité. Le Regex v57 est construit ancré strict "
     "(\\A(?:...)\\z) avec timeout de 100 ms ; le catch "
     "RegexMatchTimeoutException de ValidateText est dans le corps verbatim.", 4),
    ("methode", "TextBoxCustom.cs", "private void ValidateText()",
     [("private void ValidateText()", "public void ValidateText()"),
      ("SetValue(IsValidPropertyKey, valid);", "IsValid = valid;"),
      ("if (_errorTextBlock != null) _errorTextBlock.Text = message;",
       "MessageErreur = message;")],
     None,
     "SetValue(IsValidPropertyKey, valid) -> affectation IsValid ; écriture "
     "dans le TextBlock d'erreur -> MessageErreur. Logique de décision "
     "inchangée (timeout v57 -> invalide, dans le corps verbatim).", 4),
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
     None,
     "verbatim sauf visibilité (Regex v57 ancré strict \\A...\\z, timeout "
     "100 ms).", 4),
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
     None,
     "verbatim sauf visibilité (Regex v57 ancré strict \\A...\\z, timeout "
     "100 ms).", 4),
    ("methode", "PasswordRevealCustom.cs", "private void ValidateCustomRegex()",
     [("private void ValidateCustomRegex()", "public void ValidateCustomRegex()"),
      ("_customRegex.IsMatch(Password)", "_customRegex.IsMatch(Password ?? string.Empty)")],
     None,
     "verbatim sauf visibilité et garde null sur Password (inatteignable à "
     "cet endroit : la branche IsNullOrEmpty précède).", 4),
    ("texte", "}\n"),
])

travail("PasswordStrength.g.cs",
        ["System", "System.Text", "System.Text.RegularExpressions"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"),
    ("methode", "PasswordRevealCustom.cs", "public enum PasswordStrength",
     None, None, "verbatim.", 0),
    ("texte", "\npublic static class ForceMotDePasseExtrait\n{\n"),
    ("extrait", "PasswordRevealCustom.cs",
     "private static readonly Regex LowerRegex",
     "private static readonly Regex SpecialRegex",
     None, None,
     "les 4 regex Unicode de types de caractères (v57, C21 : \\p{Ll} "
     "\\p{Lu} \\p{Nd}), verbatim.", 4),
    ("methode", "PasswordRevealCustom.cs",
     "private static PasswordStrength ComputeStrength(string password)",
     [("private static PasswordStrength ComputeStrength(string password)",
       "public static PasswordStrength ComputeStrength(string password)")],
     None,
     "verbatim sauf visibilité (longueur en scalaires Unicode par "
     "EnumerateRunes, v57 C22 — d'où le using System.Text).", 4),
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
     "SEGMENTATION PURE) ; EstNombreAscii (v57, C24) est extrait "
     "ci-dessous.", 4),
    ("methode", "RichTextBoxCustom.cs", "private static bool EstNombreAscii(string texte)",
     [("private static bool EstNombreAscii", "public static bool EstNombreAscii")],
     None,
     "verbatim sauf visibilité (marqueur de liste numérotée : 1 à 9 "
     "chiffres ASCII seulement, v57 C24).", 4),
    ("expression", "RichTextBoxCustom.cs",
     "private static bool EstSchemaAutorise(Uri uri)",
     [("private static bool EstSchemaAutorise", "public static bool EstSchemaAutorise")],
     None,
     "verbatim sauf visibilité (liste blanche http/https/mailto, v57 C3 ; "
     "Uri est un type System, aucun type WPF).", 4),
    ("methode", "RichTextBoxCustom.cs", "private static int CompterMots(string texte)",
     [("private static int CompterMots", "public static int CompterMots")],
     None,
     "verbatim sauf visibilité (séparateurs v57 W11 : espace, tabulation, "
     "retours, U+00A0, U+202F).", 4),
    ("expression", "RichTextBoxCustom.cs",
     "private static string NormaliserRetoursLigne(string texte)",
     [("private static string NormaliserRetoursLigne", "public static string NormaliserRetoursLigne")],
     None,
     "verbatim sauf visibilité (comparaison à retours près de la pose "
     "externe identique, v57 W10).", 4),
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
     "OuvrirLien n'est pas extrait) ; un schéma refusé par EstSchemaAutorise "
     "(extrait ci-dessus) tombe dans le texte brut, comme l'original. Le "
     "balayage v57 (positions prochainFermant/prochainParen mémorisées, "
     "linéaire — C13) est dans le corps verbatim.", 4),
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
     None,
     "verbatim sauf visibilité (hors des 4 : EffectiveTag — UiLanguage "
     "posée gagne, v57 C12).", 4),
    ("methode", "Common.cs",
     "internal static XmlLanguage SpellCheckLanguage(string? uiLanguage, XmlLanguage? inherited)",
     [("internal static XmlLanguage SpellCheckLanguage(string? uiLanguage, XmlLanguage? inherited)",
       "public static string SpellCheckLanguageTag(string? uiLanguage, string? inheritedTag)"),
      ("PrimarySubtag(EffectiveTag(uiLanguage, inherited?.IetfLanguageTag))",
       "PrimarySubtag(EffectiveTag(uiLanguage, inheritedTag))"),
      ('case "fr": return XmlLanguage.GetLanguage("fr-FR");', 'case "fr": return "fr-FR";'),
      ('case "de": return XmlLanguage.GetLanguage("de-DE");', 'case "de": return "de-DE";'),
      ('case "es": return XmlLanguage.GetLanguage("es-ES");', 'case "es": return "es-ES";'),
      ('case "en": return XmlLanguage.GetLanguage("en-US");', 'case "en": return "en-US";'),
      ("return inherited ?? XmlLanguage.GetLanguage(FallbackTag);",
       "return inheritedTag ?? FallbackTag;"),
      ("return XmlLanguage.GetLanguage(EffectiveTag(uiLanguage, inherited?.IetfLanguageTag));",
       "return EffectiveTag(uiLanguage, inheritedTag);")],
     None,
     "XmlLanguage -> son IetfLanguageTag (chaîne) : GetLanguage(x) -> x, "
     "l'instance héritée retournée telle quelle -> inheritedTag tel quel. "
     "La logique v57 (switch statement ; hors des 4, l'étiquette effective "
     "gagne — UiLanguage posée d'abord, C12 — avec repli héritée si "
     "l'étiquette est illisible) est dans le corps verbatim.", 4),
    ("texte", "}\n"),
])

travail("SilentUpdate.g.cs", ["System", "System.Diagnostics", "System.Threading"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"),
    ("methode", "Common.cs", "public static class SilentUpdate",
     None, None,
     "verbatim, classe entière (v57 C20 : compteur objet capturé au Begin, "
     "Dispose idempotent par Interlocked qui ferme le compteur du thread "
     "créateur avant le Debug.Assert de thread) : aucun type WPF, testable "
     "tel quel.", 0),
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
     "DP DateFormat et CurrentCulture -> paramètres ; le try/catch "
     "FormatException v57 (C4, format invalide -> analyse libre) est dans "
     "le corps verbatim.", 4),
    ("corps", "DatePickerCustom.cs", "private void SyncText()",
     "    public static string FormaterDate(DateTime? selectedDate, string? dateFormat)",
     [("if (_dateTextBox == null) return;\n", ""),
      ("string format = string.IsNullOrEmpty(DateFormat) ? \"dd/MM/yyyy\" : DateFormat;",
       "string format = string.IsNullOrEmpty(dateFormat) ? \"dd/MM/yyyy\" : dateFormat;"),
      ("if (!SelectedDate.HasValue)", "if (!selectedDate.HasValue)"),
      ("_dateTextBox.Text = string.Empty;", "return string.Empty;"),
      ("_dateTextBox.Text = SelectedDate.Value.ToString(format, CultureInfo.InvariantCulture);",
       "return selectedDate.Value.ToString(format, CultureInfo.InvariantCulture);"),
      ("_dateTextBox.Text = SelectedDate.Value.ToString(\"dd/MM/yyyy\", CultureInfo.InvariantCulture);",
       "return selectedDate.Value.ToString(\"dd/MM/yyyy\", CultureInfo.InvariantCulture);"),
      ("RefreshWatermark();\n", "")],
     None,
     "corps de SyncText : affectations du champ -> retours ; "
     "RefreshWatermark (affichage) retiré ; le try/catch FormatException "
     "v57 (C4, repli dd/MM/yyyy) est conservé tel quel."),
    ("corps", "DatePickerCustom.cs", "private void CommitText()",
     "    public static DateTime? CommitDate(string? texte, DateTime? actuelle, "
     "string? dateFormat, CultureInfo cultureActuelle)",
     [("if (_dateTextBox == null) return;\n", ""),
      ("string.IsNullOrWhiteSpace(_dateTextBox.Text)",
       "string.IsNullOrWhiteSpace(texte)"),
      ("SetCurrentValue(SelectedDateProperty, null);", "return null;"),
      ("TryParseDate(_dateTextBox.Text, out DateTime date)",
       "TryParseDate(texte ?? string.Empty, dateFormat, cultureActuelle, out DateTime date)"),
      ("SetCurrentValue(SelectedDateProperty, date.Date);", "return date.Date;"),
      ("SyncText();", "return actuelle;")],
     None,
     "corps de CommitText : SetCurrentValue(SelectedDate, date.Date) -> "
     "retour de date.Date (v57 C15 : l'heure tapée est abandonnée, "
     "SelectedDate reste à minuit) ; SyncText() final (reformatage) -> "
     "retour de la date actuelle (frappe invalide jetée)."),
    ("texte", "}\n\npublic static class HeureExtrait\n{\n"),
    ("methode", "TimePickerCustom.cs", "private static TimeSpan DansJournee(TimeSpan valeur)",
     [("private static TimeSpan DansJournee", "public static TimeSpan DansJournee")],
     None,
     "verbatim sauf visibilité (modulo 24 h de l'affichage et des pas, "
     "v57 C14).", 4),
    ("expression", "TimePickerCustom.cs", "private static bool EstDansJournee(TimeSpan valeur)",
     [("private static bool EstDansJournee", "public static bool EstDansJournee")],
     None,
     "verbatim sauf visibilité (heure du jour [00:00, 24:00), v57 C10).", 4),
    ("methode", "TimePickerCustom.cs",
     "private static bool TryParseHeureFrancaise(string text, out TimeSpan time)",
     [("private static bool TryParseHeureFrancaise", "public static bool TryParseHeureFrancaise")],
     None,
     "verbatim sauf visibilité (saisies « 14h30 », « 9h05 », « 14h », "
     "« 14h30s05 », v57 C11b).", 4),
    ("methode", "TimePickerCustom.cs",
     "private bool TryParseTime(string text, out TimeSpan time)",
     [("private bool TryParseTime(string text, out TimeSpan time)",
       "public static bool TryParseTime(string text, string? timeFormat, "
       "CultureInfo cultureActuelle, out TimeSpan time)"),
      ("string format = string.IsNullOrEmpty(TimeFormat) ? \"HH:mm\" : TimeFormat;",
       "string format = string.IsNullOrEmpty(timeFormat) ? \"HH:mm\" : timeFormat;"),
      ("CultureInfo.CurrentCulture", "cultureActuelle")],
     None,
     "DP TimeFormat et CurrentCulture -> paramètres ; la chaîne v57 "
     "(formats exacts protégés, heure française, TimeSpan.TryParse rejeté "
     "hors journée sans secours libre, analyse libre) est dans le corps "
     "verbatim, helpers extraits ci-dessus.", 4),
    ("corps", "TimePickerCustom.cs", "private void SyncText()",
     "    public static string FormaterHeure(TimeSpan? selectedTime, string? timeFormat)",
     [("if (_timeTextBox == null) return;\n", ""),
      ("string format = string.IsNullOrEmpty(TimeFormat) ? \"HH:mm\" : TimeFormat;",
       "string format = string.IsNullOrEmpty(timeFormat) ? \"HH:mm\" : timeFormat;"),
      ("if (SelectedTime.HasValue)", "if (selectedTime.HasValue)"),
      ("DateTime affichage = DateTime.Today.Add(DansJournee(SelectedTime.Value));",
       "DateTime affichage = DateTime.Today.Add(DansJournee(selectedTime.Value));"),
      ("_timeTextBox.Text = affichage.ToString(format, CultureInfo.InvariantCulture);",
       "return affichage.ToString(format, CultureInfo.InvariantCulture);"),
      ("_timeTextBox.Text = affichage.ToString(\"HH:mm\", CultureInfo.InvariantCulture);",
       "return affichage.ToString(\"HH:mm\", CultureInfo.InvariantCulture);"),
      ("_timeTextBox.Text = string.Empty;", "return string.Empty;"),
      ("RefreshWatermark();\n", "")],
     None,
     "corps de SyncText : affectations -> retours ; l'affichage modulo "
     "DansJournee et le catch élargi v57 (FormatException ou "
     "ArgumentOutOfRangeException, C14) sont conservés tels quels."),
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
     [("TimeSpan current = DansJournee(SelectedTime ?? TimeSpan.Zero);",
       "TimeSpan current = DansJournee(selectedTime ?? TimeSpan.Zero);"),
      ("SetCurrentValue(SelectedTimeProperty, new TimeSpan(0, hours, current.Minutes, current.Seconds, current.Milliseconds));",
       "return new TimeSpan(0, hours, current.Minutes, current.Seconds, current.Milliseconds);")],
     None,
     "corps de StepHour : SetCurrentValue -> retour ; le départ DansJournee "
     "v57 (C14) est conservé."),
    ("corps", "TimePickerCustom.cs", "private void StepMinute(int delta)",
     "    public static TimeSpan StepMinute(TimeSpan? selectedTime, int delta, int minuteStep)",
     [("TimeSpan current = DansJournee(SelectedTime ?? TimeSpan.Zero);",
       "TimeSpan current = DansJournee(selectedTime ?? TimeSpan.Zero);"),
      ("(long)delta * MinuteStep", "(long)delta * minuteStep"),
      ("SetCurrentValue(SelectedTimeProperty, new TimeSpan(0, (int)(total / 60), (int)(total % 60), current.Seconds, current.Milliseconds));",
       "return new TimeSpan(0, (int)(total / 60), (int)(total % 60), current.Seconds, current.Milliseconds);")],
     None,
     "corps de StepMinute : DP MinuteStep -> paramètre ; SetCurrentValue -> "
     "retour ; départ DansJournee v57 conservé."),
    ("corps", "TimePickerCustom.cs", "private void StepSecond(int delta)",
     "    public static TimeSpan StepSecond(TimeSpan? selectedTime, int delta)",
     [("TimeSpan current = DansJournee(SelectedTime ?? TimeSpan.Zero);",
       "TimeSpan current = DansJournee(selectedTime ?? TimeSpan.Zero);"),
      ("SetCurrentValue(SelectedTimeProperty, new TimeSpan(0, totalSeconds / 3600, (totalSeconds / 60) % 60, totalSeconds % 60, current.Milliseconds));",
       "return new TimeSpan(0, totalSeconds / 3600, (totalSeconds / 60) % 60, totalSeconds % 60, current.Milliseconds);")],
     None,
     "corps de StepSecond : SetCurrentValue -> retour ; départ DansJournee "
     "v57 conservé."),
    ("corps", "TimePickerCustom.cs", "private void StepMillisecond(int delta)",
     "    public static TimeSpan StepMillisecond(TimeSpan? selectedTime, int delta, int millisecondStep)",
     [("TimeSpan current = DansJournee(SelectedTime ?? TimeSpan.Zero);",
       "TimeSpan current = DansJournee(selectedTime ?? TimeSpan.Zero);"),
      ("(long)delta * MillisecondStep", "(long)delta * millisecondStep"),
      ("SetCurrentValue(SelectedTimeProperty, TimeSpan.FromTicks(totalMs * TimeSpan.TicksPerMillisecond));",
       "return TimeSpan.FromTicks(totalMs * TimeSpan.TicksPerMillisecond);")],
     None,
     "corps de StepMillisecond : DP MillisecondStep -> paramètre ; "
     "SetCurrentValue -> retour ; départ DansJournee v57 conservé."),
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
              "    private int _dernierIndexSynchronise = -1;\n"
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
     "private void SyncSelection(object? newItem, object? oldItem, int newIndex, object? newValue, bool comparerIndex = false)",
     [("SetCurrentValue(SelectedItemProperty, newItem);", "SelectedItem = newItem;"),
      ("SetCurrentValue(SelectedIndexProperty, newIndex);", "SelectedIndex = newIndex;"),
      ("SetCurrentValue(SelectedValueProperty, newValue);", "SelectedValue = newValue;"),
      ("RefreshDisplayText();\n", ""),
      ("if (!SilentUpdate.IsSilent && (elementChange || indexChange))\n"
       "        {\n"
       "            RaiseEvent(new SelectionChangedEventArgs(\n"
       "                Selector.SelectionChangedEvent,\n"
       "                oldItem == null ? new List<object>() : new List<object> { oldItem },\n"
       "                newItem == null ? new List<object>() : new List<object> { newItem }));\n"
       "        }",
       "if (!SilentUpdate.IsSilent && (elementChange || indexChange)) NombreEvenementsSelection++;")],
     None,
     "SetCurrentValue des trois DP -> affectations des propriétés du "
     "simulateur ; RefreshDisplayText (affichage) retiré ; RaiseEvent "
     "SelectionChanged -> compteur NombreEvenementsSelection (même condition "
     "v57 : !SilentUpdate.IsSilent && (elementChange || indexChange), où "
     "indexChange compare l'index synchronisé précédent — doublons Equals, "
     "C19 ; SilentUpdate extrait tel quel). RequestExplicitItem et "
     "IndexCacheDepuisListe (chemin clic ListBox interne) ne sont pas "
     "extraits : couverts par le scénario harnais VAL-26.", 4),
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
# 14. ProgressBarCustom / CircularProgressBarCustom — coercition Value
#     (v57, W3) + ToastCustom — calcul d'empilement Show (v57)
# ==================================================================
travail("ProgressBar.g.cs", ["System"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class ProgressBarExtrait\n{\n"),
    ("methode", "ProgressBarCustom.cs",
     "private static object CoerceProgressValue(DependencyObject d, object baseValue)",
     [("private static object CoerceProgressValue(DependencyObject d, object baseValue)",
       "public static double CoerceBarre(double baseValue, double minimum, double maximum)"),
      ("var control = (ProgressBarCustom)d;\n", ""),
      ("double lo = double.IsNaN(control.Minimum) ? 0.0 : control.Minimum;",
       "double lo = double.IsNaN(minimum) ? 0.0 : minimum;"),
      ("double hi = double.IsNaN(control.Maximum) ? lo : control.Maximum;",
       "double hi = double.IsNaN(maximum) ? lo : maximum;"),
      ("double v = (double)baseValue;", "double v = baseValue;")],
     None,
     "callback de coercition DP -> fonction pure (v57, W3) : le cast du "
     "contrôle est retiré, Minimum/Maximum deviennent des paramètres ; "
     "corps inchangé (lo = NaN ? 0 : Minimum, hi = NaN ? lo : Maximum, "
     "hi < lo -> hi = lo, NaN ou sous lo -> lo, au-dessus de hi -> hi).", 4),
    ("methode", "CircularProgressBarCustom.cs",
     "private static object CoerceProgressValue(DependencyObject d, object baseValue)",
     [("private static object CoerceProgressValue(DependencyObject d, object baseValue)",
       "public static double CoerceAnneau(double baseValue, double minimum, double maximum)"),
      ("var control = (CircularProgressBarCustom)d;\n", ""),
      ("double lo = double.IsNaN(control.Minimum) ? 0.0 : control.Minimum;",
       "double lo = double.IsNaN(minimum) ? 0.0 : minimum;"),
      ("double hi = double.IsNaN(control.Maximum) ? lo : control.Maximum;",
       "double hi = double.IsNaN(maximum) ? lo : maximum;"),
      ("double v = (double)baseValue;", "double v = baseValue;")],
     None,
     "même coercition côté anneau (RA5.8 : un même défaut partout) ; les "
     "tests vérifient que barre et anneau donnent le même résultat.", 4),
    ("texte", "}\n"),
])

travail("Toast.g.cs", ["System", "System.Collections.Generic"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class ToastExtrait\n{\n"),
    ("extrait", "ToastCustom.cs",
     "private const double EcartEmpilement = 8.0;",
     "private const double EcartEmpilement = 8.0;",
     [("private const double EcartEmpilement", "public const double EcartEmpilement")],
     None, "verbatim sauf visibilité (écart entre toasts empilés, v57).", 4),
    ("corps", "ToastCustom.cs", "private static void Reempiler(Panel panneau, ToastPosition coin)",
     "    public static double[] CalculerDecalages(IReadOnlyList<(double Hauteur, bool Ouvert)> toasts)",
     [("List<ToastCustom> file;\n"
       "        lock (VerrouPiles)\n"
       "        {\n"
       "            if (!PilesShow.TryGetValue((panneau, coin), out List<ToastCustom>? trouvee)) return;\n"
       "            file = new List<ToastCustom>(trouvee);\n"
       "        }\n",
       "double[] decalages = new double[toasts.Count];\n"
       "        int index = 0;\n"),
      ("foreach (ToastCustom toast in file)", "foreach ((double Hauteur, bool Ouvert) toast in toasts)"),
      ("toast._decalageEmpilement = cumul;", "decalages[index++] = cumul;"),
      ("toast.ApplyPosition();\n            toast.MettreAJourPositionHote();\n", ""),
      ("if (toast.IsOpen) cumul += HauteurToast(toast) + EcartEmpilement;\n        }",
       "if (toast.Ouvert) cumul += toast.Hauteur + EcartEmpilement;\n        }\n        return decalages;")],
     None,
     "corps de Reempiler : la file (Panel, coin) verrouillée devient la "
     "liste de (hauteur, ouvert) en paramètre, _decalageEmpilement devient "
     "le tableau retourné, ApplyPosition/MettreAJourPositionHote "
     "(application visuelle) sont retirés, HauteurToast(toast) devient la "
     "hauteur fournie. Le cumul est inchangé : chaque toast reçoit la "
     "somme des hauteurs des toasts ouverts précédents + EcartEmpilement "
     "chacun (v57)."),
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
