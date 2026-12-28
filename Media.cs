using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace FernWatch
{
    internal class Song
    {
        public string App = "", Title = "", Artist = "";
        public bool Playing, CanSeek;
        public double Start, End, Position;
        public DateTime Read = DateTime.UtcNow;
        public byte[] Cover;

        public string Key { get { return App + "\n" + Artist + "\n" + Title; } }
        public double Length { get { return Math.Max(0.0, End - Start); } }

        public double Now
        {
            get
            {
                double at = Position - Start + (Playing ? (DateTime.UtcNow - Read).TotalSeconds : 0.0);
                return Math.Max(0.0, Length > 0.0 ? Math.Min(at, Length) : at);
            }
        }
    }

    internal static class Media
    {
        private const int CallToggle = 20, CallNext = 16, CallPrevious = 17, CallSeek = 24;
        private const int PollMs = 1000, SoonMs = 150;

        private static readonly object Gate = new object();
        private static readonly AutoResetEvent Wake = new AutoResetEvent(false);
        private static Thread worker;
        private static bool wanted;
        private static Song current;
        private static int command;
        private static double seekTo, seekedTo;
        private static DateTime seekedAt;
        private static string seekedSong;
        private static DateTime soonUntil;
        public static string Problem;

        public static Song Current { get { lock (Gate) return current; } }

        public static void Run(bool on)
        {
            lock (Gate)
            {
                if (on == wanted && (!on || worker != null))
                    return;
                wanted = on;
                if (on && worker == null)
                {
                    worker = new Thread(Loop);
                    worker.IsBackground = true;
                    worker.Name = "Fern Media";
                    worker.Start();
                }
            }
            Wake.Set();
        }

        public static void PlayPause() { Send(CallToggle, 0.0); }
        public static void Next() { Send(CallNext, 0.0); }
        public static void Previous() { Send(CallPrevious, 0.0); }

        public static void Seek(double part)
        {
            Song song = Current;
            if (song != null && song.CanSeek && song.Length > 0.0)
                Send(CallSeek, song.Start + part * song.Length);
        }

        private static void Send(int what, double seconds)
        {
            lock (Gate)
            {
                command = what;
                seekTo = seconds;
                soonUntil = DateTime.UtcNow.AddSeconds(2);
            }
            Wake.Set();
        }

        private static void Loop()
        {
            IntPtr manager = IntPtr.Zero;
            bool started = false;
            try
            {
                int hr = RoInitialize(1);
                started = hr == 0 || hr == 1;
                while (true)
                {
                    int wait;
                    bool on;
                    lock (Gate)
                    {
                        on = wanted;
                        wait = DateTime.UtcNow < soonUntil ? SoonMs : PollMs;
                    }
                    if (!on)
                    {
                        lock (Gate) current = null;
                        Wake.WaitOne();
                        continue;
                    }

                    Song song = null;
                    if (manager == IntPtr.Zero)
                        manager = GetManager();
                    if (manager != IntPtr.Zero)
                        song = Look(manager);
                    lock (Gate) current = song;
                    Wake.WaitOne(wait);
                }
            }
            catch (Exception e)
            {
                Problem = e.ToString();
            }
            finally
            {
                if (manager != IntPtr.Zero)
                    Marshal.Release(manager);
                if (started)
                    RoUninitialize();
                lock (Gate) current = null;
            }
        }

        private static IntPtr GetManager()
        {
            IntPtr factory = Factory("Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager", new Guid("2050C4EE-11A0-57DE-AED7-C97C70338245"));
            if (factory == IntPtr.Zero)
            {
                Problem = "Windows' media controls are not available";
                return IntPtr.Zero;
            }
            try
            {
                return Finish(Get(factory, 6), 8, 3000);
            }
            finally
            {
                Marshal.Release(factory);
            }
        }

        private static Song Look(IntPtr manager)
        {
            IntPtr session = Get(manager, 6);
            if (session == IntPtr.Zero)
                return null;
            IntPtr about = IntPtr.Zero, playback = IntPtr.Zero, buttons = IntPtr.Zero, timeline = IntPtr.Zero;
            try
            {
                Obey(session);

                Song last = Current;
                Song song = new Song();
                song.App = Text(session, 6);
                about = Finish(Get(session, 7), 8, 2000);
                if (about == IntPtr.Zero)
                    return last;
                song.Title = Text(about, 6);
                song.Artist = Text(about, 9);
                if (song.Title.Length == 0)
                    return null;

                playback = Get(session, 9);
                int status;
                song.Playing = playback != IntPtr.Zero && Call<ReadInt>(playback, 7)(playback, out status) == 0 && status == 4;
                buttons = playback == IntPtr.Zero ? IntPtr.Zero : Get(playback, 6);
                byte allowed;
                song.CanSeek = buttons != IntPtr.Zero && Call<ReadBool>(buttons, 20)(buttons, out allowed) == 0 && allowed != 0;

                timeline = Get(session, 8);
                if (timeline != IntPtr.Zero)
                {
                    song.Start = Seconds(timeline, 6);
                    song.End = Seconds(timeline, 7);
                    song.Position = Seconds(timeline, 10);
                    long stamp;
                    if (Call<ReadLong>(timeline, 11)(timeline, out stamp) != 0)
                        stamp = 0;
                    if (song.Key == seekedSong && stamp < seekedAt.ToFileTimeUtc() && DateTime.UtcNow < seekedAt.AddSeconds(15))
                        song.Position = Math.Min(song.End, seekedTo + (song.Playing ? (DateTime.UtcNow - seekedAt).TotalSeconds : 0.0));
                    else if (song.Playing && stamp > 0)
                    {
                        double age = (DateTime.UtcNow.ToFileTimeUtc() - stamp) / 1e7;
                        if (age > 0.0 && age < song.End - song.Position)
                            song.Position += age;
                    }
                }
                song.Read = DateTime.UtcNow;

                if (last != null && last.Key == song.Key && last.Cover != null)
                    song.Cover = last.Cover;
                else
                {
                    if (last == null || last.Key != song.Key)
                        lock (Gate) current = song;
                    byte[] cover = Cover(about);
                    if (cover != null)
                        song = new Song
                        {
                            App = song.App, Title = song.Title, Artist = song.Artist, Playing = song.Playing, CanSeek = song.CanSeek,
                            Start = song.Start, End = song.End, Position = song.Position, Read = song.Read, Cover = cover
                        };
                }
                return song;
            }
            finally
            {
                Release(timeline);
                Release(buttons);
                Release(playback);
                Release(about);
                Marshal.Release(session);
            }
        }

        private static void Obey(IntPtr session)
        {
            int what;
            double seconds;
            lock (Gate)
            {
                what = command;
                seconds = seekTo;
                command = 0;
            }
            if (what == 0)
                return;
            IntPtr operation = IntPtr.Zero;
            if (what == CallSeek)
            {
                Call<SeekCall>(session, what)(session, (long)(seconds * 1e7), out operation);
                Song song = Current;
                seekedSong = song == null ? null : song.Key;
                seekedTo = seconds;
                seekedAt = DateTime.UtcNow;
            }
            else
                operation = Get(session, what);
            if (operation == IntPtr.Zero)
                return;
            Wait(operation, 2000);
            Marshal.Release(operation);
        }

        private static byte[] Cover(IntPtr about)
        {
            const int most = 8 * 1024 * 1024;
            IntPtr reference = IntPtr.Zero, stream = IntPtr.Zero, access = IntPtr.Zero, input = IntPtr.Zero,
                factory = IntPtr.Zero, buffer = IntPtr.Zero, filled = IntPtr.Zero, bytes = IntPtr.Zero, reading;
            try
            {
                reference = Get(about, 15);
                if (reference == IntPtr.Zero)
                    return null;
                stream = Finish(Get(reference, 6), 8, 2000);
                access = As(stream, new Guid("905A0FE1-BC53-11DF-8C49-001E4FC686DA"));
                long size;
                if (access == IntPtr.Zero || Call<ReadLong>(access, 6)(access, out size) != 0 || size <= 0 || size > most)
                    return null;
                if (Call<StreamCall>(access, 8)(access, 0, out input) != 0 || input == IntPtr.Zero)
                    return null;
                factory = Factory("Windows.Storage.Streams.Buffer", new Guid("71AF914D-C10F-484B-BC50-14BC623B3A27"));
                if (factory == IntPtr.Zero || Call<BufferCall>(factory, 6)(factory, (uint)size, out buffer) != 0 || buffer == IntPtr.Zero)
                    return null;
                if (Call<ReadCall>(input, 6)(input, buffer, (uint)size, 0, out reading) != 0)
                    return null;
                filled = Finish(reading, 10, 2000);
                bytes = As(filled, new Guid("905A0FEF-BC53-11DF-8C49-001E4FC686DA"));
                int length;
                if (bytes == IntPtr.Zero || Call<ReadInt>(filled, 7)(filled, out length) != 0 || length <= 0 || length > most)
                    return null;
                IntPtr data;
                if (Call<ReadPointer>(bytes, 3)(bytes, out data) != 0 || data == IntPtr.Zero)
                    return null;
                byte[] cover = new byte[length];
                Marshal.Copy(data, cover, 0, length);
                return cover;
            }
            finally
            {
                Release(bytes);
                Release(filled);
                Release(buffer);
                Release(factory);
                Release(input);
                Release(access);
                Release(stream);
                Release(reference);
            }
        }

        [DllImport("combase.dll")]
        private static extern int RoInitialize(int model);

        [DllImport("combase.dll")]
        private static extern void RoUninitialize();

        [DllImport("combase.dll")]
        private static extern int RoGetActivationFactory(IntPtr className, ref Guid iid, out IntPtr factory);

        [DllImport("combase.dll", CharSet = CharSet.Unicode)]
        private static extern int WindowsCreateString(string source, int length, out IntPtr text);

        [DllImport("combase.dll")]
        private static extern int WindowsDeleteString(IntPtr text);

        [DllImport("combase.dll")]
        private static extern IntPtr WindowsGetStringRawBuffer(IntPtr text, out int length);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int ReadPointer(IntPtr self, out IntPtr value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int ReadBool(IntPtr self, out byte value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int ReadInt(IntPtr self, out int value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int ReadLong(IntPtr self, out long value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int SeekCall(IntPtr self, long ticks, out IntPtr operation);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int StreamCall(IntPtr self, ulong position, out IntPtr stream);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int BufferCall(IntPtr self, uint capacity, out IntPtr buffer);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int ReadCall(IntPtr self, IntPtr buffer, uint count, int options, out IntPtr operation);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int NoArguments(IntPtr self);

        private static T Call<T>(IntPtr thing, int number) where T : class
        {
            IntPtr method = Marshal.ReadIntPtr(Marshal.ReadIntPtr(thing), number * IntPtr.Size);
            return (T)(object)Marshal.GetDelegateForFunctionPointer(method, typeof(T));
        }

        private static IntPtr Get(IntPtr thing, int number)
        {
            IntPtr value;
            return Call<ReadPointer>(thing, number)(thing, out value) == 0 ? value : IntPtr.Zero;
        }

        private static double Seconds(IntPtr thing, int number)
        {
            long ticks;
            return Call<ReadLong>(thing, number)(thing, out ticks) == 0 ? ticks / 1e7 : 0.0;
        }

        private static string Text(IntPtr thing, int number)
        {
            IntPtr text = Get(thing, number);
            if (text == IntPtr.Zero)
                return "";
            int length;
            IntPtr start = WindowsGetStringRawBuffer(text, out length);
            string value = start == IntPtr.Zero ? "" : Marshal.PtrToStringUni(start, length);
            WindowsDeleteString(text);
            return value;
        }

        private static IntPtr As(IntPtr thing, Guid iid)
        {
            IntPtr other;
            return thing != IntPtr.Zero && Marshal.QueryInterface(thing, ref iid, out other) == 0 ? other : IntPtr.Zero;
        }

        private static IntPtr Factory(string name, Guid iid)
        {
            IntPtr text, factory;
            if (WindowsCreateString(name, name.Length, out text) != 0)
                return IntPtr.Zero;
            int hr = RoGetActivationFactory(text, ref iid, out factory);
            WindowsDeleteString(text);
            return hr == 0 ? factory : IntPtr.Zero;
        }

        private static IntPtr Finish(IntPtr operation, int resultNumber, int timeoutMs)
        {
            if (operation == IntPtr.Zero)
                return IntPtr.Zero;
            try
            {
                return Wait(operation, timeoutMs) ? Get(operation, resultNumber) : IntPtr.Zero;
            }
            finally
            {
                Marshal.Release(operation);
            }
        }

        private static bool Wait(IntPtr operation, int timeoutMs)
        {
            IntPtr info = As(operation, new Guid("00000036-0000-0000-C000-000000000046"));
            if (info == IntPtr.Zero)
                return false;
            try
            {
                ReadInt status = Call<ReadInt>(info, 7);
                DateTime end = DateTime.UtcNow.AddMilliseconds(timeoutMs);
                while (DateTime.UtcNow < end)
                {
                    int now;
                    if (status(info, out now) != 0)
                        return false;
                    if (now != 0)
                        return now == 1;
                    Thread.Sleep(5);
                }
                Call<NoArguments>(info, 9)(info);
                return false;
            }
            finally
            {
                Marshal.Release(info);
            }
        }

        private static void Release(IntPtr thing)
        {
            if (thing != IntPtr.Zero)
                Marshal.Release(thing);
        }
    }
}
