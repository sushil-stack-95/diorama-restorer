/* Diorama Restorer — Closed Testing Preview v0.3.0
 *  - 6 full playable dioramas across 6 themed shelves
 *  - Cosmetic Tool Skin Shop + Daily Cozy Bonus (+50c/day)
 *  - 9:16 Before/After PNG Share Card (Android MediaStore Share Sheet + web download)
 *  - Soft Ambient Rain / Workshop Hum toggle
 *  - Configurable Telemetry & JS Error Hook (window.DR_API_BASE)
 *  - 3-step Tutorial, native Android Haptics bridge, quantized RLE offline saves
 */

(() => {
  const GRID = 32;
  const SAVE_KEY = 'diorama_restorer_save_v6';
  const DEVICE_KEY = 'diorama_restorer_device_uuid';
  const PENTATONIC = [523.25, 587.33, 659.25, 783.99, 880.0, 1046.5];

  const TOOL_SKINS = [
    { id: 'classic', name: 'Workshop Classic', cost: 0, accent: '#3dd9b0', spark: '#f3c66b', desc: 'Original mint-teal bristles & amber spark.' },
    { id: 'brass', name: 'Brass Craft', cost: 150, accent: '#e0b24f', spark: '#fff0b3', desc: 'Warm heirloom brass handle & golden sheen.' },
    { id: 'copper', name: 'Rose Copper', cost: 250, accent: '#e3876b', spark: '#ffd2c2', desc: 'Hand-forged copper sheen for cozy finishes.' },
    { id: 'emerald', name: 'Golden Master', cost: 400, accent: '#62f2c8', spark: '#ffd86b', desc: 'Collector edition shimmering glow.' },
  ];

  const SHELVES = [
    { id: 'shelf_vintage_garage', title: 'Vintage Garage', dioramaId: 'diorama_001', unlockCostCoins: 0, theme: 'warm_garage', desc: 'Restore a dusty 1960s coastal scooter.' },
    { id: 'shelf_old_study', title: 'Old Study', dioramaId: 'diorama_002', unlockCostCoins: 200, theme: 'library_amber', desc: 'Polish tarnished brass on an heirloom clock.' },
    { id: 'shelf_street_stalls', title: 'Street Stalls', dioramaId: 'diorama_003', unlockCostCoins: 450, theme: 'sunset_street', desc: 'Revive a nostalgic sunset roadside chai cart.' },
    { id: 'shelf_retro_cameras', title: 'Retro Cameras', dioramaId: 'diorama_004', unlockCostCoins: 600, theme: 'studio_neutral', desc: 'Free a jammed 1970s rangefinder shutter dial.' },
    { id: 'shelf_mini_temples', title: 'Mini Temples', dioramaId: 'diorama_005', unlockCostCoins: 750, theme: 'temple_morning', desc: 'Restore a carved teak arch & bronze bell.' },
    { id: 'shelf_classic_audio', title: 'Classic Audio', dioramaId: 'diorama_006', unlockCostCoins: 900, theme: 'library_amber', desc: 'Tune up a glowing mid-century tabletop radio.' },
  ];

  const DIORAMAS = {
    diorama_001: {
      id: 'diorama_001', title: 'Vintage Scooter', shelfId: 'shelf_vintage_garage', theme: 'warm_garage', completionBonusCoins: 120,
      parts: [
        { partId: 'part_chassis_body', displayName: 'Chassis Shell', stages: ['dust', 'rust', 'polish', 'paint'], initialMaskLevels: { dust: 0.9, rust: 0.7, polish: 0.05, paint: 0.2 }, cleanThreshold: 0.9, rewardCoins: 40, dependsOn: [], startsDetached: false, puzzle: null, baseColor: '#2ea89c', primerColor: '#8d877f', anchor: { x: 0, y: 8, z: 0 }, shape: 'chassis' },
        { partId: 'part_front_wheel', displayName: 'Front Wheel', stages: ['dust', 'rust'], initialMaskLevels: { dust: 0.85, rust: 0.55, polish: 0.4, paint: 1.0 }, cleanThreshold: 0.9, rewardCoins: 25, dependsOn: ['part_chassis_body'], startsDetached: true, puzzle: null, baseColor: '#363331', primerColor: '#665f59', anchor: { x: 108, y: 66, z: 0 }, shape: 'wheel' },
        { partId: 'part_engine_cover', displayName: 'Side Engine Cowling', stages: ['dust', 'rust', 'polish', 'paint'], initialMaskLevels: { dust: 0.8, rust: 0.9, polish: 0.1, paint: 0.15 }, cleanThreshold: 0.9, rewardCoins: 35, dependsOn: ['part_chassis_body'], startsDetached: true, puzzle: { puzzleId: 'puzzle_scooter_latch', title: 'Rusted Latch', holdDurationSec: 1.4, label: 'Hold to spray oil & loosen rusted cowling latch', btn: 'Hold to Spray Oil' }, baseColor: '#29968b', primerColor: '#8b8378', anchor: { x: -72, y: 20, z: 22 }, shape: 'cowling' },
        { partId: 'part_headlight', displayName: 'Chrome Headlight', stages: ['dust', 'rust', 'polish'], initialMaskLevels: { dust: 0.75, rust: 0.65, polish: 0.05, paint: 1.0 }, cleanThreshold: 0.9, rewardCoins: 30, dependsOn: ['part_chassis_body'], startsDetached: true, puzzle: null, baseColor: '#cfd8dc', primerColor: '#8a8681', anchor: { x: 86, y: -62, z: 0 }, shape: 'headlight' },
        { partId: 'part_leather_seat', displayName: 'Vintage Saddle', stages: ['dust', 'polish'], initialMaskLevels: { dust: 0.8, rust: 0.0, polish: 0.1, paint: 1.0 }, cleanThreshold: 0.9, rewardCoins: 25, dependsOn: ['part_engine_cover'], startsDetached: true, puzzle: null, baseColor: '#7a4526', primerColor: '#5c3b28', anchor: { x: -34, y: -38, z: 0 }, shape: 'seat' },
        { partId: 'part_mirror_trim', displayName: 'Side Mirror', stages: ['dust', 'polish'], initialMaskLevels: { dust: 0.9, rust: 0.0, polish: 0.0, paint: 1.0 }, cleanThreshold: 0.9, rewardCoins: 20, dependsOn: ['part_headlight'], startsDetached: true, puzzle: null, baseColor: '#b7d7e8', primerColor: '#7f8c8d', anchor: { x: 66, y: -112, z: 24 }, shape: 'mirror' },
      ],
    },
    diorama_002: {
      id: 'diorama_002', title: 'Brass Desk Clock', shelfId: 'shelf_old_study', theme: 'library_amber', completionBonusCoins: 140,
      parts: [
        { partId: 'part_wood_plinth', displayName: 'Walnut Base', stages: ['dust', 'polish'], initialMaskLevels: { dust: 0.85, rust: 0.0, polish: 0.1, paint: 1.0 }, cleanThreshold: 0.9, rewardCoins: 30, dependsOn: [], startsDetached: false, puzzle: null, baseColor: '#6f4222', primerColor: '#573c28', anchor: { x: 0, y: 78, z: 0 }, shape: 'plinth' },
        { partId: 'part_brass_housing', displayName: 'Brass Drum', stages: ['dust', 'rust', 'polish'], initialMaskLevels: { dust: 0.7, rust: 0.85, polish: 0.05, paint: 1.0 }, cleanThreshold: 0.9, rewardCoins: 40, dependsOn: ['part_wood_plinth'], startsDetached: false, puzzle: null, baseColor: '#d4a648', primerColor: '#7f6d4a', anchor: { x: 0, y: -6, z: 0 }, shape: 'clock_drum' },
        { partId: 'part_clock_dial', displayName: 'Enamel Dial', stages: ['dust', 'paint'], initialMaskLevels: { dust: 0.9, rust: 0.0, polish: 0.5, paint: 0.25 }, cleanThreshold: 0.9, rewardCoins: 35, dependsOn: ['part_brass_housing'], startsDetached: true, puzzle: null, baseColor: '#f6efe0', primerColor: '#b7ae9c', anchor: { x: 0, y: -6, z: 18 }, shape: 'clock_dial' },
        { partId: 'part_glass_bezel', displayName: 'Domed Glass', stages: ['dust', 'polish'], initialMaskLevels: { dust: 0.95, rust: 0.0, polish: 0.0, paint: 1.0 }, cleanThreshold: 0.9, rewardCoins: 30, dependsOn: ['part_clock_dial'], startsDetached: true, puzzle: null, baseColor: '#b9dce8', primerColor: '#8d9ca3', anchor: { x: 0, y: -6, z: 28 }, shape: 'clock_glass' },
        { partId: 'part_top_bell', displayName: 'Alarm Bell', stages: ['rust', 'polish'], initialMaskLevels: { dust: 0.0, rust: 0.8, polish: 0.05, paint: 1.0 }, cleanThreshold: 0.9, rewardCoins: 25, dependsOn: ['part_brass_housing'], startsDetached: true, puzzle: { puzzleId: 'puzzle_clock_pin', title: 'Seized Bell Nut', holdDurationSec: 1.2, label: 'Hold to unscrew seized brass bell nut', btn: 'Hold to Unscrew' }, baseColor: '#e0b85a', primerColor: '#8a6f3d', anchor: { x: 0, y: -88, z: 0 }, shape: 'clock_bell' },
      ],
    },
    diorama_003: {
      id: 'diorama_003', title: 'Street Chai Cart', shelfId: 'shelf_street_stalls', theme: 'sunset_street', completionBonusCoins: 160,
      parts: [
        { partId: 'part_cart_frame', displayName: 'Timber Cart Frame', stages: ['dust', 'paint'], initialMaskLevels: { dust: 0.9, rust: 0.0, polish: 0.3, paint: 0.2 }, cleanThreshold: 0.9, rewardCoins: 40, dependsOn: [], startsDetached: false, puzzle: null, baseColor: '#a35b32', primerColor: '#7a5d48', anchor: { x: 0, y: 36, z: 0 }, shape: 'cart_frame' },
        { partId: 'part_tin_canopy', displayName: 'Corrugated Canopy', stages: ['dust', 'rust', 'paint'], initialMaskLevels: { dust: 0.8, rust: 0.9, polish: 0.2, paint: 0.15 }, cleanThreshold: 0.9, rewardCoins: 45, dependsOn: ['part_cart_frame'], startsDetached: true, puzzle: { puzzleId: 'puzzle_canopy_bolt', title: 'Corroded Roof Clamp', holdDurationSec: 1.6, label: 'Hold heat gun to expand corroded roof clamp', btn: 'Hold Heat Gun' }, baseColor: '#d15a47', primerColor: '#8b6f6a', anchor: { x: 0, y: -74, z: 0 }, shape: 'canopy' },
        { partId: 'part_kettle', displayName: 'Aluminium Kettle', stages: ['dust', 'rust', 'polish'], initialMaskLevels: { dust: 0.75, rust: 0.7, polish: 0.05, paint: 1.0 }, cleanThreshold: 0.9, rewardCoins: 35, dependsOn: ['part_cart_frame'], startsDetached: true, puzzle: null, baseColor: '#cfd8dc', primerColor: '#8a8681', anchor: { x: -42, y: -12, z: 14 }, shape: 'kettle' },
        { partId: 'part_cup_rack', displayName: 'Glass Cup Rack', stages: ['dust', 'polish'], initialMaskLevels: { dust: 0.95, rust: 0.0, polish: 0.0, paint: 1.0 }, cleanThreshold: 0.9, rewardCoins: 30, dependsOn: ['part_cart_frame'], startsDetached: true, puzzle: null, baseColor: '#a8dce8', primerColor: '#869499', anchor: { x: 52, y: -6, z: 14 }, shape: 'cup_rack' },
        { partId: 'part_lantern', displayName: 'Hanging Lantern', stages: ['dust', 'rust', 'polish'], initialMaskLevels: { dust: 0.8, rust: 0.65, polish: 0.05, paint: 1.0 }, cleanThreshold: 0.9, rewardCoins: 30, dependsOn: ['part_tin_canopy'], startsDetached: true, puzzle: null, baseColor: '#f3b74f', primerColor: '#7c6540', anchor: { x: 86, y: -42, z: 22 }, shape: 'lantern' },
      ],
    },
    diorama_004: {
      id: 'diorama_004', title: 'Vintage Film Camera', shelfId: 'shelf_retro_cameras', theme: 'studio_neutral', completionBonusCoins: 180,
      parts: [
        { partId: 'part_camera_body', displayName: 'Leatherette Body', stages: ['dust', 'polish'], initialMaskLevels: { dust: 0.88, rust: 0.0, polish: 0.08, paint: 1.0 }, cleanThreshold: 0.9, rewardCoins: 35, dependsOn: [], startsDetached: false, puzzle: null, baseColor: '#2d2b2e', primerColor: '#5c585c', anchor: { x: 0, y: 12, z: 0 }, shape: 'cam_body' },
        { partId: 'part_top_plate', displayName: 'Brushed Silver Plate', stages: ['dust', 'rust', 'polish'], initialMaskLevels: { dust: 0.72, rust: 0.75, polish: 0.05, paint: 1.0 }, cleanThreshold: 0.9, rewardCoins: 40, dependsOn: ['part_camera_body'], startsDetached: false, puzzle: null, baseColor: '#d0d5da', primerColor: '#868b90', anchor: { x: 0, y: -46, z: 0 }, shape: 'cam_top' },
        { partId: 'part_lens_barrel', displayName: '50mm Lens Barrel', stages: ['dust', 'rust', 'polish'], initialMaskLevels: { dust: 0.8, rust: 0.6, polish: 0.05, paint: 1.0 }, cleanThreshold: 0.9, rewardCoins: 45, dependsOn: ['part_camera_body'], startsDetached: true, puzzle: null, baseColor: '#232629', primerColor: '#6b6f73', anchor: { x: 0, y: 14, z: 20 }, shape: 'cam_barrel' },
        { partId: 'part_lens_glass', displayName: 'Optical Front Glass', stages: ['dust', 'polish'], initialMaskLevels: { dust: 0.92, rust: 0.0, polish: 0.0, paint: 1.0 }, cleanThreshold: 0.92, rewardCoins: 35, dependsOn: ['part_lens_barrel'], startsDetached: true, puzzle: null, baseColor: '#7cc6e8', primerColor: '#7b8a91', anchor: { x: 0, y: 14, z: 32 }, shape: 'cam_glass' },
        { partId: 'part_shutter_dial', displayName: 'Shutter Speed Dial', stages: ['rust', 'polish'], initialMaskLevels: { dust: 0.0, rust: 0.85, polish: 0.05, paint: 1.0 }, cleanThreshold: 0.9, rewardCoins: 30, dependsOn: ['part_top_plate'], startsDetached: true, puzzle: { puzzleId: 'puzzle_camera_dial', title: 'Jammed Shutter Dial', holdDurationSec: 1.3, label: 'Spray micro-oil to free jammed shutter dial', btn: 'Hold to Spray Oil' }, baseColor: '#e5e9ed', primerColor: '#7f8387', anchor: { x: -64, y: -74, z: 0 }, shape: 'cam_dial' },
      ],
    },
    diorama_005: {
      id: 'diorama_005', title: 'Mini Temple Bell', shelfId: 'shelf_mini_temples', theme: 'temple_morning', completionBonusCoins: 200,
      parts: [
        { partId: 'part_stone_base', displayName: 'Carved Stone Plinth', stages: ['dust', 'paint'], initialMaskLevels: { dust: 0.9, rust: 0.0, polish: 0.25, paint: 0.2 }, cleanThreshold: 0.9, rewardCoins: 35, dependsOn: [], startsDetached: false, puzzle: null, baseColor: '#b59d84', primerColor: '#7d7063', anchor: { x: 0, y: 78, z: 0 }, shape: 'plinth' },
        { partId: 'part_arch_frame', displayName: 'Teak Arch Frame', stages: ['dust', 'polish', 'paint'], initialMaskLevels: { dust: 0.8, rust: 0.0, polish: 0.08, paint: 0.2 }, cleanThreshold: 0.9, rewardCoins: 40, dependsOn: ['part_stone_base'], startsDetached: false, puzzle: null, baseColor: '#7a3f22', primerColor: '#5c4132', anchor: { x: 0, y: -8, z: 0 }, shape: 'temple_arch' },
        { partId: 'part_bronze_bell', displayName: 'Sacred Brass Bell', stages: ['dust', 'rust', 'polish'], initialMaskLevels: { dust: 0.72, rust: 0.88, polish: 0.04, paint: 1.0 }, cleanThreshold: 0.9, rewardCoins: 50, dependsOn: ['part_arch_frame'], startsDetached: true, puzzle: { puzzleId: 'puzzle_bell_pin', title: 'Oxidized Hanging Pin', holdDurationSec: 1.5, label: 'Unscrew oxidized bronze hanging pin', btn: 'Hold to Unscrew' }, baseColor: '#d9a441', primerColor: '#7c6239', anchor: { x: 0, y: -6, z: 16 }, shape: 'temple_bell' },
        { partId: 'part_lotus_finial', displayName: 'Lotus Crown Finial', stages: ['rust', 'polish'], initialMaskLevels: { dust: 0.0, rust: 0.78, polish: 0.08, paint: 1.0 }, cleanThreshold: 0.9, rewardCoins: 35, dependsOn: ['part_bronze_bell'], startsDetached: true, puzzle: null, baseColor: '#efc463', primerColor: '#8c6f3e', anchor: { x: 0, y: -92, z: 0 }, shape: 'temple_finial' },
        { partId: 'part_oil_diya', displayName: 'Terracotta Diya Lamp', stages: ['dust', 'paint'], initialMaskLevels: { dust: 0.88, rust: 0.0, polish: 0.3, paint: 0.15 }, cleanThreshold: 0.9, rewardCoins: 30, dependsOn: ['part_stone_base'], startsDetached: true, puzzle: null, baseColor: '#c96838', primerColor: '#876351', anchor: { x: 64, y: 58, z: 22 }, shape: 'temple_diya' },
      ],
    },
    diorama_006: {
      id: 'diorama_006', title: 'Tabletop Radio', shelfId: 'shelf_classic_audio', theme: 'library_amber', completionBonusCoins: 220,
      parts: [
        { partId: 'part_radio_cabinet', displayName: 'Teak Cabinet', stages: ['dust', 'polish', 'paint'], initialMaskLevels: { dust: 0.86, rust: 0.0, polish: 0.06, paint: 0.25 }, cleanThreshold: 0.9, rewardCoins: 45, dependsOn: [], startsDetached: false, puzzle: null, baseColor: '#824b26', primerColor: '#5c412d', anchor: { x: 0, y: 20, z: 0 }, shape: 'radio_box' },
        { partId: 'part_speaker_grille', displayName: 'Woven Brass Grille', stages: ['dust', 'rust', 'polish'], initialMaskLevels: { dust: 0.82, rust: 0.72, polish: 0.05, paint: 1.0 }, cleanThreshold: 0.9, rewardCoins: 45, dependsOn: ['part_radio_cabinet'], startsDetached: true, puzzle: null, baseColor: '#d4a652', primerColor: '#7c6b4d', anchor: { x: -42, y: 22, z: 16 }, shape: 'radio_grille' },
        { partId: 'part_freq_glass', displayName: 'Illuminated Dial Glass', stages: ['dust', 'polish'], initialMaskLevels: { dust: 0.94, rust: 0.0, polish: 0.0, paint: 1.0 }, cleanThreshold: 0.92, rewardCoins: 35, dependsOn: ['part_radio_cabinet'], startsDetached: true, puzzle: null, baseColor: '#f5d98a', primerColor: '#9c9278', anchor: { x: 52, y: 2, z: 18 }, shape: 'radio_dial' },
        { partId: 'part_tuning_knob', displayName: 'Bakelite Tuning Knob', stages: ['dust', 'rust', 'polish'], initialMaskLevels: { dust: 0.75, rust: 0.8, polish: 0.08, paint: 1.0 }, cleanThreshold: 0.9, rewardCoins: 35, dependsOn: ['part_freq_glass'], startsDetached: true, puzzle: { puzzleId: 'puzzle_radio_knob', title: 'Stuck Brass Collar', holdDurationSec: 1.5, label: 'Warm stuck brass collar to free tuning knob', btn: 'Hold Heat Gun' }, baseColor: '#362e29', primerColor: '#70635a', anchor: { x: 52, y: 42, z: 24 }, shape: 'radio_knob' },
        { partId: 'part_antenna_mast', displayName: 'Telescopic Antenna', stages: ['rust', 'polish'], initialMaskLevels: { dust: 0.0, rust: 0.85, polish: 0.05, paint: 1.0 }, cleanThreshold: 0.9, rewardCoins: 30, dependsOn: ['part_radio_cabinet'], startsDetached: true, puzzle: null, baseColor: '#d8dee3', primerColor: '#7f8387', anchor: { x: 78, y: -74, z: -12 }, shape: 'radio_ant' },
      ],
    },
  };

  let profile = {
    schemaVersion: 6,
    coins: 0,
    unlockedShelfIds: ['shelf_vintage_garage'],
    ownedSkins: ['classic'],
    activeSkin: 'classic',
    lastDailyClaim: '',
    completedIds: [],
    starsByDiorama: {},
    doubledIds: [],
    tutorialDone: false,
    settings: { colorblind: false, lefty: false, audio: true, ambient: false, haptics: true },
    lang: 'en',
    feedbackLog: [],
    progressByDiorama: {},
  };

  const I18N = {
    en: {
      shelves: 'Shelves', shop: 'Shop', gallery: 'Gallery', hint: 'Hint', guide: '? Guide', feedback: 'Feedback',
      reveal: 'Reveal', progress: 'Progress', coins: 'Coins', stars: 'Stars',
      orbit: 'Orbit', brush: 'Brush', scraper: 'Scraper', polish: 'Polish', paint: 'Paint',
      tut0: 'Drag the empty background to orbit around the diorama.',
      tut1: 'Scrub dust off any part using the Soft Brush (R).',
      tut2: 'Drag a detached part from the bottom tray onto its glowing outline.',
      galleryHeading: 'Restored Workshop Gallery', fbHeading: 'Send Feedback', guideHeading: 'How to Play — Every Process',
    },
    hi: {
      shelves: 'शेल्फ', shop: 'शॉप', gallery: 'गैलरी', hint: 'हिंट', guide: '? गाइड', feedback: 'फ़ीडबैक',
      reveal: 'रिवील', progress: 'प्रोग्रेस', coins: 'सिक्के', stars: 'स्टार्स',
      orbit: 'घुमाएँ', brush: 'ब्रश', scraper: 'स्क्रैपर', polish: 'पॉलिश', paint: 'पेंट',
      tut0: 'डायोरामा को चारों तरफ घुमाने के लिए खाली जगह पर ड्रैग करें।',
      tut1: 'सॉफ्ट ब्रश (R) से किसी भी हिस्से की धूल साफ़ करें।',
      tut2: 'नीचे ट्रे से हिस्से को खींचकर चमकती आउटलाइन पर जोड़ें।',
      galleryHeading: 'मेरी रीस्टोर्ड गैलरी', fbHeading: 'फ़ीडबैक भेजें', guideHeading: 'कैसे खेलें — हर स्टेप का गाइड',
    },
  };
  const GUIDE_STEPS = [
    { id: 'orbit', img: 'guide/guide-01-orbit.png', enTitle: '1. Inspect & Orbit 360°', hiTitle: '1. चारों तरफ देखें और घुमाएँ', enDesc: 'Drag empty background space to orbit. Pinch or scroll wheel to zoom. Double-tap to re-center camera.', hiDesc: 'खाली जगह पर ड्रैग करके 360° घुमाएँ। ज़ूम करने के लिए पिंच या स्क्रॉल करें। रीसेंट करने के लिए डबल-टैप करें।' },
    { id: 'clean', img: 'guide/guide-02-clean.png', enTitle: '2. Clean 4 Surface Layers', hiTitle: '2. चारों लेयर साफ़ करें', enDesc: 'Best order: Soft Brush (R dust) → Rust Scraper (G rust) → Sponge Polish (B shine) → Paint Touch-Up (A coat).', hiDesc: 'सही क्रम: सॉफ्ट ब्रश (धूल) → स्क्रैपर (जंग) → पॉलिश (चमक) → पेंट (नया रंग)।' },
    { id: 'puzzle', img: 'guide/guide-03-puzzle.png', enTitle: '3. Unlock Seized Latches', hiTitle: '3. जाम लॉक खोलें', enDesc: 'Locked tray parts need a quick oil spray, unscrew, or heat gun hold. Press & hold until the progress bar fills.', hiDesc: 'लॉक पार्ट के लिए तेल स्प्रे, स्क्रू खोलने या हीट गन बटन को 100% भरने तक दबाए रखें।' },
    { id: 'snap', img: 'guide/guide-04-snap.png', enTitle: '4. Drag & Snap Parts', hiTitle: '4. हिस्से खींचकर जोड़ें', enDesc: 'Drag detached parts from the bottom tray onto their glowing green ghost outline. Amber means attach prerequisite first.', hiDesc: 'नीचे ट्रे से हिस्से को खींचकर चमकती हरी आउटलाइन पर छोड़ें। नारंगी आउटलाइन मतलब पहले वाला हिस्सा जोड़ें।' },
    { id: 'reveal', img: 'guide/guide-05-reveal.png', enTitle: '5. Reveal & Share 9:16 Card', hiTitle: '5. पहले/बाद रिवील और शेयर करें', enDesc: 'Slide the Before/After wipe bar, claim optional 2× bonus coins, and tap Share 9:16 for a Reels/WhatsApp card!', hiDesc: 'स्लाइडर से पहले और बाद का फ़र्क देखें, 2× सिक्के पाएँ और 9:16 कार्ड शेयर करें!' },
  ];
  function tr(key) { return (I18N[profile.lang] ?? I18N.en)[key] ?? key; }
  function applyLang() {
    $('btn-lang').textContent = profile.lang === 'hi' ? 'हि' : 'EN';
    $('btn-shelves').textContent = tr('shelves');
    $('btn-shop').textContent = tr('shop');
    $('btn-gallery').textContent = tr('gallery');
    $('btn-hint').textContent = tr('hint');
    $('btn-guide').textContent = tr('guide');
    $('btn-feedback').textContent = tr('feedback');
    $('btn-showcase').textContent = tr('reveal');
    $('gallery-heading').textContent = tr('galleryHeading');
    $('fb-heading').textContent = tr('fbHeading');
    $('guide-heading').textContent = tr('guideHeading');
    const labels = document.querySelectorAll('.stat .label');
    if (labels[0]) labels[0].textContent = tr('progress');
    if (labels[1]) labels[1].textContent = tr('coins');
    if (labels[2]) labels[2].textContent = tr('stars');
    renderTutorial();
  }

  let activeDioramaId = 'diorama_001';
  let manifest = DIORAMAS.diorama_001;
  let parts = [];
  let gameState = 'InspectOrbit';
  let activeTool = 'dust';
  let yaw = -0.32, targetYaw = -0.32, pitch = 0.2, targetPitch = 0.2, zoom = 1.1;
  let turntable = true, wipeProgress = 0, hintTimer = 0, boostRemaining = 0;
  let snapCombo = 0, lastSnapAt = 0, showcaseOpen = false, completionPendingCheck = false;
  let dragMode = null, activePaintPartId = null, draggingPart = null, cleanupDragListeners = null;
  let blockedFlash = { partId: null, timer: 0 };
  let lastPointer = { x: 0, y: 0, t: performance.now() }, lastTapAt = 0;
  const activePointers = new Map();
  let lastPinchDist = null;
  let audioCtx = null, scrubGain = null, scrubFilter = null, ambientGain = null;
  let activePuzzlePartId = null, puzzleHoldProgress = 0, puzzleHolding = false;
  let screenBoxes = new Map(), particles = [];
  let lastStageWarnAt = 0, lastHapticAt = 0, tutorialStep = 0;
  let telemetryQueue = [];

  const $ = (id) => document.getElementById(id);
  const canvas = $('scene'), ctx = canvas.getContext('2d');
  const viewportFrame = $('viewport-frame');

  function getActiveSkin() {
    return TOOL_SKINS.find((s) => s.id === profile.activeSkin) ?? TOOL_SKINS[0];
  }

  function applySkinTheme() {
    const skin = getActiveSkin();
    document.documentElement.style.setProperty('--mint', skin.accent);
  }

  function apiBase() {
    if (typeof window.DR_API_BASE === 'string' && window.DR_API_BASE) return window.DR_API_BASE.replace(/\/$/, '');
    return location.protocol === 'file:' ? '' : '';
  }

  function queueTelemetry(eventName, payload = {}) {
    telemetryQueue.push({ eventName, payload, clientTs: new Date().toISOString() });
    if (telemetryQueue.length > 25) telemetryQueue.shift();
    if (telemetryQueue.length >= 4 || eventName === 'diorama_complete' || eventName === 'showcase_replay_export') {
      flushTelemetry();
    }
  }

  async function flushTelemetry() {
    const base = apiBase();
    if (location.protocol === 'file:' && !base) return;
    if (!telemetryQueue.length) return;
    const batch = telemetryQueue.splice(0, 20);
    try {
      await fetch(`${base}/v1/telemetry/events`, {
        method: 'POST', headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ events: batch }),
      });
    } catch {
      // Offline-safe: drop silently
    }
  }

  window.addEventListener('error', (ev) => {
    queueTelemetry('perf_frame_drop', { msg: String(ev.message || '').slice(0, 120) });
  });

  function haptic(kind = 'light') {
    if (!profile.settings.haptics) return;
    const now = performance.now();
    if (kind === 'tick' && now - lastHapticAt < 90) return;
    lastHapticAt = now;
    try {
      if (window.AndroidBridge?.haptic) { window.AndroidBridge.haptic(kind); return; }
      if (navigator.vibrate) navigator.vibrate(kind === 'heavy' ? 45 : kind === 'medium' ? 24 : kind === 'error' ? [20, 40, 20] : 10);
    } catch { /* ignore */ }
  }

  function todayKey() {
    return new Date().toISOString().slice(0, 10);
  }

  function getOrCreateDeviceUuid() {
    let id = localStorage.getItem(DEVICE_KEY);
    if (!id) {
      id = 'dr_' + (crypto?.randomUUID?.() ?? Math.random().toString(36).slice(2) + Date.now());
      localStorage.setItem(DEVICE_KEY, id);
    }
    return id;
  }

  function totalStars() { return Object.values(profile.starsByDiorama).reduce((s, n) => s + (n || 0), 0); }
  function setState(next) { gameState = next; $('state-pill').textContent = next; }

  let toastTimeout = null;
  function showToast(msg, ms = 2100) {
    const t = $('hint-toast'); t.textContent = msg; t.classList.remove('hidden');
    clearTimeout(toastTimeout); toastTimeout = setTimeout(() => t.classList.add('hidden'), ms);
  }
  function warnThrottled(msg) {
    const now = performance.now();
    if (now - lastStageWarnAt > 1400) { lastStageWarnAt = now; showToast(msg, 1800); }
  }

  const TUT_STEPS = [
    { badge: 'STEP 1/3', text: 'Drag the empty background to orbit around the diorama.' },
    { badge: 'STEP 2/3', text: 'Scrub dust off any part using the Soft Brush (R).' },
    { badge: 'STEP 3/3', text: 'Drag a detached part from the bottom tray onto its glowing outline.' },
  ];
  function renderTutorial() {
    if (profile.tutorialDone || tutorialStep >= 3) { $('tutorial-banner').classList.add('hidden'); return; }
    $('tutorial-banner').classList.remove('hidden');
    $('tut-step-badge').textContent = TUT_STEPS[tutorialStep].badge;
    $('tut-text').textContent = tr(`tut${tutorialStep}`);
  }
  function advanceTutorial(expected) {
    if (profile.tutorialDone || tutorialStep !== expected) return;
    tutorialStep++;
    if (tutorialStep >= 3) {
      profile.tutorialDone = true;
      showToast('Tutorial complete! Restore & unlock all 6 shelves.');
      haptic('medium'); saveProfile();
    }
    renderTutorial();
  }

  // Audio synthesis + soft cozy ambient rain
  function ensureAudio() {
    if (!profile.settings.audio && !profile.settings.ambient) return false;
    if (!audioCtx) {
      const AC = window.AudioContext || window.webkitAudioContext;
      if (!AC) return false;
      audioCtx = new AC();
      const buf = audioCtx.createBuffer(1, audioCtx.sampleRate, audioCtx.sampleRate);
      const data = buf.getChannelData(0);
      let lastOut = 0;
      for (let i = 0; i < data.length; i++) {
        const w = Math.random() * 2 - 1;
        data[i] = w;
        lastOut = (lastOut + 0.02 * w) / 1.02;
      }
      const noise = audioCtx.createBufferSource();
      noise.buffer = buf; noise.loop = true;
      scrubFilter = audioCtx.createBiquadFilter();
      scrubFilter.type = 'bandpass'; scrubFilter.frequency.value = 900; scrubFilter.Q.value = 1.6;
      scrubGain = audioCtx.createGain(); scrubGain.gain.value = 0;
      noise.connect(scrubFilter).connect(scrubGain).connect(audioCtx.destination);
      noise.start();

      // Cozy rain / workshop ambient bed
      const rbuf = audioCtx.createBuffer(1, audioCtx.sampleRate * 2, audioCtx.sampleRate);
      const rdata = rbuf.getChannelData(0);
      let b = 0;
      for (let i = 0; i < rdata.length; i++) {
        const w = Math.random() * 2 - 1;
        b = (b + 0.04 * w) / 1.04;
        rdata[i] = b * 2.2;
      }
      const rsrc = audioCtx.createBufferSource(); rsrc.buffer = rbuf; rsrc.loop = true;
      const rlp = audioCtx.createBiquadFilter(); rlp.type = 'lowpass'; rlp.frequency.value = 420;
      ambientGain = audioCtx.createGain(); ambientGain.gain.value = profile.settings.ambient ? 0.06 : 0;
      rsrc.connect(rlp).connect(ambientGain).connect(audioCtx.destination);
      rsrc.start();
    }
    if (audioCtx.state === 'suspended') audioCtx.resume();
    if (ambientGain) ambientGain.gain.setTargetAtTime(profile.settings.ambient && !document.hidden ? 0.06 : 0, audioCtx.currentTime, 0.2);
    return true;
  }

  function updateScrubAudio(speed) {
    if (!scrubGain || !audioCtx) return;
    if (!profile.settings.audio || document.hidden || speed < 10) {
      scrubGain.gain.setTargetAtTime(0, audioCtx.currentTime, 0.03); return;
    }
    const norm = Math.min(1, speed / 950);
    const freqMap = { dust: 1600, rust: 520, polish: 2600, paint: 950 };
    scrubFilter.frequency.setTargetAtTime((freqMap[activeTool] || 1000) * (0.85 + norm * 0.6), audioCtx.currentTime, 0.03);
    scrubGain.gain.setTargetAtTime(0.02 + norm * 0.075, audioCtx.currentTime, 0.03);
  }

  function playSnapChime() {
    if (!profile.settings.audio || !ensureAudio()) return;
    const now = performance.now();
    if (now - lastSnapAt > 6000) snapCombo = 0;
    lastSnapAt = now;
    const osc = audioCtx.createOscillator(), gain = audioCtx.createGain();
    osc.type = 'triangle'; osc.frequency.setValueAtTime(PENTATONIC[snapCombo % PENTATONIC.length], audioCtx.currentTime);
    snapCombo++;
    gain.gain.setValueAtTime(0.16, audioCtx.currentTime); gain.gain.exponentialRampToValueAtTime(0.001, audioCtx.currentTime + 0.42);
    osc.connect(gain).connect(audioCtx.destination); osc.start(); osc.stop(audioCtx.currentTime + 0.45);
  }

  function playCompletionFanfare() {
    if (!profile.settings.audio || !ensureAudio()) return;
    [523.25, 659.25, 783.99, 1046.5].forEach((freq, i) => {
      const t = audioCtx.currentTime + i * 0.09;
      const osc = audioCtx.createOscillator(), gain = audioCtx.createGain();
      osc.type = 'triangle'; osc.frequency.setValueAtTime(freq, t);
      gain.gain.setValueAtTime(0.15, t); gain.gain.exponentialRampToValueAtTime(0.001, t + 0.68);
      osc.connect(gain).connect(audioCtx.destination); osc.start(t); osc.stop(t + 0.7);
    });
  }

  function playBlockedThud() {
    if (!profile.settings.audio || !ensureAudio()) return;
    const osc = audioCtx.createOscillator(), gain = audioCtx.createGain();
    osc.type = 'sine'; osc.frequency.setValueAtTime(140, audioCtx.currentTime); osc.frequency.exponentialRampToValueAtTime(68, audioCtx.currentTime + 0.16);
    gain.gain.setValueAtTime(0.14, audioCtx.currentTime); gain.gain.exponentialRampToValueAtTime(0.001, audioCtx.currentTime + 0.18);
    osc.connect(gain).connect(audioCtx.destination); osc.start(); osc.stop(audioCtx.currentTime + 0.2);
  }

  // Diorama-specific cozy signature audio flair
  function playDioramaFlair(dioramaId) {
    if (!profile.settings.audio || !ensureAudio()) return;
    const now = audioCtx.currentTime;
    if (dioramaId === 'diorama_005') {
      // Resonant Temple Bell harmonic ring
      [392, 784, 1176].forEach((f, idx) => {
        const o = audioCtx.createOscillator(), g = audioCtx.createGain();
        o.type = 'sine'; o.frequency.setValueAtTime(f, now);
        g.gain.setValueAtTime(0.12 / (idx + 1), now); g.gain.exponentialRampToValueAtTime(0.0008, now + 1.6);
        o.connect(g).connect(audioCtx.destination); o.start(now); o.stop(now + 1.65);
      });
    } else if (dioramaId === 'diorama_002') {
      // Gentle Desk Clock tick-tock
      [0, 0.26].forEach((off, i) => {
        const o = audioCtx.createOscillator(), g = audioCtx.createGain();
        o.type = 'square'; o.frequency.setValueAtTime(i === 0 ? 1100 : 880, now + off);
        g.gain.setValueAtTime(0.05, now + off); g.gain.exponentialRampToValueAtTime(0.001, now + off + 0.04);
        o.connect(g).connect(audioCtx.destination); o.start(now + off); o.stop(now + off + 0.05);
      });
    } else if (dioramaId === 'diorama_004') {
      // Crisp Film Camera shutter click
      const o = audioCtx.createOscillator(), g = audioCtx.createGain();
      o.type = 'triangle'; o.frequency.setValueAtTime(1600, now); o.frequency.exponentialRampToValueAtTime(220, now + 0.05);
      g.gain.setValueAtTime(0.12, now); g.gain.exponentialRampToValueAtTime(0.001, now + 0.06);
      o.connect(g).connect(audioCtx.destination); o.start(now); o.stop(now + 0.07);
    } else if (dioramaId === 'diorama_006') {
      // Warm Tabletop Radio tuning sweep
      const o = audioCtx.createOscillator(), g = audioCtx.createGain();
      o.type = 'sine'; o.frequency.setValueAtTime(320, now); o.frequency.exponentialRampToValueAtTime(640, now + 0.35);
      g.gain.setValueAtTime(0.08, now); g.gain.exponentialRampToValueAtTime(0.001, now + 0.45);
      o.connect(g).connect(audioCtx.destination); o.start(now); o.stop(now + 0.48);
    } else if (dioramaId === 'diorama_001') {
      // Soft Vintage Scooter rev hum
      const o = audioCtx.createOscillator(), g = audioCtx.createGain();
      o.type = 'sawtooth'; o.frequency.setValueAtTime(92, now); o.frequency.exponentialRampToValueAtTime(165, now + 0.28);
      g.gain.setValueAtTime(0.05, now); g.gain.exponentialRampToValueAtTime(0.001, now + 0.36);
      o.connect(g).connect(audioCtx.destination); o.start(now); o.stop(now + 0.38);
    }
  }

  // Mask helpers + RLE persistence
  function getChannelMean(part, ch) {
    const arr = part.mask[ch]; let sum = 0;
    for (let i = 0; i < arr.length; i++) sum += arr[i];
    return sum / arr.length;
  }
  function encodeMaskRle(arr) {
    const q = new Uint8Array(arr.length);
    for (let i = 0; i < arr.length; i++) q[i] = Math.round(arr[i] * 255);
    const out = []; let i = 0;
    while (i < q.length) { let run = 1; while (i + run < q.length && q[i + run] === q[i] && run < 255) run++; out.push(run, q[i]); i += run; }
    return out;
  }
  function decodeMaskRle(pairs, target) {
    let idx = 0;
    for (let i = 0; i + 1 < pairs.length && idx < target.length; i += 2) {
      const run = pairs[i], val = pairs[i + 1] / 255;
      for (let r = 0; r < run && idx < target.length; r++) target[idx++] = val;
    }
  }
  function getStageCompletion(part, stage) {
    const m = getChannelMean(part, stage);
    return stage === 'dust' || stage === 'rust' ? Math.max(0, Math.min(1, 1 - m)) : Math.max(0, Math.min(1, m));
  }
  function getPartProgress(part) { return part.stages.reduce((s, st) => s + getStageCompletion(part, st), 0) / part.stages.length; }
  function getOverallProgress() {
    if (!parts.length) return 0;
    return 0.78 * (parts.reduce((s, p) => s + getPartProgress(p), 0) / parts.length) + 0.22 * (parts.filter((p) => p.snapped).length / parts.length);
  }
  function isDioramaCompleted(id) { return profile.completedIds.includes(id); }

  function makePartRuntime(spec) {
    const init = spec.initialMaskLevels ?? { dust: 0.8, rust: 0.5, polish: 0.1, paint: 0.5 };
    return {
      ...spec, init, snapped: !spec.startsDetached, puzzleSolved: !spec.puzzle, settleScale: 1, rewarded: false,
      mask: {
        dust: new Float32Array(GRID * GRID).fill(init.dust ?? 0),
        rust: new Float32Array(GRID * GRID).fill(init.rust ?? 0),
        polish: new Float32Array(GRID * GRID).fill(init.polish ?? 1),
        paint: new Float32Array(GRID * GRID).fill(init.paint ?? 1),
      },
    };
  }

  function loadDiorama(dioramaId) {
    if (!DIORAMAS[dioramaId]) return;
    if (cleanupDragListeners) cleanupDragListeners();
    closePuzzle(); showcaseOpen = false; $('showcase-panel').classList.add('hidden');
    activeDioramaId = dioramaId; manifest = DIORAMAS[dioramaId];
    $('diorama-title').textContent = manifest.title;
    viewportFrame.classList.remove('theme-warm_garage', 'theme-library_amber', 'theme-sunset_street', 'theme-studio_neutral', 'theme-temple_morning');
    viewportFrame.classList.add(`theme-${manifest.theme}`);

    parts = manifest.parts.map(makePartRuntime);
    const saved = profile.progressByDiorama[dioramaId];
    if (saved) {
      for (const sp of saved) {
        const p = parts.find((x) => x.partId === sp.partId);
        if (!p) continue;
        p.snapped = Boolean(sp.snapped); p.puzzleSolved = Boolean(sp.puzzleSolved); p.rewarded = Boolean(sp.rewarded);
        if (sp.rle) ['dust', 'rust', 'polish', 'paint'].forEach((ch) => { if (sp.rle[ch]) decodeMaskRle(sp.rle[ch], p.mask[ch]); });
      }
    }
    targetYaw = -0.32; targetPitch = 0.2; zoom = 1.1; wipeProgress = 0; $('wipe-slider').value = '0';
    boostRemaining = 0; $('boost-label').textContent = 'Hyper 30s'; hintTimer = 0;
    setState('InspectOrbit'); renderInspector(); renderTray(); updateHud(); renderTutorial();
    queueTelemetry('diorama_start', { dioramaId });
  }

  function saveProfile() {
    profile.progressByDiorama[activeDioramaId] = parts.map((p) => ({
      partId: p.partId, snapped: p.snapped, puzzleSolved: p.puzzleSolved, rewarded: p.rewarded,
      rle: { dust: encodeMaskRle(p.mask.dust), rust: encodeMaskRle(p.mask.rust), polish: encodeMaskRle(p.mask.polish), paint: encodeMaskRle(p.mask.paint) },
    }));
    localStorage.setItem(SAVE_KEY, JSON.stringify(profile));
    $('sync-status').textContent = 'Saved offline';
  }

  function loadProfile() {
    const raw = localStorage.getItem(SAVE_KEY) || localStorage.getItem('diorama_restorer_save_v5');
    if (!raw) return;
    try {
      const parsed = JSON.parse(raw);
      profile = {
        ...profile, ...parsed, schemaVersion: 6,
        settings: { ...profile.settings, ...(parsed.settings ?? {}) },
        unlockedShelfIds: Array.isArray(parsed.unlockedShelfIds) ? parsed.unlockedShelfIds : ['shelf_vintage_garage'],
        ownedSkins: Array.isArray(parsed.ownedSkins) ? parsed.ownedSkins : ['classic'],
        activeSkin: parsed.activeSkin || 'classic',
        completedIds: Array.isArray(parsed.completedIds) ? parsed.completedIds : [],
        doubledIds: Array.isArray(parsed.doubledIds) ? parsed.doubledIds : [],
        starsByDiorama: parsed.starsByDiorama ?? {},
        progressByDiorama: parsed.progressByDiorama ?? {},
      };
    } catch { localStorage.removeItem(SAVE_KEY); }
  }

  function applySettingsToUi() {
    $('chk-colorblind').checked = profile.settings.colorblind;
    $('chk-lefty').checked = profile.settings.lefty;
    $('chk-audio').checked = profile.settings.audio;
    $('chk-ambient').checked = profile.settings.ambient;
    $('chk-haptics').checked = profile.settings.haptics;
    $('mob-cb').classList.toggle('active', profile.settings.colorblind);
    $('mob-lefty').classList.toggle('active', profile.settings.lefty);
    $('mob-audio').classList.toggle('active', profile.settings.audio);
    $('mob-ambient').classList.toggle('active', profile.settings.ambient);
    $('mob-haptics').classList.toggle('active', profile.settings.haptics);
    document.querySelector('.bottom-dock').classList.toggle('lefty', profile.settings.lefty);
    applySkinTheme();
  }

  function paintPart(part, normX, normY) {
    if (!['dust', 'rust', 'polish', 'paint'].includes(activeTool)) return;
    if (!part.stages.includes(activeTool)) {
      warnThrottled(`${part.displayName} doesn't need ${activeTool} (use: ${part.stages.join(' → ')})`); return;
    }
    const dustLevel = part.stages.includes('dust') ? getChannelMean(part, 'dust') : 0;
    const rustLevel = part.stages.includes('rust') ? getChannelMean(part, 'rust') : 0;
    let eff = 1.0;
    if ((activeTool === 'polish' || activeTool === 'paint') && (dustLevel > 0.35 || rustLevel > 0.35)) {
      eff = 0.25; warnThrottled('Clear dust & rust first for full polish/paint effect!');
    } else if (activeTool === 'rust' && dustLevel > 0.45) {
      eff = 0.45; warnThrottled('Brush off loose dust first for faster scraping');
    }
    const arr = part.mask[activeTool];
    const target = activeTool === 'dust' || activeTool === 'rust' ? 0 : 1;
    const cx = Math.round(normX * (GRID - 1)), cy = Math.round(normY * (GRID - 1));
    const radius = boostRemaining > 0 ? 11 : 6;
    const step = (boostRemaining > 0 ? 0.55 : 0.28) * eff;
    for (let y = Math.max(0, cy - radius); y <= Math.min(GRID - 1, cy + radius); y++) {
      for (let x = Math.max(0, cx - radius); x <= Math.min(GRID - 1, cx + radius); x++) {
        const d = Math.hypot(x - cx, y - cy); if (d > radius) continue;
        const idx = y * GRID + x;
        arr[idx] = arr[idx] + (target - arr[idx]) * Math.min(1, step * (1 - d / (radius + 0.01)) * 1.35);
      }
    }
    haptic('tick');
    if (activeTool === 'dust' && getStageCompletion(part, 'dust') > 0.25) advanceTutorial(1);
    if (!part.rewarded && getPartProgress(part) >= (part.cleanThreshold ?? 0.9)) {
      part.rewarded = true; profile.coins += part.rewardCoins;
      playSnapChime(); haptic('medium');
      showToast(`${part.displayName} restored! +${part.rewardCoins} coins`);
      spawnBurst(screenBoxes.get(part.partId)); saveProfile();
    }
    completionPendingCheck = true;
  }

  function spawnBurst(box) {
    if (!box) return;
    const skin = getActiveSkin();
    for (let i = 0; i < 16; i++) {
      const ang = (Math.PI * 2 * i) / 16 + Math.random() * 0.2, spd = 45 + Math.random() * 95;
      particles.push({
        x: box.cx, y: box.cy, vx: Math.cos(ang) * spd, vy: Math.sin(ang) * spd - 20,
        life: 0.7 + Math.random() * 0.35, maxLife: 1.0,
        color: i % 2 === 0 ? skin.accent : skin.spark,
      });
    }
  }

  function checkCompletion() {
    if (parts.every((p) => p.snapped) && parts.every((p) => getPartProgress(p) >= (p.cleanThreshold ?? 0.9)) && !isDioramaCompleted(activeDioramaId)) {
      profile.completedIds.push(activeDioramaId);
      profile.starsByDiorama[activeDioramaId] = 3;
      profile.coins += manifest.completionBonusCoins;
      playCompletionFanfare(); setTimeout(() => playDioramaFlair(activeDioramaId), 420);
      haptic('heavy'); openShowcase(true); updateHud(); saveProfile();
      queueTelemetry('diorama_complete', { dioramaId: activeDioramaId });
      syncToBackendIfAvailable('diorama_complete');
    }
  }

  // Projection & shape renderer for all 6 dioramas
  function project(pt, w, h) {
    const cosY = Math.cos(yaw), sinY = Math.sin(yaw);
    const x1 = pt.x * cosY - pt.z * sinY, z1 = pt.x * sinY + pt.z * cosY;
    const cosP = Math.cos(pitch), sinP = Math.sin(pitch);
    const y2 = pt.y * cosP - z1 * sinP, z2 = pt.y * sinP + z1 * cosP;
    const scale = (560 * zoom) / Math.max(120, 420 + z2);
    return { x: w / 2 + x1 * scale, y: h / 2 + y2 * scale - 6, scale, z: z2 };
  }
  function blendColor(hexA, hexB, t) {
    const a = parseInt(hexA.slice(1), 16), b = parseInt(hexB.slice(1), 16);
    const r = Math.round(((a >> 16) & 255) * (1 - t) + ((b >> 16) & 255) * t);
    const g = Math.round(((a >> 8) & 255) * (1 - t) + ((b >> 8) & 255) * t);
    const bl = Math.round((a & 255) * (1 - t) + (b & 255) * t);
    return `rgb(${r},${g},${bl})`;
  }
  function lerp(a, b, t) { return a + (b - a) * t; }
  function getEffectiveColor(part, forceBefore = false) {
    const dust = forceBefore ? (part.init.dust ?? 0) : showcaseOpen ? lerp(getChannelMean(part, 'dust'), part.init.dust ?? 0, wipeProgress) : getChannelMean(part, 'dust');
    const rust = forceBefore ? (part.init.rust ?? 0) : showcaseOpen ? lerp(getChannelMean(part, 'rust'), part.init.rust ?? 0, wipeProgress) : getChannelMean(part, 'rust');
    const polish = forceBefore ? (part.init.polish ?? 1) : showcaseOpen ? lerp(getChannelMean(part, 'polish'), part.init.polish ?? 1, wipeProgress) : getChannelMean(part, 'polish');
    const paint = forceBefore ? (part.init.paint ?? 1) : showcaseOpen ? lerp(getChannelMean(part, 'paint'), part.init.paint ?? 1, wipeProgress) : getChannelMean(part, 'paint');
    let col = blendColor(part.primerColor, part.baseColor, paint);
    col = blendColor(col, '#7d391e', Math.min(1, rust * 1.05));
    col = blendColor(col, '#c2b49d', Math.min(0.88, dust * 0.92));
    return { col, dust, rust, polish };
  }
  function rrect(c, x, y, w, h, r) {
    c.beginPath(); c.moveTo(x + r, y); c.arcTo(x + w, y, x + w, y + h, r); c.arcTo(x + w, y + h, x, y + h, r);
    c.arcTo(x, y + h, x, y, r); c.arcTo(x, y, x + w, y, r); c.closePath();
  }

  function drawPartShapeOn(c, part, p, s, isGhost = false, ghostColor = 'rgba(61,217,176,0.48)', forceBefore = false) {
    const yawFactor = Math.max(0.45, Math.abs(Math.cos(yaw)));
    const round = ['wheel', 'clock_drum', 'clock_dial', 'clock_glass', 'cam_barrel', 'cam_glass'].includes(part.shape);
    const xScale = round ? 1 : lerp(0.58, 1, yawFactor);
    c.save(); c.translate(p.x, p.y); c.scale(s * part.settleScale * xScale, s * part.settleScale);
    const { col, dust, rust, polish } = getEffectiveColor(part, forceBefore);
    c.fillStyle = isGhost ? ghostColor : col;
    c.strokeStyle = isGhost ? getActiveSkin().accent : 'rgba(20,16,12,0.55)';
    c.lineWidth = isGhost ? 2.5 : 2;
    if (isGhost) c.setLineDash([7, 5]);
    let rx = 38, ry = 38;

    switch (part.shape) {
      case 'chassis':
        c.beginPath(); c.moveTo(-110, 42); c.quadraticCurveTo(-118, -18, -50, -24); c.lineTo(-10, -20); c.lineTo(14, 34); c.lineTo(64, 34);
        c.quadraticCurveTo(86, -42, 74, -84); c.lineTo(96, -80); c.quadraticCurveTo(116, -20, 96, 52); c.lineTo(-98, 52); c.closePath();
        c.fill(); c.stroke();
        if (!isGhost) {
          c.fillStyle = '#262321'; c.beginPath(); c.arc(-82, 58, 30, 0, Math.PI * 2); c.fill();
          c.fillStyle = '#b9c0c4'; c.beginPath(); c.arc(-82, 58, 12, 0, Math.PI * 2); c.fill();
          if (polish > 0.35 && dust < 0.4 && rust < 0.4) {
            c.strokeStyle = `rgba(255,255,255,${(polish * 0.55).toFixed(2)})`; c.lineWidth = 4;
            c.beginPath(); c.moveTo(-78, -12); c.quadraticCurveTo(-40, -16, -12, 6); c.stroke();
          }
        }
        rx = 112; ry = 72; break;
      case 'wheel': c.beginPath(); c.arc(0, 0, 34, 0, Math.PI * 2); c.fill(); c.stroke(); if (!isGhost) { c.fillStyle = '#c5ccd1'; c.beginPath(); c.arc(0, 0, 14, 0, Math.PI * 2); c.fill(); } rx = 38; ry = 38; break;
      case 'cowling': c.beginPath(); c.ellipse(0, 0, 50, 26, -0.06, 0, Math.PI * 2); c.fill(); c.stroke(); rx = 52; ry = 28; break;
      case 'headlight': c.beginPath(); c.arc(0, 0, 22, 0, Math.PI * 2); c.fill(); c.stroke(); if (!isGhost) { c.fillStyle = polish > 0.45 ? '#fff7d6' : '#c9c2ad'; c.beginPath(); c.arc(6, 0, 12, 0, Math.PI * 2); c.fill(); } rx = 26; ry = 26; break;
      case 'seat': rrect(c, -44, -14, 88, 26, 12); c.fill(); c.stroke(); rx = 46; ry = 18; break;
      case 'mirror': c.beginPath(); c.moveTo(-8, 22); c.lineTo(0, 0); c.stroke(); c.beginPath(); c.ellipse(2, -8, 16, 11, -0.25, 0, Math.PI * 2); c.fill(); c.stroke(); rx = 22; ry = 24; break;
      case 'plinth': rrect(c, -96, -18, 192, 34, 8); c.fill(); c.stroke(); rx = 98; ry = 22; break;
      case 'clock_drum': c.beginPath(); c.arc(0, 0, 68, 0, Math.PI * 2); c.fill(); c.stroke(); rx = 70; ry = 70; break;
      case 'clock_dial': c.beginPath(); c.arc(0, 0, 52, 0, Math.PI * 2); c.fill(); c.stroke(); if (!isGhost) { c.strokeStyle = '#2d241c'; c.lineWidth = 3; for (let i = 0; i < 12; i++) { const a = (Math.PI * 2 * i) / 12; c.beginPath(); c.moveTo(Math.cos(a) * 41, Math.sin(a) * 41); c.lineTo(Math.cos(a) * 47, Math.sin(a) * 47); c.stroke(); } c.lineWidth = 4; c.beginPath(); c.moveTo(0, 0); c.lineTo(0, -28); c.moveTo(0, 0); c.lineTo(22, 8); c.stroke(); } rx = 54; ry = 54; break;
      case 'clock_glass': c.globalAlpha = isGhost ? 0.55 : 0.38; c.beginPath(); c.arc(0, 0, 54, 0, Math.PI * 2); c.fill(); c.stroke(); c.globalAlpha = 1; rx = 56; ry = 56; break;
      case 'clock_bell': c.beginPath(); c.arc(0, 8, 28, Math.PI, 0); c.closePath(); c.fill(); c.stroke(); rx = 32; ry = 28; break;
      case 'cart_frame': rrect(c, -94, -22, 188, 66, 6); c.fill(); c.stroke(); if (!isGhost) { c.strokeStyle = '#5a3a22'; c.lineWidth = 6; c.beginPath(); c.moveTo(-84, -22); c.lineTo(-84, -104); c.moveTo(84, -22); c.lineTo(84, -104); c.stroke(); c.fillStyle = '#262321'; c.beginPath(); c.arc(-62, 54, 24, 0, Math.PI * 2); c.arc(62, 54, 24, 0, Math.PI * 2); c.fill(); } rx = 98; ry = 60; break;
      case 'canopy': c.beginPath(); c.moveTo(-116, 12); c.lineTo(-96, -24); c.lineTo(96, -24); c.lineTo(116, 12); c.closePath(); c.fill(); c.stroke(); rx = 116; ry = 26; break;
      case 'kettle': c.beginPath(); c.arc(0, 6, 26, 0, Math.PI * 2); c.fill(); c.stroke(); c.beginPath(); c.moveTo(22, 2); c.lineTo(38, -14); c.lineWidth = 6; c.stroke(); rx = 36; ry = 32; break;
      case 'cup_rack': rrect(c, -30, -16, 60, 32, 4); c.fill(); c.stroke(); rx = 34; ry = 22; break;
      case 'lantern': c.beginPath(); c.moveTo(0, -24); c.lineTo(0, -12); c.stroke(); rrect(c, -14, -12, 28, 30, 8); c.fill(); c.stroke(); rx = 20; ry = 26; break;
      // Camera
      case 'cam_body': rrect(c, -96, -46, 192, 96, 12); c.fill(); c.stroke(); rx = 98; ry = 50; break;
      case 'cam_top': rrect(c, -94, -16, 188, 32, 8); c.fill(); c.stroke(); if (!isGhost) { c.fillStyle = '#c8cfd6'; c.beginPath(); c.moveTo(-26, -16); c.lineTo(-14, -36); c.lineTo(14, -36); c.lineTo(26, -16); c.closePath(); c.fill(); c.stroke(); } rx = 96; ry = 28; break;
      case 'cam_barrel': c.beginPath(); c.arc(0, 0, 44, 0, Math.PI * 2); c.fill(); c.stroke(); rx = 46; ry = 46; break;
      case 'cam_glass': c.beginPath(); c.arc(0, 0, 28, 0, Math.PI * 2); c.fill(); c.stroke(); if (!isGhost && polish > 0.3) { c.strokeStyle = 'rgba(255,255,255,0.7)'; c.lineWidth = 4; c.beginPath(); c.arc(0, 0, 18, -2.5, -1.6); c.stroke(); } rx = 30; ry = 30; break;
      case 'cam_dial': rrect(c, -22, -14, 44, 24, 6); c.fill(); c.stroke(); rx = 24; ry = 18; break;
      // Temple
      case 'temple_arch': if (!isGhost) { c.lineWidth = 14; c.strokeStyle = col; c.beginPath(); c.moveTo(-72, 74); c.lineTo(-72, -56); c.lineTo(72, -56); c.lineTo(72, 74); c.stroke(); c.lineWidth = 6; c.strokeStyle = '#3c1e0f'; c.stroke(); } else { rrect(c, -78, -64, 156, 138, 10); c.fill(); c.stroke(); } rx = 82; ry = 74; break;
      case 'temple_bell': c.beginPath(); c.moveTo(-22, -40); c.quadraticCurveTo(-42, 16, -46, 42); c.lineTo(46, 42); c.quadraticCurveTo(42, 16, 22, -40); c.closePath(); c.fill(); c.stroke(); if (!isGhost) { c.fillStyle = '#5c3f18'; c.beginPath(); c.arc(0, 44, 9, 0, Math.PI * 2); c.fill(); } rx = 48; ry = 48; break;
      case 'temple_finial': c.beginPath(); c.moveTo(0, -28); c.lineTo(22, 10); c.lineTo(-22, 10); c.closePath(); c.fill(); c.stroke(); rx = 24; ry = 24; break;
      case 'temple_diya': c.beginPath(); c.arc(0, 0, 22, 0, Math.PI); c.closePath(); c.fill(); c.stroke(); if (!isGhost) { c.fillStyle = '#ffcf5c'; c.beginPath(); c.ellipse(0, -10, 6, 11, 0, 0, Math.PI * 2); c.fill(); } rx = 24; ry = 20; break;
      // Radio
      case 'radio_box': rrect(c, -104, -56, 208, 112, 14); c.fill(); c.stroke(); rx = 106; ry = 58; break;
      case 'radio_grille': rrect(c, -48, -38, 96, 76, 6); c.fill(); c.stroke(); if (!isGhost) { c.strokeStyle = 'rgba(40,26,12,0.45)'; c.lineWidth = 2; for (let y = -30; y <= 30; y += 10) { c.beginPath(); c.moveTo(-44, y); c.lineTo(44, y); c.stroke(); } } rx = 50; ry = 40; break;
      case 'radio_dial': rrect(c, -38, -20, 76, 40, 6); c.fill(); c.stroke(); if (!isGhost) { c.strokeStyle = '#d14c38'; c.lineWidth = 3; c.beginPath(); c.moveTo(4, -16); c.lineTo(4, 16); c.stroke(); } rx = 40; ry = 22; break;
      case 'radio_knob': c.beginPath(); c.arc(0, 0, 18, 0, Math.PI * 2); c.fill(); c.stroke(); if (!isGhost) { c.strokeStyle = '#d6c5ad'; c.lineWidth = 3; c.beginPath(); c.moveTo(0, 0); c.lineTo(10, -10); c.stroke(); } rx = 20; ry = 20; break;
      case 'radio_ant': c.beginPath(); c.moveTo(-8, 42); c.lineTo(10, -48); c.lineWidth = 5; c.stroke(); c.beginPath(); c.arc(10, -50, 5, 0, Math.PI * 2); c.fill(); rx = 16; ry = 48; break;
    }
    c.restore();
    return { rx: rx * s * xScale, ry: ry * s, xScale };
  }

  function drawOverlayHint(part, box) {
    if (getPartProgress(part) >= (part.cleanThreshold ?? 0.9) || hintTimer <= 0) return;
    ctx.save();
    const pulse = 0.4 + 0.5 * Math.sin(performance.now() * 0.012);
    ctx.strokeStyle = getActiveSkin().accent; ctx.globalAlpha = pulse; ctx.lineWidth = 3;
    ctx.beginPath(); ctx.ellipse(box.cx, box.cy, box.rx * 0.92, box.ry * 0.92, 0, 0, Math.PI * 2); ctx.stroke();
    if (profile.settings.colorblind) {
      ctx.clip(); ctx.lineWidth = 2;
      for (let d = -box.rx * 2; d < box.rx * 2; d += 12) { ctx.beginPath(); ctx.moveTo(box.cx + d, box.cy - box.ry); ctx.lineTo(box.cx + d + box.ry, box.cy + box.ry); ctx.stroke(); }
    }
    ctx.restore();
  }

  // 9:16 Share Card Generator (Android Share Sheet + Browser Download)
  function exportShareCard() {
    const oc = document.createElement('canvas'); oc.width = 720; oc.height = 1280;
    const g = oc.getContext('2d');
    const bg = g.createLinearGradient(0, 0, 0, 1280);
    bg.addColorStop(0, '#2a2018'); bg.addColorStop(0.5, '#191512'); bg.addColorStop(1, '#120f0d');
    g.fillStyle = bg; g.fillRect(0, 0, 720, 1280);

    g.fillStyle = getActiveSkin().accent; g.font = 'bold 24px Segoe UI, sans-serif'; g.textAlign = 'center';
    g.fillText('DIORAMA RESTORER · BEFORE / AFTER', 360, 86);
    g.fillStyle = '#f3ede4'; g.font = 'bold 46px Segoe UI, sans-serif';
    g.fillText(manifest.title, 360, 144);

    // BEFORE box
    rrect(g, 60, 190, 600, 400, 24); g.fillStyle = '#241d17'; g.fill(); g.strokeStyle = '#5a4636'; g.lineWidth = 3; g.stroke();
    g.fillStyle = '#f3a64b'; g.font = 'bold 20px Segoe UI, sans-serif'; g.fillText('BEFORE', 360, 230);
    const savedYaw = yaw, savedPitch = pitch, savedZoom = zoom;
    yaw = -0.32; pitch = 0.18; zoom = 0.9;
    parts.forEach((p) => { const pt = project(p.anchor, 720, 780); drawPartShapeOn(g, p, pt, pt.scale, false, '', true); });

    // AFTER box
    rrect(g, 60, 620, 600, 420, 24); g.fillStyle = '#1f2826'; g.fill(); g.strokeStyle = getActiveSkin().accent; g.lineWidth = 3; g.stroke();
    g.fillStyle = getActiveSkin().accent; g.font = 'bold 20px Segoe UI, sans-serif'; g.fillText('AFTER', 360, 660);
    parts.forEach((p) => { const pt = project(p.anchor, 720, 1660); drawPartShapeOn(g, p, pt, pt.scale, false, '', false); });
    yaw = savedYaw; pitch = savedPitch; zoom = savedZoom;

    g.fillStyle = '#f3a64b'; g.font = 'bold 48px Segoe UI, sans-serif';
    g.fillText(isDioramaCompleted(activeDioramaId) ? '★ ★ ★' : `${Math.round(getOverallProgress() * 100)}%`, 360, 1126);
    g.fillStyle = '#b0a496'; g.font = '22px Segoe UI, sans-serif';
    g.fillText('Clean dust. Scrape rust. Polish to shine.', 360, 1180);

    const dataUrl = oc.toDataURL('image/png');
    queueTelemetry('showcase_replay_export', { dioramaId: activeDioramaId, aspectRatio: '9:16' });
    if (window.AndroidBridge?.shareImage) {
      window.AndroidBridge.shareImage(dataUrl.split(',')[1], `${manifest.title} — Diorama Restorer`);
      showToast('Opening Android Share Sheet...');
    } else {
      const a = document.createElement('a'); a.href = dataUrl; a.download = `${manifest.id}-reveal-9x16.png`; a.click();
      showToast('9:16 Reveal Card downloaded!');
    }
  }

  let prevTime = performance.now();
  function frame(now) {
    const dt = Math.min(0.05, (now - prevTime) / 1000); prevTime = now;
    if (showcaseOpen && turntable) targetYaw += dt * 0.65;
    yaw += (targetYaw - yaw) * Math.min(1, dt * 10); pitch += (targetPitch - pitch) * Math.min(1, dt * 10);
    if (hintTimer > 0) hintTimer = Math.max(0, hintTimer - dt);
    if (blockedFlash.timer > 0) blockedFlash.timer = Math.max(0, blockedFlash.timer - dt);
    if (boostRemaining > 0) { boostRemaining = Math.max(0, boostRemaining - dt); $('boost-label').textContent = boostRemaining > 0 ? `Hyper ${Math.ceil(boostRemaining)}s` : 'Hyper 30s'; }
    if (puzzleHolding && activePuzzlePartId) {
      const p = parts.find((x) => x.partId === activePuzzlePartId);
      if (p) {
        puzzleHoldProgress = Math.min(1, puzzleHoldProgress + dt / (p.puzzle.holdDurationSec ?? 1.4));
        $('puzzle-fill').style.width = `${Math.round(puzzleHoldProgress * 100)}%`; haptic('tick');
        if (puzzleHoldProgress >= 1) {
          p.puzzleSolved = true; puzzleHolding = false; activePuzzlePartId = null;
          $('puzzle-overlay').classList.add('hidden'); playSnapChime(); haptic('medium');
          showToast(`${p.displayName} unlocked! Drag it to snap.`);
          queueTelemetry('micro_puzzle_complete', { puzzleId: p.puzzle.puzzleId });
          setState('PartAssembly'); renderTray(); renderInspector(); saveProfile();
        }
      }
    }

    const dpr = window.devicePixelRatio || 1, w = canvas.clientWidth, h = canvas.clientHeight;
    if (canvas.width !== Math.round(w * dpr) || canvas.height !== Math.round(h * dpr)) { canvas.width = Math.round(w * dpr); canvas.height = Math.round(h * dpr); }
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0); ctx.clearRect(0, 0, w, h);

    const plinth = project({ x: 0, y: 98, z: 0 }, w, h);
    ctx.save();
    const grad = ctx.createRadialGradient(plinth.x, plinth.y, 18, plinth.x, plinth.y, 210 * zoom);
    grad.addColorStop(0, 'rgba(0,0,0,0.52)'); grad.addColorStop(1, 'rgba(0,0,0,0)');
    ctx.fillStyle = grad; ctx.beginPath(); ctx.ellipse(plinth.x, plinth.y, 210 * zoom, 42 * zoom, 0, 0, Math.PI * 2); ctx.fill(); ctx.restore();

    const ordered = parts.map((part) => ({ part, p: project(part.anchor, w, h) })).sort((a, b) => b.p.z - a.p.z);
    screenBoxes.clear();
    for (const { part, p } of ordered) {
      part.settleScale += (1 - part.settleScale) * Math.min(1, dt * 12);
      if (part.snapped) {
        const size = drawPartShapeOn(ctx, part, p, p.scale, false);
        const box = { cx: p.x, cy: p.y, rx: size.rx, ry: size.ry, z: p.z, s: p.scale, xScale: size.xScale };
        screenBoxes.set(part.partId, box); drawOverlayHint(part, box);
      } else {
        const showGhost = (draggingPart?.partId === part.partId) || (blockedFlash.partId === part.partId && blockedFlash.timer > 0) || hintTimer > 0 || (!profile.tutorialDone && tutorialStep === 2 && areDepsMet(part));
        if (showGhost) {
          const col = (blockedFlash.partId === part.partId && blockedFlash.timer > 0) || !areDepsMet(part) ? 'rgba(243,166,75,0.45)' : 'rgba(61,217,176,0.44)';
          drawPartShapeOn(ctx, part, p, p.scale, true, col);
          screenBoxes.set(part.partId, { cx: p.x, cy: p.y, rx: 40 * p.scale, ry: 40 * p.scale, z: p.z, s: p.scale, xScale: 1 });
        }
      }
    }
    if (draggingPart) { const pObj = parts.find((x) => x.partId === draggingPart.partId); if (pObj) drawPartShapeOn(ctx, pObj, { x: draggingPart.x, y: draggingPart.y }, 1.12, false); }
    if (showcaseOpen && wipeProgress > 0.01 && wipeProgress < 0.99) {
      const lx = w * wipeProgress; ctx.save(); ctx.strokeStyle = getActiveSkin().accent; ctx.lineWidth = 2; ctx.beginPath(); ctx.moveTo(lx, 0); ctx.lineTo(lx, h); ctx.stroke(); ctx.restore();
    }
    for (let i = particles.length - 1; i >= 0; i--) {
      const pt = particles[i]; pt.x += pt.vx * dt; pt.y += pt.vy * dt; pt.vy += 150 * dt; pt.life -= dt;
      if (pt.life <= 0) { particles.splice(i, 1); continue; }
      ctx.fillStyle = pt.color; ctx.globalAlpha = Math.max(0, pt.life / pt.maxLife); ctx.beginPath(); ctx.arc(pt.x, pt.y, 4, 0, Math.PI * 2); ctx.fill(); ctx.globalAlpha = 1;
    }
    requestAnimationFrame(frame);
  }

  function areDepsMet(part) { return (part.dependsOn ?? []).every((id) => parts.find((p) => p.partId === id)?.snapped); }
  function hitTestPart(x, y) {
    let best = null;
    for (const part of parts) {
      if (!part.snapped) continue;
      const box = screenBoxes.get(part.partId); if (!box) continue;
      let hit = false;
      if (part.shape === 'chassis') {
        const lx = (x - box.cx) / (box.s * box.xScale), ly = (y - box.cy) / box.s;
        hit = (lx >= -115 && lx <= 18 && ly >= -24 && ly <= 58) || (lx >= -20 && lx <= 102 && ly >= 26 && ly <= 56) || (lx >= 58 && lx <= 106 && ly >= -86 && ly <= 54) || Math.hypot(lx + 82, ly - 58) <= 32;
      } else { const dx = (x - box.cx) / box.rx, dy = (y - box.cy) / box.ry; hit = dx * dx + dy * dy <= 1.0; }
      if (hit && (!best || box.z < best.box.z)) best = { part, box };
    }
    return best;
  }
  function getCanvasPos(ev) { const r = canvas.getBoundingClientRect(); return { x: ev.clientX - r.left, y: ev.clientY - r.top }; }
  function resetCamera() { targetYaw = -0.32; targetPitch = 0.2; zoom = 1.1; showToast('Camera centered'); }

  canvas.addEventListener('pointerdown', (ev) => {
    canvas.setPointerCapture(ev.pointerId); const pos = getCanvasPos(ev); activePointers.set(ev.pointerId, pos);
    if (activePointers.size === 2) { const pts = Array.from(activePointers.values()); lastPinchDist = Math.hypot(pts[0].x - pts[1].x, pts[0].y - pts[1].y); dragMode = 'pinch'; activePaintPartId = null; return; }
    lastPointer = { x: pos.x, y: pos.y, t: performance.now() }; ensureAudio();
    if (activeTool !== 'orbit' && !showcaseOpen) {
      const hit = hitTestPart(pos.x, pos.y);
      if (hit) {
        dragMode = 'paint'; activePaintPartId = hit.part.partId; setState('SurfaceRestoration');
        paintPart(hit.part, Math.max(0, Math.min(1, (pos.x - (hit.box.cx - hit.box.rx)) / (hit.box.rx * 2))), Math.max(0, Math.min(1, (pos.y - (hit.box.cy - hit.box.ry)) / (hit.box.ry * 2))));
        updateHud(); return;
      }
    }
    const now = performance.now(); if (now - lastTapAt < 300) { resetCamera(); lastTapAt = 0; } else lastTapAt = now;
    dragMode = 'orbit'; if (!showcaseOpen) setState('InspectOrbit');
  });

  canvas.addEventListener('pointermove', (ev) => {
    if (!activePointers.has(ev.pointerId)) return;
    const pos = getCanvasPos(ev); activePointers.set(ev.pointerId, pos);
    if (dragMode === 'pinch' && activePointers.size >= 2) {
      const pts = Array.from(activePointers.values()), dist = Math.hypot(pts[0].x - pts[1].x, pts[0].y - pts[1].y);
      if (lastPinchDist !== null) zoom = Math.max(0.75, Math.min(1.85, zoom + (dist - lastPinchDist) * 0.004));
      lastPinchDist = dist; return;
    }
    if (!dragMode) return;
    const now = performance.now(), dt = Math.max(0.008, (now - lastPointer.t) / 1000);
    const dx = pos.x - lastPointer.x, dy = pos.y - lastPointer.y, speed = Math.hypot(dx, dy) / dt;
    lastPointer = { x: pos.x, y: pos.y, t: now };
    if (dragMode === 'orbit') {
      targetYaw += dx * 0.0085; targetPitch = Math.max(-0.55, Math.min(0.85, targetPitch + dy * 0.0065));
      if (Math.hypot(dx, dy) > 3) advanceTutorial(0); updateScrubAudio(0);
    } else if (dragMode === 'paint' && activePaintPartId) {
      const part = parts.find((p) => p.partId === activePaintPartId), box = screenBoxes.get(activePaintPartId);
      if (part && box) {
        paintPart(part, Math.max(0, Math.min(1, (pos.x - (box.cx - box.rx)) / (box.rx * 2))), Math.max(0, Math.min(1, (pos.y - (box.cy - box.ry)) / (box.ry * 2))));
        updateScrubAudio(speed); updateHud(); renderInspector();
      }
    }
  });

  function endCanvas(ev) {
    if (ev?.pointerId !== undefined) activePointers.delete(ev.pointerId);
    if (activePointers.size < 2) lastPinchDist = null;
    if (dragMode === 'paint') { saveProfile(); if (completionPendingCheck) { completionPendingCheck = false; checkCompletion(); } }
    if (activePointers.size === 0) { dragMode = null; activePaintPartId = null; updateScrubAudio(0); }
  }
  window.addEventListener('pointerup', endCanvas); window.addEventListener('pointercancel', endCanvas);
  window.addEventListener('blur', () => { puzzleHolding = false; activePointers.clear(); lastPinchDist = null; dragMode = null; activePaintPartId = null; updateScrubAudio(0); if (cleanupDragListeners) cleanupDragListeners(); });
  document.addEventListener('visibilitychange', () => {
    if (document.hidden) { puzzleHolding = false; updateScrubAudio(0); if (ambientGain && audioCtx) ambientGain.gain.setTargetAtTime(0, audioCtx.currentTime, 0.05); if (audioCtx?.state === 'running') audioCtx.suspend(); flushTelemetry(); }
    else if (profile.settings.ambient && audioCtx) { audioCtx.resume(); ambientGain?.gain.setTargetAtTime(0.06, audioCtx.currentTime, 0.2); }
  });
  canvas.addEventListener('wheel', (ev) => { ev.preventDefault(); zoom = Math.max(0.75, Math.min(1.85, zoom - ev.deltaY * 0.0008)); }, { passive: false });

  function startPartDrag(part, startEv) {
    if (!areDepsMet(part)) {
      blockedFlash = { partId: part.partId, timer: 1.5 }; playBlockedThud(); haptic('error');
      const missing = part.dependsOn.filter((d) => !parts.find((x) => x.partId === d)?.snapped).map((d) => parts.find((x) => x.partId === d)?.displayName).join(', ');
      showToast(`Attach ${missing} first!`); return;
    }
    if (!part.puzzleSolved) {
      activePuzzlePartId = part.partId; puzzleHoldProgress = 0; $('puzzle-fill').style.width = '0%';
      $('puzzle-title').textContent = part.puzzle.title || 'Seized Latch'; $('puzzle-label').textContent = part.puzzle.label;
      $('btn-puzzle-hold').textContent = part.puzzle.btn || 'Hold to Unlock'; $('puzzle-overlay').classList.remove('hidden'); setState('MicroPuzzle'); return;
    }
    if (cleanupDragListeners) cleanupDragListeners();
    setState('PartAssembly'); const r = canvas.getBoundingClientRect();
    draggingPart = { partId: part.partId, x: startEv.clientX - r.left, y: startEv.clientY - r.top };
    const move = (e) => { if (draggingPart) { draggingPart.x = e.clientX - r.left; draggingPart.y = e.clientY - r.top; } };
    const cleanup = () => { window.removeEventListener('pointermove', move); window.removeEventListener('pointerup', up); window.removeEventListener('pointercancel', cleanup); cleanupDragListeners = null; draggingPart = null; };
    const up = () => {
      const cand = draggingPart; cleanup(); if (!cand) return;
      const target = project(part.anchor, canvas.clientWidth, canvas.clientHeight);
      if (Math.hypot(cand.x - target.x, cand.y - target.y) <= 98) {
        part.snapped = true; part.settleScale = 1.24; playSnapChime(); haptic('medium'); spawnBurst({ cx: target.x, cy: target.y });
        advanceTutorial(2); queueTelemetry('part_snapped', { dioramaId: activeDioramaId, partId: part.partId });
        showToast(`${part.displayName} snapped!`); renderTray(); renderInspector(); updateHud(); saveProfile(); checkCompletion();
      } else showToast('Drag closer to the glowing ghost outline');
    };
    cleanupDragListeners = cleanup; window.addEventListener('pointermove', move); window.addEventListener('pointerup', up); window.addEventListener('pointercancel', cleanup);
  }

  function renderInspector() {
    const list = $('part-list'); list.innerHTML = '';
    for (const p of parts) {
      const pct = Math.round(getPartProgress(p) * 100);
      const li = document.createElement('li'); li.className = `part-item ${pct >= 90 && p.snapped ? 'done' : ''} ${!p.snapped ? 'locked' : ''}`;
      li.innerHTML = `<div class="part-row"><strong>${p.displayName}</strong><span>${!p.snapped ? (p.puzzleSolved ? 'In Tray' : 'Locked') : `${pct}%`}</span></div><div class="part-meta">${p.stages.join(' → ')}</div><div class="mini-bar"><div style="width:${pct}%"></div></div>`;
      list.appendChild(li);
    }
  }
  function renderTray() {
    const tray = $('part-tray'); tray.innerHTML = '';
    const detached = parts.filter((p) => !p.snapped);
    if (!detached.length) { tray.innerHTML = '<span class="tray-empty">All parts assembled!</span>'; return; }
    for (const p of detached) {
      const chip = document.createElement('button'); const blocked = !areDepsMet(p);
      chip.className = `tray-chip ${blocked ? 'blocked' : ''} ${!p.puzzleSolved ? 'puzzle' : ''}`;
      chip.textContent = !p.puzzleSolved ? `🔒 ${p.displayName}` : blocked ? `⏳ ${p.displayName}` : `＋ ${p.displayName}`;
      chip.addEventListener('pointerdown', (e) => { e.preventDefault(); startPartDrag(p, e); }); tray.appendChild(chip);
    }
  }
  function updateHud() {
    $('progress-val').textContent = `${Math.round(getOverallProgress() * 100)}%`;
    $('coins-val').textContent = String(profile.coins);
    $('stars-val').textContent = `${totalStars()}/${SHELVES.length * 3}`;
    $('modal-coins').textContent = `${profile.coins} coins`;
    $('shop-coins').textContent = `${profile.coins} coins`;
  }

  function renderShelfModal() {
    updateHud(); const grid = $('shelf-grid'); grid.innerHTML = '';
    for (const s of SHELVES) {
      const d = DIORAMAS[s.dioramaId], unlocked = profile.unlockedShelfIds.includes(s.id), done = isDioramaCompleted(s.dioramaId), stars = profile.starsByDiorama[s.dioramaId] || 0;
      const card = document.createElement('div'); card.className = `shelf-card ${activeDioramaId === s.dioramaId ? 'active' : ''} ${unlocked ? '' : 'locked'}`;
      card.innerHTML = `<div><span class="shelf-kicker">${s.title}</span><h3>${d.title}</h3><p class="shelf-desc">${s.desc}</p></div><div class="shelf-meta"><span>${d.parts.length} parts</span><span>${done ? '★★★'.slice(0, stars) : unlocked ? 'Unlocked' : `${s.unlockCostCoins} coins`}</span></div><div class="shelf-actions"></div>`;
      const actions = card.querySelector('.shelf-actions');
      if (unlocked) {
        const playBtn = document.createElement('button'); playBtn.className = `icon-btn ${activeDioramaId === s.dioramaId ? 'accent' : ''}`;
        playBtn.textContent = done ? 'Replay' : activeDioramaId === s.dioramaId ? 'Continue' : 'Play';
        playBtn.addEventListener('click', () => { $('shelf-modal').classList.add('hidden'); loadDiorama(s.dioramaId); }); actions.appendChild(playBtn);
      } else {
        const uBtn = document.createElement('button'); uBtn.className = 'icon-btn accent'; uBtn.textContent = `Unlock (${s.unlockCostCoins})`;
        uBtn.addEventListener('click', () => {
          if (profile.coins < s.unlockCostCoins) { haptic('error'); showToast(`Need ${s.unlockCostCoins - profile.coins} more coins!`); return; }
          profile.coins -= s.unlockCostCoins; profile.unlockedShelfIds.push(s.id); playSnapChime(); haptic('medium'); updateHud(); saveProfile(); renderShelfModal();
        });
        const adBtn = document.createElement('button'); adBtn.className = 'icon-btn'; adBtn.textContent = 'Skip (Ad)';
        adBtn.addEventListener('click', () => { profile.unlockedShelfIds.push(s.id); playSnapChime(); haptic('medium'); saveProfile(); renderShelfModal(); queueTelemetry('rewarded_ad_watched', { placement: 'shelf_unlock', shelfId: s.id }); showToast(`${s.title} unlocked!`); });
        actions.append(uBtn, adBtn);
      }
      grid.appendChild(card);
    }
  }

  function renderShopModal() {
    updateHud();
    const claimed = profile.lastDailyClaim === todayKey();
    $('btn-claim-daily').disabled = claimed;
    $('btn-claim-daily').textContent = claimed ? 'Claimed Today ✓' : 'Claim +50';
    $('daily-meta').textContent = claimed ? 'Come back tomorrow for another cozy bonus!' : 'Claim +50 coins once every day!';
    const grid = $('skin-grid'); grid.innerHTML = '';
    for (const sk of TOOL_SKINS) {
      const owned = profile.ownedSkins.includes(sk.id), equipped = profile.activeSkin === sk.id;
      const card = document.createElement('div'); card.className = `shelf-card ${equipped ? 'active' : ''}`;
      card.innerHTML = `<div class="skin-swatch" style="background:linear-gradient(90deg,${sk.accent},${sk.spark});"></div><div><h3>${sk.name}</h3><p class="shelf-desc">${sk.desc}</p></div><div class="shelf-actions"></div>`;
      const btn = document.createElement('button'); btn.className = `icon-btn ${equipped ? '' : 'accent'}`;
      btn.textContent = equipped ? 'Equipped' : owned ? 'Equip' : `Buy (${sk.cost}c)`;
      btn.addEventListener('click', () => {
        if (equipped) return;
        if (!owned) {
          if (profile.coins < sk.cost) { haptic('error'); showToast(`Need ${sk.cost - profile.coins} more coins!`); return; }
          profile.coins -= sk.cost; profile.ownedSkins.push(sk.id);
        }
        profile.activeSkin = sk.id; applySkinTheme(); playSnapChime(); haptic('medium'); saveProfile(); renderShopModal();
      });
      card.querySelector('.shelf-actions').appendChild(btn); grid.appendChild(card);
    }
  }

  function openShowcase(completed = false) {
    showcaseOpen = true; setState('CompletionShowcase'); $('showcase-panel').classList.remove('hidden');
    const prog = getOverallProgress(), done = completed || isDioramaCompleted(activeDioramaId);
    $('showcase-stars').textContent = done || prog >= 0.92 ? '★★★' : prog >= 0.65 ? '★★☆' : '★☆☆';
    $('showcase-title').textContent = done ? `${manifest.title} Restored!` : 'Before / After Preview';
    $('btn-double-coins').classList.toggle('hidden', !done || profile.doubledIds.includes(activeDioramaId));
    $('btn-next-shelf').classList.toggle('hidden', !done);
  }
  function selectTool(tool) { activeTool = tool; document.querySelectorAll('.tool-btn[data-tool]').forEach((b) => b.classList.toggle('active', b.dataset.tool === tool)); canvas.style.cursor = tool === 'orbit' ? 'grab' : 'crosshair'; haptic('light'); }
  function closePuzzle() { puzzleHolding = false; activePuzzlePartId = null; puzzleHoldProgress = 0; $('puzzle-fill').style.width = '0%'; $('puzzle-overlay').classList.add('hidden'); if (gameState === 'MicroPuzzle') setState('InspectOrbit'); }
  function resetLevel() { if (cleanupDragListeners) cleanupDragListeners(); delete profile.progressByDiorama[activeDioramaId]; closePuzzle(); showcaseOpen = false; $('showcase-panel').classList.add('hidden'); saveProfile(); loadDiorama(activeDioramaId); showToast(`${manifest.title} reset`); }

  // Event bindings
  document.querySelectorAll('.tool-btn[data-tool]').forEach((btn) => btn.addEventListener('click', () => selectTool(btn.dataset.tool)));
  $('btn-boost').addEventListener('click', () => { boostRemaining = 30; haptic('medium'); showToast('Hyper-Brush active for 30s!'); });
  $('btn-hint').addEventListener('click', () => { hintTimer = 4.0; haptic('light'); showToast('Highlighting unfinished surfaces & sockets'); });
  $('btn-reels').addEventListener('click', (e) => { viewportFrame.classList.toggle('reels-mode'); e.currentTarget.classList.toggle('active'); });
  $('btn-showcase').addEventListener('click', () => openShowcase(false));
  $('btn-share-card').addEventListener('click', exportShareCard);
  $('btn-close-showcase').addEventListener('click', () => { showcaseOpen = false; wipeProgress = 0; $('wipe-slider').value = '0'; $('showcase-panel').classList.add('hidden'); setState('InspectOrbit'); });
  $('btn-turntable').addEventListener('click', (e) => { turntable = !turntable; e.currentTarget.classList.toggle('active', turntable); });
  $('btn-next-shelf').addEventListener('click', () => { showcaseOpen = false; $('showcase-panel').classList.add('hidden'); renderShelfModal(); $('shelf-modal').classList.remove('hidden'); });
  $('btn-double-coins').addEventListener('click', () => {
    if (!isDioramaCompleted(activeDioramaId) || profile.doubledIds.includes(activeDioramaId)) return;
    profile.doubledIds.push(activeDioramaId); profile.coins += manifest.completionBonusCoins;
    $('btn-double-coins').classList.add('hidden'); updateHud(); playSnapChime(); haptic('medium'); saveProfile();
    queueTelemetry('rewarded_ad_watched', { placement: 'double_coins', dioramaId: activeDioramaId });
    syncToBackendIfAvailable('rewarded_2x'); showToast(`Rewarded bonus: +${manifest.completionBonusCoins} coins!`);
  });
  $('wipe-slider').addEventListener('input', () => { wipeProgress = Number($('wipe-slider').value) / 100; });
  $('btn-puzzle-hold').addEventListener('pointerdown', () => { puzzleHolding = true; ensureAudio(); });
  $('btn-puzzle-hold').addEventListener('pointercancel', () => { puzzleHolding = false; });
  $('btn-puzzle-cancel').addEventListener('click', closePuzzle);
  window.addEventListener('pointerup', () => { puzzleHolding = false; });

  $('btn-shelves').addEventListener('click', () => { saveProfile(); renderShelfModal(); $('shelf-modal').classList.remove('hidden'); });
  $('btn-close-shelves').addEventListener('click', () => $('shelf-modal').classList.add('hidden'));
  $('btn-shop').addEventListener('click', () => { saveProfile(); renderShopModal(); $('shop-modal').classList.remove('hidden'); });
  $('btn-close-shop').addEventListener('click', () => $('shop-modal').classList.add('hidden'));
  $('btn-claim-daily').addEventListener('click', () => {
    if (profile.lastDailyClaim === todayKey()) return;
    profile.lastDailyClaim = todayKey(); profile.coins += 50;
    playSnapChime(); haptic('medium'); saveProfile(); renderShopModal(); showToast('Daily bonus claimed! +50 coins');
  });
  $('btn-replay-tutorial').addEventListener('click', () => { profile.tutorialDone = false; tutorialStep = 0; $('shelf-modal').classList.add('hidden'); renderTutorial(); saveProfile(); });
  $('btn-tut-skip').addEventListener('click', () => { profile.tutorialDone = true; renderTutorial(); saveProfile(); });

  function syncSetting(key, val) {
    profile.settings[key] = val;
    if (key === 'audio' && !val) updateScrubAudio(0);
    if (key === 'ambient') { ensureAudio(); if (ambientGain && audioCtx) ambientGain.gain.setTargetAtTime(val ? 0.06 : 0, audioCtx.currentTime, 0.2); }
    applySettingsToUi(); saveProfile();
  }
  $('chk-colorblind').addEventListener('change', (e) => syncSetting('colorblind', e.target.checked));
  $('chk-lefty').addEventListener('change', (e) => syncSetting('lefty', e.target.checked));
  $('chk-audio').addEventListener('change', (e) => syncSetting('audio', e.target.checked));
  $('chk-ambient').addEventListener('change', (e) => syncSetting('ambient', e.target.checked));
  $('chk-haptics').addEventListener('change', (e) => syncSetting('haptics', e.target.checked));
  $('mob-cb').addEventListener('click', () => syncSetting('colorblind', !profile.settings.colorblind));
  $('mob-lefty').addEventListener('click', () => syncSetting('lefty', !profile.settings.lefty));
  $('mob-audio').addEventListener('click', () => syncSetting('audio', !profile.settings.audio));
  $('mob-ambient').addEventListener('click', () => syncSetting('ambient', !profile.settings.ambient));
  $('mob-haptics').addEventListener('click', () => syncSetting('haptics', !profile.settings.haptics));
  $('btn-reset').addEventListener('click', resetLevel); $('mob-reset').addEventListener('click', resetLevel);

  window.addEventListener('keydown', (e) => {
    if (e.key === '1') selectTool('orbit'); else if (e.key === '2') selectTool('dust'); else if (e.key === '3') selectTool('rust');
    else if (e.key === '4') selectTool('polish'); else if (e.key === '5') selectTool('paint');
    else if (e.key.toLowerCase() === 'h') { hintTimer = 4.0; showToast('Highlighting unfinished surfaces & sockets'); }
    else if (e.key.toLowerCase() === 'r') resetCamera();
    else if (e.key === 'Escape') { closePuzzle(); $('shelf-modal').classList.add('hidden'); $('shop-modal').classList.add('hidden'); if (showcaseOpen) $('btn-close-showcase').click(); }
  });

  async function syncToBackendIfAvailable(action) {
    const base = apiBase();
    if (location.protocol === 'file:' && !base) return;
    try {
      const auth = await fetch(`${base}/v1/auth/device`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ deviceUuid: getOrCreateDeviceUuid() }) });
      if (!auth.ok) return;
      const { accessToken } = await auth.json();
      const res = await fetch(`${base}/v1/ledger/coins`, { method: 'POST', headers: { 'Content-Type': 'application/json', Authorization: `Bearer ${accessToken}` }, body: JSON.stringify({ action, refId: activeDioramaId, idempotencyKey: `${action}_${activeDioramaId}` }) });
      $('sync-status').textContent = res.ok ? 'Synced to API' : 'Saved offline';
    } catch { $('sync-status').textContent = 'Saved offline'; }
  }

  function renderGalleryModal() {
    const grid = $('gallery-grid'); grid.innerHTML = '';
    const doneCount = SHELVES.filter((s) => isDioramaCompleted(s.dioramaId)).length;
    $('gallery-count').textContent = `${doneCount} / ${SHELVES.length} miniatures restored`;
    const savedYaw = yaw, savedPitch = pitch, savedZoom = zoom;
    yaw = -0.28; pitch = 0.18; zoom = 0.56;
    for (const s of SHELVES) {
      const d = DIORAMAS[s.dioramaId], done = isDioramaCompleted(s.dioramaId), stars = profile.starsByDiorama[s.dioramaId] || 0;
      const slot = document.createElement('div'); slot.className = `trophy-slot ${done ? 'restored' : ''}`;
      const mc = document.createElement('canvas'); mc.width = 220; mc.height = 110;
      const mg = mc.getContext('2d');
      const miniParts = d.parts.map((spec) => {
        const mp = makePartRuntime(spec);
        if (done) {
          mp.snapped = true; mp.mask.dust.fill(0); mp.mask.rust.fill(0); mp.mask.polish.fill(1); mp.mask.paint.fill(1);
        }
        return mp;
      });
      miniParts.forEach((mp) => {
        const pt = project(mp.anchor, 220, 118);
        drawPartShapeOn(mg, mp, pt, pt.scale, !done, 'rgba(130,115,100,0.28)', !done);
      });
      slot.appendChild(mc);
      const label = document.createElement('strong'); label.textContent = d.title;
      const st = document.createElement('div'); st.className = 'trophy-stars';
      st.textContent = done ? '★'.repeat(stars) : 'Unrestored';
      slot.append(label, st);
      slot.style.cursor = 'pointer';
      slot.addEventListener('click', () => {
        if (profile.unlockedShelfIds.includes(s.id)) { $('gallery-modal').classList.add('hidden'); loadDiorama(s.dioramaId); }
        else showToast(`Unlock ${s.title} in Shelves first`);
      });
      grid.appendChild(slot);
    }
    yaw = savedYaw; pitch = savedPitch; zoom = savedZoom;
  }

  let fbRating = 5;
  function renderStarPicker() {
    document.querySelectorAll('#star-picker .star-btn').forEach((b) => b.classList.toggle('active', Number(b.dataset.star) <= fbRating));
  }
  document.querySelectorAll('#star-picker .star-btn').forEach((b) => {
    b.addEventListener('click', () => { fbRating = Number(b.dataset.star); renderStarPicker(); haptic('light'); });
  });

  function openGuideModal(focusStepId = '') {
    const grid = $('guide-grid'); grid.innerHTML = '';
    const isHi = profile.lang === 'hi';
    for (const st of GUIDE_STEPS) {
      const card = document.createElement('div');
      card.className = `guide-card ${focusStepId === st.id ? 'highlight' : ''}`;
      card.innerHTML = `<img src="${st.img}" alt="${st.enTitle}" loading="lazy" /><div class="guide-card-body"><strong>${isHi ? st.hiTitle : st.enTitle}</strong><p>${isHi ? st.hiDesc : st.enDesc}</p></div>`;
      grid.appendChild(card);
    }
    $('guide-modal').classList.remove('hidden');
  }
  $('btn-guide').addEventListener('click', () => openGuideModal());
  $('btn-puzzle-help').addEventListener('click', () => openGuideModal('puzzle'));
  $('btn-close-guide').addEventListener('click', () => $('guide-modal').classList.add('hidden'));

  $('btn-gallery').addEventListener('click', () => { saveProfile(); renderGalleryModal(); $('gallery-modal').classList.remove('hidden'); });
  $('btn-close-gallery').addEventListener('click', () => $('gallery-modal').classList.add('hidden'));
  $('btn-feedback').addEventListener('click', () => { renderStarPicker(); $('feedback-modal').classList.remove('hidden'); });
  $('btn-close-feedback').addEventListener('click', () => $('feedback-modal').classList.add('hidden'));
  $('btn-lang').addEventListener('click', () => { profile.lang = profile.lang === 'hi' ? 'en' : 'hi'; applyLang(); saveProfile(); });
  $('btn-submit-feedback').addEventListener('click', async () => {
    const message = $('fb-message').value.trim();
    if (!message) { showToast('Please write a short note first!'); return; }
    const entry = { dioramaId: activeDioramaId, rating: fbRating, message, appVersion: '0.3.1' };
    profile.feedbackLog = (profile.feedbackLog || []).slice(-19).concat([{ ...entry, createdAt: new Date().toISOString() }]);
    saveProfile();
    $('fb-message').value = ''; $('feedback-modal').classList.add('hidden');
    haptic('medium'); showToast('Thank you for your feedback!');
    const base = apiBase();
    if (location.protocol !== 'file:' || base) {
      try { await fetch(`${base}/v1/feedback`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(entry) }); } catch { /* saved locally */ }
    }
  });

  loadProfile();
  applySettingsToUi();
  applyLang();
  loadDiorama('diorama_001');
  requestAnimationFrame(frame);
})();
