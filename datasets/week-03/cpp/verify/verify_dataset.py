"""Check week 3 C++ dataset metadata, legacy SHA-256 provenance, Level 1-4 token invariants, and optional C++ runtime checks."""

import argparse
import csv
import hashlib
import re
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

DATASET = Path(__file__).resolve().parents[1]
REPO = DATASET.parents[2]

LEGACY_FILES = {
    "CPP-CP-01": ("datasets/week-01/cpp/1.cpp", "a39f0d1cb58904926d1a68c0e390cf78725b30681661b5fd617e4898bf86c2aa"),
    "CPP-CP-02": ("datasets/week-01/cpp/2.cpp", "4dc92587551c5b8a07426e100cfb6b8288985265d4b95d896702be797aeeb61d"),
    "CPP-CP-03": ("datasets/week-01/cpp/3.cpp", "41444aa49229149538469f705b9b61b275e71cc5dd8e84721744d60a947e2d2e"),
    "CPP-CP-04": ("datasets/week-01/cpp/4.cpp", "7b94ec04a4a388a65c469cf902f54236e75bb9e4d5df9962247c40ee282fbf3a"),
    "CPP-CP-05": ("datasets/week-01/cpp/5.cpp", "c23b239f7a97b0542c454d8b49b72759aeb63e79897a1bb44dcca81256abfa47"),
    "CPP-CP-06": ("datasets/week-01/cpp/Nguyen ban.cpp", "f3d881ffc1efd77c7968742202f7fe2a8bf5346abea4501b458acb1278902d5e"),
    "CPP-CP-07": ("datasets/week-01/cpp/DoiTenBien.cpp", "c4b14eee74c228709bdf4d5a0ab5d31af3f09b8c830f2f7b017de8524e4e21c0"),
    "CPP-CP-08": ("datasets/week-01/cpp/DoiVongLap.cpp", "814291831276b05f8b439abf72651393844e0db1fc7bf3733e3415942247ec85"),
    "CPP-CP-09": ("datasets/week-01/cpp/DoiCauTruc.cpp", "46ecb240fe17200b3ea1d6fd6bc9afc7579b2cf1baf2d9f6bd4084e1a9b583d0"),
    "CPP-CP-10": ("datasets/week-01/cpp/NhoAI.cpp", "5f236506b4fcf50ba3617245023b1319b3edd4ee8219b626079594344e9075ce"),
}

TWO_SUM_TEMPLATE_TOKENS = (
    "#include <vector>",
    "using namespace std;",
    "class Solution",
    "vector<int> twoSum(vector<int>& nums, int target)",
)

CPP_KEYWORDS = {
    "auto", "bool", "break", "case", "catch", "char", "class", "const", "const_cast",
    "continue", "default", "delete", "do", "double", "else", "enum", "explicit", "extern",
    "false", "final", "float", "for", "goto", "if", "include", "inline", "int", "long",
    "namespace", "new", "nullptr", "operator", "override", "private", "protected", "public",
    "return", "short", "signed", "sizeof", "static", "static_cast", "struct", "switch",
    "template", "this", "throw", "true", "try", "typedef", "typename", "union", "unsigned",
    "using", "virtual", "void", "volatile", "while",
}

CPP_TOKEN_RE = re.compile(
    r"//[^\n]*|/\*[\s\S]*?\*/"
    r'|"(?:\\.|[^"\\])*"|\'(?:\\.|[^\'\\])*\''
    r"|\b\d+(?:\.\d+)?(?:[eE][+-]?\d+)?[uUlLfF]*\b"
    r"|[A-Za-z_][A-Za-z0-9_]*"
    r"|<<=|>>=|<<|>>|==|!=|<=|>=|\+\+|--|&&|\|\||::|->|[+\-*/%&|^]=|[^\s]"
)


def read_csv(path: Path):
    with path.open("r", encoding="utf-8", newline="") as stream:
        reader = csv.DictReader(stream)
        return reader.fieldnames, list(reader)


def tokenize_cpp(source: str, normalize_identifiers: bool = False) -> list[str]:
    source = source.replace("\r\n", "\n").replace("\r", "\n")
    tokens: list[str] = []
    for match in CPP_TOKEN_RE.finditer(source):
        tok = match.group(0)
        if tok.startswith("//") or tok.startswith("/*"):
            continue
        if normalize_identifiers and (tok[0].isalpha() or tok[0] == "_") and tok not in CPP_KEYWORDS:
            tokens.append("$ID")
        else:
            tokens.append(tok)
    return tokens


def check_submissions() -> tuple[list[dict[str, str]], dict[str, dict[str, str]]]:
    sub_header, submissions = read_csv(DATASET / "submissions.csv")
    week2_header, _ = read_csv(REPO / "datasets/week-02/submissions.csv")
    assert sub_header == week2_header, f"submissions.csv header mismatch: {sub_header}"
    assert len(submissions) == 25, f"Expected 25 submissions, got {len(submissions)}"

    disk_files = sorted(list((DATASET / "original").glob("*.cpp")) + list((DATASET / "copied").glob("*.cpp")))
    assert len(disk_files) == 25, f"Expected 25 .cpp files on disk, got {len(disk_files)}"

    reference_two_sum = (REPO / "datasets/code_templates/source_code/1-two-sum.cpp").read_bytes()
    template_two_sum = (REPO / "datasets/code_templates/templates/1-two-sum.cpp").read_text(encoding="utf-8")
    assert TWO_SUM_TEMPLATE_TOKENS[-1] in template_two_sum

    by_id: dict[str, dict[str, str]] = {}
    seen_paths: set[Path] = set()
    two_sum_count = 0

    for row in submissions:
        sid = row["submission_id"].strip()
        assert sid and sid not in by_id, f"Invalid or duplicate submission_id: {sid}"
        by_id[sid] = row

        assert row["language"] == "cpp", f"{sid}: expected cpp"
        assert row["problem"] in {"LeetCode 204 - Count Primes", "LeetCode 1 - Two Sum"}, f"{sid}: unexpected problem"
        assert row["source"].strip(), f"{sid}: missing source"

        name = Path(row["path"]).name
        assert " " not in name and name.isascii(), f"{sid}: non-ASCII or space in filename {row['path']}"

        file_path = (REPO / row["path"]).resolve()
        assert file_path.is_file() and file_path.suffix == ".cpp", f"{sid}: missing {row['path']}"
        seen_paths.add(file_path)

        raw_bytes = file_path.read_bytes()
        assert not raw_bytes.startswith(b"\xef\xbb\xbf"), f"{sid}: unexpected UTF-8 BOM"
        content = raw_bytes.decode("utf-8")
        assert content.strip(), f"{sid}: empty source file"

        if sid in LEGACY_FILES:
            legacy_rel, expected_sha = LEGACY_FILES[sid]
            legacy_file = (REPO / legacy_rel).resolve()
            assert raw_bytes == legacy_file.read_bytes(), f"{sid}: legacy copy differs from {legacy_rel}"
            assert hashlib.sha256(raw_bytes).hexdigest() == expected_sha, f"{sid}: SHA-256 mismatch"
            assert row["type"] == "inherited_unverified" and not row["original_id"] and not row["level"]

        if row["problem"] == "LeetCode 1 - Two Sum":
            two_sum_count += 1
            assert raw_bytes != reference_two_sum, f"{sid}: must not copy reference source_code"
            for required in TWO_SUM_TEMPLATE_TOKENS:
                assert required in content, f"{sid}: missing template element '{required}'"

    assert seen_paths == {p.resolve() for p in disk_files}, "CSV paths do not match .cpp files on disk"
    assert {r["problem"] for r in submissions} == {"LeetCode 204 - Count Primes", "LeetCode 1 - Two Sum"}
    assert two_sum_count == 10, f"Expected 10 Two Sum files, got {two_sum_count}"
    return submissions, by_id


def check_ground_truth(submissions: list[dict[str, str]], by_id: dict[str, dict[str, str]]) -> None:
    gt_header, gt_rows = read_csv(DATASET / "ground-truth.csv")
    week2_header, _ = read_csv(REPO / "datasets/week-02/ground-truth.csv")
    assert gt_header == week2_header, f"ground-truth.csv header mismatch: {gt_header}"

    gt_copy_ids: set[str] = set()
    levels_seen: set[str] = set()
    for pair in gt_rows:
        cid, oid = pair["copy_id"].strip(), pair["original_id"].strip()
        assert cid in by_id and oid in by_id and cid != oid and cid not in gt_copy_ids
        gt_copy_ids.add(cid)

        copy_row, orig_row = by_id[cid], by_id[oid]
        assert copy_row["type"] == "copied" and copy_row["original_id"] == oid
        assert orig_row["type"] == "original" and not orig_row["original_id"] and not orig_row["level"]
        assert copy_row["path"] == pair["copy_path"] and orig_row["path"] == pair["original_path"]
        assert (copy_row["problem"], copy_row["language"]) == (orig_row["problem"], orig_row["language"])

        lvl = pair["level"].strip()
        assert lvl in {"1", "2", "3", "4"} and copy_row["level"] == lvl and pair["change_description"].strip()
        levels_seen.add(lvl)

        copy_src = (REPO / copy_row["path"]).read_text(encoding="utf-8")
        orig_src = (REPO / orig_row["path"]).read_text(encoding="utf-8")
        assert copy_src != orig_src
        exact_eq = tokenize_cpp(copy_src, False) == tokenize_cpp(orig_src, False)
        norm_eq = tokenize_cpp(copy_src, True) == tokenize_cpp(orig_src, True)
        if lvl == "1":
            assert exact_eq, f"{cid} (Level 1): must only change comments/whitespace/formatting"
        elif lvl == "2":
            assert not exact_eq and norm_eq, f"{cid} (Level 2): must only rename identifiers"
        else:
            assert not norm_eq, f"{cid} (Level {lvl}): must change structure beyond identifier renaming"

    assert {r["submission_id"] for r in submissions if r["type"] == "copied"} == gt_copy_ids
    assert levels_seen == {"1", "2", "3", "4"}


def compile_and_test_cpp(compiler: str, submissions: list[dict[str, str]]) -> None:
    cp_driver = r'''
#include <cassert>
#include "SUBMISSION_FILE"

int main() {
    Solution sol;
    assert(sol.countPrimes(0) == 0);
    assert(sol.countPrimes(1) == 0);
    assert(sol.countPrimes(2) == 0);
    assert(sol.countPrimes(3) == 1);
    assert(sol.countPrimes(10) == 4);
    assert(sol.countPrimes(100) == 25);
    assert(sol.countPrimes(1000) == 168);
    assert(sol.countPrimes(100000) == 9592);
    assert(sol.countPrimes(5000000) == 348513);
    return 0;
}
'''
    ts_driver = r'''
#include <cassert>
#include <vector>
#include "SUBMISSION_FILE"

static void check(Solution& sol, std::vector<int> nums, int target) {
    auto res = sol.twoSum(nums, target);
    assert(res.size() == 2 && res[0] != res[1]);
    assert(res[0] >= 0 && res[0] < static_cast<int>(nums.size()));
    assert(res[1] >= 0 && res[1] < static_cast<int>(nums.size()));
    assert(1LL * nums[res[0]] + nums[res[1]] == target);
}

int main() {
    Solution sol;
    check(sol, {2, 7, 11, 15}, 9);
    check(sol, {3, 2, 4}, 6);
    check(sol, {3, 3}, 6);
    check(sol, {-3, 4, 3, 90}, 0);
    check(sol, {0, 4, 3, 0}, 0);
    check(sol, {8, 1, 2, 5}, 13);
    check(sol, {1000000000, 0}, 1000000000);
    check(sol, {-1000000000, 0}, -1000000000);
    std::vector<int> large(9998, 0);
    large.push_back(17);
    large.push_back(42);
    check(sol, large, 59);
    return 0;
}
'''
    tested = 0
    with tempfile.TemporaryDirectory() as tmp:
        tmp_dir = Path(tmp)
        for row in submissions:
            if row["type"] == "inherited_unverified":
                continue
            sub_path = (REPO / row["path"]).resolve()
            driver_src = cp_driver if row["problem"] == "LeetCode 204 - Count Primes" else ts_driver
            driver_file = tmp_dir / f"{row['submission_id']}.cpp"
            exe_file = tmp_dir / f"{row['submission_id']}.out"
            driver_file.write_text(driver_src.replace("SUBMISSION_FILE", sub_path.as_posix()), encoding="utf-8")
            subprocess.run(
                [compiler, "-std=c++17", "-O2", "-Wall", "-Wextra", str(driver_file), "-o", str(exe_file)],
                check=True,
                capture_output=True,
                text=True,
            )
            subprocess.run([str(exe_file)], check=True, capture_output=True, text=True)
            tested += 1
    print(f"PASS: C++ compile (-std=c++17 -Wall -Wextra) & runtime checks ({compiler}) passed for {tested} new submissions.")


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--run-cpp", action="store_true", help="require a C++ compiler and execute runtime tests on the 15 new submissions")
    args = parser.parse_args()

    submissions, by_id = check_submissions()
    check_ground_truth(submissions, by_id)
    print(
        "PASS: 25 C++ files, 10 legacy SHA-256 hashes verified, CSV headers match week-02/python, "
        "8 ground-truth pairs satisfy Level 1-4 token invariants, and 10 shared-template Two Sum files verified."
    )

    compiler = shutil.which("g++") or shutil.which("clang++")
    if args.run_cpp:
        assert compiler, "No C++ compiler (g++/clang++) found on PATH for --run-cpp."
        compile_and_test_cpp(compiler, submissions)
    elif compiler:
        compile_and_test_cpp(compiler, submissions)
    else:
        print("INFO: No local C++ compiler (g++/clang++) found on PATH; skipped C++ compile/runtime check.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
