using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TinySwod.Ocean.Editor
{
    /// <summary>
    /// One-click setup for the endless open ocean using ONLY the Tiny Swords assets
    /// already in this project: calm blue water + sparse white wave marks (OceanSurface.shader)
    /// and pooled rock decals (Rocks_01..04.png). No land is generated; old sample islands are removed.
    /// 菜单：Tools &gt; TinySwod &gt; 海面 &gt; 创建无尽海面
    /// </summary>
    public static class OceanSetup
    {
        private const string Root = "Assets/Ocean";
        private const string MatDir = Root + "/Materials";

        private const string RockPath = "Assets/TinySwod/Tiny Swords (Update 010)/Terrain/Water/Rocks/Rocks_0{0}.png";

        [MenuItem("Tools/TinySwod/海面/创建无尽海面")]
        public static void CreateOcean()
        {
            Shader surfaceShader = AssetDatabase.LoadAssetAtPath<Shader>(Root + "/Shaders/OceanSurface.shader");
            Shader sheetShader = AssetDatabase.LoadAssetAtPath<Shader>(Root + "/Shaders/OceanSpriteSheet.shader");

            if (surfaceShader == null || sheetShader == null)
            {
                Debug.LogError("[OceanSetup] 找不到海面 Shader，请检查 Assets/Ocean/Shaders。");
                return;
            }

            if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder(Root, "Materials");

            // 1. Main endless ocean surface: calm blue water (#5A82C2) + sparse white wave marks.
            Material surface = GetOrCreateMaterial(MatDir + "/OceanSurface.mat", surfaceShader);
            surface.SetColor("_WaterDeep", new Color(0.302f, 0.443f, 0.678f, 1f));
            surface.SetColor("_WaterLight", new Color(0.404f, 0.569f, 0.800f, 1f));
            surface.SetColor("_WaveColor", new Color(0.945f, 0.972f, 1.0f, 1f));
            surface.SetFloat("_DepthScale", 0.013f);
            surface.SetFloat("_DepthSpeed", 0.008f);
            surface.SetFloat("_SwellStrength", 0.30f);
            surface.SetFloat("_SwellScale", 0.011f);
            surface.SetFloat("_SwellSpeed", 0.006f);
            surface.SetVector("_WaveCell", new Vector4(2.7f, 1.9f, 0f, 0f));
            surface.SetVector("_WaveSize", new Vector4(0.62f, 0.12f, 0f, 0f));
            surface.SetFloat("_WaveDensity", 0.42f);
            surface.SetFloat("_WaveStrength", 0.95f);
            surface.SetFloat("_WaveDrift", 0.050f);
            surface.SetFloat("_WaveBreath", 1.20f);
            surface.SetFloat("_WaveBreathAmount", 0.18f);
            surface.SetFloat("_WaveSway", 1.60f);
            surface.SetVector("_WaveSwayAmount", new Vector4(0.12f, 0.05f, 0f, 0f));
            surface.SetFloat("_WaveTilt", 0.05f);
            EditorUtility.SetDirty(surface);

            // 2. Rock decals (Rocks_01..04.png: 8 frames of 128x128, full frame).
            Material[] rockMats = new Material[4];
            for (int i = 0; i < 4; i++)
            {
                Texture2D rock = AssetDatabase.LoadAssetAtPath<Texture2D>(string.Format(RockPath, i + 1));
                if (rock == null) continue;
                Material m = GetOrCreateMaterial(MatDir + "/OceanRock_0" + (i + 1) + ".mat", sheetShader);
                m.SetTexture("_MainTex", rock);
                m.SetColor("_Tint", Color.white);
                m.SetFloat("_Columns", 8f);
                m.SetFloat("_Rows", 1f);
                m.SetFloat("_FrameCount", 8f);
                m.SetFloat("_FPS", 2.5f);
                m.SetVector("_CropU", new Vector4(0f, 1f, 0f, 0f));
                m.SetVector("_CropV", new Vector4(0f, 1f, 0f, 0f));
                EditorUtility.SetDirty(m);
                rockMats[i] = m;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // 3. Spawn or reuse the ocean object in the active scene (blue sea + rock decals, no land).
            GameObject oceanGo = GameObject.Find("EndlessOcean");
            if (oceanGo == null)
            {
                oceanGo = new GameObject("EndlessOcean");
                Undo.RegisterCreatedObjectUndo(oceanGo, "创建无尽海面");
            }
            else
            {
                Undo.RecordObject(oceanGo.transform, "Configure Endless Ocean");
            }
            oceanGo.transform.position = new Vector3(0f, 0f, 5f);
            OceanPlane ocean = oceanGo.GetComponent<OceanPlane>();
            if (ocean == null) ocean = oceanGo.AddComponent<OceanPlane>();
            Undo.RecordObject(ocean, "Configure Endless Ocean");
            ocean.surfaceMaterial = surface;
            ocean.spawnDecorations = true;   // rock decals only (foam blocks stay off)
            ocean.foamMaterial = null;
            ocean.rockMaterials = rockMats;
            ocean.sortingOrder = -100;
            ocean.decorCellSize = 3.8f;
            ocean.decorRadius = 16;
            ocean.foamDensity = 0f;
            ocean.rockDensity = 0.20f;
            ocean.clusterEmpty = 0.50f;
            ocean.rockScale = 1.15f;
            ocean.islands = new Vector4[4];  // all disabled: no island shallow halos

            // 4. Remove any sample islands or foam whitecaps left by older versions.
            RemoveSampleIslands();
            RemoveFoamWhitecaps();

            // 5. Match camera clear colour to the water so no edge can ever show.
            Camera cam = Camera.main;
            if (cam != null)
            {
                Undo.RecordObject(cam, "Match Camera Background To Ocean");
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color32(90, 130, 194, 255); // #5A82C2, mid of deep/light water
            }

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log("[OceanSetup] 无尽海面已就绪：平静蓝色水面、稀疏波纹与礁石装饰，运行后可拖动相机查看。");
        }

        [MenuItem("Tools/TinySwod/海面/移除示例岛屿")]
        public static void RemoveSampleIslands()
        {
            int removed = 0;
            for (int i = 1; i <= 8; i++)
            {
                GameObject go = GameObject.Find("SampleIsland_0" + i);
                if (go == null) continue;
                Undo.DestroyObjectImmediate(go);
                removed++;
            }
            if (removed > 0)
            {
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
                Debug.Log("[OceanSetup] 已移除 " + removed + " 个示例岛屿。");
            }
        }

        /// <summary>Removes leftover foam whitecap children from earlier versions. Rocks are kept.</summary>
        [MenuItem("Tools/TinySwod/海面/移除浪花白沫")]
        public static void RemoveFoamWhitecaps()
        {
            int removed = 0;
            foreach (OceanPlane ocean in Object.FindObjectsOfType<OceanPlane>(true))
            {
                for (int i = ocean.transform.childCount - 1; i >= 0; i--)
                {
                    Transform child = ocean.transform.GetChild(i);
                    if (child.name != "OceanWhitecap") continue;
                    Undo.DestroyObjectImmediate(child.gameObject);
                    removed++;
                }
            }
            if (removed > 0)
            {
                EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
                Debug.Log("[OceanSetup] 已移除 " + removed + " 个浪花白沫。");
            }
        }

        private static Material GetOrCreateMaterial(string path, Shader shader)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }
            return mat;
        }
    }
}
