<div align="center">

<img src="assets/icon.png" alt="ZteOnu.Windows" width="128" />

# ZteOnu.Windows

**One-click Windows GUI for unlocking Factory / Telnet mode on ZTE ONUs (Bilingual CN / EN)**

[中文](./README.md) | **English**

</div>

---

A native Windows Fluent GUI wrapper around [Septrum101/zteOnu](https://github.com/Septrum101/zteOnu) with an embedded core binary and instant Chinese / English UI switching. No Go runtime, no CLI memorization, no UAC prompt required.

## Features

- **Single-File Auto-Install**: Bundles the compiled `zteOnu` core directly inside `ZteOnu.Windows.exe`; on launch it automatically installs itself to `C:\Program Files\ZteOnu.Windows\` and creates a Start Menu shortcut.
- **Instant Bilingual UI**: Defaults to Chinese with a one-click **中文 / English** toggle in the header bar.
- **Full `webFac` Protocol Coverage**: Auto-negotiates **V1**, **V2**, **V3 (`rerand22` for 2024/2025 firmware & `rerand34` for 2026 firmware)**, and **M (MIPS)**.
- **Visual Network Interface & MAC Picker**: Lists active local adapters with IPv4 and MAC addresses; supports route auto-detection, interface pinning (`--iface`), or custom client MAC override (`-m`).
- **Three Telnet Modes**:
  - **Temp Telnet Only**: Opens and verifies temporary factory telnet credentials without altering persistent settings.
  - **Permanent Telnet — No Reboot (`--telnet`)**: Persists `root` / `Zte521` and restarts `telnetd` in place without rebooting the ONU.
  - **Permanent Telnet — Reboot (`--telnet-restart`)**: Persists `root` / `Zte521` and reboots the ONU to apply.
- **Built-in Utilities**: Real-time console output, one-click CLI command copy, and quick Windows Telnet launcher.

## Supported Protocol Versions

| Version | Firmware | Response Format | Key Pool | Client MAC Required |
| :--- | :--- | :--- | :--- | :--- |
| V1 | Legacy | *(empty)* | `AesKeyPool` | No |
| V2 | 2022 | `newrand=N` | `AesKeyPoolNew` | Yes (`SendInfo`) |
| V3 | 2024–2026 | `re_rand=N&M&<mac>` | `AesKeyPool2025` | Yes (`SendInfo`, `rerand22` / `rerand34`) |
| M | MIPS | `mipsrand=N` | `AesKeyPoolM` | Yes (`SendInfo`) |

## Usage

1. Download `ZteOnu.Windows.exe` from [Releases](https://github.com/Chuhe2333/ZteOnu.Windows/releases).
2. Connect your PC to the ZTE ONU network (default IP `192.168.1.1`).
3. Launch `ZteOnu.Windows.exe` and verify the ONU IP, ports, and credentials (default `telecomadmin` / `nE7jA%5m`).
4. Optionally choose a specific network adapter, V3 Proof layout (`rerand22` or `rerand34`), and desired Telnet mode.
5. Click **Start Unlock** and watch the live console for `telnet verified, temp factory telnet is open`.

## Build from Source

Uses the built-in Windows `.NET Framework 4.8` compiler (`csc.exe`) — no Visual Studio required:

```powershell
.\build.ps1
```

Output executable: `dist\ZteOnu.Windows.exe`.

## Credits

- [Septrum101/zteOnu](https://github.com/Septrum101/zteOnu)
