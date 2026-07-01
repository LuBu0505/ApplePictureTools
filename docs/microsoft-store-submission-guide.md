# Microsoft Store Submission Guide

本文档用于准备 Apple Picture Tools 的 Microsoft Store 上架资料和提交步骤。

## 1. 上架前准备

需要准备：

- Microsoft Partner Center 开发者账号。
- 应用名称：Apple Picture Tools。
- 发布者信息：编码者卢布。
- GitHub Repo：https://github.com/LuBu0505/ApplePictureTools。
- 隐私政策页面或文件：见 [privacy-policy.md](privacy-policy.md)。
- Store listing 文案：见 [store-listing-template.md](store-listing-template.md)。
- 应用截图。
- 应用图标和 Store logo。
- MSIX / `.msixupload` 包。

## 2. Store 包建议

当前 App 是 unpackaged 模式，适合开发和直接 exe 分发。Store 上架建议创建 MSIX 包：

1. 在 Visual Studio 中打开 `ApplePictureTools.sln`。
2. 新增 `Windows Application Packaging Project`。
3. 将 `ApplePictureTools.App` 添加为 packaging project 的应用引用。
4. 设置 Package Identity。
5. 设置 Publisher。必须与 Partner Center 账号证书匹配。
6. 配置图标、Display name、Description、Version。
7. 右键 packaging project，选择 `Publish` 或 `Create App Packages`。
8. 选择 `Microsoft Store using a new app name` 或手动关联已有 Store app。
9. 生成 `.msixupload`。

## 3. Store listing 字段

| 字段 | 建议内容 |
| --- | --- |
| App name | Apple Picture Tools |
| Short description | Batch convert iPhone HEIC, HEIF, and LIVP files on Windows. |
| Category | Photo & video |
| Support contact | GitHub Issues |
| Website | https://github.com/LuBu0505/ApplePictureTools |
| Privacy policy | GitHub Pages 或仓库中的隐私政策链接 |

完整文案模板见 [store-listing-template.md](store-listing-template.md)。

## 4. 截图要求

建议至少准备 4 张截图：

1. 转换主页：展示文件导入、输出目录和转换按钮。
2. 文件列表：展示文件夹、类型、状态和输出提示。
3. 高级选项：展示水印、MOV 转 MP4、图片格式、Live Photo 输出选项。
4. Feedback 或联系方式页面。

截图中不要出现私人路径、真实照片、人脸、位置或客户数据。

## 5. 认证风险检查

- 应用启动不崩溃。
- 没有要求管理员权限。
- 没有未经用户确认上传文件。
- Feedback 不自动上传本地文件。
- 隐私政策说明清楚本地文件处理方式。
- 如果依赖 FFmpeg，应说明 MOV 转 MP4 是可选能力，并在缺失时给出清晰错误。
- 不使用 Apple 商标暗示官方授权；说明这是 iPhone 媒体文件转换工具。

## 6. Partner Center 提交流程

1. 登录 Partner Center。
2. 创建新应用并保留名称 `Apple Picture Tools`。
3. 填写价格和可用性。
4. 上传 `.msixupload`。
5. 填写 Store listing。
6. 填写年龄分级问卷。
7. 填写隐私政策 URL。
8. 上传截图和图标。
9. 运行本地 Windows App Certification Kit。
10. 提交认证。

## 7. Windows App Certification Kit

安装 Windows SDK 后运行：

```powershell
"C:\Program Files (x86)\Windows Kits\10\App Certification Kit\appcertui.exe"
```

选择生成的 MSIX 包进行认证测试。修复错误后再上传 Store。