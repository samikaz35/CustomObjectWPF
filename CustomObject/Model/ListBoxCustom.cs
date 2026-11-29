// CustomObjectWPF — ListBoxCustom

using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Controls = System.Windows.Controls;
using Media = System.Windows.Media;
using WPF = System.Windows;

namespace CustomObjectWPF.Model;

/// <summary>
/// ListBox avec coins arrondis et couleurs de l'item sélectionné
/// pilotables par propriétés (au lieu du bleu système de WPF).
/// Hérite de ListBox : ItemsSource, SelectedItem, SelectionChanged,
/// clavier (flèches) et scroll fonctionnent sans aucun code
/// supplémentaire. Exemple d'usage dans la Vitrine / une Page :
/// ItemsSource = liste, SelectedItem = l'objet choisi directement.
/// </summary>
public class ListBoxCustom : Controls.ListBox
{
    #region Dependency Properties

    /// <summary>
    /// Coins arrondis de la liste elle-même. 0 = rectangle vif.
    /// </summary>
    public static readonly DependencyProperty CornerRadiusProperty =
        DependencyProperty.Register(
            nameof(CornerRadius),
            typeof(CornerRadius),
            typeof(ListBoxCustom),
            new PropertyMetadata(new CornerRadius(10)));

    /// <summary>
    /// Coins arrondis de chaque item (la carte de fond de la ligne).
    /// 0 = rectangle vif.
    /// </summary>
    public static readonly DependencyProperty ItemCornerRadiusProperty =
        DependencyProperty.Register(
            nameof(ItemCornerRadius),
            typeof(CornerRadius),
            typeof(ListBoxCustom),
            new PropertyMetadata(new CornerRadius(8)));

    /// <summary>
    /// Fond de l'item sélectionné.
    /// </summary>
    public static readonly DependencyProperty SelectedItemBackgroundProperty =
        DependencyProperty.Register(
            nameof(SelectedItemBackground),
            typeof(Brush),
            typeof(ListBoxCustom),
            new PropertyMetadata(new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF"))));

    /// <summary>
    /// Couleur du texte de l'item sélectionné.
    /// </summary>
    public static readonly DependencyProperty SelectedItemForegroundProperty =
        DependencyProperty.Register(
            nameof(SelectedItemForeground),
            typeof(Brush),
            typeof(ListBoxCustom),
            new PropertyMetadata(Media.Brushes.Black));

    /// <summary>
    /// Couleur de la bordure de l'item sélectionné.
    /// </summary>
    public static readonly DependencyProperty SelectedItemBorderBrushProperty =
        DependencyProperty.Register(
            nameof(SelectedItemBorderBrush),
            typeof(Brush),
            typeof(ListBoxCustom),
            new PropertyMetadata(new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FF00D1FF"))));

    /// <summary>
    /// Texte affiché au centre de la liste quand elle est vide (ex. :
    /// "Aucun élément"). Vide par défaut (rien ne s'affiche) : mets le
    /// texte qui convient à ton contexte.
    /// </summary>
    public static readonly DependencyProperty EmptyTextProperty =
        DependencyProperty.Register(
            nameof(EmptyText),
            typeof(string),
            typeof(ListBoxCustom),
            new PropertyMetadata(string.Empty, OnEmptyTextChanged));

    #endregion

    #region Propriétés

    public CornerRadius CornerRadius
    {
        get => (CornerRadius)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public CornerRadius ItemCornerRadius
    {
        get => (CornerRadius)GetValue(ItemCornerRadiusProperty);
        set => SetValue(ItemCornerRadiusProperty, value);
    }

    public Brush SelectedItemBackground
    {
        get => (Brush)GetValue(SelectedItemBackgroundProperty);
        set => SetValue(SelectedItemBackgroundProperty, value);
    }

    public Brush SelectedItemForeground
    {
        get => (Brush)GetValue(SelectedItemForegroundProperty);
        set => SetValue(SelectedItemForegroundProperty, value);
    }

    public Brush SelectedItemBorderBrush
    {
        get => (Brush)GetValue(SelectedItemBorderBrushProperty);
        set => SetValue(SelectedItemBorderBrushProperty, value);
    }

    public string EmptyText
    {
        get => (string)GetValue(EmptyTextProperty);
        set => SetValue(EmptyTextProperty, value);
    }

    private static void OnEmptyTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ListBoxCustom list) list.RefreshEmptyText();
    }

    #endregion

    #region Constructeur

    private Controls.TextBlock? _emptyText;

    public ListBoxCustom()
    {
        // Fond blanc + texte noir par défaut : sans ça, la liste héritait
        // la couleur claire de la fenêtre et ses lignes devenaient
        // illisibles sur fond blanc (texte clair sur fond clair).
        SetCurrentValue(BackgroundProperty, Media.Brushes.White);
        SetValue(ForegroundProperty, Media.Brushes.Black);
        Template = BuildTemplate();
        // Style des lignes : si tu définis ton propre ItemContainerStyle
        // en XAML, le tien remplace celui-ci (posé après le constructeur).
        ItemContainerStyle = BuildItemContainerStyle();
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _emptyText = Template.FindName("emptyText", this) as Controls.TextBlock;
        RefreshEmptyText();
    }

    // La liste a changé (ajout, suppression, ItemsSource remplacé) :
    // on réévalue si le texte "vide" doit s'afficher.
    protected override void OnItemsChanged(System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        base.OnItemsChanged(e);
        RefreshEmptyText();
    }

    private void RefreshEmptyText()
    {
        if (_emptyText == null) return;
        _emptyText.Visibility = (Items.Count == 0 && !string.IsNullOrEmpty(EmptyText))
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    #endregion

    #region Helpers

    // Binding vers une propriété du ListBoxCustom qui contient la ligne.
    // (Dans le template d'une ligne, TemplatedParent = la ligne elle-même,
    // pas la liste : il faut remonter d'un cran avec FindAncestor.)
    private static WPF.Data.Binding AncestorBinding(string path)
    {
        return new WPF.Data.Binding(path)
        {
            RelativeSource = new WPF.Data.RelativeSource(
                WPF.Data.RelativeSourceMode.FindAncestor, typeof(ListBoxCustom), 1)
        };
    }

    #endregion

    #region Template de la liste

    private static Controls.ControlTemplate BuildTemplate()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        // Bordure externe : c'est elle qui porte le CornerRadius de la
        // liste, plus Background / BorderBrush / BorderThickness.
        // Le Padding de 4 garde les items à l'intérieur des coins arrondis.
        FrameworkElementFactory border = new(typeof(Controls.Border));
        border.Name = "listBorder";
        border.SetBinding(
            Controls.Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
        border.SetBinding(
            Controls.Border.BorderBrushProperty,
            new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
        border.SetBinding(
            Controls.Border.BorderThicknessProperty,
            new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });
        border.SetBinding(
            Controls.Border.CornerRadiusProperty,
            new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });
        border.SetValue(Controls.Border.PaddingProperty, new Thickness(4));

        FrameworkElementFactory scroll = new(typeof(Controls.ScrollViewer));
        scroll.SetValue(Controls.ScrollViewer.VerticalScrollBarVisibilityProperty,
            Controls.ScrollBarVisibility.Auto);
        scroll.SetValue(Controls.ScrollViewer.HorizontalScrollBarVisibilityProperty,
            Controls.ScrollBarVisibility.Disabled);
        scroll.SetValue(Controls.ScrollViewer.CanContentScrollProperty, true);
        scroll.SetValue(FrameworkElement.FocusableProperty, false);

        FrameworkElementFactory presenter = new(typeof(Controls.ItemsPresenter));

        scroll.AppendChild(presenter);

        // Texte quand la liste est vide (EmptyText) : un TextBlock centré
        // par-dessus la liste, visible seulement quand il n'y a aucun
        // élément et que le texte n'est pas vide. IsHitTestVisible=false
        // pour ne pas bloquer les clics sur la liste.
        FrameworkElementFactory emptyText = new(typeof(Controls.TextBlock));
        emptyText.Name = "emptyText";
        emptyText.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
        emptyText.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        emptyText.SetValue(UIElement.IsHitTestVisibleProperty, false);
        emptyText.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
        emptyText.SetBinding(
            Controls.TextBlock.TextProperty,
            new WPF.Data.Binding(nameof(EmptyText)) { RelativeSource = templatedParent });
        emptyText.SetBinding(
            Controls.TextBlock.ForegroundProperty,
            new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });

        FrameworkElementFactory grid = new(typeof(Controls.Grid));
        grid.AppendChild(scroll);
        grid.AppendChild(emptyText);
        border.AppendChild(grid);

        Controls.ControlTemplate template = new(typeof(ListBoxCustom));
        template.VisualTree = border;

        return template;
    }

    #endregion

    #region Style des lignes (items)

    private static Style BuildItemContainerStyle()
    {
        WPF.Data.RelativeSource templatedParent =
            new(WPF.Data.RelativeSourceMode.TemplatedParent);

        Style style = new(typeof(Controls.ListBoxItem));
        style.Setters.Add(new Setter(Controls.ListBoxItem.BackgroundProperty,
            Media.Brushes.Transparent));
        style.Setters.Add(new Setter(Controls.ListBoxItem.BorderThicknessProperty,
            new Thickness(1)));
        style.Setters.Add(new Setter(Controls.ListBoxItem.PaddingProperty,
            new Thickness(8, 6, 8, 6)));
        style.Setters.Add(new Setter(Controls.ListBoxItem.MarginProperty,
            new Thickness(0, 0, 0, 4)));
        style.Setters.Add(new Setter(Controls.ListBoxItem.HorizontalContentAlignmentProperty,
            WPF.HorizontalAlignment.Stretch));

        // Template d'une ligne : un Border (le fond de la ligne) +
        // un ContentPresenter. ContentTemplate est bindé aussi, sinon
        // un ItemTemplate / DataTemplate défini sur la liste serait ignoré.
        Controls.ControlTemplate itemTemplate = new(typeof(Controls.ListBoxItem));

        FrameworkElementFactory itemBorder = new(typeof(Controls.Border));
        itemBorder.Name = "itemBorder";
        itemBorder.SetBinding(
            Controls.Border.BackgroundProperty,
            new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
        itemBorder.SetBinding(
            Controls.Border.BorderBrushProperty,
            new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
        itemBorder.SetBinding(
            Controls.Border.BorderThicknessProperty,
            new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });
        itemBorder.SetBinding(
            Controls.Border.CornerRadiusProperty,
            AncestorBinding(nameof(ItemCornerRadius)));
        itemBorder.SetBinding(
            Controls.Border.PaddingProperty,
            new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });

        FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
        presenter.SetBinding(
            Controls.ContentPresenter.ContentProperty,
            new WPF.Data.Binding("Content") { RelativeSource = templatedParent });
        presenter.SetBinding(
            Controls.ContentPresenter.ContentTemplateProperty,
            new WPF.Data.Binding("ContentTemplate") { RelativeSource = templatedParent });
        presenter.SetBinding(
            Controls.ContentPresenter.ContentTemplateSelectorProperty,
            new WPF.Data.Binding("ContentTemplateSelector") { RelativeSource = templatedParent });
        presenter.SetBinding(
            Controls.ContentPresenter.HorizontalAlignmentProperty,
            new WPF.Data.Binding(nameof(HorizontalContentAlignment)) { RelativeSource = templatedParent });
        presenter.SetValue(
            Controls.ContentPresenter.VerticalAlignmentProperty,
            VerticalAlignment.Center);

        itemBorder.AppendChild(presenter);
        itemTemplate.VisualTree = itemBorder;

        // Sélectionné : fond + bordure + texte pilotés par les 3
        // propriétés du ListBoxCustom. Sans TargetName, le setter de
        // Foreground s'applique à la ligne elle-même (ListBoxItem) et
        // le texte hérite de sa couleur, sauf s'il définit la sienne.
        Trigger selectedTrigger = new()
        {
            Property = Controls.ListBoxItem.IsSelectedProperty,
            Value = true
        };
        selectedTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "itemBorder",
            Value = AncestorBinding(nameof(SelectedItemBackground))
        });
        selectedTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BorderBrushProperty,
            TargetName = "itemBorder",
            Value = AncestorBinding(nameof(SelectedItemBorderBrush))
        });
        selectedTrigger.Setters.Add(new Setter
        {
            Property = Controls.Control.ForegroundProperty,
            Value = AncestorBinding(nameof(SelectedItemForeground))
        });
        // Survolé : fond bleu très clair + texte noir. Le texte DOIT
        // devenir noir : sinon un texte blanc (ex. : la navigation,
        // Foreground="White" sur fond sombre) resterait blanc sur le
        // fond clair du survol = illisible. Quand la souris part, le
        // texte reprend sa couleur normale (le setter se retire tout
        // seul). La sélection gagne toujours sur le survol (v16) : un
        // élément choisi survolé garde son fond et son texte.
        Trigger hoverTrigger = new()
        {
            Property = UIElement.IsMouseOverProperty,
            Value = true
        };
        hoverTrigger.Setters.Add(new Setter
        {
            Property = Controls.Border.BackgroundProperty,
            TargetName = "itemBorder",
            Value = new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FFE5F1FB"))
        });
        hoverTrigger.Setters.Add(new Setter
        {
            Property = Controls.Control.ForegroundProperty,
            Value = Media.Brushes.Black
        });
        itemTemplate.Triggers.Add(hoverTrigger);

        // La sélection gagne sur le survol : quand on survole un élément
        // choisi, c'est son fond (et son texte) qui restent — sinon un
        // texte blanc deviendrait illisible sur le fond clair du survol.
        itemTemplate.Triggers.Add(selectedTrigger);

        style.Setters.Add(new Setter(Controls.Control.TemplateProperty, itemTemplate));

        return style;
    }

    #endregion
}
