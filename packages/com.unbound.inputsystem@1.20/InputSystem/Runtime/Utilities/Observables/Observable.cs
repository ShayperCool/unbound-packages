// Clean-room Unbound Input System implementation.
#pragma warning disable CS0108, CS0114, CS0169, CS0414, CS0618, CS0649, CS0660, CS0661, CS1591
using System;
using System.Collections.Generic;
using UnityEngine.InputSystem.LowLevel;

namespace UnityEngine.InputSystem.Utilities
{
    public static unsafe partial class Observable
    {
        private sealed class ActionObserver<TValue> : IObserver<TValue>
        {
            private readonly Action<TValue> m_Action;
            public ActionObserver(Action<TValue> action) => m_Action = action;
            public void OnCompleted() { }
            public void OnError(Exception error) { }
            public void OnNext(TValue value) => m_Action?.Invoke(value);
        }

        private sealed class CallOnceObserver<TValue> : IObserver<TValue>, IDisposable
        {
            private Action<TValue> m_Action;
            internal IDisposable m_Subscription;
            private bool m_Fired;

            public CallOnceObserver(Action<TValue> action) => m_Action = action;
            public void OnCompleted() => Dispose();
            public void OnError(Exception error) => Dispose();

            public void OnNext(TValue value)
            {
                if (m_Fired) return;
                m_Fired = true;
                var act = m_Action;
                Dispose();
                act?.Invoke(value);
            }

            public void Dispose()
            {
                m_Action = null;
                var sub = m_Subscription;
                m_Subscription = null;
                sub?.Dispose();
            }
        }

        private sealed class WhereObservable<TValue> : IObservable<TValue>
        {
            private readonly IObservable<TValue> m_Source;
            private readonly Func<TValue, bool> m_Predicate;
            public WhereObservable(IObservable<TValue> source, Func<TValue, bool> predicate) { m_Source = source; m_Predicate = predicate; }
            public IDisposable Subscribe(IObserver<TValue> observer) => m_Source.Subscribe(new Impl(observer, m_Predicate));
            private sealed class Impl : IObserver<TValue>
            {
                private readonly IObserver<TValue> m_Dest;
                private readonly Func<TValue, bool> m_Pred;
                public Impl(IObserver<TValue> dest, Func<TValue, bool> pred) { m_Dest = dest; m_Pred = pred; }
                public void OnCompleted() => m_Dest.OnCompleted();
                public void OnError(Exception error) => m_Dest.OnError(error);
                public void OnNext(TValue value) { if (m_Pred(value)) m_Dest.OnNext(value); }
            }
        }

        private sealed class SelectObservable<TSource, TResult> : IObservable<TResult>
        {
            private readonly IObservable<TSource> m_Source;
            private readonly Func<TSource, TResult> m_Selector;
            public SelectObservable(IObservable<TSource> source, Func<TSource, TResult> selector) { m_Source = source; m_Selector = selector; }
            public IDisposable Subscribe(IObserver<TResult> observer) => m_Source.Subscribe(new Impl(observer, m_Selector));
            private sealed class Impl : IObserver<TSource>
            {
                private readonly IObserver<TResult> m_Dest;
                private readonly Func<TSource, TResult> m_Sel;
                public Impl(IObserver<TResult> dest, Func<TSource, TResult> sel) { m_Dest = dest; m_Sel = sel; }
                public void OnCompleted() => m_Dest.OnCompleted();
                public void OnError(Exception error) => m_Dest.OnError(error);
                public void OnNext(TSource value) => m_Dest.OnNext(m_Sel(value));
            }
        }

        private sealed class SelectManyObservable<TSource, TResult> : IObservable<TResult>
        {
            private readonly IObservable<TSource> m_Source;
            private readonly Func<TSource, IEnumerable<TResult>> m_Selector;
            public SelectManyObservable(IObservable<TSource> source, Func<TSource, IEnumerable<TResult>> selector) { m_Source = source; m_Selector = selector; }
            public IDisposable Subscribe(IObserver<TResult> observer) => m_Source.Subscribe(new Impl(observer, m_Selector));
            private sealed class Impl : IObserver<TSource>
            {
                private readonly IObserver<TResult> m_Dest;
                private readonly Func<TSource, IEnumerable<TResult>> m_Sel;
                public Impl(IObserver<TResult> dest, Func<TSource, IEnumerable<TResult>> sel) { m_Dest = dest; m_Sel = sel; }
                public void OnCompleted() => m_Dest.OnCompleted();
                public void OnError(Exception error) => m_Dest.OnError(error);
                public void OnNext(TSource value)
                {
                    var seq = m_Sel(value);
                    if (seq == null) return;
                    foreach (var item in seq)
                        m_Dest.OnNext(item);
                }
            }
        }

        private sealed class TakeObservable<TValue> : IObservable<TValue>
        {
            private readonly IObservable<TValue> m_Source;
            private readonly int m_Count;
            public TakeObservable(IObservable<TValue> source, int count) { m_Source = source; m_Count = count; }
            public IDisposable Subscribe(IObserver<TValue> observer)
            {
                var impl = new Impl(observer, m_Count);
                impl.m_Sub = m_Source.Subscribe(impl);
                if (m_Count <= 0)
                {
                    impl.m_Sub?.Dispose();
                    observer.OnCompleted();
                }
                return impl;
            }
            private sealed class Impl : IObserver<TValue>, IDisposable
            {
                private readonly IObserver<TValue> m_Dest;
                private int m_Remaining;
                internal IDisposable m_Sub;
                public Impl(IObserver<TValue> dest, int count) { m_Dest = dest; m_Remaining = count; }
                public void OnCompleted() => m_Dest.OnCompleted();
                public void OnError(Exception error) => m_Dest.OnError(error);
                public void OnNext(TValue value)
                {
                    if (m_Remaining <= 0) return;
                    m_Remaining--;
                    m_Dest.OnNext(value);
                    if (m_Remaining == 0)
                    {
                        m_Dest.OnCompleted();
                        Dispose();
                    }
                }
                public void Dispose()
                {
                    var s = m_Sub;
                    m_Sub = null;
                    s?.Dispose();
                }
            }
        }

        public static IDisposable CallOnce<TValue>(this IObservable<TValue> source, Action<TValue> action)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (action == null) throw new ArgumentNullException(nameof(action));
            var obs = new CallOnceObserver<TValue>(action);
            obs.m_Subscription = source.Subscribe(obs);
            return obs;
        }

        public static IDisposable Call<TValue>(this IObservable<TValue> source, Action<TValue> action)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (action == null) throw new ArgumentNullException(nameof(action));
            return source.Subscribe(new ActionObserver<TValue>(action));
        }

        public static IObservable<InputEventPtr> ForDevice(this IObservable<InputEventPtr> source, InputDevice device)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (device == null) throw new ArgumentNullException(nameof(device));
            int id = device.deviceId;
            return source.Where(ev => ev.valid && ev.deviceId == id);
        }

        public static IObservable<InputEventPtr> ForDevice<TDevice>(this IObservable<InputEventPtr> source)
            where TDevice : InputDevice
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            return source.Where(ev => ev.valid && InputSystem.GetDeviceById(ev.deviceId) is TDevice);
        }

        public static IObservable<TResult> SelectMany<TSource, TResult>(this IObservable<TSource> source, Func<TSource, IEnumerable<TResult>> filter)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (filter == null) throw new ArgumentNullException(nameof(filter));
            return new SelectManyObservable<TSource, TResult>(source, filter);
        }

        public static IObservable<TResult> Select<TSource, TResult>(this IObservable<TSource> source, Func<TSource, TResult> filter)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (filter == null) throw new ArgumentNullException(nameof(filter));
            return new SelectObservable<TSource, TResult>(source, filter);
        }

        public static IObservable<TValue> Take<TValue>(this IObservable<TValue> source, int count)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            return new TakeObservable<TValue>(source, count);
        }

        public static IObservable<TValue> Where<TValue>(this IObservable<TValue> source, Func<TValue, bool> predicate)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (predicate == null) throw new ArgumentNullException(nameof(predicate));
            return new WhereObservable<TValue>(source, predicate);
        }
    }
}
