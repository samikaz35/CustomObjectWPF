#!/usr/bin/env python3
"""Génère les fichiers de shards StressTest depuis un journal de run complet.

Principe : aucun scénario n'est retiré ni affaibli. Les 303 scénarios sont
répartis sur N processus parallèles (jobs GitHub Actions), chacun roulant
son sous-ensemble dans l'ordre du registre. L'équilibrage est un bin-packing
glouton (plus long d'abord) sur les durées mesurées du journal fourni :
le chemin critique devient le scénario le plus long (HORM-11), pas la somme.

Usage :
    python3 generer-shards.py <journal.txt> [--shards 4] [--sortie StressTest/shards]

À relancer après chaque run complet (ou fusionné) quand les durées bougent
beaucoup (ex. après la fermeture des GELs TXT-05/TXT-08/VAL-12, qui valent
~363 s d'attentes de timeout au run 12).
"""
import argparse
import re
import sys
from pathlib import Path

RE_DEPART = re.compile(r"▶ ([A-Z][A-Z0-9]*-\d+) —")
RE_VERDICT = re.compile(r"--- ([A-Z][A-Z0-9]*-\d+) : (.+?) \((\d+) ms\)")


def lire_journal(chemin: Path):
    texte = chemin.read_text(encoding="utf-8-sig", errors="replace")
    ordre = []
    for m in RE_DEPART.finditer(texte):
        if m.group(1) not in ordre:
            ordre.append(m.group(1))
    durees = {}
    for m in RE_VERDICT.finditer(texte):
        durees[m.group(1)] = int(m.group(3))
    manquants = [i for i in ordre if i not in durees]
    if manquants:
        sys.exit(f"Journal incomplet : verdicts manquants pour {manquants[:10]}")
    return ordre, durees


def repartir(ordre, durees, nb_shards):
    shards = [[] for _ in range(nb_shards)]
    totaux = [0] * nb_shards
    for ident in sorted(ordre, key=lambda i: -durees[i]):
        cible = min(range(nb_shards), key=lambda k: totaux[k])
        shards[cible].append(ident)
        totaux[cible] += durees[ident]
    rang = {ident: i for i, ident in enumerate(ordre)}
    for s in shards:
        s.sort(key=lambda i: rang[i])  # ordre du registre dans chaque shard
    return shards, totaux


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("journal")
    ap.add_argument("--shards", type=int, default=4)
    ap.add_argument("--sortie", default="StressTest/shards")
    ap.add_argument("--exclusions", default=None,
                    help="fichier d'IDs mis de côté (exclus des shards, nommés en tête)")
    args = ap.parse_args()

    ordre, durees = lire_journal(Path(args.journal))
    exclusions = []
    if args.exclusions:
        for ligne in Path(args.exclusions).read_text(encoding="utf-8-sig").splitlines():
            ligne = ligne.strip()
            if ligne and not ligne.startswith("#"):
                exclusions.append(ligne)
        ordre = [i for i in ordre if i not in exclusions]
    shards, totaux = repartir(ordre, durees, args.shards)
    sortie = Path(args.sortie)
    sortie.mkdir(parents=True, exist_ok=True)

    total = sum(durees.values())
    print(f"{len(ordre)} scénarios, {total/1000:.1f} s de verdicts au total")
    for k, (s, t) in enumerate(zip(shards, totaux), start=1):
        fichier = sortie / f"shard-{k}.txt"
        lignes = [
            f"# Shard {k}/{args.shards} — {len(s)} scénarios, "
            f"~{t/1000:.0f} s attendues (durées du journal {Path(args.journal).name})",
            "# Généré par generer-shards.py — ne pas éditer à la main.",
            "# Un ID par ligne ; l'ordre d'exécution suit le registre.",
        ] + s
        fichier.write_text("\n".join(lignes) + "\n", encoding="utf-8")
        plus_long = max(s, key=lambda i: durees[i])
        print(f"  shard-{k} : {len(s):3d} scénarios, ~{t/1000:6.1f} s "
              f"(plus long : {plus_long} {durees[plus_long]/1000:.1f} s) -> {fichier}")
    print(f"Chemin critique estimé : ~{max(totaux)/1000:.1f} s de harnais "
          f"(+ démarrage/étalonnage ~15 s, + build/merge côté workflow)")


if __name__ == "__main__":
    main()
