namespace EgorLin.UIWidgets.Core
{
    public struct ShowOptions
    {
        public int? LayerOverride { get; set; }
        public bool? SingleInstanceOverride { get; set; }
        public bool Immediate { get; set; }
        public bool AddToHistory { get; set; }

        public static ShowOptions Default => default;
    }
}
