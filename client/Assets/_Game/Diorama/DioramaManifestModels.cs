using System;
using UnityEngine;

namespace DioramaRestorer.Diorama
{
    [Serializable]
    public sealed class InitialMaskLevels
    {
        public float dust = 0.85f;
        public float rust = 0.7f;
        public float polish = 0.05f;
        public float paint = 0.2f;
    }

    [Serializable]
    public sealed class MicroPuzzleManifest
    {
        public string puzzleId;
        public string type; // wd40_spray | heat_gun | unscrew_latch
        public float holdDurationSec = 1.4f;
        public string label;
    }

    [Serializable]
    public sealed class PartManifest
    {
        public string partId;
        public string displayName;
        public string socketId;
        public string material;
        public string[] stages;
        public InitialMaskLevels initialMaskLevels = new();
        public float cleanThreshold = 0.9f;
        public int rewardCoins = 25;
        public string[] dependsOn = Array.Empty<string>();
        public bool startsDetached;
        public float snapToleranceRadius = 0.45f;
        public float snapAngleThresholdDeg = 25f;
        public MicroPuzzleManifest puzzle;
    }

    [Serializable]
    public sealed class DioramaManifest
    {
        public string id;
        public string title;
        public string shelfId;
        public string bundleKey;
        public int version = 2;
        public float cameraRadius = 4.2f;
        public bool bundledInBaseApp;
        public int estimatedSeconds = 80;
        public int completionBonusCoins = 120;
        public string lightingPreset = "warm_garage";
        public PartManifest[] parts = Array.Empty<PartManifest>();
    }
}
