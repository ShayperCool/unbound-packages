using System;
using System.Collections;
using System.Collections.Generic;

namespace UnityEngine.Splines
{
    [Serializable]
    public sealed class KnotLinkCollection
    {
        [Serializable]
        private sealed class KnotLink : IReadOnlyList<SplineKnotIndex>
        {
            public SplineKnotIndex[] Knots;

            public int Count => Knots != null ? Knots.Length : 0;
            public SplineKnotIndex this[int index] => Knots[index];

            public IEnumerator<SplineKnotIndex> GetEnumerator()
            {
                if (Knots == null)
                    yield break;
                for (int i = 0; i < Knots.Length; i++)
                    yield return Knots[i];
            }

            IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
        }

        [SerializeField]
        private KnotLink[] m_KnotsLink = Array.Empty<KnotLink>();

        public int Count => m_KnotsLink != null ? m_KnotsLink.Length : 0;

        public KnotLinkCollection()
        {
            m_KnotsLink = Array.Empty<KnotLink>();
        }

        private KnotLink GetKnotLinksInternal(SplineKnotIndex index)
        {
            if (m_KnotsLink == null)
                return null;
            for (int i = 0; i < m_KnotsLink.Length; i++)
            {
                var link = m_KnotsLink[i];
                if (link?.Knots == null)
                    continue;
                for (int j = 0; j < link.Knots.Length; j++)
                {
                    if (link.Knots[j] == index)
                        return link;
                }
            }
            return null;
        }

        public bool TryGetKnotLinks(SplineKnotIndex knotIndex, out IReadOnlyList<SplineKnotIndex> linkedKnots)
        {
            var link = GetKnotLinksInternal(knotIndex);
            linkedKnots = link;
            return link != null;
        }

        public IReadOnlyList<SplineKnotIndex> GetKnotLinks(SplineKnotIndex knotIndex)
        {
            if (TryGetKnotLinks(knotIndex, out var links))
                return links;
            return new[] { knotIndex };
        }

        public void Clear()
        {
            m_KnotsLink = Array.Empty<KnotLink>();
        }

        public void Link(SplineKnotIndex knotA, SplineKnotIndex knotB)
        {
            if (knotA == knotB)
                return;

            if (m_KnotsLink == null)
                m_KnotsLink = Array.Empty<KnotLink>();

            var linkA = GetKnotLinksInternal(knotA);
            var linkB = GetKnotLinksInternal(knotB);

            if (linkA != null && ReferenceEquals(linkA, linkB))
                return;

            if (linkA != null && linkB != null)
            {
                var merged = new SplineKnotIndex[linkA.Knots.Length + linkB.Knots.Length];
                Array.Copy(linkA.Knots, 0, merged, 0, linkA.Knots.Length);
                Array.Copy(linkB.Knots, 0, merged, linkA.Knots.Length, linkB.Knots.Length);
                linkA.Knots = merged;
                ArrayUtility.Remove(ref m_KnotsLink, linkB);
            }
            else if (linkA != null)
            {
                ArrayUtility.Add(ref linkA.Knots, knotB);
            }
            else if (linkB != null)
            {
                ArrayUtility.Add(ref linkB.Knots, knotA);
            }
            else
            {
                ArrayUtility.Add(ref m_KnotsLink, new KnotLink { Knots = new[] { knotA, knotB } });
            }
        }

        public void Unlink(SplineKnotIndex knot)
        {
            var link = GetKnotLinksInternal(knot);
            if (link == null)
                return;

            ArrayUtility.Remove(ref link.Knots, knot);
            if (link.Knots.Length <= 1)
                ArrayUtility.Remove(ref m_KnotsLink, link);
        }

        public void SplineRemoved(int splineIndex)
        {
            if (m_KnotsLink == null || m_KnotsLink.Length == 0)
                return;

            for (int i = m_KnotsLink.Length - 1; i >= 0; i--)
            {
                var link = m_KnotsLink[i];
                if (link?.Knots == null)
                {
                    ArrayUtility.RemoveAt(ref m_KnotsLink, i);
                    continue;
                }

                for (int j = link.Knots.Length - 1; j >= 0; j--)
                {
                    if (link.Knots[j].Spline == splineIndex)
                        ArrayUtility.RemoveAt(ref link.Knots, j);
                    else if (link.Knots[j].Spline > splineIndex)
                        link.Knots[j] = new SplineKnotIndex(link.Knots[j].Spline - 1, link.Knots[j].Knot);
                }

                if (link.Knots.Length <= 1)
                    ArrayUtility.RemoveAt(ref m_KnotsLink, i);
            }
        }

        public void SplineIndexChanged(int previousIndex, int newIndex)
        {
            if (previousIndex == newIndex || m_KnotsLink == null)
                return;

            for (int i = 0; i < m_KnotsLink.Length; i++)
            {
                var link = m_KnotsLink[i];
                if (link?.Knots == null)
                    continue;

                for (int j = 0; j < link.Knots.Length; j++)
                {
                    int s = link.Knots[j].Spline;
                    if (s == previousIndex)
                        link.Knots[j] = new SplineKnotIndex(newIndex, link.Knots[j].Knot);
                    else if (previousIndex < newIndex && s > previousIndex && s <= newIndex)
                        link.Knots[j] = new SplineKnotIndex(s - 1, link.Knots[j].Knot);
                    else if (previousIndex > newIndex && s >= newIndex && s < previousIndex)
                        link.Knots[j] = new SplineKnotIndex(s + 1, link.Knots[j].Knot);
                }
            }
        }

        public void KnotIndexChanged(int splineIndex, int previousKnotIndex, int newKnotIndex)
        {
            KnotIndexChanged(new SplineKnotIndex(splineIndex, previousKnotIndex), new SplineKnotIndex(splineIndex, newKnotIndex));
        }

        public void KnotIndexChanged(SplineKnotIndex previousIndex, SplineKnotIndex newIndex)
        {
            if (previousIndex == newIndex || m_KnotsLink == null)
                return;

            for (int i = 0; i < m_KnotsLink.Length; i++)
            {
                var link = m_KnotsLink[i];
                if (link?.Knots == null)
                    continue;

                for (int j = 0; j < link.Knots.Length; j++)
                {
                    if (link.Knots[j] == previousIndex)
                        link.Knots[j] = newIndex;
                }
            }
        }

        public void ShiftKnotIndices(SplineKnotIndex index, int offset)
        {
            if (offset == 0 || m_KnotsLink == null)
                return;

            for (int i = 0; i < m_KnotsLink.Length; i++)
            {
                var link = m_KnotsLink[i];
                if (link?.Knots == null)
                    continue;

                for (int j = 0; j < link.Knots.Length; j++)
                {
                    var cur = link.Knots[j];
                    if (cur.Spline == index.Spline && cur.Knot >= index.Knot)
                        link.Knots[j] = new SplineKnotIndex(cur.Spline, cur.Knot + offset);
                }
            }
        }

        public void KnotRemoved(int splineIndex, int knotIndex)
        {
            KnotRemoved(new SplineKnotIndex(splineIndex, knotIndex));
        }

        public void KnotRemoved(SplineKnotIndex index)
        {
            Unlink(index);
            ShiftKnotIndices(new SplineKnotIndex(index.Spline, index.Knot + 1), -1);
        }

        public void KnotInserted(int splineIndex, int knotIndex)
        {
            KnotInserted(new SplineKnotIndex(splineIndex, knotIndex));
        }

        public void KnotInserted(SplineKnotIndex index)
        {
            ShiftKnotIndices(index, 1);
        }
    }
}
