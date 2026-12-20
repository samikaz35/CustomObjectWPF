**[English](../recipes.md)** · Français

# Recettes

Des combinaisons pratiques copiées de besoins réels d'applications.

# Cas d'utilisation (recettes)

**Un formulaire de connexion** — `TextBoxCustom` (nom) + `PasswordRevealCustom` (mot de passe) + `ButtonCustom` (soumettre). Voir [l'exemple complet](getting-started.md#using-it-2-steps).

**Un code PIN à 4 chiffres** — `PasswordBoxCustom` avec `PasswordChar="*"` et `MaxLength="4"`.

**Une quantité dans un panier** — `NumericUpDownCustom` avec `Minimum="1"`, `Maximum="99"`, `Value="1"`.

**Un prix** — `NumericUpDownCustom` avec `Format="C2"`, `Increment="0.5"`.

**Une note sur 10** — `NumericUpDownCustom` avec `Maximum="10"`, ou `SliderCustom` avec `Maximum="10"`.

**Un pourcentage** — `NumericUpDownCustom` avec `Minimum="0"`, `Maximum="100"`, `Increment="5"`, `Format="0' %'"`.

**Un âge** — `NumericUpDownCustom` avec `Minimum="0"`, `Maximum="120"`.

**Une recherche qui filtre une liste** — `SearchBoxCustom` + `TextChanged` (filtre en direct) + `Search` (Entrée) ou `SearchIconClicked` (clic sur la loupe). Voir [SearchBoxCustom](controls/SearchBoxCustom.md).

**Une catégorie (objets)** — `ComboBoxCustom` avec `DisplayMemberPath="Nom"` et `SelectedItem` lié à votre objet. Voir [ComboBoxCustom](controls/ComboBoxCustom.md).

**Des cartes dans une liste** — `ListBoxCustom` avec des rangées `CardCustom` : `SelectedItem` vous donne directement l'objet choisi. Voir [ListBoxCustom](controls/ListBoxCustom.md).

**Un panneau d'options** — `CardCustom` avec un titre et des contrôles à l'intérieur (bouton, interrupteur, case à cocher...).

**<a id="isloading-en-action"></a>Un bouton en chargement (sauvegarde, téléchargement)** — `ButtonCustom` avec `IsLoading="True"` pendant l'opération, puis `False` quand c'est terminé. Le clic est ignoré pendant le chargement, donc aucun double-clic ne redémarre l'action :

```csharp
saveButton.IsLoading = true;
await SaveAsync(); // your API call / your save
saveButton.IsLoading = false;
```

**Un téléchargement avec barre de progression** — `ProgressBarCustom` avec `Maximum` = la taille totale, `Value` = les octets reçus :

```csharp
bar.Maximum = totalSize;
bar.Value = receivedBytes; // the bar fills on its own
```

**Un mot de passe conforme à une norme** — `PasswordRevealCustom` avec `ShowPasswordStrength="True"`, puis vous lisez `Strength` en code pour vérifier que le mot de passe est assez fort avant de l'accepter :

```csharp
if (motDePasse.Strength >= PasswordStrength.Good)
{
    // password accepted (at least 3 criteria out of 4: 8+ characters,
    // uppercase + lowercase, digit, special character)
}
```

**Un choix unique (taille, couleur, forfait)** — `RadioButtonCustom` avec le même `GroupName` pour tout le groupe.

**Une date de naissance / une date de rendez-vous** — `DatePickerCustom` avec `SelectedDate` lié à votre propriété, `DateFormat="dd/MM/yyyy"`.

**Des réglages en onglets** — `TabControlCustom` avec un `TabItem` par section (`Header="General"`, `Header="Account"`, `Header="Advanced"`).

**Une section avancée repliable** — `ExpanderCustom` avec `Header="Advanced options"` et `IsExpanded="False"` par défaut.

**Choisir un fichier et l'afficher** — `FilePickerCustom` + `Filter` (ne montrer que le bon type) + `FilePicked` (réagir au choix). Voir [FilePickerCustom](controls/FilePickerCustom.md).

---

**Une heure de rendez-vous** — `TimePickerCustom` avec `SelectedTime` lié à votre propriété, `MinuteStep="15"` (par quarts d'heure) et `TimeChanged` pour réagir au choix.
**Les catégories d'un document** — `TagBoxCustom` : vous tapez la catégorie, Entrée, c'est une pastille ; le X la retire. À la sauvegarde, vous lisez `Tags`. Voir [TagBoxCustom](controls/TagBoxCustom.md).

**Les étiquettes d'un billet** — `TagBoxCustom` + `TagAdded` / `TagRemoved` (savoir quand sauvegarder) + `MaxTags="5"` (pas plus de 5 étiquettes).

**Les ingrédients d'une recette** — `TagBoxCustom` : vous tapez les ingrédients un par un, ou vous collez « flour, sugar, butter » + Entrée (la virgule sépare, 3 ingrédients d'un coup).

---

[← Index de la documentation](../../README.fr.md) · [README du projet](../../README.fr.md)
