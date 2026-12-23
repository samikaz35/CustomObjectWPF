**[Français](fr/getting-started.md)** · English

# Getting started

Install CustomObjectWPF from source, add your first control, and run the showcase.

## Using it (2 steps)

**1.** Reference the `CustomObjectWPF` project in your project: right-click your project → **Add** → **Project Reference** → check `CustomObjectWPF`. Or add this in your `.csproj`:

```xml
<ItemGroup>
  <ProjectReference Include="..\CustomObjectWPF\CustomObjectWPF.csproj" />
</ItemGroup>
```

**2.** Use a control directly in your XAML:

```xml
<PasswordRevealCustom Width="320" Height="42"
                      CornerRadius="10" Watermark="Password" />
```

That's it — just the reference. **The XAML wiring is automatic**, whether you reference the project or install the NuGet package:

- **No extra `xmlns` declaration and no prefix required.** The library maps its `CustomObjectWPF.Model` namespace into the default WPF presentation namespace with `XmlnsDefinition`, the one every XAML file already declares, so `<ButtonCustom />` resolves as-is.
- **No `ResourceDictionary` to merge in `App.xaml`.** WPF loads the default control templates from the library assembly itself (`ThemeInfo` pointing at `Themes/Generic.xaml`, which merges one template dictionary per control).
- The only `App.xaml` entries you may still add are the ten theme brushes, and only so the Visual Studio designer can resolve keys such as `{DynamicResource ThemeBackground}` before `ThemeManager.ApplyTheme` runs — see [Themes](themes.md). The controls render without them.

Prefer an explicit prefix? The optional `co:` prefix is built in (`XmlnsPrefix` on `urn:customobjectwpf`):

```xml
<Window xmlns:co="urn:customobjectwpf">
    <co:PasswordRevealCustom Watermark="Password" Width="320" Height="42" />
</Window>
```

NuGet packaging is prepared for `1.0.0-beta.1`, but this documentation does not claim that package is published; the automatic wiring above applies the same way to the package once it is.

### New Window, missing `xmlns`, and the toolbox

Creating a new Window does **not** add any library `xmlns` — Visual Studio's template only writes the standard WPF declarations (presentation, `x`, and usually `d`/`mc`/`local`). That is normal, and it is enough: the presentation declaration already in the file is the one the library maps its controls into, so `<ButtonCustom />` resolves with no prefix and no extra declaration. The one condition is the reference itself: the project must reference the library (project reference, built once, or the NuGet package installed). Without that reference, neither the unprefixed form nor `co:` resolves — add the reference first, rebuild, then reopen the XAML designer. If you want the `co:` prefix, write `xmlns:co="urn:customobjectwpf"` yourself on the root element; nothing adds it for you when the file is created.

The **toolbox** follows the same split:

- **NuGet package (the supported toolbox path, proven 2026-12-21 in the author's consumer app MesFilms):** the package ships `tools/VisualStudioToolsManifest.xml`, which is how Visual Studio knows to show the 31 controls in a **CustomObjectWPF** toolbox tab once the package is installed and a XAML designer is open. The design-time metadata behind that tab (drop size, example content, category) ships as `CustomObjectWPF.DesignTools.dll` in `lib/<tfm>/Design/`; it is never a compile reference and never copied to your output. Testing the local beta package from this repository: packing the library (right-click the `CustomObjectWPF` project → **Pack**, or `dotnet pack`) drops the `.nupkg` straight into the local source `nuget-local/`; in **Manage NuGet Packages**, check **Include prerelease** or the `1.0.0-beta.1` package stays hidden, and when re-testing a rebuilt package with the same version, delete `%userprofile%\.nuget\packages\customobjectwpf` first or Visual Studio keeps serving the cached copy.
- **Project reference (how this repository's showcase stays, on purpose):** Visual Studio is supposed to scan the referenced project and populate the toolbox after a successful build, provided **Tools → Options → XAML Designer → General → Automatically populate toolbox items** is checked — but that auto-population is a Visual Studio convenience, not a library contract, and it did not populate in the author's showcase on 2026-12-21 despite a green build. Do not switch the showcase (or your development loop) to the package just for the toolbox: every library change would then need a repack, a cache purge and a reinstall before you could see it. Develop against the project reference, type the controls or copy them from the showcase, and validate the toolbox through a package consumer (MesFilms here), once per version. Note that **Choose Toolbox Items → Browse** cannot enumerate a modern .NET DLL (`net6.0-windows` and later): Visual Studio refuses with “targets a platform whose toolbox items cannot be enumerated dynamically” — that message is normal and is exactly why the package manifest exists; do not point it at the `net472` DLL either, the items would be incompatible in a modern project. The same design-time metadata applies when `CustomObjectWPF.DesignTools.dll` sits next to the referenced library DLL — building the `CustomObjectWPF.Design` project copies it into the library's output folders for exactly that. In this repository's solution, the showcase declares a build dependency on the Design project, so building the showcase builds Design first; outside it, rebuild the whole solution (or the Design project) at least once. If Visual Studio has the design-time DLL loaded in the designer, the copy renames the old file aside instead of overwriting it (a loaded file cannot be overwritten, MSB3027), so a rebuild with the designer open no longer fails; the new metadata applies from the next Visual Studio start.
- **Nothing shows up?** Check, in order: the reference/package is really in the project, the whole solution builds with no error (a failed build means no toolbox scan), the Automatically populate toolbox items option above is checked, a XAML file is open in the designer (not just the code editor), and the toolbox search box is empty — search `ButtonCustom`. Still nothing: right-click the toolbox → **Reset Toolbox**, close and reopen the designer; if a stale cache is suspected after a Visual Studio crash, close Visual Studio and delete the solution's `.vs` folder before rebuilding. Dropping a toolbox control in works even though the new Window had no library `xmlns` (confirmed by the author 2026-12-22: “when we place toolbox blocks it works anyway”) — Visual Studio writes the element at drop time, and any `xmlns` it adds appears then, not when the empty Window was created. Typing `<ButtonCustom />` by hand works just as well.

## A complete example (login window)

Note the window declares only the standard WPF namespaces — no library `xmlns`, no merged dictionary:

```xml
<Window x:Class="MonApp.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="Login" Width="400" Height="300">
    <StackPanel Margin="24" VerticalAlignment="Center">
        <TextBoxCustom Watermark="Username"
                       Height="42" FontSize="16" Margin="0,0,0,12" />
        <PasswordRevealCustom Watermark="Password"
                              Height="42" FontSize="16" Margin="0,0,0,16" />
        <ButtonCustom Content="Sign in" Height="42" FontSize="16"
                      CornerRadius="10" />
    </StackPanel>
</Window>
```

---

## The showcase (demo)

The `Vitrine/` project shows **all the controls** with navigation: **one page per control, one example per property**, with concrete use cases (quantity, rating out of 10, price, email, phone...). The sidebar groups are collapsible sections (`ExpanderCustom`, expanded by default — new in v54): click a group header to fold it; while you search, groups with results unfold automatically and your folds come back when the search is cleared.

To launch it:

- Open `CustomObject.slnx` in Visual Studio 2022 (the solution: showcase + library), then **F5** (or `dotnet run`).
- The search bar at the top of the sidebar filters the control list (type “pass”: only the passwords remain).
- Click a control in the list (or a home card): its page shows.
- The theme picker is a `ComboBoxCustom` in the sidebar with the nine built-in themes; the whole app theme goes through `ThemeManager` (the theme brushes in `Application.Resources`).
- The showcase is French-only since v59 (its English mode and `LanguageManager` were removed; the library is the public part, the showcase is the author's test bench). The controls with their own texts localize themselves: `RichTextBoxCustom` (toolbar tooltips, status-bar counts, spell checker), `FilePickerCustom` (button, dialog texts) and, since v57, `ColorPickerCustom` (“No color” button, Copy/Copied, slider letters) follow `UiLanguage` (or the inherited `Language`), with French, English, German and Spanish texts embedded in the controls, and any other language falls back to English for the texts. Data values, city names and handler names stay in French in both languages (as decided for v50); event history (a toast that was just closed, a search result…) keeps the language of the moment and switches on the next event.
- **At the bottom of each page, a “Code to copy-paste” block**: the control's full XAML, with all its properties (example values = the defaults). You select, copy, paste into your XAML — no `xmlns` to add, the wiring is automatic (see above).
- The example cards are **dark** (the showcase decor): the controls there show their real defaults (white background, black text). Each example only changes the property it shows — the rest is the default.

The showcase is dressed in dark (that's its decor), but **the library's default look hasn't changed**: classic white background, black text, readable on a white theme.

---

## Prerequisites

- Windows with WPF support.
- Any WPF target: .NET Framework 4.7.2/4.8/4.8.1 (`net472` asset), .NET Core 3.0/3.1 or .NET 5 (`netcoreapp3.1` asset), .NET 6/7, 8/9, or 10 (`net6.0-windows` / `net8.0-windows` / `net10.0-windows` assets). NuGet selects the nearest compatible asset; a project reference multi-targets the same five.
- Old-target degradations, honestly: screen-reader notifications (`RaiseNotificationEvent`) do not exist before .NET 6, so Toast falls back to a live-region change on Framework/Core 3.1; "item 3 of 10" position announcements are absent on Framework; everything else, themes, animations, validation, rich text, behaves the same.
- .NET Framework consumers: the JSON dependencies (`System.Text.Json` and friends) arrive as NuGet dependencies. SDK-style applications get binding redirects generated automatically; plug-in hosts or old-style `packages.config` projects must add the redirects in the host `app.config`. If the JSON assemblies are missing, legacy `Data` reading still works and only JSON writing fails visibly.
- Visual Studio 2022 or the `dotnet` CLI.
- Exact `TargetFramework` to write in **your application** project (the library asset NuGet picks is named after it, except Core): .NET Framework app → `<TargetFramework>net472</TargetFramework>`; .NET Core 3.1 app → `<TargetFramework>netcoreapp3.1</TargetFramework>` with `<UseWPF>true</UseWPF>` (no `-windows` suffix — that suffix is only the library asset name `netcoreapp3.1-windows` inside the package); modern app → `<TargetFramework>net6.0-windows</TargetFramework>`, `net8.0-windows`, or `net10.0-windows` with `<UseWPF>true</UseWPF>`. Steps: create the WPF app, set that one line in its `.csproj`, add the reference/package, rebuild. The showcase shows its own detected runtime in the sidebar badge (“Runtime détecté”) and on the home card, so you can see which framework a running copy actually uses.

- Ready-made per-target smoke apps (v0.2.7): `MiniApps/Net472`, `MiniApps/NetCore31`, `MiniApps/Net6`, `MiniApps/Net8`, and `MiniApps/Net10` are five separate tiny applications (one shared source) that each run on their own target and show a badge with the declared target, the real runtime, and the consumed library asset. Open one as the startup project (or `dotnet run` it) to prove that target on your Windows — never retarget the net10 showcase to test Framework/Core 3.1/net6, its code is net10-only and will not compile there. See `MiniApps/README.md`.

> **NuGet status:** packaging metadata is prepared for `1.0.0-beta.1`, but the package is not presented here as published. Use a project reference from this repository until a release announcement says otherwise.

---

[← Documentation index](README.md) · [Project README](../README.md)
