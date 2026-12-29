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

; The 65C02: everything only it needs. Its registers are in Cpu_65c02_State.asm, and Cpu.asm has what a CPU has to provide.

include Cpu_65c02_State.asm

; -----------------------------
; Flags
; -----------------------------

c02_read_flags_rax macro
    mov eax, r15d	; move flags to rax
    sahf			; set eflags
endm

c02_write_flags_r15 macro
    lahf			; move new flags to rax
    mov r15d, eax	; store
endm

; we dont use stc, as its actually slower!
c02_write_flags_r15_preservecarry macro
    lahf						; move new flags to rax
    and r15d, 0100h				; preserve carry		
    or r15d, eax				; store flags over (carry is always clear)
endm

c02_write_flags_r15_setnegative macro
    lahf						; move new flags to rax
    or eax, 1000000000000000b	; set negative flag
    mov r15d, eax				; store
endm

; The status register (P) as it's pushed, without B. Uses rbx. It's worked out for every instruction, for the history, so
; there are no branches: the flags in the state are only ever 0 or 1
c02_set_status_register_al macro
    mov eax, r15d
    shr eax, 8                                      ; NZ     C
    mov ebx, eax
    and eax, 10000001b                              ; N and C are where they should be
    shr ebx, 5
    and ebx, 00000010b                              ; Z
    lea eax, [rax + rbx + 00100000b]                ; and the bit that's always set
    movzx ebx, byte ptr [rbp].cpu_65c02.flags_overflow
    shl ebx, 6
    or eax, ebx
    movzx ebx, byte ptr [rbp].cpu_65c02.flags_decimal
    lea eax, [rax + rbx * 8]
    movzx ebx, byte ptr [rbp].cpu_65c02.flags_interruptDisable
    lea eax, [rax + rbx * 4]
endm

; Pulls P off the stack, and sets the flags from it. Leaves the stack pointer in rbx if preservebx is 1, otherwise it's stored
c02_get_status_register macro preservebx
    movzx rbx, word ptr [rbp].cpu_65c02.stackpointer	; Get stack pointer
    add bl, 1							; Decrement stack pointer
    movzx rax, byte ptr [rsi+rbx]			; Get status from stack
    
    xor r15w, r15w

if preservebx eq 1
    push rbx
else
    mov byte ptr [rbp].cpu_65c02.stackpointer, bl
endif

    ; carry
    bt ax, 0
    jnc no_carry
    ;                |
    or r15w, 0000000100000000b
no_carry:

    ; zero
    bt ax, 1
    jnc no_zero
    ;                |
    or r15w, 0100000000000000b
no_zero:

    ; negative
    bt ax, 7
    jnc no_negative
    ;                |
    or r15w, 1000000000000000b
no_negative:

    ; interrupt disable
    bt ax, 2
    setc bl
    mov byte ptr [rbp].cpu_65c02.flags_interruptDisable, bl

    ; overflow
    bt ax, 6
    setc bl
    mov byte ptr [rbp].cpu_65c02.flags_overflow, bl

    ; break
    ;bt ax, 4
    ;setc bl
    ;mov byte ptr [rbp].cpu_65c02.flags_break, bl

    ; decimal
    bt ax, 3
    setc bl
    mov byte ptr [rbp].cpu_65c02.flags_decimal, bl

if preservebx eq 1
    pop rbx
endif

endm

; -----------------------------
; Read Memory
; -----------------------------

c02_read_zp_rbx macro
    movzx rbx, byte ptr [rsi+r11]	; Get 8bit value in memory.
endm

c02_read_zpx_rbx macro
    movzx rbx, byte ptr [rsi+r11]	; Get 8bit value in memory.
    add bl, r9b			; Add X
endm

c02_read_zpy_rbx macro
    movzx rbx, byte ptr [rsi+r11]	; Get 8bit value in memory.
    add bl, r10b		; Add Y
endm

c02_read_abs_rbx macro check_allvera
    movzx rbx, word ptr [rsi+r11]	; Get 16bit value in memory.
    check_vera_access
endm

c02_read_absx_rbx macro check_allvera
    movzx rbx, word ptr [rsi+r11]	; Get 16bit value in memory.
    add bx, r9w			; Add X
    check_vera_access check_allvera
endm

c02_read_absx_rbx_doubleread_onboundary macro check_allvera, read_nopenalty, read_penalty
    local no_overflow
    mov ecx, read_nopenalty
    movzx rbx, word ptr [rsi+r11]	; Get 16bit value in memory.
    add bl, r9b			; Add X
    jnc no_overflow
    add bh, 1			; Add high bit
    mov ecx, read_penalty
no_overflow:
    check_vera_access check_allvera
endm

c02_read_absx_rbx_pagepenalty macro
    local no_overflow
    movzx rbx, word ptr [rsi+r11]	; Get 16bit value in memory.
    add bl, r9b			; Add X
    jnc no_overflow
    add bh, 1			; Add high bit
    add r14, 1			; Add cycle penatly
no_overflow:
    check_vera_access 0
endm

c02_read_absy_rbx macro check_allvera
    movzx rbx, word ptr [rsi+r11]	; Get 16bit value in memory.
    add bx, r10w		; Add Y
    check_vera_access check_allvera
endm

c02_read_absy_rbx_doubleread_onboundary macro check_allvera, read_nopenalty, read_penalty
    local no_overflow
    mov ecx, read_nopenalty
    movzx rbx, word ptr [rsi+r11]	; Get 16bit value in memory.
    add bl, r10b		; Add Y
    jnc no_overflow
    add bh, 1			; Add high bit
    mov ecx, read_penalty
no_overflow:
    check_vera_access check_allvera
endm

c02_read_absy_rbx_pagepenalty macro
    local no_overflow
    movzx rbx, word ptr [rsi+r11]	; Get 16bit value in memory.
    add bl, r10b		; Add Y
    jnc no_overflow
    add bh, 1			; Add high bit
    add r14, 1			; Add cycle penatly
no_overflow:
    check_vera_access 0
endm

c02_read_indx_rbx macro check_allvera
    movzx rbx, byte ptr [rsi+r11]	; Address in ZP
    add bl, r9b			            ; Add on X. Byte operation so it wraps.

    movzx r12, byte ptr [rsi+rbx]	; Address at location - low byte
    inc bl                          ; next byte that wraps
    movzx rbx, byte ptr [rsi+rbx]   ; Address at location - high byte
    shl rbx, 8
    or rbx, r12

    check_vera_access check_allvera
endm

;read_ind_rbx macro check_allvera
    ;movzx rbx, word ptr [rsi+r11]	; Get 16bit value in memory.
    ;check_vera_access check_allvera	; Get value its pointing at
    ;push r11
    ;mov r11w, bx					; reads use r11, so save and copy value

    ;check_vera_access check_allvera
    ;pop r11
;endm

c02_read_indy_rbx_pagepenalty macro
    local no_overflow
    movzx rbx, byte ptr [rsi+r11]	; Address in ZP

    movzx r12, byte ptr [rsi+rbx]	; Address at location - low byte
    inc bl                          ; next byte that wraps
    movzx rbx, byte ptr [rsi+rbx]   ; Address at location - high byte
    shl rbx, 8
    or rbx, r12

    add bl, r10b		; Add Y to the lower address byte
    jnc no_overflow
    add bh, 1			; Inc higher address byte
    add r14, 1			; Add clock cycle
    clc

no_overflow:
    check_vera_access 0
endm

c02_read_indy_rbx macro check_allvera
    local no_overflow
    movzx rbx, byte ptr [rsi+r11]	; Address in ZP

    movzx r12, byte ptr [rsi+rbx]	; Address at location - low byte
    inc bl                          ; next byte that wraps
    movzx rbx, byte ptr [rsi+rbx]   ; Address at location - high byte
    shl rbx, 8
    or rbx, r12

    add bx, r10w		            ; Add Y to the address
    check_vera_access check_allvera
endm

c02_read_indzp_rbx macro check_allvera
    movzx rbx, byte ptr [rsi+r11]	; Address in ZP

    movzx r12, byte ptr [rsi+rbx]	; Address at location - low byte
    inc bl                          ; next byte that wraps
    movzx rbx, byte ptr [rsi+rbx]   ; Address at location - high byte
    shl rbx, 8
    or rbx, r12

    check_vera_access check_allvera
endm

; -----------------------------
; What the main loop calls, see Cpu.asm
; -----------------------------

cpu_65c02_select proc
    lea rax, [cpu_65c02_load]
    mov [rdx].state.cpu_load, rax
    lea rax, [cpu_65c02_save]
    mov [rdx].state.cpu_save, rax
    lea rax, [cpu_65c02_step]
    mov [rdx].state.cpu_step, rax
    lea rax, [cpu_65c02_irq]
    mov [rdx].state.cpu_irq, rax
    lea rax, [cpu_65c02_nmi]
    mov [rdx].state.cpu_nmi, rax
    ret
cpu_65c02_select endp

; registers from the state. The shared code loads the clock
cpu_65c02_load proc
    movzx r8, byte ptr [rbp].cpu_65c02.register_a		; a
    movzx r9, byte ptr [rbp].cpu_65c02.register_x		; x
    movzx r10, byte ptr [rbp].cpu_65c02.register_y		; y
    movzx r11, word ptr [rbp].cpu_65c02.register_pc		; PC

    xor r15, r15 ; clear flags register

    mov al, byte ptr [rbp].cpu_65c02.flags_carry
    test al, al
    jz no_carry
    ;       NZ A P C
    or r15, 0000000100000000b
no_carry:

    mov al, byte ptr [rbp].cpu_65c02.flags_zero
    test al, al
    jz no_zero
    ;       NZ A P C
    or r15, 0100000000000000b
no_zero:

    mov al, byte ptr [rbp].cpu_65c02.flags_negative
    test al, al
    jz no_negative
    ;       NZ A P C
    or r15, 1000000000000000b
no_negative:

    ret
cpu_65c02_load endp

; registers back to the state. The stack pointer and the other flags are only ever kept there
cpu_65c02_save proc
    mov	byte ptr [rbp].cpu_65c02.register_a, r8b			; a
    mov	byte ptr [rbp].cpu_65c02.register_x, r9b			; x
    mov	byte ptr [rbp].cpu_65c02.register_y, r10b			; y
    mov	word ptr [rbp].cpu_65c02.register_pc, r11w			; PC

    ; r15 is as lahf leaves it: N is bit 15, Z is bit 14 and C is bit 8
    bt r15d, 8
    setc byte ptr [rbp].cpu_65c02.flags_carry
    bt r15d, 6+8
    setc byte ptr [rbp].cpu_65c02.flags_zero
    bt r15d, 7+8
    setc byte ptr [rbp].cpu_65c02.flags_negative

    ret
cpu_65c02_save endp

; Runs the instruction at the PC. rdi is its history entry, which the loop has started: add the instruction and registers.
; Jumped to, as are the opcodes, which finish with jmp opcode_done.
align 16
cpu_65c02_step proc
    mov rax, qword ptr [rdx].state.breakpoint_ptr
    or dword ptr [rax + r11 * 4], MEMORY_EXECUTION

    mov ax, word ptr [rsi + r11 + 1]
    mov word ptr [rdi].cpu_history.params, ax

    mov byte ptr [rdi].cpu_history.reg_a, r8b
    mov byte ptr [rdi].cpu_history.reg_x, r9b
    mov byte ptr [rdi].cpu_history.reg_y, r10b

    c02_set_status_register_al

    movzx ebx, byte ptr [rbp].cpu_65c02.flags_break
    shl ebx, 4
    or eax, ebx
    mov byte ptr [rdi].cpu_history.flags, al

    mov al, byte ptr [rbp].cpu_65c02.stackpointer
    mov byte ptr [rdi].cpu_history.reg_sp, al

    movzx rbx, byte ptr [rsi+r11]	; Get opcode
    mov byte ptr [rdi].cpu_history.opcode, bl

    add r11w, 1						; PC+1

    ; Jump table
    lea rax, [c02_instructions_table]				; start of jump table
    add rax, [rax + rbx * 8]
    clc                                         ; todo: move this to the instruction macros?
    jmp rax                                     ; jump to opcode
cpu_65c02_step endp

; An interrupt is waiting to be taken, unless they're disabled. rcx is cpu_waiting
cpu_65c02_irq proc
    movzx rax, byte ptr [rbp].cpu_65c02.flags_interruptDisable
    test rax, rax
    jnz interupt_disabled


    mov rax, r11						; Get PC as the return address (to put address on the stack -- different to JSR)

    movzx rbx, word ptr [rbp].cpu_65c02.stackpointer	; Get stack pointer
    mov rdi, qword ptr [rdx].state.stackinfo_ptr

    mov [rsi+rbx], ah					; Put PC High byte on stack
    mov dword ptr [rdi + rbx * 4], 0ffffffffh
    dec bl								; Move stack pointer on (done twice for wrapping)

    mov [rsi+rbx], al					; Put PC Low byte on stack

    mov ax, word ptr [rsi]
    shl eax, 16
    or eax, 0ffffh
    mov dword ptr [rdi + rbx * 4], eax   ; has the ram and rom banks.
    dec bl								; Move stack pointer on

    push bx
    c02_set_status_register_al
    pop bx
    and al, 11101111b					; dont set B

    mov [rsi+rbx], al					; Put P on stack
    mov dword ptr [rdi + rbx * 4], 0ffffffffh
    dec bl								; Move stack pointer on

    mov byte ptr [rbp].cpu_65c02.stackpointer, bl	; Store stack pointer
    mov byte ptr [rbp].cpu_65c02.flags_decimal, 0	; clear decimal flag
    mov byte ptr [rbp].cpu_65c02.flags_interruptDisable, 1 ; set interrupt Disable to true, gets reverted at the rti

    ;
    ; Copy rom bank 0 to ram
    ;
    call copy_rombank0_to_memory

    mov rdi, [rdx].state.rom_ptr
    mov r11w, word ptr [rdi + 03ffeh] ; get address at $fffe of rom 0.

    add r14, 7							; Clock 

    jmp next_opcode

interupt_disabled:
    test rcx, rcx						; check if we're waiting
    jz next_opcode
    
cpu_waiting:
    xor rcx, rcx						; clear waiting
    mov byte ptr [rdx].state.cpu_waiting, 0
    add r14, 1							; Clock 
    jmp next_opcode
cpu_65c02_irq endp

; NMI has gone from 0 to 1
cpu_65c02_nmi proc
    mov byte ptr [rdx].state.cpu_waiting, 0	; always clear waiting, but still jump to the vector

    mov rax, r11						; Get PC as the return address (to put address on the stack -- different to JSR)

    movzx rbx, word ptr [rbp].cpu_65c02.stackpointer	; Get stack pointer
    mov rdi, qword ptr [rdx].state.stackinfo_ptr

    mov [rsi+rbx], ah					; Put PC High byte on stack
    mov dword ptr [rdi + rbx * 4], 0fffffffeh
    dec bl								; Move stack pointer on (done twice for wrapping)
    mov [rsi+rbx], al					; Put PC Low byte on stack

    mov ax, word ptr [rsi]
    shl eax, 16
    or eax, 0ffffh
    mov dword ptr [rdi + rbx * 4], eax   ; has the ram and rom banks.

    dec bl								; Move stack pointer on
    
    push bx
    c02_set_status_register_al
    pop bx
    and al, 11101111b					; dont set B

    mov [rsi+rbx], al					; Put P on stack
    mov dword ptr [rdi + rbx * 4], 0fffffffeh
    dec bl								; Move stack pointer on (done twice for wrapping)

    mov byte ptr [rbp].cpu_65c02.stackpointer, bl	; Store stack pointer
    mov byte ptr [rbp].cpu_65c02.flags_decimal, 0	; the 65c02 clears decimal on nmi too
    mov byte ptr [rbp].cpu_65c02.flags_interruptDisable, 1 ; set interrupt Disable to true, gets reverted at the rti

    ;
    ; Copy rom bank 0 to ram
    ;
    call copy_rombank0_to_memory

    mov rdi, [rdx].state.rom_ptr
    mov r11w, word ptr [rdi + 03ffah] ; get address at $fffa of current rom

    add r14, 7							; Clock 

    jmp next_opcode

cpu_65c02_nmi endp

; -----------------------------
; Op Codes
; -----------------------------
; No need to increment PC for opcode


; -----------------------------
; LDA
; -----------------------------

c02_lda_body_end macro checkvera, clock, pc
    test r8b, r8b
    lahf
    and r15w, 0100h			; preserve carry		
    or r15w, ax				; store flags over (carry is always clear)

    add r14, clock
    add r11w, pc

    jmp opcode_done
endm

c02_lda_body macro checkvera, clock, pc

    if checkvera eq 1
        mov [rdx].state.memory_read, ebx
        movzx eax, byte ptr [rsi+rbx]
        mov dword ptr [rdx].state.vram_data, eax 

        step_vera_read checkvera, clock             ; might not return, can change the value on data ports

        mov r8d, dword ptr [rdx].state.vram_data
    endif

    if checkvera eq 0
        mov [rdx].state.memory_read, ebx
        mov r8b, [rsi+rbx]
    endif

    c02_lda_body_end checkvera, clock, pc
endm

c02_xA9_lda_imm PROC
    mov	r8b, [rsi+r11]
    c02_lda_body_end 0, 2, 1
c02_xA9_lda_imm ENDP

c02_xA5_lda_zp PROC
    c02_read_zp_rbx
    c02_lda_body 0, 3, 1
c02_xA5_lda_zp ENDP

c02_xB5_lda_zpx PROC
    c02_read_zpx_rbx
    c02_lda_body 0, 4, 1
c02_xB5_lda_zpx endp

c02_xAD_lda_abs proc
    c02_read_abs_rbx 0
    c02_lda_body 1, 4, 2
c02_xAD_lda_abs endp

c02_xBD_lda_absx proc
    c02_read_absx_rbx_pagepenalty
    c02_lda_body 1, 4, 2
c02_xBD_lda_absx endp

c02_xB9_lda_absy proc
    c02_read_absy_rbx_pagepenalty
    c02_lda_body 1, 4, 2
c02_xB9_lda_absy endp

c02_xA1_lda_indx proc
    c02_read_indx_rbx 0
    c02_lda_body 1 ,6, 1
c02_xA1_lda_indx endp

c02_xB1_lda_indy proc
    c02_read_indy_rbx_pagepenalty
    c02_lda_body 1, 5, 1
c02_xB1_lda_indy endp

c02_xB2_lda_indzp proc
    c02_read_indzp_rbx 0
    c02_lda_body 1, 5, 1
c02_xB2_lda_indzp endp


; -----------------------------
; LDX
; -----------------------------

c02_ldx_body_end macro checkvera, clock, pc

    test r9b, r9b
    c02_write_flags_r15_preservecarry

    add r14, clock
    add r11w, pc

    jmp opcode_done
endm

c02_ldx_body macro checkvera, clock, pc
    if checkvera eq 1
        mov [rdx].state.memory_read, ebx  
        movzx eax, byte ptr [rsi+rbx]
        mov dword ptr [rdx].state.vram_data, eax 

        step_vera_read checkvera, clock

        mov r9d, dword ptr [rdx].state.vram_data
    endif

    if checkvera eq 0
        mov [rdx].state.memory_read, ebx  
        mov r9b, [rsi+rbx]
    endif

    c02_ldx_body_end checkvera, clock, pc
endm

c02_xA2_ldx_imm PROC
    mov	r9b, [rsi+r11]
    c02_ldx_body_end 0, 2, 1
c02_xA2_ldx_imm ENDP

c02_xA6_ldx_zp PROC
    c02_read_zp_rbx
    c02_ldx_body 0, 3, 1
c02_xA6_ldx_zp  ENDP

c02_xB6_ldx_zpy PROC
    c02_read_zpy_rbx
    c02_ldx_body 0, 4, 1
c02_xB6_ldx_zpy endp

c02_xAE_ldx_abs proc
    c02_read_abs_rbx 0
    c02_ldx_body 1, 4, 2
c02_xAE_ldx_abs endp

c02_xBE_ldx_absy proc
    c02_read_absy_rbx_pagepenalty
    c02_ldx_body 1, 4, 2
c02_xBE_ldx_absy endp

; -----------------------------
; LDY
; -----------------------------

c02_ldy_body_end macro checkvera, clock, pc
    test r10b, r10b
    c02_write_flags_r15_preservecarry

    add r14, clock
    add r11w, pc

    jmp opcode_done
endm

c02_ldy_body macro checkvera, clock, pc

    if checkvera eq 1
        mov [rdx].state.memory_read, ebx
        movzx eax, byte ptr [rsi+rbx]
        mov dword ptr [rdx].state.vram_data, eax 

        step_vera_read checkvera, clock

        mov r10d, dword ptr [rdx].state.vram_data
    endif

    if checkvera eq 0
        mov [rdx].state.memory_read, ebx 
        mov r10b, [rsi+rbx]
    endif

    c02_ldy_body_end checkvera, clock, pc
endm

c02_xA0_ldy_imm PROC
    mov	r10b, [rsi+r11]
    c02_ldy_body_end 0, 2, 1
c02_xA0_ldy_imm ENDP

c02_xA4_ldy_zp PROC
    c02_read_zp_rbx
    c02_ldy_body 0, 3, 1
c02_xA4_ldy_zp  ENDP

c02_xB4_ldy_zpx PROC
    c02_read_zpx_rbx
    c02_ldy_body 0, 4, 1
c02_xB4_ldy_zpx endp

c02_xAC_ldy_abs proc
    c02_read_abs_rbx 0
    c02_ldy_body 1, 4, 2
c02_xAC_ldy_abs endp

c02_xBC_ldy_absx proc
    c02_read_absx_rbx_pagepenalty
    c02_ldy_body 1, 4, 2
c02_xBC_ldy_absx endp


; -----------------------------
; STA
; -----------------------------

c02_sta_body macro checkvera, checkreadonly, clock, pc

    pre_write_check checkreadonly, clock

    mov [rdx].state.memory_write, ebx
    mov byte ptr [rsi + rbx], r8b
    step_io_write checkvera, pc

skip:
    add r14, clock
    add r11w, pc			; add on PC

    jmp opcode_done
endm

c02_x85_sta_zp proc	
    c02_read_zp_rbx
    c02_sta_body 0, 0, 3, 1
c02_x85_sta_zp endp

c02_x95_sta_zpx proc
    c02_read_zpx_rbx
    c02_sta_body 0, 0, 4, 1
c02_x95_sta_zpx endp

c02_x8D_sta_abs proc
    c02_read_abs_rbx 1
    c02_sta_body 1, 1, 4, 2
c02_x8D_sta_abs endp

c02_x9D_sta_absx proc
    ; need to check if X crosses a boundary, if not step any read on
    ; sta $abcd, x is RW when X doesn't cross
    ; sta $abcd, x is W when id does
    c02_read_absx_rbx_doubleread_onboundary 1, 1, 0   ; sets ecx for the boundary penalty
    test ecx, ecx
    jnz c02_x9D_sta_absx_read_write
    c02_sta_body 1, 1, 5, 2
c02_x9D_sta_absx endp

c02_x9D_sta_absx_read_write proc
    pre_write_check 1, 5

    mov byte ptr [rsi+rbx], r8b
    mov [rdx].state.memory_write, ebx

    step_io_readwrite 1, 2

skip:
    add r14, 5
    add r11w, 2			; add on PC

    jmp opcode_done
c02_x9D_sta_absx_read_write endp

c02_x99_sta_absy proc
    ; need to check if Y crosses a boundary, if not step any read on
    ; sta $abcd, y is RW when Y doesn't cross
    ; sta $abcd, y is W when id does
    c02_read_absy_rbx_doubleread_onboundary 1, 1, 0
    test ecx, ecx
    jnz c02_x99_sta_absy_read_write
    c02_sta_body 1, 1, 5, 2
c02_x99_sta_absy endp

c02_x99_sta_absy_read_write proc
    pre_write_check 1, 5

    mov byte ptr [rsi+rbx], r8b
    mov [rdx].state.memory_write, ebx

    step_io_readwrite 1, 2

skip:
    add r14, 5
    add r11w, 2			; add on PC

    jmp opcode_done
c02_x99_sta_absy_read_write endp

c02_x81_sta_indx proc
    c02_read_indx_rbx 1
    c02_sta_body 1, 1, 6, 1
c02_x81_sta_indx endp

c02_x91_sta_indy proc
    c02_read_indy_rbx 1
    c02_sta_body 1, 1, 6, 1
c02_x91_sta_indy endp

c02_x92_sta_indzp proc
    c02_read_indzp_rbx 1
    c02_sta_body 1, 1, 5, 1
c02_x92_sta_indzp endp

;
; STX
;

c02_stx_body macro checkvera, checkreadonly, clock, pc
    pre_write_check checkreadonly, clock

    mov [rdx].state.memory_write, ebx
    mov byte ptr [rsi+rbx], r9b

    step_io_write checkvera, pc

    
skip:
    add r14, clock
    add r11w, pc			; add on PC

    jmp opcode_done
endm

c02_x86_stx_zp proc
    c02_read_zp_rbx
    c02_stx_body 0, 0, 3, 1
c02_x86_stx_zp endp

c02_x96_stx_zpy proc
    c02_read_zpy_rbx
    c02_stx_body 0, 0, 4, 1
c02_x96_stx_zpy endp

c02_x8E_stx_abs proc
    c02_read_abs_rbx 1
    c02_stx_body 1, 1, 4, 2
c02_x8E_stx_abs endp

;
; STY
;

c02_sty_body macro checkvera, checkreadonly, clock, pc
    pre_write_check checkreadonly, clock

    mov [rdx].state.memory_write, ebx
    mov byte ptr [rsi+rbx], r10b

    step_io_write checkvera, pc
    
skip:
    add r14, clock
    add r11w, pc			; add on PC

    jmp opcode_done
endm

c02_x84_sty_zp proc
    c02_read_zp_rbx
    c02_sty_body 0, 0, 3, 1
c02_x84_sty_zp endp

c02_x94_sty_zpx proc
    c02_read_zpx_rbx
    c02_sty_body 0, 0, 4, 1
c02_x94_sty_zpx endp

c02_x8C_sty_abs proc
    c02_read_abs_rbx 1
    c02_sty_body 1, 1, 4, 2
c02_x8C_sty_abs endp

;
; STZ
;

c02_stz_body macro checkvera, checkreadonly, clock, pc
    pre_write_check checkreadonly, clock

    mov [rdx].state.memory_write, ebx
    mov byte ptr [rsi+rbx], 0

    step_io_write checkvera, pc

skip:
    add r14, clock
    add r11w, pc			; add on PC

    jmp opcode_done
endm

c02_x64_stz_zp proc
    c02_read_zp_rbx
    c02_stz_body 0, 0, 3, 1
c02_x64_stz_zp endp

c02_x74_stz_zpx proc
    c02_read_zpx_rbx
    c02_stz_body 0, 0, 4, 1
c02_x74_stz_zpx endp

c02_x9C_stz_abs proc
    c02_read_abs_rbx 1
    c02_stz_body 1, 1, 4, 2
c02_x9C_stz_abs endp

c02_x9E_stz_absx proc
    c02_read_absx_rbx_doubleread_onboundary 1, 1, 0
    test ecx, ecx
    jnz c02_x9E_stz_absx_read_write
    c02_stz_body 1, 1, 5, 2
c02_x9E_stz_absx endp

c02_x9E_stz_absx_read_write proc
    pre_write_check 1, 5

    mov byte ptr [rsi+rbx], 0
    mov [rdx].state.memory_write, ebx

    step_io_readwrite 1, 2

skip:
    add r14, 5
    add r11w, 2			; add on PC

    jmp opcode_done
c02_x9E_stz_absx_read_write endp

;
; INC\DEC
;

c02_inc_body macro checkvera, checkreadonly, clock, pc, saveecx
    if checkvera eq 1
        if saveecx eq 1
            push rcx
        endif
    endif

    pre_write_check checkreadonly, clock

    clc
    inc byte ptr [rsi+rbx]

    c02_write_flags_r15_preservecarry

    mov [rdx].state.memory_read, ebx
    mov [rdx].state.memory_write, ebx

    if checkvera eq 1
        if saveecx eq 1
            pop rcx
        endif
        if saveecx eq 0
            mov ecx, 1
        endif
    endif

    step_io_readwrite checkvera, pc ; also does bank switching

    add r14, clock
    add r11w, pc			; add on PC

    jmp opcode_done

skip:
    if saveecx eq 1
        pop rcx
    endif

    movzx r12d, byte ptr [rsi+rbx]	; rom, so no write but the flags still change
    clc
    inc r12b
    c02_write_flags_r15_preservecarry

    add r14, clock
    add r11w, pc			; add on PC

    jmp opcode_done
endm

c02_dec_body macro checkvera, checkreadonly, clock, pc, saveecx
    if checkvera eq 1
        if saveecx eq 1
            push rcx
        endif
    endif
    
    pre_write_check checkreadonly, clock

    clc
    dec byte ptr [rsi+rbx]

    c02_write_flags_r15_preservecarry

    mov [rdx].state.memory_read, ebx
    mov [rdx].state.memory_write, ebx

    if checkvera eq 1
        if saveecx eq 1
            pop rcx
        endif
        if saveecx eq 0
            mov ecx, 1
        endif

    endif
    step_io_readwrite checkvera, pc ; also does bank switching

    add r14, clock
    add r11w, pc			; add on PC

    jmp opcode_done

skip:
    if checkvera eq 1
        if saveecx eq 1
            pop rcx
        endif
    endif

    movzx r12d, byte ptr [rsi+rbx]	; rom, so no write but the flags still change
    clc
    dec r12b
    c02_write_flags_r15_preservecarry

    add r14, clock
    add r11w, pc			; add on PC

    jmp opcode_done
endm

c02_x1A_inc_a proc
    inc r8b
    c02_write_flags_r15_preservecarry

    add r14, 2
    jmp opcode_done
c02_x1A_inc_a endp

c02_x3A_dec_a proc
    dec r8b
    c02_write_flags_r15_preservecarry

    add r14, 2
    jmp opcode_done
c02_x3A_dec_a endp


c02_xEE_inc_abs proc
    c02_read_abs_rbx 0
    c02_inc_body 1, 1, 6, 2, 0
c02_xEE_inc_abs endp

c02_xCE_dec_abs proc
    c02_read_abs_rbx 0
    c02_dec_body 1, 1, 6, 2, 0
c02_xCE_dec_abs endp


c02_xFE_inc_absx proc
    c02_read_absx_rbx_doubleread_onboundary 0, 2, 1
    c02_inc_body 1, 1, 7, 2, 1
c02_xFE_inc_absx endp

c02_xDE_dec_absx proc
    c02_read_absx_rbx_doubleread_onboundary 0, 2, 1
    c02_dec_body 1, 1, 7, 2, 1
c02_xDE_dec_absx endp


c02_xE6_inc_zp proc
    c02_read_zp_rbx
    c02_inc_body 0, 0, 5, 1, 0
c02_xE6_inc_zp endp

c02_xC6_dec_zp proc
    c02_read_zp_rbx
    c02_dec_body 0, 0, 5, 1, 0
c02_xC6_dec_zp endp


c02_xF6_inc_zpx proc
    c02_read_zpx_rbx
    c02_inc_body 0, 0, 6, 1, 0
c02_xF6_inc_zpx endp

c02_xD6_dec_zpx proc
    c02_read_zpx_rbx
    c02_dec_body 0, 0, 6, 1
c02_xD6_dec_zpx endp

;
; INX\DEX
;

c02_xE8_inx proc
    inc r9b
    c02_write_flags_r15_preservecarry

    add r14, 2
    jmp opcode_done
c02_xE8_inx endp

c02_xCA_dex proc

    dec r9b
    c02_write_flags_r15_preservecarry

    add r14, 2
    jmp opcode_done
c02_xCA_dex endp

;
; INY\DEY
;

c02_xC8_iny proc
    inc r10b
    c02_write_flags_r15_preservecarry

    add r14, 2
    jmp opcode_done
c02_xC8_iny endp

c02_x88_dey proc
    dec r10b
    c02_write_flags_r15_preservecarry

    add r14, 2
    jmp opcode_done
c02_x88_dey endp

;
; Register Transfer
;

c02_xAA_tax proc
    add r14, 2
    mov	r9, r8		; A -> X

    test r9b, r9b
    c02_write_flags_r15_preservecarry

    jmp opcode_done
c02_xAA_tax endp

c02_x8A_txa proc
    add r14, 2
    mov	r8, r9		; X -> A

    test r8b, r8b
    c02_write_flags_r15_preservecarry

    jmp opcode_done
c02_x8A_txa endp

c02_xA8_tay proc
    add r14, 2
    mov	r10, r8		; A -> Y

    test r10b, r10b
    c02_write_flags_r15_preservecarry

    jmp opcode_done
c02_xA8_tay endp

c02_x98_tya proc
    add r14, 2
    mov	r8, r10		; Y -> A

    test r8b, r8b
    c02_write_flags_r15_preservecarry

    jmp opcode_done
c02_x98_tya endp

;
; Shifts
;

;
; ASL
;

c02_asl_body macro checkreadonly, checkvera, clock, pc
    pre_write_check checkreadonly, clock

    c02_read_flags_rax
    sal byte ptr [rsi+rbx],1		; shift

    c02_write_flags_r15	

    mov [rdx].state.memory_read, ebx
    mov [rdx].state.memory_write, ebx
    
    if checkvera eq 1
        mov ecx, 1

        step_io_readwrite 1, pc
    else
        check_bank_switch			; zero page, so $00 and $01
    endif

    add r11w, pc					; move PC on
    add r14, clock					; Clock

    jmp opcode_done	

if checkreadonly eq 1
skip:

    c02_read_flags_rax
    movzx r12, byte ptr [rsi+rbx]
    sal r12b, 1						; shift

    c02_write_flags_r15	

    add r11w, pc					; move PC on
    add r14, clock					; Clock

    jmp opcode_done	
endif
endm

c02_x0A_asl_a proc
    c02_read_flags_rax
    sal r8b, 1		; shift
    c02_write_flags_r15

    add r14, 2		; Clock

    jmp opcode_done	
c02_x0A_asl_a endp

; ASL ABS and ABS, X do a Read, Step, Write, so need to accomodate that if a IO region is addressed
c02_x0E_asl_abs proc
    c02_read_abs_rbx 1
    c02_asl_body 1, 1, 6, 2
c02_x0E_asl_abs endp

c02_x1E_asl_absx proc
    c02_read_absx_rbx_pagepenalty		; 6 cycles, +1 crossing a page
    c02_asl_body 1, 1, 6, 2
c02_x1E_asl_absx endp

c02_x06_asl_zp proc
    c02_read_zp_rbx
    c02_asl_body 0, 0, 5, 1
c02_x06_asl_zp endp

c02_x16_asl_zpx proc
    c02_read_zpx_rbx
    c02_asl_body 0, 0, 6, 1
c02_x16_asl_zpx endp

;
; LSR
;

c02_lsr_body macro checkreadonly, checkvera, clock, pc
    pre_write_check checkreadonly, clock

    movzx r12, byte ptr [rsi+rbx]
    shr r12b,1	; shift
    mov byte ptr [rsi+rbx], r12b

    c02_write_flags_r15	

    mov [rdx].state.memory_read, ebx
    mov [rdx].state.memory_write, ebx
    
    if checkvera eq 1
        mov ecx, 1

        step_io_readwrite 1, pc
    else
        check_bank_switch			; zero page, so $00 and $01
    endif

    add r14, clock				; Clock
    add r11w, pc				; add on PC

    jmp opcode_done	

if checkreadonly eq 1
skip:
    movzx r12, byte ptr [rsi+rbx]
    shr r12b,1					; shift

    c02_write_flags_r15	

    mov [rdx].state.memory_read, ebx

    add r14, clock				; Clock
    add r11w, pc				; add on PC

    jmp opcode_done	
endif
endm

c02_x4A_lsr_a proc
    shr r8b,1		; shift

    c02_write_flags_r15

    add r14, 2		; Clock

    jmp opcode_done	
c02_x4A_lsr_a endp

c02_x4E_lsr_abs proc
    c02_read_abs_rbx 0
    c02_lsr_body 1, 1, 6, 2
c02_x4E_lsr_abs endp

c02_x5E_lsr_absx proc
    c02_read_absx_rbx_pagepenalty		; 6 cycles, +1 crossing a page
    c02_lsr_body 1, 1, 6, 2
c02_x5E_lsr_absx endp

c02_x46_lsr_zp proc
    c02_read_zp_rbx
    c02_lsr_body 0, 0, 5, 1
c02_x46_lsr_zp endp

c02_x56_lsr_zpx proc
    c02_read_zpx_rbx
    c02_lsr_body 0, 0, 6, 1
c02_x56_lsr_zpx endp

;
; ROL
;

c02_rol_body macro checkreadonly, checkvera, clock, pc
    pre_write_check checkreadonly, clock
    if checkvera eq 1
        push r13        ; need r13 as it indicates a io area write
    endif

    mov rdi, r15					; save registers
    and rdi, 0100h					; mask carry
    ror rdi, 8						; move to lower byte

    ;        NZ A P C
    mov r12, 0100000000000000b 
    xor r13, r13

    sal byte ptr [rsi+rbx], 1		; shift
    c02_write_flags_r15
    or byte ptr [rsi+rbx], dil		; add carry on

    cmovnz r12, r13
    and r15, 1011111111111111b		; mask off the zero flag
    or r15, r12						; add on zero flag if needed

    mov [rdx].state.memory_read, ebx
    mov [rdx].state.memory_write, ebx

    if checkvera eq 1
        pop r13
        mov ecx, 1

        step_io_readwrite 1, pc
    else
        check_bank_switch			; zero page, so $00 and $01
    endif

    add r14, clock					; Clock
    add r11w, pc					; add on PC
    jmp opcode_done

if checkreadonly eq 1
skip:

    mov rdi, r15					; save registers
    and rdi, 0100h					; mask carry
    ror rdi, 8						; move to lower byte

    movzx r12, byte ptr [rsi+rbx]
    sal r12b, 1						; shift
    c02_write_flags_r15					; carry from the shift
    or r12b, dil					; add carry on, then N and Z from the result
    lahf
    and eax, 1100000000000000b
    and r15d, 0100h
    or r15d, eax

    add r14, clock					; Clock
    add r11w, pc					; add on PC
    jmp opcode_done	
endif
endm

c02_x2A_rol_a proc
    mov rdi, r15					; save registers
    and rdi, 0100h					; mask carry
    ror rdi, 8						; move to lower byte

    ;        NZ A P C
    mov r12, 0100000000000000b 
    xor r13, r13

    sal r8b,1						; shift
    c02_write_flags_r15
    or r8b, dil						; add carry on
    
    cmovnz r12, r13
    and r15, 1011111111111111b		; mask off the zero flag
    or r15, r12						; add on zero flag if needed
    
    add r14, 2						; Clock
    jmp opcode_done	
c02_x2A_rol_a endp

c02_x2E_rol_abs proc	
    c02_read_abs_rbx 0
    c02_rol_body 1, 1, 6, 2
c02_x2E_rol_abs endp

c02_x3E_rol_absx proc	
    c02_read_absx_rbx_pagepenalty		; 6 cycles, +1 crossing a page
    c02_rol_body 1, 1, 6, 2
c02_x3E_rol_absx endp

c02_x26_rol_zp proc
    c02_read_zp_rbx
    c02_rol_body 0, 0, 5, 1
c02_x26_rol_zp endp

c02_x36_rol_zpx proc
    c02_read_zpx_rbx
    c02_rol_body 0, 0, 6, 1
c02_x36_rol_zpx endp

;
; ROR
;

c02_ror_body macro checkreadonly, checkvera, clock, pc
    pre_write_check checkreadonly, clock
    if checkvera eq 1
        push r13                    ; need r13 as it indicates a io area write
    endif

    mov rdi, r15					; save registers
    and rdi, 0100h					; mask carry
    ror rdi, 1						; move to high bit on lower byte
    
    ;        NZ A P C
    mov r12, 0100000000000000b 
    xor r13, r13

    shr byte ptr [rsi+rbx], 1		; shift
    c02_write_flags_r15
    or byte ptr [rsi+rbx], dil		; add carry on
      
    cmovnz r12, r13
    and r15, 1011111111111111b		; mask off the zero flag
    or r15, r12						; add on zero flag if needed
    
    rol rdi, 8						; change carry to negative
    or r15, rdi						; add on to flags
  
    mov [rdx].state.memory_read, ebx
    mov [rdx].state.memory_write, ebx

    if checkvera eq 1
        pop r13
        mov ecx, 1

        step_io_readwrite 1, pc
    else
        check_bank_switch			; zero page, so $00 and $01
    endif

    add r14, clock					; Clock
    add r11w, pc					; add on PC
    jmp opcode_done

if checkreadonly eq 1
skip:

    mov rdi, r15					; save registers
    and rdi, 0100h					; mask carry
    ror rdi, 1						; move to high bit on lower byte

    movzx r12, byte ptr [rsi+rbx]
    shr r12b, 1						; shift
    c02_write_flags_r15					; carry from the shift
    or r12b, dil					; add carry on, then N and Z from the result
    lahf
    and eax, 1100000000000000b
    and r15d, 0100h
    or r15d, eax

    add r14, clock					; Clock
    add r11w, pc					; add on PC
    jmp opcode_done	
endif
endm

c02_x6A_ror_a proc
    mov rdi, r15					; save registers
    and rdi, 0100h					; mask carry
    ror rdi, 1						; move to high bit on lower byte

    ;        NZ A P C
    mov r12, 0100000000000000b 
    xor r13, r13

    shr r8b,1						; shift
    c02_write_flags_r15
    or r8b, dil						; add carry on
    
    cmovnz r12, r13
    and r15, 1011111111111111b		; mask off the zero flag
    or r15, r12						; add on zero flag if needed
    

    rol rdi, 8						; change carry to negative
    or r15, rdi						; add on to flags

    add r14, 2						; Clock
    jmp opcode_done	
c02_x6A_ror_a endp

c02_x6E_ror_abs proc	
    c02_read_abs_rbx 0
    c02_ror_body 1, 1, 6, 2
c02_x6E_ror_abs endp

c02_x7E_ror_absx proc	
    c02_read_absx_rbx_pagepenalty		; 6 cycles, +1 crossing a page
    c02_ror_body 1, 1, 6, 2
c02_x7E_ror_absx endp

c02_x66_ror_zp proc
    c02_read_zp_rbx
    c02_ror_body 0, 0, 5, 1
c02_x66_ror_zp endp

c02_x76_ror_zpx proc
    c02_read_zpx_rbx
    c02_ror_body 0, 0, 6, 1
c02_x76_ror_zpx endp

;
; AND
;

c02_and_body_end macro checkvera, clock, pc

    if checkvera eq 1
        mov [rdx].state.memory_read, ebx
        movzx eax, byte ptr [rsi+rbx]
        mov dword ptr [rdx].state.vram_data, eax 

        step_vera_read checkvera, clock

        and r8b, byte ptr [rdx].state.vram_data
        c02_write_flags_r15_preservecarry
    endif

    if checkvera eq 0
        mov [rdx].state.memory_read, ebx
        and r8b, [rsi+rbx]

        c02_write_flags_r15_preservecarry
    endif

    add r14, clock		; Clock
    add r11w, pc			; add on PC
    jmp opcode_done	
endm

c02_x29_and_imm proc
    and r8b, [rsi+r11]
    c02_write_flags_r15_preservecarry

    add r14, 2		; Clock
    add r11w, 1		; PC
    jmp opcode_done	
c02_x29_and_imm endp

c02_x2D_and_abs proc
    c02_read_abs_rbx 0
    c02_and_body_end 1, 4, 2
c02_x2D_and_abs endp

c02_x3D_and_absx proc
    c02_read_absx_rbx_pagepenalty
    c02_and_body_end 1, 4, 2
c02_x3D_and_absx endp

c02_x39_and_absy proc
    c02_read_absy_rbx_pagepenalty
    c02_and_body_end 1, 4, 2
c02_x39_and_absy endp

c02_x25_and_zp proc
    c02_read_zp_rbx
    c02_and_body_end 0, 3, 1
c02_x25_and_zp endp

c02_x35_and_zpx proc
    c02_read_zpx_rbx
    c02_and_body_end 0, 4, 1
c02_x35_and_zpx endp

c02_x32_and_indzp proc
    c02_read_indzp_rbx 0
    c02_and_body_end 1, 5, 1
c02_x32_and_indzp endp

c02_x21_and_indx proc
    c02_read_indx_rbx 0
    c02_and_body_end 1, 6, 1
c02_x21_and_indx endp

c02_x31_and_indy proc
    c02_read_indy_rbx_pagepenalty
    c02_and_body_end 1, 5, 1
c02_x31_and_indy endp

;
; EOR
;

c02_eor_body_end macro checkvera, clock, pc

    if checkvera eq 1
        mov [rdx].state.memory_read, ebx
        movzx eax, byte ptr [rsi+rbx]
        mov dword ptr [rdx].state.vram_data, eax 

        step_vera_read checkvera, clock

        xor r8b, byte ptr [rdx].state.vram_data
        c02_write_flags_r15_preservecarry
    endif


    if checkvera eq 0
        mov [rdx].state.memory_read, ebx
        xor r8b, [rsi+rbx]

        c02_write_flags_r15_preservecarry
    endif


    add r14, clock	
    add r11w, pc

    jmp opcode_done	
endm

c02_x49_eor_imm proc
    xor r8b, [rsi+r11]
    c02_write_flags_r15_preservecarry

    add r14, 2		; Clock
    add r11w, 1		; PC

    jmp opcode_done	
c02_x49_eor_imm endp

c02_x4D_eor_abs proc
    c02_read_abs_rbx 0
    c02_eor_body_end 1, 4, 2
c02_x4D_eor_abs endp

c02_x5D_eor_absx proc
    c02_read_absx_rbx_pagepenalty
    c02_eor_body_end 1, 4, 2
c02_x5D_eor_absx endp

c02_x59_eor_absy proc
    c02_read_absy_rbx_pagepenalty
    c02_eor_body_end 1, 4, 2
c02_x59_eor_absy endp

c02_x45_eor_zp proc
    c02_read_zp_rbx
    c02_eor_body_end 0, 3, 1
c02_x45_eor_zp endp

c02_x55_eor_zpx proc
    c02_read_zpx_rbx
    c02_eor_body_end 0, 4, 1
c02_x55_eor_zpx endp

c02_x52_eor_indzp proc
    c02_read_indzp_rbx 0
    c02_eor_body_end 1, 5, 1
c02_x52_eor_indzp endp

c02_x41_eor_indx proc
    c02_read_indx_rbx 0
    c02_eor_body_end 1, 6, 1
c02_x41_eor_indx endp

c02_x51_eor_indy proc
    c02_read_indy_rbx_pagepenalty
    c02_eor_body_end 1, 5, 1
c02_x51_eor_indy endp

;
; OR
;

c02_ora_body macro checkvera, clock, pc

    if checkvera eq 1
        mov [rdx].state.memory_read, ebx
        movzx eax, byte ptr [rsi+rbx]
        mov dword ptr [rdx].state.vram_data, eax 

        step_vera_read checkvera, clock

        or r8b, byte ptr [rdx].state.vram_data
        c02_write_flags_r15_preservecarry
    endif

    if checkvera eq 0
        mov [rdx].state.memory_read, ebx
        or r8b, byte ptr [rsi+rbx]

        c02_write_flags_r15_preservecarry
    endif
    
    add r11w, pc		; add on PC
    add r14, clock		; Clock
    jmp opcode_done	
endm

c02_x09_ora_imm proc
    or r8b, [rsi+r11]
    c02_write_flags_r15_preservecarry

    add r11w, 1		; PC
    add r14, 2		; Clock
    jmp opcode_done	
c02_x09_ora_imm endp

c02_x0D_ora_abs proc
    c02_read_abs_rbx 0
    c02_ora_body 1, 4, 2
c02_x0D_ora_abs endp

c02_x1D_ora_absx proc
    c02_read_absx_rbx_pagepenalty
    c02_ora_body 1 ,4, 2
c02_x1D_ora_absx endp

c02_x19_ora_absy proc
    c02_read_absy_rbx_pagepenalty
    c02_ora_body 1, 4, 2
c02_x19_ora_absy endp

c02_x05_ora_zp proc
    c02_read_zp_rbx
    c02_ora_body 0, 3, 1
c02_x05_ora_zp endp

c02_x15_ora_zpx proc
    c02_read_zpx_rbx
    c02_ora_body 0, 4, 1
c02_x15_ora_zpx endp

c02_x12_ora_indzp proc
    c02_read_indzp_rbx 0
    c02_ora_body 1 ,5, 1
c02_x12_ora_indzp endp

c02_x01_ora_indx proc
    c02_read_indx_rbx 0
    c02_ora_body 1, 6, 1
c02_x01_ora_indx endp

c02_x11_ora_indy proc
    c02_read_indy_rbx_pagepenalty
    c02_ora_body 1, 5, 1
c02_x11_ora_indy endp

;
; ADC
;
c02_adc_body_end macro checkvera, clock, pc, preservecarry
    if preservecarry eq 0
        c02_write_flags_r15
    endif
    if preservecarry eq 1
        c02_write_flags_r15_preservecarry
    endif

    seto dil
    mov byte ptr [rbp].cpu_65c02.flags_overflow, dil
    
    add r14, clock			; Clock
    add r11w, pc			; add on PC
    jmp opcode_done	
endm

; loads the value for a decimal adc\sbc into edi
c02_decimal_load_edi macro checkvera, imm
    if imm eq 1
        movzx edi, byte ptr [rsi+r11]
    elseif checkvera eq 1
        movzx edi, byte ptr [rdx].state.vram_data
    else
        movzx edi, byte ptr [rsi+rbx]
    endif
endm

; decimal adc\sbc take one more cycle on the 65c02
c02_decimal_end macro clock, pc
    add r14, clock + 1
    add r11w, pc
    jmp opcode_done
endm

; sets r15 from r8b and the carry in r12d (0 or 1)
c02_decimal_set_flags macro
    test r8b, r8b
    lahf
    and eax, 1100000000000000b		; N and Z
    shl r12d, 8
    or eax, r12d					; C
    mov r15d, eax
endm

; 65c02 decimal adc, from Bruce Clark's decimal mode tutorial on 6502.org.
; A, C, N and Z are from sequence 1, V is from sequence 2.
c02_decimal_add macro checkvera, imm
    local no_low_adjust, no_high_adjust

    c02_decimal_load_edi checkvera, imm

    ; AL = (A & $0f) + (B & $0f) + C
    movzx ecx, r8b
    and ecx, 0fh
    mov r12d, edi
    and r12d, 0fh
    bt r15d, 8						; carry
    adc ecx, r12d

    ; if AL >= $0a then AL = ((AL + $06) & $0f) + $10
    cmp ecx, 0ah
    jb no_low_adjust
    add ecx, 06h
    and ecx, 0fh
    add ecx, 10h
no_low_adjust:

    ; V: signed (A & $f0) + (B & $f0) + AL is outside -128 to 127
    movsx eax, r8b
    and eax, -16
    movsx r12d, dil
    and r12d, -16
    add eax, r12d
    add eax, ecx
    add eax, 128
    cmp eax, 255
    seta byte ptr [rbp].cpu_65c02.flags_overflow

    ; A = (A & $f0) + (B & $f0) + AL, if A >= $a0 then A = A + $60
    movzx eax, r8b
    and eax, 0f0h
    add ecx, eax
    and edi, 0f0h
    add ecx, edi
    cmp ecx, 0a0h
    jb no_high_adjust
    add ecx, 60h
no_high_adjust:

    ; C if A >= $100
    xor r12d, r12d
    cmp ecx, 100h
    setae r12b
    mov r8b, cl
    c02_decimal_set_flags
endm

c02_adc_body macro checkvera, clock, pc
    local decimal

    if checkvera eq 1
        movzx eax, byte ptr [rsi+rbx]
        mov dword ptr [rdx].state.vram_data, eax 

        mov [rdx].state.memory_read, ebx

        step_vera_read checkvera, clock
    endif

    movzx rax, byte ptr [rbp].cpu_65c02.flags_decimal
    test rax, rax
    jnz decimal
    c02_read_flags_rax

    if checkvera eq 0
        mov [rdx].state.memory_read, ebx

        adc r8b, [rsi+rbx]
    endif

    if checkvera eq 1
        adc r8b, byte ptr [rdx].state.vram_data
    endif

    c02_adc_body_end checkvera, clock, pc, 0

    decimal:

    mov [rdx].state.memory_read, ebx

    c02_decimal_add checkvera, 0
    c02_decimal_end clock, pc
endm

c02_x69_adc_imm proc
    movzx rax, byte ptr [rbp].cpu_65c02.flags_decimal
    test rax, rax
    jnz decimal
    c02_read_flags_rax

    adc r8b, [rsi+r11]

    c02_adc_body_end 0, 2, 1, 0

    decimal:

    c02_decimal_add 0, 1
    c02_decimal_end 2, 1
c02_x69_adc_imm endp

c02_x6D_adc_abs proc
    c02_read_abs_rbx 0
    c02_adc_body 1, 4, 2
c02_x6D_adc_abs endp

c02_x7D_adc_absx proc
    c02_read_absx_rbx_pagepenalty
    c02_adc_body 1, 4, 2
c02_x7D_adc_absx endp

c02_x79_adc_absy proc
    c02_read_absy_rbx_pagepenalty
    c02_adc_body 1, 4, 2
c02_x79_adc_absy endp

c02_x65_adc_zp proc
    c02_read_zp_rbx
    c02_adc_body 0, 3, 1
c02_x65_adc_zp endp

c02_x75_adc_zpx proc
    c02_read_zpx_rbx
    c02_adc_body 0, 4, 1
c02_x75_adc_zpx endp

c02_x72_adc_indzp proc
    c02_read_indzp_rbx 0
    c02_adc_body 1, 5, 1
c02_x72_adc_indzp endp

c02_x61_adc_indx proc
    c02_read_indx_rbx 0
    c02_adc_body 1, 6, 1
c02_x61_adc_indx endp

c02_x71_adc_indy proc
    c02_read_indy_rbx_pagepenalty
    c02_adc_body 1, 5, 1
c02_x71_adc_indy endp

;
; SBC
;

c02_sbc_body_end macro checkvera, clock, pc, preservecarry
    if preservecarry eq 0
        c02_write_flags_r15
    endif
    if preservecarry eq 1
        c02_write_flags_r15_preservecarry
    endif

    seto dil
    mov byte ptr [rbp].cpu_65c02.flags_overflow, dil

    add r14, clock			; Clock
    add r11w, pc			; add on PC
    jmp opcode_done	
endm

; 65c02 decimal sbc, from Bruce Clark's decimal mode tutorial on 6502.org, sequence 3.
; C and V are the same as binary.
c02_decimal_sub macro checkvera, imm
    local no_high_adjust, no_low_adjust

    c02_decimal_load_edi checkvera, imm

    ; borrow is 1 - C
    xor r12d, r12d
    bt r15d, 8
    setnc r12b

    ; A - B + C - 1
    movzx ecx, r8b
    sub ecx, edi
    sub ecx, r12d

    ; AL = (A & $0f) - (B & $0f) + C - 1
    movzx eax, r8b
    and eax, 0fh
    sub eax, r12d
    mov r12d, edi
    and r12d, 0fh
    sub eax, r12d

    ; V as binary, the sign of the result is wrong for the inputs
    movzx r12d, r8b
    xor edi, r12d					; A ^ B
    xor r12d, ecx					; A ^ result
    and r12d, edi
    bt r12d, 7
    setc byte ptr [rbp].cpu_65c02.flags_overflow

    ; C as binary, no borrow
    xor r12d, r12d
    test ecx, ecx
    setns r12b

    ; if A < 0 then A = A - $60
    jns no_high_adjust
    sub ecx, 60h
no_high_adjust:

    ; if AL < 0 then A = A - $06
    test eax, eax
    jns no_low_adjust
    sub ecx, 06h
no_low_adjust:

    mov r8b, cl
    c02_decimal_set_flags
endm

c02_sbc_body macro checkvera, clock, pc
    local decimal

    if checkvera eq 1
        movzx eax, byte ptr [rsi+rbx]
        mov dword ptr [rdx].state.vram_data, eax 

        mov [rdx].state.memory_read, ebx

        step_vera_read checkvera, clock
    endif

    movzx rax, byte ptr [rbp].cpu_65c02.flags_decimal
    test rax, rax
    jnz decimal
    c02_read_flags_rax

    if checkvera eq 0
        mov [rdx].state.memory_read, ebx

        cmc
        sbb r8b, [rsi+rbx]
        cmc
    endif

    if checkvera eq 1
        cmc
        sbb r8b, byte ptr [rdx].state.vram_data
        cmc
    endif


    c02_sbc_body_end checkvera, clock, pc, 0

    decimal:

    mov [rdx].state.memory_read, ebx

    c02_decimal_sub checkvera, 0
    c02_decimal_end clock, pc
endm

c02_xE9_sbc_imm proc
    movzx rax, byte ptr [rbp].cpu_65c02.flags_decimal
    test rax, rax
    jnz decimal
    c02_read_flags_rax

    cmc
    sbb r8b, [rsi+r11]
    cmc

    c02_sbc_body_end 0, 2, 1, 0

    decimal:

    c02_decimal_sub 0, 1
    c02_decimal_end 2, 1
c02_xE9_sbc_imm endp

c02_xED_sbc_abs proc
    c02_read_abs_rbx 0
    c02_sbc_body 1, 4, 2
c02_xED_sbc_abs endp

c02_xFD_sbc_absx proc
    c02_read_absx_rbx_pagepenalty
    c02_sbc_body 1, 4, 2
c02_xFD_sbc_absx endp

c02_xF9_sbc_absy proc
    c02_read_absy_rbx_pagepenalty
    c02_sbc_body 1, 4, 2
c02_xF9_sbc_absy endp

c02_xE5_sbc_zp proc
    c02_read_zp_rbx
    c02_sbc_body 0, 3, 1
c02_xE5_sbc_zp endp

c02_xF5_sbc_zpx proc
    c02_read_zpx_rbx
    c02_sbc_body 0, 4, 1
c02_xF5_sbc_zpx endp

c02_xF2_sbc_indzp proc
    c02_read_indzp_rbx 0
    c02_sbc_body 1, 5, 1
c02_xF2_sbc_indzp endp

c02_xE1_sbc_indx proc
    c02_read_indx_rbx 0
    c02_sbc_body 1, 6, 1
c02_xE1_sbc_indx endp

c02_xF1_sbc_indy proc
    c02_read_indy_rbx_pagepenalty
    c02_sbc_body 1, 5, 1
c02_xF1_sbc_indy endp

;
; CMP
;

c02_cmp_body_end macro checkvera, clock, pc
    cmc
    c02_write_flags_r15

    add r14, clock			; Clock
    add r11w, pc			; add on PC
    jmp opcode_done
endm

; compares against vram_data for io, as a read can change the value (eg the scanline)
c02_cmp_reg_body macro register, checkvera, clock, pc
    mov [rdx].state.memory_read, ebx

    if checkvera eq 1
        movzx eax, byte ptr [rsi+rbx]
        mov dword ptr [rdx].state.vram_data, eax

        step_vera_read checkvera, clock

        cmp register, byte ptr [rdx].state.vram_data
    else
        cmp register, [rsi+rbx]
    endif

    c02_cmp_body_end checkvera, clock, pc
endm

c02_cmp_body macro checkvera, clock, pc
    c02_cmp_reg_body r8b, checkvera, clock, pc
endm

c02_xC9_cmp_imm proc
    cmp r8b, [rsi+r11]		
    c02_cmp_body_end 0, 2, 1
c02_xC9_cmp_imm endp

c02_xCD_cmp_abs proc
    c02_read_abs_rbx 0
    c02_cmp_body 1, 4, 2
c02_xCD_cmp_abs endp

c02_xDD_cmp_absx proc
    c02_read_absx_rbx_pagepenalty
    c02_cmp_body 1, 4, 2
c02_xDD_cmp_absx endp

c02_xD9_cmp_absy proc
    c02_read_absy_rbx_pagepenalty
    c02_cmp_body 1, 4, 2
c02_xD9_cmp_absy endp

c02_xC5_cmp_zp proc
    c02_read_zp_rbx
    c02_cmp_body 0, 3, 1
c02_xC5_cmp_zp endp

c02_xD5_cmp_zpx proc
    c02_read_zpx_rbx
    c02_cmp_body 0, 4, 1
c02_xD5_cmp_zpx endp

c02_xD2_cmp_indzp proc
    c02_read_indzp_rbx 0
    c02_cmp_body 1, 5, 1
c02_xD2_cmp_indzp endp

c02_xC1_sbc_indx proc
    c02_read_indx_rbx 0
    c02_cmp_body 1, 6, 1
c02_xC1_sbc_indx endp

c02_xD1_cmp_indy proc
    c02_read_indy_rbx_pagepenalty
    c02_cmp_body 1, 5, 1
c02_xD1_cmp_indy endp

;
; CMPX
;

c02_cmpx_body macro checkvera, clock, pc
    c02_cmp_reg_body r9b, checkvera, clock, pc
endm

c02_xE0_cmpx_imm proc
    cmp r9b, [rsi+r11]		
    c02_cmp_body_end 0, 2, 1
c02_xE0_cmpx_imm endp

c02_xEC_cmpx_abs proc
    c02_read_abs_rbx 0
    c02_cmpx_body 1, 4, 2
c02_xEC_cmpx_abs endp

c02_xE4_cmpx_zp proc
    c02_read_zp_rbx
    c02_cmpx_body 0, 3, 1
c02_xE4_cmpx_zp endp

;
; CMPY
;

c02_cmpy_body macro checkvera, clock, pc
    c02_cmp_reg_body r10b, checkvera, clock, pc
endm

c02_xC0_cmpy_imm proc
    cmp r10b, [rsi+r11]		
    c02_cmp_body_end 0, 2, 1
c02_xC0_cmpy_imm endp

c02_xCC_cmpy_abs proc
    c02_read_abs_rbx 0
    c02_cmpy_body 1, 4, 2
c02_xCC_cmpy_abs endp

c02_xC4_cmpy_zp proc
    c02_read_zp_rbx
    c02_cmpy_body 0, 3, 1
c02_xC4_cmpy_zp endp

;
; Flag Modifiers
;

c02_x18_clc proc
    ;                |
    and r15w, 1111111011111111b

    add r14, 2			; Clock
    jmp opcode_done	
c02_x18_clc endp

c02_x38_sec proc
    ;                |
    or r15w, 0000000100000000b

    add r14, 2			; Clock
    jmp opcode_done	
c02_x38_sec endp

c02_xD8_cld proc
    mov byte ptr [rbp].cpu_65c02.flags_decimal, 0
    add r14, 2			; Clock
    jmp opcode_done	
c02_xD8_cld endp

c02_xF8_sed proc
    mov byte ptr [rbp].cpu_65c02.flags_decimal, 1
    add r14, 2			; Clock
    jmp opcode_done	
c02_xF8_sed endp

c02_x58_cli proc
    mov byte ptr [rbp].cpu_65c02.flags_interruptDisable, 0
    add r14, 2			; Clock
    jmp opcode_done	
c02_x58_cli endp

c02_x78_sei proc
    mov byte ptr [rbp].cpu_65c02.flags_interruptDisable, 1
    add r14, 2			; Clock
    jmp opcode_done	
c02_x78_sei endp

c02_xB8_clv proc
    mov byte ptr [rbp].cpu_65c02.flags_overflow, 0
    add r14, 2			; Clock
    jmp opcode_done	
c02_xB8_clv endp

;
; Branches
;

c02_bra_perform_jump macro
    local page_change

    movsx bx, byte ptr [rsi+r11]	; Get value at PC and turn it into a 2byte signed value
    add r11w, 1						; move PC on -- all jumps are relative
    mov rax, r11					; store PC
    add r11w, bx
    
    mov rbx, r11
    cmp ah, bh						; test if the page has changed.
    jne page_change

    add r14, 3						; Clock

    jmp opcode_done	

page_change:						; page change as a 1 cycle penalty
    add r14, 4						; Clock
    jmp opcode_done

endm

c02_bra_nojump macro
    add r14, 2			; Clock
    add r11w, 1			; move PC on

    jmp opcode_done	
endm

c02_x80_bra proc
    c02_bra_perform_jump
c02_x80_bra endp

c02_xD0_bne proc
    mov rax, r15	; move flags to rax
    sahf			; set eflags

    jnz branch
    c02_bra_nojump

branch:
    c02_bra_perform_jump

c02_xD0_bne endp

c02_xF0_beq proc
    mov rax, r15	; move flags to rax
    sahf			; set eflags

    jz branch
    c02_bra_nojump

branch:
    c02_bra_perform_jump
c02_xF0_beq endp

c02_x10_bpl proc
    mov rax, r15	; move flags to rax
    sahf			; set eflags

    jns branch
    c02_bra_nojump

branch:
    c02_bra_perform_jump
c02_x10_bpl endp

c02_x30_bmi proc
    mov rax, r15	; move flags to rax
    sahf			; set eflags

    js branch
    c02_bra_nojump

branch:
    c02_bra_perform_jump
c02_x30_bmi endp

c02_x90_bcc proc
    mov rax, r15	; move flags to rax
    sahf			; set eflags

    jnc branch
    c02_bra_nojump

branch:
    c02_bra_perform_jump
c02_x90_bcc endp

c02_xB0_bcs proc
    mov rax, r15	; move flags to rax
    sahf			; set eflags

    jc branch
    c02_bra_nojump

branch:
    c02_bra_perform_jump
c02_xB0_bcs endp

c02_x50_bvc proc
    movzx rax, byte ptr [rbp].cpu_65c02.flags_overflow
    test al, al
    jz branch
    c02_bra_nojump

branch:
    c02_bra_perform_jump
c02_x50_bvc endp

c02_x70_bvs proc
    movzx rax, byte ptr [rbp].cpu_65c02.flags_overflow
    test al, al
    jnz branch
    c02_bra_nojump

branch:
    c02_bra_perform_jump
c02_x70_bvs endp

;
; BBR
;

c02_bb_perform_jump macro
    local page_change

    movsx bx, byte ptr [rsi+r11+1]	; Get value at PC+1 and turn it into a 2byte signed value
    add r11w, 2						; move PC on -- all jumps are relative
    mov rax, r11					; store PC
    add r11w, bx
    
    mov rbx, r11
    cmp ah, bh						; test if the page has changed.
    jne page_change

    add r14, 6						; Clock

    jmp opcode_done	

page_change:						; page change as a 1 cycle penalty
    add r14, 7						; Clock
    jmp opcode_done

endm

c02_bbr_body macro bitnumber
    c02_read_zp_rbx
    mov [rdx].state.memory_read, ebx
    movzx rax, byte ptr[rsi+rbx]
    bt ax, bitnumber
    jnc branch
    add r11w, 2						; move PC on
    add r14, 5						; Clock

    jmp opcode_done	
branch:
    c02_bb_perform_jump
endm

c02_x0F_bbr0 proc
    c02_bbr_body 0
c02_x0F_bbr0 endp

c02_x1F_bbr1 proc
    c02_bbr_body 1
c02_x1F_bbr1 endp

c02_x2F_bbr2 proc
    c02_bbr_body 2
c02_x2F_bbr2 endp

c02_x3F_bbr3 proc
    c02_bbr_body 3
c02_x3F_bbr3 endp

c02_x4F_bbr4 proc
    c02_bbr_body 4
c02_x4F_bbr4 endp

c02_x5F_bbr5 proc
    c02_bbr_body 5
c02_x5F_bbr5 endp

c02_x6F_bbr6 proc
    c02_bbr_body 6
c02_x6F_bbr6 endp

c02_x7F_bbr7 proc
    c02_bbr_body 7
c02_x7F_bbr7 endp

;
; BBS
;

c02_bbs_body macro bitnumber
    c02_read_zp_rbx
    mov [rdx].state.memory_read, ebx
    movzx rax, byte ptr[rsi+rbx]
    bt ax, bitnumber
    jc branch
    add r11w, 2						; move PC on
    add r14, 5						; Clock

    jmp opcode_done	
branch:
    c02_bb_perform_jump
endm

c02_x8F_bbs0 proc
    c02_bbs_body 0
c02_x8F_bbs0 endp

c02_x9F_bbs1 proc
    c02_bbs_body 1
c02_x9F_bbs1 endp

c02_xAF_bbs2 proc
    c02_bbs_body 2
c02_xAF_bbs2 endp

c02_xBF_bbs3 proc
    c02_bbs_body 3
c02_xBF_bbs3 endp

c02_xCF_bbs4 proc
    c02_bbs_body 4
c02_xCF_bbs4 endp

c02_xDF_bbs5 proc
    c02_bbs_body 5
c02_xDF_bbs5 endp

c02_xEF_bbs6 proc
    c02_bbs_body 6
c02_xEF_bbs6 endp

c02_xFF_bbs7 proc
    c02_bbs_body 7
c02_xFF_bbs7 endp

;
; JMP
;

c02_x4C_jmp_abs proc
    c02_read_abs_rbx 0
    mov r11w, bx	

    add r14, 3
    jmp opcode_done

c02_x4C_jmp_abs endp

; reads each byte on its own so ($ffff) wraps to $0000
c02_jmp_read_pc macro
    mov al, byte ptr [rsi+rbx]
    add bx, 1
    mov ah, byte ptr [rsi+rbx]
    mov r11w, ax
endm

c02_x6C_jmp_ind proc
    c02_read_abs_rbx 0	; get address to bx

    c02_jmp_read_pc

    add r14, 6
    jmp opcode_done
c02_x6C_jmp_ind endp

c02_x7C_jmp_indx proc
    c02_read_abs_rbx 0	; get address to bx
    add bx, r9w		; Add x

    c02_jmp_read_pc

    add r14, 6
    jmp opcode_done
c02_x7C_jmp_indx endp

;
; Subroutines
;

c02_x20_jsr proc
    movzx rbx, word ptr [rbp].cpu_65c02.stackpointer			; Get stack pointer

    ; store stack info for debugging
    mov rcx, r11
    sub rcx, 1
    mov ax, word ptr [rsi] ; ram + rom
    shl rax, 16
    or rcx, rax

    mov rdi, qword ptr [rdx].state.stackinfo_ptr

    mov rax, r11						; Get PC + 1 as the return address (to put address-1 on the stack)
    add rax, 1

    mov dword ptr [rdi + rbx * 4], ecx

    mov [rsi + rbx], ah					; Put PC Low byte on stack
    sub bl, 1							; Move stack pointer on

    ; store stack info for debugging
    mov dword ptr [rdi + rbx * 4], ecx

    mov [rsi + rbx], al					; Put PC High byte on stack
    sub bl, 1							; Move stack pointer on (done twice for wrapping)

    mov byte ptr [rbp].cpu_65c02.stackpointer, bl	; Store stack pointer


    c02_read_abs_rbx 0						; use macro to get destination
    mov r11w, bx	

    add r14, 6							; Add cycles

    jmp opcode_done
c02_x20_jsr endp

c02_x60_rts proc
    movzx rbx, word ptr [rbp].cpu_65c02.stackpointer			; Get stack pointer

    add bl, 1							; Move stack pointer on
    mov al, [rsi+rbx]					; Get PC High byte on stack
    add bl, 1							; Move stack pointer on (done twice for wrapping)
    mov ah, [rsi+rbx]					; Get PC Low byte on stack

    mov byte ptr [rbp].cpu_65c02.stackpointer, bl	; Store stack pointer

    add ax, 1							; Add on 1 for the next byte
    mov r11w, ax						; Set PC to destination

    add r14, 6							; Add cycles

    ; check for stack breakpoint
    mov rdi, qword ptr [rdx].state.stackbreakpoint_ptr
    movzx rax, byte ptr [rdi + rbx]
    mov byte ptr [rdi + rbx], 0
    mov dword ptr [rdx].state.stack_breakpoint_hit, eax

    jmp opcode_done
c02_x60_rts endp

;
; Stack
;

c02_x48_pha proc
    movzx rbx, word ptr [rbp].cpu_65c02.stackpointer			; Get stack pointer
    sub byte ptr [rbp].cpu_65c02.stackpointer, 1	; Decrement stack pointer
    mov [rsi + rbx], r8b					; Put A on stack

    ; store stack info for debugging
    mov rcx, r11
    sub rcx, 1
    mov ax, word ptr [rsi] ; ram
    shl rax, 16
    or rcx, rax
    mov rdi, qword ptr [rdx].state.stackinfo_ptr
    mov dword ptr [rdi + rbx * 4], ecx
    
    add r14, 3							; Add cycles

    jmp opcode_done

c02_x48_pha endp

c02_x68_pla proc
    add byte ptr [rbp].cpu_65c02.stackpointer, 1	; Increment stack pointer
    movzx rbx, word ptr [rbp].cpu_65c02.stackpointer			; Get stack pointer

    mov r8b, byte ptr [rsi+rbx] 		; Pull A from the stack
    test r8b, r8b
    c02_write_flags_r15_preservecarry
    
    add r14, 4							; Add cycles

    jmp opcode_done
c02_x68_pla endp

c02_xDA_phx proc
    movzx rbx, word ptr [rbp].cpu_65c02.stackpointer			; Get stack pointer

    mov [rsi+rbx], r9b					; Put X on stack
    dec byte ptr [rbp].cpu_65c02.stackpointer		; Decrement stack pointer
    
    ; store stack info for debugging
    mov rcx, r11
    sub rcx, 1
    mov ax, word ptr [rsi] ; ram
    shl rax, 16
    or rcx, rax
    mov rdi, qword ptr [rdx].state.stackinfo_ptr
    mov dword ptr [rdi + rbx * 4], ecx

    add r14, 3							; Add cycles

    jmp opcode_done

c02_xDA_phx endp

c02_xFA_plx proc
    add byte ptr [rbp].cpu_65c02.stackpointer, 1	; Increment stack pointer
    movzx rbx, word ptr [rbp].cpu_65c02.stackpointer			; Get stack pointer

    mov r9b, byte ptr [rsi+rbx] 		; Pull X from the stack
    test r9b, r9b
    c02_write_flags_r15_preservecarry
    
    add r14, 4							; Add cycles

    jmp opcode_done
c02_xFA_plx endp

c02_x5A_phy proc	
    movzx rbx, word ptr [rbp].cpu_65c02.stackpointer			; Get stack pointer

    mov [rsi+rbx], r10b					; Put Y on stack
    dec byte ptr [rbp].cpu_65c02.stackpointer		; Decrement stack pointer

    ; store stack info for debugging
    mov rcx, r11
    sub rcx, 1
    mov ax, word ptr [rsi] ; ram
    shl rax, 16
    or rcx, rax
    mov rdi, qword ptr [rdx].state.stackinfo_ptr
    mov dword ptr [rdi + rbx * 4], ecx
    
    add r14, 3							; Add cycles

    jmp opcode_done
c02_x5A_phy endp

c02_x7A_ply proc
    add byte ptr [rbp].cpu_65c02.stackpointer ,1	; Increment stack pointer
    movzx rbx, word ptr [rbp].cpu_65c02.stackpointer			; Get stack pointer

    mov rsi, [rdx].state.memory_ptr
    mov r10b, byte ptr [rsi+rbx] 		; Pull Y from the stack
    test r10b, r10b
    c02_write_flags_r15_preservecarry
    
    add r14, 4							; Add cycles
    jmp opcode_done
c02_x7A_ply endp

c02_x9A_txs proc
    mov byte ptr [rbp].cpu_65c02.stackpointer, r9b ; move X to stack pointer
    add r14, 2							; Add cycles
    jmp opcode_done
c02_x9A_txs endp

c02_xBA_tsx proc
    mov r9b, byte ptr [rbp].cpu_65c02.stackpointer ; move stack pointer to X

    test r9b, r9b
    c02_write_flags_r15_preservecarry

    add r14, 2							; Add cycles
    jmp opcode_done	
c02_xBA_tsx endp

;
; RTI
;

c02_x40_rti proc
    c02_get_status_register	1				; set bx to stack pointer
    inc bl
    mov al, [rsi+rbx]					; low PC byte
    inc bl							
    mov ah, [rsi+rbx]					; high PC byte
    mov r11w, ax						; set PC
    mov byte ptr [rbp].cpu_65c02.stackpointer, bl	; Store stack pointer

    add r14, 6							; Clock 

    ; check for stack breakpoint, as rts does
    mov rdi, qword ptr [rdx].state.stackbreakpoint_ptr
    movzx rax, byte ptr [rdi + rbx]
    mov byte ptr [rdi + rbx], 0
    mov dword ptr [rdx].state.stack_breakpoint_hit, eax

    jmp opcode_done
c02_x40_rti endp

;
; PHP\PLP
;

c02_x08_php proc
    c02_set_status_register_al
    or al, 00010000b								; php always pushes B set

    movzx rbx, word ptr [rbp].cpu_65c02.stackpointer	; Get stack pointer
    sub byte ptr [rbp].cpu_65c02.stackpointer, 1		; Increment stack pointer
    mov [rsi+rbx], al								; Put status on stack

    ; store stack info for debugging
    mov rcx, r11
    sub rcx, 1
    mov ax, word ptr [rsi] ; ram
    shl rax, 16
    or rcx, rax
    mov rdi, qword ptr [rdx].state.stackinfo_ptr
    mov dword ptr [rdi + rbx * 4], ecx
    
    add r14, 3										; Add cycles

    jmp opcode_done

c02_x08_php endp

c02_x28_plp proc
    c02_get_status_register 0

    add r14, 4							; Add cycles

    jmp opcode_done
c02_x28_plp endp

;
; BIT
;

c02_bit_body_end macro checkvera, clock, pc
;    and dil, r8b				; cant just test, as we need to check bit 6 for overflow.
    test dil, dil				; sets zero and sign flags, we will overwrite zero later
    c02_write_flags_r15_preservecarry
    
    bt di, 6				    ; test overflow
    setc byte ptr [rbp].cpu_65c02.flags_overflow

    ; check the zero flag, which is the and of input and the accumulator
    and dil, r8b
    ;test dil, dil      ; removed as and will set the flag
    lahf
    and rax, 0100000000000000b ; isolate zero
    and r15, 1011111111111111b ; remove zero
    or r15, rax                ; map on

    ;step_vera_read checkvera
    
    add r14, clock			
    add r11w, pc			

    jmp opcode_done
endm

c02_bit_body_end_nochangetovn macro clock, pc
    ; no call to write flags, as only Z can change.    
    ; check the zero flag, which is the and of input and the accumulator
    and dil, r8b
    ;test dil, dil          ; removed as and will set the flag
    lahf
    and rax, 0100000000000000b ; isolate zero
    and r15, 1011111111111111b ; remove zero
    or r15, rax                ; map on

    ;step_vera_read checkvera
    
    add r14, clock			
    add r11w, pc			

    jmp opcode_done
endm


c02_bit_body macro checkvera, clock, pc

    if checkvera eq 1
        movzx eax, byte ptr [rsi+rbx]
        mov dword ptr [rdx].state.vram_data, eax 

        step_vera_read checkvera, clock

        mov [rdx].state.memory_read, ebx

        mov edi, dword ptr [rdx].state.vram_data
        c02_bit_body_end checkvera, clock, pc
    endif

    if checkvera eq 0
        movzx rdi, byte ptr [rsi+rbx]
        c02_bit_body_end checkvera, clock, pc
    endif
endm

c02_x89_bit_imm proc
    movzx rdi, byte ptr [rsi+r11]
    c02_bit_body_end_nochangetovn 2, 1
c02_x89_bit_imm endp

c02_x2C_bit_abs proc
    c02_read_abs_rbx 0
    c02_bit_body 1, 4, 2
c02_x2C_bit_abs endp

c02_x3C_bit_absx proc
    c02_read_absx_rbx_pagepenalty
    c02_bit_body 1, 4, 2
c02_x3C_bit_absx endp

c02_x24_bit_zp proc
    c02_read_zp_rbx
    c02_bit_body 0, 3, 1
c02_x24_bit_zp endp

c02_x34_bit_zpx proc
    c02_read_zpx_rbx
    c02_bit_body 0, 4, 1
c02_x34_bit_zpx endp

;
; TRB \ TSB
;

; Z is set from A AND the value before it's changed, N V and C are unchanged
c02_tsb_trb_set_zero macro
    test byte ptr [rsi+rbx], r8b
    lahf
    and eax, 0100000000000000b		; isolate zero
    and r15w, 1011111111111111b		; remove zero
    or r15d, eax
endm

; the abs versions are read, read, write, so a data port steps twice before the write
c02_tsb_trb_abs macro operation
    c02_read_abs_rbx 0
    pre_write_check 1, 6

    c02_tsb_trb_set_zero
    operation

    mov [rdx].state.memory_read, ebx
    mov [rdx].state.memory_write, ebx

    mov ecx, 1
    step_io_readwrite 1, 2

    add r14, 6
    add r11w, 2
    jmp opcode_done

skip:
    c02_tsb_trb_set_zero				; rom, so no write

    add r14, 6
    add r11w, 2
    jmp opcode_done
endm

c02_tsb_trb_zp macro operation
    c02_read_zp_rbx

    c02_tsb_trb_set_zero
    operation

    mov [rdx].state.memory_read, ebx
    mov [rdx].state.memory_write, ebx
    check_bank_switch

    add r14, 5
    add r11w, 1
    jmp opcode_done
endm

c02_trb_operation macro
    mov rax, r8
    not al
    and byte ptr [rsi+rbx], al
endm

c02_tsb_operation macro
    or byte ptr [rsi+rbx], r8b
endm

c02_x1C_trb_abs proc
    c02_tsb_trb_abs c02_trb_operation
c02_x1C_trb_abs endp

c02_x14_trb_zp proc
    c02_tsb_trb_zp c02_trb_operation
c02_x14_trb_zp endp

c02_x0C_tsb_abs proc
    c02_tsb_trb_abs c02_tsb_operation
c02_x0C_tsb_abs endp

c02_x04_tsb_zp proc
    c02_tsb_trb_zp c02_tsb_operation
c02_x04_tsb_zp endp

;
; RMB
;

c02_rmb_body macro mask
    c02_read_zp_rbx

    and byte ptr [rsi+rbx], mask

    mov [rdx].state.memory_read, ebx
    mov [rdx].state.memory_write, ebx
    check_bank_switch

    add r14, 5
    add r11w, 1
    jmp opcode_done
endm

c02_x07_rmb0 proc
    c02_rmb_body 11111110b
c02_x07_rmb0 endp

c02_x17_rmb1 proc
    c02_rmb_body 11111101b
c02_x17_rmb1 endp

c02_x27_rmb2 proc
    c02_rmb_body 11111011b
c02_x27_rmb2 endp

c02_x37_rmb3 proc
    c02_rmb_body 11110111b
c02_x37_rmb3 endp

c02_x47_rmb4 proc
    c02_rmb_body 11101111b
c02_x47_rmb4 endp

c02_x57_rmb5 proc
    c02_rmb_body 11011111b
c02_x57_rmb5 endp

c02_x67_rmb6 proc
    c02_rmb_body 10111111b
c02_x67_rmb6 endp

c02_x77_rmb7 proc
    c02_rmb_body 01111111b	
c02_x77_rmb7 endp

;
; SMB
;

c02_smb_body macro mask
    c02_read_zp_rbx

    or byte ptr [rsi+rbx], mask

    mov [rdx].state.memory_read, ebx
    mov [rdx].state.memory_write, ebx
    check_bank_switch

    add r14, 5
    add r11w, 1
    jmp opcode_done
endm

c02_x87_smb0 proc
    c02_smb_body 00000001b
c02_x87_smb0 endp

c02_x97_smb1 proc
    c02_smb_body 00000010b
c02_x97_smb1 endp

c02_xa7_smb2 proc
    c02_smb_body 00000100b
c02_xa7_smb2 endp

c02_xb7_smb3 proc
    c02_smb_body 00001000b
c02_xb7_smb3 endp

c02_xc7_smb4 proc
    c02_smb_body 00010000b
c02_xc7_smb4 endp

c02_xd7_smb5 proc
    c02_smb_body 00100000b
c02_xd7_smb5 endp

c02_xe7_smb6 proc
    c02_smb_body 01000000b
c02_xe7_smb6 endp

c02_xf7_smb7 proc
    c02_smb_body 10000000b
c02_xf7_smb7 endp

;
; NOP
;

c02_xEA_nop proc
    add r14, 2	; Clock	
    jmp opcode_done
c02_xEA_nop endp

;
; Wait
;

c02_xCB_wai proc
    add r14, 3	; Clock	
    mov [rdx].state.cpu_waiting, 1
    jmp opcode_done	
c02_xCB_wai endp

;
; BRK - NOT YET TESTED
;

c02_x00_brk proc
    ; store stack info for debugging
    mov rcx, r11
    sub rcx, 1
    mov ax, word ptr [rsi] ; ram
    shl rax, 16
    or rcx, rax
    mov rdi, qword ptr [rdx].state.stackinfo_ptr

    add r11w, 1
    mov rax, r11						; Get PC as the return address (to put address on the stack -- different to JSR)

    movzx rbx, word ptr [rbp].cpu_65c02.stackpointer	; Get stack pointer
    mov [rsi+rbx], ah					; Put PC High byte on stack
    mov dword ptr [rdi + rbx * 4], ecx
    dec bl								; Move stack pointer on (done twice for wrapping)
    mov [rsi+rbx], al					; Put PC Low byte on stack
    mov dword ptr [rdi + rbx * 4], ecx
    dec bl								; Move stack pointer on

    push bx
    c02_set_status_register_al
    or al, 00010000b                    ; set break flag
    pop bx								; no need to change as brk is set here.

    mov [rsi+rbx], al					; Put P on stack
    mov dword ptr [rdi + rbx * 4], ecx
    dec bl								; Move stack pointer on (done twice for wrapping)

    mov byte ptr [rbp].cpu_65c02.flags_decimal, 0		; disable decimal flag
    mov byte ptr [rbp].cpu_65c02.stackpointer, bl		; Store stack pointer
    mov byte ptr [rbp].cpu_65c02.flags_interruptDisable, 1 ; set interrupt Disable to true, gets reverted at the rti

    ;
    ; Copy rom bank 0 to ram
    ;
    call copy_rombank0_to_memory

    mov rdi, [rdx].state.rom_ptr
    mov r11w, word ptr [rdi + 03ffeh] ; get address at $fffe of current rom

    add r14, 7							; Clock 

    mov eax, dword ptr [rdx].state.brk_causes_stop
    test eax, eax
    jz opcode_done                      ; an instruction, so needs the same post processing as the others

    mov dword ptr [rdx].state.exit_code, EXIT_BRKHIT
    jmp stop_undrawn
c02_x00_brk endp

;
; Exit
;

c02_xDB_stp proc
    add r14, 3	; Clock

    mov dword ptr [rdx].state.exit_code, EXIT_DEBUGOPCODE
    jmp stop
c02_xDB_stp endp

;
; Opcodes the 65C02 doesn't use, which do nothing. They differ in how long they take, and how long they are
;

c02_noinstruction_nop_1_1 proc
    add r14, 1	; Clock	
    jmp opcode_done
    ret
c02_noinstruction_nop_1_1 endp

c02_noinstruction_nop_2_1 proc
    add r14, 2	; Clock	
    jmp opcode_done
    ret
c02_noinstruction_nop_2_1 endp

c02_noinstruction_nop_4_3 proc
    ; LDD abs
    c02_read_abs_rbx 0
    step_vera_read 1, 4

    add r14, 4	; Clock	
    add r11w, 2
    jmp opcode_done
c02_noinstruction_nop_4_3 endp

c02_noinstruction_nop_8_3 proc
    add r14, 8	; Clock	
    add r11w, 2
    jmp opcode_done
c02_noinstruction_nop_8_3 endp

c02_noinstruction_nop_2_2 proc
    add r14, 2	; Clock	
    add r11w, 1
    jmp opcode_done
c02_noinstruction_nop_2_2 endp

c02_noinstruction_nop_3_2 proc
    add r14, 3	; Clock	
    add r11w, 1
    jmp opcode_done
c02_noinstruction_nop_3_2 endp

c02_noinstruction_nop_4_2 proc
    add r14, 4	; Clock	
    add r11w, 1
    jmp opcode_done
c02_noinstruction_nop_4_2 endp

;
; Opcode jump table
;
; all opcodes, in order of value starting with 0x00
; should have 76 free when done!
align 8
c02_instructions_table:
c02_opcode_00	qword	c02_x00_brk 		- c02_instructions_table ; $00
c02_opcode_01	qword	c02_x01_ora_indx 	- c02_instructions_table ; $01
c02_opcode_02	qword	c02_noinstruction_nop_2_2 	- c02_instructions_table ; $02
c02_opcode_03	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $03
c02_opcode_04	qword	c02_x04_tsb_zp	 	- c02_instructions_table ; $04
c02_opcode_05	qword	c02_x05_ora_zp	 	- c02_instructions_table ; $05
c02_opcode_06	qword	c02_x06_asl_zp	 	- c02_instructions_table ; $06
c02_opcode_07	qword	c02_x07_rmb0	 	- c02_instructions_table ; $07
c02_opcode_08	qword	c02_x08_php		 	- c02_instructions_table ; $08
c02_opcode_09	qword	c02_x09_ora_imm	 	- c02_instructions_table ; $09
c02_opcode_0A	qword	c02_x0A_asl_a	 	- c02_instructions_table ; $0A
c02_opcode_0B	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $0B
c02_opcode_0C	qword	c02_x0C_tsb_abs 	- c02_instructions_table ; $0C
c02_opcode_0D	qword	c02_x0D_ora_abs	 	- c02_instructions_table ; $0D
c02_opcode_0E	qword	c02_x0E_asl_abs	 	- c02_instructions_table ; $0E
c02_opcode_0F	qword	c02_x0F_bbr0	 	- c02_instructions_table ; $0F
c02_opcode_10	qword	c02_x10_bpl		 	- c02_instructions_table ; $10
c02_opcode_11	qword	c02_x11_ora_indy 	- c02_instructions_table ; $11
c02_opcode_12	qword	c02_x12_ora_indzp 	- c02_instructions_table ; $12
c02_opcode_13	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $13
c02_opcode_14	qword	c02_x14_trb_zp	 	- c02_instructions_table ; $14
c02_opcode_15	qword	c02_x15_ora_zpx	 	- c02_instructions_table ; $15
c02_opcode_16	qword	c02_x16_asl_zpx	 	- c02_instructions_table ; $16
c02_opcode_17	qword	c02_x17_rmb1	 	- c02_instructions_table ; $17
c02_opcode_18	qword	c02_x18_clc		 	- c02_instructions_table ; $18
c02_opcode_19	qword	c02_x19_ora_absy 	- c02_instructions_table ; $19
c02_opcode_1A	qword	c02_x1A_inc_a	 	- c02_instructions_table ; $1A
c02_opcode_1B	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $1B
c02_opcode_1C	qword	c02_x1C_trb_abs	 	- c02_instructions_table ; $1C
c02_opcode_1D	qword	c02_x1D_ora_absx 	- c02_instructions_table ; $1D
c02_opcode_1E	qword	c02_x1E_asl_absx 	- c02_instructions_table ; $1E
c02_opcode_1F	qword	c02_x1F_bbr1	 	- c02_instructions_table ; $1F
c02_opcode_20	qword	c02_x20_jsr		 	- c02_instructions_table ; $20
c02_opcode_21	qword	c02_x21_and_indx 	- c02_instructions_table ; $21
c02_opcode_22	qword	c02_noinstruction_nop_2_2 	- c02_instructions_table ; $22
c02_opcode_23	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $23
c02_opcode_24	qword	c02_x24_bit_zp	 	- c02_instructions_table ; $24
c02_opcode_25	qword	c02_x25_and_zp	 	- c02_instructions_table ; $25
c02_opcode_26	qword	c02_x26_rol_zp	 	- c02_instructions_table ; $26
c02_opcode_27	qword	c02_x27_rmb2	 	- c02_instructions_table ; $27
c02_opcode_28	qword	c02_x28_plp		 	- c02_instructions_table ; $28
c02_opcode_29	qword	c02_x29_and_imm 	- c02_instructions_table ; $29
c02_opcode_2A	qword	c02_x2A_rol_a	 	- c02_instructions_table ; $2A
c02_opcode_2B	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $2B
c02_opcode_2C	qword	c02_x2C_bit_abs 	- c02_instructions_table ; $2C
c02_opcode_2D	qword	c02_x2D_and_abs 	- c02_instructions_table ; $2D
c02_opcode_2E	qword	c02_x2E_rol_abs 	- c02_instructions_table ; $2E
c02_opcode_2F	qword	c02_x2F_bbr2	 	- c02_instructions_table ; $2F
c02_opcode_30	qword	c02_x30_bmi		 	- c02_instructions_table ; $30
c02_opcode_31	qword	c02_x31_and_indy 	- c02_instructions_table ; $31
c02_opcode_32	qword	c02_x32_and_indzp 	- c02_instructions_table ; $32
c02_opcode_33	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $33
c02_opcode_34	qword	c02_x34_bit_zpx 	- c02_instructions_table ; $34
c02_opcode_35	qword	c02_x35_and_zpx 	- c02_instructions_table ; $35
c02_opcode_36	qword	c02_x36_rol_zpx 	- c02_instructions_table ; $36
c02_opcode_37	qword	c02_x37_rmb3 		- c02_instructions_table ; $37
c02_opcode_38	qword	c02_x38_sec		 	- c02_instructions_table ; $38
c02_opcode_39	qword	c02_x39_and_absy 	- c02_instructions_table ; $39
c02_opcode_3A	qword	c02_x3A_dec_a	 	- c02_instructions_table ; $3A
c02_opcode_3B	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $3B
c02_opcode_3C	qword	c02_x3C_bit_absx 	- c02_instructions_table ; $3C
c02_opcode_3D	qword	c02_x3D_and_absx 	- c02_instructions_table ; $3D
c02_opcode_3E	qword	c02_x3E_rol_absx 	- c02_instructions_table ; $3E
c02_opcode_3F	qword	c02_x3F_bbr3	 	- c02_instructions_table ; $3F
c02_opcode_40	qword	c02_x40_rti		 	- c02_instructions_table ; $40
c02_opcode_41	qword	c02_x41_eor_indx 	- c02_instructions_table ; $41
c02_opcode_42	qword	c02_noinstruction_nop_2_2 	- c02_instructions_table ; $42
c02_opcode_43	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $43
c02_opcode_44	qword	c02_noinstruction_nop_3_2 	- c02_instructions_table ; $44
c02_opcode_45	qword	c02_x45_eor_zp	 	- c02_instructions_table ; $45
c02_opcode_46	qword	c02_x46_lsr_zp	 	- c02_instructions_table ; $46
c02_opcode_47	qword	c02_x47_rmb4	 	- c02_instructions_table ; $47
c02_opcode_48	qword	c02_x48_pha		 	- c02_instructions_table ; $48
c02_opcode_49	qword	c02_x49_eor_imm 	- c02_instructions_table ; $49
c02_opcode_4A	qword	c02_x4A_lsr_a	 	- c02_instructions_table ; $4A
c02_opcode_4B	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $4B
c02_opcode_4C	qword	c02_x4C_jmp_abs 	- c02_instructions_table ; $4C
c02_opcode_4D	qword	c02_x4D_eor_abs 	- c02_instructions_table ; $4D
c02_opcode_4E	qword	c02_x4E_lsr_abs 	- c02_instructions_table ; $4E
c02_opcode_4F	qword	c02_x4F_bbr4	 	- c02_instructions_table ; $4F
c02_opcode_50	qword	c02_x50_bvc		 	- c02_instructions_table ; $50
c02_opcode_51	qword	c02_x51_eor_indy 	- c02_instructions_table ; $51
c02_opcode_52	qword	c02_x52_eor_indzp 	- c02_instructions_table ; $52
c02_opcode_53	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $53
c02_opcode_54	qword	c02_noinstruction_nop_4_2 	- c02_instructions_table ; $54
c02_opcode_55	qword	c02_x55_eor_zpx 	- c02_instructions_table ; $55
c02_opcode_56	qword	c02_x56_lsr_zpx 	- c02_instructions_table ; $56
c02_opcode_57	qword	c02_x57_rmb5	 	- c02_instructions_table ; $57
c02_opcode_58	qword	c02_x58_cli		 	- c02_instructions_table ; $58
c02_opcode_59	qword	c02_x59_eor_absy 	- c02_instructions_table ; $59
c02_opcode_5A	qword	c02_x5A_phy		 	- c02_instructions_table ; $5A
c02_opcode_5B	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $5B
c02_opcode_5C	qword	c02_noinstruction_nop_8_3 	- c02_instructions_table ; $5C
c02_opcode_5D	qword	c02_x5D_eor_absx 	- c02_instructions_table ; $5D
c02_opcode_5E	qword	c02_x5E_lsr_absx 	- c02_instructions_table ; $5E
c02_opcode_5F	qword	c02_x5F_bbr5	 	- c02_instructions_table ; $5F
c02_opcode_60	qword	c02_x60_rts		 	- c02_instructions_table ; $60
c02_opcode_61	qword	c02_x61_adc_indx 	- c02_instructions_table ; $61
c02_opcode_62	qword	c02_noinstruction_nop_2_2 	- c02_instructions_table ; $62
c02_opcode_63	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $63
c02_opcode_64	qword	c02_x64_stz_zp	 	- c02_instructions_table ; $64
c02_opcode_65	qword	c02_x65_adc_zp	 	- c02_instructions_table ; $65
c02_opcode_66	qword	c02_x66_ror_zp	 	- c02_instructions_table ; $66
c02_opcode_67	qword	c02_x67_rmb6	 	- c02_instructions_table ; $67
c02_opcode_68	qword	c02_x68_pla		 	- c02_instructions_table ; $68
c02_opcode_69	qword	c02_x69_adc_imm 	- c02_instructions_table ; $69
c02_opcode_6A	qword	c02_x6A_ror_a	 	- c02_instructions_table ; $6A
c02_opcode_6B	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $6B
c02_opcode_6C	qword	c02_x6C_jmp_ind 	- c02_instructions_table ; $6C
c02_opcode_6D	qword	c02_x6D_adc_abs 	- c02_instructions_table ; $6D
c02_opcode_6E	qword	c02_x6E_ror_abs 	- c02_instructions_table ; $6E
c02_opcode_6F	qword	c02_x6F_bbr6	 	- c02_instructions_table ; $6F
c02_opcode_70	qword	c02_x70_bvs		 	- c02_instructions_table ; $70
c02_opcode_71	qword	c02_x71_adc_indy 	- c02_instructions_table ; $71
c02_opcode_72	qword	c02_x72_adc_indzp 	- c02_instructions_table ; $72
c02_opcode_73	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $73
c02_opcode_74	qword	c02_x74_stz_zpx 	- c02_instructions_table ; $74
c02_opcode_75	qword	c02_x75_adc_zpx 	- c02_instructions_table ; $75
c02_opcode_76	qword	c02_x76_ror_zpx 	- c02_instructions_table ; $76
c02_opcode_77	qword	c02_x77_rmb7	 	- c02_instructions_table ; $77
c02_opcode_78	qword	c02_x78_sei		 	- c02_instructions_table ; $78
c02_opcode_79	qword	c02_x79_adc_absy 	- c02_instructions_table ; $79
c02_opcode_7A	qword	c02_x7A_ply		 	- c02_instructions_table ; $7A
c02_opcode_7B	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $7B
c02_opcode_7C	qword	c02_x7C_jmp_indx 	- c02_instructions_table ; $7C
c02_opcode_7D	qword	c02_x7D_adc_absx 	- c02_instructions_table ; $7D
c02_opcode_7E	qword	c02_x7E_ror_absx 	- c02_instructions_table ; $7E
c02_opcode_7F	qword	c02_x7F_bbr7	 	- c02_instructions_table ; $7F
c02_opcode_80	qword	c02_x80_bra		 	- c02_instructions_table ; $80
c02_opcode_81	qword	c02_x81_sta_indx 	- c02_instructions_table ; $81
c02_opcode_82	qword	c02_noinstruction_nop_2_2 	- c02_instructions_table ; $82
c02_opcode_83	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $83
c02_opcode_84	qword	c02_x84_sty_zp	 	- c02_instructions_table ; $84
c02_opcode_85	qword	c02_x85_sta_zp	 	- c02_instructions_table ; $85
c02_opcode_86	qword	c02_x86_stx_zp	 	- c02_instructions_table ; $86
c02_opcode_87	qword	c02_x87_smb0	 	- c02_instructions_table ; $87
c02_opcode_88	qword	c02_x88_dey		 	- c02_instructions_table ; $88
c02_opcode_89	qword	c02_x89_bit_imm 	- c02_instructions_table ; $89
c02_opcode_8A	qword	c02_x8A_txa		 	- c02_instructions_table ; $8A
c02_opcode_8B	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $8B
c02_opcode_8C	qword	c02_x8C_sty_abs 	- c02_instructions_table ; $8C
c02_opcode_8D	qword	c02_x8D_sta_abs 	- c02_instructions_table ; $8D
c02_opcode_8E	qword	c02_x8E_stx_abs 	- c02_instructions_table ; $8E
c02_opcode_8F	qword	c02_x8F_bbs0	 	- c02_instructions_table ; $8F
c02_opcode_90	qword	c02_x90_bcc		 	- c02_instructions_table ; $90
c02_opcode_91	qword	c02_x91_sta_indy 	- c02_instructions_table ; $91
c02_opcode_92	qword	c02_x92_sta_indzp 	- c02_instructions_table ; $92
c02_opcode_93	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $93
c02_opcode_94	qword	c02_x94_sty_zpx 	- c02_instructions_table ; $94
c02_opcode_95	qword	c02_x95_sta_zpx 	- c02_instructions_table ; $95
c02_opcode_96	qword	c02_x96_stx_zpy 	- c02_instructions_table ; $96
c02_opcode_97	qword	c02_x97_smb1	 	- c02_instructions_table ; $97
c02_opcode_98	qword	c02_x98_tya		 	- c02_instructions_table ; $98
c02_opcode_99	qword	c02_x99_sta_absy 	- c02_instructions_table ; $99
c02_opcode_9A	qword	c02_x9A_txs		 	- c02_instructions_table ; $9A
c02_opcode_9B	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $9B
c02_opcode_9C	qword	c02_x9C_stz_abs 	- c02_instructions_table ; $9C
c02_opcode_9D	qword	c02_x9D_sta_absx 	- c02_instructions_table ; $9D
c02_opcode_9E	qword	c02_x9E_stz_absx 	- c02_instructions_table ; $9E
c02_opcode_9F	qword	c02_x9F_bbs1	 	- c02_instructions_table ; $9F
c02_opcode_A0	qword	c02_xA0_ldy_imm 	- c02_instructions_table ; $A0
c02_opcode_A1	qword	c02_xA1_lda_indx 	- c02_instructions_table ; $A1
c02_opcode_A2	qword	c02_xA2_ldx_imm 	- c02_instructions_table ; $A2
c02_opcode_A3	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $A3
c02_opcode_A4	qword	c02_xA4_ldy_zp	 	- c02_instructions_table ; $A4
c02_opcode_A5	qword	c02_xA5_lda_zp	 	- c02_instructions_table ; $A5
c02_opcode_A6	qword	c02_xA6_ldx_zp	 	- c02_instructions_table ; $A6
c02_opcode_A7	qword	c02_xA7_smb2	 	- c02_instructions_table ; $A7
c02_opcode_A8	qword	c02_xA8_tay		 	- c02_instructions_table ; $A8
c02_opcode_A9	qword	c02_xA9_lda_imm 	- c02_instructions_table ; $A9
c02_opcode_AA	qword	c02_xAA_tax		 	- c02_instructions_table ; $AA
c02_opcode_AB	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $AB
c02_opcode_AC	qword	c02_xAC_ldy_abs 	- c02_instructions_table ; $AC
c02_opcode_AD	qword	c02_xAD_lda_abs 	- c02_instructions_table ; $AD
c02_opcode_AE	qword	c02_xAE_ldx_abs 	- c02_instructions_table ; $AE
c02_opcode_AF	qword	c02_xAF_bbs2	 	- c02_instructions_table ; $AF
c02_opcode_B0	qword	c02_xB0_bcs		 	- c02_instructions_table ; $B0
c02_opcode_B1	qword	c02_xB1_lda_indy 	- c02_instructions_table ; $B1
c02_opcode_B2	qword	c02_xB2_lda_indzp 	- c02_instructions_table ; $B2
c02_opcode_B3	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $B3
c02_opcode_B4	qword	c02_xB4_ldy_zpx 	- c02_instructions_table ; $B4
c02_opcode_B5	qword	c02_xB5_lda_zpx 	- c02_instructions_table ; $B5
c02_opcode_B6	qword	c02_xB6_ldx_zpy 	- c02_instructions_table ; $B6
c02_opcode_B7	qword	c02_xB7_smb3	 	- c02_instructions_table ; $B7
c02_opcode_B8	qword	c02_xB8_clv		 	- c02_instructions_table ; $B8
c02_opcode_B9	qword	c02_xB9_lda_absy 	- c02_instructions_table ; $B9
c02_opcode_BA	qword	c02_xBA_tsx		 	- c02_instructions_table ; $BA
c02_opcode_BB	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $BB
c02_opcode_BC	qword	c02_xBC_ldy_absx 	- c02_instructions_table ; $BC
c02_opcode_BD	qword	c02_xBD_lda_absx 	- c02_instructions_table ; $BD
c02_opcode_BE	qword	c02_xBE_ldx_absy 	- c02_instructions_table ; $BE
c02_opcode_BF	qword	c02_xBF_bbs3 		- c02_instructions_table ; $BF
c02_opcode_C0	qword	c02_xC0_cmpy_imm 	- c02_instructions_table ; $C0
c02_opcode_C1	qword	c02_xC1_sbc_indx 	- c02_instructions_table ; $C1
c02_opcode_C2	qword	c02_noinstruction_nop_2_2 	- c02_instructions_table ; $C2
c02_opcode_C3	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $C3
c02_opcode_C4	qword	c02_xC4_cmpy_zp 	- c02_instructions_table ; $C4
c02_opcode_C5	qword	c02_xC5_cmp_zp	 	- c02_instructions_table ; $C5
c02_opcode_C6	qword	c02_xC6_dec_zp	 	- c02_instructions_table ; $C6
c02_opcode_C7	qword	c02_xC7_smb4	 	- c02_instructions_table ; $C7
c02_opcode_C8	qword	c02_xC8_iny			- c02_instructions_table ; $C8
c02_opcode_C9	qword	c02_xC9_cmp_imm 	- c02_instructions_table ; $C9
c02_opcode_CA	qword	c02_xCA_dex		 	- c02_instructions_table ; $CA
c02_opcode_CB	qword	c02_xCB_wai		 	- c02_instructions_table ; $CB
c02_opcode_CC	qword	c02_xCC_cmpy_abs 	- c02_instructions_table ; $CC
c02_opcode_CD	qword	c02_xCD_cmp_abs 	- c02_instructions_table ; $CD
c02_opcode_CE	qword	c02_xCE_dec_abs 	- c02_instructions_table ; $CE
c02_opcode_CF	qword	c02_xCF_bbs4 	 	- c02_instructions_table ; $CF
c02_opcode_D0	qword	c02_xD0_bne		 	- c02_instructions_table ; $D0
c02_opcode_D1	qword	c02_xD1_cmp_indy 	- c02_instructions_table ; $D1
c02_opcode_D2	qword	c02_xD2_cmp_indzp 	- c02_instructions_table ; $D2
c02_opcode_D3	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $D3
c02_opcode_D4	qword	c02_noinstruction_nop_4_2 	- c02_instructions_table ; $D4
c02_opcode_D5	qword	c02_xD5_cmp_zpx 	- c02_instructions_table ; $D5
c02_opcode_D6	qword	c02_xD6_dec_zpx 	- c02_instructions_table ; $D6
c02_opcode_D7	qword	c02_xD7_smb5 		- c02_instructions_table ; $D7
c02_opcode_D8	qword	c02_xD8_cld		 	- c02_instructions_table ; $D8
c02_opcode_D9	qword	c02_xD9_cmp_absy 	- c02_instructions_table ; $D9
c02_opcode_DA	qword	c02_xDA_phx		 	- c02_instructions_table ; $DA
c02_opcode_DB	qword	c02_xDB_stp		 	- c02_instructions_table ; $DB
c02_opcode_DC	qword	c02_noinstruction_nop_4_3 	- c02_instructions_table ; $DC
c02_opcode_DD	qword	c02_xDD_cmp_absx 	- c02_instructions_table ; $DD
c02_opcode_DE	qword	c02_xDE_dec_absx 	- c02_instructions_table ; $DE
c02_opcode_DF	qword	c02_xDF_bbs5	 	- c02_instructions_table ; $DF
c02_opcode_E0	qword	c02_xE0_cmpx_imm 	- c02_instructions_table ; $E0
c02_opcode_E1	qword	c02_xE1_sbc_indx 	- c02_instructions_table ; $E1
c02_opcode_E2	qword	c02_noinstruction_nop_2_2 	- c02_instructions_table ; $E2
c02_opcode_E3	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $E3
c02_opcode_E4	qword	c02_xE4_cmpx_zp 	- c02_instructions_table ; $E4
c02_opcode_E5	qword	c02_xE5_sbc_zp	 	- c02_instructions_table ; $E5
c02_opcode_E6	qword	c02_xE6_inc_zp	 	- c02_instructions_table ; $E6
c02_opcode_E7	qword	c02_xe7_smb6	 	- c02_instructions_table ; $E7
c02_opcode_E8	qword	c02_xE8_inx	 		- c02_instructions_table ; $E8
c02_opcode_E9	qword	c02_xE9_sbc_imm 	- c02_instructions_table ; $E9
c02_opcode_EA	qword	c02_xEA_nop		 	- c02_instructions_table ; $EA
c02_opcode_EB	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $EB
c02_opcode_EC	qword	c02_xEC_cmpx_abs 	- c02_instructions_table ; $EC
c02_opcode_ED	qword	c02_xED_sbc_abs 	- c02_instructions_table ; $ED
c02_opcode_EE	qword	c02_xEE_inc_abs 	- c02_instructions_table ; $EE
c02_opcode_EF	qword	c02_xEF_bbs6 		- c02_instructions_table ; $EF
c02_opcode_F0	qword	c02_xF0_beq		 	- c02_instructions_table ; $F0
c02_opcode_F1	qword	c02_xF1_sbc_indy 	- c02_instructions_table ; $F1
c02_opcode_F2	qword	c02_xF2_sbc_indzp 	- c02_instructions_table ; $F2
c02_opcode_F3	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $F3
c02_opcode_F4	qword	c02_noinstruction_nop_4_2 	- c02_instructions_table ; $F4
c02_opcode_F5	qword	c02_xF5_sbc_zpx 	- c02_instructions_table ; $F5
c02_opcode_F6	qword	c02_xF6_inc_zpx 	- c02_instructions_table ; $F6
c02_opcode_F7	qword	c02_xf7_smb7	 	- c02_instructions_table ; $F7
c02_opcode_F8	qword	c02_xF8_sed		 	- c02_instructions_table ; $F8
c02_opcode_F9	qword	c02_xF9_sbc_absy 	- c02_instructions_table ; $F9
c02_opcode_FA	qword	c02_xFA_plx		 	- c02_instructions_table ; $FA
c02_opcode_FB	qword	c02_noinstruction_nop_1_1 	- c02_instructions_table ; $FB
c02_opcode_FC	qword	c02_noinstruction_nop_4_3 	- c02_instructions_table ; $FC
c02_opcode_FD	qword	c02_xFD_sbc_absx 	- c02_instructions_table ; $FD
c02_opcode_FE	qword	c02_xFE_inc_absx 	- c02_instructions_table ; $FE
c02_opcode_FF	qword	c02_xFF_bbs7	 	- c02_instructions_table ; $FF
