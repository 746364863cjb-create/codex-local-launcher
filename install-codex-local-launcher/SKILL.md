---
name: install-codex-local-launcher
description: 用户明确要求在 Windows x64 或 macOS 安装、检查或卸载 Codex Local Launcher 独立代理启动器时使用。只使用本机已有的 v2rayN 和 Xray。不用于更改全局代理、代购订阅或一般联网排错。
---

以本文件所在目录为根，使用 assets 里的本地程序。未收到安装请求时仅检查。若用户只要求安装 Skill 本身，勿启动或安装应用。无需把 Skill 永久注册到 Codex。

## 安装前

1. 确认用户使用本地桌面环境，识别 OS 和架构。若在 WSL、SSH 或云沙箱，先确定能访问用户的真实桌面。仅支持 Windows x64 和 macOS arm64/x86_64。
2. 检查 assets/SHA256SUMS.txt 中当前平台文件的 SHA-256（Windows 用 Get-FileHash，Mac 用 shasum -a 256）。不匹配或缺失就停止。包内校验只检查一致性，若来源不可信，先说明风险。遇系统安全拦截时保留保护设置，报告原因。
3. 只检查本地文件是否存在，不输出配置、订阅、账号或节点。安装范围限当前用户。不要关闭当前会话、修改系统代理/TUN、下载内核或替换原快捷方式。对已有同名目标，哈希一致则复用，有差异先征得更新同意。拒绝向符号链接或目录联接指向的未知位置写入。

## Windows x64

- 用 Get-AppxPackage -Name OpenAI.Codex 确认 app 目录下有 ChatGPT.exe 或 Codex.exe。通过已有进程、开始菜单快捷方式、用户提供的路径定位可信的 v2rayN.exe。其同目录应有 bin/xray/xray.exe 和 binConfigs/config.json。未找到或存在多个候选时请用户指定安装目录，无需发配置文件。
- 将 assets/windows/CodexLocalLauncher.exe 复制到 %LOCALAPPDATA%/Programs/CodexLocalLauncher/。复核哈希。用 Start-Process -Wait -PassThru 运行目标程序，参数为 --test 和加双引号的 v2rayN 目录。仅在用户要求测试或安装并验证时执行联网测试。此操作会经临时 Xray 向 https://chatgpt.com/ 发送无登录请求。退出码 0 为通过，1 为自检失败，2 为实例冲突，4 为目录无效。
- 将已确认的 v2rayN 目录绝对路径以 UTF-8 纯文本保存到 %LOCALAPPDATA%/CodexLocalLauncher/folder.txt，若原值不同先询问。用 WScript.Shell 在用户真实 Desktop 目录创建 Codex Local Launcher.lnk，目标为安装后的 EXE，不带参数。复读确认。不要覆盖其他快捷方式。

## macOS

- 检查 /Applications 或 ~/Applications 下的 Codex.app 或 ChatGPT.app（含 Contents/Resources/codex）和 v2rayN.app/Contents/MacOS/bin/xray/xray，以及 ~/Library/Application Support/v2rayN/binConfigs/config.json。缺失时指出具体依赖。
- 用 ditto 将 "assets/macos/Codex Local Launcher.app" 复制到 "~/Applications/Codex Local Launcher.app"（用 $HOME 展开）。保留系统安全属性。确认 Contents/MacOS/launcher 可执行，复核程序与 Info.plist 哈希。已安装则对这两个文件逐个比对，勿合并覆盖旧包。
- 从终端以引号包裹的完整路径运行包内 Contents/MacOS/launcher --check，检查路径和单节点配置。仅在需要验证连接时运行 --test，联网行为与 Windows 相同。退出码 0 为通过。未经 Apple 公证，系统可能拦截。勿移除隔离标记、关闭 Gatekeeper 或擅自重新签名。

## 交付与卸载

告诉用户安装位置、检查结果和未验证项。不要用自检结果替代真实应用联网验证。提醒当前应用完全退出后从新入口启动。正常关闭主应用才会释放独立 Xray。其他进程可主动使用回环端口，子进程可继承代理变量。已有 VPN 和 TUN 仍可能影响其他程序。

仅在明确要求卸载时处理。核对安装位置、程序哈希和快捷方式目标，移除本工具安装的文件及已确认属于它的路径偏好，保留其他内容、官方应用、v2rayN、节点和订阅。
