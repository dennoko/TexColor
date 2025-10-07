Build TexColor.dll on Windows (x64)

Prerequisites
- Visual Studio 2019/2022 with C++ Desktop development
- CMake 3.20+
- Optional: OpenCV built or via vcpkg

Option A: With vcpkg (recommended)
1. Install vcpkg and integrate:
   - https://github.com/microsoft/vcpkg#quick-start-windows
2. Install OpenCV:
   - vcpkg install opencv[core,imgproc]:x64-windows
3. Configure and build:
   - Create a build folder (e.g., native/build)
   - cmake -S native -B native/build -DCMAKE_TOOLCHAIN_FILE="C:/path/to/vcpkg/scripts/buildsystems/vcpkg.cmake" -DTEXCOLOR_WITH_OPENCV=ON -A x64
   - cmake --build native/build --config Release
4. Result:
   - native/build/Release/TexColor.dll

Option B: Without OpenCV (fallback)
1. Configure and build:
   - cmake -S native -B native/build -DTEXCOLOR_WITH_OPENCV=OFF -A x64
   - cmake --build native/build --config Release
2. Result:
   - native/build/Release/TexColor.dll

Copy to Unity
- Copy TexColor.dll to: unity-package/Assets/TexColor/Plugins/x86_64/
- In Unity, the plugin will be imported for Windows x86_64 by default.
