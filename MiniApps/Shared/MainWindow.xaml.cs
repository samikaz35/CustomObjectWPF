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
    /// </summary>
    public partial class MainWindow : Window
    {
        private int _clics;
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
            TexteCompteur.Text = "Clics : " + _clics;
            BoutonCompteur.BadgeText = _clics.ToString();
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
