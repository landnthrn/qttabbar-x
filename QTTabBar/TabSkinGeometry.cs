using System;
using System.Drawing;
using System.Windows.Forms;

namespace QTTabBarLib {
    internal static class TabSkinGeometry {
        internal static int GetTabAdvance(int tabWidth, int overlapPixels) {
            return Math.Max(1, tabWidth - overlapPixels);
        }

        internal static Rectangle ApplyContentMargins(Rectangle rectangle, Padding margin) {
            int left = Math.Min(margin.Left, Math.Max(0, rectangle.Width - 1));
            int right = Math.Min(margin.Right, Math.Max(0, rectangle.Width - left - 1));
            int top = Math.Min(margin.Top, Math.Max(0, rectangle.Height - 1));
            int bottom = Math.Min(margin.Bottom, Math.Max(0, rectangle.Height - top - 1));
            return new Rectangle(
                    rectangle.X + left,
                    rectangle.Y + top,
                    Math.Max(1, rectangle.Width - left - right),
                    Math.Max(1, rectangle.Height - top - bottom));
        }

        // the middle part of a picture that fills a space without being distorted.
        internal static Rectangle PartThatFills(Size space, Size picture) {
            double scale = Math.Max((double)space.Width / picture.Width, (double)space.Height / picture.Height);
            int width = Math.Max(1, Math.Min(picture.Width, (int)Math.Round(space.Width / scale)));
            int height = Math.Max(1, Math.Min(picture.Height, (int)Math.Round(space.Height / scale)));
            return new Rectangle((picture.Width - width) / 2, (picture.Height - height) / 2, width, height);
        }

        // the pixel of a picture that is shown at a point, or -1 if there is none.
        internal static Point PointInPicture(Point point, Size space, Size picture, StretchMode stretch, Padding margin) {
            switch(stretch) {
                case StretchMode.Full:
                    return new Point(
                            MapNineSliceCoordinate(point.X, space.Width, picture.Width, margin.Left, margin.Right),
                            MapNineSliceCoordinate(point.Y, space.Height, picture.Height, margin.Top, margin.Bottom));

                case StretchMode.Fill:
                    Rectangle part = PartThatFills(space, picture);
                    return new Point(
                            part.X + Math.Max(0, Math.Min(part.Width - 1, point.X * part.Width / Math.Max(1, space.Width))),
                            part.Y + Math.Max(0, Math.Min(part.Height - 1, point.Y * part.Height / Math.Max(1, space.Height))));

                case StretchMode.Tile:
                    return new Point(Math.Max(0, point.X) % picture.Width, Math.Max(0, point.Y) % picture.Height);

                default:
                    return point.X < picture.Width && point.Y < picture.Height ? point : new Point(-1, -1);
            }
        }

        internal static int MapNineSliceCoordinate(int coordinate, int destinationLength,
                int sourceLength, int leadingMargin, int trailingMargin) {
            if(sourceLength <= 1 || destinationLength <= 1) {
                return 0;
            }
            coordinate = Math.Max(0, Math.Min(coordinate, destinationLength - 1));
            int leading = Math.Max(0, Math.Min(leadingMargin,
                    Math.Min(destinationLength - 1, sourceLength - 1)));
            int trailing = Math.Max(0, Math.Min(trailingMargin,
                    Math.Min(destinationLength - leading - 1, sourceLength - leading - 1)));
            if(coordinate < leading) {
                return coordinate;
            }
            if(coordinate >= destinationLength - trailing) {
                return sourceLength - (destinationLength - coordinate);
            }

            int destinationCenter = destinationLength - leading - trailing;
            int sourceCenter = sourceLength - leading - trailing;
            if(destinationCenter <= 0 || sourceCenter <= 0) {
                return Math.Min(leading, sourceLength - 1);
            }
            int mapped = leading + (int)((long)(coordinate - leading) * sourceCenter / destinationCenter);
            return Math.Max(0, Math.Min(mapped, sourceLength - 1));
        }
    }
}
