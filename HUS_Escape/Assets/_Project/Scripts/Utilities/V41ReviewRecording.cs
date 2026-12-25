#if HUS_V7_VISUAL_REPLAY && UNITY_STANDALONE_WIN
using System;
using System.Globalization;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HUSEscape.World
{
    // Opt-in only, created by the isolated replay harness. Capture the presented camera and listener mix.
    internal sealed class V41ReviewRecording : IDisposable
    {
        private readonly object audioLock = new object();
        private readonly MemoryStream pcm = new MemoryStream();
        private readonly StreamWriter frames;
        private readonly string folder;
        private readonly int sampleRate = AudioSettings.outputSampleRate;
        private double startDsp = double.NaN;
        private int channels;
        private bool closed;
        private readonly int imageWidth, imageHeight;
        private RenderTexture buffer;
        private Texture2D pixels;
        private V41ReviewAudio listener;

        internal V41ReviewRecording(string folder, bool hd)
        {
            this.folder = folder;
            bool fullHd = Array.IndexOf(Environment.GetCommandLineArgs(), "-hus-v441-review-1080") >= 0;
            imageWidth = fullHd ? 1920 : hd ? 1280 : 960;
            imageHeight = fullHd ? 1080 : hd ? 720 : 540;
            frames = new StreamWriter(Path.Combine(folder, "av-frames.tsv"));
        }

        internal void BindListener()
        {
            var camera = Camera.main;
            if (!camera || !camera.TryGetComponent<AudioListener>(out var target) || !target.enabled)
                target = Object.FindAnyObjectByType<AudioListener>();
            if (!target || (listener && listener.gameObject == target.gameObject)) return;
            if (listener) listener.Sink = null;
            listener = target.gameObject.AddComponent<V41ReviewAudio>();
            listener.Sink = this;
        }

        internal void Record(float[] samples, int count, double dsp)
        {
            lock (audioLock)
            {
                if (closed || (channels != 0 && channels != count)) return;
                if (double.IsNaN(startDsp)) { startDsp = dsp; channels = count; }
                foreach (float sample in samples)
                {
                    short value = (short)(Math.Max(-1f, Math.Min(1f, sample)) * 32767f);
                    pcm.WriteByte((byte)value);
                    pcm.WriteByte((byte)(value >> 8));
                }
            }
        }

        internal void Capture(string path)
        {
            double time = AudioSettings.dspTime;
            var screenshot = ScreenCapture.CaptureScreenshotAsTexture();
            if (!screenshot) return;
            if (!buffer)
            {
                buffer = new RenderTexture(imageWidth, imageHeight, 0);
                pixels = new Texture2D(imageWidth, imageHeight, TextureFormat.RGB24, false);
            }
            var previous = RenderTexture.active;
            try
            {
                Graphics.Blit(screenshot, buffer);
                RenderTexture.active = buffer;
                pixels.ReadPixels(new Rect(0,0,imageWidth,imageHeight), 0, 0, false);
                File.WriteAllBytes(path, pixels.EncodeToJPG(87));
                frames.WriteLine(Path.GetFileName(path) + "	" + time.ToString("F6", CultureInfo.InvariantCulture));
            }
            finally
            {
                RenderTexture.active = previous;

                Object.Destroy(screenshot);
            }
        }

        public void Dispose()
        {
            lock (audioLock)
            {
                if (closed) return;
                closed = true;
                frames.Dispose();
                if (listener) listener.Sink = null;
                if (buffer) Object.Destroy(buffer);
                if (pixels) Object.Destroy(pixels);
                if (pcm.Length < 2) { pcm.Dispose(); return; }
                using var stream = File.Create(Path.Combine(folder, "listener.wav"));
                using var writer = new BinaryWriter(stream);
                writer.Write(0x46464952);
                writer.Write((int)pcm.Length + 36);
                writer.Write(0x45564157);
                writer.Write(0x20746D66);
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)channels);
                writer.Write(sampleRate);
                writer.Write(sampleRate * channels * 2);
                writer.Write((short)(channels * 2));
                writer.Write((short)16);
                writer.Write(0x61746164);
                writer.Write((int)pcm.Length);
                pcm.WriteTo(stream);
                pcm.Dispose();
                File.WriteAllText(Path.Combine(folder, "audio-start.txt"), startDsp.ToString("F6", CultureInfo.InvariantCulture));
            }
        }
    }

    internal sealed class V41ReviewAudio : MonoBehaviour
    {
        internal volatile V41ReviewRecording Sink;
        private void OnAudioFilterRead(float[] data, int channels) => Sink?.Record(data, channels, AudioSettings.dspTime);
    }
}
#endif
