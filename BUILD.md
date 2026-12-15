# 昨日天语 R13.1 源码

此目录对应 2026-12-16 Demo 0.1.0。以下命令从 Git 仓库根目录执行，项目文件已包含所有修改。无需另行应用补丁。

## 插件

在 Windows 使用 .NET SDK 与 .NET Framework 4.8 开发包。恢复上游两个子模块，再构建 Release。

```powershell
git submodule update --init --recursive
dotnet build Simulant/Simulant.csproj -c Release
```

输出为 Simulant/bin/Release/Simulant.dll。子模块与 NuGet 缓存不包含在源码包中。上游说明保存在 README.upstream.md，本版入口见 README.md。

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

## 测试

在 Windows PowerShell 中从构建输出运行。界面测试通过独立窗口进行，不使用 ACT 会话。hudcheck13 需要本机已安装的游戏目录作为参数。

```powershell
$work = (Resolve-Path practice).Path
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
Push-Location Simulant/bin/Release
& $csc /nologo /r:System.Web.Extensions.dll "$work\ewcheck13.cs"
.\ewcheck13.exe "$work\run.json"
& $csc /nologo /r:System.Drawing.dll /r:Simulant.dll "$work\demo13.cs"
.\demo13.exe
& $csc /nologo /r:System.Drawing.dll /r:Simulant.dll "$work\hudcheck13.cs"
.\hudcheck13.exe "本机游戏目录"
Pop-Location
```

demo13 检查预设发现、旧设置迁移、视图交互、40 次状态创建和普通木桩隔离。hudcheck13 检查绘制、位置、缩放、鼠标穿透和显隐。上述测试无法覆盖真实游戏中的场地、原生冷却、目标和退出清理。
