using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace LiteFinder
{
    // Directory existence is probed off the UI thread. Directory.Exists on a
    // disconnected network share or a sleeping drive can block for tens of
    // seconds, which would freeze the window if it ran during painting or
    // navigation. Callers receive the cached state immediately; unknown paths
    // are assumed to exist until the background probe reports otherwise.
    internal static class PathProbe
    {
        private enum State
        {
            Unknown,
            Exists,
            Missing
        }

        private const int MaxTracked = 4096;

        private static readonly object Gate = new object();
        private static readonly Dictionary<string, State> States =
            new Dictionary<string, State>(StringComparer.OrdinalIgnoreCase);
        private static readonly Queue<string> Pending = new Queue<string>();
        private static readonly HashSet<string> Queued = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly AutoResetEvent Signal = new AutoResetEvent(false);
        private static Thread _worker;

        public static event Action Changed;

        public static bool Exists(string path)
        {
            if (string.IsNullOrEmpty(path)) return false;
            lock (Gate)
            {
                State state;
                if (States.TryGetValue(path, out state))
                {
                    return state != State.Missing;
                }
                if (States.Count >= MaxTracked)
                {
                    States.Clear();
                }
                States[path] = State.Unknown;
                Enqueue(path);
            }
            return true;
        }

        public static void Refresh(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            lock (Gate)
            {
                if (!States.ContainsKey(path)) States[path] = State.Unknown;
                Enqueue(path);
            }
        }

        public static void Forget(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            lock (Gate)
            {
                States.Remove(path);
            }
        }

        private static void Enqueue(string path)
        {
            if (Queued.Contains(path)) return;
            Queued.Add(path);
            Pending.Enqueue(path);
            if (_worker == null)
            {
                _worker = new Thread(WorkerLoop);
                _worker.IsBackground = true;
                _worker.Name = "LiteFinder.PathProbe";
                _worker.Start();
            }
            Signal.Set();
        }

        private static void WorkerLoop()
        {
            while (true)
            {
                Signal.WaitOne();
                while (true)
                {
                    string path;
                    lock (Gate)
                    {
                        if (Pending.Count == 0) break;
                        path = Pending.Dequeue();
                        Queued.Remove(path);
                    }
                    bool exists;
                    try
                    {
                        exists = Directory.Exists(path);
                    }
                    catch
                    {
                        exists = false;
                    }
                    lock (Gate)
                    {
                        States[path] = exists ? State.Exists : State.Missing;
                    }
                    Action handler = Changed;
                    if (handler != null)
                    {
                        try
                        {
                            handler();
                        }
                        catch
                        {
                        }
                    }
                }
            }
        }
    }
}