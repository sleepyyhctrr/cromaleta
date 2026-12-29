using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.VisualTree;

namespace Studio.App;

internal sealed partial class ShelfTile
{
    void SelectionChanged(bool was, bool chosen)
    {
        ControlAutomationPeer.FromElement(this)?.RaisePropertyChangedEvent(SelectionItemPatternIdentifiers.IsSelectedProperty, was, chosen);
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    sealed class Peer(ShelfTile tile) : ControlAutomationPeer(tile), ISelectionItemProvider
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;
        protected override string GetClassNameCore() => "FolderTile";
        public bool IsSelected => tile.Chosen;
        public ISelectionProvider? SelectionContainer => tile.FindAncestorOfType<FolderShelf>() is { } shelf ? CreatePeerForElement(shelf) as ISelectionProvider : null;
        public void Select() => tile.Asked?.Invoke(tile, null);
        public void AddToSelection() => tile.Asked?.Invoke(tile, true);
        public void RemoveFromSelection() => tile.Asked?.Invoke(tile, false);
    }
}

internal sealed partial class FolderShelf
{
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    sealed class Peer(FolderShelf shelf) : ControlAutomationPeer(shelf), ISelectionProvider
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.List;
        protected override string GetClassNameCore() => "FolderShelf";
        protected override IReadOnlyList<AutomationPeer> GetChildrenCore() => [.. shelf.Seen.Select(CreatePeerForElement)];
        public bool CanSelectMultiple => true;
        public bool IsSelectionRequired => false;
        public IReadOnlyList<AutomationPeer> GetSelection() => [.. shelf.Seen.Where(t => t.Chosen).Select(CreatePeerForElement)];
    }
}
