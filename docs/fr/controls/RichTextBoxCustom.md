**[English](../../controls/RichTextBoxCustom.md)** · Français

# RichTextBoxCustom

Un champ de texte riche, comme la zone d'édition de Word : une barre d'outils de mise en forme
en haut, lecture Markdown, recherche dans le texte, zoom et comptage de mots.
La barre d'outils est masquée par défaut (`ShowToolbar`) : le champ ressemble
à une zone de texte ordinaire jusqu'à ce que vous l'activiez.

| Propriété | Type | Défaut | Rôle |
| --- | --- | --- | --- |
| `Text` | `string` | `""` | Le texte brut, sans mise en forme. Définir `Text` remplace tout le document (mise en forme perdue). Lié en TwoWay par défaut depuis la v56 (comme le `TextBox` de WPF) : la saisie atteint votre source à chaque changement (pas seulement à la perte de focus), et `null` venant d'une liaison est contraint à `""`. |
| `Document` | `FlowDocument` | `null` (= un nouveau document vide) | Le document complet (texte + mise en forme). Définissez-le pour partir d'un texte mis en forme ; `Text` le remplace ensuite. Lié en TwoWay par défaut depuis la v57. Définir `Text`/`Document` au contenu déjà affiché (fins de ligne normalisées) conserve l'historique Undo/Redo (v57) ; un contenu différent remplace le document et l'efface. |
| `StyledText` | `string` | `""` | La vue stylée du document (nouveau en v60) : des balises courtes (`[bold]`, `[color=#FF0000]`, `[h1]`, `[list]`, `[codeblock]`, `[hr]`…) couvrant chaque style de la barre d'outils. La définir remplace le document (une unité Undo) ; la lire renvoie la forme canonique du document actuel, donc définir → lire peut normaliser la chaîne et lire → définir est stable. Liée en TwoWay par défaut. Les balises inconnues ou mal formées se dégradent en texte littéral, jamais une exception ; les couleurs sont en hexadécimal seulement (`#RRGGBB` / `#AARRGGBB`), `[size=]` est borné à 1–512, les liens ne gardent que http/https/mailto, et l'entrée est tronquée à `MaxPasteTextChars` avant l'analyse. Voir [StyledText et MarkdownText](#styledtext-and-markdowntext). |
| `MarkdownText` | `string` | `""` | La vue Markdown standard du même document (nouveau en v60) : titres `#`, `**bold**`, listes (imbriquées, ordonnées), citations, code clôturé, règles `---` et tableaux GFM rendus comme de vrais tableaux. La définir remplace le document par le Markdown décrit (une unité Undo) ; la lire renvoie le Markdown canonique (titres en `#`, listes renumérotées, tableaux réémis avec leurs alignements). Liée en TwoWay par défaut. En mode aperçu Markdown, elle reflète la source actuelle, et la définir remplace la source et re-rend l'aperçu : une seule vérité. Police, couleur, taille, souligné, surlignage, exposant/indice et alignement ne survivent pas à `MarkdownText` (pertes documentées ; `StyledText` les garde). Voir [StyledText et MarkdownText](#styledtext-and-markdowntext). |
| `ShowToolbar` | `bool` | `False` | Affiche la barre d'outils de mise en forme au-dessus du champ : police, taille, gras / italique / souligné / barré, couleur du texte, surligneur, alignement, puces, numérotation, annuler / rétablir, effacer la mise en forme, le bouton de recherche (loupe) et l'interrupteur visible « Source ⇄ Aperçu » à la fin. |
| `MarkdownPreview` | `bool` | `False` | Lit le texte comme du Markdown (comme Obsidian) : titres, gras, italique, code, listes, citations, liens et règles. Utilisez le bouton visible « Source ⇄ Aperçu » à la fin de la barre d'outils pour basculer entre la source et l'aperçu : en aperçu, les boutons de mise en forme sont désactivés (grisés), seul l'interrupteur reste cliquable. Le texte source n'est jamais modifié. En aperçu, **cliquez un bloc pour éditer sa source Markdown en place** (comme l'aperçu en direct d'Obsidian, simplifié) : le bloc est remplacé par un champ éditable avec sa source — **Échap annule, Ctrl+Entrée (ou cliquer ailleurs) confirme** et l'aperçu se re-rend. Entrée ou F2 sur un bloc focalisé fait la même chose ; cliquer sous le dernier bloc en commence un nouveau. Un bloc à la fois, et jamais quand `IsReadOnly` est true. Les comptages de mots/caractères se mettent à jour en direct pendant que vous tapez dans le bloc (Échap restaure les comptages précédents). La molette de souris fait défiler l'aperçu même pendant l'édition d'un bloc, et aux extrémités haut/bas la molette est remise à la page environnante au lieu de rester coincée. L'édition se fait par bloc (une liste entière à la fois), pas en WYSIWYG caractère par caractère. |
| `MarkdownBlockEditingEnabled` | `bool` | `True` | Permet d'éditer un bloc Markdown en place dans l'aperçu (nouveau en v57). `False` = l'aperçu reste en lecture seule (sélection et copie fonctionnent toujours) pendant que le mode source reste éditable — contrairement à `IsReadOnly`, qui verrouille tout. Passer à `False` pendant une édition de bloc confirme l'édition. |
| `Zoom` | `double` | `1` | Zoome tout le champ (éditeur + aperçu), de 0,5 à 3,0. Hors plage = ramené dedans ; NaN = 1,0. |
| `SearchText` | `string` | `""` | Le texte à rechercher. `FindNext()` / `FindPrevious()` sélectionnent la correspondance suivante / précédente (avec retour au début), sans tenir compte de la casse, `false` quand vide ou introuvable. La correspondance est surlignée exactement sur le mot recherché. La barre d'outils a aussi son propre bouton de recherche (loupe, à la fin) : il ouvre une petite zone de recherche avec Suivant / Précédent. |
| `WordCount` | `int` | lecture seule | Le nombre de mots (blocs séparés par des espaces, comme Word). Les espaces insécables (U+00A0, U+202F — ponctuation française) comptent comme séparateurs depuis la v57. |
| `CharacterCount` | `int` | lecture seule | Le nombre de caractères (espaces et sauts de ligne inclus). |
| `SelectedText` | `string` | lecture seule | Le texte actuellement sélectionné (nouveau en v0.1.60), `""` quand rien n'est sélectionné. Lisez-le depuis votre propre barre d'outils ou barre de statut. |
| `IsReadOnly` | `bool` | `False` | Bloque l'édition (le texte reste sélectionnable et copiable). |
| `SpellCheckEnabled` | `bool` | `False` | Le vérificateur orthographique (soulignement ondulé rouge, comme Word). Son dictionnaire suit `UiLanguage` (ou le `Language` hérité) : français, anglais, allemand ou espagnol. |
| `UiLanguage` | `string` | `""` (= `Language` hérité) | Langue des textes propres au contrôle — infobulles de la barre d'outils, comptages de la barre de statut et vérificateur orthographique : `fr-FR`, `en-US`, `de-DE`, `es-ES`… Les textes sont intégrés au contrôle (français, anglais, allemand, espagnol ; toute autre langue retombe sur l'anglais pour les textes, mais le vérificateur orthographique suit le `UiLanguage` que vous définissez (v57 : `UiLanguage="it-IT"` donne un vérificateur italien avec des textes anglais) ; sans `UiLanguage`, le vérificateur garde le `Language` hérité). Vide (défaut) suit le `Language` hérité de la fenêtre, donc définir `Language="fr-FR"` sur votre fenêtre localise le champ sans code supplémentaire. Les infobulles de la barre d'outils, les noms UIA et le texte de statut basculent de façon synchrone quand la langue change ; le rechargement du dictionnaire du vérificateur est regroupé au prochain passage de rendu (c'est la partie coûteuse, et les soulignements se recalculent en différé de toute façon). |
| `CornerRadius` | `CornerRadius` | `10` | Les coins arrondis du champ. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | La couleur de bordure quand le champ a le focus. |
| `Watermark` / `WatermarkColor` | `string` / `Brush` | `""` / gris `#FF808080` | Le texte d'aide (masqué en aperçu Markdown). |
| `Neon` / `NeonColor` / `NeonRadius` | `bool` / `Color` / `double` | `False` / `Cyan` / `20` | La lueur (voir [Le Neon](../concepts.md#the-neon)). |
| `ToolbarBackground` | `Brush` | `null` (= transparent) | Le fond de la barre d'outils. |
| `ToolbarButtonBackground` | `Brush` | `null` (= transparent) | Le fond de chaque bouton de la barre d'outils. |
| `ToolbarButtonHoverBackground` | `Brush` | `null` (= `#14000000`) | Le fond d'un bouton de la barre d'outils au survol. |
| `ToolbarButtonPressedBackground` | `Brush` | `null` (= `#29000000`) | Le fond d'un bouton de la barre d'outils pendant l'appui. |
| `ToolbarButtonActiveBackground` | `Brush` | `null` (= `#FFC7E8F3`) | Le fond d'un bouton de la barre d'outils quand son état est actif (gras sur texte gras). |
| `ToolbarButtonForeground` | `Brush` | `null` (= `Foreground`) | La couleur des icônes et étiquettes des boutons de la barre d'outils. |
| `ToolbarButtonCornerRadius` | `CornerRadius` | `4` | Les coins arrondis de chaque bouton de la barre d'outils. |
| `WheelScrollEnabled` | `bool` | `True` | L'arbitrage de molette en tunnel de la librairie pour l'éditeur et l'aperçu Markdown (même contrat que `ScrollViewerCustom`) : `False` laisse la molette au comportement natif de base. Voir le contrat 17. |
| `ShowStatusBar` | `bool` | `True` | Affiche la barre de statut au bas du champ, avec les comptages de mots et de caractères, comme dans Word. La barre est visible en même temps que la barre d'outils, en mode source et en aperçu Markdown, et les comptages se mettent à jour en direct à chaque changement (saisie, collage, annuler/rétablir, `Text`/`Document` défini en code ou par liaison, et pendant l'édition d'un bloc Markdown). Les comptages restent lisibles depuis `WordCount` et `CharacterCount` quand la barre est masquée. |
| `ToolbarDropDownBackground` | `Brush` | `null` (= le fond de liste du système) | Le fond des listes déroulantes de police et de taille dans la barre d'outils. Un réglage pour les deux listes. |
| `ToolbarDropDownForeground` | `Brush` | `null` (= la couleur de liste du système) | La couleur du texte des listes déroulantes de police et de taille dans la barre d'outils. Un réglage pour les deux listes. |
| `ToolbarDropDownBorderBrush` | `Brush` | `null` (= la bordure du système) | La couleur de bordure des listes déroulantes de police et de taille dans la barre d'outils. Un réglage pour les deux listes. Elle définit aussi la bordure du champ de liste fermé. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= rouge `#FFE53935`) / `null` (= blanc) / `null` (= blanc) / `2` | Le Badge (voir [Le Badge](../concepts.md#the-badge)). |

**Un réglage pour tous les boutons de la barre d'outils, exprès** : le
fond, le survol, l'appui, l'actif, le premier plan et les coins sont
partagés par chaque bouton — il n'y a pas de propriété par bouton (60
propriétés auraient été ingérables). Les icônes sont dessinées
en code (formes géométriques) : elles suivent `ToolbarButtonForeground`
et ne peuvent pas être changées une par une.

**La barre d'outils est adaptative** : quand le champ est trop étroit,
les boutons qui ne tiennent pas tombent dans un menu ≡ (hamburger)
qui ouvre une liste déroulante, comme une barre de navigation Bootstrap.

**Gros documents** : un gros document (> 50 000 caractères ou
> 200 blocs) est mis en forme une fois à sa largeur finale au premier
affichage — la barre de défilement verticale est pré-affichée pour la première
mesure, puis restaurée à `Auto`, pour que WPF ne mette pas en forme
deux fois quand la barre apparaît. Quand la zone est déjà disposée
et qu'une estimation de hauteur bornée montre que le document tient dans
la zone d'affichage sans défilement, le pré-affichage est sauté
(il coûterait la mise en forme supplémentaire qu'il existe pour économiser) ;
au premier affichage, la zone d'affichage n'est pas connue avant la
première mesure, donc un document qui tient dans une zone d'affichage géante
peut encore payer cette mise en forme supplémentaire (~0,75 s au
seuil de 50 000 caractères, à l'échelle de la taille).

**Markdown est un sous-ensemble** (titres `#` … `######`, gras
`**x**`, italique `*x*`, barré `~~x~~`, code en ligne
`` `x` `` et blocs clôturés `` ``` ``, listes `-` / `1.`
(imbriquées), citations `>`, liens `[text](url)`, règles `---`,
tableaux GFM, et échappements par barre oblique inverse). Un marqueur sans son
marqueur fermant reste du texte brut (rien ne plante, rien n'est
mangé).
Les liens s'ouvrent dans le navigateur par défaut — seuls `http`, `https` et `mailto` deviennent cliquables depuis la v57 : un lien `javascript:` ou `file:`, et les liens relatifs, restent du texte brut, et la même liste blanche est vérifiée à nouveau avant l'ouverture, donc un document chargé d'ailleurs ne peut pas glisser un lien dangereux. Deux limites documentées de la syntaxe des liens : une URL de plus de **8 192 caractères** reste du texte littéral, et l'URL se termine à la première `)` — une URL contenant des parenthèses équilibrées (`[x](http://a/(b))`) est coupée là (rare en pratique ; encodez les parenthèses en pourcentage, `%28` / `%29`, pour lier une telle adresse). Un lien `mailto:` portant un paramètre `attach=` (certains clients de messagerie joindraient un fichier local) est rejeté et reste du texte brut ; `subject=` / `body=` continuent de fonctionner. C'est le sous-ensemble utile
pour la lecture rapide et l'aller-retour, pas un analyseur
CommonMark complet.

**Plafonnements de sécurité Markdown (v59)** : l'API publique `MarkdownParser` /
`MarkdownRenderer` est durcie contre les entrées hostiles. `MarkdownOptions` borne le travail : `MaxInputLength` (1 000 000 caractères analysés), `MaxBlocks` (10 000 blocs) et `MaxInlines` (100 000 éléments en ligne + éléments de liste au total — un seul bloc bourré de 300 000 segments d'emphase ne peut pas figer la disposition). Passé un plafond, le reste se rend en texte brut et `MarkdownDocument.Truncated` vaut `true` (la barre de statut de l'aperçu affiche une note « aperçu tronqué »). L'imbrication pathologique de crochets reste en temps linéaire. Les tailles de titres sont bornées à ce que WPF accepte, donc un `Heading1FontSize` hostile ne peut pas faire planter `Render`.

**Plafonnements de sécurité du collage (v59)** : le collage XAML reste bloqué par défaut (`AllowXamlPaste=false`, collage et dépôt). Les collages RTF sont inspectés avant insertion : un champ `INCLUDEPICTURE` (qui téléchargerait une image distante au collage) refuse le format RTF et retombe sur le texte brut ; le contenu OLE intégré `\object` est refusé de la même façon ; les images `\wmetafile` (par ex. copiées de Word) sont acceptées sous un plafond de **16 000 000 pixels**, avec les en-têtes d'image lus avant tout décodage (les bombes de décompression sont refusées fermées). Avec `AllowXamlPaste=true`, le contenu décompressé d'un XamlPackage est compté pendant le flux et plafonné à **96 Mo** au total (bombes zip refusées). Les formats refusés ne ressuscitent jamais par le repli de collage natif : ce que la politique rejette reste dehors, et le contenu assaini est ce qui est inséré. Les refus de collage entier sont observables : l'événement `PasteRefused` se déclenche exactement une fois par tentative refusée (voir [Événements](../validation-and-dialogs.md#events)).

**La recherche est exacte** : `FindNext()` /
`FindPrevious()` cherchent dans le `Text` brut, puis convertissent l'indice de
caractère en position de document Run par Run — la
sélection atterrit exactement sur le mot recherché, même avec une mise en forme
mixte (corrigé en v53, P9).

**`TextChanged` / `SelectionChanged` sont redéclenchés** (simple
`EventHandler`) : les événements du `RichTextBox` interne, relayés
par le contrôle. Depuis la v56, `TextChanged` est aussi déclenché quand
`Text` (ou `Document`) est défini de l'extérieur — code ou liaison —
pour qu'un projet externe puisse observer les chargements de la même façon qu'il
observe la saisie. Pour charger un texte **sans** l'événement, définissez-le
dans une [portée `SilentUpdate`](../concepts.md#silent-loading-silentupdate) :
la valeur et la liaison circulent, l'événement est retenu.

<a id="styledtext-and-markdowntext"></a>

## StyledText et MarkdownText

**StyledText et MarkdownText (nouveau en v60)** : le document
est le pivot — `Text`, `StyledText` et `MarkdownText` sont
trois vues en chaîne du même document. Définir n'importe quelle vue
remplace le document (une unité Undo, comme définir `Text`) ;
lire n'importe quelle vue renvoie sa forme canonique, et
définir → lire → définir est stable. Les deux nouvelles propriétés sont liées en
TwoWay par défaut : une liaison reçoit la forme canonique à
chaque mutation (saisie, barre d'outils, `Text`/`Document` défini).
Les compteurs de mots/caractères restent toujours sur `Text`.
`null` est contraint à `""`.

`StyledText` garde chaque style de la barre d'outils avec des balises courtes.
En ligne : `[bold]`, `[italic]`, `[underline]`,
`[strikethrough]`, `[font=Arial]`, `[size=14]`,
`[color=#FF0000]`, `[highlight=#FFFF00]`, `[sup]`, `[sub]`,
`[code]`, `[link=https://example.com]text[/link]`. Blocs :
`[h1]`…`[h6]`, `[quote]` (plusieurs paragraphes),
`[list][item]…[/item][/list]`, `[list=ordered]`,
`[codeblock]…[/codeblock]` (texte littéral ; échappez un
`[/codeblock]` saisi en `\[/codeblock]`), `[align=center]`
(`left`/`center`/`right`/`justify`), `[hr]`. Une ligne vide
sépare les paragraphes ; un saut de ligne simple est un retour à la ligne.
Les balises imbriquées sont réémises dans un ordre canonique fixe
(lien, police, taille, couleur, surlignage, gras, italique,
souligné, barré, sup/sub, code), donc deux documents visuellement
identiques donnent la même chaîne.

L'échappement est le contrat qui protège le texte de l'utilisateur : à la
sérialisation, `\` est doublé et `[` devient `\[` — rien
d'autre. Le texte saisi `C:\dossier` se relit comme
`C:\\dossier` dans `StyledText`, et un `[font=Arial]` saisi
se relit comme `\[font=Arial]` et reste du texte littéral quand il est
redéfini. `*`, `#` et les accents graves ne signifient rien dans
`StyledText` et ne sont jamais échappés. Une balise inconnue ou mal formée
est du texte littéral, une balise non fermée style jusqu'à la fin de
son bloc, les balises croisées (`[bold][italic]x[/bold]y[/italic]`)
ferment la balise interne avec l'externe et laissent le reste
littéral — jamais une exception, quelle que soit l'entrée. Les couleurs
sont en hexadécimal seulement (`#RRGGBB` ou `#AARRGGBB` ; `[color=red]` reste
du texte littéral), `[size=]` est borné à 1–512
(`[size=0]` se relit `[size=1]`, `[size=9999]` se relit
`[size=512]`), les liens ne gardent que http/https/mailto, et l'entrée
est tronquée à `MaxPasteTextChars` avant l'analyse.

`MarkdownText` est du Markdown standard pur — pas de balises maison —
donc le Markdown collé du monde réel fonctionne tel quel, et
la forme canonique réémet les titres en `#`, renumérote les
listes ordonnées et réémet les tableaux avec leurs alignements.
**Pertes documentées** : police, taille, couleur, surlignage,
souligné, exposant/indice et alignement de paragraphe
existent dans le document et dans `StyledText`, mais ils ne
survivent pas à un aller-retour par `MarkdownText` ; le texte
lui-même survit toujours. C'est exactement pour ça que les deux
entités sont séparées. Un retour à la ligne dans un paragraphe
devient un espace dans `MarkdownText`. Le Markdown hostile se
dégrade de la même façon honnête : les liens `javascript:` perdent le
lien et gardent le texte, le HTML en ligne est lu comme du texte
littéral, les images deviennent leur texte alternatif.

**Les tableaux GFM** se rendent comme de vrais tableaux (en-tête, alignements de
colonnes gauche/centre/droite, gras/liens/code dans les cellules, `\|`
pour un tuyau littéral dans une cellule) et font l'aller-retour avec leurs
alignements. Un tableau mal formé (ligne de séparation manquante,
lignes incohérentes) reste du texte littéral. `StyledText` n'a pas de
balise de tableau : lire un document avec un tableau comme `StyledText`
le dégrade en texte brut (cellules jointes par des espaces, lignes par
des sauts de ligne, styles de cellule perdus) — une perte documentée, avec
les compteurs `Text` inchangés.

L'usage prévu : enregistrer une note mise en forme comme une chaîne.
`note.StyledText` va dans du JSON ou une colonne de base de données tel quel
(`"note": "[bold]Vu[/bold] le [color=#FF0000]10 décembre[/color]"`) ;
le redéfinir restaure la note avec ses styles, caractères saisis
intacts. Lisez plutôt `Text` quand vous ne voulez que
le texte brut, par ex. pour la recherche plein texte. La page
`RichTextBoxCustom` de la vitrine montre chaque balise et bloc en direct,
avec la chaîne récupérée sous chaque exemple.

```xml
<RichTextBoxCustom ShowToolbar="True" Text="Hello world" Watermark="Write your note here..." />
<RichTextBoxCustom ShowToolbar="True" MarkdownPreview="True" Text="# My note&#10;&#10;Some **bold** text." />
<RichTextBoxCustom ShowToolbar="True" StyledText="[bold]Vu[/bold] le [color=#FF0000]10 décembre[/color]" />
<RichTextBoxCustom ShowToolbar="True" MarkdownText="# My note&#10;&#10;Some **bold** text and a list:&#10;&#10;- first&#10;- second" />
```

```csharp
// In code: toolbar, Markdown preview, search, count.
monTexte.ShowToolbar = true;
monTexte.MarkdownPreview = true;
monTexte.SearchText = "fox";
bool trouve = monTexte.FindNext(); // selects the next "fox"
int mots = monTexte.WordCount; // read-only
monTexte.StyledText = "[bold]Vu[/bold] le [color=#FF0000]10 décembre[/color]"; // styled view (v60)
string sauvegarde = monTexte.StyledText; // store as-is (JSON, database); set it back to restore the styles
monTexte.MarkdownText = "# My note"; // standard-Markdown view of the same document (v60)
string markdown = monTexte.MarkdownText; // canonical: "#" headings, renumbered lists, tables with alignments
```

---

[DividerCustom](DividerCustom.md) · [Tous les contrôles](README.md) · [Documentation](../README.md) · [README du projet](../../../README.fr.md)
