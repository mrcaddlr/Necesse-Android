using Android.App;
using Android.OS;
using Android.Views;
using Android.Widget;
using SteamKit2;

namespace Necesse.SteamProbe;

[Activity(Label = "Necesse Steam Probe", MainLauncher = true, Exported = true)]
public sealed class MainActivity : Activity
{
    private TextView? _status;
    private Button? _connectButton;
    private Button? _disconnectButton;
    private SteamClient? _client;
    private CallbackManager? _callbacks;
    private CancellationTokenSource? _callbackCancellation;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        var layout = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical
        };
        layout.SetPadding(48, 48, 48, 48);

        var title = new TextView(this)
        {
            Text = "SteamKit Android compatibility",
            TextSize = 22
        };
        layout.AddView(title);

        _status = new TextView(this)
        {
            Text = "This test connects to Steam's network without signing in or requesting credentials.",
            TextSize = 16
        };
        layout.AddView(_status);

        _connectButton = new Button(this) { Text = "Test Steam connection" };
        _connectButton.Click += (_, _) => Connect();
        layout.AddView(_connectButton);

        _disconnectButton = new Button(this) { Text = "Disconnect", Enabled = false };
        _disconnectButton.Click += (_, _) => Disconnect();
        layout.AddView(_disconnectButton);

        SetContentView(layout);
    }

    private void Connect()
    {
        if (_client is not null)
            return;

        SetStatus("Starting SteamKit…");
        _connectButton!.Enabled = false;

        try
        {
            _client = new SteamClient();
            _callbacks = new CallbackManager(_client);
            _callbacks.Subscribe<SteamClient.ConnectedCallback>(_ =>
            {
                RunOnUiThread(() =>
                {
                    SetStatus("Connected to Steam successfully. Android networking and SteamKit runtime are working.");
                    _disconnectButton!.Enabled = true;
                });
            });
            _callbacks.Subscribe<SteamClient.DisconnectedCallback>(_ =>
            {
                RunOnUiThread(() =>
                {
                    SetStatus("Disconnected from Steam.");
                    _connectButton!.Enabled = true;
                    _disconnectButton!.Enabled = false;
                    _client = null;
                    _callbacks = null;
                });
            });

            _callbackCancellation = new CancellationTokenSource();
            var callbackManager = _callbacks;
            var cancellationToken = _callbackCancellation.Token;
            _ = Task.Run(() =>
            {
                while (!cancellationToken.IsCancellationRequested)
                    callbackManager.RunWaitCallbacks(TimeSpan.FromMilliseconds(250));
            }, cancellationToken);

            _client.Connect();
            SetStatus("Connecting to Steam…");
        }
        catch (Exception exception)
        {
            Disconnect();
            SetStatus($"SteamKit could not start: {exception.GetType().Name}");
        }
    }

    private void Disconnect()
    {
        _callbackCancellation?.Cancel();
        _callbackCancellation?.Dispose();
        _callbackCancellation = null;

        try { _client?.Disconnect(); }
        catch { /* Disconnect is best-effort during teardown. */ }

        _client = null;
        _callbacks = null;
        if (_connectButton is not null) _connectButton.Enabled = true;
        if (_disconnectButton is not null) _disconnectButton.Enabled = false;
    }

    private void SetStatus(string message)
    {
        if (_status is not null)
            _status.Text = message;
    }

    protected override void OnDestroy()
    {
        Disconnect();
        base.OnDestroy();
    }
}
