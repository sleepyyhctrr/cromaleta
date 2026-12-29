using System.Windows.Automation;
using Studio.Core;
using Studio.Updates;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace Studio.App;

internal partial class MainWindow
{
    readonly DispatcherTimer updateTimer = new() { Interval = TimeSpan.FromHours(12) };
    internal UpdateChecker Checker { get; set; } = new();
    internal VersionStore Delivery { get; set; } = VersionStore.Local;
    CancellationTokenSource? checking;
    ReleaseInfo? latest;
    DateTime? lastCheck;
    bool checkFailed;
    Button? versionBadge;
    StackPanel? updatePanel;

    internal void StartUpdates()
    {
        if (Installation.IsPackaged) return;
        updateTimer.Tick += (_, _) => CheckUpdates(true);
        Closed += (_, _) => { checking?.Cancel(); updateTimer.Stop(); };
        if (vm.Prefs.AutoUpdates && vm.RecoveryMessage == null)
        {
            updateTimer.Start();
            Dispatcher.BeginInvoke(() => CheckUpdates(true), DispatcherPriority.ApplicationIdle);
        }
    }

    Button UpdateBadge()
    {
        versionBadge = B("", () => Navigate(7), bg: "Tint");
        versionBadge.Padding = new Thickness(10, 4, 10, 4);
        versionBadge.Margin = M(0, 0, 10);
        UpdateBadgeText();
        return versionBadge;
    }
    void UpdateBadgeText()
    {
        if (versionBadge == null) return;
        versionBadge.Visibility = latest?.IsNewer == true ? Visibility.Visible : Visibility.Collapsed;
        var text = L("Actualización", "Update") + "  " + latest?.Tag;
        versionBadge.Content = H(I("\uE898", 12, "Accent"), Gap(T(text, 12, "Accent", true), 6));
        AutomationProperties.SetName(versionBadge, text);
    }

    void UpdateSection(StackPanel panel)
    {
        updatePanel = Stack();
        panel.Children.Add(Box(updatePanel, "Card", 16));
        PaintUpdate();
    }

    void PaintUpdate()
    {
        UpdateBadgeText();
        if (page != 7 || updatePanel == null) return;
        var view = updatePanel.Children;
        view.Clear();
        if (Installation.IsPackaged)
        {
            var storeTitle = T("Cromaleta  " + UpdateChecker.CurrentVersion, 16, "Text", true);
            var storeSub = T("Windows x64", 12, "Muted", true);
            view.Add(Split(Gap(Pic(App.Logo, 52), 0, 0, 12), Stack(storeTitle, Gap(storeSub, 0, 2)), Dock.Left));
            return;
        }
        bool available = latest?.IsNewer == true;
        var title = T("Cromaleta  " + UpdateChecker.CurrentVersion, 16, "Text", true);
        string subtitle = checking != null ? L("Buscando actualizaciones…", "Checking for updates…")
            : available ? L($"Disponible · {latest!.Tag}", $"Available · {latest!.Tag}", $"有新版本 · {latest!.Tag}")
            : checkFailed ? L("Sin conexión al servicio de versiones", "Update service unavailable")
            : lastCheck != null ? L($"Al día · comprobado a las {lastCheck:t}", $"Up to date · checked at {lastCheck:t}", $"已是最新版本 · 上次检查时间 {lastCheck:t}")
            : L("Canal estable · Windows x64", "Stable channel · Windows x64");
        var status = T(subtitle, 12, available ? "Accent" : checkFailed ? "Muted" : lastCheck != null ? "Good" : "Muted", true);
        status.TextWrapping = TextWrapping.Wrap;
        var details = Stack(title, Gap(status, 0, 2));
        var icon = Pic(App.Logo, 52);
        var check = ActionButton(L("Buscar ahora", "Check now"), "\uE72C", () => CheckUpdates(false));
        check.IsEnabled = checking == null;
        view.Add(Split(Split(Gap(icon, 0, 0, 12), details, Dock.Left), Gap(check, 8)));
        if (checking != null)
            view.Add(Gap(new ProgressBar { Height = 3, IsIndeterminate = true, Foreground = C("Accent"), Background = C("Line") }, 0, 12));
        if (available)
        {
            var release = latest!;
            if (release.Notes.Length > 0)
            {
                view.Add(Heading(L("Novedades", "What’s new")));
                var changes = Stack();
                foreach (string line in release.Notes.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Take(24))
                {
                    bool heading = line.StartsWith('#');
                    string clean = line.TrimStart('#', ' ').Replace("**", "").Replace("`", "");
                    if (clean.StartsWith("- ", StringComparison.Ordinal) || clean.StartsWith("* ", StringComparison.Ordinal))
                        clean = "•  " + clean[2..];
                    var text = Body(clean);
                    if (heading) { text.Foreground = C("Text"); text.FontWeight = FontWeights.SemiBold; }
                    changes.Children.Add(Gap(text, 0, 0, 0, 4));
                }
                var notes = Scroll(changes);
                notes.MaxHeight = 126;
                view.Add(notes);
            }
            if (release.Asset != null && Delivery.Packaged)
                view.Add(Gap(ActionButton(L($"Actualizar a {release.Tag}", $"Update to {release.Tag}", $"更新到 {release.Tag}") +
                    $"   ·   {release.Asset.Size / 1048576d:N1} MiB", "\uE898", () => ConfirmUpdate(release), true), 0, 14));
            else view.Add(Gap(Body(release.Asset == null
                ? L("El paquete para Windows aún no está listo. Prueba más tarde.", "The Windows package is still being prepared. Try again later.")
                : L("Para instalar actualizaciones abre la edición portable o instalada.", "Open the portable or installed edition to apply updates.")), 0, 12));
            if (release.Asset != null && !Delivery.Packaged && !OperatingSystem.IsWindows())
                view.Add(Gap(ActionButton(L("Abrir la página de descargas", "Open the download page", "打开下载页面"), "\uE774", () => OpenLink(Studio.Core.Feedback.Repository + "/releases/latest"), true), 0, 10));
        }
        else if (checkFailed) view.Add(Gap(Body(L("Puedes seguir trabajando sin conexión y volver a intentarlo después.",
            "Keep working offline and try again later.")), 0, 9));
        view.Add(RuleLine());
        var toggle = Check(L("Buscar actualizaciones automáticamente", "Check for updates automatically"), vm.Prefs.AutoUpdates, on =>
        {
            bool previous = vm.Prefs.AutoUpdates;
            vm.Prefs.AutoUpdates = on;
            try { vm.Save(); }
            catch { vm.Prefs.AutoUpdates = previous; PaintUpdate(); throw; }
            if (on) { updateTimer.Start(); CheckUpdates(true); }
            else { updateTimer.Stop(); checking?.Cancel(); }
        });
        view.Add(toggle);
        view.Add(Gap(Body(L("Consulta GitHub al abrir y cada 12 h con la ventana abierta. Solo descarga cuando tú lo pides.",
            "Checks GitHub on launch and every 12 hours while open. Downloads only on request.")), 0, 6));
        try
        {
            var previous = Delivery.PreviousVersion();
            if (previous != null) view.Add(Gap(ActionButton(L($"Volver a {previous}", $"Return to {previous}", $"回退到 {previous}"), "\uE7A7",
                () => ConfirmUpdate(null)), 0, 10));
        }
        catch (Exception ex) { vm.Engine.History.Log(ex); }
    }

    internal async void CheckUpdates(bool automatic)
    {
        if (checking != null || !IsLoaded || (automatic && !vm.Prefs.AutoUpdates)) return;
        using var request = new CancellationTokenSource();
        checking = request;
        PaintUpdate();
        try
        {
            var result = await Checker.CheckAsync(request.Token);
            if (request.IsCancellationRequested || !IsLoaded) return;
            latest = result; lastCheck = DateTime.Now; checkFailed = false;
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested) { }
        catch (Exception ex)
        {
            checkFailed = true;
            if (!automatic) vm.Engine.History.Log(ex);
        }
        finally { checking = null; if (IsLoaded) PaintUpdate(); }
    }

    void ConfirmUpdate(ReleaseInfo? release)
    {
        if (busy) return;
        var text = release == null
            ? L("Se abrirá la versión anterior guardada en este equipo.", "The previous local version will open.")
            : L("Se descargará el paquete oficial. Cromaleta comprobará su huella SHA-256 y probará el arranque antes de activarlo.",
                "Cromaleta will download the official package, verify its SHA-256 digest and test startup before switching.");
        Modal(release == null ? L("Volver a la versión anterior", "Return to previous version") :
            L($"Instalar {release.Tag}", $"Install {release.Tag}", $"安装 {release.Tag}"),
            Stack(Body(text), Gap(Body(L("Se conservarán tu biblioteca y el historial. Guarda los diseños sin guardar antes de reiniciar.",
                "Your library and history will stay in place. Save any unfinished designs before restarting.") +
                (release != null ? "" : "\n\n" + L("La versión anterior puede no mostrar algunos cambios de carpetas hechos con esta. No se pierden: vuelven al actualizar. Si quieres deshacerlos, hazlo antes.",
                    "The previous version may not show some folder changes made with this one. They are not lost and return when you update. If you want to undo them, do it first.",
                    "旧版本可能不会显示用此版本进行的部分文件夹更改。这些更改不会丢失，更新后会重新出现。如需撤销，请先操作。"))), 0, 12)),
            () => { Dismiss(); ChangeVersion(release); },
            release == null ? L("Volver y reiniciar", "Return and restart") : L("Actualizar y reiniciar", "Update and restart"));
    }
    async void ChangeVersion(ReleaseInfo? release)
    {
        var token = Begin(release == null ? L("Recuperando versión…", "Restoring version…") : L("Descargando…", "Downloading…"), out var bar);
        try
        {
            if (release == null) await Delivery.RollbackAsync(token);
            else
            {
                bar.IsIndeterminate = false; bar.Maximum = 1;
                var progress = new Progress<double>(p =>
                {
                    bar.Value = p;
                    if (bar.Parent is StackPanel panel && panel.Children[0] is TextBlock heading)
                        heading.Text = p >= .90 ? L("Probando el arranque…", "Testing startup…")
                            : p >= .82 ? L("Preparando archivos…", "Preparing files…")
                            : L("Descargando", "Downloading") + $"   {p / .8:P0}";
                });
                await Delivery.InstallAsync(release, progress, token);
            }
            End(); Close();
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception ex)
        {
            vm.Engine.History.Log(ex);
            Alert(Lang.Friendly(ex), true);
        }
        finally { if (busy) End(); }
    }
}
