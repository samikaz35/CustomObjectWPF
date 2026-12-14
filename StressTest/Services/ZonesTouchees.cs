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
    /// Push visé par la déclaration ci-dessous : lot 272
    /// (v0.1.74), nettoyage journal-seul des pièges ayant
    /// livré leur preuve au partiel 2026-12-14 11 h 22
    /// + témoin librairie bénin UIA-20.
    /// </summary>
    internal const int PushVise = 272;

    /// <summary>
    /// Zones du lot 272 : id: seulement, resserrées aux
    /// scénarios touchés (nettoyages/étiquettes/témoin
    /// bénin) — UIA-12/13/14/19/20, MAX-04, SEC-23,
    /// SEC-39, STY-08/10/11/15 (12 déclarations). Union
    /// avec les pas-OK de l'historique (MAX-04, SEC-39,
    /// STY-15, VAL-57 au partiel 11 h 22) et les signes :
    /// composition prédite ~15 scénarios, ~8 min.
    /// </summary>
    internal static readonly IReadOnlyList<string> Declarations = new[]
    {
        "id:UIA-12",
        "id:UIA-13",
        "id:UIA-14",
        "id:UIA-19",
        "id:UIA-20",
        "id:MAX-04",
        "id:SEC-23",
        "id:SEC-39",
        "id:STY-08",
        "id:STY-10",
        "id:STY-11",
        "id:STY-15",
    };

    /// <summary>
    /// Vrai si la déclaration ne vise pas le push courant : zones
    /// périmées, avertissement journalisé par le ViewModel.
    /// </summary>
    internal static bool EstPerimee(int pushCourant) => PushVise != pushCourant;
}
