//    This file is part of QTTabBar, a shell extension for Microsoft
//    Windows Explorer.
//    Copyright (C) 2007-2021  Quizo, Paul Accisano
//
//    QTTabBar is free software: you can redistribute it and/or modify
//    it under the terms of the GNU General Public License as published by
//    the Free Software Foundation, either version 3 of the License, or
//    (at your option) any later version.
//
//    QTTabBar is distributed in the hope that it will be useful,
//    but WITHOUT ANY WARRANTY; without even the implied warranty of
//    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
//    GNU General Public License for more details.
//
//    You should have received a copy of the GNU General Public License
//    along with QTTabBar.  If not, see <http://www.gnu.org/licenses/>.

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace QTTabBarLib {
    // windows' folder window, where several folders can be selected.
    internal static class FoldersDialog {
        private const uint PICKFOLDERS = 0x20, ALLNONSTORAGEITEMS = 0x80, ALLOWMULTISELECT = 0x200;
        private const uint DESKTOPABSOLUTEPARSING = 0x80028000;

        // the chosen folders, none when it's canceled.
        internal static IList<string> Show(Window owner) {
            List<string> paths = new List<string>();
            IFileOpenDialog dialog = (IFileOpenDialog)new FileOpenDialog();
            try {
                uint options;
                dialog.GetOptions(out options);
                dialog.SetOptions(options | PICKFOLDERS | ALLNONSTORAGEITEMS | ALLOWMULTISELECT);
                if(dialog.Show(owner == null ? IntPtr.Zero : new WindowInteropHelper(owner).Handle) != 0) return paths;
                IShellItemArray items;
                dialog.GetResults(out items);
                uint count;
                items.GetCount(out count);
                for(uint i = 0; i < count; i++) {
                    IShellItem item;
                    items.GetItemAt(i, out item);
                    string name;
                    item.GetDisplayName(DESKTOPABSOLUTEPARSING, out name);
                    using(IDLWrapper wrapper = new IDLWrapper(name)) {
                        if(wrapper.Available && wrapper.HasPath) paths.Add(wrapper.Path);
                    }
                }
            }
            finally {
                Marshal.FinalReleaseComObject(dialog);
            }
            return paths;
        }

        [ComImport, Guid("DC1C5A9C-E88A-4dde-A5A1-60F82A20AEF7")]
        private class FileOpenDialog {
        }

        // only the used methods have their real parameters.
        [ComImport, Guid("d57c7288-d4ad-4768-be02-9d969532d960"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IFileOpenDialog {
            [PreserveSig] int Show(IntPtr owner);
            void SetFileTypes();
            void SetFileTypeIndex();
            void GetFileTypeIndex();
            void Advise();
            void Unadvise();
            void SetOptions(uint options);
            void GetOptions(out uint options);
            void SetDefaultFolder();
            void SetFolder();
            void GetFolder();
            void GetCurrentSelection();
            void SetFileName();
            void GetFileName();
            void SetTitle();
            void SetOkButtonLabel();
            void SetFileNameLabel();
            void GetResult();
            void AddPlace();
            void SetDefaultExtension();
            void Close();
            void SetClientGuid();
            void ClearClientData();
            void SetFilter();
            void GetResults(out IShellItemArray items);
            void GetSelectedItems();
        }

        [ComImport, Guid("B63EA76D-1F85-456F-A19C-48159EFA858B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItemArray {
            void BindToHandler();
            void GetPropertyStore();
            void GetPropertyDescriptionList();
            void GetAttributes();
            void GetCount(out uint count);
            void GetItemAt(uint index, out IShellItem item);
            void EnumItems();
        }

        [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellItem {
            void BindToHandler();
            void GetParent();
            void GetDisplayName(uint kind, [MarshalAs(UnmanagedType.LPWStr)] out string name);
            void GetAttributes();
            void Compare();
        }
    }
}
