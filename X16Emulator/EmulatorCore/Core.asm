;    Copyright (C) 2022 BJ

;    This program is free software: you can redistribute it and/or modify
;    it under the terms of the GNU General Public License as published by
;    the Free Software Foundation, either version 3 of the License, or
;    (at your option) any later version.

;    This program is distributed in the hope that it will be useful,
;    but WITHOUT ANY WARRANTY; without even the implied warranty of
;    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
;    GNU General Public License for more details.

;    You should have received a copy of the GNU General Public License
;    along with this program.  If not, see https://www.gnu.org/licenses/.

;includelib      msvcrtd

.CODE

include State.asm
Include Io.asm
include Vera.asm
include Via.asm
include Banking.asm
include I2c.asm
include Smc.asm
include Spi.asm
include VeraFlash.asm
include Rtc.asm
include Joypad.asm
include Ym.asm
include Uart.asm
include Cpu.asm

EXIT_NOTSUPPORTED equ -1
EXIT_NORMAL equ 0
EXIT_UNKNOWNOPCODE equ 1
EXIT_DEBUGOPCODE equ 2
EXIT_BRKHIT equ 3
EXIT_SMC_POWEROFF equ 4
EXIT_STEPPING equ 5
EXIT_BREAKPOINT equ 6
EXIT_SMC_RESET equ 7
EXIT_RENDERED equ 8

readonly_memory equ 0c000h - 1		; stop all writes above this location

BREAKPOINT_MASK     equ 000001011b          ; breakpoint, debugger breakpoint and exception
NOSTOP_MASK         equ      0100b          ; locations where we dont want the debugger to stop
EXCEPTION           equ     01000b
MEMORY_WRITTEN      equ    010000b          ; used by the debugger to see where write activity has occured, can be cleared on demand.
MEMORY_PROTECTION   equ   0100000b          ; used to indicate where memory has been written to in the life time of the session.
MEMORY_WRITE_VALUE  equ   0110000b          ; write this everytime
MEMORY_EXECUTION    equ  01000000b          ; execution points
MEMORY_READ         equ 010000000b          ; read this session

; The next two bytes are the debugger's. The last is for CPUs with settings that change what the code does, eg the 65816's
; register sizes, and is about the instruction that starts there. See CodeSettings in C#.
MEMORY_SETTINGS     equ 3                   ; where it is
SETTINGS_NEEDS      equ  00000011b          ; the settings that have to be right. Set by the debugger, as the next two are
SETTINGS_VALUES     equ  00001100b          ; what they should be
SETTINGS_KERNAL     equ  00010000b          ; it's the kernal's, which needs more than its settings to be right
SETTINGS_RAN        equ  00100000b          ; it's been run, with the settings in the top two bits the last time
SETTINGS_RAN_SHIFT  equ  6

INTERRUPT_VSYNC      equ 000000001b
INTERRUPT_LINE       equ 000000010b
INTERRUPT_SPCOL      equ 000000100b
INTERRUPT_AFLOW      equ 000001000b
INTERRUPT_VIA        equ 000010000b
INTERRUPT_YM         equ 000100000b
INTERRUPT_UART_RDA   equ 001000000b
INTERRUPT_UART_THRE  equ 010000000b

; An instruction in the history: EmulatorHistory in C#. The CPU fills in the instruction, the registers and the flags
cpu_history struct 

    pc          word ?
    opcode      byte ?
    rombank     byte ?
    rambank     byte ?
    reg_a       byte ?
    reg_x       byte ?
    reg_y       byte ?
    params      word ?
    flags       byte ?
    reg_sp      byte ?
    cpu_y       word ?
    params_high byte ?      ; the rest are only for CPUs that have them, and are 0 for the others
    emulation   byte ?
    clock       qword ?
    a_high      byte ?
    x_high      byte ?
    y_high      byte ?
    sp_high     byte ?
    reg_d       word ?
    reg_dbr     byte ?
    reg_pbr     byte ?

cpu_history ends

; What each register holds while the emulator runs is in Cpu.asm

store_registers macro
    push rbx
    push rbp
    push rsi
    push rdi
    push r12
    push r13
    push r14
    push r15
endm

restore_registers macro
    pop r15
    pop r14
    pop r13
    pop r12
    pop rdi
    pop rsi
    pop rbp
    pop rbx
endm

public asm_func


asm_func proc state_ptr:QWORD
    mov rdx, rcx						; move state to rdx (x64 ABI: 1st arg arrives in rcx, not rsi)

    store_registers

    push rdx

    ; see if lahf is supported. if not return -1.
    ; LAHF
    mov eax, 80000001h
    cpuid
    test ecx,1           ; Is bit 0 (the "LAHF-SAHF" bit) set?
    je not_supported     ; no, LAHF is not supported

    ; AVX
    mov eax, 1
    cpuid
    and ecx, 018000000h
    cmp ecx, 018000000h
    jne not_supported

    mov ecx, 0
    xgetbv
    and eax, 06h
    cmp eax, 06h
    jne not_supported

    pop rdx

    ; only run the display forward render_ahead cpu ticks, nothing else is clocked. see X16Emulator.RenderTo
    mov rax, [rdx].state.render_ahead
    test rax, rax
    jnz render_ahead

    call select_cpu
    jnz cpu_not_supported

    push rdx
    push rcx
    call qword ptr [rdx].state.get_ticks
    pop rcx
    pop rdx

    ; get base ticks to compare against, only do this on the iniital start.
    mov ebx, [rdx].state.initial_startup
    test ebx, ebx
    jz set_adjustment
    
    mov [rdx].state.base_ticks, rax
    
    call io_init

    ; wifi card enable, set at 0x9fe0
    cmp [rdx].state.emable_wifi, 1
    jne card_init_complete

    mov rax, 9fe0h
    call uart_init

card_init_complete:

    jmp clock_done

set_adjustment:
    ; set the time adjustment that is applied to the getticks to account for debugging time
    sub rax, [rdx].state.clock_pause
    add [rdx].state.base_ticks, rax     ; increase base ticks by the time we were paused.

clock_done:

    call vera_init
    call via_init
    
    mov [rdx].state.loop_stack, rsp
    mov byte ptr [rdx].state.cpu_committed, 0
    mov rbp, [rdx].state.cpu_ptr
    call qword ptr [rdx].state.cpu_load
    mov r14, [rdx].state.clock

    mov rsi, [rdx].state.memory_ptr		; reset rsi so it points to memory

    ; setup banks
    call copy_rambank_to_memory
    call copy_rombank_to_memory

    mov dword ptr [rdx].state.breakpoint_source, 0
    mov dword ptr [rdx].state.stack_breakpoint_hit, 0
    mov [rdx].state.ignore_breakpoint, 1
    mov dword ptr [rdx].state.exit_code, 0

    mov dword ptr [rdx].state.initial_startup, 0

    or dword ptr [rdx].state.interrupt_mask, 0fffffff0h ; only four interrupts can be disabled

    jmp skip_stepping
main_loop::
    mov rbx, qword ptr [rdx].state.breakpoint_ptr
    test byte ptr[rbx + r11 * 4], NOSTOP_MASK
    jnz skip_stepping

    test [rdx].state.stepping, 1
    jnz step_exit
skip_stepping:    
    ; check for control
    cmp dword ptr [rdx].state.control, 1
    ; 0: run
    ; 1: wait
    ; 2: finished
    jl cpu_running
    jg exit_loop

    ; if we're in a wait loop and holding for a control pulse, then we do this seperatly as we need to
    ; adjust the time base
    pushfq
    push rsi
    push r15
    push r14
    push r13
    push r12
    push r11
    push r10
    push r9
    push r8

    push rdx
    push rcx
    call qword ptr [rdx].state.get_ticks
    pop rcx
    pop rdx

    mov [rdx].state.clock_pause, rax

    pop r8
    pop r9
    pop r10
    pop r11
    pop r12
    pop r13
    pop r14
    pop r15
    pop rsi
    popfq

wait_loop:
    ; check for control
    cmp dword ptr [rdx].state.control, 1
    ; 0: run
    ; 1: wait
    ; 2: finished
    jl wait_complete
    jg exit_loop

    pause

    clflushopt [rdx].state.control

    jmp wait_loop	; spin while waiting for control

wait_complete:
    pushfq
    push rsi
    push r15
    push r14
    push r13
    push r12
    push r11
    push r10
    push r9
    push r8

    push rdx
    push rcx
    call qword ptr [rdx].state.get_ticks
    pop rcx
    pop rdx

    sub rax, [rdx].state.clock_pause
    add [rdx].state.base_ticks, rax     ; increase base ticks by the time we were paused.

    pop r8
    pop r9
    pop r10
    pop r11
    pop r12
    pop r13
    pop r14
    pop r15
    pop rsi
    popfq

cpu_running:
    mov qword ptr [rdx].state.clock_previous, r14	; need prev clock so we know the delta

    ; check for interrupt
    movzx rcx, byte ptr [rdx].state.cpu_waiting		; set rcx here, so cpu_irq knows if we're waiting

    ; nmi is edge triggered, only taken when the line goes from 0 to 1
    mov al, byte ptr [rdx].state.nmi
    cmp byte ptr [rdx].state.nmi_previous, al	; borrow if previous is 0 and nmi is 1
    mov byte ptr [rdx].state.nmi_previous, al	; mov doesn't change the flags
    jb take_nmi

    mov eax, dword ptr [rdx].state.interrupt_hit
    and eax, dword ptr [rdx].state.interrupt_mask

    jnz take_irq

    test rcx, rcx
    jnz cpu_is_waiting				; if we're waiting, dont process next opcode

next_opcode::
    ; if we're stepping, we dont check for breakpoints
    mov eax, [rdx].state.stepping
    ;test eax, eax
    or eax, [rdx].state.ignore_breakpoint
    jnz dont_test_breakpoint
    
    ; check for any other breakpoint source
    mov ebx, dword ptr [rdx].state.breakpoint_source
    test ebx, ebx
    jnz breakpoint_exit

    ; check for breakpoint
    mov rbx, qword ptr [rdx].state.breakpoint_ptr
    test byte ptr[rbx + r11 * 4], BREAKPOINT_MASK
    jnz breakpoint_exit_normal

    ; check for stack breakpoint
    mov ebx, dword ptr [rdx].state.stack_breakpoint_hit
    test ebx, ebx
    jnz breakpoint_exit_stack

dont_test_breakpoint:
    ; start the instruction's history entry, the CPU adds the instruction and its registers
    mov rdi, [rdx].state.history_ptr
    mov rcx, [rdx].state.history_pos
    add rdi, rcx
    mov [rdx].state.debug_pos, rdi

    add rcx, sizeof cpu_history
    and ecx, [rdx].state.history_log_mask
    mov [rdx].state.history_pos, rcx

    mov word ptr [rdi].cpu_history.pc, r11w
    mov al, byte ptr [rsi]
    mov byte ptr [rdi].cpu_history.rambank, al
    mov al, byte ptr [rsi+1]
    mov byte ptr [rdi].cpu_history.rombank, al
    mov ax, word ptr [rdx].state.cpu_posy
    mov word ptr [rdi].cpu_history.cpu_y, ax
    mov qword ptr [rdi].cpu_history.clock, r14

    ; what the instruction reads and writes, for opcode_done
    mov eax, 0ffffffffh
    mov [rdx].state.memory_write, eax
    mov [rdx].state.memory_read, eax
    mov [rdx].state.memory_readptr, eax

    jmp qword ptr [rdx].state.cpu_step

take_nmi:
    jmp qword ptr [rdx].state.cpu_nmi

take_irq:
    jmp qword ptr [rdx].state.cpu_irq

cpu_is_waiting:
    add r14, 1
opcode_done::
    mov [rdx].state.ignore_breakpoint, 0        ; do this after the opcode has been processed as things like vram reads need to trigger a breakpoint

    mov rcx, [rdx].state.breakpoint_ptr
    ;pushf

    ; with these checks in one place we can implement read\write breakpoints

    mov eax, [rdx].state.memory_write
    cmp eax, 0ffffffffh
    je no_write
    and eax, 0ffffh
    or dword ptr [rcx + rax * 4], MEMORY_WRITE_VALUE
no_write:
    mov eax, [rdx].state.memory_read
    cmp eax, 0ffffffffh
    je no_read
    and eax, 0ffffh
    or dword ptr [rcx + rax * 4], MEMORY_READ

    mov eax, [rdx].state.memory_readptr
    cmp eax, 0ffffffffh
    je no_read
    and eax, 0ffffh
    or dword ptr [rcx + rax * 4], MEMORY_READ
no_read:
    
    call via_step	; todo: change to macro call

    ; ----------------------- AUDIO
    mov rax, [rdx].state.clock_audionext    ; rax is a parameter to vera_render_audio
    cmp r14, rax
    jl no_vera_audio

    push rsi
    call vera_render_audio
    pop rsi

    ; smc nmi, checked here as it only needs to be roughly on time and this runs every ~164 cycles
    cmp qword ptr [rdx].state.smc_nmi_release, 0
    jne smc_nmi
    cmp byte ptr [rdx].state.smc_nmi_request, 0
    je no_vera_audio
smc_nmi:
    call smc_nmi_step

no_vera_audio:

    mov rax, [rdx].state.clock_ymnext
    cmp r14, rax
    jl no_ym_audio

    call ym_render_audio
    mov eax, [rdx].state.ym_interrupt
    shl eax, 5                           ; INTERRUPT_YM

    mov ebx, dword ptr [rdx].state.interrupt_hit
    and ebx, 0ffffffdfh
    or ebx, eax
    mov dword ptr [rdx].state.interrupt_hit, ebx
    
no_ym_audio:

; WIFI CARD
    cmp [rdx].state.emable_wifi, 1
    jne no_uart

    mov rax, [rdx].state.clock_uart
    cmp r14, rax
    jl no_uart
    
    push rdx
    mov rdx, [rdx].state.uart
    call uart_tick
    pop rdx

    add rax, r14
    mov [rdx].state.clock_uart, rax

no_uart:

    ;popf
    ; ----------------------- AUDIO DONE

    ; beam breakpoints, before the line check so an entry passed by the instruction that reaches vsync isn't lost
    cmp r14, [rdx].state.beam_breakpoint_next
    jae beam_breakpoint_hit
beam_breakpoint_done:

    ; check for line irq (requires rbx to be the last cpu clock)
    mov rax, r14
    and rax, 0ffffffffffffff00h		; mask off lower bytes - 0xff * 3.125 is 800 dots.
    mov rbx, [rdx].state.last_cpulineclock
    cmp rax, rbx                    ; Check that the line has changed, only check vsync and line interrupts if it has.
    je main_loop

    mov [rdx].state.last_cpulineclock, rax			; store for next time

    cmp qword ptr [rdx].state.vera_reset_end, 0
    jne vera_resetting_line

    mov rbx, [rdx].state.cpu_posy
    add rbx, 1
    cmp rbx, SCREEN_HEIGHT			; are we into the new frame?
    jl check_line_type		
    
    xor rbx, rbx					; if so, zero the current line
    mov [rdx].state.cpu_posy, rbx
    jmp line_check

check_line_type:
    ; set high bit in DC_Video for odd\even line, just flip per line.
    mov cl, byte ptr [rsi+CTRL]
    and cl, 7eh
    jnz not_dc_sel0

    mov cl, byte ptr [rsi+DC_VIDEO]
    xor cl, 10000000b
    mov byte ptr [rsi+DC_VIDEO], cl
not_dc_sel0:


line_check:
    ;mov rsi, [rdx].state.memory_ptr
    ; check for line IRQ

    
    mov cx, word ptr [rdx].state.interrupt_linenum
    cmp cx, bx
    jne vsync_check

    ; this was commented out
    ;;;mov cl, byte ptr [rdx].state.interrupt_line_hit
    ;;;test cl, cl
    ;;;jnz main_loop

    or byte ptr [rsi+ISR], INTERRUPT_LINE				; set bit in memory

    ; used to be enabled
    ;mov ecx, dword ptr [rdx].state.interrupt_mask
    ;and ecx, INTERRUPT_LINE
    ;jz main_loop
;
    or dword ptr [rdx].state.interrupt_hit, INTERRUPT_LINE
    ;mov byte ptr [rdx].state.interrupt_line_hit, 1		; record that its been hit
    ;mov byte ptr [rdx].state.interrupt, 1				; cpu interrupt

    ;jmp main_loop
vsync_check:

    mov [rdx].state.cpu_posy, rbx
    cmp rbx, VBLANK
    jne main_loop
    ;jg main_loop
    ;je vsync
    jmp vsync

; VERA is resetting (vera_begin_reset), so it's drawing nothing and raises no interrupts: the lines are only counted for
; the host's frames, which are dark. Once it's done it starts again at the top of the frame, from the start of this line
; (rax).
vera_resetting_line:
    cmp r14, [rdx].state.vera_reset_end
    jae vera_reset_line_end

    mov rbx, [rdx].state.cpu_posy
    add rbx, 1
    cmp rbx, SCREEN_HEIGHT
    jl vera_resetting_posy
    xor ebx, ebx
vera_resetting_posy:
    mov [rdx].state.cpu_posy, rbx
    cmp rbx, VBLANK
    jne main_loop
    jmp vsync

vera_reset_line_end:
    call vera_end_reset
    xor ebx, ebx									; line 0
    jmp line_check

vsync:
    ; beam breakpoints, back to the first entry which is relative to the start of this line
    mov rcx, [rdx].state.beam_breakpoint_ptr
    mov dword ptr [rdx].state.beam_breakpoint_index, 0
    mov eax, dword ptr [rcx]
    cmp eax, BEAM_BREAKPOINT_END
    je beam_vsync_none

    mov rbx, r14
    and rbx, 0ffffffffffffff00h
    add rax, rbx
    mov [rdx].state.beam_breakpoint_next, rax
    jmp beam_vsync_done

beam_vsync_none:
    mov qword ptr [rdx].state.beam_breakpoint_next, -1

beam_vsync_done:
    ; only draw the screen if there is an update! The renderer trace needs every frame.
    movzx rax, byte ptr [rdx].state.display_dirty
    sub rax, 1
ifndef VERA_TRACE
    js no_render_required
endif

    mov byte ptr [rdx].state.display_dirty, al

    call vera_render_display

    mov [rdx].state.render_ready, 1						; signal that we need to redraw the UI
    clflushopt [rdx].state.render_ready
    jmp vera_render_done

no_render_required:
    ; Nothing has changed for a whole frame, so the next would leave the display and the renderer as they are, but for the
    ; two line buffers changing places: move its clock on a frame instead of drawing it. If it isn't a whole frame behind
    ; (vsync is only seen at the end of an instruction, or a scanline read has drawn some of it) leave it for the next
    ; vsync, or for whatever needs it.
    mov rax, r14
    sub rax, [rdx].state.vera_clock
    cmp rax, FRAME_CYCLES
    jl vera_render_done
    add [rdx].state.vera_clock, FRAME_CYCLES

vera_render_done:
    mov eax, dword ptr [rdx].state.frame_count
    inc eax
    mov dword ptr [rdx].state.frame_count, eax

    ; flag the breakpoint rather than exit, so the rest of vsync is done first (the irqs especially), vsync_done exits
    cmp eax, dword ptr [rdx].state.frame_count_breakpoint
    jne vsync_no_breakpoint
    or [rdx].state.breakpoint_source, BREAKPOINT_VSYNC
vsync_no_breakpoint:

    ; frame_done: the host's per frame hook (eg video recording), called with the frame complete in the display.
    ; The host might be managed code on either the Windows or SysV ABI, so save every register, align the stack
    ; and give it shadow space.
    mov rax, qword ptr [rdx].state.frame_done
    test rax, rax
    jz vsync_no_frame_done

    pushfq
    push rbx
    push rcx
    push rdx
    push rsi
    push rdi
    push rbp
    push r8
    push r9
    push r10
    push r11
    push r12
    push r13
    push r14
    push r15

    mov rbp, rsp
    and rsp, -16
    sub rsp, 32
    call rax
    mov rsp, rbp

    pop r15
    pop r14
    pop r13
    pop r12
    pop r11
    pop r10
    pop r9
    pop r8
    pop rbp
    pop rdi
    pop rsi
    pop rdx
    pop rcx
    pop rbx
    popfq

vsync_no_frame_done:

    ;add dword ptr [rdx].state.frame_count, 1

    mov eax, dword ptr [rdx].state.frame_control	; 0 for no control, 1 for wait every frame -- same as control
    test eax, eax
    jz in_warp

    ; pushfq, not pushf, which is only 2 bytes: Windows won't wait on a stack that isn't aligned, it returns straight away,
    ; so sleep would spin until the time was up. As frame_done, align the stack and give the calls shadow space.
    pushfq
    push rsi
    push r15
    push r14
    push r13
    push r12
    push r11
    push r10
    push r9
    push r8
    push rbp
    push rdx    ; we need rdx

    mov rbp, rsp
    and rsp, -16
    sub rsp, 32

    call qword ptr [rdx].state.get_ticks    ; ticks to rax
    mov rdx, [rbp]

    sub rax, [rdx].state.base_ticks         ; get host tick delta, this is milliseconds

    mov rbx, r14                            ; total cpu ticks
    shr rbx, 3                              ; / 8 (Mhz)

    imul rax, 1000                          ; host time * 1000
    sub rbx, rax                            ; rbx has the time to wait, in *microseconds*.
    jle no_cpu_wait                         ; we only wait for possitive values

    mov rcx, rbx
    call qword ptr [rdx].state.sleep

no_cpu_wait:
    mov rsp, rbp
    pop rdx
    pop rbp
    pop r8
    pop r9
    pop r10
    pop r11
    pop r12
    pop r13
    pop r14
    pop r15
    pop rsi
    popfq

in_warp:
    ; todo: check if we need to do this, this should never really overflow
    ; Check if the cpu has gotten too high. if so then reset it.
;    mov rax, 08000000000000000h
;    test r14, rax
;    jz no_cpu_reset
;    mov rax, 07fffffffffffffffh
;    and r14, rax
;    mov [rdx].state.vera_clock, r14	; update vera clock as well.

no_cpu_reset:
    ; a resetting VERA has no collisions and no vsync
    cmp qword ptr [rdx].state.vera_reset_end, 0
    jne vsync_done

    ; The frame's sprite collisions: VERA puts them in ISR bits 7-4 at the end of every frame, so they're cleared when
    ; there were none, and sets the SPRCOL status bit when there were some. It does both whatever IEN says: IEN only
    ; decides whether that raises the IRQ (interrupt_hit & interrupt_mask). sprite_renderer.v, frame_done.
    movzx rcx, byte ptr [rdx].state.frame_sprite_collision
    movzx rbx, byte ptr [rsi+ISR]
    and ebx, 0fh
    mov eax, ecx
    shl eax, 4
    or ebx, eax
    test ecx, ecx
    jz no_collisions
    or ebx, INTERRUPT_SPCOL
    or dword ptr [rdx].state.interrupt_hit, INTERRUPT_SPCOL
    mov byte ptr [rdx].state.display_dirty, 1   ; bump display_dirty to ensure a re-render
no_collisions:
    mov byte ptr [rsi+ISR], bl

    mov dword ptr [rdx].state.frame_sprite_collision, 0	; clear mask

    ; VSYNC: the status bit is set whatever IEN says, as for the line interrupt
    or byte ptr [rsi+ISR], INTERRUPT_VSYNC
    or dword ptr [rdx].state.interrupt_hit, INTERRUPT_VSYNC

vsync_done:
    ; the vsync breakpoint stops here, with the irqs pending so they're taken when it carries on
    test [rdx].state.breakpoint_source, BREAKPOINT_VSYNC
    jnz breakpoint_exit

    jmp main_loop

step_exit:
    cmp byte ptr [rdx].state.cpu_repeating, 0           ; a step is the whole of an instruction that repeats
    jne skip_stepping

    mov dword ptr [rdx].state.exit_code, EXIT_STEPPING

; Every way of stopping comes through here, with why in exit_code. It's already set, or 0, if the host stopped it (exit_loop)
exit_loop:
stop::
    call vera_render_display
    mov [rdx].state.render_ready, 1						; signal that we need to redraw the UI
    clflushopt [rdx].state.render_ready

stop_undrawn::
    mov [rdx].state.clock, r14
    call qword ptr [rdx].state.cpu_save

    call via_write_state
    call preserve_current_rambank           ; needs to copy current memory back to banked data

    push rdx
    ; dont need to save CPU registers, as they are now stored
    call qword ptr [rdx].state.get_ticks    ; ticks to rax
    pop rdx

    mov [rdx].state.clock_pause, rax

    mov eax, [rdx].state.exit_code

    restore_registers
    ;leave - masm adds this.
    ret

cpu_not_supported:
    push rdx            ; as not_supported expects
not_supported:
    pop rdx             ; undo the "push rdx" before the LAHF/AVX/XGETBV checks
    restore_registers   ; undo store_registers, matching the normal exit path below
    mov rax, EXIT_NOTSUPPORTED
    ret

render_ahead:
    mov r14, [rdx].state.clock          ; the renderer works to the clock in r14, the state's clock isn't changed
    add r14, rax
    call vera_render_display
    mov qword ptr [rdx].state.render_ahead, 0
    restore_registers
    mov rax, EXIT_RENDERED
    ret

breakpoint_exit_stack:
    or [rdx].state.breakpoint_source, BREAKPOINT_STACK  ; these set the actual value, need to set the value from the actual breakpoint
    jmp breakpoint_exit

breakpoint_exit_normal:
    cmp byte ptr [rdx].state.cpu_repeating, 0           ; it stopped here before the instruction started
    jne dont_test_breakpoint

    or [rdx].state.breakpoint_source, BREAKPOINT
    jmp breakpoint_exit

    ; move past every entry the beam has reached, the table is deltas from the previous entry.
    ; doesn't exit, so the rest of the instruction is processed, next_opcode exits on the breakpoint_source.
beam_breakpoint_hit:
    mov rcx, [rdx].state.beam_breakpoint_ptr
    mov eax, dword ptr [rdx].state.beam_breakpoint_index

beam_breakpoint_loop:
    inc eax
    cmp eax, BEAM_BREAKPOINT_COUNT
    jae beam_breakpoint_none

    mov ebx, dword ptr [rcx + rax * 4]
    cmp ebx, BEAM_BREAKPOINT_END
    je beam_breakpoint_none

    add [rdx].state.beam_breakpoint_next, rbx
    cmp r14, [rdx].state.beam_breakpoint_next
    jae beam_breakpoint_loop
    jmp beam_breakpoint_set

beam_breakpoint_none:
    mov qword ptr [rdx].state.beam_breakpoint_next, -1

beam_breakpoint_set:
    mov dword ptr [rdx].state.beam_breakpoint_index, eax
    or [rdx].state.breakpoint_source, BREAKPOINT_BEAM
    jmp beam_breakpoint_done

; The instruction can't finish, as it's touching VRAM that has a breakpoint on it: put the PC and the clock back to where
; it started, which is in its history entry.
abandon_instruction::
    mov rsp, [rdx].state.loop_stack
    mov rax, [rdx].state.debug_pos
    movzx r11, word ptr [rax].cpu_history.pc
    mov r14, qword ptr [rax].cpu_history.clock
    sub rax, [rdx].state.history_ptr            ; it hasn't run, so it isn't history
    mov [rdx].state.history_pos, rax

breakpoint_exit:
    mov dword ptr [rdx].state.exit_code, EXIT_BREAKPOINT
    jmp stop
asm_func ENDP

; sets the state's routines for its CPU, nz if there isn't one
select_cpu proc
    mov eax, [rdx].state.cpu_type
    cmp eax, CPU_TYPE_65C02
    je cpu_65c02_select
    cmp eax, CPU_TYPE_65816
    je cpu_65816_select
    ret
select_cpu endp

include Cpu_65c02.asm
include Cpu_65816.asm

.code

END