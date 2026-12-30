using System.Collections.Generic;
using System.IO;
using TinySwod.Ocean;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TinySwod.World
{
    /// <summary>
    /// 一键搭建世界系统：创建 WorldData 资产、世界地图 UI 面板、接入主界面入口按钮。
    /// 在 Unity 菜单执行：Tools > TinySwod > 世界 > 搭建世界系统
    /// </summary>
    public static class WorldSystemSetup
    {
        const string DataPath = "Assets/TinySwod/Data/WorldData.asset";

        [MenuItem("Tools/TinySwod/世界/搭建世界系统")]
        public static void Setup()
        {
            WorldData data = EnsureWorldData();
            Canvas canvas = Object.FindObjectOfType<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("[WorldSystem] 场景中找不到 Canvas，无法搭建世界地图。");
                return;
            }

            EnsureEventSystem();

            Transform oldPanel = canvas.transform.Find("WorldMapPanel");
            if (oldPanel != null) Object.DestroyImmediate(oldPanel.gameObject);
            Transform oldSystem = canvas.transform.Find("WorldSystem");
            if (oldSystem != null) Object.DestroyImmediate(oldSystem.gameObject);

            // 1. 全屏遮罩面板（点击空白处关闭）
            GameObject panel = CreateUI("WorldMapPanel", canvas.transform);
            Stretch(panel.GetComponent<RectTransform>());
            Image panelBg = panel.AddComponent<Image>();
            panelBg.color = new Color(0.04f, 0.10f, 0.18f, 0.85f);
            Button backdrop = panel.AddComponent<Button>();
            backdrop.transition = Selectable.Transition.None;

            // 2. 地图窗口
            GameObject window = CreateUI("MapWindow", panel.transform);
            Anchor(window.GetComponent<RectTransform>(), 0.04f, 0.08f, 0.96f, 0.92f);
            Image windowBg = window.AddComponent<Image>();
            windowBg.color = new Color(0.17f, 0.35f, 0.52f, 0.98f);

            // 3. 标题栏
            GameObject title = CreateUI("Title", window.transform);
            Anchor(title.GetComponent<RectTransform>(), 0f, 1f, 1f, 1f, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 90f));
            Text titleText = title.AddComponent<Text>();
            titleText.text = "世 界 地 图";
            titleText.fontSize = 40;
            titleText.alignment = TextAnchor.MiddleCenter;
            titleText.color = Color.white;

            // 4. 关闭按钮
            GameObject closeGo = CreateButton("CloseButton", window.transform, "×", 80, 80);
            RectTransform closeRt = closeGo.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(1f, 1f);
            closeRt.anchorMax = new Vector2(1f, 1f);
            closeRt.pivot = new Vector2(1f, 1f);
            closeRt.anchoredPosition = new Vector2(-10f, -10f);

            // 5. 岛屿节点容器（mapX/mapY 归一化锚点所用的参考区域）
            GameObject container = CreateUI("IslandContainer", window.transform);
            Anchor(container.GetComponent<RectTransform>(), 0.03f, 0.22f, 0.97f, 0.92f);

            // 6. 详情栏与「前往」按钮
            GameObject detailPanel = CreateUI("DetailPanel", window.transform);
            Anchor(detailPanel.GetComponent<RectTransform>(), 0.05f, 0.05f, 0.95f, 0.20f);
            Image detailBg = detailPanel.AddComponent<Image>();
            detailBg.color = new Color(0.06f, 0.14f, 0.24f, 0.9f);

            GameObject detailLabel = CreateUI("DetailText", detailPanel.transform);
            Anchor(detailLabel.GetComponent<RectTransform>(), 0f, 0f, 0.78f, 1f);
            Text detailText = detailLabel.AddComponent<Text>();
            detailText.text = "选择一座岛屿查看详情";
            detailText.fontSize = 26;
            detailText.alignment = TextAnchor.MiddleLeft;
            detailText.color = Color.white;

            GameObject travelGo = CreateButton("TravelButton", detailPanel.transform, "前往", 200, 80);
            RectTransform travelRt = travelGo.GetComponent<RectTransform>();
            travelRt.anchorMin = new Vector2(1f, 0f);
            travelRt.anchorMax = new Vector2(1f, 1f);
            travelRt.pivot = new Vector2(1f, 0.5f);
            travelRt.anchoredPosition = new Vector2(-20f, 0f);

            // 7. 入口按钮：复用底部主按钮栏的第 5 个按钮
            Button openButton = EnsureOpenButton(canvas.transform);

            // 8. 把控制器挂在常驻对象上（面板会被 SetActive(false)，不能挂在面板自身）
            GameObject systemGo = CreateUI("WorldSystem", canvas.transform);
            WorldMapController controller = systemGo.GetComponent<WorldMapController>();
            if (controller == null) controller = systemGo.AddComponent<WorldMapController>();
            controller.worldData = data;
            controller.oceanPlane = Object.FindObjectOfType<OceanPlane>();
            controller.worldCamera = Camera.main;
            controller.openButton = openButton;
            controller.closeButton = closeGo.GetComponent<Button>();
            controller.backdropButton = backdrop;
            controller.panelRoot = panel;
            controller.islandContainer = container.GetComponent<RectTransform>();
            controller.detailText = detailText;
            controller.travelButton = travelGo.GetComponent<Button>();
            controller.SyncOcean();

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();

            Debug.Log("[WorldSystem] 搭建完成：入口 = MainBtn/" +
                      (openButton != null ? openButton.name : "(无)") +
                      "，岛屿数 = " + data.islands.Count +
                      "；运行后点击入口按钮即可打开世界地图。");
        }

        static WorldData EnsureWorldData()
        {
            WorldData data = AssetDatabase.LoadAssetAtPath<WorldData>(DataPath);

            // 优先以 Excel 配置表为准；没有表格时才回退到内置示例
            if (File.Exists(WorldTableImporter.DefaultTablePath) &&
                WorldTableImporter.ImportFromTable(false))
            {
                data = AssetDatabase.LoadAssetAtPath<WorldData>(DataPath);
                if (data != null) return data;
            }

            if (data != null) return data;

            data = ScriptableObject.CreateInstance<WorldData>();
            data.islands = new List<WorldIsland>
            {
                new WorldIsland
                {
                    id = "home", displayName = "主岛",
                    description = "玩家的起始据点。",
                    worldCenter = new Vector2(0f, 0f), halfSize = 5f,
                    mapX = 0.5f, mapY = 0.5f, unlocked = true
                },
                new WorldIsland
                {
                    id = "north", displayName = "北境礁",
                    description = "盛产石料的北部岩礁。",
                    worldCenter = new Vector2(0f, 26f), halfSize = 4f,
                    mapX = 0.5f, mapY = 0.82f, unlocked = true
                },
                new WorldIsland
                {
                    id = "east", displayName = "东沙洲",
                    description = "适合建造码头的浅滩。",
                    worldCenter = new Vector2(28f, -8f), halfSize = 4.5f,
                    mapX = 0.82f, mapY = 0.36f, unlocked = true
                },
                new WorldIsland
                {
                    id = "west", displayName = "西雾屿",
                    description = "尚未探索的迷雾之岛。",
                    worldCenter = new Vector2(-30f, 10f), halfSize = 4f,
                    mapX = 0.16f, mapY = 0.68f, unlocked = false
                }
            };
            AssetDatabase.CreateAsset(data, DataPath);
            AssetDatabase.SaveAssets();
            return data;
        }

        static Button EnsureOpenButton(Transform canvas)
        {
            Transform mainBtn = canvas.Find("MainBtn");
            if (mainBtn == null) return null;

            Transform slot = mainBtn.Find("Button (4)") ?? mainBtn.Find("Button");
            if (slot == null) return null;

            slot.name = "WorldMapButton";
            Button btn = slot.GetComponent<Button>();
            if (btn == null) btn = slot.gameObject.AddComponent<Button>();

            if (slot.Find("Label") == null)
            {
                GameObject label = CreateUI("Label", slot);
                Stretch(label.GetComponent<RectTransform>());
                Text text = label.AddComponent<Text>();
                text.text = "世界地图";
                text.fontSize = 28;
                text.alignment = TextAnchor.MiddleCenter;
                text.color = Color.white;
            }
            return btn;
        }

        static void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<EventSystem>() != null) return;
            GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            Debug.Log("[WorldSystem] 主场景缺少 EventSystem，已自动补建。");
        }

        static GameObject CreateUI(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        static GameObject CreateButton(string name, Transform parent, string caption, float width, float height)
        {
            GameObject go = CreateUI(name, parent);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(width, height);
            Image img = go.AddComponent<Image>();
            img.color = new Color(0.12f, 0.25f, 0.40f, 1f);
            go.AddComponent<Button>();

            GameObject label = CreateUI("Label", go.transform);
            Stretch(label.GetComponent<RectTransform>());
            Text text = label.AddComponent<Text>();
            text.text = caption;
            text.fontSize = 34;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            return go;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static void Anchor(RectTransform rt, float minX, float minY, float maxX, float maxY,
                           Vector2? pivot = null, Vector2? pos = null, Vector2? size = null)
        {
            rt.anchorMin = new Vector2(minX, minY);
            rt.anchorMax = new Vector2(maxX, maxY);
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos ?? Vector2.zero;
            rt.sizeDelta = size ?? Vector2.zero;
        }
    }
}
