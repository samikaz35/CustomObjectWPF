// CustomObjectWPF.DesignTools — métadonnées design-time Visual Studio
// (assembly CustomObjectWPF.DesignTools.dll, net472, découverte
// par le designer moderne dans lib/<tfm>/Design/ du package ou
// à côté de la DLL référencée ; la boîte à outils du
// consommateur NuGet est peuplée par
// VisualStudioToolsManifest.xml, packé dans tools/)
// (2026-12-04, demande de Samuel : un contrôle glissé-déposé de la
// boîte à outils ne doit pas arriver vide ni à taille zéro, et ses
// poignées doivent éditer Width/Height, pas les Margin).
//
// Pour chaque contrôle :
// - DefaultSizeAttribute : taille de dépôt du designer ;
// - FeatureAttribute(CustomObjectInitializer) : pose Width ET
//   Height explicites (les poignées éditent alors la taille) et un
//   contenu d'exemple visible ;
// - ToolboxCategoryAttribute + CategoryAttribute
//   « CustomObjectWPF » : regroupement boîte à outils / grille.

using System.ComponentModel;
using System.Windows;
using Microsoft.VisualStudio.DesignTools.Extensibility;
using Microsoft.VisualStudio.DesignTools.Extensibility.Features;
using Microsoft.VisualStudio.DesignTools.Extensibility.Metadata;

[assembly: ProvideMetadata(typeof(CustomObjectWPF.Design.MetadataStore))]

namespace CustomObjectWPF.Design;

/// <summary>
/// Fournit la table d'attributs design-time de CustomObjectWPF :
/// taille par défaut, initializer et catégorie pour les
/// 31 contrôles (MessageBoxCustom, une Window, n'en fait pas
/// partie : ce n'est pas un contrôle de boîte à outils).
/// </summary>
public sealed class MetadataStore : IProvideAttributeTable
{
    /// <summary>Table d'attributs design-time de la librairie.</summary>
    public AttributeTable AttributeTable
    {
        get
        {
            var builder = new AttributeTableBuilder();
            foreach ((string type, double largeur, double hauteur) in TaillesDepot)
            {
                // Toast (2026-12-21) : sans taille au dépôt
                // (0x0 dans la table = aucune DefaultSize, aucun
                // Width/Height posé par l'initializer) — service
                // en surimpression ancré au coin, il se mesure
                // sur son contenu à l'ouverture. Catégorie et
                // initializer (contenu) restent posés.
                if (largeur > 0 && hauteur > 0)
                    builder.AddCustomAttributes(
                        "CustomObjectWPF.Model." + type,
                        new FeatureAttribute(typeof(CustomObjectInitializer)),
                        new DefaultSizeAttribute(new Size(largeur, hauteur)),
                        new ToolboxCategoryAttribute("CustomObjectWPF"),
                        new CategoryAttribute("CustomObjectWPF"));
                else
                    builder.AddCustomAttributes(
                        "CustomObjectWPF.Model." + type,
                        new FeatureAttribute(typeof(CustomObjectInitializer)),
                        new ToolboxCategoryAttribute("CustomObjectWPF"),
                        new CategoryAttribute("CustomObjectWPF"));
            }
            return builder.CreateTable();
        }
    }

    // Taille posée au dépôt (Width x Height explicites : les
    // poignées du designer éditent alors la taille, pas les
    // Margin). Légèrement au-dessus des minimums des styles.
    internal static readonly (string Type, double Largeur, double Hauteur)[] TaillesDepot =
    {
        ("AutoCompleteBoxCustom", 220, 32),
        ("ButtonCustom", 120, 32),
        ("CardCustom", 280, 160),
        ("CheckBoxCustom", 120, 32),
        ("CircularProgressBarCustom", 64, 64),
        ("ColorPickerCustom", 200, 32),
        ("ComboBoxCustom", 200, 32),
        ("DatePickerCustom", 200, 32),
        ("DividerCustom", 200, 24),
        ("ExpanderCustom", 280, 120),
        ("FilePickerCustom", 240, 32),
        ("ListBoxCustom", 200, 160),
        ("NumericUpDownCustom", 220, 32),
        ("PaginationCustom", 320, 32),
        ("PasswordBoxCustom", 220, 32),
        ("PasswordRevealCustom", 220, 32),
        ("ProgressBarCustom", 200, 20),
        ("RadioButtonCustom", 120, 32),
        ("RangeSliderCustom", 220, 32),
        ("RatingCustom", 160, 32),
        ("RichTextBoxCustom", 480, 240),
        ("ScrollViewerCustom", 300, 200),
        ("SearchBoxCustom", 220, 32),
        ("SegmentedControlCustom", 300, 32),
        ("SliderCustom", 200, 32),
        ("TabControlCustom", 400, 240),
        ("TagBoxCustom", 260, 64),
        ("TextBoxCustom", 220, 32),
        ("TimePickerCustom", 160, 32),
        ("ToastCustom", 0, 0), // sans taille : voir AttributeTable
        ("ToggleSwitchCustom", 120, 32),
    };
}
