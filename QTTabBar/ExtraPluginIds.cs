using System;
using System.Collections.Generic;
using System.Linq;

namespace QTTabBarLib {
    // start tab right and multiple tabs are on by default. they used to be installed in the file of
    // another plugin, and plugin IDs contain the file's path, so saved IDs have to follow them.
    internal static class ExtraPluginIds {
        private static readonly string[] Types = {
            "StartTabRight.StartTabRightPlugin",
            "StartTabRight.MultipleTabsPlugin"
        };

        // if one of the plugins was already on, the user's choice is kept. otherwise both are switched on.
        internal static string[] Enable(IEnumerable<string> enabled, string assemblyName) {
            List<string> result = (enabled ?? new string[0]).Select(id => Move(id, assemblyName)).Distinct().ToList();
            if(!result.Any(id => TypeOf(id) != null)) result.AddRange(Types.Select(type => assemblyName + "+" + type));
            return result.ToArray();
        }

        // returns the ID the plugin has now. other plugins' IDs come back as they are.
        internal static string Move(string id, string assemblyName) {
            string type = TypeOf(id);
            return type == null ? id : assemblyName + "+" + type;
        }

        private static string TypeOf(string id) {
            return id == null ? null : Types.FirstOrDefault(type => id.EndsWith(")+" + type, StringComparison.Ordinal));
        }
    }
}
