using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace Vela.Avalonia.Controls;

internal sealed class VelaTrayClickEventArgs(PixelPoint? anchorPoint) : EventArgs
{
    public PixelPoint? AnchorPoint { get; } = anchorPoint;
}

/// <summary>
/// Native Windows Win32 <c>Shell_NotifyIconW</c> bridge used by <see cref="VelaTrayIcon"/> for interactive modes
/// (<see cref="VelaTrayPresentation.VelaMenu"/>, <see cref="VelaTrayPresentation.VelaPopover"/>, and
/// <see cref="VelaTrayPresentation.CommandOnly"/>).
/// Avalonia's built-in Windows <c>TrayIcon</c> only exposes left-click (<c>Clicked</c>) and binds right-click
/// exclusively to a Win32 <c>NativeMenu</c>. This Native-AOT-compatible Win32 bridge exposes separate
/// <see cref="Clicked"/> (left-click) and <see cref="RightClicked"/> (right-click) events with exact cursor anchor
/// coordinates, foreground activation, and automatic recovery across Explorer restarts (<c>TaskbarCreated</c>).
/// </summary>
internal sealed class VelaWindowsTrayIcon : IDisposable
{
    private const string WindowClassName = "VelaTrayMessageWindow";
    private const int ErrorClassAlreadyExists = 1410;

    private const uint WmApp = 0x8000;
    private const uint WmTrayNotify = WmApp + 1;
    private const uint WmLButtonUp = 0x0202;
    private const uint WmRButtonUp = 0x0205;

    private const uint NimAdd = 0x00000000;
    private const uint NimModify = 0x00000001;
    private const uint NimDelete = 0x00000002;

    private const uint NifMessage = 0x00000001;
    private const uint NifIcon = 0x00000002;
    private const uint NifTip = 0x00000004;

    private const int SmCxSmIcon = 49;
    private const int SmCySmIcon = 50;
    private const uint IconVersion3 = 0x00030000;
    private const uint LrDefaultColor = 0x00000000;

    private static ReadOnlySpan<byte> PngMagic => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private static readonly object ClassLock = new();
    private static bool _classRegistered;
    private static uint _taskbarCreatedMessage;
    private static WndProcDelegate? _pinnedWndProc;
    private static int _nextIconId;
    private static readonly ConcurrentDictionary<nint, WeakReference<VelaWindowsTrayIcon>> Windows = new();

    private readonly uint _iconId;
    private nint _hwnd;
    private nint _hIcon;
    private string? _toolTip;
    private bool _isVisible = true;
    private bool _isAdded;
    private bool _isDisposed;

    public event EventHandler<VelaTrayClickEventArgs>? Clicked;
    public event EventHandler<VelaTrayClickEventArgs>? RightClicked;

    public bool IsCreated => _hwnd != nint.Zero && !_isDisposed;

    public VelaWindowsTrayIcon()
    {
        _iconId = (uint)Interlocked.Increment(ref _nextIconId);

        if (!OperatingSystem.IsWindows())
            return;

        try
        {
            var hInstance = GetModuleHandleW(null);
            if (!EnsureWindowClass(hInstance))
                return;

            // Use an invisible top-level window (not HWND_MESSAGE) so we also receive TaskbarCreated broadcasts.
            var hwnd = CreateWindowExW(
                dwExStyle: 0,
                lpClassName: WindowClassName,
                lpWindowName: string.Empty,
                dwStyle: 0,
                x: 0,
                y: 0,
                nWidth: 0,
                nHeight: 0,
                hWndParent: nint.Zero,
                hMenu: nint.Zero,
                hInstance: hInstance,
                lpParam: nint.Zero);

            if (hwnd == nint.Zero)
                return;

            _hwnd = hwnd;
            Windows[hwnd] = new WeakReference<VelaWindowsTrayIcon>(this);
        }
        catch
        {
            Dispose();
        }
    }

    public void SetIconBytes(byte[] iconBytes)
    {
        if (!IsCreated || iconBytes.Length == 0)
            return;

        try
        {
            var cx = GetSystemMetrics(SmCxSmIcon);
            var cy = GetSystemMetrics(SmCySmIcon);
            if (cx <= 0) cx = 32;
            if (cy <= 0) cy = 32;

            var slice = ExtractIconResourceSlice(iconBytes, Math.Max(cx, cy), out var offset, out var length);
            if (slice.IsEmpty || length <= 0)
                return;

            nint newIcon;
            var handle = GCHandle.Alloc(iconBytes, GCHandleType.Pinned);
            try
            {
                var ptr = handle.AddrOfPinnedObject() + offset;
                newIcon = CreateIconFromResourceEx(
                    ptr,
                    (uint)length,
                    fIcon: 1,
                    dwVer: IconVersion3,
                    cxDesired: cx,
                    cyDesired: cy,
                    flags: LrDefaultColor);
            }
            finally
            {
                handle.Free();
            }

            if (newIcon == nint.Zero)
                return;

            var previousIcon = _hIcon;
            _hIcon = newIcon;
            SyncShellIcon();

            if (previousIcon != nint.Zero)
                DestroyIcon(previousIcon);
        }
        catch
        {
            // Ignore malformed icon updates safely.
        }
    }

    public void SetToolTip(string? toolTipText)
    {
        if (!IsCreated)
            return;

        _toolTip = toolTipText;
        SyncShellIcon();
    }

    public void SetIsVisible(bool isVisible)
    {
        if (!IsCreated)
            return;

        _isVisible = isVisible;
        SyncShellIcon();
    }

    /// <summary>
    /// Brings a top-level Avalonia window to the Win32 foreground so flyouts receive reliable deactivation
    /// and restored main windows appear cleanly in front of other applications.
    /// </summary>
    public static void BringWindowToForeground(Window? window)
    {
        if (!OperatingSystem.IsWindows() || window is null)
            return;

        try
        {
            var handle = window.TryGetPlatformHandle()?.Handle ?? nint.Zero;
            if (handle != nint.Zero)
                SetForegroundWindow(handle);
        }
        catch
        {
            // Safe no-op if platform handle is unavailable.
        }
    }

    public void Dispose()
    {
        if (_isDisposed)
            return;

        _isDisposed = true;

        if (_hwnd != nint.Zero)
        {
            if (_isAdded)
            {
                try
                {
                    var nid = CreateBaseNotifyData(_hwnd, _iconId);
                    Shell_NotifyIconW(NimDelete, ref nid);
                }
                catch
                {
                    // Ignore teardown failures.
                }
                _isAdded = false;
            }

            Windows.TryRemove(_hwnd, out _);
            try
            {
                DestroyWindow(_hwnd);
            }
            catch
            {
                // Ignore teardown failures.
            }
            _hwnd = nint.Zero;
        }

        if (_hIcon != nint.Zero)
        {
            try
            {
                DestroyIcon(_hIcon);
            }
            catch
            {
                // Ignore teardown failures.
            }
            _hIcon = nint.Zero;
        }
    }

    private void SyncShellIcon()
    {
        if (!IsCreated)
            return;

        try
        {
            if (!_isVisible)
            {
                if (_isAdded)
                {
                    var del = CreateBaseNotifyData(_hwnd, _iconId);
                    Shell_NotifyIconW(NimDelete, ref del);
                    _isAdded = false;
                }
                return;
            }

            var nid = CreateBaseNotifyData(_hwnd, _iconId);
            nid.uFlags = NifMessage | NifTip | (_hIcon != nint.Zero ? NifIcon : 0u);
            nid.uCallbackMessage = WmTrayNotify;
            nid.hIcon = _hIcon;
            WriteFixedTip(ref nid.szTip, _toolTip);

            if (!_isAdded)
            {
                if (Shell_NotifyIconW(NimAdd, ref nid))
                    _isAdded = true;
            }
            else if (!Shell_NotifyIconW(NimModify, ref nid))
            {
                // If Explorer dropped the icon, re-register cleanly.
                if (Shell_NotifyIconW(NimAdd, ref nid))
                    _isAdded = true;
            }
        }
        catch
        {
            // Ignore shell notification failures safely.
        }
    }

    private void HandleTaskbarCreated()
    {
        if (_isDisposed)
            return;

        _isAdded = false;
        SyncShellIcon();
    }

    private static bool EnsureWindowClass(nint hInstance)
    {
        if (_classRegistered)
            return true;

        lock (ClassLock)
        {
            if (_classRegistered)
                return true;

            _taskbarCreatedMessage = RegisterWindowMessageW("TaskbarCreated");
            _pinnedWndProc = WndProc;

            var classNamePtr = Marshal.StringToHGlobalUni(WindowClassName);
            try
            {
                var wc = new WNDCLASSEXW
                {
                    cbSize = (uint)Unsafe.SizeOf<WNDCLASSEXW>(),
                    lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_pinnedWndProc),
                    hInstance = hInstance,
                    lpszClassName = classNamePtr,
                };

                var atom = RegisterClassExW(ref wc);
                if (atom == 0 && Marshal.GetLastWin32Error() != ErrorClassAlreadyExists)
                    return false;

                _classRegistered = true;
                return true;
            }
            finally
            {
                Marshal.FreeHGlobal(classNamePtr);
            }
        }
    }

    private static nint WndProc(nint hWnd, uint msg, nuint wParam, nint lParam)
    {
        if (msg == WmTrayNotify)
        {
            if (Windows.TryGetValue(hWnd, out var weak) && weak.TryGetTarget(out var owner) && !owner._isDisposed)
            {
                var mouseMsg = (uint)((ulong)lParam & 0xFFFF);
                if (mouseMsg is WmLButtonUp or WmRButtonUp)
                {
                    var isRightClick = mouseMsg == WmRButtonUp;
                    var anchor = VelaTrayFlyoutPositioner.TryGetCursorScreenPosition();

                    // Claim foreground permission while handling the taskbar notification callback.
                    SetForegroundWindow(hWnd);

                    Dispatcher.UIThread.Post(() => owner.RaiseClick(isRightClick, anchor));
                }
            }
            return nint.Zero;
        }

        if (_taskbarCreatedMessage != 0 && msg == _taskbarCreatedMessage)
        {
            if (Windows.TryGetValue(hWnd, out var weak) && weak.TryGetTarget(out var owner) && !owner._isDisposed)
                Dispatcher.UIThread.Post(owner.HandleTaskbarCreated);
            return nint.Zero;
        }

        return DefWindowProcW(hWnd, msg, wParam, lParam);
    }

    private void RaiseClick(bool isRightClick, PixelPoint? anchor)
    {
        if (_isDisposed)
            return;

        var args = new VelaTrayClickEventArgs(anchor);
        if (isRightClick)
            RightClicked?.Invoke(this, args);
        else
            Clicked?.Invoke(this, args);
    }

    private static NOTIFYICONDATAW CreateBaseNotifyData(nint hwnd, uint iconId) => new()
    {
        cbSize = (uint)Unsafe.SizeOf<NOTIFYICONDATAW>(),
        hWnd = hwnd,
        uID = iconId,
    };

    /// <summary>
    /// Extracts a valid <c>CreateIconFromResourceEx</c> image buffer slice from raw PNG or multi-frame ICO bytes.
    /// </summary>
    internal static ReadOnlySpan<byte> ExtractIconResourceSlice(
        ReadOnlySpan<byte> data,
        int desiredSize,
        out int offset,
        out int length)
    {
        offset = 0;
        length = data.Length;

        if (data.IsEmpty)
            return ReadOnlySpan<byte>.Empty;

        if (data.Length >= PngMagic.Length && data[..PngMagic.Length].SequenceEqual(PngMagic))
            return data;

        // Parse ICO container (ICONDIR = 6 bytes, ICONDIRENTRY = 16 bytes each)
        if (data.Length >= 22
            && BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(0, 2)) == 0
            && BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(2, 2)) == 1)
        {
            var count = BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(4, 2));
            if (count > 0 && 6 + count * 16 <= data.Length)
            {
                var target = Math.Max(16, desiredSize);
                var bestOffset = -1;
                var bestLength = 0;
                var bestScore = int.MaxValue;
                var bestBpp = -1;

                for (var i = 0; i < count; i++)
                {
                    var entryPos = 6 + i * 16;
                    var w = data[entryPos] == 0 ? 256 : data[entryPos];
                    var h = data[entryPos + 1] == 0 ? 256 : data[entryPos + 1];
                    var bpp = BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(entryPos + 6, 2));
                    var bytesInRes = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(entryPos + 8, 4));
                    var imageOffset = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(entryPos + 12, 4));

                    if (bytesInRes == 0 || imageOffset > (uint)data.Length || bytesInRes > (uint)data.Length - imageOffset)
                        continue;

                    var dim = Math.Max(w, h);
                    // Prefer smallest image >= target; otherwise prefer largest image < target.
                    var score = dim >= target ? dim - target : 10_000 + (target - dim);
                    if (score < bestScore || (score == bestScore && bpp > bestBpp))
                    {
                        bestScore = score;
                        bestBpp = bpp;
                        bestOffset = (int)imageOffset;
                        bestLength = (int)bytesInRes;
                    }
                }

                if (bestOffset >= 0 && bestLength > 0)
                {
                    offset = bestOffset;
                    length = bestLength;
                    return data.Slice(bestOffset, bestLength);
                }
            }
        }

        return data;
    }

    internal static void WriteFixedTip(ref FixedWChar128 dest, string? text)
    {
        Span<char> span = MemoryMarshal.Cast<ushort, char>((Span<ushort>)dest);
        span.Clear();
        if (string.IsNullOrEmpty(text))
            return;

        var len = Math.Min(text.Length, span.Length - 1);
        text.AsSpan(0, len).CopyTo(span);
        span[len] = '\0';
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate nint WndProcDelegate(nint hWnd, uint msg, nuint wParam, nint lParam);

    // Use ushort (UTF-16 code units) rather than char so inline buffers are unconditionally blittable
    // for P/Invoke and NativeAOT regardless of StructLayout CharSet.
    [InlineArray(128)]
    internal struct FixedWChar128
    {
        private ushort _element0;
    }

    [InlineArray(256)]
    internal struct FixedWChar256
    {
        private ushort _element0;
    }

    [InlineArray(64)]
    internal struct FixedWChar64
    {
        private ushort _element0;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct WNDCLASSEXW
    {
        public uint cbSize;
        public uint style;
        public nint lpfnWndProc;
        public int cbClsExtra;
        public int cbWndExtra;
        public nint hInstance;
        public nint hIcon;
        public nint hCursor;
        public nint hbrBackground;
        public nint lpszMenuName;
        public nint lpszClassName;
        public nint hIconSm;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct NOTIFYICONDATAW
    {
        public uint cbSize;
        public nint hWnd;
        public uint uID;
        public uint uFlags;
        public uint uCallbackMessage;
        public nint hIcon;
        public FixedWChar128 szTip;
        public uint dwState;
        public uint dwStateMask;
        public FixedWChar256 szInfo;
        public uint uTimeoutOrVersion;
        public FixedWChar64 szInfoTitle;
        public uint dwInfoFlags;
        public Guid guidItem;
        public nint hBalloonIcon;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern nint GetModuleHandleW(string? lpModuleName);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern ushort RegisterClassExW(ref WNDCLASSEXW lpwcx);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern uint RegisterWindowMessageW(string lpString);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint CreateWindowExW(
        uint dwExStyle,
        string lpClassName,
        string lpWindowName,
        uint dwStyle,
        int x,
        int y,
        int nWidth,
        int nHeight,
        nint hWndParent,
        nint hMenu,
        nint hInstance,
        nint lpParam);

    [DllImport("user32.dll")]
    private static extern nint DefWindowProcW(nint hWnd, uint msg, nuint wParam, nint lParam);

    [DllImport("user32.dll")]
    private static extern int DestroyWindow(nint hWnd);

    [DllImport("user32.dll")]
    private static extern int SetForegroundWindow(nint hWnd);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern nint CreateIconFromResourceEx(
        nint presbits,
        uint dwResSize,
        int fIcon,
        uint dwVer,
        int cxDesired,
        int cyDesired,
        uint flags);

    [DllImport("user32.dll")]
    private static extern int DestroyIcon(nint hIcon);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool Shell_NotifyIconW(uint dwMessage, ref NOTIFYICONDATAW lpdata);
}
