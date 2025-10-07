cmake_minimum_required(VERSION 3.20)
project(TexColor LANGUAGES CXX)

option(TEXCOLOR_WITH_OPENCV "Build with OpenCV" ON)

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_WINDOWS_EXPORT_ALL_SYMBOLS ON)

add_library(TexColor SHARED
    src/TexColor.cpp
    include/TexColor.h
)

target_include_directories(TexColor PUBLIC include)

if(TEXCOLOR_WITH_OPENCV)
  find_package(OpenCV CONFIG QUIET)
  if(OpenCV_FOUND)
    target_compile_definitions(TexColor PRIVATE TEXCOLOR_HAS_OPENCV=1)
    target_link_libraries(TexColor PRIVATE opencv_core opencv_imgproc)
  else()
    message(WARNING "OpenCV not found. Building without OpenCV. HSV will use a fallback CPU implementation.")
  endif()
endif()

# Windows DLL name/output
set_target_properties(TexColor PROPERTIES OUTPUT_NAME "TexColor")
