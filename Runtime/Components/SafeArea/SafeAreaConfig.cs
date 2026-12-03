using System;
using UnityEngine;

namespace EgorLin.UIWidgets.Components
{
    [Flags]
    public enum SafeAreaEdges : byte
    {
        None = 0,
        Left = 1,
        Right = 2,
        Top = 4,
        Bottom = 8,
        All = Left | Right | Top | Bottom
    }

    [CreateAssetMenu(menuName = "UIWidgets/Safe Area Config", fileName = "SafeAreaConfig")]
    public class SafeAreaConfig : ScriptableObject
    {
        public SafeAreaEdges Edges = SafeAreaEdges.All;

        [Tooltip("Inward padding in pixels: X=Left, Y=Bottom, Z=Right, W=Top")]
        public Vector4 PaddingPixels;
    }
}
