using System;
using System.Collections.Generic;
using UnityEngine;

namespace TinySwod.World
{
    /// <summary>
    /// 一座岛屿的完整定义。世界地图与海面（OceanPlane）共用这一份数据。
    /// </summary>
    [Serializable]
    public class WorldIsland
    {
        public string id;
        public string displayName;
        [TextArea(2, 4)] public string description;

        [Header("世界坐标")]
        [Tooltip("岛屿中心在 2D 世界中的坐标，与 OceanPlane.islands.xy 对应")]
        public Vector2 worldCenter;
        [Tooltip("岛屿半尺寸，与 OceanPlane.islands.z 对应")]
        public float halfSize = 4f;

        [Header("世界地图")]
        [Tooltip("在世界地图中的归一化位置，范围 0..1")]
        [Range(0f, 1f)] public float mapX = 0.5f;
        [Range(0f, 1f)] public float mapY = 0.5f;
        public Sprite icon;

        [Header("岛屿内容")]
        [Tooltip("由 Excel 表 assetPath 导入后自动解析；「前往」该岛时实例化到 worldCenter")]
        public GameObject prefab;

        [Header("状态")]
        public bool unlocked = true;
        public bool visited;

        public Vector2 MapPosition => new Vector2(mapX, mapY);

        public WorldIsland Clone()
        {
            return new WorldIsland
            {
                id = id,
                displayName = displayName,
                description = description,
                worldCenter = worldCenter,
                halfSize = halfSize,
                mapX = mapX,
                mapY = mapY,
                icon = icon,
                prefab = prefab,
                unlocked = unlocked,
                visited = visited
            };
        }
    }

    /// <summary>
    /// 世界系统的权威数据源：所有岛屿在此配置，世界地图与无尽海面都从它读取。
    /// 通过 Assets > Create > TinySwod > 世界数据 创建。
    /// </summary>
    [CreateAssetMenu(menuName = "TinySwod/世界数据", fileName = "WorldData")]
    public class WorldData : ScriptableObject
    {
        public List<WorldIsland> islands = new List<WorldIsland>();

        /// <summary>
        /// 转换成 OceanPlane.islands 使用的 Vector4[]：xy=中心, z=半尺寸, w=启用。
        /// OceanPlane 的 islands 数组固定为 4 个槽位，超出部分会被忽略。
        /// </summary>
        public Vector4[] ToOceanIslands(int capacity = 4)
        {
            var result = new Vector4[capacity];
            for (int i = 0; i < capacity && i < islands.Count; i++)
            {
                var isl = islands[i];
                result[i] = new Vector4(isl.worldCenter.x, isl.worldCenter.y, isl.halfSize, 1f);
            }
            return result;
        }

        public WorldIsland Find(string id)
        {
            return islands.Find(i => i.id == id);
        }
    }
}
