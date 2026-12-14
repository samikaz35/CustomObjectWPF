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
    /// Push visé par la déclaration ci-dessous : lot 266
    /// (v0.1.68), VALSTATE-03 attente bornée HelpText +
    /// discriminant PIEGE-QUANTUM-UIA UIA-14 + nettoyage
    /// pièges journal-seul prouvés, partiel local Samuel
    /// 2026-12-13 20 h 27.
    /// </summary>
    internal const int PushVise = 266;

    /// <summary>
    /// Zones du lot 266 : familles UIA et VALSTATE touchées
    /// (attente VALSTATE-03, discriminant UIA-14, lectures
    /// PIEGE-POSITION), plus les 8 IDs pas-OK restants du
    /// partiel local 2026-12-13 20 h 27 (Lent 5 : UIA-13,
    /// UIA-14, SEC-39, VAL-57, STY-15 ; Anomalie 3 :
    /// VALSTATE-03, MAX-04, VAL-08 ; PERF-09 repassé OK,
    /// retiré). Les IDs SEC-39/MAX-04/VAL-08/VAL-57/STY-15
    /// couvrent le nettoyage des pièges journal-seul sans
    /// ré-élargir aux familles entières.
    /// </summary>
    internal static readonly IReadOnlyList<string> Declarations = new[]
    {
        "famille:UIA",
        "famille:VALSTATE",
        "id:VALSTATE-03",
        "id:UIA-13",
        "id:UIA-14",
        "id:SEC-39",
        "id:MAX-04",
        "id:VAL-08",
        "id:VAL-57",
        "id:STY-15",
    };

    /// <summary>
    /// Vrai si la déclaration ne vise pas le push courant : zones
    /// périmées, avertissement journalisé par le ViewModel.
    /// </summary>
    internal static bool EstPerimee(int pushCourant) => PushVise != pushCourant;
}
