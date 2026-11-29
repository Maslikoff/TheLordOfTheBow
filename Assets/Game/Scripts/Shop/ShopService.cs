using System;

namespace Game.Scripts.Shop
{
    public class ShopService
    {
        private readonly ShopCatalogProvider _catalogProvider;
        private readonly ICosmeticInventoryService _inventory;

        public ShopService(ShopCatalogProvider catalogProvider, ICosmeticInventoryService inventory)
        {
            _catalogProvider = catalogProvider ?? throw new ArgumentNullException(nameof(catalogProvider));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
        }

        public ShopCatalog Catalog => _catalogProvider.Catalog;
        public ICosmeticInventoryService Inventory => _inventory;

        public void Purchase(ShopItemDefinition item)
        {
            if (item == null)
            {
                return;
            }

            if (item.IsDefault)
            {
                Equip(item);
                return;
            }

            if (_inventory.Owns(item.Id))
            {
                return;
            }

            _inventory.TryBuyWithCoins(item);
        }

        public bool Equip(ShopItemDefinition item)
        {
            if (item == null)
            {
                return false;
            }

            return _inventory.TryEquip(item.Category, item.IsDefault ? string.Empty : item.Id);
        }
    }
}
