using System.Runtime.InteropServices;

namespace BitMagic.X16Emulator;

/// <summary>
/// The core, and the ZiModem library it uses, call each other with the Windows x64 calling convention on Linux too. .NET
/// can't be asked for that on Linux, but it doesn't need to be: both conventions put the arguments in fixed places, so
/// giving them in this order lines them up.
/// <code>
///            1        2        3    4    5    6    7 on
/// Windows    rcx      rdx      r8   r9   the stack, after 32 bytes of shadow space
/// Linux      rdi      rsi      rdx  rcx  r8   r9   the stack
/// </code>
/// So on Linux, Windows' 1 to 4 are arguments 4, 3, 5 and 6, the shadow space is 7 to 10, and 5 and 6 are 11 and 12.
/// </summary>
public static unsafe class WindowsCall
{
    /// <summary>
    /// A function the core can call, eg for <see cref="ZiModemHostFunctions"/>. It's always given six arguments, and the
    /// ones the caller didn't pass are rubbish. An int argument has to be cast to one, as the rest of it can be rubbish too.
    /// </summary>
    public delegate nint Function(nint a1, nint a2, nint a3, nint a4, nint a5, nint a6);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate nint LinuxFunction(nint unused1, nint unused2, nint a2, nint a1, nint a3, nint a4, nint shadow1, nint shadow2, nint shadow3, nint shadow4, nint a5, nint a6);

    /// <summary>
    /// A pointer the core can call the function with. Keep <paramref name="keepAlive"/> for as long as it might be.
    /// </summary>
    public static nint GetPointer(Function function, out object keepAlive)
    {
        if (OperatingSystem.IsWindows())
        {
            keepAlive = function;
            return Marshal.GetFunctionPointerForDelegate(function);
        }

        LinuxFunction linux = (_, _, a2, a1, a3, a4, _, _, _, _, a5, a6) => function(a1, a2, a3, a4, a5, a6);
        keepAlive = linux;
        return Marshal.GetFunctionPointerForDelegate(linux);
    }

    /// <summary>
    /// Calls one of the core's or the ZiModem library's functions.
    /// </summary>
    public static void Call(nint function, nint a1, nint a2 = 0, nint a3 = 0, nint a4 = 0, nint a5 = 0)
    {
        if (OperatingSystem.IsWindows())
            ((delegate* unmanaged<nint, nint, nint, nint, nint, void>)function)(a1, a2, a3, a4, a5);
        else
            ((delegate* unmanaged<nint, nint, nint, nint, nint, nint, nint, nint, nint, nint, nint, void>)function)(0, 0, a2, a1, a3, a4, 0, 0, 0, 0, a5);
    }
}
