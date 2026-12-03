using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using EgorLin.UIWidgets.Core;
using EgorLin.UIWidgets.Core.Attributes;
using TMPro;
using UnityEngine;

namespace EgorLin.UIWidgets.Components
{
    public sealed class DropdownWidget : UIWidget
    {
        [SerializeField, RequiredReference] private TMP_Dropdown _dropdown;

        private readonly UISignal<int> _onValueChanged = new UISignal<int>();
        private bool _hooked;

        public TMP_Dropdown Dropdown => _dropdown != null ? _dropdown : (_dropdown = GetComponentInChildren<TMP_Dropdown>(true));

        public int Value
        {
            get => Dropdown != null ? Dropdown.value : -1;
            set => SetValue(value, true);
        }

        public bool Interactable
        {
            get => Dropdown != null && Dropdown.interactable;
            set
            {
                if (Dropdown != null)
                {
                    Dropdown.interactable = value;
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

        public void SetOptions(IReadOnlyList<string> options)
        {
            var dd = Dropdown;
            if (dd == null)
            {
                return;
            }

            dd.ClearOptions();
            if (options == null || options.Count == 0)
            {
                return;
            }

            var list = new List<string>(options.Count);
            for (var i = 0; i < options.Count; i++)
            {
                list.Add(options[i]);
            }

            dd.AddOptions(list);
        }

        public void SetValue(int index, bool notify = true)
        {
            var dd = Dropdown;
            if (dd == null)
            {
                return;
            }

            if (notify)
            {
                dd.value = index;
            }
            else
            {
                dd.SetValueWithoutNotify(index);
            }
        }

        public IDisposable Subscribe(Action<int> callback)
        {
            EnsureHooked();
            return _onValueChanged.Subscribe(callback);
        }

        public IDisposable Subscribe<TState>(TState state, Action<TState, int> callback)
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
            if (_hooked && Dropdown != null)
            {
                Dropdown.onValueChanged.RemoveListener(HandleValueChanged);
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

            var dd = Dropdown;
            if (dd != null)
            {
                dd.onValueChanged.AddListener(HandleValueChanged);
                _hooked = true;
            }
        }

        private void HandleValueChanged(int index)
        {
            _onValueChanged.Invoke(index);
        }
    }
}
