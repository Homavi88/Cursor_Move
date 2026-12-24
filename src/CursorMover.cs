using System;
using System.Drawing;
using System.Threading;

namespace CursorMove
{
    internal sealed class CursorMover
    {
        private readonly object sync = new object();
        private Thread worker;
        private volatile bool running;
        private volatile bool stopRequested;
        private Point expected;
        private bool hasExpected;
        private int thresholdPx = 8;
        private bool stopOnUserMove = true;
        private string stopReason = "";

        public event Action<string> Stopped;

        public bool IsRunning
        {
            get { return running; }
        }

        public string StopReason
        {
            get { return stopReason; }
        }

        public void Start(AppConfig config, string requestedMode)
        {
            lock (sync)
            {
                if (running)
                {
                    return;
                }

                string mode = AppConfig.CanonicalMode(requestedMode);
                if (string.Equals(mode, "Random", StringComparison.OrdinalIgnoreCase))
                {
                    mode = PickRandomMode();
                }

                ModeSettings settings = config.SettingsFor(mode);
                thresholdPx = config.UserMoveThresholdPx;
                stopOnUserMove = config.StopOnUserMove;
                stopRequested = false;
                stopReason = "";
                hasExpected = false;
                running = true;

                worker = new Thread(new ThreadStart(delegate { Run(mode, settings); }));
                worker.IsBackground = true;
                worker.Name = "CursorMove";
                worker.Start();
            }
        }

        public void Stop(string reason)
        {
            Thread toJoin = null;
            lock (sync)
            {
                if (!running && worker == null)
                {
                    return;
                }
                stopRequested = true;
                if (string.IsNullOrEmpty(stopReason))
                {
                    stopReason = reason;
                }
                toJoin = worker;
            }

            if (toJoin != null && toJoin != Thread.CurrentThread)
            {
                toJoin.Join(2000);
            }
        }

        private void Run(string mode, ModeSettings settings)
        {
            string reason = "Движение остановлено.";
            try
            {
                ScreenRect screen = ScreenGeometry.VirtualScreen();
                Point start;
                if (!NativeMethods.TryGetCursor(out start))
                {
                    start = screen.Center;
                }

                if (string.Equals(mode, "LockScreen", StringComparison.OrdinalIgnoreCase))
                {
                    RunLockScreen(settings, screen);
                }
                else if (string.Equals(mode, "Circle", StringComparison.OrdinalIgnoreCase))
                {
                    RunCircle(settings, screen, start);
                }
                else if (string.Equals(mode, "Infinity", StringComparison.OrdinalIgnoreCase))
                {
                    RunInfinity(settings, screen, start);
                }
                else if (string.Equals(mode, "Spiral", StringComparison.OrdinalIgnoreCase))
                {
                    RunSpiral(settings, screen, start);
                }
                else if (string.Equals(mode, "Triangle", StringComparison.OrdinalIgnoreCase))
                {
                    RunPolygonPath(settings, screen, new Point[] { settings.Point1, settings.Point2, settings.Point3 });
                }
                else if (string.Equals(mode, "Quadrilateral", StringComparison.OrdinalIgnoreCase))
                {
                    RunPolygonPath(settings, screen, new Point[] { settings.Point1, settings.Point2, settings.Point3, settings.Point4 });
                }
                else if (string.Equals(mode, "Polygon", StringComparison.OrdinalIgnoreCase))
                {
                    RunRegularPolygon(settings, screen, start);
                }
                else if (string.Equals(mode, "RandomPoint", StringComparison.OrdinalIgnoreCase))
                {
                    RunRandomPoint(settings, screen);
                }
                else
                {
                    reason = "Неизвестный режим: " + mode;
                }

                if (stopRequested && !string.IsNullOrEmpty(stopReason))
                {
                    reason = stopReason;
                }
                else if (!stopRequested)
                {
                    reason = "Движение завершено.";
                }
            }
            catch (Exception ex)
            {
                reason = "Ошибка движения: " + ex.Message;
            }
            finally
            {
                running = false;
                Action<string> handler = Stopped;
                if (handler != null)
                {
                    handler(reason);
                }
            }
        }

        private void RunLockScreen(ModeSettings settings, ScreenRect screen)
        {
            Point pos;
            if (!NativeMethods.TryGetCursor(out pos))
            {
                pos = screen.Center;
            }
            pos = screen.ClampInside(pos, settings.BounceMargin);
            int vx = settings.Step;
            int vy = settings.Step;
            MoveTo(pos);

            while (!stopRequested)
            {
                if (UserInterrupted())
                {
                    return;
                }

                pos.X += vx;
                pos.Y += vy;

                if (pos.X <= screen.Left + settings.BounceMargin)
                {
                    pos.X = screen.Left + settings.BounceMargin;
                    vx = Math.Abs(vx);
                }
                else if (pos.X >= screen.Right - 1 - settings.BounceMargin)
                {
                    pos.X = screen.Right - 1 - settings.BounceMargin;
                    vx = -Math.Abs(vx);
                }

                if (pos.Y <= screen.Top + settings.BounceMargin)
                {
                    pos.Y = screen.Top + settings.BounceMargin;
                    vy = Math.Abs(vy);
                }
                else if (pos.Y >= screen.Bottom - 1 - settings.BounceMargin)
                {
                    pos.Y = screen.Bottom - 1 - settings.BounceMargin;
                    vy = -Math.Abs(vy);
                }

                MoveTo(pos);
                if (!Wait(settings.IntervalMs))
                {
                    return;
                }
            }
        }

        private void RunCircle(ModeSettings settings, ScreenRect screen, Point start)
        {
            Point center = FitCenter(screen, start, settings.Radius);
            double stepRad = settings.Step * Math.PI / 180.0;
            double angle = 0;
            while (!stopRequested)
            {
                if (UserInterrupted())
                {
                    return;
                }
                int x = (int)Math.Round(center.X + settings.Radius * Math.Cos(angle));
                int y = (int)Math.Round(center.Y + settings.Radius * Math.Sin(angle));
                MoveTo(screen.Clamp(new Point(x, y)));
                angle += stepRad;
                if (angle >= Math.PI * 2)
                {
                    angle -= Math.PI * 2;
                }
                if (!Wait(settings.IntervalMs))
                {
                    return;
                }
            }
        }

        private void RunInfinity(ModeSettings settings, ScreenRect screen, Point start)
        {
            Point center = FitCenter(screen, start, settings.Radius * 2);
            double step = settings.Step * Math.PI / 180.0;
            double t = 0;
            while (!stopRequested)
            {
                if (UserInterrupted())
                {
                    return;
                }
                double s = Math.Sin(t);
                double c = Math.Cos(t);
                double denom = 1.0 + s * s;
                int x = (int)Math.Round(center.X + (settings.Radius * 2.0) * c / denom);
                int y = (int)Math.Round(center.Y + (settings.Radius * 2.0) * s * c / denom);
                MoveTo(screen.Clamp(new Point(x, y)));
                t += step;
                if (t >= Math.PI * 2)
                {
                    t -= Math.PI * 2;
                }
                if (!Wait(settings.IntervalMs))
                {
                    return;
                }
            }
        }

        private void RunSpiral(ModeSettings settings, ScreenRect screen, Point start)
        {
            double maxTheta = settings.LoopCount * Math.PI * 2.0;
            double maxRadius = settings.StartRadius + settings.StepRadius * settings.LoopCount;
            Point center = FitCenter(screen, start, (int)Math.Ceiling(maxRadius) + 2);
            double dTheta = 0.12;

            while (!stopRequested)
            {
                if (!TraceSpiral(settings, screen, center, maxTheta, dTheta, settings.IsReverse))
                {
                    return;
                }
                if (settings.IsLoop)
                {
                    if (!TraceSpiral(settings, screen, center, maxTheta, dTheta, !settings.IsReverse))
                    {
                        return;
                    }
                }
            }
        }

        private bool TraceSpiral(ModeSettings settings, ScreenRect screen, Point center, double maxTheta, double dTheta, bool reverse)
        {
            if (reverse)
            {
                for (double theta = maxTheta; theta >= 0 && !stopRequested; theta -= dTheta)
                {
                    if (!StepSpiral(settings, screen, center, theta))
                    {
                        return false;
                    }
                }
            }
            else
            {
                for (double theta = 0; theta <= maxTheta && !stopRequested; theta += dTheta)
                {
                    if (!StepSpiral(settings, screen, center, theta))
                    {
                        return false;
                    }
                }
            }
            return !stopRequested;
        }

        private bool StepSpiral(ModeSettings settings, ScreenRect screen, Point center, double theta)
        {
            if (UserInterrupted())
            {
                return false;
            }
            double turns = theta / (Math.PI * 2.0);
            double radius = settings.StartRadius + settings.StepRadius * turns;
            int x = (int)Math.Round(center.X + radius * Math.Cos(theta));
            int y = (int)Math.Round(center.Y + radius * Math.Sin(theta));
            MoveTo(screen.Clamp(new Point(x, y)));
            return Wait(settings.IntervalMs);
        }

        private void RunRegularPolygon(ModeSettings settings, ScreenRect screen, Point start)
        {
            Point center = FitCenter(screen, start, settings.Radius);
            Point[] points = new Point[settings.AngleCount];
            for (int i = 0; i < settings.AngleCount; i++)
            {
                double angle = -Math.PI / 2.0 + (Math.PI * 2.0 * i / settings.AngleCount);
                int x = (int)Math.Round(center.X + settings.Radius * Math.Cos(angle));
                int y = (int)Math.Round(center.Y + settings.Radius * Math.Sin(angle));
                points[i] = screen.Clamp(new Point(x, y));
            }
            RunPolygonPath(settings, screen, points);
        }

        private void RunPolygonPath(ModeSettings settings, ScreenRect screen, Point[] rawPoints)
        {
            Point[] points = new Point[rawPoints.Length];
            for (int i = 0; i < rawPoints.Length; i++)
            {
                points[i] = screen.Clamp(rawPoints[i]);
            }

            Point current;
            if (!NativeMethods.TryGetCursor(out current))
            {
                current = points[0];
            }

            int index = 0;
            while (!stopRequested)
            {
                if (!WalkTo(settings, screen, current, points[index]))
                {
                    return;
                }
                current = points[index];
                index++;
                if (index >= points.Length)
                {
                    index = 0;
                }
            }
        }

        private void RunRandomPoint(ModeSettings settings, ScreenRect screen)
        {
            Random random = new Random();
            Point current;
            if (!NativeMethods.TryGetCursor(out current))
            {
                current = screen.Center;
            }

            while (!stopRequested)
            {
                int x = random.Next(screen.Left + 4, Math.Max(screen.Left + 5, screen.Right - 4));
                int y = random.Next(screen.Top + 4, Math.Max(screen.Top + 5, screen.Bottom - 4));
                Point target = new Point(x, y);
                if (!WalkTo(settings, screen, current, target))
                {
                    return;
                }
                current = target;
            }
        }

        private bool WalkTo(ModeSettings settings, ScreenRect screen, Point from, Point to)
        {
            Point current = from;
            MoveTo(screen.Clamp(current));
            while (!stopRequested)
            {
                if (UserInterrupted())
                {
                    return false;
                }

                int dx = to.X - current.X;
                int dy = to.Y - current.Y;
                double distance = Math.Sqrt(dx * dx + dy * dy);
                if (distance <= settings.Step)
                {
                    MoveTo(screen.Clamp(to));
                    return Wait(settings.IntervalMs);
                }

                int stepX = (int)Math.Round(dx / distance * settings.Step);
                int stepY = (int)Math.Round(dy / distance * settings.Step);
                if (stepX == 0 && stepY == 0)
                {
                    stepX = dx == 0 ? 0 : (dx > 0 ? 1 : -1);
                    stepY = dy == 0 ? 0 : (dy > 0 ? 1 : -1);
                }
                current = new Point(current.X + stepX, current.Y + stepY);
                MoveTo(screen.Clamp(current));
                if (!Wait(settings.IntervalMs))
                {
                    return false;
                }
            }
            return false;
        }

        private void MoveTo(Point point)
        {
            if (!NativeMethods.SendAbsoluteMouseMove(point.X, point.Y))
            {
                NativeMethods.SetCursorPos(point.X, point.Y);
            }

            Point actual = point;
            bool arrived = false;
            for (int i = 0; i < 40; i++)
            {
                if (NativeMethods.TryGetCursor(out actual) && Near(actual, point, 2))
                {
                    arrived = true;
                    break;
                }
                Thread.Sleep(2);
            }

            if (!arrived)
            {
                NativeMethods.SetCursorPos(point.X, point.Y);
                if (NativeMethods.TryGetCursor(out actual) && Near(actual, point, 2))
                {
                    arrived = true;
                }
            }

            expected = arrived ? actual : point;
            hasExpected = true;
        }

        private static bool Near(Point left, Point right, int tolerance)
        {
            return Math.Abs(left.X - right.X) <= tolerance && Math.Abs(left.Y - right.Y) <= tolerance;
        }

        private bool Wait(int intervalMs)
        {
            int remaining = intervalMs;
            while (remaining > 0 && !stopRequested)
            {
                if (UserInterrupted())
                {
                    return false;
                }
                int slice = remaining > 20 ? 20 : remaining;
                Thread.Sleep(slice);
                remaining -= slice;
            }
            return !stopRequested && !UserInterrupted();
        }

        private bool UserInterrupted()
        {
            if (!stopOnUserMove || !hasExpected)
            {
                return false;
            }
            Point current;
            if (!NativeMethods.TryGetCursor(out current))
            {
                return false;
            }
            int dx = Math.Abs(current.X - expected.X);
            int dy = Math.Abs(current.Y - expected.Y);
            if (dx <= thresholdPx && dy <= thresholdPx)
            {
                return false;
            }

            // SendInput can still be in flight. If the cursor is only now reaching
            // the point this program just requested, that is not a user move.
            Point settled;
            if (NativeMethods.TryGetCursor(out settled) && Near(settled, expected, thresholdPx))
            {
                expected = settled;
                return false;
            }
            if (dx > thresholdPx || dy > thresholdPx)
            {
                stopRequested = true;
                stopReason = "Движение остановлено: курсор сдвинут пользователем.";
                return true;
            }
            return false;
        }

        private static Point FitCenter(ScreenRect screen, Point preferred, int radius)
        {
            int margin = Math.Max(8, radius + 4);
            return screen.ClampInside(preferred, margin);
        }

        private static string PickRandomMode()
        {
            string[] choices = new string[]
            {
                "Circle",
                "LockScreen",
                "Infinity",
                "Spiral",
                "Triangle",
                "Quadrilateral",
                "Polygon",
                "RandomPoint"
            };
            Random random = new Random();
            return choices[random.Next(choices.Length)];
        }
    }
}
