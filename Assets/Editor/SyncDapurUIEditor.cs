using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menyusun dan menyinkronkan seluruh UI scene Dapur langsung di Edit Mode:
/// KotakAvatarPelanggan, GelembungHint, TimerDapurBar, 4 Rak, 30 tombol bahan beserta labelnya.
/// </summary>
[InitializeOnLoad]
public static class SyncDapurUIEditor
{
    static SyncDapurUIEditor()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Sinkronkan(false);
        };
    }

    [MenuItem("DrinkWho/Sinkronkan UI Dapur")]
    public static void MenuSinkronkan()
    {
        Sinkronkan(true);
    }

    static void Sinkronkan(bool paksa)
    {
        var dapurUI = Object.FindAnyObjectByType<DapurUI>(FindObjectsInactive.Include);
        if (dapurUI == null) return;

        var tombolAda = dapurUI.GetComponentsInChildren<TombolBahan>(true);
        bool sudahLengkap = dapurUI.kotakAvatarPelanggan != null &&
                            dapurUI.timerFill != null &&
                            tombolAda.Length >= 30;
        if (!paksa && sudahLengkap) return;

        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Fonts/ComicNeue-Bold SDF.asset");
        var semuaBahan = AssetDatabase.FindAssets("t:BahanData", new[] { "Assets/Data/Bahan" })
            .Select(g => AssetDatabase.LoadAssetAtPath<BahanData>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(b => b != null)
            .OrderBy(b => b.levelMinimum)
            .ThenBy(b => b.hargaBeli)
            .ThenBy(b => b.id)
            .ToList();

        AturAvatarDanHint(dapurUI, font);
        AturTimerDapur(dapurUI, font);
        AturRakDanTombolBahan(dapurUI, semuaBahan, font);

        EditorUtility.SetDirty(dapurUI);
        if (dapurUI.gameObject.scene.IsValid())
            EditorSceneManager.MarkSceneDirty(dapurUI.gameObject.scene);
    }

    static void AturAvatarDanHint(DapurUI ui, TMP_FontAsset font)
    {
        var tAvatar = CariAnakRekursif(ui.transform, "AvatarPelanggan");
        if (tAvatar == null) return;

        var tGelembung = CariAnakRekursif(ui.transform, "GelembungHint") as RectTransform;
        Transform parent = tGelembung != null ? tGelembung.parent : tAvatar.parent;

        if (tGelembung != null)
        {
            tGelembung.anchorMin = new Vector2(0.5f, 0.5f);
            tGelembung.anchorMax = new Vector2(0.5f, 0.5f);
            tGelembung.pivot = new Vector2(0f, 0.5f);
            tGelembung.anchoredPosition = new Vector2(-588f, 472f);
            tGelembung.sizeDelta = new Vector2(624f, 108f);
        }

        if (ui.teksHintDapur != null)
        {
            var rtHint = ui.teksHintDapur.rectTransform;
            rtHint.anchorMin = Vector2.zero;
            rtHint.anchorMax = Vector2.one;
            rtHint.pivot = new Vector2(0.5f, 0.5f);
            rtHint.offsetMin = new Vector2(26f, 16f);
            rtHint.offsetMax = new Vector2(-26f, -20f);
            ui.teksHintDapur.enableAutoSizing = true;
            ui.teksHintDapur.fontSizeMin = 16f;
            ui.teksHintDapur.fontSizeMax = 24f;
            ui.teksHintDapur.alignment = TextAlignmentOptions.Center;
            ui.teksHintDapur.overflowMode = TextOverflowModes.Truncate;
        }

        var tKotak = parent.Find("KotakAvatarPelanggan");
        GameObject kotakObj = tKotak != null ? tKotak.gameObject : new GameObject("KotakAvatarPelanggan", typeof(RectTransform));
        if (tKotak == null)
        {
            kotakObj.transform.SetParent(parent, false);
            kotakObj.layer = parent.gameObject.layer;
            kotakObj.transform.SetSiblingIndex(tAvatar.GetSiblingIndex());
            var bg = kotakObj.AddComponent<Image>();
            bg.color = new Color32(246, 234, 213, 255);
            bg.raycastTarget = false;
            var ol = kotakObj.AddComponent<Outline>();
            ol.effectColor = new Color32(74, 46, 27, 255);
            ol.effectDistance = new Vector2(4f, -4f);
        }

        var rtKotak = kotakObj.GetComponent<RectTransform>();
        rtKotak.anchorMin = new Vector2(0.5f, 0.5f);
        rtKotak.anchorMax = new Vector2(0.5f, 0.5f);
        rtKotak.pivot = new Vector2(0.5f, 0.5f);
        rtKotak.anchoredPosition = new Vector2(-656f, 460f);
        rtKotak.sizeDelta = new Vector2(112f, 112f);

        if (tAvatar.parent != rtKotak)
            tAvatar.SetParent(rtKotak, false);
        var rtAvatar = tAvatar as RectTransform;
        if (rtAvatar != null)
        {
            rtAvatar.anchorMin = new Vector2(0.5f, 0.5f);
            rtAvatar.anchorMax = new Vector2(0.5f, 0.5f);
            rtAvatar.pivot = new Vector2(0.5f, 0.5f);
            rtAvatar.anchoredPosition = Vector2.zero;
            rtAvatar.sizeDelta = new Vector2(96f, 96f);
        }

        ui.kotakAvatarPelanggan = kotakObj;
        ui.avatarPelanggan = tAvatar.GetComponent<Image>();
    }

    static void AturTimerDapur(DapurUI ui, TMP_FontAsset font)
    {
        var tGelembung = CariAnakRekursif(ui.transform, "GelembungHint");
        Transform parent = tGelembung != null ? tGelembung.parent : ui.transform;

        var existing = parent.Find("TimerDapurBar");
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        var trackObj = new GameObject("TimerDapurBar", typeof(RectTransform));
        trackObj.transform.SetParent(parent, false);
        trackObj.layer = parent.gameObject.layer;

        var rtTrack = trackObj.GetComponent<RectTransform>();
        rtTrack.anchorMin = new Vector2(0.5f, 0.5f);
        rtTrack.anchorMax = new Vector2(0.5f, 0.5f);
        rtTrack.pivot = new Vector2(0.5f, 0.5f);
        rtTrack.anchoredPosition = new Vector2(-276f, 398f);
        rtTrack.sizeDelta = new Vector2(624f, 20f);

        var imgTrack = trackObj.AddComponent<Image>();
        imgTrack.color = new Color32(62, 34, 16, 230);
        imgTrack.raycastTarget = false;

        var fillObj = new GameObject("Fill", typeof(RectTransform));
        fillObj.transform.SetParent(trackObj.transform, false);
        fillObj.layer = trackObj.layer;
        var rtFill = fillObj.GetComponent<RectTransform>();
        rtFill.anchorMin = Vector2.zero;
        rtFill.anchorMax = Vector2.one;
        rtFill.offsetMin = new Vector2(3f, 3f);
        rtFill.offsetMax = new Vector2(-3f, -3f);

        var imgFill = fillObj.AddComponent<Image>();
        imgFill.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        imgFill.type = Image.Type.Filled;
        imgFill.fillMethod = Image.FillMethod.Horizontal;
        imgFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        imgFill.fillAmount = 1f;
        imgFill.color = new Color32(93, 187, 77, 255);
        imgFill.raycastTarget = false;

        var teksObj = new GameObject("TeksTimer", typeof(RectTransform));
        teksObj.transform.SetParent(trackObj.transform, false);
        teksObj.layer = trackObj.layer;
        var rtTeks = teksObj.GetComponent<RectTransform>();
        rtTeks.anchorMin = Vector2.zero;
        rtTeks.anchorMax = Vector2.one;
        rtTeks.offsetMin = new Vector2(8f, 0f);
        rtTeks.offsetMax = new Vector2(-8f, 0f);

        var tmp = teksObj.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = "30d";
        tmp.fontSize = 15f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Right;
        tmp.color = Color.white;
        tmp.outlineWidth = 0.22f;
        tmp.outlineColor = new Color32(42, 22, 10, 255);
        tmp.raycastTarget = false;

        ui.timerFill = imgFill;
        ui.teksTimer = tmp;
    }

    static void AturRakDanTombolBahan(DapurUI ui, List<BahanData> semuaBahan, TMP_FontAsset font)
    {
        int indeksRak = -1;
        indeksRak = Mathf.Max(indeksRak, AturRak(ui.transform, "Rak1", new Vector2(-350f, 268f)));
        indeksRak = Mathf.Max(indeksRak, AturRak(ui.transform, "Rak2", new Vector2(-350f, 166f)));
        indeksRak = Mathf.Max(indeksRak, AturRak(ui.transform, "Rak3", new Vector2(-350f, 64f)));
        indeksRak = Mathf.Max(indeksRak, AturRak(ui.transform, "Rak 4", new Vector2(-350f, -38f)));

        var grid = ui.GetComponentInChildren<GridLayoutGroup>(true);
        if (grid == null) return;

        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 8;
        grid.cellSize = new Vector2(76f, 84f);
        grid.spacing = new Vector2(12f, 18f);
        grid.childAlignment = TextAnchor.UpperLeft;

        var rtGrid = grid.GetComponent<RectTransform>();
        rtGrid.anchorMin = new Vector2(0.5f, 0.5f);
        rtGrid.anchorMax = new Vector2(0.5f, 0.5f);
        rtGrid.pivot = new Vector2(0.5f, 0.5f);
        rtGrid.anchoredPosition = new Vector2(-350f, 160f);
        rtGrid.sizeDelta = new Vector2(692f, 390f);
        if (indeksRak >= 0 && rtGrid.parent == ui.transform && rtGrid.GetSiblingIndex() < indeksRak)
            rtGrid.SetSiblingIndex(indeksRak);

        var adaMap = new Dictionary<BahanData, TombolBahan>();
        var daftarAda = grid.GetComponentsInChildren<TombolBahan>(true);
        foreach (var tb in daftarAda)
        {
            if (tb != null && tb.bahan != null && !adaMap.ContainsKey(tb.bahan))
                adaMap[tb.bahan] = tb;
        }

        if (daftarAda.Length == 0) return;
        var template = daftarAda[0];

        foreach (var b in semuaBahan)
        {
            if (b == null) continue;
            if (!adaMap.TryGetValue(b, out var tb))
            {
                var clone = Object.Instantiate(template.gameObject, grid.transform, false);
                clone.name = "Btn_" + b.id;
                tb = clone.GetComponent<TombolBahan>();
                tb.bahan = b;
                adaMap[b] = tb;
            }
            PastikanLabelPadaTombol(tb, b, font);
            EditorUtility.SetDirty(tb);
        }
    }

    static void PastikanLabelPadaTombol(TombolBahan tb, BahanData bahan, TMP_FontAsset font)
    {
        foreach (var nama in new[] { "LabelStok", "LabelNamaBg", "LabelNama", "LabelDipilih" })
        {
            var lama = tb.transform.Find(nama);
            if (lama != null) Object.DestroyImmediate(lama.gameObject);
        }

        var tStok = BuatLabel("LabelStok", tb.transform, font,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-2f, -2f), new Vector2(46f, 20f),
            14f, TextAlignmentOptions.TopRight, new Color32(255, 245, 220, 255), "10");

        var bgObj = new GameObject("LabelNamaBg", typeof(RectTransform));
        bgObj.transform.SetParent(tb.transform, false);
        bgObj.layer = tb.gameObject.layer;
        var rtBg = bgObj.GetComponent<RectTransform>();
        rtBg.anchorMin = new Vector2(0f, 0f);
        rtBg.anchorMax = new Vector2(1f, 0f);
        rtBg.pivot = new Vector2(0.5f, 0f);
        rtBg.anchoredPosition = new Vector2(0f, -4f);
        rtBg.sizeDelta = new Vector2(6f, 24f);
        var imgBg = bgObj.AddComponent<Image>();
        imgBg.color = new Color32(54, 30, 14, 225);
        imgBg.raycastTarget = false;

        string namaTampil = CultureInfo.CurrentCulture.TextInfo.ToTitleCase(bahan.id.Replace('_', ' '));
        var tNama = BuatLabel("LabelNama", bgObj.transform, font,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(-4f, -2f),
            12f, TextAlignmentOptions.Center, new Color32(255, 248, 228, 255), namaTampil);
        tNama.enableAutoSizing = true;
        tNama.fontSizeMin = 8.5f;
        tNama.fontSizeMax = 12.5f;
        tNama.textWrappingMode = TextWrappingModes.Normal;
        tNama.overflowMode = TextOverflowModes.Truncate;
        tNama.lineSpacing = -8f;

        var tDipilih = BuatLabel("LabelDipilih", tb.transform, font,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(2f, -2f), new Vector2(30f, 18f),
            12f, TextAlignmentOptions.TopLeft, new Color32(130, 245, 115, 255), "OK");
        tDipilih.gameObject.SetActive(false);

        var so = new SerializedObject(tb);
        so.FindProperty("teksStok").objectReferenceValue = tStok;
        so.FindProperty("bgNamaObj").objectReferenceValue = bgObj;
        so.FindProperty("teksNama").objectReferenceValue = tNama;
        so.FindProperty("teksDipilih").objectReferenceValue = tDipilih;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static TMP_Text BuatLabel(string nama, Transform induk, TMP_FontAsset font, Vector2 aMin, Vector2 aMax,
                              Vector2 pivot, Vector2 pos, Vector2 size, float fontSize, TextAlignmentOptions align,
                              Color warna, string isi)
    {
        var go = new GameObject(nama, typeof(RectTransform));
        go.transform.SetParent(induk, false);
        go.layer = induk.gameObject.layer;

        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = aMin;
        rt.anchorMax = aMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        var tmp = go.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = isi;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = align;
        tmp.color = warna;
        tmp.raycastTarget = false;
        tmp.outlineWidth = 0.28f;
        tmp.outlineColor = new Color32(42, 22, 10, 255);
        return tmp;
    }

    static int AturRak(Transform root, string nama, Vector2 pos)
    {
        var t = CariAnakRekursif(root, nama);
        if (t is RectTransform rt)
        {
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(710f, 100f);
            return rt.GetSiblingIndex();
        }
        return -1;
    }

    static Transform CariAnakRekursif(Transform induk, string nama)
    {
        if (induk == null) return null;
        foreach (Transform anak in induk)
        {
            if (anak.name == nama) return anak;
            var hasil = CariAnakRekursif(anak, nama);
            if (hasil != null) return hasil;
        }
        return null;
    }
}
