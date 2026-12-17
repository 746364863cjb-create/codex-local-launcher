# Codex Local Launcher · v0.2.0 预览版

提供 Windows x64 和 macOS 双架构启动器。独立社区项目，MIT 许可，与 OpenAI、v2rayN 和 Xray 无官方关联。需要自己的桌面应用、v2rayN、Xray 节点和账号。

## 下载 v0.2.0

[**下载 Skill 安装包**](https://github.com/746364863cjb-create/codex-local-launcher/releases/download/v0.2.0/CodexLocalLauncher-v0.2.0-skill.zip) · [Windows x64](https://github.com/746364863cjb-create/codex-local-launcher/releases/download/v0.2.0/CodexLocalLauncher-v0.2.0-win-x64.zip) · [macOS 通用版](https://github.com/746364863cjb-create/codex-local-launcher/releases/download/v0.2.0/CodexLocalLauncher-v0.2.0-macOS-universal.zip) · [SHA-256 校验值](https://github.com/746364863cjb-create/codex-local-launcher/releases/download/v0.2.0/SHA256SUMS.txt)

推荐下载完整的 **Skill 安装包**。GitHub 自动生成的 Source code 只含源码和安装说明模板，不含编译好的应用。Windows 程序未签名，macOS 版本尚未公证或通过实机验证。

## 最简单的安装方式

下载 **Skill** 压缩包，完整解压到电脑。把解压的文件夹拖进可以访问本机文件的 Codex 对话，或者直接给出本机绝对路径，然后发送下面这句话。

> 请读取此文件夹中的 SKILL.md，检查本机环境，按我的系统安装 Codex Local Launcher，并用已有的 v2rayN 节点做一次 HTTPS 自检。保留当前会话和系统代理设置。

不必永久注册 Skill。首次安装时若 Codex 本身无法连接，可暂用原有网络方式，或用单独的平台包手动安装。不要把个人订阅链接或配置发给别人。先用 v2rayN 连接一个 Xray 单节点，保证配置文件已生成。建议仅在信任来源并审阅内容后安装。包内校验值不能证明发布者身份。

## Mac 手动安装

1. 解压 macOS 包，将 Codex Local Launcher.app 拖到个人应用程序目录 ~/Applications。程序同时包含 Apple Silicon 和 Intel 架构。需使用兼容本机的官方应用及 Xray。尚未经过 Apple 开发者签名和公证，系统可能阻止打开。保留系统安全设置。
2. 确认 /Applications 或 ~/Applications 下有含 Contents/Resources/codex 的 Codex.app 或 ChatGPT.app，以及 v2rayN.app/Contents/MacOS/bin/xray/xray。启动器读取 ~/Library/Application Support/v2rayN/binConfigs/config.json。自定义目录暂不支持。
3. 按 Command + Q 退出原应用，双击新启动器。它为官方应用设置代理参数和环境变量，正常退出主进程会清理独立 Xray。启动器不更改系统代理。若希望其他应用直连，请确认原有代理、TUN 或 VPN 已关闭。
4. 可选检查，在终端运行下方命令。第一行离线检查，第二行经独立节点向 https://chatgpt.com/ 发送一次无登录请求。

~~~sh
"$HOME/Applications/Codex Local Launcher.app/Contents/MacOS/launcher" --check
"$HOME/Applications/Codex Local Launcher.app/Contents/MacOS/launcher" --test
~~~

卸载时退出应用后移除该启动器即可。Mac 版已交叉编译并完成离线逻辑和文件结构测试，尚未在 Mac 实机运行。HTTPS 自检不验证账号登录、WebSocket 或完整对话。

## 限制与源码

两个版本均仅使用 proxy 标签的单个 Xray 出站，支持 vless、vmess、trojan、shadowsocks 配置。仅监听随机本机端口，无认证。其他本机软件可主动接入，子进程也可能继承变量，不能保证强隔离。强制结束启动器可能留下 Xray。请遵守适用的服务和网络规则。

源码包中 Windows 的构建步骤见下文。Mac 使用 Go 标准库，在 macos 目录运行 go test . 和 go build -trimpath -o launcher . 可构建当前架构的程序。跨平台打包见 package.py。Go 许可见 macos/GO-LICENSE。


## Windows 手动安装与开发

双击启动官方 Codex 桌面应用，同时为它启动一个独立的本地 Xray 进程。沿用 v2rayN 上次生成的节点配置，无需手动打开 v2rayN，也不会改写 Windows 系统代理。

```text
Codex / ChatGPT 及继承代理设置的子进程
    └── 127.0.0.1 随机端口 → 独立 Xray → 自己的节点
其他程序
    └── 保持原来的网络设置
```

### 第一次使用

1. 准备 Windows 10/11 x64、.NET Framework 4.8、Windows PowerShell 和官方商店应用（包名 OpenAI.Codex）。本工具不提供账号、订阅、节点或额度。
2. 在自己信任的 v2rayN 中选一个单节点，使用 Xray 内核成功连接一次。确认安装目录内有 `bin\xray\xray.exe` 和 `binConfigs\config.json`。
3. 若要让其他软件直连，先确认系统代理和 TUN 均已关闭。退出 v2rayN，并从托盘完全退出 ChatGPT / Codex。
4. 解压 **win-x64** 包到固定目录，双击 `CodexLocalLauncher.exe`。首次选择你自己的 `v2rayN.exe`，启动器会记住目录。不要选择他人发来的未知程序。无需管理员权限。
5. 以后直接打开启动器。可右键给它创建桌面快捷方式，命名为 Codex。原版应用入口不会触发本工具。

下载的是源码包？双击 `build.cmd`，使用 `bin` 里的程序。编译无需联网。

### 日常使用与排错

| 现象 | 处理方式 |
| --- | --- |
| 提示应用已经运行 | 在托盘退出官方应用后重开。关闭窗口可能只是最小化。 |
| 找不到配置或内核 | 核对上述文件。仅支持这个目录结构，部分安装版、sing-box、链式和负载均衡配置不适用。 |
| 想换节点 | 完全退出应用，在 v2rayN 切换并连接，再退出 v2rayN，重开启动器。启动器不会自行更新订阅。 |
| 选错目录 | 在启动器目录的 PowerShell 中运行 `.\CodexLocalLauncher.exe --setup`，重选后将启动应用。 |
| 想单独测试 | 运行 `.\CodexLocalLauncher.exe --test`。系统 curl.exe 会通过临时端口向 https://chatgpt.com/ 发一次无登录请求。仅 2xx 或 3xx 通过，不能据此确认登录、对话或 WebSocket 可用。 |
| 连接超时 | 检查节点、TUN 和其他 VPN 是否互相影响。此版本不自动绑定物理网卡。 |
| 如何卸载 | 完全退出应用，删除启动器目录、自建快捷方式和 `%LOCALAPPDATA%\CodexLocalLauncher\folder.txt`。 |

### 工作原理与边界

- 只读取生成配置中标签为 `proxy` 的单个出站，协议名允许 vless、vmess、trojan、shadowsocks。具体可用性取决于本地内核和节点。自定义 DNS、分流、其他出站和 TUN 配置不会一并加载。
- 节点参数通过标准输入交给本机 Xray。只保存 v2rayN 目录，启动器不写出节点副本，不收集遥测。分享时请勿附带真实配置、订阅链接或个人日志。
- 通过应用启动参数和子进程环境变量指定 HTTP 代理。Codex 启动的终端、Git 等也可能继承设置。应用可忽略代理，其他本机进程也可主动连接该无认证回环端口。没有防火墙级的进程隔离或断网保护。
- 正常退出官方应用后，启动器会停止自己创建的 Xray。强制结束启动器可能留下进程。不要误关其他应用的 Xray。
- 如果系统原先启用了 VPN、TUN 或代理，其他程序仍受原设置影响。请遵守适用的网络规则和服务条款。

### Windows 开发

在源码目录运行 `.\build.cmd` 生成 x64 窗口程序，运行 `.\test.cmd` 执行六项离线配置测试。使用系统 .NET Framework C# 编译器，无 NuGet 依赖。静默自检可用 `--test "v2rayN 所在目录"`，不写入目录偏好。退出码 0 表示通过，1 表示失败，2 表示实例冲突，3 表示取消，4 表示目录无效。

此预览版已在一台 Windows x64 电脑上完成编译、配置测试和独立 HTTPS 自检。尚未覆盖其他电脑的首次启动、登录及完整退出流程。发布的 EXE 未签名，可审核源码后自行编译。

项目独立维护，与 OpenAI、v2rayN 和 Xray 无官方关联。MIT 许可仅覆盖本项目代码，第三方程序与品牌资源均未打包。
