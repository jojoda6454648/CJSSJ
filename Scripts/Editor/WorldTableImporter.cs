using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Xml;
using UnityEditor;
using UnityEngine;

namespace TinySwod.World
{
    /// <summary>
    /// 从 Excel (.xlsx) / CSV 配置表导入岛屿数据到 WorldData.asset。
    /// 零第三方依赖：.xlsx 通过 .NET 自带的 ZipArchive + XmlDocument 解析。
    ///
    /// 默认表路径：Assets/TinySwod/Data/Islands.xlsx
    /// 菜单：Tools > TinySwod > 世界 > 从Excel导入岛屿表
    ///
    /// 表头列名：
    /// id | displayName | description | worldCenterX | worldCenterY | halfSize |
    /// mapX | mapY | icon | unlocked | visited | assetPath
    /// </summary>
    public static class WorldTableImporter
    {
        public const string DefaultTablePath = "Assets/TinySwod/Data/Islands.xlsx";
        public const string DataAssetPath = "Assets/TinySwod/Data/WorldData.asset";
        public const string IslandAssetFolder = "Assets/TinySwod/Islands";

        /// <summary>岛屿编辑器保存 Prefab 的默认路径：<id>.prefab</summary>
        public static string GetDefaultIslandPrefabPath(string id)
        {
            return IslandAssetFolder + "/" + id + ".prefab";
        }

        static readonly string[] RequiredColumns =
        {
            "id", "displayName", "worldCenterX", "worldCenterY", "halfSize", "mapX", "mapY"
        };

        [MenuItem("Tools/TinySwod/世界/从Excel导入岛屿表")]
        public static void MenuImport()
        {
            ImportFromTable(true);
        }

        /// <summary>读取配置表并覆盖 WorldData.asset 中的 islands 列表。</summary>
        public static bool ImportFromTable(bool verbose = true)
        {
            string path = DefaultTablePath;
            if (!File.Exists(path))
            {
                Debug.LogError("[WorldTable] 找不到配置表：" + path);
                return false;
            }

            List<Dictionary<string, string>> rows;
            try
            {
                rows = path.EndsWith(".csv", StringComparison.OrdinalIgnoreCase)
                    ? ReadCsv(path)
                    : ReadXlsx(path);
            }
            catch (Exception e)
            {
                Debug.LogError("[WorldTable] 解析失败：" + e.Message);
                return false;
            }

            if (rows == null || rows.Count == 0)
            {
                Debug.LogError("[WorldTable] 配置表没有数据行（第一行需为表头）。");
                return false;
            }

            foreach (string col in RequiredColumns)
            {
                if (!rows[0].ContainsKey(col))
                {
                    Debug.LogError("[WorldTable] 表头缺少必需列：" + col);
                    return false;
                }
            }

            WorldData data = LoadOrCreateData();
            var islands = new List<WorldIsland>();
            for (int i = 1; i < rows.Count; i++)
            {
                var row = rows[i];
                string id = Get(row, "id");
                if (string.IsNullOrEmpty(id)) continue;

                try
                {
                    islands.Add(new WorldIsland
                    {
                        id = id,
                        displayName = Get(row, "displayName"),
                        description = Get(row, "description"),
                        worldCenter = new Vector2(Float(row, "worldCenterX"), Float(row, "worldCenterY")),
                        halfSize = Float(row, "halfSize"),
                        mapX = Mathf.Clamp01(Float(row, "mapX")),
                        mapY = Mathf.Clamp01(Float(row, "mapY")),
                        icon = LoadIcon(Get(row, "icon")),
                        prefab = LoadPrefab(Get(row, "assetPath"), id),
                        unlocked = Bool(row, "unlocked", true),
                        visited = Bool(row, "visited", false)
                    });
                }
                catch (Exception e)
                {
                    Debug.LogError("[WorldTable] 第 " + (i + 1) + " 行解析失败：" + e.Message);
                    return false;
                }
            }

            data.islands = islands;
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            SyncScene();

            if (verbose)
                Debug.Log("[WorldTable] 已从 " + path + " 导入 " + islands.Count + " 座岛屿 -> " + DataAssetPath);
            return true;
        }

        static WorldData LoadOrCreateData()
        {
            WorldData data = AssetDatabase.LoadAssetAtPath<WorldData>(DataAssetPath);
            if (data != null) return data;

            data = ScriptableObject.CreateInstance<WorldData>();
            data.islands = new List<WorldIsland>();
            AssetDatabase.CreateAsset(data, DataAssetPath);
            AssetDatabase.SaveAssets();
            return data;
        }

        static void SyncScene()
        {
            WorldMapController controller = UnityEngine.Object.FindObjectOfType<WorldMapController>();
            if (controller == null) return;
            if (controller.worldData == null ||
                AssetDatabase.GetAssetPath(controller.worldData) != DataAssetPath)
                controller.worldData = AssetDatabase.LoadAssetAtPath<WorldData>(DataAssetPath);
            controller.SyncOcean();
            if (EditorApplication.isPlaying) controller.RebuildMap();
            EditorUtility.SetDirty(controller);
        }

        static Sprite LoadIcon(string value)
        {
            if (string.IsNullOrEmpty(value)) return null;
            string path = value.Trim();
            if (path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
                return AssetDatabase.LoadAssetAtPath<Sprite>(path);

            string[] guids = AssetDatabase.FindAssets("t:Sprite " + path);
            return guids.Length > 0
                ? AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guids[0]))
                : null;
        }

        /// <summary>
        /// 按 assetPath 加载岛屿 Prefab；留空时自动回退到约定路径 Islands/&lt;id&gt;.prefab。
        /// 这样用岛屿编辑器按 id 保存后，无需手动改表即可关联。
        /// </summary>
        static GameObject LoadPrefab(string assetPath, string id)
        {
            string path = string.IsNullOrEmpty(assetPath)
                ? GetDefaultIslandPrefabPath(id)
                : assetPath.Trim();
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null && !string.IsNullOrEmpty(assetPath))
                Debug.LogWarning("[WorldTable] 岛屿 " + id + " 的 Prefab 尚未创建：" + path + "（用岛屿编辑器保存后自动关联）");
            return prefab;
        }

        static string Get(Dictionary<string, string> row, string key)
        {
            return row.TryGetValue(key, out string value) ? value.Trim() : "";
        }

        static float Float(Dictionary<string, string> row, string key)
        {
            string s = Get(row, key);
            return string.IsNullOrEmpty(s) ? 0f
                : float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        static bool Bool(Dictionary<string, string> row, string key, bool fallback)
        {
            string s = Get(row, key).ToLowerInvariant();
            if (string.IsNullOrEmpty(s)) return fallback;
            return s == "true" || s == "1" || s == "yes" || s == "是";
        }

        // ---------- .xlsx 解析（OOXML = zip + xml） ----------

        static List<Dictionary<string, string>> ReadXlsx(string path)
        {
            var rawRows = new List<Dictionary<int, string>>();
            using (ZipArchive zip = new ZipArchive(File.OpenRead(path), ZipArchiveMode.Read))
            {
                List<string> shared = ReadSharedStrings(zip);
                string sheetPath = ResolveFirstSheetPath(zip);
                ZipArchiveEntry entry = zip.GetEntry(sheetPath);
                if (entry == null) throw new Exception("找不到工作表：" + sheetPath);

                var doc = new XmlDocument();
                using (Stream stream = entry.Open()) doc.Load(stream);

                var ns = new XmlNamespaceManager(doc.NameTable);
                ns.AddNamespace("m", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
                ns.AddNamespace("r", "http://schemas.openxmlformats.org/officeDocument/2006/relationships");

                XmlNodeList rowNodes = doc.SelectNodes("//m:sheetData/m:row", ns);
                if (rowNodes == null) return new List<Dictionary<string, string>>();

                foreach (XmlNode rowNode in rowNodes)
                {
                    var cells = new Dictionary<int, string>();
                    foreach (XmlNode cell in rowNode.SelectNodes("m:c", ns))
                    {
                        string cellRef = cell.Attributes["r"] != null ? cell.Attributes["r"].Value : "";
                        int col = ColumnIndex(cellRef);
                        if (col < 0) continue;

                        string type = cell.Attributes["t"] != null ? cell.Attributes["t"].Value : "";
                        string value;
                        if (type == "inlineStr")
                        {
                            var sb = new StringBuilder();
                            foreach (XmlNode t in cell.SelectNodes(".//m:t", ns)) sb.Append(t.InnerText);
                            value = sb.ToString();
                        }
                        else
                        {
                            XmlNode v = cell.SelectSingleNode("m:v", ns);
                            value = v != null ? v.InnerText : "";
                            if (type == "s" && !string.IsNullOrEmpty(value))
                            {
                                int idx = int.Parse(value, CultureInfo.InvariantCulture);
                                value = idx >= 0 && idx < shared.Count ? shared[idx] : "";
                            }
                        }
                        cells[col] = value;
                    }
                    rawRows.Add(cells);
                }
            }

            var result = new List<Dictionary<string, string>>();
            if (rawRows.Count == 0) return result;
            var header = rawRows[0];
            for (int r = 1; r < rawRows.Count; r++)
            {
                var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var kv in rawRows[r])
                {
                    if (header.TryGetValue(kv.Key, out string name) && !string.IsNullOrEmpty(name))
                        dict[name.Trim()] = kv.Value;
                }
                result.Add(dict);
            }
            return result;
        }

        static List<string> ReadSharedStrings(ZipArchive zip)
        {
            var list = new List<string>();
            ZipArchiveEntry entry = zip.GetEntry("xl/sharedStrings.xml");
            if (entry == null) return list;

            var doc = new XmlDocument();
            using (Stream stream = entry.Open()) doc.Load(stream);
            var ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("m", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");

            foreach (XmlNode si in doc.SelectNodes("//m:si", ns))
            {
                var sb = new StringBuilder();
                foreach (XmlNode t in si.SelectNodes(".//m:t", ns)) sb.Append(t.InnerText);
                list.Add(sb.ToString());
            }
            return list;
        }

        static string ResolveFirstSheetPath(ZipArchive zip)
        {
            ZipArchiveEntry wb = zip.GetEntry("xl/workbook.xml");
            ZipArchiveEntry rels = zip.GetEntry("xl/_rels/workbook.xml.rels");
            if (wb != null && rels != null)
            {
                var ns = new XmlNamespaceManager(new NameTable());
                ns.AddNamespace("m", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
                ns.AddNamespace("r", "http://schemas.openxmlformats.org/officeDocument/2006/relationships");
                ns.AddNamespace("p", "http://schemas.openxmlformats.org/package/2006/relationships");

                var wbDoc = new XmlDocument();
                using (Stream s = wb.Open()) wbDoc.Load(s);
                XmlNode sheet = wbDoc.SelectSingleNode("//m:sheets/m:sheet[1]", ns);
                string rid = sheet != null && sheet.Attributes["r:id"] != null
                    ? sheet.Attributes["r:id"].Value : "";

                if (!string.IsNullOrEmpty(rid))
                {
                    var relDoc = new XmlDocument();
                    using (Stream s = rels.Open()) relDoc.Load(s);
                    XmlNode rel = relDoc.SelectSingleNode("//p:Relationship[@Id='" + rid + "']", ns);
                    string target = rel != null && rel.Attributes["Target"] != null
                        ? rel.Attributes["Target"].Value : "";
                    if (!string.IsNullOrEmpty(target))
                    {
                        string full = target.StartsWith("/", StringComparison.Ordinal)
                            ? target.TrimStart('/')
                            : "xl/" + target;
                        if (zip.GetEntry(full) != null) return full;
                    }
                }
            }
            return "xl/worksheets/sheet1.xml";
        }

        static int ColumnIndex(string cellRef)
        {
            int index = 0;
            foreach (char ch in cellRef)
            {
                char c = char.ToUpperInvariant(ch);
                if (c < 'A' || c > 'Z') break;
                index = index * 26 + (c - 'A' + 1);
            }
            return index - 1;
        }

        // ---------- CSV 备选解析 ----------

        static List<Dictionary<string, string>> ReadCsv(string path)
        {
            var result = new List<Dictionary<string, string>>();
            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            if (lines.Length == 0) return result;

            string[] header = SplitCsvLine(lines[0]);
            for (int i = 1; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i])) continue;
                string[] values = SplitCsvLine(lines[i]);
                var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                for (int c = 0; c < header.Length && c < values.Length; c++)
                    dict[header[c].Trim()] = values[c];
                result.Add(dict);
            }
            return result;
        }

        static string[] SplitCsvLine(string line)
        {
            var parts = new List<string>();
            var sb = new StringBuilder();
            bool inQuotes = false;
            for (int i = 0; i < line.Length; i++)
            {
                char ch = line[i];
                if (ch == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                    else inQuotes = !inQuotes;
                }
                else if (ch == ',' && !inQuotes) { parts.Add(sb.ToString()); sb.Clear(); }
                else sb.Append(ch);
            }
            parts.Add(sb.ToString());
            return parts.ToArray();
        }
    }

    /// <summary>修改并保存 Islands.xlsx 后自动重新导入，无需手动点菜单。</summary>
    public class WorldTablePostprocessor : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets,
                                           string[] movedAssets, string[] movedFromAssetPaths)
        {
            foreach (string path in importedAssets)
            {
                if (path == WorldTableImporter.DefaultTablePath)
                    WorldTableImporter.ImportFromTable(false);
            }
        }
    }
}
