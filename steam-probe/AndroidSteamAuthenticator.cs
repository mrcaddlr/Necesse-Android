using Android.App;
using Android.Text;
using Android.Views;
using Android.Widget;
using SteamKit2.Authentication;

namespace Necesse.SteamProbe;

internal sealed class AndroidSteamAuthenticator(Activity activity) : IAuthenticator
{
    public Task<string> GetDeviceCodeAsync(bool previousCodeWasIncorrect) =>
        PromptCodeAsync(
            "Steam Guard",
            previousCodeWasIncorrect
                ? "That code was not accepted. Enter the current code from Steam Mobile."
                : "Enter the current Steam Guard code from your authenticator."
        );

    public Task<string> GetEmailCodeAsync(string email, bool previousCodeWasIncorrect) =>
        PromptCodeAsync(
            "Email verification",
            (previousCodeWasIncorrect ? "The previous code was not accepted. " : "") +
            "Enter the Steam Guard code sent to " + email + "."
        );

    public Task<bool> AcceptDeviceConfirmationAsync()
    {
        activity.RunOnUiThread(() =>
        {
            if (activity.IsFinishing || activity.IsDestroyed) return;
            Toast.MakeText(
                activity,
                "Approve the Steam sign-in request in Steam Mobile.",
                ToastLength.Long
            )?.Show();
        });
        return Task.FromResult(true);
    }

    private Task<string> PromptCodeAsync(string title, string message)
    {
        var completion = new TaskCompletionSource<string>(
            TaskCreationOptions.RunContinuationsAsynchronously
        );

        activity.RunOnUiThread(() =>
        {
            if (activity.IsFinishing || activity.IsDestroyed)
            {
                completion.TrySetResult(string.Empty);
                return;
            }

            var input = new EditText(activity)
            {
                Hint = "Steam Guard code",
                InputType = InputTypes.ClassText | InputTypes.TextVariationVisiblePassword
            };
            input.SetSingleLine(true);
            input.SaveEnabled = false;
            input.ImportantForAutofill = ImportantForAutofill.No;

            var builder = new AlertDialog.Builder(activity);
            builder.SetTitle(title);
            builder.SetMessage(message);
            builder.SetView(input);
            builder.SetPositiveButton("Continue", (_, _) =>
                completion.TrySetResult(input.Text?.Trim() ?? string.Empty));
            builder.SetNegativeButton("Cancel", (_, _) =>
                completion.TrySetResult(string.Empty));

            var dialog = builder.Create();
            if (dialog is null)
            {
                completion.TrySetResult(string.Empty);
                return;
            }

            dialog.SetCanceledOnTouchOutside(false);
            dialog.Show();
            input.RequestFocus();
        });

        return completion.Task;
    }
}
