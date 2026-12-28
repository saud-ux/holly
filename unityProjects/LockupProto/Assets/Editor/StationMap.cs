#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using PCLockdown.Environment;

namespace PCLockdown.EditorTools
{
    /// <summary>
    /// The map: seven separate wings on platforms over the sea, joined by long bridges, from the owner's reference picture.
    /// x is east and z is north, in metres. This file is the building itself; the other two fill the rooms and the outside.
    /// </summary>
    public static partial class StationMap
    {
        private const float WallThickness = 0.4f;
        private const float DoorWidth = 2.6f;
        private const float DoorHeight = 2.5f;
        private const float BandHeight = 1.05f;
        private const float Ledge = 0.8f;

        private class Opening
        {
            public Vector2 at;
            public float width, bottom, top;
            /// <summary>The sign on the inside of a door names the place behind it. Windows have none.</summary>
            public string leadsTo;
        }

        private class Wing
        {
            public string key;
            public Vector2 center;
            public float size, height;
            public bool isOctagon;
            public Color light;
            public float brightness = 1f;
            public Material floor, band, wall;
            public List<Opening> openings = new List<Opening>();
            public Transform root;
            public readonly List<Light> lamps = new List<Light>();
            public readonly List<Renderer> glowing = new List<Renderer>();

            public Vector3 At(float east, float north, float up = 0f) => new Vector3(center.x + east, up, center.y + north);
        }

        private static Material concrete, platform, cap, metal, steel, darkOff, hazard, glass, bridgeFloor, bridgeStripe, grate, ceiling, paving, white, black;

        /// <summary>Builds everything that stands still. Returns the middle of the meeting table.</summary>
        public static Vector3 Build(Transform root)
        {
            MapKit.Begin();
            MakeMaterials();

            Transform station = Group("01_Station", root);
            Dictionary<string, Wing> wings = MakeWings().ToDictionary(w => w.key);
            foreach (Wing wing in wings.Values) BuildWing(wing, station);
            BuildBridges(station);

            FurnishStorage(wings["storage"]);
            FurnishWorkshop(wings["workshop"]);
            FurnishControl(wings["control"]);
            FurnishServer(wings["server"]);
            FurnishSetup(wings["setup"]);
            FurnishCafe(wings["cafe"]);
            FurnishQuarters(wings["quarters"]);
            foreach (Wing wing in wings.Values) ConnectPower(wing);

            Vector3 table = BuildOutdoors(Group("02_Outdoors", root));
            BuildSea(Group("00_Sea", root));
            BuildCameras(root, wings);
            return table;
        }

        private static void MakeMaterials()
        {
            concrete = MapKit.Mat("Concrete", new Color(0.78f, 0.78f, 0.76f), 0.12f, 0f, "concrete", 4f);
            platform = MapKit.Mat("Platform", new Color(0.62f, 0.60f, 0.56f), 0.1f, 0f, "concrete", 4f);
            cap = MapKit.Mat("WallCap", new Color(0.36f, 0.41f, 0.46f), 0.3f);
            metal = MapKit.Mat("MetalDark", new Color(0.20f, 0.23f, 0.27f), 0.5f, 0.6f);
            steel = MapKit.Mat("Steel", new Color(0.70f, 0.73f, 0.76f), 0.6f, 0.8f);
            darkOff = MapKit.Mat("ScreenOff", new Color(0.03f, 0.035f, 0.045f), 0.7f);
            hazard = MapKit.Mat("Hazard", Color.white, 0.25f, 0f, "hazard", 0.8f);
            glass = MapKit.Glass("Glass", new Color(0.62f, 0.85f, 0.92f, 0.22f));
            bridgeFloor = MapKit.Mat("BridgeFloor", new Color(0.82f, 0.84f, 0.85f), 0.2f, 0f, "bridge_floor", 2f);
            bridgeStripe = MapKit.Mat("BridgeStripe", new Color(0.22f, 0.45f, 0.62f), 0.3f);
            grate = MapKit.Mat("Grate", new Color(0.45f, 0.48f, 0.52f), 0.4f, 0.5f, "grate", 1f);
            ceiling = MapKit.Mat("Ceiling", new Color(0.80f, 0.82f, 0.84f), 0.1f, 0f, "ceiling", 2.4f);
            paving = MapKit.Mat("Paving", new Color(0.86f, 0.81f, 0.72f), 0.15f, 0f, "paving", 3f);
            white = MapKit.Mat("White", new Color(0.93f, 0.94f, 0.95f), 0.35f);
            black = MapKit.Mat("Black", new Color(0.09f, 0.10f, 0.12f), 0.35f);
        }

        private static IEnumerable<Wing> MakeWings()
        {
            Material Wall(string name, Color color) => MapKit.Mat("Wall" + name, color, 0.15f, 0f, "wall", 2f);
            Material Band(string name, Color color) => MapKit.Mat("Band" + name, color, 0.25f, 0f, "wall", 2f);
            Opening Door(float x, float z, string leadsTo) => new Opening { at = new Vector2(x, z), width = DoorWidth, bottom = 0f, top = DoorHeight, leadsTo = leadsTo };
            Opening Window(float x, float z, float width, float bottom = 1.15f, float top = 2.5f) => new Opening { at = new Vector2(x, z), width = width, bottom = bottom, top = top };

            yield return new Wing
            {
                key = "storage", center = new Vector2(-33f, -19f), size = 18f, height = 4.4f, light = new Color(1f, 0.93f, 0.80f), brightness = 1.25f,
                floor = MapKit.Mat("FloorStorage", new Color(0.70f, 0.69f, 0.66f), 0.25f, 0f, "floor_storage", 4f),
                band = Band("Storage", new Color(0.86f, 0.64f, 0.20f)), wall = Wall("Storage", new Color(0.80f, 0.79f, 0.75f)),
                openings = { Door(-34f, -10f, "workshop"), Door(-24f, -20f, "cafe"), Window(-42f, -19f, 7f, 2.6f, 3.6f), Window(-33f, -28f, 7f, 2.6f, 3.6f) }
            };
            yield return new Wing
            {
                key = "workshop", center = new Vector2(-34f, 9f), size = 16f, height = 3.4f, light = new Color(0.95f, 0.98f, 1f), brightness = 1.2f,
                floor = MapKit.Mat("FloorWorkshop", new Color(0.62f, 0.68f, 0.74f), 0.45f, 0f, "floor_epoxy", 4f),
                band = Band("Workshop", new Color(0.24f, 0.48f, 0.72f)), wall = Wall("Workshop", new Color(0.88f, 0.90f, 0.92f)),
                openings = { Door(-34f, 1f, "storage"), Door(-26f, 12f, "control"), Window(-34f, 17f, 5f), Window(-42f, 9f, 5f) }
            };
            yield return new Wing
            {
                key = "control", center = new Vector2(-12f, 12f), size = 14f, height = 3.6f, isOctagon = true, light = new Color(0.55f, 0.92f, 0.95f), brightness = 1f,
                floor = MapKit.Mat("FloorControl", new Color(0.30f, 0.42f, 0.46f), 0.5f, 0.2f, "floor_panels", 2f),
                band = Band("Control", new Color(0.10f, 0.34f, 0.38f)), wall = Wall("Control", new Color(0.32f, 0.44f, 0.48f)),
                openings = { Door(-19f, 12f, "workshop"), Door(-12f, 5f, "plaza"), Door(-5f, 12f, "deck") }
            };
            yield return new Wing
            {
                key = "server", center = new Vector2(14f, 26f), size = 15f, height = 3.6f, light = new Color(0.62f, 0.76f, 1f), brightness = 0.95f,
                floor = MapKit.Mat("FloorServer", new Color(0.78f, 0.82f, 0.88f), 0.55f, 0.1f, "floor_raised", 1.2f),
                band = Band("Server", new Color(0.18f, 0.24f, 0.44f)), wall = Wall("Server", new Color(0.62f, 0.68f, 0.78f)),
                openings = { Door(6.5f, 27f, "deck"), Door(14f, 18.5f, "plaza") }
            };
            yield return new Wing
            {
                key = "setup", center = new Vector2(-10f, -40f), size = 14f, height = 3.3f, light = new Color(0.78f, 0.52f, 1f), brightness = 1.1f,
                floor = MapKit.Mat("FloorSetup", new Color(0.30f, 0.27f, 0.42f), 0.1f, 0f, "floor_carpet", 2f),
                band = Band("Setup", new Color(0.30f, 0.16f, 0.48f)), wall = Wall("Setup", new Color(0.24f, 0.22f, 0.34f)),
                openings = { Door(-10f, -33f, "cafe"), Window(-10f, -47f, 6f, 1.6f, 2.6f) }
            };
            yield return new Wing
            {
                key = "cafe", center = new Vector2(11f, -20f), size = 17f, height = 3.4f, light = new Color(1f, 0.88f, 0.70f), brightness = 1.3f,
                floor = MapKit.Mat("FloorCafe", new Color(0.95f, 0.91f, 0.82f), 0.5f, 0f, "floor_tiles", 2f),
                band = Band("Cafe", new Color(0.72f, 0.36f, 0.24f)), wall = Wall("Cafe", new Color(0.95f, 0.90f, 0.80f)),
                openings = { Door(11f, -11.5f, "plaza"), Door(2.5f, -20f, "setup"), Window(11f, -28.5f, 8f, 0.9f, 2.6f), Window(19.5f, -21f, 6f, 0.9f, 2.6f) }
            };
            yield return new Wing
            {
                key = "quarters", center = new Vector2(34f, 3f), size = 16f, height = 3.3f, light = new Color(0.80f, 0.90f, 1f), brightness = 1f,
                floor = MapKit.Mat("FloorQuarters", new Color(0.74f, 0.62f, 0.48f), 0.3f, 0f, "planks", 2f),
                band = Band("Quarters", new Color(0.24f, 0.44f, 0.60f)), wall = Wall("Quarters", new Color(0.84f, 0.89f, 0.93f)),
                openings = { Door(26f, 8f, "plaza"), Window(42f, 6f, 5f), Window(36f, 11f, 5f) }
            };
        }

        // ---------------------------------------------------------------- Rooms

        // Corners go clockwise seen from above, so the inside is always on the right of a wall
        private static List<Vector2> Outline(Vector2 center, float size, bool isOctagon)
        {
            float h = size * 0.5f, cut = isOctagon ? size * 0.29f : 0f;
            Vector2[] corners = isOctagon
                ? new[] { new Vector2(-h, h - cut), new Vector2(-h + cut, h), new Vector2(h - cut, h), new Vector2(h, h - cut),
                          new Vector2(h, -h + cut), new Vector2(h - cut, -h), new Vector2(-h + cut, -h), new Vector2(-h, -h + cut) }
                : new[] { new Vector2(-h, h), new Vector2(h, h), new Vector2(h, -h), new Vector2(-h, -h) };
            return corners.Select(c => c + center).ToList();
        }

        private static void BuildWing(Wing wing, Transform station)
        {
            wing.root = Group("Wing_" + wing.key, station);
            List<Vector2> edge = Outline(wing.center, wing.size, wing.isOctagon);

            MapMesh shell = new MapMesh();
            shell.Extrude(wing.floor, platform, edge, -0.3f, 0f);
            shell.Extrude(platform, platform, Outline(wing.center, wing.size + Ledge * 2f, wing.isOctagon), -1.1f, -0.05f);
            shell.Extrude(platform, platform, Outline(wing.center, wing.size + Ledge * 0.8f, wing.isOctagon), SeaBed, -1.1f);
            for (int i = 0; i < edge.Count; i++) BuildWall(shell, wing, edge[i], edge[(i + 1) % edge.Count]);
            shell.At(Vector3.zero);
            shell.Polygon(ceiling, edge.Select(c => new Vector3(c.x, wing.height, c.y)).ToList(), Vector3.down);
            shell.Extrude(concrete, cap, Outline(wing.center, wing.size + 0.9f, wing.isOctagon), wing.height + 0.01f, wing.height + 0.4f);
            shell.Build("Shell", wing.root);
            BuildRoof(wing);

            foreach (Opening door in wing.openings.Where(o => o.leadsTo != null)) BuildDoor(wing, door);
            BuildCeilingLamps(wing);
        }

        // Machines on the roof, for whoever looks down from the lobby or the helipad
        private static void BuildRoof(Wing wing)
        {
            MapMesh mesh = new MapMesh();
            Random.InitState(wing.key.Length * 31 + (int)wing.size);
            float top = wing.height + 0.4f, reach = wing.size * 0.28f;
            for (int i = 0; i < 2; i++)
            {
                mesh.At(wing.At(Random.Range(-reach, reach), (i * 2 - 1) * reach, top), Random.Range(0, 4) * 90f);
                mesh.Box(steel, new Vector3(0f, 0.45f, 0f), new Vector3(2.2f, 0.9f, 1.3f));
                mesh.Post(black, new Vector3(-0.5f, 0.9f, 0f), 0.45f, 0.05f, 18);
                mesh.Post(black, new Vector3(0.55f, 0.9f, 0f), 0.45f, 0.05f, 18);
                mesh.Box(cap, new Vector3(2.4f, 0.2f, 0f), new Vector3(2.8f, 0.3f, 0.5f));
            }
            mesh.At(wing.At(reach, 0f, top));
            mesh.Post(steel, Vector3.zero, 0.3f, 0.7f, 14);
            mesh.Post(cap, Vector3.up * 0.7f, 0.45f, 0.2f, 14, 0.1f);
            mesh.At(wing.At(-reach, 0f, top));
            mesh.Post(steel, Vector3.zero, 0.05f, 3f, 8);
            foreach (float height in new[] { 1.8f, 2.4f }) mesh.Box(steel, Vector3.up * height, new Vector3(1.2f, 0.04f, 0.04f));
            mesh.At(Vector3.zero);
            // A coloured frame tells the wings apart from above
            float half = wing.size * 0.5f - 0.6f;
            if (!wing.isOctagon)
                foreach (float side in new[] { -half, half })
                {
                    mesh.Box(wing.band, wing.At(side, 0f, top + 0.01f), new Vector3(0.4f, 0.02f, half * 2f + 0.4f));
                    mesh.Box(wing.band, wing.At(0f, side, top + 0.01f), new Vector3(half * 2f - 0.4f, 0.02f, 0.4f));
                }
            mesh.Build("Roof", wing.root, false);
        }

        private static void BuildWall(MapMesh mesh, Wing wing, Vector2 from, Vector2 to)
        {
            Vector2 along = (to - from).normalized;
            float length = Vector2.Distance(from, to), yaw = Mathf.Atan2(-along.y, along.x) * Mathf.Rad2Deg;
            Vector2 inward = new Vector2(along.y, -along.x);
            // Along the wall is x here, and the room is on the -z side
            mesh.At(new Vector3(from.x, 0f, from.y), yaw);

            float DistanceAlong(Opening o) => Vector2.Dot(o.at - from, along);
            List<Opening> here = wing.openings.Where(o => Mathf.Abs(Vector2.Dot(o.at - from, inward)) < 0.3f && DistanceAlong(o) > 0f && DistanceAlong(o) < length)
                .OrderBy(DistanceAlong).ToList();

            float x = 0f;
            foreach (Opening o in here)
            {
                float left = DistanceAlong(o) - o.width * 0.5f, right = left + o.width;
                WallPiece(mesh, wing, x, left, 0f, wing.height, x == 0f, false);
                if (o.bottom > 0f) WallPiece(mesh, wing, left, right, 0f, o.bottom, false, false);
                WallPiece(mesh, wing, left, right, o.top, wing.height, false, false);
                if (o.leadsTo == null) BuildWindow(mesh, left, right, o.bottom, o.top);
                x = right;
            }
            WallPiece(mesh, wing, x, length, 0f, wing.height, x == 0f, true);
        }

        private static void WallPiece(MapMesh mesh, Wing wing, float left, float right, float bottom, float top, bool isFirst, bool isLast)
        {
            const float Half = WallThickness * 0.5f;
            void Slab(Material m, float x0, float x1, float y0, float y1, float z0, float z1)
            {
                if (x1 - x0 < 0.01f || y1 - y0 < 0.01f) return;
                mesh.Box(m, new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, y1 - y0, z1 - z0));
            }

            Slab(concrete, left - (isFirst ? Half : 0f), right + (isLast ? Half : 0f), bottom, top, 0f, Half);
            Slab(wing.band, left, right, bottom, Mathf.Min(top, BandHeight), -Half, 0f);
            Slab(wing.wall, left, right, Mathf.Max(bottom, BandHeight), top, -Half, 0f);
            // A rail hides the seam between the two colours, and a skirting the one to the floor
            if (bottom < BandHeight && top > BandHeight) Slab(cap, left, right, BandHeight - 0.05f, BandHeight + 0.05f, -Half - 0.03f, -Half);
            if (bottom <= 0f) Slab(cap, left, right, 0f, 0.14f, -Half - 0.02f, -Half);
        }

        private static void BuildWindow(MapMesh mesh, float left, float right, float bottom, float top)
        {
            float width = right - left, height = top - bottom, x = (left + right) * 0.5f, y = (bottom + top) * 0.5f;
            mesh.Box(glass, new Vector3(x, y, 0f), new Vector3(width, height, 0.04f));
            const float Frame = 0.12f, Depth = WallThickness + 0.08f;
            mesh.Box(cap, new Vector3(x, bottom, 0f), new Vector3(width + Frame, Frame, Depth));
            mesh.Box(cap, new Vector3(x, top, 0f), new Vector3(width + Frame, Frame, Depth));
            int panes = Mathf.Max(1, Mathf.RoundToInt(width / 1.7f));
            for (int i = 0; i <= panes; i++)
                mesh.Box(cap, new Vector3(left + width * i / panes, y, 0f), new Vector3(i == 0 || i == panes ? Frame : 0.07f, height, i == 0 || i == panes ? Depth : 0.12f));
        }

        private static void BuildDoor(Wing wing, Opening door)
        {
            Vector2 out2 = door.at - wing.center;
            Vector3 outward = Mathf.Abs(out2.x) > Mathf.Abs(out2.y) ? new Vector3(Mathf.Sign(out2.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(out2.y));
            GameObject go = new GameObject("Door_to_" + door.leadsTo);
            go.transform.SetParent(wing.root, false);
            go.transform.SetPositionAndRotation(new Vector3(door.at.x, 0f, door.at.y), Quaternion.LookRotation(outward));

            MapMesh frame = new MapMesh();
            const float Depth = WallThickness + 0.24f;
            foreach (float side in new[] { -1f, 1f })
            {
                frame.Box(metal, new Vector3(side * (DoorWidth * 0.5f + 0.02f), DoorHeight * 0.5f, 0f), new Vector3(0.16f, DoorHeight, Depth));
                foreach (float face in new[] { -1f, 1f })
                    frame.Box(hazard, new Vector3(side * (DoorWidth * 0.5f + 0.18f), DoorHeight * 0.5f, face * (WallThickness * 0.5f + 0.02f)), new Vector3(0.2f, DoorHeight, 0.05f));
            }
            frame.Box(metal, new Vector3(0f, DoorHeight, 0f), new Vector3(DoorWidth + 0.5f, 0.16f, Depth));
            frame.Box(metal, new Vector3(0f, 0.01f, 0f), new Vector3(DoorWidth, 0.03f, Depth));
            frame.Picture(Sign(wing.key), new Vector3(0f, DoorHeight + 0.42f, WallThickness * 0.5f + 0.05f), 2.4f, 0.6f, Quaternion.identity);
            frame.Picture(Sign(door.leadsTo), new Vector3(0f, DoorHeight + 0.42f, -WallThickness * 0.5f - 0.05f), 2.4f, 0.6f, Quaternion.Euler(0f, 180f, 0f));
            frame.Build("Frame", go.transform);

            BoxCollider sensor = go.AddComponent<BoxCollider>();
            sensor.isTrigger = true;
            sensor.center = Vector3.up * 1.25f;
            sensor.size = new Vector3(3.2f, 2.5f, 4f);
            SlidingDoor sliding = go.AddComponent<SlidingDoor>();
            SetField(sliding, "leftLeaf", BuildLeaf(go.transform, "LeftLeaf", -1f));
            SetField(sliding, "rightLeaf", BuildLeaf(go.transform, "RightLeaf", 1f));
        }

        private static Transform BuildLeaf(Transform door, string name, float side)
        {
            const float Width = DoorWidth * 0.5f;
            MapMesh leaf = new MapMesh();
            Material paint = MapKit.Mat("DoorLeaf", new Color(0.56f, 0.61f, 0.66f), 0.4f, 0.3f);
            leaf.Box(paint, new Vector3(0f, DoorHeight * 0.5f, 0f), new Vector3(Width, DoorHeight, 0.1f));
            foreach (float face in new[] { -1f, 1f })
            {
                leaf.Box(cap, new Vector3(0f, 0.55f, face * 0.055f), new Vector3(Width - 0.24f, 0.7f, 0.02f));
                leaf.Box(MapKit.Mat("DoorWindow", new Color(0.12f, 0.24f, 0.32f), 0.9f), new Vector3(side * -0.28f, 1.6f, face * 0.055f), new Vector3(0.24f, 0.75f, 0.02f));
                leaf.Box(steel, new Vector3(side * -0.52f, 1.05f, face * 0.075f), new Vector3(0.05f, 0.34f, 0.05f));
            }
            leaf.Box(hazard, new Vector3(0f, 0.09f, 0f), new Vector3(Width, 0.16f, 0.12f));
            GameObject go = leaf.Build(name, door, false);
            go.transform.localPosition = new Vector3(side * Width * 0.5f, 0f, 0f);
            return go.transform;
        }

        private static Material Sign(string place) => MapKit.Glow("Sign_" + place, Color.white, 0.75f, "sign_" + place);

        private static void BuildCeilingLamps(Wing wing)
        {
            Material panel = MapKit.Glow("Lamp_" + wing.key, wing.light, 1.9f);
            MapMesh panels = new MapMesh(), frames = new MapMesh();
            float step = wing.size * (wing.isOctagon ? 0.22f : 0.25f);
            foreach (float x in new[] { -step, step })
            foreach (float z in new[] { -step, step })
            {
                Vector3 at = wing.At(x, z, wing.height);
                frames.Box(cap, at + Vector3.down * 0.03f, new Vector3(2.3f, 0.06f, 0.75f));
                panels.Box(panel, at + Vector3.down * 0.07f, new Vector3(2.1f, 0.04f, 0.55f));
                wing.lamps.Add(MapKit.Lamp("Lamp", wing.root, at + Vector3.down * 0.1f, wing.light, 13f * wing.brightness, wing.size * 0.8f, true));
            }
            // Light that bounces off the floor, so the walls are not dark above the furniture
            wing.lamps.Add(MapKit.Lamp("Bounce", wing.root, wing.At(0f, 0f, 1.5f), wing.light, 5.5f * wing.brightness, wing.size));
            frames.Build("LampFrames", wing.root, false);
            Glowing(wing, panels, "LampPanels");
        }

        /// <summary>Adds something that shines only while there is power.</summary>
        private static GameObject Glowing(Wing wing, MapMesh mesh, string name)
        {
            GameObject go = mesh.Build(name, wing.root, false);
            wing.glowing.Add(go.GetComponent<Renderer>());
            return go;
        }

        private static void ConnectPower(Wing wing)
        {
            Light emergency = MapKit.Lamp("EmergencyLamp", wing.root, wing.At(0f, 0f, wing.height - 0.6f), new Color(1f, 0.16f, 0.10f), 7f, wing.size * 0.75f);
            wing.root.gameObject.AddComponent<RoomPower>().Configure(wing.lamps, wing.glowing, darkOff, emergency);
        }

        // ---------------------------------------------------------------- Bridges

        private static void BuildBridges(Transform station)
        {
            Transform root = Group("Bridges", station);
            MapMesh mesh = new MapMesh();
            Bridge(mesh, bridgeFloor, -35.6f, -32.4f, -9.8f, 0.8f);    // storage - workshop
            Bridge(mesh, bridgeFloor, -25.8f, -19.2f, 10.4f, 13.6f);   // workshop - control
            Bridge(mesh, bridgeFloor, -13.6f, -10.4f, -4.6f, 4.8f);    // control - plaza, with a blind corner
            Bridge(mesh, bridgeFloor, -10.4f, 2.5f, -4.6f, -1.4f);
            Bridge(mesh, grate, -4.8f, 5.6f, 10.4f, 13.6f);            // control - helipad deck
            Bridge(mesh, grate, 2.4f, 5.6f, 13.6f, 21f);
            Bridge(mesh, bridgeFloor, 12.4f, 15.6f, 4.5f, 18.3f);      // server room - plaza
            Bridge(mesh, bridgeFloor, 15.6f, 25.8f, 6.4f, 9.6f);       // and off it to the quarters
            Bridge(mesh, bridgeFloor, -23.8f, 2.3f, -21.6f, -18.4f);   // storage - cafeteria
            Bridge(mesh, bridgeFloor, -11.6f, -8.4f, -32.8f, -21.6f);  // and off it to the setup room

            Parapet(mesh, root, -35.5f, -9.8f, -35.5f, 0.8f);
            Parapet(mesh, root, -32.5f, -9.8f, -32.5f, 0.8f);
            Parapet(mesh, root, -25.8f, 10.5f, -19.2f, 10.5f);
            Parapet(mesh, root, -25.8f, 13.5f, -19.2f, 13.5f);
            Parapet(mesh, root, -13.5f, -4.6f, -13.5f, 4.8f);
            Parapet(mesh, root, -13.6f, -4.5f, 2.5f, -4.5f);
            Parapet(mesh, root, -10.5f, -1.6f, -10.5f, 4.8f);
            Parapet(mesh, root, -10.4f, -1.5f, 2.5f, -1.5f);
            Parapet(mesh, root, 12.5f, 4.5f, 12.5f, 18.3f);
            Parapet(mesh, root, 15.5f, 4.5f, 15.5f, 6.6f);
            Parapet(mesh, root, 15.5f, 9.4f, 15.5f, 18.3f);
            Parapet(mesh, root, 15.4f, 6.5f, 25.8f, 6.5f);
            Parapet(mesh, root, 15.4f, 9.5f, 25.8f, 9.5f);
            Parapet(mesh, root, -23.8f, -18.5f, 2.3f, -18.5f);
            Parapet(mesh, root, -23.8f, -21.5f, -11.4f, -21.5f);
            Parapet(mesh, root, -8.6f, -21.5f, 2.3f, -21.5f);
            Parapet(mesh, root, -11.5f, -32.8f, -11.5f, -21.4f);
            Parapet(mesh, root, -8.5f, -32.8f, -8.5f, -21.4f);
            Railing(mesh, root, -4.8f, 10.5f, 5.5f, 10.5f);
            Railing(mesh, root, 5.5f, 10.5f, 5.5f, 21f);
            Railing(mesh, root, -4.8f, 13.5f, 2.5f, 13.5f);
            Railing(mesh, root, 2.5f, 13.5f, 2.5f, 21f);
            mesh.Build("Bridges_Mesh", root);
        }

        private static void Bridge(MapMesh mesh, Material floor, float west, float east, float south, float north)
        {
            Vector3 size = new Vector3(east - west, 0.35f, north - south), center = new Vector3((west + east) * 0.5f, -0.175f, (south + north) * 0.5f);
            mesh.Box(floor, center, size);
            bool runsEast = size.x > size.z;
            float length = Mathf.Max(size.x, size.z);
            foreach (float side in new[] { -0.8f, 0.8f })
                mesh.Box(metal, center + new Vector3(runsEast ? 0f : side, -0.35f, runsEast ? side : 0f), new Vector3(runsEast ? length : 0.22f, 0.4f, runsEast ? 0.22f : length));
            int posts = Mathf.Max(1, Mathf.RoundToInt(length / 6f));
            for (int i = 0; i < posts; i++)
            {
                float t = length * ((i + 0.5f) / posts - 0.5f);
                foreach (float side in new[] { -1f, 1f })
                    mesh.Post(platform, center + new Vector3(runsEast ? t : side, SeaBed, runsEast ? side : t), 0.26f, -SeaBed - 0.5f, 12);
                mesh.Box(platform, center + new Vector3(runsEast ? t : 0f, -0.6f, runsEast ? 0f : t), new Vector3(runsEast ? 0.5f : 2.8f, 0.3f, runsEast ? 2.8f : 0.5f));
            }
        }

        /// <summary>The chest-high concrete side of a bridge.</summary>
        private static void Parapet(MapMesh mesh, Transform root, float x0, float z0, float x1, float z1)
        {
            Vector3 middle = new Vector3((x0 + x1) * 0.5f, 0f, (z0 + z1) * 0.5f), length = new Vector3(Mathf.Abs(x1 - x0), 0f, Mathf.Abs(z1 - z0));
            Vector3 Thick(float t, float height) => new Vector3(Mathf.Max(length.x, t), height, Mathf.Max(length.z, t));
            mesh.Box(concrete, middle + Vector3.up * 0.4f, Thick(0.2f, 1.5f));
            mesh.Box(bridgeStripe, middle + Vector3.up * 0.82f, Thick(0.215f, 0.22f));
            mesh.Box(cap, middle + Vector3.up * 1.18f, Thick(0.3f, 0.08f));
            Barrier(root, middle, Thick(0.2f, 3f));
        }

        private static void Railing(MapMesh mesh, Transform root, float x0, float z0, float x1, float z1)
        {
            Vector3 from = new Vector3(x0, 0f, z0), to = new Vector3(x1, 0f, z1), middle = (from + to) * 0.5f;
            float length = Vector3.Distance(from, to);
            Quaternion turn = Quaternion.LookRotation(to - from);
            foreach (float height in new[] { 0.55f, 1.08f }) mesh.Box(steel, middle + Vector3.up * height, new Vector3(0.06f, 0.06f, length), turn);
            int posts = Mathf.Max(1, Mathf.RoundToInt(length / 1.6f));
            for (int i = 0; i <= posts; i++) mesh.Box(steel, Vector3.Lerp(from, to, i / (float)posts) + Vector3.up * 0.55f, new Vector3(0.07f, 1.1f, 0.07f));
            GameObject barrier = Barrier(root, middle, new Vector3(0.16f, 3f, length));
            barrier.transform.rotation = turn;
        }

        // Nobody may end up in the sea, not even by standing on something
        private static GameObject Barrier(Transform root, Vector3 foot, Vector3 size)
        {
            GameObject go = new GameObject("Barrier");
            go.transform.SetParent(root, false);
            go.transform.position = foot + Vector3.up * (size.y * 0.5f);
            go.AddComponent<BoxCollider>().size = size;
            return go;
        }

        // ---------------------------------------------------------------- Small helpers

        private static Transform Group(string name, Transform parent)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        private static void SetField(Object target, string field, Object value)
        {
            SerializedObject so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildCameras(Transform root, Dictionary<string, Wing> wings)
        {
            SecurityCameraRig rig = Group("SecurityCameraRig", root).gameObject.AddComponent<SecurityCameraRig>();
            var labels = new[] { ("storage", "Storage (المستودع)"), ("workshop", "Workshop (الورشة)"), ("server", "Server Room (السيرفرات)"),
                                 ("setup", "Setup & OS (السيت أب)"), ("control", "Control Room (التحكم)"), ("quarters", "Quarters (غرفة النوم)") };
            foreach ((string key, string label) in labels)
            {
                Wing wing = wings[key];
                Transform point = Group("Cam_" + label, rig.transform);
                point.position = wing.At(wing.size * 0.4f, -wing.size * 0.4f, wing.height - 0.5f);
                point.LookAt(wing.At(0f, 0f));
                rig.AddCameraPoint(point, label);
            }
        }
    }
}
#endif
