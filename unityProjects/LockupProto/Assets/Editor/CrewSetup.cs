#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using PCLockdown.Core;

namespace PCLockdown.EditorTools
{
    /// <summary>
    /// Turns the figures made in Blender (Tools/characters in the repository) into prefabs and lists them in the crew catalog.
    /// Run it after new figures were exported. Nothing in the scene changes, because the scene uses the prefabs.
    /// </summary>
    public static class CrewSetup
    {
        public const string CatalogPath = "Assets/Data/CrewCatalog.asset";
        private const string ModelFolder = "Assets/Models/Characters/Crew";
        private const string PrefabFolder = "Assets/Prefabs/Crew";
        private const string MaterialPath = "Assets/Materials/Crew.mat";
        // How much of the screen's height a figure fills when the next lighter version takes over
        private static readonly float[] LodHeights = { 0.34f, 0.12f, 0.004f };

        [MenuItem("Tools/WHO BROKE IT?/Update Crew Figures")]
        public static void Build()
        {
            Directory.CreateDirectory(PrefabFolder);
            Material material = MakeMaterial();
            GameObject[] everyday = MakeFigures(CrewTheme.Everyday, material);
            GameObject[] workshop = MakeFigures(CrewTheme.Workshop, material);

            CrewCatalog catalog = AssetDatabase.LoadAssetAtPath<CrewCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<CrewCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            catalog.Fill(everyday, workshop);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log($"[CrewSetup] Made {everyday.Length + workshop.Length} crew figures.");
        }

        // All figures share one material: their colours are fields of one small picture
        private static Material MakeMaterial()
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{ModelFolder}/CrewColours.png"));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 1f);
            material.SetFloat("_SmoothnessTextureChannel", 1f);
            material.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            EditorUtility.SetDirty(material);
            return material;
        }

        private static GameObject[] MakeFigures(CrewTheme theme, Material material)
        {
            GameObject[] figures = new GameObject[PCPanicConfig.MaxPlayers];
            for (int i = 0; i < figures.Length; i++)
            {
                string figureName = $"{theme}{i:00}";
                GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelFolder}/{figureName}.fbx");
                GameObject figure = Object.Instantiate(model);
                figure.name = figureName;
                Animator animator = figure.GetComponent<Animator>();
                if (animator != null) Object.DestroyImmediate(animator);
                AddLods(figure, material);
                figures[i] = PrefabUtility.SaveAsPrefabAsset(figure, $"{PrefabFolder}/{figureName}.prefab");
                Object.DestroyImmediate(figure);
            }
            return figures;
        }

        private static void AddLods(GameObject figure, Material material)
        {
            LOD[] lods = new LOD[LodHeights.Length];
            foreach (SkinnedMeshRenderer r in figure.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                int level = r.name[r.name.Length - 1] - '0';
                r.sharedMaterials = new[] { material };
                r.shadowCastingMode = ShadowCastingMode.On;
                r.skinnedMotionVectors = false;
                // Arms and legs swing out of the box the figure was modelled in
                Bounds bounds = r.localBounds;
                bounds.Expand(0.6f);
                r.localBounds = bounds;
                lods[level] = new LOD(LodHeights[level], new Renderer[] { r });
            }
            LODGroup group = figure.GetComponent<LODGroup>();
            if (group == null) group = figure.AddComponent<LODGroup>();
            group.SetLODs(lods);
            group.RecalculateBounds();
        }

        /// <summary>Puts a figure on one of the characters standing in the scene.</summary>
        public static void Dress(GameObject character, CrewCatalog catalog, int index, Transform hold)
        {
            List<GameObject> old = new List<GameObject>();
            foreach (Transform child in character.transform)
            {
                if (child.GetComponent<MeshRenderer>() != null || child.GetComponent<LODGroup>() != null) old.Add(child.gameObject);
            }
            foreach (GameObject part in old) Object.DestroyImmediate(part);

            PrefabUtility.InstantiatePrefab(catalog.FigureOf(CrewTheme.Everyday, index), character.transform);
            CrewBody body = character.GetComponent<CrewBody>();
            if (body == null) body = character.AddComponent<CrewBody>();
            body.Configure(hold, carryInFront: false);
            EditorUtility.SetDirty(body);
        }
    }

    /// <summary>Import settings for the crew, so that an exported figure is ready without touching anything.</summary>
    public class CrewImporter : AssetPostprocessor
    {
        private bool IsCrew => assetPath.StartsWith("Assets/Models/Characters/Crew/");

        private void OnPreprocessModel()
        {
            if (!IsCrew) return;
            ModelImporter importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.importAnimation = false;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.None;
            importer.isReadable = false;
        }

        private void OnPreprocessTexture()
        {
            if (!IsCrew) return;
            TextureImporter importer = (TextureImporter)assetImporter;
            // Smaller versions would mix the colours of neighbouring fields
            importer.mipmapEnabled = false;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
        }
    }
}
#endif
