// ============================================================================
// CustomObjectWPF — version de la librairie (un seul endroit)
// VERSION : 0.2.11
// RÈGLE (Samuel, 2026-12-12) : version du projet en 0.1.N — incrémenter le
// dernier nombre de 1 à CHAQUE mise à jour (0.1.60, 0.1.61, 0.1.62…).
// La numérotation des pushes continue séparément, inchangée.
// (même une petite), et ajouter une ligne dans l'historique ci-dessous.
// Ça permet de savoir quelle version de la librairie on a sous les yeux.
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
//   v33 (2026-11-29) : correctifs d'après le test visuel de Samuel —
//        SearchBoxCustom : le X apparaît maintenant quand on tape
//        (visibilité gérée en code, plus seulement par trigger) ;
//        RatingCustom : BorderBrush = contour de chaque icône (+
//        BorderThickness = épaisseur) et StarShape (Star / Heart /
//        Circle / Diamond) pour changer l'icône ; CircularProgressBarCustom :
//        IsIndeterminate (arc animé qui tourne, sans %) ; SliderCustom :
//        ValueTooltipFormat par défaut « 0.## » (2 décimales max, plus
//        de méga-float) ; FilePickerCustom : DefaultExt + AddExtension
//        (choisir l'extension en Save) et ShowTextBox (bouton seul).
//   v34 (2026-11-29) : correctifs d'après le 2e test visuel de Samuel —
//        SliderCustom : la bulle ValueTooltip suit maintenant la souris
//        (PlacementMode.Absolute + repositionnée à chaque DragDelta —
//        PlacementTarget ne suivait pas) ; CircularProgressBarCustom :
//        IsIndeterminate refait comme ButtonCustom.IsLoading
//        (BeginAnimation direct, plus de Storyboard qui ne tournait pas) ;
//        RatingCustom : StarShape gagne Chili (piment), Flame (flamme),
//        Lightning (éclair) ; FilePickerCustom : ShowTextBox = faux =
//        vraiment juste le bouton (cadre du champ masqué, marge à 0).
//   v35 (2026-11-29) : DÉCOUPAGE de la librairie en un fichier par contrôle
//        (23 fichiers, même namespace CustomObjectWPF.Model, même API —
//        aucun changement pour le code qui utilise les contrôles) ;
//        VERSION + historique déplacés dans Version.cs (un seul endroit).
//        FilePickerCustom : en mode bouton seul (ShowTextBox = faux), le
//        bouton prend le CornerRadius COMPLET du contrôle (avant, il
//        gardait les coins de droite seulement, donc il paraissait carré) ;
//        appliqué au Loaded du bouton (son template s'applique après
//        celui du contrôle, donc au OnApplyTemplate la bordure n'existe
//        pas encore — même piège que le fond du bouton, v24).
//   v36 (2026-11-29) : SliderCustom : la bulle ValueTooltip est centrée
//        au-dessus de la pastille (la boule), et non plus au-dessus de la
//        souris — quand on attrape la pastille par le bord, la souris est
//        décalée du centre, et la bulle paraissait de travers.
//   v37 (2026-11-29) : 11 nouveaux contrôles — TimePickerCustom,
//        TagBoxCustom, ToastCustom, AutoCompleteBoxCustom,
//        SegmentedControlCustom, BadgeCustom, ScrollViewerCustom,
//        RangeSliderCustom, PaginationCustom, EmptyStateCustom,
//        DividerCustom ; TextBoxCustom : InputMask (regex) + validation
//        visuelle (IsValid / ErrorMessage) ; SearchBoxCustom :
//        autocomplétion (ItemsSource + suggestions) ; ListBoxCustom et
//        ComboBoxCustom : propriétés de scrollbar (les mêmes 8 que
//        ScrollViewerCustom) ; vitrine : bascule thème sombre / clair +
//        recherche poussée (contrôles + propriétés).
//   v38 (2026-11-29) : suppressions demandées par Samuel —
//        BadgeCustom et EmptyStateCustom JETÉS (le badge devient une
//        propriété BadgeText / BadgePosition / BadgeBackground /
//        BadgeForeground sur les 30 contrôles, comme Néon) ;
//        ProgressBarCustom : IsIndeterminate + IndeterminateBlockWidth
//        supprimés (seul l'anneau garde IsIndeterminate) ; nouvelles
//        propriétés v38 — SearchBox / AutoCompleteBox :
//        DropdownBackground / DropdownBorderBrush /
//        DropdownBorderThickness / DropdownCornerRadius /
//        SuggestionHoverBackground / SuggestionHoverForeground ;
//        TimePicker : PopupForeground / MillisecondStep ; Toast :
//        ProgressTrackBrush / ProgressBarCornerRadius ; Pagination :
//        PageButtonWidth / PageButtonHeight / PageButtonBackground /
//        PageButtonForeground / PageButtonBorderBrush ; Divider :
//        TextSpacing / TextCornerRadius / TextBackground / TextPadding ;
//        SegmentedControl : ImageSize / ImageSpacing + SegmentedItem
//        (texte + image) ; vitrine : zones de code refaites — XAML
//        simple sans commentaires avec TOUTES les propriétés + bloc C#
//        qui montre comment interagir ; thème par ToggleSwitch
//        (Sombre / Clair) au lieu du bouton ; molette : la page ne
//        défile plus quand on survole une ListBox / ComboBox.
//   v39 (2026-11-29) : la librairie devient un vrai projet de
//        bibliothèque de classes WPF (CustomObjectWPF.csproj,
//        net10.0-windows + UseWPF) réutilisable dans d'autres
//        projets ; les 32 fichiers (30 contrôles + Common.cs +
//        Version.cs) déménagent de CustomObject/Model/ vers
//        CustomObjectWPF/Model/ (même namespace
//        CustomObjectWPF.Model, aucun changement de code) ;
//        Class1.cs (gabarit vide) supprimé ; la vitrine référence
//        la bibliothèque par ProjectReference ; le xmlns devient
//        clr-namespace:CustomObjectWPF.Model;assembly=CustomObjectWPF ;
//        les logs déménagent dans CustomObjectWPF/Updates Logs/
//        (Log-v39.txt = log détaillé RA17.6) ; labels v33 retirés
//        (RA2.2.2.1 : à la v39, v33 et moins).
//   v40 (2026-11-29) : icônes 16x16 pour la boîte à outils —
//        une icône par contrôle (30 fichiers .bmp, formes
//        géométriques propres dessinées en code, fond transparent,
//        embarquées dans la DLL comme EmbeddedResource
//        (Model\*.bmp, convention Visual Studio :
//        CustomObjectWPF.Model.<Nom>.bmp) ; 1 label v34 retiré
//        (RA2.2.2.1 : à la v40, v34 et moins).
//   v41 (2026-11-29) : icônes refaites — plus lisses et plus
//        détaillées (anti-crénelage : dessin en 64x64 puis
//        réduction LANCZOS à 16x16, bords lisses comme les icônes
//        de base de WPF ; Pagination et Divider redessinés pour
//        être plus lisibles). Les icônes de la v40 étaient trop
//        pixelisées (dessinées en 16x16 sans anti-crénelage).
//   v42 (2026-11-29) : les 30 icônes déménagent dans un dossier
//        à part (CustomObjectWPF/Icons/, au lieu de Model/) ;
//        le .csproj embarque Icons\*.bmp avec un LogicalName
//        qui garde le nom de ressource attendu par Visual
//        Studio (CustomObjectWPF.Model.<Nom>.bmp) pour que les
//        icônes apparaissent dans la boîte à outils. Icônes
//        refaites, plus lisses (dessin 256x256 + réduction
//        LANCZOS à 16x16).
//   v43 (2026-11-29) : attribut [ToolboxBitmap] ajouté sur les
//        30 contrôles — il pointe explicitement vers l'icône
//        embarquée (CustomObjectWPF.Model.<Nom>.bmp) pour que
//        Visual Studio l'affiche dans la boîte à outils. La
//        convention par nom de ressource seule ne suffisait
//        pas : les icônes n'apparaissaient pas malgré Nettoyer
//        + Régénérer + Reset de la boîte + redémarrage de VS.
//   v44 (2026-11-29) : corrections demandées par Samuel après
//        son test visuel — RangeSlider rendu corrigé (défauts
//        directs + Bindings simples, la retombée MultiBinding
//        ne produisait rien) ; Badge : BadgeBorderBrush +
//        BadgeBorderThickness (28 contrôles), Badge retiré de
//        TabControl et ScrollViewer, Badge à côté du texte
//        (CheckBox / ToggleSwitch / RadioButton), Badge Rating
//        éloigné de 4 px, Badge Card pilule indépendante ;
//        TagBox : zone de texte vide centrée en Y ;
//        DividerCustom : TextLineGap (jour vide entre le texte
//        et le trait) ; Vitrine : texte du switch de thème
//        clair en sombre, piste de la scrollbar de nav
//        distincte, lignes de nav espacées de la scrollbar,
//        texte CheckBox / RadioButton / ToggleSwitch clair en
//        sombre (Foreground hérité), exemple de défilement
//        horizontal refait (12 blocs colorés).
//   v45 (2026-11-29) : corrections demandées par Samuel —
//        RangeSlider : ValueTooltip (bulle de valeur sur
//        chaque pastille, même pattern que SliderCustom) ;
//        ScrollViewer : exemple horizontal sans barre
//        verticale (Hidden) ; TagBox : zone de texte
//        descendue de 2 px + centrée dans sa boîte ;
//        ColorPicker : carré d'aperçu et pastilles nets
//        (UseLayoutRounding + SnapsToDevicePixels), code
//        PresetColors visible dans la carte ; TabControl :
//        zone de contenu reliée aux onglets (coins carrés
//        côté onglets) ; Vitrine : les 12 exemples avec
//        dropdown ouvert sont fermés + bouton « Ouvrir »
//        pour ouvrir à la demande ; PasswordReveal : force
//        par vrais regex (Fort = 12+ caractères ET 4 types),
//        Strength lisible même si la barre est cachée,
//        nouvelle carte « Valider la force ».
//   v46 (2026-11-29) : les 3 idées approuvées + CustomRegex +
//        validateur, thème et data — PasswordReveal :
//        MinimumStrength + IsStrongEnough ; CustomRegex +
//        IsValid + IsRegexValid + RegexError (validateur) sur
//        les 2 mots de passe ; ColorPicker : bouton « Copier
//        le Hex » ; RangeSlider : ValueTooltipCombined (bulle
//        unique « 20 – 80 ») ; Theme + ThemeManager (Clair /
//        Sombre, ApplyTheme, ThemeChanged) ; DataHelper
//        (data-attributes, FindByData, DataChanged) ;
//        Vitrine : 550 exemples + 32 blocs, 30 contrôles,
//        33 pages (Thèmes + Données).
//   v47 (2026-11-29) : propriétés partagées + Données enrichie —
//        carte « Propriétés partagées » sur les 30 pages (liens
//        Hyperlink vers les pages partagées) ; 5 nouvelles pages :
//        Néon (27 contrôles), Coins arrondis (28), Badge (28),
//        Bordure (tous + FocusedBorderBrush sur 12 champs),
//        Watermark (10 champs) — chacune avec recherche, mode
//        full custom (nos propres contrôles) et XAML généré ;
//        page Données : +10 cartes utilitaires (requis, priorités,
//        groupe, filtre, identifiant, favoris, DataChanged,
//        boîte à outils, GetAllData, FindByDataName) ; Vitrine :
//        Vitrine : 607 exemples + 37 blocs, 30 contrôles,
//        38 pages.
//   v48 (2026-11-29) : page Générateur (méga-custom) —
//        choisir un contrôle, régler TOUTES ses propriétés
//        (les siennes + celles héritées de WPF) avec nos
//        propres contrôles, récupérer le XAML et le C#
//        générés (seulement ce qui a changé) ; recherche
//        de contrôles + filtre de propriétés ; Vitrine :
//        612 exemples + 38 blocs, 30 contrôles, 39 pages.
//   v49 (2026-11-29) : refonte navigation + visuel —
//        barre latérale en 4 sections (Contrôles, Systèmes,
//        Propriétés partagées, Générateur) + bouton Accueil ;
//        thème complet de l'app via ThemeManager (les
//        ressources Vitrine* sont supprimées) ; sélecteur
//        de thème (Clair/Sombre/Vert) dans la barre ;
//        Accueil découpé en 4 groupes avec titres ; Vitrine :
//        612 exemples + 38 blocs, 30 contrôles, 39 pages.
//   v50 (2026-11-30) : version anglaise — toute la
//        Vitrine passe en anglais (textes UI, exemples
//        de code, README) ; noms de pages (Home, Neon,
//        Rounded corners, Border, Themes, Data,
//        Generator) et de thèmes (Light, Dark, Green) ;
//        les valeurs Data, les villes et les noms de
//        handlers restent en français ; index de
//        recherche corrigé (Badge retiré de TabControl
//        et ScrollViewer) ; Vitrine : 612 exemples +
//        38 blocs, 30 contrôles, 39 pages.
//   v51 (2026-11-30) : nouveau contrôle RichTextBoxCustom
//        (champ de texte riche façon Word : barre d'outils
//        de mise en forme, icônes dessinées en code, une
//        seule série de réglages pour tous les boutons,
//        menu hamburger quand la barre déborde, lecture
//        Markdown façon Obsidian, recherche FindNext /
//        FindPrevious, zoom 0,5-3,0, compteurs de mots /
//        caractères, Text + Document, IsReadOnly,
//        correcteur orthographique, ShowToolbar ; icône
//        16x16 pour la boîte à outils) ; 2 correctifs de
//        relecture : la synchro du ColorPicker n'applique
//        plus la couleur à l'ouverture de la Popup, Zoom
//        NaN ramené à 1,0 ; Vitrine : 641 exemples +
//        39 blocs, 31 contrôles, 40 pages.
//   v52 (2026-11-30) : interrupteur français / anglais
//        dans la Vitrine (la v50 avait remplacé le
//        français par l'anglais ; la v52 remet les deux,
//        à volonté, anglais par défaut) : LanguageManager
//        (registre de tables, ApplyLanguage, Get, Format,
//        événement LanguageChanged), LanguageStrings
//        (dictionnaires générés depuis une table bilingue
//        de 1113 clés), textes XAML en {DynamicResource},
//        textes C# via Get/Format, navigation / thèmes /
//        segments reconstruits dans la langue courante,
//        languageCombo dans la sidebar ; correctif :
//        RichTextBoxCustom oublié dans _navControles à
//        la v51 (la sidebar ne l'affichait pas) ; Vitrine :
//        641 exemples + 39 blocs, 31 contrôles, 40 pages.
//   v53 (2026-11-30) : corrections du rapport de test v52 de Samuel
//        (721 OK, 18 Problème, 36 lignes actionnables) — crashs :
//        RichTextBox Clear Formatting + scroll molette, générateur
//        (validation des valeurs) ; propriétés corrigées / ajoutées /
//        supprimées (Divider TextPadding + Badge* retirés, LinePattern
//        ajouté ; Rating Star* renommés Icon* ; TextBox
//        ErrorBorderThickness, ToggleSwitch InvertOnOff, RangeSlider
//        ShowValuesLabel, RadioButton HoverBackground, RichTextBox
//        ShowStatusBar + ToolbarDropDown*, ScrollBar* partagées,
//        TimePicker Hover* + ButtonCornerRadius, ColorPicker Dropdown*
//        + PresetSwatch*, Toast Host) ; visuels (thèmes sombre / noir,
//        NumericUpDown, SearchBox, TextBox, TabControl, TagBox,
//        AutoCompleteBox, page Néon, sidebar) ; générateur (validation,
//        color pickers, CornerRadius, bouton Copier, témoin visible +
//        étiqueté) ; page Thèmes reconstruite + thème Vert plus vert +
//        4e thème Sunset ; exemples de propriétés partagées supprimés
//        des pages de contrôles (cartes de liens gardées) ; icônes de
//        la boîte à outils supprimées (fichiers .bmp, attributs et
//        EmbeddedResource du .csproj) ; gabarit de test mis à jour
//        (RA11.7 / RA17.10). Vitrine : 524 exemples + 39 blocs
//        de code (563 cartes TitrePropriete), 31 contrôles,
//        42 pages.
//   v54 (2026-12-01) : événements manquants ajoutés (17 événements sur 10 contrôles — NumericUpDown.ValueChanged, ComboBox.SelectionChanged, DatePicker.SelectedDateChanged, etc. — les rustines Surveiller* de la vitrine sont supprimées) ; audit librairie seule : coercition RangeBase partout (les Binding TwoWay survivent au bornage, les négatifs restent possibles quand Minimum le permet) ; aperçu Markdown éditable par bloc (clic sur un bloc = éditer sa source, Échap annule, Ctrl+Entrée confirme) ; page RichTextBox traduite au complet (25 descriptions) ; correctifs restants de la v53 : V15 temps de chargement (initialisation différée des pages, ApplyLanguage/ApplyTheme sans réécritures inutiles), Rating effet néon par icône (RA8.1) + AllowHalfStars renommée AllowHalfIcons, bouton Néon écrasé (ButtonCustom MinHeight 32 + Padding fonctionnel), RadioButton texte sombre (repli thème/ancêtre), RangeSlider SmallChange/LargeChange ; loupe-noir.png remplacée par un vrai PNG ; ajouts 05:49 : navigation repliable (ExpanderCustom), compteurs RichTextBox visibles avec la barre et en direct, molette C3 re-vérifiée avec relais à la page aux bouts. Détails : Log-v54.txt.
//   v55 (2026-12-01) : LanguageManager déménage dans la vitrine
//        (fonctionnalité unique à la vitrine, placée en librairie
//        par malentendu en v52) ; RichTextBoxCustom autonome en
//        langue : nouvelle propriété UiLanguage (vide = Language
//        héritée), infobulles / barre de statut / correcteur en
//        FR/EN/DE/ES avec textes embarqués dans le contrôle,
//        repli anglais hors des 4 langues (correcteur : Language
//        héritée gardée telle quelle) ; la bascule FR/EN de la
//        vitrine pose la Language de la fenêtre. Détails : Log-v55.txt.
//   v56 (2026-12-01) : corriger les frictions de MesFilms — le
//        projet de test externe (v55) a prouvé ce qui coinçait
//        quand on utilise la librairie seule, sans le code de
//        colle de la vitrine ; la v56 corrige ces frictions.
//        TwoWay par défaut cohérents : NumericUpDown.Value,
//        DatePicker.SelectedDate, ComboBox.SelectedItem,
//        RichTextBox.Text, PasswordBox/PasswordReveal.Password,
//        PasswordReveal.IsPasswordRevealed, Toast.IsOpen et
//        ProgressBar.Value lient maintenant dans les deux sens
//        sans Mode=TwoWay (avant, le Binding restait OneWay en
//        silence). ComboBox : SelectedIndex / SelectedValue /
//        SelectedValuePath (synchronisation centrale unique,
//        demandes en attente au chargement). DatePicker :
//        DisplayDate suit SelectedDate (une pose explicite de
//        DisplayDate plus récente gagne jusqu'au prochain
//        changement de SelectedDate). SegmentedItem devient un
//        DependencyObject (Text / Image en DependencyProperty :
//        traduisibles par {DynamicResource}, bindables) et
//        SegmentedControl.SelectedIndex vaut 0 par défaut (le
//        premier segment est actif au démarrage ; -1 seulement
//        si la liste est vide) — changement de défaut à valider.
//        SilentUpdate (Common.cs) : poser des valeurs en code
//        sans lever les événements-échos des callbacks de
//        DependencyProperty (chargement silencieux) ; les
//        gestes terminés (DragCompleted, ColorConfirmed,
//        FilePicked, Search, Click...) et les événements
//        hérités de WPF ne sont pas supprimés — documenté
//        honnêtement dans le README. Nouveaux événements de
//        geste terminé : SliderCustom.DragCompleted et
//        RangeSliderCustom.DragCompleted (args dédiés + enum
//        RangeThumb), ColorPicker.ColorConfirmed (Échap =
//        annulation : la couleur d'ouverture est restaurée),
//        DropDownOpened / DropDownClosed sur ColorPicker et
//        TimePicker, TagBox.TagsChanged (couvre aussi
//        Tags.Clear()). FilePicker : UiLanguage + défauts
//        localisés FR/EN/DE/ES (Filter, DialogTitle,
//        ButtonContent, Watermark : les getters valent null
//        quand rien n'est posé, le texte localisé est résolu à
//        l'usage) et FilePicked enrichi (e.FilePath).
//        ProgressBar : IsIndeterminate (bloc animé, comme
//        l'anneau). Rating : arrondi vérifié et documenté (la
//        valeur coercée est celle que la source liée reçoit).
//        RichTextBox : TextChanged est maintenant levé sur
//        pose externe de Text (observabilité — réversible, à
//        valider). Toast : Type (Info / Success / Warning /
//        Error) pilote les couleurs par défaut quand aucun
//        pinceau n'est posé, et ToastCustom.Show affiche un
//        toast en une ligne. ListBox : ItemBadgeTextPath (une
//        pastille par ligne). Button : IsSelected +
//        SelectedBackground / SelectedForeground /
//        SelectedBorderBrush (chips et filtres, contrôlés par
//        l'application). ColorPicker : AllowEmpty / IsEmpty
//        (état « aucune couleur », coercé). Expander :
//        HeaderHoverBackground + FocusedBorderBrush + en-tête
//        focusable au clavier (Entrée / Espace). Theme :
//        Clone() + ThemeManager.CloneTheme (copie modifiable
//        d'un thème fourni ; les thèmes restent ceux des
//        applications, la librairie fournit le système).
//        Vitrine : 550 exemples + 39 blocs de code (589 cartes
//        TitrePropriete), 31 contrôles, 42 pages, 742
//        propriétés, 43 événements, 1142 clés de langue.
//        Détails : Log-v56.txt.
//   v57 (2026-12-01) : durcir la librairie contre les constats
//        du StressTest (gel regex, liens Markdown, crashs,
//        résultats faux) et trancher les questions v56.
//        Sécurité : regex InputMask / CustomRegex avec timeout
//        100 ms et ancrage strict \A…\z (un motif piégé marque
//        le texte invalide au lieu de geler la frappe) ; liens
//        Markdown en liste blanche http / https / mailto (les
//        relatifs restent du texte, revérifiée avant l'ouverture) ;
//        Filter FilePicker mal formé -> repli « tous les fichiers ».
//        Crashs et parsing : formats invalides protégés
//        (DatePicker / NumericUpDown), AutoComplete chemins
//        pointés + getter gardé, TimePicker rejet hors [0, 24 h)
//        au commit (« 14h30 » accepté, affichage normalisé
//        modulo 24 h, pose en code non coercée), DatePicker
//        commit à minuit, séparateurs de milliers acceptés.
//        Résultats : ComboBox SelectionChanged sur changement
//        d'index (doublons inclus), SilentUpdate cross-thread
//        corrigé (le scope se ferme là où il s'est ouvert),
//        RangeSlider bornes non finies bornées, DataHelper
//        échappement (\\ \; \= \n \r \t \s \uXXXX, lecture
//        rétrocompatible, espaces de valeur préservés), Slider
//        ApplySnap sans NaN, Pagination sans débordement, force
//        de mot de passe Unicode (accents = lettres, emoji = 1),
//        Segmenter chiffres ASCII, compteur de mots U+00A0 /
//        U+202F, scanner Markdown linéaire, correcteur suit
//        UiLanguage hors des 4 langues, Undo préservé sur pose
//        externe identique. Décisions confirmées : DisplayDate
//        et Document TwoWay par défaut, ProgressBar / Circular
//        Value coercée [Minimum, Maximum] (NaN -> Minimum),
//        Toast Show empilé par coin (écart 8 px), Segmented
//        SelectedIndex défaut 0 + SelectionChanged au chargement
//        gardés, ComboBox efface hors liste vs Segmented clamp
//        (chacun son précédent WPF), Theme.Clone garde le Name,
//        ColorConfirmed non gardé par SilentUpdate (geste).
//        Nouveautés : RichTextBox.MarkdownBlockEditingEnabled
//        (vrai par défaut : faux = aperçu en lecture, source
//        éditable), ColorPicker.UiLanguage (textes FR/EN/DE/ES,
//        inconnue -> anglais). Vitrine : 555 exemples + 39 blocs
//        de code (594 cartes TitrePropriete), 31 contrôles,
//        42 pages, 744 propriétés, 43 événements, 1162 clés de
//        langue. Détails : Log-v57.txt.
//   v58 (2026-12-02) — Corrections du rapport v57 de Samuel +
//        crash VIE-02 de son journal Windows. Crash : SuivreCible
//        gardé (PointToScreen sur visuel déconnecté) + fermeture
//        propre au déchargement, 7 contrôles popup. Molette :
//        propriétaire unique (fini le double défilement qui
//        envoyait les listes à la fin en un cran). RichTextBox :
//        popups couleur/surligneur/recherche réancrées (hamburger
//        400 px), édition par bloc au clic fiabilisée, compteurs
//        incrémentaux (frappe x70 à 100k car.), bascule
//        Source/Aperçu visible seulement en Markdown.
//        ToggleSwitch InvertOnOff = vraie rotation 180.
//        ListBox ItemBadgeTextPath fiabilisé + ItemHoverBackground.
//        TagBox : boucle de layout stabilisée, séparateurs
//        Excel. Badge Bottom : span complet. CalendarBackground :
//        clip arrondi. Toast : oscillation d'empilement corrigée.
//        Taille fixe harmonisée sur les 7 zones de texte.
//        Conformité Bordure (Border* honorés partout, défauts
//        posés). Freeze() généralisé (119 sites). Nouveautés :
//        Rating.IconColor, ComboBox.Text TwoWay, AutoComplete
//        DropDownOpened/Closed, CornerRadius sur Slider/
//        TabControl/Divider/ScrollViewer, ThemeManager
//        DefaultTheme. W4-W9/W14-W16 corrigés. Défauts demandés :
//        TabControl fond d'onglet transparent, Divider ligne
//        sans texte. Vitrine : générateur refait (scène claire,
//        témoins, éditeurs lignes, liens par réflexion, thèmes),
//        545 exemples + 45 blocs de code (590 cartes),
//        31 contrôles, 42 pages, 751 propriétés, 45 événements,
//        1229 clés de langue. Tests : console 187 OK, harnais
//        119 scénarios. Détails : Log-v58.txt.
//   v59 (2026-12-04) — Transfert d'architecture (lots 1-5) +
//        durcissement. Templates : les 31 contrôles en XAML
//        (Themes/Generic.xaml, DefaultStyleKey, TemplatePart),
//        multi-cible net6/8/10 sans #if. Helpers partagés
//        (popups, table de chaînes 37 clés x4 langues, teintes,
//        bornes). RichTextBox découpé : MarkdownParser /
//        MarkdownRenderer publics durcis (plafonds 1M/10 000,
//        liens contrôlés). Mot de passe aligné WPF de base
//        (RUPTURE : Password n'est plus une DP ; SecurePassword
//        copie défensive, Clear(), révélation effacée texte +
//        undo au masquage). DataHelper JSON versionné, lecture
//        double format (ancien conservé). ComboBox : vue dédiée
//        (ordre = source, état hôte intact). Collage XAML
//        bloqué par défaut (AllowXamlPaste). Vitrine en
//        français seulement (UiLanguage librairie conservée).
//        Correctifs de validation : BasedOn Control retiré,
//        ressources de templates en ControlTemplate.Resources,
//        MultiDataTrigger (scellage), surligneur bascule +
//        bouton unique à chevron intégré + fermeture au clic
//        extérieur (Échap annule). Durcissement : AutomationPeers
//        UIA sur 17 contrôles, Common.cs découpé en 6 fichiers,
//        résumés XML complets, packaging NuGet 1.0.0-beta.1
//        (SourceLink, symboles, validation), XmlnsDefinition
//        (contrôles sans déclaration xmlns), designer (tailles
//        minimales + assembly design-time, poignées Width/Height).
//        Compteurs : 31 contrôles, 750 DP, 755 propriétés,
//        43 événements, 259 TemplatePart, vitrine 590 exemples.
//        Tests : console 287 OK, harnais 197 scénarios
//        (dont UIA-01..08, DSG-01, TXT-19/20). Détails :
//        Log-v59.txt.
//   v60 (2026-12-11) — RichTextBox : parseur StyledText pur +
//        sérialiseur canonique (fichiers internes, étapes 1-2
//        de la v60 ; aucune DP branchée encore, API publique
//        inchangée). Détails : spec v60 amendée D1-D5.
//        Étape 3 (push 225) : DP StyledText branchée (TwoWay,
//        forme canonique, cache, conversion document <->
//        modèle interne StyledTextFlowDocument) ; API
//        publique +1 propriété (StyledText).
//        Étape 4 (push 226) : tableaux Markdown GFM affichés
//        pour vrai (D2) — parseur étendu (en-tête +
//        séparation |---| avec alignements, \| échappé,
//        bornes 64 colonnes / 20 000 cellules, mal formé =
//        paragraphe littéral), rendu en vrai
//        Table WPF ; bloc tableau interne, API publique
//        inchangée ; StyledText dégrade un tableau en texte
//        seul (D2, inchangé).
//        Étape 8 partie 1 (push 227) : scénarios StressTest
//        STY-01…05, 07, 09…12, 14, 15, 17 (surface des
//        étapes 1-4 ; dénominateur 304 -> 317) ; aucun code
//        librairie touché.
//        Lot correctif STY (push 228, journal 262) :
//        sérialiseur StyledText par diff de pile (STY-17,
//        forme canonique stable) ; lien relu en chaîne
//        d'origine validée, sans « / » ajouté (STY-01) ;
//        vue Text en forme brute — paragraphes joints par
//        ligne vide, compteurs sur la même source que Text
//        quel que soit le chemin de pose (STY-07) ; harnais :
//        parcours des liens descend dans les Table (STY-15),
//        témoin natif STY-09 (parité frappe). HORM-05 :
//        discrimination au journal 263, aucun correctif.
//        Correctifs fuzz de la vérification exhaustive
//        repliés dans ce push (9 mécanismes B1-B9 : sauts
//        consécutifs, [hr] en citation, ! collé à un lien,
//        accents graves de frontière, lien http:// sans
//        hôte, fusion des liens par valeur rendue, emphase
//        sur code, fermeture d'emphase bornée, citation
//        dégradée stable) — parseur StyledText, parseur et
//        sérialiseur Markdown, conversion modèle/document ;
//        fuzz re-prouvé 165 084 cas, 0 échec. Le sérialiseur
//        Markdown arrive avec ces correctifs ; la DP
//        MarkdownText se branche à l'étape 5 sur ce code.
//        Lot correctif 263 (push 229) : dégradation D2 du
//        sérialiseur StyledText (cas tableau : cellules en
//        texte seul, STY-15) ; splice du cache Text —
//        ancre à gravité arrière, offset du début vérifié
//        exactement, cohérence segment/bords (TXT-07 :
//        longueur fantôme après 500 Redo) ; parseur
//        Markdown : niveau de liste relatif au premier
//        élément (TXT-03 : liste indentée sans parent) ;
//        rendu Markdown : listes imbriquées et barré
//        consommés (texte perdu à l'aperçu sinon) ;
//        piège discriminant HORM-05 journal-seul (X Toast
//        UIA absent aux 262+263, discrimination au journal
//        suivant).
//        Correctif HORM-05 (push 230, journal 264 : cache
//        d'enfants du peer Toast calculé toast fermé, X
//        présent et visible dans l'arbre visuel mais absent
//        des enfants UIA après la 2e pompe) :
//        réinitialisation gardée du cache d'enfants
//        (ResetChildrenCache, peer jamais créé sans client)
//        aux transitions IsOpen, à OnApplyTemplate, au
//        rechargement et au changement de ShowCloseButton,
//        différée d'un tick Background coalescé (le recalcul
//        lit IsVisible du X ; le StructureChanged est levé
//        par le recalcul lui-même, sources WPF).
//        Étape 5 v60 (push 231) : DP publique MarkdownText
//        (TwoWay, même patron que StyledText : troncature
//        MaxPasteTextChars alignée paire de substitution,
//        remplacement en place une unité Undo, cache, pose
//        avant template gardée, ordre des poses respecté)
//        branchée sur le sérialiseur Markdown canonique
//        (aller-retour stable, tableaux GFM ré-émis avec
//        alignements) ; titres 4-6 rendus ; scénarios
//        STY-13/16 et moitiés MarkdownText (dénominateur
//        319) ; piège discriminant STY-15 journal-seul
//        (Lent 6 821 au 265 : split build/pompe/layout/GC
//        + témoin natif 20 000 cellules, seuils
//        pré-enregistrés, plafond et assertions inchangés).
//        Lot correctif journal 266 (push 232) : STY-15
//        dégradation StyledText des tableaux en texte seul
//        (D2 : styles perdus, perte documentée) ; STY-17
//        blancs de tête et de queue sortis des marqueurs
//        d'emphase partout (forme standard-valide, défaut B) ;
//        STY-16 invalidation du cache MarkdownText aux
//        bascules de mode d'affichage. Corrections sincères
//        STY-13/17 et pièges PERSO-06/STY-15 v2 côté harnais.
//        Étape 6 v60 (push 233) : cohérence des trois
//        vues Text/StyledText/MarkdownText — invalidation
//        et remontée des vues sœurs fermées sur cinq
//        chemins (pose StyledText, confirmation d'édition
//        de bloc, poses avant template) ; conversions
//        croisées par le document-moyeu prouvées par
//        STY-06/08 (dénominateur 321) ; cellule de
//        tableau code+pipe : émission GFM \| en code de
//        cellule et découpe en clôture N-accents (pipe
//        restitué dans le span) ; piège discriminant
//        STY-15 v3 journal-seul (structure égale, seuils
//        pré-enregistrés, plafond 4 000 inchangé).
//        Lot correctif journal 268 (push 234) : STY-06
//        barre couleur après réduction de sélection
//        (couleur courante lue au caractère précédent,
//        affinité arrière) et construction titre du
//        scénario alignée sur la signature du renderer
//        (correction sincère) ; STY-08 court-circuit des
//        poses chaîne durci par égalité de modèles (la
//        dégradation code→texte de cellule ne laisse plus
//        le code survivre à la repose, jumeau StyledText
//        D2 inclus) ; STY-15 leviers du piège v3 —
//        préparation de barre engagée pour les gros
//        documents d'un bloc (aperçu : critère sur le
//        document rendu, paragraphes récursifs), preuve
//        de débordement par borne inférieure de hauteur
//        des tableaux (barre stable, un seul formatage),
//        rendu tableau sans travail redondant par cellule
//        (alignements résolus par colonne, chemin rapide
//        cellule texte, boucle indexée) ; piège v3 et
//        plafond 4 000 inchangés.
//        Lot correctif journal 269 (push 235) : STY-08
//        repose dégradée sans effet — la DP déjà alignée
//        sur la canonique dégradée ne levait aucun
//        callback, le court-circuit du 234 n'était jamais
//        atteint : les setters StyledText/MarkdownText
//        appliquent explicitement une pose égale à la
//        valeur DP courante (le court-circuit interne
//        décide, remplacement si modèles différents) ;
//        STY-10 pose équivalente créant une unité
//        fantôme — comparaison des modèles rendue
//        symétrique (le modèle vivant est relu par le
//        même pipeline détaché que le côté pose avant
//        ModelesEgaux) ; pièges journal-seul PERF-09
//        (témoin natif entrelacé avant/après seg1,
//        lecture règle A révisée) et HORM-18 (split par
//        contrôle + témoin natif, seuils pré-enregistrés),
//        plafonds et assertions inchangés ; STY-15 sans
//        changement (décision Lent OK en attente).
//        Lot correctif journal 270 (push 236) : STY-11
//        Lent nouveau (13 561, plafond 12 500) — la
//        normalisation du 235 payait deux constructions
//        détachées de 120 000 inlines à chaque repose
//        canonique : porte chaîne canonique explicite
//        (chaînes différentes => modèles différents, la
//        sérialisation est une fonction pure du modèle),
//        chemin direct dans ModelesEgauxNormalises
//        (modèles directs égaux => normalisés égaux,
//        même fonction déterministe), document de
//        remplacement StyledText construit après la
//        porte seulement, modèle parsé comparé sans
//        relecture du document construit ; piège
//        journal-seul STY-11 (coût de comparaison géant
//        et budget, seuils pré-enregistrés). STY-15
//        levier build (jugée 3 987/4 000) : les locaux
//        égaux aux défauts ne sont plus posés par
//        cellule de tableau (Margin = 0, défaut non
//        hérité ; TextAlignment Left épinglé une fois
//        sur le Table, l'héritage le donne aux cellules
//        et la lecture lit la valeur effective) —
//        Padding, bordures et fond d'en-tête gardés (ce
//        ne sont pas des défauts, grille D2). STY-10
//        Anomalie persistante : le champ divergent
//        n'est pas nommable par lecture du code seul
//        (dumps 235 identiques, candidat restant :
//        Souligne/Position, invisibles au dump 235 et à
//        la sérialisation Markdown) — piège élargi
//        journal-seul (modèles directs et normalisés
//        champ par champ par réflexion, locaux complets
//        GetLocalValueEnumerator, verdicts de
//        comparaison), aucun correctif librairie pour
//        ce sous-item avant le nommage au journal 271 ;
//        aller-retour canonique rejeté avec preuve
//        (les deux vues perdent la distinction STY-08 :
//        StyledText dégrade le tableau D2, Markdown
//        dégrade le code accent+pipe en cellule).
//        Plafonds, assertions et dénominateur 321
//        inchangés ; PERF-09 et HORM-18 sans changement.
//        Lot correctif journal 271 (push 237) : STY-10
//        Anomalie fermée par le mécanisme nommé au piège
//        v2 (Alignement Gauche vivant contre Justifie
//        détaché) — le FlowDocument de
//        MarkdownRenderer.Render épingle TextAlignment =
//        Left (défaut Gauche du modèle) : la lecture du
//        modèle ne dépend plus du contexte d'hébergement
//        (défaut WPF Justify du document détaché contre
//        Left hébergé), aucun masque de comparaison,
//        Justifie explicite intact. STY-15 levier build
//        (jugée 4 186/4 000) : le groupe de rangées des
//        tableaux est construit détaché et ajouté au
//        Table en dernier (ordre du témoin structure
//        égale à 767 ms contre rendu 1 300 ms au journal
//        271), pinceaux résolus par rangée, Paragraph
//        naissant avec son Run sur le chemin rapide —
//        structure produite identique. STY-06 Lent
//        nouveau (3 211/3 000, barre police/couleur) :
//        piège discriminant journal-seul (phases, chaud,
//        témoins natifs, seuils pré-enregistrés), aucun
//        levier aveugle. Fuzz élargi (800 064 cas) : trois
//        instabilités canoniques préexistantes corrigées
//        — numérotation continue des sous-listes
//        ordonnées adjacentes (MarkdownSerializer),
//        séparation saut+blancs+saut (StyledTextParser),
//        blancs de bord des lignes citées dégradées.
//        PERF-09 sans changement (C4 décision Samuel).
//        Plafonds, assertions et dénominateur 321
//        inchangés.
//        Étape 7 v60 (push 238) : scénarios STY-18..26
//        (vérification exhaustive, dénominateur 321 → 330)
//        et correctif librairie trouvé par leur préparation
//        — un paragraphe vide fait de balises ([h1][/h1],
//        [align=center][/align], [bold][/bold]) suivi
//        d'exactement une ligne vide faisait manger le
//        premier caractère du paragraphe suivant par la
//        sécurité anti-boucle de LireBlocs (StyledTextParser) :
//        l'avance d'un caractère ne se fait plus que si la
//        lecture n'a pas progressé. Aucun changement d'API
//        publique, aucun plafond ni assertion existant touché.
//   v61 (2026-12-11) — Propriétés post-v60 (équipe SMALL,
//        décision Samuel 2026-12-11 : implémenter puis
//        fusionner, ×5 100 % sur master). FilePickerCustom :
//        glisser-déposer de fichiers (AllowDrop hérité
//        réutilisé, handlers tunnel avant la sonde texte
//        ProtegerDepot ; événement routé FilesDropped levé
//        avant la pose, e.Handled = veto, handler qui lève
//        = pas de pose ; bornes 1 024 chemins / 32 767
//        caractères, aucune E/S disque, aucun filtrage
//        d'extension ; mode Save refusé ; IsFileDragOver
//        lecture seule, visuel FocusedBorderBrush ;
//        FilePicked reste réservé au dialogue).
//        SearchBoxCustom + AutoCompleteBoxCustom :
//        SearchDelay (int ms, défaut 0 = immédiat, clamp
//        [0, 10 000]) — retarde seulement le refiltrage de
//        frappe (DispatcherTimer paresseux Background,
//        arrêté au Unloaded ; TextChanged, Entrée, loupe,
//        choix et GotFocus jamais retardés).
//        TimePickerCustom : HourStep (modulo 24, minutes
//        conservées) + SecondStep (modulo 86 400, traverse
//        les minutes), respectés tels quels comme
//        MinuteStep/MillisecondStep, arithmétique long.
//        ListBoxCustom : EmptyContent (objet, défaut null)
//        + EmptyContentTemplate ; EmptyText conservé,
//        EmptyContent gagne quand non null ; présentateur
//        gardé (ToString hostile borné, thread étranger et
//        cycle d'arbre refusés), détaché dès qu'il y a des
//        items (parité VAL-62), cliquable/focalisable, nom
//        UIA de repli EmptyText ou chaîne EmptyContent.
//        Scénarios DRP/DLY/STP/EMP ajoutés (dénominateur
//        330 → 366). Aucun plafond ni assertion existant
//        touché.
//   v0.1.60 — Renommage de version décidé par Samuel le 2026-12-12
//        (ancien compteur v61) : le projet passe en 0.1.60, chaque
//        mise à jour incrémente le dernier nombre ; pushes inchangés.
//   v0.1.61 — Lot correctif journal local Samuel 2026-12-12
//        (push 259) : levées PropertyChanged UIA toujours
//        différées Background coalescées (levée synchrone en
//        cascade perdue dans le cœur natif) ; coalescence des
//        marches client (ComboBox/TagBox sans auditeur
//        structure, bascule aperçu/source RichTextBox gardée) ;
//        harnais : heartbeat d'arrière-plan + budget variantes
//        du piège STY-15 v3 en régime lent, piège livraison UIA
//        4 bras journal-seul (UIA-19). Aucune API publique
//        supprimée ni renommée, aucun plafond touché.
//   v0.1.62 — Vitrine : mentions v59 périmées corrigées (titre
//        de fenêtre, étiquettes « nouveau v59 » retirées,
//        README) (push 260).
//   v0.1.63 — Lot correctif journal local Samuel 2026-12-12
//        18 h 11 (push 261) : levée UIA sans sondage
//        InvalidatePeer (double annonce retirée), pertes
//        silencieuses de ReleverUia fermées (exception isolée
//        par entrée, re-planification bornée 3 tentatives) ;
//        invalidation enfants ComboBox/TagBox au-delà de
//        1 000 enfants exposés : un seul ChildrenInvalidated
//        au lieu de la marche UpdateSubtree complète
//        (~0,104 ms/item sous auditeur réel, SEC-39/VAL-08) ;
//        harnais journal-seul : piège latence UIA 4 bras,
//        témoin natif bascule MAX-04, témoin forme pastille
//        VAL-57, compteurs de marches SEC-39. Aucune API
//        publique supprimée ni renommée, aucun plafond ni
//        assertion touché.
//   v0.1.64 — Lot anomalies journal local Samuel
//        2026-12-12 21 h 16 (push 262) : retour arrière
//        global du levier A grand volume ComboBox/TagBox
//        du lot 261, réfuté par la mesure sous auditeur
//        réel (SEC-39 43 291 -> 89 689 ms jugées, VAL-08
//        5 257 -> 5 913, VAL-57 neutre : la marche
//        UpdateSubtree part du layout, le
//        ChildrenInvalidated ajoutait une relecture
//        client complète) — sans auditeur marquage
//        paresseux du push 259, avec auditeur
//        InvalidatePeer() d'origine ; garde conteneur
//        réalisé sur les ResetChildrenCache de sélection
//        ComboBox (plus de ChildrenInvalidated d'items
//        non réalisés) ; pertes silencieuses restantes de
//        ReleverUia fermées (exception à la levée et
//        ListenerExists faux re-planifiés, borné 3, aucun
//        compte changé en régime sain) ; SetName
//        conditionnel dans la barre d'outils RichTextBox
//        (doublon ItemStatus UpdateSubtree retiré quand
//        le nom ne change pas) ; harnais journal-seul :
//        piège PIEGE-CONTEXTE-UIA dans UIA-13/14/19 et
//        VALSTATE-03 (bras fantôme gardé après fenêtre
//        jugée, directe, témoin natif, abonnement âgé —
//        seulement si le compte jugé est déficient),
//        PASSES-SEC39 v2 (horodatage + source de chaque
//        signal de structure), PIEGE-ENV palier 0
//        (processus parent nom seul, adornments). Aucune
//        API publique supprimée ni renommée, aucun
//        plafond ni assertion ni fenêtre jugée touchés ;
//        contrat d'exposition VAL-65 B inchangé (décision
//        Samuel en attente, chiffrée au rapport).
//   v0.1.65 — Lot « tout ça » journal local Samuel
//        2026-12-13 11 h 11 (push 263) : attente bornée
//        sur compteur UIA-13/14/19 (retard de livraison
//        prouvé par le fantôme 703 / 7 641 ms, borne
//        15 s partagée par scénario, assertions
//        inchangées, expiration = même verdict, latence
//        journalisée ATTENTE-UIA ; timeout UIA-13/14
//        30 -> 90 s pour qu'un vrai échec reste Anomalie
//        et ne devienne pas Gel) ; piège journal-seul
//        PIEGE-AUDITEURS-UIA (accumulation 81 -> 28 051
//        auditeurs au fil du run, base uniforme par clé,
//        audit : aucune fuite d'abonnement chez nous) ;
//        compteurs COUT-AUDITEUR SEC-39/VAL-08 (excès
//        ~2,2x le quantum 107 µs/item non attribué,
//        hypothèse auditeur chargé à trancher) ;
//        compteurs discriminants UIA-20/PERF-02/VAL-62/
//        PERF-09/UIA-14 segments ; documentation
//        approuvée : VAL-57 Lent OK (témoin-forme ratio
//        1,05), MAX-04 plafond 15 000 « sans auditeur »
//        (témoin natif ratio 2,11), SEC-39/VAL-08
//        plafonds « sans auditeur », exposition liste
//        fermée gardée. Aucun fichier librairie touché
//        hors Version.cs, aucune API, aucun plafond
//        Lent ni assertion touchés.
//   v0.1.66 — Lot 264 (push 264), journal local Samuel
//        2026-12-13 16 h 21 (431/440, Lent 6, Anomalie 3 ;
//        CI 333 440/440) : discriminant de position
//        VALSTATE-03 tôt/tard + piège sauts auditeurs
//        HORM/MAX (un avis par HWND popup, client
//        externe) ; discriminant PASSES SEC-39 bras
//        alternés (confondant Subtree à isoler) ;
//        chronos complets UIA-13/14 (excès = Add/Remove
//        handler client harnais ~4 s, parité native) ;
//        registre SEC-39 troisième état. Harnais +
//        documentation seulement, aucun fichier librairie
//        hors Version.cs, aucune assertion/plafond/API
//        touché, exposition inchangée.
//   v0.1.84 — Lot suivi CI 355 (push 284) : TXT-01
//        régression vraie de la poussée des vues v0.1.83
//        (5 Mo : layout 68 742 ms contre 207 ms au CI 354)
//        — fusion des segments Markdown linéaire
//        (StringBuilder, plus de concaténation
//        quadratique) + un seul LireModele pour
//        StyledText/MarkdownText par rendu. Scénarios
//        TPL-11/TPL-04/VALSTATE-12/TXT-05/TXT-25 au
//        nouveau contrat du rapport Samuel (assertions
//        d'intention préservées, anciens contrats
//        documentés). PERF-09 Lent = épisode hôte prouvé
//        au journal (témoin natif texte stallé pareil),
//        aucun plafond touché, re-journal.
//   v0.1.83 — Batch rapport Samuel 2026-12-16 (8/10,
//        animations NO-GO, tout OK d'abord) : sélecteur
//        de thème suit le thème, CircularProgressBar
//        visible par défaut, molette NumericUpDown/
//        Password/AutoComplete, RichTextBox (police,
//        SearchText, ToolbarBackground, MarkdownText/
//        StyledText récupérés), TagBox collage Excel,
//        validation sans écrasement, Expander/Card/
//        FilePicker, DatePicker popup, Button IconSpacing
//        8 + IsLoading, ComboBox Watermark alias,
//        Divider TextCornerRadius SUPPRIMÉ (casse :
//        migrer vers CornerRadius), CheckBox
//        CornerRadius 3 + HoverBackground, ColorPicker
//        sliders + PresetSwatchSize 15, MessageBox
//        centré + icône propriétaire, noms publics
//        IsTrack/GuardedContentPresenter (alias
//        obsolètes gardés). Vitrine : titres exacts
//        partout, Light/Dark/Green/Sunset, recherche
//        au clic, Generator témoin cachable, exemples
//        manquants ajoutés. Template rapport régénéré
//        en place, couleurs réinitialisées puis batch.
//   v0.1.82 — Toast écrasé MesFilms (Samuel 2026-12-14) :
//        le toast Show héritait de la cellule (0,0) du Grid
//        hôte (colonne barre latérale MesFilms) ; span complet
//        sur tout le Grid + ZIndex maximal par défaut aussi
//        pour un toast déclaré (surimpression, toast sur toast
//        permis, clic arrêté à celui du dessus). Scénario
//        VAL-66, dénominateur 442.
//   v0.1.81 — Lot 278-279 (push 278-279) : bulle de
//        sélection et popups reliés au thème
//        (ThemeBrushFallback, famille popup/sélection),
//        index recherche vitrine complété (StyledText
//        trouvable), mentions v59 visibles retirées.
//   v0.1.80 — Lot 278 (push 278) : idem, première partie.
//   v0.1.79 — Lot 277 (push 277) : avertissements à zéro
//        (MC3072 EmptyContent, CS0219, CS8602) et
//        sélecteur de thème relié au thème (défauts en
//        métadonnées au lieu de valeurs locales,
//        ComboBoxCustom + SearchBoxCustom).
//   Nettoyage 2026-12-14 (sans incrément, doc seulement) :
//        rapports v59 éparpillés à la racine et journaux
//        CI temporaires retirés, logs/updates complétés.
//   v0.1.78 — Lot 276 (push 276) : vitrine complétée
//        (carte grand tableau Markdown 500x5 à la
//        demande, carte Accueil MessageBoxCustom,
//        étiquettes (nouveau …) périmées retirées,
//        blocs code à copier à jour, bouton
//        ApplyHighlight(couleur)) + coquille vitrine :
//        themeCombo/navSearch posent fond/texte/
//        bordure depuis le thème (le défaut blanc
//        constructeur RA5.7 reste le défaut montré
//        dans les démos). Aucun fichier librairie
//        touché hors Version.cs, aucune API.
//   v0.1.77 — Lot 275 (push 275) : STY-23 aligné
//        découpage (2010 cellules en 2 morceaux,
//        total inchangé, CI 344) + UIA-21 inscrit
//        aux shards (dénominateur 441).
//   v0.1.76 — Lot 274 (push 274) : décision Samuel
//        2026-12-14 13:14, corriger anomalie et
//        Lent anormaux. Découpage des grands
//        tableaux Markdown > 2 000 cellules en
//        morceaux (contenu intact, en-tête non
//        répété, refusion aller-retour, STY-15
//        attendu ~17-24 s) + ComboBoxCustom.
//        ExposeItemsToAutomationWhenClosed
//        (défaut vrai = exposition actuelle,
//        opt-in grosses listes, UIA-21 nouveau,
//        dénominateur 441). MAX-04/VAL-57 :
//        aucun levier contrat inchangé prouvé,
//        plafonds inchangés.
//   v0.1.75 — Lot 273 (push 273) : discriminant
//        journal-seul du témoin bénin UIA-20
//        (partiel 2026-12-14 12 h 06 : bénin
//        librairie 269 ms contre natif bénin 28,
//        ratio 9,61, pompes 240/269, dSondesDiag
//        15399) — deltas des compteurs diag
//        existants par réflexion (pose/lots/
//        retrait + phases agrégées), seuils
//        pré-enregistrés mutations contre balayage
//        contre neutralisations contre sondes.
//        Aucun fichier librairie hors Version.cs,
//        aucun levier appliqué (attribution
//        d'abord), aucun verdict/plafond/assertion
//        touché, décisions de contrat en attente
//        non appliquées.
//   v0.1.74 — Lot 272 (push 272) : nettoyage
//        journal-seul des pièges ayant livré leur
//        preuve au partiel 2026-12-14 11 h 22
//        (MAX-04 témoin natif + segmentée contrôle,
//        STY-15 v3, SEC-39 discriminant PASSES,
//        UIA-19 livraison, LATENCE réduite 1+2,
//        QUANTUM v2, STY-11, UIA-12 témoin chaud,
//        appels PORTES UIA-12/13/14/19,
//        STY-08/10, SEC-23), témoin librairie bénin
//        UIA-20 + sondes par site, étiquettes
//        d'étapes hors exclu. Aucun fichier librairie
//        hors Version.cs, aucun verdict/plafond/
//        assertion touché, décisions de contrat en
//        attente non appliquées.
//   v0.1.73 — Lot 271 (push 271) : témoin natif
//        UIA-20 encore illisible au CI 340
//        (GetHashCode/Equals hostiles levés par le
//        natif non gardé après le ToString du CI 338)
//        — items du témoin bénins comptés, même churn
//        10x50, écart nommé dans les lectures,
//        défenses par phase sélection/finditem.
//        Journal-seul, aucun verdict touché.
//   v0.1.72 — Lot 270 (push 270) : correction du
//        témoin natif UIA-20 (journal-seul) illisible
//        au CI 338 (InvalidOperationException en
//        24 ms : le ListBox natif non gardé lève sur
//        le ToString hostile du filet) — items du
//        témoin à GetHashCode/Equals hostiles mais
//        ToString bénin compté, écart nommé dans les
//        lectures pré-enregistrées. Aucun verdict/
//        plafond/assertion touché, aucune librairie.
//   v0.1.71 — Lot 269 (push 269), directive Samuel
//        2026-12-14 06 h 39 (optimiser tableaux STY-15
//        et SEC-39, trop lent) : optimisations
//        librairie contrat/rendu inchangés —
//        MarkdownParser découpe de rangée par tranches
//        sans échappement/code (parse tableau géant
//        -36 % mesuré console, fuzz équivalence 4000
//        sources identique), RichTextBoxCustom
//        estimation hauteur arrêtée dès le seuil prouvé,
//        ComboBoxCustom gardes générateur jamais démarré
//        + fast-path style avant résolution + capacités
//        pré-dimensionnées, HelpersInternes nom sans
//        marqueur un balayage (gain SEC-39 estimé
//        400-1600 ms sur 57987, à confirmer au journal,
//        DiagFastPathStyleLibrairie ~+100000/segment
//        attendu) ; pièges STY-15 v3 CHUNKS (10 tables
//        x 500) + STYLE (locaux -> style implicite)
//        journal-seul temps exclu, seuils
//        pré-enregistrés, mural ajouté ~17-24 s sous
//        auditeur. Aucun verdict/plafond/assertion
//        touché ; décisions contrat chiffrées non
//        appliquées (découpage morceaux, plafond
//        cellules, exposition opt-in, plafond
//        matérialisation). Le lot 268 journal-seul
//        (v0.1.70, push 268) était déjà poussé à
//        06 h 37 EST, avant la directive de 06 h 39 :
//        l'optimisation arrive donc en lot 269.
//   v0.1.70 — Lot 268 (push 268), partiel local Samuel
//        2026-12-14 06 h 18 (24 scénarios, 19 OK,
//        Lent 4, Anomalie 1 ; UIA-13/14 OK, quanta
//        disparus) : journal-seul uniquement, aucun
//        verdict/plafond/assertion touché, aucune
//        décision Samuel appliquée (pas d'exclusion
//        quanta, pas d'exposition opt-in, pas de
//        connus non bloquants). MAX-04 : bascule 1
//        froide jugée segmentée dans son chrono
//        (36173/30000 Anomalie, segmentée contrôle
//        25909), bascule 2 mesurée après échec en
//        temps exclu, témoin natif ré-ajouté
//        (réouverture écrite lot 267 déclenchée).
//        UIA-20 : témoin natif même churn 10x50
//        (Lent 2020/1800 régime récurrent, lectures
//        parité native vs coalescence librairie).
//        SEC-39 : discriminant PASSES bras alternés
//        ré-ajouté (réouverture >135 µs/item
//        déclenchée 4/4 segments 142-148, perturbation
//        propre du discriminant notée). Aucun fichier
//        librairie hors Version.cs.
//   v0.1.69 — Lot 267 (push 267), partiel local Samuel
//        2026-12-13 21 h 40 (34/40, Lent 5, Anomalie 1) :
//        UIA-13/14 abonnements PropertyChanged jugés en
//        thread de fond awaité (attente réelle comptée
//        dans la jugée, aucune exclusion des quanta,
//        assertions/plafonds inchangés ; quanta sync
//        7 993/7 980 ms, fond mesuré 78+31 ms au
//        discriminant v1) + discriminant v2 journal-seul
//        fenêtres fraîches sync d'abord (lectures pré-
//        enregistrées) ; nettoyage pièges journal-seul
//        prouvés MAX-04 (témoin natif ratio 2,05 4e
//        confirmation + bascule après échec, ~112,7 s
//        mural) et UIA-13 (témoin natif A2 + POMPE1,
//        ~29,8 s mural, ISENABLED conservé chrono
//        propre), jugées/verdicts/plafonds inchangés.
//        Aucun fichier librairie hors Version.cs, aucune
//        exclusion UIA-13/14, aucun changement de contrat
//        d'exposition, aucun connu non bloquant appliqué :
//        décisions Samuel présentées chiffres à l'appui.
//   v0.1.68 — Lot 266 (push 266), partiel local Samuel
//        2026-12-13 20 h 27 (73/81, Lent 5, Anomalie 3) :
//        VALSTATE-03 attente bornée HelpText (preuve
//        delta=2, retard livraison ~4,2 s, borne 15 s,
//        Timeout 60 s, assertions/plafond inchangés) +
//        discriminant journal-seul PIEGE-QUANTUM-UIA en
//        fin UIA-14 (abonnement thread de fond vs sync,
//        phases jugées UIA-13/14 inchangées, restent Lent
//        ce lot) ; nettoyage pièges journal-seul prouvés
//        MAX-04/VAL-08/SEC-39/VAL-57/STY-15 (gain mural
//        partiel ~17,9 min, jugées/verdicts/plafonds
//        inchangés, planchers sous auditeur démontrés,
//        aucun levier librairie à exposition égale).
//        Aucun fichier librairie hors Version.cs, aucune
//        exclusion UIA-13/14, aucun changement de contrat
//        d'exposition, aucun connu non bloquant appliqué :
//        décisions Samuel présentées chiffres à l'appui.
//   v0.1.67 — Lot combiné 265 (push 265), journal local Samuel
//        2026-12-13 18 h 17 (431/440, Lent 6, Anomalie 3,
//        mêmes 9 qu'à 16 h 21 ; CI 334 440/440) : section
//        « À regarder » StressTest (union pas-OK historique
//        local + zones touchées du lot + signes >= 80 % du
//        plafond, verdict essentiels, historique persistant
//        interactif seulement, VALSTATE-03 phase tôt forcée
//        en partiel journal-seul) ; correction instrument
//        SEC-39 : compteur PASSES sorti du chemin jugé
//        (confondant prouvé ratio 1,85 au discriminant lot
//        264, PROPRIÉTÉ-SEULE déclencheur ; mesure gardée
//        hors jugée par le discriminant bras alternés en
//        temps exclu, deltas diag + coût auditeur toujours
//        journalisés par segment) ; synthèse comptable
//        UIA-13 journal-seul (quanta Add/Remove déjà dans
//        invokeDelay, phases murales vs jugée runner).
//        Aucun fichier librairie hors Version.cs, aucune
//        assertion/plafond/API touché, exposition
//        inchangée ; VALSTATE-03/MAX-04/VAL-08 sans levier
//        librairie prouvé, contrat inchangé, aucun
//        classement sans le mot de Samuel.
//   v0.1.85 — Lots 1-2 fonctionnement : crash generateur ToggleSwitch non-fini, molette relais champs fermes + page SearchBox, NumericUpDown negatif exemple, RichTextBox taille police toolbar + StyledText styles paragraphe + tableau GFM, TagBox editable/hauteur, TextBox IsValid separe message + RTL supprime, Button IsLoading IsEnabled jamais force.
//   v0.1.86 — Lots 3-5 : ComboBox doublons supprimes + Watermark uniformise alias garde, PasswordReveal IsValid exemple restaure, recherche sans doublons, ColorPicker sliders visibles + PresetSwatchSize 40, cosmetique 1px/hover/tailles, exemples separes, code cartes, ordre liste, ValidationState propriete partagee.
//   v0.1.87 — 5 nouveaux themes integres demandes par Samuel : Ocean, Violet, Sakura, Crimson, Neon (9 themes fournis, 10 pinceaux chacun, non retirables) ; selecteur et page ThemeManager de la vitrine a jour, THM-01 et console au nouveau contrat.
//   v0.1.88 — rapport v0.1.87 (NO-GO 0.2.0) : ValidationState Normal sans message par defaut (ShowNormalValidationMessage opt-in), IsLoading pressé visuel restaure, ShowErrorMessage carte contraste, FilePicker hover neutre + exemples separes, IsValid mots de passe decouple de ValidationState, CircularProgressBar cercles superposes, PresetSwatchSize defaut 32, ComboBox espacement aligne TextBox (18 px), oeil ouvert +1px, ShowPasswordStrength champ taille normale barre dessous, IsRegexValid/Password exemples separes, LinkClicked creer un lien.
//   v0.1.89 — logique Expander demandee par Samuel : ValidationState non null alloue l'espace en dessous (ou au-dessus) sans toucher a la taille du champ, Height = taille du champ, total = Height + espace, retour null retire l'espace ; meme logique ShowPasswordStrength true = +12 px dessous, champ intact ; CircularProgressBar piste/arc realignes (arrondi de layout desactive sur les deux, centres identiques tailles impaires/non carrees), TPL-04 multi-tailles, VALSTATE-01 Height fixe famille complete.
//   v0.1.90 — fluidite (rapport v0.1.89, Samuel : animation CircularProgressBar IsIndeterminate « un peu laggy ») : retrait du plafond Timeline.SetDesiredFrameRate(anim, 60), seul de la librairie — DesiredFrameRate limite, il ne garantit pas 60 ips ; pleine cadence de l'ecran comme ButtonCustom IsLoading et ProgressBarCustom, geometrie/alignement v0.1.89 intouches ; TPL-04 echantillonne le spin ~2 s (pas/seconde, delta median/p95, arc.Data meme reference, LayoutUpdated=0). PERF-09 (CI 365 Lent 69 383 ms / plafond 21 000) : aucune optimisation librairie au nom de ce journal (98,1 % d'attente externe, cpuThread 0-0,87 %, pauses GC 0-3,7 ms, contrefactuel sain ~1,4 s ; signature formelle indeterminee, temoin apparie saute) — piege discriminant v7 journal-seul : heartbeat fil independant 250 ms pendant tout le scenario, temoin apparie deplace avant seg1, histogramme par pose >1/>10/>40 ms par bloc ; criteres C1..C5, seuils et plafonds inchanges.
//   v0.2.0 — animations vague 1 (pilote, GO Samuel 2026-12-18,
//        catalogue marquant complet par vagues) : moteur partagé
//        Animations.cs — AnimationManager.EnableDefaults (opt-in,
//        défaut éteint = comportement actuel exact), IntensityLevel
//        Subtil/Normal/Marquant (amplitude + durée), propriétés
//        attachées par moment partout (Entrance/Hover/Press/Focus/
//        StateChanged, défaut null, None explicite et
//        AnimationEnabled=false gagnent sur le global),
//        AnimationDuration 150 ms / AnimationIntensity /
//        AnimationEasing, catalogue 19 génériques + 4 signatures
//        pilotes (Button Ripple point de clic + enfoncement
//        élastique, CheckBox crochet dessiné + rebond + mini onde,
//        ToggleSwitch pastille goutte, Expander dépliage élastique,
//        Card inclinaison souris + reflet), AnimationRegistry
//        niveau 2, délégué libre niveau 3 contenu si hostile,
//        reduced motion Windows respecté, opacité/transforms
//        seulement, interruption depuis la position actuelle.
//        Pourquoi : fiche design 2026-12-13 (5 décisions Samuel),
//        pilote borné avant extension vagues 2-3 (catalogue
//        complet, vague ThemeManager) — rien imposé par défaut.
//   v0.2.0 — animations vague 2 (généralisation, GO Samuel
//        2026-12-18) : signatures marquantes sur tous les autres
//        contrôles — RadioRing (point + anneau), StarCascade
//        (étoiles cascade + éclat), ToastBounce (entrée rebond +
//        titre pop, ZIndex/clics intouchés), TabSlide (contenu
//        glisse dans le sens du changement + en-tête pop),
//        PopupUnfold (ComboBox/DatePicker/TimePicker/ColorPicker/
//        AutoComplete dépliés depuis le bouton), LiquidWave
//        (rayures défilantes + tête liquide, choix documenté),
//        CometTrail (tête lumineuse + traînée, alignement v0.1.89
//        et fluidité v0.1.90 intouchés, aucun plafond d'images),
//        PillSlide (pastille glisse et s'étire), PagePop (numéro
//        actif pop, autres glissent), TagPop (étiquettes pop
//        entrée, resserrement sortie), SearchFocus (loupe pivote
//        + barre s'élargit en transform), ThumbGrow (pouces
//        Slider/RangeSlider), FieldFocus (bordure fondu +
//        Underline des champs) ; défauts EnableDefaults par
//        contrôle documentés (ListBox/ScrollViewer/Divider/
//        RichTextBox : génériques sensés seulement), Attach dans
//        les 26 constructeurs restants, exception par contrôle
//        gagne, éteint = comportement actuel exact (ANIM-19).
//        Pourquoi : catalogue marquant complet approuvé par
//        Samuel, livré par vagues ; vague 3 ThemeManager
//        (goutte d'eau) séparée, non lancée.
//   v0.2.0 — animations vague 3 ThemeManager (GO Samuel
//        2026-12-18, brainstorm goutte d'eau) : transition de
//        thème opt-in — TransitionMode None (défaut, sec exact) /
//        Interpolation / Wave ; ThemeTransitionDuration (0 = sec,
//        250 ms défaut en mode Interpolation, interruption depuis
//        la couleur affichée, dégradé personnalisé sec documenté,
//        pinceaux exacts réinstallés en fin) ; vague goutte d'eau
//        ThemeWaveDuration 500 ms défaut (400-600 visé),
//        ThemeWaveOrigin Center/ClickPoint + ApplyTheme(nom,
//        point), ThemeWaveDistortion Subtle (défaut actuel) /
//        Strong à comparer à l'œil, bord ondulé géométrique +
//        anneaux secondaires (pas un shader, nommé honnêtement),
//        capture ancien affichage plafonnée 8,4 Mpx en adorner
//        non cliquable, nouveau thème installé dessous (état réel
//        pendant l'effet), fenêtre active seulement, replis
//        nommés (capture échec/trop grande, redimensionnement,
//        reduced motion, veto ThemeChanging = aucune animation)
//        vers interpolation ou sec, StopThemeTransition /
//        IsThemeTransitionInProgress / IsThemeWaveInProgress.
//        Pourquoi : fiche design sections 6-7 + décisions Samuel
//        (origine au choix, distorsion forte ET subtile à tester,
//        anneaux oui) ; rien imposé par défaut.
//   v0.2.1 — patch suite au rapport v0.2.0 de Samuel (2026-12-18,
//        « Go pour tout corriger ca », incrément selon sa règle :
//        patch de correction suite à un rapport). Aucune animation
//        par défaut/obligatoire : EnableDefaults ne complète que les
//        contrôles marqués volontairement (propriété de moment,
//        CustomAnimation ou AnimationEnabled=true), un réglage seul
//        ne marque pas. Famille focus/glow tenue (adorner tant que
//        focus/survol dure), Tilt/Droplet visibles, Flip 360°,
//        TiltShine borné, ElasticExpand prononcé, signatures
//        adoucies (CheckBox/Toggle/Toast/Radio/Rating/Segmented),
//        LiquidWave rayures ~/2 + couleur FillBrush, Ripple anneau
//        transparent, CometTrail orbite au périmètre, adorner borné
//        à l'élément (rectangle néon PopupUnfold fermé), fluidité
//        interpolation vsync + vague masque pair-impair 56 segments
//        + stylos anneaux gelés, ThemeTransitionDuration défaut 250
//        et 0 = classique sec, ThemeWaveDuration sans plafond,
//        AnimationEasing appliquée aux images-clés. Vitrine : 1
//        animation par exemple, exemples ListBox/ScrollViewer/
//        Divider/RichTextBox, Reduced motion et Éteint trouvables,
//        générateur d'animation AnimationRegistry (code XAML + C#),
//        propriétés d'animation au générateur, explications
//        donner/créer son animation. StressTest : ANIM-32..36,
//        dénominateur 478, harnais journal local (auditeurs,
//        ANIM-02/31, DLY-06, TPL-04, SEC-25, MAX-09 discriminants).
//   v0.2.2 — corrections du rapport v0.2.1 de Samuel (39 OK /
//        21 Mineur / 9 Majeur) : famille halo visible dans la
//        boîte (Glow doux sans fond, plus de rectangle néon
//        permanent), LiquidWave/CometTrail suivis, PopupUnfold
//        sans spawn, PillSlide borné, TagPop sur le nouveau tag,
//        SearchFocus sans soulignement parasite, Tilt lissé +
//        TiltShine synchronisé, Entrance différée visible,
//        défauts ScrollViewer/Divider/ListBox, RippleOut nouveau
//        (catalogue 37), FilePicker IsEditable défaut true,
//        CheckBox/Radio collision = contenu, Expander multiligne,
//        interpolation RGB linéaire une vague par image. CI 394 :
//        OK 488/490, 99,6 %, console 403.
//   v0.2.3 — toutes les versions WPF (demande Samuel) : 5 assets
//        net472 (Framework 4.7.2/4.8/4.8.1), netcoreapp3.1 (Core
//        3.0/3.1, .NET 5), net6/8/10-windows (6/7, 8/9, 10) ;
//        couche Compat interne, aucune API publique nouvelle,
//        dégradations avant .NET 6 documentées. Console 403
//        compilée 5 cibles, roulée 6/8/10, Framework/Core 3.1
//        runtime à prouver sur Windows/CI.
//   v0.2.4 — 3 nouvelles animations opt-in (catalogue 37 -> 38) :
//        AnimatedText (tout texte, se joue seulement quand le
//        texte change), Magnetic (élément entier élastique vers
//        le curseur, 8/14/22 px Subtil/Normal/Marquant, point de
//        clic fixe), CursorSpotlight (lumière sous le contenu,
//        traverse les bordures, fenêtre entière ou une zone).
//        Docs EN/FR + template section 2.3 (12 lignes jaunes).
//   v0.2.5 — patch suite au rapport v0.2.4 de Samuel
//        (2026-12-21) : animations sur coins arrondis
//        (CornerRadius réel), AnimationBrush opt-in
//        (défaut accent du thème), Magnetic en approche
//        (MagneticProximity, défaut 56 px, 0 = survol
//        seul) et amplitude au choix (MagneticDistance,
//        NaN = auto 8/14/22, bornée), CursorSpotlight et
//        PopupUnfold corrigés, FieldFocus anneau contour
//        seul, vitrine réordonnée, boîte à outils VS
//        (manifeste + DesignTools), documentation.
//   v0.2.6 — patch suite au rapport v0.2.5 de Samuel
//        (2026-12-22) : Brighten/Ripple/RippleOut visibles
//        (contraste dérivé du fond, AnimationBrush gagne),
//        Focus Glow/Ring tenus visibles sans clignotement,
//        Lift relâché à la sortie, PopupUnfold réouvertures
//        sans glitch (horloges nettoyées), CursorSpotlight
//        clippé aux coins réels, HoverBackground famille
//        relié au thème par défaut (posé gagne, Transparent
//        éteint), exemples vitrine complétés (catalogue
//        AnimationBrush, MagneticProximity/Distance,
//        ApplyTheme point variable, AnimatedText multi-
//        contrôles, badge runtime), ANIM-63..66,
//        dénominateur 508.
//   v0.2.7 — patch suite au rapport v0.2.6 de Samuel
//        (2026-12-22, 69 lignes : OK 50, Mineur 8, Majeur 2,
//        aucun GO/NO-GO écrit ; GO/NO-GO après sa passe
//        v0.2.7) : géométrie des adorners liée au
//        RenderTransform de l'élément (Ripple/Ring suivent
//        la taille pendant clic/survol, TiltShine coins,
//        LiquidWave clip non transformé), Ripple/Ring
//        contour par défaut fond transparent, nouvelle
//        propriété opt-in AnimationFillBrush (couleur +
//        alpha du fond du cercle, ne démarre rien seule),
//        Glow carré exemple C EnableDefaults retiré +
//        clip Glow au-delà du flou, Magnetic zone de clic
//        qui suit le visuel déplacé sans élargir,
//        AnimatedText/AnimatedNumber alignés sur le texte
//        réel (plus de saut coin supérieur gauche),
//        ProgressBar/Circular calés pixel physique (plus
//        de zone vide ~1 px), 5 mini-apps fumée séparées
//        MiniApps/ (net472/Core 3.1/net6/net8/net10,
//        source partagée, badge cible/runtime/asset),
//        Clean DesignTools .old-* best-effort (MSB3061 =
//        avertissement), template réordonné animations
//        ensemble / thèmes ensemble / ordre vitrine /
//        zéro doublon (orange 14, jaune 6, bleu critique
//        31, exception batch seulement), ANIM-67..71,
//        dénominateur 513.
//   v0.2.8 — patch suite au rapport v0.2.7 de Samuel
//        (2026-12-23, 51 lignes : OK 42, Mineur 8,
//        Majeur 1 AnimationBrush ; avertissements
//        transitoires partis apres le run, ignores
//        cette fois selon Samuel ; aucun GO/NO-GO
//        ecrit, GO/NO-GO apres sa passe v0.2.8) :
//        adorners synchronises par image sur les
//        bornes reelles element -> couche (Ring
//        centre/taille au survol et au clic,
//        RippleOut centre en pleine action — vrai
//        bug librairie, pas l'exemple —, TiltShine
//        shine incline avec la carte), AnimatedText
//        X reel du champ TextBox, CursorSpotlight
//        bordure reduite au clic (un seul trait),
//        ProgressBar snapping piste/remplissage/
//        cadre et Circular diametre sans rentree
//        1 px (FillBrush affleurant), animations
//        jouables dans les 5 mini-apps .NET,
//        template deduplique (orange 7, jaune 5,
//        bleu critique 28, exception batch
//        seulement), ANIM-72..78, denominateur 520.
//   v0.2.9 — patch suite au rapport v0.2.8 de Samuel
//        (2026-12-29, 40 lignes couleur toutes OK, bilan
//        GO/NO-GO vide, 2 commentaires hors couleur) :
//        PaginationCustom largeur naturelle par defaut
//        (HorizontalAlignment=Left de style, Stretch/Width
//        explicites gagnent) + curseur Hand boutons actifs
//        seulement ; dropdown famille (PopupFollowHelper)
//        ferme quand le proprietaire devient invisible
//        (page vitrine SearchBox impossible a scroller :
//        Popup StaysOpen=False survivait a Collapsed,
//        capture molette), refocus garde IsVisible
//        SearchBox/AutoComplete, ShowPage ScrollToTop
//        differe apres layout ; DSG-02 + VIE-18,
//        denominateur 522.
//   v0.2.10 — patch suite au rapport v0.2.9 de Samuel
//        (2026-12-30, Pagination OK, page SearchBox
//        scroll mort nulle part une fois la page
//        ouverte) : suppression d'ouverture automatique
//        SearchBox/AutoComplete apres masquage (focus
//        restaure, Text en code, source, minuteur ne
//        rouvrent plus en fantome ; clic/frappe/Bas/
//        IsDropDownOpen=true explicite levent), filet
//        anti-piege molette hors Popup+champ (ferme +
//        relaie a l'ancetre defilable), capture liberee
//        au masquage/dechargement famille dropdown ;
//        VIE-19 + VIE-20, denominateur 524.
//   v0.2.11 — corrections mega audit securite Samuel
//        (2027-01-01, lots A+B+CD+E) : mot de passe revele
//        dur par defaut (6 DP), DoS formats/RTF/DragOver/
//        Markdown/StyledText/MinWidth/police URI, themes
//        scelles/liste blanche/veto, vague plafonnee 2 s
//        (reserve : contredit choix 2026-12-18, a valider),
//        threading/fuites/UIA, package source mapping/
//        determinisme/LICENSE ; SEC-41..65, denominateur
//        549, console 421.
//   RÈGLE VERSION (Samuel, 2026-12-18 15:30) : les vagues dev
//        animations restent v0.2.0 tant que la v0.2.0 n'est pas
//        stable et testée par Samuel — aucun incrément 0.2.1/
//        0.2.2 pendant le dev. Libellés remis à 0.2.0 partout,
//        historique Git non réécrit.
// ============================================================================

namespace CustomObjectWPF.Model;

/// <summary>
/// Version actuelle de la librairie CustomObjectWPF (un seul endroit).
/// La librairie est découpée en un fichier par contrôle depuis la v35 ;
/// ce fichier est le seul qui porte le numéro de version.
/// </summary>
public static class LibraryVersion
{
    /// <summary>Version.</summary>
    public const string Version = "0.2.11";
}

