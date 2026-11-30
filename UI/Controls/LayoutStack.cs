namespace ScreenPace.UI.Controls;

/// <summary>A vertical stack whose children follow the available width, including when a scrollbar appears.</summary>
internal class LayoutStack : FlowLayoutPanel
{
    private bool _arranging;

    public LayoutStack()
    {
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        FlowDirection = FlowDirection.TopDown;
        WrapContents = false;
        Margin = Padding.Empty;
        SetStyle(ControlStyles.OptimizedDoubleBuffer, true);
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        if (_arranging) { base.OnLayout(e); return; }
        _arranging = true;
        try
        {
            // FlowLayoutPanel measures AutoSize children again after assigning their Width.
            // Constrain both bounds so tables and nested stacks keep the available column width.
            for (int pass = 0; pass < 2; pass++)
            {
                int width = Math.Max(1, ClientSize.Width - Padding.Horizontal);
                foreach (Control child in Controls)
                {
                    int available = Math.Max(1, width - child.Margin.Horizontal);
                    if (child.AutoSize)
                    {
                        child.MaximumSize = new Size(available, child is Label ? 0 : child.MaximumSize.Height);
                        child.MinimumSize = new Size(available, child.MinimumSize.Height);
                    }
                    child.Width = available;
                }
                base.OnLayout(e);
                if (width == Math.Max(1, ClientSize.Width - Padding.Horizontal)) break;
            }
        }
        finally { _arranging = false; }
    }
}
