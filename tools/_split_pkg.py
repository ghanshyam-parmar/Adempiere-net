"""Split file-scoped-namespace C# bundle files into one file per top-level Java class."""
import io, re, glob, os, sys

decl = re.compile(r'^(public|internal)\s+(static\s+|sealed\s+|abstract\s+|partial\s+)*(class|interface|enum|record)\s+(\w+)')
pkgdir = sys.argv[1]
newns = sys.argv[2]
cwd = r"C:\Users\ghanshyam.AANJANEY\Documents\adempiere\csharp\src\ADempiere.Server\Webui" + "\\" + pkgdir
os.chdir(cwd)

for path in glob.glob("*.cs"):
    lines = io.open(path, encoding="utf-8-sig").read().split("\n")
    nss = [i for i, l in enumerate(lines) if l.startswith("namespace ")]
    if not nss:
        continue
    ns_i = nss[0]
    if not lines[ns_i].rstrip().endswith(";"):
        print("SKIP block-namespace file", path)
        continue
    starts = [i - (ns_i + 1) for i, l in enumerate(lines) if i > ns_i and decl.match(l)]
    if len(starts) < 2:
        # single class: only namespace + maybe rename file
        nm = decl.match(lines[starts[0] + ns_i + 1]).group(4) if starts else None
        text = lines[:ns_i] + ["namespace " + newns + ";"] + lines[ns_i+1:]
        if nm and nm + ".cs" != path:
            io.open(nm + ".cs", "w", encoding="utf-8").write("\n".join(text))
            os.remove(path)
            print("renamed", path, "->", nm + ".cs")
        else:
            io.open(path, "w", encoding="utf-8").write("\n".join(text))
        continue
    header = lines[:ns_i] + ["namespace " + newns + ";"]
    body = lines[ns_i+1:]
    out = []
    for k, s in enumerate(starts):
        e = s
        while e < len(body) and not re.match(r'^\}\s*$', body[e]):
            e += 1
        bs = s
        while bs > 0 and (body[bs-1].startswith("///") or body[bs-1].startswith("[")):
            bs -= 1
        nxt = starts[k+1] if k+1 < len(starts) else len(body)
        nb = nxt
        while nb > e+1 and (body[nb-1].startswith("///") or body[nb-1].startswith("[")):
            nb -= 1
        name = decl.match(body[s]).group(4)
        text = body[bs:nb]
        while text and text[-1].strip() == "":
            text.pop()
        out.append((name, header + [""] + text + [""]))
    for name, content in out:
        io.open(name + ".cs", "w", encoding="utf-8").write("\n".join(content))
    os.remove(path)
    print(path, "->", len(out), "files:", ",".join(n for n, _ in out))

