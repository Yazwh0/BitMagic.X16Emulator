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

; The 65816: what the main loop calls, and the parts its instructions share. Its registers are in Cpu_65816_State.asm, and
; Cpu.asm has what a CPU has to provide.
;
; The sizes of the registers change how most instructions work, so there's a set of all 256 for each: emulation mode, then
; native mode with each mix of register sizes. Cpu_65816_Opcodes.asm lists them once, and is included for each set, with
; these saying which it is:
;
;   c816_e      1 in emulation mode
;   c816_a16    1 if A and memory are 16 bit
;   c816_x16    1 if X and Y are
;
; Cpu_65816_Macros.asm has the instructions and address modes, which use those. So no instruction looks at the flags to
; see what size it is: c816_select_opcodes picks the table when they change.
;
; The X16 doesn't use the bank half of an address, so every bank is the same 64K. Addresses are worked out to 16 bits.
;
; r8, r9 and r10 are A, X and Y, with nothing above 16 bits. X and Y have nothing above 8 when that's their size, but A
; keeps its high half. r15 has N, Z and C as the 65C02's does: as lahf gives them, in bits 15, 14 and 8.

include Cpu_65816_State.asm
include Cpu_65816_Macros.asm

; -----------------------------
; What the main loop calls, see Cpu.asm
; -----------------------------

cpu_65816_select proc
    lea rax, [cpu_65816_load]
    mov [rdx].state.cpu_load, rax
    lea rax, [cpu_65816_save]
    mov [rdx].state.cpu_save, rax
    lea rax, [cpu_65816_step]
    mov [rdx].state.cpu_step, rax
    lea rax, [cpu_65816_irq]
    mov [rdx].state.cpu_irq, rax
    lea rax, [cpu_65816_nmi]
    mov [rdx].state.cpu_nmi, rax
    ret
cpu_65816_select endp

; registers from the state. The host can change any of them, so this makes sure they're ones the mode can have
cpu_65816_load proc
    movzx r8d, word ptr [rbp].cpu_65816.register_a
    movzx r9d, word ptr [rbp].cpu_65816.register_x
    movzx r10d, word ptr [rbp].cpu_65816.register_y
    movzx r11d, word ptr [rbp].cpu_65816.register_pc

    movzx eax, word ptr [rbp].cpu_65816.register_d
    c816_set_direct

    movzx eax, byte ptr [rbp].cpu_65816.register_p
    jmp c816_set_status
cpu_65816_load endp

; registers back to the state
cpu_65816_save proc
    mov word ptr [rbp].cpu_65816.register_a, r8w
    mov word ptr [rbp].cpu_65816.register_x, r9w
    mov word ptr [rbp].cpu_65816.register_y, r10w
    mov word ptr [rbp].cpu_65816.register_pc, r11w

    c816_status
    mov byte ptr [rbp].cpu_65816.register_p, al
    ret
cpu_65816_save endp

; Runs the instruction at the PC. rdi is its history entry, which the loop has started: add the instruction and registers.
; Jumped to, as are the opcodes, which finish with jmp opcode_done.
align 16
cpu_65816_step proc
    mov rax, qword ptr [rdx].state.breakpoint_ptr
    or dword ptr [rax + r11 * 4], MEMORY_EXECUTION

    mov byte ptr [rdx].state.cpu_committed, 0

    mov eax, dword ptr [rsi + r11]                      ; the opcode and what follows it
    movzx r12d, al
    mov byte ptr [rdi].cpu_history.opcode, al
    shr eax, 8
    mov word ptr [rdi].cpu_history.params, ax
    shr eax, 16
    mov byte ptr [rdi].cpu_history.params_high, al

    mov eax, r8d
    mov byte ptr [rdi].cpu_history.reg_a, al
    mov byte ptr [rdi].cpu_history.a_high, ah
    mov eax, r9d
    mov byte ptr [rdi].cpu_history.reg_x, al
    mov byte ptr [rdi].cpu_history.x_high, ah
    mov eax, r10d
    mov byte ptr [rdi].cpu_history.reg_y, al
    mov byte ptr [rdi].cpu_history.y_high, ah
    movzx eax, word ptr [rbp].cpu_65816.stackpointer
    mov byte ptr [rdi].cpu_history.reg_sp, al
    mov byte ptr [rdi].cpu_history.sp_high, ah
    mov eax, dword ptr [rbp].cpu_65816.register_d       ; and the banks
    mov dword ptr [rdi].cpu_history.reg_d, eax
    movzx eax, byte ptr [rbp].cpu_65816.emulation
    mov byte ptr [rdi].cpu_history.emulation, al
    c816_status
    mov byte ptr [rdi].cpu_history.flags, al

    mov rbx, qword ptr [rdx].state.breakpoint_ptr
    lea rbx, [rbx + r11 * 4 + MEMORY_SETTINGS]
    shr eax, 4                                          ; the settings are X as bit 0, and M as bit 1
    and eax, 3
    movzx ecx, byte ptr [rbx]
    test ecx, SETTINGS_NEEDS + SETTINGS_KERNAL
    jnz check_needs

run:
    and ecx, SETTINGS_NEEDS + SETTINGS_VALUES + SETTINGS_KERNAL
    shl eax, SETTINGS_RAN_SHIFT
    lea eax, [eax + ecx + SETTINGS_RAN]
    mov byte ptr [rbx], al

    add r11w, 1                                         ; past the opcode

    c816_jump_opcode r12

check_needs:
    cmp byte ptr [rbp].cpu_65816.check_needs, 0
    je run
    cmp dword ptr [rdx].state.ignore_breakpoint, 0      ; it's already stopped here
    jne run

    mov edi, ecx
    shr edi, 2
    xor edi, eax                                        ; the ones that aren't what they should be
    and edi, ecx
    test edi, SETTINGS_NEEDS
    jnz not_as_needed

    test ecx, SETTINGS_KERNAL
    jz run
    cmp word ptr [rbp].cpu_65816.register_d, 0
    jne not_as_needed
    cmp byte ptr [rbp].cpu_65816.stackpointer + 1, 1
    je run

not_as_needed:
    or [rdx].state.breakpoint_source, BREAKPOINT_SETTINGS
    jmp abandon_instruction                             ; before it's run
cpu_65816_step endp

; An interrupt is waiting to be taken, unless they're disabled. rcx is cpu_waiting
cpu_65816_irq proc
    test byte ptr [rbp].cpu_65816.register_p, C816_FLAG_I
    jnz disabled

    c816_jump_opcode C816_IRQ

disabled:
    test rcx, rcx
    jz next_opcode

    mov byte ptr [rdx].state.cpu_waiting, 0             ; it carries on after the wai
    add r14, 1
    jmp next_opcode
cpu_65816_irq endp

; NMI has gone from 0 to 1
cpu_65816_nmi proc
    mov byte ptr [rdx].state.cpu_waiting, 0
    c816_jump_opcode C816_NMI
cpu_65816_nmi endp

; -----------------------------
; Flags and register sizes
; -----------------------------

; Sets the status register from al, and everything that depends on it. Uses rax and rcx
c816_set_status proc
    mov r15d, eax                                       ; N and C
    and r15d, 10000001b
    shl r15d, 8
    mov ecx, eax                                        ; Z
    and ecx, 00000010b
    shl ecx, 13
    or r15d, ecx

    and eax, C816_FLAGS_KEPT
    mov byte ptr [rbp].cpu_65816.register_p, al
c816_set_status endp                                    ; falls through

; Picks the opcodes for the mode and register sizes, after changing either. Uses rax and rcx
c816_select_opcodes proc
    xor eax, eax                                        ; the emulation mode set is first
    cmp byte ptr [rbp].cpu_65816.emulation, 0
    je native

    or byte ptr [rbp].cpu_65816.register_p, C816_FLAG_M + C816_FLAG_X
    mov byte ptr [rbp].cpu_65816.stackpointer + 1, 1
    jmp index_8bit

native:
    movzx eax, byte ptr [rbp].cpu_65816.register_p
    shr eax, 4                                          ; X is now bit 0, and M is bit 1
    and eax, 3
    add eax, 1
    test byte ptr [rbp].cpu_65816.register_p, C816_FLAG_X
    jz sized

index_8bit:
    movzx r9d, r9b                                      ; they lose their high halves, unlike A
    movzx r10d, r10b

sized:
    imul eax, eax, C816_SET_SIZE * 8
    lea rcx, [c816_opcodes]
    add rcx, rax
    mov [rbp].cpu_65816.opcodes, rcx
    ret
c816_select_opcodes endp

; -----------------------------
; Memory that isn't plain RAM: io, the bank registers, ROM, or that goes past $FFFF. The rest is done where it's used, by
; c816_read and c816_write. These are as memory_read_byte and memory_write_byte
; -----------------------------

; Reads the word at rbx to eax
c816_read_word proc
    push rbx
    call memory_read_byte
    push rax
    push rax                                            ; for the alignment

    add ecx, 1
    add ebx, 1
    movzx ebx, bx
    call memory_read_byte
    shl eax, 8

    pop rcx
    pop rcx
    or eax, ecx
    pop rbx
    ret
c816_read_word endp

; Writes ax to rbx
c816_write_word proc
    push rbx
    call memory_write_byte

    shr eax, 8
    add ecx, 1
    add ebx, 1
    movzx ebx, bx
    call memory_write_byte

    pop rbx
    ret
c816_write_word endp

; The end of a read-modify-write, once the new value is in eax. ecx is the cycle after the read. The CPU works the value
; out in that one, but the bus is still being used, and the X16 doesn't know to ignore it. In emulation mode it writes the
; old value, which is in edi
c816_modify_emulation proc
    push rax
    mov eax, edi
    call memory_write_byte
    pop rax

    add ecx, 1
    jmp memory_write_byte
c816_modify_emulation endp

; and in native mode it reads the same address again
c816_modify_byte proc
    push rax
    call memory_read_byte
    pop rax

    add ecx, 1
    jmp memory_write_byte
c816_modify_byte endp

; which is the high byte's if it's 16 bit. They're then written high byte first
c816_modify_word proc
    push rax
    push rbx
    push rax                                            ; for the alignment

    add ebx, 1
    movzx ebx, bx
    call memory_read_byte

    movzx eax, byte ptr [rsp + 1]
    add ecx, 1
    call memory_write_byte

    mov rax, [rsp]
    mov rbx, [rsp + 8]
    add ecx, 1
    call memory_write_byte

    pop rax
    pop rbx
    pop rax
    ret
c816_modify_word endp

; The cycle that indexing takes to work out the high half of the address. The low half is done, so until then the bus has
; an address in the page it's indexing from. This is for when that's the io page. ebx is the address, before it's cut to
; 16 bits
c816_index_io proc
    push rbx
    movzx ebx, bl
    or ebx, 09f00h
    call io_read_byte
    pop rbx
    ret
c816_index_io endp

; -----------------------------
; Decimal mode
; -----------------------------

; A digit at a time, as each carries into the next. eax is what to add, and ecx how many digits: 2 or 4
c816_decimal_add proc
    c816_decimal 0
c816_decimal_add endp

c816_decimal_subtract proc
    not eax
    c816_decimal 1
c816_decimal_subtract endp

; -----------------------------
; The opcodes
; -----------------------------

c816_define_set 0, 1, 0, 0                              ; emulation mode
include Cpu_65816_Opcodes.asm

c816_define_set 1, 0, 1, 1                              ; native mode, by the M and X flags. See c816_select_opcodes
include Cpu_65816_Opcodes.asm

c816_define_set 2, 0, 1, 0
include Cpu_65816_Opcodes.asm

c816_define_set 3, 0, 0, 1
include Cpu_65816_Opcodes.asm

c816_define_set 4, 0, 0, 0
include Cpu_65816_Opcodes.asm

; where each is, from the start of the table
align 8
c816_opcodes:
c816_define_table 5
