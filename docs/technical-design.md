# Apple Picture Tools - 技术设计文档

## 1. 技术目标

本文档描述 Apple Picture Tools 第一版的技术设计。该版本基于 WinUI 3 和 .NET 构建 Windows 桌面应用，实现 `.heic` 和 `.livp` 文件的批量识别、转换、解包和结果展示。

## 2. 技术选型

| 分类 | 选型 | 说明 |
| --- | --- | --- |
| 桌面框架 | WinUI 3 / Windows App SDK | 原生 Windows 桌面体验 |
| 运行时 | .NET 8 或 .NET 9 | 长期维护和现代 C# 支持 |
| 架构模式 | MVVM | 分离 UI、状态和业务逻辑 |
| 图片转换 | Magick.NET | 处理 HEIC/HEIF 到 JPG/PNG 的转换 |
| LIVP 解包 | System.IO.Compression | `.livp` 按 ZIP 容器读取 |
| 视频处理 | FFmpeg | 可选 MOV 到 MP4 转换 |
| 日志 | Microsoft.Extensions.Logging | 统一日志接口 |
| 配置 | JSON 配置文件 | 保存用户设置 |
| Feedback | GitHub Issues URL | 打开预填的 issue 页面，由用户登录 GitHub 后确认提交 |
| 测试 | xUnit | 转换核心和服务层测试 |

## 3. 总体架构

```text
WinUI 3 UI
    ↓
ViewModels
    ↓
Application Services
    ↓
Conversion Core
    ↓
File System / Magick.NET / FFmpeg
```

### 3.1 分层说明

| 层级 | 职责 |
| --- | --- |
| UI Layer | XAML 页面、控件、用户交互 |
| ViewModel Layer | 状态管理、命令绑定、进度展示 |
| Application Services | 文件导入、任务编排、设置管理 |
| Conversion Core | 格式识别、图片转换、LIVP 解包、视频转换 |
| Infrastructure | 文件系统、日志、外部进程、配置读写 |

## 4. 项目结构建议

```text
ApplePictureTools/
├── src/
│   ├── ApplePictureTools.App/
│   │   ├── App.xaml
│   │   ├── MainWindow.xaml
│   │   ├── Views/
│   │   ├── ViewModels/
│   │   └── Resources/
│   ├── ApplePictureTools.Core/
│   │   ├── Models/
│   │   ├── Services/
│   │   ├── Conversion/
│   │   └── Abstractions/
│   └── ApplePictureTools.Infrastructure/
│       ├── FileSystem/
│       ├── Imaging/
│       ├── Video/
│       └── Logging/
├── tests/
│   └── ApplePictureTools.Core.Tests/
├── docs/
│   ├── requirements-specification.md
│   └── technical-design.md
└── README.md
```

## 5. 核心数据模型

### 5.1 MediaFileType

```csharp
public enum MediaFileType
{
    Unknown,
    Unsupported,
    Heic,
    Heif,
    Livp
}
```

### 5.2 ConversionStatus

```csharp
public enum ConversionStatus
{
    Waiting,
    Scanning,
    Converting,
    Success,
    Failed,
    Skipped,
    Canceled
}
```

### 5.3 ConversionItem

```csharp
public sealed class ConversionItem
{
    public Guid Id { get; init; }
    public string SourcePath { get; init; } = string.Empty;
    public MediaFileType FileType { get; set; }
    public ConversionStatus Status { get; set; }
    public List<string> OutputPaths { get; } = new();
    public string? ErrorMessage { get; set; }
    public string? WarningMessage { get; set; }
}
```

### 5.4 ImageOutputFormat

```csharp
public enum ImageOutputFormat
{
    Jpeg,
    Png
}
```

### 5.5 ImageEditOptions

```csharp
public sealed class ImageEditOptions
{
    public int RotationDegrees { get; init; }
    public int MaxWidth { get; init; }
    public int MaxHeight { get; init; }
    public string? WatermarkText { get; init; }
    public int WatermarkFontSize { get; init; } = 28;
}
```

### 5.6 VideoTranscodeOptions

```csharp
public sealed class VideoTranscodeOptions
{
    public string Preset { get; init; } = "medium";
    public int Crf { get; init; } = 20;
    public string AudioCodec { get; init; } = "aac";
    public bool RemuxOnly { get; init; }
}
```

### 5.7 LivePhotoOutputMode

```csharp
public enum LivePhotoOutputMode
{
    ExtractImageAndVideo,
    ComposeMp4,
    ComposeGif
}
```

### 5.8 ConversionOptions

```csharp
public sealed class ConversionOptions
{
    public string? OutputDirectory { get; init; }
    public bool UseSourceSiblingConvertedFolder { get; init; } = true;
    public bool PreserveDirectoryStructure { get; init; }
    public ImageOutputFormat ImageOutputFormat { get; init; } = ImageOutputFormat.Jpeg;
    public ImageEditOptions ImageEdits { get; init; } = new();
    public int JpegQuality { get; init; } = 90;
    public bool ConvertMovToMp4 { get; init; }
    public VideoTranscodeOptions VideoTranscode { get; init; } = new();
    public LivePhotoOutputMode LivePhotoOutputMode { get; init; } = LivePhotoOutputMode.ExtractImageAndVideo;
    public bool EnableCloudSyncImport { get; init; }
    public bool EnableIPhoneDirectImport { get; init; }
    public int MaxConcurrency { get; init; } = 2;
}
```

## 6. 核心服务设计

### 6.1 IFileScanner

负责从文件和文件夹输入中生成候选文件列表。

```csharp
public interface IFileScanner
{
    Task<IReadOnlyList<string>> ScanFilesAsync(
        IReadOnlyList<string> inputPaths,
        bool recursive,
        CancellationToken cancellationToken);
}
```

规则：

- 输入可以是文件或文件夹。
- 文件夹按设置决定是否递归。
- 只返回候选媒体文件，不在此阶段做完整解码。

### 6.2 IFormatDetector

负责识别文件格式。

```csharp
public interface IFormatDetector
{
    Task<MediaFileType> DetectAsync(string filePath, CancellationToken cancellationToken);
}
```

识别策略：

1. 检查扩展名。
2. 对 HEIC/HEIF 检查 ISO BMFF `ftyp` box。
3. 对 LIVP 尝试以 ZIP 打开。
4. 无法识别则返回 Unsupported。

### 6.3 IImageConverter

负责 HEIC/HEIF 到 JPG 或 PNG 的转换。

```csharp
public interface IImageConverter
{
    Task<string> ConvertAsync(
        string sourcePath,
        string outputPath,
        ImageOutputFormat outputFormat,
        ImageEditOptions editOptions,
        int quality,
        CancellationToken cancellationToken);
}
```

实现要求：

- 使用 Magick.NET 读取源文件。
- 根据 `ImageOutputFormat` 输出 JPG 或 PNG。
- 应用 `ImageEditOptions` 中的旋转和水印设置。
- 仅 JPG 输出使用质量参数。
- 写入目标路径。
- 抛出可诊断异常，由上层转换为用户可读错误。

## 7. 高级功能架构路线

高级功能按可独立验证的服务接口逐步引入，避免一次性扩大 UI 和转换管线复杂度。

| 功能 | 建议抽象 | 说明 |
| --- | --- | --- |
| 图片编辑功能 | `ImageEditOptions` / `IImageEditService` | 已支持旋转和水印；裁剪、缩放和质量预设后续扩展 |
| 云端同步功能 | `ICloudImportSource` | 已支持扫描本地 OneDrive / iCloud Drive 同步目录；OAuth 和双向同步后续扩展 |
| iPhone 设备直连读取 | `IDeviceMediaSource` | 已提供 Windows 移动设备入口；MTP/PTP 权限和驱动兼容性后续验证 |
| MOV/HEVC 高级转码参数 | `VideoTranscodeOptions` / `IVideoTranscodeService` | 已建模 preset、CRF、音频编码；FFmpeg 转码实现后续接入 |
| Live Photo 合成 | `LivePhotoOutputMode` / `ILivePhotoComposer` | 已建模输出模式；MP4/GIF 合成器后续接入 |
| Microsoft Store 上架 | MSIX Packaging Pipeline | 增加打包配置、应用图标资产、隐私说明和发布资料 |

当前已落地的高级功能切片：`ImageOutputFormat.Png`、图片旋转、水印文字、本机云端同步目录导入入口、iPhone 设备设置入口、视频转码参数模型、Live Photo 输出模式模型。

## 8. Feedback 与崩溃反馈设计

Feedback 不在客户端保存 GitHub token，也不代替用户静默创建 issue。应用通过 `FeedbackIssueService` 生成 GitHub Issues 的预填 URL：

```text
https://github.com/LuBu0505/ApplePictureTools/issues/new?title=...&body=...&labels=feedback
```

### 8.1 主动反馈

用户在 Feedback 页面填写标题和内容后，应用打开默认浏览器并跳转到预填的新 Issue 页面。用户如果尚未登录 GitHub，需要先登录，再确认提交。

### 8.2 崩溃反馈

WinUI `Application.UnhandledException` 捕获未处理异常后：

1. 将异常标记为已处理，避免直接退出。
2. 在主窗口显示错误对话框。
3. 用户点击“提交 Feedback”时，应用将异常类型、消息、堆栈和时间预填到 GitHub Issue 正文。
4. 浏览器打开 GitHub Issues 页面，由用户确认提交。

### 8.3 隐私边界

- 自动填入崩溃堆栈和基础时间信息。
- 不自动上传文件内容。
- 不保存 GitHub token。
- 用户可以在浏览器中编辑 Issue 内容后再提交。

### 6.4 ILivpExtractor

负责解包 LIVP。

```csharp
public interface ILivpExtractor
{
    Task<LivpExtractResult> ExtractAsync(
        string sourcePath,
        string workingDirectory,
        CancellationToken cancellationToken);
}
```

```csharp
public sealed class LivpExtractResult
{
    public string? ImagePath { get; init; }
    public string? VideoPath { get; init; }
}
```

处理流程：

1. 用 `ZipArchive` 打开 `.livp`。
2. 查找图片 entry。
3. 查找视频 entry。
4. 解压到临时工作目录。
5. 返回图片和视频路径。

### 6.5 IVideoConverter

负责 MOV 到 MP4 的可选转换。

```csharp
public interface IVideoConverter
{
    Task<string> ConvertToMp4Async(
        string sourcePath,
        string outputPath,
        CancellationToken cancellationToken);
}
```

第一版建议 FFmpeg 参数：

```text
ffmpeg -y -i input.mov -c:v libx264 -preset medium -crf 20 -c:a aac output.mp4
```

如果只需要容器重封装，可后续支持：

```text
ffmpeg -y -i input.mov -c copy output.mp4
```

### 6.6 IConversionOrchestrator

负责批处理任务编排。

```csharp
public interface IConversionOrchestrator
{
    Task ConvertAsync(
        IReadOnlyList<ConversionItem> items,
        ConversionOptions options,
        IProgress<ConversionProgress> progress,
        CancellationToken cancellationToken);
}
```

职责：

- 控制并发。
- 更新任务状态。
- 分发 HEIC 和 LIVP 处理流程。
- 捕获单文件异常。
- 汇总转换结果。

## 7. 转换流程设计

### 7.1 HEIC/HEIF 转换流程

```text
ConversionItem
    ↓
确认类型为 HEIC/HEIF
    ↓
生成输出 JPG 路径
    ↓
调用 IImageConverter.ConvertToJpegAsync
    ↓
更新 OutputPaths
    ↓
状态置为 Success 或 Failed
```

### 7.2 LIVP 解包流程

```text
ConversionItem
    ↓
确认类型为 LIVP
    ↓
创建临时工作目录
    ↓
调用 ILivpExtractor.ExtractAsync
    ↓
图片处理
        ├── HEIC/HEIF: 转 JPG
        └── JPG/JPEG: 复制
    ↓
视频处理
        ├── ConvertMovToMp4 = false: 复制 MOV
        └── ConvertMovToMp4 = true: 转 MP4
    ↓
清理临时目录
    ↓
状态置为 Success 或 Failed
```

## 8. 输出路径设计

### 8.1 输出目录规则

```text
如果用户指定 OutputDirectory:
    使用用户指定目录
否则:
    使用源文件所在目录/Converted
```

### 8.2 文件命名规则

| 输入 | 输出示例 |
| --- | --- |
| `IMG_0001.heic` | `IMG_0001.jpg` |
| `IMG_0002.livp` | `IMG_0002.jpg` + `IMG_0002.mov` |
| `IMG_0002.livp` 且转 MP4 | `IMG_0002.jpg` + `IMG_0002.mp4` |

### 8.3 冲突处理

```text
IMG_0001.jpg 已存在
    ↓
尝试 IMG_0001_1.jpg
    ↓
如果仍存在，继续递增编号
```

## 9. UI 设计

### 9.1 MainWindow

主窗口负责承载主要工作流。

控件区域：

- CommandBar：添加文件、添加文件夹、清空列表。
- SettingsPanel：输出目录、JPG 质量、LIVP 视频选项。
- DataGrid 或 ListView：转换任务列表。
- ProgressBar：整体进度。
- FooterActions：开始转换、取消、打开输出目录。

### 9.2 MainViewModel

主要属性：

```csharp
public ObservableCollection<ConversionItemViewModel> Items { get; }
public ConversionOptionsViewModel Options { get; }
public bool IsConverting { get; }
public int TotalCount { get; }
public int SuccessCount { get; }
public int FailedCount { get; }
public int SkippedCount { get; }
```

主要命令：

```csharp
public IAsyncRelayCommand AddFilesCommand { get; }
public IAsyncRelayCommand AddFolderCommand { get; }
public IRelayCommand ClearCommand { get; }
public IAsyncRelayCommand StartConversionCommand { get; }
public IRelayCommand CancelCommand { get; }
public IRelayCommand OpenOutputFolderCommand { get; }
```

建议使用 CommunityToolkit.Mvvm 减少样板代码。

## 10. 并发与取消

### 10.1 并发模型

使用 `SemaphoreSlim` 控制并发。

```text
任务列表
    ↓
Parallel worker with SemaphoreSlim
    ↓
每个文件独立转换
    ↓
通过 IProgress 回传状态
```

### 10.2 取消机制

- UI 层持有 `CancellationTokenSource`。
- 用户点击取消后触发 token。
- 尚未开始的任务标记为 Canceled。
- 正在执行的任务尽力取消。
- 外部 FFmpeg 进程需要在取消时终止。

## 11. 临时文件管理

LIVP 解包需要临时目录。

建议路径：

```text
%LOCALAPPDATA%/ApplePictureTools/Temp/{conversionItemId}/
```

规则：

- 每个 LIVP 任务使用独立临时目录。
- 成功或失败后尽量清理。
- 应用启动时清理超过 24 小时的残留临时目录。

## 12. 日志设计

日志路径：

```text
%LOCALAPPDATA%/ApplePictureTools/Logs/app.log
```

日志内容：

- 应用启动和版本信息。
- 文件导入数量。
- 格式识别结果。
- 单文件转换开始、成功、失败。
- FFmpeg 命令退出码和 stderr 摘要。

用户界面只显示简化错误，详细错误写入日志。

## 13. 外部依赖处理

### 13.1 Magick.NET

需要验证所选 NuGet 包是否包含 HEIC/HEIF 支持。若默认包不包含 HEIC 解码能力，需要：

- 选择带 HEIC 支持的发行包。
- 或改用 Windows Imaging Component + HEIF Image Extensions。
- 或封装 libheif 原生库。

第一版建议先用 Magick.NET 快速验证 HEIC 转 JPG 能力。

### 13.2 FFmpeg

FFmpeg 可采用两种方式：

| 方式 | 说明 |
| --- | --- |
| 随应用打包 | 用户体验最好，但需要确认分发许可 |
| 用户自行配置路径 | 法务风险较低，但体验差 |

第一版开发阶段建议使用配置路径，商品化前再确认打包方式。

## 14. 异常模型

建议定义领域异常：

```csharp
public sealed class UnsupportedMediaFormatException : Exception;
public sealed class MediaDecodeException : Exception;
public sealed class LivpArchiveException : Exception;
public sealed class OutputWriteException : Exception;
public sealed class ExternalToolException : Exception;
```

异常转换规则：

- Core 层抛出明确异常。
- Orchestrator 捕获异常并写入 `ConversionItem.ErrorMessage`。
- UI 显示用户可读错误。

## 15. 测试策略

### 15.1 单元测试

| 测试对象 | 测试内容 |
| --- | --- |
| FormatDetector | 扩展名识别、HEIF 文件头识别、LIVP ZIP 检测 |
| OutputPathService | 输出目录、重名编号、扩展名替换 |
| LivpExtractor | 标准 LIVP、缺少图片、缺少视频、无效 ZIP |
| ConversionOrchestrator | 单文件失败不影响批次、取消任务 |

### 15.2 集成测试

- 使用样例 `.heic` 转换为 `.jpg`。
- 使用样例 `.livp` 解包为图片和视频。
- 使用包含错误文件的混合批次验证结果汇总。

### 15.3 手动验收

- 拖拽导入文件。
- 选择文件夹导入。
- 转换 100 个以上文件时 UI 保持响应。
- 输出目录权限不足时显示错误。
- 取消转换后状态正确。

## 16. 开发里程碑

### Milestone 1: 项目骨架

- 创建 WinUI 3 应用。
- 创建 Core 和 Infrastructure 类库。
- 接入 MVVM。
- 建立主窗口基础布局。

### Milestone 2: 文件导入和格式识别

- 添加文件和文件夹导入。
- 实现 FileScanner。
- 实现 FormatDetector。
- UI 显示任务列表。

### Milestone 3: HEIC 转 JPG

- 接入 Magick.NET。
- 实现 ImageConverter。
- 支持批量 HEIC 转 JPG。
- 显示成功和失败结果。

### Milestone 4: LIVP 解包

- 实现 LivpExtractor。
- 支持 LIVP 图片输出。
- 支持 LIVP 视频复制输出。
- 增加临时目录清理。

### Milestone 5: 视频 MP4 转换和体验完善

- 接入 FFmpeg。
- 可选 MOV 转 MP4。
- 完善取消、日志和错误提示。
- 补充测试和 README。

## 17. 风险与应对

| 风险 | 影响 | 应对 |
| --- | --- | --- |
| HEIC 解码库不稳定或缺少 codec | 核心转换失败 | 早期做技术 spike，验证 Magick.NET 或 WIC 方案 |
| FFmpeg 分发许可不明确 | 商品发布风险 | 开发阶段配置路径，发布前确认许可和打包方式 |
| LIVP 格式差异 | 解包失败 | 使用 ZIP 读取失败时给出明确错误，收集样本补充兼容 |
| 大批量转换 UI 卡顿 | 用户体验差 | 转换放后台线程，UI 只接收进度事件 |
| EXIF 丢失 | 用户照片信息不完整 | V1 可接受，后续版本引入 EXIF 保留 |

## 18. 第一版完成定义

第一版完成时，应具备以下能力：

- WinUI 3 应用可以启动。
- 用户可以导入 `.heic` 和 `.livp` 文件。
- 应用可以识别 HEIC、HEIF、LIVP 和 Unsupported。
- HEIC/HEIF 可以转换为 JPG。
- LIVP 可以解包输出 JPG 和 MOV。
- 可选支持 MOV 转 MP4。
- 每个任务都有状态、输出路径和失败原因。
- 转换过程不阻塞 UI。
- 原文件不被修改。
