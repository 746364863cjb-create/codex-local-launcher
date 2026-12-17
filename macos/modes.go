package main

import (
	"errors"
	"fmt"
	"net"
	"os"
	"os/exec"
	"path/filepath"
	"strconv"
	"strings"
	"time"
)

type source struct{ kind, addr string }

func parseMode(fields []string) (source, error) {
	if len(fields) == 1 && (fields[0] == "standalone" || fields[0] == "v2rayn") {
		return source{kind: fields[0]}, nil
	}
	if len(fields) == 2 && (fields[0] == "http" || fields[0] == "socks5") {
		port, e := strconv.Atoi(fields[1])
		if e == nil && port >= 1 && port <= 65535 && strconv.Itoa(port) == fields[1] {
			return source{fields[0], "127.0.0.1:" + fields[1]}, nil
		}
	}
	return source{}, errors.New("用法：--configure http 端口 | socks5 端口 | standalone | v2rayn")
}
func readMode(path string) (source, error) {
	b, err := os.ReadFile(path)
	if os.IsNotExist(err) {
		return source{kind: "v2rayn"}, nil
	}
	if err != nil {
		return source{}, errors.New("无法读取启动模式")
	}
	return parseMode(strings.Fields(string(b)))
}
func saveMode(path string, fields []string) error {
	if _, e := parseMode(fields); e != nil {
		return e
	}
	dir := filepath.Dir(path)
	if e := os.MkdirAll(dir, 0700); e != nil {
		return e
	}
	st, e := os.Lstat(dir)
	if e != nil || !st.IsDir() {
		return errors.New("无效的配置目录")
	}
	f, e := os.CreateTemp(dir, "mode-")
	if e != nil {
		return e
	}
	defer os.Remove(f.Name())
	_, e = fmt.Fprintln(f, strings.Join(fields, " "))
	closeErr := f.Close()
	if e != nil {
		return e
	}
	if closeErr != nil {
		return closeErr
	}
	return os.Rename(f.Name(), path)
}
func checkLocal(addr string) error {
	c, e := net.DialTimeout("tcp4", addr, 2*time.Second)
	if e != nil {
		return errors.New("本机代理端口未开放，请检查代理客户端和端口。启动器不会自动打开 VPN")
	}
	c.Close()
	return nil
}
func accepted(out string, addr string, strict bool) bool {
	code, endpoint, ok := strings.Cut(out, " ")
	if !ok || endpoint != addr || len(code) != 3 {
		return false
	}
	n, e := strconv.Atoi(code)
	return e == nil && n >= 200 && (n < 400 || (!strict && n < 500))
}

// A 4xx after verified TLS can come from the website before login.
// Never follow redirects, ignore curlrc, and require the expected loopback peer.
func probe(url, addr string, strict bool) error {
	if e := checkLocal(addr); e != nil {
		return e
	}
	curlURL := strings.Replace(url, "socks5://", "socks5h://", 1)
	c := exec.Command("/usr/bin/curl", "-q", "-s", "--head", "--http1.1", "--proxy", curlURL, "--noproxy", "", "--max-time", "15", "-o", "/dev/null", "-w", "%{http_code} %{remote_ip}:%{remote_port}", "https://chatgpt.com/")
	out, e := c.Output()
	if e != nil || !accepted(string(out), addr, strict) {
		return errors.New("HTTPS 检查失败。请核对本地代理协议、端口和节点。未改动系统代理或 VPN")
	}
	return nil
}
