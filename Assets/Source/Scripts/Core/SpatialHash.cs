using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace TestJobsTDS.Core
{
    // Пространственный хеш для быстрого поиска врагов рядом с точкой.
    // Мир делится на ячейки cellSize x cellSize.
    // Для каждой пули проверяем только врагов в 9 соседних ячейках (3x3 вокруг пули).
    // Сложность: O(enemies) на rebuild + O(9 * enemies_per_cell) на запрос
    // вместо O(bullets * enemies) в наивном варианте.
    public class SpatialHash
    {
        readonly float _cellSize;
        readonly float _invCellSize;

        // key = hash ячейки, value = список индексов врагов в ней
        // Используем NativeParallelMultiHashMap — thread-safe, работает с Jobs
        NativeParallelMultiHashMap<int2, int> _map;

        public SpatialHash(float cellSize, int capacity)
        {
            _cellSize = cellSize;
            _invCellSize = 1f / cellSize;
            _map = new NativeParallelMultiHashMap<int2, int>(
                capacity * 4, Allocator.Persistent);
        }

        // Вызывать каждый кадр перед проверкой попаданий
        public void Rebuild(NativeArray<float3> positions,
                            NativeArray<bool> alive,
                            int capacity)
        {
            _map.Clear();
            for (int i = 0; i < capacity; i++)
            {
                if (!alive[i]) continue;
                int2 cell = WorldToCell(positions[i]);
                _map.Add(cell, i);
            }
        }

        // Возвращает всех врагов в радиусе radius от точки pos
        // results — выходной список, заполняем снаружи
        public void Query(float3 pos, float radius,
                          NativeList<int> results)
        {
            results.Clear();
            int2 center = WorldToCell(pos);
            int cellRadius = Mathf.CeilToInt(radius * _invCellSize);

            for (int x = -cellRadius; x <= cellRadius; x++)
                for (int z = -cellRadius; z <= cellRadius; z++)
                {
                    int2 cell = center + new int2(x, z);
                    if (_map.TryGetFirstValue(cell, out int idx, out var it))
                    {
                        do { results.Add(idx); }
                        while (_map.TryGetNextValue(out idx, ref it));
                    }
                }
        }

        int2 WorldToCell(float3 pos) => new int2(
            Mathf.FloorToInt(pos.x * _invCellSize),
            Mathf.FloorToInt(pos.z * _invCellSize));

        public void Dispose()
        {
            if (_map.IsCreated) _map.Dispose();
        }
    }
}