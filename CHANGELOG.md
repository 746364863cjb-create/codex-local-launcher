# 更新记录

## 主分支更新 · Windows 旧版 V2Ray 独立模式

- 新增 `--legacy-v2ray <目录>`。使用旧版 v2rayN 自带的 V2Ray 4.x 内核和已生成的节点配置，打开 Codex 前自动启动独立代理，正常退出后停止代理进程。
- 支持单个 VMess 或 Shadowsocks 节点。旧版模式使用临时回环端口并只允许 TCP 443，未提供 Xray 模式的进程限制。
- 已用 v2rayN 2.38 自带的 V2Ray 4.18.0 验证配置、启动代理并通过独立 TLS 检查访问 ChatGPT。桌面应用登录仍需实测。使用方式见 [Windows 旧版 v2rayN 独立模式](README.md#windows-旧版-v2rayn-独立模式)。

## 主分支更新 · Windows 本机代理兼容

### 新增

- Windows 启动器支持 `--local-proxy http <端口>` 和 `--local-proxy socks5 <端口>`，可接入已有的无认证本机代理。旧版 v2rayN 或其他客户端只要提供对应的回环端口，即可使用这一路径。
- 加上 `--test` 可单独通过指定端口执行 HTTPS 自检。启动应用前也会检查代理可达性。代理连接失败时停止启动。

### 兼容范围

- 复用模式只连接用户明确指定的 `127.0.0.1` 端口。代理客户端需要保持运行，并负责节点和代理访问范围。
- 独立 Xray 和 `--tun-compatible` 仍按原方式使用。`--tun-compatible` 只适用于独立 Xray 模式。
- 已发布的 v0.3.2 安装包不包含此功能。获取当前构建和设置方法请参阅 [Windows 复用本机代理](README.md#windows-复用本机代理)。

### 验证

- Windows 离线测试和编译、macOS 测试以及 GitHub Actions 打包均已通过。
- 本地模拟测试验证了 HTTP CONNECT 和 SOCKS5 握手，以及代理拒绝连接时的自检失败行为。真实客户端的登录和对话仍需实机验证。
