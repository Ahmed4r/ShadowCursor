using System.Runtime.InteropServices;
using System.ComponentModel;

namespace ShadowCursor.Infrastructure.Windows;

public static class MouseActionService
{
    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput
    {
        public int X, Y;
        public uint Data, Flags, Time;
        public UIntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Input
    {
        public uint Type;
        public MouseInput Mouse;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, Input[] inputs, int size);

    public static bool Preview(int x, int y) => SetCursorPos(x, y);

    public static void Click(int x, int y)
    {
        if (!SetCursorPos(x, y)) throw new Win32Exception(Marshal.GetLastWin32Error());
        Input[] inputs = [new() { Mouse = new() { Flags = 0x0002 } }, new() { Mouse = new() { Flags = 0x0004 } }];
        var sent = SendInput(2, inputs, Marshal.SizeOf<Input>());
        if (sent != 2)
        {
            if (sent == 1) SendInput(1, [inputs[1]], Marshal.SizeOf<Input>());
            throw new InvalidOperationException("Windows did not accept the complete click.");
        }
    }
}
