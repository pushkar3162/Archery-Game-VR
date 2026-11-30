using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

// Editor tool: scatters scenery (trees, rocks, bushes) around the range.
// 1) Right-click the component header -> Auto Fill From Pack  (finds the pack's prefabs for you)
// 2) Right-click the component header -> Generate
// Change the seed for a different layout. Keeps the range clear and objects spaced apart.
public class EnvironmentScatter : MonoBehaviour
{
    [System.Serializable]
    public class Layer
    {
        public string name = "Trees";
        public GameObject[] prefabs;
        public int count = 30;
        [Tooltip("Multiply the prefab's own scale by this (use it if the models come in too small)")]
        public float baseScale = 1f;
        [Tooltip("Random size variation (min, max)")]
        public Vector2 scaleRange = new Vector2(0.85f, 1.25f);
        [Tooltip("Minimum gap to any other scattered object (m)")]
        public float minSpacing = 4f;
    }

    [Tooltip("Part of the folder name of the asset pack to pull prefabs from")]
    [SerializeField] string packKeyword = "PolyNature";

    [SerializeField] Layer[] layers;

    [Header("Area to fill (x, z in metres)")]
    [SerializeField] Vector2 areaMin = new Vector2(-45f, -20f);
    [SerializeField] Vector2 areaMax = new Vector2(45f, 65f);

    [Header("Keep this rectangle empty (the range + a margin)")]
    [SerializeField] Vector2 keepClearMin = new Vector2(-11f, -4f);
    [SerializeField] Vector2 keepClearMax = new Vector2(11f, 38f);

    [SerializeField] int seed = 42;

#if UNITY_EDITOR
    [ContextMenu("Auto Fill From Pack")]
    void AutoFill()
    {
        var trees = new List<GameObject>();
        var rocks = new List<GameObject>();
        var bushes = new List<GameObject>();
        var other = new List<GameObject>();
        string key = packKeyword.ToLowerInvariant();

        // look for prefabs first; if the pack only has models, use those instead
        List<string> paths = FindPaths("t:Prefab", key);
        if (paths.Count == 0) paths = FindPaths("t:Model", key);

        foreach (string path in paths)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null) continue;
            string n = go.name.ToLowerInvariant();
            if (Has(n, "tree", "pine", "birch", "oak", "palm", "fir", "spruce", "conifer")) trees.Add(go);
            else if (Has(n, "rock", "stone", "boulder", "pebble", "cliff")) rocks.Add(go);
            else if (Has(n, "bush", "plant", "grass", "flower", "fern", "shrub", "mushroom", "stump", "log", "weed")) bushes.Add(go);
            else other.Add(go);
        }

        layers = new[]
        {
            new Layer { name = "Trees",  prefabs = trees.ToArray(),  count = 35, baseScale = 1f, scaleRange = new Vector2(0.85f, 1.25f), minSpacing = 4f },
            new Layer { name = "Rocks",  prefabs = rocks.ToArray(),  count = 15, baseScale = 1f, scaleRange = new Vector2(0.8f, 1.5f),   minSpacing = 2f },
            new Layer { name = "Bushes", prefabs = bushes.ToArray(), count = 25, baseScale = 1f, scaleRange = new Vector2(0.8f, 1.3f),   minSpacing = 1.5f },
            new Layer { name = "Other",  prefabs = other.ToArray(),  count = 10, baseScale = 1f, scaleRange = new Vector2(0.9f, 1.2f),   minSpacing = 3f },
        };
        EditorUtility.SetDirty(this);

        Debug.Log($"[EnvironmentScatter] Found {paths.Count} assets in '{packKeyword}'.\n" +
                  $"Trees ({trees.Count}): {Names(trees)}\n" +
                  $"Rocks ({rocks.Count}): {Names(rocks)}\n" +
                  $"Bushes ({bushes.Count}): {Names(bushes)}\n" +
                  $"Other ({other.Count}): {Names(other)}");
        if (paths.Count == 0)
            Debug.LogWarning($"[EnvironmentScatter] Nothing found. Check the pack folder name contains '{packKeyword}'.");
    }

    // One-click presets so you don't have to type the numbers in by hand.
    [ContextMenu("Setup Inner Forest")]
    void SetupInner()
    {
        areaMin = new Vector2(-45f, -20f);  areaMax = new Vector2(45f, 65f);
        keepClearMin = new Vector2(-11f, -4f); keepClearMax = new Vector2(11f, 38f);
        seed = 42;
        AutoFill();   // trees 35, rocks 15, bushes 25, other 10
        EditorUtility.SetDirty(this);
        Debug.Log("[EnvironmentScatter] Inner forest preset set. Now right-click -> Generate.");
    }

    [ContextMenu("Setup Outer Ring")]
    void SetupOuter()
    {
        areaMin = new Vector2(-130f, -90f); areaMax = new Vector2(130f, 170f);
        keepClearMin = new Vector2(-45f, -20f); keepClearMax = new Vector2(45f, 65f);  // = the inner forest
        seed = 99;
        AutoFill();
        foreach (var layer in layers)
        {
            if (layer.name == "Trees") { layer.count = 90; layer.minSpacing = 9f; layer.baseScale = 1.3f; }
            else layer.count = 0;   // small stuff is invisible that far away, skip it
        }
        EditorUtility.SetDirty(this);
        Debug.Log("[EnvironmentScatter] Outer ring preset set. Now right-click -> Generate.");
    }

    static List<string> FindPaths(string filter, string key)
    {
        var list = new List<string>();
        foreach (string guid in AssetDatabase.FindAssets(filter))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (path.ToLowerInvariant().Contains(key)) list.Add(path);
        }
        return list;
    }

    static bool Has(string s, params string[] keys)
    {
        foreach (string k in keys) if (s.Contains(k)) return true;
        return false;
    }

    static string Names(List<GameObject> list)
    {
        var names = new List<string>();
        foreach (var g in list) names.Add(g.name);
        return names.Count == 0 ? "-" : string.Join(", ", names);
    }
#endif

    [ContextMenu("Generate")]
    void Generate()
    {
        Clear();
        if (layers == null) return;
        var rng = new System.Random(seed);     // same seed = same layout every time
        var placed = new List<Vector3>();

        foreach (var layer in layers)
        {
            if (layer.prefabs == null || layer.prefabs.Length == 0 || layer.count <= 0) continue;

            Transform group = new GameObject(layer.name).transform;
            group.SetParent(transform, false);

            int made = 0, tries = 0;
            while (made < layer.count && tries < layer.count * 60)
            {
                tries++;
                float x = Mathf.Lerp(areaMin.x, areaMax.x, (float)rng.NextDouble());
                float z = Mathf.Lerp(areaMin.y, areaMax.y, (float)rng.NextDouble());

                // skip anything inside the range
                if (x > keepClearMin.x && x < keepClearMax.x && z > keepClearMin.y && z < keepClearMax.y) continue;

                // skip if too close to something already placed
                Vector3 pos = new Vector3(x, 0f, z);
                bool tooClose = false;
                foreach (var p in placed)
                    if ((p - pos).sqrMagnitude < layer.minSpacing * layer.minSpacing) { tooClose = true; break; }
                if (tooClose) continue;

                GameObject prefab = layer.prefabs[rng.Next(layer.prefabs.Length)];
                if (prefab == null) continue;

                GameObject go;
#if UNITY_EDITOR
                go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);   // keeps the prefab link
#else
                go = Instantiate(prefab, group);
#endif
                go.transform.position = pos;
                go.transform.rotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                float s = Mathf.Max(0.01f, layer.baseScale) * Mathf.Lerp(layer.scaleRange.x, layer.scaleRange.y, (float)rng.NextDouble());
                if (s <= 0f) s = 1f;
                go.transform.localScale = prefab.transform.localScale * s;

                // static = can be batched and lightmapped (cheaper on Quest)
                foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;

                placed.Add(pos);
                made++;
            }
            Debug.Log($"[EnvironmentScatter] {layer.name}: placed {made}/{layer.count}");
        }
#if UNITY_EDITOR
        EditorSceneManager.MarkSceneDirty(gameObject.scene);   // so Ctrl+S saves it
#endif
    }

    [ContextMenu("Clear")]
    void Clear()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
            DestroyImmediate(transform.GetChild(i).gameObject);
#if UNITY_EDITOR
        EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }

    // draws the fill area (green) and the keep-clear area (red) in the Scene view
    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.3f, 0.9f, 0.4f, 0.6f);
        DrawRect(areaMin, areaMax);
        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.8f);
        DrawRect(keepClearMin, keepClearMax);
    }

    static void DrawRect(Vector2 min, Vector2 max)
    {
        Vector3 c = new Vector3((min.x + max.x) / 2f, 0.1f, (min.y + max.y) / 2f);
        Vector3 size = new Vector3(max.x - min.x, 0.1f, max.y - min.y);
        Gizmos.DrawWireCube(c, size);
    }
}
