# Mini-apps fumée par cible .NET

Cinq petites applications séparées, une par cible de la librairie, pour
prouver que CustomObjectWPF **démarre, rend et réagit** sur chaque
runtime — pas seulement qu'elle compile.

| Projet | Cible exacte | Runtime à installer pour la lancer |
| --- | --- | --- |
| `Net472/MiniAppNet472.csproj` | `net472` | .NET Framework 4.7.2, 4.8 ou 4.8.1 |
| `NetCore31/MiniAppNetCore31.csproj` | `netcoreapp3.1-windows` | .NET Core 3.1 (Desktop) |
| `Net6/MiniAppNet6.csproj` | `net6.0-windows` | .NET 6 (Desktop) |
| `Net8/MiniAppNet8.csproj` | `net8.0-windows` | .NET 8 (Desktop) |
| `Net10/MiniAppNet10.csproj` | `net10.0-windows` | .NET 10 (Desktop) |

## Lancer une mini-app

Dans Visual Studio : clic droit sur le projet voulu dans le dossier
**MiniApps** de la solution, « Définir comme projet de démarrage »,
puis F5. Ou en ligne de commande, depuis la racine du repo :

```powershell
dotnet run --project MiniApps/Net472/MiniAppNet472.csproj
```

(remplacer `Net472` par la cible voulue). Le runtime visé doit être
installé : sans lui, l'app ne démarre pas, et c'est exactement ce que
la passe doit constater cible par cible.

## Ce que la fenêtre prouve

Le badge en haut de la fenêtre affiche :

1. **Cible** : le TargetFramework exact du projet lancé ;
2. **Runtime réel** : le runtime qui exécute le processus
   (`RuntimeInformation.FrameworkDescription`) — c'est lui qui prouve
   Framework / Core 3.1 / net6, pas le nom du projet ;
3. **Librairie chargée** : nom, version et asset
   (`TargetFrameworkAttribute`) de la DLL CustomObjectWPF réellement
   consommée.

En dessous : bouton avec badge et compteur de clics, champ texte,
case à cocher, liste déroulante, curseur, barre de progression,
champ numérique, un bouton qui bascule le thème Dark / Light
(`ThemeManager.ApplyTheme`), un bouton Toast et un bouton
DataHelper JSON (écriture puis relecture affichée). Une section
« Animations (opt-in) — à jouer » prouve aussi le moteur
d'animations sur le runtime lancé : bouton Scale au survol /
Ripple au clic / Ring au focus (chaque clic cycle un AnimatedText
nommant la cible et un AnimatedNumber), bouton Magnetic, zone
CursorSpotlight avec bouton Lift + RippleOut + Glow, et entrée
FadeUp rejouable. Si tout
s'affiche, que le compteur monte, que le thème bascule, que le
Toast paraît et que la valeur DataHelper se relit, la cible est
prouvée.

## Comment c'est construit

- **Une seule source partagée** : `Shared/App.xaml`,
  `Shared/MainWindow.xaml` et leurs code-behind, liés dans les cinq
  projets fins. Un correctif se fait à un seul endroit.
- Le code partagé est écrit en **C# 7.3**, sans Nullable ni implicit
  usings (imposé par `LangVersion` dans chaque csproj) : le plus petit
  dénominateur commun des cinq cibles. Aucun `sys:String` en XAML
  (l'assembly de `String` change selon la cible).
- Chaque projet référence la librairie comme la vitrine : référence de
  projet par défaut, package NuGet local si
  `UseCustomObjectPackage=true` (voir `Directory.Build.props`).
- **Ne jamais retargeter la vitrine** (`CustomObject`, net10) vers une
  autre cible pour tester : son code utilise Nullable, `record struct`
  et `double.TryParse` à 3 arguments, qui ne compilent pas en net472,
  netcoreapp3.1 ni net6. C'est pour ça que ces mini-apps existent.
- La mini-app net10 existe en plus de la vitrine pour que la passe
  soit la même petite surface sur les cinq cibles ; la vitrine reste
  la vitrine complète des propriétés.
