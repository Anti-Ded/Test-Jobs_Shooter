using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace TestJobsTDS.Weapons
{
    // Ётот Job за один проход по всем врагам:
    // 1. —читает вес каждого врага (1 / distance)
    // 2. —уммирует веса
    // 3. ƒелает взвешенный случайный выбор
    // ¬сЄ в одном потоке (IJob, не Parallel) Ч результат один индекс.
    [BurstCompile]
    public struct TargetSelectJob : IJob
    {
        [ReadOnly] public NativeArray<float3> Positions;
        [ReadOnly] public NativeArray<bool> Alive;
        [ReadOnly] public int Count;
        [ReadOnly] public float3 PlayerPosition;
        [ReadOnly] public float RandomValue; // 0..1, передаЄм снаружи

        // –езультат Ч индекс выбранного врага (-1 если никого нет)
        public NativeArray<int> ResultIndex;

        public void Execute()
        {
            // ѕроход 1 Ч считаем сумму весов
            float totalWeight = 0f;
            for (int i = 0; i < Count; i++)
            {
                if (!Alive[i]) continue;
                float dist = math.distance(PlayerPosition, Positions[i]);
                // ћинимальное рассто€ние 0.1 чтобы не делить на ноль
                float weight = 1f / math.max(dist, 0.1f);
                totalWeight += weight;
            }

            if (totalWeight <= 0f)
            {
                ResultIndex[0] = -1;
                return;
            }

            // ѕроход 2 Ч идЄм по врагам пока не израсходуем случайное значение
            float pick = RandomValue * totalWeight;
            float cumulative = 0f;

            for (int i = 0; i < Count; i++)
            {
                if (!Alive[i]) continue;
                float dist = math.distance(PlayerPosition, Positions[i]);
                float weight = 1f / math.max(dist, 0.1f);
                cumulative += weight;

                if (cumulative >= pick)
                {
                    ResultIndex[0] = i;
                    return;
                }
            }

            // Fallback Ч берЄм последнего живого
            for (int i = Count - 1; i >= 0; i--)
            {
                if (Alive[i]) { ResultIndex[0] = i; return; }
            }

            ResultIndex[0] = -1;
        }
    }
}