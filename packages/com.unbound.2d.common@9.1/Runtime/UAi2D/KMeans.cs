using System;
using Unity.Collections;
using Unity.Mathematics;

namespace UnityEngine.U2D.Common.UAi
{
    internal struct kMeans
    {
        internal static int Cluster(NativeArray<float2> items, int k, int maxIterations, NativeArray<int> assignments, NativeArray<float2> centroids)
        {
            int n = items.Length;
            if (n == 0 || k <= 0)
                return 0;

            int clusters = math.min(k, n);
            for (int c = 0; c < clusters; c++)
                centroids[c] = items[(c * n) / clusters];

            var sums = new NativeArray<float2>(clusters, Allocator.Temp);
            var counts = new NativeArray<int>(clusters, Allocator.Temp);
            try
            {
                int iter = 0;
                for (; iter < maxIterations; iter++)
                {
                    bool changed = false;
                    for (int c = 0; c < clusters; c++)
                    {
                        sums[c] = float2.zero;
                        counts[c] = 0;
                    }

                    for (int i = 0; i < n; i++)
                    {
                        float2 p = items[i];
                        int best = 0;
                        float bestDist = math.distancesq(p, centroids[0]);
                        for (int c = 1; c < clusters; c++)
                        {
                            float d = math.distancesq(p, centroids[c]);
                            if (d < bestDist)
                            {
                                bestDist = d;
                                best = c;
                            }
                        }

                        if (assignments[i] != best)
                        {
                            assignments[i] = best;
                            changed = true;
                        }
                        sums[best] += p;
                        counts[best] += 1;
                    }

                    for (int c = 0; c < clusters; c++)
                    {
                        if (counts[c] > 0)
                            centroids[c] = sums[c] / counts[c];
                    }

                    if (!changed)
                        break;
                }

                return iter;
            }
            finally
            {
                sums.Dispose();
                counts.Dispose();
            }
        }
    }
}
