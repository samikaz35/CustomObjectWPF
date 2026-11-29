// CustomObjectWPF — Common — helpers et converters partagés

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
/// Factorise l'effet néon partagé par tous les contrôles customs.
/// Les DPs restent déclarés sur chaque contrôle (pour garder la syntaxe
/// Neon="True" dans le XAML), mais le corps de l'effet n'est écrit qu'ici.
/// NOTE : la cible doit être la couche visuelle de fond (pas le contrôle
/// entier), sinon le texte devient flou (ClearType désactivé).
/// </summary>
public static class NeonHelper
{
    public static void ApplyEffect(UIElement target, bool neon, Color color, double radius)
    {
        if (target == null) return;

        if (!neon)
        {
            target.Effect = null;
            return;
        }

        target.Effect = new DropShadowEffect
        {
            BlurRadius = radius,
            ShadowDepth = 0,
            Opacity = 1,
            Color = color
        };
    }
}

/// <summary>
/// Convertit un double (espacement) en Thickness avec marge à gauche.
/// Utilisé pour l'espacement case/label du CheckBoxCustom.
/// </summary>
public class DoubleToLeftMarginConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        double d = value is double v ? v : 0;
        return new Thickness(d, 0, 0, 0);
    }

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
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        double d = value is double v ? v : 0;
        return new Thickness(0, 0, d, 0);
    }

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
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        foreach (object v in values)
        {
            if (v is Brush b) return b;
        }
        return DependencyProperty.UnsetValue;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
