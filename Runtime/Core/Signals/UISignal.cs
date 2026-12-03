using System;
using System.Collections.Generic;
using UnityEngine.Pool;

namespace EgorLin.UIWidgets.Core
{
    public sealed class UISignal
    {
        private readonly struct Entry
        {
            public readonly uint Id;
            public readonly object State;
            public readonly Action DirectCallback;
            public readonly Action<object> StateCallback;

            public Entry(uint id, Action callback)
            {
                Id = id;
                State = null;
                DirectCallback = callback;
                StateCallback = null;
            }

            public Entry(uint id, object state, Action<object> callback)
            {
                Id = id;
                State = state;
                DirectCallback = null;
                StateCallback = callback;
            }

            public void Invoke()
            {
                if (DirectCallback != null)
                {
                    DirectCallback.Invoke();
                }
                else
                {
                    StateCallback?.Invoke(State);
                }
            }
        }

        private sealed class StateAdapter<TState>
        {
            public TState State;
            public Action<TState> Callback;

            public static readonly Action<object> InvokeAdapter = static raw =>
            {
                var adapter = (StateAdapter<TState>)raw;
                adapter.Callback.Invoke(adapter.State);
            };
        }

        private sealed class Subscription : IDisposable
        {
            private UISignal _signal;
            private uint _id;

            public Subscription(UISignal signal, uint id)
            {
                _signal = signal;
                _id = id;
            }

            public void Dispose()
            {
                var signal = _signal;
                if (signal == null)
                {
                    return;
                }

                _signal = null;
                signal.Unsubscribe(_id);
                _id = 0;
            }
        }

        private readonly List<Entry> _entries = new List<Entry>();
        private uint _nextId = 1;

        public int Count => _entries.Count;

        public IDisposable Subscribe(Action callback)
        {
            if (callback == null)
            {
                throw new ArgumentNullException(nameof(callback));
            }

            var id = _nextId++;
            _entries.Add(new Entry(id, callback));
            return new Subscription(this, id);
        }

        public IDisposable Subscribe<TState>(TState state, Action<TState> callback)
        {
            if (callback == null)
            {
                throw new ArgumentNullException(nameof(callback));
            }

            var id = _nextId++;
            var adapter = new StateAdapter<TState>
            {
                State = state,
                Callback = callback
            };
            _entries.Add(new Entry(id, adapter, StateAdapter<TState>.InvokeAdapter));
            return new Subscription(this, id);
        }

        public void Invoke()
        {
            if (_entries.Count == 0)
            {
                return;
            }

            var snapshot = ListPool<Entry>.Get();
            try
            {
                for (var i = 0; i < _entries.Count; i++)
                {
                    snapshot.Add(_entries[i]);
                }

                for (var i = 0; i < snapshot.Count; i++)
                {
                    var entry = snapshot[i];
                    if (ContainsId(entry.Id))
                    {
                        entry.Invoke();
                    }
                }
            }
            finally
            {
                ListPool<Entry>.Release(snapshot);
            }
        }

        public void Clear()
        {
            _entries.Clear();
        }

        private bool ContainsId(uint id)
        {
            for (var i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].Id == id)
                {
                    return true;
                }
            }

            return false;
        }

        private void Unsubscribe(uint id)
        {
            for (var i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].Id == id)
                {
                    _entries.RemoveAt(i);
                    return;
                }
            }
        }
    }

    public sealed class UISignal<T>
    {
        private readonly struct Entry
        {
            public readonly uint Id;
            public readonly object State;
            public readonly Action<T> DirectCallback;
            public readonly Action<object, T> StateCallback;

            public Entry(uint id, Action<T> callback)
            {
                Id = id;
                State = null;
                DirectCallback = callback;
                StateCallback = null;
            }

            public Entry(uint id, object state, Action<object, T> callback)
            {
                Id = id;
                State = state;
                DirectCallback = null;
                StateCallback = callback;
            }

            public void Invoke(T arg)
            {
                if (DirectCallback != null)
                {
                    DirectCallback.Invoke(arg);
                }
                else
                {
                    StateCallback?.Invoke(State, arg);
                }
            }
        }

        private sealed class StateAdapter<TState>
        {
            public TState State;
            public Action<TState, T> Callback;

            public static readonly Action<object, T> InvokeAdapter = static (raw, arg) =>
            {
                var adapter = (StateAdapter<TState>)raw;
                adapter.Callback.Invoke(adapter.State, arg);
            };
        }

        private sealed class Subscription : IDisposable
        {
            private UISignal<T> _signal;
            private uint _id;

            public Subscription(UISignal<T> signal, uint id)
            {
                _signal = signal;
                _id = id;
            }

            public void Dispose()
            {
                var signal = _signal;
                if (signal == null)
                {
                    return;
                }

                _signal = null;
                signal.Unsubscribe(_id);
                _id = 0;
            }
        }

        private readonly List<Entry> _entries = new List<Entry>();
        private uint _nextId = 1;

        public int Count => _entries.Count;

        public IDisposable Subscribe(Action<T> callback)
        {
            if (callback == null)
            {
                throw new ArgumentNullException(nameof(callback));
            }

            var id = _nextId++;
            _entries.Add(new Entry(id, callback));
            return new Subscription(this, id);
        }

        public IDisposable Subscribe<TState>(TState state, Action<TState, T> callback)
        {
            if (callback == null)
            {
                throw new ArgumentNullException(nameof(callback));
            }

            var id = _nextId++;
            var adapter = new StateAdapter<TState>
            {
                State = state,
                Callback = callback
            };
            _entries.Add(new Entry(id, adapter, StateAdapter<TState>.InvokeAdapter));
            return new Subscription(this, id);
        }

        public void Invoke(T arg)
        {
            if (_entries.Count == 0)
            {
                return;
            }

            var snapshot = ListPool<Entry>.Get();
            try
            {
                for (var i = 0; i < _entries.Count; i++)
                {
                    snapshot.Add(_entries[i]);
                }

                for (var i = 0; i < snapshot.Count; i++)
                {
                    var entry = snapshot[i];
                    if (ContainsId(entry.Id))
                    {
                        entry.Invoke(arg);
                    }
                }
            }
            finally
            {
                ListPool<Entry>.Release(snapshot);
            }
        }

        public void Clear()
        {
            _entries.Clear();
        }

        private bool ContainsId(uint id)
        {
            for (var i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].Id == id)
                {
                    return true;
                }
            }

            return false;
        }

        private void Unsubscribe(uint id)
        {
            for (var i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].Id == id)
                {
                    _entries.RemoveAt(i);
                    return;
                }
            }
        }
    }
}
