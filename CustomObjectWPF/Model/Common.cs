// CustomObjectWPF — Common — helpers et converters partagés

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
using System.Windows.Automation.Peers;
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
/// Factorise l'effet néon partagé par tous les contrôles customs.
/// Les DPs restent déclarés sur chaque contrôle (pour garder la syntaxe
/// Neon="True" dans le XAML), mais le corps de l'effet n'est écrit qu'ici.
/// NOTE : la cible doit être la couche visuelle de fond (pas le contrôle
/// entier), sinon le texte devient flou (ClearType désactivé).
/// </summary>
public static class NeonHelper
{
    // Audit profond 2026-12-05 : l'effet posé par le Néon est
    // mémorisé par cible. Avant, ApplyEffect(cible, false)
    // posait Effect = null sans condition : un Effect posé par
    // le consommateur sur le contrôle (les appelants passent
    // « this » avant l'application du template) était effacé au
    // premier RefreshNeon, et un Effect consommateur posé après
    // le néon était effacé au retrait. On ne retire que l'effet
    // que la librairie a elle-même posé.
    private static readonly ConditionalWeakTable<UIElement, DropShadowEffect> EffetsPoses = new();

    /// <summary>ApplyEffect(UIElement, bool, Color, double). Appelable depuis n'importe quel thread : renvoyé en synchrone sur le Dispatcher de la cible (TPL-10).
    /// Threads : renvoi synchrone sur le thread d'interface —
    /// ne jamais attendre ce travail en blocage synchrone
    /// (Wait/Result) depuis le thread d'interface (deadlock) :
    /// utiliser await. Dispatcher en arrêt : repli documenté
    /// (aucun effet / valeur de repli) + TraceWarning.</summary>
    public static void ApplyEffect(UIElement target, bool neon, Color color, double radius)
    {
        if (target == null) return;
        RenvoiUI.Executer(target, () => ApplyEffectCore(target, neon, color, radius), "NeonHelper.ApplyEffect");
    }

    private static void ApplyEffectCore(UIElement target, bool neon, Color color, double radius)
    {

        if (!neon)
        {
            if (EffetsPoses.TryGetValue(target, out DropShadowEffect? pose)
                && ReferenceEquals(target.Effect, pose))
            {
                target.Effect = null;
            }
            EffetsPoses.Remove(target);
            return;
        }

        // Garde géométrique : un rayon NaN ou négatif n'a pas de
        // sens pour un flou — NaN retombe sur le défaut 20
        // (RA5.8.1), négatif sur 0 (pas de flou). Plafond 256 : un
        // rayon fini énorme (1e9) ne change plus rien visuellement
        // au-delà de la taille de l'élément mais coûte un tampon de
        // flou démesuré — borné ici, au seul endroit où les 31
        // contrôles passent (RA5.8).
        double rayon = Compat.EstFini(radius) ? Math.Min(256.0, Math.Max(0, radius)) : 20.0;

        DropShadowEffect effet = new()
        {
            BlurRadius = rayon,
            ShadowDepth = 0,
            Opacity = 1,
            Color = color
        };
        EffetsPoses.Remove(target);
        EffetsPoses.Add(target, effet);
        target.Effect = effet;
    }
}
/// <summary>
/// Molette partagée : fait défiler le ScrollViewer
/// interne d'une liste (ListBoxCustom, ComboBoxCustom) ou un
/// ScrollViewerCustom lui-même, ligne par ligne via
/// LineUp/LineDown (le pas réel de chaque IScrollInfo : item en
/// logique, 16 px en physique SCP, ligne de texte en
/// TextBoxView/FlowDocumentView), 3 lignes par cran par défaut
/// (WheelScrollLines ; -1 = une page par cran), Shift+molette
/// en horizontal, molettes haute résolution accumulées par
/// cran de 120, sans dépasser les bouts (audit v59 équipe 3 :
/// l'ancien pas déduit de CanContentScroll — 1 ou 16 — donnait
/// 3 px/cran dans le RichTextBox et les VSP en mode Pixel).
/// Factorisé ici : le même code
/// existait en deux copies identiques, une dans ListBoxCustom
/// et une dans ComboBoxCustom. Les contrôles qui
/// s'en servent s'abonnent à PreviewMouseWheel avec
/// handledEventsToo = true : leur handler tourne même si un
/// ancêtre (le ScrollViewer de la page) a déjà avalé
/// l'événement en tunnel. Quand le ScrollViewer est déjà en
/// haut / en bas, on ne touche à rien : l'ancêtre peut défiler.
/// </summary>
public static class WheelScrollHelper
{
    /// <summary>
    /// Cherche le premier ScrollViewer dans l'arbre visuel sous
    /// racine (le ScrollViewer interne d'un template n'a pas de
    /// nom : on descend depuis la racine). racine null : null.
    /// Appelable depuis n'importe quel thread : renvoyé en
    /// synchrone sur le Dispatcher de la racine (TPL-10).
    /// Threads : renvoi synchrone sur le thread d'interface —
    /// ne jamais attendre ce travail en blocage synchrone
    /// (Wait/Result) depuis le thread d'interface (deadlock) :
    /// utiliser await. Dispatcher en arrêt : repli documenté
    /// (aucun effet / valeur de repli) + TraceWarning.
    /// </summary>
    public static ScrollViewer? FindInnerScrollViewer(DependencyObject? racine)
    {
        if (racine == null) return null;
        return RenvoiUI.Executer(racine, () => FindInnerScrollViewerCore(racine), null, "WheelScrollHelper.FindInnerScrollViewer");
    }

    private static ScrollViewer? FindInnerScrollViewerCore(DependencyObject? racine)
    {
        // Garde non-Visual (v58, lot B1 ; harmonisation RA5.8 avec
        // RichTextBoxCustom.TrouverScrollViewerInterne) :
        // VisualTreeHelper.GetChildrenCount lève
        // InvalidOperationException sur un élément de texte
        // (FlowDocument, Run...) — une racine non visuelle n'a
        // aucun ScrollViewer visuel sous elle.
        if (racine is not Visual && racine is not Media.Media3D.Visual3D) return null;
        // Parcours itératif : même ordre DFS pré-ordre que
        // l'ancienne récursion (enfants poussés en ordre inverse,
        // premier ScrollViewer rencontré gagné, la racine elle-même
        // jamais retournée), mais pile explicite bornée — un arbre
        // visuel hostile profond ne peut plus partir en
        // StackOverflowException, et 100 000 visites bornent le coût
        // (les templates réels sont très loin sous cette borne ;
        // au-delà, null comme « pas trouvé »).
        var pile = new Stack<DependencyObject>();
        int racineEnfants = VisualTreeHelper.GetChildrenCount(racine);
        for (int i = racineEnfants - 1; i >= 0; i--)
            pile.Push(VisualTreeHelper.GetChild(racine, i));
        int visites = 0;
        while (pile.Count > 0)
        {
            DependencyObject courant = pile.Pop();
            if (++visites > 100_000) return null;
            if (courant is ScrollViewer scroll) return scroll;
            if (courant is not Visual && courant is not Media.Media3D.Visual3D) continue;
            int enfants = VisualTreeHelper.GetChildrenCount(courant);
            for (int i = enfants - 1; i >= 0; i--)
                pile.Push(VisualTreeHelper.GetChild(courant, i));
        }
        return null;
    }

    /// <summary>
    /// Relaie la molette au premier ScrollViewer ancêtre capable
    /// de défiler dans le sens voulu (rapport Samuel 2026-12-16 :
    /// molette bloquée sur PasswordBox/PasswordReveal,
    /// AutoComplete liste fermée ; toujours bloquée au rapport
    /// v0.1.84 du 2026-12-17, SearchBox incluse). Cause : le
    /// ScrollViewer interne du champ (mono-ligne, rien à
    /// défiler) consomme MouseWheel en bulle avant l'ancêtre qui
    /// défile la page. L'appelant intercepte en Preview (tunnel,
    /// avant le champ interne) et relaie ici : l'événement
    /// MouseWheel est relevé sur l'ancêtre, qui défile comme si
    /// la molette était sur la page. Un ancêtre déjà au bout
    /// dans ce sens est sauté au profit du suivant capable
    /// (relais aux bouts, VAL-64) ; si aucun ne peut défiler, le
    /// premier ancêtre reçoit quand même le relais (son natif
    /// consomme, comme avant). Aucun ancêtre ScrollViewer : rien
    /// n'est marqué traité, la bulle normale continue. Retourne
    /// vrai si relayé. Note : quand l'ancêtre est un
    /// ScrollViewerCustom, son handler tunnel a déjà défilé et
    /// marqué l'événement avant l'appelant — ce relais ne sert
    /// alors qu'aux ancêtres plain (ou imbriqués dans une liste).
    /// </summary>
    internal static bool RelayerMoletteAncetre(UIElement element, MouseWheelEventArgs e)
    {
        ScrollViewer? premier = null;
        ScrollViewer? capable = null;
        DependencyObject? courant = VisualTreeHelper.GetParent(element)
            ?? LogicalTreeHelper.GetParent(element);
        int pasRemontee = 0;
        while (courant != null && ++pasRemontee <= 10_000)
        {
            if (courant is ScrollViewer ancetre)
            {
                premier ??= ancetre;
                if (PeutDefilerSens(ancetre, e)) { capable = ancetre; break; }
            }
            courant = courant is Visual || courant is Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(courant)
                : LogicalTreeHelper.GetParent(courant);
        }
        ScrollViewer? cible = capable ?? premier;
        if (cible == null) return false;
        var relais = new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta)
        {
            RoutedEvent = UIElement.MouseWheelEvent,
            Source = element
        };
        cible.RaiseEvent(relais);
        e.Handled = true;
        return true;
    }

    /// <summary>
    /// Le viewer est-il l'hôte de texte interne d'un champ
    /// (PART_ContentHost du template d'un TextBoxBase ou d'un
    /// PasswordBox, plain natif) ? C'est le ScrollViewer que la
    /// souris survole réellement sur un champ mono-ligne
    /// (PasswordBox/Reveal, SearchBox, AutoComplete, champ de
    /// valeur du NumericUpDown, TextBox interne des autres
    /// contrôles) : la remontée depuis la source le rencontre
    /// AVANT le contrôle lui-même. Le traiter comme un viewer
    /// plain ordinaire (« faux-natif » qui avale au bout,
    /// VAL-65) marquait l'événement traité en tunnel avant que
    /// le relais du contrôle (ou le pas du NumericUpDown, ou la
    /// sélection du ComboBox focusé) ne parte : molette bloquée
    /// sur les champs, incrément seulement sur les boutons +/-
    /// (rapport v0.1.84). Un ScrollViewerCustom n'est jamais un
    /// hôte de texte ; un viewer plain posé par le consommateur
    /// non plus (nom + parent de template font foi).
    /// </summary>
    internal static bool EstHoteTexteInterne(ScrollViewer scroll)
    {
        return scroll is not ScrollViewerCustom
            && scroll.Name == "PART_ContentHost"
            && (scroll.TemplatedParent is TextBoxBase
                || scroll.TemplatedParent is Controls.PasswordBox);
    }

    /// <summary>
    /// Un hôte de texte sans étendue défilable dans l'axe de la
    /// molette ne doit pas avaler l'événement (fonction pure,
    /// extraite pour les tests console) : molette verticale et
    /// ScrollableHeight nul (champ mono-ligne, même avec un
    /// texte long qui déborde en horizontal), ou Shift+molette
    /// et ScrollableWidth nul. Avec une étendue dans l'axe
    /// (texte multiligne), l'arbitrage ordinaire s'applique :
    /// défiler si possible, avaler au bout (parité native,
    /// VAL-65). Étendue non finie : faux, on n'invente pas un
    /// relais sur des bornes illisibles.
    /// </summary>
    internal static bool HoteTexteSansExtentSens(bool estHoteTexte, double scrollableHeight, double scrollableWidth, bool shift)
    {
        if (!estHoteTexte) return false;
        double extent = shift ? scrollableWidth : scrollableHeight;
        return Compat.EstFini(extent) && extent <= 0;
    }

    /// <summary>
    /// Même test, lu sur un viewer vivant et l'événement
    /// (Shift lu au clavier, comme PeutDefilerSens).
    /// </summary>
    internal static bool HoteTexteSansExtentSens(ScrollViewer scroll, MouseWheelEventArgs e)
    {
        if (scroll == null || e == null) return false;
        return HoteTexteSansExtentSens(
            EstHoteTexteInterne(scroll), scroll.ScrollableHeight, scroll.ScrollableWidth,
            (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift);
    }

    /// <summary>
    /// Lignes à défiler pour un Delta de molette (fonction pure,
    /// extraite pour les tests console — v58, lot B1) : un cran
    /// vaut 120, une molette haute résolution (Delta sous 120)
    /// vaut un cran minimum, le réglage Windows « une page à la
    /// fois » (lignesParCran = -1) rend -1 (sentinelle page :
    /// l'appelant fait PageUp/PageDown par cran, audit v59
    /// équipe 3 C8 — avant, -1 retombait sur 3 lignes, le
    /// réglage page de l'utilisateur était ignoré), et tout
    /// autre réglage &lt;= 0 retombe sur 3 lignes. Delta = 0 :
    /// 0 ligne (les appelants retournent avant ; la fonction
    /// reste honnête). Delta = int.MinValue : même garde que
    /// v57 W1 (Math.Abs lèverait OverflowException). Calcul en
    /// long : aucun débordement, même avec un Delta ou un
    /// réglage Windows extrêmes. En production, le Delta passe
    /// d'abord par l'accumulateur haute résolution
    /// (AccumulerDelta) : la fonction reçoit alors des
    /// multiples de 120 et le « cran minimum » ne sert qu'aux
    /// appels directs (console).
    /// </summary>
    internal static long LignesPourDelta(int delta, int lignesParCran)
    {
        if (delta == 0) return 0;
        if (lignesParCran == -1) return -1; // une page par cran (C8)
        int abs = delta == int.MinValue ? int.MaxValue : Math.Abs(delta);
        long crans = abs / 120;
        if (crans == 0) crans = 1; // molette haute résolution : un cran minimum
        long lignes = crans * lignesParCran;
        return lignes <= 0 ? 3 : lignes;
    }

    /// <summary>
    /// Un défilement peut-il avancer dans le sens de la molette ?
    /// (fonction pure, extraite pour les tests console — v58,
    /// lot B1). Delta &gt; 0 (molette vers le haut) : il faut
    /// offset &gt; 0 ; Delta &lt; 0 (vers le bas) : il faut
    /// offset &lt; scrollableHeight. Delta = 0, offset ou
    /// scrollableHeight non finis (NaN, infinis) : faux — on ne
    /// défile pas sur des bornes illisibles, le relais reste
    /// ouvert. C'est LE test d'arbitrage du relais : un contrôle
    /// imbriqué qui répond faux laisse la molette à son ancêtre
    /// (leçon durable : jamais de retour systématique).
    /// </summary>
    internal static bool PeutDefiler(double offset, double scrollableHeight, int delta)
    {
        if (delta == 0) return false;
        if (!Compat.EstFini(offset) || !Compat.EstFini(scrollableHeight)) return false;
        if (delta > 0) return offset > 0;
        return offset < scrollableHeight;
    }

    /// <summary>
    /// Même test que PeutDefiler(double, double, int), lu sur un
    /// ScrollViewer vivant. scroll null : faux.
    /// </summary>
    internal static bool PeutDefiler(ScrollViewer scroll, int delta)
    {
        if (scroll == null) return false;
        return PeutDefiler(scroll.VerticalOffset, scroll.ScrollableHeight, delta);
    }

    /// <summary>
    /// Test d'arbitrage horizontal (Shift+molette, fonction
    /// pure extraite pour les tests console — audit v59 équipe
    /// 3 C5) : en LTR, la molette vers le bas (Delta &lt; 0)
    /// avance vers la droite (offset croissant, il faut
    /// offset &lt; scrollableWidth) et vers le haut recule vers
    /// la gauche ; en RTL (droiteVersGauche), le sens « avant »
    /// est visuellement vers la gauche — molette bas =
    /// LineLeft, comme l'inversion du défilement natif en RTL.
    /// Delta = 0 ou bornes non finies : faux (relais ouvert).
    /// </summary>
    internal static bool PeutDefilerHorizontal(double offset, double scrollableWidth, int delta, bool droiteVersGauche)
    {
        if (delta == 0) return false;
        if (!Compat.EstFini(offset) || !Compat.EstFini(scrollableWidth)) return false;
        bool versFin = (delta < 0) != droiteVersGauche;
        return versFin ? offset < scrollableWidth : offset > 0;
    }

    /// <summary>
    /// Même test que PeutDefilerHorizontal(double, double, int,
    /// bool), lu sur un ScrollViewer vivant (le sens RTL vient
    /// de son FlowDirection). scroll null : faux.
    /// </summary>
    internal static bool PeutDefilerHorizontal(ScrollViewer scroll, int delta)
    {
        if (scroll == null) return false;
        return PeutDefilerHorizontal(
            scroll.HorizontalOffset, scroll.ScrollableWidth, delta,
            scroll.FlowDirection == FlowDirection.RightToLeft);
    }

    /// <summary>
    /// Arbitrage complet d'un événement molette sur un viewer
    /// vivant : Shift enfoncé arbitre sur l'axe horizontal,
    /// sinon sur l'axe vertical. C'est
    /// le test que le walk de ScrollViewerCustom applique aux
    /// viewers imbriqués avant de déférer ou de défiler
    /// lui-même. scroll ou e null : faux.
    /// </summary>
    internal static bool PeutDefilerSens(ScrollViewer scroll, MouseWheelEventArgs e)
    {
        if (scroll == null || e == null) return false;
        return (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift
            ? PeutDefilerHorizontal(scroll, e.Delta)
            : PeutDefiler(scroll, e.Delta);
    }

    /// <summary>
    /// Le OnMouseWheel natif de ce viewer consommerait-il en
    /// bulle pour cet événement ? (VAL-65 A) Sources WPF
    /// (ScrollViewer.OnMouseWheel) : dès que
    /// HandlesMouseWheelScrolling est vrai (défaut), le natif
    /// marque l'événement traité sans condition d'étendue —
    /// bouts atteints et contenu tenant entièrement dans le
    /// viewport compris. Un viewer « faux-natif » avale donc
    /// tout Delta non nul ; seul un viewer vrai
    /// (WheelScrollEnabled) relaie aux bouts (VAL-64).
    /// Delta = 0 : faux (les appelants avalent déjà Delta = 0
    /// avant l'arbitrage). scroll ou e null : faux.
    /// </summary>
    internal static bool PeutConsommerSens(ScrollViewer scroll, MouseWheelEventArgs e)
    {
        if (scroll == null || e == null) return false;
        return e.Delta != 0;
    }

    /// <summary>
    /// Déférence tunnel aux défilables imbriqués (re-vérification
    /// adverse 2026-12-06) : vrai si la remontée de la source
    /// vers limite rencontre, avant limite, un consommateur de
    /// molette plus profond que le ScrollViewer propre de
    /// l'appelant — l'appelant (ListBoxCustom, liste déroulée de
    /// ComboBoxCustom, éditeur de RichTextBoxCustom) doit alors
    /// laisser l'événement suivre son chemin au lieu de défiler
    /// son propre viewer en tunnel. Sans cette déférence, le
    /// tunnel de l'ancêtre volait la molette d'un viewer, d'une
    /// liste, d'un NumericUpDown ou d'un ComboBox focusé hébergé
    /// dans un item ou un bloc, là où le natif (bulle, du plus
    /// profond au plus superficiel) donne la priorité au plus
    /// profond capable. Branches, dans l'ordre de remontée :
    /// frontière Popup (la molette d'une popup ne défile jamais
    /// le contenu derrière) ; NumericUpDownCustom à molette
    /// activée (sa valeur change en bulle) ; ComboBox fermé +
    /// focusé, custom activé ou natif (sa sélection change en
    /// bulle, décision 17) ; ScrollViewer imbriqué différent du
    /// propre — un ScrollViewerCustom à WheelScrollEnabled =
    /// false défère toujours (son natif consomme en bulle, bouts
    /// compris), sinon déférence si PeutDefilerSens ; un
    /// RichTextBoxCustom à WheelScrollEnabled = false défère
    /// (son ScrollViewer interne natif consomme en bulle) — à
    /// vrai, son ScrollViewer interne est déjà arbitré par la
    /// branche ScrollViewer, et au bout l'appelant relaie.
    /// Remontée bornée (10 000 pas) et protégée (non-Visual par
    /// l'arbre logique), même patron que ScrollViewerCustom.
    /// </summary>
    // avale (VAL-65 A, 2026-12-06) : vrai quand la déférence
    // vient d'un consommateur « faux-natif » (ScrollViewer natif
    // ou ScrollViewerCustom à WheelScrollEnabled = false) qui
    // ne peut plus défiler dans ce sens mais dont le
    // OnMouseWheel natif consommerait en bulle (contenu plus
    // grand que le viewport) : l'appelant doit alors marquer
    // l'événement traité, sinon son propre viewer (PART_Scroll
    // d'une liste) arbitre ensuite en tunnel et défile à la
    // place du consommateur profond — le natif, en bulle,
    // n'aurait jamais laissé la liste défiler. Un viewer vrai
    // au bout relaie (doctrine VAL-64) : avale reste faux.
    internal static bool SourceDansDefilableInterne(
        DependencyObject? source, DependencyObject limite,
        ScrollViewer? propreScroll, MouseWheelEventArgs e, out bool avale)
    {
        avale = false;
        int pasRemontee = 0;
        while (source != null && source != limite && ++pasRemontee <= 10_000)
        {
            if (source is System.Windows.Controls.Primitives.Popup
                || source.GetType().Name == "PopupRoot")
                return true;
            if (source is NumericUpDownCustom numeric)
            {
                if (numeric.IsMouseWheelEnabled) return true;
            }
            if (source is ComboBoxCustom combo)
            {
                if (combo.IsEnabled && combo.IsKeyboardFocusWithin) return true;
            }
            if (source is Controls.ComboBox comboNatif)
            {
                if (comboNatif.IsKeyboardFocusWithin) return true;
            }
            // Suggestions SearchBox/AutoComplete (rapport v0.1.84) :
            // liste fermée + molette activée, le champ relaie à
            // l'ancêtre défilable — on continue la remontée, c'est
            // l'appelant (liste, page) qui défile. Liste ouverte
            // (molette sur le champ) ou molette désactivée : le
            // natif/opt-out consomme, l'appelant ne défile pas à
            // la place (avale).
            if (source is SearchBoxCustom recherche)
            {
                if (recherche.IsDropDownOpen || !recherche.WheelScrollEnabled)
                {
                    avale = true;
                    return true;
                }
            }
            if (source is AutoCompleteBoxCustom autoComplete)
            {
                if (autoComplete.IsDropDownOpen || !autoComplete.WheelScrollEnabled)
                {
                    avale = true;
                    return true;
                }
            }
            if (source is ScrollViewer scroll && scroll != propreScroll)
            {
                bool fauxNatif = scroll is not ScrollViewerCustom viewer || !viewer.WheelScrollEnabled;
                if (PeutDefilerSens(scroll, e)) return true;
                // Hôte de texte mono-ligne sans étendue dans l'axe :
                // ne pas avaler — continuer vers le contrôle
                // (NumericUpDown, ComboBox focusé, relais du champ)
                // puis vers l'appelant. C'est LE maillon qui
                // bloquait la molette sur les champs (v0.1.84).
                if (HoteTexteSansExtentSens(scroll, e)) { /* remonter */ }
                else
                if (fauxNatif && PeutConsommerSens(scroll, e))
                {
                    // Au bout mais contenu défilable : le natif
                    // consommerait en bulle — avaler pour que le
                    // viewer propre de l'appelant ne relaie pas.
                    avale = true;
                    return true;
                }
                if (scroll is ScrollViewerCustom viewerFaux && !viewerFaux.WheelScrollEnabled)
                    return true;
            }
            if (source is RichTextBoxCustom rtb && !rtb.WheelScrollEnabled)
                return true;
            source = source is Visual || source is Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(source)
                : LogicalTreeHelper.GetParent(source);
        }
        return false;
    }

    /// <summary>
    /// Accumulateur haute résolution (fonction pure, extraite
    /// pour les tests console — audit v59 équipe 3 C9) : les
    /// Delta sous le cran (trackpads, molettes fines) sont
    /// additionnés dans reste ; dès que le total atteint un
    /// cran complet (120), le multiple de 120 accumulé est
    /// rendu comme Delta effectif et le reste garde le surplus.
    /// Un changement de sens jette le reste (on ne « rembourse »
    /// pas un cran à moitié accumulé dans l'autre sens : le
    /// premier Delta du nouveau sens repart de lui-même).
    /// Delta = 0 : rien, reste inchangé. Calcul en long :
    /// Delta = int.MinValue reste sûr.
    /// </summary>
    internal static long AccumulerDelta(long reste, int delta, out long resteApres)
    {
        if (delta == 0) { resteApres = reste; return 0; }
        long total = reste != 0 && Math.Sign(reste) != Math.Sign(delta)
            ? delta
            : reste + delta;
        long effectif = total / 120 * 120;
        resteApres = total - effectif;
        return effectif;
    }

    /// <summary>
    /// Offset cible après un cran de molette défilé par lignes
    /// (fonction pure, extraite pour les tests console — v58,
    /// lot B1) : le modèle de la boucle LineUp/LineDown de
    /// ScrollInnerList, avec pasLigne = déplacement d'une ligne
    /// (1 en logique ; en physique, le pas que l'IScrollInfo
    /// applique — 16 pour le ScrollContentPresenter, une ligne
    /// de texte pour TextBoxView/FlowDocumentView). L'offset de
    /// départ et la cible sont bornés à [0, scrollableHeight] ;
    /// des entrées non finies retombent sur des bornes sûres
    /// (offset illisible -> 0, hauteur illisible ou négative
    /// -> 0, pas illisible ou &lt;= 0 -> 1). Quand PeutDefiler
    /// répond faux (au bout, Delta = 0, bornes illisibles), la
    /// cible est l'offset de départ borné, sans déplacement.
    /// Réglage page (lignesParCran = -1, C8) : sans viewport
    /// connu, le modèle borne au bout dans le sens ; le modèle
    /// fin avec viewport est OffsetCiblePage, et la production
    /// fait PageUp/PageDown. La production ne calcule plus de
    /// cible directe (audit v59 équipe 3 C1 : le pas déduit de
    /// CanContentScroll était faux pour les VSP en mode Pixel
    /// et les vues texte) : elle boucle LineUp/LineDown sans
    /// relire l'offset entre les pas (l'IScrollInfo enfile les
    /// pas, l'offset ne se met à jour qu'au layout). Cette
    /// fonction prouve l'arbitrage et les magnitudes en
    /// console.
    /// </summary>
    internal static double OffsetCible(double offset, double scrollableHeight, int delta, int lignesParCran, double pasLigne)
    {
        double max = Compat.EstFini(scrollableHeight) ? Math.Max(0, scrollableHeight) : 0;
        double depart = Compat.EstFini(offset) ? Compat.Borner(offset, 0, max) : 0;
        // Même garde que la boucle de production : si le
        // défilement ne peut pas avancer dans ce sens (au bout,
        // Delta 0, bornes illisibles), la cible est le départ
        // borné — aucun déplacement fantôme.
        if (!PeutDefiler(offset, scrollableHeight, delta)) return depart;
        long lignes = LignesPourDelta(delta, lignesParCran);
        if (lignes < 0) return delta < 0 ? max : 0; // page sans viewport : bout (voir résumé)
        double pas = Compat.EstFini(pasLigne) && pasLigne > 0 ? pasLigne : 1;
        double deplacement = lignes * pas;
        double cible = delta < 0 ? depart + deplacement : depart - deplacement;
        return Compat.Borner(cible, 0, max);
    }

    /// <summary>
    /// Offset cible en mode « une page à la fois » (fonction
    /// pure, extraite pour les tests console — audit v59
    /// équipe 3 C8) : crans pages de viewport chacune, borné à
    /// [0, scrollableHeight], même garde d'arbitrage que
    /// OffsetCible. Viewport illisible ou &lt;= 0 : aucun
    /// déplacement (départ borné) — la production laisse alors
    /// PageUp/PageDown décider, ce modèle ne prouve que les
    /// bornes. Crans &lt;= 0 : aucun déplacement.
    /// </summary>
    internal static double OffsetCiblePage(double offset, double scrollableHeight, int delta, double viewport, long crans)
    {
        double max = Compat.EstFini(scrollableHeight) ? Math.Max(0, scrollableHeight) : 0;
        double depart = Compat.EstFini(offset) ? Compat.Borner(offset, 0, max) : 0;
        if (!PeutDefiler(offset, scrollableHeight, delta)) return depart;
        double page = Compat.EstFini(viewport) && viewport > 0 ? viewport : 0;
        if (page == 0 || crans <= 0) return depart;
        double cible = delta < 0 ? depart + crans * page : depart - crans * page;
        return Compat.Borner(cible, 0, max);
    }

    // VAL-34 : l'accumulateur par viewer (C9) est retiré — la
    // production suit la parité native (cran minimum par
    // événement, voir DefilerAxe). La fonction pure
    // AccumulerDelta reste extraite pour la console.

    // Bornes d'itération : au-delà, un seul saut au bout
    // remplace la boucle — le résultat est le même (les lignes
    // demandées couvrent largement la distance restante) sans
    // enfiler des milliers de pas.
    private const long PlafondIterations = 4096;
    private const long PlafondPages = 64;

    /// <summary>
    /// Fait défiler scroll à la molette (le pas standard de
    /// WPF : WheelScrollLines lignes par cran, -1 = une page
    /// par cran), sans dépasser les bouts. Shift+molette
    /// défile en horizontal (C5 ; inversion RTL : molette bas
    /// = gauche). Delta = 0 : avalé (Handled) — le OnMouseWheel
    /// natif de ScrollViewer ferait MouseWheelUp en bulle pour
    /// un Delta non négatif. Un e.Handled déjà posé est
    /// respecté (propriétaire unique : un handler plus profond
    /// a déjà défilé pour cet événement, on ne double pas).
    /// Quand le viewer ne peut pas défiler dans le sens voulu
    /// (déjà au bout, bornes illisibles), on ne touche à rien :
    /// l'événement reste libre pour le ScrollViewer ancêtre
    /// (relais). Quand il peut défiler, l'événement est
    /// consommé (Handled) même si l'accumulateur haute
    /// résolution n'a pas encore atteint un cran complet : le
    /// pas partira au cran accumulé, et l'ancêtre ne doit pas
    /// voler les Delta fins entre-temps. scroll ou e null :
    /// ne fait rien.
    /// Pas : boucle LineUp/LineDown
    /// (ou PageUp/PageDown en mode page) SANS relire l'offset
    /// entre les pas — l'IScrollInfo enfile les pas et définit
    /// lui-même la taille d'une ligne (item, 16 px SCP, ligne
    /// de texte). L'ancienne cible directe déduisait le pas de
    /// CanContentScroll (1 ou 16) : faux pour les VSP en mode
    /// Pixel (3 px/cran) et les vues texte du RichTextBox
    /// (3 px/cran au lieu de ~48). Gardes v57 (W1/W2) :
    /// Delta = int.MinValue ne lève plus OverflowException
    /// (calcul en long), et les lignes/pages demandées sont
    /// bornées — au-delà du plafond (ou quand elles couvrent
    /// tout le restant logique), un seul
    /// ScrollToVerticalOffset/ScrollToHorizontalOffset au bout
    /// remplace la boucle. Thread d'interface seulement
    /// (contrat, TPL-10) : e vient d'un événement
    /// PreviewMouseWheel du thread d'interface et e.Handled
    /// doit être posé avant le retour du handler — aucun
    /// renvoi n'a de sens ici.
    /// </summary>
    public static void ScrollInnerList(ScrollViewer scroll, MouseWheelEventArgs e)
    {
        if (scroll == null || e == null) return;
        if (e.Delta == 0) { e.Handled = true; return; }
        if (e.Handled) return;
        bool horizontal = (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift;
        DefilerAxe(scroll, e, horizontal);
    }

    private static void DefilerAxe(ScrollViewer scroll, MouseWheelEventArgs e, bool horizontal)
    {
        bool rtl = horizontal && scroll.FlowDirection == FlowDirection.RightToLeft;
        bool peut = horizontal
            ? PeutDefilerHorizontal(scroll.HorizontalOffset, scroll.ScrollableWidth, e.Delta, rtl)
            : PeutDefiler(scroll.VerticalOffset, scroll.ScrollableHeight, e.Delta);
        if (!peut) return;

        // VAL-34 : parité native — ScrollViewer.OnMouseWheel appelle
        // MouseWheelDown/Up une fois par événement dès que Delta !=
        // 0 (sources WPF), donc un Delta fin (-60, -1) vaut un cran
        // plein, sans accumulation. L'accumulateur C9 déviait : un
        // Delta isolé sous 120 ne défilait jamais. Cran minimum par
        // événement ; au-delà, les multiples de 120 gardent leur
        // magnitude (LignesPourDelta).
        long effectif = Math.Abs((long)e.Delta) < 120
            ? Math.Sign(e.Delta) * 120L
            : e.Delta;
        e.Handled = true;

        bool versFin = horizontal ? (e.Delta < 0) != rtl : e.Delta < 0;
        int lignesParCran = SystemParameters.WheelScrollLines;

        if (lignesParCran == -1)
        {
            long crans = Math.Abs(effectif) / 120;
            if (crans > PlafondPages) { AllerAuBout(scroll, horizontal, versFin); return; }
            for (long i = 0; i < crans; i++) Page(scroll, horizontal, versFin);
            return;
        }

        int deltaEffectif = (int)Compat.Borner(effectif, int.MinValue, int.MaxValue);
        long lignes = LignesPourDelta(deltaEffectif, lignesParCran);
        if (lignes <= 0) return;

        double restant = horizontal
            ? (versFin ? scroll.ScrollableWidth - scroll.HorizontalOffset : scroll.HorizontalOffset)
            : (versFin ? scroll.ScrollableHeight - scroll.VerticalOffset : scroll.VerticalOffset);
        // Logique : le restant est en items — si les lignes
        // demandées le couvrent, le bout est atteint de toute
        // façon, un seul saut suffit. Physique : le plafond
        // d'itérations borne la boucle (un Delta extrême ne
        // lance plus des centaines de milliers de pas à vide).
        if ((scroll.CanContentScroll && lignes >= restant) || lignes > PlafondIterations)
        {
            AllerAuBout(scroll, horizontal, versFin);
            return;
        }
        for (long i = 0; i < lignes; i++) Ligne(scroll, horizontal, versFin);
    }

    private static void Ligne(ScrollViewer scroll, bool horizontal, bool versFin)
    {
        if (horizontal)
        {
            if (versFin) scroll.LineRight(); else scroll.LineLeft();
        }
        else
        {
            if (versFin) scroll.LineDown(); else scroll.LineUp();
        }
    }

    private static void Page(ScrollViewer scroll, bool horizontal, bool versFin)
    {
        if (horizontal)
        {
            if (versFin) scroll.PageRight(); else scroll.PageLeft();
        }
        else
        {
            if (versFin) scroll.PageDown(); else scroll.PageUp();
        }
    }

    private static void AllerAuBout(ScrollViewer scroll, bool horizontal, bool versFin)
    {
        if (horizontal) scroll.ScrollToHorizontalOffset(versFin ? scroll.ScrollableWidth : 0);
        else scroll.ScrollToVerticalOffset(versFin ? scroll.ScrollableHeight : 0);
    }
}
/// <summary>
/// Fabrique de pinceaux gelés (Freeze, §14 du cahier, v58).
/// Un SolidColorBrush gelé est immuable : il peut être partagé
/// par tous les contrôles et tous les threads sans risque, et
/// WPF le rend plus vite (pas de surveillance de changements).
/// À utiliser pour tout pinceau créé par la librairie qui ne
/// sera jamais modifié après sa création (défauts de DP,
/// retombées, valeurs de template) : la librairie remplace
/// toujours un pinceau au lieu de changer sa couleur en place.
/// Exception documentée : les pinceaux des thèmes
/// (ThemeManager) restent non gelés, parce que Theme.Clone()
/// promet qu'on peut changer la couleur d'un pinceau de la
/// copie en place sans toucher à l'original.
/// </summary>
internal static class PinceauHelper
{
    internal static SolidColorBrush Gele(Color couleur)
    {
        SolidColorBrush pinceau = new(couleur);
        pinceau.Freeze();
        return pinceau;
    }

    internal static SolidColorBrush Gele(string hex)
    {
        return Gele((Color)ColorConverter.ConvertFromString(hex));
    }

    // Transfert inter-thread d'un pinceau : un Freezable non
    // gelé créé sur un thread d'arrière-plan et assigné sur le
    // thread UI lève InvalidOperationException — le patron
    // naturel « construire le Theme en arrière-plan puis
    // RegisterTheme » cassait dans le travail renvoyé. Pinceau
    // gelé ou du thread courant : tel quel (la mutation en place
    // continue de se refléter). Sinon copie gelée (GetAsFrozen,
    // sans geler l'original) ; repli Clone, puis l'original avec
    // TraceWarning si les deux échouent.
    internal static Brush? Transfere(Brush? pinceau) =>
        (Brush?)FreezableHelper.Transfere(pinceau);
}

/// <summary>
/// Transfert inter-thread des Freezables à la pose
/// .
///
/// Mécanisme prouvé (sources WPF + journal) : poser un
/// Freezable non gelé créé sur un thread d'arrière-plan ne
/// lève PAS à la pose — SetValue ne vérifie que le
/// Dispatcher de la cible, et AddInheritanceContext ne
/// compare pas les Dispatchers. Le throw arrive au premier
/// rendu : RenderData.PropagateChangedHandler abonne le
/// rendu au Changed du pinceau, Freezable.
/// OnFreezablePropertyChanged appelle
/// EnsureConsistentDispatchers, qui lève
/// InvalidOperationException dans le callback de rendu
/// MediaContext — exception Dispatcher non gérée, hors de
/// tout try/catch de pose ou de layout. C'est aussi le
/// comportement natif (Border.Background inter-thread
/// plante pareil) ; la librairie le ferme sur ses propres
/// DP et sur les DP héritées de ses contrôles.
///
/// Correctif : coercition DP. Chaque DP de type Freezable
/// de la librairie (Brush, ImageSource) porte
/// FreezableHelper.Coercer en CoerceValueCallback : un
/// Freezable étranger est remplacé par une copie gelée
/// (GetAsFrozen, sans geler l'original ; repli Clone)
/// AVANT que la valeur n'atteigne un callback, un template
/// ou le rendu. Un Freezable gelé ou du thread courant
/// passe tel quel (la mutation en place et les animations
/// continuent de se refléter). Si le transfert échoue,
/// la pose est REFUSÉE
/// proprement (coercition UnsetValue : la valeur
/// effective précédente est conservée) — l'original
/// étranger ne doit JAMAIS atteindre le rendu
/// (FUZZ-01, run CI 2026-12-07 : le repli XAML levait
/// VerifyAccess via GetValue, l'original conservé
/// levait EnsureConsistentDispatchers au rendu).
/// </summary>
internal static class FreezableHelper
{
    internal static Freezable? Transfere(Freezable? valeur)
    {
        if (valeur == null) return valeur;
        if (!EstEtranger(valeur) && Coherent(valeur)) return valeur;
        return EssayerTransferer(valeur, 0, NouveauMemo(), out Freezable? transfere)
            ? transfere
            : null;
    }

    // Cohérence d'un sous-arbre Freezable pour le rendu
    // (FUZZ-01 itération 2, run CI 3) : EnsureConsistent-
    // Dispatchers lève au RenderClose si un enfant DO
    // appartient à un autre thread que son parent
    // Freezable — un Freezable accepté sans contrôle de
    // ses enfants pouvait encore porter un enfant
    // étranger (copie partielle, enfant du thread
    // courant sous parent étranger, etc.). Marche bornée
    // (profondeur 8, mémo par référence) sur les valeurs
    // locales et les items de collections : chaque
    // Freezable enfant doit être gelé ou du thread
    // courant (récursion), chaque DO non-Freezable du
    // thread courant. Un Freezable gelé est cohérent par
    // invariant du cadre (Freeze gèle les enfants). Une
    // lecture impossible (VerifyAccess) rend faux : le
    // transfert prend le relais. Les Expression sont
    // tolérées (la coercition de la DP porteuse se
    // ré-exécute à chaque mise à jour de binding ; un
    // enfant étranger produit par un binding interne
    // lève en synchrone dans le moteur de binding —
    // parité native, pas un crash Dispatcher).
    internal static bool Coherent(Freezable valeur)
        => Coherent(valeur, 0, new HashSet<Freezable>(Compat.ComparateurReference));

    private static bool Coherent(Freezable valeur, int profondeur, HashSet<Freezable> vus)
    {
        if (profondeur > 8) return false;
        if (!vus.Add(valeur)) return true;
        try
        {
            if (valeur.IsFrozen) return true;
            if (EstEtranger(valeur)) return false;
            if (valeur is System.Collections.IList liste)
            {
                foreach (object? item in liste)
                {
                    if (!ValeurCoherente(item, profondeur, vus)) return false;
                }
                // Défense en profondeur : une collection
                // Freezable peut aussi porter des valeurs
                // locales DP — les balayer aussi.
                LocalValueEnumerator enumerateurListe = valeur.GetLocalValueEnumerator();
                while (enumerateurListe.MoveNext())
                {
                    if (!ValeurCoherente(enumerateurListe.Current.Value, profondeur, vus))
                        return false;
                }
                return true;
            }
            LocalValueEnumerator enumerateur = valeur.GetLocalValueEnumerator();
            while (enumerateur.MoveNext())
            {
                if (!ValeurCoherente(enumerateur.Current.Value, profondeur, vus))
                    return false;
            }
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static bool ValeurCoherente(object? valeur, int profondeur, HashSet<Freezable> vus)
    {
        switch (valeur)
        {
            case null:
            case Expression:
                return true;
            case Freezable freezable:
                return Coherent(freezable, profondeur + 1, vus);
            case DependencyObject objet:
                // Face DependencySource (FUZZ-01, journal
                // local Samuel 2026-12-07 08:49) : WPF crée
                // la DependencySource d'un enfant DO sur le
                // thread du DO — un enfant étranger sous un
                // Freezable accepté lève ArgumentException
                // (« Création obligatoire de DependencySource
                // sur le même Thread ») à la consommation.
                // Tout enfant DO du sous-arbre accepté doit
                // donc être du thread courant (ou gelé,
                // traité par le cas Freezable ci-dessus) :
                // aucun DO étranger ne peut forcer une
                // DependencySource inter-thread.
                return !EstEtranger(objet);
            case Array tableau:
                foreach (object? element in tableau)
                {
                    if (!ValeurCoherente(element, profondeur, vus)) return false;
                }
                return true;
            default:
                return true;
        }
    }

    // Vrai si l'objet appartient à un autre Dispatcher
    // que le thread courant. Un Freezable gelé a un
    // Dispatcher null (partageable) : jamais étranger.
    // Dispatcher se lit sans VerifyAccess.
    internal static bool EstEtranger(System.Windows.Threading.DispatcherObject? valeur)
    {
        System.Windows.Threading.Dispatcher? proprietaire = valeur?.Dispatcher;
        return proprietaire != null
            && proprietaire != System.Windows.Threading.Dispatcher.CurrentDispatcher;
    }

    // Transfert d'un Freezable étranger vers le thread
    // courant, en copie gelée (l'original n'est jamais
    // gelé). Deux voies, dans l'ordre :
    // 1. Marshal sur le thread propriétaire (gelé =
    //    partageable tel quel ; sinon GetAsFrozen,
    //    repli Clone+Freeze), délai borné 250 ms.
    // 2. Instantané reconstruit sur le thread courant
    //    (thread propriétaire mort ou qui ne pompe pas,
    //    ex. threadpool) : valeurs locales relues sans
    //    GetValue (qui lève VerifyAccess — la cause du
    //    crash FUZZ-01 du run CI 2026-12-07 : l'ancien
    //    repli XamlWriter.Save levait et l'original
    //    atteignait le rendu).
    // Échec des deux voies : false — l'appelant refuse
    // la pose (UnsetValue), l'original ne passe jamais.
    // Mémo source -> copie d'un transfert : un
    // sous-Freezable partagé (même pinceau dans deux
    // propriétés) réutilise sa copie au lieu d'échouer,
    // et un cycle rend le refus propre. Cache inter-
    // poses (ConditionalWeakTable) : un transfert par
    // instantané ou un refus (thread propriétaire mort
    // ou qui ne pompe pas) est stable — le reposer ne
    // repaie pas le délai de marshal. Un transfert par
    // marshal sur thread vivant n'est pas caché : si le
    // consommateur mute l'original et le repose, la
    // copie fraîche gagne.
    private sealed class BoiteTransfert
    {
        internal bool Succes;
        internal Freezable? Resultat;
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Freezable, BoiteTransfert>
        CacheTransferts = new();

    private static Dictionary<Freezable, Freezable?> NouveauMemo() =>
        new(Compat.ComparateurReference);

    private static bool EssayerTransferer(
        Freezable valeur, int profondeur, Dictionary<Freezable, Freezable?> memo, out Freezable? transfere)
    {
        transfere = null;
        if (profondeur > 8) return false;
        if (memo.TryGetValue(valeur, out Freezable? deja))
        {
            transfere = deja;
            return deja != null;
        }
        memo[valeur] = null; // cycle : refus propre
        try
        {
            if (!EstEtranger(valeur) && Coherent(valeur))
            {
                transfere = valeur;
                memo[valeur] = transfere;
                return true;
            }
            // Même thread mais incohérent (enfant étranger
            // sous parent local) : l'instantané reconstruit
            // en profondeur — le marshal sur notre propre
            // Dispatcher bloquerait sans pomper.
            bool memeThread = !EstEtranger(valeur);
            if (profondeur == 0
                && CacheTransferts.TryGetValue(valeur, out BoiteTransfert? boite))
            {
                transfere = boite.Resultat;
                memo[valeur] = transfere;
                return boite.Succes;
            }
            if (!memeThread
                && TransfererSurProprietaire(valeur) is Freezable gele
                && Coherent(gele))
            {
                transfere = gele;
                memo[valeur] = transfere;
                return true;
            }
            // Marshal impossible (thread mort ou qui ne
            // pompe pas) : instantané ou refus, cachés.
            Freezable? reconstruit = ReconstruireInstantane(valeur, profondeur, memo);
            if (profondeur == 0)
            {
                CacheTransferts.AddOrUpdate(valeur, new BoiteTransfert
                {
                    Succes = reconstruit != null,
                    Resultat = reconstruit,
                });
            }
            if (reconstruit != null && Coherent(reconstruit))
            {
                transfere = reconstruit;
                memo[valeur] = transfere;
                return true;
            }
            if (reconstruit != null && profondeur == 0)
            {
                // Copie incohérente : le cache inter-poses
                // ne doit pas la resservir comme un succès.
                CacheTransferts.AddOrUpdate(valeur, new BoiteTransfert
                {
                    Succes = false,
                    Resultat = null,
                });
            }
        }
        catch { /* refus propre ci-dessous */ }
        System.Diagnostics.Trace.TraceWarning(
            $"FreezableHelper : Freezable inter-thread non transférable ({valeur.GetType().Name}), pose refusée (valeur précédente conservée).");
        return false;
    }


    // SEC lot C+D (THR-05) : cache d'échec de marshal par
    // Dispatcher propriétaire. Un thread qui ne pompe pas
    // coûtait le plein timeout (250 ms / 1 000 ms) à CHAQUE
    // valeur distincte posée (100 pinceaux étrangers = 25 s
    // de gel UI cumulé en coercitions). Après un timeout,
    // les marshals vers ce Dispatcher sont sautés pendant
    // 30 s (instantané/refus direct) ; un succès efface
    // l'échec. Clé faible : aucun Dispatcher retenu.
    private sealed class BoiteEchecMarshal { internal long JusquaTick; }
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<
        System.Windows.Threading.Dispatcher, BoiteEchecMarshal> EchecsMarshal = new();

    internal static bool MarshalBorne<T>(
        System.Windows.Threading.Dispatcher proprietaire,
        Func<T?> travail, int timeoutMs, out T? resultat) where T : class
    {
        resultat = null;
        if (proprietaire.HasShutdownStarted
            || proprietaire.Thread is not { IsAlive: true })
            return false;
        if (EchecsMarshal.TryGetValue(proprietaire, out BoiteEchecMarshal? echec)
            && Compat.TickCount64 < echec.JusquaTick)
            return false;
        try
        {
            var operation = proprietaire.BeginInvoke(travail);
            if (operation.Wait(TimeSpan.FromMilliseconds(timeoutMs))
                    == System.Windows.Threading.DispatcherOperationStatus.Completed
                && operation.Result is T valeur)
            {
                resultat = valeur;
                try { EchecsMarshal.Remove(proprietaire); } catch { /* au mieux */ }
                return true;
            }
            try { operation.Abort(); } catch { /* déjà terminée */ }
            // Timeout (pas un refus du travail : un résultat
            // null complété ne met pas le Dispatcher en
            // quarantaine, seul le non-démarrage/pendage).
            if (operation.Status != System.Windows.Threading.DispatcherOperationStatus.Completed)
            {
                EchecsMarshal.AddOrUpdate(proprietaire, new BoiteEchecMarshal
                {
                    JusquaTick = Compat.TickCount64 + 30_000,
                });
                System.Diagnostics.Trace.TraceWarning(
                    "FreezableHelper : marshal inter-thread en timeout ({0} ms), Dispatcher propriétaire en quarantaine 30 s (poses suivantes sans attente).",
                    timeoutMs);
            }
        }
        catch { /* refus propre chez l'appelant */ }
        return false;
    }

    private static Freezable? TransfererSurProprietaire(Freezable valeur)
    {
        System.Windows.Threading.Dispatcher? proprietaire = valeur.Dispatcher;
        if (proprietaire == null) return null;
        // THR-05 : marshal borné + quarantaine du Dispatcher
        // qui ne pompe pas (MarshalBorne).
        return MarshalBorne(proprietaire, new Func<Freezable?>(() =>
        {
            try
            {
                if (valeur.IsFrozen) return valeur;
                if (valeur.CanFreeze) return valeur.GetAsFrozen();
                Freezable copie = valeur.Clone();
                if (copie.CanFreeze) copie.Freeze();
                return copie.IsFrozen ? copie : null;
            }
            catch { return null; }
        }), 250, out Freezable? transfere) ? transfere : null;
    }

    // Reconstruction d'un Freezable du cadre à partir de
    // ses valeurs locales, sans GetValue (VerifyAccess).
    // Limitée aux types du cadre (PresentationCore /
    // PresentationFramework / WindowsBase) à constructeur
    // sans paramètre : aucun code consommateur ne tourne
    // sur le thread UI pendant la coercition. Toute
    // valeur non transférable (expression, DO non
    // Freezable, collection illisible, DP en lecture
    // seule) fait échouer l'instantané entier : refus
    // propre, jamais une copie partielle silencieuse.
    private static Freezable? ReconstruireInstantane(
        Freezable valeur, int profondeur, Dictionary<Freezable, Freezable?> memo)
    {
        Type type = valeur.GetType();
        // État hors DP (P15) : StreamGeometry (données de
        // flux) et BitmapImage (StreamSource) donneraient
        // une copie vide silencieuse — refus, le marshal
        // vivant reste la voie correcte.
        if (type == typeof(Media.StreamGeometry)
            || type == typeof(Media.Imaging.BitmapImage))
            return null;
        System.Reflection.Assembly asm = type.Assembly;
        if (asm != typeof(Media.SolidColorBrush).Assembly
            && asm != typeof(Controls.Control).Assembly
            && asm != typeof(DependencyObject).Assembly)
            return null;
        if (type.GetConstructor(Type.EmptyTypes) == null) return null;
        if (Activator.CreateInstance(type) is not Freezable copie) return null;

        // Collections Freezable (GradientStopCollection,
        // DoubleCollection…) : les items ne sont pas des
        // valeurs locales DP. Énumération gardée : sur un
        // thread étranger elle lève VerifyAccess — échec
        // propre (refus), jamais une collection vide
        // silencieuse à la place du contenu réel.
        if (valeur is System.Collections.IList liste && copie is System.Collections.IList copieListe)
        {
            try
            {
                foreach (object? item in liste)
                {
                    if (!TransfererValeur(item, profondeur, memo, out object? itemTransfere))
                        return null;
                    copieListe.Add(itemTransfere);
                }
            }
            catch { return null; }
        }
        else
        {
            List<(DependencyProperty Propriete, object? Valeur)> locales = LireValeursLocales(valeur);
            foreach ((DependencyProperty propriete, object? valeurLocale) in locales)
            {
                if (propriete.ReadOnly) return null;
                if (!TransfererValeur(valeurLocale, profondeur, memo, out object? transferee))
                    return null;
                try { copie.SetValue(propriete, transferee); }
                catch { return null; }
            }
        }
        try
        {
            if (copie.CanFreeze) copie.Freeze();
            return copie.IsFrozen ? copie : null;
        }
        catch { return null; }
    }

    private static bool TransfererValeur(
        object? valeur, int profondeur, Dictionary<Freezable, Freezable?> memo, out object? transferee)
    {
        transferee = null;
        switch (valeur)
        {
            case null:
                return true;
            case Freezable freezable:
                if (EssayerTransferer(freezable, profondeur + 1, memo, out Freezable? t))
                {
                    transferee = t;
                    return true;
                }
                return false;
            case Expression:
            case DependencyObject:
                // Expression (binding/animation) ou DO non
                // Freezable : non transférable par
                // instantané — refus propre.
                return false;
            case Array tableau:
                var copieTableau = Array.CreateInstance(
                    tableau.GetType().GetElementType()!, tableau.Length);
                for (int i = 0; i < tableau.Length; i++)
                {
                    if (!TransfererValeur(tableau.GetValue(i), profondeur, memo, out object? element))
                        return false;
                    copieTableau.SetValue(element, i);
                }
                transferee = copieTableau;
                return true;
            default:
                transferee = valeur;
                return true;
        }
    }

    // Valeurs locales d'un DependencyObject étranger,
    // relues sans GetValue. Voie publique d'abord
    // (GetLocalValueEnumerator) ; repli par réflexion
    // sur le stockage des valeurs effectives si
    // l'énumérateur refuse le thread étranger. Toute
    // lecture impossible rend une liste marquée par une
    // entrée Expression : l'instantané échoue proprement.
    private static List<(DependencyProperty, object?)> LireValeursLocales(DependencyObject valeur)
    {
        var locales = new List<(DependencyProperty, object?)>();
        try
        {
            LocalValueEnumerator enumerateur = valeur.GetLocalValueEnumerator();
            while (enumerateur.MoveNext())
            {
                LocalValueEntry entree = enumerateur.Current;
                if (entree.Property != null
                    && entree.Value != DependencyProperty.UnsetValue)
                    locales.Add((entree.Property, entree.Value));
            }
            // Énumérateur vide sur un Freezable étranger
            // (FUZZ-01 itération 3) : ne pas conclure à
            // une copie vide — le repli réflexion décide.
            if (locales.Count > 0) return locales;
        }
        catch { locales.Clear(); }
        try
        {
            System.Reflection.FieldInfo? champ = typeof(DependencyObject).GetField(
                "_effectiveValues",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (champ?.GetValue(valeur) is not Array entrees) throw new InvalidOperationException();
            var parIndex = new Dictionary<int, DependencyProperty>();
            System.Reflection.PropertyInfo? propIndexGlobal = typeof(DependencyProperty).GetProperty(
                "GlobalIndex",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.Instance);
            System.Reflection.FieldInfo? champIndexGlobal = typeof(DependencyProperty).GetField(
                "_globalIndex",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            for (Type? type = valeur.GetType(); type != null; type = type.BaseType)
            {
                foreach (System.Reflection.FieldInfo f in type.GetFields(
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
                {
                    if (f.GetValue(null) is not DependencyProperty dp) continue;
                    object? indexGlobal = propIndexGlobal?.GetValue(dp)
                        ?? champIndexGlobal?.GetValue(dp);
                    if (indexGlobal is int indexGlobalInt)
                        parIndex[indexGlobalInt] = dp;
                }
            }
            foreach (object? entreeBrute in entrees)
            {
                if (entreeBrute == null) continue;
                Type typeEntree = entreeBrute.GetType();
                object? indexBrut = null;
                object? valeurBrute = null;
                foreach (System.Reflection.FieldInfo champEntree in typeEntree.GetFields(
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public
                    | System.Reflection.BindingFlags.Instance))
                {
                    if (indexBrut == null
                        && Compat.Contient(champEntree.Name, "propertyIndex", StringComparison.OrdinalIgnoreCase)
                        && (champEntree.FieldType == typeof(short)
                            || champEntree.FieldType == typeof(int)
                            || champEntree.FieldType == typeof(long)
                            || champEntree.FieldType == typeof(ushort)
                            || champEntree.FieldType == typeof(uint)))
                        indexBrut = champEntree.GetValue(entreeBrute);
                    if (valeurBrute == null
                        && (champEntree.Name == "_value" || champEntree.Name == "Value"))
                        valeurBrute = champEntree.GetValue(entreeBrute);
                }
                if (indexBrut == null || valeurBrute == null) continue;
                if (valeurBrute == DependencyProperty.UnsetValue) continue;
                if (valeurBrute.GetType().Name == "ModifiedValue") throw new InvalidOperationException();
                int index = Convert.ToInt32(indexBrut);
                if (!parIndex.TryGetValue(index, out DependencyProperty? propriete))
                    throw new InvalidOperationException();
                locales.Add((propriete, valeurBrute));
            }
            // Réflexion vide (FUZZ-01 itération 4) : un
            // Freezable étranger sans valeur locale lue
            // donnerait une copie par défaut silencieuse
            // (couleur perdue au run CI 6) — échec propre,
            // le refus sûr conserve la précédente.
            if (locales.Count == 0) throw new InvalidOperationException();
            return locales;
        }
        catch
        {
            // Lecture impossible : entrée Expression =
            // échec propre de l'instantané.
            return new List<(DependencyProperty, object?)>
            {
                (UIElement.OpacityProperty, new System.Windows.Data.Binding()),
            };
        }
    }

    // Sérialisation XAML d'un DO non-Freezable (Style,
    // template) sur son thread propriétaire, bornée.
    // Le XAML est relu sur le thread courant : la copie
    // appartient au thread UI. Tout échec (thread mort,
    // threadpool qui ne pompe pas, objet non
    // sérialisable — EventSetter, BasedOn par
    // ressource…) rend null : refus propre.
    private static string? SerialiserSurProprietaire(System.Windows.Threading.DispatcherObject valeur)
    {
        System.Windows.Threading.Dispatcher? proprietaire = valeur.Dispatcher;
        if (proprietaire == null
            || proprietaire == System.Windows.Threading.Dispatcher.CurrentDispatcher)
        {
            try { return XamlWriter.Save(valeur); }
            catch { return null; }
        }
        // THR-05 : même marshal borné + quarantaine.
        return MarshalBorne(proprietaire, new Func<string?>(() =>
        {
            try { return XamlWriter.Save(valeur); }
            catch { return null; }
        }), 250, out string? xaml) ? xaml : null;
    }

    private static object? TransfererParXaml(System.Windows.Threading.DispatcherObject valeur, Type typeAttendu)
    {
        string? xaml = SerialiserSurProprietaire(valeur);
        if (xaml == null || xaml.Length > 1_000_000 || !XamlProfondeurSure(xaml)) return null;
        try
        {
            object? parse = XamlReader.Parse(xaml);
            return typeAttendu.IsInstanceOfType(parse) ? parse : null;
        }
        catch { return null; }
    }

    /// <summary>
    /// Coercition des DP Style (FUZZ-01) : un Style
    /// étranger stocké tel quel levait VerifyAccess au
    /// retrait (DoStyleInvalidations sur l'ancien Style)
    /// — crash au Dispatcher, pas un refus propre.
    /// Transfert par XAML sur le thread propriétaire,
    /// sinon refus (UnsetValue : Style précédent
    /// conservé). Un Style du thread courant passe tel
    /// quel.
    /// </summary>
    internal static object? CoercerStyle(DependencyObject d, object? baseValue)
    {
        if (baseValue is not Style style) return baseValue;
        if (!EstEtranger(style))
        {
            // Style local : BasedOn/ressources sûrs ET
            // valeurs de setters/triggers sûres (run CI
            // 23 : StyleProfondSur ne lisait pas les
            // setters — un Style local dont un Setter
            // porte un pinceau étranger passait la
            // coercition, puis Style.Seal natif levait
            // VerifyAccess en gelant le pinceau étranger
            // (SealIfSealable), crash au SetValue).
            // Reconstruction locale avec valeurs
            // Freezable transférées ; refus si un
            // maillon ne se transfère pas.
            if (ReconstruireStyleLocal(d, style, 0, new HashSet<Style>(), out bool modifie) is Style copieLocale)
                return modifie ? copieLocale : baseValue;
            System.Diagnostics.Trace.TraceWarning(
                "FreezableHelper : Style local à valeur inter-thread non transférable refusé (Style précédent conservé).");
            return DependencyProperty.UnsetValue;
        }
        if (TransfererParXaml(style, typeof(Style)) is Style copie
            && (copie.TargetType == null || copie.TargetType.IsAssignableFrom(d.GetType())))
            return copie;
        System.Diagnostics.Trace.TraceWarning(
            "FreezableHelper : Style inter-thread non transférable, pose refusée (Style précédent conservé).");
        return DependencyProperty.UnsetValue;
    }

    /// <summary>
    /// Coercition des DP template (DataTemplate,
    /// ControlTemplate, ItemsPanelTemplate) : même
    /// transfert XAML que Style, sinon refus propre —
    /// un template étranger levait au premier
    /// LoadContent pendant la mesure.
    /// </summary>
    internal static object? CoercerTemplate(DependencyObject d, object? baseValue)
    {
        if (baseValue is not FrameworkTemplate template) return baseValue;
        if (!EstEtranger(template))
        {
            if (TemplateProfondSur(template)) return baseValue;
            System.Diagnostics.Trace.TraceWarning(
                "FreezableHelper : template à valeur de fabrique inter-thread refusé (template précédent conservé).");
            return DependencyProperty.UnsetValue;
        }
        object? transfere = TransfererParXaml(template, template.GetType());
        if (transfere != null) return transfere;
        System.Diagnostics.Trace.TraceWarning(
            "FreezableHelper : template inter-thread non transférable, pose refusée (template précédent conservé).");
        return DependencyProperty.UnsetValue;
    }

    // Reconstruction d'un Style du thread courant avec
    // transfert des valeurs Freezable étrangères ou
    // incohérentes (setters, triggers, ressources,
    // chaîne BasedOn). Rend null = refus propre (un
    // maillon non transférable). modifie = vrai si au
    // moins une valeur a été remplacée par sa copie
    // transférée ; sinon l'original peut être conservé
    // tel quel (identité préservée pour les Styles
    // ordinaires). Lectures sur objets du thread
    // courant seulement ; un BasedOn étranger passe
    // par le transfert XAML existant.
    private static Style? ReconstruireStyleLocal(
        DependencyObject d, Style style, int profondeur, HashSet<Style> vus, out bool modifie)
    {
        modifie = false;
        try
        {
            if (profondeur > 64 || !vus.Add(style)) return null;
            Style? basedOnCopie = null;
            if (style.BasedOn is Style basedOn)
            {
                Style? source = EstEtranger(basedOn)
                    ? TransfererParXaml(basedOn, typeof(Style)) as Style
                    : basedOn;
                if (source == null) return null;
                basedOnCopie = ReconstruireStyleLocal(d, source, profondeur + 1, vus, out bool modifieBase);
                if (basedOnCopie == null) return null;
                modifie = modifieBase || !ReferenceEquals(source, basedOn);
            }
            var copie = new Style(style.TargetType, basedOnCopie);
            foreach (SetterBase setterBase in style.Setters)
            {
                if (setterBase is Setter setter)
                {
                    if (!TransfererValeurSetter(d, setter.Value, out object? valeur, out bool valeurModifiee))
                        return null;
                    modifie |= valeurModifiee;
                    copie.Setters.Add(new Setter(setter.Property, valeur, setter.TargetName));
                }
                else if (setterBase is EventSetter eventSetter)
                {
                    copie.Setters.Add(new EventSetter(eventSetter.Event, eventSetter.Handler));
                }
                else return null;
            }
            foreach (TriggerBase triggerBase in style.Triggers)
            {
                TriggerBase? triggerCopie = ReconstruireTrigger(d, triggerBase, out bool triggerModifie);
                if (triggerCopie == null) return null;
                modifie |= triggerModifie;
                copie.Triggers.Add(triggerCopie);
            }
            if (!CopierRessourcesStyle(d, style.Resources, copie.Resources, profondeur, vus, out bool ressourcesModifiees))
                return null;
            modifie |= ressourcesModifiees;
            return copie;
        }
        catch { return null; }
    }

    // Valeur de Setter : Freezable étranger/incohérent
    // transféré par la coercition Freezable partagée ;
    // toute autre valeur passe telle quelle (les DO
    // non-Freezable étrangers seront refusés ou
    // transférés par la coercition de la DP cible à
    // l'application du setter — Seal ne les touche pas).
    private static bool TransfererValeurSetter(
        DependencyObject d, object? valeur, out object? transferee, out bool modifiee)
    {
        transferee = valeur;
        modifiee = false;
        // DynamicResource en valeur de setter (même
        // mécanisme que le run CI 24) : à l'application
        // du Style, l'évaluation native lèverait
        // VerifyAccess (ListenForFreezableChanges) sur
        // une ressource Freezable étrangère — refus du
        // Style si la ressource résolue est étrangère
        // ou incohérente.
        if (valeur is DynamicResourceExtension ressourceDynamique)
        {
            object? resolue = null;
            try
            {
                if (d is FrameworkElement element)
                    resolue = element.TryFindResource(ressourceDynamique.ResourceKey);
                else if (d is FrameworkContentElement elementContenu)
                    resolue = elementContenu.TryFindResource(ressourceDynamique.ResourceKey);
            }
            catch { return false; }
            return resolue is not Freezable freezableResolu
                || (!EstEtranger(freezableResolu) && Coherent(freezableResolu));
        }
        if (valeur is not Freezable freezable) return true;
        if (!EstEtranger(freezable) && Coherent(freezable)) return true;
        object? resultat = Coercer(d, freezable);
        if (resultat == DependencyProperty.UnsetValue || resultat is not Freezable) return false;
        transferee = resultat;
        modifiee = true;
        return true;
    }

    private static TriggerBase? ReconstruireTrigger(
        DependencyObject d, TriggerBase triggerBase, out bool modifie)
    {
        modifie = false;
        try
        {
            switch (triggerBase)
            {
                case Trigger trigger:
                {
                    var copie = new Trigger { Property = trigger.Property, Value = trigger.Value, SourceName = trigger.SourceName };
                    if (!CopierSettersTrigger(d, trigger.Setters, copie.Setters, out bool m1)) return null;
                    if (!CopierActionsTrigger(d, trigger.EnterActions, copie.EnterActions, out bool m2)) return null;
                    if (!CopierActionsTrigger(d, trigger.ExitActions, copie.ExitActions, out bool m3)) return null;
                    modifie = m1 || m2 || m3;
                    return copie;
                }
                case MultiTrigger multi:
                {
                    var copie = new MultiTrigger();
                    foreach (Condition condition in multi.Conditions)
                        copie.Conditions.Add(new Condition(condition.Property, condition.Value, condition.SourceName));
                    if (!CopierSettersTrigger(d, multi.Setters, copie.Setters, out bool m1)) return null;
                    if (!CopierActionsTrigger(d, multi.EnterActions, copie.EnterActions, out bool m2)) return null;
                    if (!CopierActionsTrigger(d, multi.ExitActions, copie.ExitActions, out bool m3)) return null;
                    modifie = m1 || m2 || m3;
                    return copie;
                }
                case DataTrigger data:
                {
                    var copie = new DataTrigger { Binding = data.Binding, Value = data.Value };
                    if (!CopierSettersTrigger(d, data.Setters, copie.Setters, out bool m1)) return null;
                    if (!CopierActionsTrigger(d, data.EnterActions, copie.EnterActions, out bool m2)) return null;
                    if (!CopierActionsTrigger(d, data.ExitActions, copie.ExitActions, out bool m3)) return null;
                    modifie = m1 || m2 || m3;
                    return copie;
                }
                case MultiDataTrigger multiData:
                {
                    var copie = new MultiDataTrigger();
                    foreach (Condition condition in multiData.Conditions)
                        copie.Conditions.Add(new Condition(condition.Binding, condition.Value));
                    if (!CopierSettersTrigger(d, multiData.Setters, copie.Setters, out bool m1)) return null;
                    if (!CopierActionsTrigger(d, multiData.EnterActions, copie.EnterActions, out bool m2)) return null;
                    if (!CopierActionsTrigger(d, multiData.ExitActions, copie.ExitActions, out bool m3)) return null;
                    modifie = m1 || m2 || m3;
                    return copie;
                }
                case EventTrigger evenement:
                {
                    var copie = new EventTrigger { RoutedEvent = evenement.RoutedEvent, SourceName = evenement.SourceName };
                    if (!CopierActionsTrigger(d, evenement.Actions, copie.Actions, out bool m1)) return null;
                    modifie = m1;
                    return copie;
                }
                default:
                    return null;
            }
        }
        catch { return null; }
    }

    private static bool CopierSettersTrigger(
        DependencyObject d, SetterBaseCollection source, SetterBaseCollection cible, out bool modifie)
    {
        modifie = false;
        foreach (SetterBase setterBase in source)
        {
            if (setterBase is Setter setter)
            {
                if (!TransfererValeurSetter(d, setter.Value, out object? valeur, out bool valeurModifiee))
                    return false;
                modifie |= valeurModifiee;
                cible.Add(new Setter(setter.Property, valeur, setter.TargetName));
            }
            else if (setterBase is EventSetter eventSetter)
            {
                cible.Add(new EventSetter(eventSetter.Event, eventSetter.Handler));
            }
            else return false;
        }
        return true;
    }

    // Actions de trigger : un Storyboard étranger ou
    // incohérent est transféré comme tout Freezable ;
    // les autres actions locales passent telles
    // quelles ; une action étrangère non-Freezable
    // fait refuser le Style (Seal la toucherait).
    private static bool CopierActionsTrigger(
        DependencyObject d, TriggerActionCollection source, TriggerActionCollection cible, out bool modifie)
    {
        modifie = false;
        foreach (TriggerAction action in source)
        {
            if (action is System.Windows.Media.Animation.BeginStoryboard debut)
            {
                if (debut.Storyboard is System.Windows.Media.Animation.Storyboard storyboard)
                {
                    if (!TransfererValeurSetter(d, storyboard, out object? transfere, out bool valeurModifiee)
                        || transfere is not System.Windows.Media.Animation.Storyboard storyboardCopie)
                        return false;
                    modifie |= valeurModifiee;
                    cible.Add(new System.Windows.Media.Animation.BeginStoryboard { Storyboard = storyboardCopie, Name = debut.Name });
                }
                else
                {
                    cible.Add(new System.Windows.Media.Animation.BeginStoryboard { Name = debut.Name });
                }
            }
            else if (action is System.Windows.Threading.DispatcherObject objet && EstEtranger(objet))
            {
                return false;
            }
            else
            {
                cible.Add(action);
            }
        }
        return true;
    }

    private static bool CopierRessourcesStyle(
        DependencyObject d, ResourceDictionary source, ResourceDictionary cible,
        int profondeur, HashSet<Style> vus, out bool modifie)
    {
        modifie = false;
        try
        {
            foreach (System.Collections.DictionaryEntry entree in source)
            {
                object? valeur = entree.Value;
                if (valeur is Style styleValeur)
                {
                    Style? sourceStyle = EstEtranger(styleValeur)
                        ? TransfererParXaml(styleValeur, typeof(Style)) as Style
                        : styleValeur;
                    if (sourceStyle == null) return false;
                    Style? copieStyle = ReconstruireStyleLocal(d, sourceStyle, profondeur + 1, vus, out bool styleModifie);
                    if (copieStyle == null) return false;
                    modifie |= styleModifie || !ReferenceEquals(sourceStyle, styleValeur);
                    cible[entree.Key] = styleModifie || !ReferenceEquals(sourceStyle, styleValeur) ? copieStyle : styleValeur;
                }
                else if (valeur is Freezable freezable)
                {
                    if (!TransfererValeurSetter(d, freezable, out object? transferee, out bool valeurModifiee))
                        return false;
                    modifie |= valeurModifiee;
                    cible[entree.Key] = transferee;
                }
                else if (valeur is System.Windows.Threading.DispatcherObject objet && EstEtranger(objet))
                {
                    return false;
                }
                else
                {
                    cible[entree.Key] = valeur;
                }
            }
            foreach (ResourceDictionary fusionne in source.MergedDictionaries)
            {
                var copieFusionne = new ResourceDictionary();
                if (!CopierRessourcesStyle(d, fusionne, copieFusionne, profondeur, vus, out bool fusionModifiee))
                    return false;
                modifie |= fusionModifiee;
                cible.MergedDictionaries.Add(fusionModifiee ? copieFusionne : fusionne);
            }
            return true;
        }
        catch { return false; }
    }

    // Balayage profond d'un Style du thread courant
    // (P11) : chaîne BasedOn (cap 64) et ressources
    // (cap 512 noeuds) — un BasedOn étranger fait
    // refuser le Style entier (un Save mixte lèverait
    // de toute façon). Lectures seulement sur objets
    // du thread courant : arrêt au premier étranger.
    private static bool StyleProfondSur(Style style)
    {
        int profondeur = 0;
        for (Style? courant = style; courant != null; courant = courant.BasedOn)
        {
            if (++profondeur > 64) return false;
            if (EstEtranger(courant)) return false;
            if (!RessourcesSures(courant.Resources, 512)) return false;
        }
        return true;
    }

    private static bool RessourcesSures(ResourceDictionary? dictionnaire, int cap)
    {
        if (dictionnaire == null) return true;
        int compte = 0;
        var pile = new Stack<ResourceDictionary>();
        pile.Push(dictionnaire);
        while (pile.Count > 0)
        {
            ResourceDictionary courant = pile.Pop();
            // ResourceDictionary n'est pas un DispatcherObject :
            // ce sont ses valeurs DO étrangères qui comptent.
            foreach (object? valeur in courant.Values)
            {
                if (++compte > cap) return false;
                if (valeur is System.Windows.Threading.DispatcherObject objet
                    && EstEtranger(objet))
                    return false;
                if (valeur is Style styleValeur && !StyleProfondSur(styleValeur))
                    return false;
            }
            foreach (ResourceDictionary fusionne in courant.MergedDictionaries)
                pile.Push(fusionne);
        }
        return true;
    }

    // Balayage d'un template du thread courant (P12) :
    // valeurs de fabrique étrangères (SetValue de
    // FrameworkElementFactory ne passe par aucun
    // EnsureConsistentDispatchers) et ressources.
    // Arbre via FirstChild/NextSibling publics, valeurs
    // via le champ interne _propertyValues (stable
    // depuis .NET Framework ; introuvable = fail-open
    // journalisé, le filet Windows discrimine).
    private static bool TemplateProfondSur(FrameworkTemplate template)
    {
        if (!RessourcesSures(template.Resources, 512)) return false;
        FrameworkElementFactory? racine = template.VisualTree;
        if (racine == null) return true;
        System.Reflection.FieldInfo? champValeurs = typeof(FrameworkElementFactory).GetField(
            "_propertyValues",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (champValeurs == null)
        {
            System.Diagnostics.Trace.TraceWarning(
                "FreezableHelper : _propertyValues introuvable, balayage template partiel.");
            return true;
        }
        int noeuds = 0;
        var pile = new Stack<(FrameworkElementFactory Fabrique, int Profondeur)>();
        pile.Push((racine, 0));
        while (pile.Count > 0)
        {
            (FrameworkElementFactory fabrique, int profondeur) = pile.Pop();
            if (profondeur > 128 || ++noeuds > 4096) return false;
            if (champValeurs.GetValue(fabrique) is System.Collections.IEnumerable valeurs)
            {
                foreach (object? valeurFabrique in valeurs)
                {
                    object? valeur = valeurFabrique?.GetType().GetField("Value",
                        System.Reflection.BindingFlags.NonPublic
                        | System.Reflection.BindingFlags.Public
                        | System.Reflection.BindingFlags.Instance)?.GetValue(valeurFabrique);
                    if (valeur is System.Windows.Threading.DispatcherObject objet
                        && EstEtranger(objet))
                        return false;
                }
            }
            for (FrameworkElementFactory? enfant = fabrique.FirstChild;
                 enfant != null; enfant = enfant.NextSibling)
                pile.Push((enfant, profondeur + 1));
        }
        return true;
    }

    // Scan d'imbrication XAML avant Parse (P18) :
    // profondeur bornée 256, sinon refus (un
    // StackOverflow du parseur n'est pas rattrapable).
    private static bool XamlProfondeurSure(string xaml)
    {
        try
        {
            using var lecteur = System.Xml.XmlReader.Create(
                new System.IO.StringReader(xaml),
                new System.Xml.XmlReaderSettings { DtdProcessing = System.Xml.DtdProcessing.Prohibit });
            int profondeur = 0;
            while (lecteur.Read())
            {
                if (lecteur.NodeType == System.Xml.XmlNodeType.Element && !lecteur.IsEmptyElement)
                {
                    if (++profondeur > 256) return false;
                }
                else if (lecteur.NodeType == System.Xml.XmlNodeType.EndElement)
                {
                    profondeur--;
                }
            }
            return true;
        }
        catch { return false; }
    }

    /// <summary>
    /// Coercition des sélecteurs (DataTemplateSelector,
    /// StyleSelector) : un sélecteur étranger est appelé
    /// pendant la mesure et ses lectures DP lèvent
    /// VerifyAccess — refus propre (un comportement ne
    /// se transfère pas).
    /// </summary>
    internal static object? CoercerSelecteur(DependencyObject d, object? baseValue) =>
        CoercerSelecteurTemplate(d, baseValue);

    /// <summary>
    /// Coercition des DP de contenu (Content, Header,
    /// ToolTip, contenus librairie) : un Freezable
    /// étranger est transféré comme sur les DP
    /// Freezable ; tout autre DO étranger (élément
    /// visuel surtout) est refusé — l'ajout à l'arbre
    /// visuel levait VerifyAccess au layout.
    /// </summary>
    internal static object? CoercerContenu(DependencyObject d, object? baseValue)
    {
        if (baseValue is Freezable) return Coercer(d, baseValue);
        if (baseValue is System.Windows.Threading.DispatcherObject objet && EstEtranger(objet))
        {
            System.Diagnostics.Trace.TraceWarning(
                "FreezableHelper : contenu inter-thread refusé (contenu précédent conservé).");
            return DependencyProperty.UnsetValue;
        }
        // Contenu plain hostile : un objet dont ToString lève
        // atteint la mesure (ContentPresenter convertit le contenu
        // en texte) et lève au layout. Sonde gardée à la coercition
        // : ToString qui lève = refus propre (contenu précédent
        // conservé), jamais un throw en Measure.
        if (baseValue != null && baseValue is not string
            && baseValue is not System.Windows.Threading.DispatcherObject)
        {
            try { _ = baseValue.ToString(); }
            catch
            {
                System.Diagnostics.Trace.TraceWarning(
                    "FreezableHelper : contenu à ToString hostile refusé (contenu précédent conservé).");
                return DependencyProperty.UnsetValue;
            }
        }
        return baseValue;
    }

    /// <summary>
    /// CoerceValueCallback partagé des DP Freezable :
    /// transfert en copie gelée, ou refus propre
    /// (UnsetValue) si le transfert échoue — l'original
    /// étranger ne passe jamais (FUZZ-01).
    /// </summary>
    internal static object? Coercer(DependencyObject d, object? baseValue)
    {
        if (baseValue is not Freezable freezable) return baseValue;
        if (!EstEtranger(freezable) && Coherent(freezable)) return baseValue;
        // Transfert accepté seulement gelé (partageable) ou
        // cohérent de bout en bout : un original étranger
        // ou une copie incohérente ne doit jamais atteindre
        // le rendu (FUZZ-01, EnsureConsistentDispatchers).
        return EssayerTransferer(freezable, 0, NouveauMemo(), out Freezable? transfere)
            && transfere != null
            && (transfere.IsFrozen || Coherent(transfere))
            ? transfere
            : DependencyProperty.UnsetValue;
    }

    // Refus à valeur sûre explicite (FUZZ-01 itération
    // 3, run CI 5) : le diag a nommé le maillon —
    // Background héritée gardait l'original étranger
    // comme valeur effective après un refus par
    // UnsetValue (HeaderBackground, transférée par
    // marshal, était gelée). Un refus ne doit jamais
    // dépendre de la sémantique d'UnsetValue : la
    // coercition rend explicitement l'ancienne valeur
    // effective (sûre), sinon le défaut des
    // métadonnées (sûr), sinon null. Les coeurs
    // Coercer/CoercerStyle/... gardent UnsetValue en
    // interne ; les fabriques Pour(dp) le convertissent.
    internal static object? RefusSur(DependencyProperty? dp, object? resultat, DependencyObject d)
        => resultat == DependencyProperty.UnsetValue
            ? dp == null ? null : ValeurSureRefus(d, dp)
            : resultat;

    // Fabriques par DP : le champ DP est encore null
    // pendant sa propre initialisation statique — la
    // résolution est paresseuse (lambda évaluée à la
    // première coercition, champ assigné).
    private static CoerceValueCallback Pour(
        Func<DependencyProperty?> dp, CoerceValueCallback coeur)
        => (d, v) => RefusSur(dp(), coeur(d, v), d);

    internal static object? ValeurSureRefus(DependencyObject d, DependencyProperty dp)
    {
        try
        {
            object? actuel = d.GetValue(dp);
            if (actuel is Freezable freezable
                && (EstEtranger(freezable) || !Coherent(freezable)))
            {
                // Ancienne effective elle-même unsafe :
                // repli sur le défaut ci-dessous.
            }
            else if (actuel is System.Windows.Threading.DispatcherObject objet
                && EstEtranger(objet))
            {
            }
            else
            {
                return actuel;
            }
        }
        catch { /* repli défaut ci-dessous */ }
        try
        {
            object? defaut = dp.GetMetadata(d.GetType()).DefaultValue;
            if (defaut is Freezable defautFreezable
                && (EstEtranger(defautFreezable) || !Coherent(defautFreezable)))
                return null;
            if (defaut is System.Windows.Threading.DispatcherObject defautObjet
                && EstEtranger(defautObjet))
                return null;
            return defaut;
        }
        catch { return null; }
    }

    internal static CoerceValueCallback CoercerPour(Func<DependencyProperty?> dp)
        => Pour(dp, Coercer);

    internal static CoerceValueCallback CoercerContenuPour(Func<DependencyProperty?> dp)
        => Pour(dp, CoercerContenu);

    internal static CoerceValueCallback CoercerTemplatePour(Func<DependencyProperty?> dp)
        => Pour(dp, CoercerTemplate);

    internal static CoerceValueCallback CoercerSelecteurPour(Func<DependencyProperty?> dp)
        => Pour(dp, CoercerSelecteur);

    /// <summary>
    /// Pose la coercition de transfert sur les DP Freezable
    /// héritées d'un contrôle (Background, BorderBrush,
    /// Foreground, OpacityMask, Effect, RenderTransform,
    /// Clip) : OverrideMetadata qui recopie les
    /// métadonnées effectives actuelles (défaut, flags,
    /// callback, coercition existante composée) et ajoute
    /// le transfert en dernier. À appeler une fois par type,
    /// dans le constructeur statique, avant toute instance.
    /// Sans elle, Background=« pinceau d'arrière-plan »
    /// plantait au rendu comme sur un contrôle natif.
    /// </summary>
    // FUZZ-01 itération 7b : filet par instance via
    // OnPropertyChanged (remplace AddValueChanged de
    // l'itération 6 — fuite VIE-01 plateau 1650/1650
    // au run CI 9 : le tracker du descripteur retient
    // l'instance sans RemoveValueChanged). Chaque
    // contrôle surcharge OnPropertyChanged et appelle
    // TransfertHeriteSurChangement : aucun abonnement,
    // aucune rétention. Le transfert re-pose en
    // synchrone, pendant le changement et avant
    // layout/rendu, la valeur transférée ou refusée
    // sûre. Borne d'oscillation : si un binding
    // re-pose la même référence étrangère après
    // transfert (réévaluation DataBind), après 3
    // re-poses la valeur transférée est posée par
    // SetValue (binding rompu, déviation documentée :
    // une source étrangère ne peut pas être honorée,
    // le natif crasherait au rendu) — la famine de la
    // pompe Background par oscillation est fermée.
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<DependencyObject, Dictionary<DependencyProperty, (object Reference, int Compte)>>
        _reposesHeritees = new();

    private static readonly (DependencyProperty Dp, CoerceValueCallback Coercion)[] _dpsTransfertHerite =
    {
        (Controls.Control.BackgroundProperty, Coercer),
        (Controls.Control.BorderBrushProperty, Coercer),
        (Controls.Control.ForegroundProperty, Coercer),
        (UIElement.OpacityMaskProperty, Coercer),
        (UIElement.EffectProperty, Coercer),
        (UIElement.RenderTransformProperty, Coercer),
        (UIElement.ClipProperty, Coercer),
        (UIElement.CacheModeProperty, Coercer),
        (FrameworkElement.LayoutTransformProperty, Coercer),
        (FrameworkElement.StyleProperty, CoercerStyle),
        (FrameworkElement.FocusVisualStyleProperty, CoercerStyle),
        (FrameworkElement.DataContextProperty, CoercerContenu),
        (Controls.Control.TemplateProperty, CoercerTemplate),
        (Controls.ContentControl.ContentProperty, CoercerContenu),
        (Controls.ContentControl.ContentTemplateProperty, CoercerTemplate),
        (Controls.ContentControl.ContentTemplateSelectorProperty, CoercerSelecteurTemplateContenu),
        (Controls.HeaderedContentControl.HeaderProperty, CoercerContenu),
        (Controls.HeaderedContentControl.HeaderTemplateProperty, CoercerTemplate),
        (Controls.HeaderedContentControl.HeaderTemplateSelectorProperty, CoercerSelecteurTemplate),
        (Controls.HeaderedItemsControl.HeaderProperty, CoercerContenu),
        (Controls.HeaderedItemsControl.HeaderTemplateProperty, CoercerTemplate),
        (Controls.HeaderedItemsControl.HeaderTemplateSelectorProperty, CoercerSelecteurTemplate),
        (Controls.ItemsControl.ItemTemplateProperty, CoercerTemplate),
        (Controls.ItemsControl.ItemTemplateSelectorProperty, CoercerSelecteurTemplate),
        (Controls.ItemsControl.ItemsPanelProperty, CoercerTemplate),
        (Controls.ItemsControl.ItemContainerStyleProperty, CoercerStyleConteneur),
        (Controls.ItemsControl.ItemContainerStyleSelectorProperty, CoercerSelecteurStyle),
        (FrameworkElement.ToolTipProperty, CoercerContenu),
        (FrameworkElement.ContextMenuProperty, CoercerContenu),
        (FrameworkElement.InputScopeProperty, CoercerContenu),
        (FrameworkElement.BindingGroupProperty, CoercerContenu),
        (Controls.ItemsControl.ItemBindingGroupProperty, CoercerContenu),
        (Controls.ItemsControl.ItemsSourceProperty, CoercerContenu),
        (Controls.ItemsControl.GroupStyleSelectorProperty, CoercerGroupeSelecteur),
        (System.Windows.Documents.TextElement.BackgroundProperty, Coercer),
        (System.Windows.Documents.TextElement.TextEffectsProperty, Coercer),
        (Controls.Validation.ErrorTemplateProperty, CoercerTemplate),
        (Controls.Validation.ValidationAdornerSiteProperty, CoercerContenu),
    };

    internal static void TransfertHeriteSurChangement(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        foreach ((DependencyProperty dp, CoerceValueCallback coercion) in _dpsTransfertHerite)
        {
            if (dp != e.Property) continue;
            object? resultat = RefusSur(dp, coercion(d, e.NewValue), d);
            if (ReferenceEquals(resultat, e.NewValue)) return;
            var compteurs = _reposesHeritees.GetOrCreateValue(d);
            int compte = 1;
            if (e.NewValue != null
                && compteurs.TryGetValue(dp, out (object Reference, int Compte) precedent)
                && ReferenceEquals(precedent.Reference, e.NewValue))
                compte = precedent.Compte + 1;
            if (e.NewValue != null)
                compteurs[dp] = (e.NewValue, compte);
            if (compte > 3)
            {
                System.Diagnostics.Trace.TraceWarning(
                    $"FreezableHelper : oscillation de transfert hérité sur {dp.Name} ({compte} re-poses de la même référence étrangère) — valeur transférée posée par SetValue, binding rompu.");
                d.SetValue(dp, resultat);
            }
            else
                d.SetCurrentValue(dp, resultat);
            return;
        }
    }

    internal static void AppliquerCoercitionHeritees(Type type)
    {
        CoercerHeritee(Controls.Control.BackgroundProperty, type);
        CoercerHeritee(Controls.Control.BorderBrushProperty, type);
        CoercerHeritee(Controls.Control.ForegroundProperty, type);
        CoercerHeritee(UIElement.OpacityMaskProperty, type);
        CoercerHeritee(UIElement.EffectProperty, type);
        CoercerHeritee(UIElement.RenderTransformProperty, type);
        CoercerHeritee(UIElement.ClipProperty, type);
        CoercerHeritee(UIElement.CacheModeProperty, type);
        CoercerHeritee(FrameworkElement.LayoutTransformProperty, type);
        // DO non-Freezable (FUZZ-01) : Style, templates,
        // sélecteurs et contenus étrangers sont
        // transférés ou refusés à la pose, jamais
        // stockés tels quels. Chaque coercition est
        // gardée par le type propriétaire de la DP
        // (CoercerHeriteeAvec) : un contrôle qui
        // n'hérite pas de la DP n'est pas touché.
        CoercerHeriteeAvec(FrameworkElement.StyleProperty, type, CoercerStyle);
        CoercerHeriteeAvec(FrameworkElement.FocusVisualStyleProperty, type, CoercerStyle);
        CoercerHeriteeAvec(FrameworkElement.DataContextProperty, type, CoercerContenu);
        CoercerHeriteeAvec(Controls.Control.TemplateProperty, type, CoercerTemplate);
        CoercerHeriteeAvec(Controls.ContentControl.ContentProperty, type, CoercerContenu);
        CoercerHeriteeAvec(Controls.ContentControl.ContentTemplateProperty, type, CoercerTemplate);
        CoercerHeriteeAvec(Controls.ContentControl.ContentTemplateSelectorProperty, type, CoercerSelecteurTemplateContenu);
        CoercerHeriteeAvec(Controls.HeaderedContentControl.HeaderProperty, type, CoercerContenu);
        CoercerHeriteeAvec(Controls.HeaderedContentControl.HeaderTemplateProperty, type, CoercerTemplate);
        CoercerHeriteeAvec(Controls.HeaderedContentControl.HeaderTemplateSelectorProperty, type, CoercerSelecteurTemplate);
        CoercerHeriteeAvec(Controls.HeaderedItemsControl.HeaderProperty, type, CoercerContenu);
        CoercerHeriteeAvec(Controls.HeaderedItemsControl.HeaderTemplateProperty, type, CoercerTemplate);
        CoercerHeriteeAvec(Controls.HeaderedItemsControl.HeaderTemplateSelectorProperty, type, CoercerSelecteurTemplate);
        CoercerHeriteeAvec(Controls.ItemsControl.ItemTemplateProperty, type, CoercerTemplate);
        CoercerHeriteeAvec(Controls.ItemsControl.ItemTemplateSelectorProperty, type, CoercerSelecteurTemplate);
        CoercerHeriteeAvec(Controls.ItemsControl.ItemsPanelProperty, type, CoercerTemplate);
        CoercerHeriteeAvec(Controls.ItemsControl.ItemContainerStyleProperty, type, CoercerStyleConteneur);
        CoercerHeriteeAvec(Controls.ItemsControl.ItemContainerStyleSelectorProperty, type, CoercerSelecteurStyle);
        CoercerHeriteeAvec(FrameworkElement.ToolTipProperty, type, CoercerContenu);
        CoercerHeriteeAvec(FrameworkElement.ContextMenuProperty, type, CoercerContenu);
        CoercerHeriteeAvec(FrameworkElement.InputScopeProperty, type, CoercerContenu);
        CoercerHeriteeAvec(FrameworkElement.BindingGroupProperty, type, CoercerContenu);
        CoercerHeriteeAvec(Controls.ItemsControl.ItemBindingGroupProperty, type, CoercerContenu);
        CoercerHeriteeAvec(Controls.ItemsControl.ItemsSourceProperty, type, CoercerContenu);
        // Formats composites hérités (audit entrées hostiles
        // 2027-01-01, F01) : « {0,-100000000} » ou
        // « {0:F100000000} » en ItemStringFormat/
        // ContentStringFormat/HeaderStringFormat produisait
        // 100 M de caractères par item, appliqués par le
        // présentateur natif sans passer par nos gardes. Un
        // format amplificateur devient null en valeur
        // effective (texte brut), la source garde sa valeur.
        CoercerHeriteeAvec(Controls.ContentControl.ContentStringFormatProperty, type, BornesSecurite.CoercerFormatComposite);
        CoercerHeriteeAvec(Controls.HeaderedContentControl.HeaderStringFormatProperty, type, BornesSecurite.CoercerFormatComposite);
        CoercerHeriteeAvec(Controls.ItemsControl.ItemStringFormatProperty, type, BornesSecurite.CoercerFormatComposite);
        // Tailles minimales héritées (F07) : MinWidth=1e308
        // donnait un DesiredSize que le parent additionnait
        // jusqu'à +Infini (crash de Measure). Valeur effective
        // plafonnée à TailleLayoutMax, NaN gardé (natif).
        CoercerHeriteeAvec(FrameworkElement.MinWidthProperty, type, BornesSecurite.CoercerTailleMinimale);
        CoercerHeriteeAvec(FrameworkElement.MinHeightProperty, type, BornesSecurite.CoercerTailleMinimale);
        CoercerHeriteeAvec(Controls.ItemsControl.GroupStyleSelectorProperty, type, CoercerGroupeSelecteur);
        CoercerHeritee(Controls.Primitives.TextBoxBase.SelectionBrushProperty, type);
#if !NETFRAMEWORK
        // SelectionTextBrush : absent du WPF Framework (dégradation assumée).
        CoercerHeritee(Controls.Primitives.TextBoxBase.SelectionTextBrushProperty, type);
#endif
        CoercerHeritee(Controls.Primitives.TextBoxBase.CaretBrushProperty, type);
        CoercerHeritee(Controls.Slider.TicksProperty, type);
        // Attachées (OwnerType étranger au type) : la
        // coercion couvre aussi les valeurs héritées
        // d'un ancêtre natif (TextElement.Background posé
        // sur la Window atteint les TextBlock du
        // template).
        CoercerHeriteeAttachee(System.Windows.Documents.TextElement.BackgroundProperty, type, Coercer);
        // TextDecorations : DP Inline/TextBlock non attachée,
        // impossible à poser ou hériter sur nos contrôles
        // (les TextBlock de template consommateur = parité native).
        CoercerHeriteeAttachee(System.Windows.Documents.TextElement.TextEffectsProperty, type, Coercer);
        CoercerHeriteeAttachee(Controls.Validation.ErrorTemplateProperty, type, CoercerTemplate);
        CoercerHeriteeAttachee(Controls.Validation.ValidationAdornerSiteProperty, type, CoercerContenu);
        CoercerHeriteeAttachee(Controls.ToolTipService.PlacementTargetProperty, type, CoercerContenu);
        CoercerHeriteeAttachee(Controls.ContextMenuService.PlacementTargetProperty, type, CoercerContenu);
    }

    private static void CoercerHeriteeAttachee(
        DependencyProperty dp, Type type, CoerceValueCallback coercion)
    {
        PropertyMetadata actuel = type.BaseType != null
            ? dp.GetMetadata(type.BaseType)
            : dp.GetMetadata(dp.OwnerType);
        CoerceValueCallback? existante = actuel.CoerceValueCallback;
        CoerceValueCallback composee =
            (d, v) => RefusSur(dp, coercion(d, existante != null ? existante(d, v) : v), d);
        // PropertyChangedCallback null : Merge combine
        // le callback de base avec le nouveau — repasser
        // le callback effectif le dupliquerait. Le filet
        // PC composé de l'itération 5 est retiré
        // (itération 7a, runs CI 8/9 : A/B propre — run 7
        // sans filet PC = 0 GEL, runs 8/9 avec = GELs par
        // famine de la pompe Background ; posé par le
        // même canal métadonnées que la coercition
        // absente, il n'interceptait rien et sa re-pose
        // synchrone affamait le layout). Le transfert
        // hérité vit dans le filet par instance.
        FrameworkPropertyMetadata nouvelles = actuel is FrameworkPropertyMetadata cadre
            ? new FrameworkPropertyMetadata(
                cadre.DefaultValue, LireFlags(cadre), null, composee,
                cadre.IsAnimationProhibited, cadre.DefaultUpdateSourceTrigger)
            : new FrameworkPropertyMetadata(
                actuel.DefaultValue, FrameworkPropertyMetadataOptions.None, null, composee);
        try { dp.AddOwner(type, nouvelles); }
        catch { dp.OverrideMetadata(type, nouvelles); }
    }

    /// <summary>
    /// Coercition ItemContainerStyle (P13) : la cible
    /// validée est le type du conteneur, pas celui du
    /// contrôle.
    /// </summary>
    internal static object? CoercerStyleConteneur(DependencyObject d, object? baseValue)
    {
        if (baseValue is not Style style) return baseValue;
        if (!EstEtranger(style))
        {
            // Même reconstruction que CoercerStyle : un
            // ItemContainerStyle local dont un Setter porte un Freezable
            // étranger levait au Seal natif à l'application.
            if (ReconstruireStyleLocal(d, style, 0, new HashSet<Style>(), out bool modifie) is Style copieLocale)
                return modifie ? copieLocale : baseValue;
            return DependencyProperty.UnsetValue;
        }
        if (TransfererParXaml(style, typeof(Style)) is Style copie
            && (copie.TargetType == null
                || copie.TargetType.IsAssignableFrom(TypeConteneur(d))))
            return copie;
        System.Diagnostics.Trace.TraceWarning(
            "FreezableHelper : ItemContainerStyle inter-thread non transférable, pose refusée.");
        return DependencyProperty.UnsetValue;
    }

    private static Type TypeConteneur(DependencyObject d) => d switch
    {
        Controls.TabControl => typeof(Controls.TabItem),
        Controls.ListBox => typeof(Controls.ListBoxItem),
        _ => typeof(FrameworkElement),
    };

    // Wrappers de sélecteurs (P10) : le retour d'un
    // sélecteur consommateur (Style/template étranger)
    // est transféré ou refusé (null = repli natif)
    // avant que le natif ne l'applique. L'identité du
    // sélecteur relu change (wrapper délégant) —
    // déviation documentée, le sélecteur librairie
    // gardé n'est jamais wrappé.
    private sealed class SelecteurTemplateDelegant : DataTemplateSelector
    {
        private readonly DataTemplateSelector _interne;
        internal SelecteurTemplateDelegant(DataTemplateSelector interne) => _interne = interne;
        internal DataTemplateSelector Interne => _interne;
        public override DataTemplate? SelectTemplate(object item, DependencyObject container)
        {
            DataTemplate? resultat;
            try { resultat = _interne.SelectTemplate(item, container); }
            catch { return null; }
            if (resultat == null || !EstEtranger(resultat)) return resultat;
            return TransfererParXaml(resultat, resultat.GetType()) as DataTemplate;
        }
    }

    private sealed class SelecteurStyleDelegant : StyleSelector
    {
        private readonly StyleSelector _interne;
        internal SelecteurStyleDelegant(StyleSelector interne) => _interne = interne;
        internal StyleSelector Interne => _interne;
        public override Style? SelectStyle(object item, DependencyObject container)
        {
            Style? resultat;
            try { resultat = _interne.SelectStyle(item, container); }
            catch { return null; }
            if (resultat == null) return null;
            if (!EstEtranger(resultat)) return StyleProfondSur(resultat) ? resultat : null;
            return TransfererParXaml(resultat, typeof(Style)) as Style;
        }
    }

    internal static object? CoercerSelecteurTemplate(DependencyObject d, object? baseValue)
        => CoercerSelecteurTemplateInterne(d, baseValue, emballerBase: true);

    // Variante contenu : la DP
    // ContentControl.ContentTemplateSelectorProperty transmet le
    // sélecteur du contrôle au présentateur par TemplateBinding,
    // et la parité native exige l'identité du sélecteur relu sur
    // le présentateur (preuve sentinelle TPL-06/07 : un
    // DataTemplateSelector de base posé sur le parent doit se
    // relire tel quel sur le présentateur). Emballé, le type de
    // base cassait cette identité alors que le TemplateBinding
    // transmettait — les deux scénarios échouaient sur la même
    // phrase. Le type de base est inerte (SelectTemplate rend
    // toujours null, aucun état, aucune affinité Dispatcher :
    // l'appeler sur le thread UI est sûr même créé en
    // arrière-plan) et ses seuls risques fonctionnels (throw,
    // retour étranger) sont impossibles sans dérivation ; les
    // dérivés gardent le traitement ci-dessous, et
    // GuardedContentPresenter attrape leurs throws au site
    // d'appel (ChooseTemplate gardé). Le proxy ReferenceEquals
    // de FUZZ-01 reste porté par ItemTemplateSelector, qui garde
    // l'emballage.
    internal static object? CoercerSelecteurTemplateContenu(DependencyObject d, object? baseValue)
        => CoercerSelecteurTemplateInterne(d, baseValue, emballerBase: false);

    private static object? CoercerSelecteurTemplateInterne(DependencyObject d, object? baseValue, bool emballerBase)
    {
        if (baseValue is not DataTemplateSelector selecteur) return baseValue;
        if (selecteur is SelecteurTemplateDelegant) return baseValue;
        if (selecteur.GetType().Assembly == typeof(FreezableHelper).Assembly) return baseValue;
        // Sélecteur DisplayMember natif (ItemsControl.
        // UpdateDisplayMemberTemplateSelector, sources WPF) :
        // jamais emballé. Emballé, il devenait un sélecteur
        // « consommateur » pour CheckTemplateSource et pour
        // VerifierSourceTemplate — la pose DisplayMemberPath
        // elle-même levait (crashs L4D-02, VAL-09/38/60/61/62,
        // runs CI 27/31 : la coercition tourne avant
        // SetEffectiveValue/NotifyPropertyChange, le callback
        // voyait le Delegant, pas le sélecteur natif).
        if (selecteur.GetType().Name == "DisplayMemberTemplateSelector"
            && selecteur.GetType().Assembly == typeof(Controls.ItemsControl).Assembly)
            return baseValue;
        // Sélecteur dérivé consommateur : identité
        // préservée (parité native — VAL-62 et TPL-06
        // exigent ReferenceEquals sur le sélecteur posé).
        // DataTemplateSelector est un objet plain sans
        // affinité Dispatcher (pas un DispatcherObject) :
        // son thread de création est indétectable, et
        // l'emballer cassait l'identité native. Ses throws
        // et ses retours étrangers (template inter-thread)
        // sont attrapés par GuardedContentPresenter à
        // chaque site d'appel de la librairie (repli texte
        // gardé, aucun filet Dispatcher) — la sécurité
        // fonctionnelle de FUZZ-01 tient sans emballage.
        // Compromis documenté : un sélecteur dérivé créé
        // en arrière-plan est stocké tel quel (parité
        // native) ; le proxy ReferenceEquals de FUZZ-01
        // couvre le type de base ci-dessous.
        if (selecteur.GetType() != typeof(DataTemplateSelector)) return baseValue;
        // Type de base exact : SelectTemplate rend
        // toujours null. Emballé là où le proxy
        // ReferenceEquals de FUZZ-01 le couvre
        // (ItemTemplateSelector, en-têtes) ; identité
        // préservée sur ContentTemplateSelector, où la
        // parité native l'exige (TPL-06/07, ci-dessus).
        return emballerBase ? new SelecteurTemplateDelegant(selecteur) : baseValue;
    }

    internal static object? CoercerSelecteurStyle(DependencyObject d, object? baseValue)
    {
        if (baseValue is not StyleSelector selecteur) return baseValue;
        if (selecteur is SelecteurStyleDelegant) return baseValue;
        return new SelecteurStyleDelegant(selecteur);
    }

    // GroupStyleSelector (délégué) + assainissement du
    // GroupStyle retourné (P10).
    internal static object? CoercerGroupeSelecteur(DependencyObject d, object? baseValue)
    {
        if (baseValue is not GroupStyleSelector selecteur) return baseValue;
        GroupStyleSelector delegue = (groupe, niveau) =>
        {
            GroupStyle? styleGroupe;
            try { styleGroupe = selecteur(groupe, niveau); }
            catch { return null; }
            return styleGroupe == null ? null : SanitisierStyleGroupe(styleGroupe);
        };
        return delegue;
    }

    internal static GroupStyle SanitisierStyleGroupe(GroupStyle styleGroupe)
    {
        try
        {
            if (styleGroupe.ContainerStyle is Style styleConteneur)
            {
                styleGroupe.ContainerStyle = EstEtranger(styleConteneur)
                    ? TransfererParXaml(styleConteneur, typeof(Style)) as Style
                    : (StyleProfondSur(styleConteneur) ? styleConteneur : null);
            }
            if (styleGroupe.ContainerStyleSelector is StyleSelector selecteurStyle
                && selecteurStyle is not SelecteurStyleDelegant)
            {
                styleGroupe.ContainerStyleSelector = new SelecteurStyleDelegant(selecteurStyle);
            }
            if (styleGroupe.HeaderTemplate is DataTemplate modeleEntete)
            {
                styleGroupe.HeaderTemplate = EstEtranger(modeleEntete)
                    ? TransfererParXaml(modeleEntete, modeleEntete.GetType()) as DataTemplate
                    : (TemplateProfondSur(modeleEntete) ? modeleEntete : null);
            }
            if (styleGroupe.Panel is ItemsPanelTemplate panneau)
            {
                styleGroupe.Panel = EstEtranger(panneau)
                    ? TransfererParXaml(panneau, panneau.GetType()) as ItemsPanelTemplate
                    : (TemplateProfondSur(panneau) ? panneau : null);
            }
        }
        catch { /* assainissement au mieux, jamais de throw en coercition */ }
        return styleGroupe;
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Controls.ItemsControl, object>
        GroupesSanitises = new();

    /// <summary>
    /// Assainit la collection GroupStyle d'un contrôle
    /// (P10) : passe initiale + abonnement
    /// CollectionChanged, une seule fois par contrôle.
    /// À appeler du constructeur des contrôles
    /// ItemsControl librairie.
    /// </summary>
    internal static void SanitisierGroupes(Controls.ItemsControl controle)
    {
        if (GroupesSanitises.TryGetValue(controle, out _)) return;
        GroupesSanitises.Add(controle, new object());
        try
        {
            foreach (GroupStyle styleGroupe in controle.GroupStyle)
                SanitisierStyleGroupe(styleGroupe);
            controle.GroupStyle.CollectionChanged += (_, e) =>
            {
                // THR-06 : assainissement sur le thread UI
                // seulement (mutation de templates/DP).
                if (!controle.Dispatcher.CheckAccess())
                {
                    try
                    {
                        controle.Dispatcher.BeginInvoke(new Action(() =>
                        {
                            if (e.NewItems == null) return;
                            foreach (object? item in e.NewItems)
                                if (item is GroupStyle ajoute) SanitisierStyleGroupe(ajoute);
                        }));
                    }
                    catch { /* Dispatcher en arrêt */ }
                    return;
                }
                if (e.NewItems == null) return;
                foreach (object? item in e.NewItems)
                    if (item is GroupStyle ajoute) SanitisierStyleGroupe(ajoute);
            };
        }
        catch { /* jamais de throw à la construction */ }
    }

    private static void CoercerHeritee(DependencyProperty dp, Type type) =>
        CoercerHeriteeAvec(dp, type, Coercer);

    private static void CoercerHeriteeAvec(
        DependencyProperty dp, Type type, CoerceValueCallback coercion)
    {
        if (!dp.OwnerType.IsAssignableFrom(type)) return;
        // Métadonnées lues sur le type de base (jamais
        // GetMetadata(type) avant OverrideMetadata :
        // FUZZ-01 itération 3 — le run CI 5 a montré la
        // coercition héritée sans effet sur Background,
        // la lecture préalable du type exact est le
        // maillon suspect du scellement).
        PropertyMetadata actuel = type.BaseType != null
            && dp.OwnerType.IsAssignableFrom(type.BaseType)
            ? dp.GetMetadata(type.BaseType)
            : dp.GetMetadata(dp.OwnerType);
        CoerceValueCallback? existante = actuel.CoerceValueCallback;
        // ItemsSource (it.5, cause R-04/R-09 prouvée
        // par décompilation DependencyProperty.
        // ProcessOverrideMetadata) : OverrideMetadata
        // lève TypeMetadataAlreadyRegistered après
        // l'AddOwner ci-dessous, donc le Remplacer de
        // SelectionSelectorGarde ne pouvait jamais
        // installer CoerceItemsSource sur
        // ListBoxCustom/TabControlCustom (catch
        // silencieux) — le natif gardait son
        // ListCollectionView et son IndexOf hostile.
        // La composition se fait donc ici, au premier
        // enregistrement : transfert CoercerContenu
        // d'abord, enveloppement VueSure ensuite.
        CoerceValueCallback composee = dp == Controls.ItemsControl.ItemsSourceProperty
            ? (d, v) => RefusSur(dp, SelectionSelectorGarde.CoerceItemsSource(d, coercion(d, existante != null ? existante(d, v) : v)), d)
            : (d, v) => RefusSur(dp, coercion(d, existante != null ? existante(d, v) : v), d);
        // PropertyChangedCallback null : le filet PC composé de
        // l'itération 5 est retiré — A/B propre runs 7/8/9 (sans = 0
        // GEL, avec = famine de la pompe Background par re-pose
        // synchrone dans le layout), et posé par le même canal
        // métadonnées que la coercition absente il n'interceptait
        // rien. Merge combine le PC de base avec le nouveau :
        // repasser le callback effectif le dupliquerait
        // (OnStyleChanged/OnContentChanged deux fois). Le transfert
        // hérité vit dans le filet par instance.
        FrameworkPropertyMetadata nouvelles = actuel is FrameworkPropertyMetadata cadre
            ? new FrameworkPropertyMetadata(
                cadre.DefaultValue,
                LireFlags(cadre),
                null,
                composee,
                cadre.IsAnimationProhibited,
                cadre.DefaultUpdateSourceTrigger)
            : new FrameworkPropertyMetadata(
                actuel.DefaultValue,
                FrameworkPropertyMetadataOptions.None,
                null,
                composee);
        // AddOwner d'abord (FUZZ-01 itération 4, run CI
        // 6) : OverrideMetadata laissait la coercition
        // héritée sans effet sur Background (diag :
        // original étranger effectif malgré marshal
        // vivant, alors que la DP librairie transfère).
        // AddOwner enregistre le type comme propriétaire
        // avec ses métadonnées (coercition composée) ;
        // repli OverrideMetadata si AddOwner refuse
        // (type déjà propriétaire).
        try { dp.AddOwner(type, nouvelles); }
        catch { dp.OverrideMetadata(type, nouvelles); }
        if (dp.GetMetadata(type).CoerceValueCallback == null)
        {
            System.Diagnostics.Trace.TraceWarning(
                $"FreezableHelper : coercition héritée absente après installation ({dp.Name} sur {type.Name}).");
        }
    }

    // FrameworkPropertyMetadata.Flags n'est pas public : les
    // options se relisent par les booléens publics, un par
    // un, pour recopier les métadonnées sans rien perdre
    // (AffectsRender de Background, Inherits de Foreground…).
    internal static FrameworkPropertyMetadataOptions LireFlags(FrameworkPropertyMetadata m)
    {
        FrameworkPropertyMetadataOptions flags = FrameworkPropertyMetadataOptions.None;
        if (m.AffectsMeasure) flags |= FrameworkPropertyMetadataOptions.AffectsMeasure;
        if (m.AffectsArrange) flags |= FrameworkPropertyMetadataOptions.AffectsArrange;
        if (m.AffectsParentMeasure) flags |= FrameworkPropertyMetadataOptions.AffectsParentMeasure;
        if (m.AffectsParentArrange) flags |= FrameworkPropertyMetadataOptions.AffectsParentArrange;
        if (m.AffectsRender) flags |= FrameworkPropertyMetadataOptions.AffectsRender;
        if (m.Inherits) flags |= FrameworkPropertyMetadataOptions.Inherits;
        if (m.OverridesInheritanceBehavior) flags |= FrameworkPropertyMetadataOptions.OverridesInheritanceBehavior;
        if (m.IsNotDataBindable) flags |= FrameworkPropertyMetadataOptions.NotDataBindable;
        if (m.BindsTwoWayByDefault) flags |= FrameworkPropertyMetadataOptions.BindsTwoWayByDefault;
        if (m.Journal) flags |= FrameworkPropertyMetadataOptions.Journal;
        if (m.SubPropertiesDoNotAffectRender) flags |= FrameworkPropertyMetadataOptions.SubPropertiesDoNotAffectRender;
        return flags;
    }
}
/// <summary>
/// Coin de la pastille (comme Visibility en WPF : des options
/// prédéfinies, pas du texte libre). TopRight = en haut à droite
/// (défaut, le coin classique d'un badge de notification).
/// Déplacé ici depuis l'ancien contrôle de badge : ce contrôle est
/// supprimé, le badge devient une propriété partout, mais l'enum
/// doit survivre pour BadgeHelper et les contrôles hôtes.
/// </summary>
public enum BadgePosition
{
    /// <summary>TopRight.</summary>
    TopRight,    // En haut à droite (défaut)
    /// <summary>TopLeft.</summary>
    TopLeft,     // En haut à gauche
    /// <summary>BottomRight.</summary>
    BottomRight, // En bas à droite (ex. : le point « en ligne » d'un avatar)
    /// <summary>BottomLeft.</summary>
    BottomLeft   // En bas à gauche
}
// Pastille de badge Raw-only UIA (décision 19, tranchée
// par Samuel le 2026-12-06 : ItemStatus). La pastille
// elle-même reste Raw-only ; son texte est annoncé avec
// le contrôle hôte par le GetItemStatusCore de son peer
// (UiaHelper.StatutBadge, HelpersInternes.cs) — jamais
// en doublon ici. Avant : le Border et le
// TextBlock ordinaires de CreateBadge sortaient en enfants
// Custom/Texte orphelins dans la marche visuelle de base
// (même constat que CircularProgressBar) — un lecteur
// d'écran rencontrait « 3 » sans contexte, alors que la
// note annonçait Raw-only (muet). Les peers ci-dessous
// rendent IsControlElement/IsContentElement faux : la
// pastille reste dans l'arbre Raw, hors vues Control et
// Content, sur tous les contrôles (le peer Segmented
// l'excluait déjà à la main).
internal sealed class BadgeBorder : Controls.Border
{
    protected override AutomationPeer OnCreateAutomationPeer()
        => new BadgeBorderAutomationPeer(this);
}

internal sealed class BadgeTextBlock : Controls.TextBlock
{
    protected override AutomationPeer OnCreateAutomationPeer()
        => new BadgeTextAutomationPeer(this);
}

internal sealed class BadgeBorderAutomationPeer : FrameworkElementAutomationPeer
{
    public BadgeBorderAutomationPeer(BadgeBorder owner) : base(owner) { }

    protected override bool IsControlElementCore() => false;

    protected override bool IsContentElementCore() => false;

    // Enfant Raw seulement : le texte du badge, gardé (un
    // peer ne lève jamais, TPL-05).
    protected override List<AutomationPeer> GetChildrenCore()
    {
        var enfants = new List<AutomationPeer>();
        try
        {
            if (((BadgeBorder)Owner).Child is UIElement enfant
                && UIElementAutomationPeer.CreatePeerForElement(enfant) is AutomationPeer peer)
                enfants.Add(peer);
        }
        catch
        {
            // Repli : aucun enfant Raw.
        }
        return enfants;
    }
}

internal sealed class BadgeTextAutomationPeer : TextBlockAutomationPeer
{
    public BadgeTextAutomationPeer(BadgeTextBlock owner) : base(owner) { }

    protected override bool IsControlElementCore() => false;

    protected override bool IsContentElementCore() => false;
}

/// <summary>
/// Fabrique et entretient la pastille de badge partagée par tous
/// les contrôles qui exposent BadgeText / BadgeBackground /
/// BadgeForeground / BadgePosition (depuis la v38, l'ancien contrôle
/// de badge est supprimé : le badge devient une propriété partout, comme
/// le Néon). Pourquoi un helper statique : la pastille est le
/// même petit Border + TextBlock partout (mêmes défauts, même
/// rendu), on ne réécrit pas le code dans chaque contrôle — comme
/// NeonHelper pour l'effet néon. Le contrôle hôte crée la
/// pastille une fois (CreateBadge), la place dans son template,
/// puis appelle UpdateBadge et PositionBadge quand ses
/// propriétés changent.
/// NOTE : les pinceaux par défaut sont gelés (PinceauHelper,
/// §14 du cahier réglé en v58) : ils sont partagés et ne sont
/// jamais modifiés en place, UpdateBadge les remplace.
/// </summary>
public static class BadgeHelper
{
    // Rouge par défaut de la pastille, gelé une fois (audit
    // 2026-12-05 : PinceauHelper.Gele allouait un pinceau à
    // chaque UpdateBadge).
    private static readonly SolidColorBrush RougeBadge =
        PinceauHelper.Gele(Color.FromRgb(0xE5, 0x39, 0x35));

    // Pastille standard en mode texte : environ 20 px de haut
    // (MinWidth / MinHeight 20, comme le template de l'ancien contrôle de badge).
    private const double TextModeMinSize = 20.0;

    // Pastille en mode point (texte vide) : rond de 12 x 12 px.
    private const double DotModeSize = 12.0;

    /// <summary>
    /// Crée la pastille (un Border avec un TextBlock enfant), avec
    /// les défauts de l'ancien contrôle de badge : coins pilule
    /// (CornerRadius 1000), Padding 6,2, texte 11 px Bold,
    /// bordure blanche de 2 px. La pastille ne capte pas les
    /// clics (IsHitTestVisible = false) : un clic sur son coin
    /// clique l'élément en dessous. Elle est masquée au départ
    /// (Visibility = Collapsed) : c'est UpdateBadge qui l'affiche
    /// quand il y a un texte (ou un point) à montrer.
    /// Fabrique WPF ordinaire : la pastille naît sur le
    /// thread appelant — appeler sur le thread d'interface
    /// pour l'ajouter à un arbre d'interface (TPL-10).
    /// </summary>
    public static Controls.Border CreateBadge()
    {
        var textBlock = new BadgeTextBlock
        {
            FontSize = 11.0,
            FontWeight = FontWeights.Bold,
            Foreground = Media.Brushes.White,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            Text = string.Empty
        };

        return new BadgeBorder
        {
            Child = textBlock,
            CornerRadius = new CornerRadius(1000),
            Padding = new Thickness(6, 2, 6, 2),
            Background = RougeBadge,
            BorderBrush = Media.Brushes.White,
            BorderThickness = new Thickness(2),
            MinWidth = TextModeMinSize,
            MinHeight = TextModeMinSize,
            IsHitTestVisible = false,
            Visibility = Visibility.Collapsed
        };
    }

    /// <summary>
    /// Met à jour le contenu et les couleurs de la pastille.
    /// text == null : pas de badge du tout, la pastille est
    /// masquée (Collapsed). text == "" : mode point, un rond de
    /// 12 x 12 px sans Padding et sans texte (ex. : le point
    /// « en ligne » sur un avatar). Sinon : le texte est affiché,
    /// avec le Padding 6,2 et la taille minimum 20 x 20.
    /// background null = rouge vif #FFE53935, foreground null =
    /// blanc, borderBrush null = blanc (les défauts de l'ancien
    /// contrôle de badge, volontaires : c'est LE look attendu d'un
    /// badge de notification, lisible sur fond clair comme sur
    /// fond sombre). borderThickness = épaisseur de la bordure
    /// (défaut 2, posé par le DP BadgeBorderThickness). badge null :
    /// ne fait rien (RA6.1 : null check au début du handler).
    /// Threads : renvoi synchrone sur le thread d'interface —
    /// ne jamais attendre ce travail en blocage synchrone
    /// (Wait/Result) depuis le thread d'interface (deadlock) :
    /// utiliser await. Dispatcher en arrêt : repli documenté
    /// (aucun effet / valeur de repli) + TraceWarning.
    /// </summary>
    public static void UpdateBadge(Controls.Border badge, string? text, Brush? background, Brush? foreground, Brush? borderBrush, Thickness borderThickness)
    {
        if (badge == null) return;
        RenvoiUI.Executer(badge, () => UpdateBadgeCore(badge, text, background, foreground, borderBrush, borderThickness), "BadgeHelper.UpdateBadge");
    }

    private static void UpdateBadgeCore(Controls.Border badge, string? text, Brush? background, Brush? foreground, Brush? borderBrush, Thickness borderThickness)
    {

        // Pas de badge : on masque la pastille, sans toucher au
        // reste (le prochain appel avec du texte la réaffichera).
        if (text == null)
        {
            badge.Visibility = Visibility.Collapsed;
            return;
        }

        badge.Visibility = Visibility.Visible;
        badge.Background = PinceauHelper.Transfere(background) ?? RougeBadge;
        badge.BorderBrush = PinceauHelper.Transfere(borderBrush) ?? Media.Brushes.White;
        // Garde géométrique : Border.BorderThickness refuse les
        // composantes négatives, NaN et infinies
        // (ValidateValueCallback IsThicknessValid ->
        // Thickness.IsValid(false,false,false,false), sources WPF
        // Border.cs) — Math.Max(0, NaN) rend NaN, donc l'ancien
        // garde laissait passer NaN et la pose levait
        // ArgumentException dans le callback du DP. Une valeur finie
        // énorme (1e308) passe IsValid mais additionnée des deux
        // côtés donne +Infini au layout, que UIElement.Measure
        // rejette (InvalidOperationException, UIElement.cs:671).
        // Chaque côté : NaN/infini -> 0, sinon borné à [0, 10000]
        // (une bordure de pastille légitime fait quelques px).
        badge.BorderThickness = new Thickness(
            CoteBordureSur(borderThickness.Left), CoteBordureSur(borderThickness.Top),
            CoteBordureSur(borderThickness.Right), CoteBordureSur(borderThickness.Bottom));

        // Le TextBlock est l'enfant posé par CreateBadge. S'il a
        // disparu (pastille reconstruite à la main), on le recrée
        // avec les mêmes défauts au lieu de planter.
        var textBlock = badge.Child as Controls.TextBlock;
        if (textBlock == null)
        {
            textBlock = new BadgeTextBlock
            {
                FontSize = 11.0,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                TextAlignment = TextAlignment.Center
            };
            badge.Child = textBlock;
        }

        textBlock.Foreground = PinceauHelper.Transfere(foreground) ?? Media.Brushes.White;

        if (text.Length == 0)
        {
            // Mode point : rond 12 x 12, sans Padding ni texte.
            textBlock.Visibility = Visibility.Collapsed;
            textBlock.Text = string.Empty;
            badge.MinWidth = DotModeSize;
            badge.MinHeight = DotModeSize;
            badge.Padding = new Thickness(0);
        }
        else
        {
            // Mode texte : on remet le Padding et la taille
            // minimum du mode texte (ils ont pu être écrasés par
            // un passage en mode point juste avant).
            textBlock.Visibility = Visibility.Visible;
            textBlock.Text = TexteAfficheBadge(text);
            badge.MinWidth = TextModeMinSize;
            badge.MinHeight = TextModeMinSize;
            badge.Padding = new Thickness(6, 2, 6, 2);
        }
    }

    // Texte AFFICHÉ d'un badge en mode texte : plafond
    // d'affichage — un BadgeText géant (données hostiles)
    // coûterait un layout démesuré pour une pastille de
    // notification. Seul le texte affiché est borné à 256
    // caractères (coupe sans casser une paire de substitution) ;
    // la valeur de la propriété BadgeText de l'hôte n'est jamais
    // touchée. Source unique du plafond : UpdateBadgeCore
    // l'affiche, UiaHelper.StatutBadge l'annonce en ItemStatus —
    // l'annonce dit exactement ce que l'écran montre.
    internal static string TexteAfficheBadge(string text)
        => text.Length <= 256
            ? text
            : text.Substring(0, char.IsHighSurrogate(text[255]) ? 255 : 256);

    // Côté de bordure sûr pour Border.BorderThickness : fini
    // borné à [0, 10000], non fini -> 0 (voir UpdateBadge).
    private static double CoteBordureSur(double valeur)
        => Compat.EstFini(valeur) ? Compat.Borner(valeur, 0.0, 10000.0) : 0.0;

    /// <summary>
    /// Place la pastille juste après le contenu (dans le flux),
    /// pour les contrôles à libellé (CheckBox, ToggleSwitch,
    /// RadioButton) : en surimpression sur un coin, elle se
    /// retrouverait à l'autre bout du contrôle, loin du texte.
    /// Ici elle se range après le ContentPresenter, centrée
    /// verticalement, avec 6 px d'espace après le texte. badge
    /// null : ne fait rien.
    /// Threads : renvoi synchrone sur le thread d'interface —
    /// ne jamais attendre ce travail en blocage synchrone
    /// (Wait/Result) depuis le thread d'interface (deadlock) :
    /// utiliser await. Dispatcher en arrêt : repli documenté
    /// (aucun effet / valeur de repli) + TraceWarning.
    /// </summary>
    public static void PositionBadgeInline(Controls.Border badge)
    {
        if (badge == null) return;
        RenvoiUI.Executer(badge, () => PositionBadgeInlineCore(badge), "BadgeHelper.PositionBadgeInline");
    }

    private static void PositionBadgeInlineCore(Controls.Border badge)
    {
        badge.HorizontalAlignment = HorizontalAlignment.Left;
        badge.VerticalAlignment = VerticalAlignment.Center;
        badge.Margin = new Thickness(6, 0, 0, 0);
    }

    /// <summary>
    /// Placement d'un coin, en valeurs pures (fonction extraite
    /// pour les tests console — v58, lot B1) : côté horizontal
    /// (ADroite), côté vertical (EnBas) et les quatre marges. La
    /// pastille est centrée sur le coin : elle dépasse de 10 px
    /// (la moitié d'une pastille standard d'environ 20 px de
    /// haut), via une marge négative du côté du coin — une Grid
    /// ne rogne pas ses enfants, donc rien n'est coupé.
    /// extraOffset éloigne la pastille du coin de quelques px de
    /// plus (ex. : Rating, 4) ; un extraOffset non fini (NaN,
    /// infini) retombe sur 0 au lieu de produire une marge NaN.
    /// Position inconnue (valeur d'enum hors des 4 coins) :
    /// TopRight, comme avant.
    /// </summary>
    internal static (bool ADroite, bool EnBas, double MargeGauche, double MargeHaut, double MargeDroite, double MargeBas) PlacementCoin(BadgePosition position, double extraOffset)
    {
        double extra = Compat.EstFini(extraOffset) ? extraOffset : 0;
        double depasse = 10 + extra;
        return position switch
        {
            BadgePosition.TopLeft => (false, false, -depasse, -depasse, 0, 0),
            BadgePosition.BottomRight => (true, true, 0, 0, -depasse, -depasse),
            BadgePosition.BottomLeft => (false, true, -depasse, 0, 0, -depasse),
            _ => (true, false, 0, -depasse, -depasse, 0),
        };
    }

    /// <summary>
    /// Coin haut-gauche de la pastille dans sa cellule (fonction
    /// pure, extraite pour les tests console — v58, lot B1) :
    /// l'arrangement que la Grid fait du PlacementCoin — côté
    /// gauche/haut : la marge ; côté droite/bas : la taille de
    /// la cellule moins celle de la pastille moins la marge.
    /// La CELLULE est le point du correctif v58 : avec le span
    /// complet posé par PositionBadge, la cellule = toute la
    /// grille racine (donc tout le contrôle) et Bottom* tombe
    /// sur le vrai bas ; sans span, la cellule = la seule
    /// rangée 0 et Bottom* tombait au bas de cette rangée (en
    /// haut du contrôle). Tailles non finies ou négatives :
    /// bornées à 0.
    /// </summary>
    internal static (double X, double Y) PositionCoin(double celluleLargeur, double celluleHauteur, double badgeLargeur, double badgeHauteur, BadgePosition position, double extraOffset)
    {
        double celluleL = Compat.EstFini(celluleLargeur) ? Math.Max(0, celluleLargeur) : 0;
        double celluleH = Compat.EstFini(celluleHauteur) ? Math.Max(0, celluleHauteur) : 0;
        double badgeL = Compat.EstFini(badgeLargeur) ? Math.Max(0, badgeLargeur) : 0;
        double badgeH = Compat.EstFini(badgeHauteur) ? Math.Max(0, badgeHauteur) : 0;
        var (aDroite, enBas, margeGauche, margeHaut, margeDroite, margeBas) = PlacementCoin(position, extraOffset);
        double x = aDroite ? celluleL - badgeL - margeDroite : margeGauche;
        double y = enBas ? celluleH - badgeH - margeBas : margeHaut;
        return (x, y);
    }

    /// <summary>
    /// Place la pastille sur le coin choisi (alignements et
    /// marges de PlacementCoin). Correctif v58 : la
    /// pastille couvre TOUTE la grille racine (rangée 0,
    /// colonne 0, span complet) avant d'être alignée. Sans ce
    /// span, la pastille restait dans la rangée 0 / colonne 0 de
    /// la grille du template : sur les contrôles à grille
    /// multi-rangées (ex. : RichTextBoxCustom — barre d'outils,
    /// éditeur, statut), BottomRight s'alignait au bas de la
    /// rangée 0, donc en haut du contrôle (rapport v57 :
    /// « Position=BottomRight, badge affiché en haut »). Les
    /// hôtes qui posaient déjà le span eux-mêmes (Expander,
    /// DatePicker, ColorPicker, FilePicker, Rating,
    /// CircularProgressBar) gardent le même rendu : le span est
    /// reposé à l'identique, un seul endroit le décide (RA5.8).
    /// Pastille pas encore parentée (ou parent non-Grid) : span
    /// 99, sans effet hors Grid, correct dès l'ajout à une
    /// grille. badge null : ne fait rien.
    /// Threads : renvoi synchrone sur le thread d'interface —
    /// ne jamais attendre ce travail en blocage synchrone
    /// (Wait/Result) depuis le thread d'interface (deadlock) :
    /// utiliser await. Dispatcher en arrêt : repli documenté
    /// (aucun effet / valeur de repli) + TraceWarning.
    /// </summary>
    public static void PositionBadge(Controls.Border badge, BadgePosition position, double extraOffset = 0)
    {
        if (badge == null) return;
        RenvoiUI.Executer(badge, () => PositionBadgeCore(badge, position, extraOffset), "BadgeHelper.PositionBadge");
    }

    private static void PositionBadgeCore(Controls.Border badge, BadgePosition position, double extraOffset)
    {

        var (aDroite, enBas, margeGauche, margeHaut, margeDroite, margeBas) = PlacementCoin(position, extraOffset);
        badge.HorizontalAlignment = aDroite ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        badge.VerticalAlignment = enBas ? VerticalAlignment.Bottom : VerticalAlignment.Top;
        badge.Margin = new Thickness(margeGauche, margeHaut, margeDroite, margeBas);

        // La cellule de la pastille = toute la grille racine :
        // Bottom* doit viser le bas du contrôle, pas le bas de sa
        // première rangée.
        if (badge.Parent is Controls.Grid grille)
        {
            Controls.Grid.SetRow(badge, 0);
            Controls.Grid.SetColumn(badge, 0);
            Controls.Grid.SetRowSpan(badge, Math.Max(1, grille.RowDefinitions.Count));
            Controls.Grid.SetColumnSpan(badge, Math.Max(1, grille.ColumnDefinitions.Count));
        }
        else
        {
            Controls.Grid.SetRow(badge, 0);
            Controls.Grid.SetColumn(badge, 0);
            Controls.Grid.SetRowSpan(badge, 99);
            Controls.Grid.SetColumnSpan(badge, 99);
        }
    }
}

/// <summary>
/// Verdict de validation d'un champ, posé par l'application
/// (comme les états de formulaire HTML) : Normal = aucun
/// signal, Error = bordure et message d'erreur, Success =
/// bordure et message de succès. La librairie ne produit
/// jamais ce verdict elle-même (aucune règle imposée : « pas
/// de négatifs », « champ requis » restent des décisions de
/// l'app) ; elle l'affiche, et elle le combine avec la règle
/// interne opt-in existante (InputMask sur TextBoxCustom)
/// dans EffectiveValidationState. Le CustomRegex des
/// Password ne s'y lie pas : IsValid y est le verdict seul,
/// sans message ni espace imposés (rapport Samuel v0.1.87). Sur les contrôles, la propriété
/// ValidationState est nullable : null (défaut) = validation
/// éteinte, aucun espace réservé, aucune bordure spéciale ;
/// dès qu'un état non null est posé (Normal compris),
/// l'espace du message est alloué immédiatement en
/// dessous, logique Expander (Samuel 2026-12-18) : la
/// taille du champ n'est jamais touchée, Height posé =
/// taille du champ et l'espace s'ajoute en dessous ;
/// hauteur constante entre Normal, Error et Success,
/// aucun saut de layout (contrainte Samuel 2026-12-11).
/// </summary>
public enum ValidationState
{
    /// <summary>Normal.</summary>
    Normal,   // Aucune bordure spéciale, aucun message par défaut (ShowNormalValidationMessage=True pour l'afficher, sans glyphe ; espace réservé si l'état est posé)
    /// <summary>Error.</summary>
    Error,    // Bordure + message d'erreur
    /// <summary>Success.</summary>
    Success   // Bordure + message de succès
}

/// <summary>
/// Position du message de validation par rapport au champ :
/// Below (défaut, sous le champ, comme les formulaires HTML)
/// ou Above (au-dessus). La hauteur réservée est la même
/// dans les deux cas.
/// </summary>
public enum ValidationMessagePosition
{
    /// <summary>Below.</summary>
    Below,  // Sous le champ (défaut)
    /// <summary>Above.</summary>
    Above   // Au-dessus du champ
}

// Texte du message de validation, Raw-only UIA (même
// patron que BadgeTextBlock) : le message utile passe par
// le HelpText du champ (canal prouvé, décision Samuel :
// ItemStatus reste au badge) ; ce TextBlock ne doit jamais
// sortir en enfant orphelin dans les vues Control/Content
// d'un lecteur d'écran. La rangée réservée vide est donc
// muette en navigation UIA.
internal sealed class ValidationTextBlock : Controls.TextBlock
{
    // Réserve armée par ValidationHelper.UpdateValidation :
    // nombre de lignes réservées (0 = éteint). Le bloc suit
    // lui-même sa police (correctif journal 291,
    // VALSTATE-07) : changer FontSize du champ ne relance
    // aucun RefreshValidation (aucun callback sur la police
    // des 11 contrôles), donc sans ce suivi la réserve
    // restait à l'ancienne ligne et MaxHeight rognait le
    // message à la nouvelle police. FontSize du bloc est
    // lié au champ par TemplateBinding dans les templates
    // de la librairie ; un template consommateur en
    // TextBlock plain garde l'ancien comportement
    // (réserve recalculée à la prochaine pose d'état).
    // TextBlock.OnPropertyChanged est scellé : suivi par
    // descripteurs AddValueChanged, abonnement borné entre
    // Loaded et Unloaded (clé forte du descripteur, même
    // patron que ListBoxCustom) et réserve réappliquée au
    // Loaded (police changée hors arbre rattrapée).
    internal int LignesReserve;

    private static readonly System.ComponentModel.DependencyPropertyDescriptor? DescripteurTaille =
        System.ComponentModel.DependencyPropertyDescriptor.FromProperty(FontSizeProperty, typeof(ValidationTextBlock));
    private static readonly System.ComponentModel.DependencyPropertyDescriptor? DescripteurFamille =
        System.ComponentModel.DependencyPropertyDescriptor.FromProperty(FontFamilyProperty, typeof(ValidationTextBlock));
    private static readonly System.ComponentModel.DependencyPropertyDescriptor? DescripteurStyle =
        System.ComponentModel.DependencyPropertyDescriptor.FromProperty(FontStyleProperty, typeof(ValidationTextBlock));
    private static readonly System.ComponentModel.DependencyPropertyDescriptor? DescripteurPoids =
        System.ComponentModel.DependencyPropertyDescriptor.FromProperty(FontWeightProperty, typeof(ValidationTextBlock));
    private static readonly System.ComponentModel.DependencyPropertyDescriptor? DescripteurEtirement =
        System.ComponentModel.DependencyPropertyDescriptor.FromProperty(FontStretchProperty, typeof(ValidationTextBlock));
    private static readonly System.ComponentModel.DependencyPropertyDescriptor? DescripteurSens =
        System.ComponentModel.DependencyPropertyDescriptor.FromProperty(FlowDirectionProperty, typeof(ValidationTextBlock));

    private bool _abonnePolice;

    // Glyphe d'état dessiné, hors texte (correctif journal
    // 292) : l'ancien rendu en InlineUIContainer devant le
    // Run du message polluait la lecture Text — un conteneur
    // inline vaut un caractère placeholder dans le
    // TextContainer, et chaque repose du message accumulait
    // un espace en tête du Text relu (VALSTATE-04 : «  Bravo »
    // au lieu de « Bravo » ; VALSTATE-02 : 1 002 caractères
    // au lieu du plafond 1 000 + « … »). Le glyphe est donc
    // dessiné en enfant visuel (DrawingVisual — TextBlock.
    // OnRender est scellé), dans un Padding de début réservé
    // à cet effet : Text reste exactement le message
    // borné de l'app, Inlines ne contient que son Run, et le
    // plafond de 1 000 caractères ne compte que le message
    // (+ « … »), le glyphe n'étant pas un caractère du texte.
    // _paddingBase : le Padding du template/consommateur,
    // capturé à la première pose ; l'extra du glyphe
    // s'ajoute du côté du début (gauche en LTR, droite en
    // RTL) et se retire quand le glyphe disparaît.
    private string _glyphe = string.Empty;
    private Thickness? _paddingBase;
    private readonly DrawingVisual _visuelGlyphe = new();
    private Brush? _pinceauDessine;
    private string _glypheMesure = string.Empty;
    private double _largeurGlypheMesuree;
    private double _tailleMesuree = -1;
    private FontFamily? _familleMesuree;

    public ValidationTextBlock()
    {
        // Enfant visuel unique : le glyphe dessiné. Le bloc
        // est réservé au mécanisme de validation (son Text
        // est réécrit à chaque refresh) : un InlineUIContainer
        // posé par un consommateur dans ses Inlines ne serait
        // pas rendu, VisualChildrenCount étant dédié au glyphe.
        AddVisualChild(_visuelGlyphe);
        SizeChanged += (_, _) => DessinerGlyphe();
        Loaded += SurCharge;
        Unloaded += SurDecharge;
    }

    protected override int VisualChildrenCount => 1;

    protected override Visual GetVisualChild(int index)
        => index == 0 ? _visuelGlyphe
            : throw new ArgumentOutOfRangeException(nameof(index));

    private void SurCharge(object sender, RoutedEventArgs e)
    {
        if (!_abonnePolice)
        {
            _abonnePolice = true;
            DescripteurTaille?.AddValueChanged(this, SurPoliceChangee);
            DescripteurFamille?.AddValueChanged(this, SurPoliceChangee);
            DescripteurStyle?.AddValueChanged(this, SurPoliceChangee);
            DescripteurPoids?.AddValueChanged(this, SurPoliceChangee);
            DescripteurEtirement?.AddValueChanged(this, SurPoliceChangee);
            DescripteurSens?.AddValueChanged(this, SurSensChange);
        }
        ReappliquerReserve();
        // Police ou sens changés hors arbre : padding et
        // dessin du glyphe rattrapés au retour dans l'arbre.
        AjusterPaddingGlyphe();
        DessinerGlyphe();
    }

    private void SurDecharge(object sender, RoutedEventArgs e)
    {
        if (!_abonnePolice) return;
        _abonnePolice = false;
        DescripteurTaille?.RemoveValueChanged(this, SurPoliceChangee);
        DescripteurFamille?.RemoveValueChanged(this, SurPoliceChangee);
        DescripteurStyle?.RemoveValueChanged(this, SurPoliceChangee);
        DescripteurPoids?.RemoveValueChanged(this, SurPoliceChangee);
        DescripteurEtirement?.RemoveValueChanged(this, SurPoliceChangee);
        DescripteurSens?.RemoveValueChanged(this, SurSensChange);
    }

    private void SurPoliceChangee(object? sender, EventArgs e)
    {
        ReappliquerReserve();
        AjusterPaddingGlyphe();
        DessinerGlyphe();
    }

    private void SurSensChange(object? sender, EventArgs e)
    {
        AjusterPaddingGlyphe();
        DessinerGlyphe();
    }

    // Pose le glyphe à dessiner ("" = aucun : Normal, icône
    // désactivée, armé sans message, éteint). Appelé à
    // chaque RefreshValidation : sans changement de glyphe
    // ni de police, aucun recalcul ni invalidation (la
    // mesure FormattedText est cachée par glyphe + taille +
    // famille).
    internal void PoserGlyphe(string glyphe)
    {
        _paddingBase ??= Padding;
        bool change = !string.Equals(_glyphe, glyphe, StringComparison.Ordinal);
        _glyphe = glyphe;
        AjusterPaddingGlyphe();
        // Redessin seulement si le glyphe ou le pinceau du
        // bloc a changé (UpdateValidation pose Foreground
        // avant PoserGlyphe).
        if (change || !ReferenceEquals(_pinceauDessine, Foreground))
            DessinerGlyphe();
    }

    private void AjusterPaddingGlyphe()
    {
        if (_paddingBase == null) return;
        Thickness basePadding = _paddingBase.Value;
        double extra = _glyphe.Length == 0 ? 0 : Math.Ceiling(LargeurGlyphe()) + 4;
        Thickness cible = FlowDirection == FlowDirection.RightToLeft
            ? new Thickness(basePadding.Left, basePadding.Top, basePadding.Right + extra, basePadding.Bottom)
            : new Thickness(basePadding.Left + extra, basePadding.Top, basePadding.Right, basePadding.Bottom);
        if (Math.Abs(Padding.Left - cible.Left) > 0.01
            || Math.Abs(Padding.Top - cible.Top) > 0.01
            || Math.Abs(Padding.Right - cible.Right) > 0.01
            || Math.Abs(Padding.Bottom - cible.Bottom) > 0.01)
            Padding = cible;
    }

    private double LargeurGlyphe()
    {
        if (string.Equals(_glypheMesure, _glyphe, StringComparison.Ordinal)
            && _tailleMesuree == FontSize
            && ReferenceEquals(_familleMesuree, FontFamily))
            return _largeurGlypheMesuree;
        double largeur = 0;
        FormattedText? texte = CreerTexteGlyphe(Media.Brushes.Black);
        if (texte != null && Compat.EstFini(texte.Width) && texte.Width > 0)
            largeur = Math.Min(texte.Width, 200);
        _glypheMesure = _glyphe;
        _tailleMesuree = FontSize;
        _familleMesuree = FontFamily;
        _largeurGlypheMesuree = largeur;
        return largeur;
    }

    // FormattedText du glyphe dans la police du bloc, ou
    // null si la police est hostile/illisible (jamais de
    // levée depuis un rendu : un glyphe absent vaut mieux
    // qu'un crash MediaContext).
    private FormattedText? CreerTexteGlyphe(Brush pinceau)
    {
        try
        {
            double taille = FontSize;
            if (!Compat.EstFini(taille) || taille <= 0) return null;
            double dpi = 1.0;
            try { dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip; }
            catch { /* DPI illisible : 1.0 */ }
            if (!Compat.EstFini(dpi) || dpi <= 0) dpi = 1.0;
            var typeface = new Typeface(
                FontFamily ?? new FontFamily("Segoe UI"),
                FontStyle, FontWeight, FontStretch);
            return new FormattedText(
                _glyphe, CultureInfo.CurrentCulture, FlowDirection,
                typeface, taille, pinceau, dpi);
        }
        catch
        {
            return null;
        }
    }

    // Dessine le glyphe dans l'enfant visuel, du côté du
    // début du texte (gauche LTR, droite RTL), aligné sur la
    // première ligne (Padding.Top). Jamais de levée : un
    // glyphe absent vaut mieux qu'un crash de rendu, le
    // message texte reste affiché.
    private void DessinerGlyphe()
    {
        _pinceauDessine = Foreground;
        try
        {
            using DrawingContext drawingContext = _visuelGlyphe.RenderOpen();
            if (_glyphe.Length == 0) return;
            FormattedText? texte = CreerTexteGlyphe(Foreground ?? Media.Brushes.Black);
            if (texte == null) return;
            double x = FlowDirection == FlowDirection.RightToLeft
                ? ActualWidth - (_paddingBase?.Right ?? 0) - texte.Width
                : (_paddingBase?.Left ?? 0);
            drawingContext.PushClip(new RectangleGeometry(
                new Rect(0, 0, Math.Max(0, ActualWidth), Math.Max(0, ActualHeight))));
            try
            {
                drawingContext.DrawText(texte, new Point(x, Padding.Top));
            }
            finally
            {
                drawingContext.Pop();
            }
        }
        catch
        {
            // Rendu au mieux : le message texte reste affiché.
        }
    }

    private void ReappliquerReserve()
    {
        if (LignesReserve <= 0) return;
        double reserve = ValidationHelper.HauteurReservePure(
            ValidationHelper.HauteurLigne(this), LignesReserve);
        if (Math.Abs(MinHeight - reserve) > 0.01) MinHeight = reserve;
        if (Math.Abs(MaxHeight - reserve) > 0.01) MaxHeight = reserve;
        // Police changée : l'espace Expander (Height du champ
        // + réserve en dessous) suit la nouvelle réserve.
        if (TemplatedParent is Controls.Control hote)
            ValidationHelper.PoserEspaceValidation(hote, reserve + 2);
    }

    protected override AutomationPeer OnCreateAutomationPeer()
        => new ValidationTextAutomationPeer(this);
}

internal sealed class ValidationTextAutomationPeer : TextBlockAutomationPeer
{
    public ValidationTextAutomationPeer(ValidationTextBlock owner) : base(owner) { }

    protected override bool IsControlElementCore() => false;

    protected override bool IsContentElementCore() => false;
}

/// <summary>
/// Mécanisme de validation partagé par les champs de saisie
/// (miroir de BadgeHelper) : calcule l'état effectif (verdict
/// de l'app + règles internes existantes), rend le message
/// dans la rangée réservée du template et notifie UIA par le
/// HelpText du champ. Les propriétés de dépendance restent
/// déclarées sur chaque contrôle (syntaxe XAML naturelle) ;
/// le corps n'est écrit qu'ici.
///
/// Contrat d'espace Expander (Samuel 2026-12-11,
/// précisé 2026-12-18) : ValidationState null = expander
/// fermé, aucun espace ; état non null = expander
/// ouvert, espace alloué immédiatement EN DESSOUS sans
/// toucher à la taille du champ (Height posé = taille
/// du champ, total = Height + espace par coercition),
/// hauteur constante ensuite (rangée
/// de ValidationMessageLines lignes, troncature « … »
/// au-delà, jamais de croissance). Une règle interne active
/// (InputMask non vide, ErrorMessage posé) alloue aussi
/// l'espace dès le départ : c'est le correctif du saut historique de
/// TextBoxCustom (Collapsed → Visible faisait grandir le
/// champ à la première erreur).
///
/// Couleurs : aucun câblage automatique au thème (Samuel :
/// imposer le moins possible nos décisions). Les défauts
/// effectifs sont les couleurs classiques gelées
/// #FFE53935 (erreur) et #FF43A047 (succès) ; l'app qui
/// veut suivre le thème lie elle-même
/// {DynamicResource ThemeError} sur ValidationErrorBrush.
/// </summary>
public static class ValidationHelper
{
    // Couleurs classiques gelées, partagées (jamais modifiées
    // en place : Appliquer les remplace, comme BadgeHelper).
    private static readonly SolidColorBrush RougeValidation =
        PinceauHelper.Gele(Color.FromRgb(0xE5, 0x39, 0x35));

    private static readonly SolidColorBrush VertValidation =
        PinceauHelper.Gele(Color.FromRgb(0x43, 0xA0, 0x47));

    /// <summary>
    /// Pinceau d'erreur par défaut, gelé : rouge classique
    /// #FFE53935. Utilisé quand ValidationErrorBrush est null
    /// (et, sur TextBoxCustom, quand ErrorBorderBrush est
    /// null aussi). Exposé pour les templates (x:Static) et
    /// pour les apps qui veulent la couleur exacte.
    /// </summary>
    public static Brush DefaultErrorBrush => RougeValidation;

    /// <summary>
    /// Pinceau de succès par défaut, gelé : vert classique
    /// #FF43A047. Utilisé quand ValidationSuccessBrush est
    /// null.
    /// </summary>
    public static Brush DefaultSuccessBrush => VertValidation;

    // =====================================================
    // Espace Expander (Samuel 2026-12-18) : « dès que
    // ValidationState est autre que null, il alloue de
    // l'espace sans toucher à la taille du contrôleur,
    // une technologie à la ExpanderCustom, expander
    // ouvert, avec le message qui spawn si besoin » ;
    // même logique pour ShowPasswordStrength (true =
    // ouvert). Mécanisme : Height posé par l'app = taille
    // du CHAMP, jamais écrasée. L'espace alloué en
    // dessous (réserve du message + marge, barre de
    // force 12 px) s'ajoute par coercition de Height et
    // de MaxHeight : hauteur totale = Height + espace,
    // rangée du champ intacte au pixel. ValidationState
    // null / ShowPasswordStrength false = expander
    // fermé, espace 0, Height relu = valeur posée.
    // Sans Height posé, le total grandissait déjà tout
    // seul (rangées Auto) : inchangé. La valeur locale
    // de l'app n'est jamais réécrite (coercition
    // seulement) ; GetValue(Height) relit le total
    // expander ouvert, c'est le contrat nommé.
    // =====================================================
    internal static readonly DependencyProperty EspaceValidationProperty =
        DependencyProperty.RegisterAttached(
            "EspaceValidation", typeof(double), typeof(ValidationHelper),
            new PropertyMetadata(0.0));

    internal static readonly DependencyProperty EspaceForceProperty =
        DependencyProperty.RegisterAttached(
            "EspaceForce", typeof(double), typeof(ValidationHelper),
            new PropertyMetadata(0.0));

    internal static double EspaceSupplementaire(DependencyObject hote)
    {
        double validation = hote.GetValue(EspaceValidationProperty) is double v
            && Compat.EstFini(v) && v > 0 ? v : 0;
        double force = hote.GetValue(EspaceForceProperty) is double f
            && Compat.EstFini(f) && f > 0 ? f : 0;
        return Math.Min(validation + force, 2000.0);
    }

    // Coercition Height / MaxHeight des 11 contrôles
    // ValidationState (+ force PasswordReveal) : valeur
    // finie posée + espace Expander ; NaN (Auto) et
    // infini (MaxHeight par défaut) inchangés. Jamais de
    // levée : une valeur hostile ressort telle quelle.
    internal static object CoercerHauteurExpander(DependencyObject d, object baseValue)
    {
        if (baseValue is double hauteur && Compat.EstFini(hauteur) && hauteur > 0)
        {
            double espace = EspaceSupplementaire(d);
            if (espace > 0) return hauteur + espace;
        }
        return baseValue;
    }

    internal static void PoserEspaceValidation(Controls.Control hote, double espace)
        => PoserEspace(hote, EspaceValidationProperty, espace);

    internal static void PoserEspaceForce(Controls.Control hote, double espace)
        => PoserEspace(hote, EspaceForceProperty, espace);

    private static void PoserEspace(Controls.Control hote, DependencyProperty propriete, double espace)
    {
        double borne = Compat.EstFini(espace) && espace > 0
            ? Math.Min(espace, 2000.0) : 0;
        double actuel = hote.GetValue(propriete) is double a ? a : 0;
        if (Math.Abs(actuel - borne) <= 0.01) return;
        hote.SetValue(propriete, borne);
        hote.CoerceValue(FrameworkElement.HeightProperty);
        hote.CoerceValue(FrameworkElement.MaxHeightProperty);
        hote.InvalidateMeasure();
    }

    // À appeler dans le constructeur statique de chaque
    // contrôle couvert : Height = taille du champ,
    // l'espace Expander s'ajoute en dessous.
    internal static void BrancherEspaceExpander(Type typeControle)
    {
        FrameworkElement.HeightProperty.OverrideMetadata(
            typeControle,
            new FrameworkPropertyMetadata(
                double.NaN,
                FrameworkPropertyMetadataOptions.AffectsMeasure,
                null, CoercerHauteurExpander));
        FrameworkElement.MaxHeightProperty.OverrideMetadata(
            typeControle,
            new FrameworkPropertyMetadata(
                double.PositiveInfinity,
                FrameworkPropertyMetadataOptions.AffectsMeasure,
                null, CoercerHauteurExpander));
    }

    // Plafonds d'affichage (données hostiles) : le message
    // affiché est borné à 1 000 caractères + « … » (Text lu
    // = 1 001 au maximum, glyphe dessiné hors texte et hors
    // compte — journal 292), le HelpText UIA à 4 000 + « … ».
    // La propriété ValidationMessage de l'app n'est jamais
    // touchée ; seul le rendu est borné (miroir de
    // TexteAfficheBadge).
    internal const int PlafondMessageAffiche = 1000;
    internal const int PlafondMessageUia = 4000;

    /// <summary>
    /// Crée le TextBlock du message de validation (peer
    /// Raw-only) avec les défauts du mécanisme : retour à la
    /// ligne, troncature « … », aucun hit-test, Collapsed au
    /// départ (Appliquer décide ensuite). Les templates de la
    /// librairie déclarent ce type en XAML (PART_ValidationText,
    /// PART_ErrorText sur TextBoxCustom) ; cette fabrique sert
    /// aux hôtes qui construisent leur template en code.
    /// Fabrique WPF ordinaire : appeler sur le thread
    /// d'interface pour l'ajouter à un arbre (TPL-10).
    /// </summary>
    public static Controls.TextBlock CreateValidationText()
        => new ValidationTextBlock
        {
            Margin = new Thickness(8, 2, 8, 0),
            Visibility = Visibility.Collapsed,
            IsHitTestVisible = false,
            TextWrapping = TextWrapping.Wrap,
            TextTrimming = TextTrimming.CharacterEllipsis
        };

    // Nombre de lignes réservées, borné [1, 5] : hors bornes
    // -> borné, jamais d'exception (fonction pure, extraite
    // pour les tests console).
    internal static int BornerLignes(int lignes) => Compat.Borner(lignes, 1, 5);

    // Coercition ValidationState : une valeur hors enum
    // (SetValue brut hostile) retombe à null (validation
    // éteinte) au lieu de lever dans le callback du DP.
    internal static object? CoercerEtat(DependencyObject d, object? baseValue)
    {
        if (baseValue is ValidationState etat)
            return Enum.IsDefined(typeof(ValidationState), etat) ? etat : null;
        return baseValue;
    }

    // Coercition ValidationMessagePosition : hors enum ->
    // Below (défaut).
    internal static object CoercerPosition(DependencyObject d, object baseValue)
    {
        if (baseValue is ValidationMessagePosition position)
            return Enum.IsDefined(typeof(ValidationMessagePosition), position)
                ? position
                : ValidationMessagePosition.Below;
        return baseValue;
    }

    // Coercition ValidationMessageLines : borné [1, 5].
    internal static object CoercerLignes(DependencyObject d, object baseValue)
    {
        if (baseValue is int lignes) return BornerLignes(lignes);
        return baseValue;
    }

    /// <summary>
    /// État effectif et messages, à partir des deux sources
    /// (fonction pure, extraite pour les tests console) :
    /// 1) Error si l'app dit Error OU si la règle interne
    ///    active dit invalide (une app ne peut pas « verdir »
    ///    un champ que son propre masque refuse) ;
    /// 2) sinon Success si l'app dit Success (une règle
    ///    interne ne produit jamais un Succès seule : « le
    ///    format matche » n'est pas « bravo ») ;
    /// 3) sinon Normal.
    /// Aucune source (état app null et pas de règle interne
    /// active) : effectif null, validation éteinte, aucun
    /// espace. EspaceArme : l'état app non null arme
    /// toujours ; la règle interne arme sauf si son message
    /// est masqué par l'hôte (ShowErrorMessage=False sur
    /// TextBoxCustom : la bordure reste, la rangée non).
    /// MessageAffiche : le message de l'app s'il est non
    /// vide, sinon le message interne en Error (si affiché),
    /// sinon rien (bordure seule). En Normal, aucun message
    /// par défaut (rapport Samuel v0.1.87 : « pas de message
    /// de validation en état normal, par défaut ») : la
    /// réserve reste allouée (rangée Hidden, aucun saut),
    /// mais le message ne s'affiche que si l'app pose
    /// ShowNormalValidationMessage=True — alors sans glyphe
    /// et en pinceau neutre. Un Normal venu de la seule
    /// règle interne n'affiche jamais un message d'app
    /// périmé : il faut l'état Normal explicite de l'app.
    /// MessageUia : même choix en Error/Success, mais le
    /// message interne y reste servi même quand son
    /// affichage visuel est masqué (comportement historique
    /// du HelpText TextBox) ; en Normal, rien : le HelpText
    /// reste réservé aux verdicts Error/Success
    /// (VALSTATE-05), le message Normal est visuel seulement.
    /// </summary>
    internal static (ValidationState? Effectif, string? MessageAffiche, string? MessageUia, bool EspaceArme) Calculer(
        ValidationState? etatApp, string? messageApp,
        bool regleInterneActive, bool regleInterneInvalide, string? messageInterne, bool afficherMessageInterne,
        bool afficherMessageNormal = false)
    {
        if (etatApp == null && !regleInterneActive)
            return (null, null, null, false);

        ValidationState effectif =
            (regleInterneInvalide || etatApp == ValidationState.Error) ? ValidationState.Error
            : etatApp == ValidationState.Success ? ValidationState.Success
            : ValidationState.Normal;

        bool espaceArme = etatApp != null || afficherMessageInterne;

        string? messageUia = effectif switch
        {
            ValidationState.Error => !string.IsNullOrEmpty(messageApp) ? messageApp
                : !string.IsNullOrEmpty(messageInterne) ? messageInterne : null,
            ValidationState.Success => string.IsNullOrEmpty(messageApp) ? null : messageApp,
            _ => null
        };

        string? messageAffiche = !espaceArme ? null : effectif switch
        {
            ValidationState.Error => !string.IsNullOrEmpty(messageApp) ? messageApp
                : (afficherMessageInterne && !string.IsNullOrEmpty(messageInterne)) ? messageInterne : null,
            ValidationState.Success => string.IsNullOrEmpty(messageApp) ? null : messageApp,
            ValidationState.Normal => afficherMessageNormal
                && etatApp == ValidationState.Normal
                && !string.IsNullOrEmpty(messageApp) ? messageApp : null,
            _ => null
        };

        return (effectif, messageAffiche, messageUia, espaceArme);
    }

    // Texte affiché du message : plafond 1 000 caractères +
    // « … », sans couper une paire de substitution (fonction
    // pure, extraite pour les tests console). La propriété
    // de l'app n'est jamais modifiée.
    internal static string TexteAfficheValidation(string texte)
        => BornerTexte(texte, PlafondMessageAffiche);

    // Texte servi en HelpText UIA : plafond 4 000 (un lecteur
    // d'écran n'a pas à avaler un message hostile géant).
    internal static string TexteUiaValidation(string texte)
        => BornerTexte(texte, PlafondMessageUia);

    private static string BornerTexte(string texte, int plafond)
    {
        if (texte.Length <= plafond) return texte;
        int coupe = char.IsHighSurrogate(texte[plafond - 1]) ? plafond - 1 : plafond;
        return texte.Substring(0, coupe) + "…";
    }

    // Glyphe d'état devant le message (« ⚠ » en Error, « ✓ »
    // en Success) : la couleur seule ne doit pas porter
    // l'information (daltonisme, impression noir et blanc).
    // Aucun glyphe en Normal (fonction pure, extraite pour
    // les tests console). Le glyphe est dessiné par le bloc
    // (enfant visuel de ValidationTextBlock, voir UpdateValidationCore) :
    // le Text du bloc reste exactement le message, sans
    // préfixe ni placeholder.
    internal static string GlypheValidation(ValidationState effectif, bool icone)
    {
        if (!icone) return string.Empty;
        return effectif switch
        {
            ValidationState.Error => "⚠",
            ValidationState.Success => "✓",
            _ => string.Empty
        };
    }

    // Hauteur réservée : hauteur d'une ligne × lignes,
    // arrondie au supérieur pour que le MinHeight de la
    // rangée couvre toujours la hauteur réelle du texte
    // (sinon l'état Visible mesurerait un cheveu de plus que
    // l'état Hidden et le layout sauterait). Hauteur de ligne
    // non finie ou négative (police hostile) : repli 16 px
    // par ligne (fonction pure, extraite pour les tests
    // console).
    internal static double HauteurReservePure(double hauteurLigne, int lignes)
    {
        int bornees = BornerLignes(lignes);
        double hauteur = hauteurLigne * bornees;
        if (!Compat.EstFini(hauteur) || hauteur <= 0) hauteur = bornees * 16.0;
        return Math.Ceiling(hauteur);
    }

    // Hauteur d'une ligne pour la police du contrôle, mesurée
    // sur une sonde « Ag » (montante + descendante). Jamais
    // de levée : repli FontSize × 1,4 borné, puis 16.
    internal static double HauteurLigne(Controls.Control hote)
        => HauteurLigneCore(hote, hote.FontSize, hote.FontFamily, hote.FontStyle, hote.FontWeight, hote.FontStretch);

    internal static double HauteurLigne(ValidationTextBlock bloc)
        => HauteurLigneCore(bloc, bloc.FontSize, bloc.FontFamily, bloc.FontStyle, bloc.FontWeight, bloc.FontStretch);

    private static double HauteurLigneCore(FrameworkElement hote, double taillePolice,
        FontFamily? famille, FontStyle style, FontWeight poids, FontStretch etirement)
    {
        double taille = taillePolice;
        if (!Compat.EstFini(taille) || taille <= 0) taille = 12.0;
        try
        {
            double dpi = 1.0;
            try { dpi = VisualTreeHelper.GetDpi(hote).PixelsPerDip; }
            catch { /* DPI illisible : 1.0, la métrique reste en DIPs */ }
            if (!Compat.EstFini(dpi) || dpi <= 0) dpi = 1.0;
            var typeface = new Typeface(
                famille ?? new FontFamily("Segoe UI"),
                style, poids, etirement);
            var sonde = new FormattedText(
                "Ag", CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                typeface, taille, Media.Brushes.Black, dpi);
            double hauteur = sonde.Height;
            if (Compat.EstFini(hauteur) && hauteur > 0) return hauteur;
        }
        catch
        {
            // Police hostile ou absente : repli ci-dessous.
        }
        return taille * 1.4;
    }

    // Pinceau du message : ValidationMessageForeground de
    // l'app d'abord ; sinon le pinceau d'état (succès :
    // ValidationSuccessBrush ou le vert gelé ; erreur :
    // ErrorForeground hérité de TextBoxCustom, puis
    // ValidationErrorBrush, puis ErrorBorderBrush hérité,
    // puis le rouge gelé — priorité de compatibilité
    // TextBox, fiche §3.5). En Normal (message visuel de
    // l'app, journal 292) sans ValidationMessageForeground :
    // null = neutre, UpdateValidation laisse le bloc hériter
    // du Foreground du champ (suivi de thème par héritage,
    // jamais le rouge d'erreur pour un message neutre).
    internal static Brush? PinceauMessage(
        ValidationState? effectif, Brush? messageForeground,
        Brush? errorBrush, Brush? successBrush,
        Brush? legacyErrorForeground = null, Brush? legacyErrorBorderBrush = null)
    {
        if (messageForeground != null) return messageForeground;
        if (effectif == ValidationState.Success)
            return successBrush ?? VertValidation;
        if (effectif == ValidationState.Error)
            return legacyErrorForeground ?? errorBrush ?? legacyErrorBorderBrush ?? RougeValidation;
        return null;
    }

    /// <summary>
    /// Rend l'état effectif dans le TextBlock du message :
    /// rangée réservée (MinHeight constant, Hidden sans
    /// message, Collapsed si éteint), texte borné avec
    /// glyphe, pinceau, position Above/Below quand le parent
    /// est la grille des templates de la librairie (3 rangées
    /// message / champ / message, 4 pour PasswordRevealCustom
    /// qui ajoute la barre de force sous le champ ; un
    /// template consommateur garde sa propre
    /// géométrie : seuls le texte, la visibilité, le plafond
    /// de lignes et le MinHeight sont posés). pinceauMessage
    /// null = le bloc hérite du Foreground du champ (message
    /// Normal neutre). bloc null
    /// (template sans la partie) : ne fait rien, la bordure
    /// et le HelpText fonctionnent quand même (RA6.1).
    /// Threads : renvoi synchrone sur le thread d'interface,
    /// comme BadgeHelper.UpdateBadge.
    /// </summary>
    public static void UpdateValidation(
        Controls.TextBlock? bloc, Controls.Control hote,
        ValidationState? effectif, string? messageAffiche, bool espaceArme,
        ValidationMessagePosition position, int lignes, Brush? pinceauMessage, bool icone)
    {
        RenvoiUI.Executer(hote,
            () => UpdateValidationCore(bloc, hote, effectif, messageAffiche, espaceArme, position, lignes, pinceauMessage, icone),
            "ValidationHelper.UpdateValidation");
    }

    private static void UpdateValidationCore(
        Controls.TextBlock? bloc, Controls.Control hote,
        ValidationState? effectif, string? messageAffiche, bool espaceArme,
        ValidationMessagePosition position, int lignes, Brush? pinceauMessage, bool icone)
    {
        // Espace Expander d'abord, même sans partie message
        // (template consommateur) : armé = réserve + marge
        // en dessous du champ, éteint = 0, Height du champ
        // jamais touchée.
        PoserEspaceValidation(hote,
            espaceArme && effectif != null
                ? HauteurReservePure(HauteurLigne(hote), BornerLignes(lignes)) + 2
                : 0);
        if (bloc == null) return;
        // Éteint : hauteur zéro, visuel historique inchangé.
        // Court-circuit (journal 291, PERF-09) : validation
        // éteinte et bloc déjà replié vide = rien à poser.
        // RefreshValidation part à chaque frappe/pose des
        // contrôles couverts ; sans ce garde, chaque pose
        // repayait les poses DP du bloc éteint même quand la
        // fonctionnalité n'a jamais été armée.
        if ((!espaceArme || effectif == null)
            && bloc.Visibility == Visibility.Collapsed
            && bloc.Text.Length == 0 && bloc.MinHeight == 0)
            return;
        if (!espaceArme || effectif == null)
        {
            if (bloc is ValidationTextBlock blocEteint)
            {
                blocEteint.LignesReserve = 0;
                blocEteint.PoserGlyphe(string.Empty);
            }
            bloc.Text = string.Empty;
            bloc.MinHeight = 0;
            bloc.MaxHeight = double.PositiveInfinity;
            bloc.Visibility = Visibility.Collapsed;
            return;
        }

        int bornees = BornerLignes(lignes);
        bloc.TextWrapping = TextWrapping.Wrap;
        bloc.TextTrimming = TextTrimming.CharacterEllipsis;
        // WPF n'a pas de MaxLines (c'est UWP) : le plafond de
        // lignes passe par MaxHeight = hauteur réservée, et
        // TextTrimming pose le « … » sur la dernière ligne
        // visible. MinHeight = MaxHeight : la rangée mesure
        // exactement la réserve, message visible ou non.
        double reserve = HauteurReservePure(HauteurLigne(hote), bornees);
        if (bloc is ValidationTextBlock blocArme) blocArme.LignesReserve = bornees;
        bloc.MinHeight = reserve;
        bloc.MaxHeight = reserve;
        if (pinceauMessage == null)
        {
            // Neutre (Normal sans pinceau d'app) : hériter du
            // Foreground du champ plutôt qu'un snapshot.
            bloc.ClearValue(Controls.TextBlock.ForegroundProperty);
        }
        else
        {
            bloc.Foreground = PinceauHelper.Transfere(pinceauMessage) ?? RougeValidation;
        }

        if (string.IsNullOrEmpty(messageAffiche))
        {
            // Armé sans message : la place est gardée, rien ne
            // se dessine (Hidden, pas Collapsed — c'est toute
            // la contrainte « aucun saut »).
            bloc.Text = string.Empty;
            if (bloc is ValidationTextBlock blocVide) blocVide.PoserGlyphe(string.Empty);
            bloc.Visibility = Visibility.Hidden;
        }
        else
        {
            string texte = TexteAfficheValidation(messageAffiche);
            string glyphe = GlypheValidation(effectif.Value, icone);
            // Text = exactement le message borné (contrat
            // journal 292) : les consommateurs et les
            // scénarios historiques lisent Text (VALSTATE-04,
            // SEC-20). Le glyphe n'entre ni dans Text ni dans
            // Inlines : l'ancien InlineUIContainer valait un
            // caractère placeholder dans le TextContainer et
            // chaque repose accumulait un espace en tête du
            // Text relu («  Bravo », plafond 1 002 au lieu de
            // 1 001). ValidationTextBlock le dessine en enfant
            // visuel dans son Padding de début. Un template
            // consommateur en TextBlock plain reçoit le texte
            // exact et la visibilité, sans glyphe (dégradation
            // nommée, comme la perte du Raw-only).
            bloc.Text = texte;
            if (bloc is ValidationTextBlock blocGlyphe) blocGlyphe.PoserGlyphe(glyphe);
            bloc.Visibility = Visibility.Visible;
        }

        // Position : la grille racine des templates de la
        // librairie a 3 rangées (message / champ / message),
        // 4 pour PasswordRevealCustom (message / champ /
        // force / message, rapport v0.1.87) ; le bloc se
        // range en 0 (Above) ou en dernière rangée (Below),
        // marge du côté du champ. Tout autre parent : le
        // template consommateur garde sa géométrie.
        if (bloc.Parent is Controls.Grid grille
            && (grille.RowDefinitions.Count == 3 || grille.RowDefinitions.Count == 4))
        {
            bool auDessus = position == ValidationMessagePosition.Above;
            Controls.Grid.SetRow(bloc, auDessus ? 0 : grille.RowDefinitions.Count - 1);
            bloc.Margin = auDessus ? new Thickness(8, 0, 8, 2) : new Thickness(8, 2, 8, 0);
        }
    }

    // Notification UIA sur changement du HelpText effectif
    // seulement (ancien/nouveau calculés avec la priorité
    // « aide posée par l'app > message de validation »,
    // même patron que LeverChangementStatutBadge) : une app
    // qui revalide à chaque frappe ne spamme pas le lecteur
    // d'écran quand le verdict ne change pas. Peer obtenu
    // par FromElement, jamais créé pour l'occasion ; jamais
    // de levée (un callback de DP ne doit pas faire échouer
    // le SetValue du consommateur).
    internal static void NotifierUia(FrameworkElement hote, string ancienMessageUia, string nouveauMessageUia)
    {
        try
        {
            string? aide = null;
            try { aide = System.Windows.Automation.AutomationProperties.GetHelpText(hote); }
            catch { /* aide illisible : le message décide */ }
            string ancien = !string.IsNullOrEmpty(aide) ? aide : ancienMessageUia;
            string nouveau = !string.IsNullOrEmpty(aide) ? aide : nouveauMessageUia;
            if (string.Equals(ancien, nouveau, StringComparison.Ordinal)) return;
            UiaHelper.LeverProprieteConnecteeUia(
                FrameworkElementAutomationPeer.FromElement(hote),
                System.Windows.Automation.AutomationElementIdentifiers.HelpTextProperty, ancien, nouveau);
        }
        catch
        {
            // Notification au mieux : le HelpText reste lisible
            // par GetHelpTextCore à la prochaine lecture.
        }
    }
}
/// <summary>
/// Foreground qui suit le thème, avec retombée lisible sans thème
/// .
///
/// Le problème : CheckBoxCustom / ToggleSwitchCustom (et
/// RadioButtonCustom) héritent du style implicite WPF du CheckBox,
/// dont un Setter pose Foreground = ControlTextBrush (noir). Un
/// Setter de Style bat l'héritage : sans rien, le libellé reste
/// noir même dans une fenêtre sombre au Foreground blanc.
///
/// Le mécanisme, en deux temps :
///   1. Thème appliqué (la clé ThemeForeground existe, via
///      ThemeManager.ApplyTheme ou un App.xaml qui la définit) :
///      SetResourceReference — une référence DynamicResource au
///      niveau « valeur locale », qui bat le Setter du style
///      implicite et suit les changements de thème.
///   2. Aucun thème (projet externe qui n'appelle jamais
///      ApplyTheme) : la référence tomberait en UnsetValue et le
///      Setter noir reprendrait — noir sur fond sombre illisible.
///      On pose alors un Binding sur le Foreground de l'ancêtre
///      Control le plus proche : sa valeur effective EST la valeur
///      héritée que le contrôle aurait reçue sans le Setter du
///      style (les panneaux entre les deux ne posent pas de
///      Foreground), donc le libellé suit la fenêtre, claire ou
///      sombre. Repli noir s'il n'y a aucun ancêtre Control.
///
/// Si l'utilisateur pose son propre Foreground (attribut XAML ou
/// Binding), le helper se retire pour de bon : sa valeur gagne,
/// comme avec le SetResourceReference d'origine (compromis RA5.4 :
/// un Setter de Style, lui, ne peut toujours pas écraser).
/// L'abonnement à ThemeChanged vit entre Loaded et Unloaded :
/// aucun contrôle ne fuit dans l'événement statique.
/// </summary>
internal sealed class ThemeForegroundFallback
{
    private readonly Controls.Control _control;
    private bool _managed = true;       // faux dès que l'utilisateur pose son Foreground
    private bool _fallbackActive;       // vrai quand le Binding ancêtre est posé
    private bool _subscribed;

    public ThemeForegroundFallback(Controls.Control control)
    {
        _control = control;
        _control.SetResourceReference(Controls.Control.ForegroundProperty, ThemeManager.ForegroundKey);
        _control.Loaded += OnLoaded;
        _control.Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!_subscribed)
        {
            ThemeManager.ThemeChanged += OnThemeChanged;
            _subscribed = true;
        }
        Refresh();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_subscribed)
        {
            ThemeManager.ThemeChanged -= OnThemeChanged;
            _subscribed = false;
        }
    }

    private void OnThemeChanged(object? sender, ThemeChangedEventArgs e) => Refresh();

    /// <summary>
    /// Repose la bonne source de Foreground : la référence au thème
    /// si la clé existe, sinon le Binding sur l'ancêtre. À appeler
    /// dans OnApplyTemplate (le XAML a déjà posé ses attributs :
    /// un Foreground d'utilisateur y est détecté et respecté).
    /// </summary>
    public void Refresh()
    {
        // Défense en profondeur : Refresh roule depuis OnLoaded et
        // depuis l'événement statique ThemeChanged — une exception
        // ici (ressource consommateur qui lève à la résolution, état
        // d'arbre transitoire) remonterait dans le chargement de la
        // fenêtre ou dans ApplyTheme et planterait l'hôte pour un
        // simple repli de couleur de texte. En cas d'échec, on garde
        // la source actuelle : le prochain Refresh (Loaded ou
        // changement de thème) réessaiera.
        try { RefreshInterne(); }
        catch (Exception) { /* repli de couleur : jamais planter l'hôte */ }
    }

    private void RefreshInterne()
    {
        if (!_managed) return;

        // L'utilisateur a posé son propre Foreground après le
        // constructeur : valeur locale sans expression (attribut
        // XAML, code) ou Binding qui n'est pas notre retombée.
        // On se retire : sa valeur gagne pour toujours.
        ValueSource source = DependencyPropertyHelper.GetValueSource(
            _control, Controls.Control.ForegroundProperty);
        bool userBinding = BindingOperations.GetBindingExpressionBase(
            _control, Controls.Control.ForegroundProperty) != null && !_fallbackActive;
        if ((source.BaseValueSource == BaseValueSource.Local && !source.IsExpression) || userBinding)
        {
            _managed = false;
            return;
        }

        // Garde : une ressource différée qui lève à sa réalisation =
        // clé absente, la retombée Binding ci-dessous s'applique.
        bool cleThemePresente;
        try
        {
            cleThemePresente = _control.TryFindResource(ThemeManager.ForegroundKey) is Brush;
        }
        catch
        {
            cleThemePresente = false;
        }
        if (cleThemePresente)
        {
            if (_fallbackActive)
            {
                _control.SetResourceReference(Controls.Control.ForegroundProperty, ThemeManager.ForegroundKey);
                _fallbackActive = false;
            }
        }
        else if (!_fallbackActive)
        {
            _control.SetBinding(Controls.Control.ForegroundProperty, new Binding(nameof(Controls.Control.Foreground))
            {
                RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Controls.Control), 1),
                FallbackValue = Media.Brushes.Black,
                TargetNullValue = Media.Brushes.Black
            });
            _fallbackActive = true;
        }
    }
}
/// <summary>
/// Pinceau par défaut relié au thème, avec retombée lisible sans
/// thème (lot 278, sélecteur de thème vitrine : la bulle de
/// sélection restait cyan codé en dur, pas reliée au thème).
/// Même patron que ThemeForegroundFallback : clé Theme* présente
/// = SetResourceReference (suit les changements de thème en
/// direct) ; clé absente = pinceau de retombée historique posé en
/// valeur locale. Si l'utilisateur pose sa propre valeur (XAML,
/// code, Binding), le helper se retire pour de bon : sa valeur
/// gagne toujours. Un Setter de Style ne peut pas écraser la
/// référence locale (même compromis que ThemeForegroundFallback).
/// </summary>
internal sealed class ThemeBrushFallback
{
    private readonly FrameworkElement _element;
    private readonly DependencyProperty _property;
    private readonly string _key;
    private readonly Brush _fallback;
    private bool _managed = true;
    private bool _fallbackActive;
    private bool _subscribed;

    public ThemeBrushFallback(FrameworkElement element, DependencyProperty property, string key, Brush fallback)
    {
        _element = element;
        _property = property;
        _key = key;
        _fallback = fallback;
        _element.SetResourceReference(_property, _key);
        _element.Loaded += OnLoaded;
        _element.Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (!_subscribed)
        {
            ThemeManager.ThemeChanged += OnThemeChanged;
            _subscribed = true;
        }
        Refresh();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_subscribed)
        {
            ThemeManager.ThemeChanged -= OnThemeChanged;
            _subscribed = false;
        }
    }

    private void OnThemeChanged(object? sender, ThemeChangedEventArgs e) => Refresh();

    public void Refresh()
    {
        try { RefreshInterne(); }
        catch (Exception) { /* repli de couleur : jamais planter l'hôte */ }
    }

    private void RefreshInterne()
    {
        if (!_managed) return;
        ValueSource source = DependencyPropertyHelper.GetValueSource(_element, _property);
        bool userBinding = BindingOperations.GetBindingExpressionBase(_element, _property) != null;
        if ((source.BaseValueSource == BaseValueSource.Local && !source.IsExpression && !_fallbackActive) || userBinding)
        {
            _managed = false;
            return;
        }
        bool cleThemePresente;
        try { cleThemePresente = _element.TryFindResource(_key) is Brush; }
        catch { cleThemePresente = false; }
        if (cleThemePresente)
        {
            if (_fallbackActive)
            {
                _element.SetResourceReference(_property, _key);
                _fallbackActive = false;
            }
        }
        else if (!_fallbackActive)
        {
            _element.SetValue(_property, _fallback);
            _fallbackActive = true;
        }
    }
}
/// <summary>
/// Pose silencieuse de valeurs : charge des valeurs
/// dans des contrôles sans lever les événements CLR que la
/// librairie lève depuis ses callbacks de DependencyProperty.
/// C'est la réponse aux gardes « _chargement » que chaque projet
/// externe devait écrire à la main (constat MesFilms) : poser une
/// valeur en code levait les mêmes événements qu'un geste, et
/// recharger une page déclenchait sauvegardes et cascades.
///
/// Ce qui continue de marcher pendant le scope : les valeurs des
/// DependencyProperty changent (coercition comprise), les Bindings
/// circulent — une source TwoWay reçoit la nouvelle valeur et son
/// setter est appelé — et la synchronisation interne des contrôles
/// suit (compteurs, aperçu, pastilles, rendu). Seuls les
/// événements CLR gardés par <see cref="IsSilent"/> sont retenus.
///
/// Limites honnêtes :
/// - Un événement n'est supprimé que si le contrôle le garde par
///   IsSilent au point où il le lève. Depuis la v56, tous les
///   événements levés depuis les callbacks de DependencyProperty
///   sont gardés : ValueChanged (NumericUpDown, Rating,
///   ProgressBar, CircularProgressBar, RangeSlider),
///   SelectionChanged (ComboBox, SegmentedControl),
///   SelectedDateChanged / DisplayDateChanged / CalendarOpened /
///   CalendarClosed (DatePicker), TimeChanged et DropDownOpened /
///   DropDownClosed (TimePicker, ComboBox, ColorPicker),
///   ColorChanged, TagsChanged / TagAdded / TagRemoved,
///   PageChanged, Expanded / Collapsed, PasswordChanged,
///   IsPasswordRevealedChanged, SelectedFilePathChanged,
///   Opened / Closed (Toast), DataChanged (DataHelper) et
///   TextChanged / SelectionChanged (RichTextBox).
/// - Les gestes terminés ne sont PAS supprimés : Click,
///   DragCompleted, ColorConfirmed, FilePicked, Search,
///   SearchIconClicked, SuggestionChosen / SuggestionSelected.
///   Ils partent d'un geste, pas d'une pose de valeur — et un
///   geste ne peut pas survenir pendant le scope (synchrone,
///   thread UI). ThemeManager.ThemeChanged (action de l'app)
///   n'est pas supprimé non plus. Cas limite documenté
/// ColorConfirmed du
///   ColorPickerCustom n'est volontairement PAS gardé par
///   IsSilent — confirmer une couleur est un geste terminé,
///   comme Click, pas une pose de valeur. Poser Color pendant
///   un scope retient ColorChanged (gardé), mais une
///   confirmation déclenchée par code pendant le scope lève
///   quand même ColorConfirmed : c'est voulu, l'app qui
///   confirme demande explicitement l'action.
/// - Les événements hérités de WPF ne sont PAS supprimables :
///   RangeBase.ValueChanged (Slider, ProgressBar de base),
///   TextBox.TextChanged routé, Checked / Unchecked routés,
///   Selector.SelectionChanged... WPF les lève lui-même, la
///   librairie ne peut pas les intercepter. Les notifications de
///   changement de DependencyProperty (AddValueChanged, Bindings,
///   INotifyPropertyChanged de la source) continuent aussi.
/// - Les gestes de l'utilisateur ne sont pas touchés : le scope
///   est synchrone sur le thread UI, aucun geste ne peut survenir
///   pendant le bloc ; hors du scope, tout repart normalement.
///   Ne pas garder le scope ouvert pendant un await, un
///   Dispatcher.BeginInvoke ou un timer : il doit couvrir
///   seulement les poses synchrones, sur le thread de Begin
///   (le thread UI). Si Dispose roule quand même sur un autre
///   thread (continuation d'await sans contexte), le scope se
///   ferme là où il s'est ouvert : le compteur du thread
///   créateur est décrémenté, donc ce thread ne reste pas
/// silencieux pour toujours — et un Debug.Assert
///   signale l'usage hors contrat en débogage.
/// </summary>
/// <example>
/// Charger une fiche sans déclencher les sauvegardes :
/// <code>
/// using (SilentUpdate.Begin())
/// {
///     note.Value = film.Note;
///     editeur.Text = film.Critique;
/// }
/// // Ici, les événements repartent normalement : la prochaine
/// // frappe de l'utilisateur lèvera TextChanged comme d'habitude.
/// </code>
/// </example>
public static class SilentUpdate
{
    // Compteur par thread : les scopes s'imbriquent (un Begin dans
    // un Begin reste silencieux jusqu'au Dispose le plus externe)
    // et un scope ouvert sur un thread d'arrière-plan ne rend pas
    // le thread UI silencieux. Le thread UI est le cas normal :
    // toutes les poses de valeurs WPF y roulent.
    // Le compteur est un objet (pas un int [ThreadStatic]) pour
    // que Dispose puisse fermer le compteur du thread CRÉATEUR
    // même s'il roule sur un autre thread (v57, C20) : Portee
    // capture la référence du compteur au Begin, et le décrémente
    // à la fermeture, là où le scope s'est ouvert.
    [ThreadStatic]
    private static Compteur? _compteur;

    private sealed class Compteur
    {
        public int Profondeur;
    }

    /// <summary>
    /// Vrai pendant un scope ouvert par <see cref="Begin"/> sur ce
    /// thread. Les callbacks de la librairie testent cette
    /// propriété avant de lever leur événement CLR :
    /// <c>if (!SilentUpdate.IsSilent) MonEvenement?.Invoke(...);</c>
    /// </summary>
    public static bool IsSilent => _compteur != null && Volatile.Read(ref _compteur.Profondeur) > 0;

    /// <summary>
    /// Ouvre un scope silencieux. À utiliser avec using : Dispose
    /// roule même si le bloc lance une exception, donc le compteur
    /// ne reste jamais coincé à silencieux. Les scopes s'imbriquent
    /// sans danger (compteur), et un Dispose double est sans effet.
    /// Dispose ferme le compteur du thread de Begin même s'il
    /// roule sur un autre thread (v57, C20) ; en débogage, un
    /// Debug.Assert signale ce Dispose hors contrat — le scope
    /// doit rester synchrone, sans await entre Begin et Dispose.
    /// </summary>
    public static IDisposable Begin()
    {
        Compteur compteur = _compteur ??= new Compteur();
        Interlocked.Increment(ref compteur.Profondeur);
        return new Portee(compteur, Environment.CurrentManagedThreadId);
    }

    private sealed class Portee : IDisposable
    {
        private readonly Compteur _compteurCreateur;
        private readonly int _threadCreateur;
        private int _terminee;

        public Portee(Compteur compteurCreateur, int threadCreateur)
        {
            _compteurCreateur = compteurCreateur;
            _threadCreateur = threadCreateur;
        }

        public void Dispose()
        {
            // Idempotent, même entre threads : un second Dispose
            // (ex. : Dispose manuel plus celui du using) ne
            // décrémente pas le scope d'un autre Begin.
            if (Interlocked.Exchange(ref _terminee, 1) != 0) return;
            // Ferme là où le scope s'est ouvert : le compteur du
            // thread créateur, pas celui du thread courant. Fermé
            // AVANT l'assert : la correction ne dépend pas du
            // diagnostic.
            Interlocked.Decrement(ref _compteurCreateur.Profondeur);
            // Garde Debug (v57, C20) : le contrat reste « Dispose
            // sur le thread de Begin » ; hors contrat, le compteur
            // est déjà fermé (ci-dessus), mais on signale l'usage
            // en débogage.
            Debug.Assert(
                Environment.CurrentManagedThreadId == _threadCreateur,
                "SilentUpdate.Dispose roule sur un autre thread que Begin : le scope doit rester synchrone (pas d'await entre Begin et Dispose). Le compteur du thread créateur est fermé quand même.");
        }
    }
}
