using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace MikuDesk
{
    // Poll from the animation thread only while rhythm mode is active.
    // The endpoint meter exposes one number. It opens no audio stream.
    internal sealed class OutputPeak : IDisposable
    {
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        class MMDeviceEnumerator { }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceEnumerator
        {
            void EnumAudioEndpoints(int flow, uint stateMask, out IntPtr devices);
            void GetDefaultAudioEndpoint(int flow, int role, out IMMDevice device);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDevice
        {
            void Activate(ref Guid iid, uint context, IntPtr parameters, out IAudioMeterInformation meter);
            void OpenPropertyStore(uint mode, out IntPtr properties);
            void GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        }

        [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioMeterInformation { void GetPeakValue(out float value); }

        const int eRender = 0, eMultimedia = 1;
        const uint CLSCTX_INPROC_SERVER = 1;
        readonly Stopwatch clock = Stopwatch.StartNew();
        IMMDeviceEnumerator devices;
        IAudioMeterInformation meter;
        string currentId;
        long checkAt;
        bool disposed;

        void Refresh()
        {
            if (devices == null) devices = (IMMDeviceEnumerator)new MMDeviceEnumerator();
            IMMDevice endpoint = null;
            try
            {
                devices.GetDefaultAudioEndpoint(eRender, eMultimedia, out endpoint);
                string id;
                endpoint.GetId(out id);
                if (meter != null && currentId == id) return;
                Release(ref meter);
                Guid iid = typeof(IAudioMeterInformation).GUID;
                endpoint.Activate(ref iid, CLSCTX_INPROC_SERVER, IntPtr.Zero, out meter);
                currentId = id;
            }
            finally { Release(ref endpoint); }
        }

        internal double Read()
        {
            if (disposed) return 0;
            try
            {
                if (clock.ElapsedMilliseconds >= checkAt)
                {
                    Refresh();
                    checkAt = clock.ElapsedMilliseconds + 2000;
                }
                if (meter == null) return 0;
                float value;
                meter.GetPeakValue(out value);
                return value > 0 ? Math.Min(1.0, value) : 0;
            }
            catch (Exception)
            {
                // Missing output, unplugged endpoint or an audio service restart.
                Close();
                checkAt = clock.ElapsedMilliseconds + 2000;
                return 0;
            }
        }

        static void Release<T>(ref T item) where T : class
        {
            if (item == null) return;
            T previous = item;
            item = null;
            Marshal.ReleaseComObject(previous);
        }

        void Close()
        {
            Release(ref meter);
            Release(ref devices);
            currentId = null;
        }

        public void Dispose()
        {
            disposed = true;
            Close();
        }
    }
}
