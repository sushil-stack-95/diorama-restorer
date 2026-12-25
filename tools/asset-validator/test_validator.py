#!/usr/bin/env python3
"""Unit & negative regression tests for tools/asset-validator/validate_assets.py."""

import struct
import tempfile
import unittest
from pathlib import Path

import validate_assets as va


def base_manifest() -> dict:
    return {
        "id": "diorama_900",
        "title": "Test Piece",
        "shelfId": "shelf_test",
        "bundleKey": "bundle_900",
        "version": 1,
        "cameraRadius": 3.5,
        "bundledInBaseApp": True,
        "parts": [
            {
                "partId": "part_a",
                "displayName": "A",
                "socketId": "socket_a",
                "material": "chrome",
                "stages": ["dust", "polish"],
                "cleanThreshold": 0.9,
                "rewardCoins": 20,
                "dependsOn": [],
                "snapToleranceRadius": 0.45,
                "snapAngleThresholdDeg": 25,
                "puzzle": None,
            },
            {
                "partId": "part_b",
                "displayName": "B",
                "socketId": "socket_b",
                "material": "wood",
                "stages": ["dust"],
                "cleanThreshold": 0.9,
                "rewardCoins": 15,
                "dependsOn": ["part_a"],
                "puzzle": None,
            },
        ],
    }


class ValidatorTests(unittest.TestCase):
    def test_valid_manifest_passes(self):
        self.assertEqual(va.validate_manifest(base_manifest(), "diorama_900.json"), [])

    def test_circular_dependency_caught(self):
        m = base_manifest()
        m["parts"][0]["dependsOn"] = ["part_b"]
        errs = va.validate_manifest(m, "cycle.json")
        self.assertTrue(any("circular dependency" in e for e in errs), errs)

    def test_non_list_depends_on_caught(self):
        m = base_manifest()
        m["parts"][1]["dependsOn"] = "part_a"
        errs = va.validate_manifest(m, "bad_dep.json")
        self.assertTrue(any("dependsOn must be a list" in e for e in errs), errs)

    def test_duplicate_stages_and_bounds_caught(self):
        m = base_manifest()
        m["parts"][0]["stages"] = ["dust", "dust"]
        m["parts"][0]["snapAngleThresholdDeg"] = 180
        m["parts"][0]["rewardCoins"] = -5
        errs = va.validate_manifest(m, "bad_bounds.json")
        self.assertTrue(any("duplicate entries in stages" in e for e in errs), errs)
        self.assertTrue(any("snapAngleThresholdDeg" in e for e in errs), errs)
        self.assertTrue(any("rewardCoins" in e for e in errs), errs)

    def test_shelf_mismatch_caught(self):
        m = base_manifest()
        shelves = {"shelves": [{"id": "shelf_wrong", "unlockCostCoins": -10, "dioramaIds": ["diorama_900"]}]}
        errs = va.validate_shelves(shelves, {"diorama_900": m})
        self.assertTrue(any("whose manifest shelfId is 'shelf_test'" in e for e in errs), errs)
        self.assertTrue(any("unlockCostCoins" in e for e in errs), errs)

    def test_truncated_glb_chunk_caught(self):
        with tempfile.TemporaryDirectory() as td:
            glb = Path(td) / "bad.glb"
            # Declare chunk_len=500 while only writing 24 bytes total
            raw = struct.pack("<III", 0x46546C67, 2, 24) + struct.pack("<II", 500, 0x4E4F534A) + b"{}  "
            glb.write_bytes(raw)
            errs = va.validate_glb(glb)
            self.assertTrue(any("exceeds file size" in e for e in errs), errs)

    def test_rle_codec_multichannel_roundtrip(self):
        self.assertTrue(va.selftest_rle_codec())


if __name__ == "__main__":
    unittest.main()
