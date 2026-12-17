package main

import (
	"net"
	"path/filepath"
	"strings"
	"testing"
)

func TestModes(t *testing.T) {
	path := filepath.Join(t.TempDir(), "settings", "mode")
	s, e := readMode(path)
	if e != nil || s.kind != "v2rayn" {
		t.Fatal("default")
	}
	for _, v := range []string{"http 1082", "socks5 65535", "standalone", "v2rayn"} {
		fields := strings.Fields(v)
		if err := saveMode(path, fields); err != nil {
			t.Fatal(err)
		}
		got, e := readMode(path)
		if e != nil || got.kind != fields[0] || len(fields) == 2 && got.addr != "127.0.0.1:"+fields[1] {
			t.Fatal(v)
		}
	}
	for _, v := range []string{"", "http 0", "http 65536", "socks5 localhost:80", "http 1.2.3.4:80", "socks5 -1", "http +80", "test 1082", "http 80 extra", "http 080"} {
		if saveMode(path, strings.Fields(v)) == nil {
			t.Fatal("accepted", v)
		}
	}
}
func TestLoopback(t *testing.T) {
	l, e := net.Listen("tcp4", "127.0.0.1:0")
	if e != nil {
		t.Fatal(e)
	}
	addr := l.Addr().String()
	if checkLocal(addr) != nil {
		t.Fatal("local")
	}
	l.Close()
	if checkLocal(addr) == nil {
		t.Fatal("closed port")
	}
	if !accepted("200 "+addr, addr, true) || !accepted("403 "+addr, addr, false) || accepted("403 "+addr, addr, true) || accepted("200 127.0.0.1:0", addr, false) || accepted("000 "+addr, addr, false) {
		t.Fatal("probe")
	}
}
