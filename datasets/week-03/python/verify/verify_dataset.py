"""Check week 3 metadata, or run the Two Sum samples in an isolated container."""

import argparse
import ast
import csv
import hashlib
import runpy
from pathlib import Path
from typing import List


DATASET = Path(__file__).resolve().parents[1]
REPO = DATASET.parents[2]
IMPORT_SHA256 = {
    "two-sum-01.py": "9172ba4930909f0314748d1976b28bc301e2493ee9ea8209e2691b864a6c9da7",
    "two-sum-02.py": "9e608004b0e5f56c9aa8165f84cb97046c5219b67979c2657a441ef58e9a9fb7",
    "two-sum-03.py": "b763e702e70e6130815e550b8d535522241fdc48a836be7d11e71cff78852a2c",
    "two-sum-04.py": "f2f80f710c28a6b2414bf25531bc591a80e9c3b307e233f3d38cba1109ac7bf2",
    "two-sum-06.py": "093171d13579ccfe6eb94434ac4299bff7091e7b3d994663305140d5c8b9faa7",
}


def read_csv(path):
    with path.open(encoding="utf-8", newline="") as stream:
        reader = csv.DictReader(stream)
        return reader.fieldnames, list(reader)


def two_sum_files():
    return sorted(DATASET.glob("original/two-sum-*.py")) + sorted(DATASET.glob("copied/two-sum-*.py"))


def check_metadata():
    submission_header, submissions = read_csv(DATASET / "submissions.csv")
    previous_header, inherited = read_csv(REPO / "datasets/week-02/submissions.csv")
    assert submission_header == previous_header
    assert len(inherited) == 20 and submissions[:20] == inherited
    by_id = {row["submission_id"]: row for row in submissions}
    assert "" not in by_id and len(submissions) == len(by_id) == 25
    assert len({row["path"] for row in submissions}) == 25
    assert {row["problem"] for row in submissions} == {"LeetCode 204 - Count Primes", "LeetCode 1 - Two Sum"}

    _, acceptance_pairs = read_csv(REPO / "experiments/week-02/ai-v1/pairs/pairs-acceptance.csv")
    independent_case, = (pair for pair in acceptance_pairs if pair["pair_id"] == "ACC01")
    first, second = by_id["ORIG-07"], by_id["ORIG-09"]
    assert (independent_case["path_a"], independent_case["path_b"]) == (first["path"], second["path"])
    assert first["type"] == second["type"] == "original" and not independent_case["level"]
    assert (first["problem"], first["language"]) == (second["problem"], second["language"])

    for row in submissions:
        path = REPO / row["path"]
        assert path.is_file() and path.suffix == ".py", row["path"]
        assert row["language"] == "python" and row["source"], row["submission_id"]
        compile(path.read_bytes(), str(path), "exec")

    new = submissions[20:]
    assert len(two_sum_files()) == 5
    assert {REPO / row["path"] for row in new} == set(two_sum_files())
    assert all(row["problem"] == "LeetCode 1 - Two Sum" for row in new)
    assert {path.name for path in two_sum_files()} == IMPORT_SHA256.keys()

    template_path = REPO / "datasets/code_templates/templates/1-two-sum.py"
    template, = ast.parse(template_path.read_bytes()).body
    template_method, = template.body
    parameter_names = [arg.arg for arg in template_method.args.args]
    reference = (REPO / "datasets/code_templates/source_code/1-two-sum.py").read_bytes()
    classes = {}
    headers = {}
    for row in new:
        if row["type"] != "copied":
            assert row["type"] == "collected" and not row["original_id"] and not row["level"]
        path = REPO / row["path"]
        code = path.read_bytes()
        assert code != reference and hashlib.sha256(code).hexdigest() == IMPORT_SHA256[path.name], path
        solution, = (node for node in ast.parse(code).body if isinstance(node, ast.ClassDef) and node.name == template.name)
        method, = (node for node in solution.body if isinstance(node, ast.FunctionDef) and node.name == template_method.name)
        assert [arg.arg for arg in method.args.args] == parameter_names, path
        classes[row["submission_id"]] = ast.dump(solution)
        headers[row["submission_id"]] = ([ast.dump(base) for base in solution.bases], ast.dump(method.args), method.returns)
    assert classes["PY-W3-06"] == classes["PY-W3-04"], "The published copy must retain the upstream Solution class"
    template_header = ([ast.dump(base) for base in template.bases], ast.dump(template_method.args), None)
    assert headers["PY-W3-02"] == headers["PY-W3-03"] == template_header, "The shared-template pair must keep the template skeleton"

    pair_header, pairs = read_csv(DATASET / "ground-truth.csv")
    inherited_pairs = []
    for week in ("week-01", "week-02"):
        folder = REPO / "datasets" / week
        previous_header, previous_pairs = read_csv(folder / "ground-truth.csv")
        assert pair_header == previous_header
        for pair in previous_pairs:
            for key in ("copy_path", "original_path"):
                pair[key] = (folder / pair[key]).relative_to(REPO).as_posix()
        inherited_pairs.extend(previous_pairs)
    assert pairs[:len(inherited_pairs)] == inherited_pairs
    copy, = pairs[len(inherited_pairs):]
    assert (copy["copy_id"], copy["original_id"], copy["level"]) == ("PY-W3-06", "PY-W3-04", "1")

    copies = {row["submission_id"] for row in submissions if row["type"] == "copied"}
    assert len(pairs) == len(copies) == 11
    assert {pair["copy_id"] for pair in pairs} == copies
    assert {pair["level"] for pair in pairs} == {"1", "2", "3", "4"}
    for pair in pairs:
        copy, original = by_id[pair["copy_id"]], by_id[pair["original_id"]]
        assert original["type"] in {"original", "collected"} and not original["original_id"] and not original["level"]
        assert original["submission_id"] == copy["original_id"]
        assert copy["path"] == pair["copy_path"] and original["path"] == pair["original_path"]
        assert copy["level"] == pair["level"] and pair["change_description"]
        assert (copy["problem"], copy["language"]) == (original["problem"], original["language"])

    print("PASS: 25 Python files, 20 inherited submissions, 11 verified pairs, 5 verified import hashes")
    print("PASS: documented ACC01, transformation levels 1-4, and the Two Sum pair sharing the template skeleton")


def check_two_sum():
    limit = 10**9
    cases = (
        ("example 1", [2, 7, 11, 15], 9),
        ("example 2", [3, 2, 4], 6),
        ("duplicate values", [3, 3], 6),
        ("negative values", [-3, 4, 3, 90], 0),
        ("zero values", [0, 4, 3, 0], 0),
        ("index zero found later", [8, 1, 2, 5], 13),
        ("upper value and target bounds", [limit, 0], limit),
        ("lower value and target bounds", [-limit, 0], -limit),
        ("maximum length", [0] * 9_998 + [17, 42], 59),
    )
    paths = two_sum_files()
    assert len(paths) == 5
    for path in paths:
        solution = runpy.run_path(str(path), init_globals={"List": List})["Solution"]
        for name, nums, target in cases:
            label = f"{path.name}: {name}"
            result = solution().twoSum(nums.copy(), target)
            assert isinstance(result, (list, tuple)) and len(result) == 2, label
            a, b = result
            assert type(a) is int and type(b) is int, f"{label}: expected two integer indices"
            assert 0 <= a < len(nums) and 0 <= b < len(nums) and a != b, f"{label}: invalid indices"
            assert nums[a] + nums[b] == target, f"{label}: wrong sum"
        print(f"PASS: {path.name} ({len(cases)} cases)")
    print(f"PASS: {len(paths)} Two Sum files x {len(cases)} cases")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--run-two-sum", action="store_true", help="execute the five samples inside a container")
    if parser.parse_args().run_two_sum:
        check_two_sum()
    else:
        check_metadata()
