"""Run from the checkout with Python 3.10+, Git and a populated .NET 10 package cache."""
import argparse
import csv
import io
import json
import shutil
import subprocess
import sys
from itertools import combinations
from pathlib import Path
from statistics import median
from tempfile import TemporaryDirectory
from zipfile import ZipFile

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
BASE = "2619af2f597f900dc76a2962b4056fcfb1c7aac1"
WEEK = "57dcd8359963006291aec706d57fcf7c3edba17b"
THRESHOLD = .5
SIZES = {"pythonCP": 20, "pythonTS": 5, "cppCP": 15, "cppTS": 10, "newCPP": 35}


def git(*args):
    return subprocess.check_output(["git", *args], cwd=ROOT)


def dataset():
    batches, labels = [], {}

    def add(group, language, files, template, truth):
        if len(files) != SIZES[group]:
            raise ValueError(f"Unexpected size for {group}")
        batches.append(dict(Group=group, Language=language, Template=template,
                            Files=[dict(Name=k, Code=v) for k, v in files.items()]))
        for a, b in combinations(files, 2):
            labels[group, a, b] = truth.pop(frozenset((a, b)), None)

    # Đọc trực tiếp từ Git để không phụ thuộc dữ liệu trong working tree.
    with ZipFile(io.BytesIO(git("archive", "--format=zip", WEEK, "datasets"))) as archive:
        def read(path):
            return archive.read(path).decode("utf-8-sig")

        for lang, ext in [("python", "py"), ("cpp", "cpp")]:
            folder = f"datasets/week-03/{lang}"
            rows = list(csv.DictReader(io.StringIO(read(folder + "/submissions.csv"))))
            truth = {frozenset((r["copy_id"], r["original_id"])): "M" + r["level"]
                     for r in csv.DictReader(io.StringIO(read(folder + "/ground-truth.csv")))}
            for suffix, problem in [("CP", "Count Primes"), ("TS", "Two Sum")]:
                files = {r["submission_id"]: read(r["path"]) for r in rows if problem in r["problem"]}
                template = read("datasets/code_templates/templates/1-two-sum." + ext) if suffix == "TS" else None
                add(lang + suffix, lang, files, template, truth)
            if truth:
                raise ValueError(f"Unmatched labels: {truth}")

    folder = "dataset/cplusplus/problem_1"
    with ZipFile(io.BytesIO(git("archive", "--format=zip", BASE, folder))) as archive:
        files = {Path(p).name: archive.read(p).decode("utf-8-sig")
                 for p in sorted(archive.namelist()) if p.endswith(".cpp") and "/template.cpp" not in p}
        truth = {frozenset((r["file"], r["copiedFrom"])): f"L{r['level']}"
                 for r in json.loads(archive.read(folder + "/variants/labels.json"))}
        add("newCPP", "cpp", files, archive.read(folder + "/template.cpp").decode("utf-8-sig"), truth)
    if truth or len(labels) != 945 or sum(bool(v) for v in labels.values()) != 44:
        raise ValueError("Unexpected pairs or labels")
    return batches, labels


def run(commit, work, name):
    snapshot = work / name
    with ZipFile(io.BytesIO(git("archive", "--format=zip", commit, "src/backend"))) as archive:
        archive.extractall(snapshot)
    project = snapshot / HERE.relative_to(ROOT)
    project.mkdir(parents=True)
    for file in ("Layer1Benchmark.csproj", "Program.cs"):
        shutil.copy(HERE / file, project)
    subprocess.run(["dotnet", "build", "-c", "Release", "--source", str(work / "offline"),
                    "-p:NuGetAudit=false", "-v:q"], cwd=project, check=True, stdout=sys.stderr)
    output = work / (name + ".json")
    subprocess.run(["dotnet", "bin/Release/net10.0/Layer1Benchmark.dll", work / "input.json", output],
                   cwd=project, check=True, stdout=sys.stderr)
    return json.loads(output.read_bytes())


def index(labels, results):
    # Chuẩn hóa theo thứ tự trong manifest, kể cả khi pipeline đảo hai bài.
    keys = {(g, frozenset((a, b))): (g, a, b) for g, a, b in labels}
    outcomes = {}
    for group, data in results.items():
        skipped = {s["Name"]: s["Reason"] for s in data["Skipped"]}
        for g, a, b in labels:
            if g == group:
                outcomes[g, a, b] = dict(Score=None, SpansA=None, SpansB=None, AI=False,
                                         SkipA=skipped.get(a), SkipB=skipped.get(b))
        for pair in data["Pairs"]:
            a, b = pair["NameA"], pair["NameB"]
            key = keys[group, frozenset((a, b))]
            item = outcomes[key]
            if item["Score"] is not None or item["SkipA"] or item["SkipB"]:
                raise ValueError(f"Duplicate or skipped pair: {key}")
            result = pair["Result"]
            left, right = result["SpansA"], result["SpansB"]
            if key[1] != a:
                left, right = right, left
            item.update(Score=result["Jaccard"], SpansA=left, SpansB=right)
        for pair in data["Candidates"]:
            item = outcomes[keys[group, frozenset((pair["NameA"], pair["NameB"]))]]
            if item["AI"] or item["Score"] is None:
                raise ValueError("Duplicate or missing AI pair")
            item["AI"] = True
    for item in outcomes.values():
        score = item["Score"]
        item["Status"] = ("emitted" if score is not None else
                          "skipped" if item["SkipA"] or item["SkipB"] else "notEmitted")
        item["Detected"] = score is not None and score >= THRESHOLD
    return outcomes


def compare(labels, base, head):
    before, after = index(labels, base), index(labels, head)
    for key, level in labels.items():
        old, new = before[key], after[key]
        delta = int(new["Detected"]) - int(old["Detected"])
        g, a, b = key
        row = dict(group=g, a=a, b=b, level=level, changed=old != new,
                   detection={1: "gained", -1: "lost", 0: "unchanged"}[delta])
        for prefix, item in [("base", old), ("head", new)]:
            row.update({prefix + field: value for field, value in item.items()})
        yield row


def by_level(rows, prefix):
    levels = {}
    for level in sorted({r["level"] or "unlabelled" for r in rows}):
        subset = [r for r in rows if (r["level"] or "unlabelled") == level]
        levels[level] = dict(total=len(subset), detected=sum(r[prefix + "Detected"] for r in subset))
    return levels


def metrics(rows, prefix, submissions):
    return dict(submissions=submissions, pairs=len(rows),
                labelled=sum(bool(r["level"]) for r in rows),
                detectedLabelled=sum(r[prefix + "Detected"] for r in rows if r["level"]),
                notEmitted=sum(r[prefix + "Status"] == "notEmitted" for r in rows),
                aiCandidates=sum(r[prefix + "AI"] for r in rows))


def timing(runs):
    measured = [r["ms"] for r in runs if not r["warmup"]]
    if len(measured) < 5 or min(measured) <= 0:
        raise ValueError("Expected at least five positive Pipeline measurements")
    return dict(minMs=min(measured), medianMs=median(measured), maxMs=max(measured))


def speed(base_ms, head_ms):
    saved = base_ms - head_ms
    return dict(savedMs=saved, reductionPct=100 * saved / base_ms, speedup=base_ms / head_ms)


def main(destination, baseline=BASE):
    if destination.exists():
        raise FileExistsError(f"Choose a new output directory: {destination}")
    # Thay đổi mốc mã nguồn, giữ nguyên commit dữ liệu Browser History.
    baseline = git("rev-parse", "--verify", "--end-of-options", baseline + "^{commit}").decode().strip()
    head = git("rev-parse", "HEAD").decode().strip()
    if git("status", "--porcelain", "--", "src/backend"):
        raise ValueError("Uncommitted backend changes would be excluded from HEAD")
    batches, labels = dataset()
    report = dict(weekCommit=WEEK, historyCommit=BASE, threshold=THRESHOLD,
                  groups=SIZES, submissions=sum(len(b["Files"]) for b in batches), pairs=len(labels))
    with TemporaryDirectory() as temp:
        work = Path(temp)
        (work / "offline").mkdir()
        (work / "input.json").write_text(json.dumps(batches), encoding="utf-8")
        base = run(baseline, work, "base")
        current = run(head, work, "head")
    if base["runs"][0]["parameters"] != current["runs"][0]["parameters"]:
        raise ValueError("Pipeline parameters differ")
    rows = list(compare(labels, base["results"], current["results"]))
    for prefix, commit, data in [("base", baseline, base), ("head", head, current)]:
        runs = [dict(run, commit=commit, threshold=THRESHOLD) for run in data["runs"]]
        report[prefix] = dict(metrics(rows, prefix, report["submissions"]), commit=commit, runs=runs,
                              levels=by_level(rows, prefix), **timing(runs),
                              skipped={g: v["Skipped"] for g, v in data["results"].items()})
    report["speed"] = speed(report["base"]["medianMs"], report["head"]["medianMs"])
    report["changed"] = sum(r["changed"] for r in rows)
    report["gained"] = sum(r["detection"] == "gained" for r in rows)
    report["lost"] = sum(r["detection"] == "lost" for r in rows)
    destination.mkdir(parents=True, exist_ok=False)
    for file, subset in [("pairs.csv", rows), ("changes.csv", [r for r in rows if r["changed"]])]:
        with (destination / file).open("w", encoding="utf-8-sig", newline="") as stream:
            writer = csv.DictWriter(stream, fieldnames=rows[0])
            writer.writeheader()
            for row in subset:
                writer.writerow({k: json.dumps(v) if isinstance(v, list) else v for k, v in row.items()})
    (destination / "summary.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
    # stdout chỉ chứa JSON của HEAD để công cụ khác có thể đọc trực tiếp.
    output = json.dumps(metrics(rows, "head", report["submissions"]), indent=2)
    (destination / "metrics.json").write_text(output + "\n", encoding="utf-8")
    print("Pipeline Release (ms)     min      median        max", file=sys.stderr)
    for name in ("base", "head"):
        t = report[name]
        print(f"{name} {t['commit'][:8]} {t['minMs']:13.2f} {t['medianMs']:11.2f} {t['maxMs']:10.2f}",
              file=sys.stderr)
    delta = report["speed"]
    print(f"Time saved: {delta['savedMs']:+.2f} ms ({delta['reductionPct']:+.2f}%) | "
          f"Speedup: {delta['speedup']:.3f}x | Changed pairs: {report['changed']}", file=sys.stderr)
    print(f"Results: {destination}", file=sys.stderr)
    print(output)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description="Compare Layer 1 with HEAD. JSON on stdout, timing on stderr.")
    parser.add_argument("destination", type=Path, help="New output directory")
    parser.add_argument("--base", default=BASE, help="Baseline Git revision (default: 2619af2)")
    args = parser.parse_args()
    main(args.destination, args.base)
