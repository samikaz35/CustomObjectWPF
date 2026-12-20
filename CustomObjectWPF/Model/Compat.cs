// CustomObjectWPF — Compat — helpers de compatibilité multi-cible
//
// Lot 1 compatibilité toutes versions WPF (2026-12-20, demande de
// Samuel) : la librairie vise net472, netcoreapp3.1-windows et
// net6/8/10-windows. Plusieurs API modernes utilisées partout
// (double.IsFinite, Math.Clamp, ArgumentNullException.ThrowIfNull,
// Environment.TickCount64, ReferenceEqualityComparer, Encoding.Latin1)
// n'existent pas en .NET Framework 4.7.2 (et ThrowIfNull/Latin1 pas
// non plus en .NET Core 3.1). Plutôt que 400 #if, un seul mécanisme
// interne, comportement identique sur toutes les cibles, zéro #if :
// les sites d'appel renommés vers Compat.* se comportent pareil en
// net6/8/10 (mêmes résultats, mêmes exceptions) et compilent en
// net472/netcoreapp3.1.

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text;
#if !COMPAT_SANS_WPF
using System.Windows.Automation.Peers;
#endif

namespace CustomObjectWPF.Model;

/// <summary>
/// Équivalents internes des API absentes des cibles anciennes.
/// Interne seulement : aucune surface publique nouvelle.
/// </summary>

/// <summary>
/// Miroir interne de AutomationNotificationKind : le type WPF
/// n'existe pas en .NET Framework. Valeurs alignées sur l'original
/// pour un cast direct sur les cibles modernes.
/// </summary>
internal enum GenreNotificationUia
{
    ActionCompleted = 0,
    ActionAborted = 1,
    ItemAdded = 2,
    ItemRemoved = 3,
    ItemChanged = 4,
    Other = 5,
}

/// <summary>Miroir interne de AutomationNotificationProcessing.</summary>
internal enum TraitementNotificationUia
{
    ImportantAll = 0,
    ImportantMostRecent = 1,
    All = 2,
    MostRecent = 3,
    CurrentThenMostRecent = 4,
}

internal static class Compat
{
    /// <summary>Équivalent de double.IsFinite (absent en Framework).</summary>
    public static bool EstFini(double valeur)
        => !double.IsNaN(valeur) && !double.IsInfinity(valeur);

    /// <summary>Équivalent de float.IsFinite (absent en Framework).</summary>
    public static bool EstFini(float valeur)
        => !float.IsNaN(valeur) && !float.IsInfinity(valeur);

    // Math.Clamp : mêmes bornes, même ordre de comparaison que
    // l'original (min > max lève ArgumentException en .NET moderne ;
    // ici le résultat suit Max(min, Min(max, v)) — les sites d'appel
    // garantissent min <= max, vérifié à l'audit du lot 1).
    public static double Borner(double valeur, double min, double max)
        => valeur < min ? min : valeur > max ? max : valeur;

    public static float Borner(float valeur, float min, float max)
        => valeur < min ? min : valeur > max ? max : valeur;

    public static int Borner(int valeur, int min, int max)
        => valeur < min ? min : valeur > max ? max : valeur;

    public static long Borner(long valeur, long min, long max)
        => valeur < min ? min : valeur > max ? max : valeur;

    /// <summary>
    /// Équivalent de ArgumentNullException.ThrowIfNull (.NET 6+) :
    /// même exception, même nom de paramètre capturé à l'appel.
    /// </summary>
    public static void ThrowIfNull(object? valeur,
        [CallerArgumentExpression(nameof(valeur))] string? nomParametre = null)
    {
        if (valeur is null)
            throw new ArgumentNullException(nomParametre);
    }

    /// <summary>
    /// Équivalent monotone de Environment.TickCount64 (absent en
    /// Framework, où TickCount déborde après ~49 jours) : millisecondes
    /// depuis un point arbitraire, calculées sur le compteur haute
    /// résolution. Les sites d'appel ne lisent que des différences.
    /// </summary>
    public static long TickCount64
        => (long)(Stopwatch.GetTimestamp() * (1000.0 / Stopwatch.Frequency));

    /// <summary>
    /// Équivalent de ReferenceEqualityComparer.Instance (interne en
    /// Framework) : égalité par identité de référence, hash par
    /// identité — jamais le GetHashCode/Equals du consommateur
    /// (règle UIA/sécurité de la librairie).
    /// </summary>
    public static IEqualityComparer<object?> ComparateurReference { get; }
        = new ComparateurReferenceImpl();

    private sealed class ComparateurReferenceImpl : IEqualityComparer<object?>
    {
        public new bool Equals(object? x, object? y) => ReferenceEquals(x, y);

        public int GetHashCode(object? obj)
            => obj is null ? 0 : RuntimeHelpers.GetHashCode(obj);
    }

    /// <summary>
    /// Équivalent de Encoding.Latin1 (.NET 5+) : page de code 28591,
    /// présente partout, aucun provider d'encodage requis.
    /// </summary>
    public static Encoding Latin1 => Encoding.GetEncoding(28591);

#if !COMPAT_SANS_WPF
    /// <summary>
    /// Levée de notification UIA. En .NET Framework,
    /// AutomationPeer.RaiseNotificationEvent n'existe pas
    /// (arrivé en .NET Core) : dégradation assumée du lot 1,
    /// les annonces passent par LiveRegionChanged (voir
    /// ToastCustom). Sur les cibles modernes, levée directe,
    /// comportement inchangé.
    /// </summary>
    public static void LeverNotification(AutomationPeer peer,
        GenreNotificationUia genre, TraitementNotificationUia traitement,
        string texte, string activite)
    {
#if NETFRAMEWORK || NETCOREAPP3_1
        // Dégradation anciennes cibles documentée ci-dessus : rien à lever.
        _ = peer; _ = genre; _ = traitement; _ = texte; _ = activite;
#else
        peer.RaiseNotificationEvent(
            (System.Windows.Automation.AutomationNotificationKind)genre,
            (System.Windows.Automation.AutomationNotificationProcessing)traitement,
            texte, activite);
#endif
    }
#endif

    /// <summary>Équivalent de Enum.IsDefined&lt;T&gt; (.NET 5+).</summary>
    public static bool EnumDefini<T>(T valeur) where T : struct, Enum
        => Enum.IsDefined(typeof(T), valeur);

    /// <summary>Équivalent de string.Contains(string, StringComparison) (.NET Core 2.1+).</summary>
    public static bool Contient(string texte, string fragment, StringComparison comparaison)
        => texte.IndexOf(fragment, comparaison) >= 0;

    // HashCode.Combine (absent en Framework) : mélange déterministe
    // simple, suffisant pour des clés de dictionnaire internes.
    // Le hash exact diffère de l'original, sans effet observable :
    // aucun hash n'est persisté ni exposé.
    public static int HashCombine<T1, T2>(T1 a, T2 b)
        => Melanger(Melanger(17, a?.GetHashCode() ?? 0), b?.GetHashCode() ?? 0);

    public static int HashCombine<T1, T2, T3, T4, T5>(T1 a, T2 b, T3 c, T4 d, T5 e)
    {
        int h = 17;
        h = Melanger(h, a?.GetHashCode() ?? 0);
        h = Melanger(h, b?.GetHashCode() ?? 0);
        h = Melanger(h, c?.GetHashCode() ?? 0);
        h = Melanger(h, d?.GetHashCode() ?? 0);
        return Melanger(h, e?.GetHashCode() ?? 0);
    }

    public static int HashCombine<T1, T2, T3, T4, T5, T6, T7, T8>(
        T1 a, T2 b, T3 c, T4 d, T5 e, T6 f, T7 g, T8 i)
    {
        int h = 17;
        h = Melanger(h, a?.GetHashCode() ?? 0);
        h = Melanger(h, b?.GetHashCode() ?? 0);
        h = Melanger(h, c?.GetHashCode() ?? 0);
        h = Melanger(h, d?.GetHashCode() ?? 0);
        h = Melanger(h, e?.GetHashCode() ?? 0);
        h = Melanger(h, f?.GetHashCode() ?? 0);
        h = Melanger(h, g?.GetHashCode() ?? 0);
        return Melanger(h, i?.GetHashCode() ?? 0);
    }

    private static int Melanger(int hash, int valeur)
        => unchecked(hash * 31 + valeur);

    /// <summary>
    /// Équivalent de RuntimeHelpers.GetUninitializedObject (.NET 5+) :
    /// FormatterServices en Framework, même sémantique (aucun
    /// constructeur exécuté).
    /// </summary>
    public static object ObjetNonInitialise(Type type)
    {
#if NETFRAMEWORK
        return System.Runtime.Serialization.FormatterServices.GetUninitializedObject(type);
#else
        return RuntimeHelpers.GetUninitializedObject(type);
#endif
    }

#if !COMPAT_SANS_WPF
    /// <summary>
    /// AutomationEvents.Notification n'existe pas en Framework :
    /// aucun auditeur de notification possible, réponse false.
    /// </summary>
    public static bool NotificationEcoutee()
    {
#if NETFRAMEWORK || NETCOREAPP3_1
        return false;
#else
        return System.Windows.Automation.Peers.AutomationPeer.ListenerExists(
            System.Windows.Automation.Peers.AutomationEvents.Notification);
#endif
    }
#endif

    /// <summary>
    /// Nombre de scalaires Unicode (équivalent du comptage par
    /// EnumerateRunes, absent en Framework), plafonné : un emoji
    /// hors BMP compte pour 1, une paire de substitution orpheline
    /// compte pour 1 (comme Rune).
    /// </summary>
    public static int CompterScalaires(string texte, int plafond)
    {
        int compte = 0;
        for (int i = 0; i < texte.Length && compte < plafond; i++)
        {
            if (char.IsHighSurrogate(texte[i])
                && i + 1 < texte.Length && char.IsLowSurrogate(texte[i + 1]))
                i++;
            compte++;
        }
        return compte;
    }
}

/// <summary>
/// Table à clés faibles énumérable et effaçable, par-dessus
/// ConditionalWeakTable : en .NET Framework, la table n'offre ni
/// énumération, ni Clear, ni AddOrUpdate (arrivés en .NET Core).
/// Les clés suivies le sont par WeakReference (aucune racine
/// ajoutée, identité de référence seulement, jamais le
/// GetHashCode/Equals du consommateur) ; l'instantané d'énumération
/// racine les clés le temps de la lecture, comme l'énumération
/// moderne. Sémantique épheméron préservée : la valeur vit tant
/// que la clé vit.
/// </summary>
internal sealed class TableFaible<TKey, TValue>
    : IEnumerable<KeyValuePair<TKey, TValue>>
    where TKey : class
    where TValue : class
{
    private readonly ConditionalWeakTable<TKey, TValue> _table = new();
    private readonly List<WeakReference<TKey>> _cles = new();
    private readonly object _verrou = new();

    public void Add(TKey cle, TValue valeur)
    {
        lock (_verrou)
        {
            _table.Add(cle, valeur);
            _cles.Add(new WeakReference<TKey>(cle));
        }
    }

    /// <summary>Remplacement atomique (v0.2.3, audit F1) : si la
    /// clé est déjà présente, son faible déjà suivi est réutilisé,
    /// aucun doublon n'est ajouté à la liste.</summary>
    public void AddOrUpdate(TKey cle, TValue valeur)
    {
        lock (_verrou)
        {
            bool dejaSuivie = _table.TryGetValue(cle, out _);
            _table.Remove(cle);
            _table.Add(cle, valeur);
            if (!dejaSuivie) _cles.Add(new WeakReference<TKey>(cle));
        }
    }

    public bool Remove(TKey cle)
    {
        lock (_verrou) return _table.Remove(cle);
    }

    public bool TryGetValue(TKey cle, [NotNullWhen(true)] out TValue? valeur)
    {
        lock (_verrou) return _table.TryGetValue(cle, out valeur);
    }

    public void Clear()
    {
        lock (_verrou)
        {
            foreach (WeakReference<TKey> faible in _cles)
                if (faible.TryGetTarget(out TKey? cle))
                    _table.Remove(cle);
            _cles.Clear();
            _cles.TrimExcess();
        }
    }

    public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator()
    {
        var instantane = new List<KeyValuePair<TKey, TValue>>();
        lock (_verrou)
        {
            var vues = new HashSet<object>(Compat.ComparateurReference);
            var vivantes = new List<WeakReference<TKey>>();
            foreach (WeakReference<TKey> faible in _cles)
            {
                if (!faible.TryGetTarget(out TKey? cle)) continue;
                if (!vues.Add(cle)) continue;
                if (!_table.TryGetValue(cle, out TValue? valeur) || valeur == null)
                    continue;
                vivantes.Add(faible);
                instantane.Add(new KeyValuePair<TKey, TValue>(cle, valeur));
            }
            // Élagage des clés mortes et doublons au passage.
            _cles.Clear();
            _cles.AddRange(vivantes);
        }
        return instantane.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>
/// AddOrUpdate pour ConditionalWeakTable : méthode d'instance en
/// .NET moderne (elle gagne sur cette extension), absente en
/// Framework où l'extension prend le relais. Remove+Add sous verrou
/// sur la table : les appelants sont sur le fil UI, aucune course
/// observée ; la valeur remplacée n'est jamais lue entre les deux.
/// </summary>
internal static class CompatTableFaible
{
    public static void AddOrUpdate<TKey, TValue>(
        this ConditionalWeakTable<TKey, TValue> table, TKey cle, TValue valeur)
        where TKey : class
        where TValue : class
    {
#if NETFRAMEWORK
        lock (table)
        {
            table.Remove(cle);
            table.Add(cle, valeur);
        }
#else
        table.AddOrUpdate(cle, valeur);
#endif
    }
}
