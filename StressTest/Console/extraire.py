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
Sortie : Extractions/*.Extrait.cs (CRLF, UTF-8 sans BOM).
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


def _exiger(condition, message):
    """Garde d'ancre explicite (audit 2027-01-01, PKG-11) : un
    « assert » disparaît sous python -O et une extraction fausse serait
    générée en silence ; cette exception, non."""
    if not condition:
        raise AssertionError(message)


def lire_source(fichier: str) -> str:
    if fichier not in _cache:
        # Un chemin avec « / » est relatif à la racine du
        # repo (ex. StressTest/Services/... : logique pure
        # du harnais, étalonnage T3) ; sinon Model/.
        chemin = (ICI.parents[1] / fichier) if "/" in fichier else (MODELE / fichier)
        _cache[fichier] = chemin.read_text(encoding="utf-8")
    return _cache[fichier]


# ------------------------------------------------------------------
# Correspondance d'accolades (ignore commentaires, chaînes, chars)
# ------------------------------------------------------------------

def _fin_bloc(texte: str, debut: int) -> int:
    """Indice de l'accolade fermante correspondant à texte[debut] == '{'."""
    _exiger(texte[debut] == "{", "début de bloc sans accolade")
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
            _exiger(j >= 0, "commentaire bloc non fermé")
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
    _exiger(idx >= 0, f"ancre introuvable dans {fichier} : {ancre!r}")
    ligne = _ligne(texte, idx)
    if expression:
        fin = texte.find(";", idx)
        _exiger(fin >= 0, f"pas de point-virgule après {ancre!r} dans {fichier}")
        return texte[idx:fin + 1], ligne
    accolade = texte.find("{", idx)
    _exiger(accolade >= 0, f"pas d'accolade après {ancre!r} dans {fichier}")
    fin = _fin_bloc(texte, accolade)
    return texte[idx:fin + 1], ligne


def extraire_corps(fichier: str, ancre: str):
    """Corps (entre accolades) d'une méthode nommée."""
    texte = lire_source(fichier)
    idx = texte.find(ancre)
    _exiger(idx >= 0, f"ancre introuvable dans {fichier} : {ancre!r}")
    ligne = _ligne(texte, idx)
    accolade = texte.find("{", idx)
    fin = _fin_bloc(texte, accolade)
    return texte[accolade + 1:fin], ligne


def extraire_extrait(fichier: str, debut: str, fin: str):
    """Texte de l'ancre de début à la fin de la ligne de l'ancre de fin."""
    texte = lire_source(fichier)
    idx = texte.find(debut)
    _exiger(idx >= 0, f"ancre début introuvable dans {fichier} : {debut!r}")
    ligne = _ligne(texte, idx)
    j = texte.find(fin, idx)
    _exiger(j >= 0, f"ancre fin introuvable dans {fichier} : {fin!r}")
    fin_ligne = texte.find("\n", j)
    return texte[idx:fin_ligne], ligne


def extraire_extrait_equilibre(fichier: str, debut: str):
    """Extrait commençant à l'ancre, jusqu'au retour de la profondeur
    d'accolades à 0 (inclut le bloc complet ouvert dans l'extrait)."""
    texte = lire_source(fichier)
    idx = texte.find(debut)
    _exiger(idx >= 0, f"ancre introuvable dans {fichier} : {debut!r}")
    ligne = _ligne(texte, idx)
    accolade = texte.find("{", idx)
    fin = _fin_bloc(texte, accolade)
    return texte[idx:fin + 1], ligne


def appliquer(texte: str, remplacements, fichier: str):
    """Remplacements exacts vérifiés : (ancien, nouveau)."""
    for ancien, nouveau in remplacements or []:
        _exiger(ancien in texte,
                f"remplacement introuvable ({fichier}) : {ancien[:100]!r}")
        texte = texte.replace(ancien, nouveau)
    return texte


def appliquer_regex(texte: str, remplacements, fichier: str):
    """Remplacements par regex vérifiés : (motif, remplacement)."""
    for motif, nouveau in remplacements or []:
        texte, nb = re.subn(motif, nouveau, texte)
        _exiger(nb >= 1, f"regex sans correspondance ({fichier}) : {motif}")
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
travail("Rating.Extrait.cs", ["System"], [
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
    ("methode", "RatingCustom.cs",
     "private static object CoerceIconSize(DependencyObject d, object baseValue)",
     [("private static object CoerceIconSize(DependencyObject d, object baseValue)",
       "public static double CoerceIconSize(double baseValue)"),
      ("BornesSecurite", "BornesExtrait"),
      ("double v = (double)baseValue;", "double v = baseValue;")],
     None,
     "coercition IconSize (v58, W8) : callback DP -> fonction pure ; corps inchangé "
     "(non fini -> défaut 24, sinon max(1, v)).", 4),
    ("methode", "RatingCustom.cs",
     "private static object CoerceIconSpacing(DependencyObject d, object baseValue)",
     [("private static object CoerceIconSpacing(DependencyObject d, object baseValue)",
       "public static double CoerceIconSpacing(double baseValue)"),
      ("BornesSecurite", "BornesExtrait"),
      ("double v = (double)baseValue;", "double v = baseValue;")],
     None,
     "coercition IconSpacing (v58, W8) : callback DP -> fonction pure ; corps inchangé "
     "(non fini -> défaut 4, sinon max(0, v)).", 4),
    ("methode", "RatingCustom.cs",
     "private static Brush ResolveBrush(params object?[] values)",
     [("private static Brush ResolveBrush(params object?[] values)",
       "public static string? ResolveBrush(params string?[] values)"),
      ("object result = FirstNonNullConverter.Convert(\n"
       "            values!, typeof(Brush), null!, CultureInfo.InvariantCulture);\n"
       "        if (result is Brush brush) return brush;\n"
       "        return Media.Brushes.Gray; // ne doit pas arriver (chaque chaîne finit par un pinceau)",
       "foreach (string? v in values) if (v != null) return v;\n"
       "        return null;")],
     None,
     "résolution des couleurs (v58, IconColor) : Brush -> jetons string ; "
     "FirstNonNullBrushConverter (Common.cs : premier Brush non nul, sinon "
     "UnsetValue) -> premier jeton non nul. Les chaînes testées sont celles "
     "d'EffectiveFilledBrush / EffectiveHoverBrush / EffectiveEmptyBrush.", 4),
    ("texte", "}\n"),
])

# ==================================================================
# 2. RangeSliderCustom — coercitions + SliderCustom — ApplySnap
# ==================================================================
travail("RangeSlider.Extrait.cs", ["System"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class RangeSliderExtrait\n{\n"),
    ("methode", "RangeSliderCustom.cs", "private double EffectiveMaximum()",
     [("private double EffectiveMaximum()",
       "public static double EffectiveMaximum(double maximum, double minimum = 0)")],
     [(r"\bMaximum\b", "maximum"), (r"\bMinimum\b", "minimum")],
     "borne effective haute (v57, C6) : DP Maximum -> paramètre ; corps "
     "inchangé (NaN -> défaut 100).", 4),
    ("methode", "RangeSliderCustom.cs", "private double EffectiveMinimum()",
     [("private double EffectiveMinimum()",
       "public static double EffectiveMinimum(double minimum, double maximum)"),
      ("double max = EffectiveMaximum();", "double max = EffectiveMaximum(maximum, minimum);")],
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
      ("if (d is RangeSliderCustom c && double.IsPositiveInfinity(v))\n"
       "            return Compat.EstFini(c.Maximum) ? c.Maximum : 100.0;",
       "if (double.IsPositiveInfinity(v))\n"
       "            return Compat.EstFini(maximum) ? maximum : 100.0;")],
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
      ("if (d is RangeSliderCustom c && Compat.EstFini(c.Minimum) && v < c.Minimum)\n"
       "            return c.Minimum;",
       "if (Compat.EstFini(minimum) && v < minimum)\n"
       "            return minimum;")],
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
      ("BornesSecurite", "BornesExtrait"),
      ("double v = (double)baseValue;", "double v = baseValue;")],
     None, "callback DP -> fonction pure ; corps inchangé.", 4),
    ("methode", "RangeSliderCustom.cs",
     "private static double RayonSur(double rayon)",
     [("private static double RayonSur(double rayon)",
       "public static double RayonSur(double rayon)"),
      ("BornesSecurite", "BornesExtrait")],
     None, "garde géométrique des rayons (v59, lot 5B — même garde que SliderCustom W8) : visibilité public ; plafond central BornesExtrait.TailleLayoutMax (fuzz équipe 4). La reconstruction CornerRadius de CoerceCornerRadius est de la colle WPF vérifiée par compilation.", 4),
    ("methode", "RangeSliderCustom.cs",
     "private static double? DeltaGlissement(double changement, double course, double plage, bool vertical)",
     [("private static double? DeltaGlissement(double changement, double course, double plage, bool vertical)",
       "public static double? DeltaGlissement(double changement, double course, double plage, bool vertical)")],
     None, "delta de glissement (v59, lot 5B) : visibilité public ; corps inchangé (delta NaN -> null, delta infini conservé pour bornage par coercition).", 4),
    ("texte", "}\n"),
])

travail("Slider.Extrait.cs", ["System", "System.Collections.Generic"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class SliderExtrait\n{\n"),
    ("methode", "SliderCustom.cs", "private double ApplySnap(double value)",
     [("private double ApplySnap(double value)",
       "public static double ApplySnap(double value, bool isSnapToTickEnabled, "
       "double tickFrequency, double minimum, double maximum, "
       "IReadOnlyList<double>? ticks = null)"),
      ("DoubleCollection ticks = Ticks;", "")],
     [(r"\bIsSnapToTickEnabled\b", "isSnapToTickEnabled"),
      (r"\bTickFrequency\b", "tickFrequency"),
      (r"\bMinimum\b", "minimum"), (r"\bMaximum\b", "maximum")],
     "propriétés héritées de Slider/RangeBase (IsSnapToTickEnabled, TickFrequency, "
     "Minimum, Maximum) -> paramètres ; les gardes v57 (valeur NaN -> Minimum, "
     "fréquence non finie/nulle/négative -> valeur, snap NaN -> valeur, borne "
     "NaN -> valeur) sont dans le corps verbatim. Le bornage [Minimum, Maximum] "
     "vit depuis le 2026-12-05 dans CoerceValueSlider (reproduction de "
     "ConstrainToRange + réécriture TwoWay différée) : non extrait, prouvé "
     "par le harnais (VAL-44), la partie pure est le clamp ci-dessus.", 4),
    ("methode", "SliderCustom.cs",
     "private static object CoerceThumbSize(DependencyObject d, object baseValue)",
     [("private static object CoerceThumbSize(DependencyObject d, object baseValue)",
       "public static double CoerceThumbSize(double baseValue)"),
      ("BornesSecurite", "BornesExtrait"),
      ("double v = (double)baseValue;", "double v = baseValue;")],
     None, "callback DP -> fonction pure ; corps inchangé.", 4),
    ("methode", "SliderCustom.cs",
     "private static object CoerceTrackHeight(DependencyObject d, object baseValue)",
     [("private static object CoerceTrackHeight(DependencyObject d, object baseValue)",
       "public static double CoerceTrackHeight(double baseValue)"),
      ("BornesSecurite", "BornesExtrait"),
      ("double v = (double)baseValue;", "double v = baseValue;")],
     None, "callback DP -> fonction pure ; corps inchangé.", 4),
    ("methode", "SliderCustom.cs",
     "private static double RayonSur(double rayon)",
     [("private static double RayonSur(double rayon)",
       "public static double RayonSur(double rayon)"),
      ("BornesSecurite", "BornesExtrait")],
     None, "garde géométrique des rayons (v58, W8) : visibilité public ; plafond central BornesExtrait.TailleLayoutMax (fuzz équipe 4). La reconstruction CornerRadius de CoerceCornerRadius (Slider/TabControl/Divider) est de la colle WPF vérifiée par compilation.", 4),
    ("texte", "}\n"),
])

# ==================================================================
# 3. NumericUpDownCustom — Clamp, CommitText, SyncTextFromValue
# ==================================================================
travail("Numeric.Extrait.cs", ["System", "System.Globalization"], [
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
      ("if (_valueBox.Text.Length > LongueurMaxSaisie)\n"
       "        {\n"
       "            SyncTextFromValue(force: true);\n"
       "            return;\n"
       "        }",
       "if (texte != null && texte.Length > LongueurMaxSaisie) return false;"),
      ("string texteAnalyse = BornesSecurite.NormaliserChiffresNatifs(\n"
       "            _valueBox.Text, CultureInfo.CurrentCulture);",
       "string texteAnalyse = BornesExtrait.NormaliserChiffresNatifs(texte, culture);"),
      ("double.TryParse(texteAnalyse, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out double parsed)",
       "double.TryParse(texteAnalyse, NumberStyles.Float | NumberStyles.AllowThousands, culture, out double parsed)"),
      ("SetCurrentValue(ValueProperty, parsed);", "valeur = parsed;\n            return true;"),
      ("SyncTextFromValue(force: true);", "return false;")],
     None,
     "corps de CommitText (v57, C17 : AllowThousands ajouté) : _valueBox.Text -> paramètre texte ; CurrentCulture -> "
     "paramètre culture (valeur au moment de l'appel) ; SetCurrentValue(ValueProperty, "
     "parsed) -> retour de parsed (l'appelant applique Clamp, comme CoerceValue le "
     "faisait) ; SyncTextFromValue() final (reformatage d'affichage) -> return false "
     "(texte invalide = valeur inchangée) ; plafond de saisie 512 "
     "(v59, lot 3B) : garde -> return false sans parse."),
    ("extrait", "NumericUpDownCustom.cs",
     "internal const int LongueurMaxFormat",
     "internal const int LongueurMaxFormat",
     [("internal const int", "public const int")], None,
     "plafond du format (v59, lot 2C : 256 caractères), verbatim sauf visibilité.", 4),
    ("expression", "NumericUpDownCustom.cs",
     "internal static string? PlafonnerFormat(string? format)",
     [("internal static string? PlafonnerFormat", "public static string? PlafonnerFormat")],
     None,
     "plafonnement du format (v59, lot 2C), verbatim sauf visibilité.", 4),
    ("extrait", "NumericUpDownCustom.cs",
     "internal const int LongueurMaxSaisie",
     "internal const int LongueurMaxSaisie",
     [("internal const int", "public const int")], None,
     "plafond de saisie (v59, lot 3B : 512 caractères), verbatim sauf visibilité.", 4),
    ("methode", "NumericUpDownCustom.cs",
     "internal static double AssainirEspacement(double valeur)",
     [("internal static double AssainirEspacement", "public static double AssainirEspacement")],
     None, "verbatim sauf visibilité (coin NaN/infini/négatif -> 0, v59 lot 3B, miroir TagBox).", 4),
    ("methode", "NumericUpDownCustom.cs",
     "private static bool FormatValide(string format)",
     [("private static bool FormatValide", "public static bool FormatValide")],
     None, "verbatim sauf visibilité (guillemets équilibrés, v59 : garde du format tronqué).", 4),
    ("corps", "NumericUpDownCustom.cs", "private void SyncTextFromValue(bool force)",
     "    public static string Formater(double valeur, string? format, CultureInfo culture)",
     [("if (_valueBox == null) return;\n", "format = PlafonnerFormat(format);\n"),
      # Garde frappe en cours (audit équipe 1) : état UI, hors fonction pure.
      ("        if (!force && _valueBox.IsKeyboardFocusWithin && _valueBox.Text != _texteSynchronise)\n            return;\n", ""),
      ("        _texteSynchronise = texte;\n", ""),
      ("string texte;\n", ""),
      ("texte = Format != null && FormatValide(Format)\n"
       "                && BornesSecurite.FormatNumeriqueSur(Format)\n"
       "                ? BornesSecurite.TronquerSortieFormat(\n"
       "                    Value.ToString(Format, CultureInfo.CurrentCulture))\n"
       "                : Value.ToString(CultureInfo.CurrentCulture);",
       "return format != null && FormatValide(format)\n"
       "                && BornesExtrait.FormatNumeriqueSur(format)\n"
       "                ? BornesExtrait.TronquerSortieFormat(\n"
       "                    valeur.ToString(format, culture))\n"
       "                : valeur.ToString(culture);"),
      ("            texte = Value.ToString(CultureInfo.CurrentCulture);",
       "            return valeur.ToString(culture);"),
      ("        if (_valueBox.Text != texte) _valueBox.Text = texte;\n", "")],
     None,
     "corps de SyncTextFromValue : affectations _valueBox.Text -> retours ; DP "
     "Value/Format et CurrentCulture -> paramètres ; le try/catch "
     "FormatException v57 (C5, repli nombre brut) est conservé tel quel ; "
     "le paramètre format est plafonné en tête (v59, lot 2C : dans le "
     "contrôle, c'est la coercition DP CoerceFormat qui plafonne la "
     "valeur effective lue par SyncTextFromValue)."),
    ("methode", "NumericUpDownCustom.cs",
     "private static object CoerceMinimum(DependencyObject d, object baseValue)",
     [("private static object CoerceMinimum(DependencyObject d, object baseValue)",
       "public static double CoerceMinimum(double baseValue, double maximum)"),
      ("double v = (double)baseValue;", "double v = baseValue;"),
      ("if (d is NumericUpDownCustom c && double.IsPositiveInfinity(v) && v > c.Maximum)\n"
       "            return c.Maximum;",
       "if (double.IsPositiveInfinity(v) && v > maximum)\n"
       "            return maximum;")],
     None,
     "coercition Minimum (v58, W4) : callback DP -> fonction pure, DP Maximum "
     "-> paramètre maximum ; corps inchangé (NaN -> 0, +infini -> Maximum).", 4),
    ("methode", "NumericUpDownCustom.cs",
     "private static object CoerceMaximum(DependencyObject d, object baseValue)",
     [("private static object CoerceMaximum(DependencyObject d, object baseValue)",
       "public static double CoerceMaximum(double baseValue, double minimum)"),
      ("double v = (double)baseValue;", "double v = baseValue;"),
      ("return d is NumericUpDownCustom c && Compat.EstFini(c.Minimum) && v < c.Minimum\n"
       "            ? c.Minimum\n"
       "            : v;",
       "return Compat.EstFini(minimum) && v < minimum ? minimum : v;")],
     None,
     "coercition Maximum (v58, W4) : callback DP -> fonction pure, DP Minimum "
     "-> paramètre minimum ; corps inchangé (NaN -> 100, sous Minimum fini -> Minimum).", 4),
    ("methode", "NumericUpDownCustom.cs",
     "private static object CoerceIncrement(DependencyObject d, object baseValue)",
     [("private static object CoerceIncrement(DependencyObject d, object baseValue)",
       "public static double CoerceIncrement(double baseValue)"),
      ("double v = (double)baseValue;", "double v = baseValue;")],
     None,
     "coercition Increment (v58, W4) : callback DP -> fonction pure ; corps "
     "inchangé (non fini -> défaut 1, négatif et 0 respectés).", 4),
    ("texte", "    public static double Incrementer(double valeur, double increment, "
              "double minimum, double maximum)\n    {\n"),
    ("extrait", "NumericUpDownCustom.cs",
     "double cible = Value + delta;",
     "SetCurrentValue(ValueProperty, cible);",
     [("double cible = Value + delta;",
       "double cible = valeur + CoerceIncrement(increment);"),
      ("if (double.IsNaN(cible)) cible = Value;",
       "if (double.IsNaN(cible)) cible = valeur;"),
      ("else if (cible > Maximum) cible = Maximum;",
       "else if (cible > maximum) cible = maximum;"),
      ("else if (cible < Minimum) cible = Minimum;",
       "else if (cible < minimum) cible = minimum;"),
      ("SetCurrentValue(ValueProperty, cible);", "return cible;")],
     None,
     "pose du bouton + / flèche haut : cible bornée AVANT la pose "
     "(audit 2e ronde D13 : la validation DP refuse NaN/±Infini, un "
     "pas peut déborder) -> fonction pure (Value/Minimum/Maximum "
     "deviennent paramètres, SetCurrentValue devient return). Le pas "
     "négatif est le même appel avec un increment négatif.", 8),
    ("texte", "    }\n}\n"),
])

# ==================================================================
# 4. PaginationCustom — ComputeVisiblePages + coercitions
# ==================================================================
travail("Pagination.Extrait.cs", ["System", "System.Collections.Generic"], [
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
       "        int coercee = Math.Max(1, Math.Min(Math.Max(1, c.TotalPages), page));\n"
       "        // Réécriture différée de la source TwoWay (audit round 5,\n"
       "        // même patron que ProgressBarCustom) : poser 99999 quand\n"
       "        // la page effective est déjà la dernière ne change pas\n"
       "        // l'effective, aucun callback ne part et la source\n"
       "        // garderait 99999 (la persistance W5 ci-dessous ne couvre\n"
       "        // que les changements de TotalPages).\n"
       "        if (coercee != page) c.PlanifierCorrectionPage();\n"
       "        return coercee;",
       "return Math.Max(1, Math.Min(Math.Max(1, totalPages), page));")],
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
      ("return Compat.Borner((int)baseValue, 0, 100);", "return Compat.Borner(baseValue, 0, 100);")],
     None, "callback DP -> fonction pure ; corps inchangé (plafond 100 v59).", 4),
    ("texte", "}\n"),
])

# ==================================================================
# 4b. DividerCustom (v58, W8) + PasswordBoxCustom (v58, W14)
# ==================================================================
travail("Divider.Extrait.cs", ["System", "System.Collections.Generic", "System.Globalization"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class DividerExtrait\n{\n"),
    ("methode", "DividerCustom.cs",
     "private static DoubleCollection? TryParseLinePattern(string? pattern)",
     [("private static DoubleCollection? TryParseLinePattern(string? pattern)",
       "public static List<double>? TryParseLinePattern(string? pattern)"),
      ("DoubleCollection motif = new();", "List<double> motif = new();")],
     None,
     "motif de trait (v58, W8) : DoubleCollection (WPF) -> List<double> ; "
     "corps inchangé (non-finies ignorées, négatifs -> 0, rien de lisible -> null).", 4),
    ("methode", "DividerCustom.cs",
     "private WPF.Thickness EffectiveTextPadding(bool horizontal)",
     [("private WPF.Thickness EffectiveTextPadding(bool horizontal)",
       "public static (double Left, double Top, double Right, double Bottom) "
       "EffectiveTextPadding(double textSpacing, bool horizontal)"),
      ("return new WPF.Thickness(\n"
       "            Math.Max(0, left), Math.Max(0, top), Math.Max(0, right), Math.Max(0, bottom));",
       "return (Math.Max(0, left), Math.Max(0, top), Math.Max(0, right), Math.Max(0, bottom));")],
     [(r"\bTextSpacing\b", "textSpacing")],
     "marge de pastille (v58, W8) : Thickness (WPF) -> tuple, DP TextSpacing "
     "-> paramètre ; corps inchangé (non fini -> automatique 8/2).", 4),
    ("expression", "DividerCustom.cs",
     "private static double ComposanteMarge(double valeur)",
     [("private static double ComposanteMarge(double valeur)",
       "public static double ComposanteMarge(double valeur)")],
     None,
     "composante de marge (v58, W8) : visibilité public ; corps inchangé "
     "(non finie -> 8).", 4),
    ("texte", "}\n"),
])

travail("PasswordBox.Extrait.cs", ["System"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class PasswordBoxExtrait\n{\n"),
    ("methode", "PasswordBoxCustom.cs",
     "private static object CoerceMaxLength(DependencyObject d, object baseValue)",
     [("private static object CoerceMaxLength(DependencyObject d, object baseValue)",
       "public static int CoerceMaxLength(int baseValue)"),
      ("return Math.Max(0, (int)baseValue);", "return Math.Max(0, baseValue);")],
     None,
     "coercition MaxLength (v58, W14) : callback DP -> fonction pure ; corps "
     "inchangé (négatif -> 0 = illimité).", 4),
    ("expression", "PasswordBoxCustom.cs",
     "private static bool DepasseMaxLength(string? password, int maxLength)",
     [("private static bool DepasseMaxLength(string? password, int maxLength)",
       "public static bool DepasseMaxLength(string? password, int maxLength)")],
     None,
     "dépassement MaxLength (v58, W14) : visibilité public ; corps inchangé.", 4),
    ("expression", "PasswordBoxCustom.cs",
     "internal static bool DepasseMaxLengthLongueur(int longueur, int maxLength)",
     [("internal static bool DepasseMaxLengthLongueur(int longueur, int maxLength)",
       "public static bool DepasseMaxLengthLongueur(int longueur, int maxLength)")],
     None,
     "dépassement MaxLength par longueur (v59, lot 3) : le chemin "
     "SecureString décide sans matérialiser la chaîne ; visibilité "
     "public, corps inchangé.", 4),
    ("texte", "}\n"),
])

# ==================================================================
# 5. DataHelper — ParseData (dispatch JSON/ancien) / SerializeData JSON
#    (v59 lot 4A : l'ancien écrivain v57 est une référence figée)
# ==================================================================
travail("DataHelper.Extrait.cs", ["System", "System.Buffers", "System.Collections.Generic", "System.Diagnostics", "System.Globalization", "System.Runtime.CompilerServices", "System.Text", "System.Text.Encodings.Web", "System.Text.Json", "System.Text.Unicode"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class DataHelperExtrait\n{\n"),
    ("extrait", "DataHelper.cs",
     "private const int LongueurMaxData",
     "private const int LongueurMaxData",
     [("private const int", "public const int")], None,
     "borne de lecture v59 (1 000 000 caractères, les deux formats), verbatim sauf visibilité.", 4),
    ("extrait", "DataHelper.cs",
     "private const string PrefixeDetectionJson",
     "private const string PrefixeDetectionJson",
     [("private const string", "public const string")], None,
     "préfixe de routage JSON v59, verbatim sauf visibilité.", 4),
    ("extrait", "DataHelper.cs",
     "private const string FormatJsonV1",
     "private const string FormatJsonV1",
     [("private const string", "public const string")], None,
     "version de format JSON v59, verbatim sauf visibilité.", 4),
    ("extrait", "DataHelper.cs",
     "private static volatile JavaScriptEncoder? _encodeurJson;",
     "_encodeurJson ??= JavaScriptEncoder.Create(UnicodeRanges.All);",
     [("private static", "public static")], None,
     "encodeur JSON paresseux réessayable v0.2.3 (UnicodeRanges.All), verbatim sauf visibilité.", 4),
    ("extrait", "DataHelper.cs",
     "private static readonly ConditionalWeakTable<string, Dictionary<string, string>> CacheParse",
     "private static readonly ConditionalWeakTable<string, Dictionary<string, string>> CacheParse",
     [("private static readonly", "public static readonly")], None,
     "cache de parse par instance de chaîne (SEC-37), verbatim sauf visibilité.", 4),
    ("methode", "DataHelper.cs",
     "private static Dictionary<string, string> ParseData(string? data)",
     [("private static Dictionary<string, string> ParseData(string? data)",
       "public static Dictionary<string, string> ParseData(string? data)")],
     None,
     "dispatch v59 : borne de longueur, routage JSON/ancien format, résultat mémoïsé par instance (SEC-37) ; verbatim sauf visibilité.", 4),
    ("methode", "DataHelper.cs",
     "private static bool CommenceCommeObjetJsonData(string data)",
     [("private static bool CommenceCommeObjetJsonData", "public static bool CommenceCommeObjetJsonData")],
     None, "routage JSON v59 (objet JSON Data détectable + garde legacy premier séparateur, SEC-37 run 23:47), verbatim sauf visibilité.", 4),
    ("expression", "DataHelper.cs",
     "private static bool EstCleDataJson(string cle)",
     [("private static bool EstCleDataJson", "public static bool EstCleDataJson")],
     None, "verbatim sauf visibilité (clés format/data, casse ignorée, SEC-37 re-vérification 2026-12-06).", 4),
    ("methode", "DataHelper.cs",
     "private static void SauterEspacesJson(string data, ref int i)",
     [("private static void SauterEspacesJson", "public static void SauterEspacesJson")],
     None, "verbatim sauf visibilité.", 4),
    ("methode", "DataHelper.cs",
     "private static string? LireCleJson(string data, ref int i)",
     [("private static string? LireCleJson", "public static string? LireCleJson")],
     None, "verbatim sauf visibilité (décodage borné des clés JSON, échappements unicode compris, SEC-37 re-vérification 2026-12-06).", 4),
    ("methode", "DataHelper.cs",
     "private static bool LireHex4(string data, int debut, out int code)",
     [("private static bool LireHex4", "public static bool LireHex4")],
     None, "verbatim sauf visibilité (lecture hexadécimale bornée des échappements unicode).", 4),
    ("methode", "DataHelper.cs",
     "private static bool SauterValeurJson(string data, ref int i)",
     [("private static bool SauterValeurJson", "public static bool SauterValeurJson")],
     None, "verbatim sauf visibilité (saut borné 8 192 vers la 2e clé).", 4),
    ("methode", "DataHelper.cs",
     "private static int DebutApresPrefixes(string data)",
     [("private static int DebutApresPrefixes", "public static int DebutApresPrefixes")],
     None, "verbatim sauf visibilité (espaces Unicode + BOM U+FEFF).", 4),
    ("methode", "DataHelper.cs",
     "private static Dictionary<string, string> EchecJson(string raison)",
     [("private static Dictionary<string, string> EchecJson", "public static Dictionary<string, string> EchecJson")],
     None, "échec propre v59 (vide + TraceWarning), verbatim sauf visibilité.", 4),
    ("methode", "DataHelper.cs",
     "private static Dictionary<string, string> ParseDataJson(string data)",
     [("private static Dictionary<string, string> ParseDataJson", "public static Dictionary<string, string> ParseDataJson")],
     None, "lecteur JSON strict v59 (System.Text.Json, MaxDepth 8), verbatim sauf visibilité.", 4),
    ("methode", "DataHelper.cs",
     "private static Dictionary<string, string> ParseDataLegacy(string? data)",
     [("private static Dictionary<string, string> ParseDataLegacy(string? data)",
       "public static Dictionary<string, string> ParseDataLegacy(string? data)")],
     None,
     "ancien parseur v46-v58 renommé ParseDataLegacy en v59 : corps bit-à-bit "
     "identique à l'ancien ParseData ; SplitUnescaped/IndexOfUnescaped/"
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
    ("texte",
     "    // Référence ancien écrivain (v57), copie FIGÉE : la librairie\n"
     "    // ne contient plus cet écrivain depuis v59 (SerializeData écrit\n"
     "    // du JSON) ; ces deux méthodes servent aux tests différentiels\n"
     "    // (générer des sorties de l'ancien écrivain et prouver qu'elles\n"
     "    // ne sont jamais détectées JSON). Corps verbatim v57, seul le\n"
     "    // nom SerializeDataLegacy distingue la référence.\n"
     "    public static string EscapeData(string texte)\n"
     "    {\n"
     "        int debut = 0;\n"
     "        while (debut < texte.Length && char.IsWhiteSpace(texte[debut])) debut++;\n"
     "        int fin = texte.Length - 1;\n"
     "        while (fin >= debut && char.IsWhiteSpace(texte[fin])) fin--;\n"
     "        StringBuilder sb = new(texte.Length);\n"
     "        for (int i = 0; i < texte.Length; i++)\n"
     "        {\n"
     "            char c = texte[i];\n"
     "            bool bord = i < debut || i > fin;\n"
     "            switch (c)\n"
     "            {\n"
     "                case '\\\\': sb.Append(\"\\\\\\\\\"); break;\n"
     "                case ';': sb.Append(\"\\\\;\"); break;\n"
     "                case '=': sb.Append(\"\\\\=\"); break;\n"
     "                case '\\n': sb.Append(\"\\\\n\"); break;\n"
     "                case '\\r': sb.Append(\"\\\\r\"); break;\n"
     "                case '\\t': sb.Append(\"\\\\t\"); break;\n"
     "                case ' ' when bord: sb.Append(\"\\\\s\"); break;\n"
     "                default:\n"
     "                    if (bord && char.IsWhiteSpace(c))\n"
     "                        sb.Append(\"\\\\u\").Append(((int)c).ToString(\"X4\", CultureInfo.InvariantCulture));\n"
     "                    else\n"
     "                        sb.Append(c);\n"
     "                    break;\n"
     "            }\n"
     "        }\n"
     "        return sb.ToString();\n"
     "    }\n"
     "    public static string? SerializeDataLegacy(Dictionary<string, string> paires)\n"
     "    {\n"
     "        if (paires.Count == 0) return null;\n"
     "        List<string> morceaux = new();\n"
     "        foreach (KeyValuePair<string, string> paire in paires)\n"
     "            morceaux.Add(EscapeData(paire.Key) + \"=\" + EscapeData(paire.Value));\n"
     "        return string.Join(\";\", morceaux);\n"
     "    }\n"),
    ("methode", "DataHelper.cs",
     "private static string? SerializeData(Dictionary<string, string> paires)",
     [("private static string? SerializeData(Dictionary<string, string> paires)",
       "public static string? SerializeData(Dictionary<string, string> paires)")],
     None, "écrivain JSON v59 (Utf8JsonWriter manuel), verbatim sauf visibilité.", 4),
    ("corps", "DataHelper.cs",
     "private static string? GetDataValueCore(DependencyObject element, string name)",
     "    public static string? GetDataValue(string? data, string name)",
     [("Compat.ThrowIfNull(element);\n", ""),
      ("ParseData(GetDataCore(element))", "ParseData(data)")],
     None,
     "corps de GetDataValue : la chaîne attachée (GetData(element)) devient le "
     "paramètre data ; le garde élément null est retiré (pas d'élément ici)."),
    ("corps", "DataHelper.cs",
     "private static void SetDataValueCore(DependencyObject element, string name, string value)",
     "    public static string? SetDataValue(string? data, string name, string? value)",
     [("Compat.ThrowIfNull(element);\n", ""),
      ("if (string.IsNullOrWhiteSpace(name)) return;",
       "if (string.IsNullOrWhiteSpace(name)) return data;"),
      ("AvertirSiDataIllisible(element);\n", ""),
      ("ParseData(GetDataCore(element))", "ParseData(data)"),
      ("SetDataCore(element, SerializeData(paires));", "return SerializeData(paires);")],
     None,
     "corps de SetDataValue : SetData(element, ...) -> retour de la nouvelle "
     "chaîne ; nom vide -> retourne data inchangée (l'original ne touche à rien)."),
    ("corps", "DataHelper.cs",
     "private static bool RemoveDataValueCore(DependencyObject element, string name)",
     "    public static bool RemoveDataValue(string? data, string name, out string? nouveauData)",
     [("Compat.ThrowIfNull(element);", "nouveauData = data;"),
      ("AvertirSiDataIllisible(element);\n", ""),
      ("ParseData(GetDataCore(element))", "ParseData(data)"),
      ("SetDataCore(element, SerializeData(paires));", "nouveauData = SerializeData(paires);")],
     None,
     "corps de RemoveDataValue : SetData(element, ...) -> paramètre out "
     "nouveauData (inchangé quand le retour est faux, comme l'original)."),
    ("corps", "DataHelper.cs",
     "private static bool HasDataValueCore(DependencyObject element, string name)",
     "    public static bool HasDataValue(string? data, string name)",
     [("Compat.ThrowIfNull(element);\n", ""),
      ("ParseData(GetDataCore(element))", "ParseData(data)")],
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
travail("ColorPicker.Extrait.cs", ["System", "System.Globalization"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class ColorPickerExtrait\n{\n"),
    ("methode", "ColorPickerCustom.cs",
     "public static bool TryParseHex(string? texte, out Media.Color couleur)",
     [("public static bool TryParseHex(string? texte, out Media.Color couleur)",
       "public static bool TryParseHex(string? texte, out uint argb)"),
      ("couleur = Media.Colors.Black;", "argb = 0xFF000000u;"),
      ("BornesSecurite.NormaliserChiffresNatifs(", "BornesExtrait.NormaliserChiffresNatifs("),
      ("couleur = Media.Color.FromArgb(\n"
       "            (byte)(valeur >> 24),\n"
       "            (byte)(valeur >> 16),\n"
       "            (byte)(valeur >> 8),\n"
       "            (byte)valeur);",
       "argb = valeur;")],
     None,
     "Media.Color -> uint ARGB (0xAARRGGBB) : Colors.Black -> 0xFF000000, "
     "Color.FromArgb(a,r,g,b) -> la valeur uint parsée telle quelle "
     "(les décalages de l'original recomposent exactement valeur). "
     "Le reste (borne d'entrée par span v59 lot 5B : forme "
     "trimée > 9 rejetée sans copie, Trim, #, expansions 3/4 "
     "chiffres, préfixe FF des 6 chiffres, uint.TryParse "
     "HexNumber invariant — v58 W9 : #AARRGGBB accepté, alpha "
     "préservé) est inchangé.", 4),
    ("methode", "ColorPickerCustom.cs", "public static string ToHex(Media.Color couleur)",
     [("public static string ToHex(Media.Color couleur)",
       "public static string ToHex(uint argb)"),
      ("couleur.A", "((argb >> 24) & 0xFF)"),
      ("couleur.R", "((argb >> 16) & 0xFF)"),
      ("couleur.G", "((argb >> 8) & 0xFF)"),
      ("couleur.B", "(argb & 0xFF)")],
     None,
     "Media.Color -> uint ARGB : .A/.R/.G/.B -> extractions par "
     "décalage. Alpha opaque -> #RRGGBB, sinon #AARRGGBB (v58 W9 : "
     "aller-retour hex sans perte d'alpha).", 4),
    ("methode", "ColorPickerCustom.cs",
     "private static byte CanalSur(double valeur)",
     [("private static byte CanalSur(double valeur)",
       "public static byte CanalSur(double valeur)")],
     None, "canal RGB sûr (v59, lot 5B) : visibilité public ; corps inchangé (non fini -> 0, fini borné [0, 255] puis tronqué).", 4),
    ("texte", "}\n"),
])

# ==================================================================
# 7. AutoCompleteBoxCustom — GetDisplayText / résolution de chemin,
#    + SuggestionFilterHelper partagé (v59, Lot 4C, Common.cs)
# ==================================================================
travail("AutoComplete.Extrait.cs",
        ["System", "System.Collections.Generic", "System.Linq", "System.Reflection"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"),
    ("methode", "AutoCompleteBoxCustom.cs", "public enum AutoCompleteFilterMode",
     None, None, "verbatim (énumération du mode de filtrage).", 0),
    ("texte", "\npublic static class AutoCompleteExtrait\n{\n"
              + '    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string[]> _cacheSegmentsChemin = new();\n    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(Type Type, string Nom), PropertyInfo?> _cacheProprietesChemin = new();\n    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, (PropertyInfo? Chaine, PropertyInfo? Entier, bool ChaineAmbigue)> _cacheIndexeursChemin = new();\n\n    // Compteurs des caches (v58, W7) : surface de test seulement,\n    // pour prouver que la recherche PropertyInfo est cachée\n    // (le compte ne bouge plus après la première résolution).\n    public static int NombreEntreesCacheProprietes => ComboSyncSim.NombreEntreesCacheProprietes;\n    public static int NombreEntreesCacheIndexeurs => ComboSyncSim.NombreEntreesCacheIndexeurs;\n    public static int NombreEntreesCacheSegments => ComboSyncSim.NombreEntreesCacheSegments;\n\n'),
    ("texte", "    // GetDisplayText délègue à ComboBoxCustom."
              "ResoudreTexteAffiche (round 2, L2A-02) : wrapper "
              "vers l'extrait ComboBox, même résolution gardée.\n"
              "    public static string GetDisplayText(object? item, string? displayMemberPath) =>\n"
              "        ComboSyncSim.ResoudreTexteAffiche(item, displayMemberPath);\n\n"),
    ("methode", "AutoCompleteBoxCustom.cs",
     "private static object? GetPathValue(object? item, string? path)",
     [("BornesSecurite", "BornesExtrait"), ("private static object? GetPathValue", "public static object? GetPathValue")],
     None, "verbatim sauf visibilité (même résolution que ComboBoxCustom).", 4),
    ("methode", "AutoCompleteBoxCustom.cs",
     "private static object? ResolvePathSegment(object current, string segment)",
     None, None, "verbatim.", 4),
    ("methode", "AutoCompleteBoxCustom.cs",
     "private static object? ResolvePropertyValue(object current, string name)",
     [("BornesSecurite", "BornesExtrait")], None, "verbatim (getter gardé par try/catch dans l'original ; recherche PropertyInfo cachée par (type, nom), v58 W7).", 4),
    ("methode", "AutoCompleteBoxCustom.cs",
     "private static object? ResolveIndexerValue(object current, string key)",
     [("BornesSecurite", "BornesExtrait")], None, "verbatim (indexeurs cachés par type, v58 W7).", 4),
    ("texte", "    // Wrappers de compatibilité (v59, Lot 4C) : les anciens points\n"
              "    // d'entrée des tests passent maintenant par le helper partagé\n"
              "    // extrait ci-dessous — même sémantique (Correspond =\n"
              "    // l'ancien corps de MatchesFilter, plafond effectif près).\n"
              "    public static bool MatchesFilter(object item, string filtre, AutoCompleteFilterMode filterMode, string? displayMemberPath)\n"
              "    {\n"
              "        if (string.IsNullOrEmpty(filtre)) return true;\n"
              "        return SuggestionFilterHelper.Correspond(GetDisplayText(item, displayMemberPath), filtre, filterMode);\n"
              "    }\n"
              "    public static List<object?> Filtrer(IEnumerable<object?>? itemsSource, string filtre, int maxSuggestions, AutoCompleteFilterMode filterMode, string? displayMemberPath)\n"
              "    {\n"
              "        var filtreur = new SuggestionFilterHelper();\n"
              "        filtreur.DefinirSource(itemsSource);\n"
              "        return filtreur.Filtrer(filtre, filterMode, maxSuggestions,\n"
              "            item => GetDisplayText(item, displayMemberPath)).Cast<object?>().ToList();\n"
              "    }\n"
              "    public static List<object?> MaterialiserSourceSure(System.Collections.IEnumerable? source)\n"
              "        => SuggestionFilterHelper.MaterialiserSourceSure(source);\n"
              "}\n"),
    ("extrait_equilibre", "HelpersInternes.cs", "internal sealed class SuggestionFilterHelper",
     [("internal sealed class SuggestionFilterHelper", "public sealed class SuggestionFilterHelper"),
      ("    internal const int PlafondDefaut", "    public const int PlafondDefaut"),
      ("    internal event Action? SourceChangee;", "    public event Action? SourceChangee;"),
      ("    internal void DefinirSource", "    public void DefinirSource"),
      ("    internal void InvaliderTextes", "    public void InvaliderTextes"),
      ("    internal static int LimiteEffective", "    public static int LimiteEffective"),
      ("    internal static bool Correspond", "    public static bool Correspond"),
      ("    internal static bool EstProlongement", "    public static bool EstProlongement"),
      ("BornesSecurite.", "BornesExtrait."),
      ("    internal static List<object?> MaterialiserSourceSure", "    public static List<object?> MaterialiserSourceSure"),
      # Enveloppe AccessCollection (verrou WPF) hors console.
      ("            System.Windows.Data.BindingOperations.AccessCollection(source, () =>\n"
       "            {\n", ""),
      ("            }, writeAccess: false);\n", ""),
      ("    internal List<object> Filtrer", "    public List<object> Filtrer"),
      # Renvoi Dispatcher (re-vérification INCC faible) : hors
      # extraction (console sans WPF) ; la garde d'émetteur et
      # l'invalidation restent extraites et testées.
      ("    private Dispatcher? _dispatcher;\n", ""),
      ("        _dispatcher ??= Dispatcher.CurrentDispatcher;\n", ""),
      ("        if (_dispatcher != null && !_dispatcher.CheckAccess())\n"
       "        {\n"
       "            try { _dispatcher.BeginInvoke(new Action(() => Source_CollectionChanged(sender, e))); }\n"
       "            catch (Exception) { /* Dispatcher en arrêt : rien à synchroniser */ }\n"
       "            return;\n"
       "        }\n", ""),
      # Manager faible WPF : hors extraction (console sans
      # WindowsBase) — abonnement direct équivalent pour les
      # tests d'invalidation (le manager est prouvé par les
      # filets harnais VIE-16, pas par la console).
      ("System.Collections.Specialized.CollectionChangedEventManager.AddHandler(\n                _observable, Source_CollectionChanged);",
       "_observable.CollectionChanged += Source_CollectionChanged;"),
      ("System.Collections.Specialized.CollectionChangedEventManager.RemoveHandler(\n                    _observable, Source_CollectionChanged);",
       "_observable.CollectionChanged -= Source_CollectionChanged;"),
      ("System.Collections.Specialized.CollectionChangedEventManager.RemoveHandler(\n                _observable, Source_CollectionChanged);",
       "_observable.CollectionChanged -= Source_CollectionChanged;")],
     None,
     "SuggestionFilterHelper (v59, Lot 4C) verbatim sauf visibilité "
     "(internal -> public) ; caches de matérialisation/textes, filtrage "
     "incrémental, plafond effectif 1000. Remplace les anciennes "
     "extractions MatchesFilter/Filtrer/MaterialiserSourceSure "
     "d'AutoCompleteBoxCustom.cs (déplacées dans le helper partagé).", 0),
])

travail("SearchBox.Extrait.cs",
        ["System", "System.Reflection"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class SearchBoxExtrait\n{\n"
              + '    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string[]> _cacheSegmentsChemin = new();\n    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(Type Type, string Nom), PropertyInfo?> _cacheProprietesChemin = new();\n    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, (PropertyInfo? Chaine, PropertyInfo? Entier, bool ChaineAmbigue)> _cacheIndexeursChemin = new();\n\n    // Compteurs des caches (v58, W7) : surface de test seulement,\n    // pour prouver que la recherche PropertyInfo est cachée\n    // (le compte ne bouge plus après la première résolution).\n    public static int NombreEntreesCacheProprietes => ComboSyncSim.NombreEntreesCacheProprietes;\n    public static int NombreEntreesCacheIndexeurs => ComboSyncSim.NombreEntreesCacheIndexeurs;\n    public static int NombreEntreesCacheSegments => ComboSyncSim.NombreEntreesCacheSegments;\n\n'),
    ("texte", "    // GetSuggestionText délègue à ComboBoxCustom."
              "ResoudreTexteAffiche (round 2, L2A-02) : wrapper "
              "vers l'extrait ComboBox, même résolution gardée.\n"
              "    public static string GetSuggestionText(object? item, string? displayMemberPath) =>\n"
              "        ComboSyncSim.ResoudreTexteAffiche(item, displayMemberPath);\n\n"),
    ("methode", "SearchBoxCustom.cs",
     "private static object? GetPathValue(object? item, string? path)",
     [("BornesSecurite", "BornesExtrait"), ("private static object? GetPathValue", "public static object? GetPathValue")],
     None, "verbatim sauf visibilité (même résolution que ComboBoxCustom).", 4),
    ("methode", "SearchBoxCustom.cs",
     "private static object? ResolvePathSegment(object current, string segment)",
     None, None, "verbatim.", 4),
    ("methode", "SearchBoxCustom.cs",
     "private static object? ResolvePropertyValue(object current, string name)",
     [("BornesSecurite", "BornesExtrait")], None, "verbatim (getter gardé par try/catch dans l'original ; recherche PropertyInfo cachée par (type, nom), v58 W7).", 4),
    ("methode", "SearchBoxCustom.cs",
     "private static object? ResolveIndexerValue(object current, string key)",
     [("BornesSecurite", "BornesExtrait")], None, "verbatim (indexeurs cachés par type, v58 W7).", 4),
    ("texte", "    // MatchesSuggestionFilter (v59, Lot 4C) : la comparaison vit\n"
              "    // dans SuggestionFilterHelper.Correspond (Common.cs, extrait\n"
              "    // dans AutoComplete.Extrait.cs, même assembly d'extractions) ;\n"
              "    // wrapper DP -> paramètres, comparaisons OrdinalIgnoreCase\n"
              "    // inchangées.\n"
              "    public static bool MatchesSuggestionFilter(object item, string filtre, AutoCompleteFilterMode filterMode, string? displayMemberPath)\n"
              "    {\n"
              "        if (string.IsNullOrEmpty(filtre)) return true;\n"
              "        return SuggestionFilterHelper.Correspond(GetSuggestionText(item, displayMemberPath), filtre, filterMode);\n"
              "    }\n"),
    ("texte", "}\n"),
])

# ==================================================================
# 8. Regex : TextBoxCustom.InputMask, PasswordBox/Reveal.CustomRegex
#    + force du mot de passe (PasswordRevealCustom.ComputeStrength)
# ==================================================================
travail("RegexValidation.Extrait.cs",
        ["System", "System.Collections.Generic", "System.Text.RegularExpressions"], [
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
              "    private bool _maskInvalid;\n"
              "    private static readonly Dictionary<string, Regex?> CacheMasques = new(StringComparer.Ordinal);\n"
              "    private static readonly object VerrouCacheMasques = new();\n\n"),
    ("extrait", "TextBoxCustom.cs",
     "internal const int LongueurMaxPatternRegex",
     "internal const int RegexCacheMax",
     None, None,
     "plafonds regex (v59, lot 2C : pattern 4096, texte 100000, cache 32), verbatim.", 4),
    ("methode", "TextBoxCustom.cs",
     "private static bool ProfondeurRegexExcessive(string pattern)",
     None, None,
     "garde anti-StackOverflow de compilation regex (audit équipe 1), verbatim.", 4),
    ("extrait", "TextBoxCustom.cs",
     "private static readonly RegexOptions OptionsNonBacktracking",
     "Enum.TryParse<RegexOptions>",
     None, None,
     "moteur NonBacktracking résolu par Enum.TryParse (décision D15, audit 2e ronde : net6 -> None + timeout), verbatim.", 4),
    ("methode", "TextBoxCustom.cs",
     "private static Regex? ObtenirRegexMasque(string pattern)",
     None, None,
     "cache de compilation borné (v59, lot 2C), verbatim : pattern trop "
     "long -> null sans compilation, purge totale à 32 entrées.", 4),
    ("methode", "TextBoxCustom.cs", "private void CompileMask()",
     [("private void CompileMask()", "public void CompileMask()")],
     None,
     "verbatim sauf visibilité. Le Regex v57 est construit ancré strict "
     "(\\A(?:...)\\z) avec timeout de 100 ms (dans ObtenirRegexMasque, "
     "v59 lot 2C) ; le catch RegexMatchTimeoutException de ValidateText "
     "est dans le corps verbatim.", 4),
    ("methode", "TextBoxCustom.cs", "private void ValiderUneFois()",
     [("private void ValiderUneFois()", "public void ValidateText()"),
      ("bool ancienValid = IsValid;\n"
       "        if (ancienValid != valid) SetValue(IsValidPropertyKey, valid);\n"
       "        _dernierMessageErreur = message;\n"
       "        // Rendu + notification UIA par le mécanisme partagé\n"
       "        // (ValidationHelper, v61) : le message passe par la\n"
       "        // rangée réservée (fini le saut Collapsed -> Visible)\n"
       "        // et le HelpText effectif — aide de l'app prioritaire,\n"
       "        // sinon message de validation — n'est notifié que sur\n"
       "        // changement réel (ancien canal : WPF n'expose pas\n"
       "        // IsDataValidForForm aux peers, le HelpText est le\n"
       "        // canal, audit v59 équipe A).\n"
       "        RefreshValidation();",
       "IsValid = valid;\n        MessageErreur = message;")],
     None,
     "SetValue(IsValidPropertyKey, valid) -> affectation IsValid ; "
     "RefreshValidation (v61, rendu + UIA) -> MessageErreur. Logique de "
     "décision inchangée (timeout v57 -> invalide, dans le corps verbatim).", 4),
    ("texte", "}\n\n"
              "// Simulateur du couple CompileCustomRegex/ValidateCustomRegex\n"
              "// de PasswordBoxCustom (DP -> propriétés, mêmes noms).\n"
              "public sealed class RegexMotDePasseSim\n{\n"
              "    public string? CustomRegex { get; set; }\n"
              "    public string Password { get; set; } = string.Empty;\n"
              "    private int LongueurMotDePasse => Password.Length;\n"
              "    private int _longueurPoseeBrute = -1;\n"
              "    private int LongueurMotDePasseValidation => _longueurPoseeBrute > LongueurMotDePasse ? _longueurPoseeBrute : LongueurMotDePasse;\n"
              "    private string ExtraireMotDePasseTransitoire() => Password;\n"
              "    public bool IsValid { get; private set; } = true;\n"
              "    public bool IsRegexValid { get; private set; } = true;\n"
              "    public string? RegexError { get; private set; }\n"
              "    public string MessageValidationInterne { get; private set; } = string.Empty;\n"
              "    private Regex? _customRegex;\n"
              "    private bool _customRegexInvalid;\n"
              "    private string? _customRegexError;\n"
              "    private static readonly Dictionary<string, (Regex? Regex, string? Erreur)> CacheRegexCustom = new(StringComparer.Ordinal);\n"
              "    private static readonly object VerrouCacheRegexCustom = new();\n\n"),
    ("extrait", "PasswordBoxCustom.cs",
     "internal const int LongueurMaxPatternRegex",
     "internal const int RegexCacheMax",
     None, None,
     "plafonds regex (v59, lot 2C : pattern 4096, texte 100000, cache 32), verbatim.", 4),
    ("methode", "PasswordBoxCustom.cs",
     "private static bool ProfondeurRegexExcessive(string pattern)",
     None, None,
     "garde anti-StackOverflow de compilation regex (audit équipe 1), verbatim.", 4),
    ("extrait", "PasswordBoxCustom.cs",
     "private static readonly RegexOptions OptionsNonBacktracking",
     "Enum.TryParse<RegexOptions>",
     None, None,
     "moteur NonBacktracking résolu par Enum.TryParse (décision D15, audit 2e ronde : net6 -> None + timeout), verbatim.", 4),
    ("methode", "PasswordBoxCustom.cs",
     "private static (Regex? Regex, string? Erreur) ObtenirRegexCustom(string pattern)",
     None, None,
     "cache de compilation borné (v59, lot 2C), verbatim : pattern trop "
     "long -> erreur explicite sans compilation, purge totale à 32 entrées.", 4),
    ("methode", "PasswordBoxCustom.cs", "private void CompileCustomRegex()",
     [("private void CompileCustomRegex()", "public void CompileCustomRegex()")],
     None,
     "verbatim sauf visibilité (Regex v57 ancré strict \\A...\\z, timeout "
     "100 ms, dans ObtenirRegexCustom v59 lot 2C).", 4),
    ("methode", "PasswordBoxCustom.cs", "private void ValidateCustomRegex()",
     [("private void ValidateCustomRegex()", "public void ValidateCustomRegex()"),
     ],
     None,
     "verbatim sauf visibilité : l'original pose IsValid/IsRegexValid/"
     "RegexError par leurs wrappers CLR, repris ici comme propriétés ; "
     "IsValid découplé du rendu (rapport Samuel v0.1.87) : aucun message interne posé.", 4),
    ("texte", "}\n\n"
              "// Même couple, extrait de PasswordRevealCustom (code dupliqué\n"
              "// dans la librairie : extrait séparément pour vérifier les deux).\n"
              "public sealed class RegexMotDePasseRevealSim\n{\n"
              "    public string? CustomRegex { get; set; }\n"
              "    public string? Password { get; set; }\n"
              "    private int LongueurMotDePasse => Password?.Length ?? 0;\n"
              "    private int _longueurPoseeBrute = -1;\n"
              "    private int LongueurMotDePasseValidation => _longueurPoseeBrute > LongueurMotDePasse ? _longueurPoseeBrute : LongueurMotDePasse;\n"
              "    private string ExtraireMotDePasseTransitoire() => Password ?? string.Empty;\n"
              "    public bool IsValid { get; private set; } = true;\n"
              "    public bool IsRegexValid { get; private set; } = true;\n"
              "    public string? RegexError { get; private set; }\n"
              "    public string MessageValidationInterne { get; private set; } = string.Empty;\n"
              "    private Regex? _customRegex;\n"
              "    private bool _customRegexInvalid;\n"
              "    private string? _customRegexError;\n"
              "    private static readonly Dictionary<string, (Regex? Regex, string? Erreur)> CacheRegexCustom = new(StringComparer.Ordinal);\n"
              "    private static readonly object VerrouCacheRegexCustom = new();\n\n"),
    ("extrait", "PasswordRevealCustom.cs",
     "internal const int LongueurMaxPatternRegex",
     "internal const int RegexCacheMax",
     None, None,
     "plafonds regex (v59, lot 2C : pattern 4096, texte 100000, cache 32), verbatim.", 4),
    ("methode", "PasswordRevealCustom.cs",
     "private static bool ProfondeurRegexExcessive(string pattern)",
     None, None,
     "garde anti-StackOverflow de compilation regex (audit équipe 1), verbatim.", 4),
    ("extrait", "PasswordRevealCustom.cs",
     "private static readonly RegexOptions OptionsNonBacktracking",
     "Enum.TryParse<RegexOptions>",
     None, None,
     "moteur NonBacktracking résolu par Enum.TryParse (décision D15, audit 2e ronde : net6 -> None + timeout), verbatim.", 4),
    ("methode", "PasswordRevealCustom.cs",
     "private static (Regex? Regex, string? Erreur) ObtenirRegexCustom(string pattern)",
     None, None,
     "cache de compilation borné (v59, lot 2C), verbatim : pattern trop "
     "long -> erreur explicite sans compilation, purge totale à 32 entrées.", 4),
    ("methode", "PasswordRevealCustom.cs", "private void CompileCustomRegex()",
     [("private void CompileCustomRegex()", "public void CompileCustomRegex()")],
     None,
     "verbatim sauf visibilité (Regex v57 ancré strict \\A...\\z, timeout "
     "100 ms, dans ObtenirRegexCustom v59 lot 2C).", 4),
    ("methode", "PasswordRevealCustom.cs", "private void ValidateCustomRegex()",
     [("private void ValidateCustomRegex()", "public void ValidateCustomRegex()"),
     ],
     None,
     "verbatim sauf visibilité : l'original décide sur "
     "LongueurMotDePasse et matérialise par "
     "ExtraireMotDePasseTransitoire (v59, lot 3), repris ici "
     "comme membres du simulateur ; IsValid découplé du rendu "
     "(rapport Samuel v0.1.87), aucun message interne posé.", 4),
    ("texte", "}\n"),
])


# ==================================================================
# Mot de passe sécurisé (v59, lot 3) — helpers SecureString purs,
# factorisés dans Common.cs (SecurePasswordHelper, partagé par
# les deux contrôles mot de passe).
# ==================================================================
travail("MotDePasseSecurise.Extrait.cs",
        ["System", "System.Runtime.InteropServices", "System.Security"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "// SecurePasswordHelper de Common.cs (v59, lot 3).\n"
              "public static class MotDePasseSecuriseExtrait\n{\n"),
    ("extrait", "Securite.cs",
     "internal const int LongueurMaxSecureString",
     "internal const int LongueurMaxSecureString",
     [("internal const int", "public const int")],
     None, "verbatim sauf visibilité (plafond SecureString 65536, SEC-20).", 4),
    ("methode", "Securite.cs",
     "internal static SecureString CreerSecureString(string? valeur)",
     [("internal static SecureString CreerSecureString", "public static SecureString CreerSecureString")],
     None, "verbatim sauf visibilité (null = vide).", 4),
    ("methode", "Securite.cs",
     "internal static bool SecureStringsEgaux(SecureString a, SecureString b)",
     [("internal static bool SecureStringsEgaux", "public static bool SecureStringsEgaux")],
     None, "verbatim sauf visibilité (comparaison BSTR, tampons effacés).", 4),
    ("methode", "Securite.cs",
     "internal static SecureString CopierSecureString(SecureString source)",
     [("internal static SecureString CopierSecureString", "public static SecureString CopierSecureString")],
     None, "verbatim sauf visibilité (copie défensive).", 4),
    ("methode", "Securite.cs",
     "internal static string ExtrairePrefixe(SecureString source, int maxCaracteres)",
     [("internal static string ExtrairePrefixe", "public static string ExtrairePrefixe")],
     None, "verbatim sauf visibilité (préfixe borné).", 4),
    ("texte", "}\n"),
])

travail("PasswordStrength.Extrait.cs",
        ["System", "System.Globalization", "System.Runtime.InteropServices", "System.Security"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"),
    ("methode", "PasswordRevealCustom.cs", "public enum PasswordStrength",
     None, None, "verbatim.", 0),
    ("texte", "\npublic static class ForceMotDePasseExtrait\n{\n"),
    ("extrait", "PasswordRevealCustom.cs",
     "private static readonly string[] MotsCourantsForce",
     "\"welcome\", \"admin\", \"bonjour\", \"soleil\", \"123456\", \"654321\",",
     [("\"654321\",", "\"654321\",\n    };")], None,
     "mots courants pénalisés (audit 2027-01-01 F09), verbatim.", 4),
    ("extrait", "PasswordRevealCustom.cs",
     "internal const int LongueurMaxBalayageForce",
     "internal const int LongueurMaxBalayageForce",
     [("internal const int", "public const int")],
     None, "verbatim sauf visibilité (plafond du balayage de force).", 4),
    ("methode", "PasswordRevealCustom.cs",
     "internal static PasswordStrength ComputeStrength(SecureString motDePasse)",
     [("internal static PasswordStrength ComputeStrength(SecureString motDePasse)",
       "public static PasswordStrength ComputeStrength(SecureString motDePasse)")],
     None,
     "verbatim sauf visibilité (audit 2027-01-01 F08/F09 : balayage "
     "SecureString sans clair matérialisé, classes Unicode, pénalité "
     "patron évident).", 4),
    ("expression", "PasswordRevealCustom.cs",
     "private static char NormaliserForce(char c)",
     None, None, "verbatim (normalisation leetspeak/minuscules).", 4),
    ("methode", "PasswordRevealCustom.cs",
     "private static bool PatronEvidentForce(char[] normalise, int total)",
     None, None, "verbatim (mot courant/dominant/séquence).", 4),
    ("methode", "PasswordRevealCustom.cs",
     "private static bool DominantForce(char[] normalise, int total)",
     None, None, "verbatim (dominant répété, plafond Fair CI 442).", 4),
    ("texte", "    // Wrapper de test seulement : les tests console passent une\n"
              "    // chaîne littérale ; la librairie ne matérialise jamais le clair.\n"
              "    public static PasswordStrength ComputeStrength(string? password)\n"
              "    {\n"
              "        if (password == null) return PasswordStrength.Weak;\n"
              "        using var securise = new SecureString();\n"
              "        foreach (char c in password) securise.AppendChar(c);\n"
              "        return ComputeStrength(securise);\n"
              "    }\n"),
    ("texte", "}\n"),
])

# ==================================================================
# 9. TagBoxCustom — TryAddTag / AddTagsFromText / RemoveTag
# ==================================================================
travail("TagBox.Extrait.cs", ["System", "System.Collections.Generic", "System.Text"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "// Simulateur TagBox : ObservableCollection<string> -> List<string>\n"
              "// (Contains/Add/Remove/Count ont la même sémantique pour des\n"
              "// chaînes : égalité ordinale par défaut dans les deux cas).\n"
              "// RebuildTags est un compteur : il prouve le regroupement\n"
              "// des rebuilds en lot (v58, W8 : un seul rebuild par collage).\n"
              "public sealed class TagBoxSim\n{\n"
              "    public List<string>? Tags { get; set; } = new();\n"
              "    public bool AllowDuplicates { get; set; }\n"
              "    public int MaxTags { get; set; }\n"
              "    public int NombreRebuilds { get; private set; }\n"
              "    public int NombreSyncsIncrementales { get; private set; }\n"
              "    private static readonly char[] SeparateursTags = { ',', ';', '\\t', '\\r', '\\n' };\n"
              "    private int _suspensionsRebuild;\n"
              "    private bool _rebuildEnAttente;\n"
              "    private readonly Dictionary<string, int> _miroirTags = new(StringComparer.Ordinal);\n"
              "    private int _miroirTotal;\n"
              "    // Simulateur sans abonnement INCC : toujours faux, ContientTag reconstruit le miroir (résultats identiques, CS0649 évité par l'initialisation explicite).\n    private bool _tagsAbonnee = false;\n"
              "    private void RebuildTags() { if (_suspensionsRebuild > 0) { _rebuildEnAttente = true; return; } NombreRebuilds++; }\n"
              "    // Fin de lot (SEC-18) : les lots du simulateur sont des\n"
              "    // ajouts en fin seulement (TryAddTag) — la sync\n"
              "    // incrémentale réelle s'applique, aucun rebuild.\n"
              "    private void TerminerLotPastilles() { NombreSyncsIncrementales++; }\n\n"),
    ("extrait", "TagBoxCustom.cs",
     "internal const int LongueurMaxTag",
     "internal const int PlafondTotalTags",
     None, None,
     "plafonds de sécurité (v59, lot 2C : tag 1024, lot 1000 ajouts / "
     "10000 morceaux, total 5000 ; lot 3B : refusés 100000), verbatim.", 4),
    ("methode", "TagBoxCustom.cs", "private void ReconstruireMiroir()",
     None, None, "verbatim (miroir de présence O(1), v59 lot 2C).", 4),
    ("methode", "TagBoxCustom.cs", "private void MiroirAjouter(object? item)",
     None, None, "verbatim.", 4),
    ("methode", "TagBoxCustom.cs", "private void MiroirRetirer(object? item)",
     None, None, "verbatim.", 4),
    ("methode", "TagBoxCustom.cs", "private bool ContientTag(string tag)",
     None, None, "verbatim (présence O(1) + filet de resynchronisation).", 4),
    ("methode", "TagBoxCustom.cs",
     "internal static string? NormaliserTag(string? texte)",
     [("internal static string? NormaliserTag", "public static string? NormaliserTag")],
     None, "verbatim sauf visibilité (rognage par indices + longueur max, "
     "v59 lots 2C/3B : aucun candidat géant matérialisé).", 4),
    ("expression", "TagBoxCustom.cs",
     "internal static int LimiteEffectiveTags(int maxTags)",
     [("internal static int LimiteEffectiveTags", "public static int LimiteEffectiveTags")],
     None, "verbatim sauf visibilité (MaxTags borné au plafond total).", 4),
    ("methode", "TagBoxCustom.cs",
     "internal static IEnumerable<(int Debut, int Longueur)> DecouperEnPlages(string texte, int maxMorceaux)",
     [("internal static IEnumerable<(int Debut, int Longueur)> DecouperEnPlages",
       "public static IEnumerable<(int Debut, int Longueur)> DecouperEnPlages")],
     None,
     "verbatim sauf visibilité (plages des morceaux sans matérialisation, "
     "v59 lot 3B : bornage avant allocation).", 4),
    ("methode", "TagBoxCustom.cs",
     "internal static IEnumerable<string> DecouperEnMorceaux(string texte, int maxMorceaux)",
     [("internal static IEnumerable<string> DecouperEnMorceaux",
       "public static IEnumerable<string> DecouperEnMorceaux")],
     None,
     "verbatim sauf visibilité (découpage paresseux borné, v59 lot 2C : "
     "même résultat que Split, sans le tableau complet ; réimplémenté "
     "sur DecouperEnPlages au lot 3B).", 4),
    ("methode", "TagBoxCustom.cs",
     "internal static string TextePastille(string? tag)",
     [("internal static string TextePastille", "public static string TextePastille")],
     None, "verbatim sauf visibilité (texte de pastille plafonné).", 4),
    ("methode", "TagBoxCustom.cs",
     "internal static bool ContientSeparateurCollage(string actuel, string colle, int debut, int longueurSelection)",
     [("internal static bool ContientSeparateurCollage",
       "public static bool ContientSeparateurCollage")],
     None,
     "verbatim sauf visibilité (séparateur du candidat de collage "
     "virtuel, v59 lot 3B).", 4),
    ("methode", "TagBoxCustom.cs",
     "internal static IEnumerable<(string? Texte, int LongueurRognee)> MorceauxCollage(",
     [("internal static IEnumerable<(string? Texte, int LongueurRognee)> MorceauxCollage",
       "public static IEnumerable<(string? Texte, int LongueurRognee)> MorceauxCollage")],
     None,
     "verbatim sauf visibilité (morceaux du collage bornés avant "
     "allocation, v59 lot 3B : candidat jamais matérialisé).", 4),
    ("methode", "TagBoxCustom.cs", "private bool TryAddTagCore(string? texte)",
     [("private bool TryAddTagCore(string? texte)", "public bool TryAddTag(string? texte)"),
      ("Tags.Add(tag);", "Tags.Add(tag); MiroirAjouter(tag); RebuildTags();")], None,
     "corps UI TryAddTagCore (TPL-10 : le TryAddTag public renvoie en "
     "synchrone sur le Dispatcher ; le simulateur n'a pas de Dispatcher, "
     "il extrait le corps UI) + MiroirAjouter(tag) et RebuildTags() après "
     "l'ajout : simule le CollectionChanged réel (Tags_CollectionChanged "
     "met le miroir à jour puis RebuildTags, suspendu pendant un lot v58). "
     "Le renvoi inter-thread est prouvé par le scénario harnais TPL-10.", 4),
    ("methode", "TagBoxCustom.cs", "private int AddTagsFromTextCore(string? texte)",
     [("private int AddTagsFromTextCore(string? texte)", "public int AddTagsFromText(string? texte)"),
      ("TryAddTagCore(", "TryAddTag(")], None,
     "corps UI AddTagsFromTextCore (TPL-10, même principe que TryAddTag) : "
     "séparateurs , ; tabulation et retours, rebuild regroupé en lot ; "
     "v59 lot 2C : plafonds par lot ; lot 3B : plages bornées avant "
     "allocation via DecouperEnPlages.", 4),
    ("methode", "TagBoxCustom.cs", "private bool RemoveTagCore(string tag)",
     [("private bool RemoveTagCore(string tag)", "public bool RemoveTag(string tag)"),
      ("return Tags.Remove(tag);",
       "bool retire = Tags.Remove(tag); if (retire) MiroirRetirer(tag); return retire;")],
     None,
     "corps UI RemoveTagCore (TPL-10, même principe que TryAddTag) + "
     "MiroirRetirer(tag) quand le retrait réussit : simule "
     "le CollectionChanged réel (v59, lot 2C).", 4),
    ("methode", "TagBoxCustom.cs",
     "internal static double AssainirEspacement(double valeur)",
     [("internal static double AssainirEspacement", "public static double AssainirEspacement")],
     None, "verbatim sauf visibilité (NaN/infini/négatif -> 0, v58).", 4),
    ("methode", "TagBoxCustom.cs",
     "internal static double CalculerLargeurSaisie(double largeurPanneau, double ligneOccupee)",
     [("internal static double CalculerLargeurSaisie", "public static double CalculerLargeurSaisie")],
     None, "verbatim sauf visibilité (largeur cible stable : reste - 1 px "
     "de jeu, v58 anti-oscillation).", 4),
    ("extrait", "TagBoxCustom.cs",
     "internal const int LongueurMaxWatermark",
     "internal const int LongueurMaxWatermark",
     [("internal const int", "public const int")], None,
     "plafond du texte d'aide (v59, lot 3B : 256 caractères), verbatim sauf visibilité.", 4),
    ("expression", "TagBoxCustom.cs",
     "internal static string? PlafonnerWatermark(string? texte)",
     [("internal static string? PlafonnerWatermark", "public static string? PlafonnerWatermark")],
     None, "verbatim sauf visibilité (watermark plafonné, v59 lot 3B).", 4),
    ("texte", "}\n"),
])

# ==================================================================
# 9b. IconTintHelper — logique pure de teinte (v59, lot 2C)
# ==================================================================
travail("IconTint.Extrait.cs", ["System"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "// Logique pure d'IconTintHelper (teinte d'icônes partagée,\n"
              "// v59 lot 2C ; une passe décision 20) : garde de\n"
              "// dimensions, boucle de teinte Bgra32 à stride\n"
              "// (backbuffer) et scan monochrome à stride, plus les\n"
              "// enveloppes byte[] serrées historiques. Le reste du\n"
              "// helper (conversion WPF, backbuffer, cache) n'est pas\n"
              "// extractible sans WPF : il est prouvé par les\n"
              "// scénarios SEC du StressTest sous Windows.\n"
              "public static class TeinteIconesExtrait\n{\n"),
    ("extrait", "HelpersInternes.cs",
     "internal const long PixelsMax",
     "internal const long PixelsMax",
     [("internal const long", "public const long")], None,
     "plafond de pixels teintés (v59, lot 2C : 4 Mpx), verbatim sauf visibilité.", 4),
    ("methode", "HelpersInternes.cs",
     "internal static bool DimensionsAcceptables(int largeur, int hauteur)",
     [("internal static bool DimensionsAcceptables", "public static bool DimensionsAcceptables")],
     None, "verbatim sauf visibilité (garde anti-bombe de décompression).", 4),
    ("methode", "HelpersInternes.cs",
     "internal static void TeinterLignes(Span<byte> tampon, int stride, int largeur, int hauteur, byte bleu, byte vert, byte rouge)",
     [("internal static void TeinterLignes", "public static void TeinterLignes")],
     None, "verbatim sauf visibilité (teinte en place à stride, décision 20 : remplit le backbuffer sans copie intermédiaire).", 4),
    ("expression", "HelpersInternes.cs",
     "internal static void TeinterPixels(byte[] pixels, byte bleu, byte vert, byte rouge)",
     [("internal static void TeinterPixels", "public static void TeinterPixels")],
     None, "verbatim sauf visibilité (enveloppe serrée de TeinterLignes, même boucle que les anciens sites).", 4),
    ("methode", "HelpersInternes.cs",
     "internal static bool EstMonochromeLignes(ReadOnlySpan<byte> tampon, int stride, int largeur, int hauteur)",
     [("internal static bool EstMonochromeLignes", "public static bool EstMonochromeLignes")],
     None, "verbatim sauf visibilité (scan monochrome à stride, décision 20).", 4),
    ("expression", "HelpersInternes.cs",
     "internal static bool EstMonochromePixels(byte[] pixels)",
     [("internal static bool EstMonochromePixels", "public static bool EstMonochromePixels")],
     None, "verbatim sauf visibilité (enveloppe serrée de EstMonochromeLignes, même verdict que l'ancien scan Button).", 4),
    ("texte", "}\n"),
])

# ==================================================================
# 10. RichTextBoxCustom — compteurs de mots + normalisation (v59 :
# le Segmenter et le scanner inline ont déménagé dans le parseur
# public MarkdownParser.cs, extrait en 10c ; il ne reste ici que
# les helpers restés dans RichTextBoxCustom)
# ==================================================================
travail("Markdown.Extrait.cs", ["System"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class MarkdownExtrait\n{\n"),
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
    ("texte", "}\n"),
])

# ==================================================================
# 10c. Markdown public (v59, Lot 1B) — modèle + parseur
# ATTENTION intégration v0.2.11 : régénérer ce bloc expose la
# dérive v60 préexistante (titres 1-6, listes imbriquées, tableaux,
# ***, échappements) contre l'oracle console historique ; extraction
# committée gardée telle quelle, dette nommée au Log v0.2.11.
# MarkdownParser.cs est déjà pur (aucun type WPF) : copie verbatim
# des types, classe renommée MarkdownPublicExtrait, options
# réduites aux 4 limites (les options visuelles WPF restent dans
# la librairie).
# ==================================================================
travail("MarkdownPublic.Extrait.cs", ["System", "System.Collections.Generic", "System.Text"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "// Options réduites aux limites (miroir de MarkdownOptions,\n"
              "// librairie : les réglages visuels WPF n'existent pas ici).\n"
              "public sealed class MarkdownOptions\n{\n"
              "    public int MaxInputLength { get; set; } = 1_000_000;\n"
              "    public int MaxBlocks { get; set; } = 10_000;\n"
              "    public int MaxInlineDepth { get; set; } = 16;\n"
              "    public int MaxInlines { get; set; } = 100_000;\n"
              "}\n\n"),
    ("extrait_equilibre", "MarkdownParser.cs", "public sealed class MarkdownDocument",
     None, None, "verbatim (modèle public, v59).", 0),
    ("extrait_equilibre", "MarkdownParser.cs", "public abstract class MarkdownBlock",
     None, None, "verbatim.", 0),
    ("extrait_equilibre", "MarkdownParser.cs", "public sealed class ParagraphBlock",
     None, None, "verbatim.", 0),
    ("extrait_equilibre", "MarkdownParser.cs", "public sealed class HeadingBlock",
     None, None, "verbatim.", 0),
    ("extrait_equilibre", "MarkdownParser.cs", "public sealed class QuoteBlock",
     None, None, "verbatim.", 0),
    ("extrait_equilibre", "MarkdownParser.cs", "public sealed class RuleBlock",
     None, None, "verbatim.", 0),
    ("extrait_equilibre", "MarkdownParser.cs", "public sealed class CodeBlock",
     None, None, "verbatim.", 0),
    ("extrait_equilibre", "MarkdownParser.cs", "public sealed class ListBlock",
     None, None, "verbatim.", 0),
    ("extrait_equilibre", "MarkdownParser.cs", "public abstract class MarkdownInline",
     None, None, "verbatim.", 0),
    ("extrait_equilibre", "MarkdownParser.cs", "public sealed class TextInline",
     None, None, "verbatim.", 0),
    ("extrait_equilibre", "MarkdownParser.cs", "public sealed class CodeInline",
     None, None, "verbatim.", 0),
    ("extrait_equilibre", "MarkdownParser.cs", "public sealed class BoldInline",
     None, None, "verbatim.", 0),
    ("extrait_equilibre", "MarkdownParser.cs", "public sealed class ItalicInline",
     None, None, "verbatim.", 0),
    ("extrait_equilibre", "MarkdownParser.cs", "public sealed class LinkInline",
     None, None, "verbatim.", 0),
    ("extrait_equilibre", "MarkdownParser.cs", "internal sealed class ElementListe",
     None, None, "verbatim (élément de liste interne, modèle v60).", 0),
    ("extrait_equilibre", "MarkdownParser.cs", "internal enum AlignementColonne",
     None, None, "verbatim (alignement de colonne interne).", 0),
    ("extrait_equilibre", "MarkdownParser.cs", "internal sealed class TableBlock",
     None, None, "verbatim (tableau interne, v60 étape 5).", 0),
    ("extrait_equilibre", "MarkdownParser.cs", "internal sealed class StrikeInline",
     None, None, "verbatim (barré interne, v60).", 0),
    ("extrait_equilibre", "MarkdownParser.cs", "public static class MarkdownParser",
     [("public static class MarkdownParser", "public static class MarkdownPublicExtrait")],
     None,
     "verbatim sauf nom de classe (réplique Segmenter/AjouterInline, "
     "C24/C25/C3/C13 ; limites v59 : taille, blocs, profondeur, inlines, "
     "contrôles bruts refusés dans les URL).", 0),
])

# ==================================================================
# 10b. RichTextBoxCustom — compteurs incrémentaux (v58, lot B2)
# ==================================================================
travail("Compteurs.Extrait.cs", ["System", "System.Text"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class CompteursExtrait\n{\n"),
    ("methode", "RichTextBoxCustom.cs",
     "private static int CompterMotsIncremental(",
     [("private static int CompterMotsIncremental", "public static int CompterMotsIncremental"),
      ("CompterMots(", "MarkdownExtrait.CompterMots(")],
     None,
     "verbatim sauf visibilité ; CompterMots (fenêtres) -> MarkdownExtrait.CompterMots "
     "(même fonction verbatim, extraite dans Markdown.Extrait.cs). Compte par delta de "
     "fenêtre autour de l'édition, -1 = repli comptage complet (v58, lag à la frappe).", 4),
    ("methode", "RichTextBoxCustom.cs",
     "private static (int Mots, int Caracteres) CompteursEditionBloc(",
     [("private static (int Mots, int Caracteres) CompteursEditionBloc",
       "public static (int Mots, int Caracteres) CompteursEditionBloc"),
      ("CompterMots(", "MarkdownExtrait.CompterMots(")],
     None,
     "verbatim sauf visibilité ; CompterMots -> MarkdownExtrait.CompterMots. "
     "Compteurs d'édition de bloc par delta (base capturée au début d'édition, v58).", 4),
    ("methode", "RichTextBoxCustom.cs",
     "private static string TexteAvecEditionBloc(",
     [("private static string TexteAvecEditionBloc", "public static string TexteAvecEditionBloc")],
     None,
     "verbatim sauf visibilité. Référence brute-force (splice complet) : la "
     "librairie ne l'appelle plus par frappe depuis v58, les tests la gardent "
     "comme oracle du delta CompteursEditionBloc.", 4),
    ("methode", "RichTextBoxCustom.cs",
     "private static string NormaliserRetoursEdition(string texteEdite, string reference)",
     [("private static string NormaliserRetoursEdition", "public static string NormaliserRetoursEdition")],
     None,
     "verbatim sauf visibilité. Retours du champ d'édition (CRLF) ramenés au "
     "style de la source (v58 : un bloc confirmé sans changement ne paraît plus modifié).", 4),
    ("texte", "}\n"),
])

# ==================================================================
# 10d. RichTextBoxCustom — politique de collage pure (v59, Lot 2E)
# PastePolicy/PasteInput/PasteDecision/PasteAction sont imbriqués
# dans RichTextBoxCustom mais sans aucun type WPF (formats et
# tailles en primitives) : extraction verbatim sauf visibilité.
# ==================================================================
travail("PastePolicy.Extrait.cs", ["System", "System.Collections.Generic", "System.IO", "System.Text", "System.Xml"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"),
    ("extrait_equilibre", "Securite.cs", "public enum PasteRefusedReason",
     [],
     None, "verbatim (raison publique du refus, événement PasteRefused v59).", 0),
    ("extrait_equilibre", "RichTextBoxCustom.cs", "internal enum PasteAction",
     [("internal enum PasteAction", "public enum PasteAction")],
     None, "verbatim sauf visibilité (actions de collage, v59 Lot 2E).", 0),
    ("extrait_equilibre", "RichTextBoxCustom.cs", "internal readonly struct PasteInput",
     [("internal readonly struct PasteInput", "public readonly struct PasteInput")],
     None, "verbatim sauf visibilité (entrée pure : formats présents + tailles estimées).", 0),
    ("extrait_equilibre", "RichTextBoxCustom.cs", "internal readonly struct PasteDecision",
     [("internal readonly struct PasteDecision", "public readonly struct PasteDecision")],
     None, "verbatim sauf visibilité (décision pure : formats retenus + raisons de refus).", 0),
    ("extrait_equilibre", "RichTextBoxCustom.cs", "internal static class PastePolicy",
     [("internal static class PastePolicy", "public static class PastePolicy"),
      ("internal const", "public const"),
      ("internal static PasteDecision Decide", "public static PasteDecision Decide"),
      ("internal static string PreferredFormat", "public static string PreferredFormat"),
      ("internal static PasteRefusedReason RaisonRefus", "public static PasteRefusedReason RaisonRefus"),
      ("internal static long EstimerTexteRtfBorneInferieure", "public static long EstimerTexteRtfBorneInferieure"),
      ("internal static long EstimerTexteXamlBorneInferieure", "public static long EstimerTexteXamlBorneInferieure"),
      ("internal static (long Borne, long Plafond) EstimerTexteRtfBornes", "public static (long Borne, long Plafond) EstimerTexteRtfBornes"),
      ("internal static long EstimerTexteRtfReel", "public static long EstimerTexteRtfReel"),
      ("internal enum ArbitrageRtf", "public enum ArbitrageRtf"),
      ("internal static ArbitrageRtf ArbitrerMesureRtf", "public static ArbitrageRtf ArbitrerMesureRtf"),
      ("internal static (long Borne, long Plafond) EstimerTexteXamlBornes", "public static (long Borne, long Plafond) EstimerTexteXamlBornes"),
      ("internal static int PlafondTexteBorne", "public static int PlafondTexteBorne")],
     None,
     "verbatim sauf visibilité (XAML refusé par défaut, plafonds "
     "texte/RTF/image/XAML, repli RTF géant -> texte brut).", 0),
])

# ==================================================================
# 10e. RichTextBoxCustom — fusion pure de la carte des bords du
# splice (SEC-40 A2/B, 2026-12-06 : l'insertion un-par-un était
# quadratique sur les collages à paragraphes nombreux).
# ==================================================================
travail("CarteBords.Extrait.cs", ["System", "System.Collections.Generic"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class CarteBordsExtrait\n{\n"),
    ("methode", "RichTextBoxCustom.cs",
     "internal static int FusionnerBordsCarte(",
     [("internal static int FusionnerBordsCarte", "public static int FusionnerBordsCarte")],
     None,
     "verbatim sauf visibilité (fusion linéaire des bords du splice, SEC-40 A2/B).", 4),
    ("texte", "}\n"),
])

# ==================================================================
# 11. Common.cs — LanguageResolver + SilentUpdate
# ==================================================================
travail("Langue.Extrait.cs", ["System"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class LangueExtrait\n{\n"),
    ("extrait", "Langues.cs",
     "internal const string FallbackTag",
     "internal const string FallbackTag",
     [("internal const string FallbackTag", "public const string FallbackTag")],
     None, "verbatim sauf visibilité.", 4),
    ("methode", "Langues.cs",
     "internal static string EffectiveTag(string? uiLanguage, string? inheritedTag)",
     [("internal static string EffectiveTag", "public static string EffectiveTag")],
     None, "verbatim sauf visibilité.", 4),
    ("methode", "Langues.cs", "internal static string PrimarySubtag(string? tag)",
     [("internal static string PrimarySubtag", "public static string PrimarySubtag")],
     None, "verbatim sauf visibilité.", 4),
    ("methode", "Langues.cs", "internal static string TableKey(string? tag)",
     [("internal static string TableKey", "public static string TableKey")],
     None, "verbatim sauf visibilité.", 4),
    ("expression", "Langues.cs",
     "internal static string ResolveTableKey(string? uiLanguage, string? inheritedTag)",
     [("internal static string ResolveTableKey", "public static string ResolveTableKey")],
     None, "verbatim sauf visibilité (membre à corps d'expression).", 4),
    ("methode", "Langues.cs",
     "internal static string SpellCheckTag(string? uiLanguage, string? inheritedTag)",
     [("internal static string SpellCheckTag", "public static string SpellCheckTag")],
     None,
     "verbatim sauf visibilité (hors des 4 : EffectiveTag — UiLanguage "
     "posée gagne, v57 C12).", 4),
    ("methode", "Langues.cs",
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

# ==================================================================
# 12. Common.cs — StringTable + BornesSecurite (v59, Lot 2A)
# ==================================================================
travail("Lot2A.Extrait.cs", ["System", "System.Collections.Concurrent", "System.Collections.Generic", "System.Globalization"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class StringTableExtrait\n{\n"),
    ("extrait", "Langues.cs",
     "private static readonly Dictionary<string, string> Fr = new()",
     "};",
     [("private static readonly", "public static readonly")],
     None, "verbatim sauf visibilité (table FR fusionnée v59).", 4),
    ("extrait", "Langues.cs",
     "private static readonly Dictionary<string, string> En = new()",
     "};",
     [("private static readonly", "public static readonly")],
     None, "verbatim sauf visibilité (table EN fusionnée v59).", 4),
    ("extrait", "Langues.cs",
     "private static readonly Dictionary<string, string> De = new()",
     "};",
     [("private static readonly", "public static readonly")],
     None, "verbatim sauf visibilité (table DE fusionnée v59).", 4),
    ("extrait", "Langues.cs",
     "private static readonly Dictionary<string, string> Es = new()",
     "};",
     [("private static readonly", "public static readonly")],
     None, "verbatim sauf visibilité (table ES fusionnée v59).", 4),
    ("methode", "Langues.cs",
     "internal static IReadOnlyDictionary<string, string> Table(string tableKey)",
     [("internal static IReadOnlyDictionary", "public static IReadOnlyDictionary")],
     None, "verbatim sauf visibilité.", 4),
    ("methode", "Langues.cs",
     "internal static string Resolve(string tableKey, string cle, string repliAnglais)",
     [("internal static string Resolve", "public static string Resolve")],
     None, "verbatim sauf visibilité (clé absente -> repli du site d'appel).", 4),
    ("methode", "Langues.cs",
     "internal static string Get(string cle, string repliAnglais, string? uiLanguage, string? inheritedTag)",
     [("internal static string Get", "public static string Get"),
      ("LanguageResolver.ResolveTableKey", "LangueExtrait.ResolveTableKey")],
     None,
     "verbatim sauf visibilité ; LanguageResolver -> LangueExtrait "
     "(même extraction, Langue.Extrait.cs).", 4),
    ("texte", "}\n\n"
              "public static class BornesExtrait\n{\n"),
    ("extrait", "Securite.cs",
     "internal const int MaxPastillesAffichees",
     "internal const int MaxPastillesAffichees",
     [("internal const int", "public const int")],
     None, "verbatim sauf visibilité.", 4),
    ("extrait", "Securite.cs",
     "internal const int MaxToastsParPile",
     "internal const int MaxToastsParPile",
     [("internal const int", "public const int")],
     None, "verbatim sauf visibilité.", 4),
    ("extrait", "Securite.cs",
     "internal const int MaxLongueurChemin",
     "internal const int MaxLongueurChemin",
     [("internal const int", "public const int")],
     None, "verbatim sauf visibilité.", 4),
    ("extrait", "Securite.cs",
     "internal const int MaxSegmentsChemin",
     "internal const int MaxSegmentsChemin",
     [("internal const int", "public const int")],
     None, "verbatim sauf visibilité.", 4),
    ("extrait", "Securite.cs",
     "internal const int MaxLongueurFormat",
     "internal const int MaxLongueurFormat",
     [("internal const int", "public const int")],
     None, "verbatim sauf visibilité.", 4),
    ("extrait", "Securite.cs",
     "internal const int SeuilPurgeCacheChemin",
     "internal const int SeuilPurgeCacheChemin",
     [("internal const int", "public const int")],
     None, "verbatim sauf visibilité.", 4),
    ("methode", "Securite.cs",
     "internal static double TaillePastille(double valeur)",
     [("internal static double TaillePastille", "public static double TaillePastille")],
     None, "verbatim sauf visibilité.", 4),
    ("methode", "Securite.cs",
     "internal static double EspacementPastille(double valeur)",
     [("internal static double EspacementPastille", "public static double EspacementPastille")],
     None, "verbatim sauf visibilité.", 4),
    ("methode", "Securite.cs",
     "internal static bool CheminValide(string? chemin)",
     [("internal static bool CheminValide", "public static bool CheminValide")],
     None, "verbatim sauf visibilité.", 4),
    ("methode", "Securite.cs",
     "internal static string NormaliserChiffresNatifs(string? texte, CultureInfo culture)",
     [("internal static string NormaliserChiffresNatifs", "public static string NormaliserChiffresNatifs")],
     None, "verbatim sauf visibilité (chiffres natifs équipe 3, 2026-12-06).", 4),
    ("methode", "Securite.cs",
     "internal static string? FormatBorne(string? format, string defaut)",
     [("internal static string? FormatBorne", "public static string? FormatBorne")],
     None, "verbatim sauf visibilité.", 4),
    ("extrait", "Securite.cs",
     "internal const int MaxPrecisionFormat",
     "internal const int MaxPrecisionFormat",
     [("internal const int", "public const int")],
     None, "verbatim sauf visibilité (plafond précision format, audit 2027-01-01 F01).", 4),
    ("extrait", "Securite.cs",
     "internal const int MaxAlignementFormat",
     "internal const int MaxAlignementFormat",
     [("internal const int", "public const int")],
     None, "verbatim sauf visibilité (plafond alignement format, F01).", 4),
    ("extrait", "Securite.cs",
     "internal const int MaxLongueurFormatComposite",
     "internal const int MaxLongueurFormatComposite",
     [("internal const int", "public const int")],
     None, "verbatim sauf visibilité (longueur format composite, F01).", 4),
    ("extrait", "Securite.cs",
     "internal const int MaxLongueurSortieFormat",
     "internal const int MaxLongueurSortieFormat",
     [("internal const int", "public const int")],
     None, "verbatim sauf visibilité (plafond sortie formatée, F01).", 4),
    ("methode", "Securite.cs",
     "internal static bool FormatNumeriqueSur(string? format)",
     [("internal static bool FormatNumeriqueSur", "public static bool FormatNumeriqueSur")],
     None, "verbatim sauf visibilité (format numérique amplificateur refusé, F01).", 4),
    ("methode", "Securite.cs",
     "private static int PrecisionFormatStandard(string format)",
     None,
     None, "verbatim (précision d'un format standard, F01).", 4),
    ("methode", "Securite.cs",
     "internal static bool FormatCompositeSur(string? format)",
     [("internal static bool FormatCompositeSur", "public static bool FormatCompositeSur")],
     None, "verbatim sauf visibilité (format composite amplificateur refusé, F01).", 4),
    ("expression", "Securite.cs",
     "internal static string TronquerSortieFormat(string texte)",
     [("internal static string TronquerSortieFormat", "public static string TronquerSortieFormat")],
     None, "verbatim sauf visibilité (sortie formatée tronquée, F01).", 4),
    ("methode", "Securite.cs",
     "internal static bool EstCheminReseau(string? chemin)",
     [("internal static bool EstCheminReseau", "public static bool EstCheminReseau")],
     None, "verbatim sauf visibilité.", 4),
    ("methode", "Securite.cs",
     "internal static int NombreAExpulser(int compte, int plafond)",
     [("internal static int NombreAExpulser", "public static int NombreAExpulser")],
     None, "verbatim sauf visibilité.", 4),
    ("methode", "Securite.cs",
     "internal static double MargeFinie(double valeur)",
     [("internal static double MargeFinie", "public static double MargeFinie")],
     None, "verbatim sauf visibilité.", 4),
    ("extrait", "Securite.cs",
     "internal const double TailleLayoutMax",
     "internal const double TailleLayoutMax",
     [("internal const double", "public const double")],
     None, "verbatim sauf visibilité (plafond des tailles de layout, re-vérification 2026-12-06).", 4),
    ("methode", "Securite.cs",
     "internal static double TailleLayout(double valeur, double defaut)",
     [("internal static double TailleLayout", "public static double TailleLayout")],
     None, "verbatim sauf visibilité (re-vérification 2026-12-06).", 4),
    ("methode", "Securite.cs",
     "internal static double LargeurDesireeFixe(",
     [("internal static double LargeurDesireeFixe", "public static double LargeurDesireeFixe")],
     None, "verbatim sauf visibilité (largeur fixe factorisée plafonnée, audit 2027-01-01 F07).", 4),
    ("extrait", "Securite.cs",
     "internal const int MaxCaracteresCollage",
     "internal const int MaxCaracteresCollage",
     [("internal const int", "public const int")],
     None, "verbatim sauf visibilité (plafond de collage plain, re-vérification 2026-12-06).", 4),
    ("methode", "Securite.cs",
     "internal static bool EgalSurDetecte(object? a, object? b, out bool leve)",
     [("internal static bool EgalSurDetecte", "public static bool EgalSurDetecte")],
     None, "verbatim sauf visibilité (égalité gardée détectée, UIA-11).", 4),
    ("texte", "    public static long DiagEgalSurAppels;\n"
              "    public static long DiagEgalSurLeves;\n"),
    ("expression", "Securite.cs",
     "internal static bool EgalSur(object? a, object? b)",
     [("internal static bool EgalSur", "public static bool EgalSur")],
     None, "verbatim sauf visibilité.", 4),
    ("methode", "Securite.cs",
     "internal static void PurgerSiPlein<TKey, TValue>(",
     [("internal static void PurgerSiPlein", "public static void PurgerSiPlein")],
     None, "verbatim sauf visibilité.", 4),
    ("methode", "Securite.cs",
     "internal static bool EgauxCulture(string? a, string? b, CultureInfo culture)",
     [("internal static bool EgauxCulture", "public static bool EgauxCulture")],
     None, "verbatim sauf visibilité (parité TextSearch, équipe 3).", 4),
    ("methode", "Securite.cs",
     "internal static bool ContientCulture(string texte, string filtre, CultureInfo culture)",
     [("internal static bool ContientCulture", "public static bool ContientCulture")],
     None, "verbatim sauf visibilité (parité TextSearch, équipe 3).", 4),
    ("methode", "Securite.cs",
     "internal static bool CommenceParCulture(string texte, string prefixe, CultureInfo culture)",
     [("internal static bool CommenceParCulture", "public static bool CommenceParCulture")],
     None, "verbatim sauf visibilité (parité TextSearch, équipe 3).", 4),
    ("methode", "Securite.cs",
     "internal static long DimensionsDibPx(byte[] octets)",
     [("internal static long DimensionsDibPx", "public static long DimensionsDibPx")],
     None, "verbatim sauf visibilité (sonde DIB sans OverflowException, équipe 3).", 4),
    ("expression", "Securite.cs",
     "internal static double EcartDip(double ecartPx, double echelle)",
     [("internal static double EcartDip", "public static double EcartDip")],
     None, "verbatim sauf visibilité (écart popup DIP, équipe 3).", 4),
    ("expression", "Securite.cs",
     "internal static double AttenduPopupPx(double positionPx, double ecartDip, double echelle)",
     [("internal static double AttenduPopupPx", "public static double AttenduPopupPx")],
     None, "verbatim sauf visibilité (attendu popup DPI, équipe 3).", 4),
    ("expression", "Securite.cs",
     "internal static bool ConvergencePopup(double erreurX, double erreurY)",
     [("internal static bool ConvergencePopup", "public static bool ConvergencePopup")],
     None, "verbatim sauf visibilité (convergence popup DPI-01).", 4),
    ("methode", "Securite.cs",
     "internal static double CorrectionPopupDip(double erreurPx, double echelle)",
     [("internal static double CorrectionPopupDip", "public static double CorrectionPopupDip")],
     None, "verbatim sauf visibilité (correction popup bornée DPI-01).", 4),
    ("methode", "HelpersInternes.cs",
     "private static int TrouverMarqueurAcces(string texte)",
     [("private static int TrouverMarqueurAcces", "public static int TrouverMarqueurAcces")],
     None, "verbatim sauf visibilité (marqueur d'accès canonique, AK-01).", 4),
    ("methode", "HelpersInternes.cs",
     "internal static string RetirerMarqueursAcces(string texte)",
     [("internal static string RetirerMarqueursAcces", "public static string RetirerMarqueursAcces")],
     None, "verbatim sauf visibilité (retrait canonique premier marqueur, AK-01).", 4),
    ("methode", "HelpersInternes.cs",
     "internal static string? CleMnemoniqueAcces(string? texte)",
     [("internal static string? CleMnemoniqueAcces", "public static string? CleMnemoniqueAcces")],
     None, "verbatim sauf visibilité (touche mnemonique canonique, AK-01).", 4),
    ("texte", "}\n"),
])

# ==================================================================
# 12b. FilePickerCustom — valeurs du dialogue bornées (v59, Lot 3C)
# FilePickerDialogue est une classe interne top-level sans aucun
# type WPF (chaînes seulement, extractions manuelles \ et /) :
# extraction verbatim sauf visibilité ; BornesSecurite ->
# BornesExtrait (même extraction, Lot2A.Extrait.cs).
# ==================================================================
travail("FilePicker.Extrait.cs", ["System"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"),
    ("extrait_equilibre", "FilePickerCustom.cs", "internal static class FilePickerDialogue",
     [("internal static", "public static"),
      ("internal const", "public const"),
      ("BornesSecurite.EstCheminReseau", "BornesExtrait.EstCheminReseau")],
     None,
     "verbatim sauf visibilité (filtre/titre/extension/nom/dossiers "
     "bornés avant pose sur le dialogue, v59 Lot 3C).", 0),
])

travail("SilentUpdate.Extrait.cs", ["System", "System.Diagnostics", "System.Threading"], [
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
travail("DatesHeures.Extrait.cs", ["System", "System.Globalization"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class DateExtrait\n{\n"),
    ("methode", "DatePickerCustom.cs",
     "private bool TryParseDate(string text, out DateTime date)",
     [("private bool TryParseDate(string text, out DateTime date)",
       "public static bool TryParseDate(string text, string? dateFormat, "
       "CultureInfo cultureActuelle, out DateTime date)"),
      ("string format = string.IsNullOrEmpty(DateFormat) ? \"dd/MM/yyyy\" : DateFormat;",
       "string format = string.IsNullOrEmpty(dateFormat) ? \"dd/MM/yyyy\" : dateFormat;"),
      ("FormatAnalyse()", "cultureActuelle"),
      ("BornesSecurite.NormaliserChiffresNatifs(text, CultureAnalyse())",
       "BornesExtrait.NormaliserChiffresNatifs(text, cultureActuelle)")],
     None,
     "DP DateFormat et culture d'analyse (FormatAnalyse, audit équipe 1 : Language héritée, grégorien forcé) -> paramètres ; le try/catch "
     "FormatException v57 (C4, format invalide -> analyse libre) est dans "
     "le corps verbatim.", 4),
    ("corps", "DatePickerCustom.cs", "private void SyncText()",
     "    public static string FormaterDate(DateTime? selectedDate, string? dateFormat)",
     [("if (_dateTextBox == null) return;\n", ""),
      # Garde anti-commit fantôme (round 4) : état UI, hors fonction pure.
      ("_synchronisationTexte = true;\n", ""),
      ("        try\n        {\n", ""),
      ("        }\n        finally\n        {\n            _synchronisationTexte = false;\n        }\n", ""),
      ("_dernierTexteSynchronise = _dateTextBox.Text;\n", ""),
      ("_texteModifie = false;\n", ""),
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
      ("        if (!_texteModifie || _dateTextBox.Text == _dernierTexteSynchronise)\n        {\n            SyncText();\n            return;\n        }\n", ""),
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
     [("private static bool EstDansJournee", "public static bool EstDansJournee"),
      ("UnJour", "TimeSpan.FromHours(24)")],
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
      ("FormatAnalyse()", "cultureActuelle"),
      ("BornesSecurite.NormaliserChiffresNatifs(text, CultureAnalyse())",
       "BornesExtrait.NormaliserChiffresNatifs(text, cultureActuelle)")],
     None,
     "DP TimeFormat et culture d'analyse (FormatAnalyse, audit équipe 1) -> paramètres ; la chaîne v57 "
     "(formats exacts protégés, heure française, TimeSpan.TryParse rejeté "
     "hors journée sans secours libre, analyse libre) est dans le corps "
     "verbatim, helpers extraits ci-dessus.", 4),
    ("corps", "TimePickerCustom.cs", "private void SyncText()",
     "    public static string FormaterHeure(TimeSpan? selectedTime, string? timeFormat)",
     [("if (_timeTextBox == null) return;\n", ""),
      ("_synchronisationTexte = true;\n", ""),
      ("        try\n        {\n", ""),
      ("        }\n        finally\n        {\n            _synchronisationTexte = false;\n        }\n", ""),
      ("_dernierTexteSynchronise = _timeTextBox.Text;\n", ""),
      ("_texteModifie = false;\n", ""),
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
      ("        if (!_texteModifie || _timeTextBox.Text == _dernierTexteSynchronise)\n        {\n            SyncText();\n            return;\n        }\n", ""),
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
      ("(long)delta * HourStep", "(long)delta"),
      ("SetCurrentValue(SelectedTimeProperty, new TimeSpan(0, (int)hours, current.Minutes, current.Seconds, current.Milliseconds));",
       "return new TimeSpan(0, (int)hours, current.Minutes, current.Seconds, current.Milliseconds);")],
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
      ("(long)delta * SecondStep", "(long)delta"),
      ("SetCurrentValue(SelectedTimeProperty, new TimeSpan(0, (int)(totalSeconds / 3600), (int)((totalSeconds / 60) % 60), (int)(totalSeconds % 60), current.Milliseconds));",
       "return new TimeSpan(0, (int)(totalSeconds / 3600), (int)((totalSeconds / 60) % 60), (int)(totalSeconds % 60), current.Milliseconds);")],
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
travail("ComboBox.Extrait.cs",
        ["System", "System.Collections.Generic", "System.Collections.Specialized", "System.Reflection"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "// Simulateur de la machine à états de sélection de ComboBoxCustom :\n"
              "// les trois DP SelectedItem/SelectedIndex/SelectedValue deviennent\n"
              "// des propriétés posées par SyncSelection, l'événement\n"
              "// SelectionChanged devient un compteur, RefreshDisplayText\n"
              "// (affichage) est hors extraction. Les méthodes extraites gardent\n"
              "// leurs noms et leurs corps. Le cache est stable et\n"
              "// l'application des CollectionChanged est incrémentale\n"
              "// (v59, lot 4B) : ChangerCollectionIncrementale rejoue les\n"
              "// arguments, ChangerCollection (Reset) garde la sémantique\n"
              "// historique des tests.\n"
              "public sealed class ComboSyncSim\n{\n"
              "    private bool _isSyncingSelection;\n"
              "    private int _dernierIndexSynchronise = -1;\n"
              "    // Cache stable (v59, lot 4B) : jamais remplacé, muté en\n"
              "    // place — la vue dédiée WPF (hors extraction) pointe\n"
              "    // dessus dans le contrôle réel.\n"
              "    private readonly List<object?> _itemsCache = new();\n"
              "    private bool _sourceEchouee;\n"
              "    private SelectionRequestKind _pendingKind = SelectionRequestKind.None;\n"
              "    private object? _pendingItemOrValue;\n"
              "    private int _pendingIndex;\n"
              "    private bool _selectionAbsenteSansEgal;\n"
              "    private bool _rebalayerValeurEnAttente;\n\n"
              "    public object? SelectedItem { get; private set; }\n"
              "    public int SelectedIndex { get; private set; } = -1;\n"
              "    public object? SelectedValue { get; private set; }\n"
              "    public string? SelectedValuePath { get; private set; }\n"
              "    public string? DisplayMemberPath { get; set; }\n"
              "    public IReadOnlyList<object?> ItemsCache => _itemsCache;\n"
              "    public int NombreEvenementsSelection { get; private set; }\n"
              "    // Stabilisation d'offset VSP (VIE-15) : chemin layout WPF\n"
              "    // (ScrollViewer/UpdateLayout), hors simulateur — couvert\n"
              "    // par le scénario VIE-15 du harnais.\n"
              "    private void StabiliserOffsetApresChangement() { }\n"
              "    public string TypeDemandeEnAttente => _pendingKind.ToString();\n\n"
              "    // Simule le callback DP de SelectedValuePath (la valeur est\n"
              "    // déjà posée quand le callback roule).\n"
              "    public void ChangerSelectedValuePath(string? nouveauChemin)\n"
              "    {\n"
              "        SelectedValuePath = nouveauChemin;\n"
              "        OnSelectedValuePathChangedInternal();\n"
              "    }\n\n"),
    ("texte", '    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string[]> _cacheSegmentsChemin = new();\n    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(Type Type, string Nom), PropertyInfo?> _cacheProprietesChemin = new();\n    private static readonly System.Collections.Concurrent.ConcurrentDictionary<Type, (PropertyInfo? Chaine, PropertyInfo? Entier, bool ChaineAmbigue)> _cacheIndexeursChemin = new();\n\n    // Compteurs des caches (v58, W7) : surface de test seulement,\n    // pour prouver que la recherche PropertyInfo est cachée\n    // (le compte ne bouge plus après la première résolution).\n    public static int NombreEntreesCacheProprietes => _cacheProprietesChemin.Count;\n    public static int NombreEntreesCacheIndexeurs => _cacheIndexeursChemin.Count;\n    public static int NombreEntreesCacheSegments => _cacheSegmentsChemin.Count;\n\n'),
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
     [("        if (ResynchroniserSiDetache()) oldItem = SelectedItem;\n", "")],
     None, "verbatim sauf scrutation hors arbre retirée (chemin arbre WPF, couvert par VIE-16).", 4),
    ("methode", "ComboBoxCustom.cs", "private void RequestIndexInterne(int index)",
     [("private void RequestIndexInterne(int index)", "public void RequestIndex(int index)"),
      ("        if (index >= 0) ResynchroniserSiDetache();\n", "")],
     None, "verbatim sauf scrutation hors arbre retirée (chemin arbre WPF, couvert par VIE-16) ; "
     "le wrapper RequestIndex (diagnostic DiagTicks, v60) délègue à RequestIndexInterne, extrait sous le nom RequestIndex.", 4),
    ("methode", "ComboBoxCustom.cs", "private void RequestValue(object? value)",
     [("        if (value != null) ResynchroniserSiDetache();\n", "")],
     None, "verbatim sauf scrutation hors arbre retirée (chemin arbre WPF, couvert par VIE-16).", 4),
    ("methode", "ComboBoxCustom.cs",
     "private void SyncSelection(object? newItem, object? oldItem, int newIndex, object? newValue, bool comparerIndex = false)",
     [("BornesSecurite", "BornesExtrait"), ("DiagPosesSyncSelection++;\n", ""), ("PoserValeurComboGardee(SelectedItemProperty, newItem);", "SelectedItem = newItem;"),
      ("SetCurrentValue(SelectedIndexProperty, newIndex);", "SelectedIndex = newIndex;"),
      ("PoserValeurComboGardee(SelectedValueProperty, newValue);", "SelectedValue = newValue;"),
      ("RefreshDisplayText();\n", ""),
      ("if (elementChange || indexChange)\n"
       "        {\n"
       "            long diagT3 = System.Diagnostics.Stopwatch.GetTimestamp();\n"
       "            (FrameworkElementAutomationPeer.FromElement(this) as ComboBoxCustomAutomationPeer)\n"
       "                ?.LeverChangementSelectionUIA(ancienIndex, newIndex);\n"
       "            DiagTicksPoseUiaSelection += System.Diagnostics.Stopwatch.GetTimestamp() - diagT3;\n"
       "        }\n", ""),
      ("        // Le nom de repli du bouton du champ suit la\n"
       "        // sélection (balayage anomalies latentes 2026-12-05).\n"
       "        long diagT4 = System.Diagnostics.Stopwatch.GetTimestamp();\n"
       "        NommerBoutonChampUIA();\n"
       "        DiagTicksPoseNomBouton += System.Diagnostics.Stopwatch.GetTimestamp() - diagT4;\n", ""),
      ("if (!SilentUpdate.IsSilent && (elementChange || indexChange))\n"
       "        {\n"
       "            // Apparition (re-vérification 2026-12-06) : un\n"
       "            // item absent gardé (index -1) qui apparaît\n"
       "            // dans la collection devient sélectionné —\n"
       "            // l'événement annonce un ajout, pas un\n"
       "            // remplacement de l'item par lui-même.\n"
       "            bool apparition = !elementChange && ancienIndex < 0 && newIndex >= 0;\n"
       "            long diagT2 = System.Diagnostics.Stopwatch.GetTimestamp();\n"
       "            RaiseEvent(new SelectionChangedEventArgs(\n"
       "                Selector.SelectionChangedEvent,\n"
       "                apparition || oldItem == null ? new List<object>() : new List<object> { oldItem },\n"
       "                newItem == null ? new List<object>() : new List<object> { newItem }));\n"
       "            DiagTicksPoseEvenement += System.Diagnostics.Stopwatch.GetTimestamp() - diagT2;\n"
       "        }",
       "if (!SilentUpdate.IsSilent && (elementChange || indexChange)) NombreEvenementsSelection++;")],
     [(r"[ ]*long diagT\d = System\.Diagnostics\.Stopwatch\.GetTimestamp\(\);\n", ""),
      (r"[ ]*DiagTicks\w+ \+= System\.Diagnostics\.Stopwatch\.GetTimestamp\(\) - diagT\d;\n", "")],
     "Poses gardées des trois DP (PoserValeurComboGardee R-06 : "
     "null-d'abord anti-Equals DP) -> affectations des propriétés du "
     "simulateur ; RefreshDisplayText (affichage) et "
     "NommerBoutonChampUIA (nom UIA du bouton du champ) retirés ; "
     "RaiseEvent SelectionChanged -> compteur "
     "NombreEvenementsSelection (même condition "
     "v57 : !SilentUpdate.IsSilent && (elementChange || indexChange), où "
     "indexChange compare l'index synchronisé précédent — doublons Equals, "
     "C19 ; SilentUpdate extrait tel quel). RequestExplicitItem et "
     "IndexCacheDepuisListe (chemin clic ListBox interne) ne sont pas "
     "extraits : couverts par le scénario harnais VAL-26.", 4),
    ("corps", "ComboBoxCustom.cs",
     "private void OnItemsSourceChangedInternal(",
     "    public void RemplacerItems(System.Collections.IEnumerable? newSource)",
     [("        // Même collection reposée (re-vérification INCC faible :\n"
       "        // Binding qui re-pousse la même instance, pose XAML\n"
       "        // répétée) : garder l'abonnement tel quel au lieu du\n"
       "        // cycle désabonner/réabonner — le cycle exposait la\n"
       "        // double livraison du manager quand un accesseur remove\n"
       "        // hostile lève (le délégué du manager reste sur la\n"
       "        // source et le réabonnement en ajoute un second). La\n"
       "        // re-matérialisation ci-dessous garde la sémantique de\n"
       "        // reposée (rafraîchissement complet).\n"
       "        INotifyCollectionChanged? nouvelleObservable = newSource as INotifyCollectionChanged;\n"
       "        if (nouvelleObservable == null || !ReferenceEquals(nouvelleObservable, _observedCollection))\n"
       "        {\n"
       "            DesabonnerCollection();\n"
       "            // R-12 : remove hostile sur l'ANCIENNE source —\n"
       "            // le délégué coincé y reste (garde d'émetteur du\n"
       "            // handler l'ignore), mais les drapeaux doivent\n"
       "            // repartir à zéro pour la nouvelle source,\n"
       "            // sinon AbonnerCollection la croit déjà abonnée\n"
       "            // et ses mutations restent invisibles.\n"
       "            if (_desabonnementEchoue)\n"
       "            {\n"
       "                _collectionAbonnee = false;\n"
       "                _desabonnementEchoue = false;\n"
       "            }\n"
       "            _observedCollection = nouvelleObservable;\n"
       "        }\n"
       "        // Abonnement dès la pose (famille TPL-10, 2026-12-06) :\n"
       "        // un ComboBox jamais chargé gardait un cache périmé\n"
       "        // après mutation détachée de la source (le natif suit\n"
       "        // sa source dès la pose). Abonnement faible, Unloaded\n"
       "        // désabonne toujours : la sémantique VIE-16 est\n"
       "        // inchangée.\n"
       "        AbonnerCollection();\n",
       ""),
      ("        if (!ReferenceEquals(ItemsSource, newSource)) return;\n", ""),
      ("InvaliderCartesUIA();\n", ""), ("_retraitsDepuisElagageUIA = true;\n", ""), ("RafraichirVueDediee(forcer: true);", "// RafraichirVueDediee : vue WPF dédiée, hors extraction."),
      ("RefreshDisplayText();", "// RefreshDisplayText : affichage, hors extraction.")],
     None,
     "corps de OnItemsSourceChangedInternal : l'abonnement "
     "INotifyCollectionChanged (DesabonnerCollection / "
     "référence / AbonnerCollection dès la pose, TPL-10 2026-12-06) est "
     "retiré (les tests appellent "
     "ChangerCollection explicitement pour simuler CollectionChanged) ; "
     "oldSource (inutilisé dans le corps) est retiré de la signature ; "
     "reconstruction du cache en place (Clear + AddRange, cache stable "
     "lot 4B) ; RafraichirVueDediee retiré (vue WPF hors extraction)."),
    ("corps", "ComboBoxCustom.cs",
     "private void OnItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)",
     "    public void ChangerCollectionIncrementale(NotifyCollectionChangedAction action, System.Collections.IList? newItems, System.Collections.IList? oldItems, int newStartingIndex, int oldStartingIndex, System.Collections.IEnumerable? newSource)",
     [("        // Renvoi sur le thread d'interface (re-vérification INCC\n"
       "        // faible, harmonisation RA5.8 avec TagBoxCustom) : le\n"
       "        // manager faible livre sur le thread qui lève\n"
       "        // l'événement ; une collection synchronisée\n"
       "        // (EnableCollectionSynchronization) mutée en\n"
       "        // arrière-plan livrait ici hors thread — le cache (List\n"
       "        // simple), la vue et les DP y levaient ou se\n"
       "        // corrompaient. Le traitement est renvoyé en file\n"
       "        // (l'ordre d'émission est préservé par la file du\n"
       "        // Dispatcher).\n"
       "        if (!Dispatcher.CheckAccess())\n"
       "        {\n"
       "            try { Dispatcher.BeginInvoke(new Action(() => OnItemsCollectionChanged(sender, e))); }\n"
       "            catch (Exception) { /* Dispatcher en arrêt : rien à synchroniser */ }\n"
       "            return;\n"
       "        }\n"
       "        // Garde d'émetteur (re-vérification INCC faible) : un\n"
       "        // événement d'une ancienne source (entrée orpheline du\n"
       "        // manager après un accesseur hostile, livraison\n"
       "        // fantôme) ne doit pas appliquer ses arguments au cache\n"
       "        // de la source actuelle. Émetteur null toléré (INCC\n"
       "        // négligent qui lève avec sender null : les arguments\n"
       "        // restent la seule information, comme la\n"
       "        // CollectionView de WPF).\n"
       "        if (sender != null && !ReferenceEquals(sender, ItemsSource)) return;\n"
       "        // Abonnement persistant (Remove hostile) : hors\n"
       "        // arbre, absorber (la resync Loaded couvre).\n"
       "        if (_desabonnementEchoue && !IsLoaded) return;\n"
       "        // Déduplication de la double livraison (voir\n"
       "        // _dernierEvenementTraite). Garde de cohérence\n"
       "        // (re-vérification 2026-12-06) : la déduplication par\n"
       "        // identité d'arguments suppose qu'une instance\n"
       "        // d'arguments = un changement logique. Une source\n"
       "        // INCC qui réutilise la même instance pour deux\n"
       "        // changements réels voyait le second avalé — cache\n"
       "        // périmé en silence, la vue rafraîchie à l'ouverture\n"
       "        // relisant le cache faux. Si le compte du cache ne\n"
       "        // correspond plus au compte de la source, ce n'est\n"
       "        // pas une double livraison : on traite (le filet de\n"
       "        // compte ci-dessous re-matérialise si les arguments\n"
       "        // ne collent pas, donc une vraie double livraison\n"
       "        // incohérente reste sûre).\n"
       "        if (EvenementDejaTraite(e) && SequenceCacheCoherente()) return;\n\n",
       ""),
      ("int newCount = LireCompte(e.NewItems);", "int newCount = LireCompte(newItems);"),
      ("int oldItemsCount = LireCompte(e.OldItems);", "int oldItemsCount = LireCompte(oldItems);"),
      ("AjusterIndexIncremental(selIdxAvant, e.Action, e.NewStartingIndex, e.OldStartingIndex, newCount, oldItemsCount)",
       "AjusterIndexIncremental(selIdxAvant, action, newStartingIndex, oldStartingIndex, newCount, oldItemsCount)"),
      ("CompteCoherent(e.Action, oldCount, newCount, oldItemsCount)",
       "CompteCoherentSimulateur(newSource, action, oldCount, newCount, oldItemsCount)"),
      ("_itemsCache, e.Action, e.NewItems, e.OldItems, e.NewStartingIndex, e.OldStartingIndex",
       "_itemsCache, action, newItems, oldItems, newStartingIndex, oldStartingIndex"),
      ("CompteApresCoherent()", "CompteApresCoherentSimulateur(newSource)"),
      ("MaterializeItems(ItemsSource, out _sourceEchouee)", "MaterializeItems(newSource, out _sourceEchouee)"),
      ("RafraichirVueDediee(forcer: !applique);", "// RafraichirVueDediee : vue WPF dédiée, hors extraction."),
      ("ContientEgal(e.OldItems, current)", "ContientEgal(oldItems, current)"),
      ("ResoudreApresIncremental(e.Action, e.NewStartingIndex, e.OldStartingIndex,",
       "ResoudreApresIncremental(action, newStartingIndex, oldStartingIndex,"),
      ("e.Action", "action"), ("e.NewStartingIndex", "newStartingIndex"),
      ("if (!appendPur) InvaliderCartesUIA();\n", ""),
      ("            _retraitsDepuisElagageUIA = true;\n", "")],
     None,
     "corps de OnItemsCollectionChanged (v59, lot 4B) : les arguments de "
     "l'événement deviennent des paramètres (action, listes, indices) ; "
     "la source du repli et du filet de compte devient le paramètre "
     "newSource (l'original relit ItemsSource, déjà à jour quand "
     "CollectionChanged roule) ; RafraichirVueDediee (vue WPF) est "
     "retiré. L'application incrémentale et les décisions de sélection "
     "sont verbatim."),
    ("texte", "    // Cohérence de compte du simulateur (re-vérification INCC\n"
              "    // faible) : mêmes gardes que CompteCoherent /\n"
              "    // CompteApresCoherent du contrôle, la source devient le\n"
              "    // paramètre newSource des tests.\n"
              "    private bool CompteCoherentSimulateur(System.Collections.IEnumerable? newSource, NotifyCollectionChangedAction action, int oldCount, int newCount, int oldItemsCount)\n"
              "    {\n"
              "        int attendu = CompteApresChangement(oldCount, action, newCount, oldItemsCount);\n"
              "        if (attendu < 0) return false;\n"
              "        try { return newSource is not System.Collections.IList liste || liste.Count == attendu; }\n"
              "        catch { return false; }\n"
              "    }\n\n"
              "    private bool CompteApresCoherentSimulateur(System.Collections.IEnumerable? newSource)\n"
              "    {\n"
              "        try { return newSource is not System.Collections.IList liste || liste.Count == _itemsCache.Count; }\n"
              "        catch { return false; }\n"
              "    }\n\n"),
    ("texte", "    // Compatibilité tests historiques : un changement de\n"
              "    // collection sans arguments détaillés = Reset, donc\n"
              "    // re-matérialisation depuis newSource (sémantique\n"
              "    // d'avant le lot 4B, gardée pour les tests qui\n"
              "    // simulent « la collection vaut maintenant ceci »).\n"
              "    public void ChangerCollection(System.Collections.IEnumerable? newSource)\n"
              "        => ChangerCollectionIncrementale(NotifyCollectionChangedAction.Reset, null, null, -1, -1, newSource);\n"),
    ("methode", "ComboBoxCustom.cs",
     "private static bool AppliquerChangementIncremental(",
     [("private static bool AppliquerChangementIncremental",
       "public static bool AppliquerChangementIncremental"),
      ("ListeSure", "List<object?>")],
     None, "verbatim sauf visibilité (application incrémentale du cache stable, v59 lot 4B : testée directement + fuzz contre re-matérialisation ; ListeSure -> List<object?>).", 4),
    ("methode", "ComboBoxCustom.cs",
     "private static bool TrancheValide(ListeSure cache, System.Collections.IList? items, int debut)",
     [("ListeSure", "List<object?>"), ("BornesSecurite", "BornesExtrait")], None, "verbatim (ListeSure -> List<object?> : même surface Count/indexeur).", 4),
    ("methode", "ComboBoxCustom.cs",
     "private static List<object?> CopierItems(System.Collections.IList items)",
     None, None, "verbatim.", 4),
    ("methode", "ComboBoxCustom.cs",
     "private static int LireCompte(System.Collections.IList? items)",
     None, None, "verbatim (compte gardé des arguments d'événement, re-vérification INCC faible).", 4),
    ("methode", "ComboBoxCustom.cs",
     "internal static int CompteApresChangement(",
     [("internal static int CompteApresChangement", "public static int CompteApresChangement")],
     None, "verbatim sauf visibilité (compte attendu après changement, filet avant application).", 4),
    ("methode", "ComboBoxCustom.cs",
     "internal static int AjusterIndexIncremental(",
     [("internal static int AjusterIndexIncremental", "public static int AjusterIndexIncremental")],
     None, "verbatim sauf visibilité (ajustement d'index par identité d'occurrence, -2 = identité retirée/remplacée).", 4),
    ("methode", "ComboBoxCustom.cs",
     "private void ReparerSelectionPerimeeCombo()",
     None, None, "verbatim (réparation sélection périmée après changement de collection, it.8).", 4),
    ("methode", "ComboBoxCustom.cs",
     "private void ResoudreApresIncremental(",
     [("BornesSecurite", "BornesExtrait")], None, "verbatim (résolution incrémentale O(1)/O(tranche), re-vérification INCC faible).", 4),
    ("methode", "ComboBoxCustom.cs",
     "private void ResoudreValeurEnAttenteIncrementale(",
     None, None, "verbatim (valeur en attente : tranche ajoutée/remplacée seulement).", 4),
    ("methode", "ComboBoxCustom.cs",
     "private int IndexValeurDansTranche(int debut, int nombre, object? valeur)",
     [("BornesSecurite", "BornesExtrait")], None, "verbatim.", 4),
    ("methode", "ComboBoxCustom.cs",
     "private void ResoudreSelectionAbsenteIncrementale(",
     None, None, "verbatim (absence prouvée : tranche seulement).", 4),
    ("methode", "ComboBoxCustom.cs",
     "private void ResoudreSelectionAbsente(object? current)",
     None, None, "verbatim (apparition par balayage complet, rang 0).", 4),
    ("methode", "ComboBoxCustom.cs",
     "private bool EgalDansTranche(int debut, int nombre, object? item)",
     [("BornesSecurite", "BornesExtrait")], None, "verbatim.", 4),
    ("methode", "ComboBoxCustom.cs",
     "private static bool ContientEgal(System.Collections.IList? items, object? item)",
     [("BornesSecurite", "BornesExtrait")], None, "verbatim (tranche retirée qui vide le cache).", 4),
    ("methode", "ComboBoxCustom.cs", "private void ResolveOnReplacement(List<object?> oldCache)",
     None, None, "verbatim.", 4),
    ("methode", "ComboBoxCustom.cs", "private void ResolveOnGrowth()",
     None, None, "verbatim.", 4),
    ("methode", "ComboBoxCustom.cs", "private void TryResolvePendingLenient()",
     None, None, "verbatim.", 4),
    ("methode", "ComboBoxCustom.cs",
     "private void RevalidateCurrentSelection(List<object?> oldCache)",
     None, None, "verbatim.", 4),
    ("extrait", "ComboBoxCustom.cs",
     "private const int MaxItemsMaterialises",
     "private const int MaxItemsMaterialises",
     [("private const int", "public const int")],
     None, "verbatim sauf visibilité (plafond de matérialisation, re-vérification 2026-12-06).", 4),
    ("methode", "ComboBoxCustom.cs",
     "private static List<object?> MaterializeItems(System.Collections.IEnumerable? source, out bool echouee)",
     [("            System.Windows.Data.BindingOperations.AccessCollection(source, () =>\n"
       "            {\n", ""),
      ("            }, writeAccess: false);\n", "")],
     None, "verbatim sauf enveloppe AccessCollection retirée (verrou WPF, hors console ; plafond 100 000).", 4),
    ("methode", "ComboBoxCustom.cs", "private int IndexOfItem(object? item)",
     [("BornesSecurite", "BornesExtrait"), ("private int IndexOfItem", "public int IndexOfItem")],
     None, "verbatim sauf visibilité (vérification d'invariants).", 4),
    ("methode", "ComboBoxCustom.cs", "private int IndexOccurrence(object? item, List<object?>? oldCache)",
     [("BornesSecurite", "BornesExtrait"), ("private int IndexOccurrence", "public int IndexOccurrence")],
     None, "verbatim sauf visibilité (occurrence des doublons égaux, VAL-08 re-vérification 2026-12-06 : même référence, puis même rang parmi les égaux).", 4),
    ("methode", "ComboBoxCustom.cs", "private int IndexOfValue(object? value)",
     [("BornesSecurite", "BornesExtrait"), ("private int IndexOfValue", "public int IndexOfValue")],
     None, "verbatim sauf visibilité (vérification d'invariants).", 4),
    ("methode", "ComboBoxCustom.cs",
     "private static bool ContainsItem(System.Collections.IList cache, object? item)",
     [("BornesSecurite", "BornesExtrait")], None, "verbatim.", 4),
    ("methode", "ComboBoxCustom.cs",
     "private static object? GetPathValue(object? item, string? path)",
     [("BornesSecurite", "BornesExtrait"), ("private static object? GetPathValue", "public static object? GetPathValue")],
     None, "verbatim sauf visibilité.", 4),
    ("methode", "ComboBoxCustom.cs",
     "private static object? ResolvePathSegment(object current, string segment)",
     None, None, "verbatim.", 4),
    ("methode", "ComboBoxCustom.cs",
     "private static object? ResolvePropertyValue(object current, string name)",
     [("BornesSecurite", "BornesExtrait")], None, "verbatim.", 4),
    ("methode", "ComboBoxCustom.cs",
     "private static object? ResolveIndexerValue(object current, string key)",
     [("BornesSecurite", "BornesExtrait")], None, "verbatim (indexeurs cachés par type, v58 W7).", 4),
    ("methode", "ComboBoxCustom.cs", "private string GetDisplayText(object? item)",
     [("private string GetDisplayText(object? item)",
       "public static string GetDisplayText(object? item, string? displayMemberPath)")],
     [(r"\bDisplayMemberPath\b", "displayMemberPath")],
     "version ComboBox de GetDisplayText (résolution par GetPathValue, "
     "chemins pointés et indexeurs) : DP -> paramètre. Extraite pour "
     "comparer avec la version AutoCompleteBox.", 4),
    ("methode", "ComboBoxCustom.cs",
     "internal static object? ResoudreValeurAffiche(object? item, string? displayMemberPath)",
     None, None,
     "verbatim (audit 2026-12-05 : ResoudreTexteAffiche délègue à "
     "ResoudreValeurAffiche, valeur brute pour le ItemStringFormat "
     "gardé de ListBox/TabControl).", 4),
    ("texte", "}\n"),
])

# ==================================================================
# 14. ProgressBarCustom / CircularProgressBarCustom — coercition Value
#     (v57, W3) + ToastCustom — calcul d'empilement Show (v57)
# ==================================================================
travail("ProgressBar.Extrait.cs", ["System", "System.Globalization"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class ProgressBarExtrait\n{\n"),
    ("methode", "ProgressBarCustom.cs",
     "private static (double Lo, double Hi) BornesEffectivesPour(double minimum, double maximum)",
     [("private static (double Lo, double Hi) BornesEffectivesPour(double minimum, double maximum)",
       "public static (double Lo, double Hi) BornesEffectivesBarre(double minimum, double maximum)")],
     None,
     "bornes effectives (audit 2026-12-05) : toujours finies "
     "(NaN et ±Infini assainis : lo non fini -> 0, hi non fini -> lo, "
     "hi < lo -> hi = lo).", 4),
    ("methode", "ProgressBarCustom.cs",
     "internal static double RatioProgression(double valeur, double lo, double hi)",
     [("internal static double RatioProgression(double valeur, double lo, double hi)",
       "public static double RatioProgressionBarre(double valeur, double lo, double hi)")],
     None,
     "ratio anti-débordement (audit 2026-12-05) : normalisation par "
     "la plus grande magnitude ; plage nulle -> 1.0 (parité base).", 4),
    ("methode", "ProgressBarCustom.cs",
     "internal static string TextePourcentageUIA(double valeur, double lo, double hi)",
     [("internal static string TextePourcentageUIA(double valeur, double lo, double hi)",
       "public static string TextePourcentageBarre(double valeur, double lo, double hi)"),
      ("RatioProgression(valeur, lo, hi)", "RatioProgressionBarre(valeur, lo, hi)")],
     None,
     "texte % UIA : même ratio que l'affichage, AwayFromZero.", 4),
    ("methode", "ProgressBarCustom.cs",
     "private static object CoerceProgressValue(DependencyObject d, object baseValue)",
     [("private static object CoerceProgressValue(DependencyObject d, object baseValue)",
       "public static double CoerceBarre(double baseValue, double minimum, double maximum, double valeurPrecedente = 0.0)"),
      ("var control = (ProgressBarCustom)d;\n", ""),
      ("if (!coerced.Equals(v)) control.PlanifierCorrectionValeur();\n", ""),
      ("BornesEffectivesPour(control.Minimum, control.Maximum)",
       "BornesEffectivesBarre(minimum, maximum)"),
      ("double v = (double)baseValue;", "double v = baseValue;"),
      ("double precedente = control.Value;", "double precedente = valeurPrecedente;")],
     None,
     "callback de coercition DP -> fonction pure (v57, W3 ; bornes "
     "finies audit 2026-12-05 ; VAL-05 round 5) : le cast du "
     "contrôle est retiré, Minimum/Maximum et la valeur effective "
     "précédente (control.Value, gardée sur pose non finie contre "
     "borne infinie ouverte) deviennent des paramètres ; le corps "
     "délègue à BornesEffectivesBarre puis borne (NaN ou sous lo "
     "-> lo, au-dessus de hi -> hi).", 4),
    ("methode", "CircularProgressBarCustom.cs",
     "private static (double Lo, double Hi) BornesEffectivesPour(double minimum, double maximum)",
     [("private static (double Lo, double Hi) BornesEffectivesPour(double minimum, double maximum)",
       "public static (double Lo, double Hi) BornesEffectivesAnneau(double minimum, double maximum)")],
     None,
     "mêmes bornes effectives côté anneau (RA5.8).", 4),
    ("methode", "CircularProgressBarCustom.cs",
     "internal static double RatioProgression(double valeur, double lo, double hi)",
     [("internal static double RatioProgression(double valeur, double lo, double hi)",
       "public static double RatioProgressionAnneau(double valeur, double lo, double hi)")],
     None,
     "même ratio côté anneau (RA5.8).", 4),
    ("methode", "CircularProgressBarCustom.cs",
     "private static object CoerceProgressValue(DependencyObject d, object baseValue)",
     [("private static object CoerceProgressValue(DependencyObject d, object baseValue)",
       "public static double CoerceAnneau(double baseValue, double minimum, double maximum, double valeurPrecedente = 0.0)"),
      ("var control = (CircularProgressBarCustom)d;\n", ""),
      ("if (!coerced.Equals(v)) control.PlanifierCorrectionValeur();\n", ""),
      ("BornesEffectivesPour(control.Minimum, control.Maximum)",
       "BornesEffectivesAnneau(minimum, maximum)"),
      ("double v = (double)baseValue;", "double v = baseValue;"),
      ("double precedente = control.Value;", "double precedente = valeurPrecedente;")],
     None,
     "même coercition côté anneau (RA5.8 : un même défaut partout) ; les "
     "tests vérifient que barre et anneau donnent le même résultat.", 4),
    ("texte", "}\n"),
])

travail("Toast.Extrait.cs", ["System", "System.Collections.Generic"], [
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
# Molette + Badge + coins ScrollViewer (v58, lot B1) — fonctions
# pures de Common.cs (WheelScrollHelper, BadgeHelper) et de
# ScrollViewerCustom.cs (rayons du cadre et des barres).
# ==================================================================
travail("MoletteBadge.Extrait.cs", ["System"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"),
    ("extrait_equilibre", "Common.cs", "public enum BadgePosition",
     None, None,
     "verbatim (enum pur, aucun type WPF) : les 4 coins du badge.", 0),
    ("texte", "\npublic static class MoletteBadgeExtrait\n{\n"),
    ("methode", "Common.cs",
     "internal static long LignesPourDelta(int delta, int lignesParCran)",
     [("internal static long LignesPourDelta", "public static long LignesPourDelta")],
     None, "verbatim sauf visibilité (cran=120, haute résolution=1 cran min, "
     "réglage -1 -> -1 page (C8), autre <=0 -> 3 lignes, garde int.MinValue v57 W1).", 4),
    ("methode", "Common.cs",
     "internal static bool PeutDefiler(double offset, double scrollableHeight, int delta)",
     [("internal static bool PeutDefiler", "public static bool PeutDefiler")],
     None, "verbatim sauf visibilité (test de direction du relais).", 4),
    ("methode", "Common.cs",
     "internal static double OffsetCible(double offset, double scrollableHeight, int delta, int lignesParCran, double pasLigne)",
     [("internal static double OffsetCible", "public static double OffsetCible")],
     None, "verbatim sauf visibilité (modèle pur de la boucle "
     "LineUp/LineDown : cible bornée, pas de ligne paramétré ; page sans viewport -> bout).", 4),
    ("methode", "Common.cs",
     "internal static bool HoteTexteSansExtentSens(bool estHoteTexte, double scrollableHeight, double scrollableWidth, bool shift)",
     [("internal static bool HoteTexteSansExtentSens", "public static bool HoteTexteSansExtentSens")],
     None, "verbatim sauf visibilité (hôte de texte mono-ligne sans étendue dans l'axe : ne pas avaler, rapport v0.1.84).", 4),
    ("methode", "Common.cs",
     "internal static bool PeutDefilerHorizontal(double offset, double scrollableWidth, int delta, bool droiteVersGauche)",
     [("internal static bool PeutDefilerHorizontal", "public static bool PeutDefilerHorizontal")],
     None, "verbatim sauf visibilité (arbitrage Shift+molette, inversion RTL, C5).", 4),
    ("methode", "Common.cs",
     "internal static long AccumulerDelta(long reste, int delta, out long resteApres)",
     [("internal static long AccumulerDelta", "public static long AccumulerDelta")],
     None, "verbatim sauf visibilité (accumulateur haute résolution par cran de 120, C9).", 4),
    ("methode", "Common.cs",
     "internal static double OffsetCiblePage(double offset, double scrollableHeight, int delta, double viewport, long crans)",
     [("internal static double OffsetCiblePage", "public static double OffsetCiblePage")],
     None, "verbatim sauf visibilité (modèle page : crans x viewport borné, C8).", 4),
    ("methode", "Common.cs",
     "internal static (bool ADroite, bool EnBas, double MargeGauche, double MargeHaut, double MargeDroite, double MargeBas) PlacementCoin(BadgePosition position, double extraOffset)",
     [("internal static (bool ADroite", "public static (bool ADroite")],
     None, "verbatim sauf visibilité (côtés + marges des 4 coins, "
     "dépassement 10 px + extraOffset).", 4),
    ("methode", "Common.cs",
     "internal static (double X, double Y) PositionCoin(double celluleLargeur, double celluleHauteur, double badgeLargeur, double badgeHauteur, BadgePosition position, double extraOffset)",
     [("internal static (double X, double Y) PositionCoin", "public static (double X, double Y) PositionCoin")],
     None, "verbatim sauf visibilité (coin haut-gauche de la pastille "
     "dans sa cellule : cellule pleine = correctif v58, rangée 0 = ancien bug).", 4),
    ("methode", "ScrollViewerCustom.cs",
     "internal static (double HautGauche, double HautDroite, double BasDroite, double BasGauche) RayonsBornes(double hautGauche, double hautDroite, double basDroite, double basGauche, double largeur, double hauteur)",
     [("internal static (double HautGauche, double HautDroite, double BasDroite, double BasGauche) RayonsBornes",
       "public static (double HautGauche, double HautDroite, double BasDroite, double BasGauche) RayonsBornes")],
     None, "verbatim sauf visibilité (bornage des rayons du détourage).", 4),
    ("methode", "ScrollViewerCustom.cs",
     "internal static (double HautGauche, double HautDroite, double BasDroite, double BasGauche) RayonBarreEffectif(bool specifiquePosee, (double HautGauche, double HautDroite, double BasDroite, double BasGauche) specifique, bool cadrePose, (double HautGauche, double HautDroite, double BasDroite, double BasGauche) cadre)",
     [("internal static (double HautGauche, double HautDroite, double BasDroite, double BasGauche) RayonBarreEffectif",
       "public static (double HautGauche, double HautDroite, double BasDroite, double BasGauche) RayonBarreEffectif")],
     None, "verbatim sauf visibilité (spécifique ScrollBar* posé gagne, "
     "sinon CornerRadius du viewer).", 4),
    ("methode", "ComboBoxCustom.cs",
     "internal static int IndexCibleMolette(int indexActuel, int nombre, int delta)",
     [("internal static int IndexCibleMolette", "public static int IndexCibleMolette")],
     None, "verbatim sauf visibilité (molette fermé + focusé, décision 17 : bas = suivant "
     "(sans sélection : premier), haut = précédent (sans sélection : rien), borné, Delta 0 = rien).", 4),
    ("methode", "ComboBoxCustom.cs",
     "internal static int IndexCibleMoletteSelectable(",
     [("internal static int IndexCibleMoletteSelectable", "public static int IndexCibleMoletteSelectable")],
     None, "verbatim sauf visibilité (saut des non-sélectionnables, parité SelectItemHelper : "
     "marche bornée jusqu'au premier sélectionnable, re-vérification adverse 2026-12-06).", 4),
    ("expression", "ComboBoxCustom.cs",
     "internal static bool ItemsExposesUIA(bool exposeWhenClosed, bool isDropDownOpen)",
     [("internal static bool ItemsExposesUIA", "public static bool ItemsExposesUIA")],
     None, "verbatim sauf visibilité (exposition UIA des items, lot 274 : ouverte = toujours, "
     "fermée = selon ExposeItemsToAutomationWhenClosed, défaut vrai).", 4),
    ("texte", "}\n"),
])

# ==================================================================
# Lot B3 v58 — ListBox badge, ToggleSwitch inversion, PasswordReveal
# ==================================================================
travail("ListBoxBadge.Extrait.cs",
        ["System", "System.Collections", "System.Collections.Generic", "System.Reflection"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class ListBoxBadgeExtrait\n{\n"),
    ("methode", "ListBoxCustom.cs",
     "internal static bool EssayerResoudreValeurBadge(object? source, string? chemin, out object? valeur)",
     [("internal static bool EssayerResoudreValeurBadge", "public static bool EssayerResoudreValeurBadge"),
      ("BornesSecurite", "BornesExtrait")],
     None, "verbatim sauf visibilité (résolution de chemin sur l'item : "
     "pointés, indexeurs, getters gardés, v58).", 4),
    ("methode", "ListBoxCustom.cs",
     "private static object AnalyserCleBadge(string brut)",
     [("private static object AnalyserCleBadge", "public static object AnalyserCleBadge")],
     None, "verbatim sauf visibilité.", 4),
    ("texte", "    private static readonly System.Collections.Concurrent.ConcurrentDictionary<(System.Type Type, string Nom), System.Reflection.PropertyInfo?> _cacheProprietesBadge = new();\n"),
    ("methode", "ListBoxCustom.cs",
     "private static PropertyInfo? ChercherProprieteBadge(Type type, string nom)",
     [("private static PropertyInfo? ChercherProprieteBadge", "public static PropertyInfo? ChercherProprieteBadge")],
     None, "verbatim sauf visibilité (recherche PropertyInfo, repli "
     "masquage new -> plus dérivée, audit 2026-12-05).", 4),
    ("methode", "ListBoxCustom.cs",
     "private static object? ResoudreProprieteBadge(object courant, string nom, out bool ok)",
     [("BornesSecurite", "BornesExtrait"), ("private static object? ResoudreProprieteBadge", "public static object? ResoudreProprieteBadge")],
     None, "verbatim sauf visibilité (propriété publique cachée par "
     "(type, nom), repli dictionnaire, getter qui lève -> refusé).", 4),
    ("methode", "ListBoxCustom.cs",
     "private static object? ResoudreIndexBadge(object courant, object cle, out bool ok)",
     [("private static object? ResoudreIndexBadge", "public static object? ResoudreIndexBadge")],
     None, "verbatim sauf visibilité (IList, IDictionary, indexeur Item).", 4),
    ("methode", "ListBoxCustom.cs",
     "private static object? ConvertirCleBadge(object cle, Type typeCible, out bool convertible)",
     [("private static object? ConvertirCleBadge", "public static object? ConvertirCleBadge")],
     None, "verbatim sauf visibilité.", 4),
    ("methode", "ListBoxCustom.cs",
     "internal static string? ConvertirValeurBadge(object? valeur)",
     [("internal static string? ConvertirValeurBadge", "public static string? ConvertirValeurBadge")],
     None, "verbatim sauf visibilité (valeur -> texte, ToString gardé).", 4),
    ("texte", "}\n"),
])

travail("ToggleSwitch.Extrait.cs", ["System"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class ToggleSwitchExtrait\n{\n"),
    ("methode", "ToggleSwitchCustom.cs",
     "internal static bool EstOnDepuis(bool? isChecked)",
     [("internal static bool EstOnDepuis", "public static bool EstOnDepuis")],
     None, "verbatim sauf visibilité (ON = coché, null = OFF).", 4),
    ("methode", "ToggleSwitchCustom.cs",
     "internal static bool PastilleAGauche(bool estOn, bool invertOnOff)",
     [("internal static bool PastilleAGauche", "public static bool PastilleAGauche")],
     None, "verbatim sauf visibilité (rotation 180 : le bord ON "
     "change de côté, v58).", 4),
    ("texte", "}\n"),
])

travail("PasswordRevealV58.Extrait.cs", ["System"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class PasswordRevealExtrait\n{\n"),
    ("methode", "PasswordRevealCustom.cs",
     "internal static int CoerceMaxLengthValue(int valeur)",
     [("internal static int CoerceMaxLengthValue", "public static int CoerceMaxLengthValue")],
     None, "verbatim sauf visibilité (W14 : négatif -> 0 illimité).", 4),
    ("expression", "PasswordRevealCustom.cs",
     "internal static double LargeurDesireeFixe(double width, double minWidth, double largeurBase)",
     [("internal static double LargeurDesireeFixe", "public static double LargeurDesireeFixe"),
      ("BornesSecurite", "BornesExtrait")],
     None, "verbatim sauf visibilité (largeur fixe : MinWidth quand "
     "Width est Auto, v58).", 4),
    ("texte", "}\n"),
])

# ==================================================================
# Passe librairie 2 v58 — largeur fixe harmonisée (RA5.8) + marge
# de pastille ToggleSwitch tenant compte de la bordure de piste
# ==================================================================
travail("LargeurFixe.Extrait.cs", ["System"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class LargeurFixeExtrait\n{\n"),
    ("methode", "Securite.cs",
     "internal static double LargeurDesireeFixe(",
     [("internal static double LargeurDesireeFixe", "public static double SearchBoxLargeurDesireeFixe"), ("TailleLayoutMax", "BornesExtrait.TailleLayoutMax")],
     None, "verbatim sauf visibilité et nom (largeur fixe factorisée BornesSecurite, plafonnée F07 ; SearchBox délègue).", 4),
    ("methode", "Securite.cs",
     "internal static double LargeurDesireeFixe(",
     [("internal static double LargeurDesireeFixe", "public static double PasswordBoxLargeurDesireeFixe"), ("TailleLayoutMax", "BornesExtrait.TailleLayoutMax")],
     None, "verbatim sauf visibilité et nom (largeur fixe factorisée BornesSecurite, plafonnée F07 ; PasswordBox délègue).", 4),
    ("methode", "Securite.cs",
     "internal static double LargeurDesireeFixe(",
     [("internal static double LargeurDesireeFixe", "public static double AutoCompleteLargeurDesireeFixe"), ("TailleLayoutMax", "BornesExtrait.TailleLayoutMax")],
     None, "verbatim sauf visibilité et nom (largeur fixe factorisée BornesSecurite, plafonnée F07 ; AutoComplete délègue).", 4),
    ("methode", "Securite.cs",
     "internal static double LargeurDesireeFixe(",
     [("internal static double LargeurDesireeFixe", "public static double NumericLargeurDesireeFixe"), ("TailleLayoutMax", "BornesExtrait.TailleLayoutMax")],
     None, "verbatim sauf visibilité et nom (largeur fixe factorisée BornesSecurite, plafonnée F07 ; NumericUpDown délègue).", 4),
    ("methode", "Securite.cs",
     "internal static double LargeurDesireeFixe(",
     [("internal static double LargeurDesireeFixe", "public static double ComboBoxLargeurDesireeFixe"), ("TailleLayoutMax", "BornesExtrait.TailleLayoutMax")],
     None, "verbatim sauf visibilité et nom (largeur fixe factorisée BornesSecurite, plafonnée F07 ; ComboBox délègue).", 4),
    ("methode", "Securite.cs",
     "internal static double LargeurDesireeFixe(",
     [("internal static double LargeurDesireeFixe", "public static double TextBoxLargeurDesireeFixe"), ("TailleLayoutMax", "BornesExtrait.TailleLayoutMax")],
     None, "verbatim sauf visibilité et nom (largeur fixe factorisée BornesSecurite, plafonnée F07 ; TextBox délègue).", 4),
    ("texte", "}\n\n"
              "public static class ToggleMargeExtrait\n{\n"),
    ("methode", "ToggleSwitchCustom.cs",
     "internal static double MargeDroitePastille(double epaisseurGauche, double epaisseurDroite)",
     [("internal static double MargeDroitePastille", "public static double MargeDroitePastille")],
     None, "verbatim sauf visibilité (marge droite de la pastille, "
     "bordure de piste comprise, v58).", 4),
    ("texte", "}\n"),
])

# ==================================================================
# 27. ThemeManager — registre, bascules, événement (re-vérification
# adverse HORM-08 + thèmes, 2026-12-06). La logique registre /
# événement / réentrance est pure hors Application : extraction
# verbatim des méthodes Core + Apply, pinceaux remplacés par des
# chaînes (immuables, comme des pinceaux gelés). L'indépendance
# des pinceaux non gelés (Theme.Clone/CopierPinceau), le
# dictionnaire fusionné et le transfert inter-thread restent
# prouvés sous Windows (THM-01/HORM-08/THM-02).
# ==================================================================
travail("ThemeManager.Extrait.cs", ["System", "System.Collections.Generic", "System.ComponentModel", "System.Diagnostics"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public class Theme\n"
              "{\n"
              "    public string Name { get; set; } = string.Empty;\n"
              "    public string Background { get; set; } = \"White\";\n"
              "    public string Surface { get; set; } = \"#FFF2F2F2\";\n"
              "    public string Foreground { get; set; } = \"Black\";\n"
              "    public string ForegroundSecondary { get; set; } = \"#FF666666\";\n"
              "    public string Accent { get; set; } = \"#FF007A99\";\n"
              "    public string AccentForeground { get; set; } = \"White\";\n"
              "    public string Border { get; set; } = \"#FFCCCCCC\";\n"
              "    public string Error { get; set; } = \"#FFE53935\";\n"
              "    public string Success { get; set; } = \"#FF43A047\";\n"
              "    public string Warning { get; set; } = \"#FFFB8C00\";\n"
              "    public Theme Clone() => new Theme\n"
              "    {\n"
              "        Name = Name, Background = Background, Surface = Surface,\n"
              "        Foreground = Foreground, ForegroundSecondary = ForegroundSecondary,\n"
              "        Accent = Accent, AccentForeground = AccentForeground,\n"
              "        Border = Border, Error = Error, Success = Success, Warning = Warning,\n"
              "    };\n"
              "}\n\n"),
    ("methode", "ThemeManager.cs",
     "public class ThemeChangedEventArgs : EventArgs",
     None, None,
     "verbatim (arguments de l'événement, aucun type WPF).", 0),
    ("methode", "ThemeManager.cs",
     "public class ThemeChangingEventArgs : CancelEventArgs",
     None, None,
     "verbatim (arguments ThemeChanging, aucun type WPF).", 0),
    ("texte", "\npublic static class ThemeManagerExtrait\n{\n"
              "    public static Theme Light { get; } = new Theme { Name = \"Light\" };\n"
              "    public static Theme DefaultTheme => Light;\n"
              "    public static Theme Dark { get; } = new Theme { Name = \"Dark\", Background = \"#FF212121\", Accent = \"#FF00D1FF\" };\n"
              "    public static Theme Green { get; } = new Theme { Name = \"Green\", Background = \"#FFE3F2E3\", Accent = \"#FF42A227\" };\n"
              "    public static Theme Sunset { get; } = new Theme { Name = \"Sunset\", Background = \"#FF2E1B12\", Accent = \"#FFFF8C42\" };\n"
              "    public static Theme Ocean { get; } = new Theme { Name = \"Ocean\", Background = \"#FF0B1D2A\", Accent = \"#FF2FA8C9\" };\n"
              "    public static Theme Violet { get; } = new Theme { Name = \"Violet\", Background = \"#FF1D1430\", Accent = \"#FF9B6DFF\" };\n"
              "    public static Theme Sakura { get; } = new Theme { Name = \"Sakura\", Background = \"#FFFFF2F5\", Accent = \"#FFC2184F\" };\n"
              "    public static Theme Crimson { get; } = new Theme { Name = \"Crimson\", Background = \"#FF2A0E12\", Accent = \"#FFD81F3E\" };\n"
              "    public static Theme Neon { get; } = new Theme { Name = \"Neon\", Background = \"#FF07090D\", Accent = \"#FF00E5B8\" };\n"
              "    public static void RegisterTheme(string name, Theme theme) => RegisterThemeCore(name, theme);\n"
              "    public static bool UnregisterTheme(string name) => UnregisterThemeCore(name);\n"
              "    public static Theme? CloneTheme(string name) => CloneThemeCore(name);\n"
              "    public static bool ApplyTheme(string name) => ApplyThemeCore(name);\n"
              "    public static void ApplyTheme(Theme theme) => ApplyThemeCore(theme);\n"
              "    private static IReadOnlyDictionary<string, Theme> ThemesCore()\n"
              "    {\n"
              "        lock (_verrouThemes) return new Dictionary<string, Theme>(_themes, StringComparer.OrdinalIgnoreCase);\n"
              "    }\n"),
    ("expression", "ThemeManager.cs",
     "private static readonly object _verrouThemes = new();",
     None, None,
     "verbatim (verrou du registre).", 4),
    ("methode", "ThemeManager.cs",
     "private static readonly Dictionary<string, Theme> _themes",
     [("        [\"Neon\"] = Neon,\n    }", "        [\"Neon\"] = Neon,\n    };")],
     None,
     "verbatim ; point-virgule final rajouté (l'extraction s'arrête à "
     "l'accolade fermante de l'initialiseur).", 4),
    ("extrait", "ThemeManager.cs",
     "public static IReadOnlyDictionary<string, Theme> Themes",
     "\"ThemeManager.Themes\");",
     [("=> RenvoiUI.Executer(Application.Current?.Dispatcher,\n"
       "            () => { lock (_verrouThemes) return (IReadOnlyDictionary<string, Theme>)new Dictionary<string, Theme>(_themes, StringComparer.OrdinalIgnoreCase); },\n"
       "            new Dictionary<string, Theme>(StringComparer.OrdinalIgnoreCase),\n"
       "            \"ThemeManager.Themes\");",
       "=> ThemesCore();")],
     None,
     "RenvoiUI retiré : la console n'a pas de Dispatcher, la librairie "
     "exécute alors directement (branche Dispatcher null de RenvoiUI) ; "
     "ThemesCore (bloc texte) reproduit le lambda renvoyé mot pour mot "
     "(copie du registre sous verrou).", 4),
    ("methode", "ThemeManager.cs",
     "public static Theme? Current { get; private set; }",
     None, None, "verbatim.", 4),
    ("methode", "ThemeManager.cs",
     "public static string? CurrentName { get; private set; }",
     None, None, "verbatim.", 4),
    ("expression", "ThemeManager.cs",
     "public static event EventHandler<ThemeChangedEventArgs>? ThemeChanged;",
     None, None, "verbatim.", 4),
    ("expression", "ThemeManager.cs",
     "public static event EventHandler<ThemeChangingEventArgs>? ThemeChanging;",
     None, None, "verbatim.", 4),
    ("methode", "ThemeManager.cs",
     "private static void RegisterThemeCore(string name, Theme theme)",
     [("Theme scelle = AssainirEtSceller(theme);",
       "Theme scelle = theme; // console : scellage pinceaux WPF hors extraction")],
     None, "verbatim sauf scellage pinceaux WPF retiré en console.", 4),
    ("methode", "ThemeManager.cs",
     "private static bool UnregisterThemeCore(string name)",
     None, None, "verbatim.", 4),
    ("methode", "ThemeManager.cs",
     "private static Theme? CloneThemeCore(string name)",
     None, None, "verbatim.", 4),
    ("methode", "ThemeManager.cs",
     "private static bool ApplyThemeCore(string name, Point? waveOrigin = null)",
     [("private static bool ApplyThemeCore(string name, Point? waveOrigin = null)",
       "private static bool ApplyThemeCore(string name)"),
      ("return Apply(theme, NomCanonique(name), vetoable: true, waveOrigin);",
       "return Apply(theme, NomCanonique(name), vetoable: true);")],
     None, "verbatim sauf origine de vague WPF (Point) retirée en console.", 4),
    ("methode", "ThemeManager.cs",
     "private static void ApplyThemeCore(Theme theme, Point? waveOrigin = null)",
     [("private static void ApplyThemeCore(Theme theme, Point? waveOrigin = null)",
       "private static void ApplyThemeCore(Theme theme)"),
      ("Theme scelle = AssainirEtSceller(theme);",
       "Theme scelle = theme; // console : Theme chaînes, scellage pinceaux WPF hors extraction"),
      ("Apply(scelle, name ?? scelle.Name, vetoable: true, waveOrigin);",
       "Apply(scelle, name ?? scelle.Name, vetoable: true);")],
     None, "verbatim sauf Point/scellage pinceaux WPF retirés en console.", 4),
    ("methode", "ThemeManager.cs",
     "private static string NomCanonique(string name)",
     None, None, "verbatim (casse canonique du registre).", 4),
    ("expression", "ThemeManager.cs",
     "private static readonly object _verrouApply = new();",
     None, None, "verbatim (verrou de sérialisation des Apply).", 4),
    ("expression", "ThemeManager.cs",
     "private static bool _emissionEnCours;",
     None, None, "verbatim.", 4),
    ("expression", "ThemeManager.cs",
     "private static (Theme Theme, string? Nom)? _basculeEnCours;",
     None, None, "verbatim (bascule en cours THC-04).", 4),
    ("expression", "ThemeManager.cs",
     "private static readonly Queue<(Theme Theme, string? Nom, bool Vetoable, Point? Origine)> _fileReentrance = new();",
     [("Queue<(Theme Theme, string? Nom, bool Vetoable, Point? Origine)>",
       "Queue<(Theme Theme, string? Nom, bool Vetoable)>")],
     None, "verbatim sauf origine Point WPF retirée (file de réentrance).", 4),
    ("expression", "ThemeManager.cs",
     "private const int BorneReentrance = 100;",
     None, None, "verbatim (borne anti ping-pong).", 4),
    ("methode", "ThemeManager.cs",
     "private static System.Runtime.ExceptionServices.ExceptionDispatchInfo? EmettreThemeChanged(Theme? ancien, Theme theme, string? name)",
     None, None, "verbatim (émission isolée par handler).", 4),
    ("methode", "ThemeManager.cs",
     "private static (bool Annule, System.Runtime.ExceptionServices.ExceptionDispatchInfo? Erreur) EmettreThemeChanging(Theme? ancien, Theme theme, string? name)",
     None, None, "verbatim (émission isolée ThemeChanging).", 4),
    ("methode", "ThemeManager.cs",
     "private static bool Apply(Theme theme, string? name, bool vetoable, Point? waveOrigin = null)",
     [("private static bool Apply(Theme theme, string? name, bool vetoable, Point? waveOrigin = null)",
       "private static bool Apply(Theme theme, string? name, bool vetoable)"),
      ("_fileReentrance.Enqueue((theme, name, vetoable, waveOrigin));",
       "_fileReentrance.Enqueue((theme, name, vetoable));"),
      ("(Theme Theme, string? Nom, bool Vetoable, Point? Origine) courant = (theme, name, vetoable, waveOrigin);",
       "(Theme Theme, string? Nom, bool Vetoable) courant = (theme, name, vetoable);"),
      ("InstallerAvecTransition(courant.Theme, courant.Vetoable, courant.Origine, premier);\n", ""),
      ("(Theme Theme, string? Nom, bool Vetoable, Point? Origine) prochain = _fileReentrance.Dequeue();",
       "(Theme Theme, string? Nom, bool Vetoable) prochain = _fileReentrance.Dequeue();")],
     None,
     "branche sans Application de la librairie : l'appel "
     "d'installation du dictionnaire fusionné (WPF, "
     "InstallerRessources/PlanifierReessaiInstallation) est "
     "retiré, le reste (file de réentrance bornée, Current, "
     "CurrentName, émission isolée) est verbatim.", 4),
    ("methode", "ThemeManager.cs",
     "internal static byte CanalInterpole(byte depart, int delta, double progression)",
     [("internal static byte CanalInterpole", "public static byte CanalInterpole")],
     None,
     "canal RGB linéaire v0.2.2 (demande Samuel : répartition "
     "équitable) ; verbatim sauf visibilité, aucun type WPF.", 4),
    ("texte", "}\n"),
])


# ==================================================================
# 36. Fuzz (re-vérification adverse 2026-12-06, équipe 4) :
# gardes géométriques pures ciblées par le fuzz de poses —
# CoteSur (TextBoxCustom), RayonSur central + DimensionsDibPx
# (Securite.cs). Les tests TestsFuzz prouvent l'invariant
# « somme de deux côtés finie » (le débordement qui donnait
# +Infini à Measure) et l'absence de throw sur en-tête DIB
# hostile (hauteur int.MinValue).
# ==================================================================
travail("Fuzz.Extrait.cs", ["System"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class FuzzExtrait\n{\n"),
    ("expression", "TextBoxCustom.cs",
     "private static double CoteSur(double cote)",
     [("private static double CoteSur(double cote)",
       "public static double CoteSur(double cote)")],
     None,
     "côté de bordure sûr (fuzz équipe 4) : visibilité public ; "
     "corps inchangé (non fini/négatif -> 0, fini borné).", 4),
    ("expression", "Securite.cs",
     "private static double RayonSur(double rayon)",
     [("private static double RayonSur(double rayon)",
       "public static double RayonSur(double rayon)"),
      ("TailleLayoutMax", "BornesExtrait.TailleLayoutMax")],
     None,
     "rayon sûr central (fuzz équipe 4) : visibilité public ; "
     "TailleLayoutMax -> BornesExtrait (Lot2A.Extrait.cs). Les copies "
     "locales des contrôles sont harmonisées sur ce plafond "
     "(preuve par comptage + scénario FUZZ-02).", 4),
    ("methode", "Securite.cs",
     "internal static long DimensionsDibPx(byte[] octets)",
     [("internal static long DimensionsDibPx", "public static long DimensionsDibPx")],
     None, "verbatim sauf visibilité (pixels DIB, arithmétique long).", 4),
    ("texte", "}\n"),
])


# ==================================================================
# Génération
# ==================================================================

# ==================================================================
# Étalonnage machine (T3, 2026-12-06 soir ; modèle
# plafonds absolus, audit corrigé 2026-12-07) — logique
# pure du harnais (StressTest/Services/EtalonnageMachine.cs) :
# normalisation par unité, médiane, facteur diagnostic
# borné ancré sur les bruts du 2026-12-06 (3/7/18
# ms/unité), verdict Lent sous plafonds absolus, gardes
# de segment, fenêtre gel bornée, durée normalisée et
# alerte de régression. La mesure WPF (MesurerAsync)
# n'est pas extraite : seule l'arithmétique qui décide
# des verdicts est prouvée en console.
# ==================================================================
travail("Etalonnage.Extrait.cs", ["System", "System.Collections.Generic"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class EtalonnageExtrait\n{\n"),
    ("extrait", "StressTest/Services/EtalonnageMachine.cs",
     "internal const double ReferenceLayoutParUniteMs = 3.0;",
     "internal const double FacteurMax = 4.0;",
     [("internal const", "public const")], None,
     "constantes d'ancrage 2026-12-06 (3/7/18 ms/unité, bornes [0,5 ; 4,0]), verbatim sauf visibilité.", 4),
    ("extrait", "StressTest/Services/EtalonnageMachine.cs",
     "internal const double CibleRunMs = 200.0;",
     "internal const double CibleRunMs = 200.0;",
     [("internal const", "public const")], None,
     "cible de run ≥ 200 ms, verbatim sauf visibilité.", 4),
    ("expression", "StressTest/Services/EtalonnageMachine.cs",
     "internal static double NormaliserParUnite(double ecouleMs, long unites)",
     [("internal static double NormaliserParUnite", "public static double NormaliserParUnite")],
     None,
     "normalisation ms/unité, verbatim sauf visibilité.", 4),
    ("methode", "StressTest/Services/EtalonnageMachine.cs",
     "internal static double Mediane3(double a, double b, double c)",
     [("internal static double Mediane3", "public static double Mediane3")],
     None,
     "médiane de 3 runs, verbatim sauf visibilité.", 4),
    ("methode", "StressTest/Services/EtalonnageMachine.cs",
     "internal static double FacteurDepuisMesure(double mesureTotaleParUniteMs, double referenceTotaleParUniteMs)",
     [("internal static double FacteurDepuisMesure", "public static double FacteurDepuisMesure")],
     None,
     "facteur borné depuis un total, verbatim sauf visibilité.", 4),
    ("methode", "StressTest/Services/EtalonnageMachine.cs",
     "internal static double FacteurDepuisParUnite(double layoutMsParUnite, double allocationsMsParUnite, double collectionsMsParUnite)",
     [("internal static double FacteurDepuisParUnite", "public static double FacteurDepuisParUnite")],
     None,
     "facteur borné depuis les trois charges, verbatim sauf visibilité.", 4),
    ("extrait", "StressTest/Services/EtalonnageMachine.cs",
     "internal const long PlafondBaseDefautMs = 2000;",
     "internal const long PlafondBaseDefautMs = 2000;",
     [("internal const", "public const")], None,
     "base par défaut des plafonds (justification au-delà de 1,5×), verbatim sauf visibilité.", 4),
    ("expression", "StressTest/Services/EtalonnageMachine.cs",
     "internal static bool EstLent(long dureeMs, long plafondMs)",
     [("internal static bool EstLent", "public static bool EstLent")],
     None,
     "verdict Lent sous plafond absolu, verbatim sauf visibilité.", 4),
    ("expression", "StressTest/Services/EtalonnageMachine.cs",
     "internal static bool EstLentG1(long dureeJugeeMs, long plafondMs, long dureeNormaliseeMs, long seuilNormaliseMs)",
     [("internal static bool EstLentG1", "public static bool EstLentG1")],
     None,
     "garde G1 UIA-13 (jugée > plafond ET normalisée > seuil), verbatim sauf visibilité.", 4),
    ("expression", "StressTest/Services/EtalonnageMachine.cs",
     "internal static bool EstEpisodeMachineG1(long dureeJugeeMs, long plafondMs, long dureeNormaliseeMs, long seuilNormaliseMs)",
     [("internal static bool EstEpisodeMachineG1", "public static bool EstEpisodeMachineG1")],
     None,
     "épisode machine G1 (plafond dépassé, normalisée sous le seuil), verbatim sauf visibilité.", 4),
    ("expression", "StressTest/Services/EtalonnageMachine.cs",
     "internal static bool JustificationCoutDominantRequise(long plafondMs)",
     [("internal static bool JustificationCoutDominantRequise", "public static bool JustificationCoutDominantRequise")],
     None,
     "justification par coût dominant au-delà de 1,5× la base, verbatim sauf visibilité.", 4),
    ("expression", "StressTest/Services/EtalonnageMachine.cs",
     "internal static long DureeNormaliseeMs(long dureeMs, double facteur)",
     [("internal static long DureeNormaliseeMs", "public static long DureeNormaliseeMs")],
     None,
     "durée normalisée diagnostic (÷ facteur), verbatim sauf visibilité.", 4),
    ("expression", "StressTest/Services/EtalonnageMachine.cs",
     "internal static bool RegressionNormalisee(double dureeNormaliseeMs, double medianeSaineNormaliseeMs)",
     [("internal static bool RegressionNormalisee", "public static bool RegressionNormalisee")],
     None,
     "alerte de régression du comparatif (× 1,3), verbatim sauf visibilité.", 4),
    ("methode", "StressTest/Services/EtalonnageMachine.cs",
     "internal static (string Nom, long DureeMs, long PlafondMs)? EvaluerGardesSegments(",
     [("internal static", "public static")],
     None,
     "gardes de segment (Lent nommé par segment), verbatim sauf visibilité.", 4),
    ("methode", "StressTest/Services/EtalonnageMachine.cs",
     "internal static long FenetreSansProgressionMs(double facteur)",
     [("internal static long FenetreSansProgressionMs", "public static long FenetreSansProgressionMs")],
     None,
     "fenêtre gel bornée [1,0 ; 1,5], verbatim sauf visibilité.", 4),
    ("texte", "}\n"),
])


# ==================================================================
# ValidationState v61 — fonctions pures de ValidationHelper
# (Common.cs) : état effectif à deux sources, bornes de lignes,
# plafonds de texte, glyphe, hauteur réservée.
# ==================================================================
travail("Validation.Extrait.cs", ["System"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"),
    ("extrait_equilibre", "Common.cs", "public enum ValidationState",
     None, None,
     "verbatim (enum pur, aucun type WPF) : Normal/Error/Success.", 0),
    ("texte", "\n"),
    ("extrait_equilibre", "Common.cs", "public enum ValidationMessagePosition",
     None, None,
     "verbatim (enum pur) : Below/Above.", 0),
    ("texte", "\npublic static class ValidationExtrait\n{\n"),
    ("extrait", "Common.cs",
     "internal const int PlafondMessageAffiche = 1000;",
     "internal const int PlafondMessageUia = 4000;",
     [("internal const int PlafondMessageAffiche", "public const int PlafondMessageAffiche"),
      ("internal const int PlafondMessageUia", "public const int PlafondMessageUia")],
     None, "verbatim sauf visibilité (plafonds affichage 1 000 / UIA 4 000).", 4),
    ("expression", "Common.cs",
     "internal static int BornerLignes(int lignes)",
     [("internal static int BornerLignes", "public static int BornerLignes")],
     None, "verbatim sauf visibilité (borné [1,5]).", 4),
    ("methode", "Common.cs",
     "internal static (ValidationState? Effectif, string? MessageAffiche, string? MessageUia, bool EspaceArme) Calculer(",
     [("internal static (ValidationState? Effectif", "public static (ValidationState? Effectif")],
     None, "verbatim sauf visibilité (état effectif : Error interne gagne, "
     "Succès app seulement, null = éteint, espace armé par état ou règle interne affichée).", 4),
    ("expression", "Common.cs",
     "internal static string TexteAfficheValidation(string texte)",
     [("internal static string TexteAfficheValidation", "public static string TexteAfficheValidation")],
     None, "verbatim sauf visibilité (plafond affichage 1 000 + « … »).", 4),
    ("expression", "Common.cs",
     "internal static string TexteUiaValidation(string texte)",
     [("internal static string TexteUiaValidation", "public static string TexteUiaValidation")],
     None, "verbatim sauf visibilité (plafond HelpText 4 000 + « … »).", 4),
    ("methode", "Common.cs",
     "private static string BornerTexte(string texte, int plafond)",
     [("private static string BornerTexte", "public static string BornerTexte")],
     None, "verbatim sauf visibilité (coupe sans casser une paire de substitution).", 4),
    ("methode", "Common.cs",
     "internal static string GlypheValidation(ValidationState effectif, bool icone)",
     [("internal static string GlypheValidation", "public static string GlypheValidation")],
     None, "verbatim sauf visibilité (⚠ Error / ✓ Success / rien).", 4),
    ("methode", "Common.cs",
     "internal static double HauteurReservePure(double hauteurLigne, int lignes)",
     [("internal static double HauteurReservePure", "public static double HauteurReservePure")],
     None, "verbatim sauf visibilité (ligne × lignes, plafond entier, repli 16 px/ligne).", 4),
    ("texte", "}\n"),
])


# ==================================================================
# Découpage des grands tableaux Markdown (lot 274) — le
# planificateur pur de MarkdownRenderer.cs (aucun type WPF) :
# seuil 2 000 cellules par morceau, rangées réparties
# également. Extraction seule de ce fichier : les autres
# extractions ne sont pas régénérées par ce lot.
# ==================================================================
travail("DecoupageTableau.Extrait.cs", ["System", "System.Collections.Generic"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"),
    ("extrait_equilibre", "MarkdownRenderer.cs",
     "internal static class PlanDecoupageTableau",
     [("internal static class PlanDecoupageTableau",
       "public static class PlanDecoupageTableau"),
      ("internal const int CellulesMaxParMorceau",
       "public const int CellulesMaxParMorceau"),
      ("internal static List<int> RangeesParMorceau",
       "public static List<int> RangeesParMorceau")],
     None,
     "verbatim sauf visibilité (découpage grands tableaux lot 274, "
     "seuil 2000 cellules, preuve CHUNKS lot 272).", 0),
])


# ==================================================================
# Animations v0.2.4 (AnimatedText / AnimatedNumber / Magnetic /
# CursorSpotlight) — logique pure d'AnimationsAjouts.cs :
# découpage/mélange des unités de texte, format des nombres,
# cible magnétique, bornes spotlight, distance au périmètre
# (bordures illuminées), durée de transition. Aucun type WPF
# dans les corps extraits (Point/Rect -> paramètres primitifs).
# ==================================================================
travail("AnimationsAjouts.Extrait.cs",
        ["System", "System.Collections.Generic", "System.Globalization"], [
    ("texte", "namespace StressConsole.Extractions;\n\n"
              "public static class AnimationsAjoutsExtrait\n{\n"),
    ("methode", "AnimationsAjouts.cs",
     "private static List<string> DecouperUnites(string texte)",
     [("private static List<string> DecouperUnites",
       "public static List<string> DecouperUnites")],
     None,
     "verbatim sauf visibilité (paires de substitution et marques "
     "combinantes groupées).", 4),
    ("methode", "AnimationsAjouts.cs",
     "private static string MelangerUnites(",
     [("private static string MelangerUnites",
       "public static string MelangerUnites")],
     None,
     "verbatim sauf visibilité (résolution gauche -> droite, "
     "caractère de même famille).", 4),
    ("methode", "AnimationsAjouts.cs",
     "private static int Decimales(double valeur)",
     [("private static int Decimales", "public static int Decimales")],
     None,
     "verbatim sauf visibilité (décimales de la valeur, plafond 4 ; "
     "Compat.EstFini lié tel quel dans la console).", 4),
    ("methode", "AnimationsAjouts.cs",
     "private static string FormaterNombre(",
     [("private static string FormaterNombre(\n"
       "        FrameworkElement element, double valeur, double reference, double? autre = null)",
       "public static string FormaterNombre(\n"
       "        CultureInfo culture, double valeur, double reference, double? autre = null)"),
      ("CultureElement(element)", "culture")],
     None,
     "culture de l'élément -> paramètre CultureInfo ; corps inchangé "
     "(décimales de la référence, pas de -0).", 4),
    ("corps", "AnimationsAjouts.cs",
     "private static void MagnetiqueCible(",
     "    public static (double X, double Y) MagnetiqueCible(\n"
     "        double positionX, double positionY,\n"
     "        double largeur, double hauteur, double distance)",
     [("double w = Math.Max(1, element.ActualWidth);",
       "double w = Math.Max(1, largeur);"),
      ("double h = Math.Max(1, element.ActualHeight);",
       "double h = Math.Max(1, hauteur);"),
      ("double nx = Compat.Borner((position.X - w / 2) / (w / 2), -2, 2);",
       "double nx = Compat.Borner((positionX - w / 2) / (w / 2), -2, 2);"),
      ("double ny = Compat.Borner((position.Y - h / 2) / (h / 2), -2, 2);",
       "double ny = Compat.Borner((positionY - h / 2) / (h / 2), -2, 2);"),
      ("double distance = DistanceMagnetique(element);", ""),
      ("etat.CibleX = 0;\n            etat.CibleY = 0;\n            return;",
       "return (0, 0);"),
      ("etat.CibleX = nx * facteur;\n        etat.CibleY = ny * facteur;",
       "return (nx * facteur, ny * facteur);")],
     None,
     "cible magnétique : position/taille/distance -> paramètres "
     "primitifs, etat.CibleX/Y -> retour tuple ; calcul inchangé "
     "(direction normalisée, magnitude = distance)."),
    ("corps", "AnimationsAjouts.cs",
     "private static double RayonSpotlight(FrameworkElement element)",
     "    public static double RayonSpotlight(double brut)",
     [("double brut = GetSpotlightRadius(element);", "")],
     None,
     "lecture DP -> paramètre ; bornes inchangées (défaut 220 si "
     "non fini, plafond 2000)."),
    ("corps", "AnimationsAjouts.cs",
     "private static double OpaciteSpotlight(FrameworkElement element)",
     "    public static double OpaciteSpotlight(double brut)",
     [("double brut = GetSpotlightOpacity(element);", "")],
     None,
     "lecture DP -> paramètre ; bornes inchangées (défaut 0,18 si "
     "non fini, plafond 1)."),
    ("corps", "AnimationsAjouts.cs",
     "private static double DistancePerimetre(Point point, Rect rect)",
     "    public static double DistancePerimetre(\n"
     "        double pointX, double pointY,\n"
     "        double gauche, double haut, double droite, double bas)",
     [("double dxDehors = Math.Max(Math.Max(rect.Left - point.X, 0),\n"
       "            point.X - rect.Right);",
       "double dxDehors = Math.Max(Math.Max(gauche - pointX, 0),\n"
       "            pointX - droite);"),
      ("double dyDehors = Math.Max(Math.Max(rect.Top - point.Y, 0),\n"
       "            point.Y - rect.Bottom);",
       "double dyDehors = Math.Max(Math.Max(haut - pointY, 0),\n"
       "            pointY - bas);"),
      ("return Math.Min(\n"
       "            Math.Min(point.X - rect.Left, rect.Right - point.X),\n"
       "            Math.Min(point.Y - rect.Top, rect.Bottom - point.Y));",
       "return Math.Min(\n"
       "            Math.Min(pointX - gauche, droite - pointX),\n"
       "            Math.Min(pointY - haut, bas - pointY));")],
     None,
     "Point/Rect WPF -> paramètres primitifs ; calcul inchangé "
     "(0 sur le périmètre, croissante dedans comme dehors)."),
    ("corps", "AnimationsAjouts.cs",
     "private static double DureeTexteMs(FrameworkElement element)",
     "    public static double DureeTexteMs(double brut, double facteurNiveau)",
     [("double brut = GetAnimatedTextDuration(element);", ""),
      ("double facteur = AnimationManager.IntensityLevel switch\n"
       "        {\n"
       "            AnimationIntensityLevel.Subtil => 0.8,\n"
       "            AnimationIntensityLevel.Marquant => 1.25,\n"
       "            _ => 1.0\n"
       "        };",
       "double facteur = facteurNiveau;")],
     None,
     "lecture DP + niveau global -> paramètres ; bornes inchangées "
     "(défaut 450 si non fini, plafond 5000)."),
    # v0.2.5 : bornages Magnetic (distance absolue/NaN auto,
    # proximite defaut 56 bornee 400) et coins bornes du
    # halo/anneau (CornerRadius suivi) — logique pure.
    ("corps", "AnimationsAjouts.cs",
     "private static double DistanceMagnetique(FrameworkElement element)",
     "    public static double DistanceMagnetique(\n"
     "        double posee, double baseDistance, double brut)",
     [("double posee = GetMagneticDistance(element);", ""),
      ("double baseDistance = AnimationManager.IntensityLevel switch\n"
       "        {\n"
       "            AnimationIntensityLevel.Subtil => 8,\n"
       "            AnimationIntensityLevel.Marquant => 22,\n"
       "            _ => 14\n"
       "        };", ""),
      ("double brut = GetAnimationIntensity(element);", "")],
     None,
     "lectures DP + niveau global -> paramètres ; bornes "
     "inchangées (posée absolue 0..64, NaN/infini = auto "
     "base x intensité plafonné 44)."),
    ("corps", "AnimationsAjouts.cs",
     "private static double ProximiteMagnetique(FrameworkElement element)",
     "    public static double ProximiteMagnetique(double brut)",
     [("double brut = GetMagneticProximity(element);", "")],
     None,
     "lecture DP -> paramètre ; bornes inchangées (défaut 56 "
     "si non fini, 0..400, 0 = survol seul)."),
    ("corps", "Animations.cs",
     "private static CornerRadius CoinsBornes(CornerRadius coins,",
     "    public static (double TL, double TR, double BR, double BL) CoinsBornes(\n"
     "        double tl, double tr, double br, double bl,\n"
     "        double largeur, double hauteur, double delta = 0)",
     [("return new CornerRadius(BornerCoin(coins.TopLeft),\n"
       "            BornerCoin(coins.TopRight), BornerCoin(coins.BottomRight),\n"
       "            BornerCoin(coins.BottomLeft));",
       "return (BornerCoin(tl), BornerCoin(tr),\n"
       "            BornerCoin(br), BornerCoin(bl));")],
     None,
     "CornerRadius WPF -> 4 paramètres + retour tuple ; "
     "calcul inchangé (delta halo/anneau, jamais négatif, "
     "jamais plus que la moitié du petit côté, non fini = 0)."),
    ("texte", "}\n"),
])

def main() -> int:
    _exiger(MODELE.is_dir(), f"sources introuvables : {MODELE}")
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
        # Nullable : aucune directive, le réglage du projet décide
        # (enable sur net6/8/10, annotations sur net472/netcoreapp3.1).
        # Un #nullable enable inconditionnel écrasait ce réglage et
        # produisait une pluie de CS8600/8601/8602/8604 en net472, où la
        # BCL de référence n'est pas annotée (avertissements Samuel
        # 2026-12-21). Le suffixe .Extrait.cs plutôt que .g.cs évite le
        # traitement « code généré » du compilateur, qui exige une
        # directive explicite (CS8669 sans directive comme avec disable).
        # Aucun affaiblissement sur les cibles modernes, jugées au complet.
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
