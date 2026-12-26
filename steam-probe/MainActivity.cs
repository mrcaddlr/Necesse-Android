using Android.App;
using Android.OS;
using Android.Views;
using Android.Webkit;
using Android.Widget;
using QRCoder;
using SteamKit2;
using SteamKit2.Authentication;

namespace Necesse.SteamProbe;

[Activity(Label = "Necesse Android · Steam", MainLauncher = true, Exported = true)]
public sealed class MainActivity : Activity
{
    private TextView? _status;
    private TextView? _account;
    private WebView? _qrView;
    private Button? _signInButton;
    private Button? _credentialsButton;
    private EditText? _usernameInput;
    private EditText? _passwordInput;
    private Button? _signOutButton;
    private Button? _downloadButton;
    private Button? _graphicsButton;
    private Button? _runtimeButton;
    private Button? _javaSmokeButton;
    private Button? _inspectButton;
    private TextView? _runtimeStatus;
    private Button? _cancelDownloadButton;
    private TextView? _downloadStatus;
    private TextView? _packageStatus;
    private string? _downloadDirectory;

    private SteamClient? _client;
    private SteamUser? _steamUser;
    private CallbackManager? _callbacks;
    private CancellationTokenSource? _callbackCancellation;
    private QrAuthSession? _authSession;
    private string? _pendingAccountName;
    private string? _pendingUsername;
    private string? _pendingPassword;
    private bool _useQrSignIn = true;
    private bool _isAuthenticated;
    private bool _ownsNecesse;
    private bool _isConnecting;
    private bool _isDestroyed;
    private CancellationTokenSource? _downloadCancellation;
    private string? _runtimeHome;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        var scroll = new ScrollView(this);
        var layout = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical
        };
        layout.SetPadding(Dp(24), Dp(28), Dp(24), Dp(24));
        scroll.AddView(layout);

        var title = new TextView(this)
        {
            Text = "Necesse Android",
            TextSize = 28,
            Typeface = Android.Graphics.Typeface.Create("sans-serif", Android.Graphics.TypefaceStyle.Bold)
        };
        layout.AddView(title);

        var subtitle = new TextView(this)
        {
            Text = "Steam account connection",
            TextSize = 17
        };
        subtitle.SetTextColor(Android.Graphics.Color.Rgb(105, 105, 115));
        layout.AddView(subtitle);

        var privacy = new TextView(this)
        {
            Text = "Sign in with Steam QR approval or your account details. Passwords and verification codes stay on this device and are sent directly to Steam. They are never written to project services or logs."
        };
        privacy.SetTextSize(Android.Util.ComplexUnitType.Sp, 14);
        privacy.SetPadding(0, Dp(14), 0, Dp(14));
        layout.AddView(privacy);

        _status = new TextView(this)
        {
            Text = "Choose a Steam sign-in method.",
            TextSize = 15
        };
        _status.SetPadding(0, Dp(10), 0, Dp(12));
        layout.AddView(_status);

        _qrView = new WebView(this)
        {
            Visibility = ViewStates.Gone
        };
        _qrView.Settings.JavaScriptEnabled = false;
        _qrView.Settings.AllowFileAccess = false;
        _qrView.Settings.AllowContentAccess = false;
        _qrView.SetBackgroundColor(Android.Graphics.Color.White);
        layout.AddView(_qrView, new LinearLayout.LayoutParams(
            ViewGroup.LayoutParams.MatchParent,
            Dp(300)
        ));

        _account = new TextView(this)
        {
            TextSize = 15,
            Visibility = ViewStates.Gone
        };
        _account.SetPadding(0, Dp(10), 0, Dp(10));
        layout.AddView(_account);

        _usernameInput = new EditText(this)
        {
            Hint = "Steam account name",
            InputType = Android.Text.InputTypes.ClassText
        };
        _usernameInput.SetSingleLine(true);
        layout.AddView(_usernameInput);

        _passwordInput = new EditText(this)
        {
            Hint = "Steam password",
            InputType = Android.Text.InputTypes.ClassText | Android.Text.InputTypes.TextVariationPassword
        };
        _passwordInput.SetSingleLine(true);
        _passwordInput.SaveEnabled = false;
        _passwordInput.ImportantForAutofill = ImportantForAutofill.No;
        layout.AddView(_passwordInput);

        _credentialsButton = new Button(this) { Text = "Sign in with Steam account" };
        _credentialsButton.Click += (_, _) => StartSteamConnection(useQr: false);
        layout.AddView(_credentialsButton);

        _signInButton = new Button(this) { Text = "Sign in with QR code" };
        _signInButton.Click += (_, _) => StartSteamConnection(useQr: true);
        layout.AddView(_signInButton);

        _signOutButton = new Button(this)
        {
            Text = "Sign out",
            Enabled = false
        };
        _signOutButton.Click += (_, _) => DisconnectFromSteam();
        layout.AddView(_signOutButton);

        _downloadButton = new Button(this)
        {
            Text = "Download Necesse game files",
            Enabled = false
        };
        _downloadButton.Click += async (_, _) => await DownloadNecesseAsync();
        layout.AddView(_downloadButton);

        _graphicsButton = new Button(this)
        {
            Text = "Test Android graphics"
        };
        _graphicsButton.Click += (_, _) => StartActivity(typeof(GraphicsProbeActivity));
        layout.AddView(_graphicsButton);

        _runtimeButton = new Button(this)
        {
            Text = "Install Java 17 runtime"
        };
        _runtimeButton.Click += async (_, _) => await InstallJavaRuntimeAsync();
        layout.AddView(_runtimeButton);

        _runtimeStatus = new TextView(this)
        {
            Text = "Java 17 is required by Necesse. This installs the runtime only, not the game launcher.",
            TextSize = 13
        };
        _runtimeStatus.SetPadding(0, Dp(8), 0, Dp(8));
        layout.AddView(_runtimeStatus);

        _javaSmokeButton = new Button(this)
        {
            Text = "Test Java 17 VM",
            Enabled = false
        };
        _javaSmokeButton.Click += async (_, _) => await RunJavaSmokeTestAsync();
        layout.AddView(_javaSmokeButton);

        _cancelDownloadButton = new Button(this)
        {
            Text = "Cancel download",
            Enabled = false
        };
        _cancelDownloadButton.Click += (_, _) => _downloadCancellation?.Cancel();
        layout.AddView(_cancelDownloadButton);

        _inspectButton = new Button(this)
        {
            Text = "Inspect downloaded game files",
            Enabled = false
        };
        _inspectButton.Click += async (_, _) => await InspectDownloadedPackageAsync();
        layout.AddView(_inspectButton);

        _packageStatus = new TextView(this)
        {
            Text = "Package analysis becomes available after the Steam depot is downloaded.",
            TextSize = 13
        };
        _packageStatus.SetPadding(0, Dp(8), 0, Dp(8));
        layout.AddView(_packageStatus);

        _downloadStatus = new TextView(this)
        {
            Text = "The game download becomes available after Steam confirms ownership.",
            TextSize = 13
        };
        _downloadStatus.SetPadding(0, Dp(8), 0, Dp(8));
        layout.AddView(_downloadStatus);

        var footnote = new TextView(this)
        {
            Text = "Steam sign-in, ownership checks, and Linux depot acquisition are prototyped here. The graphics check is a separate compatibility test, not proof that the Java game runtime works.",
            TextSize = 12
        };
        footnote.SetTextColor(Android.Graphics.Color.Rgb(110, 110, 120));
        footnote.SetPadding(0, Dp(18), 0, 0);
        layout.AddView(footnote);

        SetContentView(scroll);
        _downloadDirectory = Path.Combine(FilesDir!.AbsolutePath, "necesse-steam-linux");
        if (Directory.Exists(_downloadDirectory) && _inspectButton is not null)
            _inspectButton.Enabled = true;
        _runtimeHome = JavaRuntimeInstaller.GetInstalledRuntimeHome(FilesDir!.AbsolutePath);
        if (_runtimeHome is not null)
        {
            if (_runtimeStatus is not null)
                _runtimeStatus.Text = "Java 17 runtime is installed for this device.";
            if (_javaSmokeButton is not null)
                _javaSmokeButton.Enabled = true;
        }
    }

    private int Dp(float value) =>
        (int)(value * Resources!.DisplayMetrics!.Density + 0.5f);

    private void StartSteamConnection(bool useQr)
    {
        if (_client is not null || _isConnecting)
            return;

        _useQrSignIn = useQr;
        if (!useQr)
        {
            _pendingUsername = _usernameInput?.Text?.Trim();
            _pendingPassword = _passwordInput?.Text;
            if (string.IsNullOrWhiteSpace(_pendingUsername) || string.IsNullOrEmpty(_pendingPassword))
            {
                SetStatus("Enter your Steam account name and password, or use QR sign-in.");
                _pendingPassword = null;
                return;
            }
        }

        _isConnecting = true;
        SetStatus(useQr
            ? "Connecting to Steam for QR approval…"
            : "Connecting to Steam for secure account sign-in…");
        if (_signInButton is not null) _signInButton.Enabled = false;
        if (_credentialsButton is not null) _credentialsButton.Enabled = false;
        if (_signOutButton is not null)
        {
            _signOutButton.Text = "Cancel sign-in";
            _signOutButton.Enabled = true;
        }
        HideQr();

        try
        {
            _client = new SteamClient();
            _steamUser = _client.GetHandler<SteamUser>();
            _callbacks = new CallbackManager(_client);

            _callbacks.Subscribe<SteamClient.ConnectedCallback>(OnConnectedAsync);
            _callbacks.Subscribe<SteamClient.DisconnectedCallback>(OnDisconnectedAsync);
            _callbacks.Subscribe<SteamUser.LoggedOnCallback>(OnLoggedOnAsync);
            _callbacks.Subscribe<SteamUser.LoggedOffCallback>(OnLoggedOffAsync);

            _callbackCancellation = new CancellationTokenSource();
            var manager = _callbacks;
            var token = _callbackCancellation.Token;
            _ = Task.Run(() =>
            {
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        manager.RunWaitCallbacks(TimeSpan.FromMilliseconds(250));
                    }
                    catch (Exception)
                    {
                        if (!token.IsCancellationRequested)
                            RunOnUiThread(() => SetStatus("Steam's connection stopped unexpectedly. Please try again."));
                        break;
                    }
                }
            }, token);

            _client.Connect();
        }
        catch (Exception exception)
        {
            DisconnectFromSteam();
            SetStatus("Could not start SteamKit (" + exception.GetType().Name + ").");
        }
    }

    private async Task OnConnectedAsync(SteamClient.ConnectedCallback callback)
    {
        try
        {
            var authCancellation = _callbackCancellation?.Token ?? CancellationToken.None;
            AuthPollResult result;

            if (_useQrSignIn)
            {
                SetStatusFromWorker("Connected. Preparing Steam QR sign-in…");
                var session = await _client!.Authentication.BeginAuthSessionViaQRAsync(
                    new AuthSessionDetails
                    {
                        DeviceFriendlyName = "Necesse Android",
                        IsPersistentSession = false
                    }
                );

                _authSession = session;
                session.ChallengeURLChanged = () =>
                {
                    if (_isDestroyed) return;
                    var refreshedUrl = session.ChallengeURL;
                    RunOnUiThread(() => ShowQr(refreshedUrl));
                };

                ShowQrFromWorker(session.ChallengeURL);
                SetStatusFromWorker("Scan this code with Steam Mobile and approve the sign-in.");
                result = await session.PollingWaitForResultAsync(authCancellation);
                _authSession = null;
            }
            else
            {
                SetStatusFromWorker("Connected. Sending encrypted sign-in request to Steam…");
                var username = _pendingUsername
                    ?? throw new InvalidOperationException("Steam account name is missing.");
                var password = _pendingPassword
                    ?? throw new InvalidOperationException("Steam password is missing.");

                var details = new AuthSessionDetails
                {
                    Username = username,
                    Password = password,
                    DeviceFriendlyName = "Necesse Android",
                    IsPersistentSession = false,
                    Authenticator = new AndroidSteamAuthenticator(this)
                };

                var session = await _client!.Authentication.BeginAuthSessionViaCredentialsAsync(details);
                details.Password = null;
                _pendingPassword = null;
                RunOnUiThread(() =>
                {
                    if (_passwordInput is not null)
                        _passwordInput.Text = string.Empty;
                });

                SetStatusFromWorker("Steam requested verification. Complete the Steam Guard step.");
                result = await session.PollingWaitForResultAsync(authCancellation);
            }

            _pendingAccountName = result.AccountName;
            SetStatusFromWorker("Steam approval received. Finishing sign-in…");
            _steamUser!.LogOn(new SteamUser.LogOnDetails
            {
                Username = result.AccountName,
                AccessToken = result.RefreshToken,
                ShouldRememberPassword = false
            });
        }
        catch (System.OperationCanceledException)
        {
            _pendingPassword = null;
            return;
        }
        catch (Exception exception)
        {
            _pendingPassword = null;
            DisconnectFromSteam();
            RunOnUiThread(() =>
            {
                SetStatus("Steam sign-in could not continue (" + exception.GetType().Name + ").");
                if (_signInButton is not null)
                    _signInButton.Enabled = true;
                if (_credentialsButton is not null)
                    _credentialsButton.Enabled = true;
                if (_passwordInput is not null)
                    _passwordInput.Text = string.Empty;
            });
        }
    }

    private async Task OnLoggedOnAsync(SteamUser.LoggedOnCallback callback)
    {
        if (callback.Result != EResult.OK)
        {
            DisconnectFromSteam();
            RunOnUiThread(() =>
            {
                SetStatus("Steam sign-in was not accepted: " + callback.Result + ".");
                if (_signInButton is not null)
                    _signInButton.Enabled = true;
                if (_credentialsButton is not null)
                    _credentialsButton.Enabled = true;
            });
            return;
        }

        _isAuthenticated = true;
        _isConnecting = false;
        var name = _pendingAccountName ?? "Steam account";
        RunOnUiThread(() =>
        {
            SetStatus("Signed in. Checking Necesse ownership with Steam…");
            if (_account is not null)
            {
                _account.Text = "Signed in as " + name;
                _account.Visibility = ViewStates.Visible;
            }
            HideQr();
            if (_signInButton is not null)
                _signInButton.Enabled = false;
            if (_credentialsButton is not null)
                _credentialsButton.Enabled = false;
            if (_signOutButton is not null)
            {
                _signOutButton.Text = "Sign out";
                _signOutButton.Enabled = true;
            }
        });

        try
        {
            var apps = _client!.GetHandler<SteamApps>()
                ?? throw new InvalidOperationException("Steam Apps handler is unavailable.");
            var ownership = await apps.GetAppOwnershipTicket(1169040);
            _ownsNecesse = ownership.Result == EResult.OK;
            var message = _ownsNecesse
                ? "Steam sign-in complete. Necesse ownership was confirmed by Steam."
                : "Steam sign-in complete, but Steam did not issue a Necesse ownership ticket (" + ownership.Result + ").";
            RunOnUiThread(() =>
            {
                SetStatus(message);
                if (_downloadButton is not null)
                    _downloadButton.Enabled = _ownsNecesse;
                if (_downloadStatus is not null)
                    _downloadStatus.Text = _ownsNecesse
                        ? "Steam confirmed ownership. The Linux game files can now be downloaded directly to this device."
                        : "This Steam account does not currently have a downloadable Necesse license.";
            });
        }
        catch (Exception exception)
        {
            _ownsNecesse = false;
            SetStatusFromWorker("Signed in, but the Necesse ownership check failed (" + exception.GetType().Name + ").");
        }
    }





    private async Task InspectDownloadedPackageAsync()
    {
        if (string.IsNullOrWhiteSpace(_downloadDirectory) || !Directory.Exists(_downloadDirectory))
            return;

        if (_inspectButton is not null)
            _inspectButton.Enabled = false;

        try
        {
            SetStatus("Inspecting downloaded Necesse files locally…");
            var report = await GamePackageInspector.InspectAsync(_downloadDirectory);
            if (_packageStatus is not null)
                _packageStatus.Text = GamePackageInspector.CreateSummary(report);
            SetStatus(report.HasNecesseJar
                ? "Package inspection complete. Necesse.jar was found."
                : "Package inspection complete. Necesse.jar was not found.");
        }
        catch (Exception exception)
        {
            SetStatus("Package inspection failed (" + exception.GetType().Name + ").");
            if (_packageStatus is not null)
                _packageStatus.Text = "The downloaded files could not be inspected. Retry after checking the depot download.";
        }
        finally
        {
            if (!_isDestroyed && _inspectButton is not null)
                _inspectButton.Enabled = Directory.Exists(_downloadDirectory);
        }
    }

    private async Task RunJavaSmokeTestAsync()
    {
        if (string.IsNullOrWhiteSpace(_runtimeHome))
            return;

        if (_javaSmokeButton is not null)
            _javaSmokeButton.Enabled = false;

        try
        {
            SetStatus("Starting the Android Java 17 virtual machine…");
            if (_runtimeStatus is not null)
                _runtimeStatus.Text = "Loading libjvm.so and running a minimal Java main class…";

            var result = await Task.Run(() =>
                NativeJavaRunner.RunSmokeTest(this, _runtimeHome)
            );

            SetStatus("Android Java 17 VM smoke test passed.");
            if (_runtimeStatus is not null)
                _runtimeStatus.Text =
                    result + "\nThe Java VM starts on Android. Next: connect Android GLFW and the LWJGL native backend.";
        }
        catch (Exception exception)
        {
            SetStatus("Android Java VM smoke test failed (" + exception.GetType().Name + ").");
            if (_runtimeStatus is not null)
                _runtimeStatus.Text =
                    "The runtime is installed, but the native JVM loader needs more Android linker compatibility work.";
        }
        finally
        {
            if (!_isDestroyed && _javaSmokeButton is not null)
                _javaSmokeButton.Enabled = !string.IsNullOrWhiteSpace(_runtimeHome);
        }
    }

    private async Task InstallJavaRuntimeAsync()
    {
        if (_downloadCancellation is not null)
            return;

        var cancellation = new CancellationTokenSource();
        _downloadCancellation = cancellation;
        if (_runtimeButton is not null) _runtimeButton.Enabled = false;
        if (_cancelDownloadButton is not null) _cancelDownloadButton.Enabled = true;

        var progress = new Progress<long>(received =>
        {
            if (!_isDestroyed && _runtimeStatus is not null)
                _runtimeStatus.Text = "Downloaded " + FormatBytes(received) + " of the Java runtime package…";
        });

        try
        {
            SetStatus("Installing the Android Java 17 runtime…");
            var result = await JavaRuntimeInstaller.InstallAsync(
                FilesDir!.AbsolutePath,
                message => RunOnUiThread(() =>
                {
                    if (!_isDestroyed && _runtimeStatus is not null)
                        _runtimeStatus.Text = message;
                }),
                progress,
                cancellation.Token
            );

            _runtimeHome = result.RuntimeHome;
            if (_javaSmokeButton is not null)
                _javaSmokeButton.Enabled = true;
            SetStatus("Java 17 runtime installed and verified.");
            if (_runtimeStatus is not null)
                _runtimeStatus.Text =
                    "Java 17 ready for " + result.Architecture + ".\n" +
                    "Runtime: " + result.RuntimeHome + "\n" +
                    "SHA-256: " + result.SourceDigest + "\n" +
                    "The native JVM launcher and LWJGL bridge are still being integrated.";
        }
        catch (System.OperationCanceledException)
        {
            SetStatus("Java runtime installation cancelled.");
            if (_runtimeStatus is not null)
                _runtimeStatus.Text = "The incomplete runtime package was removed.";
        }
        catch (Exception exception)
        {
            SetStatus("Java runtime installation failed (" + exception.GetType().Name + ").");
            if (_runtimeStatus is not null)
                _runtimeStatus.Text = "The runtime package could not be verified or installed. Please retry later.";
        }
        finally
        {
            cancellation.Dispose();
            _downloadCancellation = null;
            if (!_isDestroyed)
            {
                if (_runtimeButton is not null)
                    _runtimeButton.Enabled = true;
                if (_cancelDownloadButton is not null)
                    _cancelDownloadButton.Enabled = false;
            }
        }
    }

    private async Task DownloadNecesseAsync()
    {
        if (!_isAuthenticated || !_ownsNecesse || _client is null || _downloadCancellation is not null)
            return;

        var cancellation = new CancellationTokenSource();
        _downloadCancellation = cancellation;
        if (_downloadButton is not null) _downloadButton.Enabled = false;
        if (_cancelDownloadButton is not null) _cancelDownloadButton.Enabled = true;
        if (_signOutButton is not null) _signOutButton.Enabled = false;

        var destination = Path.Combine(FilesDir!.AbsolutePath, "necesse-steam-linux");
        var progress = new Progress<DepotDownloadProgress>(value =>
        {
            if (_isDestroyed || _downloadStatus is null) return;
            var percent = value.TotalBytes <= 0
                ? 0
                : (int)Math.Clamp(value.CompletedBytes * 100d / value.TotalBytes, 0, 100);
            _downloadStatus.Text = percent + "% · " +
                FormatBytes(value.CompletedBytes) + " / " + FormatBytes(value.TotalBytes) +
                "\n" + value.CurrentFile;
        });

        try
        {
            SetStatus("Downloading the verified Linux depot from Steam…");
            if (_downloadStatus is not null)
                _downloadStatus.Text = "Preparing Steam content download…";

            var result = await SteamDepotDownloader.DownloadNecesseLinuxDepotAsync(
                _client,
                destination,
                progress,
                message => RunOnUiThread(() =>
                {
                    if (!_isDestroyed && _downloadStatus is not null)
                        _downloadStatus.Text = message;
                }),
                cancellation.Token
            );

            _downloadDirectory = result.InstallDirectory;
            if (_inspectButton is not null)
                _inspectButton.Enabled = true;
            SetStatus("Steam download completed and file hashes were checked.");
            if (_downloadStatus is not null)
            {
                _downloadStatus.Text =
                    "Downloaded " + result.FileCount + " files · " + FormatBytes(result.TotalBytes) +
                    "\nBuild " + result.BuildId + " · manifest " + result.ManifestId +
                    "\nSaved locally: " + result.InstallDirectory;
            }
        }
        catch (System.OperationCanceledException)
        {
            SetStatus("Download cancelled. Verified chunks are saved for the next attempt.");
            if (_downloadStatus is not null)
                _downloadStatus.Text = "You can start the download again when ready.";
        }
        catch (Exception exception)
        {
            SetStatus("Necesse download failed (" + exception.GetType().Name + ").");
            if (_downloadStatus is not null)
                _downloadStatus.Text = "Steam could not complete the download. Check the connection and available storage, then retry.";
        }
        finally
        {
            cancellation.Dispose();
            _downloadCancellation = null;
            if (!_isDestroyed)
            {
                if (_downloadButton is not null)
                    _downloadButton.Enabled = _ownsNecesse;
                if (_cancelDownloadButton is not null)
                    _cancelDownloadButton.Enabled = false;
                if (_signOutButton is not null)
                    _signOutButton.Enabled = _isAuthenticated;
            }
        }
    }

    private static string FormatBytes(long bytes)
    {
        if (bytes >= 1_073_741_824L)
            return (bytes / 1_073_741_824d).ToString("0.0") + " GB";
        if (bytes >= 1_048_576L)
            return (bytes / 1_048_576d).ToString("0") + " MB";
        return (bytes / 1_024d).ToString("0") + " KB";
    }

    private Task OnLoggedOffAsync(SteamUser.LoggedOffCallback callback)
    {
        SetStatusFromWorker("Signed out of Steam.");
        return Task.CompletedTask;
    }

    private Task OnDisconnectedAsync(SteamClient.DisconnectedCallback callback)
    {
        if (_isDestroyed) return Task.CompletedTask;
        _downloadCancellation?.Cancel();
        _isAuthenticated = false;
        _ownsNecesse = false;
        _isConnecting = false;
        _pendingAccountName = null;
        _authSession = null;

        RunOnUiThread(() =>
        {
            SetStatus("Disconnected from Steam. Your sign-in token was cleared from memory.");
            if (_account is not null)
            {
                _account.Text = string.Empty;
                _account.Visibility = ViewStates.Gone;
            }
            HideQr();
            if (_signInButton is not null)
                _signInButton.Enabled = true;
            if (_credentialsButton is not null)
                _credentialsButton.Enabled = true;
            if (_passwordInput is not null)
                _passwordInput.Text = string.Empty;
            if (_signOutButton is not null)
            {
                _signOutButton.Text = "Sign out";
                _signOutButton.Enabled = false;
            }
            if (_downloadButton is not null)
                _downloadButton.Enabled = false;
        });
        return Task.CompletedTask;
    }

    private void ShowQrFromWorker(string challengeUrl)
    {
        RunOnUiThread(() => ShowQr(challengeUrl));
    }

    private void ShowQr(string challengeUrl)
    {
        if (_isDestroyed || _qrView is null || string.IsNullOrWhiteSpace(challengeUrl))
            return;

        try
        {
            using var generator = new QRCodeGenerator();
            using var data = generator.CreateQrCode(challengeUrl, QRCodeGenerator.ECCLevel.Q);
            var svg = new SvgQRCode(data).GetGraphic(8);
            var html = """
                <!doctype html>
                <html><head><meta name="viewport" content="width=device-width,initial-scale=1">
                <style>html,body{margin:0;width:100%;height:100%;display:grid;place-items:center;background:#fff}
                svg{width:min(88vw,280px);height:min(88vw,280px)}</style></head>
                <body>
                """ + svg + "</body></html>";

            _qrView.LoadDataWithBaseURL(
                "https://local.necesse.invalid/",
                html,
                "text/html",
                "UTF-8",
                null
            );
            _qrView.Visibility = ViewStates.Visible;
        }
        catch (Exception exception)
        {
            SetStatus($"Could not render the Steam QR code ({exception.GetType().Name}).");
        }
    }

    private void HideQr()
    {
        if (_qrView is null)
            return;
        _qrView.LoadDataWithBaseURL(null, string.Empty, "text/html", "UTF-8", null);
        _qrView.Visibility = ViewStates.Gone;
    }

    private void SetStatusFromWorker(string message)
    {
        if (_isDestroyed) return;
        RunOnUiThread(() => SetStatus(message));
    }

    private void SetStatus(string message)
    {
        if (!_isDestroyed && _status is not null)
            _status.Text = message;
    }

    private void DisconnectFromSteam()
    {
        try
        {
            if (_isAuthenticated)
                _steamUser?.LogOff();
        }
        catch
        {
            // Disconnect below still clears the local session state.
        }

        _callbackCancellation?.Cancel();
        _callbackCancellation?.Dispose();
        _callbackCancellation = null;

        try
        {
            _client?.Disconnect();
        }
        catch
        {
            // Network teardown is best-effort.
        }

        _pendingAccountName = null;
        _pendingUsername = null;
        _pendingPassword = null;
        _authSession = null;
        _isAuthenticated = false;
        _ownsNecesse = false;
        _isConnecting = false;
        _client = null;
        _steamUser = null;
        _callbacks = null;

        if (!_isDestroyed)
        {
            HideQr();
            if (_account is not null)
            {
                _account.Text = string.Empty;
                _account.Visibility = ViewStates.Gone;
            }
            SetStatus("Signed out. The Steam session token was cleared from memory.");
            if (_signInButton is not null)
                _signInButton.Enabled = true;
            if (_signOutButton is not null)
                _signOutButton.Enabled = false;
            if (_downloadButton is not null)
                _downloadButton.Enabled = false;
        }
    }

    protected override void OnDestroy()
    {
        _isDestroyed = true;
        _downloadCancellation?.Cancel();
        DisconnectFromSteam();
        _qrView?.Destroy();
        _qrView = null;
        base.OnDestroy();
    }
}
