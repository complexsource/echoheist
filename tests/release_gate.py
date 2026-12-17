"""Reproduce the release baseline without any live account, production API or test data."""
from pathlib import Path
import argparse
import hashlib
import json
import os
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[1]
TESTS = ROOT / "tests/Runner.Tests"


def run(*args, env=None):
    subprocess.run(args, check=True, cwd=ROOT, env=env)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--staging", action="store_true", help="Test the committed hosting tree in temporary Linux containers")
    parser.add_argument("--package", type=Path, help="Test the exact prebuilt hosting ZIP instead of the Git checkout")
    opts = parser.parse_args()
    if opts.package and (opts.staging or not opts.package.is_file()):
        parser.error("Use either --staging or --package with a valid ZIP")
    expected = json.loads((TESTS / "routes-v13.json").read_text())
    if opts.staging or opts.package:
        run("git", "diff", "--exit-code", "--quiet", "HEAD", "--", "hosting", "game/Assets/Runner")
    run("dotnet", "build", "tests/Runner.Tests", "-c", "Release", "--nologo", "--verbosity", "quiet")
    with tempfile.TemporaryDirectory(prefix="echo-tapes-") as tape_dir:
        # Keep adaptive recompilation and dynamic PGO out of the measured hot loop.
        # This only affects the test process. The allocation ceiling is unchanged.
        env = {**os.environ, "ECHO_TEST_TAPES": tape_dir, "DOTNET_TieredCompilation": "0"}
        runner = str(TESTS / "bin/Release/net10.0/Runner.Tests.dll")
        run("dotnet", runner, "--check-catalogue", env=env)
        run("dotnet", runner, env=env)
        for level, reference in expected["runs"].items():
            tape = (Path(tape_dir) / (level + ".tape")).read_bytes()
            if hashlib.sha256(tape).hexdigest() != reference["sha256"]:
                raise SystemExit(f"Unreviewed replay change at vault {level} against {expected['base']}")
        print(f"PASS the first ten vaults match the rule {expected['rules']} baseline", flush=True)
        if opts.staging or opts.package:
            import sys
            run(sys.executable, "-B", "tests/campaign_expansion.py", str(Path(tape_dir) / "campaign-perfect.json"))
            source = ["--repo"] if opts.staging else ["--package", str(opts.package.resolve())]
            run(sys.executable, "-B", "hosting/tests/linux.py", *source, "--upgrade-db", "--districts", "--recovery", env=env)


if __name__ == "__main__":
    main()
