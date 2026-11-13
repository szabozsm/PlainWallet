using System.Collections.ObjectModel;
using System.Collections.Specialized;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Maui.ApplicationModel;
using PlainWallet.Data;
using PlainWallet.Models;

namespace PlainWallet.Services;

/// <summary>
/// Shared store for membership cards so MainPage and NewCardPage use the same list.
/// This static store is backed by a SQLite database via EF Core. Call Initialize at startup.
/// </summary>
public static class CardStore
{
    public static ObservableCollection<MembershipCard> Cards { get; } = new();
    public static event EventHandler? CardsRefreshed;
    public static bool IsReplacingCards { get; private set; }
    private static IServiceProvider _services = null!;

    public static async Task InitializeAsync(IServiceProvider services)
    {
        _services = services;
        List<MembershipCard> cards;
        using (var scope = _services.CreateScope())
        {
            var ctx = scope.ServiceProvider.GetRequiredService<CardDbContext>();
            await ctx.Database.EnsureCreatedAsync();
            cards = await ctx.Cards.ToListAsync();
        }

        await MainThread.InvokeOnMainThreadAsync(() => ReplaceCards(cards));
    }

    private async static void OnCardsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        try
        {
            using var innerScope = _services.CreateScope();
            var innerCtx = innerScope.ServiceProvider.GetRequiredService<CardDbContext>();
            if (e.NewItems != null)
            {
                foreach (MembershipCard item in e.NewItems)
                    innerCtx.Cards.Add(item);
            }
            if (e.OldItems != null)
            {
                foreach (MembershipCard item in e.OldItems)
                {
                    var tracked = innerCtx.Cards.Local.FirstOrDefault(x => x.Id == item.Id) ?? innerCtx.Cards.Find(item.Id);
                    if (tracked != null) innerCtx.Cards.Remove(tracked);
                }
            }
            await innerCtx.SaveChangesAsync();

            if (SettingsStore.UseExtendsClass || SettingsStore.UseJsonBin || SettingsStore.UseJsonStorage)
            {
                var importService = _services.GetRequiredService<ImportService>();
                await importService.UploadData();
            }

            if (e.NewItems != null)
            {
                foreach (MembershipCard item in e.NewItems)
                    SubscribeCard(item);
            }
        }
        catch (Exception exception)
        {
            ExceptionReporter.Report(exception, "Card storage error");
        }
    }

    public static async Task RefreshFromDatabaseAsync()
    {
        List<MembershipCard> cards;
        using (var scope = _services.CreateScope())
        {
            var ctx = scope.ServiceProvider.GetRequiredService<CardDbContext>();
            cards = await ctx.Cards.ToListAsync();
        }

        await MainThread.InvokeOnMainThreadAsync(() => ReplaceCards(cards));
    }

    private static void ReplaceCards(IEnumerable<MembershipCard> cards)
    {
        IsReplacingCards = true;
        try
        {
            Cards.CollectionChanged -= OnCardsChanged;
            Cards.Clear();
            foreach (var card in cards)
            {
                Cards.Add(card);
                SubscribeCard(card);
            }
            Cards.CollectionChanged += OnCardsChanged;
        }
        finally
        {
            IsReplacingCards = false;
        }

        CardsRefreshed?.Invoke(null, EventArgs.Empty);
    }

    private static void SubscribeCard(MembershipCard card)
    {
        card.PropertyChanged += (_, args) =>
        {
            _ = HandlePropertyChangedSafelyAsync(card);
        };

        // card.PropertyChanged += (_, args) =>
        // {
        //     using var scope = _services.CreateScope();
        //     var ctx = scope.ServiceProvider.GetRequiredService<CardDbContext>();
        //     var tracked = ctx.Cards.Local.FirstOrDefault(x => x.Id == card.Id) ?? ctx.Cards.Find(card.Id);
        //     if (tracked == null)
        //     {
        //         ctx.Cards.Attach(card);
        //         ctx.Entry(card).State = Microsoft.EntityFrameworkCore.EntityState.Modified;
        //     }
        //     else
        //     {
        //         // Mark the tracked entity as Modified to ensure EF Core detects changes
        //         ctx.Entry(tracked).CurrentValues.SetValues(card);
        //         // ctx.Entry(tracked).State = Microsoft.EntityFrameworkCore.EntityState.Modified;
        //     }
        //     ctx.SaveChanges();
        //     if (SettingsStore.UseExtendsClass)
        //     {
        //         var importService = scope.ServiceProvider.GetRequiredService<ImportService>();
        //         importService.UploadData().GetAwaiter().GetResult();
        //     }
        // };
    }

    private static async Task HandlePropertyChangedAsync(MembershipCard card)
    {
        using var scope = _services.CreateScope();
        var ctx = scope.ServiceProvider.GetRequiredService<CardDbContext>();

        var tracked = ctx.Cards.Local.FirstOrDefault(x => x.Id == card.Id)
                      ?? ctx.Cards.Find(card.Id);

        if (tracked == null)
        {
            ctx.Cards.Attach(card);
            ctx.Entry(card).State = Microsoft.EntityFrameworkCore.EntityState.Modified;
        }
        else
        {
            ctx.Entry(tracked).CurrentValues.SetValues(card);
        }

        await ctx.SaveChangesAsync();

        if (SettingsStore.UseExtendsClass || SettingsStore.UseJsonBin || SettingsStore.UseJsonStorage)
        {
            var importService = scope.ServiceProvider.GetRequiredService<ImportService>();
            await importService.UploadData();
        }
    }

    private static async Task HandlePropertyChangedSafelyAsync(MembershipCard card)
    {
        try
        {
            await HandlePropertyChangedAsync(card);
        }
        catch (Exception exception)
        {
            ExceptionReporter.Report(exception, "Card save error");
        }
    }
}
