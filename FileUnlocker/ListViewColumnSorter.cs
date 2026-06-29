using System.Collections;
using System.Windows.Forms;

namespace FileUnlocker;

public class ListViewColumnSorter : IComparer
{
    public int SortColumn { get; set; } = 0;
    public SortOrder Order { get; set; } = SortOrder.Ascending;
    public HashSet<int> NumericColumns { get; } = new();

    private readonly CaseInsensitiveComparer _objectCompare = new();

    public int Compare(object? x, object? y)
    {
        if (x == null || y == null)
            return 0;

        var itemX = (ListViewItem)x;
        var itemY = (ListViewItem)y;

        string textX = itemX.SubItems.Count > SortColumn
            ? itemX.SubItems[SortColumn].Text
            : string.Empty;
        string textY = itemY.SubItems.Count > SortColumn
            ? itemY.SubItems[SortColumn].Text
            : string.Empty;

        int result;

        if (NumericColumns.Contains(SortColumn) &&
            long.TryParse(textX, out long numX) &&
            long.TryParse(textY, out long numY))
        {
            result = numX.CompareTo(numY);
        }
        else
        {
            result = _objectCompare.Compare(textX, textY);
        }

        if (Order == SortOrder.Descending)
        {
            result = -result;
        }

        return result;
    }
}
