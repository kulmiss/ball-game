// Stand-ins for the ads and purchase packages, written from their guides. Unity itself has the last word.
using System; using System.Collections.Generic; using System.Threading.Tasks;
namespace GoogleMobileAds.Api
{
    public class AdRequest { } public class AdError { public string GetMessage() => ""; } public class LoadAdError : AdError { } public class Reward { } public class InitializationStatus { }
    public static class MobileAds { public static bool RaiseAdEventsOnUnityMainThread { get; set; } public static void Initialize(Action<InitializationStatus> a) { } }
    public class RewardedAd { public static void Load(string id, AdRequest r, Action<RewardedAd, LoadAdError> a) { } public bool CanShowAd() => false; public void Show(Action<Reward> a) { } public void Destroy() { } public event Action OnAdFullScreenContentClosed { add { } remove { } } public event Action<AdError> OnAdFullScreenContentFailed { add { } remove { } } }
    public class InterstitialAd { public static void Load(string id, AdRequest r, Action<InterstitialAd, LoadAdError> a) { } public bool CanShowAd() => false; public void Show() { } public void Destroy() { } public event Action OnAdFullScreenContentClosed { add { } remove { } } public event Action<AdError> OnAdFullScreenContentFailed { add { } remove { } } }
}
namespace GoogleMobileAds.Ump.Api
{
    public class ConsentRequestParameters { } public class FormError { public string Message => ""; } public enum PrivacyOptionsRequirementStatus { Unknown, NotRequired, Required }
    public static class ConsentInformation { public static void Update(ConsentRequestParameters p, Action<FormError> a) { } public static bool CanRequestAds() => false; public static PrivacyOptionsRequirementStatus PrivacyOptionsRequirementStatus => 0; }
    public static class ConsentForm { public static void LoadAndShowConsentFormIfRequired(Action<FormError> a) { } public static void ShowPrivacyOptionsForm(Action<FormError> a) { } }
}
namespace UnityEngine.Purchasing
{
    public enum ProductType { Consumable, NonConsumable } public class ProductDefinition { public ProductDefinition(string id, ProductType t) { } public string id => ""; } public class ProductMetadata { public string localizedPriceString => ""; } public class Product { public ProductDefinition definition => null; public ProductMetadata metadata => null; public bool availableToPurchase => false; }
    public class CartItem { public Product Product => null; } public interface ICart { IReadOnlyList<CartItem> Items(); } public interface IOrderInfo { string TransactionID { get; } } public abstract class Order { public ICart CartOrdered => null; public IOrderInfo Info => null; }
    public class PendingOrder : Order { } public class ConfirmedOrder : Order { } public class FailedOrder : Order { } public class DeferredOrder : Order { } public class Orders { public IReadOnlyList<ConfirmedOrder> ConfirmedOrders => null; } public class ProductFetchFailed { public string FailureReason => ""; } public class StoreConnectionFailureDescription { public string message => ""; }
    public static class UnityIAPServices { public static StoreController StoreController() => null; }
    public class StoreController
    {
#pragma warning disable 67
        public event Action<PendingOrder> OnPurchasePending; public event Action<FailedOrder> OnPurchaseFailed; public event Action<DeferredOrder> OnPurchaseDeferred; public event Action<List<Product>> OnProductsFetched; public event Action<ProductFetchFailed> OnProductsFetchFailed; public event Action<Orders> OnPurchasesFetched; public event Action<StoreConnectionFailureDescription> OnStoreDisconnected;
        public Task Connect() => null; public void FetchProducts(List<ProductDefinition> l) { } public void FetchPurchases() { } public void PurchaseProduct(Product p) { } public void ConfirmPurchase(PendingOrder o) { } public Product GetProductById(string id) => null; public void RestoreTransactions(Action<bool, string> a) { }
    }
}
