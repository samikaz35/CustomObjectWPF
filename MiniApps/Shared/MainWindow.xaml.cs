using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using CustomObjectWPF.Model;

namespace MiniApp
{
    /// <summary>
    /// Fenêtre fumée partagée par les cinq mini-apps. Le badge
    /// affiche trois choses, pour que la capture d'écran de
    /// Samuel prouve à elle seule ce qui a roulé :
    /// 1. la cible déclarée du projet lancé (constante posée par
    ///    le DefineConstants de chaque csproj, donc impossible à
    ///    confondre entre deux mini-apps) ;
    /// 2. le runtime réel qui exécute le processus
    ///    (RuntimeInformation.FrameworkDescription + Version du
    ///    CLR) — c'est lui qui prouve Framework/Core 3.1/net6,
    ///    pas le nom du projet ;
    /// 3. l'assembly librairie réellement chargée (nom, version,
    ///    TargetFrameworkAttribute de la DLL consommée), donc
    ///    l'asset net472/netcoreapp3.1/net6/8/10 choisi par la
    ///    référence de projet ou le package.
    /// C# 7.3 partout : pas de record, pas de Nullable, pas
    /// d'API post-net6.
    /// Animations (v0.2.8, demande Samuel après sa passe
    /// v0.2.7) : la section Animations de MainWindow.xaml prouve
    /// le moteur sur chaque runtime (Hover/Press/Focus, Magnetic,
    /// CursorSpotlight, AnimatedText/AnimatedNumber, entrée
    /// FadeUp rejouable). Tout est opt-in par les propriétés
    /// attachées Animations.* ; ici, seuls les changements de
    /// texte/nombre passent par SetAnimatedText/SetAnimatedNumber
    /// (le changement seul s'anime, la première pose est directe).
    /// </summary>
    public partial class MainWindow : Window
    {
        private int _clics;
        private int _etapeAnimation;
        private int _clicsMagnetique;
        private bool _themeSombre = true;

        public MainWindow()
        {
            InitializeComponent();
            RemplirBadge();
            ComboChoix.ItemsSource = new string[] { "Documents", "Images", "Code" };
            ComboChoix.SelectedIndex = 0;
        }

        private static string CibleDeclaree()
        {
#if SMOKE_NET472
            return "net472 (.NET Framework 4.7.2)";
#elif SMOKE_NETCORE31
            return "netcoreapp3.1-windows (.NET Core 3.1)";
#elif SMOKE_NET6
            return "net6.0-windows (.NET 6)";
#elif SMOKE_NET8
            return "net8.0-windows (.NET 8)";
#elif SMOKE_NET10
            return "net10.0-windows (.NET 10)";
#else
            return "(cible inconnue : DefineConstants SMOKE_* absent du csproj)";
#endif
        }

        private void RemplirBadge()
        {
            BadgeCible.Text = "Cible : " + CibleDeclaree();
            BadgeRuntime.Text = "Runtime réel : "
                + RuntimeInformation.FrameworkDescription
                + " · CLR " + Environment.Version
                + " · " + RuntimeInformation.OSDescription;

            Assembly librairie = typeof(ButtonCustom).Assembly;
            string cadre = "(TargetFrameworkAttribute absent)";
            object[] attributs = librairie.GetCustomAttributes(
                typeof(System.Runtime.Versioning.TargetFrameworkAttribute), false);
            if (attributs.Length > 0)
            {
                System.Runtime.Versioning.TargetFrameworkAttribute tf =
                    (System.Runtime.Versioning.TargetFrameworkAttribute)attributs[0];
                cadre = tf.FrameworkName;
            }
            BadgeLibrairie.Text = "Librairie chargée : "
                + librairie.GetName().Name
                + " " + librairie.GetName().Version
                + " · asset " + cadre;
            Title = "Mini-app fumée — " + CibleDeclaree();
        }

        private void BoutonCompteur_Click(object sender, RoutedEventArgs e)
        {
            _clics++;
            // AnimatedText : le compteur transite au lieu de
            // sauter sec (première pose en XAML, directe).
            Animations.SetAnimatedText(TexteCompteur, "Clics : " + _clics);
            BoutonCompteur.BadgeText = _clics.ToString();
        }

        private void BoutonAnimations_Click(object sender, RoutedEventArgs e)
        {
            // Chaque clic change le texte ET le nombre : les deux
            // transitions doivent se voir sur ce runtime. La cible
            // déclarée est dans le texte animé, donc une capture
            // prise après un clic prouve aussi quelle mini-app a
            // animé.
            string[] phrases = new string[]
            {
                "Animations OK",
                "Le moteur répond",
                "Encore un tour",
                "Toujours fluide"
            };
            double[] valeurs = new double[] { 1000, 42, 256, 7 };
            int etape = _etapeAnimation % phrases.Length;
            _etapeAnimation++;
            Animations.SetAnimatedText(TexteAnime,
                phrases[etape] + " sur " + CibleDeclaree());
            Animations.SetAnimatedNumber(NombreAnime, valeurs[etape]);
        }

        private void BoutonMagnetique_Click(object sender, RoutedEventArgs e)
        {
            _clicsMagnetique++;
            Animations.SetAnimatedText(TexteAnime,
                "Magnetic cliqué : " + _clicsMagnetique
                + " fois sur " + CibleDeclaree());
        }

        private void BoutonSpotlight_Click(object sender, RoutedEventArgs e)
        {
            Animations.SetAnimatedText(TexteAnime,
                "Spotlight cliqué sur " + CibleDeclaree());
        }

        private void BoutonRejouerEntree_Click(object sender, RoutedEventArgs e)
        {
            // Entrée rejouable à la demande (au démarrage, le
            // FadeUp du titre et du bouton compteur joue une
            // seule fois) : prouve AnimationManager.Play.
            AnimationManager.Play(TitreAnimations, "FadeUp");
            AnimationManager.Play(TexteAnime, "Pop");
        }

        private void BoutonTheme_Click(object sender, RoutedEventArgs e)
        {
            _themeSombre = !_themeSombre;
            string nom = _themeSombre ? "Dark" : "Light";
            ThemeManager.ApplyTheme(nom);
            TexteTheme.Text = "Thème actif : " + nom;
        }

        private void BoutonToast_Click(object sender, RoutedEventArgs e)
        {
            // Toast : prouve l'affichage + l'annonce lecteur
            // d'écran du runtime visé (dégradation assumée avant
            // .NET 6 : repli zone live, voir template 2.2).
            ToastCustom.Show(Racine, "Mini-app fumée",
                "Toast affiché sur " + CibleDeclaree(), ToastType.Success);
        }

        private void BoutonDataHelper_Click(object sender, RoutedEventArgs e)
        {
            // Aller-retour JSON DataHelper : prouve le chemin
            // System.Text.Json de la cible (package 8.0.5 en
            // net472, 6.0.10 en netcoreapp3.1, intégré ensuite).
            DataHelper.SetDataValue(this, "miniapp", "valeur-fumée");
            string relu = DataHelper.GetDataValue(this, "miniapp");
            TexteDataHelper.Text = "DataHelper JSON relu : "
                + (relu == null ? "(null — ÉCHEC)" : relu);
        }
    }
}
