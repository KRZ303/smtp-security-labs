#!/usr/bin/env python3
"""Build a release archive. Adapt only upstream test/benchmark fixtures to loopback."""
import json
import os
from pathlib import Path
import shutil
import signal
import subprocess
import tarfile
import tempfile
import xml.etree.ElementTree as ET
from datetime import datetime, timezone

root = Path(__file__).resolve().parents[1]
out = root / "artifacts/baseline"
out.mkdir(parents=True, exist_ok=True)
scratch = Path(tempfile.mkdtemp(prefix="run-", dir=out))
commit = "9b7e63fb69bc37ae340a980b02256a451b981e7a"
repo = root / "repos/Nager.SmtpServerCore"
archive = scratch / "source.tar"
subprocess.run(["git", "-C", repo, "archive", "-o", archive, commit], check=True)
with tarfile.open(archive) as source:
    source.extractall(scratch, filter="data")
archive.unlink()
shutil.copyfile(root / "tools/NuGet.Config", scratch / "NuGet.Config")
src = scratch / "src"
solution = src / "Nager.SmtpServerCore.slnx"
production = src / "Nager.SmtpServerCore/Nager.SmtpServerCore.csproj"
tests = src / "Nager.SmtpServerCore.Tests/Nager.SmtpServerCore.Tests.csproj"
bench = src / "Nager.SmtpServerCore.Benchmarks/Nager.SmtpServerCore.Benchmarks.csproj"
sdk = root / "tools/dotnet"
env = dict(os.environ, PATH=str(sdk) + ":" + os.environ["PATH"], DOTNET_ROOT=str(sdk),
           DOTNET_CLI_HOME=str(out / "cli"), NUGET_PACKAGES=str(out / "packages"),
           DOTNET_CLI_TELEMETRY_OPTOUT="1", DOTNET_GENERATE_ASPNET_CERTIFICATE="false",
           DOTNET_ADD_GLOBAL_TOOLS_TO_PATH="0", DOTNET_CLI_UI_LANGUAGE="en-US", DOTNET_NOLOGO="1",
           DOTNET_PROCESSOR_COUNT="3", MSBUILDDISABLENODEREUSE="1")
summary = {"commit": commit, "startedUtc": datetime.now(timezone.utc).isoformat(),
           "workdir": str(scratch.relative_to(root)), "steps": {}}

def run(name, args, seconds=240, ext="log"):
    path = out / (name + "." + ext)
    with path.open("w") as log:
        proc = subprocess.Popen([sdk / "dotnet", *args], cwd=scratch, env=env, stdout=log,
                                stderr=subprocess.STDOUT, start_new_session=True)
        try:
            rc = proc.wait(timeout=seconds)
        except subprocess.TimeoutExpired:
            os.killpg(proc.pid, signal.SIGKILL)
            proc.wait()
            rc = 124
    summary["steps"][name] = {"exit": rc, "log": path.name, "args": list(map(str, args))}
    (out / "results.json").write_text(json.dumps(summary, indent=2) + "\n")
    print(name, rc, flush=True)
    return rc

def replace_once(path, old, new):
    data = path.read_bytes()
    if data.count(old.encode()) != 1:
        raise ValueError(f"Unexpected fixture layout: {path.name}")
    path.write_bytes(data.replace(old.encode(), new.encode()))

if run("restore", ["restore", solution, "--configfile", scratch / "NuGet.Config",
                   "-p:NuGetAudit=true", "-p:NuGetAuditMode=all", "-p:NuGetAuditLevel=low"]):
    raise SystemExit(1)
if run("release-build", ["build", solution, "-c", "Release", "--no-restore", "-m:2"]):
    if run("production-build", ["build", production, "-c", "Release", "--no-restore"]):
        raise SystemExit(1)
for name, path in [("solution", solution), ("production-source", production)]:
    for kind, flags in [("inventory", []), ("vulnerable", ["--vulnerable"])]:
        run(name + "-" + kind, ["package", "list", "--project", path, "--no-restore",
                                "--include-transitive", "--format", "json", *flags], ext="json")

# Keep production code identical. Use the same IPv6 loopback address in fixture and client.
if shutil.which("lsof") and subprocess.run(["lsof", "-nP", "-iTCP:9025", "-sTCP:LISTEN"],
                                           stdout=subprocess.DEVNULL).returncode == 0:
    raise SystemExit("Port 9025 already has a listener. Stop before starting any clients.")
fixture = tests.parent / "SmtpServerTests.cs"
replace_once(fixture, "endpointBuilder.Port(9025);",
             "endpointBuilder.Endpoint(new System.Net.IPEndPoint(System.Net.IPAddress.IPv6Loopback, 9025));")
replace_once(fixture, 'RawSmtpClient("127.0.0.1"', 'RawSmtpClient("::1"')
# The SDK's VSTest collector reports separate coverage for the built assemblies.
run("upstream-tests", ["test", tests, "-c", "Release", "--no-restore", "--logger",
                       "trx;LogFileName=upstream.trx", "--results-directory", str(scratch / "test-results"),
                       "--collect", "Code Coverage;Format=Cobertura"], seconds=180)

# Use one Dry job and synthetic resources. The upstream entry point ignores CLI filters.
program = bench.parent / "Program.cs"
program.write_text('using BenchmarkDotNet.Running;\nBenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);\n')
benchmark = bench.parent / "ThroughputBenchmarks.cs"
replace_once(benchmark, ".Port(9025, false)",
             ".Endpoint(e => e.Endpoint(new System.Net.IPEndPoint(System.Net.IPAddress.IPv6Loopback, 9025)))")
for i in range(1, 5):
    (bench.parent / f"Test{i}.eml").write_bytes(
        b"From: sender@example.test\r\nTo: receiver@example.test\r\nSubject: synthetic\r\n\r\nbenchmark\r\n")
    # Pin benchmark resource logical names to the strings required by the released benchmark.
    replace_once(bench, f'<EmbeddedResource Include="Test{i}.eml" />',
                 f'<EmbeddedResource Include="Test{i}.eml" LogicalName="SmtpServer.Benchmarks.Test{i}.eml" />')
run("benchmark-dry", ["run", "--project", bench, "-c", "Release", "--no-restore", "--",
                      "--job", "Dry", "--filter", "*Send1", "--inProcess"], seconds=120)
summary["endedUtc"] = datetime.now(timezone.utc).isoformat()
(out / "results.json").write_text(json.dumps(summary, indent=2) + "\n")

trx = ET.parse(scratch / "test-results/upstream.trx").find(".//{*}Counters")
coverage_file, = (scratch / "test-results").glob("*/*.cobertura.xml")
coverage = ET.parse(coverage_file).find(".//package[@name='Nager.SmtpServerCore']")
if trx is None or coverage is None:
    raise SystemExit("Missing test counters or production coverage")
assert int(trx.attrib["passed"]) > 0 and int(trx.attrib["failed"]) == 0
assert "executed benchmarks: 1" in (out / "benchmark-dry.log").read_text()
assert "| Send1 " in (out / "benchmark-dry.log").read_text()
for evidence in ("solution", "production-source"):
    for kind in ("inventory", "vulnerable"):
        graph = json.loads((out / (evidence + "-" + kind + ".json")).read_text())
        assert graph["projects"], "Missing package graph"
for path in [scratch / "test-results/upstream.trx", coverage_file]:
    shutil.copyfile(path, out / ("upstream.trx" if path.suffix == ".trx" else "coverage.cobertura.xml"))
summary["counters"] = trx.attrib
summary["productionCoverage"] = coverage.attrib
(out / "results.json").write_text(json.dumps(summary, indent=2) + "\n")
if any(step["exit"] for step in summary["steps"].values()):
    raise SystemExit("One or more checks failed. See artifacts/baseline/results.json.")
