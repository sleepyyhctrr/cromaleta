using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Studio.Art;
using KeyCode = System.Windows.Input.Key;

namespace Studio.App;

internal partial class MainWindow
{
    Action? closeViewer;
    Action<int>? browseViewer;

    FrameworkElement SelectionStrip()
    {
        var title = T("", 14, "Text", true);
        var category = T("", 12, "Muted");
        var chips = H();
        var meta = Stack(title, Gap(category, 0, 3));
        var apply = ActionButton(L("Aplicar", "Apply"), "\uE73E", () => Apply(false));
        var dest = Key("\uE8B7", L("Elegir carpetas", "Choose folders"), () =>
        {
            if (vm.Checked.Count == 0) PickFolders(); else Navigate(1);
        });
        var save = Key("\uE74E", L("Guardar preset", "Save preset"), SavePreset);
        var tools = H(chips, Gap(save, 14), dest, Gap(apply, 10));
        var bar = Box(Split(meta, tools), Orbit ? "Panel" : BlackCanvas ? "Rail" : "Canvas", 0, Orbit, 20);
        bar.Padding = M(18, 11, 14, 11);
        if (Orbit) bar.MaxWidth = 720;
        else
        {
            bar.CornerRadius = new CornerRadius(0);
            bar.BorderThickness = M(0, 1, 0, 0);
        }
        refreshStrip = () =>
        {
            title.Text = Lang.Title(D);
            category.Text = D.Collection == "Tactile" ? L("Táctiles", "Tactile", "拟物") : Lang.Category(D.Collection);
            chips.Children.Clear();
            foreach (var color in new[] { D.Color, D.Middle, D.Fill == Fill.Solid ? null : D.End }.OfType<string>().Distinct())
                chips.Children.Add(Gap(Swatch(color, 14), 4));
        };
        refreshStrip();
        return Gap(bar, 16, 0, 16, Orbit ? 16 : 4);
    }

    bool HandleStudioKey(KeyEventArgs e)
    {
        if (busy) return false;
        if (cancelGesture != null)
        {
            if (e.Key == KeyCode.Escape) cancelGesture();
            return true;
        }
        if (closeViewer != null)
        {
            if (e.IsRepeat && e.Key is KeyCode.Space or KeyCode.F) return true;
            if (e.Key is KeyCode.Space or KeyCode.Escape || (e.Key == KeyCode.F && browseViewer == null))
                closeViewer();
            else if (e.Key is KeyCode.Left or KeyCode.Right && browseViewer != null)
                browseViewer(e.Key == KeyCode.Left ? -1 : 1);
            else return false;
            return true;
        }
        if (overlay.IsVisible || Keyboard.Modifiers != ModifierKeys.None) return false;
        if (e.IsRepeat && (e.Key == KeyCode.F && InStudio || e.Key == KeyCode.Space && e.OriginalSource is Button { Tag: Design })) return true;
        if (e.OriginalSource is TextBoxBase or PasswordBox or ComboBox || Keyboard.FocusedElement is TextBoxBase) return false;
        if (InStudio && e.Key == KeyCode.F)
        {
            OpenViewer(null);
            return true;
        }
        if (StickersOpen && e.Key == KeyCode.Delete)
        {
            if (!e.IsRepeat) RemoveSticker();
            return true;
        }
        if (!InGallery || e.Key != KeyCode.Space) return false;
        if (e.OriginalSource is Button { Tag: Design d }) OpenViewer(d);
        else if (e.OriginalSource == this || e.OriginalSource == gallery) OpenViewer(D);
        else return false;
        return true;
    }

    // Browsing is non-destructive. Only the explicit edit action changes the workspace.
    void OpenViewer(Design? peek)
    {
        if (busy || overlay.IsVisible) return;
        bool focus = peek == null;
        var previousFocus = Keyboard.FocusedElement as UIElement;
        var designs = focus ? [] : tiles.Where(pair => pair.Value.IsVisible).Select(pair => pair.Key).ToList();
        if (!focus && !designs.Contains(peek!))
        {
            if (designs.Count == 0) designs.Add(peek!);
            else peek = designs[0];
        }
        int index = focus ? 0 : designs.IndexOf(peek!);
        var current = peek ?? D;
        var frame = new DockPanel { Background = C(BlackCanvas ? "Rail" : "Canvas"), LastChildFill = true };
        AutomationProperties.SetAutomationId(frame, focus ? "FocusView" : "QuickLookView");
        var art = Pic(Painter.Draw(current, focus ? StudioResolution : 768), CanvasPixels);
        var board = new Grid { Width = CanvasPixels, Height = CanvasPixels, Children = { art } };
        var stage = new Viewbox { Child = board, MaxWidth = 850, MaxHeight = 850 };
        var oldCanvas = canvasPreview;
        var oldRefresh = refreshCanvas;
        var count = T("", 13, "Muted", true);
        if (focus)
        {
            canvasPreview = art;
            refreshCanvas = studioTool is 1 or 4 or PhotoTool ? AttachHandles(board, art) : null;
            if (studioTool == PhotoTool) refreshCanvas += AttachPhoto(board, art);
            if (InAtelier && studioTool == 0 && editAxis && D.Fill == Fill.Linear && !D.FullImage)
            {
                var draw = AttachGradient(board, art, count);
                refreshCanvas = () => draw(true);
            }
            refreshCanvas?.Invoke();
        }
        void Exit()
        {
            cancelGesture?.Invoke();
            closeViewer = null; browseViewer = null;
            if (focus)
            {
                canvasPreview = oldCanvas;
                refreshCanvas = oldRefresh;
                if (oldCanvas != null) oldCanvas.Source = Painter.Draw(D, StudioResolution);
                refreshCanvas?.Invoke();
            }
            overlay.Visibility = Visibility.Collapsed;
            overlay.Child = null;
            if (IsActive)
            {
                if (previousFocus is { IsVisible: true, IsEnabled: true }) previousFocus.Focus();
                else Focus();
            }
        }
        closeViewer = Exit;
        var close = Key("\uE8BB", focus ? L("Salir del enfoque", "Exit focus", "退出专注模式") : L("Cerrar", "Close"), Exit);
        AutomationProperties.SetAutomationId(close, "ExitViewer");
        frame.Children.Add(Docked(Gap(Split(count, close), 30, 18, 22), Dock.Top));
        if (!focus)
        {
            var title = T("", 22, "Text", true);
            title.TextAlignment = TextAlignment.Center;
            var edit = ActionButton(Pages[3], "\uE70F", () => { Exit(); vm.Edit(current); Navigate(3); }, true);
            edit.HorizontalAlignment = HorizontalAlignment.Center;
            frame.Children.Add(Docked(Gap(Stack(title, Gap(edit, 0, 16)), 20, 0, 20, 32), Dock.Bottom));
            void Browse(int delta)
            {
                index = (index + delta + designs.Count) % designs.Count;
                current = designs[index];
                count.Text = $"{index + 1}  /  {designs.Count}";
                title.Text = Lang.Title(current);
                art.Source = Painter.Draw(current, 768);
                if (delta != 0) Motion.Enter(art);
            }
            browseViewer = Browse;
            Browse(0);
            if (designs.Count > 1)
            {
                frame.Children.Add(Docked(Gap(Key("\uE76B", L("Diseño anterior", "Previous design", "上一个设计"), () => Browse(-1)), 26), Dock.Left));
                frame.Children.Add(Docked(Gap(Key("\uE76C", L("Diseño siguiente", "Next design", "下一个设计"), () => Browse(1)), 0, 0, 26), Dock.Right));
            }
        }
        frame.Children.Add(Gap(stage, 24, 0, 24, focus ? 48 : 12));
        overlay.Child = frame;
        overlay.Visibility = Visibility.Visible;
        KeyboardNavigation.SetTabNavigation(frame, KeyboardNavigationMode.Cycle);
        Motion.Enter(stage);
        if (IsActive) close.Focus();
    }
}
