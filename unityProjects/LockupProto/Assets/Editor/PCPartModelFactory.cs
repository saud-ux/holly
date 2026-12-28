#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using PCLockdown.Environment;
using PCLockdown.PCBuilding;

namespace PCLockdown.EditorTools
{
    /// <summary>
    /// Procedural multi-part 3D builder creating all 10 PC parts & peripherals
    /// matched closely to the user's uploaded reference photos:
    /// - White panoramic fish-tank RGB Case (3 side + 3 top + 3 bottom + 1 rear fans)
    /// - Black ATX Motherboard with grey VRM/M.2 heatsinks & cyan accent
    /// - Ryzen 9000 AM5 CPU (teal-green PCB + notched silver IHS)
    /// - Black DDR5 RAM with green->cyan->purple RGB top bar
    /// - 360mm black AIO liquid cooler (3 RGB fans + braided tubes + LCD block)
    /// - Black ribbed M.2 NVMe SSD with red accent strip & gold contacts
    /// - Triple-fan flagship GPU (silver frame, 3 fans, purple/blue RGB bar)
    /// - Matte black 1000W modular PSU (octagonal grille, fan, modular socket bank)
    /// - Compact 60% white mechanical keyboard with signature ORANGE spacebar
    /// - White wireless mouse with matte black split buttons & green LED dot
    /// - Sleek curved gaming monitor for the Setup Room
    /// </summary>
    public static class PCPartModelFactory
    {
        private static Shader litShader;
        private static Dictionary<string, Material> cache = new Dictionary<string, Material>();

        public static void ResetMaterials()
        {
            cache.Clear();
            litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null) litShader = Shader.Find("Standard");
        }

        private static Material Mat(string name, Color c, float smooth = 0.45f, float metal = 0.0f, bool transparent = false)
        {
            if (litShader == null) ResetMaterials();
            if (cache.TryGetValue(name, out var m)) return m;
            m = new Material(litShader) { name = "PCPart_" + name };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            if (transparent)
            {
                if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.renderQueue = 3000;
            }
            cache[name] = m;
            return m;
        }

        private static Material Emit(string name, Color baseCol, Color glow, float smooth = 0.65f)
        {
            Material m = Mat(name, baseCol, smooth, 0.05f);
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", glow);
            // URP turns _EMISSION off when a scene loads unless this flag is set
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
            return m;
        }

        private static GameObject Box(string n, Transform p, Vector3 lp, Vector3 sc, Material mat)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = n;
            g.transform.SetParent(p, false);
            g.transform.localPosition = lp;
            g.transform.localScale = sc;
            g.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            return g;
        }

        private static GameObject Cyl(string n, Transform p, Vector3 lp, Vector3 sc, Vector3 rot, Material mat)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            g.name = n;
            g.transform.SetParent(p, false);
            g.transform.localPosition = lp;
            g.transform.localScale = sc;
            g.transform.localRotation = Quaternion.Euler(rot);
            g.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            return g;
        }

        private static GameObject BuildFan(string n, Transform parent, Vector3 localPos, Vector3 localEuler, float diameter, Material frameMat, Material bladeMat, Material rgbMat, bool spin)
        {
            GameObject f = new GameObject(n);
            f.transform.SetParent(parent, false);
            f.transform.localPosition = localPos;
            f.transform.localRotation = Quaternion.Euler(localEuler);

            float t = diameter * 0.16f;
            Box("Frame", f.transform, Vector3.zero, new Vector3(diameter, diameter, t * 0.5f), frameMat);
            Cyl("RGB_Ring", f.transform, new Vector3(0, 0, t * 0.24f), new Vector3(diameter * 0.92f, 0.008f, diameter * 0.92f), new Vector3(90, 0, 0), rgbMat);
            Cyl("Cutout", f.transform, new Vector3(0, 0, t * 0.25f), new Vector3(diameter * 0.78f, 0.009f, diameter * 0.78f), new Vector3(90, 0, 0), Mat("FanDark", new Color(0.11f, 0.12f, 0.15f), 0.35f, 0.2f));

            GameObject rotor = new GameObject("Rotor");
            rotor.transform.SetParent(f.transform, false);
            rotor.transform.localPosition = new Vector3(0, 0, t * 0.30f);
            Cyl("Hub", rotor.transform, Vector3.zero, new Vector3(diameter * 0.26f, t * 0.22f, diameter * 0.26f), new Vector3(90, 0, 0), bladeMat);
            for (int i = 0; i < 7; i++)
            {
                float a = i * (360f / 7f);
                GameObject bl = Box($"Blade_{i}", rotor.transform, Vector3.zero, new Vector3(diameter * 0.32f, diameter * 0.11f, 0.007f), bladeMat);
                bl.transform.localRotation = Quaternion.Euler(22f, 0f, a);
                bl.transform.localPosition = Quaternion.Euler(0f, 0f, a) * new Vector3(diameter * 0.24f, 0f, 0f);
            }
            if (spin) rotor.AddComponent<SpinFan>().Configure(Vector3.forward, 520f);
            return f;
        }

        public static GameObject BuildPart(PCPartType type, Transform parent, Vector3 pos, float scale = 1.0f, bool interactive = true)
        {
            ResetMaterials();
            GameObject root = new GameObject($"Part_{type}");
            root.transform.SetParent(parent);
            root.transform.position = pos;

            switch (type)
            {
                case PCPartType.Keyboard:     BuildKeyboard(root.transform); break;
                case PCPartType.Mouse:        BuildMouse(root.transform); break;
                case PCPartType.GPU:          BuildGPU(root.transform); break;
                case PCPartType.RAM:          BuildRAM(root.transform); break;
                case PCPartType.Cooler:       BuildAIOCooler(root.transform); break;
                case PCPartType.Motherboard:  BuildMotherboard(root.transform); break;
                case PCPartType.SSD:          BuildNVMeSSD(root.transform); break;
                case PCPartType.CPU:          BuildCPU(root.transform); break;
                case PCPartType.PSU:          BuildPSU(root.transform); break;
                case PCPartType.Case:         BuildWhiteFishTankCase(root.transform); break;
                case PCPartType.Monitor:      BuildCurvedMonitor(root.transform); break;
                case PCPartType.CompletedPC:  BuildWhiteFishTankCase(root.transform); break;
                default:
                    Box("Fallback", root.transform, Vector3.up * 0.1f, new Vector3(0.28f, 0.14f, 0.28f), Mat("Fallback", Color.gray));
                    break;
            }

            root.transform.localScale = Vector3.one * scale;

            if (interactive)
            {
                BoxCollider col = root.AddComponent<BoxCollider>();
                col.size = type == PCPartType.Case || type == PCPartType.CompletedPC ? new Vector3(0.36f, 0.50f, 0.50f)
                         : type == PCPartType.Monitor ? new Vector3(0.68f, 0.48f, 0.22f)
                         : new Vector3(0.46f, 0.24f, 0.34f);
                col.center = new Vector3(0f, col.size.y * 0.5f, 0f);
                Rigidbody rb = root.AddComponent<Rigidbody>();
                rb.mass = type == PCPartType.Case ? 4f : 0.8f;

                PCPartData data = LoadOrCreatePartData(type);
                PCPartItem item = root.AddComponent<PCPartItem>();
                SerializedObject so = new SerializedObject(item);
                so.FindProperty("partData").objectReferenceValue = data;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return root;
        }

        private static PCPartData LoadOrCreatePartData(PCPartType type)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Data"))
                AssetDatabase.CreateFolder("Assets", "Data");
            if (!AssetDatabase.IsValidFolder("Assets/Data/PCParts"))
                AssetDatabase.CreateFolder("Assets/Data", "PCParts");

            string path = $"Assets/Data/PCParts/Data_{type}.asset";
            PCPartData existing = AssetDatabase.LoadAssetAtPath<PCPartData>(path);
            if (existing != null) return existing;

            PCPartData created = ScriptableObject.CreateInstance<PCPartData>();
            created.partType = type;
            created.displayName = type.ToString();
            AssetDatabase.CreateAsset(created, path);
            return created;
        }

        // 1. Compact 60% white keyboard with ORANGE spacebar
        private static void BuildKeyboard(Transform root)
        {
            Material white = Mat("KBWhite", new Color(0.95f, 0.96f, 0.97f), 0.45f);
            Material silver = Mat("KBSilver", new Color(0.78f, 0.80f, 0.83f), 0.65f, 0.6f);
            Material orange = Mat("KBOrange", new Color(0.93f, 0.36f, 0.02f), 0.50f);

            Box("Chassis", root, new Vector3(0, 0.025f, 0), new Vector3(0.46f, 0.036f, 0.165f), silver);
            Box("Plate", root, new Vector3(0, 0.044f, 0), new Vector3(0.44f, 0.01f, 0.148f), white);
            for (int r = 0; r < 5; r++)
            {
                float z = 0.056f - r * 0.027f;
                int cols = r == 4 ? 7 : 13;
                for (int c = 0; c < cols; c++)
                {
                    if (r == 4 && c == 3)
                    {
                        // Signature orange spacebar
                        Box("Spacebar_Orange", root, new Vector3(0f, 0.058f, z), new Vector3(0.165f, 0.018f, 0.023f), orange);
                        continue;
                    }
                    float x = r == 4 ? (c < 3 ? -0.18f + c * 0.036f : 0.105f + (c - 4) * 0.036f)
                                     : -0.195f + c * 0.0325f;
                    Box($"Key_{r}_{c}", root, new Vector3(x, 0.056f, z), new Vector3(0.028f, 0.017f, 0.022f), white);
                }
            }
        }

        // 2. White wireless mouse with matte black split buttons & green LED dot
        private static void BuildMouse(Transform root)
        {
            Material white = Mat("MWhite", new Color(0.94f, 0.95f, 0.96f), 0.58f);
            Material black = Mat("MBlack", new Color(0.09f, 0.09f, 0.10f), 0.35f, 0.1f);
            Material led = Emit("MGreenLED", new Color(0.12f, 0.92f, 0.32f), new Color(0.15f, 1f, 0.38f) * 2.2f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.name = "Body";
            body.transform.SetParent(root, false);
            body.transform.localPosition = new Vector3(0, 0.032f, -0.01f);
            body.transform.localScale = new Vector3(0.095f, 0.055f, 0.175f);
            body.GetComponent<Renderer>().sharedMaterial = white;
            Object.DestroyImmediate(body.GetComponent<Collider>());

            Box("Btn_L", root, new Vector3(-0.022f, 0.052f, 0.042f), new Vector3(0.038f, 0.016f, 0.072f), black);
            Box("Btn_R", root, new Vector3(0.022f, 0.052f, 0.042f), new Vector3(0.038f, 0.016f, 0.072f), black);
            Cyl("ScrollWheel", root, new Vector3(0, 0.057f, 0.048f), new Vector3(0.024f, 0.008f, 0.024f), new Vector3(0, 0, 90), black);
            Box("LED_Dot", root, new Vector3(0, 0.060f, -0.005f), new Vector3(0.008f, 0.005f, 0.008f), led);
            Box("Logo", root, new Vector3(0, 0.056f, -0.052f), new Vector3(0.024f, 0.005f, 0.024f), black);
        }

        // 3. Massive Triple-Fan Flagship GPU (dark shroud, silver trim, purple-blue RGB top bar)
        private static void BuildGPU(Transform root)
        {
            Material shroud = Mat("GPUShroud", new Color(0.14f, 0.15f, 0.17f), 0.55f, 0.65f);
            Material silver = Mat("GPUSilver", new Color(0.76f, 0.78f, 0.82f), 0.75f, 0.85f);
            Material blade = Mat("GPUBlade", new Color(0.09f, 0.09f, 0.11f), 0.42f, 0.25f);
            Material gold = Mat("GPUGold", new Color(0.88f, 0.70f, 0.22f), 0.75f, 0.90f);
            Material rgbBlue = Emit("GPURGB_B", new Color(0.25f, 0.52f, 1f), new Color(0.25f, 0.52f, 1f) * 2.2f);
            Material rgbPurp = Emit("GPURGB_P", new Color(0.72f, 0.22f, 1f), new Color(0.72f, 0.22f, 1f) * 2.2f);

            Box("Body", root, new Vector3(0, 0.085f, 0), new Vector3(0.50f, 0.145f, 0.075f), shroud);
            Box("Silver_Face", root, new Vector3(0, 0.085f, 0.036f), new Vector3(0.46f, 0.118f, 0.012f), silver);
            Box("IO_Bracket", root, new Vector3(-0.258f, 0.085f, 0), new Vector3(0.014f, 0.165f, 0.082f), silver);
            Box("PCIe_Gold", root, new Vector3(-0.11f, 0.008f, 0), new Vector3(0.14f, 0.016f, 0.010f), gold);
            Box("RGB_Strip_L", root, new Vector3(-0.11f, 0.158f, 0.025f), new Vector3(0.16f, 0.012f, 0.018f), rgbBlue);
            Box("RGB_Strip_R", root, new Vector3(0.06f, 0.158f, 0.025f), new Vector3(0.16f, 0.012f, 0.018f), rgbPurp);

            for (int i = 0; i < 3; i++)
            {
                float fx = -0.15f + i * 0.15f;
                Material ring = i == 2 ? silver : shroud;
                BuildFan($"GPU_Fan_{i}", root, new Vector3(fx, 0.085f, 0.044f), Vector3.zero, 0.125f, ring, blade, ring, true);
            }
        }

        // 4. Black DDR5 RAM stick with diagonal heatsink & rainbow RGB bar
        private static void BuildRAM(Transform root)
        {
            Material black = Mat("RAMBlack", new Color(0.10f, 0.11f, 0.13f), 0.55f, 0.7f);
            Material gold = Mat("RAMGold", new Color(0.90f, 0.72f, 0.22f), 0.78f, 0.90f);
            Material rgbG = Emit("RAM_G", new Color(0.16f, 0.95f, 0.45f), new Color(0.16f, 1f, 0.50f) * 2.1f);
            Material rgbC = Emit("RAM_C", new Color(0.14f, 0.85f, 1f), new Color(0.14f, 0.88f, 1f) * 2.1f);
            Material rgbP = Emit("RAM_P", new Color(0.66f, 0.28f, 1f), new Color(0.68f, 0.30f, 1f) * 2.1f);

            Box("Heatspreader", root, new Vector3(0, 0.065f, 0), new Vector3(0.32f, 0.095f, 0.020f), black);
            Box("Gold_Pins", root, new Vector3(0, 0.010f, 0), new Vector3(0.30f, 0.020f, 0.008f), gold);
            Box("RGB_Left", root, new Vector3(-0.105f, 0.118f, 0), new Vector3(0.108f, 0.016f, 0.022f), rgbG);
            Box("RGB_Mid", root, new Vector3(0f, 0.118f, 0), new Vector3(0.108f, 0.016f, 0.022f), rgbC);
            Box("RGB_Right", root, new Vector3(0.105f, 0.118f, 0), new Vector3(0.108f, 0.016f, 0.022f), rgbP);
        }

        // 5. Black 360mm AIO Liquid Cooler with 3 purple/cyan RGB fans + braided tubes + LCD block
        private static void BuildAIOCooler(Transform root)
        {
            Material black = Mat("AIOBlack", new Color(0.10f, 0.11f, 0.13f), 0.42f, 0.45f);
            Material tube = Mat("AIOTube", new Color(0.08f, 0.08f, 0.09f), 0.20f, 0.05f);
            Material rgbP = Emit("AIORGB_P", new Color(0.68f, 0.24f, 1f), new Color(0.75f, 0.28f, 1f) * 2.2f);
            Material rgbC = Emit("AIORGB_C", new Color(0.18f, 0.85f, 1f), new Color(0.20f, 0.88f, 1f) * 2.0f);
            Material lcd = Emit("AIOLCD", new Color(0.32f, 0.16f, 0.58f), new Color(0.55f, 0.30f, 1f) * 1.8f);

            Box("Radiator", root, new Vector3(0, 0.10f, -0.06f), new Vector3(0.46f, 0.145f, 0.052f), black);
            for (int i = 0; i < 3; i++)
            {
                BuildFan($"AIO_Fan_{i}", root, new Vector3(-0.145f + i * 0.145f, 0.10f, -0.025f), Vector3.zero, 0.132f, black, black, i == 1 ? rgbC : rgbP, true);
            }
            // Dual braided tubes leading forward to LCD pump head
            Cyl("Tube_A", root, new Vector3(0.08f, 0.055f, 0.04f), new Vector3(0.018f, 0.12f, 0.018f), new Vector3(82f, -28f, 0f), tube);
            Cyl("Tube_B", root, new Vector3(0.11f, 0.055f, 0.05f), new Vector3(0.018f, 0.12f, 0.018f), new Vector3(82f, -24f, 0f), tube);
            // Square LCD pump block
            Box("Pump_Block", root, new Vector3(-0.08f, 0.048f, 0.10f), new Vector3(0.095f, 0.085f, 0.075f), black);
            Box("Pump_LCD", root, new Vector3(-0.08f, 0.052f, 0.139f), new Vector3(0.076f, 0.058f, 0.006f), lcd);
        }

        // 6. Black ATX Gaming Motherboard with grey/silver VRM & M.2 armor + cyan LED accents
        private static void BuildMotherboard(Transform root)
        {
            Material pcb = Mat("MB_PCB", new Color(0.08f, 0.09f, 0.10f), 0.42f, 0.25f);
            Material armor = Mat("MB_Armor", new Color(0.32f, 0.34f, 0.37f), 0.55f, 0.70f);
            Material silver = Mat("MB_Silver", new Color(0.76f, 0.79f, 0.82f), 0.78f, 0.90f);
            Material cyan = Emit("MB_Cyan", new Color(0.12f, 0.88f, 0.92f), new Color(0.15f, 0.95f, 1f) * 2.0f);

            Box("PCB", root, new Vector3(0, 0.02f, 0), new Vector3(0.38f, 0.018f, 0.46f), pcb);
            Box("VRM_Left", root, new Vector3(-0.145f, 0.052f, 0.10f), new Vector3(0.078f, 0.052f, 0.22f), armor);
            Box("VRM_Cyan", root, new Vector3(-0.145f, 0.079f, 0.10f), new Vector3(0.016f, 0.006f, 0.09f), cyan);
            Box("VRM_Top", root, new Vector3(-0.02f, 0.048f, 0.185f), new Vector3(0.19f, 0.042f, 0.058f), armor);
            Box("CPU_Socket", root, new Vector3(-0.01f, 0.033f, 0.08f), new Vector3(0.095f, 0.016f, 0.095f), silver);
            for (int i = 0; i < 4; i++)
                Box($"RAM_Slot_{i}", root, new Vector3(0.095f + i * 0.018f, 0.034f, 0.08f), new Vector3(0.010f, 0.018f, 0.18f), armor);
            Box("PCIe_Steel", root, new Vector3(-0.04f, 0.035f, -0.04f), new Vector3(0.18f, 0.018f, 0.018f), silver);
            Box("M2_Armor", root, new Vector3(-0.05f, 0.036f, -0.10f), new Vector3(0.20f, 0.022f, 0.085f), armor);
            Box("Chipset_Armor", root, new Vector3(0.11f, 0.038f, -0.11f), new Vector3(0.11f, 0.026f, 0.11f), armor);
            Box("Chipset_Glow", root, new Vector3(0.10f, 0.031f, -0.185f), new Vector3(0.07f, 0.008f, 0.02f), cyan);
            Cyl("CMOS_Battery", root, new Vector3(0.135f, 0.032f, -0.17f), new Vector3(0.028f, 0.006f, 0.028f), Vector3.zero, silver);
        }

        // 7. Black ribbed M.2 NVMe SSD with RED top accent & gold contacts
        private static void BuildNVMeSSD(Transform root)
        {
            Material black = Mat("SSD_Black", new Color(0.10f, 0.10f, 0.12f), 0.50f, 0.65f);
            Material red = Emit("SSD_Red", new Color(0.90f, 0.12f, 0.12f), new Color(1f, 0.16f, 0.14f) * 1.4f);
            Material gold = Mat("SSD_Gold", new Color(0.90f, 0.72f, 0.22f), 0.78f, 0.90f);

            Box("Heatsink", root, new Vector3(0, 0.026f, 0), new Vector3(0.28f, 0.030f, 0.082f), black);
            for (int r = 0; r < 6; r++)
                Box($"Rib_{r}", root, new Vector3(-0.11f + r * 0.018f, 0.043f, 0), new Vector3(0.010f, 0.008f, 0.078f), black);
            Box("Red_Accent", root, new Vector3(-0.02f, 0.044f, 0.034f), new Vector3(0.068f, 0.008f, 0.012f), red);
            Box("Gold_Edge", root, new Vector3(0.148f, 0.020f, 0), new Vector3(0.024f, 0.008f, 0.072f), gold);
            Cyl("Mount_Notch", root, new Vector3(-0.142f, 0.022f, 0), new Vector3(0.026f, 0.006f, 0.026f), Vector3.zero, gold);
        }

        // 8. AMD Ryzen 9000-style CPU (teal-green PCB + notched silver IHS)
        private static void BuildCPU(Transform root)
        {
            Material teal = Mat("CPU_Teal", new Color(0.06f, 0.44f, 0.42f), 0.45f, 0.15f);
            Material ihs = Mat("CPU_IHS", new Color(0.78f, 0.80f, 0.83f), 0.72f, 0.88f);
            Material gold = Mat("CPU_Gold", new Color(0.88f, 0.70f, 0.24f), 0.70f, 0.85f);

            Box("PCB", root, new Vector3(0, 0.012f, 0), new Vector3(0.14f, 0.012f, 0.14f), teal);
            Box("IHS_Center", root, new Vector3(0, 0.026f, 0), new Vector3(0.092f, 0.018f, 0.092f), ihs);
            Box("IHS_CrossX", root, new Vector3(0, 0.025f, 0), new Vector3(0.132f, 0.016f, 0.028f), ihs);
            Box("IHS_CrossZ", root, new Vector3(0, 0.025f, 0), new Vector3(0.028f, 0.016f, 0.132f), ihs);
            Box("Pin1_Corner", root, new Vector3(-0.060f, 0.019f, 0.060f), new Vector3(0.016f, 0.004f, 0.016f), gold);
        }

        // 9. Matte Black 1000W Modular PSU (octagonal grille + fan + modular sockets)
        private static void BuildPSU(Transform root)
        {
            Material matte = Mat("PSU_Black", new Color(0.11f, 0.11f, 0.12f), 0.32f, 0.45f);
            Material silver = Mat("PSU_Silver", new Color(0.76f, 0.79f, 0.82f), 0.72f, 0.85f);
            Material port = Mat("PSU_Port", new Color(0.04f, 0.04f, 0.05f), 0.20f, 0.1f);

            Box("Chassis", root, new Vector3(0, 0.075f, 0), new Vector3(0.24f, 0.14f, 0.26f), matte);
            Cyl("Grille_Rim", root, new Vector3(0, 0.146f, 0), new Vector3(0.185f, 0.008f, 0.185f), Vector3.zero, silver);
            BuildFan("PSU_Fan", root, new Vector3(0, 0.139f, 0), new Vector3(90, 0, 0), 0.16f, matte, matte, silver, true);
            Box("Center_Emblem", root, new Vector3(0, 0.151f, 0), new Vector3(0.042f, 0.005f, 0.042f), silver);
            // Modular socket bank on front
            for (int r = 0; r < 2; r++)
                for (int c = 0; c < 4; c++)
                    Box($"ModPort_{r}_{c}", root, new Vector3(-0.075f + c * 0.05f, 0.050f + r * 0.046f, 0.132f), new Vector3(0.036f, 0.030f, 0.010f), port);
            Box("Label_Stripe", root, new Vector3(-0.121f, 0.068f, 0), new Vector3(0.005f, 0.052f, 0.14f), silver);
        }

        // 10. White Panoramic Fish-Tank Dual-Chamber PC Case (curved glass + 10 white RGB fans!)
        private static void BuildWhiteFishTankCase(Transform root)
        {
            Material white = Mat("CaseWhite", new Color(0.94f, 0.95f, 0.97f), 0.48f, 0.12f);
            Material whiteMetal = Mat("CaseWhiteMetal", new Color(0.86f, 0.88f, 0.91f), 0.58f, 0.55f);
            Material glass = Mat("CaseGlass", new Color(0.75f, 0.90f, 0.98f, 0.20f), 0.96f, 0.0f, true);
            Material rgbCyan = Emit("CaseRGB_C", new Color(0.20f, 0.92f, 1f), new Color(0.22f, 0.95f, 1f) * 2.0f);
            Material rgbPurp = Emit("CaseRGB_P", new Color(0.72f, 0.30f, 1f), new Color(0.78f, 0.34f, 1f) * 2.0f);
            Material rgbGreen = Emit("CaseRGB_G", new Color(0.26f, 0.96f, 0.54f), new Color(0.28f, 1f, 0.56f) * 2.0f);

            // Feet
            float[] fx = { -0.11f, 0.11f };
            float[] fz = { -0.17f, 0.17f };
            foreach (float x in fx)
                foreach (float z in fz)
                    Box("Foot", root, new Vector3(x, 0.014f, z), new Vector3(0.048f, 0.028f, 0.068f), whiteMetal);

            // Dual-chamber white shell (back panel, right chamber, top, bottom, rear)
            Box("Bottom", root, new Vector3(0, 0.038f, 0), new Vector3(0.30f, 0.022f, 0.45f), white);
            Box("Top", root, new Vector3(0, 0.455f, 0), new Vector3(0.30f, 0.024f, 0.45f), white);
            Box("Back_Chamber", root, new Vector3(0.095f, 0.246f, 0), new Vector3(0.11f, 0.40f, 0.45f), white);
            Box("Rear_Panel", root, new Vector3(0, 0.246f, -0.215f), new Vector3(0.30f, 0.40f, 0.022f), white);

            // Panoramic wrap-around glass (front + left side)
            Box("Glass_Front", root, new Vector3(-0.045f, 0.246f, 0.218f), new Vector3(0.21f, 0.39f, 0.008f), glass);
            Box("Glass_Side", root, new Vector3(-0.148f, 0.246f, 0.0f), new Vector3(0.008f, 0.39f, 0.44f), glass);

            // 3 vertical side white RGB fans
            for (int i = 0; i < 3; i++)
                BuildFan($"Side_Fan_{i}", root, new Vector3(0.034f, 0.125f + i * 0.118f, 0.06f), new Vector3(0, -90, 0), 0.105f, white, whiteMetal, i == 0 ? rgbGreen : (i == 1 ? rgbCyan : rgbPurp), true);

            // 3 top RGB radiator fans
            for (int i = 0; i < 3; i++)
                BuildFan($"Top_Fan_{i}", root, new Vector3(-0.052f, 0.432f, -0.115f + i * 0.115f), new Vector3(90, 0, 0), 0.102f, white, whiteMetal, i == 1 ? rgbCyan : rgbPurp, true);

            // 3 bottom RGB intake fans
            for (int i = 0; i < 3; i++)
                BuildFan($"Bot_Fan_{i}", root, new Vector3(-0.052f, 0.062f, -0.115f + i * 0.115f), new Vector3(-90, 0, 0), 0.102f, white, whiteMetal, i == 2 ? rgbGreen : rgbCyan, true);

            // 1 rear white RGB fan
            BuildFan("Rear_Fan", root, new Vector3(-0.045f, 0.315f, -0.195f), Vector3.zero, 0.102f, white, whiteMetal, rgbCyan, true);

            // Clean white internal motherboard/RAM/GPU/AIO display accents
            Box("Inner_MB", root, new Vector3(0.02f, 0.25f, -0.07f), new Vector3(0.014f, 0.24f, 0.20f), whiteMetal);
            Box("Inner_RAM_RGB", root, new Vector3(0.004f, 0.30f, -0.015f), new Vector3(0.024f, 0.085f, 0.042f), rgbPurp);
            Box("Inner_GPU", root, new Vector3(-0.045f, 0.165f, -0.04f), new Vector3(0.11f, 0.046f, 0.26f), whiteMetal);
            Cyl("Inner_AIO_LCD", root, new Vector3(-0.008f, 0.295f, -0.085f), new Vector3(0.062f, 0.026f, 0.062f), new Vector3(0, 0, 90), rgbCyan);
        }

        // 11. Curved Gaming Monitor (matching PDF Page 7 Setup Room)
        private static void BuildCurvedMonitor(Transform root)
        {
            Material dark = Mat("MonDark", new Color(0.11f, 0.12f, 0.14f), 0.52f, 0.65f);
            Material screen = Emit("MonScreen", new Color(0.06f, 0.36f, 0.48f), new Color(0.12f, 0.72f, 0.92f) * 1.45f, 0.90f);

            Box("Base", root, new Vector3(0, 0.012f, -0.02f), new Vector3(0.24f, 0.018f, 0.18f), dark);
            Box("Stand", root, new Vector3(0, 0.13f, -0.06f), new Vector3(0.042f, 0.23f, 0.036f), dark);
            Box("Panel_Back", root, new Vector3(0, 0.27f, -0.03f), new Vector3(0.64f, 0.36f, 0.024f), dark);
            Box("Screen_Face", root, new Vector3(0, 0.27f, -0.015f), new Vector3(0.60f, 0.32f, 0.008f), screen);
        }

        public static void SaveAllPrefabs(string folder = "Assets/Prefabs/PCParts")
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder("Assets/Prefabs", "PCParts");

            PCPartType[] types =
            {
                PCPartType.Case, PCPartType.Motherboard, PCPartType.CPU, PCPartType.Cooler,
                PCPartType.RAM, PCPartType.SSD, PCPartType.GPU, PCPartType.PSU,
                PCPartType.Monitor, PCPartType.Keyboard, PCPartType.Mouse
            };

            foreach (var t in types)
            {
                GameObject temp = BuildPart(t, null, Vector3.zero, 1.0f, true);
                string path = $"{folder}/Part_{t}.prefab";
                PrefabUtility.SaveAsPrefabAsset(temp, path);
                Object.DestroyImmediate(temp);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
#endif
