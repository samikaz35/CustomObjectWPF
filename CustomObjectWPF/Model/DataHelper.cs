// CustomObjectWPF — DataHelper

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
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
/// Format (v57) : les paires sont séparées par « ; », le nom et la
/// valeur par le premier « = » non échappé. À l'écriture
/// (SetDataValue / RemoveDataValue), les caractères spéciaux sont
/// échappés avec « \ » pour qu'une valeur ou un nom qui contient
/// « ; » ou « = » survive à l'aller-retour :
///   \\ = antislash, \; = point-virgule, \= = égal,
///   \n = saut de ligne, \r = retour chariot, \t = tabulation,
///   \s = espace (seulement en début / fin de nom ou de valeur,
///        là où un espace serait rogné), \uXXXX = autre espace
///        Unicode en début / fin (ex. : \u00A0, espace insécable).
/// Les espaces de mise en forme autour de « ; » et de « = » sont
/// rognés à la lecture, comme avant ; les espaces échappés (\s)
/// en début / fin de valeur sont préservés tels quels.
/// Rétrocompatibilité : une ancienne chaîne sans séquence
/// d'échappement reconnue se relit exactement comme avant
/// (même découpage, mêmes espaces rognés) ; un « \ » suivi d'autre
/// chose qu'une séquence reconnue reste littéral (ex. : "C:\path"
/// garde son antislash). Seule exception : une ancienne valeur
/// qui contenait littéralement une séquence reconnue (ex. :
/// "C:\temp", où \t devient une tabulation) se relit autrement —
/// la réécrire une fois avec SetDataValue la remet en forme.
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

    // "groupe=menu;priorite=1" -> dictionnaire. On coupe sur les
    // « ; » non échappés, puis sur le PREMIER « = » non échappé
    // (la valeur peut en contenir), on rogne les espaces de mise
    // en forme, on ignore les morceaux vides. Les noms sont
    // insensibles à la casse. Échappement v57 : voir le commentaire
    // de classe. Une ancienne chaîne sans séquence reconnue se
    // relit exactement comme avant l'échappement.
    private static Dictionary<string, string> ParseData(string? data)
    {
        Dictionary<string, string> paires = new(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(data)) return paires;
        foreach (string morceau in SplitUnescaped(data, ';'))
        {
            if (string.IsNullOrWhiteSpace(morceau)) continue;
            int egal = IndexOfUnescaped(morceau, '=');
            if (egal < 0)
            {
                string cle = UnescapeData(morceau.Trim()).Trim();
                if (cle.Length > 0) paires[cle] = string.Empty;
            }
            else
            {
                string cle = UnescapeData(morceau.Substring(0, egal).Trim()).Trim();
                // Valeur : on rogne les espaces de mise en forme
                // du texte brut, puis on décode — les espaces
                // échappés (\s) en début / fin survivent au
                // décodage, donc les espaces significatifs d'une
                // valeur sont préservés (correctif v57, C27).
                string valeur = UnescapeData(morceau.Substring(egal + 1).Trim());
                if (cle.Length > 0) paires[cle] = valeur;
            }
        }
        return paires;
    }

    // Coupe sur les séparateurs NON échappés : un « ; » précédé
    // d'une séquence reconnue (\;, mais aussi \\ qui consomme
    // l'antislash) ne coupe pas. Un « \ » non reconnu est
    // littéral : le caractère qui le suit compte normalement.
    private static List<string> SplitUnescaped(string texte, char separateur)
    {
        List<string> morceaux = new();
        int debut = 0;
        int i = 0;
        while (i < texte.Length)
        {
            if (texte[i] == '\\' && TryEscapeLength(texte, i, out int longueur))
            {
                i += longueur;
                continue;
            }
            if (texte[i] == separateur)
            {
                morceaux.Add(texte.Substring(debut, i - debut));
                debut = i + 1;
            }
            i++;
        }
        morceaux.Add(texte.Substring(debut));
        return morceaux;
    }

    // Position du premier caractère NON échappé (-1 si absent) :
    // même règle que SplitUnescaped, pour le « = » nom / valeur.
    private static int IndexOfUnescaped(string texte, char cherche)
    {
        int i = 0;
        while (i < texte.Length)
        {
            if (texte[i] == '\\' && TryEscapeLength(texte, i, out int longueur))
            {
                i += longueur;
                continue;
            }
            if (texte[i] == cherche) return i;
            i++;
        }
        return -1;
    }

    // Longueur d'une séquence d'échappement reconnue à la
    // position i (texte[i] == '\\') : 2 pour \\ \; \= \n \r \t
    // \s, 6 pour \uXXXX (4 chiffres hexadécimaux). Faux si le
    // « \ » ne commence pas une séquence reconnue : il reste
    // alors littéral (rétrocompatibilité).
    private static bool TryEscapeLength(string texte, int i, out int longueur)
    {
        longueur = 0;
        if (i + 1 >= texte.Length) return false;
        char suivant = texte[i + 1];
        if (suivant == '\\' || suivant == ';' || suivant == '='
            || suivant == 'n' || suivant == 'r' || suivant == 't'
            || suivant == 's')
        {
            longueur = 2;
            return true;
        }
        if (suivant == 'u' && i + 5 < texte.Length
            && IsHex(texte[i + 2]) && IsHex(texte[i + 3])
            && IsHex(texte[i + 4]) && IsHex(texte[i + 5]))
        {
            longueur = 6;
            return true;
        }
        return false;
    }

    private static bool IsHex(char c)
    {
        return (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
    }

    // Décode les séquences reconnues (voir TryEscapeLength). Un
    // « \ » non reconnu reste littéral, caractère suivant
    // compris : "C:\path" se décode en "C:\path".
    private static string UnescapeData(string texte)
    {
        if (texte.IndexOf('\\') < 0) return texte;
        StringBuilder sb = new(texte.Length);
        int i = 0;
        while (i < texte.Length)
        {
            if (texte[i] == '\\' && TryEscapeLength(texte, i, out int longueur))
            {
                char code = texte[i + 1];
                sb.Append(code switch
                {
                    '\\' => '\\',
                    ';' => ';',
                    '=' => '=',
                    'n' => '\n',
                    'r' => '\r',
                    't' => '\t',
                    's' => ' ',
                    'u' => (char)Convert.ToInt32(texte.Substring(i + 2, 4), 16),
                    _ => code
                });
                i += longueur;
            }
            else
            {
                sb.Append(texte[i]);
                i++;
            }
        }
        return sb.ToString();
    }

    // Échappe un nom ou une valeur pour l'écriture : \\ \; \=
    // partout ; \n \r \t partout aussi (un vrai saut de ligne
    // ou une tabulation dans un attribut XAML serait normalisé
    // en espace par le parseur XML) ; les espaces en début /
    // fin en \s (et les autres espaces Unicode en \uXXXX), là
    // où la lecture rognerait un espace littéral. Les espaces
    // internes restent littéraux : "a b" s'écrit "a b".
    private static string EscapeData(string texte)
    {
        int debut = 0;
        while (debut < texte.Length && char.IsWhiteSpace(texte[debut])) debut++;
        int fin = texte.Length - 1;
        while (fin >= debut && char.IsWhiteSpace(texte[fin])) fin--;
        StringBuilder sb = new(texte.Length);
        for (int i = 0; i < texte.Length; i++)
        {
            char c = texte[i];
            bool bord = i < debut || i > fin;
            switch (c)
            {
                case '\\': sb.Append("\\\\"); break;
                case ';': sb.Append("\\;"); break;
                case '=': sb.Append("\\="); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                case ' ' when bord: sb.Append("\\s"); break;
                default:
                    if (bord && char.IsWhiteSpace(c))
                        sb.Append("\\u").Append(((int)c).ToString("X4", CultureInfo.InvariantCulture));
                    else
                        sb.Append(c);
                    break;
            }
        }
        return sb.ToString();
    }

    // Dictionnaire -> "groupe=menu;priorite=1" (null si vide, ce qui
    // efface la propriété attachée). Noms et valeurs échappés
    // (EscapeData) : un « ; » ou un « = » dans un nom ou une
    // valeur ne corrompt plus la relecture (correctif v57,
    // C7 / C16).
    private static string? SerializeData(Dictionary<string, string> paires)
    {
        if (paires.Count == 0) return null;
        List<string> morceaux = new();
        foreach (KeyValuePair<string, string> paire in paires)
            morceaux.Add(EscapeData(paire.Key) + "=" + EscapeData(paire.Value));
        return string.Join(";", morceaux);
    }
}
