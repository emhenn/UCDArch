set config=%1
if "%config%" == "" (
   set config=release
)
"C:\Program Files\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\msbuild" Build\Build.proj /p:Configuration="%config%"