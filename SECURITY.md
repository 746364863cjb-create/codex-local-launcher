# 安全说明

## 安装前

从 [项目发布页](https://github.com/746364863cjb-create/codex-local-launcher/releases) 下载。先在 GitHub 上核对仓库名、版本和单个 ZIP 的 SHA-256，再解压。压缩包里的校验清单只能检查文件一致性。安装 Skill 也是代码，先核对原包，再将它交给本机助手。

Windows PowerShell 可使用 `Get-FileHash .\CodexLocalLauncher-v0.3.2-skill.zip -Algorithm SHA256`。macOS 可使用 `shasum -a 256 CodexLocalLauncher-v0.3.2-skill.zip`。

对于带 GitHub 构建证明的版本，可以在已登录的 GitHub CLI 中验证文件来源。

~~~sh
gh attestation verify CodexLocalLauncher-v0.3.2-skill.zip --repo 746364863cjb-create/codex-local-launcher
~~~

构建证明只说明构建来源。Windows 文件未进行 Authenticode 签名，macOS 未经 Apple 公证。不要关闭系统防护或移除隔离属性。仅使用可信的 v2rayN 和 Xray。普通用户权限即可运行启动器。

## 代理的适用范围

Windows 旧版 V2Ray 的可选商店激活模式会在 Codex 主目录新建临时 `.env`。文件只包含回环代理环境变量、免代理地址和标记。运行期间其他使用同一主目录的 Codex 进程也可能读取它。已有文件会阻止此模式启动。退出清理和异常恢复方法见 [README](README.md#windows-旧版-v2rayn-独立模式)。

Windows 的独立 Xray 默认拒绝未匹配进程的请求。正常运行允许官方桌面应用、随包的 resources/codex.exe 和本地 OpenAI/Codex/bin 版本目录中的 codex.exe。自检改为只允许启动器。路径限制不会验证发布者身份，也不区分从同一路径打开的多个进程。安装目录和运行时目录应仅允许受信任用户写入。需要支持 process 规则的 Xray。TUN 兼容模式仅主动选择时启用，可能绕开其他 VPN 路由。

Windows 旧版 V2Ray 模式和 macOS 独立 Xray 只允许 TCP 443 目标，不校验本机请求进程。复用其他客户端端口时沿用客户端的规则。回环端口不使用口令，不建议在不可信的多人共享电脑上运行。请完全退出应用后再离开设备。启动器异常退出可能留下独立代理进程。

启动器不要求上传账号、订阅或配置。节点信息仅经本机标准输入传给独立 Xray 或 V2Ray。Mac 独立模式的 xray.json 由用户保管。代理运营者仍可观察部分网络元数据。自检会访问 chatgpt.com，不发送登录信息。

## 私下报告

请使用 [GitHub 私下安全报告](https://github.com/746364863cjb-create/codex-local-launcher/security/advisories/new)，提供版本、操作系统、使用模式及脱敏现象。请勿公开真实节点、订阅链接、凭据、完整日志或个人配置。优先维护最新预览版。修复会以新版本发布。
