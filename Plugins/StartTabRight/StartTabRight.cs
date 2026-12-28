// Start Tab Right: moves the tab a new window opens with to the far right.
// the assembly title and version are part of the plugin IDs saved in the user's settings, so they stay fixed.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using QTPlugin;
using QTPlugin.Interop;

namespace StartTabRight {
    [Plugin(PluginType.Background, Author = "local", Name = "Start Tab Right", Version = "1.0.0.0",
        Description = "Moves the tab a new window opens with to the far right.")]
    public class StartTabRightPlugin : IPluginClient {
        private IPluginServer server;
        private ITab startTab;
        private Timer timer;

        // QTTabBar calls this once per window, after it has restored the old tabs.
        public void Open(IPluginServer pluginServer, IShellBrowser shellBrowser) {
            server = pluginServer;
            startTab = server.SelectedTab;
            timer = new Timer();
            timer.Interval = 250;
            timer.Tick += OnTick;
            timer.Start();
        }

        private void OnTick(object sender, EventArgs e) {
            StopTimer();
            MoveStartTab();
        }

        private void MoveStartTab() {
            try {
                if(server == null || startTab == null) return;
                int last = server.GetTabs().Length - 1;
                int index = startTab.Index;
                if(index >= 0 && index < last) startTab.Insert(last);
            }
            catch(Exception ex) {
                // never let a cosmetic feature take explorer down.
                System.Diagnostics.Trace.WriteLine("StartTabRight: " + ex);
            }
            finally {
                startTab = null;
            }
        }

        private void StopTimer() {
            if(timer == null) return;
            timer.Stop();
            timer.Tick -= OnTick;
            timer.Dispose();
            timer = null;
        }

        public void Close(EndCode endCode) {
            StopTimer();
            startTab = null;
            server = null;
        }

        public bool QueryShortcutKeys(out string[] actions) {
            actions = null;
            return false;
        }

        public void OnMenuItemClick(MenuType menuType, string menuText, ITab tab) { }
        public void OnOption() { }
        public void OnShortcutKeyPressed(int index) { }
        public bool HasOption { get { return false; } }
    }

}
