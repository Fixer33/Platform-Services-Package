using System;
using System.Collections.Generic;
using System.Reflection;
using CI.WSANative.Store;
using Core.Services.Purchasing;
using Core.Services.Purchasing.Products;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Core.Editor.Tests
{
    public class WinStoreIAPTests
    {
        private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

        private WinStoreIAP _iap;
        private IAPSubscription _subscription;
        private IAPConsumable _consumable;
        private List<IAPProductBase> _given, _failed;
        private int _consumeCalls;

        [SetUp]
        public void SetUp()
        {
            _iap = ScriptableObject.CreateInstance<WinStoreIAP>();
            _subscription = Product<IAPSubscription>("sub");
            _consumable = Product<IAPConsumable>("coins");
            _given = new List<IAPProductBase>();
            _failed = new List<IAPProductBase>();
            _consumeCalls = 0;

            typeof(WinStoreIAP).GetField("_products", Private).SetValue(_iap, new Dictionary<string, WSAStoreProduct>
            {
                ["sub"] = new WSAStoreProduct(),
                ["coins"] = new WSAStoreProduct { IsInUserCollection = true },
            });

            var callbacksField = typeof(WinStoreIAP).GetField("_callbacks", Private);
            object callbacks = Activator.CreateInstance(callbacksField.FieldType);
            callbacksField.FieldType.GetField("ProductPurchased").SetValue(callbacks, (Action<IAPProductBase>)_given.Add);
            var failField = callbacksField.FieldType.GetField("ProductPurchaseFailed");
            failField.SetValue(callbacks, Delegate.CreateDelegate(failField.FieldType, this,
                GetType().GetMethod(nameof(OnFailed), Private)));
            callbacksField.SetValue(_iap, callbacks);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_iap);
            Object.DestroyImmediate(_subscription);
            Object.DestroyImmediate(_consumable);
        }

        [Test]
        public void Subscription_IsOwnedRightAfterPurchase()
        {
            Assert.IsFalse(_iap.IsProductOwned(_subscription));
            Purchase(_subscription, WSAStorePurchaseStatus.Succeeded);
            Assert.IsTrue(_iap.IsProductOwned(_subscription));
            CollectionAssert.AreEqual(new[] { _subscription }, _given);
            Assert.AreEqual(0, _consumeCalls);
        }

        [Test]
        public void Subscription_IsNotOwnedAfterCancel()
        {
            Purchase(_subscription, WSAStorePurchaseStatus.NotPurchased);
            Assert.IsFalse(_iap.IsProductOwned(_subscription));
            Assert.IsEmpty(_given);
            Assert.AreEqual(1, _failed.Count);
        }

        [TestCase(WSAStorePurchaseStatus.Succeeded)]
        [TestCase(WSAStorePurchaseStatus.AlreadyPurchased)]
        public void Consumable_IsFulfilledAndGivenOnce(WSAStorePurchaseStatus status)
        {
            Purchase(_consumable, status);
            Assert.AreEqual(1, _consumeCalls);
            CollectionAssert.AreEqual(new[] { _consumable }, _given);
            Assert.IsFalse(_iap.IsProductOwned(_consumable));
        }

        [Test]
        public void Consumable_IsNotGivenWhenFulfillmentFails()
        {
            Purchase(_consumable, WSAStorePurchaseStatus.Succeeded, WSAStoreConsumableStatus.NetworkError);
            Assert.IsEmpty(_given);
            Assert.AreEqual(1, _failed.Count);
        }

        private void Purchase(IAPProductBase product, WSAStorePurchaseStatus status,
            WSAStoreConsumableStatus consumeStatus = WSAStoreConsumableStatus.Succeeded)
        {
            Action<string, int, Action<WSAStoreConsumableResult>> consume = (id, quantity, response) =>
            {
                _consumeCalls++;
                Assert.AreEqual(product.GetId(), id);
                Assert.AreEqual(1, quantity);
                response(new WSAStoreConsumableResult { Status = consumeStatus });
            };
            typeof(WinStoreIAP).GetMethod("HandlePurchaseResult", Private)
                .Invoke(_iap, new object[] { product, new WSAStorePurchaseResult { Status = status }, consume });
        }

        private void OnFailed(IAPProductBase product, string message) => _failed.Add(product);

        private static T Product<T>(string id) where T : IAPProductBase
        {
            var product = ScriptableObject.CreateInstance<T>();
            typeof(IAPProductBase).GetField("_id", Private).SetValue(product, id);
            return product;
        }
    }
}
