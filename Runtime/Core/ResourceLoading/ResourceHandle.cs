using System;

namespace EgorLin.UIWidgets.Core
{
    public interface IResourceReleaser
    {
        void Release(int handleId);
    }

    public readonly struct ResourceHandle<T> : IDisposable where T : UnityEngine.Object
    {
        private readonly IResourceReleaser _releaser;
        private readonly int _handleId;

        public T Asset { get; }
        public bool IsValid => Asset != null;

        public ResourceHandle(T asset, IResourceReleaser releaser = null, int handleId = 0)
        {
            Asset = asset;
            _releaser = releaser;
            _handleId = handleId;
        }

        public void Dispose()
        {
            _releaser?.Release(_handleId);
        }
    }
}
