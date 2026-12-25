using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace SMB4LeagueImportTool.Views
{
    /// <summary>
    /// Single-line text that ends in an ellipsis when it does not fit,
    /// and only then shows the full text in a tooltip.
    /// </summary>
    public sealed class TrimmedTextBlock : TextBlock
    {
        public TrimmedTextBlock()
        {
            TextTrimming = TextTrimming.CharacterEllipsis;
            ToolTip.AddToolTipOpeningHandler(this, (_, e) => e.Cancel = !IsTrimmed);
        }

        protected override Type StyleKeyOverride => typeof(TextBlock);

        public bool IsTrimmed => TextLayout.TextLines.Any(line => line.HasCollapsed);

        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
        {
            base.OnPropertyChanged(change);

            if (change.Property == TextProperty)
                ToolTip.SetTip(this, Text);
        }
    }
}
