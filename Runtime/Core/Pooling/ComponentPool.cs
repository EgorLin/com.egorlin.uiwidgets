using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace EgorLin.UIWidgets.Core
{
    public sealed class ComponentPool : IWindowPool
    {
        private readonly Dictionary<UIWidget, Stack<UIWidget>> _prefabToPool = new Dictionary<UIWidget, Stack<UIWidget>>();
        private readonly Dictionary<UIWidget, UIWidget> _instanceToPrefab = new Dictionary<UIWidget, UIWidget>();
        private readonly HashSet<UIWidget> _pooledSet = new HashSet<UIWidget>();
        private readonly Transform _externalParent;
        private readonly bool _dontDestroyOnLoad;

        private GameObject _poolRootGo;
        private Transform _poolRoot;
        private bool _disposed;

        public int TotalPooledCount => _pooledSet.Count;

        public ComponentPool(Transform parent = null, bool dontDestroyOnLoad = true)
        {
            _externalParent = parent;
            _dontDestroyOnLoad = dontDestroyOnLoad;
        }

        public T Spawn<T>(T prefab, Transform parent) where T : UIWidget
        {
            if (_disposed || prefab == null)
            {
                return null;
            }

            UIWidget instance = null;

            if (_prefabToPool.TryGetValue(prefab, out var stack))
            {
                while (stack.Count > 0)
                {
                    var candidate = stack.Pop();
                    _pooledSet.Remove(candidate);
                    if (candidate != null)
                    {
                        instance = candidate;
                        break;
                    }

                    _instanceToPrefab.Remove(candidate);
                }
            }

            if (instance != null)
            {
                instance.transform.SetParent(parent, false);
                instance.gameObject.SetActive(true);
            }
            else
            {
                instance = UnityEngine.Object.Instantiate(prefab, parent);
                _instanceToPrefab[instance] = prefab;
            }

            instance.NotifyPoolGet();
            return (T)instance;
        }

        public void Return(UIWidget instance)
        {
            if (_disposed || instance == null || _pooledSet.Contains(instance))
            {
                return;
            }

            instance.NotifyPoolReturn();
            instance.Generation++;
            instance.gameObject.SetActive(false);

            if (_instanceToPrefab.TryGetValue(instance, out var prefab) && prefab != null)
            {
                EnsurePoolRoot();
                instance.transform.SetParent(_poolRoot, false);

                if (!_prefabToPool.TryGetValue(prefab, out var stack))
                {
                    stack = new Stack<UIWidget>();
                    _prefabToPool[prefab] = stack;
                }

                stack.Push(instance);
                _pooledSet.Add(instance);
            }
            else
            {
                _instanceToPrefab.Remove(instance);
                DestroyObject(instance.gameObject);
            }
        }

        public void Prewarm<T>(T prefab, int count) where T : UIWidget
        {
            if (_disposed || prefab == null || count <= 0)
            {
                return;
            }

            EnsurePoolRoot();

            if (!_prefabToPool.TryGetValue(prefab, out var stack))
            {
                stack = new Stack<UIWidget>(count);
                _prefabToPool[prefab] = stack;
            }

            for (var i = 0; i < count; i++)
            {
                var instance = UnityEngine.Object.Instantiate(prefab, _poolRoot);
                instance.gameObject.SetActive(false);
                _instanceToPrefab[instance] = prefab;
                _pooledSet.Add(instance);
                stack.Push(instance);
            }
        }

        public bool Remove(UIWidget instance)
        {
            if (instance == null)
            {
                return false;
            }

            var removed = _pooledSet.Remove(instance);
            if (_instanceToPrefab.TryGetValue(instance, out var prefab))
            {
                _instanceToPrefab.Remove(instance);

                if (prefab != null && _prefabToPool.TryGetValue(prefab, out var stack))
                {
                    var temp = ListPool<UIWidget>.Get();
                    try
                    {
                        while (stack.Count > 0)
                        {
                            var stackItem = stack.Pop();
                            if (stackItem != instance && stackItem != null)
                            {
                                temp.Add(stackItem);
                            }
                        }

                        for (var i = temp.Count - 1; i >= 0; i--)
                        {
                            stack.Push(temp[i]);
                        }

                        if (stack.Count == 0)
                        {
                            _prefabToPool.Remove(prefab);
                        }
                    }
                    finally
                    {
                        ListPool<UIWidget>.Release(temp);
                    }

                    removed = true;
                }
            }

            DestroyObject(instance.gameObject);
            return removed;
        }

        public void Clear(UIWidget prefab)
        {
            if (prefab == null || !_prefabToPool.TryGetValue(prefab, out var stack))
            {
                return;
            }

            while (stack.Count > 0)
            {
                var item = stack.Pop();
                _pooledSet.Remove(item);
                if (item != null)
                {
                    _instanceToPrefab.Remove(item);
                    DestroyObject(item.gameObject);
                }
            }

            _prefabToPool.Remove(prefab);
        }

        public void ClearAll()
        {
            foreach (var kv in _prefabToPool)
            {
                var stack = kv.Value;
                while (stack.Count > 0)
                {
                    var item = stack.Pop();
                    if (item != null)
                    {
                        _instanceToPrefab.Remove(item);
                        DestroyObject(item.gameObject);
                    }
                }
            }

            _prefabToPool.Clear();
            _pooledSet.Clear();
        }

        public int GetPooledCount(UIWidget prefab)
        {
            if (prefab != null && _prefabToPool.TryGetValue(prefab, out var stack))
            {
                return stack.Count;
            }

            return 0;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            ClearAll();
            _instanceToPrefab.Clear();

            if (_poolRootGo != null)
            {
                DestroyObject(_poolRootGo);
                _poolRootGo = null;
                _poolRoot = null;
            }
        }

        private void EnsurePoolRoot()
        {
            if (_poolRoot != null)
            {
                return;
            }

            _poolRootGo = new GameObject("[UIWidgets Pool]");
            var canvas = _poolRootGo.AddComponent<Canvas>();
            canvas.enabled = false;
            _poolRootGo.SetActive(false);

            if (_externalParent != null)
            {
                _poolRootGo.transform.SetParent(_externalParent, false);
            }
            else if (_dontDestroyOnLoad && Application.isPlaying)
            {
                UnityEngine.Object.DontDestroyOnLoad(_poolRootGo);
            }

            _poolRoot = _poolRootGo.transform;
        }

        private static void DestroyObject(GameObject go)
        {
            if (go == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(go);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
    }
}
