using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using EgorLin.UIWidgets.Core;
using EgorLin.UIWidgets.Core.Attributes;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EgorLin.UIWidgets.Components
{
    public class ButtonWidget : UIWidget, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField, RequiredReference] private Button _button;

        private readonly UISignal _onClicked = new UISignal();
        private bool _hooked;
        private IInteractableGuard _guard;

        public Button Button => _button != null ? _button : (_button = GetComponentInChildren<Button>(true));

        public bool Interactable
        {
            get => Button != null && Button.interactable;
            set
            {
                if (Button != null)
                {
                    Button.interactable = value;
                }

                NotifyInteractableChanged(value);
            }
        }

        private void Awake()
        {
            EnsureButtonHooked();
        }

        protected override UniTask OnInitAsync(IWidgetServiceProvider services, CancellationToken ct)
        {
            services?.TryResolve(out _guard);
            EnsureButtonHooked();
            return UniTask.CompletedTask;
        }

        public IDisposable Subscribe(Action onClick)
        {
            EnsureButtonHooked();
            return _onClicked.Subscribe(onClick);
        }

        public IDisposable Subscribe<TState>(TState state, Action<TState> onClick)
        {
            EnsureButtonHooked();
            return _onClicked.Subscribe(state, onClick);
        }

        public void ClearListeners()
        {
            _onClicked.Clear();
        }

        public async UniTask OnClickAsync(CancellationToken ct = default)
        {
            EnsureButtonHooked();

            var tcs = new UniTaskCompletionSource();
            using var linkedCts = ct.CanBeCanceled
                ? CancellationTokenSource.CreateLinkedTokenSource(ct, HideToken)
                : CancellationTokenSource.CreateLinkedTokenSource(HideToken);

            using var reg = linkedCts.Token.Register(static state => ((UniTaskCompletionSource)state).TrySetCanceled(), tcs);
            using var sub = _onClicked.Subscribe(tcs, static state => state.TrySetResult());

            await tcs.Task;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!Interactable || (_guard != null && !_guard.CanInteract(this)))
            {
                return;
            }

            var modules = Modules;
            for (var i = 0; i < modules.Count; i++)
            {
                if (modules[i] is IButtonModule buttonModule)
                {
                    buttonModule.OnPointerDown();
                }
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!Interactable || (_guard != null && !_guard.CanInteract(this)))
            {
                return;
            }

            var modules = Modules;
            for (var i = 0; i < modules.Count; i++)
            {
                if (modules[i] is IButtonModule buttonModule)
                {
                    buttonModule.OnPointerUp();
                }
            }
        }

        protected override void OnPoolReturn()
        {
            base.OnPoolReturn();
            _onClicked.Clear();
        }

        protected override void OnDeInit()
        {
            base.OnDeInit();

            if (_hooked && Button != null)
            {
                Button.onClick.RemoveListener(HandleUnityClick);
            }

            _hooked = false;
            _onClicked.Clear();
        }

        private void EnsureButtonHooked()
        {
            if (_hooked)
            {
                return;
            }

            var btn = Button;
            if (btn != null)
            {
                btn.onClick.AddListener(HandleUnityClick);
                _hooked = true;
            }
        }

        private void HandleUnityClick()
        {
            if (_guard != null && !_guard.CanInteract(this))
            {
                return;
            }

            var modules = Modules;
            for (var i = 0; i < modules.Count; i++)
            {
                if (modules[i] is IButtonModule buttonModule)
                {
                    buttonModule.OnClick();
                }
            }

            _onClicked.Invoke();
        }
    }
}
