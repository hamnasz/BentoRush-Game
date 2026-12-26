Sakura Slice  /  Windows x64 prototype

Extract the ZIP and double-click Sakura Slice.exe. Windows supplies the .NET
Framework runtime on typical Windows 10 and 11 installations. The game can
run offline. You don't need Unity, Blender or a separate asset folder to play.

Click Bake, then Serve, then Till. The chef walks to the selected station
and works automatically. Clean the tables after diners leave. Spend coins
on upgrades and staff. Five sales trigger Cherry Blossom Rush.

Move with WASD, the arrow keys, the on-screen stick or a click on the floor.
Hold Shift to run. Space follows the suggested task. U opens upgrades and
T opens the team menu. F1 opens help, F11 switches full screen and Esc pauses.
The game saves locally at %LOCALAPPDATA%\SakuraSlice\Cafe\restaurant-v1.json.

What is here

* Sakura Slice.exe is the tested standalone desktop edition with embedded
  assets. It uses the project's restaurant simulation and a C# 3D renderer.
* SakuraSlice contains the editable Unity project, the Desktop port,
  art and BVH sources, shaders, tools and tests. The Unity Editor build
  remains unverified. The two renderers have different visuals.
* Playtest contains ten captures from the desktop executable, test results
  and sample timings. Timings are local observations, not a frame-rate target.
* You now play as the gothic ribbon girl. Customers and staff keep their
  original looks. She idles, walks, runs, carries pizzas, reaches, wipes
  tables and jumps when you buy an upgrade. Her code is in
  SakuraSlice\Desktop\HeroGirl.cs and her data in
  SakuraSlice\Assets\Resources\SakuraSlice\Characters\HeroGirl.bytes.
* Character contains the three supplied images, the original handoff note
  (written before she was made) and Generator, the scripts that build her.
  The Unity version of the game still uses its old player character.
* Graphics: Blinn-Phong and hemisphere light with a rim on characters, oak and
  brick computed in code, corner occlusion, soft contact shade, and a filmic
  tone curve with a warm vignette. Light colours are at the top of
  SakuraSlice\Desktop\Rasterizer.cs (class Lighting); the tone curve and
  vignette are in Grade(); oak and brick are in Geometry.cs (SurfaceTexture).
  The older pictures directly inside Playtest show the previous look.
* Playtest\Ribbon girl contains frame strips of her in the game and the test
  results. That run used Mono on Linux, not Windows.
* Original game brief.txt records the requested scope, including unfinished
  goals. It is not a list of completed features.

Developer checks from the extracted root in PowerShell

  .\SakuraSlice\Desktop\Build-Desktop.ps1
  .\SakuraSlice\Tools\Test-Domain.ps1

The build script creates SakuraSlice\Builds\Desktop\Sakura Slice.exe.
To run the desktop playtest, start the executable with --qa followed by
a new empty folder path. This uses a test save inside that folder.
