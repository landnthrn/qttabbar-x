using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Windows.Forms;
using QTTabBarLib.Interop;

namespace QTTabBarLib {
    // shows a PDF, Word or Excel file with the preview of the app that is installed for it,
    // the same one the preview pane of windows uses. it runs outside of explorer.
    internal sealed class DocumentPreview : Panel {
        private static readonly string[] Extensions = { ".pdf", ".doc", ".docx", ".xls", ".xlsx" };
        private static readonly Guid IID_IPreviewHandler = new Guid("8895b1c6-b41f-4c1c-a562-0d564250836f");
        private const uint CLSCTX_LOCAL_SERVER = 4;
        private const int ASSOCSTR_SHELLEXTENSION = 16;
        private IPreviewHandler handler;
        private IStream stream;

        public DocumentPreview() {
            BackColor = Color.White;
            Visible = false;
        }

        public static bool IsDocument(string ext) {
            return Config.Tips.ShowDocumentPreviews && Array.IndexOf(Extensions, ext.ToLowerInvariant()) >= 0;
        }

        public bool Open(string path, Size size) {
            Unload();
            Guid clsid;
            if(!TryGetHandler(Path.GetExtension(path), out clsid)) return false;
            try {
                Size = size;
                object instance;
                Guid iid = IID_IPreviewHandler;
                Marshal.ThrowExceptionForHR(PInvoke.CoCreateInstance(ref clsid, IntPtr.Zero, CLSCTX_LOCAL_SERVER, ref iid, out instance));
                handler = (IPreviewHandler)instance;
                Initialize(instance, path);
                RECT rect = new RECT { right = size.Width, bottom = size.Height };
                handler.SetWindow(Handle, ref rect);
                handler.DoPreview();
                Visible = true;
                return true;
            }
            catch(Exception exception) {
                QTUtility2.MakeErrorLog(exception, "DocumentPreview");
                Unload();
                return false;
            }
        }

        public void Unload() {
            Visible = false;
            if(handler != null) {
                try {
                    handler.Unload();
                }
                catch(Exception exception) {
                    QTUtility2.MakeErrorLog(exception, "DocumentPreview Unload");
                }
                Marshal.FinalReleaseComObject(handler);
                handler = null;
            }
            if(stream != null) {
                Marshal.FinalReleaseComObject(stream);
                stream = null;
            }
        }

        protected override void Dispose(bool disposing) {
            if(disposing) Unload();
            base.Dispose(disposing);
        }

        private void Initialize(object instance, string path) {
            const uint STGM_SHARE_DENY_NONE = 0x40;
            IInitializeWithStream withStream = instance as IInitializeWithStream;
            if(withStream != null) {
                SHCreateStreamOnFileEx(path, STGM_SHARE_DENY_NONE, 0, false, null, out stream);
                withStream.Initialize(stream, 0);
                return;
            }
            IInitializeWithFile withFile = instance as IInitializeWithFile;
            if(withFile != null) {
                withFile.Initialize(path, 0);
                return;
            }
            Guid iid = typeof(IShellItem).GUID;
            object item;
            SHCreateItemFromParsingName(path, IntPtr.Zero, ref iid, out item);
            try {
                ((IInitializeWithItem)instance).Initialize(item, 0);
            }
            finally {
                Marshal.ReleaseComObject(item);
            }
        }

        private static bool TryGetHandler(string ext, out Guid clsid) {
            StringBuilder text = new StringBuilder(64);
            uint length = (uint)text.Capacity;
            clsid = Guid.Empty;
            return AssocQueryString(0, ASSOCSTR_SHELLEXTENSION, ext, IID_IPreviewHandler.ToString("B"), text, ref length) == 0
                    && Guid.TryParse(text.ToString(), out clsid);
        }

        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
        private static extern int AssocQueryString(int flags, int str, string assoc, string extra, StringBuilder text, ref uint length);

        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        private static extern void SHCreateStreamOnFileEx(string file, uint mode, uint attributes, bool create, IStream template, out IStream stream);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
        private static extern void SHCreateItemFromParsingName(string path, IntPtr context, ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object item);

        [ComImport, Guid("b824b49d-22ac-4161-ac8a-9916e8fa3f7f"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IInitializeWithStream {
            void Initialize(IStream stream, uint mode);
        }

        [ComImport, Guid("b7d14566-0509-4cce-a71f-0a554233bd9b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IInitializeWithFile {
            void Initialize([MarshalAs(UnmanagedType.LPWStr)] string path, uint mode);
        }

        [ComImport, Guid("7f73be3f-fb79-493c-a6c7-7ee14e245841"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IInitializeWithItem {
            void Initialize([MarshalAs(UnmanagedType.IUnknown)] object item, uint mode);
        }

        [ComImport, Guid("8895b1c6-b41f-4c1c-a562-0d564250836f"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPreviewHandler {
            void SetWindow(IntPtr hwnd, ref RECT rect);
            void SetRect(ref RECT rect);
            void DoPreview();
            void Unload();
            void SetFocus();
            void QueryFocus(out IntPtr hwnd);
            [PreserveSig]
            int TranslateAccelerator(IntPtr msg);
        }
    }
}
