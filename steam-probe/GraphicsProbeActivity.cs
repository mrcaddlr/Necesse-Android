using Android.App;
using Android.Opengl;
using Android.OS;
using Android.Views;
using Android.Widget;
using Javax.Microedition.Khronos.Egl;
using Javax.Microedition.Khronos.Opengles;

namespace Necesse.SteamProbe;

[Activity(Label = "Necesse graphics compatibility", Exported = false)]
public sealed class GraphicsProbeActivity : Activity, GLSurfaceView.IRenderer
{
    private GLSurfaceView? _surface;
    private TextView? _status;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        var layout = new LinearLayout(this)
        {
            Orientation = Orientation.Vertical
        };
        layout.SetPadding(32, 32, 32, 32);

        var title = new TextView(this)
        {
            Text = "Android graphics check",
            TextSize = 23
        };
        layout.AddView(title);

        _status = new TextView(this)
        {
            Text = "Creating an OpenGL ES 2.0 context…",
            TextSize = 14
        };
        _status.SetPadding(0, 16, 0, 16);
        layout.AddView(_status);

        _surface = new GLSurfaceView(this);
        _surface.SetEGLContextClientVersion(2);
        _surface.SetRenderer(this);
        _surface.RenderMode = GLSurfaceView.RenderMode.WhenDirty;
        layout.AddView(_surface, new LinearLayout.LayoutParams(
            ViewGroup.LayoutParams.MatchParent,
            0,
            1
        ));

        SetContentView(layout);
    }

    public void OnSurfaceCreated(IGL10? gl, Javax.Microedition.Khronos.Egl.EGLConfig? config)
    {
        if (gl is null) return;
        var vendor = gl.GlGetString(IGL10.GlVendor) ?? "Unknown";
        var renderer = gl.GlGetString(IGL10.GlRenderer) ?? "Unknown";
        var version = gl.GlGetString(IGL10.GlVersion) ?? "Unknown";
        RunOnUiThread(() =>
        {
            if (_status is not null)
                _status.Text =
                    "OpenGL ES context created successfully.\n\n" +
                    "Vendor: " + vendor + "\n" +
                    "Renderer: " + renderer + "\n" +
                    "Version: " + version + "\n\n" +
                    "This confirms Android graphics context creation. It does not yet prove LWJGL or Necesse compatibility.";
        });
    }

    public void OnSurfaceChanged(IGL10? gl, int width, int height)
    {
        gl?.GlViewport(0, 0, width, height);
    }

    public void OnDrawFrame(IGL10? gl)
    {
        if (gl is null) return;
        gl.GlClearColor(0.10f, 0.12f, 0.16f, 1.0f);
        gl.GlClear(IGL10.GlColorBufferBit);
    }

    protected override void OnResume()
    {
        base.OnResume();
        _surface?.OnResume();
    }

    protected override void OnPause()
    {
        _surface?.OnPause();
        base.OnPause();
    }
}
