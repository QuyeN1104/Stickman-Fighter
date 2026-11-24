# Stick Fighter — Art Direction Brief & Asset Pipeline

## Game Frame

- **Player fantasy**: Energetic, stylized stickman martial artist crafting custom moves and competing in snappy physics-driven arena duels.
- **Core verbs**: Strike, Guard, Combo, Craft Moves, Collect Coins, Customize Fighter.
- **Engine and renderer**: Unity 6.3 LTS (6000.3.16f1), Universal Render Pipeline / 2D Sprite + uGUI Screen Space Overlay.
- **Target platforms**: Android (landscape first), Desktop Editor preview.
- **Camera/view/facing**: Side-view 2D orthographic arena; UI icons front-facing or slight 3/4 dynamic angle facing right.
- **Native viewport and common display scale**: `1600 × 900` reference UI canvas (Expand scaling).
- **Typical asset size on screen**:
  - Small HUD/Wallet/Badge icons: `40–64 px` displayed (`128 × 128` source).
  - Shop/Customize/Achievement cards & Fitting Booth icons: `120–200 px` displayed (`256 × 256` source).

## Visual System

- **Shape language**: Bold, chunky, geometric cartoon sports shapes with rounded corners and energetic curves; zero sharp noisy micro-details.
- **Silhouette priorities**: Instantly readable at `40 × 40 px` thumbnail scale. Every icon must have a clear outer silhouette before interior details.
- **Value structure**: High-contrast focal subjects with crisp 2-tone cel shading (base fill + bright top-left highlight + grounded shadow).
- **Palette roles and exact swatches**:
  - **Ink / Outline / Primary Dark**: Navy `#061D49` (used for bold outer strokes, never pure `#000000` black except Shadow Ninja skin).
  - **Primary Action / Gold**: Yellow `#FFE83B` (Coins, Trophy, Claim highlights, Golden Master).
  - **Accent / Energy**: Aqua `#1BD4E3` & Teal `#087F9B` (Neon Cyan, Ice/Energy trails, Guard shields).
  - **Impact / Warm**: Coral `#FF6B57` & Crimson `#FF2222` (Crimson Fury, Boxing Gloves, Ninja Headband).
  - **UI Surfaces**: White `#FFFFFF`, Mist `#EAFBFC`, Slate `#365872`.
- **Materials and surface cues**: Clean matte vector/cartoon finish with glossy specular pills on coins, metallic badges, and leather gloves; no photorealistic textures, no grunge, no fabric noise.
- **Edge/line treatment**: Consistent medium-thick dark navy outline (`#061D49`, ~4–6% of icon width) framing every sprite so it pops cleanly over both `White` (`#FFFFFF`) and `Mist` (`#EAFBFC`) cards as well as `Aqua` (`#1BD4E3`) backgrounds.
- **Lighting direction and contrast**: Consistent top-left key light (`45°`), crisp cel-shaded rim highlight on top-left edges.
- **Detail density and focal hierarchy**: Low-to-medium detail density; max 3–5 distinct visual elements per icon.
- **Motion character**: Snappy, dynamic lean/arc on combat moves and stickman poses.
- **Explicit exclusions**: NO text, NO numbers, NO currency symbols, NO UI frames/cards/borders baked into the sprite, NO fake checkerboard backgrounds, NO gradients that band, NO photorealism.

## Technical Contract

- **Asset dimensions/aspect**:
  - UI Icons (Coins, Trophy, Category Badges): `128 × 128 px` (1:1 square).
  - Showcase Sprites (Skins, Accessories, Move Packs): `256 × 256 px` (1:1 square).
- **Alpha/background**: True RGBA PNG with transparent background (`alphaIsTransparency = true`). Verified via `asset_report.py --require-alpha`.
- **Anchor/pivot/baseline**: Center (`0.5, 0.5`) for UI icons and badges, with `8%` transparent safety margin around all edges so outlines never clip.
- **Filtering/mipmaps/compression**: `Bilinear` filtering, `mipmapEnabled = false`, `TextureImporterType.Sprite`, `Single` mode, `sRGB = true`, `maxTextureSize = 256`.
- **Naming and folders**:
  - QA Contact Sheets: `output/asset-qa/`
  - Production Unity Assets: `Assets/StickFighter/Content/Sprites/UI/<category>/<id>.png`

## Visual Target

- **Approved seed/reference paths**: Pending user review of Seed Batch 1 (`icon-coin.png`, `skin-neon-cyan.png`).
- **Approval owner/date**: Pending user approval.
