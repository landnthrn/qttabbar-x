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
        private const int AddressModeCustom = 2;
        private const int AddressModeAllBars = 3;
        private static readonly object appliedWindowsLock = new object();
        private static readonly HashSet<IntPtr> appliedWindows = new HashSet<IntPtr>();
        // the windows whose frame was changed and not given back yet.
        private static readonly HashSet<IntPtr> changedWindows = new HashSet<IntPtr>();
        private static readonly HashSet<KeyValuePair<IntPtr, int>> coloredParts = new HashSet<KeyValuePair<IntPtr, int>>();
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
            internal int Mode, ExtraPixels;
            internal int? CaptionColor, CaptionInactiveColor, BorderColor, BorderInactiveColor;

            internal static GlassSettings CurrentFor(IntPtr explorerWindow) {
                int mode = Config.Skin.FluentGlassAddressMode;
                Config._Skin skin = Config.Skin;
                Func<bool, Color, int?> shown = (on, color) => on ? ColorTranslator.ToWin32(color) : (int?)null;
                return new GlassSettings {
                    // the library only knows one bar, so it gets the height of the others as a custom one.
                    Mode = mode == AddressModeAllBars ? AddressModeCustom : mode < 0 || mode > AddressModeAllBars ? AddressModeAuto : mode,
                    ExtraPixels = mode == AddressModeAllBars ? HeightOfOtherBars(explorerWindow)
                            : Math.Max(0, Math.Min(400, Config.Skin.FluentGlassAddressExtraPixels)),
                    CaptionColor = shown(skin.FluentGlassApplyCaptionColor, skin.FluentGlassCaptionAccentColor ? AccentColor.OfWindows : skin.FluentGlassCaptionColor),
                    CaptionInactiveColor = shown(skin.FluentGlassApplyCaptionColor, skin.FluentGlassInactiveColor),
                    BorderColor = shown(skin.FluentGlassApplyBorderColor, skin.FluentGlassBorderAccentColor ? AccentColor.OfWindows : skin.FluentGlassBorderColor),
                    BorderInactiveColor = shown(skin.FluentGlassApplyBorderColor, skin.FluentGlassBorderInactiveColor)
                };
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
                        settings.Equals(GlassSettings.CurrentFor(explorerWindow));
            }
        }

        // a bar was moved, shown or hidden.
        internal static void BarsChanged(IntPtr explorerWindow) {
            if(Enabled && IsAppliedTo(explorerWindow) && !IsUpToDate(explorerWindow)) Apply(explorerWindow, IntPtr.Zero);
        }

        // from the bottom of the highest bar down to the lowest one, or to the address bar if that comes right below.
        private static int HeightOfOtherBars(IntPtr explorerWindow) {
            List<KeyValuePair<IntPtr, RECT>> bars = new List<KeyValuePair<IntPtr, RECT>>();
            int addressBottom = 0;
            PInvoke.EnumChildWindows(explorerWindow, (window, param) => {
                if(!PInvoke.IsWindowVisible(window)) return true;
                string name = PInvoke.GetClassName(window);
                RECT rect;
                if(name.StartsWith("WindowsForms10.", StringComparison.Ordinal)) {
                    IntPtr parent = PInvoke.GetParent(window);
                    if(PInvoke.GetClassName(parent) == "ReBarWindow32" && PInvoke.GetWindowRect(window, out rect) &&
                            rect.right > rect.left && rect.bottom > rect.top) {
                        bars.Add(new KeyValuePair<IntPtr, RECT>(parent, rect));
                    }
                }
                else if((name == "Breadcrumb Parent" || name == "Address Band Root") && PInvoke.GetWindowRect(window, out rect)) {
                    addressBottom = Math.Max(addressBottom, rect.bottom);
                }
                return true;
            }, IntPtr.Zero);
            if(bars.Count == 0) return 0;
            KeyValuePair<IntPtr, RECT> highest = bars[0];
            foreach(KeyValuePair<IntPtr, RECT> bar in bars) {
                if(bar.Value.top < highest.Value.top) highest = bar;
            }
            // bars at other places, like at the bottom of the window, don't count.
            int lowest = highest.Value.bottom;
            foreach(KeyValuePair<IntPtr, RECT> bar in bars) {
                if(bar.Key == highest.Key) lowest = Math.Max(lowest, bar.Value.bottom);
            }
            if(addressBottom > lowest && addressBottom <= lowest + 48 * WindowUtils.GetWindowDpi(explorerWindow) / 96) lowest = addressBottom;
            return Math.Min(400, lowest - highest.Value.bottom);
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

                GlassSettings settings = GlassSettings.CurrentFor(explorerWindow);
                lock(appliedWindowsLock) {
                    changedWindows.Add(explorerWindow);
                }
                int result = QTTabBarNative_ApplyFluentGlass(
                    explorerWindow,
                    tabBarWindow,
                    sideBar == null ? IntPtr.Zero : sideBar.Window,
                    sideBar == null ? IntPtr.Zero : sideBar.RebarWindow,
                    settings.Mode,
                    settings.ExtraPixels,
                    0,      // the library mixes up red and blue, so the colors are set by ShowColors.
                    false,
                    false,
                    Config.Skin.FluentGlassSuppressQtChildErase);
                // S_FALSE only means that Explorer's child geometry is temporarily
                // unavailable while it is laying out a newly selected tab.  The
                // previously extended DWM frame remains valid during that interval.
                SetApplied(explorerWindow, result >= 0);
                ShowColors(explorerWindow, PInvoke.GetForegroundWindow() == explorerWindow);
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
                coloredParts.RemoveWhere(part => part.Key == explorerWindow);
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
                    appliedSettings[explorerWindow] = GlassSettings.CurrentFor(explorerWindow);
                }
                else {
                    appliedWindows.Remove(explorerWindow);
                    appliedSettings.Remove(explorerWindow);
                }
            }
        }

        // the title bar and the border of the window. windows 10 has no such colors and ignores them.
        internal static void ShowColors(IntPtr explorerWindow, bool active) {
            if(!IsAppliedTo(explorerWindow)) return;
            GlassSettings settings = GlassSettings.CurrentFor(explorerWindow);
            const int DWMWA_BORDER_COLOR = 34, DWMWA_CAPTION_COLOR = 35;
            ShowColor(explorerWindow, DWMWA_CAPTION_COLOR, active ? settings.CaptionColor : settings.CaptionInactiveColor);
            ShowColor(explorerWindow, DWMWA_BORDER_COLOR, active ? settings.BorderColor : settings.BorderInactiveColor);
        }

        private static void ShowColor(IntPtr explorerWindow, int attribute, int? color) {
            KeyValuePair<IntPtr, int> part = new KeyValuePair<IntPtr, int>(explorerWindow, attribute);
            lock(appliedWindowsLock) {
                if(color != null) coloredParts.Add(part);
                else if(!coloredParts.Remove(part)) return;     // there is nothing to take back.
            }
            const int DWMWA_COLOR_DEFAULT = -1;
            int value = color ?? DWMWA_COLOR_DEFAULT;
            PInvoke.DwmSetWindowAttribute(explorerWindow, attribute, ref value, sizeof(int));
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
