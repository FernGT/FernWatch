using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace FernWatch
{
    internal class VideoFixer
    {
        private const int KeepDays = 14;
        private readonly string folder;
        private readonly object gate = new object();
        private Process running;
        private string making, finished;
        private double length, done;

        public VideoFixer(string folder)
        {
            this.folder = folder;
        }

        public bool Busy { get { return running != null; } }

        public int Percent
        {
            get
            {
                lock (gate)
                    return length <= 0.0 ? 0 : (int)Math.Max(0.0, Math.Min(99.0, done / length * 100.0));
            }
        }

        public static string Find(string own)
        {
            string home = Path.Combine(own, "ffmpeg.exe");
            if (File.Exists(home))
                return home;
            string places = Environment.GetEnvironmentVariable("PATH") + ";" + Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.User) + ";" + Environment.GetEnvironmentVariable("PATH", EnvironmentVariableTarget.Machine) + ";"
                + Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft\\WinGet\\Links");
            foreach (string place in places.Split(new[] { ';' }))
            {
                try
                {
                    string path = Path.Combine(place.Trim(new[] { ' ', '"' }), "ffmpeg.exe");
                    if (Path.IsPathRooted(path) && File.Exists(path))
                        return path;
                }
                catch (ArgumentException)
                {
                }
            }
            return null;
        }

        public string PathFor(string video, bool full)
        {
            FileInfo info = new FileInfo(video);
            string about = video.ToLowerInvariant() + "|" + (info.Exists ? info.Length + "|" + info.LastWriteTimeUtc.Ticks : "");
            StringBuilder name = new StringBuilder();
            using (SHA1 hash = SHA1.Create())
                foreach (byte part in hash.ComputeHash(Encoding.UTF8.GetBytes(about)))
                    name.Append(part.ToString("x2"));
            return Path.Combine(folder, name + (full ? "-full.mp4" : "-quick.mp4"));
        }

        public string Made(string video, bool full)
        {
            string path = PathFor(video, full);
            if (!File.Exists(path))
                return null;
            try
            {
                File.SetLastWriteTimeUtc(path, DateTime.UtcNow);
            }
            catch (Exception)
            {
            }
            return path;
        }

        public void Forget(string video)
        {
            try
            {
                File.Delete(PathFor(video, false));
            }
            catch (Exception)
            {
            }
        }

        internal static string Orders(string video, string to, bool full, int threads)
        {
            return "-y -nostdin -hide_banner -nostats -progress pipe:1 -i \"" + video + "\" -map 0:V:0 -map 0:a:0? "
                + (full ? "-vf \"scale=trunc(min(1920\\,iw)/2)*2:-2\" -c:v libx264 -preset veryfast -crf 21 -pix_fmt yuv420p -threads " + threads : "-c:v copy")
                + " -c:a aac -ac 2 -b:a 192k -sn -dn -map_metadata -1 -movflags +faststart -f mp4 \"" + to + "\"";
        }

        public void Start(string tool, string video, bool full)
        {
            Cancel();
            Directory.CreateDirectory(folder);
            finished = PathFor(video, full);
            making = finished + ".part";
            lock (gate)
                length = done = 0.0;
            Process made = new Process();
            made.StartInfo = new ProcessStartInfo(tool, Orders(video, making, full, Math.Max(1, Environment.ProcessorCount / 2)))
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true
            };
            made.OutputDataReceived += (from, line) => Read(line.Data);
            made.ErrorDataReceived += (from, line) => Read(line.Data);
            made.Start();
            running = made;
            made.BeginOutputReadLine();
            made.BeginErrorReadLine();
            try
            {
                made.PriorityClass = ProcessPriorityClass.BelowNormal;
            }
            catch (Exception)
            {
            }
        }

        public bool Finished(out string path)
        {
            path = null;
            if (running == null || !running.HasExited)
                return false;
            bool good = running.ExitCode == 0;
            running.Dispose();
            running = null;
            try
            {
                if (good && new FileInfo(making).Length > 0)
                {
                    File.Delete(finished);
                    File.Move(making, finished);
                    path = finished;
                }
                else
                    File.Delete(making);
            }
            catch (IOException)
            {
                path = null;
            }
            return true;
        }

        public void Cancel()
        {
            if (running == null)
                return;
            try
            {
                if (!running.HasExited)
                {
                    running.Kill();
                    running.WaitForExit(2000);
                }
                File.Delete(making);
            }
            catch (Exception)
            {
            }
            running.Dispose();
            running = null;
        }

        public void Tidy()
        {
            if (!Directory.Exists(folder))
                return;
            foreach (string file in Directory.GetFiles(folder))
            {
                string name = Path.GetFileName(file);
                bool part = name.EndsWith(".mp4.part", StringComparison.Ordinal), old = (name.EndsWith("-full.mp4", StringComparison.Ordinal) || name.EndsWith("-quick.mp4", StringComparison.Ordinal))
                    && File.GetLastWriteTimeUtc(file) < DateTime.UtcNow.AddDays(-KeepDays);
                if (part || old)
                    File.Delete(file);
            }
        }

        private void Read(string line)
        {
            if (line == null)
                return;
            line = line.Trim();
            double seconds;
            if (line.StartsWith("Duration: ", StringComparison.Ordinal) && Clock(line.Substring(10).Split(new[] { ',' })[0], out seconds))
                lock (gate)
                    length = length <= 0.0 ? seconds : length;
            else if (line.StartsWith("out_time=", StringComparison.Ordinal) && Clock(line.Substring(9), out seconds))
                lock (gate)
                    done = seconds;
        }

        internal static bool Clock(string text, out double seconds)
        {
            seconds = 0.0;
            string[] parts = text.Trim().Split(new[] { ':' });
            double hours, minutes, rest;
            if (parts.Length != 3 || !double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out hours) || !double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out minutes)
                || !double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out rest))
                return false;
            seconds = hours * 3600.0 + minutes * 60.0 + rest;
            return true;
        }
    }
}
