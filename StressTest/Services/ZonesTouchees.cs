namespace StressTest.Services;

/// <summary>
/// Déclaration des zones touchées par le lot courant, sur le modèle
/// de MarqueurPush : un seul endroit, mis à jour à chaque lot avant
/// le push. La section « À regarder » (ARegarder) unionne ces zones
/// avec les pas-OK de l'historique local et les signes.
///
/// CONTRAT : tout push qui touche des scénarios, des contrôles ou
/// des familles met à jour <see cref="Declarations"/> et
/// <see cref="PushVise"/> au numéro du push qui part. Si PushVise
/// diffère du push courant (MarqueurPush.PushCourant), les zones
/// sont périmées : le ViewModel journalise un avertissement explicite
/// au démarrage interactif, la section reste composée telle quelle
/// (jamais un retrait silencieux).
///
/// Grammaire (ARegarder.ParserZones) : famille:SEC,
/// controle:ComboBoxCustom, groupe:Accessibilité, id:VAL-57.
/// </summary>
internal static class ZonesTouchees
{
    /// <summary>
    /// Push visé par la déclaration ci-dessous : lot combiné 265
    /// (v0.1.67), section « À regarder » + correction SEC-39 +
    /// synthèse comptable UIA-13, journal local Samuel
    /// 2026-12-13 18 h 17.
    /// </summary>
    internal const int PushVise = 265;

    /// <summary>
    /// Zones du lot combiné 265 : familles UIA, SEC et VALSTATE
    /// touchées par le lot, plus les 9 IDs pas-OK du journal local
    /// 2026-12-13 18 h 17 (Lent 6, Anomalie 3 : VALSTATE-03,
    /// MAX-04, VAL-08, UIA-13, UIA-14, SEC-39, PERF-09, STY-15,
    /// VAL-57). Union avec les 9 pas-OK : 81/440 (familles 76 +
    /// MAX-04, VAL-08, VAL-57, PERF-09, STY-15 hors familles).
    /// </summary>
    internal static readonly IReadOnlyList<string> Declarations = new[]
    {
        "famille:UIA",
        "famille:SEC",
        "famille:VALSTATE",
        "id:VALSTATE-03",
        "id:SEC-39",
        "id:UIA-13",
        "id:UIA-14",
        "id:MAX-04",
        "id:VAL-08",
        "id:VAL-57",
        "id:PERF-09",
        "id:STY-15",
    };

    /// <summary>
    /// Vrai si la déclaration ne vise pas le push courant : zones
    /// périmées, avertissement journalisé par le ViewModel.
    /// </summary>
    internal static bool EstPerimee(int pushCourant) => PushVise != pushCourant;
}
