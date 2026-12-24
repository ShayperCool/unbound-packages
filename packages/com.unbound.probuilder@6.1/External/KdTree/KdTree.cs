using System;
using System.Collections.Generic;

namespace UnityEngine.ProBuilder.KdTree
{
    internal interface ITypeMath<T>
    {
        int Compare(T a, T b);
        bool IsLessOrEqual(T a, T b);
        bool AreEqual(T a, T b);
        bool AreEqual(T[] a, T[] b);
        T MinValue { get; }
        T MaxValue { get; }
        T Zero { get; }
        T NegativeInfinity { get; }
        T PositiveInfinity { get; }
        T Add(T a, T b);
        T Subtract(T a, T b);
        T Multiply(T a, T b);
        T DistanceSquaredBetweenPoints(T[] a, T[] b);
    }

    internal enum AddDuplicateBehavior
    {
        Skip,
        Error,
        Update,
        List
    }

    [Serializable]
    internal class KdTreeNode<TKey, TValue>
    {
        [NonSerialized]
        public TKey[] Point;

        [NonSerialized]
        public TValue Value;

        [NonSerialized]
        public List<TValue> Duplicates;

        internal KdTreeNode<TKey, TValue> LeftChild;
        internal KdTreeNode<TKey, TValue> RightChild;

        public KdTreeNode()
        {
        }

        public KdTreeNode(TKey[] point, TValue value)
        {
            Point = point;
            Value = value;
        }

        public KdTreeNode<TKey, TValue> this[int compare]
        {
            get => compare <= 0 ? LeftChild : RightChild;
            set
            {
                if (compare <= 0) LeftChild = value;
                else RightChild = value;
            }
        }

        public void AddDuplicate(TValue value)
        {
            if (Duplicates == null)
                Duplicates = new List<TValue>();
            Duplicates.Add(value);
        }
    }

    [Serializable]
    internal class KdTree<TKey, TValue>
    {
        private readonly int _dimensions;
        private readonly ITypeMath<TKey> _typeMath;
        private KdTreeNode<TKey, TValue> _root;
        [NonSerialized]
        private List<(KdTreeNode<TKey, TValue> node, int depth)> _searchStack;

        public AddDuplicateBehavior AddDuplicateBehavior { get; set; }
        public int Count { get; private set; }

        public KdTree(int dimensions, ITypeMath<TKey> typeMath, AddDuplicateBehavior addDuplicateBehavior = AddDuplicateBehavior.Skip)
        {
            _dimensions = dimensions;
            _typeMath = typeMath;
            AddDuplicateBehavior = addDuplicateBehavior;
        }

        public bool Add(TKey[] point, TValue value)
        {
            var nodeToAdd = new KdTreeNode<TKey, TValue>(point, value);
            if (_root == null)
            {
                _root = nodeToAdd;
                Count = 1;
                return true;
            }

            int dimension = -1;
            var parent = _root;
            while (true)
            {
                dimension = (dimension + 1) % _dimensions;
                if (_typeMath.AreEqual(point, parent.Point))
                {
                    switch (AddDuplicateBehavior)
                    {
                        case AddDuplicateBehavior.Skip:
                            return false;
                        case AddDuplicateBehavior.Error:
                            throw new ArgumentException("Duplicate point in KdTree.");
                        case AddDuplicateBehavior.Update:
                            parent.Value = value;
                            return true;
                        case AddDuplicateBehavior.List:
                            parent.AddDuplicate(value);
                            Count++;
                            return true;
                    }
                }

                int compare = _typeMath.Compare(point[dimension], parent.Point[dimension]);
                if (parent[compare] == null)
                {
                    parent[compare] = nodeToAdd;
                    Count++;
                    return true;
                }
                parent = parent[compare];
            }
        }

        /// <summary>
        /// Bulk-builds a balanced median-split KD-tree directly from points in O(N log N) time
        /// without sequential unbalanced insertion.
        /// </summary>
        public void BuildFromPoints(IList<(TKey[] point, TValue value)> items)
        {
            Clear();
            if (items == null || items.Count == 0) return;

            var nodes = new List<KdTreeNode<TKey, TValue>>(items.Count);
            for (int i = 0; i < items.Count; i++)
                nodes.Add(new KdTreeNode<TKey, TValue>(items[i].point, items[i].value));

            _root = BuildBalanced(nodes, 0, nodes.Count - 1, 0);
            Count = nodes.Count;
        }

        /// <summary>
        /// Rebuilds the tree as a balanced median-split KD-tree in O(N log N) time using iterative
        /// 3-way QuickSelect (handles planar / all-equal coordinate planes in O(N) per split).
        /// </summary>
        public void Balance()
        {
            if (_root == null) return;

            var nodes = new List<KdTreeNode<TKey, TValue>>(Count);
            var collectStack = new List<KdTreeNode<TKey, TValue>>(64) { _root };
            while (collectStack.Count > 0)
            {
                int last = collectStack.Count - 1;
                var cur = collectStack[last];
                collectStack.RemoveAt(last);
                if (cur.LeftChild != null) collectStack.Add(cur.LeftChild);
                if (cur.RightChild != null) collectStack.Add(cur.RightChild);
                cur.LeftChild = null;
                cur.RightChild = null;
                nodes.Add(cur);
            }

            if (nodes.Count <= 1)
            {
                _root = nodes.Count == 1 ? nodes[0] : null;
                return;
            }

            _root = BuildBalanced(nodes, 0, nodes.Count - 1, 0);
        }

        private KdTreeNode<TKey, TValue> BuildBalanced(List<KdTreeNode<TKey, TValue>> nodes, int lo, int hi, int depth)
        {
            if (lo > hi) return null;
            if (lo == hi) return nodes[lo];

            int dim = depth % _dimensions;
            int mid = lo + ((hi - lo) >> 1);
            QuickSelectMedian(nodes, lo, hi, mid, dim);

            var root = nodes[mid];
            root.LeftChild = BuildBalanced(nodes, lo, mid - 1, depth + 1);
            root.RightChild = BuildBalanced(nodes, mid + 1, hi, depth + 1);
            return root;
        }

        private TKey MedianOfThree(TKey a, TKey b, TKey c)
        {
            if (_typeMath.Compare(a, b) <= 0)
            {
                if (_typeMath.Compare(b, c) <= 0) return b;
                return _typeMath.Compare(a, c) <= 0 ? c : a;
            }
            if (_typeMath.Compare(a, c) <= 0) return a;
            return _typeMath.Compare(b, c) <= 0 ? c : b;
        }

        private void QuickSelectMedian(List<KdTreeNode<TKey, TValue>> nodes, int lo, int hi, int target, int dim)
        {
            while (lo < hi)
            {
                int mid = lo + ((hi - lo) >> 1);
                TKey pivot = MedianOfThree(nodes[lo].Point[dim], nodes[mid].Point[dim], nodes[hi].Point[dim]);

                int lt = lo, i = lo, gt = hi;
                while (i <= gt)
                {
                    int cmp = _typeMath.Compare(nodes[i].Point[dim], pivot);
                    if (cmp < 0)
                    {
                        var tmp = nodes[lt]; nodes[lt] = nodes[i]; nodes[i] = tmp;
                        lt++; i++;
                    }
                    else if (cmp > 0)
                    {
                        var tmp = nodes[i]; nodes[i] = nodes[gt]; nodes[gt] = tmp;
                        gt--;
                    }
                    else
                    {
                        i++;
                    }
                }

                if (target < lt) hi = lt - 1;
                else if (target > gt) lo = gt + 1;
                else return;
            }
        }

        public KdTreeNode<TKey, TValue>[] RadialSearch(TKey[] center, TKey radius, int count)
        {
            if (_root == null || count <= 0)
                return Array.Empty<KdTreeNode<TKey, TValue>>();

            TKey radiusSq = _typeMath.Multiply(radius, radius);
            var candidates = new List<(KdTreeNode<TKey, TValue> node, TKey distSq)>();
            RadialSearchCollectWithDist(center, radiusSq, candidates);

            candidates.Sort((x, y) => _typeMath.Compare(x.distSq, y.distSq));
            int limit = System.Math.Min(count, candidates.Count);
            var arr = new KdTreeNode<TKey, TValue>[limit];
            for (int i = 0; i < limit; i++)
                arr[i] = candidates[i].node;
            return arr;
        }

        public void RadialSearchNonAlloc(TKey[] center, TKey radius, List<KdTreeNode<TKey, TValue>> results)
        {
            results.Clear();
            if (_root == null) return;
            TKey radiusSq = _typeMath.Multiply(radius, radius);
            RadialSearchCollectIterative(center, radiusSq, results);
        }

        private List<(KdTreeNode<TKey, TValue> node, int depth)> GetSearchStack()
        {
            if (_searchStack == null)
                _searchStack = new List<(KdTreeNode<TKey, TValue>, int)>(64);
            else
                _searchStack.Clear();
            return _searchStack;
        }

        private void RadialSearchCollectIterative(TKey[] center, TKey radiusSq, List<KdTreeNode<TKey, TValue>> results)
        {
            var stack = GetSearchStack();
            stack.Add((_root, 0));

            while (stack.Count > 0)
            {
                int last = stack.Count - 1;
                var (node, depth) = stack[last];
                stack.RemoveAt(last);

                int dim = depth % _dimensions;
                TKey distSq = _typeMath.DistanceSquaredBetweenPoints(center, node.Point);
                if (_typeMath.IsLessOrEqual(distSq, radiusSq))
                    results.Add(node);

                TKey diff = _typeMath.Subtract(center[dim], node.Point[dim]);
                TKey diffSq = _typeMath.Multiply(diff, diff);
                int cmp = _typeMath.Compare(center[dim], node.Point[dim]);

                var nearChild = cmp <= 0 ? node.LeftChild : node.RightChild;
                var farChild = cmp <= 0 ? node.RightChild : node.LeftChild;

                if (farChild != null && (_typeMath.IsLessOrEqual(diffSq, radiusSq) || !_typeMath.AreEqual(diffSq, diffSq)))
                    stack.Add((farChild, depth + 1));
                if (nearChild != null)
                    stack.Add((nearChild, depth + 1));
            }
        }

        private void RadialSearchCollectWithDist(TKey[] center, TKey radiusSq, List<(KdTreeNode<TKey, TValue>, TKey)> results)
        {
            var stack = GetSearchStack();
            stack.Add((_root, 0));

            while (stack.Count > 0)
            {
                int last = stack.Count - 1;
                var (node, depth) = stack[last];
                stack.RemoveAt(last);

                int dim = depth % _dimensions;
                TKey distSq = _typeMath.DistanceSquaredBetweenPoints(center, node.Point);
                if (_typeMath.IsLessOrEqual(distSq, radiusSq))
                    results.Add((node, distSq));

                TKey diff = _typeMath.Subtract(center[dim], node.Point[dim]);
                TKey diffSq = _typeMath.Multiply(diff, diff);
                int cmp = _typeMath.Compare(center[dim], node.Point[dim]);

                var nearChild = cmp <= 0 ? node.LeftChild : node.RightChild;
                var farChild = cmp <= 0 ? node.RightChild : node.LeftChild;

                if (farChild != null && (_typeMath.IsLessOrEqual(diffSq, radiusSq) || !_typeMath.AreEqual(diffSq, diffSq)))
                    stack.Add((farChild, depth + 1));
                if (nearChild != null)
                    stack.Add((nearChild, depth + 1));
            }
        }

        public void Clear()
        {
            _root = null;
            Count = 0;
        }
    }
}

namespace UnityEngine.ProBuilder.KdTree.Math
{
    [Serializable]
    internal abstract class TypeMath<T> : ITypeMath<T>
    {
        public abstract int Compare(T a, T b);
        public virtual bool IsLessOrEqual(T a, T b) => Compare(a, b) <= 0;
        public abstract bool AreEqual(T a, T b);

        public virtual bool AreEqual(T[] a, T[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
                if (!AreEqual(a[i], b[i]))
                    return false;
            return true;
        }

        public abstract T MinValue { get; }
        public abstract T MaxValue { get; }
        public abstract T Zero { get; }
        public abstract T NegativeInfinity { get; }
        public abstract T PositiveInfinity { get; }
        public abstract T Add(T a, T b);
        public abstract T Subtract(T a, T b);
        public abstract T Multiply(T a, T b);
        public abstract T DistanceSquaredBetweenPoints(T[] a, T[] b);
    }

    [Serializable]
    internal class FloatMath : TypeMath<float>
    {
        public override int Compare(float a, float b) => a.CompareTo(b);
        public override bool IsLessOrEqual(float a, float b) => a <= b;
        public override bool AreEqual(float a, float b) => a == b;
        public override float MinValue => float.MinValue;
        public override float MaxValue => float.MaxValue;
        public override float Zero => 0f;
        public override float NegativeInfinity => float.NegativeInfinity;
        public override float PositiveInfinity => float.PositiveInfinity;
        public override float Add(float a, float b) => a + b;
        public override float Subtract(float a, float b) => a - b;
        public override float Multiply(float a, float b) => a * b;

        public override float DistanceSquaredBetweenPoints(float[] a, float[] b)
        {
            float sum = 0f;
            int len = a.Length;
            for (int i = 0; i < len; i++)
            {
                float d = a[i] - b[i];
                sum += d * d;
            }
            return sum;
        }
    }

    [Serializable]
    internal class DoubleMath : TypeMath<double>
    {
        public override int Compare(double a, double b) => a.CompareTo(b);
        public override bool IsLessOrEqual(double a, double b) => a <= b;
        public override bool AreEqual(double a, double b) => a == b;
        public override double MinValue => double.MinValue;
        public override double MaxValue => double.MaxValue;
        public override double Zero => 0.0;
        public override double NegativeInfinity => double.NegativeInfinity;
        public override double PositiveInfinity => double.PositiveInfinity;
        public override double Add(double a, double b) => a + b;
        public override double Subtract(double a, double b) => a - b;
        public override double Multiply(double a, double b) => a * b;

        public override double DistanceSquaredBetweenPoints(double[] a, double[] b)
        {
            double sum = 0.0;
            int len = a.Length;
            for (int i = 0; i < len; i++)
            {
                double d = a[i] - b[i];
                sum += d * d;
            }
            return sum;
        }
    }
}
