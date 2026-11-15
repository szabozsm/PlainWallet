using System;
using System.Text.Json;
using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;
using PlainWallet.Data;
using PlainWallet.Models;

namespace PlainWallet.Services;

public class ImportService
{
        private static readonly SemaphoreSlim ImportLock = new(1, 1);
        private readonly IServiceProvider _services;
        public ImportService(IServiceProvider services)
        {
                this._services = services;

        }

        public object GetDataToExport()
        {
                using var innerScope = _services.CreateScope();
                using var db = innerScope.ServiceProvider.GetRequiredService<CardDbContext>();
                var cards = db.Cards.ToList();

                cards.ForEach(c => c.JsonLastChanged = c.LastChanged);

                var exportData = new
                {
                        Version = "1.0",
                        ExportDate = DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss"),
                        Cards = cards
                };

                return exportData;
        }

        public async Task<int> ImportData(string json)
        {
                if (string.IsNullOrWhiteSpace(json))
                        return -1;

                await ImportLock.WaitAsync();
                try
                {
                        var cardCount = await Task.Run(() => ImportDataCore(json));
                        if (cardCount >= 0)
                                await CardStore.RefreshFromDatabaseAsync();

                        return cardCount;
                }
                finally
                {
                        ImportLock.Release();
                }
        }

        private int ImportDataCore(string json)
        {
                var importData = JsonSerializer.Deserialize<ImportedData>(json, new JsonSerializerOptions
                {
                        PropertyNameCaseInsensitive = true,
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });

                var cardCount = 0;
                if (importData?.Cards != null)
                {
                        using var innerScope0 = _services.CreateScope();
                        using var db = innerScope0.ServiceProvider.GetRequiredService<CardDbContext>();

                        foreach (var card in importData.Cards)
                        {
                                card.SetLastChangedFromSync(card.JsonLastChanged);
                                var tracked = db.Cards.Local.FirstOrDefault(x => x.Id == card.Id) ?? db.Cards.Find(card.Id);
                                if (tracked == null)
                                {
                                        db.Cards.Add(card);
                                        cardCount++;
                                }
                                else
                                {
                                        if (card.JsonLastChanged > tracked.LastChanged ||
                                            (card.JsonLastChanged == tracked.LastChanged && HasCardDataChanged(card, tracked)))
                                        {
                                                db.Entry(tracked).CurrentValues.SetValues(card);
                                                cardCount++;
                                        }
                                }
                        }

                        db.SaveChanges();
                        return cardCount;
                }
                return -1;
        }

        private static bool HasCardDataChanged(MembershipCard incoming, MembershipCard current)
        {
                return !incoming.BackgroundColor.Equals(current.BackgroundColor) ||
                       incoming.LogoKind != current.LogoKind ||
                       incoming.BarcodeTypeValue != current.BarcodeTypeValue ||
                       incoming.CardNumber != current.CardNumber ||
                       incoming.Id != current.Id ||
                       !ByteArraysEqual(incoming.LogoData, current.LogoData) ||
                       incoming.LogoUri != current.LogoUri ||
                       incoming.LogoUrl != current.LogoUrl ||
                       incoming.Name != current.Name ||
                       incoming.Notes != current.Notes;
        }

        private static bool ByteArraysEqual(byte[]? first, byte[]? second)
        {
                return first is null
                        ? second is null
                        : second is not null && first.AsSpan().SequenceEqual(second);
        }

        public Task UploadData()
        {
                return GetSelectedStorageProvider() switch
                {
                        StorageProvider.ExtendsClass => UploadExtendsClassData(),
                        StorageProvider.JsonBin => UploadJsonBinData(),
                        StorageProvider.JsonStorage => UploadJsonStorageData(),
                        _ => throw new InvalidOperationException("Unknown storage provider.")
                };
        }

        public Task DownloadData()
        {
                return GetSelectedStorageProvider() switch
                {
                        StorageProvider.ExtendsClass => DownloadExtendsClassData(),
                        StorageProvider.JsonBin => DownloadJsonBinData(),
                        StorageProvider.JsonStorage => DownloadJsonStorageData(),
                        _ => throw new InvalidOperationException("Unknown storage provider.")
                };
        }

        private async Task UploadExtendsClassData()
        {
                try
                {
                        var data = GetDataToExport();
                        string bucketId = await GetBucketId();
                        var cli = _services.GetRequiredService<IExtendsClassClient>();
                        await cli.BinPUTAsync(data, bucketId);
                }
                catch (WifiOnlySyncSkippedException)
                {
                }
                catch (Exception ex)
                {
                        await Toast.Make($"Failed to upload data to extendsclass.com: {ex.Message}", ToastDuration.Long).Show();
                }
        }

        private async Task DownloadExtendsClassData()
        {
                try
                {
                        string bucketId = await GetBucketId();
                        var cli = _services.GetRequiredService<IExtendsClassClient>();
                        var data = await cli.BinGETAsync(bucketId);
                        if (data is not null)
                        {
                                string json = data.ToString() ?? string.Empty;
                                if (!string.IsNullOrEmpty(json))
                                {
                                        await ImportData(json);
                                }
                        }
                }
                catch (WifiOnlySyncSkippedException)
                {
                }
                catch (Exception ex)
                {
                        await Toast.Make($"Failed to download data from extendsclass.com: {ex.Message}", ToastDuration.Long).Show();
                }
        }

        private static StorageProvider GetSelectedStorageProvider() =>
                (SettingsStore.UseJsonBin, SettingsStore.UseJsonStorage) switch
                {
                        (true, _) => StorageProvider.JsonBin,
                        (false, true) => StorageProvider.JsonStorage,
                        _ => StorageProvider.ExtendsClass
                };

        private enum StorageProvider
        {
                ExtendsClass,
                JsonBin,
                JsonStorage
        }

        private async Task UploadJsonBinData()
        {
                try
                {
                        var client = _services.GetRequiredService<JsonBinClient>();
                        var data = GetDataToExport();
                        if (string.IsNullOrWhiteSpace(SettingsStore.JsonBinBinId))
                        {
                                SettingsStore.JsonBinBinId = await client.CreateBinAsync(
                                        data,
                                        SettingsStore.JsonBinAccessKey);
                                await SettingsStore.SaveAsync();
                        }
                        else
                        {
                                await client.UpdateBinAsync(
                                        data,
                                        SettingsStore.JsonBinBinId,
                                        SettingsStore.JsonBinAccessKey);
                        }
                }
                catch (WifiOnlySyncSkippedException)
                {
                }
                catch (Exception ex)
                {
                        await Toast.Make($"Failed to upload data to jsonbin.io: {ex.Message}", ToastDuration.Long).Show();
                }
        }

        private async Task DownloadJsonBinData()
        {
                try
                {
                        var client = _services.GetRequiredService<JsonBinClient>();
                        if (string.IsNullOrWhiteSpace(SettingsStore.JsonBinBinId))
                        {
                                SettingsStore.JsonBinBinId = await client.CreateBinAsync(
                                        GetDataToExport(),
                                        SettingsStore.JsonBinAccessKey);
                                await SettingsStore.SaveAsync();
                                return;
                        }

                        var json = await client.GetBinRecordAsync(
                                SettingsStore.JsonBinBinId,
                                SettingsStore.JsonBinAccessKey);
                        await ImportData(json);
                }
                catch (WifiOnlySyncSkippedException)
                {
                }
                catch (Exception ex)
                {
                        await Toast.Make($"Failed to download data from jsonbin.io: {ex.Message}", ToastDuration.Long).Show();
                }
        }

        private async Task UploadJsonStorageData()
        {
                try
                {
                        var client = _services.GetRequiredService<JsonStorageClient>();
                        var data = GetDataToExport();
                        if (string.IsNullOrWhiteSpace(SettingsStore.JsonStorageUserId) ||
                            string.IsNullOrWhiteSpace(SettingsStore.JsonStorageItemId))
                        {
                                var resourceIds = await client.CreateAsync(
                                        data,
                                        SettingsStore.JsonStorageApiKey);
                                SettingsStore.JsonStorageUserId = resourceIds.UserId;
                                SettingsStore.JsonStorageItemId = resourceIds.ItemId;
                                await SettingsStore.SaveAsync();
                        }
                        else
                        {
                                await client.UpdateAsync(
                                        data,
                                        SettingsStore.JsonStorageUserId,
                                        SettingsStore.JsonStorageItemId,
                                        SettingsStore.JsonStorageApiKey);
                        }
                }
                catch (WifiOnlySyncSkippedException)
                {
                }
                catch (Exception ex)
                {
                        await Toast.Make($"Failed to upload data to JsonStorage.net: {ex.Message}", ToastDuration.Long).Show();
                }
        }

        private async Task DownloadJsonStorageData()
        {
                try
                {
                        var client = _services.GetRequiredService<JsonStorageClient>();
                        if (string.IsNullOrWhiteSpace(SettingsStore.JsonStorageUserId) ||
                            string.IsNullOrWhiteSpace(SettingsStore.JsonStorageItemId))
                        {
                                var resourceIds = await client.CreateAsync(
                                        GetDataToExport(),
                                        SettingsStore.JsonStorageApiKey);
                                SettingsStore.JsonStorageUserId = resourceIds.UserId;
                                SettingsStore.JsonStorageItemId = resourceIds.ItemId;
                                await SettingsStore.SaveAsync();
                                return;
                        }

                        var json = await client.GetAsync(
                                SettingsStore.JsonStorageUserId,
                                SettingsStore.JsonStorageItemId,
                                SettingsStore.JsonStorageApiKey);
                        await ImportData(json);
                }
                catch (WifiOnlySyncSkippedException)
                {
                }
                catch (Exception ex)
                {
                        await Toast.Make($"Failed to download data from JsonStorage.net: {ex.Message}", ToastDuration.Long).Show();
                }
        }

        private async Task<string> GetBucketId()
        {
                if (string.IsNullOrEmpty(SettingsStore.BucketId))
                {
                        var cli = _services.GetRequiredService<IExtendsClassClient>();
                        var res = await cli.BinPOSTAsync();
                        SettingsStore.BucketId = res.Id;

                        await SettingsStore.SaveAsync();
                }

                return SettingsStore.BucketId ?? string.Empty;
        }

        private class ImportedData
        {
                public List<MembershipCard>? Cards { get; set; }
        }
}