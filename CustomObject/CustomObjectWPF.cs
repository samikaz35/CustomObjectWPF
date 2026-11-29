// ============================================================================
// CustomObjectWPF — contrôles personnalisés (WPF)
// VERSION : 32
// RÈGLE : incrémenter VERSION de 1 à CHAQUE modification du fichier
// (même une petite), et ajouter une ligne dans l'historique ci-dessous.
// Ça permet de savoir quelle version du fichier on a sous les yeux.
// Historique des modifications :
//   v1 — Ajout de TextBoxCustom, PasswordBoxCustom, PasswordRevealCustom.
//   v2 — PasswordBoxCustom : ne peut pas hériter de PasswordBox (scellé,
//        CS0509) -> réécrit en wrapper Control autour d'un vrai PasswordBox.
//   v3 — BuildEyeButtonTemplate : nameof(Content) ne compile pas (CS0103)
//        -> "Content" en littéral.
//   v4 — Images de l'œil intégrées en base64 dans le .cs (plus de /Image/).
//   v5 — Avertissements nullable corrigés dans le nouveau code (champs ?).
//   v6 — Néon sur les 3 contrôles + taille de base et bordure sur les 2
//        mots de passe + œil en haute qualité + tentative EyeColor
//        (FindEyePart — n'a pas marché, voir v7).
//   v7 — Fond blanc par défaut sur les 2 mots de passe + œil sorti du
//        Contenu du bouton (EyeColor et changement d'œil réparés).
//   v8 — Œil teinté en recolorant l'image (même taille et position que
//        l'œil noir) + EyeHoverColor + le champ ne grandit plus avec
//        le texte (MeasureOverride plafonné à MinWidth).
//   v9 — Ajout de SearchBoxCustom (loupe + X + Watermark + événement
//        Search) et NumericUpDownCustom (Value/Minimum/Maximum/
//        Increment, boutons +/−, molette, flèches).
//   v10 — Ajout de ComboBoxCustom (ItemsSource/SelectedItem/
//        DisplayMemberPath/Placeholder, liste en Popup, fermeture sur
//        clic/Entrée/Échap/clic ailleurs) + passe de vérification
//        complète de la librairie.
//   v11 — Watermark (+ WatermarkColor) sur TextBoxCustom,
//        PasswordBoxCustom et PasswordRevealCustom (texte d'aide quand
//        le champ est vide, même taille que le texte, couleur pleine
//        sans opacité) + SearchBoxCustom : ClearIconColor (couleur du X
//        seule), SearchIcon/ClearIcon (images perso à la place de la
//        loupe et du X, comme les yeux).
//   v12 — Loupe + X INTÉGRÉS en base64 dans le .cs (comme les yeux) :
//        les formes dessinées sont retirées, les icônes sont des images
//        noires 512x512 teintables par IconColor/ClearIconColor.
//   v13 — Néon sur CardCustom + watermark toujours un peu transparent
//        (0,6, comme un vrai placeholder) + texte noir par défaut sur
//        les champs (le texte, le curseur et les points étaient
//        invisibles dans une fenêtre sombre) + watermark derrière le
//        texte (le curseur reste visible) + IconHoverColor /
//        ClearIconHoverColor sur SearchBoxCustom (comme EyeHoverColor).
//   v14 — Thème blanc : sélection de la liste déroulante lisible
//        (SelectedItemBackground/Foreground/BorderBrush, comme
//        ListBoxCustom) + la liste suit le champ quand on défile +
//        titre de CardCustom noir par défaut + survol des lignes de
//        ListBoxCustom + voiles de survol gris (le voile blanc était
//        invisible sur les champs blancs).
//   v15 — Bouton avec icône (Icon/IconWidth/IconSpacing) + clic sur la
//        loupe de la recherche (événement SearchIconClicked, sa propre
//        action) + Format d'affichage du nombre (décimales, prix, %)
//        + graisse du titre des cartes (TitleFontWeight).
//   v16 — Le survol ne cache plus la sélection (ListBox + liste du
//        ComboBox) : quand on survole un élément choisi, c'est son fond
//        (et son texte) qui restent. Watermark aligné avec le curseur
//        (décalé d'un Padding vers la droite). Texte du champ du
//        ComboBox lié au Foreground (noir par défaut).
//   v17 — Défauts nettoyés (fini le gris pâle sur gris pâle) : fond
//        blanc + texte noir par défaut sur les 12 contrôles (le bouton
//        était gris clair, la liste / la carte / la case /
//        l'interrupteur / le curseur n'avaient pas de défaut et
//        héritaient une couleur claire illisible sur fond blanc).
//   v18 — Le survol met le texte en noir (ListBox + liste du
//        ComboBox) : le survol ne changeait que le fond (bleu très
//        clair) et laissait le texte tel quel — un texte blanc (ex. :
//        la navigation, Foreground="White" sur fond sombre) restait
//        blanc sur le fond clair = illisible.
//   v19 — NumericUpDown : symboles des boutons +/− modifiables
//        (UpText / DownText, défaut "▲" / "▼") : mets "+" / "-" pour
//        des plus/moins, "˄" / "˅" pour des chevrons, "↑" / "↓" pour
//        des flèches... C'est du texte : n'importe quelle chaîne.
//   v20 — UpText / DownText RETIRÉS, remplacés par Symbols (enum
//        StepSymbols, comme Visibility en WPF : des options
//        prédéfinies, pas du texte libre — les triangles ne se tapent
//        pas facilement) : Triangles (▲/▼, défaut), PlusMinus (+/-),
//        Chevrons (˄/˅), Arrows (↑/↓).
//   v21 — Foreground noir par défaut POSÉ à la création (SetValue,
//        pas SetCurrentValue) : l'héritage du Foreground clair de la
//        fenêtre écrasait le SetCurrentValue, le texte restait clair
//        sur fond blanc (il fallait écrire Foreground="Black" en XAML
//        pour le corriger). Un attribut en XAML reprend le dessus ;
//        un Setter de Style, non (valeur locale). Cartes d'exemple de
//        la vitrine redevenues sombres ; watermark du PasswordBox /
//        PasswordReveal recalé (le Padding v16 le poussait trop à
//        droite) ; hover rond pour la loupe du SearchBox (nouveaux
//        DP SearchIconHoverBackground / ClearIconHoverBackground).
//   v22 — ToggleSwitchCustom : images pour la piste et la pastille
//        (OnTrackImage / OffTrackImage / OnThumbImage / OffThumbImage,
//        ImageSource, null = la couleur) : une image remplace la
//        couleur pour cet état (ex. : ciel jour/nuit + soleil/lune).
//        La piste et la pastille sont maintenant mises à jour en code
//        (RefreshTrackAndThumb, ImageBrush UniformToFill, découpé par
//        le CornerRadius) au lieu des bindings + trigger.
//   v23 — ComboBox IsEditable (taper pour filtrer) ; PasswordReveal
//        RevealOnHover (bool, faux par défaut ; l'œil disparaît quand
//        c'est actif) ; ToggleSwitch OnContent / OffContent (null par
//        défaut) ; ListBox EmptyText ; NumericUpDown ShowUpDownButtons
//        (vrai par défaut) + IsMouseWheelEnabled (vrai par défaut) +
//        ShowButtonsOnHover ; Card HeaderBackground (null par défaut) ;
//        Button IconPosition (enum, Left par défaut). IsReadOnly (mots
//        de passe) et ClearClicked (recherche) NON implémentés : en
//        attente de la décision de Samuel.
//   v24 — Button : l'icône est collée au bord (IconSpacing = distance
//        au bord), le texte reste centré (grille au lieu du StackPanel
//        centré) ; Card : HeaderBackground suit le CornerRadius de la
//        carte ; SearchBox : le survol loupe/X s'affichait pas (les
//        bordures n'existaient pas encore au OnApplyTemplate — retrouvées
//        à la demande) et le rond de survol suit le CornerRadius de la
//        barre ; ComboBox : le Placeholder devient un watermark dans le
//        champ IsEditable (gris, comme le TextBoxCustom).
//   v25 — Button : l'icône est « entre les deux » — à IconSpacing du
//        texte (plus collée au bord comme en v24, plus en groupe centré
//        comme en v23), le texte reste centré : la rangée est décalée
//        de la moitié de (IconWidth + IconSpacing). IconSpacing redevient
//        l'espacement icône/texte, défaut 16. ComboBox : RefreshDisplayText
//        n'écrit plus le Placeholder dans le champ éditable (il restait
//        en texte noir par-dessus le watermark) ; le champ est vide
//        quand rien n'est choisi, le watermark s'affiche.
//   v26 (2026-11-18) : 5 nouveaux contrôles (RadioButton, ProgressBar,
//        DatePicker, TabControl, Expander) + 2 enums (TabPosition,
//        ExpandDirection). Nouvelles propriétés : Button IconColor (teinte,
//        monochrome seulement) + IsLoading (arc qui tourne, clic ignoré) ;
//        NumericUpDown Prefix / Suffix ; TextBox ShowClearButton +
//        ClearIcon / ClearIconColor / ClearIconHoverColor /
//        ClearIconHoverBackground (comme la recherche) ; PasswordReveal
//        ShowPasswordStrength + enum PasswordStrength (Weak/Fair/Good/
//        Strong, lisible en code via Strength). DatePicker : fond image
//        déjà possible (Background = ImageBrush), documenté, pas de
//        propriété ajoutée.
//   v27 (2026-11-18) : correctifs d'après le test visuel de Samuel.
//        Button IsLoading : le RotateTransform du template est GELÉ
//        (WPF gèle les Freezable d'un template) — animer son Angle
//        levait InvalidOperationException (l'exception en cliquant sur
//        ButtonCustom dans la nav). La rotation est créée en code dans
//        RefreshLoading (non gelée, garde IsFrozen). RadioButton : le
//        point ne s'affichait jamais (sa Visibility posée en code dans
//        OnApplyTemplate bloquait le trigger IsChecked — valeur locale
//        prioritaire) : le point utilise l'Opacité comme la coche de
//        CheckBox (0 caché, 1 visible), et sa taille suit BoxSize
//        (diamètre = BoxSize / 2). ProgressBar : CornerRadius par
//        défaut 1000 (pilule) -> 6 (rectangle, coins légèrement
//        arrondis). DatePicker : la flèche ▼ devient une icône
//        calendrier dessinée en code (BuildCalendarIcon, 7 rectangles)
//        + CalendarIconColor (null = Foreground) + CalendarBackground
//        (fond de la Popup, null = blanc, accepte ImageBrush) ;
//        FirstDayOfWeek expliqué (première colonne du calendrier).
//        TabControl : TabHeight (32, MinHeight de l'onglet — les
//        onglets ne sont plus coupés) + TabBackground (fond de la
//        barre) + TabFontWeight + SelectedTabBorderBrush (null =
//        TabBorderBrush) + TabSpacing (4, jour entre onglets, via
//        DoubleToUniformMarginConverter) ; la barre d'onglets touche
//        la zone de contenu (plus de jour de 4 px).
//   v28 (2026-11-18) : correctifs d'après le test visuel de Samuel.
//        Button : LoadingColor (Brush, null = Foreground) — la couleur
//        de l'arc de chargement (MultiBinding LoadingColor / Foreground).
//        DatePicker : le Calendar suit CalendarBackground (son fond
//        interne blanc restait visible comme une bordure blanche autour
//        du calendrier quand on changeait le fond de la Popup ;
//        TargetNullValue = Transparent quand CalendarBackground n'est
//        pas définie). TabControl : TabSpacing ne met plus de marge
//        haut/bas — la marge uniforme coupait les onglets (la TabPanel
//        ne tient pas compte de la marge verticale dans sa hauteur) :
//        le converter est renommé DoubleToHorizontalMarginConverter
//        (TabSpacing / 2 à gauche et à droite, 0 en haut et en bas).
//   v29 (2026-11-18) : TabControl, suite du test visuel de Samuel —
//        les onglets n'étaient plus coupés, mais leurs 4 coins arrondis
//        laissaient une encoche sombre à chaque coin côté contenu
//        (l'onglet avait l'air d'une pilule flottante). Nouveau converter
//        TabCornerRadiusConverter : les coins côté contenu sont carrés
//        (Top : bas à 0 ; Bottom : haut à 0 ; Left : droite à 0 ;
//        Right : gauche à 0), le bord de l'onglet se pose à plat sur
//        la zone de contenu.
//   v30 (2026-11-18) : TabControl, onglets coupés à droite et en bas +
//        mal incrustés (analyse de la capture zoomée de Samuel). La marge
//        TabSpacing était sur le TabItem : la TabPanel ne tient pas bien
//        compte de la Margin des onglets et rogne le fond à droite —
//        la marge est déplacée sur le tabBorder, dans le template (elle
//        fait partie de la taille souhaitée, la TabPanel réserve toute
//        la place). Onglet sélectionné incrusté dans sa page : plus de
//        bordure côté contenu (TabSelectedBorderThicknessConverter) et
//        chevauchement de 1 px par-dessus la bordure du contenu
//        (TabSelectedMarginConverter, TabPanel ZIndex = 1) — l'onglet et
//        sa page ne font plus qu'une seule surface.
//   v31 (2026-11-28) : revue de code (relecture du fichier entier).
//        TabControl : TabSpacing tient maintenant compte de TabPosition
//        (nouveau converter TabSpacingMarginConverter : jour horizontal
//        en Top / Bottom, vertical en Left / Right — avant, en Left /
//        Right, l'espacement n'apparaissait pas entre les onglets
//        empilés et la marge horizontale laissait un vide de
//        TabSpacing / 2 entre l'onglet et sa page) ;
//        TabCornerRadiusConverter : en position Bottom, les coins
//        bas-gauche et bas-droite étaient inversés (visible seulement
//        avec des rayons différents d'un coin à l'autre).
//        DatePicker : on peut maintenant EFFACER la date en vidant le
//        champ (SelectedDate = null ; avant, l'ancienne date revenait
//        toujours) et le champ est reformaté après une saisie valide
//        (ex. : « 5/1/2026 » devient « 05/01/2026 »), via une méthode
//        commune CommitText pour Entrée et la perte de focus.
//        NumericUpDown : un texte « NaN » n'est plus accepté (la valeur
//        devenait NaN, Math.Clamp ne la borne pas).
//   v32 (2026-11-28) : 4 nouveaux contrôles — RatingCustom (note par
//        étoiles, Value récupérable), CircularProgressBarCustom (anneau
//        de progression), FilePickerCustom (choix de fichier, Open/Save),
//        ColorPickerCustom (sélecteur de couleur, SelectedColor) ;
//        ProgressBarCustom.IsIndeterminate (bloc animé, +
//        IndeterminateBlockWidth) ; SliderCustom.ValueTooltip (bulle
//        pendant le drag, + ValueTooltipFormat / Background / Foreground) ;
//        harmonisation NeonRadius à 20 partout (RA5.8.1 : RadioButton,
//        ProgressBar, DatePicker, TabControl et Expander étaient à 12).
// ============================================================================
using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Controls = System.Windows.Controls;
using Media = System.Windows.Media;
using WPF = System.Windows;

namespace CustomObjectWPF.Model
{
    #region Helpers

    /// <summary>
    /// Factorise l'effet néon partagé par tous les contrôles customs.
    /// Les DPs restent déclarés sur chaque contrôle (pour garder la syntaxe
    /// Neon="True" dans le XAML), mais le corps de l'effet n'est écrit qu'ici.
    /// NOTE : la cible doit être la couche visuelle de fond (pas le contrôle
    /// entier), sinon le texte devient flou (ClearType désactivé).
    /// </summary>
    public static class NeonHelper
    {
        public static void ApplyEffect(UIElement target, bool neon, Color color, double radius)
        {
            if (target == null) return;

            if (!neon)
            {
                target.Effect = null;
                return;
            }

            target.Effect = new DropShadowEffect
            {
                BlurRadius = radius,
                ShadowDepth = 0,
                Opacity = 1,
                Color = color
            };
        }
    }

    /// <summary>
    /// Convertit un double (espacement) en Thickness avec marge à gauche.
    /// Utilisé pour l'espacement case/label du CheckBoxCustom.
    /// </summary>
    public class DoubleToLeftMarginConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            double d = value is double v ? v : 0;
            return new Thickness(d, 0, 0, 0);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>
    /// Convertit un double (espacement) en Thickness avec marge à droite.
    /// Utilisé pour l'espacement icône/texte du ButtonCustom.
    /// </summary>
    public class DoubleToRightMarginConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            double d = value is double v ? v : 0;
            return new Thickness(0, 0, d, 0);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>
    /// Renvoie le premier Brush non nul parmi les valeurs liées
    /// (ex : HoverBackground, sinon Background).
    /// Sert aux triggers survol/clic du ButtonCustom : si l'utilisateur n'a
    /// pas défini HoverBackground/PressedBackground, le bouton garde son
    /// Background au lieu de passer à une couleur par défaut imposée.
    /// </summary>
    public class FirstNonNullBrushConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            foreach (object v in values)
            {
                if (v is Brush b) return b;
            }
            return DependencyProperty.UnsetValue;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    #endregion

    #region ButtonCustom

    public class ButtonCustom : Controls.Button
    {
        #region Dependency Properties

        /// <summary>
        /// Position de l'icône par rapport au texte : Left (défaut, le
        /// comportement actuel) ou Right (icône à droite du texte).
        /// </summary>
        public static readonly DependencyProperty IconPositionProperty =
            DependencyProperty.Register(
                nameof(IconPosition),
                typeof(IconPosition),
                typeof(ButtonCustom),
                new PropertyMetadata(IconPosition.Left, OnIconLayoutChanged));

        public IconPosition IconPosition
        {
            get => (IconPosition)GetValue(IconPositionProperty);
            set => SetValue(IconPositionProperty, value);
        }

        private static void OnIconLayoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ButtonCustom button)
            {
                button.RefreshIconPosition();
                button.RefreshIconColor();
            }
        }

        public static readonly DependencyProperty NeonProperty =
            DependencyProperty.Register(
                nameof(Neon),
                typeof(bool),
                typeof(ButtonCustom),
                new PropertyMetadata(false, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonRadiusProperty =
            DependencyProperty.Register(
                nameof(NeonRadius),
                typeof(double),
                typeof(ButtonCustom),
                new PropertyMetadata(20.0, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonColorProperty =
            DependencyProperty.Register(
                nameof(NeonColor),
                typeof(Media.Color),
                typeof(ButtonCustom),
                new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

        public static readonly DependencyProperty CornerRadiusProperty =
            DependencyProperty.Register(
                nameof(CornerRadius),
                typeof(CornerRadius),
                typeof(ButtonCustom),
                new PropertyMetadata(new CornerRadius(15)));

        // FIX (2026-11-05) : défaut null, pas gris clair imposé.
        // Avant, HoverBackground valait #E4E4E4 et PressedBackground #A8A8A8
        // par défaut : dès qu'on survolait un bouton SANS avoir défini ces
        // propriétés, le trigger mettait ce gris clair — sur les boutons
        // sombres de Samuel (Background #FF272727, texte blanc), le texte
        // devenait illisible. Avec null, le MultiBinding du template
        // retombe sur Background : le bouton garde son fond au survol/clic
        // tant qu'on n'a rien demandé d'autre (c'est aussi ce que dit la
        // Vitrine : « Si tu ne le mets pas, le bouton garde son Background »).
        public static readonly DependencyProperty HoverBackgroundProperty =
            DependencyProperty.Register(
                nameof(HoverBackground),
                typeof(Brush),
                typeof(ButtonCustom),
                new PropertyMetadata(null));

        public static readonly DependencyProperty PressedBackgroundProperty =
            DependencyProperty.Register(
                nameof(PressedBackground),
                typeof(Brush),
                typeof(ButtonCustom),
                new PropertyMetadata(null));

        // FIX (2026-11-08) : « bouton toujours pressé » suivi par nous-mêmes.
        // ButtonBase.IsPressed n'est PAS « bouton de souris enfoncé » : WPF le
        // met à false dès que la souris sort du bouton, même si on tient
        // toujours le clic (c'est le comportement normal d'un Button : le
        // Click ne se déclenche que si on relâche AU-DESSUS du bouton).
        // Donc le trigger sur IsPressed se désactivait quand on glissait
        // hors du bouton, et le fond retombait sur Background. IsPressedHeld,
        // lui, passe à true au PreviewMouseLeftButtonDown et ne retombe à
        // false qu'au relâché (ou perte de capture) : il reste vrai tant
        // qu'on tient le clic, souris dessus ou non. DP en lecture seule :
        // seul le contrôle lui-même peut le changer.
        private static readonly DependencyPropertyKey IsPressedHeldPropertyKey =
            DependencyProperty.RegisterReadOnly(
                nameof(IsPressedHeld),
                typeof(bool),
                typeof(ButtonCustom),
                new PropertyMetadata(false));

        public static readonly DependencyProperty IsPressedHeldProperty =
            IsPressedHeldPropertyKey.DependencyProperty;

        #endregion

        /// <summary>
        /// Image affichée à gauche du texte (null = pas d'icône).
        /// </summary>
        public static readonly DependencyProperty IconProperty =
            DependencyProperty.Register(
                nameof(Icon),
                typeof(Media.ImageSource),
                typeof(ButtonCustom),
                new PropertyMetadata(null, OnIconLayoutChanged));

        /// <summary>
        /// Taille (en px) de l'icône, en largeur et en hauteur (carrée). Défaut : 20.
        /// </summary>
        public static readonly DependencyProperty IconWidthProperty =
            DependencyProperty.Register(
                nameof(IconWidth),
                typeof(double),
                typeof(ButtonCustom),
                new PropertyMetadata(20.0, OnIconLayoutChanged));

        /// <summary>
        /// Espacement (en px) entre l'icône et le texte. Le texte reste
        /// centré dans le bouton (la rangée est décalée en code). Défaut : 16.
        /// </summary>
        public static readonly DependencyProperty IconSpacingProperty =
            DependencyProperty.Register(
                nameof(IconSpacing),
                typeof(double),
                typeof(ButtonCustom),
                new PropertyMetadata(16.0, OnIconLayoutChanged));

        /// <summary>
        /// Couleur de l'icône (teinte). null (défaut) = l'image telle quelle.
        /// La teinte ne s'applique QUE si l'icône est monochrome (une seule
        /// couleur, comme la loupe noire) : une image personnalisée en
        /// couleurs (photo, logo multicolore) est affichée telle quelle,
        /// sans teinte, pour ne pas la détruire.
        /// </summary>
        public static readonly DependencyProperty IconColorProperty =
            DependencyProperty.Register(
                nameof(IconColor),
                typeof(Brush),
                typeof(ButtonCustom),
                new PropertyMetadata(null, OnIconColorChanged));

        public Brush? IconColor
        {
            get => (Brush?)GetValue(IconColorProperty);
            set => SetValue(IconColorProperty, value);
        }

        private static void OnIconColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ButtonCustom button) button.RefreshIconColor();
        }

        /// <summary>
        /// Chargement en cours : le contenu (icône + texte) est remplacé par
        /// un arc qui tourne, et le clic est ignoré tant que c'est vrai.
        /// À remettre à False quand l'action est finie. Faux par défaut.
        /// </summary>
        public static readonly DependencyProperty IsLoadingProperty =
            DependencyProperty.Register(
                nameof(IsLoading),
                typeof(bool),
                typeof(ButtonCustom),
                new PropertyMetadata(false, OnIsLoadingChanged));

        public bool IsLoading
        {
            get => (bool)GetValue(IsLoadingProperty);
            set => SetValue(IsLoadingProperty, value);
        }

        private static void OnIsLoadingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ButtonCustom button) button.RefreshLoading();
        }

        /// <summary>
        /// Couleur de l'arc de chargement (le « logo » qui tourne quand
        /// IsLoading est vrai). Null par défaut = la couleur du texte
        /// (Foreground). Mets une couleur (ex. : "Red") pour un arc d'une
        /// autre couleur que le texte.
        /// </summary>
        public static readonly DependencyProperty LoadingColorProperty =
            DependencyProperty.Register(
                nameof(LoadingColor),
                typeof(Brush),
                typeof(ButtonCustom),
                new PropertyMetadata(null));

        public Brush? LoadingColor
        {
            get => (Brush?)GetValue(LoadingColorProperty);
            set => SetValue(LoadingColorProperty, value);
        }

        #region Propriétés

        public bool Neon
        {
            get => (bool)GetValue(NeonProperty);
            set => SetValue(NeonProperty, value);
        }

        public Media.Color NeonColor
        {
            get => (Media.Color)GetValue(NeonColorProperty);
            set => SetValue(NeonColorProperty, value);
        }

        public double NeonRadius
        {
            get => (double)GetValue(NeonRadiusProperty);
            set => SetValue(NeonRadiusProperty, value);
        }

        public CornerRadius CornerRadius
        {
            get => (CornerRadius)GetValue(CornerRadiusProperty);
            set => SetValue(CornerRadiusProperty, value);
        }

        /// <summary>
        /// Fond affiché au survol de la souris.
        /// null (défaut) = garde le Background actuel.
        /// </summary>
        public Brush HoverBackground
        {
            get => (Brush)GetValue(HoverBackgroundProperty);
            set => SetValue(HoverBackgroundProperty, value);
        }

        /// <summary>
        /// Fond affiché pendant le clic.
        /// null (défaut) = garde HoverBackground si défini, sinon Background.
        /// </summary>
        public Brush PressedBackground
        {
            get => (Brush)GetValue(PressedBackgroundProperty);
            set => SetValue(PressedBackgroundProperty, value);
        }

        /// <summary>
        /// Vrai tant que le bouton gauche de la souris est tenu enfoncé
        /// après un clic sur ce bouton, même si la souris a glissé hors
        /// du bouton. Faux au relâché ou à la perte de capture.
        /// </summary>
        public bool IsPressedHeld
        {
            get => (bool)GetValue(IsPressedHeldProperty);
        }

        #endregion

        public Media.ImageSource? Icon
        {
            get => (Media.ImageSource?)GetValue(IconProperty);
            set => SetValue(IconProperty, value);
        }

        public double IconWidth
        {
            get => (double)GetValue(IconWidthProperty);
            set => SetValue(IconWidthProperty, value);
        }

        public double IconSpacing
        {
            get => (double)GetValue(IconSpacingProperty);
            set => SetValue(IconSpacingProperty, value);
        }

        #region Constructeur

        public ButtonCustom()
        {
            // FIX (2026-11-07) : défauts posés avec SetCurrentValue, pas avec
            // une affectation directe. Une affectation (Background = ...) crée
            // une VALEUR LOCALE, qui a priorité sur les setters d'un Style
            // (doc Microsoft : « Dependency property value precedence » —
            // valeur locale = rang 3, setter de Style = rang 8). Conséquence :
            // un Style implicite ou explicite qui définissait Background,
            // Foreground, BorderThickness ou FontWeight était silencieusement
            // ignoré — le bouton restait gris clair / texte noir, et ça ne se
            // voyait pas dans InfiniteMouse ni dans la Vitrine parce que les
            // deux mettent Background en attribut direct (valeur locale aussi,
            // posée après le constructeur, donc elle gagne pareil). Avec
            // SetCurrentValue, les défauts ci-dessous s'appliquent quand rien
            // d'autre ne les définit, mais un Style, un trigger ou un binding
            // reprend le dessus normalement. Les 4 autres contrôles ne posent
            // pas de défauts dans leur constructeur, rien à changer pour eux.
            SetCurrentValue(BackgroundProperty, Media.Brushes.White);
            SetValue(ForegroundProperty, Media.Brushes.Black);

            SetCurrentValue(BorderThicknessProperty, new Thickness(1));

            SetCurrentValue(FontWeightProperty, FontWeights.SemiBold);

            // FIX : le scale du clic pivote autour de ce point. (0.5, 0.5) = centre.
            // Sans ça, le défaut (0,0) = coin haut-gauche et le bouton "saute" à chaque pression.
            RenderTransformOrigin = new Point(0.5, 0.5);

            RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué

            Template = BuildTemplate();

            // Note : l'ancien fondu au survol (Opacity 0.85) est remplacé par
            // HoverBackground, plus propre. Le scale au clic est conservé.
            MouseLeave += ButtonCustom_MouseLeave;
            PreviewMouseLeftButtonDown += ButtonCustom_Down;
            PreviewMouseLeftButtonUp += ButtonCustom_Up;
            LostMouseCapture += ButtonCustom_LostMouseCapture;
        }

        #endregion

        #region Callbacks

        private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ButtonCustom button)
            {
                button.RefreshNeon();
            }
        }

        #endregion

        #region Néon (lueur derrière le texte)

        // La lueur est appliquée sur le Border interne ("glowBorder"), PAS sur le
        // contrôle entier : le texte reste net (sinon ClearType désactivé + flou).
        private Border _glowBorder;
        private Controls.StackPanel? _contentPanel;
        private WPF.Shapes.Ellipse? _spinner;
        private Controls.Image? _iconImage;
        private Controls.ContentPresenter? _contentPresenter;

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            _glowBorder = Template.FindName("glowBorder", this) as Border;
            _contentPanel = Template.FindName("contentPanel", this) as Controls.StackPanel;
            _iconImage = Template.FindName("iconImage", this) as Controls.Image;
            _contentPresenter = Template.FindName("contentPresenter", this) as Controls.ContentPresenter;
            _spinner = Template.FindName("loadingSpinner", this) as WPF.Shapes.Ellipse;
            RefreshNeon();
            RefreshIconPosition();
            RefreshIconColor();
            RefreshLoading();
        }

        // Position de l'icône : l'« entre-deux » entre la v23 (icône
        // collée au texte, mais texte décentré parce que la rangée
        // icône+texte était centrée) et la v24 (icône collée au bord,
        // texte centré mais trop espacé de l'icône). Ici l'icône est à
        // IconSpacing du texte, ET le texte reste centré : la rangée
        // (StackPanel centré) est décalée de la moitié de la place prise
        // par l'icône + l'espacement, du côté opposé à l'icône. Sans
        // icône, pas de décalage (le texte est déjà centré).
        // La marge de l'icône et celle de la rangée sont posées ici en
        // code ; elles sont reposées à chaque changement d'IconPosition,
        // d'IconSpacing, d'IconWidth ou d'Icon (callback OnIconLayoutChanged).
        private void RefreshIconPosition()
        {
            if (_contentPanel == null || _iconImage == null) return;
            _contentPanel.Children.Remove(_iconImage);
            if (Icon == null)
            {
                _contentPanel.Margin = new Thickness(0);
                return;
            }
            double decalage = (IconWidth + IconSpacing) / 2.0;
            if (IconPosition == IconPosition.Right)
            {
                _contentPanel.Children.Add(_iconImage);
                _iconImage.Margin = new Thickness(IconSpacing, 0, 0, 0);
                _contentPanel.Margin = new Thickness(decalage, 0, -decalage, 0);
            }
            else
            {
                _contentPanel.Children.Insert(0, _iconImage);
                _iconImage.Margin = new Thickness(0, 0, IconSpacing, 0);
                _contentPanel.Margin = new Thickness(-decalage, 0, decalage, 0);
            }
        }

        private void RefreshNeon()
        {
            if (_glowBorder != null)
            {
                NeonHelper.ApplyEffect(_glowBorder, Neon, NeonColor, NeonRadius);
                Effect = null; // pas de double lueur : elle est sur la couche interne
            }
            else
            {
                // Template pas encore appliqué (constructeur) : fallback temporaire
                NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
            }
        }

        // Couleur de l'icône : on teinte seulement si l'image est
        // monochrome (une seule couleur opaque, comme la loupe noire ou
        // une icône de police). Une image en couleurs (photo, logo) est
        // affichée telle quelle : la teinte la détruirait (elle deviendrait
        // un aplat de couleur). Sans IconColor, l'image est telle quelle.
        private void RefreshIconColor()
        {
            if (_iconImage == null) return;
            if (IconColor == null || Icon == null)
            {
                _iconImage.Source = Icon;
                return;
            }
            if (Icon is Media.Imaging.BitmapSource bitmap && IsMonochromeImage(bitmap))
                _iconImage.Source = TintedButtonIcon(Icon, IconColor);
            else
                _iconImage.Source = Icon;
        }

        // Vrai si tous les pixels opaques ont la même couleur (RVB).
        // Les pixels transparents sont ignorés.
        private static bool IsMonochromeImage(Media.Imaging.BitmapSource bitmap)
        {
            Media.Imaging.FormatConvertedBitmap converted =
                new(bitmap, Media.PixelFormats.Bgra32, null, 0);
            int width = converted.PixelWidth;
            int height = converted.PixelHeight;
            int stride = width * 4;
            byte[] pixels = new byte[height * stride];
            converted.CopyPixels(pixels, stride, 0);
            byte? r0 = null, g0 = null, b0 = null;
            for (int n = 0; n < pixels.Length; n += 4)
            {
                if (pixels[n + 3] == 0) continue;
                if (r0 == null)
                {
                    b0 = pixels[n]; g0 = pixels[n + 1]; r0 = pixels[n + 2];
                }
                else if (pixels[n] != b0 || pixels[n + 1] != g0 || pixels[n + 2] != r0)
                {
                    return false;
                }
            }
            return true;
        }

        // Teinte une image : tous les pixels opaques prennent la couleur
        // donnée (l'alpha est conservé). Même logique que la teinte de
        // l'œil / de la loupe dans les autres contrôles.
        private static Media.ImageSource? TintedButtonIcon(Media.ImageSource? source, Brush? brush)
        {
            if (source == null) return null;
            if (source is not Media.Imaging.BitmapSource bitmap) return source;
            if (brush is not SolidColorBrush solid) return bitmap;
            Media.Imaging.FormatConvertedBitmap converted =
                new(bitmap, Media.PixelFormats.Bgra32, null, 0);
            int width = converted.PixelWidth;
            int height = converted.PixelHeight;
            int stride = width * 4;
            byte[] pixels = new byte[height * stride];
            converted.CopyPixels(pixels, stride, 0);
            Media.Color tint = solid.Color;
            for (int n = 0; n < pixels.Length; n += 4)
            {
                if (pixels[n + 3] > 0)
                {
                    pixels[n] = tint.B;
                    pixels[n + 1] = tint.G;
                    pixels[n + 2] = tint.R;
                }
            }
            Media.Imaging.BitmapSource tinted = Media.Imaging.BitmapSource.Create(
                width, height, converted.DpiX, converted.DpiY,
                Media.PixelFormats.Bgra32, null, pixels, stride);
            tinted.Freeze();
            return tinted;
        }

        // Chargement : le contenu (icône + texte) est caché, l'arc tourne
        // au centre. Quand c'est fini, on remet le contenu et on arrête
        // l'animation.
        private void RefreshLoading()
        {
            if (_spinner == null || _contentPanel == null) return;
            if (IsLoading)
            {
                _contentPanel.Visibility = Visibility.Collapsed;
                _spinner.Visibility = Visibility.Visible;
                // La rotation est créée en code (pas dans le template) : un
                // RotateTransform de template est gelé et ne peut pas être
                // animé (InvalidOperationException). On remplace aussi une
                // rotation gelée si jamais il y en a une.
                Media.RotateTransform rotate;
                if (_spinner.RenderTransform is Media.RotateTransform r && !r.IsFrozen)
                {
                    rotate = r;
                }
                else
                {
                    rotate = new Media.RotateTransform();
                    _spinner.RenderTransform = rotate;
                    _spinner.RenderTransformOrigin = new Point(0.5, 0.5);
                }
                var anim = new Media.Animation.DoubleAnimation(0, 360, TimeSpan.FromSeconds(1))
                {
                    RepeatBehavior = Media.Animation.RepeatBehavior.Forever
                };
                rotate.BeginAnimation(Media.RotateTransform.AngleProperty, anim);
            }
            else
            {
                _spinner.Visibility = Visibility.Collapsed;
                _contentPanel.Visibility = Visibility.Visible;
                if (_spinner.RenderTransform is Media.RotateTransform rotate && !rotate.IsFrozen)
                    rotate.BeginAnimation(Media.RotateTransform.AngleProperty, null);
            }
        }

        // Pas de clic pendant le chargement : le bouton est « occupé ».
        // (On ne touche pas à IsEnabled : si l'utilisateur l'avait mis à
        // False, on ne voudrait pas le remettre à True à la fin.)
        protected override void OnClick()
        {
            if (IsLoading) return;
            base.OnClick();
        }

        #endregion

        #region Événements Souris

        private void ButtonCustom_MouseLeave(object sender, MouseEventArgs e)
        {
            // FIX : si le clic est relâché hors du bouton, PreviewMouseLeftButtonUp
            // ne passe jamais par lui. Sans cette ligne, le scale resterait à 0.97
            // ("écrasé") jusqu'au prochain clic.
            // MAIS : tant qu'on tient le clic (IsPressedHeld), on ne touche à
            // rien — le bouton est toujours pressé, juste la souris est sortie,
            // le scale 0.97 et le fond PressedBackground doivent rester.
            if (!IsPressedHeld)
            {
                RenderTransform = null;
            }
        }

        private void ButtonCustom_Down(object sender, MouseButtonEventArgs e)
        {
            // Le bouton reste « tenu » même si la souris glisse hors du
            // bouton ensuite (voir IsPressedHeld) : c'est ce flag, et non
            // IsPressed de WPF, qui pilote le fond pressé hors du bouton.
            SetValue(IsPressedHeldPropertyKey, true);
            RenderTransform = new ScaleTransform(0.97, 0.97);
        }

        private void ButtonCustom_Up(object sender, MouseButtonEventArgs e)
        {
            SetValue(IsPressedHeldPropertyKey, false);
            RenderTransform = null;
        }

        private void ButtonCustom_LostMouseCapture(object sender, MouseEventArgs e)
        {
            // Sécurité : si la capture est perdue sans relâché propre
            // (fenêtre désactivée, autre contrôle qui capture...), on ne
            // reste jamais coincé en état pressé.
            SetValue(IsPressedHeldPropertyKey, false);
            RenderTransform = null;
        }

        #endregion

        #region Template

        private static Controls.ControlTemplate BuildTemplate()
        {
            // Structure : un Grid avec DEUX couches superposées.
            // - "glowBorder" : le fond du bouton, qui porte la lueur néon.
            // - le ContentPresenter : le texte, SANS effet -> reste net et lisible.
            FrameworkElementFactory grid = new(typeof(Controls.Grid));

            FrameworkElementFactory glowBorder = new(typeof(Controls.Border));
            glowBorder.Name = "glowBorder";

            glowBorder.SetBinding(
                Controls.Border.BackgroundProperty,
                new WPF.Data.Binding(nameof(Background))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });

            glowBorder.SetBinding(
                Controls.Border.CornerRadiusProperty,
                new WPF.Data.Binding(nameof(CornerRadius))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });

            glowBorder.SetBinding(
                Controls.Border.BorderBrushProperty,
                new WPF.Data.Binding(nameof(BorderBrush))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });

            glowBorder.SetBinding(
                Controls.Border.BorderThicknessProperty,
                new WPF.Data.Binding(nameof(BorderThickness))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });

            // Contenu : une rangée horizontale (icône + texte), centrée.
            // Le centrage du texte est corrigé en code par RefreshIconPosition
            // (décalage de la rangée), sinon l'icône décentrerait le texte.
            FrameworkElementFactory contentPanel = new(typeof(Controls.StackPanel));
            contentPanel.Name = "contentPanel";
            contentPanel.SetValue(Controls.StackPanel.OrientationProperty, Controls.Orientation.Horizontal);
            contentPanel.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
            contentPanel.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

            FrameworkElementFactory iconImage = new(typeof(Controls.Image));
            iconImage.Name = "iconImage";
            // La Source est posée en code par RefreshIconColor (pas de binding) :
            // c'est elle qui décide si l'icône est teintée (monochrome) ou
            // affichée telle quelle (image en couleurs).
            iconImage.SetBinding(
                FrameworkElement.WidthProperty,
                new WPF.Data.Binding(nameof(IconWidth))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            iconImage.SetBinding(
                FrameworkElement.HeightProperty,
                new WPF.Data.Binding(nameof(IconWidth))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            iconImage.SetValue(Controls.Image.StretchProperty, Media.Stretch.Uniform);
            iconImage.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            // La marge (espacement avec le texte) est posée en code par
            // RefreshIconPosition, pas ici.

            FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
            presenter.Name = "contentPresenter";

            presenter.SetValue(
                Controls.ContentPresenter.HorizontalAlignmentProperty,
                WPF.HorizontalAlignment.Center);

            presenter.SetValue(
                Controls.ContentPresenter.VerticalAlignmentProperty,
                VerticalAlignment.Center);

            contentPanel.AppendChild(iconImage);
            contentPanel.AppendChild(presenter);

            // Spinner de chargement : un arc qui tourne, centré dans le
            // bouton. Caché par défaut ; RefreshLoading l'affiche (et cache
            // le contenu) quand IsLoading est vrai.
            FrameworkElementFactory spinner = new(typeof(WPF.Shapes.Ellipse));
            spinner.Name = "loadingSpinner";
            spinner.SetValue(FrameworkElement.WidthProperty, 16.0);
            spinner.SetValue(FrameworkElement.HeightProperty, 16.0);
            spinner.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
            spinner.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            spinner.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
            // Couleur de l'arc : LoadingColor, ou Foreground si non définie
            // (FirstNonNullBrushConverter : premier Brush non nul).
            MultiBinding strokeBinding = new() { Converter = new FirstNonNullBrushConverter() };
            strokeBinding.Bindings.Add(new WPF.Data.Binding(nameof(LoadingColor))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
            strokeBinding.Bindings.Add(new WPF.Data.Binding(nameof(Foreground))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
            spinner.SetBinding(WPF.Shapes.Shape.StrokeProperty, strokeBinding);
            spinner.SetValue(WPF.Shapes.Shape.StrokeThicknessProperty, 2.0);
            spinner.SetValue(WPF.Shapes.Shape.StrokeDashArrayProperty, new Media.DoubleCollection { 12, 38 });
            // PAS de RenderTransform ici : un RotateTransform créé dans le
            // template est GELÉ quand le template est scellé, et animer son
            // Angle lève InvalidOperationException (« objet sealed ou gelé »).
            // La rotation est créée en code dans RefreshLoading (non gelée).
            spinner.SetValue(UIElement.RenderTransformOriginProperty, new Point(0.5, 0.5));

            grid.AppendChild(glowBorder);
            grid.AppendChild(contentPanel);
            grid.AppendChild(spinner);

            Controls.ControlTemplate template = new(typeof(ButtonCustom));
            template.VisualTree = grid;

            // Pas d'icône : on cache l'image (sinon elle prend de la place).
            Trigger noIconTrigger = new()
            {
                Property = IconProperty,
                Value = null
            };
            noIconTrigger.Setters.Add(new Setter
            {
                Property = UIElement.VisibilityProperty,
                TargetName = "iconImage",
                Value = Visibility.Collapsed
            });
            template.Triggers.Add(noIconTrigger);

            // Survol : fond HoverBackground, ou Background si non défini
            // (FirstNonNullBrushConverter : premier Brush non nul).
            Trigger hoverTrigger = new()
            {
                Property = UIElement.IsMouseOverProperty,
                Value = true
            };
            MultiBinding hoverBinding = new() { Converter = new FirstNonNullBrushConverter() };
            hoverBinding.Bindings.Add(new WPF.Data.Binding(nameof(HoverBackground))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
            hoverBinding.Bindings.Add(new WPF.Data.Binding(nameof(Background))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
            hoverTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BackgroundProperty,
                TargetName = "glowBorder",
                Value = hoverBinding
            });
            template.Triggers.Add(hoverTrigger);

            // Clic : fond PressedBackground (ajouté après = prioritaire sur le survol),
            // ou HoverBackground si défini, sinon Background.
            Trigger pressedTrigger = new()
            {
                Property = Controls.Primitives.ButtonBase.IsPressedProperty,
                Value = true
            };
            MultiBinding pressedBinding = new() { Converter = new FirstNonNullBrushConverter() };
            pressedBinding.Bindings.Add(new WPF.Data.Binding(nameof(PressedBackground))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
            pressedBinding.Bindings.Add(new WPF.Data.Binding(nameof(HoverBackground))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
            pressedBinding.Bindings.Add(new WPF.Data.Binding(nameof(Background))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
            pressedTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BackgroundProperty,
                TargetName = "glowBorder",
                Value = pressedBinding
            });
            template.Triggers.Add(pressedTrigger);

            // Clic tenu hors du bouton : IsPressed (WPF) retombe à false dès
            // que la souris sort, mais IsPressedHeld reste vrai tant qu'on
            // tient le clic. Ajouté après = prioritaire, même fond pressé.
            // Le trigger IsPressed ci-dessus est gardé : c'est lui qui couvre
            // le clic au clavier (Espace), où la souris n'est pas enfoncée.
            Trigger pressedHeldTrigger = new()
            {
                Property = IsPressedHeldProperty,
                Value = true
            };
            pressedHeldTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BackgroundProperty,
                TargetName = "glowBorder",
                Value = pressedBinding
            });
            template.Triggers.Add(pressedHeldTrigger);

            return template;
        }

        #endregion
    }

    #endregion

    #region CheckBoxCustom

    public class CheckBoxCustom : Controls.CheckBox
    {
        #region Dependency Properties

        public static readonly DependencyProperty CornerRadiusProperty =
            DependencyProperty.Register(
                nameof(CornerRadius),
                typeof(CornerRadius),
                typeof(CheckBoxCustom),
                new PropertyMetadata(new CornerRadius(0)));

        public static readonly DependencyProperty BorderHoverProperty =
            DependencyProperty.Register(
                nameof(BorderHover),
                typeof(Brush),
                typeof(CheckBoxCustom),
                new PropertyMetadata(new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#FF2997DE"))));

        public static readonly DependencyProperty CheckColorProperty =
            DependencyProperty.Register(
                nameof(CheckColor),
                typeof(Brush),
                typeof(CheckBoxCustom),
                new PropertyMetadata(Media.Brushes.Black));

        /// <summary>
        /// Taille (côté, en px) de la case. Le crochet s'adapte automatiquement.
        /// </summary>
        public static readonly DependencyProperty BoxSizeProperty =
            DependencyProperty.Register(
                nameof(BoxSize),
                typeof(double),
                typeof(CheckBoxCustom),
                new PropertyMetadata(14.0));

        /// <summary>
        /// Espacement horizontal (en px) entre la case et le libellé.
        /// </summary>
        public static readonly DependencyProperty BoxSpacingProperty =
            DependencyProperty.Register(
                nameof(BoxSpacing),
                typeof(double),
                typeof(CheckBoxCustom),
                new PropertyMetadata(5.0));

        public static readonly DependencyProperty NeonProperty =
            DependencyProperty.Register(
                nameof(Neon),
                typeof(bool),
                typeof(CheckBoxCustom),
                new PropertyMetadata(false, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonRadiusProperty =
            DependencyProperty.Register(
                nameof(NeonRadius),
                typeof(double),
                typeof(CheckBoxCustom),
                new PropertyMetadata(20.0, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonColorProperty =
            DependencyProperty.Register(
                nameof(NeonColor),
                typeof(Media.Color),
                typeof(CheckBoxCustom),
                new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

        #endregion

        #region Propriétés

        public CornerRadius CornerRadius
        {
            get => (CornerRadius)GetValue(CornerRadiusProperty);
            set => SetValue(CornerRadiusProperty, value);
        }

        public Brush BorderHover
        {
            get => (Brush)GetValue(BorderHoverProperty);
            set => SetValue(BorderHoverProperty, value);
        }

        public Brush CheckColor
        {
            get => (Brush)GetValue(CheckColorProperty);
            set => SetValue(CheckColorProperty, value);
        }

        public double BoxSize
        {
            get => (double)GetValue(BoxSizeProperty);
            set => SetValue(BoxSizeProperty, value);
        }

        public double BoxSpacing
        {
            get => (double)GetValue(BoxSpacingProperty);
            set => SetValue(BoxSpacingProperty, value);
        }

        public bool Neon
        {
            get => (bool)GetValue(NeonProperty);
            set => SetValue(NeonProperty, value);
        }

        public Media.Color NeonColor
        {
            get => (Media.Color)GetValue(NeonColorProperty);
            set => SetValue(NeonColorProperty, value);
        }

        public double NeonRadius
        {
            get => (double)GetValue(NeonRadiusProperty);
            set => SetValue(NeonRadiusProperty, value);
        }

        #endregion

        #region Constructeur

        public CheckBoxCustom()
        {
            Template = BuildTemplate();
            // Texte noir par défaut : le libellé héritait la couleur de la
            // fenêtre (claire dans une fenêtre sombre) et devenait illisible
            // sur fond blanc. Posé avec SetValue (valeur locale) :
            // SetCurrentValue perd contre l'héritage. Un attribut en XAML
            // reprend le dessus (posé après) ; un Setter de Style, non.
            SetValue(ForegroundProperty, Media.Brushes.Black);
            RefreshNeon();
        }

        #endregion

        #region Callbacks

        private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is CheckBoxCustom chk)
            {
                chk.RefreshNeon();
            }
        }

        // Note : contrairement à l'ancienne version, CheckColor et BorderHover
        // n'ont plus besoin de reconstruire le template à chaque changement :
        // ce sont maintenant des bindings dynamiques (voir BuildTemplate).

        #endregion

        #region Néon (lueur sur la case, libellé net)

        // La lueur est appliquée sur la case ("checkBoxBorder"), pas sur le contrôle
        // entier : le libellé à côté reste net et lisible.
        private Border _glowBox;

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            _glowBox = Template.FindName("checkBoxBorder", this) as Border;
            RefreshNeon();
        }

        private void RefreshNeon()
        {
            if (_glowBox != null)
            {
                NeonHelper.ApplyEffect(_glowBox, Neon, NeonColor, NeonRadius);
                Effect = null;
            }
            else
            {
                NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
            }
        }

        #endregion

        #region Template

        private Controls.ControlTemplate BuildTemplate()
        {
            FrameworkElementFactory panel = new(typeof(Controls.StackPanel));

            panel.SetValue(Controls.StackPanel.OrientationProperty, Controls.Orientation.Horizontal);
            panel.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

            FrameworkElementFactory border = new(typeof(Controls.Border));
            border.Name = "checkBoxBorder";

            // Taille de la case pilotée par BoxSize (binding dynamique)
            border.SetBinding(
                Controls.Border.WidthProperty,
                new WPF.Data.Binding(nameof(BoxSize))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            border.SetBinding(
                Controls.Border.HeightProperty,
                new WPF.Data.Binding(nameof(BoxSize))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });

            border.SetBinding(
                Controls.Border.BackgroundProperty,
                new WPF.Data.Binding(nameof(Background))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });

            border.SetBinding(
                Controls.Border.BorderBrushProperty,
                new WPF.Data.Binding(nameof(BorderBrush))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });

            border.SetBinding(
                Controls.Border.BorderThicknessProperty,
                new WPF.Data.Binding(nameof(BorderThickness))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });

            border.SetBinding(
                Controls.Border.CornerRadiusProperty,
                new WPF.Data.Binding(nameof(CornerRadius))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });

            // Crochet : binding dynamique sur CheckColor (pas de snapshot),
            // et pas de taille fixe -> il grandit avec BoxSize (Stretch Uniform).
            FrameworkElementFactory path = new(typeof(WPF.Shapes.Path));
            path.Name = "optionMark";

            path.SetValue(
                WPF.Shapes.Path.DataProperty,
                Geometry.Parse(
                    "F1 M 9.97498,1.22334L 4.6983,9.09834L 4.52164,9.09834L 0,5.19331L 1.27664,3.52165L 4.255,6.08833L 8.33331,1.52588e-005L 9.97498,1.22334 Z"));

            path.SetBinding(
                WPF.Shapes.Shape.FillProperty,
                new WPF.Data.Binding(nameof(CheckColor))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });

            path.SetValue(FrameworkElement.MarginProperty, new Thickness(2));
            path.SetValue(WPF.Shapes.Shape.StretchProperty, Stretch.Uniform);
            path.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
            path.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            path.SetValue(UIElement.OpacityProperty, 0.0);

            border.AppendChild(path);

            FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));

            presenter.SetBinding(
                Controls.ContentPresenter.ContentProperty,
                new WPF.Data.Binding(nameof(Content))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });

            // Espacement case/libellé piloté par BoxSpacing (via converter)
            presenter.SetBinding(
                FrameworkElement.MarginProperty,
                new WPF.Data.Binding(nameof(BoxSpacing))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent),
                    Converter = new DoubleToLeftMarginConverter()
                });

            presenter.SetValue(
                Controls.ContentPresenter.VerticalAlignmentProperty,
                VerticalAlignment.Center);

            panel.AppendChild(border);
            panel.AppendChild(presenter);

            Controls.ControlTemplate template = new(typeof(CheckBoxCustom));
            template.VisualTree = panel;

            // Coché : affiche le crochet.
            // (Le fond reste celui de Background, déjà implémenté par défaut sur CheckBox.)
            Trigger checkedTrigger = new()
            {
                Property = ToggleButton.IsCheckedProperty,
                Value = true
            };
            checkedTrigger.Setters.Add(new Setter
            {
                Property = UIElement.OpacityProperty,
                Value = 1.0,
                TargetName = "optionMark"
            });
            template.Triggers.Add(checkedTrigger);

            // Survol : bordure BorderHover (binding dynamique, pas de snapshot)
            Trigger mouseTrigger = new()
            {
                Property = UIElement.IsMouseOverProperty,
                Value = true
            };
            mouseTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BorderBrushProperty,
                TargetName = "checkBoxBorder",
                Value = new WPF.Data.Binding(nameof(BorderHover))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                }
            });
            template.Triggers.Add(mouseTrigger);

            return template;
        }

        #endregion
    }

    #endregion

    #region ToggleSwitchCustom

    /// <summary>
    /// Interrupteur on/off style mobile.
    /// Hérite de CheckBox : IsChecked, Checked/Unchecked, bindings TwoWay
    /// et clavier (Espace) fonctionnent sans aucun code supplémentaire.
    /// </summary>
    public class ToggleSwitchCustom : Controls.CheckBox
    {
        #region Dependency Properties

        /// <summary>
        /// Couleur de la piste quand l'interrupteur est ON.
        /// </summary>
        public static readonly DependencyProperty OnBrushProperty =
            DependencyProperty.Register(
                nameof(OnBrush),
                typeof(Brush),
                typeof(ToggleSwitchCustom),
                new PropertyMetadata(new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#FF00D1FF")), OnVisualChanged));

        /// <summary>
        /// Couleur de la piste quand l'interrupteur est OFF.
        /// </summary>
        public static readonly DependencyProperty OffBrushProperty =
            DependencyProperty.Register(
                nameof(OffBrush),
                typeof(Brush),
                typeof(ToggleSwitchCustom),
                new PropertyMetadata(new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#FF555555")), OnVisualChanged));

        /// <summary>
        /// Couleur de la pastille mobile.
        /// </summary>
        public static readonly DependencyProperty ThumbBrushProperty =
            DependencyProperty.Register(
                nameof(ThumbBrush),
                typeof(Brush),
                typeof(ToggleSwitchCustom),
                new PropertyMetadata(Media.Brushes.White, OnVisualChanged));

        /// <summary>
        /// Image de la piste quand l'interrupteur est ON (ex. : ciel de
        /// nuit). null (défaut) = la couleur OnBrush. Une image remplace
        /// la couleur pour cet état (découpée par la forme pilule).
        /// </summary>
        public static readonly DependencyProperty OnTrackImageProperty =
            DependencyProperty.Register(
                nameof(OnTrackImage),
                typeof(Media.ImageSource),
                typeof(ToggleSwitchCustom),
                new PropertyMetadata(null, OnVisualChanged));

        public Media.ImageSource? OnTrackImage
        {
            get => (Media.ImageSource?)GetValue(OnTrackImageProperty);
            set => SetValue(OnTrackImageProperty, value);
        }

        /// <summary>
        /// Image de la piste quand l'interrupteur est OFF (ex. : ciel de
        /// jour). null (défaut) = la couleur OffBrush.
        /// </summary>
        public static readonly DependencyProperty OffTrackImageProperty =
            DependencyProperty.Register(
                nameof(OffTrackImage),
                typeof(Media.ImageSource),
                typeof(ToggleSwitchCustom),
                new PropertyMetadata(null, OnVisualChanged));

        public Media.ImageSource? OffTrackImage
        {
            get => (Media.ImageSource?)GetValue(OffTrackImageProperty);
            set => SetValue(OffTrackImageProperty, value);
        }

        /// <summary>
        /// Image de la pastille quand l'interrupteur est ON (ex. : lune).
        /// null (défaut) = la couleur ThumbBrush. Une image remplace la
        /// couleur pour cet état (découpée en cercle par la pastille).
        /// </summary>
        public static readonly DependencyProperty OnThumbImageProperty =
            DependencyProperty.Register(
                nameof(OnThumbImage),
                typeof(Media.ImageSource),
                typeof(ToggleSwitchCustom),
                new PropertyMetadata(null, OnVisualChanged));

        public Media.ImageSource? OnThumbImage
        {
            get => (Media.ImageSource?)GetValue(OnThumbImageProperty);
            set => SetValue(OnThumbImageProperty, value);
        }

        /// <summary>
        /// Image de la pastille quand l'interrupteur est OFF (ex. : soleil).
        /// null (défaut) = la couleur ThumbBrush.
        /// </summary>
        public static readonly DependencyProperty OffThumbImageProperty =
            DependencyProperty.Register(
                nameof(OffThumbImage),
                typeof(Media.ImageSource),
                typeof(ToggleSwitchCustom),
                new PropertyMetadata(null, OnVisualChanged));

        public Media.ImageSource? OffThumbImage
        {
            get => (Media.ImageSource?)GetValue(OffThumbImageProperty);
            set => SetValue(OffThumbImageProperty, value);
        }

        private static void OnVisualChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ToggleSwitchCustom control) control.RefreshTrackAndThumb();
        }

        /// <summary>
        /// Texte affiché à droite de l'interrupteur quand il est ON (ex. :
        /// "Oui", "Activé"). null (défaut) = pas de texte : c'est Content
        /// qui s'affiche (comportement actuel).
        /// </summary>
        public static readonly DependencyProperty OnContentProperty =
            DependencyProperty.Register(
                nameof(OnContent),
                typeof(object),
                typeof(ToggleSwitchCustom),
                new PropertyMetadata(null, OnContentChanged));

        public object? OnContent
        {
            get => GetValue(OnContentProperty);
            set => SetValue(OnContentProperty, value);
        }

        /// <summary>
        /// Texte affiché à droite de l'interrupteur quand il est OFF (ex. :
        /// "Non", "Désactivé"). null (défaut) = pas de texte : c'est Content
        /// qui s'affiche.
        /// </summary>
        public static readonly DependencyProperty OffContentProperty =
            DependencyProperty.Register(
                nameof(OffContent),
                typeof(object),
                typeof(ToggleSwitchCustom),
                new PropertyMetadata(null, OnContentChanged));

        public object? OffContent
        {
            get => GetValue(OffContentProperty);
            set => SetValue(OffContentProperty, value);
        }

        private static void OnContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ToggleSwitchCustom control) control.RefreshContent();
        }

        public static readonly DependencyProperty NeonProperty =
            DependencyProperty.Register(
                nameof(Neon),
                typeof(bool),
                typeof(ToggleSwitchCustom),
                new PropertyMetadata(false, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonRadiusProperty =
            DependencyProperty.Register(
                nameof(NeonRadius),
                typeof(double),
                typeof(ToggleSwitchCustom),
                new PropertyMetadata(20.0, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonColorProperty =
            DependencyProperty.Register(
                nameof(NeonColor),
                typeof(Media.Color),
                typeof(ToggleSwitchCustom),
                new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

        #endregion

        #region Propriétés

        public Brush OnBrush
        {
            get => (Brush)GetValue(OnBrushProperty);
            set => SetValue(OnBrushProperty, value);
        }

        public Brush OffBrush
        {
            get => (Brush)GetValue(OffBrushProperty);
            set => SetValue(OffBrushProperty, value);
        }

        public Brush ThumbBrush
        {
            get => (Brush)GetValue(ThumbBrushProperty);
            set => SetValue(ThumbBrushProperty, value);
        }

        public bool Neon
        {
            get => (bool)GetValue(NeonProperty);
            set => SetValue(NeonProperty, value);
        }

        public Media.Color NeonColor
        {
            get => (Media.Color)GetValue(NeonColorProperty);
            set => SetValue(NeonColorProperty, value);
        }

        public double NeonRadius
        {
            get => (double)GetValue(NeonRadiusProperty);
            set => SetValue(NeonRadiusProperty, value);
        }

        #endregion

        #region Constructeur

        public ToggleSwitchCustom()
        {
            Template = BuildTemplate();
            // Texte noir par défaut (même raison que CheckBoxCustom :
            // SetValue, pas SetCurrentValue — l'héritage l'écrase).
            SetValue(ForegroundProperty, Media.Brushes.Black);
            RefreshNeon();
        }

        #endregion

        #region Callbacks

        private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ToggleSwitchCustom toggle)
            {
                toggle.RefreshNeon();
            }
        }

        #endregion

        #region Néon (lueur sur la piste, libellé net)

        // La lueur est appliquée sur la piste ("switchTrack"), pas sur le contrôle
        // entier : le libellé à côté reste net et lisible.
        private Border _glowTrack;
        private Border _thumb;
        private ContentPresenter? _contentPresenter;

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            _glowTrack = Template.FindName("switchTrack", this) as Border;
            _thumb = Template.FindName("switchThumb", this) as Border;
            _contentPresenter = Template.FindName("contentPresenter", this) as ContentPresenter;
            RefreshNeon();
            RefreshContent();

            // FIX (2026-11-05) : position initiale de la pastille.
            // Les EnterActions/ExitActions du trigger ne se déclenchent que sur
            // une TRANSITION de IsChecked, pas au chargement quand IsChecked
            // vaut déjà True : les setters du trigger, eux, s'appliquent dès
            // le départ (piste cyan), mais l'animation de glisse ne part pas.
            // Résultat sans ce fix : dans la Vitrine, les 3 toggles avec
            // IsChecked="True" affichent une piste cyan avec la pastille
            // restée à gauche — incohérent, et ça ne se répare qu'au premier
            // clic (décoche puis recoche). On place donc la pastille ici,
            // sans animation (c'est l'état initial, pas un mouvement) ; les
            // clics suivants passent toujours par les animations du trigger.
            if (_thumb != null)
            {
                _thumb.Margin = IsChecked == true
                    ? new Thickness(23, 0, 0, 0)
                    : new Thickness(3, 0, 0, 0);
            }
            RefreshTrackAndThumb();
        }

        private void RefreshNeon()
        {
            if (_glowTrack != null)
            {
                NeonHelper.ApplyEffect(_glowTrack, Neon, NeonColor, NeonRadius);
                Effect = null;
            }
            else
            {
                NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
            }
        }

        // Piste + pastille : l'image (si elle est définie pour cet état)
        // remplace la couleur ; sinon c'est la couleur. L'ImageBrush est
        // en UniformToFill (remplit, rogne ce qui dépasse) et le
        // CornerRadius de la piste / pastille découpe l'image à la forme
        // (pilule / cercle). Appelé au chargement, à chaque changement
        // d'état et quand une couleur ou une image change.
        private void RefreshTrackAndThumb()
        {
            if (_glowTrack != null)
            {
                if (IsChecked == true)
                {
                    _glowTrack.Background = OnTrackImage != null
                        ? new ImageBrush(OnTrackImage) { Stretch = Stretch.UniformToFill }
                        : OnBrush;
                }
                else
                {
                    _glowTrack.Background = OffTrackImage != null
                        ? new ImageBrush(OffTrackImage) { Stretch = Stretch.UniformToFill }
                        : OffBrush;
                }
            }
            if (_thumb != null)
            {
                if (IsChecked == true)
                {
                    _thumb.Background = OnThumbImage != null
                        ? new ImageBrush(OnThumbImage) { Stretch = Stretch.UniformToFill }
                        : ThumbBrush;
                }
                else
                {
                    _thumb.Background = OffThumbImage != null
                        ? new ImageBrush(OffThumbImage) { Stretch = Stretch.UniformToFill }
                        : ThumbBrush;
                }
            }
        }

        protected override void OnChecked(RoutedEventArgs e)
        {
            base.OnChecked(e);
            RefreshTrackAndThumb();
            RefreshContent();
        }

        protected override void OnUnchecked(RoutedEventArgs e)
        {
            base.OnUnchecked(e);
            RefreshTrackAndThumb();
            RefreshContent();
        }

        // Libellé à droite : OnContent quand c'est ON, OffContent quand
        // c'est OFF, et Content quand le texte de l'état est null (c'est
        // le comportement actuel). Le contenu est posé en code (pas de
        // binding) pour pouvoir basculer selon l'état.
        private void RefreshContent()
        {
            if (_contentPresenter == null) return;
            _contentPresenter.Content = IsChecked == true
                ? (OnContent ?? Content)
                : (OffContent ?? Content);
        }

        #endregion

        #region Template

        private Controls.ControlTemplate BuildTemplate()
        {
            FrameworkElementFactory panel = new(typeof(Controls.StackPanel));
            panel.SetValue(Controls.StackPanel.OrientationProperty, Controls.Orientation.Horizontal);
            panel.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

            // Piste (46x26, forme pilule)
            FrameworkElementFactory track = new(typeof(Controls.Border));
            track.Name = "switchTrack";
            track.SetValue(Controls.Border.WidthProperty, 46.0);
            track.SetValue(Controls.Border.HeightProperty, 26.0);
            track.SetValue(Controls.Border.CornerRadiusProperty, new CornerRadius(13));
            // Le fond de la piste est posé en code (RefreshTrackAndThumb) :
            // couleur ou image selon l'état. Pas de binding ici, sinon il
            // écraserait la mise à jour en code.

            // Pastille mobile (20px, centrée verticalement, à gauche par défaut)
            FrameworkElementFactory thumb = new(typeof(Controls.Border));
            thumb.Name = "switchThumb";
            thumb.SetValue(Controls.Border.WidthProperty, 20.0);
            thumb.SetValue(Controls.Border.HeightProperty, 20.0);
            thumb.SetValue(Controls.Border.CornerRadiusProperty, new CornerRadius(10));
            // Le fond de la pastille est posé en code (RefreshTrackAndThumb),
            // comme celui de la piste.
            thumb.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Left);
            thumb.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            thumb.SetValue(FrameworkElement.MarginProperty, new Thickness(3, 0, 0, 0));

            track.AppendChild(thumb);

            // Libellé optionnel à droite : le contenu est posé en code
            // (RefreshContent : OnContent / OffContent / Content selon l'état).
            FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
            presenter.Name = "contentPresenter";
            presenter.SetValue(FrameworkElement.MarginProperty, new Thickness(8, 0, 0, 0));
            presenter.SetValue(Controls.ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);

            panel.AppendChild(track);
            panel.AppendChild(presenter);

            Controls.ControlTemplate template = new(typeof(ToggleSwitchCustom));
            template.VisualTree = panel;

            // ON : la pastille GLISSE vers la droite (mini animation de
            // 150 ms au lieu de se téléporter). La couleur / l'image de la
            // piste et de la pastille sont posées en code
            // (RefreshTrackAndThumb, appelé par OnChecked/OnUnchecked) :
            // le trigger ne gère plus que le mouvement. Les triggers se
            // désactivent seuls quand IsChecked=false -> retour à l'état OFF.
            Trigger onTrigger = new()
            {
                Property = ToggleButton.IsCheckedProperty,
                Value = true
            };

            // Glisse vers la droite : marge gauche 3 -> 23 (46 piste - 20 pastille - 3 marge).
            // Sans "From" : l'animation part de la valeur actuelle, donc ça marche
            // dans tous les cas (clic, binding, état initial).
            Storyboard slideOn = new();
            ThicknessAnimation animOn = new()
            {
                To = new Thickness(23, 0, 0, 0),
                Duration = new Duration(TimeSpan.FromMilliseconds(150))
            };
            Storyboard.SetTargetName(animOn, "switchThumb");
            Storyboard.SetTargetProperty(animOn, new PropertyPath(FrameworkElement.MarginProperty));
            slideOn.Children.Add(animOn);
            onTrigger.EnterActions.Add(new BeginStoryboard { Storyboard = slideOn });

            // Retour vers la gauche quand on décoche
            Storyboard slideOff = new();
            ThicknessAnimation animOff = new()
            {
                To = new Thickness(3, 0, 0, 0),
                Duration = new Duration(TimeSpan.FromMilliseconds(150))
            };
            Storyboard.SetTargetName(animOff, "switchThumb");
            Storyboard.SetTargetProperty(animOff, new PropertyPath(FrameworkElement.MarginProperty));
            slideOff.Children.Add(animOff);
            onTrigger.ExitActions.Add(new BeginStoryboard { Storyboard = slideOff });

            template.Triggers.Add(onTrigger);

            return template;
        }

        #endregion
    }

    #endregion

    #region CardCustom

    /// <summary>
    /// Panneau "carte" : conteneur arrondi avec titre optionnel.
    /// Utile pour structurer des sections (ex: panneau d'options).
    /// Néon disponible comme sur les autres contrôles.
    /// </summary>
    public class CardCustom : ContentControl
    {
        #region Dependency Properties

        public static readonly DependencyProperty CornerRadiusProperty =
            DependencyProperty.Register(
                nameof(CornerRadius),
                typeof(CornerRadius),
                typeof(CardCustom),
                new PropertyMetadata(new CornerRadius(0)));

        /// <summary>
        /// Lueur autour de la carte. Défaut : false (pas de lueur).
        /// </summary>
        /// <summary>
        /// Couleur du bandeau derrière le titre (ex. : une couleur vive
        /// pour un en-tête). null par défaut (pas de bandeau : le titre est
        /// sur le fond de la carte, comportement actuel).
        /// </summary>
        public static readonly DependencyProperty HeaderBackgroundProperty =
            DependencyProperty.Register(
                nameof(HeaderBackground),
                typeof(Brush),
                typeof(CardCustom),
                new PropertyMetadata(null));

        public Brush? HeaderBackground
        {
            get => (Brush?)GetValue(HeaderBackgroundProperty);
            set => SetValue(HeaderBackgroundProperty, value);
        }

        public static readonly DependencyProperty NeonProperty =
            DependencyProperty.Register(
                nameof(Neon),
                typeof(bool),
                typeof(CardCustom),
                new PropertyMetadata(false, OnNeonPropertyChanged));

        /// <summary>
        /// Portée de la lueur (flou, en px). Défaut : 20.
        /// </summary>
        public static readonly DependencyProperty NeonRadiusProperty =
            DependencyProperty.Register(
                nameof(NeonRadius),
                typeof(double),
                typeof(CardCustom),
                new PropertyMetadata(20.0, OnNeonPropertyChanged));

        /// <summary>
        /// Couleur de la lueur. Défaut : Cyan.
        /// </summary>
        public static readonly DependencyProperty NeonColorProperty =
            DependencyProperty.Register(
                nameof(NeonColor),
                typeof(Media.Color),
                typeof(CardCustom),
                new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

        public bool Neon
        {
            get => (bool)GetValue(NeonProperty);
            set => SetValue(NeonProperty, value);
        }

        public double NeonRadius
        {
            get => (double)GetValue(NeonRadiusProperty);
            set => SetValue(NeonRadiusProperty, value);
        }

        public Media.Color NeonColor
        {
            get => (Media.Color)GetValue(NeonColorProperty);
            set => SetValue(NeonColorProperty, value);
        }

        private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is CardCustom card)
            {
                card.RefreshNeon();
            }
        }

        /// <summary>
        /// Titre affiché en haut de la carte. Vide = pas de titre.
        /// </summary>
        public static readonly DependencyProperty TitleProperty =
            DependencyProperty.Register(
                nameof(Title),
                typeof(string),
                typeof(CardCustom),
                new PropertyMetadata(string.Empty));

        public static readonly DependencyProperty TitleForegroundProperty =
            DependencyProperty.Register(
                nameof(TitleForeground),
                typeof(Brush),
                typeof(CardCustom),
                new PropertyMetadata(Media.Brushes.Black));

        public static readonly DependencyProperty TitleFontSizeProperty =
            DependencyProperty.Register(
                nameof(TitleFontSize),
                typeof(double),
                typeof(CardCustom),
                new PropertyMetadata(14.0));

        /// <summary>
        /// Graisse du titre. Défaut : SemiBold.
        /// </summary>
        public static readonly DependencyProperty TitleFontWeightProperty =
            DependencyProperty.Register(
                nameof(TitleFontWeight),
                typeof(FontWeight),
                typeof(CardCustom),
                new PropertyMetadata(FontWeights.SemiBold));

        #endregion

        #region Propriétés

        public CornerRadius CornerRadius
        {
            get => (CornerRadius)GetValue(CornerRadiusProperty);
            set => SetValue(CornerRadiusProperty, value);
        }

        public string Title
        {
            get => (string)GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        public Brush TitleForeground
        {
            get => (Brush)GetValue(TitleForegroundProperty);
            set => SetValue(TitleForegroundProperty, value);
        }

        public double TitleFontSize
        {
            get => (double)GetValue(TitleFontSizeProperty);
            set => SetValue(TitleFontSizeProperty, value);
        }

        public FontWeight TitleFontWeight
        {
            get => (FontWeight)GetValue(TitleFontWeightProperty);
            set => SetValue(TitleFontWeightProperty, value);
        }

        #endregion

        #region Constructeur

        public CardCustom()
        {
            Template = BuildTemplate();
            // Fond blanc + texte noir par défaut : sans ça, la carte était
            // transparente (elle prenait la couleur du fond derrière) et son
            // contenu héritait la couleur claire de la fenêtre — illisible
            // sur fond blanc. Posés avec SetCurrentValue : un Style ou une
            // valeur en XAML reprend le dessus normalement.
            SetCurrentValue(BackgroundProperty, Media.Brushes.White);
            SetValue(ForegroundProperty, Media.Brushes.Black);
            RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
        }

        #endregion

        #region Néon (lueur derrière le contenu)

        // La lueur est appliquée sur le Border interne ("glowBorder"), PAS sur le
        // contrôle entier : le titre et le contenu restent nets (sinon ClearType
        // désactivé + flou).
        private Border? _glowBorder;

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            _glowBorder = Template.FindName("glowBorder", this) as Border;
            RefreshNeon();
        }

        private void RefreshNeon()
        {
            if (_glowBorder != null)
            {
                NeonHelper.ApplyEffect(_glowBorder, Neon, NeonColor, NeonRadius);
                Effect = null; // pas de double lueur : elle est sur la couche interne
            }
            else
            {
                // Template pas encore appliqué (constructeur) : fallback temporaire
                NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
            }
        }

        #endregion

        #region Template

        private Controls.ControlTemplate BuildTemplate()
        {
            FrameworkElementFactory grid = new(typeof(Controls.Grid));

            FrameworkElementFactory border = new(typeof(Controls.Border));
            border.Name = "glowBorder";

            border.SetBinding(
                Controls.Border.BackgroundProperty,
                new WPF.Data.Binding(nameof(Background))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            border.SetBinding(
                Controls.Border.BorderBrushProperty,
                new WPF.Data.Binding(nameof(BorderBrush))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            border.SetBinding(
                Controls.Border.BorderThicknessProperty,
                new WPF.Data.Binding(nameof(BorderThickness))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            border.SetBinding(
                Controls.Border.CornerRadiusProperty,
                new WPF.Data.Binding(nameof(CornerRadius))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            FrameworkElementFactory panel = new(typeof(Controls.StackPanel));
            // Même retrait que l'ancien Padding (12) du Border : le contenu
            // ne touche pas les bords, mais le Border reste la couche de
            // fond (c'est elle qui porte le néon, pas le contenu).
            panel.SetValue(FrameworkElement.MarginProperty, new Thickness(12));

            // Bandeau derrière le titre : sa couleur est HeaderBackground
            // (null = transparent, invisible). Le titre est dedans.
            FrameworkElementFactory headerBand = new(typeof(Controls.Border));
            headerBand.Name = "headerBand";
            headerBand.SetBinding(
                Controls.Border.BackgroundProperty,
                new WPF.Data.Binding(nameof(HeaderBackground))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            // Le bandeau suit les coins arrondis de la carte : même rayon,
            // sinon un bandeau carré dépasse d'une carte arrondie.
            headerBand.SetBinding(
                Controls.Border.CornerRadiusProperty,
                new WPF.Data.Binding(nameof(CornerRadius))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            headerBand.SetValue(Controls.Border.PaddingProperty, new Thickness(0, 6, 0, 6));
            headerBand.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 0, 8));

            FrameworkElementFactory title = new(typeof(Controls.TextBlock));
            title.Name = "cardTitle";
            title.SetBinding(
                Controls.TextBlock.TextProperty,
                new WPF.Data.Binding(nameof(Title))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            title.SetBinding(
                Controls.TextBlock.ForegroundProperty,
                new WPF.Data.Binding(nameof(TitleForeground))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            title.SetBinding(
                Controls.TextBlock.FontSizeProperty,
                new WPF.Data.Binding(nameof(TitleFontSize))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            title.SetBinding(
                Controls.TextBlock.FontWeightProperty,
                new WPF.Data.Binding(nameof(TitleFontWeight))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            title.SetValue(FrameworkElement.MarginProperty, new Thickness(0));

            FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
            presenter.SetBinding(
                Controls.ContentPresenter.ContentProperty,
                new WPF.Data.Binding(nameof(Content))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });

            headerBand.AppendChild(title);
            panel.AppendChild(headerBand);
            panel.AppendChild(presenter);
            grid.AppendChild(border);
            grid.AppendChild(panel);

            Controls.ControlTemplate template = new(typeof(CardCustom));
            template.VisualTree = grid;

            // Pas de titre -> on cache la zone de titre
            Trigger noTitleTrigger = new()
            {
                Property = TitleProperty,
                Value = string.Empty
            };
            noTitleTrigger.Setters.Add(new Setter
            {
                Property = UIElement.VisibilityProperty,
                Value = Visibility.Collapsed,
                TargetName = "cardTitle"
            });
            template.Triggers.Add(noTitleTrigger);

            return template;
        }

        #endregion
    }

    #endregion

    #region SliderCustom

    /// <summary>
    /// Slider custom : glisser de la pastille, clic sur la piste pour sauter,
    /// flèches du clavier. Value/Minimum/Maximum/Ticks hérités de Slider.
    /// Le template est reconstruit si Orientation change.
    /// </summary>
    public class SliderCustom : Slider
    {
        #region Dependency Properties

        /// <summary>
        /// Couleur de la piste.
        /// </summary>
        public static readonly DependencyProperty TrackBrushProperty =
            DependencyProperty.Register(
                nameof(TrackBrush),
                typeof(Brush),
                typeof(SliderCustom),
                new PropertyMetadata(new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#FF555555"))));

        /// <summary>
        /// Couleur de la pastille.
        /// </summary>
        public static readonly DependencyProperty ThumbBrushProperty =
            DependencyProperty.Register(
                nameof(ThumbBrush),
                typeof(Brush),
                typeof(SliderCustom),
                new PropertyMetadata(new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#FF00D1FF"))));

        /// <summary>
        /// Diamètre (en px) de la pastille.
        /// </summary>
        public static readonly DependencyProperty ThumbSizeProperty =
            DependencyProperty.Register(
                nameof(ThumbSize),
                typeof(double),
                typeof(SliderCustom),
                new PropertyMetadata(18.0));

        /// <summary>
        /// Épaisseur (en px) de la piste.
        /// </summary>
        public static readonly DependencyProperty TrackHeightProperty =
            DependencyProperty.Register(
                nameof(TrackHeight),
                typeof(double),
                typeof(SliderCustom),
                new PropertyMetadata(6.0));

        /// <summary>
        /// Forme de la piste : 0 = rectangle aux coins vifs,
        /// petite valeur = coins légèrement arrondis,
        /// grande valeur = pilule (défaut).
        /// </summary>
        public static readonly DependencyProperty TrackCornerRadiusProperty =
            DependencyProperty.Register(
                nameof(TrackCornerRadius),
                typeof(CornerRadius),
                typeof(SliderCustom),
                new PropertyMetadata(new CornerRadius(1000)));

        /// <summary>
        /// Forme de la pastille : 0 = carré, grande valeur = rond (défaut).
        /// </summary>
        public static readonly DependencyProperty ThumbCornerRadiusProperty =
            DependencyProperty.Register(
                nameof(ThumbCornerRadius),
                typeof(CornerRadius),
                typeof(SliderCustom),
                new PropertyMetadata(new CornerRadius(1000)));

        public static readonly DependencyProperty NeonProperty =
            DependencyProperty.Register(
                nameof(Neon),
                typeof(bool),
                typeof(SliderCustom),
                new PropertyMetadata(false, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonRadiusProperty =
            DependencyProperty.Register(
                nameof(NeonRadius),
                typeof(double),
                typeof(SliderCustom),
                new PropertyMetadata(20.0, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonColorProperty =
            DependencyProperty.Register(
                nameof(NeonColor),
                typeof(Media.Color),
                typeof(SliderCustom),
                new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

        /// <summary>
        /// Affiche une bulle avec la valeur pendant qu'on glisse la
        /// pastille. Faux par défaut (pas de bulle).
        /// </summary>
        public static readonly DependencyProperty ValueTooltipProperty =
            DependencyProperty.Register(
                nameof(ValueTooltip),
                typeof(bool),
                typeof(SliderCustom),
                new PropertyMetadata(false));

        /// <summary>
        /// Format de la valeur dans la bulle (ex. : "0.0", "0 %").
        /// Null par défaut : la valeur telle quelle (ex. : "42").
        /// Un format invalide est ignoré (la valeur telle quelle est
        /// affichée).
        /// </summary>
        public static readonly DependencyProperty ValueTooltipFormatProperty =
            DependencyProperty.Register(
                nameof(ValueTooltipFormat),
                typeof(string),
                typeof(SliderCustom),
                new PropertyMetadata(null));

        /// <summary>
        /// Fond de la bulle de valeur. Défaut : gris très sombre #FF333333.
        /// </summary>
        public static readonly DependencyProperty ValueTooltipBackgroundProperty =
            DependencyProperty.Register(
                nameof(ValueTooltipBackground),
                typeof(Brush),
                typeof(SliderCustom),
                new PropertyMetadata(new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#FF333333"))));

        /// <summary>
        /// Couleur du texte de la bulle de valeur. Défaut : blanc.
        /// </summary>
        public static readonly DependencyProperty ValueTooltipForegroundProperty =
            DependencyProperty.Register(
                nameof(ValueTooltipForeground),
                typeof(Brush),
                typeof(SliderCustom),
                new PropertyMetadata(Media.Brushes.White));

        #endregion

        #region Propriétés

        public Brush TrackBrush
        {
            get => (Brush)GetValue(TrackBrushProperty);
            set => SetValue(TrackBrushProperty, value);
        }

        public Brush ThumbBrush
        {
            get => (Brush)GetValue(ThumbBrushProperty);
            set => SetValue(ThumbBrushProperty, value);
        }

        public double ThumbSize
        {
            get => (double)GetValue(ThumbSizeProperty);
            set => SetValue(ThumbSizeProperty, value);
        }

        public double TrackHeight
        {
            get => (double)GetValue(TrackHeightProperty);
            set => SetValue(TrackHeightProperty, value);
        }

        public CornerRadius TrackCornerRadius
        {
            get => (CornerRadius)GetValue(TrackCornerRadiusProperty);
            set => SetValue(TrackCornerRadiusProperty, value);
        }

        public CornerRadius ThumbCornerRadius
        {
            get => (CornerRadius)GetValue(ThumbCornerRadiusProperty);
            set => SetValue(ThumbCornerRadiusProperty, value);
        }

        public bool Neon
        {
            get => (bool)GetValue(NeonProperty);
            set => SetValue(NeonProperty, value);
        }

        public Media.Color NeonColor
        {
            get => (Media.Color)GetValue(NeonColorProperty);
            set => SetValue(NeonColorProperty, value);
        }

        public double NeonRadius
        {
            get => (double)GetValue(NeonRadiusProperty);
            set => SetValue(NeonRadiusProperty, value);
        }

        public bool ValueTooltip
        {
            get => (bool)GetValue(ValueTooltipProperty);
            set => SetValue(ValueTooltipProperty, value);
        }

        public string? ValueTooltipFormat
        {
            get => (string?)GetValue(ValueTooltipFormatProperty);
            set => SetValue(ValueTooltipFormatProperty, value);
        }

        public Brush ValueTooltipBackground
        {
            get => (Brush)GetValue(ValueTooltipBackgroundProperty);
            set => SetValue(ValueTooltipBackgroundProperty, value);
        }

        public Brush ValueTooltipForeground
        {
            get => (Brush)GetValue(ValueTooltipForegroundProperty);
            set => SetValue(ValueTooltipForegroundProperty, value);
        }

        #endregion

        #region Champs

        private Border _track;
        private Thumb _thumb;
        private Grid _grid;

        #endregion

        #region Constructeur

        public SliderCustom()
        {
            Template = BuildTemplate();
            // Texte noir par défaut (cohérence avec les autres contrôles :
            // SetValue, pas SetCurrentValue — l'héritage l'écrase).
            SetValue(ForegroundProperty, Media.Brushes.Black);
            NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
        }

        #endregion

        #region Callbacks

        private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is SliderCustom slider)
            {
                NeonHelper.ApplyEffect(slider, slider.Neon, slider.NeonColor, slider.NeonRadius);
            }
        }

        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);

            // Le layout dépend de l'orientation : on reconstruit le template.
            // (Changement rare, aucun impact en utilisation normale.)
            if (e.Property == OrientationProperty)
            {
                Template = BuildTemplate();
            }

            // ThumbSize influence la course de la pastille : on la repositionne
            // (sinon elle reste décalée jusqu'au prochain changement de valeur).
            if (e.Property == ThumbSizeProperty)
            {
                PositionThumb();
            }
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            // On se désabonne d'abord (sécurité si le template est réappliqué)
            if (_thumb != null)
            {
                _thumb.DragDelta -= Thumb_DragDelta;
                _thumb.DragStarted -= Thumb_DragStarted;
                _thumb.DragCompleted -= Thumb_DragCompleted;
            }
            if (_grid != null) _grid.MouseLeftButtonDown -= Track_MouseDown;

            _track = Template.FindName("trackBorder", this) as Border;
            _thumb = Template.FindName("sliderThumb", this) as Thumb;
            // (Repli : si FindName ne retrouvait pas la grille racine,
            // on la prend comme premier enfant visuel — c'est elle.)
            _grid = Template.FindName("sliderGrid", this) as Grid
                ?? (VisualTreeHelper.GetChildrenCount(this) > 0
                    ? VisualTreeHelper.GetChild(this, 0) as Grid
                    : null);

            if (_thumb != null)
            {
                _thumb.DragDelta += Thumb_DragDelta;
                _thumb.DragStarted += Thumb_DragStarted;
                _thumb.DragCompleted += Thumb_DragCompleted;
            }
            // FIX (2026-11-05) : le clic est écouté sur la grille entière,
            // pas juste sur la piste de 6 px (voir Track_MouseDown).
            if (_grid != null) _grid.MouseLeftButtonDown += Track_MouseDown;

            PositionThumb();
        }

        protected override void OnValueChanged(double oldValue, double newValue)
        {
            base.OnValueChanged(oldValue, newValue);
            PositionThumb();
            // Bulle ouverte (pendant un drag) : son texte suit la valeur.
            if (_valuePopup != null && _valuePopup.IsOpen && _valuePopupText != null)
            {
                _valuePopupText.Text = FormatTooltipValue();
            }
        }

        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
        {
            base.OnRenderSizeChanged(sizeInfo);
            PositionThumb();
        }

        #endregion

        #region Positionnement

        private double TrackLength()
        {
            if (_track == null) return 0;
            return Orientation == Orientation.Horizontal ? _track.ActualWidth : _track.ActualHeight;
        }

        /// <summary>
        /// Place la pastille selon Value. Appelé à chaque changement de
        /// valeur, de taille ou de template.
        /// </summary>
        private void PositionThumb()
        {
            if (_track == null || _thumb == null) return;

            double range = Maximum - Minimum;
            double ratio = range <= 0 ? 0 : (Value - Minimum) / range;
            ratio = Math.Max(0, Math.Min(1, ratio)); // clamp 0..1

            // La pastille voyage sur (piste - sa propre taille)
            double pos = ratio * Math.Max(0, TrackLength() - ThumbSize);

            if (Orientation == Orientation.Horizontal)
            {
                _thumb.Margin = new Thickness(pos, 0, 0, 0);
            }
            else
            {
                // Vertical : 0 en bas. Avec VerticalAlignment=Bottom,
                // une marge basse = pos place la pastille en haut quand Value = max.
                _thumb.Margin = new Thickness(0, 0, 0, pos);
            }
        }

        private void Thumb_DragDelta(object sender, DragDeltaEventArgs e)
        {
            double travel = Math.Max(0, TrackLength() - ThumbSize);
            if (travel <= 0) return;

            double range = Maximum - Minimum;
            double newValue;

            if (Orientation == Orientation.Horizontal)
            {
                newValue = Value + e.HorizontalChange / travel * range;
            }
            else
            {
                // Vers le haut (VerticalChange négatif) = augmenter
                newValue = Value - e.VerticalChange / travel * range;
            }

            Value = ApplySnap(newValue);
        }

        private void Track_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (_track == null) return;

            // FIX (2026-11-05) : le handler est sur la grille entière, donc
            // un clic sur la pastille arrive aussi ici — on l'ignore, sinon
            // la valeur sauterait avant même que le drag commence.
            if (_thumb != null && _thumb.IsMouseOver) return;

            // Le clic donne le focus au slider : les flèches ← → marchent
            // juste après, sans avoir à faire Tab d'abord.
            Focus();

            double travel = Math.Max(0, TrackLength() - ThumbSize);
            if (travel <= 0) return;

            Point p = e.GetPosition(_track);
            double ratio;

            if (Orientation == Orientation.Horizontal)
            {
                ratio = (p.X - ThumbSize / 2) / travel;
            }
            else
            {
                ratio = 1 - (p.Y - ThumbSize / 2) / travel;
            }

            ratio = Math.Max(0, Math.Min(1, ratio));
            Value = ApplySnap(Minimum + ratio * (Maximum - Minimum));
        }

        /// <summary>
        /// Applique le snap sur les ticks quand IsSnapToTickEnabled.
        /// Fait explicitement ici car la valeur est posée par code (drag, clic,
        /// clavier) et on ne peut pas compter sur la coercition de la base.
        /// Idempotent : snapper une valeur déjà snappée ne change rien, donc
        /// aucun risque si la base le fait aussi.
        /// </summary>
        private double ApplySnap(double value)
        {
            if (!IsSnapToTickEnabled) return value;

            double freq = TickFrequency;
            if (freq <= 0) return value;

            double snapped = Math.Round((value - Minimum) / freq, MidpointRounding.AwayFromZero) * freq + Minimum;
            return Math.Max(Minimum, Math.Min(Maximum, snapped));
        }

        #endregion

        #region Bulle de valeur (ValueTooltip)

        // Bulle qui montre la valeur pendant qu'on glisse la pastille.
        // C'est une Popup à part (pas dans le template) : elle suit la
        // pastille via PlacementTarget et se place au-dessus (horizontal)
        // ou à gauche (vertical). Créée une seule fois, à la première
        // utilisation. Montrée seulement pendant le drag (DragStarted ->
        // DragCompleted) ; un clic sur la piste ou les flèches du clavier
        // ne l'ouvrent pas.
        private Popup? _valuePopup;
        private TextBlock? _valuePopupText;

        private void EnsureValuePopup()
        {
            if (_valuePopup != null) return;

            _valuePopupText = new TextBlock
            {
                FontSize = 12,
                Margin = new Thickness(6, 3, 6, 3)
            };
            _valuePopupText.SetBinding(
                TextBlock.ForegroundProperty,
                new WPF.Data.Binding(nameof(ValueTooltipForeground)) { Source = this });

            Border bulle = new()
            {
                CornerRadius = new CornerRadius(4),
                Child = _valuePopupText
            };
            bulle.SetBinding(
                Border.BackgroundProperty,
                new WPF.Data.Binding(nameof(ValueTooltipBackground)) { Source = this });

            _valuePopup = new Popup
            {
                Child = bulle,
                AllowsTransparency = true,
                StaysOpen = false
            };
        }

        private string FormatTooltipValue()
        {
            if (!string.IsNullOrEmpty(ValueTooltipFormat))
            {
                try
                {
                    return Value.ToString(ValueTooltipFormat, CultureInfo.InvariantCulture);
                }
                catch (FormatException)
                {
                    // Format invalide : on affiche la valeur telle quelle.
                }
            }
            return Value.ToString(CultureInfo.InvariantCulture);
        }

        private void ShowValuePopup()
        {
            if (!ValueTooltip) return;
            EnsureValuePopup();
            if (_valuePopup == null || _valuePopupText == null || _thumb == null) return;

            _valuePopupText.Text = FormatTooltipValue();
            _valuePopup.PlacementTarget = _thumb;
            _valuePopup.Placement = Orientation == Orientation.Vertical
                ? PlacementMode.Left
                : PlacementMode.Top;
            _valuePopup.IsOpen = true;
        }

        private void HideValuePopup()
        {
            if (_valuePopup != null) _valuePopup.IsOpen = false;
        }

        private void Thumb_DragStarted(object sender, DragStartedEventArgs e)
        {
            ShowValuePopup();
        }

        private void Thumb_DragCompleted(object sender, DragCompletedEventArgs e)
        {
            HideValuePopup();
        }

        #endregion

        #region Template

        private Controls.ControlTemplate BuildTemplate()
        {
            bool vertical = Orientation == Orientation.Vertical;

            // Binding "remonte d'un niveau" : utilisé pour les propriétés
            // de la pastille, dont le TemplatedParent est le Thumb lui-même.
            RelativeSource ancestor =
                new(RelativeSourceMode.FindAncestor, typeof(SliderCustom), 1);
            RelativeSource templatedParent =
                new(RelativeSourceMode.TemplatedParent);

            FrameworkElementFactory grid = new(typeof(Grid));
            grid.Name = "sliderGrid";
            grid.SetValue(Grid.BackgroundProperty, Brushes.Transparent); // zone cliquable

            if (vertical)
            {
                grid.SetBinding(
                    FrameworkElement.MinWidthProperty,
                    new WPF.Data.Binding(nameof(ThumbSize)) { RelativeSource = templatedParent });
            }
            else
            {
                grid.SetBinding(
                    FrameworkElement.MinHeightProperty,
                    new WPF.Data.Binding(nameof(ThumbSize)) { RelativeSource = templatedParent });
            }

            // Piste
            FrameworkElementFactory track = new(typeof(Border));
            track.Name = "trackBorder";
            // Forme pilotée par TrackCornerRadius (binding dynamique)
            track.SetBinding(
                Border.CornerRadiusProperty,
                new WPF.Data.Binding(nameof(TrackCornerRadius)) { RelativeSource = templatedParent });
            track.SetBinding(
                Border.BackgroundProperty,
                new WPF.Data.Binding(nameof(TrackBrush)) { RelativeSource = templatedParent });

            if (vertical)
            {
                track.SetBinding(
                    Border.WidthProperty,
                    new WPF.Data.Binding(nameof(TrackHeight)) { RelativeSource = templatedParent });
                track.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
                track.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch);
            }
            else
            {
                track.SetBinding(
                    Border.HeightProperty,
                    new WPF.Data.Binding(nameof(TrackHeight)) { RelativeSource = templatedParent });
                track.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
                track.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Stretch);
            }

            // Pastille : template avec bindings vers le SliderCustom
            Controls.ControlTemplate thumbTemplate = new(typeof(Thumb));
            FrameworkElementFactory thumbBorder = new(typeof(Border));
            // Forme pilotée par ThumbCornerRadius (binding dynamique)
            thumbBorder.SetBinding(
                Border.CornerRadiusProperty,
                new WPF.Data.Binding(nameof(ThumbCornerRadius)) { RelativeSource = ancestor });
            thumbBorder.SetBinding(
                Border.BackgroundProperty,
                new WPF.Data.Binding(nameof(ThumbBrush)) { RelativeSource = ancestor });
            thumbBorder.SetBinding(
                Border.WidthProperty,
                new WPF.Data.Binding(nameof(ThumbSize)) { RelativeSource = ancestor });
            thumbBorder.SetBinding(
                Border.HeightProperty,
                new WPF.Data.Binding(nameof(ThumbSize)) { RelativeSource = ancestor });
            thumbTemplate.VisualTree = thumbBorder;

            FrameworkElementFactory thumb = new(typeof(Thumb));
            thumb.Name = "sliderThumb";
            thumb.SetValue(Thumb.TemplateProperty, thumbTemplate);
            thumb.SetValue(FrameworkElement.FocusableProperty, false); // le focus reste sur le slider (clavier)

            if (vertical)
            {
                thumb.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
                thumb.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Bottom);
            }
            else
            {
                thumb.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Left);
                thumb.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            }

            grid.AppendChild(track);
            grid.AppendChild(thumb);

            Controls.ControlTemplate template = new(typeof(SliderCustom));
            template.VisualTree = grid;

            return template;
        }

        #endregion
    }

    #endregion

    #region ListBoxCustom

    /// <summary>
    /// ListBox avec coins arrondis et couleurs de l'item sélectionné
    /// pilotables par propriétés (au lieu du bleu système de WPF).
    /// Hérite de ListBox : ItemsSource, SelectedItem, SelectionChanged,
    /// clavier (flèches) et scroll fonctionnent sans aucun code
    /// supplémentaire. Exemple d'usage dans la Vitrine / une Page :
    /// ItemsSource = liste, SelectedItem = l'objet choisi directement.
    /// </summary>
    public class ListBoxCustom : Controls.ListBox
    {
        #region Dependency Properties

        /// <summary>
        /// Coins arrondis de la liste elle-même. 0 = rectangle vif.
        /// </summary>
        public static readonly DependencyProperty CornerRadiusProperty =
            DependencyProperty.Register(
                nameof(CornerRadius),
                typeof(CornerRadius),
                typeof(ListBoxCustom),
                new PropertyMetadata(new CornerRadius(10)));

        /// <summary>
        /// Coins arrondis de chaque item (la carte de fond de la ligne).
        /// 0 = rectangle vif.
        /// </summary>
        public static readonly DependencyProperty ItemCornerRadiusProperty =
            DependencyProperty.Register(
                nameof(ItemCornerRadius),
                typeof(CornerRadius),
                typeof(ListBoxCustom),
                new PropertyMetadata(new CornerRadius(8)));

        /// <summary>
        /// Fond de l'item sélectionné.
        /// </summary>
        public static readonly DependencyProperty SelectedItemBackgroundProperty =
            DependencyProperty.Register(
                nameof(SelectedItemBackground),
                typeof(Brush),
                typeof(ListBoxCustom),
                new PropertyMetadata(new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#FF00D1FF"))));

        /// <summary>
        /// Couleur du texte de l'item sélectionné.
        /// </summary>
        public static readonly DependencyProperty SelectedItemForegroundProperty =
            DependencyProperty.Register(
                nameof(SelectedItemForeground),
                typeof(Brush),
                typeof(ListBoxCustom),
                new PropertyMetadata(Media.Brushes.Black));

        /// <summary>
        /// Couleur de la bordure de l'item sélectionné.
        /// </summary>
        public static readonly DependencyProperty SelectedItemBorderBrushProperty =
            DependencyProperty.Register(
                nameof(SelectedItemBorderBrush),
                typeof(Brush),
                typeof(ListBoxCustom),
                new PropertyMetadata(new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#FF00D1FF"))));

        /// <summary>
        /// Texte affiché au centre de la liste quand elle est vide (ex. :
        /// "Aucun élément"). Vide par défaut (rien ne s'affiche) : mets le
        /// texte qui convient à ton contexte.
        /// </summary>
        public static readonly DependencyProperty EmptyTextProperty =
            DependencyProperty.Register(
                nameof(EmptyText),
                typeof(string),
                typeof(ListBoxCustom),
                new PropertyMetadata(string.Empty, OnEmptyTextChanged));

        #endregion

        #region Propriétés

        public CornerRadius CornerRadius
        {
            get => (CornerRadius)GetValue(CornerRadiusProperty);
            set => SetValue(CornerRadiusProperty, value);
        }

        public CornerRadius ItemCornerRadius
        {
            get => (CornerRadius)GetValue(ItemCornerRadiusProperty);
            set => SetValue(ItemCornerRadiusProperty, value);
        }

        public Brush SelectedItemBackground
        {
            get => (Brush)GetValue(SelectedItemBackgroundProperty);
            set => SetValue(SelectedItemBackgroundProperty, value);
        }

        public Brush SelectedItemForeground
        {
            get => (Brush)GetValue(SelectedItemForegroundProperty);
            set => SetValue(SelectedItemForegroundProperty, value);
        }

        public Brush SelectedItemBorderBrush
        {
            get => (Brush)GetValue(SelectedItemBorderBrushProperty);
            set => SetValue(SelectedItemBorderBrushProperty, value);
        }

        public string EmptyText
        {
            get => (string)GetValue(EmptyTextProperty);
            set => SetValue(EmptyTextProperty, value);
        }

        private static void OnEmptyTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ListBoxCustom list) list.RefreshEmptyText();
        }

        #endregion

        #region Constructeur

        private Controls.TextBlock? _emptyText;

        public ListBoxCustom()
        {
            // Fond blanc + texte noir par défaut : sans ça, la liste héritait
            // la couleur claire de la fenêtre et ses lignes devenaient
            // illisibles sur fond blanc (texte clair sur fond clair).
            SetCurrentValue(BackgroundProperty, Media.Brushes.White);
            SetValue(ForegroundProperty, Media.Brushes.Black);
            Template = BuildTemplate();
            // Style des lignes : si tu définis ton propre ItemContainerStyle
            // en XAML, le tien remplace celui-ci (posé après le constructeur).
            ItemContainerStyle = BuildItemContainerStyle();
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            _emptyText = Template.FindName("emptyText", this) as Controls.TextBlock;
            RefreshEmptyText();
        }

        // La liste a changé (ajout, suppression, ItemsSource remplacé) :
        // on réévalue si le texte "vide" doit s'afficher.
        protected override void OnItemsChanged(System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            base.OnItemsChanged(e);
            RefreshEmptyText();
        }

        private void RefreshEmptyText()
        {
            if (_emptyText == null) return;
            _emptyText.Visibility = (Items.Count == 0 && !string.IsNullOrEmpty(EmptyText))
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        #endregion

        #region Helpers

        // Binding vers une propriété du ListBoxCustom qui contient la ligne.
        // (Dans le template d'une ligne, TemplatedParent = la ligne elle-même,
        // pas la liste : il faut remonter d'un cran avec FindAncestor.)
        private static WPF.Data.Binding AncestorBinding(string path)
        {
            return new WPF.Data.Binding(path)
            {
                RelativeSource = new WPF.Data.RelativeSource(
                    WPF.Data.RelativeSourceMode.FindAncestor, typeof(ListBoxCustom), 1)
            };
        }

        #endregion

        #region Template de la liste

        private static Controls.ControlTemplate BuildTemplate()
        {
            WPF.Data.RelativeSource templatedParent =
                new(WPF.Data.RelativeSourceMode.TemplatedParent);

            // Bordure externe : c'est elle qui porte le CornerRadius de la
            // liste, plus Background / BorderBrush / BorderThickness.
            // Le Padding de 4 garde les items à l'intérieur des coins arrondis.
            FrameworkElementFactory border = new(typeof(Controls.Border));
            border.Name = "listBorder";
            border.SetBinding(
                Controls.Border.BackgroundProperty,
                new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.BorderBrushProperty,
                new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.BorderThicknessProperty,
                new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.CornerRadiusProperty,
                new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });
            border.SetValue(Controls.Border.PaddingProperty, new Thickness(4));

            FrameworkElementFactory scroll = new(typeof(Controls.ScrollViewer));
            scroll.SetValue(Controls.ScrollViewer.VerticalScrollBarVisibilityProperty,
                Controls.ScrollBarVisibility.Auto);
            scroll.SetValue(Controls.ScrollViewer.HorizontalScrollBarVisibilityProperty,
                Controls.ScrollBarVisibility.Disabled);
            scroll.SetValue(Controls.ScrollViewer.CanContentScrollProperty, true);
            scroll.SetValue(FrameworkElement.FocusableProperty, false);

            FrameworkElementFactory presenter = new(typeof(Controls.ItemsPresenter));

            scroll.AppendChild(presenter);

            // Texte quand la liste est vide (EmptyText) : un TextBlock centré
            // par-dessus la liste, visible seulement quand il n'y a aucun
            // élément et que le texte n'est pas vide. IsHitTestVisible=false
            // pour ne pas bloquer les clics sur la liste.
            FrameworkElementFactory emptyText = new(typeof(Controls.TextBlock));
            emptyText.Name = "emptyText";
            emptyText.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
            emptyText.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            emptyText.SetValue(UIElement.IsHitTestVisibleProperty, false);
            emptyText.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
            emptyText.SetBinding(
                Controls.TextBlock.TextProperty,
                new WPF.Data.Binding(nameof(EmptyText)) { RelativeSource = templatedParent });
            emptyText.SetBinding(
                Controls.TextBlock.ForegroundProperty,
                new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });

            FrameworkElementFactory grid = new(typeof(Controls.Grid));
            grid.AppendChild(scroll);
            grid.AppendChild(emptyText);
            border.AppendChild(grid);

            Controls.ControlTemplate template = new(typeof(ListBoxCustom));
            template.VisualTree = border;

            return template;
        }

        #endregion

        #region Style des lignes (items)

        private static Style BuildItemContainerStyle()
        {
            WPF.Data.RelativeSource templatedParent =
                new(WPF.Data.RelativeSourceMode.TemplatedParent);

            Style style = new(typeof(Controls.ListBoxItem));
            style.Setters.Add(new Setter(Controls.ListBoxItem.BackgroundProperty,
                Media.Brushes.Transparent));
            style.Setters.Add(new Setter(Controls.ListBoxItem.BorderThicknessProperty,
                new Thickness(1)));
            style.Setters.Add(new Setter(Controls.ListBoxItem.PaddingProperty,
                new Thickness(8, 6, 8, 6)));
            style.Setters.Add(new Setter(Controls.ListBoxItem.MarginProperty,
                new Thickness(0, 0, 0, 4)));
            style.Setters.Add(new Setter(Controls.ListBoxItem.HorizontalContentAlignmentProperty,
                WPF.HorizontalAlignment.Stretch));

            // Template d'une ligne : un Border (le fond de la ligne) +
            // un ContentPresenter. ContentTemplate est bindé aussi, sinon
            // un ItemTemplate / DataTemplate défini sur la liste serait ignoré.
            Controls.ControlTemplate itemTemplate = new(typeof(Controls.ListBoxItem));

            FrameworkElementFactory itemBorder = new(typeof(Controls.Border));
            itemBorder.Name = "itemBorder";
            itemBorder.SetBinding(
                Controls.Border.BackgroundProperty,
                new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
            itemBorder.SetBinding(
                Controls.Border.BorderBrushProperty,
                new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
            itemBorder.SetBinding(
                Controls.Border.BorderThicknessProperty,
                new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });
            itemBorder.SetBinding(
                Controls.Border.CornerRadiusProperty,
                AncestorBinding(nameof(ItemCornerRadius)));
            itemBorder.SetBinding(
                Controls.Border.PaddingProperty,
                new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });

            FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
            presenter.SetBinding(
                Controls.ContentPresenter.ContentProperty,
                new WPF.Data.Binding("Content") { RelativeSource = templatedParent });
            presenter.SetBinding(
                Controls.ContentPresenter.ContentTemplateProperty,
                new WPF.Data.Binding("ContentTemplate") { RelativeSource = templatedParent });
            presenter.SetBinding(
                Controls.ContentPresenter.ContentTemplateSelectorProperty,
                new WPF.Data.Binding("ContentTemplateSelector") { RelativeSource = templatedParent });
            presenter.SetBinding(
                Controls.ContentPresenter.HorizontalAlignmentProperty,
                new WPF.Data.Binding(nameof(HorizontalContentAlignment)) { RelativeSource = templatedParent });
            presenter.SetValue(
                Controls.ContentPresenter.VerticalAlignmentProperty,
                VerticalAlignment.Center);

            itemBorder.AppendChild(presenter);
            itemTemplate.VisualTree = itemBorder;

            // Sélectionné : fond + bordure + texte pilotés par les 3
            // propriétés du ListBoxCustom. Sans TargetName, le setter de
            // Foreground s'applique à la ligne elle-même (ListBoxItem) et
            // le texte hérite de sa couleur, sauf s'il définit la sienne.
            Trigger selectedTrigger = new()
            {
                Property = Controls.ListBoxItem.IsSelectedProperty,
                Value = true
            };
            selectedTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BackgroundProperty,
                TargetName = "itemBorder",
                Value = AncestorBinding(nameof(SelectedItemBackground))
            });
            selectedTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BorderBrushProperty,
                TargetName = "itemBorder",
                Value = AncestorBinding(nameof(SelectedItemBorderBrush))
            });
            selectedTrigger.Setters.Add(new Setter
            {
                Property = Controls.Control.ForegroundProperty,
                Value = AncestorBinding(nameof(SelectedItemForeground))
            });
            // Survolé : fond bleu très clair + texte noir. Le texte DOIT
            // devenir noir : sinon un texte blanc (ex. : la navigation,
            // Foreground="White" sur fond sombre) resterait blanc sur le
            // fond clair du survol = illisible. Quand la souris part, le
            // texte reprend sa couleur normale (le setter se retire tout
            // seul). La sélection gagne toujours sur le survol (v16) : un
            // élément choisi survolé garde son fond et son texte.
            Trigger hoverTrigger = new()
            {
                Property = UIElement.IsMouseOverProperty,
                Value = true
            };
            hoverTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BackgroundProperty,
                TargetName = "itemBorder",
                Value = new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#FFE5F1FB"))
            });
            hoverTrigger.Setters.Add(new Setter
            {
                Property = Controls.Control.ForegroundProperty,
                Value = Media.Brushes.Black
            });
            itemTemplate.Triggers.Add(hoverTrigger);

            // La sélection gagne sur le survol : quand on survole un élément
            // choisi, c'est son fond (et son texte) qui restent — sinon un
            // texte blanc deviendrait illisible sur le fond clair du survol.
            itemTemplate.Triggers.Add(selectedTrigger);

            style.Setters.Add(new Setter(Controls.Control.TemplateProperty, itemTemplate));

            return style;
        }

        #endregion
    }

    #endregion

    #region TextBoxCustom

    /// <summary>
    /// TextBox classique avec coins arrondis (CornerRadius) et bordure
    /// qui change au focus (FocusedBorderBrush).
    /// Tout le reste est hérité de TextBox : Text, MaxLength, sélection,
    /// clavier, copier/coller, etc.
    /// </summary>
    public class TextBoxCustom : Controls.TextBox
    {
        #region Dependency Properties

        /// <summary>
        /// Coins arrondis du champ. 0 = rectangle vif.
        /// </summary>
        public static readonly DependencyProperty CornerRadiusProperty =
            DependencyProperty.Register(
                nameof(CornerRadius),
                typeof(CornerRadius),
                typeof(TextBoxCustom),
                new PropertyMetadata(new CornerRadius(10)));

        /// <summary>
        /// Couleur de la bordure quand le champ a le focus (clavier).
        /// null (défaut) = garde BorderBrush.
        /// </summary>
        public static readonly DependencyProperty FocusedBorderBrushProperty =
            DependencyProperty.Register(
                nameof(FocusedBorderBrush),
                typeof(Brush),
                typeof(TextBoxCustom),
                new PropertyMetadata(null));

        /// <summary>
        /// Texte d'aide affiché quand le champ est vide (ex. "Mot de passe").
        /// Vide (défaut) = pas de texte d'aide.
        /// </summary>
        public static readonly DependencyProperty WatermarkProperty =
            DependencyProperty.Register(
                nameof(Watermark),
                typeof(string),
                typeof(TextBoxCustom),
                new PropertyMetadata(""));

        /// <summary>
        /// Couleur du texte d'aide. Défaut : gris #FF808080.
        /// (Couleur pleine, sans opacité : c'est elle qui fait la
        /// différence avec le texte tapé.)
        /// </summary>
        public static readonly DependencyProperty WatermarkColorProperty =
            DependencyProperty.Register(
                nameof(WatermarkColor),
                typeof(Brush),
                typeof(TextBoxCustom),
                new PropertyMetadata(new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#FF808080"))));
        /// <summary>
        /// Affiche le bouton X (effacer) à droite du champ. Faux par défaut
        /// (il faut l'activer explicitement, comme le Néon). Quand il est
        /// vrai, le X apparaît seulement quand le champ n'est pas vide.
        /// </summary>
        public static readonly DependencyProperty ShowClearButtonProperty =
            DependencyProperty.Register(
                nameof(ShowClearButton),
                typeof(bool),
                typeof(TextBoxCustom),
                new PropertyMetadata(false, OnShowClearButtonChanged));

        public bool ShowClearButton
        {
            get => (bool)GetValue(ShowClearButtonProperty);
            set => SetValue(ShowClearButtonProperty, value);
        }

        private static void OnShowClearButtonChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is TextBoxCustom control) control.RefreshClearButton();
        }

        /// <summary>
        /// Image du X (effacer). Défaut = le X noir intégré en base64.
        /// Mets ton propre PNG pour le remplacer. Teintée par
        /// ClearIconColor. null = pas de X du tout.
        /// </summary>
        public static readonly DependencyProperty ClearIconProperty =
            DependencyProperty.Register(
                nameof(ClearIcon),
                typeof(Media.ImageSource),
                typeof(TextBoxCustom),
                new PropertyMetadata(EmbeddedClearIcon(ClearIconBase64), OnClearIconChanged));

        public Media.ImageSource? ClearIcon
        {
            get => (Media.ImageSource?)GetValue(ClearIconProperty);
            set => SetValue(ClearIconProperty, value);
        }

        private static void OnClearIconChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is TextBoxCustom control) control.RefreshClearIcon();
        }

        /// <summary>
        /// Couleur du X (teinte). null (défaut) = noire.
        /// </summary>
        public static readonly DependencyProperty ClearIconColorProperty =
            DependencyProperty.Register(
                nameof(ClearIconColor),
                typeof(Brush),
                typeof(TextBoxCustom),
                new PropertyMetadata(null, OnClearIconColorChanged));

        public Brush? ClearIconColor
        {
            get => (Brush?)GetValue(ClearIconColorProperty);
            set => SetValue(ClearIconColorProperty, value);
        }

        private static void OnClearIconColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is TextBoxCustom control) control.RefreshClearIcon();
        }

        /// <summary>
        /// Couleur du X quand la souris est dessus. null (défaut) =
        /// ClearIconColor.
        /// </summary>
        public static readonly DependencyProperty ClearIconHoverColorProperty =
            DependencyProperty.Register(
                nameof(ClearIconHoverColor),
                typeof(Brush),
                typeof(TextBoxCustom),
                new PropertyMetadata(null, OnClearIconHoverColorChanged));

        public Brush? ClearIconHoverColor
        {
            get => (Brush?)GetValue(ClearIconHoverColorProperty);
            set => SetValue(ClearIconHoverColorProperty, value);
        }

        private static void OnClearIconHoverColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is TextBoxCustom control) control.RefreshClearIcon();
        }

        /// <summary>
        /// Fond du cercle derrière le X quand la souris est dessus.
        /// null (défaut) = le voile gris par défaut (noir à 12 %).
        /// </summary>
        public static readonly DependencyProperty ClearIconHoverBackgroundProperty =
            DependencyProperty.Register(
                nameof(ClearIconHoverBackground),
                typeof(Brush),
                typeof(TextBoxCustom),
                new PropertyMetadata(null, OnClearIconHoverBackgroundChanged));

        public Brush? ClearIconHoverBackground
        {
            get => (Brush?)GetValue(ClearIconHoverBackgroundProperty);
            set => SetValue(ClearIconHoverBackgroundProperty, value);
        }

        private static void OnClearIconHoverBackgroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is TextBoxCustom control) control.RefreshClearButtonBackground();
        }


        public static readonly DependencyProperty NeonProperty =
            DependencyProperty.Register(
                nameof(Neon),
                typeof(bool),
                typeof(TextBoxCustom),
                new PropertyMetadata(false, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonRadiusProperty =
            DependencyProperty.Register(
                nameof(NeonRadius),
                typeof(double),
                typeof(TextBoxCustom),
                new PropertyMetadata(20.0, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonColorProperty =
            DependencyProperty.Register(
                nameof(NeonColor),
                typeof(Media.Color),
                typeof(TextBoxCustom),
                new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));
        #endregion

        #region Propriétés

        public CornerRadius CornerRadius
        {
            get => (CornerRadius)GetValue(CornerRadiusProperty);
            set => SetValue(CornerRadiusProperty, value);
        }

        public Brush FocusedBorderBrush
        {
            get => (Brush)GetValue(FocusedBorderBrushProperty);
            set => SetValue(FocusedBorderBrushProperty, value);
        }

        public string Watermark
        {
            get => (string)GetValue(WatermarkProperty);
            set => SetValue(WatermarkProperty, value);
        }

        public Brush WatermarkColor
        {
            get => (Brush)GetValue(WatermarkColorProperty);
            set => SetValue(WatermarkColorProperty, value);
        }

        public bool Neon
        {
            get => (bool)GetValue(NeonProperty);
            set => SetValue(NeonProperty, value);
        }

        public Media.Color NeonColor
        {
            get => (Media.Color)GetValue(NeonColorProperty);
            set => SetValue(NeonColorProperty, value);
        }

        public double NeonRadius
        {
            get => (double)GetValue(NeonRadiusProperty);
            set => SetValue(NeonRadiusProperty, value);
        }

        #endregion

        #region Constructeur

        public TextBoxCustom()
        {
            // Défauts neutres posés avec SetCurrentValue (pas d'affectation
            // directe) : un Style qui définit Padding ou
            // VerticalContentAlignment reprend le dessus normalement.
            // Padding 8,2 : le texte ne touche pas les coins arrondis.
            // VerticalContentAlignment Center : le texte est centré
            // verticalement dans un champ haut (ex : 42 px, comme ton login).
            SetCurrentValue(PaddingProperty, new Thickness(8, 2, 8, 2));
            SetCurrentValue(VerticalContentAlignmentProperty, VerticalAlignment.Center);
            // Texte noir par défaut : le fond du champ est blanc par défaut,
            // donc le texte (et le curseur, et les points du mot de passe)
            // doit être sombre, sinon il est invisible dans une fenêtre
            // sombre (Foreground clair hérité sur fond blanc). Posé avec
            // SetValue (valeur locale) : SetCurrentValue perd contre
            // l'héritage, il fallait écrire Foreground="Black" en XAML
            // pour le corriger. Un attribut en XAML reprend le dessus
            // (posé après le constructeur) ; un Setter de Style, non.
            SetValue(ForegroundProperty, Media.Brushes.Black);

            Template = BuildTemplate();
            RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
        }

        #endregion

        #region Callbacks

        private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is TextBoxCustom txt)
            {
                txt.RefreshNeon();
            }
        }

        #endregion

        #region Néon (lueur sur la bordure, texte net)

        // La lueur est appliquée sur la bordure du champ ("glowBorder"),
        // PAS sur le contrôle entier : le texte reste net (sinon ClearType
        // désactivé + flou).
        private Border? _glowBorder;
        private Controls.Button? _clearButton;
        private Controls.Border? _clearButtonBorder;
        private Controls.Image? _clearImage;
        private bool _isClearHovered;


        #region Images intégrées (base64)

        // X noir (512x512, fond transparent) — la MÊME image que le X de
        // la SearchBox, intégrée dans le .cs pour que le fichier voyage
        // seul, sans dossier d'images.
        private const string ClearIconBase64 =
"iVBORw0KGgoAAAANSUhEUgAAAgAAAAIACAYAAAD0eNT6AAAS7UlEQVR4nO3Y23JjRw4EQHr//59nH2a91sgSRda5NIDOjHDMow67" +
            "G4UKPx4AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA9fxa/QHU8J/VH0A5wgHm+vXpXzamAPCRcIC5Ps+1Od+cAsDf" +
            "hAPM9d08m/ONKQA8HsIBJvtpjs35phQAhAPM9er8mvMNKQB7Ew4w17tza843owDsSzjAXOm8mvONKAB7Eg4w19E5NeebUAD2Ixxg" +
            "rrPm05xvQAHYi3CAuc6eS3M+nAKwD+EAc101j+Z8MAVgD8IB5rp6Ds35UArAfMIB5rpr/sz5QArAbMIB5rp77sz5MArAXMIB5lo1" +
            "b+Z8EAVgJuEAc62es9V/n5MoAPOsHs7Vfx8mqzJfVb6DAxSAWaoMZZXvgEmqzVW17+FNCsAc1Yax2vdAZ1Xnqep38QIFYIaqQ1j1" +
            "u6CT6nNU/fv4hgLQX/Xhq/59UFmX+enynXygAPTWZei6fCdU0m1uun3v9hSAvroNW7fvhZW6zkvX796SAtBT1yHr+t1wp+5z0v37" +
            "t6EA9NN9uLp/P1xpynxM+R2jKQC9TBmqKb8DzjRtLqb9nnEUgD6mDdO03wNHTJ2Hqb9rBAWgh6lDNPV3wTumz8H039eWAlDf9OGZ" +
            "/vvgmV3e/y6/sxUFoLZdhmaX3wkf7fbud/u95SkAde02LLv9Xva263vf9XeXpADUtOuQ7Pq72cvu73z331+GAlDP7sOx++9nNu/7" +
            "N+dQgAJQi6H4zTkwkXf9J+exmAJQh2H4k/NgEu/5a85lIQWgBkPwNefCBN7xc85nEQVgPY//OedDZ97va5zTAgrAWh79a5wTHXm3" +
            "73FeN1MA1vHY3+O86MR7zTi3GykAa3jkGedGB95p7q/VH7ATBWANjzwnXKnM+8zJxZspAOt47DkhS0XeZU4eLqAArOXR54QtlXiP" +
            "OTm4iAKwnsefE7pU4B3m5N9CCkANhiAnfFnJ+8vJvcUUgDoMQ04Is4J3l5N3BSgAtRiKnDDmTt5bTs4VoQDUYzhyQpk7eGc5+VaI" +
            "AlCTIckJZ67kfeXkWjEKQF2GJSekuYJ3lZNnBSkAtRmanLDmTN5TTo4VpQDUZ3hyQpszeEc5+VWYAtCDIcoJb47wfnJyqzgFoA/D" +
            "lBPiJLybnLxqQAHoxVDlhDnv8F5ycqoJBaAfw5UT6rzCO8nJp0YUgJ4MWU6484z3kZNLzSgAfRm2nJDnK95FTh41pAD0Zuhywp6P" +
            "vIecHGpKAejP8OWEPo+Hd3CE/GlMAZjBEOaE/97cf07uNKcAzGEYc5bAntx7Tt4MoADMYihzlsFe3HdOzgyhAMxjOHOWwh7cc06+" +
            "DKIAzGRIc5bDbO43J1eGUQDmMqw5S2Im95qTJwMpALMZ2pxlMYv7zMmRoRSA+QxvztKYwT3m5MdgCsAeDHHO8ujN/eXkxnAKwD4M" +
            "c84S6cm95eTFBhSAvRjqnGXSi/vKyYlNKAD7Mdw5S6UH95STDxtRAPZkyHOWS23uJycXNqMA7Muw5yyZmtxLTh5sSAHYm6HPWTa1" +
            "uI+cHNiUAoDhz1k6NbiHnPnfmALA4yEEjrB81nL+OXO/OQWAvwmDnCW0hnPPmXcUAP4gFHKW0b2cd86c83g8FAD+TTjkLKV7OOec" +
            "+eb/FAC+IiRyltO1nG/OXPMHBYDvCIucJXUN55ozz/yLAsAzQiNnWZ3LeebMMV9SAPiJ8MhZWudwjjnzy7cUAF4hRHKW1zHOL2du" +
            "eUoB4FXCJGeJZZxbzrzyIwWAdwiVnGX2HueVM6e8RAHgXcIlZ6m9xjnlzCcvUwBICJmc5fac88mZS96iAJASNjlL7mvOJWceeZsC" +
            "wBFCJ2fZ/cl55MwhEQWAo4RPztL7zTnkzB8xBYAzCKHc7stv999/hLnjEAWAswij3K5LcNfffQbzxmEKAGcSSrndluFuv/dM5oxT" +
            "KACcTTjldlmKu/zOK5gvTqMAcAUhlZu+HKf/viuZK06lAHAVYZWbuiSn/q47mCdOpwBwJaGVm7Ysp/2eO5kjLqEAcDXhlZuyNKf8" +
            "jhXMD5dRALiDEMt1X57dv38lc8OlFADuIsxyXZdo1++uwLxwOQWAOwm1XLdl2u17KzEn3EIB4G7CLddlqXb5zorMB7dRAFhByOWq" +
            "L9fq31eZueBWCgCrCLtc1SVb9bs6MA/cTgFgJaGXq7Zsq31PJ+aAJRQAVhN+uSpLt8p3dOT9s4wCQAVCMLd6+a7++5159yylAFCF" +
            "MMytWsKWf857ZzkFgEqEYu7uZWz557xzSlAAqEY45u5aypZ/zvumDAWAioRk7urlbPnnvGtKUQCoSljmrlrSln/Oe6YcBYDKhGbu" +
            "7GVt+ee8Y0pSAKhOeObOWtqWf877pSwFgA6EaO7o8rb8c94tpSkAdCFMc+kSt/xz3ivlKQB0IlRz7y5zyz/nndKCAkA3wjX36lK3" +
            "/HPeJ20oAHQkZHM/LXfLP+dd0ooCQFfCNvfdkrf8c94j7SgAdCZ0c5+XveWf8w5pSQGgO+Gb+/XpX97n/dGWx8sUlhh3k5+05v8A" +
            "MIUw5k7eG+0pAEwilLmDd8YICgDTCGeu5H0xhgLAREKaK3hXjKIAMJWw5kzeE+MoAEwmtDmDd8RICgDTCW+O8H4YSwFgB0KchHfD" +
            "aAoAuxDmvMN7YTwFgJ0IdV7hnbAFBYDdCHee8T7YhgLAjoQ8X/Eu2IoCwK6EPR95D2xHAWBnQp/HwztgUwoAuxP+e3P/bEsBAEtg" +
            "V+6drSkA8JtlsBf3zfYUAPiHpbAH9wwPBQA+sxxmc7/wPwoA/JslMZN7hQ8UAPiaZTGL+4RPFAD4nqUxg3uELygA8Jzl0Zv7g28o" +
            "APAzS6Qn9wZPKADwGsukF/cFP1AA4HWWSg/uCV6gAMB7LJfa3A+8SAGA91kyNbkXeIMCABnLphb3AW9SACBn6dTgHiCgAMAxls9a" +
            "zh9CCgAcZwmt4dzhAAUAzmEZ3ct5w0EKAJzHUrqHc4YTKABwLsvpWs4XTqIAwPksqWs4VziRAgDXsKzO5TzhZAoAXMfSOodzhAso" +
            "AHAty+sY5wcXUQDgWr9Wf0Bzzg8uogDAdSyvczhHuIACANewtM7lPOFkCgCcz7K6hnOFEykAcC5L6lrOF06iAMB5LKd7OGc4gQIA" +
            "57CU7uW84SAFAI6zjNZw7nCAAgDHWEJrOX8IKQCQs3xqcA8QUAAgY+nU4j7gTQoAvM+yqcm9wBsUAHiPJVOb+4EXKQDwOsulB/cE" +
            "L1AA4DWWSi/uC36gAMDPLJOe3Bs8oQDAc5ZIb+4PvqEAwPcsjxncI3xBAYCvWRqzuE/4RAGAf7MsZnKv8IECAH+yJGZzv/A/CgD8" +
            "w3LYg3uGhwIAf7MU9uK+2Z4CAJbBrtw7W1MA2J0lsDf3z7YUAHYm/Hk8vAM2pQCwK6HPR94D21EA2JGw5yveBVtRANiNkOcZ74Nt" +
            "KADsRLjzCu+ELSgA7EKo8w7vhfEUAHYgzEl4N4ymADCdEOcI74exFAAmE96cwTtiJAWAqYQ2Z/KeGEcBYCJhzRW8K0ZRAJhGSHMl" +
            "74sxFAAmEc7cwTtjBAWAKYQyd/LeaE8BYAJhnPtr9Qc05t3RmgJAd0I499enf3mf90dbCgCdCd/c56WvBOS8Q1pSAOhK6Oa+W/ZK" +
            "QM57pB0FgI6Ebe6nJa8E5LxLWlEA6EbI5l5d7kpAzvukDQWAToRr7t2lrgTkvFNaUADoQqjm0mWuBOS8V8pTAOhAmOaOLnElIOfd" +
            "UpoCQHVCNHfW8lYCct4vZSkAVCY8c2cvbSUg5x1TkgJAVUIzd9WyVgJy3jPlKABUJCxzVy9pJSDnXVOKAkA1QjJ313JWAnLeN2Uo" +
            "AFQiHHN3L2UlIOedU4ICQBVCMbdqGSsBOe+d5RQAKhCGudVLePXf78y7ZykFgNWEYK7K8q3yHR15/yyjALCS8MtVW7rVvqcTc8AS" +
            "CgCrCL1c1WVb9bs6MA/cTgFgBWGXq75kq39fZeaCWykA3E3I5bos1y7fWZH54DYKAHcSbrluS7Xb91ZiTriFAsBdhFqu6zLt+t0V" +
            "mBcupwBwB2GW675Eu3//SuaGSykAXE2I5aYszym/YwXzw2UUAK4kvHLTlua033Mnc8QlFACuIrRyU5fl1N91B/PE6RQAriCsctOX" +
            "5PTfdyVzxakUAM4mpHK7LMddfucVzBenUQA4k3DK7bYUd/u9ZzJnnEIB4CxCKbfrMtz1d5/BvHGYAsAZhFFu9yW4++8/wtxxiALA" +
            "UUIoZ/n95hxy5o+YAsARwidn6f3JeeTMIREFgJTQyVl2X3MuOfPI2xQAEsImZ8k953xy5pK3KAC8S8jkLLfXOKec+eRlCgDvEC45" +
            "S+09zitnTnmJAsCrhErOMss4t5x55UcKAK8QJjlL7BjnlzO3PKUA8BMhkrO8zuEcc+aXbykAPCM8cpbWuZxnzhzzJQWA7wiNnGV1" +
            "DeeaM8/8iwLAV4RFzpK6lvPNmWv+oADwmZDIWU73cM45883/KQB8JBxyltK9nHfOnPN4PBQA/iEUcpbRGs49Z95RAHg8HsLgCEto" +
            "LeefM/ebUwAQAjnLpwb3kDP/G1MA9mb4c5ZOLe4jJwc2pQDsy9DnLJua3EtOHmxIAdiTYc9ZMrW5n5xc2IwCsB9DnrNcenBPOfmw" +
            "EQVgL4Y7Z6n04r5ycmITCsA+DHXOMunJveXkxQYUgD0Y5pwl0pv7y8mN4RSA+QxxzvKYwT3m5MdgCsBshjdnacziPnNyZCgFYC5D" +
            "m7MsZnKvOXkykAIwk2HNWRKzud+cXBlGAZjHkOYshz2455x8GUQBmMVw5iyFvbjvnJwZQgGYw1DmLIM9ufecvBlAAZjBMOYsgb25" +
            "/5zcaU4B6M8Q5oQ/j4d3cIT8aUwB6M3w5YQ+H3kPOTnUlALQl6HLCXu+4l3k5FFDCkBPhi0n5HnG+8jJpWYUgH4MWU648wrvJCef" +
            "GlEAejFcOaHOO7yXnJxqQgHow1DlhDkJ7yYnrxpQAHowTDkhzhHeT05uFacA1GeIcsKbM3hHOflVmAJQm+HJCW3O5D3l5FhRCkBd" +
            "hiYnrLmCd5WTZwUpADUZlpyQ5kreV06uFaMA1GNIcsKZO3hnOflWiAJQi+HICWXu5L3l5FwRCkAdhiInjFnBu8vJuwIUgBoMQ04I" +
            "s5L3l5N7iykA6xmCnPClAu8wJ/8WUgDW8vhzQpdKvMecHFxEAVjHo88JWyryLnPycAEFYA2PPSdkqcz7zMnFmykAawiJjHOjA+80" +
            "pwTcSAFYR0i8x3nRifeacW43UgDW8thf45zoyLt9j/O6mQKwnkf/nPOhM+/3Nc5pAQWgBo//a86FCbzj55zPIgpAHYbgT86DSbzn" +
            "rzmXhRSAWgzDb86BibzrPzmPxRSAenYfit1/P7N53785hwIUgJp2HY5dfzd72f2d7/77y1AA6tptSHb7vext1/e+6+8uSQGobZdh" +
            "2eV3wke7vfvdfm95CkB904dm+u+DZ3Z5/7v8zlYUgB6mDs/U3wXvmD4H039fWwpAH9OGaNrvgSOmzsPU3zWCAtDLlGGa8jvgTNPm" +
            "YtrvGUcB6Kf7UHX/frjSlPmY8jtGUwB66jpcXb8b7tR9Trp//zYUgL66DVm374WVus5L1+/ekgLQW5dh6/KdUEm3uen2vdtTAPqr" +
            "PnTVvw8q6zI/Xb6TDxSAGaoOX9Xvgk6qz1H17+MbCsAc1Yaw2vdAZ1Xnqep38QIFYJYqw1jlO2CSanNV7Xt4kwIwz+qhXP33YbIq" +
            "81XlOzhAAZhp1XAKBbje6jlb/fc5iQIw191DKhTgPko+hykAs901rEIB7qfkc4gCMN/VQysUYB0ln5gCsIerhlcowHpKPhEFYB9n" +
            "D7FQgDqUfN6mAOzlrGEWClCPks9bFID9HB1qoQB1Kfm8TAHYUzrcQgHqU/J5iQKwr3eHXChAH0o+P1IA9vbqsAsF6EfJ5ykFgJ+G" +
            "XihAX0o+31IAeDy+H36hAP0p+XxJAeBvn0NAKMAcSj7wo1+rPwC4zK8P/wEAG7H8AQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAgM7+C00hSJwYqkBDAAAAAElFTkSuQmCC";

        // Crée une image à partir d'une chaîne base64.
        private static Media.ImageSource EmbeddedClearIcon(string base64)
        {
            byte[] bytes = System.Convert.FromBase64String(base64);
            using System.IO.MemoryStream stream = new(bytes);
            Media.Imaging.BitmapImage image = new();
            image.BeginInit();
            image.CacheOption = Media.Imaging.BitmapCacheOption.OnLoad;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }

        // Teinte une image : tous les pixels opaques prennent la couleur
        // donnée (l'alpha est conservé). Une image non bitmap s'affiche
        // telle quelle, non teintée.
        private static Media.ImageSource? TintedClearIcon(Media.ImageSource? source, Brush? brush)
        {
            if (source == null) return null;
            if (source is not Media.Imaging.BitmapSource bitmap) return source;
            if (brush is not SolidColorBrush solid) return bitmap;
            Media.Imaging.FormatConvertedBitmap converted =
                new(bitmap, Media.PixelFormats.Bgra32, null, 0);
            int width = converted.PixelWidth;
            int height = converted.PixelHeight;
            int stride = width * 4;
            byte[] pixels = new byte[height * stride];
            converted.CopyPixels(pixels, stride, 0);
            Media.Color tint = solid.Color;
            for (int n = 0; n < pixels.Length; n += 4)
            {
                if (pixels[n + 3] > 0)
                {
                    pixels[n] = tint.B;
                    pixels[n + 1] = tint.G;
                    pixels[n + 2] = tint.R;
                }
            }
            Media.Imaging.BitmapSource tinted = Media.Imaging.BitmapSource.Create(
                width, height, converted.DpiX, converted.DpiY,
                Media.PixelFormats.Bgra32, null, pixels, stride);
            tinted.Freeze();
            return tinted;
        }

        // Voile gris par défaut derrière le X au survol (noir à 12 %).
        private static readonly Brush DefaultClearHoverBackground =
            new SolidColorBrush(Color.FromArgb(0x1F, 0x00, 0x00, 0x00));

        #endregion

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            if (_clearButton != null)
            {
                _clearButton.Click -= ClearButton_Click;
                _clearButton.MouseEnter -= ClearButton_MouseEnter;
                _clearButton.MouseLeave -= ClearButton_MouseLeave;
            }
            TextChanged -= TextBox_TextChanged;
            _glowBorder = Template.FindName("glowBorder", this) as Border;
            _clearButton = Template.FindName("clearButton", this) as Controls.Button;
            _clearImage = Template.FindName("clearImage", this) as Controls.Image;
            if (_clearButton != null)
            {
                _clearButton.Click += ClearButton_Click;
                _clearButton.MouseEnter += ClearButton_MouseEnter;
                _clearButton.MouseLeave += ClearButton_MouseLeave;
            }
            TextChanged += TextBox_TextChanged;
            RefreshNeon();
            RefreshClearButton();
            RefreshClearIcon();
            RefreshClearButtonBackground();
            RefreshClearButtonCornerRadius();
        }

        private void RefreshNeon()
        {
            if (_glowBorder != null)
            {
                NeonHelper.ApplyEffect(_glowBorder, Neon, NeonColor, NeonRadius);
                Effect = null; // pas de double lueur : elle est sur la couche interne
            }
            else
            {
                // Template pas encore appliqué (constructeur) : fallback temporaire
                NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
            }
        }

        #endregion

        #region Template

        private Controls.ControlTemplate BuildTemplate()
        {
            WPF.Data.RelativeSource templatedParent =
                new(WPF.Data.RelativeSourceMode.TemplatedParent);

            // Grille racine : DEUX couches superposées.
            // - "glowBorder" : le fond + la bordure du champ (c'est elle
            //   qui porte la lueur néon).
            // - le ScrollViewer PART_ContentHost : le texte, SANS effet
            //   -> reste net et lisible. (Si l'effet était sur la bordure
            //   qui contient le texte, le ClearType serait désactivé.)
            FrameworkElementFactory grid = new(typeof(Controls.Grid));
            grid.Name = "fieldGrid";
            // Deux colonnes : le texte (Star) et le bouton X (Auto, 28 px).
            // Sans ça, le X recouvrirait les derniers caractères tapés.
            FrameworkElementFactory colText = new(typeof(ColumnDefinition));
            colText.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
            FrameworkElementFactory colClear = new(typeof(ColumnDefinition));
            colClear.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
            grid.AppendChild(colText);
            grid.AppendChild(colClear);

            FrameworkElementFactory border = new(typeof(Controls.Border));
            border.Name = "glowBorder";
            border.SetValue(Controls.Grid.ColumnSpanProperty, 2);
            border.SetBinding(
                Controls.Border.BackgroundProperty,
                new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.BorderBrushProperty,
                new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.BorderThicknessProperty,
                new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.CornerRadiusProperty,
                new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });

            // PART_ContentHost : partie obligatoire de TextBoxBase.
            // C'est ce ScrollViewer qui affiche et édite le texte ;
            // sans lui (ou avec un autre nom), le champ reste vide.
            FrameworkElementFactory scroll = new(typeof(Controls.ScrollViewer));
            scroll.Name = "PART_ContentHost";
            scroll.SetValue(FrameworkElement.FocusableProperty, false);
            // Marge = le Padding du contrôle : le texte ne touche pas
            // les coins arrondis.
            scroll.SetBinding(
                FrameworkElement.MarginProperty,
                new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });


            // Texte d'aide : visible seulement quand le champ est vide
            // (trigger sur Text/Password = ""). Ne capte pas les clics :
            // on peut cliquer "à travers" pour mettre le focus dans le champ.
            // Taille = celle du texte (FontSize du contrôle), couleur =
            // WatermarkColor, toujours un peu transparente (0,6) : la couleur
            // se choisit, la transparence est fixe (pas de propriété pour ça).
            FrameworkElementFactory watermark = new(typeof(Controls.TextBlock));
            watermark.Name = "watermark";
            watermark.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            watermark.SetValue(UIElement.IsHitTestVisibleProperty, false);
            watermark.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
            // Toujours un peu transparente (0,6), comme un vrai placeholder :
            // la couleur se choisit avec WatermarkColor, la transparence est fixe.
            watermark.SetValue(UIElement.OpacityProperty, 0.6);
            watermark.SetBinding(
                FrameworkElement.MarginProperty,
                new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });
            watermark.SetBinding(
                Controls.TextBlock.TextProperty,
                new WPF.Data.Binding(nameof(Watermark)) { RelativeSource = templatedParent });
            watermark.SetBinding(
                Controls.TextBlock.ForegroundProperty,
                new WPF.Data.Binding(nameof(WatermarkColor)) { RelativeSource = templatedParent });
            watermark.SetBinding(
                Controls.TextBlock.FontSizeProperty,
                new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });
            // Aligné avec le curseur : le texte est décalé d'un Padding vers
            // la droite (le champ applique son Padding deux fois : une fois
            // par la marge du modèle, une fois en interne), alors que le
            // watermark n'en a qu'un. On lui ajoute donc un Padding à gauche
            // égal au Padding du champ, sinon le curseur tombe au milieu de
            // la première lettre du texte d'aide.
            watermark.SetBinding(
                Controls.TextBlock.PaddingProperty,
                new WPF.Data.Binding("Padding.Left")
                {
                    RelativeSource = templatedParent,
                    Converter = new DoubleToLeftMarginConverter()
                });

            // Bouton X (effacer) : à droite du champ, 28x28, dans la
            // 2e colonne. Caché par défaut (RefreshClearButton l'affiche
            // quand ShowClearButton est vrai ET que le champ n'est pas vide).
            FrameworkElementFactory clearButton = new(typeof(Controls.Button));
            clearButton.Name = "clearButton";
            clearButton.SetValue(Controls.Grid.ColumnProperty, 1);
            clearButton.SetValue(FrameworkElement.WidthProperty, 28.0);
            clearButton.SetValue(FrameworkElement.HeightProperty, 28.0);
            clearButton.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Right);
            clearButton.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            clearButton.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 4, 0));
            clearButton.SetValue(Controls.Button.TemplateProperty, BuildClearButtonTemplate());
            clearButton.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
            // Contenu du bouton : l'image du X (teintée en code).
            FrameworkElementFactory clearImage = new(typeof(Controls.Image));
            clearImage.Name = "clearImage";
            clearImage.SetValue(FrameworkElement.WidthProperty, 14.0);
            clearImage.SetValue(FrameworkElement.HeightProperty, 14.0);
            clearImage.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
            clearImage.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            clearImage.SetValue(Controls.Image.StretchProperty, Stretch.Uniform);
            clearImage.SetValue(RenderOptions.BitmapScalingModeProperty, BitmapScalingMode.HighQuality);
            clearButton.AppendChild(clearImage);

            // Le watermark est DERRIÈRE le texte : le curseur (peint par le
            // ScrollViewer) reste visible, juste devant la première lettre.
            grid.AppendChild(border);
            grid.AppendChild(watermark);
            grid.AppendChild(scroll);
            grid.AppendChild(clearButton);

            Controls.ControlTemplate template = new(typeof(TextBoxCustom));
            template.VisualTree = grid;

            // Focus clavier : bordure FocusedBorderBrush, ou BorderBrush si non définie.
            Trigger focusTrigger = new()
            {
                Property = UIElement.IsKeyboardFocusWithinProperty,
                Value = true
            };
            MultiBinding focusBinding = new() { Converter = new FirstNonNullBrushConverter() };
            focusBinding.Bindings.Add(new WPF.Data.Binding(nameof(FocusedBorderBrush)) { RelativeSource = templatedParent });
            focusBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
            focusTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BorderBrushProperty,
                TargetName = "glowBorder",
                Value = focusBinding
            });
            template.Triggers.Add(focusTrigger);

            // Champ vide : le texte d'aide apparaît.
            Trigger emptyTrigger = new()
            {
                Property = TextProperty,
                Value = ""
            };
            emptyTrigger.Setters.Add(new Setter
            {
                Property = UIElement.VisibilityProperty,
                TargetName = "watermark",
                Value = Visibility.Visible
            });
            template.Triggers.Add(emptyTrigger);

            // Désactivé : champ estompé.
            Trigger disabledTrigger = new()
            {
                Property = UIElement.IsEnabledProperty,
                Value = false
            };
            disabledTrigger.Setters.Add(new Setter
            {
                Property = UIElement.OpacityProperty,
                TargetName = "fieldGrid",
                Value = 0.5
            });
            template.Triggers.Add(disabledTrigger);

            return template;
        }

        // Template du bouton X : une bordure (le fond de survol, posé en
        // code) + le contenu (l'image du X). Le CornerRadius suit celui
        // du champ (RefreshClearButtonCornerRadius), pas un cercle fixe.
        private static Controls.ControlTemplate BuildClearButtonTemplate()
        {
            FrameworkElementFactory border = new(typeof(Controls.Border));
            border.Name = "clearButtonBorder";
            border.SetValue(Controls.Border.BackgroundProperty, Media.Brushes.Transparent);
            border.SetValue(Controls.Border.CornerRadiusProperty, new CornerRadius(1000));

            FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
            presenter.SetBinding(
                Controls.ContentPresenter.ContentProperty,
                new WPF.Data.Binding("Content")
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
            presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

            border.AppendChild(presenter);
            Controls.ControlTemplate template = new(typeof(Controls.Button));
            template.VisualTree = border;
            return template;
        }

        // Visibilité du X : seulement si ShowClearButton est vrai ET que
        // le champ n'est pas vide.
        private void RefreshClearButton()
        {
            if (_clearButton == null) return;
            _clearButton.Visibility = ShowClearButton && !string.IsNullOrEmpty(Text)
                ? Visibility.Visible : Visibility.Collapsed;
        }

        // Couleur du X (teinte). Au survol, ClearIconHoverColor gagne.
        private void RefreshClearIcon()
        {
            if (_clearImage == null) return;
            Brush? couleur = _isClearHovered && ClearIconHoverColor != null ? ClearIconHoverColor : ClearIconColor;
            _clearImage.Source = TintedClearIcon(ClearIcon, couleur);
            _clearImage.Visibility = ClearIcon == null ? Visibility.Collapsed : Visibility.Visible;
        }

        // Fond derrière le X au survol (voile gris par défaut).
        private void RefreshClearButtonBackground()
        {
            RefreshClearButtonCornerRadius();
            if (_clearButtonBorder == null) return;
            _clearButtonBorder.Background = _isClearHovered
                ? (ClearIconHoverBackground ?? DefaultClearHoverBackground)
                : Media.Brushes.Transparent;
        }

        // Le survol suit les coins arrondis du champ.
        private void RefreshClearButtonCornerRadius()
        {
            EnsureClearButtonBorder();
            if (_clearButtonBorder != null)
                _clearButtonBorder.CornerRadius = CornerRadius;
        }

        // La bordure du bouton n'existe que quand son template est appliqué
        // (après OnApplyTemplate) : on la cherche paresseusement.
        private void EnsureClearButtonBorder()
        {
            _clearButtonBorder ??= _clearButton?.Template?.FindName("clearButtonBorder", _clearButton) as Controls.Border;
        }

        // Clic sur le X : on efface le texte et on remet le focus.
        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            Text = string.Empty;
            Focus();
        }

        private void ClearButton_MouseEnter(object sender, WPF.Input.MouseEventArgs e)
        {
            _isClearHovered = true;
            RefreshClearIcon();
            RefreshClearButtonBackground();
        }

        private void ClearButton_MouseLeave(object sender, WPF.Input.MouseEventArgs e)
        {
            _isClearHovered = false;
            RefreshClearIcon();
            RefreshClearButtonBackground();
        }

        // Le texte a changé (tapé, collé, effacé) : le X apparaît/disparaît.
        private void TextBox_TextChanged(object sender, Controls.TextChangedEventArgs e)
        {
            RefreshClearButton();
        }

        #endregion
    }

    #endregion

    #region PasswordBoxCustom

    /// <summary>
    /// PasswordBox classique avec coins arrondis (CornerRadius) et bordure
    /// qui change au focus (FocusedBorderBrush).
    /// NOTE : PasswordBox est une classe SCELLÉE en WPF — on ne peut pas
    /// en hériter (erreur CS0509 : "cannot derive from sealed type").
    /// Ce contrôle est donc un wrapper : il hérite de Control et contient
    /// un vrai PasswordBox dans son template.
    /// Bonus par rapport au PasswordBox classique : Password est exposé
    /// comme DependencyProperty, donc BINDABLE en XAML (le PasswordBox
    /// d'origine ne le permet pas, par sécurité). PasswordChar et MaxLength
    /// sont relayés au champ interne.
    /// </summary>
    public class PasswordBoxCustom : Control
    {
        #region Dependency Properties

        /// <summary>
        /// Le mot de passe. Bindable (contrairement au PasswordBox d'origine).
        /// Synchronisé dans les deux sens avec le champ interne.
        /// </summary>
        public static readonly DependencyProperty PasswordProperty =
            DependencyProperty.Register(
                nameof(Password),
                typeof(string),
                typeof(PasswordBoxCustom),
                new PropertyMetadata(string.Empty, OnPasswordChanged));

        /// <summary>
        /// Coins arrondis du champ. 0 = rectangle vif.
        /// </summary>
        public static readonly DependencyProperty CornerRadiusProperty =
            DependencyProperty.Register(
                nameof(CornerRadius),
                typeof(CornerRadius),
                typeof(PasswordBoxCustom),
                new PropertyMetadata(new CornerRadius(10)));

        /// <summary>
        /// Couleur de la bordure quand le champ a le focus (clavier).
        /// null (défaut) = garde BorderBrush.
        /// </summary>
        public static readonly DependencyProperty FocusedBorderBrushProperty =
            DependencyProperty.Register(
                nameof(FocusedBorderBrush),
                typeof(Brush),
                typeof(PasswordBoxCustom),
                new PropertyMetadata(null));

        /// <summary>
        /// Texte d'aide affiché quand le champ est vide (ex. "Mot de passe").
        /// Vide (défaut) = pas de texte d'aide.
        /// </summary>
        public static readonly DependencyProperty WatermarkProperty =
            DependencyProperty.Register(
                nameof(Watermark),
                typeof(string),
                typeof(PasswordBoxCustom),
                new PropertyMetadata(""));

        /// <summary>
        /// Couleur du texte d'aide. Défaut : gris #FF808080.
        /// (Couleur pleine, sans opacité : c'est elle qui fait la
        /// différence avec le texte tapé.)
        /// </summary>
        public static readonly DependencyProperty WatermarkColorProperty =
            DependencyProperty.Register(
                nameof(WatermarkColor),
                typeof(Brush),
                typeof(PasswordBoxCustom),
                new PropertyMetadata(new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#FF808080"))));

        /// <summary>
        /// Caractère affiché à la place de chaque lettre. Défaut : • (rond plein).
        /// </summary>
        public static readonly DependencyProperty PasswordCharProperty =
            DependencyProperty.Register(
                nameof(PasswordChar),
                typeof(char),
                typeof(PasswordBoxCustom),
                new PropertyMetadata('●'));

        /// <summary>
        /// Longueur max du mot de passe (0 = illimitée).
        /// </summary>
        public static readonly DependencyProperty MaxLengthProperty =
            DependencyProperty.Register(
                nameof(MaxLength),
                typeof(int),
                typeof(PasswordBoxCustom),
                new PropertyMetadata(0));

        public static readonly DependencyProperty NeonProperty =
            DependencyProperty.Register(
                nameof(Neon),
                typeof(bool),
                typeof(PasswordBoxCustom),
                new PropertyMetadata(false, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonRadiusProperty =
            DependencyProperty.Register(
                nameof(NeonRadius),
                typeof(double),
                typeof(PasswordBoxCustom),
                new PropertyMetadata(20.0, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonColorProperty =
            DependencyProperty.Register(
                nameof(NeonColor),
                typeof(Media.Color),
                typeof(PasswordBoxCustom),
                new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));
        #endregion

        #region Propriétés

        public string Password
        {
            get => (string)GetValue(PasswordProperty);
            set => SetValue(PasswordProperty, value);
        }

        public CornerRadius CornerRadius
        {
            get => (CornerRadius)GetValue(CornerRadiusProperty);
            set => SetValue(CornerRadiusProperty, value);
        }

        public Brush FocusedBorderBrush
        {
            get => (Brush)GetValue(FocusedBorderBrushProperty);
            set => SetValue(FocusedBorderBrushProperty, value);
        }

        public string Watermark
        {
            get => (string)GetValue(WatermarkProperty);
            set => SetValue(WatermarkProperty, value);
        }

        public Brush WatermarkColor
        {
            get => (Brush)GetValue(WatermarkColorProperty);
            set => SetValue(WatermarkColorProperty, value);
        }

        public char PasswordChar
        {
            get => (char)GetValue(PasswordCharProperty);
            set => SetValue(PasswordCharProperty, value);
        }

        public int MaxLength
        {
            get => (int)GetValue(MaxLengthProperty);
            set => SetValue(MaxLengthProperty, value);
        }

        public bool Neon
        {
            get => (bool)GetValue(NeonProperty);
            set => SetValue(NeonProperty, value);
        }

        public Media.Color NeonColor
        {
            get => (Media.Color)GetValue(NeonColorProperty);
            set => SetValue(NeonColorProperty, value);
        }

        public double NeonRadius
        {
            get => (double)GetValue(NeonRadiusProperty);
            set => SetValue(NeonRadiusProperty, value);
        }

        #endregion

        #region Champs

        private Controls.PasswordBox? _innerPwd;

        // Bordure du champ, pour la lueur néon (voir RefreshNeon).
        private Border? _glowBorder;

        // Garde anti-boucle : quand on copie la valeur dans le champ interne,
        // PasswordChanged se redéclenche — sans ce flag, ça se recopierait
        // en boucle (voir PasswordRevealCustom).
        private bool _isSyncing;

        #endregion

        #region Constructeur

        public PasswordBoxCustom()
        {
            // Le champ interne est l'arrêt Tab (pas le wrapper) : une
            // seule tabulation pour entrer dans le champ, comme un
            // PasswordBox normal. (Affectation directe : c'est du
            // comportement, pas une valeur qu'un Style devrait poser.)
            Focusable = false;

            // Taille de base + bordure + fond comme le PasswordBox d'origine :
            // sans ça, le contrôle apparaît minuscule, sans bordure et sans
            // fond (Control n'a pas de BorderBrush/BorderThickness/Background
            // par défaut). Posés avec SetCurrentValue : un Style ou une valeur
            // en XAML reprend le dessus normalement.
            SetCurrentValue(BackgroundProperty, Media.Brushes.White);
            SetCurrentValue(BorderBrushProperty, new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FFABADB3")));
            SetCurrentValue(BorderThicknessProperty, new Thickness(1));
            SetCurrentValue(MinWidthProperty, 200.0);
            SetCurrentValue(MinHeightProperty, 32.0);

            // Mêmes défauts neutres que TextBoxCustom (voir son constructeur).
            SetCurrentValue(PaddingProperty, new Thickness(8, 2, 8, 2));
            SetCurrentValue(VerticalContentAlignmentProperty, VerticalAlignment.Center);
            // Texte noir par défaut : le fond du champ est blanc par défaut,
            // donc le texte (et le curseur, et les points du mot de passe)
            // doit être sombre, sinon il est invisible dans une fenêtre
            // sombre (Foreground clair hérité sur fond blanc). Posé avec
            // SetValue (valeur locale) : SetCurrentValue perd contre
            // l'héritage, il fallait écrire Foreground="Black" en XAML
            // pour le corriger. Un attribut en XAML reprend le dessus
            // (posé après le constructeur) ; un Setter de Style, non.
            SetValue(ForegroundProperty, Media.Brushes.Black);

            Template = BuildTemplate();
            RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
        }

        #endregion

        #region Callbacks

        private static void OnPasswordChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is PasswordBoxCustom c)
            {
                c.SyncPasswordToInner();
            }
        }


        private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is PasswordBoxCustom pwd)
            {
                pwd.RefreshNeon();
            }
        }

        #endregion

        #region Synchronisation

        /// <summary>
        /// Copie Password dans le champ interne (si différent).
        /// Appelé quand Password change en code et au chargement du template.
        /// </summary>
        private void SyncPasswordToInner()
        {
            if (_isSyncing) return;
            _isSyncing = true;
            try
            {
                string pwd = Password ?? string.Empty;
                if (_innerPwd != null && _innerPwd.Password != pwd)
                {
                    _innerPwd.Password = pwd;
                }
            }
            finally
            {
                _isSyncing = false;
            }
        }

        private void InnerPwd_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (_isSyncing) return;
            if (_innerPwd == null) return;
            _isSyncing = true;
            try
            {
                Password = _innerPwd.Password;
            }
            finally
            {
                _isSyncing = false;
            }
        }


        #endregion

        #region Néon (lueur sur la bordure, texte net)

        private void RefreshNeon()
        {
            if (_glowBorder != null)
            {
                NeonHelper.ApplyEffect(_glowBorder, Neon, NeonColor, NeonRadius);
                Effect = null; // pas de double lueur : elle est sur la couche interne
            }
            else
            {
                // Template pas encore appliqué (constructeur) : fallback temporaire
                NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
            }
        }

        #endregion

        #region Template

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            // On se désabonne d'abord (sécurité si le template est réappliqué).
            if (_innerPwd != null) _innerPwd.PasswordChanged -= InnerPwd_PasswordChanged;

            _innerPwd = Template.FindName("innerPwd", this) as Controls.PasswordBox;
            _glowBorder = Template.FindName("glowBorder", this) as Border;

            if (_innerPwd != null) _innerPwd.PasswordChanged += InnerPwd_PasswordChanged;

            // État initial : la valeur posée en XAML/code avant le
            // chargement doit remplir le champ interne.
            SyncPasswordToInner();
            RefreshNeon();
        }

        /// <summary>
        /// Largeur désirée : si le conteneur ne donne pas de largeur
        /// (Canvas, colonne Auto, StackPanel...), la largeur désirée
        /// serait celle du mot de passe et le champ grandirait à chaque
        /// lettre tapée. On plafonne à MinWidth (200 par défaut) : le
        /// champ garde sa taille et le texte défile dedans, comme un
        /// PasswordBox classique dans une grille.
        /// </summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            Size size = base.MeasureOverride(availableSize);

            if (double.IsInfinity(availableSize.Width))
            {
                size.Width = MinWidth;
            }
            return size;
        }

        private Controls.ControlTemplate BuildTemplate()
        {
            WPF.Data.RelativeSource templatedParent =
                new(WPF.Data.RelativeSourceMode.TemplatedParent);

            // Bordure externe : c'est elle qui porte Background,
            // BorderBrush, BorderThickness et CornerRadius. Le champ
            // interne est transparent et sans bordure.
            // Grille racine : "glowBorder" (fond + bordure, porte la
            // lueur néon) derrière le champ interne (texte net).
            FrameworkElementFactory grid = new(typeof(Controls.Grid));
            grid.Name = "fieldGrid";

            FrameworkElementFactory border = new(typeof(Controls.Border));
            border.Name = "glowBorder";
            border.SetBinding(
                Controls.Border.BackgroundProperty,
                new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.BorderBrushProperty,
                new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.BorderThicknessProperty,
                new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.CornerRadiusProperty,
                new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });


            FrameworkElementFactory innerPwd = new(typeof(Controls.PasswordBox));
            innerPwd.Name = "innerPwd";
            innerPwd.SetValue(Controls.Control.BackgroundProperty, Media.Brushes.Transparent);
            innerPwd.SetValue(Controls.Control.BorderThicknessProperty, new Thickness(0));
            innerPwd.SetBinding(
                Controls.Control.ForegroundProperty,
                new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
            innerPwd.SetBinding(
                Controls.Control.FontFamilyProperty,
                new WPF.Data.Binding(nameof(FontFamily)) { RelativeSource = templatedParent });
            innerPwd.SetBinding(
                Controls.Control.FontSizeProperty,
                new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });
            innerPwd.SetBinding(
                Controls.Control.FontStyleProperty,
                new WPF.Data.Binding(nameof(FontStyle)) { RelativeSource = templatedParent });
            innerPwd.SetBinding(
                Controls.Control.FontWeightProperty,
                new WPF.Data.Binding(nameof(FontWeight)) { RelativeSource = templatedParent });
            innerPwd.SetBinding(
                Controls.Control.FontStretchProperty,
                new WPF.Data.Binding(nameof(FontStretch)) { RelativeSource = templatedParent });
            // Marge = le Padding du contrôle (le texte ne touche pas les
            // coins) ; Padding interne à 0 pour ne pas le compter 2 fois.
            innerPwd.SetBinding(
                FrameworkElement.MarginProperty,
                new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });
            innerPwd.SetValue(Controls.Control.PaddingProperty, new Thickness(0));
            innerPwd.SetBinding(
                Controls.Control.VerticalContentAlignmentProperty,
                new WPF.Data.Binding(nameof(VerticalContentAlignment)) { RelativeSource = templatedParent });
            innerPwd.SetBinding(
                Controls.Control.HorizontalContentAlignmentProperty,
                new WPF.Data.Binding(nameof(HorizontalContentAlignment)) { RelativeSource = templatedParent });
            innerPwd.SetBinding(
                Controls.PasswordBox.PasswordCharProperty,
                new WPF.Data.Binding(nameof(PasswordChar)) { RelativeSource = templatedParent });
            innerPwd.SetBinding(
                Controls.PasswordBox.MaxLengthProperty,
                new WPF.Data.Binding(nameof(MaxLength)) { RelativeSource = templatedParent });


            // Texte d'aide : visible seulement quand le champ est vide
            // (trigger sur Text/Password = ""). Ne capte pas les clics :
            // on peut cliquer "à travers" pour mettre le focus dans le champ.
            // Taille = celle du texte (FontSize du contrôle), couleur =
            // WatermarkColor, toujours un peu transparente (0,6) : la couleur
            // se choisit, la transparence est fixe (pas de propriété pour ça).
            FrameworkElementFactory watermark = new(typeof(Controls.TextBlock));
            watermark.Name = "watermark";
            watermark.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            watermark.SetValue(UIElement.IsHitTestVisibleProperty, false);
            watermark.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
            // Toujours un peu transparente (0,6), comme un vrai placeholder :
            // la couleur se choisit avec WatermarkColor, la transparence est fixe.
            watermark.SetValue(UIElement.OpacityProperty, 0.6);
            watermark.SetBinding(
                FrameworkElement.MarginProperty,
                new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });
            watermark.SetBinding(
                Controls.TextBlock.TextProperty,
                new WPF.Data.Binding(nameof(Watermark)) { RelativeSource = templatedParent });
            watermark.SetBinding(
                Controls.TextBlock.ForegroundProperty,
                new WPF.Data.Binding(nameof(WatermarkColor)) { RelativeSource = templatedParent });
            watermark.SetBinding(
                Controls.TextBlock.FontSizeProperty,
                new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });
            // Aligné avec le curseur : le champ interne a Margin = Padding
            // et Padding = 0, donc son texte est à 1x Padding. Le watermark
            // a la même marge (Margin = Padding) et pas de Padding : il
            // commence exactement au même endroit. (Le Padding.Left ajouté
            // en v16 le poussait à 2x Padding, trop à droite — retiré.)

            // Le watermark est DERRIÈRE le champ : les points du mot de passe
            // et le curseur peignent par-dessus, toujours visibles.
            grid.AppendChild(border);
            grid.AppendChild(watermark);
            grid.AppendChild(innerPwd);

            Controls.ControlTemplate template = new(typeof(PasswordBoxCustom));
            template.VisualTree = grid;

            // Focus clavier : bordure FocusedBorderBrush, ou BorderBrush si non définie.
            Trigger focusTrigger = new()
            {
                Property = UIElement.IsKeyboardFocusWithinProperty,
                Value = true
            };
            MultiBinding focusBinding = new() { Converter = new FirstNonNullBrushConverter() };
            focusBinding.Bindings.Add(new WPF.Data.Binding(nameof(FocusedBorderBrush)) { RelativeSource = templatedParent });
            focusBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
            focusTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BorderBrushProperty,
                TargetName = "glowBorder",
                Value = focusBinding
            });
            template.Triggers.Add(focusTrigger);

            // Champ vide : le texte d'aide apparaît.
            Trigger emptyTrigger = new()
            {
                Property = PasswordProperty,
                Value = ""
            };
            emptyTrigger.Setters.Add(new Setter
            {
                Property = UIElement.VisibilityProperty,
                TargetName = "watermark",
                Value = Visibility.Visible
            });
            template.Triggers.Add(emptyTrigger);

            // Désactivé : champ estompé.
            Trigger disabledTrigger = new()
            {
                Property = UIElement.IsEnabledProperty,
                Value = false
            };
            disabledTrigger.Setters.Add(new Setter
            {
                Property = UIElement.OpacityProperty,
                TargetName = "fieldGrid",
                Value = 0.5
            });
            template.Triggers.Add(disabledTrigger);

            return template;
        }

        #endregion
    }

    #endregion

    #region PasswordRevealCustom

    /// <summary>
    /// Champ mot de passe 2-en-1 : un PasswordBox + un TextBox + un bouton
    /// œil dans un seul contrôle. L'œil (ou IsPasswordRevealed en code)
    /// bascule entre masqué (PasswordBox, caractères •) et visible (TextBox,
    /// texte en clair). Toutes les propriétés visuelles (Background,
    /// Foreground, BorderBrush, CornerRadius, taille de police...) sont
    /// portées par le contrôle lui-même et appliquées aux DEUX champs :
    /// elles restent donc identiques malgré le switch (ex : Background
    /// rouge en mode texte = rouge aussi en mode mot de passe).
    /// Exemple d'usage :
    ///   &lt;custom:PasswordRevealCustom Password="{Binding MotDePasse}"
    ///       IsPasswordRevealed="False" CornerRadius="10" Height="42" /&gt;
    /// </summary>
    public class PasswordRevealCustom : Control
    {
        #region Images intégrées (base64)

        // Les deux icônes œil sont INTÉGRÉES au fichier (base64) : aucun
        // fichier externe, aucun dossier /Image/ requis — le contrôle est
        // autonome, le .cs voyage seul. Les PNG d'origine de Samuel (noirs
        // sur fond transparent) sont encodés tels quels ; RevealImage /
        // HideImage restent modifiables en XAML pour mettre d'autres images.
        // Pour régénérer ces chaînes à partir d'autres PNG, en PowerShell :
        //   [Convert]::ToBase64String([IO.File]::ReadAllBytes("C:\chemin\image.png"))

        private const string RevealImageBase64 =
            "iVBORw0KGgoAAAANSUhEUgAAAwwAAAIfCAYAAADdSlv6AAAQAElEQVR4Aezdi5XctrIo0LkvQjsDOwM7AskR2BnYGdihvQzu7ZJE" +
            "TU+rP/wARAHYZw3UM90kULVBgCzpyPp/b/5HgAABAgQIECBAgACBBwIKhgcw3ibQn4CICRAgQIAAAQLlBRQM5U31SIAAAQIEjgk4" +
            "mwABAokEFAyJJkMoBAgQIECAAAECYwmMkI2CYYRZlAMBAgQIECBAgACBSgIKhkqwuu1NQLwECBAgQIAAAQL3BBQM91S8R4AAAQL9" +
            "CoicAAECBIoKKBiKcuqMAAECBAgQIECglIB+cggoGHLMgygIECBAgAABAgQIpBRQMKSclt6CEi8BAgQIECBAgMCoAgqGUWdWXgQI" +
            "ENgj4BwCBAgQIHAjoGC4AfEjAQIECBAgQGAEATkQKCWgYCglqR8CBAgQIECAAAECAwooGJpPqgAIECBAgAABAgQI5BVQMOSdG5ER" +
            "INCbgHgJECBAgMCAAgqGASdVSgQIECBAgMAxAWcTIPAuoGB4t/AdAQIECBAgQIAAAQI3Ap0XDDfZ+JEAAQIECBAgQIAAgaICCoai" +
            "nDojQGC3gBMJECBAgACBlAIKhpTTIigCBAgQINCvgMgJEBhLQMEw1nzKhgABAgQIECBAgEApgS/9KBi+MPiFAAECBAgQIECAAIF7" +
            "AgqGeyreI9CbgHgJECBAgAABApUEFAyVYHVLgAABAgT2CDiHAAEC2QQUDNlmRDwECBAgQIAAAQIjCAyTg4JhmKmUCAECBAgQIECA" +
            "AIHyAgqG8qZ67E1AvAQIECBAgAABAg8FFAwPaXxAgAABAr0JiJcAAQIEygsoGMqb6pEAAQIECBAgQOCYgLMTCSgYEk2GUAgQIECA" +
            "AAECBAhkE1AwZJuR3uIRLwECBAgQIECAwNACCoahp1dyBAgQWC/gSAIECBAgcE9AwXBPxXsECBAgQIAAgX4FRE6gqICCoSinzggQ" +
            "IECAAAECBAiMJaBgaDmfxiZAgAABAgQIECCQXEDBkHyChEeAQB8CoiRAgAABAqMKKBhGnVl5ESBAgAABAnsEnEOAwI2AguEGxI8E" +
            "CBAgQIAAAQIECLwL9FswvOfgOwIECBAgQIAAAQIEKgkoGCrB6pYAgfUCjiRAgAABAgTyCigY8s6NyAgQIECAQG8C4iVAYEABBcOA" +
            "kyolAgQIECBAgAABAscE3s9WMLxb+I4AAQIECBAgQIAAgRsBBcMNiB8J9CYgXgIECBAgQIBATQEFQ01dfRMgQIAAgfUCjiRAgEBK" +
            "AQVDymkRFAECBAgQIECAQL8CY0WuYBhrPmVDgAABAgQIECBAoKiAgqEop856ExAvAQIECBAgQIDAcwEFw3MfnxIgQIBAHwKiJECA" +
            "AIFKAgqGSrC6JUCAAAECBAgQ2CPgnGwCCoZsMyIeAgQIECBAgAABAokEFAyJJqO3UMRLgAABAgQIECAwvoCCYfw5liEBAgReCfic" +
            "AAECBAg8FFAwPKTxAQECBAgQIECgNwHxEigvoGAob6pHAgQIECBAgAABAsMIKBgaTaVhCRAgQIAAAQIECPQgoGDoYZbESIBAZgGx" +
            "ESBAgACBoQUUDENPr+QIECBAgACB9QKOJEDgnoCC4Z6K9wgQIECAAAECBAgQ+CLQZcHwJXK/ECBAgAABAgQIECBQXUDBUJ3YAAQI" +
            "PBHwEQECBAgQIJBcQMGQfIKER4AAAQIE+hAQJQECowooGEadWXkRIECAAAECBAgQ2CNwc46C4QbEjwQIECBAgAABAgQIvAsoGN4t" +
            "fEegNwHxEiBAgAABAgSqCygYqhMbgAABAgQIvBLwOQECBPIKKBjyzo3ICBAgQIAAAQIEehMYMF4Fw4CTKiUCBAgQIECAAAECpQQU" +
            "DKUk9dObgHgJECBAgAABAgRWCCgYViA5hAABAgQyC4iNAAECBGoKKBhq6uqbAAECBAgQIEBgvYAjUwooGFJOi6AIECBAgAABAgQI" +
            "5BBQMOSYh96iEC8BAmMJfBorHdkQIECAQEkBBUNJTX0RIECgvMD/Xrqs2N6i788Vxrh06YsAAQIERhBQMIwwi3IgQKBHgXhQX9N6" +
            "zC1iXpNbHBPHagQIlBDQB4FKAgqGSrC6JUBgaoG/L9nHw/CzdjnE10XgmdHy2eUwXwQIECDQSkDBcL68EQkQGEdgeaC9ff1lnBRT" +
            "ZHLru/ycIjhBECBAYHQBBcPoMyw/AgRKCCwPqDevJbrWxwGB2/lYfj7QpVMJECBA4FZAwXAr4mcCBGYWWB44b19nNukx99v5W37u" +
            "MRcxnyVgHAIEHgooGB7S+IAAgQkElgfJ5XWClKdOcZnn5XVqDMkTIEBgrUBvBcPavBxHgACBW4HlIfH69fYYP88lcH0tLN/PJSBb" +
            "AgQIrBBQMKxAcggBAjUEqvYZ/xDZ8gC4vFYdUOfDCCzXy/XrMMlJhAABAnsEFAx71JxDgEBGgesHvPiHyDLGKKY+Ba6vrfhP5vaZ" +
            "Rc2o9U2AwNACCoahp1dyBIYWuH6Ii++HTlZyaQTiP5kb19t1SxOcQAgQIHBU4N75CoZ7Kt4jQCCjwPUDWnyfMUYxzSkQ1+PS5hSQ" +
            "NQECQwsoGIaeXsmNKzBFZrd/D2GKpCXZvcBSOCyv3SckAQIECCgYXAMECGQSWB6y4tXfQ8g0M2LZKxDX8tLu9+FdAgQIJBdQMCSf" +
            "IOERmEBgeZiK1wnSleLEAnGNX7eJKaROYEyBUbNSMIw6s/IikFfg+oEpvs8bqcgI1BWI639pdUfSOwECBA4IKBgO4Dm1VwFxNxBY" +
            "HoritcHwhiSQXiDWxtLSBytAAgTmElAwzDXfsiVwpsDy8BOvZ45rrJkExsw11szSxsxQVgQIdCWgYOhqugRLIL3A8pATr+mDFSCB" +
            "DgRiLS2tg3CFSGC/gDPzCigY8s6NyAj0JOCBpqfZEmuvAss6i9decxA3AQIdCigYOpy0tiEbncAXAf9GwhcGvxBoJhBFw9KaBWFg" +
            "AgTmEFAwzDHPsiRQSmB5QPFvJJQSbdmPsUcRWNbln6MkJA8CBHIJKBhyzYdoCGQUWB5G4jVjfGIiQOCrwG+Xl1in0S7f+ppJQK4E" +
            "agooGGrq6ptAvwLxwLG0frMQOYF5BZb1G6/zKsicAIEiAgqGIoxrO3EcgfQC8XARLX2gAiRAYLVArOloq09wIAECBK4FFAzXGr4n" +
            "MK9APExEm1dga+aOJ9CfQKzxaP1FLmICBJoKKBia8hucQFOBeHBYWtNADE6AwKkCy7qP11MHzjqYuAgQeC6gYHju41MCIwrEQ0K0" +
            "EXOTEwEC2wRiL1jatjMdTYDANAIdFQzTzIlECdQQWB4I4rVG//okQKB/gdgfovWfiQwIECgqoGAoyqkzAukE4uYfLVdgoiFAILNA" +
            "7BnR/LsOmWdJbAROFFAwnIhtKAInCcSNfmknDWkYAgQGFFj17zoMmLeUCBC4EVAw3ID4kUDHAoqEjidP6ASSC9hfkk+Q8AgUEHjY" +
            "hYLhIY0PCHQh8PclSjfyC4IvAgROEVj2m3g9ZUCDECDQXkDB0H4OREBgm8D70XHD/uX9R99NLPA/l9zPbP9cxvNFIPYgCgQITCCg" +
            "YJhgkqU4lEDcoJc2VGKSuSvw3+XdNYXA5bBTv369jJYxrktYfX0NEO2yH8XrAOlIgQCBewIKhnsq3iOQTyBuxtHyRSaiUgL3HsB/" +
            "LtV5o37u5dQoFMOeIBB7VLQThjIEgXQCQwekYBh6eiU3gEDcfKMNkIoUrgRmfpCeOferS2Dob2PPijZ0kpIjMJOAgmGm2Zbr21s/" +
            "BnGzjdZPxCJ9JnD7kPzs2Bk/u/X5PCPCgDnHHhZtwNSkRGAuAQXDXPMt2/wCcXONlj9SET4SuH34jZ8fHev9+wJ/XN4Ot+t2eevj" +
            "l5+6EYg9LVo3AQuUAIGPAgqGjx5+ItBKIG6m0VqNb9xjAh5sj/mtOZvxGqXcx8QeFy13lKJrIWDM5AIKhuQTJLzhBeLmGW34RAdL" +
            "8PrhNb4fLL306YT5dUsfsAA/CMSeF+3Dm34gQCCvgIIh79zki0xEJQXiZhmtZJ/6qivgAbWu75Hezc0RvXbnxh4YrV0ERiZAYJWA" +
            "gmEVk4MIFBOIm2O0Yh3qqLrA8jBafaAzBxh4rGW+4t+wGDjNoVKLPTHaUElJhsBIAgqGkWZTLpkF4mYYLXOMYnsXWB464/X9Xd/1" +
            "JBD/hkXMX7Se4p451tgjo81ssCd35xCoLqBgqE5sgMkF4uYXbXKGbtKPh8to3QQs0FUCMadLW3WCg5oKxJ4ZrWkQBidA4F1AwfBu" +
            "Ufc7vc8mEDe7aLPl3WO+y4NkvPYYv5i3CcQ8R9t2lqNbCMQeGq3F2MYkQOBKQMFwheFbAgUE4uYWrUBXuqgoEA+MS9s8jBOGEFjm" +
            "P16HSGjgJGJPjTZwilIjkFtAwZB7fkTXj0DczKL1E/GckcbDYbQ5s5f1I4G4JqI9+tz7OQRij41WMhp9ESCwQkDBsALJIQSeCMTN" +
            "K9qTQ3yUQCAeBqMlCEUIiQXiGomWOEShXQRiz412+dYXAQJnCPRRMJwhYQwC2wTiZhVt21mOPlsgHv6inT2u8foWiGsmWt9ZjB99" +
            "7MHRxs9UhgQaCygYGk+A4bsUcIM6MG0nnRoPe9FOGs4wgwrENRRt0PSGSSv25D+HyUYiBBIKKBgSToqQ0grETSla2gAF9hYPd9FQ" +
            "ECgpENdUtJJ9jtBXphx+uwRjf74g+CJQQ0DBUENVn6MJxE0o2mh5jZRPPMxFGyknueQTiGssWr7IRLQIxF4dbfnZKwECqwSeH6Rg" +
            "eO7j07kF/r6k78ZzQUj+5QEu+QQNGJ5rLv+kxt79b/4wRUigDwEFQx/zJMrzBeJm88v5wz4f0affBeKBbWnf3/QNgRMFlusvXk8c" +
            "1lAbBH66HBt7+eXFFwECRwQUDEf0nDuiQNxcoo2Y2yg5eUAbZSbHyWPPNTlO9vkziT09Wv5IRUggqYCCIenECOt0gbiZRDt9YAOu" +
            "FoiHsmirT3AggRMF4tqMduKQhtooEHt8tI2nOZzAK4HxP1cwjD/HMnwt4Aby2qjlEfEQFq1lDMYmsFYgrtVoa4933PkCsef7z7Ce" +
            "727EjgUUDB1PntC3Cdw5Om4a0e585K0kAh68kkyEMDYLuHY3k516gv8M66ncButdQMHQ+wyKf49AFAnR9pzrnHME4mEr2jmjGaU3" +
            "gV7ijWs4Wi/xzhhn3AuizZi7nAmsFlAwrKZy4CACbgz5J9IDVv45EuE2Adf0Nq8WR7s3tFD/MqZfehBQMPQwS2IsIRA3g2gl+tJH" +
            "HYF4qIpWp3e9EmgrENd2tLZRGP2ZQNwjoj07xmcEphRQMEw57duT7viM2PyjdZzCFKF7kJpimiV5EXCtXxCSf8U9I1ryMIVH4DwB" +
            "BcN51kY6X8CGf7751hH/uZzgAeqCcOKXodoLxDUfrX0kIngm4B7yTMdnUwkoGKaa7mmSjU0+2jQJd5poPDD92mnswiZQQiDWQIl+" +
            "9FFPIO4l0eqNcKhnU4ZH4AAAEABJREFUJxM4R0DBcI6zUc4RiE092jmjGeWIgAelI3rOHUkg1sJfIyU0aC5xb4k2aHrSIvBcQMHw" +
            "3KfIpzo5RcBGfgrz4UHi4Sja4Y50QGAggd8vuVgXF4QOvtxrOpgkIZYXUDCUN9XjuQKxeUc7d1Sj7REY4YFoT97OIbBWwBpZK9X2" +
            "uLjnRGsbhdEJnCigYDgR21DFBWzYxUmrdehBqBqtjgcTsFZOm9DDA7kHHSbUQS8CCoZeZkqc1wKxSUe7fs/3eQU8AOWdG5HlFLBm" +
            "cs7LvajiXhTt3mfeIzCMQPqCYRhpiZQSsDGXkjynHw8+5zgbZTyBWDvRxstszIzcm8acV1l9E1AwfIPwkl4gNuNo6QMV4BeBeNCJ" +
            "9uWHb794IUBgu4B1tN2s1Rlxj4rWanzjEqgmoGCoRqvjQgKx+UYr1J1uThDwgHMCsiGmEki4pqby35ps3LOibT3P8QTSCigY0k6N" +
            "wC4CNtwLQmdfHmw6mzDhdiNgbXUzVd8DdQ/7TuGb1AIrglMwrEBySBMBG20T9kODeqA5xOdkAi8FYo1Fe3mgA9IIxL0sWpqABEJg" +
            "j4CCYY+ac2oKxMYareYYPfadPWYPMdlnSHwjCVhv/c2m+1p/cybiKwEFwxWGb5sL2FCbT8GuADy87GJz0rwCRTK37oowntpJ3OOi" +
            "nTqowQiUEFAwlFDUx1GB2ECjHe3H+ecKxANLtHNHNRoBAouA9bdI9PXqftfXfD2PdpJPFQyTTHTiNG2ciSfnSWgeVJ7g+IjAiQLW" +
            "4onYBYeKe1+0gl3qikA9AQVDPVs9PxeIjTLa86PKfKqXsgIeUMp66o3AUQFr8qhgu/PdB9vZG3mDgIJhA5ZDiwnYIItRnt6RB5PT" +
            "yQ34UcBPDwSszQcwHbztntjBJM0eooJh9ivg3PxjU4x27qhGKyXggaSUpH4I1BGwRuu4ntFr3BujnTFWnjFE0o2AgqGbqeo+UBth" +
            "31PoQaTv+RP9PALWat9z7V7Z9/wNG72CYdipLZbY0Y5i84t2tB/ntxPwANLO3sgE9ghYs3vU8pwT98xoeSISyfQCCobpL4GqADa8" +
            "qryndO7B4xTmswYxzkQC1m7/k+0e2v8cDpOBgmGYqUyXiI0u3ZRsDsgDx2YyJxBIJWANp5qOXcHEvTTajyd7h8CJAgqGE7EnGSo2" +
            "tmiTpDtsmv8Mm5nECMwloGgYY77dV8eYx26zUDDUnbrZerehjTPjv46TikwITC+gaBjjEnCPHWMeu8xCwdDltKUM2kaWclp2BeXh" +
            "4i5bN2/GWizZ/uwmc4E+E7Cun+n081ms7U/9hCvSUQQUDKPMZLs8YvOK1i4CI5cU8FBRUrNeX7HmHrXSo/526fCssS5D+SJwgkDf" +
            "Q3y+hB9r8vLii8A5AgqGc5xHHcWGNdbMKhZyzmess9uWJdLbuJafs8Qnjo8C1vhHj95/st56n8GO4s9cMHTEOF2oNqnxptyDRJ45" +
            "XdbX8ponsvWRLLHH6/qzHHmGgLV+hvK5Y1hn53pPOZqCYcppP5S0jekQX8qTT3iASJl3lqDi7wjEulpalrhKxbHktbz+W6pj/ewW" +
            "sOZ306U9MdZX2uAE1r+AgqH/OTwzAxvSmdrnjOXB4Rzn21FiLS0t/o7A7ecj//zTJbnI/fLiq6HA/rXfMGhDPxWIdRXt6UE+JLBH" +
            "QMGwR22+c2IDijZf5jImUE4g1tDSyvXaZ08eVnPMm3nIMQ+lo4h9pnSf+htUYG1aCoa1UvMeZ+MZd+49LNSf21g/S6s/Wh8juO76" +
            "mCdR9i0Q+07fGYg+lYCCIdV0pAvGhpNiSqoE4aGtCuv3TmPtRPv+hm++CLjuvjCk+sWcpJqOosHEHhStaKc6m1NAwTDnvL/KOjaY" +
            "aK+O83mfAh4Q6sxb/GXeWDfR6oyg1/4FcmZgT8g5L6WisieVkpy4HwXDxJP/IHUbywOYQd72YFB+IuNfXY11E3+Zt3zvY/QY1120" +
            "MbIZMwvzM+a8LlnFHrV877WQwEzdKBhmmu3XudpQXhs5gsAiEOslWvyrq8t7Xn8U8CD6o0nWd/7KGpi4igjEfhW/wVGkM53MJaBg" +
            "mGu+n2UbG8mzzzv9TNhXAh7crjAOfBtrJdqBLqY51TXX11T/3le4ot0hEL/BYf/aATf7KQqG2a+At7fYOKKRGFvAg9vx+Y11Eu14" +
            "T3P0UP6am8OtdZbmrfUMnDO+vewc52FGUTAMM5W7ErFh7GLr7iQPAMenzFrZZuia2+aV7Wjzl21G6sTTdF+rk5JeawkoGGrJ5u43" +
            "NolouaMUHYH2ArFOorWPpJ8IPGz2M1ciJRD7WzQSBJ4KKBie8gz54YaNYcj8Z0vKw9u+GY91Em3f2fOe5XobZ+7N5ThzuSYT+90a" +
            "pYmPUTDMNfk2hLnm2w1/+3zHGom2/czsZ9SPz/VW3/jsEczp2eJtx7P3tfVPPbqCIfX0FA3ORlCUU2cDClgj+yfVg+V+O2cS2CxQ" +
            "8QT7YEXcnrtWMPQ8e+ti//NymA3ggjDZlwe49RMe6yPa+jMcSWAeAXvJPHO9ZBr7YbTlZ68E3hQM1S6CFB3Hgv8tRSSCOFPADX69" +
            "dqyR9Uc78p6A6+2eyljvmeOx5nNtNvbHtVITHKdgGHeSLfRx51ZmZQTWr5Ey443YiwfJEWdVTgTeBeyT7xZTf6dgGHP6LfAx53VN" +
            "Vh7gXiv9fTnEGrkgHPxyrR0E7Oz0Yea7M/cM4dovM8xC4xgUDI0noMLwFnYF1E66dEN/PVGxPn55fZgjCBC4I2CPuYMyyVuxd0ab" +
            "JF1p3gokLRhuw/TzCoFYyNFWHOoQAlMKWB/lpt2DYzlLPRHoScA+2tNsFYxVwVAQs2FXFnBD/CRD532AywFkjeSYB1H0L2Cv6X8O" +
            "j2ZgPz0q2OH5CoYOJ+0mZAv3BsSPBK4EYn1Eu3rLtwcFPDAeBOz59G+xuwa+QUz8Yl+dbPIVDH1PuAXb9/yVit7N+76k9XHf5ci7" +
            "rrUjes4lMJaAPbbv+dwUvYJhE1eag2ORRksTkECaCXiAu09vfdx38S6BUgL2nlKSffcTe220vrMQ/UsBBcNLonQHWJjppqRiQLre" +
            "I2CN7FF7fY4HxNdGjiAwq4B9d/CZVzD0NcEWZF/zVTvaz7UH6LB/a6TDSZsl5AHzVEQOOKkHUrL/HsDLfqqCIfsMvcdnIb5b+O6r" +
            "wB9fX/z6TcAa+QbhhQABAo0EZtmHG/G2G1bB0M5+y8gW4BatOY71O3sf59ka+ehR+ifXW2nRcfpzbYwzl6Uyif3431Kd6SeHgIIh" +
            "xzw8iyIW3rPPffZIwPuzCFgjs8y0PAkQ6EXgp0ugf1+ar0EEFAx5JzIegqLljVBkrQT8jt67vDXyblHruxTXW63k9FtEwDVShHG4" +
            "Tn65ZGSPviCM8KVgyDmLFljOeRFVLgHrJNd8iGZuAUXD3PP/LPvbvfrZsT5LKqBgyDcxFla+OckUkZvy19mwTr46+JUAAQI9CNiz" +
            "e5ilJzEqGJ7gNPgoz4JqkLwhCawU8P+LXQlV4LB/CvShi3kE/Kee55nrPZl6xtmjluQcBUOSibiEYSFdEHw9FfCnC29vsU7i/xf7" +
            "FMqHHwUO/PTrgXOdOp+A/9TzfHO+NePYw7ee4/gEAgqG9pMQiyda+0hEQIAAAQIEjgn4jY1jfq/OHuHzeOaJNkIu0+SgYGg71RZM" +
            "W/+eRncT/vqnCz3NmVgJECBA4LGAZ6DHNuk+UTDUmJJ1fVoo65wcRSAErJdQ0AgQIDCWgL29k/lUMLSZKAukjXuvo87+pwtN10uv" +
            "F02BuGe/7goQTtuFa2faqd+VuD1+F9u5JykYzvWO0SyMUNAIrBOwXtY5OYoAgdcCjsgrYK/POzdfIlMwfGE47RcL4jTqYQbyO3XD" +
            "TKVECEwlYO+aarqLJOsZqQhjnU7yFQx18mzdayyCaK3jMD6BngSsmZ5mS6wECBA4LmDfP25YpQcFQxVWnRIgEAIHmpvGATynEkgi" +
            "4B/+SzIRnYUR+3+0zsIeO1wFQ935/fPSvYv+guBrl8Csf6Rvzey6XJxEoKrAns79w3971JyzCLgXLBIJXhUM9SYhLvTf6nWvZwIE" +
            "CBAgQIDA0ALxLDV0gm2S2z6qgmG72ZozXOBrlBzzTMCfLjzT8RkBAr0IzLqX9TI/PcTpmSrBLCkYyk+CC7u86ZQ9Tpi0tTPhpEuZ" +
            "AAECKwTcH1Yg1TxEwVBW1wVd1lNvBAi0EfirzbDDjjp7Yv/NDiD/IgKesYow7utEwbDP7d5ZLuR7Kt7bIzDjH+FbP3uulHrn+PtX" +
            "9Wxn7PnnGZOWcxWBBPeKKnml71TBUGaKXMBlHPVCgAABAgQIEHgm4JnrmU6lzxQMx2FduMcNi/fQcYf+dKHjyRM6AQIPBWbc2x5i" +
            "+OCwgGevw4TbOlAwbPO6PdoFeyviZwLbBKyhbV4zHi1nAgQI3BOI+8enex94r7yAgmG/aVyo+892JgECBAgQIEBgKoHiyX4u3qMO" +
            "7wooGO6yvHxTsfCSyAE7BGb7I3vraMdF4hQCHQvMtsd1PFVdhR73kmhdBd1bsAqG7TM2/EW5ncQZBAgQIECAAIGmAv7vSRX5FQzr" +
            "caNQiLb+DEcSIPBIwFp6JFP2fb0RIEBgFoH4vye5t1SabQXDOlgX4DonR+0X8Ef1++2cSYBAPwL2ut1z5cSVAp7ZVkJtOUzB8FrL" +
            "hffayBEEtghYU1u02h1rntrZG5kAgWMC9q9jfj+crWD4geTDG5svuA9n+4EAAQIECBAgQKCFgGe4guoKhseYLrTHNj4hsFegp3W1" +
            "N0fnESDwXMD/Lem5j0/LCbjnFLJUMNyHdIHdd/FuHQE3zzqueiVAgMA3AS8TC3imKzD5CoYfEV1YP5p4h0AJAWurhOK5fZizc72N" +
            "RoBAHQF72UHXVAXDwVxKnO6CKqGoDwIECBAgQIBALgHPeAfmQ8HwjudCerfw3XkCo/7fkW4Fra9bET8TmFtglr1v7lnOl7170c45" +
            "UTB8hXMBfXXwKwECBG4F/r19w8+zCciXwFACnvl2TKeC4e3NhbPjwnEKAQLTCPw0TaYSJUBgFoF5n/12zvDsBYMLZueF4zQCGwSs" +
            "sw1YDiUwkYD/W9JEk50wVfemDZMyc8HgQtlwoTi0isCjm2WVwXRK4ICA/fIAnlMJEEgrYG9bOTWzFgwukJUXiMMIECBA4IiAcwkQ" +
            "SC7gmXDFBM1YMLgwVlwYDiFQSMB6KwSZoBtzmWAShECAQBWBdftblaH76HS2gsEF0cd1KUoCBAgQmEPA/zVzjnnuIUvPiE9maaaC" +
            "wYXw5EIY6KNeUpnhJuk/x9nL1bg+TvvoeitHEiDQn4A97sGczVIwuAAeXADeJlBRwH+OsyLuHF3LkgABAqcLeGa8Qz5DwWDi70y8" +
            "twgQILBTwJ66E85pBKYW6Ct5+9zNfI1eMJjwmwn3I4GTBD6dNI5hCBAgQIBADQHPkFeqIxcMJvpqold+6zACpQQ+l+pIPwI5qnQA" +
            "ABAASURBVCkF7K8pp0VQBAgUFrDXfQMdtWAwwd8m2EtKgRn+wnNK+LmCqp7tn9VHMEDcy6KNLmFPHH2G+85vhjX4coZGLBhM7Mtp" +
            "dwABAgQOC/x2uAcdPBNwL3umM9tn8m0tMP16HK1gmH5CW68o4xO4CFiHF4RJvsx1+YkO02jle9YjAQJHBKZelyMVDK0n8shF6FwC" +
            "BAj0KmDvLTdzjywfvV9uZD0RILBGYNq1OErBMO0Errm6HUOAwFYBx28UsAdvBHM4AQLdCky5341QMEw5cd0uM4ETIECAwD2B2e9l" +
            "9f7i8z1t7xE4JjDdeu29YJhuwo5d385OIDD6TdGaTHCRNQrB3O+HZ7ffzpkEWglMtW6zFAx7JnuqidoD5BwCBAicLGBf3g6+1mzt" +
            "cdsjcAYBAnsFplmXvRYM00zQ3ivYeQTaCRh5cgH78/oLgNV6K0cSyCowxTrusWCYYmKyrgpxESBAYIWAffo1Uh9Gr/NwBAECb2/D" +
            "r+feCobhJ8SqI0CAwCAC9uvHE8nmsY1PCPQqkH5dH4HtqWAYeiKOTKJzCSQRsEaTTESiMOKa+JQongyhhEmGOMRAgEB5gWHXdy8F" +
            "w7ATUP5a1WPfAqInMJzA50tG9vC3t78LOIzu+M/FyBeB3gWGXKc9FAxDwve+GsRPgACBjQLz7eXvQJH7L+8/+u6BwK8P3vc2gd4E" +
            "Ys33FvPTeHsoGJ4m4EMCHQmM/m8wdDQVQm0kMNxNdIXjjDmvYHEIgb4EdkQ71NrPXjAMhb3jYnMKAQIERhOIfT3aaHnd5hM5Rrt9" +
            "388ECMwjMMwekLlgGAZ5nnXROlPjEyDQkUDs8dE6Cnl1qKPmtRrAgQQIfBcYYj/IWjAMgfv9UvENAQIECDwSuL/fPzo69/uRS7Tc" +
            "UYqOAIGzBbrfFzIWDN2jnn0VGo9AAgHrNsEkdBxCXD/Rek0hYo92RvxnjXNGLsaYRECa/QtkKxhshP1fUzIgQIDAXoG4B0Tbe/7Z" +
            "50Ws0c4e13gECPQn0PVekalg6Bqyv+v2NmI/EyBAII1A3A+Wliaob4EsccXrt7e8ECBAYJVAt/tGloKhW8BVl4eDCBAgcKbAWGPF" +
            "/WFprTL78zJw6xguIfgiQGAAgdhLuksjQ8HQJVx3My1gAgQI9C8Q94vrVjOj63F+qzmQvgk8E/DZkAKxv3SVWOuCoTuwrmZXsAQI" +
            "EBhbIO4ht21rxp8uJ9z2ET9f3vZFgACBagJd7TMtC4auoJ5fLj4lQIAAgSQCcW/Z0j4niVsYBAjMJxB7VRdZtywYugASJAECkwlI" +
            "lwABAgQInCfQRdHQqmDoAue8a8VIBAgQIECAQGkB/RHoRCD9c3GLgiE9SicXlzD7Evivr3BFS4BAYoGR76P/k9hdaARqCqRe12cX" +
            "DHcwatrrm0Aagf+fJhKBECDQu8BfvScgfgIE7gqkfU4+s2BIi3B3yrxJgMB2AWcQIHCGwO9nDGIMAgQILAJnFQyKhUXc66wC/oRh" +
            "1pmXN4FOBYRNgEATgZTPzGcUDCkTb3IJGHRmAf/w08yzL3cCBAgQILBeoPSz8/qRHxxZu2BIl/ADB28TqC3wT+0B9E+AAAECBAgM" +
            "I5DqGbpmwZAq0WEuH4n0KvDry8AdQIAAAQIECBB4F0jzLF2rYPj3PVffESBwEUiz6C+x+CJAoLKA7ncLfNp9phMJjCmQ4vmhRsEQ" +
            "if005pzJigABAgQIEKgo8Lli37omsEcgwznxbN00jhoFQ9OEDE6AAAECBAgQIECAQDmB0gVD8wqoHI2euhIQLAECBAgQIEBgXIGm" +
            "z9glC4amiYx7fciMAAECcwnIlgABAgTuCjR71i5VMDRL4C6nNwkQIECAAAECBFoLGL+8QJNn7hIFQ5PAy/vrkQABAgQIECBAgEB6" +
            "gdOfvY8WDKcHnH4KewxQzAQIECBAgAABAj0JnPoMfrRg6AlWrAQI1BP4r17Xet4i4FgCBAgQIFBa4EjBcGplUzpx/REgUFTg56K9" +
            "6YwAAQIECBB4JXDas/jeguG0AF9J+ZwAAQIECBAgQIDApAKnPJPvKRhOCaybSRcoAQIECBA4T+B/zhvKSAQIdCJQ/dl8a8FQPaBO" +
            "JkaYBAgMKCAlAgQIECDQqUDVZ/QtBUPVQDqdHGET2CJgDW3RciwBAgT2CziTwIwC1Z4zthQMM8LLmQABAgQIEDhHoNrDzjnhG4XA" +
            "uAJrCoZPl/TrLOJLx74IECBAgAABAgQIECgiEM/s0Yp0tnSypmD4vBzslQABAo8ELu/7y5gXBF8EKgr8VbFvXRMgQOChwKuCoXiF" +
            "8jASHxAgQIAAAQLPBH5/9mHBz3RFgED/AkWf4Z8VDEUH6t9dBgQIECBAgAABAgS6Efjft7cysT4rGMqMoBcCBAgQIECAAAECBFoI" +
            "xN9FPjzuo4LBny4cptUBgfUCjiRAgAABAgQIVBAo8neR7xUMioUKs6VLAt8ERl9f/uLzt4n2Mq1ArcStrVqy+iUwvsDhZ4/bguFw" +
            "h+Oby5AAAQIECBAoLOD5ozCo7koIDNXHoTV2XTAc6mgoUskQIECAAAECBAgQGEtg97P+UjDs7mAsR9n0KCBmAgQIECBAgACBVQK7" +
            "nvmjYNh14qqQHESAwIwC/r/WM856mZz1cl+gyF9avN+1dwkQmFBg87N/FAwTOkmZAAECBAh0I/BHN5EKlMB3Ad+MJBAFg98NHGlG" +
            "5dKDwObKvoekxEiAAIGdAn/vPM9pBAjsE9j87B8FQwy1+cQ4SetfQAYECBAgQKCxwC+Nxzc8gZkEdj3zLwVDQEUH0eJ7jQABAkcE" +
            "7CVH9Pad66wxBaylMedVVgRaCOzeT64LhiVwf7lqkfBKgAABAgQIEDhdwIAEigvsLhYiknsFQ/zlqkOdRscaAQIECBAgQIAAAQLN" +
            "BQ4/198rGJasDne+dDTqq7wIHBCY4S8+20MOXCBOJXARmGENzbAXXqbSF4EmArGHRDs8+LOCITovMkh0pBEgQCCxgNAIECBAgMBI" +
            "AkWf4V8VDAFXdMDoUCNAYBoB+8c0Uy1RAlkExEFgeoHi9941BUOoFx84OtUIECBAgACBuwLuu3dZvEmAwAuBKnvH2oIhYisaQHSo" +
            "EZhcwP93d/ILQPoEJhf4NHn+0idQWqDas/qWgiGSqhZIdK4RINClwKug7RuvhHxO4KPALGvGf8b947z7icARgar7xtaCIRKpGlAM" +
            "oBEgQIAAAQItBIxJgECHAtWfzfcUDOEYgUWL7zUCBAgQIECAAAECBM4ViGfxaPdHLfju3oJhCeGUIJfBvBIYUGCWv8dgrxjw4pVS" +
            "FYFZ1sose1+Vi0SnBC4Cp+4VRwuGS7xvpwYcA2oEBhKQCgECBAgQIEBgi8Dpz94lCoZI8PTAY1CNAIGuBOwTXU2XYLcLHD7DGjlM" +
            "qAMCwws02SdKFQwxO00SiIE1Ap0L+KP5zidQ+AQIECAwmEDOdJo9a5csGIK2WSIxuEaAQHoBe0T6KRJgI4GZ1obfJGl0kRm2a4Gm" +
            "e0TpgiFmIhKKFt9rBGoK6JsAAQIECBAgMLpA8+fqGgXDMmnNk1sC8UqAQCoBe0Oq6cgSzNRxWBNTT7/kCTwUiL0h2sMDzvqgZsEQ" +
            "OaRIMgLRCCQX8Ef0ySdIeAQIFBH4t0gvOsktILoSAqmeoWsXDAGWKuEISCNAoLmAfaH5FAggicBsa+GnJO7CIJBZIN2+cEbBEBOS" +
            "LvEIavImfQIECBAgQIAAgVwCKZ+ZzyoYYioC4L/4RiNA4K7AbP+3pNgT7kJ4c6uA4zsVmG0NzLbHdXpZCruhQNo94cyCIfx/vvyS" +
            "FuMSmy8CBM4VsB+c6200AgSyC4hvRoG4F0ZLm/vZBcMCkRplCdIrAQIECBCoJOA+WAlWtwQ6E+hiL2hVMMRcdgEUgd5p3iJQS2DG" +
            "P7K3F9S6mvRLII/AjHtbHn2RZBXo5v7XsmCIyQuof+IbjQABAm0EjErgdIG4950+qAEJEEgl0NU+0LpgiJn79fJLV2iXeH0RqCkw" +
            "4+/E2QNqXlH6ziQw47V+3p6WaabFQuC+QOwB0e5/mvTdDAXDQtMd3hK4VwIECBAgQIAAAQIvBLp91m1RMDyz7BbyWVI+I0BglYD1" +
            "v4rJQR0LuMY7njyhEzgo0PX6z1YwxFx0DRoJaAQKCHTyR/gFMv3YhfX/0cNP4wjMem3PupeNc+XKpIRA9+s/Y8EQExOw0eJ7jQCB" +
            "uQT+mitd2RJIIiAMAgRKC8SzbLTS/Z7eX9aCYYEYAnlJxiuBjQKz/s7c7xudHE4gu8Cs97I/s0+M+AhUFGi67kvnlb1giHyHAo+E" +
            "NAIEXgpY9y+JHNCJwMzX8m+dzJEwCZQWGG7d91AwxCQGvH+vISS0gQSk8kIg1v2LQ3xMILWAazj19AiOQBWBIdd9LwVDzKh/ryEU" +
            "tNkEZv2/Jc02z/LtXUD8twL2rlsRP48uEIVCtCHz7KlgWCZg2MlYEvRKgMB3Aev9O4VvOhNw7XY2YcIlsAjseB1+vfdYMMQ8Dj8x" +
            "kaRG4JvA7L9TZ71/uxC8dCMw+zU7+57VzYUq0CICU6z3XguGmOGYoGjxvTadgIQnE7DWJ5vwjtN1rXY8eUInsFFgmvXec8GwzOk0" +
            "k7Uk7HVKAb9j9/Zmrb8N+r9x0nKNvr3Zq8a5nmXyWCDWerTHRwz2yQgFQ0zJVJMWCWsEJhWw1iedeGkTINCHwARRTnkfGqVgiOsz" +
            "JjBafK8RGFHA79yNOKtyGkXA/cefLoxyLcvjvkCs8Wj3Px383ZEKhmWqpp3MBeD1qyMIdC0Qazxa10kIfigB1+NQ0ykZAj8ITL/G" +
            "RywYYpann9hA0IYU8KcMQ07rgaSc2lrA/ebrDNibvjr4dTwBa/wyp6MWDJfUvvwFSZMcEhqBMQWs7zHntaesXIM9zVYHsQoxlUCs" +
            "72ipgmoVzMgFw2JqshcJr6MI+J2895m0vt8tfHeugGvv3due9G7huzEErO+beZyhYIiUC058dKcRIJBIwPpONBmThOKam2SipTml" +
            "gPV9Z9pnKRgi9bgAosX3GoHeBfyO3scZ3Le2P/bhJwJrBFxrH5XsRR89/NSvQKztaP1mUDHymQqGhdHFsEh4JTCWgLU91nxmzMY1" +
            "lnFWvsXkhcABAWv7Bd6MBUOQxIURLb7XCPQq4Hf2fpw56/pHE++UEXBt/ehoD/rRxDv9CVjbK+bs5IJhRUTnHuIiOdfbaOUFPpXv" +
            "svseY11H6z4RCaQRcD2lmQqBECgmEOs6WrEOR+5o9oIh5tbFEgparwKfmwVuYAJzCLhH3J9nf7pw38W7fQhY1xvnScHwFSwunGhf" +
            "f/Irgb4E3Ljvz1es6Wj3P/UugecCce1Ee37UIJ9uTMOesxHM4akErOsd06Fg+IjmIvro4ScCIwhY1yPM4rk5uGbO9TYagTMEYl1H" +
            "O2OslmNUGVvB8CNrXEzRfvzEOwTyCvgdv+dzY00/9/Hpu4Br5d3i3nf2mnsq3ssuYF0fnCEWSAPjAAAQAElEQVQFw2NAF9djG58c" +
            "Fahzvhv5c1dr+rmPT9/eXCNv/kdgKIFY09GGSqpFMgqG5+ousuc+PiXQm0Cs6Wi9xS3e+gK7r4v6oaUZwW9KpJkKgawQsKZXIK09" +
            "RMHwWiouuGivj3QEgfYCbujr5sCaXuc0w1FxLUSbIdcjOdpbjug590yBWM/R9ozpnAcCCoYHMHfedvHdQfEWgY4FrOmOJ69Q6K6B" +
            "QpC6IZBEwJquNBEKhm2wcSFG23aWo8sK6O2VgN8JfCX0/nms52jv7/huBoH/Lkma9wvCyi97ykoohzUVsKYr8isY9uG6KPe5Oes8" +
            "ATf4bdbW9DavYkc36Cjm+ucG4/Y6pL2k15mbJ+5Y09HmybhBpgqG/ehxcUbb34MzCRDIJBDrOVqmmMRSVsD8lvXUG4FrgbO//+sy" +
            "oDV9QTjjS8FwXNnFetxQD3UE/M7gPldrep9b5rNiTqNljjFjbPaQjLMiphCI9fx7fKOdI6BgKOMcF26Znmr3ov/ZBNzw9814rOlo" +
            "+852VhaBmMNoWeLpKQ57R0+zNVes1nSD+VYwlEOPCzhauR71RKCMgBv/fsdY09H291DxTF0/FIg5i/bwAB8QINCdQKzpaN0FPkLA" +
            "Cobys+hiLm+qRwKtBazr1jOwfnxztd7q0ZF+k+GRTL339fxcwLp+7lP9UwVDHeK4sKPV6V2vBLYLeADYbnZ7RqzpaLfv+zmHQMxN" +
            "tBzR9BuFvaLfuRsx8ljT0UbMraucFAxbpmv7sS7y7WbOqCfgQaCMbazraGV608tRgZiLaEf7cf7bmz3CVZBJwLpONBsKhvqTERd8" +
            "tPojGYEAgdUCBQ6MdR2tQFe62CgQ7kvbeKrDCRBILmBtJ5wgBcN5kxIL4LzRjETgvoDfQbzvcuTdWNtLO9KPc18L+BeaXxvtPaLn" +
            "vWFvzs7LJxB7ab6oRPSmYDj3IoiFEO3cUY1G4KOAB4OPHiV/ivUdrWSf+np7C9No/oXmtyr/sydUYdXpBoFY39E2nOLQMwXOKxjO" +
            "zCr/WLEoouWPVISjCnhAqDuzsb6j1R1l/N7DMNr4mbbL0F7Qzt7Ib2+f396+/IbAm//lFlAwtJ0fN8K2/rOPvvtBYXa4DfnHGl/a" +
            "htOmPnTxitepIU5I3h5wArIhHgrEGv/j4ac+SCWgYGg/HbFgorWPRAQECNQUiHW+tJrj9Nj34hKvPcbfc8xiJ3C2QKzzaGePa7wD" +
            "AgqGA3iFT7V4CoPqbpWA32FcxVT8oFjv1634AMk7vM49vk8e7pDhWftDTmv6pKz3qlNUr3MFQz3bPT3HQoq251znENgr4MFhr1y5" +
            "82LdL61cr7l6WvKL11yRzReNNT/fnLfOONZ9tNZxGH+ngIJhJ1zl0yyqysAtu086tgeIPBMT6/+25YluXSS38cfP6850VG0Ba722" +
            "sP5vBaz/W5EOf1Yw5J20WGDR8kYostEEPEjkndHYC27bX0nCvY0rfk4SWvUwehvAGu9txvqON/aCaH1nIfovAgqGLwypf4nFFv/Z" +
            "sdRBCm4YAQ8U/Uzl75dQY3+41y4fffla/qGzOObLGyt+iWOjXR8aPz9q18f5Pq/Av3lDE9lgAvHMEvtFZ2kJ95mAguGZTp7P4j87" +
            "ZvHlmY/RI1E09D/DsV9Eu/6HzuLnNW3J/vrY5T2v/Qr81G/oIu9IIPaNeGbpKGShrhFQMKxRynNMLMRoeSI6ORLDnSagaDiN2kAE" +
            "qgrEWo5WdRCdTy8QzybRpocYFUDB0OfMxqKM1mf0ou5FwENGLzPVZ5yiri9gDdc3NsLbm+eRt/H/p2Doe44t0r7nr4foPXD0MEti" +
            "JPCjgLX7o4l3ygrEM0i0t7e3sh3rLZ+AgiHfnGyNKBZrtK3nOZ7AWgEPHmulHEcgh8CnHGGIYlCBeOaINmh60ronoGC4p9Lney8X" +
            "b59piTqJgKIhyUQIg8ALgVir8V+peXGYjwnsEvCssYut/5MUDP3P4XUGsZCjXb/newKlBOJBpFRf+jkm4GwCBAicKRDPFtHOHNNY" +
            "iQQUDIkmo2AosaijFexSVwS+CCgavjD4hUBKAesz5bS8Cir158u/5ZI6SMHVF1Aw1DduOYKioaX+uGN7KBl3bmXWp0D8o2zWZZ9z" +
            "lznqeIa4/rdcMscqtsoCCoaVwB0fFgs+WscpCD2hgIeThJMipCkF/rxk7R9luyD4KiYQzwzRinWoo/4FFAz9z+HaDGLxR1t7vOMI" +
            "vBLotWh4lZfPCfQiEGvwt16CFWd6gXhGiJY+UAGeL6BgON+89YixGURrHYfxxxCIB5YxMpEFgb4ErL0v8+WXQgKeCwpBjtqNgmHU" +
            "mX2dl83htZEj1gl4cFnn5CgCpQT+LtWRfqYXiGeBaNNDAHgucErB8DwEnzYUiE0iWsMQDD2IgKJhkImURnqBWGu/pI9SgNkF4t4f" +
            "LXuc4ksioGBIMhGNw4hNI1rjMAzfgcCzEONB5tnnPiNA4JiANXbMz9lvb3Gvj/bmfwS2CCgYtmiNf2xsItHGz1SGtQQ80NSS1e/s" +
            "AhXW1uyk0+Xv/j7dlJdLWMFQznKknmwqI83m+bnEg02080c2IoExBaynMef1rKzinh7trPGM00Kg8pgKhsrAHXcfm0u0jlMQemMB" +
            "fzGz8QQYfggBxcIQ09gkibiHR2syuEHHElAwjDWfNbKJzSZajb5n63O2fOMvZnrYmW3W5VtKINZOtFL96WcegbhnR5snY5lWF1Aw" +
            "VCceZoDYfKINk5BEThPw0HMatYHOE6g6kjVTlXfYzuMeHW3YBCXWTkDB0M6+15FjM4rWa/zibiPgAaiNu1H7E7BW+puz1hHHPTla" +
            "6zj6HV/kLwUUDC+JHPBAIDanaA8+9jaBHwTiQSjaDx94gwCBLwLWxxcGv2wQcB/egOXQ/QIKhv12zvwqEJvVf1+/rfqrzscR8FA0" +
            "zlzKpIxArIloZXrTy+gCcc+Ne2+00XOVXxIBBUOSieg8jJ8v8du4Lgi+Vgt4OFpNNeKBcroSsBauMHz7UiDutXHPfXmgAwiUFFAw" +
            "lNTUV2xk0UgQWCMQD0rR1hzrGAKjCcS1H220vORTRyDurdHq9H6kV+dOIaBgmGKaT08yNrVopw9swC4FPDR1OW2CPiDgmj+AN9mp" +
            "cS+NNlna0s0moGDINiN14mnVa2xy0VqNb9x+BOIByj/01s98iXS/QFzr+8925iwCce+MNku+8kwuoGBIPkGDhBebXrRB0pFGJQH/" +
            "0NsqWAd1KhCFQrROwxf2SQJxr4x20nCGIbBOQMGwzslRZQRiE4xWpje9jCoQD1V/jpqcvKYT+HTJOK7py4svAjcC7z/GvTHa+zu+" +
            "I5BIQMGQaDImCiU2xWgTpSzVjQK/XY73kHVB8NW1QFzDn7vOQPC1BeJeGK32OPoncEhAwfCazxH1BGKTjP+edL0R9Ny7QDxwRes9" +
            "D/HPJRDXbLS5spbtVoG4B249x/EEmggoGJqwG/RKIP570rFpRrt627cEPggUevj60KcfCNQQcK3WUB2rz7jfRRsrK9kMLaBgGHp6" +
            "u0suNtBo3QUu4FME4kEs2imDGYTARoG4NqNtPM3huwX6OzHub9H6i1zE0wsoGKa/BFICxIb6T8rIBJVBIB7KomWIRQwE4lqMRoLA" +
            "I4G4p0V79Ln3CaQXqF0wpAcQYFqBXy+RxQYb7fKtLwI/CMRDWrQfPvAGgZMEXH8nQXc4TNy7ltZh+EIm8FFAwfDRw085BWy6KeYl" +
            "bRDx0BYtbYACG04grrdowyUmocMC7leHCXWQUUDBkHFWxPRIwEb8SMb7IRAPcNHie41ADYG4vqLV6PvcPo1WWsD9qbSo/lIJKBhS" +
            "TYdgVgrYmFdCTXpYPNBFmzR9aVcQiOspWoWuddm5gPtR5xM4Qvhn5KBgOEPZGLUEbNS1ZMfoNx7woo2RjSxaCMT1E63F2MbMLeD+" +
            "k3t+RFdYQMFQGFR3TQQ62LibuBj0q0A88P379Vu/ElglENdMtFUHO2gqAfebqaZbsouAgmGR8DqCwLKRx+sI+cihnMBPl67iATDa" +
            "5VtfBH4Q+PvyTlwf0S7fPvny0YwCcV+JNmPucibwpmBwEYwqEBt7tFHzk9d+gXggjLa/B2eOJBDXQrRfRkpKLkUE4h6ytCId6iSf" +
            "gIjWCSgY1jk5ql8Bm32/c1c78nhIjFZ7HP3nFIi5j5YzOlG1FHDfaKlv7JQCCoaU0yKojwJFfnIDKMI4ZCfx0Li0IROU1HeBZZ7j" +
            "9fubviHwTcB94huEFwK3AgqGWxE/jy6w3BDidfRc5bddIB4ko20/0xnrBNocFXMarc3oRs0s8NcluLgfRLt864sAgXsCCoZ7Kt6b" +
            "RcANYpaZ3p5nPFwubfvZzsggsMxfvGaIRwz5BOIe8Hu+sPqJSKTzCCgY5plrmd4XiBvG0u4f4d3ZBeKBc2mzW2TPf5mneM0eq/ja" +
            "CCz7fby2icCoBDoUUDB0OGnbQnb0BoG4gUTbcIpDJxOIB9GlfZos96zpLvMRr1ljFFd7gdjbo7WPRAQEOhRQMHQ4aUKuLhA3laVV" +
            "H8wA3Qp8vkQeD6lLu/xY+Uv3i8BiHq/Le14J3BOwl99T8R6BjQIKho1gDp9OwM1muinfnXA8vC5tdydOvCuwuC6vdw/yJoFvAsu+" +
            "Ha/f3sr3IiICPQkoGHqaLbG2FIgbz9JaxmHsPgSWB9vltY+o80S5uC2veSITSWYBe3Tm2RFb1wIKhqfT50MCdwXclO6yePOJwPLg" +
            "u7w+OXTKjxaX5XVKBEnvElj243jd1YGTCBB4LaBgeG3kCAKPBOIGFe3R597PJJArluXB+PY1V5Tlo7nNd/m5/Eh6HFngv0tysfdG" +
            "u3zriwCB2gIKhtrC+p9BIG5aS5shXznWE1geoG9f641Yp+fb+Jef64ym11kEln3251kSlieBLAIKhiwzIY5RBJYbWryOkpM82gss" +
            "D9yvXmtH+mr85fPaceh/LoHYT6PNlbVsCSQSqFgwJMpSKATaCMQNLlqb0Y06o8DywF7rdUZTObcRiL1zaW0iMCoBAt8FFAzfKXxD" +
            "oJrActOL12qDVO1Y5wQIEKgvEHvk0uqPZgQCBFYLKBhWUzmQQBGB5Wb4V5HedEKAAIGNAgkPX/bFhKEJiQCBEFAwhIJG4HyB3y9D" +
            "ukleEHwRIDClwLL/xeuUAJImUEDgtC4UDKdRG4jAQ4G4YS7t4UE+IECAQOcC/1zit9ddEHwR6E1AwdDbjIm3P4FtES8303jddqaj" +
            "CRAgkE8g9rKl/ZovPBERILBGQMGwRskxBNoILDfZeG0TgVEJEPgg4IdVArFnLW3VCQ4iQCC3gIIh9/yIjsAisNx8Py9veCVAgEAy" +
            "gWWfShaWcAjcFfDmBgEFwwYshxJIIPDHJYblphyvlx99ESBAoJlA7ENLaxaEgQkQqCugYKjrq/ejAs5/JeBG/UrI5wQIlBZY9p14" +
            "Ld23/ggQSCigYEg4KUIisEMgbtxL23G6UwjUFzBC1wLL/hKv9Ko9WAAACLhJREFUXScieAIEtgsoGLabOYNAdoG4oV+37PGKjwCB" +
            "fALXe0h8ny9CEbUUMPZkAgqGySZculMKxM1+aVMCSJoAgVUC8R9VsFesonIQgbkEFAwjz7fcCPwosDwMxOuPn3qHAIHZBGIvWFr8" +
            "RxVmy1++BAisEFAwrEByCIFBBZaHhOV10DTHSEsWBAoJXP8pQqz9Qt3qhgCBkQUUDCPPrtwIbBOIh4elbTvT0QQIZBZY1nW8+lOE" +
            "9jMlAgLdCSgYupsyARM4RSAeLK7bKYMahACBIgLXaze+L9KpTggQmFdAwfBo7r1PgMC1QDx0LO36fd8TIJBDYFmf8ZojIlEQIDCM" +
            "gIJhmKmUCIHTBOKB5LqdNvDegZxHYECB6zUY3w+YopQIEMgioGDIMhPiINCvQDysXLd+MxE5gbwC12ssvs8bad3I9E6AQAMBBUMD" +
            "dEMSGFwgHmau2+DpSo9AFYHrNRTfVxlEpwQIEFgjUKdgWDOyYwgQmEUgHnZu2yy5y5PAGoHb9RE/rznPMQQIEDhFQMFwCrNBCPQr" +
            "UCnyeCC6bpWG0S2BlALX1358nzJIQREgQGARUDAsEl4JEGgpEA9N161lLMYmUFrg+tqO70v3v7Y/xxEgQGCXgIJhF5uTCBCoLBAP" +
            "Vbet8pC6J1BE4Pa6jZ+LdKwTAgQIvAuc+52C4VxvoxEgsF8gHrxu2/7enEnguMDt9Rg/H+9VDwQIEEgmoGBINiHCGUtANtUF4gHt" +
            "Xqs+sAGmEvh8ydZ1dkHwRYDAnAIKhjnnXdYERhe493D31+hJy++wQFwj966dP97e3g53rgMCBAj0KqBg6HXmxE2AwFaB3y8n3HsY" +
            "jPcuH/maSCDm/F6La2QiBqkSmFVA3lsFFAxbxRxPgMCIAvceHpf3Rsx3hpwe/WlBzOsM+cuRAAECxQQUDMUodVRaQH8EkgjEA+aj" +
            "FiHGg2m8aucJ/PdtqEfzEu/704JvSF4IECBwVEDBcFTQ+QQIzCywPJjG66u2POTO6LUl51eO8fnPlw7j9fLiiwABAgRqCygYagvr" +
            "nwABAl8FlofceNBd276e2e+va/O8Pq7fbEVOYAoBSc4ooGCYcdblTIBALwLXD9I9ft+LszgJECBA4ImAguEJTs8fiZ0AAQIECBAg" +
            "QIBACQEFQwlFfRAgQKCegJ4JECBAgEBTAQVDU36DEyBAgAABAvMIyJRAnwIKhj7nTdQECBAgQIAAAQIEThFQMNxh9hYBAgQIECBA" +
            "gAABAl8FFAxfHfxKgMCYArIiQIAAAQIEDgooGA4COp0AAQIECBA4Q8AYBAi0ElAwtJI3LgECBAgQIECAAIEOBIoXDB3kLEQCBAgQ" +
            "IECAAAECBFYKKBhWQjmMwIQCUiZAgAABAgQIvCkYXAQECBAgQGB4AQkSIEBgv4CCYb+dMwkQIECAAAECBAicK9BgNAVDA3RDEiBA" +
            "gAABAgQIEOhFQMHQy0yJszcB8RIgQIAAAQIEhhBQMAwxjZIgQIAAgXoCeiZAgMDcAgqGuedf9gQIECBAgACBeQRkuktAwbCLzUkE" +
            "CBAgQIAAAQIE5hBQMMwxz71lKV4CBAgQIECAAIEkAgqGJBMhDAIECIwpICsCBAgQ6F1AwdD7DIqfAAECBAgQIHCGgDGmFVAwTDv1" +
            "EidAgAABAgQIECDwWkDB8NqotyPES4AAAQIECBAgQKCYgIKhGKWOCBAgUFpAfwQIECBAoL2AgqH9HIiAAAECBAgQGF1AfgQ6FlAw" +
            "dDx5QidAgAABAgQIECBQW0DB8FHYTwQIECBAgAABAgQIXAkoGK4wfEuAwEgCciFAgAABAgRKCCgYSijqgwABAgQIEKgnoGcCBJoK" +
            "KBia8hucAAECBAgQIECAQG6BkgVD7kxFR4AAAQIECBAgQIDAZgEFw2YyJxCYQUCOBAgQIECAAIGvAgqGrw5+JUCAAAECYwrIigAB" +
            "AgcFFAwHAZ1OgAABAgQIECBA4AyBVmMoGFrJG5cAAQIECBAgQIBABwIKhg4mSYi9CYiXAAECBAgQIDCOgIJhnLmUCQECBAiUFtAf" +
            "AQIECLwpGFwEBAgQIECAAAECwwtIcL+AgmG/nTMJECBAgAABAgQIDC+gYBh+intLULwECBAgQIAAAQKZBBQMmWZDLAQIEBhJQC4E" +
            "CBAgMISAgmGIaZQEAQIECBAgQKCegJ7nFlAwzD3/sidAgAABAgQIECDwVEDB8JSntw/FS4AAAQIECBAgQKCsgIKhrKfeCBAgUEZA" +
            "LwQIECBAIImAgiHJRAiDAAECBAgQGFNAVgR6F1Aw9D6D4idAgAABAgQIECBQUUDB8B3XNwQIECBAgAABAgQI3AooGG5F/EyAQP8C" +
            "MiBAgAABAgSKCSgYilHqiAABAgQIECgtoD8CBNoLKBjaz4EICBAgQIAAAQIECKQVKFQwpM1PYAQIECBAgAABAgQIHBBQMBzAcyqB" +
            "IQUkRYAAAQIECBC4ElAwXGH4lgABAgQIjCQgFwIECJQQUDCUUNQHAQIECBAgQIAAgXoCTXtWMDTlNzgBAgQIECBAgACB3AIKhtzz" +
            "I7reBMRLgAABAgQIEBhMQMEw2IRKhwABAgTKCOiFAAECBL4KKBi+OviVAAECBAgQIEBgTAFZHRRQMBwEdDoBAgQIECBAgACBkQUU" +
            "DCPPbm+5iZcAAQIECBAgQCCdgIIh3ZQIiAABAv0LyIAAAQIExhFQMIwzlzIhQIAAAQIECJQW0B+BNwWDi4AAAQIECBAgQIAAgYcC" +
            "CoaHNJ19IFwCBAgQIECAAAECFQQUDBVQdUmAAIEjAs4lQIAAAQKZBBQMmWZDLAQIECBAgMBIAnIhMISAgmGIaZQEAQIECBAgQIAA" +
            "gToCCoZw1QgQIECAAAECBAgQuCugYLjL4k0CBHoVEDcBAgQIECBQVkDBUNZTbwQIECBAgEAZAb0QIJBEQMGQZCKEQYAAAQIECBAg" +
            "QCCjwPGCIWNWYiJAgAABAgQIECBAoIjA/wEAAP//t5hUuwAAAAZJREFUAwBO13yKy4g7EQAAAABJRU5ErkJggg==";

        private const string HideImageBase64 =
            "iVBORw0KGgoAAAANSUhEUgAAAwkAAAIfCAYAAAA7Y5C+AAAQAElEQVR4AezdiZnsRNIo0J6xEDwAD8CCAQvAA/AATHse/K8CELe6" +
            "b1WXltwi8/B1UpuUGXFCUim4C/998w+BfgL/d1s6xu3BDwECBAgQIECAwCgCmoRRKrFeHPfNwf3z9SSqZGxSAgQIECBAgMB5AU3C" +
            "eTt7lhXQKJT1NBsBAjMKyIkAAQKNBDQJjaAt869ANAMx/n3j7smz9+828ZQAAQIECBAgMJfAiNloEkasyrwx/bEjNY3CDiSbECBA" +
            "gAABAgRqCmgSauqa+6PANx/fePI6WaPwJAtvEyBAgAABAgSSCmgSkhYuYdhHb/yPbp+QRMgECAwtIDgCBAgsLKBJWLj4jVKP32J0" +
            "9ob/7H6NUrMMAQIECBAgkE1AvPsENAn7nGx1XmDvbzF6toJG4ZmM9wkQIECAAAEClQQ0CZVgTfv2282g1A3+3Ty3Wf0QIECAAAEC" +
            "BAhUFdAkVOVddvL/3TL/7jZK/mgUSmqai8BoAuIhQIAAgaEENAlDlWOKYOJm/qdKmcTclaY2LQECBAgQIFBawHx5BTQJeWs3YuS/" +
            "NAhKo9AA2RIECBAgQIDA2gKahLXr/yL7Qx/HzfsPh/Y4v3GsdX5vexIgQIAAAQIECHwqoEn4lMeHAwtoFAYujtAGFxAeAQIECBB4" +
            "IaBJeAHk45cC8YeUe92w91r3JYoNCBAgQIBAawHrESgpoEkoqbneXNEg1PpDyns1NQp7pWxHgAABAgQIENgpoEnYCVV/s3QrxM15" +
            "7wZhQ4tYtuceCRAgQIAAAQIELgpoEi4C2n0YAY3CMKUQyDsBLwgQIECAQEIBTULConUOOW7GY3QO4+Hyo8b1MFhvEiBAgEBeAZET" +
            "mF1AkzB7hcvmF38GoeyM5WfTKJQ3NSMBAgQIECCwmMCiTcJiVS6Tbtx8j/JnEF5lFLG+2sbnBAgQIECAAAECTwQ0CU9gvJ1eQKOQ" +
            "voQnErALAQIECBAgUERAk1CEcepJ4rcYZb3hzhr31AeU5AgQIHBUwPYECLQX0CS0N8+0YtxkZ/ktRs9cI4dnn3mfAAECBAgQIEDg" +
            "gUCDJuHBqt7KIDDTzfVMuWQ4dsRIgAABAgQIJBfQJCQvoPB3C2gUdlPt3NBmBAgQIECAwLQCmoRpS3s6sbiZjnF6goF3nDWvgcmF" +
            "RoBANgHxEiBAIAQ0CaFgrCSgUVip2nIlQIAAAQIEQuDw0CQcJpt6h1VuoFfJc+qDVXIECBAgQIBAPQFNQj3bbDOvduOcK99sR5N4" +
            "CRAgQIAAgdQCmoTU5SsSfOb/D8JVAI3CVUH7EyBwScDOBAgQGFVAkzBqZdrE9cttmez/H4RbCpd+NAqX+OxMgAABAgQIfBCY4qUm" +
            "YYoynk7ih9N7zrWjRmGuesqGAAECBAgQuCigSbgImHT3325xuzG+Idz9fPG4e9NTAgQIECBAgMCKApqE9aoeN8PfrZf2rozDZteG" +
            "NiJAIJ+AiAkQIEBgv4AmYb/VDFu6CX5dRUavjWxBgAABAgRGERBHJQFNQiXYAad187u/KKz2W9mSAAECBAgQmFBAkzBhUVOlNG6w" +
            "GoVxayMyAgQIECBAoLKAJqEysOlTC2gUUpdP8D0FrE2AAAECuQU0CbnrdyT6/xzZ2Lb/CmgU/qXwhAABAgQWF5D+QgKahIWKfUs1" +
            "GoU/b49+jgloFI552ZoAAQIECBBILqBJSF7AQ+H/vfG3t4doFm4Pfg4IaBQOYNmUAAECBAgQyC2gSchdP9G3FdAotPW22k4BmxEg" +
            "QIAAgdICmoTSonnm86sJ52qlUTjnZi8CBAgQOCZgawJdBTQJXfm7L65ROFcCjcI5N3sRIECAAAECSQQ0CbUKlWdejcK5WmkUzrnZ" +
            "iwABAgQIEEggoElIUKQGIWoUziFrFM65pd5L8AQIECBAYAUBTcIKVd6Xo0Zhn9PHrTQKH0W8JkCAQD4BERMg8EFAk/ABZPGX0Sj8" +
            "vrjBmfQ1CmfU7EOAAAECBAgMKzBHkzAsb8rAvr9FHc3C7cHPAQGNwgEsmxIgQIAAAQJjC2gSxq6P6HIJaBQK18t0BAgQIECAQB8B" +
            "TUIf9wyr+tWEc1XSKJxzsxcBAusIyJQAgQQCmoQEReoYokbhHL5G4ZybvQgQIECAAIFBBI43CYMELoxmAhqFc9QahXNu9iJAgAAB" +
            "AgQGENAkDFCEBCFoFM4VKVWjcC5FexEgQIAAAQIzCmgSZqxqnZw0CudcNQrn3OxFgEAZAbMQIEDglIAm4RTbsjtFo/DnstmfT1yj" +
            "cN7OngQIECBAgMBXAvXf0CTUN55thW9vCf10G36OCWgUjnnZmgABAgQIEOgooEnoiJ946Z8Tx94z9H8bhZ5BWJsAAQIECBAg8EpA" +
            "k/BKyOfPBOK3Hj37zPvPBTQKz218QiC7gPgJECAwjYAmYZpSdklEo3COXaNwzs1eBAgQIECgg8CaS2oS1qx7yaw1Cuc0NQrn3OxF" +
            "gAABAgQINBDQJDRAXmCJoRuFgf01CgMXR2gECBAgQGBlAU3CytUvm7tG4ZynRuGcm70IECBAgACBigKahIq4C06tUThXdI3COTd7" +
            "ESBAgMB0AhIaRUCTMEol5okjGoXf50mnWSYahWbUFiJAgAABAgReCWgSXgn5/JDAPxt//8+jh2MCGoVjXrYmQIAAAQIEKgloEirB" +
            "mvYtfkUBw3EBjcJxM3vUF7ACAQIECCwmoElYrOCN09UonAPXKJxzsxcBAgQIHBKwMYHnApqE5zY+KSMQjcKfZaZaahaNwlLlliwB" +
            "AgQIEBhLQJMwVj0ORZNo428TxTpSqBqFkaohFgIECBAgsJCAJmGhYndONX5FoXMIKZfXKKQs26Wg7UyAAAECBLoLaBK6l2CpADQK" +
            "58qtUTjnttJecYxkHCvVSK7LCwAgkEtAk5CrXjNEG42C/4/C8UrGDeDxvewxg0DU/tXImuervLbPs+YnbgIECKQV0CTsLJ3Nigr4" +
            "/yic44wbpnN72mtUgajpqzFq7C3jemUUn7eMx1oECBCYXkCTMH2Jh00wfkVh2OAGDszNUNnitJot6vZotFp/hXUe+cZ7K+QuRwIE" +
            "CBQX0CQUJzXhAQGNwgGsu03d+NxhDPQ06vJsDBTmcqGoyXIlj4QNAgSuCmgSrgra/6pANAr+PwrHFePG5/he9iglEP4fR6m5zdNG" +
            "4GP94nWbla1CgACBBAJDNgkJ3IRYVsD/R+Gcp5uac25n9grr+3FmDvuML3Bf4+35+FGLkAABAhUENAkVUE15SiB+ReHUjovvFDcy" +
            "WQgyxPnbLcgw/Thub/tZVODjsRCvF6WQNgECKwloElaq9vi5ahTO1chNyzm3ba/w28Z325seCXwisB0v2+P/Ptl2gY+kSIDAjAKa" +
            "hBmrmjunaBR+zZ1Cl+jjZqXLwskWDaePI1kKwh1Q4KdbTPfH1e2lHwIECOQW+G/u8EU/qcCPk+ZVO624Sam9Rsb5w2UbGeMXcz6B" +
            "7XjbHvNlIGICBJYX8CsJyx8CwwLErygMG9zAgcVNSYS38giD+7GyhdzHELg/HuP5GFGJggABAp8IaBI+wfFRdwGNwrkSrHYTEvne" +
            "j3Nq9iLQTuD+eI3nB1a2KQECBNoIaBLaOFvlvIBG4Zzd7Dcekd82zgnZi8A4AtuxHI/jRCUSAgTaCQy4kiZhwKII6SsBjcJXJLve" +
            "mO2GI/LZxi4AGxFIKLAd4/GYMHwhEyAwi4AmYZZKzp/HyI3CyPqZbzQi9vsxsrPYCNQQuD/+43mNNcxJgACBhwKahIcs3hxUQKNw" +
            "rjCZbi4i1m2cy9ZeBIoJDDfRdm7E43DBCYgAgbkENAlz1XOFbDQK56o88k1FxLaNc9nZi8B6Ats5E4/rZS9jAlcE7LtLQJOwi8lG" +
            "gwloFM4VZKSbiYhlG+eysRcBApvAdi7F4/aeRwIECFwS0CRc4rNzB4FtSY3CJnHssedNRKy9jWNR25oAgb0CzrG9UrYjQOBTAU3C" +
            "pzw+HFxAo3CuQHETcW7P43vFWts4vrc9FhKQamGB7byLx8JTm44AgRUENAkrVHnuHDUK5+pb+8Yh5o9xLjp7ESBQUiDOxW2UnNdc" +
            "BF4L2CKtgCYhbekEfiegUbjDOPA0bhoObP5y05hvGy83tgEBAl0EtnM0HrsEYFECBHIIaBJy1KlXlJnW1Sicq1aJG4WYI8a5COxF" +
            "gEAvgThvt9ErBusSIDCogCZh0MII65SARuEU21vcJBzdM/bZxtF9bd9dQAAEvhJwPn9F4g0CawtoEtau/4zZaxTOVTVuEF7tGdts" +
            "49W2PidAIKeAczxn3f6O2r8JFBTQJBTENNUwAhqFc6WIm4NHe8b7MR595j0CBOYUiHN+G3NmKCsCBD4V0CR8ytP0Q4uVFdAonPOM" +
            "m4Jtz3geY3vtkQCBNQXiOhBjzexlTWBRAU3CooVfJG2NwrlCx81AjHN72+uDgJcEphGI68I2pklKIgQIPBbQJDx28e48AhqFeWop" +
            "EwIExhHQLIxTC5EQqCKgSajCatLBBDQKgxVEOAQITCOwNQvxOE1SEiFA4O1t1SZB7dcT+M96KcuYAAECTQWiUYjRdFGLESBQR0CT" +
            "UMfVrGMKaBTGrEvBqExFgMAAAtEoxPhlgFiEQIDASQFNwkk4u6UV0CikLZ3ALwrEsd9yXAzX7hMI/HDLIZqF28PFH7sTINBcQJPQ" +
            "nNyCAwjEjdIAYQiBQDGBOKZfjWKL7ZzoVTzb5zuns1ligWgUtpE4DaETWEugRZOwlqhsswjEDUqWWMVJYBOI4/bR2D7P+DhbPhlr" +
            "0DJmzUJLbWsRuCCgSbiAZ9f0AnFzkj6JfglYubJAHJ8fR+Ulh5n+Y97xepjgBFJEQLNQhNEkBOoJaBLq2Zo5h4Cbjxx1mj3KOA4/" +
            "jtlzPpofn6NiZ7dvu59moa231QjsFtAk7Kay4cQCcfMxcXpSG1Dgz1tMcdxt4/bSz0GBzW57/PXg/jYfS0CzMFY9RDOhwNGUNAlH" +
            "xWw/q0DcaMyam7zGEIhjbBvfjhHSVFH8eMtm843H20s/CQU0CwmLJuQ5BTQJc9ZVVucEBr6xOJeQvboK/H5bPY6pbdxe+mkosLlv" +
            "jw2XtlQBAc1CAURTELgioEm4omffGQXihiJu7mbMTU5tBOIYivF9m+WsslMgahJj5+aNNrPMKwHNwishnxOoJKBJqARr2tQCbu5S" +
            "l69L8HHzuY0uAVh0t8BWp3jcvZMNuwtoFrqXQABHBGbYVpMwQxXlUEPADUQN1bnmjGNkG3Nltk42W/3icZ2sc2eqWchdP9EnEtAk" +
            "JCqWUFsJ/LuOG4d/KTy5E4jjIsbdW55OIBA1jeG3G+YopmYhR51EmVhAk5C4eEJvIhA3DU0WssjQAnEcbGPoQAX3icC+j+K3G6r1" +
            "PqsRtopm4Y8RAhEDgdkENAmzVVQ+NQTihqHGvOYcXyBqH2P8SEVYQyBqv40a85uzjMA3t2miWYhxe+pnNQH51hHQJNRxNet8AnGj" +
            "MF9WMnokELXexqPPjDaqqQAAEABJREFUvbemgGMiR92jUYiRI1pREhhYQJMwcHHWCC1VlnGTkCpgwR4S+Om2tRrfEPx8KhDHSIxP" +
            "N/JhdwGNQvcSCCC7gCYhewXF31rAzUFr8frrRU1j/Fx/qYVWmD/VOGZizJ9p3gyjUYjxS94URE6gn4AmoZ+9lfMKuDHIW7v7yKOO" +
            "Me7f85zAUYE4hmIc3c/27QR+uC0VzcLtwc9VAfuvI6BJWKfWMi0r4KagrGfL2aJ2MVquaa35BeKYijF/pnkzjEYhRt4MRE6goYAm" +
            "oSF2/6VEUFjADUFh0MrTRb1iVF7G9IsLxDEWY3GGodOPRiHG0EEKjkBvAU1C7wpYP7uAm4HxKxg1ijF+pGcjtN+IAo65EavyPqZo" +
            "FH57/5ZXBAhsApqETcIjgeMC8QUT4/ie9mgl4EatlbR1HgnE8beNR597r7/Ad7cQhr2O32LzQ6CbgCahG72FEwvEF0qMxClMH7ob" +
            "s+lLnC7BOCbTBb1QwHFNj7FQylIl8LmAJuFznwuf2nVCgfgCiTFhatOkFDdiMaZJSCJTCcSxGWOqpCZLJq7xMSZLSzoEjgtoEo6b" +
            "2WM9gfjCiLFe5nkyjhuvGPUjtgKB6wJxrMa4PpMZagm45teSNW8aAU1CmlIJtJOAL4pO8AeWdbN1AMumQwk4dgcqx4NQ4vof48FH" +
            "3iIwv4AmYf4ay/CcQHwxxDi3t71aCMQNVowWa1mDQC2BOIZj1JrfvNcF4rvgj+vTmIFALoFJmoRc6KIdXiC+EIYPcvEA3VQtfgBM" +
            "mL5jeuyifnMLz3fDDcHPOgKahHVqLdPXAvEFEOP1lrZoI/B4FTdTj128m18gju0Y+TOZN4P4jogxb4YyI/CPgCbhHwgPSwvEBT/G" +
            "0ggJko+bpxgJQhUigUsC0x/nl3TG2Dm+M2KMEY0oCFQQ0CRUQDVlKgEX+RzlctOUo06iLCcQx/zv5aYzUyUB3yGVYE3bX+BEk9A/" +
            "aBEQKCAQF/YYBaYyBQECBKoIfH+bNZqF24OfgQXiuyTGwCEKjcBxAU3CcTN75BaIC3mM3FnUiH7sOdVs7PqIrq6ARqGub6nZ4zoV" +
            "o9R85iHQVUCT0JXf4o0FXLwbgxdeTv0Kg5oulUA0CjEOB22H5gKuVc3JLVhDQJNQQ9WcownEBTvGaHGJ57iAOh43s8dcAhqFHPWM" +
            "a1WMHNGKMqNA9Zg1CdWJLdBZwEW6cwEqLK+mFVBNmUpAo5CnXK5XeWol0g8CmoQPIF5OIxAX5hhjJiSqqwJqe1XQ/tkFNAp5KhjX" +
            "qxh5IhYpgZuAJuGG4Gc6ARfj6Ur6MCF1fsjizZ4CjdfWKDQGv7ica9ZFQLu3FdAktPW2Wl2BuADHqLuK2UcSUO+RqiGWHgLRKMTo" +
            "sbY1jwvENSvG8T3t0VNgybU1CUuWfbqk44IbY7rEJLRLQO13MdlocgGNQq4Cx3UrRq6oRbuUgCZhqXJPmezri+yUaUvqg4Dj4AOI" +
            "l0sKaBTyld21K1/NlolYk7BMqadLNC6sMaZLTEKnBRwPp+ly7ijqhwIahYcsQ7/p2jV0edYNTpOwbu0zZ+6Cmrl6dWN3bNT1NXsO" +
            "AY1CjjrdRxnXrhj37636XN6DCGgSBimEMHYJxAU0xq6NbbSsgGNk2dJL/E5Ao3CHkeip61eiYs0eqiZh9gq3zq/eei6c9WxnnNnx" +
            "MmNV5XRUIBqFX4/uZPvuAnH9itE9EAGsLaBJWLv+WbJ3scxSqbHidNwUrIep0gr8eIs8moXbg59kAq5hyQo2W7iahNkqOlc+cYGM" +
            "MVdWsmkp4PhpqW2tkQU0CiNX53lscQ2L8XyLa5/Ym8BTAU3CUxofdBZwUexcgImWdyxNVEypXBLQKFzi67qz61hX/jUX1yRkrvuc" +
            "sceFMMac2cmql4Bjqpe8dUcT0CiMVpH98cR1LMb+PWxJ4IKAJuECnl2LC7j4FSc14Z1AmuPrLmZPCdQQ0CjUUG03p2tZO+ulV9Ik" +
            "LF3+YZKPC16MYQISyLQCjrNpSyuxgwIahYNgBTYvOUVcy2KUnNNcBN4JaBLecXjRQcBFrgP64ks65hY/AKT/r4BG4V+KtE9cz9KW" +
            "bvzANQl7a2S70gJxYYtRel7zEdgj4Njbo2SbFQQ0Cvmr7HqWv4ZDZqBJGLIs0wflgjZ9iVMk+NdxmCJSQRIgQOBzgbiexfh8K58S" +
            "OCCgSTiAZdMiAi5iRRhNUkjA8VgI0jSpBWb81YTUBbkQvGvaBTy7vhfQJLz38KqeQFy4YtRbwcwEzgmselxG3iXHOX17jSKgURil" +
            "EtfjiPP6+ixmWF5gzCZh+bJMB+CCNV1Jp0toxmP0j1uVIq9n4/Zx0Z9W6xQN2mTvBDQK7zhSv9jOx9RJCL6vgCahr/8Kq8eFaoU8" +
            "5bhDYPBNMh+rEfvH8c0g3h/jiteDhCaMBwIahQcoid9yviUuXu/QNQm9KzDv+nFhijFvhjKbUSDLMRtx3o9stbiPPZ5ni3/2eI82" +
            "CrN7ZM8vzrEY2fMQf2MBTUJj8EWWczFapNCTpjnq8RtxbWM2+i2v7XG2/DLmo1HIWLXPY47z6/MtfErgTuC/b3cvPCVQQMBFqACi" +
            "KboLjHIcRxzb6I7SMIDIueFylnoioFF4ApP4bedW4uK1Dt2vJLQWn3e9uPDEmDfDZJkJ97JAj+M51rwfl5MwAQECBD4IxDUm/mKD" +
            "D297SeC9gCbhvYdX5wTignNuT3sRGFug1bEd68QYW6NddP4L9nPr1p+oRWvxNuvFX2zgmtPGOu0qmoS0pRsi8LjAxBgiGEEQqCRQ" +
            "6xiPebdRKfSU07opHa9sajJeTUpFFNegUnOZ55LAeDtrEsarSZaIXFiyVEqcJQRKHu8xV4wScc02h5vRcSuqNuPW5mpkcT2KcXUe" +
            "+08moEmYrKCN0nEx+QDt5RICV4/72D/GElgnknQTegKt8S5q1Bi88XKuT43BR19OkzB6hcaLz0VkvJqIqJ3AmeM/9onRLsp8K416" +
            "85lPUsQErgm4Vl3zm2pvTcJU5ayaTFw4YlRdxOQEEgjsPQ9iuxgJUuoaogahK//hxdXrMFm6HRa4bqWrSZeANQld2NMt6oKRrmQC" +
            "rizw2TkRn8WoHMIU07vhzFlGdctZtyNRxzUsxpF9bDuZgCZhsoJWSGe4i0SFHE1J4IzAx3MjXsc4M9eK+7jRzF31X3OHL/qdAq5p" +
            "O6Fm3EyTMGNVy+QUF4YYZWYzy+gCbtjOVSjOkW2cm2HNvR4db2tK5M36x7yhi/ygQFzjfjm4j80nENAkTFDECinEBaHCtKYcVGC7" +
            "YdseBw1TWJMIOM4mKeQtDbW8ISzy88Mtz5P3Brc9/aQU0CSkLFvVoF0EqvION/nHL/mPr4cLWECpBRxfqcv3MHg1fcgy7ZvuEaYt" +
            "7deJaRK+Nln5na9O/pUxFs7dl/7Cxa+YuuOqIq6pCTQUcK/QELvnUpqEnvrjrB0nfIxxIhJJC4HPbto++6xFbNaoK9B6dsdTa/G2" +
            "66lvW+8RVot7ht9GCEQM9QQ0CfVss8wcJ3qWWMVZTmDPl/qebcpFZCYCBDIL/JQ5+Hlib5rJd7fV3EPcEGb90STMWtl9eTm59zmt" +
            "vJVGYeXql8ndMVTGcfRZfh49QPFVE3AvUY2278SahL7+71Zv/MJJ3Rh8oOWO3rQd3X6gVIXSWcCx07kAjZdX78bgAy3nnmKgYpQK" +
            "RZNQSjLXPE7mXPUqGe3ZL/Gz+5WMPetc4iawkoBrxUrVfp+re4v3HulfaRLSl/BQAnECxzi0k40J/CPgy/8fCA+7BBwvu5hslFdA" +
            "5A8E4h7DH2h+AJPxLU1CxqqdizlO3HN72msWgRI3bSXmmMVTHs8Ffn3+kU8WEHCdWKDIn6ToDzR/gpPpo2WbhExFKhCrBqEAoin+" +
            "FXAD8C+FJ08EfnzyvrcJEFhHwL1H8lprEpIXcEf4TtIdSAtsUvrGvvR8pUpgnv4Cjo3+NRghAsfBCFXoH4N7kP41OB2BJuE03fA7" +
            "xokZY/hABVhdoNaXda15q4NYgACBJgK/l1vFTIkF3IskLZ4mIWnhXoTthHwB5ONiAhqFYpRTTOR4mKKMxZL4vthMJsouEPclMbLn" +
            "sVT8TZqEpUT7J+sk7F+DkSJocdPWYo2RTMVCgMB+AX+Ifb/VClu6R0lUZU1ComLtCNXJtwPJJsUE7ifSKNxreE6AwCbgD7FvEh43" +
            "Afcqm8Tgj5qEwQu0M7z4O4mddDuxFtqs9Y176/UWKmWKVNU/RZn2BFl8G8dGcdL0E7pnSVBCTUKCIu0IMf5O4h2b2YRAdQE3A9WJ" +
            "LUCAAIEpBDQKrct4cD1NwkGwwTaPEyzGYGEJZwCBnjfrPdcegH7JENR8ybIfStoxcohrmY3jHibGMglnSlSTkKla72N1Ur33mP1V" +
            "tvzcEGSrmHgJECDQT8A9TT/7pytrEp7SDP2Bk2no8nQPbpQb9FHi6F4QARB4LrDUJ64JS5X7cLLubQ6T1d1Bk1DXt8bsTqIaquas" +
            "JeCmoJbsOPOq8Ti1EAmB7ALz3ONkr8Qtfk3CDSHRj5MnUbE6hTriDduIMXUqj2UJLC/gerD8IfASwL3OS6I2G2gS2jhfXSVOmBhX" +
            "57H/PgFblRdwY1De1IwECBCYVSDueWLMml+KvDQJ45fJSTJ+jUaJcPQb8dHjG6WO4qgmYOJBBFwLBilEgjDcA3UskiahI/6OpZ0c" +
            "O5BskkrAzUGqcr0MVj1fEtmAAIGLAq/vhS4uYPfHApqExy4jvOukGKEKeWLIdLOWKdY8R4BICeQScB3IVa/e0bon6lABTUIH9B1L" +
            "rnQy7OCwyYQCbhAmLKqUCBAgUFHAvVFF3EdTaxIeqfR9z0nQ1z/j6llvuLPGnfEY6RCzJQm8FHANeElkgw8C7pE+gNR8qUmoqXt8" +
            "bgf/cTN75BZwk5C7fqInQGA1gf75uldqVANNQiPoF8vEAR/jxWY+JjClgEZhyrJKigABAtUE3DNVo/0ysSbhi0WvZy0P9F45Wree" +
            "wCw32LPkUa/SZiYwp4Bzf866tsgq7p/+aLHQqmtoEvpWPg7wvhFYncA4Am4WTtfCjgQIEFhS4Jtb1u6lbgg1fjQJNVT3zemg3udk" +
            "q+cCM95Uz5jT8wrm/uTP3OGLfiAB5/2zYnh/r4B7qr1SB7bTJBzAKripg7kgpqmmE3DDkKOk3+YIU5QECCwi4N6qcKE1CYVB76Z7" +
            "9tRB/EzG+wS+CGgUvlh4RoAAAQL7BNxj7XPatZUmYRdTsY0cvMUol59ohZvoQXNc/tgDQKCGgPO9huqac7rXKlR3TUIhyB3TOGh3" +
            "INmEwAcBNw4fQAZ66Zo2UDGEUkDAFDMJuD4VqKYmoQDiiyniQI3xYjMfE9gtsNqN82r57j4QbEhgMgHn+mQF7ZyOe6+LBZilSbjI" +
            "YHcCBAgQIECAAIHJBDQKFwqqSbiAt2NXB+cOJJsQeC7w1yfOo78Y/IsAAQIETgj4DjmBFrtoEkKh/IgDMkb5mc24uoBfjjKAJFYA" +
            "ABAASURBVF/9CJA/gRkEnufgGvfcxifnBdyTnbDTJJxAe7HLLy8+9zEBAvsFXNj3W9mSAAECBJ4L+D55bvPwkzNNwsOJvPmXQByA" +
            "P/z1zL8IECBAgAABAgRGEoj7tJHiGToWTUK58jjwylma6bFA5V+Gf7xox3edUx3xLU2go8Bq17qO1EsuHd8tMZZM/kjSmoQjWs+3" +
            "dbA9t/EJAQIECPQUsDYBAo8E3Ls9Url7T5Nwh3HyqYPsJJzdCHwi4Lz6BGegj9RpoGIIhQCBwwKpr2GHsz24gybhINiHzR1cH0C8" +
            "rCaw0i+/+8P/1Q4jExNII7DSNS9NUSYN1L3ck8JqEp7A7HjbQbUDySbPBLz/iYA//P8Jjo8IECBAoLiAe7oHpJqEByg73nIw7UCy" +
            "CYETAr+d2McuBMYREAkBAlkF3Nt9qJwm4QPIjpcOoh1INikq8GvR2cae7LuxwxPdAwHXxAco3iJAIKXA0+tZymwuBq1JOAbo4Dnm" +
            "ZesyAj+WmcYsBAgQSCXgzyWkKtc0wbrX+6eUmoR/IHY8OGh2II25iaiSCDjHkhRKmAQIEJhcwPfRrcCahBvCjh8Hyw4kmxAgsKxA" +
            "n2vkstwSJ0CggcDy1zVNwuujbPmD5DWRLSoK/FRx7pGm9teejlQNsRAgQKCjwEBLL30PqEn4/Ehc+uD4nManjQR+brRO72X8tae9" +
            "K3B9fdfL64Zm+FrAn0v42sQ7bQWWvbZpEp4faMseFM9J9nxiGwIECBAgQIDAVAJL3hNqEh4fw0seDI8pvEuguoDzrTpxgQVMQYAA" +
            "gbUFlvuu0iR8fcAvdxB8TeCdQQRW+fMIg3ALo4CA62cBRFMQaClgrUMCS13jNAnvj42liv8+da8GFFjlzyMMSC8kAgQGEvh9oFiE" +
            "QmCZe0VNwpeDPWHRvwTvGYGkAs67pIX7JGw1/QTHR6cEvj+1l50I1BNY4jqnSfj7AFqi2H+n6t8ECAwvkD9A19T8NZQBAQKfC0x/" +
            "ndMkvL1NX+TPj3GfEiBAgAABAi0ErDGdwNT3kKs3CVMXd7pTUUKzCTj/Zqvo+3zU972HVwQIzCkw7bVu5SbhYFHnPLJlNayA/4HQ" +
            "sKURGIGhBOK7LMZQQVUIxjWxAqopiwlMeQ6u2iRMWcxih7qJCKwkINeaAq619XTDNka9FcxMgMARgenOxxWbhOmKeOQIti2BQQSc" +
            "h4MUokEYal0emekOU5sQ6CAw1bm5WpMwVfE6HPyWJECAwBkB194zao/3YfnYxbsERhGY5hwdtEmoUudpilZFx6QECBAgMLrAZ99j" +
            "n302el7iIzCbwBTn4ypNwhTFmu0Mks9TgXn/gN7TlH2wgIDr8LUi/3Jtd3sTINBYIP01b4UmIX2RGh/UliNQW8A5WVt43PnV/lxt" +
            "wu2Hc7u22csqBAg8FIhz9+EHGd6cvUlIXZwMB5AYCRAgcFDAdfkYGK8vXn6V9YuFZ3kE0p7D/317y6N8MNK0RTmYp80JECCQTcD1" +
            "uU7FuNZxNSuBqwIpz81ZfyUhZTGuHoH2J/BOwAsCYwu4Tr+uD6PXRrYgkEUg3fk8Y5OQrghZjm5xEigg4PwsgDjRFI6H58V8avN8" +
            "F58QIDC4QKrzerYmIRX+4Aey8AgQINBCwHX7a2UmX5t4h8AsAs/O7+Hym6lJSIM+3FEgIAIECPQViOt3jL5R9F89DGL0j0QEBAjU" +
            "FEhxns/SJKTArnm0mbuzQLnl/e0d5SzNlE9g5Wt5qdxLzZPv6BExgVwCw5+rMzQJwyPnOmZFS4AAga4CQ13TG0hEvjEaLDXFEv5D" +
            "yhRllEQGgRmahAzOYiRAgACB/QJx0xxj/x45t1whx5yVEfXsAqPkN/Q1IHOTELAxRim0OAgQIECgrMCs1/jIK0ZZLbMRIJBRYNhr" +
            "QeYmIeOBIOYSAubIKjDshTAr6CJxx3ETY4Z0f7slMUsut1T8ECBQSGDI60LGJuGPW0GGxLzF5YcAAQIETgq82C2u+zFebDbsxxH7" +
            "d8NGJzACBHoLxDWidwzv1s/WJPxyi/6b2/BDgAABAmsKxBdpjCzZR6wxssQrTgKlBcy3X2Coa0W2JuGH/c62JECAAIGJBeLLNMaI" +
            "KUZc2+gRX6zdY11rEiBwXWCY8zdTkzAM2vX6J5pBqAQIEBhbIL4b7kevaEeIoVfu1iVAoKxAXE/KznhitixNwhBYJ3ztQoAAgSEF" +
            "Jg4qvi/uR81UW61TMwdzEyAwpkBcX7pGlqFJ6I7UtUIWJ0CAAIErAvEd8nEcne/j/tvro/PYnkBtAfPPJRDXmm4Zjd4kdMXpVhUL" +
            "EyBAgEBNgfhuOTJqxmJuAgQIfCYQ16rPPq/22chNQjeUatqvJvY5AQIECBAgQIAAgQEERm0SNAgDHBxCaC7wn+Yrtltw6XO6HbOV" +
            "CBAgQGBCgS7foaM2CRPWV0oECBAgQIDARAJSIdBSoHmjMFqTEAAxWqJbiwABAgQIECBAgMDoAk3vkUdrEtoVx0oECLQUmPm3UrV0" +
            "tBYBAm9vv775h8C6As0ahZGahGZJr3tcyZzA/AIyJEBgeoH/N32GEiTwuUCTe+ZRmoQmyX7u7VMCBAgQIEBgUIH7sH6+f+E5gUUF" +
            "qt87j9AkVE9y0YNH2gQIECBAYEYB9w0zVlVOZwSqngttmoTnaVdN7vmyPiFAoLHAH43XsxwBAgQIEFhB4JdaSfZsEjQItapqXgKN" +
            "BA4s882BbW1KgAABAgQI7BP4Yd9mx7fq1SRoEI7Xyh7zC8x8XvjbjeY/fmU4j4BMCBDIJRD3DzGKRt2jSfitaAYmI0CAAAECBAgQ" +
            "IEDghcCxj3s0Cd8dC9HWBAgQIECAAAECBAi8ECj6qwmtm4Siwb+A8jGBqQQkQ4AAAQIECBB4IVDsXrtlk1As6Bc4PiZAgAABAlkE" +
            "xEmAAIHSAkXuuVs1CUWCLS1oPgIECBAgQIAAAQLlBbrPePneu0WTcDnI7swCIECAAAECeQT8bWJ5aiVSAjUFLt2D124SLgVXU83c" +
            "BD4T8BkBAgQIECBAYGWB2k3CyrZyJ0CAAIGxBERDgACB1QRO/wf7mk3C6aBWq558CSwi4LdALFJoaRIgQKCtgNVeCJy6J6/VJJwK" +
            "5kWCPiZAgAABAgQIECBA4LjA4XvzGk3C4SCO52mPmQTkQoAAAQIECBAgUF3g0D166Sbh0OLVKSxAgAABAr0ErEughoD7jBqq5lxJ" +
            "YPc5VLpJWAlZrgRqCOw+eWssbk4CBAgQIPC5gE9XESjVJMSNTYxV3ORJgAABAgRGFPAXBIxYFTERGEtg1z17qSZhrNRF81TABwQI" +
            "ECBAgAABAssLvGwUSjQJLxdZvgwACBDYBPxXzk2i7KPZCBAgQIDAUYFP7+GvNgmfTn40UtsTIECAAAECBAhsAh4JVBd4ei9/pUn4" +
            "pXrYFiBAgAABAgQIECBAoLnAlSbhh+bRJltQuAQIECBAoKHA7L+d7+l/8WxobCkCMwo8PLfONgkPJ5tRTU4ECBQXyH4jUxzEhAQI" +
            "ECBAoLPAV/f2Z5qErybpnJTlCcwm4BybraLyIUAggYAQCSwv8O7+42iT8G7n5SkBECBAgAABAgQIEJhH4N97/SNNwr87jeggJgIE" +
            "CBAgsLCA38a3cPGlTqCwwP9ivr1NggYhtAwCBEoJ/L5zIpsRIECAAAECbQV+ui33f3ubhNu2fggQIFBM4PtiM5mIAIGEAodD9h8r" +
            "D5PZgcA1gb1Ngl/GvOZsbwJHBfx/SI6K2Z7AugK+o9etvcwJ1BCIX0n4z94mIQL49yIULwwCBKoK+P+QVOU1OQECBAgQIPBAIBqE" +
            "n+P9I01CbK9RCAWDwJwCrbNyPWktbj0CBAgQIPBcIL6X/2oQYpOjTULsExPEo0GAAAECBAgMLyBAAgQIvBT46v7+TJMQq8REMeK5" +
            "QYAAAQIECPQRWOG72B9a7nNsWXV0gXLxPbyOnG0StrAeTrp96JEAgUsCK3wxuoZcOkTsTIAAAQIELgk8/R6+2iREVE8njw8NAgQe" +
            "CniTAAECBAgQINBT4NN7+BJNQiT36SKxgUGAAAECBOYXaJqh796m3BYjMJXAy+tHqSYh1F4uFhsZBAgQ+CDg2vEBxEsCBAgQGExg" +
            "rnB2fe+WbBKCb9eisaFBgAABAgQInBZY5ft2hT+bdfogsCOBEwK7rx2lm4SIdffisbFBoIFA5iVW+YJ03ch8lIqdAAECBDIIHPqu" +
            "rdEkBNKhIGIHgwABAgQIHBNYdmvfscuWXuIETgnENSPGoZ1rNQkRRATzZzwxCBAgQIAAAQIHBVb5ldSDLAtsLsWSAnE/fmq+mk1C" +
            "BPTt7V+ng7vt64cAgbe3/y2C4FqxSKGlSYAAAQJNBC59r9ZuEjaBS0Fuk3hMISDI8gI/lZ/SjAQIJBXwfZq0cMIm0Fjg8rWiVZMQ" +
            "LpeDjUkMAgSmFnCdGLa8AiNAgACBJAJFvktbNgnhWiTomMggQIAAAQKLCaz0HerPI7Q6uK0zm0Cx60TrJiEKUSz4mMwgsIjASl+Y" +
            "fnvVIge1NAkQIECgmEDcX8coNmGPJiGCL5pETLjokDaBGQV+njEpORG4KOB78yKg3QlMLFDl+tCrSYg6RUIx4rlBgACBe4HFrw33" +
            "FJ4TWE7gl+UyljCB8wLVvi97NgkbR7XktgU8EphE4LdJ8pAGAQLHBFb7nvzhGE+irYVKoKxA1WvDCE1CcFVNMhYwCEwg8N0EORxJ" +
            "wXXhiJZtCRAgQGAlgerfkaM0CVHU6snGIheGXQkQIECAQGuB1b4b/2gNbD0CyQR+vcXb5LowUpNwy/mtSdKxkEEgqcBKf8tRlKjB" +
            "NSGWMQgMKbDi3/T1zZCVEBSBMQTiO/HHVqGM1iRE3gEQI54bBAgQIEBgVQF/09eVytuXwFwCze+NR2wStpI2x9gW9kiAwFACrgVD" +
            "lUMwBKoJrPYrpdUgTTydQJfvwVGbhK26XVC2xT0SGFTAF+mghREWgcICzvXCoKYjkFCg273w6E1C1LIbTixuECBQUuD0XK4Dp+ns" +
            "mFxAo5C8gMIncFIgvvdinNz9+m4ZmoTIMpBixHODAIG3txX/Z0OuAY78VQXGbxSuV2aFHK8rmWEVgSG+77I0CdtBMQTaFoxHAh0F" +
            "/M+GOuJbmkAHATfRHdAtSaCDwDD3utEkdMj/0pLD4F3Kws4ECJwRcP6fUbPPLAKzNgqz5jXLcSePdgJDfcdlbBKiVEMhRkAGgQ4C" +
            "L75YO0TUZknnfxtnq4wpsOp5P2Y1REWgjEB8r8UoM1uhWbI2CZF+YMaI5wYBAgQIEFhD4O1No7BKpeW5gsCw97KZm4TtwBkWdwvQ" +
            "IwECxQWc98VJTZhMYJZGYZY8kh0+wh1E4N132SAx/RvGDE1CJDM0cgRoEKgksPIXrPO+0kFl2jQCK5//aYokUAJPBIb/DpulSQj/" +
            "4bEjSGNWAXl1EnDed4K37DACmRuFzLEPcwAIJJ1AfG/FGD7wmZqEwA70GPHcILCKgC/aVSohPK6wAAAQAElEQVQtz/YCOVZ0DchR" +
            "J1ESSHWPOluTsB1+qYqwBe2RAIFTAs73U2x2mkwgW6OQLd7JDhfpdBBI9101a5MQtU9XjAjaIHBSYPUvXOf7yQPHblMJrH4dmKqY" +
            "kplG4NdbJim/o2ZuEm41eYuiRHHiuTGNgEQIPBSI8/3hB94ksJBAhkYhQ4wLHTJSrSgQ30s/Vpy/6tSzNwmBF8WJIsVzg8DMAr54" +
            "3/76DwNv/kkqIOxSAq4FpSTNQ+CcQNx3xji39yB7rdAkbNTpi7Ul4pEAAQIECLwQ0Ci8APJxO4HFVvpzlnxXahKiZtEoxIjnBoEZ" +
            "BdwYvPnVhDf/EPhbYMTrwYgx/a3l3wSuC8Q95rfXpxljhtWahE09irg99/ipgA8JpBRwjqcsm6ArCLgpr4BqSgIPBKb73lm1SYja" +
            "TlfMSMogcBP47Tb8vPkVhbfP/vHZSgKjNAqjxLFS7eVaXyDuJ2PUX6nxCis3CUEdRY0Rzw0Cswh8N0siBfJwfhdANMUUAr1v0Huv" +
            "P0UR9yRhm6YCU3/HrN4kbEfS1EXekvS4lIAv5C/ldn5/sfBsbQHXhbXrL/tyAvG9EqPcjAPOpEn4UpQBiv0lGM8IECgq4Pwuymmy" +
            "xAI9GoUeayYukdAHF1jm+0ST8P5IjML/9P4trwikFfDF/L50cX6/f6fVK+sQGEvAtWGseogmj8BS3yOahK8PzJ9vby11ENzy9UNg" +
            "FQHn9iqVlucrgVaNQqt1XuVb5XOTLiWw3PeHJuH58b3cwfCcwieJBXxBf1085/bXJt5ZU8D1Yc26y/qYQHxnxDi21wRbL9wk7Kpe" +
            "HBQxdm1sIwIE0gg4r9OUSqCVBWo2CjXnrsxiegJ/CSz9XaFJ+OsYePmvpQ+Slzo2GF1grS/q/dVwXu+3suXcAq4Rc9dXdscF/rzt" +
            "svx3hCbhdhTs/Fn+YNnpZLMxBdwEPK5LnNcxHn/qXQLrCJS+RpSe722dUsi0s0B8J3zbOYYhltckHCtDHDgxju1lawIERhdwXo9e" +
            "IfG1ECh1Y19qnhY5W4PAvYDvgjuNRk3C3YpzPHUQzVHH1bLwxf15xZ3Xn/v4dA0B14k16izL9wJx/Y/x/t3FX2kSzh8AcTDFOD+D" +
            "PQlkF5gvfuf0fDWV0XGBK43ClX2PR2oPAtcFXPefGGoSnsAceNvBdQDLpt0FfIG/LoFz+rWRLSYXuKXnWnFD8DO9gOv9JyXWJHyC" +
            "c+CjOMhiHNjFpgS6Cfjyf00f53OM11vagsC8AkevFUe3n1dOZqMLxPU9xuhxlo7v0HyahENcLzd2wL0ksgGBVALO6VTlEmwFgT92" +
            "zqlB2Alls64CcU2P0TWILItrEspXysFX3tSMIVB2+ELf7xnn9O/7N7clgakEvpkqG8msLBDX8pXzP5y7JuEw2a4d4kCMsWtjGxHo" +
            "JKBR2A///W1T5/QNwU95gQQzxrXil0/ijM8/+dhHBLoLuH6fKIEm4QTagV3ioIxxYBebEiAwsIDzeeDiCK2qwA+32R81A4/eu23q" +
            "h8AQAnHNjtEjmPRrahLalNAB2sbZKscFfMEfN4vzOcbxPe1BIL/A//KnIIMFBOIaHWOBVOulqEmoZ/txZgfrR5GRX68Vm0bhXL3j" +
            "nI5xbm97jSCgfser8NPdLq4ddxieDiPgvC5UCk1CIcid08SBG2Pn5jYjQCCBQJzTMRKEKsR/BKJeMeLl9hjPjX0C0RzE2Le1rQi0" +
            "E3A+F7TWJBTEPDCVg/gAlk2bCPjCv87svL5uWHuGqFGMj+s8eu/jNl4TIDCuQJzDMcaNMGFkmoR+RYuDOUa/CKxM4L2ARuG9x5lX" +
            "cU7HOLOvfeoKvKrLq8/rRmd2AgTOCjh3z8q92E+T8AKowccO7gbIltgtoFHYTfXphnFex/h0Ix9WF4j/v0XUIcaexfZut2cu2xAg" +
            "UFcgztcYdVdZeHZNwhjFj4M8xhjRiIIAgVICcV7HKDVfqnk6Bvvrbe1wj/+/xe3poZ/Y79AONiZAoLmA87QBuSahAfKBJRz0B7Bs" +
            "Wk3AryaUp41zO0bcvJaf3Yz3AuH84/0bJ57HHCd2swuBJQR6JhnnZoyeMSyztiZhvFLHwR9jvMhEtJKARqFOtePmNc7v+G0wdVZY" +
            "c9Yw3UYpgZiv1FzmIUDguoBz8rrhoRk0CYe4mm5c52RomoLFkgtoFOoVMH4bTJzjMeqtMvfMYbeNWpnG/LXmNi8BAvsE4jyMsW9r" +
            "WxUT0CQUo6wyUZwUMapMblICOwT831V3IF3cJM7xbZyeaqEdW1vFegvxSpXAUALOv47l0CR0xD+wdJwkfnvCATCbFhO4/7+rFpvU" +
            "RE8F4lzfxtONFvxgM4nHHun3WrdHrtYcS2DVaOKci7Fq/kPkrUkYogy7gth+e8KujW1EoKCA33ZUEPPAVPEFeT8O7Jp+0z9vGYyW" +
            "e8RzC8sPAQIVBeI8i1FxCVPvFdAk7JU6s12dfeLkiVFndrMSeCygUXjs0vLdOO+30XLdFmvFr5RuucXjty0WPbFGxHZiN7sQILBD" +
            "wPm1A6nlJpqEltpl13IylfU022sBjcI/RgM8xPl/P7L91aoR73388SulA7DuCiHi3rWhjQgQ2CUQ51SMXRvbqJ2AJqGddY2V4qSK" +
            "UWNucxJ4JKBReKTS/73tr1aN68H96B/Z29t9PNvziPct8T+RR+Lwhf5EwNvtBZxL7c13r6hJ2E019IZOsqHLIzgC3QTi2vBsbEHd" +
            "/1af7b1XjzHn/R9qj9fPxqu5sn4e+WaNXdwEegvE+ROjdxzW/0RgnibhkyQX+ShOthiLpCvNjgJ+NaEjfsGl43oR4/63+sTrPSPC" +
            "+Pn2r23b29MlfyL/JROXNIGTAnHOxDi5u91aCmgSWmq3WStOvhhtVrPKqgLNGoVVgeWdRsD1Nk2pBNpZwLnSuQBHl9ckHBXLs72T" +
            "MU+tskYajUKMrPGLm0ApAdfb45L2WEcgzo8Y62Q8SaaahEkK+SSNOCljPPnY2wSKCPxSZBaTEMgt4Fqbu36iryPgvKjj2mTWc01C" +
            "k9AsUlAgTtL7P2RYcGpTEXj74c0/BAiEQFxr49EgsLpAnAsxVndInb8mIXX5DgW//SHDQzvZeC2BC9n6bUcX8Ow6lYAbo6nKKZmD" +
            "AnH8xzi4m81HFNAkjFiVujHFyRuj7ipmX1FAo7Bi1eX8SGC0a+yjGL1HoLSA4760aOf5NAmdC9Bx+TiZY3QMwdITCmgUJiyqlE4J" +
            "uL6eYrNTQoE41mMkDD17yHXj1yTU9c0wuxM7Q5VyxahRyFUv0dYTcH2tZ2vm/gJxfMfoH4kIqghoEqqwpps0TvIY6QLPHPDksWsU" +
            "Ji+w9HYLuLbuprJhEoE4pmMkCVeYZwU0CWfl5twvTvoYc2Ynq9YC0SjEaL2u9Qj0FHi0tuvqIxXvZRRwLGes2smYNQkn4SbfzUVg" +
            "8gI3Tk+j0BjcckMKuK4OWRZB7RSI4zfGzs1n3Gy9nDQJ69V8b8ZxMYixd3vbESBAgMDnAq6pn/v4dDyBOGZjjBeZiKoLaBKqE6df" +
            "IC4OMVInIvjuAvGrCTG6ByIAAp0FXE87F8DyuwR+v23lWL0hrPyjSVi5+sdyj4tFXDSO7WVrAu8FNArvPby6JpB177ieZo1d3PML" +
            "xPH5/fxpyvCVgCbhlZDP7wXiohEXj/v3PCdwVECjcFTM9jMKuJbOWNXcOcUxGWOALIQwgoAmYYQq5IshLiIx8kUu4lEENAqjVEIc" +
            "PQVcR3vqW3sTiOMwxvbaI4G/BDQJfzH410mBuKjEeLe7FwR2CmgUdkLZbGoB19Cpyzt0cj/donP83RD8PBbQJDx28e4xgbjIxDi2" +
            "l60JvL1FoxCDxfgCIqwn4PpZz9bMjwXimPv58UfeJfC3gCbhbwf/LiMQF50YZWYzy0oCGoWVqi3XRwKunY9UvFdaII6zGHfzekrg" +
            "sYAm4bGLd68JuABd81t1b43CqpWX9ybg2rlJeCwtEMdWjNLzmm9iAU1C8uIOHH5cjGIMHKLQBhTQKAxYFCE1FXDdbMo9/WJxPMWY" +
            "PlEJlhfQJJQ3NeN7gbg4xXj/rlcEngtEoxDj+RbzfyLDtQVcM9euf4ns4xiKUWIucywqoElYtPAd0o6LVYwOS1syqYBGIWnhhF1E" +
            "wPWyCONok1SPJ46bGNUXssD8ApqE+Ws8WoZx8YoxWlziGVMgGoUYY0YnKgIECIwj4Lt1nFpMEYkm4UAZbVpUIC5mMYpOarJpBTQK" +
            "05ZWYk8EHPNPYLz9lUB8l8b46gNvELgioEm4omffEgJxYYtRYi5zzC1Q66ZpbjXZZROI4zxGtrjF214gvjtjtF/ZiksIaBKWKHOK" +
            "JONCFyNFsILsJhA3TzG6BWBhApUE/neb17F9Qyj3M+1M8V0ZY9oEJTaGgCZhjDqI4otAXPhifHnHMwJfC7iZ+trEO3kF4nj+KW/4" +
            "Im8kEN+NMRotZ5nVBYZtElYvjPzf4kIYAwWBZwJxYxXj2efeJzC6QBy/MUaPU3x9BeK7MEbfKKy+nIAmYbmSp0vYhTFdyT4NuMaH" +
            "cZMVo8bc5iRQS8AxW0t2nnnj+y/GPBnJJJWAJiFVuZYNNi6SMZYFkPguATddu5hs1FkgjtMYncMovbz5CgrE912MglOaisBxAU3C" +
            "cTN79BOIi2aMfhFYeXSBuPmKMXqc4ltTwLG5Zt33Zh3fbzH2bm87AlUF/moSqq5gcgLlBeIiGqP8zGacRSBuxmLMko88cgvEsRgj" +
            "dxairyUQ32cxas1vXgKnBDQJp9jsNIhAXFRjDBLOcGEI6O0tbsx+A0Ggk0AcfzE6LW/ZwQXi+yvG4GEKb1UBTcKqlZ8r77jIbmOu" +
            "zGRTQuC72yRxo6ZZuEH4aSIQx1uMSouZNrmA76vkBVwlfE3CKpVeJ08X33VqfTTTrVk4up/tCewViMYgxt7tbbeWgO+ntep9PNvB" +
            "9tAkDFYQ4RQTcDEuRjndRHETF2O6xCTUTeCX28qOqRuCn4cCvo8esnhzdAFNwugVEt9VgVYX56tx2r+9QNzUxWi/shVnEYjjJ8YP" +
            "syQkj2IC23dPPBab1EQEWgpoElpqW6unQFyoY/SMwdpjCsRNXowxoxNVZ4GHy8fxEuPhh95cWiC+Z2IsjSD5OQQ0CXPUURb7BeLi" +
            "HWP/HrZcRSBu+mKskq88jwvE8RHj+J72mF0gvldizJ7nPPnJ5KWAJuElkQ0mFYiL+TYmTVFaJwXiJnAbJ6ew20QC27EQjxOlJZVC" +
            "Ar5HCkGaZjwBTcJ4NRHRa4HSW7jIlxadZ764MYwxT0Yy2SsQdY+xd3vbrSPw+y1V3xs3BD9zC2gS5q6v7I4JuOgf81pp67hZ3MZK" +
            "eTfOdYjl1HmIMgwZxPYd8f2Q0QmKQGEBTUJhUNNNIbB9EcTjFAlJoqiAm8iinENM9sctCnW9Ifh5KuD74CnNjg9sklJAk5CybIJu" +
            "KOCLoSF2sqW2m8p4TBa6cP8RiNrF+Oaf1x4IECBA4B8BTcI/RxQ65AAADptJREFUEB6eCvjg7S0ahW28+YfAA4G40YwR/0X6wcfe" +
            "Gkgg6rSNgcISyuACjpnBCyS88gKahPKmZpxbQLMwd32vZhf/RXq7mRi8Ybiaapr9t3psj2kCFygBAgR6CmgSeupbO7OAZiFz9drE" +
            "ft8wxA1qm1WtEgL/u/0rzGPcnvohUExg/GOqWKomWl1Ak7D6ESD/qwJbsxCPV+ey/9wCcXNxP+bOtn1297Y/tV/eigsJbMfaQilL" +
            "dUUBTcJYVRdNboFoFGK4Qcldx1bRbzca22OrdWdZZ3PbHmfJSx55BOLYyxOtSAkcFNAkHASzOYEdAj/ftolmIcbtqR8CuwTihuN+" +
            "7NppoY3ubeL5QqlLdWABx+LAxRHaNQFNwjU/exN4JRCNQoxX2/mcwEeBuPl4ND5uN9vrRznHe7PlKZ8ZBP7OwfH5t4N/TyagSZis" +
            "oNIZViAahW0MG6TAUgjEDcmjkSL4uyAf5RDv3W3iKYE0Ao7dNKUS6F6BlZuEvUa2I1BaYGsWfi09sfmWFoiblD2jJtKe9bdtasZh" +
            "bgI9BOLY7rGuNQlUEdAkVGE1KYFdAj/ettoahttTP2UEzPJCIG5kao0XS/uYwPQCcW5Nn6QE1xDQJKxRZ1mOL7A1C/5mpPFrJUIC" +
            "BHoI5FlTo5CnViL9RECT8AmOjwh0EPA3I3VAtyQBAgQKC2gUCoOarr1AqyahfWZWJJBfYPvVhXjMn40MCBAgsJaARmGtek+XrSZh" +
            "upJKaFKBaBS2MVCKQiFAgACBTwQ0Cp/g+GhsAU3C2PURHYFHAluzEI+PPvceAQIErgnYu6SARqGkprmaCWgSmlFbiEAVgWgUtlFl" +
            "AZMSIECAwGUBjcJlQhOUEDgyhybhiJZtCYwtoFkYuz6iI0BgbQGNwtr1T5e9JiFdyQS8rsDuzLdmIR5372RDAgQIEKguoFGoTmyB" +
            "UgKahFKS5iEwpkA0CtsYM0JREVhdQP6rCWgUVqt40nw1CUkLJ2wCJwS2ZiEeT+xuFwIECBAoJKBRKAQ58jTZY9MkZK+g+AmcE4hG" +
            "4X6cm8VeBAisKnB//YjnqzpcyVujcEXPvtUFNAnViS2QU2C5qONLfhvLJS9hAgR2CWzXiHj8uMOj9z5u4/XXAhqFr028M4iAJmGQ" +
            "QgiDwEAC8WW/jYHCEgqBAgKmOCqwXQvi8dW+e7Z5NceKn2sUVqx6gpw1CQmKJEQCHQXiS38bv3aMw9IECLQR2M737fHoqrHf0X1s" +
            "//amUbh4FNi9vIAmobypGQnMKvDjLbG4AdjG7aUfAgQmENjO6XgskU6peUrEkmkOjUKmai0QqyZhgSKPn6IIkwrEjcA2/CpD0iIK" +
            "e0mB7bzdHmsgxNw15p19To3C7BVOlJ8mIVGxhEpgYAG/yjBwcbqFZuGRBOKmfRut4or1Wq010zoahZmqmTgXTULi4gmdwMACcXNw" +
            "PwYOVWgEphS4P//iea8ke67dK+cS6w7dKJRI0BzjC2gSxq+RCAnMIBA3CvdjhpzkQGAkgfvzK56PFttI8WSJRaOQpVKTxqlJmLSw" +
            "z9PyCYEhBOIm5n4MEZQgCCQR+PMW5/35E89vbw39kyHGEQE1CiNWZZGYNAmLFFqaBAYXiBuI+zF4uAOGJ6SZBX66JXd/fnx7e53x" +
            "J3LIGHfvmDUKvSuw6PqahEULL20CgwvEzcTHMXjIwiNQTODjsf9zsZn7TxS59Y8iUQT/hKpR+AfCQzsBTUI7aysRIHBNIG4u7se1" +
            "2exNYByB++M6no8TWZ1IVsixhpxGoYaqOZ8KaBKe0pT4wBwECFQUiBuNj6PicqYmUETg4zEbr4tMnGySVfO+WiaNwlVB++8W0CTs" +
            "prIhAQIJBOLG4+MoH7YZCewT+Hgsxut9e66xFY9zddYonHOz10EBTcJBMJsTIJBOIG5EHo10iQh4WIFHx1e8N2zAAwU2lNNALq9C" +
            "0Si8EvL5ZQFNwmVCExAgkFQgbk4+jvirJZOmI+xGAh+PmXjdaOlpl2F4rrQahXNu9topMFGTsDNjmxEgQOC5QPzVknHD8mg838sn" +
            "swk8qv/23my5jpJP+I4SS6Y4NAqZqpUsVk1CsoIJl8ByAuMkHDcxj4ZffRinRkcieVTL7b0j89i2nED4l5ttnZk0CuvUummmmoSm" +
            "3BYjQGBCgc9+9WG76dkeJ0x/2JSieQv3Z2PYwFcJ7EmeUa8nH3n7EwGNwic4PjonoEk452YvAgQI7BXYbnri8dX4fe+kC2/36uZ/" +
            "M47mbWGm1KlHDVMn0Cl4jUIn+FmXPdkkzMohLwIECHQV+P62etwgHRm3XVL//HSL/ki+bv5vYAv8xDGxQJrFU9QoFCddd0JNwrq1" +
            "lzmBrwW8k1EgbqYyj58zoou5iUAc100WmmwRjcJkBe2Vjiahl7x1CRAgQIBAI4HEy2gUzhVPo3DOzV53ApqEOwxPCRAgQIAAgeEE" +
            "NArnSqJROOeWaa+qsWoSqvKanAABAgQIECggoFE4h6hROOdmr5uAJuGG4IdAFwGLEiBAgMARAY3CEa0v22oUvlh4dkBAk3AAy6YE" +
            "CBAgQOCVgM+rCmgUzvFqFM65Lb2XJmHp8kueAAECBAikE9AonCuZRuGc27bXco+ahOVKLmECBAgQIJBeQKNwroQahXNuS+6lSViy" +
            "7AsmLWUCBAgQmE1Ao3CuohqFc27L7aVJWK7kEiZAgMA8AjJZXkCjcO4Q0Cicc1tqL03CUuWWLAECBAgQmE5Ao3CupCM3CucysldR" +
            "AU1CUU6TESBAgAABAh0ENArn0DUK59yW2EuTsESZGydpOQIECBAg0F5Ao3DOXKNwzm36vTQJ05dYggQIECgjYBYCCQQ0CueKpFE4" +
            "5zb1XpqEqcsrOQIECBAgsJyARuFYybetNQqbhMe/BDQJfzH4FwECBAgQIDCRgEbhXDE1CufcptxLk5C9rOInQIAAAQIEHgloFB6p" +
            "vH5Po/DaaIktNAlLlFmSBAhkExAvAQJFBDQK5xg1CufcptpLkzBVOSVDgAABAgQIfBAYqVH4ENrQLzUKQ5enfnCahPrGViBAgAAB" +
            "AgT6CmgUzvlrFM65TbGXJuFIGW1LgAABAgQIZBXQKJyrnEbhnFv6vTQJ6UsoAQIErgrYnwCBZQQ0CudKrVE455Z6L01C6vIJngAB" +
            "AgQIEHgi8OxtjcIzmc/f1yh87jPdp5qE6UoqIQIECBAgQOCFgEbhBdCTjzUKT2BmfHvcJmFGbTkRIECAAAECowhoFM5VQqNwzi3d" +
            "XpqEdCUTMIHcAqInQIDAQAIahXPF0Cicc0u1lyYhVbkES4AAAQIEhhTIHJRG4Vz1NArn3NLspUlIUyqBEiBAgAABApUENArnYDUK" +
            "59xS7PV3k5AiVEESIECAAAECBKoJaBTO0WoUzrkNv5cmYfgSCZDAeQF7EiBAgMAhAY3CIa5/N9Yo/EsxzxNNwjy1lAkBAgQIrCEg" +
            "y7oCGoVzvhqFc27D7qVJGLY0AiNAgAABAgQ6CWgUzsFrFM65/bPXWA+ahLHqIRoCBAgQIEBgDAGNwrk6aBTOuQ23lyZhuJIIKKuA" +
            "uAkQIEBgOgGNwrmSahTOuQ21lyZhqHIIhgABAgQGExAOAY2CY2BJAU3CkmWXNAECBAgQIHBAQKNwAOu2aQKvW5R+PhXQJHzK40MC" +
            "BAgQIECAwF8Cbnz/Ynj5L04viXJsoEnIUSdRfhDwkgABAgQIdBBwA/w5Op/PfVJ9qklIVS7BEiBAYGoByRHIIOBG+HGVuDx2Sfuu" +
            "JiFt6QROgAABAgQIdBJwQ/we/oXH+429yiGgSchRJ1ESIECAAAECYwm4Mf67Hhz+dpju35qE6UpaPiEzEiBAgAABAg8FVr9BXj3/" +
            "hwfFLG9qEmappDwIECBwTMDWBAiUEVj1RnnVvMscNQlm0SQkKJIQCRAgQIAAgaEFBrphbuK0Wr5NUEdbRJMwWkXEQ4AAAQIECGQU" +
            "WOXGeZU8Mx6DRWPWJBTlvD6ZGQgQIECAAIG0ArPfQM+eX9oDr0bgmoQaquYkQIDAewGvCBBYR2DWG+lZ81rnyDyYqSbhIJjNCRAg" +
            "QIAAAQJ/Czz992w31LPl87RwPvgioEn4YuEZAQIECBAgQKCUwCw31rPkUaquy8yzdJOwTJUlSoAAAQIECPQQyH6DnT3+HjWfZk1N" +
            "wjSllAgBAv8IeCBAgMBIAllvtLPGPVLtU8eiSUhdPsETIECAAIFVBFLnme2GO1u8qQ+OUYPXJIxaGXERIECAAAECMwlkufHOEudM" +
            "x8aQuTRrEobMXlAECBAgQIAAgXYCo9+Ajx5fu0pZ6U2T4CAgQOCKgH0JECBA4JjAqDfio8Z1TNfWxQQ0CcUoTUSAAAECBGYRkEdl" +
            "gdFuyEeLpzK/6fcIaBL2KNmGAAECBAgQIFBWYJQb81HiKKtrtscCB97VJBzAsikBAgQIECBAoKBA7xv03usXpDRVaQFNQmlR8xGo" +
            "J2BmAgQIEJhPoNeNeq9156vgpBlpEiYtrLQIECBAIIuAOAm8tb5hb72eEicU0CQkLJqQCRAgQIAAgekEWt24t1pnugIdTij5DpqE" +
            "5AUUPgECBAgQIDCNQO0b+NrzT1MIibz5/yQ4CAg8EfA2AQIECBDoIfCfSovWmrdSuKbtLeBXEnpXwPoECBAg0FDAUgRSCJS+oS89" +
            "XwpEQV4T0CRc87M3AQIECBAgQKCGQKkb+1Lz1Mix3JxmKi6gSShOakICBAgQIECAQBGBqzf4V/cvkoRJcgpoEnLWbbao5UOAAAEC" +
            "BAg8Fjh7o392v8dReHc5AU3CciWXMAECBFoJWIcAgUICR2/4j25fKEzTzCSgSZipmnIhQIAAAQIEZhXYe+O/d7vzTvZcQkCTsESZ" +
            "JUmAAAECBAhMIPCqAXj1+QQEUmgloEloJT3OOiIhQIAAAQIE8go8awSevZ83U5F3FdAkdOW3OAECBEoJmIcAgYUEPjYEH18vRCHV" +
            "WgKahFqy5iVAgAABAgQIXBV4vv/WGGyPz7f0CYETAv8fAAD//ypJK10AAAAGSURBVAMAmNkxmHRHsF4AAAAASUVORK5CYII=";

        /// <summary>
        /// Décode une image intégrée (base64) en ImageSource.
        /// CacheOption.OnLoad : l'image est lue tout de suite, le flux
        /// peut être fermé. Freeze : l'image est partageable et peut
        /// servir de valeur par défaut partagée entre les contrôles.
        /// </summary>
        private static ImageSource EmbeddedEyeImage(string base64)
        {
            byte[] bytes = System.Convert.FromBase64String(base64);
            using System.IO.MemoryStream stream = new(bytes);
            Media.Imaging.BitmapImage image = new();
            image.BeginInit();
            image.CacheOption = Media.Imaging.BitmapCacheOption.OnLoad;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }

        #endregion

        #region Dependency Properties

        /// <summary>
        /// Le mot de passe. Synchronisé dans les deux sens avec le champ
        /// visible : taper dans le champ met Password à jour, et poser
        /// Password en code remplit le champ.
        /// </summary>
        public static readonly DependencyProperty PasswordProperty =
            DependencyProperty.Register(
                nameof(Password),
                typeof(string),
                typeof(PasswordRevealCustom),
                new PropertyMetadata(string.Empty, OnPasswordChanged));

        /// <summary>
        /// True = mot de passe visible (mode texte), False = masqué
        /// (mode mot de passe). Lecture/écriture : l'œil la bascule,
        /// et on peut aussi la basculer en code (get/set).
        /// </summary>
        public static readonly DependencyProperty IsPasswordRevealedProperty =
            DependencyProperty.Register(
                nameof(IsPasswordRevealed),
                typeof(bool),
                typeof(PasswordRevealCustom),
                new PropertyMetadata(false, OnIsPasswordRevealedChanged));

        /// <summary>
        /// Le mot de passe se révèle tant que la souris survole le champ
        /// (sans cliquer). Faux par défaut (comportement actuel : on clique
        /// sur l'œil pour basculer). Quand c'est vrai, l'œil disparaît
        /// (il ne sert plus à rien) et le survol du champ révèle le texte.
        /// </summary>
        public static readonly DependencyProperty RevealOnHoverProperty =
            DependencyProperty.Register(
                nameof(RevealOnHover),
                typeof(bool),
                typeof(PasswordRevealCustom),
                new PropertyMetadata(false, OnRevealOnHoverChanged));

        public bool RevealOnHover
        {
            get => (bool)GetValue(RevealOnHoverProperty);
            set => SetValue(RevealOnHoverProperty, value);
        }

        private static void OnRevealOnHoverChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is PasswordRevealCustom control) control.RefreshRevealOnHover();
        }

        /// <summary>
        /// Coins arrondis du champ. 0 = rectangle vif.
        /// </summary>
        public static readonly DependencyProperty CornerRadiusProperty =
            DependencyProperty.Register(
                nameof(CornerRadius),
                typeof(CornerRadius),
                typeof(PasswordRevealCustom),
                new PropertyMetadata(new CornerRadius(10)));

        /// <summary>
        /// Couleur de la bordure quand le champ a le focus (clavier).
        /// null (défaut) = garde BorderBrush.
        /// </summary>
        public static readonly DependencyProperty FocusedBorderBrushProperty =
            DependencyProperty.Register(
                nameof(FocusedBorderBrush),
                typeof(Brush),
                typeof(PasswordRevealCustom),
                new PropertyMetadata(null));

        /// <summary>
        /// Texte d'aide affiché quand le champ est vide (ex. "Mot de passe").
        /// Vide (défaut) = pas de texte d'aide.
        /// </summary>
        public static readonly DependencyProperty WatermarkProperty =
            DependencyProperty.Register(
                nameof(Watermark),
                typeof(string),
                typeof(PasswordRevealCustom),
                new PropertyMetadata(""));

        /// <summary>
        /// Couleur du texte d'aide. Défaut : gris #FF808080.
        /// (Couleur pleine, sans opacité : c'est elle qui fait la
        /// différence avec le texte tapé.)
        /// </summary>
        public static readonly DependencyProperty WatermarkColorProperty =
            DependencyProperty.Register(
                nameof(WatermarkColor),
                typeof(Brush),
                typeof(PasswordRevealCustom),
                new PropertyMetadata(new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#FF808080"))));

        /// <summary>
        /// Caractère affiché à la place de chaque lettre en mode masqué.
        /// Défaut : • (rond plein).
        /// </summary>
        public static readonly DependencyProperty PasswordCharProperty =
            DependencyProperty.Register(
                nameof(PasswordChar),
                typeof(char),
                typeof(PasswordRevealCustom),
                new PropertyMetadata('●'));

        /// <summary>
        /// Longueur max du mot de passe (0 = illimitée). Appliquée aux
        /// deux champs.
        /// </summary>
        public static readonly DependencyProperty MaxLengthProperty =
            DependencyProperty.Register(
                nameof(MaxLength),
                typeof(int),
                typeof(PasswordRevealCustom),
                new PropertyMetadata(0));

        /// <summary>
        /// Image de l'œil affichée quand le mot de passe est VISIBLE.
        /// Défaut : l'icône œil intégrée au fichier (base64, aucune
        /// image externe requise).
        /// </summary>
        public static readonly DependencyProperty RevealImageProperty =
            DependencyProperty.Register(
                nameof(RevealImage),
                typeof(ImageSource),
                typeof(PasswordRevealCustom),
                new PropertyMetadata(EmbeddedEyeImage(RevealImageBase64), OnEyeImageChanged));

        /// <summary>
        /// Image de l'œil affichée quand le mot de passe est MASQUÉ.
        /// Défaut : l'icône œil intégrée au fichier (base64, aucune
        /// image externe requise).
        /// </summary>
        public static readonly DependencyProperty HideImageProperty =
            DependencyProperty.Register(
                nameof(HideImage),
                typeof(ImageSource),
                typeof(PasswordRevealCustom),
                new PropertyMetadata(EmbeddedEyeImage(HideImageBase64), OnEyeImageChanged));

        /// <summary>
        /// Couleur de l'œil. null (défaut) = l'image telle quelle (noire).
        /// Si définie (couleur unie), l'image de l'œil est recolorée avec
        /// cette couleur (même taille, même position que l'œil noir).
        /// </summary>
        public static readonly DependencyProperty EyeColorProperty =
            DependencyProperty.Register(
                nameof(EyeColor),
                typeof(Brush),
                typeof(PasswordRevealCustom),
                new PropertyMetadata(null, OnEyeColorChanged));

        /// <summary>
        /// Couleur de l'œil quand la souris le survole. null (défaut) =
        /// pas de changement au survol (l'œil garde EyeColor).
        /// </summary>
        public static readonly DependencyProperty EyeHoverColorProperty =
            DependencyProperty.Register(
                nameof(EyeHoverColor),
                typeof(Brush),
                typeof(PasswordRevealCustom),
                new PropertyMetadata(null, OnEyeColorChanged));

        /// <summary>
        /// Largeur (en px) du bouton œil. Défaut : 45.
        /// </summary>
        public static readonly DependencyProperty EyeWidthProperty =
            DependencyProperty.Register(
                nameof(EyeWidth),
                typeof(double),
                typeof(PasswordRevealCustom),
                new PropertyMetadata(45.0));

        public static readonly DependencyProperty NeonProperty =
            DependencyProperty.Register(
                nameof(Neon),
                typeof(bool),
                typeof(PasswordRevealCustom),
                new PropertyMetadata(false, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonRadiusProperty =
            DependencyProperty.Register(
                nameof(NeonRadius),
                typeof(double),
                typeof(PasswordRevealCustom),
                new PropertyMetadata(20.0, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonColorProperty =
            DependencyProperty.Register(
                nameof(NeonColor),
                typeof(Media.Color),
                typeof(PasswordRevealCustom),
                new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));
        #endregion

        #region Propriétés

        public string Password
        {
            get => (string)GetValue(PasswordProperty);
            set => SetValue(PasswordProperty, value);
        }

        public bool IsPasswordRevealed
        {
            get => (bool)GetValue(IsPasswordRevealedProperty);
            set => SetValue(IsPasswordRevealedProperty, value);
        }

        public CornerRadius CornerRadius
        {
            get => (CornerRadius)GetValue(CornerRadiusProperty);
            set => SetValue(CornerRadiusProperty, value);
        }

        public Brush FocusedBorderBrush
        {
            get => (Brush)GetValue(FocusedBorderBrushProperty);
            set => SetValue(FocusedBorderBrushProperty, value);
        }

        public string Watermark
        {
            get => (string)GetValue(WatermarkProperty);
            set => SetValue(WatermarkProperty, value);
        }

        public Brush WatermarkColor
        {
            get => (Brush)GetValue(WatermarkColorProperty);
            set => SetValue(WatermarkColorProperty, value);
        }

        public char PasswordChar
        {
            get => (char)GetValue(PasswordCharProperty);
            set => SetValue(PasswordCharProperty, value);
        }

        public int MaxLength
        {
            get => (int)GetValue(MaxLengthProperty);
            set => SetValue(MaxLengthProperty, value);
        }

        public ImageSource RevealImage
        {
            get => (ImageSource)GetValue(RevealImageProperty);
            set => SetValue(RevealImageProperty, value);
        }

        public ImageSource HideImage
        {
            get => (ImageSource)GetValue(HideImageProperty);
            set => SetValue(HideImageProperty, value);
        }

        public Brush EyeColor
        {
            get => (Brush)GetValue(EyeColorProperty);
            set => SetValue(EyeColorProperty, value);
        }

        public Brush EyeHoverColor
        {
            get => (Brush)GetValue(EyeHoverColorProperty);
            set => SetValue(EyeHoverColorProperty, value);
        }

        public double EyeWidth
        {
            get => (double)GetValue(EyeWidthProperty);
            set => SetValue(EyeWidthProperty, value);
        }

        public bool Neon
        {
            get => (bool)GetValue(NeonProperty);
            set => SetValue(NeonProperty, value);
        }

        public Media.Color NeonColor
        {
            get => (Media.Color)GetValue(NeonColorProperty);
            set => SetValue(NeonColorProperty, value);
        }

        public double NeonRadius
        {
            get => (double)GetValue(NeonRadiusProperty);
            set => SetValue(NeonRadiusProperty, value);
        }

        #endregion

        #region Champs

        private Controls.PasswordBox? _pwdBox;
        private Controls.TextBox? _txtBox;
        private ToggleButton? _revealButton;
        private Image? _eyeImage;

        // Vrai quand la souris survole le bouton œil (pour EyeHoverColor).
        private bool _isEyeHovered;

        // Bordure du champ, pour la lueur néon (voir RefreshNeon).
        private Border? _glowBorder;
        private Controls.Grid? _strengthBar;
        private Border?[] _segments = new Border?[4];

        // Garde anti-boucle : quand on copie la valeur d'un champ à l'autre,
        // les événements (PasswordChanged / TextChanged) se redéclenchent —
        // sans ce flag, ils se recopieraient en boucle.
        private bool _isSyncing;

        #endregion

        #region Constructeur

        public PasswordRevealCustom()
        {
            // Taille de base + bordure + fond comme le PasswordBox d'origine :
            // sans ça, le contrôle apparaît minuscule, sans bordure et sans
            // fond (Control n'a pas de BorderBrush/BorderThickness/Background
            // par défaut). Posés avec SetCurrentValue : un Style ou une valeur
            // en XAML reprend le dessus normalement.
            SetCurrentValue(BackgroundProperty, Media.Brushes.White);
            SetCurrentValue(BorderBrushProperty, new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FFABADB3")));
            SetCurrentValue(BorderThicknessProperty, new Thickness(1));
            SetCurrentValue(MinWidthProperty, 200.0);
            SetCurrentValue(MinHeightProperty, 32.0);

            // Mêmes défauts neutres que TextBoxCustom (voir son constructeur).
            SetCurrentValue(PaddingProperty, new Thickness(8, 2, 8, 2));
            SetCurrentValue(VerticalContentAlignmentProperty, VerticalAlignment.Center);
            // Texte noir par défaut : le fond du champ est blanc par défaut,
            // donc le texte (et le curseur, et les points du mot de passe)
            // doit être sombre, sinon il est invisible dans une fenêtre
            // sombre (Foreground clair hérité sur fond blanc). Posé avec
            // SetValue (valeur locale) : SetCurrentValue perd contre
            // l'héritage, il fallait écrire Foreground="Black" en XAML
            // pour le corriger. Un attribut en XAML reprend le dessus
            // (posé après le constructeur) ; un Setter de Style, non.
            SetValue(ForegroundProperty, Media.Brushes.Black);

            Template = BuildTemplate();
            RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
        }

        #endregion

        #region Callbacks

        private static void OnPasswordChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is PasswordRevealCustom c)
            {
                c.SyncPasswordToBoxes();
                c.RefreshStrength();
            }
        }

        /// <summary>
        /// Affiche l'indicateur de force sous le champ (4 segments).
        /// Faux par défaut (il faut l'activer explicitement, comme le Néon).
        /// </summary>
        public static readonly DependencyProperty ShowPasswordStrengthProperty =
            DependencyProperty.Register(
                nameof(ShowPasswordStrength),
                typeof(bool),
                typeof(PasswordRevealCustom),
                new PropertyMetadata(false, OnShowPasswordStrengthChanged));

        public bool ShowPasswordStrength
        {
            get => (bool)GetValue(ShowPasswordStrengthProperty);
            set => SetValue(ShowPasswordStrengthProperty, value);
        }

        private static void OnShowPasswordStrengthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is PasswordRevealCustom c) c.RefreshStrength();
        }

        // Force actuelle du mot de passe, en lecture seule (le contrôle
        // la calcule). À lire en code pour vérifier une norme, ex. :
        //   if (motDePasse.Strength >= PasswordStrength.Good) { ... }
        // (Weak &lt; Fair &lt; Good &lt; Strong, donc &gt;= marche.)
        private static readonly DependencyPropertyKey StrengthPropertyKey =
            DependencyProperty.RegisterReadOnly(
                nameof(Strength),
                typeof(PasswordStrength),
                typeof(PasswordRevealCustom),
                new PropertyMetadata(PasswordStrength.Weak));

        public static readonly DependencyProperty StrengthProperty =
            StrengthPropertyKey.DependencyProperty;

        public PasswordStrength Strength
        {
            get => (PasswordStrength)GetValue(StrengthProperty);
            private set => SetValue(StrengthPropertyKey, value);
        }

        // Calcule la force : 1 point par critère (longueur &gt;= 8, majuscules
        // + minuscules, chiffre, caractère spécial). 0-1 point = Faible,
        // 2 = Moyen, 3 = Bon, 4 = Fort.
        private static PasswordStrength ComputeStrength(string password)
        {
            if (string.IsNullOrEmpty(password)) return PasswordStrength.Weak;
            int score = 0;
            if (password.Length >= 8) score++;
            bool hasLower = false, hasUpper = false, hasDigit = false, hasSpecial = false;
            foreach (char c in password)
            {
                if (char.IsLower(c)) hasLower = true;
                else if (char.IsUpper(c)) hasUpper = true;
                else if (char.IsDigit(c)) hasDigit = true;
                else hasSpecial = true;
            }
            if (hasLower && hasUpper) score++;
            if (hasDigit) score++;
            if (hasSpecial) score++;
            return score <= 1 ? PasswordStrength.Weak
                : score == 2 ? PasswordStrength.Fair
                : score == 3 ? PasswordStrength.Good
                : PasswordStrength.Strong;
        }

        // Met à jour la force lue en code + les 4 segments visuels.
        // Vide = 0 segment rempli ; sinon 1 à 4 selon le niveau, tous de
        // la couleur du niveau (rouge / orange / jaune-vert / vert).
        private void RefreshStrength()
        {
            Strength = ComputeStrength(Password ?? string.Empty);
            if (_strengthBar == null) return;
            _strengthBar.Visibility = ShowPasswordStrength
                ? Visibility.Visible : Visibility.Collapsed;
            if (!ShowPasswordStrength) return;
            bool vide = string.IsNullOrEmpty(Password);
            int remplis = vide ? 0 : (int)Strength + 1;
            Brush couleurNiveau = Strength switch
            {
                PasswordStrength.Weak => new SolidColorBrush(Color.FromRgb(0xE5, 0x39, 0x35)),
                PasswordStrength.Fair => new SolidColorBrush(Color.FromRgb(0xFB, 0x8C, 0x00)),
                PasswordStrength.Good => new SolidColorBrush(Color.FromRgb(0x9E, 0x9D, 0x24)),
                _ => new SolidColorBrush(Color.FromRgb(0x43, 0xA0, 0x47)),
            };
            Brush gris = new SolidColorBrush(Color.FromRgb(0xCC, 0xCC, 0xCC));
            for (int i = 0; i < 4; i++)
            {
                if (_segments[i] != null)
                    _segments[i]!.Background = i < remplis ? couleurNiveau : gris;
            }
        }

        private static void OnIsPasswordRevealedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is PasswordRevealCustom c)
            {
                c.SyncPasswordToBoxes();
                c.RefreshEyeImage();
            }
        }

        private static void OnEyeImageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is PasswordRevealCustom c)
            {
                c.RefreshEyeImage();
            }
        }

        private static void OnEyeColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is PasswordRevealCustom c)
            {
                c.RefreshEyeImage();
            }
        }


        private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is PasswordRevealCustom c)
            {
                c.RefreshNeon();
            }
        }

        #endregion

        #region Synchronisation

        /// <summary>
        /// Copie Password dans les deux champs internes (si différent).
        /// Appelé quand Password change en code, quand le mode bascule
        /// et au chargement du template.
        /// </summary>
        private void SyncPasswordToBoxes()
        {
            if (_isSyncing) return;
            _isSyncing = true;
            try
            {
                string pwd = Password ?? string.Empty;
                if (_pwdBox != null && _pwdBox.Password != pwd)
                {
                    _pwdBox.Password = pwd;
                }
                if (_txtBox != null && _txtBox.Text != pwd)
                {
                    _txtBox.Text = pwd;
                }
            }
            finally
            {
                _isSyncing = false;
            }
        }

        private void PwdBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (_isSyncing) return;
            if (_pwdBox == null) return;
            _isSyncing = true;
            try
            {
                Password = _pwdBox.Password;
                if (_txtBox != null && _txtBox.Text != _pwdBox.Password)
                {
                    _txtBox.Text = _pwdBox.Password;
                }
            }
            finally
            {
                _isSyncing = false;
            }
        }

        private void TxtBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isSyncing) return;
            if (_txtBox == null) return;
            _isSyncing = true;
            try
            {
                Password = _txtBox.Text;
                if (_pwdBox != null && _pwdBox.Password != _txtBox.Text)
                {
                    _pwdBox.Password = _txtBox.Text;
                }
            }
            finally
            {
                _isSyncing = false;
            }
        }

        /// <summary>
        /// Choisit l'image de l'œil : l'image brute (pas de couleur) ou
        /// l'image recolorée (EyeColor, ou EyeHoverColor quand la souris
        /// survole l'œil). L'œil est TOUJOURS rendu par le même élément
        /// (eyeImage) : teinté ou non, il a exactement la même taille
        /// et la même position (l'ancien masque sur un Border donnait un
        /// œil plus petit et décalé). Appelé au chargement, quand l'œil
        /// ou sa couleur change, quand le mode bascule et au survol.
        /// </summary>
        private void RefreshEyeImage()
        {
            if (_eyeImage == null) return;

            ImageSource current = IsPasswordRevealed ? RevealImage : HideImage;
            if (current == null)
            {
                _eyeImage.Source = null;
                return;
            }

            // Couleur effective : le survol gagne sur la couleur de base.
            Brush? color = (_isEyeHovered && EyeHoverColor != null)
                ? EyeHoverColor
                : EyeColor;

            _eyeImage.Source = (color is SolidColorBrush solid)
                ? TintedEyeImage(current, solid.Color)
                : current;
        }

        /// <summary>
        /// Recolore une image d'œil (noire sur transparent) avec une
        /// couleur unie : chaque pixel opaque prend la couleur, l'alpha
        /// (donc la forme et les bords adoucis) est gardé tel quel.
        /// L'image retournée a exactement la même taille que l'originale.
        /// </summary>
        private static ImageSource TintedEyeImage(ImageSource source, Media.Color color)
        {
            if (source is not Media.Imaging.BitmapSource bitmap) return source;

            // Bgra32 : on manipule les pixels (B, G, R, A) directement.
            Media.Imaging.FormatConvertedBitmap converted = new(bitmap, Media.PixelFormats.Bgra32, null, 0);
            int width = converted.PixelWidth;
            int height = converted.PixelHeight;
            int stride = width * 4;
            byte[] pixels = new byte[height * stride];
            converted.CopyPixels(pixels, stride, 0);

            for (int i = 0; i < pixels.Length; i += 4)
            {
                if (pixels[i + 3] > 0) // pixel visible : on le teinte, alpha gardé
                {
                    pixels[i] = color.B;
                    pixels[i + 1] = color.G;
                    pixels[i + 2] = color.R;
                }
            }

            Media.Imaging.BitmapSource tinted = Media.Imaging.BitmapSource.Create(
                width, height, converted.DpiX, converted.DpiY,
                Media.PixelFormats.Bgra32, null, pixels, stride);
            tinted.Freeze();
            return tinted;
        }

        /// <summary>
        /// Donne le focus au champ actuellement visible (le TextBox si
        /// révélé, sinon le PasswordBox). Ne fait rien si le champ
        /// visé a déjà le focus.
        /// </summary>
        private void FocusVisibleBox()
        {
            UIElement? target = IsPasswordRevealed
                ? (UIElement?)_txtBox
                : (UIElement?)_pwdBox;

            if (target != null && !target.IsKeyboardFocused)
            {
                target.Focus();
            }
        }

        #endregion

        #region Template et focus

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            // On se désabonne d'abord (sécurité si le template est réappliqué).
            if (_pwdBox != null) _pwdBox.PasswordChanged -= PwdBox_PasswordChanged;
            if (_txtBox != null) _txtBox.TextChanged -= TxtBox_TextChanged;
            if (_revealButton != null)
            {
                _revealButton.Click -= RevealButton_Click;
                _revealButton.MouseEnter -= RevealButton_MouseEnter;
                _revealButton.MouseLeave -= RevealButton_MouseLeave;
            }
            MouseEnter -= Control_MouseEnter;
            MouseLeave -= Control_MouseLeave;

            _pwdBox = Template.FindName("pwdBox", this) as Controls.PasswordBox;
            _txtBox = Template.FindName("txtBox", this) as Controls.TextBox;
            _revealButton = Template.FindName("revealButton", this) as ToggleButton;
            _eyeImage = Template.FindName("eyeImage", this) as Image;
            _glowBorder = Template.FindName("glowBorder", this) as Border;
            _strengthBar = Template.FindName("strengthBar", this) as Controls.Grid;
            for (int i = 0; i < 4; i++)
                _segments[i] = Template.FindName("segment" + i, this) as Border;

            if (_pwdBox != null) _pwdBox.PasswordChanged += PwdBox_PasswordChanged;
            if (_txtBox != null) _txtBox.TextChanged += TxtBox_TextChanged;
            if (_revealButton != null)
            {
                _revealButton.Click += RevealButton_Click;
                _revealButton.MouseEnter += RevealButton_MouseEnter;
                _revealButton.MouseLeave += RevealButton_MouseLeave;
            }
            // Survol du champ (RevealOnHover) : branché une fois ici, le
            // gardien dans le gestionnaire ignore tout si c'est faux.
            MouseEnter += Control_MouseEnter;
            MouseLeave += Control_MouseLeave;

            // État initial : les triggers du template gèrent la visibilité
            // des champs, mais la VALEUR (Password) et l'image de l'œil
            // doivent être posées en code au chargement.
            SyncPasswordToBoxes();
            RefreshEyeImage();
            RefreshNeon();
            RefreshRevealOnHover();
            RefreshStrength();
        }

        /// <summary>
        /// Largeur désirée : si le conteneur ne donne pas de largeur
        /// (Canvas, colonne Auto, StackPanel...), la largeur désirée
        /// serait celle du texte et le champ grandirait à chaque lettre
        /// tapée. On plafonne à MinWidth (200 par défaut) : le champ
        /// garde sa taille et le texte défile dedans, comme un TextBox
        /// classique dans une grille.
        /// </summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            Size size = base.MeasureOverride(availableSize);

            if (double.IsInfinity(availableSize.Width))
            {
                size.Width = MinWidth;
            }
            return size;
        }

        private void RevealButton_Click(object sender, RoutedEventArgs e)
        {
            // Le clic a déjà basculé IsChecked -> IsPasswordRevealed :
            // on remet le focus dans le champ qui vient d'apparaître
            // pour pouvoir continuer à taper sans re-cliquer.
            FocusVisibleBox();
        }

        private void RevealButton_MouseEnter(object sender, MouseEventArgs e)
        {
            _isEyeHovered = true;
            RefreshEyeImage();
        }

        private void RevealButton_MouseLeave(object sender, MouseEventArgs e)
        {
            _isEyeHovered = false;
            RefreshEyeImage();
        }


        protected override void OnGotFocus(RoutedEventArgs e)
        {
            base.OnGotFocus(e);
            // Tabulation : le focus arrive sur le contrôle lui-même
            // (les champs internes ne sont pas des arrêts Tab) — on le
            // transfère au champ visible pour pouvoir taper tout de suite.
            // Sans danger de boucle : si le champ visé a déjà le focus,
            // FocusVisibleBox ne fait rien.
            FocusVisibleBox();
        }


        #endregion

        #region Néon (lueur sur la bordure, texte net)

        private void RefreshNeon()
        {
            if (_glowBorder != null)
            {
                NeonHelper.ApplyEffect(_glowBorder, Neon, NeonColor, NeonRadius);
                Effect = null; // pas de double lueur : elle est sur la couche interne
            }
            else
            {
                // Template pas encore appliqué (constructeur) : fallback temporaire
                NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
            }
        }

        // RevealOnHover : l'œil disparaît (il ne sert plus à rien, c'est
        // le survol du champ qui révèle) ; sinon il réapparaît. Quand on
        // active le mode, le mot de passe est masqué jusqu'au survol.
        private void RefreshRevealOnHover()
        {
            if (_revealButton != null)
            {
                _revealButton.Visibility = RevealOnHover ? Visibility.Collapsed : Visibility.Visible;
            }
            if (RevealOnHover) IsPasswordRevealed = false;
        }

        private void Control_MouseEnter(object sender, MouseEventArgs e)
        {
            if (RevealOnHover) IsPasswordRevealed = true;
        }

        private void Control_MouseLeave(object sender, MouseEventArgs e)
        {
            if (RevealOnHover) IsPasswordRevealed = false;
        }

        #endregion

        #region Template

        private Controls.ControlTemplate BuildTemplate()
        {
            WPF.Data.RelativeSource templatedParent =
                new(WPF.Data.RelativeSourceMode.TemplatedParent);

            // Bordure externe : c'est elle qui porte Background,
            // BorderBrush, BorderThickness et CornerRadius. Les deux
            // champs internes sont transparents et sans bordure : le fond
            // et la bordure sont donc IDENTIQUES dans les deux modes.
            // Grille racine : "glowBorder" (fond + bordure, porte la
            // lueur néon) derrière la grille de contenu (texte + œil nets).
            FrameworkElementFactory rootGrid = new(typeof(Controls.Grid));
            rootGrid.Name = "fieldGrid";
            // Deux lignes : le champ (Auto) et l'indicateur de force (Auto).
            FrameworkElementFactory rowField = new(typeof(RowDefinition));
            rowField.SetValue(RowDefinition.HeightProperty, GridLength.Auto);
            FrameworkElementFactory rowStrength = new(typeof(RowDefinition));
            rowStrength.SetValue(RowDefinition.HeightProperty, GridLength.Auto);
            rootGrid.AppendChild(rowField);
            rootGrid.AppendChild(rowStrength);

            FrameworkElementFactory border = new(typeof(Controls.Border));
            border.Name = "glowBorder";
            border.SetBinding(
                Controls.Border.BackgroundProperty,
                new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.BorderBrushProperty,
                new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.BorderThicknessProperty,
                new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.CornerRadiusProperty,
                new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });

            FrameworkElementFactory grid = new(typeof(Controls.Grid));
            // Marge = le Padding du contrôle (le texte et l'œil ne
            // touchent pas les coins arrondis).
            grid.SetBinding(
                FrameworkElement.MarginProperty,
                new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });

            // Colonne 0 = le champ (prend toute la place), colonne 1 = l'œil.
            FrameworkElementFactory colText = new(typeof(ColumnDefinition));
            colText.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
            FrameworkElementFactory colEye = new(typeof(ColumnDefinition));
            colEye.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
            grid.AppendChild(colText);
            grid.AppendChild(colEye);

            // Champ masqué (visible par défaut). Les deux champs partagent
            // les mêmes bindings : ils ont donc exactement les mêmes
            // couleurs, police, marges et alignements, quel que soit le mode.
            FrameworkElementFactory pwdBox = new(typeof(Controls.PasswordBox));
            pwdBox.Name = "pwdBox";
            pwdBox.SetValue(Controls.Grid.ColumnProperty, 0);
            pwdBox.SetValue(Controls.Control.BackgroundProperty, Media.Brushes.Transparent);
            pwdBox.SetValue(Controls.Control.BorderThicknessProperty, new Thickness(0));
            pwdBox.SetValue(KeyboardNavigation.IsTabStopProperty, false);
            pwdBox.SetBinding(
                Controls.Control.ForegroundProperty,
                new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
            pwdBox.SetBinding(
                Controls.Control.FontFamilyProperty,
                new WPF.Data.Binding(nameof(FontFamily)) { RelativeSource = templatedParent });
            pwdBox.SetBinding(
                Controls.Control.FontSizeProperty,
                new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });
            pwdBox.SetBinding(
                Controls.Control.FontStyleProperty,
                new WPF.Data.Binding(nameof(FontStyle)) { RelativeSource = templatedParent });
            pwdBox.SetBinding(
                Controls.Control.FontWeightProperty,
                new WPF.Data.Binding(nameof(FontWeight)) { RelativeSource = templatedParent });
            pwdBox.SetBinding(
                Controls.Control.FontStretchProperty,
                new WPF.Data.Binding(nameof(FontStretch)) { RelativeSource = templatedParent });
            // Padding interne à 0 : c'est la marge de la grille qui
            // éloigne le texte du bord.
            pwdBox.SetValue(Controls.Control.PaddingProperty, new Thickness(0));
            pwdBox.SetBinding(
                Controls.Control.VerticalContentAlignmentProperty,
                new WPF.Data.Binding(nameof(VerticalContentAlignment)) { RelativeSource = templatedParent });
            pwdBox.SetBinding(
                Controls.Control.HorizontalContentAlignmentProperty,
                new WPF.Data.Binding(nameof(HorizontalContentAlignment)) { RelativeSource = templatedParent });
            pwdBox.SetBinding(
                Controls.PasswordBox.PasswordCharProperty,
                new WPF.Data.Binding(nameof(PasswordChar)) { RelativeSource = templatedParent });
            pwdBox.SetBinding(
                Controls.PasswordBox.MaxLengthProperty,
                new WPF.Data.Binding(nameof(MaxLength)) { RelativeSource = templatedParent });

            // Champ visible (caché par défaut, même bindings que pwdBox).
            FrameworkElementFactory txtBox = new(typeof(Controls.TextBox));
            txtBox.Name = "txtBox";
            txtBox.SetValue(Controls.Grid.ColumnProperty, 0);
            txtBox.SetValue(Controls.Control.BackgroundProperty, Media.Brushes.Transparent);
            txtBox.SetValue(Controls.Control.BorderThicknessProperty, new Thickness(0));
            txtBox.SetValue(KeyboardNavigation.IsTabStopProperty, false);
            txtBox.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
            txtBox.SetBinding(
                Controls.Control.ForegroundProperty,
                new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
            txtBox.SetBinding(
                Controls.Control.FontFamilyProperty,
                new WPF.Data.Binding(nameof(FontFamily)) { RelativeSource = templatedParent });
            txtBox.SetBinding(
                Controls.Control.FontSizeProperty,
                new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });
            txtBox.SetBinding(
                Controls.Control.FontStyleProperty,
                new WPF.Data.Binding(nameof(FontStyle)) { RelativeSource = templatedParent });
            txtBox.SetBinding(
                Controls.Control.FontWeightProperty,
                new WPF.Data.Binding(nameof(FontWeight)) { RelativeSource = templatedParent });
            txtBox.SetBinding(
                Controls.Control.FontStretchProperty,
                new WPF.Data.Binding(nameof(FontStretch)) { RelativeSource = templatedParent });
            txtBox.SetValue(Controls.Control.PaddingProperty, new Thickness(0));
            txtBox.SetBinding(
                Controls.Control.VerticalContentAlignmentProperty,
                new WPF.Data.Binding(nameof(VerticalContentAlignment)) { RelativeSource = templatedParent });
            txtBox.SetBinding(
                Controls.Control.HorizontalContentAlignmentProperty,
                new WPF.Data.Binding(nameof(HorizontalContentAlignment)) { RelativeSource = templatedParent });
            txtBox.SetBinding(
                Controls.TextBox.MaxLengthProperty,
                new WPF.Data.Binding(nameof(MaxLength)) { RelativeSource = templatedParent });

            // Bouton œil : un ToggleButton (coché = révélé) sans focus
            // (le focus reste dans le champ quand on clique dessus).
            FrameworkElementFactory revealButton = new(typeof(ToggleButton));
            revealButton.Name = "revealButton";
            revealButton.SetValue(Controls.Grid.ColumnProperty, 1);
            revealButton.SetValue(FrameworkElement.FocusableProperty, false);
            revealButton.SetValue(Controls.Control.BackgroundProperty, Media.Brushes.Transparent);
            revealButton.SetValue(Controls.Control.BorderThicknessProperty, new Thickness(0));
            revealButton.SetBinding(
                ToggleButton.IsCheckedProperty,
                new WPF.Data.Binding(nameof(IsPasswordRevealed))
                {
                    RelativeSource = templatedParent,
                    Mode = WPF.Data.BindingMode.TwoWay
                });
            revealButton.SetBinding(
                FrameworkElement.WidthProperty,
                new WPF.Data.Binding(nameof(EyeWidth)) { RelativeSource = templatedParent });
            revealButton.SetValue(Controls.Control.TemplateProperty, BuildEyeButtonTemplate());
            // (Pas de Contenu : l'œil est dessiné à côté, voir ci-dessous.
            // Le bouton reste juste la zone cliquable transparente.)

            // La grille de l'œil : l'image et la teinte superposées, en
            // enfant DIRECT de la grille de contenu (colonne 1).
            // IMPORTANT : avant, cette grille était le Contenu du bouton —
            // et là, le template ne la retrouvait pas : ni Template.FindName
            // (EyeColor ne s'appliquait pas), ni le trigger (l'œil ne
            // changeait pas au clic). En enfant direct, FindName et les
            // triggers la voient, comme pwdBox/txtBox.
            // IsHitTestVisible=false : les clics traversent l'œil et
            // atteignent le bouton (juste en dessous).
            FrameworkElementFactory eyeGrid = new(typeof(Controls.Grid));
            eyeGrid.SetValue(Controls.Grid.ColumnProperty, 1);
            eyeGrid.SetValue(FrameworkElement.IsHitTestVisibleProperty, false);
            eyeGrid.SetBinding(
                FrameworkElement.WidthProperty,
                new WPF.Data.Binding(nameof(EyeWidth)) { RelativeSource = templatedParent });

            FrameworkElementFactory eyeImage = new(typeof(Controls.Image));
            eyeImage.Name = "eyeImage";
            eyeImage.SetValue(FrameworkElement.MarginProperty, new Thickness(6));
            eyeImage.SetValue(Controls.Image.StretchProperty, Stretch.Uniform);
            // Rendu net ("full 4K") : tes PNG font ~780 px de large pour un
            // bouton de 45 px — c'est déjà ~17x la taille affichée. Ce qui
            // fait la netteté, c'est le filtre de redimensionnement :
            // HighQuality (Fant) au lieu du bilinéaire par défaut.
            eyeImage.SetValue(RenderOptions.BitmapScalingModeProperty, BitmapScalingMode.HighQuality);
            // Source par défaut : œil "masqué" ; le trigger sur
            // IsPasswordRevealed la remplace par RevealImage.
            eyeImage.SetBinding(
                Controls.Image.SourceProperty,
                new WPF.Data.Binding(nameof(HideImage)) { RelativeSource = templatedParent });

            // (Plus de couche teintée séparée : la couleur est appliquée en
            // recolorant l'image elle-même, en code — l'œil teinté a donc
            // exactement la même taille et la même position que l'œil noir.)
            eyeGrid.AppendChild(eyeImage);


            // Texte d'aide : visible seulement quand le champ est vide
            // (trigger sur Text/Password = ""). Ne capte pas les clics :
            // on peut cliquer "à travers" pour mettre le focus dans le champ.
            // Taille = celle du texte (FontSize du contrôle), couleur =
            // WatermarkColor, toujours un peu transparente (0,6) : la couleur
            // se choisit, la transparence est fixe (pas de propriété pour ça).
            FrameworkElementFactory watermark = new(typeof(Controls.TextBlock));
            watermark.Name = "watermark";
            watermark.SetValue(Controls.Grid.ColumnProperty, 0);
            watermark.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            watermark.SetValue(UIElement.IsHitTestVisibleProperty, false);
            watermark.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
            // Toujours un peu transparente (0,6), comme un vrai placeholder :
            // la couleur se choisit avec WatermarkColor, la transparence est fixe.
            watermark.SetValue(UIElement.OpacityProperty, 0.6);
            watermark.SetBinding(
                Controls.TextBlock.TextProperty,
                new WPF.Data.Binding(nameof(Watermark)) { RelativeSource = templatedParent });
            watermark.SetBinding(
                Controls.TextBlock.ForegroundProperty,
                new WPF.Data.Binding(nameof(WatermarkColor)) { RelativeSource = templatedParent });
            watermark.SetBinding(
                Controls.TextBlock.FontSizeProperty,
                new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });
            // Aligné avec le curseur : la grille a Margin = Padding et les
            // champs ont Padding = 0, donc le texte est à 1x Padding. Le
            // watermark (dans la même grille, sans marge ni Padding)
            // commence exactement au même endroit. (Le Padding.Left ajouté
            // en v16 le poussait à 2x Padding, trop à droite — retiré.)

            // Le watermark est DERRIÈRE les deux champs : les points / le
            // texte et le curseur peignent par-dessus, toujours visibles.
            grid.AppendChild(watermark);
            grid.AppendChild(pwdBox);
            grid.AppendChild(txtBox);
            grid.AppendChild(revealButton);
            grid.AppendChild(eyeGrid);
            // Indicateur de force : 4 segments sous le champ (ligne 1).
            // Caché par défaut (RefreshStrength l'affiche quand
            // ShowPasswordStrength est vrai).
            FrameworkElementFactory strengthBar = new(typeof(Controls.Grid));
            strengthBar.Name = "strengthBar";
            strengthBar.SetValue(Controls.Grid.RowProperty, 1);
            strengthBar.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 6, 0, 0));
            strengthBar.SetValue(FrameworkElement.HeightProperty, 6.0);
            strengthBar.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
            for (int i = 0; i < 4; i++)
            {
                FrameworkElementFactory col = new(typeof(ColumnDefinition));
                col.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
                strengthBar.AppendChild(col);
                FrameworkElementFactory segment = new(typeof(Controls.Border));
                segment.Name = "segment" + i;
                segment.SetValue(Controls.Grid.ColumnProperty, i);
                segment.SetValue(Controls.Border.CornerRadiusProperty, new CornerRadius(3));
                segment.SetValue(Controls.Border.BackgroundProperty,
                    new SolidColorBrush(Color.FromRgb(0xCC, 0xCC, 0xCC)));
                segment.SetValue(FrameworkElement.MarginProperty,
                    new Thickness(0, 0, i < 3 ? 4 : 0, 0));
                strengthBar.AppendChild(segment);
            }

            rootGrid.AppendChild(border);
            rootGrid.AppendChild(grid);
            rootGrid.AppendChild(strengthBar);

            Controls.ControlTemplate template = new(typeof(PasswordRevealCustom));
            template.VisualTree = rootGrid;

            // Révélé : le TextBox remplace le PasswordBox
            // (l'image de l'œil, elle, est posée en code).
            Trigger revealedTrigger = new()
            {
                Property = IsPasswordRevealedProperty,
                Value = true
            };
            revealedTrigger.Setters.Add(new Setter
            {
                Property = UIElement.VisibilityProperty,
                TargetName = "pwdBox",
                Value = Visibility.Collapsed
            });
            revealedTrigger.Setters.Add(new Setter
            {
                Property = UIElement.VisibilityProperty,
                TargetName = "txtBox",
                Value = Visibility.Visible
            });
            // (La Source de l'œil n'est plus changée ici : c'est le code
            // (RefreshEyeImage) qui la pose — image brute ou recolorée.)
            template.Triggers.Add(revealedTrigger);

            // Focus clavier : bordure FocusedBorderBrush, ou BorderBrush si non définie.
            Trigger focusTrigger = new()
            {
                Property = UIElement.IsKeyboardFocusWithinProperty,
                Value = true
            };
            MultiBinding focusBinding = new() { Converter = new FirstNonNullBrushConverter() };
            focusBinding.Bindings.Add(new WPF.Data.Binding(nameof(FocusedBorderBrush)) { RelativeSource = templatedParent });
            focusBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
            focusTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BorderBrushProperty,
                TargetName = "glowBorder",
                Value = focusBinding
            });
            template.Triggers.Add(focusTrigger);

            // Champ vide : le texte d'aide apparaît.
            Trigger emptyTrigger = new()
            {
                Property = PasswordProperty,
                Value = ""
            };
            emptyTrigger.Setters.Add(new Setter
            {
                Property = UIElement.VisibilityProperty,
                TargetName = "watermark",
                Value = Visibility.Visible
            });
            template.Triggers.Add(emptyTrigger);

            // Désactivé : champ estompé.
            Trigger disabledTrigger = new()
            {
                Property = UIElement.IsEnabledProperty,
                Value = false
            };
            disabledTrigger.Setters.Add(new Setter
            {
                Property = UIElement.OpacityProperty,
                TargetName = "fieldGrid",
                Value = 0.5
            });
            template.Triggers.Add(disabledTrigger);

            return template;
        }

        /// <summary>
        /// Template du bouton œil : un fond transparent qui ne se voit
        /// qu'au survol, avec le contenu (l'œil) centré. Sans ça, le
        /// ToggleButton aurait l'apparence grise par défaut de WPF.
        /// </summary>
        private static Controls.ControlTemplate BuildEyeButtonTemplate()
        {
            FrameworkElementFactory border = new(typeof(Controls.Border));
            border.Name = "eyeButtonBorder";
            border.SetValue(Controls.Border.BackgroundProperty, Media.Brushes.Transparent);

            // NOTE : "Content" en chaîne, pas nameof(Content) : la classe
            // PasswordRevealCustom n'a pas de propriété Content (c'est le
            // ToggleButton, le TemplatedParent de ce template, qui l'a).
            FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
            presenter.SetBinding(
                Controls.ContentPresenter.ContentProperty,
                new WPF.Data.Binding("Content")
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
            presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

            border.AppendChild(presenter);

            Controls.ControlTemplate template = new(typeof(ToggleButton));
            template.VisualTree = border;

            // Survol : léger voile gris (visible sur fond clair : le champ est blanc par défaut).
            Trigger hoverTrigger = new()
            {
                Property = UIElement.IsMouseOverProperty,
                Value = true
            };
            hoverTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BackgroundProperty,
                TargetName = "eyeButtonBorder",
                Value = new SolidColorBrush(Color.FromArgb(0x1F, 0x00, 0x00, 0x00))
            });
            template.Triggers.Add(hoverTrigger);

            return template;
        }

        #endregion
    }

    #endregion

    #region SearchBoxCustom

    /// <summary>
    /// Champ de recherche : un TextBox avec une loupe à gauche, un bouton
    /// effacer (X) à droite qui n'apparaît que quand il y a du texte, et
    /// un texte d'aide (Watermark, ex. "Rechercher...") quand le champ
    /// est vide. La touche Entrée déclenche l'événement Search.
    /// La loupe et le X sont des images intégrées en base64 dans le .cs
    /// (comme les yeux) : le fichier voyage seul, sans dossier d'images.
    /// IconColor / ClearIconColor les teintent, SearchIcon / ClearIcon
    /// les remplacent par tes propres images.
    /// </summary>
    public class SearchBoxCustom : Controls.TextBox
    {
        #region Dependency Properties

        /// <summary>
        /// Coins arrondis du champ. 0 = rectangle vif.
        /// Les ronds de survol derrière la loupe / le X suivent ce rayon.
        /// </summary>
        public static readonly DependencyProperty CornerRadiusProperty =
            DependencyProperty.Register(
                nameof(CornerRadius),
                typeof(CornerRadius),
                typeof(SearchBoxCustom),
                new PropertyMetadata(new CornerRadius(10), OnCornerRadiusChanged));

        private static void OnCornerRadiusChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is SearchBoxCustom control) control.RefreshIconButtonCornerRadius();
        }

        /// <summary>
        /// Couleur de la bordure quand le champ a le focus (clavier).
        /// null (défaut) = garde BorderBrush.
        /// </summary>
        public static readonly DependencyProperty FocusedBorderBrushProperty =
            DependencyProperty.Register(
                nameof(FocusedBorderBrush),
                typeof(Brush),
                typeof(SearchBoxCustom),
                new PropertyMetadata(null));

        /// <summary>
        /// Couleur de la loupe (teinte de l'image intégrée). null
        /// (défaut) = noire.
        /// </summary>
        public static readonly DependencyProperty IconColorProperty =
            DependencyProperty.Register(
                nameof(IconColor),
                typeof(Brush),
                typeof(SearchBoxCustom),
                new PropertyMetadata(null, OnIconColorChanged));

        /// <summary>
        /// Couleur de la loupe quand la souris est dessus. null
        /// (défaut) = IconColor (pas de changement au survol).
        /// </summary>
        public static readonly DependencyProperty IconHoverColorProperty =
            DependencyProperty.Register(
                nameof(IconHoverColor),
                typeof(Brush),
                typeof(SearchBoxCustom),
                new PropertyMetadata(null, OnIconColorChanged));

        /// <summary>
        /// Couleur du X (effacer), teinte de l'image intégrée.
        /// null (défaut) = noire.
        /// </summary>
        public static readonly DependencyProperty ClearIconColorProperty =
            DependencyProperty.Register(
                nameof(ClearIconColor),
                typeof(Brush),
                typeof(SearchBoxCustom),
                new PropertyMetadata(null, OnClearIconColorChanged));

        /// <summary>
        /// Couleur du X quand la souris est dessus. null
        /// (défaut) = ClearIconColor (pas de changement au survol).
        /// </summary>
        public static readonly DependencyProperty ClearIconHoverColorProperty =
            DependencyProperty.Register(
                nameof(ClearIconHoverColor),
                typeof(Brush),
                typeof(SearchBoxCustom),
                new PropertyMetadata(null, OnClearIconColorChanged));

        /// <summary>
        /// Fond du cercle derrière la loupe quand la souris est dessus.
        /// null (défaut) = le voile gris par défaut (noir à 12 %).
        /// Mets une couleur (ex. : "LightBlue") pour changer le survol,
        /// Transparent pour l'enlever. Comme HoverBackground du ButtonCustom.
        /// </summary>
        public static readonly DependencyProperty SearchIconHoverBackgroundProperty =
            DependencyProperty.Register(
                nameof(SearchIconHoverBackground),
                typeof(Brush),
                typeof(SearchBoxCustom),
                new PropertyMetadata(null, OnSearchIconHoverBackgroundChanged));

        public Brush? SearchIconHoverBackground
        {
            get => (Brush?)GetValue(SearchIconHoverBackgroundProperty);
            set => SetValue(SearchIconHoverBackgroundProperty, value);
        }

        private static void OnSearchIconHoverBackgroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is SearchBoxCustom control) control.RefreshSearchButtonBackground();
        }

        /// <summary>
        /// Fond du cercle derrière le X quand la souris est dessus.
        /// null (défaut) = le voile gris par défaut (noir à 12 %).
        /// Comme SearchIconHoverBackground, mais pour le bouton effacer.
        /// </summary>
        public static readonly DependencyProperty ClearIconHoverBackgroundProperty =
            DependencyProperty.Register(
                nameof(ClearIconHoverBackground),
                typeof(Brush),
                typeof(SearchBoxCustom),
                new PropertyMetadata(null, OnClearIconHoverBackgroundChanged));

        public Brush? ClearIconHoverBackground
        {
            get => (Brush?)GetValue(ClearIconHoverBackgroundProperty);
            set => SetValue(ClearIconHoverBackgroundProperty, value);
        }

        private static void OnClearIconHoverBackgroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is SearchBoxCustom control) control.RefreshClearButtonBackground();
        }

        /// <summary>
        /// Image de la loupe. Défaut = la loupe noire intégrée en base64
        /// (voir la région "Images intégrées"). Mets ton propre PNG pour
        /// la remplacer. Teintée par IconColor (couleur pleine seulement ;
        /// une image non bitmap s'affiche telle quelle, non teintée).
        /// null = pas de loupe du tout.
        /// </summary>
        public static readonly DependencyProperty SearchIconProperty =
            DependencyProperty.Register(
                nameof(SearchIcon),
                typeof(Media.ImageSource),
                typeof(SearchBoxCustom),
                new PropertyMetadata(EmbeddedIcon(SearchIconBase64), OnSearchIconChanged));

        /// <summary>
        /// Image du X (effacer). Défaut = le X noir intégré en base64
        /// (voir la région "Images intégrées"). Mets ton propre PNG pour
        /// le remplacer. Teinté par ClearIconColor (couleur pleine
        /// seulement ; une image non bitmap s'affiche telle quelle).
        /// null = pas de X du tout.
        /// </summary>
        public static readonly DependencyProperty ClearIconProperty =
            DependencyProperty.Register(
                nameof(ClearIcon),
                typeof(Media.ImageSource),
                typeof(SearchBoxCustom),
                new PropertyMetadata(EmbeddedIcon(ClearIconBase64), OnClearIconChanged));

        /// <summary>
        /// Texte d'aide affiché quand le champ est vide (ex. "Rechercher...").
        /// </summary>
        public static readonly DependencyProperty WatermarkProperty =
            DependencyProperty.Register(
                nameof(Watermark),
                typeof(string),
                typeof(SearchBoxCustom),
                new PropertyMetadata("Rechercher..."));

        /// <summary>
        /// Couleur du texte d'aide. Défaut : gris #FF808080.
        /// </summary>
        public static readonly DependencyProperty WatermarkColorProperty =
            DependencyProperty.Register(
                nameof(WatermarkColor),
                typeof(Brush),
                typeof(SearchBoxCustom),
                new PropertyMetadata(new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#FF808080"))));

        public static readonly DependencyProperty NeonProperty =
            DependencyProperty.Register(
                nameof(Neon),
                typeof(bool),
                typeof(SearchBoxCustom),
                new PropertyMetadata(false, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonRadiusProperty =
            DependencyProperty.Register(
                nameof(NeonRadius),
                typeof(double),
                typeof(SearchBoxCustom),
                new PropertyMetadata(20.0, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonColorProperty =
            DependencyProperty.Register(
                nameof(NeonColor),
                typeof(Media.Color),
                typeof(SearchBoxCustom),
                new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));
        #endregion

        #region Propriétés

        public CornerRadius CornerRadius
        {
            get => (CornerRadius)GetValue(CornerRadiusProperty);
            set => SetValue(CornerRadiusProperty, value);
        }

        public Brush FocusedBorderBrush
        {
            get => (Brush)GetValue(FocusedBorderBrushProperty);
            set => SetValue(FocusedBorderBrushProperty, value);
        }

        public Brush IconColor
        {
            get => (Brush)GetValue(IconColorProperty);
            set => SetValue(IconColorProperty, value);
        }

        public Brush IconHoverColor
        {
            get => (Brush)GetValue(IconHoverColorProperty);
            set => SetValue(IconHoverColorProperty, value);
        }

        public Brush ClearIconColor
        {
            get => (Brush)GetValue(ClearIconColorProperty);
            set => SetValue(ClearIconColorProperty, value);
        }

        public Brush ClearIconHoverColor
        {
            get => (Brush)GetValue(ClearIconHoverColorProperty);
            set => SetValue(ClearIconHoverColorProperty, value);
        }

        public Media.ImageSource SearchIcon
        {
            get => (Media.ImageSource)GetValue(SearchIconProperty);
            set => SetValue(SearchIconProperty, value);
        }

        public Media.ImageSource ClearIcon
        {
            get => (Media.ImageSource)GetValue(ClearIconProperty);
            set => SetValue(ClearIconProperty, value);
        }

        public string Watermark
        {
            get => (string)GetValue(WatermarkProperty);
            set => SetValue(WatermarkProperty, value);
        }

        public Brush WatermarkColor
        {
            get => (Brush)GetValue(WatermarkColorProperty);
            set => SetValue(WatermarkColorProperty, value);
        }

        public bool Neon
        {
            get => (bool)GetValue(NeonProperty);
            set => SetValue(NeonProperty, value);
        }

        public Media.Color NeonColor
        {
            get => (Media.Color)GetValue(NeonColorProperty);
            set => SetValue(NeonColorProperty, value);
        }

        public double NeonRadius
        {
            get => (double)GetValue(NeonRadiusProperty);
            set => SetValue(NeonRadiusProperty, value);
        }

        #endregion

        #region Champs

        private Controls.Button? _clearButton;
        private Controls.Button? _searchButton;
        private Controls.Border? _searchButtonBorder;
        private Controls.Border? _clearButtonBorder;

        private Controls.Image? _searchImage;
        private Controls.Image? _clearImage;
        private bool _isSearchIconHovered;
        private bool _isClearIconHovered;

        #endregion


        #region Images intégrées (base64)

        // Loupe + X noirs (512x512, fond transparent), intégrés dans le
        // .cs pour que le fichier voyage seul, sans dossier d'images —
        // exactement comme les yeux dans PasswordRevealCustom.
        // Pour régénérer une icône (après l'avoir redessinée en noir
        // sur fond transparent) :
        //   [Convert]::ToBase64String([IO.File]::ReadAllBytes("C:\...\loupe.png"))
        // puis remplacer le contenu de la constante (découpé en
        // morceaux de 100 caractères).
        private const string SearchIconBase64 =
            "iVBORw0KGgoAAAANSUhEUgAAAgAAAAIACAYAAAD0eNT6AAARUUlEQVR4nO3cbXobya2AUcVP9r/lyQ+PY1sixSa6vgCcs4B7KTUK" +
            "9bKtzMcHAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAwBj/2f0B4ED/TPy/7cwBR7CM" +
            "6Gbm5T6KcwlMZ9FQVYaL/l3OKzCMhUIFFS/7q5xhIMTyIKPOF/4rzjRwiWVBBi78OGcceMhy4FQu/fGcd+D/LARO4tJfx9mH5iwB" +
            "dnPp72cPQEMOPju49M9lJ0ATDjsrufjzsBugOIec2Vz6+dkTUJCDzSwu/nrsCyjEgWY0F3999gYU4CAziou/H/sDEnOAucvFjz0C" +
            "CTm4RLn4+cw+gUQcWN7l4ucVewUScFC5ysXPu+wXOJgDyisufu6yZ+BADibPuPgZzb6Bg/zY/QE4ksufGcwVHESR8ycLmlXsHtjM" +
            "GwB+cfmzknmDzVQ4FjG72UOwgTcAvbn8OYE5hA2Ud08WLqeyk2ARbwD6cflzMvMJiwiAXixXMjCnsIDXbT1YqGRlR8Ek3gDU5/In" +
            "M/MLkwiA2ixPKjDHMIHXazVZmFRlZ8Eg3gDU4/KnMvMNgwiAWixHOjDnMIAAqMNSpBPzDjcJgBosQzoy93CDAMjPEqQz8w9B/qI2" +
            "L4sP/mafwRu8AcjJ5Q9fORfwBgGQjyUHzzkfcJEAyMVyg9ecE7hAAORhqcF1zgu8IABysMzgfc4NfEMAnM8SgzjnB54QAGezvOA+" +
            "5wgeEADnsrRgHOcJPhEAANCQ/3LWmXxbOcPI8+GZnsHOg385DOdxUax1whnwzNc64ZnDdg7CWVwEc2Wad7MwV6ZZgCkcgnNY+ONV" +
            "mm/zMV6l+YC3OQBnsNzH6DTPZmaMTjMDfzH8+1nk95hhM3SXGaKl/+7+ABBkaf/263chBIDLLNG9LOz3mNfrzNZ7zBbtGPp9LOjr" +
            "zGmcObvOnNGKgd/DUr7GfI5j5q4xc7ThbwA4kSU8nr8TAP5i0a5nAT9nHtcxh8+ZQ1ow6GtZuo+Zw33M5GNmkvIM+ToW7Vfm7xzm" +
            "8yvzSWn+BoAdLNbz+BsBaObH7g/QhKX6m8v/bJ7Pb84tpTns81kiP5m1fMzuT2aXkrwBYAULNCfPDQoTAHP5BuUSyc7zc44pyuGe" +
            "p/vSMFv1mGkoxBsAZrAoa/JcoRABMEfnb0ouido6P9/O55qCOh/mWbouCbPUj1mHxLwBYAQLsSfPHRITAGN1/EbkEuit4/PveM4p" +
            "SABwR8flz1fmABISAON0+1Zg6fOnbvPQ7bxTkAAgotuy5xpzAYkIgDE6fRuw5PlOp/nodO4pSADwjk7LnThzAgkIgPu6fAuw1HlH" +
            "l3npcv4pSABwRZdlzljmBg4mAO7pUP+WOHd0mJ8Oe4CCBADf6bC8mc8cwYEEQFz16re0Gan6PFXfBxQkAACgIQEQU732q39bY4/q" +
            "c1V9L1CMAOCz6kuavcwXHEIAvK9y5VvOrFB5zirvB4oRAADQkAB4T+W6r/ytjPNUnrfKe4JCBAAfH7WXMecyd7CRAMASZifzB5sI" +
            "gOu81gOusi84ngDozbcvTmAOYQMBcE3Fmrd0OUnFeay4NyhEAABAQwKgp4rftsjPXMJCAuA1r/GAKPuDYwmAfnzL4mTmExYRAADQ" +
            "kAD4XrXXd75dkUG1Oa22RyhCAABAQwKgj2rfqqjNvMJkAuA5r+2AUewTjiMAevBtiozMLUwkAACgIQHwWKXXdb5FkVml+a20VyhA" +
            "AABAQwKgtkrfnujLHMMEAgAAGhIAX/l3OmAW+4VjCIC6vDalEvMMgwkAAGhIANTk2xIVmWsYSAD8zb/PAbPZMxxBAABAQwKgHq9J" +
            "qcx8wyACAAAaEgAA0JAA+M0f5gCr2DdsJwBq8e+jdGDOYQABAAANCQAAaEgAAEBDAqAO/y5KJ+YdbhIAP/mLXGA1e4etBAAANCQA" +
            "AKAhAQAADQmAGvxBFB2Ze7hBAABAQwIAABoSAADQkAAAgIYEgP8YB7CP/cM2AgAAGhIA+fmfQtGZ+YcgAQAADQkAAGhIAABAQwIA" +
            "ABoSAADQkAAAgIYEAAA0JAAAoCEBAAANCQAAaEgAAEBDAgAAGhIAANCQAACAhgQAADQkAACgIQEAAA0JAABoSADk98/uDwAbmX8I" +
            "EgAA0JAA+Pj4z+4PALRl/7CNAACAhgQAADQkAACgIQEAAA0JgBr8T6HoyNzDDQIAABoSAADQkAAAgIYEwE/+YxzAavYOWwmAOvxB" +
            "FJ2Yd7hJAABAQwIAABoSAADQkACoxb+L0oE5hwEEwG/+IhdYxb5hOwEAAA0JAABoSADU499Hqcx8wyACAAAaEgB/84c5wGz2DEcQ" +
            "ADV5TUpF5hoGEgAA0JAAqMu3JSoxzzCYAPjKv88Bs9gvHEMAAEBDAqA2r02pwBzDBAIAABoSAI9V+nc6357IrNL8VtorFCAAAKAh" +
            "AdBDpW9R9GFuYSIB8JzXdcAo9gnHEQB9+DZFJuYVJhMAANCQAPhetdd2vlWRQbU5rbZHKEIAAEBDAqCfat+uqMV8wiIC4DWv74Ao" +
            "+4NjCYCefMviROYSFhIAANCQALim4ms837Y4ScV5rLg3KEQA9FZx6ZKPOYQNBMB1ah64yr7geAIA377YyfzBJgKAjw9LmD3MHWwk" +
            "AN5T+bWeZcxKleet8p6gEAEAAA0JgPdVrvvK38o4R+U5q7wfKEYA8Fnl5cx+5gsOIQBiqle+Jc0M1eeq+l6gGAEAAA0JgLjqtV/9" +
            "2xprVZ+n6vuAggQA36m+tFnDHMGBBMA9Harf8uaODvPTYQ9QkADgig5LnPHMDRxMANzXpf4tc97RZV66nH8KEgC8o8tS5x5zAgkI" +
            "gDE6fQuw3PlOp/nodO4pSAAQ0WnJc525gEQEwDjdvg1Y9vyp2zx0O+8UJAC4o9vS5zFzAAkJgLE6fiuw/Hvr+Pw7nnMKEgCM0PES" +
            "wHOH1JTsHJ0Xo5mqz3xDAd4AzNF5SXS+HDro/Hw7n2sKEgDM0PmSqMxzhUIU7VwWphmrwBybYwryBmAuS8PlkZ3n5xxTlABgBZdI" +
            "Tp4bFKZs17BIfzNz5zOvfzOzlOQNwBoWyG8ul7N5Pl/5nVCSi2kdS+Qr83cO8/maeaUUA72WJfuYOdzHTL7HrFKGYV7Pwn3OPK5j" +
            "DuPMKSUY5D0s3++Zy3nM3hhmlPQM8R6W8DXmcxwzN575JDUDvI+FfJ05jTNnc5lN0jK8e1nO7zGv15mtdcwlKRnc/SzqGLP7lVna" +
            "xzySjqHdz9K+xwyboVOYRVIxsGewwMfoNM9m5kydZpDkDOs5LPTxKs23+cij0txRmEE9iyU/V6Z5Nwu5ZZo1mjKk57H41zrhDHjm" +
            "NZ0wW/CUAT2TC+EMI8+HZ9qTHcuxDOe5XBhQgz3LkX7s/gAAxYl5jiQAzuVbA9QhAjiOADibCIA6RABHEQDnEwFQhwjgGAIgBxEA" +
            "dYgAjiAA8hABUIcIYDsBkIsIgDpEAFsJgHxEANQhAthGAOQkAqAOEcAWLpL8LA+owT5mKW8A8rM0oAYxz1ICoAYRADWIAJYRAHWI" +
            "AKhBBLCEAKhFBEANIoDpBEA9IgBqEAFM5bKozQKB/OxppvAGoDaLA/IT8kwhAOoTAZCfCGA4l0MvlgjkZmczjDcAvVgekJuIZxgB" +
            "0I8IgNxEAEO4DHqzSCAv+5tbvAHozQKBvAQ8t7gA+MUyYbU/94/5i7PHCfEGgF8sEVb6PG/mL048EeLQ8YiFwiyvdo7Zi7PPeYs3" +
            "ADxikTDDlbkye3Hiibc4bLxiqXBXZM+Yuzh7nUsMCldZyLzr7n4xc3F2Oy8ZEt5lKfPKyL1i3uLsd75lQIiymPls1j4xa3F2PE8Z" +
            "Du6ynFmxR8xZnD3PQwaDUSzoflbvDzMWZ9fzhaFgNEu6vp17w3zF2ff8xUAwi0Vdzyn7wmzFnfIMOYBhYDbLOr8T94S5ijvxebKB" +
            "QWAlSzuPDLvBPMVleL5MZgjYweI+V7adYJbisj1rBjMA7GaB75d9D5ihuOzPnhs8fE5ika9T7eybnbhqs8BFHjynstDHq37ezUxc" +
            "9dngAQ+dDCz2uG5n3KzEdZuV9jxwMrLkn3Omzccd5qcRD5sKOi98Z/ixzjNxl5lqwoOmqooXgPP6noozsIpZa8BDppsMl4JzOU6G" +
            "530qc1icBwxfzbw0nLn1RECceS3MwwU6EAFx7omifuz+AAALuMTixFNRAgDoQgTEiYCCBADQiQiIEwHFCACgGxEQJwIKEQBARyIg" +
            "TgQUIQCArkRAnAgoQAAAnYmAOBGQnAAAuhMBcSIgMQEAIALuEAFJCQCAn0RAnAhISAAA/CYC4kRAMgIA4G8iIE4EJCIAAL4SAXEi" +
            "IAkBAPCYCIgTAQkIAIDnRECcCDicAAD4ngiIEwEHEwAAr4mAOBFwKAEAcI0IiBMBBxIAANeJgDgRcBgBAPAeERAnAg4iAADeJwLi" +
            "RMAhBABAjAiIEwEHEAAAcSIgTgRsJgAA7hEBcSJgIwEAcJ8IiBMBmwgAgDFEQJwI2EAAAIwjAuJEwGICAGAsERAnAhYSAADjiYA4" +
            "EbCIAACYQwTEiYAFBADAPCIgTgRMJgAA5hIBcSJgIgEAMJ8IiBMBkwgAgDVEQJwImEAAAKwjAuJEwGACAGAtERAnAgYSAADriYA4" +
            "ETCIAADYQwTEiYABBADAPiIgTgTcJAAA9hIBcSLgBgEAsJ8IiBMBQQIA4AwiIE4EBAgAgHOIgDgR8CYBAHAWERAnAt4gAADOIwLi" +
            "RMBFAgDgTCIgTgRcIAAAziUC4kTACwIA4GwiIE4EfEMAAJxPBMSJgCcEAEAOIiBOBDwgAADyEAFxIuATAQCQiwiIEwF/EAAA+YiA" +
            "OBHwLwEAkJMIiBMBHwIAIDMRENc+AgQAQG4iIK51BAgAgPxEQFzbCBAAADWIgLiWESAAAOoQAXHtIkAAANQiAuJaRYAAAKhHBMS1" +
            "iQABAFCTCIhrEQECAKAuERBXPgIEAEBtIiCudAQIAID6REBc2QgQAAA9iIC4khEgAAD6EAFx5SJAAAD0IgLiSkWAAADoRwTElYkA" +
            "AQDQkwiIKxEBAgCgLxEQlz4CBABAbyIgLnUECAAAREBc2ggQAAB8fIiAO1JGgAAA4BcREJcuAgQAAH8SAXGpIkAAAPCZCIhJ9XsT" +
            "AAA8kuoyO0C635cAAOCZdJfaJil/TwIAgO+kvNwWSvv7EQAAvJL2kpss9e9FAABwRerLboL0vw8BAMBV6S+9QUr8HgQAAO8ocfnd" +
            "UObnFwAAvKvMJfimUj+3AAAgotRleEG5n1cAABBV7lJ8ouTPKQAAuKPk5fiHsj+fAADgrqqXZNWf6+PjQwAAMEa1y7Laz/OFAABg" +
            "lCqXZpWf41sCAICRsl+e2T//ZQIAgNGyXqJZP3eIAABghmyXabbPe5sAAGCWLJdqls85lAAAYKbTL9fTP980AgCA2U69ZE/9XEsI" +
            "AABWOO2yPe3zLCcAAFjllEv3lM+xlQAAYKXdl+/u///HEAAArLbrEnb5/0EAALDD6svY5f+JAABgl1WXssv/AQEAwE6zL2eX/xMC" +
            "AIDdZl3SLv9vCAAATjD6snb5vyAAADjFqEvb5X+BAADgJHcvb5f/RQIAgNNEL3GX/xsEAAAnevcyd/m/SQAAcKqrl7rLP0AAAHCy" +
            "V5e7yz9IAABwumeXvMv/BgEAQAafL3uXPwA08s/uDwAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAg/wPKaeaDtnQAzAAAAAASUVORK5CYII=";

        private const string ClearIconBase64 =
            "iVBORw0KGgoAAAANSUhEUgAAAgAAAAIACAYAAAD0eNT6AAAS7UlEQVR4nO3Y23JjRw4EQHr//59nH2a91sgSRda5NIDOjHDMow67" +
            "G4UKPx4AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA9fxa/QHU8J/VH0A5wgHm+vXpXzamAPCRcIC5Ps+1Od+cAsDf" +
            "hAPM9d08m/ONKQA8HsIBJvtpjs35phQAhAPM9er8mvMNKQB7Ew4w17tza843owDsSzjAXOm8mvONKAB7Eg4w19E5NeebUAD2Ixxg" +
            "rrPm05xvQAHYi3CAuc6eS3M+nAKwD+EAc101j+Z8MAVgD8IB5rp6Ds35UArAfMIB5rpr/sz5QArAbMIB5rp77sz5MArAXMIB5lo1" +
            "b+Z8EAVgJuEAc62es9V/n5MoAPOsHs7Vfx8mqzJfVb6DAxSAWaoMZZXvgEmqzVW17+FNCsAc1Yax2vdAZ1Xnqep38QIFYIaqQ1j1" +
            "u6CT6nNU/fv4hgLQX/Xhq/59UFmX+enynXygAPTWZei6fCdU0m1uun3v9hSAvroNW7fvhZW6zkvX796SAtBT1yHr+t1wp+5z0v37" +
            "t6EA9NN9uLp/P1xpynxM+R2jKQC9TBmqKb8DzjRtLqb9nnEUgD6mDdO03wNHTJ2Hqb9rBAWgh6lDNPV3wTumz8H039eWAlDf9OGZ" +
            "/vvgmV3e/y6/sxUFoLZdhmaX3wkf7fbud/u95SkAde02LLv9Xva263vf9XeXpADUtOuQ7Pq72cvu73z331+GAlDP7sOx++9nNu/7" +
            "N+dQgAJQi6H4zTkwkXf9J+exmAJQh2H4k/NgEu/5a85lIQWgBkPwNefCBN7xc85nEQVgPY//OedDZ97va5zTAgrAWh79a5wTHXm3" +
            "73FeN1MA1vHY3+O86MR7zTi3GykAa3jkGedGB95p7q/VH7ATBWANjzwnXKnM+8zJxZspAOt47DkhS0XeZU4eLqAArOXR54QtlXiP" +
            "OTm4iAKwnsefE7pU4B3m5N9CCkANhiAnfFnJ+8vJvcUUgDoMQ04Is4J3l5N3BSgAtRiKnDDmTt5bTs4VoQDUYzhyQpk7eGc5+VaI" +
            "AlCTIckJZ67kfeXkWjEKQF2GJSekuYJ3lZNnBSkAtRmanLDmTN5TTo4VpQDUZ3hyQpszeEc5+VWYAtCDIcoJb47wfnJyqzgFoA/D" +
            "lBPiJLybnLxqQAHoxVDlhDnv8F5ycqoJBaAfw5UT6rzCO8nJp0YUgJ4MWU6484z3kZNLzSgAfRm2nJDnK95FTh41pAD0Zuhywp6P" +
            "vIecHGpKAejP8OWEPo+Hd3CE/GlMAZjBEOaE/97cf07uNKcAzGEYc5bAntx7Tt4MoADMYihzlsFe3HdOzgyhAMxjOHOWwh7cc06+" +
            "DKIAzGRIc5bDbO43J1eGUQDmMqw5S2Im95qTJwMpALMZ2pxlMYv7zMmRoRSA+QxvztKYwT3m5MdgCsAeDHHO8ujN/eXkxnAKwD4M" +
            "c84S6cm95eTFBhSAvRjqnGXSi/vKyYlNKAD7Mdw5S6UH95STDxtRAPZkyHOWS23uJycXNqMA7Muw5yyZmtxLTh5sSAHYm6HPWTa1" +
            "uI+cHNiUAoDhz1k6NbiHnPnfmALA4yEEjrB81nL+OXO/OQWAvwmDnCW0hnPPmXcUAP4gFHKW0b2cd86c83g8FAD+TTjkLKV7OOec" +
            "+eb/FAC+IiRyltO1nG/OXPMHBYDvCIucJXUN55ozz/yLAsAzQiNnWZ3LeebMMV9SAPiJ8MhZWudwjjnzy7cUAF4hRHKW1zHOL2du" +
            "eUoB4FXCJGeJZZxbzrzyIwWAdwiVnGX2HueVM6e8RAHgXcIlZ6m9xjnlzCcvUwBICJmc5fac88mZS96iAJASNjlL7mvOJWceeZsC" +
            "wBFCJ2fZ/cl55MwhEQWAo4RPztL7zTnkzB8xBYAzCKHc7stv999/hLnjEAWAswij3K5LcNfffQbzxmEKAGcSSrndluFuv/dM5oxT" +
            "KACcTTjldlmKu/zOK5gvTqMAcAUhlZu+HKf/viuZK06lAHAVYZWbuiSn/q47mCdOpwBwJaGVm7Ysp/2eO5kjLqEAcDXhlZuyNKf8" +
            "jhXMD5dRALiDEMt1X57dv38lc8OlFADuIsxyXZdo1++uwLxwOQWAOwm1XLdl2u17KzEn3EIB4G7CLddlqXb5zorMB7dRAFhByOWq" +
            "L9fq31eZueBWCgCrCLtc1SVb9bs6MA/cTgFgJaGXq7Zsq31PJ+aAJRQAVhN+uSpLt8p3dOT9s4wCQAVCMLd6+a7++5159yylAFCF" +
            "MMytWsKWf857ZzkFgEqEYu7uZWz557xzSlAAqEY45u5aypZ/zvumDAWAioRk7urlbPnnvGtKUQCoSljmrlrSln/Oe6YcBYDKhGbu" +
            "7GVt+ee8Y0pSAKhOeObOWtqWf877pSwFgA6EaO7o8rb8c94tpSkAdCFMc+kSt/xz3ivlKQB0IlRz7y5zyz/nndKCAkA3wjX36lK3" +
            "/HPeJ20oAHQkZHM/LXfLP+dd0ooCQFfCNvfdkrf8c94j7SgAdCZ0c5+XveWf8w5pSQGgO+Gb+/XpX97n/dGWx8sUlhh3k5+05v8A" +
            "MIUw5k7eG+0pAEwilLmDd8YICgDTCGeu5H0xhgLAREKaK3hXjKIAMJWw5kzeE+MoAEwmtDmDd8RICgDTCW+O8H4YSwFgB0KchHfD" +
            "aAoAuxDmvMN7YTwFgJ0IdV7hnbAFBYDdCHee8T7YhgLAjoQ8X/Eu2IoCwK6EPR95D2xHAWBnQp/HwztgUwoAuxP+e3P/bEsBAEtg" +
            "V+6drSkA8JtlsBf3zfYUAPiHpbAH9wwPBQA+sxxmc7/wPwoA/JslMZN7hQ8UAPiaZTGL+4RPFAD4nqUxg3uELygA8Jzl0Zv7g28o" +
            "APAzS6Qn9wZPKADwGsukF/cFP1AA4HWWSg/uCV6gAMB7LJfa3A+8SAGA91kyNbkXeIMCABnLphb3AW9SACBn6dTgHiCgAMAxls9a" +
            "zh9CCgAcZwmt4dzhAAUAzmEZ3ct5w0EKAJzHUrqHc4YTKABwLsvpWs4XTqIAwPksqWs4VziRAgDXsKzO5TzhZAoAXMfSOodzhAso" +
            "AHAty+sY5wcXUQDgWr9Wf0Bzzg8uogDAdSyvczhHuIACANewtM7lPOFkCgCcz7K6hnOFEykAcC5L6lrOF06iAMB5LKd7OGc4gQIA" +
            "57CU7uW84SAFAI6zjNZw7nCAAgDHWEJrOX8IKQCQs3xqcA8QUAAgY+nU4j7gTQoAvM+yqcm9wBsUAHiPJVOb+4EXKQDwOsulB/cE" +
            "L1AA4DWWSi/uC36gAMDPLJOe3Bs8oQDAc5ZIb+4PvqEAwPcsjxncI3xBAYCvWRqzuE/4RAGAf7MsZnKv8IECAH+yJGZzv/A/CgD8" +
            "w3LYg3uGhwIAf7MU9uK+2Z4CAJbBrtw7W1MA2J0lsDf3z7YUAHYm/Hk8vAM2pQCwK6HPR94D21EA2JGw5yveBVtRANiNkOcZ74Nt" +
            "KADsRLjzCu+ELSgA7EKo8w7vhfEUAHYgzEl4N4ymADCdEOcI74exFAAmE96cwTtiJAWAqYQ2Z/KeGEcBYCJhzRW8K0ZRAJhGSHMl" +
            "74sxFAAmEc7cwTtjBAWAKYQyd/LeaE8BYAJhnPtr9Qc05t3RmgJAd0I499enf3mf90dbCgCdCd/c56WvBOS8Q1pSAOhK6Oa+W/ZK" +
            "QM57pB0FgI6Ebe6nJa8E5LxLWlEA6EbI5l5d7kpAzvukDQWAToRr7t2lrgTkvFNaUADoQqjm0mWuBOS8V8pTAOhAmOaOLnElIOfd" +
            "UpoCQHVCNHfW8lYCct4vZSkAVCY8c2cvbSUg5x1TkgJAVUIzd9WyVgJy3jPlKABUJCxzVy9pJSDnXVOKAkA1QjJ313JWAnLeN2Uo" +
            "AFQiHHN3L2UlIOedU4ICQBVCMbdqGSsBOe+d5RQAKhCGudVLePXf78y7ZykFgNWEYK7K8q3yHR15/yyjALCS8MtVW7rVvqcTc8AS" +
            "CgCrCL1c1WVb9bs6MA/cTgFgBWGXq75kq39fZeaCWykA3E3I5bos1y7fWZH54DYKAHcSbrluS7Xb91ZiTriFAsBdhFqu6zLt+t0V" +
            "mBcupwBwB2GW675Eu3//SuaGSykAXE2I5aYszym/YwXzw2UUAK4kvHLTlua033Mnc8QlFACuIrRyU5fl1N91B/PE6RQAriCsctOX" +
            "5PTfdyVzxakUAM4mpHK7LMddfucVzBenUQA4k3DK7bYUd/u9ZzJnnEIB4CxCKbfrMtz1d5/BvHGYAsAZhFFu9yW4++8/wtxxiALA" +
            "UUIoZ/n95hxy5o+YAsARwidn6f3JeeTMIREFgJTQyVl2X3MuOfPI2xQAEsImZ8k953xy5pK3KAC8S8jkLLfXOKec+eRlCgDvEC45" +
            "S+09zitnTnmJAsCrhErOMss4t5x55UcKAK8QJjlL7BjnlzO3PKUA8BMhkrO8zuEcc+aXbykAPCM8cpbWuZxnzhzzJQWA7wiNnGV1" +
            "DeeaM8/8iwLAV4RFzpK6lvPNmWv+oADwmZDIWU73cM45883/KQB8JBxyltK9nHfOnPN4PBQA/iEUcpbRGs49Z95RAHg8HsLgCEto" +
            "LeefM/ebUwAQAjnLpwb3kDP/G1MA9mb4c5ZOLe4jJwc2pQDsy9DnLJua3EtOHmxIAdiTYc9ZMrW5n5xc2IwCsB9DnrNcenBPOfmw" +
            "EQVgL4Y7Z6n04r5ycmITCsA+DHXOMunJveXkxQYUgD0Y5pwl0pv7y8mN4RSA+QxxzvKYwT3m5MdgCsBshjdnacziPnNyZCgFYC5D" +
            "m7MsZnKvOXkykAIwk2HNWRKzud+cXBlGAZjHkOYshz2455x8GUQBmMVw5iyFvbjvnJwZQgGYw1DmLIM9ufecvBlAAZjBMOYsgb25" +
            "/5zcaU4B6M8Q5oQ/j4d3cIT8aUwB6M3w5YQ+H3kPOTnUlALQl6HLCXu+4l3k5FFDCkBPhi0n5HnG+8jJpWYUgH4MWU648wrvJCef" +
            "GlEAejFcOaHOO7yXnJxqQgHow1DlhDkJ7yYnrxpQAHowTDkhzhHeT05uFacA1GeIcsKbM3hHOflVmAJQm+HJCW3O5D3l5FhRCkBd" +
            "hiYnrLmCd5WTZwUpADUZlpyQ5kreV06uFaMA1GNIcsKZO3hnOflWiAJQi+HICWXu5L3l5FwRCkAdhiInjFnBu8vJuwIUgBoMQ04I" +
            "s5L3l5N7iykA6xmCnPClAu8wJ/8WUgDW8vhzQpdKvMecHFxEAVjHo88JWyryLnPycAEFYA2PPSdkqcz7zMnFmykAawiJjHOjA+80" +
            "pwTcSAFYR0i8x3nRifeacW43UgDW8thf45zoyLt9j/O6mQKwnkf/nPOhM+/3Nc5pAQWgBo//a86FCbzj55zPIgpAHYbgT86DSbzn" +
            "rzmXhRSAWgzDb86BibzrPzmPxRSAenYfit1/P7N53785hwIUgJp2HY5dfzd72f2d7/77y1AA6tptSHb7vext1/e+6+8uSQGobZdh" +
            "2eV3wke7vfvdfm95CkB904dm+u+DZ3Z5/7v8zlYUgB6mDs/U3wXvmD4H039fWwpAH9OGaNrvgSOmzsPU3zWCAtDLlGGa8jvgTNPm" +
            "YtrvGUcB6Kf7UHX/frjSlPmY8jtGUwB66jpcXb8b7tR9Trp//zYUgL66DVm374WVus5L1+/ekgLQW5dh6/KdUEm3uen2vdtTAPqr" +
            "PnTVvw8q6zI/Xb6TDxSAGaoOX9Xvgk6qz1H17+MbCsAc1Yaw2vdAZ1Xnqep38QIFYJYqw1jlO2CSanNV7Xt4kwIwz+qhXP33YbIq" +
            "81XlOzhAAZhp1XAKBbje6jlb/fc5iQIw191DKhTgPko+hykAs901rEIB7qfkc4gCMN/VQysUYB0ln5gCsIerhlcowHpKPhEFYB9n" +
            "D7FQgDqUfN6mAOzlrGEWClCPks9bFID9HB1qoQB1Kfm8TAHYUzrcQgHqU/J5iQKwr3eHXChAH0o+P1IA9vbqsAsF6EfJ5ykFgJ+G" +
            "XihAX0o+31IAeDy+H36hAP0p+XxJAeBvn0NAKMAcSj7wo1+rPwC4zK8P/wEAG7H8AQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA" +
            "AAAAgM7+C00hSJwYqkBDAAAAAElFTkSuQmCC";

        /// <summary>
        /// Construit une ImageSource à partir d'une image en base64.
        /// (Même principe que EmbeddedEyeImage dans PasswordRevealCustom.)
        /// </summary>
        private static Media.ImageSource EmbeddedIcon(string base64)
        {
            byte[] bytes = System.Convert.FromBase64String(base64);
            using System.IO.MemoryStream stream = new(bytes);
            Media.Imaging.BitmapImage image = new();
            image.BeginInit();
            image.CacheOption = Media.Imaging.BitmapCacheOption.OnLoad;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return image;
        }

        #endregion

        #region Constructeur

        public SearchBoxCustom()
        {
            // Mêmes défauts classiques que les mots de passe (fond blanc,
            // bordure grise, taille de base) : un TextBox n'a pas de
            // Background/BorderBrush par défaut quand on remplace son
            // template. Posés avec SetCurrentValue : un Style ou une
            // valeur en XAML reprend le dessus normalement.
            SetCurrentValue(BackgroundProperty, Media.Brushes.White);
            SetCurrentValue(BorderBrushProperty, new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FFABADB3")));
            SetCurrentValue(BorderThicknessProperty, new Thickness(1));
            SetCurrentValue(MinWidthProperty, 200.0);
            SetCurrentValue(MinHeightProperty, 32.0);
            SetCurrentValue(PaddingProperty, new Thickness(8, 2, 8, 2));
            SetCurrentValue(VerticalContentAlignmentProperty, VerticalAlignment.Center);
            // Texte noir par défaut : le fond du champ est blanc par défaut,
            // donc le texte (et le curseur, et les points du mot de passe)
            // doit être sombre, sinon il est invisible dans une fenêtre
            // sombre (Foreground clair hérité sur fond blanc). Posé avec
            // SetValue (valeur locale) : SetCurrentValue perd contre
            // l'héritage, il fallait écrire Foreground="Black" en XAML
            // pour le corriger. Un attribut en XAML reprend le dessus
            // (posé après le constructeur) ; un Setter de Style, non.
            SetValue(ForegroundProperty, Media.Brushes.Black);

            Template = BuildTemplate();
            RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
        }

        #endregion

        #region Callbacks

        private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is SearchBoxCustom box)
            {
                box.RefreshNeon();
            }
        }

        private static void OnSearchIconChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is SearchBoxCustom box)
            {
                box.RefreshSearchIcon();
            }
        }

        private static void OnClearIconChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is SearchBoxCustom box)
            {
                box.RefreshClearIcon();
            }
        }

        private static void OnIconColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is SearchBoxCustom box)
            {
                box.RefreshSearchIcon();
            }
        }

        private static void OnClearIconColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is SearchBoxCustom box)
            {
                box.RefreshClearIcon();
            }
        }

        private void SearchButton_MouseEnter(object sender, MouseEventArgs e)
        {
            _isSearchIconHovered = true;
            RefreshSearchIcon();
            RefreshSearchButtonBackground();
        }

        private void SearchButton_MouseLeave(object sender, MouseEventArgs e)
        {
            _isSearchIconHovered = false;
            RefreshSearchIcon();
            RefreshSearchButtonBackground();
        }

        private void ClearButton_MouseEnter(object sender, MouseEventArgs e)
        {
            _isClearIconHovered = true;
            RefreshClearIcon();
            RefreshClearButtonBackground();
        }

        private void ClearButton_MouseLeave(object sender, MouseEventArgs e)
        {
            _isClearIconHovered = false;
            RefreshClearIcon();
            RefreshClearButtonBackground();
        }

        #endregion

        #region Néon (lueur sur la bordure, texte net)

        // La lueur est appliquée sur la bordure du champ ("glowBorder"),
        // PAS sur le contrôle entier : le texte reste net (sinon ClearType
        // désactivé + flou).
        private Border? _glowBorder;

        private void RefreshNeon()
        {
            if (_glowBorder != null)
            {
                NeonHelper.ApplyEffect(_glowBorder, Neon, NeonColor, NeonRadius);
                Effect = null; // pas de double lueur : elle est sur la couche interne
            }
            else
            {
                // Template pas encore appliqué (constructeur) : fallback temporaire
                NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
            }
        }

        #endregion

        #region Icônes intégrées (comme les yeux)

        /// <summary>
        /// Recolore une icône : les pixels opaques prennent la couleur,
        /// l'alpha est gardé (la forme et les bords adoucis restent
        /// identiques). Ne marche qu'avec une couleur pleine
        /// (SolidColorBrush) ; sinon l'image d'origine est gardée.
        /// Une image qui n'est pas un bitmap (ex. DrawingImage) est
        /// affichée telle quelle (non teintée).
        /// (Même principe que l'œil teinté dans PasswordRevealCustom.)
        /// </summary>
        private static Media.ImageSource? TintedIconImage(Media.ImageSource? source, Brush? brush)
        {
            if (source == null) return null;
            if (source is not Media.Imaging.BitmapSource bitmap) return source;
            if (brush is not SolidColorBrush solid) return bitmap;

            Media.Imaging.FormatConvertedBitmap converted =
                new(bitmap, Media.PixelFormats.Bgra32, null, 0);
            int width = converted.PixelWidth;
            int height = converted.PixelHeight;
            int stride = width * 4;
            byte[] pixels = new byte[height * stride];
            converted.CopyPixels(pixels, stride, 0);

            Media.Color tint = solid.Color;
            for (int n = 0; n < pixels.Length; n += 4)
            {
                if (pixels[n + 3] > 0)
                {
                    pixels[n] = tint.B;
                    pixels[n + 1] = tint.G;
                    pixels[n + 2] = tint.R;
                }
            }

            Media.Imaging.BitmapSource tinted = Media.Imaging.BitmapSource.Create(
                width, height, converted.DpiX, converted.DpiY,
                Media.PixelFormats.Bgra32, null, pixels, stride);
            tinted.Freeze();
            return tinted;
        }

        /// <summary>
        /// Loupe : l'image (intégrée par défaut, ou ton image via
        /// SearchIcon), teintée par IconColor (noire si non définie).
        /// </summary>
        private void RefreshSearchIcon()
        {
            if (_searchImage == null) return;
            // Au survol, IconHoverColor gagne sur IconColor (comme EyeHoverColor).
            Brush? couleur = _isSearchIconHovered && IconHoverColor != null ? IconHoverColor : IconColor;
            _searchImage.Source = TintedIconImage(SearchIcon, couleur);
            _searchImage.Visibility = SearchIcon == null ? Visibility.Collapsed : Visibility.Visible;
        }

        /// <summary>
        /// X : l'image (intégrée par défaut, ou ton image via ClearIcon),
        /// teintée par ClearIconColor (noire si non définie).
        /// </summary>
        private void RefreshClearIcon()
        {
            if (_clearImage == null) return;
            // Au survol, ClearIconHoverColor gagne sur ClearIconColor.
            Brush? couleur = _isClearIconHovered && ClearIconHoverColor != null ? ClearIconHoverColor : ClearIconColor;
            _clearImage.Source = TintedIconImage(ClearIcon, couleur);
            _clearImage.Visibility = ClearIcon == null ? Visibility.Collapsed : Visibility.Visible;
        }

        // Voile gris par défaut derrière la loupe / le X au survol
        // (noir à 12 % — visible sur fond clair, le champ est blanc
        // par défaut). Utilisé quand SearchIconHoverBackground ou
        // ClearIconHoverBackground vaut null.
        private static readonly Brush DefaultIconHoverBackground =
            new SolidColorBrush(Color.FromArgb(0x1F, 0x00, 0x00, 0x00));

        // Les bordures de survol vivent dans le template des boutons :
        // elles ne sont pas encore créées quand OnApplyTemplate du champ
        // tourne (le template du bouton s'applique après). On les retrouve
        // à la demande — c'est pour ça que le survol ne s'affichait pas :
        // la recherche au OnApplyTemplate rendait null, et les Refresh
        // s'arrêtaient sur le test null sans jamais rien poser.
        private void EnsureIconButtonBorders()
        {
            _searchButtonBorder ??= _searchButton?.Template.FindName("searchButtonBorder", _searchButton) as Controls.Border;
            _clearButtonBorder ??= _clearButton?.Template.FindName("clearButtonBorder", _clearButton) as Controls.Border;
        }

        // Les ronds derrière la loupe / le X suivent les coins arrondis de
        // la barre (CornerRadius), au lieu d'être des cercles parfaits.
        private void RefreshIconButtonCornerRadius()
        {
            EnsureIconButtonBorders();
            if (_searchButtonBorder != null) _searchButtonBorder.CornerRadius = CornerRadius;
            if (_clearButtonBorder != null) _clearButtonBorder.CornerRadius = CornerRadius;
        }

        // Fond du cercle derrière la loupe : le survol, ou transparent.
        private void RefreshSearchButtonBackground()
        {
            RefreshIconButtonCornerRadius();
            if (_searchButtonBorder == null) return;
            _searchButtonBorder.Background = _isSearchIconHovered
                ? (SearchIconHoverBackground ?? DefaultIconHoverBackground)
                : Media.Brushes.Transparent;
        }

        // Fond du cercle derrière le X : le survol, ou transparent.
        private void RefreshClearButtonBackground()
        {
            RefreshIconButtonCornerRadius();
            if (_clearButtonBorder == null) return;
            _clearButtonBorder.Background = _isClearIconHovered
                ? (ClearIconHoverBackground ?? DefaultIconHoverBackground)
                : Media.Brushes.Transparent;
        }

        #endregion

        #region Template et événements

        /// <summary>
        /// Recherche lancée (touche Entrée). Le texte courant est dans Text.
        /// </summary>
        public static readonly RoutedEvent SearchEvent = EventManager.RegisterRoutedEvent(
            nameof(Search), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(SearchBoxCustom));

        public event RoutedEventHandler Search
        {
            add => AddHandler(SearchEvent, value);
            remove => RemoveHandler(SearchEvent, value);
        }

        /// <summary>
        /// Événement levé quand on clique sur la loupe (à gauche).
        /// Sa propre action, séparée de Search (Entrée) : l'utilisateur
        /// y attache ce qu'il veut (ex. : lancer la recherche).
        /// </summary>
        public static readonly RoutedEvent SearchIconClickedEvent = EventManager.RegisterRoutedEvent(
            nameof(SearchIconClicked), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(SearchBoxCustom));

        public event RoutedEventHandler SearchIconClicked
        {
            add => AddHandler(SearchIconClickedEvent, value);
            remove => RemoveHandler(SearchIconClickedEvent, value);
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            // On se désabonne d'abord (sécurité si le template est réappliqué).
            if (_clearButton != null) _clearButton.Click -= ClearButton_Click;
            if (_searchButton != null) _searchButton.Click -= SearchButton_Click;
            if (_searchButton != null) { _searchButton.MouseEnter -= SearchButton_MouseEnter; _searchButton.MouseLeave -= SearchButton_MouseLeave; }
            if (_clearButton != null) { _clearButton.MouseEnter -= ClearButton_MouseEnter; _clearButton.MouseLeave -= ClearButton_MouseLeave; }

            _clearButton = Template.FindName("clearButton", this) as Controls.Button;
            _searchButton = Template.FindName("searchButton", this) as Controls.Button;
            _glowBorder = Template.FindName("glowBorder", this) as Border;
            _searchImage = Template.FindName("searchImage", this) as Controls.Image;
            _clearImage = Template.FindName("clearImage", this) as Controls.Image;
            // Les bordures de survol vivent dans le template des boutons :
            // on les retrouve via le Template du bouton, pas celui du contrôle.
            // (Elles ne sont pas encore créées ici : le template du bouton
            // s'applique après celui du champ. EnsureIconButtonBorders les
            // retrouve à la demande, la première fois qu'on en a besoin.)
            EnsureIconButtonBorders();

            if (_clearButton != null) _clearButton.Click += ClearButton_Click;
            if (_searchButton != null) _searchButton.Click += SearchButton_Click;
            if (_searchButton != null) { _searchButton.MouseEnter += SearchButton_MouseEnter; _searchButton.MouseLeave += SearchButton_MouseLeave; }
            if (_clearButton != null) { _clearButton.MouseEnter += ClearButton_MouseEnter; _clearButton.MouseLeave += ClearButton_MouseLeave; }

            RefreshSearchIcon();
            RefreshClearIcon();
            RefreshSearchButtonBackground();
            RefreshClearButtonBackground();
            RefreshNeon();
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            Text = string.Empty;
            Focus();
        }

        // Clic sur la loupe : l'utilisateur y attache sa propre action
        // (ex. : lancer la recherche), comme un Click de bouton.
        private void SearchButton_Click(object sender, RoutedEventArgs e)
        {
            RaiseEvent(new RoutedEventArgs(SearchIconClickedEvent, this));
            Focus();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (e.Key == Key.Enter)
            {
                RaiseEvent(new RoutedEventArgs(SearchEvent, this));
            }
        }

        /// <summary>
        /// Largeur désirée : si le conteneur ne donne pas de largeur
        /// (Canvas, colonne Auto, StackPanel...), la largeur désirée
        /// serait celle du texte et le champ grandirait à chaque lettre
        /// tapée. On plafonne à MinWidth (200 par défaut) : le champ
        /// garde sa taille et le texte défile dedans, comme un TextBox
        /// classique dans une grille.
        /// </summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            Size size = base.MeasureOverride(availableSize);

            if (double.IsInfinity(availableSize.Width))
            {
                size.Width = MinWidth;
            }
            return size;
        }

        #endregion

        #region Template

        private Controls.ControlTemplate BuildTemplate()
        {
            WPF.Data.RelativeSource templatedParent =
                new(WPF.Data.RelativeSourceMode.TemplatedParent);

            // Grille racine : DEUX couches superposées.
            // - "glowBorder" : le fond + la bordure du champ (c'est elle
            //   qui porte la lueur néon).
            // - "grid" : le contenu (loupe + texte + X), SANS effet
            //   -> reste net et lisible.
            FrameworkElementFactory rootGrid = new(typeof(Controls.Grid));
            rootGrid.Name = "fieldGrid";

            FrameworkElementFactory border = new(typeof(Controls.Border));
            border.Name = "glowBorder";
            border.SetBinding(
                Controls.Border.BackgroundProperty,
                new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.BorderBrushProperty,
                new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.BorderThicknessProperty,
                new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.CornerRadiusProperty,
                new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });

            // Grille de contenu : [loupe | texte | X].
            // Marge = le Padding du contrôle (rien ne touche les coins arrondis).
            FrameworkElementFactory grid = new(typeof(Controls.Grid));
            grid.SetBinding(
                FrameworkElement.MarginProperty,
                new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });

            FrameworkElementFactory colIcon = new(typeof(ColumnDefinition));
            colIcon.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
            FrameworkElementFactory colText = new(typeof(ColumnDefinition));
            colText.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
            FrameworkElementFactory colClear = new(typeof(ColumnDefinition));
            colClear.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
            grid.AppendChild(colIcon);
            grid.AppendChild(colText);
            grid.AppendChild(colClear);

            // Bouton loupe : comme le bouton effacer — un vrai bouton
            // (28x28, rond), cliquable, avec un fond de survol. L'image
            // intégrée en base64 (noire, 512x512, teintée en code par
            // IconColor — voir RefreshSearchIcon) est son Contenu.
            // Rendu net : HighQuality, comme l'œil.
            FrameworkElementFactory searchButton = new(typeof(Controls.Button));
            searchButton.Name = "searchButton";
            searchButton.SetValue(Controls.Grid.ColumnProperty, 0);
            searchButton.SetValue(FrameworkElement.FocusableProperty, false);
            searchButton.SetValue(FrameworkElement.WidthProperty, 28.0);
            searchButton.SetValue(FrameworkElement.HeightProperty, 28.0);
            searchButton.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            searchButton.SetValue(FrameworkElement.MarginProperty, new Thickness(2, 0, 6, 0));
            searchButton.SetValue(FrameworkElement.CursorProperty, System.Windows.Input.Cursors.Hand);
            searchButton.SetValue(Controls.Control.TemplateProperty, BuildSearchButtonTemplate());
            FrameworkElementFactory searchImage = new(typeof(Controls.Image));
            searchImage.Name = "searchImage";
            searchImage.SetValue(FrameworkElement.WidthProperty, 16.0);
            searchImage.SetValue(FrameworkElement.HeightProperty, 16.0);
            searchImage.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
            searchImage.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            searchImage.SetValue(Controls.Image.StretchProperty, Stretch.Uniform);
            searchImage.SetValue(RenderOptions.BitmapScalingModeProperty, BitmapScalingMode.HighQuality);
            searchButton.AppendChild(searchImage);

            // Texte d'aide : visible seulement quand le champ est vide
            // (trigger sur Text = ""). Ne capte pas les clics : on peut
            // cliquer "à travers" pour mettre le focus dans le champ.
            FrameworkElementFactory watermark = new(typeof(Controls.TextBlock));
            watermark.Name = "watermark";
            watermark.SetValue(Controls.Grid.ColumnProperty, 1);
            watermark.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            watermark.SetValue(UIElement.IsHitTestVisibleProperty, false);
            watermark.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
            // Toujours un peu transparente (0,6), comme un vrai placeholder :
            // la couleur se choisit avec WatermarkColor, la transparence est fixe.
            watermark.SetValue(UIElement.OpacityProperty, 0.6);
            watermark.SetBinding(
                Controls.TextBlock.TextProperty,
                new WPF.Data.Binding(nameof(Watermark)) { RelativeSource = templatedParent });
            watermark.SetBinding(
                Controls.TextBlock.ForegroundProperty,
                new WPF.Data.Binding(nameof(WatermarkColor)) { RelativeSource = templatedParent });
            watermark.SetBinding(
                Controls.TextBlock.FontSizeProperty,
                new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });
            // Aligné avec le curseur : le texte est décalé d'un Padding vers
            // la droite (le champ applique son Padding deux fois : une fois
            // par la marge du modèle, une fois en interne), alors que le
            // watermark n'en a qu'un. On lui ajoute donc un Padding à gauche
            // égal au Padding du champ, sinon le curseur tombe au milieu de
            // la première lettre du texte d'aide.
            watermark.SetBinding(
                Controls.TextBlock.PaddingProperty,
                new WPF.Data.Binding("Padding.Left")
                {
                    RelativeSource = templatedParent,
                    Converter = new DoubleToLeftMarginConverter()
                });

            // PART_ContentHost : partie obligatoire de TextBoxBase.
            // C'est ce ScrollViewer qui affiche et édite le texte.
            FrameworkElementFactory scroll = new(typeof(Controls.ScrollViewer));
            scroll.Name = "PART_ContentHost";
            scroll.SetValue(Controls.Grid.ColumnProperty, 1);
            scroll.SetValue(FrameworkElement.FocusableProperty, false);

            // Bouton effacer : un X, sans focus (le focus reste dans le champ).
            FrameworkElementFactory clearButton = new(typeof(Controls.Button));
            clearButton.Name = "clearButton";
            clearButton.SetValue(Controls.Grid.ColumnProperty, 2);
            clearButton.SetValue(FrameworkElement.FocusableProperty, false);
            clearButton.SetValue(FrameworkElement.WidthProperty, 28.0);
            clearButton.SetValue(FrameworkElement.HeightProperty, 28.0);
            clearButton.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            clearButton.SetValue(Controls.Control.TemplateProperty, BuildClearButtonTemplate());
            // Contenu du bouton : l'image du X intégrée en base64 (noire,
            // 512x512, teintée en code par ClearIconColor — voir
            // RefreshClearIcon). Rendu net : HighQuality, comme l'œil.
            FrameworkElementFactory clearImage = new(typeof(Controls.Image));
            clearImage.Name = "clearImage";
            clearImage.SetValue(FrameworkElement.WidthProperty, 14.0);
            clearImage.SetValue(FrameworkElement.HeightProperty, 14.0);
            clearImage.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
            clearImage.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            clearImage.SetValue(Controls.Image.StretchProperty, Stretch.Uniform);
            clearImage.SetValue(RenderOptions.BitmapScalingModeProperty, BitmapScalingMode.HighQuality);
            clearButton.AppendChild(clearImage);

            grid.AppendChild(searchButton);
            grid.AppendChild(watermark);
            grid.AppendChild(scroll);
            grid.AppendChild(clearButton);
            rootGrid.AppendChild(border);
            rootGrid.AppendChild(grid);

            Controls.ControlTemplate template = new(typeof(SearchBoxCustom));
            template.VisualTree = rootGrid;

            // Focus clavier : bordure FocusedBorderBrush, ou BorderBrush si non définie.
            Trigger focusTrigger = new()
            {
                Property = UIElement.IsKeyboardFocusWithinProperty,
                Value = true
            };
            MultiBinding focusBinding = new() { Converter = new FirstNonNullBrushConverter() };
            focusBinding.Bindings.Add(new WPF.Data.Binding(nameof(FocusedBorderBrush)) { RelativeSource = templatedParent });
            focusBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
            focusTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BorderBrushProperty,
                TargetName = "glowBorder",
                Value = focusBinding
            });
            template.Triggers.Add(focusTrigger);

            // Champ vide : le X disparaît, le texte d'aide apparaît.
            Trigger emptyTrigger = new()
            {
                Property = TextProperty,
                Value = ""
            };
            emptyTrigger.Setters.Add(new Setter
            {
                Property = UIElement.VisibilityProperty,
                TargetName = "clearButton",
                Value = Visibility.Collapsed
            });
            emptyTrigger.Setters.Add(new Setter
            {
                Property = UIElement.VisibilityProperty,
                TargetName = "watermark",
                Value = Visibility.Visible
            });
            template.Triggers.Add(emptyTrigger);

            // Désactivé : champ estompé.
            Trigger disabledTrigger = new()
            {
                Property = UIElement.IsEnabledProperty,
                Value = false
            };
            disabledTrigger.Setters.Add(new Setter
            {
                Property = UIElement.OpacityProperty,
                TargetName = "fieldGrid",
                Value = 0.5
            });
            template.Triggers.Add(disabledTrigger);

            return template;
        }

        /// <summary>
        /// Template du bouton effacer : fond transparent, léger voile
        /// blanc au survol (comme le bouton œil). Le X est le Contenu
        /// du bouton, affiché par le ContentPresenter.
        /// </summary>
        private static Controls.ControlTemplate BuildClearButtonTemplate()
        {
            FrameworkElementFactory border = new(typeof(Controls.Border));
            border.Name = "clearButtonBorder";
            border.SetValue(Controls.Border.BackgroundProperty, Media.Brushes.Transparent);
            // Ronde (cercle) : le bouton fait 28x28, CornerRadius 1000 =
            // complètement arrondi. Le fond de survol est posé en code
            // (RefreshClearButtonBackground), pas par un trigger, pour
            // qu'on puisse le changer avec ClearIconHoverBackground.
            border.SetValue(Controls.Border.CornerRadiusProperty, new CornerRadius(1000));

            // NOTE : "Content" en chaîne, pas nameof(Content) : la classe
            // SearchBoxCustom n'a pas de propriété Content (c'est le Button,
            // le TemplatedParent de ce template, qui l'a).
            FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
            presenter.SetBinding(
                Controls.ContentPresenter.ContentProperty,
                new WPF.Data.Binding("Content")
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
            presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

            border.AppendChild(presenter);

            Controls.ControlTemplate template = new(typeof(Controls.Button));
            template.VisualTree = border;

            return template;
        }

        /// <summary>
        /// Template du bouton loupe : comme le bouton effacer — fond
        /// transparent, bordure ronde (cercle, 28x28). La loupe est le
        /// Contenu du bouton, affiché par le ContentPresenter. Le fond
        /// de survol est posé en code (RefreshSearchButtonBackground)
        /// pour qu'on puisse le changer avec SearchIconHoverBackground.
        /// </summary>
        private static Controls.ControlTemplate BuildSearchButtonTemplate()
        {
            FrameworkElementFactory border = new(typeof(Controls.Border));
            border.Name = "searchButtonBorder";
            border.SetValue(Controls.Border.BackgroundProperty, Media.Brushes.Transparent);
            border.SetValue(Controls.Border.CornerRadiusProperty, new CornerRadius(1000));

            FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
            presenter.SetBinding(
                Controls.ContentPresenter.ContentProperty,
                new WPF.Data.Binding("Content")
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
            presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

            border.AppendChild(presenter);

            Controls.ControlTemplate template = new(typeof(Controls.Button));
            template.VisualTree = border;

            return template;
        }

        #endregion
    }

    #endregion

    /// <summary>
    /// Symboles des boutons +/− du NumericUpDownCustom. Comme Visibility
    /// en WPF : des options prédéfinies, pas du texte libre (les triangles
    /// ne se tapent pas facilement au clavier).
    /// Triangles = "▲" / "▼" (défaut), PlusMinus = "+" / "-",
    /// Chevrons = "˄" / "˅", Arrows = "↑" / "↓".
    /// </summary>
    public enum StepSymbols
    {
        Triangles,
        PlusMinus,
        Chevrons,
        Arrows
    }

    /// <summary>
    /// Position de l'icône du ButtonCustom par rapport au texte
    /// (comme Visibility en WPF : des options prédéfinies).
    /// </summary>
    public enum IconPosition
    {
        Left,
        Right
    }

    /// <summary>
    /// Force d'un mot de passe (PasswordRevealCustom.Strength). 4 niveaux,
    /// du plus faible au plus fort — comparables avec &gt;= pour vérifier
    /// une norme (ex. : Strength &gt;= PasswordStrength.Good).
    /// </summary>
    public enum PasswordStrength
    {
        Weak,    // Faible : 1 segment (rouge)
        Fair,    // Moyen : 2 segments (orange)
        Good,    // Bon : 3 segments (jaune-vert)
        Strong   // Fort : 4 segments (vert)
    }

    /// <summary>
    /// Position de la barre d'onglets du TabControlCustom
    /// (comme Visibility en WPF : des options prédéfinies, pas du texte libre).
    /// </summary>
    public enum TabPosition
    {
        Top,    // Onglets en haut (défaut)
        Bottom, // Onglets en bas
        Left,   // Onglets à gauche (verticaux)
        Right   // Onglets à droite (verticaux)
    }

    /// <summary>
    /// Sens dans lequel le contenu de l'ExpanderCustom se déplie
    /// (comme Visibility en WPF : des options prédéfinies).
    /// Down = le contenu s'ouvre sous l'en-tête (défaut),
    /// Up = le contenu s'ouvre au-dessus de l'en-tête.
    /// </summary>
    public enum ExpandDirection
    {
        Down,
        Up
    }

    #region NumericUpDownCustom

    /// <summary>
    /// Champ nombre avec boutons + / − (maintenir le bouton = répétition)
    /// et molette de la souris. Value est un double (avec Increment = 1
    /// par défaut, il se comporte comme un entier). Le texte est validé
    /// à la sortie du champ ou sur Entrée : un texte non numérique
    /// restaure la dernière valeur. Les flèches Haut/Bas du clavier
    /// incrémentent / décrémentent aussi.
    /// </summary>
    public class NumericUpDownCustom : Control
    {
        #region Dependency Properties

        /// <summary>
        /// Valeur courante. Bornée entre Minimum et Maximum.
        /// </summary>
        public static readonly DependencyProperty ValueProperty =
            DependencyProperty.Register(
                nameof(Value),
                typeof(double),
                typeof(NumericUpDownCustom),
                new PropertyMetadata(0.0, OnValueChanged));

        /// <summary>
        /// Valeur minimale. Défaut : 0.
        /// </summary>
        public static readonly DependencyProperty MinimumProperty =
            DependencyProperty.Register(
                nameof(Minimum),
                typeof(double),
                typeof(NumericUpDownCustom),
                new PropertyMetadata(0.0, OnRangeChanged));

        /// <summary>
        /// Valeur maximale. Défaut : 100.
        /// </summary>
        public static readonly DependencyProperty MaximumProperty =
            DependencyProperty.Register(
                nameof(Maximum),
                typeof(double),
                typeof(NumericUpDownCustom),
                new PropertyMetadata(100.0, OnRangeChanged));

        /// <summary>
        /// Pas des boutons + / −, de la molette et des flèches. Défaut : 1.
        /// </summary>
        public static readonly DependencyProperty IncrementProperty =
            DependencyProperty.Register(
                nameof(Increment),
                typeof(double),
                typeof(NumericUpDownCustom),
                new PropertyMetadata(1.0));

        /// <summary>
        /// Format d'affichage de la valeur (ex. : "0.00" pour 2 décimales,
        /// "C2" pour un prix, "0' %'" pour un pourcentage). Null = nombre brut.
        /// C'est de l'affichage seulement : quand on tape, on tape le nombre
        /// brut (ex. : 9,99, pas 9,99 €).
        /// </summary>
        public static readonly DependencyProperty FormatProperty =
            DependencyProperty.Register(
                nameof(Format),
                typeof(string),
                typeof(NumericUpDownCustom),
                new PropertyMetadata(null, OnFormatChanged));

        private static void OnFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is NumericUpDownCustom control) control.SyncTextFromValue();
        }

        /// <summary>
        /// Texte affiché AVANT le nombre (ex. : "$", "≈"). Null (défaut) =
        /// rien. C'est de l'affichage seulement : quand on tape, on tape
        /// juste le nombre, le préfixe n'est pas dans le champ.
        /// </summary>
        public static readonly DependencyProperty PrefixProperty =
            DependencyProperty.Register(
                nameof(Prefix),
                typeof(string),
                typeof(NumericUpDownCustom),
                new PropertyMetadata(null, OnAffixChanged));

        public string? Prefix
        {
            get => (string?)GetValue(PrefixProperty);
            set => SetValue(PrefixProperty, value);
        }

        /// <summary>
        /// Texte affiché APRÈS le nombre (ex. : "kg", " %", " €"). Null
        /// (défaut) = rien. Affichage seulement : quand on tape, on tape
        /// juste le nombre, le suffixe n'est pas dans le champ.
        /// </summary>
        public static readonly DependencyProperty SuffixProperty =
            DependencyProperty.Register(
                nameof(Suffix),
                typeof(string),
                typeof(NumericUpDownCustom),
                new PropertyMetadata(null, OnAffixChanged));

        public string? Suffix
        {
            get => (string?)GetValue(SuffixProperty);
            set => SetValue(SuffixProperty, value);
        }

        private static void OnAffixChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is NumericUpDownCustom control) control.RefreshAffixes();
        }

        // Cache le préfixe / le suffixe quand il est vide (sinon il prend
        // de la place, même vide, à cause de sa marge).
        private void RefreshAffixes()
        {
            if (_prefixText != null)
                _prefixText.Visibility = string.IsNullOrEmpty(Prefix)
                    ? Visibility.Collapsed : Visibility.Visible;
            if (_suffixText != null)
                _suffixText.Visibility = string.IsNullOrEmpty(Suffix)
                    ? Visibility.Collapsed : Visibility.Visible;
        }

        /// <summary>
        /// Symboles des boutons +/−. Défaut : Triangles ("▲" / "▼").
        /// PlusMinus = "+" / "-", Chevrons = "˄" / "˅", Arrows = "↑" / "↓".
        /// </summary>
        public static readonly DependencyProperty SymbolsProperty =
            DependencyProperty.Register(
                nameof(Symbols),
                typeof(StepSymbols),
                typeof(NumericUpDownCustom),
                new PropertyMetadata(StepSymbols.Triangles, OnSymbolsChanged));

        public StepSymbols Symbols
        {
            get => (StepSymbols)GetValue(SymbolsProperty);
            set => SetValue(SymbolsProperty, value);
        }

        private static void OnSymbolsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is NumericUpDownCustom control) control.SyncSymbols();
        }

        /// <summary>
        /// Coins arrondis du champ. 0 = rectangle vif.
        /// </summary>
        public static readonly DependencyProperty CornerRadiusProperty =
            DependencyProperty.Register(
                nameof(CornerRadius),
                typeof(CornerRadius),
                typeof(NumericUpDownCustom),
                new PropertyMetadata(new CornerRadius(10)));

        /// <summary>
        /// Couleur de la bordure quand le champ a le focus (clavier).
        /// null (défaut) = garde BorderBrush.
        /// </summary>
        public static readonly DependencyProperty FocusedBorderBrushProperty =
            DependencyProperty.Register(
                nameof(FocusedBorderBrush),
                typeof(Brush),
                typeof(NumericUpDownCustom),
                new PropertyMetadata(null));

        /// <summary>
        /// Les boutons + / − sont-ils visibles ? Vrai par défaut (comportement
        /// actuel). Faux = juste le champ (molette et clavier seulement).
        /// </summary>
        public static readonly DependencyProperty ShowUpDownButtonsProperty =
            DependencyProperty.Register(
                nameof(ShowUpDownButtons),
                typeof(bool),
                typeof(NumericUpDownCustom),
                new PropertyMetadata(true, OnStepButtonsChanged));

        public bool ShowUpDownButtons
        {
            get => (bool)GetValue(ShowUpDownButtonsProperty);
            set => SetValue(ShowUpDownButtonsProperty, value);
        }

        /// <summary>
        /// La molette de la souris change-t-elle la valeur ? Vrai par défaut.
        /// Faux = la molette est ignorée ici (elle défile la page au lieu de
        /// changer le nombre) — "équitable" quand on cache les boutons.
        /// </summary>
        public static readonly DependencyProperty IsMouseWheelEnabledProperty =
            DependencyProperty.Register(
                nameof(IsMouseWheelEnabled),
                typeof(bool),
                typeof(NumericUpDownCustom),
                new PropertyMetadata(true));

        public bool IsMouseWheelEnabled
        {
            get => (bool)GetValue(IsMouseWheelEnabledProperty);
            set => SetValue(IsMouseWheelEnabledProperty, value);
        }

        /// <summary>
        /// Les boutons + / − n'apparaissent que quand la souris survole le
        /// champ (et disparaissent quand elle part). Faux par défaut (les
        /// boutons sont toujours visibles si ShowUpDownButtons est vrai).
        /// </summary>
        public static readonly DependencyProperty ShowButtonsOnHoverProperty =
            DependencyProperty.Register(
                nameof(ShowButtonsOnHover),
                typeof(bool),
                typeof(NumericUpDownCustom),
                new PropertyMetadata(false, OnStepButtonsChanged));

        public bool ShowButtonsOnHover
        {
            get => (bool)GetValue(ShowButtonsOnHoverProperty);
            set => SetValue(ShowButtonsOnHoverProperty, value);
        }

        private static void OnStepButtonsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is NumericUpDownCustom control) control.RefreshStepButtons();
        }

        public static readonly DependencyProperty NeonProperty =
            DependencyProperty.Register(
                nameof(Neon),
                typeof(bool),
                typeof(NumericUpDownCustom),
                new PropertyMetadata(false, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonRadiusProperty =
            DependencyProperty.Register(
                nameof(NeonRadius),
                typeof(double),
                typeof(NumericUpDownCustom),
                new PropertyMetadata(20.0, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonColorProperty =
            DependencyProperty.Register(
                nameof(NeonColor),
                typeof(Media.Color),
                typeof(NumericUpDownCustom),
                new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));
        #endregion

        #region Propriétés

        public double Value
        {
            get => (double)GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }

        public double Minimum
        {
            get => (double)GetValue(MinimumProperty);
            set => SetValue(MinimumProperty, value);
        }

        public double Maximum
        {
            get => (double)GetValue(MaximumProperty);
            set => SetValue(MaximumProperty, value);
        }

        public double Increment
        {
            get => (double)GetValue(IncrementProperty);
            set => SetValue(IncrementProperty, value);
        }

        public string? Format
        {
            get => (string?)GetValue(FormatProperty);
            set => SetValue(FormatProperty, value);
        }

        public CornerRadius CornerRadius
        {
            get => (CornerRadius)GetValue(CornerRadiusProperty);
            set => SetValue(CornerRadiusProperty, value);
        }

        public Brush FocusedBorderBrush
        {
            get => (Brush)GetValue(FocusedBorderBrushProperty);
            set => SetValue(FocusedBorderBrushProperty, value);
        }

        public bool Neon
        {
            get => (bool)GetValue(NeonProperty);
            set => SetValue(NeonProperty, value);
        }

        public Media.Color NeonColor
        {
            get => (Media.Color)GetValue(NeonColorProperty);
            set => SetValue(NeonColorProperty, value);
        }

        public double NeonRadius
        {
            get => (double)GetValue(NeonRadiusProperty);
            set => SetValue(NeonRadiusProperty, value);
        }

        #endregion

        #region Champs

        private Controls.TextBox? _valueBox;
        private Controls.TextBlock? _prefixText;
        private Controls.TextBlock? _suffixText;
        private RepeatButton? _upButton;
        private RepeatButton? _downButton;
        private Controls.TextBlock? _upText;
        private Controls.TextBlock? _downText;

        // Bordure du champ, pour la lueur néon (voir RefreshNeon).
        private Border? _glowBorder;

        #endregion

        #region Constructeur

        public NumericUpDownCustom()
        {
            // Mêmes défauts classiques que les mots de passe (fond blanc,
            // bordure grise, taille de base). Posés avec SetCurrentValue :
            // un Style ou une valeur en XAML reprend le dessus normalement.
            SetCurrentValue(BackgroundProperty, Media.Brushes.White);
            SetCurrentValue(BorderBrushProperty, new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FFABADB3")));
            SetCurrentValue(BorderThicknessProperty, new Thickness(1));
            SetCurrentValue(MinWidthProperty, 200.0);
            SetCurrentValue(MinHeightProperty, 32.0);
            SetCurrentValue(PaddingProperty, new Thickness(8, 2, 8, 2));
            SetCurrentValue(VerticalContentAlignmentProperty, VerticalAlignment.Center);
            // Texte noir par défaut : le fond du champ est blanc par défaut,
            // donc le texte (et le curseur, et les points du mot de passe)
            // doit être sombre, sinon il est invisible dans une fenêtre
            // sombre (Foreground clair hérité sur fond blanc). Posé avec
            // SetValue (valeur locale) : SetCurrentValue perd contre
            // l'héritage, il fallait écrire Foreground="Black" en XAML
            // pour le corriger. Un attribut en XAML reprend le dessus
            // (posé après le constructeur) ; un Setter de Style, non.
            SetValue(ForegroundProperty, Media.Brushes.Black);

            Template = BuildTemplate();
            RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
        }

        #endregion

        #region Callbacks

        private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is NumericUpDownCustom c)
            {
                c.ClampValue();
                c.SyncTextFromValue();
            }
        }

        private static void OnRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is NumericUpDownCustom c)
            {
                c.ClampValue();
            }
        }

        private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is NumericUpDownCustom c)
            {
                c.RefreshNeon();
            }
        }

        #endregion

        #region Synchronisation

        // Borne une valeur entre Minimum et Maximum (si les bornes sont
        // inversées, on ne borne pas).
        private double Clamp(double value)
        {
            return (Minimum <= Maximum) ? Math.Clamp(value, Minimum, Maximum) : value;
        }

        private void ClampValue()
        {
            double clamped = Clamp(Value);
            if (clamped != Value)
            {
                Value = clamped; // redéclenche OnValueChanged avec la valeur bornée
            }
        }

        private void SyncTextFromValue()
        {
            if (_valueBox == null) return;
            _valueBox.Text = Format != null
                ? Value.ToString(Format, CultureInfo.CurrentCulture)
                : Value.ToString(CultureInfo.CurrentCulture);
        }

        /// <summary>
        /// Valide le texte tapé : nombre accepté (borné), texte invalide
        /// = retour à la dernière valeur.
        /// </summary>
        private void CommitText()
        {
            if (_valueBox == null) return;
            if (double.TryParse(_valueBox.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out double parsed)
                && double.IsFinite(parsed))
            {
                Value = Clamp(parsed);
            }
            SyncTextFromValue();
        }

        #endregion

        #region Néon (lueur sur la bordure, texte net)

        private void RefreshNeon()
        {
            if (_glowBorder != null)
            {
                NeonHelper.ApplyEffect(_glowBorder, Neon, NeonColor, NeonRadius);
                Effect = null; // pas de double lueur : elle est sur la couche interne
            }
            else
            {
                // Template pas encore appliqué (constructeur) : fallback temporaire
                NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
            }
        }

        #endregion

        #region Template et focus

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            // On se désabonne d'abord (sécurité si le template est réappliqué).
            if (_valueBox != null)
            {
                _valueBox.LostFocus -= ValueBox_LostFocus;
                _valueBox.KeyDown -= ValueBox_KeyDown;
            }
            if (_upButton != null) _upButton.Click -= UpButton_Click;
            if (_downButton != null) _downButton.Click -= DownButton_Click;
            MouseEnter -= Control_MouseEnter;
            MouseLeave -= Control_MouseLeave;

            _valueBox = Template.FindName("valueBox", this) as Controls.TextBox;
            _prefixText = Template.FindName("prefixText", this) as Controls.TextBlock;
            _suffixText = Template.FindName("suffixText", this) as Controls.TextBlock;
            _upButton = Template.FindName("upButton", this) as RepeatButton;
            _downButton = Template.FindName("downButton", this) as RepeatButton;
            _upText = Template.FindName("upText", this) as Controls.TextBlock;
            _downText = Template.FindName("downText", this) as Controls.TextBlock;
            _glowBorder = Template.FindName("glowBorder", this) as Border;

            if (_valueBox != null)
            {
                _valueBox.LostFocus += ValueBox_LostFocus;
                _valueBox.KeyDown += ValueBox_KeyDown;
            }
            if (_upButton != null) _upButton.Click += UpButton_Click;
            if (_downButton != null) _downButton.Click += DownButton_Click;
            // Survol du champ (ShowButtonsOnHover) : branché une fois ici,
            // le gardien est dans RefreshStepButtons.
            MouseEnter += Control_MouseEnter;
            MouseLeave += Control_MouseLeave;

            // État initial : la valeur posée en XAML/code avant le
            // chargement doit remplir le champ.
            SyncTextFromValue();
            SyncSymbols();
            RefreshNeon();
            RefreshStepButtons();
            RefreshAffixes();
        }

        // Met à jour les symboles des boutons selon Symbols.
        private void SyncSymbols()
        {
            if (_upText == null || _downText == null) return;
            switch (Symbols)
            {
                case StepSymbols.PlusMinus:
                    _upText.Text = "+";
                    _downText.Text = "-";
                    break;
                case StepSymbols.Chevrons:
                    _upText.Text = "˄";
                    _downText.Text = "˅";
                    break;
                case StepSymbols.Arrows:
                    _upText.Text = "↑";
                    _downText.Text = "↓";
                    break;
                default: // Triangles
                    _upText.Text = "▲";
                    _downText.Text = "▼";
                    break;
            }
        }

        // Visibilité des boutons + / − selon les 3 propriétés :
        // - ShowUpDownButtons faux = toujours cachés ;
        // - ShowButtonsOnHover vrai = visibles seulement quand la souris
        //   survole le champ (IsMouseOver) ;
        // - sinon (défaut) = toujours visibles.
        private void RefreshStepButtons()
        {
            if (_upButton == null || _downButton == null) return;
            Visibility vis;
            if (!ShowUpDownButtons) vis = Visibility.Collapsed;
            else if (ShowButtonsOnHover) vis = IsMouseOver ? Visibility.Visible : Visibility.Collapsed;
            else vis = Visibility.Visible;
            _upButton.Visibility = vis;
            _downButton.Visibility = vis;
        }

        private void Control_MouseEnter(object sender, MouseEventArgs e)
        {
            RefreshStepButtons();
        }

        private void Control_MouseLeave(object sender, MouseEventArgs e)
        {
            RefreshStepButtons();
        }

        private void UpButton_Click(object sender, RoutedEventArgs e)
        {
            Value = Clamp(Value + Increment);
            FocusValueBox();
        }

        private void DownButton_Click(object sender, RoutedEventArgs e)
        {
            Value = Clamp(Value - Increment);
            FocusValueBox();
        }

        private void ValueBox_LostFocus(object sender, RoutedEventArgs e)
        {
            CommitText();
        }

        private void ValueBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                CommitText();
                e.Handled = true;
            }
            else if (e.Key == Key.Up)
            {
                Value = Clamp(Value + Increment);
                e.Handled = true;
            }
            else if (e.Key == Key.Down)
            {
                Value = Clamp(Value - Increment);
                e.Handled = true;
            }
        }

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            base.OnMouseWheel(e);
            // Molette désactivée : on ne change pas la valeur et on ne
            // marque pas l'événement comme traité, pour que la molette
            // défile la page (le ScrollViewer parent) au lieu du nombre.
            if (!IsMouseWheelEnabled) return;
            Value = Clamp(Value + (e.Delta > 0 ? Increment : -Increment));
            e.Handled = true;
        }

        protected override void OnGotFocus(RoutedEventArgs e)
        {
            base.OnGotFocus(e);
            // Tabulation : le focus arrive sur le contrôle lui-même
            // (le champ interne n'est pas un arrêt Tab) — on le
            // transfère au champ pour pouvoir taper tout de suite.
            FocusValueBox();
        }

        private void FocusValueBox()
        {
            if (_valueBox != null && !_valueBox.IsKeyboardFocused)
            {
                _valueBox.Focus();
            }
        }

        /// <summary>
        /// Largeur désirée : si le conteneur ne donne pas de largeur
        /// (Canvas, colonne Auto, StackPanel...), la largeur désirée
        /// serait celle du texte et le champ grandirait à chaque chiffre
        /// tapé. On plafonne à MinWidth (200 par défaut) : le champ
        /// garde sa taille et le texte défile dedans, comme un TextBox
        /// classique dans une grille.
        /// </summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            Size size = base.MeasureOverride(availableSize);

            if (double.IsInfinity(availableSize.Width))
            {
                size.Width = MinWidth;
            }
            return size;
        }

        #endregion

        #region Template

        private Controls.ControlTemplate BuildTemplate()
        {
            WPF.Data.RelativeSource templatedParent =
                new(WPF.Data.RelativeSourceMode.TemplatedParent);

            // Grille racine : DEUX couches superposées.
            // - "glowBorder" : le fond + la bordure du champ (c'est elle
            //   qui porte la lueur néon).
            // - "grid" : le contenu (champ + boutons), SANS effet
            //   -> reste net et lisible.
            FrameworkElementFactory rootGrid = new(typeof(Controls.Grid));
            rootGrid.Name = "fieldGrid";

            FrameworkElementFactory border = new(typeof(Controls.Border));
            border.Name = "glowBorder";
            border.SetBinding(
                Controls.Border.BackgroundProperty,
                new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.BorderBrushProperty,
                new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.BorderThicknessProperty,
                new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.CornerRadiusProperty,
                new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });

            // Grille de contenu : [champ | boutons].
            // Marge = le Padding du contrôle (rien ne touche les coins arrondis).
            FrameworkElementFactory grid = new(typeof(Controls.Grid));
            grid.SetBinding(
                FrameworkElement.MarginProperty,
                new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });

            FrameworkElementFactory colText = new(typeof(ColumnDefinition));
            colText.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
            FrameworkElementFactory colButtons = new(typeof(ColumnDefinition));
            colButtons.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
            grid.AppendChild(colText);
            grid.AppendChild(colButtons);

            // Champ nombre (vrai TextBox, transparent, sans bordure).
            // Le texte n'est PAS bindé : c'est le code qui le pose
            // (SyncTextFromValue) et le valide (CommitText).
            // Sous-grille : préfixe | valeur | suffixe (3 colonnes).
            FrameworkElementFactory textGrid = new(typeof(Controls.Grid));
            textGrid.SetValue(Controls.Grid.ColumnProperty, 0);
            FrameworkElementFactory colPrefix = new(typeof(ColumnDefinition));
            colPrefix.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
            FrameworkElementFactory colValue = new(typeof(ColumnDefinition));
            colValue.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
            FrameworkElementFactory colSuffix = new(typeof(ColumnDefinition));
            colSuffix.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
            textGrid.AppendChild(colPrefix);
            textGrid.AppendChild(colValue);
            textGrid.AppendChild(colSuffix);

            // Préfixe (ex. : "$") : collé à gauche du nombre.
            FrameworkElementFactory prefixText = new(typeof(Controls.TextBlock));
            prefixText.Name = "prefixText";
            prefixText.SetValue(Controls.Grid.ColumnProperty, 0);
            prefixText.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            prefixText.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 4, 0));
            prefixText.SetBinding(
                Controls.TextBlock.TextProperty,
                new WPF.Data.Binding(nameof(Prefix)) { RelativeSource = templatedParent });
            prefixText.SetBinding(
                Controls.TextBlock.ForegroundProperty,
                new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
            prefixText.SetBinding(
                Controls.TextBlock.FontFamilyProperty,
                new WPF.Data.Binding(nameof(FontFamily)) { RelativeSource = templatedParent });
            prefixText.SetBinding(
                Controls.TextBlock.FontSizeProperty,
                new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });

            // Suffixe (ex. : "kg") : collé à droite du nombre.
            FrameworkElementFactory suffixText = new(typeof(Controls.TextBlock));
            suffixText.Name = "suffixText";
            suffixText.SetValue(Controls.Grid.ColumnProperty, 2);
            suffixText.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            suffixText.SetValue(FrameworkElement.MarginProperty, new Thickness(4, 0, 0, 0));
            suffixText.SetBinding(
                Controls.TextBlock.TextProperty,
                new WPF.Data.Binding(nameof(Suffix)) { RelativeSource = templatedParent });
            suffixText.SetBinding(
                Controls.TextBlock.ForegroundProperty,
                new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
            suffixText.SetBinding(
                Controls.TextBlock.FontFamilyProperty,
                new WPF.Data.Binding(nameof(FontFamily)) { RelativeSource = templatedParent });
            suffixText.SetBinding(
                Controls.TextBlock.FontSizeProperty,
                new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });

            FrameworkElementFactory valueBox = new(typeof(Controls.TextBox));
            valueBox.Name = "valueBox";
            valueBox.SetValue(Controls.Grid.ColumnProperty, 1);
            valueBox.SetValue(Controls.Control.BackgroundProperty, Media.Brushes.Transparent);
            valueBox.SetValue(Controls.Control.BorderThicknessProperty, new Thickness(0));
            valueBox.SetValue(Controls.Control.PaddingProperty, new Thickness(0));
            valueBox.SetValue(KeyboardNavigation.IsTabStopProperty, false);
            valueBox.SetBinding(
                Controls.Control.ForegroundProperty,
                new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
            valueBox.SetBinding(
                Controls.Control.FontFamilyProperty,
                new WPF.Data.Binding(nameof(FontFamily)) { RelativeSource = templatedParent });
            valueBox.SetBinding(
                Controls.Control.FontSizeProperty,
                new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });
            valueBox.SetBinding(
                Controls.Control.FontStyleProperty,
                new WPF.Data.Binding(nameof(FontStyle)) { RelativeSource = templatedParent });
            valueBox.SetBinding(
                Controls.Control.FontWeightProperty,
                new WPF.Data.Binding(nameof(FontWeight)) { RelativeSource = templatedParent });
            valueBox.SetBinding(
                Controls.Control.FontStretchProperty,
                new WPF.Data.Binding(nameof(FontStretch)) { RelativeSource = templatedParent });
            valueBox.SetBinding(
                Controls.Control.VerticalContentAlignmentProperty,
                new WPF.Data.Binding(nameof(VerticalContentAlignment)) { RelativeSource = templatedParent });
            valueBox.SetBinding(
                Controls.Control.HorizontalContentAlignmentProperty,
                new WPF.Data.Binding(nameof(HorizontalContentAlignment)) { RelativeSource = templatedParent });

            // Colonne des boutons : + en haut, − en bas.
            FrameworkElementFactory buttonsGrid = new(typeof(Controls.Grid));
            buttonsGrid.SetValue(Controls.Grid.ColumnProperty, 1);
            buttonsGrid.SetValue(FrameworkElement.WidthProperty, 28.0);

            FrameworkElementFactory rowUp = new(typeof(RowDefinition));
            rowUp.SetValue(RowDefinition.HeightProperty, new GridLength(1, GridUnitType.Star));
            FrameworkElementFactory rowDown = new(typeof(RowDefinition));
            rowDown.SetValue(RowDefinition.HeightProperty, new GridLength(1, GridUnitType.Star));
            buttonsGrid.AppendChild(rowUp);
            buttonsGrid.AppendChild(rowDown);

            // RepeatButton : maintenir le bouton répète le clic.
            FrameworkElementFactory upButton = new(typeof(RepeatButton));
            upButton.Name = "upButton";
            upButton.SetValue(Controls.Grid.RowProperty, 0);
            upButton.SetValue(FrameworkElement.FocusableProperty, false);
            upButton.SetValue(Controls.Control.TemplateProperty, BuildStepButtonTemplate());
            FrameworkElementFactory upText = new(typeof(Controls.TextBlock));
            upText.Name = "upText";
            upText.SetValue(Controls.TextBlock.TextProperty, "▲");
            upText.SetValue(Controls.TextBlock.FontSizeProperty, 9.0);
            upText.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
            upText.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            upText.SetBinding(
                Controls.TextBlock.ForegroundProperty,
                new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
            upButton.AppendChild(upText);

            FrameworkElementFactory downButton = new(typeof(RepeatButton));
            downButton.Name = "downButton";
            downButton.SetValue(Controls.Grid.RowProperty, 1);
            downButton.SetValue(FrameworkElement.FocusableProperty, false);
            downButton.SetValue(Controls.Control.TemplateProperty, BuildStepButtonTemplate());
            FrameworkElementFactory downText = new(typeof(Controls.TextBlock));
            downText.Name = "downText";
            downText.SetValue(Controls.TextBlock.TextProperty, "▼");
            downText.SetValue(Controls.TextBlock.FontSizeProperty, 9.0);
            downText.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
            downText.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            downText.SetBinding(
                Controls.TextBlock.ForegroundProperty,
                new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
            downButton.AppendChild(downText);

            buttonsGrid.AppendChild(upButton);
            buttonsGrid.AppendChild(downButton);

            textGrid.AppendChild(prefixText);
            textGrid.AppendChild(valueBox);
            textGrid.AppendChild(suffixText);
            grid.AppendChild(textGrid);
            grid.AppendChild(buttonsGrid);
            rootGrid.AppendChild(border);
            rootGrid.AppendChild(grid);

            Controls.ControlTemplate template = new(typeof(NumericUpDownCustom));
            template.VisualTree = rootGrid;

            // Focus clavier : bordure FocusedBorderBrush, ou BorderBrush si non définie.
            Trigger focusTrigger = new()
            {
                Property = UIElement.IsKeyboardFocusWithinProperty,
                Value = true
            };
            MultiBinding focusBinding = new() { Converter = new FirstNonNullBrushConverter() };
            focusBinding.Bindings.Add(new WPF.Data.Binding(nameof(FocusedBorderBrush)) { RelativeSource = templatedParent });
            focusBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
            focusTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BorderBrushProperty,
                TargetName = "glowBorder",
                Value = focusBinding
            });
            template.Triggers.Add(focusTrigger);

            // Désactivé : champ estompé.
            Trigger disabledTrigger = new()
            {
                Property = UIElement.IsEnabledProperty,
                Value = false
            };
            disabledTrigger.Setters.Add(new Setter
            {
                Property = UIElement.OpacityProperty,
                TargetName = "fieldGrid",
                Value = 0.5
            });
            template.Triggers.Add(disabledTrigger);

            return template;
        }

        /// <summary>
        /// Template des boutons + / − : fond transparent, léger voile
        /// blanc au survol (comme le bouton œil). La flèche est le
        /// Contenu du bouton, affichée par le ContentPresenter.
        /// </summary>
        private static Controls.ControlTemplate BuildStepButtonTemplate()
        {
            FrameworkElementFactory border = new(typeof(Controls.Border));
            border.Name = "stepButtonBorder";
            border.SetValue(Controls.Border.BackgroundProperty, Media.Brushes.Transparent);

            // NOTE : "Content" en chaîne, pas nameof(Content) : la classe
            // NumericUpDownCustom n'a pas de propriété Content (c'est le
            // RepeatButton, le TemplatedParent de ce template, qui l'a).
            FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
            presenter.SetBinding(
                Controls.ContentPresenter.ContentProperty,
                new WPF.Data.Binding("Content")
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
            presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

            border.AppendChild(presenter);

            Controls.ControlTemplate template = new(typeof(RepeatButton));
            template.VisualTree = border;

            // Survol : léger voile gris (visible sur fond clair : le champ est blanc par défaut).
            Trigger hoverTrigger = new()
            {
                Property = UIElement.IsMouseOverProperty,
                Value = true
            };
            hoverTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BackgroundProperty,
                TargetName = "stepButtonBorder",
                Value = new SolidColorBrush(Color.FromArgb(0x1F, 0x00, 0x00, 0x00))
            });
            template.Triggers.Add(hoverTrigger);

            return template;
        }

        #endregion
    }

    #endregion

    #region ComboBoxCustom

    /// <summary>
    /// Liste déroulante dans le style de la librairie : un champ qui montre
    /// la valeur choisie (ou le Placeholder si rien n'est choisi), une
    /// flèche ▼, et une liste qui se déroule en dessous (Popup).
    /// ItemsSource = la liste, SelectedItem = l'élément choisi (bindable),
    /// DisplayMemberPath = la propriété à afficher (sinon ToString()).
    /// La liste se ferme sur un clic sur un élément, sur Entrée/Échap,
    /// ou sur un clic ailleurs (Popup StaysOpen=false).
    /// </summary>
    public class ComboBoxCustom : Control
    {
        #region Dependency Properties

        /// <summary>
        /// La liste des éléments à proposer.
        /// </summary>
        public static readonly DependencyProperty ItemsSourceProperty =
            DependencyProperty.Register(
                nameof(ItemsSource),
                typeof(System.Collections.IEnumerable),
                typeof(ComboBoxCustom),
                new PropertyMetadata(null, OnItemsSourceChanged));

        /// <summary>
        /// L'élément choisi (null = rien). Bindable dans les deux sens.
        /// </summary>
        public static readonly DependencyProperty SelectedItemProperty =
            DependencyProperty.Register(
                nameof(SelectedItem),
                typeof(object),
                typeof(ComboBoxCustom),
                new PropertyMetadata(null, OnSelectedItemChanged));

        /// <summary>
        /// Couleur de fond de l'élément choisi dans la liste déroulante.
        /// Défaut : cyan (comme ListBoxCustom), lisible sur fond blanc.
        /// </summary>
        public static readonly DependencyProperty SelectedItemBackgroundProperty =
            DependencyProperty.Register(
                nameof(SelectedItemBackground),
                typeof(Brush),
                typeof(ComboBoxCustom),
                new PropertyMetadata(new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#FF00D1FF"))));

        /// <summary>
        /// Couleur du texte de l'élément choisi dans la liste déroulante.
        /// Défaut : noir (lisible sur le fond cyan).
        /// </summary>
        public static readonly DependencyProperty SelectedItemForegroundProperty =
            DependencyProperty.Register(
                nameof(SelectedItemForeground),
                typeof(Brush),
                typeof(ComboBoxCustom),
                new PropertyMetadata(Media.Brushes.Black));

        /// <summary>
        /// Couleur de la bordure de l'élément choisi dans la liste déroulante.
        /// Défaut : cyan (comme ListBoxCustom).
        /// </summary>
        public static readonly DependencyProperty SelectedItemBorderBrushProperty =
            DependencyProperty.Register(
                nameof(SelectedItemBorderBrush),
                typeof(Brush),
                typeof(ComboBoxCustom),
                new PropertyMetadata(new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#FF00D1FF"))));

        /// <summary>
        /// Nom de la propriété à afficher pour chaque élément
        /// (ex. "Nom"). null (défaut) = ToString() de l'élément.
        /// </summary>
        public static readonly DependencyProperty DisplayMemberPathProperty =
            DependencyProperty.Register(
                nameof(DisplayMemberPath),
                typeof(string),
                typeof(ComboBoxCustom),
                new PropertyMetadata(null, OnDisplayMemberPathChanged));

        /// <summary>
        /// La liste est-elle déroulée ? (lecture/écriture en code/XAML).
        /// </summary>
        public static readonly DependencyProperty IsDropDownOpenProperty =
            DependencyProperty.Register(
                nameof(IsDropDownOpen),
                typeof(bool),
                typeof(ComboBoxCustom),
                new PropertyMetadata(false));

        /// <summary>
        /// Le champ est-il éditable : on peut taper dedans pour filtrer
        /// la liste (au lieu de juste la dérouler et choisir). Faux par
        /// défaut (comportement actuel : champ en lecture seule).
        /// </summary>
        public static readonly DependencyProperty IsEditableProperty =
            DependencyProperty.Register(
                nameof(IsEditable),
                typeof(bool),
                typeof(ComboBoxCustom),
                new PropertyMetadata(false, OnEditableChanged));

        public bool IsEditable
        {
            get => (bool)GetValue(IsEditableProperty);
            set => SetValue(IsEditableProperty, value);
        }

        private static void OnEditableChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ComboBoxCustom combo) combo.RefreshEditable();
        }

        /// <summary>
        /// Texte affiché quand rien n'est choisi (ex. "Choisir...").
        /// </summary>
        public static readonly DependencyProperty PlaceholderProperty =
            DependencyProperty.Register(
                nameof(Placeholder),
                typeof(string),
                typeof(ComboBoxCustom),
                new PropertyMetadata("Choisir..."));

        /// <summary>
        /// Couleur du Placeholder. Défaut : gris #FF808080.
        /// </summary>
        public static readonly DependencyProperty PlaceholderColorProperty =
            DependencyProperty.Register(
                nameof(PlaceholderColor),
                typeof(Brush),
                typeof(ComboBoxCustom),
                new PropertyMetadata(new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#FF808080"))));

        /// <summary>
        /// Hauteur max de la liste déroulée (au-delà, elle défile).
        /// Défaut : 200.
        /// </summary>
        public static readonly DependencyProperty MaxDropDownHeightProperty =
            DependencyProperty.Register(
                nameof(MaxDropDownHeight),
                typeof(double),
                typeof(ComboBoxCustom),
                new PropertyMetadata(200.0));

        /// <summary>
        /// Coins arrondis du champ (et de la liste). 0 = rectangle vif.
        /// </summary>
        public static readonly DependencyProperty CornerRadiusProperty =
            DependencyProperty.Register(
                nameof(CornerRadius),
                typeof(CornerRadius),
                typeof(ComboBoxCustom),
                new PropertyMetadata(new CornerRadius(10)));

        /// <summary>
        /// Couleur de la bordure quand le champ a le focus (clavier).
        /// null (défaut) = garde BorderBrush.
        /// </summary>
        public static readonly DependencyProperty FocusedBorderBrushProperty =
            DependencyProperty.Register(
                nameof(FocusedBorderBrush),
                typeof(Brush),
                typeof(ComboBoxCustom),
                new PropertyMetadata(null));

        public static readonly DependencyProperty NeonProperty =
            DependencyProperty.Register(
                nameof(Neon),
                typeof(bool),
                typeof(ComboBoxCustom),
                new PropertyMetadata(false, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonRadiusProperty =
            DependencyProperty.Register(
                nameof(NeonRadius),
                typeof(double),
                typeof(ComboBoxCustom),
                new PropertyMetadata(20.0, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonColorProperty =
            DependencyProperty.Register(
                nameof(NeonColor),
                typeof(Media.Color),
                typeof(ComboBoxCustom),
                new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));
        #endregion

        #region Propriétés

        public System.Collections.IEnumerable ItemsSource
        {
            get => (System.Collections.IEnumerable)GetValue(ItemsSourceProperty);
            set => SetValue(ItemsSourceProperty, value);
        }

        public object SelectedItem
        {
            get => GetValue(SelectedItemProperty);
            set => SetValue(SelectedItemProperty, value);
        }

        public Brush SelectedItemBackground
        {
            get => (Brush)GetValue(SelectedItemBackgroundProperty);
            set => SetValue(SelectedItemBackgroundProperty, value);
        }

        public Brush SelectedItemForeground
        {
            get => (Brush)GetValue(SelectedItemForegroundProperty);
            set => SetValue(SelectedItemForegroundProperty, value);
        }

        public Brush SelectedItemBorderBrush
        {
            get => (Brush)GetValue(SelectedItemBorderBrushProperty);
            set => SetValue(SelectedItemBorderBrushProperty, value);
        }

        public string DisplayMemberPath
        {
            get => (string)GetValue(DisplayMemberPathProperty);
            set => SetValue(DisplayMemberPathProperty, value);
        }

        public bool IsDropDownOpen
        {
            get => (bool)GetValue(IsDropDownOpenProperty);
            set => SetValue(IsDropDownOpenProperty, value);
        }

        public string Placeholder
        {
            get => (string)GetValue(PlaceholderProperty);
            set => SetValue(PlaceholderProperty, value);
        }

        public Brush PlaceholderColor
        {
            get => (Brush)GetValue(PlaceholderColorProperty);
            set => SetValue(PlaceholderColorProperty, value);
        }

        public double MaxDropDownHeight
        {
            get => (double)GetValue(MaxDropDownHeightProperty);
            set => SetValue(MaxDropDownHeightProperty, value);
        }

        public CornerRadius CornerRadius
        {
            get => (CornerRadius)GetValue(CornerRadiusProperty);
            set => SetValue(CornerRadiusProperty, value);
        }

        public Brush FocusedBorderBrush
        {
            get => (Brush)GetValue(FocusedBorderBrushProperty);
            set => SetValue(FocusedBorderBrushProperty, value);
        }

        public bool Neon
        {
            get => (bool)GetValue(NeonProperty);
            set => SetValue(NeonProperty, value);
        }

        public Media.Color NeonColor
        {
            get => (Media.Color)GetValue(NeonColorProperty);
            set => SetValue(NeonColorProperty, value);
        }

        public double NeonRadius
        {
            get => (double)GetValue(NeonRadiusProperty);
            set => SetValue(NeonRadiusProperty, value);
        }

        #endregion

        #region Champs

        private Controls.Button? _fieldButton;
        private Popup? _popup;
        private Controls.ListBox? _listBox;
        private Controls.TextBlock? _displayText;
        private Controls.TextBox? _editBox;
        private Controls.TextBlock? _editWatermark;
        private bool _isUpdatingEditBox;

        // Bordure du champ, pour la lueur néon (voir RefreshNeon).
        private Border? _glowBorder;

        // Dernière position du contrôle à l'écran (pour faire suivre la liste).
        private Point _dernierePosition;

        #endregion

        #region Constructeur

        public ComboBoxCustom()
        {
            // Mêmes défauts classiques que les autres champs (fond blanc,
            // bordure grise, taille de base). Posés avec SetCurrentValue :
            // un Style ou une valeur en XAML reprend le dessus normalement.
            SetCurrentValue(BackgroundProperty, Media.Brushes.White);
            SetCurrentValue(BorderBrushProperty, new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FFABADB3")));
            SetCurrentValue(BorderThicknessProperty, new Thickness(1));
            SetCurrentValue(MinWidthProperty, 200.0);
            SetCurrentValue(MinHeightProperty, 32.0);
            SetCurrentValue(PaddingProperty, new Thickness(8, 2, 8, 2));
            SetCurrentValue(VerticalContentAlignmentProperty, VerticalAlignment.Center);
            // Texte noir par défaut : le fond du champ est blanc par défaut,
            // donc le texte (et le curseur, et les points du mot de passe)
            // doit être sombre, sinon il est invisible dans une fenêtre
            // sombre (Foreground clair hérité sur fond blanc). Posé avec
            // SetValue (valeur locale) : SetCurrentValue perd contre
            // l'héritage, il fallait écrire Foreground="Black" en XAML
            // pour le corriger. Un attribut en XAML reprend le dessus
            // (posé après le constructeur) ; un Setter de Style, non.
            SetValue(ForegroundProperty, Media.Brushes.Black);

            Template = BuildTemplate();
            RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
        }

        #endregion

        #region Callbacks

        private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ComboBoxCustom c)
            {
                c.RefreshDisplayText();
            }
        }

        private static void OnSelectedItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ComboBoxCustom c)
            {
                c.RefreshDisplayText();
            }
        }

        private static void OnDisplayMemberPathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ComboBoxCustom c)
            {
                c.RefreshDisplayText();
            }
        }

        private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ComboBoxCustom c)
            {
                c.RefreshNeon();
            }
        }

        #endregion

        #region Affichage

        /// <summary>
        /// Texte à afficher pour un élément : la propriété DisplayMemberPath
        /// si elle est définie, sinon ToString().
        /// </summary>
        private string GetDisplayText(object? item)
        {
            if (item == null) return string.Empty;
            if (!string.IsNullOrEmpty(DisplayMemberPath))
            {
                object? value = item.GetType().GetProperty(DisplayMemberPath)?.GetValue(item);
                return value?.ToString() ?? string.Empty;
            }
            return item.ToString() ?? string.Empty;
        }

        /// <summary>
        /// Met à jour le texte du champ : le Placeholder (en gris) si rien
        /// n'est choisi, sinon le texte de l'élément choisi.
        /// </summary>
        private void RefreshDisplayText()
        {
            if (_displayText == null) return;
            if (SelectedItem == null)
            {
                _displayText.Text = Placeholder;
                _displayText.Foreground = PlaceholderColor;
            }
            else
            {
                _displayText.Text = GetDisplayText(SelectedItem);
                _displayText.Foreground = Foreground;
            }
            // En mode éditable, le champ de frappe suit la sélection — sauf
            // pendant que l'utilisateur tape (IsFocused) : on n'écraserait
            // pas sa frappe en cours. Le drapeau _isUpdatingEditBox évite
            // que cette mise à jour relance le filtre (TextChanged).
            // En mode éditable, le champ de frappe suit la sélection — sauf
            // pendant que l'utilisateur tape (IsFocused). Et quand rien n'est
            // choisi, le champ est VIDE : on n'y recopie pas le Placeholder
            // (c'était le bug — le Placeholder se retrouvait écrit en noir
            // dans le champ, par-dessus le watermark gris). Le Placeholder
            // est le travail du watermark, pas du texte du champ.
            if (IsEditable && _editBox != null && !_editBox.IsFocused && !_isUpdatingEditBox)
            {
                _isUpdatingEditBox = true;
                _editBox.Text = SelectedItem == null ? string.Empty : _displayText.Text;
                _isUpdatingEditBox = false;
            }
            RefreshEditWatermark();
        }

        // Bascule affichage / frappe selon IsEditable. La marge du champ
        // de frappe laisse 22 px à droite pour la flèche (qui reste
        // cliquable pour dérouler la liste).
        // Watermark du mode éditable : visible seulement quand le champ
        // est éditable ET vide (le Placeholder s'affiche en gris, comme le
        // Watermark du TextBoxCustom).
        private void RefreshEditWatermark()
        {
            if (_editWatermark == null || _editBox == null) return;
            _editWatermark.Visibility = IsEditable && string.IsNullOrEmpty(_editBox.Text)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private void RefreshEditable()
        {
            if (_editBox == null || _displayText == null) return;
            _editBox.Margin = new Thickness(Padding.Left, Padding.Top, Padding.Right + 22, Padding.Bottom);
            if (_editWatermark != null)
                _editWatermark.Margin = new Thickness(Padding.Left, Padding.Top, Padding.Right + 22, Padding.Bottom);
            if (IsEditable)
            {
                _displayText.Visibility = Visibility.Collapsed;
                _editBox.Visibility = Visibility.Visible;
                _isUpdatingEditBox = true;
                _editBox.Text = SelectedItem == null ? string.Empty : GetDisplayText(SelectedItem);
                _isUpdatingEditBox = false;
            }
            else
            {
                _editBox.Visibility = Visibility.Collapsed;
                _displayText.Visibility = Visibility.Visible;
                ClearFilter();
            }
            RefreshEditWatermark();
        }

        // Clic dans le champ de frappe : la liste s'ouvre pour voir les choix.
        private void EditBox_GotFocus(object sender, RoutedEventArgs e)
        {
            if (IsEditable) IsDropDownOpen = true;
        }

        // Frappe : on filtre la liste (contient le texte, insensible à la
        // casse) et on s'assure que la liste est ouverte.
        private void EditBox_TextChanged(object sender, Controls.TextChangedEventArgs e)
        {
            if (!IsEditable || _isUpdatingEditBox) return;
            IsDropDownOpen = true;
            ApplyFilter();
            RefreshEditWatermark();
        }

        // Entrée = valider le premier élément visible (ou celui qui est
        // surligné), Échap = annuler la frappe et refermer, Bas = aller
        // dans la liste pour naviguer aux flèches.
        private void EditBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (!IsEditable || _editBox == null) return;
            if (e.Key == Key.Enter)
            {
                object? choix = _listBox?.SelectedItem ?? FirstVisibleItem();
                if (choix != null) SelectedItem = choix;
                IsDropDownOpen = false;
                Focus();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                _isUpdatingEditBox = true;
                _editBox.Text = SelectedItem == null ? string.Empty : GetDisplayText(SelectedItem);
                _isUpdatingEditBox = false;
                IsDropDownOpen = false;
                Focus();
                e.Handled = true;
            }
            else if (e.Key == Key.Down && IsDropDownOpen)
            {
                _listBox?.Focus();
                e.Handled = true;
            }
        }

        // Premier élément visible (après filtre) : celui qu'Entrée valide
        // quand rien n'est surligné.
        private object? FirstVisibleItem()
        {
            if (_listBox == null) return null;
            foreach (object? item in _listBox.Items)
            {
                if (_listBox.ItemContainerGenerator.ContainerFromItem(item) != null) return item;
                // Sans conteneur généré, l'élément est visible si le filtre
                // ne l'a pas exclu : on reteste le filtre ici.
                if (IsItemVisible(item)) return item;
            }
            return null;
        }

        private bool IsItemVisible(object? item)
        {
            string texte = _editBox?.Text ?? string.Empty;
            if (string.IsNullOrEmpty(texte)) return true;
            return GetDisplayText(item).IndexOf(texte, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // Filtre la vue de la liste sur le texte tapé. Le filtre agit sur
        // la vue par défaut de la collection : il est retiré à la fermeture
        // (Popup_Closed) et quand on repasse en non éditable.
        private void ApplyFilter()
        {
            if (_listBox == null) return;
            System.ComponentModel.ICollectionView? vue =
                WPF.Data.CollectionViewSource.GetDefaultView(_listBox.ItemsSource);
            if (vue == null) return;
            string filtre = _editBox?.Text ?? string.Empty;
            if (string.IsNullOrEmpty(filtre)) vue.Filter = null;
            else vue.Filter = item => IsItemVisible(item);
            vue.Refresh();
        }

        private void ClearFilter()
        {
            if (_listBox == null) return;
            System.ComponentModel.ICollectionView? vue =
                WPF.Data.CollectionViewSource.GetDefaultView(_listBox.ItemsSource);
            if (vue == null) return;
            vue.Filter = null;
            vue.Refresh();
        }

        #endregion

        #region Néon (lueur sur la bordure, texte net)

        private void RefreshNeon()
        {
            if (_glowBorder != null)
            {
                NeonHelper.ApplyEffect(_glowBorder, Neon, NeonColor, NeonRadius);
                Effect = null; // pas de double lueur : elle est sur la couche interne
            }
            else
            {
                // Template pas encore appliqué (constructeur) : fallback temporaire
                NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
            }
        }

        #endregion

        #region Template et événements

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            // On se désabonne d'abord (sécurité si le template est réappliqué).
            if (_fieldButton != null) _fieldButton.Click -= FieldButton_Click;
            if (_popup != null) _popup.Opened -= Popup_Opened;
            if (_popup != null) _popup.Closed -= Popup_Closed;
            if (_listBox != null)
            {
                _listBox.PreviewMouseLeftButtonUp -= ListBox_PreviewMouseLeftButtonUp;
                _listBox.KeyDown -= ListBox_KeyDown;
            }
            if (_editBox != null)
            {
                _editBox.GotFocus -= EditBox_GotFocus;
                _editBox.TextChanged -= EditBox_TextChanged;
                _editBox.KeyDown -= EditBox_KeyDown;
            }

            _fieldButton = Template.FindName("fieldButton", this) as Controls.Button;
            _popup = Template.FindName("popup", this) as Popup;
            _listBox = Template.FindName("listBox", this) as Controls.ListBox;
            _displayText = Template.FindName("displayText", this) as Controls.TextBlock;
            _editBox = Template.FindName("editBox", this) as Controls.TextBox;
            _editWatermark = Template.FindName("editWatermark", this) as Controls.TextBlock;
            _glowBorder = Template.FindName("glowBorder", this) as Border;

            if (_editBox != null)
            {
                _editBox.GotFocus += EditBox_GotFocus;
                _editBox.TextChanged += EditBox_TextChanged;
                _editBox.KeyDown += EditBox_KeyDown;
            }
            RefreshEditable();
            RefreshEditWatermark();

            if (_fieldButton != null) _fieldButton.Click += FieldButton_Click;
            if (_popup != null)
            {
                _popup.PlacementTarget = this;
                _popup.Opened += Popup_Opened;
                _popup.Closed += Popup_Closed;
            }
            if (_listBox != null)
            {
                _listBox.PreviewMouseLeftButtonUp += ListBox_PreviewMouseLeftButtonUp;
                _listBox.KeyDown += ListBox_KeyDown;
                // Style des lignes : couleurs de sélection lisibles (voir
                // BuildDropDownItemStyle) — posé ici, pas dans le template,
                // parce que les bindings ont besoin de ce ComboBox-ci.
                _listBox.ItemContainerStyle = BuildDropDownItemStyle();
            }

            RefreshDisplayText();
            RefreshNeon();
        }

        private void FieldButton_Click(object sender, RoutedEventArgs e)
        {
            IsDropDownOpen = !IsDropDownOpen;
        }

        // La liste vient de s'ouvrir : on donne le focus à la ListBox
        // pour que les flèches naviguent tout de suite.
        private void Popup_Opened(object? sender, EventArgs e)
        {
            // En mode éditable, le focus reste sur le champ de frappe (sinon
            // l'utilisateur ne pourrait pas taper) ; sinon, il va à la liste
            // pour naviguer aux flèches tout de suite.
            if (!IsEditable) _listBox?.Focus();

            // La liste doit suivre le champ quand on défile (un Popup ne le
            // fait pas tout seul : c'est une fenêtre à part). On surveille
            // la position tant que la liste est ouverte.
            _dernierePosition = PointToScreen(new Point(0, 0));
            LayoutUpdated += SuivreCible;
        }

        private void Popup_Closed(object? sender, EventArgs e)
        {
            LayoutUpdated -= SuivreCible;
            // La liste se referme : on retire le filtre pour la prochaine
            // ouverture (tous les éléments reviennent).
            ClearFilter();
        }

        private void SuivreCible(object? sender, EventArgs e)
        {
            if (_popup == null || !_popup.IsOpen) return;

            Point position = PointToScreen(new Point(0, 0));
            if (position != _dernierePosition)
            {
                _dernierePosition = position;
                // Force le Popup à se repositionner sous son champ : on
                // bouge le décalage de 1 px puis on le remet (sans clignotement).
                double decalage = _popup.HorizontalOffset;
                _popup.HorizontalOffset = decalage + 1;
                _popup.HorizontalOffset = decalage;
            }
        }

        // Style des lignes de la liste déroulante : même principe que
        // ListBoxCustom (Border + ContentPresenter + trigger de sélection),
        // mais les couleurs viennent de CE ComboBox-ci (Source = this) :
        // la liste est dans un Popup, un FindAncestor ne traverserait pas
        // sa frontière, et les couleurs par défaut de WPF (bleu clair du
        // système) ne sont pas lisibles sur fond blanc.
        private Style BuildDropDownItemStyle()
        {
            WPF.Data.RelativeSource templatedParent =
                new(WPF.Data.RelativeSourceMode.TemplatedParent);

            Style style = new(typeof(Controls.ListBoxItem));
            style.Setters.Add(new Setter(Controls.ListBoxItem.BackgroundProperty,
                Media.Brushes.Transparent));
            style.Setters.Add(new Setter(Controls.ListBoxItem.BorderThicknessProperty,
                new Thickness(1)));
            style.Setters.Add(new Setter(Controls.ListBoxItem.PaddingProperty,
                new Thickness(8, 6, 8, 6)));
            style.Setters.Add(new Setter(Controls.ListBoxItem.MarginProperty,
                new Thickness(0, 0, 0, 4)));
            style.Setters.Add(new Setter(Controls.ListBoxItem.HorizontalContentAlignmentProperty,
                WPF.HorizontalAlignment.Stretch));

            Controls.ControlTemplate itemTemplate = new(typeof(Controls.ListBoxItem));

            FrameworkElementFactory itemBorder = new(typeof(Controls.Border));
            itemBorder.Name = "itemBorder";
            itemBorder.SetBinding(
                Controls.Border.BackgroundProperty,
                new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
            itemBorder.SetBinding(
                Controls.Border.BorderBrushProperty,
                new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
            itemBorder.SetBinding(
                Controls.Border.BorderThicknessProperty,
                new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });
            // Les lignes suivent le CornerRadius du ComboBox (comme le cadre
            // de la liste) : fini le rectangle dans le rectangle.
            itemBorder.SetBinding(
                Controls.Border.CornerRadiusProperty,
                new WPF.Data.Binding(nameof(CornerRadius)) { Source = this });
            itemBorder.SetBinding(
                Controls.Border.PaddingProperty,
                new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });

            FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
            presenter.SetBinding(
                Controls.ContentPresenter.ContentProperty,
                new WPF.Data.Binding("Content") { RelativeSource = templatedParent });
            presenter.SetBinding(
                Controls.ContentPresenter.ContentTemplateProperty,
                new WPF.Data.Binding("ContentTemplate") { RelativeSource = templatedParent });
            presenter.SetBinding(
                Controls.ContentPresenter.ContentTemplateSelectorProperty,
                new WPF.Data.Binding("ContentTemplateSelector") { RelativeSource = templatedParent });
            presenter.SetBinding(
                Controls.ContentPresenter.HorizontalAlignmentProperty,
                new WPF.Data.Binding(nameof(HorizontalContentAlignment)) { RelativeSource = templatedParent });
            presenter.SetValue(
                Controls.ContentPresenter.VerticalAlignmentProperty,
                VerticalAlignment.Center);

            itemBorder.AppendChild(presenter);
            itemTemplate.VisualTree = itemBorder;

            // Sélectionné : fond + bordure + texte pilotés par les 3
            // propriétés du ComboBox (cyan + texte noir par défaut).
            Trigger selectedTrigger = new()
            {
                Property = Controls.ListBoxItem.IsSelectedProperty,
                Value = true
            };
            selectedTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BackgroundProperty,
                TargetName = "itemBorder",
                Value = new WPF.Data.Binding(nameof(SelectedItemBackground)) { Source = this }
            });
            selectedTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BorderBrushProperty,
                TargetName = "itemBorder",
                Value = new WPF.Data.Binding(nameof(SelectedItemBorderBrush)) { Source = this }
            });
            selectedTrigger.Setters.Add(new Setter
            {
                Property = Controls.Control.ForegroundProperty,
                Value = new WPF.Data.Binding(nameof(SelectedItemForeground)) { Source = this }
            });
            // Survolé : fond bleu très clair + texte noir. Le texte DOIT
            // devenir noir : sinon un texte blanc (ex. : la navigation,
            // Foreground="White" sur fond sombre) resterait blanc sur le
            // fond clair du survol = illisible. Quand la souris part, le
            // texte reprend sa couleur normale (le setter se retire tout
            // seul). La sélection gagne toujours sur le survol (v16) : un
            // élément choisi survolé garde son fond et son texte.
            Trigger hoverTrigger = new()
            {
                Property = UIElement.IsMouseOverProperty,
                Value = true
            };
            hoverTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BackgroundProperty,
                TargetName = "itemBorder",
                Value = new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#FFE5F1FB"))
            });
            hoverTrigger.Setters.Add(new Setter
            {
                Property = Controls.Control.ForegroundProperty,
                Value = Media.Brushes.Black
            });
            itemTemplate.Triggers.Add(hoverTrigger);

            // La sélection gagne sur le survol : quand on survole un élément
            // choisi, c'est son fond (et son texte) qui restent — sinon un
            // texte blanc deviendrait illisible sur le fond clair du survol.
            itemTemplate.Triggers.Add(selectedTrigger);

            style.Setters.Add(new Setter(Controls.Control.TemplateProperty, itemTemplate));

            return style;
        }

        // Clic dans la liste : si c'est sur un élément, on ferme (la
        // sélection est déjà posée par le clic). Un clic dans le vide
        // (sous les éléments) ne ferme pas.
        private void ListBox_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (_listBox == null) return;
            DependencyObject? clicked = e.OriginalSource as DependencyObject;
            if (clicked != null && ItemsControl.ContainerFromElement(_listBox, clicked) != null)
            {
                IsDropDownOpen = false;
                Focus();
            }
        }

        // Entrée = valider la sélection, Échap = fermer sans changer.
        private void ListBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter || e.Key == Key.Escape)
            {
                IsDropDownOpen = false;
                Focus();
                e.Handled = true;
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (!IsDropDownOpen && (e.Key == Key.Down || e.Key == Key.Enter || e.Key == Key.Space))
            {
                IsDropDownOpen = true;
                e.Handled = true;
            }
            else if (IsDropDownOpen && e.Key == Key.Escape)
            {
                IsDropDownOpen = false;
                e.Handled = true;
            }
        }

        /// <summary>
        /// Largeur désirée : si le conteneur ne donne pas de largeur
        /// (Canvas, colonne Auto, StackPanel...), la largeur désirée
        /// serait celle du texte choisi et le champ grandirait avec.
        /// On plafonne à MinWidth (200 par défaut) : le champ garde sa
        /// taille, comme un ComboBox classique dans une grille.
        /// </summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            Size size = base.MeasureOverride(availableSize);

            if (double.IsInfinity(availableSize.Width))
            {
                size.Width = MinWidth;
            }
            return size;
        }

        #endregion

        #region Template

        private Controls.ControlTemplate BuildTemplate()
        {
            WPF.Data.RelativeSource templatedParent =
                new(WPF.Data.RelativeSourceMode.TemplatedParent);

            // Grille racine : DEUX couches superposées.
            // - "glowBorder" : le fond + la bordure du champ (c'est elle
            //   qui porte la lueur néon).
            // - "fieldButton" : le champ cliquable (texte + flèche),
            //   SANS effet -> reste net et lisible.
            // - "popup" : la liste déroulée (fenêtre flottante, ne prend
            //   pas de place dans la mise en page).
            FrameworkElementFactory rootGrid = new(typeof(Controls.Grid));
            rootGrid.Name = "fieldGrid";

            FrameworkElementFactory border = new(typeof(Controls.Border));
            border.Name = "glowBorder";
            border.SetBinding(
                Controls.Border.BackgroundProperty,
                new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.BorderBrushProperty,
                new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.BorderThicknessProperty,
                new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.CornerRadiusProperty,
                new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });

            // Bouton du champ : transparent, il couvre tout le champ.
            // (Le focus reste sur lui : c'est l'arrêt Tab du contrôle.)
            FrameworkElementFactory fieldButton = new(typeof(Controls.Button));
            fieldButton.Name = "fieldButton";
            fieldButton.SetValue(Controls.Control.BackgroundProperty, Media.Brushes.Transparent);
            fieldButton.SetValue(Controls.Control.BorderThicknessProperty, new Thickness(0));
            fieldButton.SetValue(Controls.Control.TemplateProperty, BuildFieldButtonTemplate());

            // Contenu du bouton : [texte choisi | flèche ▼].
            // Marge = le Padding du contrôle (rien ne touche les coins arrondis).
            FrameworkElementFactory contentGrid = new(typeof(Controls.Grid));
            contentGrid.SetBinding(
                FrameworkElement.MarginProperty,
                new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });

            FrameworkElementFactory colText = new(typeof(ColumnDefinition));
            colText.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
            FrameworkElementFactory colArrow = new(typeof(ColumnDefinition));
            colArrow.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
            contentGrid.AppendChild(colText);
            contentGrid.AppendChild(colArrow);

            // Le texte affiché est posé en code (RefreshDisplayText) :
            // Placeholder ou texte de l'élément choisi.
            FrameworkElementFactory displayText = new(typeof(Controls.TextBlock));
            displayText.Name = "displayText";
            displayText.SetValue(Controls.Grid.ColumnProperty, 0);
            displayText.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            displayText.SetBinding(
                Controls.TextBlock.ForegroundProperty,
                new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });

            FrameworkElementFactory arrow = new(typeof(Controls.TextBlock));
            arrow.SetValue(Controls.Grid.ColumnProperty, 1);
            arrow.SetValue(Controls.TextBlock.TextProperty, "▼");
            arrow.SetValue(Controls.TextBlock.FontSizeProperty, 10.0);
            arrow.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            arrow.SetValue(FrameworkElement.MarginProperty, new Thickness(6, 0, 2, 0));
            arrow.SetBinding(
                Controls.TextBlock.ForegroundProperty,
                new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });

            contentGrid.AppendChild(displayText);
            contentGrid.AppendChild(arrow);
            fieldButton.AppendChild(contentGrid);

            rootGrid.AppendChild(border);
            rootGrid.AppendChild(fieldButton);

            // Champ éditable (IsEditable) : un vrai TextBox posé PAR-DESSUS
            // le bouton du champ, dans la zone du texte (il laisse la flèche
            // visible à droite). Caché par défaut (Collapsed) : c'est
            // RefreshEditable qui l'affiche quand IsEditable est vrai.
            // Il est dans la grille racine (pas dans le bouton) pour que le
            // clic et le clavier aillent vraiment au TextBox. La marge
            // (Padding + 22 px à droite pour la flèche) est posée en code.
            FrameworkElementFactory editBox = new(typeof(Controls.TextBox));
            editBox.Name = "editBox";
            editBox.SetValue(Controls.Control.BackgroundProperty, Media.Brushes.Transparent);
            editBox.SetValue(Controls.Control.BorderThicknessProperty, new Thickness(0));
            editBox.SetValue(Controls.Control.PaddingProperty, new Thickness(0));
            editBox.SetValue(FrameworkElement.FocusVisualStyleProperty, null);
            editBox.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            editBox.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Stretch);
            editBox.SetValue(Controls.Control.VerticalContentAlignmentProperty, VerticalAlignment.Center);
            editBox.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
            editBox.SetBinding(
                Controls.Control.ForegroundProperty,
                new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
            editBox.SetBinding(
                Controls.Control.FontSizeProperty,
                new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });
            // Watermark du mode éditable : le Placeholder s'affiche en gris
            // dans le champ de frappe tant qu'il est vide (comme le Watermark
            // du TextBoxCustom). Il est DERIÈRE le champ (ajouté avant) pour
            // que le texte tapé passe toujours dessus, et il ne capte pas
            // les clics : on clique « à travers » pour mettre le focus.
            FrameworkElementFactory editWatermark = new(typeof(Controls.TextBlock));
            editWatermark.Name = "editWatermark";
            editWatermark.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            editWatermark.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Stretch);
            editWatermark.SetValue(UIElement.IsHitTestVisibleProperty, false);
            editWatermark.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
            editWatermark.SetValue(UIElement.OpacityProperty, 0.6);
            editWatermark.SetBinding(
                Controls.TextBlock.TextProperty,
                new WPF.Data.Binding(nameof(Placeholder)) { RelativeSource = templatedParent });
            editWatermark.SetBinding(
                Controls.TextBlock.ForegroundProperty,
                new WPF.Data.Binding(nameof(PlaceholderColor)) { RelativeSource = templatedParent });
            rootGrid.AppendChild(editWatermark);
            rootGrid.AppendChild(editBox);

            // La liste déroulée : une Popup (fenêtre flottante) avec un
            // ListBox dedans. StaysOpen=false : un clic ailleurs la ferme.
            // (Une Popup peut être enfant de la grille du template : elle
            // ne prend pas de place dans la mise en page, elle s'affiche
            // comme une fenêtre séparée.)
            FrameworkElementFactory popup = new(typeof(Popup));
            popup.Name = "popup";
            popup.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
            popup.SetValue(Popup.VerticalOffsetProperty, 2.0);
            popup.SetValue(Popup.StaysOpenProperty, false);
            popup.SetValue(Popup.AllowsTransparencyProperty, true);
            popup.SetBinding(
                Popup.WidthProperty,
                new WPF.Data.Binding(nameof(ActualWidth)) { RelativeSource = templatedParent });
            popup.SetBinding(
                Popup.IsOpenProperty,
                new WPF.Data.Binding(nameof(IsDropDownOpen))
                {
                    RelativeSource = templatedParent,
                    Mode = WPF.Data.BindingMode.TwoWay
                });

            FrameworkElementFactory dropBorder = new(typeof(Controls.Border));
            dropBorder.SetValue(Controls.Border.BackgroundProperty, Media.Brushes.White);
            dropBorder.SetValue(Controls.Border.BorderBrushProperty, new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FFABADB3")));
            dropBorder.SetValue(Controls.Border.BorderThicknessProperty, new Thickness(1));
            dropBorder.SetBinding(
                Controls.Border.CornerRadiusProperty,
                new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });

            FrameworkElementFactory listBox = new(typeof(Controls.ListBox));
            listBox.Name = "listBox";
            listBox.SetValue(Controls.Control.BackgroundProperty, Media.Brushes.Transparent);
            listBox.SetBinding(
                Controls.Control.ForegroundProperty,
                new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
            listBox.SetValue(Controls.Control.BorderThicknessProperty, new Thickness(0));
            listBox.SetBinding(
                Controls.ItemsControl.ItemsSourceProperty,
                new WPF.Data.Binding(nameof(ItemsSource)) { RelativeSource = templatedParent });
            listBox.SetBinding(
                Controls.ItemsControl.DisplayMemberPathProperty,
                new WPF.Data.Binding(nameof(DisplayMemberPath)) { RelativeSource = templatedParent });
            listBox.SetBinding(
                Selector.SelectedItemProperty,
                new WPF.Data.Binding(nameof(SelectedItem))
                {
                    RelativeSource = templatedParent,
                    Mode = WPF.Data.BindingMode.TwoWay
                });
            listBox.SetBinding(
                FrameworkElement.MaxHeightProperty,
                new WPF.Data.Binding(nameof(MaxDropDownHeight)) { RelativeSource = templatedParent });

            dropBorder.AppendChild(listBox);
            popup.AppendChild(dropBorder);
            rootGrid.AppendChild(popup);

            Controls.ControlTemplate template = new(typeof(ComboBoxCustom));
            template.VisualTree = rootGrid;

            // Focus clavier : bordure FocusedBorderBrush, ou BorderBrush si non définie.
            Trigger focusTrigger = new()
            {
                Property = UIElement.IsKeyboardFocusWithinProperty,
                Value = true
            };
            MultiBinding focusBinding = new() { Converter = new FirstNonNullBrushConverter() };
            focusBinding.Bindings.Add(new WPF.Data.Binding(nameof(FocusedBorderBrush)) { RelativeSource = templatedParent });
            focusBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
            focusTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BorderBrushProperty,
                TargetName = "glowBorder",
                Value = focusBinding
            });
            template.Triggers.Add(focusTrigger);

            // Liste déroulée : on garde la bordure de focus tant qu'elle
            // est ouverte (le focus est dans la Popup, donc
            // IsKeyboardFocusWithin ne le voit plus).
            Trigger openTrigger = new()
            {
                Property = IsDropDownOpenProperty,
                Value = true
            };
            MultiBinding openBinding = new() { Converter = new FirstNonNullBrushConverter() };
            openBinding.Bindings.Add(new WPF.Data.Binding(nameof(FocusedBorderBrush)) { RelativeSource = templatedParent });
            openBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
            openTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BorderBrushProperty,
                TargetName = "glowBorder",
                Value = openBinding
            });
            template.Triggers.Add(openTrigger);

            // Désactivé : champ estompé.
            Trigger disabledTrigger = new()
            {
                Property = UIElement.IsEnabledProperty,
                Value = false
            };
            disabledTrigger.Setters.Add(new Setter
            {
                Property = UIElement.OpacityProperty,
                TargetName = "fieldGrid",
                Value = 0.5
            });
            template.Triggers.Add(disabledTrigger);

            return template;
        }

        /// <summary>
        /// Template du bouton du champ : fond transparent, léger voile
        /// blanc au survol (comme le bouton œil). Le contenu (texte +
        /// flèche) est affiché par le ContentPresenter.
        /// </summary>
        private static Controls.ControlTemplate BuildFieldButtonTemplate()
        {
            FrameworkElementFactory border = new(typeof(Controls.Border));
            border.Name = "fieldButtonBorder";
            border.SetValue(Controls.Border.BackgroundProperty, Media.Brushes.Transparent);

            // NOTE : "Content" en chaîne, pas nameof(Content) : la classe
            // ComboBoxCustom n'a pas de propriété Content (c'est le Button,
            // le TemplatedParent de ce template, qui l'a).
            FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
            presenter.SetBinding(
                Controls.ContentPresenter.ContentProperty,
                new WPF.Data.Binding("Content")
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Stretch);
            presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch);

            border.AppendChild(presenter);

            Controls.ControlTemplate template = new(typeof(Controls.Button));
            template.VisualTree = border;

            // Survol : léger voile gris (visible sur fond clair : le champ est blanc par défaut).
            Trigger hoverTrigger = new()
            {
                Property = UIElement.IsMouseOverProperty,
                Value = true
            };
            hoverTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BackgroundProperty,
                TargetName = "fieldButtonBorder",
                Value = new SolidColorBrush(Color.FromArgb(0x1F, 0x00, 0x00, 0x00))
            });
            template.Triggers.Add(hoverTrigger);

            return template;
        }

        #endregion
    }

    #endregion



    #region RadioButtonCustom

    // Bouton radio : un cercle + un libellé à droite. Un seul choix
    // possible dans un groupe : les RadioButtonCustom qui partagent le
    // même GroupName (propriété héritée de RadioButton) se décochent
    // entre eux automatiquement, sans code.
    public class RadioButtonCustom : Controls.RadioButton
    {
        #region Dependency Properties

        public static readonly DependencyProperty BorderHoverProperty =
            DependencyProperty.Register(
                nameof(BorderHover),
                typeof(Brush),
                typeof(RadioButtonCustom),
                new PropertyMetadata(new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#FF2997DE"))));

        public static readonly DependencyProperty CheckColorProperty =
            DependencyProperty.Register(
                nameof(CheckColor),
                typeof(Brush),
                typeof(RadioButtonCustom),
                new PropertyMetadata(Media.Brushes.Black));

        /// <summary>
        /// Diamètre (en px) du cercle. Le point intérieur garde sa taille
        /// fixe de 8 px.
        /// </summary>
        public static readonly DependencyProperty BoxSizeProperty =
            DependencyProperty.Register(
                nameof(BoxSize),
                typeof(double),
                typeof(RadioButtonCustom),
                new PropertyMetadata(16.0, OnBoxSizeChanged));

        /// <summary>
        /// Espacement horizontal (en px) entre le cercle et le libellé.
        /// </summary>
        public static readonly DependencyProperty BoxSpacingProperty =
            DependencyProperty.Register(
                nameof(BoxSpacing),
                typeof(double),
                typeof(RadioButtonCustom),
                new PropertyMetadata(5.0));

        public static readonly DependencyProperty NeonProperty =
            DependencyProperty.Register(
                nameof(Neon),
                typeof(bool),
                typeof(RadioButtonCustom),
                new PropertyMetadata(false, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonRadiusProperty =
            DependencyProperty.Register(
                nameof(NeonRadius),
                typeof(double),
                typeof(RadioButtonCustom),
                new PropertyMetadata(20.0, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonColorProperty =
            DependencyProperty.Register(
                nameof(NeonColor),
                typeof(Media.Color),
                typeof(RadioButtonCustom),
                new PropertyMetadata(
                    (Color)ColorConverter.ConvertFromString("#FF00D1FF"),
                    OnNeonPropertyChanged));

        #endregion

        #region Propriétés

        public Brush BorderHover
        {
            get => (Brush)GetValue(BorderHoverProperty);
            set => SetValue(BorderHoverProperty, value);
        }

        public Brush CheckColor
        {
            get => (Brush)GetValue(CheckColorProperty);
            set => SetValue(CheckColorProperty, value);
        }

        public double BoxSize
        {
            get => (double)GetValue(BoxSizeProperty);
            set => SetValue(BoxSizeProperty, value);
        }

        public double BoxSpacing
        {
            get => (double)GetValue(BoxSpacingProperty);
            set => SetValue(BoxSpacingProperty, value);
        }

        public bool Neon
        {
            get => (bool)GetValue(NeonProperty);
            set => SetValue(NeonProperty, value);
        }

        public Media.Color NeonColor
        {
            get => (Media.Color)GetValue(NeonColorProperty);
            set => SetValue(NeonColorProperty, value);
        }

        public double NeonRadius
        {
            get => (double)GetValue(NeonRadiusProperty);
            set => SetValue(NeonRadiusProperty, value);
        }

        #endregion

        #region Constructeur

        public RadioButtonCustom()
        {
            Template = BuildTemplate();
            // Texte noir par défaut : le libellé héritait la couleur de la
            // fenêtre (claire dans une fenêtre sombre) et devenait illisible
            // sur fond blanc. Posé avec SetValue (valeur locale) :
            // SetCurrentValue perd contre l'héritage. Un attribut en XAML
            // reprend le dessus (posé après) ; un Setter de Style, non.
            SetValue(ForegroundProperty, Media.Brushes.Black);
            // Fond blanc par défaut, en valeur locale comme Foreground
            // (même compromis : un Setter de Style ne reprend pas le
            // dessus, un attribut en XAML oui).
            SetValue(BackgroundProperty, Media.Brushes.White);
            // Bordure grise par défaut + épaisseur 1 : sans ça, le cercle
            // serait invisible (BorderBrush = null et BorderThickness = 0
            // par défaut sur Control). Posés avec SetCurrentValue pour
            // qu'un Style ou un attribut en XAML reprenne le dessus.
            SetCurrentValue(BorderBrushProperty, new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FF808080")));
            SetCurrentValue(BorderThicknessProperty, new Thickness(1));
            RefreshNeon();
        }

        #endregion

        #region Callbacks

        private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is RadioButtonCustom radio)
            {
                radio.RefreshNeon();
            }
        }

        private static void OnBoxSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is RadioButtonCustom c) c.RefreshDotSize();
        }

        // La pastille suit la taille du cercle : diamètre = la moitié de
        // BoxSize (8 px pour un cercle de 16, 12 px pour 24). Posée en code
        // (valeur locale) : rien d'autre ne touche à la taille du point.
        private void RefreshDotSize()
        {
            if (_dot == null) return;
            double taille = BoxSize / 2.0;
            _dot.Width = taille;
            _dot.Height = taille;
        }

        // Note : CheckColor et BorderHover n'ont pas besoin de reconstruire
        // le template à chaque changement : ce sont des bindings dynamiques
        // (voir BuildTemplate).

        #endregion

        #region Néon (lueur sur le cercle, libellé net)

        // La lueur est appliquée sur le cercle ("radioBorder"), pas sur le
        // contrôle entier : le libellé à côté reste net et lisible.
        private Border _glowCircle;
        private WPF.Shapes.Ellipse? _dot;

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            _glowCircle = Template.FindName("radioBorder", this) as Border;
            _dot = Template.FindName("optionDot", this) as WPF.Shapes.Ellipse;
            // La visibilité du point est gérée par le trigger IsChecked
            // (Opacité, comme CheckBoxCustom) : on ne la pose PAS ici en
            // code, sinon la valeur locale bloquerait le trigger et le
            // point ne s'afficherait jamais (c'était le bug : le bouton
            // ne se « cochait » pas).
            RefreshDotSize();
            RefreshNeon();
        }

        private void RefreshNeon()
        {
            if (_glowCircle != null)
            {
                NeonHelper.ApplyEffect(_glowCircle, Neon, NeonColor, NeonRadius);
                Effect = null;
            }
            else
            {
                NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
            }
        }

        #endregion

        #region Template

        private Controls.ControlTemplate BuildTemplate()
        {
            WPF.Data.RelativeSource templatedParent =
                new(WPF.Data.RelativeSourceMode.TemplatedParent);

            // Grille racine : 2 colonnes, le cercle (Auto) + le libellé (Star).
            FrameworkElementFactory grid = new(typeof(Controls.Grid));
            grid.Name = "rootGrid";
            grid.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

            FrameworkElementFactory colCircle = new(typeof(ColumnDefinition));
            colCircle.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
            FrameworkElementFactory colContent = new(typeof(ColumnDefinition));
            colContent.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
            grid.AppendChild(colCircle);
            grid.AppendChild(colContent);

            // Cercle : toujours rond (CornerRadius 1000), taille pilotée
            // par BoxSize (binding dynamique).
            FrameworkElementFactory border = new(typeof(Controls.Border));
            border.Name = "radioBorder";

            border.SetBinding(
                Controls.Border.WidthProperty,
                new WPF.Data.Binding(nameof(BoxSize)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.HeightProperty,
                new WPF.Data.Binding(nameof(BoxSize)) { RelativeSource = templatedParent });

            border.SetBinding(
                Controls.Border.BackgroundProperty,
                new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });

            border.SetBinding(
                Controls.Border.BorderBrushProperty,
                new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });

            border.SetBinding(
                Controls.Border.BorderThicknessProperty,
                new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });

            border.SetValue(Controls.Border.CornerRadiusProperty, new CornerRadius(1000));
            border.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

            // Point intérieur : couleur CheckColor (binding dynamique),
            // taille = BoxSize / 2 (RefreshDotSize), caché tant que le bouton
            // n'est pas coché (trigger IsChecked -> Opacité 1).
            FrameworkElementFactory dot = new(typeof(WPF.Shapes.Ellipse));
            dot.Name = "optionDot";
            // Taille de départ (8 px pour BoxSize 16) : RefreshDotSize
            // la recalcule (BoxSize / 2) au chargement et à chaque changement.
            dot.SetValue(FrameworkElement.WidthProperty, 8.0);
            dot.SetValue(FrameworkElement.HeightProperty, 8.0);
            dot.SetBinding(
                WPF.Shapes.Shape.FillProperty,
                new WPF.Data.Binding(nameof(CheckColor)) { RelativeSource = templatedParent });
            dot.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
            dot.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            // Caché par défaut (Opacité 0, comme la coche de CheckBox) :
            // le trigger IsChecked le rend visible (Opacité 1). Pas de
            // Visibility ici : une valeur locale bloquerait le trigger.
            dot.SetValue(UIElement.OpacityProperty, 0.0);

            border.AppendChild(dot);

            FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
            presenter.SetValue(Controls.Grid.ColumnProperty, 1);

            presenter.SetBinding(
                Controls.ContentPresenter.ContentProperty,
                new WPF.Data.Binding(nameof(Content)) { RelativeSource = templatedParent });

            // Espacement cercle/libellé piloté par BoxSpacing (via converter)
            presenter.SetBinding(
                FrameworkElement.MarginProperty,
                new WPF.Data.Binding(nameof(BoxSpacing))
                {
                    RelativeSource = templatedParent,
                    Converter = new DoubleToLeftMarginConverter()
                });

            presenter.SetValue(
                Controls.ContentPresenter.VerticalAlignmentProperty,
                VerticalAlignment.Center);

            grid.AppendChild(border);
            grid.AppendChild(presenter);

            Controls.ControlTemplate template = new(typeof(RadioButtonCustom));
            template.VisualTree = grid;

            // Coché : affiche le point intérieur.
            Trigger checkedTrigger = new()
            {
                Property = ToggleButton.IsCheckedProperty,
                Value = true
            };
            checkedTrigger.Setters.Add(new Setter
            {
                Property = UIElement.OpacityProperty,
                Value = 1.0,
                TargetName = "optionDot"
            });
            template.Triggers.Add(checkedTrigger);

            // Survol : bordure BorderHover (binding dynamique, pas de snapshot)
            Trigger mouseTrigger = new()
            {
                Property = UIElement.IsMouseOverProperty,
                Value = true
            };
            mouseTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BorderBrushProperty,
                TargetName = "radioBorder",
                Value = new WPF.Data.Binding(nameof(BorderHover))
                {
                    RelativeSource = templatedParent
                }
            });
            template.Triggers.Add(mouseTrigger);

            // Désactivé : contrôle estompé.
            Trigger disabledTrigger = new()
            {
                Property = UIElement.IsEnabledProperty,
                Value = false
            };
            disabledTrigger.Setters.Add(new Setter
            {
                Property = UIElement.OpacityProperty,
                TargetName = "rootGrid",
                Value = 0.5
            });
            template.Triggers.Add(disabledTrigger);

            return template;
        }

        #endregion
    }

    #endregion

    #region ProgressBarCustom

    /// <summary>
    /// Barre de progression custom : une piste + un remplissage + un
    /// pourcentage optionnel centré. Tout est fait en code (pas de
    /// ProgressBar WPF dessous : on contrôle le style à 100 %).
    ///
    /// Utilisation de base (XAML) :
    ///   <custom:ProgressBarCustom Value="42" Maximum="100"
    ///                            ShowPercentage="True" />
    ///   — Value : la progression (0 par défaut, entre Minimum et Maximum).
    ///   — Maximum : la valeur qui correspond à une barre pleine (100 par
    ///     défaut). Ex. : pour un téléchargement, Maximum = taille totale
    ///     en octets, Value = octets déjà reçus.
    ///   — ShowPercentage : True pour afficher "42 %" centré sur la barre
    ///     (faux par défaut : juste la barre, sans texte).
    /// En code : maBarre.Value = 75; — le remplissage suit tout seul.
    /// Le remplissage est recalculé à chaque changement de Value /
    /// Minimum / Maximum et à chaque redimensionnement (SizeChanged).
    /// </summary>
    public class ProgressBarCustom : Control
    {
        #region Dependency Properties

        /// <summary>
        /// Valeur courante (la progression). Entre Minimum et Maximum :
        /// 0 = barre vide, Maximum = barre pleine. Le remplissage suit
        /// tout seul quand elle change (callback -> RefreshFill). Une
        /// valeur hors bornes est juste bornée à l'affichage (la barre
        /// ne déborde pas de la piste).
        /// </summary>
        public static readonly DependencyProperty ValueProperty =
            DependencyProperty.Register(
                nameof(Value),
                typeof(double),
                typeof(ProgressBarCustom),
                new PropertyMetadata(0.0, OnValueChanged));

        private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ProgressBarCustom control) control.RefreshFill();
        }

        /// <summary>
        /// Valeur minimale. Défaut : 0.
        /// </summary>
        public static readonly DependencyProperty MinimumProperty =
            DependencyProperty.Register(
                nameof(Minimum),
                typeof(double),
                typeof(ProgressBarCustom),
                new PropertyMetadata(0.0, OnRangeChanged));

        /// <summary>
        /// Valeur maximale : la valeur qui correspond à une barre pleine.
        /// Défaut : 100.
        /// </summary>
        public static readonly DependencyProperty MaximumProperty =
            DependencyProperty.Register(
                nameof(Maximum),
                typeof(double),
                typeof(ProgressBarCustom),
                new PropertyMetadata(100.0, OnRangeChanged));

        private static void OnRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ProgressBarCustom control) control.RefreshFill();
        }

        /// <summary>
        /// Couleur de la piste (le fond de la barre).
        /// Défaut : gris #FF555555.
        /// </summary>
        public static readonly DependencyProperty TrackBrushProperty =
            DependencyProperty.Register(
                nameof(TrackBrush),
                typeof(Brush),
                typeof(ProgressBarCustom),
                new PropertyMetadata(new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#FF555555"))));

        /// <summary>
        /// Couleur du remplissage. Défaut : cyan #FF00D1FF.
        /// </summary>
        public static readonly DependencyProperty FillBrushProperty =
            DependencyProperty.Register(
                nameof(FillBrush),
                typeof(Brush),
                typeof(ProgressBarCustom),
                new PropertyMetadata(new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#FF00D1FF"))));

        /// <summary>
        /// Coins arrondis de la piste et du remplissage (les deux ont les
        /// mêmes coins, sinon le remplissage dépasserait de la piste).
        /// 0 = rectangle aux coins vifs, petite valeur = coins légèrement
        /// arrondis (défaut : 6), grande valeur = pilule (1000).
        /// </summary>
        public static readonly DependencyProperty CornerRadiusProperty =
            DependencyProperty.Register(
                nameof(CornerRadius),
                typeof(CornerRadius),
                typeof(ProgressBarCustom),
                new PropertyMetadata(new CornerRadius(6)));

        /// <summary>
        /// Affiche le pourcentage centré sur la barre (ex. : "42 %").
        /// Faux par défaut (juste la barre, sans texte).
        /// </summary>
        public static readonly DependencyProperty ShowPercentageProperty =
            DependencyProperty.Register(
                nameof(ShowPercentage),
                typeof(bool),
                typeof(ProgressBarCustom),
                new PropertyMetadata(false, OnShowPercentageChanged));

        private static void OnShowPercentageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ProgressBarCustom control) control.RefreshFill();
        }

        /// <summary>
        /// Couleur du texte du pourcentage. Défaut : noir.
        /// </summary>
        public static readonly DependencyProperty PercentageForegroundProperty =
            DependencyProperty.Register(
                nameof(PercentageForeground),
                typeof(Brush),
                typeof(ProgressBarCustom),
                new PropertyMetadata(Media.Brushes.Black));

        /// <summary>
        /// Hauteur (en px) de la barre. Défaut : 18.
        /// </summary>
        public static readonly DependencyProperty BarHeightProperty =
            DependencyProperty.Register(
                nameof(BarHeight),
                typeof(double),
                typeof(ProgressBarCustom),
                new PropertyMetadata(18.0));

        /// <summary>
        /// Mode indéterminé : quand c'est vrai, un bloc glisse d'un bout
        /// à l'autre de la piste en boucle (on ne connaît pas la durée,
        /// ex. : chargement). Value est ignorée et le pourcentage est
        /// caché. Faux par défaut (mode déterminé : Value / Maximum).
        /// </summary>
        public static readonly DependencyProperty IsIndeterminateProperty =
            DependencyProperty.Register(
                nameof(IsIndeterminate),
                typeof(bool),
                typeof(ProgressBarCustom),
                new PropertyMetadata(false, OnIsIndeterminateChanged));

        private static void OnIsIndeterminateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ProgressBarCustom control) control.RefreshIndeterminate();
        }

        /// <summary>
        /// Largeur du bloc animé en mode indéterminé, en fraction de la
        /// piste (0,4 = 40 % de la largeur). Entre 0,05 et 1.
        /// </summary>
        public static readonly DependencyProperty IndeterminateBlockWidthProperty =
            DependencyProperty.Register(
                nameof(IndeterminateBlockWidth),
                typeof(double),
                typeof(ProgressBarCustom),
                new PropertyMetadata(0.4, OnIndeterminateBlockWidthChanged));

        private static void OnIndeterminateBlockWidthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ProgressBarCustom control) control.RefreshIndeterminate();
        }

        public static readonly DependencyProperty NeonProperty =
            DependencyProperty.Register(
                nameof(Neon),
                typeof(bool),
                typeof(ProgressBarCustom),
                new PropertyMetadata(false, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonColorProperty =
            DependencyProperty.Register(
                nameof(NeonColor),
                typeof(Media.Color),
                typeof(ProgressBarCustom),
                new PropertyMetadata(
                    (Color)ColorConverter.ConvertFromString("#FF00D1FF"),
                    OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonRadiusProperty =
            DependencyProperty.Register(
                nameof(NeonRadius),
                typeof(double),
                typeof(ProgressBarCustom),
                new PropertyMetadata(20.0, OnNeonPropertyChanged));

        private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ProgressBarCustom control) control.RefreshNeon();
        }

        #endregion

        #region Propriétés

        public double Value
        {
            get => (double)GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }

        public double Minimum
        {
            get => (double)GetValue(MinimumProperty);
            set => SetValue(MinimumProperty, value);
        }

        public double Maximum
        {
            get => (double)GetValue(MaximumProperty);
            set => SetValue(MaximumProperty, value);
        }

        public Brush TrackBrush
        {
            get => (Brush)GetValue(TrackBrushProperty);
            set => SetValue(TrackBrushProperty, value);
        }

        public Brush FillBrush
        {
            get => (Brush)GetValue(FillBrushProperty);
            set => SetValue(FillBrushProperty, value);
        }

        public CornerRadius CornerRadius
        {
            get => (CornerRadius)GetValue(CornerRadiusProperty);
            set => SetValue(CornerRadiusProperty, value);
        }

        public bool ShowPercentage
        {
            get => (bool)GetValue(ShowPercentageProperty);
            set => SetValue(ShowPercentageProperty, value);
        }

        public Brush PercentageForeground
        {
            get => (Brush)GetValue(PercentageForegroundProperty);
            set => SetValue(PercentageForegroundProperty, value);
        }

        public double BarHeight
        {
            get => (double)GetValue(BarHeightProperty);
            set => SetValue(BarHeightProperty, value);
        }

        public bool IsIndeterminate
        {
            get => (bool)GetValue(IsIndeterminateProperty);
            set => SetValue(IsIndeterminateProperty, value);
        }

        public double IndeterminateBlockWidth
        {
            get => (double)GetValue(IndeterminateBlockWidthProperty);
            set => SetValue(IndeterminateBlockWidthProperty, value);
        }

        public bool Neon
        {
            get => (bool)GetValue(NeonProperty);
            set => SetValue(NeonProperty, value);
        }

        public Media.Color NeonColor
        {
            get => (Media.Color)GetValue(NeonColorProperty);
            set => SetValue(NeonColorProperty, value);
        }

        public double NeonRadius
        {
            get => (double)GetValue(NeonRadiusProperty);
            set => SetValue(NeonRadiusProperty, value);
        }

        #endregion

        #region Constructeur

        public ProgressBarCustom()
        {
            Template = BuildTemplate();
            // Fond blanc + texte noir par défaut (cohérence avec les autres
            // contrôles). Le fond n'est pas visible (la piste le recouvre),
            // mais il garde le contrôle cohérent dans un Style sombre.
            SetValue(BackgroundProperty, Media.Brushes.White);
            SetValue(ForegroundProperty, Media.Brushes.Black);
            RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
        }

        #endregion

        #region Néon (lueur sur la piste, texte net)

        // La lueur est appliquée sur le Border de la piste ("trackBorder"),
        // PAS sur le contrôle entier : le texte du pourcentage reste net
        // (sinon ClearType désactivé + flou). Le remplissage et le texte
        // sont des frères de la piste (rendus par-dessus) : la lueur ne
        // se voit qu'en halo autour de la barre, c'est ce qu'on veut.
        // Les 3 parties nommées du template (retrouvées au OnApplyTemplate).
        private Border? _trackBorder;
        private Border? _fillBorder;
        private TextBlock? _percentageText;

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            _trackBorder = Template.FindName("trackBorder", this) as Border;
            _fillBorder = Template.FindName("fillBorder", this) as Border;
            _percentageText = Template.FindName("percentageText", this) as TextBlock;

            // On se désabonne d'abord (sécurité si le template est réappliqué).
            SizeChanged -= OnSizeChanged;
            SizeChanged += OnSizeChanged;

            RefreshNeon();
            // Premier calcul du remplissage (ActualWidth est connu ici,
            // et SizeChanged recalculera à chaque redimensionnement).
            RefreshFill();
            // Mode indéterminé : (re)démarre l'animation si besoin.
            RefreshIndeterminate();
        }

        private void RefreshNeon()
        {
            if (_trackBorder != null)
            {
                NeonHelper.ApplyEffect(_trackBorder, Neon, NeonColor, NeonRadius);
                Effect = null; // pas de double lueur : elle est sur la couche interne
            }
            else
            {
                // Template pas encore appliqué (constructeur) : fallback temporaire
                NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
            }
        }

        #endregion

        #region Template

        private Controls.ControlTemplate BuildTemplate()
        {
            FrameworkElementFactory grid = new(typeof(Controls.Grid));

            // Piste : le fond de la barre (c'est elle qui porte le néon).
            FrameworkElementFactory track = new(typeof(Controls.Border));
            track.Name = "trackBorder";
            track.SetBinding(
                Controls.Border.BackgroundProperty,
                new WPF.Data.Binding(nameof(TrackBrush))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            track.SetBinding(
                Controls.Border.CornerRadiusProperty,
                new WPF.Data.Binding(nameof(CornerRadius))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            // La hauteur de la barre vient de BarHeight (18 par défaut).
            track.SetBinding(
                Controls.Border.HeightProperty,
                new WPF.Data.Binding(nameof(BarHeight))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            track.SetValue(FrameworkElement.VerticalAlignmentProperty, WPF.VerticalAlignment.Center);

            // Remplissage : mêmes hauteur et coins que la piste, collé à
            // gauche. Sa largeur est calculée en code (RefreshFill), pas
            // par un binding : elle dépend de ActualWidth, qui n'est connu
            // qu'après le layout (au OnApplyTemplate et au SizeChanged).
            FrameworkElementFactory fill = new(typeof(Controls.Border));
            fill.Name = "fillBorder";
            fill.SetBinding(
                Controls.Border.BackgroundProperty,
                new WPF.Data.Binding(nameof(FillBrush))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            fill.SetBinding(
                Controls.Border.CornerRadiusProperty,
                new WPF.Data.Binding(nameof(CornerRadius))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            fill.SetBinding(
                Controls.Border.HeightProperty,
                new WPF.Data.Binding(nameof(BarHeight))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            fill.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Left);
            fill.SetValue(FrameworkElement.VerticalAlignmentProperty, WPF.VerticalAlignment.Center);

            // Pourcentage : centré sur la barre, caché tant que
            // ShowPercentage est faux (RefreshFill gère le texte + la visibilité).
            FrameworkElementFactory percentage = new(typeof(Controls.TextBlock));
            percentage.Name = "percentageText";
            percentage.SetBinding(
                Controls.TextBlock.ForegroundProperty,
                new WPF.Data.Binding(nameof(PercentageForeground))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            percentage.SetBinding(
                Controls.TextBlock.FontSizeProperty,
                new WPF.Data.Binding(nameof(FontSize))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            percentage.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
            percentage.SetValue(FrameworkElement.VerticalAlignmentProperty, WPF.VerticalAlignment.Center);
            percentage.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);

            grid.AppendChild(track);
            grid.AppendChild(fill);
            grid.AppendChild(percentage);

            Controls.ControlTemplate template = new(typeof(ProgressBarCustom));
            template.VisualTree = grid;

            return template;
        }

        // La largeur a changé : le remplissage (en px) doit suivre.
        private void OnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            RefreshFill();
            // En mode indéterminé, la course du bloc dépend de la largeur :
            // on relance l'animation avec la nouvelle distance.
            if (IsIndeterminate) RefreshIndeterminate();
        }

        // Calcule la largeur du remplissage + le texte du pourcentage.
        // Appelée par les callbacks Value / Minimum / Maximum /
        // ShowPercentage, par le SizeChanged et au OnApplyTemplate.
        private void RefreshFill()
        {
            if (_fillBorder == null) return;

            // Mode indéterminé : le remplissage est piloté par l'animation
            // (RefreshIndeterminate), pas par Value. On cache juste le
            // pourcentage ici.
            if (IsIndeterminate)
            {
                if (_percentageText != null) _percentageText.Visibility = Visibility.Collapsed;
                return;
            }

            // Ratio de progression entre 0 et 1. Maximum == Minimum (ou
            // Maximum < Minimum) : division par 0 impossible -> barre vide.
            double range = Maximum - Minimum;
            double ratio = range <= 0 ? 0 : (Value - Minimum) / range;
            // Une valeur hors bornes (ex. : Value > Maximum) ne doit pas
            // faire déborder le remplissage de la piste.
            ratio = Math.Max(0, Math.Min(1, ratio));

            _fillBorder.Width = ActualWidth * ratio;

            if (_percentageText != null)
            {
                // Arrondi à l'entier le plus proche ("42 %", pas "42,3 %").
                _percentageText.Text = ((int)Math.Round(ratio * 100)).ToString(CultureInfo.InvariantCulture) + " %";
                _percentageText.Visibility = ShowPercentage
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
        }

        #endregion

        #region Indéterminé (bloc animé)

        // Animation du mode indéterminé : un bloc (40 % de la piste par
        // défaut) qui glisse d'un bout à l'autre en boucle. L'animation
        // est créée en code (un Freezable de template serait gelé, RA6.6)
        // et ciblée sur le TranslateTransform du remplissage.
        private Storyboard? _indeterminateStoryboard;
        private TranslateTransform? _fillTransform;

        // (Re)démarre ou arrête l'animation selon IsIndeterminate.
        // Appelée par les callbacks IsIndeterminate /
        // IndeterminateBlockWidth, par OnApplyTemplate et par SizeChanged.
        private void RefreshIndeterminate()
        {
            // On arrête toujours l'ancienne animation d'abord : elle
            // ciblait peut-être l'ancien remplissage (template réappliqué).
            StopIndeterminateAnimation();

            if (!IsIndeterminate)
            {
                // Retour au mode déterminé : le remplissage reprend sa
                // largeur normale (Value / Maximum).
                RefreshFill();
                return;
            }

            if (_fillBorder == null) return;

            // Le bloc fait IndeterminateBlockWidth (0,4 = 40 %) de la piste.
            double blockRatio = Math.Max(0.05, Math.Min(1, IndeterminateBlockWidth));
            double trackWidth = ActualWidth;
            if (trackWidth <= 0) return;

            double blockWidth = trackWidth * blockRatio;
            _fillBorder.Width = blockWidth;

            // Le bloc glisse via son TranslateTransform (le remplissage
            // reste collé à gauche, c'est la translation qui le déplace).
            _fillTransform = new TranslateTransform();
            _fillBorder.RenderTransform = _fillTransform;

            double distance = Math.Max(0, trackWidth - blockWidth);
            DoubleAnimation slide = new(0, distance, new Duration(TimeSpan.FromSeconds(1.2)))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever
            };

            _indeterminateStoryboard = new Storyboard();
            Storyboard.SetTarget(slide, _fillTransform);
            Storyboard.SetTargetProperty(slide, new PropertyPath(TranslateTransform.XProperty));
            _indeterminateStoryboard.Children.Add(slide);
            _indeterminateStoryboard.Begin();
        }

        private void StopIndeterminateAnimation()
        {
            _indeterminateStoryboard?.Stop();
            _indeterminateStoryboard = null;
            if (_fillBorder != null)
            {
                _fillBorder.RenderTransform = null;
            }
            _fillTransform = null;
        }

        #endregion
    }

    #endregion

    #region DatePickerCustom

    /// <summary>
    /// Champ de date dans le style de la librairie : un TextBox (la date
    /// tapée ou affichée, au format DateFormat) + un bouton avec une
    /// icône calendrier qui ouvre un calendrier (Popup) pour choisir
    /// la date à la souris. L'icône est dessinée en code (formes WPF) :
    /// sa couleur se change avec CalendarIconColor (null = Foreground).
    /// SelectedDate = la date choisie (null = rien, bindable dans les
    /// deux sens) ; DisplayDate = le mois affiché quand le calendrier
    /// s'ouvre ; DateFormat = le format d'affichage (défaut
    /// "dd/MM/yyyy") ; Watermark = le texte d'aide quand le champ est
    /// vide ; FirstDayOfWeek = le premier jour du calendrier (lundi).
    /// Le calendrier est un vrai Calendar WPF (pas un calendrier
    /// redessiné) : navigation par mois, flèches clavier, date du jour
    /// mise en évidence.
    /// NOTE — fond avec une image : pas besoin d'une propriété pour le
    /// champ, le Background hérité accepte déjà un ImageBrush (la bordure
    /// découpe l'image à ses coins arrondis, comme les images de piste
    /// du ToggleSwitch) :
    ///   Background = new ImageBrush(new BitmapImage(
    ///       new Uri("pack://application:,,,/Images/fond.png")));
    /// Pour le calendrier (la Popup), c'est CalendarBackground : la même
    /// chose, mais pour le fond derrière le calendrier :
    ///   CalendarBackground = new ImageBrush(new BitmapImage(
    ///       new Uri("pack://application:,,,/Images/fond.png")));
    /// </summary>
    public class DatePickerCustom : Control
    {
        #region Dependency Properties

        /// <summary>
        /// La date choisie (null = rien). Bindable dans les deux sens.
        /// </summary>
        public static readonly DependencyProperty SelectedDateProperty =
            DependencyProperty.Register(
                nameof(SelectedDate),
                typeof(DateTime?),
                typeof(DatePickerCustom),
                new PropertyMetadata(null, OnSelectedDateChanged));

        /// <summary>
        /// Le mois affiché dans le calendrier quand il s'ouvre (la date
        /// elle-même est SelectedDate). Défaut : aujourd'hui (évalué une
        /// fois, au premier chargement de la classe — comme le DatePicker
        /// de WPF).
        /// </summary>
        public static readonly DependencyProperty DisplayDateProperty =
            DependencyProperty.Register(
                nameof(DisplayDate),
                typeof(DateTime),
                typeof(DatePickerCustom),
                new PropertyMetadata(DateTime.Today, OnDisplayDateChanged));

        /// <summary>
        /// Format d'affichage de la date dans le champ (et format
        /// reconnu en priorité quand on tape une date). Défaut :
        /// "dd/MM/yyyy" (ex. : 18/11/2026).
        /// </summary>
        public static readonly DependencyProperty DateFormatProperty =
            DependencyProperty.Register(
                nameof(DateFormat),
                typeof(string),
                typeof(DatePickerCustom),
                new PropertyMetadata("dd/MM/yyyy", OnDateFormatChanged));

        /// <summary>
        /// Texte affiché quand le champ est vide (ex. "Choisir une date...").
        /// </summary>
        public static readonly DependencyProperty WatermarkProperty =
            DependencyProperty.Register(
                nameof(Watermark),
                typeof(string),
                typeof(DatePickerCustom),
                new PropertyMetadata(string.Empty, OnWatermarkChanged));

        /// <summary>
        /// Couleur du Watermark. Défaut : gris #FF808080.
        /// </summary>
        public static readonly DependencyProperty WatermarkColorProperty =
            DependencyProperty.Register(
                nameof(WatermarkColor),
                typeof(Brush),
                typeof(DatePickerCustom),
                new PropertyMetadata(new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#FF808080"))));

        /// <summary>
        /// Coins arrondis du champ (et du cadre du calendrier).
        /// 0 = rectangle vif.
        /// </summary>
        public static readonly DependencyProperty CornerRadiusProperty =
            DependencyProperty.Register(
                nameof(CornerRadius),
                typeof(CornerRadius),
                typeof(DatePickerCustom),
                new PropertyMetadata(new CornerRadius(10)));

        /// <summary>
        /// Couleur de la bordure quand le champ a le focus (clavier).
        /// null (défaut) = garde BorderBrush.
        /// </summary>
        public static readonly DependencyProperty FocusedBorderBrushProperty =
            DependencyProperty.Register(
                nameof(FocusedBorderBrush),
                typeof(Brush),
                typeof(DatePickerCustom),
                new PropertyMetadata(null));

        /// <summary>
        /// Couleur de l'icône calendrier du bouton (dessinée en code).
        /// null (défaut) = la couleur du Foreground. Une image n'est pas
        /// concernée : l'icône est un dessin, pas une image externe.
        /// </summary>
        public static readonly DependencyProperty CalendarIconColorProperty =
            DependencyProperty.Register(
                nameof(CalendarIconColor),
                typeof(Brush),
                typeof(DatePickerCustom),
                new PropertyMetadata(null));

        /// <summary>
        /// Fond du calendrier (la Popup qui s'ouvre). null (défaut) =
        /// blanc. Accepte un ImageBrush pour mettre une image en fond
        /// du calendrier, comme Background le fait pour le champ :
        ///   CalendarBackground = new ImageBrush(new BitmapImage(
        ///       new Uri("pack://application:,,,/Images/fond.png")));
        /// </summary>
        public static readonly DependencyProperty CalendarBackgroundProperty =
            DependencyProperty.Register(
                nameof(CalendarBackground),
                typeof(Brush),
                typeof(DatePickerCustom),
                new PropertyMetadata(null));

        /// <summary>
        /// Premier jour de la semaine dans le calendrier = la PREMIÈRE
        /// COLONNE (à gauche). Monday (défaut) = la semaine commence
        /// lundi : lun. mar. mer. jeu. ven. sam. dim. Sunday = elle
        /// commence dimanche : dim. lun. mar. mer. jeu. ven. sam.
        /// En français, lundi est déjà le premier jour par défaut, donc
        /// avec le défaut on ne voit pas de différence — c'est pour ça
        /// qu'on a l'impression que ça ne fait rien. Pour voir l'effet,
        /// essaie Sunday.
        /// </summary>
        public static readonly DependencyProperty FirstDayOfWeekProperty =
            DependencyProperty.Register(
                nameof(FirstDayOfWeek),
                typeof(DayOfWeek),
                typeof(DatePickerCustom),
                new PropertyMetadata(DayOfWeek.Monday));

        /// <summary>
        /// Le calendrier est-il ouvert ? (lecture/écriture en code/XAML).
        /// </summary>
        public static readonly DependencyProperty IsDropDownOpenProperty =
            DependencyProperty.Register(
                nameof(IsDropDownOpen),
                typeof(bool),
                typeof(DatePickerCustom),
                new PropertyMetadata(false));

        public static readonly DependencyProperty NeonProperty =
            DependencyProperty.Register(
                nameof(Neon),
                typeof(bool),
                typeof(DatePickerCustom),
                new PropertyMetadata(false, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonRadiusProperty =
            DependencyProperty.Register(
                nameof(NeonRadius),
                typeof(double),
                typeof(DatePickerCustom),
                new PropertyMetadata(20.0, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonColorProperty =
            DependencyProperty.Register(
                nameof(NeonColor),
                typeof(Media.Color),
                typeof(DatePickerCustom),
                new PropertyMetadata((Color)ColorConverter.ConvertFromString("#FF00D1FF"), OnNeonPropertyChanged));
        #endregion

        #region Propriétés

        public DateTime? SelectedDate
        {
            get => (DateTime?)GetValue(SelectedDateProperty);
            set => SetValue(SelectedDateProperty, value);
        }

        public DateTime DisplayDate
        {
            get => (DateTime)GetValue(DisplayDateProperty);
            set => SetValue(DisplayDateProperty, value);
        }

        public string DateFormat
        {
            get => (string)GetValue(DateFormatProperty);
            set => SetValue(DateFormatProperty, value);
        }

        public string Watermark
        {
            get => (string)GetValue(WatermarkProperty);
            set => SetValue(WatermarkProperty, value);
        }

        public Brush WatermarkColor
        {
            get => (Brush)GetValue(WatermarkColorProperty);
            set => SetValue(WatermarkColorProperty, value);
        }

        public CornerRadius CornerRadius
        {
            get => (CornerRadius)GetValue(CornerRadiusProperty);
            set => SetValue(CornerRadiusProperty, value);
        }

        public Brush FocusedBorderBrush
        {
            get => (Brush)GetValue(FocusedBorderBrushProperty);
            set => SetValue(FocusedBorderBrushProperty, value);
        }

        public Brush CalendarIconColor
        {
            get => (Brush)GetValue(CalendarIconColorProperty);
            set => SetValue(CalendarIconColorProperty, value);
        }

        public Brush CalendarBackground
        {
            get => (Brush)GetValue(CalendarBackgroundProperty);
            set => SetValue(CalendarBackgroundProperty, value);
        }

        public DayOfWeek FirstDayOfWeek
        {
            get => (DayOfWeek)GetValue(FirstDayOfWeekProperty);
            set => SetValue(FirstDayOfWeekProperty, value);
        }

        public bool IsDropDownOpen
        {
            get => (bool)GetValue(IsDropDownOpenProperty);
            set => SetValue(IsDropDownOpenProperty, value);
        }

        public bool Neon
        {
            get => (bool)GetValue(NeonProperty);
            set => SetValue(NeonProperty, value);
        }

        public Media.Color NeonColor
        {
            get => (Media.Color)GetValue(NeonColorProperty);
            set => SetValue(NeonColorProperty, value);
        }

        public double NeonRadius
        {
            get => (double)GetValue(NeonRadiusProperty);
            set => SetValue(NeonRadiusProperty, value);
        }

        #endregion

        #region Champs

        private Controls.TextBox? _dateTextBox;
        private Controls.Button? _calendarButton;
        private Popup? _calendarPopup;
        private Controls.Calendar? _calendar;
        private Controls.TextBlock? _watermark;

        // Bordure du champ, pour la lueur néon (voir RefreshNeon).
        private Border? _glowBorder;

        #endregion

        #region Constructeur

        public DatePickerCustom()
        {
            // Mêmes défauts classiques que les autres champs (fond blanc,
            // bordure grise, taille de base). Posés avec SetCurrentValue :
            // un Style ou une valeur en XAML reprend le dessus normalement.
            SetCurrentValue(BackgroundProperty, Media.Brushes.White);
            SetCurrentValue(BorderBrushProperty, new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FFABADB3")));
            SetCurrentValue(BorderThicknessProperty, new Thickness(1));
            SetCurrentValue(MinWidthProperty, 160.0);
            SetCurrentValue(MinHeightProperty, 32.0);
            SetCurrentValue(PaddingProperty, new Thickness(8, 2, 8, 2));
            SetCurrentValue(VerticalContentAlignmentProperty, VerticalAlignment.Center);
            // Texte noir par défaut : le fond du champ est blanc par défaut,
            // donc le texte doit être sombre, sinon il est invisible dans
            // une fenêtre sombre (Foreground clair hérité sur fond blanc).
            // Posé avec SetValue (valeur locale) : SetCurrentValue perd
            // contre l'héritage, il fallait écrire Foreground="Black" en
            // XAML pour le corriger. Un attribut en XAML reprend le dessus
            // (posé après le constructeur) ; un Setter de Style, non.
            SetValue(ForegroundProperty, Media.Brushes.Black);

            Template = BuildTemplate();
            RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
        }

        #endregion

        #region Callbacks

        private static void OnSelectedDateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is DatePickerCustom c)
            {
                c.SyncText();
                c.RefreshCalendar();
            }
        }

        private static void OnDisplayDateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is DatePickerCustom c)
            {
                c.RefreshCalendar();
            }
        }

        private static void OnDateFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is DatePickerCustom c)
            {
                c.SyncText();
            }
        }

        private static void OnWatermarkChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is DatePickerCustom c)
            {
                c.RefreshWatermark();
            }
        }

        private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is DatePickerCustom c)
            {
                c.RefreshNeon();
            }
        }

        #endregion

        #region Synchronisation

        /// <summary>
        /// Écrit la date dans le champ, au format DateFormat ("18/11/2026").
        /// Le texte est posé en code, pas bindé : c'est ce qui permet de le
        /// réécrire proprement quand la frappe est invalide (retour à la
        /// date actuelle) ou quand le format change.
        /// </summary>
        private void SyncText()
        {
            if (_dateTextBox == null) return;
            string format = string.IsNullOrEmpty(DateFormat) ? "dd/MM/yyyy" : DateFormat;
            _dateTextBox.Text = SelectedDate.HasValue
                ? SelectedDate.Value.ToString(format, CultureInfo.InvariantCulture)
                : string.Empty;
            RefreshWatermark();
        }

        /// <summary>
        /// Recale le calendrier sur les propriétés : la date choisie et le
        /// mois affiché. Les gardes évitent de reposer une valeur identique
        /// (reposer SelectedDate relancerait SelectedDatesChanged).
        /// </summary>
        private void RefreshCalendar()
        {
            if (_calendar == null) return;
            if (_calendar.SelectedDate != SelectedDate) _calendar.SelectedDate = SelectedDate;
            if (_calendar.DisplayDate != DisplayDate) _calendar.DisplayDate = DisplayDate;
        }

        /// <summary>
        /// Le watermark (texte d'aide) s'affiche seulement quand le champ
        /// est vide et qu'un texte d'aide est défini.
        /// </summary>
        private void RefreshWatermark()
        {
            if (_watermark == null || _dateTextBox == null) return;
            _watermark.Visibility = string.IsNullOrEmpty(_dateTextBox.Text) && !string.IsNullOrEmpty(Watermark)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        /// <summary>
        /// Lit une date tapée : d'abord le format exact (DateFormat), puis
        /// une analyse libre en secours (ex. : "18 novembre 2026").
        /// Le format exact utilise InvariantCulture : avec la culture
        /// fr-CA, le "/" du format serait remplacé par "-" (le séparateur
        /// de la culture) et "18/11/2026" ne serait plus reconnu.
        /// </summary>
        private bool TryParseDate(string text, out DateTime date)
        {
            string format = string.IsNullOrEmpty(DateFormat) ? "dd/MM/yyyy" : DateFormat;
            if (DateTime.TryParseExact(text, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
            {
                return true;
            }
            return DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.None, out date);
        }

        #endregion

        #region Néon (lueur sur la bordure, texte net)

        private void RefreshNeon()
        {
            if (_glowBorder != null)
            {
                NeonHelper.ApplyEffect(_glowBorder, Neon, NeonColor, NeonRadius);
                Effect = null; // pas de double lueur : elle est sur la couche interne
            }
            else
            {
                // Template pas encore appliqué (constructeur) : fallback temporaire
                NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
            }
        }

        #endregion

        #region Template et événements

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            // On se désabonne d'abord (sécurité si le template est réappliqué).
            if (_calendarButton != null) _calendarButton.Click -= OnButtonClick;
            if (_calendar != null) _calendar.SelectedDatesChanged -= OnCalendarSelected;
            if (_dateTextBox != null)
            {
                _dateTextBox.LostFocus -= OnTextBoxLostFocus;
                _dateTextBox.KeyDown -= OnTextBoxKeyDown;
                _dateTextBox.TextChanged -= OnTextBoxTextChanged;
            }

            _dateTextBox = Template.FindName("dateTextBox", this) as Controls.TextBox;
            _calendarButton = Template.FindName("calendarButton", this) as Controls.Button;
            _calendarPopup = Template.FindName("calendarPopup", this) as Popup;
            _calendar = Template.FindName("calendar", this) as Controls.Calendar;
            _watermark = Template.FindName("watermark", this) as Controls.TextBlock;
            _glowBorder = Template.FindName("glowBorder", this) as Border;

            if (_calendarButton != null) _calendarButton.Click += OnButtonClick;
            if (_calendar != null) _calendar.SelectedDatesChanged += OnCalendarSelected;
            if (_dateTextBox != null)
            {
                _dateTextBox.LostFocus += OnTextBoxLostFocus;
                _dateTextBox.KeyDown += OnTextBoxKeyDown;
                _dateTextBox.TextChanged += OnTextBoxTextChanged;
            }
            if (_calendarPopup != null) _calendarPopup.PlacementTarget = this;

            SyncText();
            RefreshCalendar();
            RefreshNeon();
        }

        private void OnButtonClick(object sender, RoutedEventArgs e)
        {
            IsDropDownOpen = !IsDropDownOpen;

            if (IsDropDownOpen && _calendar != null)
            {
                // Le calendrier s'ouvre sur le mois de la date choisie
                // (sinon sur DisplayDate). Posé sur le Calendar (pas sur
                // le DP) : la liaison TwoWay remonte la valeur dans
                // DisplayDate.
                _calendar.DisplayDate = SelectedDate ?? DisplayDate;
                // Le focus va au calendrier : les flèches naviguent
                // dedans tout de suite (comme la liste du ComboBox à
                // l'ouverture).
                _calendar.Focus();
            }
        }

        // Date choisie à la souris dans le calendrier : on la prend, on
        // ferme, et le focus revient dans le champ.
        private void OnCalendarSelected(object? sender, SelectionChangedEventArgs e)
        {
            if (_calendar == null || _calendarPopup == null) return;
            // Si le calendrier est fermé, le changement vient du code (la
            // liaison a recopié SelectedDate) : rien à faire, surtout pas
            // fermer un calendrier déjà fermé.
            if (!_calendarPopup.IsOpen) return;
            if (_calendar.SelectedDate == null) return;

            SelectedDate = _calendar.SelectedDate;
            IsDropDownOpen = false;
            _dateTextBox?.Focus();
        }

        // Valide le texte tapé dans le champ (Entrée ou perte de focus) :
        //   - champ vide  -> la date est EFFACÉE (SelectedDate = null) ;
        //   - date lisible -> elle devient SelectedDate ;
        //   - sinon        -> la frappe invalide est jetée : on remet le
        //     texte de la date actuellement choisie (celle de
        //     SelectedDate, pas celle d'aujourd'hui).
        // SyncText() à la fin reformate le champ avec DateFormat même quand
        // la date n'a pas changé (ex. : « 5/1/2026 » -> « 05/01/2026 »).
        private void CommitText()
        {
            if (_dateTextBox == null) return;
            if (string.IsNullOrWhiteSpace(_dateTextBox.Text))
            {
                SelectedDate = null;
            }
            else if (TryParseDate(_dateTextBox.Text, out DateTime date))
            {
                SelectedDate = date;
            }
            SyncText();
        }

        // Date tapée : validée quand on quitte le champ (voir CommitText).
        private void OnTextBoxLostFocus(object sender, RoutedEventArgs e)
        {
            CommitText();
        }

        // Entrée = valider la date tapée (pareil que quand on quitte le
        // champ, voir CommitText).
        private void OnTextBoxKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;
            if (_dateTextBox == null) return;
            CommitText();
            e.Handled = true;
        }

        // Le watermark suit le contenu du champ en direct (il réapparaît
        // dès qu'on efface tout, sans attendre de quitter le champ).
        private void OnTextBoxTextChanged(object sender, TextChangedEventArgs e)
        {
            RefreshWatermark();
        }

        /// <summary>
        /// Couleur de l'icône calendrier : CalendarIconColor si elle est
        /// définie, sinon Foreground (même mécanisme que FocusedBorderBrush :
        /// FirstNonNullBrushConverter = premier Brush non nul).
        /// </summary>
        private static MultiBinding CalendarIconBrushBinding()
        {
            WPF.Data.RelativeSource templatedParent =
                new(WPF.Data.RelativeSourceMode.TemplatedParent);
            MultiBinding binding = new() { Converter = new FirstNonNullBrushConverter() };
            binding.Bindings.Add(new WPF.Data.Binding(nameof(CalendarIconColor)) { RelativeSource = templatedParent });
            binding.Bindings.Add(new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
            return binding;
        }

        /// <summary>
        /// Icône calendrier 16x16, dessinée en code (que des formes, pas
        /// d'image externe) : un cadre aux coins légèrement arrondis, 2
        /// petits anneaux en haut (ils dépassent du cadre), une ligne
        /// horizontale sous les anneaux, et 3 petits carrés pour les jours.
        /// Toutes les parties prennent la couleur de l'icône
        /// (CalendarIconColor, sinon Foreground). Centrée dans le bouton
        /// 28x28 par le ContentPresenter du template du bouton.
        /// </summary>
        private static FrameworkElementFactory BuildCalendarIcon()
        {
            FrameworkElementFactory canvas = new(typeof(Controls.Canvas));
            canvas.SetValue(FrameworkElement.WidthProperty, 16.0);
            canvas.SetValue(FrameworkElement.HeightProperty, 16.0);

            // Les 2 anneaux (2x4, en haut, ils dépassent du cadre).
            FrameworkElementFactory ring1 = new(typeof(WPF.Shapes.Rectangle));
            ring1.SetValue(FrameworkElement.WidthProperty, 2.0);
            ring1.SetValue(FrameworkElement.HeightProperty, 4.0);
            ring1.SetValue(Controls.Canvas.LeftProperty, 4.0);
            ring1.SetValue(Controls.Canvas.TopProperty, 0.0);
            ring1.SetBinding(WPF.Shapes.Shape.FillProperty, CalendarIconBrushBinding());
            canvas.AppendChild(ring1);

            FrameworkElementFactory ring2 = new(typeof(WPF.Shapes.Rectangle));
            ring2.SetValue(FrameworkElement.WidthProperty, 2.0);
            ring2.SetValue(FrameworkElement.HeightProperty, 4.0);
            ring2.SetValue(Controls.Canvas.LeftProperty, 10.0);
            ring2.SetValue(Controls.Canvas.TopProperty, 0.0);
            ring2.SetBinding(WPF.Shapes.Shape.FillProperty, CalendarIconBrushBinding());
            canvas.AppendChild(ring2);

            // Le cadre (16x12, coins légèrement arrondis, bordure fine,
            // fond transparent : on voit le fond du bouton à travers).
            FrameworkElementFactory frame = new(typeof(WPF.Shapes.Rectangle));
            frame.SetValue(FrameworkElement.WidthProperty, 16.0);
            frame.SetValue(FrameworkElement.HeightProperty, 12.0);
            frame.SetValue(Controls.Canvas.LeftProperty, 0.0);
            frame.SetValue(Controls.Canvas.TopProperty, 2.0);
            frame.SetValue(WPF.Shapes.Rectangle.RadiusXProperty, 2.0);
            frame.SetValue(WPF.Shapes.Rectangle.RadiusYProperty, 2.0);
            frame.SetValue(WPF.Shapes.Shape.StrokeThicknessProperty, 1.0);
            frame.SetValue(WPF.Shapes.Shape.FillProperty, Media.Brushes.Transparent);
            frame.SetBinding(WPF.Shapes.Shape.StrokeProperty, CalendarIconBrushBinding());
            canvas.AppendChild(frame);

            // La ligne horizontale sous les anneaux (dans le cadre).
            FrameworkElementFactory line = new(typeof(WPF.Shapes.Rectangle));
            line.SetValue(FrameworkElement.WidthProperty, 14.0);
            line.SetValue(FrameworkElement.HeightProperty, 1.0);
            line.SetValue(Controls.Canvas.LeftProperty, 1.0);
            line.SetValue(Controls.Canvas.TopProperty, 6.0);
            line.SetBinding(WPF.Shapes.Shape.FillProperty, CalendarIconBrushBinding());
            canvas.AppendChild(line);

            // Les 3 jours (petits carrés 2x2 dans le bas du cadre).
            double[] dayLeft = { 3.0, 7.0, 11.0 };
            foreach (double left in dayLeft)
            {
                FrameworkElementFactory day = new(typeof(WPF.Shapes.Rectangle));
                day.SetValue(FrameworkElement.WidthProperty, 2.0);
                day.SetValue(FrameworkElement.HeightProperty, 2.0);
                day.SetValue(Controls.Canvas.LeftProperty, left);
                day.SetValue(Controls.Canvas.TopProperty, 10.0);
                day.SetBinding(WPF.Shapes.Shape.FillProperty, CalendarIconBrushBinding());
                canvas.AppendChild(day);
            }

            return canvas;
        }

        /// <summary>
        /// Template du bouton calendrier : fond transparent, léger voile
        /// gris au survol (comme le bouton œil). Le contenu (l'icône
        /// calendrier, dessinée en code) est affiché par le
        /// ContentPresenter.
        /// </summary>
        private static Controls.ControlTemplate BuildCalendarButtonTemplate()
        {
            FrameworkElementFactory border = new(typeof(Controls.Border));
            border.Name = "calendarButtonBorder";
            border.SetValue(Controls.Border.BackgroundProperty, Media.Brushes.Transparent);

            // NOTE : "Content" en chaîne, pas nameof(Content) : la classe
            // DatePickerCustom n'a pas de propriété Content (c'est le
            // Button, le TemplatedParent de ce template, qui l'a).
            FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
            presenter.SetBinding(
                Controls.ContentPresenter.ContentProperty,
                new WPF.Data.Binding("Content")
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
            presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

            border.AppendChild(presenter);

            Controls.ControlTemplate template = new(typeof(Controls.Button));
            template.VisualTree = border;

            // Survol : léger voile gris (visible sur fond clair : le champ est blanc par défaut).
            Trigger hoverTrigger = new()
            {
                Property = UIElement.IsMouseOverProperty,
                Value = true
            };
            hoverTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BackgroundProperty,
                TargetName = "calendarButtonBorder",
                Value = new SolidColorBrush(Color.FromArgb(0x1F, 0x00, 0x00, 0x00))
            });
            template.Triggers.Add(hoverTrigger);

            return template;
        }

        /// <summary>
        /// Largeur désirée : si le conteneur ne donne pas de largeur (Canvas,
        /// colonne Auto, StackPanel...), la largeur désirée serait celle du
        /// texte tapé et le champ grandirait avec. On plafonne à MinWidth
        /// (160 par défaut) : le champ garde sa taille, comme un champ
        /// classique dans une grille.
        /// </summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            Size size = base.MeasureOverride(availableSize);

            if (double.IsInfinity(availableSize.Width))
            {
                size.Width = MinWidth;
            }
            return size;
        }

        #endregion

        #region Template

        private Controls.ControlTemplate BuildTemplate()
        {
            WPF.Data.RelativeSource templatedParent =
                new(WPF.Data.RelativeSourceMode.TemplatedParent);

            // Grille racine : DEUX couches superposées.
            // - "glowBorder" : le fond + la bordure du champ (c'est elle
            //   qui porte la lueur néon).
            // - le contenu (champ de frappe + bouton calendrier), SANS
            //   effet -> reste net et lisible.
            // - "calendarPopup" : le calendrier (fenêtre flottante, ne
            //   prend pas de place dans la mise en page).
            // NOTE — fond avec une image : pour le champ, pas de
            // propriété pour ça, le Background hérité accepte déjà un
            // ImageBrush (la bordure découpe l'image à ses coins arrondis,
            // comme les images de piste du ToggleSwitch). Pour le
            // calendrier (la Popup), c'est CalendarBackground (même
            // principe, voir le dropBorder plus bas).
            FrameworkElementFactory rootGrid = new(typeof(Controls.Grid));
            rootGrid.Name = "fieldGrid";

            FrameworkElementFactory border = new(typeof(Controls.Border));
            border.Name = "glowBorder";
            border.SetBinding(
                Controls.Border.BackgroundProperty,
                new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.BorderBrushProperty,
                new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.BorderThicknessProperty,
                new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.CornerRadiusProperty,
                new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });

            // Contenu : [champ de frappe | bouton calendrier]. Marge = le Padding
            // du contrôle (rien ne touche les coins arrondis).
            FrameworkElementFactory contentGrid = new(typeof(Controls.Grid));
            contentGrid.SetBinding(
                FrameworkElement.MarginProperty,
                new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });

            FrameworkElementFactory colText = new(typeof(ColumnDefinition));
            colText.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
            FrameworkElementFactory colButton = new(typeof(ColumnDefinition));
            colButton.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
            contentGrid.AppendChild(colText);
            contentGrid.AppendChild(colButton);

            // Texte d'aide : visible seulement quand le champ est vide
            // (RefreshWatermark). DERIÈRE le champ (ajouté avant) pour que
            // le texte tapé passe toujours dessus, et il ne capte pas les
            // clics : on clique « à travers » pour mettre le focus dans
            // le champ.
            FrameworkElementFactory watermark = new(typeof(Controls.TextBlock));
            watermark.Name = "watermark";
            watermark.SetValue(Controls.Grid.ColumnProperty, 0);
            watermark.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            watermark.SetValue(UIElement.IsHitTestVisibleProperty, false);
            watermark.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
            // Toujours un peu transparente (0,6), comme un vrai placeholder :
            // la couleur se choisit avec WatermarkColor, la transparence est fixe.
            watermark.SetValue(UIElement.OpacityProperty, 0.6);
            watermark.SetBinding(
                Controls.TextBlock.TextProperty,
                new WPF.Data.Binding(nameof(Watermark)) { RelativeSource = templatedParent });
            watermark.SetBinding(
                Controls.TextBlock.ForegroundProperty,
                new WPF.Data.Binding(nameof(WatermarkColor)) { RelativeSource = templatedParent });
            watermark.SetBinding(
                Controls.TextBlock.FontSizeProperty,
                new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });

            // Le champ de frappe : le texte est posé en code (SyncText),
            // pas bindé. Fond transparent, sans bordure : c'est la
            // glowBorder qui fait le cadre. La marge du contenu (Padding)
            // le cale déjà : pas de marge en plus ici (sinon le texte
            // serait décalé deux fois, comme le watermark du PasswordBox
            // en v16).
            FrameworkElementFactory dateTextBox = new(typeof(Controls.TextBox));
            dateTextBox.Name = "dateTextBox";
            dateTextBox.SetValue(Controls.Grid.ColumnProperty, 0);
            dateTextBox.SetValue(Controls.Control.BackgroundProperty, Media.Brushes.Transparent);
            dateTextBox.SetValue(Controls.Control.BorderThicknessProperty, new Thickness(0));
            dateTextBox.SetValue(Controls.Control.PaddingProperty, new Thickness(0));
            dateTextBox.SetValue(FrameworkElement.FocusVisualStyleProperty, null);
            dateTextBox.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            dateTextBox.SetValue(Controls.Control.VerticalContentAlignmentProperty, VerticalAlignment.Center);
            dateTextBox.SetBinding(
                Controls.Control.ForegroundProperty,
                new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
            dateTextBox.SetBinding(
                Controls.Control.FontSizeProperty,
                new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });

            // Le bouton calendrier : 28x28, icône calendrier dessinée
            // en code, à droite du champ.
            FrameworkElementFactory calendarButton = new(typeof(Controls.Button));
            calendarButton.Name = "calendarButton";
            calendarButton.SetValue(Controls.Grid.ColumnProperty, 1);
            calendarButton.SetValue(FrameworkElement.WidthProperty, 28.0);
            calendarButton.SetValue(FrameworkElement.HeightProperty, 28.0);
            calendarButton.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Right);
            calendarButton.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            calendarButton.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 4, 0));
            calendarButton.SetValue(Controls.Button.TemplateProperty, BuildCalendarButtonTemplate());

            calendarButton.AppendChild(BuildCalendarIcon());

            contentGrid.AppendChild(watermark);
            contentGrid.AppendChild(dateTextBox);
            contentGrid.AppendChild(calendarButton);

            rootGrid.AppendChild(border);
            rootGrid.AppendChild(contentGrid);

            // Le calendrier : une Popup (fenêtre flottante) avec un vrai
            // Calendar WPF dedans. StaysOpen=false : un clic ailleurs la
            // ferme. Sa largeur n'est PAS liée à celle du champ
            // (contrairement à la liste du ComboBox) : un calendrier a sa
            // propre largeur naturelle (~190 px), le champ serait trop
            // étroit pour lui.
            FrameworkElementFactory popup = new(typeof(Popup));
            popup.Name = "calendarPopup";
            popup.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
            popup.SetValue(Popup.VerticalOffsetProperty, 2.0);
            popup.SetValue(Popup.StaysOpenProperty, false);
            popup.SetValue(Popup.AllowsTransparencyProperty, true);
            popup.SetBinding(
                Popup.IsOpenProperty,
                new WPF.Data.Binding(nameof(IsDropDownOpen))
                {
                    RelativeSource = templatedParent,
                    Mode = WPF.Data.BindingMode.TwoWay
                });

            FrameworkElementFactory dropBorder = new(typeof(Controls.Border));
            // Fond du calendrier : CalendarBackground, ou blanc si non
            // définie (TargetNullValue). Accepte un ImageBrush pour une
            // image en fond de la Popup (comme Background pour le champ).
            dropBorder.SetBinding(
                Controls.Border.BackgroundProperty,
                new WPF.Data.Binding(nameof(CalendarBackground))
                {
                    RelativeSource = templatedParent,
                    TargetNullValue = Media.Brushes.White
                });
            dropBorder.SetValue(Controls.Border.BorderBrushProperty, new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FFABADB3")));
            dropBorder.SetValue(Controls.Border.BorderThicknessProperty, new Thickness(1));
            dropBorder.SetBinding(
                Controls.Border.CornerRadiusProperty,
                new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });

            FrameworkElementFactory calendar = new(typeof(Controls.Calendar));
            calendar.Name = "calendar";
            // Fond du calendrier : il suit CalendarBackground (le fond de la
            // Popup). Sinon, le fond interne blanc du Calendar restait visible
            // comme une bordure blanche autour du calendrier quand on changeait
            // le fond de la Popup. Quand CalendarBackground n'est pas définie,
            // le calendrier reste transparent (et c'est le blanc de la Popup
            // qui se voit, comme avant).
            calendar.SetBinding(
                Controls.Control.BackgroundProperty,
                new WPF.Data.Binding(nameof(CalendarBackground))
                {
                    RelativeSource = templatedParent,
                    TargetNullValue = Media.Brushes.Transparent
                });
            calendar.SetValue(Controls.Control.BorderThicknessProperty, new Thickness(0));
            calendar.SetBinding(
                Controls.Calendar.SelectedDateProperty,
                new WPF.Data.Binding(nameof(SelectedDate))
                {
                    RelativeSource = templatedParent,
                    Mode = WPF.Data.BindingMode.TwoWay
                });
            calendar.SetBinding(
                Controls.Calendar.DisplayDateProperty,
                new WPF.Data.Binding(nameof(DisplayDate))
                {
                    RelativeSource = templatedParent,
                    Mode = WPF.Data.BindingMode.TwoWay
                });
            calendar.SetBinding(
                Controls.Calendar.FirstDayOfWeekProperty,
                new WPF.Data.Binding(nameof(FirstDayOfWeek)) { RelativeSource = templatedParent });

            dropBorder.AppendChild(calendar);
            popup.AppendChild(dropBorder);
            rootGrid.AppendChild(popup);

            Controls.ControlTemplate template = new(typeof(DatePickerCustom));
            template.VisualTree = rootGrid;

            // Focus clavier : bordure FocusedBorderBrush, ou BorderBrush si non définie.
            Trigger focusTrigger = new()
            {
                Property = UIElement.IsKeyboardFocusWithinProperty,
                Value = true
            };
            MultiBinding focusBinding = new() { Converter = new FirstNonNullBrushConverter() };
            focusBinding.Bindings.Add(new WPF.Data.Binding(nameof(FocusedBorderBrush)) { RelativeSource = templatedParent });
            focusBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
            focusTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BorderBrushProperty,
                TargetName = "glowBorder",
                Value = focusBinding
            });
            template.Triggers.Add(focusTrigger);

            // Calendrier ouvert : on garde la bordure de focus tant qu'il
            // est ouvert (le focus est dans la Popup, donc
            // IsKeyboardFocusWithin ne le voit plus).
            Trigger openTrigger = new()
            {
                Property = IsDropDownOpenProperty,
                Value = true
            };
            MultiBinding openBinding = new() { Converter = new FirstNonNullBrushConverter() };
            openBinding.Bindings.Add(new WPF.Data.Binding(nameof(FocusedBorderBrush)) { RelativeSource = templatedParent });
            openBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
            openTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BorderBrushProperty,
                TargetName = "glowBorder",
                Value = openBinding
            });
            template.Triggers.Add(openTrigger);

            // Désactivé : champ estompé.
            Trigger disabledTrigger = new()
            {
                Property = UIElement.IsEnabledProperty,
                Value = false
            };
            disabledTrigger.Setters.Add(new Setter
            {
                Property = UIElement.OpacityProperty,
                TargetName = "fieldGrid",
                Value = 0.5
            });
            template.Triggers.Add(disabledTrigger);

            return template;
        }

        #endregion
    }

    #endregion

    #region TabControlCustom

    // ========================================================================
    // COMMENT ÇA MARCHE (lis-moi avant d'utiliser le contrôle)
    // ========================================================================
    // TabControlCustom, c'est le TabControl de WPF avec juste le style refait :
    // TOUT le comportement vient de la classe de base (Controls.TabControl).
    // Tu n'as donc rien à apprendre de nouveau pour l'utiliser.
    //
    // 1) AJOUTER DES ONGLETS (en XAML — exactement comme un TabControl normal) :
    //      <custom:TabControlCustom>
    //          <TabItem Header="Accueil">
    //              <TextBlock Text="Contenu de l'accueil" />
    //          </TabItem>
    //          <TabItem Header="Paramètres">
    //              <StackPanel>
    //                  <!-- tes contrôles -->
    //              </StackPanel>
    //          </TabItem>
    //      </custom:TabControlCustom>
    //    Chaque <TabItem> = un bouton d'onglet (son Header = le titre affiché)
    //    + une page (son Content = ce qui s'affiche quand on clique dessus).
    //    Le contenu de chaque TabItem est affiché TEL QUEL, sans transformation :
    //    mets-y n'importe quel contrôle (TextBox, ListBox, Grid, tes customs...).
    //    Tu peux aussi remplir les onglets en code :
    //      monTabControl.Items.Add(new TabItem { Header = "Aide", Content = ... });
    //    ou lier une liste : ItemsSource = maListe (avec ItemTemplate /
    //    ContentTemplate si tu veux un affichage personnalisé).
    //
    // 2) CHANGER D'ONGLET EN CODE :
    //      monTabControl.SelectedIndex = 1;         // 2e onglet (0 = le 1er)
    //      monTabControl.SelectedItem = monTabItem; // l'onglet lui-même
    //      int i = monTabControl.SelectedIndex;     // lire l'onglet actif
    //    L'événement SelectionChanged (hérité) te prévient quand ça change.
    //    Au clavier, les flèches passent d'un onglet à l'autre (hérité aussi).
    //
    // 3) POSITION DE LA BARRE D'ONGLETS (TabPosition) :
    //    Top (défaut) = onglets en haut, Bottom = en bas, Left = à gauche,
    //    Right = à droite. Quand tu changes TabPosition, deux choses se
    //    passent (RefreshTabPosition) :
    //      (a) la propriété de base TabStripPlacement est mise à jour — c'est
    //          ELLE que la TabPanel lit pour savoir si les onglets se rangent
    //          en ligne (Top/Bottom) ou en colonne (Left/Right) ;
    //      (b) la TabPanel est re-dockée dans le DockPanel du template, sans
    //          marge côté contenu : les onglets touchent la zone de contenu
    //          (avant, 4 px de jour les faisaient "flotter" au-dessus de
    //          la carte et ressembler à des boutons).
    //    Utilise TabPosition (pas TabStripPlacement directement) : c'est elle
    //    qui pilote les deux. Si tu poses TabStripPlacement en XAML, la
    //    prochaine mise à jour de TabPosition l'écrasera.
    //
    // 4) COULEURS DES ONGLETS (comment elles sont appliquées) :
    //      - Onglet NON sélectionné : fond = UnselectedTabBackground (gris
    //        sombre #FF2D2D2D), texte = UnselectedTabForeground (blanc).
    //      - Onglet SÉLECTIONNÉ : fond = SelectedTabBackground (cyan
    //        #FF00D1FF), texte = SelectedTabForeground (noir).
    //      - Onglet SURVOLÉ (souris dessus, non sélectionné) : fond #FF404040
    //        (un peu plus clair que le gris sombre), texte inchangé (blanc
    //        sur #FF404040 reste lisible).
    //    Technique (comme ListBoxCustom) : le style de l'onglet
    //    (BuildTabItemStyle) pose les couleurs "non sélectionné" en Setters,
    //    et le template de l'onglet a deux triggers — survol PUIS sélection,
    //    dans cet ordre : la sélection est ajoutée après, donc elle GAGNE sur
    //    le survol. (Si l'ordre était inversé, un onglet choisi survolé
    //    reprendrait la couleur de survol.) La bordure de chaque onglet est
    //    TabBorderBrush — sauf l'onglet sélectionné, qui prend
    //    SelectedTabBorderBrush si elle est définie (sinon TabBorderBrush).
    //    Le fond de chaque bouton d'onglet est un Border arrondi
    //    (TabCornerRadius), haut de 32 px minimum (TabHeight) pour ne pas
    //    être coupé, avec TabSpacing / 2 de marge autour (4 px de jour
    //    entre deux onglets par défaut). Le fond de la barre d'onglets,
    //    c'est TabBackground (transparent par défaut).
    //
    // 5) ZONE DE CONTENU :
    //    C'est un Border ("contentBorder") qui contient un ContentPresenter
    //    nommé PART_SelectedContentHost — c'est le nom que le TabControl de
    //    base cherche pour y afficher le contenu de l'onglet sélectionné
    //    (ne pas renommer). Son fond = ContentBackground (blanc), sa bordure
    //    = ContentBorderBrush, ses coins reprennent TabCornerRadius (même
    //    rayon que les onglets, pour rester cohérent). Le contenu est décalé
    //    de Padding (12 par défaut) des bords : change Padding en XAML pour
    //    ajuster la marge intérieure.
    //
    // 6) NÉON :
    //    Comme CardCustom : la lueur est appliquée sur le Border de la zone
    //    de contenu ("contentBorder"), PAS sur le contrôle entier — sinon le
    //    texte des onglets et du contenu deviendrait flou (ClearType
    //    désactivé). Neon="True" + NeonColor + NeonRadius (20 par défaut).
    // ========================================================================

    /// <summary>
    /// Onglets (comme un TabControl WPF normal) avec le style refait : boutons
    /// d'onglet arrondis, couleurs sélectionné / non sélectionné pilotables,
    /// barre d'onglets déplaçable (TabPosition) et néon sur la zone de contenu.
    /// Hérite de TabControl : les onglets se définissent en XAML avec des
    /// TabItem, SelectedIndex / SelectedItem changent l'onglet actif, le clavier
    /// (flèches) fonctionne sans code. Voir le gros commentaire au-dessus de
    /// la classe pour le mode d'emploi complet.
    /// </summary>
    public class TabControlCustom : Controls.TabControl
    {
        #region Dependency Properties

        /// <summary>
        /// Coins arrondis des boutons d'onglet (et de la zone de contenu,
        /// qui reprend le même rayon). 0 = rectangles vifs.
        /// </summary>
        public static readonly DependencyProperty TabCornerRadiusProperty =
            DependencyProperty.Register(
                nameof(TabCornerRadius),
                typeof(CornerRadius),
                typeof(TabControlCustom),
                new PropertyMetadata(new CornerRadius(8)));

        /// <summary>
        /// Fond de l'onglet sélectionné. Défaut : cyan #FF00D1FF.
        /// </summary>
        public static readonly DependencyProperty SelectedTabBackgroundProperty =
            DependencyProperty.Register(
                nameof(SelectedTabBackground),
                typeof(Brush),
                typeof(TabControlCustom),
                new PropertyMetadata(new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#FF00D1FF"))));

        /// <summary>
        /// Couleur du texte de l'onglet sélectionné. Défaut : noir
        /// (lisible sur le fond cyan).
        /// </summary>
        public static readonly DependencyProperty SelectedTabForegroundProperty =
            DependencyProperty.Register(
                nameof(SelectedTabForeground),
                typeof(Brush),
                typeof(TabControlCustom),
                new PropertyMetadata(Media.Brushes.Black));

        /// <summary>
        /// Fond des onglets non sélectionnés. Défaut : gris sombre #FF2D2D2D
        /// (la couleur des cartes de la vitrine).
        /// </summary>
        public static readonly DependencyProperty UnselectedTabBackgroundProperty =
            DependencyProperty.Register(
                nameof(UnselectedTabBackground),
                typeof(Brush),
                typeof(TabControlCustom),
                new PropertyMetadata(new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#FF2D2D2D"))));

        /// <summary>
        /// Couleur du texte des onglets non sélectionnés. Défaut : blanc
        /// (lisible sur le fond gris sombre).
        /// </summary>
        public static readonly DependencyProperty UnselectedTabForegroundProperty =
            DependencyProperty.Register(
                nameof(UnselectedTabForeground),
                typeof(Brush),
                typeof(TabControlCustom),
                new PropertyMetadata(Media.Brushes.White));

        /// <summary>
        /// Couleur de la bordure des boutons d'onglet. Défaut : #FF404040.
        /// </summary>
        public static readonly DependencyProperty TabBorderBrushProperty =
            DependencyProperty.Register(
                nameof(TabBorderBrush),
                typeof(Brush),
                typeof(TabControlCustom),
                new PropertyMetadata(new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#FF404040"))));

        /// <summary>
        /// Couleur de la bordure de l'onglet SÉLECTIONNÉ. Null par défaut
        /// = TabBorderBrush (la bordure des onglets non sélectionnés).
        /// </summary>
        public static readonly DependencyProperty SelectedTabBorderBrushProperty =
            DependencyProperty.Register(
                nameof(SelectedTabBorderBrush),
                typeof(Brush),
                typeof(TabControlCustom),
                new PropertyMetadata(null));

        /// <summary>
        /// Fond de la zone de contenu (la carte sous les onglets).
        /// Défaut : blanc.
        /// </summary>
        public static readonly DependencyProperty ContentBackgroundProperty =
            DependencyProperty.Register(
                nameof(ContentBackground),
                typeof(Brush),
                typeof(TabControlCustom),
                new PropertyMetadata(Media.Brushes.White));

        /// <summary>
        /// Couleur de la bordure de la zone de contenu. Défaut : #FF404040.
        /// </summary>
        public static readonly DependencyProperty ContentBorderBrushProperty =
            DependencyProperty.Register(
                nameof(ContentBorderBrush),
                typeof(Brush),
                typeof(TabControlCustom),
                new PropertyMetadata(new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#FF404040"))));

        /// <summary>
        /// Marge intérieure de chaque bouton d'onglet (autour du titre).
        /// Défaut : 12 px à gauche/droite, 6 px en haut/bas.
        /// </summary>
        public static readonly DependencyProperty TabPaddingProperty =
            DependencyProperty.Register(
                nameof(TabPadding),
                typeof(Thickness),
                typeof(TabControlCustom),
                new PropertyMetadata(new Thickness(12, 6, 12, 6)));

        /// <summary>
        /// Taille du texte des titres d'onglet. Défaut : 14.
        /// </summary>
        public static readonly DependencyProperty TabFontSizeProperty =
            DependencyProperty.Register(
                nameof(TabFontSize),
                typeof(double),
                typeof(TabControlCustom),
                new PropertyMetadata(14.0));

        /// <summary>
        /// Hauteur des boutons d'onglet, en px. Défaut : 32 (texte 14 +
        /// Padding 6+6 + bordure 1+1 + marge). C'est une hauteur MINIMALE
        /// (MinHeight sur le Border de l'onglet) : un titre très gros peut
        /// la dépasser, mais un onglet ne peut plus être coupé (trop court
        /// / texte serré) par un style ou un thème.
        /// </summary>
        public static readonly DependencyProperty TabHeightProperty =
            DependencyProperty.Register(
                nameof(TabHeight),
                typeof(double),
                typeof(TabControlCustom),
                new PropertyMetadata(32.0));

        /// <summary>
        /// Fond de la barre d'onglets (la TabPanel). Null par défaut =
        /// transparent : la barre laisse voir le fond du contrôle. Pose
        /// une couleur pour une barre bien visible (ex. : "LightBlue").
        /// </summary>
        public static readonly DependencyProperty TabBackgroundProperty =
            DependencyProperty.Register(
                nameof(TabBackground),
                typeof(Brush),
                typeof(TabControlCustom),
                new PropertyMetadata(null));

        /// <summary>
        /// Graisse du texte des titres d'onglet. Défaut : Normal.
        /// Mets Bold pour des titres bien visibles.
        /// </summary>
        public static readonly DependencyProperty TabFontWeightProperty =
            DependencyProperty.Register(
                nameof(TabFontWeight),
                typeof(FontWeight),
                typeof(TabControlCustom),
                new PropertyMetadata(FontWeights.Normal));

        /// <summary>
        /// Espace ENTRE deux onglets, en px. Défaut : 4 (la Marge de
        /// chaque onglet vaut TabSpacing / 2 de chaque côté, donc 4 px
        /// de jour entre deux onglets par défaut).
        /// </summary>
        public static readonly DependencyProperty TabSpacingProperty =
            DependencyProperty.Register(
                nameof(TabSpacing),
                typeof(double),
                typeof(TabControlCustom),
                new PropertyMetadata(4.0));

        /// <summary>
        /// Position de la barre d'onglets : Top (défaut), Bottom, Left ou
        /// Right. Changer cette propriété re-docke la barre dans le template
        /// ET met à jour TabStripPlacement (la propriété de base que la
        /// TabPanel lit pour ranger les onglets en ligne ou en colonne).
        /// </summary>
        public static readonly DependencyProperty TabPositionProperty =
            DependencyProperty.Register(
                nameof(TabPosition),
                typeof(TabPosition),
                typeof(TabControlCustom),
                new PropertyMetadata(TabPosition.Top, OnTabPositionChanged));

        /// <summary>
        /// Lueur néon autour de la zone de contenu. Faux par défaut.
        /// </summary>
        public static readonly DependencyProperty NeonProperty =
            DependencyProperty.Register(
                nameof(Neon),
                typeof(bool),
                typeof(TabControlCustom),
                new PropertyMetadata(false, OnNeonPropertyChanged));

        /// <summary>
        /// Taille du flou de la lueur néon. Défaut : 12.
        /// </summary>
        public static readonly DependencyProperty NeonRadiusProperty =
            DependencyProperty.Register(
                nameof(NeonRadius),
                typeof(double),
                typeof(TabControlCustom),
                new PropertyMetadata(20.0, OnNeonPropertyChanged));

        /// <summary>
        /// Couleur de la lueur néon. Défaut : cyan #FF00D1FF.
        /// </summary>
        public static readonly DependencyProperty NeonColorProperty =
            DependencyProperty.Register(
                nameof(NeonColor),
                typeof(Media.Color),
                typeof(TabControlCustom),
                new PropertyMetadata(
                    (Color)ColorConverter.ConvertFromString("#FF00D1FF"),
                    OnNeonPropertyChanged));

        #endregion

        #region Propriétés

        public CornerRadius TabCornerRadius
        {
            get => (CornerRadius)GetValue(TabCornerRadiusProperty);
            set => SetValue(TabCornerRadiusProperty, value);
        }

        public Brush SelectedTabBackground
        {
            get => (Brush)GetValue(SelectedTabBackgroundProperty);
            set => SetValue(SelectedTabBackgroundProperty, value);
        }

        public Brush SelectedTabForeground
        {
            get => (Brush)GetValue(SelectedTabForegroundProperty);
            set => SetValue(SelectedTabForegroundProperty, value);
        }

        public Brush UnselectedTabBackground
        {
            get => (Brush)GetValue(UnselectedTabBackgroundProperty);
            set => SetValue(UnselectedTabBackgroundProperty, value);
        }

        public Brush UnselectedTabForeground
        {
            get => (Brush)GetValue(UnselectedTabForegroundProperty);
            set => SetValue(UnselectedTabForegroundProperty, value);
        }

        public Brush TabBorderBrush
        {
            get => (Brush)GetValue(TabBorderBrushProperty);
            set => SetValue(TabBorderBrushProperty, value);
        }

        public Brush SelectedTabBorderBrush
        {
            get => (Brush)GetValue(SelectedTabBorderBrushProperty);
            set => SetValue(SelectedTabBorderBrushProperty, value);
        }

        public Brush ContentBackground
        {
            get => (Brush)GetValue(ContentBackgroundProperty);
            set => SetValue(ContentBackgroundProperty, value);
        }

        public Brush ContentBorderBrush
        {
            get => (Brush)GetValue(ContentBorderBrushProperty);
            set => SetValue(ContentBorderBrushProperty, value);
        }

        public Thickness TabPadding
        {
            get => (Thickness)GetValue(TabPaddingProperty);
            set => SetValue(TabPaddingProperty, value);
        }

        public double TabFontSize
        {
            get => (double)GetValue(TabFontSizeProperty);
            set => SetValue(TabFontSizeProperty, value);
        }

        public double TabHeight
        {
            get => (double)GetValue(TabHeightProperty);
            set => SetValue(TabHeightProperty, value);
        }

        public Brush TabBackground
        {
            get => (Brush)GetValue(TabBackgroundProperty);
            set => SetValue(TabBackgroundProperty, value);
        }

        public FontWeight TabFontWeight
        {
            get => (FontWeight)GetValue(TabFontWeightProperty);
            set => SetValue(TabFontWeightProperty, value);
        }

        public double TabSpacing
        {
            get => (double)GetValue(TabSpacingProperty);
            set => SetValue(TabSpacingProperty, value);
        }

        public TabPosition TabPosition
        {
            get => (TabPosition)GetValue(TabPositionProperty);
            set => SetValue(TabPositionProperty, value);
        }

        public bool Neon
        {
            get => (bool)GetValue(NeonProperty);
            set => SetValue(NeonProperty, value);
        }

        public double NeonRadius
        {
            get => (double)GetValue(NeonRadiusProperty);
            set => SetValue(NeonRadiusProperty, value);
        }

        public Media.Color NeonColor
        {
            get => (Media.Color)GetValue(NeonColorProperty);
            set => SetValue(NeonColorProperty, value);
        }

        private static void OnTabPositionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is TabControlCustom tabs) tabs.RefreshTabPosition();
        }

        private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is TabControlCustom tabs) tabs.RefreshNeon();
        }

        #endregion

        #region Constructeur

        // La barre d'onglets (trouvée dans le template) et la bordure de la
        // zone de contenu (qui porte le néon). Null tant que le template
        // n'est pas appliqué : RefreshTabPosition / RefreshNeon le gèrent
        // (elles sortent tôt si la partie est null).
        private TabPanel? _tabPanel;
        private Border? _contentBorder;

        public TabControlCustom()
        {
            // Fond blanc + texte noir par défaut : sans ça, le contrôle
            // héritait la couleur claire de la fenêtre et les titres
            // d'onglets devenaient illisibles (texte clair sur fond
            // sombre des onglets non sélectionnés).
            SetCurrentValue(BackgroundProperty, Media.Brushes.White);
            SetValue(ForegroundProperty, Media.Brushes.Black);
            // Marge intérieure de la zone de contenu (le contenu ne touche
            // pas les bords de la carte). C'est le Padding du TabControl :
            // change-le en XAML (Padding="...") pour l'ajuster.
            SetCurrentValue(PaddingProperty, new Thickness(12));
            Template = BuildTemplate();
            // Style des onglets : si tu définis ton propre ItemContainerStyle
            // en XAML, le tien remplace celui-ci (posé après le constructeur).
            ItemContainerStyle = BuildTabItemStyle();
            // Cohérent avec TabPosition = Top (défaut) : la TabPanel oriente
            // les onglets d'après cette propriété de base (voir
            // RefreshTabPosition).
            TabStripPlacement = Dock.Top;
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();
            _tabPanel = Template.FindName("tabPanel", this) as TabPanel;
            _contentBorder = Template.FindName("contentBorder", this) as Border;
            RefreshNeon();
            RefreshTabPosition();
        }

        // Repositionne la barre d'onglets quand TabPosition change (ou au
        // chargement, via OnApplyTemplate). Deux actions, les deux
        // nécessaires — voir le gros commentaire en tête de classe :
        // 1) TabStripPlacement (propriété de base) est synchronisée : c'est
        //    elle que la TabPanel lit pour ranger les onglets en ligne
        //    (Top/Bottom) ou en colonne (Left/Right). Sans ça, des onglets
        //    à gauche resteraient en ligne dans une colonne étroite.
        //    On la pose AVANT le test _tabPanel == null : elle est utile
        //    même si le template n'est pas encore appliqué (la TabPanel la
        //    lira à sa première mesure).
        // 2) La TabPanel est re-dockée dans le DockPanel du template, SANS
        //    marge côté contenu : les onglets touchent la zone de contenu
        //    (avant, 4 px de jour les faisaient "flotter" au-dessus de la
        //    carte et ressembler à des boutons). Changer le Dock invalide
        //    aussi la mesure de la TabPanel, donc elle se ré-oriente bien
        //    quand on passe de Top à Left en cours de route.
        private void RefreshTabPosition()
        {
            TabStripPlacement = TabPosition switch
            {
                TabPosition.Bottom => Dock.Bottom,
                TabPosition.Left => Dock.Left,
                TabPosition.Right => Dock.Right,
                _ => Dock.Top
            };

            if (_tabPanel == null) return;

            DockPanel.SetDock(_tabPanel, TabStripPlacement);
            // Pas de marge côté contenu : les onglets TOUCHENT la zone de
            // contenu (voir le commentaire au-dessus).
            _tabPanel.Margin = new Thickness(0);
        }

        #endregion

        #region Néon (lueur sur la zone de contenu)

        // La lueur est appliquée sur le Border de la zone de contenu
        // ("contentBorder"), PAS sur le contrôle entier : les titres des
        // onglets et le contenu restent nets (sinon ClearType désactivé
        // + texte flou). Même pattern que CardCustom.
        private void RefreshNeon()
        {
            if (_contentBorder != null)
            {
                NeonHelper.ApplyEffect(_contentBorder, Neon, NeonColor, NeonRadius);
                Effect = null; // pas de double lueur : elle est sur la couche interne
            }
            else
            {
                // Template pas encore appliqué (constructeur) : fallback temporaire
                NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
            }
        }

        #endregion

        #region Template

        private Controls.ControlTemplate BuildTemplate()
        {
            WPF.Data.RelativeSource templatedParent =
                new(WPF.Data.RelativeSourceMode.TemplatedParent);

            // Racine : un DockPanel. La TabPanel est dockée d'un côté (son
            // Dock est posé en code par RefreshTabPosition, selon
            // TabPosition) et la zone de contenu remplit le reste
            // (LastChildFill = true : le dernier enfant prend tout
            // l'espace qui reste).
            FrameworkElementFactory dock = new(typeof(Controls.DockPanel));
            dock.Name = "rootDock";
            dock.SetBinding(
                Controls.DockPanel.BackgroundProperty,
                new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
            dock.SetValue(Controls.DockPanel.LastChildFillProperty, true);

            // La barre d'onglets. IsItemsHost = true est OBLIGATOIRE : c'est
            // comme ça que le TabControl sait où mettre les TabItem générés.
            // Sans ça, les onglets n'apparaissent pas (le contrôle aurait
            // l'air vide alors que les TabItem existent bien dans Items).
            FrameworkElementFactory tabPanel = new(typeof(TabPanel));
            tabPanel.Name = "tabPanel";
            tabPanel.SetValue(Controls.Panel.IsItemsHostProperty, true);
            // La barre d'onglets est AU-DESSUS de la zone de contenu : c'est
            // ce qui permet à l'onglet sélectionné de chevaucher de 1 px la
            // bordure du contenu et de la recouvrir (sinon le contenu, ajouté
            // après, passerait devant et cacherait le chevauchement).
            tabPanel.SetValue(Controls.Panel.ZIndexProperty, 1);
            // Fond de la barre d'onglets (TabBackground). Null par défaut
            // = transparent : la barre laisse voir le fond du contrôle.
            tabPanel.SetBinding(
                Controls.Panel.BackgroundProperty,
                new WPF.Data.Binding(nameof(TabBackground)) { RelativeSource = templatedParent });

            // La zone de contenu : un Border (la "carte" sous les onglets,
            // c'est elle qui porte le néon) + le ContentPresenter que le
            // TabControl de base cherche par son nom pour y afficher le
            // contenu de l'onglet sélectionné.
            FrameworkElementFactory contentBorder = new(typeof(Controls.Border));
            contentBorder.Name = "contentBorder";
            contentBorder.SetBinding(
                Controls.Border.BackgroundProperty,
                new WPF.Data.Binding(nameof(ContentBackground)) { RelativeSource = templatedParent });
            contentBorder.SetBinding(
                Controls.Border.BorderBrushProperty,
                new WPF.Data.Binding(nameof(ContentBorderBrush)) { RelativeSource = templatedParent });
            contentBorder.SetValue(Controls.Border.BorderThicknessProperty, new Thickness(1));
            // Les coins du contenu reprennent ceux des onglets (même rayon) :
            // une carte carrée sous des onglets arrondis (ou l'inverse)
            // aurait l'air d'un oubli.
            contentBorder.SetBinding(
                Controls.Border.CornerRadiusProperty,
                new WPF.Data.Binding(nameof(TabCornerRadius)) { RelativeSource = templatedParent });

            FrameworkElementFactory contentHost = new(typeof(Controls.ContentPresenter));
            contentHost.Name = "PART_SelectedContentHost";
            // ContentSource = "SelectedContent" : le presenter affiche le
            // contenu de l'onglet sélectionné (et son template, s'il y en
            // a un). C'est le nom PART_SelectedContentHost qui compte : le
            // TabControl de base le cherche dans le template (ne pas
            // renommer). Le contenu est décalé de Padding des bords.
            contentHost.SetValue(Controls.ContentPresenter.ContentSourceProperty, "SelectedContent");
            contentHost.SetBinding(
                FrameworkElement.MarginProperty,
                new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });

            contentBorder.AppendChild(contentHost);
            dock.AppendChild(tabPanel);
            dock.AppendChild(contentBorder);

            Controls.ControlTemplate template = new(typeof(TabControlCustom));
            template.VisualTree = dock;

            return template;
        }

        #endregion

        #region Helpers

        // Convertit un double (espacement) en Thickness uniforme, divisé
        // par 2 de chaque côté : TabSpacing = 4 donne une Marge de 2 px
        // autour de chaque onglet, donc 4 px de jour entre deux onglets.
        // (Il n'existe pas de converter double -> Thickness uniforme dans
        // le fichier : DoubleToLeftMarginConverter / DoubleToRightMargin-
        // Converter ne font qu'un seul côté.)
        // Convertit TabSpacing (le jour entre deux onglets) en Marge, selon
        // le sens dans lequel les onglets se rangent :
        //   - Top / Bottom (onglets en ligne) : TabSpacing / 2 à gauche et
        //     à droite, RIEN en haut ni en bas (une marge verticale
        //     décollerait l'onglet de la zone de contenu) ;
        //   - Left / Right (onglets empilés) : TabSpacing / 2 en haut et en
        //     bas, RIEN à gauche ni à droite (une marge horizontale laissait
        //     un vide entre l'onglet et sa page, et aucun jour entre les
        //     onglets).
        // La marge est posée sur le tabBorder (dans le template), donc elle
        // fait partie de la taille souhaitée de l'onglet : la TabPanel
        // réserve toute la place dans les deux sens.
        // Entrées : [0] TabSpacing (double), [1] TabPosition.
        private class TabSpacingMarginConverter : IMultiValueConverter
        {
            public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
            {
                double d = values.Length > 0 && values[0] is double v ? v : 0;
                TabPosition pos = values.Length > 1 && values[1] is TabPosition tp ? tp : TabPosition.Top;
                double m = d / 2;
                return pos is TabPosition.Left or TabPosition.Right
                    ? new Thickness(0, m, 0, m)
                    : new Thickness(m, 0, m, 0);
            }

            public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
            {
                throw new NotSupportedException();
            }
        }

        // Épaisseur de bordure de l'onglet SÉLECTIONNÉ : comme la bordure
        // normale (1 px, ou celle posée sur le TabItem), mais SANS bordure
        // côté contenu — c'est elle qui séparait l'onglet de sa page et
        // l'empêchait d'avoir l'air incrusté dedans. L'onglet sélectionné
        // et sa page ne font plus qu'une seule surface.
        // Entrées : [0] TabPosition, [1] BorderThickness (du TabItem).
        private class TabSelectedBorderThicknessConverter : IMultiValueConverter
        {
            public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
            {
                TabPosition pos = values.Length > 0 && values[0] is TabPosition tp ? tp : TabPosition.Top;
                Thickness t = values.Length > 1 && values[1] is Thickness th ? th : new Thickness(1);
                return pos switch
                {
                    TabPosition.Top => new Thickness(t.Left, t.Top, t.Right, 0),
                    TabPosition.Bottom => new Thickness(t.Left, 0, t.Right, t.Bottom),
                    TabPosition.Left => new Thickness(t.Left, t.Top, 0, t.Bottom),
                    TabPosition.Right => new Thickness(0, t.Top, t.Right, t.Bottom),
                    _ => t
                };
            }

            public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
            {
                throw new NotSupportedException();
            }
        }

        // Marge de l'onglet SÉLECTIONNÉ : il chevauche la zone de contenu
        // de 1 px côté contenu, pour recouvrir la bordure du haut de la
        // zone de contenu et fusionner avec sa page (sans ce chevauchement,
        // la bordure du contenu resterait visible sous l'onglet et la
        // jonction aurait l'air coupée). Les autres côtés restent à 0
        // (l'espacement entre onglets est sur le tabBorder, pas ici).
        private class TabSelectedMarginConverter : IValueConverter
        {
            public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            {
                TabPosition pos = value is TabPosition tp ? tp : TabPosition.Top;
                return pos switch
                {
                    TabPosition.Top => new Thickness(0, 0, 0, -1),
                    TabPosition.Bottom => new Thickness(0, -1, 0, 0),
                    TabPosition.Left => new Thickness(0, 0, -1, 0),
                    TabPosition.Right => new Thickness(-1, 0, 0, 0),
                    _ => new Thickness(0)
                };
            }

            public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            {
                throw new NotSupportedException();
            }
        }

        // Coins arrondis de l'onglet, avec les coins côté contenu mis à 0.
        // Un onglet aux 4 coins arrondis laisse une encoche sombre à chaque
        // coin côté contenu (le coin remonte en arrondi au lieu de se poser
        // à plat sur la zone de contenu) — l'onglet a l'air d'une pilule
        // flottante. Les coins extérieurs gardent le rayon (TabCornerRadius),
        // les coins côté contenu sont carrés : le bord de l'onglet devient
        // une ligne droite qui se pose à plat sur le contenu.
        // Entrées : [0] TabCornerRadius (CornerRadius), [1] TabPosition.
        private class TabCornerRadiusConverter : IMultiValueConverter
        {
            public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
            {
                CornerRadius r = values.Length > 0 && values[0] is CornerRadius cr ? cr : new CornerRadius(0);
                TabPosition pos = values.Length > 1 && values[1] is TabPosition tp ? tp : TabPosition.Top;
                return pos switch
                {
                    TabPosition.Top => new CornerRadius(r.TopLeft, r.TopRight, 0, 0),
                    TabPosition.Bottom => new CornerRadius(0, 0, r.BottomRight, r.BottomLeft),
                    TabPosition.Left => new CornerRadius(r.TopLeft, 0, 0, r.BottomLeft),
                    TabPosition.Right => new CornerRadius(0, r.TopRight, r.BottomRight, 0),
                    _ => r
                };
            }

            public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
            {
                throw new NotSupportedException();
            }
        }

        // Binding vers une propriété du TabControlCustom qui contient
        // l'onglet. (Dans le template d'un onglet, TemplatedParent = l'onglet
        // lui-même, pas le contrôle : il faut remonter d'un cran avec
        // FindAncestor.) Même helper que ListBoxCustom.
        private static WPF.Data.Binding AncestorBinding(string path)
        {
            return new WPF.Data.Binding(path)
            {
                RelativeSource = new WPF.Data.RelativeSource(
                    WPF.Data.RelativeSourceMode.FindAncestor, typeof(TabControlCustom), 1)
            };
        }

        #endregion

        #region Style des onglets (TabItem)

        private static Style BuildTabItemStyle()
        {
            WPF.Data.RelativeSource templatedParent =
                new(WPF.Data.RelativeSourceMode.TemplatedParent);

            Style style = new(typeof(Controls.TabItem));
            // Couleurs "non sélectionné" par défaut (les triggers ci-dessous
            // les remplacent au survol / à la sélection) : fond gris sombre,
            // texte blanc, bordure TabBorderBrush.
            style.Setters.Add(new Setter(Controls.TabItem.BackgroundProperty,
                AncestorBinding(nameof(UnselectedTabBackground))));
            style.Setters.Add(new Setter(Controls.TabItem.ForegroundProperty,
                AncestorBinding(nameof(UnselectedTabForeground))));
            style.Setters.Add(new Setter(Controls.TabItem.BorderBrushProperty,
                AncestorBinding(nameof(TabBorderBrush))));
            style.Setters.Add(new Setter(Controls.TabItem.BorderThicknessProperty,
                new Thickness(1)));
            // PAS de marge sur le TabItem lui-même : la TabPanel ne tient
            // pas bien compte de la Margin des onglets quand elle les range
            // (l'onglet reçoit un emplacement trop étroit et son fond est
            // rogné à droite, bordure comprise). La marge est posée sur le
            // tabBorder, dans le template (voir plus bas) : elle fait alors
            // partie de la taille souhaitée de l'onglet, la TabPanel réserve
            // toute la place, et l'onglet s'affiche entier.
            style.Setters.Add(new Setter(Controls.TabItem.PaddingProperty,
                AncestorBinding(nameof(TabPadding))));
            style.Setters.Add(new Setter(Controls.TabItem.FontSizeProperty,
                AncestorBinding(nameof(TabFontSize))));
            style.Setters.Add(new Setter(Controls.TabItem.FontWeightProperty,
                AncestorBinding(nameof(TabFontWeight))));
            style.Setters.Add(new Setter(Controls.TabItem.HorizontalContentAlignmentProperty,
                WPF.HorizontalAlignment.Center));
            style.Setters.Add(new Setter(Controls.TabItem.VerticalContentAlignmentProperty,
                WPF.VerticalAlignment.Center));

            // Template d'un onglet : un Border (le fond de l'onglet) +
            // un ContentPresenter qui affiche le Header — le TITRE de
            // l'onglet, pas le contenu de la page : le contenu, c'est
            // PART_SelectedContentHost qui l'affiche (voir BuildTemplate).
            // HeaderTemplate est bindé aussi, sinon un HeaderTemplate défini
            // sur le TabItem serait ignoré.
            Controls.ControlTemplate itemTemplate = new(typeof(Controls.TabItem));

            FrameworkElementFactory tabBorder = new(typeof(Controls.Border));
            tabBorder.Name = "tabBorder";
            tabBorder.SetBinding(
                Controls.Border.BackgroundProperty,
                new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
            tabBorder.SetBinding(
                Controls.Border.BorderBrushProperty,
                new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
            tabBorder.SetBinding(
                Controls.Border.BorderThicknessProperty,
                new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });
            // Marge autour de l'onglet : TabSpacing / 2 de chaque côté dans
            // le sens de la barre (TabSpacingMarginConverter : gauche /
            // droite en Top / Bottom, haut / bas en Left / Right) — donc
            // TabSpacing de jour entre deux onglets (4 px par défaut).
            // Posée ICI, sur le tabBorder (pas sur le TabItem) : elle fait
            // partie de la taille souhaitée de l'onglet, donc la TabPanel
            // réserve toute la place et le fond de l'onglet n'est plus
            // rogné à droite.
            MultiBinding spacingBinding = new() { Converter = new TabSpacingMarginConverter() };
            spacingBinding.Bindings.Add(AncestorBinding(nameof(TabSpacing)));
            spacingBinding.Bindings.Add(AncestorBinding(nameof(TabPosition)));
            tabBorder.SetBinding(FrameworkElement.MarginProperty, spacingBinding);
            // Coins de l'onglet : les coins côté contenu sont carrés
            // (TabCornerRadiusConverter), pour que l'onglet se pose à plat
            // sur la zone de contenu sans encoche aux coins.
            MultiBinding tabCornerBinding = new() { Converter = new TabCornerRadiusConverter() };
            tabCornerBinding.Bindings.Add(AncestorBinding(nameof(TabCornerRadius)));
            tabCornerBinding.Bindings.Add(AncestorBinding(nameof(TabPosition)));
            tabBorder.SetBinding(Controls.Border.CornerRadiusProperty, tabCornerBinding);
            // Hauteur minimale des onglets : 32 px par défaut (TabHeight).
            // Sans ça, un onglet pouvait être coupé (trop court / texte
            // serré) : la hauteur est maintenant explicite et suffisante.
            tabBorder.SetBinding(
                FrameworkElement.MinHeightProperty,
                AncestorBinding(nameof(TabHeight)));
            tabBorder.SetBinding(
                Controls.Border.PaddingProperty,
                new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });

            FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
            presenter.SetBinding(
                Controls.ContentPresenter.ContentProperty,
                new WPF.Data.Binding("Header") { RelativeSource = templatedParent });
            presenter.SetBinding(
                Controls.ContentPresenter.ContentTemplateProperty,
                new WPF.Data.Binding("HeaderTemplate") { RelativeSource = templatedParent });
            presenter.SetBinding(
                Controls.ContentPresenter.ContentTemplateSelectorProperty,
                new WPF.Data.Binding("HeaderTemplateSelector") { RelativeSource = templatedParent });
            presenter.SetBinding(
                Controls.ContentPresenter.HorizontalAlignmentProperty,
                new WPF.Data.Binding(nameof(HorizontalContentAlignment)) { RelativeSource = templatedParent });
            presenter.SetValue(
                Controls.ContentPresenter.VerticalAlignmentProperty,
                VerticalAlignment.Center);

            tabBorder.AppendChild(presenter);
            itemTemplate.VisualTree = tabBorder;

            // Survolé (non sélectionné) : fond un peu plus clair (#FF404040).
            // Le texte reste blanc : blanc sur #FF404040 reste lisible, pas
            // besoin de le changer (contrairement à ListBoxCustom où le
            // survol est clair et le texte doit devenir noir).
            Trigger hoverTrigger = new()
            {
                Property = UIElement.IsMouseOverProperty,
                Value = true
            };
            hoverTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BackgroundProperty,
                TargetName = "tabBorder",
                Value = new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#FF404040"))
            });
            itemTemplate.Triggers.Add(hoverTrigger);

            // Sélectionné : fond + texte pilotés par les propriétés du
            // TabControlCustom. Ajouté APRÈS le survol : la sélection gagne
            // sur le survol (même leçon que ListBoxCustom v16 — sinon un
            // onglet choisi survolé reprendrait la couleur de survol).
            // Sans TargetName, le setter de Foreground s'applique à l'onglet
            // lui-même (TabItem) et le titre hérite de sa couleur, sauf
            // s'il définit la sienne.
            Trigger selectedTrigger = new()
            {
                Property = Controls.TabItem.IsSelectedProperty,
                Value = true
            };
            selectedTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BackgroundProperty,
                TargetName = "tabBorder",
                Value = AncestorBinding(nameof(SelectedTabBackground))
            });
            // Bordure de l'onglet sélectionné : SelectedTabBorderBrush si
            // elle est définie, sinon TabBorderBrush (FirstNonNullBrush-
            // Converter : premier Brush non nul) — même pattern que le
            // trigger de focus du DatePicker.
            MultiBinding selectedBorderBinding = new() { Converter = new FirstNonNullBrushConverter() };
            selectedBorderBinding.Bindings.Add(AncestorBinding(nameof(SelectedTabBorderBrush)));
            selectedBorderBinding.Bindings.Add(AncestorBinding(nameof(TabBorderBrush)));
            selectedTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BorderBrushProperty,
                TargetName = "tabBorder",
                Value = selectedBorderBinding
            });
            selectedTrigger.Setters.Add(new Setter
            {
                Property = Controls.Control.ForegroundProperty,
                Value = AncestorBinding(nameof(SelectedTabForeground))
            });
            // Onglet sélectionné incrusté dans sa page : plus de bordure
            // côté contenu (TabSelectedBorderThicknessConverter) et un
            // chevauchement de 1 px par-dessus la bordure du contenu
            // (TabSelectedMarginConverter, posé sur le TabItem lui-même) :
            // l'onglet recouvre la bordure du haut de sa page et ne fait
            // plus qu'une seule surface avec elle. Sans TargetName, le
            // setter de Marge s'applique à l'onglet (TabItem) lui-même.
            MultiBinding selectedThicknessBinding = new() { Converter = new TabSelectedBorderThicknessConverter() };
            selectedThicknessBinding.Bindings.Add(AncestorBinding(nameof(TabPosition)));
            selectedThicknessBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderThickness))
            {
                RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
            });
            selectedTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BorderThicknessProperty,
                TargetName = "tabBorder",
                Value = selectedThicknessBinding
            });
            WPF.Data.Binding selectedMarginBinding = AncestorBinding(nameof(TabPosition));
            selectedMarginBinding.Converter = new TabSelectedMarginConverter();
            selectedTrigger.Setters.Add(new Setter
            {
                Property = FrameworkElement.MarginProperty,
                Value = selectedMarginBinding
            });
            itemTemplate.Triggers.Add(selectedTrigger);

            style.Setters.Add(new Setter(Controls.Control.TemplateProperty, itemTemplate));

            return style;
        }

        #endregion
    }

    #endregion

    #region ExpanderCustom

    /// <summary>
    /// Section repliable : un en-tête cliquable (titre + flèche ▸/▾) et un
    /// contenu qui se déplie / se replie. Le contenu peut se déplier vers le
    /// bas (défaut) ou vers le haut (ExpandDirection = Up).
    /// <example>
    /// <code>
    /// &lt;custom:ExpanderCustom Header="Détails" IsExpanded="True"&gt;
    ///     &lt;TextBlock Text="Contenu de la section..." /&gt;
    /// &lt;/custom:ExpanderCustom&gt;
    /// </code>
    /// </example>
    /// Néon disponible comme sur les autres contrôles.
    /// </summary>
    public class ExpanderCustom : ContentControl
    {
        #region Dependency Properties

        /// <summary>
        /// Titre de l'en-tête (texte ou contenu quelconque). null = pas de titre
        /// (la flèche reste cliquable).
        /// </summary>
        public static readonly DependencyProperty HeaderProperty =
            DependencyProperty.Register(
                nameof(Header),
                typeof(object),
                typeof(ExpanderCustom),
                new PropertyMetadata(null));

        /// <summary>
        /// Couleur du bandeau derrière l'en-tête. null par défaut (pas de
        /// bandeau : le titre est sur le fond de l'expandeur).
        /// </summary>
        public static readonly DependencyProperty HeaderBackgroundProperty =
            DependencyProperty.Register(
                nameof(HeaderBackground),
                typeof(Brush),
                typeof(ExpanderCustom),
                new PropertyMetadata(null));

        public static readonly DependencyProperty HeaderForegroundProperty =
            DependencyProperty.Register(
                nameof(HeaderForeground),
                typeof(Brush),
                typeof(ExpanderCustom),
                new PropertyMetadata(Media.Brushes.Black));

        public static readonly DependencyProperty HeaderFontSizeProperty =
            DependencyProperty.Register(
                nameof(HeaderFontSize),
                typeof(double),
                typeof(ExpanderCustom),
                new PropertyMetadata(14.0));

        /// <summary>
        /// Graisse du titre. Défaut : SemiBold.
        /// </summary>
        public static readonly DependencyProperty HeaderFontWeightProperty =
            DependencyProperty.Register(
                nameof(HeaderFontWeight),
                typeof(FontWeight),
                typeof(ExpanderCustom),
                new PropertyMetadata(FontWeights.SemiBold));

        /// <summary>
        /// Vrai = le contenu est déplié (visible). TwoWay par défaut : un
        /// Binding en XAML met à jour la propriété liée quand l'utilisateur
        /// clique sur l'en-tête.
        /// </summary>
        public static readonly DependencyProperty IsExpandedProperty =
            DependencyProperty.Register(
                nameof(IsExpanded),
                typeof(bool),
                typeof(ExpanderCustom),
                new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsExpandedChanged));

        /// <summary>
        /// Sens du dépliage : Down (défaut, le contenu s'ouvre sous
        /// l'en-tête) ou Up (le contenu s'ouvre au-dessus).
        /// </summary>
        public static readonly DependencyProperty ExpandDirectionProperty =
            DependencyProperty.Register(
                nameof(ExpandDirection),
                typeof(ExpandDirection),
                typeof(ExpanderCustom),
                new PropertyMetadata(ExpandDirection.Down, OnExpandDirectionChanged));

        /// <summary>
        /// Couleur de la flèche (▸/▾/▴). Défaut : noir.
        /// </summary>
        public static readonly DependencyProperty ArrowColorProperty =
            DependencyProperty.Register(
                nameof(ArrowColor),
                typeof(Brush),
                typeof(ExpanderCustom),
                new PropertyMetadata(Media.Brushes.Black));

        /// <summary>
        /// Marge du contenu déplié (autour du contenu, dans l'expandeur).
        /// Défaut : "0,8,0,0" (8 px entre l'en-tête et le contenu).
        /// </summary>
        public static readonly DependencyProperty ContentPaddingProperty =
            DependencyProperty.Register(
                nameof(ContentPadding),
                typeof(Thickness),
                typeof(ExpanderCustom),
                new PropertyMetadata(new Thickness(0, 8, 0, 0)));

        public static readonly DependencyProperty CornerRadiusProperty =
            DependencyProperty.Register(
                nameof(CornerRadius),
                typeof(CornerRadius),
                typeof(ExpanderCustom),
                new PropertyMetadata(new CornerRadius(10)));

        /// <summary>
        /// Lueur autour de l'expandeur. Défaut : false (pas de lueur).
        /// </summary>
        public static readonly DependencyProperty NeonProperty =
            DependencyProperty.Register(
                nameof(Neon),
                typeof(bool),
                typeof(ExpanderCustom),
                new PropertyMetadata(false, OnNeonPropertyChanged));

        /// <summary>
        /// Portée de la lueur (flou, en px). Défaut : 12.
        /// </summary>
        public static readonly DependencyProperty NeonRadiusProperty =
            DependencyProperty.Register(
                nameof(NeonRadius),
                typeof(double),
                typeof(ExpanderCustom),
                new PropertyMetadata(20.0, OnNeonPropertyChanged));

        /// <summary>
        /// Couleur de la lueur. Défaut : Cyan (#FF00D1FF, comme le reste
        /// de la librairie).
        /// </summary>
        public static readonly DependencyProperty NeonColorProperty =
            DependencyProperty.Register(
                nameof(NeonColor),
                typeof(Media.Color),
                typeof(ExpanderCustom),
                new PropertyMetadata(Media.Color.FromRgb(0x00, 0xD1, 0xFF), OnNeonPropertyChanged));

        private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ExpanderCustom expander)
            {
                expander.RefreshNeon();
            }
        }

        private static void OnIsExpandedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ExpanderCustom expander)
            {
                expander.RefreshExpanded();
            }
        }

        private static void OnExpandDirectionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ExpanderCustom expander)
            {
                expander.RefreshDirection();
            }
        }

        #endregion

        #region Propriétés

        public object? Header
        {
            get => GetValue(HeaderProperty);
            set => SetValue(HeaderProperty, value);
        }

        public Brush? HeaderBackground
        {
            get => (Brush?)GetValue(HeaderBackgroundProperty);
            set => SetValue(HeaderBackgroundProperty, value);
        }

        public Brush HeaderForeground
        {
            get => (Brush)GetValue(HeaderForegroundProperty);
            set => SetValue(HeaderForegroundProperty, value);
        }

        public double HeaderFontSize
        {
            get => (double)GetValue(HeaderFontSizeProperty);
            set => SetValue(HeaderFontSizeProperty, value);
        }

        public FontWeight HeaderFontWeight
        {
            get => (FontWeight)GetValue(HeaderFontWeightProperty);
            set => SetValue(HeaderFontWeightProperty, value);
        }

        public bool IsExpanded
        {
            get => (bool)GetValue(IsExpandedProperty);
            set => SetValue(IsExpandedProperty, value);
        }

        public ExpandDirection ExpandDirection
        {
            get => (ExpandDirection)GetValue(ExpandDirectionProperty);
            set => SetValue(ExpandDirectionProperty, value);
        }

        public Brush ArrowColor
        {
            get => (Brush)GetValue(ArrowColorProperty);
            set => SetValue(ArrowColorProperty, value);
        }

        public Thickness ContentPadding
        {
            get => (Thickness)GetValue(ContentPaddingProperty);
            set => SetValue(ContentPaddingProperty, value);
        }

        public CornerRadius CornerRadius
        {
            get => (CornerRadius)GetValue(CornerRadiusProperty);
            set => SetValue(CornerRadiusProperty, value);
        }

        public bool Neon
        {
            get => (bool)GetValue(NeonProperty);
            set => SetValue(NeonProperty, value);
        }

        public Media.Color NeonColor
        {
            get => (Media.Color)GetValue(NeonColorProperty);
            set => SetValue(NeonColorProperty, value);
        }

        public double NeonRadius
        {
            get => (double)GetValue(NeonRadiusProperty);
            set => SetValue(NeonRadiusProperty, value);
        }

        #endregion

        #region Constructeur

        public ExpanderCustom()
        {
            Template = BuildTemplate();
            // Fond blanc + texte noir par défaut (comme CardCustom) : sans ça,
            // le contenu hériterait la couleur claire de la fenêtre — illisible
            // sur fond blanc. Posés avec SetValue (valeur locale) : l'héritage
            // du Foreground clair de la fenêtre écraserait un SetCurrentValue
            // (voir v21). Un attribut en XAML reprend le dessus ; un Setter de
            // Style, non — pour Background comme pour Foreground.
            SetValue(BackgroundProperty, Media.Brushes.White);
            SetValue(ForegroundProperty, Media.Brushes.Black);
            RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
        }

        #endregion

        #region Néon (lueur derrière le contenu)

        // La lueur est appliquée sur le Border externe ("glowBorder"), PAS sur le
        // contrôle entier : le titre et le contenu restent nets (sinon ClearType
        // désactivé + flou).
        private Border? _glowBorder;
        private Controls.Border? _headerBand;
        private Controls.Button? _headerButton;
        private Controls.Border? _contentHost;
        private Controls.ContentPresenter? _contentPresenter;
        private Controls.TextBlock? _arrowText;

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            // On se désabonne d'abord (sécurité si le template est réappliqué).
            if (_headerButton != null) _headerButton.Click -= OnHeaderClick;

            _glowBorder = Template.FindName("glowBorder", this) as Border;
            _headerBand = Template.FindName("headerBand", this) as Controls.Border;
            _headerButton = Template.FindName("headerButton", this) as Controls.Button;
            _contentHost = Template.FindName("contentHost", this) as Controls.Border;
            _contentPresenter = Template.FindName("contentPresenter", this) as Controls.ContentPresenter;
            _arrowText = Template.FindName("arrowText", this) as Controls.TextBlock;

            if (_headerButton != null) _headerButton.Click += OnHeaderClick;

            RefreshNeon();
            RefreshExpanded();
            RefreshDirection();
        }

        private void RefreshNeon()
        {
            if (_glowBorder != null)
            {
                NeonHelper.ApplyEffect(_glowBorder, Neon, NeonColor, NeonRadius);
                Effect = null; // pas de double lueur : elle est sur la couche interne
            }
            else
            {
                // Template pas encore appliqué (constructeur) : fallback temporaire
                NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
            }
        }

        #endregion

        #region Template

        private Controls.ControlTemplate BuildTemplate()
        {
            WPF.Data.RelativeSource templatedParent =
                new(WPF.Data.RelativeSourceMode.TemplatedParent);

            // Grille racine : DEUX couches superposées.
            // - "glowBorder" : le fond + la bordure (c'est elle qui porte la
            //   lueur néon, sur les 2 rangées).
            // - le reste : l'en-tête + le contenu, SANS effet -> reste net
            //   et lisible.
            FrameworkElementFactory rootGrid = new(typeof(Controls.Grid));

            FrameworkElementFactory row0 = new(typeof(RowDefinition));
            row0.SetValue(RowDefinition.HeightProperty, GridLength.Auto);
            FrameworkElementFactory row1 = new(typeof(RowDefinition));
            row1.SetValue(RowDefinition.HeightProperty, GridLength.Auto);
            rootGrid.AppendChild(row0);
            rootGrid.AppendChild(row1);

            FrameworkElementFactory border = new(typeof(Controls.Border));
            border.Name = "glowBorder";
            border.SetValue(Controls.Grid.RowSpanProperty, 2);
            border.SetBinding(
                Controls.Border.BackgroundProperty,
                new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.BorderBrushProperty,
                new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.BorderThicknessProperty,
                new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.CornerRadiusProperty,
                new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });

            // Bandeau de l'en-tête : sa couleur est HeaderBackground (null =
            // transparent, invisible). Il suit les coins arrondis du contrôle
            // (comme CardCustom).
            FrameworkElementFactory headerBand = new(typeof(Controls.Border));
            headerBand.Name = "headerBand";
            headerBand.SetValue(Controls.Grid.RowProperty, 0);
            headerBand.SetBinding(
                Controls.Border.BackgroundProperty,
                new WPF.Data.Binding(nameof(HeaderBackground)) { RelativeSource = templatedParent });
            headerBand.SetBinding(
                Controls.Border.CornerRadiusProperty,
                new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });

            // Le bouton de l'en-tête : transparent, il couvre tout le bandeau
            // et c'est lui qui capte le clic (toute la largeur, pas juste le
            // titre). Sans focus (comme les boutons internes des autres
            // contrôles) : le clic souris suffit.
            FrameworkElementFactory headerButton = new(typeof(Controls.Button));
            headerButton.Name = "headerButton";
            headerButton.SetValue(FrameworkElement.FocusableProperty, false);
            headerButton.SetValue(FrameworkElement.CursorProperty, System.Windows.Input.Cursors.Hand);
            headerButton.SetValue(Controls.Control.TemplateProperty, BuildHeaderButtonTemplate());
            // La police du titre est posée sur le bouton : elle est héritée
            // par le TextBlock généré pour un Header en texte (un
            // ContentPresenter n'a pas de propriétés de police).
            headerButton.SetBinding(
                Controls.Control.FontSizeProperty,
                new WPF.Data.Binding(nameof(HeaderFontSize)) { RelativeSource = templatedParent });
            headerButton.SetBinding(
                Controls.Control.FontWeightProperty,
                new WPF.Data.Binding(nameof(HeaderFontWeight)) { RelativeSource = templatedParent });
            headerButton.SetBinding(
                Controls.Control.ForegroundProperty,
                new WPF.Data.Binding(nameof(HeaderForeground)) { RelativeSource = templatedParent });

            // Grille de l'en-tête : [titre | flèche]. Marge 12 px sur les
            // côtés (comme le contenu, pour aligner titre et contenu).
            FrameworkElementFactory headerGrid = new(typeof(Controls.Grid));
            headerGrid.SetValue(FrameworkElement.MarginProperty, new Thickness(12, 8, 12, 8));
            FrameworkElementFactory colTitle = new(typeof(ColumnDefinition));
            colTitle.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
            FrameworkElementFactory colArrow = new(typeof(ColumnDefinition));
            colArrow.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
            headerGrid.AppendChild(colTitle);
            headerGrid.AppendChild(colArrow);

            FrameworkElementFactory headerPresenter = new(typeof(Controls.ContentPresenter));
            headerPresenter.Name = "headerPresenter";
            headerPresenter.SetValue(Controls.Grid.ColumnProperty, 0);
            headerPresenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            headerPresenter.SetBinding(
                Controls.ContentPresenter.ContentProperty,
                new WPF.Data.Binding(nameof(Header)) { RelativeSource = templatedParent });

            FrameworkElementFactory arrowText = new(typeof(Controls.TextBlock));
            arrowText.Name = "arrowText";
            arrowText.SetValue(Controls.Grid.ColumnProperty, 1);
            arrowText.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            arrowText.SetValue(FrameworkElement.MarginProperty, new Thickness(8, 0, 0, 0));
            arrowText.SetValue(Controls.TextBlock.TextProperty, "▸"); // état initial : replié (RefreshExpanded corrige au chargement)
            arrowText.SetBinding(
                Controls.TextBlock.FontSizeProperty,
                new WPF.Data.Binding(nameof(HeaderFontSize)) { RelativeSource = templatedParent });
            arrowText.SetBinding(
                Controls.TextBlock.ForegroundProperty,
                new WPF.Data.Binding(nameof(ArrowColor)) { RelativeSource = templatedParent });

            headerGrid.AppendChild(headerPresenter);
            headerGrid.AppendChild(arrowText);
            headerButton.AppendChild(headerGrid);
            headerBand.AppendChild(headerButton);

            // Hôte du contenu : il porte les marges latérales (12 px, pour
            // aligner le contenu avec le titre) et l'espace extérieur du côté
            // opposé à l'en-tête ; le presenter porte ContentPadding. Ses
            // marges verticales sont ajustées en code par RefreshDirection
            // (le sens change quel côté est dehors).
            FrameworkElementFactory contentHost = new(typeof(Controls.Border));
            contentHost.Name = "contentHost";
            contentHost.SetValue(Controls.Grid.RowProperty, 1);
            contentHost.SetValue(FrameworkElement.MarginProperty, new Thickness(12, 0, 12, 12));

            FrameworkElementFactory contentPresenter = new(typeof(Controls.ContentPresenter));
            contentPresenter.Name = "contentPresenter";
            contentPresenter.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed); // état initial : replié (RefreshExpanded corrige au chargement)
            contentPresenter.SetBinding(
                Controls.ContentPresenter.ContentProperty,
                new WPF.Data.Binding(nameof(Content)) { RelativeSource = templatedParent });
            contentPresenter.SetBinding(
                FrameworkElement.MarginProperty,
                new WPF.Data.Binding(nameof(ContentPadding)) { RelativeSource = templatedParent });

            contentHost.AppendChild(contentPresenter);

            rootGrid.AppendChild(border);
            rootGrid.AppendChild(headerBand);
            rootGrid.AppendChild(contentHost);

            Controls.ControlTemplate template = new(typeof(ExpanderCustom));
            template.VisualTree = rootGrid;

            return template;
        }

        // Bouton transparent de l'en-tête (comme le bouton du champ du
        // ComboBox) : un Border transparent + le contenu étiré, avec un
        // léger voile gris au survol (l'en-tête est cliquable).
        private static Controls.ControlTemplate BuildHeaderButtonTemplate()
        {
            FrameworkElementFactory border = new(typeof(Controls.Border));
            border.Name = "headerButtonBorder";
            border.SetValue(Controls.Border.BackgroundProperty, Media.Brushes.Transparent);

            // NOTE : "Content" en chaîne, pas nameof(Content) : le
            // TemplatedParent de ce template est le Button (headerButton),
            // pas l'ExpanderCustom.
            FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
            presenter.SetBinding(
                Controls.ContentPresenter.ContentProperty,
                new WPF.Data.Binding("Content")
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Stretch);
            presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch);

            border.AppendChild(presenter);

            Controls.ControlTemplate template = new(typeof(Controls.Button));
            template.VisualTree = border;

            // Survol : léger voile gris (visible sur fond clair : l'en-tête
            // est blanc par défaut, et sur un HeaderBackground coloré).
            Trigger hoverTrigger = new()
            {
                Property = UIElement.IsMouseOverProperty,
                Value = true
            };
            hoverTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BackgroundProperty,
                TargetName = "headerButtonBorder",
                Value = new SolidColorBrush(Color.FromArgb(0x1F, 0x00, 0x00, 0x00))
            });
            template.Triggers.Add(hoverTrigger);

            return template;
        }

        // Clic sur l'en-tête : on bascule l'état, RefreshExpanded (via le
        // callback du DP) met à jour le contenu et la flèche.
        private void OnHeaderClick(object sender, RoutedEventArgs e)
        {
            IsExpanded = !IsExpanded;
        }

        private void RefreshExpanded()
        {
            if (_contentPresenter == null || _arrowText == null || _contentHost == null) return;

            // Le contenu apparaît / disparaît. On cache aussi l'hôte :
            // sans ça, sa marge (12 px en bas) laisserait du vide sous
            // l'en-tête quand c'est replié.
            _contentPresenter.Visibility = IsExpanded ? Visibility.Visible : Visibility.Collapsed;
            _contentHost.Visibility = IsExpanded ? Visibility.Visible : Visibility.Collapsed;

            // Flèche : ▸ replié, ▾ déplié vers le bas, ▴ déplié vers le haut.
            _arrowText.Text = IsExpanded
                ? (ExpandDirection == ExpandDirection.Up ? "▴" : "▾")
                : "▸";
        }

        private void RefreshDirection()
        {
            if (_headerBand == null || _contentHost == null) return;

            // Down (défaut) : l'en-tête en haut (rangée 0), le contenu en
            // dessous (rangée 1). Up : l'inverse, le contenu se déplie
            // vers le haut.
            int headerRow = ExpandDirection == ExpandDirection.Up ? 1 : 0;
            int contentRow = ExpandDirection == ExpandDirection.Up ? 0 : 1;
            _headerBand.SetValue(Controls.Grid.RowProperty, headerRow);
            _contentHost.SetValue(Controls.Grid.RowProperty, contentRow);

            // ContentPadding.Top (8 par défaut) est l'espace entre l'en-tête
            // et le contenu en mode Down, mais l'espace extérieur en mode Up :
            // on compense ici pour garder 12 px dehors et 8 px entre
            // l'en-tête et le contenu dans les deux sens.
            _contentHost.Margin = ExpandDirection == ExpandDirection.Up
                ? new Thickness(12, 4, 12, 8)
                : new Thickness(12, 0, 12, 12);

            RefreshExpanded(); // la flèche dépend de la direction
        }

        #endregion
    }

    #endregion

    #region RatingCustom

    /// <summary>
    /// Note par étoiles : des étoiles dessinées en code (Path + géométrie
    /// d'étoile, pas d'image externe), cliquables pour choisir la note.
    /// Survol = prévisualisation (HoverBrush), clic = Value, demi-étoile
    /// si AllowHalfStars (clic sur la moitié gauche).
    ///
    /// Classe de base (RA4.1) : Control. WPF n'a pas de contrôle de note
    /// (pas de Rating, pas de Slider qui fasse ça) : rien d'hérité ne
    /// fait le travail, donc on part de Control et on dessine tout.
    /// Le clavier (flèches, Début, Fin) est géré ici : la base Control
    /// ne touche pas aux flèches, donc pas de double déplacement (RA4.3).
    ///
    /// NOTE — pas de CornerRadius (RA4.5.a) : ce contrôle n'a pas de
    /// rectangle à arrondir (que des étoiles), c'est volontaire, pas un
    /// oubli. Pas de Watermark non plus (RA4.5) : il n'y a pas de texte
    /// à saisir, un texte d'aide n'aurait aucun sens ici.
    /// Le Néon, lui, est présent : la lueur autour des étoiles a du sens
    /// visuellement (elle est appliquée sur le panneau des étoiles, pas
    /// sur le contrôle entier, RA8.1 / RA8.2).
    ///
    /// Utilisation de base (XAML) :
    ///   <custom:RatingCustom Value="3" Maximum="5" />
    ///   <custom:RatingCustom Value="3.5" Maximum="5" AllowHalfStars="True" />
    ///   <custom:RatingCustom Value="4" IsReadOnly="True" />
    /// En code : maNote.Value = 4; double note = maNote.Value;
    /// </summary>
    public class RatingCustom : Control
    {
        #region Dependency Properties

        /// <summary>
        /// La note actuelle (0 par défaut, entre 0 et Maximum, bindable
        /// dans les deux sens : on récupère la valeur ET on met la nôtre).
        /// Une valeur hors bornes est bornée (0..Maximum) ; un NaN devient
        /// 0 (comme NumericUpDown en v31, Math.Clamp ne borne pas NaN).
        /// Sans AllowHalfStars, la valeur est arrondie à l'entier le plus
        /// proche ; avec, au 0,5 le plus proche. Le changement lève
        /// l'événement ValueChanged (ancien / nouveau).
        /// </summary>
        public static readonly DependencyProperty ValueProperty =
            DependencyProperty.Register(
                nameof(Value),
                typeof(double),
                typeof(RatingCustom),
                new FrameworkPropertyMetadata(
                    0.0,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnValueChanged));

        private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is RatingCustom control)
            {
                control.OnValueChangedInternal((double)e.OldValue, (double)e.NewValue);
            }
        }

        /// <summary>
        /// Le nombre d'étoiles. Défaut : 5. Minimum 1 (une valeur plus
        /// petite est ramenée à 1). Si Maximum descend sous Value, Value
        /// est bornée à Maximum.
        /// </summary>
        public static readonly DependencyProperty MaximumProperty =
            DependencyProperty.Register(
                nameof(Maximum),
                typeof(int),
                typeof(RatingCustom),
                new PropertyMetadata(5, OnMaximumChanged));

        private static void OnMaximumChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is RatingCustom control) control.OnMaximumChangedInternal();
        }

        /// <summary>
        /// Autorise les demi-étoiles (faux par défaut). Vrai : un clic
        /// sur la moitié gauche d'une étoile vaut +0,5, et Value est
        /// arrondie au 0,5 le plus proche. Faux : que des étoiles
        /// entières (clic n'importe où sur l'étoile = +1).
        /// </summary>
        public static readonly DependencyProperty AllowHalfStarsProperty =
            DependencyProperty.Register(
                nameof(AllowHalfStars),
                typeof(bool),
                typeof(RatingCustom),
                new PropertyMetadata(false, OnDisplayChanged));

        /// <summary>
        /// Affichage seul (faux par défaut). Vrai : pas de clic, pas de
        /// prévisualisation au survol, pas de clavier — juste l'affichage
        /// de Value. (IsEnabled = False grise en plus le contrôle.)
        /// </summary>
        public static readonly DependencyProperty IsReadOnlyProperty =
            DependencyProperty.Register(
                nameof(IsReadOnly),
                typeof(bool),
                typeof(RatingCustom),
                new PropertyMetadata(false, OnIsReadOnlyChanged));

        private static void OnIsReadOnlyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is RatingCustom control && control.IsReadOnly) control.ClearHover();
        }

        /// <summary>
        /// La taille d'une étoile, en px (largeur = hauteur). Défaut : 24.
        /// </summary>
        public static readonly DependencyProperty StarSizeProperty =
            DependencyProperty.Register(
                nameof(StarSize),
                typeof(double),
                typeof(RatingCustom),
                new PropertyMetadata(24.0, OnLayoutChanged));

        /// <summary>
        /// L'espacement horizontal entre deux étoiles, en px. Défaut : 4.
        /// (Pas d'espacement après la dernière étoile.)
        /// </summary>
        public static readonly DependencyProperty StarSpacingProperty =
            DependencyProperty.Register(
                nameof(StarSpacing),
                typeof(double),
                typeof(RatingCustom),
                new PropertyMetadata(4.0, OnLayoutChanged));

        private static void OnLayoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is RatingCustom control) control.RebuildStars();
        }

        private static void OnDisplayChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is RatingCustom control) control.RefreshStars();
        }

        /// <summary>
        /// Couleur des étoiles remplies. Défaut : null = or (Brushes.Gold),
        /// via FirstNonNullBrushConverter (RA5.1 : le défaut reste null,
        /// la retombée vit dans la résolution, pas dans le DP — un Style
        /// peut donc toujours poser FilledBrush).
        /// </summary>
        public static readonly DependencyProperty FilledBrushProperty =
            DependencyProperty.Register(
                nameof(FilledBrush),
                typeof(Brush),
                typeof(RatingCustom),
                new PropertyMetadata(null, OnBrushChanged));

        /// <summary>
        /// Couleur des étoiles vides. Défaut : null = gris clair
        /// (Brushes.LightGray), via FirstNonNullBrushConverter (RA5.1).
        /// </summary>
        public static readonly DependencyProperty EmptyBrushProperty =
            DependencyProperty.Register(
                nameof(EmptyBrush),
                typeof(Brush),
                typeof(RatingCustom),
                new PropertyMetadata(null, OnBrushChanged));

        /// <summary>
        /// Couleur de la prévisualisation au survol. Défaut : null =
        /// FilledBrush, sinon or (via FirstNonNullBrushConverter, RA5.1).
        /// Sans survol, les étoiles gardent FilledBrush.
        /// </summary>
        public static readonly DependencyProperty HoverBrushProperty =
            DependencyProperty.Register(
                nameof(HoverBrush),
                typeof(Brush),
                typeof(RatingCustom),
                new PropertyMetadata(null, OnBrushChanged));

        private static void OnBrushChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is RatingCustom control) control.RefreshStars();
        }

        public static readonly DependencyProperty NeonProperty =
            DependencyProperty.Register(
                nameof(Neon),
                typeof(bool),
                typeof(RatingCustom),
                new PropertyMetadata(false, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonColorProperty =
            DependencyProperty.Register(
                nameof(NeonColor),
                typeof(Media.Color),
                typeof(RatingCustom),
                new PropertyMetadata(
                    (Color)ColorConverter.ConvertFromString("#FF00D1FF"),
                    OnNeonPropertyChanged));

        /// <summary>
        /// Rayon de flou du néon. Défaut : 20 (RA5.8.1 — harmonisé, comme
        /// les 12 premiers contrôles ; jamais 12).
        /// </summary>
        public static readonly DependencyProperty NeonRadiusProperty =
            DependencyProperty.Register(
                nameof(NeonRadius),
                typeof(double),
                typeof(RatingCustom),
                new PropertyMetadata(20.0, OnNeonPropertyChanged));

        private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is RatingCustom control) control.RefreshNeon();
        }

        #endregion

        #region Événement ValueChanged

        /// <summary>
        /// Se déclenche quand Value change (clic, clavier, ou code),
        /// avec l'ancienne et la nouvelle valeur (bornée et arrondie).
        /// En XAML : ValueChanged="MaNote_ValueChanged".
        /// En code : maNote.ValueChanged += (s, e) => { double n = e.NewValue; };
        /// </summary>
        public static readonly RoutedEvent ValueChangedEvent =
            EventManager.RegisterRoutedEvent(
                nameof(ValueChanged),
                RoutingStrategy.Bubble,
                typeof(RoutedPropertyChangedEventHandler<double>),
                typeof(RatingCustom));

        public event RoutedPropertyChangedEventHandler<double> ValueChanged
        {
            add => AddHandler(ValueChangedEvent, value);
            remove => RemoveHandler(ValueChangedEvent, value);
        }

        #endregion

        #region Propriétés

        public double Value
        {
            get => (double)GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }

        public int Maximum
        {
            get => (int)GetValue(MaximumProperty);
            set => SetValue(MaximumProperty, value);
        }

        public bool AllowHalfStars
        {
            get => (bool)GetValue(AllowHalfStarsProperty);
            set => SetValue(AllowHalfStarsProperty, value);
        }

        public bool IsReadOnly
        {
            get => (bool)GetValue(IsReadOnlyProperty);
            set => SetValue(IsReadOnlyProperty, value);
        }

        public double StarSize
        {
            get => (double)GetValue(StarSizeProperty);
            set => SetValue(StarSizeProperty, value);
        }

        public double StarSpacing
        {
            get => (double)GetValue(StarSpacingProperty);
            set => SetValue(StarSpacingProperty, value);
        }

        public Brush? FilledBrush
        {
            get => (Brush?)GetValue(FilledBrushProperty);
            set => SetValue(FilledBrushProperty, value);
        }

        public Brush? EmptyBrush
        {
            get => (Brush?)GetValue(EmptyBrushProperty);
            set => SetValue(EmptyBrushProperty, value);
        }

        public Brush? HoverBrush
        {
            get => (Brush?)GetValue(HoverBrushProperty);
            set => SetValue(HoverBrushProperty, value);
        }

        public bool Neon
        {
            get => (bool)GetValue(NeonProperty);
            set => SetValue(NeonProperty, value);
        }

        public Media.Color NeonColor
        {
            get => (Media.Color)GetValue(NeonColorProperty);
            set => SetValue(NeonColorProperty, value);
        }

        public double NeonRadius
        {
            get => (double)GetValue(NeonRadiusProperty);
            set => SetValue(NeonRadiusProperty, value);
        }

        #endregion

        #region Constructeur

        public RatingCustom()
        {
            Template = BuildTemplate();
            // Clavier : le contrôle doit pouvoir prendre le focus pour que
            // les flèches marchent après un clic (le clic donne aussi le
            // focus, voir le handler). Assignation directe : c'est un
            // comportement, aucun Style n'est censé le définir (RA5.5).
            Focusable = true;
            // NOTE (RA5.4, volontairement non appliqué) : on ne pose PAS
            // Foreground / Background par défaut ici. Les étoiles ont leurs
            // propres retombées neutres (or / gris clair) et le fond doit
            // rester transparent : la grille racine doit recevoir les
            // clics partout (RA7.1), et un fond blanc peinturlurerait un
            // rectangle derrière les étoiles sur une fenêtre sombre.
            RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
        }

        #endregion

        #region Valeur : bornage + arrondi + événement

        // Borne à [0, Maximum], refuse NaN (il devient 0), puis arrondit
        // au pas (1 sans demi-étoiles, 0,5 avec). L'arrondi utilise
        // AwayFromZero : 2,5 -> 3 (pas 2, comme le ferait l'arrondi
        // bancaire par défaut) — une note de 2,5 tapée en code donne 3
        // étoiles, pas 2.
        private double ClampAndSnap(double value)
        {
            double max = Math.Max(0, Maximum);
            double clamped = double.IsNaN(value) ? 0 : Math.Max(0, Math.Min(max, value));
            double step = AllowHalfStars ? 0.5 : 1.0;
            double snapped = Math.Round(clamped / step, MidpointRounding.AwayFromZero) * step;
            return Math.Max(0, Math.Min(max, snapped));
        }

        private void OnValueChangedInternal(double oldValue, double newValue)
        {
            // Valeur hors bornes ou non arrondie : on repose la valeur
            // corrigée (ça redéclenche ce callback une fois, avec la
            // valeur déjà corrigée, donc sans boucle — même pattern que
            // NumericUpDownCustom en v31).
            double corrected = ClampAndSnap(newValue);
            if (corrected != newValue)
            {
                Value = corrected;
                return;
            }

            RefreshStars();
            if (oldValue != newValue)
            {
                RaiseEvent(new RoutedPropertyChangedEventArgs<double>(
                    oldValue, newValue, ValueChangedEvent));
            }
        }

        private void OnMaximumChangedInternal()
        {
            // Maximum < 1 : ramené à 1 (ça redéclenche ce callback une
            // fois, avec 1, donc sans boucle).
            if (Maximum < 1)
            {
                Maximum = 1;
                return;
            }

            // Si Maximum descend sous Value, Value est bornée (son propre
            // callback rafraîchit déjà les étoiles, mais le nombre
            // d'étoiles, lui, doit être reconstruit).
            if (Value > Maximum) Value = Maximum;
            RebuildStars();
        }

        #endregion

        #region Néon (lueur sur les étoiles, pas de texte à flouter)

        // La lueur est appliquée sur le panneau des étoiles ("starsPanel"),
        // PAS sur le contrôle entier (RA8.1 / RA8.2 : un effet sur le
        // contrôle entier désactive ClearType — ici il n'y a pas de texte,
        // mais la règle reste la même et ça évite une double lueur).
        private Grid? _rootGrid;
        private StackPanel? _starsPanel;

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            // On se désabonne d'abord (sécurité si le template est
            // réappliqué — RA6.3, même pattern que NumericUpDownCustom et
            // DatePickerCustom).
            if (_rootGrid != null)
            {
                _rootGrid.MouseLeftButtonDown -= RootGrid_MouseLeftButtonDown;
                _rootGrid.MouseMove -= RootGrid_MouseMove;
                _rootGrid.MouseLeave -= RootGrid_MouseLeave;
            }

            _rootGrid = Template.FindName("rootGrid", this) as Grid;
            _starsPanel = Template.FindName("starsPanel", this) as StackPanel;

            if (_rootGrid != null)
            {
                // Handlers souris sur la grille RACINE (RA7.1) : toute la
                // surface du contrôle réagit, pas juste les étoiles (les
                // espacements entre étoiles comptent aussi — un clic dans
                // l'espacement vaut l'étoile entière à gauche).
                _rootGrid.MouseLeftButtonDown += RootGrid_MouseLeftButtonDown;
                _rootGrid.MouseMove += RootGrid_MouseMove;
                _rootGrid.MouseLeave += RootGrid_MouseLeave;
            }

            RefreshNeon();
            // État visuel initial à partir de la valeur actuelle (RA6.2) :
            // Value a pu être posée en XAML avant que le template existe.
            RebuildStars();
        }

        private void RefreshNeon()
        {
            if (_starsPanel != null)
            {
                NeonHelper.ApplyEffect(_starsPanel, Neon, NeonColor, NeonRadius);
                Effect = null; // pas de double lueur : elle est sur la couche interne
            }
            else
            {
                // Template pas encore appliqué (constructeur) : fallback temporaire
                NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
            }
        }

        #endregion

        #region Template

        private Controls.ControlTemplate BuildTemplate()
        {
            // Grille racine : fond Transparent (pas null) pour que toute
            // sa surface reçoive les clics (RA7.1) — une grille sans fond
            // ne capte pas la souris dans ses zones vides.
            FrameworkElementFactory grid = new(typeof(Controls.Grid));
            grid.Name = "rootGrid";
            grid.SetValue(Controls.Grid.BackgroundProperty, Media.Brushes.Transparent);
            grid.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Left);
            grid.SetValue(FrameworkElement.VerticalAlignmentProperty, WPF.VerticalAlignment.Center);

            // Panneau des étoiles : rempli en code (RebuildStars), pas en
            // XAML — le nombre d'étoiles dépend de Maximum, qui change.
            FrameworkElementFactory starsPanel = new(typeof(Controls.StackPanel));
            starsPanel.Name = "starsPanel";
            starsPanel.SetValue(Controls.StackPanel.OrientationProperty, Orientation.Horizontal);
            starsPanel.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Left);
            starsPanel.SetValue(FrameworkElement.VerticalAlignmentProperty, WPF.VerticalAlignment.Center);

            grid.AppendChild(starsPanel);

            Controls.ControlTemplate template = new(typeof(RatingCustom));
            template.VisualTree = grid;

            // Désactivé : contrôle estompé (comme RadioButtonCustom).
            Trigger disabledTrigger = new()
            {
                Property = UIElement.IsEnabledProperty,
                Value = false
            };
            disabledTrigger.Setters.Add(new Setter
            {
                Property = UIElement.OpacityProperty,
                TargetName = "rootGrid",
                Value = 0.5
            });
            template.Triggers.Add(disabledTrigger);

            return template;
        }

        #endregion

        #region Étoiles : construction + remplissage

        // Une étoile = une cellule (Grid) avec deux Path superposés qui
        // partagent la même géométrie : l'étoile vide en dessous (toujours
        // entière) et l'étoile remplie par-dessus, découpée par un Clip
        // rectangulaire (largeur = fraction remplie × StarSize). Ça donne
        // les étoiles pleines, les demi-étoiles (Clip à 50 %) et même
        // n'importe quelle fraction — sans image externe.
        private readonly List<Path> _emptyPaths = new();
        private readonly List<Path> _filledPaths = new();
        private readonly List<RectangleGeometry> _filledClips = new();

        // Survol en cours : la valeur prévisualisée (null = pas de survol).
        private double? _hoverValue;
        private bool _isHovering;

        // Premier pinceau non nul (RA5.1) : FilledBrush, sinon or ; etc.
        // Le convertisseur est sans état, une seule instance suffit.
        private static readonly FirstNonNullBrushConverter FirstNonNullConverter = new();

        private static Brush ResolveBrush(params object?[] values)
        {
            object result = FirstNonNullConverter.Convert(
                values!, typeof(Brush), null!, CultureInfo.InvariantCulture);
            if (result is Brush brush) return brush;
            return Media.Brushes.Gray; // ne doit pas arriver (chaque chaîne finit par un pinceau)
        }

        private Brush EffectiveFilledBrush() =>
            ResolveBrush(FilledBrush, Media.Brushes.Gold);

        private Brush EffectiveEmptyBrush() =>
            ResolveBrush(EmptyBrush, Media.Brushes.LightGray);

        private Brush EffectiveHoverBrush() =>
            ResolveBrush(HoverBrush, FilledBrush, Media.Brushes.Gold);

        // Géométrie d'une étoile à 5 branches dans un carré size × size :
        // 10 sommets, angles tous les 36° en partant du haut (-90°),
        // rayon extérieur = size / 2, rayon intérieur = 0,382 × extérieur
        // (le rapport classique d'une étoile régulière).
        private static Geometry BuildStarGeometry(double size)
        {
            double centerX = size / 2.0;
            double centerY = size / 2.0;
            double outer = size / 2.0;
            double inner = outer * 0.382;

            StreamGeometry geometry = new();
            using (StreamGeometryContext context = geometry.Open())
            {
                for (int i = 0; i < 10; i++)
                {
                    double angle = (-90.0 + i * 36.0) * Math.PI / 180.0;
                    double radius = i % 2 == 0 ? outer : inner;
                    Point point = new(
                        centerX + radius * Math.Cos(angle),
                        centerY + radius * Math.Sin(angle));
                    if (i == 0) context.BeginFigure(point, true, true);
                    else context.LineTo(point, true, false);
                }
            }
            if (geometry.CanFreeze) geometry.Freeze();
            return geometry;
        }

        // Reconstruit les étoiles (nombre, taille, espacement). Appelée au
        // OnApplyTemplate et quand Maximum / StarSize / StarSpacing change.
        private void RebuildStars()
        {
            if (_starsPanel == null) return;

            _starsPanel.Children.Clear();
            _emptyPaths.Clear();
            _filledPaths.Clear();
            _filledClips.Clear();

            int count = Math.Max(0, Maximum);
            double size = Math.Max(1.0, StarSize);
            double spacing = Math.Max(0.0, StarSpacing);
            Geometry starGeometry = BuildStarGeometry(size);

            for (int i = 0; i < count; i++)
            {
                Grid cell = new()
                {
                    Width = size,
                    Height = size,
                    // Espacement à droite, sauf après la dernière étoile.
                    Margin = new Thickness(0, 0, i < count - 1 ? spacing : 0, 0)
                };

                Path empty = new()
                {
                    Data = starGeometry,
                    Width = size,
                    Height = size,
                    Stretch = Stretch.None
                };
                Path filled = new()
                {
                    Data = starGeometry,
                    Width = size,
                    Height = size,
                    Stretch = Stretch.None
                };
                RectangleGeometry clip = new();
                filled.Clip = clip;

                cell.Children.Add(empty);
                cell.Children.Add(filled);
                _starsPanel.Children.Add(cell);

                _emptyPaths.Add(empty);
                _filledPaths.Add(filled);
                _filledClips.Add(clip);
            }

            RefreshStars();
        }

        // Recalcule les couleurs et les découpes selon la valeur affichée
        // (Value, ou la prévisualisation au survol). Appelée à chaque
        // changement de Value / couleurs / survol / template.
        private void RefreshStars()
        {
            // Template pas encore appliqué (Value posée en XAML pendant le
            // parsing, RA6.1 / RA6.4) : rien à dessiner pour l'instant,
            // RebuildStars au OnApplyTemplate s'en occupera.
            if (_filledPaths.Count == 0) return;

            double display = _isHovering && _hoverValue.HasValue
                ? _hoverValue.Value
                : Value;
            display = ClampAndSnap(display);

            Brush filledBrush = EffectiveFilledBrush();
            Brush emptyBrush = EffectiveEmptyBrush();
            Brush hoverBrush = EffectiveHoverBrush();
            double size = Math.Max(1.0, StarSize);
            bool preview = _isHovering && _hoverValue.HasValue;

            for (int i = 0; i < _filledPaths.Count; i++)
            {
                // Fraction remplie de cette étoile : 1 = pleine, 0,5 =
                // moitié, 0 = vide. (Value = 3,5 : étoiles 0-2 pleines,
                // étoile 3 à moitié, étoile 4 vide.)
                double fraction = Math.Max(0, Math.Min(1, display - i));
                _emptyPaths[i].Fill = emptyBrush;
                _filledPaths[i].Fill = preview ? hoverBrush : filledBrush;
                _filledClips[i].Rect = new Rect(0, 0, size * fraction, size);
            }
        }

        #endregion

        #region Souris : survol + clic (sur la grille racine, RA7.1)

        // Convertit une position (relative au panneau des étoiles) en
        // valeur : chaque étoile occupe StarSize + StarSpacing de large.
        // Un clic dans l'espacement après une étoile vaut l'étoile entière
        // (on ne laisse pas de « trou » incliquable entre deux étoiles).
        // À gauche de la première étoile : 0 (désélection).
        private double ValueFromPosition(Point position)
        {
            if (Maximum <= 0) return 0;

            double size = Math.Max(1.0, StarSize);
            double spacing = Math.Max(0.0, StarSpacing);
            double cell = size + spacing;

            if (position.X <= 0) return 0;

            int index = (int)Math.Floor(position.X / cell);
            if (index >= Maximum) return Maximum;

            double localX = position.X - index * cell;
            if (localX >= size) return index + 1;
            if (AllowHalfStars) return index + (localX < size / 2.0 ? 0.5 : 1.0);
            return index + 1.0;
        }

        private void RootGrid_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (_starsPanel == null) return;
            if (IsReadOnly || !IsEnabled) return;

            // Le focus au clic (RA7.2) : les flèches marchent tout de
            // suite après, sans Tab d'abord.
            Focus();

            // La position est prise ici (pas besoin d'avoir bougé la
            // souris avant : MouseMove n'a pas forcément eu lieu).
            double value = ValueFromPosition(e.GetPosition(_starsPanel));
            if (value != Value) Value = value;
            else RefreshStars();
            e.Handled = true;
        }

        private void RootGrid_MouseMove(object sender, MouseEventArgs e)
        {
            if (_starsPanel == null) return;
            if (IsReadOnly || !IsEnabled)
            {
                ClearHover();
                return;
            }

            double value = ValueFromPosition(e.GetPosition(_starsPanel));
            if (!_hoverValue.HasValue || _hoverValue.Value != value)
            {
                _hoverValue = value;
                _isHovering = true;
                RefreshStars();
            }
        }

        private void RootGrid_MouseLeave(object sender, MouseEventArgs e)
        {
            ClearHover();
        }

        private void ClearHover()
        {
            if (_isHovering || _hoverValue.HasValue)
            {
                _isHovering = false;
                _hoverValue = null;
                RefreshStars();
            }
        }

        #endregion

        #region Clavier : flèches, Début, Fin (la base ne les gère pas, RA4.3)

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (IsReadOnly || !IsEnabled)
            {
                base.OnKeyDown(e);
                return;
            }

            double step = AllowHalfStars ? 0.5 : 1.0;
            switch (e.Key)
            {
                case Key.Right:
                case Key.Up:
                    Value = ClampAndSnap(Value + step);
                    e.Handled = true;
                    break;
                case Key.Left:
                case Key.Down:
                    Value = ClampAndSnap(Value - step);
                    e.Handled = true;
                    break;
                case Key.Home:
                    Value = 0;
                    e.Handled = true;
                    break;
                case Key.End:
                    Value = Maximum;
                    e.Handled = true;
                    break;
                default:
                    base.OnKeyDown(e);
                    break;
            }
        }

        #endregion
    }

    #endregion

    #region CircularProgressBarCustom (nouveau v32)

    /// <summary>
    /// Anneau de progression custom : une piste circulaire + un arc de
    /// remplissage + un pourcentage optionnel centré. Tout est fait en
    /// code (pas de ProgressBar WPF dessous : on contrôle le style à
    /// 100 %, comme ProgressBarCustom, le modèle direct de ce contrôle).
    ///
    /// Utilisation de base (XAML) :
    ///   <custom:CircularProgressBarCustom Value="42" Maximum="100"
    ///                                  ShowPercentage="True" />
    ///   — Value : la progression (0 par défaut, entre Minimum et Maximum).
    ///   — Maximum : la valeur qui correspond à un anneau plein (100 par
    ///     défaut). Ex. : pour un téléchargement, Maximum = taille totale
    ///     en octets, Value = octets déjà reçus.
    ///   — ShowPercentage : True pour afficher "42 %" au centre de
    ///     l'anneau (vrai par défaut : l'anneau sans texte, c'est juste
    ///     un cercle — le texte est l'intérêt du contrôle).
    ///   — StartAngle : l'angle de départ de l'arc, en degrés, sens
    ///     horaire, -90 = en haut (défaut). 0 = à droite, 90 = en bas.
    /// En code : monAnneau.Value = 75; — l'arc suit tout seul.
    /// L'arc est recalculé à chaque changement de Value / Minimum /
    /// Maximum / RingThickness / StartAngle et à chaque redimensionnement
    /// (SizeChanged). L'anneau s'adapte à la taille du contrôle (120x120
    /// par défaut, mais Width / Height en XAML reprennent le dessus).
    ///
    /// NOTE — pas de CornerRadius (RA4.5.a) : un anneau n'a pas de coins,
    /// la propriété n'aurait aucun sens ici. C'est volontaire, pas un oubli.
    /// NOTE — pas de Watermark (RA4.5) : un texte d'aide n'a pas de sens
    /// sur un indicateur de progression (ce n'est pas un champ de saisie).
    /// </summary>
    public class CircularProgressBarCustom : Control
    {
        #region Dependency Properties

        /// <summary>
        /// Valeur courante (la progression). Entre Minimum et Maximum :
        /// 0 = anneau vide, Maximum = anneau plein. L'arc suit tout seul
        /// quand elle change (callback -> RefreshRing). Une valeur hors
        /// bornes est juste bornée à l'affichage (l'arc ne déborde pas
        /// de la piste). Bindable dans les deux sens (TwoWay par défaut).
        /// </summary>
        public static readonly DependencyProperty ValueProperty =
            DependencyProperty.Register(
                nameof(Value),
                typeof(double),
                typeof(CircularProgressBarCustom),
                new FrameworkPropertyMetadata(
                    0.0,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnValueChanged));

        private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is CircularProgressBarCustom control) control.RefreshRing();
        }

        /// <summary>
        /// Valeur minimale. Défaut : 0.
        /// </summary>
        public static readonly DependencyProperty MinimumProperty =
            DependencyProperty.Register(
                nameof(Minimum),
                typeof(double),
                typeof(CircularProgressBarCustom),
                new PropertyMetadata(0.0, OnRangeChanged));

        /// <summary>
        /// Valeur maximale : la valeur qui correspond à un anneau plein.
        /// Défaut : 100.
        /// </summary>
        public static readonly DependencyProperty MaximumProperty =
            DependencyProperty.Register(
                nameof(Maximum),
                typeof(double),
                typeof(CircularProgressBarCustom),
                new PropertyMetadata(100.0, OnRangeChanged));

        private static void OnRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is CircularProgressBarCustom control) control.RefreshRing();
        }

        /// <summary>
        /// Couleur de la piste (l'anneau de fond, cercle complet).
        /// Défaut : null = retombée sur le gris #FF555555 (la même que
        /// ProgressBarCustom, via FirstNonNullBrushConverter, RA5.1).
        /// </summary>
        public static readonly DependencyProperty TrackBrushProperty =
            DependencyProperty.Register(
                nameof(TrackBrush),
                typeof(Brush),
                typeof(CircularProgressBarCustom),
                new PropertyMetadata(null, OnBrushChanged));

        /// <summary>
        /// Couleur de l'arc de remplissage.
        /// Défaut : null = retombée sur le cyan #FF00D1FF (la même que
        /// ProgressBarCustom, via FirstNonNullBrushConverter, RA5.1).
        /// </summary>
        public static readonly DependencyProperty FillBrushProperty =
            DependencyProperty.Register(
                nameof(FillBrush),
                typeof(Brush),
                typeof(CircularProgressBarCustom),
                new PropertyMetadata(null, OnBrushChanged));

        private static void OnBrushChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is CircularProgressBarCustom control) control.RefreshRing();
        }

        /// <summary>
        /// Épaisseur de l'anneau (piste + arc), en px. Défaut : 8.
        /// Une valeur négative est ramenée à 0 (anneau invisible).
        /// </summary>
        public static readonly DependencyProperty RingThicknessProperty =
            DependencyProperty.Register(
                nameof(RingThickness),
                typeof(double),
                typeof(CircularProgressBarCustom),
                new PropertyMetadata(8.0, OnRingGeometryChanged));

        /// <summary>
        /// Angle de départ de l'arc, en degrés, sens horaire.
        /// Défaut : -90 = en haut (comme une horloge à midi). 0 = à
        /// droite, 90 = en bas, 180 / -180 = à gauche.
        /// </summary>
        public static readonly DependencyProperty StartAngleProperty =
            DependencyProperty.Register(
                nameof(StartAngle),
                typeof(double),
                typeof(CircularProgressBarCustom),
                new PropertyMetadata(-90.0, OnRingGeometryChanged));

        private static void OnRingGeometryChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is CircularProgressBarCustom control) control.RefreshRing();
        }

        /// <summary>
        /// Affiche le pourcentage centré dans l'anneau (ex. : "42 %").
        /// Vrai par défaut (contrairement à ProgressBarCustom, où il est
        /// faux par défaut : une barre sans texte reste une barre, un
        /// anneau sans texte reste un cercle — le texte est l'intérêt du
        /// contrôle).
        /// </summary>
        public static readonly DependencyProperty ShowPercentageProperty =
            DependencyProperty.Register(
                nameof(ShowPercentage),
                typeof(bool),
                typeof(CircularProgressBarCustom),
                new PropertyMetadata(true, OnShowPercentageChanged));

        private static void OnShowPercentageChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is CircularProgressBarCustom control) control.RefreshRing();
        }

        /// <summary>
        /// Couleur du texte du pourcentage. Défaut : noir (comme
        /// ProgressBarCustom).
        /// </summary>
        public static readonly DependencyProperty PercentageForegroundProperty =
            DependencyProperty.Register(
                nameof(PercentageForeground),
                typeof(Brush),
                typeof(CircularProgressBarCustom),
                new PropertyMetadata(Media.Brushes.Black));

        public static readonly DependencyProperty NeonProperty =
            DependencyProperty.Register(
                nameof(Neon),
                typeof(bool),
                typeof(CircularProgressBarCustom),
                new PropertyMetadata(false, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonColorProperty =
            DependencyProperty.Register(
                nameof(NeonColor),
                typeof(Media.Color),
                typeof(CircularProgressBarCustom),
                new PropertyMetadata(
                    (Color)ColorConverter.ConvertFromString("#FF00D1FF"),
                    OnNeonPropertyChanged));

        /// <summary>
        /// Rayon de flou de la lueur néon. Défaut : 20 (RA5.8.1,
        /// harmonisé avec tous les autres contrôles — jamais 12).
        /// </summary>
        public static readonly DependencyProperty NeonRadiusProperty =
            DependencyProperty.Register(
                nameof(NeonRadius),
                typeof(double),
                typeof(CircularProgressBarCustom),
                new PropertyMetadata(20.0, OnNeonPropertyChanged));

        private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is CircularProgressBarCustom control) control.RefreshNeon();
        }

        #endregion

        #region Propriétés

        public double Value
        {
            get => (double)GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }

        public double Minimum
        {
            get => (double)GetValue(MinimumProperty);
            set => SetValue(MinimumProperty, value);
        }

        public double Maximum
        {
            get => (double)GetValue(MaximumProperty);
            set => SetValue(MaximumProperty, value);
        }

        public Brush? TrackBrush
        {
            get => (Brush?)GetValue(TrackBrushProperty);
            set => SetValue(TrackBrushProperty, value);
        }

        public Brush? FillBrush
        {
            get => (Brush?)GetValue(FillBrushProperty);
            set => SetValue(FillBrushProperty, value);
        }

        public double RingThickness
        {
            get => (double)GetValue(RingThicknessProperty);
            set => SetValue(RingThicknessProperty, value);
        }

        public double StartAngle
        {
            get => (double)GetValue(StartAngleProperty);
            set => SetValue(StartAngleProperty, value);
        }

        public bool ShowPercentage
        {
            get => (bool)GetValue(ShowPercentageProperty);
            set => SetValue(ShowPercentageProperty, value);
        }

        public Brush PercentageForeground
        {
            get => (Brush)GetValue(PercentageForegroundProperty);
            set => SetValue(PercentageForegroundProperty, value);
        }

        public bool Neon
        {
            get => (bool)GetValue(NeonProperty);
            set => SetValue(NeonProperty, value);
        }

        public Media.Color NeonColor
        {
            get => (Media.Color)GetValue(NeonColorProperty);
            set => SetValue(NeonColorProperty, value);
        }

        public double NeonRadius
        {
            get => (double)GetValue(NeonRadiusProperty);
            set => SetValue(NeonRadiusProperty, value);
        }

        #endregion

        #region Constructeur

        public CircularProgressBarCustom()
        {
            Template = BuildTemplate();
            // Taille par défaut 120x120, en SetCurrentValue (RA5.3) : un
            // attribut Width / Height en XAML ou un Setter de Style
            // reprend le dessus (une assignation directe créerait une
            // valeur locale qui battrait le Style).
            SetCurrentValue(WidthProperty, 120.0);
            SetCurrentValue(HeightProperty, 120.0);
            // Fond blanc + texte noir par défaut (cohérence avec les autres
            // contrôles). Le fond n'est pas visible (le template ne lie pas
            // Background : seul l'anneau est dessiné), mais il garde le
            // contrôle cohérent dans un Style sombre. Background n'est pas
            // hérité : SetCurrentValue marche (RA5.3). Foreground EST
            // hérité : SetValue, comme ProgressBarCustom (RA5.4) — un
            // attribut en XAML reprend le dessus, un Setter de Style non.
            SetCurrentValue(BackgroundProperty, Media.Brushes.White);
            SetValue(ForegroundProperty, Media.Brushes.Black);
            RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
        }

        #endregion

        #region Néon (lueur sur la piste, texte net)

        // La lueur est appliquée sur l'Ellipse de la piste ("trackEllipse"),
        // PAS sur le contrôle entier : le texte du pourcentage reste net
        // (sinon ClearType désactivé + flou). L'arc et le texte sont des
        // frères de la piste (rendus par-dessus) : la lueur ne se voit
        // qu'en halo autour de l'anneau, c'est ce qu'on veut.
        // Les 3 parties nommées du template (retrouvées au OnApplyTemplate).
        private Ellipse? _trackEllipse;
        private Path? _fillPath;
        private TextBlock? _percentageText;

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            _trackEllipse = Template.FindName("trackEllipse", this) as Ellipse;
            _fillPath = Template.FindName("fillPath", this) as Path;
            _percentageText = Template.FindName("percentageText", this) as TextBlock;

            // On se désabonne d'abord (sécurité si le template est réappliqué).
            SizeChanged -= OnSizeChanged;
            SizeChanged += OnSizeChanged;

            RefreshNeon();
            // Premier calcul de l'arc (ActualWidth / ActualHeight sont
            // connus ici, et SizeChanged recalculera à chaque
            // redimensionnement). État initial posé ici, pas par un
            // trigger (RA6.2).
            RefreshRing();
        }

        private void RefreshNeon()
        {
            if (_trackEllipse != null)
            {
                NeonHelper.ApplyEffect(_trackEllipse, Neon, NeonColor, NeonRadius);
                Effect = null; // pas de double lueur : elle est sur la couche interne
            }
            else
            {
                // Template pas encore appliqué (constructeur) : fallback temporaire
                NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
            }
        }

        #endregion

        #region Template

        private Controls.ControlTemplate BuildTemplate()
        {
            FrameworkElementFactory grid = new(typeof(Controls.Grid));

            // Piste : le cercle complet, en fond (c'est elle qui porte le
            // néon). Son Stroke est posé en code (RefreshRing) : la
            // retombée null -> gris passe par FirstNonNullBrushConverter.
            FrameworkElementFactory track = new(typeof(Ellipse));
            track.Name = "trackEllipse";
            track.SetBinding(
                Shape.StrokeThicknessProperty,
                new WPF.Data.Binding(nameof(RingThickness))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            track.SetValue(Shape.FillProperty, Media.Brushes.Transparent);

            // Arc de remplissage : un Path dont la géométrie est calculée
            // en code (RefreshRing) — elle dépend de ActualWidth /
            // ActualHeight, connus seulement après le layout. Caps plates
            // (Flat) : aux extrémités, l'arc ne dépasse pas de son angle.
            FrameworkElementFactory fill = new(typeof(Path));
            fill.Name = "fillPath";
            fill.SetBinding(
                Shape.StrokeThicknessProperty,
                new WPF.Data.Binding(nameof(RingThickness))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            fill.SetValue(Shape.StrokeStartLineCapProperty, PenLineCap.Flat);
            fill.SetValue(Shape.StrokeEndLineCapProperty, PenLineCap.Flat);

            // Pourcentage : centré dans l'anneau, caché tant que
            // ShowPercentage est faux (RefreshRing gère le texte + la visibilité).
            // Sa taille suit FontSize (hérité) : pour un gros anneau, mettre
            // FontSize="24" par exemple.
            FrameworkElementFactory percentage = new(typeof(Controls.TextBlock));
            percentage.Name = "percentageText";
            percentage.SetBinding(
                Controls.TextBlock.ForegroundProperty,
                new WPF.Data.Binding(nameof(PercentageForeground))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            percentage.SetBinding(
                Controls.TextBlock.FontSizeProperty,
                new WPF.Data.Binding(nameof(FontSize))
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            percentage.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
            percentage.SetValue(FrameworkElement.VerticalAlignmentProperty, WPF.VerticalAlignment.Center);
            percentage.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);

            grid.AppendChild(track);
            grid.AppendChild(fill);
            grid.AppendChild(percentage);

            Controls.ControlTemplate template = new(typeof(CircularProgressBarCustom));
            template.VisualTree = grid;

            return template;
        }

        // La taille a changé : l'arc (en px) doit suivre.
        private void OnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            RefreshRing();
        }

        #endregion

        #region Arc (géométrie + texte)

        // Pinceaux de retombée quand FillBrush / TrackBrush sont null
        // (défaut neutre, RA5.1) : les mêmes que les défauts concrets de
        // ProgressBarCustom (cyan pour le remplissage, gris pour la piste).
        private static readonly Brush DefaultFillBrush = new SolidColorBrush(
            (Color)ColorConverter.ConvertFromString("#FF00D1FF"));
        private static readonly Brush DefaultTrackBrush = new SolidColorBrush(
            (Color)ColorConverter.ConvertFromString("#FF555555"));

        // Le converter de la librairie : "premier Brush non nul gagne".
        // Il est fait pour les MultiBinding XAML, mais ici la géométrie
        // est calculée en code (RefreshRing) : on l'appelle en code avec
        // (valeur, repli) — même règle, même résultat.
        private static readonly FirstNonNullBrushConverter FirstNonNullConverter = new();

        private static Brush ResolveBrush(Brush? value, Brush fallback)
        {
            object[] values = new object[2];
            values[0] = value!;
            values[1] = fallback;
            object result = FirstNonNullConverter.Convert(
                values, typeof(Brush), null!, CultureInfo.InvariantCulture);
            return result is Brush brush ? brush : fallback;
        }

        // Point sur le cercle pour un angle en degrés, sens horaire,
        // 0 = à droite, -90 = en haut. En WPF, Y grandit vers le bas :
        // x = cx + r * sin(a), y = cy - r * cos(a).
        private static Point PointOnCircle(double centreX, double centreY, double rayon, double angleDegres)
        {
            double angle = angleDegres * Math.PI / 180.0;
            return new Point(
                centreX + rayon * Math.Sin(angle),
                centreY - rayon * Math.Cos(angle));
        }

        // Calcule l'arc de remplissage + le texte du pourcentage.
        // Appelée par les callbacks Value / Minimum / Maximum /
        // FillBrush / TrackBrush / RingThickness / StartAngle /
        // ShowPercentage, par le SizeChanged et au OnApplyTemplate.
        private void RefreshRing()
        {
            if (_trackEllipse == null || _fillPath == null) return;

            // Couleurs effectives (retombée si null).
            _trackEllipse.Stroke = ResolveBrush(TrackBrush, DefaultTrackBrush);
            _fillPath.Stroke = ResolveBrush(FillBrush, DefaultFillBrush);

            // Ratio de progression entre 0 et 1. Maximum == Minimum (ou
            // Maximum < Minimum) : division par 0 impossible -> anneau
            // vide (RA7.4). NaN / Infini : anneau vide aussi (Math.Clamp
            // ne borne pas NaN — même piège que NumericUpDown en v31).
            double ratio;
            if (!double.IsFinite(Value) || !double.IsFinite(Minimum) || !double.IsFinite(Maximum))
            {
                ratio = 0;
            }
            else
            {
                double range = Maximum - Minimum;
                ratio = range <= 0 ? 0 : (Value - Minimum) / range;
            }
            // Une valeur hors bornes (ex. : Value > Maximum) ne doit pas
            // faire déborder l'arc de la piste.
            ratio = Math.Max(0, Math.Min(1, ratio));

            // Géométrie : l'anneau s'adapte à la taille du contrôle (le
            // plus petit côté gagne, pour rester un cercle). Le rayon est
            // mesuré au CENTRE du trait : (taille - épaisseur) / 2.
            double epaisseur = double.IsFinite(RingThickness) ? Math.Max(0, RingThickness) : 0;
            double taille = Math.Min(ActualWidth, ActualHeight);
            double rayon = (taille - epaisseur) / 2;

            if (ratio <= 0 || rayon <= 0 || !double.IsFinite(rayon))
            {
                // Anneau vide (ou contrôle trop petit / pas encore mesuré) :
                // pas d'arc du tout, juste la piste.
                _fillPath.Data = null;
            }
            else if (ratio >= 1)
            {
                // Anneau plein : un seul ArcSegment dont départ = arrivée
                // ne dessine rien de fiable en WPF — on fait le cercle en
                // deux demi-arcs (180° + 180°).
                double centreX = ActualWidth / 2;
                double centreY = ActualHeight / 2;
                double depart = double.IsFinite(StartAngle) ? StartAngle : -90;
                Point pointDepart = PointOnCircle(centreX, centreY, rayon, depart);
                Point pointMilieu = PointOnCircle(centreX, centreY, rayon, depart + 180);
                PathFigure figure = new()
                {
                    StartPoint = pointDepart,
                    IsFilled = false
                };
                figure.Segments.Add(new ArcSegment(
                    pointMilieu, new Size(rayon, rayon), 0, false,
                    SweepDirection.Clockwise, true));
                figure.Segments.Add(new ArcSegment(
                    pointDepart, new Size(rayon, rayon), 0, false,
                    SweepDirection.Clockwise, true));
                PathGeometry geometrie = new();
                geometrie.Figures.Add(figure);
                _fillPath.Data = geometrie;
            }
            else
            {
                // Arc partiel : un seul segment, de StartAngle à
                // StartAngle + 360 * ratio (sens horaire).
                double centreX = ActualWidth / 2;
                double centreY = ActualHeight / 2;
                double depart = double.IsFinite(StartAngle) ? StartAngle : -90;
                Point pointDepart = PointOnCircle(centreX, centreY, rayon, depart);
                Point pointArrivee = PointOnCircle(centreX, centreY, rayon, depart + 360 * ratio);
                PathFigure figure = new()
                {
                    StartPoint = pointDepart,
                    IsFilled = false
                };
                figure.Segments.Add(new ArcSegment(
                    pointArrivee, new Size(rayon, rayon), 0, ratio > 0.5,
                    SweepDirection.Clockwise, true));
                PathGeometry geometrie = new();
                geometrie.Figures.Add(figure);
                _fillPath.Data = geometrie;
            }

            if (_percentageText != null)
            {
                // Arrondi à l'entier le plus proche ("42 %", pas "42,3 %").
                _percentageText.Text = ((int)Math.Round(ratio * 100)).ToString(CultureInfo.InvariantCulture) + " %";
                _percentageText.Visibility = ShowPercentage
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
        }

        #endregion
    }

    #endregion

    /// <summary>
    /// Sens de la boîte de dialogue du FilePickerCustom
    /// (comme Visibility en WPF : des options prédéfinies, pas du texte
    /// libre). Open = choisir un fichier qui existe (OpenFileDialog),
    /// Save = choisir où enregistrer (SaveFileDialog).
    /// </summary>
    public enum FilePickerMode
    {
        Open, // Ouvrir un fichier existant (défaut)
        Save  // Enregistrer sous... (choisir un nom / un emplacement)
    }

    #region FilePickerCustom

    /// <summary>
    /// Champ en lecture seule qui affiche le chemin d'un fichier + bouton
    /// « Parcourir… » qui ouvre la boîte de dialogue Windows.
    /// Le chemin choisi est dans SelectedFilePath (TwoWay : lisible et
    /// modifiable en code, bindable en XAML) et l'événement FilePicked
    /// est déclenché quand l'utilisateur choisit un fichier.
    /// Si l'utilisateur annule la boîte de dialogue, rien ne change.
    /// </summary>
    public class FilePickerCustom : Control
    {
        #region Dependency Properties

        /// <summary>
        /// Le chemin complet du fichier choisi. "" (défaut) = aucun fichier.
        /// TwoWay : tu peux le lire, le modifier en code, ou le binder
        /// (ex. : SelectedFilePath="{Binding CheminRapport}").
        /// null est ramené à "" (coercition) : la propriété n'est jamais null.
        /// </summary>
        public static readonly DependencyProperty SelectedFilePathProperty =
            DependencyProperty.Register(
                nameof(SelectedFilePath),
                typeof(string),
                typeof(FilePickerCustom),
                new FrameworkPropertyMetadata(
                    string.Empty,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    null,
                    CoerceSelectedFilePath));

        private static object CoerceSelectedFilePath(DependencyObject d, object baseValue)
        {
            return (string?)baseValue ?? string.Empty;
        }

        /// <summary>
        /// Filtre de la boîte de dialogue, au format Windows :
        /// "Nom|*.ext|Nom|*.ext". Défaut : "Tous les fichiers|*.*".
        /// Ex. : "Images|*.png;*.jpg;*.jpeg|Tous les fichiers|*.*".
        /// Un filtre mal formé fait planter la boîte de dialogue
        /// (ArgumentException, comme avec un OpenFileDialog classique).
        /// </summary>
        public static readonly DependencyProperty FilterProperty =
            DependencyProperty.Register(
                nameof(Filter),
                typeof(string),
                typeof(FilePickerCustom),
                new PropertyMetadata("Tous les fichiers|*.*"));

        /// <summary>
        /// Titre de la boîte de dialogue. Défaut : "Choisir un fichier".
        /// </summary>
        public static readonly DependencyProperty DialogTitleProperty =
            DependencyProperty.Register(
                nameof(DialogTitle),
                typeof(string),
                typeof(FilePickerCustom),
                new PropertyMetadata("Choisir un fichier"));

        /// <summary>
        /// Open (défaut) = OpenFileDialog, Save = SaveFileDialog.
        /// </summary>
        public static readonly DependencyProperty ModeProperty =
            DependencyProperty.Register(
                nameof(Mode),
                typeof(FilePickerMode),
                typeof(FilePickerCustom),
                new PropertyMetadata(FilePickerMode.Open));

        /// <summary>
        /// Contenu du bouton (texte par défaut : "Parcourir…").
        /// object, pas string : tu peux mettre autre chose qu'un texte
        /// (ex. : une Image, pour un bouton avec une icône).
        /// </summary>
        public static readonly DependencyProperty ButtonContentProperty =
            DependencyProperty.Register(
                nameof(ButtonContent),
                typeof(object),
                typeof(FilePickerCustom),
                new PropertyMetadata("Parcourir…"));

        /// <summary>
        /// Dossier ouvert par la boîte de dialogue au départ.
        /// null (défaut) = Windows choisit ; si un fichier est déjà
        /// choisi (SelectedFilePath non vide), c'est SON dossier qui
        /// s'ouvre, pour rester à côté du fichier courant.
        /// </summary>
        public static readonly DependencyProperty InitialDirectoryProperty =
            DependencyProperty.Register(
                nameof(InitialDirectory),
                typeof(string),
                typeof(FilePickerCustom),
                new PropertyMetadata(null));

        /// <summary>
        /// Vrai = l'utilisateur peut aussi taper / coller un chemin à la
        /// main dans le champ (SelectedFilePath se met à jour à chaque
        /// lettre). Faux (défaut) = le champ est en lecture seule, le
        /// choix passe par la boîte de dialogue.
        /// POURQUOI faux par défaut : un chemin tapé à la main peut ne
        /// correspondre à aucun fichier (faute de frappe, dossier qui
        /// n'existe pas) ; la boîte de dialogue, elle, ne rend que des
        /// chemins valides. Mets IsEditable="True" seulement si tu veux
        /// laisser coller un chemin (ex. : copié depuis l'explorateur).
        /// NOTE : taper un chemin ne déclenche PAS FilePicked (cet
        /// événement, c'est « un fichier a été choisi dans la boîte de
        /// dialogue »). Pour réagir à un chemin tapé, observe
        /// SelectedFilePath (binding ou callback).
        /// </summary>
        public static readonly DependencyProperty IsEditableProperty =
            DependencyProperty.Register(
                nameof(IsEditable),
                typeof(bool),
                typeof(FilePickerCustom),
                new PropertyMetadata(false, OnIsEditableChanged));

        private static void OnIsEditableChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is FilePickerCustom picker) picker.RefreshReadOnly();
        }

        /// <summary>
        /// Coins arrondis du champ. 0 = rectangle vif. Défaut : 10.
        /// Le bouton « Parcourir… » suit les coins de droite du champ.
        /// </summary>
        public static readonly DependencyProperty CornerRadiusProperty =
            DependencyProperty.Register(
                nameof(CornerRadius),
                typeof(CornerRadius),
                typeof(FilePickerCustom),
                new PropertyMetadata(new CornerRadius(10), OnCornerRadiusChanged));

        private static void OnCornerRadiusChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is FilePickerCustom picker) picker.RefreshButtonCornerRadius();
        }

        /// <summary>
        /// Couleur de la bordure quand le champ a le focus (clavier).
        /// null (défaut) = garde BorderBrush.
        /// </summary>
        public static readonly DependencyProperty FocusedBorderBrushProperty =
            DependencyProperty.Register(
                nameof(FocusedBorderBrush),
                typeof(Brush),
                typeof(FilePickerCustom),
                new PropertyMetadata(null));

        /// <summary>
        /// Texte d'aide affiché quand aucun fichier n'est choisi
        /// (ex. "Aucun fichier choisi"). Défaut : "Aucun fichier choisi".
        /// Vide = pas de texte d'aide.
        /// </summary>
        public static readonly DependencyProperty WatermarkProperty =
            DependencyProperty.Register(
                nameof(Watermark),
                typeof(string),
                typeof(FilePickerCustom),
                new PropertyMetadata("Aucun fichier choisi"));

        /// <summary>
        /// Couleur du texte d'aide. Défaut : gris #FF808080.
        /// (Couleur pleine, sans opacité : c'est elle qui fait la
        /// différence avec le chemin affiché.)
        /// </summary>
        public static readonly DependencyProperty WatermarkColorProperty =
            DependencyProperty.Register(
                nameof(WatermarkColor),
                typeof(Brush),
                typeof(FilePickerCustom),
                new PropertyMetadata(new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#FF808080"))));

        /// <summary>
        /// Fond du champ quand la souris est dessus.
        /// null (défaut) = garde Background (RA5.1 : défaut neutre, le
        /// bouton garde son fond tant qu'on n'a rien demandé d'autre).
        /// </summary>
        public static readonly DependencyProperty HoverBackgroundProperty =
            DependencyProperty.Register(
                nameof(HoverBackground),
                typeof(Brush),
                typeof(FilePickerCustom),
                new PropertyMetadata(null));

        /// <summary>
        /// Bordure du champ quand la souris est dessus.
        /// null (défaut) = garde BorderBrush.
        /// </summary>
        public static readonly DependencyProperty HoverBorderBrushProperty =
            DependencyProperty.Register(
                nameof(HoverBorderBrush),
                typeof(Brush),
                typeof(FilePickerCustom),
                new PropertyMetadata(null));

        /// <summary>
        /// Fond du bouton « Parcourir… ». Défaut : gris clair #FFF0F0F0
        /// (le gris d'un bouton Windows classique, lisible sur le champ
        /// blanc comme sur un fond sombre).
        /// </summary>
        public static readonly DependencyProperty ButtonBackgroundProperty =
            DependencyProperty.Register(
                nameof(ButtonBackground),
                typeof(Brush),
                typeof(FilePickerCustom),
                new PropertyMetadata(
                    new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFF0F0F0")),
                    OnButtonBackgroundChanged));

        private static void OnButtonBackgroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is FilePickerCustom picker) picker.RefreshButtonBackground();
        }

        /// <summary>
        /// Fond du bouton « Parcourir… » quand la souris est dessus.
        /// null (défaut) = gris un peu plus foncé #FFE0E0E0 (le survol
        /// reste visible même sans rien définir).
        /// Mets Transparent pour enlever le survol du bouton.
        /// </summary>
        public static readonly DependencyProperty ButtonHoverBackgroundProperty =
            DependencyProperty.Register(
                nameof(ButtonHoverBackground),
                typeof(Brush),
                typeof(FilePickerCustom),
                new PropertyMetadata(null, OnButtonBackgroundChanged));

        /// <summary>
        /// Couleur du texte du bouton « Parcourir… ».
        /// null (défaut) = Foreground du contrôle (noir par défaut).
        /// </summary>
        public static readonly DependencyProperty ButtonForegroundProperty =
            DependencyProperty.Register(
                nameof(ButtonForeground),
                typeof(Brush),
                typeof(FilePickerCustom),
                new PropertyMetadata(null, OnButtonForegroundChanged));

        private static void OnButtonForegroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is FilePickerCustom picker) picker.RefreshButtonForeground();
        }

        public static readonly DependencyProperty NeonProperty =
            DependencyProperty.Register(
                nameof(Neon),
                typeof(bool),
                typeof(FilePickerCustom),
                new PropertyMetadata(false, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonRadiusProperty =
            DependencyProperty.Register(
                nameof(NeonRadius),
                typeof(double),
                typeof(FilePickerCustom),
                new PropertyMetadata(20.0, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonColorProperty =
            DependencyProperty.Register(
                nameof(NeonColor),
                typeof(Media.Color),
                typeof(FilePickerCustom),
                new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

        #endregion

        #region Propriétés

        public string SelectedFilePath
        {
            get => (string)GetValue(SelectedFilePathProperty);
            set => SetValue(SelectedFilePathProperty, value);
        }

        public string Filter
        {
            get => (string)GetValue(FilterProperty);
            set => SetValue(FilterProperty, value);
        }

        public string DialogTitle
        {
            get => (string)GetValue(DialogTitleProperty);
            set => SetValue(DialogTitleProperty, value);
        }

        public FilePickerMode Mode
        {
            get => (FilePickerMode)GetValue(ModeProperty);
            set => SetValue(ModeProperty, value);
        }

        public object ButtonContent
        {
            get => GetValue(ButtonContentProperty);
            set => SetValue(ButtonContentProperty, value);
        }

        public string? InitialDirectory
        {
            get => (string?)GetValue(InitialDirectoryProperty);
            set => SetValue(InitialDirectoryProperty, value);
        }

        public bool IsEditable
        {
            get => (bool)GetValue(IsEditableProperty);
            set => SetValue(IsEditableProperty, value);
        }

        public CornerRadius CornerRadius
        {
            get => (CornerRadius)GetValue(CornerRadiusProperty);
            set => SetValue(CornerRadiusProperty, value);
        }

        public Brush? FocusedBorderBrush
        {
            get => (Brush?)GetValue(FocusedBorderBrushProperty);
            set => SetValue(FocusedBorderBrushProperty, value);
        }

        public string Watermark
        {
            get => (string)GetValue(WatermarkProperty);
            set => SetValue(WatermarkProperty, value);
        }

        public Brush WatermarkColor
        {
            get => (Brush)GetValue(WatermarkColorProperty);
            set => SetValue(WatermarkColorProperty, value);
        }

        public Brush? HoverBackground
        {
            get => (Brush?)GetValue(HoverBackgroundProperty);
            set => SetValue(HoverBackgroundProperty, value);
        }

        public Brush? HoverBorderBrush
        {
            get => (Brush?)GetValue(HoverBorderBrushProperty);
            set => SetValue(HoverBorderBrushProperty, value);
        }

        public Brush ButtonBackground
        {
            get => (Brush)GetValue(ButtonBackgroundProperty);
            set => SetValue(ButtonBackgroundProperty, value);
        }

        public Brush? ButtonHoverBackground
        {
            get => (Brush?)GetValue(ButtonHoverBackgroundProperty);
            set => SetValue(ButtonHoverBackgroundProperty, value);
        }

        public Brush? ButtonForeground
        {
            get => (Brush?)GetValue(ButtonForegroundProperty);
            set => SetValue(ButtonForegroundProperty, value);
        }

        public bool Neon
        {
            get => (bool)GetValue(NeonProperty);
            set => SetValue(NeonProperty, value);
        }

        public Media.Color NeonColor
        {
            get => (Media.Color)GetValue(NeonColorProperty);
            set => SetValue(NeonColorProperty, value);
        }

        public double NeonRadius
        {
            get => (double)GetValue(NeonRadiusProperty);
            set => SetValue(NeonRadiusProperty, value);
        }

        #endregion

        #region Constructeur

        public FilePickerCustom()
        {
            // Défauts neutres posés avec SetCurrentValue (RA5.3) : un
            // Style qui définit Background ou BorderBrush reprend le
            // dessus normalement. Taille de base 200 x 32 (RA5.7),
            // bordure #FFABADB3 (thème blanc), Padding 8,2 : le chemin
            // ne touche pas les coins arrondis.
            SetCurrentValue(BackgroundProperty, Media.Brushes.White);
            SetCurrentValue(BorderBrushProperty, new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FFABADB3")));
            SetCurrentValue(BorderThicknessProperty, new Thickness(1));
            SetCurrentValue(MinWidthProperty, 200.0);
            SetCurrentValue(MinHeightProperty, 32.0);
            SetCurrentValue(PaddingProperty, new Thickness(8, 2, 8, 2));
            SetCurrentValue(VerticalContentAlignmentProperty, VerticalAlignment.Center);
            // Texte noir par défaut (RA5.4, SetValue, pas SetCurrentValue) :
            // le fond du champ est blanc par défaut, donc le texte doit
            // être sombre, sinon il est invisible dans une fenêtre sombre
            // (Foreground clair hérité sur fond blanc). Un attribut en
            // XAML reprend le dessus (posé après le constructeur) ;
            // un Setter de Style, non (valeur locale).
            SetValue(ForegroundProperty, Media.Brushes.Black);

            Template = BuildTemplate();
            RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
        }

        #endregion

        #region Callbacks

        private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is FilePickerCustom picker)
            {
                picker.RefreshNeon();
            }
        }

        #endregion

        #region Néon (lueur sur la bordure, texte net)

        // La lueur est appliquée sur la bordure du champ ("glowBorder"),
        // PAS sur le contrôle entier : le texte reste net (sinon ClearType
        // désactivé + flou). RA8.1 / RA8.2.
        private Border? _glowBorder;
        private Controls.TextBox? _pathTextBox;
        private Controls.Button? _browseButton;
        private Controls.Border? _browseButtonBorder;
        private bool _isBrowseHovered;

        // Fond du bouton au survol quand ButtonHoverBackground vaut null
        // (gris un peu plus foncé que ButtonBackground, visible sur fond
        // clair comme sur fond sombre).
        private static readonly Brush DefaultButtonHoverBackground =
            new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFE0E0E0"));

        private void RefreshNeon()
        {
            if (_glowBorder != null)
            {
                NeonHelper.ApplyEffect(_glowBorder, Neon, NeonColor, NeonRadius);
                Effect = null; // pas de double lueur : elle est sur la couche interne
            }
            else
            {
                // Template pas encore appliqué (constructeur) : fallback temporaire
                NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
            }
        }

        #endregion

        #region Champ et bouton

        // Lecture seule sauf si IsEditable est vrai. Le champ interne est
        // un vrai TextBox : quand il est éditable, son texte est lié en
        // TwoWay à SelectedFilePath (chaque lettre met à jour la propriété).
        private void RefreshReadOnly()
        {
            if (_pathTextBox == null) return;
            _pathTextBox.IsReadOnly = !IsEditable;
        }

        // La bordure du bouton vit dans le template du bouton : elle
        // n'est pas encore créée quand OnApplyTemplate du contrôle tourne
        // (le template du bouton s'applique après). On la retrouve à la
        // demande (même piège que SearchBoxCustom, v24).
        private void EnsureBrowseButtonBorder()
        {
            _browseButtonBorder ??= _browseButton?.Template?.FindName("browseButtonBorder", _browseButton) as Controls.Border;
        }

        // Le bouton suit les coins de DROITE du champ (coins de gauche à 0 :
        // il est collé au champ, pas au bord extérieur).
        private void RefreshButtonCornerRadius()
        {
            EnsureBrowseButtonBorder();
            if (_browseButtonBorder != null)
            {
                _browseButtonBorder.CornerRadius = new CornerRadius(
                    0, CornerRadius.TopRight, CornerRadius.BottomRight, 0);
            }
        }

        // Fond du bouton : au survol, ButtonHoverBackground (ou le gris
        // de repli) ; sinon ButtonBackground.
        private void RefreshButtonBackground()
        {
            RefreshButtonCornerRadius();
            if (_browseButtonBorder == null) return;
            _browseButtonBorder.Background = _isBrowseHovered
                ? (ButtonHoverBackground ?? DefaultButtonHoverBackground)
                : ButtonBackground;
        }

        // Texte du bouton : ButtonForeground, ou Foreground du contrôle.
        private void RefreshButtonForeground()
        {
            if (_browseButton == null) return;
            _browseButton.Foreground = ButtonForeground ?? Foreground;
        }

        private void BrowseButton_MouseEnter(object sender, MouseEventArgs e)
        {
            _isBrowseHovered = true;
            RefreshButtonBackground();
        }

        private void BrowseButton_MouseLeave(object sender, MouseEventArgs e)
        {
            _isBrowseHovered = false;
            RefreshButtonBackground();
        }

        #endregion

        #region Template et événements

        /// <summary>
        /// Événement levé quand l'utilisateur choisit un fichier dans la
        /// boîte de dialogue (clic sur « Ouvrir » / « Enregistrer »).
        /// Le chemin est dans SelectedFilePath. Si l'utilisateur annule,
        /// l'événement n'est PAS levé et SelectedFilePath ne change pas.
        /// Un chemin tapé à la main (IsEditable) ne lève PAS cet événement.
        /// </summary>
        public static readonly RoutedEvent FilePickedEvent = EventManager.RegisterRoutedEvent(
            nameof(FilePicked), RoutingStrategy.Bubble, typeof(RoutedEventHandler), typeof(FilePickerCustom));

        public event RoutedEventHandler FilePicked
        {
            add => AddHandler(FilePickedEvent, value);
            remove => RemoveHandler(FilePickedEvent, value);
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            // RA6.3 : on se désabonne d'abord (sécurité si le template
            // est réappliqué).
            if (_browseButton != null)
            {
                _browseButton.Click -= BrowseButton_Click;
                _browseButton.MouseEnter -= BrowseButton_MouseEnter;
                _browseButton.MouseLeave -= BrowseButton_MouseLeave;
            }

            _glowBorder = Template.FindName("glowBorder", this) as Border;
            _pathTextBox = Template.FindName("pathTextBox", this) as Controls.TextBox;
            _browseButton = Template.FindName("browseButton", this) as Controls.Button;
            // La bordure du bouton n'existe pas encore ici (son template
            // s'applique après) : EnsureBrowseButtonBorder la retrouve
            // à la demande, la première fois qu'on en a besoin.
            _browseButtonBorder = null;

            if (_browseButton != null)
            {
                _browseButton.Click += BrowseButton_Click;
                _browseButton.MouseEnter += BrowseButton_MouseEnter;
                _browseButton.MouseLeave += BrowseButton_MouseLeave;
            }

            // RA6.2 : état visuel initial, à partir des valeurs actuelles
            // (les triggers ne se déclenchent que sur une transition).
            RefreshReadOnly();
            RefreshButtonBackground();
            RefreshButtonForeground();
            RefreshNeon();
        }

        // Clic sur « Parcourir… » : ouvre la boîte de dialogue.
        // Handler d'entrée utilisateur après chargement : pas de null
        // guard ici (RA6.1 — le clic n'arrive qu'une fois le contrôle
        // chargé). Le clic est ignoré si IsEnabled est faux (RA7.3 :
        // le bouton interne hérite IsEnabled, le Click n'arrive pas ;
        // le test reste là en sécurité).
        private void BrowseButton_Click(object sender, RoutedEventArgs e)
        {
            if (!IsEnabled) return;

            FileDialog dialog = Mode == FilePickerMode.Save
                ? new SaveFileDialog()
                : new OpenFileDialog();
            dialog.Filter = Filter ?? "Tous les fichiers|*.*";
            dialog.Title = DialogTitle ?? "Choisir un fichier";

            // Dossier de départ : InitialDirectory si défini, sinon le
            // dossier du fichier déjà choisi (pour rester à côté).
            string? dossierInitial = InitialDirectory;
            if (string.IsNullOrWhiteSpace(dossierInitial)
                && !string.IsNullOrEmpty(SelectedFilePath))
            {
                try
                {
                    string? dossier = System.IO.Path.GetDirectoryName(SelectedFilePath);
                    if (!string.IsNullOrEmpty(dossier) && System.IO.Directory.Exists(dossier))
                    {
                        dossierInitial = dossier;
                    }
                }
                catch (Exception)
                {
                    // Chemin invalide : on laisse Windows choisir.
                }
            }
            if (!string.IsNullOrWhiteSpace(dossierInitial))
            {
                dialog.InitialDirectory = dossierInitial;
            }

            // Nom proposé : celui du fichier déjà choisi (utile en Save :
            // « Enregistrer sous... » propose le même nom).
            if (!string.IsNullOrEmpty(SelectedFilePath))
            {
                dialog.FileName = System.IO.Path.GetFileName(SelectedFilePath);
            }

            bool? resultat = dialog.ShowDialog();
            if (resultat == true && !string.IsNullOrEmpty(dialog.FileName))
            {
                SelectedFilePath = dialog.FileName;
                RaiseEvent(new RoutedEventArgs(FilePickedEvent, this));
            }
            // Annulé (resultat != true) : rien ne change, pas d'événement.
        }

        #endregion

        #region Template

        private Controls.ControlTemplate BuildTemplate()
        {
            WPF.Data.RelativeSource templatedParent =
                new(WPF.Data.RelativeSourceMode.TemplatedParent);

            // Grille racine : DEUX couches superposées.
            // - "glowBorder" : le fond + la bordure du champ (c'est elle
            //   qui porte la lueur néon).
            // - la grille de contenu (chemin + bouton), SANS effet
            //   -> reste nette et lisible.
            FrameworkElementFactory rootGrid = new(typeof(Controls.Grid));
            rootGrid.Name = "fieldGrid";

            FrameworkElementFactory colField = new(typeof(ColumnDefinition));
            colField.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
            FrameworkElementFactory colButton = new(typeof(ColumnDefinition));
            colButton.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
            rootGrid.AppendChild(colField);
            rootGrid.AppendChild(colButton);

            FrameworkElementFactory border = new(typeof(Controls.Border));
            border.Name = "glowBorder";
            border.SetValue(Controls.Grid.ColumnSpanProperty, 2);
            border.SetBinding(
                Controls.Border.BackgroundProperty,
                new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.BorderBrushProperty,
                new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.BorderThicknessProperty,
                new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.CornerRadiusProperty,
                new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });

            // Grille de contenu : [chemin | bouton].
            // Marge = le Padding du contrôle (rien ne touche les coins arrondis).
            FrameworkElementFactory grid = new(typeof(Controls.Grid));
            grid.SetValue(Controls.Grid.ColumnSpanProperty, 2);
            grid.SetBinding(
                FrameworkElement.MarginProperty,
                new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });

            FrameworkElementFactory colText = new(typeof(ColumnDefinition));
            colText.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
            FrameworkElementFactory colBrowse = new(typeof(ColumnDefinition));
            colBrowse.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
            grid.AppendChild(colText);
            grid.AppendChild(colBrowse);

            // Champ du chemin : un vrai TextBox, sans sa propre bordure
            // (la bordure, c'est glowBorder). Son texte est lié en TwoWay
            // à SelectedFilePath, mis à jour à chaque lettre : quand
            // IsEditable est vrai, taper met à jour la propriété tout de
            // suite ; quand il est faux, le champ est en lecture seule et
            // seul le dialogue (ou le code) change le chemin.
            FrameworkElementFactory pathTextBox = new(typeof(Controls.TextBox));
            pathTextBox.Name = "pathTextBox";
            pathTextBox.SetValue(Controls.Grid.ColumnProperty, 0);
            pathTextBox.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            pathTextBox.SetValue(Controls.Control.BorderThicknessProperty, new Thickness(0));
            pathTextBox.SetValue(Controls.Control.BackgroundProperty, Media.Brushes.Transparent);
            pathTextBox.SetValue(Controls.Control.PaddingProperty, new Thickness(0));
            pathTextBox.SetBinding(
                Controls.Control.ForegroundProperty,
                new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
            pathTextBox.SetBinding(
                Controls.Control.FontSizeProperty,
                new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });
            pathTextBox.SetBinding(
                Controls.TextBox.TextProperty,
                new WPF.Data.Binding(nameof(SelectedFilePath))
                {
                    RelativeSource = templatedParent,
                    Mode = BindingMode.TwoWay,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                });

            // Texte d'aide : visible seulement quand aucun fichier n'est
            // choisi (trigger sur SelectedFilePath = ""). Ne capte pas les
            // clics : on peut cliquer "à travers" pour mettre le focus
            // dans le champ. Opacité fixe 0,6, comme un vrai placeholder.
            FrameworkElementFactory watermark = new(typeof(Controls.TextBlock));
            watermark.Name = "watermark";
            watermark.SetValue(Controls.Grid.ColumnProperty, 0);
            watermark.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            watermark.SetValue(UIElement.IsHitTestVisibleProperty, false);
            watermark.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
            watermark.SetValue(UIElement.OpacityProperty, 0.6);
            watermark.SetBinding(
                Controls.TextBlock.TextProperty,
                new WPF.Data.Binding(nameof(Watermark)) { RelativeSource = templatedParent });
            watermark.SetBinding(
                Controls.TextBlock.ForegroundProperty,
                new WPF.Data.Binding(nameof(WatermarkColor)) { RelativeSource = templatedParent });
            watermark.SetBinding(
                Controls.TextBlock.FontSizeProperty,
                new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });

            // Bouton « Parcourir… » : un vrai bouton, cliquable, avec un
            // fond de survol posé en code (RefreshButtonBackground).
            // Focusable = faux : le focus reste dans le champ (et le
            // clic ne fait pas perdre le focus au champ).
            FrameworkElementFactory browseButton = new(typeof(Controls.Button));
            browseButton.Name = "browseButton";
            browseButton.SetValue(Controls.Grid.ColumnProperty, 1);
            browseButton.SetValue(FrameworkElement.FocusableProperty, false);
            browseButton.SetValue(FrameworkElement.MinWidthProperty, 90.0);
            browseButton.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch);
            browseButton.SetValue(FrameworkElement.MarginProperty, new Thickness(8, 0, 0, 0));
            browseButton.SetValue(FrameworkElement.CursorProperty, Cursors.Hand);
            browseButton.SetValue(Controls.Control.TemplateProperty, BuildBrowseButtonTemplate());
            browseButton.SetBinding(
                Controls.ContentControl.ContentProperty,
                new WPF.Data.Binding(nameof(ButtonContent)) { RelativeSource = templatedParent });

            grid.AppendChild(pathTextBox);
            grid.AppendChild(watermark);
            grid.AppendChild(browseButton);
            rootGrid.AppendChild(border);
            rootGrid.AppendChild(grid);

            Controls.ControlTemplate template = new(typeof(FilePickerCustom));
            template.VisualTree = rootGrid;

            // Survol : fond HoverBackground, ou Background si non défini
            // (FirstNonNullBrushConverter : premier Brush non nul).
            Trigger hoverBackgroundTrigger = new()
            {
                Property = UIElement.IsMouseOverProperty,
                Value = true
            };
            MultiBinding hoverBackgroundBinding = new() { Converter = new FirstNonNullBrushConverter() };
            hoverBackgroundBinding.Bindings.Add(new WPF.Data.Binding(nameof(HoverBackground)) { RelativeSource = templatedParent });
            hoverBackgroundBinding.Bindings.Add(new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
            hoverBackgroundTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BackgroundProperty,
                TargetName = "glowBorder",
                Value = hoverBackgroundBinding
            });
            template.Triggers.Add(hoverBackgroundTrigger);

            // Survol : bordure HoverBorderBrush, ou BorderBrush si non définie.
            // (Ajouté AVANT le focus : quand le champ a le focus ET la souris
            // dessus, c'est le focus qui gagne, comme sur les autres champs.)
            Trigger hoverBorderTrigger = new()
            {
                Property = UIElement.IsMouseOverProperty,
                Value = true
            };
            MultiBinding hoverBorderBinding = new() { Converter = new FirstNonNullBrushConverter() };
            hoverBorderBinding.Bindings.Add(new WPF.Data.Binding(nameof(HoverBorderBrush)) { RelativeSource = templatedParent });
            hoverBorderBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
            hoverBorderTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BorderBrushProperty,
                TargetName = "glowBorder",
                Value = hoverBorderBinding
            });
            template.Triggers.Add(hoverBorderTrigger);

            // Focus clavier : bordure FocusedBorderBrush, ou BorderBrush si non définie.
            Trigger focusTrigger = new()
            {
                Property = UIElement.IsKeyboardFocusWithinProperty,
                Value = true
            };
            MultiBinding focusBinding = new() { Converter = new FirstNonNullBrushConverter() };
            focusBinding.Bindings.Add(new WPF.Data.Binding(nameof(FocusedBorderBrush)) { RelativeSource = templatedParent });
            focusBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
            focusTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BorderBrushProperty,
                TargetName = "glowBorder",
                Value = focusBinding
            });
            template.Triggers.Add(focusTrigger);

            // Aucun fichier choisi : le texte d'aide apparaît.
            Trigger emptyTrigger = new()
            {
                Property = SelectedFilePathProperty,
                Value = ""
            };
            emptyTrigger.Setters.Add(new Setter
            {
                Property = UIElement.VisibilityProperty,
                TargetName = "watermark",
                Value = Visibility.Visible
            });
            template.Triggers.Add(emptyTrigger);

            // Désactivé : champ estompé.
            Trigger disabledTrigger = new()
            {
                Property = UIElement.IsEnabledProperty,
                Value = false
            };
            disabledTrigger.Setters.Add(new Setter
            {
                Property = UIElement.OpacityProperty,
                TargetName = "fieldGrid",
                Value = 0.5
            });
            template.Triggers.Add(disabledTrigger);

            return template;
        }

        /// <summary>
        /// Template du bouton « Parcourir… » : une bordure (le fond de
        /// survol est posé en code, RefreshButtonBackground) + le contenu
        /// (ButtonContent, affiché par le ContentPresenter). Les coins de
        /// gauche sont à 0, ceux de droite suivent le CornerRadius du
        /// champ (RefreshButtonCornerRadius).
        /// </summary>
        private static Controls.ControlTemplate BuildBrowseButtonTemplate()
        {
            FrameworkElementFactory border = new(typeof(Controls.Border));
            border.Name = "browseButtonBorder";
            border.SetValue(Controls.Border.BackgroundProperty, Media.Brushes.Transparent);

            // NOTE : "Content" en chaîne, pas nameof(Content) : la classe
            // FilePickerCustom n'a pas de propriété Content (c'est le
            // Button, le TemplatedParent de ce template, qui l'a).
            FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
            presenter.SetBinding(
                Controls.ContentPresenter.ContentProperty,
                new WPF.Data.Binding("Content")
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Center);
            presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);

            border.AppendChild(presenter);
            Controls.ControlTemplate template = new(typeof(Controls.Button));
            template.VisualTree = border;
            return template;
        }

        #endregion
    }

    #endregion

    #region Converters (propres à ColorPickerCustom)

    /// <summary>
    /// Convertit une Color en SolidColorBrush (pour l'aperçu et les fonds
    /// liés à SelectedColor). ConvertBack : non supporté.
    /// </summary>
    public class ColorToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is Media.Color couleur)
            {
                SolidColorBrush pinceau = new(couleur);
                pinceau.Freeze();
                return pinceau;
            }
            return Media.Brushes.Transparent;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>
    /// Convertit une Color en texte hex "#RRGGBB" (pour l'affichage à
    /// côté de l'aperçu). ConvertBack : non supporté (la saisie hex
    /// passe par TryParseHex, dans le contrôle).
    /// </summary>
    public class ColorToHexConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is Media.Color couleur)
                return ColorPickerCustom.ToHex(couleur);
            return string.Empty;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    #endregion

    #region ColorPickerCustom

    /// <summary>
    /// Arguments de l'événement ColorChanged : l'ancienne et la nouvelle
    /// couleur. La couleur courante est aussi lisible via SelectedColor.
    /// </summary>
    public class ColorChangedEventArgs : RoutedEventArgs
    {
        public ColorChangedEventArgs(RoutedEvent routedEvent, Media.Color ancienneCouleur, Media.Color nouvelleCouleur)
            : base(routedEvent)
        {
            OldColor = ancienneCouleur;
            NewColor = nouvelleCouleur;
        }

        public Media.Color OldColor { get; }

        public Media.Color NewColor { get; }
    }

    public delegate void ColorChangedEventHandler(object sender, ColorChangedEventArgs e);

    /// <summary>
    /// Sélecteur de couleur : un champ qui montre la couleur choisie
    /// (aperçu + code hex, visibles même quand la Popup est fermée) et
    /// une Popup qui s'ouvre au clic : palette prédéfinie, trois
    /// curseurs R / V / B (0-255) et un champ Hex (#RRGGBB).
    ///
    /// Récupérer la valeur :
    /// - en XAML : SelectedColor="{Binding MaCouleur, Mode=TwoWay}" ou
    ///   Background="{Binding SelectedColor, ElementName=monPicker,
    ///   Converter={StaticResource CouleurVersPinceau}}" ;
    /// - en code-behind : monPicker.SelectedColor (Color) ou
    ///   monPicker.ColorChanged += ... (e.NewColor).
    /// </summary>
    public class ColorPickerCustom : Control
    {
        #region Dependency Properties

        /// <summary>
        /// La couleur choisie. Bindable dans les deux sens (TwoWay par
        /// défaut). Défaut : noir — sur le fond blanc du champ (RA5.7),
        /// le noir est la seule couleur sombre évidente : un défaut blanc
        /// serait invisible sur le fond blanc. Changer la valeur en code
        /// met à jour les curseurs, le champ Hex et l'aperçu.
        /// </summary>
        public static readonly DependencyProperty SelectedColorProperty =
            DependencyProperty.Register(
                nameof(SelectedColor),
                typeof(Media.Color),
                typeof(ColorPickerCustom),
                new FrameworkPropertyMetadata(
                    Media.Colors.Black,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    OnSelectedColorChanged));

        /// <summary>
        /// La palette de couleurs prédéfinies (cliquables dans la Popup).
        /// ObservableCollection : on peut ajouter / retirer des couleurs
        /// en code, la palette se reconstruit toute seule. Défaut : 16
        /// couleurs (noir, blanc, gris, rouge, orange, jaune, lime,
        /// vert, cyan, bleu, marine, violet, magenta, rose, brun,
        /// sarcelle). Chaque contrôle a SA propre collection (créée dans
        /// le constructeur) : modifier la palette d'un picker ne touche
        /// pas celle des autres.
        /// </summary>
        public static readonly DependencyProperty PresetColorsProperty =
            DependencyProperty.Register(
                nameof(PresetColors),
                typeof(ObservableCollection<Media.Color>),
                typeof(ColorPickerCustom),
                new PropertyMetadata(null, OnPresetColorsChanged));

        /// <summary>
        /// La Popup est-elle ouverte ? (lecture/écriture en code/XAML).
        /// Même nom que le ComboBox WPF (RA2.3 : propriété de base).
        /// </summary>
        public static readonly DependencyProperty IsDropDownOpenProperty =
            DependencyProperty.Register(
                nameof(IsDropDownOpen),
                typeof(bool),
                typeof(ColorPickerCustom),
                new PropertyMetadata(false));

        /// <summary>
        /// Coins arrondis du champ (et de la Popup). 0 = rectangle vif.
        /// </summary>
        public static readonly DependencyProperty CornerRadiusProperty =
            DependencyProperty.Register(
                nameof(CornerRadius),
                typeof(CornerRadius),
                typeof(ColorPickerCustom),
                new PropertyMetadata(new CornerRadius(10)));

        /// <summary>
        /// Couleur de la bordure quand le champ a le focus (clavier) ou
        /// quand la Popup est ouverte. null (défaut) = garde BorderBrush.
        /// </summary>
        public static readonly DependencyProperty FocusedBorderBrushProperty =
            DependencyProperty.Register(
                nameof(FocusedBorderBrush),
                typeof(Brush),
                typeof(ColorPickerCustom),
                new PropertyMetadata(null));

        /// <summary>
        /// Texte d'aide du champ Hex, dans la Popup (ex. "#RRGGBB").
        /// Il apparaît seulement quand le champ Hex est vide (quand on
        /// efface son contenu pour taper un nouveau code).
        /// </summary>
        public static readonly DependencyProperty HexWatermarkProperty =
            DependencyProperty.Register(
                nameof(HexWatermark),
                typeof(string),
                typeof(ColorPickerCustom),
                new PropertyMetadata("#RRGGBB", OnHexWatermarkChanged));

        /// <summary>
        /// Couleur du texte d'aide du champ Hex. Défaut : gris #FF808080.
        /// </summary>
        public static readonly DependencyProperty HexWatermarkColorProperty =
            DependencyProperty.Register(
                nameof(HexWatermarkColor),
                typeof(Brush),
                typeof(ColorPickerCustom),
                new PropertyMetadata(new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#FF808080"))));

        public static readonly DependencyProperty NeonProperty =
            DependencyProperty.Register(
                nameof(Neon),
                typeof(bool),
                typeof(ColorPickerCustom),
                new PropertyMetadata(false, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonRadiusProperty =
            DependencyProperty.Register(
                nameof(NeonRadius),
                typeof(double),
                typeof(ColorPickerCustom),
                new PropertyMetadata(20.0, OnNeonPropertyChanged));

        public static readonly DependencyProperty NeonColorProperty =
            DependencyProperty.Register(
                nameof(NeonColor),
                typeof(Media.Color),
                typeof(ColorPickerCustom),
                new PropertyMetadata(Media.Colors.Cyan, OnNeonPropertyChanged));

        #endregion

        #region Propriétés

        public Media.Color SelectedColor
        {
            get => (Media.Color)GetValue(SelectedColorProperty);
            set => SetValue(SelectedColorProperty, value);
        }

        public ObservableCollection<Media.Color>? PresetColors
        {
            get => (ObservableCollection<Media.Color>?)GetValue(PresetColorsProperty);
            set => SetValue(PresetColorsProperty, value);
        }

        public bool IsDropDownOpen
        {
            get => (bool)GetValue(IsDropDownOpenProperty);
            set => SetValue(IsDropDownOpenProperty, value);
        }

        public CornerRadius CornerRadius
        {
            get => (CornerRadius)GetValue(CornerRadiusProperty);
            set => SetValue(CornerRadiusProperty, value);
        }

        public Brush? FocusedBorderBrush
        {
            get => (Brush?)GetValue(FocusedBorderBrushProperty);
            set => SetValue(FocusedBorderBrushProperty, value);
        }

        public string HexWatermark
        {
            get => (string)GetValue(HexWatermarkProperty);
            set => SetValue(HexWatermarkProperty, value);
        }

        public Brush HexWatermarkColor
        {
            get => (Brush)GetValue(HexWatermarkColorProperty);
            set => SetValue(HexWatermarkColorProperty, value);
        }

        public bool Neon
        {
            get => (bool)GetValue(NeonProperty);
            set => SetValue(NeonProperty, value);
        }

        public Media.Color NeonColor
        {
            get => (Media.Color)GetValue(NeonColorProperty);
            set => SetValue(NeonColorProperty, value);
        }

        public double NeonRadius
        {
            get => (double)GetValue(NeonRadiusProperty);
            set => SetValue(NeonRadiusProperty, value);
        }

        #endregion

        #region Événement ColorChanged

        /// <summary>
        /// Déclenché quand la couleur change, d'où que vienne le
        /// changement : palette, curseur, champ Hex, code ou binding.
        /// e.OldColor / e.NewColor donnent l'ancienne et la nouvelle.
        /// Levée une seule fois par changement, dans le callback de
        /// SelectedColor (pas dans chaque handler) : pas de doublon quand
        /// un curseur et le champ Hex se mettent à jour ensemble.
        /// </summary>
        public static readonly RoutedEvent ColorChangedEvent = EventManager.RegisterRoutedEvent(
            nameof(ColorChanged), RoutingStrategy.Bubble, typeof(ColorChangedEventHandler), typeof(ColorPickerCustom));

        public event ColorChangedEventHandler ColorChanged
        {
            add => AddHandler(ColorChangedEvent, value);
            remove => RemoveHandler(ColorChangedEvent, value);
        }

        #endregion

        #region Champs

        private Controls.Button? _fieldButton;
        private Popup? _popup;
        private UniformGrid? _presetGrid;
        private Controls.Slider? _sliderR;
        private Controls.Slider? _sliderV;
        private Controls.Slider? _sliderB;
        private Controls.TextBlock? _valueR;
        private Controls.TextBlock? _valueV;
        private Controls.TextBlock? _valueB;
        private Controls.TextBox? _hexBox;
        private Controls.TextBlock? _hexWatermark;

        // Bordure du champ, pour la lueur néon (voir RefreshNeon).
        private Border? _glowBorder;

        // Dernière position du contrôle à l'écran (pour faire suivre la Popup).
        private Point _dernierePosition;

        // Drapeau de réentrance : pendant qu'on recopie SelectedColor
        // vers les curseurs / le champ Hex, on ne doit pas relire ces
        // mêmes curseurs pour réécrire SelectedColor (boucle infinie).
        private bool _isSyncing;

        #endregion

        #region Constructeur

        public ColorPickerCustom()
        {
            // Mêmes défauts classiques que les autres champs (fond blanc,
            // bordure grise, taille de base). Posés avec SetCurrentValue :
            // un Style ou une valeur en XAML reprend le dessus normalement.
            SetCurrentValue(BackgroundProperty, Media.Brushes.White);
            SetCurrentValue(BorderBrushProperty, new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FFABADB3")));
            SetCurrentValue(BorderThicknessProperty, new Thickness(1));
            SetCurrentValue(MinWidthProperty, 200.0);
            SetCurrentValue(MinHeightProperty, 32.0);
            SetCurrentValue(PaddingProperty, new Thickness(8, 2, 8, 2));
            SetCurrentValue(VerticalContentAlignmentProperty, VerticalAlignment.Center);
            // Texte noir par défaut : le fond du champ est blanc par défaut,
            // donc le texte (le code hex) doit être sombre, sinon il est
            // invisible dans une fenêtre sombre (Foreground clair hérité
            // sur fond blanc). Posé avec SetValue (valeur locale, RA5.4) :
            // SetCurrentValue perd contre l'héritage. Un attribut en XAML
            // reprend le dessus (posé après le constructeur) ; un Setter
            // de Style, non.
            SetValue(ForegroundProperty, Media.Brushes.Black);

            // Chaque contrôle a SA palette par défaut (une collection
            // neuve) : si la palette par défaut était partagée entre tous
            // les pickers, ajouter une couleur à l'un l'ajouterait à tous.
            if (PresetColors == null)
                SetCurrentValue(PresetColorsProperty, DefaultPresetColors());

            Template = BuildTemplate();
            RefreshNeon(); // fallback sur le contrôle tant que le template n'est pas appliqué
        }

        /// <summary>
        /// La palette par défaut : 16 couleurs, une collection neuve à
        /// chaque appel (voir le constructeur).
        /// </summary>
        public static ObservableCollection<Media.Color> DefaultPresetColors()
        {
            return new ObservableCollection<Media.Color>
            {
                Media.Colors.Black, Media.Colors.White,
                Media.Colors.Gray, Media.Colors.Red,
                Media.Colors.Orange, Media.Colors.Yellow,
                Media.Colors.Lime, Media.Colors.Green,
                Media.Colors.Cyan, Media.Colors.Blue,
                Media.Colors.Navy, Media.Colors.Purple,
                Media.Colors.Magenta, Media.Colors.Pink,
                Media.Colors.Brown, Media.Colors.Teal
            };
        }

        #endregion

        #region Callbacks

        private static void OnSelectedColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ColorPickerCustom picker)
            {
                Media.Color ancienne = e.OldValue is Media.Color a ? a : Media.Colors.Black;
                Media.Color nouvelle = e.NewValue is Media.Color n ? n : Media.Colors.Black;
                picker.RefreshFromColor();
                picker.RaiseEvent(new ColorChangedEventArgs(ColorChangedEvent, ancienne, nouvelle));
            }
        }

        private static void OnPresetColorsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ColorPickerCustom picker)
            {
                if (e.OldValue is ObservableCollection<Media.Color> ancienne)
                    ancienne.CollectionChanged -= picker.PresetColors_CollectionChanged;
                if (e.NewValue is ObservableCollection<Media.Color> nouvelle)
                    nouvelle.CollectionChanged += picker.PresetColors_CollectionChanged;
                picker.RefreshPresets();
            }
        }

        private void PresetColors_CollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            RefreshPresets();
        }

        private static void OnHexWatermarkChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ColorPickerCustom picker) picker.RefreshHexWatermark();
        }

        private static void OnNeonPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is ColorPickerCustom picker) picker.RefreshNeon();
        }

        #endregion

        #region Synchronisation (SelectedColor <-> curseurs / Hex)

        /// <summary>
        /// Recopie SelectedColor vers les curseurs, leurs valeurs et le
        /// champ Hex. Appelée par le callback de SelectedColor et dans
        /// OnApplyTemplate (RA6.2 : état initial). Le drapeau _isSyncing
        /// empêche les handlers des curseurs de réécrire SelectedColor
        /// pendant la recopie (boucle de mise à jour).
        /// </summary>
        private void RefreshFromColor()
        {
            if (_isSyncing) return;
            _isSyncing = true;
            try
            {
                Media.Color couleur = SelectedColor;
                if (_sliderR != null) _sliderR.Value = couleur.R;
                if (_sliderV != null) _sliderV.Value = couleur.G;
                if (_sliderB != null) _sliderB.Value = couleur.B;
                if (_valueR != null) _valueR.Text = couleur.R.ToString(CultureInfo.InvariantCulture);
                if (_valueV != null) _valueV.Text = couleur.G.ToString(CultureInfo.InvariantCulture);
                if (_valueB != null) _valueB.Text = couleur.B.ToString(CultureInfo.InvariantCulture);
                // On n'écrase pas la frappe en cours : si l'utilisateur
                // est en train de taper dans le champ Hex, son texte
                // reste tel quel jusqu'à Entrée / perte de focus.
                if (_hexBox != null && !_hexBox.IsFocused)
                    _hexBox.Text = ToHex(couleur);
                RefreshHexWatermark();
            }
            finally
            {
                _isSyncing = false;
            }
        }

        /// <summary>
        /// Watermark du champ Hex : visible seulement quand le champ est
        /// vide (RA6.1 : null guard, TextChanged se déclenche au parsing).
        /// </summary>
        private void RefreshHexWatermark()
        {
            if (_hexWatermark == null || _hexBox == null) return;
            _hexWatermark.Visibility = string.IsNullOrEmpty(_hexBox.Text)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        /// <summary>
        /// Reconstruit la palette cliquable à partir de PresetColors.
        /// Chaque pastille est un vrai Button (clavier + Tab) avec un
        /// template simple (bordure + fond = la couleur).
        /// </summary>
        private void RefreshPresets()
        {
            if (_presetGrid == null) return;
            _presetGrid.Children.Clear();
            if (PresetColors == null) return;
            foreach (Media.Color couleur in PresetColors)
            {
                Controls.Button pastille = new()
                {
                    Tag = couleur,
                    Width = 24,
                    Height = 24,
                    Margin = new Thickness(2),
                    FocusVisualStyle = null,
                    Background = new SolidColorBrush(couleur),
                    BorderBrush = new SolidColorBrush(
                        (Color)ColorConverter.ConvertFromString("#FFABADB3")),
                    BorderThickness = new Thickness(1),
                    Template = BuildPresetButtonTemplate()
                };
                pastille.Click += PresetButton_Click;
                _presetGrid.Children.Add(pastille);
            }
        }

        // Clic sur une pastille : la couleur est choisie et la Popup se
        // referme (le clic a déjà posé la sélection via SelectedColor).
        private void PresetButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Controls.Button pastille && pastille.Tag is Media.Color couleur)
            {
                SelectedColor = couleur;
                IsDropDownOpen = false;
                Focus();
            }
        }

        #endregion

        #region Curseurs R / V / B et champ Hex

        // Un curseur a bougé : on reconstruit la couleur à partir des
        // trois curseurs. RA6.1 : null guards (ValueChanged se déclenche
        // pendant le parsing, avant que les trois curseurs existent).
        // Le drapeau _isSyncing ignore les mouvements qu'on vient juste
        // de poser nous-mêmes dans RefreshFromColor.
        private void Slider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_isSyncing) return;
            if (_sliderR == null || _sliderV == null || _sliderB == null) return;
            Media.Color couleur = Media.Color.FromRgb(
                (byte)_sliderR.Value,
                (byte)_sliderV.Value,
                (byte)_sliderB.Value);
            if (couleur != SelectedColor)
                SelectedColor = couleur;
        }

        // Frappe dans le champ Hex : le watermark apparaît / disparaît.
        private void HexBox_TextChanged(object sender, Controls.TextChangedEventArgs e)
        {
            RefreshHexWatermark();
        }

        // Entrée = valider le code hex, Échap = annuler la frappe et
        // refermer la Popup (le champ reprend la couleur courante).
        private void HexBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (_hexBox == null) return;
            if (e.Key == Key.Enter)
            {
                CommitHex();
                IsDropDownOpen = false;
                Focus();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                _hexBox.Text = ToHex(SelectedColor);
                IsDropDownOpen = false;
                Focus();
                e.Handled = true;
            }
        }

        // Perte de focus = valider aussi (comme le DatePickerCustom :
        // Entrée et perte de focus partagent la même méthode).
        private void HexBox_LostFocus(object sender, RoutedEventArgs e)
        {
            CommitHex();
        }

        /// <summary>
        /// Valide le contenu du champ Hex : si c'est un code valide, la
        /// couleur change (et ColorChanged se déclenche) ; sinon le champ
        /// reprend la couleur courante (l'ancienne valeur revient, rien
        /// n'est perdu). RA6.1 : null guard.
        /// </summary>
        private void CommitHex()
        {
            if (_hexBox == null) return;
            if (TryParseHex(_hexBox.Text, out Media.Color couleur))
            {
                if (couleur != SelectedColor)
                    SelectedColor = couleur;
                else
                    _hexBox.Text = ToHex(couleur);
            }
            else
            {
                _hexBox.Text = ToHex(SelectedColor);
            }
            RefreshHexWatermark();
        }

        /// <summary>
        /// Formate une couleur en "#RRGGBB" (majuscules, invariant).
        /// </summary>
        public static string ToHex(Media.Color couleur)
        {
            return string.Create(CultureInfo.InvariantCulture,
                $"#{couleur.R:X2}{couleur.G:X2}{couleur.B:X2}");
        }

        /// <summary>
        /// Lit un code hex : "#RRGGBB" ou "RRGGBB", et aussi la forme
        /// courte "#RGB" (chaque chiffre est doublé : "#F0A" = "#FF00AA").
        /// Espaces autour tolérés, casse indifférente. Tout le reste est
        /// refusé (le champ reprend alors la couleur courante).
        /// </summary>
        public static bool TryParseHex(string? texte, out Media.Color couleur)
        {
            couleur = Media.Colors.Black;
            if (string.IsNullOrWhiteSpace(texte)) return false;
            string hex = texte.Trim();
            if (hex.StartsWith("#", StringComparison.Ordinal))
                hex = hex[1..];
            if (hex.Length == 3)
            {
                hex = new string(new[]
                {
                    hex[0], hex[0], hex[1], hex[1], hex[2], hex[2]
                });
            }
            if (hex.Length != 6) return false;
            if (!int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int valeur))
                return false;
            couleur = Media.Color.FromRgb(
                (byte)((valeur >> 16) & 0xFF),
                (byte)((valeur >> 8) & 0xFF),
                (byte)(valeur & 0xFF));
            return true;
        }

        #endregion

        #region Néon (lueur sur la bordure, texte net)

        private void RefreshNeon()
        {
            if (_glowBorder != null)
            {
                NeonHelper.ApplyEffect(_glowBorder, Neon, NeonColor, NeonRadius);
                Effect = null; // pas de double lueur : elle est sur la couche interne
            }
            else
            {
                // Template pas encore appliqué (constructeur) : fallback temporaire
                NeonHelper.ApplyEffect(this, Neon, NeonColor, NeonRadius);
            }
        }

        #endregion

        #region Template et événements

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            // On se désabonne d'abord (sécurité si le template est réappliqué, RA6.3).
            if (_fieldButton != null) _fieldButton.Click -= FieldButton_Click;
            if (_popup != null) _popup.Opened -= Popup_Opened;
            if (_popup != null) _popup.Closed -= Popup_Closed;
            if (_sliderR != null) _sliderR.ValueChanged -= Slider_ValueChanged;
            if (_sliderV != null) _sliderV.ValueChanged -= Slider_ValueChanged;
            if (_sliderB != null) _sliderB.ValueChanged -= Slider_ValueChanged;
            if (_hexBox != null)
            {
                _hexBox.TextChanged -= HexBox_TextChanged;
                _hexBox.KeyDown -= HexBox_KeyDown;
                _hexBox.LostFocus -= HexBox_LostFocus;
            }

            _fieldButton = Template.FindName("fieldButton", this) as Controls.Button;
            _popup = Template.FindName("popup", this) as Popup;
            _presetGrid = Template.FindName("presetGrid", this) as UniformGrid;
            _sliderR = Template.FindName("sliderR", this) as Controls.Slider;
            _sliderV = Template.FindName("sliderV", this) as Controls.Slider;
            _sliderB = Template.FindName("sliderB", this) as Controls.Slider;
            _valueR = Template.FindName("valueR", this) as Controls.TextBlock;
            _valueV = Template.FindName("valueV", this) as Controls.TextBlock;
            _valueB = Template.FindName("valueB", this) as Controls.TextBlock;
            _hexBox = Template.FindName("hexBox", this) as Controls.TextBox;
            _hexWatermark = Template.FindName("hexWatermark", this) as Controls.TextBlock;
            _glowBorder = Template.FindName("glowBorder", this) as Border;

            if (_fieldButton != null) _fieldButton.Click += FieldButton_Click;
            if (_popup != null)
            {
                _popup.PlacementTarget = this;
                _popup.Opened += Popup_Opened;
                _popup.Closed += Popup_Closed;
            }
            if (_sliderR != null) _sliderR.ValueChanged += Slider_ValueChanged;
            if (_sliderV != null) _sliderV.ValueChanged += Slider_ValueChanged;
            if (_sliderB != null) _sliderB.ValueChanged += Slider_ValueChanged;
            if (_hexBox != null)
            {
                _hexBox.TextChanged += HexBox_TextChanged;
                _hexBox.KeyDown += HexBox_KeyDown;
                _hexBox.LostFocus += HexBox_LostFocus;
            }

            // État initial (RA6.2) : la palette, les curseurs et le champ
            // Hex reflètent SelectedColor dès l'affichage.
            RefreshPresets();
            RefreshFromColor();
            RefreshNeon();
        }

        private void FieldButton_Click(object sender, RoutedEventArgs e)
        {
            IsDropDownOpen = !IsDropDownOpen;
        }

        // La Popup vient de s'ouvrir : le focus va au champ Hex (on peut
        // taper un code tout de suite) et on commence à suivre le champ.
        private void Popup_Opened(object? sender, EventArgs e)
        {
            _hexBox?.Focus();

            // La Popup doit suivre le champ quand on défile (un Popup ne
            // le fait pas tout seul : c'est une fenêtre à part). On
            // surveille la position tant que la Popup est ouverte.
            _dernierePosition = PointToScreen(new Point(0, 0));
            LayoutUpdated += SuivreCible;
        }

        private void Popup_Closed(object? sender, EventArgs e)
        {
            LayoutUpdated -= SuivreCible;
            // La Popup se referme : une frappe hex non validée est
            // annulée, le champ reprend la couleur courante.
            if (_hexBox != null && !_hexBox.IsFocused)
                _hexBox.Text = ToHex(SelectedColor);
        }

        private void SuivreCible(object? sender, EventArgs e)
        {
            if (_popup == null || !_popup.IsOpen) return;

            Point position = PointToScreen(new Point(0, 0));
            if (position != _dernierePosition)
            {
                _dernierePosition = position;
                // Force le Popup à se repositionner sous son champ : on
                // bouge le décalage de 1 px puis on le remet (sans clignotement).
                double decalage = _popup.HorizontalOffset;
                _popup.HorizontalOffset = decalage + 1;
                _popup.HorizontalOffset = decalage;
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (!IsDropDownOpen && (e.Key == Key.Down || e.Key == Key.Enter || e.Key == Key.Space))
            {
                IsDropDownOpen = true;
                e.Handled = true;
            }
            else if (IsDropDownOpen && e.Key == Key.Escape)
            {
                IsDropDownOpen = false;
                e.Handled = true;
            }
        }

        /// <summary>
        /// Largeur désirée : si le conteneur ne donne pas de largeur
        /// (Canvas, colonne Auto, StackPanel...), la largeur désirée
        /// serait celle du texte hex et le champ grandirait avec.
        /// On plafonne à MinWidth (200 par défaut) : le champ garde sa
        /// taille, comme un ComboBox classique dans une grille.
        /// </summary>
        protected override Size MeasureOverride(Size availableSize)
        {
            Size size = base.MeasureOverride(availableSize);

            if (double.IsInfinity(availableSize.Width))
            {
                size.Width = MinWidth;
            }
            return size;
        }

        #endregion

        #region Template

        private Controls.ControlTemplate BuildTemplate()
        {
            WPF.Data.RelativeSource templatedParent =
                new(WPF.Data.RelativeSourceMode.TemplatedParent);

            // Grille racine : DEUX couches superposées.
            // - "glowBorder" : le fond + la bordure du champ (c'est elle
            //   qui porte la lueur néon).
            // - "fieldButton" : le champ cliquable (aperçu + hex + flèche),
            //   SANS effet -> reste net et lisible.
            // - "popup" : la palette + curseurs + champ Hex (fenêtre
            //   flottante, ne prend pas de place dans la mise en page).
            FrameworkElementFactory rootGrid = new(typeof(Controls.Grid));
            rootGrid.Name = "fieldGrid";

            FrameworkElementFactory border = new(typeof(Controls.Border));
            border.Name = "glowBorder";
            border.SetBinding(
                Controls.Border.BackgroundProperty,
                new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.BorderBrushProperty,
                new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.BorderThicknessProperty,
                new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.CornerRadiusProperty,
                new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });

            // Bouton du champ : transparent, il couvre tout le champ.
            // (Le focus reste sur lui : c'est l'arrêt Tab du contrôle.)
            FrameworkElementFactory fieldButton = new(typeof(Controls.Button));
            fieldButton.Name = "fieldButton";
            fieldButton.SetValue(Controls.Control.BackgroundProperty, Media.Brushes.Transparent);
            fieldButton.SetValue(Controls.Control.BorderThicknessProperty, new Thickness(0));
            fieldButton.SetValue(Controls.Control.TemplateProperty, BuildFieldButtonTemplate());

            // Contenu du bouton : [aperçu | code hex | flèche ▼].
            // Marge = le Padding du contrôle (rien ne touche les coins arrondis).
            FrameworkElementFactory contentGrid = new(typeof(Controls.Grid));
            contentGrid.SetBinding(
                FrameworkElement.MarginProperty,
                new WPF.Data.Binding(nameof(Padding)) { RelativeSource = templatedParent });

            FrameworkElementFactory colSwatch = new(typeof(ColumnDefinition));
            colSwatch.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
            FrameworkElementFactory colHex = new(typeof(ColumnDefinition));
            colHex.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
            FrameworkElementFactory colArrow = new(typeof(ColumnDefinition));
            colArrow.SetValue(ColumnDefinition.WidthProperty, GridLength.Auto);
            contentGrid.AppendChild(colSwatch);
            contentGrid.AppendChild(colHex);
            contentGrid.AppendChild(colArrow);

            // L'aperçu : un rectangle qui montre la couleur choisie,
            // visible même quand la Popup est fermée. Ses coins suivent
            // le CornerRadius du champ.
            FrameworkElementFactory swatch = new(typeof(Controls.Border));
            swatch.Name = "swatchBorder";
            swatch.SetValue(Controls.Grid.ColumnProperty, 0);
            swatch.SetValue(FrameworkElement.WidthProperty, 28.0);
            swatch.SetValue(FrameworkElement.HeightProperty, 28.0);
            swatch.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            swatch.SetValue(Controls.Border.BorderThicknessProperty, new Thickness(1));
            swatch.SetBinding(
                Controls.Border.BorderBrushProperty,
                new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
            swatch.SetBinding(
                Controls.Border.CornerRadiusProperty,
                new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });
            swatch.SetBinding(
                Controls.Border.BackgroundProperty,
                new WPF.Data.Binding(nameof(SelectedColor))
                {
                    RelativeSource = templatedParent,
                    Converter = new ColorToBrushConverter()
                });

            // Le code hex de la couleur choisie, à côté de l'aperçu.
            FrameworkElementFactory hexText = new(typeof(Controls.TextBlock));
            hexText.SetValue(Controls.Grid.ColumnProperty, 1);
            hexText.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            hexText.SetValue(FrameworkElement.MarginProperty, new Thickness(8, 0, 0, 0));
            hexText.SetBinding(
                Controls.TextBlock.ForegroundProperty,
                new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
            hexText.SetBinding(
                Controls.TextBlock.FontSizeProperty,
                new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });
            hexText.SetBinding(
                Controls.TextBlock.TextProperty,
                new WPF.Data.Binding(nameof(SelectedColor))
                {
                    RelativeSource = templatedParent,
                    Converter = new ColorToHexConverter()
                });

            FrameworkElementFactory arrow = new(typeof(Controls.TextBlock));
            arrow.SetValue(Controls.Grid.ColumnProperty, 2);
            arrow.SetValue(Controls.TextBlock.TextProperty, "▼");
            arrow.SetValue(Controls.TextBlock.FontSizeProperty, 10.0);
            arrow.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            arrow.SetValue(FrameworkElement.MarginProperty, new Thickness(6, 0, 2, 0));
            arrow.SetBinding(
                Controls.TextBlock.ForegroundProperty,
                new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });

            contentGrid.AppendChild(swatch);
            contentGrid.AppendChild(hexText);
            contentGrid.AppendChild(arrow);
            fieldButton.AppendChild(contentGrid);

            rootGrid.AppendChild(border);
            rootGrid.AppendChild(fieldButton);

            // La Popup : StaysOpen=false, un clic ailleurs la ferme.
            // (Une Popup peut être enfant de la grille du template : elle
            // ne prend pas de place dans la mise en page, elle s'affiche
            // comme une fenêtre séparée.)
            FrameworkElementFactory popup = new(typeof(Popup));
            popup.Name = "popup";
            popup.SetValue(Popup.PlacementProperty, PlacementMode.Bottom);
            popup.SetValue(Popup.VerticalOffsetProperty, 2.0);
            popup.SetValue(Popup.StaysOpenProperty, false);
            popup.SetValue(Popup.AllowsTransparencyProperty, true);
            popup.SetBinding(
                Popup.WidthProperty,
                new WPF.Data.Binding(nameof(ActualWidth)) { RelativeSource = templatedParent });
            popup.SetBinding(
                Popup.IsOpenProperty,
                new WPF.Data.Binding(nameof(IsDropDownOpen))
                {
                    RelativeSource = templatedParent,
                    Mode = WPF.Data.BindingMode.TwoWay
                });

            FrameworkElementFactory dropBorder = new(typeof(Controls.Border));
            dropBorder.SetValue(Controls.Border.BackgroundProperty, Media.Brushes.White);
            dropBorder.SetValue(Controls.Border.BorderBrushProperty, new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FFABADB3")));
            dropBorder.SetValue(Controls.Border.BorderThicknessProperty, new Thickness(1));
            dropBorder.SetBinding(
                Controls.Border.CornerRadiusProperty,
                new WPF.Data.Binding(nameof(CornerRadius)) { RelativeSource = templatedParent });

            FrameworkElementFactory popupPanel = new(typeof(Controls.StackPanel));
            popupPanel.SetValue(FrameworkElement.MarginProperty, new Thickness(10));

            // Palette prédéfinie : 8 pastilles par rangée, remplies en
            // code (RefreshPresets) à partir de PresetColors.
            FrameworkElementFactory presetGrid = new(typeof(UniformGrid));
            presetGrid.Name = "presetGrid";
            presetGrid.SetValue(UniformGrid.ColumnsProperty, 8);
            presetGrid.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 0, 0, 8));
            popupPanel.AppendChild(presetGrid);

            // Les trois curseurs R / V / B, chacun avec sa valeur 0-255.
            popupPanel.AppendChild(BuildSliderRow(templatedParent, "R", "sliderR", "valueR"));
            popupPanel.AppendChild(BuildSliderRow(templatedParent, "V", "sliderV", "valueV"));
            popupPanel.AppendChild(BuildSliderRow(templatedParent, "B", "sliderB", "valueB"));

            // Champ Hex : le TextBox par-dessus son watermark (comme le
            // mode éditable du ComboBoxCustom). Le watermark est DERRIÈRE
            // le champ et ne capte pas les clics : on clique « à travers »
            // pour mettre le focus dans le champ.
            FrameworkElementFactory hexGrid = new(typeof(Controls.Grid));
            hexGrid.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 8, 0, 0));

            FrameworkElementFactory hexWatermark = new(typeof(Controls.TextBlock));
            hexWatermark.Name = "hexWatermark";
            hexWatermark.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            hexWatermark.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Left);
            hexWatermark.SetValue(UIElement.IsHitTestVisibleProperty, false);
            hexWatermark.SetValue(UIElement.VisibilityProperty, Visibility.Collapsed);
            hexWatermark.SetValue(UIElement.OpacityProperty, 0.6);
            hexWatermark.SetValue(FrameworkElement.MarginProperty, new Thickness(6, 0, 0, 0));
            hexWatermark.SetBinding(
                Controls.TextBlock.TextProperty,
                new WPF.Data.Binding(nameof(HexWatermark)) { RelativeSource = templatedParent });
            hexWatermark.SetBinding(
                Controls.TextBlock.ForegroundProperty,
                new WPF.Data.Binding(nameof(HexWatermarkColor)) { RelativeSource = templatedParent });
            hexWatermark.SetBinding(
                Controls.TextBlock.FontSizeProperty,
                new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });

            FrameworkElementFactory hexBox = new(typeof(Controls.TextBox));
            hexBox.Name = "hexBox";
            hexBox.SetValue(Controls.Control.BackgroundProperty, Media.Brushes.Transparent);
            hexBox.SetValue(Controls.Control.BorderBrushProperty, new SolidColorBrush(
                (Color)ColorConverter.ConvertFromString("#FFABADB3")));
            hexBox.SetValue(Controls.Control.BorderThicknessProperty, new Thickness(1));
            hexBox.SetValue(Controls.Control.PaddingProperty, new Thickness(4, 2, 4, 2));
            hexBox.SetValue(Controls.TextBox.MaxLengthProperty, 7);
            hexBox.SetValue(Controls.Control.FontFamilyProperty, new FontFamily("Consolas"));
            hexBox.SetBinding(
                Controls.Control.ForegroundProperty,
                new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
            hexBox.SetBinding(
                Controls.Control.FontSizeProperty,
                new WPF.Data.Binding(nameof(FontSize)) { RelativeSource = templatedParent });

            hexGrid.AppendChild(hexWatermark);
            hexGrid.AppendChild(hexBox);
            popupPanel.AppendChild(hexGrid);

            dropBorder.AppendChild(popupPanel);
            popup.AppendChild(dropBorder);
            rootGrid.AppendChild(popup);

            Controls.ControlTemplate template = new(typeof(ColorPickerCustom));
            template.VisualTree = rootGrid;

            // Focus clavier : bordure FocusedBorderBrush, ou BorderBrush si non définie.
            Trigger focusTrigger = new()
            {
                Property = UIElement.IsKeyboardFocusWithinProperty,
                Value = true
            };
            MultiBinding focusBinding = new() { Converter = new FirstNonNullBrushConverter() };
            focusBinding.Bindings.Add(new WPF.Data.Binding(nameof(FocusedBorderBrush)) { RelativeSource = templatedParent });
            focusBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
            focusTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BorderBrushProperty,
                TargetName = "glowBorder",
                Value = focusBinding
            });
            template.Triggers.Add(focusTrigger);

            // Popup ouverte : on garde la bordure de focus tant qu'elle
            // est ouverte (le focus est dans la Popup, donc
            // IsKeyboardFocusWithin ne le voit plus).
            Trigger openTrigger = new()
            {
                Property = IsDropDownOpenProperty,
                Value = true
            };
            MultiBinding openBinding = new() { Converter = new FirstNonNullBrushConverter() };
            openBinding.Bindings.Add(new WPF.Data.Binding(nameof(FocusedBorderBrush)) { RelativeSource = templatedParent });
            openBinding.Bindings.Add(new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
            openTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BorderBrushProperty,
                TargetName = "glowBorder",
                Value = openBinding
            });
            template.Triggers.Add(openTrigger);

            // Désactivé : champ estompé.
            Trigger disabledTrigger = new()
            {
                Property = UIElement.IsEnabledProperty,
                Value = false
            };
            disabledTrigger.Setters.Add(new Setter
            {
                Property = UIElement.OpacityProperty,
                TargetName = "fieldGrid",
                Value = 0.5
            });
            template.Triggers.Add(disabledTrigger);

            return template;
        }

        /// <summary>
        /// Une rangée de curseur : [lettre R/V/B | Slider 0-255 | valeur].
        /// La valeur du Slider est posée en code (RefreshFromColor) et lue
        /// dans Slider_ValueChanged ; la base Slider gère déjà le clavier
        /// (flèches, Début, Fin...) : on ne touche pas à OnKeyDown (RA4.3).
        /// </summary>
        private static FrameworkElementFactory BuildSliderRow(
            WPF.Data.RelativeSource templatedParent, string lettre, string nomCurseur, string nomValeur)
        {
            FrameworkElementFactory rangee = new(typeof(Controls.Grid));
            rangee.SetValue(FrameworkElement.MarginProperty, new Thickness(0, 2, 0, 2));

            FrameworkElementFactory colLettre = new(typeof(ColumnDefinition));
            colLettre.SetValue(ColumnDefinition.WidthProperty, new GridLength(16));
            FrameworkElementFactory colCurseur = new(typeof(ColumnDefinition));
            colCurseur.SetValue(ColumnDefinition.WidthProperty, new GridLength(1, GridUnitType.Star));
            FrameworkElementFactory colValeur = new(typeof(ColumnDefinition));
            colValeur.SetValue(ColumnDefinition.WidthProperty, new GridLength(32));
            rangee.AppendChild(colLettre);
            rangee.AppendChild(colCurseur);
            rangee.AppendChild(colValeur);

            FrameworkElementFactory etiquette = new(typeof(Controls.TextBlock));
            etiquette.SetValue(Controls.Grid.ColumnProperty, 0);
            etiquette.SetValue(Controls.TextBlock.TextProperty, lettre);
            etiquette.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            etiquette.SetBinding(
                Controls.TextBlock.ForegroundProperty,
                new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
            rangee.AppendChild(etiquette);

            FrameworkElementFactory curseur = new(typeof(Controls.Slider));
            curseur.Name = nomCurseur;
            curseur.SetValue(Controls.Grid.ColumnProperty, 1);
            curseur.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            curseur.SetValue(Controls.Slider.MinimumProperty, 0.0);
            curseur.SetValue(Controls.Slider.MaximumProperty, 255.0);
            curseur.SetValue(Controls.Slider.TickFrequencyProperty, 1.0);
            curseur.SetValue(Controls.Slider.IsSnapToTickEnabledProperty, true);
            curseur.SetBinding(
                Controls.Control.ForegroundProperty,
                new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
            rangee.AppendChild(curseur);

            FrameworkElementFactory valeur = new(typeof(Controls.TextBlock));
            valeur.Name = nomValeur;
            valeur.SetValue(Controls.Grid.ColumnProperty, 2);
            valeur.SetValue(Controls.TextBlock.TextProperty, "0");
            valeur.SetValue(Controls.TextBlock.TextAlignmentProperty, TextAlignment.Right);
            valeur.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            valeur.SetValue(FrameworkElement.MarginProperty, new Thickness(6, 0, 0, 0));
            valeur.SetBinding(
                Controls.TextBlock.ForegroundProperty,
                new WPF.Data.Binding(nameof(Foreground)) { RelativeSource = templatedParent });
            rangee.AppendChild(valeur);

            return rangee;
        }

        /// <summary>
        /// Template du bouton du champ : fond transparent, léger voile
        /// gris au survol (comme le bouton œil). Le contenu (aperçu +
        /// hex + flèche) est affiché par le ContentPresenter.
        /// </summary>
        private static Controls.ControlTemplate BuildFieldButtonTemplate()
        {
            FrameworkElementFactory border = new(typeof(Controls.Border));
            border.Name = "fieldButtonBorder";
            border.SetValue(Controls.Border.BackgroundProperty, Media.Brushes.Transparent);

            // NOTE : "Content" en chaîne, pas nameof(Content) : la classe
            // ColorPickerCustom n'a pas de propriété Content (c'est le Button,
            // le TemplatedParent de ce template, qui l'a).
            FrameworkElementFactory presenter = new(typeof(Controls.ContentPresenter));
            presenter.SetBinding(
                Controls.ContentPresenter.ContentProperty,
                new WPF.Data.Binding("Content")
                {
                    RelativeSource = new WPF.Data.RelativeSource(WPF.Data.RelativeSourceMode.TemplatedParent)
                });
            presenter.SetValue(FrameworkElement.HorizontalAlignmentProperty, WPF.HorizontalAlignment.Stretch);
            presenter.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Stretch);

            border.AppendChild(presenter);

            Controls.ControlTemplate template = new(typeof(Controls.Button));
            template.VisualTree = border;

            // Survol : léger voile gris (visible sur fond clair : le champ est blanc par défaut).
            Trigger hoverTrigger = new()
            {
                Property = UIElement.IsMouseOverProperty,
                Value = true
            };
            hoverTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BackgroundProperty,
                TargetName = "fieldButtonBorder",
                Value = new SolidColorBrush(Color.FromArgb(0x1F, 0x00, 0x00, 0x00))
            });
            template.Triggers.Add(hoverTrigger);

            return template;
        }

        /// <summary>
        /// Template d'une pastille de la palette : une bordure dont le
        /// fond est la couleur (Background du Button), bordure grise,
        /// coins à 4 px. Au survol, la bordure devient noire.
        /// </summary>
        private static Controls.ControlTemplate BuildPresetButtonTemplate()
        {
            WPF.Data.RelativeSource templatedParent =
                new(WPF.Data.RelativeSourceMode.TemplatedParent);

            FrameworkElementFactory border = new(typeof(Controls.Border));
            border.Name = "presetBorder";
            border.SetBinding(
                Controls.Border.BackgroundProperty,
                new WPF.Data.Binding(nameof(Background)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.BorderBrushProperty,
                new WPF.Data.Binding(nameof(BorderBrush)) { RelativeSource = templatedParent });
            border.SetBinding(
                Controls.Border.BorderThicknessProperty,
                new WPF.Data.Binding(nameof(BorderThickness)) { RelativeSource = templatedParent });
            border.SetValue(Controls.Border.CornerRadiusProperty, new CornerRadius(4));

            Controls.ControlTemplate template = new(typeof(Controls.Button));
            template.VisualTree = border;

            Trigger hoverTrigger = new()
            {
                Property = UIElement.IsMouseOverProperty,
                Value = true
            };
            hoverTrigger.Setters.Add(new Setter
            {
                Property = Controls.Border.BorderBrushProperty,
                TargetName = "presetBorder",
                Value = Media.Brushes.Black
            });
            template.Triggers.Add(hoverTrigger);

            return template;
        }

        #endregion
    }

    #endregion
}
