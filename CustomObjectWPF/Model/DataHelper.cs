// CustomObjectWPF — DataHelper

using System;
using System.Collections.Generic;
using System.Windows;

namespace CustomObjectWPF.Model;

/// <summary>
/// Arguments de l'événement DataChanged : l'objet touché, le nom de la
/// donnée qui a changé (null quand le data complet a été remplacé), et
/// l'ancienne / la nouvelle valeur (null quand la donnée n'existait pas
/// ou vient d'être retirée).
/// </summary>
public class DataChangedEventArgs : EventArgs
{
    public DataChangedEventArgs(DependencyObject element, string? name, string? oldValue, string? newValue)
    {
        Element = element;
        Name = name;
        OldValue = oldValue;
        NewValue = newValue;
    }

    public DependencyObject Element { get; }
    public string? Name { get; }
    public string? OldValue { get; }
    public string? NewValue { get; }
}

/// <summary>
/// Data-attributes, comme en HTML (nouveau v46) : on colle des paires
/// nom=valeur sur N'IMPORTE quel objet — pas juste les contrôles de la
/// librairie, aussi les Button / TextBox de base de WPF — puis on fait
/// des groupes (tous les objets avec data-groupe = "menu") ou on lit
/// l'info que le data transporte. Ex. :
///   &lt;custom:ButtonCustom local:DataHelper.Data="groupe=menu;priorite=1" /&gt;
///   DataHelper.GetDataValue(monBouton, "groupe");            // "menu"
///   DataHelper.SetDataValue(monBouton, "priorite", "2");     // changer une valeur
///   DataHelper.FindByData(maFenetre, "groupe", "menu");      // tous les objets du groupe
/// Les noms sont insensibles à la casse (Groupe = groupe), comme en
/// HTML ; les valeurs, elles, sont sensibles à la casse. Un morceau
/// sans « = » (ex. : "actif") devient une donnée avec une valeur vide.
/// La recherche parcourt l'arbre logique à partir de la racine (les
/// objets déclarés en XAML, même cachés ; les éléments générés par un
/// DataTemplate ne sont pas trouvés).
/// </summary>
public static class DataHelper
{
    /// <summary>
    /// Les paires nom=valeur de l'objet, en une chaîne
    /// ("groupe=menu;priorite=1"). Propriété attachée : utilisable sur
    /// n'importe quel DependencyObject, en XAML comme en code.
    /// </summary>
    public static readonly DependencyProperty DataProperty =
        DependencyProperty.RegisterAttached(
            "Data",
            typeof(string),
            typeof(DataHelper),
            new PropertyMetadata(null, OnDataChanged));

    public static string? GetData(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (string?)element.GetValue(DataProperty);
    }

    public static void SetData(DependencyObject element, string? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(DataProperty, value);
    }

    /// <summary>
    /// Déclenché quand une donnée change (une clé précise quand une
    /// seule a changé, Name = null quand le data complet a été remplacé).
    /// </summary>
    public static event EventHandler<DataChangedEventArgs>? DataChanged;

    // Le data a changé : on compare l'ancien et le nouveau pour dire
    // quelle clé a changé (une seule = événement précis, plusieurs =
    // Name null). Rien ne change dans le dictionnaire = pas d'événement
    // (ex. : même paires, juste réécrites autrement).
    private static void OnDataChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        Dictionary<string, string> ancien = ParseData(e.OldValue as string);
        Dictionary<string, string> nouveau = ParseData(e.NewValue as string);
        List<string> changees = new();
        foreach (string cle in nouveau.Keys)
        {
            if (!ancien.TryGetValue(cle, out string? v) || v != nouveau[cle])
                changees.Add(cle);
        }
        foreach (string cle in ancien.Keys)
        {
            if (!nouveau.ContainsKey(cle)) changees.Add(cle);
        }
        if (changees.Count == 0) return;
        if (changees.Count == 1)
        {
            string cle = changees[0];
            ancien.TryGetValue(cle, out string? vAncien);
            nouveau.TryGetValue(cle, out string? vNouveau);
            if (!SilentUpdate.IsSilent) DataChanged?.Invoke(null, new DataChangedEventArgs(d, cle, vAncien, vNouveau));
        }
        else
        {
            if (!SilentUpdate.IsSilent) DataChanged?.Invoke(null, new DataChangedEventArgs(d, null, null, null));
        }
    }

    /// <summary>
    /// La valeur d'une donnée (null si l'objet n'a pas cette donnée).
    /// Insensible à la casse sur le nom.
    /// </summary>
    public static string? GetDataValue(DependencyObject element, string name)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (string.IsNullOrWhiteSpace(name)) return null;
        return ParseData(GetData(element)).TryGetValue(name.Trim(), out string? valeur) ? valeur : null;
    }

    /// <summary>
    /// Pose (ou change) une donnée. Les autres paires de l'objet sont
    /// gardées. Un nom vide ne fait rien.
    /// </summary>
    public static void SetDataValue(DependencyObject element, string name, string value)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (string.IsNullOrWhiteSpace(name)) return;
        Dictionary<string, string> paires = ParseData(GetData(element));
        paires[name.Trim()] = value ?? string.Empty;
        SetData(element, SerializeData(paires));
    }

    /// <summary>
    /// Retire une donnée. Vrai si elle existait (faux sinon, rien ne change).
    /// </summary>
    public static bool RemoveDataValue(DependencyObject element, string name)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (string.IsNullOrWhiteSpace(name)) return false;
        Dictionary<string, string> paires = ParseData(GetData(element));
        if (!paires.Remove(name.Trim())) return false;
        SetData(element, SerializeData(paires));
        return true;
    }

    /// <summary>Retire toutes les données de l'objet.</summary>
    public static void ClearDataValues(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        SetData(element, null);
    }

    /// <summary>Vrai si l'objet a cette donnée (peu importe sa valeur).</summary>
    public static bool HasDataValue(DependencyObject element, string name)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (string.IsNullOrWhiteSpace(name)) return false;
        return ParseData(GetData(element)).ContainsKey(name.Trim());
    }

    /// <summary>Toutes les paires nom=valeur de l'objet (dictionnaire vide s'il n'en a pas).</summary>
    public static IReadOnlyDictionary<string, string> GetAllData(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return ParseData(GetData(element));
    }

    /// <summary>
    /// Tous les objets sous la racine (racine incluse) dont la donnée
    /// « name » vaut « value ». La valeur est sensible à la casse.
    /// </summary>
    public static IReadOnlyList<DependencyObject> FindByData(DependencyObject root, string name, string value)
    {
        ArgumentNullException.ThrowIfNull(root);
        List<DependencyObject> trouves = new();
        if (string.IsNullOrWhiteSpace(name)) return trouves;
        Chercher(root, name.Trim(), value, trouves, true);
        return trouves;
    }

    /// <summary>
    /// Tous les objets sous la racine (racine incluse) qui ONT la donnée
    /// « name », peu importe sa valeur.
    /// </summary>
    public static IReadOnlyList<DependencyObject> FindByDataName(DependencyObject root, string name)
    {
        ArgumentNullException.ThrowIfNull(root);
        List<DependencyObject> trouves = new();
        if (string.IsNullOrWhiteSpace(name)) return trouves;
        Chercher(root, name.Trim(), null, trouves, false);
        return trouves;
    }

    // Parcours de l'arbre logique (récursif) : on teste l'élément,
    // puis ses enfants logiques.
    private static void Chercher(DependencyObject element, string nom, string? valeur, List<DependencyObject> trouves, bool comparerValeur)
    {
        if (comparerValeur)
        {
            if (string.Equals(GetDataValue(element, nom), valeur, StringComparison.Ordinal))
                trouves.Add(element);
        }
        else if (HasDataValue(element, nom))
        {
            trouves.Add(element);
        }
        foreach (object enfant in LogicalTreeHelper.GetChildren(element))
        {
            if (enfant is DependencyObject dep)
                Chercher(dep, nom, valeur, trouves, comparerValeur);
        }
    }

    // "groupe=menu;priorite=1" -> dictionnaire. On coupe sur le PREMIER
    // « = » (la valeur peut en contenir), on rogne les espaces, on
    // ignore les morceaux vides. Les noms sont insensibles à la casse.
    private static Dictionary<string, string> ParseData(string? data)
    {
        Dictionary<string, string> paires = new(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(data)) return paires;
        foreach (string morceau in data.Split(';'))
        {
            if (string.IsNullOrWhiteSpace(morceau)) continue;
            int egal = morceau.IndexOf('=');
            if (egal < 0)
            {
                string cle = morceau.Trim();
                if (cle.Length > 0) paires[cle] = string.Empty;
            }
            else
            {
                string cle = morceau.Substring(0, egal).Trim();
                string valeur = morceau.Substring(egal + 1).Trim();
                if (cle.Length > 0) paires[cle] = valeur;
            }
        }
        return paires;
    }

    // Dictionnaire -> "groupe=menu;priorite=1" (null si vide, ce qui
    // efface la propriété attachée).
    private static string? SerializeData(Dictionary<string, string> paires)
    {
        if (paires.Count == 0) return null;
        List<string> morceaux = new();
        foreach (KeyValuePair<string, string> paire in paires)
            morceaux.Add(paire.Key + "=" + paire.Value);
        return string.Join(";", morceaux);
    }
}
