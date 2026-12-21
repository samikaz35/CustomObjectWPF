**[Français](fr/contributing.md)** · English

# Contributing and repository guide

How this repository is organized and how to verify a change.

## Repository layout

| Path | Purpose |
| --- | --- |
| `CustomObjectWPF/` | The WPF control library. |
| `CustomObject/` | The French showcase / demo application. |
| `CustomObjectWPF.Design/` | Visual Studio design-time support. |
| `StressTest/` | Windows stress and regression harness. |
| `TestApp/` | Additional manual test application. |
| `docs/` | User documentation. |

## Build

Open `CustomObject.slnx` in Visual Studio 2022, or build the library with the .NET SDK on Windows:

```powershell
dotnet build CustomObjectWPF/CustomObjectWPF.csproj
```

The library multi-targets `net472`, `netcoreapp3.1`, `net6.0-windows`, `net8.0-windows`, and `net10.0-windows` (five assets, every WPF version).

## Before proposing a change

1. Keep the public API explicit: prefer a property or mechanism over imposing behavior.
2. Update the showcase when a property or behavior changes.
3. Update the matching page under `docs/`.
4. Run the relevant StressTest scenarios on Windows for visual or interaction changes.
5. Keep version labels and logs current.

## Documentation rules

- The root `README.md` stays short: purpose, quick start, headline features, and links.
- Detailed reference material belongs under `docs/`.
- One control, one page under `docs/controls/`.
- Examples must name real properties and compile against the current API.

---

[← Documentation index](README.md) · [Project README](../README.md)
