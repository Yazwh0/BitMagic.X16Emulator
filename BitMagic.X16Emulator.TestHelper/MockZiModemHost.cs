using System.Runtime.InteropServices;

namespace BitMagic.X16Emulator.TestHelper;

/// <summary>
/// A pure-managed stand-in for zimodem_host.dll's C ABI (see
/// External/BitMagic.ZiModem/native/wrapper/include/zimodem_host.h), for tests that need
/// deterministic control over the emulated UART's "modem side" without a real ZiModem
/// firmware instance, background thread, or AT-command round-trip.
///
/// Only rx_available/rx_read (modem -> host) and write_serial (host -> modem) have real
/// behaviour -- those are the only three functions Uart.asm/zimodem.asm actually call.
/// create/set_pin/destroy/get_line_config are no-op stubs; nothing in the UART FIFO/
/// interrupt logic depends on them. set_callbacks does capture the on_serial_out callback
/// (and its user_context), because it's the only way to set zimodem.data_available -- the
/// flag uart_tick's own gate checks before it will even attempt to drain the inbound
/// queue. EnqueueInbound fires that callback synchronously, mirroring what the real HAL's
/// write() does on the modem's background thread.
/// </summary>
public sealed class MockZiModemHost
{
    private const nint Handle = 1;

    private readonly Queue<byte> _inbound = new();
    private readonly List<byte> _sentBytes = new();

    private nint _onSerialOut;
    private nint _serialOutUserContext;

    // the function pointers don't keep what's behind them alive
    private readonly List<object> _keepAlive = new();

    public MockZiModemHost()
    {
        Exports = new ZiModemHostFunctions
        {
            Create = Export((_, _, _, _, _, _) => Handle),
            SetCallbacks = Export((_, onSerialOut, _, _, _, userContext) =>
            {
                _onSerialOut = onSerialOut;
                _serialOutUserContext = userContext;

                // Callbacks are only wired up once the emulated CPU actually reaches
                // zimodem_init, which happens well after a test's EnqueueInbound() call --
                // if bytes are already queued at that point, the "go drain it" wake-up they
                // would have fired never had anywhere to go. Fire it retroactively now.
                if (_inbound.Count > 0)
                    FireSerialOut();

                return 0;
            }),
            Start = Export((_, _, _, _, _, _) => 0),
            WriteSerial = Export((_, data, length, _, _, _) =>
            {
                for (var i = 0; i < (int)length; i++)
                    _sentBytes.Add(Marshal.ReadByte(data, i));

                return 0;
            }),
            RxAvailable = Export((_, _, _, _, _, _) => _inbound.Count > 0 ? 1 : 0),
            RxRead = Export((_, _, _, _, _, _) => _inbound.Count > 0 ? _inbound.Dequeue() : -1),
            SetPin = Export((_, _, _, _, _, _) => 0),
            Destroy = Export((_, _, _, _, _, _) => 0),
            GetLineConfig = Export((_, outBaud, outDataBits, outParity, outStopBitsX10, _) =>
            {
                foreach (var value in new[] { outBaud, outDataBits, outParity, outStopBitsX10 })
                    if (value != 0)
                        Marshal.WriteInt32(value, 0);

                return 0;
            }),
            KeepAlive = this,
        };
    }

    private nint Export(WindowsCall.Function function)
    {
        var pointer = WindowsCall.GetPointer(function, out var keepAlive);
        _keepAlive.Add(keepAlive);
        return pointer;
    }

    /// <summary>Pass as <see cref="EmulatorOptions.ZiModemHostOverride"/>.</summary>
    public ZiModemHostFunctions Exports { get; }

    /// <summary>
    /// Queues a byte as if it just arrived from the modem, and -- matching the real HAL's
    /// write() -- fires the on_serial_out callback so uart_tick's data_available gate lets
    /// the next tick actually drain it.
    /// </summary>
    public void EnqueueInbound(byte value)
    {
        _inbound.Enqueue(value);
        FireSerialOut();
    }

    public void EnqueueInbound(IEnumerable<byte> values)
    {
        foreach (var value in values)
            _inbound.Enqueue(value);
        FireSerialOut();
    }

    /// <summary>Bytes the emulator has sent to the modem (the outbound FIFO's drained contents), in order.</summary>
    public IReadOnlyList<byte> SentBytes => _sentBytes;

    private void FireSerialOut()
    {
        if (_onSerialOut == 0)
            return;

        WindowsCall.Call(_onSerialOut, _serialOutUserContext);
    }
}
