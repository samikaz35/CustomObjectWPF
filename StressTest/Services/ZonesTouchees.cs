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
    /// Push visé par la déclaration ci-dessous : lot 268
    /// (v0.1.70), journal-seul MAX-04/UIA-20/SEC-39
    /// (réouvertures écrites déclenchées au partiel
    /// local Samuel 2026-12-14 06 h 18), aucun verdict
    /// touché.
    /// </summary>
    internal const int PushVise = 268;

    /// <summary>
    /// Zones du lot 268 : familles UIA/MAX/SEC touchées
    /// (témoins/discriminants journal-seul UIA-20,
    /// MAX-04, SEC-39), plus les IDs concernés et les
    /// planchers pas-OK du partiel 2026-12-14 06 h 18
    /// (UIA-20, MAX-04, SEC-39, STY-15, VAL-57) pour
    /// que le prochain partiel « À regarder » les
    /// reprenne tous, union pas-OK + signes.
    /// </summary>
    internal static readonly IReadOnlyList<string> Declarations = new[]
    {
        "famille:UIA",
        "famille:MAX",
        "famille:SEC",
        "id:UIA-20",
        "id:MAX-04",
        "id:SEC-39",
        "id:STY-15",
        "id:VAL-57",
    };

    /// <summary>
    /// Vrai si la déclaration ne vise pas le push courant : zones
    /// périmées, avertissement journalisé par le ViewModel.
    /// </summary>
    internal static bool EstPerimee(int pushCourant) => PushVise != pushCourant;
}
