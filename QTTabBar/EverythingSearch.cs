using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using QTTabBarLib.Interop;

namespace QTTabBarLib {
    // asks the running "Everything" app for files. the messages are the ones of its SDK (everything_ipc.h).
    internal sealed class EverythingSearch : NativeWindow, IDisposable {
        // version 1.4, and the 1.5 alpha that can run next to it.
        private static readonly string[] WindowClasses = {
            "EVERYTHING_TASKBAR_NOTIFICATION",
            "EVERYTHING_TASKBAR_NOTIFICATION_(1.5a)"
        };
        private const int COPYDATA_QUERYW = 2;
        private const int WM_COPYDATA = 0x4A;
        private const int WM_ANSWER = 0x8001;
        private const int SMTO_ABORTIFHUNG = 2;
        private const int ITEM_FOLDER = 1;
        private const int HEADER_SIZE = 28;
        private const int ITEM_SIZE = 12;

        public class Item {
            public string Path;
            public bool IsFolder;
        }

        private readonly Action<List<Item>, int> showResults;
        private int question;
        private List<Item> items;
        private int total;

        // showResults gets the items and how many there are in total, on the thread that made this.
        public EverythingSearch(Action<List<Item>, int> showResults) {
            this.showResults = showResults;
        }

        public static bool IsRunning {
            get { return Find() != IntPtr.Zero; }
        }

        private static IntPtr Find() {
            foreach(string name in WindowClasses) {
                IntPtr window = FindWindow(name, null);
                if(window != IntPtr.Zero) return window;
            }
            return IntPtr.Zero;
        }

        // false when Everything can't be asked.
        public bool Ask(string text, int maxResults) {
            IntPtr everything = Find();
            if(everything == IntPtr.Zero) return false;
            if(Handle == IntPtr.Zero) {
                // only receives messages, and is never shown.
                CreateHandle(new CreateParams { Parent = (IntPtr)(-3) });
            }
            question++;
            byte[] search = Encoding.Unicode.GetBytes(text + "\0");
            byte[] query = new byte[20 + search.Length];
            int[] header = { Handle.ToInt32(), question, 0, 0, maxResults };
            Buffer.BlockCopy(header, 0, query, 0, 20);
            search.CopyTo(query, 20);
            GCHandle pin = GCHandle.Alloc(query, GCHandleType.Pinned);
            try {
                COPYDATASTRUCT data = new COPYDATASTRUCT {
                    dwData = (IntPtr)COPYDATA_QUERYW,
                    cbData = query.Length,
                    lpData = pin.AddrOfPinnedObject()
                };
                IntPtr accepted;
                return SendMessageTimeout(everything, WM_COPYDATA, Handle, ref data, SMTO_ABORTIFHUNG, 2000, out accepted) != IntPtr.Zero
                        && accepted != IntPtr.Zero;
            }
            finally {
                pin.Free();
            }
        }

        protected override void WndProc(ref Message m) {
            if(m.Msg == WM_COPYDATA) {
                COPYDATASTRUCT data = (COPYDATASTRUCT)Marshal.PtrToStructure(m.LParam, typeof(COPYDATASTRUCT));
                // an answer to an older question is of no use anymore.
                if(data.dwData.ToInt64() == question) {
                    byte[] answer = new byte[data.cbData];
                    Marshal.Copy(data.lpData, answer, 0, answer.Length);
                    items = Read(answer, out total);
                    // Everything waits until this returns.
                    PostMessage(Handle, WM_ANSWER, (IntPtr)question, IntPtr.Zero);
                }
                m.Result = (IntPtr)1;
                return;
            }
            if(m.Msg == WM_ANSWER) {
                if((int)m.WParam == question && items != null) {
                    List<Item> found = items;
                    items = null;
                    showResults(found, total);
                }
                return;
            }
            base.WndProc(ref m);
        }

        internal static List<Item> Read(byte[] answer, out int total) {
            List<Item> found = new List<Item>();
            total = 0;
            if(answer.Length < HEADER_SIZE) return found;
            total = BitConverter.ToInt32(answer, 8);
            int count = Math.Min(BitConverter.ToInt32(answer, 20), (answer.Length - HEADER_SIZE) / ITEM_SIZE);
            for(int i = 0; i < count; i++) {
                int at = HEADER_SIZE + i * ITEM_SIZE;
                string name = ReadText(answer, BitConverter.ToInt32(answer, at + 4));
                string folder = ReadText(answer, BitConverter.ToInt32(answer, at + 8));
                if(name.Length == 0) continue;
                // a drive has no folder, and "C:" alone isn't its path.
                string path = folder.Length == 0 ? name : folder.TrimEnd('\\') + "\\" + name;
                if(path.EndsWith(":")) path += "\\";
                found.Add(new Item { Path = path, IsFolder = (BitConverter.ToInt32(answer, at) & ITEM_FOLDER) != 0 });
            }
            return found;
        }

        private static string ReadText(byte[] answer, int start) {
            if(start < 0 || start >= answer.Length) return string.Empty;
            int end = start;
            while(end + 1 < answer.Length && (answer[end] != 0 || answer[end + 1] != 0)) end += 2;
            return Encoding.Unicode.GetString(answer, start, end - start);
        }

        public void Dispose() {
            if(Handle != IntPtr.Zero) DestroyHandle();
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string className, string title);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessageTimeout(IntPtr window, int message, IntPtr sender, ref COPYDATASTRUCT data,
                int flags, int milliseconds, out IntPtr result);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern bool PostMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);
    }
}
