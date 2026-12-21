<div align="center">

<img src="assets/icon.png" alt="ZteOnu.Windows" width="128" />

# ZteOnu.Windows

**中兴光猫 `webFac` 工厂 / Telnet 一键开启工具（Windows 图形化双语版）**

**中文** | [English](./README_EN.md)

</div>

---

基于 [Septrum101/zteOnu](https://github.com/Septrum101/zteOnu) 封装的 Windows 原生 Fluent 图形化工具，单文件内置核心程序，免配置环境、免敲命令行，支持实时中英文界面切换。

## 特性

- **单文件自动部署**：内置编译好的 `zteOnu` 核心，打开后自动写入 `C:\Program Files\ZteOnu.Windows\` 并创建开始菜单快捷方式，无需配置 Go 或额外运行库。
- **界面实时双语**：默认中文界面，右上角支持 **中文 / English** 一键实时切换。
- **完整协议支持**：自动协商 `webFac` 协议版本，完整支持 **V1**、**V2**、**V3（2024/2025 `rerand22` 与 2026 `rerand34`）** 及 **MIPS** 分支。
- **可视化网卡与 MAC 配置**：自动枚举本机在线物理网卡（显示 IPv4 与 MAC），支持路由自动检测、指定网卡（`--iface`）或自定义客户端 MAC（`-m`）。
- **三种 Telnet 模式**：
  - **仅临时 Telnet**：通过 `webFac` 开启并实际登录验证临时 Telnet 凭证后输出，不改动光猫永久配置。
  - **永久 Telnet（免重启，`--telnet`）**：验证通过后写入永久配置并原地重启 `telnetd` 生效（`root` / `Zte521`），无需重启光猫。
  - **永久 Telnet（重启生效，`--telnet-restart`）**：写入永久配置后重启光猫生效（`root` / `Zte521`）。
- **实用快捷操作**：支持实时日志终端输出、一键复制等效命令行、一键呼出 Windows Telnet 窗口。

## 支持协议版本

| 版本 | 固件年代 | 响应格式 | 密钥池 | 是否校验客户端 MAC |
| :--- | :--- | :--- | :--- | :--- |
| V1 | 早期固件 | （空响应） | `AesKeyPool` | 否 |
| V2 | 2022 | `newrand=N` | `AesKeyPoolNew` | 是（`SendInfo`） |
| V3 | 2024–2026 | `re_rand=N&M&<mac>` | `AesKeyPool2025` | 是（`SendInfo`，支持 `rerand22` / `rerand34`） |
| M | MIPS | `mipsrand=N` | `AesKeyPoolM` | 是（`SendInfo`） |

## 使用方法

1. 前往 [Releases](https://github.com/Chuhe2333/ZteOnu.Windows/releases) 下载 `ZteOnu.Windows.exe`。
2. 电脑通过网线或 Wi-Fi 直连光猫，确保可访问光猫管理 IP（默认 `192.168.1.1`）。
3. 打开 `ZteOnu.Windows.exe`，确认或修改光猫 IP、端口与管理员账号密码（默认 `telecomadmin` / `nE7jA%5m`）。
4. 按需选择 **绑定网卡**、**V3 Proof 布局**（2024/2025 固件选 `rerand22`，2026 新固件可切换 `rerand34`）与 **Telnet 开启模式**。
5. 点击 **一键开启 Telnet**，等待底部终端输出 `telnet verified, temp factory telnet is open`（及永久 Telnet 验证成功提示）即可。

## 本地编译

依赖 Windows 自带的 `.NET Framework 4.8`（`csc.exe`），无需安装 Visual Studio：

```powershell
.\build.ps1
```

编译产物输出至 `dist\ZteOnu.Windows.exe`。

## 致谢

- [Septrum101/zteOnu](https://github.com/Septrum101/zteOnu)
