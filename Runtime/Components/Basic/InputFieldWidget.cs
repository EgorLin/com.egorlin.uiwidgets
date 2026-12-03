using System.Threading;
using Cysharp.Threading.Tasks;
using EgorLin.UIWidgets.Core;
using EgorLin.UIWidgets.Core.Attributes;
using TMPro;
using UnityEngine;

namespace EgorLin.UIWidgets.Components
{
    public sealed class InputFieldWidget : UIWidget
    {
        [SerializeField, RequiredReference] private TMP_InputField _inputField;

        private bool _hooked;

        public TMP_InputField InputField => _inputField != null ? _inputField : (_inputField = GetComponentInChildren<TMP_InputField>(true));

        public UISignal<string> OnValueChanged { get; } = new UISignal<string>();
        public UISignal<string> OnSubmit { get; } = new UISignal<string>();
        public UISignal<string> OnEndEdit { get; } = new UISignal<string>();
        public UISignal<bool> OnFocusChanged { get; } = new UISignal<bool>();

        public string Text
        {
            get => InputField != null ? InputField.text : string.Empty;
            set => SetText(value, true);
        }

        public bool Interactable
        {
            get => InputField != null && InputField.interactable;
            set
            {
                if (InputField != null)
                {
                    InputField.interactable = value;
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

        public void SetText(string value, bool notify = true)
        {
            var field = InputField;
            if (field == null)
            {
                return;
            }

            value ??= string.Empty;
            if (notify)
            {
                field.text = value;
            }
            else
            {
                field.SetTextWithoutNotify(value);
            }
        }

        protected override void OnPoolReturn()
        {
            base.OnPoolReturn();
            OnValueChanged.Clear();
            OnSubmit.Clear();
            OnEndEdit.Clear();
            OnFocusChanged.Clear();
        }

        protected override void OnDeInit()
        {
            base.OnDeInit();
            if (_hooked && InputField != null)
            {
                InputField.onValueChanged.RemoveListener(HandleValueChanged);
                InputField.onSubmit.RemoveListener(HandleSubmit);
                InputField.onEndEdit.RemoveListener(HandleEndEdit);
                InputField.onSelect.RemoveListener(HandleSelect);
                InputField.onDeselect.RemoveListener(HandleDeselect);
            }

            _hooked = false;
            OnValueChanged.Clear();
            OnSubmit.Clear();
            OnEndEdit.Clear();
            OnFocusChanged.Clear();
        }

        private void EnsureHooked()
        {
            if (_hooked)
            {
                return;
            }

            var field = InputField;
            if (field == null)
            {
                return;
            }

            field.onValueChanged.AddListener(HandleValueChanged);
            field.onSubmit.AddListener(HandleSubmit);
            field.onEndEdit.AddListener(HandleEndEdit);
            field.onSelect.AddListener(HandleSelect);
            field.onDeselect.AddListener(HandleDeselect);
            _hooked = true;
        }

        private void HandleValueChanged(string value) => OnValueChanged.Invoke(value);
        private void HandleSubmit(string value) => OnSubmit.Invoke(value);
        private void HandleEndEdit(string value) => OnEndEdit.Invoke(value);
        private void HandleSelect(string _) => OnFocusChanged.Invoke(true);
        private void HandleDeselect(string _) => OnFocusChanged.Invoke(false);
    }
}
