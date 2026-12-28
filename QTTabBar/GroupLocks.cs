using System;
using System.Collections.Generic;

namespace QTTabBarLib {
    internal static class GroupLocks {
        // tells for each path whether it is locked. a locked path counts for one matching
        // path only, so of two identical folders one can be locked and the other not.
        internal static bool[] Match(IList<string> paths, IEnumerable<string> lockedPaths) {
            List<string> left = new List<string>(lockedPaths ?? new string[0]);
            bool[] result = new bool[paths.Count];
            for(int i = 0; i < paths.Count; i++) {
                int index = left.FindIndex(p => string.Equals(p, paths[i], StringComparison.OrdinalIgnoreCase));
                if(index < 0) continue;
                left.RemoveAt(index);
                result[i] = true;
            }
            return result;
        }
    }
}
