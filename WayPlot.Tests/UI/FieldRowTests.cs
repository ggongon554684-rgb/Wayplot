using WayPlot.UI;
using Xunit;
using WayPlot.UI.Forms;

namespace WayPlot.Tests.UI;

public sealed class FieldRowTests
{
    [Fact]
    public void Required_field_tracks_validation_and_error_state_without_showing_ui()
    {
        using var row = new FieldRow(new TextBox());
        row.LabelText = "Reason";
        row.Required = true;

        Assert.True(row.Required);
        Assert.False(row.IsValid);

        row.Input.Text = "Reviewed";
        Assert.True(row.IsValid);

        row.SetError("Reason is required.");
        Assert.True(row.HasError);
        Assert.Equal("Reason is required.", row.ErrorText);

        row.ClearError();
        Assert.False(row.HasError);
        Assert.Equal(string.Empty, row.ErrorText);
    }
}
