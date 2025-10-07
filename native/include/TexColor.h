#pragma once

#include <stdint.h>
#include <stddef.h>

#ifdef _WIN32
  #ifdef TexColor_EXPORTS
    #define TC_API __declspec(dllexport)
  #else
    #define TC_API __declspec(dllimport)
  #endif
#else
  #define TC_API
#endif

extern "C" {

// Returns semantic version string of the DLL build.
TC_API const char* tc_get_version();

// Process HSV adjustments on an RGBA32 (8-bit per channel) image buffer in-place or out buffer.
// - width, height: image size in pixels
// - inRGBA: pointer to input buffer (size = width*height*4)
// - outRGBA: pointer to output buffer (size = width*height*4)
// - hueDelta: degrees [-180, 180]
// - satScale: multiply saturation (1.0 = no change)
// - valScale: multiply value/brightness (1.0 = no change)
// Note: Currently assumes sRGB gamma; future versions can add gamma-aware conversions.
TC_API int tc_process_hsv(
    int width,
    int height,
    const uint8_t* inRGBA,
    uint8_t* outRGBA,
    float hueDelta,
    float satScale,
    float valScale
);

}
