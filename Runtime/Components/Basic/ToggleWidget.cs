using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using EgorLin.UIWidgets.Core;
using EgorLin.UIWidgets.Core.Attributes;
using UnityEngine;
using UnityEngine.UI;

namespace EgorLin.UIWidgets.Components
{
    public sealed class ToggleWidget : UIWidget
    {
        [SerializeField, RequiredReference] private Toggle _toggle;

        private readonly UISignal<bool> _onValueChanged = new UISignal<bool>();
        private bool _hooked;

        public Toggle Toggle => _toggle != null ? _toggle : (_toggle = GetComponentInChildren<Toggle>(true));

        public bool IsOn
        {
            get => Toggle != null && Toggle.isOn;
            set => SetIsOn(value, true);
        }

        public bool Interactable
        {
            get => Toggle != null && Toggle.interactable;
            set
            {
                if (Toggle != null)
                {
                    Toggle.interactable = value;
                }

                NotifyInteractableChanged(value);
            }
        }

        private void Awake()
        {
            EnsureHooked();
        }

        protected override UniTask OnInitAsync(IWidgetServiceProvider services, CancellationToken ct)
        {
            EnsureHooked();
            return UniTask.CompletedTask;
        }

        public void SetIsOn(bool value, bool notify = true)
        {
            var toggle = Toggle;
            if (toggle == null)
            {
                return;
            }

            if (notify)
            {
                toggle.isOn = value;
            }
            else
            {
                toggle.SetIsOnWithoutNotify(value);
            }
        }

        public IDisposable Subscribe(Action<bool> callback)
        {
            EnsureHooked();
            return _onValueChanged.Subscribe(callback);
        }

        public IDisposable Subscribe<TState>(TState state, Action<TState, bool> callback)
        {
            EnsureHooked();
            return _onValueChanged.Subscribe(state, callback);
        }

        public void ClearListeners()
        {
            _onValueChanged.Clear();
        }

        protected override void OnPoolReturn()
        {
            base.OnPoolReturn();
            _onValueChanged.Clear();
        }

        protected override void OnDeInit()
        {
            base.OnDeInit();
            if (_hooked && Toggle != null)
            {
                Toggle.onValueChanged.RemoveListener(HandleValueChanged);
            }

            _hooked = false;
            _onValueChanged.Clear();
        }

        private void EnsureHooked()
        {
            if (_hooked)
            {
                return;
            }

            var toggle = Toggle;
            if (toggle != null)
            {
                toggle.onValueChanged.AddListener(HandleValueChanged);
                _hooked = true;
            }
        }

        private void HandleValueChanged(bool value)
        {
            _onValueChanged.Invoke(value);
        }
    }
}
