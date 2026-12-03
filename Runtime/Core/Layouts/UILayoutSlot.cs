using UnityEngine;

namespace EgorLin.UIWidgets.Core.Layouts
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class UILayoutSlot : MonoBehaviour
    {
        [SerializeField] private int _slotId;
        [SerializeField] private string _slotName;
        [SerializeField] private RectTransform _container;

        public int SlotId => _slotId;
        public string SlotName => _slotName;
        public RectTransform Container => _container != null ? _container : (RectTransform)transform;

        internal void ConfigureForTests(int slotId, string slotName, RectTransform container = null)
        {
            _slotId = slotId;
            _slotName = slotName;
            _container = container;
        }
    }
}
