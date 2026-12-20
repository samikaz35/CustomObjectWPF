**[Français](fr/faq.md)** · English

# FAQ and troubleshooting

Short answers to the questions new users usually hit first.

## Do I need a NuGet package?

No. Reference `CustomObjectWPF/CustomObjectWPF.csproj` from your WPF project. NuGet packaging is prepared for `1.0.0-beta.1`, but this documentation does not claim that package is published.

## Do I need an `xmlns` declaration?

No. `XmlnsDefinition` lets you write `<ButtonCustom />` directly in a WPF project that references the library. The explicit prefix also works:

```xml
xmlns:custom="clr-namespace:CustomObjectWPF.Model;assembly=CustomObjectWPF"
```

## Why is nothing animated?

Animations are opt-in. Add a moment property such as `custom:Animations.HoverAnimation="Lift"`, or mark a control and enable `AnimationManager.EnableDefaults`. A control with no animation property never moves. See [Animations](animations.md).

## Why does my theme not follow a switch?

Use `{DynamicResource ThemeBackground}` and the other nine theme keys. `{StaticResource}` resolves once at load. Declare the ten keys in `App.xaml` for the designer, then call `ThemeManager.ApplyTheme("Dark")`. See [Themes](themes.md).

## Why does validation reserve space?

`ValidationState = null` reserves no space. Any non-null state allocates the message area without shrinking the field, including when the field has a fixed `Height`. See [Validation](validation-and-dialogs.md#validation-state).

## A handler wired in XAML runs before my fields exist. Is that a bug?

That is normal WPF load order: `InitializeComponent` can raise handlers before later fields are assigned. Guard those handlers against `null`. See [Core concepts](concepts.md#silent-loading-silentupdate).

## Where are all the properties?

Each [control page](controls/README.md) is the reference. The showcase also shows one example per property and a copy-paste XAML block.

---

[← Documentation index](../README.md) · [Project README](../README.md)
