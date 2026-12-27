#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using PCLockdown.Core;

namespace PCLockdown.EditorTools
{
    /// <summary>
    /// Builds 16 distinct NORMAL, stylish everyday crew characters (NO space suits / NO helmets!).
    /// Matches our approved Modern Everyday Crew concept sheets:
    /// styled hair, jackets/hoodies/vests/overshirts, tees, trousers, white sneakers, ID lanyards/glasses accents.
    /// </summary>
    public static class PCPanicCharacterFactory
    {
        private static Shader litShader;

        private static Material MakeMat(Color c, float smooth = 0.25f, float metal = 0.0f)
        {
            if (litShader == null)
            {
                litShader = Shader.Find("Universal Render Pipeline/Lit");
                if (litShader == null) litShader = Shader.Find("Standard");
            }
            Material m = new Material(litShader);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            return m;
        }

        private static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 lp, Vector3 scale, Material mat)
        {
            GameObject g = GameObject.CreatePrimitive(type);
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = lp;
            g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            return g;
        }

        public static GameObject BuildCasualCrewMember(int slotIndex, Transform parent, Vector3 pos, Vector3 lookAt, bool isLocalPlayer = false)
        {
            var entry = PCPanicConfig.CrewPalette16[slotIndex % PCPanicConfig.CrewPalette16.Length];
            Color[] skinTones =
            {
                new Color(0.92f, 0.76f, 0.64f),
                new Color(0.86f, 0.68f, 0.56f),
                new Color(0.62f, 0.44f, 0.32f),
                new Color(0.45f, 0.30f, 0.21f),
                new Color(0.90f, 0.74f, 0.60f),
                new Color(0.82f, 0.65f, 0.52f)
            };
            Color[] hairColors =
            {
                new Color(0.14f, 0.12f, 0.11f),
                new Color(0.32f, 0.20f, 0.13f),
                new Color(0.10f, 0.09f, 0.09f),
                new Color(0.18f, 0.14f, 0.12f),
                new Color(0.24f, 0.18f, 0.14f),
                new Color(0.16f, 0.12f, 0.20f)
            };

            Material matOutfit = MakeMat(entry.color, 0.24f);
            Material matTee = MakeMat(new Color(0.95f, 0.94f, 0.92f), 0.18f);
            Material matPants = MakeMat(slotIndex % 3 == 2 ? new Color(0.18f, 0.22f, 0.30f) : new Color(0.20f, 0.22f, 0.25f), 0.20f);
            Material matShoe = MakeMat(new Color(0.96f, 0.96f, 0.97f), 0.35f);
            Material matSkin = MakeMat(skinTones[slotIndex % skinTones.Length], 0.32f);
            Material matHair = MakeMat(hairColors[slotIndex % hairColors.Length], 0.22f);
            Material matEye = MakeMat(new Color(0.10f, 0.10f, 0.12f), 0.85f);
            Material matStrap = MakeMat(new Color(0.22f, 0.24f, 0.28f), 0.30f);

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

            // Legs & white sneakers with outfit-color accent soles
            Part(PrimitiveType.Cylinder, "Leg_L", c.transform, new Vector3(-0.11f, 0.44f, 0), new Vector3(0.16f, 0.36f, 0.16f), matPants);
            Part(PrimitiveType.Cylinder, "Leg_R", c.transform, new Vector3(0.11f, 0.44f, 0), new Vector3(0.16f, 0.36f, 0.16f), matPants);
            Part(PrimitiveType.Cube, "Shoe_L", c.transform, new Vector3(-0.11f, 0.08f, 0.04f), new Vector3(0.15f, 0.11f, 0.27f), matShoe);
            Part(PrimitiveType.Cube, "Shoe_R", c.transform, new Vector3(0.11f, 0.08f, 0.04f), new Vector3(0.15f, 0.11f, 0.27f), matShoe);
            Part(PrimitiveType.Cube, "Sole_L", c.transform, new Vector3(-0.11f, 0.025f, 0.04f), new Vector3(0.16f, 0.04f, 0.28f), matOutfit);
            Part(PrimitiveType.Cube, "Sole_R", c.transform, new Vector3(0.11f, 0.025f, 0.04f), new Vector3(0.16f, 0.04f, 0.28f), matOutfit);

            // Casual layered jacket/hoodie over clean inner tee
            Part(PrimitiveType.Capsule, "Torso_Jacket", c.transform, new Vector3(0, 1.04f, 0), new Vector3(0.42f, 0.34f, 0.26f), matOutfit);
            Part(PrimitiveType.Cube, "Inner_Tee", c.transform, new Vector3(0, 1.07f, 0.11f), new Vector3(0.15f, 0.44f, 0.08f), matTee);

            // Optional lanyard badge or crossbody strap accent
            if (slotIndex % 2 == 0)
            {
                Part(PrimitiveType.Cube, "Lanyard_Card", c.transform, new Vector3(0, 1.00f, 0.155f), new Vector3(0.06f, 0.09f, 0.015f), matTee);
                Part(PrimitiveType.Cube, "Lanyard_Strap", c.transform, new Vector3(0, 1.18f, 0.145f), new Vector3(0.10f, 0.22f, 0.015f), matStrap);
            }
            else
            {
                GameObject bag = Part(PrimitiveType.Cube, "Crossbody_Strap", c.transform, new Vector3(0, 1.04f, 0.14f), new Vector3(0.04f, 0.44f, 0.02f), matStrap);
                bag.transform.localRotation = Quaternion.Euler(0, 0, 32f);
            }

            // Arms & hands
            Part(PrimitiveType.Cylinder, "Arm_L", c.transform, new Vector3(-0.27f, 1.00f, 0.01f), new Vector3(0.12f, 0.24f, 0.12f), matOutfit);
            Part(PrimitiveType.Cylinder, "Arm_R", c.transform, new Vector3(0.27f, 1.00f, 0.01f), new Vector3(0.12f, 0.24f, 0.12f), matOutfit);
            Part(PrimitiveType.Sphere, "Hand_L", c.transform, new Vector3(-0.27f, 0.74f, 0.02f), new Vector3(0.095f, 0.095f, 0.095f), matSkin);
            Part(PrimitiveType.Sphere, "Hand_R", c.transform, new Vector3(0.27f, 0.74f, 0.02f), new Vector3(0.095f, 0.095f, 0.095f), matSkin);

            // Neck, Head, friendly face, eyes & styled hair (NO helmet!)
            Part(PrimitiveType.Cylinder, "Neck", c.transform, new Vector3(0, 1.36f, 0), new Vector3(0.11f, 0.06f, 0.11f), matSkin);
            Part(PrimitiveType.Sphere, "Head", c.transform, new Vector3(0, 1.54f, 0), new Vector3(0.30f, 0.34f, 0.30f), matSkin);
            Part(PrimitiveType.Sphere, "Eye_L", c.transform, new Vector3(-0.065f, 1.56f, 0.132f), new Vector3(0.032f, 0.036f, 0.024f), matEye);
            Part(PrimitiveType.Sphere, "Eye_R", c.transform, new Vector3(0.065f, 1.56f, 0.132f), new Vector3(0.032f, 0.036f, 0.024f), matEye);

            // Diverse hair silhouettes across the 16 crew members
            int style = slotIndex % 4;
            Part(PrimitiveType.Sphere, "Hair_Top", c.transform, new Vector3(0, 1.66f, -0.02f), new Vector3(0.32f, 0.19f, 0.31f), matHair);
            if (style == 1) // shoulder bob
            {
                Part(PrimitiveType.Sphere, "Hair_Side_L", c.transform, new Vector3(-0.14f, 1.52f, -0.04f), new Vector3(0.11f, 0.24f, 0.22f), matHair);
                Part(PrimitiveType.Sphere, "Hair_Side_R", c.transform, new Vector3(0.14f, 1.52f, -0.04f), new Vector3(0.11f, 0.24f, 0.22f), matHair);
            }
            else if (style == 3) // curly high bun
            {
                Part(PrimitiveType.Sphere, "Hair_Bun", c.transform, new Vector3(0, 1.77f, -0.08f), new Vector3(0.17f, 0.16f, 0.17f), matHair);
            }
            else if (style == 2) // glasses accent
            {
                Part(PrimitiveType.Cube, "Glasses_Bar", c.transform, new Vector3(0, 1.565f, 0.15f), new Vector3(0.20f, 0.022f, 0.014f), matStrap);
            }

            // Hand attach point for carrying PC parts
            GameObject handPt = new GameObject("HandAttachPoint");
            handPt.transform.SetParent(c.transform, false);
            handPt.transform.localPosition = new Vector3(0, 1.00f, 0.45f);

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
