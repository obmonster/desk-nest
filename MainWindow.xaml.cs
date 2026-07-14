using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using DeskNest.Models;
using DeskNest.Services;
using Microsoft.Win32;

namespace DeskNest;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<FileItem> _items = [];
    private readonly List<FileSystemWatcher> _watchers = [];
    private readonly DispatcherTimer _refreshTimer;
    private readonly GroupSettings _settings;
    private readonly Action _saveSettings;
    private string _watchSignature = string.Empty;
    private Point _dragStartPoint;
    private double _expandedHeight;
    private bool _isCollapsed;

    public MainWindow()
        : this(new GroupSettings(), static () => { })
    {
    }

    public MainWindow(GroupSettings settings, Action saveSettings)
    {
        _settings = settings;
        _saveSettings = saveSettings;

        InitializeComponent();
        FileListBox.ItemsSource = _items;
        _refreshTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(300)
        };
        _refreshTimer.Tick += RefreshTimer_Tick;
    }

    private void Window_SourceInitialized(object? sender, EventArgs e)
    {
        var handle = new WindowInteropHelper(this).Handle;
        var style = GetWindowLong(handle, GwlExstyle);
        SetWindowLong(handle, GwlExstyle, (style | WsExToolwindow) & ~WsExAppwindow);
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        GroupNameTextBox.Text = string.IsNullOrWhiteSpace(_settings.Name)
            ? "新分组"
            : _settings.Name;
        ToolTip = _settings.FolderPath;

        Width = ClampDimension(_settings.Width, MinWidth, SystemParameters.WorkArea.Width, 570);
        _expandedHeight = ClampDimension(
            _settings.ExpandedHeight,
            90,
            SystemParameters.WorkArea.Height,
            280);
        Height = _settings.IsCollapsed
            ? 32
            : ClampDimension(_settings.Height, 90, SystemParameters.WorkArea.Height, _expandedHeight);

        if (IsVisiblePosition(_settings.Left, _settings.Top, Width, Height))
        {
            Left = _settings.Left;
            Top = _settings.Top;
        }

        SetCollapsed(_settings.IsCollapsed, captureHeight: false);
        LoadItems();
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        _refreshTimer.Stop();
        DisposeWatchers();
        UpdateSettingsFromWindow();
        _saveSettings();
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            ToggleCollapse();
        }
        else if (e.LeftButton == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void GroupNameTextBox_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!GroupNameTextBox.IsReadOnly)
        {
            return;
        }

        if (e.ClickCount == 2)
        {
            ToggleCollapse();
        }
        else if (e.LeftButton == MouseButtonState.Pressed)
        {
            DragMove();
        }

        e.Handled = true;
    }

    private void GroupNameTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is Key.Enter or Key.Escape)
        {
            CommitGroupName();
            Keyboard.ClearFocus();
            e.Handled = true;
        }
    }

    private void GroupNameTextBox_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        CommitGroupName();
    }

    private void RenameGroup_Click(object sender, RoutedEventArgs e)
    {
        GroupNameTextBox.IsReadOnly = false;
        GroupNameTextBox.Focus();
        GroupNameTextBox.SelectAll();
    }

    private void CommitGroupName()
    {
        if (string.IsNullOrWhiteSpace(GroupNameTextBox.Text))
        {
            GroupNameTextBox.Text = "新分组";
        }

        GroupNameTextBox.IsReadOnly = true;
        _settings.Name = GroupNameTextBox.Text.Trim();
        _saveSettings();
    }

    private void ChooseFolder_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "选择分组显示的文件夹",
            Multiselect = false
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        _settings.FolderPath = dialog.FolderName;
        _settings.Kind = GroupKind.All;
        _settings.PinnedItems.Clear();
        _settings.ItemOrder.Clear();
        ToolTip = _settings.FolderPath;
        LoadItems();
        _saveSettings();
    }

    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        LoadItems();
    }

    private void Collapse_Click(object sender, RoutedEventArgs e)
    {
        ToggleCollapse();
    }

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        Application.Current.Shutdown();
    }

    private void GroupContextMenu_Opened(object sender, RoutedEventArgs e)
    {
        RemovePinnedMenuItem.IsEnabled = FileListBox.SelectedItem is FileItem selectedItem
            && _settings.PinnedItems.Contains(selectedItem.FullPath, StringComparer.OrdinalIgnoreCase);
        CollapseMenuItem.Header = _isCollapsed ? "展开" : "折叠";
    }

    private void ToggleCollapse()
    {
        SetCollapsed(!_isCollapsed);
        UpdateSettingsFromWindow();
        _saveSettings();
    }

    private void SetCollapsed(bool collapse, bool captureHeight = true)
    {
        if (_isCollapsed == collapse)
        {
            return;
        }

        if (collapse)
        {
            if (captureHeight)
            {
                _expandedHeight = Math.Max(ActualHeight, 90);
            }

            MinHeight = 32;
            Height = 32;
            ResizeMode = ResizeMode.NoResize;
        }
        else
        {
            MinHeight = 90;
            Height = Math.Max(_expandedHeight, 90);
            ResizeMode = ResizeMode.CanResizeWithGrip;
        }

        _isCollapsed = collapse;
    }

    private void FileListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (FileListBox.SelectedItem is not FileItem item)
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = item.LaunchFileName ?? item.FullPath,
                Arguments = item.LaunchArguments ?? string.Empty,
                UseShellExecute = true
            });
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, $"无法打开：{exception.Message}", "打开失败");
        }
    }

    private void FileListBox_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragStartPoint = e.GetPosition(FileListBox);
    }

    private void FileListBox_PreviewMouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (ItemsControl.ContainerFromElement(FileListBox, e.OriginalSource as DependencyObject)
            is ListBoxItem item)
        {
            item.IsSelected = true;
        }
    }

    private void FileListBox_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed
            || FileListBox.SelectedItem is not FileItem item)
        {
            return;
        }

        var currentPosition = e.GetPosition(FileListBox);
        if (Math.Abs(currentPosition.X - _dragStartPoint.X) < SystemParameters.MinimumHorizontalDragDistance
            && Math.Abs(currentPosition.Y - _dragStartPoint.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        var data = new DataObject();
        data.SetData(DragPayloadFormat, new DeskNestDragPayload(_settings.Id, item.FullPath));
        if (File.Exists(item.FullPath) || Directory.Exists(item.FullPath))
        {
            data.SetData(DataFormats.FileDrop, new[] { item.FullPath });
        }

        DragDrop.DoDragDrop(FileListBox, data, DragDropEffects.Copy | DragDropEffects.Link);
    }

    private void Window_PreviewDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DragPayloadFormat)
            || e.Data.GetDataPresent(DataFormats.FileDrop)
                ? DragDropEffects.Link
                : DragDropEffects.None;
        e.Handled = true;
    }

    private void Window_PreviewDrop(object sender, DragEventArgs e)
    {
        var targetIndex = GetDropIndex(e.OriginalSource as DependencyObject);

        if (e.Data.GetDataPresent(DragPayloadFormat)
            && e.Data.GetData(DragPayloadFormat) is DeskNestDragPayload payload)
        {
            if (payload.GroupId == _settings.Id)
            {
                MoveItem(payload.ItemPath, targetIndex);
            }
            else
            {
                AddPinnedItems([payload.ItemPath], targetIndex);
            }

            e.Effects = DragDropEffects.Link;
            e.Handled = true;
            return;
        }

        if (e.Data.GetData(DataFormats.FileDrop) is string[] paths)
        {
            AddPinnedItems(paths, targetIndex);
            e.Effects = DragDropEffects.Link;
        }

        e.Handled = true;
    }

    private void RemovePinned_Click(object sender, RoutedEventArgs e)
    {
        if (FileListBox.SelectedItem is not FileItem item)
        {
            return;
        }

        _settings.PinnedItems.RemoveAll(path => PathsEqual(path, item.FullPath));
        _settings.ItemOrder.RemoveAll(path => PathsEqual(path, item.FullPath));
        LoadItems();
        _saveSettings();
    }

    private int GetDropIndex(DependencyObject? source)
    {
        if (source is not null
            && ItemsControl.ContainerFromElement(FileListBox, source) is ListBoxItem item
            && item.DataContext is FileItem targetItem)
        {
            return _items.IndexOf(targetItem);
        }

        return _items.Count;
    }

    private void MoveItem(string itemPath, int targetIndex)
    {
        var sourceIndex = -1;
        for (var index = 0; index < _items.Count; index++)
        {
            if (PathsEqual(_items[index].FullPath, itemPath))
            {
                sourceIndex = index;
                break;
            }
        }

        if (sourceIndex < 0 || _items.Count == 0)
        {
            return;
        }

        targetIndex = Math.Clamp(targetIndex, 0, _items.Count - 1);
        if (sourceIndex != targetIndex)
        {
            _items.Move(sourceIndex, targetIndex);
        }

        SaveItemOrder();
    }

    private void AddPinnedItems(IEnumerable<string> paths, int targetIndex)
    {
        var validPaths = paths
            .Where(path => File.Exists(path) || Directory.Exists(path))
            .Select(Path.GetFullPath)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (validPaths.Count == 0)
        {
            return;
        }

        foreach (var path in validPaths)
        {
            if (!_settings.PinnedItems.Contains(path, StringComparer.OrdinalIgnoreCase))
            {
                _settings.PinnedItems.Add(path);
            }
        }

        LoadItems();
        foreach (var path in validPaths)
        {
            MoveItem(path, targetIndex++);
        }

        SaveItemOrder();
    }

    private void SaveItemOrder()
    {
        _settings.ItemOrder = _items
            .Select(item => item.FullPath)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        _saveSettings();
    }

    private void RefreshTimer_Tick(object? sender, EventArgs e)
    {
        _refreshTimer.Stop();
        LoadItems();
    }

    private void LoadItems()
    {
        var entries = MergePinnedItems(GroupContentService.Discover(_settings));

        _items.Clear();
        foreach (var entry in entries)
        {
            _items.Add(entry);
        }

        EmptyStateTextBlock.Visibility = entries.Count == 0
            ? Visibility.Visible
            : Visibility.Collapsed;
        EmptyStateTextBlock.Text = entries.Count == 0
            ? "暂无项目\n可从桌面或资源管理器拖入"
            : string.Empty;
        WatchSources(GroupContentService.GetSources(_settings));
    }

    private IReadOnlyList<FileItem> MergePinnedItems(IEnumerable<FileItem> discoveredItems)
    {
        var items = new Dictionary<string, FileItem>(StringComparer.OrdinalIgnoreCase);
        foreach (var item in discoveredItems)
        {
            items.TryAdd(item.FullPath, item);
        }

        foreach (var path in _settings.PinnedItems)
        {
            var item = CreatePinnedItem(path);
            if (item is not null)
            {
                items.TryAdd(item.FullPath, item);
            }
        }

        var order = _settings.ItemOrder
            .Select((path, index) => new { path, index })
            .GroupBy(pair => pair.path, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First().index, StringComparer.OrdinalIgnoreCase);

        return items.Values
            .Select(item => new
            {
                Item = item,
                Order = order.TryGetValue(item.FullPath, out var index) ? index : int.MaxValue
            })
            .OrderBy(pair => pair.Order)
            .ThenByDescending(pair => pair.Order == int.MaxValue && pair.Item.IsDirectory)
            .ThenBy(pair => pair.Item.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .Select(pair => pair.Item)
            .ToList();
    }

    private static FileItem? CreatePinnedItem(string path)
    {
        FileSystemInfo? entry = Directory.Exists(path)
            ? new DirectoryInfo(path)
            : File.Exists(path)
                ? new FileInfo(path)
                : null;
        return entry is null
            ? null
            : new FileItem
            {
                Name = entry.Name,
                FullPath = entry.FullName,
                IsDirectory = entry is DirectoryInfo,
                Icon = ShellIconService.GetIcon(entry.FullName)
            };
    }

    private void WatchSources(IEnumerable<GroupSource> sources)
    {
        var availableSources = sources
            .Where(source => Directory.Exists(source.Path))
            .DistinctBy(source => source.Path, StringComparer.OrdinalIgnoreCase)
            .ToList();
        var signature = string.Join(
            "|",
            availableSources
                .OrderBy(source => source.Path, StringComparer.OrdinalIgnoreCase)
                .Select(source => source.Path));
        if (_watchSignature == signature && _watchers.Count > 0)
        {
            return;
        }

        DisposeWatchers();
        foreach (var source in availableSources)
        {
            FileSystemWatcher? watcher = null;
            try
            {
                watcher = new FileSystemWatcher(source.Path)
                {
                    IncludeSubdirectories = false,
                    NotifyFilter = NotifyFilters.FileName
                        | NotifyFilters.DirectoryName
                        | NotifyFilters.LastWrite
                        | NotifyFilters.Size
                };
                watcher.Created += Source_Changed;
                watcher.Changed += Source_Changed;
                watcher.Deleted += Source_Changed;
                watcher.Renamed += Source_Changed;
                watcher.EnableRaisingEvents = true;
                _watchers.Add(watcher);
            }
            catch (Exception exception) when (
                exception is ArgumentException
                or FileNotFoundException
                or UnauthorizedAccessException
                or IOException)
            {
                watcher?.Dispose();
            }
        }

        _watchSignature = signature;
    }

    private void Source_Changed(object sender, FileSystemEventArgs e)
    {
        if (!Dispatcher.HasShutdownStarted)
        {
            _ = Dispatcher.InvokeAsync(() =>
            {
                _refreshTimer.Stop();
                _refreshTimer.Start();
            });
        }
    }

    private void DisposeWatchers()
    {
        foreach (var watcher in _watchers)
        {
            watcher.EnableRaisingEvents = false;
            watcher.Dispose();
        }

        _watchers.Clear();
        _watchSignature = string.Empty;
    }

    private void UpdateSettingsFromWindow()
    {
        _settings.Name = string.IsNullOrWhiteSpace(GroupNameTextBox.Text)
            ? "新分组"
            : GroupNameTextBox.Text.Trim();
        _settings.Left = Left;
        _settings.Top = Top;
        _settings.Width = ActualWidth;
        _settings.Height = _isCollapsed ? 32 : ActualHeight;
        _settings.ExpandedHeight = _expandedHeight;
        _settings.IsCollapsed = _isCollapsed;
    }

    private static bool PathsEqual(string left, string right)
    {
        return string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
    }

    private static double ClampDimension(double value, double minimum, double maximum, double fallback)
    {
        if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0)
        {
            return fallback;
        }

        return Math.Clamp(value, minimum, Math.Max(minimum, maximum));
    }

    private static bool IsVisiblePosition(double left, double top, double width, double height)
    {
        var workArea = SystemParameters.WorkArea;
        const double visibleMargin = 48;
        return left < workArea.Right - visibleMargin
            && left + width > workArea.Left + visibleMargin
            && top < workArea.Bottom - visibleMargin
            && top + height > workArea.Top + visibleMargin;
    }

    private const int GwlExstyle = -20;
    private const int WsExAppwindow = 0x00040000;
    private const int WsExToolwindow = 0x00000080;
    private const string DragPayloadFormat = "DeskNest.ItemReference";

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr windowHandle, int index);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr windowHandle, int index, int value);
}
