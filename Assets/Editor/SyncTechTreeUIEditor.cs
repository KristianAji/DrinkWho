using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class SyncTechTreeUIEditor
{
    private const string FolderAsetUI = "Assets/Aset-Game/UI/PenelitianBahan";
    private const string FolderSpriteBahan = "Assets/Aset-Game/Bahan";
    private const string FolderSpriteMinuman = "Assets/Aset-Game/Minuman";
    private const string FolderDataBahan = "Assets/Data/Bahan";
    private const string FolderDataResep = "Assets/Data/Resep";

    static SyncTechTreeUIEditor()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Sinkronkan(false);
        };
    }

    [MenuItem("DrinkWho/Sinkronkan UI Penelitian Bahan")]
    public static void MenuSinkronkan()
    {
        Sinkronkan(true);
    }

    static void Sinkronkan(bool paksaBangun)
    {
        bool adaImportUlang = false;
        adaImportUlang |= PastikanSpriteDiFolder(FolderAsetUI);
        adaImportUlang |= PastikanSpriteDiFolder(FolderSpriteBahan);
        adaImportUlang |= PastikanSpriteDiFolder(FolderSpriteMinuman);

        bool adaDataBaru = PastikanBahanDanResepBaru();

        var bm = Object.FindAnyObjectByType<BahanManager>(FindObjectsInactive.Include);
        if (bm != null)
        {
            SinkronkanBahanManager(bm, paksaBangun || adaDataBaru);
        }

        var gm = Object.FindAnyObjectByType<GameManager>(FindObjectsInactive.Include);
        if (gm != null)
        {
            SinkronkanGameManager(gm, paksaBangun || adaDataBaru);
            SinkronkanBintangHUD(gm, paksaBangun);
        }

        var techTree = Object.FindAnyObjectByType<TechTreeUI>(FindObjectsInactive.Include);
        if (techTree != null)
        {
            SinkronkanTechTree(techTree, paksaBangun || adaDataBaru, adaImportUlang);
        }
    }

    static bool PastikanSpriteDiFolder(string folder)
    {
        if (!Directory.Exists(folder)) return false;
        bool ada = false;
        foreach (string file in Directory.GetFiles(folder, "*.png"))
        {
            string assetPath = file.Replace("\\", "/");
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null && importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
                ada = true;
            }
        }
        return ada;
    }

    static bool PastikanBahanDanResepBaru()
    {
        bool adaPerubahan = false;

        // 10 Bahan Baru (Lv. 35, 40, 45, 50)
        var definisiBahan = new (string id, int lvl, int harga, int hargaRestock)[]
        {
            ("jahe",        35, 11000, 4000),
            ("daun_mint",   35, 10000, 4000),
            ("kayu_manis",  35, 11000, 4000),
            ("chia_seed",   40, 13000, 4500),
            ("air_soda",    40, 12000, 4000),
            ("air_kelapa",  40, 12000, 4000),
            ("oat_milk",    45, 14000, 5000),
            ("cincau",      45, 14000, 5000),
            ("pisang",      50, 13000, 4500),
            ("cheese_foam", 50, 16000, 5500),
        };

        foreach (var d in definisiBahan)
        {
            string path = $"{FolderDataBahan}/Bahan_{d.id}.asset";
            if (AssetDatabase.LoadAssetAtPath<BahanData>(path) != null) continue;

            var asset = ScriptableObject.CreateInstance<BahanData>();
            asset.id = d.id;
            asset.ikon = AssetDatabase.LoadAssetAtPath<Sprite>($"{FolderSpriteBahan}/{d.id}.png");
            asset.levelMinimum = d.lvl;
            asset.hargaBeli = d.harga;
            asset.tersediaDiAwal = false;
            asset.stokAwal = 10;
            asset.stokMaks = 30;
            asset.jumlahPerRestock = 10;
            asset.hargaRestock = d.hargaRestock;

            AssetDatabase.CreateAsset(asset, path);
            adaPerubahan = true;
        }

        if (adaPerubahan) AssetDatabase.SaveAssets();

        // Peta semua BahanData berdasarkan id
        var mapBahan = new Dictionary<string, BahanData>();
        foreach (string guid in AssetDatabase.FindAssets("t:BahanData", new[] { FolderDataBahan }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            var b = AssetDatabase.LoadAssetAtPath<BahanData>(p);
            if (b != null && !string.IsNullOrEmpty(b.id))
                mapBahan[b.id] = b;
        }

        // 12 Resep Baru
        var definisiResep = new (
            string file, string nama, string spriteFile, ResepData.TingkatKesehatan grade,
            string[] bahanIds, string mudah, string sedang, string sulit, string manfaat)[]
        {
            ("Resep_WedangJaheMadu", "Wedang Jahe Madu", "wedang_jahe_madu.png", ResepData.TingkatKesehatan.A,
                new[] { "jahe", "air", "madu" },
                "Aku ingin minuman hangat dari jahe dan madu dengan air panas.",
                "Tenggorokanku kurang nyaman, buatkan yang hangat, pedas alami, dan manisnya pakai madu.",
                "Minuman tradisional tanpa es yang bikin badan hangat dari dalam, manisnya alami bukan gula pasir.",
                "Jahe membantu menghangatkan tubuh dan meredakan mual, sedangkan madu menenangkan tenggorokan."),

            ("Resep_GingerLemonTea", "Ginger Lemon Tea", "ginger_lemon_tea.png", ResepData.TingkatKesehatan.A,
                new[] { "teh", "jahe", "irisan_lemon", "air" },
                "Tolong racikkan teh hangat pakai jahe dan irisan lemon.",
                "Cuaca agak dingin, aku mau teh yang ada rasa pedas hangatnya plus segarnya irisan lemon.",
                "Seduhan hangat tanpa gula—perpaduan daun seduh, rimpang pedas, dan potongan buah kuning asam.",
                "Antioksidan teh, vitamin C lemon, dan gingerol jahe membantu menjaga daya tahan tubuh."),

            ("Resep_MintIcedTea", "Mint Iced Tea", "mint_iced_tea.png", ResepData.TingkatKesehatan.A,
                new[] { "teh", "daun_mint", "es_batu", "air" },
                "Aku pesan es teh tawar dengan tambahan daun mint.",
                "Ingin teh dingin tanpa gula, tapi harus ada aroma sejuk dari daun mint segar.",
                "Minuman dingin bebas kalori, bening kecokelatan dengan sentuhan daun beraroma dingin.",
                "Teh tawar dengan daun mint bebas gula tambahan, kaya antioksidan, dan menyegarkan napas."),

            ("Resep_CinnamonHoneyLatte", "Cinnamon Honey Latte", "cinnamon_honey_latte.png", ResepData.TingkatKesehatan.B,
                new[] { "kopi", "fresh_milk", "kayu_manis", "madu" },
                "Buatkan kopi susu hangat pakai kayu manis dan madu.",
                "Aku mau latte hangat dengan aroma rempah kayu manis dan pemanis madu alami.",
                "Kopi susu hangat beraroma rempah batang cokelat dengan pemanis nektar lebah.",
                "Kayu manis memberi aroma hangat dan membantu menstabilkan gula darah dibanding sirup gula."),

            ("Resep_MangoChiaSmoothie", "Mango Chia Smoothie", "mango_chia_smoothie.png", ResepData.TingkatKesehatan.A,
                new[] { "mangga", "yogurt", "chia_seed", "es_batu" },
                "Buatkan smoothie mangga dingin pakai yogurt dan taburan chia seed.",
                "Aku sedang diet sehat! Mau minuman kental buah kuning manis, yogurt, dan biji kecil kaya serat.",
                "Minuman buah tropis kental dan dingin yang mengenyangkan dengan probiotik serta biji hitam mungil.",
                "Mangga kaya vitamin A & C, yogurt mendukung pencernaan, dan chia seed tinggi serat serta omega-3."),

            ("Resep_MintLemonSquash", "Mint Lemon Squash", "mint_lemon_squash.png", ResepData.TingkatKesehatan.B,
                new[] { "air_soda", "air_lemon", "daun_mint", "es_batu" },
                "Buatkan minuman bersoda dingin dengan perasan lemon, daun mint, dan es.",
                "Hari ini panas sekali! Aku mau yang berbuih segar, asam jeruk kuning, dan sensasi dingin daun mint.",
                "Minuman bergelembung dingin dengan aroma sejuk dedaunan hijau dan rasa asam menyegarkan.",
                "Daun mint dan lemon memberi vitamin C & kesegaran, namun minuman bersoda sebaiknya diminum secukupnya."),

            ("Resep_OrangeBerrySoda", "Orange Berry Soda", "orange_berry_soda.png", ResepData.TingkatKesehatan.C,
                new[] { "air_soda", "jus_jeruk", "strawberry", "es_batu" },
                "Aku mau minuman soda dingin rasa jus jeruk campur stroberi.",
                "Pengen yang berdesis segar dengan rasa buah sitrus oranye dan buah merah beri pakai es.",
                "Minuman berkarbonasi warna cerah gabungan dua buah segar: satu sitrus oranye dan satu beri merah.",
                "Mengandung vitamin C dari jeruk dan stroberi, tetapi minuman berkarbonasi sebaiknya tidak terlalu sering."),

            ("Resep_CoconutLemonRefresh", "Coconut Lemon Refresh", "coconut_lemon_refresh.png", ResepData.TingkatKesehatan.A,
                new[] { "air_kelapa", "air_lemon", "es_batu" },
                "Tolong buatkan es air kelapa campur perasan lemon.",
                "Aku butuh pelepas dahaga alami yang kaya elektrolit dari kelapa muda dengan sedikit asam lemon.",
                "Pelepas dahaga isotonik alami berwarna bening dari buah tropis pantai dengan sedikit perasan sitrus.",
                "Air kelapa mengandung elektrolit alami yang sangat baik untuk rehidrasi cepat tanpa gula tambahan."),

            ("Resep_OatMatchaLatte", "Oat Matcha Latte", "oat_matcha_latte.png", ResepData.TingkatKesehatan.A,
                new[] { "matcha", "oat_milk", "madu" },
                "Racikkan matcha latte pakai susu oat dan madu.",
                "Aku alergi susu sapi! Buatkan teh hijau bubuk pakai susu nabati gandum dan madu.",
                "Minuman teh hijau bubuk bebas susu sapi, lembut dengan susu gandum dan sedikit madu.",
                "Susu oat bebas laktosa dan kaya serat beta-glukan, berpadu dengan antioksidan tinggi dari matcha."),

            ("Resep_CincauArenMilk", "Cincau Aren Milk", "cincau_aren_milk.png", ResepData.TingkatKesehatan.C,
                new[] { "fresh_milk", "gula_aren", "cincau", "es_batu" },
                "Pesankan susu segar dingin dengan gula aren dan topping cincau.",
                "Aku mau susu dingin pakai pemanis tradisional cokelat, tapi toppingnya pakai jeli hitam kenyal.",
                "Minuman susu dingin lokal bernuansa karamel tradisional dengan potongan jeli herbal hitam.",
                "Cincau mengandung serat alami yang baik untuk pencernaan dan lebih ringan dibanding boba tinggi pati."),

            ("Resep_BananaChocoOat", "Banana Choco Oat", "banana_choco_oat.png", ResepData.TingkatKesehatan.B,
                new[] { "pisang", "coklat", "oat_milk", "es_batu" },
                "Buatkan minuman dingin rasa pisang coklat pakai susu oat dan es.",
                "Aku belum sarapan! Tolong buatkan campuran buah kuning manis, kakao, dan susu gandum dingin.",
                "Sarapan dalam gelas: buah kuning lembut berpadu kakao dan susu nabati gandum yang dingin.",
                "Pisang kaya kalium untuk energi, dipadukan dengan serat susu oat dan antioksidan kakao."),

            ("Resep_CheeseBerryTea", "Cheese Berry Tea", "cheese_berry_tea.png", ResepData.TingkatKesehatan.D,
                new[] { "teh", "strawberry", "cheese_foam", "gula", "es_batu" },
                "Aku mau es teh stroberi manis dengan topping cheese foam.",
                "Buatkan es teh rasa beri merah pakai gula dan lapisan krim keju gurih di atasnya.",
                "Es teh buah merah manis dengan lapisan busa keju gurih-asin tebal di bagian atas.",
                "Cheese foam tinggi lemak jenuh dan garam; nikmati sesekali saja agar kesehatan tetap terjaga."),
        };

        foreach (var r in definisiResep)
        {
            string path = $"{FolderDataResep}/{r.file}.asset";
            if (AssetDatabase.LoadAssetAtPath<ResepData>(path) != null) continue;

            var resep = ScriptableObject.CreateInstance<ResepData>();
            resep.namaMinuman = r.nama;
            resep.gambarMinuman = AssetDatabase.LoadAssetAtPath<Sprite>($"{FolderSpriteMinuman}/{r.spriteFile}");
            resep.gradeKesehatan = r.grade;
            resep.bahanWajib = new List<BahanData>();
            foreach (string id in r.bahanIds)
            {
                if (mapBahan.TryGetValue(id, out var b))
                    resep.bahanWajib.Add(b);
            }
            resep.hintMudah = r.mudah;
            resep.hintSedang = r.sedang;
            resep.hintSulit = r.sulit;
            resep.manfaatKesehatan = r.manfaat;

            AssetDatabase.CreateAsset(resep, path);
            adaPerubahan = true;
        }

        if (adaPerubahan) AssetDatabase.SaveAssets();
        return adaPerubahan;
    }

    static void SinkronkanBahanManager(BahanManager bm, bool paksa)
    {
        var semua = AssetDatabase.FindAssets("t:BahanData", new[] { FolderDataBahan })
            .Select(g => AssetDatabase.LoadAssetAtPath<BahanData>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(b => b != null)
            .OrderBy(b => b.levelMinimum)
            .ThenBy(b => b.hargaBeli)
            .ThenBy(b => b.id)
            .ToList();

        if (!paksa && bm.semuaBahan != null && bm.semuaBahan.Count == semua.Count) return;

        bm.semuaBahan = semua;
        EditorUtility.SetDirty(bm);
        if (!Application.isPlaying && bm.gameObject.scene.IsValid())
            EditorSceneManager.MarkSceneDirty(bm.gameObject.scene);
    }

    static void SinkronkanGameManager(GameManager gm, bool paksa)
    {
        var semua = AssetDatabase.FindAssets("t:ResepData", new[] { FolderDataResep })
            .Select(g => AssetDatabase.LoadAssetAtPath<ResepData>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(r => r != null)
            .OrderBy(r => r.namaMinuman)
            .ToList();

        if (!paksa && gm.semuaResep != null && gm.semuaResep.Count == semua.Count) return;

        gm.semuaResep = semua;
        EditorUtility.SetDirty(gm);
        if (!Application.isPlaying && gm.gameObject.scene.IsValid())
            EditorSceneManager.MarkSceneDirty(gm.gameObject.scene);
    }

    static void SinkronkanBintangHUD(GameManager gm, bool paksa)
    {
        bool perlu = paksa || gm.spriteBintangPenuh == null || gm.spriteBintangKosong == null ||
                     gm.ikonBintangToko == null || gm.ikonBintangToko.Length < 5;
        if (!perlu) return;

        if (gm.spriteBintangPenuh == null)
            gm.spriteBintangPenuh = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset-Game/UI/bintang_penuh.png");
        if (gm.spriteBintangKosong == null)
            gm.spriteBintangKosong = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Aset-Game/UI/bintang_kosong.png");

        gm.UpdateBintangToko();
        EditorUtility.SetDirty(gm);
        if (!Application.isPlaying && gm.gameObject.scene.IsValid())
            EditorSceneManager.MarkSceneDirty(gm.gameObject.scene);
    }

    static void SinkronkanTechTree(TechTreeUI techTree, bool paksaBangun, bool adaImportUlang)
    {
        var fontBersih = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Fonts/ComicNeue-Bold SDF.asset");
        bool fontSalah = techTree.fontUI == null ||
                         AssetDatabase.GetAssetPath(techTree.fontUI).Contains("Aset-Game/Fonts");

        var existingFrame = techTree.panelTechTree != null
            ? techTree.panelTechTree.transform.Find("FramePenelitianBahan")
            : null;
        var expTeksDiInfoBar = existingFrame != null
            ? existingFrame.Find("PanelKrem/InfoBar/TeksExp")
            : null;
        var gridContent = existingFrame != null
            ? existingFrame.Find("PanelKrem/AreaGrid/Viewport/Content")
            : null;
        int jumlahKartuSekarang = gridContent != null ? gridContent.childCount : 0;
        var bm = Object.FindAnyObjectByType<BahanManager>(FindObjectsInactive.Include);
        int targetJumlah = bm != null && bm.semuaBahan != null ? bm.semuaBahan.Count : 20;

        bool belumDiperbarui = existingFrame == null || expTeksDiInfoBar == null || jumlahKartuSekarang != targetJumlah;

        bool perluSet = paksaBangun || adaImportUlang || fontSalah || belumDiperbarui ||
                        techTree.spriteFrameKayu == null || techTree.spriteKartuTerkunci == null;
        if (!perluSet) return;

        techTree.gunakanTampilanReferensi = true;
        techTree.spriteFrameKayu = LoadSprite("frame_kayu.png");
        techTree.spritePanelKrem = LoadSprite("panel_krem.png");
        techTree.spriteTombolTutup = LoadSprite("btn_tutup_merah.png");
        techTree.spriteInfoBarBg = LoadSprite("info_bar_bg.png");
        techTree.spritePillUang = LoadSprite("pill_uang_ref.png");
        techTree.spriteBarTrack = LoadSprite("exp_track.png");
        techTree.spriteBarFill = LoadSprite("exp_fill.png");
        techTree.spriteGembok = LoadSprite("gembok_ref.png");
        techTree.spriteKartu = LoadSprite("kartu_terbuka.png");
        techTree.spriteKartuTerkunci = LoadSprite("kartu_terkunci.png");
        techTree.spriteAreaGrid = LoadSprite("area_grid_ref.png");
        techTree.spriteTabHijau = LoadSprite("tab_nonaktif.png");
        techTree.spriteTabCoklat = LoadSprite("tab_aktif.png");

        if (fontBersih != null)
            techTree.fontUI = fontBersih;
        else if (techTree.fontUI == null)
            techTree.fontUI = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Aset-Game/Fonts/ComicNeue-Bold SDF.asset");

        techTree.BangunUlangUIReferensi();

        EditorUtility.SetDirty(techTree);
        if (!Application.isPlaying && techTree.gameObject.scene.IsValid())
            EditorSceneManager.MarkSceneDirty(techTree.gameObject.scene);
    }

    static Sprite LoadSprite(string fileName)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>($"{FolderAsetUI}/{fileName}");
    }
}
