"""Split block-namespace bundle files (multiple `namespace X { ... }` blocks per file) into one file per Java class."""
import io, re, glob, os, sys

decl = re.compile(r'^\s*(public|internal)\s+(static\s+|sealed\s+|abstract\s+|partial\s+)*(class|interface|enum|record)\s+(\w+)')
MAP = {
    "Adempiere.Server.Webui.Apps": "org.adempiere.webui.apps",
    "Adempiere.Server.Webui.Apps.Form": "org.adempiere.webui.apps.form",
    "Adempiere.Server.Webui.Apps.Graph": "org.adempiere.webui.apps.graph",
    "Adempiere.Server.Webui.Apps.Wf": "org.adempiere.webui.apps.wf",
    "Adempiere.Server.Webui.Acct": "org.adempiere.webui.acct",
    "Adempiere.Server.Webui.Grid": "org.adempiere.webui.grid",
    "Adempiere.Server.Webui.Exceptions": "org.adempiere.webui.exception",
    "Adempiere.Server.Webui.Install": "org.adempiere.webui.install",
    "Adempiere.Server.Webui.Report": "org.adempiere.webui.report",
}
base = r"C:\Users\ghanshyam.AANJANEY\Documents\adempiere\csharp\src\ADempiere.Server\Webui"
files = glob.glob(os.path.join(base, "Apps", "AppsBase*.cs")) + glob.glob(os.path.join(base, "Acct", "AcctBase*.cs"))

def indent_of(line):
    return len(line) - len(line.lstrip())

for path in files:
    lines = io.open(path, encoding="utf-8-sig").read().split("\n")
    n = len(lines)
    # header = everything before first namespace line
    first_ns = next(i for i, l in enumerate(lines) if l.startswith("namespace "))
    header = [l for l in lines[:first_ns] if l.strip() != ""]
    if header:
        header.append("")
    i = first_ns
    out = []
    while i < n:
        l = lines[i]
        if not l.startswith("namespace "):
            i += 1
            continue
        oldns = l.strip()[len("namespace "):].rstrip(";").strip()
        if oldns not in MAP:
            print("UNKNOWN NS", oldns); i += 1; continue
        i += 1
        while i < n and lines[i].strip() in ("", "{"):
            i += 1
        while i < n:
            # skip blanks
            while i < n and lines[i].strip() == "":
                i += 1
            if i >= n:
                break
            if lines[i].strip() == "}" and indent_of(lines[i]) == 0:
                i += 1
                break
            start = i
            while i < n and (lines[i].strip().startswith("///") or lines[i].strip().startswith("[")):
                i += 1
            m = decl.match(lines[i])
            if not m:
                print("UNEXPECTED at", path, i + 1, lines[i][:80]); break
            clsind = indent_of(lines[i])
            name = m.group(4)
            j = i + 1
            while j < n and not (lines[j].strip() == "}" and indent_of(lines[j]) == clsind):
                j += 1
            block = lines[start:j+1]
            text = header + ["namespace " + MAP[oldns] + ";", ""] + block + [""]
            io.open(os.path.join(os.path.dirname(path), name + ".cs"), "w", encoding="utf-8").write("\n".join(text))
            out.append(name)
            i = j + 1
    os.remove(path)
    print(os.path.basename(path), "->", len(out), ":", ",".join(out))
