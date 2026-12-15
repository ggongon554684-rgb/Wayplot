using WayPlot.UI.Layout;

namespace WayPlot.UI.Presentation;

/// <summary>Small headless helper for the Contacts screen's final state selection.</summary>
public static class ContactsListState
{
    public static ViewState ForPeople(int count) => count == 0 ? ViewState.Empty : ViewState.Content;
}
