using UnityEngine;
#if SAMSUNG_BUILD
using System;
using System.Collections.Generic;
#endif

namespace Core.Services.Purchasing.Samsung
{
    public class SamsungGameObject : MonoBehaviour
    {
        public enum BuildMode
        {
            Development,
            Production
        }

        public enum TestResult
        {
            Success,
            Failure
        }

#if SAMSUNG_BUILD
        private AndroidJavaObject _iapInstance;
        
        public void Initialize(AndroidJavaObject iapInstance, Action initializeFailed, BuildMode buildMode = BuildMode.Production, TestResult testResult = TestResult.Success)
        {
            using AndroidJavaClass cls =
                new AndroidJavaClass("com.samsung.android.sdk.iap.lib.activity.SamsungIAPFragment");

            cls.CallStatic("init", gameObject.name);
            
            _iapInstance = cls.CallStatic<AndroidJavaObject>("getInstance");
            if (_iapInstance == null)
            {
                initializeFailed?.Invoke();
                return;
            }

            if (buildMode == BuildMode.Production)
            {
                SetOperationMode(OperationMode.OPERATION_MODE_PRODUCTION);
            }
            else
            {
                switch (testResult)
                {
                    case TestResult.Success:
                        SetOperationMode(OperationMode.OPERATION_MODE_TEST);
                        break;
                    case TestResult.Failure:
                        SetOperationMode(OperationMode.OPERATION_MODE_TEST_FAILURE);
                        break;
                }
            }
        }
        
        #region SDK Implementation

        public System.Action<ProductInfoList> onGetProductsDetailsListener;
        public System.Action<PurchasedInfo> onStartPaymentListener;
        public System.Action<ConsumedList> onConsumePurchasedItemListener;
        public System.Action<AcknowledgeList> onAcknowledgePurchasesListener;
        public System.Action<OwnedProductList> onGetOwenedListListener;
        public System.Action<PromotionEligibilityList> onGetPromotionEligibilityListener;
        public System.Action<PurchasedInfo> onChangeSubscriptionPlanListener;

        #region IAP Functions

        internal void SetOperationMode(OperationMode mode)
        {
            _iapInstance.Call("setOperationMode", mode.ToString());
        }

        internal void GetProductsDetails(string itemIDs, System.Action<ProductInfoList> listener)
        {
            onGetProductsDetailsListener = listener;
            _iapInstance.Call("getProductDetails", itemIDs);
        }

        // The methods below return false when the SDK did not accept the request. The listener is not invoked then.

        internal bool GetOwnedList(ItemType itemType, System.Action<OwnedProductList> listener)
        {
            onGetOwenedListListener = listener;
            if (_iapInstance.Call<bool>("getOwnedList", itemType.ToString()))
                return true;

            onGetOwenedListListener = null;
            return false;
        }

        /// <param name="obfuscatedAccountId">Optional hashed user id: 64 characters at most, no personal data</param>
        /// <param name="obfuscatedProfileId">Optional hashed profile id. Requires <paramref name="obfuscatedAccountId"/></param>
        internal bool StartPayment(string itemID, System.Action<PurchasedInfo> listener, string obfuscatedAccountId = "", string obfuscatedProfileId = "")
        {
            onStartPaymentListener = listener;
            if (_iapInstance.Call<bool>("startPayment", itemID, obfuscatedAccountId ?? "", obfuscatedProfileId ?? ""))
                return true;

            onStartPaymentListener = null;
            return false;
        }

        public bool ConsumePurchasedItems(string purchaseIDs, System.Action<ConsumedList> listener)
        {
            onConsumePurchasedItemListener = listener;
            if (_iapInstance.Call<bool>("consumePurchasedItems", purchaseIDs))
                return true;

            onConsumePurchasedItemListener = null;
            return false;
        }

        /// <summary>
        /// Requires Galaxy Store 4.5.90 or higher, returns false on older versions
        /// </summary>
        public bool AcknowledgePurchases(string purchaseIDs, System.Action<AcknowledgeList> listener)
        {
            onAcknowledgePurchasesListener = listener;
            if (_iapInstance.Call<bool>("acknowledgePurchases", purchaseIDs))
                return true;

            onAcknowledgePurchasesListener = null;
            return false;
        }

        public bool GetPromotionEligibility(string itemIDs, System.Action<PromotionEligibilityList> listener)
        {
            onGetPromotionEligibilityListener = listener;
            if (_iapInstance.Call<bool>("getPromotionEligibility", itemIDs))
                return true;

            onGetPromotionEligibilityListener = null;
            return false;
        }

        /// <param name="obfuscatedAccountId">Optional hashed user id: 64 characters at most, no personal data</param>
        /// <param name="obfuscatedProfileId">Optional hashed profile id. Requires <paramref name="obfuscatedAccountId"/></param>
        public bool ChangeSubscriptionPlan(string oldItemID, string newItemID, ProrationMode prorationMode, System.Action<PurchasedInfo> listener, string obfuscatedAccountId = "", string obfuscatedProfileId = "")
        {
            onChangeSubscriptionPlanListener = listener;
            if (_iapInstance.Call<bool>("changeSubscriptionPlan", oldItemID, newItemID, prorationMode.ToString(), obfuscatedAccountId ?? "", obfuscatedProfileId ?? ""))
                return true;

            onChangeSubscriptionPlanListener = null;
            return false;
        }

        #endregion

        #region Callback Functions

        public void OnGetProductsDetails(string resultJSON)
        {
            Debug.Log("OnGetProductsDetails : " + resultJSON);
            ProductInfoList productList = JsonUtility.FromJson<ProductInfoList>(resultJSON);
            Debug.Log("OnGetProductsDetails cnt:" + productList.results.Count);
            for (int i = 0; i < productList.results.Count; ++i)
                Debug.Log("onGetProductsDetails: " + productList.results[i].mItemName);

            onGetProductsDetailsListener?.Invoke(productList);
        }

        public void OnGetOwnedProducts(string resultJSON)
        {
            Debug.Log("onGetOwnedProducts");
            OwnedProductList ownedList = JsonUtility.FromJson<OwnedProductList>(resultJSON);
            Debug.Log("onGetOwnedProducts cnt:" + ownedList.results.Count);
            for (int i = 0; i < ownedList.results.Count; ++i)
            {
                Debug.Log("onGetOwnedProducts: " + ownedList.results[i].mItemName);
                setSubscriptionPriceChangeVo(ownedList.results[i]);
            }

            onGetOwenedListListener?.Invoke(ownedList);
        }

        private void setSubscriptionPriceChangeVo(OwnedProductVo ownedItem)
        {
            if (string.IsNullOrEmpty(ownedItem.changeSubscriptionPrices))
            {
                return;
            }

            InnerSubscriptionPriceChangeVo innerSubscriptionPriceChangeVo = JsonUtility.FromJson<InnerSubscriptionPriceChangeVo>(ownedItem.changeSubscriptionPrices);
            ownedItem.changeSubscriptionPrices = "";

            ownedItem.subscriptionPriceChangeVo = new SubscriptionPriceChangeVo(innerSubscriptionPriceChangeVo);
        }

        public void OnConsumePurchasedItems(string resultJSON)
        {
            Debug.Log("OnConsumePurchasedItems : " + resultJSON);
            ConsumedList consumedList = JsonUtility.FromJson<ConsumedList>(resultJSON);
            Debug.Log("OnConsumePurchasedItems cnt:" + consumedList.results.Count);
            for (int i = 0; i < consumedList.results.Count; ++i)
            {
                Debug.Log("OnConsumePurchasedItems: " + consumedList.results[i].mPurchaseId);
            }

            onConsumePurchasedItemListener?.Invoke(consumedList);
        }

        public void OnAcknowledgePurchases(string resultJSON)
        {
            Debug.Log("OnAcknowledgePurchases : " + resultJSON);
            AcknowledgeList acknowledgeList = JsonUtility.FromJson<AcknowledgeList>(resultJSON);

            onAcknowledgePurchasesListener?.Invoke(acknowledgeList);
        }

        public void OnPayment(string resultJSON)
        {
            Debug.Log("onPayment: " + resultJSON);
            PurchasedInfo purchasedInfo = JsonUtility.FromJson<PurchasedInfo>(resultJSON);

            onStartPaymentListener?.Invoke(purchasedInfo);
        }

        public void OnGetPromotionEligibility(string resultJSON)
        {
            Debug.Log("onGetPromotionEligibility : " + resultJSON);
            PromotionEligibilityList promotionEligibilityList = JsonUtility.FromJson<PromotionEligibilityList>(resultJSON);
            Debug.Log("onGetPromotionEligibility cnt:" + promotionEligibilityList.results.Count);
            for (int i = 0; i < promotionEligibilityList.results.Count; ++i)
            {
                Debug.Log("onGetPromotionEligibility: " + promotionEligibilityList.results[i].itemID);
            }

            onGetPromotionEligibilityListener?.Invoke(promotionEligibilityList);
        }

        public void OnChangeSubscriptionPlan(string resultJSON)
        {
            Debug.Log("onChangeSubscriptionPlan: " + resultJSON);
            PurchasedInfo purchasedInfo = JsonUtility.FromJson<PurchasedInfo>(resultJSON);

            onChangeSubscriptionPlanListener?.Invoke(purchasedInfo);
        }

        #endregion
        
        #region Value Objects

        public enum OperationMode
        {
            OPERATION_MODE_TEST_FAILURE,
            OPERATION_MODE_PRODUCTION,
            OPERATION_MODE_TEST
        }

        public enum ItemType
        {
            item,
            subscription,
            all
        }

        public enum ProrationMode
        {
            INSTANT_PRORATED_DATE,
            INSTANT_PRORATED_CHARGE,
            INSTANT_NO_PRORATION,
            DEFERRED
        }

        public enum PriceChangeMode
        {
            PRICE_INCREASE_USER_AGREEMENT_REQUIRED = 0,
            PRICE_INCREASE_NO_USER_AGREEMENT_REQUIRED = 1,
            PRICE_DECREASE = 2
        }

        public enum AcknowledgedStatus
        {
            UNSUPPORTED,
            NOT_ACKNOWLEDGED,
            ACKNOWLEDGED
        }

        public enum MinorStatus
        {
            UNIDENTIFIED,
            NOT_MINOR,
            MINOR
        }

        [System.Serializable]
        public class ErrorVo
        {
            public int errorCode = 1;
            public string errorString = "";
            public string extraString = "";

            public bool IsSuccess => errorCode == 0;
        }

        [System.Serializable]
        public class ProductInfoList
        {
            public ErrorVo errorInfo;
            public List<ProductVo> results;
        }

        [System.Serializable]
        public class ProductVo
        {
            public string mItemId = "";
            public string mItemName = "";
            public string mItemPrice = "";
            public string mItemPriceString = "";
            public string mCurrencyUnit = "";
            public string mCurrencyCode = "";
            public string mItemDesc = "";
            public string mType = "";
            public string mConsumableYN = "";
            public string mItemImageUrl = "";
            public string mItemDownloadUrl = "";
            public string mReserved1 = "";
            public string mReserved2 = "";
            public string mFreeTrialPeriod = "";
            public string mSubscriptionDurationUnit = "";
            public string mSubscriptionDurationMultiplier = "";
            public string mTieredPrice = "";
            public string mTieredPriceString = "";
            public string mTieredSubscriptionYN = "";
            public string mTieredSubscriptionDurationUnit = "";
            public string mTieredSubscriptionDurationMultiplier = "";
            public string mTieredSubscriptionCount = "";
            public string mShowStartDate = "";
            public string mShowEndDate = "";
        }

        [System.Serializable]
        public class OwnedProductList
        {
            public ErrorVo errorInfo;
            public List<OwnedProductVo> results;
        }

        [System.Serializable]
        public class OwnedProductVo
        {
            public string mItemId = "";
            public string mItemName = "";
            public string mItemPrice = "";
            public string mItemPriceString = "";
            public string mCurrencyUnit = "";
            public string mCurrencyCode = "";
            public string mItemDesc = "";
            public string mType = "";
            public string mConsumableYN = "";
            public string mSubscriptionEndDate = "";
            public string mPaymentId = "";
            public string mPurchaseId = "";
            public string mPurchaseDate = "";
            public string mPassThroughParam = "";
            public string changeSubscriptionPrices = "";
            public SubscriptionPriceChangeVo subscriptionPriceChangeVo;
            public string obfuscatedAccountId = "";
            public string obfuscatedProfileId = "";
            public string acknowledgeYN = "";

            public AcknowledgedStatus AcknowledgedStatus => acknowledgeYN switch
            {
                "Y" => AcknowledgedStatus.ACKNOWLEDGED,
                "N" => AcknowledgedStatus.NOT_ACKNOWLEDGED,
                _ => AcknowledgedStatus.UNSUPPORTED
            };
        }

        [System.Serializable]
        public class InnerSubscriptionPriceChangeVo
        {
            public string appName = "";
            public string itemName = "";
            public string subscriptionPaymentFreqUnit = "";
            public string subscriptionPaymentFreqN = "";
            public string startDate = "";
            public double originalLocalPrice = 0.0;
            public string originalLocalPriceString = "";
            public double newLocalPrice = 0.0;
            public string newLocalPriceString = "";
            public string isConsented = "N";        // "N" or "Y"
            public string priceChangeMode = "0";    // 0: PRICE_INCREASE_USER_AGREEMENT_REQUIRED, 1: PRICE_INCREASE_NO_USER_AGREEMENT_REQUIRED, 2: PRICE_DECREASE
        }

        [System.Serializable]
        public class SubscriptionPriceChangeVo
        {
            public string appName = "";
            public string itemName = "";
            public string subscriptionPaymentFreqUnit = "";
            public string subscriptionPaymentFreqN = "";
            public string startDate = "";
            public double originalLocalPrice = 0.0;
            public string originalLocalPriceString = "";
            public double newLocalPrice = 0.0;
            public string newLocalPriceString = "";
            public bool isConsented = false;
            public PriceChangeMode priceChangeMode;

            public SubscriptionPriceChangeVo(InnerSubscriptionPriceChangeVo innerVo)
            {
                this.appName = innerVo.appName;
                this.itemName = innerVo.itemName;
                this.subscriptionPaymentFreqUnit = innerVo.subscriptionPaymentFreqUnit;
                this.subscriptionPaymentFreqN = innerVo.subscriptionPaymentFreqN;
                this.startDate = innerVo.startDate;
                this.originalLocalPrice = innerVo.originalLocalPrice;
                this.originalLocalPriceString = innerVo.originalLocalPriceString;
                this.newLocalPrice = innerVo.newLocalPrice;
                this.newLocalPriceString = innerVo.newLocalPriceString;
                this.isConsented = innerVo.isConsented.Equals("Y");
                try
                {
                    this.priceChangeMode = (PriceChangeMode)Convert.ToInt32(innerVo.priceChangeMode);
                }
                catch (FormatException)
                {
                    this.priceChangeMode = PriceChangeMode.PRICE_INCREASE_USER_AGREEMENT_REQUIRED;
                }
            }
        }

        [System.Serializable]
        public class PurchasedInfo
        {
            public ErrorVo errorInfo;
            public PurchaseVo results;
        }

        [System.Serializable]
        public class PurchaseVo
        {
            public string mItemId = "";
            public string mItemName = "";
            public string mItemPrice = "";
            public string mItemPriceString = "";
            public string mCurrencyUnit = "";
            public string mCurrencyCode = "";
            public string mItemDesc = "";
            public string mType = "";
            public string mConsumableYN = "";
            public string mPaymentId = "";
            public string mPurchaseId = "";
            public string mPurchaseDate = "";
            public string mVerifyUrl = "";
            public string mPassThroughParam = "";
            public string mItemImageUrl = "";
            public string mItemDownloadUrl = "";
            public string mReserved1 = "";
            public string mReserved2 = "";
            public string mOrderId = "";
            public string mUdpSignature = "";
            public string isMinorYN = "";
            public string obfuscatedAccountId = "";
            public string obfuscatedProfileId = "";

            public MinorStatus MinorStatus => isMinorYN switch
            {
                "Y" => MinorStatus.MINOR,
                "N" => MinorStatus.NOT_MINOR,
                _ => MinorStatus.UNIDENTIFIED
            };
        }

        [System.Serializable]
        public class PromotionEligibilityList
        {
            public ErrorVo errorInfo;
            public List<PromotionEligibilityVo> results;
        }

        [System.Serializable]
        public class PromotionEligibilityVo
        {
            public string itemID = "";
            public string pricing = "";
        }

        [System.Serializable]
        public class ConsumedList
        {
            public ErrorVo errorInfo;
            public List<ConsumeVo> results;
        }

        [System.Serializable]
        public class ConsumeVo
        {
            public string mPurchaseId = "";
            public string mStatusString = "";
            public int mStatusCode = 0;
        }

        [System.Serializable]
        public class AcknowledgeList
        {
            public ErrorVo errorInfo;
            public List<AcknowledgeVo> results;
        }

        [System.Serializable]
        public class AcknowledgeVo : ConsumeVo
        {
        }

        #endregion
        #endregion

#endif
    }
}