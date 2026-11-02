# Stick Fighter UI concepts

## Current vibrant direction

Use [MASTER_PROMPT.md](MASTER_PROMPT.md) as the shared generation prompt for every new screen, and [DESIGN.md](DESIGN.md) as the matching design system. Append a screen brief instead of changing the shared style rules.

- [Current home with Fight](08-home-fight.png)
- [Fight mode selection](09-fight-modes.png)
- [Earlier vibrant color exploration](07-home-vibrant.png)

The original JSON files preserve per-image generation prompts. They are separate from the reusable master prompt. The beige concepts and their archive below are historical layout references, not the current color direction.

## Earlier concept set

Six separate full-screen Android landscape concepts generated with the built-in image_gen tool.

Flow: Home → Create a move → Simple or Advanced editor → My moves → Training.

Interaction reference: [StykAnimate](https://github.com/filippocalippo/StykAnimate-App).

- [Game hub](01-home.png) — 1672 × 941
- [Create a move](02-create-move.png) — 1672 × 941
- [Simple move editor](03-simple-editor.png) — 1672 × 941
- [Advanced move editor](04-advanced-editor.png) — 1672 × 941
- [Move library and loadout](05-my-moves.png) — 1672 × 940
- [Physics test arena](06-training.png) — 1672 × 941

## Prompts and delivery

The complete prompts and generation metadata are in [prompts.json](prompts.json).
Download all six images and prompts together in [stick-fighter-ui-concepts.zip](stick-fighter-ui-concepts.zip).

## Review limits

These are generated visual references, not working controls. Angle values, joint-limit ranges, damage numbers, durations and timeline markers are illustrative and must follow the technical specification during implementation. The renders may contain minor label/pose inconsistencies. Touch usability and performance have not been tested.
