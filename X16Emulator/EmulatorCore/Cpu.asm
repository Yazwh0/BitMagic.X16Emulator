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

; What a CPU is to the rest of the emulator, and what they all share.
;
; Each CPU has two files: its registers (eg Cpu_65c02_State.asm) and its code (Cpu_65c02.asm). The main loop in Core.asm
; clocks everything else, and doesn't know which CPU it's running. To add one: write its two files, give it a number below,
; and add it to select_cpu.
;
; A CPU provides these, which its select routine puts into the state:
;
;   cpu_load    called    registers from its state, when the core is entered
;   cpu_save    called    registers to its state, when the core stops
;   cpu_step    jumped to runs the instruction at the PC. rdi is its history entry, to add the instruction and registers to
;   cpu_irq     jumped to an interrupt is waiting. Take it if they're enabled, rcx is cpu_waiting
;   cpu_nmi     jumped to NMI has gone from 0 to 1, so take it
;
; and finishes by jumping to one of these:
;
;   opcode_done     the instruction is done: everything else catches up with r14, then the loop goes round again
;   next_opcode     nothing was run (the end of cpu_irq and cpu_nmi), so on to the next instruction
;   stop            stop the emulator, with why in exit_code. stop_undrawn is the same without drawing the display first
;
; Registers, while the emulator runs:
;
;   rdx     the state
;   rsi     the 64K the CPU can see
;   rbp     the CPU's own state, only the CPU uses it
;   r11     the PC, so breakpoints can be checked. On an instruction, and only ever 16 bits
;   r14     the clock. The CPU adds the instruction's cycles
;   r8, r9, r10, r15    the CPU's, nothing else changes them
;   rax, rbx, rcx, rdi, r12, r13    scratch
;
; Instructions get to memory through what's here, so io, banks and ROM act the same for every CPU. There are two ways to do
; an io access: macros for when it's the only one in the instruction, where a write finishes the instruction, and
; io_read_byte and io_write_byte, for when there can be more.
;
; An instruction can be abandoned part way, when it reads or writes VRAM with a breakpoint on it (abandon_instruction), and
; is run again when the emulator carries on. So change nothing before then. If it's already used io it can't be run again,
; so it sets cpu_committed (io_read_byte and io_write_byte do), and it stops once the instruction is done instead. A CPU
; that uses them clears it before each instruction.
;
; An instruction that takes a while, and that interrupts can stop part way, leaves the PC where it is and sets cpu_repeating
; until it's done. Breakpoints and steps then ignore the times it's run again.
;
; cpu_waiting is set by a CPU that's waiting for an interrupt (WAI). The loop then only moves the clock on until there is one.

; stackinfo_ptr and stackbreakpoint_ptr have an entry for each address in the 64K, so for wherever the stack is.

CPU_TYPE_65C02 equ 0
CPU_TYPE_65816 equ 1

;
; Side effects macros
;

check_bank_switch macro
    local rambank_change, rombank_change, done, skip
    cmp rbx, 01h
    jg done
    jl rambank_change
rombank_change:
; rom bank is now 256 banks
;    movzx rax, byte ptr [rsi+1]	
;    and al, 1fh
;    mov byte ptr [rsi+1], al
;    cmp al, 1 --- ??

    push rbx
    call copy_rombank_to_memory
    pop rbx

    jmp done
rambank_change:
    push rbx
    call switch_rambank
    pop rbx

    done:
endm

; Check if we have read the vera data registers
; r13 will be set if so
check_vera_access macro checkallvera
    local done, vera_skip

    ;if check_allvera eq 1

    xor r13, r13
    lea rax, [rbx - (09f00h - 1)]		    ; set to bottom of range we're interested in
    cmp rax, 0100h						    ; check upper bound of IO area + 1. Not all IO Range.
    cmovbe r13, rax						    ; set r13 to the address in vera + 1.


;    lea rax, [rbx - (09f24h - 1)]           ; check between 9f23 and 9f24
;    cmp rax, 01h
;    ja done                                 ; if above then we're not in range
    
;    mov rax, [rdx].state.data1_address
;    mov rdi, [rdx].state.data0_address
;    cmovnz eax, edi                        ; rax now contains the correct address in vram

;    mov edi, [rdx].state.stepping
;    or edi, [rdx].state.ignore_breakpoint
;    jnz done

;    mov rdi, [rdx].state.vrambreakpoint_ptr
;    movzx rax, byte ptr [rdi + rax]         ; al now has the breakpoint value
;    shl eax, 1                              ; convert 0001b into BREAKPOINT_VRAM
;    or [rdx].state.breakpoint_source, eax

;    jnz next_opcode

done:

endm

; Expects r13b to be set only if one of the Data registers have been read from. -- no longer true, now set for all the io range
; also checks for rom\ram bank switches for writes
; clock is the instruction's cycles: the read is on the last
step_vera_read macro checkvera, clock
    local skip
if checkvera eq 1
    test r13, r13
    jz skip
    mov eax, clock - 1
    call vera_cpu_vram_read
    call io_afterread

    skip:
endif	
endm

; An io write finishes the instruction here: pre_write_check moved r14 on to the write cycle, the last, so it only needs
; that cycle adding. pc is the instruction's PC step. Other writes carry on to the body's own clock and PC.
step_io_readwrite macro checkvera, pc
    local skip
if checkvera eq 1
    test r13, r13
    jz skip
;	call vera_afterreadwrite
    call io_afterreadwrite
    add r14, 1
    add r11w, pc
    jmp opcode_done

    skip:
endif
    check_bank_switch
endm

step_io_write macro checkvera, pc
    local skip
if checkvera eq 1
    test r13, r13
    jz skip
    call io_afterwrite
    add r14, 1
    add r11w, pc
    jmp opcode_done

    skip:
endif
    check_bank_switch
endm

; -----------------------------
; Read Only Memory / Vera Update
; -----------------------------
; PC should be correct, generally opcode timing -1
;
; An io write moves r14 on to the cycle the write happens on, the instruction's last, so VERA renders up to where that
; write shows (a few dots on, see vera_render_display_write) before it changes anything, and the io handler sees that
; clock too. step_io_write\step_io_readwrite then adds the last cycle and finishes the instruction, so r14 only goes
; forward. Other writes don't touch r14 here. If a handler abandons the instruction (a VRAM breakpoint) it puts r14
; back to the instruction's start, as the instruction runs again.

pre_write_check macro checkreadonly, clock
    local no_vera_change
if checkreadonly eq 1
    cmp rbx, readonly_memory
    jg skip
    test r13, r13
    jz no_vera_change
    add r14, clock - 1				; io write, move to the write cycle
    ; check vera write
    cmp r13, 21
    jl no_vera_change
    call vera_before_write             ; if vera changes, then update the display first
no_vera_change:
    mov r12b, byte ptr [rsi+rbx]	 ; store old value
endif
endm

; -----------------------------
; Any address, a byte at a time, for instructions that do more than one access
; -----------------------------
;
; rbx is the address, 16 bit, and ecx how many cycles the access is into the instruction: 3 for the last of 4. r14 is still
; the start of the instruction. rbx, rcx and r14 aren't changed. These have to keep the stack as aligned as it is in the
; main loop, as the io handlers call the host.

; Reads the byte at rbx to eax
memory_read_byte proc
    mov rax, [rdx].state.breakpoint_ptr
    or dword ptr [rax + rbx * 4], MEMORY_READ

    lea eax, [rbx - 09f00h]
    cmp eax, 0100h
    jb io_read_byte

    movzx eax, byte ptr [rsi + rbx]
    ret
memory_read_byte endp

; Writes al to rbx, which does nothing if it's ROM. Doesn't change rax either
memory_write_byte proc
    cmp ebx, readonly_memory
    ja done

    mov r12, [rdx].state.breakpoint_ptr
    or dword ptr [r12 + rbx * 4], MEMORY_WRITE_VALUE

    lea r12d, [rbx - 09f00h]
    cmp r12d, 0100h
    jb io_write_byte

    mov byte ptr [rsi + rbx], al
    cmp ebx, 1
    ja done

    push rax
    push rbx
    push rcx
    check_bank_switch
    pop rcx
    pop rbx
    pop rax
done:
    ret
memory_write_byte endp

; Reads the io address in rbx to eax
io_read_byte proc
    push rbx
    push rcx
    push rcx                                ; for the alignment

    movzx eax, byte ptr [rsi + rbx]
    mov dword ptr [rdx].state.vram_data, eax

    lea r13, [rbx - (09f00h - 1)]
    mov eax, ecx
    call vera_cpu_vram_read
    call io_afterread                       ; can change the value, on the data ports
    mov byte ptr [rdx].state.cpu_committed, 1

    pop rcx
    pop rcx
    pop rbx
    mov eax, dword ptr [rdx].state.vram_data
    ret
io_read_byte endp

; Writes al to the io address in rbx. The clock is moved on to the write's cycle while it's done, as pre_write_check
io_write_byte proc
    push rax
    push rbx
    push rcx
    add r14, rcx

    lea r13, [rbx - (09f00h - 1)]
    call vera_before_write                  ; if vera changes, then update the display first
    mov r12b, byte ptr [rsi + rbx]          ; the handlers want the old value
    mov rax, [rsp + 16]
    mov byte ptr [rsi + rbx], al
    call io_afterwrite
    mov byte ptr [rdx].state.cpu_committed, 1

    pop rcx
    sub r14, rcx
    pop rbx
    pop rax
    ret
io_write_byte endp
