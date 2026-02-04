using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

public static class RTInspector
{
    [ContextMenu("Dump RTs")]
    public static void Dump()
    {
        var rts = Resources.FindObjectsOfTypeAll<RenderTexture>();
        Array.Sort(rts, (a, b) => b.width * b.height);
        long total = 0;
        foreach (var rt in rts)
        {
            long bytes = EstimateBytes(rt);
            total += bytes;
            Debug.Log($"{rt.name}  {rt.width}x{rt.height}  {rt.graphicsFormat}  MSAA:{rt.antiAliasing}  Mip:{rt.useMipMap}  ~{bytes/1048576f:0.0} MB");
        }
        Debug.Log($"TOTAL ~{total/1048576f:0.0} MB");
    }

    static int Bpp(GraphicsFormat f) => f switch {
        GraphicsFormat.R8_UNorm => 1,
        GraphicsFormat.R16_UNorm => 2,
        GraphicsFormat.R8G8_UNorm => 2,
        GraphicsFormat.R8G8B8A8_UNorm or GraphicsFormat.R8G8B8A8_SRGB
            or GraphicsFormat.B8G8R8A8_UNorm or GraphicsFormat.B8G8R8A8_SRGB
            or GraphicsFormat.B10G11R11_UFloatPack32 => 4,
        GraphicsFormat.R16G16_SFloat or GraphicsFormat.R16G16_UNorm => 4,
        GraphicsFormat.R16G16B16A16_SFloat or GraphicsFormat.R16G16B16A16_UNorm => 8,
        GraphicsFormat.R32G32B32A32_SFloat => 16,
        _ => 4
    };
    static long EstimateBytes(RenderTexture rt)
    {
        long baseBytes = (long)rt.width * rt.height * Bpp(rt.graphicsFormat);
        if (rt.useMipMap) baseBytes = baseBytes * 133 / 100;         // ~+33%
        baseBytes *= Math.Max(1, rt.antiAliasing);                   // MSAA
        return baseBytes;
    }
}