#!/usr/bin/env python3
"""Fusionne les journaux des shards StressTest en un bilan global complet.

Garde anti-affaiblissement (règle Samuel 2026-12-07 : corriger les bugs,
jamais toucher aux tests pour les faire passer) : la fusion ÉCHOUE
(code 1, IDs nommés) si un scénario du registre n'a pas exactement un
verdict. Un scénario ne peut donc pas disparaître en silence dans un
shard — ni par un fichier de shard fautif, ni par un job mort.

Vérifications :
  1. chaque journal de shard annonce le même total au registre ;
  2. le bilan de chaque shard couvre exactement son fichier de shard ;
  3. l'union des verdicts = le total au registre, sans doublon ni trou.

Usage :
    python3 fusionner-bilans.py --journaux <dossier> --shards StressTest/shards \
        --sortie stress-journal-fusion.txt

Le journal fusionné contient le bilan global, la liste des non-OK, puis
chaque journal de shard en entier : rien n'est résumé ni perdu.
"""
import argparse
import re
import sys
from collections import Counter
from pathlib import Path

RE_REGISTRE = re.compile(r"(\d+) scénario\(s\) au registre")
RE_VERDICT = re.compile(r"--- ([A-Z][A-Z0-9]*-\d+) : (.+?) \((\d+) ms\)")
RE_BILAN_SHARD = re.compile(r"=== Bilan \((\d+) scénario\(s\)\)")
RE_PUSH = re.compile(r"=== Push (\d+) · journal StressTest ===")


def statut_normalise(brut: str) -> str:
    b = brut.upper()
    if "CRASH" in b:
        return "Crash"
    if "GEL" in b:
        return "Gel"
    if "ANOMALIE" in b:
        return "Anomalie"
    if "LENT" in b:
        return "Lent"
    if "OK" in b:
        return "OK"
    return brut.strip()


def lire_ids_shard(chemin: Path):
    ids = []
    for ligne in chemin.read_text(encoding="utf-8-sig").splitlines():
        ligne = ligne.strip()
        if ligne and not ligne.startswith("#"):
            ids.append(ligne)
    return ids


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--journaux", required=True,
                    help="dossier contenant stress-journal-shard-*.txt")
    ap.add_argument("--shards", required=True,
                    help="dossier contenant shard-*.txt")
    ap.add_argument("--sortie", required=True)
    ap.add_argument("--exclusions", default=None,
                    help="fichier d'IDs mis de côté (verdict attendu « mis de côté », pas un trou) ; "
                         "à défaut, StressTest/exclusions.txt (à côté du dossier des shards) "
                         "est lu s'il existe — le workflow n'a pas à passer l'argument "
                         "(run 16 : l'argument manquant comptait 0 exclusion, fusion rouge)")
    args = ap.parse_args()

    chemin_exclusions = args.exclusions
    if chemin_exclusions is None:
        candidat = Path(args.shards).parent / "exclusions.txt"
        if candidat.is_file():
            chemin_exclusions = str(candidat)

    exclusions = []
    if chemin_exclusions:
        for ligne in Path(chemin_exclusions).read_text(encoding="utf-8-sig").splitlines():
            ligne = ligne.strip()
            if ligne and not ligne.startswith("#"):
                exclusions.append(ligne)

    dossier_j = Path(args.journaux)
    dossier_s = Path(args.shards)
    fichiers_shards = sorted(dossier_s.glob("shard-*.txt"))
    if not fichiers_shards:
        sys.exit(f"Aucun fichier shard-*.txt dans {dossier_s}")

    erreurs = []
    verdicts = {}          # id -> (statut, duree_ms, shard)
    totaux_registre = set()
    journaux = {}          # shard -> texte
    pushs = {}             # shard -> numéro de push du marqueur d'en-tête
    ids_par_shard = {}     # shard -> ids du fichier de shard

    for fichier_shard in fichiers_shards:
        nom = fichier_shard.stem  # shard-1
        ids_attendus = lire_ids_shard(fichier_shard)
        ids_par_shard[nom] = ids_attendus
        chemin_journal = dossier_j / f"stress-journal-{nom}.txt"
        if not chemin_journal.exists():
            erreurs.append(f"{nom} : journal absent ({chemin_journal.name}) — "
                           f"{len(ids_attendus)} verdicts manquants")
            continue
        texte = chemin_journal.read_text(encoding="utf-8-sig", errors="replace")
        journaux[nom] = texte

        m = RE_PUSH.search(texte)
        if m:
            pushs[nom] = int(m.group(1))
        else:
            erreurs.append(f"{nom} : marqueur de push absent du journal "
                           f"(en-tête tronqué ou journal d'un code antérieur au marqueur)")

        m = RE_REGISTRE.search(texte)
        if m:
            totaux_registre.add(int(m.group(1)))
        else:
            erreurs.append(f"{nom} : total au registre introuvable dans le journal")

        m = RE_BILAN_SHARD.search(texte)
        if not m:
            erreurs.append(f"{nom} : bilan de shard absent (run interrompu ?)")
        elif int(m.group(1)) != len(ids_attendus):
            erreurs.append(f"{nom} : bilan sur {m.group(1)} scénarios, "
                           f"fichier de shard en compte {len(ids_attendus)}")

        trouves = {}
        for mv in RE_VERDICT.finditer(texte):
            trouves[mv.group(1)] = (statut_normalise(mv.group(2)),
                                    int(mv.group(3)))
        for ident in ids_attendus:
            if ident not in trouves:
                erreurs.append(f"{nom} : verdict manquant pour {ident}")
            elif ident in verdicts:
                erreurs.append(f"{ident} : verdict en double "
                               f"({verdicts[ident][2]} et {nom})")
            else:
                verdicts[ident] = (trouves[ident][0], trouves[ident][1], nom)
        for ident in trouves:
            if ident not in ids_attendus:
                erreurs.append(f"{nom} : verdict hors shard pour {ident}")

    pushs_distincts = sorted(set(pushs.values()))
    if len(pushs_distincts) > 1:
        erreurs.append(f"marqueurs de push incohérents entre shards : "
                       f"{pushs} — shards de pushes différents fusionnés")

    if len(totaux_registre) != 1:
        erreurs.append(f"totaux au registre incohérents entre shards : "
                       f"{sorted(totaux_registre)}")
        total_registre = None
    else:
        total_registre = totaux_registre.pop()
        attendus = total_registre - len(exclusions)
        if len(verdicts) != attendus:
            erreurs.append(f"union des verdicts : {len(verdicts)}, "
                           f"attendus {attendus} (registre {total_registre} "
                           f"moins {len(exclusions)} mis de côté)")
        for ident in exclusions:
            if ident in verdicts:
                erreurs.append(f"{ident} : mis de côté mais verdict présent "
                               f"({verdicts[ident][2]}) — exclusion non appliquée")
            # Le harnais ne connaît pas le fichier d'exclusions : il
            # n'imprime aucune ligne « MIS DE CÔTÉ » dans les journaux
            # de shard (prouvé au run 16). La garde vérifie donc la
            # source de vérité du découpage : un ID mis de côté ne
            # doit figurer dans aucun fichier de shard. La ligne
            # « MIS DE CÔTÉ » est imprimée par le bilan fusionné
            # ci-dessous, à chaque run.
            for nom, ids_shard in ids_par_shard.items():
                if ident in ids_shard:
                    erreurs.append(f"{ident} : mis de côté mais présent dans "
                                   f"{nom}.txt — exclusion non appliquée au découpage")
                    break

    compte = Counter(v[0] for v in verdicts.values())
    ordre_statuts = ["OK", "Crash", "Gel", "Lent", "Anomalie"]
    bilan = " · ".join(f"{s} : {compte[s]}" for s in ordre_statuts if compte[s])
    extras = [s for s in compte if s not in ordre_statuts]
    if extras:
        bilan += " · " + " · ".join(f"{s} : {compte[s]}" for s in sorted(extras))

    non_ok = sorted((i, v) for i, v in verdicts.items() if v[0] != "OK")

    sortie = Path(args.sortie)
    with sortie.open("w", encoding="utf-8") as f:
        f.write("=== Journal StressTest fusionné (shards parallèles) ===\n")
        if len(pushs_distincts) == 1 and len(pushs) == len(fichiers_shards):
            f.write(f"=== Push {pushs_distincts[0]} · journal StressTest ===\n")
        elif len(pushs_distincts) > 1:
            f.write(f"=== Push incohérent entre shards : {pushs} ===\n")
        else:
            f.write(f"=== Push non confirmé sur tous les shards : {pushs} ===\n")
        f.write(f"Shards : {len(fichiers_shards)} · "
                f"Registre : {total_registre} scénario(s) · "
                f"Verdicts fusionnés : {len(verdicts)}\n")
        f.write(f"=== Bilan fusionné ({len(verdicts)} scénario(s)) : {bilan} ===\n")
        for ident in exclusions:
            f.write(f"{ident} : MIS DE CÔTÉ (décision Samuel 2026-12-07, réintégration avant la porte finale)\n")
        if exclusions:
            f.write(f"Exécutés : {len(verdicts)}/{total_registre} (mis de côté : {', '.join(exclusions)})\n")
        if erreurs:
            f.write("\n⛔ FUSION INCOMPLÈTE — le bilan ci-dessus ne couvre pas "
                    "tout le registre :\n")
            for e in erreurs:
                f.write(f"  - {e}\n")
        f.write(f"\nNon-OK ({len(non_ok)}) :\n")
        for ident, (statut, duree, shard) in non_ok:
            f.write(f"  {ident} : {statut} ({duree} ms, {shard})\n")
        for nom in sorted(journaux):
            f.write(f"\n===== {nom} =====\n")
            f.write(journaux[nom])
            if not journaux[nom].endswith("\n"):
                f.write("\n")

    print(f"=== Bilan fusionné ({len(verdicts)} scénario(s)) : {bilan} ===")
    print(f"Journal fusionné : {sortie}")
    if erreurs:
        print("⛔ FUSION INCOMPLÈTE :", file=sys.stderr)
        for e in erreurs:
            print(f"  - {e}", file=sys.stderr)
        sys.exit(1)
    if exclusions:
        print(f"Fusion complète : {len(verdicts)} verdicts + {len(exclusions)} mis de côté nommé(s) = registre {total_registre}.")
    else:
        print("Fusion complète : chaque scénario du registre a exactement un verdict.")


if __name__ == "__main__":
    main()
