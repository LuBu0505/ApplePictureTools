# Apple Picture Tools

Apple Picture Tools（照片格式转换器）是一款面向 Windows 桌面用户的本地照片格式转换工具，用于批量处理 iPhone / iCloud 导出的 `.heic`、`.heif` 和 `.livp` 文件，并输出 Windows 更容易查看、归档和分享的常见图片与视频格式。

作者：编码者卢布  
GitHub：https://github.com/LuBu0505  
Repository：https://github.com/LuBu0505/ApplePictureTools

## 功能概览

### 批量导入与识别

- 支持添加单个或多个 `.heic`、`.heif`、`.livp` 文件。
- 支持添加文件夹并批量扫描支持的文件。
- 支持包含子文件夹扫描。
- 自动识别 HEIC、HEIF、LIVP 和不支持的文件。
- 不支持或无效文件会保留在列表中并显示状态/提示，不会中断整个批次。

### 图片与 Live Photo 转换

- HEIC / HEIF 可输出为 JPG 或 PNG。
- LIVP 会作为压缩容器解包，提取内部图片和视频。
- LIVP 中的 HEIC / HEIF 图片会按当前图片输出格式转换。
- LIVP 中的 JPG / JPEG 图片可直接复制输出。
- LIVP 中的 MOV / MP4 视频会输出到结果目录。
- 可选 MOV 转 MP4；启用后会调用本机 FFmpeg。
- 原始文件默认不修改、不删除。

### 输出目录与任务列表

- 可手动选择统一输出目录。
- 未指定输出目录时，默认写入源文件附近的转换结果目录。
- 任务列表显示文件名、文件夹、类型、状态、输出路径或错误提示。
- 点击文件名可打开源文件目录或转换后的输出目录。
- 支持成功、失败、跳过、总数和进度统计。
- 支持取消正在执行的批量转换。

### 图片编辑与水印

- 支持选择图片进入编辑页面预览。
- 支持旋转：不旋转、90 度、180 度、270 度。
- 支持色彩模式：原图、黑白、复古、暖色、冷色。
- 支持文字水印。
- 支持调整水印角度。
- 支持在预览区拖动水印位置。
- 支持裁剪区域选择和清除。
- 支持最大宽高调整入口。
- 支持拍摄信息叠加显示。
- 支持透明遮罩或扩展画布方式展示拍摄信息。
- 支持调整拍摄信息字体大小和透明度。
- 支持手动输入图片描述。
- 支持 AI 生成图片描述入口。

### 高级功能

- 本机云端同步目录导入入口。
- Windows 设备导入入口。
- 百度地图逆地址解析配置入口。
- AI 识图配置入口，支持 Provider、Model、Endpoint、API Key 和 Prompt。
- MOV/HEVC 转码参数入口，支持 preset 和 CRF 选择。
- Live Photo 输出模式入口：图片 + 视频、合成 MP4、合成 GIF。

> 部分高级入口已接入 UI 和配置模型，完整引擎能力会按版本逐步完善。具体行为以当前发布版本为准。

### 使用说明、联系方式与反馈

- 内置使用说明页面。
- 内置快捷键说明。
- 内置格式说明。
- 内置开发者联系方式页面。
- 内置 Feedback 页面，可打开预填的 GitHub Issue。
- 捕获未处理异常时会记录 crash log，并提供崩溃反馈入口。

## 快捷键

| 快捷键 | 功能 |
| --- | --- |
| `Ctrl+O` | 添加文件 |
| `Ctrl+Shift+O` | 添加文件夹 |
| `Ctrl+Enter` | 开始转换 |
| `Esc` | 取消转换 |
| `Ctrl+L` | 清空任务列表 |
| `F1` | 打开使用说明 |

## 使用方式

### 1. 导入文件

打开应用后，在“转换”页面点击：

- `添加文件`：选择一个或多个 `.heic`、`.heif`、`.livp` 文件。
- `添加文件夹`：选择一个文件夹进行批量扫描。
- `包含子文件夹`：扫描文件夹时递归查找支持的文件。

导入后，文件会出现在任务列表中，并显示识别出的文件类型和当前状态。

### 2. 设置输出目录

在“输出目录”中可以：

- 留空，让应用使用默认输出位置。
- 手动输入目录路径。
- 点击 `选择目录` 选择统一输出文件夹。

应用会保留原始文件，转换结果写入输出目录。

### 3. 选择转换选项

在转换选项区可以设置：

- `图片格式`：选择 JPG 或 PNG。
- `Live Photo`：选择图片 + 视频、MP4 或 GIF 输出模式入口。
- `MOV 转 MP4`：启用后尝试用 FFmpeg 将 MOV 转成 MP4。
- `启用水印`：转换图片时加入文字水印。
- `水印文字`：填写要叠加到图片上的文字。

### 4. 开始转换

点击 `开始转换` 或按 `Ctrl+Enter`。

转换过程中：

- 可以查看当前进度和状态消息。
- 可以点击 `取消` 或按 `Esc` 停止后续任务。
- 已完成的文件会保留。
- 单个文件失败不会影响其他文件继续处理。

### 5. 查看结果

转换完成后：

- 查看成功、失败、跳过数量。
- 在任务列表的“输出/提示”列查看输出信息。
- 点击文件名打开对应文件夹。
- 失败项会显示错误或提示信息。

### 6. 编辑图片

切换到“编辑”页面后：

1. 点击 `选择图片` 加载图片。
2. 设置旋转、色彩、水印、裁剪、尺寸和拍摄信息选项。
3. 需要时点击 `手动刷新` 更新预览。
4. 点击 `保存结果` 输出编辑后的图片。

### 7. 提交反馈

切换到“反馈”页面：

1. 填写标题和内容。
2. 点击 `提交到 GitHub Issues`。
3. 浏览器会打开 GitHub Issue 页面。
4. 用户可在 GitHub 中检查、编辑并确认提交。

应用不会自动上传本地照片、视频或 API Key。

## 环境要求

- Windows 10 1809 或更高版本，建议 Windows 11。
- .NET SDK 8.0，用于本地开发和构建。
- Visual Studio 2022，需安装 .NET desktop development 和 Windows App SDK / Windows packaging 相关工作负载。
- Windows App SDK 2.3.1。
- 可选：FFmpeg，用于 MOV 转 MP4。

检查 FFmpeg：

```powershell
ffmpeg -version
```

如果系统找不到 `ffmpeg.exe`，请安装 FFmpeg 并将其加入 `PATH`，或不要启用 MOV 转 MP4。

## 构建

完整本地验证：

```powershell
.\build.ps1
```

仅运行测试：

```powershell
dotnet test tests\ApplePictureTools.Core.Tests\ApplePictureTools.Core.Tests.csproj
```

仅构建 WinUI App：

```powershell
dotnet build .\src\ApplePictureTools.App\ApplePictureTools.App.csproj -c Release -p:Platform=x64
```

或使用 Visual Studio MSBuild：

```powershell
& "C:\Program Files\Microsoft Visual Studio\2022\Main\MSBuild\Current\Bin\MSBuild.exe" `
  src\ApplePictureTools.App\ApplePictureTools.App.csproj `
  /restore /p:Configuration=Release /p:Platform=x64 /m
```

如果输出目录被正在运行的应用占用，先停止进程：

```powershell
Get-Process ApplePictureTools.App -ErrorAction SilentlyContinue | Stop-Process -Force
```

## 运行

开发构建后可直接启动：

```powershell
Start-Process .\src\ApplePictureTools.App\bin\x64\Release\net8.0-windows10.0.19041.0\ApplePictureTools.App.exe
```

Microsoft Store / MSIX 安装版本可从开始菜单启动，也可以使用 Package Family Name 启动：

```powershell
$package = Get-AppxPackage -Name 'D06CE659.64797C5CC15DC' | Sort-Object Version -Descending | Select-Object -First 1
Start-Process "shell:AppsFolder\$($package.PackageFamilyName)!App"
```

## 打包和发布

### Microsoft Store 上传包

生成 Partner Center 可上传的 `.msixupload`：

```powershell
.\scripts\package-msix-store.ps1 -Configuration Release -Platform x64 -Version 1.0.6.0 `
  -PackageIdentityName "D06CE659.64797C5CC15DC" `
  -Publisher "CN=AB248E19-5FDB-4371-81C5-A797E27FDFF5" `
  -PublisherDisplayName "编码者卢布" `
  -DisplayName "照片格式转换器"
```

输出位置：

```text
src\ApplePictureTools.Package\AppPackages\ApplePictureTools.Package_<version>_x64_bundle.msixupload
```

Store 上传包不需要本地签名；提交后由 Microsoft Store 签名。

### 本地 MSIX 安装测试

本地测试 `.msixbundle` 前，需要用测试证书签名并安装：

```powershell
.\scripts\sign-msixbundle-local.ps1 -Install
```

如果证书信任失败，可在管理员 PowerShell 中运行：

```powershell
.\scripts\sign-msixbundle-local.ps1 -TrustMachine -Install
```

### Store 认证注意事项

本项目已针对 Store 启动崩溃做过以下发布修复：

- 使用 Windows App SDK self-contained 打包。
- 将 `Microsoft.WindowsAppSDK` 升级到 `2.3.1`。
- 避免生成独立 `language-zh-hans.msix` 语言资源包。
- Store 包版本使用 `Major.Minor.Build.0`，例如 `1.0.6.0`。
- 打包脚本会验证最终 `.msixupload` 内的 manifest identity、publisher 和 display name。
- 本地 smoke test 会安装 MSIX bundle 并检查启动进程。

## 隐私

Apple Picture Tools 默认在本机处理用户选择的文件，不会自动上传照片或视频。

- 转换和编辑在本地 Windows 设备上执行。
- 原始文件默认保留。
- 输出文件写入用户选择的目录。
- Feedback 会打开 GitHub Issue 页面，用户可在提交前查看和编辑内容。
- 应用不会自动把本地媒体文件上传到 GitHub。
- AI 识图和地图解析等高级功能需要用户配置相关服务参数后才会使用。

详细说明见 [Privacy Policy](docs/privacy-policy.md)。

## 项目结构

```text
ApplePictureTools/
├── src/
│   ├── ApplePictureTools.App/             # WinUI 3 UI 和应用启动
│   ├── ApplePictureTools.Core/            # 核心模型、接口和转换编排
│   ├── ApplePictureTools.Infrastructure/  # 文件系统、格式检测、转换、外部工具调用
│   └── ApplePictureTools.Package/         # MSIX / Store packaging project
├── tests/
│   └── ApplePictureTools.Core.Tests/      # xUnit 单元测试
├── docs/                                  # 需求、设计、隐私、Store 上架和发布文档
├── scripts/                               # 打包、Store upload、本地签名安装脚本
├── build.ps1                              # 本地验证构建脚本
└── ApplePictureTools.sln
```

## 相关文档

- [Requirements Specification](docs/requirements-specification.md)
- [Technical Design](docs/technical-design.md)
- [Windows Packaging Guide](docs/windows-packaging-guide.md)
- [Microsoft Store Submission Guide](docs/microsoft-store-submission-guide.md)
- [Store Listing Template](docs/store-listing-template.md)
- [Privacy Policy](docs/privacy-policy.md)
- [Release Checklist](docs/release-checklist.md)

## Support

- GitHub Issues: https://github.com/LuBu0505/ApplePictureTools/issues
- GitHub Profile: https://github.com/LuBu0505
