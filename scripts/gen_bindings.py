#!/usr/bin/env python3
"""
Native2WebForms binding generator.

Reads WebView2.idl (shipped inside the Microsoft.Web.WebView2 NuGet package) and emits
[GeneratedComInterface] / [GeneratedComClass] C# so GUIDs and vtable order are exact.

usage: gen_bindings.py <WebView2.idl> <output-dir> [--all] [--list]

  default : generate the curated root set (see ROOT_PATTERNS) plus everything it references
  --all   : generate every interface in the IDL
  --list  : only print what would be generated, write nothing
"""
import os
import re
import sys

CORE_NS = "Microsoft.Web.WebView2.Core"
INTEROP_NS = "Native2WebForms.Interop"

# Interfaces matching any of these are generation roots; everything they reference is pulled in too.
ROOT_PATTERNS = [
    r"^ICoreWebView2$", r"^ICoreWebView2_\d+$",
    r"^ICoreWebView2Environment\d*$",
    r"^ICoreWebView2EnvironmentOptions\d*$",
    r"^ICoreWebView2Controller\d*$",
    r"^ICoreWebView2Settings\d*$",
    r"^ICoreWebView2Deferral$",
    r"^ICoreWebView2Cookie(Manager)?$",
    r"^ICoreWebView2HttpRequestHeaders$", r"^ICoreWebView2HttpResponseHeaders$",
    r"^ICoreWebView2WebResourceRequest$", r"^ICoreWebView2WebResourceResponse(View)?$",
    r"^ICoreWebView2WindowFeatures$",
    r"^ICoreWebView2ContextMenu\w*$",
    r"^ICoreWebView2DevToolsProtocolEventReceiver$",
    r"^ICoreWebView2.*EventHandler$",
    r"^ICoreWebView2.*CompletedHandler$",
]

KEYWORDS = {
    "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked", "class", "const",
    "continue", "decimal", "default", "delegate", "do", "double", "else", "enum", "event", "explicit",
    "extern", "false", "finally", "fixed", "float", "for", "foreach", "goto", "if", "implicit", "in", "int",
    "interface", "internal", "is", "lock", "long", "namespace", "new", "null", "object", "operator", "out",
    "override", "params", "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed",
    "short", "sizeof", "stackalloc", "static", "string", "struct", "switch", "this", "throw", "true", "try",
    "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort", "using", "virtual", "void", "volatile", "while",
}

PRIMS = {
    "INT32": "int", "int": "int", "INT": "int", "UINT32": "uint", "UINT": "uint", "DWORD": "uint", "unsigned": "uint",
    "INT64": "long", "UINT64": "ulong", "double": "double", "float": "float", "BYTE": "byte", "UINT8": "byte",
    "short": "short", "UINT16": "ushort", "HRESULT": "int", "COLORREF": "uint", "ULONG": "uint", "LONG": "int",
}
POINTERISH = {"HWND", "HANDLE", "HMODULE", "HINSTANCE", "HDC", "HCURSOR", "HICON", "HBITMAP", "LPARAM", "WPARAM",
              "LRESULT", "IUnknown", "IDispatch", "IDataObject", "VARIANT", "void"}
WIN32_STRUCTS = {"RECT": "RECT", "POINT": "POINT", "SIZE": "SIZE"}


def pascal(name):
    parts = [p for p in name.split("_") if p]
    out = "".join(p[:1].upper() + p[1:].lower() for p in parts)
    if out and out[0].isdigit():
        out = "_" + out
    return out


def cs_ident(name):
    return "@" + name if name in KEYWORDS else name


def strip_comments(text):
    text = re.sub(r'cpp_quote\s*\(\s*"(?:[^"\\]|\\.)*"\s*\)', "", text)
    text = re.sub(r"/\*.*?\*/", "", text, flags=re.S)
    text = re.sub(r"//[^\n]*", "", text)
    return text


def match_brace(text, open_idx):
    depth = 0
    for i in range(open_idx, len(text)):
        c = text[i]
        if c == "{":
            depth += 1
        elif c == "}":
            depth -= 1
            if depth == 0:
                return i
    raise ValueError("unbalanced braces")


def split_top(s, sep=","):
    parts, depth, cur = [], 0, []
    for ch in s:
        if ch in "[(":
            depth += 1
        elif ch in "])":
            depth -= 1
        if ch == sep and depth == 0:
            parts.append("".join(cur))
            cur = []
        else:
            cur.append(ch)
    tail = "".join(cur).strip()
    if tail:
        parts.append(tail)
    return [p.strip() for p in parts if p.strip()]


class Enum:
    def __init__(self, idl_name, members):
        self.idl_name = idl_name
        self.members = members  # [(idlName, value, hadExplicit)]
        self.cs_name = "CoreWebView2" + pascal(idl_name[len("COREWEBVIEW2_"):]) if idl_name.startswith("COREWEBVIEW2_") else pascal(idl_name)


class Struct:
    def __init__(self, idl_name, fields):
        self.idl_name = idl_name
        self.fields = fields  # [(typeName, name)]
        self.cs_name = "CoreWebView2" + pascal(idl_name[len("COREWEBVIEW2_"):]) if idl_name.startswith("COREWEBVIEW2_") else pascal(idl_name)


class Param:
    def __init__(self, attrs, base, ptrs, name):
        self.attrs = attrs
        self.base = base
        self.ptrs = ptrs
        self.name = name
        self.is_out = "out" in attrs
        self.is_in_out = "in" in attrs and "out" in attrs
        self.is_retval = "retval" in attrs


class Method:
    def __init__(self, name, kind, params):
        self.idl_name = name
        self.kind = kind
        self.params = params
        self.cs_name = {"propget": "get_", "propput": "put_", "propputref": "putref_"}.get(kind, "") + name


class Interface:
    def __init__(self, name, base, guid, methods):
        self.name = name
        self.base = base
        self.guid = guid
        self.methods = methods

    @property
    def is_handler(self):
        return self.name.endswith("Handler") and len(self.methods) == 1 and self.methods[0].idl_name == "Invoke"


def parse_enums(text):
    enums = {}
    for m in re.finditer(r"typedef\s+(?:\[[^\]]*\]\s*)?enum\s+(\w+)\s*\{(.*?)\}\s*(\w+)\s*;", text, flags=re.S):
        idl_name = m.group(3)
        members, nxt, known = [], 0, {}
        for raw in split_top(m.group(2)):
            if "=" in raw:
                n, expr = [x.strip() for x in raw.split("=", 1)]
                e = expr
                for k, v in known.items():
                    e = re.sub(r"\b%s\b" % re.escape(k), str(v), e)
                if not re.fullmatch(r"[0-9a-fA-FxX\s<>|()+\-&~]+", e):
                    raise ValueError("cannot evaluate enum expr %r in %s" % (expr, idl_name))
                val = eval(e)  # noqa: S307 - sanitized above
                explicit = True
            else:
                n, val, explicit = raw.strip(), nxt, False
            known[n] = val
            members.append((n, val, explicit))
            nxt = val + 1
        enums[idl_name] = Enum(idl_name, members)
    return enums


def parse_structs(text):
    structs = {}
    for m in re.finditer(r"typedef\s+struct\s+(\w+)\s*\{(.*?)\}\s*(\w+)\s*;", text, flags=re.S):
        fields = []
        for line in m.group(2).split(";"):
            line = " ".join(line.split())
            if not line:
                continue
            mm = re.match(r"^(?:const\s+)?(\w+)\s+(\w+)$", line)
            if not mm:
                raise ValueError("cannot parse struct field %r in %s" % (line, m.group(3)))
            fields.append((mm.group(1), mm.group(2)))
        structs[m.group(3)] = Struct(m.group(3), fields)
    return structs


def parse_param(raw):
    raw = " ".join(raw.split())
    attrs = []
    m = re.match(r"^\[([^\]]*)\]\s*(.*)$", raw)
    if m:
        attrs = [a.strip().split("(")[0] for a in split_top(m.group(1))]
        raw = m.group(2)
    mm = re.match(r"^(.*?)(\w+)$", raw.strip())
    type_part, name = mm.group(1).strip(), mm.group(2)
    ptrs = type_part.count("*")
    words = [w for w in type_part.replace("*", " ").split() if w != "const"]
    base = " ".join(words)
    return Param(attrs, base, ptrs, name)


def parse_interfaces(text):
    ifaces = {}
    for m in re.finditer(r"\[([^\]]*)\]\s*interface\s+(\w+)\s*:\s*(\w+)\s*\{", text, flags=re.S):
        gm = re.search(r"uuid\(([0-9a-fA-F\-]+)\)", m.group(1))
        if not gm:
            continue
        body = text[m.end(): match_brace(text, m.end() - 1)]
        methods = []
        for stmt in body.split(";"):
            stmt = " ".join(stmt.split())
            if not stmt:
                continue
            mm = re.match(r"^(?:\[([^\]]*)\]\s*)?HRESULT\s+(\w+)\s*\((.*)\)$", stmt)
            if not mm:
                raise ValueError("cannot parse member %r in %s" % (stmt, m.group(2)))
            mattrs = [a.strip() for a in split_top(mm.group(1) or "")]
            kind = "method"
            for k in ("propget", "propputref", "propput"):
                if k in mattrs:
                    kind = k
                    break
            plist = mm.group(3).strip()
            params = [] if plist in ("", "void") else [parse_param(p) for p in split_top(plist)]
            methods.append(Method(mm.group(2), kind, params))
        ifaces[m.group(2)] = Interface(m.group(2), m.group(3), gm.group(1).upper(), methods)
    return ifaces


class Mapper:
    def __init__(self, enums, structs, ifaces, wanted):
        self.enums, self.structs, self.ifaces, self.wanted = enums, structs, ifaces, wanted
        self.notes = []
        self.errors = []

    def referenced(self, p):
        """names of interfaces/enums/structs a param refers to (for closure)."""
        return p.base

    def map(self, p, where):
        """returns (csType, attrString or None). attrString is a ready '[MarshalAs(...)]' prefix."""
        eff = p.ptrs - (1 if p.is_out else 0)
        b = p.base
        if b in ("LPWSTR", "LPCWSTR"):
            if eff == 0:
                return "string", "[MarshalAs(UnmanagedType.LPWStr)]"
            self.notes.append("%s: %s* -> nint" % (where, b))
            return "nint", None
        if b == "BOOL":
            if eff == 0:
                return "bool", "[MarshalAs(UnmanagedType.Bool)]"
            return "nint", None
        if b == "EventRegistrationToken":
            return ("long", None) if eff == 0 else ("nint", None)
        if b in PRIMS:
            return (PRIMS[b], None) if eff == 0 else ("nint", None)
        if b in POINTERISH:
            return "nint", None
        if b in WIN32_STRUCTS:
            if eff == 0:
                return WIN32_STRUCTS[b], None
            self.notes.append("%s: %s* -> nint" % (where, b))
            return "nint", None
        if b in self.enums:
            if eff == 0:
                return self.enums[b].cs_name, None
            self.notes.append("%s: enum* %s -> nint" % (where, b))
            return "nint", None
        if b in self.structs:
            if eff == 0:
                return self.structs[b].cs_name, None
            self.notes.append("%s: struct* %s -> nint" % (where, b))
            return "nint", None
        if b == "IStream":
            return ("IStream", None) if eff == 1 else ("nint", None)
        if b in self.ifaces:
            if eff == 1:
                return b, None
            self.notes.append("%s: %s with %d indirections -> nint" % (where, b, eff))
            return "nint", None
        self.errors.append("%s: unmapped type %r (ptrs=%d)" % (where, b, p.ptrs))
        return "/*UNMAPPED*/ nint", None


def closure(ifaces, enums, structs, roots):
    wanted, todo = set(), list(roots)
    while todo:
        n = todo.pop()
        if n in wanted or n not in ifaces:
            continue
        wanted.add(n)
        i = ifaces[n]
        if i.base in ifaces:
            todo.append(i.base)
        for me in i.methods:
            for p in me.params:
                if p.base in ifaces:
                    todo.append(p.base)
    return wanted


def render_method(mapper, iface, me, as_class_impl=False):
    where = "%s.%s" % (iface.name, me.idl_name)
    ret_type, ret_attr = "void", None
    params = list(me.params)
    if params and params[-1].is_retval:
        r = params.pop()
        ret_type, ret_attr = mapper.map(r, where)
    parts = []
    for p in params:
        t, a = mapper.map(p, where)
        mod = ""
        if p.is_in_out:
            mod = "ref "
        elif p.is_out:
            mod = "out "
        attr = (a + " ") if (a and not as_class_impl) else ""
        parts.append("%s%s%s %s" % (attr, mod, t, cs_ident(p.name)))
    ret_prefix = ("[return: %s] " % ret_attr[1:-1]) if (ret_attr and not as_class_impl) else ""
    return ret_prefix, ret_type, me.cs_name, parts


HEADER = """// <auto-generated>
//   Generated by scripts/gen_bindings.py from WebView2.idl. Do not edit by hand; re-run the generator.
// </auto-generated>
#nullable enable
#pragma warning disable CS1591, CS0108, CS0109, SYSLIB1051, SYSLIB1054

using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using Microsoft.Web.WebView2.Core;

"""


def gen_enums(enums, wanted_enums):
    out = [HEADER.replace("using Microsoft.Web.WebView2.Core;\n", ""), "namespace %s;\n" % CORE_NS]
    for n in sorted(wanted_enums):
        e = enums[n]
        vals = [v for _, v, _ in e.members]
        big = any(v > 0x7FFFFFFF for v in vals)
        pow2 = [v for v in vals if v > 1 and (v & (v - 1)) == 0]
        flags = len(pow2) >= 2 and all(v == 0 or (v & (v - 1)) == 0 for v in vals)
        pref = n + "_"
        out.append("")
        if flags:
            out.append("[Flags]")
        out.append("public enum %s : %s" % (e.cs_name, "uint" if big else "int"))
        out.append("{")
        for mname, val, _ in e.members:
            short = mname[len(pref):] if mname.startswith(pref) else mname
            out.append("    %s = %d," % (pascal(short), val))
        out.append("}")
    return "\n".join(out) + "\n"


def gen_structs(structs, wanted_structs, mapper):
    out = [HEADER, "namespace %s;\n" % INTEROP_NS]
    for n in sorted(wanted_structs):
        s = structs[n]
        out.append("[StructLayout(LayoutKind.Sequential)]")
        out.append("public struct %s" % s.cs_name)
        out.append("{")
        for t, f in s.fields:
            if t == "BOOL":
                ct = "int"
            elif t in PRIMS:
                ct = PRIMS[t]
            elif t in mapper.enums:
                ct = mapper.enums[t].cs_name
            else:
                raise ValueError("struct %s field %s: unmapped %s" % (n, f, t))
            out.append("    public %s %s;" % (ct, pascal(f) if f.islower() else f))
        out.append("}")
        out.append("")
    return "\n".join(out)


def gen_interfaces(ifaces, order, mapper):
    out = [HEADER, "namespace %s;\n" % INTEROP_NS]
    for n in order:
        i = ifaces[n]
        out.append('[GeneratedComInterface]')
        out.append('[Guid("%s")]' % i.guid)
        base = "" if i.base in ("IUnknown", "IDispatch") or i.base not in ifaces else " : " + i.base
        out.append("public partial interface %s%s" % (i.name, base))
        out.append("{")
        for me in i.methods:
            rp, rt, name, parts = render_method(mapper, i, me)
            out.append("    %s%s %s(%s);" % (rp, rt, name, ", ".join(parts)))
        out.append("}")
        out.append("")
    return "\n".join(out)


def gen_callbacks(ifaces, order, mapper):
    out = [HEADER, "namespace %s;\n" % INTEROP_NS]
    for n in order:
        i = ifaces[n]
        if not i.is_handler:
            continue
        me = i.methods[0]
        _, rt, name, parts = render_method(mapper, i, me, as_class_impl=True)
        types = [p.rsplit(" ", 1)[0].replace("out ", "").replace("ref ", "") for p in parts]
        names = [p.rsplit(" ", 1)[1] for p in parts]
        cls = n[len("ICoreWebView2"):-len("Handler")] + "Callback"
        action = "Action<%s>" % ", ".join(types) if types else "Action"
        out.append("[GeneratedComClass]")
        out.append("public sealed partial class %s : %s" % (cls, n))
        out.append("{")
        out.append("    private readonly %s _action;" % action)
        out.append("    public %s(%s action) => _action = action ?? throw new ArgumentNullException(nameof(action));" % (cls, action))
        out.append("    public void Invoke(%s) => _action(%s);" % (", ".join(parts), ", ".join(names)))
        out.append("}")
        out.append("")
    return "\n".join(out)


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    flags = {a for a in sys.argv[1:] if a.startswith("--")}
    if len(args) < 2:
        print(__doc__)
        return 2
    idl_path, out_dir = args[0], args[1]
    text = strip_comments(open(idl_path, encoding="utf-8-sig").read())
    enums, structs, ifaces = parse_enums(text), parse_structs(text), parse_interfaces(text)
    print("parsed: %d interfaces, %d enums, %d structs" % (len(ifaces), len(enums), len(structs)))

    if "--all" in flags:
        roots = list(ifaces)
    else:
        pats = [re.compile(p) for p in ROOT_PATTERNS]
        roots = [n for n in ifaces if any(p.match(n) for p in pats)]
    wanted = closure(ifaces, enums, structs, roots)

    # base interfaces must precede derived ones
    order, seen = [], set()

    def visit(n):
        if n in seen or n not in wanted:
            return
        seen.add(n)
        b = ifaces[n].base
        if b in ifaces:
            visit(b)
        order.append(n)

    for n in sorted(wanted):
        visit(n)

    mapper = Mapper(enums, structs, ifaces, wanted)
    # enums / structs actually referenced
    used_enums, used_structs = set(), set()
    for n in order:
        for me in ifaces[n].methods:
            for p in me.params:
                if p.base in enums:
                    used_enums.add(p.base)
                if p.base in structs:
                    used_structs.add(p.base)
    for sn in list(used_structs):
        for t, _ in structs[sn].fields:
            if t in enums:
                used_enums.add(t)

    print("selected: %d interfaces (%d handlers), %d enums, %d structs" % (
        len(order), sum(1 for n in order if ifaces[n].is_handler), len(used_enums), len(used_structs)))
    if "--list" in flags:
        for n in order:
            print("  ", n, ":", ifaces[n].base)
        return 0

    files = {
        "WebView2.Enums.g.cs": gen_enums(enums, used_enums),
        "WebView2.Structs.g.cs": gen_structs(structs, used_structs, mapper),
        "WebView2.Interfaces.g.cs": gen_interfaces(ifaces, order, mapper),
        "WebView2.Callbacks.g.cs": gen_callbacks(ifaces, order, mapper),
    }
    if mapper.errors:
        print("\nGENERATION FAILED, unmapped types:")
        for e in sorted(set(mapper.errors)):
            print("  ", e)
        return 1
    os.makedirs(out_dir, exist_ok=True)
    for name, body in files.items():
        with open(os.path.join(out_dir, name), "w", encoding="utf-8", newline="\n") as f:
            f.write(body)
        print("wrote", name, len(body), "bytes")
    if mapper.notes:
        print("\nnotes (params mapped to nint):")
        for note in sorted(set(mapper.notes)):
            print("  ", note)
    return 0


if __name__ == "__main__":
    sys.exit(main())
