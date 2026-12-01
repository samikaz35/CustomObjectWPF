// CustomObjectWPF — LanguageManager (Vitrine)

using System;
using System.Collections.Generic;
using System.Windows;

namespace Vitrine;

/// <summary>
/// Arguments de l'événement LanguageChanged : l'ancienne langue et la
/// nouvelle (noms d'enregistrement, ex. : "English", "Français").
/// </summary>
public class LanguageChangedEventArgs : EventArgs
{
    public LanguageChangedEventArgs(string? oldLanguage, string newLanguage)
    {
        OldLanguage = oldLanguage;
        NewLanguage = newLanguage;
    }

    public string? OldLanguage { get; }
    public string NewLanguage { get; }
}

/// <summary>
/// Langues de l'application : on enregistre une table de chaînes par
/// langue (une clé = un texte d'interface, ex. : "t0001"), et
/// ApplyLanguage écrit la table active dans Application.Resources —
/// les textes du XAML liés par {DynamicResource clé} se mettent alors
/// à jour tout seuls, sans recharger la fenêtre. Même principe que
/// ThemeManager, mais pour les mots au lieu des couleurs.
/// (v55 : déménagé de la librairie — la bascule de langue est une
/// fonctionnalité de la vitrine, pas des contrôles ; le
/// RichTextBoxCustom localise ses propres textes via sa propriété
/// UiLanguage.)
/// Une langue s'enregistre en une ligne :
///   LanguageManager.RegisterLanguage("Français", LanguageStrings.Francais);
///   LanguageManager.ApplyLanguage("Français");
/// Les clés absentes d'une table ne sont pas effacées de Resources :
/// les deux tables doivent contenir les mêmes clés.
/// </summary>
public static class LanguageManager
{
    private static readonly Dictionary<string, Dictionary<string, string>> _tables = new(StringComparer.Ordinal);
    private static string _current = "English";

    /// <summary>Langue active (nom d'enregistrement). Défaut : "English".</summary>
    public static string Current => _current;

    /// <summary>Noms des langues enregistrées.</summary>
    public static IReadOnlyCollection<string> Available => _tables.Keys;

    /// <summary>Déclenché après chaque changement de langue (après l'écriture des ressources).</summary>
    public static event EventHandler<LanguageChangedEventArgs>? LanguageChanged;

    /// <summary>Enregistre (ou remplace) la table de chaînes d'une langue.</summary>
    public static void RegisterLanguage(string name, Dictionary<string, string> table)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Le nom de la langue ne peut pas être vide.", nameof(name));
        _tables[name] = table ?? throw new ArgumentNullException(nameof(table));
    }

    /// <summary>
    /// Applique une langue : écrit chaque entrée de sa table dans
    /// Application.Resources (sauf les clés dont la valeur effective
    /// est déjà la bonne chaîne, v54), puis déclenche LanguageChanged (pour le
    /// code qui pose des textes lui-même : blocs de code, navigation,
    /// noms de thèmes...). Retourne faux si la langue est inconnue
    /// (rien n'est changé dans ce cas).
    /// </summary>
    public static bool ApplyLanguage(string name)
    {
        if (!_tables.TryGetValue(name, out var table))
            return false;
        string ancien = _current;
        _current = name;
        if (Application.Current != null)
        {
            ResourceDictionary ressources = Application.Current.Resources;
            foreach (var paire in table)
            {
                // v54 (V15) : ne pas réécrire une ressource déjà égale.
                // Chaque écriture invalide les {DynamicResource} abonnés
                // à la clé ; si la valeur effective (dictionnaire
                // fusionné inclus) est déjà la bonne chaîne, l'écriture
                // ne change rien visuellement et ne fait que déclencher
                // des réévaluations. L'événement LanguageChanged part
                // quand même, comme avant.
                if (ressources.Contains(paire.Key)
                    && ressources[paire.Key] is string actuel
                    && string.Equals(actuel, paire.Value, StringComparison.Ordinal))
                    continue;
                ressources[paire.Key] = paire.Value;
            }
        }
        LanguageChanged?.Invoke(null, new LanguageChangedEventArgs(ancien, name));
        return true;
    }

    /// <summary>
    /// Le texte d'une clé dans la langue active. Si la clé est absente
    /// de la table, retourne la clé elle-même (le trou se voit).
    /// </summary>
    public static string Get(string key)
    {
        if (_tables.TryGetValue(_current, out var table) && table.TryGetValue(key, out var valeur))
            return valeur;
        return key;
    }

    /// <summary>Comme Get, avec string.Format (ex. : "v{0} — {1} contrôles").</summary>
    public static string Format(string key, params object[] args)
    {
        return string.Format(Get(key), args);
    }
}
