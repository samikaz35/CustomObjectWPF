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
    /// Push visé par la déclaration ci-dessous : aligné sur
    /// MarqueurPush.PushCourant (282) pour que la section ne
    /// soit pas journalisée « périmée » au démarrage. Le
    /// numéro de push n'a pas été incrémenté par les lots
    /// depuis le push 284 (2026-12-16) : renuméroter
    /// l'historique n'est pas le rôle de ce lot, le marqueur
    /// reste tel quel et l'écart est signalé à Samuel.
    /// </summary>
    internal const int PushVise = 282;

    /// <summary>
    /// Zones du 2026-12-18 (v0.1.88 -> v0.2.0, demande
    /// Samuel avant son run local) : tout ce qui a été
    /// demandé et touché aujourd'hui, resserré aux preuves.
    /// famille:ANIM = moteur + signatures 31 contrôles +
    /// vague ThemeManager (ANIM-01..31, nouveaux v0.2.0) ;
    /// famille:VALSTATE = contrat Expander v0.1.89
    /// (VALSTATE-01 famille Height fixe +
    /// ShowPasswordStrength, VALSTATE-06 Normal sans
    /// message v0.1.88, VALSTATE-12 Height fixe) ;
    /// id:TPL-04 = Circular alignement v0.1.89 + fluidité
    /// IsIndeterminate v0.1.90 ; id:PERF-12 = Circular
    /// indéterminées x75 (adjacent fluidité) ;
    /// id:THM-01 = thèmes/ThemeManager (adjacent vague) ;
    /// pas-OK récents : id:PERF-09 (Lent CI 380, segment
    /// texte), id:MAX-09 (Anomalie CI 367, collage 500k),
    /// id:DAT-05 et id:STY-02 (Lent CI 365) ; connus
    /// locaux : id:MAX-04 et id:VAL-57 (Lent/Anomalie
    /// locaux documentés, décision Samuel en attente —
    /// inclus nommés : s'ils ressortent Lent chez lui, le
    /// verdict « essentiels OK » est inatteignable par eux
    /// seuls, ce sont des connus, pas une régression du
    /// lot). 11 déclarations, 55 scénarios par les zones
    /// seules ; l'union ajoute les pas-OK et signes de
    /// l'historique local de Samuel. Le reste v0.1.88
    /// (visuel/exemples) est couvert par le rapport
    /// visuel, déjà validé au rapport v0.1.89 sauf le
    /// laggy IsIndeterminate (TPL-04 ci-dessus).
    /// </summary>
    internal static readonly IReadOnlyList<string> Declarations = new[]
    {
        "famille:ANIM",
        "famille:VALSTATE",
        "id:TPL-04",
        "id:PERF-12",
        "id:THM-01",
        "id:PERF-09",
        "id:MAX-09",
        "id:MAX-04",
        "id:VAL-57",
        "id:DAT-05",
        "id:STY-02",
    };

    /// <summary>
    /// Vrai si la déclaration ne vise pas le push courant : zones
    /// périmées, avertissement journalisé par le ViewModel.
    /// </summary>
    internal static bool EstPerimee(int pushCourant) => PushVise != pushCourant;
}
