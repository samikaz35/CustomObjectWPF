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
        // Cible Padding (watermarks) : TextBlock.Padding
        // rejette les Thickness négatifs (trace Data
        // Error 5) — borner à >= 0 quand le paramètre
        // « padding » est passé ; les cibles Margin
        // gardent les marges négatives légitimes.
        if (parameter is string mode && mode == "padding")
            d = Math.Max(0, d);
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
        // Même borne Padding que le convertisseur gauche
        // (trace Data Error 5 sur Thickness négatif).
        if (parameter is string mode && mode == "padding")
            d = Math.Max(0, d);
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
/// Plafond du MaxLength des champs mot de passe internes
/// le SecureString natif plafonne à
/// 65 536 caractères et PasswordTextContainer.InsertText lève
/// ArgumentOutOfRangeException au-delà (frappe et collage
/// géants, MaxLength 0 = illimité). Le MaxLength EFFECTIF du
/// champ interne est donc borné à 65 536 : 0 ou plus de
/// 65 536 devient 65 536, le reste est inchangé. Le
/// MaxLength du contrôle hôte garde sa sémantique (0 =
/// illimité en lecture) ; seul le champ interne est plafonné,
/// et TextEditor._FilterText tronque alors frappe et collage
/// proprement au lieu de lever. Les poses en code restent
/// affichées en entier (SyncPasswordToInner lève la limite le
/// temps de la pose, puis la repose à Cap(MaxLength)).
/// </summary>
public class MaxLengthCapConverter : IValueConverter
{
    /// <summary>Plafonne un MaxLength de champ mot de passe à 65 536 (fonction pure).</summary>
    internal static int Cap(int valeur) =>
        valeur <= 0 || valeur > SecurePasswordHelper.LongueurMaxSecureString
            ? SecurePasswordHelper.LongueurMaxSecureString
            : valeur;

    /// <summary>Convert(object, Type, object, CultureInfo).</summary>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is int i ? Cap(i) : SecurePasswordHelper.LongueurMaxSecureString;
    }

    /// <summary>ConvertBack(object, Type, object, CultureInfo).</summary>
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
/// <summary>
/// Coin effectif : le CornerRadius général (nullable) prime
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

/// <summary>
/// Coins du haut seulement (barre d'outils / bandeau collé au
/// haut du cadre arrondi) : TopLeft/TopRight conservés,
/// BottomRight/BottomLeft à 0. Sans lui, un fond posé sur la
/// bande du haut dépasse en coins carrés sur le cadre arrondi
/// (rapport Samuel 2026-12-16, ToolbarBackground RichTextBox).
/// </summary>
public class TopCornerRadiusConverter : IValueConverter
{
    /// <summary>Convert(object, Type, object, CultureInfo).</summary>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is CornerRadius r
            ? new CornerRadius(r.TopLeft, r.TopRight, 0, 0)
            : new CornerRadius(0);

    /// <summary>ConvertBack(object, Type, object, CultureInfo).</summary>
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
