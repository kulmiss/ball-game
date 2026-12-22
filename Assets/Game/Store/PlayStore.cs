using System;
using System.Collections.Generic;
using System.Linq;
using BallGame.Core;
using UnityEngine;
using UnityEngine.Purchasing;

namespace BallGame
{
    /// <summary>
    /// Google Play purchases with Unity IAP 5. What was bought is written to the save file first and confirmed after that,
    /// so a crash or an empty battery can never eat a purchase.
    /// </summary>
    public sealed class PlayStore : IStore
    {
        readonly Func<string, string, bool> _give; StoreController _shop; bool _ready; string _asked; Action<bool> _done;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Services.MakeStore = give => new PlayStore(give);

        PlayStore(Func<string, string, bool> give) { _give = give; Connect(); }
        async void Connect()
        {
            try
            {
                _shop = UnityIAPServices.StoreController();
                _shop.OnPurchasePending += Pending; _shop.OnPurchaseFailed += o => { if (Has(o, _asked)) Finish(false); }; _shop.OnPurchaseDeferred += o => { if (Has(o, _asked)) Finish(false); };
                _shop.OnProductsFetched += p => { _ready = p.Count > 0; _shop.FetchPurchases(); }; _shop.OnProductsFetchFailed += f => Debug.Log("[Store] products: " + f.FailureReason);
                _shop.OnPurchasesFetched += o => { foreach (var c in o.ConfirmedOrders) if (Has(c, Progress.RemoveAdsId)) _give(Progress.RemoveAdsId, c.Info.TransactionID); };
                _shop.OnStoreDisconnected += d => { _ready = false; Debug.Log("[Store] " + d.message); };
                await _shop.Connect();
                var all = new List<ProductDefinition> { new ProductDefinition(Progress.RemoveAdsId, ProductType.NonConsumable) }; foreach (var p in Progress.Packs) all.Add(new ProductDefinition(p.Id, ProductType.Consumable)); _shop.FetchProducts(all);
            }
            catch (Exception e) { Debug.Log("[Store] not available: " + e.Message); }
        }
        static bool Has(Order o, string id) => id != null && o.CartOrdered.Items().Any(i => i.Product.definition.id == id);

        void Pending(PendingOrder o)
        {
            bool ok = true; foreach (var i in o.CartOrdered.Items()) ok &= _give(i.Product.definition.id, o.Info.TransactionID);
            if (ok) _shop.ConfirmPurchase(o); if (Has(o, _asked)) Finish(ok);
        }
        void Finish(bool ok) { var d = _done; _done = null; _asked = null; d?.Invoke(ok); }

        public bool Ready => _ready;
        public string Price(string id) => _ready ? _shop.GetProductById(id)?.metadata.localizedPriceString : null;
        public void Buy(string id, Action<bool> done)
        {
            var p = _ready ? _shop.GetProductById(id) : null; if (p == null || !p.availableToPurchase || _done != null) { done(false); return; } _asked = id; _done = done; _shop.PurchaseProduct(p);
        }
        public void Restore(Action<bool> done) { if (!_ready) { done(false); return; } _shop.RestoreTransactions((ok, error) => done(ok)); }
    }
}
