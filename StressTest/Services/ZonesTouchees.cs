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
    /// Zones du 2027-01-01 (v0.2.11 méga audit sécurité, lots A+B+CD+E :
    /// SEC-41..65 nouveaux — A mot de passe révélé 41..50,
    /// B DoS formats/RTF/DragOver/Markdown/StyledText/MinWidth/police 51..57,
    /// CD thèmes/threading/fuites/UIA 58..65, dénominateur 549) sur la base des zones
    /// du 2026-12-30 (v0.2.10 rapport v0.2.9 Samuel : SearchBox scroll mort page ouverte, suppression ouverture auto apres masquage + filet molette hors Popup, VIE-19 + VIE-20 nouveaux, denominateur 524) sur la base du 2026-12-29 (v0.2.9 rapport v0.2.8 Samuel : Pagination largeur naturelle/curseur, dropdown page cachee, DSG-02 + VIE-18 nouveaux, denominateur 522) sur la base du 2026-12-23 (v0.2.8 equipe A, rapport v0.2.7
    /// Samuel : Ring suit le bouton survol/clic, AnimatedText
    /// X reel du champ, CursorSpotlight bordure reduite au
    /// clic, RippleOut centre en pleine action, TiltShine
    /// shine suivant carte+souris, ANIM-72..76 nouveaux,
    /// denominateur 520 integration equipes A+B) sur la
    /// base du 2026-12-22 (v0.2.7 equipe A, rapport v0.2.6
    /// Samuel + reponses : Ripple/Ring contour defaut +
    /// AnimationFillBrush opt-in, geometrie transformee,
    /// Glow carre exemple C retire, Magnetic clic suivant
    /// le visuel, LiquidWave/TiltShine clip, symetrie pixel
    /// ProgressBar/Circular, AnimatedText TextBox aligne,
    /// ANIM-67..71 nouveaux, denominateur 513) sur la base
    /// du 2026-12-22 (v0.2.6, rapport v0.2.5 Samuel :
    /// Brighten/Ripple visibles, Focus Glow/Ring tenus,
    /// PopupUnfold réouvertures, HoverBackground thème
    /// famille, CursorSpotlight coins, ANIM-63..66 nouveaux,
    /// dénominateur 508) sur la base du 2026-12-21 (v0.2.5 : AnimationBrush,
    /// MagneticProximity/MagneticDistance, CornerRadius
    /// suivi, CursorSpotlight Card/sans BorderBrush,
    /// PopupUnfold vertical, FieldFocus anneau seul,
    /// ANIM-55..62 nouveaux, dénominateur 504) sur la
    /// base du 2026-12-20 (v0.2.4 : AnimatedText/
    /// AnimatedNumber/AnimatedTextDuration/Magnetic/
    /// CursorSpotlight, ANIM-49..54 nouveaux, catalogue 38)
    /// sur la base du 2026-12-19 (v0.2.1 -> v0.2.2, rapport
    /// v0.2.1 Samuel + journal local, « on corrige le plus
    /// possible ») :
    /// famille:ANIM = moteur + signatures 31 contrôles +
    /// vague ThemeManager (ANIM-01..62, ANIM-37..48 nouveaux
    /// v0.2.2 : halo dans la boîte, LiquidWave/CometTrail
    /// suivis, tenus simultanés, ScrollViewer/Divider,
    /// Entrance visible, Tilt, CheckDraw, PopupUnfold,
    /// PillSlide/TagPop, RippleOut, contrôles lot B) ;
    /// id:STY-15 = Lent connu documenté (journal local
    /// 2026-12-19, signature dans les bornes) ;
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
    /// id:DAT-05 et id:STY-02 (Lent CI 365) ; journal local
    /// 2026-12-18 : id:SEC-39 (Gel auditeurs), id:UIA-19,
    /// id:DLY-06, id:SEC-25, id:TPL-04 (déjà), id:VAL-08,
    /// id:VALSTATE-03, id:VIE-15, id:L5F-04, id:PERF-02
    /// (famille auditeurs/discriminants harnais) ; connus
    /// locaux : id:MAX-04 et id:VAL-57 (Lent/Anomalie
    /// locaux documentés, décision Samuel en attente —
    /// inclus nommés : s'ils ressortent Lent chez lui, le
    /// verdict « essentiels OK » est inatteignable par eux
    /// seuls, ce sont des connus, pas une régression du
    /// lot). L'union ajoute les pas-OK et signes de
    /// l'historique local de Samuel. Le reste v0.1.88
    /// (visuel/exemples) est couvert par le rapport
    /// visuel, déjà validé au rapport v0.1.89 sauf le
    /// laggy IsIndeterminate (TPL-04 ci-dessus).
    /// </summary>
    internal static readonly IReadOnlyList<string> Declarations = new[]
    {
        "id:SEC-41",
        "id:SEC-42",
        "id:SEC-43",
        "id:SEC-44",
        "id:SEC-45",
        "id:SEC-46",
        "id:SEC-47",
        "id:SEC-48",
        "id:SEC-49",
        "id:SEC-50",
        "id:SEC-51",
        "id:SEC-52",
        "id:SEC-53",
        "id:SEC-54",
        "id:SEC-55",
        "id:SEC-56",
        "id:SEC-57",
        "id:SEC-58",
        "id:SEC-59",
        "id:SEC-60",
        "id:SEC-61",
        "id:SEC-62",
        "id:SEC-63",
        "id:SEC-64",
        "id:SEC-65",
        "famille:ANIM",
        "id:ANIM-55",
        "id:ANIM-56",
        "id:ANIM-57",
        "id:ANIM-58",
        "id:ANIM-59",
        "id:ANIM-60",
        "id:ANIM-61",
        "id:ANIM-62",
        "id:ANIM-63",
        "id:ANIM-64",
        "id:ANIM-65",
        "id:ANIM-66",
        "id:ANIM-67",
        "id:ANIM-68",
        "id:ANIM-69",
        "id:ANIM-70",
        "id:ANIM-71",
        "id:ANIM-72",
        "id:ANIM-73",
        "id:ANIM-74",
        "id:ANIM-75",
        "id:ANIM-76",
        "id:ANIM-77",
        "id:ANIM-78",
        "id:DSG-02",
        "id:VIE-18",
        "id:VIE-19",
        "id:VIE-20",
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
        "id:SEC-39",
        "id:UIA-19",
        "id:DLY-06",
        "id:SEC-25",
        "id:VAL-08",
        "id:VALSTATE-03",
        "id:VIE-15",
        "id:L5F-04",
        "id:PERF-02",
        "id:STY-15",
    };

    /// <summary>
    /// Vrai si la déclaration ne vise pas le push courant : zones
    /// périmées, avertissement journalisé par le ViewModel.
    /// </summary>
    internal static bool EstPerimee(int pushCourant) => PushVise != pushCourant;
}
