**[English](../rich-text.md)** · Français

# Texte riche et Markdown

`RichTextBoxCustom`, vues Markdown et texte stylé, recherche, zoom, mise en forme et sécurité du collage. La référence complète des propriétés reste sur la page du contrôle.

Commencer par la [référence de RichTextBoxCustom](controls/RichTextBoxCustom.md). Cette page est la carte courte de l'ensemble des fonctionnalités.

## Ce qu'il fournit

- Une barre d'outils de mise en forme de style Word.
- Des vues texte brut, Markdown et texte stylé du même document.
- Recherche intégrée, zoom et compteurs de mots/caractères.
- Activation des liens via `LinkClicked` pour les vrais liens.
- Collage XAML bloqué par défaut avec `AllowXamlPaste`.
- Textes d'interface localisés via `UiLanguage` (FR/EN/DE/ES, repli sur l'anglais).

## Votre propre barre d'outils

**Votre propre barre d'outils (nouveau en v0.1.60)** : chaque action de mise en forme est aussi une
méthode publique, donc une barre d'outils externe ne touche jamais au `Document` :
`ToggleBold()` / `ToggleItalic()` / `ToggleUnderline()` /
`ToggleStrikethrough()` (bascules, comme Ctrl+B ; une sélection mixte est
uniformisée au premier appel), `ApplyColor(color)` (applique et
mémorise) / `ApplyColor()` (réapplique la dernière couleur, noir au
départ), `ApplyHighlight(color)` / `ApplyHighlight()` (bascule, jaune
au départ), `ApplyFontFamily("Georgia")`, `ApplyFontSize(20)`
(limitée à 6–200), `ApplyAlignment(TextAlignment.Center)`,
`ToggleBulletedList()`, `ToggleNumberedList()` et
`ClearFormatting()` (retire la mise en forme des caractères de la sélection,
garde le texte et les listes). Elles retournent `false` et ne changent rien en
lecture seule ou en aperçu Markdown. `SelectionIsBold` /
`SelectionIsItalic` / `SelectionIsUnderline` /
`SelectionIsStrikethrough` (`true`/`false`/`null` = mixte) gardent vos
boutons bascule synchronisés, et `SelectedText` lit la sélection.
Cliquer un vrai lien hypertexte lève `LinkClicked` (`e.Url`,
`e.LinkText`) — la librairie ne navigue jamais d'elle-même.

## Où aller ensuite

- [Référence complète de RichTextBoxCustom](controls/RichTextBoxCustom.md)
- [Contrats de comportement](contracts.md)
- [Recettes](recipes.md)


---

[← Index de la documentation](README.md) · [README du projet](../../README.fr.md)
