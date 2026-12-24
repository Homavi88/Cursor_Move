using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;

namespace CursorMove
{
    internal sealed class ModeSettings
    {
        public int IntervalMs = 30;
        public int Step = 4;
        public int Radius = 40;
        public int StepRadius = 3;
        public int StartRadius = 0;
        public int LoopCount = 8;
        public bool IsLoop = true;
        public bool IsReverse = false;
        public int AngleCount = 6;
        public Point Point1 = new Point(200, 200);
        public Point Point2 = new Point(500, 200);
        public Point Point3 = new Point(650, 480);
        public Point Point4 = new Point(180, 480);
        public int BounceMargin = 8;
    }

    internal sealed class AppConfig
    {
        public static readonly string[] Modes = new string[]
        {
            "Random",
            "Circle",
            "LockScreen",
            "Infinity",
            "Spiral",
            "Triangle",
            "Quadrilateral",
            "Polygon",
            "RandomPoint"
        };

        public string Mode = "Random";
        public bool StopOnUserMove = true;
        public int UserMoveThresholdPx = 8;
        public bool KeepAwake = true;
        public Dictionary<string, ModeSettings> ModeMap = new Dictionary<string, ModeSettings>(StringComparer.OrdinalIgnoreCase);

        public ModeSettings SettingsFor(string mode)
        {
            ModeSettings settings;
            if (ModeMap.TryGetValue(mode, out settings) && settings != null)
            {
                return settings;
            }
            return new ModeSettings();
        }

        public static string ConfigPath()
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "CursorMove.ini");
        }

        public static AppConfig LoadOrCreate()
        {
            string path = ConfigPath();
            if (!File.Exists(path))
            {
                File.WriteAllText(path, DefaultIniText(), new UTF8Encoding(true));
            }
            return Load(path);
        }

        public static AppConfig Load(string path)
        {
            AppConfig config = CreateDefaults();
            if (!File.Exists(path))
            {
                return config;
            }

            string currentSection = "";
            string[] lines = ReadConfigLines(path);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("#"))
                {
                    continue;
                }

                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    currentSection = line.Substring(1, line.Length - 2).Trim();
                    continue;
                }

                int eq = line.IndexOf('=');
                if (eq <= 0)
                {
                    continue;
                }

                string key = line.Substring(0, eq).Trim();
                string value = line.Substring(eq + 1).Trim();
                Apply(config, currentSection, key, value);
            }

            config.Normalize();
            return config;
        }

        public static AppConfig CreateDefaults()
        {
            AppConfig config = new AppConfig();
            for (int i = 0; i < Modes.Length; i++)
            {
                if (string.Equals(Modes[i], "Random", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                config.ModeMap[Modes[i]] = new ModeSettings();
            }
            config.ModeMap["Circle"].Radius = 40;
            config.ModeMap["Infinity"].Radius = 36;
            config.ModeMap["Polygon"].Radius = 55;
            config.ModeMap["Polygon"].AngleCount = 6;
            config.ModeMap["LockScreen"].IntervalMs = 20;
            config.ModeMap["LockScreen"].Step = 3;
            config.ModeMap["RandomPoint"].IntervalMs = 35;
            config.ModeMap["RandomPoint"].Step = 6;
            return config;
        }

        private static string[] ReadConfigLines(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            Encoding encoding = Encoding.UTF8;
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            {
                encoding = new UTF8Encoding(true, true);
            }
            else
            {
                try
                {
                    encoding = new UTF8Encoding(false, true);
                    encoding.GetString(bytes);
                }
                catch (DecoderFallbackException)
                {
                    encoding = Encoding.Default;
                }
            }
            string text = encoding.GetString(bytes);
            if (text.Length > 0 && text[0] == '\uFEFF')
            {
                text = text.Substring(1);
            }
            return text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        }

        public static string DefaultIniText()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("; CursorMove — настройки рядом с программой.");
            sb.AppendLine("; Измените файл и нажмите «Перечитать настройки» или перезапустите программу.");
            sb.AppendLine();
            sb.AppendLine("; Режим: Random, Circle, LockScreen, Infinity, Spiral, Triangle, Quadrilateral, Polygon, RandomPoint");
            sb.AppendLine("mode=Random");
            sb.AppendLine();
            sb.AppendLine("; Остановить движение, если пользователь сам сдвинул мышь (true/false).");
            sb.AppendLine("stopOnUserMove=true");
            sb.AppendLine();
            sb.AppendLine("; Насколько курсор должен уйти от заданной программой точки, чтобы считать это движением пользователя, в пикселях.");
            sb.AppendLine("userMoveThresholdPx=8");
            sb.AppendLine();
            sb.AppendLine("; Пока движение включено, просить Windows не гасить экран и не уходить в сон (SetThreadExecutionState).");
            sb.AppendLine("keepAwake=true");
            sb.AppendLine();
            sb.AppendLine("[Circle]");
            sb.AppendLine("; Интервал между шагами, миллисекунды.");
            sb.AppendLine("intervalMs=30");
            sb.AppendLine("; Шаг по углу, градусы.");
            sb.AppendLine("step=4");
            sb.AppendLine("; Радиус круга, пиксели.");
            sb.AppendLine("radius=40");
            sb.AppendLine();
            sb.AppendLine("[LockScreen]");
            sb.AppendLine("; Движение по диагонали с отскоком от краёв экрана.");
            sb.AppendLine("intervalMs=20");
            sb.AppendLine("; Смещение за один шаг, пиксели.");
            sb.AppendLine("step=3");
            sb.AppendLine("; Отступ от края, при котором происходит отскок.");
            sb.AppendLine("bounceMargin=8");
            sb.AppendLine();
            sb.AppendLine("[Infinity]");
            sb.AppendLine("intervalMs=30");
            sb.AppendLine("; Шаг по параметру кривой.");
            sb.AppendLine("step=4");
            sb.AppendLine("; Размер знака бесконечности, пиксели.");
            sb.AppendLine("radius=36");
            sb.AppendLine();
            sb.AppendLine("[Spiral]");
            sb.AppendLine("intervalMs=30");
            sb.AppendLine("; На сколько пикселей растёт радиус за один полный виток.");
            sb.AppendLine("stepRadius=3");
            sb.AppendLine("; Начальный радиус, пиксели.");
            sb.AppendLine("startRadius=0");
            sb.AppendLine("; Число витков до возврата.");
            sb.AppendLine("loopCount=8");
            sb.AppendLine("; true — после конца спирали идти обратно; false — начинать заново с начала.");
            sb.AppendLine("isLoop=true");
            sb.AppendLine("; true — начинать с внешнего края и идти к центру.");
            sb.AppendLine("isReverse=false");
            sb.AppendLine();
            sb.AppendLine("[Triangle]");
            sb.AppendLine("intervalMs=30");
            sb.AppendLine("; Шаг движения к следующей вершине, пиксели.");
            sb.AppendLine("step=5");
            sb.AppendLine("point1=200, 180");
            sb.AppendLine("point2=620, 180");
            sb.AppendLine("point3=410, 500");
            sb.AppendLine();
            sb.AppendLine("[Quadrilateral]");
            sb.AppendLine("intervalMs=30");
            sb.AppendLine("step=5");
            sb.AppendLine("point1=180, 160");
            sb.AppendLine("point2=620, 160");
            sb.AppendLine("point3=680, 500");
            sb.AppendLine("point4=140, 500");
            sb.AppendLine();
            sb.AppendLine("[Polygon]");
            sb.AppendLine("intervalMs=30");
            sb.AppendLine("step=5");
            sb.AppendLine("; Число углов, не меньше 3.");
            sb.AppendLine("angleCount=6");
            sb.AppendLine("radius=55");
            sb.AppendLine();
            sb.AppendLine("[RandomPoint]");
            sb.AppendLine("intervalMs=35");
            sb.AppendLine("step=6");
            return sb.ToString();
        }

        private static void Apply(AppConfig config, string section, string key, string value)
        {
            if (string.IsNullOrEmpty(section))
            {
                if (EqualsKey(key, "mode"))
                {
                    config.Mode = value;
                }
                else if (EqualsKey(key, "stopOnUserMove"))
                {
                    config.StopOnUserMove = ParseBool(value, config.StopOnUserMove);
                }
                else if (EqualsKey(key, "userMoveThresholdPx"))
                {
                    config.UserMoveThresholdPx = ParseInt(value, config.UserMoveThresholdPx);
                }
                else if (EqualsKey(key, "keepAwake"))
                {
                    config.KeepAwake = ParseBool(value, config.KeepAwake);
                }
                return;
            }

            ModeSettings settings;
            if (!config.ModeMap.TryGetValue(section, out settings) || settings == null)
            {
                settings = new ModeSettings();
                config.ModeMap[section] = settings;
            }

            if (EqualsKey(key, "intervalMs")) settings.IntervalMs = ParseInt(value, settings.IntervalMs);
            else if (EqualsKey(key, "step")) settings.Step = ParseInt(value, settings.Step);
            else if (EqualsKey(key, "radius")) settings.Radius = ParseInt(value, settings.Radius);
            else if (EqualsKey(key, "stepRadius")) settings.StepRadius = ParseInt(value, settings.StepRadius);
            else if (EqualsKey(key, "startRadius")) settings.StartRadius = ParseInt(value, settings.StartRadius);
            else if (EqualsKey(key, "loopCount")) settings.LoopCount = ParseInt(value, settings.LoopCount);
            else if (EqualsKey(key, "isLoop")) settings.IsLoop = ParseBool(value, settings.IsLoop);
            else if (EqualsKey(key, "isReverse")) settings.IsReverse = ParseBool(value, settings.IsReverse);
            else if (EqualsKey(key, "angleCount")) settings.AngleCount = ParseInt(value, settings.AngleCount);
            else if (EqualsKey(key, "bounceMargin")) settings.BounceMargin = ParseInt(value, settings.BounceMargin);
            else if (EqualsKey(key, "point1")) settings.Point1 = ParsePoint(value, settings.Point1);
            else if (EqualsKey(key, "point2")) settings.Point2 = ParsePoint(value, settings.Point2);
            else if (EqualsKey(key, "point3")) settings.Point3 = ParsePoint(value, settings.Point3);
            else if (EqualsKey(key, "point4")) settings.Point4 = ParsePoint(value, settings.Point4);
        }

        private void Normalize()
        {
            if (!IsKnownMode(Mode))
            {
                Mode = "Random";
            }
            if (UserMoveThresholdPx < 2) UserMoveThresholdPx = 2;
            if (UserMoveThresholdPx > 80) UserMoveThresholdPx = 80;

            foreach (KeyValuePair<string, ModeSettings> pair in ModeMap)
            {
                ModeSettings s = pair.Value;
                if (s.IntervalMs < 5) s.IntervalMs = 5;
                if (s.IntervalMs > 5000) s.IntervalMs = 5000;
                if (s.Step < 1) s.Step = 1;
                if (s.Step > 200) s.Step = 200;
                if (s.Radius < 4) s.Radius = 4;
                if (s.Radius > 800) s.Radius = 800;
                if (s.StepRadius < 1) s.StepRadius = 1;
                if (s.StartRadius < 0) s.StartRadius = 0;
                if (s.LoopCount < 1) s.LoopCount = 1;
                if (s.LoopCount > 80) s.LoopCount = 80;
                if (s.AngleCount < 3) s.AngleCount = 3;
                if (s.AngleCount > 24) s.AngleCount = 24;
                if (s.BounceMargin < 1) s.BounceMargin = 1;
                if (s.BounceMargin > 80) s.BounceMargin = 80;
            }
        }

        public static bool IsKnownMode(string mode)
        {
            if (string.IsNullOrEmpty(mode))
            {
                return false;
            }
            for (int i = 0; i < Modes.Length; i++)
            {
                if (string.Equals(Modes[i], mode, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        public static string CanonicalMode(string mode)
        {
            for (int i = 0; i < Modes.Length; i++)
            {
                if (string.Equals(Modes[i], mode, StringComparison.OrdinalIgnoreCase))
                {
                    return Modes[i];
                }
            }
            return "Random";
        }

        private static bool EqualsKey(string left, string right)
        {
            return string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
        }

        private static int ParseInt(string value, int fallback)
        {
            int parsed;
            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed))
            {
                return parsed;
            }
            return fallback;
        }

        private static bool ParseBool(string value, bool fallback)
        {
            if (string.Equals(value, "true", StringComparison.OrdinalIgnoreCase) || value == "1" || string.Equals(value, "yes", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            if (string.Equals(value, "false", StringComparison.OrdinalIgnoreCase) || value == "0" || string.Equals(value, "no", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            return fallback;
        }

        private static Point ParsePoint(string value, Point fallback)
        {
            if (string.IsNullOrEmpty(value))
            {
                return fallback;
            }
            string[] parts = value.Split(new char[] { ',', ';' });
            if (parts.Length < 2)
            {
                return fallback;
            }
            int x;
            int y;
            if (int.TryParse(parts[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out x) &&
                int.TryParse(parts[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out y))
            {
                return new Point(x, y);
            }
            return fallback;
        }
    }
}
