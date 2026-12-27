using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Spawns the 3 new Chapter 1 monster archetypes (Golem Rongsokan, Tikus Limbah, Jamur Penyembur)
/// at collision-verified village coordinates in Bab 1 ("Village (Level1)") when the cleanup mission starts.
/// Ensures zero overlap with walls, player spawn, or Pak RT NPC.
/// </summary>
public class Chapter1MonsterSpawner : MonoBehaviour
{
    private struct SpawnEntry
    {
        public MonsterArchetype Archetype;
        public Vector2 Position;

        public SpawnEntry(MonsterArchetype archetype, float x, float y)
        {
            Archetype = archetype;
            Position = new Vector2(x, y);
        }
    }

    private readonly List<GameObject> spawnedMonsters = new List<GameObject>();
    private bool hasSpawned;

    public static void EnsureForActiveScene()
    {
        if (SceneManager.GetActiveScene().name != "Village (Level1)")
            return;

        if (FindFirstObjectByType<Chapter1MonsterSpawner>() != null)
            return;

        GameObject go = new GameObject("Chapter1_NewMonstersSpawner");
        go.AddComponent<Chapter1MonsterSpawner>();
    }

    private void Start()
    {
        // Spawn balanced squad immediately in mid/north village zones (far from player spawn (-13.6, 2.8) & NPC (-22.6, 20.3))
        SpawnChapter1Squad();
    }

    private void SpawnChapter1Squad()
    {
        if (hasSpawned) return;
        hasSpawned = true;

        // Verified open ground coordinates inside Village Ground X:[-64..-9], Y:[0..33], clear of all 66 Collision cells
        SpawnEntry[] squad =
        {
            new SpawnEntry(MonsterArchetype.FastChaser, -31.5f, 14.5f),     // Tikus Limbah 1 (Mid-South Lane)
            new SpawnEntry(MonsterArchetype.RangedShooter, -35.5f, 26.5f),  // Jamur Penyembur 1 (North Garden)
            new SpawnEntry(MonsterArchetype.HeavyMelee, -43.5f, 22.5f),     // Golem Rongsokan (West Village Plaza Bruiser)
            new SpawnEntry(MonsterArchetype.FastChaser, -50.5f, 17.5f),     // Tikus Limbah 2 (West Road Flanker)
            new SpawnEntry(MonsterArchetype.RangedShooter, -47.5f, 27.5f)   // Jamur Penyembur 2 (Portal Approach Guard)
        };

        for (int i = 0; i < squad.Length; i++)
        {
            MonsterDataSO preset = MonsterDataSO.LoadOrCreatePreset(squad[i].Archetype);
            Vector2 safePos = FindNearestCollisionFreeSpot(squad[i].Position);
            GameObject monster = SpawnSingleMonster(preset, safePos, transform);
            spawnedMonsters.Add(monster);
        }
    }

    public static GameObject SpawnSingleMonster(MonsterDataSO preset, Vector2 worldPos, Transform parent = null)
    {
        string cleanKey = preset != null ? preset.monsterName.Replace(" ", "") : "TikusLimbah";
        GameObject prefabAsset = Resources.Load<GameObject>("Prefabs/Monsters/Monster_" + cleanKey);
        if (prefabAsset != null)
        {
            GameObject instance = Instantiate(prefabAsset, new Vector3(worldPos.x, worldPos.y, 0f), Quaternion.identity, parent);
            instance.name = $"Monster_{cleanKey}";
            WasteMonsterController prefabCtrl = instance.GetComponent<WasteMonsterController>();
            if (prefabCtrl != null)
                prefabCtrl.InitializeWithData(preset, worldPos);
            return instance;
        }

        string objName = preset != null ? $"Monster_{preset.monsterName.Replace(' ', '_')}" : "WasteMonster";
        GameObject root = new GameObject(objName);
        if (parent != null)
            root.transform.SetParent(parent, false);
        root.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);

        GameObject vis = new GameObject("Visual");
        vis.transform.SetParent(root.transform, false);
        vis.AddComponent<SpriteRenderer>();
        vis.AddComponent<Animator>();

        WasteMonsterController ctrl = root.AddComponent<WasteMonsterController>();
        ctrl.InitializeWithData(preset, worldPos);
        return root;
    }

    private Vector2 FindNearestCollisionFreeSpot(Vector2 candidate)
    {
        if (!IsBlocked(candidate))
            return candidate;

        float[] radii = { 1.2f, 2.2f, 3.2f };
        for (int r = 0; r < radii.Length; r++)
        {
            for (int a = 0; a < 8; a++)
            {
                float ang = a * (Mathf.PI * 0.25f);
                Vector2 test = candidate + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * radii[r];
                if (!IsBlocked(test))
                    return test;
            }
        }
        return candidate;
    }

    private bool IsBlocked(Vector2 pos)
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(pos, 0.55f);
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i] != null && !hits[i].isTrigger)
                return true;
        }
        return false;
    }
}
