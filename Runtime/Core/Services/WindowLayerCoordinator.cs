using System.Collections.Generic;

namespace EgorLin.UIWidgets.Core
{
    internal sealed class ScreenRecord
    {
        public UIScreen Screen;
        public System.IDisposable ResourceHandle;
        public int ActiveLayer;
        public long OpenSequence;
        public int SortingOrder;
    }

    internal sealed class WindowLayerCoordinator
    {
        public void SortAndApplyOrders(List<ScreenRecord> records, WindowSystemConfig config)
        {
            if (records.Count == 0)
            {
                return;
            }

            records.Sort(static (a, b) =>
            {
                var layerCmp = a.ActiveLayer.CompareTo(b.ActiveLayer);
                return layerCmp != 0 ? layerCmp : a.OpenSequence.CompareTo(b.OpenSequence);
            });

            var currentLayer = records[0].ActiveLayer;
            var indexInLayer = 0;

            for (var i = 0; i < records.Count; i++)
            {
                var record = records[i];
                if (record.ActiveLayer != currentLayer)
                {
                    currentLayer = record.ActiveLayer;
                    indexInLayer = 0;
                }

                var sortingOrder = config.GetSortingOrder(record.ActiveLayer, indexInLayer);
                record.SortingOrder = sortingOrder;
                if (record.Screen != null)
                {
                    record.Screen.SetSortingOrder(sortingOrder);
                }

                indexInLayer++;
            }
        }

        public void UpdateFullCoverageCulling(List<ScreenRecord> sortedRecords)
        {
            var coveredByAbove = false;

            for (var i = sortedRecords.Count - 1; i >= 0; i--)
            {
                var screen = sortedRecords[i].Screen;
                if (screen == null)
                {
                    continue;
                }

                if (!screen.IsVisible)
                {
                    continue;
                }

                if (coveredByAbove)
                {
                    screen.SetRendered(false);
                }
                else
                {
                    screen.SetRendered(true);
                    if (screen.Preferences.FullCoverage)
                    {
                        coveredByAbove = true;
                    }
                }
            }
        }
    }
}
