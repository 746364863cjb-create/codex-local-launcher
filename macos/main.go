package main

import (
	"bytes"
	"encoding/json"
	"errors"
	"fmt"
	"net"
	"os"
	"os/exec"
	"os/signal"
	"path/filepath"
	"strings"
	"syscall"
	"time"
)

type paths struct{ app, core, config string }

func executable(p string) bool {
	f, e := os.Stat(p)
	return e == nil && f.Mode().IsRegular() && f.Mode().Perm()&0111 != 0
}
func locate() (paths, error) {
	home, err := os.UserHomeDir()
	if err != nil {
		return paths{}, errors.New("无法定位用户目录")
	}
	p := paths{config: filepath.Join(home, "Library/Application Support/v2rayN/binConfigs/config.json")}
	for _, root := range []string{"/Applications", filepath.Join(home, "Applications")} {
		for _, name := range []string{"Codex.app", "ChatGPT.app"} {
			base := filepath.Join(root, name, "Contents")
			if p.app != "" || !executable(filepath.Join(base, "Resources/codex")) {
				continue
			}
			b, e := exec.Command("/usr/libexec/PlistBuddy", "-c", "Print :CFBundleExecutable", filepath.Join(base, "Info.plist")).Output()
			file := strings.TrimSpace(string(b))
			if e == nil && (file == "Codex" || file == "ChatGPT") {
				candidate := filepath.Join(base, "MacOS", file)
				if executable(candidate) {
					p.app = candidate
				}
			}
		}
		x := filepath.Join(root, "v2rayN.app/Contents/MacOS/bin/xray/xray")
		if p.core == "" && executable(x) {
			p.core = x
		}
	}
	if p.app == "" {
		return p, errors.New("未找到带 Codex 组件的 Codex.app 或 ChatGPT.app")
	}
	return p, nil
}
func config(raw []byte, port int) ([]byte, error) {
	var src struct{ Outbounds []json.RawMessage }
	if json.Unmarshal(raw, &src) == nil {
		for _, node := range src.Outbounds {
			var meta struct{ Tag, Protocol string }
			if json.Unmarshal(node, &meta) != nil || meta.Tag != "proxy" {
				continue
			}
			switch meta.Protocol {
			case "vless", "vmess", "trojan", "shadowsocks":
				return json.Marshal(map[string]any{
					"log":       map[string]string{"loglevel": "none"},
					"inbounds":  []any{map[string]any{"listen": "127.0.0.1", "port": port, "protocol": "http", "settings": map[string]any{}}},
					"outbounds": []any{map[string]string{"tag": "deny", "protocol": "blackhole"}, node},
					"routing": map[string]any{"rules": []any{
						map[string]string{"type": "field", "network": "tcp", "port": "443", "outboundTag": "proxy"},
						map[string]string{"type": "field", "network": "tcp,udp", "outboundTag": "deny"},
					}},
				})
			}
			break
		}
	}
	return nil, errors.New("请先用 v2rayN 生成受支持的 Xray 单节点配置")
}
func proxy(c *exec.Cmd, url string) {
	for _, key := range []string{"HTTP_PROXY", "HTTPS_PROXY", "ALL_PROXY", "WSS_PROXY", "WS_PROXY", "NO_PROXY"} {
		v := url
		if key == "NO_PROXY" {
			v = "localhost,127.0.0.1,::1"
		}
		if c.Env == nil {
			c.Env = os.Environ()
		}
		c.Env = append(c.Env, key+"="+v, strings.ToLower(key)+"="+v)
	}
}
func run(mode string) error {
	home, err := os.UserHomeDir()
	if err != nil {
		return errors.New("无法定位用户目录")
	}
	dir := filepath.Join(home, "Library/Application Support/CodexLocalLauncher")
	settings := filepath.Join(dir, "mode")
	if mode == "--configure" {
		return saveMode(settings, os.Args[2:])
	}
	src, err := readMode(settings)
	if err != nil {
		return err
	}
	p, e := locate()
	if e != nil {
		return e
	}
	if mode == "" {
		for _, name := range []string{"Codex", "ChatGPT"} {
			if exec.Command("/usr/bin/pgrep", "-x", "-u", fmt.Sprint(os.Getuid()), name).Run() == nil {
				return errors.New("请先用 Command + Q 完全退出 Codex 和 ChatGPT")
			}
		}
	}
	sig := make(chan os.Signal, 1)
	signal.Notify(sig, os.Interrupt, syscall.SIGTERM, syscall.SIGHUP)
	defer signal.Stop(sig)
	if src.addr != "" {
		if mode == "--check" {
			return checkLocal(src.addr)
		}
		url := src.kind + "://" + src.addr
		if err := probe(url, src.addr, mode == "--test"); err != nil {
			return err
		}
		if mode == "--test" {
			return nil
		}
		return launch(p.app, url, nil, sig)
	}
	if src.kind == "standalone" {
		p.config = filepath.Join(dir, "xray.json")
		p.core = ""
		for _, x := range []string{"/opt/homebrew/bin/xray", "/usr/local/bin/xray"} {
			if executable(x) {
				p.core = x
				break
			}
		}
		if p.core == "" {
			return errors.New("独立模式需要已安装的 Xray，请检查 Homebrew 路径")
		}
		if st, err := os.Lstat(p.config); err != nil || !st.Mode().IsRegular() || st.Mode().Perm()&0077 != 0 {
			return errors.New("请在启动器配置目录提供仅本人可读写的 xray.json（权限 600）")
		}
	} else if p.core == "" {
		return errors.New("未找到 v2rayN 内置 Xray。若使用 Shadowrocket，请按 README 设置本机代理端口")
	}
	raw, e := os.ReadFile(p.config)
	if e != nil {
		return errors.New("无法读取当前模式的 Xray 配置")
	}
	if mode == "--check" {
		_, e = config(raw, 12345)
		return e
	}
	l, e := net.Listen("tcp4", "127.0.0.1:0")
	if e != nil {
		return errors.New("无法分配本机端口")
	}
	addr := l.Addr().String()
	port := l.Addr().(*net.TCPAddr).Port
	payload, e := config(raw, port)
	l.Close()
	if e != nil {
		return e
	}
	core := exec.Command(p.core, "run", "-format", "json", "-c", "stdin:")
	core.Dir = filepath.Dir(p.core)
	core.Stdin = bytes.NewReader(payload)
	failure := errors.New("独立 Xray 启动失败或提前退出")
	if core.Start() != nil {
		return failure
	}
	done := make(chan struct{})
	go func() { core.Wait(); close(done) }()
	defer func() { core.Process.Kill(); <-done }()
	for i := 0; ; i++ {
		select {
		case <-done:
			return failure
		case <-sig:
			return nil
		default:
		}
		if i >= 80 {
			return failure
		}
		conn, err := net.DialTimeout("tcp4", addr, 100*time.Millisecond)
		if err == nil {
			conn.Close()
			break
		}
		time.Sleep(100 * time.Millisecond)
	}
	select {
	case <-done:
		return failure
	case <-time.After(150 * time.Millisecond):
	}
	url := "http://" + addr
	if mode == "--test" {
		return probe(url, addr, true)
	}
	return launch(p.app, url, done, sig)
}
func launch(exe, url string, done <-chan struct{}, sig <-chan os.Signal) error {
	app := exec.Command(exe, "--proxy-server="+url)
	proxy(app, url)
	if app.Start() != nil {
		return errors.New("无法启动官方应用")
	}
	exit := make(chan error, 1)
	go func() { exit <- app.Wait() }()
	select {
	case <-done:
		return errors.New("独立 Xray 提前退出")
	case <-sig:
		return nil
	case err := <-exit:
		if err != nil {
			return errors.New("应用异常退出")
		}
		return nil
	}
}
func main() {
	mode := ""
	if len(os.Args) > 1 && !strings.HasPrefix(os.Args[1], "-psn_") {
		mode = os.Args[1]
		if mode != "--check" && mode != "--test" && mode != "--configure" {
			os.Exit(2)
		}
	}
	if err := run(mode); err != nil {
		fmt.Fprintln(os.Stderr, err)
		if mode == "" {
			exec.Command("/usr/bin/osascript", "-e", `display alert "Codex Local Launcher" message "`+err.Error()+`"`).Run()
		}
		os.Exit(1)
	}
	if mode != "" {
		fmt.Println(mode, "OK")
	}
}
