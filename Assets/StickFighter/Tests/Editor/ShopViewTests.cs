using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace StickFighter.Tests
{
    public sealed class ShopViewTests
    {
        [Test]
        public void ShopCards_ShowOwnershipAndPricesWhenReusedAcrossTabs()
        {
            string inventoryPath = Path.GetTempFileName();
            var host = new GameObject("Shop fixture");
            host.SetActive(false);
            try
            {
                File.WriteAllText(inventoryPath,
                    "{\"equippedSkin\":\"skin_crimson\",\"equippedAccessory\":\"acc_headband\"," +
                    "\"ownedItems\":[\"skin_navy\",\"skin_crimson\",\"acc_headband\",\"move_ironwall\"]}");
                var shop = new ShopManager(inventoryPath);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/UIReview/Prefabs/Shop.prefab");
                var screen = UnityEngine.Object.Instantiate(prefab, host.transform, false);
                var controllerType = Type.GetType("StickFighter.ShopViewController, Assembly-CSharp", true);
                var controller = host.AddComponent(controllerType);
                controllerType.GetMethod("Initialize").Invoke(controller, new object[] { screen.transform, shop, null, null });

                var catalog = screen.transform.Find("CatalogArea");
                AssertCardStatus(catalog, 0, "OWNED");
                AssertCardStatus(catalog, 1, "500 COINS");
                AssertCardStatus(catalog, 2, "OWNED · EQUIPPED");

                catalog.Find("Button ACCESSORIES").GetComponent<Button>().onClick.Invoke();
                AssertCardStatus(catalog, 0, "OWNED · EQUIPPED");
                AssertCardStatus(catalog, 2, "500 COINS");

                catalog.Find("Button MOVE PACKS").GetComponent<Button>().onClick.Invoke();
                AssertCardStatus(catalog, 0, "450 COINS");
                AssertCardStatus(catalog, 2, "OWNED");

                catalog.Find("ItemCardOutline_2/CardInner").GetComponent<Button>().onClick.Invoke();
                var boothAction = screen.transform.Find("PreviewBooth/BoothActionBtn").GetComponent<Button>();
                Assert.That(boothAction.interactable, Is.False);
                Assert.That(boothAction.GetComponentInChildren<TextMeshProUGUI>(true).text, Is.EqualTo("OWNED"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
                File.Delete(inventoryPath);
            }
        }

        private static void AssertCardStatus(Transform catalog, int index, string expected)
        {
            var card = catalog.Find($"ItemCardOutline_{index}/CardInner");
            var activeStatus = card.Cast<Transform>().Single(child => child.gameObject.activeSelf &&
                (child.name == "EqBadge" || child.name == "InspBadge" || child.name.StartsWith("Button ", StringComparison.Ordinal)));
            Assert.That(activeStatus.GetComponentInChildren<TextMeshProUGUI>(true).text, Is.EqualTo(expected));
        }
    }
}
