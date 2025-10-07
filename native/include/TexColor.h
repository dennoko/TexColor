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

// Apply gamma power to RGB channels (A unchanged): out = in^gammaPower in linearized [0,1] domain.
// - gammaPower: typical 0.1..4.0, 1.0 = no change
TC_API int tc_process_gamma(
  int width,
  int height,
  const uint8_t* inRGBA,
  uint8_t* outRGBA,
  float gammaPower
);

// Apply tone curve via 256-entry LUT to RGB (A unchanged). LUT values are 0..255 mapping.
// - lut256: pointer to 256-byte array
TC_API int tc_process_tonecurve(
  int width,
  int height,
  const uint8_t* inRGBA,
  uint8_t* outRGBA,
  const uint8_t* lut256
);

}
