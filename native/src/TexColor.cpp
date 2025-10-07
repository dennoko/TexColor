#include "TexColor.h"
#include <cmath>
#include <vector>
#include <algorithm>
#include <cstring>

#ifdef TEXCOLOR_HAS_OPENCV
  #include <opencv2/core.hpp>
  #include <opencv2/imgproc.hpp>
#endif

static const char* kVersion = "0.1.0";

extern "C" {

TC_API const char* tc_get_version() {
    return kVersion;
}

static inline void rgb_to_hsv(float r, float g, float b, float& h, float& s, float& v) {
    float maxc = std::max({r, g, b});
    float minc = std::min({r, g, b});
    v = maxc;
    float delta = maxc - minc;
    if (maxc > 0.0f) s = delta / maxc; else { s = 0.0f; h = 0.0f; return; }
    if (delta == 0.0f) { h = 0.0f; return; }
    if      (maxc == r) h = 60.0f * (fmodf(((g - b) / delta), 6.0f));
    else if (maxc == g) h = 60.0f * (((b - r) / delta) + 2.0f);
    else                h = 60.0f * (((r - g) / delta) + 4.0f);
    if (h < 0.0f) h += 360.0f;
}

static inline void hsv_to_rgb(float h, float s, float v, float& r, float& g, float& b) {
    if (s <= 0.0f) { r = g = b = v; return; }
    h = fmodf(h, 360.0f); if (h < 0.0f) h += 360.0f;
    float c = v * s;
    float x = c * (1.0f - fabsf(fmodf(h / 60.0f, 2.0f) - 1.0f));
    float m = v - c;
    float rp=0, gp=0, bp=0;
    if (h < 60.0f)      { rp=c; gp=x; bp=0; }
    else if (h < 120.0f){ rp=x; gp=c; bp=0; }
    else if (h < 180.0f){ rp=0; gp=c; bp=x; }
    else if (h < 240.0f){ rp=0; gp=x; bp=c; }
    else if (h < 300.0f){ rp=x; gp=0; bp=c; }
    else                { rp=c; gp=0; bp=x; }
    r = rp + m; g = gp + m; b = bp + m;
}

TC_API int tc_process_hsv(
    int width,
    int height,
    const uint8_t* inRGBA,
    uint8_t* outRGBA,
    float hueDelta,
    float satScale,
    float valScale
) {
    if (width <= 0 || height <= 0 || !inRGBA || !outRGBA) return -1;
    int n = width * height;

#ifdef TEXCOLOR_HAS_OPENCV
    // OpenCV path: use cv::Mat and convert to HSV then back
    cv::Mat src(height, width, CV_8UC4, const_cast<uint8_t*>(inRGBA));
    cv::Mat srcBGR; // OpenCV uses BGR; convert RGBA->BGRA->BGR
    cv::cvtColor(src, srcBGR, cv::COLOR_RGBA2BGR);
    cv::Mat hsv;
    cv::cvtColor(srcBGR, hsv, cv::COLOR_BGR2HSV);

    for (int y = 0; y < hsv.rows; ++y) {
        auto* p = hsv.ptr<cv::Vec3b>(y);
        for (int x = 0; x < hsv.cols; ++x) {
            float h = p[x][0] * 2.0f;  // OpenCV H in [0,180]
            float s = p[x][1] / 255.0f;
            float v = p[x][2] / 255.0f;
            h += hueDelta; if (h < 0) h += 360.0f; if (h >= 360.0f) h -= 360.0f;
            s = std::clamp(s * satScale, 0.0f, 1.0f);
            v = std::clamp(v * valScale, 0.0f, 1.0f);
            p[x][0] = static_cast<uint8_t>(std::round(h / 2.0f));
            p[x][1] = static_cast<uint8_t>(std::round(s * 255.0f));
            p[x][2] = static_cast<uint8_t>(std::round(v * 255.0f));
        }
    }

    cv::Mat outBGR;
    cv::cvtColor(hsv, outBGR, cv::COLOR_HSV2BGR);
    cv::Mat outRGBAcv;
    cv::cvtColor(outBGR, outRGBAcv, cv::COLOR_BGR2RGBA);
    std::memcpy(outRGBA, outRGBAcv.data, n * 4);
#else
    // Fallback path without OpenCV
    for (int i = 0; i < n; ++i) {
        int idx = i * 4;
        float r = inRGBA[idx + 0] / 255.0f;
        float g = inRGBA[idx + 1] / 255.0f;
        float b = inRGBA[idx + 2] / 255.0f;
        float a = inRGBA[idx + 3] / 255.0f;
        float h, s, v;
        rgb_to_hsv(r, g, b, h, s, v);
        h += hueDelta; if (h < 0) h += 360.0f; if (h >= 360.0f) h -= 360.0f;
        s = std::clamp(s * satScale, 0.0f, 1.0f);
        v = std::clamp(v * valScale, 0.0f, 1.0f);
        hsv_to_rgb(h, s, v, r, g, b);
        outRGBA[idx + 0] = static_cast<uint8_t>(std::round(std::clamp(r, 0.0f, 1.0f) * 255.0f));
        outRGBA[idx + 1] = static_cast<uint8_t>(std::round(std::clamp(g, 0.0f, 1.0f) * 255.0f));
        outRGBA[idx + 2] = static_cast<uint8_t>(std::round(std::clamp(b, 0.0f, 1.0f) * 255.0f));
        outRGBA[idx + 3] = static_cast<uint8_t>(std::round(std::clamp(a, 0.0f, 1.0f) * 255.0f));
    }
#endif

    return 0;
}

} // extern "C"

extern "C" {

static inline uint8_t clamp_u8(float x) {
    if (x < 0.0f) return 0; if (x > 255.0f) return 255; return (uint8_t)std::round(x);
}

TC_API int tc_process_gamma(
    int width,
    int height,
    const uint8_t* inRGBA,
    uint8_t* outRGBA,
    float gammaPower
) {
    if (width <= 0 || height <= 0 || !inRGBA || !outRGBA) return -1;
    int n = width * height;
    if (gammaPower <= 0.0f) gammaPower = 0.0001f;

#ifdef TEXCOLOR_HAS_OPENCV
    cv::Mat src(height, width, CV_8UC4, const_cast<uint8_t*>(inRGBA));
    std::vector<uint8_t> lut(256);
    for (int i = 0; i < 256; ++i) {
        float v = i / 255.0f;
        float o = std::pow(v, gammaPower) * 255.0f;
        lut[i] = clamp_u8(o);
    }
    cv::Mat out(height, width, CV_8UC4, outRGBA);
    // split channels
    std::vector<cv::Mat> ch; cv::split(src, ch);
    // apply LUT to RGB only
    for (int c = 0; c < 3; ++c) {
        cv::LUT(ch[c], cv::Mat(1,256,CV_8U,lut.data()), ch[c]);
    }
    cv::merge(ch, out);
#else
    for (int i = 0; i < n; ++i) {
        int idx = i * 4;
        float r = std::pow(inRGBA[idx+0] / 255.0f, gammaPower) * 255.0f;
        float g = std::pow(inRGBA[idx+1] / 255.0f, gammaPower) * 255.0f;
        float b = std::pow(inRGBA[idx+2] / 255.0f, gammaPower) * 255.0f;
        outRGBA[idx+0] = clamp_u8(r);
        outRGBA[idx+1] = clamp_u8(g);
        outRGBA[idx+2] = clamp_u8(b);
        outRGBA[idx+3] = inRGBA[idx+3];
    }
#endif
    return 0;
}

TC_API int tc_process_tonecurve(
    int width,
    int height,
    const uint8_t* inRGBA,
    uint8_t* outRGBA,
    const uint8_t* lut256
) {
    if (width <= 0 || height <= 0 || !inRGBA || !outRGBA || !lut256) return -1;
    int n = width * height;

#ifdef TEXCOLOR_HAS_OPENCV
    cv::Mat src(height, width, CV_8UC4, const_cast<uint8_t*>(inRGBA));
    cv::Mat out(height, width, CV_8UC4, outRGBA);
    std::vector<cv::Mat> ch; cv::split(src, ch);
    cv::Mat lut(1,256,CV_8U,const_cast<uint8_t*>(lut256));
    for (int c = 0; c < 3; ++c) {
        cv::LUT(ch[c], lut, ch[c]);
    }
    cv::merge(ch, out);
#else
    for (int i = 0; i < n; ++i) {
        int idx = i * 4;
        outRGBA[idx+0] = lut256[inRGBA[idx+0]];
        outRGBA[idx+1] = lut256[inRGBA[idx+1]];
        outRGBA[idx+2] = lut256[inRGBA[idx+2]];
        outRGBA[idx+3] = inRGBA[idx+3];
    }
#endif
    return 0;
}

} // extern "C"
