using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using EgorLin.UIWidgets.Core;
using UnityEngine;
using UnityEngine.UI;

namespace EgorLin.UIWidgets.Components
{
    public sealed class ProgressWidget : UIWidget
    {
        [SerializeField] private Slider _slider;
        [SerializeField] private Image _fillImage;

        private readonly UISignal<float> _onValueChanged = new UISignal<float>();
        private float _value;
        private bool _interactable = true;
        private bool _hooked;

        public Slider Slider => _slider;
        public Image FillImage => _fillImage;

        public float Value
        {
            get => _slider != null ? _slider.value : _value;
            set => SetValue(value, true);
        }

        public bool Interactable
        {
            get => _slider != null ? _slider.interactable : _interactable;
            set
            {
                _interactable = value;
                if (_slider != null)
                {
                    _slider.interactable = value;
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

        public void SetValue(float normalizedValue, bool notify = true)
        {
            _value = normalizedValue;

            if (_fillImage != null)
            {
                _fillImage.fillAmount = Mathf.Clamp01(normalizedValue);
            }

            if (_slider != null)
            {
                if (notify)
                {
                    _slider.value = normalizedValue;
                }
                else
                {
                    _slider.SetValueWithoutNotify(normalizedValue);
                }
            }
            else if (notify)
            {
                _onValueChanged.Invoke(normalizedValue);
            }
        }

        public IDisposable Subscribe(Action<float> callback)
        {
            EnsureHooked();
            return _onValueChanged.Subscribe(callback);
        }

        public IDisposable Subscribe<TState>(TState state, Action<TState, float> callback)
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
            if (_hooked && _slider != null)
            {
                _slider.onValueChanged.RemoveListener(HandleSliderChanged);
            }

            _hooked = false;
            _onValueChanged.Clear();
        }

        private void EnsureHooked()
        {
            if (_hooked || _slider == null)
            {
                return;
            }

            _slider.onValueChanged.AddListener(HandleSliderChanged);
            _hooked = true;
        }

        private void HandleSliderChanged(float value)
        {
            _value = value;
            if (_fillImage != null)
            {
                _fillImage.fillAmount = Mathf.Clamp01(value);
            }

            _onValueChanged.Invoke(value);
        }
    }
}
