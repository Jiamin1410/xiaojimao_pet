using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace XiaoJiMaoDesktopPet
{
    internal enum SoundKind { Pat, Pout, Jump, Land, Eat, Cook, Gift, Score, Miss }

    // Persistent low-latency 44.1 kHz WinMM waveOut streaming mixer.
    // Keeping a tiny silent ring buffer open while sound is enabled prevents Windows
    // WASAPI/Bluetooth endpoints from clipping the first 100-200ms of short UI sounds.
    internal static class PetSound
    {
        private const int SampleRate = 44100;
        private const int BufferCount = 4;
        private const int BufferSamples = 882; // 20ms per buffer
        private const uint WaveMapper = 0xFFFFFFFFu;
        private const uint CallbackEvent = 0x00050000u;
        private const uint WhdrDone = 0x00000001u;

        [StructLayout(LayoutKind.Sequential)]
        private struct WaveFormatEx
        {
            public ushort FormatTag;
            public ushort Channels;
            public uint SamplesPerSec;
            public uint AvgBytesPerSec;
            public ushort BlockAlign;
            public ushort BitsPerSample;
            public ushort Size;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WaveHdr
        {
            public IntPtr Data;
            public uint BufferLength;
            public uint BytesRecorded;
            public IntPtr User;
            public uint Flags;
            public uint Loops;
            public IntPtr Next;
            public IntPtr Reserved;
        }

        [DllImport("winmm.dll")] private static extern uint waveOutOpen(out IntPtr handle, uint deviceId, ref WaveFormatEx format, IntPtr callback, IntPtr instance, uint flags);
        [DllImport("winmm.dll")] private static extern uint waveOutPrepareHeader(IntPtr handle, IntPtr header, uint size);
        [DllImport("winmm.dll")] private static extern uint waveOutUnprepareHeader(IntPtr handle, IntPtr header, uint size);
        [DllImport("winmm.dll")] private static extern uint waveOutWrite(IntPtr handle, IntPtr header, uint size);
        [DllImport("winmm.dll")] private static extern uint waveOutReset(IntPtr handle);
        [DllImport("winmm.dll")] private static extern uint waveOutClose(IntPtr handle);

        private struct Note
        {
            public double StartFreq, EndFreq, StartSec, DurationSec, Volume, Warmth;
            public Note(double startFreq, double endFreq, double startSec, double durationSec, double volume, double warmth = 0.25)
            {
                StartFreq = startFreq; EndFreq = endFreq;
                StartSec = startSec; DurationSec = durationSec;
                Volume = volume; Warmth = warmth;
            }
        }

        private sealed class ActiveVoice
        {
            public float[] Samples;
            public int Index;
        }

        private static readonly object sync = new object();
        private static readonly Dictionary<SoundKind, float[]> clips = new Dictionary<SoundKind, float[]>();
        private static readonly List<ActiveVoice> voices = new List<ActiveVoice>();
        private static Thread mixerThread;
        private static AutoResetEvent waveEvent;
        private static ManualResetEvent stopEvent;
        private static bool running;

        internal static float[] BuildSamples(SoundKind kind)
        {
            Note[] notes = Recipe(kind);
            double totalSec = 0;
            for (int i = 0; i < notes.Length; i++)
                totalSec = Math.Max(totalSec, notes[i].StartSec + notes[i].DurationSec);
            int count = Math.Max(1, (int)Math.Ceiling((totalSec + 0.02) * SampleRate));
            float[] buf = new float[count];

            for (int n = 0; n < notes.Length; n++)
            {
                Note note = notes[n];
                int start = Math.Max(0, (int)(note.StartSec * SampleRate));
                int len = Math.Max(1, (int)(note.DurationSec * SampleRate));
                int end = Math.Min(count, start + len);
                double phase = 0;
                for (int i = start; i < end; i++)
                {
                    double u = (i - start) / (double)len;
                    double sec = (i - start) / (double)SampleRate;
                    // Smooth exponential-feeling pitch glide
                    double freq = note.StartFreq + (note.EndFreq - note.StartFreq) * (1.0 - Math.Pow(1.0 - u, 1.5));
                    phase += 2.0 * Math.PI * freq / SampleRate;
                    // Crisp 6ms soft attack + natural resonant acoustic decay
                    double attack = sec < 0.006 ? sec / 0.006 : 1.0;
                    double decay = Math.Exp(-u * 4.2) * (1.0 - u * u * 0.15);
                    double env = attack * decay;
                    // Rich warm marimba/kalimba overtones (2nd harmonic + gentle 3rd harmonic on attack)
                    double h2 = note.Warmth * Math.Sin(phase * 2.0) * Math.Exp(-u * 2.0);
                    double h3 = (note.Warmth * 0.35) * Math.Sin(phase * 3.0) * Math.Exp(-u * 6.0);
                    double raw = (1.0 - note.Warmth * 0.45) * Math.Sin(phase) + h2 + h3;
                    buf[i] += (float)(raw * env * note.Volume);
                }
            }

            // Soft saturation limiter so overlapping notes stay warm and never clip.
            for (int i = 0; i < count; i++)
                buf[i] = (float)Math.Tanh(buf[i]);
            return buf;
        }

        internal static byte[] BuildWav(SoundKind kind)
        {
            float[] samples = BuildSamples(kind);
            int dataBytes = samples.Length * 2;
            using (MemoryStream ms = new MemoryStream(44 + dataBytes))
            using (BinaryWriter bw = new BinaryWriter(ms))
            {
                bw.Write(new char[] { 'R', 'I', 'F', 'F' });
                bw.Write(36 + dataBytes);
                bw.Write(new char[] { 'W', 'A', 'V', 'E' });
                bw.Write(new char[] { 'f', 'm', 't', ' ' });
                bw.Write(16);
                bw.Write((short)1);
                bw.Write((short)1);
                bw.Write(SampleRate);
                bw.Write(SampleRate * 2);
                bw.Write((short)2);
                bw.Write((short)16);
                bw.Write(new char[] { 'd', 'a', 't', 'a' });
                bw.Write(dataBytes);
                for (int i = 0; i < samples.Length; i++)
                {
                    int s = (int)Math.Round(samples[i] * 32767.0);
                    bw.Write((short)Math.Max(short.MinValue, Math.Min(short.MaxValue, s)));
                }
                return ms.ToArray();
            }
        }

        private static Note[] Recipe(SoundKind kind)
        {
            switch (kind)
            {
                case SoundKind.Pat:
                    // Cozy marimba triad chime (G4 -> B4 -> D5)
                    return new[] {
                        new Note(392.00, 392.00, 0.00, 0.19, 0.48, 0.30),
                        new Note(493.88, 493.88, 0.055, 0.21, 0.48, 0.30),
                        new Note(587.33, 587.33, 0.115, 0.26, 0.50, 0.28)
                    };
                case SoundKind.Pout:
                    // Cute soft descending boop (E4 -> C4)
                    return new[] {
                        new Note(349.23, 311.13, 0.00, 0.14, 0.50, 0.22),
                        new Note(293.66, 233.08, 0.09, 0.20, 0.48, 0.20)
                    };
                case SoundKind.Jump:
                    // Bouncy playful upward hop chirp
                    return new[] {
                        new Note(360.00, 740.00, 0.00, 0.18, 0.52, 0.24),
                        new Note(740.00, 880.00, 0.07, 0.18, 0.34, 0.30)
                    };
                case SoundKind.Land:
                    // Soft plush pillow thump
                    return new[] {
                        new Note(185.00, 68.00, 0.00, 0.19, 0.65, 0.18),
                        new Note(120.00, 58.00, 0.02, 0.16, 0.40, 0.12)
                    };
                case SoundKind.Eat:
                    // Two crisp cute nibble pops
                    return new[] {
                        new Note(330.00, 560.00, 0.00, 0.13, 0.50, 0.26),
                        new Note(390.00, 660.00, 0.13, 0.17, 0.52, 0.26)
                    };
                case SoundKind.Cook:
                    // Warm kitchen ding-dong arpeggio (C5 -> E5 -> G5 -> C6)
                    return new[] {
                        new Note(523.25, 523.25, 0.00, 0.22, 0.46, 0.32),
                        new Note(659.25, 659.25, 0.08, 0.24, 0.46, 0.32),
                        new Note(783.99, 783.99, 0.16, 0.26, 0.48, 0.34),
                        new Note(1046.50, 1046.50, 0.24, 0.36, 0.50, 0.35)
                    };
                case SoundKind.Gift:
                    // Sparkling music-box bell arpeggio
                    return new[] {
                        new Note(659.25, 659.25, 0.00, 0.26, 0.44, 0.38),
                        new Note(830.61, 830.61, 0.085, 0.28, 0.44, 0.38),
                        new Note(987.77, 987.77, 0.17, 0.30, 0.46, 0.38),
                        new Note(1318.51, 1318.51, 0.255, 0.40, 0.48, 0.40)
                    };
                case SoundKind.Score:
                    // Bright cheerful two-note star chime
                    return new[] {
                        new Note(783.99, 783.99, 0.00, 0.18, 0.48, 0.34),
                        new Note(1174.66, 1174.66, 0.085, 0.30, 0.50, 0.36)
                    };
                default: // Miss
                    return new[] {
                        new Note(260.00, 175.00, 0.00, 0.24, 0.52, 0.18)
                    };
            }
        }

        internal static void SetActive(bool active)
        {
            lock (sync)
            {
                if (active) StartLocked();
                else StopLocked();
            }
        }

        internal static void Shutdown()
        {
            SetActive(false);
        }

        internal static void Play(SoundKind kind, bool enabled, bool quiet)
        {
            if (!enabled || quiet) return;
            lock (sync)
            {
                if (!running) StartLocked();
                if (!running) return;
                float[] clip;
                if (!clips.TryGetValue(kind, out clip))
                {
                    clip = BuildSamples(kind);
                    clips[kind] = clip;
                }
                if (voices.Count >= 8) voices.RemoveAt(0);
                voices.Add(new ActiveVoice { Samples = clip, Index = 0 });
            }
        }

        private static void StartLocked()
        {
            if (running) return;
            try
            {
                // Pre-generate all clips once so first trigger has zero synthesis delay.
                if (clips.Count == 0)
                {
                    foreach (SoundKind k in Enum.GetValues(typeof(SoundKind)))
                        clips[k] = BuildSamples(k);
                }
                waveEvent = new AutoResetEvent(false);
                stopEvent = new ManualResetEvent(false);
                running = true;
                mixerThread = new Thread(MixerLoop) { IsBackground = true, Priority = ThreadPriority.AboveNormal, Name = "XiaoJiMaoAudio" };
                mixerThread.Start();
            }
            catch
            {
                running = false;
            }
        }

        private static void StopLocked()
        {
            if (!running) return;
            running = false;
            voices.Clear();
            ManualResetEvent stop = stopEvent;
            Thread thread = mixerThread;
            mixerThread = null;
            if (stop != null)
            {
                try { stop.Set(); } catch { }
            }
            if (thread != null && thread != Thread.CurrentThread)
            {
                Monitor.Exit(sync);
                try { thread.Join(350); }
                finally { Monitor.Enter(sync); }
            }
            if (stopEvent != null) { stopEvent.Dispose(); stopEvent = null; }
            if (waveEvent != null) { waveEvent.Dispose(); waveEvent = null; }
        }

        private static void MixerLoop()
        {
            IntPtr hWaveOut = IntPtr.Zero;
            short[][] buffers = new short[BufferCount][];
            GCHandle[] pins = new GCHandle[BufferCount];
            IntPtr[] hdrPtrs = new IntPtr[BufferCount];
            uint hdrSize = (uint)Marshal.SizeOf(typeof(WaveHdr));

            try
            {
                WaveFormatEx fmt = new WaveFormatEx
                {
                    FormatTag = 1,
                    Channels = 1,
                    SamplesPerSec = SampleRate,
                    BitsPerSample = 16,
                    BlockAlign = 2,
                    AvgBytesPerSec = SampleRate * 2,
                    Size = 0
                };

                AutoResetEvent we = waveEvent;
                ManualResetEvent se = stopEvent;
                if (we == null || se == null) return;

                if (waveOutOpen(out hWaveOut, WaveMapper, ref fmt, we.SafeWaitHandle.DangerousGetHandle(), IntPtr.Zero, CallbackEvent) != 0)
                {
                    lock (sync) running = false;
                    return;
                }

                for (int i = 0; i < BufferCount; i++)
                {
                    buffers[i] = new short[BufferSamples];
                    pins[i] = GCHandle.Alloc(buffers[i], GCHandleType.Pinned);
                    hdrPtrs[i] = Marshal.AllocHGlobal((int)hdrSize);
                    WaveHdr hdr = new WaveHdr
                    {
                        Data = pins[i].AddrOfPinnedObject(),
                        BufferLength = (uint)(BufferSamples * 2),
                        Flags = 0
                    };
                    Marshal.StructureToPtr(hdr, hdrPtrs[i], false);
                    if (waveOutPrepareHeader(hWaveOut, hdrPtrs[i], hdrSize) != 0) return;
                    FillBuffer(buffers[i]);
                    waveOutWrite(hWaveOut, hdrPtrs[i], hdrSize);
                }

                WaitHandle[] handles = new WaitHandle[] { se, we };
                while (true)
                {
                    int signaled = WaitHandle.WaitAny(handles, 200);
                    if (signaled == 0) break;
                    for (int i = 0; i < BufferCount; i++)
                    {
                        WaveHdr hdr = (WaveHdr)Marshal.PtrToStructure(hdrPtrs[i], typeof(WaveHdr));
                        if ((hdr.Flags & WhdrDone) != 0)
                        {
                            FillBuffer(buffers[i]);
                            waveOutWrite(hWaveOut, hdrPtrs[i], hdrSize);
                        }
                    }
                }
            }
            catch
            {
                lock (sync) running = false;
            }
            finally
            {
                if (hWaveOut != IntPtr.Zero)
                {
                    try { waveOutReset(hWaveOut); } catch { }
                    for (int i = 0; i < BufferCount; i++)
                    {
                        if (hdrPtrs[i] != IntPtr.Zero)
                        {
                            try { waveOutUnprepareHeader(hWaveOut, hdrPtrs[i], hdrSize); } catch { }
                            Marshal.FreeHGlobal(hdrPtrs[i]);
                        }
                        if (pins[i].IsAllocated) pins[i].Free();
                    }
                    try { waveOutClose(hWaveOut); } catch { }
                }
                else
                {
                    for (int i = 0; i < BufferCount; i++)
                    {
                        if (hdrPtrs[i] != IntPtr.Zero) Marshal.FreeHGlobal(hdrPtrs[i]);
                        if (pins[i].IsAllocated) pins[i].Free();
                    }
                }
            }
        }

        private static void FillBuffer(short[] dst)
        {
            Array.Clear(dst, 0, dst.Length);
            lock (sync)
            {
                if (voices.Count == 0) return;
                for (int i = 0; i < dst.Length; i++)
                {
                    float sum = 0;
                    for (int v = voices.Count - 1; v >= 0; v--)
                    {
                        ActiveVoice voice = voices[v];
                        if (voice.Index < voice.Samples.Length)
                        {
                            sum += voice.Samples[voice.Index++];
                        }
                        if (voice.Index >= voice.Samples.Length)
                        {
                            voices.RemoveAt(v);
                        }
                    }
                    if (sum != 0)
                    {
                        int sample = (int)Math.Round(Math.Tanh(sum) * 32767.0);
                        dst[i] = (short)Math.Max(short.MinValue, Math.Min(short.MaxValue, sample));
                    }
                }
            }
        }
    }
}
