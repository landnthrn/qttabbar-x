using System;
using System.Collections.Generic;
using System.Linq;

namespace QTTabBarLib {
    // tab manager is on by default. it used to be multiple tabs, in other files, and plugin IDs contain the
    // name and the path of the file, so the saved IDs have to follow it.
    internal static class ExtraPluginIds {
        private const string Type = "TabManager.TabManagerPlugin";
        private const string OldType = "StartTabRight.MultipleTabsPlugin";
        // this one is built in now.
        private const string RemovedType = "StartTabRight.StartTabRightPlugin";

        // if the user has already had the choice, it's kept. otherwise the plugin is switched on.
        internal static string[] Enable(IEnumerable<string> enabled, string assemblyName, bool hadChoice) {
            List<string> result = (enabled ?? new string[0]).Select(id => Move(id, assemblyName))
                    .Where(id => id != null).Distinct().ToList();
            string own = assemblyName + "+" + Type;
            if(!hadChoice && !result.Contains(own)) result.Add(own);
            return result.ToArray();
        }

        // returns the ID the plugin has now, or null if the plugin is gone. other plugins' IDs come back as they are.
        internal static string Move(string id, string assemblyName) {
            if(Is(id, RemovedType)) return null;
            return Is(id, Type) || Is(id, OldType) ? assemblyName + "+" + Type : id;
        }

        private static bool Is(string id, string type) {
            return id != null && id.EndsWith(")+" + type, StringComparison.Ordinal);
        }
    }
}
