using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Media;

namespace Studio.App;

internal sealed partial class ShelfTile
{
    void SelectionChanged(bool was, bool chosen)
    {
        if (UIElementAutomationPeer.FromElement(this) is not { } peer) return;
        peer.RaisePropertyChangedEvent(SelectionItemPatternIdentifiers.IsSelectedProperty, was, chosen);
        peer.RaiseAutomationEvent(chosen ? AutomationEvents.SelectionItemPatternOnElementAddedToSelection : AutomationEvents.SelectionItemPatternOnElementRemovedFromSelection);
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    sealed class Peer(ShelfTile tile) : FrameworkElementAutomationPeer(tile), ISelectionItemProvider
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;
        protected override string GetClassNameCore() => "FolderTile";
        protected override bool IsControlElementCore() => tile.IsVisible;
        public override object? GetPattern(PatternInterface pattern) => pattern == PatternInterface.SelectionItem ? this : base.GetPattern(pattern);
        public bool IsSelected => tile.Chosen;
        public IRawElementProviderSimple? SelectionContainer
        {
            get
            {
                DependencyObject? up = tile;
                while (up is not (null or FolderShelf)) up = VisualTreeHelper.GetParent(up);
                return up is FolderShelf shelf && CreatePeerForElement(shelf) is { } peer ? ProviderFromPeer(peer) : null;
            }
        }
        public void Select() => tile.Asked?.Invoke(tile, null);
        public void AddToSelection() => tile.Asked?.Invoke(tile, true);
        public void RemoveFromSelection() => tile.Asked?.Invoke(tile, false);
    }
}

internal sealed partial class FolderShelf
{
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    sealed class Peer(FolderShelf shelf) : FrameworkElementAutomationPeer(shelf), ISelectionProvider
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.List;
        protected override string GetClassNameCore() => "FolderShelf";
        // In the order in which they are seen, whatever tile each one uses.
        protected override List<AutomationPeer> GetChildrenCore() => [.. shelf.Seen.Select(CreatePeerForElement)];
        public override object? GetPattern(PatternInterface pattern) => pattern == PatternInterface.Selection ? this : pattern == PatternInterface.Scroll ? CreatePeerForElement(shelf.tiles)?.GetPattern(pattern) : base.GetPattern(pattern);
        public bool CanSelectMultiple => true;
        public bool IsSelectionRequired => false;
        public IRawElementProviderSimple[] GetSelection() => [.. shelf.Seen.Where(t => t.Chosen).Select(t => ProviderFromPeer(CreatePeerForElement(t)))];
    }
}
