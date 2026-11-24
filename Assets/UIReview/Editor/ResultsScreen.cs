using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;

namespace StickFighter.UIReview.Editor
{
    public static partial class OverlayScreens
    {
        public static RectTransform BuildResults()
        {
            var root = Dialog("Results", "VICTORY!", "");
            Ui.Text(root, "YOU  1  :  0  COMPUTER", 450, 326, 700, 56, 32, Ui.Navy, true, TextAlignmentOptions.Center);

            // Animated Coin Reward Pill
            var rewardPill = Ui.Panel(root, "RewardPill", 660, 396, 280, 68, Ui.Mist);
            var coinSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/StickFighter/Content/Sprites/UI/Currency/icon-coin.png");
            if (coinSprite != null)
            {
                var cIcon = Ui.Panel(rewardPill, "CoinIcon", 32, 12, 44, 44, Color.white, false);
                var cImg = cIcon.GetComponent<Image>();
                cImg.sprite = coinSprite;
                cImg.preserveAspect = true;
                cIcon.gameObject.AddComponent<UiIdleMotion>();
                var rTxt = Ui.Text(rewardPill, "+100", 88, 0, 160, 68, 32, Ui.Navy, true, TextAlignmentOptions.MidlineLeft);
                rTxt.gameObject.name = "RewardText";
            }
            else
            {
                var rTxt = Ui.Text(rewardPill, "+100", 0, 0, 280, 68, 32, Ui.Navy, true, TextAlignmentOptions.Center);
                rTxt.gameObject.name = "RewardText";
            }

            Ui.Button(root, "REMATCH", 500, 492, 600, 78, Ui.Yellow, "Battle");
            Ui.Button(root, "CUSTOMIZE", 500, 588, 286, 76, Ui.Mist, "Library");
            Ui.Button(root, "HOME", 802, 588, 298, 76, Ui.Navy, "Home");
            return root;
        }
    }
}
