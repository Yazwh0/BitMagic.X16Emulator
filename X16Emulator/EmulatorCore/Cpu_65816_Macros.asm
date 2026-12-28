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

; What the 65816's opcodes are made from. An opcode is an address mode (c816_mode_), which puts the address in ebx, then an
; instruction (c816_do_), and both change with the set they're being used in. See Cpu_65816.asm.

C816_FLAG_M         equ 00100000b
C816_FLAG_X         equ 00010000b
C816_FLAG_D         equ 00001000b
C816_FLAG_I         equ 00000100b
C816_FLAG_V         equ 01000000b
C816_FLAGS_KEPT     equ 01111100b       ; the ones in the state while it's running, the others are in r15

C816_FLAG_N_R15     equ 08000h
C816_FLAG_Z_R15     equ 04000h
C816_FLAG_C_R15     equ 00100h

C816_IRQ            equ 256             ; in each set after the opcodes
C816_NMI            equ 257
C816_SET_SIZE       equ 258

C816_USE_READ      equ 0               ; what an instruction does with its address
C816_USE_WRITE      equ 1
C816_USE_MODIFY      equ 2

; -----------------------------
; The sets of opcodes, and their table
; -----------------------------

; Says which set Cpu_65816_Opcodes.asm is being included for
c816_define_set macro number, emulation, wide_a, wide_x
    c816_set = number
    c816_e = emulation
    c816_a16 = wide_a
    c816_x16 = wide_x

    ; the registers at the set's sizes, and eax and ecx to go with them
    if wide_a
        c816_a textequ <r8w>
        c816_eax_a textequ <ax>
        c816_ecx_a textequ <cx>
    else
        c816_a textequ <r8b>
        c816_eax_a textequ <al>
        c816_ecx_a textequ <cl>
    endif
    if wide_x
        c816_x textequ <r9w>
        c816_y textequ <r10w>
        c816_eax_x textequ <ax>
    else
        c816_x textequ <r9b>
        c816_y textequ <r10b>
        c816_eax_x textequ <al>
    endif
endm

; An opcode: its number, instruction and address mode, if it has one
c816_op macro number, instruction, mode
    align 16
    c816_label %c816_set, %(number)

    ifdef c816_uses_&instruction
        c816_uses = c816_uses_&instruction
    else
        c816_uses = C816_USE_READ
    endif

    c816_is_value = 0
    c816_is_accumulator = 0
    ifnb <mode>
        c816_mode_&mode
    endif

    c816_do_&instruction
endm

c816_label macro set, number
c816_op_&set&_&number:
endm

c816_table_entry macro set, number
    qword c816_op_&set&_&number - c816_opcodes
endm

c816_define_table macro sets
    local set, number
    set = 0
    while set lt sets
        number = 0
        while number lt C816_SET_SIZE
            c816_table_entry %set, %number
            number = number + 1
        endm
        set = set + 1
    endm
endm

; Goes to an opcode, from its number
c816_jump_opcode macro number
    mov rcx, [rbp].cpu_65816.opcodes
    lea rax, [c816_opcodes]
    add rax, [rcx + number * 8]
    jmp rax
endm

; Finishes an instruction, that took this many cycles
c816_end macro cycles
    add r14, cycles
    jmp opcode_done
endm

; -----------------------------
; Flags
; -----------------------------

; N and Z from a register. Uses rax
c816_set_nz macro register
    test register, register
    lahf
    and r15d, C816_FLAG_C_R15                           ; test clears the carry
    or r15d, eax
endm

; Just Z, from the CPU's flags. Uses rcx
c816_set_z macro
    setz cl
    movzx ecx, cl
    shl ecx, 14
    and r15d, not C816_FLAG_Z_R15
    or r15d, ecx
endm

; V, from cl being 0 or 1
c816_set_v macro
    movzx ecx, cl
    shl ecx, 6
    and byte ptr [rbp].cpu_65816.register_p, not C816_FLAG_V
    or byte ptr [rbp].cpu_65816.register_p, cl
endm

; Puts C in the CPU's carry
c816_get_carry macro
    bt r15d, 8
endm

; The status register to eax. Uses rcx
c816_status macro
    mov eax, r15d
    shr eax, 8
    mov ecx, eax
    and eax, 10000001b                                  ; N and C are where they should be
    shr ecx, 5
    and ecx, 00000010b                                  ; Z
    or eax, ecx
    movzx ecx, byte ptr [rbp].cpu_65816.register_p
    and ecx, C816_FLAGS_KEPT
    or eax, ecx
endm

; -----------------------------
; Address modes
; -----------------------------
; These leave the address in ebx, move the PC past the operand, and set c816_clock to the cycles the instruction takes to
; the first byte it reads or writes. r14 has any that depend on what's happening, such as crossing a page.

; The accumulator and immediates aren't in memory
c816_mode_acc macro
    c816_is_accumulator = 1
endm

c816_immediate macro wide
    c816_is_value = 1
    c816_clock = 2
    if wide
        movzx eax, word ptr [rsi + r11]
        add r11w, 2
    else
        movzx eax, byte ptr [rsi + r11]
        add r11w, 1
    endif
endm

c816_mode_imma macro
    c816_immediate c816_a16
endm

c816_mode_immx macro
    c816_immediate c816_x16
endm

; Sets the direct page from ax. It costs a cycle to use if it isn't at the start of a page. Uses rcx
c816_set_direct macro
    mov word ptr [rbp].cpu_65816.register_d, ax
    xor ecx, ecx
    test al, al
    setnz cl
    mov [rbp].cpu_65816.direct_clock, rcx
endm

; Adds the direct page to the offset in ebx, which already has any index. Emulation mode stays in the page if the direct
; page is at the start of one, as the 65C02 does.
c816_add_direct macro indexed
    local crosses
    if c816_e and indexed
        cmp [rbp].cpu_65816.direct_clock, 0
        jne crosses
        movzx ebx, bl
    crosses:
    endif
    movzx ecx, word ptr [rbp].cpu_65816.register_d
    add ebx, ecx
    movzx ebx, bx
    add r14, [rbp].cpu_65816.direct_clock
endm

c816_mode_dp macro
    movzx ebx, byte ptr [rsi + r11]
    add r11w, 1
    c816_add_direct 0
    c816_clock = 3
endm

c816_mode_dpx macro
    movzx ebx, byte ptr [rsi + r11]
    add r11w, 1
    add ebx, r9d
    c816_add_direct 1
    c816_clock = 4
endm

c816_mode_dpy macro
    movzx ebx, byte ptr [rsi + r11]
    add r11w, 1
    add ebx, r10d
    c816_add_direct 1
    c816_clock = 4
endm

; Reads a pointer's low 16 bits, from ebx to ebx
c816_pointer macro
    lea ecx, [rbx + 1]
    movzx ecx, cx
    c816_pointer_bytes
endm

; The same from the direct page, for the address modes the 65C02 has. As c816_add_direct, emulation mode can stay in the page
c816_direct_pointer macro
    local crosses
    lea ecx, [rbx + 1]
    if c816_e
        cmp [rbp].cpu_65816.direct_clock, 0
        jne crosses
        mov eax, ebx
        mov al, cl
        mov ecx, eax
    crosses:
    endif
    movzx ecx, cx
    c816_pointer_bytes
endm

c816_pointer_bytes macro
    movzx ebx, byte ptr [rsi + rbx]
    movzx ecx, byte ptr [rsi + rcx]
    shl ecx, 8
    or ebx, ecx
endm

; (dp)
c816_mode_ind macro
    c816_mode_dp
    c816_direct_pointer
    c816_clock = 5
endm

; (dp, x)
c816_mode_indx macro
    c816_mode_dpx
    c816_direct_pointer
    c816_clock = 6
endm

; [dp]. The bank isn't used, so it isn't read
c816_mode_indl macro
    c816_mode_dp
    c816_pointer
    c816_clock = 6
endm

; [dp], y
c816_mode_indly macro
    c816_mode_indl
    add ebx, r10d
    movzx ebx, bx
endm

; Adds X or Y to ebx. The low half is added first, and doing the high half takes a cycle. A read doesn't need it with 8 bit
; indexes, if the page is still right.
c816_add_index macro register
    local same_page, not_io
    mov edi, ebx
    add ebx, register
    if c816_uses eq C816_USE_READ and c816_x16 eq 0
        mov ecx, edi
        xor ecx, ebx
        test ecx, 0ffffff00h
        jz same_page
        add r14, 1
    else
        c816_clock = c816_clock + 1
    endif

    and edi, 0ff00h                                     ; see c816_index_io
    cmp edi, 09f00h
    jne not_io
    mov ecx, c816_clock - 2
    call c816_index_io
not_io:
same_page:
    movzx ebx, bx
endm

; (dp), y
c816_mode_indy macro
    c816_mode_ind
    c816_add_index r10d
endm

c816_mode_abs macro
    movzx ebx, word ptr [rsi + r11]
    add r11w, 2
    c816_clock = 4
endm

c816_mode_absx macro
    c816_mode_abs
    c816_add_index r9d
endm

c816_mode_absy macro
    c816_mode_abs
    c816_add_index r10d
endm

c816_mode_long macro
    movzx ebx, word ptr [rsi + r11]
    add r11w, 3
    c816_clock = 5
endm

c816_mode_longx macro
    c816_mode_long
    add ebx, r9d
    movzx ebx, bx
endm

; dp, s
c816_mode_sr macro
    movzx ebx, byte ptr [rsi + r11]
    add r11w, 1
    movzx ecx, word ptr [rbp].cpu_65816.stackpointer
    add ebx, ecx
    movzx ebx, bx
    c816_clock = 4
endm

; (dp, s), y
c816_mode_sry macro
    c816_mode_sr
    c816_pointer
    add ebx, r10d
    movzx ebx, bx
    c816_clock = 7
endm

; -----------------------------
; Memory
; -----------------------------

; Reads what the address mode found to eax. Uses rcx
c816_read macro wide
    local slow, fast, done
    if c816_is_value eq 0
        if wide
            lea ecx, [rbx - 09effh]                     ; io, or the byte before it
            cmp ecx, 0101h
            jb slow
            cmp ebx, 0ffffh
            jne fast
        slow:
            mov ecx, c816_clock - 1
            call c816_read_word
            jmp done
        fast:
            movzx eax, word ptr [rsi + rbx]
            mov rcx, [rdx].state.breakpoint_ptr
            or dword ptr [rcx + rbx * 4], MEMORY_READ
            or dword ptr [rcx + rbx * 4 + 4], MEMORY_READ
        else
            lea ecx, [rbx - 09f00h]
            cmp ecx, 0100h
            jae fast
            mov ecx, c816_clock - 1
            call memory_read_byte
            jmp done
        fast:
            movzx eax, byte ptr [rsi + rbx]
            mov rcx, [rdx].state.breakpoint_ptr
            or dword ptr [rcx + rbx * 4], MEMORY_READ
        endif
    done:
    endif
endm

; Goes to fast if writing to ebx is only that: it's RAM, and not the bank registers. Uses rax
c816_if_ram macro wide, fast
    lea eax, [rbx - 2]
    cmp eax, 09f00h - 2 - wide
    jb fast
    lea eax, [rbx - 0a000h]
    cmp eax, 02000h - wide
    jb fast
endm

; Writes ecx to RAM at ebx
c816_write_ram macro wide
    mov rax, [rdx].state.breakpoint_ptr
    or dword ptr [rax + rbx * 4], MEMORY_WRITE_VALUE
    if wide
        mov word ptr [rsi + rbx], cx
        or dword ptr [rax + rbx * 4 + 4], MEMORY_WRITE_VALUE
    else
        mov byte ptr [rsi + rbx], cl
    endif
endm

; Writes ecx to ebx, on this cycle of the instruction. Uses rax and rcx
c816_write macro wide, cycle
    local fast, done
    c816_if_ram wide, fast
    mov eax, ecx
    mov ecx, cycle - 1
    if wide
        call c816_write_word
    else
        call memory_write_byte
    endif
    jmp done
fast:
    c816_write_ram wide
done:
endm

; -----------------------------
; The stack
; -----------------------------

; What the debugger is told about anything that's pushed, to r13d: the instruction's address, and the banks. Uses rax
c816_stack_info macro
    mov rax, [rdx].state.debug_pos
    movzx r13d, word ptr [rax].cpu_history.pc
    movzx eax, word ptr [rsi]
    shl eax, 16
    or r13d, eax
endm

; Pushes cl, on this cycle. The stack stays in page 1 in emulation mode, but the instructions the 65816 added can leave it
; until they're done: those give leaves_page, and finish with c816_stack_end. Uses rax, rbx and rcx
c816_push macro cycle, leaves_page
    movzx ebx, word ptr [rbp].cpu_65816.stackpointer
    if c816_e
        mov byte ptr [rsi + rbx], cl
        ifb <leaves_page>
            sub byte ptr [rbp].cpu_65816.stackpointer, 1
        else
            sub word ptr [rbp].cpu_65816.stackpointer, 1
        endif
    else
        c816_write 0, cycle
        sub word ptr [rbp].cpu_65816.stackpointer, 1
    endif
    mov rcx, [rdx].state.stackinfo_ptr
    mov dword ptr [rcx + rbx * 4], r13d
endm

; Pushes di, finishing on this cycle
c816_push_word macro cycle, leaves_page
    mov ecx, edi
    shr ecx, 8
    c816_push cycle - 1, leaves_page
    mov ecx, edi
    c816_push cycle, leaves_page
endm

; Pulls a byte to eax. Leaves its address in ebx
c816_pull macro leaves_page
    if c816_e
        ifb <leaves_page>
            add byte ptr [rbp].cpu_65816.stackpointer, 1
        else
            add word ptr [rbp].cpu_65816.stackpointer, 1
        endif
    else
        add word ptr [rbp].cpu_65816.stackpointer, 1
    endif
    movzx ebx, word ptr [rbp].cpu_65816.stackpointer
    movzx eax, byte ptr [rsi + rbx]
endm

; Pulls a word to eax. Uses rcx
c816_pull_word macro leaves_page
    c816_pull leaves_page
    mov ecx, eax
    c816_pull leaves_page
    shl eax, 8
    or eax, ecx
endm

c816_stack_end macro
    if c816_e
        mov byte ptr [rbp].cpu_65816.stackpointer + 1, 1
    endif
endm

; After a return, if the debugger wanted to know when the address in ebx was pulled
c816_stack_breakpoint macro
    mov rdi, [rdx].state.stackbreakpoint_ptr
    movzx eax, byte ptr [rdi + rbx]
    mov byte ptr [rdi + rbx], 0
    mov dword ptr [rdx].state.stack_breakpoint_hit, eax
endm

; -----------------------------
; Loads and stores
; -----------------------------

c816_do_lda macro
    c816_read c816_a16
    mov c816_a, c816_eax_a
    c816_set_nz c816_a
    c816_end c816_clock + c816_a16
endm

c816_do_ldx macro
    c816_read c816_x16
    mov r9d, eax
    c816_set_nz c816_x
    c816_end c816_clock + c816_x16
endm

c816_do_ldy macro
    c816_read c816_x16
    mov r10d, eax
    c816_set_nz c816_y
    c816_end c816_clock + c816_x16
endm

c816_uses_sta = C816_USE_WRITE
c816_do_sta macro
    mov ecx, r8d
    c816_write c816_a16, c816_clock
    c816_end c816_clock + c816_a16
endm

c816_uses_stx = C816_USE_WRITE
c816_do_stx macro
    mov ecx, r9d
    c816_write c816_x16, c816_clock
    c816_end c816_clock + c816_x16
endm

c816_uses_sty = C816_USE_WRITE
c816_do_sty macro
    mov ecx, r10d
    c816_write c816_x16, c816_clock
    c816_end c816_clock + c816_x16
endm

c816_uses_stz = C816_USE_WRITE
c816_do_stz macro
    xor ecx, ecx
    c816_write c816_a16, c816_clock
    c816_end c816_clock + c816_a16
endm

; -----------------------------
; Logic and arithmetic
; -----------------------------

c816_logic macro operation
    c816_read c816_a16
    operation c816_a, c816_eax_a
    c816_set_nz c816_a
    c816_end c816_clock + c816_a16
endm

c816_do_ora macro
    c816_logic or
endm

c816_do_and macro
    c816_logic and
endm

c816_do_eor macro
    c816_logic xor
endm

; Adds eax to A, with the carry
c816_add macro
    c816_get_carry
    adc c816_a, c816_eax_a
    lahf
    seto cl
    mov r15d, eax
    c816_set_v
    c816_end c816_clock + c816_a16
endm

c816_do_adc macro
    local decimal
    c816_read c816_a16
    test byte ptr [rbp].cpu_65816.register_p, C816_FLAG_D
    jnz decimal
    c816_add
decimal:
    mov ecx, 2 + c816_a16 * 2
    call c816_decimal_add
    c816_end c816_clock + c816_a16
endm

c816_do_sbc macro
    local decimal
    c816_read c816_a16
    test byte ptr [rbp].cpu_65816.register_p, C816_FLAG_D
    jnz decimal
    not eax                                             ; the carry is the opposite of a borrow, so this is an add
    c816_add
decimal:
    mov ecx, 2 + c816_a16 * 2
    call c816_decimal_subtract
    c816_end c816_clock + c816_a16
endm

; The rest of c816_decimal_add and _subtract. Subtracting is adding the opposite of eax, but with each digit that doesn't
; carry being 6 too high, rather than each one over 9 being 6 too low.
c816_decimal macro subtract
    local digit, adjusted, no_carry, byte_result, done
    push r8
    mov ebx, eax                                        ; what's added
    movzx eax, r8w
    mov r13d, r15d                                      ; the carry
    shr r13d, 8
    and r13d, 1
    xor r12d, r12d                                      ; the result, which goes in from the top
    push rcx

digit:
    mov edi, eax
    and edi, 0fh
    mov r15d, ebx
    and r15d, 0fh
    add edi, r15d
    add edi, r13d

    ; V, if this is the last digit: both had the same sign, and the result doesn't. It's from before the 6 is added
    mov r8d, eax
    xor r8d, ebx
    not r8d
    mov r15d, eax
    xor r15d, edi
    and r8d, r15d

    xor r13d, r13d
    if subtract
        cmp edi, 0fh
        ja adjusted
        sub edi, 6
        jmp no_carry
    else
        cmp edi, 9
        jbe adjusted
        add edi, 6
    endif
adjusted:
    cmp edi, 0fh
    seta r13b
no_carry:
    and edi, 0fh
    shr r12d, 4
    shl edi, 12
    or r12d, edi

    shr eax, 4
    shr ebx, 4
    sub ecx, 1
    jnz digit

    pop rax                                             ; how many digits
    mov ecx, r8d
    shr ecx, 3
    and ecx, 1
    pop r8
    c816_set_v

    cmp eax, 2
    je byte_result
    mov r8w, r12w
    test r8w, r8w
    jmp done
byte_result:
    shr r12d, 8
    mov r8b, r12b
    test r8b, r8b
done:
    lahf
    mov r15d, eax
    shl r13d, 8
    or r15d, r13d
    ret
endm

c816_compare macro register, value, wide
    c816_read wide
    cmp register, value
    cmc                                                 ; set if there's no borrow
    lahf
    mov r15d, eax
    c816_end c816_clock + wide
endm

c816_do_cmp macro
    c816_compare c816_a, c816_eax_a, c816_a16
endm

c816_do_cpx macro
    c816_compare c816_x, c816_eax_x, c816_x16
endm

c816_do_cpy macro
    c816_compare c816_y, c816_eax_x, c816_x16
endm

; Z is from A and memory, but N and V are the top bits of memory
c816_do_bit macro
    c816_read c816_a16
    if c816_a16 eq 0
        shl eax, 8                                      ; so the top bits are in the same place
        mov ecx, r8d
        shl ecx, 8
        test ax, cx
    else
        test ax, r8w
    endif
    c816_set_z
    and r15d, not C816_FLAG_N_R15
    mov ecx, eax
    and ecx, C816_FLAG_N_R15
    or r15d, ecx
    shr eax, 14
    mov ecx, eax
    and ecx, 1
    c816_set_v
    c816_end c816_clock + c816_a16
endm

; An immediate only changes Z
c816_do_bit_imm macro
    test c816_a, c816_eax_a
    c816_set_z
    c816_end c816_clock + c816_a16
endm

; -----------------------------
; Read-modify-write, on memory or the accumulator
; -----------------------------

; change is a macro that's given the register to change. It can use rax
c816_modify macro change
    local fast, done
    if c816_is_accumulator
        change c816_a
        c816_end 2
    else
        c816_read c816_a16
        mov edi, eax
        mov ecx, eax
        change c816_ecx_a

        c816_if_ram c816_a16, fast
        mov eax, ecx
        mov ecx, c816_clock + c816_a16
        if c816_e
            call c816_modify_emulation
        elseif c816_a16
            call c816_modify_word
        else
            call c816_modify_byte
        endif
        jmp done
    fast:
        c816_write_ram c816_a16
    done:
        c816_end c816_clock + 2 + c816_a16 * 2
    endif
endm

; the CPU's flags are the 65816's after these
c816_set_nzc macro
    lahf
    mov r15d, eax
endm

c816_change_asl macro register
    add register, register
    c816_set_nzc
endm

c816_change_lsr macro register
    shr register, 1
    c816_set_nzc
endm

c816_change_rol macro register
    c816_get_carry
    adc register, register
    c816_set_nzc
endm

; rcr only sets the carry
c816_change_ror macro register
    c816_get_carry
    rcr register, 1
    setc al
    movzx r15d, al
    shl r15d, 8
    c816_set_nz register
endm

c816_change_inc macro register
    add register, 1
    c816_set_nz register
endm

c816_change_dec macro register
    sub register, 1
    c816_set_nz register
endm

; these set Z from A and memory, before it's changed
c816_change_tsb macro register
    c816_test_z register
    or register, c816_a
endm

c816_change_trb macro register
    c816_test_z register
    mov eax, r8d
    not eax
    and register, c816_eax_a
endm

c816_test_z macro register
    test register, c816_a
    setz al
    movzx eax, al
    shl eax, 14
    and r15d, not C816_FLAG_Z_R15
    or r15d, eax
endm

c816_uses_asl = C816_USE_MODIFY
c816_do_asl macro
    c816_modify c816_change_asl
endm

c816_uses_lsr = C816_USE_MODIFY
c816_do_lsr macro
    c816_modify c816_change_lsr
endm

c816_uses_rol = C816_USE_MODIFY
c816_do_rol macro
    c816_modify c816_change_rol
endm

c816_uses_ror = C816_USE_MODIFY
c816_do_ror macro
    c816_modify c816_change_ror
endm

c816_uses_inc = C816_USE_MODIFY
c816_do_inc macro
    c816_modify c816_change_inc
endm

c816_uses_dec = C816_USE_MODIFY
c816_do_dec macro
    c816_modify c816_change_dec
endm

c816_uses_tsb = C816_USE_MODIFY
c816_do_tsb macro
    c816_modify c816_change_tsb
endm

c816_uses_trb = C816_USE_MODIFY
c816_do_trb macro
    c816_modify c816_change_trb
endm

; -----------------------------
; Registers
; -----------------------------

c816_change_register macro register, amount
    add register, amount
    c816_set_nz register
    c816_end 2
endm

c816_do_inx macro
    c816_change_register c816_x, 1
endm

c816_do_iny macro
    c816_change_register c816_y, 1
endm

c816_do_dex macro
    c816_change_register c816_x, -1
endm

c816_do_dey macro
    c816_change_register c816_y, -1
endm

; Transfers are the size of the register they're to, so an 8 bit A and 16 bit X takes both halves of A
c816_transfer macro to, from
    mov to, from
    c816_set_nz to
    c816_end 2
endm

c816_transfer_index macro to, to_sized, from, from_byte
    if c816_x16
        mov to, from
    else
        movzx to, from_byte
    endif
    c816_set_nz to_sized
    c816_end 2
endm

c816_do_tax macro
    c816_transfer_index r9d, c816_x, r8d, r8b
endm

c816_do_tay macro
    c816_transfer_index r10d, c816_y, r8d, r8b
endm

c816_do_txa macro
    if c816_a16
        c816_transfer r8w, r9w
    else
        c816_transfer r8b, r9b
    endif
endm

c816_do_tya macro
    if c816_a16
        c816_transfer r8w, r10w
    else
        c816_transfer r8b, r10b
    endif
endm

c816_do_txy macro
    c816_transfer c816_y, c816_x
endm

c816_do_tyx macro
    c816_transfer c816_x, c816_y
endm

c816_do_tsx macro
    movzx eax, word ptr [rbp].cpu_65816.stackpointer
    c816_transfer_index r9d, c816_x, eax, al
endm

; the stack pointer only has a low half to set in emulation mode. No flags
c816_do_txs macro
    if c816_e
        mov byte ptr [rbp].cpu_65816.stackpointer, r9b
    else
        mov word ptr [rbp].cpu_65816.stackpointer, r9w
    endif
    c816_end 2
endm

c816_do_tcs macro
    if c816_e
        mov byte ptr [rbp].cpu_65816.stackpointer, r8b
    else
        mov word ptr [rbp].cpu_65816.stackpointer, r8w
    endif
    c816_end 2
endm

; these are 16 bit whatever the size of A
c816_do_tsc macro
    movzx r8d, word ptr [rbp].cpu_65816.stackpointer
    c816_set_nz r8w
    c816_end 2
endm

c816_do_tcd macro
    mov eax, r8d
    c816_set_direct
    c816_set_nz r8w
    c816_end 2
endm

c816_do_tdc macro
    movzx r8d, word ptr [rbp].cpu_65816.register_d
    c816_set_nz r8w
    c816_end 2
endm

c816_do_xba macro
    rol r8w, 8
    c816_set_nz r8b
    c816_end 3
endm

; -----------------------------
; Flag instructions
; -----------------------------

c816_do_clc macro
    and r15d, not C816_FLAG_C_R15
    c816_end 2
endm

c816_do_sec macro
    or r15d, C816_FLAG_C_R15
    c816_end 2
endm

c816_clear_flag macro flag
    and byte ptr [rbp].cpu_65816.register_p, not flag
    c816_end 2
endm

c816_set_flag macro flag
    or byte ptr [rbp].cpu_65816.register_p, flag
    c816_end 2
endm

c816_do_cli macro
    c816_clear_flag C816_FLAG_I
endm

c816_do_sei macro
    c816_set_flag C816_FLAG_I
endm

c816_do_cld macro
    c816_clear_flag C816_FLAG_D
endm

c816_do_sed macro
    c816_set_flag C816_FLAG_D
endm

c816_do_clv macro
    c816_clear_flag C816_FLAG_V
endm

c816_do_rep macro
    c816_status
    movzx ecx, byte ptr [rsi + r11]
    add r11w, 1
    not ecx
    and eax, ecx
    call c816_set_status
    c816_end 3
endm

c816_do_sep macro
    c816_status
    or al, byte ptr [rsi + r11]
    add r11w, 1
    call c816_set_status
    c816_end 3
endm

; Swaps the carry with emulation mode. The register sizes start as 8 bit in native mode, as they were
c816_do_xce macro
    movzx ecx, byte ptr [rbp].cpu_65816.emulation
    c816_get_carry
    setc byte ptr [rbp].cpu_65816.emulation
    and r15d, not C816_FLAG_C_R15
    shl ecx, 8
    or r15d, ecx
    call c816_select_opcodes
    c816_end 2
endm

; -----------------------------
; Pushes and pulls
; -----------------------------

; register is the 32 bit one
c816_push_register macro register, wide
    c816_stack_info
    if wide
        mov edi, register
        c816_push_word 4
    else
        mov ecx, register
        c816_push 3
    endif
    c816_end 3 + wide
endm

c816_do_pha macro
    c816_push_register r8d, c816_a16
endm

c816_do_phx macro
    c816_push_register r9d, c816_x16
endm

c816_do_phy macro
    c816_push_register r10d, c816_x16
endm

c816_do_php macro
    c816_status
    mov edi, eax
    c816_push_register edi, 0
endm

c816_do_phb macro
    movzx edi, byte ptr [rbp].cpu_65816.register_dbr
    c816_push_register edi, 0
endm

c816_do_phk macro
    movzx edi, byte ptr [rbp].cpu_65816.register_pbr
    c816_push_register edi, 0
endm

c816_do_phd macro
    c816_stack_info
    movzx edi, word ptr [rbp].cpu_65816.register_d
    c816_push_word 4, leaves_page
    c816_stack_end
    c816_end 4
endm

c816_do_pea macro
    c816_stack_info
    movzx edi, word ptr [rsi + r11]
    add r11w, 2
    c816_push_word 5, leaves_page
    c816_stack_end
    c816_end 5
endm

c816_do_pei macro
    c816_mode_dp
    c816_pointer
    mov edi, ebx
    c816_stack_info
    c816_push_word 6, leaves_page
    c816_stack_end
    c816_end 6
endm

c816_do_per macro
    c816_stack_info
    movzx edi, word ptr [rsi + r11]
    add r11w, 2
    add edi, r11d
    c816_push_word 6, leaves_page
    c816_stack_end
    c816_end 6
endm

c816_pull_register macro register, sized, wide
    if wide
        c816_pull_word
    else
        c816_pull
    endif
    mov register, eax
    c816_set_nz sized
    c816_end 4 + wide
endm

c816_do_pla macro
    if c816_a16
        c816_pull_register r8d, r8w, 1
    else
        c816_pull
        mov r8b, al
        c816_set_nz r8b
        c816_end 4
    endif
endm

c816_do_plx macro
    c816_pull_register r9d, c816_x, c816_x16
endm

c816_do_ply macro
    c816_pull_register r10d, c816_y, c816_x16
endm

c816_do_plp macro
    c816_pull
    call c816_set_status
    c816_end 4
endm

; it can leave the page as well, unlike phb
c816_do_plb macro
    c816_pull leaves_page
    c816_stack_end
    mov byte ptr [rbp].cpu_65816.register_dbr, al
    c816_set_nz al
    c816_end 4
endm

c816_do_pld macro
    c816_pull_word leaves_page
    c816_stack_end
    c816_set_direct
    c816_set_nz ax
    c816_end 5
endm

; -----------------------------
; Branches
; -----------------------------

; Goes to the operand's offset. In emulation mode it takes another cycle if that's in another page
c816_branch macro
    movsx eax, byte ptr [rsi + r11]
    add r11w, 1
    add eax, r11d
    if c816_e
        mov ecx, eax
        xor ecx, r11d
        and ecx, 0ff00h
        cmp ecx, 1
        sbb r14, -1                                     ; adds 1 unless ecx is 0
    endif
    movzx r11d, ax
    c816_end 3
endm

; if a flag in r15 is set, or isn't
c816_branch_r15 macro flag, if_set
    local not_taken
    test r15d, flag
    if if_set
        jz not_taken
    else
        jnz not_taken
    endif
    c816_branch
not_taken:
    add r11w, 1
    c816_end 2
endm

c816_do_bpl macro
    c816_branch_r15 C816_FLAG_N_R15, 0
endm

c816_do_bmi macro
    c816_branch_r15 C816_FLAG_N_R15, 1
endm

c816_do_bcc macro
    c816_branch_r15 C816_FLAG_C_R15, 0
endm

c816_do_bcs macro
    c816_branch_r15 C816_FLAG_C_R15, 1
endm

c816_do_bne macro
    c816_branch_r15 C816_FLAG_Z_R15, 0
endm

c816_do_beq macro
    c816_branch_r15 C816_FLAG_Z_R15, 1
endm

c816_do_bvc macro
    local not_taken
    test byte ptr [rbp].cpu_65816.register_p, C816_FLAG_V
    jnz not_taken
    c816_branch
not_taken:
    add r11w, 1
    c816_end 2
endm

c816_do_bvs macro
    local not_taken
    test byte ptr [rbp].cpu_65816.register_p, C816_FLAG_V
    jz not_taken
    c816_branch
not_taken:
    add r11w, 1
    c816_end 2
endm

c816_do_bra macro
    c816_branch
endm

c816_do_brl macro
    movzx eax, word ptr [rsi + r11]
    add r11w, 2
    add r11w, ax
    c816_end 4
endm

; -----------------------------
; Jumps, calls and returns
; -----------------------------

c816_do_jmp macro
    movzx r11d, word ptr [rsi + r11]
    c816_end 3
endm

c816_do_jmp_ind macro
    movzx ebx, word ptr [rsi + r11]
    c816_pointer
    mov r11d, ebx
    c816_end 5
endm

c816_do_jmp_indx macro
    movzx ebx, word ptr [rsi + r11]
    add ebx, r9d
    movzx ebx, bx
    c816_pointer
    mov r11d, ebx
    c816_end 6
endm

c816_do_jml macro
    mov al, byte ptr [rsi + r11 + 2]
    mov byte ptr [rbp].cpu_65816.register_pbr, al
    movzx r11d, word ptr [rsi + r11]
    c816_end 4
endm

; jml [abs]
c816_do_jml_ind macro
    movzx ebx, word ptr [rsi + r11]
    lea ecx, [rbx + 2]
    movzx ecx, cx
    mov al, byte ptr [rsi + rcx]
    mov byte ptr [rbp].cpu_65816.register_pbr, al
    c816_pointer
    mov r11d, ebx
    c816_end 6
endm

; The return address is the last byte of the instruction
c816_do_jsr macro
    c816_stack_info
    lea edi, [r11 + 1]
    c816_push_word 6
    movzx r11d, word ptr [rsi + r11]
    c816_end 6
endm

c816_do_jsr_indx macro
    c816_stack_info
    lea edi, [r11 + 1]
    c816_push_word 4, leaves_page
    c816_stack_end
    movzx ebx, word ptr [rsi + r11]
    add ebx, r9d
    movzx ebx, bx
    c816_pointer
    mov r11d, ebx
    c816_end 8
endm

c816_do_jsl macro
    c816_stack_info
    movzx ecx, byte ptr [rbp].cpu_65816.register_pbr
    c816_push 4, leaves_page
    lea edi, [r11 + 2]
    c816_push_word 8, leaves_page
    c816_stack_end
    mov al, byte ptr [rsi + r11 + 2]
    mov byte ptr [rbp].cpu_65816.register_pbr, al
    movzx r11d, word ptr [rsi + r11]
    c816_end 8
endm

c816_do_rts macro
    c816_pull_word
    add eax, 1
    movzx r11d, ax
    c816_stack_breakpoint
    c816_end 6
endm

c816_do_rtl macro
    c816_pull_word leaves_page
    add eax, 1
    movzx r11d, ax
    c816_pull leaves_page
    mov byte ptr [rbp].cpu_65816.register_pbr, al
    c816_stack_end
    c816_stack_breakpoint
    c816_end 6
endm

c816_do_rti macro
    c816_pull
    mov edi, eax
    c816_pull_word
    mov r11d, eax
    if c816_e eq 0
        c816_pull
        mov byte ptr [rbp].cpu_65816.register_pbr, al
    endif
    mov eax, edi
    call c816_set_status
    c816_stack_breakpoint
    c816_end 7 - c816_e
endm

; -----------------------------
; Interrupts
; -----------------------------

; Pushes where it was and goes to the vector, the first in native mode or the second in emulation mode. r13d is the stack
; info, and pc_info what it is for the PC's low byte, if that's different.
c816_interrupt macro native_vector, emulation_vector, is_break, pc_info
    if c816_e eq 0
        movzx ecx, byte ptr [rbp].cpu_65816.register_pbr
        c816_push 3
    endif

    mov ecx, r11d
    shr ecx, 8
    c816_push 4
    ifnb <pc_info>
        mov edi, r13d
        mov r13d, pc_info
    endif
    mov ecx, r11d
    c816_push 5
    ifnb <pc_info>
        mov r13d, edi
    endif

    c816_status
    if c816_e and (is_break eq 0)
        and eax, not C816_FLAG_X                        ; it's the 65C02's B in emulation mode, which says if it was a brk
    endif
    mov ecx, eax
    c816_push 6

    and byte ptr [rbp].cpu_65816.register_p, not C816_FLAG_D
    or byte ptr [rbp].cpu_65816.register_p, C816_FLAG_I
    mov byte ptr [rbp].cpu_65816.register_pbr, 0
    mov byte ptr [rdx].state.cpu_repeating, 0           ; it starts again when the interrupt is done

    call copy_rombank0_to_memory

    mov rdi, [rdx].state.rom_ptr
    if c816_e
        movzx r11d, word ptr [rdi + emulation_vector - 0c000h]
    else
        movzx r11d, word ptr [rdi + native_vector - 0c000h]
    endif
    add r14, 8 - c816_e
endm

; as the 65C02's, the debugger knows it's an interrupt from the stack info
c816_hardware_interrupt macro native_vector, emulation_vector, info
    movzx r12d, word ptr [rsi]                          ; the banks
    shl r12d, 16
    or r12d, 0ffffh
    mov r13d, info
    c816_interrupt native_vector, emulation_vector, 0, r12d
    jmp next_opcode
endm

c816_do_irq macro
    c816_hardware_interrupt 0ffeeh, 0fffeh, 0ffffffffh
endm

c816_do_nmi macro
    c816_hardware_interrupt 0ffeah, 0fffah, 0fffffffeh
endm

; The byte after these is for whatever handles them, so they return to the one after
c816_do_brk macro
    c816_stack_info
    add r11w, 1
    c816_interrupt 0ffe6h, 0fffeh, 1

    cmp dword ptr [rdx].state.brk_causes_stop, 0
    je opcode_done

    mov dword ptr [rdx].state.exit_code, EXIT_BRKHIT
    jmp stop_undrawn
endm

c816_do_cop macro
    c816_stack_info
    add r11w, 1
    c816_interrupt 0ffe4h, 0fff4h, 1
    jmp opcode_done
endm

c816_do_wai macro
    mov byte ptr [rdx].state.cpu_waiting, 1
    c816_end 3
endm

c816_do_stp macro
    add r14, 3
    mov dword ptr [rdx].state.exit_code, EXIT_DEBUGOPCODE
    jmp stop
endm

; -----------------------------
; The rest
; -----------------------------

c816_do_nop macro
    c816_end 2
endm

; does nothing, it's kept for a future CPU
c816_do_wdm macro
    add r11w, 1
    c816_end 2
endm

; Moves a byte, and goes back to do the next until A has counted down past 0. As on the CPU it's the whole instruction each
; time, so an interrupt can be taken between them.
c816_block_move macro step
    local done
    mov al, byte ptr [rsi + r11]                        ; the bank it's to is first
    mov byte ptr [rbp].cpu_65816.register_dbr, al

    mov ebx, r9d
    mov ecx, 3
    call memory_read_byte
    mov ebx, r10d
    mov ecx, 4
    call memory_write_byte

    add c816_x, step
    add c816_y, step
    add r14, 7

    sub r8w, 1
    jc done

    sub r11w, 1
    mov byte ptr [rdx].state.cpu_repeating, 1
    mov rax, [rdx].state.debug_pos                      ; use the same history entry, so there's one for the whole move
    sub rax, [rdx].state.history_ptr
    mov [rdx].state.history_pos, rax
    jmp opcode_done

done:
    add r11w, 2
    mov byte ptr [rdx].state.cpu_repeating, 0
    jmp opcode_done
endm

c816_do_mvn macro
    c816_block_move 1
endm

c816_do_mvp macro
    c816_block_move -1
endm
