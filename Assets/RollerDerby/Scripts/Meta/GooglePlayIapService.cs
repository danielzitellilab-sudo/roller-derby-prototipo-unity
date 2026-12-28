using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.Purchasing.Extension;

namespace RollerDerby
{
    /// <summary>
    /// Native Unity IAP bridge. Android product IDs must match the consumable products in Google Play Console.
    /// This uses a local code catalog, so no Remote Catalog or UGS authentication is required for the native store.
    /// </summary>
    public class GooglePlayIapService : MonoBehaviour
    {
        public const string WheelsSmallProductId = "rollerderby_wheels_500";
        public const string WheelsMediumProductId = "rollerderby_wheels_1500";
        public const string WheelsLargeProductId = "rollerderby_wheels_4000";

        private StoreController storeController;
        private bool connected;
        private bool productsReady;
        private readonly HashSet<string> fetchedProductIds = new HashSet<string>();
        private string lastStatus = "La tienda se activa en Android mediante Google Play.";

        public bool IsAvailable => connected && productsReady;
        public string LastStatus => lastStatus;
        public event Action StoreStateChanged;

        private async void Start()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            await InitializeStore();
#else
            lastStatus = "Compras reales disponibles al ejecutar la app Android instalada desde Google Play.";
            StoreStateChanged?.Invoke();
#endif
        }

        private async Task InitializeStore()
        {
            try
            {
                storeController = UnityIAPServices.StoreController();
                storeController.OnStoreDisconnected += OnStoreDisconnected;
                storeController.OnProductsFetched += OnProductsFetched;
                storeController.OnProductsFetchFailed += OnProductsFetchFailed;
                storeController.OnPurchasePending += OnPurchasePending;
                await storeController.Connect();
                connected = true;

                CatalogProvider catalog = new CatalogProvider();
                catalog.AddProduct(WheelsSmallProductId, ProductType.Consumable);
                catalog.AddProduct(WheelsMediumProductId, ProductType.Consumable);
                catalog.AddProduct(WheelsLargeProductId, ProductType.Consumable);
                catalog.FetchProducts(storeController.FetchProductsWithNoRetries);
                lastStatus = "Conectado a Google Play. Consultando productos…";
                StoreStateChanged?.Invoke();
            }
            catch (Exception ex)
            {
                lastStatus = "No se pudo conectar con Google Play: " + ex.Message;
                Debug.LogError(lastStatus);
                StoreStateChanged?.Invoke();
            }
        }

        private void OnProductsFetched(List<Product> products)
        {
            fetchedProductIds.Clear();
            if (products != null)
            {
                foreach (Product product in products)
                {
                    if (product != null && product.definition != null && !string.IsNullOrEmpty(product.definition.id))
                        fetchedProductIds.Add(product.definition.id);
                }
            }

            productsReady = fetchedProductIds.Count > 0;
            lastStatus = productsReady
                ? "Productos de Google Play disponibles."
                : "Google Play no devolvió los productos configurados.";
            if (connected && storeController != null) storeController.FetchPurchases();
            StoreStateChanged?.Invoke();
        }

        private void OnProductsFetchFailed(ProductFetchFailed failure)
        {
            lastStatus = "No se pudieron cargar los productos de Google Play: " + failure.FailureReason;
            Debug.LogWarning(lastStatus);
            StoreStateChanged?.Invoke();
        }

        private void OnStoreDisconnected(StoreConnectionFailureDescription failure)
        {
            connected = false;
            productsReady = false;
            fetchedProductIds.Clear();
            lastStatus = "Google Play desconectado: " + failure.message;
            StoreStateChanged?.Invoke();
        }

        public void PurchaseWheels(string productId)
        {
            if (!IsAvailable || storeController == null)
            {
                lastStatus = "La compra no está disponible. Revisá la conexión y los productos de Google Play.";
                StoreStateChanged?.Invoke();
                return;
            }
            if (!fetchedProductIds.Contains(productId))
            {
                lastStatus = "El producto " + productId + " no está publicado o no está disponible en Google Play Console.";
                StoreStateChanged?.Invoke();
                return;
            }
            lastStatus = "Abriendo Google Play para procesar la compra…";
            StoreStateChanged?.Invoke();
            storeController.PurchaseProduct(productId);
        }

        private void OnPurchasePending(PendingOrder order)
        {
            if (order == null || storeController == null) return;
            bool fulfilled = false;
            foreach (var cartItem in order.CartOrdered.Items())
            {
                string productId = cartItem.Product.definition.id;
                int wheels = GetWheelsForProduct(productId);
                if (wheels > 0)
                {
                    RollerDerbyGameRuntime runtime = RollerDerbyGameRuntime.Instance;
                    if (runtime != null)
                    {
                        string transactionId = order.Info != null ? order.Info.TransactionID : null;
                        // GrantPurchasedWheels persists the transaction ID together with the reward.
                        // If Google Play redelivers this pending order after an interrupted session,
                        // the reward is not duplicated but the order can still be confirmed.
                        bool newlyGranted = runtime.GrantPurchasedWheels(wheels, transactionId);
                        if (newlyGranted) lastStatus = "Compra completada. Las ruedas se agregaron a tu cuenta.";
                        else lastStatus = "Esta transacción ya estaba aplicada. Se confirmó sin duplicar las ruedas.";
                        fulfilled = true;
                    }
                }
            }

            if (fulfilled)
            {
                // Acknowledge the Google Play transaction only after applying the local entitlement.
                storeController.ConfirmPurchase(order);
            }
            else
            {
                lastStatus = "Compra recibida con un producto desconocido. No se confirmó para evitar perder el contenido.";
                Debug.LogError(lastStatus);
            }
            StoreStateChanged?.Invoke();
        }

        private int GetWheelsForProduct(string productId)
        {
            switch (productId)
            {
                case WheelsSmallProductId: return 500;
                case WheelsMediumProductId: return 1500;
                case WheelsLargeProductId: return 4000;
                default: return 0;
            }
        }

        private void OnDestroy()
        {
            if (storeController == null) return;
            storeController.OnStoreDisconnected -= OnStoreDisconnected;
            storeController.OnProductsFetched -= OnProductsFetched;
            storeController.OnProductsFetchFailed -= OnProductsFetchFailed;
            storeController.OnPurchasePending -= OnPurchasePending;
        }
    }
}
