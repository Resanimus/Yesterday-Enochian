# 昨日天语 R15.0.1 构建与测试

从仓库根目录执行。发行包内的对应源码.zip 不含 Git 元数据，使用下文固定的依赖版本。

## 插件

在 Windows 使用 .NET SDK 与 .NET Framework 4.8 开发包。恢复上游两个子模块，再构建 Release。

```powershell
# Git 克隆的工作区
git submodule update --init --recursive
dotnet build Simulant/Simulant.csproj -c Release
```

输出为 Simulant/bin/Release/Simulant.dll。子模块与 NuGet 缓存不包含在源码包中。上游说明保存在 README.upstream.md，本版入口见 README.md。

从 ZIP 解压源码时，将上面的 submodule 命令换成以下步骤，再执行 dotnet build。

```powershell
git clone https://github.com/NewMoe-Technology/ACT.DieMoe.DLibs DLibs
git -C DLibs checkout 91001d416fdea24086999793748fce3f10399833
git clone https://github.com/NewMoe-Technology/FFXIV_ACT_Plugin_CN FFXIV_ACT_Plugin_CN
git -C FFXIV_ACT_Plugin_CN checkout f813f3c45af97d31886d39c39231fd644e90318a
```

## 卫月桥接与离线测试

使用 .NET 10 SDK。将 $DalamudDir 设为本机卫月 API 15 程序集所在目录。桥接的 DLL 和 JSON 位于 Dalamud/EnochianKeys/bin/Release/net10.0-windows。

```powershell
dotnet build Dalamud/EnochianKeys/EnochianKeys.csproj -c Release "-p:DalamudDir=$DalamudDir"
dotnet run --project practice/engine658/Trial.csproj -c Release
dotnet run --project practice/hud/Views.csproj -c Release
dotnet build practice/bridge/Client.csproj -c Release
```

## ACT 端测试

将 $GameDir 设为本机安装目录。窗口测试会短暂注册 Ctrl+Shift+F9 并释放，跨进程测试使用合成按键，不需要游戏在线。时间轴对比只构建事件列表，不执行具体机制。

```powershell
$work = (Resolve-Path practice).Path
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
Push-Location Simulant/bin/Release
& $csc /nologo /r:System.Web.Extensions.dll "$work\ewcheck13.cs"
.\ewcheck13.exe "$work\run.json"
& $csc /nologo /r:Simulant.dll /r:System.Drawing.dll /r:System.Numerics.dll "$work\test1500.cs"
.\test1500.exe $GameDir
& $csc /nologo /r:Simulant.dll /r:System.Numerics.dll "$work\p5check1500.cs"
.\p5check1500.exe $GameDir
& $csc /nologo /r:Simulant.dll /out:link143.exe "$work\link1440.cs"
.\link143.exe "$work\bridge\bin\Release\net10.0-windows\Client.exe"
Pop-Location
```

## 计算器

需要 Node.js、Python 3 和 npm。使用 practice/r1 的模型源码子集重建自包含 HTML。在 practice 目录安装依赖，之后回到根目录。

```powershell
Push-Location practice
npm install --no-save typescript@4.9.5 seedrandom@3.0.5 playwright
Pop-Location
node practice/check.cjs
python practice/make13.py
node practice/pps-reference13.cjs
node practice/browser13.cjs
```

最后一步依赖 Microsoft Edge。计算器输出在 outputs/BLM658-R13.1。practice/run.json 和 practice/run242.json 已随包提供，插件检查可以直接使用。
