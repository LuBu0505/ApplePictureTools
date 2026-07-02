# Apple Picture Tools

Apple Picture Tools 是一个面向 Windows 的 iPhone 图片和 Live Photo 转换工具。它可以批量导入 `.heic`、`.heif` 和 `.livp` 文件，自动识别格式，并输出 Windows 更容易查看和分享的图片、视频文件。

作者：编码者卢布  
GitHub：https://github.com/LuBu0505  
Repository：https://github.com/LuBu0505/ApplePictureTools

## 功能概览

- WinUI 3 / Windows App SDK 桌面应用。
- Windows App SDK / Windows App Runtime 2.2.0。
- 批量添加文件或文件夹，默认包含子文件夹。
- 自动识别 HEIC、HEIF、LIVP 和不支持的文件。
- HEIC / HEIF 转换为 JPG 或 PNG。
- LIVP 解包为图片和 MOV / MP4 视频。
- 支持图片旋转和文字水印。
- 支持勾选 MOV 转 MP4，使用 FFmpeg 进行转码。
- 自动显示输出目录，也支持手动选择输出文件夹。
- 文件列表展示文件名、文件夹、类型、状态和输出提示。
- 点击文件名打开源文件或转换后的输出目录。
- 转换进度、成功/失败/跳过统计和状态提示。
- Feedback 页面可打开预填 GitHub Issue。
- 捕获未处理异常时显示崩溃反馈入口。
- 内置开发者信息、使用说明和高级功能页面。

## 当前限制

- HEIC / HEIF 解码依赖 Magick.NET 和系统可用的 HEIF 支持能力；少数设备编码的文件可能需要额外验证。
- MOV 转 MP4 依赖本机安装 FFmpeg，并要求 `ffmpeg.exe` 在 `PATH` 中可访问。
- Live Photo 的 MP4 / GIF 合成模式目前已在 UI 和模型中预留，完整合成引擎仍在后续阶段实现。
- 当前 App 项目是 unpackaged 模式：`WindowsPackageType=None`。直接运行 exe 时，目标机器需要安装 Windows App Runtime 2.2。

## 环境要求

- Windows 10 1809 或更高版本，建议 Windows 11。
- .NET SDK 8.0，当前仓库使用 [global.json](global.json) 固定 SDK 版本。
- Visual Studio 2022，需安装 .NET desktop development / Windows App SDK 相关工作负载。
- Windows App Runtime 2.2。
- 可选：FFmpeg，用于 MOV 转 MP4。

检查 FFmpeg：

```powershell
ffmpeg -version
```

## 构建

完整本地验证：

```powershell
.\build.ps1
```

脚本会执行：

- 停止正在运行的 `ApplePictureTools.App` 进程，避免输出文件被锁定。
- 运行 Core / Infrastructure 测试。
- 使用 Visual Studio MSBuild 构建 WinUI App。

仅构建非 UI 项目：

```powershell
dotnet build src\ApplePictureTools.Core\ApplePictureTools.Core.csproj
dotnet build src\ApplePictureTools.Infrastructure\ApplePictureTools.Infrastructure.csproj
```

仅构建 WinUI App：

```powershell
& "C:\Program Files\Microsoft Visual Studio\2022\Main\MSBuild\Current\Bin\MSBuild.exe" `
	src\ApplePictureTools.App\ApplePictureTools.App.csproj `
	/restore /p:Configuration=Debug /p:Platform=x64 /m
```

说明：WinUI 3 App 需要 Visual Studio MSBuild。普通 `dotnet build` 可能找不到 Windows App SDK 的 PriGen / XAML 相关构建任务。

## 运行

构建后启动：

```powershell
Start-Process .\src\ApplePictureTools.App\bin\x64\Debug\net8.0-windows10.0.19041.0\ApplePictureTools.App.exe
```

或从资源管理器打开：

```text
src\ApplePictureTools.App\bin\x64\Debug\net8.0-windows10.0.19041.0\ApplePictureTools.App.exe
```

## 测试

```powershell
dotnet test tests\ApplePictureTools.Core.Tests\ApplePictureTools.Core.Tests.csproj
```

当前测试覆盖：

- 文件扫描。
- 格式识别。
- 输出路径生成。
- HEIC / HEIF 转 JPG / PNG 编排。
- LIVP 解包。
- LIVP 缺图片或缺视频的部分成功提示。
- 图片编辑参数传递。
- LIVP 图片水印路径。
- MOV 转 MP4 调用路径。

## 打包和发布

本项目支持三种分发方式：

| 方式 | 适用场景 | 说明 |
| --- | --- | --- |
| 直接 exe / 文件夹运行 | 内测、自用、快速分发 | 最简单；目标机器需安装 Windows App Runtime 2.2 |
| 安装包 | 对外分发、企业内部分发 | 可使用 Inno Setup / WiX 将发布文件夹打包为安装程序 |
| Microsoft Store / MSIX | 正式商店上架 | 使用 `ApplePictureTools.Package` 生成 `.msixupload`，提交到 Partner Center |

详细步骤见：

- [Windows Packaging Guide](docs/windows-packaging-guide.md)
- [Microsoft Store Submission Guide](docs/microsoft-store-submission-guide.md)
- [Store Listing Template](docs/store-listing-template.md)
- [Privacy Policy](docs/privacy-policy.md)
- [Release Checklist](docs/release-checklist.md)

生成可直接解压运行的 zip：

```powershell
.\scripts\package-direct-run.ps1 -Configuration Release -Platform x64 -Version 1.0.0
```

输出位置：

```text
artifacts\ApplePictureTools-1.0.0-Release-x64.zip
```

生成 MSI 安装包：

```powershell
.\scripts\package-msi.ps1 -Configuration Release -Platform x64 -Version 1.0.0
```

输出位置：

```text
artifacts\ApplePictureTools-1.0.0-Release-x64.msi
```

生成 Microsoft Store 上传包：

```powershell
.\scripts\package-msix-store.ps1 -Configuration Release -Platform x64 -Version 1.0.0.0
```

如果 Partner Center 中的 Package identity / Publisher 与默认值不同，使用保留应用名称页面提供的值覆盖：

```powershell
.\scripts\package-msix-store.ps1 -Configuration Release -Platform x64 -Version 1.0.0.0 `
	-PackageIdentityName "D06CE659.53800A46B5229" `
	-Publisher "CN=AB248E19-5FDB-4371-81C5-A797E27FDFF5" `
	-PublisherDisplayName "编码者卢布"
```

输出位置：

```text
src\ApplePictureTools.Package\AppPackages\...\*.msixupload
```

## Feedback

应用内 Feedback 页面会打开预填 GitHub Issue：

```text
https://github.com/LuBu0505/ApplePictureTools/issues/new
```

如果 GitHub 要求登录，请登录后确认提交。应用不会保存 GitHub token，也不会自动上传用户文件。

## 项目结构

```text
ApplePictureTools/
├── src/
│   ├── ApplePictureTools.App/             # WinUI 3 UI
│   ├── ApplePictureTools.Core/            # 模型和抽象
│   └── ApplePictureTools.Infrastructure/  # 文件系统、转换、检测和视频处理
├── tests/
│   └── ApplePictureTools.Core.Tests/      # xUnit 测试
├── docs/                                  # 需求、设计、打包、Store 上架文档
├── build.ps1                              # 本地验证构建脚本
└── ApplePictureTools.sln
```

## 文档

- [Requirements Specification](docs/requirements-specification.md)
- [Technical Design](docs/technical-design.md)
- [Windows Packaging Guide](docs/windows-packaging-guide.md)
- [Microsoft Store Submission Guide](docs/microsoft-store-submission-guide.md)
- [Release Checklist](docs/release-checklist.md)