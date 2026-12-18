---
name: install-codex-local-launcher
description: 用户明确要求在 Windows x64 或 macOS 安装、检查或卸载 Codex Local Launcher 独立代理启动器时使用。支持 v2rayN，Mac 也可复用 Shadowrocket 等客户端的本机 HTTP 或 SOCKS5 代理，或使用独立 Xray。不用于更改全局代理、代购订阅或一般联网排错。
---

以本文件所在目录为根，使用 assets 里的本地程序。未收到安装请求时仅检查。若用户只要求安装 Skill 本身，勿启动或安装应用。无需把 Skill 永久注册到 Codex。

## 安装前

1. 确认用户使用本地桌面环境，识别 OS 和架构。若在 WSL、SSH 或云沙箱，先确定能访问用户的真实桌面。仅支持 Windows x64 和 macOS arm64/x86_64。
2. 首先确认下载来源。只使用 746364863cjb-create/codex-local-launcher 仓库 v0.3.2 的完整 Skill 压缩包。获取 https://api.github.com/repos/746364863cjb-create/codex-local-launcher/releases/tags/v0.3.2 中 CodexLocalLauncher-v0.3.2-skill.zip 的 digest，与本地原始 ZIP 的 SHA-256 比对。缺少原包时从该固定官方仓库下载到新的临时目录并校验。只从已校验的原包新解压的目录中安装，拒绝越界路径、链接和重复文件。若不能联网核对，停止自动安装并说明原因。不要把本机文件上传到任何校验服务。
3. 检查 assets/SHA256SUMS.txt 中当前平台文件的 SHA-256（Windows 用 Get-FileHash，Mac 用 shasum -a 256）。不匹配或缺失就停止。包内校验只检查一致性，若来源不可信，先说明风险。遇系统安全拦截时保留保护设置，报告原因。
4. 只检查本地文件是否存在，不输出配置、订阅、账号或节点。安装范围限当前用户。不要关闭当前会话、修改系统代理/TUN、下载内核或替换原快捷方式。对已有同名目标，哈希一致则复用，有差异先征得更新同意。拒绝向符号链接或目录联接指向的未知位置写入。

## Windows x64

发布包 v0.3.2 走下面的独立 Xray 安装流程。若用户已有旧版 v2rayN 或其他客户端提供本机 HTTP CONNECT/SOCKS5 端口，并明确要求使用当前源码版，按仓库 README 的「Windows 复用本机代理」构建并使用 `--local-proxy`。只使用用户确认的协议和端口。此方式无需旧版客户端的配置文件或新内核。

提醒用户本版使用 Xray 进程路由（测试过的版本为 26.6.1）。核对内核来自可信的 v2rayN 目录，不从 PATH 搜索替代程序。自检仅放行启动器自身，不能证明 ChatGPT、Dot 或继承代理变量的其他工具能正常访问。不要为了修复连接而自动放宽进程规则。

- 用 Get-AppxPackage -Name OpenAI.Codex 确认 app 目录下有 ChatGPT.exe 或 Codex.exe。通过已有进程、开始菜单快捷方式、用户提供的路径定位可信的 v2rayN.exe。其同目录应有 bin/xray/xray.exe 和 binConfigs/config.json。未找到或存在多个候选时请用户指定安装目录，无需发配置文件。
- 将 assets/windows/CodexLocalLauncher.exe 复制到 %LOCALAPPDATA%/Programs/CodexLocalLauncher/。复核哈希。用 Start-Process -Wait -PassThru 运行目标程序，参数为 --test 和加双引号的 v2rayN 目录。仅在用户要求测试或安装并验证时执行联网测试。此操作会经临时 Xray 向 https://chatgpt.com/ 发送无登录请求。退出码 0 为通过，1 为自检失败，2 为实例冲突，4 为目录无效。
- 将已确认的 v2rayN 目录绝对路径以 UTF-8 纯文本保存到 %LOCALAPPDATA%/CodexLocalLauncher/folder.txt，若原值不同先询问。用 WScript.Shell 在用户真实 Desktop 目录创建 Codex Local Launcher.lnk，目标为安装后的 EXE，不带参数。复读确认。不要覆盖其他快捷方式。

### Windows 可选 TUN 兼容模式（v0.3.2）

- 仅在用户明确选择兼容模式时启用。若用户说明开启 v2rayN TUN 后 Dot 断连，可说明此模式让独立 Xray 提前绑定物理网卡，可能绕开已有 VPN 路由。需要使用 VPN 路由时保持普通模式。不要替用户切换 TUN。
- 有升级授权时先核对现有启动器路径和哈希。若正在使用或需要保留旧版，可将新程序放到上述安装目录的 v0.3.2 子目录，不关闭当前会话。复核哈希。已有快捷方式指向旧版时说明区别。
- 保留普通入口。兼容模式另建 Codex Local Launcher (TUN).lnk，TargetPath 为新版 EXE，Arguments 为 `--tun-compatible`。复读验证，遇同名不同目标先确认。若要求联网自检，参数用 `--test "v2rayN 所在目录" --tun-compatible`，记录测试时 TUN 是否启用。不要将普通模式结果当作兼容模式结果。
- 若无有效物理 IPv4 默认网关或节点已有不同网卡绑定，报告无法启用，不自行修改路由或节点。提示完全退出官方应用后从兼容入口重新打开，再验证 Dot。更换物理网络后需要重启。

## macOS

说明独立 Xray 仅允许目标 TCP 443，不提供进程级限制。复用外部端口不改变原有客户端设置。

确认 /Applications 或 ~/Applications 中有 Codex.app 或 ChatGPT.app，包含 Contents/Resources/codex 和 Info.plist 指定的主程序。按用户需求选择以下一种方式。不要因为没有 v2rayN 就判定 Mac 无法安装。

- **Shadowrocket / 已有本地端口**。只复用已经提供的无认证本地 HTTP CONNECT 或 SOCKS5 服务。此模式无需 v2rayN，不能自动开关小火箭。先确认用户希望复用已有连接，说明已开的 VPN 可能影响全机。根据用户明确提供的本机端口或客户端可见设置，核对监听进程，例如对已知端口运行 `lsof -nP -iTCP:1082 -sTCP:LISTEN`。1082 只是例子。不要扫描端口，不能仅凭端口号猜测服务或协议。无法确认时只询问客户端的本地代理类型、端口。若为混合端口优先 HTTP。SOCKS5 为实验支持。节点协议与本机监听协议不同，复用端口时无需知道远端节点类型。
- **独立 Xray**。若要求不启动 Shadowrocket、随 Codex 自动启停且不改变全机路由，检查 /opt/homebrew/bin/xray 或 /usr/local/bin/xray，以及 ~/Library/Application Support/CodexLocalLauncher/xray.json（仅本人可读写的普通文件，含 Xray outbounds 数组和 tag 为 proxy 的单个受支持出站）。只检查路径、权限并用 --check 验证。缺少依赖时说明缺项，不读取 Shadowrocket 私有数据，不索取链接或代填凭据，不自动安装内核。不可自动切换成 VPN。
- **v2rayN**。原有默认方式。检查 v2rayN.app/Contents/MacOS/bin/xray/xray 和 ~/Library/Application Support/v2rayN/binConfigs/config.json。多种方式都可用但用户未指定时先确认偏好。

用 ditto 将 "assets/macos/Codex Local Launcher.app" 复制到 "$HOME/Applications/Codex Local Launcher.app"。保留系统安全属性。确认 Contents/MacOS/launcher 可执行，复核程序与 Info.plist 哈希。已有版本先比对，更新获准后把旧应用完整备份到无冲突的位置，勿合并覆盖。未公证导致拦截时停止，勿移除隔离标记、关闭 Gatekeeper 或擅自签名。

以引号包裹完整的 Contents/MacOS/launcher 路径。按选定方式执行一次 `--configure http PORT`、`--configure socks5 PORT`、`--configure standalone` 或 `--configure v2rayn`。PORT 替换为已核实的数字。配置保存在 ~/Library/Application Support/CodexLocalLauncher/mode。若已有不同设置，先确认允许切换。用 `--check` 验证配置或端口监听，仅在要求连接验证时用 `--test` 经代理访问 https://chatgpt.com/。两项分别报告，退出码 0 为通过。自检失败保留错误，不自动改用其他服务。不要操作系统 VPN 或调用 Shadowrocket 连接和断开指令。

## 交付与卸载

告诉用户安装位置、检查结果和未验证项。不要用自检结果替代真实应用联网验证。提醒当前应用完全退出后从新入口启动。正常退出只释放启动器创建的 Xray。复用已有端口时需要客户端持续提供服务，启动前会发一次无登录 HTTPS 请求。其他进程可主动使用回环端口，子进程可继承代理变量。已有 VPN 和 TUN 仍可能影响其他程序。

仅在明确要求卸载时处理。核对安装位置、程序哈希和快捷方式目标，移除本工具安装的文件及已确认属于它的路径偏好，保留用户的 xray.json、其他内容、官方应用、v2rayN、节点和订阅。
