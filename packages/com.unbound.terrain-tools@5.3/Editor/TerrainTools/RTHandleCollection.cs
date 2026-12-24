using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace UnityEditor.TerrainTools
{
    public class RTHandleCollection : IDisposable
    {
        private sealed class Slot
        {
            public int Hash;
            public string Name;
            public GraphicsFormat Format;
            public RTHandle Handle;
        }

        private readonly Dictionary<int, Slot> m_SlotsByHash = new Dictionary<int, Slot>();
        private readonly Dictionary<string, Slot> m_SlotsByName = new Dictionary<string, Slot>();
        private readonly List<Slot> m_Slots = new List<Slot>();
        private bool m_Disposed;

        public RTHandle this[int hash]
        {
            get => GetRTHandle(hash);
            set
            {
                if (m_SlotsByHash.TryGetValue(hash, out Slot slot))
                {
                    slot.Handle = value;
                }
            }
        }

        public RTHandle this[string name]
        {
            get
            {
                if (name != null && m_SlotsByName.TryGetValue(name, out Slot slot))
                    return slot.Handle;
                return null;
            }
            set
            {
                if (name != null && m_SlotsByName.TryGetValue(name, out Slot slot))
                {
                    slot.Handle = value;
                }
            }
        }

        public void AddRTHandle(int hash, string name, GraphicsFormat format)
        {
            if (m_SlotsByHash.TryGetValue(hash, out Slot existing))
            {
                existing.Format = format;
                if (!string.IsNullOrEmpty(name))
                {
                    existing.Name = name;
                    m_SlotsByName[name] = existing;
                }
                return;
            }

            var slot = new Slot
            {
                Hash = hash,
                Name = name ?? string.Empty,
                Format = format,
                Handle = null,
            };
            m_SlotsByHash[hash] = slot;
            if (!string.IsNullOrEmpty(name))
                m_SlotsByName[name] = slot;
            m_Slots.Add(slot);
        }

        public bool ContainsRTHandle(string name)
        {
            return name != null && m_SlotsByName.ContainsKey(name);
        }

        public RTHandle GetRTHandle(int hash)
        {
            return m_SlotsByHash.TryGetValue(hash, out Slot slot) ? slot.Handle : null;
        }

        public void GatherRTHandles(int width, int height, int depth = 0)
        {
            for (int i = 0; i < m_Slots.Count; i++)
            {
                Slot slot = m_Slots[i];
                if (slot.Handle != null)
                {
                    if (slot.Handle.RT != null &&
                        slot.Handle.RT.width == width &&
                        slot.Handle.RT.height == height &&
                        slot.Handle.RT.depth == depth &&
                        slot.Handle.RT.graphicsFormat == slot.Format)
                    {
                        continue;
                    }
                    RTUtils.Release(slot.Handle);
                    slot.Handle = null;
                }

                slot.Handle = RTUtils.GetTempHandle(width, height, depth, slot.Format).WithName(slot.Name);
            }
        }

        public void ReleaseRTHandles()
        {
            for (int i = 0; i < m_Slots.Count; i++)
            {
                Slot slot = m_Slots[i];
                if (slot.Handle != null)
                {
                    RTUtils.Release(slot.Handle);
                    slot.Handle = null;
                }
            }
        }

        public void OnSceneGUI(float size)
        {
            // Optional scene-view debug preview for gathered render targets.
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        public virtual void Dispose(bool dispose)
        {
            if (m_Disposed)
                return;

            m_Disposed = true;
            if (dispose)
            {
                ReleaseRTHandles();
                m_SlotsByHash.Clear();
                m_SlotsByName.Clear();
                m_Slots.Clear();
            }
        }
    }
}
