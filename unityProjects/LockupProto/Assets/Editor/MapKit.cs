#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace PCLockdown.EditorTools
{
    /// <summary>Materials, ready-made models and lamps for the map.</summary>
    public static class MapKit
    {
        private const string MaterialFolder = "Assets/Materials/Map";
        private const string TextureFolder = "Assets/Textures/Map";
        private const string MeshFile = "Assets/Models/Map/StationMeshes.asset";

        private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        private static bool hasMeshFile;

        public static void Begin()
        {
            materials.Clear();
            hasMeshFile = false;
            Directory.CreateDirectory(MaterialFolder);
            Directory.CreateDirectory(Path.GetDirectoryName(MeshFile));
            AssetDatabase.DeleteAsset(MeshFile);
            AssetDatabase.Refresh();
        }

        public static void Store(Mesh mesh)
        {
            if (hasMeshFile) AssetDatabase.AddObjectToAsset(mesh, MeshFile);
            else AssetDatabase.CreateAsset(mesh, MeshFile);
            hasMeshFile = true;
        }

        /// <param name="picture">File in Textures/Map. A file with the same name and "_n" gives the bumps.</param>
        /// <param name="metres">How wide the picture is in the world before it repeats. 0 for pictures that fill their frame.</param>
        public static Material Mat(string name, Color color, float smooth = 0.2f, float metal = 0f, string picture = null, float metres = 1f)
        {
            if (materials.TryGetValue(name, out Material m)) return m;
            string path = $"{MaterialFolder}/{name}.mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            Texture2D image = picture != null ? Image(picture) : null;
            Texture2D bumps = picture != null ? Image(picture + "_n") : null;
            m.SetTexture("_BaseMap", image);
            m.SetTexture("_BumpMap", bumps);
            CoreUtils.SetKeyword(m, "_NORMALMAP", bumps != null);
            m.mainTextureScale = metres > 0f ? Vector2.one / metres : Vector2.one;
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            materials[name] = m;
            return m;
        }

        public static Material Glow(string name, Color color, float strength, string picture = null)
        {
            if (materials.TryGetValue(name, out Material m)) return m;
            m = Mat(name, picture != null ? Color.black : color, 0.5f, 0f, picture, 0f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * strength);
            m.SetTexture("_EmissionMap", picture != null ? Image(picture) : null);
            // URP turns _EMISSION off when a scene loads unless this flag is set
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
            return m;
        }

        public static Material Glass(string name, Color color)
        {
            if (materials.TryGetValue(name, out Material m)) return m;
            m = Mat(name, color, 0.92f);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            return m;
        }

        private static Texture2D Image(string name)
        {
            string path = $"{TextureFolder}/{name}.png";
            if (!File.Exists(path)) return null;
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            TextureImporterType type = name.EndsWith("_n") ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importer.textureType != type || importer.anisoLevel != 8)
            {
                importer.textureType = type;
                importer.anisoLevel = 8;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Puts one of the models in the map, standing on the given point. Yaw is the way its front looks (0 is north).</summary>
        /// <param name="file">Path inside Assets/Models, without the ending.</param>
        public static GameObject Model(string file, string name, Transform parent, Vector3 foot, float yaw, float height, bool isSolid = true)
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/{file}.glb");
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
            go.name = name;
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Bounds size = BoundsOf(go);
            go.transform.localScale *= height / size.size.y;
            Bounds bounds = BoundsOf(go);
            if (isSolid)
            {
                BoxCollider box = go.AddComponent<BoxCollider>();
                box.center = go.transform.InverseTransformPoint(bounds.center);
                box.size = go.transform.InverseTransformVector(bounds.size);
            }
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 middle = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            go.transform.SetPositionAndRotation(foot - turn * middle, turn);
            return go;
        }

        public static Bounds BoundsOf(GameObject go)
        {
            Renderer[] renderers = go.GetComponentsInChildren<Renderer>();
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
            return bounds;
        }

        public static Light Lamp(string name, Transform parent, Vector3 position, Color color, float strength, float range, bool isCeilingLamp = false)
        {
            Light light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.position = position;
            light.type = isCeilingLamp ? LightType.Spot : LightType.Point;
            if (isCeilingLamp)
            {
                light.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                light.spotAngle = 165f;
                light.innerSpotAngle = 70f;
            }
            light.color = color;
            light.intensity = strength;
            light.range = range;
            light.shadows = LightShadows.None;
            return light;
        }
    }
}
#endif
