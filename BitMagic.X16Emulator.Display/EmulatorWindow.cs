using Silk.NET.OpenGL;
using Silk.NET.Windowing;
using System.Diagnostics;
using System.Reflection;
using BitMagic.Common;
using Silk.NET.Core;
using Silk.NET.Input;
using System.Numerics;
using System.Runtime.InteropServices;

namespace BitMagic.X16Emulator.Display;

public class ControlKeyPressedEventArgs : EventArgs
{
    public Key Key { get; set; }
    public ControlKeyPressedEventArgs(Key key)
    {
        Key = key;
    }
}

public class EmulatorWindow : IDisposable
{
    // Windows only, only called behind OperatingSystem.IsWindows().
    [DllImport("dwmapi.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int dwAttribute, ref int pvAttribute, int cbAttribute);

    [DllImport("user32.dll")]
    public static extern IntPtr GetAncestor(IntPtr hwnd, GetAncestorFlags gaFlags);

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();

    public enum GetAncestorFlags
    {
        GetParent = 1,
        GetRoot = 2,
        GetRootOwner = 3
    }

    // The window icon menu (system menu), Windows only.
    [DllImport("user32.dll")]
    private static extern IntPtr GetSystemMenu(IntPtr hwnd, bool revert);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool AppendMenuW(IntPtr menu, uint flags, UIntPtr id, string? item);

    [DllImport("user32.dll")]
    private static extern IntPtr SetWindowLongPtrW(IntPtr hwnd, int index, IntPtr value);

    [DllImport("user32.dll")]
    private static extern IntPtr CallWindowProcW(IntPtr previous, IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

    private delegate IntPtr WndProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam);

    private const int GWLP_WNDPROC = -4;
    private const uint WM_SYSCOMMAND = 0x0112;
    private const uint MF_STRING = 0x0000;
    private const uint MF_SEPARATOR = 0x0800;
    private const int MenuNmi = 0x0010;     // system menu ids need the bottom 4 bits clear, and to be below 0xf000

    private IntPtr _hwnd;
    private IntPtr _previousWndProc;
    private WndProc? _wndProc;              // kept so the delegate isn't collected while windows holds it

    private GL? _gl;
    private IWindow? _window;
    private IInputContext? _input;
    private Shader? _shader;
    private X16EImage[]? _images;

    private GlObject[]? _layers;
    private uint _lastCount;
    private long _lastTicks;
    private double _speed = 0;
    private double _fps = 0;
    private readonly Stopwatch _stopwatch = new Stopwatch();
    private Emulator? _emulator;
    private bool _closing = false;
    private bool _disposed = false;
    private bool _hasMouse = false;
    private Vector2 _lastMousePosition;
    private IGamepad[]? _joysticks;

    private int _mouseX = 0;
    private int _mouseY = 0;
    private Timer? _mouseTimer = null;
    private readonly object _mouseLock = new();
    private int _mouseButtonsDown = 0;      // buttons currently held
    private int _mouseButtonsClicked = 0;   // buttons pressed since the last packet, so short clicks aren't lost
    private int _mouseButtonsSent = 0;      // button state in the last packet sent
    private float _mouseWheel = 0;          // wheel notches not sent yet, positive towards the user

    private Silk.NET.Maths.Vector2D<int>? _lastPosition;

    // Key the remembered window position is stored under, so each host keeps its own.
    public string SettingsKey { get; set; } = "x16e";

    public event EventHandler<ControlKeyPressedEventArgs>? ControlKeyPressed;

    private readonly HashSet<Key> _hotKeysDown = new();   // keys the window kept for a hot key, so their key up is kept too

    private EmulatorAudio? _audio;
    private readonly object _lock = new();

    public void Run(Emulator emulator)
    {
        _closing = false;
        _emulator = emulator;

        var options = WindowOptions.Default;

        options.VSync = false;
        options.ShouldSwapAutomatically = true;

        // project setting first, then where it was last time. OnLoad moves it back on screen if needed.
        var position = emulator.WindowPosition ?? WindowSettings.LoadPosition(SettingsKey);
        if (position.HasValue)
            options.Position = new Silk.NET.Maths.Vector2D<int>(position.Value.X, position.Value.Y);

        _window = Window.Create(options);

        _images = new X16EImage[7];
        _images[0] = new X16EImage(_emulator, 0);
        _images[1] = new X16EImage(_emulator, 1);
        _images[2] = new X16EImage(_emulator, 2);
        _images[3] = new X16EImage(_emulator, 3);
        _images[4] = new X16EImage(_emulator, 4);
        _images[5] = new X16EImage(_emulator, 5);
        _images[6] = new X16EImage(_emulator, 6);

        var scale = emulator.WindowScale > 0.1 ? emulator.WindowScale : 1;

        _window.Size = new Silk.NET.Maths.Vector2D<int> { X = (int)(640 * scale), Y = (int)(480 * scale) };
        _window.Title = "BitMagic! X16E";
        _window.WindowBorder = WindowBorder.Fixed;

        _window.Load += OnLoad;
        _window.Render += OnRender;
        _window.Closing += OnClose;
        _window.FocusChanged += OnFocusChanged;
        _window.Move += OnMove;

        _audio = new EmulatorAudio(_emulator) { Muted = _emulator.MuteAudio };

        _stopwatch.Start();

        _audio.StartPlayback();
        _window.Run();

        // the window is closed by now, so use the position tracked while it was open
        if (_lastPosition.HasValue)
            WindowSettings.SavePosition(SettingsKey, _lastPosition.Value.X, _lastPosition.Value.Y);
    }

    private void OnMove(Silk.NET.Maths.Vector2D<int> position)
    {
        _lastPosition = position;
    }

    // If no monitor shows the title bar (monitor unplugged, resolution changed, bad project
    // setting) then centre the window on the main monitor so it can be found again.
    private void EnsureVisible()
    {
        if (_window == null) return;

        const int titleBarHeight = 30;
        const int minimumVisibleWidth = 100;

        var position = _window.Position;
        var width = Math.Min(_window.Size.X, minimumVisibleWidth);
        var left = position.X;
        var top = position.Y - titleBarHeight; // Position is the client area, the title bar is above it
        var right = position.X + width;
        var bottom = position.Y;

        // GLFW can report no monitors, or a monitor with empty bounds (e.g. after displays sleep
        // while a long running X16D has no window open). Centring on that puts the window off
        // screen, so if we can't see any real monitors leave the window where it is.
        var monitors = Silk.NET.Windowing.Monitor.GetMonitors(_window)
            .Select(m => m.Bounds)
            .Where(b => b.Size.X > 0 && b.Size.Y > 0)
            .ToArray();

        if (monitors.Length == 0)
        {
            _lastPosition = _window.Position;
            return;
        }

        var visible = monitors.Any(b =>
            left >= b.Origin.X && right <= b.Origin.X + b.Size.X &&
            top >= b.Origin.Y && bottom <= b.Origin.Y + b.Size.Y);

        if (!visible)
        {
            var main = Silk.NET.Windowing.Monitor.GetMainMonitor(_window).Bounds;
            if (main.Size.X <= 0 || main.Size.Y <= 0)
                main = monitors[0];

            // not using Silk's Center() as its frame size calculation is wrong
            _window.Position = new Silk.NET.Maths.Vector2D<int>(
                main.Origin.X + Math.Max(0, (main.Size.X - _window.Size.X) / 2),
                main.Origin.Y + Math.Max(titleBarHeight, (main.Size.Y - _window.Size.Y) / 2));
        }

        _lastPosition = _window.Position;
    }

    private void EmulatorWindow_KeyUp(IKeyboard arg1, Key arg2, int arg3)
    {
        if (_emulator == null) return;

        // the X16 didn't see this key go down, so it doesn't see it come up either
        if (_hotKeysDown.Remove(arg2))
            return;

        _emulator!.SmcBuffer.KeyUp(arg2);
    }

    private void EmulatorWindow_KeyDown(IKeyboard arg1, Key arg2, int arg3)
    {
        if (_emulator == null) return;
        // hot keys are opt in, otherwise every key goes to the X16
        if (_emulator.HotKeys && arg1.IsKeyPressed(Key.Menu) && arg1.IsKeyPressed(Key.ControlLeft))
        {
            _hotKeysDown.Add(arg2);

            if (arg2 == Key.N)
            {
                _emulator.PressNmiButton();
                return;
            }

            if (ControlKeyPressed != null)
                ControlKeyPressed(null, new ControlKeyPressedEventArgs(arg2));

            return;
        }
        _emulator!.SmcBuffer.KeyDown(arg2);
    }

    //private static void EmulatorWindow_KeyChar(IKeyboard arg1, char arg2)
    //{
    //    Console.WriteLine($"Rec {(byte)arg2:X2}");
    //}

    private unsafe void OnLoad()
    {
        if (_window == null) throw new Exception("_window not set");
        if (_images == null) throw new Exception("_images not set");

        _input = _window.CreateInput();
        _input.Keyboards[0].KeyUp += EmulatorWindow_KeyUp;
        _input.Keyboards[0].KeyDown += EmulatorWindow_KeyDown;
        //input.Keyboards[0].KeyChar += EmulatorWindow_KeyChar;

        _input.Mice[0].Cursor.CursorMode = CursorMode.Normal;
        _input.Mice[0].DoubleClick += EmulatorWindow_Click;
        _input.Mice[0].MouseUp += EmulatorWindow_MouseUp;
        _input.Mice[0].MouseDown += EmulatorWindow_MouseDown;
        _input.Mice[0].MouseMove += EmulatorWindow_MouseMove;
        _input.Mice[0].Scroll += EmulatorWindow_Scroll;

        _joysticks = _input.Gamepads.Take(4).ToArray();
        _emulator!.JoystickData = 0;
        _emulator.JoystickNewMask = 0;

        for (var i = 0; i < 4; i++)
        {
            var bitshift = (3 - i) * 16;
            var mask = (ulong)0xffff << bitshift;

            if (i >= _joysticks.Length || _joysticks[i] == null)
            {
                _emulator.JoystickData |= (ulong)0xffff << bitshift;
                _emulator.JoystickNewMask |= (ulong)0x8000 << bitshift; // disconnected joypads always have 1, connected 0
                continue;
            }

            var initData = (ulong)0x0000 << bitshift;
            _emulator.JoystickNewMask |= (ulong)0x0000 << bitshift; // disconnected joypads always have 1, connected 0
            _emulator.JoystickData |= initData;

            var button_b = _joysticks[i].B().Index;
            var button_y = _joysticks[i].Y().Index;
            var button_select = _joysticks[i].Back().Index;
            var button_start = _joysticks[i].Start().Index;
            var button_up = _joysticks[i].DPadUp().Index;
            var button_down = _joysticks[i].DPadDown().Index;
            var button_left = _joysticks[i].DPadLeft().Index;
            var button_right = _joysticks[i].DPadRight().Index;
            var button_a = _joysticks[i].A().Index;
            var button_x = _joysticks[i].X().Index;
            var button_l = _joysticks[i].LeftBumper().Index;
            var button_r = _joysticks[i].RightBumper().Index;

            var joystickDelegate = (IGamepad g, Button _) =>
            {
                ulong buttons = 0xf000; // top 4 bytes are always 1 (which is a 0 to the x16 apparently)
                buttons |= !g.Buttons[button_b].Pressed ? 0b1 : (ulong)0;
                buttons |= !g.Buttons[button_y].Pressed ? 0b10 : (ulong)0;
                buttons |= !g.Buttons[button_select].Pressed ? 0b100 : (ulong)0;
                buttons |= !g.Buttons[button_start].Pressed ? 0b1000 : (ulong)0;
                buttons |= !g.Buttons[button_up].Pressed ? 0b10000 : (ulong)0;
                buttons |= !g.Buttons[button_down].Pressed ? 0b100000 : (ulong)0;
                buttons |= !g.Buttons[button_left].Pressed ? 0b1000000 : (ulong)0;
                buttons |= !g.Buttons[button_right].Pressed ? 0b10000000 : (ulong)0;
                buttons |= !g.Buttons[button_a].Pressed ? 0b000100000000 : (ulong)0;
                buttons |= !g.Buttons[button_x].Pressed ? 0b001000000000 : (ulong)0;
                buttons |= !g.Buttons[button_l].Pressed ? 0b010000000000 : (ulong)0;
                buttons |= !g.Buttons[button_r].Pressed ? 0b100000000000 : (ulong)0;
                buttons <<= bitshift;

                var data = _emulator.JoystickData & ~mask;
                data |= buttons;
                _emulator.JoystickData = data;
            };

            joystickDelegate(_joysticks[i], new Button());  // get init state
            _joysticks[i].ButtonDown += joystickDelegate;
            _joysticks[i].ButtonUp += joystickDelegate;
        }

        _window.FocusChanged += _window_FocusChanged;

        EnsureVisible();

        _window.SetDefaultIcon();
        _gl = GL.GetApi(_window);

        // The default viewport is the framebuffer size when the context was created. Where the
        // framebuffer isn't the window's logical size (Wayland, including WSLg, at a display
        // scale other than 100%) it's resized afterwards, so the viewport has to follow it or
        // the image only fills part of the window.
        SetViewport(_window.FramebufferSize);
        _window.FramebufferResize += SetViewport;

        _layers = new GlObject[_images.Length];

        for (var i = 0; i < _images.Length; i++)
        {
            _layers[i] = new GlObject();
            _layers[i].OnLoad(_gl, _images[i], i / 10f);
        }

        _shader = new Shader(_gl, @"shader.vert", @"shader.frag");
        _emulator!.Control = Control.Run;

        if (!OperatingSystem.IsWindows())
            return;

        var assembly = Assembly.GetEntryAssembly();
        if (assembly != null)
        {
            string resourceName = assembly.GetManifestResourceNames().Single(str => str.EndsWith("butterfly.jpg"));
            using (Stream stream = assembly.GetManifestResourceStream(resourceName) ?? throw new Exception("butterfly.jpg not found"))
            using (BinaryReader reader = new BinaryReader(stream))
            {
                var icon = ImageFile.Load(reader.ReadBytes((int)stream.Length));
                var silkIcon = MemoryMarshal.AsBytes(icon.Pixels.AsSpan()).ToArray();

                var rawIcon = new RawImage(icon.Width, icon.Height, new Memory<byte>(silkIcon));

                _window.SetWindowIcon(ref rawIcon);
            }
        }

        var pvAttribute = 1; // do not round
        var handle = _window.Native?.DXHandle;
        if (handle.HasValue)
        {
            DwmSetWindowAttribute(handle.Value, 33, ref pvAttribute, Marshal.SizeOf(pvAttribute));
            AddIconMenu(handle.Value);
        }
    }

    // Adds the NMI button to the window's icon menu. GLFW owns the window procedure, so ours goes in front of it to
    // catch the menu item and passes everything else on.
    private void AddIconMenu(IntPtr hwnd)
    {
        var menu = GetSystemMenu(hwnd, false);
        if (menu == IntPtr.Zero)
            return;

        AppendMenuW(menu, MF_SEPARATOR, UIntPtr.Zero, null);
        AppendMenuW(menu, MF_STRING, (UIntPtr)MenuNmi, "NMI");

        _hwnd = hwnd;
        _wndProc = IconMenuWndProc;
        _previousWndProc = SetWindowLongPtrW(hwnd, GWLP_WNDPROC, Marshal.GetFunctionPointerForDelegate(_wndProc));
    }

    private IntPtr IconMenuWndProc(IntPtr hwnd, uint msg, IntPtr wParam, IntPtr lParam)
    {
        if (msg == WM_SYSCOMMAND && ((int)wParam & 0xfff0) == MenuNmi)
        {
            _emulator?.PressNmiButton();
            return IntPtr.Zero;
        }

        return CallWindowProcW(_previousWndProc, hwnd, msg, wParam, lParam);
    }

    private void RemoveIconMenu()
    {
        if (_previousWndProc == IntPtr.Zero)
            return;

        SetWindowLongPtrW(_hwnd, GWLP_WNDPROC, _previousWndProc);
        _previousWndProc = IntPtr.Zero;
    }

    private void SetViewport(Silk.NET.Maths.Vector2D<int> framebufferSize)
    {
        if (framebufferSize.X > 0 && framebufferSize.Y > 0)
            _gl?.Viewport(0, 0, (uint)framebufferSize.X, (uint)framebufferSize.Y);
    }

    // If we lose focus, then stop capturing the mouse
    private void _window_FocusChanged(bool obj)
    {
        if (obj || !_hasMouse)
            return;

        //var input = _window.CreateInput();
        _input!.Mice[0].Cursor.CursorMode = CursorMode.Normal;
        _hasMouse = false;
        _mouseTimer?.Dispose();
        _mouseTimer = null;

        // release anything the X16 still thinks is held
        lock (_mouseLock)
        {
            if (_mouseButtonsSent != 0)
                _emulator?.SmcBuffer.PushMouse(0, 0, SmcBuffer.MouseButtons.None);
            _mouseButtonsDown = 0;
            _mouseButtonsClicked = 0;
            _mouseButtonsSent = 0;
            _mouseWheel = 0;
            _lastMousePosition = default;
        }
    }

    // If we click then we capture the mouse and pass movement to the emulator.
    private void EmulatorWindow_Click(IMouse arg1, Silk.NET.Input.MouseButton arg2, System.Numerics.Vector2 arg3)
    {
        if (_hasMouse)
            return;

        //var input = _window.CreateInput();
        _input!.Mice[0].Cursor.CursorMode = CursorMode.Raw;
        lock (_mouseLock)
        {
            _mouseX = 0;
            _mouseY = 0;
            _mouseButtonsDown = 0;
            _mouseButtonsClicked = 0;
            _mouseButtonsSent = 0;
            _mouseWheel = 0;
            _lastMousePosition = default;
        }
        _hasMouse = true;
        _mouseTimer = new Timer(CheckMouseMove, null, 20, 20);
    }

    private void EmulatorWindow_MouseMove(IMouse arg1, System.Numerics.Vector2 position)
    {
        if (!_hasMouse)
            return;

        lock (_mouseLock)
        {
            if (_lastMousePosition == default)
            {
                _lastMousePosition = position;
                return;
            }

            _mouseX += (int)(position.X - _lastMousePosition.X);
            _mouseY += (int)(position.Y - _lastMousePosition.Y);
            _lastMousePosition = position;
        }
    }

    private void EmulatorWindow_MouseDown(IMouse arg1, Silk.NET.Input.MouseButton arg2)
    {
        if (!_hasMouse)
            return;

        var button = ToX16Button(arg2);
        lock (_mouseLock)
        {
            _mouseButtonsDown |= button;
            _mouseButtonsClicked |= button;
        }
    }

    private void EmulatorWindow_MouseUp(IMouse arg1, Silk.NET.Input.MouseButton arg2)
    {
        if (!_hasMouse)
            return;

        lock (_mouseLock)
            _mouseButtonsDown &= ~ToX16Button(arg2);
    }

    private static int ToX16Button(Silk.NET.Input.MouseButton button) => button switch
    {
        Silk.NET.Input.MouseButton.Left => (int)SmcBuffer.MouseButtons.Left,
        Silk.NET.Input.MouseButton.Right => (int)SmcBuffer.MouseButtons.Right,
        Silk.NET.Input.MouseButton.Middle => (int)SmcBuffer.MouseButtons.Middle,
        Silk.NET.Input.MouseButton.Button4 => (int)SmcBuffer.MouseButtons.Button4,
        Silk.NET.Input.MouseButton.Button5 => (int)SmcBuffer.MouseButtons.Button5,
        _ => 0
    };

    private void EmulatorWindow_Scroll(IMouse arg1, ScrollWheel wheel)
    {
        if (!_hasMouse)
            return;

        // the host is positive away from the user, ps/2 towards. Kept as a float as touchpads send part notches.
        lock (_mouseLock)
            _mouseWheel -= wheel.Y;
    }

    private void CheckMouseMove(Object? stateInfo)
    {
        if (_emulator == null)          // timer can still fire once after Dispose()
            return;

        lock (_mouseLock)
        {
            // include buttons clicked since the last packet, so a press+release inside one tick is still seen
            var buttons = _mouseButtonsDown | _mouseButtonsClicked;
            _mouseButtonsClicked = 0;

            var wheel = (int)_mouseWheel;   // whole notches, the rest waits for the next tick

            if (_mouseX == 0 && _mouseY == 0 && wheel == 0 && buttons == _mouseButtonsSent)
                return;

            _emulator.SmcBuffer.PushMouse(_mouseX, _mouseY, (SmcBuffer.MouseButtons)buttons, wheel);
            _mouseButtonsSent = buttons;
            _mouseX = 0;
            _mouseY = 0;
            _mouseWheel -= wheel;
        }
    }

    // the key up for a held key never arrives once focus has gone, so stop it repeating forever.
    private void OnFocusChanged(bool focused)
    {
        if (!focused)
            _emulator?.SmcBuffer.StopKeyRepeat();
    }

    private unsafe void OnRender(double deltaTime)
    {
        //lock (_lock)
        //{
            if (_closing) return;

            _emulator?.SmcBuffer.TickKeyRepeat();
            if (_gl == null) throw new ArgumentNullException(nameof(_gl));
            if (_shader == null) throw new ArgumentNullException(nameof(_shader));
            if (_layers == null) throw new ArgumentNullException(nameof(_layers));

            //_gl.Enable(EnableCap.DepthTest);
            //_gl.Enable(GLEnum.Blend);
            // _gl.BlendFunc(BlendingFactor.SrcColor, BlendingFactor.SrcColor);
            _gl.Clear(ClearBufferMask.ColorBufferBit);

            //_layers[0].OnRender(_gl, _shader, _requireUpdate);

            // clear it before drawing, and only if it was set, so a frame that's ready while this one is being drawn isn't
            // lost: if the picture then stays still there won't be another
            var newFrame = _emulator!.RenderReady;
            if (newFrame)
                _emulator.RenderReady = false;

            foreach (var i in _layers)
            {
                if (_closing) return;
                i.OnRender(_gl, _shader, newFrame);
            }

            // no new frame, so give the host a rest rather than drawing the same one again as fast as it can
            if (!newFrame)
                System.Threading.Thread.Sleep(1);

            var thisTicks = _stopwatch.ElapsedMilliseconds;
            if (thisTicks - _lastTicks > 1000)
            {
                var thisCount = _emulator.Vera.Frame_Count;

                if (thisCount == _lastCount) // no frames this second?
                {
                    _speed = 0;
                    _fps = 0;
                }
                else
                {
                    var tickDelta = thisTicks - _lastTicks;
                    _fps = (thisCount - _lastCount) / (tickDelta / 1000.0);
                    _speed = _fps / 59.523809;
                }

                var audioDelay = _audio?.Delay / (double)0x100;

                _window!.Title = $"BitMagic! X16E [{_speed:0.00%} \\ {_fps:0.0} fps \\ {_speed * 8.0:0}Mhz] AD {audioDelay:0.0} {(_hasMouse ? "* MOUSE CAPTURED *" : "")}";
                _lastCount = thisCount;
                _lastTicks = thisTicks;
            }
       // }
        //_emulator.Control = Control.Run;
    }

    public void PauseAudio()
    {
        _audio?.StopPlayback();
    }

    public void ContinueAudio()
    {
        _audio?.StartPlayback();
    }

    private void OnClose()
    {
        Console.WriteLine("OnClose");
        _closing = true;

        if (OperatingSystem.IsWindows())
            RemoveIconMenu();

        // Program.cs blocks on EmulatorThread.Join() as soon as window.Run() returns, and
        // that join only completes once the native loop sees Control.Stop and hands back
        // control from Emulate(). Dispose() (below) also sets this, but Dispose() doesn't
        // run until AFTER that join -- so without setting it here too, closing the window
        // deadlocks the process instead of exiting.
        if (_emulator != null)
            _emulator.Control = Control.Stop;
    }

    public void Stop()
    {
        Console.WriteLine("STOP called");
        _closing = true;
        StopAudio();            // join SDL's audio thread now, before the emulator's buffers can be freed
        _window?.Close();
    }

    // Tears down the SDL audio device synchronously. CloseAudioDevice joins SDL's audio
    // callback thread, so once this returns nothing is reading the emulator's audio buffers
    // and they are safe to free. Safe to call from any thread and more than once.
    public void StopAudio()
    {
        EmulatorAudio? audio;
        lock (_lock)
        {
            audio = _audio;
            _audio = null;
        }
        audio?.Dispose();
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;

        // Mouse timer first: CheckMouseMove dereferences _emulator, which is nulled below.
        _mouseTimer?.Dispose();
        _mouseTimer = null;

        // Audio next: joins SDL's callback thread so nothing is reading the emulator's
        // audio buffers past this point. No-op if Stop() already did it.
        StopAudio();

        if (_layers != null)
        {
            foreach (var i in _layers)
            {
                i.Dispose();
            }
        }

        if (_emulator != null)
            _emulator.Control = Control.Stop;

        if (_input != null)
        {
            _input.Keyboards[0].KeyUp -= EmulatorWindow_KeyUp;
            _input.Keyboards[0].KeyDown -= EmulatorWindow_KeyDown;
            _input.Mice[0].DoubleClick -= EmulatorWindow_Click;
            _input.Mice[0].MouseUp -= EmulatorWindow_MouseUp;
            _input.Mice[0].MouseDown -= EmulatorWindow_MouseDown;
            _input.Mice[0].MouseMove -= EmulatorWindow_MouseMove;
            _input.Mice[0].Scroll -= EmulatorWindow_Scroll;
        }

        _gl?.Dispose();
        _gl = null;
        _window?.Dispose();
        _window = null;
        _shader?.Dispose();
        _shader = null;
        _images = null;
        _layers = null;
        _emulator = null;
        _input?.Dispose();
        _input = null;
        _joysticks = null;
    }
}
