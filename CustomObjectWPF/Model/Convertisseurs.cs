// CustomObjectWPF — Convertisseurs — convertisseurs de valeurs partagés

using Microsoft.Win32;
using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Controls = System.Windows.Controls;
using Media = System.Windows.Media;
using WPF = System.Windows;

namespace CustomObjectWPF.Model;

/// <summary>
/// Convertit un double (espacement) en Thickness avec marge à gauche.
/// Utilisé pour l'espacement case/label du CheckBoxCustom.
/// </summary>
public class DoubleToLeftMarginConverter : IValueConverter
{
    /// <summary>Convert(object, Type, object, CultureInfo).</summary>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        double d = value is double v ? BornesSecurite.MargeFinie(v) : 0;
        return new Thickness(d, 0, 0, 0);
    }

    /// <summary>ConvertBack(object, Type, object, CultureInfo).</summary>
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
/// <summary>
/// Convertit un double (espacement) en Thickness avec marge à droite.
/// Utilisé pour l'espacement icône/texte du ButtonCustom.
/// </summary>
public class DoubleToRightMarginConverter : IValueConverter
{
    /// <summary>Convert(object, Type, object, CultureInfo).</summary>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        double d = value is double v ? BornesSecurite.MargeFinie(v) : 0;
        return new Thickness(0, 0, d, 0);
    }

    /// <summary>ConvertBack(object, Type, object, CultureInfo).</summary>
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
/// <summary>
/// Renvoie le premier Brush non nul parmi les valeurs liées
/// (ex : HoverBackground, sinon Background).
/// Sert aux triggers survol/clic du ButtonCustom : si l'utilisateur n'a
/// pas défini HoverBackground/PressedBackground, le bouton garde son
/// Background au lieu de passer à une couleur par défaut imposée.
/// </summary>
public class FirstNonNullBrushConverter : IMultiValueConverter
{
    /// <summary>Convert(object[], Type, object, CultureInfo).</summary>
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        foreach (object v in values)
        {
            if (v is Brush b) return b;
        }
        return DependencyProperty.UnsetValue;
    }

    /// <summary>ConvertBack(object, Type[], object, CultureInfo).</summary>
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
/// <summary>
/// Renvoie la première valeur Thickness non nulle parmi les valeurs
/// liées (ex : ErrorBorderThickness, sinon BorderThickness du
/// champ). Déplacé de TextBoxCustom vers Common.cs en v59 : le
/// template XAML du champ le référence en ressource, un convertisseur
/// privé imbriqué n'est pas accessible au XAML. Même pattern que
/// FirstNonNullBrushConverter ci-dessus.
/// </summary>
public class FirstNonNullThicknessConverter : IMultiValueConverter
{
    /// <summary>Convert(object[], Type, object, CultureInfo).</summary>
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        foreach (object v in values)
        {
            if (v is Thickness epaisseur) return epaisseur;
        }
        return DependencyProperty.UnsetValue;
    }

    /// <summary>ConvertBack(object, Type[], object, CultureInfo).</summary>
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
/// <summary>
/// Coin effectif (v58) : le CornerRadius général (nullable) prime
/// sur le réglage fin quand il est posé. Entrées : [0] CornerRadius
/// général (CornerRadius?), [1] réglage fin (CornerRadius).
/// Déplacé de SliderCustom vers Common.cs en v59 : le template
/// XAML le référence en ressource, un convertisseur privé imbriqué
/// n'est pas accessible au XAML.
/// </summary>
public class EffectiveCornerRadiusConverter : IMultiValueConverter
{
    /// <summary>Convert(object[], Type, object, CultureInfo).</summary>
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length > 0 && values[0] is CornerRadius general) return general;
        if (values.Length > 1 && values[1] is CornerRadius fin) return fin;
        return new CornerRadius(1000);
    }

    /// <summary>ConvertBack(object, Type[], object, CultureInfo).</summary>
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
