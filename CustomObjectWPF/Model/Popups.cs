// CustomObjectWPF — Popups — suivi et ancrage des popups partagés

using Microsoft.Win32;
using System.Collections.Concurrent;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Controls = System.Windows.Controls;
using Media = System.Windows.Media;
using WPF = System.Windows;

namespace CustomObjectWPF.Model;

/// <summary>
/// Suivi de cible partagé des popups :
/// l'extraction du mécanisme SuivreCible + garde VIE-02 +
/// fermeture au déchargement, recopié dans sept contrôles
/// (AutoComplete, ColorPicker, ComboBox, SearchBox, TimePicker,
/// DatePicker, Toast). Un Popup ne suit pas son champ quand la
/// page défile (c'est une fenêtre à part) : tant qu'il est
/// ouvert, LayoutUpdated surveille la position écran du contrôle
/// et force le repositionnement (décalage +1/-1 px, sans
/// clignotement). Garde VIE-02 : sans PresentationSource
/// (contrôle déconnecté de l'arbre, retrait du parent en cours),
/// PointToScreen lèverait — on ne démarre pas le suivi et on
/// laisse passer le LayoutUpdated ; au Unloaded, on désabonne et
/// on ferme proprement via le callback du contrôle (IsDropDownOpen
/// à faux : l'événement de fermeture part comme une fermeture
/// normale, pas de popup orphelin).
///
/// Variantes, sans changement de comportement :
/// - Popup suivi (AutoComplete, ColorPicker, ComboBox,
///   SearchBox, TimePicker) : constructeur (owner, getPopup,
///   fermer). Les effets de bord d'ouverture/fermeture propres
///   à chaque contrôle (focus, surlignage, filtre, hex) restent
///   dans leurs handlers Opened/Closed, dans le même ordre
///   qu'avant : DemarrerSuivi/ArreterSuivi remplacent seulement
///   le bloc garde + abonnement.
/// - Fermeture seule (DatePicker) : suivrePosition = false. Ce
///   contrôle n'a jamais eu de suivi LayoutUpdated (voir son
///   commentaire v58) ; le helper ne fait que fermer au Unloaded.
/// - Hôte suivi (Toast) : constructeur (owner, repositionner,
///   suiviAutorise, auDechargement). Pas de Popup : le toast se
///   déplace par RenderTransform vers le coin de son hôte ; le
///   helper tient l'abonnement LayoutUpdated et appelle le
///   repositionnement du contrôle (qui garde ses gardes
///   PresentationSource/try-catch). DemarrerSuivi repositionne
///   tout de suite, comme le faisait DemarrerSuiviHote.
/// </summary>
internal sealed class PopupFollowHelper
{
    private readonly FrameworkElement _owner;
    private readonly Func<Popup?>? _getPopup;
    private readonly Action? _fermerAuDechargement;
    // Fermeture specifique au masquage (v0.2.10, SearchBox/
    // AutoComplete) : distincte du dechargement, elle arme la
    // suppression d'ouverture automatique apres reaffichage.
    private readonly Action? _auMasquage;
    private readonly Action? _repositionner;
    private readonly Func<bool>? _suiviAutorise;
    private readonly bool _suivrePosition;
    private Point _dernierePosition;
    // Taille du propriétaire capturée avec la position : un
    // changement de taille à position constante (hauteur du
    // champ qui grandit pendant que la liste est ouverte) doit
    // aussi repositionner le Popup — avant, seul le coin
    // haut-gauche était surveillé et le Popup restait à
    // l'ancienne hauteur, par-dessus le champ grandi.
    private Size _derniereTaille;
    // Écart écran entre le contenu du Popup et le propriétaire,
    // capturé à l'ouverture EN DIP : la position attendue du
    // Popup = position du propriétaire + cet écart converti à
    // l'échelle courante. Capturé en pixels physiques, l'écart
    // devenait faux après un déplacement de fenêtre vers un
    // écran à DPI différent (popup ouverte) : la correction
    // ramenait le popup à l'ancien écart physique, décalé de la
    // différence d'échelle (ex. écart 34 px à 100 % relu comme
    // 34 px à 200 % au lieu de 68). La correction itérative
    // (SuivreCible) ramène l'écart réel à l'écart capturé, quel
    // que soit le comportement de repositionnement du Popup (le
    // simple décalage +1/-1 ne déplaçait que partiellement,
    // L2A-05 : +30/+20 pour +60/+40).
    private Vector _ecartPopup;
    private bool _ecartCapture;
    // Décalages du Popup au moment de la capture de l'écart
    // (DPI-01, journal 226) : le placement natif est linéaire
    // en HorizontalOffset/VerticalOffset à base constante
    // (reel non contraint = propriétaire + écart capturé +
    // (offset - offset capturé) converti en px), donc l'offset
    // qui donne reel = attendu est exactement l'offset
    // capturé. Au bord de la zone de travail, la correction
    // itérative par l'erreur ne déplace pas le réel tant que
    // l'offset reste au-delà du seuil de contrainte (journal
    // 226 : erreur figée à -17, offsets 150/133/116, reel
    // épinglé à 744 = bord droit - largeur) : le retour
    // direct à l'offset capturé converge en une écriture,
    // revérifiée par la chaîne comme toute correction.
    private double _offsetCaptureX = double.NaN;
    private double _offsetCaptureY = double.NaN;
    // Anti-dérive (gel L5F-04, angle popup) : dernière
    // correction posée (attendu/réel). Un Popup coincé par le
    // nudge d'écran ne bouge pas malgré la correction :
    // sans cette garde, chaque LayoutUpdated ré-ajoutait la
    // même erreur aux offsets, qui dérivaient sans borne.
    private Point _dernierAttendu;
    private Point _dernierReel;
    private bool _correctionPosee;
    // Coalescence des revérifications Background : une seule
    // en attente à la fois (chaque LayoutUpdated en fileait
    // une ; sous layout répété, la file grossissait sans
    // borne alors que la revérification relit l'état courant).
    private bool _reverificationPlanifiee;
    // Chaîne de revérification bornée (DPI-01) : la
    // complétion native du repositionnement peut arriver
    // après la revérification unique ; le propriétaire
    // immobile, plus aucune correction ne partait et le
    // résidu restait figé. La chaîne revérifie à
    // Background jusqu'à convergence, bornée à 12
    // itérations par déplacement (réarmée à chaque
    // déplacement/redimensionnement).
    private int _chaineRestante;
    private bool _correctionEnAttente;
    // Échéance de la chaîne : les attentes de complétion native
    // ne consomment plus le budget d'écritures — elles
    // revérifient par minuteur (30 ms) jusqu'à l'échéance,
    // réarmée par tout progrès mesuré. Avant, 12 itérations
    // Background se consommaient en ~10 ms pendant que le Popup
    // n'avait pas encore bougé, et le résidu restait figé.
    private long _chaineEcheanceMs;
    private double _derniereErreurNorme = double.NaN;
    private System.Windows.Threading.DispatcherTimer? _minuteurAttente;
    // Garde anti-boucle dure (gel L5F-04 round 3) : le suivi
    // écrit des offsets depuis LayoutUpdated, qui part après
    // CHAQUE passe de layout du Dispatcher (UIElement.cs:344,
    // abonnement global). Si la géométrie du propriétaire
    // oscille d'un pixel entre passes (arrondis DIP/appareil
    // des deux fenêtres popup emboîtées), chaque passe
    // réécrit un offset, le Popup se repositionne, le layout
    // repart : boucle auto-entretenue à 153 itérations par
    // passe. La garde borne les écritures : plus de 6
    // actions (nudge ou correction) en 2 s à géométrie quasi
    // constante (déviation <= 4 px) gèlent le suivi jusqu'à
    // un vrai déplacement/redimensionnement (> 4 px) ou la
    // réouverture. Un défilement réel dévie vite de plus de
    // 4 px et ne gèle jamais.
    private int _actionsFenetre;
    // Attentes de complétion native sans mouvement du réel :
    // au-delà de 3, la complétion ne viendra pas d'elle-même
    // dans la fenêtre — escalade bornée (réécriture de l'erreur,
    // fenêtre d'actions réarmée) au lieu d'attendre l'échéance
    // avec un résidu figé.
    private int _attentesSansMouvement;
    // Garde de réentrance : CorrigerPosition force des
    // UpdateLayout, qui peuvent re-déclencher LayoutUpdated ->
    // SuivreCible -> CorrigerPosition. L'appel imbriqué rend la
    // main en attente native (le minuteur revérifiera) au lieu
    // de s'empiler.
    private bool _correctionEnCours;
    // Diagnostic journal-seulement (DPI-01) : dernier
    // état de la chaîne, lu par le scénario.
    internal static string DiagDernierEtat = "aucun";
    private long _fenetreDebutMs;
    private Point _positionFenetre;
    private Size _tailleFenetre;
    private bool _suiviGele;
    private Point _positionGel;
    private Size _tailleGel;
    private bool _suiviActif;
    private bool _attache;

    /// <summary>Mode Popup : suivi de position + fermeture au déchargement.</summary>
    internal PopupFollowHelper(
        FrameworkElement owner,
        Func<Popup?> getPopup,
        Action fermerAuDechargement,
        bool suivrePosition = true,
        Action? auMasquage = null)
    {
        _owner = owner;
        _getPopup = getPopup;
        _fermerAuDechargement = fermerAuDechargement;
        _suivrePosition = suivrePosition;
        _auMasquage = auMasquage;
    }

    /// <summary>Mode hôte (Toast) : repositionnement personnalisé sur LayoutUpdated.</summary>
    internal PopupFollowHelper(
        FrameworkElement owner,
        Action repositionner,
        Func<bool> suiviAutorise,
        Action auDechargement)
    {
        _owner = owner;
        _repositionner = repositionner;
        _suiviAutorise = suiviAutorise;
        _fermerAuDechargement = auDechargement;
        _suivrePosition = true;
    }

    /// <summary>Le suivi LayoutUpdated est-il actif ?</summary>
    internal bool SuiviActif => _suiviActif;

    /// <summary>
    /// Branche la fermeture au déchargement (une fois, depuis le
    /// constructeur du contrôle). Le helper vit aussi longtemps
    /// que le contrôle : rien à désabonner.
    /// </summary>
    internal void Attacher()
    {
        if (_attache) return;
        _attache = true;
        _owner.Unloaded += OnUnloaded;
        // Page cachee (Collapsed) != dechargee (rapport Samuel
        // 2026-12-29, page SearchBox vitrine impossible a
        // scroller) : un Popup StaysOpen=False ouvert survivait
        // au changement de page, capture souris comprise, et
        // confisquait la molette de toute la page au retour.
        // Fermer des que le proprietaire devient invisible,
        // pour toute la famille dropdown (mode Popup seulement).
        if (_getPopup != null)
            _owner.IsVisibleChanged += OnIsVisibleChanged;
    }

    /// <summary>
    /// Démarre le suivi (Popup ouvert / hôte à suivre). Mode
    /// Popup : garde VIE-02, capture de la position, abonnement
    /// unique (ré-ouvert sans fermeture : position recapturée,
    /// comme le -= / += d'avant). Mode hôte : abonnement puis
    /// repositionnement immédiat.
    /// </summary>
    internal void DemarrerSuivi()
    {
        if (!_suivrePosition) return;
        if (_repositionner != null)
        {
            if (_suiviActif) return;
            if (_suiviAutorise != null && !_suiviAutorise()) return;
            _suiviActif = true;
            _owner.LayoutUpdated += SuivreCible;
            _repositionner();
            return;
        }
        if (PresentationSource.FromVisual(_owner) == null) return;
        _dernierePosition = _owner.PointToScreen(new Point(0, 0));
        _derniereTaille = new Size(_owner.ActualWidth, _owner.ActualHeight);
        _ecartCapture = false;
        _offsetCaptureX = double.NaN;
        _offsetCaptureY = double.NaN;
        _correctionPosee = false;
        _chaineRestante = 0;
        _correctionEnAttente = false;
        _chaineEcheanceMs = 0;
        _derniereErreurNorme = double.NaN;
        _minuteurAttente?.Stop();
        _actionsFenetre = 0;
        _fenetreDebutMs = 0;
        _suiviGele = false;
        Popup? popup = _getPopup?.Invoke();
        if (popup?.Child is FrameworkElement contenu
            && PresentationSource.FromVisual(contenu) is PresentationSource sourcePopup)
        {
            _ecartPopup = EcartEnDip(
                contenu.PointToScreen(new Point(0, 0)) - _dernierePosition,
                sourcePopup);
            _offsetCaptureX = popup.HorizontalOffset;
            _offsetCaptureY = popup.VerticalOffset;
            _ecartCapture = true;
        }
        if (!_suiviActif)
        {
            _suiviActif = true;
            _owner.LayoutUpdated += SuivreCible;
        }
    }

    /// <summary>
    /// Arrête le suivi (Popup fermé / hôte abandonné). Retourne
    /// vrai si le suivi était actif. Idempotent.
    /// </summary>
    internal bool ArreterSuivi()
    {
        if (!_suiviActif) return false;
        _suiviActif = false;
        _correctionPosee = false;
        _chaineRestante = 0;
        _correctionEnAttente = false;
        _chaineEcheanceMs = 0;
        _derniereErreurNorme = double.NaN;
        _minuteurAttente?.Stop();
        _suiviGele = false;
        _owner.LayoutUpdated -= SuivreCible;
        return true;
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        ArreterSuivi();
        _fermerAuDechargement?.Invoke();
        LibererCapturePiegee();
    }

    private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (_owner.IsVisible) return;
        ArreterSuivi();
        // Masquage != dechargement (v0.2.10) : le callback
        // specifique (SearchBox/AutoComplete) arme la
        // suppression d'ouverture automatique — sans lui, la
        // restauration de focus au reaffichage rouvrait la
        // liste en fantome, Popup StaysOpen=False capture
        // comprise, parfois hors viewport : molette morte
        // partout sur la page (rapport Samuel v0.2.9).
        if (_auMasquage != null) _auMasquage();
        else _fermerAuDechargement?.Invoke();
        LibererCapturePiegee();
    }

    // Anti-piege capture (v0.2.10) : apres fermeture au
    // masquage/dechargement, si la capture souris est encore
    // tenue par le proprietaire, son sous-arbre, le contenu
    // du Popup ou son PopupRoot, la liberer — une capture
    // survivante route toute la molette au Popup invisible.
    // La capture d'un frere ou d'un tiers n'est jamais touchee.
    private void LibererCapturePiegee()
        => LibererCapturePiegee(_owner, _getPopup?.Invoke());

    private static void LibererCapturePiegee(FrameworkElement owner, Popup? popup)
    {
        if (Mouse.Captured is not DependencyObject capture) return;
        bool aNous = ReferenceEquals(capture, owner)
            || (capture is Visual visuelCapture && owner.IsAncestorOf(visuelCapture));
        if (!aNous && popup?.Child is DependencyObject contenu)
        {
            aNous = ReferenceEquals(capture, contenu)
                || (capture is Visual visuelContenu
                    && contenu is Visual racineContenu
                    && racineContenu.IsAncestorOf(visuelContenu))
                || (contenu is Visual visuelRacine
                    && ReferenceEquals(VisualTreeHelper.GetParent(visuelRacine), capture));
        }
        if (aNous) Mouse.Capture(null);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PointEcranNatif { public int X; public int Y; }

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out PointEcranNatif point);

    /// <summary>
    /// Filet anti-piege molette (v0.2.10, rapport Samuel
    /// v0.2.9 : page SearchBox scroll mort nulle part une fois
    /// la page ouverte). Liste de suggestions ouverte, le
    /// Popup StaysOpen=False capture la souris (SubTree) :
    /// molette sur la liste = source dans le contenu du
    /// Popup, molette sur le champ = source capturee
    /// (PopupRoot) mais curseur dans le rectangle du champ,
    /// molette ailleurs = source capturee et curseur hors
    /// des rectangles Popup + champ. Ce dernier cas fermait
    /// rien et ne defilait rien : la route mourait a la
    /// frontiere Popup (ScrollViewerCustom defere) et le
    /// relais du champ etait desactive liste ouverte.
    /// Ici : fermer la liste, liberer la capture, relayer
    /// la molette a l'ancetre defilable — jamais de scroll
    /// mort. Source dans la liste ou dans le champ (route
    /// normale sans capture, levees synthetiques des
    /// scenarios) : aucun effet, comportement actuel.
    /// Combo/Date/Time/Color (StaysOpen=True, capture SubTree
    /// tenue par le controle) ne passent pas ici : Date/Time/
    /// Color laissent deja la page defiler (aucun handler
    /// molette avaleur, le Popup suit), Combo avale en parite
    /// native ComboBox (VAL-63) — le filet y casserait la
    /// parite prouvee, sans piege equivalent (pas de
    /// reouverture automatique au focus).
    /// </summary>
    internal static bool TraiterMoletteHorsPopup(
        FrameworkElement owner, Popup? popup,
        MouseWheelEventArgs e, Action fermer)
    {
        if (e.Delta == 0) return false;
        if (e.OriginalSource is DependencyObject source)
        {
            if (popup?.Child is DependencyObject contenu
                && (ReferenceEquals(source, contenu)
                    || (source is Visual visuelListe
                        && contenu is Visual racineListe
                        && racineListe.IsAncestorOf(visuelListe))))
                return false;
            // Le Popup lui-meme vit dans l'arbre visuel du
            // champ (template) mais il n'est PAS le champ :
            // source Popup/PopupRoot = capture, le curseur
            // decide (CI 437 : curseur prouve hors champ+
            // popup, filet muet par cette classification).
            bool sourceCapture = ReferenceEquals(source, popup)
                || source.GetType().Name == "PopupRoot";
            if (!sourceCapture
                && (ReferenceEquals(source, owner)
                    || (source is Visual visuelSource && owner.IsAncestorOf(visuelSource))))
                return false;
        }
        // Source etrangere/capturee : le curseur decide.
        // Position curseur REELLE (Win32 + PointFromScreen) :
        // e.GetPosition sur source capturee PopupRoot peut
        // rendre un point hors champ alors que le curseur est
        // sur le champ (CI 438 : filet declenche a tort,
        // liste fermee + page defilee molette sur champ).
        // Repli e.GetPosition si Win32 echoue ; position
        // illisible : anti-piege d'abord, fermer + relayer.
        try
        {
            Point? curseurEcran = null;
            if (GetCursorPos(out PointEcranNatif reel))
                curseurEcran = new Point(reel.X, reel.Y);
            Point dansChamp = curseurEcran is Point ecran
                ? owner.PointFromScreen(ecran)
                : e.GetPosition(owner);
            if (dansChamp.X >= 0 && dansChamp.X <= owner.ActualWidth
                && dansChamp.Y >= 0 && dansChamp.Y <= owner.ActualHeight)
                return false;
            if (popup?.Child is FrameworkElement contenuPopup)
            {
                Point dansPopup = curseurEcran is Point ecranPopup
                    ? contenuPopup.PointFromScreen(ecranPopup)
                    : e.GetPosition(contenuPopup);
                if (dansPopup.X >= 0 && dansPopup.X <= contenuPopup.ActualWidth
                    && dansPopup.Y >= 0 && dansPopup.Y <= contenuPopup.ActualHeight)
                    return false;
            }
        }
        catch { /* position illisible : fermer + relayer */ }
        fermer();
        LibererCapturePiegee(owner, popup);
        if (!WheelScrollHelper.RelayerMoletteAncetre(owner, e))
            e.Handled = true;
        return true;
    }

    // Ramène le contenu du Popup à sa position attendue
    // (propriétaire + écart capturé à l'ouverture) en ajustant
    // les décalages de l'erreur mesurée, convertie en DIP via
    // l'échelle du Popup. Sans écart capturé (contenu pas encore
    // présenté à l'ouverture), repli sur le décalage +1/-1
    // historique qui force le repositionnement.
    // Garde anti-boucle dure : vrai si une écriture d'offset
    // est permise maintenant. Compte les actions dans une
    // fenêtre de 2 s ancrée sur la géométrie du propriétaire ;
    // une déviation de plus de 4 px (position ou taille)
    // réarme la fenêtre, donc un suivi légitime (défilement,
    // redimensionnement) n'est jamais gelé.
    private bool ActionAutorisee(Point position, Size taille)
    {
        static bool Devie(Point a, Size ta, Point b, Size tb)
            => Math.Abs(a.X - b.X) > 4 || Math.Abs(a.Y - b.Y) > 4
               || Math.Abs(ta.Width - tb.Width) > 4
               || Math.Abs(ta.Height - tb.Height) > 4;
        if (_suiviGele)
        {
            if (!Devie(position, taille, _positionGel, _tailleGel))
                return false;
            _suiviGele = false;
            _actionsFenetre = 0;
            _fenetreDebutMs = 0;
        }
        long maintenant = Compat.TickCount64;
        if (_fenetreDebutMs == 0 || maintenant - _fenetreDebutMs > 2000
            || Devie(position, taille, _positionFenetre, _tailleFenetre))
        {
            _fenetreDebutMs = maintenant;
            _positionFenetre = position;
            _tailleFenetre = taille;
            _actionsFenetre = 0;
        }
        _actionsFenetre++;
        if (_actionsFenetre > 6)
        {
            _suiviGele = true;
            _positionGel = position;
            _tailleGel = taille;
            Trace.TraceWarning(
                "PopupFollowHelper : suivi gelé (boucle layout/popup suspectée, "
                + "plus de 6 corrections en 2 s à géométrie quasi constante).");
            return false;
        }
        return true;
    }

    // Écart physique -> DIP à l'échelle de la source du popup :
    // même extraction d'échelle gardée que CorrigerPosition
    // (CompositionTarget peut être null sur une source en
    // déconnexion : repli 1).
    private static Vector EcartEnDip(Vector ecartPx, PresentationSource source)
    {
        Matrix versAppareil = source.CompositionTarget?.TransformToDevice ?? Matrix.Identity;
        return new Vector(
            BornesSecurite.EcartDip(ecartPx.X, versAppareil.M11),
            BornesSecurite.EcartDip(ecartPx.Y, versAppareil.M22));
    }

    // Vrai = chaîne à arrêter (convergé, erreur non finie,
    // suivi gelé, repli nudge appliqué) ; faux = correction
    // en attente de complétion native (correction écrite
    // ou popup pas encore bougé, anti-dérive conservée).
    private bool CorrigerPosition(Popup popup, Point positionProprietaire, out bool attenteNative)
    {
        attenteNative = false;
        if (_correctionEnCours)
        {
            attenteNative = true;
            return false;
        }
        _correctionEnCours = true;
        try
        {
            return CorrigerPositionInterne(popup, positionProprietaire, out attenteNative);
        }
        finally
        {
            _correctionEnCours = false;
        }
    }

    private bool CorrigerPositionInterne(Popup popup, Point positionProprietaire, out bool attenteNative)
    {
        attenteNative = false;
        // Stabilisation des layouts avant mesure : le reel lu par
        // PointToScreen et les bornes de placement natives peuvent
        // dater d'une passe de layout intermédiaire (le popup
        // appliquait 107 des 150 px, puis le réel restait figé à 43
        // px pendant que les offsets décroissaient). Forcer les
        // layouts propriétaire + popup + contenu avant de lire
        // attendu/réel : la correction vise des bornes stabilisées.
        try
        {
            _owner.UpdateLayout();
            popup.UpdateLayout();
            (popup.Child as FrameworkElement)?.UpdateLayout();
        }
        catch { /* Layout au mieux : la lecture ci-dessous reste gardée. */ }
        if (_ecartCapture && popup.Child is FrameworkElement contenu
            && PresentationSource.FromVisual(contenu) is PresentationSource source)
        {
            // Attendu recalculé à l'échelle courante : après un
            // changement de DPI, l'écart DIP capturé donne le bon
            // attendu physique, là où l'ancien écart physique décalait
            // le popup.
            Matrix versAppareilAttendu = source.CompositionTarget?.TransformToDevice ?? Matrix.Identity;
            Point attendu = new Point(
                BornesSecurite.AttenduPopupPx(positionProprietaire.X, _ecartPopup.X, versAppareilAttendu.M11),
                BornesSecurite.AttenduPopupPx(positionProprietaire.Y, _ecartPopup.Y, versAppareilAttendu.M22));
            Point reel = contenu.PointToScreen(new Point(0, 0));
            Vector erreur = attendu - reel;
            // Gardes finies : une erreur NaN (transform d'ancêtre
            // hostile) empoisonnait HorizontalOffset/VerticalOffset en
            // NaN pour toujours (chaque correction ajoutait du NaN, le
            // Popup ne se repositionnait plus jamais).
            if (!Compat.EstFini(erreur.X) || !Compat.EstFini(erreur.Y)) return true;
            if (BornesSecurite.ConvergencePopup(erreur.X, erreur.Y))
            {
                _correctionPosee = false;
                _derniereErreurNorme = double.NaN;
                _attentesSansMouvement = 0;
                DiagDernierEtat =
                    $"convergence erreur=({erreur.X:0.##},{erreur.Y:0.##}) offset=({popup.HorizontalOffset:0.##},{popup.VerticalOffset:0.##})";
                return true;
            }
            // Progrès mesuré : le réel a bougé et l'erreur a reculé de
            // plus de 2 px — la complétion native avance par pas ; la
            // garde anti-boucle (6 actions/2 s) gelait cette convergence
            // légitime et la chaîne mourait avec un résidu de 43 px. Un
            // progrès réarme la fenêtre d'actions et l'échéance ;
            // l'oscillation d'1 px du gel L5F-04 ne produit aucun
            // progrès > 2 px et reste gelée comme avant.
            double normeErreur = Math.Max(Math.Abs(erreur.X), Math.Abs(erreur.Y));
            if (_correctionPosee && reel != _dernierReel
                && Compat.EstFini(_derniereErreurNorme)
                && normeErreur < _derniereErreurNorme - 2)
            {
                _actionsFenetre = 0;
                _fenetreDebutMs = 0;
                _chaineEcheanceMs = Compat.TickCount64 + 2000;
            }
            // Même attendu et même réel qu'à la correction
            // précédente : le Popup n'a pas bougé (coincé par
            // le nudge d'écran ou le placement) — ré-ajouter
            // l'erreur ferait dériver les offsets sans borne.
            // On attend que le propriétaire ou le Popup bouge.
            if (_correctionPosee
                && attendu == _dernierAttendu && reel == _dernierReel)
            {
                // DPI-01 (journaux 63/65) : la complétion
                // native ne livrait pas toujours le
                // repositionnement dans la fenêtre du
                // scénario (convergé aux journaux 62/64,
                // gelé à 43 px aux journaux 63/65, même
                // code). Forcer la complétion avant
                // d'attendre : layout du contenu du popup +
                // nudge d'offset à somme nulle (déclenche le
                // pipeline de repositionnement natif sans
                // dérive), puis relire le réel — s'il a
                // bougé, la correction continue ci-dessous
                // au lieu d'attendre l'échéance.
                try
                {
                    (contenu as FrameworkElement)?.UpdateLayout();
                    if (Math.Abs(erreur.X) > 1e-9)
                    {
                        popup.HorizontalOffset += 1;
                        popup.HorizontalOffset -= 1;
                    }
                    (contenu as FrameworkElement)?.UpdateLayout();
                    Point reelApres = contenu.PointToScreen(new Point(0, 0));
                    if (reelApres == reel)
                    {
                        // Escalade bornée (DPI-01, journal
                        // 67) : après 3 attentes sans
                        // mouvement et une erreur > 2 px, la
                        // complétion native ne progresse plus
                        // (reel figé à 43 px, offsets figés,
                        // journaux 63/65/67). Réarmer la
                        // fenêtre d'actions et réécrire
                        // l'erreur ci-dessous (borné par la
                        // chaîne de 12) au lieu d'attendre
                        // l'échéance. L'oscillation d'1 px
                        // (gel L5F-04) a une norme <= 2 et
                        // reste en attente/gel comme avant.
                        // Bord de zone de travail prouvé
                        // (DPI-01, journal 226) : reel épinglé
                        // au bord (reel + taille = bord de la
                        // zone de travail), erreur dirigée
                        // contre la contrainte, attendu
                        // atteignable dans la zone. La
                        // complétion native ne déplacera pas
                        // reel tant que l'offset reste
                        // au-delà du seuil de contrainte :
                        // attendre 3 minuteurs par pas
                        // d'erreur (150 -> 133 -> 116 -> ...
                        // par -17) épuise la fenêtre avant
                        // convergence (journal 226 : résidu
                        // 17 px après 200 ms ; journaux à
                        // résidu 43/69 convergés par hasard
                        // de compte d'escalades). Retour
                        // direct à l'offset capturé (voir
                        // _offsetCaptureX) : une écriture,
                        // puis la chaîne revérifie comme
                        // toute correction — si la base
                        // native a changé (flip), reel bouge
                        // et la correction itérative reprend.
                        // Attendu hors zone (inatteignable) :
                        // aucun retour direct, l'attente
                        // bornée reste le comportement (état
                        // terminal de bord, parité native).
                        if (Compat.EstFini(_offsetCaptureX)
                            && Compat.EstFini(_offsetCaptureY)
                            && (Math.Abs(popup.HorizontalOffset - _offsetCaptureX) > 1e-9
                                || Math.Abs(popup.VerticalOffset - _offsetCaptureY) > 1e-9)
                            && normeErreur > 2)
                        {
                            Matrix versAppareilBord = source.CompositionTarget?.TransformToDevice ?? Matrix.Identity;
                            double echelleBordX = versAppareilBord.M11;
                            double echelleBordY = versAppareilBord.M22;
                            if (!Compat.EstFini(echelleBordX) || echelleBordX <= 0) echelleBordX = 1;
                            if (!Compat.EstFini(echelleBordY) || echelleBordY <= 0) echelleBordY = 1;
                            Rect zoneTravail = SystemParameters.WorkArea;
                            double zoneGauchePx = zoneTravail.Left * echelleBordX;
                            double zoneDroitePx = zoneTravail.Right * echelleBordX;
                            double zoneHautPx = zoneTravail.Top * echelleBordY;
                            double zoneBasPx = zoneTravail.Bottom * echelleBordY;
                            double largeurPx = contenu.ActualWidth * echelleBordX;
                            double hauteurPx = contenu.ActualHeight * echelleBordY;
                            bool bordX = (reel.X + largeurPx >= zoneDroitePx - 1 && erreur.X < -2)
                                || (reel.X <= zoneGauchePx + 1 && erreur.X > 2);
                            bool bordY = (reel.Y + hauteurPx >= zoneBasPx - 1 && erreur.Y < -2)
                                || (reel.Y <= zoneHautPx + 1 && erreur.Y > 2);
                            bool atteignableX = attendu.X >= zoneGauchePx - 0.5
                                && attendu.X + largeurPx <= zoneDroitePx + 0.5;
                            bool atteignableY = attendu.Y >= zoneHautPx - 0.5
                                && attendu.Y + hauteurPx <= zoneBasPx + 0.5;
                            if ((bordX && atteignableX) || (bordY && atteignableY))
                            {
                                if (!ActionAutorisee(positionProprietaire,
                                        new Size(_owner.ActualWidth, _owner.ActualHeight)))
                                    return true;
                                popup.HorizontalOffset = _offsetCaptureX;
                                popup.VerticalOffset = _offsetCaptureY;
                                _dernierAttendu = attendu;
                                _dernierReel = reel;
                                _derniereErreurNorme = normeErreur;
                                _correctionPosee = true;
                                _attentesSansMouvement = 0;
                                DiagDernierEtat =
                                    $"bord correction directe offset=({popup.HorizontalOffset:0.##},{popup.VerticalOffset:0.##}) reel=({reel.X:0.##},{reel.Y:0.##}) attendu=({attendu.X:0.##},{attendu.Y:0.##}) actions={_actionsFenetre} gele={_suiviGele} chaine={_chaineRestante}";
                                return false;
                            }
                        }
                        _attentesSansMouvement++;
                        DiagDernierEtat =
                            $"attente={_attentesSansMouvement} actions={_actionsFenetre} gele={_suiviGele} chaine={_chaineRestante} erreur=({erreur.X:0.##},{erreur.Y:0.##}) offset=({popup.HorizontalOffset:0.##},{popup.VerticalOffset:0.##})";
                        if (_attentesSansMouvement < 3 || normeErreur <= 2)
                        {
                            attenteNative = true;
                            return false;
                        }
                        _attentesSansMouvement = 0;
                        _actionsFenetre = 0;
                        _fenetreDebutMs = 0;
                    }
                    else
                    {
                        _attentesSansMouvement = 0;
                    }
                    reel = reelApres;
                    erreur = attendu - reel;
                    if (!Compat.EstFini(erreur.X) || !Compat.EstFini(erreur.Y)) return true;
                    if (BornesSecurite.ConvergencePopup(erreur.X, erreur.Y))
                    {
                        _correctionPosee = false;
                        _derniereErreurNorme = double.NaN;
                        return true;
                    }
                    normeErreur = Math.Max(Math.Abs(erreur.X), Math.Abs(erreur.Y));
                }
                catch
                {
                    attenteNative = true;
                    return false;
                }
            }
            // CompositionTarget peut être null sur une source en cours
            // de déconnexion (fenêtre qui se ferme pendant un
            // LayoutUpdated) : repli échelle 1 plutôt qu'une
            // NullReferenceException dans le handler.
            Matrix versAppareil = source.CompositionTarget?.TransformToDevice ?? Matrix.Identity;
            double echelleX = versAppareil.M11;
            double echelleY = versAppareil.M22;
            if (!Compat.EstFini(echelleX) || echelleX <= 0) echelleX = 1;
            if (!Compat.EstFini(echelleY) || echelleY <= 0) echelleY = 1;
            if (!ActionAutorisee(positionProprietaire,
                    new Size(_owner.ActualWidth, _owner.ActualHeight)))
                return true;
            double nouvelX = popup.HorizontalOffset
                + BornesSecurite.CorrectionPopupDip(erreur.X, echelleX);
            double nouvelY = popup.VerticalOffset
                + BornesSecurite.CorrectionPopupDip(erreur.Y, echelleY);
            if (Math.Abs(nouvelX - popup.HorizontalOffset) > 1e-9)
                popup.HorizontalOffset = nouvelX;
            if (Math.Abs(nouvelY - popup.VerticalOffset) > 1e-9)
                popup.VerticalOffset = nouvelY;
            _dernierAttendu = attendu;
            _dernierReel = reel;
            _derniereErreurNorme = normeErreur;
            _correctionPosee = true;
            DiagDernierEtat =
                $"correction erreur=({erreur.X:0.##},{erreur.Y:0.##}) offset=({popup.HorizontalOffset:0.##},{popup.VerticalOffset:0.##}) reel=({reel.X:0.##},{reel.Y:0.##}) attendu=({attendu.X:0.##},{attendu.Y:0.##}) actions={_actionsFenetre} gele={_suiviGele} chaine={_chaineRestante} attentes={_attentesSansMouvement}";
            return false;
        }
        if (!ActionAutorisee(positionProprietaire,
                new Size(_owner.ActualWidth, _owner.ActualHeight)))
            return true;
        double decalage = popup.HorizontalOffset;
        popup.HorizontalOffset = decalage + 1;
        popup.HorizontalOffset = decalage;
        return true;
    }

    // Chaîne de revérification Background coalescée et
    // bornée (DPI-01) : revérifie jusqu'à convergence ;
    // chaque itération relit l'état courant.
    private void PlanifierReverification()
    {
        if (_reverificationPlanifiee || _chaineRestante <= 0) return;
        if (Compat.TickCount64 > _chaineEcheanceMs) return;
        _reverificationPlanifiee = true;
        _owner.Dispatcher.BeginInvoke(
            System.Windows.Threading.DispatcherPriority.Background,
            new Action(() =>
            {
                _reverificationPlanifiee = false;
                Popup? p = _getPopup?.Invoke();
                if (p == null || !p.IsOpen || !_suiviActif)
                {
                    _correctionEnAttente = false;
                    return;
                }
                if (PresentationSource.FromVisual(_owner) == null) return;
                bool termine = CorrigerPosition(p, _owner.PointToScreen(new Point(0, 0)), out bool attenteNative);
                _correctionEnAttente = !termine;
                if (termine) return;
                if (attenteNative)
                {
                    PlanifierAttenteNative();
                    return;
                }
                _chaineRestante--;
                PlanifierReverification();
            }));
    }

    // Attente de complétion native (DPI-01) : le Popup n'a
    // pas encore bougé après une correction — revérifier
    // après un délai réel (30 ms) sans consommer le budget
    // d'écritures, borné par l'échéance de la chaîne.
    private void PlanifierAttenteNative()
    {
        if (_chaineRestante <= 0 || Compat.TickCount64 > _chaineEcheanceMs) return;
        _minuteurAttente ??= new System.Windows.Threading.DispatcherTimer(
            System.Windows.Threading.DispatcherPriority.Background, _owner.Dispatcher)
        { Interval = TimeSpan.FromMilliseconds(30) };
        _minuteurAttente.Stop();
        _minuteurAttente.Tick -= SurAttenteNative;
        _minuteurAttente.Tick += SurAttenteNative;
        _minuteurAttente.Start();
    }

    private void SurAttenteNative(object? sender, EventArgs e)
    {
        _minuteurAttente?.Stop();
        // DPI-01 : la complétion native du repositionnement exige un
        // passage de layout du PopupRoot ; les pompes Background du
        // scénario ne le déclenchaient pas toujours (convergence
        // prouvée au journal 62, gelée à 43 px au journal 63, même
        // code — complétion native livrée ou non selon le runner).
        // Forcer le layout du contenu du popup avant de relire le
        // réel : le repositionnement en attente se complète
        // synchronement, la revérification converge ou progresse au
        // lieu d'attendre l'échéance.
        try
        {
            Popup? popup = _getPopup?.Invoke();
            (popup?.Child as FrameworkElement)?.UpdateLayout();
        }
        catch { /* Layout au mieux : la revérification relit l'état courant. */ }
        PlanifierReverification();
    }

    private void SuivreCible(object? sender, EventArgs e)
    {
        if (_repositionner != null)
        {
            _repositionner();
            return;
        }
        Popup? popup = _getPopup?.Invoke();
        if (popup == null || !popup.IsOpen) return;
        // Garde VIE-02 : déconnecté de l'arbre (retrait du parent en
        // cours), PointToScreen lèverait — on laisse passer ce
        // LayoutUpdated, la fermeture au Unloaded suit.
        if (PresentationSource.FromVisual(_owner) == null) return;

        Point position = _owner.PointToScreen(new Point(0, 0));
        Size taille = new Size(_owner.ActualWidth, _owner.ActualHeight);
        bool tailleChangee = taille != _derniereTaille;
        if (position != _dernierePosition || tailleChangee)
        {
            _dernierePosition = position;
            _derniereTaille = taille;
            // Déplacement : la chaîne de revérification est
            // réarmée (DPI-01).
            _chaineRestante = 12;
            _chaineEcheanceMs = Compat.TickCount64 + 2000;
            _derniereErreurNorme = double.NaN;
            if (tailleChangee)
            {
                // Taille changée : l'écart capturé à l'ouverture ne vaut
                // plus (un Popup Bottom suit le bas du champ, pas son haut).
                // Le décalage +1/-1 force le Popup à recalculer son
                // placement depuis les bornes actuelles du propriétaire ;
                // l'écart est recapturé au cycle suivant (BeginInvoke
                // ci-dessous), une fois le repositionnement appliqué.
                if (!ActionAutorisee(position, taille)) return;
                double decalage = popup.HorizontalOffset;
                popup.HorizontalOffset = decalage + 1;
                popup.HorizontalOffset = decalage;
                if (_reverificationPlanifiee) return;
                _reverificationPlanifiee = true;
                _owner.Dispatcher.BeginInvoke(
                    System.Windows.Threading.DispatcherPriority.Background,
                    new Action(() =>
                    {
                        _reverificationPlanifiee = false;
                        Popup? p3 = _getPopup?.Invoke();
                        if (p3 == null || !p3.IsOpen || !_suiviActif) return;
                        if (PresentationSource.FromVisual(_owner) == null) return;
                        if (p3.Child is FrameworkElement contenu3
                            && PresentationSource.FromVisual(contenu3) is PresentationSource source3)
                        {
                            _ecartPopup = EcartEnDip(
                                contenu3.PointToScreen(new Point(0, 0))
                                - _owner.PointToScreen(new Point(0, 0)),
                                source3);
                            _offsetCaptureX = p3.HorizontalOffset;
                            _offsetCaptureY = p3.VerticalOffset;
                            _ecartCapture = true;
                        }
                        bool termine3 = CorrigerPosition(p3, _owner.PointToScreen(new Point(0, 0)), out bool attente3);
                        _correctionEnAttente = !termine3;
                        if (!termine3)
                        {
                            if (attente3) PlanifierAttenteNative();
                            else { _chaineRestante--; PlanifierReverification(); }
                        }
                    }));
                return;
            }
            bool termine = CorrigerPosition(popup, position, out bool attenteNative);
            _correctionEnAttente = !termine;
            // Le repositionnement du Popup peut n'appliquer qu'une
            // partie du déplacement (L2A-05), sa complétion native
            // peut arriver après une revérification unique
            // (DPI-01) et il ne redéclenche pas LayoutUpdated chez
            // le propriétaire : la chaîne bornée revérifie
            // l'écart jusqu'à convergence.
            if (!termine)
            {
                if (attenteNative) PlanifierAttenteNative();
                else { _chaineRestante--; PlanifierReverification(); }
            }
            return;
        }
        // Propriétaire immobile mais correction en attente de
        // complétion native (DPI-01) : re-contrôler à chaque
        // LayoutUpdated tant que la chaîne n'est pas épuisée.
        if (_correctionEnAttente && _chaineRestante > 0
            && Compat.TickCount64 <= _chaineEcheanceMs)
        {
            bool termine = CorrigerPosition(popup, position, out bool attenteNative);
            _correctionEnAttente = !termine;
            if (!termine)
            {
                if (attenteNative) PlanifierAttenteNative();
                else { _chaineRestante--; PlanifierReverification(); }
            }
        }
    }
}
/// <summary>
/// Ancrage de popup partagé : la
/// généralisation de CiblePopup du RichTextBox. Le
/// bouton préféré n'est utilisable comme PlacementTarget que
/// s'il vit encore dans son conteneur visible : un bouton
/// relégué dans le menu hamburger (popup de débordement fermée)
/// n'a pas de source de présentation, et une popup ancrée sur
/// lui s'ouvrait hors de portée. Sinon, le premier repli non
/// nul gagne (le hamburger, toujours dans l'arbre principal
/// quand un débordement existe). Les autres popups de la
/// librairie (Combo, AutoComplete, Search, ColorPicker, Time,
/// Date) s'ancrent sur le contrôle lui-même, qui ne déménage
/// jamais dans un autre conteneur : ce helper n'y changerait
/// rien et n'y est pas appliqué (voir le rapport Lot 2A).
/// </summary>
// Exemption « focus accueilli par un Popup frère »
// (HORM-09, run 507d5b1 ; balayage famille 2026-12-06 :
// SearchBox partageait le trou). Le ComboBox natif n'a
// aucun OnLostKeyboardFocus : fermer une liste de
// suggestions quand le focus part dans le Popup ouvert
// d'un contrôle frère de la même fenêtre rendait
// l'ouverture programmatique simultanée impossible (les
// focalisations différées des frères volaient le focus
// pendant la pompe). Le départ clavier vers le contenu
// principal ferme toujours ; seul le focus accueilli
// par un autre Popup ouvert est exempté, en parité
// native. La racine visuelle du focus tranche : Window
// = contenu principal ; PopupRoot (type interne WPF,
// détecté par nom) = contenu d'un Popup. Le Popup est
// attribué par remontée logique (Popup.Child a le Popup
// pour parent logique) et la même fenêtre hôte est
// exigée ; un Popup non attribuable garde l'exemption
// (le ComboBox de base ne ferme jamais sur un simple
// déplacement de focus).
internal static class PopupFocusHelper
{
    // Piège journal-seulement : dernière branche prise par une
    // surveillance de réarmement (focus courant, frère
    // surveillé, épisode vivant, capture). Relu par réflexion si
    // le filet réarmement retombe ; aucun effet de bord sur le
    // comportement.
    internal static string DiagSurveillance = "aucune";

    internal static bool FocusDansPopupFrere(DependencyObject nouveau, DependencyObject soi)
    {
        // Un focus sur un ContentElement (Hyperlink d'un
        // FlowDocument hébergé dans un Popup frère) n'est pas un
        // Visual : remonter au Visual hôte plutôt que refuser
        // l'exemption.
        Visual? visuel = VersVisuel(nouveau);
        if (visuel == null) return false;
        Visual? racine = PresentationSource.FromVisual(visuel)?.RootVisual;
        if (racine == null || racine.GetType().Name != "PopupRoot") return false;
        Popup? frere = TrouverPopup(nouveau);
        if (frere == null) return true;
        // Épisode frère vivant : le contenu d'un Popup frère dont le
        // propriétaire a déjà posé IsDropDownOpen=false garde son
        // PopupRoot jusqu'à la destruction du HWND — attribuer
        // encore le focus à cet épisode terminé exemptait à tort :
        // la réévaluation de réarmement se consommait sur cette
        // attribution périmée, puis le focus retombait sur la
        // fenêtre principale sans aucun signal de capture, et le
        // premier popup restait ouvert sans capture. Le propriétaire
        // tranche : épisode fermé = focus en contenu principal.
        if (!EpisodeFrereVivant(frere, soi)) return false;
        // Fenêtre hôte par remontée PlacementTarget :
        // Window.GetWindow remonte l'arbre visuel et s'arrête à
        // PopupRoot — un Popup imbriqué (liste police dans le
        // débordement hamburger du RichTextBox), un contrôle
        // lui-même hébergé dans un Popup, ou un Popup consommateur
        // posé par PlacementTarget seul rendaient une fenêtre nulle
        // et perdaient l'exemption, alors qu'un Popup non
        // attribuable la gardait. Fenêtre introuvable des deux côtés
        // = exemption gardée, comme le non-attribuable. Exemption
        // entre fenêtres (HORM-02) : un focus accueilli par le Popup
        // ouvert d'une autre fenêtre ne ferme pas notre liste — le
        // réarmement surveille la fermeture du frère et tranche
        // alors sur le focus courant. Exiger la même fenêtre fermait
        // les listes dès qu'une autre fenêtre ouvrait son popup.
        return true;
    }

    // L'épisode du Popup frère attribué est-il encore
    // vivant ? Le propriétaire dropdown tranche par
    // son IsDropDownOpen (vrai dès le callback
    // d'ouverture, avant le transfert IsOpen de la
    // liaison ; faux dès le callback de fermeture,
    // avant la destruction du HWND) ; un Popup
    // consommateur sans propriétaire dropdown tranche
    // par IsOpen. Notre propre Popup n'est jamais un
    // frère.
    internal static bool EpisodeFrereVivant(Popup frere, DependencyObject soi)
    {
        DependencyObject? proprietaire = frere.TemplatedParent ?? frere.PlacementTarget;
        if (ReferenceEquals(proprietaire, soi)) return false;
        bool? episode = proprietaire switch
        {
            ComboBoxCustom c => c.IsDropDownOpen,
            DatePickerCustom d => d.IsDropDownOpen,
            ColorPickerCustom cp => cp.IsDropDownOpen,
            TimePickerCustom tp => tp.IsDropDownOpen,
            AutoCompleteBoxCustom a => a.IsDropDownOpen,
            SearchBoxCustom s => s.IsDropDownOpen,
            _ => null
        };
        return episode ?? frere.IsOpen;
    }

    // Poignée de surveillance rendue par
    // RearmerApresExemption : le contrôle désarme à
    // la fermeture de sa liste (abonnement et retrait
    // sur la même arête de cycle de vie) et réattribue
    // le frère quand son OnLostKeyboardFocus exempte
    // un nouveau focus.
    internal sealed class SurveillanceExemption
    {
        internal Action? DesarmerAction;
        internal Action<DependencyObject?>? AttribuerAction;

        internal void Desarmer() => DesarmerAction?.Invoke();

        internal void Attribuer(DependencyObject? focus) => AttribuerAction?.Invoke(focus);
    }

    // Réarmement après exemption : l'exemption ne fait que ne
    // pas fermer au départ du focus. Quand le Popup frère se
    // ferme ensuite et rend le focus au contenu principal
    // (Échap, choix Entrée, fermeture programmatique ou UIA),
    // aucun OnLostKeyboardFocus ne repart chez nous : la liste
    // restait ouverte indéfiniment, focus dans le contenu
    // principal. On surveille donc la suite : GotKeyboardFocus à
    // la fenêtre hôte (le focus revenu au contenu principal y
    // bulle ; le focus dans un Popup bulle à son PopupRoot, pas
    // à la fenêtre), LostKeyboardFocus à la fenêtre hôte (le
    // départ du contenu principal vers un Popup frère y bulle
    // avec le nouveau focus : l'attribution du frère suit le
    // focus, et une chute de focus à null y déclenche la
    // réévaluation différée), et Closed du Popup frère attribué
    // (réévaluation différée Background, couvre le contrôle
    // hébergé dans un Popup). Focus revenu chez nous ou liste
    // fermée = désarmement ; focus dans un autre Popup frère
    // vivant = on reste armé et l'attribution suit ; focus dans
    // le contenu principal ou focus null = fermeture.
    //
    // Armement à l'ouverture : une liste ouverte par code sans
    // que le champ ait jamais eu le focus (SearchBox de la phase
    // simultanée) ne reçoit aucun OnLostKeyboardFocus — armer
    // seulement à l'exemption laissait la surveillance
    // inexistante et le filet réarmement (frères fermés par code
    // + focus au contenu principal) sans signal. Le contrôle
    // arme donc dès l'ouverture et désarme à la fermeture ;
    // l'exemption réattribue.
    internal static SurveillanceExemption RearmerApresExemption(
        FrameworkElement soi,
        DependencyObject? nouveau,
        Func<DependencyObject, bool> focusChezNous,
        Func<bool> estOuvert,
        Action fermer,
        Action surDesarmement)
    {
        UIElement? racine = null;
        bool signauxBranches = false;
        Popup? frereSurveille = null;
        bool desarme = false;
        KeyboardFocusChangedEventHandler? surFocus = null;
        KeyboardFocusChangedEventHandler? surPerteFocus = null;
        EventHandler? surFermeture = null;

        // Piège journal-seulement : nomme la branche prise, le focus
        // courant, le frère surveillé et son épisode, la capture.
        void Diag(string branche)
        {
            DiagSurveillance =
                $"{soi.GetType().Name} : {branche} ; focus="
                + $"{Keyboard.FocusedElement?.GetType().Name ?? "null"}"
                + $", frereSurveille={(frereSurveille != null ? "oui" : "non")}"
                + $", episodeVivant={(frereSurveille != null ? EpisodeFrereVivant(frereSurveille, soi).ToString() : "n/a")}"
                + $", capture={Mouse.Captured?.GetType().Name ?? "null"}";
            Trace.WriteLine("[POPUP83] " + DiagSurveillance);
        }

        void Desarmer()
        {
            if (desarme) return;
            desarme = true;
            Diag("desarmement");
            if (racine != null && surFocus != null)
                racine.RemoveHandler(Keyboard.GotKeyboardFocusEvent, surFocus);
            if (racine != null && surPerteFocus != null)
                racine.RemoveHandler(Keyboard.LostKeyboardFocusEvent, surPerteFocus);
            if (frereSurveille != null && surFermeture != null)
                frereSurveille.Closed -= surFermeture;
            frereSurveille = null;
            surFermeture = null;
            signauxBranches = false;
            surDesarmement();
        }

        void SurveillerFrere(Popup? frere)
        {
            if (ReferenceEquals(frere, frereSurveille)) return;
            if (frereSurveille != null && surFermeture != null)
                frereSurveille.Closed -= surFermeture;
            frereSurveille = frere;
            surFermeture = null;
            if (frere != null)
            {
                surFermeture = (_, _) => soi.Dispatcher.BeginInvoke(
                    System.Windows.Threading.DispatcherPriority.Background,
                    new Action(Reevaluer));
                frere.Closed += surFermeture;
            }
        }

        void Reevaluer()
        {
            if (desarme) { Diag("reevaluer: deja desarme"); return; }
            if (!estOuvert()) { Diag("reevaluer: liste fermee"); Desarmer(); return; }
            if (Keyboard.FocusedElement is DependencyObject focus)
            {
                if (focusChezNous(focus)) { Diag("reevaluer: focus chez nous"); Desarmer(); return; }
                if (FocusDansPopupFrere(focus, soi))
                {
                    Diag("reevaluer: focus frere vivant");
                    SurveillerFrere(TrouverPopup(focus));
                    return;
                }
            }
            Diag("reevaluer: fermeture (focus principal ou null)");
            Desarmer();
            fermer();
        }

        surFocus = (_, e) =>
        {
            if (!estOuvert()) { Diag("gotfocus: liste fermee"); Desarmer(); return; }
            if (e.NewFocus is not DependencyObject cible) return;
            if (focusChezNous(cible)) { Diag("gotfocus: focus chez nous"); Desarmer(); return; }
            if (FocusDansPopupFrere(cible, soi))
            {
                Diag("gotfocus: focus frere vivant");
                SurveillerFrere(TrouverPopup(cible));
                return;
            }
            Diag("gotfocus: fermeture (focus principal)");
            Desarmer();
            fermer();
        };
        surPerteFocus = (_, e) =>
        {
            if (!estOuvert()) { Diag("lostfocus: liste fermee"); Desarmer(); return; }
            if (e.NewFocus is DependencyObject cible)
            {
                Diag("lostfocus: nouveau focus nomme");
                if (FocusDansPopupFrere(cible, soi))
                    SurveillerFrere(TrouverPopup(cible));
                return;
            }
            Diag("lostfocus: chute a null, reevaluation differee");
            // Chute de focus à null depuis le contenu
            // principal : aucun GotKeyboardFocus ne
            // suivra ; la réévaluation différée tranche
            // sur le focus stabilisé.
            soi.Dispatcher.BeginInvoke(
                System.Windows.Threading.DispatcherPriority.Background,
                new Action(Reevaluer));
        };
        // Racine résolue paresseusement : armée à
        // l'ouverture DP avant chargement (liste
        // ouverte en XAML), la fenêtre hôte peut ne
        // pas exister encore — chaque réattribution
        // (exemption, Popup_Opened) retente la
        // résolution et branche les signaux focus.
        // Branchement des signaux focus (correctif
        // itération popup #3, HORM-09 journal 82) : la
        // racine était résolue avant l'appel et le garde
        // « racine != null » rendait la main sans jamais
        // brancher Got/LostKeyboardFocus — dans le cas
        // normal (fenêtre hôte trouvée dès l'armement),
        // la surveillance ne tenait que par le Closed
        // du frère attribué, et le retour de focus au
        // contenu principal ne fermait plus la liste
        // exemptée. On branche une fois, dès que la
        // racine existe, et chaque réattribution retente.
        void AssurerRacine()
        {
            if (signauxBranches || desarme) return;
            racine ??= FenetreHote(soi) as UIElement
                ?? PresentationSource.FromVisual(soi)?.RootVisual as UIElement;
            if (racine == null) return;
            racine.AddHandler(Keyboard.GotKeyboardFocusEvent, surFocus, true);
            racine.AddHandler(Keyboard.LostKeyboardFocusEvent, surPerteFocus, true);
            signauxBranches = true;
            Diag("signaux focus branches");
        }

        // Focus accueilli par le contenu d'un Popup
        // frère dont l'épisode est déjà terminé (le
        // frère s'est fermé, son Closed a pu passer
        // avant l'attribution) : aucun Closed ne
        // viendra plus trancher — réévaluation différée
        // sur le focus stabilisé.
        void AttribuerFocus(DependencyObject? focus)
        {
            if (focus == null) return;
            if (FocusDansPopupFrere(focus, soi))
            {
                Diag("attribution: frere vivant");
                SurveillerFrere(TrouverPopup(focus));
                return;
            }
            Visual? visuel = VersVisuel(focus);
            Visual? racineFocus = visuel != null
                ? PresentationSource.FromVisual(visuel)?.RootVisual
                : null;
            if (racineFocus != null && racineFocus.GetType().Name == "PopupRoot"
                && TrouverPopup(focus) is Popup frereMort
                && !EpisodeFrereVivant(frereMort, soi))
            {
                Diag("attribution: episode frere termine, reevaluation differee");
                soi.Dispatcher.BeginInvoke(
                    System.Windows.Threading.DispatcherPriority.Background,
                    new Action(Reevaluer));
            }
        }

        AssurerRacine();
        AttribuerFocus(nouveau);

        return new SurveillanceExemption
        {
            DesarmerAction = Desarmer,
            AttribuerAction = focus =>
            {
                if (desarme) return;
                AssurerRacine();
                AttribuerFocus(focus);
            }
        };
    }

    private static Visual? VersVisuel(DependencyObject noeud)
    {
        DependencyObject? courant = noeud;
        while (courant != null)
        {
            if (courant is Visual visuel) return visuel;
            courant = LogicalTreeHelper.GetParent(courant);
        }
        return null;
    }

    private static Popup? TrouverPopup(DependencyObject noeud)
    {
        DependencyObject? courant = noeud;
        while (courant != null)
        {
            if (courant is Popup popup) return popup;
            courant = LogicalTreeHelper.GetParent(courant);
        }
        return null;
    }

    private static Window? FenetreHote(DependencyObject noeud)
    {
        DependencyObject? courant = noeud;
        for (int i = 0; i < 16 && courant != null; i++)
        {
            if (courant is Window fenetre) return fenetre;
            if (courant is Popup popup)
            {
                courant = popup.PlacementTarget ?? LogicalTreeHelper.GetParent(popup);
                continue;
            }
            if (courant is Visual visuel)
            {
                Visual? racine = PresentationSource.FromVisual(visuel)?.RootVisual;
                if (racine is Window fenetreRacine) return fenetreRacine;
                if (racine != null && racine.GetType().Name == "PopupRoot")
                {
                    courant = TrouverPopup(courant);
                    continue;
                }
                return null;
            }
            courant = LogicalTreeHelper.GetParent(courant);
        }
        return null;
    }
}

internal static class PopupAnchorHelper
{
    /// <summary>
    /// Cible d'ancrage : preferee si elle est enfant directe de
    /// conteneur (donc dans l'arbre principal visible), sinon le
    /// premier repli non nul, sinon null (l'appelant retombe sur
    /// lui-même).
    /// </summary>
    internal static FrameworkElement? ChoisirCible(
        FrameworkElement? preferee, Panel? conteneur, params FrameworkElement?[] replis)
    {
        if (preferee != null && conteneur != null && conteneur.Children.Contains(preferee))
            return preferee;
        foreach (FrameworkElement? repli in replis)
        {
            if (repli != null) return repli;
        }
        return null;
    }
}
