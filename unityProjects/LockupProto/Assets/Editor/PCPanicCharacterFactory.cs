#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using PCLockdown.Core;

namespace PCLockdown.EditorTools
{
    /// <summary>
    /// Builds the 16 crew characters that stand in the lobby. Their bodies are the prefabs made by <see cref="CrewSetup"/>.
    /// </summary>
    public static class PCPanicCharacterFactory
    {
        public static GameObject BuildCasualCrewMember(int slotIndex, Transform parent, Vector3 pos, Vector3 lookAt, bool isLocalPlayer = false)
        {
            var entry = PCPanicConfig.CrewPalette16[slotIndex % PCPanicConfig.CrewPalette16.Length];
            GameObject c = new GameObject($"Crew_{slotIndex + 1:00}_{entry.labelEn}");
            c.transform.SetParent(parent);
            c.transform.position = pos;
            c.transform.LookAt(new Vector3(lookAt.x, pos.y, lookAt.z));
            c.tag = "Player";

            if (isLocalPlayer)
            {
                CharacterController cc = c.AddComponent<CharacterController>();
                cc.height = 1.75f;
                cc.radius = 0.32f;
                cc.center = new Vector3(0, 0.88f, 0);
            }
            else
            {
                CapsuleCollider col = c.AddComponent<CapsuleCollider>();
                col.height = 1.75f;
                col.radius = 0.32f;
                col.center = new Vector3(0, 0.88f, 0);
            }

            // Hand attach point for carrying PC parts
            GameObject handPt = new GameObject("HandAttachPoint");
            handPt.transform.SetParent(c.transform, false);
            handPt.transform.localPosition = new Vector3(0, 1.00f, 0.45f);
            CrewSetup.Dress(c, AssetDatabase.LoadAssetAtPath<CrewCatalog>(CrewSetup.CatalogPath), slotIndex, handPt.transform);

            if (isLocalPlayer)
            {
                PlayerInteractor pi = c.AddComponent<PlayerInteractor>();
                SerializedObject so = new SerializedObject(pi);
                so.FindProperty("handAttachPoint").objectReferenceValue = handPt.transform;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            return c;
        }
    }
}
#endif
