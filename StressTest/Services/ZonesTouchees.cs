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
    /// Push visé par la déclaration ci-dessous : lot 276
    /// (v0.1.78), vitrine complétée + coquille dropdown
    /// (aucun mécanisme librairie touché) ; zones
    /// resserrées aux preuves des nouveautés montrées
    /// (STY-15 grand tableau, UIA-21 exposition).
    /// </summary>
    internal const int PushVise = 278;

    /// <summary>
    /// Zones du lot 273 : id: seulement, resserrées aux
    /// 4 pas-OK du partiel 2026-12-14 12 h 06 (MAX-04,
    /// SEC-39, STY-15, VAL-57) + UIA-20 touché
    /// (5 déclarations). Union avec les pas-OK de
    /// l'historique (les mêmes 4) et les signes
    /// existants : composition prédite ~7 scénarios
    /// (5 zones + signes MAX-09/STY-06 au partiel
    /// 12 h 06), durée dominée par MAX-04/STY-15/SEC-39.
    /// Lot 274 pièce B (exposition ComboBox opt-in,
    /// décision Samuel 2026-12-14) : + id:UIA-21 (nouveau
    /// scénario de preuve, dénominateur 440 -> 441) ;
    /// id:SEC-39 gardé (jugé sur le défaut inchangé).
    /// PushVise à poser au push du lot 274 par le
    /// coordinateur (version/push hors pièce B).
    /// </summary>
    internal static readonly IReadOnlyList<string> Declarations = new[]
    {
        "controle:ComboBoxCustom",
        "controle:ListBoxCustom",
        "controle:AutoCompleteBoxCustom",
        "controle:SearchBoxCustom",
        "controle:TabControlCustom",
        "controle:SegmentedControlCustom",
        "controle:DatePickerCustom",
        "controle:TimePickerCustom",
        "controle:ColorPickerCustom",
    };

    /// <summary>
    /// Vrai si la déclaration ne vise pas le push courant : zones
    /// périmées, avertissement journalisé par le ViewModel.
    /// </summary>
    internal static bool EstPerimee(int pushCourant) => PushVise != pushCourant;
}
