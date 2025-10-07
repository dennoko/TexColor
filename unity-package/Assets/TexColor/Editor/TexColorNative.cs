using System;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;

namespace TexColor.Editor
{
    internal static class TexColorNative
    {
#if UNITY_EDITOR_WIN
        private const string DllName = "TexColor";
#else
        private const string DllName = "TexColor"; // placeholder for other platforms later
#endif
        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "tc_get_version")]
        private static extern IntPtr tc_get_version_internal();

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "tc_process_hsv")]
        private static extern int tc_process_hsv_internal(
            int width,
            int height,
            IntPtr inRGBA,
            IntPtr outRGBA,
            float hueDelta,
            float satScale,
            float valScale
        );

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "tc_process_gamma")]
        private static extern int tc_process_gamma_internal(
            int width,
            int height,
            IntPtr inRGBA,
            IntPtr outRGBA,
            float gammaPower
        );

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "tc_process_tonecurve")]
        private static extern int tc_process_tonecurve_internal(
            int width,
            int height,
            IntPtr inRGBA,
            IntPtr outRGBA,
            IntPtr lut256
        );

        public static string GetVersion()
        {
            try
            {
                var ptr = tc_get_version_internal();
                return Marshal.PtrToStringAnsi(ptr) ?? "unknown";
            }
            catch (DllNotFoundException)
            {
                return "DLL not found";
            }
            catch (EntryPointNotFoundException)
            {
                return "Entry not found";
            }
        }

        public static bool ProcessHSV(byte[] inputRGBA, byte[] outputRGBA, int width, int height, float hueDelta, float satScale, float valScale)
        {
            if (inputRGBA == null) throw new ArgumentNullException(nameof(inputRGBA));
            if (outputRGBA == null) throw new ArgumentNullException(nameof(outputRGBA));
            if (inputRGBA.Length != width * height * 4) throw new ArgumentException("input size mismatch");
            if (outputRGBA.Length != width * height * 4) throw new ArgumentException("output size mismatch");

            var inHandle = GCHandle.Alloc(inputRGBA, GCHandleType.Pinned);
            var outHandle = GCHandle.Alloc(outputRGBA, GCHandleType.Pinned);
            try
            {
                try
                {
                    int rc = tc_process_hsv_internal(width, height, inHandle.AddrOfPinnedObject(), outHandle.AddrOfPinnedObject(), hueDelta, satScale, valScale);
                    return rc == 0;
                }
                catch (DllNotFoundException)
                {
                    return false;
                }
                catch (EntryPointNotFoundException)
                {
                    return false;
                }
            }
            finally
            {
                inHandle.Free();
                outHandle.Free();
            }
        }

        public static bool ProcessGamma(byte[] inputRGBA, byte[] outputRGBA, int width, int height, float gammaPower)
        {
            if (inputRGBA == null) throw new ArgumentNullException(nameof(inputRGBA));
            if (outputRGBA == null) throw new ArgumentNullException(nameof(outputRGBA));
            if (inputRGBA.Length != width * height * 4) throw new ArgumentException("input size mismatch");
            if (outputRGBA.Length != width * height * 4) throw new ArgumentException("output size mismatch");

            var inHandle = GCHandle.Alloc(inputRGBA, GCHandleType.Pinned);
            var outHandle = GCHandle.Alloc(outputRGBA, GCHandleType.Pinned);
            try
            {
                try
                {
                    int rc = tc_process_gamma_internal(width, height, inHandle.AddrOfPinnedObject(), outHandle.AddrOfPinnedObject(), gammaPower);
                    return rc == 0;
                }
                catch (DllNotFoundException) { return false; }
                catch (EntryPointNotFoundException) { return false; }
            }
            finally
            {
                inHandle.Free();
                outHandle.Free();
            }
        }

        public static bool ProcessToneCurve(byte[] inputRGBA, byte[] outputRGBA, int width, int height, byte[] lut256)
        {
            if (inputRGBA == null) throw new ArgumentNullException(nameof(inputRGBA));
            if (outputRGBA == null) throw new ArgumentNullException(nameof(outputRGBA));
            if (lut256 == null || lut256.Length != 256) throw new ArgumentException("lut256 must be 256 bytes");
            if (inputRGBA.Length != width * height * 4) throw new ArgumentException("input size mismatch");
            if (outputRGBA.Length != width * height * 4) throw new ArgumentException("output size mismatch");

            var inHandle = GCHandle.Alloc(inputRGBA, GCHandleType.Pinned);
            var outHandle = GCHandle.Alloc(outputRGBA, GCHandleType.Pinned);
            var lutHandle = GCHandle.Alloc(lut256, GCHandleType.Pinned);
            try
            {
                try
                {
                    int rc = tc_process_tonecurve_internal(width, height, inHandle.AddrOfPinnedObject(), outHandle.AddrOfPinnedObject(), lutHandle.AddrOfPinnedObject());
                    return rc == 0;
                }
                catch (DllNotFoundException) { return false; }
                catch (EntryPointNotFoundException) { return false; }
            }
            finally
            {
                inHandle.Free();
                outHandle.Free();
                lutHandle.Free();
            }
        }
    }
}
