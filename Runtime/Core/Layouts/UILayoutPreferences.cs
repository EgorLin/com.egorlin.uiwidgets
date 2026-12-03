using UnityEngine;
using UnityEngine.UI;

namespace EgorLin.UIWidgets.Core.Layouts
{
    [CreateAssetMenu(menuName = "UIWidgets/Layout Preferences", fileName = "LayoutPreferences")]
    public class UILayoutPreferences : ScriptableObject
    {
        public CanvasScaler.ScaleMode ScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        public Vector2 ReferenceResolution = new Vector2(1920f, 1080f);
        public CanvasScaler.ScreenMatchMode ScreenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        [Range(0f, 1f)] public float MatchWidthOrHeight = 0.5f;
        public float ReferencePixelsPerUnit = 100f;

        public void Apply(CanvasScaler scaler)
        {
            if (scaler == null)
            {
                return;
            }

            scaler.uiScaleMode = ScaleMode;
            scaler.referenceResolution = ReferenceResolution;
            scaler.screenMatchMode = ScreenMatchMode;
            scaler.matchWidthOrHeight = MatchWidthOrHeight;
            scaler.referencePixelsPerUnit = ReferencePixelsPerUnit;
        }
    }
}
