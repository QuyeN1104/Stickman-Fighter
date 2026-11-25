# Windows Shop, Locker, and Records review

Open [index.html](index.html) in a browser from this checkout. Use Tab and Shift+Tab to move between controls, Enter to activate a control, and Escape to dismiss a confirmation. [Shop screenshot](shop.png) · [Fitting screenshot](fitting.png) · [Achievements screenshot](achievements.png)

- The Shop review follows the Unity layout in `Assets/UIReview/Editor/ShopScreen.cs`: aqua background, left fitting booth, right category tabs and two-column product cards, and a yellow purchase button in the booth. The current Unity prefab stays in place.
- In **Shop**, choose **Accessories**, select Ring Vest, choose **Try full kit**, and flip the fighter. The booth shows the cap, vest, individual gloves, and elbow guards together.
- Buy the vest with the sample balance. Open **Locker** and equip or remove gear in its own slot.
- In **Records**, switch between sample match history and achievements. Claim First Blood to review the reward and feedback.
- Under **Review states**, try insufficient coins, save failure, recovered save, empty history, and pending match save. Retry the pending match save to see the completed row and reward.

The preview uses local PNG and SVG files. Existing game art supplies the fighter, coin, glove catalog card, and trophy. The cap, vest, mounted glove, and elbow artwork are original SVGs in `art/`. Browser audio reuses the project's existing cues. Browser reduced-motion preferences disable the feedback animation.

The slots in this preview represent the Unity head, chest, wrists, and elbows. Alignment here is for the preview image. The attachment pass needs to check fitting on the actual Unity rig in motion and in both facing directions.

The preview changes sample values in memory. The approval covers the screen layout, fitting, purchase and claim interactions, and save and recovery messages. Unity integration follows explicit approval under the repository's UI-First Approval Workflow.
