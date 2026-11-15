using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;
using ZXing;
using Microsoft.Maui.Controls;
using CommunityToolkit.Maui.Alerts;
using CommunityToolkit.Maui.Core;
using PlainWallet.Models;
using PlainWallet.Services;
using PlainWallet.Views;

namespace PlainWallet;

public partial class MainPage : ContentPage
{
    public ObservableCollection<MembershipCard> Cards => CardStore.Cards;
    public ObservableCollection<MembershipCard> FilteredCards { get; } = new();

    private string _filter = string.Empty;
    private readonly Random _random = new();
    private readonly IServiceProvider _services;
    private bool _isSyncing;
    private bool _isDatabaseReady;

    public bool TwoColumnList { get; set; } = false;
    public bool IsDatabaseReady => _isDatabaseReady;

    public MainPage()
    {
        _services = IPlatformApplication.Current?.Services ?? throw new InvalidOperationException("MAUI application services are not available.");
        InitializeComponent();
        BindingContext = this;
        // keep filtered view in sync with the store
        CardStore.Cards.CollectionChanged += CardStore_CardsChanged;
        CardStore.CardsRefreshed += CardStore_CardsRefreshed;
        ApplyFilter();
    }

    public bool ShowAnimation
    {
        get;
        set;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            await AppStartup.InitializationTask;
            _isDatabaseReady = true;
            OnPropertyChanged(nameof(IsDatabaseReady));
            TwoColumnList = SettingsStore.TwoColumnMode;
            OnPropertyChanged(nameof(TwoColumnList));
            ApplyFilter();
            _ = UpdateCardsFromInternet();
        }
        catch (Exception exception)
        {
            // Android.Util.Log.Error("io.github.szabozsm.plainwallet", $"Unhandled application error: {exception}");
            // System.Diagnostics.Debug.WriteLine($"Unhandled application error: {exception}");

            await DisplayAlertAsync("Startup error", exception.ToString(), "OK");
        }
    }

    private async Task UpdateCardsFromInternet()
    {
        if (!_isDatabaseReady || _isSyncing || (!SettingsStore.UseExtendsClass &&
                           !SettingsStore.UseJsonBin &&
                           !SettingsStore.UseJsonStorage))
            return;

        _isSyncing = true;
        try
        {
            ShowAnimation = true;
            OnPropertyChanged(nameof(ShowAnimation));
            var importService = _services.GetRequiredService<ImportService>();
            await importService.DownloadData();
        }
        catch (Exception ex)
        {
            await Toast.Make($"Cloud sync failure: {ex.Message}", ToastDuration.Long).Show();
        }
        finally
        {
            ShowAnimation = false;
            OnPropertyChanged(nameof(ShowAnimation));
            _isSyncing = false;
        }
    }

    private async void OnCardsRefreshing(object? sender, EventArgs e)
    {
        try
        {
            await UpdateCardsFromInternet();
        }
        finally
        {
            if (sender is RefreshView refreshView)
                refreshView.IsRefreshing = false;
        }
    }

    private void OnCardSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is MembershipCard selectedCard)
            OpenCardDetail(selectedCard);

        if (sender is CollectionView collectionView)
            collectionView.SelectedItem = null;
    }

    private void OnCardTapped(object sender, TappedEventArgs e)
    {
        // Gesture recognizer is inside the item container; its BindingContext is the card
        if (sender is Element element &&
            element.Parent is BindableObject parent &&
            parent.BindingContext is MembershipCard card)
        {
            OpenCardDetail(card);
        }
    }

    private void OnFilterTextChanged(object sender, TextChangedEventArgs e)
    {
        _filter = e.NewTextValue ?? string.Empty;
        ApplyFilter();
    }

    private void CardStore_CardsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_isDatabaseReady && !CardStore.IsReplacingCards)
            ApplyFilter();
    }

    private void CardStore_CardsRefreshed(object? sender, EventArgs e)
    {
        if (_isDatabaseReady)
            ApplyFilter();
    }

    private void ApplyFilter()
    {
        var q = (_filter ?? string.Empty).Trim();
        FilteredCards.Clear();
        IEnumerable<MembershipCard> items = CardStore.Cards;
        if (!string.IsNullOrEmpty(q))
        {
            var lower = q.ToLowerInvariant();
            items = items.Where(c =>
                (!string.IsNullOrEmpty(c.Name) && c.Name.ToLowerInvariant().Contains(lower)) ||
                (!string.IsNullOrEmpty(c.CardNumber) && c.CardNumber.ToLowerInvariant().Contains(lower)) ||
                (!string.IsNullOrEmpty(c.Notes) && c.Notes.ToLowerInvariant().Contains(lower))
            );
        }

        foreach (var it in items.OrderBy(c => c.Name))
            FilteredCards.Add(it);
    }

    private async void OpenCardDetail(MembershipCard card)
    {
        CardNavigation.SelectedCard = card;
        await Shell.Current.GoToAsync(nameof(CardDetailPage));
    }

    private async void OnAddCardClicked(object? sender, EventArgs e)
    {
        if (!_isDatabaseReady)
            return;

        await Shell.Current.GoToAsync(nameof(CardEditorPage));
    }

}

