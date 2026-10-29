# Stick Fighter — Vibrant UI Design System

Status: shared visual direction for future UI concepts and implementation.
Audience: children and casual players. Platform: Android, landscape first.
Scope: visual design; this document does not establish gameplay or online functionality.

## 1. Canonical references and document roles

- [Current home](08-home-fight.png): main reference for palette, character, typography, button hierarchy and atmosphere.
- [Fight modes](09-fight-modes.png): reference for selectable cards, opponent colors and secondary navigation.
- [Earlier vibrant home](07-home-vibrant.png): style exploration; superseded by the home with Fight.
- [Reusable master prompt](MASTER_PROMPT.md): use its shared block for every new screen and append a screen-specific brief.

The beige screens 01–06 are historical layout references. Their colors, paper texture and editorial typography are superseded. The existing JSON files preserve the original generation prompts; they are provenance, not the reusable style specification.

The numeric tokens below standardize the visual direction inferred from the concepts; they are not sampled measurements of every rendered pixel. When an illustrative image conflicts with a token or usability rule, follow this document. Change this document and the shared prompt together when the direction changes.

## 2. Product personality and character

Joyful movement, friendly competition and making your own moves. The interface should feel like a modern cartoon sports game: energetic in artwork, clear and calm around controls.

The player is a deep navy stickman with a circular head, one white eye facing the action, narrow torso, thick rounded limbs, rounded hands/feet and subtle articulated joints. Keep two arms and two legs, plausible limb lengths and the same proportions across screens. Express action through pose and motion arcs rather than angry faces.

Use coral for the second player and teal for the computer opponent. A simple square robot head can identify the computer in mode illustrations; it does not require a different gameplay rig. Pair colors with player labels, icons or shapes.

Friendly sparring, impact stars, curved motion swooshes and translucent prior poses are appropriate. Avoid frightening expressions, injury imagery and weapon-led decoration. Keep particles away from reading and touch areas.

## 3. Shared color tokens

| Token | Hex | Use |
| --- | --- | --- |
| Aqua | #1BD4E3 | Dominant environment and brand field |
| Teal | #087F9B | Background gym silhouettes and shaded geometry |
| Navy | #061D49 | Main text, player, icons, outlines and dark controls |
| Yellow | #FFE83B | Primary action, selected outline and motion emphasis |
| Coral | #FF6B57 | Second player, secondary emphasis and impacts |
| White | #FFFFFF | Reading surfaces, eyes and text on navy |
| Mist | #EAFBFC | Quiet editor canvas and subtle surface variation |
| Slate | #365872 | Secondary text on white or mist |

Use aqua and teal for the world; white and mist for controls and focused work. Navy anchors the composition. Yellow identifies the main next action. Coral provides contrast without competing with yellow everywhere.

Text pairings: navy on yellow, white, mist, aqua or coral; white on navy; slate on white or mist. Do not use white small text on coral or yellow. In particular, the Online PLAY label should use navy on coral even though the concept image shows white.

No rainbow categories. Difficulty, selection and error states use labels/icons as well as color. An error may use a coral marker with a navy explanation on a white surface; a neutral unavailable state uses desaturated artwork and an explicit label.

## 4. Type, spacing and shape

Use one heavy rounded sans-serif display family and one readable rounded sans-serif text family consistently. Typography is a visual specification, not a claim that font assets are installed. Do not switch families screen by screen.

- Display: chunky, confident and slightly playful. Uppercase for screen titles and short game actions.
- Body: clear, medium or semibold; sentence case for explanations and editor fields.
- Numeric fields and time rulers: stable-width digits where available.
- No grunge, stencil letters, handwritten paragraphs, tiny condensed body text or decorative tracking.

Implementation baselines, to be checked on the named target device:

| Item | Baseline |
| --- | --- |
| Main screen title | 36–48 sp; home wordmark may be larger |
| Primary action label | 20–24 sp, heavy |
| Body and field label | 16–18 sp |
| Supporting caption | At least 14 sp |
| Spacing rhythm | 8 dp; 16/24/32 dp for grouping |
| Interactive target | At least 48 × 48 dp |
| Safe-area inset | Device safe area plus at least 16 dp |
| Standard control radius | 16 dp |
| Large menu button/card radius | 24 dp |
| Icon-only navigation | Round 48–56 dp target |

Values describe Android logical units, not literal pixels in a generated image. Preserve legibility when adapting to shorter or wider landscape screens. Scroll content or collapse an inspector before shrinking labels.

## 5. Surface and component language

Use broad rounded shapes, a restrained bevel/highlight and a short downward shadow. Keep apparent elevation consistent. Large game-menu buttons can feel tactile; editor controls should be flatter and quieter. Avoid stacked containers and heavy outlines around every group.

| Component | Appearance and behavior |
| --- | --- |
| Primary button | Yellow fill, navy label/icon, short shadow; one dominant action per context |
| Secondary button | White fill, navy label/icon |
| Dark button | Navy fill, white label/icon |
| Accent button | Coral fill, navy label/icon |
| Mode/move card | White or mist surface, large useful illustration, short title and caption |
| Selected item | Yellow outline plus check/selection marker; preserve shape and label |
| Back/Home/Settings | Consistent navy pictogram inside a white round target |
| Inspector | Quiet white surface, aligned labels, strong values and spacious controls |
| Confirmation | Compact white panel with explicit actions; yellow confirms ordinary actions |
| Destructive action | Clearly worded action with coral emphasis, separated from ordinary confirmation |

Pressed controls move down slightly and reduce shadow. Focus/selection remains visible without animation. Disabled controls retain readable labels and explain why they are unavailable when tapped.

Use custom-feeling, rounded, filled icons with consistent visual weight. Pair unfamiliar symbols with text. The Fight icon is two sparring stickmen; Create uses a pose/joint; My Moves uses pose cards; Training uses a target.

## 6. Screen composition

### Home

Keep the current reference's hierarchy:

- Large title and character illustration occupy approximately the left 60%.
- A right-side action stack contains Fight, Create a Move, My Moves and Training, in that order.
- Fight is the yellow primary action. Create a Move and My Moves are white. Training is navy.
- Continue Editing sits at lower left; Settings sits at lower right.
- Keep all four actions visible, with enough space above the bottom utility controls.

### Fight modes

Back at upper left; Home at upper right; title “Choose your fight.”
Three equal cards: Vs Computer, Local 1v1 and Online. Use short captions, distinct illustrations and one PLAY action per card. Use the existing illustration language rather than flags or realistic fighters.

“More modes coming” is a secondary noninteractive placeholder beneath the cards, not another active mode. More real modes can extend the same card collection with horizontal scrolling; never shrink the existing cards into tiny tiles.

The concept depicts all three modes as available. Shipping UI must reflect actual availability instead of presenting nonfunctional PLAY actions. Local 1v1 currently means two players on one device; change its caption if that product decision changes.

### Create, Simple editor and Advanced editor

Carry the palette into a quieter workspace: mist canvas, navy fighter, subtle teal guides, white controls, yellow selection and coral impact/phase accents. Reserve the saturated gym scene for menus and gameplay, not behind joint handles or track labels.

Use the StykAnimate reference's workspace arrangement: a document bar at the top, a large white artboard within the mist stage, a compact floating tool rail on the left, Properties on the right, and a full-width timeline docked below. Keep the Simple/Advanced switch beside timeline actions and playback. The bottom-left area shows frame/track properties; thumbnails or tracks occupy the remaining bottom area. Preserve touch-sized controls instead of copying desktop density.

Show explicit handle disks at the illustrated head/neck, elbows, wrists, root, knees and ankles. Regular handles are coral with navy outlines; the root has a yellow center; the selected joint has a larger yellow ring. Keep all markers visually separate from decorative physical joint shading. The current preview illustrates 11 handles; final runtime rig mapping remains separate. Selecting a marker may update mock Properties, but must not imply working joint manipulation before UI approval.

Keep Select, Rotate, Hand/Foot IK and Pan tools consistent in both modes. Fixed-length bones and joint limits remain visible design constraints. Simple mode uses large pose thumbnails. Advanced mode uses readable joint tracks and key diamonds on a navy timeline. Both retain document title, Undo/Redo, Test and Save in the document bar. Add a yellow selection marker on the current key; do not recolor each track randomly.

Reference: [StykAnimate handle selection source](https://github.com/filippocalippo/StykAnimate-App/blob/def97214c2b491fbce82647f625a73f78416c6d8/src/canvas-interactions.mjs) and the user-provided editor screenshot. These guide presentation and interaction conventions; no reference source code is incorporated.

### My Moves and loadout

Use consistent pose thumbnails on white/mist, clear move names and separate Edit/Equip actions. Selected moves receive the yellow outline and marker. Keep the two training slots A and B recognizable between library and arena.

### Training and battles

Gameplay owns the largest uninterrupted part of the screen. Use navy and coral fighters over the aqua/teal arena, keeping background detail subdued. Put touch controls near lower corners and health/status above the action without covering fighters.

Training includes Reset and Edit Move. Battles use mode-appropriate status and Pause. The visual system does not invent battle rules, currencies or progression systems.

### Settings, overlays and exceptional states

Use the same type, buttons and white surfaces. Darken and simplify the backdrop behind dialogs. Loading, empty, unavailable and error states use a short explanation and a concrete next action. Do not fill them with decorative charts or unrelated artwork.

## 7. Artwork and motion

Gym environments use simplified windows, beams, lamps, mats and training equipment in teal tones. Keep their contrast below foreground controls and characters. Texture is subtle clean tonal depth, not paper grain or distressed ink.

Use yellow motion arcs, coral/yellow impact wedges and a small number of ghost poses. They should communicate movement rather than become confetti on every screen.

Motion direction for implementation: short responsive button feedback and gentle screen/card transitions. Avoid constant bouncing, flashing, camera shake behind menus or motion required to understand selection. Offer reduced animation where applicable. Static concepts imply these transitions without motion blur over text.

## 8. Consistency and review gate

Before accepting a screen, check:

- Same palette roles, character proportions, icon family, type mood and corner/shadow language.
- Correct destination and navigation for this screen, rather than copying the home layout.
- One dominant next action; supporting actions remain findable.
- Labels fit at comfortable size, including longer localized text.
- Text pairings remain readable and information is not communicated by color alone.
- Selection, disabled and empty states use the same component rules.
- No unnecessary commerce, social, progression or online features added by the image generator.
- One standalone full-screen landscape deliverable, with no frame, collage or clipped controls.
- Concept values and visible modes are not mistaken for implemented game behavior.

For generation, attach the current home as the primary style reference. Attach the fight-mode image when card styling is relevant. These images guide visual language; they are not instructions to duplicate their layout for every screen.

Not yet validated: actual fonts, touch usability, target-device performance and animation behavior. These documents and images are design references, not working Unity UI.
