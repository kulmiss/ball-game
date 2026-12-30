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
        readonly Func<string, string, bool> _give; StoreController _shop; bool _ready, _trying; float _tried; float _askedAt; string _asked; Action<bool> _done, _restored;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Services.MakeStore = give => new PlayStore(give);

        PlayStore(Func<string, string, bool> give) { _give = give; Connect(); }
        /// <summary>Tries again later if there was no internet at the start.</summary>
        async void Connect()
        {
            if (_trying) return; _trying = true; _tried = Time.realtimeSinceStartup;
            try
            {
                if (_shop == null) Listen();
                await _shop.Connect();
                var all = new List<ProductDefinition> { new ProductDefinition(Progress.RemoveAdsId, ProductType.NonConsumable) }; foreach (var p in Progress.Packs) all.Add(new ProductDefinition(p.Id, ProductType.Consumable)); _shop.FetchProducts(all);
            }
            catch (Exception e) { Debug.Log("[Store] not available: " + e.Message); }
            _trying = false;
        }
        void Listen()
        {
            _shop = UnityIAPServices.StoreController();
            // A purchase may fail because it is already owned, so what is owned is looked up again.
            _shop.OnPurchasePending += Pending; _shop.OnPurchaseFailed += o => { if (!Has(o, _asked)) return; Finish(false); _shop.FetchPurchases(); }; _shop.OnPurchaseDeferred += o => { if (Has(o, _asked)) Finish(false); };
            _shop.OnProductsFetched += p => { _ready = p.Count > 0; _shop.FetchPurchases(); }; _shop.OnProductsFetchFailed += f => Debug.Log("[Store] products: " + f.FailureReason);
            _shop.OnPurchasesFetched += o => { foreach (var c in o.ConfirmedOrders) if (Has(c, Progress.RemoveAdsId)) _give(Progress.RemoveAdsId, c.Info.TransactionID); Restored(true); }; _shop.OnPurchasesFetchFailed += f => Restored(false);
            _shop.OnStoreDisconnected += d => { _ready = false; Debug.Log("[Store] " + d.message); };
        }
        void Restored(bool ok) { var d = _restored; _restored = null; d?.Invoke(ok); }
        static bool Has(Order o, string id) => id != null && o.CartOrdered.Items().Any(i => i.Product.definition.id == id);

        void Pending(PendingOrder o)
        {
            bool ok = true; foreach (var i in o.CartOrdered.Items()) ok &= _give(i.Product.definition.id, o.Info.TransactionID);
            if (ok) _shop.ConfirmPurchase(o); if (Has(o, _asked)) Finish(ok);
        }
        void Finish(bool ok) { var d = _done; _done = null; _asked = null; d?.Invoke(ok); }

        public bool Ready { get { if (!_ready && Time.realtimeSinceStartup - _tried > 15 && Application.internetReachability != NetworkReachability.NotReachable) Connect(); return _ready; } }
        public string Price(string id) { var m = _ready ? _shop.GetProductById(id)?.metadata : null; return m == null ? null : Progress.PriceText(m.localizedPriceString, m.isoCurrencyCode, m.localizedPrice); }
        public void Buy(string id, Action<bool> done)
        {
            if (_asked != null && Time.realtimeSinceStartup - _askedAt < 3) return;   // a second tap while Google's own window is still opening
            var p = _ready ? _shop.GetProductById(id) : null; if (p == null || !p.availableToPurchase || _trying) { done(false); return; } Finish(false); _asked = id; _askedAt = Time.realtimeSinceStartup; _done = done; _shop.PurchaseProduct(p);
        }
        public void Restore(Action<bool> done) { if (!_ready) { done(false); return; } _restored = done; _shop.RestoreTransactions((ok, error) => { if (ok) _shop.FetchPurchases(); else Restored(false); }); }
    }
}
