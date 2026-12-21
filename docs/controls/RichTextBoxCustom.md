**[Français](../fr/controls/RichTextBoxCustom.md)** · English

# RichTextBoxCustom

A rich text field, like Word's editing area: a formatting toolbar
on top, Markdown reading, in-text search, zoom and word count.
The toolbar is hidden by default (`ShowToolbar`): the field looks
like a plain text box until you turn it on.

| Property | Type | Default | What it does |
| --- | --- | --- | --- |
| `Text` | `string` | `""` | The plain text, without formatting. Setting `Text` replaces the whole document (formatting lost). Bound TwoWay by default since v56 (like the WPF `TextBox`): typing reaches your source on every change (not only on focus loss), and `null` from a binding is coerced to `""`. |
| `Document` | `FlowDocument` | `null` (= a fresh empty document) | The full document (text + formatting). Set it to start from formatted text; `Text` replaces it afterwards. Bound TwoWay by default since v57. Setting `Text`/`Document` to the content already shown (line endings normalized) keeps the Undo/Redo history (v57); different content replaces the document and clears it. |
| `StyledText` | `string` | `""` | The styled view of the document (new in v60): short tags (`[bold]`, `[color=#FF0000]`, `[h1]`, `[list]`, `[codeblock]`, `[hr]`…) covering every toolbar style. Setting it replaces the document (one Undo unit); reading it returns the canonical form of the current document, so set → get may normalize the string and get → set is stable. Bound TwoWay by default. Unknown or malformed tags degrade to literal text, never an exception; colors are hex only (`#RRGGBB` / `#AARRGGBB`), `[size=]` is clamped to 1–512, links keep http/https/mailto only, and the input is truncated to `MaxPasteTextChars` before parsing. See [StyledText and MarkdownText](#styledtext-and-markdowntext). |
| `MarkdownText` | `string` | `""` | The standard-Markdown view of the same document (new in v60): `#` headings, `**bold**`, lists (nested, ordered), quotes, fenced code, `---` rules and GFM tables rendered as real tables. Setting it replaces the document with the Markdown described (one Undo unit); reading it returns the canonical Markdown (headings as `#`, lists renumbered, tables re-emitted with their alignments). Bound TwoWay by default. In Markdown preview mode it reflects the current source, and setting it replaces the source and re-renders the preview: one truth. Font, color, size, underline, highlight, superscript/subscript and alignment do not survive `MarkdownText` (documented losses; `StyledText` keeps them). See [StyledText and MarkdownText](#styledtext-and-markdowntext). |
| `ShowToolbar` | `bool` | `False` | Shows the formatting toolbar above the field: font, size, bold / italic / underline / strikethrough, text color, highlighter, alignment, bullets, numbering, undo / redo, clear formatting, the search button (magnifier) and the visible “Source ⇄ Preview” switch at the end. |
| `MarkdownPreview` | `bool` | `False` | Reads the text as Markdown (like Obsidian): titles, bold, italic, code, lists, quotes, links and rules. Use the visible “Source ⇄ Preview” button at the end of the toolbar to switch between the source and the preview: in preview, the formatting buttons are disabled (greyed out), only the switch stays clickable. The source text is never changed. In preview, **click a block to edit its Markdown source in place** (like Obsidian's live preview, simplified): the block is replaced by an editable field with its source — **Esc cancels, Ctrl+Enter (or clicking elsewhere) confirms** and the preview re-renders. Enter or F2 on a focused block does the same; clicking below the last block starts a new one. One block at a time, and never when `IsReadOnly` is true. The word/character counts update live while you type in the block (Esc restores the previous counts). The mouse wheel scrolls the preview even while a block is being edited, and at the top/bottom ends the wheel is handed over to the surrounding page instead of getting stuck. Editing is per block (a whole list at once), not character-by-character WYSIWYG. |
| `MarkdownBlockEditingEnabled` | `bool` | `True` | Allows editing a Markdown block in place inside the preview (new in v57). `False` = the preview stays read-only (selection and copy still work) while source mode stays editable — unlike `IsReadOnly`, which locks everything. Switching to `False` during a block edit confirms the edit. |
| `Zoom` | `double` | `1` | Zooms the whole field (editor + preview), from 0.5 to 3.0. Outside the range = brought back inside; NaN = 1.0. |
| `SearchText` | `string` | `""` | The text to search for. `FindNext()` / `FindPrevious()` select the next / previous match (wrap-around), case-insensitive, `false` when empty or not found. The match is highlighted exactly on the searched word. The toolbar also has its own search button (magnifier, at the end): it opens a small search box with Next / Previous. |
| `WordCount` | `int` | read-only | The number of words (blocks separated by spaces, like Word). Non-breaking spaces (U+00A0, U+202F — French punctuation) count as separators since v57. |
| `CharacterCount` | `int` | read-only | The number of characters (spaces and line breaks included). |
| `SelectedText` | `string` | read-only | The currently selected text (new in v0.1.60), `""` when nothing is selected. Read it from your own toolbar or status bar. |
| `IsReadOnly` | `bool` | `False` | Blocks editing (the text stays selectable and copyable). |
| `SpellCheckEnabled` | `bool` | `False` | The spell checker (red wavy underline, like Word). Its dictionary follows `UiLanguage` (or the inherited `Language`): French, English, German or Spanish. |
| `UiLanguage` | `string` | `""` (= inherited `Language`) | Language of the control's own texts — toolbar tooltips, the status-bar counts and the spell checker: `fr-FR`, `en-US`, `de-DE`, `es-ES`… The texts are embedded in the control (French, English, German, Spanish; any other language falls back to English for the texts, but the spell checker follows the `UiLanguage` you set (v57: `UiLanguage="it-IT"` gives an Italian spell checker with English texts); with no `UiLanguage`, the spell checker keeps the inherited `Language`). Empty (default) follows the `Language` inherited from the window, so setting `Language="fr-FR"` on your window localizes the field with no extra code. Toolbar tooltips, UIA names and the status text switch synchronously when the language changes; the spell-checker dictionary reload is coalesced to the next render pass (it is the expensive part, and the underlines recompute deferred anyway). |
| `CornerRadius` | `CornerRadius` | `10` | The field's rounded corners. |
| `FocusedBorderBrush` | `Brush` | `null` (= `BorderBrush`) | The border color when the field has focus. |
| `Watermark` / `WatermarkColor` | `string` / `Brush` | `""` / gray `#FF808080` | The help text (hidden in Markdown preview). |
| `Neon` / `NeonColor` / `NeonRadius` | `bool` / `Color` / `double` | `False` / `Cyan` / `20` | The glow (see [The Neon](../concepts.md#the-neon)). |
| `ToolbarBackground` | `Brush` | `null` (= transparent) | The toolbar's background. |
| `ToolbarButtonBackground` | `Brush` | `null` (= transparent) | The background of every toolbar button. |
| `ToolbarButtonHoverBackground` | `Brush` | `null` (= `#14000000`) | The background of a toolbar button on hover. |
| `ToolbarButtonPressedBackground` | `Brush` | `null` (= `#29000000`) | The background of a toolbar button while pressed. |
| `ToolbarButtonActiveBackground` | `Brush` | `null` (= `#FFC7E8F3`) | The background of a toolbar button when its state is active (bold on bold text). |
| `ToolbarButtonForeground` | `Brush` | `null` (= `Foreground`) | The color of the toolbar buttons' icons and labels. |
| `ToolbarButtonCornerRadius` | `CornerRadius` | `4` | The rounded corners of every toolbar button. |
| `WheelScrollEnabled` | `bool` | `True` | The library's tunnel wheel arbitration for the editor and the Markdown preview (same contract as `ScrollViewerCustom`): `False` leaves the wheel to the native base behavior. See contract 17. |
| `ShowStatusBar` | `bool` | `True` | Shows the status bar at the bottom of the field, with the word and character counts, like in Word. The bar is visible at the same time as the toolbar, in source mode and in Markdown preview, and the counts update live on every change (typing, paste, undo/redo, `Text`/`Document` set in code or by binding, and while editing a Markdown block). The counts stay readable from `WordCount` and `CharacterCount` when the bar is hidden. |
| `ToolbarDropDownBackground` | `Brush` | `null` (= the system's list background) | The background of the font and size drop-down lists in the toolbar. One setting for both lists. |
| `ToolbarDropDownForeground` | `Brush` | `null` (= the system's list color) | The text color of the font and size drop-down lists in the toolbar. One setting for both lists. |
| `ToolbarDropDownBorderBrush` | `Brush` | `null` (= the system's border) | The border color of the font and size drop-down lists in the toolbar. One setting for both lists. It also sets the border of the closed list field. |
| `BadgeText` / `BadgePosition` / `BadgeBackground` / `BadgeForeground` / `BadgeBorderBrush` / `BadgeBorderThickness` | `string` / `BadgePosition` / `Brush` / `Brush` / `Brush` / `Thickness` | `null` / `TopRight` / `null` (= red `#FFE53935`) / `null` (= white) / `null` (= white) / `2` | The badge (see [The Badge](../concepts.md#the-badge)). |

**One setting for all toolbar buttons, on purpose**: the
background, hover, pressed, active, foreground and corners are
shared by every button — there is no per-button property (60
properties would have been unmanageable). The icons are drawn
in code (geometric shapes): they follow `ToolbarButtonForeground`
and can't be changed one by one.

**The toolbar is responsive**: when the field is too narrow,
the buttons that don't fit fall into a ≡ (hamburger) menu
that opens a dropdown, like a Bootstrap navbar.

**Large documents**: a big document (> 50,000 characters or
> 200 blocks) is formatted once at its final width on first
display — the vertical scrollbar is pre-shown for the first
measure, then restored to `Auto`, so WPF does not format
twice when the bar appears. When the box is already laid
out and a bounded height estimate shows the document fits
the viewport without scrolling, the pre-show is skipped
(it would cost the extra formatting it exists to save);
at first display the viewport is not known before the
first measure, so a fitting document in a giant viewport
can still pay that one extra formatting (~0.75 s at the
50,000-character threshold, scaling with size).

**Markdown is a subset** (titles `#` … `######`, bold
`**x**`, italic `*x*`, strikethrough `~~x~~`, inline code
`` `x` `` and fenced blocks `` ``` ``, lists `-` / `1.`
(nested), quotes `>`, links `[text](url)`, rules `---`,
GFM tables, and backslash escapes). A marker without its
closing marker stays plain text (nothing crashes, nothing
is eaten).
Links open in the default browser — only `http`, `https` and `mailto` become clickable since v57: a `javascript:` or `file:` link, and relative links, stay plain text, and the same allowlist is checked again before opening, so a document loaded from elsewhere can't smuggle a dangerous link. Two documented limits of the link syntax: a URL longer than **8 192 characters** stays literal text, and the URL ends at the first `)` — a URL containing balanced parentheses (`[x](http://a/(b))`) is cut there (rare in practice; percent-encode the parentheses, `%28` / `%29`, to link such an address). A `mailto:` link carrying an `attach=` parameter (some mail clients would attach a local file) is rejected and stays plain text; `subject=` / `body=` keep working. It's the useful
subset for quick reading and round-tripping, not a full
CommonMark parser.

**Markdown safety caps (v59)**: the public `MarkdownParser` / `MarkdownRenderer` API is hardened against hostile input. `MarkdownOptions` bounds the work: `MaxInputLength` (1 000 000 characters analyzed), `MaxBlocks` (10 000 blocks) and `MaxInlines` (100 000 inline elements + list items in total — a single block stuffed with 300 000 emphasis spans can't freeze the layout). Past a cap, the rest renders as plain text and `MarkdownDocument.Truncated` is `true` (the preview's status bar shows a “preview truncated” note). Pathological bracket nesting stays linear-time. Heading sizes are clamped to what WPF accepts, so a hostile `Heading1FontSize` can't crash `Render`.

**Paste safety caps (v59)**: XAML paste stays blocked by default (`AllowXamlPaste=false`, paste and drop). RTF pastes are inspected before insertion: an `INCLUDEPICTURE` field (which would download a remote image on paste) refuses the RTF format and falls back to plain text; embedded OLE `\object` content is refused the same way; `\wmetafile` images (e.g. copied from Word) are accepted under a **16 000 000-pixel** cap, with image headers read before any decoding (decompression bombs are refused closed). With `AllowXamlPaste=true`, a XamlPackage's decompressed content is counted while streaming and capped at **96 MB** total (zip bombs refused). Refused formats never resurrect through the native paste fallback: what the policy rejects stays out, and the sanitized content is what gets inserted. Whole-paste refusals are observable: the `PasteRefused` event fires exactly once per refused attempt (see [Events](../validation-and-dialogs.md#events)).

**Search is exact**: `FindNext()` /
`FindPrevious()` search the plain `Text`, then convert the
character index to a document position Run by Run — the
selection lands exactly on the searched word, even with mixed
formatting (fixed in v53, P9).

**`TextChanged` / `SelectionChanged` are re-raised** (plain
`EventHandler`): the inner `RichTextBox` events, relayed
by the control. Since v56, `TextChanged` is also raised when
`Text` (or `Document`) is set from outside — code or binding —
so an external project can observe loads the same way it
observes typing. To load a text **without** the event, set it
inside a [`SilentUpdate` scope](../concepts.md#silent-loading-silentupdate):
the value and the binding circulate, the event is held back.

## StyledText and MarkdownText

**StyledText and MarkdownText (new in v60)**: the document
is the hub — `Text`, `StyledText` and `MarkdownText` are
three string views of the same document. Setting any view
replaces the document (one Undo unit, like setting `Text`);
reading any view returns its canonical form, and
set → get → set is stable. Both new properties are bound
TwoWay by default: a binding receives the canonical form on
every mutation (typing, toolbar, `Text`/`Document` set).
The word/character counters always stay on `Text`.
`null` is coerced to `""`.

`StyledText` keeps every toolbar style with short tags.
Inline: `[bold]`, `[italic]`, `[underline]`,
`[strikethrough]`, `[font=Arial]`, `[size=14]`,
`[color=#FF0000]`, `[highlight=#FFFF00]`, `[sup]`, `[sub]`,
`[code]`, `[link=https://example.com]text[/link]`. Blocks:
`[h1]`…`[h6]`, `[quote]` (several paragraphs),
`[list][item]…[/item][/list]`, `[list=ordered]`,
`[codeblock]…[/codeblock]` (literal text; escape a typed
`[/codeblock]` as `\[/codeblock]`), `[align=center]`
(`left`/`center`/`right`/`justify`), `[hr]`. A blank line
separates paragraphs; a single newline is a line break.
Nested tags are re-emitted in a fixed canonical order
(link, font, size, color, highlight, bold, italic,
underline, strikethrough, sup/sub, code), so two visually
identical documents give the same string.

Escaping is the contract that protects user text: when
serializing, `\` is doubled and `[` becomes `\[` — nothing
else. Typed text `C:\dossier` reads back as
`C:\\dossier` in `StyledText`, and a typed `[font=Arial]`
reads back as `\[font=Arial]` and stays literal text when
set again. `*`, `#` and backticks mean nothing in
`StyledText` and are never escaped. An unknown or malformed
tag is literal text, an unclosed tag styles to the end of
its block, crossed tags (`[bold][italic]x[/bold]y[/italic]`)
close the inner tag with the outer one and leave the rest
literal — never an exception, whatever the input. Colors
are hex only (`#RRGGBB` or `#AARRGGBB`; `[color=red]` stays
literal text), `[size=]` is clamped to 1–512
(`[size=0]` reads back `[size=1]`, `[size=9999]` reads back
`[size=512]`), links keep http/https/mailto only, and the
input is truncated to `MaxPasteTextChars` before parsing.

`MarkdownText` is pure standard Markdown — no house tags —
so Markdown pasted from the real world works as-is, and
the canonical form re-emits headings as `#`, renumbers
ordered lists and re-emits tables with their alignments.
**Documented losses**: font, size, color, highlight,
underline, superscript/subscript and paragraph alignment
exist in the document and in `StyledText`, but they do not
survive a round trip through `MarkdownText`; the text
itself always survives. That is exactly why the two
entities are separate. A line break inside a paragraph
becomes a space in `MarkdownText`. Hostile Markdown
degrades the same honest way: `javascript:` links lose the
link and keep the text, inline HTML is read as literal
text, images become their alternative text.

**GFM tables** render as real tables (header, left/center/
right column alignments, bold/links/code in cells, `\|`
for a literal pipe in a cell) and round-trip with their
alignments. A malformed table (missing separator row,
inconsistent rows) stays literal text. `StyledText` has no
table tag: reading a document with a table as `StyledText`
degrades it to plain text (cells joined by spaces, rows by
line breaks, cell styles lost) — a documented loss, with
the `Text` counters unchanged.

The intended use: save a formatted note as a string.
`note.StyledText` goes into JSON or a database column as-is
(`"note": "[bold]Vu[/bold] le [color=#FF0000]10 décembre[/color]"`);
setting it back restores the note with its styles, typed
characters intact. Read `Text` instead when you only want
the plain text, e.g. for full-text search. The showcase's
`RichTextBoxCustom` page shows every tag and block live,
with the recovered string under each example.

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

[DividerCustom](DividerCustom.md) · [All controls](README.md) · [Documentation](../README.md) · [Project README](../../README.md)
