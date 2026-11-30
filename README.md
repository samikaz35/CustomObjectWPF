# CustomObjectWPF

Mon premier projet en **VibeCoding**.

L'idée, c'est d'expérimenter le vibe coding — coder en décrivant ce que je veux à une IA, puis itérer — en créant des **assets pour mes futurs projets WPF** : une librairie de contrôles custom, dans un projet de bibliothèque réutilisable.

> **Version actuelle : v49** — 30 contrôles, 612 exemples + 38 blocs de code dans la vitrine. Librairie = projet `CustomObjectWPF` (bibliothèque de classes WPF, 34 fichiers + 30 icônes 16x16 pour la boîte à outils, dans `Icons/`).

---

## Table des matières

- [C'est quoi ?](#cest-quoi-)
- [Pour l'utiliser (3 étapes)](#pour-lutiliser-3-étapes)
- [La vitrine (démo)](#la-vitrine-démo)
- [Les idées de base (à lire une fois)](#les-idées-de-base-à-lire-une-fois)
  - [Un fichier par contrôle, autonome](#un-fichier-par-contrôle-autonome)
  - [Le Néon](#le-néon)
  - [Le Badge](#le-badge)
  - [Le Watermark (texte d'aide)](#le-watermark-texte-daide)
  - [Les défauts neutres (thème blanc)](#les-défauts-neutres-thème-blanc)
- [Les 30 contrôles, en détail](#les-30-contrôles-en-détail)
  - [ButtonCustom](#buttoncustom)
  - [CheckBoxCustom](#checkboxcustom)
  - [ToggleSwitchCustom](#toggleswitchcustom)
  - [CardCustom](#cardcustom)
  - [SliderCustom](#slidercustom)
  - [ListBoxCustom](#listboxcustom)
  - [TextBoxCustom](#textboxcustom)
  - [PasswordBoxCustom](#passwordboxcustom)
  - [PasswordRevealCustom](#passwordrevealcustom)
  - [SearchBoxCustom](#searchboxcustom)
  - [NumericUpDownCustom](#numericupdowncustom)
  - [ComboBoxCustom](#comboboxcustom)
  - [RadioButtonCustom](#radiobuttoncustom)
  - [ProgressBarCustom](#progressbarcustom)
  - [CircularProgressBarCustom](#circularprogressbarcustom)
  - [DatePickerCustom](#datepickercustom)
  - [TabControlCustom](#tabcontrolcustom)
  - [ExpanderCustom](#expandercustom)
  - [RatingCustom](#ratingcustom)
  - [FilePickerCustom](#filepickercustom)
  - [ColorPickerCustom](#colorpickercustom)
  - [TimePickerCustom](#timepickercustom)
  - [TagBoxCustom](#tagboxcustom)
  - [ToastCustom](#toastcustom)
  - [AutoCompleteBoxCustom](#autocompleteboxcustom)
  - [SegmentedControlCustom](#segmentedcontrolcustom)
  - [ScrollViewerCustom](#scrollviewercustom)
  - [RangeSliderCustom](#rangeslidercustom)
  - [PaginationCustom](#paginationcustom)
  - [DividerCustom](#dividercustom)
- [Les événements](#les-événements)
- [Cas d'utilisation (recettes)](#cas-dutilisation-recettes)
- [Historique des versions](#historique-des-versions)
- [Stack et prérequis](#stack-et-prérequis)

---

## C'est quoi ?

Une librairie de **30 contrôles WPF custom** dans **32 fichiers C#** (un par contrôle + `Common.cs` + `Version.cs`), sans aucune dépendance externe. Les images (œil, loupe, X) sont intégrées directement dans le fichier en base64 : **le fichier voyage seul**, pas besoin de dossier d'images.

Chaque contrôle a ses propres propriétés utiles (coins arrondis, néon, texte d'aide, icônes...) et **garde le comportement normal de WPF** : les `Style`, les `Trigger` et les `Binding` marchent comme d'habitude.

| Contrôle | C'est quoi, en une phrase |
| --- | --- |
| `ButtonCustom` | Bouton avec coins arrondis, couleurs au survol et au clic, néon et icône. |
| `CheckBoxCustom` | Case à cocher stylée : taille de la case, coche colorée, néon. |
| `ToggleSwitchCustom` | Interrupteur on/off avec couleurs personnalisées. |
| `CardCustom` | Carte avec titre, contenu et néon. |
| `SliderCustom` | Curseur avec piste et pastille colorées. |
| `ListBoxCustom` | Liste avec sélection stylée — même des cartes dedans — et scrollbar customisable. |
| `TextBoxCustom` | Champ texte avec Watermark et néon. |
| `PasswordBoxCustom` | Mot de passe classique, avec un `Password` bindable. |
| `PasswordRevealCustom` | Mot de passe + œil pour révéler le texte. |
| `SearchBoxCustom` | Barre de recherche : loupe cliquable, X pour effacer, Watermark, événements. |
| `NumericUpDownCustom` | Nombre avec boutons +/−, molette, flèches et format d'affichage. |
| `ComboBoxCustom` | Liste déroulante avec Placeholder, sélection lisible et scrollbar customisable. |
| `RadioButtonCustom` | Bouton radio : cercle + libellé, un seul choix par `GroupName`. |
| `ProgressBarCustom` | Barre de progression avec remplissage coloré et pourcentage optionnel. |
| `CircularProgressBarCustom` | Anneau de progression : piste circulaire + arc + pourcentage au centre. |
| `DatePickerCustom` | Champ de date : saisie au clavier ou calendrier, format et Watermark. |
| `TabControlCustom` | Onglets stylés : position de la barre, couleurs sélectionné / non sélectionné. |
| `ExpanderCustom` | Section repliable : en-tête cliquable et flèche. |
| `RatingCustom` | Note par étoiles, cliquable, avec demi-étoiles et lecture seule. |
| `FilePickerCustom` | Choisir un fichier : champ + bouton « Parcourir… », boîte de dialogue Windows. |
| `ColorPickerCustom` | Sélecteur de couleur : aperçu + palette, curseurs R / V / B et champ Hex. |
| `TimePickerCustom` | Champ d'heure : saisie au clavier ou sélecteur avec flèches + / −, format et Watermark. |
| `TagBoxCustom` | Champ de tags : on tape un mot, Entrée ou virgule, ça devient une pastille avec un X pour l'enlever. |
| `ToastCustom` | Petit message dans un coin : titre + texte, reste jusqu'au X ou disparaît après un temps, barre qui se vide, clic pour fermer. |
| `AutoCompleteBoxCustom` | Champ de saisie avec suggestions pendant qu'on tape (Popup filtrée, clavier, choix). L'autocomplétion marche aussi dans `SearchBoxCustom`. |
| `SegmentedControlCustom` | Boutons collés, un seul actif : filtres, choix de vue, taille S / M / L. |
| `ScrollViewerCustom` | Zone de défilement : scrollbar full customisable (pastille, piste, survol, appui, largeur, coins, opacité, flèches). |
| `RangeSliderCustom` | Curseur à deux pastilles : choisir une plage (prix, âge), avec bornes qui ne se croisent jamais. |
| `PaginationCustom` | Navigation de pages : numéros + Précédent / Suivant, avec « … » quand il y a trop de pages. |
| `DividerCustom` | Séparateur stylé : trait plein, tirets ou pointillés, avec texte au milieu si besoin. |

---

## Pour l'utiliser (3 étapes)

**1.** Référence le projet `CustomObjectWPF` dans ton projet : clic droit sur ton projet → **Ajouter** → **Référence de projet** → coche `CustomObjectWPF`. Ou ajoute ceci dans ton `.csproj` :

```xml
<ItemGroup>
  <ProjectReference Include="..\CustomObjectWPF\CustomObjectWPF.csproj" />
</ItemGroup>
```

**2.** Ajoute le namespace dans ton XAML :

```xml
xmlns:custom="clr-namespace:CustomObjectWPF.Model;assembly=CustomObjectWPF"
```

**3.** Utilise un contrôle :

```xml
<custom:PasswordRevealCustom Password="secret123" Width="320" Height="42"
                             CornerRadius="10" Watermark="Mot de passe" />
```

C'est tout. **Pas de package NuGet, pas de DLL à copier, pas de dossier d'images à copier — juste une référence de projet.**

### Un exemple complet (fenêtre de connexion)

```xml
<Window x:Class="MonApp.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:custom="clr-namespace:CustomObjectWPF.Model;assembly=CustomObjectWPF"
        Title="Connexion" Width="400" Height="300">
    <StackPanel Margin="24" VerticalAlignment="Center">
        <custom:TextBoxCustom Watermark="Nom d'utilisateur"
                              Height="42" FontSize="16" Margin="0,0,0,12" />
        <custom:PasswordRevealCustom Watermark="Mot de passe"
                                    Height="42" FontSize="16" Margin="0,0,0,16" />
        <custom:ButtonCustom Content="Se connecter" Height="42" FontSize="16"
                             CornerRadius="10" />
    </StackPanel>
</Window>
```

---

## La vitrine (démo)

Le projet `Vitrine/` montre **tous les contrôles** avec une navigation : **une page par contrôle, un exemple par propriété** (538 exemples, 31 pages : l'accueil + une page par contrôle), avec des cas d'utilisation concrets (quantité, note sur 10, prix, courriel, téléphone...).

Pour la lancer :

- Ouvre `CustomObject.slnx` dans Visual Studio 2022 (la solution : vitrine + bibliothèque), puis **F5** (ou `dotnet run`).
- La barre de recherche en haut de la barre latérale filtre la liste des contrôles (tape « pass » : il ne reste que les mots de passe).
- Clique un contrôle dans la liste (ou une carte de l'accueil) : sa page s'affiche.
- La bascule thème sombre / clair est un `ToggleSwitchCustom` dans la barre latérale (coché = sombre, le défaut au premier lancement) ; les scrollbars de la vitrine suivent le thème (leurs couleurs sont des `DynamicResource` de la coquille).
- **En bas de chaque page, un bloc « Code à copier-coller »** : le XAML complet du contrôle, avec toutes ses propriétés (valeurs d'exemple = les défauts). Tu sélectionnes, tu copies, tu colles dans ton XAML (il faut juste le `xmlns:custom`, déjà en haut de la fenêtre de la vitrine).
- Les cartes d'exemples sont **sombres** (le décor de la vitrine) : les contrôles y montrent leurs vrais défauts (fond blanc, texte noir). Chaque exemple ne change que la propriété qu'il montre — le reste, c'est le défaut.

La vitrine est habillée en sombre (c'est son décor), mais **le look par défaut de la librairie n'a pas changé** : fond blanc classique, texte noir, lisible sur thème blanc.

---

## Les idées de base (à lire une fois)

### Un fichier par contrôle, autonome

La librairie est un projet de bibliothèque de classes WPF (`CustomObjectWPF.csproj`, depuis la v39), découpée en un fichier par contrôle (dossier `CustomObjectWPF/Model/`, depuis la v35) : un fichier par contrôle + `Common.cs` (helpers et converters partagés) + `Version.cs` (VERSION + historique) + une icône 16x16 par contrôle pour la boîte à outils (fichiers `.bmp` dans le dossier `CustomObjectWPF/Icons/`, depuis la v42). Les icônes (œil ouvert/fermé, loupe, X) sont intégrées en base64 dans les fichiers : si tu références le projet dans un autre projet, les icônes suivent, rien ne manque.

Pour mettre **tes propres images** à la place des icônes intégrées, il y a une propriété par icône (`RevealImage`, `HideImage`, `SearchIcon`, `ClearIcon`, `Icon`). En XAML :

```xml
<custom:SearchBoxCustom SearchIcon="Images/loupe.png" />
```

Le PNG doit être dans ton projet avec **Build Action = Resource**, sinon l'application plante au démarrage (l'image est introuvable).

### Le Néon

Tous les contrôles ont les 3 mêmes propriétés :

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `Neon` | `bool` | `False` | Active la lueur autour du contrôle. |
| `NeonRadius` | `double` | `20` | La taille de la lueur (plus c'est grand, plus ça diffuse). |
| `NeonColor` | `Color` | `Cyan` | La couleur de la lueur. |

```xml
<custom:ButtonCustom Content="Valider" Neon="True" NeonColor="Magenta" NeonRadius="30" />
```

La lueur est peinte sur une couche **derrière** le texte : le texte reste net (un effet sur le contrôle entier tuerait le lissage du texte).

### Le Badge

Les 30 contrôles ont les 4 mêmes propriétés : une petite pastille en surimpression sur un coin du contrôle — un chiffre sur un bouton (3 notifications non lues), un point vert sur un avatar (en ligne), une étiquette « Nouveau » sur une carte. La pastille est centrée sur le coin choisi : elle dépasse de 10 px (la moitié d'une pastille standard d'environ 20 px de haut). Elle ne capte pas les clics : un clic sur son coin clique l'élément en dessous.

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `BadgeText` | `string` | `null` (pas de badge) | Le texte de la pastille (« 3 », « 99+ », « Nouveau »). `null` = pas de pastille du tout. Vide (`""`) = un simple point, un rond de 12 x 12 px sans texte. |
| `BadgePosition` | `BadgePosition` | `TopRight` | Le coin : `TopRight` (défaut), `TopLeft`, `BottomRight` (le point « en ligne » d'un avatar), `BottomLeft`. |
| `BadgeBackground` | `Brush` | `null` (= rouge vif `#FFE53935`) | Le fond de la pastille. Volontairement non neutre (exception à RA5.1) : c'est le look attendu d'un badge, lisible sur fond clair et sur fond sombre. |
| `BadgeForeground` | `Brush` | `null` (= blanc) | La couleur du texte de la pastille. |

```xml
<custom:ButtonCustom Content="Messages" BadgeText="3" Width="140" Height="42" />
<custom:CardCustom Title="Nouveau produit" BadgeText="Nouveau" BadgeBackground="#FF42A227" Width="220" />
```

La pastille a des coins pilule (`CornerRadius` 1000), un Padding de 6,2 en mode texte, un texte de 11 px en gras, et une bordure blanche de 2 px (pour la détacher d'un fond rouge ou d'une photo) — ces 4 valeurs sont fixes, il n'y a pas de propriété pour les changer. En mode texte, la pastille fait au minimum 20 x 20 px ; en mode point, 12 x 12 px, sans Padding ni texte. Comme le Néon, le rendu est factorisé dans `BadgeHelper` (`Common.cs`) : la même pastille partout, sur les 30 contrôles.

### Le Watermark (texte d'aide)

Les 4 champs de texte (`TextBoxCustom`, `PasswordBoxCustom`, `PasswordRevealCustom`, `SearchBoxCustom`) ont un Watermark : un texte d'aide affiché quand le champ est vide, qui disparaît dès qu'on tape, et qui réapparaît si le champ redevient vide.

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `Watermark` | `string` | `""` (vide = pas d'aide) | Le texte d'aide. Pour la recherche, le défaut est `"Rechercher..."`. |
| `WatermarkColor` | `Brush` | Gris `#FF808080` | La couleur du texte d'aide. |

Deux règles fixes (pas de propriété pour les changer) :

- Le Watermark est **toujours un peu transparent (0,6)**, comme un vrai placeholder. La couleur se choisit avec `WatermarkColor`, la transparence est fixe.
- Sa taille **= la taille de la police du champ** (`FontSize`). Pas de propriété de taille séparée.
- Il est **aligné avec le curseur** : le texte d'aide commence exactement là où le curseur clignote (décalé d'un Padding vers la droite, parce que le champ décale son texte en interne).

```xml
<custom:TextBoxCustom Watermark="Ex. : jean@email.com" WatermarkColor="DarkBlue" />
```

### Les défauts neutres (thème blanc)

La librairie part du principe que tout est sur **thème blanc, avec les couleurs par défaut de WPF**. Les défauts sont choisis pour être lisibles sur fond blanc :

- **Fond blanc + texte noir par défaut sur les 12 premiers contrôles** (bouton, case, interrupteur, carte, curseur, liste, champs, recherche, nombre, liste déroulante). Aucun contrôle n'hérite une couleur claire illisible sur fond blanc.
- Texte **noir** par défaut sur les champs (fond blanc), bordure grise `#FFABADB3`, taille de base 200 × 32.
- Le Watermark est gris, le Placeholder est gris, le titre des cartes est noir.
- La sélection dans les listes est **cyan + texte noir** (lisible), jamais le bleu clair du système sur fond blanc.
- La liste déroulante du ComboBox **suit le champ quand on défile** (un Popup ne le fait pas tout seul : la librairie le repositionne).
- Les voiles de survol des petits boutons (œil, X, +/−, champ du ComboBox) sont **gris**, pas blancs : sur un champ blanc, un voile blanc était invisible.

Et la plupart des valeurs par défaut **ne bloquent rien** : elles sont posées sans créer de valeur locale, donc un `Style`, un `Trigger` ou une valeur en XAML reprend le dessus, comme d'habitude. **Exception : le texte noir (`Foreground`)** des contrôles à texte est posé comme valeur locale (sinon il hérite de la couleur claire de la fenêtre) : pour le changer, écris `Foreground="..."` directement sur le contrôle — un `Setter` de `Style` ne le remplace pas.

---

## Les 30 contrôles, en détail

> Dans les tableaux, **Défaut** = la valeur quand tu ne mets rien. Les propriétés de base héritées de WPF (ex. : `IsEnabled`, `Width`, `Height`, `FontSize`, `Background`, `BorderBrush`) ne sont pas listées : elles marchent comme d'habitude.

### ButtonCustom

Un bouton. Il reste « tenu » même si la souris glisse hors du bouton ensuite (le fond pressé suit le clic, pas seulement le survol).

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `CornerRadius` | `CornerRadius` | `15` | Les coins arrondis du bouton. |
| `HoverBackground` | `Brush` | `null` (= `Background`) | Le fond quand la souris passe dessus. |
| `PressedBackground` | `Brush` | `null` (= `Background`) | Le fond quand on clique. |
| `Icon` | `ImageSource` | `null` (pas d'icône) | Une image à gauche du texte. |
| `IconWidth` | `double` | `20` | La taille de l'icône, en largeur et en hauteur (carrée). |
| `IconSpacing` | `double` | `16` | L'espacement entre l'icône et le texte. Le texte reste centré dans le bouton. |
| `IconPosition` | `IconPosition` | `Left` | La position de l'icône : `Left` (à gauche du texte) ou `Right` (à droite du texte). L'icône est à `IconSpacing` du texte, le texte reste centré. |
| `IconColor` | `Brush` | `null` (icône d'origine) | La couleur de l'icône (teinte). Ça ne marche que si l'icône est **monochrome** (une seule couleur, comme la loupe noire) : une image en couleurs s'affiche telle quelle, sans teinte. |
| `IsLoading` | `bool` | `False` | Quand c'est vrai, le contenu est remplacé par un arc qui tourne, et le clic est ignoré tant que ça charge. Tu remets à `False` quand l'action est finie. Voir [IsLoading en action](#isloading-en-action). |
| `LoadingColor` | `Brush` | `null` (= `Foreground`) | La couleur de l'arc qui tourne (le « logo » de chargement). Par défaut, c'est la couleur du texte. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | La lueur (voir [Le Néon](#le-néon)). |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |

```xml
<custom:ButtonCustom Content="Valider" Width="140" Height="42" CornerRadius="10" />
<custom:ButtonCustom Content="Rechercher" Icon="Images/loupe.png" IconWidth="24" Height="42" />
<custom:ButtonCustom Content="Supprimer" HoverBackground="DarkBlue" PressedBackground="DarkRed" />
```

### CheckBoxCustom

Une case à cocher. Le crochet s'adapte automatiquement à la taille de la case.

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `IsChecked` | `bool?` | `False` | Coché ou pas (propriété de base de WPF, bindable). |
| `CheckColor` | `Brush` | Noir | La couleur du crochet. |
| `BoxSize` | `double` | `14` | La taille (côté, en px) de la case. |
| `BoxSpacing` | `double` | `5` | L'espacement entre la case et le libellé. |
| `BorderHover` | `Brush` | Bleu `#FF2997DE` | La couleur de la bordure de la case au survol. |
| `CornerRadius` | `CornerRadius` | `0` (carré) | Les coins arrondis de la case. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | La lueur. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |

```xml
<custom:CheckBoxCustom Content="Se souvenir de moi" IsChecked="True" CheckColor="Green" />
<custom:CheckBoxCustom Content="Grosse case" BoxSize="28" BoxSpacing="20" />
```

### ToggleSwitchCustom

Un interrupteur on/off. La pastille glisse d'un côté à l'autre.

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `IsChecked` | `bool?` | `False` | Allumé ou éteint (propriété de base de WPF, bindable). |
| `OnBrush` | `Brush` | Cyan `#FF00D1FF` | La couleur de la piste quand c'est allumé. |
| `OffBrush` | `Brush` | Gris foncé `#FF555555` | La couleur de la piste quand c'est éteint. |
| `ThumbBrush` | `Brush` | Blanc | La couleur de la pastille (le cercle). |
| `OnTrackImage` | `ImageSource` | `null` (= `OnBrush`) | L'image de la piste quand c'est allumé (remplace la couleur). |
| `OffTrackImage` | `ImageSource` | `null` (= `OffBrush`) | L'image de la piste quand c'est éteint. |
| `OnThumbImage` | `ImageSource` | `null` (= `ThumbBrush`) | L'image de la pastille quand c'est allumé. |
| `OffThumbImage` | `ImageSource` | `null` (= `ThumbBrush`) | L'image de la pastille quand c'est éteint. |
| `OnContent` | `object` | `null` (= `Content`) | Le texte à droite quand c'est allumé (ex. : « Activé »). |
| `OffContent` | `object` | `null` (= `Content`) | Le texte à droite quand c'est éteint (ex. : « Désactivé »). |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | La lueur. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |

```xml
<custom:ToggleSwitchCustom IsChecked="True" OnBrush="Green" OffBrush="Red" ThumbBrush="Yellow" />
```

**Images jour / nuit** (le jour quand c'est éteint, la nuit quand c'est allumé) : les 4 images ensemble. L'image de la piste est découpée par la forme pilule, celle de la pastille par le cercle.

```xml
<custom:ToggleSwitchCustom OffTrackImage="Images/jour.png" OnTrackImage="Images/nuit.png" OffThumbImage="Images/soleil.png" OnThumbImage="Images/lune.png" />
```

Tu peux n'en mettre qu'une partie : juste les images de piste (la pastille reste blanche), ou juste celles de la pastille (la piste garde ses couleurs). Une image `null` = la couleur pour cet état.

### CardCustom

Une carte : un panneau avec un titre optionnel et n'importe quel contenu (texte, image, bouton, liste...). Utile pour structurer des sections.

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `Title` | `string` | `""` (pas de titre) | Le titre de la carte. Vide = pas de titre affiché. |
| `TitleForeground` | `Brush` | Noir | La couleur du titre. |
| `TitleFontSize` | `double` | `14` | La taille du titre. |
| `TitleFontWeight` | `FontWeight` | `SemiBold` | La graisse du titre (`Normal`, `SemiBold`, `Bold`...). |
| `HeaderBackground` | `Brush` | `null` (pas de bandeau) | La couleur du bandeau derrière le titre. `null` = pas de bandeau, le titre est sur le fond de la carte. Le bandeau suit les coins arrondis de la carte (`CornerRadius`). |
| `CornerRadius` | `CornerRadius` | `0` (carré) | Les coins arrondis de la carte. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | La lueur. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |

```xml
<custom:CardCustom Title="Paramètres" CornerRadius="10" Width="320">
    <StackPanel>
        <TextBlock Text="Contenu de la carte..." />
        <custom:ButtonCustom Content="Enregistrer" />
    </StackPanel>
</custom:CardCustom>
```

### SliderCustom

Un curseur (piste + pastille). La valeur, le minimum et le maximum sont les propriétés de base du `Slider` de WPF (`Value`, `Minimum`, `Maximum`, `SmallChange`, `LargeChange`).

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `Value` | `double` | `0` | La valeur actuelle (base WPF, bindable). |
| `Minimum` / `Maximum` | `double` | `0` / `100` | Les bornes (base WPF). |
| `TrackBrush` | `Brush` | Gris foncé `#FF555555` | La couleur de la piste. |
| `ThumbBrush` | `Brush` | Cyan `#FF00D1FF` | La couleur de la pastille. |
| `TrackHeight` | `double` | `6` | L'épaisseur (en px) de la piste. |
| `ThumbSize` | `double` | `18` | La taille de la pastille. |
| `TrackCornerRadius` | `CornerRadius` | `1000` (pilule) | La forme de la piste : `0` = rectangle, grande valeur = pilule. |
| `ThumbCornerRadius` | `CornerRadius` | `1000` (rond) | La forme de la pastille : `0` = carré, grande valeur = rond. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | La lueur. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |
| `ValueTooltip` | `bool` | `False` | Affiche une bulle avec la valeur pendant qu'on glisse la pastille (drag seulement). La bulle est centrée au-dessus de la pastille (repositionnée à chaque mouvement). |
| `ValueTooltipFormat` | `string` | `"0.##"` | Format de la valeur dans la bulle (ex. : `"0.0"`, `"0 %"`). `"0.##"` = 2 décimales max, pour ne pas afficher un méga-float quand on glisse. `null` = la valeur telle quelle. Un format invalide est ignoré. |
| `ValueTooltipBackground` | `Brush` | gris très sombre `#FF333333` | Le fond de la bulle. |
| `ValueTooltipForeground` | `Brush` | blanc | La couleur du texte de la bulle. |

```xml
<custom:SliderCustom Value="30" Minimum="0" Maximum="100" Width="320" />
<custom:SliderCustom Value="8" Minimum="0" Maximum="10" TrackBrush="DarkBlue" ThumbBrush="Red" />
```

### ListBoxCustom

Une liste. La sélection est stylée, et les lignes peuvent contenir n'importe quoi (du texte, ou même des cartes).

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `ItemsSource` | `IEnumerable` | `null` | La liste des éléments (base WPF). |
| `SelectedItem` | `object` | `null` | L'élément choisi (base WPF, bindable). |
| `CornerRadius` | `CornerRadius` | `10` | Les coins arrondis de la liste. |
| `ItemCornerRadius` | `CornerRadius` | `8` | Les coins arrondis de chaque ligne. |
| `SelectedItemBackground` | `Brush` | Cyan `#FF00D1FF` | Le fond de la ligne choisie. |
| `SelectedItemForeground` | `Brush` | Noir | Le texte de la ligne choisie. |
| `SelectedItemBorderBrush` | `Brush` | Cyan `#FF00D1FF` | La bordure de la ligne choisie. |
| `EmptyText` | `string` | `""` (rien) | Le texte affiché au centre quand la liste est vide (ex. : « Aucun élément »). Vide = rien ne s'affiche. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |

Le survol d'une ligne montre un fond bleu très clair et le texte devient **noir** (lisible sur le fond clair, même si le texte de la liste est blanc, comme la navigation). **Quand on survole une ligne déjà choisie, c'est sa sélection qui reste** (son fond et son texte) : le survol ne cache jamais la sélection, donc un texte blanc sur fond bleu foncé reste lisible.

```xml
<custom:ListBoxCustom Width="320" Height="180" SelectedItem="Code">
    <ListBoxItem>Documents</ListBoxItem>
    <ListBoxItem>Images</ListBoxItem>
    <ListBoxItem>Code</ListBoxItem>
</custom:ListBoxCustom>
```

**Des cartes dans la liste** (pratique à connaître) : les lignes peuvent contenir des `CardCustom` — le contenu d'une ligne peut être n'importe quoi, et `SelectedItem` te donne directement l'objet choisi.

```xml
<custom:ListBoxCustom Width="320">
    <ListBoxItem><custom:CardCustom Title="Rapport.docx" CornerRadius="8" /></ListBoxItem>
    <ListBoxItem><custom:CardCustom Title="Budget.xlsx" CornerRadius="8" /></ListBoxItem>
</custom:ListBoxCustom>
```

### TextBoxCustom

Un champ texte classique (c'est un vrai `TextBox` de WPF, avec `Text`, `MaxLength`, `IsReadOnly`...), avec en plus :

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `CornerRadius` | `CornerRadius` | `10` | Les coins arrondis du champ. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | La couleur de la bordure quand le champ a le focus. |
| `Watermark` | `string` | `""` (pas d'aide) | Le texte d'aide quand le champ est vide. |
| `WatermarkColor` | `Brush` | Gris `#FF808080` | La couleur du texte d'aide. |
| `ShowClearButton` | `bool` | `False` | Affiche un X à droite du champ pour tout effacer d'un coup. Faux par défaut (il faut l'activer, comme le Néon). Le X apparaît seulement quand le champ n'est pas vide. |
| `ClearIcon` | `ImageSource` | X (intégré) | L'image du X (à la place de celle intégrée). |
| `ClearIconColor` | `Brush` | `null` (noir d'origine) | La couleur du X (il est reteint pixel par pixel). |
| `ClearIconHoverColor` | `Brush` | `null` | La couleur du X au survol. |
| `ClearIconHoverBackground` | `Brush` | `null` (= gris clair) | Le fond derrière le X quand la souris est dessus. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | La lueur. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |
| `InputMask` | `string` | `null` (pas de masque) | Le masque de saisie (regex) : le texte doit matcher le pattern en entier (ex. téléphone `\d{3}-\d{3}-\d{4}`, code postal `[A-Za-z]\d[A-Za-z] \d[A-Za-z]\d`). La saisie n'est jamais bloquée, on valide seulement. |
| `IsValid` | `bool` | `True` | Vrai quand le texte matche le masque (ou quand il n'y a pas de masque). **Lecture seule** : calculé à chaque changement de texte et au chargement. Un champ vide est toujours valide. |
| `ErrorMessage` | `string` | `null` (= « Format invalide ») | Le message affiché sous le champ quand le texte est invalide. Si le masque est mal formé, le message est « Masque invalide ». |
| `ErrorBorderBrush` | `Brush` | `null` (= rouge) | La couleur de la bordure quand le texte est invalide. |
| `ErrorForeground` | `Brush` | `null` (= rouge) | La couleur du message d'erreur sous le champ. |
| `ShowErrorMessage` | `bool` | `True` | Affiche ou non le message sous le champ. Faux = la bordure devient quand même rouge, mais pas de message. |

```xml
<custom:TextBoxCustom Text="Bonjour" Watermark="Tape ton nom..." CornerRadius="20" />
<custom:TextBoxCustom Watermark="Ex. : jean@email.com" WatermarkColor="DarkBlue" MaxLength="10" />
```

### PasswordBoxCustom

Un mot de passe classique. En WPF, `PasswordBox` est **scellé** (on ne peut pas en hériter), donc c'est un habillage (`Control`) autour d'un vrai `PasswordBox` — avec un bonus : le `Password` est **bindable** (le vrai ne l'est pas).

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `Password` | `string` | `""` | Le mot de passe, bindable dans les deux sens. |
| `PasswordChar` | `char` | `•` | Le caractère affiché à la place des lettres. |
| `MaxLength` | `int` | `0` (= illimité) | La longueur max. |
| `CornerRadius` | `CornerRadius` | `10` | Les coins arrondis du champ. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | La couleur de la bordure quand le champ a le focus. |
| `Watermark` | `string` | `""` (pas d'aide) | Le texte d'aide quand le champ est vide. |
| `WatermarkColor` | `Brush` | Gris `#FF808080` | La couleur du texte d'aide. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | La lueur. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |

```xml
<custom:PasswordBoxCustom Password="secret" Watermark="Mot de passe" />
<custom:PasswordBoxCustom Password="1234" PasswordChar="*" MaxLength="4" Watermark="Code PIN" />
```

### PasswordRevealCustom

La fusion des deux : un mot de passe + un bouton œil pour révéler le texte. Les deux champs (masqué et visible) partagent les mêmes propriétés visuelles, donc **le champ ne change pas d'allure quand on bascule**.

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `Password` | `string` | `""` | Le mot de passe, bindable dans les deux sens. |
| `IsPasswordRevealed` | `bool` | `False` | Le basculeur : `True` = texte visible, `False` = masqué. À lire et à changer en code (`get`/`set`). |
| `RevealOnHover` | `bool` | `False` | Le mot de passe se révèle tant que la souris survole le champ (sans cliquer). Quand c'est `True`, l'œil disparaît (il ne sert plus à rien). |
| `ShowPasswordStrength` | `bool` | `False` | Affiche 4 segments sous le champ : la force du mot de passe. Faux par défaut (il faut l'activer, comme le Néon). La force se lit aussi en code : `Strength` (enum `PasswordStrength` : `Weak` / `Fair` / `Good` / `Strong`) — ex. : `if (motDePasse.Strength >= PasswordStrength.Good)` pour vérifier ta norme. |
| `PasswordChar` | `char` | `•` | Le caractère affiché à la place des lettres. |
| `MaxLength` | `int` | `0` (= illimité) | La longueur max. |
| `RevealImage` | `ImageSource` | Œil ouvert (intégré) | L'image de l'œil quand le texte est visible. |
| `HideImage` | `ImageSource` | Œil fermé (intégré) | L'image de l'œil quand le texte est masqué. |
| `EyeColor` | `Brush` | `null` (noir d'origine) | La couleur de l'œil (il est reteint pixel par pixel). |
| `EyeHoverColor` | `Brush` | `null` | La couleur de l'œil au survol (gagne sur `EyeColor`, marche même sans `EyeColor`). |
| `EyeWidth` | `double` | `45` | La largeur du bouton œil. |
| `CornerRadius` | `CornerRadius` | `10` | Les coins arrondis du champ. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | La couleur de la bordure quand le champ a le focus. |
| `Watermark` | `string` | `""` (pas d'aide) | Le texte d'aide quand le champ est vide. |
| `WatermarkColor` | `Brush` | Gris `#FF808080` | La couleur du texte d'aide. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | La lueur. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |

```xml
<custom:PasswordRevealCustom Password="secret" Watermark="Mot de passe" />
<custom:PasswordRevealCustom Password="secret" IsPasswordRevealed="True" EyeColor="Red" EyeHoverColor="Orange" />
<custom:PasswordRevealCustom Password="secret" RevealImage="Images/oeil-ouvert.png" HideImage="Images/oeil-ferme.png" />
```

**En code** (le basculeur) :

```csharp
// Lire : est-ce que le mot de passe est visible ?
bool visible = pwd.IsPasswordRevealed;
// Changer : afficher le mot de passe en clair.
pwd.IsPasswordRevealed = true;
```

### SearchBoxCustom

Une barre de recherche : une loupe à gauche, un X pour effacer (il n'apparaît que quand il y a du texte), un Watermark, et deux événements.

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `Watermark` | `string` | `"Rechercher..."` | Le texte d'aide quand la barre est vide. |
| `WatermarkColor` | `Brush` | Gris `#FF808080` | La couleur du texte d'aide. |
| `IconColor` | `Brush` | `null` (= `Foreground`) | La couleur de la loupe. |
| `IconHoverColor` | `Brush` | `null` | La couleur de la loupe au survol. |
| `ClearIconColor` | `Brush` | `null` (= `IconColor`, sinon `Foreground`) | La couleur du X. |
| `ClearIconHoverColor` | `Brush` | `null` | La couleur du X au survol. |
| `SearchIconHoverBackground` | `Brush` | `null` (= voile gris) | Le fond derrière la loupe au survol (il suit les coins arrondis de la barre). `Transparent` = pas de survol. |
| `ClearIconHoverBackground` | `Brush` | `null` (= voile gris) | Le fond derrière le X au survol (il suit les coins arrondis de la barre). |
| `SearchIcon` | `ImageSource` | Loupe (intégrée) | Ta propre image à la place de la loupe (null = pas d'icône). |
| `ClearIcon` | `ImageSource` | X (intégré) | Ta propre image à la place du X (null = pas d'icône). |
| `CornerRadius` | `CornerRadius` | `10` | Les coins arrondis de la barre. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | La couleur de la bordure quand la barre a le focus. |
| `DropdownBackground` | `Brush` | `null` (= `SuggestionBackground`, blanc) | Le fond du cadre du dropdown (la boîte autour de la liste). |
| `DropdownBorderBrush` | `Brush` | `null` (= `BorderBrush` du champ, gris `#FFABADB3`) | La couleur de la bordure du cadre du dropdown. |
| `DropdownBorderThickness` | `Thickness` | `1` | L'épaisseur de la bordure du cadre du dropdown. |
| `DropdownCornerRadius` | `CornerRadius?` | `null` (= `CornerRadius` du champ, `10`) | Les coins arrondis du cadre du dropdown. |
| `SuggestionHoverBackground` | `Brush` | Bleu très clair `#FFE5F1FB` | Le fond d'une suggestion quand la souris est dessus. |
| `SuggestionHoverForeground` | `Brush` | Noir | La couleur du texte d'une suggestion quand la souris est dessus. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | La lueur. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |

Les icônes par défaut sont **noires** (comme les yeux) : `IconColor` / `ClearIconColor` les teintent. Une image perso garde ses propres couleurs (elle n'est pas teintée).

```xml
<custom:SearchBoxCustom Watermark="Rechercher un document..." />
<custom:SearchBoxCustom Text="test" IconColor="DarkBlue" ClearIconColor="Red" />
<custom:SearchBoxCustom SearchIcon="Images/loupe.png" ClearIcon="Images/x.png" />
<custom:SearchBoxCustom SearchIconHoverBackground="LightBlue" ClearIconHoverBackground="LightCoral" />
```

**Recherche fonctionnelle** (filtrer une liste en direct) :

```xml
<custom:SearchBoxCustom x:Name="recherche" Watermark="Rechercher un document..." Search="Recherche_Search" />
<ListBox x:Name="resultats" />
```

```csharp
private void Recherche_TextChanged(object sender, TextChangedEventArgs e)
{
    resultats.ItemsSource = _documents
        .Where(d => d.Contains(recherche.Text, StringComparison.OrdinalIgnoreCase))
        .ToList();
}

// Entrée = événement Search.
private void Recherche_Search(object sender, RoutedEventArgs e)
{
    MessageBox.Show($"Recherche lancée pour « {recherche.Text} ».");
}
```

### NumericUpDownCustom

Un nombre avec boutons +/−, molette et flèches. Maintenir un bouton = répétition. Un nombre invalide = retour à la dernière valeur.

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `Value` | `double` | `0` | La valeur actuelle (bindable). |
| `Minimum` | `double` | `0` | La borne basse. |
| `Maximum` | `double` | `100` | La borne haute. |
| `Increment` | `double` | `1` | Le pas (+/−, molette, flèches). |
| `Format` | `string` | `null` (= nombre brut) | Le format d'affichage : `"0.00"` (2 décimales), `"C2"` (prix), `"0' %'"` (pourcentage). C'est de l'affichage seulement : quand on tape, on tape le nombre brut. |
| `Symbols` | `StepSymbols` | `Triangles` | Les symboles des boutons +/−, comme `Visibility` en WPF : des options prédéfinies, pas du texte libre. `Triangles` = `"▲"` / `"▼"` (défaut), `PlusMinus` = `"+"` / `"-"`, `Chevrons` = `"˄"` / `"˅"`, `Arrows` = `"↑"` / `"↓"`. |
| `Prefix` | `string` | `null` (rien) | Un texte affiché **avant** le nombre (ex. : `"$"`, `"≈"`). Affichage seulement : quand on tape, on tape juste le nombre. |
| `Suffix` | `string` | `null` (rien) | Un texte affiché **après** le nombre (ex. : `"kg"`, `"%"`, `"€"`). Affichage seulement : quand on tape, on tape juste le nombre. |
| `ShowUpDownButtons` | `bool` | `True` | Les boutons + / − sont-ils visibles ? `False` = juste le champ (molette et clavier seulement). |
| `IsMouseWheelEnabled` | `bool` | `True` | La molette change-t-elle la valeur ? `False` = la molette est ignorée (elle défile la page au lieu du nombre). |
| `ShowButtonsOnHover` | `bool` | `False` | Les boutons + / − n'apparaissent que quand la souris survole le champ (et disparaissent quand elle part). |
| `CornerRadius` | `CornerRadius` | `10` | Les coins arrondis du champ. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | La couleur de la bordure quand le champ a le focus. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | La lueur. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |

```xml
<custom:NumericUpDownCustom Value="5" Minimum="0" Maximum="20" />
<custom:NumericUpDownCustom Value="9.99" Minimum="0" Maximum="100" Increment="0.5" Format="C2" />
<custom:NumericUpDownCustom Value="50" Minimum="0" Maximum="100" Increment="5" Format="0' %'" />
<custom:NumericUpDownCustom Value="25" Minimum="0" Maximum="120" />
<custom:NumericUpDownCustom Value="5" Symbols="PlusMinus" />
<custom:NumericUpDownCustom Value="5" Symbols="Chevrons" />
```

### ComboBoxCustom

Une liste déroulante. La liste est un `Popup` (une fenêtre flottante) : elle suit le champ quand on défile, se ferme sur Entrée / Échap / clic ailleurs, et on peut naviguer aux flèches dès l'ouverture. Le texte du champ est lié au `Foreground` du contrôle (noir par défaut), et **quand on survole un élément déjà choisi dans la liste, c'est sa sélection qui reste** (comme pour la ListBox).

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `ItemsSource` | `IEnumerable` | `null` | La liste des choix. |
| `SelectedItem` | `object` | `null` | L'élément choisi (bindable). |
| `DisplayMemberPath` | `string` | `null` | La propriété à afficher quand les choix sont des objets (ex. : `"Nom"`). |
| `Placeholder` | `string` | `"Choisir..."` | Le texte quand rien n'est choisi. |
| `PlaceholderColor` | `Brush` | Gris `#FF808080` | La couleur du Placeholder. |
| `MaxDropDownHeight` | `double` | `200` | La hauteur max de la liste (elle défile au-delà). |
| `IsDropDownOpen` | `bool` | `False` | Ouvre/ferme la liste (bindable, en code). |
| `IsEditable` | `bool` | `False` | Le champ est éditable : on peut taper dedans pour filtrer la liste (le texte filtre les choix, insensible à la casse). Le `Placeholder` s'affiche en gris dans le champ tant qu'il est vide (watermark) — le champ est vide quand rien n'est choisi, le `Placeholder` n'y est jamais écrit en texte. La flèche déroule toujours la liste complète. |
| `SelectedItemBackground` | `Brush` | Cyan `#FF00D1FF` | Le fond de l'élément choisi dans la liste. |
| `SelectedItemForeground` | `Brush` | Noir | Le texte de l'élément choisi dans la liste. |
| `SelectedItemBorderBrush` | `Brush` | Cyan `#FF00D1FF` | La bordure de l'élément choisi dans la liste. |
| `CornerRadius` | `CornerRadius` | `10` | Les coins arrondis du champ **et** du cadre de la liste — les lignes suivent aussi ce rayon (fini le rectangle dans le rectangle). |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | La couleur de la bordure quand le champ a le focus (gardée tant que la liste est ouverte). |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | La lueur. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |

```xml
<custom:ComboBoxCustom ItemsSource="{Binding Categories}" SelectedItem="{Binding CategorieChoisie}" DisplayMemberPath="Nom" Placeholder="Choisir une catégorie..." />
<custom:ComboBoxCustom x:Name="combo" Placeholder="Choisir..." IsDropDownOpen="True" />
```

**Avec des objets** (le texte affiché vient de la propriété `Nom`) :

```csharp
public record Categorie(string Nom);
combo.ItemsSource = new List<Categorie> { new("Documents"), new("Images"), new("Code") };
```

```xml
<custom:ComboBoxCustom x:Name="combo" DisplayMemberPath="Nom" />
```

---

### RadioButtonCustom

Un bouton radio : un cercle + un libellé. Un seul choix possible dans un groupe : les radios qui partagent le même `GroupName` (propriété héritée de `RadioButton`) se décochent entre elles.

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `GroupName` | `string` | `""` | Le nom du groupe (propriété de base de WPF). Les radios du même groupe s'excluent. |
| `IsChecked` | `bool?` | `False` | Coché ou pas (propriété de base de WPF, bindable). |
| `CheckColor` | `Brush` | Noir | La couleur du point au centre du cercle quand c'est coché. |
| `BoxSize` | `double` | `16` | La taille du cercle, en px. La pastille au centre grandit avec (la moitié de `BoxSize` : 8 px pour 16, 12 px pour 24). |
| `BoxSpacing` | `double` | `5` | L'espace entre le cercle et le texte, en px. |
| `BorderHover` | `Brush` | `#FF2997DE` | La couleur de la bordure du cercle au survol. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | La lueur. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |

```xml
<custom:RadioButtonCustom Content="Petit" GroupName="Taille" IsChecked="True" />
<custom:RadioButtonCustom Content="Moyen" GroupName="Taille" />
<custom:RadioButtonCustom Content="Grand" GroupName="Taille" />
```

### ProgressBarCustom

Une barre de progression : une piste + un remplissage + un pourcentage optionnel centré. Pour les téléchargements, les chargements, les objectifs.

**Utilisation de base** : tu poses `Maximum` (la valeur qui vaut 100 %, ex. : la taille totale du fichier) puis tu mets à jour `Value` en code (`maBarre.Value = 75;`) — la barre se remplit toute seule. Pour un téléchargement : `Maximum` = la taille totale en octets, `Value` = les octets reçus.

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `Value` | `double` | `0` | La valeur actuelle (bindable). Une valeur hors bornes ne fait pas déborder la barre (elle est bornée 0–100 %). |
| `Minimum` | `double` | `0` | La borne basse. |
| `Maximum` | `double` | `100` | La borne haute (la valeur qui vaut 100 %). Si `Maximum` = `Minimum`, la barre est vide. |
| `TrackBrush` | `Brush` | `#FF555555` | La couleur de la piste (le fond). |
| `FillBrush` | `Brush` | Cyan `#FF00D1FF` | La couleur du remplissage. |
| `CornerRadius` | `CornerRadius` | `6` (rectangle, coins légèrement arrondis) | Les coins arrondis de la barre (piste + remplissage). `0` = rectangle vif, `1000` = pilule (l'ancien défaut). |
| `ShowPercentage` | `bool` | `False` | Affiche le pourcentage au centre de la barre (arrondi à l'entier : « 42 % »). |
| `PercentageForeground` | `Brush` | Noir | La couleur du texte du pourcentage. |
| `BarHeight` | `double` | `18` | La hauteur de la barre, en px. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | La lueur. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |

```xml
<custom:ProgressBarCustom Value="42" Maximum="100" ShowPercentage="True" Width="300" />
<custom:ProgressBarCustom Value="30" Maximum="50" FillBrush="Green" TrackBrush="#FFDDDDDD" />
```

### CircularProgressBarCustom

Un anneau de progression : une piste circulaire + un arc de remplissage + un pourcentage optionnel au centre. Pour les téléchargements, les chargements, les objectifs — quand une barre ne suffit pas et qu'on veut un indicateur rond.

**Utilisation de base** : tu poses `Maximum` (la valeur qui vaut 100 %, ex. : la taille totale du fichier) puis tu mets à jour `Value` en code (`monAnneau.Value = 75;`) — l'arc se remplit tout seul. Pour un téléchargement : `Maximum` = la taille totale en octets, `Value` = les octets reçus. `Value` est bindable dans les deux sens (TwoWay par défaut) : un `Slider` peut piloter l'anneau par binding, ou par `ValueChanged` en code-behind.

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `Value` | `double` | `0` | La valeur actuelle (bindable, TwoWay). Une valeur hors bornes ne fait pas déborder l'arc (elle est bornée 0–100 %). |
| `Minimum` | `double` | `0` | La borne basse. |
| `Maximum` | `double` | `100` | La borne haute (la valeur qui vaut 100 %). Si `Maximum` = `Minimum`, l'anneau est vide (pas de division par zéro). |
| `TrackBrush` | `Brush` | `null` → gris `#FF555555` | La couleur de la piste (le cercle de fond). |
| `FillBrush` | `Brush` | `null` → cyan `#FF00D1FF` | La couleur de l'arc de remplissage. |
| `RingThickness` | `double` | `8` | L'épaisseur de l'anneau, en px. |
| `StartAngle` | `double` | `-90` (en haut) | L'angle de départ de l'arc, en degrés, sens horaire. `0` = à droite, `90` = en bas. |
| `ShowPercentage` | `bool` | `True` | Affiche le pourcentage au centre de l'anneau (arrondi à l'entier : « 42 % »). |
| `IsIndeterminate` | `bool` | `False` | Mode chargement : un arc qui tourne en boucle, sans % (la `Value` est ignorée). Pour un chargement dont on ne connaît pas la durée. Même animation que `ButtonCustom.IsLoading` (refaite en v34, l'ancien Storyboard ne tournait pas). |
| `PercentageForeground` | `Brush` | Noir | La couleur du texte du pourcentage. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | La lueur (sur la piste, le texte reste net). |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |

**Taille** : 120x120 par défaut. L'anneau s'adapte à la taille du contrôle — mets `Width` / `Height` en XAML pour changer (propriétés de base de WPF). Le texte du centre suit `FontSize` (hérité) : pour un gros anneau, mets `FontSize="24"` par exemple.

**Pas de `CornerRadius`** : un anneau n'a pas de coins — la propriété n'existe pas sur ce contrôle, c'est volontaire (note dans le `.cs`, RA4.5.a). **Pas de `Watermark`** non plus : un texte d'aide n'a pas de sens sur un indicateur de progression (RA4.5).

```xml
<custom:CircularProgressBarCustom Value="42" Maximum="100" ShowPercentage="True" />
<custom:CircularProgressBarCustom Value="30" Maximum="50" FillBrush="Green" TrackBrush="#FFDDDDDD" RingThickness="16" />
<custom:CircularProgressBarCustom Value="75" ShowPercentage="False" Width="180" Height="180" FontSize="24" />
```

### DatePickerCustom

Un champ de date : tape la date au clavier, ou clique sur l'icône calendrier pour choisir dans le calendrier (un vrai `Calendar` de WPF). La date tapée est validée quand on quitte le champ ou sur Entrée (format `DateFormat`, sinon date libre) ; une date invalide remet la date déjà choisie (pas celle d'aujourd'hui), et un champ **vide efface la date** (`SelectedDate` devient `null`).

**Fond avec une image** : pas besoin d'une propriété — le `Background` hérité accepte un `ImageBrush`. L'image est découpée aux coins arrondis du champ :

```xml
<custom:DatePickerCustom>
    <custom:DatePickerCustom.Background>
        <ImageBrush ImageSource="Images/fond.png" Stretch="UniformToFill" />
    </custom:DatePickerCustom.Background>
</custom:DatePickerCustom>
```

**Fond du calendrier avec une image** : même chose, mais sur `CalendarBackground` (c'est le fond de la Popup qui s'ouvre, pas du champ) :

```xml
<custom:DatePickerCustom>
    <custom:DatePickerCustom.CalendarBackground>
        <ImageBrush ImageSource="Images/fond.png" Stretch="UniformToFill" />
    </custom:DatePickerCustom.CalendarBackground>
</custom:DatePickerCustom>
```

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `SelectedDate` | `DateTime?` | `null` (pas de date) | La date choisie, à lire ou à poser en code (bindable, deux sens). |
| `DisplayDate` | `DateTime` | Aujourd'hui | Le mois affiché dans le calendrier. |
| `DateFormat` | `string` | `"dd/MM/yyyy"` | Le format de la date affichée dans le champ. |
| `Watermark` | `string` | `""` (pas d'aide) | Le texte d'aide quand aucune date n'est choisie. |
| `WatermarkColor` | `Brush` | Gris `#FF808080` | La couleur du texte d'aide. |
| `CornerRadius` | `CornerRadius` | `10` | Les coins arrondis du champ. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | La couleur de la bordure quand le champ a le focus. |
| `FirstDayOfWeek` | `DayOfWeek` | `Monday` | Le premier jour de la semaine dans le calendrier = la **première colonne** (`Monday` : lun. mar. mer… ; `Sunday` : dim. lun. mar…). En français, lundi est déjà le premier jour par défaut — avec le défaut, on ne voit pas de différence. |
| `CalendarIconColor` | `Brush` | `null` (= `Foreground`) | La couleur de l'icône calendrier (le petit calendrier à droite du champ). |
| `CalendarBackground` | `Brush` | `null` (blanc) | Le fond du calendrier qui s'ouvre (la Popup). Le calendrier lui-même suit aussi ce fond (plus de bordure blanche quand on change la couleur). Accepte aussi une image (`ImageBrush`), comme le fond du champ. |
| `IsDropDownOpen` | `bool` | `False` | Ouvre/ferme le calendrier (bindable, en code). |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | La lueur. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |

```xml
<custom:DatePickerCustom SelectedDate="2026-12-25" DateFormat="dd/MM/yyyy" Watermark="Choisir une date..." />
```

### TabControlCustom

Des onglets : une barre d'onglets + une zone de contenu. C'est un vrai `TabControl` de WPF dessous (tout le comportement est hérité : `Items`, `SelectedIndex` / `SelectedItem`, `SelectionChanged`, clavier/flèches) — on ne refait que le style.

**Comment ça marche** : tu ajoutes des onglets en XAML avec `<TabItem Header="...">...</TabItem>`. L'onglet sélectionné s'affiche, les autres sont cachés. Pour changer d'onglet en code : `SelectedIndex = 1;` (0 = le premier) ou `SelectedItem = monOnglet;`. `TabPosition` place la barre en haut (`Top`, défaut), en bas (`Bottom`), à gauche (`Left`) ou à droite (`Right`) — à gauche et à droite, les onglets sont verticaux.

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `TabPosition` | `TabPosition` | `Top` | La position de la barre d'onglets : `Top` / `Bottom` / `Left` / `Right` (comme `Visibility` : des options prédéfinies). |
| `TabCornerRadius` | `CornerRadius` | `8` | Les coins arrondis des onglets et de la zone de contenu. |
| `SelectedTabBackground` | `Brush` | Cyan `#FF00D1FF` | Le fond de l'onglet sélectionné. |
| `SelectedTabForeground` | `Brush` | Noir | Le texte de l'onglet sélectionné. |
| `UnselectedTabBackground` | `Brush` | `#FF2D2D2D` | Le fond des onglets non sélectionnés. |
| `UnselectedTabForeground` | `Brush` | Blanc | Le texte des onglets non sélectionnés. |
| `TabBorderBrush` | `Brush` | `#FF404040` | La bordure des onglets. |
| `ContentBackground` | `Brush` | Blanc | Le fond de la zone de contenu. |
| `ContentBorderBrush` | `Brush` | `#FF404040` | La bordure de la zone de contenu. |
| `TabPadding` | `Thickness` | `12,6` | La marge intérieure de chaque onglet. |
| `TabFontSize` | `double` | `14` | La taille du texte des onglets. |
| `TabFontWeight` | `FontWeight` | `Normal` | La graisse du texte des onglets (`Normal`, `Bold`, `SemiBold`…). |
| `TabHeight` | `double` | `32` | La hauteur des onglets, en px. Les onglets ne sont plus coupés. |
| `TabBackground` | `Brush` | `null` (transparent) | Le fond de la barre d'onglets. |
| `TabSpacing` | `double` | `4` | L'espace entre deux onglets, en px, **dans le sens de la barre** : à gauche et à droite de chaque onglet en `Top` / `Bottom`, en haut et en bas en `Left` / `Right` (la taille des onglets n'est pas touchée, ils ne sont plus coupés). |
| `SelectedTabBorderBrush` | `Brush` | `null` (= `TabBorderBrush`) | La bordure de l'onglet sélectionné. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | La lueur (sur la zone de contenu, pas sur les onglets). |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |

```xml
<custom:TabControlCustom TabPosition="Top" SelectedTabBackground="#FF00D1FF">
    <TabItem Header="Accueil">
        <TextBlock Text="Bienvenue sur l'accueil." />
    </TabItem>
    <TabItem Header="Paramètres">
        <TextBlock Text="Ici, les paramètres." />
    </TabItem>
</custom:TabControlCustom>
```

### ExpanderCustom

Une section repliable : un en-tête cliquable (titre + flèche ▸ / ▾) et un contenu qui se déplie / se replie. Pour les paramètres, les détails, les sections avancées.

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `Header` | `object` | `null` | Le titre de l'en-tête (texte ou contenu). |
| `HeaderBackground` | `Brush` | `null` (transparent) | La couleur du bandeau de l'en-tête. |
| `HeaderForeground` | `Brush` | Noir | La couleur du texte de l'en-tête. |
| `HeaderFontSize` | `double` | `14` | La taille du texte de l'en-tête. |
| `HeaderFontWeight` | `FontWeight` | `SemiBold` | La graisse du texte de l'en-tête. |
| `IsExpanded` | `bool` | `False` | Déplié ou replié (bindable, deux sens). À lire et à changer en code. |
| `ExpandDirection` | `ExpandDirection` | `Down` | Le sens du dépliage : `Down` (le contenu s'ouvre sous l'en-tête) ou `Up` (au-dessus). |
| `ArrowColor` | `Brush` | Noir | La couleur de la flèche (▸ / ▾ / ▴). |
| `ContentPadding` | `Thickness` | `0,8,0,0` | La marge autour du contenu déplié. |
| `CornerRadius` | `CornerRadius` | `10` | Les coins arrondis de la section. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | La lueur. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |

```xml
<custom:ExpanderCustom Header="Détails" IsExpanded="True">
    <TextBlock Text="Le contenu caché." />
</custom:ExpanderCustom>
```

### RatingCustom

Une note par étoiles : clique sur une étoile pour choisir la note, survole pour prévisualiser (HoverBrush). Pour les avis, les sondages, les favoris. Les étoiles sont dessinées en code (pas d'image) : elles suivent StarSize.

**Utilisation de base** : tu poses `Maximum` (le nombre d'étoiles) puis tu lis ou tu mets `Value` en code (`maNote.Value = 4;` — les étoiles suivent toutes seules). Pour récupérer la note quand l'utilisateur clique, écoute `ValueChanged`.

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `Value` | `double` | `0` | La note actuelle (bindable dans les deux sens). Bornée à 0–Maximum, arrondie à l'entier (ou au 0,5 si `AllowHalfStars`). Un NaN devient 0. |
| `Maximum` | `int` | `5` | Le nombre d'étoiles (minimum 1). Si `Maximum` descend sous `Value`, `Value` est bornée. |
| `AllowHalfStars` | `bool` | `False` | Autorise les demi-étoiles : clic sur la moitié gauche d'une étoile = +0,5. |
| `IsReadOnly` | `bool` | `False` | Affichage seul : pas de clic, pas de prévisualisation au survol, pas de clavier. |
| `StarSize` | `double` | `24` | La taille d'une étoile, en px (largeur = hauteur). |
| `StarSpacing` | `double` | `4` | L'espacement horizontal entre deux étoiles, en px (pas d'espacement après la dernière). |
| `StarShape` | `RatingShape` | `Star` | La forme des icônes : `Star` (étoile), `Heart` (cœur), `Circle` (rond), `Diamond` (losange), `Chili` (piment), `Flame` (flamme), `Lightning` (éclair). Pour autre chose que du ranking (des cœurs pour des favoris, des piments pour le niveau d'épice). |
| `FilledBrush` | `Brush` | `null` = or | La couleur des étoiles remplies. |
| `EmptyBrush` | `Brush` | `null` = gris clair | La couleur des étoiles vides. |
| `HoverBrush` | `Brush` | `null` = `FilledBrush`, sinon or | La couleur de la prévisualisation au survol. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | La lueur autour des étoiles. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |
| `ValueChanged` | événement | — | Se déclenche quand `Value` change (clic, clavier, ou code), avec l'ancienne et la nouvelle valeur. |

**Pas de `CornerRadius` (volontaire, RA4.5.a)** : ce contrôle n'a pas de rectangle à arrondir (que des étoiles). **Pas de `Watermark` (RA4.5)** : il n'y a pas de texte à saisir. **Pas de `Foreground` / `Background` par défaut** : les étoiles ont leurs propres retombées neutres (or / gris clair) et le fond reste transparent pour que toute la surface reçoive les clics. **`BorderBrush` = le contour de chaque icône** (`null` par défaut = pas de contour), `BorderThickness` = son épaisseur (1 si `BorderBrush` posée mais épaisseur à 0) — il suit la forme de l'icône, même un cœur.

**Clavier** (en plus de la souris) : flèches droite / haut = +1 (ou +0,5 avec `AllowHalfStars`), flèches gauche / bas = −1, Début = 0, Fin = `Maximum`. Bloqué quand `IsReadOnly`.

```xml
<custom:RatingCustom Value="3" Maximum="5" />
<custom:RatingCustom Value="3.5" Maximum="5" AllowHalfStars="True" />
<custom:RatingCustom Value="4" IsReadOnly="True" />
<custom:RatingCustom Value="4" FilledBrush="Orange" EmptyBrush="#FF777777" HoverBrush="Red" ValueChanged="MaNote_ValueChanged" />
<custom:RatingCustom Value="4" StarShape="Heart" BorderBrush="Red" BorderThickness="2" />
<custom:RatingCustom Value="3" StarShape="Chili" /> <!-- piment, flamme : StarShape="Flame", éclair : StarShape="Lightning" -->
```

```csharp
// En code : mettre la note, ou la récupérer.
maNote.Value = 4;
double note = maNote.Value;

// Réagir quand l'utilisateur clique sur une étoile.
private void MaNote_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
{
    txtResultat.Text = "Note : " + e.NewValue;
}
```

### FilePickerCustom

Un champ qui affiche le chemin d'un fichier + un bouton « Parcourir… » qui ouvre la boîte de dialogue Windows. Si tu annules la boîte de dialogue, rien ne change. Le chemin choisi est dans `SelectedFilePath` (lisible et modifiable en code, bindable), et l'événement `FilePicked` est déclenché quand un fichier est choisi.

| Propriété | Type | Défaut | Ce que ça fait |
|---|---|---|---|
| `SelectedFilePath` | `string` | `""` | Le chemin complet du fichier choisi. TwoWay : lisible, modifiable en code, bindable. `null` est ramené à `""`. |
| `Filter` | `string` | `"Tous les fichiers\|*.*"` | Filtre de la boîte de dialogue, au format Windows (`"Nom\|*.ext\|Nom\|*.ext"`). |
| `DialogTitle` | `string` | `"Choisir un fichier"` | Titre qui s'affiche en haut de la fenêtre Windows quand on clique sur « Parcourir… » (la barre de titre de la boîte de dialogue). |
| `Mode` | `FilePickerMode` | `Open` | `Open` = OpenFileDialog (choisir un fichier qui existe), `Save` = SaveFileDialog (« Enregistrer sous... »). |
| `DefaultExt` | `string` | `null` | Extension proposée en mode Save (ex. : `"json"` — avec ou sans le point). Si le nom tapé n'a pas d'extension, Windows ajoute celle-ci (si `AddExtension` est vrai). `null` = Windows propose `.txt`. |
| `AddExtension` | `bool` | `True` | En mode Save, ajoute automatiquement l'extension si le nom tapé n'en a pas (comportement standard de Windows). |
| `ButtonContent` | `object` | `"Parcourir…"` | Contenu du bouton. `object` : un texte, ou une image. |
| `InitialDirectory` | `string` | `null` | Dossier ouvert par la boîte de dialogue au départ. `null` = Windows choisit, ou le dossier du fichier déjà choisi. |
| `IsEditable` | `bool` | `False` | `True` = on peut taper / coller un chemin à la main (SelectedFilePath se met à jour à chaque lettre). `False` = lecture seule, choix par la boîte de dialogue. |
| `ShowTextBox` | `bool` | `True` | `False` = on cache la zone de texte, il ne reste que le bouton (il s'étire sur toute la largeur, marge à 0, cadre du champ masqué, CornerRadius complet). Pratique pour « Enregistrer sous... ». |
| `Watermark` | `string` | `"Aucun fichier choisi"` | Texte d'aide quand aucun fichier n'est choisi. |
| `WatermarkColor` | `Brush` | gris `#FF808080` | Couleur du texte d'aide. |
| `CornerRadius` | `CornerRadius` | `10` | Coins arrondis du champ. Le bouton suit les coins de droite. |
| `FocusedBorderBrush` | `Brush` | `null` (= BorderBrush) | Bordure quand le champ a le focus. |
| `HoverBackground` | `Brush` | `null` (= Background) | Fond du champ quand la souris est dessus. |
| `HoverBorderBrush` | `Brush` | `null` (= BorderBrush) | Bordure du champ quand la souris est dessus. |
| `ButtonBackground` | `Brush` | gris clair `#FFF0F0F0` | Fond du bouton « Parcourir… ». |
| `ButtonHoverBackground` | `Brush` | `null` (= gris `#FFE0E0E0`) | Fond du bouton quand la souris est dessus. |
| `ButtonForeground` | `Brush` | `null` (= Foreground) | Couleur du texte du bouton. |
| `Neon` | `bool` | `False` | Lueur autour du champ (sur la bordure, le texte reste net). |
| `NeonColor` | `Color` | `Cyan` | Couleur de la lueur. |
| `NeonRadius` | `double` | `20` | Taille de la lueur. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |

Propriétés héritées de `Control` (déjà dans WPF, pas de doublon — RA4.1) : `Background` (blanc par défaut), `BorderBrush` (`#FFABADB3`), `BorderThickness` (`1`), `Foreground` (noir par défaut — posé avec `SetValue`, RA5.4 : un attribut XAML reprend le dessus, un `Setter` de `Style` non), `FontSize`, `Padding`, `IsEnabled`.

```xml
<custom:FilePickerCustom Watermark="Aucun fichier choisi" FilePicked="MonPicker_FilePicked" />
<custom:FilePickerCustom Filter="Images|*.png;*.jpg;*.jpeg" DialogTitle="Choisis une image" />
<custom:FilePickerCustom Mode="Save" DialogTitle="Enregistrer sous..." Filter="Texte|*.txt|Tous les fichiers|*.*" />
<custom:FilePickerCustom ButtonContent="Choisir..." IsEditable="True" />
<custom:FilePickerCustom Mode="Save" DefaultExt="json" Filter="Fichiers JSON|*.json" />
<custom:FilePickerCustom Mode="Save" ShowTextBox="False" ButtonContent="Enregistrer sous..." />
```

**Récupérer le chemin en code :**

```csharp
// Dans le handler FilePicked (choix dans la boîte de dialogue) :
private void MonPicker_FilePicked(object sender, RoutedEventArgs e)
{
    string chemin = monPicker.SelectedFilePath;
    // ... ouvrir le fichier, l'afficher, le copier, etc.
}

// Ou n'importe quand (bouton, sauvegarde, ...) :
string chemin = monPicker.SelectedFilePath;
if (string.IsNullOrEmpty(chemin)) { /* aucun fichier choisi */ }
```

**Cas d'application — choisir une image de profil et l'afficher :** un `FilePickerCustom` avec `Filter="Images|*.png;*.jpg;*.jpeg"`, `DialogTitle="Choisis ta photo de profil"`, et dans le handler `FilePicked`, on met le chemin dans un contrôle `Image` (`new BitmapImage(new Uri(chemin))`). Le filtre empêche de choisir autre chose qu'une image, l'annulation ne change rien, et le chemin reste disponible dans `SelectedFilePath` pour l'enregistrer ensuite (en base de données, par exemple). Voir la page `FilePickerCustom` de la vitrine (carte « Filter + FilePicked »).

**Ce que le contrôle n'a volontairement PAS (RA4.5.a) :** pas de bouton X pour effacer — un chemin s'efface en choisissant un autre fichier, ou en mettant `SelectedFilePath = ""` en code. Pas de propriété d'icône — `ButtonContent` accepte déjà n'importe quel contenu (texte ou image). **Note :** un chemin tapé à la main (`IsEditable="True"`) ne déclenche **pas** `FilePicked` : cet événement veut dire « un fichier a été choisi dans la boîte de dialogue ». Pour réagir à un chemin tapé, observe `SelectedFilePath` (binding ou callback).

### ColorPickerCustom

Un sélecteur de couleur. Le champ montre la couleur choisie — un aperçu (rectangle) et son code hex — visibles même quand la Popup est fermée. Au clic, une `Popup` s'ouvre (une fenêtre flottante) : une palette de couleurs prédéfinies (cliquables), trois curseurs R / V / B (0-255, avec leur valeur) et un champ Hex (`#RRGGBB`). La Popup suit le champ quand on défile, se ferme sur Échap / clic ailleurs / sélection d'une couleur prédéfinie, et on peut naviguer au clavier dès l'ouverture (Bas / Entrée / Espace pour ouvrir, Échap pour fermer).

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `SelectedColor` | `Color` | Noir | La couleur choisie (bindable dans les deux sens). Changer la valeur en code met à jour les curseurs, le champ Hex et l'aperçu. |
| `PresetColors` | `ObservableCollection<Color>` | 16 couleurs | La palette de couleurs prédéfinies (cliquables dans la Popup). On peut ajouter / retirer des couleurs en code, la palette se reconstruit toute seule. Chaque picker a sa propre collection. |
| `IsDropDownOpen` | `bool` | `False` | Ouvre/ferme la Popup (bindable, en code). |
| `CornerRadius` | `CornerRadius` | `10` | Les coins arrondis du champ, de la Popup et de l'aperçu. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | La couleur de la bordure quand le champ a le focus (gardée tant que la Popup est ouverte). |
| `HexWatermark` | `string` | `"#RRGGBB"` | Le texte d'aide du champ Hex, dans la Popup. Il apparaît seulement quand le champ Hex est vide (quand on efface son contenu pour taper un nouveau code). |
| `HexWatermarkColor` | `Brush` | Gris `#FF808080` | La couleur du texte d'aide du champ Hex. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | La lueur. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |

**Événement :** `ColorChanged` — déclenché quand la couleur change, d'où que vienne le changement (palette, curseur, champ Hex, code ou binding). `e.OldColor` / `e.NewColor` donnent l'ancienne et la nouvelle couleur. Levée une seule fois par changement.

**Pas de `Watermark` sur le champ principal — c'est volontaire** (RA4.5.a) : le champ montre toujours une couleur (aperçu + hex), il n'est jamais « vide », un texte d'aide n'y aurait aucun sens. Le Watermark est sur le champ Hex de la Popup (`HexWatermark`).

```xml
<custom:ColorPickerCustom SelectedColor="Red" Width="320" Height="42" />
<custom:ColorPickerCustom x:Name="picker" SelectedColor="#FF00D1FF" ColorChanged="Picker_ColorChanged" />
```

**Récupérer la valeur en XAML** (le fond d'un autre contrôle suit la couleur — il faut le converter, en ressource de la fenêtre) :

```xml
<Window.Resources>
    <custom:ColorToBrushConverter x:Key="CouleurVersPinceau" />
</Window.Resources>

<Border Background="{Binding SelectedColor, ElementName=picker, Converter={StaticResource CouleurVersPinceau}}" />
```

**Récupérer / poser la valeur en code-behind :**

```csharp
Color couleur = picker.SelectedColor;          // lire
picker.SelectedColor = Colors.Green;           // écrire (les curseurs, le Hex et l'aperçu suivent)
picker.ColorChanged += (s, e) => { /* e.NewColor, e.OldColor */ };
string hex = ColorPickerCustom.ToHex(picker.SelectedColor); // "#RRGGBB"
```

**Palette prédéfinie custom** (en code, pas en XAML) :

```csharp
picker.PresetColors = new ObservableCollection<Color>
{
    Colors.Red, Colors.Green, Colors.Blue, Colors.Yellow
};
```

**Champ Hex :** on tape `#RRGGBB` (ou `RRGGBB`, ou la forme courte `#RGB`), Entrée ou perte de focus pour valider. Un code invalide est refusé : le champ reprend la couleur courante, rien n'est perdu. Échap annule la frappe et referme la Popup.

### TimePickerCustom

Un champ d'heure : tape l'heure au clavier, ou clique sur l'icône horloge pour choisir
avec les flèches + / − (heures et minutes) dans le sélecteur qui s'ouvre (une `Popup`).
Le pendant du `DatePickerCustom`, pour les heures. L'heure tapée est validée quand on
quitte le champ ou sur Entrée (format `TimeFormat`, sinon heure libre) ; une heure
invalide remet l'heure déjà choisie (pas 00:00), et un champ **vide efface l'heure**
(`SelectedTime` devient `null`). Dans le champ, les flèches haut / bas du clavier
changent les minutes d'un pas (`MinuteStep`).

**Fond avec une image** : pas besoin d'une propriété — le `Background` hérité accepte un
`ImageBrush`. L'image est découpée aux coins arrondis du champ :

```xml
<custom:TimePickerCustom>
    <custom:TimePickerCustom.Background>
        <ImageBrush ImageSource="Images/fond.png" Stretch="UniformToFill" />
    </custom:TimePickerCustom.Background>
</custom:TimePickerCustom>
```

**Fond du sélecteur avec une image** : même chose, mais sur `PopupBackground` (c'est le
fond de la Popup qui s'ouvre, pas du champ) :

```xml
<custom:TimePickerCustom>
    <custom:TimePickerCustom.PopupBackground>
        <ImageBrush ImageSource="Images/fond.png" Stretch="UniformToFill" />
    </custom:TimePickerCustom.PopupBackground>
</custom:TimePickerCustom>
```

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `SelectedTime` | `TimeSpan?` | `null` (pas d'heure) | L'heure choisie, à lire ou à poser en code (bindable, deux sens). |
| `TimeFormat` | `string` | `"HH:mm"` | Le format de l'heure affichée dans le champ. `"HH:mm:ss"` affiche aussi les secondes, `"hh:mm tt"` passe en 12 h (02:30 PM). Le format passe par `DateTime` (en `InvariantCulture`) : `TimeSpan` n'accepte que `"hh"` et planterait sur `"HH"`. |
| `Watermark` | `string` | `""` (pas d'aide) | Le texte d'aide quand aucune heure n'est choisie. |
| `WatermarkColor` | `Brush` | Gris `#FF808080` | La couleur du texte d'aide. |
| `CornerRadius` | `CornerRadius` | `10` | Les coins arrondis du champ et du cadre du sélecteur. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | La couleur de la bordure quand le champ a le focus (gardée tant que le sélecteur est ouvert). |
| `ClockIconColor` | `Brush` | `null` (= `Foreground`) | La couleur de l'icône horloge (la petite horloge à droite du champ). |
| `PopupBackground` | `Brush` | `null` (blanc) | Le fond du sélecteur d'heure qui s'ouvre (la Popup). Accepte aussi une image (`ImageBrush`), comme le fond du champ. |
| `IsDropDownOpen` | `bool` | `False` | Ouvre/ferme le sélecteur (bindable, en code). |
| `MinuteStep` | `int` | `1` | Le pas des flèches des minutes, en minutes (1 = une minute à la fois, 15 = par quarts d'heure). Borné à 1..60 au moment de l'utilisation. |
| `PopupForeground` | `Brush` | `null` (= `Foreground`) | La couleur du texte dans le sélecteur d'heure (la Popup : nombres et séparateurs « : » / « . », flèches ▲ / ▼ comprises). |
| `MillisecondStep` | `int` | `100` | Le pas des flèches des millisecondes, en millisecondes (100 = un dixième de seconde à la fois). Borné à 1..1000 au moment de l'utilisation. Ne sert que si le format contient les millisecondes (`"fff"`). |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | La lueur. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |

```xml
<custom:TimePickerCustom SelectedTime="14:30:00" TimeFormat="HH:mm" Watermark="Choisir une heure..." />
```

**Événement :** `TimeChanged` — déclenché quand l'heure change (flèches du sélecteur,
saisie au clavier, flèches haut / bas dans le champ, ou code), avec l'ancienne et la
nouvelle heure (`TimeSpan?`, `null` = pas d'heure).

**Les flèches bouclent** : 23 + 1 h = 00 h, 23:59 + 1 min = 00:00. Quand rien n'est
choisi, le sélecteur montre 00:00 comme point de départ (juste l'affichage,
`SelectedTime` reste `null` tant qu'on ne touche pas à une flèche).

**Les secondes et les millisecondes** : quand le `TimeFormat` les contient (`"HH:mm:ss"`, `"HH:mm:ss.fff"`), la Popup ajoute une colonne secondes (flèches par 1 s) et une colonne millisecondes (flèches par `MillisecondStep`, 100 ms par défaut). Sinon, elles sont conservées telles quelles quand on utilise les flèches (elles ne sont modifiables qu'en tapant dans le champ).

**Ce que le contrôle n'a volontairement PAS (RA4.5.a) :** pas de `IsReadOnly` (comme le
`DatePickerCustom` : on verrouille avec `IsEnabled = False`) ; pas de `HoverBackground` /
`PressedBackground` (le bouton horloge a son voile de survol intégré, comme le bouton
calendrier du `DatePickerCustom`) ; pas de `DisplayTime` (l'équivalent du `DisplayDate`
du `DatePickerCustom` : la Popup n'a pas de « mois affiché », elle montre toujours
l'heure choisie, ou 00:00 si rien n'est choisi) ; pas de `ShowSeconds` (les secondes ne
s'affichent que si le `TimeFormat` les contient).
### TagBoxCustom

Un champ de tags (pastilles) : on tape un mot, Entrée ou virgule, et le mot devient une pastille avec un X pour l'enlever. Backspace sur le champ vide enlève le dernier tag. Le champ se vide après chaque ajout (seulement si au moins un tag a été ajouté). Si on colle « farine, sucre, beurre » puis Entrée, la virgule sépare : ça fait 3 tags d'un coup. Le champ grandit en hauteur quand les pastilles s'enroulent sur plusieurs lignes.

**Utilisation de base** : tu poses `Watermark` (le texte d'aide), puis tu lis `Tags` en code (`foreach (string tag in monTagBox.Tags)`) pour enregistrer les tags — par exemple les catégories d'un document, en base de données. Pour réagir à chaque ajout / retrait, écoute `TagAdded` / `TagRemoved` (`e.Tag` = le tag).

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `Tags` | `ObservableCollection<string>` | collection vide | La liste des tags (bindable dans les deux sens). On peut ajouter / retirer en code, les pastilles se reconstruisent toutes seules. Chaque contrôle a sa propre collection. |
| `Watermark` | `string` | `""` | Texte d'aide quand il n'y a aucun tag et que le champ est vide. |
| `WatermarkColor` | `Brush` | gris `#FF808080` | Couleur du texte d'aide (toujours un peu transparent, opacité 0,6). |
| `CornerRadius` | `CornerRadius` | `10` | Coins arrondis du champ. |
| `FocusedBorderBrush` | `Brush` | `null` (= BorderBrush) | Bordure quand le champ a le focus. |
| `TagBackground` | `Brush` | `null` = gris clair | Fond des pastilles. |
| `TagForeground` | `Brush` | `null` = Foreground | Couleur du texte des pastilles (et de leur X). |
| `TagCornerRadius` | `CornerRadius` | `6` | Coins arrondis des pastilles (6 par défaut — moins rond que la pilule ; 1000 = pilule). |
| `TagSpacing` | `double` | `6` | Espacement entre deux pastilles (en px), et entre la dernière pastille et le champ. |
| `AllowDuplicates` | `bool` | `False` | Vrai = deux fois le même tag accepté. Faux = le doublon est refusé (le texte reste dans le champ). Comparaison exacte (sensible à la casse). |
| `MaxTags` | `int` | `0` | Nombre maximum de tags. 0 = illimité. Au-delà, le tag est refusé (le texte reste dans le champ). Appliqué seulement par `TryAddTag` (clavier) : un `Tags.Add` direct en code contourne la limite. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | La lueur autour du champ. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |
| `TagAdded` / `TagRemoved` | événements | — | Se déclenchent quand un tag est ajouté / enlevé (clavier, X de la pastille, ou `Tags.Add` / `Tags.Remove` en code), avec `e.Tag`. |

**Pas de `ShowClearButton` (volontaire, RA4.5.a)** : chaque pastille a déjà son propre X ; un X global effacerait tous les tags d'un coup. Pour tout effacer en code : `monTagBox.Tags.Clear()`. **Pas de propriété `Text` / `InputText` (volontaire)** : le texte en cours de frappe est transitoire, il devient un tag à Entrée ou à la virgule ; `Tags` est la seule source de vérité. **Pas de `IsReadOnly` (volontaire)** : pas demandé pour la v37 — `IsEnabled = False` grise le contrôle pour un affichage seul.

**Clavier** : Entrée ou virgule = ajoute le tag, Backspace sur champ vide = enlève le dernier tag. Le focus va au champ de saisie quand on clique n'importe où sur le contrôle (ou avec Tab).

```xml
<custom:TagBoxCustom Watermark="Ajoute un tag..." />
<custom:TagBoxCustom Watermark="Catégories..." TagBackground="#FFD6EAF8" TagForeground="#FF1A5276" TagCornerRadius="6" TagAdded="MesTags_TagAdded" />
```

```csharp
// En code : ajouter, enlever, ou lire tous les tags.
bool ajoute = monTagBox.TryAddTag("C#"); // faux si doublon (AllowDuplicates = False) ou limite MaxTags atteinte
monTagBox.Tags.Remove("WPF");
foreach (string tag in monTagBox.Tags) { /* enregistrer tag en base... */ }

// Réagir à chaque ajout / retrait.
private void MesTags_TagAdded(object sender, TagEventArgs e)
{
    txtResultat.Text = "Ajouté : " + e.Tag;
}
```

**Cas d'application — les catégories d'un document (RépertoireDeCode) :** un seul `TagBoxCustom` remplace une ListBox + un TextBox + un bouton « Ajouter » + un bouton « Enlever ». On tape la catégorie, Entrée, c'est rangé ; le X enlève. À la sauvegarde, on lit `Tags` et on enregistre chaque catégorie. Voir la page `TagBoxCustom` de la vitrine (carte « Catégories d'un document »).
### ToastCustom

Un petit message dans un coin de la fenêtre : un titre, un texte, un X pour le fermer. Il reste
affiché jusqu'au X, ou il disparaît tout seul après un temps (`Duration`) — avec une barre qui se
vide en option (`ShowProgressBar`). Un clic dessus le ferme (événement `Click`). On le pose dans
le `Grid` racine de la fenêtre : il s'aligne tout seul dans le coin choisi (`Position`).

**Utilisation de base** : tu poses `Title` et `Message`, puis tu ouvres avec `IsOpen = true`
(en XAML ou en code). Pour une confirmation qui disparaît toute seule, mets `Duration = 4` ;
pour une erreur qui doit rester, laisse `Duration = 0`.

| Propriété | Type | Défaut | Ce que ça fait |
|---|---|---|---|
| `Title` | `string` | `""` (vide) | Le titre du toast (en gras, en haut). Ligne masquée tant qu'il n'y a pas de titre. |
| `Message` | `string` | `""` (vide) | Le texte du toast (sous le titre, retour à la ligne automatique). Ligne masquée tant qu'il n'y a pas de texte. |
| `IsOpen` | `bool` | `False` | Vrai = le toast est affiché, faux = il est caché. Le mettre à faux le ferme (et lève `Closed`). |
| `Duration` | `double` | `0` | Durée d'affichage en secondes. 0 = reste affiché jusqu'au X. Une valeur négative est ramenée à 0. Changer `Duration` pendant que le toast est ouvert relance le compte à rebours. |
| `ShowProgressBar` | `bool` | `True` | Affiche la barre qui se vide pendant `Duration`. Elle n'apparaît que si une durée est posée (`Duration > 0`) et que le toast est ouvert. Une fois vide, le toast disparaît. |
| `Position` | `ToastPosition` | `BottomLeft` | Le coin : `BottomLeft` (bas-gauche), `BottomRight`, `TopLeft`, `TopRight`. Le contrôle s'aligne tout seul (+ marge de 16 px au bord). |
| `ShowCloseButton` | `bool` | `True` | Affiche le bouton X. Faux : pas de X, le toast ne se ferme que par un clic dessus, par la fin de `Duration`, ou en code. |
| `TitleForeground` | `Brush` | `null` = `Foreground` | La couleur du titre. |
| `MessageForeground` | `Brush` | `null` = `Foreground` | La couleur du texte. |
| `Background` | `Brush` | Blanc | Le fond du toast (hérité de `Control`, posé par défaut à blanc). |
| `CornerRadius` | `CornerRadius` | `8` | L'arrondi des coins. 0 = coins vifs. |
| `BorderBrush` / `BorderThickness` | `Brush` / `Thickness` | `#FFABADB3` / `1` | Le contour du toast (hérités de `Control`). |
| `ProgressBarBrush` | `Brush` | `null` = `Foreground` | La couleur de la barre qui se vide. La piste se règle avec `ProgressTrackBrush`. |
| `ProgressBarHeight` | `double` | `4` | La hauteur de la barre qui se vide, en px. |
| `ProgressTrackBrush` | `Brush` | `null` (= gris clair `#FFE5E5E5`) | Le fond de la piste de la barre qui se vide (le fond derrière le remplissage). |
| `ProgressBarCornerRadius` | `CornerRadius` | `2` | Les coins arrondis de la barre qui se vide (piste + remplissage). `0` = coins vifs. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | La lueur autour du toast. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |

| Événement | Déclenché quand... |
|---|---|
| `Click` | On **clique sur le toast** (n'importe où sauf sur le X). Le clic ferme le toast juste après. Le X ferme sans lever `Click`. |
| `Closed` | Le toast **disparaît** (clic dessus, clic sur le X, fin de `Duration`, ou `IsOpen` mis à faux en code). |

**Pas de propriété `Opacity` (volontaire, RA4.1)** : c'est la propriété héritée `Opacity` de
`UIElement` (0 = invisible, 1 = opaque) — elle marche déjà, inutile d'en refaire une.
**Pas de `Watermark` (RA4.5.a)** : il n'y a pas de texte à saisir. **Pas de
`FocusedBorderBrush`** : ce n'est pas un champ de saisie, il ne prend pas le focus. **Pas de
`HoverBackground` / `PressedBackground`** : le clic ferme le toast, il n'y a pas d'état survol /
pressé à colorer. **`Foreground` noir posé avec `SetValue` (RA5.4)** : un attribut XAML reprend
le dessus, mais un `Setter` de `Style` ne peut pas l'écraser — comme les autres contrôles de la
librairie. **`Position` pose aussi `Margin` (16 px)** : pour un autre écart au bord, mets
`Margin` après `Position` dans le XAML. **Largeur** : `MinWidth` 240 / `MaxWidth` 400 par défaut
(`SetCurrentValue`, un `Width` en XAML reprend le dessus).

```xml
<custom:ToastCustom Title="Fichier enregistré" Message="Ton document est sauvegardé." Duration="4" IsOpen="True" />
<custom:ToastCustom Title="Erreur" Message="Impossible d'ouvrir le fichier." Duration="0" Background="#FFFDE8E8" TitleForeground="Red" IsOpen="True" />
<custom:ToastCustom Title="Rappel" Message="En haut à droite." Position="TopRight" Duration="8" IsOpen="True" />
```

```csharp
// En code : ouvrir / fermer.
monToast.IsOpen = true;
monToast.IsOpen = false;

// Réagir au clic (le toast s'est déjà fermé quand le handler tourne).
private void MonToast_Click(object sender, RoutedEventArgs e)
{
    // Ex. : rouvrir la page concernée.
}

// Réagir à la disparition (clic, X, fin de Duration, ou IsOpen = false en code).
private void MonToast_Closed(object sender, RoutedEventArgs e)
{
    // Ex. : enchaîner un autre toast.
}
```
### AutoCompleteBoxCustom

Un champ de saisie qui propose des suggestions pendant qu'on tape. C'est un
`TextBox` (il en hérite, comme `SearchBoxCustom`) avec une liste de
suggestions en `Popup` en dessous, filtrée à chaque frappe, insensible à la
casse. Champ vide = toutes les suggestions (jusqu'à `MaxSuggestions`) : on
voit les choix dès le focus. Flèches Haut/Bas pour naviguer (la première
suggestion est surlignée d'emblée), Entrée pour choisir, Échap pour fermer,
clic sur une suggestion pour la choisir ; Bas quand la liste est fermée la
rouvre. La Popup suit le champ quand on défile et se ferme sur clic ailleurs.
Choisir une suggestion pose le `Text` (curseur à la fin) et lève
`SuggestionSelected` avec l'objet choisi (`e.Suggestion`).

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `Text` | `string` | `""` | Le texte du champ (hérité de `TextBox`, bindable dans les deux sens). C'est LA propriété à lire pour récupérer la valeur. |
| `ItemsSource` | `IEnumerable` | `null` | La liste des éléments à proposer. Sans elle, pas de suggestions : le champ est un `TextBox` normal. Se pose en code (`monChamp.ItemsSource = villes;`). |
| `DisplayMemberPath` | `string` | `null` (= `ToString()`) | La propriété à afficher pour chaque élément (ex. `"Nom"`), quand la liste contient des objets. |
| `FilterMode` | `AutoCompleteFilterMode` | `Contains` | Comment le texte filtre : `Contains` (la suggestion contient le texte) ou `StartsWith` (elle commence par le texte). |
| `MaxSuggestions` | `int` | `0` (= pas de limite) | Le nombre max de suggestions affichées. Un nombre négatif = pas de limite, comme 0. |
| `IsDropDownOpen` | `bool` | `False` | Ouvre/ferme la liste de suggestions (bindable, en code). |
| `MaxDropDownHeight` | `double` | `200` | La hauteur max de la liste (au-delà, elle défile). |
| `Watermark` | `string` | `"Tape pour chercher..."` | Le texte d'aide quand le champ est vide. |
| `WatermarkColor` | `Brush` | Gris `#FF808080` | La couleur du texte d'aide. |
| `CornerRadius` | `CornerRadius` | `10` | Les coins arrondis du champ et de la liste. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | La couleur de la bordure quand le champ a le focus (gardée tant que la liste est ouverte). |
| `SuggestionBackground` | `Brush` | Blanc | Le fond d'une suggestion dans la liste. |
| `SuggestionForeground` | `Brush` | Noir | La couleur du texte d'une suggestion. |
| `SelectedSuggestionBackground` | `Brush` | Cyan `#FF00D1FF` | Le fond de la suggestion surlignée (flèches / souris). |
| `SelectedSuggestionForeground` | `Brush` | Noir | La couleur du texte de la suggestion surlignée. |
| `DropdownBackground` | `Brush` | `null` (= `SuggestionBackground`, blanc) | Le fond du cadre du dropdown (la boîte autour de la liste). |
| `DropdownBorderBrush` | `Brush` | `null` (= `BorderBrush` du champ, gris `#FFABADB3`) | La couleur de la bordure du cadre du dropdown. |
| `DropdownBorderThickness` | `Thickness` | `1` | L'épaisseur de la bordure du cadre du dropdown. |
| `DropdownCornerRadius` | `CornerRadius?` | `null` (= `CornerRadius` du champ, `10`) | Les coins arrondis du cadre du dropdown. |
| `SuggestionHoverBackground` | `Brush` | Bleu très clair `#FFE5F1FB` | Le fond d'une suggestion quand la souris est dessus. |
| `SuggestionHoverForeground` | `Brush` | Noir | La couleur du texte d'une suggestion quand la souris est dessus. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | La lueur. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |

**Événement :** `SuggestionSelected` — déclenché quand on choisit une
suggestion (clic ou Entrée). `e.Suggestion` = l'objet choisi, tel quel (pas
juste son texte) ; le `Text` du champ vaut déjà son texte affiché.

**Pas de `SelectedItem` — c'est volontaire** (RA4.5.a) : le choix devient le
`Text` du champ ; on récupère l'objet choisi via `e.Suggestion`. Pas de
`IsEditable` non plus (le champ est toujours éditable, c'est un `TextBox`),
pas d'événement `Search` (Entrée choisit, elle ne lance pas de recherche —
pour lancer une recherche au choix, on attache son action à
`SuggestionSelected`), et pas de bouton effacer (X).

```xml
<custom:AutoCompleteBoxCustom Watermark="Tape une ville..." Width="320" Height="42" />
<custom:AutoCompleteBoxCustom x:Name="maVille" Watermark="Ta ville..." SuggestionSelected="MaVille_SuggestionSelected" />
```

**Récupérer / poser la valeur en code-behind :**

```csharp
maVille.ItemsSource = new[] { "Montréal", "Québec", "Laval" }; // la liste (en code)
string texte = maVille.Text;               // lire le texte choisi
maVille.Text = "Montréal";                 // écrire (les suggestions se refiltrent)

private void MaVille_SuggestionSelected(object sender, SuggestionSelectedEventArgs e)
{
    object? ville = e.Suggestion;          // l'objet choisi, tel quel
}
```

**Autocomplétion dans `SearchBoxCustom` (nouveau v37) :** les mêmes
propriétés (`ItemsSource`, `DisplayMemberPath`, `FilterMode`,
`MaxSuggestions`, `IsDropDownOpen`, `MaxDropDownHeight`,
`SuggestionBackground` / `SuggestionForeground` /
`SelectedSuggestionBackground` / `SelectedSuggestionForeground`) existent
sur la barre de recherche, avec l'événement `SuggestionChosen` (mêmes
arguments `SuggestionSelectedEventArgs`). Choisir une suggestion pose le
`Text` et lève `SuggestionChosen` — ça ne lance **pas** `Search` (Entrée
hors liste) ni `SearchIconClicked` (loupe) tout seul : c'est au handler de
`SuggestionChosen` de lancer la recherche si on la veut au choix. Sans
`ItemsSource`, la barre se comporte exactement comme avant la v37.
```
### SegmentedControlCustom

Des boutons collés, un seul actif à la fois : un filtre (Jour / Semaine /
Mois, Tous / Actifs / Archivés), un choix de vue, une taille (S / M / L).
Le segment actif prend `SelectedBackground` (cyan par défaut), les autres
gardent `Background` (blanc par défaut). Clic = sélection, flèches /
Début / Fin au clavier. Les segments se partagent la largeur (ou la
hauteur, en vertical) à parts égales. Les items viennent de `ItemsSource`
Un segment peut aussi porter une image : un `SegmentedItem` `{ Text, Image }` affiche l'image à gauche et le texte à droite (image seule ou texte seul, ça marche aussi) — la taille se règle avec `ImageSize` (20 par défaut), l'écart image/texte avec `ImageSpacing` (8 par défaut).
(tableau, `List`, `ObservableCollection`…) ou d'enfants écrits directement
en XAML (`Items`, ex. : `<sys:String>Jour</sys:String>` avec
`xmlns:sys="clr-namespace:System;assembly=mscorlib"` sur la fenêtre).

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `ItemsSource` | `IEnumerable` | `null` (= `Items`) | La liste des segments (chaînes ou objets). Changer la liste reconstruit les segments ; si l'élément choisi n'y est plus, la sélection tombe à -1. |
| `Items` | `ObservableCollection<object>` | (vide) | Les segments écrits directement en XAML (enfants du contrôle). Ignorés quand `ItemsSource` est posée. |
| `SelectedItem` | `object` | `null` (= aucun) | L'élément choisi (bindable dans les deux sens). Un élément qui n'est pas dans la liste remet `SelectedItem` à `null` et `SelectedIndex` à -1. |
| `SelectedIndex` | `int` | `-1` (= aucun) | L'index du segment choisi (0 = le premier, bindable dans les deux sens). Une valeur hors bornes est bornée. |
| `DisplayMemberPath` | `string` | `null` (= `ToString()`) | La propriété à afficher pour chaque élément (propriété de base de WPF, comme `ComboBoxCustom`). |
| `SelectedBackground` | `Brush` | `null` (= cyan `#FF00D1FF`) | Le fond du segment actif. |
| `SelectedForeground` | `Brush` | `null` (= noir) | Le texte du segment actif. |
| `HoverBackground` | `Brush` | `null` (= pas de changement) | Le fond d'un segment au survol (les segments non actifs seulement). |
| `Background` / `Foreground` | `Brush` | Blanc / noir | Le fond et le texte des segments NON sélectionnés (propriétés héritées de `Control`). |
| `CornerRadius` | `CornerRadius` | `10` | Les coins arrondis du groupe — les coins EXTÉRIEURS seulement (les coins intérieurs restent carrés quand les segments sont collés). Avec `SegmentSpacing` > 0, chaque segment reprend le `CornerRadius` complet. |
| `SegmentSpacing` | `double` | `0` (= collés) | L'espacement entre deux segments, en px. À 0, un séparateur fin de 1 px sépare deux segments. |
| `Orientation` | `Orientation` | `Horizontal` | Le sens des segments : `Horizontal` (côte à côte) ou `Vertical` (empilés). |
| `Padding` | `Thickness` | `12,6,12,6` | La marge intérieure de CHAQUE segment (propriété héritée de `Control` — il n'y a pas de `SegmentPadding` propre). |
| `FontSize` | `double` | `12` (système) | La taille du texte des segments (propriété héritée de `Control`). |
| `ImageSize` | `double` | `20` | La taille des images des segments, en px (boîte carrée, proportions gardées). Ne sert qu'avec des `SegmentedItem` qui ont une `Image`. |
| `ImageSpacing` | `double` | `8` | L'écart entre l'image et le texte d'un segment, en px. Ne sert qu'avec des `SegmentedItem` qui ont une image ET un texte. |
| `SegmentedItem` | classe | `Text` + `Image` | Un segment avec image et/ou texte : l'image à gauche, le texte à droite (chaînes seules = texte, comme avant). `Image` est une `ImageSource` (un chemin en XAML se convertit tout seul). `DisplayMemberPath` ne s'applique pas à `SegmentedItem`. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | La lueur autour du groupe entier (sur la couche de fond, le texte reste net). |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |

**Événement :** `SelectionChanged` — déclenché quand la sélection change (clic, clavier, code ou changement de liste), avec l'ancien et le nouveau choix (`e.RemovedItems[0]` / `e.AddedItems[0]` — une liste vide quand il n'y en a pas). C'est l'événement standard de WPF (le même que `ListBox` / `ComboBox`). Levée une seule fois par changement (re-cliquer le segment actif ne lève rien).

**Sélection posée avant les items — c'est voulu :** en XAML, les attributs sont appliqués AVANT les enfants, donc `SelectedIndex="1"` ou `SelectedItem="Semaine"` arrive quand la liste est encore vide. La demande n'est pas perdue : elle est gardée et appliquée dès que les items arrivent. De même, `SelectedItem` posé en code avant `ItemsSource` est résolu quand `ItemsSource` arrive.

**Ce que le contrôle n'a volontairement PAS (RA4.5.a) :** pas de `Watermark` (rien à saisir) ; pas de `IsReadOnly` (la sélection n'est pas une saisie — `IsEnabled="False"` suffit pour figer) ; pas de `PressedBackground` (le clic sélectionne immédiatement, un fond « pressé » ne serait visible qu'un instant) ; pas de `SegmentPadding` propre (le `Padding` hérité sert de marge intérieure à chaque segment) ; pas de `FocusedBorderBrush` (pas de champ à entourer au focus — le focus clavier n'a pas de visuel propre pour l'instant, voir questions ouvertes).

```xml
<custom:SegmentedControlCustom SelectedIndex="1">
    <sys:String>Jour</sys:String>
    <sys:String>Semaine</sys:String>
    <sys:String>Mois</sys:String>
</custom:SegmentedControlCustom>
<custom:SegmentedControlCustom x:Name="seg" ItemsSource="{Binding Periodes}" SelectedItem="{Binding PeriodeChoisie}" SelectionChanged="Seg_SelectionChanged" />
```

**Récupérer / poser la valeur en code-behind :**

```csharp
int index = seg.SelectedIndex;            // lire
object? choix = seg.SelectedItem;         // lire
seg.SelectedIndex = 2;                    // écrire (les segments suivent)
seg.SelectionChanged += (s, e) =>
{
    if (e.AddedItems.Count == 0) return;  // sélection effacée
    string nouveau = (string)e.AddedItems[0];
};
```

**Cas d'utilisation — filtre de liste :** un `SegmentedControlCustom` (Tous / Actifs / Archivés) + une liste en dessous ; dans le handler `SelectionChanged`, on refiltre la liste selon `(string)e.AddedItems[0]`. Voir la page `SegmentedControlCustom` de la vitrine (carte « Filtre de liste »). **Cas d'utilisation — changement de vue :** Jour / Semaine / Mois + un texte (ou un panneau) en dessous qui change selon le choix. Voir la carte « Filtre Jour / Semaine / Mois ».
### ScrollViewerCustom

Une zone de défilement dont la scrollbar est full customisable : on enveloppe
n'importe quel contenu (texte, liste, images) et la barre se pilote par propriétés.
Le défilement lui-même (molette, clavier, `ScrollTo*`, `CanContentScroll`) vient du
`ScrollViewer` WPF — rien n'est redéfini. `ListBoxCustom` et `ComboBoxCustom`
exposent les mêmes 8 propriétés pour leurs listes internes.

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `ScrollBarThumbBrush` | `Brush` | Gris clair `#FFC8C8C8` | La couleur de la pastille (la partie qu'on attrape). `null` = ce même gris. |
| `ScrollBarTrackBrush` | `Brush` | Gris très clair `#FFF0F0F0` | La couleur de la piste (le fond de la barre). `null` = ce même gris. C'est aussi la couleur du petit carré du coin bas-droit quand les deux barres sont visibles. |
| `ScrollBarHoverBrush` | `Brush` | Gris moyen `#FFA8A8A8` | La couleur de la pastille quand la souris la survole. `null` = ce même gris. |
| `ScrollBarPressedBrush` | `Brush` | Gris foncé `#FF808080` | La couleur de la pastille quand on l'attrape (pendant le drag). `null` = ce même gris. |
| `ScrollBarWidth` | `double` | `12` | La largeur de la barre verticale (et la hauteur de la barre horizontale), en px. NaN, négative ou sous 4 px = ramenée à 12. |
| `ScrollBarCornerRadius` | `CornerRadius` | `6` | Les coins arrondis de la pastille. `0` = pastille rectangulaire. |
| `ScrollBarOpacity` | `double` | `1` | L'opacité de la barre (0 = invisible, 1 = opaque). À 0, la barre est invisible mais reste cliquable : pour la masquer complètement, `VerticalScrollBarVisibility` / `HorizontalScrollBarVisibility` = `Hidden`. |
| `ShowArrowButtons` | `bool` | `False` | Des flèches aux deux bouts de la barre (haut / bas, gauche / droite) pour défiler ligne par ligne, comme la scrollbar WPF classique. Les flèches prennent la couleur de la pastille. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |

**Propriétés héritées (pas redéfinies) :** `VerticalScrollBarVisibility` /
`HorizontalScrollBarVisibility` (`Auto` / `Visible` / `Hidden` / `Disabled`) —
elles pilotent quand la barre apparaît ; `Content`, `CanContentScroll`, `Padding`,
`Background`, `BorderBrush`, `BorderThickness`.

```xml
<custom:ScrollViewerCustom Height="150" ScrollBarThumbBrush="Cyan"
             ScrollBarTrackBrush="#FFE8E8E8" ScrollBarWidth="10"
             ScrollBarCornerRadius="5">
    <StackPanel>
        <!-- Contenu long... -->
    </StackPanel>
</custom:ScrollViewerCustom>
```

**Pas de `CornerRadius` ni de `Néon` sur ce contrôle — c'est volontaire** (RA4.5.a) :
c'est une enveloppe de défilement, pas un cadre — le cadre arrondi appartient au
conteneur autour (ex. : une `CardCustom` ou une `Border`), et une lueur sur la zone
de défilement flouterait le contenu. Pas de `Watermark` non plus : il n'y a pas de
texte à saisir. Pas de fond imposé : `Background` reste transparent par défaut
(le fond vient du conteneur).

**Détail d'implémentation :** les trois parties du `Track` (`DecreaseRepeatButton`,
`IncreaseRepeatButton`, `Thumb`) sont des propriétés CLR, pas des
`DependencyProperties` — elles ne peuvent pas être posées dans un template construit
en code, donc elles sont créées et branchées au `Loaded` de chaque barre. La
pastille a une taille mini de 20 px pour rester attrapable quand le contenu est
très long.
### RangeSliderCustom

Un curseur à deux pastilles pour choisir une PLAGE (min / max) : on glisse
chaque pastille, ou on clique sur la piste — c'est la pastille la plus proche
qui saute là. Pour une fourchette de prix, une tranche d'âge, une plage de
température… Le `SliderCustom` (une seule valeur) ne fait pas ça.

**La règle d'ordre :** `LowerValue` est toujours `<= UpperValue`. Quand on
glisse une pastille sur l'autre, elle est BLOQUÉE à l'autre pastille : elle ne
la dépasse pas, elle ne l'échange pas — la pastille de gauche reste la borne
basse, celle de droite reste la borne haute. Poser `LowerValue` au-dessus de
`UpperValue` en code / XAML la ramène à `UpperValue` (et l'inverse pour
`UpperValue`). Quand les deux pastilles sont superposées, c'est la haute qui
est au-dessus à la souris ; la basse reste déplaçable au clavier (c'est la
pastille active par défaut) ou par un clic sur la piste (à égalité de distance,
c'est la basse qui bouge).

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `Minimum` | `double` | `0` | La plus petite valeur possible. Si `Minimum` monte au-dessus de `Maximum`, `Maximum` est remonté à `Minimum`. |
| `Maximum` | `double` | `100` | La plus grande valeur possible. Si `Maximum` descend sous `Minimum`, il est remonté à `Minimum`. |
| `LowerValue` | `double` | `0` | La borne basse de la plage (bindable dans les deux sens). Bornée à `Minimum`–`UpperValue` ; un NaN devient `Minimum`. |
| `UpperValue` | `double` | `100` | La borne haute de la plage (bindable dans les deux sens). Bornée à `LowerValue`–`Maximum` ; un NaN devient `Maximum`. |
| `FillBrush` | `Brush` | `null` = cyan `#FF00D1FF` | La couleur de la plage entre les deux pastilles. |
| `TrackBrush` | `Brush` | `null` = gris `#FF555555` | La couleur de la piste (toute la barre). |
| `ThumbBrush` | `Brush` | `null` = cyan `#FF00D1FF` | La couleur des deux pastilles (la même pour les deux). |
| `ThumbSize` | `double` | `18` | Le diamètre des pastilles, en px. |
| `Orientation` | `Orientation` | `Horizontal` | Le sens du slider : `Horizontal` (défaut) ou `Vertical` (0 en bas, 100 en haut). |
| `CornerRadius` | `CornerRadius` | `1000` | Les coins arrondis de la piste, de la plage et des pastilles. `0` = coins vifs, `1000` = pilule (défaut, comme la piste du `SliderCustom`). |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | La lueur autour de la piste. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |

**Événements :** `LowerValueChanged` et `UpperValueChanged` — déclenchés quand
la borne change (drag, clic sur la piste, clavier, ou code), avec l'ancienne
et la nouvelle valeur (bornée). Voir aussi le tableau « Les événements ».

**Pas de `Watermark` (volontaire, RA4.5.a)** : il n'y a pas de texte à saisir.
**Pas de `TrackHeight`** : la piste garde 6 px comme le `SliderCustom`
(volontaire, même silhouette). **Pas de `ValueTooltip`** (bulle de valeur) pour
l'instant — le `SliderCustom` l'a, celui-ci pas encore. **Pas de `Background`
blanc posé** (comme le `SliderCustom`) : le fond reste transparent, la partie
visible c'est la piste.

**Clavier** (en plus de la souris) : flèches droite / haut = +1, flèches gauche
/ bas = −1, PgHaut / PgBas = ±10, Début / Fin = bornes — sur la pastille
active, c'est-à-dire la dernière glissée ou cliquée (la basse par défaut).
Bloqué quand `IsEnabled` est faux.

```xml
<custom:RangeSliderCustom LowerValue="20" UpperValue="80" />
<custom:RangeSliderCustom Minimum="0" Maximum="500" LowerValue="20" UpperValue="80" />
<custom:RangeSliderCustom Minimum="0" Maximum="120" LowerValue="18" UpperValue="65" />
<custom:RangeSliderCustom LowerValue="20" UpperValue="80" FillBrush="Orange" TrackBrush="DarkBlue" ThumbBrush="Red" LowerValueChanged="MonSlider_LowerValueChanged" UpperValueChanged="MonSlider_UpperValueChanged" />
```

```csharp
// En code : lire ou poser la plage.
double bas = monSlider.LowerValue;
double haut = monSlider.UpperValue;
monSlider.LowerValue = 10;
monSlider.UpperValue = 90;

// Réagir quand l'utilisateur bouge une pastille.
private void MonSlider_LowerValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
{
    txtResultat.Text = "Plage : " + e.NewValue + " – " + monSlider.UpperValue;
}
```
### PaginationCustom

Navigation de pages : numéros + Précédent / Suivant (+ Premier / Dernier en
option). Pour naviguer dans une longue liste (ex. : 87 documents sur 10 pages)
sans recharger toute la liste — c'est l'événement `PageChanged` qui recharge
juste la page demandée. Les « … » apparaissent quand il y a trop de pages
pour `MaxVisiblePages` : la première et la dernière page restent visibles,
avec une fenêtre de numéros autour de la page courante.

**Utilisation de base** : tu poses `TotalPages` (le nombre de pages) puis tu
lis ou tu mets `CurrentPage` en code (`maPagination.CurrentPage = 3;` — les
boutons suivent tout seuls). Pour recharger la page quand l'utilisateur
clique, écoute `PageChanged`.

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `CurrentPage` | `int` | `1` | La page actuelle (1 = première page, bindable dans les deux sens). Bornée entre 1 et `TotalPages`. |
| `TotalPages` | `int` | `10` | Le nombre total de pages (minimum 0 : 0 = aucun bouton affiché, 1 = juste le numéro « 1 »). Si `TotalPages` descend sous `CurrentPage`, `CurrentPage` est bornée. |
| `ShowFirstLastButtons` | `bool` | `True` | Affiche les boutons Premier («) et Dernier (»). |
| `ShowPreviousNextButtons` | `bool` | `True` | Affiche les boutons Précédent («) et Suivant (»). |
| `MaxVisiblePages` | `int` | `5` | Le nombre de numéros affichés au maximum (les « … » ne comptent pas). Une valeur sous 3 est ramenée à 3. |
| `SelectedBackground` | `Brush` | `null` = cyan `#FF00D1FF` | La couleur de fond de la page sélectionnée. |
| `SelectedForeground` | `Brush` | `null` = noir | La couleur du texte de la page sélectionnée. |
| `CornerRadius` | `CornerRadius` | `6` | Les coins arrondis des boutons de page (et du cadre de la barre). |
| `ButtonSpacing` | `double` | `4` | L'espacement horizontal entre deux boutons, en px (pas d'espacement après le dernier). |
| `PageButtonWidth` | `double` | `32` | La largeur minimale des boutons de page, en px (un numéro à 3 chiffres s'élargit). NaN = 32, négatif = 0. |
| `PageButtonHeight` | `double` | `32` | La hauteur des boutons de page, en px. NaN ou zéro / négatif = 32. |
| `PageButtonBackground` | `Brush` | `null` (= `Background`, blanc) | Le fond des boutons de page non sélectionnés (numéros et navigation). La page sélectionnée utilise `SelectedBackground`. |
| `PageButtonForeground` | `Brush` | `null` (= `Foreground`, noir) | Le texte des boutons de page non sélectionnés. La page sélectionnée utilise `SelectedForeground`. |
| `PageButtonBorderBrush` | `Brush` | `null` (= `BorderBrush`, `#FFABADB3`) | La bordure des boutons de page. Le bouton « … » reste sans bordure. |
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / cyan `#FF00D1FF` | La lueur autour de la barre de pages. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |
| `PageChanged` | événement | — | Se déclenche quand `CurrentPage` change (clic, clavier, ou code), avec l'ancienne et la nouvelle page. |

**Les « … »** : `TotalPages = 10`, `MaxVisiblePages = 5`, page 5 donne
`1 … 4 5 6 … 10`. Page 1 donne `1 2 3 4 … 10`, page 10 donne `1 … 7 8 9 10`
(pas de « … » entre deux numéros qui se suivent : la fenêtre s'élargit
au lieu). Les « … » sont des boutons désactivés, juste un marqueur visuel.
Précédent / Premier sont désactivés à la page 1, Suivant / Dernier à la
dernière page.

**Pas de `Watermark` (volontaire, RA4.5.a)** : il n'y a pas de texte à saisir.
**Pas de `HoverBackground` / `PressedBackground` (volontaire)** : la page
sélectionnée (cyan + texte noir) est déjà le retour visuel, un survol coloré
en plus brouillerait la lecture. **Pas de `FocusedBorderBrush`** : ce n'est
pas un champ de saisie.

**Clavier** (quand le contrôle ou un de ses boutons a le focus) : flèches
gauche / haut = page − 1, flèches droite / bas = page + 1, Début = 1,
Fin = `TotalPages`. Bloqué quand le contrôle est désactivé.

```xml
<custom:PaginationCustom CurrentPage="1" TotalPages="10" />
<custom:PaginationCustom CurrentPage="5" TotalPages="10" MaxVisiblePages="5" />
<custom:PaginationCustom CurrentPage="3" TotalPages="10" ShowFirstLastButtons="False" />
<custom:PaginationCustom CurrentPage="3" TotalPages="10" SelectedBackground="Violet" SelectedForeground="White" PageChanged="MaPagination_PageChanged" />
```

```csharp
// En code : mettre la page, ou la récupérer.
maPagination.CurrentPage = 3;
int page = maPagination.CurrentPage;

// Recharger juste la page demandée quand l'utilisateur clique.
private void MaPagination_PageChanged(object sender, RoutedPropertyChangedEventArgs<int> e)
{
    ChargerPage(e.NewValue);
}
```
### DividerCustom

Un trait pour séparer deux zones, avec du texte au milieu si besoin
(« ou » entre deux boutons, par exemple). Le trait gris par défaut de
WPF ne se customise pas : celui-ci a son épaisseur, sa couleur, son
style (plein / tirets / pointillés) et son texte.

| Propriété | Type | Défaut | Ça fait quoi |
| --- | --- | --- | --- |
| `Orientation` | `Orientation` | `Horizontal` | L'orientation du trait : `Horizontal` (il traverse la largeur) ou `Vertical` (il traverse la hauteur). Définie ici : le `Separator` de WPF n'en a pas (vérifié à la compilation). |
| `Thickness` | `double` | `1` | L'épaisseur du trait, en px. Un NaN redevient 1, une valeur négative est ramenée à 0 (trait invisible). |
| `LineBrush` | `Brush` | `null` = gris `#FFABADB3` | La couleur du trait. |
| `LineStyle` | `DividerLineStyle` | `Solid` | Le style du trait : `Solid` (plein), `Dashed` (tirets : 4 px de trait, 2 px de vide), `Dotted` (pointillés : des points de diamètre = l'épaisseur du trait). |
| `Text` | `string` | `null` | Le texte au milieu du trait (ex. : « ou »). `null` (ou vide) = pas de texte, juste le trait. |
| `TextForeground` | `Brush` | `null` = `Foreground` | La couleur du texte. |
| `TextSpacing` | `double` | NaN (= automatique, `8`) | L'espacement entre le texte et les bouts du trait, en px, dans le sens du trait. Prime sur la composante de `TextPadding` dans le sens du trait quand il est posé ; NaN laisse `TextPadding` décider. Négatif = 0. |
| `TextCornerRadius` | `CornerRadius` | `0` | Les coins arrondis de la pastille de texte. `0` = rectangulaire (comme avant), `1000` = pilule. Sans effet quand `Text` est vide (pas de pastille affichée). |
| `TextBackground` | `Brush` | `null` (= `Background`, blanc) | Le fond de la pastille de texte. `null` + `Background` null = transparent : le trait passe derrière le texte. |
| `TextPadding` | `Thickness` | NaN (= automatique, `8` dans le sens du trait, `2` dans l'autre) | La marge intérieure de la pastille de texte (l'espace entre le texte et le bord de la pastille). Chaque côté posé explicitement remplace son défaut ; `TextSpacing` prime sur les côtés dans le sens du trait quand il est posé. |
| `Spacing` | `Thickness` | `8` partout | La marge autour du séparateur. Uniforme exprès : la même valeur marche dans les deux orientations. |
| `Background` | `Brush` | `White` | La retombée du fond de la pastille de texte quand `TextBackground` est null (blanc par défaut). Il ne se voit QUE quand `Text` est posé. Sur une fenêtre sombre, pose `Background` avec la couleur du panneau derrière, sinon la pastille reste blanche. |
| `Foreground` | `Brush` | `Black` (posé à la création) | La couleur du texte par défaut (`TextForeground` null = `Foreground`). Posé avec `SetValue` (RA5.4) : un attribut en XAML reprend le dessus, mais un `Setter` de `Style` ne peut pas l'écraser. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` | `string` / `BadgePosition` / `Brush` / `Brush` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) | La pastille (voir [Le Badge](#le-badge)). |

**Pas de `Néon` (volontaire, RA4.5.a)** : un trait de 1 px n'a pas
besoin de lueur, et un effet sur le trait flouterait le texte.
**Pas de `CornerRadius` (volontaire, RA4.5.a)** : il n'y a pas de
rectangle à arrondir. **Pas de `Watermark` (RA4.5)** : il n'y a pas
de texte à saisir. **Pas de survol ni de focus** : le contrôle ne
prend pas le focus et ne réagit à aucune entrée (c'est la base
`Separator`). **`BorderBrush` / `BorderThickness` (hérités) sont sans
effet ici** : le trait, c'est `LineBrush` + `Thickness`, pas une
bordure autour du contrôle. **Le texte hérite de `FontSize` /
`FontFamily` / `FontWeight`** du contrôle : `FontSize="16"` grossit
le « ou ».

**En vertical**, le séparateur s'étire sur la hauteur qu'on lui donne
(ex. : `Height="60"`, ou la hauteur d'un `StackPanel` horizontal).
Dans un `StackPanel` vertical, un séparateur vertical n'a pas de
hauteur à prendre : il se replie (même comportement que le `Separator`
de WPF) — il faut lui donner une hauteur ou le mettre dans une `Grid`.

```xml
<custom:DividerCustom />
<custom:DividerCustom Text="ou" />
<custom:DividerCustom LineStyle="Dashed" Thickness="2" LineBrush="Red" />
<custom:DividerCustom Orientation="Vertical" Text="ou" />
<custom:DividerCustom Text="ou" Background="#FF333333" TextForeground="White" />
```

```csharp
// En code : mettre le texte, ou le retirer.
monSeparateur.Text = "ou";
monSeparateur.Text = null; // juste le trait
```

## Les événements

| Événement | Contrôle | Déclenché quand... | En XAML |
| --- | --- | --- | --- |
| `Search` | `SearchBoxCustom` | On appuie sur **Entrée** dans la barre. | `Search="MaMethode"` |
| `SearchIconClicked` | `SearchBoxCustom` | On **clique sur la loupe**. Sa propre action, séparée de `Search` : tu y attaches ce que tu veux (ex. : lancer la recherche). | `SearchIconClicked="MaMethode"` |
| `SuggestionChosen` | `SearchBoxCustom` | On **choisit une suggestion** dans la barre de recherche (clic ou Entrée). `e.Suggestion` = l'objet choisi. Ne lance pas `Search` tout seul. | `SuggestionChosen="MaMethode"` |
| `ValueChanged` | `RatingCustom` | On **clique sur une étoile** (ou flèches / code) : la note change, avec l'ancienne et la nouvelle valeur. | `ValueChanged="MaMethode"` |
| `FilePicked` | `FilePickerCustom` | On choisit un fichier dans la boîte de dialogue (clic sur « Ouvrir » / « Enregistrer »). Pas levé si on annule, pas levé pour un chemin tapé à la main. | `FilePicked="MaMethode"` |
| `ColorChanged` | `ColorPickerCustom` | La couleur choisie **change** (palette, curseurs, champ Hex, code ou binding), avec l'ancienne et la nouvelle couleur. | `ColorChanged="MaMethode"` |
| `TimeChanged` | `TimePickerCustom` | L'heure choisie **change** (flèches du sélecteur, saisie au clavier, flèches haut / bas dans le champ, ou code), avec l'ancienne et la nouvelle heure (`null` = pas d'heure). | `TimeChanged="MaMethode"` |
| `TagAdded` | `TagBoxCustom` | Un tag est **ajouté** (Entrée / virgule dans le champ, `TryAddTag`, ou `Tags.Add` en code). `e.Tag` = le tag ajouté. | `TagAdded="MaMethode"` |
| `TagRemoved` | `TagBoxCustom` | Un tag est **enlevé** (X sur la pastille, Backspace sur le champ vide, ou `Tags.Remove` en code). `e.Tag` = le tag enlevé. `Tags.Clear()` ne lève pas `TagRemoved` un par un. | `TagRemoved="MaMethode"` |
| `Click` | `ToastCustom` | On **clique sur le toast** (n'importe où sauf sur le X). Le clic ferme le toast juste après. | `Click="MaMethode"` |
| `Closed` | `ToastCustom` | Le toast **disparaît** (clic dessus, clic sur le X, fin de `Duration`, ou `IsOpen` mis à faux en code). | `Closed="MaMethode"` |
| `SuggestionSelected` | `AutoCompleteBoxCustom` | On **choisit une suggestion** (clic ou Entrée sur la surlignée). `e.Suggestion` = l'objet choisi. | `SuggestionSelected="MaMethode"` |
| `SelectionChanged` | `SegmentedControlCustom` | Le segment choisi **change** (clic, flèches, code ou changement de liste), avec l'ancien et le nouveau choix (`e.RemovedItems[0]` / `e.AddedItems[0]`). | `SelectionChanged="MaMethode"` |
| `LowerValueChanged` | `RangeSliderCustom` | La borne basse **change** (drag de la pastille basse, clic sur la piste, clavier, code ou binding), avec l'ancienne et la nouvelle valeur (bornée entre `Minimum` et `UpperValue`). | `LowerValueChanged="MaMethode"` |
| `UpperValueChanged` | `RangeSliderCustom` | La borne haute **change** (drag de la pastille haute, clic sur la piste, clavier, code ou binding), avec l'ancienne et la nouvelle valeur (bornée entre `LowerValue` et `Maximum`). | `UpperValueChanged="MaMethode"` |
| `PageChanged` | `PaginationCustom` | On **clique sur un numéro ou un bouton de navigation** (ou flèches / code) : la page change, avec l'ancienne et la nouvelle page. | `PageChanged="MaMethode"` |

```csharp
// Entrée : lancer la recherche.
private void Recherche_Search(object sender, RoutedEventArgs e)
{
    Filtrer(recherche.Text);
}

// Clic sur la loupe : la même action, à la souris.
private void Recherche_SearchIconClicked(object sender, RoutedEventArgs e)
{
    Filtrer(recherche.Text);
}
```

La loupe montre un curseur « main » quand la souris passe dessus : on voit qu'elle est cliquable.

---

## Cas d'utilisation (recettes)

**Un formulaire de connexion** — `TextBoxCustom` (nom) + `PasswordRevealCustom` (mot de passe) + `ButtonCustom` (valider). Voir [l'exemple complet](#pour-lutiliser-3-étapes).

**Un code PIN à 4 chiffres** — `PasswordBoxCustom` avec `PasswordChar="*"` et `MaxLength="4"`.

**Une quantité dans un panier** — `NumericUpDownCustom` avec `Minimum="1"`, `Maximum="99"`, `Value="1"`.

**Un prix** — `NumericUpDownCustom` avec `Format="C2"`, `Increment="0.5"`.

**Une note sur 10** — `NumericUpDownCustom` avec `Maximum="10"`, ou `SliderCustom` avec `Maximum="10"`.

**Un pourcentage** — `NumericUpDownCustom` avec `Minimum="0"`, `Maximum="100"`, `Increment="5"`, `Format="0' %'"`.

**Un âge** — `NumericUpDownCustom` avec `Minimum="0"`, `Maximum="120"`.

**Une recherche qui filtre une liste** — `SearchBoxCustom` + `TextChanged` (filtre en direct) + `Search` (Entrée) ou `SearchIconClicked` (clic sur la loupe). Voir [SearchBoxCustom](#searchboxcustom).

**Une catégorie (objets)** — `ComboBoxCustom` avec `DisplayMemberPath="Nom"` et `SelectedItem` bindé sur ton objet. Voir [ComboBoxCustom](#comboboxcustom).

**Des cartes dans une liste** — `ListBoxCustom` avec des `CardCustom` dans les lignes : `SelectedItem` te donne directement l'objet choisi. Voir [ListBoxCustom](#listboxcustom).

**Un panneau d'options** — `CardCustom` avec un titre et des contrôles dedans (bouton, interrupteur, case à cocher...).

**<a id="isloading-en-action"></a>Un bouton qui charge (sauvegarde, téléchargement)** — `ButtonCustom` avec `IsLoading="True"` pendant l'opération, puis `False` quand c'est fini. Le clic est ignoré tant que ça charge, donc pas de double-clic qui relance l'action :

```csharp
btnEnregistrer.IsLoading = true;
await SauvegarderAsync(); // ton appel API / ta sauvegarde
btnEnregistrer.IsLoading = false;
```

**Un téléchargement avec barre de progression** — `ProgressBarCustom` avec `Maximum` = la taille totale, `Value` = les octets reçus :

```csharp
barre.Maximum = tailleTotale;
barre.Value = octetsRecus; // la barre se remplit toute seule
```

**Un mot de passe qui respecte une norme** — `PasswordRevealCustom` avec `ShowPasswordStrength="True"`, puis tu lis `Strength` en code pour vérifier que le mot de passe est assez fort avant d'accepter :

```csharp
if (motDePasse.Strength >= PasswordStrength.Good)
{
    // mot de passe accepté (au moins 3 critères sur 4 : 8+ caractères,
    // majuscules + minuscules, chiffre, caractère spécial)
}
```

**Un choix unique (taille, couleur, formule)** — `RadioButtonCustom` avec le même `GroupName` pour tout le groupe.

**Une date de naissance / une date de rendez-vous** — `DatePickerCustom` avec `SelectedDate` bindé sur ta propriété, `DateFormat="dd/MM/yyyy"`.

**Des paramètres en onglets** — `TabControlCustom` avec un `TabItem` par section (`Header="Général"`, `Header="Compte"`, `Header="Avancé"`).

**Une section avancée repliable** — `ExpanderCustom` avec `Header="Options avancées"` et `IsExpanded="False"` par défaut.

**Choisir un fichier et l'afficher** — `FilePickerCustom` + `Filter` (ne montrer que le bon type) + `FilePicked` (réagir au choix). Voir [FilePickerCustom](#filepickercustom).

---

**Une heure de rendez-vous** — `TimePickerCustom` avec `SelectedTime` bindé sur ta propriété, `MinuteStep="15"` (par quarts d'heure) et `TimeChanged` pour réagir au choix.
**Les catégories d'un document** — `TagBoxCustom` : on tape la catégorie, Entrée, c'est une pastille ; le X enlève. À la sauvegarde, on lit `Tags`. Voir [TagBoxCustom](#tagboxcustom).

**Les étiquettes d'un ticket** — `TagBoxCustom` + `TagAdded` / `TagRemoved` (savoir quand sauvegarder) + `MaxTags="5"` (pas plus de 5 étiquettes).

**Les ingrédients d'une recette** — `TagBoxCustom` : on tape les ingrédients un par un, ou on colle « farine, sucre, beurre » + Entrée (la virgule sépare, 3 ingrédients d'un coup).

## Historique des versions

- **v1–v3** — Les 3 champs (texte, mot de passe, mot de passe + œil). Le `PasswordBox` est scellé en WPF : les mots de passe sont des habillages (`Control`), pas des héritages.
- **v4–v5** — Les yeux intégrés en base64 dans le `.cs` (le fichier voyage seul) + corrections des avertissements.
- **v6** — Néon sur les 3 champs + taille de base + œil en haute qualité.
- **v7** — Fond blanc par défaut + l'œil sorti du bouton (c'était le vrai bug d'`EyeColor`) + compteur `VERSION` en tête du fichier.
- **v8** — L'œil est reteint pixel par pixel (même taille, même position) + `EyeHoverColor` + le champ ne grandit plus avec le texte.
- **v9** — `SearchBoxCustom` + `NumericUpDownCustom`.
- **v10** — `ComboBoxCustom` + passe de vérification complète.
- **v11** — `Watermark` / `WatermarkColor` sur les 3 champs + icônes perso pour la recherche.
- **v12** — Loupe + X intégrés en base64, exactement comme les yeux.
- **v13** — Néon sur `CardCustom` + texte noir par défaut + Watermark semi-transparent (0,6) + Watermark derrière le texte + `IconHoverColor` / `ClearIconHoverColor`.
- **v14** — Thème blanc : sélection de la liste déroulante lisible + la liste suit le champ quand on défile + titre des cartes noir par défaut + survol des lignes + voiles de survol gris.
- **v15** — Bouton avec icône (`Icon` / `IconWidth` / `IconSpacing`) + clic sur la loupe (`SearchIconClicked`) + `Format` du nombre + `TitleFontWeight`.
- **v16** — Le survol ne cache plus la sélection (ListBox + liste du ComboBox) + Watermark aligné avec le curseur + texte du champ du ComboBox lié au `Foreground` (noir par défaut).
- **v17** — Défauts nettoyés (fond blanc + texte noir sur les 12 contrôles, fini le gris pâle sur gris pâle) + cartes d'exemples claires dans la vitrine (les exemples montrent les vrais défauts) + un bloc « Code à copier-coller » par contrôle (toutes les propriétés).
- **v18** — Le survol met le texte en noir (ListBox + liste du ComboBox) : un texte blanc ne reste plus blanc sur le fond clair du survol.
- **v19** — `NumericUpDownCustom` : `UpText` / `DownText` — les symboles des boutons +/− sont modifiables (`"+"` / `"-"`, `"˄"` / `"˅"`, `"↑"` / `"↓"`... ; défaut `"▲"` / `"▼"`).
- **v20** — `UpText` / `DownText` **retirés**, remplacés par `Symbols` (enum `StepSymbols`, comme `Visibility` en WPF : des options prédéfinies, pas du texte libre) : `Triangles` (défaut), `PlusMinus`, `Chevrons`, `Arrows`.
- **v21** — `Foreground` noir par défaut **posé à la création** (`SetValue`, pas `SetCurrentValue` : l'héritage du `Foreground` clair de la fenêtre l'écrasait, il fallait écrire `Foreground="Black"` en XAML) ; cartes d'exemple de la vitrine redevenues sombres ; watermark du `PasswordBox` / `PasswordReveal` recalé (le `Padding` v16 le poussait trop à droite) ; `SearchBox` : survol rond pour la loupe + `SearchIconHoverBackground` / `ClearIconHoverBackground` ; la molette défile la page même sur un champ de texte ; exemple `IsDropDownOpen` du `ComboBox` en 2e position.
- **v22** — `ToggleSwitchCustom` : images pour la piste et la pastille (`OnTrackImage` / `OffTrackImage` / `OnThumbImage` / `OffThumbImage`, `ImageSource`, `null` = la couleur) — l'image remplace la couleur pour cet état, découpée par la forme (pilule / cercle) ; la piste et la pastille sont mises à jour en code (`RefreshTrackAndThumb`, `ImageBrush` `UniformToFill`).
- **v23** — `ComboBoxCustom` : `IsEditable` (taper pour filtrer la liste) ; `PasswordRevealCustom` : `RevealOnHover` (`bool`, faux par défaut — l'œil disparaît quand c'est actif, le survol du champ révèle le mot de passe) ; `ToggleSwitchCustom` : `OnContent` / `OffContent` (`null` par défaut = `Content`) ; `ListBoxCustom` : `EmptyText` (texte quand la liste est vide) ; `NumericUpDownCustom` : `ShowUpDownButtons` (vrai par défaut), `IsMouseWheelEnabled` (vrai par défaut — faux = la molette défile la page), `ShowButtonsOnHover` (boutons visibles seulement au survol) ; `CardCustom` : `HeaderBackground` (`null` par défaut = pas de bandeau) ; `ButtonCustom` : `IconPosition` (enum `Left` / `Right`, `Left` par défaut). `IsReadOnly` (mots de passe) et `ClearClicked` (recherche) non implémentés — en attente de décision.
- **v24** — `ButtonCustom` : l'icône est collée au bord (`IconSpacing` = distance au bord), le texte reste centré (grille au lieu du StackPanel centré) ; `CardCustom` : `HeaderBackground` suit le `CornerRadius` de la carte ; `SearchBoxCustom` : le survol loupe/X ne s'affichait pas (les bordures n'existaient pas encore au `OnApplyTemplate` — retrouvées à la demande) et le survol suit le `CornerRadius` de la barre ; `ComboBoxCustom` : le `Placeholder` devient un watermark dans le champ `IsEditable` ; vitrine : la molette sur un `NumericUpDown` change sa valeur (le `PreviewMouseWheel` de la vitrine l'avalait et défilait la page à la place).
- **v25** — `ButtonCustom` : l'icône est « entre les deux » — à `IconSpacing` du texte, texte centré (la rangée est décalée de la moitié de `IconWidth` + `IconSpacing`) ; `IconSpacing` redevient l'espacement icône/texte, défaut 16 (était 8, puis distance au bord en v24) ; `ComboBoxCustom` : `RefreshDisplayText` n'écrit plus le `Placeholder` dans le champ éditable (il restait en texte noir par-dessus le watermark) ; vitrine : l'icône des exemples de bouton est noire (nouvelle image `loupe-noir.png`), l'exemple `HeaderBackground` a une carte arrondie (`CornerRadius` 10).
- **v26** — 5 nouveaux contrôles : `RadioButtonCustom` (cercle + `GroupName`, `CheckColor`, `BoxSize`, `BoxSpacing`) ; `ProgressBarCustom` (`Value` / `Minimum` / `Maximum`, `ShowPercentage`, `FillBrush` / `TrackBrush`, `BarHeight`) ; `DatePickerCustom` (`SelectedDate`, `DateFormat`, `FirstDayOfWeek`, `Watermark`, calendrier `Calendar` ; fond image déjà possible avec `Background` = `ImageBrush`, documenté, pas de propriété ajoutée) ; `TabControlCustom` (vrai `TabControl` dessous, `TabPosition` = `Top` / `Bottom` / `Left` / `Right`, couleurs onglet sélectionné / non sélectionné) ; `ExpanderCustom` (`Header`, `IsExpanded`, `ExpandDirection` = `Down` / `Up`, `HeaderBackground`, `ArrowColor`). Nouvelles propriétés : `ButtonCustom` `IconColor` (teinte, monochrome seulement — une image en couleurs reste telle quelle) + `IsLoading` (arc qui tourne, clic ignoré) ; `NumericUpDownCustom` `Prefix` / `Suffix` (affichage seulement) ; `TextBoxCustom` `ShowClearButton` (faux par défaut) + `ClearIcon` / `ClearIconColor` / `ClearIconHoverColor` / `ClearIconHoverBackground` (comme la recherche) ; `PasswordRevealCustom` `ShowPasswordStrength` (faux par défaut) + enum `PasswordStrength` (`Weak` / `Fair` / `Good` / `Strong`, lisible en code via `Strength`).
- **v27** — Correctifs d'après le test visuel de Samuel. `ButtonCustom` `IsLoading` : le `RotateTransform` du template était gelé (WPF gèle les objets d'un template) — animer son `Angle` levait `InvalidOperationException` (l'exception en cliquant sur `ButtonCustom` dans la nav) ; la rotation est créée en code (non gelée). `RadioButtonCustom` : le point ne s'affichait jamais (sa `Visibility` posée en code bloquait le trigger `IsChecked`) — il utilise l'`Opacité` comme la coche de `CheckBox`, et sa taille suit `BoxSize` (diamètre = `BoxSize` / 2). `ProgressBarCustom` : `CornerRadius` par défaut `1000` (pilule) → `6` (rectangle, coins légèrement arrondis). `DatePickerCustom` : la flèche ▼ devient une icône calendrier dessinée en code + `CalendarIconColor` (`null` = `Foreground`) + `CalendarBackground` (fond de la Popup, `null` = blanc, accepte `ImageBrush`) ; `FirstDayOfWeek` expliqué (première colonne du calendrier). `TabControlCustom` : `TabHeight` (`32`, les onglets ne sont plus coupés) + `TabBackground` (fond de la barre) + `TabFontWeight` + `SelectedTabBorderBrush` (`null` = `TabBorderBrush`) + `TabSpacing` (`4`) ; la barre d'onglets touche la zone de contenu (plus de jour de 4 px).
- **v28** — Correctifs d'après le test visuel de Samuel. `ButtonCustom` : nouvelle propriété `LoadingColor` (`Brush`, `null` = `Foreground`) — la couleur de l'arc de chargement (avant, c'était toujours la couleur du texte). `DatePickerCustom` : le `Calendar` suit maintenant `CalendarBackground` — avant, son fond interne blanc restait visible comme une bordure blanche autour du calendrier quand on changeait le fond de la Popup (quand `CalendarBackground` n'est pas définie, le calendrier reste transparent). `TabControlCustom` : `TabSpacing` ne met plus de marge en haut ni en bas — la marge uniforme coupait les onglets (la `TabPanel` ne tient pas compte de la marge verticale dans sa hauteur) ; le converter est renommé `DoubleToHorizontalMarginConverter` (`TabSpacing` / 2 à gauche et à droite, 0 en haut et en bas).
- **v29** — `TabControlCustom` : les onglets n'étaient plus coupés, mais leurs 4 coins arrondis laissaient une encoche sombre côté contenu. Les coins côté contenu sont maintenant carrés (`TabCornerRadiusConverter`) : l'onglet se pose à plat sur la zone de contenu.
- **v30** — `TabControlCustom` : onglets coupés à droite et en bas, et mal incrustés. La marge `TabSpacing` passe du `TabItem` au `tabBorder` (dans le template, donc dans la taille souhaitée) ; l'onglet sélectionné n'a plus de bordure côté contenu et chevauche de 1 px la bordure de sa page (une seule surface).
- **v49** — Refonte navigation + visuel : barre latérale en 4 sections (Contrôles, Systèmes, Propriétés partagées, Générateur) avec un bouton Accueil surligné, recherche qui filtre chaque section (les sections vides se masquent), thème complet de l'app via ThemeManager (les ressources Vitrine* sont supprimées), sélecteur de thème Clair/Sombre/Vert dans la barre latérale, Accueil découpé en 4 groupes avec titres. Les cartes d'exemples sont inchangées. Vitrine : 612 exemples + 38 blocs de code, 39 pages. **Compilée, 0 erreur** (vérifiée ici, SDK .NET 10) ; le test visuel sous Windows reste à faire.
- **v48** — Page Générateur (méga-custom) : choisir un contrôle, régler toutes ses propriétés (les siennes et celles héritées de WPF) avec nos propres contrôles (ToggleSwitch, NumericUpDown, ColorPicker, ComboBox, TextBox, DatePicker, TimePicker), récupérer le XAML et le C# générés — seulement ce qui a changé par rapport au contrôle de base ; recherche de contrôles + filtre de propriétés ; listes (ItemsSource) et images non générées (à ajouter à la main). Vitrine : 612 exemples + 38 blocs de code, 39 pages. **Compilée, 0 erreur** (vérifiée ici, SDK .NET 10) ; le test visuel sous Windows reste à faire.
- **v47** — Propriétés partagées + Données enrichie : carte « Propriétés partagées » sur les 30 pages de contrôles (liens vers les pages partagées) ; 5 nouvelles pages partagées — Néon (27 contrôles), Coins arrondis (28), Badge (28), Bordure (tous + FocusedBorderBrush sur 12 champs), Watermark (10 champs) — chacune avec recherche, mode full custom (nos propres contrôles) et XAML généré à copier ; page Données : +10 cartes utilitaires (champs obligatoires, priorités, groupe, filtre, identifiant, favoris, DataChanged, boîte à outils, GetAllData, FindByDataName) ; Thème : pas de carte-lien par contrôle (c'est un système, pas une propriété). Vitrine : 607 exemples + 37 blocs de code, 38 pages. **Compilée, 0 erreur** (vérifiée ici, SDK .NET 10) ; le test visuel sous Windows reste à faire.
- **v46** — Les 3 idées approuvées + CustomRegex, thème et data : PasswordReveal `MinimumStrength` + `IsStrongEnough` ; `CustomRegex` + `IsValid` + validateur (`IsRegexValid` + `RegexError`) sur les 2 mots de passe ; ColorPicker : bouton « Copier le Hex » ; RangeSlider : `ValueTooltipCombined` (bulle unique « 20 – 80 ») ; nouveau système de thème (`Theme` + `ThemeManager`, Clair/Sombre fournis, `ApplyTheme`, `ThemeChanged`) ; nouveau système de data-attributes (`DataHelper`, `FindByData`, `DataChanged`) ; Vitrine : 550 exemples + 32 blocs de code, 33 pages (Thèmes + Données). **Compilée, 0 erreur** (vérifiée ici, SDK .NET 10) ; le test visuel sous Windows reste à faire.
- **v45** — Corrections demandées par Samuel : RangeSlider `ValueTooltip` (bulle de valeur sur chaque pastille) ; ScrollViewer : exemple horizontal sans barre verticale ; TagBox : zone de texte descendue de 2 px + centrée ; ColorPicker : carré d'aperçu et pastilles nets, code PresetColors visible dans la carte ; TabControl : zone de contenu reliée aux onglets (coins carrés côté onglets) ; Vitrine : les 12 exemples avec dropdown ouvert sont fermés par défaut + bouton « Ouvrir » pour ouvrir à la demande ; PasswordReveal : force par vrais regex (Fort = 12+ caractères ET 4 types), `Strength` lisible même si la barre est cachée, nouvelle carte « Valider la force ». Vitrine : 541 exemples + 30 blocs de code. **Compilée, 0 erreur** (vérifiée ici, SDK .NET 10) ; le test visuel sous Windows reste à faire.
- **v44** — Corrections demandées par Samuel après son test visuel : RangeSlider rendu corrigé (défauts directs + Bindings simples, la retombée MultiBinding ne produisait rien) ; Badge : `BadgeBorderBrush` + `BadgeBorderThickness` (28 contrôles), Badge retiré de TabControl et ScrollViewer, Badge à côté du texte (CheckBox / ToggleSwitch / RadioButton), Badge Rating éloigné de 4 px, Badge Card pilule indépendante ; TagBox : zone de texte vide centrée en Y ; DividerCustom : `TextLineGap` (jour vide entre le texte et le trait) ; Vitrine : texte du switch de thème clair en sombre, piste de la scrollbar de nav distincte, lignes de nav espacées de la scrollbar, texte CheckBox / RadioButton / ToggleSwitch clair en sombre (Foreground hérité), exemple de défilement horizontal refait. Vitrine : 539 exemples + 30 blocs de code. **Compilée, 0 erreur** (vérifiée ici, SDK .NET 10) ; le test visuel sous Windows reste à faire.
- **v43** — Attribut `[ToolboxBitmap]` ajouté sur les 30 contrôles : il pointe explicitement vers l'icône embarquée (`CustomObjectWPF.Model.<Nom>.bmp`) pour que Visual Studio l'affiche dans la boîte à outils (la convention par nom de ressource seule ne suffisait pas — les icônes n'apparaissaient pas malgré Nettoyer + Régénérer + Reset + redémarrage de VS). Vitrine : 538 exemples + 30 blocs de code. **Compilée, 0 erreur** (vérifiée ici, SDK .NET 10) ; le test visuel sous Windows reste à faire (les icônes dans la boîte à outils).
- **v42** — Les 30 icônes déménagent dans un dossier à part (`CustomObjectWPF/Icons/`, au lieu de `Model/`) ; le `.csproj` embarque `Icons\*.bmp` avec un `LogicalName` qui garde le nom de ressource attendu par Visual Studio (`CustomObjectWPF.Model.<Nom>.bmp`) pour que les icônes apparaissent dans la boîte à outils. Icônes refaites, plus lisses (dessin 256x256 + réduction LANCZOS à 16x16). Vitrine : 538 exemples + 30 blocs de code. **Compilée, 0 erreur** (vérifiée ici, SDK .NET 10) ; le test visuel sous Windows reste à faire (les icônes dans la boîte à outils).
- **v41** — Icônes refaites : plus lisses et plus détaillées (anti-crénelage — dessin en 64x64 puis réduction LANCZOS à 16x16, bords lisses comme les icônes de base de WPF ; `PaginationCustom` et `DividerCustom` redessinés). Les icônes de la v40 étaient trop pixelisées. Vitrine : 538 exemples + 30 blocs de code. **Compilée, 0 erreur** (vérifiée ici, SDK .NET 10) ; le test visuel sous Windows reste à faire (les icônes dans la boîte à outils).
- **v40** — Icônes 16x16 pour la boîte à outils : une icône par contrôle (30 fichiers `.bmp`, formes géométriques propres dessinées en code, fond transparent, embarquées dans la DLL comme `EmbeddedResource` — convention Visual Studio `CustomObjectWPF.Model.<Nom>.bmp`). Vitrine : 538 exemples + 30 blocs de code ; 1 label « (nouveau v34) » retiré (RA2.2.2.1 : à la v40, v34 et moins). **Compilée, 0 erreur** (vérifiée ici, SDK .NET 10) ; le test visuel sous Windows reste à faire (les icônes dans la boîte à outils).
- **v39** — La librairie devient un projet de bibliothèque de classes WPF (`CustomObjectWPF.csproj`, `net10.0-windows` + `UseWPF`) réutilisable dans d'autres projets : les 32 fichiers (30 contrôles + `Common.cs` + `Version.cs`) déménagent de `CustomObject/Model/` vers `CustomObjectWPF/Model/` (même namespace `CustomObjectWPF.Model`, aucun changement de code) ; `Class1.cs` (gabarit vide) supprimé ; la vitrine référence la bibliothèque par `ProjectReference` ; le `xmlns` devient `clr-namespace:CustomObjectWPF.Model;assembly=CustomObjectWPF` ; les logs déménagent dans `CustomObjectWPF/Updates Logs/` (`Log-v39.txt` = log détaillé RA17.6). Vitrine : 538 exemples + 30 blocs de code ; 6 labels « (nouveau v33) » retirés (RA2.2.2.1 : à la v39, v33 et moins). **Compilée, 0 erreur** (vérifiée ici, SDK .NET 10) ; le test visuel sous Windows reste à faire.
- **v38** — Suppressions : `ProgressBarCustom.IsIndeterminate` + `IndeterminateBlockWidth` (le bloc animé — seul l'arc qui tourne de `CircularProgressBarCustom.IsIndeterminate` reste, mode gif), `BadgeCustom` + `EmptyStateCustom` (le badge devient une propriété partout, l'état vide n'a plus de contrôle dédié). Badge en propriété sur les 30 contrôles : `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` (texte null = pas de badge, `""` = point 12 px, position `TopRight`, fond rouge `#FFE53935`, texte blanc, débordement 10 px, bordure blanche 2 px). Zones de code refaites : XAML simple sans commentaires + C# (comment interagir avec le contrôle). Nouvelles propriétés : `SearchBoxCustom` + `AutoCompleteBoxCustom` (`DropdownBackground` / `DropdownBorderBrush` / `DropdownBorderThickness` / `DropdownCornerRadius`, `SuggestionHoverBackground` / `SuggestionHoverForeground`), `TimePickerCustom` (`PopupForeground`, `MillisecondStep` = 100 — le `TimeFormat` règle maintenant la Popup : secondes et millisecondes quand le format les contient), `ToastCustom` (`ProgressTrackBrush`, `ProgressBarCornerRadius` = 2), `SegmentedControlCustom` (`ImageSize` = 20, `ImageSpacing` = 8, `SegmentedItem` `{ Text, Image }`), `PaginationCustom` (`PageButtonWidth` / `PageButtonHeight` = 32, `PageButtonBackground` / `PageButtonForeground` / `PageButtonBorderBrush`), `DividerCustom` (`TextSpacing`, `TextCornerRadius` = 0, `TextBackground`, `TextPadding`) ; `TagBoxCustom` : `TagCornerRadius` par défaut 6 (au lieu de 1000). Correctifs : molette sur `ListBoxCustom` / `ComboBoxCustom`, coins bas du rectangle intérieur du `ComboBoxCustom`, `TagBoxCustom` (coins, impossible d'écrire quand vide, watermark centré en Y), `ToastCustom` (Néon sur couche interne — le texte ne floute plus —, X décalé au survol, barre de progression saccadée + customisable), `RangeSliderCustom` refondu (les pastilles et la plage s'affichent). Vitrine : thème par `ToggleSwitchCustom` dans la barre latérale (au lieu du gros bouton) + scrollbars qui suivent le thème. Vitrine : 538 exemples + 30 blocs de code ; 80 labels « (nouveau v38) » ; labels v32 retirés (RA2.2.2.1 : à la v38, v32 et moins). **Compilée, 0 erreur** (vérifiée ici, SDK .NET 10) ; le test visuel sous Windows reste à faire.
- **v37** — 11 nouveaux contrôles : `TimePickerCustom` (champ d'heure, `SelectedTime` TwoWay, `TimeFormat` = `"HH:mm"`, `MinuteStep`, sélecteur en Popup avec flèches, `ClockIconColor`, `PopupBackground`, événement `TimeChanged`), `TagBoxCustom` (champ de tags, pastilles avec X, `Tags`, `TagBackground` / `TagForeground`, `AllowDuplicates`, `MaxTags`, événements `TagAdded` / `TagRemoved`), `ToastCustom` (titre + texte, `IsOpen`, `Duration` en secondes — 0 = reste jusqu'au X —, `ShowProgressBar`, `Position` bas-gauche par défaut, `ShowCloseButton`, événements `Click` / `Closed`), `AutoCompleteBoxCustom` (suggestions pendant qu'on tape, `ItemsSource`, `DisplayMemberPath`, `FilterMode`, `MaxSuggestions`, événement `SuggestionSelected`) + autocomplétion dans `SearchBoxCustom` (mêmes propriétés + événement `SuggestionChosen`, qui ne lance pas `Search` tout seul), `SegmentedControlCustom` (boutons collés, un seul actif, `SelectedItem` / `SelectedIndex`, `SelectionChanged`), `BadgeCustom` (pastille sur un élément : chiffre, point, étiquette), `ScrollViewerCustom` (scrollbar full customisable : pastille, piste, survol, appui, largeur, coins, opacité, flèches) + les mêmes 8 propriétés de scrollbar sur `ListBoxCustom` et `ComboBoxCustom`, `RangeSliderCustom` (slider à deux pastilles, plage min/max, `LowerValue` / `UpperValue`, événements `LowerValueChanged` / `UpperValueChanged`), `PaginationCustom` (numéros + Précédent / Suivant, `MaxVisiblePages` avec « … », événement `PageChanged`), `EmptyStateCustom` (état vide : `IconKind` + `Icon`, `Title` / `Description`, `ButtonContent`, événement `ButtonClicked`), `DividerCustom` (séparateur stylé, `LineStyle` Solid / Dashed / Dotted, `Text` au milieu) ; `TextBoxCustom` : `InputMask` (regex) + validation visuelle (`IsValid` / `ErrorMessage`, bordure rouge + message sous le champ) ; vitrine : bascule thème sombre / clair (bouton dans la barre latérale) + recherche poussée dans la navigation (contrôles + propriétés, avec autocomplétion). Vitrine : 495 exemples + 32 blocs de code (183 nouvelles cartes + 11 blocs) ; 2 labels expirés retirés (RA2.2.2.1 : à la v37, v31 et moins). **Compilée, 0 erreur** (vérifiée ici, SDK .NET 10) ; le test visuel sous Windows reste à faire.
- **v36** — `SliderCustom` : la bulle `ValueTooltip` est centrée au-dessus de la pastille (la boule), et non plus au-dessus de la souris — quand on attrape la pastille par le bord, la souris est décalée du centre, et la bulle paraissait de travers (demande de Samuel, « dernière correction en date »). Vitrine : 312 exemples + 21 blocs de code (aucune nouvelle carte). **Compilée, 0 erreur** (vérifiée ici, SDK .NET 10) ; le test visuel sous Windows reste à faire (bulle au-dessus de la pastille, bouton seul du FilePicker avec ses coins arrondis, Popup du ColorPicker, boîte de dialogue du FilePicker, animation indéterminée).
- **v35** — DÉCOUPAGE de la librairie en un fichier par contrôle (23 fichiers : un par contrôle + `Common.cs` (helpers et converters partagés) + `Version.cs` (VERSION + historique, un seul endroit) ; même namespace `CustomObjectWPF.Model`, même API — aucun changement pour le code qui utilise les contrôles ; le `.csproj` SDK-style prend tous les `.cs` du dossier automatiquement, donc on supprime juste l'ancien `CustomObjectWPF.cs` et on met les 23 fichiers à la place). `FilePickerCustom` : en mode bouton seul (`ShowTextBox` = faux), le bouton prend le `CornerRadius` COMPLET du contrôle (avant, coins de droite seulement, il paraissait carré) ; appliqué au `Loaded` du bouton (son template s'applique après celui du contrôle). Vitrine : 312 exemples + 21 blocs de code (aucune nouvelle carte). **Compilée, 0 erreur** (vérifiée ici, SDK .NET 10) ; le test visuel sous Windows reste à faire (bouton seul du FilePicker avec ses coins arrondis, Popup du ColorPicker, boîte de dialogue du FilePicker, animation indéterminée).
- **v34** — Correctifs d'après le 2e test visuel de Samuel : `SliderCustom` : la bulle `ValueTooltip` suit maintenant la souris (placement en coordonnées écran, repositionnée à chaque mouvement — `PlacementTarget` ne suivait pas) ; `CircularProgressBarCustom.IsIndeterminate` refait comme `ButtonCustom.IsLoading` (`BeginAnimation` direct, plus de `Storyboard` qui ne tournait pas) ; `RatingCustom.StarShape` gagne `Chili` (piment), `Flame` (flamme), `Lightning` (éclair) ; `FilePickerCustom.ShowTextBox` = faux = vraiment juste le bouton (cadre du champ masqué, marge à 0). Vitrine : 1 label expiré retiré (RA2.2.2.1 : à la v34, v28 et moins), 1 nouvelle carte (les 3 nouvelles formes). Vitrine : 312 exemples + 21 blocs de code. **Compilée, 0 erreur** (vérifiée ici, SDK .NET 10) ; le test visuel sous Windows reste à faire (bulle du Slider, spinner circulaire, nouvelles formes, bouton seul du FilePicker, Popup du ColorPicker, boîte de dialogue du FilePicker, animation indéterminée).
- **v33** — Correctifs d'après le test visuel de Samuel : `SearchBoxCustom` : le X apparaît quand on tape (visibilité gérée en code, plus seulement par trigger) ; `RatingCustom` : `BorderBrush` = contour de chaque icône (+ `BorderThickness` = épaisseur) et `StarShape` (`Star` / `Heart` / `Circle` / `Diamond`) ; `CircularProgressBarCustom.IsIndeterminate` (arc animé qui tourne, sans %) ; `SliderCustom.ValueTooltipFormat` par défaut `"0.##"` (2 décimales max, plus de méga-float) ; `FilePickerCustom` : `DefaultExt` + `AddExtension` (choisir l'extension en Save) et `ShowTextBox` (bouton seul). Vitrine : barre latérale en Grid (la liste défile enfin), recherche élargie, 43 labels expirés retirés (RA2.2.2.1), chemins d'exemple génériques (`C:\Users\Public\Documents`). Vitrine : 311 exemples + 21 blocs de code. **Compilée, 0 erreur** (vérifiée ici, SDK .NET 10) ; le test visuel sous Windows reste à faire (Popup du ColorPicker, boîte de dialogue du FilePicker, bulle du Slider, animation indéterminée, spinner circulaire).
- **v32** — 4 nouveaux contrôles : `RatingCustom` (note par étoiles : `Value` TwoWay, `Maximum` = 5, `AllowHalfStars`, `IsReadOnly`, `StarSize` / `StarSpacing`, `FilledBrush` / `EmptyBrush` / `HoverBrush`, événement `ValueChanged`, clavier flèches / Début / Fin) ; `CircularProgressBarCustom` (anneau : `Value` / `Minimum` / `Maximum`, `RingThickness` = 8, `StartAngle` = -90, `ShowPercentage` vrai par défaut, `PercentageForeground`) ; `FilePickerCustom` (choix de fichier : `SelectedFilePath` TwoWay, `Filter`, `Mode` Open/Save, `ButtonContent`, événement `FilePicked`) ; `ColorPickerCustom` (sélecteur de couleur : `SelectedColor` TwoWay, `PresetColors`, `IsDropDownOpen`, champ Hex, événement `ColorChanged`). `ProgressBarCustom.IsIndeterminate` (bloc animé + `IndeterminateBlockWidth` = 0,4) ; `SliderCustom.ValueTooltip` (bulle pendant le drag + `ValueTooltipFormat` / `Background` / `Foreground`). Harmonisation `NeonRadius` à 20 partout (RA5.8.1 : les 5 contrôles récents étaient à 12). Vitrine : 305 exemples + 21 blocs de code. **Compilée, 0 erreur** (vérifiée ici, SDK .NET 10) ; le test visuel sous Windows reste à faire (Popup du ColorPicker, boîte de dialogue du FilePicker, bulle du Slider, animation indéterminée).
- **v31** — Revue de code + exemples manquants. `TabControlCustom` : `TabSpacing` suit maintenant le sens de la barre (`TabSpacingMarginConverter` : gauche / droite en `Top` / `Bottom`, haut / bas en `Left` / `Right` — avant, en `Left` / `Right`, pas de jour entre les onglets empilés et un vide de `TabSpacing / 2` côté contenu) ; coins bas-gauche / bas-droite inversés corrigés en position `Bottom`. `DatePickerCustom` : un champ vide **efface** la date (`SelectedDate = null`, avant l'ancienne date revenait toujours) et le champ est reformaté après une saisie valide. `NumericUpDownCustom` : le texte « NaN » n'est plus accepté. Vitrine : 41 nouvelles cartes d'exemples (246 au total, une par propriété — `TabPosition = Right`, les couleurs des onglets, les couleurs de sélection du `ComboBoxCustom`, `NeonColor` / `NeonRadius` partout, etc.) et blocs « Code à copier-coller » complétés. **Compilée, 0 erreur** (vérifiée ici, SDK .NET 10) ; le test visuel des onglets (surtout `Left` / `Right`) reste à faire sous Windows.

Le compteur `VERSION` est dans `Version.cs` (classe `LibraryVersion`), avec l'historique : **+1 à chaque modification**.

---

## Stack et prérequis

- C# / WPF (.NET 10, Windows) — la librairie compile sans erreur, vérifiée à chaque modification.
- Codé en dialogue avec une IA (vibe coding), relu et testé par compilation à chaque étape. Le rendu visuel est testé sous Windows.
- Aucune dépendance externe, aucun package NuGet.
 