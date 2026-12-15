// Local diagnostic log. Only EW658 simulator and dummy events. No packet payloads or names.
using System;
using System.IO;
using System.Threading;
using System.Collections.Generic;
namespace Simulant.Core
{
    internal static class EwTrace
    {
        private static readonly Queue<string> Lines = new Queue<string>();
        private static bool busy;
        private static readonly string Filename = "EW658-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".log";
        internal static void Write(string message)
        {
            lock (Lines)
            {
                if (Lines.Count >= 1024) return;
                Lines.Enqueue(DateTime.Now.ToString("HH:mm:ss.fff") + " " + message);
                if (busy) return;
                busy = true;
                ThreadPool.QueueUserWorkItem(Flush);
            }
        }
        private static void Flush(object unused)
        {
            try
            {
                // ACT can load the DLL from bytes, in which case Assembly.Location is empty.
                var root = System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData);
                if (string.IsNullOrEmpty(root)) throw new IOException();
                var directory = Path.Combine(root,"Simulant","EW658");
                Directory.CreateDirectory(directory);
                var path = Path.Combine(directory,Filename);
                while (true)
                {
                    string[] copy;
                    lock (Lines)
                    {
                        if (Lines.Count == 0) { busy = false; return; }
                        copy = Lines.ToArray();
                        Lines.Clear();
                    }
                    if (!File.Exists(path) || new FileInfo(path).Length < 4194304) File.AppendAllLines(path,copy);
                }
            }
            catch (Exception)
            {
                // A file-system failure must never interrupt a session. ACT retains the original log.
                lock (Lines) { busy = false; Lines.Clear(); }
            }
        }
    }
}
