// tab manager: opens the window that is part of QTTabBar itself.
// the assembly title and version are part of the plugin IDs saved in the user's settings, so they stay fixed.

using System.Reflection;
using QTPlugin;
using QTPlugin.Interop;

namespace TabManager {
    [Plugin(PluginType.Background, Author = "landnthrn", Name = "Tab Manager", Version = "1.2.0.0",
        Description = "Reorder, lock, clone, copy, group or close several tabs at once. Right-click a tab.")]
    public class TabManagerPlugin : IPluginClient {
        private const string MenuText = "Tab Manager";
        private IPluginServer server;

        public void Open(IPluginServer pluginServer, IShellBrowser shellBrowser) {
            server = pluginServer;
            server.RegisterMenu(this, MenuType.Tab, MenuText, true);
        }

        public void Close(EndCode endCode) {
            if(server != null && endCode != EndCode.WindowClosed) server.RegisterMenu(this, MenuType.Tab, MenuText, false);
            server = null;
        }

        public bool QueryShortcutKeys(out string[] actions) {
            actions = new string[] { MenuText };
            return true;
        }

        public void OnShortcutKeyPressed(int index) { ShowWindow(server.SelectedTab); }
        public void OnMenuItemClick(MenuType menuType, string menuText, ITab tab) { ShowWindow(tab ?? server.SelectedTab); }
        public void OnOption() { }
        public bool HasOption { get { return false; } }

        // not part of the plugin API.
        private void ShowWindow(ITab tab) {
            MethodInfo show = server.GetType().GetMethod("ShowTabManager");
            if(show != null) show.Invoke(server, new object[] { tab });
        }
    }
}
