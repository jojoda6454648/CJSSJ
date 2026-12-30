using System.IO;
using TinySwod.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TinySwod.UI
{
    /// <summary>
    /// 基于项目内 Layer Lab「GUI Pro-MinimalGame / Theme_Light」素材统一优化游戏 UI。
    /// 菜单：Tools > TinySwod > 界面 > 一键优化全部 UI
    /// 重复执行为幂等操作：只更新既有对象外观，不破坏 WorldMapController 等组件的引用。
    /// </summary>
    public static class LayerLabUISetup
    {
        const string KitRoot = "Assets/Layer Lab/GUI Pro-MinimalGame/";
        const string LoginScenePath = "Assets/Scenes/LoginScene.unity";
        const string MainScenePath = "Assets/Scenes/MainScene.unity";
        const string IslandNodePrefabPath = "Assets/TinySwod/Prefabs/UI/IslandNode_LayerLab.prefab";

        // 与 Layer Lab Theme_Light + 海洋主题统一的调色板
        static readonly Color DeepSea = new Color(0.035f, 0.175f, 0.255f, 1f);
        static readonly Color Navy = new Color(0.075f, 0.235f, 0.325f, 1f);
        static readonly Color Ocean = new Color(0.235f, 0.690f, 0.800f, 1f);
        static readonly Color Sky = new Color(0.540f, 0.850f, 0.960f, 1f);
        static readonly Color Cream = new Color(1.000f, 0.970f, 0.900f, 1f);
        static readonly Color Gold = new Color(1.000f, 0.780f, 0.235f, 1f);
        static readonly Color Coral = new Color(1.000f, 0.435f, 0.365f, 1f);
        static readonly Color Mint = new Color(0.400f, 0.840f, 0.660f, 1f);
        static readonly Color Ink = new Color(0.090f, 0.155f, 0.205f, 1f);
        static readonly Color GoldSoft = new Color(1.000f, 0.850f, 0.540f, 1f);
        static readonly Color SkySoft = new Color(0.660f, 0.900f, 0.960f, 1f);
        static readonly Color Muted = new Color(0.790f, 0.870f, 0.900f, 1f);

        // Layer Lab 精灵相对路径
        const string SpButtonBg = "Shared/Sprite_Common/Button/Button_02_White_Bg.png";
        const string SpSliderBg = "Shared/Sprite_Common/Slider/Slider_02_White_Bg.png";
        const string SpSliderFill = "Shared/Sprite_Common/Slider/Slider_01_White_Bg.png";
        const string SpCircleBg = "Shared/Sprite_Common/Frame/BasicFrame/BasicFrame_Circle_H96_White_Bg.png";
        const string SpCircleBorder = "Shared/Sprite_Common/Frame/BasicFrame/BasicFrame_Circle_H96_White_Border.png";
        const string SpGradTop = "Shared/Sprite_Common/~Demo/Demo_Image/Gradient_Top_01.png";
        const string SpGradBottom = "Shared/Sprite_Common/~Demo/Demo_Image/Gradient_Bottom.png";
        const string SpGlow = "Shared/Sprite_Common/~Demo/Demo_Image/Glow_Panel_01.png";
        const string SpTitleRibbon = "Theme_Light/Sprites/Title/Title_02_Deco_Blue.png";
        const string SpTitleDeco = "Theme_Light/Sprites/Title/Title_Deco_01_White.png";
        const string SpIconGold = "Theme_Light/Sprites/HUD/ResourceBar_Icon_Gold.png";
        const string SpIconGem = "Theme_Light/Sprites/HUD/ResourceBar_Icon_Gem.png";

        [MenuItem("Tools/TinySwod/界面/一键优化全部 UI")]
        public static void ApplyAll()
        {
            ApplyLogin();
            ApplyMain();
            Debug.Log("[LayerLab UI] 登录界面与主界面已按 Layer Lab 素材优化完成。");
        }

        [MenuItem("Tools/TinySwod/界面/优化登录界面")]
        public static void ApplyLogin()
        {
            Scene scene = EnsureScene(LoginScenePath);
            Canvas canvas = Object.FindObjectOfType<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("[LayerLab UI] 登录场景缺少 Canvas。");
                return;
            }
            EnsureEventSystem();
            ConfigureCanvas(canvas);

            if (Camera.main != null) Camera.main.backgroundColor = DeepSea;

            Transform panel = canvas.transform.Find("Panel");
            if (panel == null)
            {
                GameObject p = CreateUI("Panel", canvas.transform);
                Stretch(p.GetComponent<RectTransform>());
                panel = p.transform;
            }
            else
            {
                Stretch(panel.GetComponent<RectTransform>());
                for (int i = panel.childCount - 1; i >= 0; i--)
                    Object.DestroyImmediate(panel.GetChild(i).gameObject);
            }

            Image panelBg = panel.GetComponent<Image>() ?? panel.gameObject.AddComponent<Image>();
            Style(panelBg, null, Ocean, false, false);

            // 上下渐变与柔光，营造海洋纵深（不使用 Layer Lab 的森林 Demo 背景）
            AddStretchedImage("TopGlow", panel, Sp(SpGradTop), new Color(0.62f, 0.92f, 1f, 0.42f), false);
            AddStretchedImage("BottomShade", panel, Sp(SpGradBottom), new Color(0.02f, 0.12f, 0.19f, 0.68f), false);
            AddImage("TitleGlow", panel, Sp(SpGlow), new Color(0.75f, 0.96f, 1f, 0.22f), false,
                     new Vector2(0.5f, 0.5f), new Vector2(0f, 540f), new Vector2(1120f, 1120f));

            // 顶部装饰与蓝金标题飘带
            AddImage("TitleDeco", panel, Sp(SpTitleDeco), Gold, false,
                     new Vector2(0.5f, 0.5f), new Vector2(0f, 760f), new Vector2(140f, 70f));
            AddImage("TitleRibbon", panel, Sp(SpTitleRibbon), Color.white, false,
                     new Vector2(0.5f, 0.5f), new Vector2(0f, 540f), new Vector2(900f, 300f));
            EnsureText(panel, "TitleText", "超级水世纪", 104, Cream, TextAnchor.MiddleCenter, 2);
            SetRect(panel.Find("TitleText"), new Vector2(0.5f, 0.5f), new Vector2(0f, 546f), new Vector2(780f, 170f));
            EnsureText(panel, "SubtitleText", "SUPER WATER ERA", 30, GoldSoft, TextAnchor.MiddleCenter, 1);
            SetRect(panel.Find("SubtitleText"), new Vector2(0.5f, 0.5f), new Vector2(0f, 336f), new Vector2(700f, 50f));

            // 进度条：替换为完整的 Layer Lab 风格 Slider（修复原滑条 Fill 缺图问题）
            GameObject bar = CreateUI("LoadingBar", panel);
            RectTransform brt = bar.GetComponent<RectTransform>();
            SetRect(brt, new Vector2(0.5f, 0.5f), new Vector2(0f, -600f), new Vector2(920f, 96f));
            Style(bar.AddComponent<Image>(), Sp(SpSliderBg), Navy, true, false);

            GameObject fillArea = CreateUI("Fill Area", bar.transform);
            RectTransform fart = fillArea.GetComponent<RectTransform>();
            fart.anchorMin = Vector2.zero;
            fart.anchorMax = Vector2.one;
            fart.offsetMin = new Vector2(8f, 8f);
            fart.offsetMax = new Vector2(-8f, -8f);

            GameObject fill = CreateUI("Fill", fillArea.transform);
            RectTransform frt = fill.GetComponent<RectTransform>();
            frt.anchorMin = new Vector2(0f, 0f);
            frt.anchorMax = new Vector2(0.54f, 1f);
            frt.pivot = new Vector2(0f, 0.5f);
            frt.sizeDelta = Vector2.zero;
            Style(fill.AddComponent<Image>(), null, Gold, false, false);

            Slider slider = bar.AddComponent<Slider>();
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            slider.fillRect = frt;
            slider.handleRect = null;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.54f;
            slider.direction = Slider.Direction.LeftToRight;

            EnsureText(bar.transform, "LoadingLabel", "加载中  54%", 32, Cream, TextAnchor.MiddleCenter, 2);
            SetRect(bar.transform.Find("LoadingLabel"), new Vector2(0.5f, 0.5f), new Vector2(0f, -100f), new Vector2(920f, 48f));
            EnsureText(panel, "VersionText", "Ver. 1.0.0", 22, new Color(1f, 0.97f, 0.9f, 0.75f), TextAnchor.MiddleCenter, 1);
            SetRect(panel.Find("VersionText"), new Vector2(0.5f, 0.5f), new Vector2(0f, -884f), new Vector2(500f, 40f));
            EnsureText(panel, "TipText", "探索无尽海域 · 建造你的岛屿", 26, Muted, TextAnchor.MiddleCenter, 1);
            SetRect(panel.Find("TipText"), new Vector2(0.5f, 0.5f), new Vector2(0f, -800f), new Vector2(700f, 44f));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[LayerLab UI] 登录界面已优化：" + LoginScenePath);
        }

        [MenuItem("Tools/TinySwod/界面/优化主界面")]
        public static void ApplyMain()
        {
            Scene scene = EnsureScene(MainScenePath);
            Canvas canvas = Object.FindObjectOfType<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("[LayerLab UI] 主场景缺少 Canvas。");
                return;
            }
            EnsureEventSystem();
            ConfigureCanvas(canvas);

            StyleTopPanel(canvas.transform.Find("TopPanel"));
            StyleMainButtons(canvas.transform.Find("MainBtn"));
            StyleWorldMapPanel(canvas.transform.Find("WorldMapPanel"));

            GameObject islandNodePrefab = EnsureIslandNodePrefab();
            WorldMapController controller = Object.FindObjectOfType<WorldMapController>();
            if (controller != null && islandNodePrefab != null)
            {
                controller.islandButtonPrefab = islandNodePrefab;
                EditorUtility.SetDirty(controller);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[LayerLab UI] 主界面与世界地图已优化：" + MainScenePath);
        }

        static void StyleTopPanel(Transform top)
        {
            if (top == null) return;
            RectTransform rt = top.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(1016f, 112f);
            rt.anchoredPosition = new Vector2(0f, -80f);
            // 统一使用 Button_02_White_Bg（border 30/30/30/30，中心可拉伸）做圆角底板
            Style(top.GetComponent<Image>() ?? top.gameObject.AddComponent<Image>(),
                  Sp(SpButtonBg), Navy, true, false);

            Text title = EnsureText(top, "TitleText", "超级水世纪", 36, Cream, TextAnchor.MiddleLeft, 0);
            SetRect(title.transform, new Vector2(0f, 0.5f), new Vector2(32f, 0f), new Vector2(340f, 80f), new Vector2(0f, 0.5f));

            // 资源芯片右对齐并统一 24px 右边距、12px 间距
            CreateResourceChip(top, "GoldChip", SpIconGold, "999", -196f, GoldSoft);
            CreateResourceChip(top, "GemChip", SpIconGem, "72", -24f, SkySoft);
        }

        static void CreateResourceChip(Transform parent, string name, string iconSprite, string value, float rightOffset, Color valueColor)
        {
            GameObject chip = CreateUI(name, parent);
            RectTransform crt = chip.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(1f, 0.5f);
            crt.anchorMax = new Vector2(1f, 0.5f);
            crt.pivot = new Vector2(1f, 0.5f);
            crt.anchoredPosition = new Vector2(rightOffset, 0f);
            crt.sizeDelta = new Vector2(160f, 64f);
            Style(chip.AddComponent<Image>(), Sp(SpButtonBg), DeepSea, true, false);

            GameObject icon = CreateUI("Icon", chip.transform);
            RectTransform irt = icon.GetComponent<RectTransform>();
            irt.anchorMin = new Vector2(0f, 0.5f);
            irt.anchorMax = new Vector2(0f, 0.5f);
            irt.pivot = new Vector2(0.5f, 0.5f);
            irt.anchoredPosition = new Vector2(36f, 0f);
            irt.sizeDelta = new Vector2(40f, 40f);
            Style(icon.AddComponent<Image>(), Sp(iconSprite), Color.white, false, false);

            Text txt = EnsureText(chip.transform, "Value", value, 32, valueColor, TextAnchor.MiddleRight, 0);
            Anchor(txt.transform, 0.34f, 0f, 1f, 1f, new Vector2(1f, 0.5f), new Vector2(-16f, 0f), Vector2.zero);
        }

        static void StyleMainButtons(Transform mainBtn)
        {
            if (mainBtn == null) return;
            Image barBg = mainBtn.GetComponent<Image>();
            if (barBg != null) barBg.color = new Color(1f, 1f, 1f, 0f);

            GridLayoutGroup grid = mainBtn.GetComponent<GridLayoutGroup>();
            if (grid != null)
            {
                // 5 列等宽：左右边距 23、列间距 16、单元格 194×136，按钮底边距屏幕 32
                grid.cellSize = new Vector2(194f, 136f);
                grid.spacing = new Vector2(16f, 0f);
                grid.padding = new RectOffset(23, 23, 8, 8);
            }

            string[] names = { "Button", "Button (1)", "Button (2)", "Button (3)", "WorldMapButton" };
            string[] captions = { "建造", "出海", "商店", "任务", "世界地图" };
            Color[] colors = { Sky, Mint, Gold, Coral, Ocean };
            string[] icons = {
                "Shared/Icons/PictoIcon/128/home.png",
                "Shared/Icons/PictoIcon/128/ship.png",
                "Shared/Icons/PictoIcon/128/shop.png",
                "Shared/Icons/PictoIcon/128/flag.png",
                "Shared/Icons/PictoIcon/128/map_1.png"
            };

            for (int i = 0; i < names.Length; i++)
            {
                Transform slot = mainBtn.Find(names[i]);
                if (slot == null) continue;
                RectTransform rt = slot.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(194f, 136f);
                Image bg = slot.GetComponent<Image>() ?? slot.gameObject.AddComponent<Image>();
                Style(bg, Sp(SpButtonBg), colors[i], true, true);

                AddImage("Icon", slot, Sp(icons[i]), Ink, false,
                         new Vector2(0.5f, 0.5f), new Vector2(0f, 22f), new Vector2(44f, 44f));

                Transform labelT = slot.Find("Label");
                if (labelT == null)
                {
                    GameObject lbl = CreateUI("Label", slot);
                    Stretch(lbl.GetComponent<RectTransform>());
                    labelT = lbl.transform;
                }
                Text txt = labelT.GetComponent<Text>();
                if (txt == null)
                {
                    for (int c = labelT.childCount - 1; c >= 0; c--)
                        Object.DestroyImmediate(labelT.GetChild(c).gameObject);
                    txt = labelT.gameObject.AddComponent<Text>();
                }
                else
                {
                    for (int c = labelT.childCount - 1; c >= 0; c--)
                        Object.DestroyImmediate(labelT.GetChild(c).gameObject);
                }
                txt.text = captions[i];
                txt.font = BuiltinFont();
                txt.fontSize = 28;
                txt.fontStyle = FontStyle.Bold;
                txt.alignment = TextAnchor.MiddleCenter;
                txt.color = Ink;
                txt.horizontalOverflow = HorizontalWrapMode.Overflow;
                txt.verticalOverflow = VerticalWrapMode.Overflow;
                Outline outline = labelT.GetComponent<Outline>();
                if (outline != null)
                {
                    outline.effectColor = new Color(Ink.r, Ink.g, Ink.b, 0f);
                    outline.effectDistance = Vector2.zero;
                }
                Anchor(labelT, 0f, 0f, 1f, 0.42f, new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), Vector2.zero);
                ApplyButtonFeedback(slot.GetComponent<Button>());
            }
        }

        static void StyleWorldMapPanel(Transform panel)
        {
            if (panel == null) return;
            Image backdrop = panel.GetComponent<Image>();
            if (backdrop != null) backdrop.color = new Color(0.02f, 0.10f, 0.16f, 0.86f);

            Transform window = panel.Find("MapWindow");
            if (window != null)
            {
                // 弹窗：外层奶油色 9-slice 圆角作为描边，内层 Body 内缩 8px 铺海青色
                Image winImg = window.GetComponent<Image>() ?? window.gameObject.AddComponent<Image>();
                Style(winImg, Sp(SpButtonBg), Cream, true, true);
                // 固定 48px 左右、120px 上下边距，适配不同屏幕比例
                RectTransform wrt = window.GetComponent<RectTransform>();
                wrt.anchorMin = Vector2.zero;
                wrt.anchorMax = Vector2.one;
                wrt.pivot = new Vector2(0.5f, 0.5f);
                wrt.offsetMin = new Vector2(48f, 120f);
                wrt.offsetMax = new Vector2(-48f, -120f);
                Transform oldFrame = window.Find("DecoFrame");
                if (oldFrame != null) Object.DestroyImmediate(oldFrame.gameObject);
                Transform oldInner = window.Find("InnerBorder");
                if (oldInner != null) Object.DestroyImmediate(oldInner.gameObject);
                if (window.Find("Body") == null)
                    AddStretchedImage("Body", window, Sp(SpButtonBg), Ocean, false, 8f, true);
            }

            Transform title = panel.Find("MapWindow/Title");
            if (title != null)
            {
                RectTransform trt = title.GetComponent<RectTransform>();
                trt.anchorMin = new Vector2(0.5f, 1f);
                trt.anchorMax = new Vector2(0.5f, 1f);
                trt.pivot = new Vector2(0.5f, 1f);
                trt.anchoredPosition = new Vector2(0f, -24f);
                trt.sizeDelta = new Vector2(680f, 226f);
                AddImage("TitleRibbon", title, Sp(SpTitleRibbon), Color.white, false,
                         Vector2.zero, Vector2.zero, Vector2.zero, true);

                Text t = title.GetComponent<Text>();
                if (t == null) t = title.gameObject.AddComponent<Text>();
                t.text = "世 界 地 图";
                t.font = BuiltinFont();
                t.fontSize = 56;
                t.fontStyle = FontStyle.Bold;
                t.alignment = TextAnchor.MiddleCenter;
                t.color = Cream;
                Outline o = title.GetComponent<Outline>() ?? title.gameObject.AddComponent<Outline>();
                o.effectColor = Ink;
                o.effectDistance = new Vector2(2f, -2f);
                o.useGraphicAlpha = false;
            }

            Transform close = panel.Find("MapWindow/CloseButton");
            if (close != null)
            {
                RectTransform crt = close.GetComponent<RectTransform>();
                crt.anchorMin = new Vector2(1f, 1f);
                crt.anchorMax = new Vector2(1f, 1f);
                crt.pivot = new Vector2(1f, 1f);
                crt.anchoredPosition = new Vector2(-20f, -20f);
                crt.sizeDelta = new Vector2(88f, 88f);
                Style(close.GetComponent<Image>() ?? close.gameObject.AddComponent<Image>(),
                      Sp(SpButtonBg), Coral, true, true);
                ApplyButtonFeedback(close.GetComponent<Button>());
                Transform label = close.Find("Label");
                if (label != null)
                {
                    Text t = label.GetComponent<Text>();
                    if (t == null) t = label.gameObject.AddComponent<Text>();
                    t.text = "×";
                    t.font = BuiltinFont();
                    t.fontSize = 44;
                    t.fontStyle = FontStyle.Bold;
                    t.alignment = TextAnchor.MiddleCenter;
                    t.color = Ink;
                    Outline o = label.GetComponent<Outline>();
                    if (o != null)
                    {
                        o.effectColor = new Color(Ink.r, Ink.g, Ink.b, 0f);
                        o.effectDistance = Vector2.zero;
                    }
                }
            }

            // 岛屿区域对齐在标题飘带与详情面板之间，避免节点被标题遮挡
            Transform islands = panel.Find("MapWindow/IslandContainer");
            if (islands != null)
            {
                RectTransform irt = islands.GetComponent<RectTransform>();
                irt.anchorMin = new Vector2(0.03f, 0.22f);
                irt.anchorMax = new Vector2(0.97f, 0.86f);
                irt.anchoredPosition = Vector2.zero;
                irt.sizeDelta = Vector2.zero;
            }

            Transform detail = panel.Find("MapWindow/DetailPanel");
            if (detail != null)
            {
                // 固定左右 56px、底部 48px 边距，高 232
                RectTransform drt = detail.GetComponent<RectTransform>();
                drt.anchorMin = new Vector2(0f, 0f);
                drt.anchorMax = new Vector2(1f, 0f);
                drt.pivot = new Vector2(0.5f, 0f);
                drt.anchoredPosition = new Vector2(0f, 48f);
                drt.sizeDelta = new Vector2(-112f, 232f);

                Image dImg = detail.GetComponent<Image>() ?? detail.gameObject.AddComponent<Image>();
                Style(dImg, Sp(SpButtonBg), Navy, true, false);

                Transform dText = detail.Find("DetailText");
                if (dText != null)
                {
                    // 内边距：左 36、右 12、上下 20，多行文本不再被截断
                    RectTransform trt = dText.GetComponent<RectTransform>();
                    trt.anchorMin = new Vector2(0f, 0f);
                    trt.anchorMax = new Vector2(0.72f, 1f);
                    trt.pivot = new Vector2(0.5f, 0.5f);
                    trt.offsetMin = new Vector2(36f, 20f);
                    trt.offsetMax = new Vector2(-12f, -20f);
                    Text t = dText.GetComponent<Text>();
                    if (t == null) t = dText.gameObject.AddComponent<Text>();
                    t.font = BuiltinFont();
                    t.fontSize = 28;
                    t.fontStyle = FontStyle.Bold;
                    t.alignment = TextAnchor.MiddleLeft;
                    t.color = Cream;
                    t.horizontalOverflow = HorizontalWrapMode.Wrap;
                    t.verticalOverflow = VerticalWrapMode.Overflow;
                    Outline o = dText.GetComponent<Outline>();
                    if (o != null)
                    {
                        o.effectColor = new Color(Ink.r, Ink.g, Ink.b, 0f);
                        o.effectDistance = Vector2.zero;
                    }
                }

                Transform travel = detail.Find("TravelButton");
                if (travel != null)
                {
                    RectTransform trt = travel.GetComponent<RectTransform>();
                    trt.anchoredPosition = new Vector2(-32f, 0f);
                    trt.sizeDelta = new Vector2(208f, 88f);
                    Style(travel.GetComponent<Image>() ?? travel.gameObject.AddComponent<Image>(),
                          Sp(SpButtonBg), Mint, true, true);
                    ApplyButtonFeedback(travel.GetComponent<Button>());
                    Transform label = travel.Find("Label");
                    if (label != null)
                    {
                        Text t = label.GetComponent<Text>();
                        if (t == null) t = label.gameObject.AddComponent<Text>();
                        t.text = "前往";
                        t.font = BuiltinFont();
                        t.fontSize = 32;
                        t.fontStyle = FontStyle.Bold;
                        t.alignment = TextAnchor.MiddleCenter;
                        t.color = Ink;
                        Outline o = label.GetComponent<Outline>();
                        if (o != null)
                        {
                            o.effectColor = new Color(Ink.r, Ink.g, Ink.b, 0f);
                            o.effectDistance = Vector2.zero;
                        }
                    }
                }
            }
        }

        /// <summary>生成 Layer Lab 风格的世界地图岛屿节点预制体，供 WorldMapController 使用。</summary>
        static GameObject EnsureIslandNodePrefab()
        {
            string dir = Path.GetDirectoryName(IslandNodePrefabPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(IslandNodePrefabPath);
            if (existing != null)
            {
                ApplyButtonFeedback(existing.GetComponent<Button>());
                Text lbl = existing.GetComponentInChildren<Text>(true);
                if (lbl != null)
                {
                    lbl.fontSize = 26;
                    lbl.color = Ink;
                }
                EditorUtility.SetDirty(existing);
                AssetDatabase.SaveAssets();
                return existing;
            }

            GameObject root = new GameObject("IslandNode_LayerLab", typeof(RectTransform), typeof(Image), typeof(Button));
            RectTransform rt = root.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(160f, 160f);
            Style(root.GetComponent<Image>(), Sp(SpCircleBg), Cream, true, true);

            GameObject border = CreateUI("Border", root.transform);
            Stretch(border.GetComponent<RectTransform>());
            Style(border.AddComponent<Image>(), Sp(SpCircleBorder), Navy, true, false);

            AddImage("Icon", root.transform, Sp("Shared/Icons/PictoIcon/128/map_1.png"), Ocean, false,
                     new Vector2(0.5f, 0.5f), new Vector2(0f, 18f), new Vector2(68f, 68f));

            Text label = EnsureText(root.transform, "Label", "岛屿", 26, Ink, TextAnchor.MiddleCenter, 0);
            Anchor(label.transform, 0f, 0f, 1f, 0.28f, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            ApplyButtonFeedback(root.GetComponent<Button>());

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, IslandNodePrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            return prefab;
        }

        // ---------- 通用工具 ----------

        static Scene EnsureScene(string path)
        {
            Scene active = SceneManager.GetActiveScene();
            if (active.path == path) return active;
            return EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        }

        static void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<EventSystem>() != null) return;
            GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            Debug.Log("[LayerLab UI] 已补建 EventSystem。");
        }

        static void ConfigureCanvas(Canvas canvas)
        {
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            if (canvas.GetComponent<GraphicRaycaster>() == null)
                canvas.gameObject.AddComponent<GraphicRaycaster>();
        }

        static Sprite Sp(string rel) => AssetDatabase.LoadAssetAtPath<Sprite>(KitRoot + rel);

        static Font BuiltinFont()
        {
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return f != null ? f : Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        static GameObject CreateUI(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        static void Stretch(RectTransform rt, float pad = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(pad, pad);
            rt.offsetMax = new Vector2(-pad, -pad);
        }

        static void SetRect(Transform t, Vector2 anchor, Vector2 pos, Vector2 size,
                            Vector2? pivot = null, Vector2? min = null, Vector2? max = null)
        {
            if (t == null) return;
            RectTransform rt = t.GetComponent<RectTransform>();
            rt.anchorMin = min ?? anchor;
            rt.anchorMax = max ?? anchor;
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static void Anchor(Transform t, float minX, float minY, float maxX, float maxY,
                           Vector2? pivot, Vector2 pos, Vector2 size)
        {
            if (t == null) return;
            RectTransform rt = t.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(minX, minY);
            rt.anchorMax = new Vector2(maxX, maxY);
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static Image Style(Image img, Sprite sprite, Color color, bool sliced, bool raycast)
        {
            if (img == null) return null;
            img.sprite = sprite;
            // 部分 Layer Lab 精灵的 border 之和等于整图尺寸（无中心区），只能用 Simple 拉伸
            bool canSlice = sprite != null &&
                            sprite.border.x + sprite.border.z < sprite.texture.width &&
                            sprite.border.y + sprite.border.w < sprite.texture.height;
            img.type = (sliced && canSlice) ? Image.Type.Sliced : Image.Type.Simple;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        static void AddStretchedImage(string name, Transform parent, Sprite sprite, Color color,
                                      bool raycast, float pad = 0f, bool first = false)
        {
            GameObject go = CreateUI(name, parent);
            Stretch(go.GetComponent<RectTransform>(), pad);
            Style(go.AddComponent<Image>(), sprite, color, true, raycast);
            if (first) go.transform.SetAsFirstSibling();
        }

        static void AddImage(string name, Transform parent, Sprite sprite, Color color, bool raycast,
                             Vector2 anchor, Vector2 pos, Vector2 size, bool stretch = false)
        {
            Transform existing = parent.Find(name);
            GameObject go = existing != null ? existing.gameObject : CreateUI(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            if (stretch) Stretch(rt);
            else SetRect(rt, anchor, pos, size);
            Image img = go.GetComponent<Image>() ?? go.AddComponent<Image>();
            Style(img, sprite, color, !stretch && sprite != null && sprite.border.sqrMagnitude > 0.01f, raycast);
            go.transform.SetAsFirstSibling();
        }

        static Text EnsureText(Transform parent, string name, string content, int fontSize,
                               Color color, TextAnchor align, int outline)
        {
            Transform t = parent.Find(name);
            GameObject go = t != null ? t.gameObject : CreateUI(name, parent);
            if (t == null) Stretch(go.GetComponent<RectTransform>());
            Text txt = go.GetComponent<Text>() ?? go.AddComponent<Text>();
            txt.text = content;
            txt.font = BuiltinFont();
            txt.fontSize = fontSize;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = align;
            txt.color = color;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            Outline o = go.GetComponent<Outline>();
            if (outline > 0)
            {
                if (o == null) o = go.AddComponent<Outline>();
                o.effectColor = Ink;
                o.effectDistance = new Vector2(outline, -outline);
                o.useGraphicAlpha = false;
            }
            else if (o != null)
            {
                o.effectColor = new Color(Ink.r, Ink.g, Ink.b, 0f);
                o.effectDistance = Vector2.zero;
            }
            return txt;
        }

        /// <summary>统一按钮交互反馈：悬停微亮、按下变暗、选中不残留变暗、关闭键盘导航。</summary>
        static void ApplyButtonFeedback(Button btn)
        {
            if (btn == null) return;
            btn.transition = Selectable.Transition.ColorTint;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            cb.pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.72f, 0.72f, 0.72f, 0.5f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;
            Navigation nav = btn.navigation;
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;
        }
    }
}
