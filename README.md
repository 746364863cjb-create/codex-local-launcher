# Codex Local Launcher

**给官方 Codex 设置单独的代理，保留其他应用原有的网络设置。** 独立 Xray 模式随 Codex 启停。Mac 也可以复用 Shadowrocket 已经开放的本机代理端口，无需安装 v2rayN。

| 你的环境 | 选择哪种方式 | 完全退出 Codex 后 |
| --- | --- | --- |
| Windows 或 Mac，已有 v2rayN | 读取上次选择的单个 Xray 节点 | 关闭启动器创建的 Xray |
| Windows，已有旧版 v2rayN 和 V2Ray 4.x（主分支构建） | [运行独立 V2Ray](#windows-旧版-v2rayn-独立模式) | 关闭启动器创建的 V2Ray |
| Windows，已有本机 HTTP 或 SOCKS5 代理（需用当前源码构建） | [复用本机代理](#windows-复用本机代理) | 由现有代理客户端管理 |
| Mac，Shadowrocket 已提供 HTTP 或 SOCKS5 端口 | [复用本机代理](#mac-手动安装)，不需要节点链接 | 保持小火箭原状 |
| Mac，希望不开小火箭也能用 | 自备独立 Xray 和本机 Xray 配置 | 关闭启动器创建的 Xray |

**复用端口不能把整机 VPN 变成仅 Codex 使用的代理。** 如果关闭小火箭后端口消失，又想让其他软件直连，请选独立 Xray 方式。所有模式都不会主动切换系统 VPN。

## v0.3.2 安全更新

后续主分支变更见[更新记录](CHANGELOG.md)。

- **Windows** 使用支持进程路由的 Xray（本机测试版本 26.6.1），按官方应用及 Codex 运行时的可执行文件路径放行。自检仅放行启动器自身。旧内核或路径不匹配可能导致连接失败。单独启动的 Git、终端或插件即使继承代理变量也可能无法联网。
- **Mac** 独立 Xray 只放行目标为 TCP 443 的请求。不能按进程隔离，其他本机程序仍可能使用该端口。复用 Shadowrocket 时访问策略由原客户端决定。
- 首次安装和更新前请阅读 [安全说明](SECURITY.md)，核对下载来源与 SHA-256。保留系统安全检查。需要使用其他端口或客户端的用户请先确认兼容性。

## 为什么做这个项目

在我的网络环境里，直接打开官方 Codex 经常连不上。每次想写点代码，我都得先打开 v2rayN，开启系统代理或 TUN，再回到 Codex。写完代码，还得记得把代理关掉。

我想继续用自己的官方账号和订阅，让 Codex 自动用上 v2rayN 里选好的节点。**平时只有 Codex 需要代理，浏览器、微信和游戏照常直连就好。**

所以我把开关代理这两步交给了启动器。现在桌面上仍然可以只放一个叫「Codex」的快捷方式，把它指向这个启动器就行。

## 使用 v2rayN 时，双击之后发生了什么

1. **读取已有节点。** 启动器从 v2rayN 上次生成的本地配置里取出一个 Xray 节点。无需把订阅链接交给安装 Skill，也无需让 v2rayN 常驻。
2. **启动官方应用。** 启动器在本机随机端口启动独立的 Xray，把代理地址传给这次启动的 Codex。登录和对话仍在官方应用里完成，代理流量消耗自己的节点套餐。
3. **用完自动关闭。** 正常完全退出官方应用后，启动器只停止自己启动的 Xray。Windows 上如果应用还在托盘里，代理会继续运行。

```text
官方 Codex 和受支持的运行时进程 → 本机独立 Xray → 自己的节点 → OpenAI
单独打开的浏览器、微信、游戏       → 原有网络设置（原来直连就继续直连）
```

**临时想让浏览器也走代理？** 可以照常打开 v2rayN。启动器不会跟着切换已加载的节点，也不会在退出时关闭你手动打开的 v2rayN。系统代理可能影响其他应用，TUN 或 VPN 还可能改变独立 Xray 的网络路径。在 Windows 上，如果先开 Codex、再开 v2rayN 的 TUN 导致 Dot 超时，可以使用下方的 [TUN 兼容模式](#windows-tun-兼容模式)。

**Skill 负责安装，启动器负责日常联网。** 你可以让 Codex 检查本机环境、安装并自检，也可以手动安装。以后每次使用都从新快捷方式打开。直接点原版应用图标会跳过启动器。

## 下载 v0.3.2

[**下载 Skill 安装包**](https://github.com/746364863cjb-create/codex-local-launcher/releases/download/v0.3.2/CodexLocalLauncher-v0.3.2-skill.zip) · [Windows x64](https://github.com/746364863cjb-create/codex-local-launcher/releases/download/v0.3.2/CodexLocalLauncher-v0.3.2-win-x64.zip) · [macOS 通用版](https://github.com/746364863cjb-create/codex-local-launcher/releases/download/v0.3.2/CodexLocalLauncher-v0.3.2-macOS-universal.zip) · [SHA-256 校验值](https://github.com/746364863cjb-create/codex-local-launcher/releases/download/v0.3.2/SHA256SUMS.txt)

推荐下载完整的 **Skill 安装包**。GitHub 自动生成的 Source code 只含源码和安装说明模板，不含编译好的应用。Windows 程序未签名，macOS 版本尚未公证或通过实机验证。

## 让 Codex 帮你安装

使用 v2rayN 时先用 Xray 单节点成功连接一次。Mac 上使用小火箭时，先确认客户端提供的本机代理协议和端口。然后下载并完整解压 **Skill** 包。把解压的文件夹拖进可以访问本机文件的 Codex 对话，或者直接给出本机绝对路径，然后发送下面这句话。

> 请读取此文件夹中的 SKILL.md，检查本机环境，按我的系统安装 Codex Local Launcher，按我现有的代理方式做 HTTPS 自检。若使用 Shadowrocket，请先核对本机端口和协议，不要开关 VPN。保留当前会话和系统代理设置。

不必永久注册 Skill。首次安装时若 Codex 本身无法连接，可暂用原有网络方式，或用单独的平台包手动安装。不要把个人订阅链接或配置发给别人。建议仅在信任来源并审阅内容后安装。包内校验值不能证明发布者身份。

## Windows 手动安装

1. 准备 Windows 10/11 x64、.NET Framework 4.8、Windows PowerShell 和官方商店应用（包名 OpenAI.Codex）。本工具不提供账号、订阅、节点或额度。
2. 在自己信任的 v2rayN 中选一个单节点，使用 Xray 内核成功连接一次。确认安装目录内有 `bin\xray\xray.exe` 和 `binConfigs\config.json`。
3. 若要让其他软件直连，先确认系统代理和 TUN 均已关闭。退出 v2rayN，并从托盘完全退出 ChatGPT / Codex。
4. 解压 **win-x64** 包到固定目录，双击 `CodexLocalLauncher.exe`。首次选择你自己的 `v2rayN.exe`，启动器会记住目录。不要选择他人发来的未知程序。无需管理员权限。
5. 以后直接打开启动器。可右键给它创建桌面快捷方式，命名为 Codex。原版应用入口不会触发本工具。

下载的是源码包？双击 `build.cmd`，使用 `bin` 里的程序。编译无需联网。

### Windows 复用本机代理

如果旧版 v2rayN 或其他客户端已经提供本机 HTTP CONNECT 或 SOCKS5 代理，可以复用该端口。此功能需要从当前源码运行 `build.cmd`，已发布的 v0.3.2 不支持。

让代理客户端保持运行，从其设置中确认代理协议和监听端口。若同时提供 HTTP 和 SOCKS5，优先选 HTTP，便于兼容应用子进程。以下端口仅供示例。

~~~powershell
$launcher = (Resolve-Path '.\bin\CodexLocalLauncher.exe').Path
$result = Start-Process -FilePath $launcher -ArgumentList '--test --local-proxy http 10809' -Wait -PassThru
$result.ExitCode
~~~

自检退出码 0 表示经指定代理访问 `https://chatgpt.com/` 返回 2xx 或 3xx，1 表示检查失败，2 表示已有自检正在运行。自检使用 Windows 自带的 `curl.exe`，无需启动官方应用。

完全退出官方应用后，在启动器快捷方式的目标路径后加 `--local-proxy http 10809`。只有 SOCKS5 时，把协议和端口换成实际值，例如 `--local-proxy socks5 10808`。SOCKS5 的实际登录及子进程联网需验证。

启动前会通过指定的 `127.0.0.1` 端口检查 HTTPS，连接和 TLS 验证成功后的 4xx 响应仍允许尝试启动。启动器不读取节点配置、不下载内核、不更改系统代理或 TUN。此模式的代理访问范围由现有代理客户端决定，不能与独立 Xray 的 `--tun-compatible` 混用。

### Windows 旧版 v2rayN 独立模式

主分支构建支持自带 V2Ray 4.x 的旧版 v2rayN。目录应包含 `v2rayN.exe`、`v2ray.exe` 和选中节点后生成的 `config.json`。目前支持一个标记为 `proxy` 的 VMess 或 Shadowsocks 出站。用过链式节点或其他协议时，请先选择受支持的单节点。

先用当前源码运行 `build.cmd`，再运行下面的 HTTPS 自检。将示例目录换成实际路径。

~~~powershell
$launcher = (Resolve-Path '.\bin\CodexLocalLauncher.exe').Path
$result = Start-Process -FilePath $launcher -ArgumentList '--test --legacy-v2ray "E:\v2rayN-Core"' -Wait -PassThru
$result.ExitCode
~~~

自检退出码 0 表示经该节点访问 `https://chatgpt.com/` 返回 2xx 或 3xx。4 表示目录文件缺失，1 表示配置、内核或 HTTPS 自检失败。

完全退出官方应用，在启动器快捷方式的目标路径后加 `--legacy-v2ray "E:\v2rayN-Core"`。双击后会启动单独的 `v2ray.exe`，经该内核打开官方应用。完全退出应用后，启动器停止自己启动的内核。日常打开快捷方式时无需先启动 v2rayN。

旧版模式在临时的 `127.0.0.1` 端口上只转发到 TCP 443。它不具备独立 Xray 模式的进程限制，其他本机进程也可能访问该回环端口。此模式不能与 `--tun-compatible` 一起使用。

**点「允许」后弹出另一个 Codex 窗口时**，完全退出所有桌面实例，在启动器快捷方式中使用以下参数。将目录换成实际路径。

~~~text
--legacy-v2ray "E:\v2rayN-Core" --msix-activation-test
~~~

此选项通过 Windows 商店应用激活接口打开桌面应用。启动器向桌面应用传入代理参数，并在 Codex 主目录（默认 `%USERPROFILE%\.codex`）临时创建 `.env`，让后端也使用该代理。如果已有 `.env`，启动会停止。此时可移除 `--msix-activation-test` 恢复原启动方式。

同一 Codex 主目录下新开的 CLI 也可能读取临时设置。正常退出时，启动器会清理内容未变的临时文件。如果启动器异常退出，请核对该文件的首行标记 `# Codex Local Launcher temporary proxy settings` 和内容，仅在确认它是启动器生成且未被修改的文件后清理。

### Windows TUN 兼容模式

**适用于先打开 Codex，再开启 v2rayN TUN 后，ChatGPT 里的 Dot 连不上的情况。** 默认启动方式沿用系统路由。启用兼容模式后，启动器会在启动 Xray 之前就选定物理网卡，即使此时 TUN 还没打开。

- 用 Skill 安装或升级时，可以告诉 Codex「请为我启用 Windows TUN 兼容模式，创建独立的兼容模式快捷方式并自检，保留普通入口。」
- 手动设置时，完全退出官方应用，复制启动器快捷方式，在副本「属性 → 目标」的程序路径引号后加一个空格和 `--tun-compatible`，以后从这个副本启动。
- 也可在启动器目录的 PowerShell 里运行下面的命令。第一条只自检，第二条打开应用。

~~~powershell
.\CodexLocalLauncher.exe --test --tun-compatible
.\CodexLocalLauncher.exe --tun-compatible
~~~

**网络影响**：只有独立 Xray 到节点的出站连接会请求绑定物理网卡，可能绕开 VPN 的路由。需要遵循 VPN 路由时请使用普通入口。启动器不切换 TUN，也不修改系统路由。多个已连接的物理 IPv4 默认网关同时存在时，优先选路由跃点数与接口跃点数之和较低的网卡，平局选较小的接口索引。没有符合条件的网卡或已有不同绑定时会停止。切换 Wi-Fi 和网线后请重新启动。要恢复默认行为，完全退出后使用普通入口。

### Windows 常见问题

| 现象 | 处理方式 |
| --- | --- |
| 提示应用已经运行 | 在托盘退出官方应用后重开。关闭窗口可能只是最小化。 |
| 启动官方应用提示 Windows 错误 5 | 主分支构建会尝试该商店包注册的应用执行别名。若仍失败，记录弹窗中的步骤和错误码。 |
| 找不到配置或内核 | 核对上述文件。仅支持这个目录结构，部分安装版、sing-box、链式和负载均衡配置不适用。 |
| 想换节点 | 完全退出应用，在 v2rayN 切换并连接，再退出 v2rayN，重开启动器。启动器不会自行更新订阅。 |
| 选错目录 | 在启动器目录的 PowerShell 中运行 `.\CodexLocalLauncher.exe --setup`，重选后将启动应用。 |
| 想单独测试 | 运行 `.\CodexLocalLauncher.exe --test`。启动器自身会通过临时端口向 https://chatgpt.com/ 发一次无登录 HEAD 请求。仅 2xx 或 3xx 通过，不能据此确认登录、对话或 WebSocket 可用。 |
| 连接超时 | 检查节点、TUN 和其他 VPN 是否互相影响。若仅在开启 TUN 后超时，可试用上面的兼容模式。 |
| 如何卸载 | 完全退出应用，删除启动器目录、自建快捷方式和 `%LOCALAPPDATA%\CodexLocalLauncher\folder.txt`。 |

## Mac 手动安装

macOS 版仍在测试，包含 Apple Silicon 和 Intel 架构，未经 Apple 公证，系统可能拦截。请保留安全设置。解压后把 Codex Local Launcher.app 拖到 `~/Applications`。官方 Codex.app 或 ChatGPT.app 应位于 `/Applications` 或 `~/Applications`，并包含 `Contents/Resources/codex`。

在终端设置以下变量，然后从三种方式中选择一种。选择会保存在 `~/Library/Application Support/CodexLocalLauncher/mode`，下次双击生效。

~~~sh
L="$HOME/Applications/Codex Local Launcher.app/Contents/MacOS/launcher"
~~~

### A · 复用 Shadowrocket 的本机端口

确认客户端已向本机提供无认证的 HTTP CONNECT 或 SOCKS5 代理。**1082 只是示例，务必换成本机实际端口。** 这里填的是本机代理类型，与远端节点使用的协议无关。混合端口优先选 HTTP。两条命令只运行一条。

~~~sh
"$L" --configure http 1082
# 仅提供 SOCKS5 时改用下面的命令（实验性）
# "$L" --configure socks5 1082
~~~

每次启动会先通过指定的 `127.0.0.1` 端口向 https://chatgpt.com/ 发起无登录 HTTPS HEAD 请求。代理不可用时停止启动，不回退直连。网站在 TLS 验证成功后返回 4xx 仍允许尝试打开应用。SOCKS5 支持取决于官方应用及其子进程，请实测对话。启动器不会读取小火箭订阅或控制其 VPN。

### B · 直接用独立 Xray

需要自行准备可信的 `/opt/homebrew/bin/xray` 或 `/usr/local/bin/xray`。先运行 `"$L" --configure standalone`，再将自己的 Xray JSON 配置放到 `~/Library/Application Support/CodexLocalLauncher/xray.json`，权限设为 600。需包含 `outbounds` 数组和标签为 `proxy` 的受支持出站。不要把这个文件发给别人。此模式不从小火箭提取节点，也不要求小火箭运行。

### C · v2rayN（默认）

确认应用目录内有 `v2rayN.app/Contents/MacOS/bin/xray/xray`，配置位于 `~/Library/Application Support/v2rayN/binConfigs/config.json`。如需切回默认方式，运行 `"$L" --configure v2rayn`。

### 验证与启动

~~~sh
"$L" --check
"$L" --test
~~~

第一条检查官方应用以及本机监听端口或配置结构。第二条验证 HTTPS 请求是否经过预期端口并返回 2xx 或 3xx。两项都不能代替实际对话验证。按 Command + Q 完全退出原应用，再双击启动器测试。卸载时移除启动器和模式文件，保留个人配置。

## 代理范围和隐私

- 使用 Xray 时只读取配置中标签为 `proxy` 的单个出站，协议名允许 vless、vmess、trojan、shadowsocks。具体可用性取决于本地内核和节点。自定义 DNS、分流、其他出站和 TUN 配置不会一并加载。
- 独立模式通过标准输入把节点参数交给本机 Xray 或 V2Ray。启动器不写出节点副本，不收集遥测。分享时请勿附带真实配置、订阅链接或个人日志。
- 启动器通过启动参数和环境变量指定代理。其他本机进程可以连接回环端口，但独立 Xray 会按上述规则决定是否转发。路径匹配不验证程序签名，也不等同于系统防火墙。应用可忽略代理，不能保证断网保护。
- 正常退出官方应用后，启动器会停止自己创建的 Xray。强制结束启动器可能留下进程。不要误关其他应用的 Xray。
- 如果系统原先启用了 VPN、TUN 或代理，其他程序仍受原设置影响。请遵守适用的网络规则和服务条款。

## 从源码构建

### Windows 开发

在源码目录运行 `.\build.cmd` 生成 x64 窗口程序，运行 `.\test.cmd` 执行离线配置、网卡选择及绑定冲突测试。使用系统 .NET Framework C# 编译器，无 NuGet 依赖。静默自检可用 `--test "v2rayN 所在目录"`，不写入目录偏好。退出码 0 表示通过，1 表示失败，2 表示实例冲突，3 表示取消，4 表示目录无效。

此预览版的两种启动模式已在一台 Windows x64 电脑上通过 HTTPS 自检（TUN 关闭）。自检只测试启动器自身。新版真实应用进程匹配和 TUN 切换仍需实机验证。尚未覆盖其他电脑的首次启动、登录及完整退出流程。发布的 EXE 未签名，可审核源码后自行编译。

### macOS 与打包

在 `macos` 目录运行 `go test .` 和 `go build -trimpath -o launcher .` 构建当前架构的程序。要生成完整发布包，请在 Windows 上先运行 `build.cmd`，确保 Go 和 Python 可用，再运行 `python package.py`。Go 许可见 [macos/GO-LICENSE](macos/GO-LICENSE)。

## 许可

独立社区项目，与 OpenAI、v2rayN 和 Xray 无官方关联。[MIT 许可](LICENSE)仅覆盖本项目代码。项目不附带官方桌面应用、v2rayN、Xray、账号或节点。
