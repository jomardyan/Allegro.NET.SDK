"""Fail CI on NuGet findings; dotnet list itself can return success with findings."""
import json
import subprocess
import sys

command = ["dotnet", "list", *sys.argv[1:], "package", "--vulnerable", "--include-transitive", "--format", "json"]
result = subprocess.run(command, capture_output=True, text=True)
if result.returncode:
    print(result.stderr or result.stdout, file=sys.stderr)
    sys.exit(result.returncode)
try:
    report = json.loads(result.stdout[result.stdout.index("{"):])
except (ValueError, json.JSONDecodeError) as error:
    print(f"Cannot parse NuGet audit output: {error}", file=sys.stderr)
    sys.exit(1)
findings = []
for project in report.get("projects", []):
    for framework in project.get("frameworks", []):
        for package in framework.get("topLevelPackages", []) + framework.get("transitivePackages", []):
            if package.get("vulnerabilities"):
                findings.append(f"{package['id']} {package['resolvedVersion']}")
if findings:
    print("Vulnerable NuGet packages: " + ", ".join(sorted(set(findings))), file=sys.stderr)
    sys.exit(1)
print("NuGet audit completed; no reported vulnerable packages.")
