using Microsoft.Maui.Networking;

namespace PlainWallet.Services;

internal static class WifiOnlySyncGuard
{
    public static void EnsureAllowed()
    {
        if (SettingsStore.WifiOnlyForExtendsClass &&
            !Connectivity.Current.ConnectionProfiles.Contains(ConnectionProfile.WiFi))
        {
            throw new WifiOnlySyncSkippedException();
        }
    }
}

internal sealed class WifiOnlySyncSkippedException : Exception
{
}
