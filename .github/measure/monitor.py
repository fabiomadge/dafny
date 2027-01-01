#!/usr/bin/env python3
"""Measurement only. usage: monitor.py OUT.jsonl [SECONDS]

Every SECONDS (default 10), until killed, appends one JSON line: the system's cumulative CPU ticks (/proc/stat),
memory and swap (/proc/meminfo), swap and major-fault counters (/proc/vmstat), and, per kind of process (dafny
batch, the test host, z3, other dotnet), the cumulative CPU seconds, resident MB and count of the live ones.
"""
import json
import os
import sys
import time

out = open(sys.argv[1], "w")
interval = float(sys.argv[2]) if len(sys.argv) > 2 else 10.0
ticks = os.sysconf("SC_CLK_TCK")
page = os.sysconf("SC_PAGE_SIZE")


def kind(cmdline):
    exe = cmdline.split(" ", 1)[0]
    if "Dafny.dll batch " in cmdline:
        return "batch"
    if "IntegrationTests" in cmdline and exe.endswith("dotnet") or exe.endswith("IntegrationTests"):
        return "testhost"
    if os.path.basename(exe).startswith("z3"):
        return "z3"
    if exe.endswith("dotnet"):
        return "dotnet"
    return None


def processes():
    result = {k: [0.0, 0.0, 0] for k in ("batch", "testhost", "z3", "dotnet", "all")}
    for pid in os.listdir("/proc"):
        if not pid.isdigit():
            continue
        try:
            cmdline = open(f"/proc/{pid}/cmdline", "rb").read().replace(b"\0", b" ").decode(errors="replace")
            fields = open(f"/proc/{pid}/stat").read().rsplit(")", 1)[1].split()
        except OSError:
            continue
        cpu = (int(fields[11]) + int(fields[12])) / ticks
        rss = int(fields[21]) * page / 2 ** 20
        for k in [kind(cmdline), "all"]:
            if k:
                result[k][0] += cpu
                result[k][1] += rss
                result[k][2] += 1
    return result


while True:
    with open("/proc/stat") as f:
        cpu = [int(x) for x in f.readline().split()[1:]]
    memory = {}
    for line in open("/proc/meminfo"):
        key, value = line.split(":")
        memory[key] = int(value.split()[0])
    vm = {}
    for line in open("/proc/vmstat"):
        key, value = line.split()
        if key in ("pswpin", "pswpout", "pgmajfault"):
            vm[key] = int(value)
    out.write(json.dumps({
        "t": time.time(), "cpu": cpu,
        "mem": {k: memory.get(k) for k in ("MemTotal", "MemAvailable", "SwapTotal", "SwapFree", "Cached")},
        "vm": vm, "procs": processes()}) + "\n")
    out.flush()
    time.sleep(interval)
