using System.Collections.Generic;
using UnityEngine;

namespace PCLockdown.Core
{
    /// <summary>
    /// Keeps spawn slots ready for YOUR custom character prefabs.
    /// Leave 'characterPrefabs' empty until you import your own characters.
    /// </summary>
    public class CharacterSpawnManager : MonoBehaviour
    {
        [Header("Assign Your Character Prefabs Later")]
        [SerializeField] private List<GameObject> characterPrefabs = new List<GameObject>();

        [Header("Map Spawn Points (Empty GameObjects)")]
        [SerializeField] private List<Transform> spawnPoints = new List<Transform>();

        [SerializeField] private bool spawnOnStart = false;

        private readonly List<GameObject> spawnedCharacters = new List<GameObject>();

        private void Start()
        {
            if (spawnOnStart)
            {
                SpawnAssignedCharacters();
            }
        }

        public void SpawnAssignedCharacters()
        {
            if (characterPrefabs.Count == 0 || spawnPoints.Count == 0)
            {
                Debug.Log("[CharacterSpawnManager] No character prefabs or spawn points assigned yet.");
                return;
            }

            for (int i = 0; i < characterPrefabs.Count; i++)
            {
                if (characterPrefabs[i] == null) continue;
                Transform pt = spawnPoints[i % spawnPoints.Count];
                GameObject instance = Instantiate(characterPrefabs[i], pt.position, pt.rotation);
                spawnedCharacters.Add(instance);
            }
        }

        public void ClearSpawned()
        {
            foreach (var obj in spawnedCharacters)
            {
                if (obj != null) Destroy(obj);
            }
            spawnedCharacters.Clear();
        }
    }
}
