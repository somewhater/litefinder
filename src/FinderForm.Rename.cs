using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace LiteFinder
{
    public partial class FinderForm
    {
        private void CreateRenameEditor()
        {
            _renameEdit = new TextBox();
            _renameEdit.BorderStyle = BorderStyle.FixedSingle;
            _renameEdit.Font = Theme.Body;
            _renameEdit.BackColor = Color.White;
            _renameEdit.ForeColor = Theme.TextPrimary;
            _renameEdit.Visible = false;
            _renameEdit.KeyDown += RenameEditKeyDown;
            _renameEdit.LostFocus += RenameEditLostFocus;
            _renameEdit.TextChanged += delegate
            {
                if (_renaming) LayoutRenameEditor();
            };
            Controls.Add(_renameEdit);
        }

        private void BeginRenameSelected()
        {
            if (_currentPath == null || _loading || _loadError != null) return;
            if (_selected.Count == 0)
            {
                ShowToast(L.T("Select an item to rename first", "请先选择要重命名的项目"));
                return;
            }
            if (_selected.Count > 1)
            {
                ShowToast(L.T("You can only rename one item at a time", "一次只能重命名一个项目"));
                return;
            }

            int index = -1;
            foreach (int value in _selected)
            {
                index = value;
                break;
            }
            if (index < 0 || index >= _items.Count) return;

            if (_addressEditing) EndAddressEdit(false);
            EnsureRowVisible(index);
            RecalcLayout();

            FileItem item = _items[index];
            _renameIndex = index;
            _renaming = true;
            _renameEdit.Text = item.Name;
            _renameEdit.Visible = true;
            LayoutRenameEditor();
            _renameEdit.BringToFront();
            _renameEdit.Focus();

            int dot = item.IsFolder ? -1 : item.Name.LastIndexOf('.');
            if (dot > 0) _renameEdit.Select(0, dot);
            else _renameEdit.SelectAll();
        }

        private void LayoutRenameEditor()
        {
            if (_renameEdit == null) return;
            if (!_renaming || _renameIndex < 0 || _renameIndex >= _items.Count)
            {
                _renameEdit.Visible = false;
                return;
            }
            float s = S;
            float rowTop = _listRect.Y + _renameIndex * _rowHeight - _scroll;
            if (rowTop < _listRect.Y - 2f || rowTop + _rowHeight > _listRect.Bottom + 2f)
            {
                _renameEdit.Visible = false;
                return;
            }
            int x = (int)Math.Round(_listRect.X + 42f * s);
            int maxWidth = Math.Max(80, (int)Math.Round(_nameRight - x));
            int measured;
            using (Graphics graphics = CreateGraphics())
            {
                measured = (int)Math.Ceiling(Theme.Measure(graphics, _renameEdit.Text, Theme.Body)) + Px(20);
            }
            int width = Math.Min(maxWidth, Math.Max(Px(70), measured));
            int y = (int)Math.Round(rowTop + Math.Max(2f, 3f * s));
            int height = Math.Max(18, _rowHeight - Math.Max(4, (int)(5f * s)));
            _renameEdit.Bounds = new Rectangle(x, y, width, height);
            _renameEdit.Visible = true;
        }

        private void RenameEditKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                CommitRename();
            }
            else if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                CancelRename();
            }
        }

        private void RenameEditLostFocus(object sender, EventArgs e)
        {
            if (_renaming) CancelRename();
        }

        private void CancelRename()
        {
            if (!_renaming) return;
            _renaming = false;
            _renameIndex = -1;
            if (_renameEdit != null) _renameEdit.Visible = false;
            Focus();
            Invalidate();
        }

        private void CommitRename()
        {
            if (!_renaming) return;
            int index = _renameIndex;
            string requested = _renameEdit.Text;
            _renaming = false;
            _renameIndex = -1;
            _renameEdit.Visible = false;
            Focus();

            if (index < 0 || index >= _items.Count) return;
            FileItem item = _items[index];
            string newName = requested == null ? string.Empty : requested.Trim();
            if (newName.Length == 0)
            {
                ShowToast(L.T("Name cannot be empty", "名称不能为空"));
                return;
            }
            if (newName == "." || newName == ".." ||
                newName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                ShowToast(L.T("Name contains invalid characters", "名称中包含无效字符"));
                return;
            }
            if (string.Equals(newName, item.Name, StringComparison.Ordinal)) return;

            string directory;
            try
            {
                directory = Path.GetDirectoryName(item.FullPath);
            }
            catch
            {
                ShowToast(L.T("Could not rename", "无法重命名"));
                return;
            }
            if (string.IsNullOrEmpty(directory)) return;
            string target = Path.Combine(directory, newName);

            try
            {
                if (string.Equals(target, item.FullPath, StringComparison.Ordinal)) return;

                if (string.Equals(target, item.FullPath, StringComparison.OrdinalIgnoreCase))
                {
                    // Case-only rename on a case-insensitive file system.
                    string temp = Path.Combine(directory, ".lf-rename-" + Guid.NewGuid().ToString("N"));
                    if (item.IsFolder) Directory.Move(item.FullPath, temp);
                    else File.Move(item.FullPath, temp);
                    try
                    {
                        if (item.IsFolder) Directory.Move(temp, target);
                        else File.Move(temp, target);
                    }
                    catch
                    {
                        try
                        {
                            if (item.IsFolder) Directory.Move(temp, item.FullPath);
                            else File.Move(temp, item.FullPath);
                        }
                        catch
                        {
                        }
                        throw;
                    }
                }
                else
                {
                    if (File.Exists(target) || Directory.Exists(target))
                    {
                        ShowToast(L.T("An item with that name already exists", "已存在同名的项目"));
                        return;
                    }
                    if (item.IsFolder) Directory.Move(item.FullPath, target);
                    else File.Move(item.FullPath, target);
                }

                _pendingSelectPath = target;
                ShowToast(L.T("Renamed", "已重命名"));
                Reload();
            }
            catch
            {
                ShowToast(L.T("Rename failed; the name may be in use", "重命名失败，名称可能已被占用"));
            }
        }
    }
}