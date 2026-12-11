// CustomObjectWPF.Design — initializer de dépôt (2026-12-04).
//
// Au glisser-déposer depuis la boîte à outils, Visual Studio
// appelle InitializeDefaults : on pose Width ET Height
// explicitement (sans eux, en alignement Stretch, les poignées
// du designer éditent les Margin au lieu de la taille — le
// comportement que Samuel veut éviter), puis un contenu
// d'exemple visible, comme les contrôles WPF natifs.
//
// Défensif partout : chaque pose est isolée dans son try/catch,
// aucune exception ne sort d'un initializer (une exception ici
// casserait le dépôt dans le designer).

using System.Collections.ObjectModel;
using System.Windows.Media;
using Microsoft.VisualStudio.DesignTools.Extensibility.Metadata;
using Microsoft.VisualStudio.DesignTools.Extensibility.Model;

namespace CustomObjectWPF.Design;

/// <summary>
/// Pose la taille explicite et le contenu d'exemple de chaque
/// contrôle CustomObjectWPF au moment du dépôt dans le designer.
/// </summary>
public sealed class CustomObjectInitializer : DefaultInitializer
{
    /// <summary>Pose les valeurs par défaut de dépôt du contrôle.</summary>
    /// <param name="item">Élément du modèle design-time déposé.</param>
    public override void InitializeDefaults(ModelItem item)
    {
        try
        {
            string type = NomSimple(item);
            foreach ((string t, double largeur, double hauteur) in MetadataStore.TaillesDepot)
            {
                if (t == type)
                {
                    Poser(item, "Width", largeur);
                    Poser(item, "Height", hauteur);
                    break;
                }
            }
            PoserContenu(item, type);
        }
        catch
        {
            // Jamais d'exception hors d'un initializer.
        }
    }

    private static string NomSimple(ModelItem item)
    {
        string nom = item.ItemType?.FullName ?? string.Empty;
        int point = nom.LastIndexOf('.');
        return point >= 0 ? nom[(point + 1)..] : nom;
    }

    private static void Poser(ModelItem item, string propriete, object valeur)
    {
        try
        {
            item.Properties[propriete]?.SetValue(valeur);
        }
        catch
        {
            // Propriété absente ou refusée : on continue.
        }
    }

    private static void PoserContenu(ModelItem item, string type)
    {
        switch (type)
        {
            case "ButtonCustom":
                Poser(item, "Content", "Button");
                break;
            case "CheckBoxCustom":
                Poser(item, "Content", "CheckBox");
                break;
            case "RadioButtonCustom":
                Poser(item, "Content", "RadioButton");
                break;
            case "ToggleSwitchCustom":
                Poser(item, "Content", "Libellé");
                break;
            case "CardCustom":
                Poser(item, "Title", "Titre");
                Poser(item, "Content", "Contenu de la carte");
                break;
            case "ExpanderCustom":
                Poser(item, "Header", "En-tête");
                Poser(item, "Content", "Contenu déplié");
                Poser(item, "IsExpanded", true);
                break;
            case "ListBoxCustom":
                AjouterItems(item, "System.Windows.Controls.ListBoxItem", "Content",
                    "Élément 1", "Élément 2", "Élément 3");
                break;
            case "ComboBoxCustom":
                Poser(item, "ItemsSource",
                    new List<string> { "Élément 1", "Élément 2", "Élément 3" });
                Poser(item, "SelectedIndex", 0);
                break;
            case "SegmentedControlCustom":
                AjouterItems(item, "CustomObjectWPF.Model.SegmentedItem", "Text",
                    "Jour", "Semaine", "Mois");
                break;
            case "TabControlCustom":
                AjouterOnglets(item);
                break;
            case "RatingCustom":
                Poser(item, "Value", 3.0);
                break;
            case "PaginationCustom":
                Poser(item, "TotalPages", 5);
                Poser(item, "CurrentPage", 1);
                break;
            case "ProgressBarCustom":
            case "CircularProgressBarCustom":
                Poser(item, "Value", 50.0);
                break;
            case "RangeSliderCustom":
                Poser(item, "Minimum", 0.0);
                Poser(item, "Maximum", 100.0);
                Poser(item, "LowerValue", 25.0);
                Poser(item, "UpperValue", 75.0);
                break;
            case "SliderCustom":
                Poser(item, "Value", 50.0);
                break;
            case "NumericUpDownCustom":
                Poser(item, "Value", 10.0);
                break;
            case "TagBoxCustom":
                Poser(item, "Tags",
                    new ObservableCollection<string> { "Tag 1", "Tag 2" });
                break;
            case "RichTextBoxCustom":
                Poser(item, "Text", "Texte d'exemple");
                break;
            case "DatePickerCustom":
                Poser(item, "SelectedDate", DateTime.Today);
                break;
            case "TimePickerCustom":
                Poser(item, "SelectedTime", new TimeSpan(12, 0, 0));
                break;
            case "ColorPickerCustom":
                Poser(item, "SelectedColor", Color.FromRgb(0x42, 0xA2, 0x27));
                break;
            // Champs à Watermark (TextBox, SearchBox, AutoComplete,
            // mots de passe), ScrollViewer, Divider, Toast (service)
            // et FilePicker : la taille explicite suffit, le contenu
            // par défaut du contrôle fait le reste.
        }
    }

    // Ajoute des éléments enfants créés par le modèle design-time
    // (ListBoxItem, SegmentedItem) avec leur propriété de texte.
    private static void AjouterItems(
        ModelItem item, string typeElement, string proprieteTexte, params string[] textes)
    {
        try
        {
            ModelItemCollection? collection = item.Properties["Items"]?.Collection;
            if (collection == null) return;
            foreach (string texte in textes)
            {
                try
                {
                    ModelItem element = ModelFactory.CreateItem(
                        item.Context, new TypeIdentifier(typeElement));
                    element.Properties[proprieteTexte]?.SetValue(texte);
                    collection.Add(element);
                }
                catch
                {
                    // Un élément refusé ne bloque pas les autres.
                }
            }
        }
        catch
        {
            // Collection inaccessible : le contrôle reste vide mais
            // dimensionné.
        }
    }

    private static void AjouterOnglets(ModelItem item)
    {
        try
        {
            ModelItemCollection? collection = item.Properties["Items"]?.Collection;
            if (collection == null) return;
            for (int i = 1; i <= 2; i++)
            {
                try
                {
                    ModelItem onglet = ModelFactory.CreateItem(
                        item.Context,
                        new TypeIdentifier("System.Windows.Controls.TabItem"));
                    onglet.Properties["Header"]?.SetValue($"Onglet {i}");
                    onglet.Properties["Content"]?.SetValue($"Contenu de l'onglet {i}");
                    collection.Add(onglet);
                }
                catch
                {
                    // Un onglet refusé ne bloque pas l'autre.
                }
            }
        }
        catch
        {
            // Collection inaccessible : le contrôle reste vide mais
            // dimensionné.
        }
    }
}
