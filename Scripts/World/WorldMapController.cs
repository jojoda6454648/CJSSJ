using System;
using System.Collections.Generic;
using TinySwod.Ocean;
using UnityEngine;
using UnityEngine.UI;

namespace TinySwod.World
{
    /// <summary>
    /// 世界地图控制器：按钮打开面板 -> 展示所有岛屿 -> 选中详情 / 前往岛屿。
    /// 岛屿数据来自 WorldData，并同步到 OceanPlane.islands 驱动海面浅水区。
    /// </summary>
    public class WorldMapController : MonoBehaviour
    {
        static readonly Color NormalColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        static readonly Color SelectedColor = new Color(1f, 0.86f, 0.42f, 1f);
        static readonly Color LockedColor = new Color(0.45f, 0.45f, 0.45f, 0.7f);

        [Header("数据")]
        public WorldData worldData;
        public OceanPlane oceanPlane;
        [Tooltip("点击「前往」时把该相机移动到岛屿世界坐标；留空则只触发事件")]
        public Camera worldCamera;

        [Header("岛屿内容加载")]
        [Tooltip("点击「前往」时按 Islands 表关联加载该岛屿 Prefab")]
        public bool loadIslandPrefab = true;
        [Tooltip("当前已加载的岛屿实例，切换岛屿时自动销毁")]
        public GameObject currentIslandView;

        [Header("入口与面板")]
        public Button openButton;
        public Button closeButton;
        [Tooltip("全屏遮罩按钮，点击遮罩空白处关闭地图")]
        public Button backdropButton;
        public GameObject panelRoot;
        public RectTransform islandContainer;
        [Tooltip("可选：自定义岛屿节点外观；留空则代码生成默认节点")]
        public GameObject islandButtonPrefab;

        [Header("详情区")]
        public Text detailText;
        public Button travelButton;

        public event Action<WorldIsland> OnIslandSelected;
        public event Action<WorldIsland> OnTravelRequested;

        readonly Dictionary<string, Button> _islandButtons = new Dictionary<string, Button>();
        string _selectedId;
        bool _isOpen;

        public bool IsOpen => _isOpen;

        void Awake()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        void Start()
        {
            if (openButton != null) openButton.onClick.AddListener(Open);
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (backdropButton != null) backdropButton.onClick.AddListener(Close);
            if (travelButton != null) travelButton.onClick.AddListener(TravelToSelected);

            SyncOcean();
            RebuildMap();
        }

        void Update()
        {
            if (_isOpen && Input.GetKeyDown(KeyCode.Escape)) Close();
        }

        public void Open()
        {
            _isOpen = true;
            SyncOcean();
            RebuildMap();
            if (panelRoot != null) panelRoot.SetActive(true);
        }

        public void Close()
        {
            _isOpen = false;
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        public void Toggle()
        {
            if (_isOpen) Close();
            else Open();
        }

        /// <summary>把 WorldData 中的岛屿同步给无尽海面着色器。</summary>
        public void SyncOcean()
        {
            if (worldData != null && oceanPlane != null)
                oceanPlane.islands = worldData.ToOceanIslands(4);
        }

        /// <summary>按 WorldData 重新生成地图上的全部岛屿节点。</summary>
        public void RebuildMap()
        {
            ClearButtons();
            if (islandContainer == null || worldData == null) return;

            foreach (var island in worldData.islands)
            {
                GameObject go = islandButtonPrefab != null
                    ? Instantiate(islandButtonPrefab, islandContainer)
                    : CreateDefaultIslandNode(islandContainer);

                string id = string.IsNullOrEmpty(island.id) ? island.displayName : island.id;
                go.name = "IslandNode_" + id;

                RectTransform rt = go.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(island.mapX, island.mapY);
                rt.anchorMax = new Vector2(island.mapX, island.mapY);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(160, 160);

                Button btn = go.GetComponent<Button>() ?? go.AddComponent<Button>();
                Image img = go.GetComponent<Image>();
                if (img != null)
                {
                    if (island.icon != null) img.sprite = island.icon;
                    img.color = island.unlocked ? NormalColor : LockedColor;
                }

                Text label = go.GetComponentInChildren<Text>(true);
                if (label != null) label.text = island.unlocked ? island.displayName : "???";

                btn.interactable = island.unlocked;
                btn.onClick.AddListener(() => SelectIsland(id));
                _islandButtons[id] = btn;
            }

            RefreshHighlight();
        }

        public void SelectIsland(string id)
        {
            if (worldData == null) return;
            WorldIsland island = worldData.Find(id);
            if (island == null || !island.unlocked) return;

            _selectedId = id;
            RefreshHighlight();

            if (detailText != null)
            {
                detailText.text = string.IsNullOrEmpty(island.description)
                    ? island.displayName
                    : island.displayName + "\n" + island.description;
            }
            if (travelButton != null) travelButton.interactable = true;

            OnIslandSelected?.Invoke(island);
        }

        void TravelToSelected()
        {
            if (worldData == null || string.IsNullOrEmpty(_selectedId)) return;
            WorldIsland island = worldData.Find(_selectedId);
            if (island == null) return;

            if (loadIslandPrefab)
            {
                if (currentIslandView != null)
                {
                    Destroy(currentIslandView);
                    currentIslandView = null;
                }

                if (island.prefab != null)
                {
                    Vector3 pos = new Vector3(island.worldCenter.x, island.worldCenter.y, 0f);
                    currentIslandView = Instantiate(island.prefab, pos, Quaternion.identity);
                    currentIslandView.name = "Island_" + island.id;
                }
                else
                {
                    Debug.LogWarning("[WorldMap] 岛屿 " + island.id + " 尚未配置 Prefab，请先用岛屿编辑器保存。");
                }
            }

            if (worldCamera != null)
            {
                Vector3 p = worldCamera.transform.position;
                worldCamera.transform.position = new Vector3(island.worldCenter.x, island.worldCenter.y, p.z);
            }

            Close();
            OnTravelRequested?.Invoke(island);
        }

        void RefreshHighlight()
        {
            foreach (var kv in _islandButtons)
            {
                Image img = kv.Value.GetComponent<Image>();
                if (img == null) continue;
                img.color = kv.Key == _selectedId
                    ? SelectedColor
                    : (kv.Value.interactable ? NormalColor : LockedColor);
            }
        }

        void ClearButtons()
        {
            foreach (var kv in _islandButtons)
                if (kv.Value != null) Destroy(kv.Value.gameObject);
            _islandButtons.Clear();
            _selectedId = null;
            if (detailText != null) detailText.text = "选择一座岛屿查看详情";
            if (travelButton != null) travelButton.interactable = false;
        }

        static GameObject CreateDefaultIslandNode(Transform parent)
        {
            GameObject go = new GameObject("IslandNode", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            Image img = go.GetComponent<Image>();
            img.sprite = null;
            img.color = NormalColor;

            GameObject labelGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelGo.transform.SetParent(go.transform, false);
            RectTransform lrt = labelGo.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;

            Text text = labelGo.GetComponent<Text>();
            text.text = "岛屿";
            text.alignment = TextAnchor.MiddleCenter;
            text.fontSize = 22;
            text.color = new Color(0.12f, 0.15f, 0.2f, 1f);
            return go;
        }
    }
}
