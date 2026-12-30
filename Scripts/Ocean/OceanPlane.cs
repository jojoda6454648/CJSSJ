using System.Collections.Generic;
using UnityEngine;

namespace TinySwod.Ocean
{
    /// <summary>
    /// Endless 2D top-down ocean for the Tiny Swords art style.
    ///
    ///  - One camera-following quad carries OceanSurface.shader; the shader evaluates
    ///    everything in WORLD SPACE, so the sea is seamless and effectively infinite.
    ///    The surface itself paints the calm blue water and the sparse white wave marks.
    ///  - Rock decals (Rocks_01..04.png) are pooled on a deterministic world grid around
    ///    the camera, grouped in 2x2 clusters so they leave wide open water between them.
    ///  - Up to 4 optional islands can be registered (xy = centre, z = half size, w = 1).
    ///
    /// 通过 Tools &gt; TinySwod &gt; 海面 &gt; 创建无尽海面 挂载。
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class OceanPlane : MonoBehaviour
    {
        [Header("Surface")]
        public float planeSize = 400f;
        public bool followCamera = true;
        public Material surfaceMaterial;
        public int sortingOrder = -100;
        [Tooltip("xy = island centre, z = half extent, w = enabled. Drives shallow water in the shader.")]
        public Vector4[] islands = new Vector4[0];

        [Header("Decorations (existing sprite sheets)")]
        [Tooltip("Spawn animated rock decals around the camera in Play Mode.")]
        public bool spawnDecorations = true;
        [Tooltip("Legacy field kept for serialization compatibility. Foam whitecap decals are no longer spawned.")]
        public Material foamMaterial;
        public Material[] rockMaterials;
        public float decorCellSize = 3.8f;
        public int decorRadius = 16;
        [Tooltip("Legacy field kept for serialization compatibility. Foam whitecap decals are no longer spawned.")]
        [Range(0f, 1f)] public float foamDensity = 0f;
        [Range(0f, 1f)] public float rockDensity = 0.20f;
        [Tooltip("Fraction of 2x2 clusters that stay empty open water.")]
        [Range(0f, 1f)] public float clusterEmpty = 0.50f;
        public float foamScale = 1.15f;
        public float rockScale = 1.15f;

        private MeshRenderer _surfaceRenderer;
        private Mesh _surfaceMesh;
        private Mesh _quadMesh;
        private readonly Dictionary<Vector2Int, Decal> _decals = new Dictionary<Vector2Int, Decal>();
        private Vector2Int _centerCell = new Vector2Int(int.MinValue, int.MinValue);
        private MaterialPropertyBlock _decalMpb;
        private MaterialPropertyBlock _surfaceMpb;

        private struct Decal
        {
            public GameObject go;
            public MeshRenderer renderer;
            public byte kind; // 0 = empty, 2..5 = rock variants (foam whitecaps removed)
        }

        private void OnEnable()
        {
            _decalMpb = new MaterialPropertyBlock();
            _surfaceMpb = new MaterialPropertyBlock();
            PurgeFoamWhitecaps();
            BuildSurfaceMesh();
            ApplySurface();
        }

        private void OnDisable()
        {
            ClearDecals();
            if (_surfaceMesh != null)
            {
                if (Application.isPlaying) Destroy(_surfaceMesh);
                else DestroyImmediate(_surfaceMesh);
                _surfaceMesh = null;
            }
            if (_quadMesh != null)
            {
                if (Application.isPlaying) Destroy(_quadMesh);
                else DestroyImmediate(_quadMesh);
                _quadMesh = null;
            }
        }

        private void BuildSurfaceMesh()
        {
            float h = planeSize * 0.5f;
            if (_surfaceMesh != null)
            {
                if (Application.isPlaying) Destroy(_surfaceMesh);
                else DestroyImmediate(_surfaceMesh);
            }
            _surfaceMesh = new Mesh { name = "EndlessOceanQuad" };
            _surfaceMesh.vertices = new[]
            {
                new Vector3(-h, -h, 0), new Vector3(h, -h, 0),
                new Vector3(h, h, 0), new Vector3(-h, h, 0)
            };
            _surfaceMesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            _surfaceMesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            _surfaceMesh.RecalculateBounds();

            GetComponent<MeshFilter>().sharedMesh = _surfaceMesh;
            _surfaceRenderer = GetComponent<MeshRenderer>();
        }

        private void ApplySurface()
        {
            if (_surfaceRenderer == null) _surfaceRenderer = GetComponent<MeshRenderer>();
            if (surfaceMaterial != null) _surfaceRenderer.sharedMaterial = surfaceMaterial;
            _surfaceRenderer.sortingOrder = sortingOrder;
            _surfaceRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _surfaceRenderer.receiveShadows = false;

            if (surfaceMaterial != null && surfaceMaterial.HasProperty("_Island0"))
            {
                _surfaceRenderer.GetPropertyBlock(_surfaceMpb);
                for (int i = 0; i < 4; i++)
                {
                    Vector4 v = (islands != null && i < islands.Length) ? islands[i] : Vector4.zero;
                    _surfaceMpb.SetVector("_Island" + i, v);
                }
                _surfaceRenderer.SetPropertyBlock(_surfaceMpb);
            }
        }

        private void LateUpdate()
        {
            ApplySurface();

            if (followCamera)
            {
                Camera cam = Camera.main;
                if (cam != null)
                {
                    Vector3 p = cam.transform.position;
                    transform.position = new Vector3(p.x, p.y, transform.position.z);
                }
            }

            // Rock decals are pooled around the camera while playing; edit mode stays clean.
            if (Application.isPlaying && spawnDecorations) RefreshDecorations();
            else if (_decals.Count > 0) ClearDecals();
        }

        private void RefreshDecorations()
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 camPos = cam.transform.position;
            Vector2Int center = new Vector2Int(
                Mathf.FloorToInt(camPos.x / decorCellSize),
                Mathf.FloorToInt(camPos.y / decorCellSize));
            if (center == _centerCell) return;
            _centerCell = center;

            var wanted = new HashSet<Vector2Int>();
            for (int gy = center.y - decorRadius; gy <= center.y + decorRadius; gy++)
            {
                for (int gx = center.x - decorRadius; gx <= center.x + decorRadius; gx++)
                {
                    Vector2Int cell = new Vector2Int(gx, gy);
                    byte kind = PickDecoration(cell);
                    if (kind == 0) continue;
                    wanted.Add(cell);
                    if (!_decals.TryGetValue(cell, out Decal d) || d.kind != kind)
                    {
                        if (d.go != null) ReleaseDecal(cell);
                        CreateDecal(cell, kind);
                    }
                }
            }

            var keys = new List<Vector2Int>(_decals.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                if (!wanted.Contains(keys[i])) ReleaseDecal(keys[i]);
            }
        }

        /// <summary>
        /// Foam whitecap decals (the pale swirls from Foam.png) were removed for good. Destroy any
        /// that may still exist in the scene or in a running Play session with stale serialized data.
        /// </summary>
        public void PurgeFoamWhitecaps()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (child == null) continue;
                string n = child.name;
                if (n != "OceanWhitecap" && !n.StartsWith("OceanWhitecap")) continue;
                if (Application.isPlaying) Destroy(child.gameObject);
                else DestroyImmediate(child.gameObject);
            }
        }

        private byte PickDecoration(Vector2Int cell)
        {
            // Small 2x2 reef clusters leave wide open water between them.
            Vector2Int cluster = new Vector2Int(Mathf.FloorToInt(cell.x / 2f), Mathf.FloorToInt(cell.y / 2f));
            if ((Hash(cluster.x, cluster.y, 1005) & 0xFFFF) / 65535f > clusterEmpty) return 0;
            float r = (Hash(cell.x, cell.y, 1337) & 0xFFFF) / 65535f;
            // Rocks only - foam whitecap swirls are never spawned.
            if (rockMaterials != null && rockMaterials.Length > 0 && r < rockDensity)
            {
                return (byte)(2 + ((Hash(cell.x, cell.y, 991) & 0x7FFFFFFF) % rockMaterials.Length));
            }
            return 0;
        }

        private static int Hash(int x, int y, int seed)
        {
            unchecked
            {
                int n = x * 374761393 + y * 668265263 + seed * 1442695041;
                n = (n ^ (n >> 13)) * 1274126177;
                return n ^ (n >> 16);
            }
        }

        private void CreateDecal(Vector2Int cell, byte kind)
        {
            Material mat = rockMaterials[kind - 2];
            if (mat == null) return;

            if (_quadMesh == null)
            {
                _quadMesh = new Mesh { name = "OceanDecalQuad" };
                _quadMesh.vertices = new[]
                {
                    new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0),
                    new Vector3(0.5f, 0.5f, 0), new Vector3(-0.5f, 0.5f, 0)
                };
                _quadMesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
                _quadMesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                _quadMesh.RecalculateBounds();
            }

            float jitterX = ((Hash(cell.x, cell.y, 21) & 0xFF) / 255f - 0.5f) * decorCellSize * 0.55f;
            float jitterY = ((Hash(cell.x, cell.y, 47) & 0xFF) / 255f - 0.5f) * decorCellSize * 0.55f;
            float scale = rockScale;
            float zOffset = -0.01f;

            var go = new GameObject("OceanRock");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(cell.x * decorCellSize + jitterX, cell.y * decorCellSize + jitterY, zOffset);
            go.transform.localScale = new Vector3(scale, scale, 1f);

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = _quadMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.sortingOrder = sortingOrder + 1;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            float phase = (Hash(cell.x, cell.y, 7) & 0xFF) / 255f * 8f;
            _decalMpb.Clear();
            _decalMpb.SetFloat("_FrameOffset", phase);
            mr.SetPropertyBlock(_decalMpb);

            _decals[cell] = new Decal { go = go, renderer = mr, kind = kind };
        }

        private void ReleaseDecal(Vector2Int cell)
        {
            if (!_decals.TryGetValue(cell, out Decal d)) return;
            if (d.go != null)
            {
                if (Application.isPlaying) Destroy(d.go);
                else DestroyImmediate(d.go);
            }
            _decals.Remove(cell);
        }

        private void ClearDecals()
        {
            var keys = new List<Vector2Int>(_decals.Keys);
            for (int i = 0; i < keys.Count; i++) ReleaseDecal(keys[i]);
        }
    }
}
