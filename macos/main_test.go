package main

import (
	"encoding/json"
	"os/exec"
	"strings"
	"testing"
)

func TestConfig(t *testing.T) {
	for _, p := range []string{"vless", "vmess", "trojan", "shadowsocks", "freedom"} {
		b, e := config([]byte(`{"inbounds":[{"protocol":"tun"}],"outbounds":[{"tag":"direct"},{"tag":"proxy","protocol":"`+p+`","settings":{"n":9007199254740993}}]}`), 34567)
		if p == "freedom" {
			if e == nil {
				t.Fatal(p)
			}
			continue
		}
		var got struct {
			Outbounds []struct{ Tag, Protocol string }
			Routing   struct {
				Rules []struct{ Port, Network, OutboundTag string }
			}
		}
		if json.Unmarshal(b, &got) != nil || len(got.Outbounds) != 2 || got.Outbounds[0].Protocol != "blackhole" || got.Outbounds[1].Tag != "proxy" || len(got.Routing.Rules) != 2 {
			t.Fatal("expected closed default")
		}
		rules := got.Routing.Rules
		if rules[0].Network != "tcp" || rules[0].Port != "443" || rules[0].OutboundTag != "proxy" || rules[1].OutboundTag != "deny" {
			t.Fatal("port restriction")
		}
		s := string(b)
		if e != nil || !json.Valid(b) || strings.Contains(s, "tun") || strings.Contains(s, "direct") || !strings.Contains(s, "127.0.0.1") || !strings.Contains(s, "34567") || !strings.Contains(s, "9007199254740993") {
			t.Fatal(p)
		}
	}
	for _, s := range []string{"{}", "not json"} {
		if _, e := config([]byte(s), 1234); e == nil {
			t.Fatal("invalid config")
		}
	}
}
func TestEnvironment(t *testing.T) {
	c := exec.Command("unused")
	proxy(c, "http://127.0.0.1:34567")
	if !strings.Contains(strings.ToLower(strings.Join(c.Environ(), "\n")), "https_proxy=http://127.0.0.1:34567") {
		t.Fatal("proxy")
	}
}
