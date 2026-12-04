using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading;

namespace LiteFinder
{
    public sealed class FileItem
    {
        public string Name;
        public string FullPath;
        public string TypeName;
        public bool IsFolder;
        public long Size;
        public DateTime Modified;
        public Bitmap Icon;
    }

    public sealed class FileLoadResult
    {
        public List<FileItem> Items = new List<FileItem>();
        public string Error;
        public int FolderCount;
        public int FileCount;
    }

    public static class FileLoader
    {
        private static readonly object IconLock = new object();
        private static readonly Dictionary<string, Bitmap> Icons = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
        private static readonly object TypeLock = new object();
        private static readonly Dictionary<string, string> Types = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public static FileLoadResult Load(string path, bool showHidden, CancellationToken token)
        {
            FileLoadResult result = new FileLoadResult();
            try
            {
                DirectoryInfo dir = new DirectoryInfo(path);
                if (!dir.Exists)
                {
                    result.Error = L.T("Folder not found", "文件夹不存在");
                    return result;
                }

                FileSystemInfo[] entries;
                try
                {
                    entries = dir.GetFileSystemInfos();
                }
                catch (Exception ex)
                {
                    result.Error = Friendly(ex);
                    return result;
                }

                foreach (FileSystemInfo info in entries)
                {
                    token.ThrowIfCancellationRequested();
                    FileAttributes attributes;
                    try
                    {
                        attributes = info.Attributes;
                    }
                    catch
                    {
                        continue;
                    }
                    if (!showHidden && (attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0)
                    {
                        continue;
                    }

                    bool isFolder = (attributes & FileAttributes.Directory) != 0;
                    FileItem item = new FileItem();
                    item.Name = info.Name;
                    item.FullPath = info.FullName;
                    item.IsFolder = isFolder;
                    item.Modified = info.LastWriteTime;
                    if (isFolder)
                    {
                        item.TypeName = L.T("Folder", "文件夹");
                        result.FolderCount++;
                    }
                    else
                    {
                        FileInfo file = info as FileInfo;
                        item.Size = file != null ? file.Length : 0;
                        item.TypeName = TypeForPath(item.FullPath);
                        item.Icon = IconForPath(item.FullPath);
                        result.FileCount++;
                    }
                    result.Items.Add(item);
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                result.Error = Friendly(ex);
            }
            return result;
        }

        public static void Sort(List<FileItem> items, string column, bool ascending)
        {
            if (items == null) return;
            items.Sort(delegate(FileItem a, FileItem b)
            {
                if (a.IsFolder != b.IsFolder) return a.IsFolder ? -1 : 1;
                int compare;
                switch (column)
                {
                    case "date":
                        compare = a.Modified.CompareTo(b.Modified);
                        break;
                    case "size":
                        compare = a.Size.CompareTo(b.Size);
                        break;
                    case "type":
                        compare = string.Compare(a.TypeName, b.TypeName, StringComparison.CurrentCultureIgnoreCase);
                        if (compare == 0) compare = string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
                        break;
                    default:
                        compare = string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
                        break;
                }
                if (compare == 0) compare = string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
                return ascending ? compare : -compare;
            });
        }

        private static Bitmap IconForPath(string path)
        {
            string extension = Path.GetExtension(path);
            string key = extension.ToLowerInvariant();
            if (extension.Equals(".exe", StringComparison.OrdinalIgnoreCase) ||
                extension.Equals(".lnk", StringComparison.OrdinalIgnoreCase) ||
                extension.Equals(".ico", StringComparison.OrdinalIgnoreCase) ||
                extension.Equals(".msi", StringComparison.OrdinalIgnoreCase))
            {
                key = path.ToLowerInvariant();
            }
            lock (IconLock)
            {
                Bitmap cached;
                if (Icons.TryGetValue(key, out cached)) return cached;
            }
            Bitmap icon = Native.GetShellIcon(path, true);
            lock (IconLock)
            {
                if (Icons.Count < 400 && !Icons.ContainsKey(key))
                {
                    Icons[key] = icon;
                }
            }
            return icon;
        }

        public static void ClearTypeCache()
        {
            lock (TypeLock)
            {
                Types.Clear();
            }
        }

        private static string TypeForPath(string path)
        {
            if (!L.Chinese) return EnglishTypeName(path);
            string extension = Path.GetExtension(path);
            string key = extension.ToLowerInvariant();
            lock (TypeLock)
            {
                string cached;
                if (Types.TryGetValue(key, out cached)) return cached;
            }
            string name = Native.GetShellTypeName("file" + extension);
            lock (TypeLock)
            {
                Types[key] = name;
            }
            return name;
        }

        private static string EnglishTypeName(string path)
        {
            string extension = Path.GetExtension(path);
            string ext = extension == null ? string.Empty : extension.ToLowerInvariant();
            switch (ext)
            {
                case ".png":
                case ".jpg":
                case ".jpeg":
                case ".gif":
                case ".bmp":
                case ".webp":
                case ".svg":
                case ".ico":
                    return "Image";
                case ".pdf":
                    return "PDF Document";
                case ".doc":
                case ".docx":
                    return "Word Document";
                case ".xls":
                case ".xlsx":
                    return "Excel Worksheet";
                case ".ppt":
                case ".pptx":
                    return "PowerPoint Presentation";
                case ".zip":
                case ".rar":
                case ".7z":
                case ".tar":
                case ".gz":
                    return "Archive";
                case ".exe":
                case ".msi":
                    return "Application";
                case ".lnk":
                    return "Shortcut";
                case ".mp3":
                case ".wav":
                case ".flac":
                case ".aac":
                    return "Audio";
                case ".mp4":
                case ".mkv":
                case ".avi":
                case ".mov":
                    return "Video";
                case ".cs":
                case ".js":
                case ".ts":
                case ".py":
                case ".html":
                case ".css":
                case ".java":
                case ".cpp":
                case ".c":
                case ".h":
                    return "Source File";
            }
            if (ext.Length > 1) return ext.Substring(1).ToUpperInvariant() + " File";
            return "File";
        }

        private static string Friendly(Exception ex)
        {
            if (ex is UnauthorizedAccessException) return L.T("No permission to access this folder", "没有访问这个文件夹的权限");
            if (ex is DirectoryNotFoundException) return L.T("This folder no longer exists", "这个文件夹已经不存在了");
            if (ex is IOException) return L.T("Problem reading this folder", "读取文件夹时出现问题");
            return ex.Message;
        }
    }
}