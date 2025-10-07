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
    }
}
