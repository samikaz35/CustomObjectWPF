using System.Diagnostics;

namespace StressTest.Services;

/// <summary>
/// Attribution « parité native » du filet Dispatcher,
/// scopée UIA-11 (décision Samuel 2026-12-09 13:59,
/// option A) : pendant UIA-11, le scénario pose un
/// ListBox natif témoin à côté des contrôles librairie ;
/// sur la machine de Samuel (auditeurs UIA présents),
/// le peer NATIF du témoin exécute le GetHashCode /
/// Equals de l'item hostile et lève vers le Dispatcher
/// (journal local 2026-12-09, fautes 1-2) — zéro frame
/// librairie. Ce n'est pas une faute librairie : le
/// filet l'attribue « parité native » au lieu de
/// forcer Crash. Toute autre exception garde le
/// comportement du filet inchangé (échec fermé).
///
/// Discrimination sur la pile complète (exception +
/// chaîne InnerException), jamais sur le message :
/// (1) aucune frame librairie (assembly CustomObjectWPF
/// ou namespace CustomObjectWPF) — une seule suffit à
/// refuser l'attribution ; (2) au moins une frame de
/// peer natif témoin (ItemPeersStorage,
/// ItemsControlAutomationPeer, ItemAutomationPeer de
/// System.Windows.Automation.Peers) ; (3) une frame
/// d'entrée native qui pilote le stockage / la
/// recherche de conteneur d'un ItemsControl
/// (ItemsControlAutomationPeer.GetChildrenCore ou
/// .FindOrCreateItemAutomationPeer) ; (4) un des deux
/// mécanismes natifs prouvés par les piles du témoin :
/// hachage (GetHashCode consommateur → Hashtable →
/// ItemPeersStorage) ou recherche de conteneur
/// (Equals consommateur → ItemsControl.EqualsEx →
/// GetWrapper/GetWrapperPeer/ContainerFromItem).
///
/// Pourquoi un peer librairie ne peut pas produire
/// cette pile (vérification adversaire) : les peers
/// ListBox/TabControl de la librairie remplacent
/// GetChildrenCore et FindOrCreateItemAutomationPeer
/// (dispatch virtuel : la frame déclarante est
/// CustomObjectWPF, méthodes trop grosses pour être
/// inlinées), attrapent l'échec du stockage natif en
/// repli par référence (ReferenceEquals, aucun
/// hachage d'item), neutralisent les stockages natifs
/// en identité et le wrapper dès le constructeur du
/// peer d'item — les deux mécanismes exigés ci-dessus
/// sont donc inatteignables depuis un peer librairie
/// sans frame librairie. Les entrées natives qui
/// contournent les deux pilotes (setter
/// AncestorsInvalid d'un peer d'item, GetChildrenCore
/// d'un peer de groupe natif) ne portent pas la frame
/// d'entrée (3) : non attribuées, filet inchangé.
/// </summary>
internal static class AttributionPariteNative
{
    /// <summary>
    /// Frames (type déclarant complet, assembly, méthode)
    /// de la pile complète : l'exception et sa chaîne
    /// InnerException. Les frames sans méthode ou sans
    /// type déclarant (frames natives) sont écartées —
    /// elles ne peuvent prouver ni la librairie ni le
    /// témoin, l'attribution reste fermée sans les
    /// frames nommées exigées.
    /// </summary>
    internal static List<(string TypeComplet, string Assemblee, string Methode)> FramesDe(Exception ex)
    {
        var frames = new List<(string TypeComplet, string Assemblee, string Methode)>();
        for (Exception? courant = ex; courant != null; courant = courant.InnerException)
        {
            foreach (StackFrame frame in new StackTrace(courant, false).GetFrames() ?? Array.Empty<StackFrame>())
            {
                var methode = frame.GetMethod();
                Type? type = methode?.DeclaringType;
                if (methode == null || type == null) continue;
                frames.Add((type.FullName ?? type.Name, type.Assembly.GetName().Name ?? "", methode.Name));
            }
        }
        return frames;
    }

    /// <summary>
    /// Vrai si la pile est celle du peer natif témoin
    /// (parité native UIA-11) : voir le résumé de la
    /// classe pour les quatre conditions. Fonction pure
    /// sur des noms de frames, testable hors WPF.
    /// </summary>
    internal static bool EstPariteNativeUIA11(
        IReadOnlyList<(string TypeComplet, string Assemblee, string Methode)> frames)
    {
        bool peerNatif = false;
        bool entreeNative = false;
        bool stockageNatif = false;
        bool tableHachage = false;
        bool hachageHostile = false;
        bool equalsEx = false;
        bool wrapperOuConteneur = false;
        bool equalsHostile = false;

        foreach (var (type, assemblee, methode) in frames)
        {
            // Une seule frame librairie = filet, exactement
            // comme avant : l'exécution est passée par la
            // librairie, elle répond de l'exception.
            if (assemblee == "CustomObjectWPF" || EstTypeLibrairie(type))
                return false;

            string espace = EspaceNoms(type);
            string simple = NomSimple(type);
            bool peerWpf = espace == "System.Windows.Automation.Peers";

            if (peerWpf && simple is "ItemPeersStorage" or "ItemsControlAutomationPeer" or "ItemAutomationPeer")
                peerNatif = true;
            if (peerWpf && simple == "ItemsControlAutomationPeer"
                && methode is "GetChildrenCore" or "FindOrCreateItemAutomationPeer")
                entreeNative = true;
            if (peerWpf && simple == "ItemPeersStorage")
                stockageNatif = true;
            if (type == "System.Collections.Hashtable")
                tableHachage = true;
            if (espace == "System.Windows.Controls" && simple == "ItemsControl" && methode == "EqualsEx")
                equalsEx = true;
            if (methode is "GetWrapperPeer" or "GetWrapper" or "ContainerFromItem")
                wrapperOuConteneur = true;
            // Code consommateur exécuté par le mécanisme
            // natif : GetHashCode / Equals d'un type hors
            // framework (l'item hostile du scénario) — les
            // Equals/GetHashCode du framework (Object,
            // String…) ne comptent pas.
            bool consommateur = !EstFramework(espace);
            if (consommateur && methode == "GetHashCode") hachageHostile = true;
            if (consommateur && methode == "Equals") equalsHostile = true;
        }

        bool mecanismeStockage = stockageNatif && tableHachage && hachageHostile;
        bool mecanismeRecherche = equalsEx && wrapperOuConteneur && equalsHostile;
        return peerNatif && entreeNative && (mecanismeStockage || mecanismeRecherche);
    }

    private static bool EstTypeLibrairie(string type)
        => type == "CustomObjectWPF"
            || type.StartsWith("CustomObjectWPF.", StringComparison.Ordinal)
            || type.StartsWith("CustomObjectWPF+", StringComparison.Ordinal);

    private static bool EstFramework(string espace)
        => espace == "System" || espace.StartsWith("System.", StringComparison.Ordinal)
            || espace == "Microsoft" || espace.StartsWith("Microsoft.", StringComparison.Ordinal);

    private static string EspaceNoms(string type)
    {
        int point = type.LastIndexOf('.');
        return point < 0 ? "" : type[..point];
    }

    // Nom simple sans arité générique ni type imbriqué :
    // « ItemPeersStorage`1 » → « ItemPeersStorage ».
    private static string NomSimple(string type)
    {
        int point = type.LastIndexOf('.');
        string simple = point < 0 ? type : type[(point + 1)..];
        int coupe = simple.IndexOfAny(new[] { '`', '+' });
        return coupe < 0 ? simple : simple[..coupe];
    }
}
