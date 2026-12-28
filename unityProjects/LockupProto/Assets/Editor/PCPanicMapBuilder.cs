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
    /// Rebuilds the whole game scene with one click: the station (StationMap), the lobby, the 16 players, the cameras and the systems.
    /// </summary>
    public static class PCPanicMapBuilder
    {
        private const string RootName = "WHO_BROKE_IT_World";

        [MenuItem("Tools/WHO BROKE IT?/Build Complete WHO BROKE IT? Game Now")]
        public static void BuildGame()
        {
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

            Vector3 table = StationMap.Build(root.transform);
            StationMap.BuildDaylight(root.transform);
            Vector3 lc = StationMap.BuildLobby(root.transform);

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
            // West of the meeting table. The crew stands in rows behind this point.
            localMatchAnchor.position = new Vector3(7.8f, 0.15f, -6.4f);
            localMatchAnchor.LookAt(new Vector3(table.x, 0.15f, table.z));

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

            chars.AddComponent<CrewLineup>().Configure(localPC, crewMembers, AssetDatabase.LoadAssetAtPath<CrewCatalog>(CrewSetup.CatalogPath));

            // =========================================================================
            // 5. CAMERAS, LIGHTING & SYSTEMS
            // =========================================================================
            Camera isoCam = Camera.main;
            if (isoCam != null)
            {
                isoCam.orthographic = true;
                isoCam.orthographicSize = 42f;
                isoCam.transform.position = new Vector3(-68f, 80f, -80f);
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
                StationMap.PolishCamera(fpCam);
                localPC.Configure(eye.transform, fpCam, isoCam);
            }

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
            mod.AddComponent<ChatModerationGuard>();

            PCPanicUI ui = sys.AddComponent<PCPanicUI>();
            ui.Configure(localPC, localPI, localLobbyAnchor, localMatchAnchor);

            // Save scene
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), "Assets/Scenes/SampleScene.unity");
            Debug.Log("[WHO BROKE IT?] Built complete world: 16 players, 12 tasks, 7 closed rooms, elevated Lobby, 10 reference PC parts, reversible PlayerBanManager!");
        }
    }
}
#endif
