#!/usr/bin/env python3
"""
Diorama Restorer — Headless CI Asset Validator (SDD v1.1 + QA-019 fixes)
Checks:
  1. Shelf catalog uniqueness, unlockCostCoins bounds, and bidirectional shelfId consistency
  2. Diorama manifest structural validity, version >= 1, rewardCoins >= 0, unique stages
  3. Unique partId / socketId rules and naming conventions (part_*, socket_*)
  4. Strict dependsOn list type check and DAG acyclicity (cycle detection)
  5. snapToleranceRadius, snapAngleThresholdDeg, initialMaskLevels, and puzzle bounds
  6. Binary GLB 2.0 header, chunk_len bounds, JSON parse safety, and expected node verification
  7. "DR" RLE codec round-trip self-test for both 1-channel and 4-channel interleaved (mask=15)

Exit code 0 on pass, 1 on any validation error.
"""

from __future__ import annotations

import base64
import json
import re
import struct
import sys
from pathlib import Path
from typing import Any

ROOT = Path(__file__).resolve().parents[2]
CATALOG_DIR = ROOT / "shared" / "catalog"
MESH_DIR = ROOT / "client" / "Assets" / "_Game" / "Art" / "Meshes"

VALID_MATERIALS = {"painted_metal", "chrome", "wood", "glass", "ceramic", "rubber", "fabric"}
VALID_STAGES = {"dust", "rust", "polish", "paint"}
VALID_PUZZLES = {"wd40_spray", "heat_gun", "unscrew_latch"}


def detect_cycle(parts: list[dict[str, Any]]) -> list[str] | None:
    graph = {
        p["partId"]: list(p["dependsOn"]) if isinstance(p.get("dependsOn"), list) else []
        for p in parts
        if isinstance(p.get("partId"), str)
    }
    visiting: set[str] = set()
    visited: set[str] = set()
    stack: list[str] = []

    def dfs(node: str) -> list[str] | None:
        if node in visiting:
            idx = stack.index(node)
            return stack[idx:] + [node]
        if node in visited:
            return None
        visiting.add(node)
        stack.append(node)
        for nxt in graph.get(node, []):
            if nxt in graph:
                cycle = dfs(nxt)
                if cycle:
                    return cycle
        stack.pop()
        visiting.remove(node)
        visited.add(node)
        return None

    for part_id in graph:
        cycle = dfs(part_id)
        if cycle:
            return cycle
    return None


def validate_manifest(data: dict[str, Any], filename: str) -> list[str]:
    errors: list[str] = []
    required = ("id", "title", "shelfId", "bundleKey", "version", "cameraRadius", "bundledInBaseApp", "parts")
    for field in required:
        if field not in data:
            errors.append(f"{filename}: missing required field '{field}'")
    if errors:
        return errors

    if not re.match(r"^diorama_[0-9]{3,}$", str(data["id"])):
        errors.append(f"{filename}: invalid diorama id '{data['id']}'")
    if not re.match(r"^shelf_[a-z0-9_]+$", str(data["shelfId"])):
        errors.append(f"{filename}: invalid shelfId '{data['shelfId']}'")
    if not isinstance(data["version"], int) or isinstance(data["version"], bool) or data["version"] < 1:
        errors.append(f"{filename}: version must be integer >= 1")
    if not (0 < float(data["cameraRadius"]) <= 20):
        errors.append(f"{filename}: cameraRadius out of bounds (0, 20]")
    if "completionBonusCoins" in data and (not isinstance(data["completionBonusCoins"], int) or data["completionBonusCoins"] < 0):
        errors.append(f"{filename}: completionBonusCoins must be integer >= 0")

    parts = data["parts"]
    if not isinstance(parts, list) or not (1 <= len(parts) <= 32):
        errors.append(f"{filename}: parts must be a list of 1..32 entries")
        return errors

    part_ids: set[str] = set()
    socket_ids: set[str] = set()

    for idx, p in enumerate(parts):
        if not isinstance(p, dict):
            errors.append(f"{filename}[{idx}]: part entry must be an object")
            continue
        pid = str(p.get("partId", ""))
        sid = str(p.get("socketId", ""))
        if not re.match(r"^part_[a-z0-9_]+$", pid):
            errors.append(f"{filename}[{idx}]: invalid partId '{pid}'")
        if not re.match(r"^socket_[a-z0-9_]+$", sid):
            errors.append(f"{filename}[{idx}]: invalid socketId '{sid}'")
        if pid in part_ids:
            errors.append(f"{filename}: duplicate partId '{pid}'")
        if sid in socket_ids:
            errors.append(f"{filename}: duplicate socketId '{sid}'")
        part_ids.add(pid)
        socket_ids.add(sid)

        if p.get("material") not in VALID_MATERIALS:
            errors.append(f"{filename}:{pid}: invalid material '{p.get('material')}'")

        stages = p.get("stages")
        if not isinstance(stages, list) or not stages or not all(isinstance(s, str) and s in VALID_STAGES for s in stages):
            errors.append(f"{filename}:{pid}: invalid stages {stages}")
        elif len(stages) != len(set(stages)):
            errors.append(f"{filename}:{pid}: duplicate entries in stages {stages}")

        thresh = float(p.get("cleanThreshold", 0))
        if not (0.5 <= thresh <= 1.0):
            errors.append(f"{filename}:{pid}: cleanThreshold {thresh} outside [0.5, 1.0]")

        reward = p.get("rewardCoins", 0)
        if not isinstance(reward, int) or isinstance(reward, bool) or reward < 0:
            errors.append(f"{filename}:{pid}: rewardCoins must be integer >= 0")

        if "snapToleranceRadius" in p and not (0 < float(p["snapToleranceRadius"]) <= 2.0):
            errors.append(f"{filename}:{pid}: snapToleranceRadius out of bounds (0, 2.0]")
        if "snapAngleThresholdDeg" in p and not (0 < float(p["snapAngleThresholdDeg"]) <= 90.0):
            errors.append(f"{filename}:{pid}: snapAngleThresholdDeg out of bounds (0, 90]")

        deps = p.get("dependsOn")
        if deps is not None and (not isinstance(deps, list) or not all(isinstance(d, str) for d in deps)):
            errors.append(f"{filename}:{pid}: dependsOn must be a list of strings")

        mask = p.get("initialMaskLevels", {})
        if not isinstance(mask, dict):
            errors.append(f"{filename}:{pid}: initialMaskLevels must be an object")
        else:
            for k, v in mask.items():
                if k not in VALID_STAGES or not (0.0 <= float(v) <= 1.0):
                    errors.append(f"{filename}:{pid}: invalid initialMaskLevels[{k}]={v}")

        puzzle = p.get("puzzle")
        if puzzle is not None:
            if not isinstance(puzzle, dict):
                errors.append(f"{filename}:{pid}: puzzle must be an object or null")
            else:
                if puzzle.get("type") not in VALID_PUZZLES:
                    errors.append(f"{filename}:{pid}: invalid puzzle type '{puzzle.get('type')}'")
                if not puzzle.get("puzzleId") or not puzzle.get("label"):
                    errors.append(f"{filename}:{pid}: puzzle missing puzzleId or label")
                if "holdDurationSec" in puzzle and not (0.5 <= float(puzzle["holdDurationSec"]) <= 10.0):
                    errors.append(f"{filename}:{pid}: puzzle holdDurationSec outside [0.5, 10.0]")

    for p in parts:
        deps = p.get("dependsOn")
        if not isinstance(deps, list):
            continue
        for dep in deps:
            if not isinstance(dep, str):
                continue
            if dep not in part_ids:
                errors.append(f"{filename}:{p['partId']}: unknown dependency '{dep}'")
            if dep == p["partId"]:
                errors.append(f"{filename}:{p['partId']}: self-dependency")

    cycle = detect_cycle(parts)
    if cycle:
        errors.append(f"{filename}: circular dependency detected: {' -> '.join(cycle)}")

    return errors


def validate_shelves(shelves_data: dict[str, Any], known_dioramas: dict[str, dict[str, Any]]) -> list[str]:
    errors: list[str] = []
    seen_shelves: set[str] = set()
    assigned_dioramas: dict[str, str] = {}

    for shelf in shelves_data.get("shelves", []):
        sid = str(shelf.get("id", ""))
        if not re.match(r"^shelf_[a-z0-9_]+$", sid):
            errors.append(f"shelves.json: invalid shelf id '{sid}'")
        if sid in seen_shelves:
            errors.append(f"shelves.json: duplicate shelf id '{sid}'")
        seen_shelves.add(sid)

        cost = shelf.get("unlockCostCoins", 0)
        if not isinstance(cost, int) or isinstance(cost, bool) or cost < 0:
            errors.append(f"shelves.json:{sid}: unlockCostCoins must be integer >= 0")

        for did in shelf.get("dioramaIds", []):
            if did not in known_dioramas:
                errors.append(f"shelves.json: shelf '{sid}' references missing/invalid '{did}'")
                continue
            if known_dioramas[did]["shelfId"] != sid:
                errors.append(
                    f"shelves.json: shelf '{sid}' lists '{did}', whose manifest shelfId is '{known_dioramas[did]['shelfId']}'"
                )
            if did in assigned_dioramas:
                errors.append(f"shelves.json: diorama '{did}' listed on both '{assigned_dioramas[did]}' and '{sid}'")
            assigned_dioramas[did] = sid

    for did, manifest in known_dioramas.items():
        if did not in assigned_dioramas:
            errors.append(f"shelves.json: diorama '{did}' ({manifest['shelfId']}) is not listed on any shelf")

    return errors


def validate_glb(glb_path: Path, expected_nodes: set[str] | None = None) -> list[str]:
    """Zero-dependency GLB 2.0 header, bounds, JSON chunk & node validator."""
    errors: list[str] = []
    raw = glb_path.read_bytes()
    if len(raw) < 20:
        return [f"{glb_path.name}: file too small for GLB header"]
    magic, version, length = struct.unpack_from("<III", raw, 0)
    if magic != 0x46546C67 or version != 2:
        return [f"{glb_path.name}: invalid GLB magic/version"]
    if length != len(raw):
        errors.append(f"{glb_path.name}: declared length {length} != actual {len(raw)}")

    chunk_len, chunk_type = struct.unpack_from("<II", raw, 12)
    if chunk_type != 0x4E4F534A:
        return errors + [f"{glb_path.name}: first chunk is not JSON"]
    if 20 + chunk_len > len(raw):
        return errors + [f"{glb_path.name}: JSON chunk_len {chunk_len} exceeds file size {len(raw)}"]

    try:
        gltf = json.loads(raw[20 : 20 + chunk_len].decode("utf-8"))
    except (UnicodeDecodeError, json.JSONDecodeError) as exc:
        return errors + [f"{glb_path.name}: invalid JSON chunk ({exc})"]

    node_names = {n.get("name", "") for n in gltf.get("nodes", [])}
    if expected_nodes:
        missing = sorted(expected_nodes - node_names)
        if missing:
            errors.append(f"{glb_path.name}: missing expected nodes: {missing}")
    return errors


def encode_rle(w: int, h: int, channel_mask: int, samples: list[int]) -> str:
    buf = bytearray(b"DR" + struct.pack("<BHHB", 1, w, h, channel_mask))
    pos = 0
    while pos < len(samples):
        val = samples[pos]
        run = 1
        while pos + run < len(samples) and samples[pos + run] == val and run < 65535:
            run += 1
        buf += struct.pack("<HB", run, val)
        pos += run
    return base64.b64encode(buf).decode("ascii")


def decode_rle(encoded: str) -> tuple[int, int, int, list[int]]:
    raw = base64.b64decode(encoded)
    assert raw[:2] == b"DR"
    ver, w, h, cm = struct.unpack_from("<BHHB", raw, 2)
    assert ver == 1
    out: list[int] = []
    offset = 8
    while offset < len(raw):
        run, val = struct.unpack_from("<HB", raw, offset)
        out.extend([val] * run)
        offset += 3
    return w, h, cm, out


def selftest_rle_codec() -> bool:
    """Round-trips both 1-channel and 4-channel interleaved (channelMask=15) 64x64 payloads."""
    s1 = [230] * 2048 + [0] * 2048
    if decode_rle(encode_rle(64, 64, 1, s1)) != (64, 64, 1, s1):
        return False
    # 4-channel interleaved RGBA matching MaskPainter.EncodeRleDelta(15)
    s4: list[int] = []
    for i in range(64 * 64):
        s4.extend([230 if i < 2048 else 0, 180, 12 if i < 2048 else 255, 50 if i < 1024 else 255])
    return decode_rle(encode_rle(64, 64, 15, s4)) == (64, 64, 15, s4)


def main() -> int:
    all_errors: list[str] = []
    checked_manifests = 0
    known_dioramas: dict[str, dict[str, Any]] = {}

    if not CATALOG_DIR.exists():
        print(f"ERROR: catalog directory not found: {CATALOG_DIR}", file=sys.stderr)
        return 1

    for path in sorted(CATALOG_DIR.glob("diorama_*.json")):
        checked_manifests += 1
        data = json.loads(path.read_text(encoding="utf-8"))
        errs = validate_manifest(data, path.name)
        all_errors.extend(errs)
        if not errs:
            known_dioramas[data["id"]] = data

    shelves_path = CATALOG_DIR / "shelves.json"
    if shelves_path.exists():
        shelves_data = json.loads(shelves_path.read_text(encoding="utf-8"))
        all_errors.extend(validate_shelves(shelves_data, known_dioramas))

    glb_count = 0
    if MESH_DIR.exists():
        for glb in sorted(MESH_DIR.glob("*.glb")):
            glb_count += 1
            did = glb.stem
            expected = None
            if did in known_dioramas:
                expected = {p["partId"] for p in known_dioramas[did]["parts"]} | {
                    p["socketId"] for p in known_dioramas[did]["parts"]
                }
            all_errors.extend(validate_glb(glb, expected))

    rle_ok = selftest_rle_codec()
    if not rle_ok:
        all_errors.append("RLE codec self-test failed")

    report = {
        "manifestsChecked": checked_manifests,
        "glbFilesChecked": glb_count,
        "rleCodecSelfTest": rle_ok,
        "errors": all_errors,
        "passed": len(all_errors) == 0,
    }
    print(json.dumps(report, indent=2))
    return 0 if report["passed"] else 1


if __name__ == "__main__":
    sys.exit(main())
