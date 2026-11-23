using System.Drawing;
using System.Windows.Forms;
using WayPlot.Views;
using Xunit;

namespace WayPlot.Tests;

/// <summary>
/// Guards the DPI base captured by the M6 harness: a Dpi-scaled bento designer must declare a
/// 96x96 base, not the old 6x13 font base. Headless only: no rendering or DPI simulation (S16).
/// </summary>
public sealed class DesignerScaleTests
{
    [Fact]
    public void DealsView_declares_a_96_dpi_base()
    {
        using var view = new DealsView();
        Assert.Equal(AutoScaleMode.Dpi, view.AutoScaleMode);
        Assert.Equal(new SizeF(96F, 96F), view.AutoScaleDimensions);
    }

    [Fact]
    public void CommissionsView_declares_a_96_dpi_base()
    {
        using var view = new CommissionsView();
        Assert.Equal(AutoScaleMode.Dpi, view.AutoScaleMode);
        Assert.Equal(new SizeF(96F, 96F), view.AutoScaleDimensions);
    }
}
