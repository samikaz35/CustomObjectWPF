# CustomObjectWPF

Mon premier projet en **VibeCoding**.

L'idée, c'est d'expérimenter le vibe coding — coder en décrivant ce que je veux à une IA, puis itérer — en créant des **assets pour mes futurs projets WPF** : une librairie de contrôles custom, prêts à copier-coller.

> **Version actuelle : v31** — 17 contrôles, 246 exemples + 17 blocs de code dans la vitrine.

---

## Table des matières

- [C'est quoi ?](#cest-quoi-)
- [Pour l'utiliser (3 étapes)](#pour-lutiliser-3-étapes)
- [La vitrine (démo)](#la-vitrine-démo)
- [Les idées de base (à lire une fois)](#les-idées-de-base-à-lire-une-fois)
  - [Un seul fichier, autonome](#un-seul-fichier-autonome)
  - [Le Néon](#le-néon)
  - [Le Watermark (texte d'aide)](#le-watermark-texte-daide)
  - [Les défauts neutres (thème blanc)](#les-défauts-neutres-thème-blanc)
- [Les 17 contrôles, en détail](#les-17-contrôles-en-détail)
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
  - [DatePickerCustom](#datepickercustom)
  - [TabControlCustom](#tabcontrolcustom)
  - [ExpanderCustom](#expandercustom)
- [Les événements](#les-événements)
- [Cas d'utilisation (recettes)](#cas-dutilisation-recettes)
- [Historique des versions](#historique-des-versions)
- [Stack et prérequis](#stack-et-prérequis)

---

## C'est quoi ?

Une librairie de **17 contrôles WPF custom** dans **un seul fichier C#** (`CustomObjectWPF.cs`), sans aucune dépendance externe. Les images (œil, loupe, X) sont intégrées directement dans le fichier en base64 : **le fichier voyage seul**, pas besoin de dossier d'images.

Chaque contrôle a ses propres propriétés utiles (coins arrondis, néon, texte d'aide, icônes...) et **garde le comportement normal de WPF** : les `Style`, les `Trigger` et les `Binding` marchent comme d'habitude.

| Contrôle | C'est quoi, en une phrase |
| --- | --- |
| `ButtonCustom` | Bouton avec coins arrondis, couleurs au survol et au clic, néon et icône. |
| `CheckBoxCustom` | Case à cocher stylée : taille de la case, coche colorée, néon. |
| `ToggleSwitchCustom` | Interrupteur on/off avec couleurs personnalisées. |
| `CardCustom` | Carte avec titre, contenu et néon. |
| `SliderCustom` | Curseur avec piste et pastille colorées. |
| `ListBoxCustom` | Liste avec sélection stylée — même des cartes dedans. |
| `TextBoxCustom` | Champ texte avec Watermark et néon. |
| `PasswordBoxCustom` | Mot de passe classique, avec un `Password` bindable. |
| `PasswordRevealCustom` | Mot de passe + œil pour révéler le texte. |
| `SearchBoxCustom` | Barre de recherche : loupe cliquable, X pour effacer, Watermark, événements. |
| `NumericUpDownCustom` | Nombre avec boutons +/−, molette, flèches et format d'affichage. |
| `ComboBoxCustom` | Liste déroulante avec Placeholder et sélection lisible. |
| `RadioButtonCustom` | Bouton radio : cercle + libellé, un seul choix par `GroupName`. |
| `ProgressBarCustom` | Barre de progression avec remplissage coloré et pourcentage optionnel. |
| `DatePickerCustom` | Champ de date : saisie au clavier ou calendrier, format et Watermark. |
| `TabControlCustom` | Onglets stylés : position de la barre, couleurs sélectionné / non sélectionné. |
| `ExpanderCustom` | Section repliable : en-tête cliquable et flèche. |

---

## Pour l'utiliser (3 étapes)

**1.** Copie `CustomObjectWPF.cs` dans ton projet (n'importe quel dossier).

**2.** Ajoute le namespace dans ton XAML :

```xml
xmlns:custom="clr-namespace:CustomObjectWPF.Model"
```

**3.** Utilise un contrôle :

```xml
<custom:PasswordRevealCustom Password="secret123" Width="320" Height="42"
                             CornerRadius="10" Watermark="Mot de passe" />
```

C'est tout. **Pas de package NuGet, pas de DLL à référencer, pas de dossier d'images à copier.**

### Un exemple complet (fenêtre de connexion)

```xml
<Window x:Class="MonApp.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:custom="clr-namespace:CustomObjectWPF.Model"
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

Le projet `Vitrine/` montre **tous les contrôles** avec une navigation : **une page par contrôle, un exemple par propriété** (246 exemples), avec des cas d'utilisation concrets (quantité, note sur 10, prix, courriel, téléphone...).

Pour la lancer :

- Ouvre `Vitrine.csproj` dans Visual Studio 2022, puis **F5** (ou `dotnet run`).
- La barre de recherche en haut de la barre latérale filtre la liste des contrôles (tape « pass » : il ne reste que les mots de passe).
- Clique un contrôle dans la liste (ou une carte de l'accueil) : sa page s'affiche.
- **En bas de chaque page, un bloc « Code à copier-coller »** : le XAML complet du contrôle, avec toutes ses propriétés (valeurs d'exemple = les défauts). Tu sélectionnes, tu copies, tu colles dans ton XAML (il faut juste le `xmlns:custom`, déjà en haut de la fenêtre de la vitrine).
- Les cartes d'exemples sont **sombres** (le décor de la vitrine) : les contrôles y montrent leurs vrais défauts (fond blanc, texte noir). Chaque exemple ne change que la propriété qu'il montre — le reste, c'est le défaut.

La vitrine est habillée en sombre (c'est son décor), mais **le look par défaut de la librairie n'a pas changé** : fond blanc classique, texte noir, lisible sur thème blanc.

---

## Les idées de base (à lire une fois)

### Un seul fichier, autonome

Toute la librairie tient dans `CustomObjectWPF.cs`. Les icônes (œil ouvert/fermé, loupe, X) sont intégrées en base64 dans le fichier : si tu copies le `.cs` seul dans un autre projet, les icônes suivent, rien ne manque.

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

## Les 17 contrôles, en détail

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
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `20` / `Cyan` | La lueur. |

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
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `12` / `Cyan` | La lueur. |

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
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `12` / `Cyan` | La lueur. |

```xml
<custom:ProgressBarCustom Value="42" Maximum="100" ShowPercentage="True" Width="300" />
<custom:ProgressBarCustom Value="30" Maximum="50" FillBrush="Green" TrackBrush="#FFDDDDDD" />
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
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `12` / `Cyan` | La lueur. |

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
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `12` / `Cyan` | La lueur (sur la zone de contenu, pas sur les onglets). |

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
| `Neon` / `NeonRadius` / `NeonColor` | `bool` / `double` / `Color` | `False` / `12` / `Cyan` | La lueur. |

```xml
<custom:ExpanderCustom Header="Détails" IsExpanded="True">
    <TextBlock Text="Le contenu caché." />
</custom:ExpanderCustom>
```

## Les événements

| Événement | Contrôle | Déclenché quand... | En XAML |
| --- | --- | --- | --- |
| `Search` | `SearchBoxCustom` | On appuie sur **Entrée** dans la barre. | `Search="MaMethode"` |
| `SearchIconClicked` | `SearchBoxCustom` | On **clique sur la loupe**. Sa propre action, séparée de `Search` : tu y attaches ce que tu veux (ex. : lancer la recherche). | `SearchIconClicked="MaMethode"` |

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

---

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
- **v31** — Revue de code + exemples manquants. `TabControlCustom` : `TabSpacing` suit maintenant le sens de la barre (`TabSpacingMarginConverter` : gauche / droite en `Top` / `Bottom`, haut / bas en `Left` / `Right` — avant, en `Left` / `Right`, pas de jour entre les onglets empilés et un vide de `TabSpacing / 2` côté contenu) ; coins bas-gauche / bas-droite inversés corrigés en position `Bottom`. `DatePickerCustom` : un champ vide **efface** la date (`SelectedDate = null`, avant l'ancienne date revenait toujours) et le champ est reformaté après une saisie valide. `NumericUpDownCustom` : le texte « NaN » n'est plus accepté. Vitrine : 41 nouvelles cartes d'exemples (246 au total, une par propriété — `TabPosition = Right`, les couleurs des onglets, les couleurs de sélection du `ComboBoxCustom`, `NeonColor` / `NeonRadius` partout, etc.) et blocs « Code à copier-coller » complétés. **Relue mais pas encore compilée** : compiler (F5) et vérifier les onglets à l'œil (surtout `Left` / `Right`) avant de valider.

Le compteur `VERSION` est en tête de `CustomObjectWPF.cs`, avec l'historique : **+1 à chaque modification**.

---

## Stack et prérequis

- C# / WPF (.NET 10, Windows) — la librairie compile sans erreur, vérifiée à chaque modification.
- Codé en dialogue avec une IA (vibe coding), relu et testé par compilation à chaque étape. Le rendu visuel est testé sous Windows.
- Aucune dépendance externe, aucun package NuGet.
 