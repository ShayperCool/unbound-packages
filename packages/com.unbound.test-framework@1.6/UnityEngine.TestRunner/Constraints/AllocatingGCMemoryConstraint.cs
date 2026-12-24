// MIT License - Copyright (c) 2026 Unbound Contributors

using System;
using NUnit.Framework;
using NUnit.Framework.Constraints;

namespace UnityEngine.TestTools.Constraints
{
    public class AllocatingGCMemoryConstraint : Constraint
    {
        public override string Description => "allocates GC memory";

        public AllocatingGCMemoryConstraint()
        {
        }

        public override ConstraintResult ApplyTo(object obj)
        {
            if (obj is TestDelegate testDelegate)
            {
                long allocated = Measure(testDelegate);
                return new AllocatingGCMemoryResult(this, allocated, allocated > 0L);
            }

            string actualTypeName = obj != null ? obj.GetType().FullName : "null";
            throw new ArgumentException("The actual value must be a TestDelegate but was " + actualTypeName);
        }

        public override ConstraintResult ApplyTo<TActual>(ActualValueDelegate<TActual> del)
        {
            if (del == null)
                throw new ArgumentNullException(nameof(del));

            long before = GC.GetAllocatedBytesForCurrentThread();
            del();
            long after = GC.GetAllocatedBytesForCurrentThread();
            long allocated = after - before;
            return new AllocatingGCMemoryResult(this, allocated, allocated > 0L);
        }

        private static long Measure(TestDelegate del)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            del();
            long after = GC.GetAllocatedBytesForCurrentThread();
            return after - before;
        }

        private sealed class AllocatingGCMemoryResult : ConstraintResult
        {
            private readonly long m_AllocatedBytes;

            public AllocatingGCMemoryResult(IConstraint constraint, long allocatedBytes, bool isSuccess)
                : base(constraint, allocatedBytes, isSuccess)
            {
                m_AllocatedBytes = allocatedBytes;
            }

            public override void WriteMessageTo(MessageWriter writer)
            {
                if (m_AllocatedBytes == 0L)
                {
                    writer.WriteMessageLine("The provided delegate did not allocate any GC memory.");
                }
                else
                {
                    writer.WriteMessageLine("The provided delegate allocated {0} bytes of GC memory.", m_AllocatedBytes);
                }
            }
        }
    }
}
