# ReClass.NET
This is a port of ReClass to the .NET platform with lots of additional features.

![](https://abload.de/img/main4hsbj.jpg)

## Features
- File import from ReClass 2007-2016 and ReClass QT
- Memory Nodes
  - Arrays and Pointers to every other node types
  - Hex 8 / 16 / 32 / 64
  - Int 8 / 16 / 32 / 64
  - UInt 8 / 16 / 32 / 64
  - Bool
  - Bits ![](https://abload.de/img/bitsnhlql.jpg)
  - Enumerations
  - Float / Double
  - Vector 2 / 3 / 4
  - Matrix 3x3 / 3x4 / 4x4
  - UTF8 / UTF16 / UTF32 Text and pointer to text
  - Virtual Tables
  - Function
  - Function Pointer
  - Unions
- Automatic Node Dissection
- Highlight changed memory
- Pointer Preview
- Copy / Paste Support across ReClass.NET instances
- Display types from Debug Symbols (*.pdb)
- Display Runtime Type Informations (RTTI)
- Control the remote process: start / stop / kill
- Process Selection Dialog with filtering
- Memory Viewer
- Memory Scanner
  - Import files from Cheat Engine and CrySearch
  - Scan for values correlated to your input
- Class address calculator
- Code Generator (C++ / C#)
- Module / Section Dumper
- Avalonia desktop UI on .NET 10 for Windows x64 and Linux x64
- Debugger with "Find out what writes/accesses this address" support
- Plugin Support
  - Plugins can be written in different languages (example: C++, C++/CLI, C#)
  - Plugins can provide custom methods to access an other process (example: use a driver)
  - Plugins can interact with the ReClass.NET windows
  - Plugins can provide node infos which will be displayed (example: class informations for Frostbite games)
  - Plugins can implement custom nodes with load/save and code generation support

## Plugins
- [Sample Plugins](https://github.com/ReClassNET/ReClass.NET-SamplePlugin)
- [Frostbite Plugin](https://github.com/ReClassNET/ReClass.NET-FrostbitePlugin)
- [MemoryPipe Plugin](https://github.com/ReClassNET/ReClass.NET-MemoryPipePlugin)
- [LoadBinary Plugin](https://github.com/ReClassNET/ReClass.NET-LoadBinaryPlugin)
- [Handle Abuser Plugin](https://github.com/ReClassNET/ReClass.NET-HandleAbuser)
- Unreal Plugin (not available anymore) (by [DrP3pp3r](https://github.com/DrP3pp3r))
- [DriverReader](https://github.com/niemand-sec/ReClass.NET-DriverReader) (by [Niemand](https://github.com/niemand-sec))

To install a plugin just copy it in the "Plugins" folder.
If you want to develop your own plugin just learn from the code of the [Sample Plugins](https://github.com/ReClassNET/ReClass.NET-SamplePlugin) and [Frostbite Plugin](https://github.com/ReClassNET/ReClass.NET-FrostbitePlugin) repositories. If you have developed a nice plugin, leave me a message and I will add it to the list above.

## Installation
Install the x64 .NET 10 Runtime. Run `ReClass.NET.exe` on Windows or `./ReClass.NET` on Linux. Each executable bundles the application, Avalonia and its native libraries and uses the installed .NET runtime. Linux needs a graphical session with X11 or XWayland and the system libraries required by Avalonia and .NET.

Managed plugins which use the old WinForms UI or GDI+ icons need to be rebuilt against the .NET 10 host and Avalonia controls. Windows PDB symbols use the existing DIA backend on Windows.

## Interface language

In **Tools → Settings → General**, choose **System default**, **English** or **简体中文**. Switching updates open windows immediately. The editor remembers the selection when it exits.

To install or edit a language pack, place a UTF-8 JSON file in `Languages/` beside the executable and click **Reload language packs**. The [Simplified Chinese pack](ReClass.NET/Languages/zh-Hans.json) is included in the single executable and can be used as a template. An external pack with the same culture replaces it. Entries use the original English UI text as keys. Missing or blank translations display that English text. Preserve menu access keys and format placeholders such as `{0}`.

```json
{
  "culture": "zh-Hans",
  "displayName": "简体中文",
  "strings": { "Save": "保存", "Close": "关闭" }
}
```

## Tips
- Lots of elements have a context menu. Just right-click it and see what you can do there.
- The node window can be controlled with the keyboard too. Arrow keys can select other keys, combined with the shift key the nodes get selected. The menu key opens the context menu which itself can be controlled with the keyboard.
- The memory address field of a class can contain a real formula not just a fixed address.  
  
  **\<Program.exe> + 0x123** will use the base address of Program.exe and add 0x123 to it.  
  **[0x4012ABDE]** will read an 8-byte pointer from the address 0x4012ABDE and use this value as class address.
  **[\<Program.exe> + 0xDE] - AB** will use the base address of Program.exe, add 0xDE to it, read the value from this address and finally sub 0xAB from it.  
  **[\<Program.exe> + offset + [\<Program.exe> + offset2]]** Nested operations are supported too.  
  
  Valid operations are read ([..]), add (+), sub (-), mul (*) and div (/). Please note that all operations are integer calculations.

## Compiling
Install the .NET 10 SDK. On Windows install Visual Studio C++ desktop build tools with the v143 x86/x64 toolset and a Windows SDK. On Linux install GNU Make and a C++17 compiler. The editor build compiles the matching native core and copies it to the output.

```sh
dotnet build ReClass.NET.sln -c Release
dotnet test ReClass.NET.sln -c Release
dotnet run --project ReClass.NET -c Release
```

Publish the framework-dependent single executable on the target OS:

```sh
# Windows x64
dotnet publish ReClass.NET -c Release -r win-x64 -o artifacts/win-x64

# Linux x64
dotnet publish ReClass.NET -c Release -r linux-x64 -o artifacts/linux-x64
```

To cross-publish Linux x64 on Windows, build the ELF native library with Zig 0.14.1, then publish from PowerShell. A separately built library can also be supplied with `-p:NativeCorePath=<absolute-path>`.

```powershell
./NativeCore/BuildLinux.ps1 -Zig zig
dotnet publish ReClass.NET -c Release -r linux-x64 -o artifacts/linux-x64
```

After transferring the Linux executable from Windows, run `chmod +x ReClass.NET` before launching it. The optional launcher expects the editor under `x64/` next to its executable.

## GitHub Releases

Push a version tag on the commit to release. For example:

```sh
git tag v1.3.0
git push origin v1.3.0
```

The **Release** workflow runs the tests and builds the single executable on each target OS. After both jobs pass, it publishes `ReClass.NET.exe` and `ReClass.NET-linux-x64.tar.gz` to the GitHub Release. A tag such as `v1.3.0-beta.1` creates a prerelease. Use **Actions → Release → Run workflow** for a build-only trial.

## Videos

[Youtube Playlist](https://www.youtube.com/playlist?list=PLO246BmtoITanq3ygMCL8_w0eov4D8hjk)

## Screenshots
Process Selection  
![](https://abload.de/img/processgya2k.jpg)

Memory Viewer  
![](https://abload.de/img/memoryviewerb4y1s.jpg)

Memory Scanner  
![](https://abload.de/img/scannerytub1.jpg)

Pointer Preview  
![](https://abload.de/img/memorypreview2gsfp.jpg)

Code Generator  
![](https://abload.de/img/codegeneratorqdat2.jpg)
![](https://abload.de/img/codegenerator24qzce.jpg)

Plugins  
![](https://abload.de/img/plugin1mda4r.jpg)
![](https://abload.de/img/plugin25dxk1.jpg)

Settings  
![](https://abload.de/img/settings8sz4b.jpg)

## Authors / Special Thanks
- [KN4CK3R](https://github.com/KN4CK3R)
- DrUnKeN ChEeTaH
- P47R!CK
- DogMatt
- [ajkhoury](https://github.com/ajkhoury)
- [IChooseYou](https://github.com/IChooseYou)
- [stevemk14ebr](https://github.com/stevemk14ebr)
- [Timboy67678](https://github.com/Timboy67678)
- [DarthTon](https://github.com/DarthTon)
- [ReUnioN](https://github.com/ReUnioN)
- leveln
- [buddyfavors](https://github.com/buddyfavors)
- [DrP3pp3r](https://github.com/DrP3pp3r)
- [ko1N](https://github.com/ko1N)
- [Niemand](https://github.com/niemand-sec) (see his talk at [BlackHat Europe 2019 (London) "Unveiling the underground world of Anti-Cheats"](https://www.blackhat.com/eu-19/briefings/schedule/index.html#unveiling-the-underground-world-of-anti-cheats-17358))
