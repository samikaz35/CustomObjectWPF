using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CustomObjectWPF.Model;

using StressTest.Models;
using StressTest.Services;

namespace StressTest.Models.Scenarios;

// =====================================================================
// Scénarios v59 lot 2C — sécurité rapide (plafonds anti-DoS).
// SEC-18 : TagBox (collage massif borné, plafond total, rendu borné).
// SEC-19 : teintes d'icônes (image géante simulée sans crash,
//          teinte normale inchangée, cache).
// SEC-20 : regex (pattern géant refusé, texte géant borné, vide =
//          valide documenté).
// SEC-21 : NumericUpDown Format géant plafonné en coercition.
// Le harnais ne s'exécute que sous Windows : prouvé ici par
// compilation + relecture ; le run de Samuel est la preuve
// d'exécution. La logique pure correspondante est prouvée en
// console (TestsTagBoxPlafonds, TestsTeinteIcones,
// TestsRegexPlafonds, TestsNumericFormatPlafond).
// =====================================================================

// =====================================================================
// SEC-18 — TagBox : collage massif borné
// =====================================================================
public sealed class Sec18TagBoxPlafonds : ScenarioBase
{
    public override string Id => "SEC-18";
    // Seuil recalibré (mandat lents 2026-12-05, run 507d5b1 :
    // 48 146 ms machine lente ; round 4 Release : 6 370 ms).
    // Coût dominant nommé par les chronos du journal :
    // collage 50 000 = 2 886 ms, Binding 6 000 = 10 531 ms,
    // et le solde (~34 s) = les 6 lots de 1 000 — chaque lot
    // finit par un RebuildTags COMPLET (1 000+2 000+…+5 000
    // = 20 000 constructions de pastilles, Children.Clear
    // compris) suivi du layout WrapPanel de toutes les
    // pastilles. Le layout de 5 000 pastilles visibles est
    // inhérent (WrapPanel non virtualisé, plafond rendu
    // 5 000 = la borne du contrat) ; la reconstruction
    // complète par lot est évitable (synchronisation par
    // ajout en fin de lot) — optimisation proposée au
    // mandat, TagBoxCustom.cs occupé par l'équipe TPL-10.
    // Les bornes par phase ci-dessous gardent les dents.
    public override long SeuilLentMs => 55000;
    public override string Groupe => "Sécurité";
    public override string Titre => "TagBox : collage massif borné (1000/lot, 5000 total, rendu borné)";
    public override string Controle => "TagBoxCustom";
    public override string Description =>
        "Collage presse-papiers de 50000 tags : 1000 ajouts seulement, durée bornée, champ " +
        "sans résidu géant. Collage de 50000 doublons : 1 tag, refusés remis dans le champ " +
        "bornés. Lots répétés : arrêt au plafond total de 5000. Tag de 1025 caractères " +
        "refusé, 1024 accepté. Collection de 6000 tags posée par Binding : données " +
        "intactes mais 5000 pastilles au plus dessinées (pas de gel de layout).";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(120);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var tb = new TagBoxCustom { Width = 500 };
        ctx.Zone.Children.Add(tb);
        await ctx.PomperAsync();
        TextBox? saisie = ValAide.Trouver<TextBox>(tb);
        ctx.Verifier(saisie != null, "Champ de saisie TagBox introuvable");
        saisie!.Focus();
        await ctx.PomperAsync();

        // Collage massif : 50000 tags distincts -> 1000 ajouts.
        Clipboard.SetText(string.Join("\t", Enumerable.Range(0, 50000).Select(i => "t" + i)));
        long duree = await ctx.ChronometrerAsync("Collage 50000 tags", async () =>
        {
            saisie.Paste();
            await ctx.PomperAsync();
        });
        ctx.Journal($"Collage 50000 : {tb.Tags!.Count} tags en {duree} ms, champ relu {saisie.Text.Length} caractères");
        Exiger(tb.Tags.Count == 1000,
            $"Collage 50000 : {tb.Tags.Count} tags, attendu 1000 (plafond par lot)");
        Exiger(duree < 5000, $"Collage 50000 : {duree} ms, attendu < 5000 ms");
        Exiger(saisie.Text.Length < 1000,
            $"Collage 50000 : champ relu {saisie.Text.Length} caractères, attendu < 1000 (pas de résidu géant)");

        // Collage de doublons : 1 tag, refusés bornés dans le champ.
        tb.Tags = new ObservableCollection<string>();
        await ctx.PomperAsync();
        Clipboard.SetText(string.Join(",", Enumerable.Repeat("a", 50000)));
        await ctx.ChronometrerAsync("Collage doublons 50000", async () =>
        {
            saisie.Paste();
            await ctx.PomperAsync();
        });
        ctx.Journal($"Collage doublons : {tb.Tags.Count} tag(s), champ relu {saisie.Text.Length} caractères");
        Exiger(tb.Tags.Count == 1, $"Collage doublons : {tb.Tags.Count} tags, attendu 1");
        Exiger(saisie.Text.Length < 10000,
            $"Collage doublons : champ relu {saisie.Text.Length} caractères, attendu < 10000 (refusés bornés)");

        // Plafond total : lots de 1000 jusqu'à 5000, puis refus.
        tb.Tags = new ObservableCollection<string>();
        await ctx.PomperAsync();
        for (int lot = 0; lot < 6; lot++)
        {
            int lotCourant = lot;
            long dureeLot = await ctx.ChronometrerAsync($"Lot {lotCourant} (1000 tags, rebuild + layout)", async () =>
            {
                tb.AddTagsFromText(string.Join(",", Enumerable.Range(lotCourant * 1000, 1000).Select(i => "u" + i)));
                await ctx.PomperAsync();
            });
            // Plafond de segment absolu (audit plafonds
            // 2026-12-07) : base 20 000 du 2026-12-06
            // inchangée, × facteur retiré ; coût dominant =
            // layout WrapPanel du panneau croissant (lot 5 :
            // 5 000 pastilles).
            long seuilLot = 20000;
            Exiger(dureeLot < seuilLot, $"Lot {lotCourant} : {dureeLot} ms, attendu < {seuilLot} ms (plafond absolu 20000 ms ; rebuild complet + layout WrapPanel)");
        }
        Exiger(tb.Tags.Count == 5000,
            $"6 lots de 1000 : {tb.Tags.Count} tags, attendu 5000 (plafond total)");
        Exiger(!tb.TryAddTag("encore"), "TryAddTag au plafond total : accepté, attendu refusé");

        // Longueur de tag : 1024 accepté, 1025 refusé.
        tb.Tags = new ObservableCollection<string>();
        await ctx.PomperAsync();
        Exiger(tb.TryAddTag(new string('x', 1024)), "Tag de 1024 caractères : refusé, attendu accepté");
        Exiger(!tb.TryAddTag(new string('y', 1025)), "Tag de 1025 caractères : accepté, attendu refusé");
        Exiger(!tb.TryAddTag(new string('x', 1024)), "Doublon exact du tag de 1024 caractères : accepté, attendu refusé");
        tb.Tags.Add("direct");
        Exiger(!tb.TryAddTag("direct"), "Tag ajouté en direct puis TryAddTag : accepté, attendu refusé (miroir)");

        // Collection hostile par Binding : 6000 tags, rendu borné.
        var hostile = new ObservableCollection<string>(
            Enumerable.Range(0, 6000).Select(i => "h" + i));
        long dureeRendu = await ctx.ChronometrerAsync("Binding 6000 tags", async () =>
        {
            tb.Tags = hostile;
            await ctx.PomperAsync();
            tb.UpdateLayout();
        });
        WrapPanel? panneau = ValAide.Trouver<WrapPanel>(tb);
        int pastilles = panneau == null ? -1 : panneau.Children.Count - 1; // -1 : le champ de saisie
        ctx.Journal($"Binding 6000 : {tb.Tags.Count} tags, {pastilles} pastilles dessinées en {dureeRendu} ms");
        Exiger(tb.Tags.Count == 6000, $"Binding hostile : {tb.Tags.Count} tags, attendu 6000 (données intactes)");
        Exiger(pastilles == 5000, $"Binding hostile : {pastilles} pastilles, attendu 5000 (rendu borné)");
        long seuilRendu = 25000;
        Exiger(dureeRendu < seuilRendu, $"Binding hostile : {dureeRendu} ms, attendu < {seuilRendu} ms (plafond absolu 25000 ms ; construction 5000 pastilles + layout)");
        Exiger(double.IsFinite(tb.DesiredSize.Width) && double.IsFinite(tb.DesiredSize.Height),
            "Binding hostile : DesiredSize non finie");

        // Tag géant ajouté en direct : pastille bornée, pas de gel.
        tb.Tags = new ObservableCollection<string> { new string('z', 100000) };
        await ctx.PomperAsync();
        tb.UpdateLayout();
        int plusLongLibelle = ValAide.TrouverTous<TextBlock>(tb)
            .Select(b => b.Text?.Length ?? 0).DefaultIfEmpty(-1).Max();
        Exiger(plusLongLibelle == 1025,
            $"Tag direct de 100000 caractères : plus long libellé relu {plusLongLibelle} caractères, attendu 1025 (1024 + « … »)");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// SEC-19 — Teintes d'icônes : image géante simulée
// =====================================================================
public sealed class Sec19TeinteImageGeante : ScenarioBase
{
    public override string Id => "SEC-19";
    public override string Groupe => "Sécurité";
    public override string Titre => "Teintes d'icônes : bitmap géant simulé sans crash, teinte normale inchangée";
    public override string Controle => "ButtonCustom, TextBoxCustom, PasswordRevealCustom";
    public override string Description =>
        "Un faux BitmapSource annonce 100000x100000 pixels et lève si on lit ses pixels : " +
        "posé comme icône de bouton, X de TextBox et œil de PasswordReveal avec une " +
        "couleur de teinte, il doit s'afficher non teinté sans crash ni allocation géante " +
        "(garde de dimensions). Une petite icône monochrome se teinte comme avant " +
        "(pixels vérifiés, alpha gardé), la deuxième teinte de même couleur vient du " +
        "cache (même instance). Frontière : 2000x2000 teinté, 2001x2000 non teinté. " +
        "Porte monochrome RA5.8 (verdict Samuel 2026-12-08) : une icône en " +
        "couleurs n'est jamais teintée (telle quelle, preuve de la porte) ; " +
        "le différentiel une-passe contre l'ancien enchaînement (conversion + " +
        "byte[] + recopie) reste prouvé pixel-exact sur les fixtures " +
        "monochromes (Bgra32, Rgb24, Pbgra32, alpha partiel, tout " +
        "transparent, 1x1, DPI 192). Allocations d'une teinte 256x256 non " +
        "cachée journalisées et bornées (< 2x le tampon final).";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(120);

    // BitmapSource factice : dimensions extrêmes, lecture interdite.
    // Si la garde de dimensions ne court-circuite pas avant
    // CopyPixels, le compteur le prouve (le catch-all de Teinter
    // rendrait la source telle quelle même sans garde : seul le
    // compteur discrimine garde et repli). Le faux n'est jamais
    // rendu : un BitmapSource custom sans dos WIC lève
    // NotImplementedException dans BitmapSource.UpdateCachedSettings
    // au rendu (run 0f2d321, exception Dispatcher pendant SEC-19) —
    // parité Image natif, un vrai bitmap géant WIC se rend sans
    // cette exception. Les poses du faux se vérifient donc sur
    // des instances non rendues (ApplyTemplate + callbacks).
    private sealed class FauxBitmapGeant : BitmapSource
    {
        public int AppelsCopyPixels;
        public override int PixelWidth => 100000;
        public override int PixelHeight => 100000;
        public override double DpiX => 96;
        public override double DpiY => 96;
        public override PixelFormat Format => PixelFormats.Bgra32;
        public override BitmapPalette? Palette => null;
        public override void CopyPixels(Array pixels, int stride, int offset)
        {
            AppelsCopyPixels++;
            throw new InvalidOperationException("CopyPixels appelé sur le faux bitmap géant : la garde n'a pas court-circuité.");
        }
        public override void CopyPixels(Int32Rect sourceRect, Array pixels, int stride, int offset)
        {
            AppelsCopyPixels++;
            throw new InvalidOperationException("CopyPixels appelé sur le faux bitmap géant : la garde n'a pas court-circuité.");
        }
        public override void CopyPixels(Int32Rect sourceRect, IntPtr buffer, int bufferSize, int stride)
        {
            AppelsCopyPixels++;
            throw new InvalidOperationException("CopyPixels appelé sur le faux bitmap géant : la garde n'a pas court-circuité.");
        }
        protected override Freezable CreateInstanceCore() => new FauxBitmapGeant();
    }

    private static BitmapSource PetitBitmap()
    {
        // 2 pixels : noir opaque, coloré transparent.
        var bmp = BitmapSource.Create(2, 1, 96, 96, PixelFormats.Bgra32, null,
            new byte[] { 0, 0, 0, 255, 10, 20, 30, 0 }, 8);
        bmp.Freeze();
        return bmp;
    }

    private static byte[] LirePixels(BitmapSource bmp)
    {
        int stride = bmp.PixelWidth * 4;
        byte[] pixels = new byte[bmp.PixelHeight * stride];
        bmp.CopyPixels(pixels, stride, 0);
        return pixels;
    }

    // Oracle « ancien pipeline » (décision 20) : conversion
    // FormatConvertedBitmap systématique, byte[] intermédiaire,
    // boucle de teinte historique. Le résultat une-passe doit
    // produire exactement ces pixels.
    private static byte[] AncienneTeinteAttendue(BitmapSource source, Color couleur)
    {
        var converti = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        int stride = converti.PixelWidth * 4;
        byte[] pixels = new byte[converti.PixelHeight * stride];
        converti.CopyPixels(pixels, stride, 0);
        for (int n = 0; n + 3 < pixels.Length; n += 4)
        {
            if (pixels[n + 3] > 0)
            {
                pixels[n] = couleur.B;
                pixels[n + 1] = couleur.G;
                pixels[n + 2] = couleur.R;
            }
        }
        return pixels;
    }

    private static BitmapSource Fixture(int largeur, int hauteur, double dpi, PixelFormat format, byte[] pixels)
    {
        int octetsParPixel = format.BitsPerPixel / 8;
        var bmp = BitmapSource.Create(largeur, hauteur, dpi, dpi, format, null,
            pixels, largeur * octetsParPixel);
        bmp.Freeze();
        return bmp;
    }

    private static BitmapSource Source256()
    {
        byte[] pixels = new byte[256 * 256 * 4];
        for (int n = 0; n < pixels.Length; n += 4)
        {
            pixels[n] = 30; pixels[n + 1] = 30; pixels[n + 2] = 30;
            pixels[n + 3] = (byte)(n % 5 == 0 ? 128 : 255);
        }
        return Fixture(256, 256, 96, PixelFormats.Bgra32, pixels);
    }

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var faux = new FauxBitmapGeant();
        faux.Freeze();

        // Bouton : icône géante + couleur -> posée telle quelle,
        // CopyPixels jamais appelé (instance non rendue, voir
        // FauxBitmapGeant). ApplyTemplate + re-pose de la couleur
        // exercent OnApplyTemplate et le callback de teinte.
        var boutonFaux = new ButtonCustom { Width = 160, Height = 40, Content = "Test", Icon = faux, IconColor = Brushes.Red };
        boutonFaux.ApplyTemplate();
        boutonFaux.IconColor = Brushes.Blue;
        boutonFaux.IconColor = Brushes.Red;
        Image? imgBoutonFaux = ValAide.Trouver<Image>(boutonFaux);
        Exiger(imgBoutonFaux != null && ReferenceEquals(imgBoutonFaux.Source, faux),
            "Bouton icône géante : source teintée ou absente, attendu le faux bitmap tel quel");
        Exiger(faux.AppelsCopyPixels == 0,
            $"Bouton icône géante : CopyPixels appelé {faux.AppelsCopyPixels} fois, attendu 0 (garde de dimensions avant lecture)");
        ctx.Journal("Bouton : icône 100000x100000 posée non teintée, CopyPixels jamais appelé");

        // Bouton : petite icône monochrome teintée comme avant + cache.
        var bouton = new ButtonCustom { Width = 160, Height = 40, Content = "Test", IconColor = Brushes.Red };
        ctx.Zone.Children.Add(bouton);
        BitmapSource petit = PetitBitmap();
        bouton.Icon = petit;
        await ctx.PomperAsync();
        Image? imgBouton = ValAide.Trouver<Image>(bouton);
        await ctx.PomperAsync();
        ImageSource? teinte1 = imgBouton?.Source;
        Exiger(teinte1 is BitmapSource, "Bouton petite icône : pas de bitmap teinté");
        if (teinte1 is BitmapSource tb1)
        {
            byte[] px = LirePixels(tb1);
            Exiger(px.SequenceEqual(new byte[] { 0, 0, 255, 255, 10, 20, 30, 0 }),
                $"Bouton teinte rouge : pixels [{string.Join(",", px)}], attendu [0,0,255,255, 10,20,30,0] (opaque teinté, transparent intact)");
        }
        bouton.IconColor = Brushes.Blue;
        await ctx.PomperAsync();
        bouton.IconColor = Brushes.Red;
        await ctx.PomperAsync();
        Exiger(ReferenceEquals(imgBouton?.Source, teinte1),
            "Bouton teinte rouge répétée : nouvelle instance, attendu le cache (même instance)");

        // Frontière 4 Mpx : 2000x2000 teinté, 2001x2000 non teinté.
        var limite = BitmapSource.Create(2000, 2000, 96, 96, PixelFormats.Bgra32, null,
            new byte[2000 * 2000 * 4], 2000 * 4);
        limite.Freeze();
        bouton.Icon = limite;
        await ctx.PomperAsync();
        Exiger(imgBouton?.Source is BitmapSource s1 && !ReferenceEquals(s1, limite) && s1.PixelWidth == 2000,
            "Bouton 2000x2000 (4 Mpx) : non teinté, attendu teinté (frontière incluse)");
        var auDela = BitmapSource.Create(2001, 2000, 96, 96, PixelFormats.Bgra32, null,
            new byte[2001 * 2000 * 4], 2001 * 4);
        auDela.Freeze();
        bouton.Icon = auDela;
        await ctx.PomperAsync();
        Exiger(ReferenceEquals(imgBouton?.Source, auDela),
            "Bouton 2001x2000 (> 4 Mpx) : teinté, attendu tel quel (plafond)");

        // TextBox : X géant + couleur -> tel quel, CopyPixels
        // jamais appelé (instance non rendue) ; petit X teinté.
        var tbFaux = new TextBoxCustom { Width = 220, Text = "abc", ClearIcon = faux, ClearIconColor = Brushes.Red };
        tbFaux.ApplyTemplate();
        // Véhicule hors arbre (verdict Samuel 2026-12-08, option 1) :
        // même patron que le scénario TagBox détaché (V59Lot3B) — si le
        // template n'est pas expansé hors arbre, poser le style de thème
        // explicitement pour exercer OnApplyTemplate + callbacks.
        // Lecture du piège 102 : « Template=null, PART_ClearImage=
        // absente, ClearIcon==faux=True, CopyPixels=0 » — la valeur
        // arrive, le template ne s'expanse pas hors arbre (style
        // implicite DefaultStyleKey non résolu sans arbre ; le
        // témoin Bouton, expansé, prouve que l'expansion marche
        // quand le style est résolu). OnApplyTemplate pose la
        // Source (RefreshClearIcon) : sans expansion, _clearImage
        // reste null et la pose n'a jamais lieu. Le patron
        // ci-dessus force l'expansion avant la lecture.
        if (tbFaux.Template == null)
        {
            tbFaux.Style = tbFaux.TryFindResource(typeof(TextBoxCustom)) as Style;
            tbFaux.ApplyTemplate();
        }
        // Lecture du piège 102 intégrée : Template=null nommé
        // hors arbre (style implicite DefaultStyleKey non résolu
        // sans arbre) — le patron ci-dessus expanse le template ;
        // cette ligne le prouve au journal et nomme la partie.
        ctx.Journal($"SEC19 TextBox apres expansion : Template={(tbFaux.Template == null ? "null" : "expanse")}, PART_ClearImage={(ValAide.Partie<Image>(tbFaux, "PART_ClearImage") == null ? "absente" : "presente")}, CopyPixels={faux.AppelsCopyPixels}");
        Exiger(ValAide.Partie<Image>(tbFaux, "PART_ClearImage") != null,
            "TextBox X géant : PART_ClearImage absente après expansion du template (véhicule hors arbre)");
        tbFaux.ClearIconColor = Brushes.Blue;
        tbFaux.ClearIconColor = Brushes.Red;
        Image? imgXFaux = ValAide.Partie<Image>(tbFaux, "PART_ClearImage");
        Exiger(imgXFaux != null && ReferenceEquals(imgXFaux.Source, faux),
            "TextBox X géant : source teintée ou absente, attendu le faux bitmap tel quel");
        Exiger(faux.AppelsCopyPixels == 0,
            $"TextBox X géant : CopyPixels appelé {faux.AppelsCopyPixels} fois, attendu 0 (garde de dimensions avant lecture)");
        var tb = new TextBoxCustom { Width = 220, Text = "abc", ClearIconColor = Brushes.Red };
        ctx.Zone.Children.Add(tb);
        tb.ClearIcon = PetitBitmap();
        await ctx.PomperAsync();
        Image? imgX = ValAide.Partie<Image>(tb, "PART_ClearImage");
        await ctx.PomperAsync();
        Exiger(imgX?.Source is BitmapSource sx && LirePixels(sx).SequenceEqual(new byte[] { 0, 0, 255, 255, 10, 20, 30, 0 }),
            "TextBox X petit : pixels teintés différents de l'attendu");

        // PasswordReveal : œil géant + couleur -> tel quel,
        // CopyPixels jamais appelé (instance non rendue).
        var revealFaux = new PasswordRevealCustom { Width = 220, Password = "secret", HideImage = faux, EyeColor = Brushes.Blue };
        revealFaux.ApplyTemplate();
        // Même véhicule hors arbre que le TextBox ci-dessus (patron
        // TagBox détaché) — piège 102 : « Template=null, images=0,
        // HideImage==faux=True » ; RefreshEyeImage (OnApplyTemplate)
        // pose la Source, sans expansion _eyeImage reste null.
        if (revealFaux.Template == null)
        {
            revealFaux.Style = revealFaux.TryFindResource(typeof(PasswordRevealCustom)) as Style;
            revealFaux.ApplyTemplate();
        }
        ctx.Journal($"SEC19 PasswordReveal apres expansion : Template={(revealFaux.Template == null ? "null" : "expanse")}, images={ValAide.TrouverTous<Image>(revealFaux).Count()}, CopyPixels={faux.AppelsCopyPixels}");
        Exiger(ValAide.TrouverTous<Image>(revealFaux).Any(),
            "PasswordReveal œil géant : aucune image après expansion du template (véhicule hors arbre)");
        revealFaux.EyeColor = Brushes.Red;
        revealFaux.EyeColor = Brushes.Blue;
        bool oeilTelQuel = ValAide.TrouverTous<Image>(revealFaux).Any(i => ReferenceEquals(i.Source, faux));
        Exiger(oeilTelQuel, "PasswordReveal œil géant : aucune image ne montre le faux bitmap tel quel");
        Exiger(faux.AppelsCopyPixels == 0,
            $"PasswordReveal œil géant : CopyPixels appelé {faux.AppelsCopyPixels} fois, attendu 0 (garde de dimensions avant lecture)");
        var reveal = new PasswordRevealCustom { Width = 220, Password = "secret", EyeColor = Brushes.Blue };
        ctx.Zone.Children.Add(reveal);
        reveal.HideImage = PetitBitmap();
        await ctx.PomperAsync();
        bool oeilTeinte = ValAide.TrouverTous<Image>(reveal)
            .Select(i => i.Source as BitmapSource)
            .Any(b => b != null && b.PixelWidth == 2 && LirePixels(b).SequenceEqual(new byte[] { 255, 0, 0, 255, 10, 20, 30, 0 }));
        Exiger(oeilTeinte, "PasswordReveal œil petit : teinte bleue introuvable (pixels [255,0,0,255, 10,20,30,0])");
        ctx.Journal("TextBox et PasswordReveal : géant non teinté, petit teinté comme avant");

        // Porte monochrome RA5.8 (verdict Samuel 2026-12-08 :
        // « les règles ont changé, change-le pour qu'il marche
        // aux règles ») — différentiel formats réels via le X du
        // TextBox. Fixture monochrome (tous les pixels alpha > 0
        // de même RVB) : le résultat une-passe doit égaler
        // l'oracle ancien pipeline, DPI et dimensions compris.
        // Fixture non monochrome : la porte rend la source telle
        // quelle — c'est la preuve de la porte (une icône en
        // couleurs n'est jamais aplatie en silhouette).
        (string Nom, BitmapSource Source, bool Monochrome)[] fixtures =
        {
            ("Bgra32 alpha partiel 4x2", Fixture(4, 2, 96, PixelFormats.Bgra32, new byte[]
            {
                0, 0, 0, 255, 10, 20, 30, 128, 200, 100, 50, 1, 9, 9, 9, 0,
                255, 255, 255, 254, 1, 2, 3, 64, 0, 0, 255, 255, 40, 40, 40, 0,
            }), false),
            ("Rgb24 3x2", Fixture(3, 2, 96, PixelFormats.Rgb24, new byte[]
            {
                255, 0, 0, 0, 255, 0, 0, 0, 255,
                10, 20, 30, 200, 150, 100, 0, 0, 0,
            }), false),
            ("Pbgra32 alpha partiel 3x2", Fixture(3, 2, 96, PixelFormats.Pbgra32, new byte[]
            {
                0, 0, 128, 128, 64, 64, 64, 128, 255, 255, 255, 255,
                10, 20, 30, 0, 1, 1, 1, 64, 0, 0, 0, 255,
            }), false),
            // Monochromes alpha partiel : gardent la couverture
            // alpha partiel des deux formats sur le chemin teinté
            // (les fixtures alpha partiel historiques sont en
            // couleurs, donc côté porte). Pbgra32 : gris 135
            // prémultiplié exact (135 = 45x255/85 = 27x255/51 =
            // 9x255/17) — la déprémultiplication rend 135 sans
            // arrondi, le scan monochrome voit un seul RVB.
            ("Bgra32 monochrome alpha partiel 3x2", Fixture(3, 2, 96, PixelFormats.Bgra32, new byte[]
            {
                30, 60, 90, 255, 30, 60, 90, 128, 30, 60, 90, 1,
                30, 60, 90, 64, 30, 60, 90, 254, 200, 100, 50, 0,
            }), true),
            ("Pbgra32 monochrome alpha partiel 3x2", Fixture(3, 2, 96, PixelFormats.Pbgra32, new byte[]
            {
                135, 135, 135, 255, 45, 45, 45, 85, 27, 27, 27, 51,
                9, 9, 9, 17, 135, 135, 135, 255, 0, 0, 0, 0,
            }), true),
            ("Rgb24 monochrome 3x1", Fixture(3, 1, 96, PixelFormats.Rgb24, new byte[]
            {
                40, 40, 40, 40, 40, 40, 40, 40, 40,
            }), true),
            ("Tout transparent 2x2", Fixture(2, 2, 96, PixelFormats.Bgra32, new byte[]
            {
                10, 20, 30, 0, 200, 100, 50, 0, 1, 2, 3, 0, 255, 255, 255, 0,
            }), true),
            ("1x1 opaque", Fixture(1, 1, 96, PixelFormats.Bgra32, new byte[] { 5, 6, 7, 255 }), true),
            ("1x1 transparent", Fixture(1, 1, 96, PixelFormats.Bgra32, new byte[] { 5, 6, 7, 0 }), true),
            ("Bgra32 DPI 192 2x1", Fixture(2, 1, 192, PixelFormats.Bgra32, new byte[]
            {
                0, 0, 0, 255, 10, 20, 30, 0,
            }), true),
        };
        foreach ((string nom, BitmapSource sourceFixture, bool monochrome) in fixtures)
        {
            tb.ClearIcon = sourceFixture;
            await ctx.PomperAsync();
            if (!monochrome)
            {
                // Porte RA5.8 : la source ressort telle quelle,
                // même instance — la preuve que l'icône en
                // couleurs n'a pas été aplatie en silhouette.
                Exiger(imgX?.Source is BitmapSource porte && ReferenceEquals(porte, sourceFixture),
                    $"Différentiel {nom} : source teintée ou absente, attendu telle quelle (porte monochrome RA5.8)");
            }
            else if (imgX?.Source is BitmapSource obtenu && !ReferenceEquals(obtenu, sourceFixture))
            {
                byte[] attendu = AncienneTeinteAttendue(sourceFixture, Colors.Red);
                byte[] pixelsObtenus = LirePixels(obtenu);
                Exiger(pixelsObtenus.SequenceEqual(attendu),
                    $"Différentiel {nom} : pixels [{string.Join(",", pixelsObtenus)}], " +
                    $"attendu ancien pipeline [{string.Join(",", attendu)}]");
                Exiger(obtenu.Format == PixelFormats.Bgra32
                    && obtenu.PixelWidth == sourceFixture.PixelWidth
                    && obtenu.PixelHeight == sourceFixture.PixelHeight
                    && obtenu.DpiX == sourceFixture.DpiX && obtenu.DpiY == sourceFixture.DpiY,
                    $"Différentiel {nom} : format/dimensions/DPI {obtenu.Format} " +
                    $"{obtenu.PixelWidth}x{obtenu.PixelHeight} @{obtenu.DpiX}x{obtenu.DpiY}, " +
                    $"attendu Bgra32 {sourceFixture.PixelWidth}x{sourceFixture.PixelHeight} " +
                    $"@{sourceFixture.DpiX}x{sourceFixture.DpiY}");
            }
            else
            {
                Exiger(false, $"Différentiel {nom} : source non teintée ou absente, attendu un bitmap teinté");
            }
        }
        ctx.Journal("Différentiel : 7 fixtures monochromes égales à l'ancien pipeline (pixels, format, DPI), 3 fixtures en couleurs telles quelles (porte RA5.8)");

        // Décision 20 — allocations d'une teinte 256x256 non
        // cachée (source fraîche à chaque pose, cache par
        // instance). Pose synchrone : le callback teinte avant
        // le retour de SetValue. Échauffement d'abord (JIT,
        // pool du scan monochrome) ; la mesure exclut la pompe.
        tb.ClearIcon = Source256();
        await ctx.PomperAsync();
        BitmapSource sourceMesuree = Source256();
        long avantAlloc = GC.GetAllocatedBytesForCurrentThread();
        tb.ClearIcon = sourceMesuree;
        long allocations = GC.GetAllocatedBytesForCurrentThread() - avantAlloc;
        const int octets256 = 256 * 256 * 4;
        ctx.Journal($"Teinte 256x256 une passe : {allocations} octets alloués " +
            $"(tampon final {octets256} octets, borne < {2 * octets256})");
        Exiger(imgX?.Source is BitmapSource teinte256 && teinte256.PixelWidth == 256,
            "Teinte 256x256 : bitmap teinté 256 introuvable après la pose mesurée");
        Exiger(allocations < 2L * octets256,
            $"Teinte 256x256 : {allocations} octets alloués, borne < {2L * octets256} (2x le tampon final)");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// SEC-20 — Regex : plafonds d'agrégat
// =====================================================================
public sealed class Sec20RegexPlafonds : ScenarioBase
{
    public override string Id => "SEC-20";
    public override string Groupe => "Sécurité";
    public override string Titre => "Regex : pattern géant refusé, texte géant borné, vide = valide";
    public override string Controle => "TextBoxCustom, PasswordBoxCustom, PasswordRevealCustom";
    public override string Description =>
        "Pattern de 100000 caractères : invalide proprement (Masque invalide / RegexError " +
        "explicite), sans compilation. Pattern de 4096 caractères : fonctionne. Texte de " +
        "1000001 caractères qui matcherait : invalide sans lancer le regex ; 1000000 : " +
        "valide (plafond texte 1M, contrat SEC-15 du 2026-12-04) — TextBox seulement : pour " +
        "les mots de passe, le stockage SecureString plafonne à 65 536 (SEC-36) : 65 536 " +
        "valide, 65 537 et 1 000 000 invalides (pose tronquée, regex jamais lancé sur le " +
        "préfixe), 1 000 001 invalide (longueur brute au-delà de 1M). Champ vide avec masque : " +
        "valide (sémantique documentée, inchangée). " +
        "Pattern catastrophique : toujours borné par le timeout de 100 ms.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(120);

    // Seuil recalibré (mandat lents 2026-12-05, run 507d5b1 :
    // 55 031 ms machine lente ; round 3 Release : 21 943 ms).
    // Le coût n'est pas le regex (borné : > 1M refusé sans
    // regex, catastrophique coupé à 100 ms, pattern géant
    // 1 ms au journal). Dominants nommés : (1) les 9 poses
    // mots de passe géantes (1 000 001 / 1 000 000 / 65 536 /
    // 65 537 / 200 000 sur PasswordBox + PasswordReveal) —
    // chaque pose stocke 65 536 caractères dans un
    // SecureString : le PasswordBox natif boucle
    // SecureString.InsertAt (PasswordTextContainer), qui
    // re-chiffre le tampon DPAPI entier par caractère sous
    // Windows (O(n²), parité native : un PasswordBox WPF
    // pose au même coût) ; notre CreerSecureString passe en
    // une passe depuis ce mandat (constructeur bulk), il
    // reste la pose interne native. (2) les 2 poses TextBox
    // de 1M de caractères : layout complet d'une ligne de
    // 1M de glyphes au PomperAsync (~3,5 s/pose, round 3).
    // Les chronos par bloc ci-dessous nomment la part de
    // chaque famille au prochain run.
    public override long SeuilLentMs => 60000;

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var tb = new TextBoxCustom { Width = 260 };
        ctx.Zone.Children.Add(tb);
        await ctx.PomperAsync();

        long duree = ctx.Chronometrer("Pattern géant", () => tb.InputMask = new string('a', 100000));
        await ctx.PomperAsync();
        TextBlock? erreur = ValAide.Partie<TextBlock>(tb, "PART_ErrorText");
        ctx.Journal($"Pattern 100000 : IsValid={tb.IsValid}, message « {erreur?.Text} » en {duree} ms");
        Exiger(!tb.IsValid, "Pattern géant : IsValid vrai, attendu faux");
        // IsValid séparé du message (rapport v0.1.84) : aucun
        // message imposé, même masque mal formé.
        Exiger(string.IsNullOrEmpty(erreur?.Text),
            $"Pattern géant : message « {erreur?.Text} », attendu aucun message imposé");
        Exiger(duree < 2000, $"Pattern géant : {duree} ms, attendu < 2000 ms (pas de compilation)");

        tb.InputMask = new string('a', 4096);
        tb.Text = new string('a', 4096);
        await ctx.PomperAsync();
        Exiger(tb.IsValid, "Pattern de 4096 caractères : 4096 'a' invalides, attendu valides (frontière)");

        tb.InputMask = "[a-z]+";
        tb.Text = new string('a', 1_000_001);
        await ctx.PomperAsync();
        Exiger(!tb.IsValid, "Texte de 1000001 caractères qui matche : valide, attendu invalide (plafond texte 1M)");
        tb.Text = new string('a', 1_000_000);
        await ctx.PomperAsync();
        Exiger(tb.IsValid, "Texte de 1000000 caractères qui matche : invalide, attendu valide (frontière 1M)");
        tb.Text = string.Empty;
        await ctx.PomperAsync();
        Exiger(tb.IsValid, "Champ vide avec masque : invalide, attendu valide (vide = valide, documenté)");

        tb.InputMask = "(a+)+$";
        long dureeCat = ctx.Chronometrer("Pattern catastrophique", () => tb.Text = new string('a', 26) + "b");
        await ctx.PomperAsync();
        Exiger(!tb.IsValid, "Pattern catastrophique : valide, attendu invalide (timeout 100 ms)");
        Exiger(dureeCat < 3000, $"Pattern catastrophique : {dureeCat} ms, attendu < 3000 ms");

        var pwd = new PasswordBoxCustom { Width = 260 };
        ctx.Zone.Children.Add(pwd);
        await ctx.PomperAsync();
        pwd.CustomRegex = new string('a', 5000);
        await ctx.PomperAsync();
        ctx.Journal($"PasswordBox pattern 5000 : IsValid={pwd.IsValid}, IsRegexValid={pwd.IsRegexValid}, RegexError « {pwd.RegexError} »");
        Exiger(!pwd.IsValid && !pwd.IsRegexValid, "PasswordBox pattern trop long : attendu IsValid et IsRegexValid faux");
        Exiger(pwd.RegexError != null && pwd.RegexError.Contains("4096"),
            $"PasswordBox RegexError « {pwd.RegexError} », attendu une mention du plafond 4096");
        pwd.CustomRegex = "[a-z]+";
        await ctx.ChronometrerAsync("Poses géantes PasswordBox (1000001/1000000/65536/65537)", async () =>
        {
        pwd.Password = new string('a', 1_000_001);
        await ctx.PomperAsync();
        Exiger(!pwd.IsValid && pwd.IsRegexValid,
            "PasswordBox mot de passe de 1000001 caractères : attendu invalide, pattern valide (plafond 1M)");
        // Réaligné round 5 : SEC-20 attendait « 1M valide », écrit
        // avant le plafond SecureString. Le contrat tranché par
        // l'audit (SEC-36) : une pose tronquée (> 65 536) est
        // invalide sans lancer le regex sur le préfixe — IsValid
        // décrit le mot de passe détenu, pas la valeur posée
        // perdue. La frontière valide des mots de passe est
        // donc 65 536 ; 1M reste la borne de longueur brute.
        pwd.Password = new string('a', 1_000_000);
        await ctx.PomperAsync();
        Exiger(!pwd.IsValid && pwd.IsRegexValid,
            "PasswordBox mot de passe de 1000000 caractères : attendu invalide (pose tronquée > 65536, SEC-36)");
        pwd.Password = new string('a', 65536);
        await ctx.PomperAsync();
        Exiger(pwd.IsValid && pwd.IsRegexValid,
            "PasswordBox mot de passe de 65536 caractères : attendu valide (frontière stockage SecureString)");
        pwd.Password = new string('a', 65537);
        await ctx.PomperAsync();
        Exiger(!pwd.IsValid && pwd.IsRegexValid,
            "PasswordBox mot de passe de 65537 caractères : attendu invalide (premier caractère tronqué)");
        pwd.Password = string.Empty;
        await ctx.PomperAsync();
        Exiger(pwd.IsValid, "PasswordBox mot de passe vide : invalide, attendu valide (vide = valide)");
        });

        var reveal = new PasswordRevealCustom { Width = 260 };
        ctx.Zone.Children.Add(reveal);
        await ctx.PomperAsync();
        reveal.CustomRegex = new string('a', 5000);
        await ctx.PomperAsync();
        Exiger(!reveal.IsValid && !reveal.IsRegexValid && reveal.RegexError != null && reveal.RegexError.Contains("4096"),
            $"PasswordReveal pattern trop long : IsValid={reveal.IsValid}, IsRegexValid={reveal.IsRegexValid}, RegexError « {reveal.RegexError} »");
        reveal.CustomRegex = "[a-z]+";
        await ctx.ChronometrerAsync("Poses géantes PasswordReveal (1000001/1000000/65536/65537/200000)", async () =>
        {
        reveal.Password = new string('a', 1_000_001);
        await ctx.PomperAsync();
        Exiger(!reveal.IsValid && reveal.IsRegexValid,
            "PasswordReveal mot de passe de 1000001 caractères : attendu invalide, pattern valide (plafond 1M)");
        reveal.Password = new string('a', 1_000_000);
        await ctx.PomperAsync();
        Exiger(!reveal.IsValid && reveal.IsRegexValid,
            "PasswordReveal mot de passe de 1000000 caractères : attendu invalide (pose tronquée > 65536, SEC-36)");
        reveal.Password = new string('a', 65536);
        await ctx.PomperAsync();
        Exiger(reveal.IsValid && reveal.IsRegexValid,
            "PasswordReveal mot de passe de 65536 caractères : attendu valide (frontière stockage SecureString)");
        reveal.Password = new string('a', 65537);
        await ctx.PomperAsync();
        Exiger(!reveal.IsValid && reveal.IsRegexValid,
            "PasswordReveal mot de passe de 65537 caractères : attendu invalide (premier caractère tronqué)");
        reveal.CustomRegex = null;
        reveal.Password = new string('a', 200000);
        await ctx.PomperAsync();
        Exiger(reveal.Strength == PasswordStrength.Weak,
            $"PasswordReveal force sur 200000 'a' : {reveal.Strength}, attendu Weak (balayage borné, 1 type)");
        reveal.Password = "aA1!aaaaaaaa";
        await ctx.PomperAsync();
        Exiger(reveal.Strength == PasswordStrength.Good,
            $"PasswordReveal force normale : {reveal.Strength}, attendu Good (a dominant pénalisé, lot A SEC-49)");
        });

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}

// =====================================================================
// SEC-21 — NumericUpDown : Format géant plafonné
// =====================================================================
public sealed class Sec21FormatPlafond : ScenarioBase
{
    public override string Id => "SEC-21";
    public override string Groupe => "Sécurité";
    public override string Titre => "NumericUpDown : Format géant plafonné à 256 en coercition";
    public override string Controle => "NumericUpDownCustom";
    public override string Description =>
        "Format de 300 caractères : valeur effective tronquée à 256, affichage égal au " +
        "format tronqué. Format légitime « 0.00 » inchangé. Littéral coupé par la " +
        "troncature (guillemet non fermé) : repli sur le nombre brut (contrat FormatValide " +
        "VAL-03, 2026-12-04 — avant, .NET émettait le littéral tronqué) ; format invalide " +
        "« x » : même repli.";

    public override TimeSpan Timeout => TimeSpan.FromSeconds(60);

    public override async Task ExecuterAsync(ContexteScenario ctx)
    {
        var fautes = new List<string>();
        void Exiger(bool condition, string message) { if (!condition) fautes.Add(message); }

        var num = new NumericUpDownCustom { Width = 220, Value = 1.5 };
        ctx.Zone.Children.Add(num);
        await ctx.PomperAsync();
        TextBox? champ = ValAide.Trouver<TextBox>(num);
        ctx.Verifier(champ != null, "Champ de valeur NumericUpDown introuvable");

        num.Format = new string('0', 300);
        await ctx.PomperAsync();
        string attendu = 1.5.ToString(new string('0', 256), CultureInfo.CurrentCulture);
        ctx.Journal($"Format 300 zéros : Format relu {num.Format?.Length} caractères, champ {champ!.Text.Length} caractères");
        Exiger(num.Format?.Length == 256,
            $"Format géant : relu {num.Format?.Length} caractères, attendu 256 (coercition)");
        Exiger(champ.Text == attendu,
            $"Format géant : champ « {champ.Text[..Math.Min(40, champ.Text.Length)]}... », attendu le format tronqué à 256");

        num.Format = "0.00";
        await ctx.PomperAsync();
        Exiger(champ.Text == 1.5.ToString("0.00", CultureInfo.CurrentCulture),
            $"Format légitime : champ « {champ.Text} », attendu « {1.5.ToString("0.00", CultureInfo.CurrentCulture)} »");

        num.Format = "'" + new string('a', 300);
        await ctx.PomperAsync();
        Exiger(champ.Text == 1.5.ToString(CultureInfo.CurrentCulture),
            $"Littéral coupé : champ « {champ.Text} », attendu le nombre brut (guillemet non fermé -> repli FormatValide, VAL-03)");

        num.Format = "x";
        await ctx.PomperAsync();
        Exiger(champ.Text == 1.5.ToString(CultureInfo.CurrentCulture),
            $"Format invalide « x » : champ « {champ.Text} », attendu le nombre brut (repli v57)");

        num.Format = null;
        await ctx.PomperAsync();
        Exiger(champ.Text == 1.5.ToString(CultureInfo.CurrentCulture),
            $"Format null : champ « {champ.Text} », attendu le nombre brut");

        ctx.Verifier(fautes.Count == 0, string.Join(" | ", fautes));
    }
}
