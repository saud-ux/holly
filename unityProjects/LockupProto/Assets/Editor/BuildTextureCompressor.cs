using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PCLockdown.EditorTools
{
    /// <summary>
    /// Shrinks the textures of the .glb models while the game is built. Their importer can only store them
    /// uncompressed, which made the game over a gigabyte larger and filled small graphics cards.
    /// Nothing in the project changes, and playing in the Editor is not affected.
    /// </summary>
    [BuildCallbackVersion(1)]
    public class BuildTextureCompressor : IProcessSceneWithReport
    {
        private const string ColorProperty = "baseColorTexture";
        private const int ColorSize = 2048;
        // Roughness and normals look the same at half the size
        private const int DetailSize = 1024;

        private readonly Dictionary<Material, Material> materials = new Dictionary<Material, Material>();
        private readonly Dictionary<Texture2D, Texture2D> textures = new Dictionary<Texture2D, Texture2D>();

        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            // Without a report the scene is only being played in the Editor
            if (report == null) return;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
                {
                    Material[] used = renderer.sharedMaterials;
                    for (int i = 0; i < used.Length; i++) used[i] = Shrink(used[i]);
                    renderer.sharedMaterials = used;
                }
            }
            Debug.Log($"[BuildTextureCompressor] Compressed {textures.Count} model textures.");
        }

        private Material Shrink(Material original)
        {
            if (original == null || !IsFromModel(original)) return original;
            if (materials.TryGetValue(original, out Material smaller)) return smaller;

            smaller = new Material(original) { name = original.name };
            foreach (string property in original.GetTexturePropertyNames())
            {
                if (original.GetTexture(property) is Texture2D texture && IsFromModel(texture))
                    smaller.SetTexture(property, Shrink(texture, property == ColorProperty ? ColorSize : DetailSize));
            }
            materials[original] = smaller;
            return smaller;
        }

        private Texture2D Shrink(Texture2D original, int maxSize)
        {
            if (textures.TryGetValue(original, out Texture2D smaller)) return smaller;

            int width = Mathf.Min(original.width, maxSize);
            int height = Mathf.Min(original.height, maxSize);
            bool isLinear = !original.isDataSRGB;
            RenderTexture canvas = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32,
                isLinear ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB);
            RenderTexture before = RenderTexture.active;
            Graphics.Blit(original, canvas);
            RenderTexture.active = canvas;
            smaller = new Texture2D(width, height, TextureFormat.RGBA32, true, isLinear)
            {
                name = original.name,
                wrapModeU = original.wrapModeU,
                wrapModeV = original.wrapModeV,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };
            smaller.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(canvas);

            smaller.Apply(true);
            EditorUtility.CompressTexture(smaller, TextureFormat.BC7, TextureCompressionQuality.Normal);
            smaller.Apply(false, true);
            textures[original] = smaller;
            return smaller;
        }

        private static bool IsFromModel(Object asset) => AssetDatabase.GetAssetPath(asset).EndsWith(".glb");
    }
}
