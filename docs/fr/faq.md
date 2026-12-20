**[English](../faq.md)** · Français

# FAQ et dépannage

Des réponses courtes aux questions que les nouveaux utilisateurs rencontrent habituellement en premier.

## Faut-il un paquet NuGet ?

Non. Référencer `CustomObjectWPF/CustomObjectWPF.csproj` depuis votre projet WPF. L'empaquetage NuGet est préparé pour `1.0.0-beta.1`, mais cette documentation ne prétend pas que ce paquet est publié.

## Faut-il une déclaration `xmlns` ?

Non. `XmlnsDefinition` permet d'écrire `<ButtonCustom />` directement dans un projet WPF qui référence la librairie. Le préfixe explicite fonctionne aussi :

```xml
xmlns:custom="clr-namespace:CustomObjectWPF.Model;assembly=CustomObjectWPF"
```

## Pourquoi rien n'est-il animé ?

Les animations sont opt-in. Ajouter une propriété de moment comme `custom:Animations.HoverAnimation="Lift"`, ou marquer un contrôle et activer `AnimationManager.EnableDefaults`. Un contrôle sans propriété d'animation ne bouge jamais. Voir [Animations](animations.md).

## Pourquoi mon thème ne suit-il pas un changement ?

Utiliser `{DynamicResource ThemeBackground}` et les neuf autres clés de thème. `{StaticResource}` se résout une fois au chargement. Déclarer les dix clés dans `App.xaml` pour le designer, puis appeler `ThemeManager.ApplyTheme("Dark")`. Voir [Thèmes](themes.md).

## Pourquoi la validation réserve-t-elle de l'espace ?

`ValidationState = null` ne réserve aucun espace. Tout état non null alloue la zone de message sans écraser le champ, y compris quand le champ a un `Height` fixe. Voir [Validation](validation-and-dialogs.md#validation-state).

## Un gestionnaire branché en XAML s'exécute avant que mes champs existent. Est-ce un bug ?

C'est l'ordre de chargement normal de WPF : `InitializeComponent` peut lever des gestionnaires avant que les champs ultérieurs soient assignés. Protéger ces gestionnaires contre `null`. Voir [Concepts de base](concepts.md#silent-loading-silentupdate).

## Où sont toutes les propriétés ?

Chaque [page de contrôle](controls/README.md) est la référence. La vitrine montre aussi un exemple par propriété et un bloc XAML à copier-coller.

---

[← Index de la documentation](../../README.fr.md) · [README du projet](../../README.fr.md)
