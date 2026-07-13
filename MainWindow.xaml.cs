using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;
using DesktopGroups.Models;
using Microsoft.Win32;

namespace DesktopGroups;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<FileItem> _items = [];
    private string? _currentFolder;

    public MainWindow()
    {
        InitializeComponent();
        FileListBox.ItemsSource = _items;
    }

    private void ChooseFolder_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "选择分组对应的文件夹",
            Multiselect = false
        };

        if (dialog.ShowDialog(this) == true)
        {
            LoadFolder(dialog.FolderName);
        }
    }

    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        if (_currentFolder is null)
        {
            StatusTextBlock.Text = "请先选择一个文件夹。";
            return;
        }

        LoadFolder(_currentFolder);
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
                FileName = item.FullPath,
                UseShellExecute = true
            });
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                this,
                $"无法打开：{exception.Message}",
                "打开失败",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void LoadFolder(string folderPath)
    {
        try
        {
            var directory = new DirectoryInfo(folderPath);
            var entries = directory
                .EnumerateFileSystemInfos()
                .OrderByDescending(entry => entry is DirectoryInfo)
                .ThenBy(entry => entry.Name, StringComparer.CurrentCultureIgnoreCase)
                .Select(entry => new FileItem
                {
                    Name = entry.Name,
                    FullPath = entry.FullName,
                    IsDirectory = entry is DirectoryInfo
                })
                .ToList();

            _items.Clear();
            foreach (var entry in entries)
            {
                _items.Add(entry);
            }

            _currentFolder = directory.FullName;
            FolderPathTextBox.Text = directory.FullName;
            StatusTextBlock.Text = $"共 {entries.Count} 个项目；双击可打开。";
        }
        catch (Exception exception) when (
            exception is DirectoryNotFoundException
            or UnauthorizedAccessException
            or IOException)
        {
            MessageBox.Show(
                this,
                $"无法读取文件夹：{exception.Message}",
                "读取失败",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }
}
