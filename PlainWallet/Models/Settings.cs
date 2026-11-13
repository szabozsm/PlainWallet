using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PlainWallet.Models;

public class Settings : INotifyPropertyChanged
{
    private string _dummyProperty = string.Empty;
    private string _bucketId = "";
    private string _apikey = "";
    private string _securityKey = "";
    private bool _useExtendsClass=false;
    private bool _useJsonBin;
    private string _jsonBinAccessKey = "";
    private string _jsonBinBinId = "";
    private bool _useJsonStorage;
    private string _jsonStorageApiKey = "";
    private string _jsonStorageUserId = "";
    private string _jsonStorageItemId = "";
    private bool _twoColumnMode;
    private bool _wifiOnlyForExtendsClass;
    private string _logoSyncEtag = string.Empty;

    public event PropertyChangedEventHandler? PropertyChanged;

    [Key]
    public int Id { get; set; }

    public string DummyProperty
    {
        get => _dummyProperty;
        set
        {
            if (_dummyProperty == value) return;
            _dummyProperty = value;
            OnPropertyChanged(nameof(DummyProperty));
        }
    }

    public bool UseExtendsClass
    {
        get => _useExtendsClass;
        set
        {
            if (_useExtendsClass == value) return;
            _useExtendsClass = value;
            OnPropertyChanged(nameof(UseExtendsClass));
        }
    }

    public bool UseJsonBin
    {
        get => _useJsonBin;
        set
        {
            if (_useJsonBin == value) return;
            _useJsonBin = value;
            OnPropertyChanged(nameof(UseJsonBin));
        }
    }

    public string JsonBinAccessKey
    {
        get => _jsonBinAccessKey;
        set
        {
            if (_jsonBinAccessKey == value) return;
            _jsonBinAccessKey = value;
            OnPropertyChanged(nameof(JsonBinAccessKey));
        }
    }

    public string JsonBinBinId
    {
        get => _jsonBinBinId;
        set
        {
            if (_jsonBinBinId == value) return;
            _jsonBinBinId = value;
            OnPropertyChanged(nameof(JsonBinBinId));
        }
    }

    public bool UseJsonStorage
    {
        get => _useJsonStorage;
        set
        {
            if (_useJsonStorage == value) return;
            _useJsonStorage = value;
            OnPropertyChanged(nameof(UseJsonStorage));
        }
    }

    public string JsonStorageApiKey
    {
        get => _jsonStorageApiKey;
        set
        {
            if (_jsonStorageApiKey == value) return;
            _jsonStorageApiKey = value;
            OnPropertyChanged(nameof(JsonStorageApiKey));
        }
    }

    public string JsonStorageUserId
    {
        get => _jsonStorageUserId;
        set
        {
            if (_jsonStorageUserId == value) return;
            _jsonStorageUserId = value;
            OnPropertyChanged(nameof(JsonStorageUserId));
        }
    }

    public string JsonStorageItemId
    {
        get => _jsonStorageItemId;
        set
        {
            if (_jsonStorageItemId == value) return;
            _jsonStorageItemId = value;
            OnPropertyChanged(nameof(JsonStorageItemId));
        }
    }

    public bool TwoColumnMode
    {
        get => _twoColumnMode;
        set
        {
            if (_twoColumnMode == value) return;
            _twoColumnMode = value;
            OnPropertyChanged(nameof(TwoColumnMode));
        }
    }

    [NotMapped]
    public bool WifiOnlyForExtendsClass
    {
        get => _wifiOnlyForExtendsClass;
        set
        {
            if (_wifiOnlyForExtendsClass == value) return;
            _wifiOnlyForExtendsClass = value;
            OnPropertyChanged(nameof(WifiOnlyForExtendsClass));
        }
    }

    public string LogoSyncEtag
    {
        get => _logoSyncEtag;
        set
        {
            if (_logoSyncEtag == value) return;
            _logoSyncEtag = value;
            OnPropertyChanged(nameof(LogoSyncEtag));
        }
    }

  public string BucketId
    {
        get => _bucketId;
        set
        {
            if (_bucketId == value) return;
            _bucketId = value;
            OnPropertyChanged(nameof(BucketId));
        }
    }

    public string Apikey
    {
        get => _apikey;
        set
        {
            if (_apikey == value) return;
            _apikey = value;
            OnPropertyChanged(nameof(Apikey));
        }
    }
 
    public string SecurityKey
    {
        get => _securityKey;
        set
        {
            if (_securityKey == value) return;
            _securityKey = value;
            OnPropertyChanged(nameof(SecurityKey));
        }
    }

    protected void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
