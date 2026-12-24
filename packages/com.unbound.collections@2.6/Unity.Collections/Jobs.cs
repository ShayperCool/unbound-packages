using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Jobs.LowLevel.Unsafe;

namespace Unity.Jobs
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Method)]
    public class DOTSCompilerGeneratedAttribute : Attribute
    {
        public DOTSCompilerGeneratedAttribute() { }
    }

    [AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
    public class RegisterGenericJobTypeAttribute : Attribute
    {
        public Type ConcreteType;

        public RegisterGenericJobTypeAttribute(Type type)
        {
            ConcreteType = type;
        }
    }

    public class EarlyInitHelpers
    {
        public delegate void EarlyInitFunction();

        private static readonly object s_Lock = new object();
        private static List<EarlyInitFunction> s_PendingFunctions;

        public EarlyInitHelpers() { }

        public static void AddEarlyInitFunction(EarlyInitFunction func)
        {
            if (func == null) return;
            lock (s_Lock)
            {
                s_PendingFunctions ??= new List<EarlyInitFunction>();
                s_PendingFunctions.Add(func);
            }
        }

        public static void FlushEarlyInits()
        {
            List<EarlyInitFunction> list;
            lock (s_Lock)
            {
                if (s_PendingFunctions == null) return;
                list = s_PendingFunctions;
                s_PendingFunctions = null;
            }
            for (int i = 0; i < list.Count; i++)
                list[i]?.Invoke();
        }

        public static void JobReflectionDataCreationFailed(Exception ex)
        {
            UnityEngine.Debug.LogError($"Failed creating job reflection data: {ex}");
        }
    }

    [JobProducerType(typeof(IJobParallelForBatchExtensions.JobParallelForBatchProducer<>))]
    public interface IJobParallelForBatch
    {
        void Execute(int startIndex, int count);
    }

    public static unsafe class IJobParallelForBatchExtensions
    {
        [StructLayout(LayoutKind.Sequential, Size = 1)]
        internal struct JobParallelForBatchProducer<T> where T : struct, IJobParallelForBatch
        {
            internal delegate void ExecuteJobFunction(ref T jobData, IntPtr additionalPtr, IntPtr bufferRangePatchData, ref JobRanges ranges, int jobIndex);

            internal static IntPtr s_ReflectionData;

            internal static IntPtr Initialize()
            {
                if (s_ReflectionData == IntPtr.Zero)
                    s_ReflectionData = JobsUtility.CreateJobReflectionData(typeof(T), (ExecuteJobFunction)Execute);
                return s_ReflectionData;
            }

            public static void Execute(ref T jobData, IntPtr additionalPtr, IntPtr bufferRangePatchData, ref JobRanges ranges, int jobIndex)
            {
                while (JobsUtility.GetWorkStealingRange(ref ranges, jobIndex, out int begin, out int end))
                {
                    JobsUtility.PatchBufferMinMaxRanges(bufferRangePatchData, UnsafeUtility.AddressOf(ref jobData), begin, end - begin);
                    jobData.Execute(begin, end - begin);
                }
            }
        }

        public static void EarlyJobInit<T>() where T : struct, IJobParallelForBatch
            => JobParallelForBatchProducer<T>.Initialize();

        private static IntPtr GetReflectionData<T>() where T : struct, IJobParallelForBatch
            => JobParallelForBatchProducer<T>.Initialize();

        public static JobHandle Schedule<T>(this T jobData, int arrayLength, int indicesPerJobCount, JobHandle dependsOn = default) where T : struct, IJobParallelForBatch
            => ScheduleBatch(jobData, arrayLength, indicesPerJobCount, dependsOn);

        public static JobHandle ScheduleByRef<T>(this ref T jobData, int arrayLength, int indicesPerJobCount, JobHandle dependsOn = default) where T : struct, IJobParallelForBatch
            => ScheduleBatchByRef(ref jobData, arrayLength, indicesPerJobCount, dependsOn);

        public static JobHandle ScheduleParallel<T>(this T jobData, int arrayLength, int indicesPerJobCount, JobHandle dependsOn = default) where T : struct, IJobParallelForBatch
            => ScheduleBatch(jobData, arrayLength, indicesPerJobCount, dependsOn);

        public static JobHandle ScheduleParallelByRef<T>(this ref T jobData, int arrayLength, int indicesPerJobCount, JobHandle dependsOn = default) where T : struct, IJobParallelForBatch
            => ScheduleBatchByRef(ref jobData, arrayLength, indicesPerJobCount, dependsOn);

        public static JobHandle ScheduleBatch<T>(this T jobData, int arrayLength, int indicesPerJobCount, JobHandle dependsOn = default) where T : struct, IJobParallelForBatch
            => ScheduleBatchByRef(ref jobData, arrayLength, indicesPerJobCount, dependsOn);

        public static JobHandle ScheduleBatchByRef<T>(this ref T jobData, int arrayLength, int indicesPerJobCount, JobHandle dependsOn = default) where T : struct, IJobParallelForBatch
        {
            var parameters = new JobsUtility.JobScheduleParameters(UnsafeUtility.AddressOf(ref jobData), GetReflectionData<T>(), dependsOn, ScheduleMode.Parallel);
            return JobsUtility.ScheduleParallelFor(ref parameters, arrayLength, indicesPerJobCount);
        }

        public static void Run<T>(this T jobData, int arrayLength, int indicesPerJobCount) where T : struct, IJobParallelForBatch
            => RunByRef(ref jobData, arrayLength, indicesPerJobCount);

        public static void RunByRef<T>(this ref T jobData, int arrayLength, int indicesPerJobCount) where T : struct, IJobParallelForBatch
        {
            var parameters = new JobsUtility.JobScheduleParameters(UnsafeUtility.AddressOf(ref jobData), GetReflectionData<T>(), default, ScheduleMode.Run);
            JobsUtility.ScheduleParallelFor(ref parameters, arrayLength, arrayLength);
        }

        public static void RunBatch<T>(this T jobData, int arrayLength) where T : struct, IJobParallelForBatch
            => RunByRef(ref jobData, arrayLength, arrayLength);

        public static void RunBatchByRef<T>(this ref T jobData, int arrayLength) where T : struct, IJobParallelForBatch
            => RunByRef(ref jobData, arrayLength, arrayLength);
    }

    [JobProducerType(typeof(IJobParallelForDeferExtensions.JobParallelForDeferProducer<>))]
    public interface IJobParallelForDefer
    {
        void Execute(int index);
    }

    public static unsafe class IJobParallelForDeferExtensions
    {
        [StructLayout(LayoutKind.Sequential, Size = 1)]
        internal struct JobParallelForDeferProducer<T> where T : struct, IJobParallelForDefer
        {
            internal delegate void ExecuteJobFunction(ref T jobData, IntPtr additionalPtr, IntPtr bufferRangePatchData, ref JobRanges ranges, int jobIndex);

            internal static IntPtr s_ReflectionData;

            internal static IntPtr Initialize()
            {
                if (s_ReflectionData == IntPtr.Zero)
                    s_ReflectionData = JobsUtility.CreateJobReflectionData(typeof(T), (ExecuteJobFunction)Execute);
                return s_ReflectionData;
            }

            public static void Execute(ref T jobData, IntPtr additionalPtr, IntPtr bufferRangePatchData, ref JobRanges ranges, int jobIndex)
            {
                while (JobsUtility.GetWorkStealingRange(ref ranges, jobIndex, out int begin, out int end))
                {
                    JobsUtility.PatchBufferMinMaxRanges(bufferRangePatchData, UnsafeUtility.AddressOf(ref jobData), begin, end - begin);
                    for (int i = begin; i < end; i++)
                        jobData.Execute(i);
                }
            }
        }

        public static void EarlyJobInit<T>() where T : struct, IJobParallelForDefer
            => JobParallelForDeferProducer<T>.Initialize();

        private static IntPtr GetReflectionData<T>() where T : struct, IJobParallelForDefer
            => JobParallelForDeferProducer<T>.Initialize();

        public static JobHandle Schedule<T, U>(this T jobData, NativeList<U> list, int innerloopBatchCount, JobHandle dependsOn = default)
            where T : struct, IJobParallelForDefer
            where U : unmanaged
            => ScheduleByRef(ref jobData, list, innerloopBatchCount, dependsOn);

        public static JobHandle ScheduleByRef<T, U>(this ref T jobData, NativeList<U> list, int innerloopBatchCount, JobHandle dependsOn = default)
            where T : struct, IJobParallelForDefer
            where U : unmanaged
        {
            var parameters = new JobsUtility.JobScheduleParameters(UnsafeUtility.AddressOf(ref jobData), GetReflectionData<T>(), dependsOn, ScheduleMode.Parallel);
            void* listData = NativeListUnsafeUtility.GetInternalListDataPtrUnchecked(ref list);
#if ENABLE_UNITY_COLLECTIONS_CHECKS
            void* safetyPtr = UnsafeUtility.AddressOf(ref list.m_Safety);
#else
            void* safetyPtr = null;
#endif
            return JobsUtility.ScheduleParallelForDeferArraySize(ref parameters, innerloopBatchCount, listData, safetyPtr);
        }

        public static JobHandle Schedule<T>(this T jobData, int* forEachCount, int innerloopBatchCount, JobHandle dependsOn = default)
            where T : struct, IJobParallelForDefer
            => ScheduleByRef(ref jobData, forEachCount, innerloopBatchCount, dependsOn);

        public static JobHandle ScheduleByRef<T>(this ref T jobData, int* forEachCount, int innerloopBatchCount, JobHandle dependsOn = default)
            where T : struct, IJobParallelForDefer
        {
            var parameters = new JobsUtility.JobScheduleParameters(UnsafeUtility.AddressOf(ref jobData), GetReflectionData<T>(), dependsOn, ScheduleMode.Parallel);
            // Offset back by IntPtr.Size so JobSystem's *(int*)((byte*)listData + IntPtr.Size) reads *forEachCount
            void* fakeList = (byte*)forEachCount - IntPtr.Size;
            return JobsUtility.ScheduleParallelForDeferArraySize(ref parameters, innerloopBatchCount, fakeList, null);
        }
    }

    [JobProducerType(typeof(IJobFilterExtensions.JobFilterProducer<>))]
    public interface IJobFilter
    {
        bool Execute(int index);
    }

    [Obsolete("Use IJobFilter instead.", false)]
    public interface IJobParallelForFilter
    {
        bool Execute(int index);
    }

    public static unsafe class IJobFilterExtensions
    {
        internal struct JobFilterProducer<T> where T : struct, IJobFilter
        {
            internal struct JobWrapper
            {
                [NativeDisableParallelForRestriction]
                public NativeList<int> outputIndices;
                public int appendCount;
                public T JobData;
            }

            internal delegate void ExecuteJobFunction(ref JobWrapper jobWrapper, IntPtr additionalPtr, IntPtr bufferRangePatchData, ref JobRanges ranges, int jobIndex);

            internal static IntPtr s_ReflectionData;

            internal static IntPtr Initialize()
            {
                if (s_ReflectionData == IntPtr.Zero)
                    s_ReflectionData = JobsUtility.CreateJobReflectionData(typeof(JobWrapper), typeof(T), (ExecuteJobFunction)Execute);
                return s_ReflectionData;
            }

            public static void Execute(ref JobWrapper jobWrapper, IntPtr additionalPtr, IntPtr bufferRangePatchData, ref JobRanges ranges, int jobIndex)
            {
                if (jobWrapper.appendCount == -1)
                {
                    int writeIdx = 0;
                    int len = jobWrapper.outputIndices.Length;
                    for (int i = 0; i < len; i++)
                    {
                        int idx = jobWrapper.outputIndices[i];
                        if (jobWrapper.JobData.Execute(idx))
                            jobWrapper.outputIndices[writeIdx++] = idx;
                    }
                    jobWrapper.outputIndices.ResizeUninitialized(writeIdx);
                }
                else
                {
                    int count = jobWrapper.appendCount;
                    for (int i = 0; i < count; i++)
                    {
                        if (jobWrapper.JobData.Execute(i))
                            jobWrapper.outputIndices.Add(in i);
                    }
                }
            }
        }

        public static void EarlyJobInit<T>() where T : struct, IJobFilter
            => JobFilterProducer<T>.Initialize();

        private static IntPtr GetReflectionData<T>() where T : struct, IJobFilter
            => JobFilterProducer<T>.Initialize();

        public static JobHandle ScheduleAppend<T>(this T jobData, NativeList<int> indices, int arrayLength, JobHandle dependsOn = default) where T : struct, IJobFilter
            => ScheduleAppendByRef(ref jobData, indices, arrayLength, dependsOn);

        public static JobHandle ScheduleAppendByRef<T>(this ref T jobData, NativeList<int> indices, int arrayLength, JobHandle dependsOn = default) where T : struct, IJobFilter
        {
            var wrapper = new JobFilterProducer<T>.JobWrapper { outputIndices = indices, appendCount = arrayLength, JobData = jobData };
            var parameters = new JobsUtility.JobScheduleParameters(UnsafeUtility.AddressOf(ref wrapper), GetReflectionData<T>(), dependsOn, ScheduleMode.Single);
            return JobsUtility.Schedule(ref parameters);
        }

        public static JobHandle ScheduleFilter<T>(this T jobData, NativeList<int> indices, JobHandle dependsOn = default) where T : struct, IJobFilter
            => ScheduleFilterByRef(ref jobData, indices, dependsOn);

        public static JobHandle ScheduleFilterByRef<T>(this ref T jobData, NativeList<int> indices, JobHandle dependsOn = default) where T : struct, IJobFilter
        {
            var wrapper = new JobFilterProducer<T>.JobWrapper { outputIndices = indices, appendCount = -1, JobData = jobData };
            var parameters = new JobsUtility.JobScheduleParameters(UnsafeUtility.AddressOf(ref wrapper), GetReflectionData<T>(), dependsOn, ScheduleMode.Single);
            return JobsUtility.Schedule(ref parameters);
        }

        public static void RunAppend<T>(this T jobData, NativeList<int> indices, int arrayLength) where T : struct, IJobFilter
            => RunAppendByRef(ref jobData, indices, arrayLength);

        public static void RunAppendByRef<T>(this ref T jobData, NativeList<int> indices, int arrayLength) where T : struct, IJobFilter
        {
            var wrapper = new JobFilterProducer<T>.JobWrapper { outputIndices = indices, appendCount = arrayLength, JobData = jobData };
            var parameters = new JobsUtility.JobScheduleParameters(UnsafeUtility.AddressOf(ref wrapper), GetReflectionData<T>(), default, ScheduleMode.Run);
            JobsUtility.Schedule(ref parameters);
            jobData = wrapper.JobData;
        }

        public static void RunFilter<T>(this T jobData, NativeList<int> indices) where T : struct, IJobFilter
            => RunFilterByRef(ref jobData, indices);

        public static void RunFilterByRef<T>(this ref T jobData, NativeList<int> indices) where T : struct, IJobFilter
        {
            var wrapper = new JobFilterProducer<T>.JobWrapper { outputIndices = indices, appendCount = -1, JobData = jobData };
            var parameters = new JobsUtility.JobScheduleParameters(UnsafeUtility.AddressOf(ref wrapper), GetReflectionData<T>(), default, ScheduleMode.Run);
            JobsUtility.Schedule(ref parameters);
            jobData = wrapper.JobData;
        }
    }

    public static class JobParallelIndexListExtensions
    {
        public static JobHandle ScheduleAppend<T>(this T jobData, NativeList<int> indices, int arrayLength, int innerloopBatchCount, JobHandle dependsOn = default) where T : struct, IJobFilter
            => IJobFilterExtensions.ScheduleAppend(jobData, indices, arrayLength, dependsOn);

        public static JobHandle ScheduleFilter<T>(this T jobData, NativeList<int> indices, int innerloopBatchCount, JobHandle dependsOn = default) where T : struct, IJobFilter
            => IJobFilterExtensions.ScheduleFilter(jobData, indices, dependsOn);
    }
}
