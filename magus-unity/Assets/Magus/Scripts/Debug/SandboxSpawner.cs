using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.InputSystem;
using magus.battle;
using magus.chara;
using magus.master;

namespace magus.debug
{
    /// <summary>
    /// The combat sandbox's spawn keys (Docs/Testing.md, M1): F1 three Ember Slimes, F2 a Tide
    /// Caller, F3 a Stone Sentinel, F4 an elite Stone Sentinel, F5 clears. Enemies are the
    /// slime prefab given each enemy's data, scaled so they can be told apart. Greybox only.
    /// </summary>
    public class SandboxSpawner : MonoBehaviour
    {
        [System.Serializable]
        public class Entry
        {
            public Key Key;
            public string EnemyId;
            public int Count = 1;
            public float Scale = 1f;
        }

        [SerializeField] private string _prefabAddress = "Prefabs/Units/Enemies/en_slime_01";
        [SerializeField] private float _spawnDistance = 9f;
        [SerializeField] private Entry[] _entries =
        {
            new Entry { Key = Key.F1, EnemyId = "enemy_ember_slime", Count = 3, Scale = 1f },
            new Entry { Key = Key.F2, EnemyId = "enemy_tide_caller", Count = 1, Scale = 1.2f },
            new Entry { Key = Key.F3, EnemyId = "enemy_stone_sentinel", Count = 1, Scale = 1.7f },
            new Entry { Key = Key.F4, EnemyId = "enemy_stone_sentinel_elite", Count = 1, Scale = 2f },
        };

        private GameObject _prefab;
        private readonly List<GameObject> _spawned = new List<GameObject>();

        private async void Start()
        {
            _prefab = await Addressables.LoadAssetAsync<GameObject>(_prefabAddress).Task;
            if (_prefab == null)
            {
                Debug.LogError($"[SandboxSpawner] No prefab at '{_prefabAddress}'.");
            }
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || _prefab == null)
            {
                return;
            }
            foreach (var entry in _entries)
            {
                if (keyboard[entry.Key].wasPressedThisFrame)
                {
                    Spawn(entry);
                }
            }
            if (keyboard[Key.F5].wasPressedThisFrame)
            {
                Clear();
            }
        }

        private void Spawn(Entry entry)
        {
            var data = MasterData.GetMasterData<EnemyMasterData>(entry.EnemyId);
            if (data == null)
            {
                Debug.LogError($"[SandboxSpawner] No EnemyMasterData '{entry.EnemyId}'. Run Magus > Addressables > Apply Auto Addressing.");
                return;
            }
            var player = BattleController.Instance != null ? BattleController.Instance.PlayerController : null;
            var center = player != null ? player.transform.position : transform.position;
            var facing = player != null ? player.transform.forward : Vector3.forward;

            for (int i = 0; i < entry.Count; i++)
            {
                float angle = (i - (entry.Count - 1) * 0.5f) * 25f;
                var position = center + Quaternion.Euler(0f, angle, 0f) * facing * _spawnDistance;
                var enemy = Instantiate(_prefab, position, Quaternion.LookRotation(-facing, Vector3.up));
                enemy.name = $"{data.Name} {_spawned.Count + 1}";
                enemy.transform.localScale = Vector3.one * entry.Scale;
                enemy.GetComponent<EnemyController>()?.Configure(data);
                _spawned.Add(enemy);
            }
        }

        private void Clear()
        {
            foreach (var enemy in _spawned)
            {
                if (enemy != null)
                {
                    Destroy(enemy);
                }
            }
            _spawned.Clear();
        }
    }
}
