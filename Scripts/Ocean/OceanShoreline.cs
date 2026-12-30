using UnityEngine;

namespace TinySwod.Ocean
{
    /// <summary>
    /// Continuous, outward-expanding surf ring around an island.
    /// Uses ShoreRing_48frames.png: the hand-painted foam strip of the original
    /// Water_FlatGround_#1_(12frames) sheet wrapped into a closed rounded-square
    /// coast, with three staggered concentric crests moving outward at 48 frames / 16 FPS.
    /// One child quad / one draw call per island, no segmented corners.
    /// </summary>
    [ExecuteAlways]
    public class OceanShoreline : MonoBehaviour
    {
        public enum IslandShape { Square, Circle }
        public IslandShape shape = IslandShape.Square;
        public Vector2 islandCenter = Vector2.zero;
        [Tooltip("Half extent of a square island (3 tiles * 0.64 / 2 = 0.96).")]
        public float islandHalfSize = 0.96f;
        public float islandRadius = 3f;
        [Tooltip("World units from the coast to the outer edge of the ring texture (1.20 for the 3x3 sample island).")]
        public float ringMargin = 1.20f;
        [Tooltip("Primary closed-ring surf material (OceanShoreRing.mat).")]
        public Material ringMaterial;
        [Tooltip("Legacy segmented shore materials; used only if ringMaterial is null.")]
        public Material[] waveMaterials;
        [Tooltip("Phase offset in frames when several islands share one material.")]
        public float frameOffset;
        public int sortingOrder = -85;

        private const string ChildName = "SurfRing";
        private static Mesh _quad;
        private Transform _ringRoot;
        private MeshFilter _mf;
        private MeshRenderer _mr;

        private void OnEnable() => Rebuild();

        public void Rebuild()
        {
            Material mat = ringMaterial != null ? ringMaterial
                : (waveMaterials != null && waveMaterials.Length > 0 ? waveMaterials[0] : null);
            if (mat == null) return;

            if (_quad == null)
            {
                _quad = new Mesh { name = "ShoreRingQuad" };
                _quad.vertices = new[]
                {
                    new Vector3(-0.5f, -0.5f, 0), new Vector3(0.5f, -0.5f, 0),
                    new Vector3(0.5f, 0.5f, 0), new Vector3(-0.5f, 0.5f, 0)
                };
                _quad.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
                _quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
                _quad.RecalculateBounds();
            }

            _ringRoot = transform.Find(ChildName);
            if (_ringRoot == null)
            {
                var go = new GameObject(ChildName);
                go.transform.SetParent(transform, false);
                _ringRoot = go.transform;
            }
            _mf = _ringRoot.GetComponent<MeshFilter>();
            if (_mf == null) _mf = _ringRoot.gameObject.AddComponent<MeshFilter>();
            _mr = _ringRoot.GetComponent<MeshRenderer>();
            if (_mr == null) _mr = _ringRoot.gameObject.AddComponent<MeshRenderer>();

            _mf.sharedMesh = _quad;
            _mr.sharedMaterial = mat;
            _mr.sortingOrder = sortingOrder;
            _mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _mr.receiveShadows = false;

            float coastExtent = shape == IslandShape.Square ? islandHalfSize : islandRadius;
            float span = (coastExtent + ringMargin) * 2f;
            _ringRoot.localPosition = new Vector3(islandCenter.x, islandCenter.y, 0f);
            _ringRoot.localRotation = Quaternion.identity;
            _ringRoot.localScale = new Vector3(span, span, 1f);

            if (!Mathf.Approximately(frameOffset, 0f))
            {
                var mpb = new MaterialPropertyBlock();
                mpb.SetFloat("_FrameOffset", frameOffset);
                _mr.SetPropertyBlock(mpb);
            }
            else
            {
                _mr.SetPropertyBlock(null);
            }
        }
    }
}
