#if SAMSUNG_BUILD
using System.Linq;
using Core.Services.Purchasing.Products;
using Object = UnityEngine.Object;
#endif
using System;
using System.Collections.Generic;
using Core.Services.Purchasing.Products;
using UnityEngine;

namespace Core.Services.Purchasing.Samsung
{
    [CreateAssetMenu(fileName = "Samsung IAP", menuName = "Services/Purchasing/Samsung IAP")]
    public class SamsungIAP : IAP
    {
        private struct ProductData
        {
            public string Id;
            public string Price;
            public bool IsOwned;
        }
        
        [SerializeField] private bool _freeTrialAvailable;
        [SerializeField] private SamsungGameObject.BuildMode _buildMode = SamsungGameObject.BuildMode.Production;
        [SerializeField] private SamsungGameObject.TestResult _testResult = SamsungGameObject.TestResult.Success;
        [SerializeField] private IAPProductBase[] _additionalProducts = Array.Empty<IAPProductBase>();
        private SamsungGameObject _samsungGameObject;
        private Dictionary<string, ProductData> _productsInfo;
        private AndroidJavaObject _iapInstance;
        private EventCallbackCollection _callbacks;
        private IAPProductBase _currentPurchasedItem;

#if SAMSUNG_BUILD
        public override string GetProductCost(IAPProductBase product)
        {
            if (_productsInfo.TryGetValue(product.GetId(), out var info))
                return info.Price;

            return $"No record of product {product.GetId()} found";
        }

        public override bool IsProductOwned(IAPProductBase data)
        {
            if (_productsInfo.TryGetValue(data.GetId(), out var info))
                return info.IsOwned;

            return false;
        }

        public override void RestorePurchases()
        {
        }

        protected override void Initialize(EventCallbackCollection callbacksToInvoke)
        {
            // Initialization can be retried, and the SDK keeps sending callbacks to the first object
            if (_samsungGameObject == null)
            {
                _samsungGameObject = new GameObject("Samsung GO").AddComponent<SamsungGameObject>();
                Object.DontDestroyOnLoad(_samsungGameObject.gameObject);
            }
            
            _callbacks = callbacksToInvoke;
            _productsInfo = new();
            
#if UNITY_EDITOR
            _productsInfo = _premiumProducts
                .Union(_additionalProducts)
                .ToDictionary(k => k.GetId(), v => new ProductData()
            {
                Id = v.GetId(),
                IsOwned = false,
                Price = "debug_price_0.1$"
            });
            _callbacks.Initialized?.Invoke();
#else
            bool isInstanceFailed = false;
            _samsungGameObject.Initialize(_iapInstance, initializeFailed: () =>
            {
                isInstanceFailed = true;
                callbacksToInvoke.InitializeFailed?.Invoke("Failed to get instance of Samsung IAP java class!");
            }, _buildMode, _testResult);
            
            if (isInstanceFailed)
                return;

            bool isRequested = _samsungGameObject.GetOwnedList(SamsungGameObject.ItemType.all, productList =>
            {
                if (productList.errorInfo.IsSuccess == false)
                    Debug.LogError("Failed to get owned Samsung products: " + GetErrorMessage(productList.errorInfo));

                var ownedProducts = productList.results ?? new List<SamsungGameObject.OwnedProductVo>();
                foreach (var item in ownedProducts)
                {
                    // A consumable in this list was paid for, but not consumed yet. It is loaded with not owned products
                    if (FindProduct(item.mItemId) is IAPConsumable)
                        continue;

                    _productsInfo[item.mItemId] = new ProductData()
                    {
                        Id = item.mItemId,
                        IsOwned = true,
                        Price = item.mItemPriceString
                    };
                }

                AcknowledgeUnfinishedPurchases(ownedProducts, 
                    () => ConsumeUnfinishedPurchases(ownedProducts, LoadNotOwnedProducts));
            });
            if (isRequested == false)
                _callbacks.InitializeFailed?.Invoke("Samsung IAP did not accept the owned products request!");

            void LoadNotOwnedProducts()
            {
                string mergedIds = _premiumProducts
                    .Where(product => !_productsInfo.ContainsKey(product.GetId()))
                    .Aggregate("", (current, product) => current + (product.GetId() + ", "));
                mergedIds = _additionalProducts
                    .Where(product => !_productsInfo.ContainsKey(product.GetId()))
                    .Aggregate(mergedIds, (current, product) => current + (product.GetId() + ", "));

                // Nothing left to load. An empty string would request every product of the app
                if (string.IsNullOrEmpty(mergedIds))
                {
                    _callbacks.Initialized?.Invoke();
                    return;
                }

                mergedIds = mergedIds.TrimEnd(',', ' ');
                
                Debug.Log(mergedIds);
                _samsungGameObject.GetProductsDetails(mergedIds, productList =>
                {
                    if (productList.results is not { Count: > 0 })
                    {
                        _callbacks.InitializeFailed?.Invoke(productList.errorInfo.errorString);
                        return;
                    }
                    
                    foreach (var item in productList.results)
                    {
                        _productsInfo[item.mItemId] = new ProductData()
                        {
                            Id = item.mItemId,
                            IsOwned = false,
                            Price = item.mItemPriceString
                        };
                    }
                    
                    _callbacks.Initialized?.Invoke();
                });
            }
#endif
        }

        protected override void PurchaseProduct(IAPProductBase product)
        {
#if UNITY_EDITOR
            bool isPurchased =
                UnityEditor.EditorUtility.DisplayDialog("Purchase confirm", "Is purchase successful?", "Success", "Cancel");     
            if (isPurchased)
            {
                _isDebugPremium = true;
                _callbacks.ProductPurchased?.Invoke(product);
            }
            else
            {
                _callbacks.ProductPurchaseFailed?.Invoke( product, "User cancelled");
            }
#else
            if (_currentPurchasedItem != null)
            {
                _callbacks.ProductPurchaseFailed?.Invoke(product, "IAP already has a pending purchasing transaction!");
                return;
            }
            
            _currentPurchasedItem = product;
            
            bool isRequested = _samsungGameObject.StartPayment(product.GetId(), args =>
            {
                // On success errorString is not empty ("Your purchase is complete."), so only the code tells the result
                if (args.errorInfo.IsSuccess == false)
                {
                    FailCurrentPurchase(GetErrorMessage(args.errorInfo));
                    return;
                }

                if (product is IAPConsumable)
                {
                    ConsumeCurrentPurchase(args.results.mPurchaseId);
                    return;
                }

                if (_productsInfo.TryGetValue(product.GetId(), out var data) == false)
                    data = new ProductData() { Id = product.GetId(), Price = args.results.mItemPriceString };
                data.IsOwned = true;
                _productsInfo[product.GetId()] = data;

                // The payment is already done, so the result does not depend on acknowledgement.
                // If it fails, it is repeated on the next initialization
                Acknowledge(args.results.mPurchaseId, null);
                CompleteCurrentPurchase();
            });
            if (isRequested == false)
                FailCurrentPurchase("Samsung IAP did not accept the payment request!");
#endif
        }

        private void ConsumeCurrentPurchase(string purchaseId)
        {
            bool isRequested = _samsungGameObject.ConsumePurchasedItems(purchaseId, consumedList =>
            {
                if (IsConsumed(consumedList, purchaseId))
                    CompleteCurrentPurchase();
                else
                    FailCurrentPurchase("Failed to consume: " + GetErrorMessage(consumedList.errorInfo));
            });
            if (isRequested == false)
                FailCurrentPurchase("Samsung IAP did not accept the consume request!");
        }

        private void CompleteCurrentPurchase()
        {
            // Cleared first, so a new purchase can be started from the callback
            var product = _currentPurchasedItem;
            _currentPurchasedItem = null;
            _callbacks.ProductPurchased?.Invoke(product);
        }

        private void FailCurrentPurchase(string message)
        {
            var product = _currentPurchasedItem;
            _currentPurchasedItem = null;
            _callbacks.ProductPurchaseFailed?.Invoke(product, message);
        }

        /// <summary>
        /// Acknowledges purchases that were not acknowledged earlier (e.g. the app was closed during the payment)
        /// </summary>
        private void AcknowledgeUnfinishedPurchases(List<SamsungGameObject.OwnedProductVo> ownedProducts, Action onComplete)
        {
            string purchaseIds = string.Join(",", ownedProducts
                .Where(item => item.mConsumableYN != "Y" && FindProduct(item.mItemId) is not IAPConsumable &&
                               item.AcknowledgedStatus == SamsungGameObject.AcknowledgedStatus.NOT_ACKNOWLEDGED)
                .Select(item => item.mPurchaseId));

            if (string.IsNullOrEmpty(purchaseIds))
                onComplete.Invoke();
            else
                Acknowledge(purchaseIds, onComplete);
        }

        /// <summary>
        /// Consumes and gives to the user consumables that were paid for, but not consumed earlier
        /// </summary>
        private void ConsumeUnfinishedPurchases(List<SamsungGameObject.OwnedProductVo> ownedProducts, Action onComplete)
        {
            var unfinished = ownedProducts.Where(item => FindProduct(item.mItemId) is IAPConsumable).ToArray();
            if (unfinished.Length == 0)
            {
                onComplete.Invoke();
                return;
            }

            string purchaseIds = string.Join(",", unfinished.Select(item => item.mPurchaseId));
            bool isRequested = _samsungGameObject.ConsumePurchasedItems(purchaseIds, consumedList =>
            {
                foreach (var item in unfinished)
                {
                    if (IsConsumed(consumedList, item.mPurchaseId) == false)
                    {
                        Debug.LogError($"Failed to consume {item.mItemId}: {GetErrorMessage(consumedList.errorInfo)}");
                        continue;
                    }

                    try
                    {
                        _callbacks.ProductPurchased?.Invoke(FindProduct(item.mItemId));
                    }
                    catch (Exception e)
                    {
                        // An error in a game's handler must not stop the initialization
                        Debug.LogException(e);
                    }
                }

                onComplete.Invoke();
            });
            if (isRequested == false)
                onComplete.Invoke();
        }

        private void Acknowledge(string purchaseIds, Action onComplete)
        {
            bool isRequested = _samsungGameObject.AcknowledgePurchases(purchaseIds, result =>
            {
                if (result.errorInfo.IsSuccess == false)
                    Debug.LogError("Failed to acknowledge Samsung purchases: " + GetErrorMessage(result.errorInfo));

                onComplete?.Invoke();
            });
            if (isRequested)
                return;

            Debug.LogWarning("Samsung IAP did not accept the acknowledge request. Galaxy Store may be older than 4.5.90");
            onComplete?.Invoke();
        }

        private IAPProductBase FindProduct(string id)
        {
            return _premiumProducts.Concat(_additionalProducts).FirstOrDefault(product => product.GetId() == id);
        }

        private static bool IsConsumed(SamsungGameObject.ConsumedList consumedList, string purchaseId)
        {
            return consumedList.errorInfo.IsSuccess && consumedList.results != null &&
                   consumedList.results.Any(item => item.mPurchaseId == purchaseId && item.mStatusCode == 0);
        }

        private static string GetErrorMessage(SamsungGameObject.ErrorVo error)
        {
            return $"{error.errorString} (code {error.errorCode})";
        }

#else
        public override string GetProductCost(IAPProductBase product)
        {
            throw new NotImplementedException();
        }

        public override bool IsProductOwned(IAPProductBase product)
        {
            throw new NotImplementedException();
        }

        public override void RestorePurchases()
        {
            throw new NotImplementedException();
        }

        protected override void Initialize(EventCallbackCollection callbacksToInvoke)
        {
            throw new NotImplementedException();
        }

        protected override void PurchaseProduct(IAPProductBase product)
        {
            throw new NotImplementedException();
        }
#endif
    }
}
