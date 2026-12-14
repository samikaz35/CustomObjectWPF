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
    /// Push visé par la déclaration ci-dessous : lot 267
    /// (v0.1.69), UIA-13/14 abonnements jugés en thread de
    /// fond awaité + discriminant quantum v2 + nettoyage
    /// pièges journal-seul MAX-04/UIA-13, partiel local
    /// Samuel 2026-12-13 21 h 40.
    /// </summary>
    internal const int PushVise = 267;

    /// <summary>
    /// Zones du lot 267 : famille UIA touchée (levier fond
    /// UIA-13/14, discriminant v2, nettoyage NATIF/POMPE1),
    /// plus les 6 IDs pas-OK restants du partiel local
    /// 2026-12-13 21 h 40 (Lent 5 : UIA-13, UIA-14, SEC-39,
    /// VAL-57, STY-15 ; Anomalie 1 : MAX-04). VALSTATE-03
    /// et VAL-08, rentrés OK au partiel 21 h 40, sont
    /// retirés (fermeture VALSTATE-03 = run complet à sa
    /// position réelle, pas le partiel) ; famille VALSTATE
    /// non touchée ce lot, non ré-élargie. Les IDs
    /// SEC-39/MAX-04/VAL-57/STY-15 couvrent les planchers
    /// documentés et le nettoyage MAX-04 sans ré-élargir
    /// aux familles entières.
    /// </summary>
    internal static readonly IReadOnlyList<string> Declarations = new[]
    {
        "famille:UIA",
        "id:UIA-13",
        "id:UIA-14",
        "id:SEC-39",
        "id:MAX-04",
        "id:VAL-57",
        "id:STY-15",
    };

    /// <summary>
    /// Vrai si la déclaration ne vise pas le push courant : zones
    /// périmées, avertissement journalisé par le ViewModel.
    /// </summary>
    internal static bool EstPerimee(int pushCourant) => PushVise != pushCourant;
}
