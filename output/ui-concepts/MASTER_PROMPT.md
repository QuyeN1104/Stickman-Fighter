# Reusable master prompt — Stick Fighter vibrant UI

Use this for every screen in the vibrant design direction, not just the home screen.
The matching source of design rules is [DESIGN.md](DESIGN.md).

## How to use

1. Copy the complete “Shared prompt” block below without changing its design rules.
2. Append a screen brief using the fields below. Supply final, short UI labels.
3. Attach [08-home-fight.png](08-home-fight.png) as the primary style reference. For mode cards, also attach [09-fight-modes.png](09-fight-modes.png).
4. Request one separate landscape image per screen. For multiple screens, reuse the exact shared block and change only the screen brief.
5. Review against DESIGN.md. Revise the screen-specific composition if necessary; do not invent a new visual theme.

If the image tool cannot access local paths, attach the images explicitly. A filename in a text prompt alone is not an image reference.

## Shared prompt

~~~text
USE CASE
High-fidelity UI concept for STICK FIGHTER, an Android landscape, physics-driven side-view stick-fighting game where players create and test custom moves. Design a complete real game screen, not a website, poster or generic dashboard.

SHARED VISUAL IDENTITY — KEEP THIS CONSISTENT ON EVERY SCREEN
Use a joyful, energetic, modern cartoon sports-game style suitable for children and casual players. The world is bright and inviting; controls are clear, large and easy to read. Use the supplied current home image as the primary visual reference. Match its palette roles, rounded typography, stickman proportions, filled icon language and restrained tactile depth. Other references may explain layout or interaction only; they must not replace this visual identity.

LOCKED PALETTE
Aqua #1BD4E3: dominant environment and brand color.
Teal #087F9B: subdued training-gym silhouettes and background shading.
Navy #061D49: main text, player, icons, outlines and dark controls.
Yellow #FFE83B: primary action, selected outlines and motion emphasis.
Coral #FF6B57: second player, secondary emphasis and impacts.
White #FFFFFF: reading surfaces, eyes and text on navy.
Mist #EAFBFC: calm editor canvas and subtle surfaces.
Slate #365872: supporting text on white or mist.
Use these roles consistently. Keep the image cohesive rather than filling every area with every color. Use navy labels on yellow, coral, aqua, white or mist; white labels on navy. Do not use white small text on yellow or coral. Exact tokens are the design baseline; artwork may use restrained tonal shading within this palette.

CHARACTER AND ARTWORK
The player is a deep navy stickman: circular head, ONE small white eye facing the action, narrow torso, thick round-ended limbs, rounded hands/feet, subtle articulated joints, exactly two arms and two legs. Keep the same proportions across all screens. The second player is coral. Computer-opponent illustrations may use a teal stick robot with a simple square head and one white eye.
Poses communicate friendly athletic sparring, balance and creative movement. Use plausible fixed-length limb chains. Add purposeful yellow motion arcs, a few translucent previous poses or small coral/yellow impact wedges only where they explain action.
Use a simplified turquoise/teal training gym with soft depth for menus and gameplay. Keep background detail lower contrast than content. No paper grain, distressed ink or grunge.

TYPE AND COMPONENTS
Use consistent heavy rounded sans-serif display lettering for screen titles and short actions; use a readable rounded sans-serif for captions, fields and explanations. Text must be crisp, short and spelled exactly as provided. Give numbers and time rulers stable readable spacing.
Buttons are broad rounded rectangles with consistent modest bevels, soft short downward shadows, simple rounded filled icons and strong readable labels. Yellow/navy is the primary action. White/navy is secondary. Navy/white is the dark variant. Coral/navy is the accent variant.
Use approximately 16 dp control corners and 24 dp large-card/menu corners, an 8 dp spacing rhythm and comfortable 48 dp minimum touch targets when translated into Android layout. Do not treat these logical units as literal output-image pixels.
Use white or mist cards with generous padding. Selected items have a yellow outline plus a selection marker; do not rely on color alone. Use the same navy icons in white round targets for Back, Home and Settings. Keep unfamiliar tools labeled.
Avoid nested cards, tiny captions, too many pills, floating widgets and random category colors. Use only components needed for the requested screen.

SCREEN-AWARE COMPOSITION
Preserve the design system, not one repeated layout. Menus can be expressive and art-led. Mode and move selection can use clear illustrated cards. Editors must be quieter, precise and legible. Gameplay must leave a large uninterrupted view of the fighters.
Home has FOUR visible actions in this order: FIGHT, CREATE A MOVE, MY MOVES, TRAINING. FIGHT is the yellow primary action. Keep Continue Editing and Settings as supporting controls when generating home.
Fight selection includes VS COMPUTER, LOCAL 1V1 and ONLINE when requested, with clear Back navigation and a secondary “More modes coming” placeholder. Do not accidentally omit FIGHT from home.
Editors use a large WHITE artboard inside a mist workspace, navy fighter, faint teal guides and a white right-side Properties panel. Follow the StykAnimate-inspired layout: top document bar, compact floating Select/Rotate/Hand-Foot-IK/Pan tool rail on the left, and full-width docked timeline below. Put the Simple/Advanced switch, frame/key actions and playback in the timeline header, with frame/track properties below on the left. Keep Undo/Redo, Test and Save in the top document bar. Simple uses pose thumbnails; Advanced uses readable joint tracks on a navy timeline. Explicitly show small coral joint-handle disks with navy outlines at the head/neck, elbows, wrists, knees and ankles; use a yellow-filled root and a larger yellow ring for the selected joint. Preserve touch readability; do not copy desktop density. Do not put a busy gym illustration behind editable joints or track labels.
Gameplay uses navy/coral fighters, clear status information and comfortable corner touch controls that do not cover the action.
Use the supplied screen brief for actual content, states and navigation. Do not add unrelated features.

READABILITY AND STATES
Respect landscape Android safe areas and large finger targets. Use generous margins and preserve text size rather than squeezing more controls into the image. Make hierarchy obvious, with one dominant next action per context.
Keep labels on quiet surfaces. Distinguish selection or availability with text, icons or outlines as well as color. If the brief calls for an unavailable mode, label it clearly rather than showing an active-looking PLAY button.
A static concept must remain understandable without animation.

OUTPUT
Render ONE complete standalone landscape screen, approximately 16:9, at the highest available readable resolution. Raw edge-to-edge UI only: no phone/device frame, no outside captions, no presentation board, no multi-screen collage, no cut-off controls. Keep foreground text crisp.
Do not render the brief, design tokens, measurement annotations or generation instructions as interface copy.

AVOID
No beige/charcoal sketchbook theme, gritty violence, scary imagery, realistic weapons, cyberpunk neon, unrelated purple-blue gradients, glass panels, muddy colors, random rainbow, illegible tiny text, realistic human characters or extra limbs.
Do not invent currencies, shops, advertisements, accounts, rankings, battle passes, social feeds or progression panels. Show only what the screen brief asks for.
~~~

## Screen brief template

Append this AFTER the shared prompt. Fill every field relevant to the screen; write “none” when a field is intentionally absent. These are generation inputs, not text to place on the screen.

~~~text
SCREEN:
PURPOSE AND PLAYER TASK:
ENTRY POINT:
CURRENT UI STATE:
EXACT VISIBLE LABELS:
PRIMARY ACTION AND DESTINATION:
SECONDARY ACTIONS AND DESTINATIONS:
BACK/HOME NAVIGATION:
LAYOUT AND CONTENT PRIORITY:
CHARACTER POSES OR ILLUSTRATIONS:
SELECTED / DISABLED / EMPTY / ERROR STATES:
WHAT MUST BE RETAINED FROM OTHER SCREENS:
WHAT MUST NOT APPEAR:
ADDITIONAL REFERENCE IMAGE AND ITS ROLE:
~~~

## Example brief — Simple move editor

Append this to the unchanged shared prompt to extend the vibrant identity into the editor.

~~~text
SCREEN: Simple move editor.
PURPOSE AND PLAYER TASK: Adjust a punch template by posing the fighter, then test and save it.
ENTRY POINT: Home → CREATE A MOVE → Straight punch.
CURRENT UI STATE: Pose preview paused at the Strike pose, right wrist selected; Simple mode active.
EXACT VISIBLE LABELS: Straight punch; Simple; Advanced; Select; Rotate; Hand / Foot; Right wrist; Reset pose; Test; Save; + Pose; Duplicate; Ready; Wind up; Strike; Follow; Recover; 0.24 / 0.64 s.
PRIMARY ACTION AND DESTINATION: Save, yellow button; keep the player in the editor after saving.
SECONDARY ACTIONS AND DESTINATIONS: Test opens the physics test arena; Advanced changes the timeline view; Undo and Redo are labeled or clearly recognizable controls.
BACK/HOME NAVIGATION: Large Back control at top left returns to the move list.
LAYOUT AND CONTENT PRIORITY: Large white artboard in a mist workspace, compact floating left tool rail, white right Properties panel, and full-width bottom timeline. Put Simple/Advanced beside playback in the timeline header, frame properties at the bottom left, and five readable pose thumbnails to their right. Keep the fighter and handles larger than decorative elements.
CHARACTER POSES OR ILLUSTRATIONS: Same navy stickman throwing a straight punch, one faint prior pose, explicit coral outlined disks at every illustrated joint, yellow-filled root and a yellow ring around the selected wrist. Fixed-length two-segment arms and legs.
SELECTED / DISABLED / EMPTY / ERROR STATES: Simple toggle, Hand / Foot tool and Strike thumbnail are selected. Use yellow markers and clear outlines.
WHAT MUST BE RETAINED FROM OTHER SCREENS: Palette roles, stickman proportions, rounded type, button family and safe margins.
WHAT MUST NOT APPEAR: Fight-mode cards, currency, a busy gym backdrop, editable damage or torque fields.
ADDITIONAL REFERENCE IMAGE AND ITS ROLE: The earlier Simple editor may guide layout only; its beige palette and typography must not carry over.
~~~

## Changing the design

Change a shared rule only when intentionally changing the whole product's visual direction, and update DESIGN.md at the same time. A new screen, mode or content state should normally require only a new screen brief.

This prompt supports consistent generation but cannot guarantee identical pixels or correct interaction behavior. Inspect each result; keep the reference images attached and correct any visual drift before accepting it.
