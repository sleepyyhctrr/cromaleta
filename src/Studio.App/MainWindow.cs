using System.Windows;
using System.Windows.Controls;
using System.Windows.Shell;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Studio.Art;
using Studio.Core;
using System.IO;
using Microsoft.Win32;
using System.Runtime.InteropServices;
using KeyCode = System.Windows.Input.Key;

namespace Studio.App;

internal partial class MainWindow : Window
{
    readonly Workspace vm;
    Design D => vm.Current;
    bool En => vm.En;
    string L(string es, string en) => vm.Tr(es, en);
    string[] Pages => En ? ["Home", "My folders", "Library", "Design studio", "Presets", "Smart rules", "History", "Settings"]
        : ["Inicio", "Mis carpetas", "Biblioteca", "Estudio de diseño", "Presets", "Reglas inteligentes", "Historial", "Ajustes"];
    static readonly string[] glyphs = ["\uE80F", "\uE8B7", "\uE8F1", "\uE790", "\uE74E", "\uE945", "\uE81C", "\uE713"];
    int page = 2, collection = -1;
    bool stars = false;
    string search = "";
    Border rail = new(), center = new(), inspector = new(), overlay = new(), toast = new();
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(4) };
    ScrollViewer? galleryScroll;
    WrapPanel? gallery;
    TextBox? searchBox;
    TextBlock? total;
    Button? gridButton, listButton;
    readonly Dictionary<Design, Button> tiles = [];
    readonly Dictionary<Design, Border> marks = [];
    CancellationTokenSource? active;
    bool busy => active != null;
    static readonly string[] Collections = [.. Catalog.All.Select(d => d.Collection).Distinct()
        .OrderBy(c => c == "Craft" ? 0 : c == "Elemental" ? 1 : 2)];
    string[] Selected => vm.Folders.Where(vm.Checked.Contains).ToArray();
    bool HasAssignments => vm.Assigned.Count > 0 && vm.Checked.Overlaps(vm.Assigned.Keys);
    TextBlock? railCount;
    static readonly FontFamily Face = new("Segoe UI Variable Text, Segoe UI");

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(nint hwnd, int attribute, ref int value, int size);

    public MainWindow(Workspace model)
    {
        vm = model;
        Title = "Cromaleta";
        Icon = App.Logo;
        FontFamily = Face; FontSize = 13;
        MinWidth = 980; MinHeight = 640;
        Width = Math.Min(1376, SystemParameters.WorkArea.Width * .94);
        Height = Math.Min(876, SystemParameters.WorkArea.Height * .94);
        if (SystemParameters.WorkArea.Width < MinWidth || SystemParameters.WorkArea.Height < MinHeight)
        {
            MinWidth = Math.Min(960, SystemParameters.WorkArea.Width);
            MinHeight = Math.Min(600, SystemParameters.WorkArea.Height);
        }
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        WindowChrome.SetWindowChrome(this, new WindowChrome
        {
            CaptionHeight = 0,
            GlassFrameThickness = new Thickness(0),
            ResizeBorderThickness = new Thickness(5),
            UseAeroCaptionButtons = false,
            CornerRadius = new CornerRadius(0)
        });
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;
        AllowDrop = true;
        PreviewDragOver += (_, e) => { e.Effects = !busy && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; };
        Drop += (_, e) =>
        {
            if (e.Data.GetData(DataFormats.FileDrop) is not string[] paths || busy || overlay.IsVisible) return;
            if (paths.Length == 1 && File.Exists(paths[0])) Import(paths[0]);
            else AddFolders(paths);
        };
        Closing += (_, e) => { if (busy) { active!.Cancel(); e.Cancel = true; } };
        PreviewKeyDown += Shortcuts;
        StateChanged += (_, _) => { if (Content is Grid grid) grid.Margin = new Thickness(WindowState == WindowState.Maximized ? 7 : 0); };
        SourceInitialized += (_, _) => Frame();
        timer.Tick += (_, _) => { timer.Stop(); toast.Visibility = Visibility.Collapsed; };
        Design last = D;
        vm.PropertyChanged += (_, _) =>
        {
            UpdateSelection();
            var preview = Painter.Draw(D, 256);
            if (canvasPreview != null) canvasPreview.Source = preview;
            foreach (var sample in samples) sample.Source = Painter.Draw(D, (int)sample.Width);
            var previous = inspectorArt?.Source;
            foreach (var (icon, label) in sharedRows)
            {
                icon.Source = preview;
                label.Text = D.Title(En);
            }
            UpdateInspector(preview);
            if (previous != null && ghostArt != null && (last.Color != D.Color || last.End != D.End || last.Middle != D.Middle ||
                last.Ink != D.Ink || last.Symbol != D.Symbol || last.Shape != D.Shape || last.Finish != D.Finish ||
                last.Texture != D.Texture || last.Image != D.Image || last.GlyphStyle != D.GlyphStyle))
                Motion.Blend(ghostArt, previous);
            last = D;
        };
        RefreshAll();
        Loaded += (_, _) =>
        {
            if (vm.RecoveryMessage != null) Alert(vm.RecoveryMessage, true);
            if (vm.Engine.History.List().Any(e => e.State is Phase.Pending or Phase.Restoring))
            {
                Navigate(6);
                Alert(L("Hay operaciones interrumpidas. Revisa el historial.", "Interrupted operations. Review your history."), true);
            }
        };
    }

    void Frame()
    {
        var handle = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        int dark = App.Dark ? 1 : 0;
        if (handle == 0) return;
        DwmSetWindowAttribute(handle, 20, ref dark, sizeof(int));
        int round = 2; // DWMWCP_ROUND
        DwmSetWindowAttribute(handle, 33, ref round, sizeof(int));
    }

    public void RefreshAll()
    {
        Frame(); Background = C("Canvas"); Foreground = C("Text");
        var root = new Grid { Margin = new Thickness(WindowState == WindowState.Maximized ? 7 : 0) };
        var layout = new Grid();
        bool compact = false;
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(204) });
        layout.ColumnDefinitions.Add(new ColumnDefinition());
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(313) });
        rail = Box(null, "Rail", 0, false, 0); rail.BorderThickness = M(0, 0, 1);
        center = Box(null, "Canvas", 0, false, 0);
        inspector = Box(null, "Panel", 0, false, 0); inspector.BorderThickness = M(1);
        Grid.SetColumn(center, 1); Grid.SetColumn(inspector, 2);
        layout.Children.Add(rail); layout.Children.Add(center); layout.Children.Add(inspector);
        void Adapt()
        {
            layout.ColumnDefinitions[0].Width = new GridLength(ActualWidth < 1140 ? 178 : 204);
            layout.ColumnDefinitions[2].Width = new GridLength(ActualWidth < 1140 ? 282 : 313);
        }
        layout.SizeChanged += (_, _) =>
        {
            Adapt();
            if (overlay.Child is FrameworkElement card && !busy) card.MaxHeight = Math.Max(340, ActualHeight - 60);
            bool narrow = ActualHeight <= 730;
            if (compact != narrow) { compact = narrow; BuildRail(); BuildInspector(); }
        };
        var body = new DockPanel();
        body.Children.Add(Docked(TitleBar(), Dock.Top));
        body.Children.Add(layout);
        root.Children.Add(body);
        overlay = new Border { Background = new SolidColorBrush(Color.FromArgb(155, 5, 6, 14)), Visibility = Visibility.Collapsed };
        root.Children.Add(overlay);
        toast = Box(null, "Field", 13); toast.HorizontalAlignment = HorizontalAlignment.Center; toast.VerticalAlignment = VerticalAlignment.Bottom;
        toast.Visibility = Visibility.Collapsed; toast.Margin = M(10, 0, 10, 26); toast.MaxWidth = 640;
        root.Children.Add(toast);
        Content = root;
        inspectorKey = null; inspectorArt = null; inspectorUndo = null; inspectorRedo = null;
        BuildRail(); BuildPage(); BuildInspector();
    }

    UIElement TitleBar()
    {
        var brand = H(new Image { Source = App.CompactLogo, Width = 32, Height = 32 }, Gap(T("Cromaleta", 15, "Text", true), 9));
        Button Caption(string glyph, string title, Action run)
        {
            var b = B(I(glyph, 11), run, title);
            b.Width = 38; b.Height = 29; b.Padding = new Thickness(0);
            return b;
        }
        var max = Caption("\uE922", L("Maximizar", "Maximize"), ToggleMax);
        void Sync()
        {
            bool maximized = WindowState == WindowState.Maximized;
            max.Content = I(maximized ? "\uE923" : "\uE922", 11);
            string label = maximized ? L("Restaurar ventana", "Restore window") : L("Maximizar", "Maximize");
            max.ToolTip = label;
            System.Windows.Automation.AutomationProperties.SetName(max, label);
        }
        EventHandler state = (_, _) => Sync();
        max.Loaded += (_, _) => { StateChanged += state; Sync(); };
        max.Unloaded += (_, _) => StateChanged -= state;
        var close = Caption("\uE8BB", L("Cerrar", "Close"), Close);
        close.MouseEnter += (_, _) => { close.Background = C("#C63448"); ((TextBlock)close.Content).Foreground = Brushes.White; };
        close.MouseLeave += (_, _) => { close.Background = Brushes.Transparent; ((TextBlock)close.Content).Foreground = C("Text"); };
        var controls = H(UpdateBadge(), Caption("\uE921", L("Minimizar", "Minimize"), () => WindowState = WindowState.Minimized), max, close);
        var border = Box(Split(Gap(brand, 16), Gap(controls, 0, 0, 9)), "Rail", 0, false, 0);
        border.Height = 46; border.BorderThickness = M(0, 0, 0, 1);
        border.MouseLeftButtonDown += (_, e) => { if (e.ClickCount == 2) ToggleMax(); else if (e.LeftButton == MouseButtonState.Pressed) DragMove(); };
        return border;
    }
    void ToggleMax() => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    void RefreshCount()
    {
        if (railCount == null) return;
        railCount.Text = vm.Checked.Count.ToString();
        railCount.Visibility = vm.Checked.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    void BuildRail()
    {
        railCount = Count(vm.Checked.Count);
        RefreshCount();
        var dock = new DockPanel { Margin = M(12, 18, 12, 16) };
        Button Nav(int index)
        {
            bool on = index == page;
            var text = on ? "Accent" : "Muted";
            var row = H(I(glyphs[index], 16, text), Gap(T(Pages[index], 13, text, on), 10));
            object content = index == 1 ? Split(row, railCount) : row;
            var b = B(content, () => Navigate(index), Pages[index], on ? "Tint" : null);
            b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.Height = 40; b.Margin = M(0, 1, 0, 1); b.Padding = M(10, 5, 7, 5); return b;
        }
        var palette = ActionButton(L("Comandos", "Commands"), "\uE756", Commands);
        palette.Content = Split(H(I("\uE721", 14, "Muted"), Gap(T(L("Buscar", "Search"), 13, "Muted"), 7)), T("Ctrl K", 11, "Muted"));
        palette.HorizontalContentAlignment = HorizontalAlignment.Stretch;
        var nav = Stack(palette);
        for (int i = 0; i < 7; i++)
        {
            if (i == 0 || i == 2 || i == 5) nav.Children.Add(Gap(T(i == 0 ? L("ESPACIO", "WORKSPACE") : i == 2 ? L("CREAR", "CREATE") : L("GESTIÓN", "MANAGE"), 10, "Quiet", true), 11, i == 0 ? 19 : 17, 0, 5));
            nav.Children.Add(Nav(i));
        }
        var bottom = Stack(Nav(7));
        if (ActualHeight > 730 || ActualHeight == 0)
        {
            var prompt = Body(L("Suelta carpetas aquí o elige desde el equipo.", "Drop folders here or browse your computer."));
            var add = B(Stack(Gap(I("\uE8E5", 18, "Accent"), 0, 2, 0, 9), prompt), PickFolders, L("Elegir carpetas", "Choose folders"), "Field");
            add.HorizontalContentAlignment = HorizontalAlignment.Stretch;
            add.BorderBrush = C("Line"); add.Padding = new Thickness(14);
            bottom.Children.Insert(0, Gap(add, 1, 0, 1, 13));
        }
        dock.Children.Add(Docked(bottom, Dock.Bottom)); dock.Children.Add(Scroll(nav)); rail.Child = dock;
    }

    void Navigate(int index)
    {
        page = index;
        search = "";
        if (index == 2) { collection = -1; stars = false; }
        BuildRail(); BuildPage(); RefreshDestination();
        if (page is 2 or 4 && center.Child is DockPanel library) Motion.Enter(library.Children[0], 4);
        else if (center.Child is ScrollViewer { Content: StackPanel { Children.Count: > 0 } content }) Motion.Enter(content.Children[0]);
    }

    void BuildPage()
    {
        sharedRows.Clear();
        gallery = null; tiles.Clear(); marks.Clear(); pending.Clear(); tileEntries.Clear(); emptyState = null; emptyTitle = null; visibleTiles = 0; searchBox = null; canvasPreview = null; samples.Clear();
        if (page == 2 || page == 4) { BuildLibrary(); return; }
        var body = Stack();
        var head = Split(T(Pages[page], 26, "Text", true), Key("\uE74E", L("Guardar preset", "Save preset"), SavePreset));
        body.Children.Add(Gap(head, 0, 0, 0, 13));
        switch (page)
        {
            case 0: Home(body); break;
            case 1: FolderPage(body); break;
            case 3: Editor(body); break;
            case 5: Rules(body); break;
            case 6: History(body); break;
            case 7: Settings(body); break;
        }
        center.Child = Scroll(Gap(body, 24, 20, 24, 26));
    }

    public void Alert(string message, bool error = false)
    {
        var t = Body(message); t.Foreground = C("Text");
        toast.Child = Split(Gap(I(error ? "\uE7BA" : "\uE73E", 17, error ? "Danger" : "Good"), 0, 0, 10), t, Dock.Left);
        toast.Visibility = Visibility.Visible; Motion.Enter(toast, 9); timer.Stop(); timer.Interval = TimeSpan.FromSeconds(error ? 8 : 3); timer.Start();
    }
    void Modal(string title, UIElement body, Action? ok = null, string? yes = null, double width = 465)
    {
        var close = Key("\uE8BB", L("Cerrar", "Close"), CloseModal);
        var dock = new DockPanel { LastChildFill = true };
        dock.Children.Add(Docked(Gap(Split(T(title, 19, "Text", true), close), 0, 0, 0, 13), Dock.Top));
        if (ok != null)
        {
            var buttons = H(B(L("Cancelar", "Cancel"), CloseModal), Gap(ActionButton(yes ?? L("Aceptar", "OK"), "\uE73E", ok, true), 9));
            buttons.HorizontalAlignment = HorizontalAlignment.Right;
            dock.Children.Add(Docked(Gap(buttons, 0, 18), Dock.Bottom));
        }
        dock.Children.Add(Scroll(body));
        var card = Box(dock, "Panel", 21, true, 14); card.Width = width; card.MaxHeight = Math.Max(360, ActualHeight - 88);
        card.VerticalAlignment = VerticalAlignment.Center; card.HorizontalAlignment = HorizontalAlignment.Center;
        overlay.Child = card; overlay.Visibility = Visibility.Visible; KeyboardNavigation.SetTabNavigation(card, KeyboardNavigationMode.Cycle);
        Motion.Enter(card, 7); close.Focus();
    }
    void CloseModal()
    {
        if (overlay.Child is not UIElement card || !card.IsEnabled) return;
        card.IsHitTestVisible = false;
        Motion.Leave(card, () => { if (overlay.Child == card) Dismiss(); });
    }
    void Dismiss() { overlay.Visibility = Visibility.Collapsed; overlay.Child = null; Focus(); }

    void Shortcuts(object sender, KeyEventArgs e)
    {
        if (e.Key == KeyCode.Escape)
        {
            if (busy) active!.Cancel(); else CloseModal();
            return;
        }
        if (busy || overlay.IsVisible || Keyboard.Modifiers != ModifierKeys.Control) return;
        if (Keyboard.FocusedElement is TextBox && e.Key is KeyCode.Z or KeyCode.Y) return;
        switch (e.Key)
        {
            case KeyCode.K: Commands(); break;
            case KeyCode.O: PickFolders(); break;
            case KeyCode.S: SavePreset(); break;
            case KeyCode.I: Import(); break;
            case KeyCode.F: Navigate(2); searchBox?.Focus(); break;
            case KeyCode.Z: Step(false); break;
            case KeyCode.Y: Step(true); break;
            case KeyCode.P: Compare(); break;
            case KeyCode.Q: OpenQuickPaint(); break;
            case KeyCode.Enter: Apply(false); break;
            default: return;
        }
        e.Handled = true;
    }
    void Step(bool next)
    {
        vm.Step(next);
        if (page == 3) RebuildEditor();
    }
    void Commands()
    {
        var input = Field("", L("Buscar una acción", "Find a command"));
        var rows = Stack();
        var items = Pages.Select((label, i) => (label, "", (Action)(() => Navigate(i)))).ToList();
        items.AddRange([(L("Elegir carpetas","Choose folders"),"Ctrl O",PickFolders),(L("Importar imagen","Import image"),"Ctrl I",()=>Import()),
            (L("Guardar preset","Save preset"),"Ctrl S",SavePreset),(L("Vista previa / Explorer","Preview / Explorer"),"Ctrl P",Compare),
            ("Quick Paint","Ctrl Q",OpenQuickPaint),(L("Rueda y paletas","Wheel & palettes"),"",Palettes),
            (L("Cambiar tema global","Change global theme"),"",GlobalTheme),(L("Mis iconos","My icons"),"",OpenPersonal),(L("Auto-carátulas","Auto-covers"),"",AutoCovers),
            (L("Aplicar","Apply"),"Ctrl ↵",()=>Apply(false)),
            (L("Deshacer edición","Undo edit"),"Ctrl Z",()=>Step(false)),(L("Rehacer edición","Redo edit"),"Ctrl Y",()=>Step(true))]);
        void Filter()
        {
            rows.Children.Clear();
            foreach (var (label, hint, act) in items.Where(i => i.Item1.Contains(input.Text, StringComparison.CurrentCultureIgnoreCase)))
            {
                var b = B(Split(T(label), T(hint, 12, "Muted")), () => { Dismiss(); act(); }, label);
                b.HorizontalContentAlignment = HorizontalAlignment.Stretch; rows.Children.Add(b);
            }
        }
        input.TextChanged += (_, _) => Filter();
        input.KeyDown += (_, e) => { if (e.Key == KeyCode.Enter && rows.Children.Count > 0) ((Button)rows.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); };
        Filter(); Modal(L("Comandos", "Commands"), Stack(Gap(input, 0, 0, 0, 10), rows)); input.Focus();
    }
    void OpenQuickPaint()
    {
        if (Selected.Length == 0) { PickFolders(); if (Selected.Length == 0) return; }
        var quick = new QuickWindow(vm, Selected[0], null, false) { Owner = this };
        quick.Closed += (_, _) => { if (page == 6) BuildPage(); };
        quick.ShowDialog();
    }
}
