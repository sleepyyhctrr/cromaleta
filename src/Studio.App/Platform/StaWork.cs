using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;

namespace Studio.App.Platform;

/// <summary>Runs work that needs an STA thread off the window thread and returns a frozen or plain result.</summary>
internal static class StaWork
{
    internal static Task<T> Run<T>(Func<T> work)
    {
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try { completion.SetResult(work()); }
            catch (Exception ex) { completion.SetException(ex); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        return completion.Task;
    }
}

/// <summary>Screen-reader live announcements without depending on any theme palette.</summary>
internal static class Announcement
{
    internal static void Announce(FrameworkElement element, bool assertive = false)
    {
        AutomationProperties.SetLiveSetting(element, assertive ? AutomationLiveSetting.Assertive : AutomationLiveSetting.Polite);
        void Raise()
        {
            var peer = UIElementAutomationPeer.FromElement(element) as FrameworkElementAutomationPeer
                ?? new FrameworkElementAutomationPeer(element);
            peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
        if (element.IsLoaded) { Raise(); return; }
        RoutedEventHandler? onLoaded = null;
        onLoaded = (_, _) => { element.Loaded -= onLoaded; Raise(); };
        element.Loaded += onLoaded;
    }
}
