namespace StressTest.Services;

/// <summary>
/// Marqueur de push du journal (demande Samuel, 2026-12-09) :
/// chaque journal StressTest porte en première ligne le numéro du
/// push dont il vient, pour identifier directement l'origine d'un
/// journal sans croiser les hashes. CONTRAT : tout push qui touche
/// le repo incrémente <see cref="PushCourant"/> au numéro du push
/// avant de partir — un seul endroit, cette constante.
/// </summary>
internal static class MarqueurPush
{
    /// <summary>Numéro du push courant (incrémenté à chaque push).</summary>
    internal const int PushCourant = 225;

    /// <summary>Ligne d'en-tête journalisée en tête de chaque journal (format stable, grep-able).</summary>
    internal static string Ligne => $"=== Push {PushCourant} · journal StressTest ===";
}
