using System;
using System.Drawing;

namespace CursorMove
{
    internal struct ScreenRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;

        public int Width
        {
            get { return Math.Max(1, Right - Left); }
        }

        public int Height
        {
            get { return Math.Max(1, Bottom - Top); }
        }

        public Point Center
        {
            get { return new Point(Left + Width / 2, Top + Height / 2); }
        }

        public Point Clamp(Point point)
        {
            int x = point.X;
            int y = point.Y;
            if (x < Left) x = Left;
            if (x > Right - 1) x = Right - 1;
            if (y < Top) y = Top;
            if (y > Bottom - 1) y = Bottom - 1;
            return new Point(x, y);
        }

        public Point ClampInside(Point point, int margin)
        {
            int pad = Math.Max(0, margin);
            int left = Left + pad;
            int top = Top + pad;
            int right = Right - 1 - pad;
            int bottom = Bottom - 1 - pad;
            if (right < left) { left = Left; right = Right - 1; }
            if (bottom < top) { top = Top; bottom = Bottom - 1; }
            int x = point.X;
            int y = point.Y;
            if (x < left) x = left;
            if (x > right) x = right;
            if (y < top) y = top;
            if (y > bottom) y = bottom;
            return new Point(x, y);
        }
    }

    internal static class ScreenGeometry
    {
        public static ScreenRect VirtualScreen()
        {
            ScreenRect rect = new ScreenRect();
            rect.Left = NativeMethods.GetSystemMetrics(NativeMethods.SM_XVIRTUALSCREEN);
            rect.Top = NativeMethods.GetSystemMetrics(NativeMethods.SM_YVIRTUALSCREEN);
            rect.Right = rect.Left + NativeMethods.GetSystemMetrics(NativeMethods.SM_CXVIRTUALSCREEN);
            rect.Bottom = rect.Top + NativeMethods.GetSystemMetrics(NativeMethods.SM_CYVIRTUALSCREEN);
            if (rect.Right <= rect.Left || rect.Bottom <= rect.Top)
            {
                rect.Left = 0;
                rect.Top = 0;
                rect.Right = Math.Max(1, NativeMethods.GetSystemMetrics(0));
                rect.Bottom = Math.Max(1, NativeMethods.GetSystemMetrics(1));
            }
            return rect;
        }
    }
}
