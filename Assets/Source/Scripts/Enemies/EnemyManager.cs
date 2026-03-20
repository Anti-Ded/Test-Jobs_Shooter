using System.Collections.Generic;
using TestJobsTDS.Core;
using TestJobsTDS.Pools;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace TestJobsTDS.Enemies
{
    public class EnemyManager : GameSystem
    {
        [Header("Prefabs")]
        [SerializeField] GameObject enemyPrefab;

        PoolObject _pool;

        readonly List<Transform> _transforms = new();
        readonly List<int> _freeSlots = new();

        JobHandle _moveJobHandle;
        bool _jobScheduled;

        float _spawnTimer;

        public override void OnStart()
        {
            game.enemyManager = this;

            const int arrayCapacity = 500;
            game.InitNativeArrays(arrayCapacity, arrayCapacity * 10, 64);
            game.EnemyCapacity = arrayCapacity;

            _pool = new PoolObject(enemyPrefab, config.maxEnemies, transform);

            for (int i = 0; i < arrayCapacity; i++)
            {
                _transforms.Add(null);
                _freeSlots.Add(i);
            }
        }

        public override void OnUpdate()
        {
            if (game.playerTransform == null) return;

            CompleteAndApply();
            TickFlashTimers();
            TrySpawn();
            ScheduleMoveJob();
        }

        void ScheduleMoveJob()
        {
            if (game.EnemyCount == 0) return;

            var job = new EnemyMoveJob
            {
                Alive = game.EnemyAlive,
                PlayerPosition = (float3)game.playerTransform.position,
                Speed = config.enemySpeed,
                DeltaTime = Time.deltaTime,
                Positions = game.EnemyPositions,
                Velocities = game.EnemyVelocities,
                Knockbacks = game.EnemyKnockback,
            };

            // 32-64 Ч хорошее значение дл€ 100 врагов.
            game.EnemyMoveJobHandle = job.Schedule(game.EnemyCapacity, 32); // было config.maxEnemies
            _moveJobHandle = game.EnemyMoveJobHandle;
            _jobScheduled = true;
        }
        public void CompleteEnemyJob()
        {
            if (_jobScheduled)
            {
                _moveJobHandle.Complete();
                _jobScheduled = false;

                // ѕримен€ем позиции к Transform'ам раз уж завершили
                ApplyPositions();
            }
        }
        void CompleteAndApply()
        {
            if (!_jobScheduled) return;
            _moveJobHandle.Complete();
            _jobScheduled = false;
            ApplyPositions();
        }

        void ApplyPositions()
        {
            for (int i = 0; i < game.EnemyCapacity; i++)
            {
                if (!game.EnemyAlive[i] || _transforms[i] == null) continue;
                _transforms[i].position = (Vector3)game.EnemyPositions[i];

                float3 vel = game.EnemyVelocities[i];
                if (math.lengthsq(vel) > 0.01f)
                    _transforms[i].rotation = Quaternion.LookRotation(
                        new Vector3(vel.x, 0f, vel.z));
            }
        }

        void TickFlashTimers()
        {
            for (int i = 0; i < game.EnemyCapacity; i++)
            {
                if (!game.EnemyAlive[i]) continue;
                float t = game.EnemyFlashTimer[i];
                if (t <= 0f) continue;

                t -= Time.deltaTime;
                game.EnemyFlashTimer[i] = t;

                // цвет врага
                var r = _transforms[i]?.GetComponent<Renderer>();
                if (r != null)
                    r.material.color = t > 0f ? Color.red : Color.white;
            }
        }

        void TrySpawn()
        {
            if (game.EnemyCount >= game.EnemyCapacity) return;

            _spawnTimer += Time.deltaTime;
            float interval = 1f / config.spawnRate;
            while (_spawnTimer >= interval && game.EnemyCount < game.EnemyCapacity)
            {
                _spawnTimer -= interval;
                SpawnOne();
            }
        }

        void SpawnOne()
        {
            if (_freeSlots.Count == 0) return;

            // свободный слот
            int idx = _freeSlots[_freeSlots.Count - 1];
            _freeSlots.RemoveAt(_freeSlots.Count - 1);

            float angle = UnityEngine.Random.Range(0f, math.PI * 2f);
            float r = config.spawnRadius;
            float3 spawnPos = (float3)game.playerTransform.position
                + new float3(math.cos(angle) * r, 0f, math.sin(angle) * r);

            game.EnemyPositions[idx] = spawnPos;
            game.EnemyVelocities[idx] = float3.zero;
            game.EnemyHp[idx] = config.enemyMaxHp;
            game.EnemyAlive[idx] = true;
            game.EnemyFlashTimer[idx] = 0f;
            game.EnemyKnockback[idx] = float3.zero;
            game.EnemyCount++;

            var go = _pool.Get((Vector3)spawnPos, Quaternion.identity);
            _transforms[idx] = go.transform;
        }

        public void DamageEnemy(int idx, float damage, float3 hitDir)
        {
            if (!game.EnemyAlive[idx]) return;

            float hp = game.EnemyHp[idx] - damage;
            game.EnemyHp[idx] = hp;

            game.EnemyKnockback[idx] = hitDir * config.knockbackForce;
            game.EnemyFlashTimer[idx] = config.flashDuration;

            if (hp <= 0f) KillEnemy(idx);
        }

        void KillEnemy(int idx)
        {
            game.EnemyAlive[idx] = false;
            game.EnemyCount--;

            if (_transforms[idx] != null)
            {
                _pool.Return(_transforms[idx].gameObject);
                _transforms[idx] = null;
            }

            _freeSlots.Add(idx);
        }

        void OnDestroy()
        {
            if (_jobScheduled) _moveJobHandle.Complete();
        }
    }
}