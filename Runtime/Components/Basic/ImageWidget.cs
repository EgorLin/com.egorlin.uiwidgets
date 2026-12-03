using System.Threading;
using Cysharp.Threading.Tasks;
using EgorLin.UIWidgets.Core;
using EgorLin.UIWidgets.Core.Attributes;
using UnityEngine;
using UnityEngine.UI;

namespace EgorLin.UIWidgets.Components
{
    public sealed class ImageWidget : UIWidget
    {
        [SerializeField, RequiredReference] private Image _image;

        private CancellationTokenSource _loadCts;
        private ResourceHandle<Sprite> _activeHandle;
        private int _loadGeneration;

        public Image Image => _image != null ? _image : (_image = GetComponentInChildren<Image>(true));

        public void SetSprite(Sprite sprite)
        {
            CancelPendingLoad();
            _loadGeneration++;
            ReleaseActiveHandle();

            if (Image != null)
            {
                Image.sprite = sprite;
            }

            NotifySpriteChanged(sprite);
        }

        public async UniTask SetSpriteAsync(AssetRef<Sprite> assetRef, CancellationToken ct = default)
        {
            CancelPendingLoad();
            var generation = ++_loadGeneration;

            if (assetRef.IsEmpty)
            {
                SetSprite(null);
                return;
            }

            _loadCts = ct.CanBeCanceled
                ? CancellationTokenSource.CreateLinkedTokenSource(ct, HideToken)
                : CancellationTokenSource.CreateLinkedTokenSource(HideToken);
            var token = _loadCts.Token;

            var loader = ResourceLoader ?? new DirectResourceLoader();
            var ownsLoader = ResourceLoader == null;

            try
            {
                var handle = await loader.LoadAsync(assetRef, token);
                if (generation != _loadGeneration || token.IsCancellationRequested || State == WidgetState.Disposed)
                {
                    handle.Dispose();
                    return;
                }

                ReleaseActiveHandle();
                _activeHandle = handle;

                if (Image != null)
                {
                    Image.sprite = handle.Asset;
                }

                NotifySpriteChanged(handle.Asset);
            }
            finally
            {
                if (ownsLoader)
                {
                    loader.Dispose();
                }
            }
        }

        public void SetColor(Color color)
        {
            if (Image != null)
            {
                Image.color = color;
            }
        }

        public void SetFillAmount(float value)
        {
            if (Image != null)
            {
                Image.fillAmount = value;
            }
        }

        public void SetMaterial(Material material)
        {
            if (Image != null)
            {
                Image.material = material;
            }
        }

        protected override void OnPoolReturn()
        {
            base.OnPoolReturn();
            CancelPendingLoad();
            _loadGeneration++;
            ReleaseActiveHandle();
        }

        protected override void OnDeInit()
        {
            base.OnDeInit();
            CancelPendingLoad();
            _loadGeneration++;
            ReleaseActiveHandle();
        }

        private void CancelPendingLoad()
        {
            if (_loadCts == null)
            {
                return;
            }

            if (!_loadCts.IsCancellationRequested)
            {
                _loadCts.Cancel();
            }

            _loadCts.Dispose();
            _loadCts = null;
        }

        private void ReleaseActiveHandle()
        {
            _activeHandle.Dispose();
            _activeHandle = default;
        }

        private void NotifySpriteChanged(Sprite sprite)
        {
            var modules = Modules;
            for (var i = 0; i < modules.Count; i++)
            {
                if (modules[i] is IImageModule imageModule)
                {
                    imageModule.OnSpriteChanged(sprite);
                }
            }
        }
    }
}
