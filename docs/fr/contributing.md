**[English](../contributing.md)** · Français

# Contribuer et guide du dépôt

Comment ce dépôt est organisé et comment vérifier un changement.

## Structure du dépôt

| Chemin | Rôle |
| --- | --- |
| `CustomObjectWPF/` | La librairie de contrôles WPF. |
| `CustomObject/` | La vitrine / application de démo en français. |
| `CustomObjectWPF.Design/` | Prise en charge du design-time de Visual Studio. |
| `StressTest/` | Harnais de stress et de régression Windows. |
| `TestApp/` | Application de test manuelle supplémentaire. |
| `docs/` | Documentation utilisateur. |

## Compilation

Ouvrir `CustomObject.slnx` dans Visual Studio 2022, ou compiler la librairie avec le SDK .NET sur Windows :

```powershell
dotnet build CustomObjectWPF/CustomObjectWPF.csproj
```

La librairie cible à la fois `net472`, `netcoreapp3.1`, `net6.0-windows`, `net8.0-windows` et `net10.0-windows` (cinq assets, toutes les versions WPF).

## Avant de proposer un changement

1. Garder l'API publique explicite : préférer une propriété ou un mécanisme plutôt qu'imposer un comportement.
2. Mettre à jour la vitrine quand une propriété ou un comportement change.
3. Mettre à jour la page correspondante sous `docs/`.
4. Exécuter les scénarios StressTest pertinents sur Windows pour les changements visuels ou d'interaction.
5. Garder les étiquettes de version et les journaux à jour.

## Règles de documentation

- Le `README.md` racine reste court : but, démarrage rapide, fonctionnalités principales et liens.
- Le matériel de référence détaillé appartient à `docs/`.
- Un contrôle, une page sous `docs/controls/`.
- Les exemples doivent nommer de vraies propriétés et compiler contre l'API actuelle.

---

[← Index de la documentation](README.md) · [README du projet](../../README.fr.md)
