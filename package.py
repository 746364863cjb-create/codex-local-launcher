"""Run build.cmd on Windows first, then python package.py with Go on PATH.
Or pass a folder containing launcher-arm64 and launcher-amd64 built from macos/.
"""
import hashlib, os, plistlib, struct, subprocess, sys, tempfile, zipfile
from pathlib import Path

root = Path(__file__).resolve().parent
os.chdir(root)
name = "install-codex-local-launcher"
base = "CodexLocalLauncher-v0.3.2-"
out = root / "dist" / "v0.3.2"
out.mkdir(parents=True,exist_ok=True)
app = "Codex Local Launcher.app/Contents/"
exe = "windows/CodexLocalLauncher.exe"
def digest(b):
    return hashlib.sha256(b).hexdigest()

def universal(folder):
    result = bytearray(struct.pack(">II",0xcafebabe,2) + bytes(40))
    for i, (cpu,arch) in enumerate([(0x1000007,"amd64"),(0x100000c,"arm64")]):
        path = folder / ("launcher-"+arch)
        if len(sys.argv)==1:
            subprocess.run(["go","build","-trimpath","-buildvcs=false","-ldflags=-s -w","-o",str(path),"."],
                cwd="macos",env=dict(os.environ,GOOS="darwin",GOARCH=arch,CGO_ENABLED="0"),check=True)
        b=path.read_bytes()
        magic,c,sub,kind=struct.unpack_from("<4I",b)
        assert (magic,c,kind)==(0xfeedfacf,cpu,2)
        result += bytes(-len(result)%16384)
        struct.pack_into(">5I",result,8+i*20,cpu,sub,len(result),len(b),14)
        result += b
    return bytes(result)

def read(files):
    return {f:Path(f).read_bytes() for f in files}
def archive(kind,files,prefix=""):
    dest=out/(base+kind+".zip")
    with zipfile.ZipFile(dest,"w") as z:
        for k,v in files.items():
            entry=zipfile.ZipInfo(prefix+k,(2026,12,17,0,0,0))
            entry.create_system=3
            entry.external_attr=(0o100755 if k.endswith("/MacOS/launcher") else 0o100644)<<16
            z.writestr(entry,v,compress_type=zipfile.ZIP_DEFLATED)
    with zipfile.ZipFile(dest) as z:
        assert z.testzip() is None
        for k,v in files.items():
            assert z.read(prefix+k)==v
    return digest(dest.read_bytes())+"  "+dest.name

with tempfile.TemporaryDirectory() as temp:
    fat=universal(Path(sys.argv[1]).resolve() if len(sys.argv)>1 else Path(temp))
info=plistlib.dumps(dict(CFBundleExecutable="launcher",CFBundleIdentifier="community.codex-local-launcher",
    CFBundleName="Codex Local Launcher",CFBundlePackageType="APPL",CFBundleVersion="5",
    CFBundleShortVersionString="0.3.2",LSUIElement=True,NSHighResolutionCapable=True))
mac={app+"Info.plist":info,app+"MacOS/launcher":fat}
windows=Path("bin/CodexLocalLauncher.exe").read_bytes()
common=read(["README.md","CHANGELOG.md","LICENSE","SECURITY.md"])
license_go=Path("macos/GO-LICENSE").read_bytes()
assets={"macos/"+k:v for k,v in mac.items()}
assets[exe]=windows
assets["SHA256SUMS.txt"]=("".join(digest(v)+"  "+k+"\n" for k,v in assets.items())).encode()
meta=read([name+"/SKILL.md",name+"/agents/openai.yaml"])
skill={k[len(name)+1:]:v for k,v in meta.items()}
skill.update({"assets/"+k:v for k,v in assets.items()})
skill["assets/SECURITY.md"]=common["SECURITY.md"]
skill["assets/LICENSE"]=common["LICENSE"]
skill["assets/GO-LICENSE"]=license_go
src=read(["Launcher.cs","Tests.cs","build.cmd","test.cmd",".gitignore","package.py",".github/workflows/build.yml",
          "macos/main.go","macos/main_test.go","macos/modes.go","macos/modes_test.go","macos/go.mod","macos/GO-LICENSE"])
sums=[archive("skill",skill,name+"/"),archive("macOS-universal",{**common,**mac,"GO-LICENSE":license_go}),
      archive("win-x64",{**common,"CodexLocalLauncher.exe":windows}),
      archive("source",{**common,**meta,**src},"codex-local-launcher/")]
(out/"SHA256SUMS.txt").write_text("\n".join(sums)+"\n",encoding="ascii")
print("\n".join(sums))
