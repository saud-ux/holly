#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using PCLockdown.CameraControl;
using PCLockdown.Core;
using PCLockdown.Environment;
using PCLockdown.Gameplay;
using PCLockdown.Moderation;
using PCLockdown.Online;
using PCLockdown.PCBuilding;
using PCLockdown.UI;

namespace PCLockdown.EditorTools
{
    /// <summary>
    /// Full WHO BROKE IT? (v1.0.4) 1-click builder for 16 players:
    /// - Elevated panoramic Pre-Match Lobby overlooking the station & ocean (PDF Page 4)
    /// - Closed 7-room Ocean Research Station with blind corridors, sliding doors & cameras (PDF Page 5)
    /// - Outdoor Deck: Helipad signal task, Wooden Dock + Generator fuel task, Round Meeting Table (16 seats),
    ///   Parrot Planter, Elephant Statue, Whale/Shark/Dolphins
    /// - All 10 reference-matched PC parts & peripherals saved as prefabs + placed in Storage/Workshop/Setup
    /// - All 12 complete tasks wired + 16 Normal Everyday Crew characters (NO spacesuits!)
    /// - Full runtime UI (Main Menu, Server List, Private Room, Settings w/ Proximity Mic 4m-35m,
    ///   Lobby Host Console 1/2/3 Impostors, HUD, Timed OS/Drivers/Files Tasks, 16-Player Voting + Reversible Player Ban/Unban)
    /// </summary>
    public static class PCPanicMapBuilder
    {
        private const string RootName = "WHO_BROKE_IT_World";
        private static Shader litShader;
        private static Dictionary<string, Material> matCache = new Dictionary<string, Material>();

        [MenuItem("Tools/WHO BROKE IT?/Build Complete WHO BROKE IT? Game Now")]
        public static void BuildGame()
        {
            matCache.Clear();
            litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader == null) litShader = Shader.Find("Standard");

            // Save all 10+1 reference-matched PC part prefabs first
            PCPartModelFactory.SaveAllPrefabs("Assets/Prefabs/PCParts");

            // Remove previous roots cleanly
            string[] oldRoots = { RootName, "PC_PANIC_World", "PC_Lockdown_Map" };
            foreach (var rName in oldRoots)
            {
                GameObject old = GameObject.Find(rName);
                if (old != null) Object.DestroyImmediate(old);
            }
            string[] oldTests = { "Plane", "PCCase_Cube", "LoungeSeat_Cube", "PC_Part_Test" };
            foreach (string tn in oldTests)
            {
                GameObject go = GameObject.Find(tn);
                if (go != null) go.SetActive(false);
            }

            GameObject root = new GameObject(RootName);

            // PBR Materials
            Material matOceanDeep = Mat("OceanDeep", new Color(0.05f, 0.24f, 0.42f), 0.88f, 0.05f);
            Material matOceanShallow = Mat("OceanShallow", new Color(0.14f, 0.56f, 0.72f, 0.82f), 0.92f, 0f, true);
            Material matFoam = Mat("Foam", new Color(0.92f, 0.97f, 1f, 0.75f), 0.30f, 0f, true);
            Material matConcrete = Mat("Concrete", new Color(0.83f, 0.82f, 0.79f), 0.24f);
            Material matConcreteDark = Mat("ConcreteDark", new Color(0.45f, 0.48f, 0.52f), 0.30f, 0.08f);
            Material matWall = Mat("Wall", new Color(0.76f, 0.79f, 0.82f), 0.20f);
            Material matFloor = Mat("FloorRoom", new Color(0.68f, 0.71f, 0.75f), 0.35f, 0.05f);
            Material matMetal = Mat("MetalDark", new Color(0.18f, 0.21f, 0.25f), 0.68f, 0.80f);
            Material matSteel = Mat("Steel", new Color(0.68f, 0.72f, 0.76f), 0.76f, 0.86f);
            Material matGlass = Mat("Glass", new Color(0.55f, 0.84f, 0.96f, 0.25f), 0.96f, 0f, true);
            Material matWood = Mat("WoodWarm", new Color(0.54f, 0.36f, 0.22f), 0.26f);
            Material matWoodDark = Mat("WoodDark", new Color(0.32f, 0.20f, 0.12f), 0.26f);
            Material matSofa = Mat("SofaLeather", new Color(0.46f, 0.28f, 0.17f), 0.25f);
            Material matWhite = Mat("White", new Color(0.95f, 0.96f, 0.97f), 0.42f);
            Material matHelipad = Mat("Helipad", new Color(0.24f, 0.32f, 0.40f), 0.30f);
            Material matYellow = Mat("HazardYellow", new Color(0.95f, 0.76f, 0.12f), 0.40f);
            Material matRedGlow = Emit("RedGlow", new Color(0.90f, 0.15f, 0.12f), new Color(1f, 0.18f, 0.12f) * 2.0f);
            Material matGreenGlow = Emit("GreenGlow", new Color(0.16f, 0.85f, 0.36f), new Color(0.20f, 1f, 0.42f) * 1.8f);
            Material matCyanGlow = Emit("CyanGlow", new Color(0.14f, 0.78f, 0.96f), new Color(0.18f, 0.85f, 1f) * 1.7f);
            Material matWarmGlow = Emit("WarmGlow", new Color(1f, 0.86f, 0.62f), new Color(1f, 0.84f, 0.56f) * 1.6f);
            Material matElephantStone = Mat("ElephantStone", new Color(0.58f, 0.59f, 0.60f), 0.22f, 0.05f);
            Material matSoil = Mat("Soil", new Color(0.24f, 0.18f, 0.12f), 0.08f);

            // =========================================================================
            // 0. OCEAN & MARINE LIFE
            // =========================================================================
            GameObject ocean = new GameObject("00_Ocean_MarineLife");
            ocean.transform.SetParent(root.transform);
            Box("Ocean_Deep", ocean.transform, new Vector3(0, -1.7f, 0), new Vector3(240, 0.4f, 240), matOceanDeep, false);
            Box("Ocean_Shallow", ocean.transform, new Vector3(0, -1.45f, 0), new Vector3(72, 0.08f, 72), matOceanShallow, false);

            GameObject whale = PlaceGLBOrFallback("Assets/Models/Animals/humpback-whale.glb", "Whale_Breaching", ocean.transform, new Vector3(24f, 1.2f, 18f), 9.5f, Quaternion.Euler(-24f, -45f, 0f), matOceanDeep);
            Box("Whale_Splash", ocean.transform, new Vector3(24f, -1.35f, 18f), new Vector3(8f, 0.08f, 8f), matFoam, false);

            GameObject shark = PlaceGLBOrFallback("Assets/Models/Animals/great-white-shark.glb", "Shark_Orbiting", ocean.transform, new Vector3(24f, -0.8f, 4f), 4.6f, Quaternion.identity, matConcreteDark);
            SetOrbit(shark, root.transform, 27f, 0.20f, 15f, 0.25f);

            GameObject d1 = PlaceGLBOrFallback("Assets/Models/Animals/bottlenose-dolphin.glb", "Dolphin_1", ocean.transform, new Vector3(22f, -0.2f, -12f), 3.0f, Quaternion.identity, matSteel);
            SetOrbit(d1, root.transform, 24f, 0.28f, -35f, 0.55f);

            GameObject d2 = PlaceGLBOrFallback("Assets/Models/Animals/bottlenose-dolphin.glb", "Dolphin_2", ocean.transform, new Vector3(24f, -0.3f, -15f), 2.8f, Quaternion.identity, matSteel);
            SetOrbit(d2, root.transform, 26f, 0.28f, -48f, 0.50f);

            // =========================================================================
            // 1. CLOSED 7-ROOM RESEARCH STATION (PDF Page 5)
            // =========================================================================
            GameObject station = new GameObject("01_Closed_Station_7Rooms");
            station.transform.SetParent(root.transform);

            // Main foundation slab
            Box("Station_Floor", station.transform, new Vector3(0, -0.5f, 0), new Vector3(40, 1f, 36), matFloor);
            Box("Station_Base", station.transform, new Vector3(0, -1.35f, 0), new Vector3(41, 1.3f, 37), matConcreteDark);

            float wh = 3.2f;
            // Thick concrete perimeter walls with doorways to deck/helipad/dock
            BuildWall(station.transform, "Outer_N", new Vector3(0, 0, 17.8f), new Vector3(40, wh, 0.45f), matWall, matConcreteDark);
            BuildWall(station.transform, "Outer_E", new Vector3(19.8f, 0, 0), new Vector3(0.45f, wh, 36), matWall, matConcreteDark);
            BuildWall(station.transform, "Outer_W_N", new Vector3(-19.8f, 0, 7.5f), new Vector3(0.45f, wh, 21), matWall, matConcreteDark);
            BuildWall(station.transform, "Outer_S_E", new Vector3(11.5f, 0, -17.8f), new Vector3(17, wh, 0.45f), matWall, matConcreteDark);
            BuildWall(station.transform, "Outer_S_W", new Vector3(-11.5f, 0, -17.8f), new Vector3(17, wh, 0.45f), matWall, matConcreteDark);

            // Sliding Doors between closed rooms & blind-corner corridors
            BuildSlidingDoor(station.transform, "Door_Main_Deck", new Vector3(0, 1.35f, -17.8f), Quaternion.identity, matMetal, matSteel, matCyanGlow);
            BuildSlidingDoor(station.transform, "Door_Helipad", new Vector3(-19.8f, 1.35f, -7.0f), Quaternion.Euler(0, 90, 0), matMetal, matSteel, matCyanGlow);

            // Central closed Control Bay octagon-ish ring (corridors surround it!)
            BuildWall(station.transform, "Ctrl_N", new Vector3(0, 0, 5.2f), new Vector3(9.6f, wh, 0.35f), matWall, matConcreteDark);
            BuildWall(station.transform, "Ctrl_E", new Vector3(4.8f, 0, 0.4f), new Vector3(0.35f, wh, 9.6f), matWall, matConcreteDark);
            BuildWall(station.transform, "Ctrl_W", new Vector3(-4.8f, 0, 0.4f), new Vector3(0.35f, wh, 9.6f), matWall, matConcreteDark);
            BuildWall(station.transform, "Ctrl_S_L", new Vector3(-3.3f, 0, -4.4f), new Vector3(3.0f, wh, 0.35f), matWall, matConcreteDark);
            BuildWall(station.transform, "Ctrl_S_R", new Vector3(3.3f, 0, -4.4f), new Vector3(3.0f, wh, 0.35f), matWall, matConcreteDark);
            BuildSlidingDoor(station.transform, "Door_ControlBay", new Vector3(0, 1.35f, -4.4f), Quaternion.identity, matMetal, matSteel, matGlass);

            // Room dividers creating 6 outer closed rooms + central Control Bay = 7 rooms total!
            BuildWall(station.transform, "Div_NW_NE", new Vector3(-7.0f, 0, 12.2f), new Vector3(0.35f, wh, 11.2f), matWall, matConcreteDark);
            BuildWall(station.transform, "Div_NE_Server", new Vector3(7.5f, 0, 12.2f), new Vector3(0.35f, wh, 11.2f), matWall, matConcreteDark);
            BuildWall(station.transform, "Div_Setup_N", new Vector3(-13.4f, 0, 3.0f), new Vector3(12.8f, wh, 0.35f), matWall, matConcreteDark);
            BuildWall(station.transform, "Div_Server_Q", new Vector3(13.8f, 0, 2.0f), new Vector3(12.2f, wh, 0.35f), matWall, matConcreteDark);
            BuildWall(station.transform, "Div_Cafe_Q", new Vector3(6.5f, 0, -11.4f), new Vector3(0.35f, wh, 12.4f), matWall, matConcreteDark);

            // Interior doors
            BuildSlidingDoor(station.transform, "Door_Storage", new Vector3(-7.0f, 1.35f, 8.2f), Quaternion.Euler(0, 90, 0), matMetal, matSteel, matGlass);
            BuildSlidingDoor(station.transform, "Door_Workshop", new Vector3(7.5f, 1.35f, 8.2f), Quaternion.Euler(0, 90, 0), matMetal, matSteel, matGlass);
            BuildSlidingDoor(station.transform, "Door_Setup", new Vector3(-7.0f, 1.35f, -2.0f), Quaternion.Euler(0, 90, 0), matMetal, matSteel, matGlass);

            // ---- Security Cameras Rig (closed rooms & blind corridors) ----
            GameObject camRigObj = new GameObject("SecurityCameraRig");
            camRigObj.transform.SetParent(root.transform);
            SecurityCameraRig camRig = camRigObj.AddComponent<SecurityCameraRig>();
            AddCamPoint(camRig, camRigObj.transform, new Vector3(-17, 2.8f, 15), "Storage (المستودع)");
            AddCamPoint(camRig, camRigObj.transform, new Vector3(0, 2.8f, 15), "Workshop (الورشة)");
            AddCamPoint(camRig, camRigObj.transform, new Vector3(17, 2.8f, 15), "Server Room (السيرفرات)");
            AddCamPoint(camRig, camRigObj.transform, new Vector3(-17, 2.8f, -1), "Setup & OS (السيت أب)");
            AddCamPoint(camRig, camRigObj.transform, new Vector3(0, 2.8f, 3.8f), "Control Bay (التحكم)");
            AddCamPoint(camRig, camRigObj.transform, new Vector3(16, 2.8f, -14), "Quarters (غرفة النوم)");

            // =========================================================================
            // ROOM 1: STORAGE (المستودع) — ALL 8 REFERENCE PC PARTS!
            // =========================================================================
            GameObject rStorage = new GameObject("Room_01_Storage");
            rStorage.transform.SetParent(station.transform);
            PlaceGLBOrFallback("Assets/Models/Furniture/industrial-metal-shelving-unit.glb", "Shelf_1", rStorage.transform, new Vector3(-16.5f, 0, 14.5f), 2.8f, Quaternion.identity, matMetal);
            PlaceGLBOrFallback("Assets/Models/Furniture/industrial-metal-shelving-unit.glb", "Shelf_2", rStorage.transform, new Vector3(-11.5f, 0, 14.5f), 2.8f, Quaternion.identity, matMetal);
            PlaceGLBOrFallback("Assets/Models/Furniture/plain-cardboard-box.glb", "Box_1", rStorage.transform, new Vector3(-17.2f, 0, 10.6f), 1.0f, Quaternion.identity, matWood);
            PlaceGLBOrFallback("Assets/Models/Furniture/open-cardboard-box.glb", "Box_2", rStorage.transform, new Vector3(-15.5f, 0, 10.6f), 1.0f, Quaternion.Euler(0, 35, 0), matWood);

            // Display table with all 8 reference-matched PC parts ready to pick up!
            Box("Storage_Parts_Table", rStorage.transform, new Vector3(-13.5f, 0.45f, 8.8f), new Vector3(6.2f, 0.9f, 1.8f), matMetal);
            PCPartType[] storageParts = { PCPartType.Case, PCPartType.Motherboard, PCPartType.CPU, PCPartType.RAM, PCPartType.SSD, PCPartType.GPU, PCPartType.PSU, PCPartType.Cooler };
            for (int i = 0; i < storageParts.Length; i++)
            {
                PCPartModelFactory.BuildPart(storageParts[i], rStorage.transform, new Vector3(-16.0f + i * 0.72f, 0.92f, 8.8f), 1.15f, true);
            }

            // =========================================================================
            // ROOM 2: WORKSHOP (الورشة) — PC Build Workbench + Breaker
            // =========================================================================
            GameObject rWorkshop = new GameObject("Room_02_Workshop");
            rWorkshop.transform.SetParent(station.transform);
            BuildWorkbench(rWorkshop.transform, "PC_Build_Workbench", new Vector3(0.0f, 0, 13.5f), matWhite, matMetal);
            BuildWorkbench(rWorkshop.transform, "PC_Build_Workbench_2", new Vector3(-3.8f, 0, 10.2f), matWhite, matMetal);
            PlaceGLBOrFallback("Assets/Models/Furniture/low-poly-office-swivel-chair.glb", "Workshop_Chair", rWorkshop.transform, new Vector3(0.0f, 0, 11.4f), 1.0f, Quaternion.identity, matMetal);
            // Reference GPU & RAM showcase on secondary bench
            PCPartModelFactory.BuildPart(PCPartType.GPU, rWorkshop.transform, new Vector3(-4.2f, 0.92f, 10.2f), 1.35f, false);
            PCPartModelFactory.BuildPart(PCPartType.RAM, rWorkshop.transform, new Vector3(-3.3f, 0.92f, 10.2f), 1.45f, false);

            // =========================================================================
            // ROOM 3: SERVER ROOM (غرفة السيرفرات) — Racks, Upload Files, Power Breaker
            // =========================================================================
            GameObject rServer = new GameObject("Room_03_ServerRoom");
            rServer.transform.SetParent(station.transform);
            for (int i = 0; i < 3; i++)
            {
                GameObject rack = PlaceGLBOrFallback("Assets/Models/Tech/sci-fi-server-rack.glb", $"Server_Rack_{i + 1}", rServer.transform, new Vector3(11.0f + i * 2.4f, 0, 14.5f), 2.6f, Quaternion.identity, matMetal);
                GameObject led = Box("Online_LED", rack.transform, new Vector3(0, 1.05f, 0), new Vector3(0.25f, 0.08f, 0.25f), matGreenGlow, false);
                led.SetActive(false);
                if (rack.GetComponent<Collider>() == null) rack.AddComponent<BoxCollider>();
                ServerRackDelivery srd = rack.AddComponent<ServerRackDelivery>();
                SetRef(srd, "onlineIndicatorLight", led);
            }
            // Task 8: Upload Files
            BuildTaskStation(rServer.transform, "Station_UploadFiles", new Vector3(13.4f, 0, 8.2f), TaskId.UploadFiles, "[E] إرسال / رفع الملفات (Upload)", 4.5f, false, true, matCyanGlow, matGreenGlow);
            // Task 9: Power Breaker (SabotageBreaker)
            GameObject brk = Box("Power_Breaker", rServer.transform, new Vector3(18.9f, 1.3f, 9.5f), new Vector3(0.45f, 1.25f, 0.85f), matConcreteDark);
            GameObject brkOn = Box("Breaker_Online", rServer.transform, new Vector3(18.65f, 1.65f, 9.5f), new Vector3(0.08f, 0.16f, 0.36f), matGreenGlow, false);
            GameObject brkOff = Box("Breaker_Offline", rServer.transform, new Vector3(18.65f, 1.35f, 9.5f), new Vector3(0.08f, 0.16f, 0.36f), matRedGlow, false);
            SabotageBreaker sb = brk.AddComponent<SabotageBreaker>();
            SetRef(sb, "onlineLight", brkOn);
            SetRef(sb, "offlineLight", brkOff);

            // =========================================================================
            // ROOM 4: SETUP & OS ROOM (غرفة السيت أب وتثبيت النظام) — White Case + Orange KB + Mouse + Monitor!
            // =========================================================================
            GameObject rSetup = new GameObject("Room_04_Setup_OS");
            rSetup.transform.SetParent(station.transform);
            Box("Setup_Desk", rSetup.transform, new Vector3(-13.8f, 0.45f, -3.5f), new Vector3(4.2f, 0.9f, 1.5f), matWood);
            PCPartModelFactory.BuildPart(PCPartType.Case, rSetup.transform, new Vector3(-12.3f, 0.90f, -3.4f), 1.4f, false);
            PCPartModelFactory.BuildPart(PCPartType.Monitor, rSetup.transform, new Vector3(-13.8f, 0.90f, -3.85f), 1.5f, false);
            PCPartModelFactory.BuildPart(PCPartType.Keyboard, rSetup.transform, new Vector3(-13.8f, 0.90f, -3.20f), 1.5f, false);
            PCPartModelFactory.BuildPart(PCPartType.Mouse, rSetup.transform, new Vector3(-13.15f, 0.90f, -3.20f), 1.6f, false);
            PlaceGLBOrFallback("Assets/Models/Furniture/executive-leather-office-chair.glb", "Setup_Chair", rSetup.transform, new Vector3(-13.8f, 0, -1.8f), 1.15f, Quaternion.Euler(0, 180, 0), matMetal);

            // Tasks 4, 5, 6 in Setup Room
            BuildTaskStation(rSetup.transform, "Station_AssembleSetup", new Vector3(-16.2f, 0, -3.5f), TaskId.AssembleSetup, "[E] تجميع السيت أب بالكامل", 3.5f, false, false, matCyanGlow, matGreenGlow);
            BuildTaskStation(rSetup.transform, "Station_InstallOS", new Vector3(-15.5f, 0, -6.2f), TaskId.InstallOS, "[E] تثبيت النظام (OS Install 0%→100%)", 6.0f, false, true, matCyanGlow, matGreenGlow);
            BuildTaskStation(rSetup.transform, "Station_InstallDrivers", new Vector3(-12.5f, 0, -6.2f), TaskId.InstallDrivers, "[E] تثبيت التعريفات (Drivers)", 4.5f, false, true, matCyanGlow, matGreenGlow);

            // =========================================================================
            // ROOM 5: CENTRAL CONTROL BAY (غرفة التحكم المركزية) — Download Files & Cameras
            // =========================================================================
            GameObject rControl = new GameObject("Room_05_ControlBay");
            rControl.transform.SetParent(station.transform);
            PlaceGLBOrFallback("Assets/Models/Tech/sci-fi-control-panel.glb", "Control_Console_1", rControl.transform, new Vector3(0, 0, 1.8f), 2.8f, Quaternion.identity, matMetal);
            PlaceGLBOrFallback("Assets/Models/Furniture/curved-gaming-monitor.glb", "Control_Monitor", rControl.transform, new Vector3(0, 0.95f, 1.8f), 1.1f, Quaternion.identity, matCyanGlow);
            PlaceGLBOrFallback("Assets/Models/Furniture/low-poly-office-swivel-chair.glb", "Control_Chair", rControl.transform, new Vector3(0, 0, -0.2f), 1.0f, Quaternion.identity, matMetal);
            // Task 7: Download Files
            BuildTaskStation(rControl.transform, "Station_DownloadFiles", new Vector3(-2.6f, 0, 1.2f), TaskId.DownloadFiles, "[E] تحميل ملفات النظام (Download)", 5.0f, false, true, matCyanGlow, matGreenGlow);

            // =========================================================================
            // ROOM 6: CAFETERIA (الكافتيريا) — Dining + Fridge + Coffee + Vending + Setup Peripherals!
            // =========================================================================
            GameObject rCafe = new GameObject("Room_06_Cafeteria");
            rCafe.transform.SetParent(station.transform);
            PlaceGLBOrFallback("Assets/Models/Furniture/dining-table-set.glb", "Cafe_Dining", rCafe.transform, new Vector3(1.5f, 0, -11.5f), 2.2f, Quaternion.identity, matWood);
            PlaceGLBOrFallback("Assets/Models/Furniture/double-door-refrigerator.glb", "Cafe_Fridge", rCafe.transform, new Vector3(4.5f, 0, -15.5f), 2.1f, Quaternion.identity, matSteel);
            PlaceGLBOrFallback("Assets/Models/Tech/outdoor-vending-machine.glb", "Cafe_Vending", rCafe.transform, new Vector3(4.5f, 0, -12.6f), 2.1f, Quaternion.identity, matMetal);
            PlaceGLBOrFallback("Assets/Models/Furniture/drip-coffee-maker.glb", "Cafe_Coffee", rCafe.transform, new Vector3(-2.5f, 0.92f, -15.2f), 0.45f, Quaternion.identity, matMetal);
            Box("Cafe_Counter", rCafe.transform, new Vector3(-2.5f, 0.45f, -15.2f), new Vector3(3.4f, 0.9f, 1.0f), matWoodDark);
            // Setup peripheral pickups (Task 3)
            PCPartModelFactory.BuildPart(PCPartType.Keyboard, rCafe.transform, new Vector3(-1.4f, 0.92f, -15.0f), 1.3f, true);
            PCPartModelFactory.BuildPart(PCPartType.Mouse, rCafe.transform, new Vector3(-0.7f, 0.92f, -15.0f), 1.5f, true);
            PCPartModelFactory.BuildPart(PCPartType.Monitor, rCafe.transform, new Vector3(-3.6f, 0.92f, -15.0f), 1.1f, true);

            // =========================================================================
            // ROOM 7: SLEEPING QUARTERS (غرفة النوم) — Bunk Beds & Lockers
            // =========================================================================
            GameObject rQuarters = new GameObject("Room_07_Quarters");
            rQuarters.transform.SetParent(station.transform);
            PlaceGLBOrFallback("Assets/Models/Furniture/metal-bunk-bed.glb", "Bunk_Bed_1", rQuarters.transform, new Vector3(13.0f, 0, -12.0f), 2.2f, Quaternion.identity, matMetal);
            PlaceGLBOrFallback("Assets/Models/Furniture/metal-bunk-bed.glb", "Bunk_Bed_2", rQuarters.transform, new Vector3(16.6f, 0, -12.0f), 2.2f, Quaternion.identity, matMetal);
            PlaceGLBOrFallback("Assets/Models/Furniture/sci-fi-storage-locker.glb", "Locker_1", rQuarters.transform, new Vector3(18.0f, 0, -5.0f), 2.0f, Quaternion.Euler(0, -90, 0), matSteel);
            PlaceGLBOrFallback("Assets/Models/Furniture/metal-school-locker.glb", "Locker_2", rQuarters.transform, new Vector3(18.0f, 0, -7.2f), 2.0f, Quaternion.Euler(0, -90, 0), matSteel);

            // =========================================================================
            // 2. OUTDOOR DECK (Meeting Table w/ 16 seats, Helipad, Wooden Dock, Planters)
            // =========================================================================
            GameObject deck = new GameObject("02_Outdoor_Deck");
            deck.transform.SetParent(root.transform);
            Box("Deck_Slab", deck.transform, new Vector3(-4, -0.5f, -26.5f), new Vector3(48, 1f, 18), matConcrete);

            // ---- BIG ROUND MEETING TABLE + 16 SEATS (PDF Page 7!) ----
            Vector3 meetCenter = new Vector3(0, 0, -26.5f);
            Cyl("Meeting_Rug", deck.transform, meetCenter + Vector3.up * 0.02f, new Vector3(9.6f, 0.04f, 9.6f), matConcreteDark, false);
            Cyl("Meeting_Table_Base", deck.transform, meetCenter + Vector3.up * 0.42f, new Vector3(1.6f, 0.42f, 1.6f), matMetal);
            Cyl("Meeting_Table_Top", deck.transform, meetCenter + Vector3.up * 0.85f, new Vector3(4.6f, 0.09f, 4.6f), matWhite);
            Cyl("Meeting_Table_Inlay", deck.transform, meetCenter + Vector3.up * 0.90f, new Vector3(2.2f, 0.02f, 2.2f), matWood, false);
            GameObject redBtn = Cyl("Meeting_Alarm_Button", deck.transform, meetCenter + Vector3.up * 0.99f, new Vector3(0.62f, 0.09f, 0.62f), matRedGlow);
            redBtn.AddComponent<MeetingAlarmButton>();

            // 16 chairs around the round table!
            for (int i = 0; i < PCPanicConfig.MaxPlayers; i++)
            {
                float a = (i * (360f / PCPanicConfig.MaxPlayers)) * Mathf.Deg2Rad;
                Vector3 cpos = meetCenter + new Vector3(Mathf.Cos(a) * 3.15f, 0, Mathf.Sin(a) * 3.15f);
                Box($"Meet_Seat_{i + 1:00}", deck.transform, cpos + Vector3.up * 0.45f, new Vector3(0.55f, 0.12f, 0.55f), matSofa, false).transform.LookAt(new Vector3(meetCenter.x, cpos.y + 0.45f, meetCenter.z));
            }

            // ---- HELIPAD (H) + Task 11 ----
            Vector3 heliCenter = new Vector3(-20f, 0.05f, -26.5f);
            Box("Helipad_Pad", deck.transform, heliCenter, new Vector3(9.5f, 0.1f, 9.5f), matHelipad);
            Box("H_L", deck.transform, heliCenter + new Vector3(-1.3f, 0.07f, 0), new Vector3(0.6f, 0.02f, 4.2f), matWhite, false);
            Box("H_R", deck.transform, heliCenter + new Vector3(1.3f, 0.07f, 0), new Vector3(0.6f, 0.02f, 4.2f), matWhite, false);
            Box("H_M", deck.transform, heliCenter + new Vector3(0, 0.07f, 0), new Vector3(2.8f, 0.02f, 0.6f), matWhite, false);
            PlaceGLBOrFallback("Assets/Models/Exterior/airport-windsock.glb", "Windsock", deck.transform, heliCenter + new Vector3(-4.0f, 0, 4.0f), 3.0f, Quaternion.identity, matYellow);
            BuildTaskStation(deck.transform, "Station_HelipadSignal", heliCenter + new Vector3(4.0f, 0, 3.2f), TaskId.CheckHelipadSignal, "[E] التحقق من إشارة المهبط (H)", 3.5f, false, false, matYellow, matGreenGlow);

            // ---- WOODEN DOCK + CRANE + GENERATOR FUEL (Task 10) ----
            Vector3 dockPos = new Vector3(14f, -0.3f, -38.5f);
            PlaceGLBOrFallback("Assets/Models/Exterior/wooden-dock-pier.glb", "Wooden_Dock", deck.transform, dockPos, 9.0f, Quaternion.identity, matWood);
            PlaceGLBOrFallback("Assets/Models/Exterior/port-container-crane.glb", "Dock_Crane", deck.transform, new Vector3(18.5f, 0, -34.0f), 5.5f, Quaternion.identity, matYellow);
            PlaceGLBOrFallback("Assets/Models/Exterior/life-buoy-ring.glb", "Life_Buoy", deck.transform, new Vector3(11.0f, 0.6f, -35.5f), 0.9f, Quaternion.identity, matRedGlow);
            BuildTaskStation(deck.transform, "Station_FuelGenerator", new Vector3(14.0f, 0, -32.8f), TaskId.RefuelGenerator, "[E] تعبئة وقود المولّد (Dock)", 4.0f, false, false, matYellow, matGreenGlow);

            // ---- PLANTERS: PARROTS + PALM + ELEPHANT STATUE ----
            Box("Planter_Parrots", deck.transform, new Vector3(-9.5f, 0.35f, -22.0f), new Vector3(5.6f, 0.7f, 3.6f), matConcreteDark);
            Box("Planter_Parrots_Soil", deck.transform, new Vector3(-9.5f, 0.72f, -22.0f), new Vector3(5.1f, 0.08f, 3.1f), matSoil, false);
            PlaceGLBOrFallback("Assets/Models/Nature/palm-tree.glb", "Tropical_Palm", deck.transform, new Vector3(-9.5f, 0.74f, -22.0f), 5.2f, Quaternion.identity, matGreenGlow);
            PlaceGLBOrFallback("Assets/Models/Nature/cartoon-fern.glb", "Fern_1", deck.transform, new Vector3(-11.2f, 0.74f, -21.2f), 1.3f, Quaternion.identity, matGreenGlow);
            PlaceGLBOrFallback("Assets/Models/Animals/cockatiel.glb", "Parrot_Cockatiel", deck.transform, new Vector3(-8.0f, 0.74f, -21.5f), 0.95f, Quaternion.identity, matYellow);
            PlaceGLBOrFallback("Assets/Models/Animals/green-parrot.glb", "Parrot_Green", deck.transform, new Vector3(-10.8f, 0.74f, -22.8f), 0.95f, Quaternion.identity, matGreenGlow);

            Box("Planter_Elephant", deck.transform, new Vector3(-10.0f, 0.35f, -31.5f), new Vector3(4.0f, 0.7f, 4.0f), matConcreteDark);
            GameObject ele = PlaceGLBOrFallback("Assets/Models/Animals/african-elephant.glb", "Elephant_Statue", deck.transform, new Vector3(-10.0f, 0.72f, -31.5f), 2.5f, Quaternion.Euler(0, 40, 0), matElephantStone);
            foreach (var rend in ele.GetComponentsInChildren<Renderer>()) rend.sharedMaterial = matElephantStone;

            // =========================================================================
            // 3. ELEVATED PANORAMIC PRE-MATCH LOBBY (PDF Page 4!)
            // =========================================================================
            GameObject lobby = new GameObject("03_Elevated_Panoramic_Lobby");
            lobby.transform.SetParent(root.transform);
            Vector3 lc = new Vector3(0, 14f, -44f);
            Box("Lobby_Floor", lobby.transform, lc + Vector3.down * 0.25f, new Vector3(22, 0.5f, 14), matFloor);
            Box("Lobby_Ceiling", lobby.transform, lc + Vector3.up * 4.25f, new Vector3(22, 0.4f, 14), matConcreteDark);
            // Panoramic front glass overlooking the ENTIRE station & whale!
            Box("Lobby_Glass_Front", lobby.transform, lc + new Vector3(0, 2.0f, 6.85f), new Vector3(21.4f, 4.0f, 0.16f), matGlass);
            Box("Lobby_Wall_Back", lobby.transform, lc + new Vector3(0, 2.0f, -6.85f), new Vector3(22, 4.0f, 0.35f), matWall);
            Box("Lobby_Wall_L", lobby.transform, lc + new Vector3(-10.85f, 2.0f, 0), new Vector3(0.35f, 4.0f, 14), matWall);
            Box("Lobby_Wall_R", lobby.transform, lc + new Vector3(10.85f, 2.0f, 0), new Vector3(0.35f, 4.0f, 14), matWall);
            // Lobby furniture + countdown wall screen
            Cyl("Lobby_Table", lobby.transform, lc + new Vector3(0, 0.55f, 0.5f), new Vector3(3.2f, 0.08f, 3.2f), matWhite);
            PlaceGLBOrFallback("Assets/Models/Furniture/l-shaped-sectional-sofa.glb", "Lobby_Sofa_1", lobby.transform, lc + new Vector3(-4.2f, 0, -0.5f), 3.6f, Quaternion.Euler(0, 90, 0), matSofa);
            PlaceGLBOrFallback("Assets/Models/Furniture/beige-three-seat-sofa.glb", "Lobby_Sofa_2", lobby.transform, lc + new Vector3(4.2f, 0, -0.5f), 3.0f, Quaternion.Euler(0, -90, 0), matSofa);
            Box("Countdown_Screen", lobby.transform, lc + new Vector3(0, 3.1f, 6.55f), new Vector3(4.8f, 1.4f, 0.15f), matCyanGlow, false);
            Box("Host_Kiosk", lobby.transform, lc + new Vector3(3.2f, 0.65f, 2.8f), new Vector3(1.1f, 1.3f, 0.7f), matMetal);

            // =========================================================================
            // 4. 16 NORMAL EVERYDAY CREW CHARACTERS & SPAWN POINTS (NO SPACESUITS!)
            // =========================================================================
            GameObject chars = new GameObject("04_Crew_16_Players");
            chars.transform.SetParent(root.transform);

            GameObject spawnRoot = new GameObject("SpawnPoints_16");
            spawnRoot.transform.SetParent(root.transform);

            Transform localLobbyAnchor = new GameObject("Local_Lobby_Anchor").transform;
            localLobbyAnchor.SetParent(spawnRoot.transform);
            localLobbyAnchor.position = lc + new Vector3(0, 0.15f, -3.0f);
            localLobbyAnchor.LookAt(lc + new Vector3(0, 0.15f, 2.0f));

            Transform localMatchAnchor = new GameObject("Local_Match_Anchor").transform;
            localMatchAnchor.SetParent(spawnRoot.transform);
            localMatchAnchor.position = new Vector3(0, 0.15f, -21.8f);
            localMatchAnchor.LookAt(new Vector3(0, 0.15f, 0));

            List<Transform> crewMembers = new List<Transform>();
            PlayerController localPC = null;
            PlayerInteractor localPI = null;

            for (int i = 0; i < PCPanicConfig.MaxPlayers; i++)
            {
                float a = (i * (360f / PCPanicConfig.MaxPlayers)) * Mathf.Deg2Rad;
                Vector3 sp = lc + new Vector3(Mathf.Cos(a) * 6.5f, 0.02f, Mathf.Sin(a) * 3.8f);
                GameObject pt = new GameObject($"Lobby_Spawn_{i + 1:00}");
                pt.transform.SetParent(spawnRoot.transform);
                pt.transform.position = sp;
                pt.transform.LookAt(new Vector3(lc.x, sp.y, lc.z));

                GameObject crewObj = PCPanicCharacterFactory.BuildCasualCrewMember(i, chars.transform, i == 0 ? localLobbyAnchor.position : sp, lc, isLocalPlayer: (i == 0));
                crewMembers.Add(crewObj.transform);
                if (i == 0)
                {
                    localPC = crewObj.AddComponent<PlayerController>();
                    localPI = crewObj.GetComponent<PlayerInteractor>();
                }
            }

            chars.AddComponent<CrewLineup>().Configure(localPC, crewMembers);

            // =========================================================================
            // 5. CAMERAS, LIGHTING & SYSTEMS
            // =========================================================================
            Camera isoCam = Camera.main;
            if (isoCam != null)
            {
                isoCam.orthographic = true;
                isoCam.orthographicSize = 26f;
                isoCam.transform.position = new Vector3(-34f, 34f, -48f);
                isoCam.transform.rotation = Quaternion.Euler(35f, 38f, 0f);
                if (isoCam.GetComponent<IsometricCameraController>() == null)
                    isoCam.gameObject.AddComponent<IsometricCameraController>();
            }

            // First-person camera mounted on local player (matching PDF Pages 6-7)
            if (localPC != null)
            {
                GameObject eye = new GameObject("FP_EyePoint");
                eye.transform.SetParent(localPC.transform, false);
                eye.transform.localPosition = new Vector3(0, 1.56f, 0.14f);
                GameObject fpCamObj = new GameObject("FirstPersonCamera");
                fpCamObj.transform.SetParent(eye.transform, false);
                Camera fpCam = fpCamObj.AddComponent<Camera>();
                fpCam.fieldOfView = 70f;
                fpCam.nearClipPlane = 0.08f;
                localPC.Configure(eye.transform, fpCam, isoCam);
            }

            Light sun = Object.FindAnyObjectByType<Light>();
            if (sun != null && sun.type == LightType.Directional)
            {
                sun.color = new Color(1f, 0.94f, 0.85f);
                sun.intensity = 1.4f;
                sun.shadows = LightShadows.Soft;
                sun.transform.rotation = Quaternion.Euler(46f, -36f, 0f);
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.56f, 0.74f, 0.92f);
            RenderSettings.ambientEquatorColor = new Color(0.45f, 0.56f, 0.68f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.30f, 0.38f);

            // Core Game Systems
            GameObject sys = new GameObject("05_Systems");
            sys.transform.SetParent(root.transform);
            SerializedObject manager = new SerializedObject(sys.AddComponent<GameManager>());
            manager.FindProperty("matchSyncPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<MatchSync>("Assets/Prefabs/MatchSync.prefab");
            manager.ApplyModifiedPropertiesWithoutUndo();
            sys.AddComponent<TaskManager>();
            sys.AddComponent<ProximityVoiceManager>();
            sys.AddComponent<CharacterSpawnManager>();

            GameObject mod = new GameObject("ModerationSystem");
            mod.transform.SetParent(sys.transform);
            mod.AddComponent<ProfanityFilter>();
            mod.AddComponent<PlayerBanManager>();
            ChatModerationGuard guard = mod.AddComponent<ChatModerationGuard>();

            PCPanicUI ui = sys.AddComponent<PCPanicUI>();
            ui.Configure(localPC, localPI, guard, localLobbyAnchor, localMatchAnchor);

            // Save scene
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), "Assets/Scenes/SampleScene.unity");
            Debug.Log("[WHO BROKE IT?] Built complete world: 16 players, 12 tasks, 7 closed rooms, elevated Lobby, 10 reference PC parts, reversible PlayerBanManager!");
        }

        // ---------------- HELPERS ----------------
        private static Material Mat(string name, Color c, float smooth = 0.25f, float metal = 0f, bool transparent = false)
        {
            if (matCache.TryGetValue(name, out var m)) return m;
            m = new Material(litShader) { name = "PCPanic_" + name };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Color")) m.SetColor("_Color", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            if (transparent)
            {
                if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
                m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.renderQueue = 3000;
            }
            matCache[name] = m;
            return m;
        }

        private static Material Emit(string name, Color baseCol, Color glow)
        {
            Material m = Mat(name, baseCol, 0.6f, 0.05f);
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", glow);
            // URP turns _EMISSION off when a scene loads unless this flag is set
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
            return m;
        }

        private static GameObject Box(string n, Transform p, Vector3 pos, Vector3 scale, Material mat, bool col = true)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = n; g.transform.SetParent(p); g.transform.position = pos; g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = mat;
            if (!col) Object.DestroyImmediate(g.GetComponent<Collider>());
            return g;
        }

        private static GameObject Cyl(string n, Transform p, Vector3 pos, Vector3 scale, Material mat, bool col = true)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            g.name = n; g.transform.SetParent(p); g.transform.position = pos; g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = mat;
            // The default capsule bulges far above and below a flat cylinder
            Object.DestroyImmediate(g.GetComponent<Collider>());
            if (col) g.AddComponent<MeshCollider>();
            return g;
        }

        private static void BuildWall(Transform p, string n, Vector3 basePos, Vector3 scale, Material wall, Material cap)
        {
            Box(n, p, basePos + Vector3.up * (scale.y * 0.5f), scale, wall);
            Box(n + "_Cap", p, basePos + Vector3.up * (scale.y + 0.06f), new Vector3(scale.x + 0.1f, 0.12f, scale.z + 0.1f), cap, false);
        }

        private static void BuildSlidingDoor(Transform p, string n, Vector3 pos, Quaternion rot, Material frame, Material trim, Material leaf)
        {
            GameObject d = new GameObject(n);
            d.transform.SetParent(p); d.transform.position = pos; d.transform.rotation = rot;
            BoxCollider trig = d.AddComponent<BoxCollider>();
            trig.isTrigger = true; trig.size = new Vector3(3.4f, 2.7f, 3.2f);
            Box("LFrame", d.transform, d.transform.TransformPoint(new Vector3(-1.45f, 0, 0)), new Vector3(0.3f, 2.7f, 0.45f), frame, false).transform.rotation = rot;
            Box("RFrame", d.transform, d.transform.TransformPoint(new Vector3(1.45f, 0, 0)), new Vector3(0.3f, 2.7f, 0.45f), frame, false).transform.rotation = rot;
            Box("Header", d.transform, d.transform.TransformPoint(new Vector3(0, 1.38f, 0)), new Vector3(3.2f, 0.3f, 0.48f), trim, false).transform.rotation = rot;

            GameObject left = Box("LeftLeaf", d.transform, d.transform.TransformPoint(new Vector3(-0.62f, -0.04f, 0)), new Vector3(1.22f, 2.5f, 0.14f), leaf, false);
            left.transform.rotation = rot;
            GameObject right = Box("RightLeaf", d.transform, d.transform.TransformPoint(new Vector3(0.62f, -0.04f, 0)), new Vector3(1.22f, 2.5f, 0.14f), leaf, false);
            right.transform.rotation = rot;

            SlidingDoor sd = d.AddComponent<SlidingDoor>();
            SetRef(sd, "leftLeaf", left.transform);
            SetRef(sd, "rightLeaf", right.transform);
        }

        private static void BuildWorkbench(Transform p, string n, Vector3 pos, Material top, Material metal)
        {
            GameObject wb = new GameObject(n);
            wb.transform.SetParent(p); wb.transform.position = pos;
            Box("Top", wb.transform, pos + Vector3.up * 0.86f, new Vector3(3.2f, 0.1f, 1.5f), top);
            wb.AddComponent<BoxCollider>().size = new Vector3(3.2f, 1.4f, 1.6f);
            PCWorkbench script = wb.AddComponent<PCWorkbench>();
            PCPartType[] order = { PCPartType.Case, PCPartType.Motherboard, PCPartType.CPU, PCPartType.Cooler, PCPartType.RAM, PCPartType.SSD, PCPartType.GPU, PCPartType.PSU };
            SerializedObject so = new SerializedObject(script);
            SerializedProperty list = so.FindProperty("orderedSlots");
            list.ClearArray();
            for (int i = 0; i < order.Length; i++)
            {
                GameObject sObj = new GameObject($"Slot_{order[i]}");
                sObj.transform.SetParent(wb.transform, false);
                sObj.transform.localPosition = new Vector3(-1.25f + i * 0.36f, 0.94f, 0);
                AssemblySlot slot = sObj.AddComponent<AssemblySlot>();
                SerializedObject sSO = new SerializedObject(slot);
                sSO.FindProperty("requiredType").enumValueIndex = (int)order[i];
                sSO.ApplyModifiedPropertiesWithoutUndo();
                list.InsertArrayElementAtIndex(i);
                list.GetArrayElementAtIndex(i).objectReferenceValue = slot;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildTaskStation(Transform p, string name, Vector3 pos, TaskId id, string prompt, float duration, bool instant, bool needsPower, Material activeMat, Material doneMat)
        {
            GameObject st = new GameObject(name);
            st.transform.SetParent(p);
            st.transform.position = pos;
            Box("Pedestal", st.transform, pos + Vector3.up * 0.65f, new Vector3(1.1f, 1.3f, 0.9f), activeMat);
            GameObject activeLed = Box("ActiveLED", st.transform, pos + Vector3.up * 1.48f, new Vector3(0.45f, 0.18f, 0.45f), activeMat, false);
            GameObject doneLed = Box("DoneLED", st.transform, pos + Vector3.up * 1.48f, new Vector3(0.45f, 0.18f, 0.45f), doneMat, false);
            TaskStation ts = st.AddComponent<TaskStation>();
            ts.Configure(id, prompt, duration, instant, needsPower, activeLed, doneLed);
        }

        private static void AddCamPoint(SecurityCameraRig rig, Transform p, Vector3 pos, string label)
        {
            GameObject cp = new GameObject("Cam_" + label);
            cp.transform.SetParent(p); cp.transform.position = pos;
            rig.AddCameraPoint(cp.transform, label);
        }

        private static GameObject PlaceGLBOrFallback(string assetPath, string objName, Transform parent, Vector3 pos, float targetMaxDim, Quaternion rot, Material fallbackMat)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            GameObject go;
            if (prefab != null)
            {
                go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                go.name = objName;
                go.transform.position = pos;
                go.transform.rotation = rot;

                // Normalize scale to targetMaxDim cleanly
                var rends = go.GetComponentsInChildren<Renderer>();
                if (rends.Length > 0)
                {
                    Bounds b = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                    float max = Mathf.Max(b.size.x, b.size.y, b.size.z, 0.01f);
                    go.transform.localScale *= (targetMaxDim / max);

                    // Ground nicely on Y = pos.y
                    Bounds b2 = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) b2.Encapsulate(rends[i].bounds);
                    go.transform.position += Vector3.up * (pos.y - b2.min.y);
                }
            }
            else
            {
                go = Box(objName, parent, pos + Vector3.up * (targetMaxDim * 0.35f), Vector3.one * (targetMaxDim * 0.5f), fallbackMat);
                go.transform.rotation = rot;
            }
            return go;
        }

        private static void SetOrbit(GameObject go, Transform center, float radius, float speed, float startAngle, float bob)
        {
            var o = go.AddComponent<MarineOrbit>();
            SetRef(o, "orbitCenter", center);
            SetFloat(o, "radius", radius);
            SetFloat(o, "orbitSpeed", speed);
            SetFloat(o, "startAngleDeg", startAngle);
            SetFloat(o, "bobAmplitude", bob);
        }

        private static void SetRef(Object target, string field, Object val)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(field);
            if (prop != null) { prop.objectReferenceValue = val; so.ApplyModifiedPropertiesWithoutUndo(); }
        }

        private static void SetFloat(Object target, string field, float val)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty(field);
            if (prop != null) { prop.floatValue = val; so.ApplyModifiedPropertiesWithoutUndo(); }
        }
    }
}
#endif
