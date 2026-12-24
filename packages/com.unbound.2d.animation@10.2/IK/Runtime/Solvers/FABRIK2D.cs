using System;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace UnityEngine.U2D.IK
{
    [MovedFrom("UnityEngine.Experimental.U2D.IK")]
    public struct FABRIKChain2D
    {
        public Vector2 first => positions != null && positions.Length > 0 ? positions[0] : Vector2.zero;
        public Vector2 last => positions != null && positions.Length > 0 ? positions[positions.Length - 1] : Vector2.zero;

        public Vector2 origin;
        public Vector2 target;
        public float sqrTolerance;
        public Vector2[] positions;
        public float[] lengths;
        public int[] subChainIndices;
        public Vector3[] worldPositions;
    }

    public static class FABRIK2D
    {
        public static bool Solve(
            Vector2 targetPosition,
            int solverLimit,
            float tolerance,
            float[] lengths,
            ref Vector2[] positions)
        {
            if (positions == null || lengths == null || positions.Length < 2 || lengths.Length < positions.Length - 1)
                return false;

            int last = positions.Length - 1;
            Vector2 origin = positions[0];
            if (tolerance < 0f) tolerance = 0f;
            float sqrTol = tolerance * tolerance;

            for (int iter = 0; iter < solverLimit; iter++)
            {
                float errX = targetPosition.x - positions[last].x;
                float errY = targetPosition.y - positions[last].y;
                if (errX * errX + errY * errY <= sqrTol)
                    break;

                BackwardPass(targetPosition, lengths, positions, last);
                ForwardPass(origin, lengths, positions, last);
            }

            return true;
        }

        public static bool SolveChain(int solverLimit, ref FABRIKChain2D[] chains)
        {
            if (chains == null || chains.Length == 0)
                return false;

            for (int iter = 0; iter < solverLimit; iter++)
            {
                bool allConverged = true;
                for (int i = 0; i < chains.Length; i++)
                {
                    var ch = chains[i];
                    if (ch.positions == null || ch.positions.Length < 2)
                        continue;

                    if (ch.subChainIndices == null || ch.subChainIndices.Length == 0)
                    {
                        Vector2 tip = ch.last;
                        float dx = ch.target.x - tip.x;
                        float dy = ch.target.y - tip.y;
                        if (dx * dx + dy * dy > ch.sqrTolerance)
                        {
                            allConverged = false;
                            break;
                        }
                    }
                }

                if (allConverged)
                    break;

                SolveChainBackward(0, chains);
                SolveChainForward(0, chains);
            }

            return true;
        }

        private static void BackwardPass(Vector2 target, float[] lengths, Vector2[] positions, int last)
        {
            positions[last] = target;
            for (int i = last - 1; i >= 0; i--)
            {
                float dx = positions[i].x - positions[i + 1].x;
                float dy = positions[i].y - positions[i + 1].y;
                float lenSq = dx * dx + dy * dy;
                float segLen = lengths[i];
                if (lenSq > 1e-12f)
                {
                    float scale = segLen / MathF.Sqrt(lenSq);
                    positions[i] = new Vector2(positions[i + 1].x + dx * scale, positions[i + 1].y + dy * scale);
                }
                else
                {
                    positions[i] = new Vector2(positions[i + 1].x + segLen, positions[i + 1].y);
                }
            }
        }

        private static void ForwardPass(Vector2 origin, float[] lengths, Vector2[] positions, int last)
        {
            positions[0] = origin;
            for (int i = 0; i < last; i++)
            {
                float dx = positions[i + 1].x - positions[i].x;
                float dy = positions[i + 1].y - positions[i].y;
                float lenSq = dx * dx + dy * dy;
                float segLen = lengths[i];
                if (lenSq > 1e-12f)
                {
                    float scale = segLen / MathF.Sqrt(lenSq);
                    positions[i + 1] = new Vector2(positions[i].x + dx * scale, positions[i].y + dy * scale);
                }
                else
                {
                    positions[i + 1] = new Vector2(positions[i].x + segLen, positions[i].y);
                }
            }
        }

        private static void SolveChainBackward(int chainIdx, FABRIKChain2D[] chains)
        {
            if (chainIdx < 0 || chainIdx >= chains.Length)
                return;

            ref FABRIKChain2D chain = ref chains[chainIdx];
            if (chain.positions == null || chain.lengths == null || chain.positions.Length < 2 || chain.lengths.Length < chain.positions.Length - 1)
                return;

            Vector2 effectiveTarget = chain.target;
            if (chain.subChainIndices != null && chain.subChainIndices.Length > 0)
            {
                Vector2 sum = Vector2.zero;
                int validSubs = 0;
                for (int i = 0; i < chain.subChainIndices.Length; i++)
                {
                    int subIdx = chain.subChainIndices[i];
                    if (subIdx > chainIdx && subIdx < chains.Length)
                    {
                        SolveChainBackward(subIdx, chains);
                        sum += chains[subIdx].first;
                        validSubs++;
                    }
                }
                if (validSubs > 0)
                    effectiveTarget = sum / validSubs;
            }

            BackwardPass(effectiveTarget, chain.lengths, chain.positions, chain.positions.Length - 1);
        }

        private static void SolveChainForward(int chainIdx, FABRIKChain2D[] chains)
        {
            if (chainIdx < 0 || chainIdx >= chains.Length)
                return;

            ref FABRIKChain2D chain = ref chains[chainIdx];
            if (chain.positions == null || chain.lengths == null || chain.positions.Length < 2 || chain.lengths.Length < chain.positions.Length - 1)
                return;

            ForwardPass(chain.origin, chain.lengths, chain.positions, chain.positions.Length - 1);

            if (chain.subChainIndices != null && chain.subChainIndices.Length > 0)
            {
                Vector2 endPos = chain.last;
                for (int i = 0; i < chain.subChainIndices.Length; i++)
                {
                    int subIdx = chain.subChainIndices[i];
                    if (subIdx > chainIdx && subIdx < chains.Length)
                    {
                        chains[subIdx].origin = endPos;
                        SolveChainForward(subIdx, chains);
                    }
                }
            }
        }
    }
}
