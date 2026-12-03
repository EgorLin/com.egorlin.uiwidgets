using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using EgorLin.UIWidgets.Core;
using UnityEngine;

namespace EgorLin.UIWidgets.Components
{
    [Serializable]
    public sealed class ScreenBackCloseModule : ScreenModule
    {
        [SerializeField] private ButtonWidget _closeButton;
        [SerializeField] private bool _immediate;

        private IWindowService _windowService;
        private IDisposable _subscription;

        public override UniTask OnInitAsync(CancellationToken ct)
        {
            Services.TryResolve(out _windowService);

            if (_closeButton != null)
            {
                _subscription?.Dispose();
                _subscription = _closeButton.Subscribe(this, static self => self.HandleCloseClick());
            }

            return UniTask.CompletedTask;
        }

        public override void OnDeInit()
        {
            _subscription?.Dispose();
            _subscription = null;
        }

        private void HandleCloseClick()
        {
            if (Screen == null)
            {
                return;
            }

            if (_windowService != null)
            {
                _windowService.HideAsync(Screen, _immediate).Forget();
            }
            else
            {
                Screen.HideAsync(_immediate).Forget();
            }
        }
    }
}
