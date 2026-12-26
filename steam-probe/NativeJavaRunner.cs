using System.Runtime.InteropServices;
using System.Text;
using Android.App;

namespace Necesse.SteamProbe;

public static class NativeJavaRunner
{
    [DllImport(
        "necessejvm",
        EntryPoint = "necesse_jvm_run",
        CallingConvention = CallingConvention.Cdecl
    )]
    private static extern int RunNative(
        [MarshalAs(UnmanagedType.LPUTF8Str)] string jvmPath,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string javaHome,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string classPath,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string mainClass,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string userHome,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string tempDirectory,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string nativeLibraryDirectory,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string runtimeArchitecture,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string resultPath,
        [Out] StringBuilder error,
        nuint errorCapacity
    );

    public static string RunSmokeTest(Activity activity, string runtimeHome)
    {
        var architecture = JavaRuntimeInstaller.GetDeviceRuntimeArchitecture();
        var jvmPath = JavaRuntimeInstaller.FindJvmPath(runtimeHome, architecture)
            ?? throw new FileNotFoundException("The installed Java runtime has no compatible libjvm.so.");

        var cacheDirectory = activity.CacheDir?.AbsolutePath
            ?? throw new InvalidOperationException("Android cache directory is unavailable.");
        var filesDirectory = activity.FilesDir?.AbsolutePath
            ?? throw new InvalidOperationException("Android files directory is unavailable.");
        var nativeLibraryDirectory = activity.ApplicationInfo?.NativeLibraryDir
            ?? throw new InvalidOperationException("App native library directory is unavailable.");

        var smokeJar = Path.Combine(cacheDirectory, "necesse-jvm-smoke.jar");
        using (var input = activity.Assets!.Open("jvm-smoke.jar"))
        using (var output = new FileStream(smokeJar, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            input.CopyTo(output);
        }

        var resultPath = Path.Combine(cacheDirectory, "necesse-jvm-smoke-result.txt");
        if (File.Exists(resultPath))
            File.Delete(resultPath);

        var error = new StringBuilder(4096);
        var result = RunNative(
            jvmPath,
            runtimeHome,
            smokeJar,
            "HelloWorld",
            filesDirectory,
            cacheDirectory,
            nativeLibraryDirectory,
            architecture,
            resultPath,
            error,
            (nuint)error.Capacity
        );

        if (result != 0)
            throw new InvalidOperationException(
                "Native Java VM launch failed (" + result + "): " + error
            );

        if (!File.Exists(resultPath))
            throw new InvalidDataException("The Java VM returned without writing its smoke-test result.");

        var outputText = File.ReadAllText(resultPath);
        if (!outputText.StartsWith("NECESSE_JVM_SMOKE_OK:17", StringComparison.Ordinal))
            throw new InvalidDataException("The Java VM smoke test returned an unexpected result.");

        return outputText;
    }
}
