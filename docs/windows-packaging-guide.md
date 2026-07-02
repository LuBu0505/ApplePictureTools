# Windows Packaging Guide

本文档说明如何把 Apple Picture Tools 做成可分发的 Windows 程序，包括直接 exe 运行、文件夹分发、安装包和 Store / MSIX 上架路径。

## 1. 当前项目形态

当前 WinUI App 项目配置为 unpackaged：

```xml
<WindowsPackageType>None</WindowsPackageType>
```

这意味着构建输出中会有可直接启动的 `ApplePictureTools.App.exe`，但目标机器需要安装 Windows App Runtime 2.2。

## 2. 直接运行 exe

适用于本机开发、内测和快速验证。

### 构建

```powershell
.\build.ps1 -Configuration Release -Platform x64
```

### 运行

```powershell
Start-Process .\src\ApplePictureTools.App\bin\x64\Release\net8.0-windows10.0.19041.0\ApplePictureTools.App.exe
```

### 分发给其他机器

不要只复制单个 exe。应复制整个输出目录：

```text
src\ApplePictureTools.App\bin\x64\Release\net8.0-windows10.0.19041.0\
```

目标机器需要：

- Windows App Runtime 2.2。
- 如果启用 MOV 转 MP4，需要安装 FFmpeg 并加入 PATH。

## 3. 发布文件夹

可以使用 MSBuild 生成 Release 输出，然后将输出目录压缩为 zip：

推荐直接运行仓库脚本：

```powershell
.\scripts\package-direct-run.ps1 -Configuration Release -Platform x64 -Version 1.0.0
```

脚本会运行测试、构建 Release、复制完整输出目录，并生成：

```text
artifacts\ApplePictureTools-1.0.0-Release-x64.zip
```

也可以手动执行下面的等价流程：

```powershell
$configuration = "Release"
$platform = "x64"
$output = "artifacts\ApplePictureTools-$configuration-$platform"
$msbuild = "C:\Program Files\Microsoft Visual Studio\2022\Main\MSBuild\Current\Bin\MSBuild.exe"

Get-Process ApplePictureTools.App -ErrorAction SilentlyContinue | Stop-Process -Force
& $msbuild src\ApplePictureTools.App\ApplePictureTools.App.csproj /restore /p:Configuration=$configuration /p:Platform=$platform /m

New-Item -ItemType Directory -Force $output | Out-Null
Copy-Item "src\ApplePictureTools.App\bin\$platform\$configuration\net8.0-windows10.0.19041.0\*" $output -Recurse -Force
Compress-Archive -Path "$output\*" -DestinationPath "artifacts\ApplePictureTools-$configuration-$platform.zip" -Force
```

## 4. 制作安装包

### 方案 A：Inno Setup

适合快速生成传统 Windows 安装包。

1. 安装 Inno Setup。
2. 先按第 3 节生成 Release 输出文件夹。
3. 新建 `.iss` 脚本，指向发布文件夹。
4. 安装包中创建桌面快捷方式和开始菜单快捷方式。
5. 在安装说明中提示 Windows App Runtime 2.2 和 FFmpeg 可选依赖。

示例脚本骨架：

```ini
[Setup]
AppName=Apple Picture Tools
AppVersion=1.0.0
DefaultDirName={autopf}\Apple Picture Tools
DefaultGroupName=Apple Picture Tools
OutputDir=artifacts\installer
OutputBaseFilename=ApplePictureToolsSetup
Compression=lzma
SolidCompression=yes

[Files]
Source: "artifacts\ApplePictureTools-Release-x64\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{group}\Apple Picture Tools"; Filename: "{app}\ApplePictureTools.App.exe"
Name: "{commondesktop}\Apple Picture Tools"; Filename: "{app}\ApplePictureTools.App.exe"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional icons:"
```

### 方案 B：WiX Toolset

适合企业 MSI 分发和更严格的安装/卸载控制。建议后续新增独立 `installer/` 项目，引用 Release 输出文件夹并生成 MSI。

本仓库已提供 MSI 生成脚本，使用本地 WiX dotnet tool：

```powershell
.\scripts\package-msi.ps1 -Configuration Release -Platform x64 -Version 1.0.0
```

输出文件：

```text
artifacts\ApplePictureTools-1.0.0-Release-x64.msi
```

安装效果：

- 安装到 `Program Files\Apple Picture Tools`。
- 创建开始菜单快捷方式。
- 创建桌面快捷方式。
- 卸载时移除快捷方式和安装目录中的应用文件。

注意：此 MSI 安装的是 unpackaged WinUI 输出文件，不会自动安装 Windows App Runtime 2.2。目标机器仍需先安装 Windows App Runtime 2.2。MOV 转 MP4 仍需用户本机安装 FFmpeg。

## 5. 制作 Microsoft Store / MSIX 包

Store 上架应使用 MSIX / `.msixupload`，不要上传未签名 MSI。仓库已新增 Windows Application Packaging Project：

```text
src\ApplePictureTools.Package\ApplePictureTools.Package.wapproj
```

这个项目引用现有 `ApplePictureTools.App`，并使用 `Package.appxmanifest` 定义 Store 包 Identity、图标、桌面设备族和 `runFullTrust` 能力。

### 命令行生成 Store 上传包

```powershell
.\scripts\package-msix-store.ps1 -Configuration Release -Platform x64 -Version 1.0.0.0
```

输出文件位于：

```text
src\ApplePictureTools.Package\AppPackages\...\*.msixupload
```

将 `.msixupload` 上传到 Partner Center，而不是上传 `.msi`。

### Partner Center Identity

Store 上传前必须确保 manifest 中的 Identity 与 Partner Center 中保留的应用一致。可以直接用脚本参数覆盖：

```powershell
.\scripts\package-msix-store.ps1 -Configuration Release -Platform x64 -Version 1.0.0.0 `
	-PackageIdentityName "<Partner Center Package/Identity/Name>" `
	-Publisher "<Partner Center Publisher>" `
	-PublisherDisplayName "<Publisher display name>"
```

这些值在 Partner Center 的 App identity / Package identity 页面中查看。版本号每次提交都必须递增。

### Visual Studio 生成

也可以在 Visual Studio 中打开解决方案，右键 `ApplePictureTools.Package`，选择 `Publish` / `Create App Packages`，选择 Microsoft Store 分发并关联 Partner Center 应用，然后生成 `.msixupload`。

MSIX 路线下，Microsoft Store 会在认证流程中对包进行 Store 签名；这可以避免 Win32 MSI 提交中 `10.2.9 Security - Package Submissions` 报告的未签名 MSI 问题。

## 6. 版本号建议

Store / MSIX 版本号格式为：

```text
Major.Minor.Build.Revision
```

示例：`1.0.0.0`、`1.0.1.0`、`1.1.0.0`。

每次上传 Store 都必须递增版本号。

## 7. 发布前验证

```powershell
.\build.ps1 -Configuration Release -Platform x64
dotnet test tests\ApplePictureTools.Core.Tests\ApplePictureTools.Core.Tests.csproj
```

手工验证：启动 App、导入 HEIC / HEIF / LIVP、输出 JPG / PNG、启用水印、验证 MOV 转 MP4、验证 Feedback 和崩溃反馈入口。