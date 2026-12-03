using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EgorLin.UIWidgets.Core.Layouts
{
    public sealed class UILayout : UIWidget
    {
        [SerializeField] private Canvas _canvas;
        [SerializeField] private CanvasScaler _canvasScaler;
        [SerializeField] private UILayoutSlot[] _slots = Array.Empty<UILayoutSlot>();

        public Canvas Canvas => _canvas != null ? _canvas : (_canvas = GetComponent<Canvas>());
        public CanvasScaler CanvasScaler => _canvasScaler != null ? _canvasScaler : (_canvasScaler = GetComponent<CanvasScaler>());

        public IReadOnlyList<UILayoutSlot> Slots
        {
            get
            {
                if (_slots == null || _slots.Length == 0)
                {
                    _slots = GetComponentsInChildren<UILayoutSlot>(true);
                }

                return _slots;
            }
        }

        public void ApplyPreferences(UILayoutPreferences preferences)
        {
            if (preferences != null)
            {
                preferences.Apply(CanvasScaler);
            }
        }

        /// <summary>
        /// Stretches the layout root to its parent rect. v1 layouts relied on this being applied
        /// on show (old <c>WindowLayout.SetTransformFullRect</c>); migrated prefabs can have a
        /// zero local scale that would otherwise make the whole layout invisible.
        /// </summary>
        public void SetFullRect()
        {
            var rect = RectTransform;
            rect.localScale = Vector3.one;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;
        }

        protected override void OnShowBegin()
        {
            base.OnShowBegin();
            SetFullRect();
        }

        public bool TryFindSlot(int slotId, string slotName, out UILayoutSlot slot)
        {
            var slots = Slots;
            var hasName = !string.IsNullOrEmpty(slotName);

            if (hasName)
            {
                for (var i = 0; i < slots.Count; i++)
                {
                    var candidate = slots[i];
                    if (candidate != null && string.Equals(candidate.SlotName, slotName, StringComparison.Ordinal))
                    {
                        slot = candidate;
                        return true;
                    }
                }
            }

            if (slotId != 0)
            {
                for (var i = 0; i < slots.Count; i++)
                {
                    var candidate = slots[i];
                    if (candidate != null && candidate.SlotId == slotId)
                    {
                        slot = candidate;
                        return true;
                    }
                }
            }

            slot = null;
            return false;
        }
    }
}
