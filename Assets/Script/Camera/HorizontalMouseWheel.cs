#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
using System;
using System.Runtime.InteropServices;
#endif

internal static class HorizontalMouseWheel
{
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
    private const int GetMessageHook = 3;
    private const int MessageRemoved = 1;
    private const uint MouseHorizontalWheel = 0x020E;
    private const float WheelDeltaPerNotch = 120f;

    private static readonly HookProc hookProc = OnGetMessage;
    private static IntPtr hook;
    private static int wheelDelta;

    private delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct MessageHeader
    {
        public IntPtr window;
        public uint message;
        public IntPtr wParam;
    }

    [DllImport("user32.dll", EntryPoint = "SetWindowsHookExW")]
    private static extern IntPtr SetWindowsHookEx(int hookType, HookProc callback, IntPtr module, uint threadId);

    [DllImport("user32.dll")]
    private static extern bool UnhookWindowsHookEx(IntPtr hook);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [AOT.MonoPInvokeCallback(typeof(HookProc))]
    private static IntPtr OnGetMessage(int code, IntPtr wParam, IntPtr lParam)
    {
        // Count each queued message only when the Unity window thread removes it.
        if (code == 0 && wParam.ToInt64() == MessageRemoved)
        {
            MessageHeader message = Marshal.PtrToStructure<MessageHeader>(lParam);
            if (message.message == MouseHorizontalWheel)
                wheelDelta += unchecked((short)(message.wParam.ToInt64() >> 16));
        }
        return CallNextHookEx(IntPtr.Zero, code, wParam, lParam);
    }
#endif

    public static void Enable()
    {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        if (hook == IntPtr.Zero)
            hook = SetWindowsHookEx(GetMessageHook, hookProc, IntPtr.Zero, GetCurrentThreadId());
#endif
    }

    public static void Disable()
    {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        if (hook != IntPtr.Zero && UnhookWindowsHookEx(hook)) hook = IntPtr.Zero;
        wheelDelta = 0;
#endif
    }

    public static float ReadNotches()
    {
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        float notches = wheelDelta / WheelDeltaPerNotch;
        wheelDelta = 0;
        return notches;
#else
        return 0f;
#endif
    }
}
