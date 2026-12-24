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

;
; *** Known issues ***
; Via timing will not be perfect on a read
; because the value in memory is based upon the last update, not the time of the read.
;
include State.asm

via_init proc
	mov rsi, [rdx].state.memory_ptr

	; timers
	mov ax, word ptr [rdx].state.via_t1counter_value
	mov word ptr [rsi + V_T1_L], ax

	mov ax, word ptr [rdx].state.via_t1counter_latch
	mov word ptr [rsi + V_T1L_L], ax
	
	mov ax, word ptr [rdx].state.via_t2counter_value
	mov word ptr [rsi + V_T2_L], ax

	mov al, byte ptr [rsi + V_IER]
	or al, 080h
	mov byte ptr [rsi + V_IER], al
	
	;mov al, byte ptr [rdx].state.via_register_a_outvalue
	;mov byte ptr [rsi + V_PRA], al
	;mov byte ptr [rsi + V_ORA], al

	mov r13b, byte ptr [rdx].state.via_register_a_direction

	mov al, byte ptr [rdx].state.via_register_a_outvalue
	and al, r13b											; mask off output bits

	xor r13b, 0ffh											; invert

	mov r12b, byte ptr [rdx].state.via_register_a_invalue
	and r12b, r13b											; mask off input bits
	or r12b, al												; combine
	mov byte ptr [rsi+V_PRA], r12b
	mov byte ptr [rsi+V_ORA], r12b

	jmp via_update_irq						; IFR's IRQ bit and the interrupt, from what's in memory
via_init endp

; The VIA's IRQ, from IFR and IER: when a flag is set that's enabled, IFR bit 7 is set (it shows the IRQ, W65C22
; datasheet) and so is INTERRUPT_VIA in interrupt_hit. Called whenever either can change, a timer running out or a
; register access, rather than after every instruction, as VERA's are (BitMagic #165). rsi is memory. Uses eax, ecx.
via_update_irq proc
	movzx eax, byte ptr [rsi + V_IFR]
	and eax, 7fh
	movzx ecx, byte ptr [rsi + V_IER]
	test ecx, eax							; IER's bit 7 is always set, but IFR's is masked off
	jz no_irq

	or eax, 80h
	mov byte ptr [rsi + V_IFR], al
	or dword ptr [rdx].state.interrupt_hit, INTERRUPT_VIA
	ret

no_irq:
	mov byte ptr [rsi + V_IFR], al
	and dword ptr [rdx].state.interrupt_hit, 0ffffffefh		; ~INTERRUPT_VIA
	ret
via_update_irq endp

via_write_state proc
	mov rsi, [rdx].state.memory_ptr

	; timers
	mov ax, word ptr [rsi + V_T1_L]
	mov word ptr [rdx].state.via_t1counter_value, ax

	mov ax, word ptr [rsi + V_T1L_L]
	mov word ptr [rdx].state.via_t1counter_latch, ax
	
	mov ax, word ptr [rsi + V_T2_L]
	mov word ptr [rdx].state.via_t2counter_value, ax

	; dont get register in\out value, as its not stored in memory	

	ret
via_write_state endp

; todo: change to macro
; requires:
; r14 to be cpu clock
; rbx last cpu clock -- this doesn't appear to be true, need to get and keep this delta else where
; ----
; use rcx to keep track of if nmi is set
;
; Runs after every instruction, so it's aligned: the emulator's speed moved by 9% either way with where this landed, and
; aligned it's at the fast end, 9% faster than before (BitMagic #165). Only called, so the padding is never run.
align 16
via_step proc	
	xor rbx, rbx
	;movzx rcx, byte ptr [rdx].state.nmi
	;mov byte ptr [rdx].state.nmi_previous, cl
	movzx rdi, byte ptr [rsi + V_IFR]

	mov r13, qword ptr [rdx].state.clock_previous
	mov r12, r14
	sub r12, r13						; now has the delta

	;
	; Timer 1
	;
	movzx r13, byte ptr [rdx].state.via_timer1_running
	cmp r13, 1
	jne no_timer1_interrupt


	movzx rax, word ptr [rsi + V_T1_L]
	sub ax, r12w

	jnc timer1_not_zero ; jump if carry not set.
	mov ax, word ptr [rsi + V_T1L_L]
	mov word ptr [rsi + V_T1_L], ax

	or rdi, 01000000b

	movzx rax, byte ptr [rdx].state.via_timer1_continuous
	test rax, rax
	jnz timer1_alldone

	mov byte ptr [rdx].state.via_timer1_running, 0	; clear running flag if we're in one-shot mode

	jmp timer1_alldone

	no_timer1_interrupt:
	movzx rax, word ptr [rsi + V_T1_L]
	sub ax, r12w

	timer1_not_zero:
	mov word ptr [rsi + V_T1_L], ax

	timer1_alldone:

	;
	; Timer 2
	;
	movzx r13, byte ptr [rdx].state.via_timer2_pulsecount ; if in pulse mode, we dont dec here
	test r13, r13
	jnz timer2_alldone
	

	movzx r13, byte ptr [rdx].state.via_timer2_running
	test r13, r13
	jz no_timer2_interrupt

	mov ax, word ptr [rsi + V_T2_L]
	sub ax, r12w

	jnc timer2_not_zero

	mov ax, word ptr [rdx].state.via_t2counter_latch
	mov word ptr [rsi + V_T1_L], ax

	or rdi, 00100000b

	mov byte ptr [rdx].state.via_timer2_running, 0	; clear running flag

	no_timer2_interrupt:
	movzx rax, word ptr [rsi + V_T2_L]
	sub ax, r12w

	timer2_not_zero:
	mov word ptr [rsi + V_T2_L], ax

	timer2_alldone:

	; only a timer running out changes the IRQ here
	cmp dil, byte ptr [rsi + V_IFR]
	jne timer_flagged
	ret

timer_flagged:
	mov byte ptr [rsi + V_IFR], dil
	jmp via_update_irq
via_step endp

; rbx: address that was updated
; rsi: memory
via_timer1_counter_l proc
	mov r13b, byte ptr [rsi+rbx]		; copy value to latch
	mov byte ptr [rsi+V_T1L_L], r13b
	mov byte ptr [rsi+rbx], r12b		; counter is not affected until high byte is changed
	ret
via_timer1_counter_l endp

; reading T1C_L resets t1 interrupt flag
via_timer1_counter_l_read proc
	and byte ptr [rsi+V_IFR], 10111111b	; clear T1's flag
	jmp via_update_irq
via_timer1_counter_l_read endp

via_timer1_counter_h proc
	mov r13b, byte ptr [rsi+rbx]		; copy value to latch
	mov byte ptr [rsi+V_T1L_H], r13b

	mov r13w, word ptr [rsi+V_T1L_L]	; on high byte set, restart counter from latch
	mov word ptr [rsi+V_T1_L], r13w	

	mov byte ptr [rdx].state.via_timer1_running, 1	; mark as running
	ret
via_timer1_counter_h endp

via_timer1_latch_l proc
	ret
via_timer1_latch_l endp

via_timer1_latch_h proc	
	; writing T1L_H clears T1's flag, it doesn't copy the latch to the counter
	and byte ptr [rsi+V_IFR], 10111111b
	jmp via_update_irq
via_timer1_latch_h endp

via_timer2_latch_l proc
	mov r13b, byte ptr [rsi+rbx]
	mov byte ptr [rdx].state.via_t2counter_latch, r13b	; get value and store
	mov byte ptr [rsi+rbx], r12b				; counter is not affected
	ret
via_timer2_latch_l endp

via_timer2_latch_h proc
	mov r13b, byte ptr [rsi+rbx]
	mov byte ptr [rdx].state.via_t2counter_latch+1, r13b	; get value and store
	mov ax, word ptr [rdx].state.via_t2counter_latch
	mov word ptr [rsi+V_T2_L], ax							; copy value from latch to counter
	mov byte ptr [rdx].state.via_timer2_running, 1			; set running flag
	ret
via_timer2_latch_h endp

via_acl proc
	mov r13b, byte ptr [rsi+rbx]

	xor rax, rax
	test r13b, 01000000b
	setnz al
	mov byte ptr [rdx].state.via_timer1_continuous, al

	xor rax, rax
	test r13b, 10000000b
	setnz al
	mov byte ptr [rdx].state.via_timer1_pb7, al

	xor rax, rax
	test r13b, 00100000b
	setnz al
	mov byte ptr [rdx].state.via_timer2_pulsecount, al

	ret
via_acl endp

via_ifr proc
	movzx r13, byte ptr [rsi+rbx]		; get value written
	not r13d							; writing a 1 clears that flag
	and r12d, r13d						; the value before, less those
	mov byte ptr [rsi+rbx], r12b
	jmp via_update_irq					; bit 7 and the interrupt
via_ifr endp

via_ier proc
	mov r13b, byte ptr [rsi+rbx]		; get value
	test r13, 10000000b
	jz unset

	or r12, r13
	and r12, 7fh
	or r12, 80h		; bit 7 is always set
	mov byte ptr [rsi+rbx], r12b

	jmp via_update_irq

unset:
	xor r13, 0ffh
	and r12, r13
	and r12, 7fh
	or r12, 80h		; bit 7 is always set
	mov byte ptr [rsi+rbx], r12b
	jmp via_update_irq
via_ier endp

; Serial Bus
via_prb proc
	mov r13b, byte ptr [rsi+rbx]
	mov byte ptr [rsi+rbx], 080h ; we dont support the serial bus yet, so this is a good default state, and lets the kernal proceed
	ret
via_prb endp

; I2C
; Data Direction Register 0: input, 1: output.
; todo: maybe remove this as the joypad sets the values??
via_dra proc
	movzx r13, byte ptr [rsi+rbx]

	mov byte ptr [rdx].state.via_register_a_direction, r13b

	movzx rax, byte ptr [rdx].state.via_register_a_outvalue
	and eax, r13d											; mask off output bits

	xor r13b, 0ffh											; invert

	movzx r12, byte ptr [rdx].state.via_register_a_invalue
	and r12d, r13d											; mask off input bits
	or r12d, eax											; combine
	mov byte ptr [rsi+V_PRA], r12b
	mov byte ptr [rsi+V_ORA], r12b

	mov rax, r12
	call joypad_handledata
	jmp i2c_handledata	; this returns properly
via_dra endp

; writes to the registers are stored, but only show in memory depending on DRA (Data Direction Register)
via_pra proc
	movzx r13, byte ptr [rsi+rbx]
		
	mov byte ptr [rdx].state.via_register_a_outvalue, r13b	; store new value

	; I2C input bits follow output
	;mov r12, r13
	;and r12, 03h
	;mov al, byte ptr [rdx].state.via_register_a_invalue
	;and rax, 0fch
	;or rax, r12
	;mov byte ptr [rdx].state.via_register_a_invalue, al

	mov dil, byte ptr [rsi+V_DDRA]							
	and r13, rdi											; mask off bytes. 

	xor dil, 0ffh											; invert mask

	movzx rax, byte ptr [rdx].state.via_register_a_invalue		; get value in
	and rax, rdi

	or r13, rax												; merge two values and store
	mov byte ptr [rsi+rbx], r13b
	mov byte ptr [rsi+V_ORA], r13b	

	mov rax, r13
	call joypad_handledata
	jmp i2c_handledata	; this returns properly

via_pra endp
