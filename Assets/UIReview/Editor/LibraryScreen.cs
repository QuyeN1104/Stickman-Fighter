using TMPro;
using UnityEditor.Events;
using UnityEngine;

namespace StickFighter.UIReview.Editor
{
    public static class LibraryScreen
    {
        public static RectTransform Build()
        {
            var root = Ui.Root("Library", Ui.Mist);
            Ui.Header(root, "CUSTOMIZE FIGHTER", "Home");
            Ui.Button(root, "+ CREATE", 1300f, 28f, 236f, 70f, Ui.Yellow, "Templates");

            // Equipped Loadout Preview Pill in header
            var gearPill = Ui.Panel(root, "EquippedGearPill", 920f, 28f, 360f, 70f, Ui.White);
            var skinThumb = Ui.Panel(gearPill, "EquippedSkinIcon", 12f, 7f, 56f, 56f, Color.white, false);
            var skinImg = skinThumb.gameObject.GetComponent<UnityEngine.UI.Image>();
            skinImg.sprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/StickFighter/Content/Sprites/UI/Skins/skin-classic-navy.png");
            skinImg.preserveAspect = true;
            skinThumb.gameObject.AddComponent<UiIdleMotion>();
            var accThumb = Ui.Panel(gearPill, "EquippedAccIcon", 76f, 11f, 48f, 48f, Color.white, false);
            var accImg = accThumb.gameObject.GetComponent<UnityEngine.UI.Image>();
            accImg.preserveAspect = true;
            accThumb.gameObject.SetActive(false);
            var gearTxt = Ui.Text(gearPill, "CLASSIC NAVY", 136f, 0f, 214f, 70f, 20f, Ui.Navy, true, TextAlignmentOptions.MidlineLeft);
            gearTxt.gameObject.name = "EquippedGearText";

            var all = Ui.Button(root, "ALL", 64f, 122f, 154f, 60f, Ui.White);
            var punches = Ui.Button(root, "PUNCHES", 234f, 122f, 194f, 60f, Ui.White);
            var kicks = Ui.Button(root, "KICKS", 444f, 122f, 154f, 60f, Ui.White);
            var filterMarkers = new[]
            {
                Ui.Panel(root, "AllSelected", 64f, 180f, 154f, 5f, Ui.Yellow),
                Ui.Panel(root, "PunchesSelected", 234f, 180f, 194f, 5f, Ui.Yellow),
                Ui.Panel(root, "KicksSelected", 444f, 180f, 154f, 5f, Ui.Yellow)
            };
            filterMarkers[1].gameObject.SetActive(false);
            filterMarkers[2].gameObject.SetActive(false);
            var filterLabel = Ui.Text(root, "", 64f, 186f, 900f, 30f,
                20f, Ui.Slate);
            filterLabel.gameObject.SetActive(false);

            // Top-right Customize Mode Tabs: MOVES | SKINS | ACCESSORIES
            var tabMoves = Ui.Button(root, "MOVES", 920f, 122f, 190f, 56f, Ui.Yellow);
            tabMoves.gameObject.name = "Button TAB_MOVES";
            var tabSkins = Ui.Button(root, "SKINS", 1124f, 122f, 190f, 56f, Ui.White);
            tabSkins.gameObject.name = "Button TAB_SKINS";
            var tabAcc = Ui.Button(root, "ACCESSORIES", 1328f, 122f, 208f, 56f, Ui.White);
            tabAcc.gameObject.name = "Button TAB_ACCESSORIES";
            Ui.Panel(root, "CustomizeTabIndicator", 920f, 178f, 190f, 5f, Ui.Navy);

            // Gear Tab Container (Skins & Accessories) - initially inactive
            var gearContainer = Ui.Panel(root, "GearTabContainer", 64f, 224f, 1472f, 500f, Color.clear, false);
            gearContainer.gameObject.SetActive(false);
            float gW = 470f, gH = 220f, gGapX = 31f, gGapY = 24f;
            for (int i = 0; i < 5; i++)
            {
                float col = i % 3;
                float row = i / 3;
                float gx = col * (gW + gGapX);
                float gy = row * (gH + gGapY);

                var outline = Ui.Panel(gearContainer, "GearCard_" + i, gx, gy, gW, gH, Ui.White);
                var inner = Ui.Panel(outline, "CardInner", 6f, 6f, gW - 12f, gH - 12f, Ui.White);
                var swatch = Ui.Panel(inner, "Swatch", 14f, 14f, 140f, 180f, Ui.Mist);
                var thumb = Ui.Panel(swatch, "SwatchImage", 10f, 15f, 120f, 150f, Color.white, false);
                thumb.GetComponent<UnityEngine.UI.Image>().preserveAspect = true;
                thumb.gameObject.AddComponent<UiIdleMotion>();

                var gName = Ui.Text(inner, "ITEM NAME", 170f, 20f, 270f, 38f, 24f, Ui.Navy, true);
                gName.gameObject.name = "GearName";
                var gTag = Ui.Text(inner, "CATEGORY", 170f, 60f, 270f, 30f, 18f, Ui.Slate);
                gTag.gameObject.name = "GearTag";

                var actBtn = Ui.Button(inner, "EQUIP", 170f, 126f, 260f, 60f, Ui.Yellow);
                actBtn.gameObject.name = "GearActionBtn";
            }

            var gallery = Ui.Panel(root, "Gallery", 64f, 230f, 928f, 484f, Color.clear, false);
            var grid = gallery.gameObject.AddComponent<UnityEngine.UI.GridLayoutGroup>();
            grid.cellSize = new Vector2(448f, 232f);
            grid.spacing = new Vector2(24f, 20f);
            grid.constraint = UnityEngine.UI.GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.UpperLeft;

            string[] names = { "Straight punch", "Front kick", "Quick jab", "Custom kick" };
            string[] duration = { "0.64 s", "0.70 s", "0.48 s", "0.82 s" };
            string[] pose = { "punch", "kick", "punch", "kick" };
            var cards = new RectTransform[names.Length];
            var borders = new RectTransform[names.Length];
            var details = new RectTransform[names.Length];
            var selectors = new UnityEngine.UI.Button[names.Length];

            for (int i = 0; i < names.Length; i++)
            {
                cards[i] = Ui.Panel(gallery, names[i] + "Card", 0f, 0f, 448f, 232f, Ui.White);
                borders[i] = Ui.Panel(cards[i], "Selection", 0f, 0f, 448f, 232f, Ui.Yellow);
                selectors[i] = Ui.Button(cards[i], "", 6f, 6f, 436f, 220f, Ui.White);
                Ui.Stickman(selectors[i].transform, 18f, 18f, 0.44f, Ui.Navy, pose[i]);
                Ui.Text(selectors[i].transform, names[i], 148f, 32f, 268f, 58f, 30f, Ui.Navy, true);
                Ui.Text(selectors[i].transform, duration[i], 148f, 94f, 248f, 36f, 25f, Ui.Slate);
                Ui.Text(selectors[i].transform, i < 2 ? "TEMPLATE" : "YOUR MOVE", 148f, 140f,
                    248f, 32f, 20f, Ui.Slate, true);
                Ui.Text(selectors[i].transform, "Select  >", 148f, 176f, 248f, 28f, 21f, Ui.Navy);
                details[i] = Detail(root, names[i], duration[i], pose[i], i < 2);
                borders[i].gameObject.SetActive(i == 2);
                details[i].gameObject.SetActive(i == 2);
            }

            for (int i = 0; i < selectors.Length; i++)
                BindSelection(selectors[i], borders, details, i);

            BindFilter(all, cards, borders, details, new[] { true, true, true, true }, 2,
                filterMarkers, 0, filterLabel, "Showing all sample moves");
            BindFilter(punches, cards, borders, details, new[] { true, false, true, false }, 2,
                filterMarkers, 1, filterLabel, "Showing sample punches");
            BindFilter(kicks, cards, borders, details, new[] { false, true, false, true }, 1,
                filterMarkers, 2, filterLabel, "Showing sample kicks");

            var loadout = Ui.Panel(root, "TrainingLoadout", 64f, 754f, 1472f, 110f, Ui.Navy);
            Ui.Text(loadout, "TRAINING\nLOADOUT", 24f, 20f, 220f, 70f, 25f, Ui.White, true);
            Ui.Panel(loadout, "SlotA", 264f, 20f, 350f, 70f, Ui.White);
            Ui.Text(loadout, "A  ·  Quick jab", 282f, 22f, 314f, 66f, 27f, Ui.Navy, true);
            Ui.Panel(loadout, "SlotB", 638f, 20f, 350f, 70f, Ui.White);
            Ui.Text(loadout, "B  ·  Front kick", 656f, 22f, 314f, 66f, 27f, Ui.Navy, true);
            Ui.Button(loadout, "TEST LOADOUT  >", 1020f, 20f, 428f, 70f, Ui.Yellow, "Training");
            return root;
        }

        private static RectTransform Detail(RectTransform root, string name, string duration,
            string pose, bool template)
        {
            var panel = Ui.Panel(root, name + "Details", 1020f, 230f, 516f, 484f, Ui.White);
            Ui.Stickman(panel, 176f, 22f, 0.61f, Ui.Navy, pose);
            Ui.Text(panel, name, 30f, 252f, 456f, 54f, 38f, Ui.Navy, true,
                TextAlignmentOptions.Center);
            Ui.Text(panel, template ? "Template  ·  Sample move" : "Your move  ·  Sample data",
                30f, 312f, 456f, 34f, 22f, Ui.Slate, false, TextAlignmentOptions.Center);
            Ui.Text(panel, duration, 30f, 352f, 456f, 34f, 25f, Ui.Navy, false,
                TextAlignmentOptions.Center);
            Ui.Button(panel, "EDIT", 24f, 408f, 222f, 64f, Ui.Mist, "SimpleEditor");
            Ui.Button(panel, "EQUIP", 270f, 408f, 222f, 64f, Ui.Yellow, "Equipped");
            return panel;
        }

        private static void BindSelection(UnityEngine.UI.Button button, RectTransform[] borders,
            RectTransform[] details, int selected)
        {
            for (int i = 0; i < borders.Length; i++)
            {
                UnityEventTools.AddBoolPersistentListener(button.onClick, borders[i].gameObject.SetActive,
                    i == selected);
                UnityEventTools.AddBoolPersistentListener(button.onClick, details[i].gameObject.SetActive,
                    i == selected);
            }
        }

        private static void BindFilter(UnityEngine.UI.Button button, RectTransform[] cards,
            RectTransform[] borders, RectTransform[] details, bool[] visible, int selected,
            RectTransform[] filterMarkers, int activeFilter, TextMeshProUGUI filterLabel, string label)
        {
            for (int i = 0; i < cards.Length; i++)
                UnityEventTools.AddBoolPersistentListener(button.onClick, cards[i].gameObject.SetActive,
                    visible[i]);
            BindSelection(button, borders, details, selected);
            for (int i = 0; i < filterMarkers.Length; i++)
                UnityEventTools.AddBoolPersistentListener(button.onClick,
                    filterMarkers[i].gameObject.SetActive, i == activeFilter);
            UnityEventTools.AddStringPersistentListener(button.onClick, filterLabel.SetText, label);
        }
    }
}
