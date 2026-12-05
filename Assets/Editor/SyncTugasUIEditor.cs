using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menyusun dan menghubungkan UI Tugas Harian & Mingguan langsung di scene Kasir (PanelTugasHUD + PanelMisiModal)
/// agar tampil rapi di Editor tanpa menaruh kode pembuat UI di skrip runtime.
/// </summary>
[InitializeOnLoad]
public static class SyncTugasUIEditor
{
    static readonly Color32 WarnaKrem = new Color32(251, 240, 217, 245);
    static readonly Color32 WarnaKremBaris = new Color32(244, 228, 198, 255);
    static readonly Color32 WarnaCoklatTua = new Color32(74, 46, 27, 255);
    static readonly Color32 WarnaHeaderKayu = new Color32(94, 55, 30, 255);
    static readonly Color32 WarnaTeksTua = new Color32(58, 34, 18, 255);
    static readonly Color32 WarnaTeksSedang = new Color32(105, 68, 42, 255);
    static readonly Color32 WarnaHijauKlaim = new Color32(76, 166, 76, 255);
    static readonly Color32 WarnaTabAktif = new Color32(224, 138, 46, 255);
    static readonly Color32 WarnaTabNonaktif = new Color32(126, 82, 52, 255);
    static readonly Color32 WarnaBarTrack = new Color32(214, 194, 164, 255);
    static readonly Color32 WarnaBarProgres = new Color32(226, 152, 54, 255);

    static SyncTugasUIEditor()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Sinkronkan(false);
        };
    }

    [MenuItem("DrinkWho/Sinkronkan UI Tugas")]
    public static void MenuSinkronkan()
    {
        Sinkronkan(true);
    }

    static void Sinkronkan(bool paksaBangun)
    {
        var gm = Object.FindAnyObjectByType<GameManager>(FindObjectsInactive.Include);
        if (gm == null) return;

        var tm = gm.GetComponent<TugasManager>() ?? Undo.AddComponent<TugasManager>(gm.gameObject);
        var ui = gm.GetComponent<TugasUI>() ?? Undo.AddComponent<TugasUI>(gm.gameObject);

        bool sudahLengkap = ui.panelHud != null && ui.panelModal != null &&
                            ui.barisHud != null && ui.barisHud.Length == 3 &&
                            ui.kartuModal != null && ui.kartuModal.Length == 3;
        if (!paksaBangun && sudahLengkap) return;

        var hud = GameObject.Find("HUD");
        var canvasObj = GameObject.Find("Canvas");
        if (hud == null && canvasObj == null) return;

        Transform parentHud = hud != null ? hud.transform : canvasObj.transform;
        Transform parentModal = canvasObj != null ? canvasObj.transform : parentHud;
        var fontRef = CariFont(gm);

        BangunPanelHudKiri(ui, parentHud, fontRef);
        BangunModalDetail(ui, parentModal, fontRef);

        EditorUtility.SetDirty(tm);
        EditorUtility.SetDirty(ui);
        if (gm.gameObject.scene.IsValid())
            EditorSceneManager.MarkSceneDirty(gm.gameObject.scene);
    }

    static TMP_FontAsset CariFont(GameManager gm)
    {
        if (gm != null && gm.teksHari != null && gm.teksHari.font != null)
            return gm.teksHari.font;
        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Fonts/ComicNeue-Bold SDF.asset");
    }

    static void BangunPanelHudKiri(TugasUI ui, Transform parent, TMP_FontAsset font)
    {
        var lama = parent.Find("PanelTugasHUD");
        if (lama != null) Object.DestroyImmediate(lama.gameObject);

        var panelHud = BuatObjek("PanelTugasHUD", parent);
        var rtPanel = panelHud.GetComponent<RectTransform>();
        rtPanel.anchorMin = new Vector2(0f, 1f);
        rtPanel.anchorMax = new Vector2(0f, 1f);
        rtPanel.pivot = new Vector2(0f, 1f);
        rtPanel.anchoredPosition = new Vector2(32f, -378f);
        rtPanel.sizeDelta = new Vector2(336f, 266f);

        panelHud.AddComponent<Image>().color = WarnaKrem;
        var olPanel = panelHud.AddComponent<Outline>();
        olPanel.effectColor = WarnaCoklatTua;
        olPanel.effectDistance = new Vector2(3f, -3f);

        var hdr = BuatObjek("Header", panelHud.transform);
        var rtHdr = hdr.GetComponent<RectTransform>();
        rtHdr.anchorMin = new Vector2(0f, 1f);
        rtHdr.anchorMax = new Vector2(1f, 1f);
        rtHdr.pivot = new Vector2(0.5f, 1f);
        rtHdr.anchoredPosition = Vector2.zero;
        rtHdr.sizeDelta = new Vector2(0f, 38f);
        hdr.AddComponent<Image>().color = WarnaHeaderKayu;

        var lblJudul = BuatTeks("Judul", hdr.transform, font, "TUGAS", 16f, TextAlignmentOptions.Left, Color.white);
        SetAnchorRect(lblJudul.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f),
            new Vector2(10f, 0f), new Vector2(68f, 0f));

        var badgeObj = BuatObjek("BadgeKlaim", hdr.transform);
        SetAnchorRect(badgeObj.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(0.5f, 0.5f), new Vector2(92f, 0f), new Vector2(20f, 20f));
        badgeObj.AddComponent<Image>().color = new Color32(222, 68, 52, 255);
        var teksBadge = BuatTeks("Angka", badgeObj.transform, font, "1", 12f, TextAlignmentOptions.Center, Color.white);
        SetStretch(teksBadge.rectTransform, 0f, 0f);
        badgeObj.SetActive(false);

        Image bgHar, bgMgg, imgDet;
        TMP_Text tHar, tMgg, tDet;
        var bHar = BuatTombolMini("TabHarian", hdr.transform, font, "Harian",
            new Vector2(1f, 0.5f), new Vector2(-156f, 0f), new Vector2(62f, 26f),
            WarnaTabAktif, Color.white, 12f, out bgHar, out tHar);
        tHar.enableAutoSizing = true; tHar.fontSizeMin = 9.5f; tHar.fontSizeMax = 12f;

        var bMgg = BuatTombolMini("TabMingguan", hdr.transform, font, "Minggu",
            new Vector2(1f, 0.5f), new Vector2(-90f, 0f), new Vector2(62f, 26f),
            WarnaTabNonaktif, Color.white, 12f, out bgMgg, out tMgg);
        tMgg.enableAutoSizing = true; tMgg.fontSizeMin = 9.5f; tMgg.fontSizeMax = 12f;

        var bDet = BuatTombolMini("BtnDetail", hdr.transform, font, "Detail",
            new Vector2(1f, 0.5f), new Vector2(-30f, 0f), new Vector2(52f, 26f),
            new Color32(62, 148, 86, 255), Color.white, 12f, out imgDet, out tDet);

        ui.panelHud = panelHud;
        ui.bgTabHudHarian = bgHar;
        ui.bgTabHudMingguan = bgMgg;
        ui.teksTabHudHarian = tHar;
        ui.teksTabHudMingguan = tMgg;
        ui.btnTabHudHarian = bHar;
        ui.btnTabHudMingguan = bMgg;
        ui.btnBukaModal = bDet;
        ui.badgeHudObj = badgeObj;
        ui.teksBadgeHud = teksBadge;

        ui.barisHud = new TugasUI.BarisTugasUI[3];
        for (int i = 0; i < 3; i++)
        {
            var rowObj = BuatObjek("BarisTugas_" + (i + 1), panelHud.transform);
            var rtRow = rowObj.GetComponent<RectTransform>();
            rtRow.anchorMin = new Vector2(0f, 1f);
            rtRow.anchorMax = new Vector2(1f, 1f);
            rtRow.pivot = new Vector2(0.5f, 1f);
            rtRow.anchoredPosition = new Vector2(0f, -46f - i * 72f);
            rtRow.sizeDelta = new Vector2(-16f, 66f);

            var imgRow = rowObj.AddComponent<Image>();
            imgRow.color = WarnaKremBaris;
            var olRow = rowObj.AddComponent<Outline>();
            olRow.effectColor = new Color32(150, 114, 80, 180);
            olRow.effectDistance = new Vector2(1.5f, -1.5f);

            var tJudul = BuatTeks("Judul", rowObj.transform, font, "Tugas", 14.5f, TextAlignmentOptions.Left, WarnaTeksTua);
            SetAnchorRect(tJudul.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(8f, -5f), new Vector2(-84f, 24f));
            tJudul.enableAutoSizing = true; tJudul.fontSizeMin = 11f; tJudul.fontSizeMax = 15f;
            tJudul.overflowMode = TextOverflowModes.Truncate;

            var tProg = BuatTeks("Progres", rowObj.transform, font, "0/2", 13f, TextAlignmentOptions.Right, WarnaTeksSedang);
            SetAnchorRect(tProg.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-8f, -5f), new Vector2(64f, 24f));

            var track = BuatObjek("Track", rowObj.transform);
            SetAnchorRect(track.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f),
                new Vector2(8f, 12f), new Vector2(-96f, 12f));
            track.AddComponent<Image>().color = WarnaBarTrack;

            var fillObj = BuatObjek("Fill", track.transform);
            SetStretch(fillObj.GetComponent<RectTransform>(), 1.5f, 1.5f);
            var imgFill = fillObj.AddComponent<Image>();
            imgFill.sprite = SpritePutih();
            imgFill.type = Image.Type.Filled;
            imgFill.fillMethod = Image.FillMethod.Horizontal;
            imgFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            imgFill.color = WarnaBarProgres;
            imgFill.raycastTarget = false;

            var tHadiah = BuatTeks("Hadiah", rowObj.transform, font, "+Rp 4rb", 12f, TextAlignmentOptions.Right, new Color32(138, 86, 36, 255));
            SetAnchorRect(tHadiah.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-8f, 7f), new Vector2(74f, 22f));

            Image imgKlaim;
            TMP_Text tKlaim;
            var bKlaim = BuatTombolMini("BtnKlaim", rowObj.transform, font, "Klaim",
                new Vector2(1f, 0f), new Vector2(-43f, 19f), new Vector2(70f, 26f),
                WarnaHijauKlaim, Color.white, 12.5f, out imgKlaim, out tKlaim);
            bKlaim.gameObject.SetActive(false);

            ui.barisHud[i] = new TugasUI.BarisTugasUI
            {
                root = rowObj,
                latar = imgRow,
                judul = tJudul,
                progresTeks = tProg,
                barFill = imgFill,
                btnKlaim = bKlaim,
                imgBtnKlaim = imgKlaim,
                teksBtnKlaim = tKlaim,
                teksHadiah = tHadiah
            };
        }
    }

    static void BangunModalDetail(TugasUI ui, Transform parent, TMP_FontAsset font)
    {
        var lama = parent.Find("PanelMisiModal");
        if (lama != null) Object.DestroyImmediate(lama.gameObject);

        var panelModal = BuatObjek("PanelMisiModal", parent);
        SetStretch(panelModal.GetComponent<RectTransform>(), 0f, 0f);

        var c = panelModal.AddComponent<Canvas>();
        c.overrideSorting = true;
        c.sortingOrder = 45;
        panelModal.AddComponent<GraphicRaycaster>();

        var backdrop = panelModal.AddComponent<Image>();
        backdrop.color = new Color32(24, 14, 7, 172);
        backdrop.raycastTarget = true;

        var box = BuatObjek("KotakMisi", panelModal.transform);
        SetAnchorRect(box.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 570f));
        box.AddComponent<Image>().color = WarnaKrem;
        var olBox = box.AddComponent<Outline>();
        olBox.effectColor = WarnaCoklatTua;
        olBox.effectDistance = new Vector2(5f, -5f);

        var hdr = BuatObjek("Header", box.transform);
        SetAnchorRect(hdr.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 76f));
        hdr.AddComponent<Image>().color = WarnaHeaderKayu;

        var tJudul = BuatTeks("Judul", hdr.transform, font, "PAPAN TUGAS KEDAI", 30f, TextAlignmentOptions.Left, Color.white);
        SetAnchorRect(tJudul.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
            new Vector2(26f, -8f), new Vector2(-100f, 38f));

        var tSub = BuatTeks("Subjudul", hdr.transform, font, "Hari 1   •   Minggu ke-1", 17f, TextAlignmentOptions.Left, new Color32(255, 232, 186, 255));
        SetAnchorRect(tSub.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f),
            new Vector2(26f, 8f), new Vector2(-100f, 24f));

        Image imgTutup, bgHar, bgMgg;
        TMP_Text tTutup, tHar, tMgg;
        var btnTutup = BuatTombolMini("BtnTutup", hdr.transform, font, "X",
            new Vector2(1f, 0.5f), new Vector2(-38f, 0f), new Vector2(46f, 46f),
            new Color32(200, 75, 49, 255), Color.white, 24f, out imgTutup, out tTutup);

        var bHar = BuatTombolMini("TabModalHarian", box.transform, font, "TUGAS HARIAN",
            new Vector2(0.5f, 1f), new Vector2(-145f, -112f), new Vector2(260f, 46f),
            WarnaTabAktif, Color.white, 19f, out bgHar, out tHar);

        var bMgg = BuatTombolMini("TabModalMingguan", box.transform, font, "TUGAS MINGGUAN",
            new Vector2(0.5f, 1f), new Vector2(145f, -112f), new Vector2(260f, 46f),
            WarnaTabNonaktif, Color.white, 19f, out bgMgg, out tMgg);

        ui.panelModal = panelModal;
        ui.teksSubjudulModal = tSub;
        ui.bgTabModalHarian = bgHar;
        ui.bgTabModalMingguan = bgMgg;
        ui.teksTabModalHarian = tHar;
        ui.teksTabModalMingguan = tMgg;
        ui.btnTabModalHarian = bHar;
        ui.btnTabModalMingguan = bMgg;
        ui.btnTutupModal = btnTutup;

        ui.kartuModal = new TugasUI.KartuTugasUI[3];
        for (int i = 0; i < 3; i++)
        {
            var card = BuatObjek("KartuTugas_" + (i + 1), box.transform);
            SetAnchorRect(card.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -154f - i * 130f), new Vector2(792f, 116f));
            var imgCard = card.AddComponent<Image>();
            imgCard.color = WarnaKremBaris;
            var olCard = card.AddComponent<Outline>();
            olCard.effectColor = new Color32(150, 114, 80, 210);
            olCard.effectDistance = new Vector2(2f, -2f);

            var kJudul = BuatTeks("Judul", card.transform, font, "Judul Tugas", 23f, TextAlignmentOptions.Left, WarnaTeksTua);
            SetAnchorRect(kJudul.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -8f), new Vector2(-220f, 32f));

            var kDesk = BuatTeks("Deskripsi", card.transform, font, "Deskripsi tugas...", 17f, TextAlignmentOptions.Left, WarnaTeksSedang);
            SetAnchorRect(kDesk.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(18f, -40f), new Vector2(-220f, 26f));
            kDesk.fontStyle = FontStyles.Normal;
            kDesk.enableAutoSizing = true; kDesk.fontSizeMin = 13f; kDesk.fontSizeMax = 17f;

            var track = BuatObjek("Track", card.transform);
            SetAnchorRect(track.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(18f, 16f), new Vector2(230f, 18f));
            track.AddComponent<Image>().color = WarnaBarTrack;

            var fillObj = BuatObjek("Fill", track.transform);
            SetStretch(fillObj.GetComponent<RectTransform>(), 2f, 2f);
            var imgFill = fillObj.AddComponent<Image>();
            imgFill.sprite = SpritePutih();
            imgFill.type = Image.Type.Filled;
            imgFill.fillMethod = Image.FillMethod.Horizontal;
            imgFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            imgFill.color = WarnaBarProgres;
            imgFill.raycastTarget = false;

            var kProg = BuatTeks("ProgresTeks", card.transform, font, "0 / 2", 16f, TextAlignmentOptions.Left, WarnaTeksTua);
            SetAnchorRect(kProg.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(258f, 13f), new Vector2(76f, 24f));

            var kHadiah = BuatTeks("Hadiah", card.transform, font, "Hadiah: +Rp 4.000", 16f, TextAlignmentOptions.Left, new Color32(138, 86, 36, 255));
            SetAnchorRect(kHadiah.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f),
                new Vector2(336f, 13f), new Vector2(-536f, 24f));
            kHadiah.enableAutoSizing = true; kHadiah.fontSizeMin = 12f; kHadiah.fontSizeMax = 16f;

            Image imgBtn;
            TMP_Text tBtn;
            var bKlaim = BuatTombolMini("BtnKlaimModal", card.transform, font, "BELUM SELESAI",
                new Vector2(1f, 0.5f), new Vector2(-98f, 0f), new Vector2(160f, 52f),
                new Color32(168, 148, 126, 255), Color.white, 18f, out imgBtn, out tBtn);

            ui.kartuModal[i] = new TugasUI.KartuTugasUI
            {
                root = card,
                latar = imgCard,
                judul = kJudul,
                deskripsi = kDesk,
                hadiah = kHadiah,
                progresTeks = kProg,
                barFill = imgFill,
                btnKlaim = bKlaim,
                imgBtnKlaim = imgBtn,
                teksBtnKlaim = tBtn
            };
        }

        panelModal.SetActive(false);
    }

    static GameObject BuatObjek(string nama, Transform induk)
    {
        var go = new GameObject(nama, typeof(RectTransform));
        go.transform.SetParent(induk, false);
        go.layer = induk.gameObject.layer;
        return go;
    }

    static TMP_Text BuatTeks(string nama, Transform induk, TMP_FontAsset font, string teks, float size, TextAlignmentOptions align, Color warna)
    {
        var go = BuatObjek(nama, induk);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = teks;
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = align;
        tmp.color = warna;
        tmp.raycastTarget = false;
        return tmp;
    }

    static Button BuatTombolMini(string nama, Transform induk, TMP_FontAsset font, string label, Vector2 anchor, Vector2 pos, Vector2 size,
                                 Color warnaBg, Color warnaTeks, float fontSize, out Image imgOut, out TMP_Text teksOut)
    {
        var go = BuatObjek(nama, induk);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        imgOut = go.AddComponent<Image>();
        imgOut.color = warnaBg;

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = imgOut;

        teksOut = BuatTeks("Teks", go.transform, font, label, fontSize, TextAlignmentOptions.Center, warnaTeks);
        SetStretch(teksOut.rectTransform, 2f, 2f);
        return btn;
    }

    static void SetAnchorRect(RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 piv, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.pivot = piv;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
    }

    static void SetStretch(RectTransform rt, float padX, float padY)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(padX, padY);
        rt.offsetMax = new Vector2(-padX, -padY);
    }

    static Sprite SpritePutih() => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
}
