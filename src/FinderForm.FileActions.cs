using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

namespace LiteFinder
{
    public partial class FinderForm
    {
        private List<int> GetSelectedIndices()
        {
            List<int> indices = new List<int>(_selected);
            indices.Sort();
            return indices;
        }

        private string[] SelectedItemPaths()
        {
            List<int> indices = GetSelectedIndices();
            List<string> paths = new List<string>();
            foreach (int index in indices)
            {
                if (index >= 0 && index < _items.Count) paths.Add(_items[index].FullPath);
            }
            return paths.ToArray();
        }

        private void CopySelected(bool move)
        {
            string[] paths = SelectedItemPaths();
            if (paths.Length == 0) return;
            if (!FileOps.SetClipboardFiles(paths, move))
            {
                ShowToast(L.T("Copy failed; clipboard unavailable", "复制失败，剪贴板不可用"));
                return;
            }
            ShowToast(move
                ? L.F("Cut {0} items", "已剪切 {0} 个项目", paths.Length)
                : L.F("Copied {0} items", "已复制 {0} 个项目", paths.Length));
        }

        private void CopySelectedPaths()
        {
            string[] paths = SelectedItemPaths();
            if (paths.Length == 0) return;
            try
            {
                Clipboard.SetText(string.Join("\r\n", paths));
                ShowToast(paths.Length == 1
                ? L.T("Path copied", "已复制路径")
                : L.F("{0} paths copied", "已复制 {0} 个路径", paths.Length));
            }
            catch
            {
                ShowToast(L.T("Copy failed", "复制失败"));
            }
        }

        private void PasteItems()
        {
            if (_currentPath == null) return;
            bool move;
            string[] sources = FileOps.GetClipboardFiles(out move);
            if (sources.Length == 0)
            {
                ShowToast(L.T("No files in the clipboard to paste", "剪贴板里没有可粘贴的文件"));
                return;
            }
            bool ok = FileOps.CopyOrMove(sources, _currentPath, move, Handle);
            if (ok && move) FileOps.ClearClipboardFiles();
            ShowToast(ok ? (move ? L.T("Moved", "已移动") : L.T("Pasted", "已粘贴")) : L.T("Paste failed", "粘贴失败"));
            Reload();
        }

        private void DeleteSelected()
        {
            string[] paths = SelectedItemPaths();
            if (paths.Length == 0) return;
            string message;
            if (paths.Length == 1)
            {
                string name = Path.GetFileName(paths[0]);
                if (string.IsNullOrEmpty(name)) name = paths[0];
                message = L.F("Move “{0}” to the Recycle Bin?", "确定将「{0}」移到回收站吗？", name);
            }
            else
            {
                message = L.F("Move {0} selected items to the Recycle Bin?", "确定将选中的 {0} 个项目移到回收站吗？", paths.Length);
            }
            if (!ConfirmDialog.Ask(this, L.T("Move to Recycle Bin", "移到回收站"), message,
                L.T("Move to Recycle Bin", "移到回收站"), S)) return;

            bool ok = FileOps.DeleteFiles(paths, Handle, false);
            if (ok)
            {
                ShowToast(L.F("Deleted {0} items", "已删除 {0} 个项目", paths.Length));
            }
            else
            {
                ShowToast(L.T("Delete failed", "删除失败"));
            }
            Reload();
        }

        private void NewFolderHere()
        {
            if (_currentPath == null) return;
            string path = FileOps.CreateFolder(_currentPath);
            if (path == null)
            {
                ShowToast(L.T("Could not create a folder", "无法新建文件夹"));
                return;
            }
            _pendingSelectPath = path;
            _pendingRename = true;
            ShowToast(L.T("Folder created", "已新建文件夹"));
            Reload();
        }
    }
}