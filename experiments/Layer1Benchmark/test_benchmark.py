import unittest

from benchmark import compare, metrics, timing, speed


class ReportTests(unittest.TestCase):
    def test_exact_metrics_ignore_unlabelled_hits_and_distinguish_missing(self):
        rows = [dict(level=level, headDetected=hit, headStatus=status, headAI=ai)
                for level, hit, status, ai in [
                    ("L0", True, "emitted", True), (None, True, "emitted", False),
                    ("M3", False, "notEmitted", False), (None, False, "skipped", False)]]
        self.assertEqual(metrics(rows, "head", 5), dict(
            submissions=5, pairs=4, labelled=2, detectedLabelled=1, notEmitted=1, aiCandidates=1))

    def test_warmup_excluded_and_outlier_does_not_set_median(self):
        runs = [dict(ms=t, warmup=i == 0) for i, t in enumerate([999, 5, 6, 7, 8, 100])]
        self.assertEqual(timing(runs), dict(minMs=5, medianMs=7, maxMs=100))

    def test_faster_and_slower(self):
        self.assertEqual(speed(100, 80), dict(savedMs=20, reductionPct=20, speedup=1.25))
        self.assertEqual(speed(80, 100)["reductionPct"], -25)


class ComparisonTests(unittest.TestCase):
    def test_skipped_input_has_reason_and_no_score(self):
        base = {"Pairs": [], "Candidates": [], "Skipped": []}
        head = dict(base, Skipped=[{"Name": "a", "Reason": "empty"}])
        row = next(compare({("g", "a", "b"): None}, {"g": base}, {"g": head}))
        self.assertEqual("notEmitted", row["baseStatus"])
        self.assertEqual("skipped", row["headStatus"])
        self.assertEqual("empty", row["headSkipA"])
        self.assertIsNone(row["headScore"])
        self.assertTrue(row["changed"])

    def test_candidate_only_change_and_duplicate_pair(self):
        names = {"NameA": "a", "NameB": "b"}
        pair = dict(names, Result={"Jaccard": .7, "SpansA": [], "SpansB": []})
        base = {"Pairs": [pair], "Candidates": [], "Skipped": []}
        labels = {("g", "a", "b"): None}
        head = dict(base, Candidates=[{"NameA": "b", "NameB": "a"}])
        row = next(compare(labels, {"g": base}, {"g": head}))
        self.assertTrue(row["headAI"])
        self.assertTrue(row["changed"])
        self.assertEqual("unchanged", row["detection"])
        with self.assertRaises(ValueError):
            next(compare(labels, {"g": base}, {"g": dict(head, Pairs=[pair, pair])}))

    def test_missing_zero_and_threshold_are_distinct(self):
        data = {"Pairs": [], "Candidates": [], "Skipped": []}

        def output(score):
            pair = {"NameA": "b", "NameB": "a",
                    "Result": {"Jaccard": score, "SpansA": [2], "SpansB": [1]}}
            return {"g": dict(data, Pairs=[pair] if score is not None else [])}

        def row(before, after):
            return next(compare({("g", "a", "b"): "L0"}, output(before), output(after)))

        zero = row(None, 0)
        self.assertIsNone(zero["baseScore"])
        self.assertEqual(0, zero["headScore"])
        self.assertEqual([1], zero["headSpansA"])
        self.assertTrue(zero["changed"])
        self.assertEqual("gained", row(.499999, .5)["detection"])
        self.assertEqual("lost", row(.5, None)["detection"])
        self.assertFalse(row(.5, .5)["changed"])
