**[Français](fr/rich-text.md)** · English

# Rich text and Markdown

`RichTextBoxCustom`, Markdown and styled-text views, search, zoom, formatting, and paste safety. The complete property reference stays on the control page.

Start with the [RichTextBoxCustom reference](controls/RichTextBoxCustom.md). This page is the short map of the feature set.

## What it provides

- A Word-style formatting toolbar.
- Plain text, Markdown, and styled-text views of the same document.
- Integrated search, zoom, and word/character counts.
- Link activation through `LinkClicked` for real links.
- XAML paste blocked by default with `AllowXamlPaste`.
- Localized UI text through `UiLanguage` (FR/EN/DE/ES, English fallback).

## Your own toolbar

**Your own toolbar (new in v0.1.60)**: every formatting action is also a
public method, so an external toolbar never touches the `Document`:
`ToggleBold()` / `ToggleItalic()` / `ToggleUnderline()` /
`ToggleStrikethrough()` (toggles, like Ctrl+B; a mixed selection is
uniformed on the first call), `ApplyColor(color)` (applies and
memorizes) / `ApplyColor()` (re-applies the last color, black at
first), `ApplyHighlight(color)` / `ApplyHighlight()` (toggle, yellow
at first), `ApplyFontFamily("Georgia")`, `ApplyFontSize(20)`
(clamped 6–200), `ApplyAlignment(TextAlignment.Center)`,
`ToggleBulletedList()`, `ToggleNumberedList()` and
`ClearFormatting()` (strips character formatting from the selection,
keeps text and lists). They return `false` and change nothing in
read-only or Markdown preview. `SelectionIsBold` /
`SelectionIsItalic` / `SelectionIsUnderline` /
`SelectionIsStrikethrough` (`true`/`false`/`null` = mixed) keep your
toggle buttons in sync, and `SelectedText` reads the selection.
Clicking a real hyperlink raises `LinkClicked` (`e.Url`,
`e.LinkText`) — the library never navigates by itself.

## Where to go next

- [Full RichTextBoxCustom reference](controls/RichTextBoxCustom.md)
- [Behavior contracts](contracts.md)
- [Recipes](recipes.md)

---

[← Documentation index](README.md) · [Project README](../README.md)
