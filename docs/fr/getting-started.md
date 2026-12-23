**[English](../getting-started.md)** · Français

# Démarrage

Installer CustomObjectWPF depuis les sources, ajouter un premier contrôle et lancer la vitrine.

<a id="using-it-2-steps"></a>
## Utilisation (2 étapes)

**1.** Référencer le projet `CustomObjectWPF` dans votre projet : clic droit sur votre projet → **Ajouter** → **Référence de projet** → cocher `CustomObjectWPF`. Ou ajouter ceci dans votre `.csproj` :

```xml
<ItemGroup>
  <ProjectReference Include="..\CustomObjectWPF\CustomObjectWPF.csproj" />
</ItemGroup>
```

**2.** Utiliser un contrôle directement dans votre XAML :

```xml
<PasswordRevealCustom Width="320" Height="42"
                      CornerRadius="10" Watermark="Mot de passe" />
```

C'est tout — juste la référence. **La liaison XAML est automatique**, que vous référenciez le projet ou installiez le paquet NuGet :

- **Aucune déclaration `xmlns` supplémentaire et aucun préfixe requis.** La librairie associe son espace de noms `CustomObjectWPF.Model` à l'espace de noms de présentation WPF par défaut avec `XmlnsDefinition`, celui que chaque fichier XAML déclare déjà, donc `<ButtonCustom />` se résout tel quel.
- **Aucun `ResourceDictionary` à fusionner dans `App.xaml`.** WPF charge les modèles de contrôle par défaut depuis l'assembly de la librairie elle-même (`ThemeInfo` pointant sur `Themes/Generic.xaml`, qui fusionne un dictionnaire de modèles par contrôle).
- Les seules entrées `App.xaml` que vous pouvez encore ajouter sont les dix pinceaux de thème, et uniquement pour que le designer de Visual Studio puisse résoudre des clés comme `{DynamicResource ThemeBackground}` avant que `ThemeManager.ApplyTheme` ne s'exécute — voir [Thèmes](themes.md). Les contrôles s'affichent sans eux.

Vous préférez un préfixe explicite ? Le préfixe optionnel `co:` est intégré (`XmlnsPrefix` sur `urn:customobjectwpf`) :

```xml
<Window xmlns:co="urn:customobjectwpf">
    <co:PasswordRevealCustom Watermark="Mot de passe" Width="320" Height="42" />
</Window>
```

L'empaquetage NuGet est préparé pour `1.0.0-beta.1`, mais cette documentation ne prétend pas que ce paquet est publié ; la liaison automatique ci-dessus s'appliquera de la même façon au paquet une fois qu'il le sera.

### Nouvelle Window, `xmlns` absent et boîte à outils

Créer une nouvelle Window n'ajoute **aucun** `xmlns` de librairie — le gabarit de Visual Studio n'écrit que les déclarations WPF standard (présentation, `x`, et habituellement `d`/`mc`/`local`). C'est normal, et c'est suffisant : la déclaration de présentation déjà dans le fichier est celle dans laquelle la librairie mappe ses contrôles, donc `<ButtonCustom />` se résout sans préfixe et sans déclaration supplémentaire. La seule condition est la référence elle-même : le projet doit référencer la librairie (référence de projet, buildée une fois, ou paquet NuGet installé). Sans cette référence, ni la forme sans préfixe ni `co:` ne se résolvent — ajoutez d'abord la référence, rebuildez, puis rouvrez le designer XAML. Si vous voulez le préfixe `co:`, écrivez vous-même `xmlns:co="urn:customobjectwpf"` sur l'élément racine ; rien ne l'ajoute à la création du fichier.

La **boîte à outils** suit la même logique :

- **Paquet NuGet (le chemin boîte à outils supporté, prouvé le 2026-12-21 dans MesFilms, l'application consommatrice de l'auteur) :** le paquet livre `tools/VisualStudioToolsManifest.xml`, le mécanisme par lequel Visual Studio sait afficher les 31 contrôles dans un onglet **CustomObjectWPF** de la boîte à outils une fois le paquet installé et un designer XAML ouvert. Les métadonnées design-time derrière cet onglet (taille au dépôt, contenu d'exemple, catégorie) sont livrées comme `CustomObjectWPF.DesignTools.dll` dans `lib/<tfm>/Design/` ; ce n'est jamais une référence de compilation et elle n'est jamais copiée dans votre sortie. Pour tester le paquet bêta local de ce dépôt : empaqueter la librairie (clic droit sur le projet `CustomObjectWPF` → **Compresser**, ou `dotnet pack`) dépose le `.nupkg` directement dans la source locale `nuget-local/` ; dans **Gérer les packages NuGet**, cochez **Inclure les versions préliminaires** ou le paquet `1.0.0-beta.1` reste caché, et pour retester un paquet reconstruit à version identique, supprimez d'abord `%userprofile%\.nuget\packages\customobjectwpf`, sinon Visual Studio continue de servir la copie en cache.
- **Référence de projet (comme la vitrine de ce dépôt reste, exprès) :** Visual Studio est censé scanner le projet référencé et peupler la boîte à outils après un build réussi, à condition que **Outils → Options → Concepteur XAML → Général → Remplir automatiquement les éléments de la boîte à outils** soit coché — mais ce peuplement automatique est un confort de Visual Studio, pas un contrat de la librairie, et il n'a pas peuplé dans la vitrine de l'auteur le 2026-12-21 malgré un build vert. Ne passez pas la vitrine (ni votre boucle de développement) en paquet juste pour la boîte à outils : chaque modification de la librairie exigerait alors un réempaquetage, un vidage de cache et une réinstallation avant d'être visible. Développez en référence de projet, tapez les contrôles ou copiez-les depuis la vitrine, et validez la boîte à outils par un consommateur en mode paquet (MesFilms ici), une fois par version. À noter : **Choisir les éléments de boîte à outils → Parcourir** ne peut pas énumérer une DLL .NET moderne (`net6.0-windows` et plus) : Visual Studio refuse avec « cible une plateforme dont les éléments de boîte à outils ne peuvent pas être énumérés dynamiquement » — ce message est normal et c'est exactement pour ça que le manifeste du paquet existe ; ne pointez pas non plus la DLL `net472`, les éléments seraient incompatibles dans un projet moderne. Les mêmes métadonnées design-time s'appliquent quand `CustomObjectWPF.DesignTools.dll` se trouve à côté de la DLL de librairie référencée — builder le projet `CustomObjectWPF.Design` la copie dans les dossiers de sortie de la librairie exactement pour ça. Dans la solution de ce dépôt, la vitrine déclare une dépendance de build vers le projet Design, donc builder la vitrine build Design d'abord ; hors de cette solution, rebuildez toute la solution (ou le projet Design) au moins une fois. Si Visual Studio a chargé la DLL design-time dans le designer, la copie renomme l'ancien fichier au lieu de l'écraser (un fichier chargé ne peut pas être écrasé, MSB3027), donc un rebuild designer ouvert n'échoue plus ; les nouvelles métadonnées s'appliquent au prochain démarrage de Visual Studio.
- **Rien n'apparaît ?** Vérifiez, dans l'ordre : la référence/le paquet est bien dans le projet, toute la solution build sans erreur (un build en échec veut dire aucun scan de boîte à outils), l'option « Remplir automatiquement » ci-dessus est cochée, un fichier XAML est ouvert dans le designer (pas seulement l'éditeur de code), et la boîte de recherche de la boîte à outils est vide — cherchez `ButtonCustom`. Toujours rien : clic droit sur la boîte à outils → **Réinitialiser la boîte à outils**, fermez et rouvrez le designer ; si un cache périmé est suspecté après un crash de Visual Studio, fermez Visual Studio et supprimez le dossier `.vs` de la solution avant de rebuilder. Déposer un contrôle de la boîte à outils fonctionne même si la nouvelle Window n’avait aucun `xmlns` de librairie (confirmé par l’auteur le 2026-12-22 : « quand on place des blocs de la boîte à outils ça fonctionne quand même ») — Visual Studio écrit l’élément au moment du dépôt, et un éventuel `xmlns` ajouté apparaît à ce moment-là, pas à la création de la Window vide. Taper `<ButtonCustom />` à la main fonctionne tout aussi bien.

## Un exemple complet (fenêtre de connexion)

Remarquez que la fenêtre ne déclare que les espaces de noms WPF standard — aucun `xmlns` de librairie, aucun dictionnaire fusionné :

```xml
<Window x:Class="MonApp.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Connexion" Width="400" Height="300">
    <StackPanel Margin="24" VerticalAlignment="Center">
        <TextBoxCustom Watermark="Nom d'utilisateur"
                       Height="42" FontSize="16" Margin="0,0,0,12" />
        <PasswordRevealCustom Watermark="Mot de passe"
                              Height="42" FontSize="16" Margin="0,0,0,16" />
        <ButtonCustom Content="Se connecter" Height="42" FontSize="16"
                      CornerRadius="10" />
    </StackPanel>
</Window>
```

---

## La vitrine (démo)

Le projet `Vitrine/` montre **tous les contrôles** avec navigation : **une page par contrôle, un exemple par propriété**, avec des cas d'utilisation concrets (quantité, note sur 10, prix, courriel, téléphone...). Les groupes de la barre latérale sont des sections repliables (`ExpanderCustom`, dépliées par défaut — nouveau en v54) : cliquer sur l'en-tête d'un groupe pour le replier ; pendant une recherche, les groupes contenant des résultats se déplient automatiquement et vos replis reviennent quand la recherche est effacée.

Pour la lancer :

- Ouvrir `CustomObject.slnx` dans Visual Studio 2022 (la solution : vitrine + librairie), puis **F5** (ou `dotnet run`).
- La barre de recherche en haut de la barre latérale filtre la liste des contrôles (tapez « pass » : seuls les mots de passe restent).
- Cliquer sur un contrôle dans la liste (ou sur une carte d'accueil) : sa page s'affiche.
- Le sélecteur de thème est un `ComboBoxCustom` dans la barre latérale avec les neuf thèmes intégrés ; tout le thème de l'application passe par `ThemeManager` (les pinceaux de thème dans `Application.Resources`).
- La vitrine est en français seulement depuis la v59 (son mode anglais et `LanguageManager` ont été retirés ; la librairie est la partie publique, la vitrine est le banc d'essai de l'auteur). Les contrôles ayant leurs propres textes se localisent eux-mêmes : `RichTextBoxCustom` (info-bulles de la barre d'outils, compteurs de la barre d'état, correcteur orthographique), `FilePickerCustom` (bouton, textes des dialogues) et, depuis la v57, `ColorPickerCustom` (bouton « No color », Copy/Copied, lettres des curseurs) suivent `UiLanguage` (ou le `Language` hérité), avec des textes en français, anglais, allemand et espagnol intégrés aux contrôles, et toute autre langue retombe sur l'anglais pour les textes. Les valeurs de données, les noms de villes et les noms de gestionnaires restent en français dans les deux langues (comme décidé pour la v50) ; l'historique des événements (un toast qui vient d'être fermé, un résultat de recherche…) garde la langue du moment et bascule au prochain événement.
- **Au bas de chaque page, un bloc « Code à copier-coller »** : le XAML complet du contrôle, avec toutes ses propriétés (valeurs d'exemple = les valeurs par défaut). Vous sélectionnez, copiez, collez dans votre XAML — aucun `xmlns` à ajouter, la liaison est automatique (voir ci-dessus).
- Les cartes d'exemple sont **sombres** (le décor de la vitrine) : les contrôles y montrent leurs vraies valeurs par défaut (fond blanc, texte noir). Chaque exemple ne change que la propriété qu'il montre — le reste est la valeur par défaut.

La vitrine est habillée en sombre (c'est son décor), mais **l'apparence par défaut de la librairie n'a pas changé** : fond blanc classique, texte noir, lisible sur un thème blanc.

---

<a id="prerequisites"></a>
## Prérequis

- Windows avec prise en charge de WPF.
- Toute cible WPF : .NET Framework 4.7.2/4.8/4.8.1 (asset `net472`), .NET Core 3.0/3.1 ou .NET 5 (asset `netcoreapp3.1`), .NET 6/7, 8/9 ou 10 (assets `net6.0-windows` / `net8.0-windows` / `net10.0-windows`). NuGet choisit l’asset compatible le plus proche ; une référence de projet multi-cible les cinq mêmes.
- Dégradations des anciennes cibles, honnêtement : les notifications lecteur d’écran (`RaiseNotificationEvent`) n’existent pas avant .NET 6, Toast retombe donc sur un changement de région live en Framework/Core 3.1 ; les annonces « élément 3 sur 10 » sont absentes en Framework ; tout le reste, thèmes, animations, validation, texte riche, se comporte pareil.
- Consommateurs .NET Framework : les dépendances JSON (`System.Text.Json` et compagnie) arrivent comme dépendances NuGet. Les applications SDK-style reçoivent les redirections de liaison générées automatiquement ; les hôtes plug-in ou projets old-style `packages.config` doivent ajouter les redirections dans le `app.config` de l’hôte. Si les assemblies JSON manquent, la lecture legacy de `Data` fonctionne quand même et seule l’écriture JSON échoue visiblement.
- Visual Studio 2022 ou la CLI `dotnet`.
- `TargetFramework` exact à écrire dans **votre application** (l’asset de librairie choisi par NuGet porte le même nom, sauf Core) : app .NET Framework → `<TargetFramework>net472</TargetFramework>` ; app .NET Core 3.1 → `<TargetFramework>netcoreapp3.1</TargetFramework>` avec `<UseWPF>true</UseWPF>` (sans suffixe `-windows` — ce suffixe est seulement le nom de l’asset librairie `netcoreapp3.1-windows` dans le paquet) ; app moderne → `<TargetFramework>net6.0-windows</TargetFramework>`, `net8.0-windows` ou `net10.0-windows` avec `<UseWPF>true</UseWPF>`. Étapes : créer l’app WPF, poser cette seule ligne dans son `.csproj`, ajouter la référence/le paquet, rebuilder. La vitrine affiche son runtime détecté dans le badge de la barre latérale (« Runtime détecté ») et sur la carte d’accueil, pour voir quel framework une copie en cours utilise vraiment.

- Mini-apps fumée toutes faites par cible (v0.2.7) : `MiniApps/Net472`, `MiniApps/NetCore31`, `MiniApps/Net6`, `MiniApps/Net8` et `MiniApps/Net10` sont cinq petites applications séparées (source partagée unique) qui roulent chacune sur leur cible et montrent un badge cible déclarée / runtime réel / asset librairie consommé. Ouvrez-en une comme projet de démarrage (ou `dotnet run`) pour prouver cette cible sur votre Windows — ne retargetez jamais la vitrine net10 pour tester Framework/Core 3.1/net6, son code est net10 seulement et n'y compilera pas. Voir `MiniApps/README.md`.

> **État NuGet :** les métadonnées d'empaquetage sont préparées pour `1.0.0-beta.1`, mais le paquet n'est pas présenté ici comme publié. Utiliser une référence de projet depuis ce dépôt jusqu'à ce qu'une annonce de version dise le contraire.

---

[← Index de la documentation](README.md) · [README du projet](../../README.fr.md)
