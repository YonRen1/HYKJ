# HYKJ 荒野科技模组 (Survivalcraft2-HYKJ)

## 📌 模组简介

荒野科技（HYKJ）是一款基于[生存战争插件版 API](https://gitee.com/SC-SPM/SurvivalcraftApi/) SCAPI1.9开发的开放世界生存模组，始创于2023年10月，历经多次迭代优化，现已成为一款内容丰富、玩法多样的生存类模组。

在游戏中，玩家将扮演一名被海盗流放至荒岛的海难者，手无寸铁地从原始人开始重新发育。模组以前期拓展为核心玩法，通过收集资源、打造工具、建造设施，最终在这片荒岛上生存下去。

## 🛠️ 模组架构

| 项目 | 版本 |
|------|------|
| API版本 | 2.4 API1.9 |
| .NET版本 | 9.0 |
| 开发平台 | C# (Termux/MT管理器/Visual Studio/Rider) |

## 🔧 使用说明

### 前置要求

1. 安装生存战争插件版（SC-SPM/SurvivalcraftApi）
2. 确保游戏版本与模组兼容
3. 推荐NET 9.0运行环境

### 安装方法

1. 从发行版本下载正式模组包
2. 将模组文件放入游戏的Mods文件夹
3. 启动游戏，在模组列表中启用HYKJ模组
4. 创建新世界开始游戏

## 💻 模组开发

### 开发环境

**移动端开发**：
- 使用Termux安装Git
- 克隆本仓库到本地
- 使用C# Shell或MT管理器进行代码修改

**桌面端开发**：
- 使用Git克隆仓库
- 推荐IDE：Visual Studio 或 JetBrains Rider
- 支持断点调试和代码补全

### 构建说明

1. 克隆项目仓库
2. 使用IDE打开解决方案文件
3. 配置.NET 9.0编译环境
4. 编译生成DLL文件
5. 将编译产物放入游戏Mods目录测试

### 代码结构

```
HYKJMod/
├── Block/           # 方块实现
├── Component/       # 游戏组件
├── Dialog/          # 对话框系统
├── Subsystem/       # 子系统处理
├── Widget/          # UI组件
├── MOD/Assets/      # 资源文件
│   ├── HYKJTextures/  # 纹理资源
│   ├── Models/        # 3D模型
│   ├── Lang/          # 语言包
│   └── CraftingRecipes.xml  # 合成配方
└── ModLoader.cs     # 模组入口
```

## 📢 公告系统（远程 JSON）

模组在游戏加载时从仓库根目录拉取 [`Announcement.json`](./Announcement.json)，解析后：

- 缓存到本地的 `ModSettings.xml`（模组的 `<Mod PackageName="Survivalcraft.HYKJ">` 节点下）；
- **首次加载**或**远程公告与本地缓存不一致**时，进入主界面自动弹窗；
- 玩家点击主界面右下角**公告按钮**时，直接读取本地缓存弹窗（不联网，秒开）。

### 修改公告

只需编辑仓库根目录的 `Announcement.json` 并推送到 `master` 分支，玩家下次启动游戏即会自动获取。

```json
{
  "Id": "2026.08.09.001",
  "Title": "公告标题",
  "Date": "2026-08-09",
  "Content": "公告正文，支持用 \\n 换行",
  "Url": "https://gitee.com/YonRen/Survivalcraft2-HYKJ/issues",
  "UrlText": "按钮文字"
}
```

| 字段 | 必填 | 说明 |
|------|------|------|
| `Id` | 否 | 公告唯一标识，**改一下 Id 或正文即可触发新公告弹窗**；缺省时按正文自动生成指纹 |
| `Title` | 否 | 公告标题，缺省显示「荒野科技公告」 |
| `Content` | **是** | 公告正文，支持 `\n` 换行 |
| `Date` | 否 | 发布时间，仅用于展示 |
| `Url` / `UrlText` | 否 | 可选链接按钮，点击用系统浏览器打开；`UrlText` 缺省显示「打开链接」 |

> 注：`Announcement.txt` 为旧版公告源，仅用于兼容已发布的旧版本客户端，新版本已改用 JSON。

## 📜 更新日志

完整更新日志请查看 [HairstyleVersion.md](./HairstyleVersion.md)

## 🤝 交流与支持

### 模组群聊

- **QQ群**：786212967（生存战争原始人指挥部）

### 贡献与反馈

我们欢迎玩家提出建议和反馈：
- 在Gitee仓库提交Issue
- 通过官方群联系开发团队
- 提交Pull Request参与代码贡献

### 致谢

感谢所有为模组发展提供支持和建议的玩家，以及生存战争插件版开发团队。

## 📄 许可证

本模组遵循开源许可证协议。

---

**生存战争荒野科技模组** - 在荒岛上书写你的生存传奇