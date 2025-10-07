using UnityEngine;
using Unity.Collections;

namespace TexColor.Editor
{
    internal static class TextureUtils
    {
        public static byte[] GetRGBA32Bytes(Texture2D tex)
        {
            var readable = EnsureReadable(tex);
            NativeArray<byte> data = readable.GetRawTextureData<byte>();
            return data.ToArray();
        }

        public static Texture2D EnsureReadable(Texture2D tex)
        {
            if (tex.isReadable && tex.format == TextureFormat.RGBA32)
                return tex;

            var tmp = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, mipChain: false, linear: false);
            // Copy pixels via Graphics
            RenderTexture rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(tex, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            tmp.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0, false);
            tmp.Apply(false, false);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            return tmp;
        }

        public static Texture2D FromRGBA32Bytes(byte[] bytes, int width, int height)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false, linear: false);
            tex.LoadRawTextureData(bytes);
            tex.Apply(false, false);
            return tex;
        }
    }
}
