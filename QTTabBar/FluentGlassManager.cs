//    This file is part of QTTabBar, a shell extension for Microsoft
//    Windows Explorer.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using QTTabBarLib.Interop;

namespace QTTabBarLib {
    internal static class FluentGlassManager {
        private const int AddressModeAuto = 1;
        private static readonly object appliedWindowsLock = new object();
        private static readonly HashSet<IntPtr> appliedWindows = new HashSet<IntPtr>();
        // the windows whose frame was changed and not given back yet.
        private static readonly HashSet<IntPtr> changedWindows = new HashSet<IntPtr>();
        private static readonly Dictionary<IntPtr, GlassSettings> appliedSettings = new Dictionary<IntPtr, GlassSettings>();
        private static readonly Dictionary<IntPtr, IntPtr> tabBarWindows = new Dictionary<IntPtr, IntPtr>();
        private static readonly Dictionary<IntPtr, SideBarInfo> sideBarWindows = new Dictionary<IntPtr, SideBarInfo>();
        private static readonly object nativeLoadLock = new object();
        private static IntPtr nativeModule;
        private static DateTime nextNativeLoadAttempt;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibrary(string fileName);

        [DllImport("QTTabBarNative.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int QTTabBarNative_ApplyFluentGlass(
            IntPtr explorerWindow,
            IntPtr tabBarWindow,
            IntPtr sideBarWindow,
            IntPtr sideBarRebarWindow,
            int addressMode,
            int addressExtraPixels,
            uint inactiveColorArgb,
            bool applyCaptionColor,
            bool applyBorderColor,
            bool suppressQtChildErase);

        private struct GlassSettings {
            internal int Mode, ExtraPixels, InactiveColor;
            internal bool CaptionColor, BorderColor;

            internal static GlassSettings Current {
                get {
                    return new GlassSettings {
                        Mode = Config.Skin.FluentGlassAddressMode,
                        ExtraPixels = Config.Skin.FluentGlassAddressExtraPixels,
                        InactiveColor = Config.Skin.FluentGlassInactiveColor.ToArgb(),
                        CaptionColor = Config.Skin.FluentGlassApplyCaptionColor,
                        BorderColor = Config.Skin.FluentGlassApplyBorderColor
                    };
                }
            }
        }

        private sealed class SideBarInfo {
            internal IntPtr Window;
            internal IntPtr RebarWindow;
        }

        [DllImport("QTTabBarNative.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern int QTTabBarNative_DisableFluentGlass(IntPtr explorerWindow);

        [DllImport("user32.dll", SetLastError = false)]
        private static extern IntPtr GetAncestor(IntPtr hwnd, uint flags);

        internal static bool Enabled {
            get {
                Config loaded = ConfigManager.LoadedConfig;
                return loaded != null && loaded.skin != null && loaded.skin.UseFluentExplorerGlass;
            }
        }

        internal static bool SuppressManagedBackground {
            get {
                lock(appliedWindowsLock) {
                    Config loaded = ConfigManager.LoadedConfig;
                    return loaded != null && loaded.skin != null &&
                            loaded.skin.UseFluentExplorerGlass &&
                            loaded.skin.FluentGlassSuppressQtChildErase &&
                            appliedWindows.Count != 0;
                }
            }
        }

        internal static bool SuppressManagedBackgroundFor(IntPtr explorerWindow) {
            Config loaded = ConfigManager.LoadedConfig;
            return loaded != null && loaded.skin != null &&
                    loaded.skin.UseFluentExplorerGlass &&
                    loaded.skin.FluentGlassSuppressQtChildErase &&
                    IsAppliedTo(explorerWindow);
        }

        internal static bool IsAppliedTo(IntPtr explorerWindow) {
            lock(appliedWindowsLock) {
                return appliedWindows.Contains(explorerWindow);
            }
        }

        // false if the settings have changed since the glass was applied.
        internal static bool IsUpToDate(IntPtr explorerWindow) {
            lock(appliedWindowsLock) {
                GlassSettings settings;
                return appliedWindows.Contains(explorerWindow) &&
                        appliedSettings.TryGetValue(explorerWindow, out settings) &&
                        settings.Equals(GlassSettings.Current);
            }
        }

        internal static void Apply(IntPtr explorerWindow, IntPtr tabBarWindow) {
            if(explorerWindow == IntPtr.Zero) {
                return;
            }

            try {
                SideBarInfo sideBar;
                lock(appliedWindowsLock) {
                    if(tabBarWindow != IntPtr.Zero) {
                        tabBarWindows[explorerWindow] = tabBarWindow;
                    }
                    else {
                        tabBarWindows.TryGetValue(explorerWindow, out tabBarWindow);
                    }
                    sideBarWindows.TryGetValue(explorerWindow, out sideBar);
                }

                if(!Enabled) {
                    SetApplied(explorerWindow, false);
                    GiveFrameBack(explorerWindow);
                    return;
                }

                if(!EnsureNativeModuleLoaded()) {
                    SetApplied(explorerWindow, false);
                    return;
                }

                GlassSettings before;
                bool uncolor;
                lock(appliedWindowsLock) {
                    uncolor = appliedSettings.TryGetValue(explorerWindow, out before) &&
                            (before.CaptionColor && !Config.Skin.FluentGlassApplyCaptionColor ||
                             before.BorderColor && !Config.Skin.FluentGlassApplyBorderColor);
                }
                // only switching the glass off gives the title bar and the border their own color back.
                if(uncolor) QTTabBarNative_DisableFluentGlass(explorerWindow);

                int mode = Config.Skin.FluentGlassAddressMode;
                if(mode < 0 || mode > 2) {
                    mode = AddressModeAuto;
                }

                lock(appliedWindowsLock) {
                    changedWindows.Add(explorerWindow);
                }
                int extraPixels = Math.Max(0, Math.Min(400, Config.Skin.FluentGlassAddressExtraPixels));
                int result = QTTabBarNative_ApplyFluentGlass(
                    explorerWindow,
                    tabBarWindow,
                    sideBar == null ? IntPtr.Zero : sideBar.Window,
                    sideBar == null ? IntPtr.Zero : sideBar.RebarWindow,
                    mode,
                    extraPixels,
                    ToArgb(Config.Skin.FluentGlassInactiveColor),
                    Config.Skin.FluentGlassApplyCaptionColor,
                    Config.Skin.FluentGlassApplyBorderColor,
                    Config.Skin.FluentGlassSuppressQtChildErase);
                // S_FALSE only means that Explorer's child geometry is temporarily
                // unavailable while it is laying out a newly selected tab.  The
                // previously extended DWM frame remains valid during that interval.
                SetApplied(explorerWindow, result >= 0);
                QTUtility2.log(String.Format(
                    "FluentGlass Apply explorer=0x{0:X} tab=0x{1:X} result=0x{2:X8}",
                    explorerWindow.ToInt64(), tabBarWindow.ToInt64(), result));
            }
            catch(DllNotFoundException) {
                SetApplied(explorerWindow, false);
            }
            catch(EntryPointNotFoundException) {
                SetApplied(explorerWindow, false);
            }
            catch(Exception ex) {
                SetApplied(explorerWindow, false);
                QTUtility2.MakeErrorLog(ex, "FluentGlassManager.Apply");
            }
        }

        internal static void RegisterSideBar(IntPtr explorerWindow, IntPtr sideBarWindow, IntPtr rebarWindow) {
            if(explorerWindow == IntPtr.Zero || sideBarWindow == IntPtr.Zero) return;
            bool changed;
            lock(appliedWindowsLock) {
                SideBarInfo current;
                changed = !sideBarWindows.TryGetValue(explorerWindow, out current) ||
                        current.Window != sideBarWindow || current.RebarWindow != rebarWindow;
                if(changed) {
                    sideBarWindows[explorerWindow] = new SideBarInfo {
                            Window = sideBarWindow,
                            RebarWindow = rebarWindow
                    };
                }
            }
            if(changed && Enabled) Apply(explorerWindow, IntPtr.Zero);
        }

        internal static void UnregisterSideBar(IntPtr explorerWindow, IntPtr sideBarWindow) {
            if(explorerWindow == IntPtr.Zero) return;
            bool removed = false;
            lock(appliedWindowsLock) {
                SideBarInfo current;
                if(sideBarWindows.TryGetValue(explorerWindow, out current) &&
                        (sideBarWindow == IntPtr.Zero || current.Window == sideBarWindow)) {
                    sideBarWindows.Remove(explorerWindow);
                    removed = true;
                }
            }
            if(removed && Enabled) Apply(explorerWindow, IntPtr.Zero);
        }

        internal static void ApplyFor(Control control) {
            if(control == null || !Enabled || !control.IsHandleCreated) {
                return;
            }

            IntPtr explorerWindow = GetAncestor(control.Handle, 2);
            if(explorerWindow != IntPtr.Zero) {
                Apply(explorerWindow, control.Handle);
            }
        }

        internal static void Disable(IntPtr explorerWindow) {
            if(explorerWindow == IntPtr.Zero) {
                return;
            }

            try {
                lock(appliedWindowsLock) {
                    appliedWindows.Remove(explorerWindow);
                    appliedSettings.Remove(explorerWindow);
                    tabBarWindows.Remove(explorerWindow);
                    sideBarWindows.Remove(explorerWindow);
                }
                GiveFrameBack(explorerWindow);
            }
            catch(DllNotFoundException) {
            }
            catch(EntryPointNotFoundException) {
            }
            catch(Exception ex) {
                QTUtility2.MakeErrorLog(ex, "FluentGlassManager.Disable");
            }
        }

        // explorer and other programs have a frame of their own. switching the glass off takes that away too, which
        // hides the buttons of the window, so it's only done when there was glass, and the owner draws it again.
        private static void GiveFrameBack(IntPtr explorerWindow) {
            lock(appliedWindowsLock) {
                if(!changedWindows.Remove(explorerWindow)) return;
            }
            QTTabBarNative_DisableFluentGlass(explorerWindow);
            const int WM_DWMCOMPOSITIONCHANGED = 0x031E;
            PInvoke.PostMessage(explorerWindow, WM_DWMCOMPOSITIONCHANGED, IntPtr.Zero, IntPtr.Zero);
        }

        private static void SetApplied(IntPtr explorerWindow, bool applied) {
            lock(appliedWindowsLock) {
                if(applied) {
                    appliedWindows.Add(explorerWindow);
                    appliedSettings[explorerWindow] = GlassSettings.Current;
                }
                else {
                    appliedWindows.Remove(explorerWindow);
                    appliedSettings.Remove(explorerWindow);
                }
            }
        }

        private static uint ToArgb(Color color) {
            return ((uint)color.A << 24) |
                   ((uint)color.R << 16) |
                   ((uint)color.G << 8) |
                   color.B;
        }

        internal static bool EnsureNativeModuleLoaded() {
            if(nativeModule != IntPtr.Zero) {
                return true;
            }

            lock(nativeLoadLock) {
                if(nativeModule != IntPtr.Zero) {
                    return true;
                }
                if(DateTime.UtcNow < nextNativeLoadAttempt) {
                    return false;
                }

                string installPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                    "QTTabBar",
                    "QTTabBarNative.dll");
                nativeModule = LoadLibrary(installPath);
                if(nativeModule == IntPtr.Zero) {
                    nextNativeLoadAttempt = DateTime.UtcNow.AddSeconds(5);
                }
                return nativeModule != IntPtr.Zero;
            }
        }
    }
}
