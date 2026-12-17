using System;
using Dustline.Loot;
using UnityEngine;

namespace Dustline.Trading
{
    // What one trader NPC sells. Prices come from the items (BuyPrice).
    [CreateAssetMenu(menuName = "Dustline/Trader Stock", fileName = "TraderStock")]
    public class TraderStock : ScriptableObject
    {
        [SerializeField] string traderName = "Trader";
        [SerializeField] ItemDefinition[] items = Array.Empty<ItemDefinition>();

        public string TraderName => traderName;
        public ItemDefinition[] Items => items;

        public static TraderStock CreateRuntime(string traderName, params ItemDefinition[] items)
        {
            var stock = CreateInstance<TraderStock>();
            stock.traderName = traderName;
            stock.items = items;
            return stock;
        }
    }
}
