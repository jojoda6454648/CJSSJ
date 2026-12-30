using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace TinySwod.World
{
    /// <summary>
    /// 岛屿编辑器：在专用编辑场景中摆放岛屿内容，保存为 Prefab 到 Assets/TinySwod/Islands/，
    /// 并自动同步 Islands.xlsx -> WorldData.asset，运行时点「前往」即实例化该岛屿。
    ///
    /// 菜单：Tools > TinySwod > 世界 > 岛屿编辑器
    /// </summary>
    public class IslandEditor : EditorWindow
    {
        public const string EditorScenePath = "Assets/Scenes/IslandEditor.unity";
        public const string RootObjectName = "IslandRoot";
        const string SampleGroundPath = "Assets/TinySwod/Tiny Swords (Free Pack)/Terrain/Tilemap_color1.png";

        WorldData _data;
        int _selected;

        [MenuItem("Tools/TinySwod/世界/岛屿编辑器")]
        public static void Open()
        {
            GetWindow<IslandEditor>("岛屿编辑器");
        }

        [MenuItem("Tools/TinySwod/世界/创建岛屿编辑场景")]
        public static void CreateOrOpenScene()
        {
            if (File.Exists(EditorScenePath))
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(EditorScenePath);
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            Camera cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 8f;
            cam.transform.position = new Vector3(0f, 0f, -10f);

            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            new GameObject(RootObjectName);

            EditorSceneManager.SaveScene(scene, EditorScenePath);
            AssetDatabase.Refresh();
            Debug.Log("[IslandEditor] 已创建并打开岛屿编辑场景：" + EditorScenePath);
        }

        void OnEnable()
        {
            if (_data == null)
                _data = AssetDatabase.LoadAssetAtPath<WorldData>(WorldTableImporter.DataAssetPath);
            _selected = 0;
        }

        void OnGUI()
        {
            EditorGUILayout.LabelField("岛屿编辑器", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "流程：打开编辑场景 -> 在「岛屿根节点（IslandRoot）」下摆放地形/装饰 -> 保存为岛屿预设 -> " +
                "Islands.xlsx 自动关联 -> 世界地图点「前往」加载该岛屿。",
                MessageType.Info);

            EditorGUILayout.Space(6);
            _data = (WorldData)EditorGUILayout.ObjectField("世界数据", _data, typeof(WorldData), false);
            if (_data == null || _data.islands.Count == 0)
            {
                EditorGUILayout.HelpBox("请先在 Islands.xlsx 配置岛屿，或先执行「搭建世界系统」。", MessageType.Warning);
                return;
            }

            _selected = Mathf.Clamp(_selected, 0, _data.islands.Count - 1);
            string[] options = new string[_data.islands.Count];
            for (int i = 0; i < options.Length; i++)
                options[i] = _data.islands[i].displayName + " (" + _data.islands[i].id + ")";
            _selected = EditorGUILayout.Popup("编辑的岛屿", _selected, options);

            WorldIsland island = _data.islands[_selected];
            string prefabPath = WorldTableImporter.GetDefaultIslandPrefabPath(island.id);
            EditorGUILayout.LabelField("保存路径", prefabPath);

            EditorGUILayout.Space(6);
            if (GUILayout.Button("创建 / 打开岛屿编辑场景", GUILayout.Height(28)))
                CreateOrOpenScene();

            EditorGUI.BeginDisabledGroup(!File.Exists(EditorScenePath));
            if (GUILayout.Button("载入该岛屿预设到编辑根节点", GUILayout.Height(28)))
                LoadPrefabIntoScene(prefabPath);
            EditorGUI.EndDisabledGroup();

            if (GUILayout.Button("生成示例地面到编辑根节点", GUILayout.Height(28)))
                CreateSampleGround();

            EditorGUILayout.Space(6);
            GUI.backgroundColor = new Color(0.45f, 0.78f, 0.55f);
            if (GUILayout.Button("保存编辑根节点为该岛屿预设", GUILayout.Height(34)))
                SaveIslandRoot(island.id, prefabPath);
            GUI.backgroundColor = Color.white;

            EditorGUILayout.Space(4);
            EditorGUILayout.HelpBox(
                "当前场景：" + SceneManager.GetActiveScene().path +
                "\n保存后会自动重新导入 Islands.xlsx，把新 Prefab 写入 WorldData.asset。",
                MessageType.None);
        }

        static GameObject FindOrCreateRoot()
        {
            GameObject root = GameObject.Find(RootObjectName);
            if (root != null) return root;
            root = new GameObject(RootObjectName);
            Debug.Log("[IslandEditor] 场景中未找到 " + RootObjectName + "，已自动创建。");
            return root;
        }

        static void CreateSampleGround()
        {
            GameObject root = FindOrCreateRoot();
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SampleGroundPath);
            GameObject ground = new GameObject("Ground", typeof(SpriteRenderer));
            ground.transform.SetParent(root.transform, false);
            SpriteRenderer sr = ground.GetComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 0;
            EditorUtility.SetDirty(root);
            Selection.activeGameObject = ground;
            Debug.Log(sprite != null
                ? "[IslandEditor] 已生成示例地面（" + sprite.name + "）"
                : "[IslandEditor] 已生成 Ground 对象，但未找到示例贴图：" + SampleGroundPath);
        }

        static void LoadPrefabIntoScene(string prefabPath)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogWarning("[IslandEditor] 该岛屿还没有 Prefab：" + prefabPath);
                return;
            }

            GameObject oldRoot = GameObject.Find(RootObjectName);
            if (oldRoot != null) UnityEngine.Object.DestroyImmediate(oldRoot);

            GameObject instance = (GameObject)UnityEngine.Object.Instantiate(prefab);
            instance.name = RootObjectName;
            Selection.activeGameObject = instance;
            Debug.Log("[IslandEditor] 已从 " + prefabPath + " 载入到编辑场景。");
        }

        static void SaveIslandRoot(string id, string prefabPath)
        {
            GameObject root = GameObject.Find(RootObjectName);
            if (root == null)
            {
                EditorUtility.DisplayDialog("保存失败",
                    "场景中找不到名为 " + RootObjectName + " 的根节点。请先打开岛屿编辑场景或创建该对象。", "确定");
                return;
            }

            string dir = Path.GetDirectoryName(prefabPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            if (saved == null)
            {
                Debug.LogError("[IslandEditor] 保存 Prefab 失败：" + prefabPath);
                return;
            }

            AssetDatabase.Refresh();
            WorldTableImporter.ImportFromTable(false);
            Debug.Log("[IslandEditor] 已保存岛屿 " + id + " -> " + prefabPath + "，并同步到 WorldData.asset");
        }
    }
}
