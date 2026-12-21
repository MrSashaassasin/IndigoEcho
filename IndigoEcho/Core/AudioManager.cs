using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace IndigoEcho.Core
{
    public enum Sfx
    {
        Jump,
        DoubleJump,
        Crystal,
        Hurt,
        Heal,
        Stomp,
        Checkpoint,
        Portal,
        Click,
        Land,
        GameOver,
        Victory
    }

    /// <summary>
    /// Звуковая подсистема.
    /// Музыка (MP3) проигрывается через MCI (winmm), звуковые эффекты синтезируются
    /// процедурно в 16-битный PCM и выводятся через waveOut, поэтому несколько
    /// эффектов могут звучать одновременно и имеют отдельную громкость.
    /// </summary>
    public sealed class AudioManager : IDisposable
    {
        public static AudioManager Instance { get; } = new();

        private const string Alias = "ie_bgm";
        private const int SampleRate = 44100;

        private int _musicVolume = 50;
        private int _sfxVolume = 70;
        private bool _musicOpened;
        private bool _musicPaused;

        private AudioManager() { }

        // ------------------------------------------------------------------
        // Громкость
        // ------------------------------------------------------------------

        /// <summary>Совместимый псевдоним громкости музыки.</summary>
        public int Volume
        {
            get => MusicVolume;
            set => MusicVolume = value;
        }

        public int MusicVolume
        {
            get => _musicVolume;
            set
            {
                _musicVolume = Math.Clamp(value, 0, 100);
                ApplyMusicVolume();
            }
        }

        public int SfxVolume
        {
            get => _sfxVolume;
            set
            {
                _sfxVolume = Math.Clamp(value, 0, 100);
                ApplySfxVolume();
            }
        }

        // ------------------------------------------------------------------
        // Музыка (MCI)
        // ------------------------------------------------------------------

        [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
        private static extern int mciSendString(string command, string? returnValue, int returnLength, IntPtr winHandle);

        private static int Mci(string cmd) => mciSendString(cmd, null, 0, IntPtr.Zero);

        private void ApplyMusicVolume()
        {
            if (_musicOpened)
                Mci($"setaudio {Alias} volume to {_musicVolume * 10}");
        }

        public void PlayLoop(string fullPath)
        {
            Stop();
            int open = Mci($"open \"{fullPath}\" type mpegvideo alias {Alias}");
            if (open != 0) return;
            _musicOpened = true;
            _musicPaused = false;
            ApplyMusicVolume();
            Mci($"play {Alias} repeat");
        }

        public void PauseMusic()
        {
            if (!_musicOpened || _musicPaused) return;
            Mci($"pause {Alias}");
            _musicPaused = true;
        }

        public void ResumeMusic()
        {
            if (!_musicOpened || !_musicPaused) return;
            Mci($"resume {Alias}");
            _musicPaused = false;
        }

        public void Stop()
        {
            if (_musicOpened)
            {
                Mci($"stop {Alias}");
                Mci($"close {Alias}");
            }
            _musicOpened = false;
            _musicPaused = false;
        }

        // ------------------------------------------------------------------
        // Звуковые эффекты (синтез PCM + waveOut)
        // ------------------------------------------------------------------

        private enum WaveShape { Sine, Triangle, Square, Saw, Noise }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct WaveFormatEx
        {
            public ushort wFormatTag;
            public ushort nChannels;
            public uint nSamplesPerSec;
            public uint nAvgBytesPerSec;
            public ushort nBlockAlign;
            public ushort wBitsPerSample;
            public ushort cbSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WaveHdr
        {
            public IntPtr lpData;
            public uint dwBufferLength;
            public uint dwBytesRecorded;
            public IntPtr dwUser;
            public uint dwFlags;
            public uint dwLoops;
            public IntPtr lpNext;
            public IntPtr lpReserved;
        }

        [DllImport("winmm.dll")] private static extern int waveOutOpen(out IntPtr hWaveOut, uint uDeviceID, ref WaveFormatEx lpFormat, IntPtr dwCallback, IntPtr dwInstance, uint dwFlags);
        [DllImport("winmm.dll")] private static extern int waveOutClose(IntPtr hwo);
        [DllImport("winmm.dll")] private static extern int waveOutPrepareHeader(IntPtr hwo, IntPtr pwh, uint cbwh);
        [DllImport("winmm.dll")] private static extern int waveOutWrite(IntPtr hwo, IntPtr pwh, uint cbwh);
        [DllImport("winmm.dll")] private static extern int waveOutReset(IntPtr hwo);
        [DllImport("winmm.dll")] private static extern int waveOutUnprepareHeader(IntPtr hwo, IntPtr pwh, uint cbwh);
        [DllImport("winmm.dll")] private static extern int waveOutSetVolume(IntPtr hwo, uint dwVolume);

        private sealed class Voice
        {
            public IntPtr Handle;
            public IntPtr Data;
            public IntPtr Header;
            public int Length;
        }

        private readonly Dictionary<Sfx, Voice> _voices = new();
        private readonly HashSet<Sfx> _unavailable = new();
        private readonly Random _noise = new(7);
        private bool _shutdown;

        private void ApplySfxVolume()
        {
            uint v = (uint)(_sfxVolume * 655.35f);
            uint packed = (v << 16) | v;
            foreach (var voice in _voices.Values)
                waveOutSetVolume(voice.Handle, packed);
        }

        public void PlaySfx(Sfx id)
        {
            if (_shutdown || _sfxVolume <= 0 || _unavailable.Contains(id)) return;
            try
            {
                if (!_voices.TryGetValue(id, out var voice))
                {
                    byte[] pcm = Synthesize(id);
                    var fmt = new WaveFormatEx
                    {
                        wFormatTag = 1,
                        nChannels = 1,
                        nSamplesPerSec = SampleRate,
                        nAvgBytesPerSec = SampleRate * 2,
                        nBlockAlign = 2,
                        wBitsPerSample = 16,
                        cbSize = 0
                    };
                    if (waveOutOpen(out IntPtr hwo, 0xFFFFFFFF, ref fmt, IntPtr.Zero, IntPtr.Zero, 0) != 0)
                    {
                        _unavailable.Add(id);
                        return;
                    }

                    IntPtr data = Marshal.AllocHGlobal(pcm.Length);
                    Marshal.Copy(pcm, 0, data, pcm.Length);
                    IntPtr headerPtr = Marshal.AllocHGlobal(Marshal.SizeOf<WaveHdr>());
                    var hdr = new WaveHdr { lpData = data, dwBufferLength = (uint)pcm.Length };
                    Marshal.StructureToPtr(hdr, headerPtr, false);
                    if (waveOutPrepareHeader(hwo, headerPtr, (uint)Marshal.SizeOf<WaveHdr>()) != 0)
                    {
                        Marshal.FreeHGlobal(headerPtr);
                        Marshal.FreeHGlobal(data);
                        waveOutClose(hwo);
                        _unavailable.Add(id);
                        return;
                    }

                    voice = new Voice { Handle = hwo, Data = data, Header = headerPtr, Length = pcm.Length };
                    _voices[id] = voice;
                }
                else
                {
                    waveOutReset(voice.Handle);
                }

                uint vol = (uint)(_sfxVolume * 655.35f);
                waveOutSetVolume(voice.Handle, (vol << 16) | vol);
                waveOutWrite(voice.Handle, voice.Header, (uint)Marshal.SizeOf<WaveHdr>());
            }
            catch
            {
                _unavailable.Add(id);
            }
        }

        // ------------------------------------------------------------------
        // Процедурный синтез эффектов
        // ------------------------------------------------------------------

        private static byte[] Synthesize(Sfx id)
        {
            var buf = new List<float>();
            switch (id)
            {
                case Sfx.Jump:
                    Tone(buf, 0f, 0.14f, 320f, 760f, 0.30f, WaveShape.Triangle, 2.5f);
                    break;
                case Sfx.DoubleJump:
                    Tone(buf, 0f, 0.16f, 520f, 1100f, 0.26f, WaveShape.Triangle, 2.2f);
                    Tone(buf, 0.02f, 0.12f, 780f, 1560f, 0.10f, WaveShape.Sine, 4f);
                    break;
                case Sfx.Crystal:
                    Tone(buf, 0f, 0.10f, 1318.5f, 1318.5f, 0.28f, WaveShape.Sine, 5f);
                    Tone(buf, 0.07f, 0.16f, 1975.5f, 1975.5f, 0.26f, WaveShape.Sine, 5f);
                    break;
                case Sfx.Hurt:
                    Tone(buf, 0f, 0.26f, 300f, 90f, 0.32f, WaveShape.Saw, 1.5f);
                    Tone(buf, 0f, 0.09f, 1f, 1f, 0.16f, WaveShape.Noise, 2f);
                    break;
                case Sfx.Heal:
                    Tone(buf, 0f, 0.16f, 523.25f, 523.25f, 0.24f, WaveShape.Sine, 3f);
                    Tone(buf, 0.07f, 0.16f, 659.25f, 659.25f, 0.24f, WaveShape.Sine, 3f);
                    Tone(buf, 0.14f, 0.16f, 783.99f, 783.99f, 0.24f, WaveShape.Sine, 3f);
                    Tone(buf, 0.21f, 0.22f, 1046.5f, 1046.5f, 0.24f, WaveShape.Sine, 3f);
                    break;
                case Sfx.Stomp:
                    Tone(buf, 0f, 0.16f, 190f, 60f, 0.36f, WaveShape.Sine, 2.5f);
                    Tone(buf, 0f, 0.06f, 1f, 1f, 0.20f, WaveShape.Noise, 3f);
                    break;
                case Sfx.Checkpoint:
                    Tone(buf, 0f, 0.22f, 659.25f, 659.25f, 0.26f, WaveShape.Triangle, 3f);
                    Tone(buf, 0.10f, 0.25f, 987.77f, 987.77f, 0.26f, WaveShape.Triangle, 3f);
                    Tone(buf, 0.20f, 0.30f, 1318.5f, 1318.5f, 0.18f, WaveShape.Sine, 3f);
                    break;
                case Sfx.Portal:
                    {
                        float[] notes = { 440f, 554.37f, 659.25f, 880f, 1108.7f };
                        for (int i = 0; i < notes.Length; i++)
                            Tone(buf, i * 0.07f, 0.22f, notes[i], notes[i], 0.22f, WaveShape.Sine, 3f);
                        Tone(buf, 0.35f, 0.50f, 1318.5f, 1318.5f, 0.16f, WaveShape.Sine, 2f);
                    }
                    break;
                case Sfx.Click:
                    Tone(buf, 0f, 0.045f, 880f, 880f, 0.22f, WaveShape.Square, 5f);
                    break;
                case Sfx.Land:
                    Tone(buf, 0f, 0.09f, 130f, 55f, 0.24f, WaveShape.Sine, 4f);
                    Tone(buf, 0f, 0.035f, 1f, 1f, 0.08f, WaveShape.Noise, 3f);
                    break;
                case Sfx.GameOver:
                    {
                        float[] notes = { 392f, 329.63f, 261.63f, 196f };
                        for (int i = 0; i < notes.Length; i++)
                            Tone(buf, i * 0.18f, 0.30f, notes[i], notes[i], 0.26f, WaveShape.Triangle, 2f);
                    }
                    break;
                case Sfx.Victory:
                    {
                        float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f };
                        for (int i = 0; i < notes.Length; i++)
                            Tone(buf, i * 0.10f, 0.18f, notes[i], notes[i], 0.24f, WaveShape.Triangle, 2.5f);
                        Tone(buf, 0.52f, 0.60f, 1046.5f, 1046.5f, 0.15f, WaveShape.Sine, 1.5f);
                        Tone(buf, 0.52f, 0.60f, 1318.5f, 1318.5f, 0.13f, WaveShape.Sine, 1.5f);
                        Tone(buf, 0.52f, 0.60f, 1568f, 1568f, 0.12f, WaveShape.Sine, 1.5f);
                    }
                    break;
            }

            int count = Math.Max(1, buf.Count);
            byte[] pcm = new byte[count * 2];
            for (int i = 0; i < count; i++)
            {
                float s = Math.Clamp(buf[i], -0.95f, 0.95f);
                short v = (short)(s * short.MaxValue);
                pcm[i * 2] = (byte)(v & 0xFF);
                pcm[i * 2 + 1] = (byte)((v >> 8) & 0xFF);
            }
            return pcm;
        }

        private static void Tone(List<float> buf, float startSec, float durSec, float f0, float f1, float amp, WaveShape shape, float decay)
        {
            int start = (int)(startSec * SampleRate);
            int len = (int)(durSec * SampleRate);
            int need = start + len;
            while (buf.Count < need) buf.Add(0f);

            double phase = 0;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float freq = f0 + (f1 - f0) * t;
                phase += freq / SampleRate;
                if (phase >= 1.0) phase -= 1.0;
                double p = phase;

                float value;
                switch (shape)
                {
                    case WaveShape.Sine: value = MathF.Sin((float)(p * Math.PI * 2)); break;
                    case WaveShape.Triangle: value = (float)(4 * Math.Abs(p - 0.5) - 1); break;
                    case WaveShape.Square: value = p < 0.5 ? 0.7f : -0.7f; break;
                    case WaveShape.Saw: value = (float)(2 * p - 1); break;
                    default:
                        value = (float)(Random.Shared.NextDouble() * 2 - 1);
                        break;
                }

                float time = (float)i / SampleRate;
                float attack = MathF.Min(1f, time / 0.004f);
                float release = MathF.Min(1f, (1f - t) / 0.12f);
                float env = attack * release * MathF.Exp(-decay * time);
                buf[start + i] += value * amp * env;
            }
        }

        public void Shutdown()
        {
            _shutdown = true;
            Stop();
            foreach (var v in _voices.Values)
            {
                try
                {
                    waveOutReset(v.Handle);
                    waveOutUnprepareHeader(v.Handle, v.Header, (uint)Marshal.SizeOf<WaveHdr>());
                    waveOutClose(v.Handle);
                }
                catch { }
                Marshal.FreeHGlobal(v.Header);
                Marshal.FreeHGlobal(v.Data);
            }
            _voices.Clear();
        }

        public void Dispose() => Shutdown();
    }
}
