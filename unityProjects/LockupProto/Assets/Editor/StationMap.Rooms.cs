#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEngine;
using PCLockdown.Core;
using PCLockdown.Gameplay;
using PCLockdown.PCBuilding;

namespace PCLockdown.EditorTools
{
    /// <summary>What stands in the seven rooms. Places are given from the middle of the room: east, then north.</summary>
    public static partial class StationMap
    {
        private const float North = 0f, East = 90f, South = 180f, West = 270f;

        private static readonly PCPartType[] BuildOrder =
        {
            PCPartType.Case, PCPartType.Motherboard, PCPartType.CPU, PCPartType.Cooler, PCPartType.RAM, PCPartType.SSD, PCPartType.GPU, PCPartType.PSU
        };

        private static Material Wood => MapKit.Mat("Wood", new Color(0.66f, 0.46f, 0.28f), 0.3f, 0f, "planks", 2f);
        private static Material Cardboard => MapKit.Mat("Cardboard", new Color(0.80f, 0.60f, 0.38f), 0.1f, 0f, "cardboard", 0.8f);
        private static Material Yellow => MapKit.Mat("Yellow", new Color(0.95f, 0.70f, 0.10f), 0.4f);
        private static Material Red => MapKit.Mat("Red", new Color(0.80f, 0.16f, 0.13f), 0.4f);
        private static Material Tyre => MapKit.Mat("Tyre", new Color(0.06f, 0.06f, 0.07f), 0.15f);
        private static Material Tiles => MapKit.Mat("BathTiles", new Color(0.78f, 0.90f, 0.94f), 0.6f, 0f, "floor_tiles", 1f);

        private static Material Screen(string picture, float strength = 1.3f) => MapKit.Glow("Screen_" + picture, Color.white, strength, "screen_" + picture);
        private static Material Neon(string name, Color color) => MapKit.Glow("Neon" + name, color, 3.2f);

        // ---------------------------------------------------------------- Storage

        private static void FurnishStorage(Wing room)
        {
            MapMesh things = new MapMesh(), boxes = new MapMesh(), marks = new MapMesh();
            Random.InitState(7);

            // The rows end at the wall, so whoever is between them can be cornered
            foreach (float north in new[] { 5.2f, 1.7f, -1.8f })
            foreach (float east in new[] { -7.4f, -4.7f })
                Shelf(boxes, room, east, north, north > 3f ? South : North);
            foreach (float north in new[] { -4.4f, -7.1f }) Shelf(boxes, room, 8f, north, West);

            Pallet(things, boxes, room.At(6.6f, 6.6f), 12f, 3);
            Pallet(things, boxes, room.At(6.9f, 3.1f), -6f, 2);
            Pallet(things, boxes, room.At(3f, 7.3f), 4f, 2);
            Pallet(things, boxes, room.At(5f, -7.6f), 8f, 1);
            Pallet(things, boxes, room.At(-7.8f, -5f), 5f, 2);
            Pallet(things, boxes, room.At(-7.7f, -7.4f), -7f, 3);
            Forklift(things, room.At(3.4f, 3.8f), 200f);
            Forklift(things, room.At(4.4f, -4.4f), 80f);

            foreach (float east in new[] { 5f, -6f }) RollerDoor(things, room.At(east, 8.78f), South, 3.4f, 3.2f);
            RollerDoor(things, room.At(8.78f, 5f), West, 3.4f, 3.2f);

            foreach (float side in new[] { -2.5f, 0.5f }) marks.Box(Yellow, room.At(side, 3.6f, 0.006f), new Vector3(0.1f, 0.012f, 10.4f));
            foreach (float side in new[] { 0.6f, -2.6f }) marks.Box(Yellow, room.At(4.7f, side, 0.006f), new Vector3(8.4f, 0.012f, 0.1f));

            Vector3 table = room.At(-1.6f, -5.8f);
            Table(things, table, North, 6.4f, 1.7f, 0.9f, metal, cap);
            things.Build("Things", room.root);
            boxes.Build("Boxes", room.root);
            marks.Build("FloorMarks", room.root, false);

            PCPartType[] parts = { PCPartType.Case, PCPartType.Motherboard, PCPartType.CPU, PCPartType.RAM, PCPartType.SSD, PCPartType.GPU, PCPartType.PSU, PCPartType.Cooler };
            for (int i = 0; i < parts.Length; i++) PCPartModelFactory.BuildPart(parts[i], room.root, table + new Vector3(-2.52f + i * 0.72f, 0.92f, 0f), 1.15f, true);
        }

        private static void Shelf(MapMesh boxes, Wing room, float east, float north, float yaw)
        {
            const float Height = 2.4f;
            Vector3 foot = room.At(east, north);
            MapKit.Model("Furniture/industrial-metal-shelving-unit", "Shelf", room.root, foot, yaw, Height);
            boxes.At(foot, yaw);
            foreach (float board in new[] { 0.12f, 0.41f, 0.70f, 0.995f })
            {
                float x = -1.05f;
                while (x < 0.75f)
                {
                    float width = Random.Range(0.38f, 0.66f), height = Random.Range(0.28f, 0.50f);
                    if (Random.value < 0.8f) Carton(boxes, new Vector3(x + width * 0.5f, board * Height, Random.Range(-0.06f, 0.06f)), new Vector3(width, height, 0.55f), Random.Range(-5f, 5f));
                    x += width + Random.Range(0.04f, 0.16f);
                }
            }
            boxes.At(Vector3.zero);
        }

        private static void Carton(MapMesh mesh, Vector3 foot, Vector3 size, float yaw)
        {
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            mesh.Box(Cardboard, foot + Vector3.up * size.y * 0.5f, size, turn);
            mesh.Box(MapKit.Mat("Tape", new Color(0.88f, 0.78f, 0.60f), 0.5f), foot + Vector3.up * size.y * 0.5f, new Vector3(0.07f, size.y + 0.008f, size.z + 0.008f), turn);
        }

        private static void Pallet(MapMesh things, MapMesh boxes, Vector3 foot, float yaw, int layers)
        {
            things.At(foot, yaw);
            for (int i = 0; i < 5; i++) things.Box(Wood, new Vector3(-0.56f + i * 0.28f, 0.13f, 0f), new Vector3(0.2f, 0.03f, 1.25f));
            for (int i = 0; i < 3; i++) things.Box(Wood, new Vector3(0f, 0.06f, -0.5f + i * 0.5f), new Vector3(1.3f, 0.11f, 0.1f));
            things.At(Vector3.zero);
            boxes.At(foot, yaw);
            for (int layer = 0; layer < layers; layer++)
            foreach (float x in new[] { -0.31f, 0.31f })
            foreach (float z in new[] { -0.3f, 0.3f })
                Carton(boxes, new Vector3(x, 0.15f + layer * 0.5f, z), new Vector3(0.58f, 0.48f, 0.56f), Random.Range(-4f, 4f));
            boxes.At(Vector3.zero);
        }

        private static void Forklift(MapMesh mesh, Vector3 foot, float yaw)
        {
            mesh.At(foot, yaw);
            mesh.Box(Yellow, new Vector3(0f, 0.62f, -0.35f), new Vector3(1.1f, 0.7f, 1.7f));
            mesh.Box(black, new Vector3(0f, 1.02f, -0.95f), new Vector3(1.05f, 0.3f, 0.5f));
            mesh.Box(black, new Vector3(0f, 1.05f, -0.35f), new Vector3(0.5f, 0.16f, 0.5f));
            mesh.Box(black, new Vector3(0f, 1.35f, -0.6f), new Vector3(0.5f, 0.55f, 0.12f));
            foreach (float x in new[] { -0.5f, 0.5f })
            {
                mesh.Box(black, new Vector3(x, 1.5f, 0.35f), new Vector3(0.07f, 1.3f, 0.07f));
                mesh.Box(black, new Vector3(x, 1.65f, -1f), new Vector3(0.07f, 1f, 0.07f));
                mesh.Box(metal, new Vector3(x * 0.7f, 1.25f, 0.68f), new Vector3(0.1f, 2.3f, 0.14f));
                mesh.Box(steel, new Vector3(x * 0.6f, 0.12f, 1.3f), new Vector3(0.13f, 0.05f, 1.15f));
                foreach (float z in new[] { 0.3f, -0.9f }) mesh.Post(Tyre, new Vector3(x * 1.05f - Mathf.Sign(x) * 0.12f, 0.27f, z), 0.27f, 0.24f, 14, -1f, Quaternion.Euler(0f, 0f, -90f * Mathf.Sign(x)));
            }
            mesh.Box(black, new Vector3(0f, 2.16f, -0.33f), new Vector3(1.12f, 0.06f, 1.5f));
            mesh.Box(metal, new Vector3(0f, 0.55f, 0.74f), new Vector3(0.9f, 0.6f, 0.08f));
            mesh.At(Vector3.zero);
        }

        private static void RollerDoor(MapMesh mesh, Vector3 foot, float yaw, float width, float height)
        {
            mesh.At(foot, yaw);
            mesh.Box(MapKit.Mat("RollerDoor", new Color(0.95f, 0.72f, 0.16f), 0.35f, 0.1f, "corrugated", 1f), new Vector3(0f, height * 0.5f, 0f), new Vector3(width, height, 0.08f));
            foreach (float side in new[] { -1f, 1f }) mesh.Box(hazard, new Vector3(side * (width * 0.5f + 0.1f), height * 0.5f, 0.02f), new Vector3(0.2f, height, 0.14f));
            mesh.Box(metal, new Vector3(0f, height + 0.12f, 0.06f), new Vector3(width + 0.4f, 0.3f, 0.3f));
            mesh.At(Vector3.zero);
        }

        // ---------------------------------------------------------------- Workshop

        private static void FurnishWorkshop(Wing room)
        {
            MapMesh things = new MapMesh(), glow = new MapMesh();
            BuildWorkbench(room, "PC_Build_Workbench", room.At(-2.8f, 2.4f));
            BuildWorkbench(room, "PC_Build_Workbench_2", room.At(-2.8f, -2.2f));

            Material pegboard = MapKit.Mat("Pegboard", Color.white, 0.15f, 0f, "pegboard", 0f);
            foreach (float east in new[] { -5.4f, 0f, 5.4f }) Table(things, room.At(east, 7.25f), North, 2.9f, 0.85f, 0.85f, white, metal);
            foreach (float east in new[] { -5.3f, 5.3f })
            {
                things.Picture(pegboard, room.At(east, 7.78f, 1.95f), 2.6f, 1.3f, Quaternion.Euler(0f, South, 0f));
                Monitor(things, glow, room.At(east - 0.5f, 7.3f, 0.86f), South, 0.95f, east < 0f ? "parts" : "blueprint");
                things.Box(black, room.At(east - 0.5f, 6.98f, 0.875f), new Vector3(0.5f, 0.03f, 0.18f));
                MapKit.Model("Furniture/low-poly-office-swivel-chair", "Chair", room.root, room.At(east - 0.4f, 6.1f), North + 15f, 1.05f);
            }
            for (int i = 0; i < 6; i++) things.Box(i % 2 == 0 ? Red : bridgeStripe, room.At(-1f + i * 0.4f, 7.35f, 0.92f), new Vector3(0.32f, 0.14f, 0.24f));

            MapKit.Model("Furniture/wooden-workbench", "SideBench_1", room.root, room.At(-7.2f, 5.2f), East, 1.75f);
            MapKit.Model("Furniture/wooden-workbench", "SideBench_2", room.root, room.At(-7.2f, -5.2f), East, 1.75f);
            foreach (float north in new[] { -1.6f, -4.5f }) MapKit.Model("Furniture/industrial-metal-shelving-unit", "Shelf", room.root, room.At(7.3f, north), West, 2.2f);

            foreach (float east in new[] { -4.6f, 4.2f }) MapKit.Model("Furniture/industrial-metal-shelving-unit", "Shelf", room.root, room.At(east, -7.3f), North, 2.2f);
            Vector3 island = room.At(3.4f, 3.2f);
            Table(things, island, North, 3.2f, 1.3f, 0.9f, white, metal);
            Monitor(things, glow, island + new Vector3(-0.8f, 0.91f, 0f), North, 0.9f, "code");
            things.Box(white, island + new Vector3(0.7f, 1.13f, 0f), new Vector3(0.3f, 0.46f, 0.5f));
            things.Box(black, island + new Vector3(0.7f, 1.13f, 0.255f), new Vector3(0.24f, 0.4f, 0.01f));
            Conveyor(things, room.At(3.4f, -2.6f), 5.4f);
            ToolCart(things, room.At(0.4f, 4.6f), 20f);
            ToolCart(things, room.At(-6.9f, -2f), 80f);
            things.Build("Things", room.root);
            Glowing(room, glow, "Screens");
        }

        private static void BuildWorkbench(Wing room, string name, Vector3 foot)
        {
            GameObject bench = new GameObject(name);
            bench.transform.SetParent(room.root, false);
            bench.transform.position = foot;
            MapMesh mesh = new MapMesh();
            Table(mesh, Vector3.zero, North, 3.2f, 1.5f, 0.91f, white, metal);
            mesh.Box(MapKit.Mat("AntiStaticMat", new Color(0.16f, 0.42f, 0.66f), 0.2f), new Vector3(0f, 0.915f, 0f), new Vector3(2.9f, 0.012f, 0.9f));
            mesh.Box(metal, new Vector3(0f, 0.28f, 0f), new Vector3(2.9f, 0.05f, 1.2f));
            mesh.Box(Red, new Vector3(-1.05f, 0.45f, 0.2f), new Vector3(0.5f, 0.28f, 0.3f));
            mesh.Box(bridgeStripe, new Vector3(0.9f, 0.42f, -0.1f), new Vector3(0.6f, 0.22f, 0.4f));
            mesh.Build("Table", bench.transform);

            PCWorkbench script = bench.AddComponent<PCWorkbench>();
            SerializedObject so = new SerializedObject(script);
            SerializedProperty slots = so.FindProperty("orderedSlots");
            slots.arraySize = BuildOrder.Length;
            for (int i = 0; i < BuildOrder.Length; i++)
            {
                GameObject place = new GameObject($"Slot_{BuildOrder[i]}");
                place.transform.SetParent(bench.transform, false);
                place.transform.localPosition = new Vector3(-1.25f + i * 0.36f, 0.94f, 0f);
                AssemblySlot slot = place.AddComponent<AssemblySlot>();
                SerializedObject slotObject = new SerializedObject(slot);
                slotObject.FindProperty("requiredType").enumValueIndex = (int)BuildOrder[i];
                slotObject.ApplyModifiedPropertiesWithoutUndo();
                slots.GetArrayElementAtIndex(i).objectReferenceValue = slot;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Conveyor(MapMesh mesh, Vector3 foot, float length)
        {
            mesh.At(foot);
            mesh.Box(Tyre, new Vector3(0f, 0.8f, 0f), new Vector3(0.7f, 0.08f, length));
            foreach (float side in new[] { -0.4f, 0.4f })
            {
                mesh.Box(steel, new Vector3(side, 0.8f, 0f), new Vector3(0.08f, 0.2f, length));
                foreach (float z in new[] { -0.45f, 0f, 0.45f }) mesh.Box(metal, new Vector3(side, 0.36f, z * length), new Vector3(0.08f, 0.72f, 0.08f));
            }
            foreach (float z in new[] { -1.9f, -0.4f, 1.4f })
            {
                mesh.Box(white, new Vector3(0f, 1.04f, z), new Vector3(0.28f, 0.42f, 0.46f));
                mesh.Box(black, new Vector3(0.145f, 1.04f, z), new Vector3(0.01f, 0.36f, 0.4f));
            }
            mesh.At(Vector3.zero);
        }

        private static void ToolCart(MapMesh mesh, Vector3 foot, float yaw)
        {
            mesh.At(foot, yaw);
            mesh.Box(Red, new Vector3(0f, 0.52f, 0f), new Vector3(0.75f, 0.76f, 0.45f));
            for (int i = 0; i < 4; i++) mesh.Box(steel, new Vector3(0f, 0.26f + i * 0.18f, 0.232f), new Vector3(0.5f, 0.025f, 0.02f));
            mesh.Box(black, new Vector3(0f, 0.91f, 0f), new Vector3(0.78f, 0.03f, 0.48f));
            foreach (float x in new[] { -0.3f, 0.3f })
            foreach (float z in new[] { -0.17f, 0.17f }) mesh.Box(Tyre, new Vector3(x, 0.07f, z), new Vector3(0.06f, 0.14f, 0.12f));
            mesh.At(Vector3.zero);
        }

        // ---------------------------------------------------------------- Control room

        private static void FurnishControl(Wing room)
        {
            MapMesh things = new MapMesh(), glow = new MapMesh();
            Material desk = MapKit.Mat("ControlDesk", new Color(0.16f, 0.24f, 0.28f), 0.5f, 0.3f);

            // A map of the station floats over the middle table
            things.Post(desk, room.At(0f, 0f), 1.5f, 0.82f, 8, 1.7f);
            things.Post(steel, room.At(0f, 0f, 0.82f), 1.72f, 0.07f, 8);
            glow.Picture(Screen("map_here", 1.5f), room.At(0f, 0f, 0.905f), 2.5f, 2.5f, Quaternion.LookRotation(Vector3.up, Vector3.forward));
            glow.Post(Neon("Cyan", new Color(0.25f, 0.95f, 1f)), room.At(0f, 0f, 0.80f), 1.735f, 0.03f, 8);
            foreach (float angle in new[] { 45f, 135f, 225f, 315f })
            {
                Vector3 at = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * 2.5f;
                MapKit.Model("Furniture/low-poly-office-swivel-chair", "Chair", room.root, room.At(at.x, at.z), angle + 180f, 1.05f);
            }

            foreach (float side in new[] { -1f, 1f })
            {
                float yaw = side > 0f ? 225f : 135f;
                ControlDesk(things, glow, room.At(side * 4.25f, 4.25f), yaw, desk, side > 0f ? new[] { "graph", "cctv1", "radar" } : new[] { "radar", "cctv2", "graph" });
                things.Box(black, room.At(side * 4.85f, 4.85f, 2.35f), new Vector3(3.9f, 1.5f, 0.1f), Quaternion.Euler(0f, yaw, 0f));
                glow.Picture(Screen(side > 0f ? "wall_east" : "wall_west"), room.At(side * 4.80f, 4.80f, 2.35f), 3.7f, 1.35f, Quaternion.Euler(0f, yaw, 0f));
                MapKit.Model("Furniture/sci-fi-storage-locker", "Cabinet", room.root, room.At(side * 4.2f, -4.6f), side > 0f ? 315f : 45f, 2f);
            }
            things.Box(black, room.At(0f, 6.74f, 2.4f), new Vector3(5f, 1.6f, 0.1f));
            glow.Picture(Screen("wall_main"), room.At(0f, 6.68f, 2.4f), 4.8f, 1.45f, Quaternion.Euler(0f, South, 0f));
            things.Build("Things", room.root);
            Glowing(room, glow, "Screens");

            Station(room, "Station_DownloadFiles", room.At(0f, 5.6f), South, TaskId.DownloadFiles, "[E] تحميل ملفات النظام (Download)", 5f, true,
                (body, light) => ControlDesk(body, light, Vector3.zero, 0f, desk, new[] { "code", "download", "code" }));
        }

        private static void ControlDesk(MapMesh things, MapMesh glow, Vector3 foot, float yaw, Material desk, string[] screens)
        {
            things.At(foot, yaw);
            things.Box(desk, new Vector3(0f, 0.38f, -0.1f), new Vector3(3.4f, 0.76f, 0.6f));
            things.Box(steel, new Vector3(0f, 0.79f, 0.05f), new Vector3(3.5f, 0.06f, 1f));
            things.Box(black, new Vector3(0f, 0.835f, 0.3f), new Vector3(1.9f, 0.03f, 0.26f));
            things.At(Vector3.zero);
            for (int i = 0; i < screens.Length; i++)
                Monitor(things, glow, foot + Quaternion.Euler(0f, yaw, 0f) * new Vector3((1 - i) * 1.1f, 0.82f, -0.15f), yaw - (1 - i) * 10f, 1f, screens[i]);
        }

        // ---------------------------------------------------------------- Server room

        private static void FurnishServer(Wing room)
        {
            MapMesh things = new MapMesh(), glow = new MapMesh();
            for (int i = 0; i < 3; i++)
            {
                GameObject rack = MapKit.Model("Tech/sci-fi-server-rack", $"Server_Rack_{i + 1}", room.root, room.At(-2.6f + i * 2.6f, 6.6f), South, 2.4f);
                MapMesh lamp = new MapMesh();
                lamp.Box(MapKit.Glow("GreenGlow", new Color(0.2f, 1f, 0.42f), 2.6f), rack.transform.position + new Vector3(0f, 2.5f, 0f), new Vector3(0.7f, 0.1f, 0.5f));
                GameObject online = lamp.Build("Online_LED", room.root, false);
                online.SetActive(false);
                SetField(rack.AddComponent<ServerRackDelivery>(), "onlineIndicatorLight", online);
            }

            // Walls of racks hide the breaker from both doors
            foreach (float north in new[] { -2f, -4.9f }) RackRow(room, glow, -6.3f, north, 4, north > -3f ? South : North);
            foreach (float north in new[] { 2.6f, -0.6f }) RackRow(room, glow, 3f, north, 4, north > 0f ? South : North);

            Breaker(room, room.At(7.1f, 4.6f));
            foreach (float north in new[] { -6.9f, 6.9f }) things.Box(Red, room.At(0f, north, 3.3f), new Vector3(14.6f, 0.12f, 0.12f));
            foreach (float east in new[] { -4.9f, 4.4f })
            {
                things.Box(metal, room.At(east, 0f, 3.15f), new Vector3(0.6f, 0.06f, 14.4f));
                for (int i = 0; i < 4; i++) things.Box(i == 1 ? bridgeStripe : black, room.At(east - 0.2f + i * 0.13f, 0f, 3.21f), new Vector3(0.07f, 0.07f, 14.4f));
            }
            for (int i = 0; i < 3; i++)
            {
                Vector3 unit = room.At(-6.9f, 3.3f + i * 1.3f);
                things.Box(white, unit + Vector3.up * 0.95f, new Vector3(0.7f, 1.9f, 1.15f));
                for (int line = 0; line < 6; line++) things.Box(cap, unit + new Vector3(0.355f, 0.3f + line * 0.1f, 0f), new Vector3(0.02f, 0.04f, 0.95f));
            }
            things.Build("Things", room.root);
            Glowing(room, glow, "RackLights");

            Station(room, "Station_UploadFiles", room.At(4.7f, -6.3f), North, TaskId.UploadFiles, "[E] إرسال / رفع الملفات (Upload)", 4.5f, true, (body, light) =>
            {
                body.Box(metal, new Vector3(0f, 0.45f, 0f), new Vector3(1.5f, 0.9f, 0.7f));
                body.Box(steel, new Vector3(0f, 0.93f, 0.06f), new Vector3(1.6f, 0.06f, 0.9f));
                body.Box(black, new Vector3(0f, 0.97f, 0.28f), new Vector3(0.6f, 0.03f, 0.2f));
                Monitor(body, light, new Vector3(0f, 0.95f, -0.1f), 0f, 1.3f, "upload");
            });
        }

        private static void RackRow(Wing room, MapMesh glow, float east, float north, int count, float yaw)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 foot = room.At(east + i * 0.86f, north);
                GameObject rack = MapKit.Model("Tech/data-center-server-rack", "Rack", room.root, foot, yaw, 2.2f);
                float front = MapKit.BoundsOf(rack).extents.z + 0.012f;
                glow.Picture(Screen("rack", 1.6f), foot + Quaternion.Euler(0f, yaw, 0f) * new Vector3(0f, 1.08f, front), 0.66f, 1.85f, Quaternion.Euler(0f, yaw, 0f));
            }
        }

        private static void Breaker(Wing room, Vector3 foot)
        {
            GameObject breaker = new GameObject("Power_Breaker");
            breaker.transform.SetParent(room.root, false);
            breaker.transform.position = foot;
            breaker.transform.rotation = Quaternion.Euler(0f, West, 0f);
            MapMesh box = new MapMesh();
            box.Box(Red, new Vector3(0f, 1.35f, 0f), new Vector3(1f, 1.3f, 0.36f));
            box.Box(cap, new Vector3(0f, 1.35f, 0.185f), new Vector3(0.8f, 1.1f, 0.02f));
            box.Box(hazard, new Vector3(0f, 0.62f, 0f), new Vector3(1.04f, 0.14f, 0.4f));
            box.Box(black, new Vector3(-0.18f, 1.25f, 0.26f), new Vector3(0.1f, 0.44f, 0.14f), Quaternion.Euler(-25f, 0f, 0f));
            box.Box(metal, new Vector3(0f, 2.65f, -0.05f), new Vector3(0.16f, 1.3f, 0.12f));
            box.Build("Box", breaker.transform);

            GameObject Lamp(string name, Material material, float height)
            {
                MapMesh lamp = new MapMesh();
                lamp.Box(material, new Vector3(0.2f, height, 0.21f), new Vector3(0.26f, 0.16f, 0.06f));
                return lamp.Build(name, breaker.transform, false);
            }
            SabotageBreaker script = breaker.AddComponent<SabotageBreaker>();
            SetField(script, "onlineLight", Lamp("Breaker_Online", MapKit.Glow("GreenGlow", new Color(0.2f, 1f, 0.42f), 2.6f), 1.62f));
            SetField(script, "offlineLight", Lamp("Breaker_Offline", MapKit.Glow("RedGlow", new Color(1f, 0.18f, 0.12f), 2.8f), 1.3f));
        }

        // ---------------------------------------------------------------- Setup room

        private static void FurnishSetup(Wing room)
        {
            MapMesh things = new MapMesh(), glow = new MapMesh();
            Material desk = MapKit.Mat("GamingDesk", new Color(0.13f, 0.12f, 0.17f), 0.4f);
            Material purple = Neon("Purple", new Color(0.62f, 0.22f, 1f)), cyan = Neon("Cyan", new Color(0.25f, 0.95f, 1f)), pink = Neon("Pink", new Color(1f, 0.25f, 0.65f));

            foreach (float side in new[] { -1f, 1f })
            {
                glow.Box(side < 0f ? purple : cyan, room.At(side * 6.74f, 0f, 3.12f), new Vector3(0.05f, 0.06f, 13.4f));
                glow.Box(side < 0f ? pink : purple, room.At(side * 6.74f, 0f, 1.1f), new Vector3(0.05f, 0.05f, 13.4f));
                GamingDesk(things, glow, room, room.At(side * 3.9f, -6.1f), North, desk, side < 0f ? "game1" : "game2", side < 0f ? pink : cyan);
                GamingDesk(things, glow, room, room.At(side * 3.5f, 2.7f), North, desk, side < 0f ? "game2" : "game1", purple);
                Arcade(things, glow, room.At(side * 6.2f, 5.9f), side < 0f ? 125f : 235f, side < 0f ? Red : bridgeStripe, side < 0f ? "game2" : "game1");
                things.Picture(MapKit.Mat("Poster_" + (side < 0f ? 1 : 2), Color.white, 0.3f, 0f, "poster_" + (side < 0f ? 1 : 2), 0f), room.At(side * 3.6f, 6.78f, 1.85f), 1.3f, 1.8f, Quaternion.Euler(0f, South, 0f));
                room.lamps.Add(MapKit.Lamp("NeonLight", room.root, room.At(side * 5.8f, -0.5f, 1.4f), side < 0f ? new Color(1f, 0.3f, 0.8f) : new Color(0.3f, 0.8f, 1f), 7f, 6f));
            }
            things.Build("Things", room.root);
            Glowing(room, glow, "Neon");

            Station(room, "Station_AssembleSetup", room.At(0f, -0.8f), North, TaskId.AssembleSetup, "[E] تجميع السيت أب بالكامل", 3.5f, false, (body, light) =>
            {
                Table(body, Vector3.zero, 0f, 4.2f, 1.4f, 0.8f, desk, black);
                light.Box(purple, new Vector3(0f, 0.74f, 0.71f), new Vector3(4.1f, 0.03f, 0.03f));
            });
            Vector3 top = room.At(0f, -0.8f, 0.81f);
            PCPartModelFactory.BuildPart(PCPartType.Case, room.root, top + new Vector3(-1.55f, 0f, -0.1f), 1.4f, false);
            foreach ((PCPartType type, Vector3 at, float scale) in new[] { (PCPartType.Monitor, new Vector3(0f, 0f, -0.35f), 1.5f), (PCPartType.Keyboard, new Vector3(0f, 0f, 0.3f), 1.5f), (PCPartType.Mouse, new Vector3(-0.65f, 0f, 0.3f), 1.6f) })
                PCPartModelFactory.BuildPart(type, room.root, top + at, scale, false).transform.rotation = Quaternion.Euler(0f, South, 0f);
            MapKit.Model("Furniture/executive-leather-office-chair", "Setup_Chair", room.root, room.At(0f, 0.9f), South, 1.25f);

            BigScreenStation(room, "Station_InstallOS", room.At(-5.9f, -0.8f), East, TaskId.InstallOS, "[E] تثبيت النظام (OS Install 0%→100%)", 6f, desk, "os_install", pink);
            BigScreenStation(room, "Station_InstallDrivers", room.At(5.9f, -0.8f), West, TaskId.InstallDrivers, "[E] تثبيت التعريفات (Drivers)", 4.5f, desk, "drivers", cyan);
        }

        private static void BigScreenStation(Wing room, string name, Vector3 foot, float yaw, TaskId task, string prompt, float seconds, Material desk, string picture, Material strip)
        {
            Station(room, name, foot, yaw, task, prompt, seconds, true, (body, light) =>
            {
                Table(body, Vector3.zero, 0f, 2.8f, 0.9f, 0.78f, desk, black);
                body.Box(black, new Vector3(1.05f, 1.03f, 0f), new Vector3(0.26f, 0.5f, 0.52f));
                body.Box(black, new Vector3(-0.1f, 0.81f, 0.24f), new Vector3(0.5f, 0.03f, 0.18f));
                light.Box(strip, new Vector3(0f, 0.72f, 0.46f), new Vector3(2.7f, 0.03f, 0.02f));
                Monitor(body, light, new Vector3(-0.1f, 0.79f, -0.12f), 0f, 1.5f, picture);
            });
        }

        private static void GamingDesk(MapMesh things, MapMesh glow, Wing room, Vector3 foot, float yaw, Material desk, string picture, Material strip)
        {
            Table(things, foot, yaw, 2.6f, 0.9f, 0.78f, desk, black);
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            glow.Box(strip, foot + turn * new Vector3(0f, 0.72f, 0.46f), new Vector3(2.5f, 0.03f, 0.02f), turn);
            foreach (float x in new[] { -0.55f, 0.55f }) Monitor(things, glow, foot + turn * new Vector3(x, 0.79f, -0.15f), yaw - x * 18f, 1f, x < 0f ? picture : "code");
            things.Box(black, foot + turn * new Vector3(0f, 0.81f, 0.24f), new Vector3(0.5f, 0.03f, 0.18f), turn);
            MapKit.Model("Furniture/executive-leather-office-chair", "Gaming_Chair", room.root, foot + turn * new Vector3(0.1f, 0f, 1.15f), yaw + 165f, 1.25f);
        }

        private static void Arcade(MapMesh things, MapMesh glow, Vector3 foot, float yaw, Material side, string picture)
        {
            things.At(foot, yaw);
            things.Box(side, new Vector3(0f, 0.9f, -0.12f), new Vector3(0.8f, 1.8f, 0.5f));
            things.Box(side, new Vector3(0f, 0.45f, 0.12f), new Vector3(0.8f, 0.9f, 0.5f));
            things.Box(black, new Vector3(0f, 0.95f, 0.22f), new Vector3(0.78f, 0.1f, 0.42f), Quaternion.Euler(12f, 0f, 0f));
            things.Box(Red, new Vector3(-0.2f, 1.06f, 0.24f), new Vector3(0.05f, 0.16f, 0.05f));
            things.Box(side, new Vector3(0f, 1.86f, 0.05f), new Vector3(0.8f, 0.24f, 0.7f));
            things.At(Vector3.zero);
            glow.At(foot, yaw);
            glow.Picture(Screen(picture), new Vector3(0f, 1.38f, 0.14f), 0.66f, 0.56f, Quaternion.identity);
            glow.Box(Neon("Pink", new Color(1f, 0.25f, 0.65f)), new Vector3(0f, 1.86f, 0.405f), new Vector3(0.7f, 0.14f, 0.02f));
            glow.At(Vector3.zero);
        }

        // ---------------------------------------------------------------- Cafeteria

        private static void FurnishCafe(Wing room)
        {
            MapMesh things = new MapMesh(), glow = new MapMesh();
            Material counter = MapKit.Mat("Counter", new Color(0.72f, 0.50f, 0.32f), 0.3f, 0f, "planks", 1.5f), stone = MapKit.Mat("CounterTop", new Color(0.90f, 0.89f, 0.86f), 0.6f);

            things.Box(counter, room.At(4.4f, 7.75f, 0.44f), new Vector3(5f, 0.88f, 0.7f));
            things.Box(stone, room.At(4.4f, 7.72f, 0.91f), new Vector3(5.1f, 0.06f, 0.78f));
            things.Box(counter, room.At(4.4f, 8.05f, 2.2f), new Vector3(5f, 0.8f, 0.4f));
            things.Box(black, room.At(4f, 7.68f, 0.945f), new Vector3(0.8f, 0.02f, 0.55f));
            things.Box(steel, room.At(4f, 7.9f, 1.75f), new Vector3(0.9f, 0.12f, 0.6f));
            things.Box(steel, room.At(5.6f, 7.68f, 0.935f), new Vector3(0.6f, 0.03f, 0.42f));
            things.Box(steel, room.At(5.6f, 7.95f, 1.1f), new Vector3(0.05f, 0.34f, 0.05f));
            MapKit.Model("Furniture/drip-coffee-maker", "Cafe_Coffee", room.root, room.At(2.5f, 7.75f, 0.94f), South, 0.45f, false);
            MapKit.Model("Furniture/double-door-refrigerator", "Cafe_Fridge", room.root, room.At(7.7f, 7.65f), South, 2.05f);

            Vector3 island = room.At(4.6f, 4.7f);
            things.Box(counter, island + Vector3.up * 0.44f, new Vector3(4.2f, 0.88f, 0.9f));
            things.Box(stone, island + Vector3.up * 0.91f, new Vector3(4.4f, 0.06f, 1.1f));
            for (int i = 0; i < 4; i++) Stool(things, island + new Vector3(-1.5f + i, 0f, -1.05f));

            foreach (float east in new[] { -3.4f, -4.9f }) MapKit.Model("Tech/outdoor-vending-machine", "Vending", room.root, room.At(east, 7.7f), South, 2.05f);
            foreach (Vector2 at in new[] { new Vector2(-5.6f, -3.9f), new Vector2(-5.6f, -6.9f), new Vector2(-1.9f, -6.9f), new Vector2(-1.9f, -3.9f) })
                MapKit.Model("Furniture/dining-table-set", "Dining", room.root, room.At(at.x, at.y), at.y < -5f ? 0f : 90f, 1.2f);

            RoundTable(things, room.At(-0.6f, 1.6f));
            RoundTable(things, room.At(-5f, 4f));

            PoolTable(things, room.At(2.4f, -4.3f));
            MapKit.Model("Furniture/beige-three-seat-sofa", "Sofa", room.root, room.At(7.7f, -1.2f), West, 0.95f);
            MapKit.Model("Furniture/l-shaped-sectional-sofa", "Sofa_L", room.root, room.At(6.4f, -7.3f), North, 0.9f);
            Table(things, room.At(6.2f, -4.6f), North, 1.2f, 0.7f, 0.42f, counter, metal);
            foreach (Vector2 at in new[] { new Vector2(-7.8f, 7.8f), new Vector2(-7.8f, 2.6f), new Vector2(7.8f, 2.2f) })
                MapKit.Model("Nature/potted-birds-nest-fern", "Plant", room.root, room.At(at.x, at.y), 0f, 1.1f);
            for (int i = 0; i < 2; i++)
            {
                Vector3 at = room.At(-8.27f, 5.2f - i * 9.4f, 1.9f);
                things.Box(counter, at, new Vector3(0.05f, 1.15f, 1.7f));
                things.Picture(MapKit.Mat("Painting_" + (i + 1), Color.white, 0.2f, 0f, "painting_" + (i + 1), 0f), at + Vector3.right * 0.03f, 1.5f, 0.95f, Quaternion.Euler(0f, East, 0f));
            }
            things.Box(black, room.At(-4.15f, 8.27f, 2.76f), new Vector3(1.9f, 1.05f, 0.05f));
            glow.Picture(Screen("menu", 1f), room.At(-4.15f, 8.23f, 2.76f), 1.8f, 0.95f, Quaternion.Euler(0f, South, 0f));
            things.Build("Things", room.root);
            Glowing(room, glow, "Screens");

            PCPartModelFactory.BuildPart(PCPartType.Keyboard, room.root, island + new Vector3(-0.9f, 0.95f, 0f), 1.3f, true);
            PCPartModelFactory.BuildPart(PCPartType.Monitor, room.root, island + new Vector3(0.9f, 0.95f, 0.1f), 1.1f, true);
        }

        private static void RoundTable(MapMesh mesh, Vector3 round)
        {
            mesh.Post(metal, round, 0.12f, 0.74f);
            mesh.Post(metal, round, 0.5f, 0.05f);
            mesh.Post(MapKit.Mat("BlueTable", new Color(0.20f, 0.46f, 0.72f), 0.45f), round + Vector3.up * 0.74f, 0.95f, 0.06f, 28);
            for (int i = 0; i < 4; i++) Chair(mesh, round + Quaternion.Euler(0f, 45f + i * 90f, 0f) * Vector3.forward * 1.35f, 225f + i * 90f, bridgeStripe);
        }

        private static void Stool(MapMesh mesh, Vector3 foot)
        {
            mesh.Post(metal, foot, 0.2f, 0.04f, 12);
            mesh.Post(metal, foot, 0.035f, 0.68f, 8);
            mesh.Post(Red, foot + Vector3.up * 0.66f, 0.2f, 0.08f, 14);
        }

        private static void Chair(MapMesh mesh, Vector3 foot, float yaw, Material seat)
        {
            mesh.At(foot, yaw);
            mesh.Box(seat, new Vector3(0f, 0.46f, 0f), new Vector3(0.48f, 0.07f, 0.46f));
            mesh.Box(seat, new Vector3(0f, 0.8f, -0.22f), new Vector3(0.46f, 0.42f, 0.05f), Quaternion.Euler(-8f, 0f, 0f));
            foreach (float x in new[] { -0.2f, 0.2f })
            {
                mesh.Box(metal, new Vector3(x, 0.22f, 0.19f), new Vector3(0.04f, 0.44f, 0.04f));
                mesh.Box(metal, new Vector3(x, 0.4f, -0.2f), new Vector3(0.04f, 0.8f, 0.04f));
            }
            mesh.At(Vector3.zero);
        }

        private static void PoolTable(MapMesh mesh, Vector3 foot)
        {
            Material felt = MapKit.Mat("Felt", new Color(0.10f, 0.45f, 0.26f), 0.05f), rail = MapKit.Mat("PoolWood", new Color(0.38f, 0.20f, 0.11f), 0.5f);
            mesh.At(foot);
            mesh.Box(rail, new Vector3(0f, 0.62f, 0f), new Vector3(2.5f, 0.28f, 1.4f));
            mesh.Box(felt, new Vector3(0f, 0.775f, 0f), new Vector3(2.3f, 0.04f, 1.2f));
            foreach (float z in new[] { -0.67f, 0.67f }) mesh.Box(rail, new Vector3(0f, 0.81f, z), new Vector3(2.62f, 0.09f, 0.14f));
            foreach (float x in new[] { -1.24f, 1.24f }) mesh.Box(rail, new Vector3(x, 0.81f, 0f), new Vector3(0.14f, 0.09f, 1.4f));
            foreach (float x in new[] { -1.05f, 1.05f })
            foreach (float z in new[] { -0.5f, 0.5f }) mesh.Box(rail, new Vector3(x, 0.24f, z), new Vector3(0.16f, 0.5f, 0.16f));
            Material[] balls = { white, Red, Yellow, bridgeStripe, black };
            for (int i = 0; i < balls.Length; i++) mesh.Post(balls[i], new Vector3(-0.7f + i * 0.33f, 0.795f, Mathf.Sin(i * 2.1f) * 0.35f), 0.035f, 0.06f, 8);
            mesh.Box(Wood, new Vector3(0.3f, 0.87f, 0.1f), new Vector3(1.4f, 0.025f, 0.025f), Quaternion.Euler(0f, 24f, 0f));
            mesh.At(Vector3.zero);
        }

        // ---------------------------------------------------------------- Quarters

        private static void FurnishQuarters(Wing room)
        {
            MapMesh things = new MapMesh();
            const float Wall = -1.2f;
            // Bunks to the north, bathroom and lockers to the south. All three are joined, so nobody is stuck in a corner.
            Partition(things, room, -7.8f, Wall, -5.2f, Wall);
            Partition(things, room, -3.6f, Wall, 4.6f, Wall);
            Partition(things, room, 6.2f, Wall, 7.8f, Wall);
            Partition(things, room, 1f, Wall, 1f, -5.4f);
            Partition(things, room, 1f, -7f, 1f, -7.8f);

            foreach (float east in new[] { -1.6f, 1.2f, 4f, 6.8f })
            {
                MapKit.Model("Furniture/metal-bunk-bed", "Bunk", room.root, room.At(east, 6.55f), North, 1.85f);
                things.Box(Wood, room.At(east - 1.15f, 7.4f, 0.28f), new Vector3(0.45f, 0.56f, 0.45f));
            }
            things.Box(MapKit.Mat("Rug", new Color(0.24f, 0.40f, 0.58f), 0.05f, 0f, "floor_carpet", 2f), room.At(2.6f, 2.6f, 0.012f), new Vector3(6f, 0.024f, 2.6f));
            Table(things, room.At(2.6f, 2.6f), North, 1.5f, 0.8f, 0.74f, Wood, metal);
            foreach (float side in new[] { -1f, 1f }) Chair(things, room.At(2.6f + side * 1.15f, 2.6f), side > 0f ? West : East, bridgeStripe);
            for (int i = 0; i < 4; i++) MapKit.Model("Furniture/metal-school-locker", "Locker", room.root, room.At(-2.6f + i * 0.72f, Wall + 0.55f), North, 1.95f);

            // Bathroom
            things.Box(Tiles, room.At(-3.4f, -4.5f, 0.008f), new Vector3(8.6f, 0.016f, 6.4f));
            for (int i = 0; i < 3; i++)
            {
                float east = -6.9f + i * 1.7f;
                things.Box(white, room.At(east + 0.85f, -7f, 1.05f), new Vector3(0.06f, 1.9f, 1.6f));
                if (i < 2) Toilet(things, room.At(east, -7.3f));
                else
                {
                    things.Box(steel, room.At(east, -7.7f, 2.2f), new Vector3(0.05f, 0.05f, 0.4f));
                    things.Box(steel, room.At(east, -7.5f, 2.17f), new Vector3(0.26f, 0.03f, 0.26f));
                    things.Box(glass, room.At(east, -6.25f, 1.05f), new Vector3(1.6f, 1.9f, 0.03f));
                }
            }
            Material mirror = MapKit.Mat("Mirror", new Color(0.75f, 0.84f, 0.88f), 0.96f, 0.9f);
            things.Box(white, room.At(-7.45f, -3.6f, 0.8f), new Vector3(0.6f, 0.16f, 2.6f));
            things.Box(mirror, room.At(-7.76f, -3.6f, 1.6f), new Vector3(0.03f, 0.9f, 2.5f));
            foreach (float north in new[] { -4.3f, -2.9f }) things.Box(steel, room.At(-7.6f, north, 0.98f), new Vector3(0.16f, 0.22f, 0.05f));

            // Changing room, with the mouse in its far corner
            for (int i = 0; i < 5; i++) MapKit.Model("Furniture/metal-school-locker", "Locker", room.root, room.At(7.4f, -2.2f - i * 0.72f), West, 1.95f);
            Table(things, room.At(3.6f, -4.2f), North, 0.5f, 2.6f, 0.46f, Wood, metal);
            Vector3 desk = room.At(6.6f, -7.3f);
            Table(things, desk, North, 1.6f, 0.7f, 0.76f, Wood, metal);
            Carton(things, room.At(2.1f, -7.2f), new Vector3(0.7f, 0.6f, 0.6f), 12f);
            Carton(things, room.At(2.2f, -7.2f, 0.6f), new Vector3(0.5f, 0.4f, 0.5f), -8f);
            things.Build("Things", room.root);
            PCPartModelFactory.BuildPart(PCPartType.Mouse, room.root, desk + Vector3.up * 0.77f, 1.5f, true);
        }

        private static void Partition(MapMesh mesh, Wing room, float e0, float n0, float e1, float n1)
        {
            Vector3 from = room.At(e0, n0), to = room.At(e1, n1), middle = (from + to) * 0.5f;
            Vector3 Size(float height, float thick) => new Vector3(Mathf.Max(Mathf.Abs(to.x - from.x), thick), height, Mathf.Max(Mathf.Abs(to.z - from.z), thick));
            mesh.Box(room.wall, middle + Vector3.up * room.height * 0.5f, Size(room.height, 0.18f));
            mesh.Box(room.band, middle + Vector3.up * 0.53f, Size(1.06f, 0.2f));
        }

        private static void Toilet(MapMesh mesh, Vector3 foot)
        {
            mesh.Post(white, foot + new Vector3(0f, 0f, 0.15f), 0.16f, 0.36f, 14, 0.22f);
            mesh.Post(white, foot + new Vector3(0f, 0.36f, 0.15f), 0.25f, 0.06f, 16);
            mesh.Box(white, foot + new Vector3(0f, 0.6f, -0.2f), new Vector3(0.44f, 0.5f, 0.2f));
        }

        // ---------------------------------------------------------------- Shared furniture

        private static void Table(MapMesh mesh, Vector3 foot, float yaw, float width, float depth, float height, Material top, Material legs)
        {
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            mesh.Box(top, foot + Vector3.up * (height - 0.035f), new Vector3(width, 0.07f, depth), turn);
            foreach (float x in new[] { -1f, 1f })
            foreach (float z in new[] { -1f, 1f })
                mesh.Box(legs, foot + turn * new Vector3(x * (width * 0.5f - 0.08f), (height - 0.07f) * 0.5f, z * (depth * 0.5f - 0.08f)), new Vector3(0.08f, height - 0.07f, 0.08f), turn);
        }

        private static void Monitor(MapMesh things, MapMesh glow, Vector3 foot, float yaw, float width, string picture)
        {
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            float height = width * 0.5625f, middle = 0.16f + height * 0.5f;
            things.Box(black, foot + Vector3.up * 0.015f, new Vector3(width * 0.36f, 0.03f, 0.22f), turn);
            things.Box(black, foot + turn * new Vector3(0f, 0.16f, -0.05f), new Vector3(0.06f, 0.3f, 0.04f), turn);
            things.Box(black, foot + Vector3.up * middle, new Vector3(width, height, 0.05f), turn);
            glow.Picture(Screen(picture), foot + turn * new Vector3(0f, middle, 0.028f), width - 0.06f, height - 0.06f, turn);
        }

        /// <summary>A place to do a task. The shapes are drawn around its foot, with the front to the north.</summary>
        private static void Station(Wing room, string name, Vector3 foot, float yaw, TaskId task, string prompt, float seconds, bool needsPower, System.Action<MapMesh, MapMesh> draw)
        {
            (GameObject go, MapMesh light) = StationBody(room.root, name, foot, yaw, task, prompt, seconds, needsPower, draw);
            GameObject screens = light.Build("Glow", go.transform, false);
            room.glowing.Add(screens.GetComponent<Renderer>());
        }

        private static (GameObject, MapMesh) StationBody(Transform parent, string name, Vector3 foot, float yaw, TaskId task, string prompt, float seconds, bool needsPower, System.Action<MapMesh, MapMesh> draw)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(foot, Quaternion.Euler(0f, yaw, 0f));
            MapMesh body = new MapMesh(), light = new MapMesh();
            draw(body, light);
            Bounds size = MapKit.BoundsOf(body.Build("Body", go.transform));

            // A lamp above it shows from across the room whether there is work left
            GameObject Lamp(string lampName, Material material)
            {
                MapMesh lamp = new MapMesh();
                lamp.Box(material, new Vector3(0f, size.max.y - foot.y + 0.16f, 0f), new Vector3(0.5f, 0.09f, 0.12f));
                return lamp.Build(lampName, go.transform, false);
            }
            GameObject open = Lamp("ActiveLED", MapKit.Glow("OrangeGlow", new Color(1f, 0.55f, 0.12f), 2.6f)), done = Lamp("DoneLED", MapKit.Glow("GreenGlow", new Color(0.2f, 1f, 0.42f), 2.6f));
            go.AddComponent<TaskStation>().Configure(task, prompt, seconds, false, needsPower, open, done);
            return (go, light);
        }
    }
}
#endif
