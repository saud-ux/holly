#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using PCLockdown.Core;
using PCLockdown.Environment;
using PCLockdown.Gameplay;

namespace PCLockdown.EditorTools
{
    /// <summary>The plaza, the helipad deck, the dock, the sea, the light of the day and the waiting lobby.</summary>
    public static partial class StationMap
    {
        private const float SeaLevel = -1.6f;
        private const float SeaBed = -9f;
        private static readonly Vector3 LobbyCenter = new Vector3(0f, 14f, -95f);
        private static readonly Vector3 TableCenter = new Vector3(14f, 0f, -4.6f);

        private static Material Leaf => MapKit.Mat("Leaf", new Color(0.24f, 0.50f, 0.20f), 0.2f);
        private static Material Soil => MapKit.Mat("Soil", new Color(0.24f, 0.17f, 0.11f), 0.05f);
        private static Material RedGlow => MapKit.Glow("RedGlow", new Color(1f, 0.18f, 0.12f), 2.8f);

        private static Vector3 BuildOutdoors(Transform root)
        {
            BuildPlaza(Group("Plaza", root));
            BuildDeck(Group("Deck", root));
            BuildDock(Group("Dock", root));
            return TableCenter;
        }

        // A paved platform with a thicker base in the water
        private static void Platform(MapMesh mesh, float west, float east, float south, float north)
        {
            List<Vector2> Rect(float grow) => new List<Vector2>
            {
                new Vector2(west - grow, north + grow), new Vector2(east + grow, north + grow), new Vector2(east + grow, south - grow), new Vector2(west - grow, south - grow)
            };
            mesh.Extrude(paving, platform, Rect(0f), -0.9f, 0f);
            mesh.Extrude(platform, platform, Rect(-0.4f), SeaBed, -0.9f);
        }

        // ---------------------------------------------------------------- Plaza

        private static void BuildPlaza(Transform root)
        {
            MapMesh mesh = new MapMesh();
            Platform(mesh, 2.4f, 19.6f, -11.3f, 4.6f);
            Railing(mesh, root, 2.5f, -11.2f, 2.5f, -4.6f);
            Railing(mesh, root, 2.5f, -1.4f, 2.5f, 4.5f);
            Railing(mesh, root, 2.5f, 4.5f, 12.4f, 4.5f);
            Railing(mesh, root, 15.6f, 4.5f, 19.5f, 4.5f);
            Railing(mesh, root, 19.5f, -11.2f, 19.5f, 4.5f);

            // The meeting table with a seat for each of the 16 players
            mesh.Post(MapKit.Mat("TableRing", new Color(0.36f, 0.48f, 0.56f), 0.3f), TableCenter, 4f, 0.015f, 40);
            mesh.Post(metal, TableCenter, 0.8f, 0.8f, 20, 0.55f);
            mesh.Post(white, TableCenter + Vector3.up * 0.8f, 2.3f, 0.1f, 40);
            mesh.Post(Wood, TableCenter + Vector3.up * 0.9f, 1.2f, 0.015f, 32);
            for (int i = 0; i < PCPanicConfig.MaxPlayers; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, i * 360f / PCPanicConfig.MaxPlayers, 0f);
                Vector3 seat = TableCenter + turn * Vector3.forward * 3f;
                mesh.Post(metal, seat, 0.06f, 0.44f, 8);
                mesh.Post(i % 2 == 0 ? bridgeStripe : Red, seat + Vector3.up * 0.44f, 0.27f, 0.08f, 16);
            }

            Planter(mesh, new Vector3(6.4f, 0f, 1.6f), 4.6f, 3.6f);
            for (int i = 0; i < 2; i++) MapKit.Model("Nature/cartoon-fern", "Fern", root, new Vector3(4.8f + i * 3.3f, 0.55f, 0.6f + i * 2.1f), i * 70f, 0.8f, false);
            mesh.Build("Plaza_Mesh", root);

            GameObject elephant = MapKit.Model("Animals/african-elephant", "Elephant_Statue", root, new Vector3(6.4f, 0.55f, 1.6f), 160f, 2.5f);
            Material stone = MapKit.Mat("ElephantStone", new Color(0.56f, 0.56f, 0.54f), 0.15f, 0f, "concrete", 1f);
            foreach (Renderer r in elephant.GetComponentsInChildren<Renderer>()) r.sharedMaterial = stone;

            foreach (Vector3 at in new[] { new Vector3(3.3f, 0f, -9f), new Vector3(18.8f, 0f, 2f) })
                MapKit.Model("Exterior/slatted-park-bench", "Bench", root, at, at.x < 10f ? East : West, 0.95f);
            foreach (Vector3 at in new[] { new Vector3(18.7f, 0f, -10.3f), new Vector3(11.4f, 0f, 3.7f), new Vector3(18.7f, 0f, 3.8f), new Vector3(3.3f, 0f, -10.6f) })
                MapKit.Model("Nature/potted-birds-nest-fern", "Plant", root, at, 0f, 1.1f);

            GameObject button = new GameObject("Meeting_Alarm_Button");
            button.transform.SetParent(root, false);
            button.transform.position = TableCenter + Vector3.up * 0.92f;
            MapMesh shape = new MapMesh();
            shape.Post(metal, Vector3.zero, 0.42f, 0.07f, 24);
            shape.Post(RedGlow, Vector3.up * 0.07f, 0.31f, 0.11f, 24, 0.27f);
            shape.Build("Button", button.transform);
            button.AddComponent<MeetingAlarmButton>();
        }

        private static void Planter(MapMesh mesh, Vector3 foot, float width, float depth)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                mesh.Box(concrete, foot + new Vector3(side * (width * 0.5f - 0.12f), 0.32f, 0f), new Vector3(0.24f, 0.64f, depth));
                mesh.Box(concrete, foot + new Vector3(0f, 0.32f, side * (depth * 0.5f - 0.12f)), new Vector3(width - 0.48f, 0.64f, 0.24f));
            }
            mesh.Box(Soil, foot + Vector3.up * 0.27f, new Vector3(width - 0.48f, 0.54f, depth - 0.48f));
        }

        // ---------------------------------------------------------------- Helipad deck

        private static void BuildDeck(Transform root)
        {
            MapMesh mesh = new MapMesh();
            Platform(mesh, -22f, 6.3f, 21f, 37f);
            Railing(mesh, root, -21.9f, 21.1f, 2.5f, 21.1f);
            Railing(mesh, root, 5.5f, 21.1f, 6.2f, 21.1f);
            Railing(mesh, root, -21.9f, 21.1f, -21.9f, 36.9f);
            Railing(mesh, root, -21.9f, 36.9f, -6.5f, 36.9f);
            Railing(mesh, root, -1.5f, 36.9f, 6.2f, 36.9f);
            Railing(mesh, root, 6.2f, 33.6f, 6.2f, 36.9f);
            BuildHelipad(mesh, root, new Vector2(-14.6f, 29f));

            Vector3 planter = new Vector3(0.6f, 0f, 31.4f);
            Planter(mesh, planter, 5.2f, 4f);
            MapKit.Model("Nature/palm-tree", "Palm", root, planter + new Vector3(-0.9f, 0.5f, 0.4f), 20f, 5.4f, false);
            MapKit.Model("Nature/palm-tree", "Palm", root, planter + new Vector3(1.4f, 0.5f, -0.6f), 150f, 4f, false);
            foreach (Vector3 at in new[] { new Vector3(-1.8f, 0.5f, -1.1f), new Vector3(0.2f, 0.5f, -1.2f), new Vector3(1.9f, 0.5f, 1.1f) })
                MapKit.Model("Nature/cartoon-fern", "Fern", root, planter + at, at.x * 60f, 1f, false);
            mesh.Box(Wood, planter + new Vector3(0.2f, 1.45f, -0.9f), new Vector3(1.9f, 0.08f, 0.08f));
            foreach (float side in new[] { -0.7f, 1.1f }) mesh.Box(Wood, planter + new Vector3(side, 0.95f, -0.9f), new Vector3(0.08f, 1f, 0.08f));
            MapKit.Model("Animals/green-parrot", "Parrot_Green", root, planter + new Vector3(-0.2f, 1.49f, -0.9f), South, 0.6f, false);
            MapKit.Model("Animals/cockatiel", "Parrot_Cockatiel", root, planter + new Vector3(0.6f, 1.49f, -0.9f), 200f, 0.55f, false);

            Crane(mesh, new Vector3(3.6f, 0f, 35.2f));
            Random.InitState(11);
            foreach (Vector3 at in new[] { new Vector3(-20.6f, 0f, 22.4f), new Vector3(-0.2f, 0f, 35.8f), new Vector3(-8f, 0f, 35.6f) }) WoodCrate(mesh, at, 1.1f, Random.Range(-15f, 15f));
            WoodCrate(mesh, new Vector3(-19.3f, 0f, 22.3f), 0.8f, 10f);
            WoodCrate(mesh, new Vector3(-20.6f, 1.1f, 22.4f), 0.7f, 30f);
            foreach (Vector3 at in new[] { new Vector3(-6.7f, 0f, 35.7f), new Vector3(1.2f, 0f, 35.9f), new Vector3(-20.9f, 0f, 35.8f) }) Barrel(mesh, at);
            mesh.Build("Deck_Mesh", root);
        }

        private static void BuildHelipad(MapMesh mesh, Transform root, Vector2 center)
        {
            const float Height = 2.2f, Size = 12f, StairWidth = 2.2f, Run = 3.8f;
            Material pad = MapKit.Mat("Helipad", new Color(0.30f, 0.34f, 0.38f), 0.2f, 0f, "concrete", 4f);
            List<Vector2> edge = Outline(center, Size, true);
            mesh.Extrude(platform, platform, Outline(center, Size - 1.6f, true), 0f, Height - 0.4f);
            mesh.Extrude(pad, concrete, edge, Height - 0.4f, Height);

            Vector3 middle = new Vector3(center.x, Height, center.y);
            const int Pieces = 40;
            for (int i = 0; i < Pieces; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, i * 360f / Pieces, 0f);
                mesh.Box(Yellow, middle + turn * new Vector3(0f, 0.008f, 4f), new Vector3(0.66f, 0.016f, 0.34f), turn);
            }
            foreach (float side in new[] { -1.05f, 1.05f }) mesh.Box(white, middle + new Vector3(side, 0.008f, 0f), new Vector3(0.6f, 0.016f, 3.8f));
            mesh.Box(white, middle + Vector3.up * 0.008f, new Vector3(1.5f, 0.016f, 0.6f));

            MapMesh beacons = new MapMesh();
            for (int i = 0; i < edge.Count; i++)
            {
                Vector2 a = edge[i], b = edge[(i + 1) % edge.Count];
                Vector2 inset = (center - (a + b) * 0.5f).normalized * 0.12f;
                beacons.Post(MapKit.Glow("OrangeGlow", new Color(1f, 0.55f, 0.12f), 2.6f), new Vector3(a.x, Height, a.y) + (middle - new Vector3(a.x, Height, a.y)).normalized * 0.7f, 0.1f, 0.12f, 10);
                bool isStairSide = a.x > center.x + Size * 0.49f && b.x > center.x + Size * 0.49f;
                if (!isStairSide) RaisedRailing(mesh, root, a + inset, b + inset, Height);
                else
                {
                    RaisedRailing(mesh, root, a + inset, new Vector2(a.x, center.y + StairWidth * 0.5f) + inset, Height);
                    RaisedRailing(mesh, root, new Vector2(b.x, center.y - StairWidth * 0.5f) + inset, b + inset, Height);
                }
            }
            beacons.Build("Beacons", root, false);

            // Open steps to look at, and one smooth slope to walk on
            MapMesh stairs = new MapMesh();
            Vector3 top = new Vector3(center.x + Size * 0.5f, Height, center.y), bottom = top + new Vector3(Run, -Height, 0f);
            const int Steps = 11;
            for (int i = 0; i < Steps; i++)
                stairs.Box(grate, Vector3.Lerp(top, bottom, (i + 0.5f) / Steps) + Vector3.down * 0.02f, new Vector3(Run / Steps + 0.04f, 0.06f, StairWidth));
            Quaternion slope = Quaternion.LookRotation(bottom - top);
            float length = Vector3.Distance(top, bottom);
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 out1 = Vector3.forward * side * StairWidth * 0.5f;
                stairs.Box(metal, (top + bottom) * 0.5f + out1 + Vector3.down * 0.08f, new Vector3(0.08f, 0.28f, length), slope);
                stairs.Box(steel, (top + bottom) * 0.5f + out1 + Vector3.up * 1f, new Vector3(0.06f, 0.06f, length), slope);
                for (int i = 0; i <= 3; i++) stairs.Box(steel, Vector3.Lerp(top, bottom, i / 3f) + out1 + Vector3.up * 0.5f, new Vector3(0.06f, 1f, 0.06f));
                GameObject rail = Barrier(root, (top + bottom) * 0.5f + out1, new Vector3(0.1f, 1.2f, length));
                rail.transform.rotation = slope;
            }
            stairs.Build("Stairs", root, false);
            GameObject ramp = Barrier(root, Vector3.zero, new Vector3(StairWidth, 0.2f, length + 0.1f));
            ramp.name = "Ramp";
            ramp.transform.SetPositionAndRotation((top + bottom) * 0.5f - slope * Vector3.up * 0.1f, slope);

            MapKit.Model("Exterior/airport-windsock", "Windsock", root, new Vector3(center.x - 4.4f, Height, center.y + 3.2f), 30f, 3f, false);
            OutdoorStation(root, "Station_HelipadSignal", new Vector3(center.x - 1.5f, Height, center.y - 5.1f), North, TaskId.CheckHelipadSignal, "[E] التحقق من إشارة المهبط (H)", 3.5f, (body, light) =>
            {
                body.Box(Yellow, new Vector3(0f, 0.5f, 0f), new Vector3(0.9f, 1f, 0.5f));
                body.Box(metal, new Vector3(0f, 1.04f, 0.04f), new Vector3(1f, 0.08f, 0.62f));
                body.Post(steel, new Vector3(0.4f, 1.08f, -0.15f), 0.025f, 0.5f, 8);
                Monitor(body, light, new Vector3(-0.08f, 1.08f, -0.05f), 0f, 0.7f, "radar");
            });
        }

        private static void RaisedRailing(MapMesh mesh, Transform root, Vector2 from, Vector2 to, float height)
        {
            mesh.At(Vector3.up * height);
            int before = root.childCount;
            Railing(mesh, root, from.x, from.y, to.x, to.y);
            root.GetChild(before).position += Vector3.up * height;
            mesh.At(Vector3.zero);
        }

        private static void Crane(MapMesh mesh, Vector3 foot)
        {
            mesh.Box(concrete, foot + Vector3.up * 0.25f, new Vector3(1.9f, 0.5f, 1.9f));
            mesh.Post(Yellow, foot + Vector3.up * 0.5f, 0.5f, 5f, 16, 0.42f);
            mesh.Post(metal, foot + Vector3.up * 5.5f, 0.75f, 0.25f, 16);
            mesh.At(foot + Vector3.up * 5.75f, 330f);
            mesh.Box(Yellow, new Vector3(0f, 0.75f, -0.5f), new Vector3(1.4f, 1.5f, 2f));
            mesh.Box(MapKit.Mat("DoorWindow", new Color(0.12f, 0.24f, 0.32f), 0.9f), new Vector3(0f, 0.95f, 0.52f), new Vector3(1.1f, 0.8f, 0.05f));
            mesh.Box(metal, new Vector3(0f, 0.6f, -1.8f), new Vector3(1.2f, 0.9f, 0.7f));

            Quaternion up = Quaternion.Euler(-42f, 0f, 0f);
            Vector3 start = new Vector3(0f, 1.2f, 0.4f);
            const float Length = 9f;
            foreach (float x in new[] { -0.3f, 0.3f })
            foreach (float y in new[] { -0.3f, 0.3f }) mesh.Box(Yellow, start + up * new Vector3(x, y, Length * 0.5f), new Vector3(0.1f, 0.1f, Length), up);
            for (int i = 0; i < 12; i++)
            {
                float lean = i % 2 == 0 ? 40f : -40f, along = (i + 0.5f) * Length / 12f;
                foreach (float x in new[] { -0.3f, 0.3f }) mesh.Box(Yellow, start + up * new Vector3(x, 0f, along), new Vector3(0.05f, 0.95f, 0.05f), up * Quaternion.Euler(lean, 0f, 0f));
                mesh.Box(Yellow, start + up * new Vector3(0f, 0.3f, along), new Vector3(0.6f, 0.05f, 0.05f), up);
            }
            Vector3 tip = start + up * new Vector3(0f, 0f, Length);
            mesh.Box(black, tip + Vector3.down * 2f, new Vector3(0.04f, 4f, 0.04f));
            mesh.Box(Red, tip + Vector3.down * 4.1f, new Vector3(0.3f, 0.4f, 0.2f));
            mesh.At(Vector3.zero);
        }

        private static void WoodCrate(MapMesh mesh, Vector3 foot, float size, float yaw)
        {
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 middle = foot + Vector3.up * size * 0.5f;
            Material dark = MapKit.Mat("WoodDark", new Color(0.44f, 0.29f, 0.17f), 0.2f, 0f, "planks", 1f);
            mesh.Box(Wood, middle, Vector3.one * (size - 0.06f), turn);
            foreach (float a in new[] { -0.5f, 0.5f })
            foreach (float b in new[] { -0.5f, 0.5f })
            {
                float e = size - 0.09f, t = 0.1f;
                mesh.Box(dark, middle + turn * new Vector3(a * e, b * e, 0f), new Vector3(t, t, size), turn);
                mesh.Box(dark, middle + turn * new Vector3(a * e, 0f, b * e), new Vector3(t, size, t), turn);
                mesh.Box(dark, middle + turn * new Vector3(0f, a * e, b * e), new Vector3(size, t, t), turn);
            }
        }

        private static void Barrel(MapMesh mesh, Vector3 foot)
        {
            mesh.Post(Red, foot, 0.32f, 0.95f, 18);
            foreach (float height in new[] { 0.02f, 0.31f, 0.62f, 0.9f }) mesh.Post(metal, foot + Vector3.up * height, 0.34f, 0.04f, 18);
        }

        // ---------------------------------------------------------------- Dock

        private static void BuildDock(Transform root)
        {
            const float West = -6.5f, East = -1.5f, South = 36.9f, North = 54.5f;
            MapMesh mesh = new MapMesh();
            Material rope = MapKit.Mat("Rope", new Color(0.78f, 0.68f, 0.48f), 0.05f);
            int planks = Mathf.RoundToInt((North - South) / 0.32f);
            float step = (North - South) / planks;
            for (int i = 0; i < planks; i++)
                mesh.Box(Wood, new Vector3((West + East) * 0.5f, -0.06f, South + (i + 0.5f) * step), new Vector3(East - West - 0.05f * (i % 3), 0.12f, step - 0.025f));
            foreach (float x in new[] { West + 0.5f, East - 0.5f }) mesh.Box(Wood, new Vector3(x, -0.27f, (South + North) * 0.5f), new Vector3(0.24f, 0.3f, North - South));
            foreach (float x in new[] { West, East })
            {
                const int Posts = 6;
                for (int i = 0; i <= Posts; i++)
                {
                    float z = Mathf.Lerp(South + 0.4f, North, i / (float)Posts);
                    mesh.Post(Wood, new Vector3(x, SeaBed, z), 0.17f, 1.05f - SeaBed, 12);
                    if (i < Posts) mesh.Box(rope, new Vector3(x, 0.8f, z + (North - South - 0.4f) / Posts * 0.5f), new Vector3(0.05f, 0.05f, (North - South) / Posts));
                }
                Barrier(root, new Vector3(x, 0f, (South + North) * 0.5f), new Vector3(0.2f, 3f, North - South));
            }
            mesh.Box(rope, new Vector3((West + East) * 0.5f, 0.8f, North), new Vector3(East - West, 0.05f, 0.05f));
            Barrier(root, new Vector3((West + East) * 0.5f, 0f, North), new Vector3(East - West, 3f, 0.2f));

            WoodCrate(mesh, new Vector3(-2.4f, 0f, 44f), 0.9f, 12f);
            WoodCrate(mesh, new Vector3(-5.7f, 0f, 47.6f), 0.8f, -9f);
            Barrel(mesh, new Vector3(-2.2f, 0f, 52.6f));
            Barrel(mesh, new Vector3(-2.3f, 0f, 53.5f));
            mesh.Build("Dock_Mesh", root);
            Barrier(root, new Vector3((West + East) * 0.5f, -0.12f, (South + North) * 0.5f), new Vector3(East - West, 0.12f, North - South)).name = "Floor";
            GameObject buoy = MapKit.Model("Exterior/life-buoy-ring", "Life_Buoy", root, Vector3.zero, 0f, 0.17f, false);
            buoy.transform.SetPositionAndRotation(new Vector3(-6.25f, 0.62f, 42.9f), Quaternion.Euler(0f, 0f, 90f));
            MapKit.Model("Tech/sci-fi-power-generator", "Generator", root, new Vector3(-5.2f, 0f, 53.1f), 180f, 1.7f);
            OutdoorStation(root, "Station_FuelGenerator", new Vector3(-3.6f, 0f, 53.4f), 180f, TaskId.RefuelGenerator, "[E] تعبئة وقود المولّد (Dock)", 4f, (body, light) =>
            {
                body.Box(Red, new Vector3(0f, 0.75f, 0f), new Vector3(0.75f, 1.5f, 0.5f));
                body.Box(black, new Vector3(0f, 1.15f, 0.255f), new Vector3(0.6f, 0.42f, 0.02f));
                body.Box(hazard, new Vector3(0f, 0.1f, 0f), new Vector3(0.8f, 0.2f, 0.55f));
                body.Box(black, new Vector3(0.44f, 0.8f, 0.05f), new Vector3(0.07f, 0.9f, 0.07f));
                light.Picture(Screen("fuel"), new Vector3(0f, 1.15f, 0.27f), 0.54f, 0.36f, Quaternion.identity);
            });
        }

        private static void OutdoorStation(Transform root, string name, Vector3 foot, float yaw, TaskId task, string prompt, float seconds, System.Action<MapMesh, MapMesh> draw)
        {
            (GameObject go, MapMesh light) = StationBody(root, name, foot, yaw, task, prompt, seconds, false, draw);
            light.Build("Glow", go.transform, false);
        }

        // ---------------------------------------------------------------- Sea

        private static void BuildSea(Transform root)
        {
            const string Path = "Assets/Materials/Map/Sea.mat";
            Material sea = AssetDatabase.LoadAssetAtPath<Material>(Path);
            if (sea == null) AssetDatabase.CreateAsset(sea = new Material(Shader.Find("WhoBrokeIt/Sea")), Path);

            // Small squares near the station and bigger ones towards the horizon
            const int Side = 180;
            float Spread(int i)
            {
                float t = i * 2f / Side - 1f;
                return Mathf.Sign(t) * (Mathf.Abs(t) * 170f + Mathf.Pow(Mathf.Abs(t), 5f) * 730f);
            }
            List<Vector3> points = new List<Vector3>();
            List<int> triangles = new List<int>();
            for (int z = 0; z <= Side; z++)
            for (int x = 0; x <= Side; x++)
            {
                points.Add(new Vector3(Spread(x), 0f, Spread(z)));
                if (x == Side || z == Side) continue;
                int i = z * (Side + 1) + x;
                triangles.AddRange(new[] { i, i + Side + 1, i + 1, i + 1, i + Side + 1, i + Side + 2 });
            }
            Mesh mesh = new Mesh { name = "Sea", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(points);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            MapKit.Store(mesh);
            GameObject surface = new GameObject("Sea_Surface");
            surface.transform.SetParent(root, false);
            surface.transform.position = Vector3.up * SeaLevel;
            surface.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = surface.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = sea;
            renderer.shadowCastingMode = ShadowCastingMode.Off;

            MapMesh bed = new MapMesh();
            bed.Box(MapKit.Mat("SeaBed", new Color(0.05f, 0.27f, 0.33f), 0f), Vector3.up * SeaBed, new Vector3(1800f, 0.2f, 1800f));
            bed.Build("Sea_Bed", root, false);

            GameObject whale = Animal("humpback-whale", "Whale_Breaching", root, new Vector3(-31f, 1.4f, 32f), 11f);
            whale.transform.rotation = Quaternion.Euler(-58f, 150f, 12f);
            MapMesh splash = new MapMesh();
            Material foam = MapKit.Glass("Foam", new Color(0.93f, 0.98f, 1f, 0.55f));
            Random.InitState(3);
            for (int i = 0; i < 26; i++)
            {
                Vector3 away = Quaternion.Euler(0f, i * 360f / 26f, 0f) * Vector3.forward;
                splash.Post(foam, new Vector3(-31f, SeaLevel - 0.2f, 32f) + away * Random.Range(2f, 3.4f), Random.Range(0.25f, 0.6f), Random.Range(0.4f, 1.7f), 7, 0.05f, Quaternion.LookRotation(away) * Quaternion.Euler(Random.Range(10f, 35f), 0f, 0f));
            }
            splash.Build("Whale_Splash", root, false);

            Swimmer(root, "great-white-shark", "Shark", new Vector3(-19.5f, 0f, -6f), 4.2f, 3.6f, -2f, 0.35f, 0f, 0.12f);
            Swimmer(root, "bottlenose-dolphin", "Dolphin_1", new Vector3(34f, 0f, -24f), 6.5f, 2.6f, -1.7f, 0.5f, 0f, 1f);
            Swimmer(root, "bottlenose-dolphin", "Dolphin_2", new Vector3(34f, 0f, -24f), 7.8f, 2.4f, -1.7f, 0.5f, -22f, 0.9f);
        }

        private static GameObject Animal(string file, string name, Transform root, Vector3 position, float length)
        {
            GameObject go = MapKit.Model("Animals/" + file, name, root, Vector3.zero, 0f, 1f, false);
            Vector3 size = MapKit.BoundsOf(go).size;
            go.transform.localScale *= length / Mathf.Max(size.x, size.y, size.z);
            go.transform.position = position;
            return go;
        }

        private static void Swimmer(Transform root, string file, string name, Vector3 center, float radius, float length, float depth, float speed, float startAngle, float bob)
        {
            Transform middle = Group(name + "_Circle", root);
            middle.position = center;
            GameObject go = Animal(file, name, root, new Vector3(center.x + radius, depth, center.z), length);
            MarineOrbit orbit = go.AddComponent<MarineOrbit>();
            SetField(orbit, "orbitCenter", middle);
            SerializedObject so = new SerializedObject(orbit);
            so.FindProperty("radius").floatValue = radius;
            so.FindProperty("orbitSpeed").floatValue = speed;
            so.FindProperty("startAngleDeg").floatValue = startAngle;
            so.FindProperty("bobAmplitude").floatValue = bob;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- Daylight

        public static void BuildDaylight(Transform root)
        {
            Light sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(root, false);
            sun.transform.rotation = Quaternion.Euler(48f, -38f, 0f);
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.85f);
            sun.intensity = 1.9f;
            sun.shadows = LightShadows.Soft;

            const string SkyPath = "Assets/Materials/Map/Sky.mat";
            Material sky = AssetDatabase.LoadAssetAtPath<Material>(SkyPath);
            if (sky == null) AssetDatabase.CreateAsset(sky = new Material(Shader.Find("Skybox/Procedural")), SkyPath);
            sky.SetFloat("_SunSize", 0.035f);
            sky.SetFloat("_AtmosphereThickness", 0.8f);
            sky.SetColor("_SkyTint", new Color(0.50f, 0.50f, 0.50f));
            sky.SetColor("_GroundColor", new Color(0.36f, 0.62f, 0.70f));
            sky.SetFloat("_Exposure", 1.75f);
            EditorUtility.SetDirty(sky);

            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.40f, 0.48f, 0.56f);
            RenderSettings.ambientEquatorColor = new Color(0.44f, 0.50f, 0.55f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.44f, 0.45f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.74f, 0.88f, 0.94f);
            RenderSettings.fogDensity = 0.0032f;

            const string ProfilePath = "Assets/Settings/StationLook.asset";
            AssetDatabase.DeleteAsset(ProfilePath);
            VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);
            T Effect<T>() where T : VolumeComponent
            {
                T effect = profile.Add<T>(true);
                effect.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(effect, profile);
                return effect;
            }
            Effect<Tonemapping>().mode.value = TonemappingMode.Neutral;
            Bloom bloom = Effect<Bloom>();
            bloom.threshold.value = 1.05f;
            bloom.intensity.value = 0.45f;
            bloom.scatter.value = 0.6f;
            ColorAdjustments colors = Effect<ColorAdjustments>();
            colors.postExposure.value = 0.1f;
            colors.contrast.value = 10f;
            colors.saturation.value = 10f;
            Vignette vignette = Effect<Vignette>();
            vignette.intensity.value = 0.18f;
            vignette.smoothness.value = 0.5f;
            EditorUtility.SetDirty(profile);
            Volume volume = Group("Look", root).gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        public static void PolishCamera(Camera camera)
        {
            UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            camera.farClipPlane = 1000f;
        }

        // ---------------------------------------------------------------- Lobby

        /// <summary>The waiting room: a tower far out in the sea that looks at the station. Returns the middle of its floor.</summary>
        public static Vector3 BuildLobby(Transform parent)
        {
            Transform root = Group("03_Lobby_Tower", parent);
            Vector3 c = LobbyCenter;
            MapMesh mesh = new MapMesh();
            Material floor = MapKit.Mat("LobbyFloor", new Color(0.66f, 0.70f, 0.74f), 0.5f, 0f, "floor_tiles", 2f), wall = MapKit.Mat("LobbyWall", new Color(0.80f, 0.84f, 0.88f), 0.15f, 0f, "wall", 2f);
            mesh.Box(floor, c + Vector3.down * 0.25f, new Vector3(22f, 0.5f, 14f));
            mesh.Box(ceiling, c + Vector3.up * 4.2f, new Vector3(22.6f, 0.4f, 14.6f));
            mesh.Box(wall, c + new Vector3(0f, 2f, -6.85f), new Vector3(22f, 4f, 0.3f));
            foreach (float side in new[] { -1f, 1f }) mesh.Box(wall, c + new Vector3(side * 10.85f, 2f, 0f), new Vector3(0.3f, 4f, 14f));
            mesh.Box(glass, c + new Vector3(0f, 2f, 6.85f), new Vector3(21.4f, 4f, 0.08f));
            for (int i = 0; i <= 6; i++) mesh.Box(cap, c + new Vector3(-10.7f + i * 21.4f / 6f, 2f, 6.85f), new Vector3(0.12f, 4f, 0.2f));
            foreach (float x in new[] { -7f, 7f })
            foreach (float z in new[] { -4f, 4f }) mesh.Post(platform, new Vector3(c.x + x, SeaBed, c.z + z), 0.8f, c.y - 0.4f - SeaBed, 16);
            mesh.Post(metal, c + new Vector3(0f, 0f, 0.5f), 0.2f, 0.42f);
            mesh.Post(white, c + new Vector3(0f, 0.42f, 0.5f), 1.4f, 0.08f, 32);
            mesh.Box(metal, c + new Vector3(3.2f, 0.55f, 5.4f), new Vector3(1.2f, 1.1f, 0.6f));
            mesh.Build("Lobby_Mesh", root);

            MapMesh lamps = new MapMesh();
            foreach (float x in new[] { -6f, 0f, 6f })
            {
                lamps.Box(MapKit.Glow("Lamp_lobby", new Color(1f, 0.94f, 0.84f), 1.9f), c + new Vector3(x, 3.97f, 0f), new Vector3(2.4f, 0.06f, 0.7f));
                MapKit.Lamp("Lamp", root, c + new Vector3(x, 3.9f, 0f), new Color(1f, 0.94f, 0.84f), 14f, 14f, true);
            }
            lamps.Picture(Screen("map"), c + new Vector3(0f, 2.1f, -6.68f), 3f, 3f, Quaternion.identity);
            lamps.Build("Glow", root, false);
            MapKit.Model("Furniture/l-shaped-sectional-sofa", "Sofa", root, c + new Vector3(-8.6f, 0f, -0.5f), East, 0.9f);
            MapKit.Model("Furniture/beige-three-seat-sofa", "Sofa", root, c + new Vector3(9.6f, 0f, -0.5f), West, 0.95f);
            foreach (float x in new[] { -10f, 10f }) MapKit.Model("Nature/potted-birds-nest-fern", "Plant", root, c + new Vector3(x, 0f, -6f), 0f, 1.3f);
            return c;
        }
    }
}
#endif
