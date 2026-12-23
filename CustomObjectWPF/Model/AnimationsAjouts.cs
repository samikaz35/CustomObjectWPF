// CustomObjectWPF — Animations, ajouts v0.2.4 (demandes Samuel
// 2026-12-20) : AnimatedText / AnimatedNumber, Magnetic,
// CursorSpotlight. Classe partielle de Animations : memes
// regles que le moteur (Animations.cs) — opt-in seulement
// (defaut = rien), animations reduites respectees, element
// desactive ou AnimationEnabled = false = pose directe / rien,
// aucune exception exotique propagee a l'hote (arbre visuel
// hostile, pinceau hostile, transform hostile : contenus).
//
// AnimatedText / AnimatedNumber : tout texte et tous chiffres,
// SEULEMENT quand la valeur change ; la premiere pose est
// directe, sans animation. La valeur FINALE est posee tout de
// suite sur l'element (UIA lit la finale des la premiere
// image) ; seule une surcouche visuelle (adorner, hors arbre
// UIA, hit-test transparent) montre la transition, et le texte
// reel est masque le temps de la transition puis restaure.
//
// Magnetic (HoverAnimation = "Magnetic", 38e prefaite) :
// l'element entier (bouton : fond, bordure et contenu) suit le
// curseur en elastique ; distance maximale 8 / 14 / 22 selon
// Subtil / Normal / Marquant a intensite 1. La ZONE DE CLIC
// SUIT LE VISUEL DEPLACE, sans jamais s'elargir au-dela
// (v0.2.7, decision Samuel rapport v0.2.6 ; avant zone fixe
// a la place d'origine) : les enfants visuels deplaces
// gardent leur hit-test, le fond transparent de l'ancre
// (grille racine) est retire le temps de l'attraction et
// remplace par une surface de hit-test deplacee de la meme
// taille exacte ; a defaut de parties (template Border,
// TextBlock...), l'element entier se deplace et son
// hit-test natif suit, aucun adorner-zone fixe.
//
// Corrections v0.2.5 (rapport Samuel) : Magnetic s'active en
// APPROCHE (MagneticProximity, defaut 56 px, 0 = survol seul)
// et son amplitude se choisit (MagneticDistance, opt-in) ;
// CursorSpotlight suit le CornerRadius reel de chaque
// controle (Card comprise), reconnait les controles de la
// librairie meme sans BorderBrush pose, couvre les grandes
// fenetres (budget elargi, hote cherche plus profond) et
// n'illumine plus les bordures lointaines non visees.
//
// CursorSpotlight : halo centre curseur EN DESSOUS du contenu
// (premiere couche du conteneur Grid/Canvas, sinon adorner),
// hit-test transparent (traverse les controles), plus les
// BORDURES des controles proches illuminees par-dessus (traits
// seuls, jamais de voile sur le texte). Rayon 220 et opacite
// 0,18 par defaut, reglables. Pose sur un conteneur, une
// fenetre ou n'importe quelle zone (FrameworkElement).

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace CustomObjectWPF.Model;

/// <summary>
/// Ajouts v0.2.4 du moteur d'animations : AnimatedText,
/// AnimatedNumber, Magnetic, CursorSpotlight. Voir les
/// proprietes attachees ci-dessous ; memes regles opt-in et
/// animations reduites que le reste du moteur.
/// </summary>
public static partial class Animations
{
    // -----------------------------------------------------------------
    // Proprietes attachees v0.2.4
    // -----------------------------------------------------------------

    /// <summary>
    /// Texte anime (v0.2.4), pose sur un TextBlock, un bouton,
    /// un libelle, un champ, tout element porteur de texte :
    /// <c>Animations.AnimatedText="{Binding Total}"</c>. La
    /// premiere pose est directe ; ensuite, chaque CHANGEMENT
    /// anime la transition (lettres et chiffres se resolvent de
    /// gauche a droite). La valeur finale est posee tout de
    /// suite sur l'element : UIA et le layout lisent la finale
    /// des la premiere image, seule la surcouche visuelle
    /// transite. null = texte vide, pose directe. Jamais sur un
    /// PasswordBox (ignore : un mot de passe ne transite pas).
    /// Si AnimatedNumber est aussi pose, le dernier change gagne.
    /// </summary>
    public static readonly DependencyProperty AnimatedTextProperty =
        DependencyProperty.RegisterAttached("AnimatedText", typeof(string),
            typeof(Animations), new PropertyMetadata(null, OnAnimatedTextChanged));

    /// <summary>
    /// Nombre anime (v0.2.4) : <c>Animations.AnimatedNumber=
    /// "{Binding Compteur}"</c>. La premiere pose est directe ;
    /// ensuite chaque changement compte de l'ancienne valeur a
    /// la nouvelle (decimales conservees, culture de l'element).
    /// La valeur finale est posee tout de suite pour UIA.
    /// null = texte vide direct ; NaN / infini = pose directe.
    /// Si AnimatedText est aussi pose, le dernier change gagne.
    /// </summary>
    public static readonly DependencyProperty AnimatedNumberProperty =
        DependencyProperty.RegisterAttached("AnimatedNumber", typeof(double?),
            typeof(Animations), new PropertyMetadata(null, OnAnimatedNumberChanged));

    /// <summary>
    /// Duree en millisecondes des transitions AnimatedText /
    /// AnimatedNumber (defaut 450, bornee 0 a 5000 ; 0 = pose
    /// directe). Le niveau d'intensite global module la duree
    /// comme pour les autres animations.
    /// </summary>
    public static readonly DependencyProperty AnimatedTextDurationProperty =
        DependencyProperty.RegisterAttached("AnimatedTextDuration", typeof(double),
            typeof(Animations), new PropertyMetadata(450.0, OnAttachedChanged));

    /// <summary>
    /// Halo curseur (v0.2.4), opt-in : pose a true sur un
    /// conteneur, une fenetre ou une zone, un halo suit la
    /// souris EN DESSOUS du contenu et illumine surtout les
    /// bordures des controles proches. Hit-test transparent :
    /// il traverse les controles, aucun clic intercepte.
    /// Defaut false = rien. Animations reduites ou
    /// AnimationEnabled = false = cache.
    /// </summary>
    public static readonly DependencyProperty CursorSpotlightProperty =
        DependencyProperty.RegisterAttached("CursorSpotlight", typeof(bool),
            typeof(Animations), new PropertyMetadata(false, OnCursorSpotlightChanged));

    /// <summary>Rayon du halo CursorSpotlight en pixels (defaut 220, borne 0 a 2000).</summary>
    public static readonly DependencyProperty SpotlightRadiusProperty =
        DependencyProperty.RegisterAttached("SpotlightRadius", typeof(double),
            typeof(Animations), new PropertyMetadata(220.0, OnSpotlightReglageChanged));

    /// <summary>Opacite du halo CursorSpotlight (defaut 0,18, bornee 0 a 1 ; les bordures sont illuminees plus fort).</summary>
    public static readonly DependencyProperty SpotlightOpacityProperty =
        DependencyProperty.RegisterAttached("SpotlightOpacity", typeof(double),
            typeof(Animations), new PropertyMetadata(0.18, OnSpotlightReglageChanged));

    /// <summary>
    /// Pinceau du halo CursorSpotlight (defaut null = accent du
    /// theme courant, relu a chaque mouvement).
    /// </summary>
    public static readonly DependencyProperty SpotlightBrushProperty =
        DependencyProperty.RegisterAttached("SpotlightBrush", typeof(Brush),
            typeof(Animations), new PropertyMetadata(null, OnSpotlightReglageChanged));

    /// <summary>
    /// Amplitude Magnetic en pixels (v0.2.5, opt-in) :
    /// distance maximale d'attraction, bornee 0 a 64.
    /// Defaut NaN = automatique (8 / 14 / 22 selon le niveau
    /// d'intensite, module par AnimationIntensity). Une
    /// valeur posee est absolue (le niveau ne la module plus).
    /// Simple reglage : ne marque pas le controle.
    /// </summary>
    public static readonly DependencyProperty MagneticDistanceProperty =
        DependencyProperty.RegisterAttached("MagneticDistance", typeof(double),
            typeof(Animations), new PropertyMetadata(double.NaN, OnAttachedChanged));

    /// <summary>
    /// Zone d'approche Magnetic en pixels (v0.2.5) : le
    /// controle commence a suivre le curseur avant le survol,
    /// des qu'il entre dans ce perimetre autour de la boite.
    /// Defaut 56, borne 0 a 400 ; 0 = survol seul (ancien
    /// comportement). Ne vaut que pour HoverAnimation =
    /// "Magnetic" pose explicitement (opt-in) ; la zone de
    /// clic reste fixe comme avant.
    /// </summary>
    public static readonly DependencyProperty MagneticProximityProperty =
        DependencyProperty.RegisterAttached("MagneticProximity", typeof(double),
            typeof(Animations), new PropertyMetadata(56.0, OnMagnetReglageChanged));

    /// <summary>AnimatedText.</summary>
    public static string? GetAnimatedText(FrameworkElement e) => (string?)e.GetValue(AnimatedTextProperty);
    /// <summary>AnimatedText.</summary>
    public static void SetAnimatedText(FrameworkElement e, string? v) => e.SetValue(AnimatedTextProperty, v);
    /// <summary>AnimatedNumber.</summary>
    public static double? GetAnimatedNumber(FrameworkElement e) => (double?)e.GetValue(AnimatedNumberProperty);
    /// <summary>AnimatedNumber.</summary>
    public static void SetAnimatedNumber(FrameworkElement e, double? v) => e.SetValue(AnimatedNumberProperty, v);
    /// <summary>AnimatedTextDuration (ms).</summary>
    public static double GetAnimatedTextDuration(FrameworkElement e) => (double)e.GetValue(AnimatedTextDurationProperty);
    /// <summary>AnimatedTextDuration (ms).</summary>
    public static void SetAnimatedTextDuration(FrameworkElement e, double v) => e.SetValue(AnimatedTextDurationProperty, v);
    /// <summary>CursorSpotlight.</summary>
    public static bool GetCursorSpotlight(FrameworkElement e) => (bool)e.GetValue(CursorSpotlightProperty);
    /// <summary>CursorSpotlight.</summary>
    public static void SetCursorSpotlight(FrameworkElement e, bool v) => e.SetValue(CursorSpotlightProperty, v);
    /// <summary>SpotlightRadius.</summary>
    public static double GetSpotlightRadius(FrameworkElement e) => (double)e.GetValue(SpotlightRadiusProperty);
    /// <summary>SpotlightRadius.</summary>
    public static void SetSpotlightRadius(FrameworkElement e, double v) => e.SetValue(SpotlightRadiusProperty, v);
    /// <summary>SpotlightOpacity.</summary>
    public static double GetSpotlightOpacity(FrameworkElement e) => (double)e.GetValue(SpotlightOpacityProperty);
    /// <summary>SpotlightOpacity.</summary>
    public static void SetSpotlightOpacity(FrameworkElement e, double v) => e.SetValue(SpotlightOpacityProperty, v);
    /// <summary>SpotlightBrush.</summary>
    public static Brush? GetSpotlightBrush(FrameworkElement e) => (Brush?)e.GetValue(SpotlightBrushProperty);
    /// <summary>SpotlightBrush.</summary>
    public static void SetSpotlightBrush(FrameworkElement e, Brush? v) => e.SetValue(SpotlightBrushProperty, v);
    /// <summary>MagneticDistance (px, NaN = automatique).</summary>
    public static double GetMagneticDistance(FrameworkElement e) => (double)e.GetValue(MagneticDistanceProperty);
    /// <summary>MagneticDistance (px, NaN = automatique).</summary>
    public static void SetMagneticDistance(FrameworkElement e, double v) => e.SetValue(MagneticDistanceProperty, v);
    /// <summary>MagneticProximity (px, defaut 56, 0 = survol seul).</summary>
    public static double GetMagneticProximity(FrameworkElement e) => (double)e.GetValue(MagneticProximityProperty);
    /// <summary>MagneticProximity (px, defaut 56, 0 = survol seul).</summary>
    public static void SetMagneticProximity(FrameworkElement e, double v) => e.SetValue(MagneticProximityProperty, v);

    // -----------------------------------------------------------------
    // Etats v0.2.4 (references faibles : aucun element retenu)
    // -----------------------------------------------------------------
    private sealed class TexteEtat
    {
        public bool PremierePoseTexte;
        public bool PremierePoseNombre;
        public string DernierTexte = string.Empty;
        public double DernierNombre;
        public bool AUnNombre;
        public int Generation;
        public DispatcherTimer? Minuteur;
        public Adorner? AdornerTexte;
        public TextBlock? Surcouche;
        public FrameworkElement? Masque;
        public double OpaciteMasque = 1;
        public bool CompteActif;
        public bool BrancheDechargement;
    }

    private sealed class PartieMagnetique
    {
        public FrameworkElement Element = null!;
        public TranslateTransform Translation = null!;
    }

    private sealed class MagnetEtat
    {
        public bool Actif;
        public bool ParZone;
        public bool Ponctuel;
        public readonly List<PartieMagnetique> Parties = new();
        public Panel? Ancre;
        // Fond transparent de l'ancre retire pendant
        // l'attraction (v0.2.7) : il capturait les clics a la
        // place d'origine ; restaure par ClearValue.
        public bool AncreFondRetire;
        // Surface de hit-test deplacee (meme taille exacte
        // que l'ancre, meme translation que les parties) :
        // la zone de clic suit le visuel sans s'elargir.
        public Border? SurfaceHit;
        public bool BordureFondEtaitTransparent;
        public double CibleX, CibleY, PosX, PosY, VelX, VelY;
        public bool Boucle;
        public bool Relachement;
        public bool CompteActif;
        public bool BrancheDechargement;
        public DispatcherTimer? MinuteurPonctuel;
        // Echeance dure du Play ponctuel : restauration
        // garantie meme si CompositionTarget.Rendering ne
        // tire plus (fenetre couverte, CI sans rendu).
        public DispatcherTimer? MinuteurEcheance;
        // Sortie explicite (MouseLeave element) :
        // un MouseMove seul ne relance pas l'attraction, seul
        // MouseEnter / Play explicite leve le verrou
        // (CI405 ANIM-51).
        public bool Sorti;
        // Proximite (v0.2.5) : suivi PreviewMouseMove sur la
        // racine (fenetre ou ancetre), retire au dechargement.
        public FrameworkElement? RacineProximite;
        public MouseEventHandler? GestionnaireProximite;
        public bool BrancheProximite;
        public bool ProximiteActive;
    }

    private sealed class SpotEtat
    {
        public bool Branche;
        public bool Installe;
        public Panel? HoteFond;
        public CoucheSpotlight? Fond;
        public bool FondEnAdorner;
        public Adorner? AdornerFond;
        public Adorner? AdornerBordures;
        public CoucheSpotlight? Bordures;
        public bool BorduresEnPanneau;
        public Point Position;
        public bool Visible;
        // Sortie explicite (MouseLeave) : halo cache. Leve par
        // MouseEnter, par un MouseMove leve sur l'element
        // (survol prouve par l'evenement, CI406 ANIM-54) ou par
        // la reactivation de CursorSpotlight.
        public bool Sorti;
        public bool RenduPlanifie;
        // Anti-cycle layout/rendu (CI414 Gel ANIM-52/53/54/59) :
        // dernier rendu planifie depuis LayoutUpdated (borne
        // 4/s), derniere installation reelle (reinstallation
        // depuis un rendu borne 1/s) et signature du dernier
        // rendu applique (rendu identique = aucune
        // invalidation, le cycle ne peut pas s'auto-entretenir).
        public long DernierRenduLayoutTick = -1000;
        public long DerniereInstallationTick = -10000;
        public Point DernierCentreRendu;
        public Point DernierePositionRendue;
        public double DernierRayonRendu = -1;
        public double DerniereOpaciteRendue = -1;
        public Brush? DernierPinceauRendu;
        public double DerniereLargeurHote = -1;
        public double DerniereHauteurHote = -1;
        public List<(Rect Rect, CornerRadius Coin, double Epaisseur, double Force)>?
            DerniersTraitsRendus;
        public bool CacheSale = true;
        public long CacheTick = -1000;
        // Rendu par image tant que le halo est visible
        // (v0.2.8) : un bouton appuye/reduit par le clic
        // (echelle interne 0,97, Press anime) sans
        // mouvement de souris ne declenchait aucun rendu,
        // la bordure illuminee restait a la taille normale
        // (rapport Samuel). Le rendu identique est deja
        // filtre par signature dans SpotlightRendre :
        // au repos, aucune invalidation.
        public EventHandler? RenduParImage;
        public readonly List<FrameworkElement> CacheBordures = new();
    }

    private static readonly ConditionalWeakTable<FrameworkElement, TexteEtat> EtatsTexte = new();
    private static readonly ConditionalWeakTable<FrameworkElement, MagnetEtat> EtatsMagnet = new();
    private static readonly ConditionalWeakTable<FrameworkElement, SpotEtat> EtatsSpot = new();

    private static TexteEtat TexteDe(FrameworkElement e) => EtatsTexte.GetOrCreateValue(e);
    private static MagnetEtat MagnetDe(FrameworkElement e) => EtatsMagnet.GetOrCreateValue(e);
    private static SpotEtat SpotDe(FrameworkElement e) => EtatsSpot.GetOrCreateValue(e);

    // Arret commun (Stop, desactivation, AnimationEnabled=false) :
    // texte final deja pose, Magnetic restaure tout de suite,
    // spotlight cache (il se reaffichera au prochain mouvement
    // si CursorSpotlight reste pose et autorise).
    private static void ArreterAjouts(FrameworkElement element)
    {
        try
        {
            if (EtatsTexte.TryGetValue(element, out TexteEtat? texte))
                TerminerTexte(element, texte);
            if (EtatsMagnet.TryGetValue(element, out MagnetEtat? magnet)
                && (magnet.Actif || magnet.Boucle))
                MagnetiqueRestaurer(element, magnet);
            if (EtatsSpot.TryGetValue(element, out SpotEtat? spot))
                SpotlightCacher(spot);
        }
        catch { /* arret best-effort, jamais propage */ }
    }

    // -----------------------------------------------------------------
    // AnimatedText / AnimatedNumber
    // -----------------------------------------------------------------
    private static void OnAnimatedTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element) return;
        Attach(element);
        try
        {
            TexteEtat etat = TexteDe(element);
            BrancherDechargementTexte(element, etat);
            string? valeur = e.NewValue as string;
            if (valeur == null)
            {
                // null = vide, direct ; ne consomme pas la
                // premiere pose (les donnees peuvent arriver apres).
                TerminerTexte(element, etat);
                etat.DernierTexte = string.Empty;
                PoserTexteFinal(element, string.Empty);
                return;
            }
            bool premiere = !etat.PremierePoseTexte;
            etat.PremierePoseTexte = true;
            string ancien = etat.DernierTexte;
            etat.DernierTexte = valeur;
            // UIA / layout : la finale, tout de suite, toujours.
            PoserTexteFinal(element, valeur);
            if (premiere || ancien == valeur
                || !PeutAnimerTexte(element, valeur))
            {
                TerminerTexte(element, etat);
                return;
            }
            DemarrerTransitionTexte(element, etat, ancien, valeur);
        }
        catch { /* element detache / sink hostile : finale deja posee si possible */ }
    }

    private static void OnAnimatedNumberChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element) return;
        Attach(element);
        try
        {
            TexteEtat etat = TexteDe(element);
            BrancherDechargementTexte(element, etat);
            double? valeur = e.NewValue as double?;
            if (valeur == null)
            {
                TerminerTexte(element, etat);
                etat.AUnNombre = false;
                etat.DernierTexte = string.Empty;
                PoserTexteFinal(element, string.Empty);
                return;
            }
            double nouveau = valeur.Value;
            bool premiere = !etat.PremierePoseNombre;
            etat.PremierePoseNombre = true;
            double ancien = etat.AUnNombre ? etat.DernierNombre : nouveau;
            etat.DernierNombre = nouveau;
            etat.AUnNombre = true;
            string texteFinal = FormaterNombre(element, nouveau, nouveau);
            etat.DernierTexte = texteFinal;
            PoserTexteFinal(element, texteFinal);
            if (premiere || ancien == nouveau
                || !Compat.EstFini(ancien) || !Compat.EstFini(nouveau)
                || !PeutAnimerTexte(element, texteFinal))
            {
                TerminerTexte(element, etat);
                return;
            }
            DemarrerTransitionNombre(element, etat, ancien, nouveau);
        }
        catch { /* finale deja posee si possible */ }
    }

    private static void BrancherDechargementTexte(FrameworkElement element, TexteEtat etat)
    {
        if (etat.BrancheDechargement) return;
        etat.BrancheDechargement = true;
        element.Unloaded += (_, _) =>
        {
            if (EtatsTexte.TryGetValue(element, out TexteEtat? t))
                TerminerTexte(element, t);
        };
    }

    // Conditions d'animation (sinon pose directe, deja faite) :
    // autorise (active, pas reduit, pas d'exception), visible et
    // charge (animer hors ecran ne sert a rien), duree > 0,
    // longueur bornee (chaine exotique geante = directe), jamais
    // un PasswordBox, jamais un champ en cours d'edition.
    private static bool PeutAnimerTexte(FrameworkElement element, string valeur)
    {
        if (element is PasswordBox) return false;
        if (element is TextBox champ && champ.IsKeyboardFocusWithin) return false;
        if (!Autorise(element)) return false;
        if (!element.IsLoaded || !element.IsVisible) return false;
        if (element.ActualWidth <= 0 || element.ActualHeight <= 0) return false;
        if (DureeTexteMs(element) <= 0) return false;
        if (valeur.Length > 512) return false;
        return true;
    }

    private static double DureeTexteMs(FrameworkElement element)
    {
        double brut = GetAnimatedTextDuration(element);
        if (!Compat.EstFini(brut)) brut = 450;
        double facteur = AnimationManager.IntensityLevel switch
        {
            AnimationIntensityLevel.Subtil => 0.8,
            AnimationIntensityLevel.Marquant => 1.25,
            _ => 1.0
        };
        return Compat.Borner(brut * facteur, 0, 5000);
    }

    // Pose la valeur finale sur le porteur de texte de l'element.
    // Ordre : TextBlock / AccessText / TextBox, en-tete, contenu,
    // propriete Text generique. PasswordBox : jamais (securite).
    // Aucun porteur (panneau, bordure) : rien de visuel, le nom
    // UIA porte la finale pour ne pas la perdre.
    private static void PoserTexteFinal(FrameworkElement element, string valeur)
    {
        try
        {
            // Conteneurs : jamais ecraser leur contenu.
            if (element is Window or Panel or Decorator or ItemsControl)
            {
                AutomationProperties.SetName(element, valeur);
                return;
            }
            switch (element)
            {
                case PasswordBox:
                    return;
                case TextBlock bloc:
                    bloc.Text = valeur;
                    return;
                case AccessText acces:
                    acces.Text = valeur;
                    return;
                case TextBox champ:
                    if (champ.Text != valeur) champ.Text = valeur;
                    return;
                case HeaderedContentControl enTete
                    when enTete.Header is null or string:
                    enTete.Header = valeur;
                    return;
                case HeaderedItemsControl enTeteItems
                    when enTeteItems.Header is null or string:
                    enTeteItems.Header = valeur;
                    return;
                case ContentControl contenu
                    when contenu.Content is null or string:
                    // Seulement un porteur de texte : un contenu
                    // element/objet n'est jamais detruit.
                    contenu.Content = valeur;
                    return;
            }
            // Propriete Text generique (DatePicker, ComboBox...)
            // via son champ statique TextProperty, borne et garde.
            DependencyProperty? proprieteTexte = null;
            try
            {
                proprieteTexte = element.GetType()
                    .GetField("TextProperty",
                        System.Reflection.BindingFlags.Public
                        | System.Reflection.BindingFlags.Static
                        | System.Reflection.BindingFlags.FlattenHierarchy)
                    ?.GetValue(null) as DependencyProperty;
            }
            catch { /* type hostile : pas de sink generique */ }
            if (proprieteTexte != null
                && proprieteTexte.PropertyType == typeof(string))
            {
                element.SetValue(proprieteTexte, valeur);
                return;
            }
            AutomationProperties.SetName(element, valeur);
        }
        catch { /* sink hostile : ne jamais propager */ }
    }

    // Element visuel a masquer pendant la transition + reference
    // de police/position pour la surcouche. TextBlock : lui-meme.
    // Contenu/en-tete : le TextBlock qui affiche le texte.
    // TextBox : l'hote de contenu. Introuvable : pas de
    // transition (la finale est deja posee, on ne risque pas un
    // double texte).
    private static FrameworkElement? CibleMasquage(FrameworkElement element, string valeur)
    {
        if (element is TextBlock or AccessText) return element;
        if (element is TextBox)
            return Partie(element, "PART_ContentHost");
        try
        {
            var pile = new Stack<DependencyObject>();
            pile.Push(element);
            int budget = 300;
            while (pile.Count > 0 && budget-- > 0)
            {
                DependencyObject courant = pile.Pop();
                if (courant is TextBlock bloc
                    && !ReferenceEquals(bloc, element)
                    && bloc.IsVisible)
                {
                    if (bloc.Text == valeur) return bloc;
                }
                int enfants = VisualTreeHelper.GetChildrenCount(courant);
                for (int i = enfants - 1; i >= 0; i--)
                    pile.Push(VisualTreeHelper.GetChild(courant, i));
            }
        }
        catch { /* arbre hostile : pas de transition */ }
        // Aucun TextBlock affichant exactement la finale
        // (template personnalise, format) : pas de transition,
        // jamais masquer le mauvais texte.
        return null;
    }

    private static bool PreparerSurcouche(FrameworkElement element, TexteEtat etat, string valeur)
    {
        TerminerTexte(element, etat);
        FrameworkElement? masque = CibleMasquage(element, valeur);
        if (masque == null) return false;
        var surcouche = new TexteSurcouche
        {
            IsHitTestVisible = false,
            Focusable = false,
            TextWrapping = TextWrapping.NoWrap,
            TextTrimming = TextTrimming.None
        };
        // Hors arbre UIA (TexteSurcouche sans pair) : le lecteur
        // d'ecran ne voit que la finale, deja posee.
        // Police / couleur : depuis le texte masque si possible,
        // sinon depuis l'element (proprietes heritables).
        DependencyObject sourcePolice = masque is TextBlock ? masque : element;
        surcouche.FontFamily = TextElement.GetFontFamily(sourcePolice);
        surcouche.FontSize = TextElement.GetFontSize(sourcePolice);
        surcouche.FontWeight = TextElement.GetFontWeight(sourcePolice);
        surcouche.FontStyle = TextElement.GetFontStyle(sourcePolice);
        surcouche.FontStretch = TextElement.GetFontStretch(sourcePolice);
        surcouche.Foreground = TextElement.GetForeground(sourcePolice);
        if (masque is TextBlock blocRef)
        {
            surcouche.TextAlignment = blocRef.TextAlignment;
            surcouche.LineHeight = blocRef.LineHeight;
        }
        else if (element is TextBox champ)
            surcouche.TextAlignment = champ.TextAlignment;
        // Position : aligner sur le texte masque dans l'element.
        Point coin;
        try { coin = masque.TranslatePoint(new Point(0, 0), element); }
        catch { coin = new Point(0, 0); }
        // Decalages internes du texte reel (v0.2.7, rapport
        // Samuel : AnimatedText/AnimatedNumber sur TextBox
        // sautait au coin superieur gauche) : le texte d'un
        // champ est centre verticalement dans l'hote de
        // contenu (VerticalContentAlignment) et decale du
        // defilement, un TextBlock porte son Padding. Avant,
        // la surcouche partait du coin de l'hote, texte colle
        // en haut a gauche, puis le vrai texte revenait au
        // centre a la fin : le saut.
        double decalageX = 0, decalageY = 0;
        if (masque is TextBlock blocMasque)
        {
            decalageX = blocMasque.Padding.Left;
            decalageY = blocMasque.Padding.Top;
        }
        else if (element is TextBox champTexte)
        {
            if (masque is ScrollViewer hoteDefilement)
            {
                // Marge interne du TextBoxView (2,0) : le
                // premier glyphe reel est 2 px a droite du
                // coin de l'hote. Sans elle la surcouche
                // partait sur le bord gauche du champ puis
                // le vrai texte revenait a sa place a la fin
                // (rapport Samuel v0.2.7, X seulement, Y
                // deja centre en v0.2.7).
                decalageX += 2 - hoteDefilement.HorizontalOffset;
                decalageY -= hoteDefilement.VerticalOffset;
            }
            // Hauteur reelle d'une ligne a la police posee,
            // mesuree sur la finale (meme police que l'hote).
            surcouche.Text = valeur;
            surcouche.Measure(new Size(double.PositiveInfinity,
                double.PositiveInfinity));
            double hauteurLigne = surcouche.DesiredSize.Height;
            if (Compat.EstFini(hauteurLigne) && hauteurLigne > 0
                && masque.ActualHeight > hauteurLigne)
            {
                double libre = masque.ActualHeight - hauteurLigne;
                decalageY += champTexte.VerticalContentAlignment switch
                {
                    VerticalAlignment.Center => libre / 2,
                    VerticalAlignment.Bottom => libre,
                    _ => 0
                };
            }
        }
        coin = new Point(coin.X + decalageX, coin.Y + decalageY);
        // Position reelle du premier glyphe (v0.2.8) :
        // GetRectFromCharacterIndex donne le rect du
        // caractere en coordonnees du champ, marge interne
        // du TextBoxView, bordure, Padding et defilement
        // deja compris — la surcouche part exactement ou
        // le vrai texte est, en X comme en Y. Alignement
        // gauche seulement : centre/droite gardent le
        // calcul par boite ci-dessous (la largeur des
        // glyphes transitoires ne doit pas deplacer le
        // centre). Rect absent/hostile/hors boite : repli
        // sur le calcul coin + marge interne ci-dessus.
        double? gaucheReelle = null;
        if (element is TextBox champReel
            && surcouche.TextAlignment == TextAlignment.Left
            && valeur.Length > 0)
        {
            try
            {
                Rect rectGlyphe = champReel
                    .GetRectFromCharacterIndex(0);
                if (Compat.EstFini(rectGlyphe.X)
                    && Compat.EstFini(rectGlyphe.Y)
                    && rectGlyphe.X >= -1
                    && rectGlyphe.X <= element.ActualWidth
                    && rectGlyphe.Y >= -1
                    && rectGlyphe.Y <= element.ActualHeight)
                {
                    gaucheReelle = Math.Max(0, rectGlyphe.X);
                    coin = new Point(coin.X,
                        Math.Max(0, rectGlyphe.Y));
                }
            }
            catch { /* layout pas pret : repli calcule */ }
        }
        double largeur = Math.Max(1, element.ActualWidth);
        double centreTexte = coin.X + Math.Max(0, masque.ActualWidth) / 2;
        double gauche = 0, droite = 0;
        if (surcouche.TextAlignment == TextAlignment.Center)
        {
            double ecart = 2 * centreTexte - largeur;
            gauche = Math.Max(0, ecart);
            droite = Math.Max(0, -ecart);
        }
        else if (surcouche.TextAlignment == TextAlignment.Right)
            droite = Math.Max(0, largeur - (coin.X + masque.ActualWidth));
        else
            gauche = gaucheReelle ?? Math.Max(0, coin.X);
        surcouche.Padding = new Thickness(gauche, Math.Max(0, coin.Y), droite, 0);
        surcouche.Width = largeur;
        surcouche.Height = Math.Max(1, element.ActualHeight);
        var toile = new Canvas { IsHitTestVisible = false };
        toile.Children.Add(surcouche);
        AdornerAnimation? adorner = PoserAdorner(element, toile);
        if (adorner == null) return false;
        etat.AdornerTexte = adorner;
        etat.Surcouche = surcouche;
        etat.Masque = masque;
        etat.OpaciteMasque = masque.Opacity;
        masque.Opacity = 0;
        if (!etat.CompteActif)
        {
            EtatDe(element).Actives++;
            etat.CompteActif = true;
        }
        return true;
    }

    private static void TerminerTexte(FrameworkElement element, TexteEtat etat)
    {
        etat.Generation++;
        try
        {
            etat.Minuteur?.Stop();
            etat.Minuteur = null;
            if (etat.Masque != null)
            {
                try { etat.Masque.Opacity = etat.OpaciteMasque; } catch { /* detache */ }
                etat.Masque = null;
            }
            if (etat.AdornerTexte != null)
            {
                RetirerAdorner(element, etat.AdornerTexte);
                etat.AdornerTexte = null;
            }
            etat.Surcouche = null;
            if (etat.CompteActif)
            {
                etat.CompteActif = false;
                Etat e = EtatDe(element);
                e.Actives = Math.Max(0, e.Actives - 1);
            }
        }
        catch { /* fin best-effort */ }
    }

    private static void DemarrerTransitionTexte(
        FrameworkElement element, TexteEtat etat, string ancien, string valeur)
    {
        if (!PreparerSurcouche(element, etat, valeur)) return;
        List<string> unites = DecouperUnites(valeur);
        double duree = DureeTexteMs(element);
        int generation = ++etat.Generation;
        long debut = Compat.TickCount64;
        var minuteur = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(16)
        };
        etat.Minuteur = minuteur;
        int image = 0;
        minuteur.Tick += (_, _) =>
        {
            if (generation != etat.Generation || etat.Surcouche == null)
            {
                minuteur.Stop();
                return;
            }
            if (!Autorise(element) || !element.IsVisible)
            {
                TerminerTexte(element, etat);
                return;
            }
            double brut = Compat.Borner(
                (Compat.TickCount64 - debut) / duree, 0, 1);
            double progres = 1 - (1 - brut) * (1 - brut);
            etat.Surcouche.Width = Math.Max(1, element.ActualWidth);
            etat.Surcouche.Height = Math.Max(1, element.ActualHeight);
            image++;
            etat.Surcouche.Text = brut >= 1
                ? valeur
                : MelangerUnites(unites, progres, generation, image);
            if (brut >= 1) TerminerTexte(element, etat);
        };
        minuteur.Start();
        _ = ancien; // la longueur finale cadre des le depart
    }

    private static void DemarrerTransitionNombre(
        FrameworkElement element, TexteEtat etat, double ancien, double nouveau)
    {
        string texteFinal = FormaterNombre(element, nouveau, nouveau);
        if (!PreparerSurcouche(element, etat, texteFinal)) return;
        double duree = DureeTexteMs(element);
        int generation = ++etat.Generation;
        long debut = Compat.TickCount64;
        var minuteur = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(16)
        };
        etat.Minuteur = minuteur;
        minuteur.Tick += (_, _) =>
        {
            if (generation != etat.Generation || etat.Surcouche == null)
            {
                minuteur.Stop();
                return;
            }
            if (!Autorise(element) || !element.IsVisible)
            {
                TerminerTexte(element, etat);
                return;
            }
            double brut = Compat.Borner(
                (Compat.TickCount64 - debut) / duree, 0, 1);
            double progres = 1 - (1 - brut) * (1 - brut);
            // Interpolation sans debordement (valeurs extremes).
            double courant = brut >= 1
                ? nouveau
                : ancien * (1 - progres) + nouveau * progres;
            etat.Surcouche.Width = Math.Max(1, element.ActualWidth);
            etat.Surcouche.Height = Math.Max(1, element.ActualHeight);
            // Derniere image = format canonique de la finale.
            etat.Surcouche.Text = brut >= 1
                ? FormaterNombre(element, nouveau, nouveau)
                : FormaterNombre(element, courant, nouveau, ancien);
            if (brut >= 1) TerminerTexte(element, etat);
        };
        minuteur.Start();
    }

    // Decoupage en unites affichables : paire de substitution et
    // marques combinantes restent groupees (emoji, accents
    // decomposes jamais casses pendant la transition).
    private static List<string> DecouperUnites(string texte)
    {
        var unites = new List<string>();
        for (int i = 0; i < texte.Length;)
        {
            int debut = i;
            i += char.IsHighSurrogate(texte[i])
                && i + 1 < texte.Length && char.IsLowSurrogate(texte[i + 1]) ? 2 : 1;
            while (i < texte.Length)
            {
                UnicodeCategory categorie = CharUnicodeInfo.GetUnicodeCategory(texte, i);
                if (categorie is not (UnicodeCategory.NonSpacingMark
                    or UnicodeCategory.SpacingCombiningMark
                    or UnicodeCategory.EnclosingMark))
                    break;
                i += char.IsHighSurrogate(texte[i])
                    && i + 1 < texte.Length && char.IsLowSurrogate(texte[i + 1]) ? 2 : 1;
            }
            unites.Add(texte.Substring(debut, i - debut));
        }
        return unites;
    }

    // Transition : les unites se resolvent de gauche a droite ;
    // les non resolues montrent un caractere de meme famille
    // (chiffre -> chiffre, lettre -> lettre meme casse, accent
    // latin -> accent). Espaces, ponctuation, emoji, CJK et
    // symboles montrent deja la finale (jamais mangés).
    private static string MelangerUnites(
        List<string> unites, double progres, int generation, int image)
    {
        int resolues = (int)Math.Floor(progres * unites.Count);
        var morceaux = new string[unites.Count];
        for (int i = 0; i < unites.Count; i++)
        {
            string unite = unites[i];
            if (i < resolues || unite.Length != 1)
            {
                morceaux[i] = unite;
                continue;
            }
            char c = unite[0];
            int graine = unchecked(generation * 7919 + image * 104729 + i * 1299709);
            int alea = (graine ^ (graine >> 13)) & int.MaxValue;
            if (char.IsDigit(c))
                morceaux[i] = ((char)('0' + alea % 10)).ToString();
            else if (c is >= 'A' and <= 'Z')
                morceaux[i] = ((char)('A' + alea % 26)).ToString();
            else if (c is >= 'a' and <= 'z')
                morceaux[i] = ((char)('a' + alea % 26)).ToString();
            else if (char.IsLetter(c) && c <= 'ÿ')
            {
                const string accents = "àâäéèêëîïôöùûüçÿæœ";
                char remplace = accents[alea % accents.Length];
                morceaux[i] = (char.IsUpper(c)
                    ? char.ToUpperInvariant(remplace) : remplace).ToString();
            }
            else
                morceaux[i] = unite;
        }
        return string.Concat(morceaux);
    }

    private static CultureInfo CultureElement(FrameworkElement element)
    {
        try
        {
            return element.Language?.GetEquivalentCulture()
                ?? CultureInfo.CurrentCulture;
        }
        catch { return CultureInfo.CurrentCulture; }
    }

    // Format nombre : decimales de la valeur la plus precise
    // (plafond 4), entiers sans decimales, culture de l'element.
    private static string FormaterNombre(
        FrameworkElement element, double valeur, double reference, double? autre = null)
    {
        if (!Compat.EstFini(valeur))
            return valeur.ToString(CultureElement(element));
        int decimales = Math.Max(Decimales(reference),
            autre.HasValue ? Decimales(autre.Value) : 0);
        double affiche = valeur == 0 ? 0 : valeur; // pas de -0
        return affiche.ToString("F" + decimales, CultureElement(element));
    }

    private static int Decimales(double valeur)
    {
        if (!Compat.EstFini(valeur)) return 0;
        double absolu = Math.Abs(valeur);
        if (absolu >= 1e15 || absolu == Math.Floor(absolu)) return 0;
        for (int d = 1; d <= 4; d++)
        {
            double multiplie = absolu * Math.Pow(10, d);
            if (Math.Abs(multiplie - Math.Round(multiplie)) < 1e-9)
                return d;
        }
        return 4;
    }

    // -----------------------------------------------------------------
    // Magnetic (HoverAnimation = "Magnetic", 38e prefaite)
    // -----------------------------------------------------------------
    private static double DistanceMagnetique(FrameworkElement element)
    {
        // Amplitude choisie par l'utilisateur (v0.2.5) :
        // absolue, bornee, le niveau ne la module plus.
        double posee = GetMagneticDistance(element);
        if (Compat.EstFini(posee))
            return Compat.Borner(posee, 0, 64);
        double baseDistance = AnimationManager.IntensityLevel switch
        {
            AnimationIntensityLevel.Subtil => 8,
            AnimationIntensityLevel.Marquant => 22,
            _ => 14
        };
        double brut = GetAnimationIntensity(element);
        if (!Compat.EstFini(brut)) brut = 1;
        // Intensite 1 = distances annoncees 8 / 14 / 22 ;
        // plafond 44 pour garder le deplacement credible.
        return Compat.Borner(baseDistance * Compat.Borner(brut, 0, 4), 0, 44);
    }

    private static void MagnetiqueDemarrer(
        FrameworkElement element, Point? origine, bool tenir)
    {
        MagnetEtat etat = MagnetDe(element);
        // Demande explicite (Survol, Play) : leve le verrou de
        // sortie. Les branches re-entree par MouseMove seul
        // verifient le verrou AVANT d'appeler Play/Demarrer.
        etat.Sorti = false;
        if (!etat.Actif && tenir && element.IsMouseOver)
        {
            // Entree par le visuel deplace hors boite d'origine
            // (retour elastique en cours) : ne pas repartir.
            Point survol = Mouse.GetPosition(element);
            if (survol.X < 0 || survol.Y < 0
                || survol.X > element.ActualWidth
                || survol.Y > element.ActualHeight)
                return;
        }
        if (!etat.Actif)
        {
            if (!MagnetiquePreparer(element, etat)) return;
            etat.Actif = true;
            etat.Relachement = false;
            etat.Ponctuel = !tenir;
            if (!etat.CompteActif)
            {
                EtatDe(element).Actives++;
                etat.CompteActif = true;
            }
            BrancherDechargementMagnet(element, etat);
        }
        else
        {
            etat.Relachement = false;
            if (tenir) etat.Ponctuel = false;
        }
        // Cible initiale : position reelle du curseur si dessus,
        // sinon l'origine demandee, sinon un ecart diagonal
        // visible pour un Play ponctuel (catalogue).
        Point position;
        if (element.IsMouseOver)
            position = PositionOriginale(element, etat, Mouse.GetPosition(element));
        else if (origine.HasValue)
            position = origine.Value;
        else
            position = new Point(element.ActualWidth, element.ActualHeight);
        MagnetiqueCible(element, etat, position);
        MagnetiqueBoucle(element, etat);
        if (tenir)
        {
            // Le survol prend le relais : plus d'echeance
            // ponctuelle, l'attraction tient jusqu'au Leave.
            etat.MinuteurPonctuel?.Stop();
            etat.MinuteurEcheance?.Stop();
            etat.MinuteurEcheance = null;
        }
        else
        {
            // Play ponctuel (catalogue) : la tenue suit la
            // duree posee comme les autres prefaites, bornee
            // a 220 ms. Avant : tenue fixe 220 ms + ressort
            // de survol (convergence 0,05 px) = ~820 ms a
            // 60 images/s, donc toujours en cours apres les
            // 500 ms sondes par ANIM-02 a duree 50 ms (CI407).
            // Priorite Normal, pas Render : un rendu affame
            // ne doit pas retarder la fin du ponctuel.
            etat.MinuteurPonctuel?.Stop();
            etat.MinuteurEcheance?.Stop();
            etat.MinuteurEcheance = null;
            var minuteur = new DispatcherTimer(DispatcherPriority.Normal)
            {
                Interval = TimeSpan.FromMilliseconds(
                    Compat.Borner(DureeMs(element), 1, 220))
            };
            etat.MinuteurPonctuel = minuteur;
            minuteur.Tick += (_, _) =>
            {
                minuteur.Stop();
                if (etat.Actif && etat.Ponctuel)
                    MagnetiqueRelacher(element, elastique: true);
            };
            minuteur.Start();
        }
    }

    // Prepare les parties deplacees (v0.2.7 : la zone de
    // clic suit le visuel, jamais elargie).
    // Panneau / template racine Panneau (ButtonCustom, Card,
    // CheckBox...) : les enfants bougent AVEC leur hit-test ;
    // le fond transparent de l'ancre (hit-test a la place
    // d'origine) est retire et remplace par une surface de
    // hit-test deplacee de taille exacte. Fond d'ancre reel
    // (visible) : l'element entier bouge, fond compris.
    // Sinon (template Border sans fond, TextBlock...) :
    // l'enfant ou l'element entier bouge, hit-test natif.
    private static bool MagnetiquePreparer(FrameworkElement element, MagnetEtat etat)
    {
        try
        {
            Panel? ancre = null;
            var parties = new List<FrameworkElement>();
            if (element is Panel panneau)
            {
                ancre = panneau;
                foreach (UIElement enfant in panneau.Children)
                    if (enfant is FrameworkElement fe && fe is not CoucheSpotlight) parties.Add(fe);
            }
            else if (element is Border bordure
                     && bordure.BorderThickness is { Left: <= 0, Top: <= 0, Right: <= 0, Bottom: <= 0 }
                     && bordure.Child is FrameworkElement enfantBordure
                     && (bordure.Background == null
                         || FondTransparent(bordure.Background)))
            {
                // Bordure sans trait ni fond visible : l'enfant
                // bouge avec son hit-test. Fond transparent
                // pose : retire le temps de l'attraction (il
                // capturait a la place d'origine), restaure
                // par marqueur (voir Restaurer). Fond lie :
                // ne pas casser la liaison, element entier.
                if (BindingOperations.GetBinding(bordure, Border.BackgroundProperty) == null)
                {
                    parties.Add(enfantBordure);
                    if (bordure.Background != null)
                    {
                        etat.BordureFondEtaitTransparent = true;
                        bordure.Background = null;
                        MagnetFondBordure(element, bordure);
                    }
                }
            }
            else if (PremierEnfantVisuel(element) is Panel racine)
            {
                ancre = racine;
                foreach (UIElement enfant in racine.Children)
                    if (enfant is FrameworkElement fe && fe is not CoucheSpotlight) parties.Add(fe);
            }
            // Fond d'ancre reel (visible, lie ou non) : il
            // resterait fixe pendant que les enfants bougent
            // (zone de clic = union, elargie). L'element
            // entier bouge alors, fond compris (repli
            // ci-dessous). Fond nul ou transparent : aucun
            // hit-test fixe, les parties portent le clic.
            if (ancre != null && ancre.Background != null
                && !FondTransparent(ancre.Background))
                parties.Clear();
            if (parties.Count == 0 || parties.Count > 128)
            {
                ancre = null;
                parties.Clear();
                parties.Add(element);
                etat.ParZone = true;
            }
            else
                etat.ParZone = false;
            etat.Ancre = ancre;
            if (ancre != null && ancre.Background != null
                && FondTransparent(ancre.Background)
                && BindingOperations.GetBinding(ancre, Panel.BackgroundProperty) == null)
            {
                // Fond transparent de template (ex. racine
                // ButtonCustom) : retire, sinon il capture les
                // clics a la place d'origine. ClearValue a la
                // restauration rend la valeur de template.
                ancre.Background = null;
                etat.AncreFondRetire = true;
            }
            // Surface de hit-test deplacee : seulement dans
            // une Grid (superposition sans layout), en
            // dessous des parties, taille exacte de l'ancre.
            // Sans elle, un bouton a fond nul ne serait
            // cliquable que sur son texte ; avec, la zone est
            // exactement le visuel deplace, pas un pixel de
            // plus (decision Samuel).
            if (ancre is Grid grilleAncre && parties.Count > 0
                && !etat.ParZone)
            {
                var surface = new Border
                {
                    Background = Brushes.Transparent,
                    IsHitTestVisible = true,
                    Focusable = false
                };
                if (grilleAncre.RowDefinitions.Count > 1)
                    Grid.SetRowSpan(surface, grilleAncre.RowDefinitions.Count);
                if (grilleAncre.ColumnDefinitions.Count > 1)
                    Grid.SetColumnSpan(surface, grilleAncre.ColumnDefinitions.Count);
                grilleAncre.Children.Insert(0, surface);
                etat.SurfaceHit = surface;
                parties.Add(surface);
            }
            etat.Parties.Clear();
            foreach (FrameworkElement partie in parties)
            {
                TranslateTransform translation;
                if (ReferenceEquals(partie, element))
                {
                    AssurerTransform(element, EtatDe(element));
                    translation = EtatDe(element).Translation!;
                }
                else
                {
                    (_, translation) = TransformPartie(
                        partie, partie.RenderTransformOrigin);
                }
                translation.BeginAnimation(TranslateTransform.XProperty, null);
                translation.BeginAnimation(TranslateTransform.YProperty, null);
                // Les parties deplacees GARDENT leur hit-test
                // (v0.2.7) : la zone de clic est le visuel
                // deplace, exactement, sans elargissement.
                etat.Parties.Add(new PartieMagnetique
                {
                    Element = partie,
                    Translation = translation
                });
            }
            etat.PosX = etat.Parties.Count > 0
                ? ValeurSure(etat.Parties[0].Translation.X) : 0;
            etat.PosY = etat.Parties.Count > 0
                ? ValeurSure(etat.Parties[0].Translation.Y) : 0;
            etat.VelX = 0;
            etat.VelY = 0;
            return etat.Parties.Count > 0;
        }
        catch
        {
            MagnetiqueRestaurer(element, etat);
            return false;
        }
    }

    // Pinceau sans aucun rendu visible (alpha 0) : son seul
    // role possible est le hit-test. Garde hostile.
    private static bool FondTransparent(Brush? pinceau)
    {
        try
        {
            return pinceau is SolidColorBrush uni
                && (uni.Color.A == 0 || uni.Opacity <= 0);
        }
        catch { return false; }
    }

    // Bordure sans trait : fond transparent retire pendant
    // l'attraction, restaure a la fin via cette table faible.
    private static readonly ConditionalWeakTable<FrameworkElement, Border> FondsBordure = new();
    private static void MagnetFondBordure(FrameworkElement element, Border bordure)
        => FondsBordure.AddOrUpdate(element, bordure);

    private static double ValeurSure(double valeur)
        => Compat.EstFini(valeur) ? valeur : 0;

    private static DependencyObject? PremierEnfantVisuel(FrameworkElement element)
    {
        try
        {
            return VisualTreeHelper.GetChildrenCount(element) > 0
                ? VisualTreeHelper.GetChild(element, 0) : null;
        }
        catch { return null; }
    }

    // Position du curseur dans les coordonnees d'ORIGINE :
    // en mode zone, l'element deplace fausse GetPosition, on
    // rajoute le deplacement courant.
    private static Point PositionOriginale(
        FrameworkElement element, MagnetEtat etat, Point position)
        => etat.ParZone
            ? new Point(position.X + etat.PosX, position.Y + etat.PosY)
            : position;

    private static void MagnetiqueMouvement(FrameworkElement element, Point positionBrute)
    {
        MagnetEtat etat = MagnetDe(element);
        if (!etat.Actif)
        {
            // Re-entree dans la boite d'origine pendant le meme survol
            // (sortie par le visuel deplace, exception levee...).
            if (!etat.Sorti
                && positionBrute.X >= 0 && positionBrute.Y >= 0
                && positionBrute.X <= element.ActualWidth
                && positionBrute.Y <= element.ActualHeight
                && string.Equals(Resoudre(element, HoverAnimationProperty, "Hover"),
                    "Magnetic", StringComparison.OrdinalIgnoreCase))
            {
                EtatDe(element).SurvolActif = "Magnetic";
                MagnetiqueDemarrer(element, null, tenir: true);
            }
            return;
        }
        Point position = PositionOriginale(element, etat, positionBrute);
        // Sortie de la boite mais encore en zone d'approche
        // (v0.2.5) : on garde l'attraction, cible recalee.
        if (etat.ProximiteActive && MagnetiqueDansProximite(element, position))
        {
            etat.Relachement = false;
            MagnetiqueCible(element, etat, position);
            MagnetiqueBoucle(element, etat);
            return;
        }
        // Sortie du visuel DEPLACE (v0.2.7 : la zone de clic
        // suit le visuel) : curseur hors du rectangle deplace
        // et hors approche = relachement elastique. Curseur
        // encore sur le visuel deplace, meme hors boite
        // d'origine : l'attraction continue.
        bool surVisuel = position.X >= etat.PosX
            && position.Y >= etat.PosY
            && position.X <= etat.PosX + element.ActualWidth
            && position.Y <= etat.PosY + element.ActualHeight;
        if (!surVisuel
            && (position.X < 0 || position.Y < 0
                || position.X > element.ActualWidth
                || position.Y > element.ActualHeight))
        {
            EtatDe(element).SurvolActif = null;
            MagnetiqueRelacher(element, elastique: true);
            return;
        }
        etat.Relachement = false;
        MagnetiqueCible(element, etat, position);
        MagnetiqueBoucle(element, etat);
    }

    private static void MagnetiqueCible(
        FrameworkElement element, MagnetEtat etat, Point position)
    {
        double w = Math.Max(1, element.ActualWidth);
        double h = Math.Max(1, element.ActualHeight);
        // Hors boite (approche, v0.2.5) nx/ny depassent 1 : la
        // normalisation ci-dessous borne le deplacement a la
        // distance maximale, direction vers le curseur.
        double nx = Compat.Borner((position.X - w / 2) / (w / 2), -2, 2);
        double ny = Compat.Borner((position.Y - h / 2) / (h / 2), -2, 2);
        double norme = Math.Sqrt(nx * nx + ny * ny);
        double distance = DistanceMagnetique(element);
        if (norme < 0.001 || distance <= 0)
        {
            etat.CibleX = 0;
            etat.CibleY = 0;
            return;
        }
        double facteur = Math.Min(1, norme) / norme * distance;
        etat.CibleX = nx * facteur;
        etat.CibleY = ny * facteur;
    }

    // Ressort sous-amorti par image : suit le curseur avec un
    // leger depassement elastique, retour elastique a zero.
    private static void MagnetiqueBoucle(FrameworkElement element, MagnetEtat etat)
    {
        if (etat.Boucle) return;
        etat.Boucle = true;
        long dernier = Compat.TickCount64;
        EventHandler? parImage = null;
        parImage = (_, _) =>
        {
            try
            {
                if (!etat.Actif)
                {
                    CompositionTarget.Rendering -= parImage;
                    etat.Boucle = false;
                    return;
                }
                if (!Autorise(element) && !etat.Relachement)
                {
                    CompositionTarget.Rendering -= parImage;
                    etat.Boucle = false;
                    MagnetiqueRestaurer(element, etat);
                    EtatDe(element).SurvolActif = null;
                    return;
                }
                long maintenant = Compat.TickCount64;
                double dt = Compat.Borner((maintenant - dernier) / 1000.0, 0.001, 0.05);
                dernier = maintenant;
                // Ponctuel : ressort plus raide, convergence en
                // ~200 ms apres relachement, stable au dt
                // plafonne 0,05 (amortissement*dt < 1). Survol
                // inchange : 220 / 16, retour elastique doux.
                // Ressort plus vif (v0.2.5, fluidite) : suit
                // l'approche sans retard perceptible, toujours
                // sous-amorti (retour elastique conserve).
                double raideur = etat.Ponctuel ? 360 : 300;
                double amortissement = etat.Ponctuel ? 19 : 20;
                etat.VelX += ((etat.CibleX - etat.PosX) * raideur
                    - etat.VelX * amortissement) * dt;
                etat.VelY += ((etat.CibleY - etat.PosY) * raideur
                    - etat.VelY * amortissement) * dt;
                etat.PosX += etat.VelX * dt;
                etat.PosY += etat.VelY * dt;
                foreach (PartieMagnetique partie in etat.Parties)
                {
                    partie.Translation.X = etat.PosX;
                    partie.Translation.Y = etat.PosY;
                }
                // Ponctuel relache : 0,35 px restant est
                // invisible, on restaure au lieu d'attendre
                // l'extinction complete du ressort (0,05 px
                // coutait ~300 ms de plus, CI407 ANIM-02).
                bool ponctuelRelache = etat.Ponctuel && etat.Relachement;
                double seuilPos = ponctuelRelache ? 0.35 : 0.05;
                double seuilVel = ponctuelRelache ? 12 : 3;
                bool converge = Math.Abs(etat.CibleX - etat.PosX) < seuilPos
                    && Math.Abs(etat.CibleY - etat.PosY) < seuilPos
                    && Math.Abs(etat.VelX) < seuilVel && Math.Abs(etat.VelY) < seuilVel;
                if (converge)
                {
                    etat.PosX = etat.CibleX;
                    etat.PosY = etat.CibleY;
                    etat.VelX = 0;
                    etat.VelY = 0;
                    foreach (PartieMagnetique partie in etat.Parties)
                    {
                        partie.Translation.X = etat.PosX;
                        partie.Translation.Y = etat.PosY;
                    }
                    CompositionTarget.Rendering -= parImage;
                    etat.Boucle = false;
                    if (etat.Relachement)
                        MagnetiqueRestaurer(element, etat);
                }
            }
            catch
            {
                CompositionTarget.Rendering -= parImage;
                etat.Boucle = false;
                MagnetiqueRestaurer(element, etat);
            }
        };
        CompositionTarget.Rendering += parImage;
    }

    private static void MagnetiqueRelacher(FrameworkElement element, bool elastique)
    {
        if (!EtatsMagnet.TryGetValue(element, out MagnetEtat? etat)
            || !etat.Actif)
            return;
        etat.MinuteurPonctuel?.Stop();
        etat.MinuteurPonctuel = null;
        if (!elastique || !element.IsLoaded || !element.IsVisible
            || AnimationManager.IsReducedMotion)
        {
            MagnetiqueRestaurer(element, etat);
            return;
        }
        etat.Relachement = true;
        etat.CibleX = 0;
        etat.CibleY = 0;
        // Echeance dure (ponctuel ET tenu, CI414 ANIM-51/62) :
        // si le ressort ne converge pas (Rendering absent ou
        // affame en CI, images rares), on restaure quand
        // meme — le retour identite est garanti, IsAnimating
        // retombe. Priorite Normal : elle preempte une file
        // Render saturee. Une re-attraction entre-temps pose
        // Relachement = false (mouvement/approche) ou arrete
        // le minuteur (Demarrer) : l'echeance ne coupe jamais
        // une attraction vivante.
        etat.MinuteurEcheance?.Stop();
        var echeance = new DispatcherTimer(DispatcherPriority.Normal)
        {
            Interval = TimeSpan.FromMilliseconds(etat.Ponctuel
                ? Compat.Borner(3 * DureeMs(element), 180, 600)
                : 900)
        };
        etat.MinuteurEcheance = echeance;
        echeance.Tick += (_, _) =>
        {
            echeance.Stop();
            if (etat.Actif && etat.Relachement)
                MagnetiqueRestaurer(element, etat);
        };
        echeance.Start();
        MagnetiqueBoucle(element, etat);
    }

    private static void MagnetiqueRestaurer(FrameworkElement element, MagnetEtat etat)
    {
        try
        {
            etat.MinuteurPonctuel?.Stop();
            etat.MinuteurPonctuel = null;
            etat.MinuteurEcheance?.Stop();
            etat.MinuteurEcheance = null;
            foreach (PartieMagnetique partie in etat.Parties)
            {
                try
                {
                    partie.Translation.BeginAnimation(TranslateTransform.XProperty, null);
                    partie.Translation.BeginAnimation(TranslateTransform.YProperty, null);
                    partie.Translation.X = 0;
                    partie.Translation.Y = 0;
                }
                catch { /* partie detachee */ }
            }
            etat.Parties.Clear();
            // Surface de hit-test deplacee retiree, fond
            // transparent d'ancre rendu (ClearValue = valeur
            // de template/style d'origine).
            if (etat.SurfaceHit != null)
            {
                try
                {
                    if (VisualTreeHelper.GetParent(etat.SurfaceHit)
                        is Panel parentSurface)
                        parentSurface.Children.Remove(etat.SurfaceHit);
                }
                catch { /* surface detachee */ }
                etat.SurfaceHit = null;
            }
            if (etat.AncreFondRetire && etat.Ancre != null
                && etat.Ancre.Background == null)
            {
                etat.Ancre.ClearValue(Panel.BackgroundProperty);
                // CI 425 ANIM-69 : ClearValue n'a pas rendu la
                // valeur de template (fond reste null, hit-test
                // d'origine perdu). Le fond retire etait
                // transparent par construction : le reposer
                // explicitement si rien n'est revenu.
                if (etat.Ancre.Background == null)
                    etat.Ancre.Background = Brushes.Transparent;
            }
            if (FondsBordure.TryGetValue(element, out Border? bordure))
            {
                if (etat.BordureFondEtaitTransparent
                    && bordure.Background == null)
                    bordure.Background = Brushes.Transparent;
                FondsBordure.Remove(element);
            }
            etat.BordureFondEtaitTransparent = false;
            etat.Ancre = null;
            etat.AncreFondRetire = false;
            etat.Actif = false;
            etat.ProximiteActive = false;
            etat.ParZone = false;
            etat.Ponctuel = false;
            etat.Relachement = false;
            etat.PosX = etat.PosY = etat.VelX = etat.VelY = 0;
            etat.CibleX = etat.CibleY = 0;
            if (etat.CompteActif)
            {
                etat.CompteActif = false;
                Etat e = EtatDe(element);
                e.Actives = Math.Max(0, e.Actives - 1);
            }
        }
        catch { /* restauration best-effort */ }
    }

    private static void BrancherDechargementMagnet(FrameworkElement element, MagnetEtat etat)
    {
        if (etat.BrancheDechargement) return;
        etat.BrancheDechargement = true;
        element.Unloaded += (_, _) =>
        {
            if (EtatsMagnet.TryGetValue(element, out MagnetEtat? m))
            {
                MagnetiqueRestaurer(element, m);
                DebrancherProximite(element, m);
            }
            EtatDe(element).SurvolActif = null;
        };
    }


    // -----------------------------------------------------------------
    // Magnetic en approche (v0.2.5) : suivi PreviewMouseMove sur
    // la racine (fenetre, sinon plus haut ancetre visuel borne),
    // seulement pour un HoverAnimation = "Magnetic" explicite et
    // MagneticProximity > 0. Le controle commence a suivre
    // avant le survol ; hysteresis de sortie (+16 px) pour ne
    // pas clignoter au bord. Zone de clic = visuel deplace.
    // -----------------------------------------------------------------
    private static double ProximiteMagnetique(FrameworkElement element)
    {
        double brut = GetMagneticProximity(element);
        return Compat.EstFini(brut) ? Compat.Borner(brut, 0, 400) : 56;
    }

    private static bool EstMagnetiqueExplicite(FrameworkElement element)
        => element.ReadLocalValue(HoverAnimationProperty) is string nom
           && nom.Trim().Equals("Magnetic", StringComparison.OrdinalIgnoreCase);

    private static void OnMagnetReglageChanged(
        DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element) return;
        Attach(element);
        try { BrancherProximite(element); }
        catch { /* element detache : rien */ }
    }

    private static void BrancherProximite(FrameworkElement element)
    {
        MagnetEtat etat = MagnetDe(element);
        BrancherDechargementMagnet(element, etat);
        if (!etat.BrancheProximite)
        {
            etat.BrancheProximite = true;
            // Pose avant chargement (XAML) : la racine n'existe
            // pas encore, on reessaie au Loaded.
            element.Loaded += (_, _) =>
            {
                try { BrancherProximite(element); }
                catch { /* rien */ }
            };
        }
        if (!EstMagnetiqueExplicite(element) || ProximiteMagnetique(element) <= 0)
        {
            DebrancherProximite(element, etat);
            return;
        }
        FrameworkElement? racine = RacineProximite(element);
        if (racine == null) return; // pas encore dans l'arbre
        if (ReferenceEquals(etat.RacineProximite, racine)
            && etat.GestionnaireProximite != null)
            return;
        DebrancherProximite(element, etat);
        MouseEventHandler gestionnaire = (_, e) =>
            MagnetiqueProximiteMouvement(element, e);
        etat.RacineProximite = racine;
        etat.GestionnaireProximite = gestionnaire;
        // Tunnel + handledEventsToo : l'approche est vue meme si
        // un controle voisin marque le mouvement traite.
        racine.AddHandler(UIElement.PreviewMouseMoveEvent,
            gestionnaire, handledEventsToo: true);
    }

    private static void DebrancherProximite(FrameworkElement element, MagnetEtat etat)
    {
        try
        {
            if (etat.RacineProximite != null && etat.GestionnaireProximite != null)
                etat.RacineProximite.RemoveHandler(
                    UIElement.PreviewMouseMoveEvent, etat.GestionnaireProximite);
        }
        catch { /* racine detachee */ }
        etat.RacineProximite = null;
        etat.GestionnaireProximite = null;
        etat.ProximiteActive = false;
    }

    private static FrameworkElement? RacineProximite(FrameworkElement element)
    {
        try
        {
            Window? fenetre = Window.GetWindow(element);
            if (fenetre != null && !ReferenceEquals(fenetre, element))
                return fenetre;
            DependencyObject courant = element;
            for (int i = 0; i < 64; i++)
            {
                DependencyObject? parent = VisualTreeHelper.GetParent(courant);
                if (parent == null) break;
                courant = parent;
            }
            return courant is FrameworkElement racine
                && !ReferenceEquals(racine, element) ? racine : null;
        }
        catch { return null; }
    }

    // Curseur dans la zone d'approche (boite elargie de
    // MagneticProximity + marge), coordonnees d'origine.
    // Version BRUTE : le suivi d'approche lui-meme.
    private static bool MagnetiqueDansZoneProximite(
        FrameworkElement element, Point? position = null, double marge = 0)
    {
        try
        {
            if (!EstMagnetiqueExplicite(element)) return false;
            double proximite = ProximiteMagnetique(element);
            if (proximite <= 0) return false;
            Point p = position ?? Mouse.GetPosition(element);
            if (EtatsMagnet.TryGetValue(element, out MagnetEtat? etat) && etat.ParZone)
                p = PositionOriginale(element, etat, p);
            double zone = proximite + marge;
            return p.X >= -zone && p.Y >= -zone
                && p.X <= element.ActualWidth + zone
                && p.Y <= element.ActualHeight + zone;
        }
        catch { return false; }
    }

    // Sortie avalee au nom de l'approche (MouseLeave element
    // de l'element) : SEULEMENT si l'approche est deja active
    // (CI414 ANIM-51). Avant, la seule position reelle du
    // curseur dans les 56 px avalait un MouseLeave explicite
    // alors que l'attraction venait du survol : curseur
    // restaure pres du bouton (position du scenario
    // precedent) = jamais de retour identite. Une vraie
    // sortie de boite vers l'approche est rattrapee par le
    // PreviewMouseMove racine du meme mouvement, qui
    // re-attire immediatement.
    private static bool MagnetiqueDansProximite(
        FrameworkElement element, Point? position = null, double marge = 0)
        => EtatsMagnet.TryGetValue(element, out MagnetEtat? etat)
           && etat.ProximiteActive
           && MagnetiqueDansZoneProximite(element, position, marge);

    private static void MagnetiqueProximiteMouvement(
        FrameworkElement element, MouseEventArgs e)
    {
        try
        {
            if (!element.IsLoaded || !element.IsVisible
                || !EstMagnetiqueExplicite(element)
                || ProximiteMagnetique(element) <= 0)
                return;
            MagnetEtat etat = MagnetDe(element);
            Point position = e.GetPosition(element);
            if (etat.ParZone)
                position = PositionOriginale(element, etat, position);
            bool dedans = position.X >= 0 && position.Y >= 0
                && position.X <= element.ActualWidth
                && position.Y <= element.ActualHeight;
            if (dedans)
            {
                // Boite d'origine : l'approche se retire sans
                // relacher. Attraction deja active : piloter
                // la cible ici aussi (v0.2.7) — le visuel
                // deplace n'est pas forcement sous le curseur,
                // donc MouseMove de l'element peut ne pas
                // tirer ; sans ce pilotage la cible resterait
                // figee. Demarrage nouveau : MouseEnter seul
                // (verrou Sorti preserve).
                etat.ProximiteActive = false;
                if (etat.Actif && !etat.Relachement)
                {
                    MagnetiqueCible(element, etat, position);
                    MagnetiqueBoucle(element, etat);
                }
                return;
            }
            if (MagnetiqueDansZoneProximite(element, position))
            {
                if (!Autorise(element)
                    || !string.Equals(Resoudre(element, HoverAnimationProperty, "Hover"),
                        "Magnetic", StringComparison.OrdinalIgnoreCase))
                    return;
                etat.ProximiteActive = true;
                etat.Sorti = false;
                EtatDe(element).SurvolActif = "Magnetic";
                if (!etat.Actif)
                    MagnetiqueDemarrer(element, position, tenir: true);
                else
                {
                    etat.Relachement = false;
                    MagnetiqueCible(element, etat, position);
                    MagnetiqueBoucle(element, etat);
                }
                return;
            }
            // Eloignement franc (hysteresis) : relachement
            // elastique, comme une vraie sortie.
            if (etat.ProximiteActive
                && !MagnetiqueDansZoneProximite(element, position, marge: 16))
            {
                etat.ProximiteActive = false;
                etat.Sorti = true;
                EtatDe(element).SurvolActif = null;
                MagnetiqueRelacher(element, elastique: true);
            }
        }
        catch { /* mouvement contenu, jamais propage */ }
    }

    // -----------------------------------------------------------------
    // CursorSpotlight
    // -----------------------------------------------------------------
    private static void OnCursorSpotlightChanged(
        DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element) return;
        Attach(element);
        try
        {
            SpotEtat etat = SpotDe(element);
            BrancherSpotlight(element, etat);
            if (e.NewValue is true)
            {
                // Activation explicite : leve le verrou de sortie.
                etat.Sorti = false;
                if (element.IsLoaded)
                {
                    SpotlightInstaller(element, etat);
                    // Souris deja sur la zone a l'activation :
                    // aucun MouseEnter ne viendra, afficher tout
                    // de suite a la position du curseur.
                    if (element.IsMouseOver && Autorise(element))
                    {
                        etat.Position = Mouse.GetPosition(element);
                        SpotlightAfficher(element, etat);
                    }
                }
            }
            else
                SpotlightDesinstaller(element, etat);
        }
        catch { /* conteneur detache : rien */ }
    }

    private static void OnSpotlightReglageChanged(
        DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement element) return;
        try
        {
            if (!EtatsSpot.TryGetValue(element, out SpotEtat? etat)) return;
            if (etat.Visible)
            {
                // Reglage a chaud : rendu synchrone, le halo
                // reflete le nouveau rayon/opacite/pinceau des
                // le retour (retour sain apres valeurs
                // hostiles, CI406 ANIM-54).
                SpotlightRendre(element, etat);
            }
            else if (GetCursorSpotlight(element) && Autorise(element)
                     && element.IsLoaded && element.IsMouseOver)
            {
                // Halo cache mais souris reellement sur la zone
                // (Leave en file, activation pendant le survol) :
                // le reglage reaffiche a la position du curseur.
                etat.Sorti = false;
                etat.Position = Mouse.GetPosition(element);
                SpotlightAfficher(element, etat);
            }
        }
        catch { /* rien */ }
    }

    private static void BrancherSpotlight(FrameworkElement element, SpotEtat etat)
    {
        if (etat.Branche) return;
        etat.Branche = true;
        // Preview (tunnel) avec handledEventsToo : le halo suit
        // meme si un controle enfant marque le mouvement traite.
        element.AddHandler(UIElement.PreviewMouseMoveEvent,
            new MouseEventHandler((_, e) => SpotlightMouvement(element, e)),
            handledEventsToo: true);
        // MouseMove (bulle) en plus du tunnel : un mouvement
        // leve sur la zone meme (ou sans tunnel jusqu'a elle)
        // affiche aussi le halo ; le rendu coalesce dedupe
        // (CI405 ANIM-52/54 : halo absent dans la zone).
        element.MouseMove += (_, e) => SpotlightMouvement(element, e);
        // Entree dans la zone : halo affiche tout de suite a la
        // position du curseur, meme souris ensuite immobile.
        element.MouseEnter += (_, _) => SpotlightEntree(element);
        element.MouseLeave += (_, _) =>
        {
            if (EtatsSpot.TryGetValue(element, out SpotEtat? s))
            {
                // Sortie : halo cache tout de suite. Le verrou
                // est leve par le prochain Enter ou Move leve
                // sur l'element (survol prouve par l'evenement).
                s.Sorti = true;
                SpotlightCacher(s);
            }
        };
        element.Loaded += (_, _) =>
        {
            try
            {
                if (GetCursorSpotlight(element)
                    && EtatsSpot.TryGetValue(element, out SpotEtat? s))
                {
                    s.CacheSale = true;
                    SpotlightInstaller(element, s);
                    // Zone chargee sous le curseur : aucun
                    // MouseEnter ne viendra, afficher tout de
                    // suite si la souris est deja dessus.
                    if (element.IsMouseOver && Autorise(element))
                    {
                        s.Sorti = false;
                        s.Position = Mouse.GetPosition(element);
                        SpotlightAfficher(element, s);
                    }
                }
            }
            catch { /* rien */ }
        };
        element.Unloaded += (_, _) =>
        {
            if (EtatsSpot.TryGetValue(element, out SpotEtat? s))
                SpotlightDesinstaller(element, s);
        };
        element.LayoutUpdated += (_, _) =>
        {
            if (EtatsSpot.TryGetValue(element, out SpotEtat? s))
            {
                s.CacheSale = true;
                // Traits recales apres scroll / redimensionnement
                // (v0.2.5 : bordure illuminee restee a l'ancienne
                // place, « toujours visible »). BORNE 4/s
                // (CI414 Gel ANIM-52/53/54/59) : planifier un
                // rendu Render a CHAQUE LayoutUpdated, alors que
                // le rendu re-affiche/reinstalle les couches
                // (Visibility, insertion = invalidation layout),
                // auto-entretenait un cycle layout/rendu qui
                // affamait la pompe Background du harnais (Gel).
                // Le mouvement souris, lui, rend toujours tout
                // de suite (SpotlightAfficher).
                long maintenant = Compat.TickCount64;
                if (s.Visible
                    && maintenant - s.DernierRenduLayoutTick >= 250)
                {
                    s.DernierRenduLayoutTick = maintenant;
                    SpotlightPlanifier(element, s);
                }
            }
        };
    }

    private static double RayonSpotlight(FrameworkElement element)
    {
        double brut = GetSpotlightRadius(element);
        return Compat.EstFini(brut) ? Compat.Borner(brut, 0, 2000) : 220;
    }

    private static double OpaciteSpotlight(FrameworkElement element)
    {
        double brut = GetSpotlightOpacity(element);
        return Compat.EstFini(brut) ? Compat.Borner(brut, 0, 1) : 0.18;
    }

    private static Brush PinceauSpotlight(FrameworkElement element)
    {
        try
        {
            Brush? pose = GetSpotlightBrush(element);
            // Pinceau hostile (thread proprietaire mort, non
            // gele) : CheckAccess faux, repli accent — le
            // clonage/rendu cross-thread ne doit pas le
            // ressusciter (meme garde que PinceauAnimation,
            // CI414 ANIM-62).
            if (pose != null && pose.CheckAccess()) return pose;
            return PinceauAccent(element);
        }
        catch { return Brushes.White; }
    }

    // Hote du halo de fond : Grid ou Canvas seulement (insertion
    // sans effet de layout : mesure 0, etire/span complet).
    // Conteneur lui-meme, contenu de fenetre, ou racine de
    // template. Sinon repli adorner (au-dessus, opacite faible).
    private static Panel? HoteSpotlight(FrameworkElement element)
    {
        try
        {
            if (element is Grid or Canvas) return (Panel)element;
            if (element is Window fenetre)
            {
                // Contenu direct, ou premier Grid/Canvas du
                // contenu (Border / ScrollViewer / Decorator
                // interposes : avant, repli adorner de fenetre,
                // halo derriere le chrome ou absent sur une
                // partie des controles, rapport Samuel).
                if (fenetre.Content is Grid or Canvas)
                    return (Panel)fenetre.Content;
                if (fenetre.Content is FrameworkElement contenu)
                {
                    FrameworkElement? grilleContenu = ChercherGrille(contenu, 4);
                    if (grilleContenu is Panel panneauContenu)
                        return panneauContenu;
                }
                if (PremierEnfantVisuel(fenetre) is Panel racineFenetre)
                {
                    FrameworkElement? trouve = ChercherGrille(racineFenetre, 3);
                    if (trouve is Panel panneau) return panneau;
                }
                return null;
            }
            // Zone quelconque : descendre les decorateurs /
            // bordures jusqu'au premier Grid/Canvas (borne),
            // SANS entrer dans le template d'un controle
            // enfant (CI414 ANIM-52/59) : y inserer le fond le
            // confinait a la boite du bouton/de la Card et
            // faisait churner son layout a chaque rendu.
            // Zone Border > bouton/Card = repli adorner sur la
            // zone, chemin prouve v0.2.4. Le template de
            // l'element lui-meme (racine Border > Grid) reste
            // descendu : sa racine n'est pas un Control.
            DependencyObject? courant = PremierEnfantVisuel(element);
            for (int i = 0; i < 4 && courant != null; i++)
            {
                if (courant is Grid or Canvas) return (Panel)courant;
                if (courant is Control) return null;
                courant = courant is FrameworkElement fe
                    ? PremierEnfantVisuel(fe) : null;
            }
        }
        catch { /* arbre hostile : repli adorner */ }
        return null;
    }

    private static FrameworkElement? ChercherGrille(DependencyObject racine, int profondeur)
    {
        if (profondeur < 0) return null;
        if (racine is Grid or Canvas) return (FrameworkElement)racine;
        // Ne pas descendre dans le template d'un controle
        // (CI414, meme raison que HoteSpotlight) : le fond y
        // serait confine a ce controle. ScrollViewer excepte :
        // son contenu vit sous son template, c'est le cas vise
        // par la recherche en profondeur v0.2.5.
        if (racine is Control && racine is not ScrollViewer) return null;
        try
        {
            int enfants = VisualTreeHelper.GetChildrenCount(racine);
            for (int i = 0; i < enfants; i++)
            {
                DependencyObject enfant = VisualTreeHelper.GetChild(racine, i);
                if (enfant is Grid grille) return grille;
                FrameworkElement? trouve = ChercherGrille(enfant, profondeur - 1);
                if (trouve != null) return trouve;
            }
        }
        catch { /* arbre hostile */ }
        return null;
    }

    // Couches reellement en place dans l'arbre visuel. Pour un
    // adorner, c'est le parent visuel de l'ADORNER qui compte :
    // la couche garde l'adorner detache comme parent, donc
    // Couche.Parent != null ne prouve rien apres un Stop
    // (CI405 ANIM-52/54 : halo jamais reinstalle). Les DEUX
    // couches sont exigees : fond absent + bordures presentes
    // n'est pas un halo, l'accepter comme « intact » laissait
    // le fond absent a vie (CI406 ANIM-52/54).
    private static bool SpotlightCouchesIntactes(SpotEtat etat)
    {
        try
        {
            if (etat.Fond == null || etat.Bordures == null) return false;
            bool fondOk = etat.FondEnAdorner
                ? etat.AdornerFond != null
                    && VisualTreeHelper.GetParent(etat.AdornerFond)
                        is AdornerLayer
                : etat.HoteFond != null
                    && ReferenceEquals(
                        VisualTreeHelper.GetParent(etat.Fond), etat.HoteFond);
            bool borduresOk = etat.BorduresEnPanneau
                ? etat.HoteFond != null
                    && ReferenceEquals(
                        VisualTreeHelper.GetParent(etat.Bordures), etat.HoteFond)
                : etat.AdornerBordures != null
                    && VisualTreeHelper.GetParent(etat.AdornerBordures)
                        is AdornerLayer;
            return fondOk && borduresOk;
        }
        catch { return false; }
    }

    private static void SpotlightInstaller(
        FrameworkElement element, SpotEtat etat, bool forcer = false)
    {
        // Desinstaller toute couche deja posee avant d'en poser
        // de nouvelles, meme si Installe est faux (installation
        // partielle) : ecraser les pointeurs sans retirer les
        // anciennes laissait un doublon cache dans l'arbre,
        // trouve en premier par toute recherche visuelle
        // (CI406 ANIM-52/54 : halo « absent » alors qu'un
        // second, visible, existait derriere).
        if (etat.Installe || etat.Fond != null || etat.Bordures != null
            || etat.AdornerFond != null || etat.AdornerBordures != null)
        {
            if (etat.Installe && SpotlightCouchesIntactes(etat)) return;
            // Anti-churn (CI414 Gel) : depuis un RENDU (forcer
            // faux), ne pas desinstaller/reinstaller plus
            // d'une fois par seconde si les couches existent
            // deja — une reinstallation invalide le layout,
            // LayoutUpdated replanifie un rendu, et le cycle
            // s'auto-entretient. L'activation et le mouvement
            // souris (forcer vrai) reinstallent tout de suite.
            if (!forcer && etat.Fond != null && etat.Bordures != null
                && Compat.TickCount64 - etat.DerniereInstallationTick < 1000)
                return;
            // Couches detachees (Stop, couche d'adorner absente
            // a la premiere installation...) : repartir propre.
            SpotlightDesinstaller(element, etat);
        }
        var fond = new CoucheSpotlight { ModeBordures = false };
        var bordures = new CoucheSpotlight { ModeBordures = true };
        etat.Fond = fond;
        etat.Bordures = bordures;
        Panel? hote = HoteSpotlight(element);
        etat.HoteFond = hote;
        if (hote != null)
        {
            // EN DESSOUS : premiere couche du conteneur.
            PreparerCouchePanneau(fond, hote);
            hote.Children.Insert(0, fond);
            etat.FondEnAdorner = false;
            etat.AdornerFond = null;
        }
        else
        {
            AdornerAnimation? adornerFond = PoserAdorner(element, fond);
            etat.FondEnAdorner = adornerFond != null;
            etat.AdornerFond = adornerFond;
            if (adornerFond == null) etat.Fond = null;
        }
        // Bordures : adorner au-dessus (traits seuls), sinon
        // derniere couche du panneau hote. Fenetre : panneau
        // d'abord (coordonnees du contenu, sans le chrome).
        AdornerAnimation? adornerBordures = element is Window && hote != null
            ? null : PoserAdorner(element, bordures);
        if (adornerBordures != null)
        {
            etat.AdornerBordures = adornerBordures;
            etat.BorduresEnPanneau = false;
        }
        else if (hote != null)
        {
            PreparerCouchePanneau(bordures, hote);
            Panel.SetZIndex(bordures, int.MaxValue);
            hote.Children.Add(bordures);
            etat.BorduresEnPanneau = true;
            etat.AdornerBordures = null;
        }
        else
        {
            etat.Bordures = null;
            etat.AdornerBordures = null;
        }
        // Aucune couche posee (pas de couche d'adorner, pas
        // d'hote panneau) : ne pas marquer installe, le prochain
        // mouvement reessaiera au lieu de rester absent a vie.
        etat.Installe = etat.Fond != null || etat.Bordures != null;
        etat.DerniereInstallationTick = Compat.TickCount64;
        // Nouvelle couche = aucun rendu applique : la
        // signature anti-invalidation repart de zero.
        etat.DernierRayonRendu = -1;
        etat.DerniersTraitsRendus = null;
        etat.CacheSale = true;
        SpotlightCacher(etat);
    }

    private static void PreparerCouchePanneau(CoucheSpotlight couche, Panel hote)
    {
        couche.HorizontalAlignment = HorizontalAlignment.Stretch;
        couche.VerticalAlignment = VerticalAlignment.Stretch;
        couche.Margin = new Thickness(0);
        if (hote is Grid grille)
        {
            Grid.SetRow(couche, 0);
            Grid.SetColumn(couche, 0);
            Grid.SetRowSpan(couche, Math.Max(1, grille.RowDefinitions.Count));
            Grid.SetColumnSpan(couche, Math.Max(1, grille.ColumnDefinitions.Count));
        }
        else if (hote is Canvas)
        {
            Canvas.SetLeft(couche, 0);
            Canvas.SetTop(couche, 0);
            couche.Width = Math.Max(0, hote.ActualWidth);
            couche.Height = Math.Max(0, hote.ActualHeight);
        }
    }

    private static void SpotlightDesinstaller(FrameworkElement element, SpotEtat etat)
    {
        try
        {
            SpotlightCacher(etat);
            // Retrait du parent reel (pas seulement l'hote
            // memorise) : aucun doublon cache ne survit dans
            // l'arbre apres une reinstallation.
            if (etat.Fond != null
                && VisualTreeHelper.GetParent(etat.Fond) is Panel parentFond
                && parentFond.Children.Contains(etat.Fond))
                parentFond.Children.Remove(etat.Fond);
            if (etat.BorduresEnPanneau && etat.Bordures != null
                && VisualTreeHelper.GetParent(etat.Bordures) is Panel parentBordures
                && parentBordures.Children.Contains(etat.Bordures))
                parentBordures.Children.Remove(etat.Bordures);
            if (etat.AdornerBordures != null)
            {
                RetirerAdorner(element, etat.AdornerBordures);
                etat.AdornerBordures = null;
            }
            if (etat.AdornerFond != null)
            {
                RetirerAdorner(element, etat.AdornerFond);
                etat.AdornerFond = null;
            }
        }
        catch { /* desinstallation best-effort */ }
        etat.Fond = null;
        etat.Bordures = null;
        etat.AdornerFond = null;
        etat.AdornerBordures = null;
        etat.HoteFond = null;
        etat.FondEnAdorner = false;
        etat.BorduresEnPanneau = false;
        etat.Installe = false;
        etat.CacheBordures.Clear();
        etat.CacheSale = true;
    }

    private static void SpotlightCacher(SpotEtat etat)
    {
        etat.Visible = false;
        if (etat.RenduParImage != null)
        {
            System.Windows.Media.CompositionTarget.Rendering
                -= etat.RenduParImage;
            etat.RenduParImage = null;
        }
        if (etat.Fond != null) etat.Fond.Visibility = Visibility.Hidden;
        if (etat.Bordures != null) etat.Bordures.Visibility = Visibility.Hidden;
    }

    // Affichage du halo a la position deja posee dans l'etat.
    // Premiere apparition, couche cachee, ou rayon/opacite qui
    // ne correspondent plus aux reglages (retour sain apres
    // valeurs hostiles) : rendu SYNCHRONE, le halo est visible
    // des le retour de l'evenement. Le rendu seulement
    // planifie (Render) laissait une fenetre ou un vrai
    // MouseLeave en file d'entree cachait le halo avant son
    // premier rendu, verrouillait la sortie, et plus aucun
    // evenement ne le reaffichait (CI406 ANIM-52/54).
    // Mouvements continus, halo deja conforme : rendu
    // coalesce a la priorite Render comme avant.
    private static void SpotlightAfficher(FrameworkElement element, SpotEtat etat)
    {
        // Installer assure aussi la reinstallation si les
        // couches ont ete detachees (Stop, adorner absent).
        // Mouvement/entree = demande explicite, forcee (le
        // borne anti-churn ne vaut que pour les rendus).
        SpotlightInstaller(element, etat, forcer: true);
        bool synchrone = !etat.Visible
            || etat.Fond == null
            || etat.Fond.Visibility != Visibility.Visible
            || Math.Abs(etat.Fond.Rayon - RayonSpotlight(element)) > 0.001
            || Math.Abs(etat.Fond.Opacity - OpaciteSpotlight(element)) > 0.001;
        etat.Visible = true;
        if (synchrone) SpotlightRendre(element, etat);
        else SpotlightPlanifier(element, etat);
        // Suivi par image tant que visible (v0.2.8) :
        // transform anime d'un candidat (clic tenu, Press,
        // survol Scale/Lift) sans mouvement de souris =
        // traits recales a chaque image, signature
        // identique = aucun rendu applique. Desabonne par
        // SpotlightCacher (sortie, desactivation, retrait).
        if (etat.RenduParImage == null)
        {
            etat.RenduParImage = (_, _) =>
            {
                try
                {
                    if (!etat.Visible
                        || !GetCursorSpotlight(element))
                    {
                        SpotlightCacher(etat);
                        return;
                    }
                    SpotlightRendre(element, etat);
                }
                catch { /* rendu contenu */ }
            };
            System.Windows.Media.CompositionTarget.Rendering
                += etat.RenduParImage;
        }
    }

    private static void SpotlightMouvement(FrameworkElement element, MouseEventArgs e)
    {
        try
        {
            if (!GetCursorSpotlight(element)) return;
            SpotEtat etat = SpotDe(element);
            if (!Autorise(element))
            {
                SpotlightCacher(etat);
                return;
            }
            // Un mouvement leve sur l'element prouve le survol :
            // il leve le verrou de sortie. Le verrou qui
            // bloquait tout MouseMove apres un MouseLeave
            // rendait le halo irrevenable quand le Leave etait
            // synthetique ou en file et que seul un Move
            // suivait (CI406 ANIM-54, retour sain). La vraie
            // sortie passe par MouseLeave, qui cache.
            etat.Sorti = false;
            etat.Position = e.GetPosition(element);
            SpotlightAfficher(element, etat);
        }
        catch { /* mouvement contenu */ }
    }

    // Entree dans la zone : leve le verrou de sortie et affiche
    // le halo a la position actuelle du curseur, meme sans
    // mouvement ensuite (souris immobile apres l'entree).
    // Aucune garde sur la position reelle du curseur : elle
    // peut etre en retard sur l'evenement (entree en file,
    // evenement leve par l'hote), l'Enter lui-meme prouve
    // l'entree ; le prochain Move recale le centre exact
    // (CI406 ANIM-52 : entree rejetee, halo absent).
    private static void SpotlightEntree(FrameworkElement element)
    {
        try
        {
            SpotEtat etat = SpotDe(element);
            etat.Sorti = false;
            if (!GetCursorSpotlight(element)) return;
            if (!Autorise(element))
            {
                SpotlightCacher(etat);
                return;
            }
            etat.Position = Mouse.GetPosition(element);
            SpotlightAfficher(element, etat);
        }
        catch { /* entree contenue */ }
    }

    // Rendu coalesce a la priorite Render : les MouseMove en
    // rafale ne recalculent les bordures qu'une fois par image.
    private static void SpotlightPlanifier(FrameworkElement element, SpotEtat etat)
    {
        if (etat.RenduPlanifie) return;
        etat.RenduPlanifie = true;
        element.Dispatcher.BeginInvoke(DispatcherPriority.Render, () =>
        {
            etat.RenduPlanifie = false;
            try { SpotlightRendre(element, etat); }
            catch { /* rendu contenu */ }
        });
    }

    // Geometrie de clip de la zone spotlight, coins reels de
    // l'element (v0.2.6), dans les coordonnees de la couche :
    // adorner = coordonnees element ; panneau hote = decale
    // de l'element dans l'hote. Fenetre = rectangle plein.
    private static Geometry? ClipSpotlight(
        FrameworkElement element, SpotEtat etat, bool fond)
    {
        try
        {
            if (element is Window) return null;
            double w = Math.Max(1, element.ActualWidth);
            double h = Math.Max(1, element.ActualHeight);
            double x = 0, y = 0;
            bool enPanneau = fond ? !etat.FondEnAdorner : etat.BorduresEnPanneau;
            if (enPanneau && etat.HoteFond != null
                && !ReferenceEquals(etat.HoteFond, element))
            {
                Point decalage = element.TranslatePoint(
                    new Point(0, 0), etat.HoteFond);
                x = decalage.X;
                y = decalage.Y;
            }
            return GeometrieArrondie(new Rect(x, y, w, h),
                CoinElement(element));
        }
        catch { return null; }
    }

    private static void SpotlightRendre(FrameworkElement element, SpotEtat etat)
    {
        if (!etat.Visible || !GetCursorSpotlight(element)
            || !Autorise(element))
        {
            SpotlightCacher(etat);
            return;
        }
        // Couches detachees entre la planification et le rendu
        // (Stop, reparentage, couche d'adorner remplacee) :
        // reinstaller avant de rendre, sinon on rendait
        // visible une couche hors arbre, introuvable et
        // IsVisible faux (CI406 ANIM-52/54).
        if (!SpotlightCouchesIntactes(etat))
        {
            SpotlightInstaller(element, etat);
            etat.Visible = true;
        }
        double rayon = RayonSpotlight(element);
        double opacite = OpaciteSpotlight(element);
        Brush pinceau = PinceauSpotlight(element);
        // Centre converti dans les coordonnees de l'hote
        // (contenu de fenetre decale par le chrome, etc.).
        Point centre = etat.Position;
        if (etat.HoteFond != null && !etat.FondEnAdorner)
        {
            try { centre = element.TranslatePoint(etat.Position, etat.HoteFond); }
            catch { /* garde la position element */ }
        }
        var traits = etat.Bordures != null
            ? CalculerTraits(element, etat, rayon, opacite)
            : new List<(Rect Rect, CornerRadius Coin, double Epaisseur, double Force)>();
        // Rendu identique au precedent (CI414 Gel) : aucune
        // ecriture DP, aucune InvalidateVisual — un rendu
        // planifie par LayoutUpdated ne peut plus invalider
        // le layout/rendu et s'auto-entretenir. Les couches
        // cachees (premiere apparition, retour apres Leave)
        // ne passent jamais ce filtre.
        double largeurHote = etat.HoteFond?.ActualWidth ?? -1;
        double hauteurHote = etat.HoteFond?.ActualHeight ?? -1;
        if (etat.DernierRayonRendu >= 0
            && (etat.Fond == null
                || etat.Fond.Visibility == Visibility.Visible)
            && (etat.Bordures == null
                || etat.Bordures.Visibility == Visibility.Visible)
            && centre == etat.DernierCentreRendu
            && etat.Position == etat.DernierePositionRendue
            && rayon == etat.DernierRayonRendu
            && opacite == etat.DerniereOpaciteRendue
            && ReferenceEquals(pinceau, etat.DernierPinceauRendu)
            && largeurHote == etat.DerniereLargeurHote
            && hauteurHote == etat.DerniereHauteurHote
            && TraitsEgaux(traits, etat.DerniersTraitsRendus))
            return;
        etat.DernierCentreRendu = centre;
        etat.DernierePositionRendue = etat.Position;
        etat.DernierRayonRendu = rayon;
        etat.DerniereOpaciteRendue = opacite;
        etat.DernierPinceauRendu = pinceau;
        etat.DerniereLargeurHote = largeurHote;
        etat.DerniereHauteurHote = hauteurHote;
        // Copie : la branche panneau ci-dessous decale les
        // rects en place, la signature garde les coordonnees
        // element d'origine pour la comparaison suivante.
        etat.DerniersTraitsRendus = new List<(Rect Rect, CornerRadius Coin, double Epaisseur, double Force)>(traits);
        if (etat.Fond != null)
        {
            if (etat.HoteFond is Canvas && !etat.FondEnAdorner)
            {
                etat.Fond.Width = Math.Max(0, etat.HoteFond.ActualWidth);
                etat.Fond.Height = Math.Max(0, etat.HoteFond.ActualHeight);
            }
            // Clip aux coins reels de la zone (v0.2.6).
            etat.Fond.ClipZone = ClipSpotlight(element, etat, fond: true);
            etat.Fond.Centre = centre;
            etat.Fond.Rayon = rayon;
            etat.Fond.Pinceau = pinceau;
            if (etat.Fond.Opacity != opacite) etat.Fond.Opacity = opacite;
            if (etat.Fond.Visibility != Visibility.Visible)
                etat.Fond.Visibility = Visibility.Visible;
            etat.Fond.InvalidateVisual();
        }
        if (etat.Bordures != null)
        {
            etat.Bordures.Centre = etat.Position;
            etat.Bordures.Rayon = rayon;
            etat.Bordures.Pinceau = pinceau;
            if (etat.BorduresEnPanneau && etat.HoteFond != null
                && !ReferenceEquals(etat.HoteFond, element))
            {
                try
                {
                    Point decalage = element.TranslatePoint(
                        new Point(0, 0), etat.HoteFond);
                    for (int i = 0; i < traits.Count; i++)
                    {
                        Rect r = traits[i].Rect;
                        traits[i] = (new Rect(r.X + decalage.X,
                            r.Y + decalage.Y, r.Width, r.Height),
                            traits[i].Coin, traits[i].Epaisseur,
                            traits[i].Force);
                    }
                    etat.Bordures.Centre = new Point(
                        etat.Position.X + decalage.X,
                        etat.Position.Y + decalage.Y);
                }
                catch { /* garde les coordonnees element */ }
            }
            etat.Bordures.ClipZone = ClipSpotlight(element, etat, fond: false);
            etat.Bordures.Traits = traits;
            if (etat.Bordures.Visibility != Visibility.Visible)
                etat.Bordures.Visibility = Visibility.Visible;
            etat.Bordures.InvalidateVisual();
        }
    }

    // Egalite exacte des traits (signature anti-cycle du
    // rendu, CI414) : memes entrees = memes doubles, un
    // layout bouge change les rects et repasse le filtre.
    private static bool TraitsEgaux(
        List<(Rect Rect, CornerRadius Coin, double Epaisseur, double Force)> a,
        List<(Rect Rect, CornerRadius Coin, double Epaisseur, double Force)>? b)
    {
        if (b == null || a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
            if (a[i].Rect != b[i].Rect || a[i].Coin != b[i].Coin
                || a[i].Epaisseur != b[i].Epaisseur
                || a[i].Force != b[i].Force)
                return false;
        return true;
    }

    // Bordures candidates : controles et Border avec trait reel,
    // parcours borne, cache rafraichi au plus 4 fois/seconde
    // quand le layout a change. Force selon la distance du
    // curseur au PERIMETRE (illumine surtout les bordures).
    private static List<(Rect Rect, CornerRadius Coin, double Epaisseur, double Force)>
        CalculerTraits(FrameworkElement element, SpotEtat etat,
            double rayon, double opacite)
    {
        var traits = new List<(Rect Rect, CornerRadius Coin, double Epaisseur, double Force)>();
        if (rayon <= 0 || opacite <= 0) return traits;
        long maintenant = Compat.TickCount64;
        if (etat.CacheSale && maintenant - etat.CacheTick >= 250)
        {
            etat.CacheTick = maintenant;
            etat.CacheSale = false;
            RafraichirCacheBordures(element, etat);
        }
        double forceMax = Compat.Borner(opacite * 3.2, 0, 0.9);
        // Bordures seulement pres du curseur (v0.2.5) : rayon
        // effectif reduit et chute cubique, une bordure
        // lointaine non visee ne reste plus illuminee.
        double rayonBordures = rayon * 0.7;
        foreach (FrameworkElement candidat in etat.CacheBordures)
        {
            try
            {
                if (!candidat.IsVisible
                    || candidat.ActualWidth <= 4 || candidat.ActualHeight <= 4)
                    continue;
                Rect rect = ReferenceEquals(candidat, element)
                    ? new Rect(0, 0, element.ActualWidth, element.ActualHeight)
                    : RectCandidatSpotlight(candidat, element);
                if (!Compat.EstFini(rect.X) || !Compat.EstFini(rect.Y)
                    || !Compat.EstFini(rect.Width) || !Compat.EstFini(rect.Height)
                    || rect.Width <= 4 || rect.Height <= 4
                    || rect.Width > 10000 || rect.Height > 10000)
                    continue;
                double distance = DistancePerimetre(etat.Position, rect);
                if (distance >= rayonBordures) continue;
                double chute = 1 - distance / rayonBordures;
                double force = forceMax * chute * chute * chute;
                if (force < 0.015) continue;
                double epaisseur = EpaisseurBordure(candidat);
                CornerRadius coin = CoinBordure(candidat, rect);
                // Dedoublonnage : controle + sa bordure interne de
                // template occupent le meme rectangle.
                bool doublon = false;
                for (int i = 0; i < traits.Count; i++)
                {
                    Rect autre = traits[i].Rect;
                    if (Math.Abs(autre.X - rect.X) < 1.5
                        && Math.Abs(autre.Y - rect.Y) < 1.5
                        && Math.Abs(autre.Width - rect.Width) < 3
                        && Math.Abs(autre.Height - rect.Height) < 3)
                    {
                        if (force > traits[i].Force)
                            traits[i] = (rect, coin,
                                Math.Max(epaisseur, traits[i].Epaisseur), force);
                        doublon = true;
                        break;
                    }
                }
                if (!doublon)
                    traits.Add((rect, coin, epaisseur, force));
            }
            catch { /* candidat detache / transform hostile */ }
        }
        traits.Sort((a, b) => b.Force.CompareTo(a.Force));
        if (traits.Count > 96) traits.RemoveRange(96, traits.Count - 96);
        return traits;
    }

    // Rect reel d'un candidat spotlight (v0.2.8, rapport
    // Samuel : bouton appuye/reduit par le clic, bordure
    // en taille normale quand meme eclairee). Mecanisme :
    // l'echelle du clic de ButtonCustom vit sur
    // PART_RootGrid, DANS le controle ; le rect du controle
    // (TransformToAncestor) reste la boite de layout, et
    // le dedoublonnage controle/bordure interne ne fusionne
    // plus (ecart > tolerances) : deux traits, dont celui
    // en taille normale. Correctif famille : le rect du
    // candidat est celui de sa partie visuelle pleine
    // boite (PART_GlowBorder...) quand elle existe — elle
    // porte le transform interne, le trait epouse le
    // visuel reduit et dedoublonne avec la bordure interne.
    // Partie cherchee une fois par candidat (cache faible,
    // candidat lui-meme = aucune partie), re-cherchee si
    // detachee (template reapplique).
    private static readonly ConditionalWeakTable<FrameworkElement,
        FrameworkElement> PartiesSpotlight = new();

    private static Rect RectCandidatSpotlight(
        FrameworkElement candidat, FrameworkElement element)
    {
        FrameworkElement? partie = null;
        if (PartiesSpotlight.TryGetValue(candidat,
                out FrameworkElement? connue)
            && !ReferenceEquals(connue, candidat)
            && VisualTreeHelper.GetParent(connue) != null)
            partie = connue;
        else
        {
            double w = Math.Max(1, candidat.ActualWidth);
            double h = Math.Max(1, candidat.ActualHeight);
            foreach (string nom in new[]
                     { "PART_GlowBorder", "PART_RootBorder",
                       "PART_GroupBorder", "PART_FrameBorder",
                       "PART_Border", "PART_TrackBorder" })
            {
                FrameworkElement? trouvee = Partie(candidat, nom);
                if (trouvee != null
                    && trouvee.ActualWidth >= w * 0.9
                    && trouvee.ActualHeight >= h * 0.9)
                {
                    partie = trouvee;
                    break;
                }
            }
            PartiesSpotlight.AddOrUpdate(candidat,
                partie ?? candidat);
        }
        FrameworkElement source = partie ?? candidat;
        return source.TransformToAncestor(element).TransformBounds(
            new Rect(0, 0, Math.Max(1, source.ActualWidth),
                Math.Max(1, source.ActualHeight)));
    }

    private static void RafraichirCacheBordures(FrameworkElement element, SpotEtat etat)
    {
        etat.CacheBordures.Clear();
        if (EstBordure(element)) etat.CacheBordures.Add(element);
        try
        {
            var pile = new Stack<(DependencyObject Noeud, int Profondeur)>();
            pile.Push((element, 0));
            // Budget elargi (v0.2.5, fenetre entiere) : un
            // grand arbre depassait 2000 noeuds avant d'atteindre
            // les controles du bas, jamais illumines.
            int budget = 8000;
            while (pile.Count > 0 && budget-- > 0
                   && etat.CacheBordures.Count < 512)
            {
                (DependencyObject noeud, int profondeur) = pile.Pop();
                if (profondeur > 40) continue;
                int enfants;
                try { enfants = VisualTreeHelper.GetChildrenCount(noeud); }
                catch { continue; }
                for (int i = enfants - 1; i >= 0; i--)
                {
                    DependencyObject enfant;
                    try { enfant = VisualTreeHelper.GetChild(noeud, i); }
                    catch { continue; }
                    if (enfant is FrameworkElement fe
                        && !ReferenceEquals(fe, element)
                        && fe is not CoucheSpotlight
                        && EstBordure(fe))
                        etat.CacheBordures.Add(fe);
                    pile.Push((enfant, profondeur + 1));
                }
            }
        }
        catch { /* arbre hostile : cache partiel */ }
    }

    private static bool EstBordure(FrameworkElement element)
    {
        try
        {
            // Controles de la librairie (v0.2.5) : candidats
            // meme si BorderBrush/BorderThickness ne sont pas
            // poses sur le controle (le trait vit dans le
            // template) — avant, la plupart etaient ignores en
            // mode fenetre entiere.
            if (element is Control
                && element.GetType().Namespace == "CustomObjectWPF.Model")
                return true;
            return element switch
            {
                Border bordure => bordure.BorderBrush != null
                    && EpaisseurMax(bordure.BorderThickness) > 0,
                Control controle => controle.BorderBrush != null
                    && EpaisseurMax(controle.BorderThickness) > 0,
                _ => false
            };
        }
        catch { return false; }
    }

    private static double EpaisseurMax(Thickness epaisseur)
        => Math.Max(Math.Max(epaisseur.Left, epaisseur.Right),
                    Math.Max(epaisseur.Top, epaisseur.Bottom));

    private static double EpaisseurBordure(FrameworkElement element)
    {
        double brute = element switch
        {
            Border bordure => EpaisseurMax(bordure.BorderThickness),
            Control controle => EpaisseurMax(controle.BorderThickness),
            _ => 1
        };
        if (ValeurSure(brute) <= 0) brute = 1;
        return Compat.Borner(ValeurSure(brute) + 1, 1.5, 4);
    }

    // Coins par coin du controle (v0.2.5, Card comprise) :
    // meme lecture que le halo (CoinElement), bornee au rect.
    private static CornerRadius CoinBordure(FrameworkElement element, Rect rect)
        => CoinsBornes(CoinElement(element), rect.Width, rect.Height);

    // Distance du point au perimetre du rectangle (0 sur le
    // bord, croissante dedans comme dehors).
    private static double DistancePerimetre(Point point, Rect rect)
    {
        double dxDehors = Math.Max(Math.Max(rect.Left - point.X, 0),
            point.X - rect.Right);
        double dyDehors = Math.Max(Math.Max(rect.Top - point.Y, 0),
            point.Y - rect.Bottom);
        if (dxDehors > 0 || dyDehors > 0)
            return Math.Sqrt(dxDehors * dxDehors + dyDehors * dyDehors);
        return Math.Min(
            Math.Min(point.X - rect.Left, rect.Right - point.X),
            Math.Min(point.Y - rect.Top, rect.Bottom - point.Y));
    }

    // Surcouche de transition texte : aucun pair UIA, le
    // lecteur d'ecran ne voit que la valeur finale posee.
    private sealed class TexteSurcouche : TextBlock
    {
        protected override AutomationPeer OnCreateAutomationPeer() => null!;
    }

    // Couche de rendu du spotlight : mesure 0 (aucun effet de
    // layout), hit-test transparent (traverse les controles),
    // hors arbre UIA, clippee a ses bornes.
    private sealed class CoucheSpotlight : FrameworkElement
    {
        public bool ModeBordures;
        public Point Centre;
        public double Rayon = 220;
        public Brush? Pinceau;
        public List<(Rect Rect, CornerRadius Coin, double Epaisseur, double Force)> Traits
            = new();
        // Clip arrondi de la zone (v0.2.6) : le halo de fond
        // en adorner etait clippe en rectangle carre et
        // depassait les coins CornerRadius de la carte/zone
        // (rapport Samuel v0.2.5). Pose par SpotlightRendre
        // dans les coordonnees de la couche.
        public Geometry? ClipZone;
        private RadialGradientBrush? _masque;

        public CoucheSpotlight()
        {
            IsHitTestVisible = false;
            Focusable = false;
            ClipToBounds = true;
        }

        // Aucun pair UIA : couche purement visuelle.
        protected override AutomationPeer OnCreateAutomationPeer() => null!;

        protected override Size MeasureOverride(Size availableSize)
            => new Size(0, 0);

        protected override void OnRender(DrawingContext contexte)
        {
            try
            {
                if (Rayon <= 0) return;
                Brush pinceau = Pinceau ?? Brushes.White;
                if (ClipZone != null) contexte.PushClip(ClipZone);
                try
                {
                if (!ModeBordures)
                {
                    _masque ??= CreerMasque();
                    _masque.Center = Centre;
                    _masque.GradientOrigin = Centre;
                    _masque.RadiusX = Rayon;
                    _masque.RadiusY = Rayon;
                    var bornes = new Rect(
                        Centre.X - Rayon, Centre.Y - Rayon,
                        Rayon * 2, Rayon * 2);
                    _ = bornes;
                    contexte.PushOpacityMask(_masque);
                    contexte.DrawEllipse(pinceau, null, Centre, Rayon, Rayon);
                    contexte.Pop();
                    return;
                }
                foreach ((Rect rect, CornerRadius coin, double epaisseur, double force)
                         in Traits)
                {
                    if (force <= 0) continue;
                    var stylo = new Pen(pinceau, epaisseur);
                    contexte.PushOpacity(Compat.Borner(force, 0, 1));
                    // Trait RENTRE de la demi-epaisseur
                    // (v0.2.6) : un Pen est centre sur le chemin,
                    // dessine sur le rect exact il depassait
                    // dehors et ne suivait pas le coin exterieur
                    // du controle. Rect rentre + coin reduit
                    // d'autant = bord exterieur du trait sur le
                    // CornerRadius reel du controle.
                    double rentre = epaisseur / 2;
                    var rectTrait = new Rect(
                        rect.X + rentre, rect.Y + rentre,
                        Math.Max(1, rect.Width - epaisseur),
                        Math.Max(1, rect.Height - epaisseur));
                    CornerRadius coinTrait = CoinsBornes(coin,
                        rectTrait.Width, rectTrait.Height, -rentre);
                    contexte.DrawGeometry(null, stylo,
                        GeometrieArrondie(rectTrait, coinTrait));
                    contexte.Pop();
                }
                }
                finally
                {
                    if (ClipZone != null) contexte.Pop();
                }
            }
            catch { /* pinceau hostile : rien ne se dessine */ }
        }

        private static RadialGradientBrush CreerMasque()
        {
            var masque = new RadialGradientBrush
            {
                MappingMode = BrushMappingMode.Absolute
            };
            masque.GradientStops.Add(new GradientStop(
                Color.FromArgb(255, 255, 255, 255), 0));
            masque.GradientStops.Add(new GradientStop(
                Color.FromArgb(140, 255, 255, 255), 0.55));
            masque.GradientStops.Add(new GradientStop(
                Color.FromArgb(0, 255, 255, 255), 1));
            return masque;
        }
    }
}
