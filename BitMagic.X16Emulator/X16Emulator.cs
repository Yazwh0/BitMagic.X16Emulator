using System.Reflection.Emit;
using System.Runtime.InteropServices;
using BitMagic.Common;

#pragma warning disable S6640 // unsafe bocks

namespace BitMagic.X16Emulator;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct EmulatorHistory
{
    public ushort PC;
    public byte OpCode;
    public byte RomBank;
    public byte RamBank;
    public byte A;
    public byte X;
    public byte Y;
    public ushort Params;
    public byte Flags;
    public byte SP;
    public ushort CpuY;
    public ushort Unused2;
    public ulong Clock;
    public ulong Unused3;
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct PsgVoice
{
    public ulong GenerationPtr;
    public uint Waveform;
    public uint Phase;
    public uint Frequency;
    public uint Volume;
    public uint LeftRight;
    public uint Width;
    public uint Value;
    public uint Noise;
    public ulong Padding1;
    public ulong Padding2;
    public ulong Padding3;
}

public enum Control : uint
{
    Run,
    Paused,
    Stop
}

public enum FrameControl : uint
{
    Run,
    Synced
}

[Flags]
public enum InterruptSource : uint
{
    None = 0,
    Vsync = 1,
    Line = 2,
    Spcol = 4,
    Aflow = 8,
    Via = 16,
    Ym = 32,
    UartRda = 64,
    UartThre = 128
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct Sprite // 64 bytes
{
    public uint Address { get; set; }  // actual address in memory
    public uint PaletteOffset { get; set; }

    public uint CollisionMask { get; set; }
    public uint Width { get; set; }
    public uint Height { get; set; }

    public uint X { get; set; }
    public uint Y { get; set; }

    public uint Mode { get; set; } // mode, height, width, vflip, hflip - used for data fetch proc lookup. Use to set DrawProc
    public uint Depth { get; set; }

    public uint Padding1 { get; set; }

    public ulong Padding2 { get; set; }
    public ulong Padding3 { get; set; }
    public ulong Padding4 { get; set; }

    public override string ToString() => $"Address: ${Address:X4} DrawProc: ${CollisionMask:X4} X: {X} Y: {Y} Height: {Height} Width: {Width} Mode: {Mode:X4} Depth: ${Depth:X2} Palette: ${PaletteOffset:X2}";
}

public class Emulator : IDisposable
{
#if DEBUG
    //[DllImport(@"..\..\..\..\X16Emulator\EmulatorCore\x64\Debug\EmulatorCore.dll")]
    [DllImport(@"C:\Documents\Source\BitMagic\BitMagic.X16Emulator\X16Emulator\EmulatorCore\x64\Debug\EmulatorCore.dll")]
#endif
#if RELEASE
    // no extension, the runtime probes the app directory for EmulatorCore.dll on Windows or EmulatorCore.so on Linux.
    [DllImport(@"EmulatorCore")]
#endif
    private static extern int fnEmulatorCode(ref CpuState state);

    public class VeraState
    {

        [Flags]
        public enum VeraBreakpointType : byte
        {
            Read = 1,
            Write = 2,
            Load = 4
        }

        private readonly Emulator _emulator;
        public VeraState(Emulator emulator)
        {
            _emulator = emulator;
        }

        public unsafe Span<byte> Vram => new Span<byte>((void*)_emulator._state.VramPtr, VramSize);
        public int Data0_Address { get => (int)_emulator._state.Data0_Address; set => _emulator._state.Data0_Address = (ulong)value; }
        public int Data1_Address { get => (int)_emulator._state.Data1_Address; set => _emulator._state.Data1_Address = (ulong)value; }
        public int Data0_Step { get => (int)_emulator._state.Data0_Step; set { _emulator._state.Data0_Step = (ulong)value; UpdateNibbleSteps(); } }
        public int Data1_Step { get => (int)_emulator._state.Data1_Step; set { _emulator._state.Data1_Step = (ulong)value; UpdateNibbleSteps(); } }
        // 4 bit mode: the nibble address (0 is the high nibble) and ADDRx_H's nibble increment (1, -1 with DECR, or 0).
        // The core keeps 2 there for DECR with an increment of 0 and no nibble increment, so ADDRx_H reads back as written
        public int Data0_Nibble { get => (int)_emulator._state.Data0_Nibble; set => _emulator._state.Data0_Nibble = (uint)value & 1; }
        public int Data1_Nibble { get => (int)_emulator._state.Data1_Nibble; set => _emulator._state.Data1_Nibble = (uint)value & 1; }
        public int Data0_NibbleIncrement { get => NibbleIncrement(_emulator._state.Data0_NibbleIncr); set { _emulator._state.Data0_NibbleIncr = Math.Sign(value); UpdateNibbleSteps(); } }
        public int Data1_NibbleIncrement { get => NibbleIncrement(_emulator._state.Data1_NibbleIncr); set { _emulator._state.Data1_NibbleIncr = Math.Sign(value); UpdateNibbleSteps(); } }

        // mirrors vera_update_nibble_step and vera_update_fx_flags in Vera.asm, the core only works these out when
        // ADDRx_H or FX_CTRL is written
        private static int NibbleIncrement(int value) => value == 2 ? 0 : value;

        internal void UpdateNibbleSteps()
        {
            ref var s = ref _emulator._state;
            s.Data0_NibbleStep = s.Fx4BitMode != 0 && s.Data0_Step == 0 ? NibbleIncrement(s.Data0_NibbleIncr) : 0;
            s.Data1_NibbleStep = s.Fx4BitMode != 0 && s.Data1_Step == 0 ? NibbleIncrement(s.Data1_NibbleIncr) : 0;
            s.FxWriteSpecial = s.FxOneByteCycling | s.FxTransparancy | s.Fx4BitMode;
            s.FxHopActive = s.Fx16BitHop != 0 && (s.Data1_Step == 4 || s.Data1_Step == 320) ? 1u : 0u;
        }
        public bool AddrSel { get => _emulator._state.AddrSel != 0; set => _emulator._state.AddrSel = (value ? (byte)1 : (byte)0); }
        public byte DcSel { get => _emulator._state.DcSel; set => _emulator._state.DcSel = value; }
        public UInt32 VideoOutput { get => _emulator._state.VideoOutput; set => _emulator._state.VideoOutput = value; }
        public UInt32 Dc_HScale { get => _emulator._state.Dc_HScale; set => _emulator._state.Dc_HScale = value; }
        public UInt32 Dc_VScale { get => _emulator._state.Dc_VScale; set => _emulator._state.Dc_VScale = value; }
        public byte Dc_Border { get => _emulator._state.Dc_Border; set => _emulator._state.Dc_Border = value; }
        public ushort Dc_HStart { get => _emulator._state.Dc_HStart; set => _emulator._state.Dc_HStart = value; }
        public ushort Dc_HStop { get => _emulator._state.Dc_HStop; set => _emulator._state.Dc_HStop = value; }
        public ushort Dc_VStart { get => _emulator._state.Dc_VStart; set => _emulator._state.Dc_VStart = value; }
        public ushort Dc_VStop { get => _emulator._state.Dc_VStop; set => _emulator._state.Dc_VStop = value; }
        public bool SpriteEnable { get => _emulator._state.Sprite_Enable != 0; set => _emulator._state.Sprite_Enable = (value ? (byte)1 : (byte)0); }
        public bool Layer0Enable { get => _emulator._state.Layer0_Enable != 0; set => _emulator._state.Layer0_Enable = (value ? (byte)1 : (byte)0); }
        public bool Layer1Enable { get => _emulator._state.Layer1_Enable != 0; set => _emulator._state.Layer1_Enable = (value ? (byte)1 : (byte)0); }

        public byte Layer0_MapHeight { get => _emulator._state.Layer0_MapHeight; set => _emulator._state.Layer0_MapHeight = value; }
        public byte Layer0_MapWidth { get => _emulator._state.Layer0_MapWidth; set => _emulator._state.Layer0_MapWidth = value; }
        public bool Layer0_BitMapMode { get => _emulator._state.Layer0_BitMapMode != 0; set => _emulator._state.Layer0_BitMapMode = (value ? (byte)1 : (byte)0); }
        public byte Layer0_ColourDepth { get => _emulator._state.Layer0_ColourDepth; set => _emulator._state.Layer0_ColourDepth = value; }
        public bool Layer0_T256C { get => _emulator._state.Layer0_T256C == 1; set => _emulator._state.Layer0_T256C = (value ? (uint)1 : (uint)0); }
        public UInt32 Layer0_MapAddress { get => _emulator._state.Layer0_MapAddress; set => _emulator._state.Layer0_MapAddress = value; }
        public UInt32 Layer0_TileAddress { get => _emulator._state.Layer0_TileAddress; set => _emulator._state.Layer0_TileAddress = value; }
        public byte Layer0_TileHeight { get => _emulator._state.Layer0_TileHeight; set => _emulator._state.Layer0_TileHeight = value; }
        public byte Layer0_TileWidth { get => _emulator._state.Layer0_TileWidth; set => _emulator._state.Layer0_TileWidth = value; }
        public ushort Layer0_HScroll { get => _emulator._state.Layer0_HScroll; set => _emulator._state.Layer0_HScroll = value; }
        public ushort Layer0_VScroll { get => _emulator._state.Layer0_VScroll; set => _emulator._state.Layer0_VScroll = value; }

        public byte Layer1_MapHeight { get => _emulator._state.Layer1_MapHeight; set => _emulator._state.Layer1_MapHeight = value; }
        public byte Layer1_MapWidth { get => _emulator._state.Layer1_MapWidth; set => _emulator._state.Layer1_MapWidth = value; }
        public bool Layer1_BitMapMode { get => _emulator._state.Layer1_BitMapMode != 0; set => _emulator._state.Layer1_BitMapMode = (value ? (byte)1 : (byte)0); }
        public byte Layer1_ColourDepth { get => _emulator._state.Layer1_ColourDepth; set => _emulator._state.Layer1_ColourDepth = value; }
        public bool Layer1_T256C { get => _emulator._state.Layer1_T256C == 1; set => _emulator._state.Layer1_T256C = (value ? (uint)1 : (uint)0); }
        public UInt32 Layer1_MapAddress { get => _emulator._state.Layer1_MapAddress; set => _emulator._state.Layer1_MapAddress = value; }
        public UInt32 Layer1_TileAddress { get => _emulator._state.Layer1_TileAddress; set => _emulator._state.Layer1_TileAddress = value; }
        public byte Layer1_TileHeight { get => _emulator._state.Layer1_TileHeight; set => _emulator._state.Layer1_TileHeight = value; }
        public byte Layer1_TileWidth { get => _emulator._state.Layer1_TileWidth; set => _emulator._state.Layer1_TileWidth = value; }
        public ushort Layer1_HScroll { get => _emulator._state.Layer1_HScroll; set => _emulator._state.Layer1_HScroll = value; }
        public ushort Layer1_VScroll { get => _emulator._state.Layer1_VScroll; set => _emulator._state.Layer1_VScroll = value; }

        public ushort Interrupt_LineNum { get => _emulator._state.Interrupt_LineNum; set => _emulator._state.Interrupt_LineNum = value; }
        public bool Interrupt_AFlow { get => (_emulator._state.Interrupt_Mask & (uint)InterruptSource.Aflow) != 0; set => SetBit(ref _emulator._state.Interrupt_Mask, (uint)InterruptSource.Aflow, value); }
        public bool Interrupt_SpCol { get => (_emulator._state.Interrupt_Mask & (uint)InterruptSource.Spcol) != 0; set => SetBit(ref _emulator._state.Interrupt_Mask, (uint)InterruptSource.Spcol, value); }
        public bool Interrupt_Line { get => (_emulator._state.Interrupt_Mask & (uint)InterruptSource.Line) != 0; set => SetBit(ref _emulator._state.Interrupt_Mask, (uint)InterruptSource.Line, value); }
        public bool Interrupt_VSync { get => (_emulator._state.Interrupt_Mask & (uint)InterruptSource.Vsync) != 0; set => SetBit(ref _emulator._state.Interrupt_Mask, (uint)InterruptSource.Vsync, value); }

        public ushort Beam_X { get => (ushort)(_emulator._state.Beam_Position % 800); }
        public ushort Beam_Y { get => (ushort)Math.Floor(_emulator._state.Beam_Position / 800.0); }
        public UInt32 Beam_Position { get => _emulator._state.Beam_Position; set => _emulator._state.Beam_Position = value; }
        public ulong Cpu_YPos { get => _emulator._state.Cpu_YPos; } // line according to the cpu loop, drives line irq and vsync
        public ulong Cpu_LineClock { get => _emulator._state.Last_CpuLineClock; } // cpu clock at the start of Cpu_YPos

        // a write of CTRL with bit 7 set reloads VERA's FPGA: for this long it's off the bus, dark and silent, then it
        // starts again as it does at power on, at the top of the frame. VERA_RESET_CYCLES in Vera.asm.
        public const ulong ResetCycles = 800_000;     // 100ms
        public bool Resetting => _emulator._state.Vera_Reset_End != 0;
        public ulong ResetEnd => _emulator._state.Vera_Reset_End; // the clock VERA comes back at, 0 when it isn't resetting

        public bool Interrupt_Line_Hit { get => (_emulator._state.Interrupt_Hit & (uint)InterruptSource.Line) != 0; set => SetBit(ref _emulator._state.Interrupt_Hit, (uint)InterruptSource.Line, value); }
        public bool Interrupt_Vsync_Hit { get => (_emulator._state.Interrupt_Hit & (uint)InterruptSource.Vsync) != 0; set => SetBit(ref _emulator._state.Interrupt_Hit, (uint)InterruptSource.Vsync, value); }
        public bool Interrupt_SpCol_Hit { get => (_emulator._state.Interrupt_Hit & (uint)InterruptSource.Spcol) != 0; set => SetBit(ref _emulator._state.Interrupt_Hit, (uint)InterruptSource.Spcol, value); }
        public UInt32 Frame_Count { get => _emulator._state.Frame_Count; }
        public UInt32 Frame_Count_Breakpoint { get => _emulator._state.Frame_Count_Breakpoint; set => _emulator._state.Frame_Count_Breakpoint = value; }
        public UInt32 Beam_Breakpoint_Index { get => _emulator._state.Beam_Breakpoint_Index; set => _emulator._state.Beam_Breakpoint_Index = value; }
        public ulong Beam_Breakpoint_Next { get => _emulator._state.Beam_Breakpoint_Next; set => _emulator._state.Beam_Breakpoint_Next = value; } // cpu clock of the next beam breakpoint

        //public ushort Layer0_Config { get => _emulator._state.Layer0_Config; }
        public ushort Layer0_Tile_HShift { get => _emulator._state.Layer0_Tile_HShift; }
        public ushort Layer0_Tile_VShift { get => _emulator._state.Layer0_Tile_VShift; }
        public ushort Layer0_Map_HShift { get => _emulator._state.Layer0_Map_HShift; }
        public ushort Layer0_Map_VShift { get => _emulator._state.Layer0_Map_VShift; }

        //public ushort Layer1_Config { get => _emulator._state.Layer1_Config; }
        public ushort Layer1_Tile_HShift { get => _emulator._state.Layer1_Tile_HShift; }
        public ushort Layer1_Tile_VShift { get => _emulator._state.Layer1_Tile_VShift; }
        public ushort Layer1_Map_HShift { get => _emulator._state.Layer1_Map_HShift; }
        public ushort Layer1_Map_VShift { get => _emulator._state.Layer1_Map_VShift; }

        public uint Sprite_Wait { get => _emulator._state.Sprite_Wait; }
        public uint Sprite_Position { get => _emulator._state.Sprite_Position; }
        public uint Sprite_Width { get => _emulator._state.Sprite_Width; }
        public uint Sprite_Render_Mode { get => _emulator._state.Sprite_Render_Mode; }
        public uint Sprite_X { get => _emulator._state.Sprite_X; }
        public uint Sprite_Y { get => _emulator._state.Sprite_Y; }
        public uint Sprite_Depth { get => _emulator._state.Sprite_Depth; }
        public uint Sprite_CollisionMask { get => _emulator._state.Sprite_CollisionMask; }

        private static void SetBit(ref uint dest, uint data, bool set)
        {
            if (set)
            {
                dest |= data;
                return;
            }

            dest &= ~data;
        }
    }

    public class VeraAudioState
    {
        private readonly Emulator _emulator;
        public VeraAudioState(Emulator emulator)
        {
            _emulator = emulator;
        }

        public uint PcmBufferRead { get => _emulator._state.PcmBufferRead; set => _emulator._state.PcmBufferRead = value; }
        public uint PcmBufferWrite { get => _emulator._state.PcmBufferWrite; set => _emulator._state.PcmBufferWrite = value; }
        public uint PcmBufferCount { get => _emulator._state.PcmBufferCount; set => _emulator._state.PcmBufferCount = value; }
        public uint PcmVolume { get => _emulator._state.PcmVolume; set => _emulator._state.PcmVolume = value; }
        public uint PcmMode { get => _emulator._state.PcmMode; set => _emulator._state.PcmMode = value; }
        public uint PcmSampleRate { get => _emulator._state.PcmSampleRate; set => _emulator._state.PcmSampleRate = value; }
        public unsafe Span<byte> PcmBuffer => new Span<byte>((void*)_emulator._state.PcmPtr, PcmSize);
        public ulong PcmPtr => _emulator._pcm_Ptr;
        public unsafe Span<PsgVoice> PsgVoices => new Span<PsgVoice>((void*)_emulator._state.PsgPtr, 16);
    }

    public class VeraFxState
    {
        private readonly Emulator _emulator;

        public VeraFxState(Emulator emulator)
        {
            _emulator = emulator;
        }

        public uint AddrMode { get => _emulator._state.FxAddrMode; set => _emulator._state.FxAddrMode = value; }
        public bool Fx4BitMode { get => _emulator._state.Fx4BitMode != 0; set { _emulator._state.Fx4BitMode = value ? 1u : 0u; _emulator.Vera.UpdateNibbleSteps(); } }
        public bool CacheWrite { get => _emulator._state.FxCacheWrite != 0; set => _emulator._state.FxCacheWrite = value ? 1u : 0u; }
        public bool Cachefill { get => _emulator._state.FxCacheFill != 0; set => _emulator._state.FxCacheFill = value ? 1u : 0u; }
        public bool TransparantWrites { get => _emulator._state.FxTransparancy != 0; set { _emulator._state.FxTransparancy = value ? 1u : 0u; _emulator.Vera.UpdateNibbleSteps(); } }
        public bool OneByteCycling { get => _emulator._state.FxOneByteCycling != 0; set { _emulator._state.FxOneByteCycling = value ? 1u : 0u; _emulator.Vera.UpdateNibbleSteps(); } }
        public bool SixteenBitHop { get => _emulator._state.Fx16BitHop != 0; set { _emulator._state.Fx16BitHop = value ? 1u : 0u; _emulator.Vera.UpdateNibbleSteps(); } }
        public int HopStart { get => (int)_emulator._state.FxHopStart; set => _emulator._state.FxHopStart = (uint)value & 3; }
        public bool TwoByteCacheIncr { get => _emulator._state.Fx2ByteCacheIncr != 0; set => _emulator._state.Fx2ByteCacheIncr = value ? 1u : 0u; }
        public uint Cache { get => _emulator._state.FxCache; set => _emulator._state.FxCache = value; }

        public byte CacheIndex
        {
            get => (byte)_emulator._state.FxCacheIndex;
            set
            {
                // byte index (2:1) and nibble index (0), the shift matches vera_fx_cache_shift
                var v = (byte)(value & 0b111);
                _emulator._state.FxCacheIndex = v;
                _emulator._state.FxCacheFillShift = (_emulator._state.Fx4BitMode != 0 ? v : (uint)(v & 0b110)) << 2;
            }
        }
        public int CacheShift { get => (int)_emulator._state.FxCacheFillShift; set => _emulator._state.FxCacheFillShift = (uint)value; }

        public bool MultiplierEnable { get => _emulator._state.FxMultiplierEnable != 0; set => _emulator._state.FxMultiplierEnable = value ? 1u : 0u; }
        //public bool Accumulate { get => _emulator._state.FxAccumulate != 0; set => _emulator._state.FxAccumulate = value ? 1u : 0u; }
        public uint Accumulator { get => _emulator._state.FxAccumulator; set => _emulator._state.FxAccumulator = value; }
        public uint AccumulateDirection { get => _emulator._state.FxAccumulateDirection; set => _emulator._state.FxAccumulateDirection = value; }

        // increments are 16.16 with x32 applied, positions are 16.16 with an 11 bit integer
        public uint IncrementX { get => _emulator._state.FxXIncrement; set => _emulator._state.FxXIncrement = value; }
        public uint PositionX { get => _emulator._state.FxXPosition; set => _emulator._state.FxXPosition = value; }
        public bool Mult32X { get => _emulator._state.FxXMult32 != 0; set => _emulator._state.FxXMult32 = value ? 1u : 0u; }
        public uint IncrementY { get => _emulator._state.FxYIncrement; set => _emulator._state.FxYIncrement = value; }
        public uint PositionY { get => _emulator._state.FxYPosition; set => _emulator._state.FxYPosition = value; }
        public bool Mult32Y { get => _emulator._state.FxYMult32 != 0; set => _emulator._state.FxYMult32 = value ? 1u : 0u; }

        // affine helper
        public uint TileBase { get => _emulator._state.FxTileBase; set => _emulator._state.FxTileBase = value; }
        public uint MapBase { get => _emulator._state.FxMapBase; set => _emulator._state.FxMapBase = value; }
        public int MapSize { get => 1 << (int)_emulator._state.FxMapShift; }
        public bool AffineClip { get => _emulator._state.FxAffineClip != 0; set => _emulator._state.FxAffineClip = value ? 1u : 0u; }

        // polygon filler
        public bool TwoBitPolygon { get => _emulator._state.Fx2BitPolygon != 0; set => _emulator._state.Fx2BitPolygon = value ? 1u : 0u; }
        public bool TwoBitPoke { get => _emulator._state.Fx2BitPoke != 0; set => _emulator._state.Fx2BitPoke = value ? 1u : 0u; }
    }

    public class ViaState
    {
        private readonly Emulator _emulator;
        public ViaState(Emulator emulator)
        {
            _emulator = emulator;
        }

        public ushort Timer1_Latch { get => _emulator._state.Via_Timer1_Latch; set => _emulator._state.Via_Timer1_Latch = value; }
        public ushort Timer1_Counter { get => _emulator._state.Via_Timer1_Counter; set => _emulator._state.Via_Timer1_Counter = value; }
        public ushort Timer2_Latch { get => _emulator._state.Via_Timer2_Latch; set => _emulator._state.Via_Timer2_Latch = value; }
        public ushort Timer2_Counter { get => _emulator._state.Via_Timer2_Counter; set => _emulator._state.Via_Timer2_Counter = value; }

        public bool Interrupt_Timer1 { get => (_emulator.Memory[0x9f0e] & 0b01000000) != 0; set => SetMemoryBit(0x9f0e, 0b01000000, value); }
        public bool Interrupt_Timer2 { get => (_emulator.Memory[0x9f0e] & 0b00100000) != 0; set => SetMemoryBit(0x9f0e, 0b00100000, value); }
        public bool Interrupt_Cb1 { get => (_emulator.Memory[0x9f0e] & 0b00010000) != 0; set => SetMemoryBit(0x9f0e, 0b00010000, value); }
        public bool Interrupt_Cb2 { get => (_emulator.Memory[0x9f0e] & 0b00001000) != 0; set => SetMemoryBit(0x9f0e, 0b00001000, value); }
        public bool Interrupt_ShiftRegister { get => (_emulator.Memory[0x9f0e] & 0b0000100) != 0; set => SetMemoryBit(0x9f0e, 0b0000100, value); }
        public bool Interrupt_Ca1 { get => (_emulator.Memory[0x9f0e] & 0b0000010) != 0; set => SetMemoryBit(0x9f0e, 0b0000010, value); }
        public bool Interrupt_Ca2 { get => (_emulator.Memory[0x9f0e] & 0b0000001) != 0; set => SetMemoryBit(0x9f0e, 0b0000001, value); }

        public bool Timer1_Continous { get => _emulator._state.Via_Timer1_Continuous != 0; set => _emulator._state.Via_Timer1_Continuous = (value ? (byte)1 : (byte)0); }
        public bool Timer1_Pb7 { get => _emulator._state.Via_Timer1_Pb7 != 0; set => _emulator._state.Via_Timer1_Pb7 = (value ? (byte)1 : (byte)0); }
        public bool Timer1_Running { get => _emulator._state.Via_Timer1_Running != 0; set => _emulator._state.Via_Timer1_Running = (value ? (byte)1 : (byte)0); }

        public bool Timer2_PulseCount { get => _emulator._state.Via_Timer2_PulseCount != 0; set => _emulator._state.Via_Timer2_PulseCount = (value ? (byte)1 : (byte)0); }
        public bool Timer2_Running { get => _emulator._state.Via_Timer2_Running != 0; set => _emulator._state.Via_Timer2_Running = (value ? (byte)1 : (byte)0); }
        public byte Register_A_OutValue { get => _emulator._state.Via_Register_A_OutValue; set => _emulator._state.Via_Register_A_OutValue = value; }
        public byte Register_A_InValue { get => _emulator._state.Via_Register_A_InValue; set => _emulator._state.Via_Register_A_InValue = value; }
        public byte Register_A_Direction { get => _emulator._state.Via_Register_A_Direction; set => _emulator._state.Via_Register_A_Direction = value; }
        public bool Interrupt { get => (_emulator._state.Interrupt_Hit & (uint)InterruptSource.Via) != 0; }

        private void SetMemoryBit(int address, byte mask, bool set)
        {
            if (set)
            {
                _emulator.Memory[address] |= mask;
                return;
            }

            _emulator.Memory[address] &= unchecked((byte)~mask);
        }
    }

    public class I2cState
    {
        private readonly Emulator _emulator;
        public I2cState(Emulator emulator)
        {
            _emulator = emulator;
        }

        public uint Position { get => _emulator._state.I2cPosition; set => _emulator._state.I2cPosition = value; }
        public uint Previous { get => _emulator._state.I2cPrevious; set => _emulator._state.I2cPrevious = value; }
        public uint ReadWrite { get => _emulator._state.I2cReadWrite; set => _emulator._state.I2cReadWrite = value; }
        public uint Transmit { get => _emulator._state.I2cTransmit; set => _emulator._state.I2cTransmit = value; }
        public uint Mode { get => _emulator._state.I2cMode; set => _emulator._state.I2cMode = value; }
        public uint Address { get => _emulator._state.I2cAddress; set => _emulator._state.I2cAddress = value; }
        public uint DataToTransmit { get => _emulator._state.I2cDataToTransmit; set => _emulator._state.I2cDataToTransmit = value; }
        public unsafe Span<byte> Buffer => new Span<byte>((void*)_emulator._i2cBuffer_ptr, I2cBufferSize);
    }

    public class SmcState
    {
        private readonly Emulator _emulator;

        public SmcState(Emulator emulator)
        {
            _emulator = emulator;
        }

        public uint Offset { get => _emulator._state.SmcOffset; set => _emulator._state.SmcOffset = value; }
        public uint Data { get => _emulator._state.SmcData; set => _emulator._state.SmcData = value; }
        public uint DataCount { get => _emulator._state.SmcDataCount; set => _emulator._state.SmcDataCount = value; }
        public uint SmcKeyboard_ReadPosition { get => _emulator._state.Keyboard_ReadPosition; set => _emulator._state.Keyboard_ReadPosition = value; }
        public uint SmcKeyboard_WritePosition { get => _emulator._state.Keyboard_WritePosition; set => _emulator._state.Keyboard_WritePosition = value; }
        public uint SmcKeyboard_ReadNoData { get => _emulator._state.Keyboard_ReadNoData; set => _emulator._state.Keyboard_ReadNoData = value; }
        public uint Led { get => _emulator._state.SmcLed; set => _emulator._state.SmcLed = value; }
    }

    public class SpiState
    {
        private readonly Emulator _emulator;

        public SpiState(Emulator emulator)
        {
            _emulator = emulator;
        }

        public uint LastRead => _emulator.State.SpiSectorRead;
        public uint Position { get => _emulator._state.SpiPosition; set => _emulator._state.SpiPosition = value; }
        public bool ChipSelect { get => _emulator._state.SpiChipSelect != 0; set => _emulator._state.SpiChipSelect = value ? 0u : 1u; }
        public bool AutoTx { get => _emulator._state.SpiAutoTx != 0; set => _emulator._state.SpiAutoTx = value ? 0u : 1u; }
        public uint ReceiveCount { get => _emulator._state.SpiReceiveCount; set => _emulator._state.SpiReceiveCount = value; }
        public uint SendCount { get => _emulator._state.SpiSendCount; set => _emulator._state.SpiSendCount = value; }
        public uint SendLength { get => _emulator._state.SpiSendLength; set => _emulator._state.SpiSendLength = value; }
        public bool Idle { get => _emulator._state.SpiIdle != 0; set => _emulator._state.SpiIdle = value ? 0u : 1u; }
        // public uint CommandNext { get => _emulator._state.SpiCommandNext; set => _emulator._state.SpiCommandNext = value; }
        public uint PreviousValue { get => _emulator._state.SpiPreviousValue; set => _emulator._state.SpiPreviousValue = value; }
        public uint PreviousCommand { get => _emulator._state.SpiPreviousCommand; set => _emulator._state.SpiPreviousCommand = value; }
    }

    // Unlike the other *State wrappers, Uart lives behind a pointer (state->uart) that is
    // null before SetupZiModem() runs and after Dispose() frees it, so every getter guards
    // against a null Uart pointer and returns a safe default rather than dereferencing it.
    public class UartState
    {
        private readonly Emulator _emulator;

        public UartState(Emulator emulator)
        {
            _emulator = emulator;
            _zimodem = new ZiModemState(emulator);
        }

        public unsafe uint ReadIndexInbound => _emulator._state.Uart == null ? 0 : _emulator._state.Uart->ReadIndexInbound;
        public unsafe uint WriteIndexInbound => _emulator._state.Uart == null ? 0 : _emulator._state.Uart->WriteIndexInbound;
        public unsafe uint ReadIndexOutbound => _emulator._state.Uart == null ? 0 : _emulator._state.Uart->ReadIndexOutbound;
        public unsafe uint WriteIndexOutbound => _emulator._state.Uart == null ? 0 : _emulator._state.Uart->WriteIndexOutbound;
        public unsafe bool EmptyInbound => _emulator._state.Uart != null && _emulator._state.Uart->EmptyInbound != 0;
        public unsafe bool EmptyOutbound => _emulator._state.Uart != null && _emulator._state.Uart->EmptyOutbound != 0;
        public unsafe uint StopBits => _emulator._state.Uart == null ? 0 : _emulator._state.Uart->StopBits;
        public unsafe uint Parity => _emulator._state.Uart == null ? 0 : _emulator._state.Uart->Parity;
        public unsafe uint CpuTicks
        {
            get => _emulator._state.Uart == null ? 0 : _emulator._state.Uart->CpuTicks;
            set { if (_emulator._state.Uart != null) _emulator._state.Uart->CpuTicks = value; }
        }
        public unsafe uint DivisorLatch => _emulator._state.Uart == null ? 0 : _emulator._state.Uart->DivisorLatch;
        public unsafe uint Divisor => _emulator._state.Uart == null ? 0 : _emulator._state.Uart->Divisor;
        public unsafe uint ReceiveByte => _emulator._state.Uart == null ? 0 : _emulator._state.Uart->ReceiveByte;
        public unsafe bool InterruptRdaEnabled => _emulator._state.Uart != null && _emulator._state.Uart->InterruptRdaEnabled != 0;
        public unsafe bool InterruptThreEnabled => _emulator._state.Uart != null && _emulator._state.Uart->InterruptThreEnabled != 0;
        public unsafe uint FifoTrigger => _emulator._state.Uart == null ? 0 : _emulator._state.Uart->FifoTrigger;
        public unsafe bool FifoEnabled
        {
            get => _emulator._state.Uart != null && _emulator._state.Uart->FifoEnabled != 0;
            set { if (_emulator._state.Uart != null) _emulator._state.Uart->FifoEnabled = value ? 1u : 0u; }
        }

        public unsafe Span<byte> BufferInbound => _emulator._state.Uart == null ? Span<byte>.Empty : new Span<byte>(_emulator._state.Uart->BufferInbound, 16);
        public unsafe Span<byte> BufferOutbound => _emulator._state.Uart == null ? Span<byte>.Empty : new Span<byte>(_emulator._state.Uart->BufferOutbound, 16);

        private readonly ZiModemState _zimodem;
        public ZiModemState ZiModem => _zimodem;
    }

    public class ZiModemState
    {
        private readonly Emulator _emulator;

        public ZiModemState(Emulator emulator)
        {
            _emulator = emulator;
        }

        private unsafe ZiModemRegisters* Ptr => _emulator._state.Uart == null ? null : _emulator._state.Uart->ZiModem;

        public unsafe bool Connected => Ptr != null && Ptr->Handle != 0;
        public unsafe ulong Handle => Ptr == null ? 0 : Ptr->Handle;
        public unsafe uint DataAvailable => Ptr == null ? 0 : Ptr->DataAvailable;
        public unsafe uint DataTx => Ptr == null ? 0 : Ptr->DataTx;
        public unsafe uint DataTxError => Ptr == null ? 0 : Ptr->DataTxError;
        public unsafe uint LineBaud => Ptr == null ? 0 : Ptr->LineBaud;
        public unsafe uint LineDataBits => Ptr == null ? 0 : Ptr->LineDataBits;
        public unsafe ModemParity LineParity => Ptr == null ? default : (ModemParity)Ptr->LineParity;
        public unsafe uint LineStopBitsX10 => Ptr == null ? 0 : Ptr->LineStopBitsX10;
        public unsafe uint DataWidth => Ptr == null ? 0 : Ptr->DataWidth;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct ZiModemRegisters
    {
        public ulong Handle;
        public ulong DataDir;

        public ulong zimodem_host_create;
        public ulong zimodem_host_set_callbacks;
        public ulong zimodem_host_start;
        public ulong zimodem_host_write_serial;
        public ulong zimodem_host_rx_available;
        public ulong zimodem_host_rx_read;
        public ulong zimodem_host_set_pin;
        public ulong zimodem_host_destroy;


        public uint DataAvailable;
        public uint DataTx;
        public uint DataTxError;

        // Line config, pushed by zimodem_on_line_config (registered as the 4th callback
        // of zimodem_host_set_callbacks) from the modem's background thread.
        public uint LineBaud;         // bits per second; 0 until the modem's setup() has run
        public uint LineDataBits;     // 5..8
        public uint LineParity;       // 0 = none, 1 = odd, 2 = even
        public uint LineStopBitsX10;  // stop bits * 10: 10, 15, or 20

        // Total bits on the wire per byte: 1 start + data bits + (parity ? 1 : 0) + stop bits.
        // Derived from the four Line* fields above by zimodem_on_line_config; 0 until setup() runs.
        // For the usual 115200 8N1 this is 10.
        public uint DataWidth;
    }

    // Mirrors the `uart` struct in EmulatorCore/Uart.asm field-for-field (order + size).
    // Any change here must be matched there (and in EmulatorCore.h) or it's silent memory corruption.
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct UartRegisters
    {
        public unsafe ZiModemRegisters* ZiModem;     // qword: pointer to the zimodem struct instance
        public ulong IoStart;               // qword: start of the io range in memory (asm: io_start)
        public unsafe CpuState* CpuState;   // qword: pointer to the main state object, for interrupt handling (asm: cpu_state)

        public uint ReadIndexInbound;
        public uint WriteIndexInbound;

        public uint ReadIndexOutbound;
        public uint WriteIndexOutbound;

        public unsafe fixed byte BufferInbound[16];
        public unsafe fixed byte BufferOutbound[16];

        public uint StopBits;
        public uint Parity;
        public uint EmptyInbound;
        public uint EmptyOutbound;

        public uint CpuTicks;               // ticks per byte: 8000000 * frame * divisor / 921600

        public uint DivisorLatch;
        public uint Divisor;
        public uint ReceiveByte;            // held so the byte can be re-presented on a divisor switch
        public uint InterruptRdaEnabled;    // IER bit 0 (asm: interrupt_rda_enabled)
        public uint InterruptThreEnabled;   // IER bit 1 (asm: interrupt_thre_enabled)
        public uint FifoTrigger;            // RX FIFO trigger level (asm: fifo_trigger), decoded from FCR bits 6-7
        public uint FifoEnabled;            // FCR bit 0 (asm: fifo_enbled -- sic, typo kept in asm)
    }

    /// <summary>Parity reported by <see cref="Emulator.GetModemLineConfig"/> (mirrors ZIMODEM_PARITY_* in zimodem_host.h).</summary>
    public enum ModemParity
    {
        None = 0,
        Odd = 1,
        Even = 2,
    }

    /// <summary>
    /// The ZiModem firmware's current serial line settings. <see cref="BaudRate"/> is 0
    /// until the modem's background setup() has run (<see cref="IsConfigured"/>).
    /// <see cref="StopBitsX10"/> is stop bits times ten: 10, 15, or 20.
    /// </summary>
    public readonly record struct ModemLineConfig(int BaudRate, int DataBits, ModemParity Parity, int StopBitsX10)
    {
        public bool IsConfigured => BaudRate != 0;
        public double StopBits => StopBitsX10 / 10.0;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct CpuState
    {
        // C wrapper
        public ulong GetTicks = 0;              // function
        public ulong Sleep = 0;                 // function
        public ulong Step_Ym = 0;               // function
        public ulong WriteRegister_Ym = 0;      // function
        public uint Ym_Timer0 = 0;
        public uint Ym_Timer1 = 0;
        public uint Ym_BusyTimer = 0;
        public uint Ym_Interrupt = 0;
        public uint Ym_Address = 0;
        public uint Ym_Data = 0;
        public int Ym_Left = 0;
        public int Ym_Right = 0;

        public uint WrapperInitialised = 0;
        public uint WrapperSpacer = 0x01020304;
        // end of C wrapper

        public ulong WrapperFlags = 0;  // used by the linux wrapper to see if these calls have had their handlers injected.

        public unsafe UartRegisters* Uart;
        public ulong ClockUart = 0;

        // arrays
        public ulong MemoryPtr = 0;
        public ulong RomPtr = 0;
        public ulong RamBankPtr = 0;
        public ulong DisplayPtr = 0;
        public ulong DisplayBufferPtr = 0;
        public ulong HistoryPtr = 0;
        public ulong I2cBufferPtr = 0;
        public ulong SmcKeyboardPtr = 0;
        public ulong SmcMousePtr = 0;
        public ulong SpiHistoryPtr = 0;
        public ulong SpiInboundBufferPtr = 0;
        public ulong SpiOutboundBufferPtr = 0;
        public ulong SdCardPtr = 0;
        public ulong VeraFlashPtr = 0;
        public ulong BreadkpointPtr = 0;
        public ulong StackInfoPtr = 0;
        public ulong StackBreakpointPtr = 0;
        public ulong RtcNvram_ptr = 0;
        public ulong PcmPtr = 0;
        public ulong AudioOutputPtr = 0;
        public ulong DebugSpriteColoursPtr = 0;
        public ulong BeamBreakpointPtr = 0;

        public ulong CurrentBankAddress = 0;

        public ulong VramPtr = 0;
        public ulong VramBreakpointPtr = 0;
        public ulong PalettePtr = 0;
        public ulong SpritePtr = 0;
        public ulong PsgPtr = 0;

        public ulong Data0_Address = 0;
        public ulong Data1_Address = 0;
        public ulong Data0_Step = 0;
        public ulong Data1_Step = 0;
        public ulong Data_Mask = 0;

        public ulong Clock_Previous = 0x00;
        public ulong Clock = 0x00;
        public ulong Clock_Pause = 0x00;
        public ulong Clock_AudioNext = 0;
        public ulong Clock_YmNext = 0;
        public ulong Last_CpuLineClock = 0x00;
        public ulong VeraClock = 0x00;
        public ulong Smc_Nmi_Release = 0x00;
        public ulong Cpu_YPos = 0x00;

        public ulong History_Pos = 0x00;
        public ulong Debug_Pos = 0x00;

        public ulong Layer0_FetchMap = 0;
        public ulong Layer0_FetchTile = 0;
        public ulong Layer0_Renderer = 0;
        public ulong Layer1_FetchMap = 0;
        public ulong Layer1_FetchTile = 0;
        public ulong Layer1_Renderer = 0;

        public ulong Sprite_Jmp = 0;

        public ulong Layer0_Cur_TileAddress = 0xffffffffffffffff;
        public ulong Layer0_Cur_TileData = 0;
        public ulong Layer1_Cur_TileAddress = 0xffffffffffffffff;
        public ulong Layer1_Cur_TileData = 0;

        public ulong SpiCommand = 0;
        public ulong SpiCsdRegister_0 = 0;
        public ulong SpiCsdRegister_1 = 0;

        public ulong JoypadLive = 0;
        public ulong Joypad = 0;
        public ulong JoypadNewMask = 0;

        public ulong BaseTicks = 0;
        public ulong SpiNextCpuRead = 0; // cpu tick when the next read can occur

        public ulong Beam_Breakpoint_Next = 0xffff_ffff_ffff_ffff;
        public ulong Render_Ahead = 0; // non zero to only render the display this many cpu ticks ahead, see RenderAhead

        public uint IgnoreBreakpoint = 0;
        public uint Beam_Breakpoint_Index = 0;

        public uint ExitCode = 0;

        public uint BreakpointOffset = 0;

        public uint Dc_HScale = 0x00010000;
        public uint Dc_VScale = 0x00010000;

        public uint Brk_Causes_stop = 0;
        public uint Control = 0;
        public uint Frame_Control = 0; // just run
        public uint Stepping = 0; // 1 to only process one step each time
        public uint Frame_Sprite_Collision = 0;

        public uint I2cPosition = 0;
        //public uint I2cScancodePosition = 0;
        public uint I2cPrevious = 0;
        public uint I2cReadWrite = 0;
        public uint I2cTransmit = 0;
        public uint I2cMode = 0;
        public uint I2cAddress = 0;
        public uint I2cDataToTransmit = 0;

        public uint SmcOffset = 0;
        public uint Keyboard_ReadPosition = 0;
        public uint Keyboard_WritePosition = 0;
        public uint Keyboard_ReadNoData = 1;
        public uint SmcData = 0;
        public uint SmcDataCount = 0;
        public uint SmcLed = 0;
        public uint Mouse_ReadPosition = 0;
        public uint Mouse_WritePosition = 0;

        public uint RtcOffset = 0;
        public uint RtcData = 0;
        public uint RtcDataCount = 0;

        // RTC time, see State.asm. Starts stopped at 2000-01-01 00:00:00 (a Saturday), as the chip does at power on.
        public ulong RtcBaseClock = 0;
        public uint RtcSeconds = 0;
        public uint RtcRunning = 0;
        public uint RtcH24 = 1;
        public uint RtcVbaten = 0;
        public uint RtcWkdayOffset = 0;

        public uint SpiPosition = 0;
        public uint SpiChipSelect = 0;
        public uint SpiAutoTx = 0;
        public uint SpiReceiveCount = 0;
        public uint SpiSendCount = 0;
        public uint SpiSendLength = 0;
        public uint SpiIdle = 0;
        public uint SpiCommandNext = 0;
        public uint SpiInitialised = 0;
        public uint SpiPreviousValue = 0;
        public uint SpiPreviousCommand = 0;
        public uint SpiWriteBlock = 0;
        public uint SpiSdCardSize = 0;
        public uint SpiSectorRead = 0;
        public uint VeraFlashJp1 = 0;
        public uint VeraFlashCommand = 0;
        public uint VeraFlashCount = 0;
        public uint VeraFlashAddress = 0;
        public uint VeraFlashWel = 0;
        public uint VeraFlashWritten = 0;
        //public uint SpiDeplyReady = 0;

        public uint JoypadCount = 0;
        public uint JoypadPrevious = 0;

        public uint StackBreakpointHit = 0;
        public uint BreakpointSource = 0;
        public uint VideoOutput = 1; // VGA

        public uint InitialStartup = 1;

        public uint AudioWrite = 0;
        public uint AudioCpuPartial = 0;

        public uint PcmBufferRead = 0;
        public uint PcmBufferWrite = 0;
        public uint PcmBufferCount = 0;
        public uint PcmSampleRate = 0;
        public uint PcmMode = 0;
        public uint PcmCount = 0;
        public uint PcmVolume = 0;

        public uint PcmValue_L = 0;
        public uint PcmValue_R = 0;

        public uint PsgNoiseSignal = 1;
        public uint PsgNoise = 0;

        public uint YmCpuPartial = 0;

        //public uint Via_Interrupt = 0;

        public uint RamBank = 0;
        public uint RomBank = 0;
        public uint MemoryRead = 0xffffffff;
        public uint MemoryReadPtr = 0xffffffff;
        public uint MemoryWrite = 0xffffffff;

        // FX
        public uint FxAddrMode = 0;

        public uint FxCache = 0;
        public uint FxCacheFill = 0;
        public uint FxCacheWrite = 0;
        public uint FxCacheIndex = 0;
        public uint Fx4BitMode = 0;
        public uint FxTransparancy = 0;
        public uint FxOneByteCycling = 0;
        public uint Fx2ByteCacheIncr = 0;
        public uint FxCacheFillShift = 0;
        public uint FxMultiplierEnable = 0;
        public uint FxAccumulator = 0;
        public uint FxAccumulateDirection = 0;
        public uint FxXIncrement = 0;
        public uint FxXPosition = 0x8000; // half a pixel, as the hardware resets to
        public uint FxYIncrement = 0;
        public uint FxYPosition = 0x8000;
        public uint FxXMult32 = 0;
        public uint FxYMult32 = 0;
        //public uint FxSpacer = 0;

        // 4 bit mode nibble addressing
        public uint Data0_Nibble = 0;
        public uint Data1_Nibble = 0;
        public int Data0_NibbleIncr = 0;
        public int Data1_NibbleIncr = 0;
        public int Data0_NibbleStep = 0;
        public int Data1_NibbleStep = 0;
        public uint FxFixed = 0; // config, see Emulator.FxFixed

        // more VERA FX, see State.asm
        public uint FxXIncrRaw = 0;
        public uint FxYIncrRaw = 0;
        public uint FxTileBase = 0;
        public uint FxMapBase = 0;
        public uint FxMapShift = 1;
        public uint FxAffineClip = 0;
        public uint Fx2BitPolygon = 0;
        public uint Fx2BitPoke = 0;
        public uint Fx16BitHop = 0;
        public uint FxHopStart = 0;
        public uint FxHopActive = 0;
        public uint FxWriteSpecial = 0;

        // End FX

        public uint VramData = 0; // used to pass data between the IO and the opcode thats reading from memory

        public uint HistoryLogMask = (0x400 * 32) - 1; // 1024 entries

        public uint Interrupt_Mask = 0;
        public uint Interrupt_Hit = 0;

        public uint DebugSprites = 0;
        public uint EnableWifi = 0; // State.asm: emable_wifi -- default off; set Emulator.EnableWifi = true before the first Emulate() to enable the UART/WiFi card

        public ushort Pc = 0;
        public ushort StackPointer = 0x1fd; // apparently

        public byte A = 0;
        public byte X = 0;
        public byte Y = 0;

        public byte Decimal = 0;
        public byte BreakFlag = 0;
        public byte Overflow = 0;
        public byte Negative = 0;
        public byte Carry = 0;
        public byte Zero = 0;
        public byte InterruptDisable = 0;

        public byte Smc_Nmi_Request = 0;
        //public byte Interrupt = 0; // used for flags
        public byte Nmi = 0;
        public byte Nmi_Previous = 0;

        public byte AddrSel = 0;
        public byte DcSel = 0;
        public byte Dc_Border = 0;

        public ushort Dc_HStart = 0;
        public ushort Dc_HStop = 640;
        public ushort Dc_VStart = 0;
        public ushort Dc_VStop = 480;

        public byte Sprite_Enable = 0;
        public byte Layer0_Enable = 0;
        public byte Layer1_Enable = 0;

        public byte Display_Carry = 0;

        // layer 0
        public uint Layer0_MapAddress = 0;
        public uint Layer0_TileAddress = 0;
        public uint Layer0_T256C = 0;
        public ushort Layer0_HScroll = 0;
        public ushort Layer0_VScroll = 0;
        public byte Layer0_MapHeight = 0;
        public byte Layer0_MapWidth = 0;
        public byte Layer0_BitMapMode = 0;
        public byte Layer0_ColourDepth = 0;
        public byte Layer0_TileHeight = 0;
        public byte Layer0_TileWidth = 0;

        public byte Cpu_Waiting = 0;
        public byte Headless = 0;

        // layer 1
        public uint Layer1_MapAddress = 0;
        public uint Layer1_TileAddress = 0;
        public uint Layer1_T256C = 0;
        public ushort Layer1_HScroll = 0;
        public ushort Layer1_VScroll = 0;
        public byte Layer1_MapHeight = 0;
        public byte Layer1_MapWidth = 0;
        public byte Layer1_BitMapMode = 0;
        public byte Layer1_ColourDepth = 0;
        public byte Layer1_TileHeight = 0;
        public byte Layer1_TileWidth = 0;

        public ushort Interrupt_LineNum = 0;
        //public byte Interrupt_AFlow = 0;
        //public byte Interrupt_SpCol = 0;
        //public byte Interrupt_Line = 0;
        //public byte Interrupt_VSync = 0;

        //public byte Interrupt_Line_Hit = 0;
        //public byte Interrupt_Vsync_Hit = 0;
        //public byte Interrupt_SpCol_Hit = 0;

        public byte Spi_Misuse_Stops = 0;     // set by the host: a command sent to the SD card mid read stops (BreakpointSourceType.Spi)
        public byte Spi_Misuse_Command = 0;   // that command's number
        public byte SpacerC = 0;

        // Rendering data
        public byte Drawing = 0;

        public uint Beam_Position = 0; // needs to be inline with the cpu clock
        public uint Frame_Count = 0;
        public uint Frame_Count_Breakpoint = 0; // zero will never hit as we check the change.
        public uint Buffer_Render_Position = 0;
        public uint Buffer_Output_Position = 0; // so there is 1 line between the render and output
        public uint Scale_x = 0;
        public uint Scale_y = 0;
        public uint Layer0_x = 0;
        public uint Layer1_x = 0;
        public uint Layer0_State = 1; // todo: change back to zero to match hardware
        public uint Layer1_State = 1; // todo: change back to zero to match hardware
        public uint Layer0_TileData = 0;
        public uint Layer1_TileData = 0;
        public uint Layer0_MapData = 0;
        public uint Layer1_MapData = 0;
        public uint Layer0_TilePos = 0;
        public uint Layer1_TilePos = 0;
        public uint Layer0_Width = 0;
        public uint Layer1_Width = 0;
        public uint Layer0_Mask = 0;
        public uint Layer1_Mask = 0;
        public uint Layer0_Wait = 0;
        public uint Layer1_Wait = 0;
        public uint Layer0_TileDone = 0;
        public uint Layer1_TileDone = 0;
        public ushort Beam_x = 0;               
        public ushort Beam_y = 0;               
        public byte DisplayDirty = 2;           // always draw the first render
        public byte RenderReady = 0;            // used to signal to GL to redaw

        public ushort Layer0_Busy = 0;

        // Sprites
        public uint Sprite_Wait = 0;            // delay until sprite rendering continues
        public uint Sprite_Position = 0xffffffff;       // which sprite we're considering
        public uint Vram_Wait = 0;              // vram delay to stall sprite data read
        public uint Sprite_Width = 0;           // count down until fully rendered
        public uint Sprite_Render_Mode = 0;
        public uint Sprite_X = 0;               // need to snap x
        public uint Sprite_Y = 0;               // need to snap y
        public uint Sprite_Depth = 0;
        public uint Sprite_CollisionMask = 0;

        // the sprite word being drawn, a pixel a dot as VERA does (State.asm)
        public ulong Sprite_Pending_Pixels = 0;
        public int Sprite_Pending_X = 0;
        public uint Sprite_Pending_Index = 0;
        public uint Sprite_Pending_Count = 0;
        public uint Sprite_Pending_Depth = 0;
        public uint Sprite_Pending_Mask = 0;
        public uint Sprite_Pending_Id = 0;
        public uint Sprite_Half = 0;
        public int Sprite_Read_X = -1;
        public uint Sprite_Swap_Read_X = 0;

        // what the layer renderers take when they start a line: the fine horizontal scroll and a bitmap's address
        public ushort Layer0_Line_Fine = 0;
        public ushort Layer1_Line_Fine = 0;
        public uint Layer0_Line_Bitmap = 0;
        public uint Layer1_Line_Bitmap = 0;

        // a sprite's attributes as VERA takes them when it finds the sprite
        public uint Sprite_Address = 0;
        public uint Sprite_Palette_Offset = 0;

        // the map entry each layer's tile fetch chose, and whether its column was odd when drawn
        public uint Layer0_MapEntry = 0;
        public uint Layer1_MapEntry = 0;
        public uint Layer0_Column_Odd = 0;
        public uint Layer1_Column_Odd = 0;

        public uint Layer0_Leftover = 0;
        public uint Layer1_Leftover = 0;
        public uint Layers_Run_On = 0;
        // the last two dots blanked while the video output is off, and what they'd have shown
        public long Video_Off_Dot_Even = -1;
        public long Video_Off_Dot_Odd = -1;
        public ulong Video_Off_Planes0 = 0;
        public ulong Video_Off_Planes1 = 0;
        public ulong Video_Off_Planes2 = 0;
        public ulong Video_Off_Planes3 = 0;
        public ulong Video_Off_Planes4 = 0;
        public ulong Video_Off_Planes5 = 0;

        // a per-dot trace of the renderers on one line (X16E --trace-line): 800 records, 0 for none
        public ulong Trace_Ptr = 0;
        public int Trace_Line = -1;

        public ushort Fx_Addr1_Pending = 0;
        public ushort Layer0_Tile_HShift = 0;
        public ushort Layer0_Tile_VShift = 0;
        public ushort Layer0_Map_HShift = 0;
        public ushort Layer0_Map_VShift = 0;

        public ushort Layer1_Busy = 0;
        public ushort Layer0_Carry = 0;
        public ushort Layer1_Carry = 0;
        public ushort Layer0_Skip = 0;
        public ushort Layer1_Skip = 0;
        public ushort Layer0_Fetch = 0;
        public ushort Layer1_Fetch = 0;
        public ushort Layer1_Tile_HShift = 0;
        public ushort Layer1_Tile_VShift = 0;
        public ushort Layer1_Map_HShift = 0;
        public ushort Layer1_Map_VShift = 0;

        public ushort Via_Timer1_Latch = 0;
        public ushort Via_Timer1_Counter = 0;
        public ushort Via_Timer2_Latch = 0;
        public ushort Via_Timer2_Counter = 0;

        public byte Via_Register_A_OutValue = 0;
        public byte Via_Register_A_InValue = 0xff; // default is all high
        public byte Via_Register_A_Direction = 0xff;
        public byte Via_Timer1_Continuous = 0;
        public byte Via_Timer1_Pb7 = 0;
        public byte Via_Timer1_Running = 0;

        public byte Via_Timer2_PulseCount = 0;
        public byte Via_Timer2_Running = 0;
        public byte Smc_Mouse_Id = 4;   // what the smc sets a wheel mouse to

        // host hook the core calls at the end of every frame, 0 for none (FrameDone). Keep it last: snapshots from
        // before it was added are this many bytes shorter and are padded on load (SavedStateFile.Read).
        public ulong FrameDone = 0;     // function

        // the clock VERA comes back at after a reset (CTRL bit 7), 0 when it isn't resetting. Snapshots from before it
        // was added are padded with zeros on load (SavedStateFile.Read), which is not resetting.
        public ulong Vera_Reset_End = 0;

        public CpuState()
        {
        }

        public unsafe void SetPointers(ulong memory, ulong rom, ulong ramBank, ulong vram,
            ulong display, ulong palette, ulong sprite, ulong displayBuffer, ulong history, ulong i2cBuffer,
            ulong smcKeyboardPtr, ulong smcMousePtr, ulong spiHistoryPtr, ulong spiInboundBufferPtr, ulong spiOutbandBufferPtr,
            ulong breakpointPtr, ulong stackInfoPtr, ulong stackBreakpointPtr, ulong rtcNvramPtr, ulong pcmPtr,
            ulong audioOutputPtr, ulong psgPtr, ulong vramBreakpoint_ptr, ulong debugSpriteColoursPtr, ulong beamBreakpointPtr)
        {
            MemoryPtr = memory;
            RomPtr = rom;
            RamBankPtr = ramBank;
            VramPtr = vram;
            DisplayPtr = display;
            PalettePtr = palette;
            SpritePtr = sprite;
            DisplayBufferPtr = displayBuffer;
            HistoryPtr = history;
            I2cBufferPtr = i2cBuffer;
            SmcKeyboardPtr = smcKeyboardPtr;
            SmcMousePtr = smcMousePtr;
            SpiHistoryPtr = spiHistoryPtr;
            SpiInboundBufferPtr = spiInboundBufferPtr;
            SpiOutboundBufferPtr = spiOutbandBufferPtr;
            BreadkpointPtr = breakpointPtr;
            StackInfoPtr = stackInfoPtr;
            StackBreakpointPtr = stackBreakpointPtr;
            RtcNvram_ptr = rtcNvramPtr;
            PcmPtr = pcmPtr;
            AudioOutputPtr = audioOutputPtr;
            PsgPtr = psgPtr;
            VramBreakpointPtr = vramBreakpoint_ptr;
            DebugSpriteColoursPtr = debugSpriteColoursPtr;
            BeamBreakpointPtr = beamBreakpointPtr;
        }
    }

    public enum EmulatorResult
    {
        ExitCondition,
        UnknownOpCode,
        DebugOpCode,
        BrkHit,
        SmcPowerOff,
        Stepping,
        Breakpoint,
        SmcReset,
        Rendered, // from RenderAhead, only the display was run
        Unsupported = -1
    }

    public enum DisplayRenderMode
    {
        Beam,           // the display as drawn up to the beam
        FinishFrame,    // and the rest of the frame drawn to vsync from VERA as it is now
        FromState       // the whole frame drawn from VERA as it is now
    }

    [Flags]
    public enum BreakpointSourceType
    {
        Breakpoint = 0x01,
        Vram = 0x02,
        Stack = 0x04,
        Vsync = 0x08,
        Beam = 0x10,
        Spi = 0x20      // a command sent to the SD card while it was reading a block, when Spi_Misuse_Stops is set
    }

    // Pinned rather than a plain field: native code (ym_wrapper) caches a raw state*
    // pointer beyond the lifetime of any single P/Invoke call, so this struct's address
    // must never move under a GC compaction. A single-element array pinned for the
    // lifetime of this object gives a stable address while `_state` keeps behaving like
    // an ordinary field everywhere it's already used (assignment, `ref` passing, etc.)
    // via this ref-returning property.
    private readonly CpuState[] _stateStorage = new CpuState[1];
    private GCHandle _stateHandle;
    private ref CpuState _state => ref _stateStorage[0];
    public CpuState State => _state;

    public bool DebugMode { get; set; } // lets users of the enumlator know the application is in debug mode.

    // Core.asm gates both uart_init and the per-tick UART service on state.emable_wifi == 1.
    // Must be set before the first Emulate() call (uart_init runs on the initial_startup
    // branch). With this off, any access to $9fe0-$9fe7 hits an uninitialised UART.
    public bool EnableWifi { get => _state.EnableWifi != 0; set => _state.EnableWifi = value ? 1u : 0u; }

    /// <summary>
    /// Make VERA behave like the official emulator, and the X16 docs, where they differ from the hardware (the VERA
    /// Verilog, R48):
    /// <list type="bullet">
    /// <item>1bpp bitmaps use the palette offset (and T256C), like the other bitmap modes. VERA ignores both.</item>
    /// <item>Line draw: ADDR0's nibble increment steps ADDR1's nibble, so steep 4bpp lines draw properly.</item>
    /// <item>Accumulating with the multiplier off adds the product, rather than loading the cache.</item>
    /// <item>Polygon DATA0 reads with one-byte cycling move the cache on a byte, ignoring two-byte mode.</item>
    /// </list>
    /// </summary>
    public bool FxFixed { get => _state.FxFixed != 0; set => _state.FxFixed = value ? 1u : 0u; }

    // The RTC keeps time from the cpu clock, see Rtc.asm. It covers 2000-2099.
    private const ulong RtcCyclesPerSecond = 8_000_000;
    private static readonly DateTime RtcEpoch = new(2000, 1, 1);

    /// <summary>
    /// Sets the RTC's date and time, eg from the host at startup. Only the emulator's clock changes. The weekday is
    /// set as the official emulator does, Monday is 1 and Sunday is 7.
    /// </summary>
    public void SetRtc(DateTime time, bool running = true)
    {
        var year = time.Year % 100;     // the chip only has 2 digits
        var inRange = new DateTime(2000 + year, time.Month, time.Day, time.Hour, time.Minute, time.Second);
        var seconds = (long)(inRange - RtcEpoch).TotalSeconds;
        var days = seconds / 86400;
        var weekday = time.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)time.DayOfWeek;

        _state.RtcSeconds = (uint)seconds;
        _state.RtcBaseClock = _state.Clock;
        _state.RtcRunning = running ? 1u : 0u;
        _state.RtcH24 = 1;
        _state.RtcVbaten = 1;
        _state.RtcWkdayOffset = (uint)(((weekday - 1 - days % 7) % 7 + 7) % 7);
    }

    /// <summary>
    /// The RTC's date and time now, worked out from the cpu clock as Rtc.asm does.
    /// </summary>
    public DateTime RtcDateTime
    {
        get
        {
            var seconds = (ulong)_state.RtcSeconds;
            if (_state.RtcRunning != 0)
                seconds += (_state.Clock - _state.RtcBaseClock) / RtcCyclesPerSecond;

            var days = seconds / 86400 % 36525;     // wraps after 2099, as the chip does
            return RtcEpoch.AddDays(days).AddSeconds(seconds % 86400);
        }
    }

    public bool RtcRunning => _state.RtcRunning != 0;

    /// <summary>
    /// Starts the RTC from a setting: "host" (or empty) for the host's local date and time, "stopped" to leave it as
    /// the chip is at power on, or a date and time.
    /// </summary>
    public void StartRtc(string? setting)
    {
        if (string.IsNullOrWhiteSpace(setting) || setting.Equals("host", StringComparison.OrdinalIgnoreCase))
        {
            SetRtc(DateTime.Now);
            return;
        }

        if (setting.Equals("stopped", StringComparison.OrdinalIgnoreCase))
            return;

        if (!DateTime.TryParse(setting, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var time))
            throw new ArgumentException($"RTC setting '{setting}' isn't \"host\", \"stopped\" or a date and time, eg \"2026-01-01T12:00:00\".");

        SetRtc(time);
    }

    public byte A { get => _state.A; set => _state.A = value; }
    public byte X { get => _state.X; set => _state.X = value; }
    public byte Y { get => _state.Y; set => _state.Y = value; }
    public ushort Pc { get => _state.Pc; set => _state.Pc = value; }
    public ushort StackPointer { get => _state.StackPointer; set => _state.StackPointer = value; }
    public ulong Clock { get => _state.Clock; set => _state.Clock = value; }
    public ulong ClockUart { get => _state.ClockUart; set => _state.ClockUart = value; }
    public bool Carry { get => _state.Carry != 0; set => _state.Carry = (byte)(value ? 0x01 : 0x00); }
    public bool Zero { get => _state.Zero != 0; set => _state.Zero = (byte)(value ? 0x01 : 0x00); }
    public bool InterruptDisable { get => _state.InterruptDisable != 0; set => _state.InterruptDisable = (byte)(value ? 0x01 : 0x00); }
    public bool Decimal { get => _state.Decimal != 0; set => _state.Decimal = (byte)(value ? 0x01 : 0x00); }
    public bool BreakFlag { get => _state.BreakFlag != 0; set => _state.BreakFlag = (byte)(value ? 0x01 : 0x00); }
    public bool Overflow { get => _state.Overflow != 0; set => _state.Overflow = (byte)(value ? 0x01 : 0x00); }
    public bool Negative { get => _state.Negative != 0; set => _state.Negative = (byte)(value ? 0x01 : 0x00); }
    public bool Interrupt { get => (_state.Interrupt_Hit & _state.Interrupt_Mask) != 0; } // set => _state.Interrupt_Hit = (byte)(value ? 0x01 : 0x00); }

    public InterruptSource InterruptHit { get => (InterruptSource)_state.Interrupt_Hit; set => _state.Interrupt_Hit = (uint)value; }
    public InterruptSource InterruptMask { get => (InterruptSource)_state.Interrupt_Mask; set => _state.Interrupt_Mask = (uint)value; }

    /// <summary>The NMI line, edge triggered: the cpu takes an NMI when this goes from false to true.</summary>
    public bool Nmi { get => _state.Nmi != 0; set => _state.Nmi = (byte)(value ? 0x01 : 0x00); }
    public bool NmiPrevious { get => _state.Nmi_Previous != 0; set => _state.Nmi_Previous = (byte)(value ? 0x01 : 0x00); }

    /// <summary>Clock the SMC lets go of the NMI line at, 0 when it isn't holding it.</summary>
    public ulong SmcNmiRelease { get => _state.Smc_Nmi_Release; set => _state.Smc_Nmi_Release = value; }

    /// <summary>
    /// Presses the NMI button. As on the board the button goes to the SMC, which holds the NMI line for 300ms. The core
    /// picks this up as it runs, so if the emulator is stopped the press happens once it runs again.
    /// </summary>
    public void PressNmiButton() => _state.Smc_Nmi_Request = 1;
    public ulong HistoryPosition => _state.History_Pos / 32;
    public uint RomBankAct { get => _state.RomBank; set => _state.RomBank = value; }
    public uint RamBankAct => Memory[0];

    public bool Headless { get => _state.Headless != 0; set => _state.Headless = (byte)(value ? 0x01 : 0x00); }

    /// <summary>
    /// Frames are only drawn if something has changed. Changes from the X16, or made while the emulator is stopped, are
    /// seen, so only call this after changing what VERA shows from outside (eg writing to Vram) while it's running.
    /// </summary>
    public void DisplayChanged() => _state.DisplayDirty = 2;

    public bool RenderReady { get => _state.RenderReady != 0; set => _state.RenderReady = (byte)(value ? 0x01 : 0x00); }

    public bool Brk_Causes_Stop { get => _state.Brk_Causes_stop != 0; set => _state.Brk_Causes_stop = (uint)(value ? 0x01 : 0x00); }

    /// <summary>
    /// Stop when a command is sent to the SD card while it's reading a block (BreakpointSourceType.Spi). The card rejects
    /// any but CMD12 and drops the read, a bug a program can't see. SpiMisuseCommand is the command, once it has.
    /// </summary>
    public bool SpiMisuseStops { get => _state.Spi_Misuse_Stops != 0; set => _state.Spi_Misuse_Stops = (byte)(value ? 0x01 : 0x00); }
    public byte SpiMisuseCommand => _state.Spi_Misuse_Command;

    public Control Control { get => (Control)_state.Control; set => _state.Control = (uint)value; }
    public FrameControl FrameControl { get => (FrameControl)_state.Frame_Control; set => _state.Frame_Control = (uint)value; }
    public bool Stepping { get => _state.Stepping != 0; set => _state.Stepping = (uint)(value ? 1 : 0); }
    public bool CpuWaiting => _state.Cpu_Waiting != 0; // executed a WAI and waiting for an interrupt, Pc is past the WAI

    public ulong Spi_CsdRegister_0 { get => _state.SpiCsdRegister_0; set => _state.SpiCsdRegister_0 = value; }
    public ulong Spi_CsdRegister_1 { get => _state.SpiCsdRegister_1; set => _state.SpiCsdRegister_1 = value; }


    public BreakpointSourceType BreakpointSource { get => (BreakpointSourceType)_state.BreakpointSource; set => _state.BreakpointSource = (uint)value; }

    public ulong Clock_AudioNext { get => _state.Clock_AudioNext; set => _state.Clock_AudioNext = value; }

    public uint AudioWrite => _state.AudioWrite;

    private readonly VeraState _vera;
    public VeraState Vera => _vera;

    private readonly ViaState _via;
    public ViaState Via => _via;

    private readonly I2cState _i2c;
    public I2cState I2c => _i2c;

    private readonly SmcState _smc;
    public SmcState Smc => _smc;

    private readonly VeraAudioState _veraAudio;
    public VeraAudioState VeraAudio => _veraAudio;

    private readonly VeraFxState _veraFx;
    public VeraFxState VeraFx => _veraFx;

    private readonly SpiState _spiState;
    public SpiState Spi => _spiState;

    private readonly UartState _uart;
    public UartState Uart => _uart;

    // zimodem_host_get_line_config export -- not part of the asm-mirrored ZiModem struct
    // (that's the core's own call surface), so it's kept here and invoked from managed
    // code only. See GetModemLineConfig.
    private nint _zimodemGetLineConfig;

    // See ZiModemHostFunctions.KeepAlive -- rooting this here ties a ZiModemHostOverride's
    // lifetime (e.g. a MockZiModemHost) to this Emulator's, so its delegates -- and the
    // native thunks Marshal.GetFunctionPointerForDelegate built for them -- can't be
    // collected out from under the raw function pointers stored in the ZiModem struct.
    private object? _ziModemHostKeepAlive;

    public uint Keyboard_ReadPosition => _state.Keyboard_ReadPosition;
    public uint Keyboard_WritePosition { get => _state.Keyboard_WritePosition; set => _state.Keyboard_WritePosition = value; }
    /// <summary>The PS/2 mouse id the SMC reports: 0 plain, 3 wheel, 4 wheel and buttons 4 and 5. 0 sends 3 byte packets, otherwise 4.</summary>
    public byte MouseId { get => _state.Smc_Mouse_Id; set => _state.Smc_Mouse_Id = value; }
    public uint Mouse_ReadPosition => _state.Mouse_ReadPosition;
    public uint Mouse_WritePosition { get => _state.Mouse_WritePosition; set => _state.Mouse_WritePosition = value; }

    public ulong JoystickData { get => _state.JoypadLive; set => _state.JoypadLive = value; }
    public ulong JoystickNewMask { get => _state.JoypadNewMask; set => _state.JoypadNewMask = value; }

    private const int _rounding = 32; // 32 byte (256bit) allignment required for AVX 256 instructions
    private const ulong _roundingMask = ~(ulong)_rounding + 1;

    private readonly ulong _memory_ptr;
    private readonly ulong _memory_ptr_rounded;
    private readonly ulong _rom_ptr;
    private readonly ulong _rom_ptr_rounded;
    private readonly ulong _ram_ptr;
    private readonly ulong _ram_ptr_rounded;
    private readonly ulong _vram_ptr;
    private readonly ulong _vramBreakpoint_ptr;
    private readonly ulong _display_ptr;
    private readonly ulong _display_buffer_ptr;
    private readonly ulong _display_buffer_ptr_rounded;
    private readonly ulong _palette_ptr;
    private ulong _history_ptr;
    private readonly ulong _sprite_ptr;
    private readonly ulong _i2cBuffer_ptr;
    private readonly ulong _smcKeyboard_ptr;
    private readonly ulong _smcMouse_ptr;
    private readonly ulong _spiHistory_ptr;
    private readonly ulong _veraFlash_ptr;
    private readonly ulong _spiInboundBufferPtr;
    private readonly ulong _spiOutboundBufferPtr;
    private readonly ulong _breakpoint_Ptr;
    private readonly ulong _breakpoint_ptr_rounded;
    private readonly ulong _stackInfo_Ptr;
    private readonly ulong _stackBreakpoint_Ptr;
    private readonly ulong _rtcNvram_Ptr;
    private readonly ulong _pcm_Ptr;
    private readonly ulong _audioOutput_ptr;
    private readonly ulong _psg_ptr;
    private readonly ulong _debug_sprite_colours_ptr;
    private readonly ulong _beam_breakpoint_ptr;

    public const int RamSize = 0x10000;
    public const int RomSize = 0x4000 * 256; // was 32, now 256 for cartridge
    public const int BankedRamSize = 0x2000 * 256;
    public const int VramSize = 0x20000;
    public const int DisplaySize = 800 * 525 * 4 * 7; // *6 for each layer + debug layer
    public const int PaletteSize = 256 * 4;
    public const int DisplayBufferSize = 2048 * 2 * 6; // Pallette index for two lines * 4 for each layers 0, 1, sprite value, sprite depth, sprite collision, sprite debug - one line being rendered, one being output, 2048 to provide enough space so scaling of $ff works
    //public const int HistorySize = 16 * 1024;
    public const int SpriteSize = 64 * 128;
    public const int I2cBufferSize = 1024;
    public const int SmcKeyboardBufferSize = 16;
    public const int SmcMouseBufferSize = 16;   // the same as the smc, Smc.asm masks with this
    public const int SpiHistoryPtrSize = 1024 * 2;
    public const int VeraFlashSize = 2 * 1024 * 1024; // a W25Q16, see VeraFlash.asm
    public const int SpiInboundBufferPtrSize = 1024; // 512 + 4;
    public const int SpiOutboundBufferPtrSize = 1024; // 512 + 4;
    public const int BreakpointSize = 0x10000 + 0x2000 * 256 + 0x4000 * 256; // base ram, rambanks, rombanks. 256 rom banks for carts.
    public const int StackInfoSize = 256 * 4;
    public const int StackBreakpointSize = 256;
    public const int DebugSpriteColourCount = 129;
    public const int DebugSpriteColoursSize = 4 * DebugSpriteColourCount;
    public const int BeamBreakpointCount = 32;
    public const int BeamBreakpointSize = 4 * BeamBreakpointCount;
    public const uint BeamBreakpointEnd = 0xffff_ffff; // sentinel for unused beam breakpoint slots
    public const ulong BeamBreakpointNone = 0xffff_ffff_ffff_ffff; // Beam_Breakpoint_Next when there is nothing left this frame
    public const int BeamWidth = 800;
    public const int BeamHeight = 525;
    public const int BeamCyclesPerLine = 256; // 256 cpu cycles * 3.125 = 800 dots
    public const int BeamVsyncLine = 480;
    public const uint BeamCyclesPerFrame = BeamCyclesPerLine * BeamHeight;
    public const int RtcNvramSize = 64;
    private const int PcmSize = 1024 * 4;
    public const int AudioOutputSize = 1024 * 1024 * 2; // 2meg for both Left and Right
    public const int PsgSize = 16 * 16 * 4;
    private static ulong RoundMemoryPtr(ulong inp) => (inp & _roundingMask) + (ulong)_rounding;

    public SdCard? SdCard { get; private set; }

    public double WindowScale { get; set; }

    // Where to open the display window. Null uses the remembered position.
    public (int X, int Y)? WindowPosition { get; set; }

    // Silences the audio at the output stage only, emulation is unaffected.
    public bool MuteAudio { get; set; }

    // Lets the window take key combinations for itself, eg Ctrl+Menu+N for NMI. Off so every key goes to the X16.
    public bool HotKeys { get; set; }

    // The same as MuteAudio, but for the debugger to change while running, eg while scrubbing through a frame. On top of MuteAudio.
    public bool DebuggerMute { get; set; }

    /// <summary>
    /// VERA's SPI flash, which holds its bitstreams. Erased (all $ff) to start with.
    /// </summary>
    public unsafe Span<byte> VeraFlash => new Span<byte>((void*)_veraFlash_ptr, VeraFlashSize);

    /// <summary>
    /// VERA's JP1 jumper. Closed sends VERA's SPI chip select to its flash rather than the SD card, as when updating
    /// VERA from the X16. Changing it ends any command the flash was part way through.
    /// </summary>
    public bool VeraFlashJp1
    {
        get => _state.VeraFlashJp1 != 0;
        set
        {
            _state.VeraFlashJp1 = value ? 1u : 0u;
            _state.VeraFlashCommand = 0;
            _state.VeraFlashCount = 0;
        }
    }

    /// <summary>
    /// True once something has erased or programmed VERA's flash.
    /// </summary>
    public bool VeraFlashWritten => _state.VeraFlashWritten != 0;

    /// <summary>
    /// Puts a file into VERA's flash, from the start. Anything past the end of the file is left erased.
    /// </summary>
    public void LoadVeraFlash(string filename)
    {
        var data = File.ReadAllBytes(filename);
        if (data.Length > VeraFlashSize)
            throw new InvalidDataException($"'{filename}' is {data.Length} bytes, more than VERA's flash holds ({VeraFlashSize}).");

        VeraFlash.Fill(0xff);
        data.CopyTo(VeraFlash);
        _state.VeraFlashWritten = 0;
    }

    private IntPtr _trace = IntPtr.Zero;
    private const int TraceRecord = 40;

    /// <summary>
    /// Records the renderers' state for every dot of a line (the last time it's drawn), for checking VERA's timing
    /// against its Verilog. A line under 0 turns it off. Needs a core built with /p:VeraTrace=true.
    /// </summary>
    public void SetTraceLine(int line)
    {
        if (line < 0)
        {
            _state.Trace_Ptr = 0;
            _state.Trace_Line = -1;
            return;
        }
        if (_trace == IntPtr.Zero)
            _trace = System.Runtime.InteropServices.Marshal.AllocHGlobal(800 * TraceRecord);
        unsafe { new Span<byte>((void*)_trace, 800 * TraceRecord).Fill(0xff); }     // so GetTrace can tell if it was written
        _state.Trace_Ptr = (ulong)_trace;
        _state.Trace_Line = line;
    }

    /// <summary>
    /// The trace from SetTraceLine as text, a dot a line: layer 0 and 1's state, x, busy and wait, VRAM's wait, and the
    /// sprites' wait and pixels still to draw. Empty if nothing was traced: the line wasn't drawn, or the core was
    /// built without the trace.
    /// </summary>
    public string GetTrace()
    {
        if (_trace == IntPtr.Zero)
            return "";
        var data = new byte[800 * TraceRecord];
        System.Runtime.InteropServices.Marshal.Copy(_trace, data, 0, data.Length);
        if (BitConverter.ToInt32(data, 0) == -1)
            return "";
        var text = new System.Text.StringBuilder("x l0_state l0_x l0_busy l0_wait l1_state l1_x l1_busy l1_wait vram_wait sprite_wait sprite_pending l0_tilebase l0_hscroll\n");
        for (var x = 0; x < 800; x++)
        {
            int Word(int i) => BitConverter.ToInt32(data, x * TraceRecord + i * 4);
            var l0 = Word(2);
            var l1 = Word(5);
            var spr = Word(7);
            text.Append($"{x} {Word(0)} {Word(1)} {(l0 >> 16) & 0xffff} {l0 & 0xffff} {Word(3)} {Word(4)} {(l1 >> 16) & 0xffff} {l1 & 0xffff} {Word(6)} {spr >> 8} {spr & 0xff} {Word(8):X} {Word(9)}\n");
        }
        return text.ToString();
    }

    /// <summary>
    /// Writes all of VERA's flash to a file.
    /// </summary>
    public void SaveVeraFlash(string filename)
    {
        var folder = Path.GetDirectoryName(Path.GetFullPath(filename));
        if (!string.IsNullOrEmpty(folder))
            Directory.CreateDirectory(folder);
        File.WriteAllBytes(filename, VeraFlash.ToArray());
    }

    public void LoadSdCard(SdCard sdCard)
    {
        SdCard = sdCard;
        sdCard.SetCsdRegister(this);
        _state.SdCardPtr = SdCard.MemoryPtr;// + 0xc00; // vdi's have a header
        _state.SpiSdCardSize = (uint)(sdCard.Size / 512L);
    }

    public EmulatorOptions Options { get; private set; }

    public unsafe Emulator(EmulatorOptions? options = null)
    {
        Options = options ?? new EmulatorOptions();

        if (Options.HistorySize == 0 || (Options.HistorySize & (Options.HistorySize - 1)) != 0)
            throw new Exception("History size must be a multiple of 2 and not zero");

        WindowScale = Options.WindowScale;
        WindowPosition = Options.WindowPosition;
        MuteAudio = Options.MuteAudio;
        HotKeys = Options.HotKeys;

        _stateHandle = GCHandle.Alloc(_stateStorage, GCHandleType.Pinned);

        _state = new CpuState();

        _state.HistoryLogMask = (uint)(Options.HistorySize * 32 - 1);

        _memory_ptr = (ulong)NativeMemory.Alloc(RamSize + _rounding);
        _memory_ptr_rounded = RoundMemoryPtr(_memory_ptr);

        _rom_ptr = (ulong)NativeMemory.Alloc(RomSize + _rounding);
        _rom_ptr_rounded = RoundMemoryPtr(_rom_ptr);

        _ram_ptr = (ulong)NativeMemory.Alloc(BankedRamSize + _rounding);
        _ram_ptr_rounded = RoundMemoryPtr(_ram_ptr);

        _display_buffer_ptr = (ulong)NativeMemory.Alloc(DisplayBufferSize + _rounding);
        _display_buffer_ptr_rounded = RoundMemoryPtr(_display_buffer_ptr);

        _display_ptr = (ulong)NativeMemory.Alloc(DisplaySize);
        _vram_ptr = (ulong)NativeMemory.Alloc(VramSize);
        _vramBreakpoint_ptr = (ulong)NativeMemory.Alloc(VramSize);
        _palette_ptr = (ulong)NativeMemory.Alloc(PaletteSize);
        _sprite_ptr = (ulong)NativeMemory.Alloc(SpriteSize);
        _history_ptr = (ulong)NativeMemory.Alloc(State.HistoryLogMask + 1);
        _i2cBuffer_ptr = (ulong)NativeMemory.Alloc(I2cBufferSize);
        _smcKeyboard_ptr = (ulong)NativeMemory.Alloc(SmcKeyboardBufferSize);
        _smcMouse_ptr = (ulong)NativeMemory.Alloc(SmcMouseBufferSize);

        _breakpoint_Ptr = (ulong)NativeMemory.Alloc(BreakpointSize * 4 + _rounding);
        _breakpoint_ptr_rounded = RoundMemoryPtr(_breakpoint_Ptr);

        _spiHistory_ptr = (ulong)NativeMemory.Alloc(SpiHistoryPtrSize);
        _veraFlash_ptr = (ulong)NativeMemory.Alloc(VeraFlashSize);
        VeraFlash.Fill(0xff); // erased
        _spiInboundBufferPtr = (ulong)NativeMemory.Alloc(SpiInboundBufferPtrSize);
        _spiOutboundBufferPtr = (ulong)NativeMemory.Alloc(SpiOutboundBufferPtrSize);
        _stackInfo_Ptr = (ulong)NativeMemory.Alloc(StackInfoSize);
        _stackBreakpoint_Ptr = (ulong)NativeMemory.Alloc(StackBreakpointSize);
        _rtcNvram_Ptr = (ulong)NativeMemory.Alloc(RtcNvramSize);

        _pcm_Ptr = (ulong)NativeMemory.Alloc(PcmSize);
        _audioOutput_ptr = (ulong)NativeMemory.Alloc(AudioOutputSize);
        _psg_ptr = (ulong)NativeMemory.Alloc(PsgSize);

        _debug_sprite_colours_ptr = (ulong)NativeMemory.Alloc(DebugSpriteColoursSize);
        _beam_breakpoint_ptr = (ulong)NativeMemory.Alloc(BeamBreakpointSize);

        _vera = new VeraState(this);
        _via = new ViaState(this);
        _i2c = new I2cState(this);
        _smc = new SmcState(this);
        _veraAudio = new VeraAudioState(this);
        _veraFx = new VeraFxState(this);
        _spiState = new SpiState(this);
        _uart = new UartState(this);

        SetPointers();

        var memory_span = new Span<byte>((void*)_memory_ptr_rounded, RamSize);
        for (var i = 0; i < RamSize; i++)
            memory_span[i] = 0;

        var ram_span = new Span<byte>((void*)_ram_ptr_rounded, BankedRamSize);
        for (var i = 0; i < BankedRamSize; i++)
            ram_span[i] = 0;

        var vram_span = new Span<byte>((void*)_vram_ptr, VramSize);
        var vrambreakpoint_span = new Span<byte>((void*)_vramBreakpoint_ptr, VramSize);
        for (var i = 0; i < VramSize; i++)
        {
            vram_span[i] = 0;
            vrambreakpoint_span[i] = 0;
        }

        var rom_span = new Span<byte>((void*)_rom_ptr_rounded, RomSize);
        for (var i = 0; i < RomSize; i++)
            rom_span[i] = 0;

        var buffer_span = new Span<byte>((void*)_display_buffer_ptr_rounded, DisplayBufferSize);
        for (var i = 0; i < DisplayBufferSize; i++)
            buffer_span[i] = 0;

        var history_span = new Span<byte>((void*)_history_ptr, (int)State.HistoryLogMask + 1);
        for (var i = 0; i < State.HistoryLogMask + 1; i++)
            history_span[i] = 0;

        var sprite_span = new Span<byte>((void*)_sprite_ptr, SpriteSize);
        for (var i = 0; i < SpriteSize; i++)
            sprite_span[i] = 0;

        var i2cBuffer_span = new Span<byte>((void*)_i2cBuffer_ptr, I2cBufferSize);
        for (var i = 0; i < I2cBufferSize; i++)
            i2cBuffer_span[i] = 0;

        var smcKeyboard_span = new Span<byte>((void*)_smcKeyboard_ptr, SmcKeyboardBufferSize);
        for (var i = 0; i < SmcKeyboardBufferSize; i++)
            smcKeyboard_span[i] = 0;

        var smsMouse_span = new Span<byte>((void*)_smcMouse_ptr, SmcMouseBufferSize);
        for (var i = 0; i < SmcMouseBufferSize; i++)
            smsMouse_span[i] = 0;

        var spiHistory_span = new Span<byte>((void*)_spiHistory_ptr, SpiHistoryPtrSize);
        for (var i = 0; i < SpiHistoryPtrSize; i++)
            spiHistory_span[i] = 0;

        var spiInboundBuffer_span = new Span<byte>((void*)_spiInboundBufferPtr, SpiInboundBufferPtrSize);
        for (var i = 0; i < SpiInboundBufferPtrSize; i++)
            spiInboundBuffer_span[i] = 0;

        var spiOutboundBuffer_span = new Span<byte>((void*)_spiOutboundBufferPtr, SpiOutboundBufferPtrSize);
        for (var i = 0; i < SpiOutboundBufferPtrSize; i++)
            spiOutboundBuffer_span[i] = 0;

        var breakpoint_span = new Span<uint>((void*)_breakpoint_Ptr, BreakpointSize);
        for (var i = 0; i < BreakpointSize; i++)
            breakpoint_span[i] = 0;

        var breakpointStack_span = new Span<byte>((void*)_stackBreakpoint_Ptr, StackBreakpointSize);
        for (var i = 0; i < StackBreakpointSize; i++)
            breakpointStack_span[i] = 0;

        var stackinfo_span = new Span<int>((void*)_stackInfo_Ptr, StackInfoSize / 4);
        for (var i = 0; i < StackInfoSize / 4; i++)
            stackinfo_span[i] = 0;

        var rtcNvram_span = new Span<byte>((void*)_rtcNvram_Ptr, RtcNvramSize);
        for (var i = 0; i < RtcNvramSize; i++)
            rtcNvram_span[i] = 0;

        var pcm_span = new Span<byte>((void*)_pcm_Ptr, PcmSize);
        for (var i = 0; i < PcmSize; i++)
            pcm_span[i] = 0;

        var audioOutput_span = new Span<short>((void*)_audioOutput_ptr, AudioOutputSize / 2);
        for (var i = 0; i < AudioOutputSize / 2; i++)
            audioOutput_span[i] = 0;

        var debugSpriteColours_span = new Span<uint>((void*)_debug_sprite_colours_ptr, DebugSpriteColourCount);
        for (var i = 0; i < DebugSpriteColourCount; i++)
            debugSpriteColours_span[i] = 0;

        var beamBreakpoint_span = new Span<uint>((void*)_beam_breakpoint_ptr, BeamBreakpointCount);
        for (var i = 0; i < BeamBreakpointCount; i++)
            beamBreakpoint_span[i] = BeamBreakpointEnd;

        // set defaults
        var sprite_act_span = new Span<Sprite>((void*)_sprite_ptr, 128);
        for (var i = 0; i < 128; i++)
        {
            sprite_act_span[i].Height = 8;
            sprite_act_span[i].Width = 8;
        }

        var psg_span = new Span<PsgVoice>((void*)_psg_ptr, 16);
        for (var i = 0; i < 16; i++)
        {
            psg_span[i].GenerationPtr = 0;
            psg_span[i].Phase = 0;
            psg_span[i].Frequency = 0;
            psg_span[i].Volume = 0;
            psg_span[i].LeftRight = 0;
            psg_span[i].Width = 0;
            psg_span[i].Waveform = 0;
            psg_span[i].Value = 0;
            psg_span[i].Noise = 0;
        }

        SmcBuffer = new SmcBuffer(this);

        SetupZiModem();
    }

    private unsafe void SetupZiModem()
    {
        // state->uart and state->uart->zimodem both start null. Allocate them in native
        // memory and chain them off state; those pointers are the only handles -- Dispose
        // reads them back to free them.
        _state.Uart = (UartRegisters*)NativeMemory.AllocZeroed((nuint)sizeof(UartRegisters));

        var zimodemPtr = (ZiModemRegisters*)NativeMemory.AllocZeroed((nuint)sizeof(ZiModemRegisters));
        _state.Uart->ZiModem = zimodemPtr;

        // data_dir doubles as the zimodem_host_config* passed to create() -- that native
        // struct is just { const char* data_dir; }, so DataDir must hold a NUL-terminated
        // string pointer that stays alive for the modem's lifetime. Freed via this same
        // DataDir field in Dispose.
        var ziModemFolder = Options.ZiModemFolder ?? ".";
        Directory.CreateDirectory(ziModemFolder);    // idempotent; zimodem_host_create bails if the dir is missing
        zimodemPtr->DataDir = (ulong)Marshal.StringToCoTaskMemUTF8(ziModemFolder);

        // Test-only escape hatch: a caller (e.g. MockZiModemHost in the test helper project)
        // can supply its own set of the nine zimodem_host_* function pointers instead of a
        // real zimodem_host.dll -- lets tests drive the UART's inbound/outbound FIFOs and
        // interrupts deterministically without a live modem/background thread.
        if (Options.ZiModemHostOverride is { } overrideFns)
        {
            zimodemPtr->zimodem_host_create = (ulong)overrideFns.Create;
            zimodemPtr->zimodem_host_set_callbacks = (ulong)overrideFns.SetCallbacks;
            zimodemPtr->zimodem_host_start = (ulong)overrideFns.Start;
            zimodemPtr->zimodem_host_write_serial = (ulong)overrideFns.WriteSerial;
            zimodemPtr->zimodem_host_rx_available = (ulong)overrideFns.RxAvailable;
            zimodemPtr->zimodem_host_rx_read = (ulong)overrideFns.RxRead;
            zimodemPtr->zimodem_host_set_pin = (ulong)overrideFns.SetPin;
            zimodemPtr->zimodem_host_destroy = (ulong)overrideFns.Destroy;
            _zimodemGetLineConfig = overrideFns.GetLineConfig;
            _ziModemHostKeepAlive = overrideFns.KeepAlive;
            return;
        }

        // A bare filename resolves via LoadLibrary's default search order on Windows, which
        // includes the application directory -- but dlopen on Linux does not search there,
        // only LD_LIBRARY_PATH / the ld.so cache / standard system dirs. Resolving to a full
        // path next to the running assembly works identically on both platforms and doesn't
        // require the caller to set LD_LIBRARY_PATH.
        var zimodemLibName = OperatingSystem.IsWindows() ? "zimodem_host.dll" : "libzimodem_host.so";
        var zimodemLib = NativeLibrary.Load(Path.Combine(AppContext.BaseDirectory, zimodemLibName));

        // The eight entry points the core calls through (zimodem.asm: `call [r13].zimodem.zimodem_host_*`)
        zimodemPtr->zimodem_host_create = Export("zimodem_host_create");
        zimodemPtr->zimodem_host_set_callbacks = Export("zimodem_host_set_callbacks");
        zimodemPtr->zimodem_host_start = Export("zimodem_host_start");
        zimodemPtr->zimodem_host_write_serial = Export("zimodem_host_write_serial");
        zimodemPtr->zimodem_host_rx_available = Export("zimodem_host_rx_available");
        zimodemPtr->zimodem_host_rx_read = Export("zimodem_host_rx_read");
        zimodemPtr->zimodem_host_set_pin = Export("zimodem_host_set_pin");
        zimodemPtr->zimodem_host_destroy = Export("zimodem_host_destroy");

        // Managed-only pull: lets host code check the modem's serial settings against the UART's.
        // The push side (zimodem_on_line_config) is registered by the core as the 4th
        // callback arg of zimodem_host_set_callbacks -- see zimodem.asm.
        _zimodemGetLineConfig = NativeLibrary.GetExport(zimodemLib, "zimodem_host_get_line_config");

        ulong Export(string name) => (ulong)NativeLibrary.GetExport(zimodemLib, name);
    }

    /// <summary>
    /// The modem's current serial line settings (baud / data bits / parity / stop bits),
    /// as last applied by the vendored ZiModem firmware -- its power-on default or a
    /// later AT / ATSxx change. Compare against the UART's divisor and framing to detect
    /// the mismatch that garbles data on real hardware. <see cref="ModemLineConfig.IsConfigured"/>
    /// is false until the modem's background setup() has run.
    /// </summary>
    public unsafe ModemLineConfig GetModemLineConfig()
    {
        if (_zimodemGetLineConfig == 0 || _state.Uart == null || _state.Uart->ZiModem == null)
            return default;

        int baud = 0, dataBits = 0, parity = 0, stopBitsX10 = 0;
        ((delegate* unmanaged<nint, int*, int*, int*, int*, void>)_zimodemGetLineConfig)(
            (nint)_state.Uart->ZiModem->Handle, &baud, &dataBits, &parity, &stopBitsX10);

        return new ModemLineConfig(baud, dataBits, (ModemParity)parity, stopBitsX10);
    }

    public unsafe void FillMemory(byte memoryFillValue)
    {
        var memory_span = new Span<byte>((void*)_memory_ptr_rounded, RamSize);
        for (var i = 2; i < RamSize; i++) // 2 as we dont change the RAM\ROM bank, as these are used on startup to set the rom bank, a slight difference to hardware.
        {
            if (i < 0x9f00 || (i >= 0xa000 && i < 0xc000)) // dont change IO area or ROM data
                memory_span[i] = memoryFillValue;
        }

        var ram_span = new Span<byte>((void*)_ram_ptr_rounded, BankedRamSize);
        for (var i = 0; i < BankedRamSize; i++)
        {
            ram_span[i] = memoryFillValue;
        }

        var vram_span = new Span<byte>((void*)_vram_ptr, VramSize);
        for (var i = 0; i < VramSize; i++)
        {
            vram_span[i] = memoryFillValue;
        }
    }

    private void SetPointers()
    {
        _state.SetPointers(_memory_ptr_rounded, _rom_ptr_rounded, _ram_ptr_rounded, _vram_ptr, _display_ptr, _palette_ptr,
            _sprite_ptr, _display_buffer_ptr_rounded, _history_ptr, _i2cBuffer_ptr, _smcKeyboard_ptr, _smcMouse_ptr, _spiHistory_ptr,
            _spiInboundBufferPtr, _spiOutboundBufferPtr, _breakpoint_ptr_rounded, _stackInfo_Ptr, _stackBreakpoint_Ptr, _rtcNvram_Ptr,
            _pcm_Ptr, _audioOutput_ptr, _psg_ptr, _vramBreakpoint_ptr, _debug_sprite_colours_ptr, _beam_breakpoint_ptr);

        // Not part of SetPointers' fixed set: SdCardPtr points at whichever SdCard instance is
        // loaded (or none), rather than at a buffer this Emulator always owns. Re-derive it from
        // the live SdCard here too, the same as every other pointer, so SetState() (used to
        // restore a deserialized CpuState) can't leave it pointing at another process's memory.
        _state.SdCardPtr = SdCard?.MemoryPtr ?? 0;
        _state.VeraFlashPtr = _veraFlash_ptr;

        // always set, so it never changes under a running core: OnFrameDone does nothing when there's no handler
        unsafe { _state.FrameDone = (ulong)(delegate* unmanaged<void>)&OnFrameDone; }
    }

    // the emulator running on this thread, for OnFrameDone, which the core calls with no arguments
    [ThreadStatic]
    private static Emulator? _running;

    /// <summary>
    /// Raised at the end of every frame, on the emulator's thread while the core is running, with the frame complete in
    /// Display and AudioWrite where the audio is up to. Handlers must be quick, as the emulator waits for them, and
    /// mustn't call back into the emulator's run control. Exceptions are kept in FrameDoneError rather than thrown, as
    /// they can't go through the native core.
    /// </summary>
    public event Action<Emulator>? FrameDone;

    public Exception? FrameDoneError { get; private set; }

    [UnmanagedCallersOnly]
    private static void OnFrameDone()
    {
        var emulator = _running;
        if (emulator == null)
            return;

        try
        {
            emulator.FrameDone?.Invoke(emulator);
        }
        catch (Exception e)
        {
            emulator.FrameDoneError = e;
        }
    }

    public ulong DisplayPtr => _display_ptr;

    public unsafe Span<byte> Memory => new Span<byte>((void*)_memory_ptr_rounded, RamSize);
    public unsafe Span<byte> RamBank => new Span<byte>((void*)_ram_ptr_rounded, BankedRamSize);
    public unsafe Span<byte> RomBank => new Span<byte>((void*)_rom_ptr_rounded, RomSize);
    public unsafe Span<PixelRgba> Display => new Span<PixelRgba>((void*)_display_ptr, DisplaySize / 4);
    public unsafe Span<byte> DisplayRaw => new Span<byte>((void*)_display_ptr, DisplaySize);
    public unsafe Span<PixelRgba> Palette => new Span<PixelRgba>((void*)_palette_ptr, PaletteSize / 4);
    public unsafe Span<Sprite> Sprites => new Span<Sprite>((void*)_sprite_ptr, 128);
    public unsafe Span<EmulatorHistory> History => new Span<EmulatorHistory>((void*)_history_ptr, ((int)State.HistoryLogMask + 1) / 32);
    public unsafe Span<byte> KeyboardBuffer => new Span<byte>((void*)_smcKeyboard_ptr, SmcKeyboardBufferSize);
    public unsafe Span<byte> MouseBuffer => new Span<byte>((void*)_smcMouse_ptr, SmcMouseBufferSize);
    public unsafe Span<uint> Breakpoints => new Span<uint>((void*)_breakpoint_ptr_rounded, BreakpointSize);
    public unsafe Span<byte> VramBreakpoints => new Span<byte>((void*)_vramBreakpoint_ptr, VramSize);
    public unsafe Span<uint> StackInfo => new Span<uint>((void*)_stackInfo_Ptr, StackInfoSize / 4);
    public unsafe Span<byte> StackBreakpoints => new Span<byte>((void*)_stackBreakpoint_Ptr, StackBreakpointSize);
    public unsafe Span<byte> RtcNvram => new Span<byte>((void*)_rtcNvram_Ptr, RtcNvramSize);
    public unsafe Span<byte> DisplayBuffer => new Span<byte>((void*)_display_buffer_ptr_rounded, DisplayBufferSize);
    public unsafe Span<byte> SpiInboundBuffer => new Span<byte>((void*)_spiInboundBufferPtr, SpiInboundBufferPtrSize);
    public unsafe Span<byte> SpiOutboundBuffer => new Span<byte>((void*)_spiOutboundBufferPtr, SpiOutboundBufferPtrSize);
    public unsafe Span<short> AudioOutputBuffer => new Span<short>((void*)_audioOutput_ptr, AudioOutputSize / 2);
    public unsafe Span<uint> DebugSpriteColours => new Span<uint>((void*)_debug_sprite_colours_ptr, DebugSpriteColourCount);
    public unsafe Span<uint> BeamBreakpoints => new Span<uint>((void*)_beam_breakpoint_ptr, BeamBreakpointCount);

    /// <summary>
    /// Cpu cycles from the start of the vsync line (480) to the first cycle the beam is at or past (x, y).
    /// Dots 797-799 fall between cycles, so they clamp to the last cycle of the line rather than spilling onto the next.
    /// </summary>
    public static uint BeamOffset(int x, int y)
    {
        if (x < 0 || x >= BeamWidth || y < 0 || y >= BeamHeight)
            throw new ArgumentOutOfRangeException(nameof(x), $"Beam position must be within {BeamWidth}x{BeamHeight}.");

        var line = (y - BeamVsyncLine + BeamHeight) % BeamHeight;
        var cycle = Math.Min((x * 8 + 24) / 25, BeamCyclesPerLine - 1); // ceil(x / 3.125)

        return (uint)(line * BeamCyclesPerLine + cycle);
    }

    /// <summary>
    /// Where the beam is now, as cpu cycles since the start of the vsync line. Worked out from the cpu clock, as the
    /// rendered Beam_Position is only brought up to date when the display is rendered.
    /// </summary>
    public uint CurrentBeamOffset => (uint)((Clock / BeamCyclesPerLine + BeamHeight - BeamVsyncLine) % BeamHeight * BeamCyclesPerLine + Clock % BeamCyclesPerLine);

    /// <summary>
    /// Loads the beam breakpoint table from cpu cycle offsets from the start of the vsync line (see BeamOffset).
    /// The table holds deltas: the first entry is from the vsync line, each after that is from the previous entry,
    /// so the asm only adds as it steps through. Unused slots are BeamBreakpointEnd. The index and next clock are set
    /// from the current clock, so an offset the beam has already reached this frame won't fire until the next frame.
    /// </summary>
    public void SetBeamBreakpoints(IEnumerable<uint> offsets)
    {
        var sorted = offsets.Distinct().Order().ToArray();

        if (sorted.Length > BeamBreakpointCount)
            throw new ArgumentException($"Maximum of {BeamBreakpointCount} beam breakpoint positions, {sorted.Length} requested.", nameof(offsets));

        if (sorted.Any(i => i >= BeamCyclesPerFrame))
            throw new ArgumentOutOfRangeException(nameof(offsets), $"Beam offsets must be less than {BeamCyclesPerFrame}.");

        var table = BeamBreakpoints;
        for (var i = 0; i < BeamBreakpointCount; i++)
            table[i] = i < sorted.Length ? sorted[i] - (i == 0 ? 0 : sorted[i - 1]) : BeamBreakpointEnd;

        SetBeamBreakpointNext();
    }

    // sets the index and next clock from the table and the current clock
    private void SetBeamBreakpointNext()
    {
        var table = BeamBreakpoints;
        var current = CurrentBeamOffset;

        var index = 0;
        uint offset = 0;
        while (index < BeamBreakpointCount && table[index] != BeamBreakpointEnd && offset + table[index] <= current)
            offset += table[index++];

        var found = index < BeamBreakpointCount && table[index] != BeamBreakpointEnd;

        // relative to the clock rather than the vsync clock, as that could be before zero at the start
        _state.Beam_Breakpoint_Index = (uint)index;
        _state.Beam_Breakpoint_Next = found ? Clock + (offset + table[index] - current) : BeamBreakpointNone;
    }

    /// <summary>
    /// The offset from the vsync line of a beam breakpoint table entry, by summing the deltas up to it.
    /// </summary>
    public uint GetBeamBreakpointOffset(int index)
    {
        var table = BeamBreakpoints;
        uint offset = 0;

        for (var i = 0; i <= index; i++)
            offset += table[i];

        return offset;
    }

    /// <summary>
    /// Cpu cycles from where the beam is now until it's next at or past (x, y), 0 if it's there now.
    /// </summary>
    public uint CyclesToBeam(int x, int y) => (BeamOffset(x, y) + BeamCyclesPerFrame - CurrentBeamOffset) % BeamCyclesPerFrame;

    /// <summary>
    /// Cpu cycles to render ahead for a render mode, see RenderAhead. FromState renders to the next vsync and then to
    /// the one after, so every visible line is drawn from the state. In the blanking lines after vsync the next vsync
    /// is already a whole visible frame away, so that's as far as it goes.
    /// </summary>
    public ulong RenderAheadCycles(DisplayRenderMode mode)
    {
        var toVsync = CyclesToBeam(0, BeamVsyncLine);
        var inBlanking = CurrentBeamOffset < (BeamHeight - BeamVsyncLine) * BeamCyclesPerLine;

        return mode switch
        {
            DisplayRenderMode.Beam => 0,
            DisplayRenderMode.FinishFrame => toVsync,
            DisplayRenderMode.FromState => inBlanking && toVsync != 0 ? toVsync : toVsync + BeamCyclesPerFrame,
            _ => throw new ArgumentOutOfRangeException(nameof(mode))
        };
    }

    private byte[]? _renderAheadDisplay;
    private byte[]? _renderAheadDisplayBuffer;

    /// <summary>
    /// Runs only the display on from the current clock by cycles, using VERA as it is now. Nothing else is clocked, the
    /// cpu doesn't run. rendered is called while the display holds the result, then the display and the state are put
    /// back so the emulator carries on as if this never happened. Only call this while the emulator isn't running.
    /// </summary>
    public unsafe void RenderAhead(ulong cycles, Action rendered)
    {
        if (cycles == 0 || Headless)
        {
            rendered();
            return;
        }

        var display = DisplayRaw;
        var displayBuffer = DisplayBuffer;

        _renderAheadDisplay ??= new byte[DisplaySize];
        _renderAheadDisplayBuffer ??= new byte[DisplayBufferSize];

        display.CopyTo(_renderAheadDisplay);
        displayBuffer.CopyTo(_renderAheadDisplayBuffer);
        var state = _state;

        try
        {
            _state.Render_Ahead = cycles;
            var result = (EmulatorResult)fnEmulatorCode(ref _state);

            if (result != EmulatorResult.Rendered)
                throw new InvalidOperationException($"Render ahead returned {result}.");

            rendered();
        }
        finally
        {
            _state = state;
            _renderAheadDisplay.CopyTo(display);
            _renderAheadDisplayBuffer.CopyTo(displayBuffer);
        }
    }

    public ulong AudioOutputPtr => _audioOutput_ptr;
    public SmcBuffer SmcBuffer { get; }
    public EmulatorResult Result { get; internal set; }

    public EmulatorResult Emulate()
    {
        //var i2c = SmcBuffer;
        //var i2c_thread = new Thread(_ => i2c.RunI2cCapture(ref _state));
        //i2c_thread.UnsafeStart();


        //var spi = new SpiBuffer();
        //var spi_thread = new Thread(_ => spi.RunSpiDisplay(ref _state));
        //spi_thread.UnsafeStart();


        DisplayChanged();   // the host can have changed anything while it was stopped

        System.Threading.Thread.CurrentThread.Priority = System.Threading.ThreadPriority.Highest;
        var previous = _running;
        _running = this;
        int r;
        try
        {
            r = fnEmulatorCode(ref _state);
        }
        finally
        {
            _running = previous;
        }
        Result = (EmulatorResult)r;
        System.Threading.Thread.CurrentThread.Priority = System.Threading.ThreadPriority.Normal;

        //spi.Stop();
        //i2c.Stop();

        return Result;
    }

    public void SetState(CpuState state)
    {
        _state = state;
        SetPointers();
    }

    // the native buffers that are part of the machine, saved by SaveState. Not the ROM, the breakpoint tables, the debug
    // sprite colours or the audio output, which belong to the host or the debugger.
    // the names are used for the files in a saved snapshot (SavedStateFile), so don't change them.
    private (string Name, ulong Ptr, int Size)[] SavedBuffers() =>
    [
        ("ram", _memory_ptr_rounded, RamSize),
        ("banked_ram", _ram_ptr_rounded, BankedRamSize),
        ("vram", _vram_ptr, VramSize),
        ("display", _display_ptr, DisplaySize),
        ("display_buffer", _display_buffer_ptr_rounded, DisplayBufferSize),
        ("palette", _palette_ptr, PaletteSize),
        ("sprites", _sprite_ptr, SpriteSize),
        ("psg", _psg_ptr, PsgSize),
        ("pcm", _pcm_Ptr, PcmSize),
        ("i2c", _i2cBuffer_ptr, I2cBufferSize),
        ("smc_keyboard", _smcKeyboard_ptr, SmcKeyboardBufferSize),
        ("smc_mouse", _smcMouse_ptr, SmcMouseBufferSize),
        ("spi_history", _spiHistory_ptr, SpiHistoryPtrSize),
        ("vera_flash", _veraFlash_ptr, VeraFlashSize),
        ("spi_inbound", _spiInboundBufferPtr, SpiInboundBufferPtrSize),
        ("spi_outbound", _spiOutboundBufferPtr, SpiOutboundBufferPtrSize),
        ("rtc_nvram", _rtcNvram_Ptr, RtcNvramSize),
        ("stack_info", _stackInfo_Ptr, StackInfoSize),
        (HistoryBufferName, _history_ptr, (int)_state.HistoryLogMask + 1)
    ];

    internal const string HistoryBufferName = "history";

    /// <summary>
    /// Copies the machine so it can be put back with RestoreState. Only call this while the emulator isn't running.
    /// </summary>
    public unsafe SavedState SaveState()
    {
        var buffers = SavedBuffers();

        return new()
        {
            State = _state,
            BufferNames = buffers.Select(i => i.Name).ToArray(),
            Buffers = buffers.Select(i => new Span<byte>((void*)i.Ptr, i.Size).ToArray()).ToArray()
        };
    }

    /// <summary>
    /// Whether a saved state, for example one loaded from a file, can be restored into this emulator. If not, error
    /// says why.
    /// </summary>
    public bool CanRestore(SavedState saved, out string? error)
    {
        var buffers = SavedBuffers();
        error = null;

        if (buffers.Length != saved.Buffers.Length)
        {
            error = $"The snapshot has {saved.Buffers.Length} memory areas, this emulator has {buffers.Length}.";
            return false;
        }

        for (var i = 0; i < buffers.Length; i++)
        {
            if (saved.BufferNames.Length == buffers.Length && saved.BufferNames[i] != buffers[i].Name)
            {
                error = $"The snapshot's memory areas don't match this emulator's ({saved.BufferNames[i]} where {buffers[i].Name} was expected).";
                return false;
            }

            if (buffers[i].Name == HistoryBufferName && saved.HistoryOmitted)
                continue; // nothing to restore, so any size of history will do

            if (buffers[i].Size != saved.Buffers[i].Length)
            {
                error = $"The snapshot's {buffers[i].Name} is {saved.Buffers[i].Length} bytes, this emulator's is {buffers[i].Size}." +
                    (buffers[i].Name == "history" ? " The instruction history is a different size, check the history setting." : "");
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// SHA-256 of the ROM, as hex. Saved with a snapshot, as one taken with another ROM won't run properly.
    /// </summary>
    public unsafe string RomHash() =>
        Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(new ReadOnlySpan<byte>((void*)_rom_ptr_rounded, RomSize)));

    /// <summary>
    /// Puts back a state from SaveState. Only call this while the emulator isn't running. What the host and the debugger
    /// own is kept: the pointers, the run control, the host timing, the audio output position, the YM2151 (its core
    /// isn't saved, so its fields stay matching it), the UART and the breakpoints. The vsync breakpoint is left as it
    /// was, the caller needs to re-arm it for the restored frame.
    /// </summary>
    public unsafe void RestoreState(SavedState saved)
    {
        var buffers = SavedBuffers();

        if (!CanRestore(saved, out var error))
            throw new ArgumentException($"Saved state doesn't match this emulator. {error}", nameof(saved));

        var current = _state;
        var state = saved.State;

        // C wrapper and YM2151
        state.GetTicks = current.GetTicks;
        state.Sleep = current.Sleep;
        state.Step_Ym = current.Step_Ym;
        state.WriteRegister_Ym = current.WriteRegister_Ym;
        state.Ym_Timer0 = current.Ym_Timer0;
        state.Ym_Timer1 = current.Ym_Timer1;
        state.Ym_BusyTimer = current.Ym_BusyTimer;
        state.Ym_Interrupt = current.Ym_Interrupt;
        state.Ym_Address = current.Ym_Address;
        state.Ym_Data = current.Ym_Data;
        state.Ym_Left = current.Ym_Left;
        state.Ym_Right = current.Ym_Right;
        state.WrapperInitialised = current.WrapperInitialised;
        state.WrapperSpacer = current.WrapperSpacer;
        state.WrapperFlags = current.WrapperFlags;
        state.Uart = current.Uart;

        // run control and setup
        state.Control = current.Control;
        state.Frame_Control = current.Frame_Control;
        state.Stepping = current.Stepping;
        state.Brk_Causes_stop = current.Brk_Causes_stop;
        state.Spi_Misuse_Stops = current.Spi_Misuse_Stops;
        state.Headless = current.Headless;
        state.EnableWifi = current.EnableWifi;
        state.FxFixed = current.FxFixed;
        state.DebugSprites = current.DebugSprites;
        state.HistoryLogMask = current.HistoryLogMask;
        state.InitialStartup = current.InitialStartup;

        // host time. Moving the clock back would otherwise leave the emulator 'behind' and it'd run flat out until it
        // caught up, so move the base on by the difference (8 cpu cycles a microsecond, base_ticks is milliseconds).
        state.Clock_Pause = current.Clock_Pause;
        state.BaseTicks = (ulong)((long)current.BaseTicks + ((long)current.Clock - (long)state.Clock) / 8000);

        // the host reads the audio output as it's written, so it carries on from where it is
        state.AudioWrite = current.AudioWrite;

        // breakpoints belong to the debugger
        state.Frame_Count_Breakpoint = current.Frame_Count_Breakpoint;
        state.BreakpointSource = 0;
        state.StackBreakpointHit = 0;

        // make sure the window is redrawn
        state.DisplayDirty = 2;
        state.RenderReady = 1;

        _state = state;
        SetPointers();

        for (var i = 0; i < buffers.Length; i++)
        {
            var target = new Span<byte>((void*)buffers[i].Ptr, buffers[i].Size);

            if (buffers[i].Name == HistoryBufferName && saved.HistoryOmitted)
                target.Clear(); // empty entries are skipped by whatever reads the history
            else
                saved.Buffers[i].CopyTo(target);
        }

        if (saved.HistoryOmitted)
            _state.History_Pos = 0;

        // the beam breakpoint table is current, so work out where the next one is from the restored clock
        SetBeamBreakpointNext();
    }

    public unsafe void Reset()
    {
        _state.InitialStartup = 1;
    }

    public unsafe void SetOptions(EmulatorOptions options)
    {
        var oldOptions = Options;

        Options = options;

        WindowScale = options.WindowScale;
        WindowPosition = options.WindowPosition;
        MuteAudio = options.MuteAudio;
        HotKeys = options.HotKeys;

        if (oldOptions.HistorySize != options.HistorySize)
        {
            if (Options.HistorySize == 0 || (Options.HistorySize & (Options.HistorySize - 1)) != 0)
                throw new Exception("History size must be a multiple of 2 and not zero");

            NativeMemory.Free((void*)_history_ptr);

            _state.HistoryLogMask = (uint)(Options.HistorySize * 32 - 1);

            _history_ptr = (ulong)NativeMemory.Alloc(State.HistoryLogMask + 1);
            _state.HistoryPtr = _history_ptr;

            var history_span = new Span<byte>((void*)_history_ptr, (int)_state.HistoryLogMask + 1);
            for (var i = 0; i < State.HistoryLogMask + 1; i++)
                history_span[i] = 0;

            _state.History_Pos = 0;
        }
    }

    public unsafe void ResetHistory()
    {
        var history_span = new Span<byte>((void*)_history_ptr, (int)_state.HistoryLogMask + 1);
        for (var i = 0; i < State.HistoryLogMask + 1; i++)
            history_span[i] = 0;

        _state.History_Pos = 0;
    }

    private bool _disposed;

    public unsafe void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    // NB: no finalizer. Dispose() frees native memory and joins the zimodem worker; doing
    // that from the GC finalizer thread races any still-running Emulate() / audio callback
    // (nothing has stopped those threads) and freed that memory out from under them --
    // e.g. on a bare Ctrl+C with no orderly shutdown. The caller MUST stop the emulator
    // threads before calling Dispose(). On process exit the OS reclaims everything anyway.
    protected virtual unsafe void Dispose(bool disposing)
    {
        if (_disposed)
            return;
        _disposed = true;

        // ZiModem: SetupZiModem allocated state->uart and state->uart->zimodem and
        // marshalled the data_dir string into zimodem->DataDir. If zimodem_init started the
        // background thread, destroy() joins it first -- otherwise the next on_serial_out
        // callback writes into freed memory -- then free the string, the zimodem struct and
        // the uart struct. The zimodem_host library is left loaded for the process.
        if (_state.Uart != null)
        {
            var zimodemPtr = _state.Uart->ZiModem;
            if (zimodemPtr != null)
            {
                if (zimodemPtr->Handle != 0 && zimodemPtr->zimodem_host_destroy != 0)
                    ((delegate* unmanaged<nint, void>)zimodemPtr->zimodem_host_destroy)((nint)zimodemPtr->Handle);

                Marshal.FreeCoTaskMem((nint)zimodemPtr->DataDir);
                NativeMemory.Free(zimodemPtr);
            }

            NativeMemory.Free(_state.Uart);
            _state.Uart = null;
        }

        NativeMemory.Free((void*)_memory_ptr);
        NativeMemory.Free((void*)_rom_ptr);
        NativeMemory.Free((void*)_ram_ptr);
        NativeMemory.Free((void*)_display_ptr);
        NativeMemory.Free((void*)_vram_ptr);
        NativeMemory.Free((void*)_vramBreakpoint_ptr);
        NativeMemory.Free((void*)_palette_ptr);
        NativeMemory.Free((void*)_sprite_ptr);
        NativeMemory.Free((void*)_display_buffer_ptr);
        NativeMemory.Free((void*)_history_ptr);
        NativeMemory.Free((void*)_i2cBuffer_ptr);
        NativeMemory.Free((void*)_smcMouse_ptr);
        NativeMemory.Free((void*)_smcKeyboard_ptr);
        NativeMemory.Free((void*)_spiHistory_ptr);
        NativeMemory.Free((void*)_veraFlash_ptr);
        NativeMemory.Free((void*)_spiInboundBufferPtr);
        NativeMemory.Free((void*)_spiOutboundBufferPtr);
        NativeMemory.Free((void*)_breakpoint_Ptr);
        NativeMemory.Free((void*)_stackInfo_Ptr);
        NativeMemory.Free((void*)_stackBreakpoint_Ptr);
        NativeMemory.Free((void*)_rtcNvram_Ptr);
        NativeMemory.Free((void*)_pcm_Ptr);
        NativeMemory.Free((void*)_audioOutput_ptr);
        NativeMemory.Free((void*)_psg_ptr);
        NativeMemory.Free((void*)_debug_sprite_colours_ptr);
        NativeMemory.Free((void*)_beam_breakpoint_ptr);

        if (_stateHandle.IsAllocated)
            _stateHandle.Free();
    }
}

public class EmulatorOptions
{
    public int HistorySize { get; set; } = 0x80000;
    public double WindowScale { get; set; } = 1;
    public (int X, int Y)? WindowPosition { get; set; } = null;
    public bool MuteAudio { get; set; } = false;
    public bool HotKeys { get; set; } = false;
    public string ZiModemFolder { get; set; } = Path.Combine(Path.GetTempPath(), "ZiModem");

    /// <summary>
    /// When set, SetupZiModem() wires these function pointers into the ZiModem struct
    /// instead of loading zimodem_host.dll -- see MockZiModemHost in the test helper
    /// project for a pure-managed implementation.
    /// </summary>
    public ZiModemHostFunctions? ZiModemHostOverride { get; set; }
}

/// <summary>
/// The nine zimodem_host_* C ABI entry points (see External/BitMagic.ZiModem/native/wrapper/include/zimodem_host.h)
/// as raw native-callable function pointers, for <see cref="EmulatorOptions.ZiModemHostOverride"/>.
/// </summary>
public class ZiModemHostFunctions
{
    public nint Create { get; set; }
    public nint SetCallbacks { get; set; }
    public nint Start { get; set; }
    public nint WriteSerial { get; set; }
    public nint RxAvailable { get; set; }
    public nint RxRead { get; set; }
    public nint SetPin { get; set; }
    public nint Destroy { get; set; }
    public nint GetLineConfig { get; set; }

    /// <summary>
    /// Optional: whatever produced these function pointers (e.g. a MockZiModemHost),
    /// if it needs to stay alive for as long as the Emulator might call through them.
    /// Marshal.GetFunctionPointerForDelegate does not root the delegate it was built
    /// from -- without this, the delegate (and the native thunk backing these pointers)
    /// is eligible for GC the moment nothing else references it, even while the Emulator
    /// still holds the raw pointer value. SetupZiModem() stores this on the Emulator
    /// itself so it lives exactly as long as the Emulator does.
    /// </summary>
    public object? KeepAlive { get; set; }
}