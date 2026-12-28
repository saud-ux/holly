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
    /// Turns the figures made in Blender (Tools/characters in the repository) into prefabs. The cartoon ones are listed in
    /// the crew catalog, the lifelike ones go to a Resources folder and are loaded by name.
    /// Run it after new figures were exported. Nothing in the scene changes, because the scene uses the prefabs.
    /// </summary>
    public static class CrewSetup
    {
        public const string CatalogPath = "Assets/Data/CrewCatalog.asset";
        private const string ModelFolder = "Assets/Models/Characters/Crew";
        private const string PrefabFolder = "Assets/Prefabs/Crew";
        private const string MaterialPath = "Assets/Materials/Crew.mat";
        public const string LifelikeModelFolder = "Assets/Models/Characters/Lifelike";
        private const string LifelikePrefabFolder = "Assets/Resources/" + CrewCatalog.LifelikeFolder;
        private const string LifelikeMaterialFolder = "Assets/Materials/Lifelike";
        public const float HairCutOff = 0.4f;
        // How much of the screen's height a figure fills when the next lighter version takes over
        private static readonly float[] LodHeights = { 0.34f, 0.12f, 0.004f };

        [MenuItem("Tools/WHO BROKE IT?/Update Crew Figures")]
        public static void Build()
        {
            Directory.CreateDirectory(PrefabFolder);
            Material[] material = { MakeMaterial() };
            GameObject[] everyday = MakeFigures(CrewTheme.Everyday, material);
            GameObject[] workshop = MakeFigures(CrewTheme.Workshop, material);
            int lifelike = MakeLifelike();

            CrewCatalog catalog = AssetDatabase.LoadAssetAtPath<CrewCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<CrewCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            catalog.Fill(everyday, workshop);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log($"[CrewSetup] Made {everyday.Length + workshop.Length} cartoon and {lifelike} lifelike figures.");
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

        private static GameObject[] MakeFigures(CrewTheme theme, Material[] materials)
        {
            GameObject[] figures = new GameObject[PCPanicConfig.MaxPlayers];
            for (int i = 0; i < figures.Length; i++)
            {
                string figureName = $"{theme}{i:00}";
                figures[i] = MakeFigure(figureName, ModelFolder, PrefabFolder, materials);
            }
            return figures;
        }

        private static GameObject MakeFigure(string figureName, string modelFolder, string prefabFolder, Material[] materials)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>($"{modelFolder}/{figureName}.fbx");
            GameObject figure = Object.Instantiate(model);
            figure.name = figureName;
            Animator animator = figure.GetComponent<Animator>();
            if (animator != null) Object.DestroyImmediate(animator);
            AddLods(figure, materials);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(figure, $"{prefabFolder}/{figureName}.prefab");
            Object.DestroyImmediate(figure);
            return prefab;
        }

        private static int MakeLifelike()
        {
            Directory.CreateDirectory(LifelikePrefabFolder);
            Directory.CreateDirectory(LifelikeMaterialFolder);
            AssetDatabase.Refresh();
            Material tools = MakeLifelikeMaterial("RocketTools", "RocketTools.png", isCutOut: false);
            int made = 0;
            foreach (CrewStyle style in new[] { CrewStyle.Rocketbox, CrewStyle.MakeHuman })
            {
                foreach (CrewTheme theme in new[] { CrewTheme.Everyday, CrewTheme.Workshop })
                {
                    for (int i = 0; i < PCPanicConfig.MaxPlayers; i++)
                    {
                        string figureName = CrewCatalog.LifelikeName(style, theme, i);
                        // The parts of a mesh come in this order. Not everyone has hair of their own or carries tools.
                        List<Material> materials = new List<Material> { MakeLifelikeMaterial(figureName, figureName + ".jpg", isCutOut: false) };
                        if (File.Exists($"{LifelikeModelFolder}/{figureName}_hair.png"))
                            materials.Add(MakeLifelikeMaterial(figureName + "_hair", figureName + "_hair.png", isCutOut: true));
                        materials.Add(tools);
                        MakeFigure(figureName, LifelikeModelFolder, LifelikePrefabFolder, materials.ToArray());
                        made++;
                    }
                }
            }
            return made;
        }

        private static Material MakeLifelikeMaterial(string materialName, string picture, bool isCutOut)
        {
            string path = $"{LifelikeMaterialFolder}/{materialName}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{LifelikeModelFolder}/{picture}"));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", isCutOut ? 0.15f : 0.25f);
            Texture2D bumps = AssetDatabase.LoadAssetAtPath<Texture2D>($"{LifelikeModelFolder}/{materialName}_n.jpg");
            if (bumps != null)
            {
                material.SetTexture("_BumpMap", bumps);
                material.EnableKeyword("_NORMALMAP");
            }
            if (isCutOut)
            {
                material.SetFloat("_AlphaClip", 1f);
                material.SetFloat("_Cutoff", HairCutOff);
                material.EnableKeyword("_ALPHATEST_ON");
                material.SetFloat("_Cull", (float)CullMode.Off);
                material.doubleSidedGI = true;
                material.SetOverrideTag("RenderType", "TransparentCutout");
                material.renderQueue = (int)RenderQueue.AlphaTest;
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void AddLods(GameObject figure, Material[] materials)
        {
            LOD[] lods = new LOD[LodHeights.Length];
            foreach (SkinnedMeshRenderer r in figure.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                int level = r.name[r.name.Length - 1] - '0';
                Material[] used = new Material[r.sharedMesh.subMeshCount];
                System.Array.Copy(materials, used, used.Length);
                r.sharedMaterials = used;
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
        private bool IsCartoon => assetPath.StartsWith("Assets/Models/Characters/Crew/");
        private bool IsLifelike => assetPath.StartsWith(CrewSetup.LifelikeModelFolder + "/");

        private void OnPreprocessModel()
        {
            if (!IsCartoon && !IsLifelike) return;
            ModelImporter importer = (ModelImporter)assetImporter;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.importAnimation = false;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = IsLifelike ? ModelImporterTangents.CalculateMikk : ModelImporterTangents.None;
            importer.isReadable = false;
        }

        private void OnPreprocessTexture()
        {
            TextureImporter importer = (TextureImporter)assetImporter;
            if (IsLifelike) PrepareLifelike(importer);
            if (!IsCartoon) return;
            // Smaller versions would mix the colours of neighbouring fields
            importer.mipmapEnabled = false;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
        }

        private static void PrepareLifelike(TextureImporter importer)
        {
            string file = Path.GetFileNameWithoutExtension(importer.assetPath);
            if (file.EndsWith("_n")) importer.textureType = TextureImporterType.NormalMap;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.anisoLevel = 4;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Compressed;
            if (!file.EndsWith("_hair")) return;
            // Hair would grow thin with distance otherwise
            importer.alphaIsTransparency = true;
            importer.mipMapsPreserveCoverage = true;
            importer.alphaTestReferenceValue = CrewSetup.HairCutOff;
        }
    }
}
#endif
