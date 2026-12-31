//    This file is part of QTTabBar, a shell extension for Microsoft
//    Windows Explorer.

using System;
using System.Drawing;

namespace QTTabBarLib {
    internal static class IcoSizes {
        // the smallest size in an .ico file that doesn't have to be blown up, or the biggest one.
        // if that one is stored as a .png, which Icon can't read in small sizes, png is where it is in the file.
        internal static Size Best(byte[] file, int wanted, out ArraySegment<byte>? png) {
            png = null;
            int best = 0, bestDepth = 0, at = 0;
            int count = file.Length < 6 ? 0 : BitConverter.ToUInt16(file, 4);
            for(int i = 6; i < 6 + count * 16 && i + 16 <= file.Length; i += 16) {
                int width = file[i] == 0 ? 256 : file[i];
                int depth = BitConverter.ToUInt16(file, i + 6);
                if(best == 0 || (width == best ? depth > bestDepth : best < wanted ? width > best : width >= wanted && width < best)) {
                    best = width;
                    bestDepth = depth;
                    at = i;
                }
            }
            if(best == 0) return new Size(wanted, wanted);
            int length = BitConverter.ToInt32(file, at + 8), start = BitConverter.ToInt32(file, at + 12);
            if(length > 8 && start > 0 && start <= file.Length - length && BitConverter.ToUInt32(file, start) == 0x474E5089) {
                png = new ArraySegment<byte>(file, start, length);
            }
            return new Size(best, best);
        }
    }
}
