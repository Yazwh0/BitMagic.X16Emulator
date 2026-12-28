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

LSR_DataReady equ 00000001b
LSR_Empty equ 01100000b

IIR_RDA  equ 0001b
IIR_THRE equ 0010b

UART_Buffer equ 0
UART_IER equ 1
UART_IIR equ 2
UART_LCR equ 3
UART_MCR equ 4
UART_LSR equ 5
UART_MSR equ 6
UART_SCR equ 7

UART_Divisor_L equ 0
UART_Divisor_H equ 1

NO_DIVISOR equ 00000efffh

uart struct

	zimodem			qword ?			; pointer to a zimodem struct instance (see zimodem.asm)
	io_start		qword ?			; pointer to the start of the io range in memory
	cpu_state		qword ?			; pointer to the main state object for interrupt handling

	read_index_inbound	dword ?
	write_index_inbound	dword ?

	read_index_outbound	dword ?
	write_index_outbound dword ?

	buffer_inbound	byte 16 dup (?)	; buffer
	buffer_outbound	byte 16 dup (?)	; buffer

	stop_bits		dword ?
	parity			dword ?
	empty_inbound	dword ?
	empty_outbound  dword ?

	cpu_ticks		dword ?			; number of ticks per byte. 8000000 / 921600 / (2 + 8 + parity + stopbits)

	divisor_latch	dword ?
	divisor			dword ?

	receive_byte	dword ?			; so we can present the byte on a divisor switch
	interrupt_rda_enabled dword ?
	interrupt_thre_enabled dword ?

	fifo_trigger	dword ?
	fifo_enbled		dword ?

uart ends

include zimodem.asm	; must come after uart struct above

calculate_baudrate macro
	local baud_zero, set_value

	push rcx
	mov eax, [rdx].uart.stop_bits
	mov ecx, [rdx].uart.parity
	lea ecx, [rax + rcx + 8+2] ; 1 start + 8 data + 1 mandatory stop
	imul rax, rcx, 8000000

	push rdx
	movzx ecx, word ptr [rdx].uart.divisor	; read before edx is zeroed for the divide
	test ecx, ecx
	jz baud_zero

	; cpu ticks = 8000_000 * frame size * division / 921_600
	imul rax, rcx
	mov ecx, 921600
	xor edx, edx
	div rcx
	jmp set_value
baud_zero:
	mov eax, NO_DIVISOR
set_value:
	pop rdx

	mov [rdx].uart.cpu_ticks, eax
	pop rcx
endm

; initialises the uart.
; in: rax, address of the card in x16, eg 0x9fe0.
;     rdx, pointer to state 
uart_init proc

	push rdx

	; set io range
	; Each copy below applies the same "source_base - live_base" correction io_init uses
	; (see the comment there): io_read/io_readwrite/io_write hold link-time-constant
	; deltas relative to their own position, so the correction turns them into deltas
	; relative to the live table being patched -- no absolute address involved anywhere,
	; so this is correct regardless of where this module ends up loaded.
	mov rcx, rax
	and rcx, 0ffh ; need io range address
	shl rcx, 3
	mov rbx, 0

	lea r8, io_read
	lea r9, io_registers_read
	mov r10, r8
	sub r10, r9							; r10 = source_base - live_base
	add r9, rcx						; add on output offset
copy_read_loop:
	mov rcx, [r8 + rbx * 8]
	add rcx, r10
	mov [r9 + rbx * 8], rcx
	inc rbx
	cmp rbx, 8
	jne copy_read_loop

	mov rcx, rax
	and rcx, 0ffh ; need io range address
	shl rcx, 3
	mov rbx, 0

	lea r8, io_readwrite
	lea r9, io_registers_readwrite
	mov r10, r8
	sub r10, r9
	add r9, rcx						; add on output offset
copy_readwrite_loop:
	mov rcx, [r8 + rbx * 8]
	add rcx, r10
	mov [r9 + rbx * 8], rcx
	inc rbx
	cmp rbx, 8
	jne copy_readwrite_loop

	mov rcx, rax
	and rcx, 0ffh ; need io range address
	shl rcx, 3
	mov rbx, 0

	lea r8, io_write
	lea r9, io_registers_write
	mov r10, r8
	sub r10, r9
	add r9, rcx						; add on output offset
copy_write_loop:
	mov rcx, [r8 + rbx * 8]
	add rcx, r10
	mov [r9 + rbx * 8], rcx
	inc rbx
	cmp rbx, 8
	jne copy_write_loop

	mov rbx, rdx
	mov rdx, [rdx].state.uart

    add rax, [rbx].state.memory_ptr

	mov [rdx].uart.cpu_state, rbx
	mov [rdx].uart.io_start, rax	; address of 0x9fe0
	mov [rdx].uart.empty_inbound, 1
	mov [rdx].uart.empty_outbound, 1
	mov byte ptr [rax + UART_IIR], IIR_THRE
	mov byte ptr [rax + UART_LSR], LSR_Empty
	mov byte ptr [rax + UART_MSR], 00110000b

	; set a default for now
	mov [rdx].uart.cpu_ticks, NO_DIVISOR
	mov [rdx].uart.read_index_inbound, 0
	mov [rdx].uart.write_index_inbound, 0
	mov [rdx].uart.read_index_outbound, 0
	mov [rdx].uart.write_index_outbound, 0

	mov rdx, [rdx].uart.zimodem
	call zimodem_init

	pop rdx
	ret

uart_init endp

io_read:
	wifi_r_9fe0 qword uart_read_00 - io_read
	wifi_r_9fe1 qword io_r_readmemory - io_read
	wifi_r_9fe2 qword uart_iir_afterread - io_read
	wifi_r_9fe3 qword io_r_readmemory - io_read
	wifi_r_9fe4 qword io_r_readmemory - io_read
	wifi_r_9fe5 qword io_r_readmemory - io_read
	wifi_r_9fe6 qword uart_msr_afterread - io_read
	wifi_r_9fe7 qword io_r_readmemory - io_read

io_readwrite:
	wifi_rw_9fe0 qword uart_write_00 - io_readwrite
	wifi_rw_9fe1 qword uart_dlm_ier_write - io_readwrite ; todo: make this RW work properly
	wifi_rw_9fe2 qword uart_fcr_write - io_readwrite
	wifi_rw_9fe3 qword uart_lcr_write - io_readwrite
	wifi_rw_9fe4 qword uart_mcr_write - io_readwrite
	wifi_rw_9fe5 qword uart_lsr_write - io_readwrite
	wifi_rw_9fe6 qword uart_msr_write - io_readwrite
	wifi_rw_9fe7 qword io_rw_readmemory - io_readwrite

io_write:
	wifi_w_9fe0 qword uart_write_00 - io_write 
	wifi_w_9fe1 qword uart_dlm_ier_write - io_write 
	wifi_w_9fe2 qword uart_fcr_write - io_write 
	wifi_w_9fe3 qword uart_lcr_write - io_write 
	wifi_w_9fe4 qword uart_mcr_write - io_write 
	wifi_w_9fe5 qword uart_lsr_write - io_write 
	wifi_w_9fe6 qword uart_msr_write - io_write 
	wifi_w_9fe7 qword io_w_unsupported - io_write 

; ticks at the baud rate of the modem
; pull one byte from zimodem if available
; we use flow control here, so we never overflow. if fifo is full then don't read.
; set the LSR flags depending on the state of the FIFO. we can assume they are correct on entry.
;
uart_tick proc

	cmp [rdx].uart.fifo_enbled, 0
	je just_exit

	push r12
	push r13

	mov r12, rdx
	mov r13, [r12].uart.zimodem
	mov eax, [r12].uart.empty_outbound
	xor eax, 1
	or eax, [r13].zimodem.data_available
	jz fast_exit						; nothing queued from the modem

slow_path:
	push rbp
	mov  rbp, rsp
	and  rsp, -16

	push rbx
	push rcx
	push rdx
	push rsi						; Windows functions keep rsi and rdi, but managed ones on Linux don't
	push rdi
	push r8
	push r9
	push r10
	push r11
	sub rsp, 28h					; shadow space, and 8 to keep the stack aligned after 9 pushes

	mov ebx, [r12].uart.write_index_inbound
	cmp [r12].uart.empty_inbound, 0
	jne do_read						; empty -> guaranteed room

	cmp ebx, [r12].uart.read_index_inbound
	je done_read						; not empty & write==read -> full, retry next tick

do_read:
	; read a byte into the buffer, if there is nothign to read, then head out.
	mov rcx, [r13].zimodem.handle
	call [r13].zimodem.zimodem_host_rx_read
	cmp eax, -1
	je nothing_returned

	lea edi, [rbx + 1]
	and edi, 16-1

	mov byte ptr [r12].uart.buffer_inbound[rbx], al
	mov [r12].uart.write_index_inbound, edi

	mov rcx, [r12].uart.io_start
	; if the fifo was empty, then present the new byte
	cmp [r12].uart.empty_inbound, 0
	je not_empty

	cmp [r12].uart.divisor_latch, 0
	jne dont_set_buffer
	mov byte ptr [rcx + UART_Buffer], al
dont_set_buffer:
	mov byte ptr [r12].uart.receive_byte, al

not_empty:
	mov [r12].uart.empty_inbound, 0
	or byte ptr [rcx + UART_LSR], LSR_DataReady		; leave THRE/TEMT as they are

	; now need to compare vs fifo_trigger, cant be empty here
	sub edi, [r12].uart.read_index_inbound
	mov ecx, 16
	and edi, 16-1
	cmovz edi, ecx

	cmp edi, [r12].uart.fifo_trigger
	jl nothing_returned

	; set interrupt and IIR on interface
	mov rcx, [r12].uart.io_start
	or byte ptr [rcx + UART_IIR], IIR_RDA

	cmp [r12].uart.interrupt_rda_enabled, 0
	je nothing_returned

	mov rdi, [r12].uart.cpu_state
	or [rdi].state.interrupt_hit, INTERRUPT_UART_RDA

nothing_returned:
	; see if there is more data
	mov rcx, [r13].zimodem.handle
	mov [r13].zimodem.data_available, 0
	call [r13].zimodem.zimodem_host_rx_available
	test eax, eax
	jz done_read			; nothing available

	mov [r13].zimodem.data_available, 1					; needs to be a constant to avoid race

done_read:

	; now need to pull a byte out of the outbound fifo if there are any
	; both write and reads to this fifo happen on the same thread, so we are threadsafe here.

	mov eax, [r12].uart.empty_outbound
	test eax, eax
	jnz slow_exit

	mov ebx, [r12].uart.read_index_outbound
	lea edi, [rbx + 1]
	and edi, 16-1
	mov [r12].uart.read_index_outbound, edi

	cmp edi, [r12].uart.write_index_outbound
	jne output_not_empty

	mov [r12].uart.empty_outbound, 1
	mov rcx, [r12].uart.io_start
	or byte ptr [rcx + UART_LSR], LSR_Empty
	or byte ptr [rcx + UART_IIR], IIR_THRE

	cmp [r12].uart.interrupt_thre_enabled, 0
	je output_not_empty

	mov rcx, [r12].uart.cpu_state
	or [rcx].state.interrupt_hit, INTERRUPT_UART_THRE

output_not_empty:
	movzx rax, [r12].uart.buffer_outbound[rbx]

	mov [r13].zimodem.data_tx, eax
	mov rcx, [r13].zimodem.handle
	lea rdx, [r13].zimodem.data_tx
	mov r8, 1
	call [r13].zimodem.zimodem_host_write_serial

	mov [r13].zimodem.data_tx_error, eax

slow_exit:
	add rsp, 28h
	pop r11
	pop r10
	pop r9
	pop r8
	pop rdi
	pop rsi
	pop rdx
	pop rcx
	pop rbx

	mov rsp, rbp
	pop rbp

	pop r13
	pop r12

	mov eax, [rdx].uart.cpu_ticks
	ret

fast_exit:

	pop r13
	pop r12

just_exit:
	mov eax, [rdx].uart.cpu_ticks
	ret

uart_tick endp

; in: rdx = pointer to uart struct
;	   al = byte to send
uart_write proc

	cmp [rdx].uart.divisor_latch, 0
	jne set_divisor

	push rbx

	; clear THRE
	mov rbx, [rdx].uart.io_start
	and byte ptr [rbx + UART_LSR], NOT LSR_Empty
	and byte ptr [rbx + UART_IIR], NOT IIR_THRE
	mov rdi, [rdx].uart.cpu_state
	and [rdi].state.interrupt_hit, NOT INTERRUPT_UART_THRE

	mov ebx, [rdx].uart.write_index_outbound

	cmp [rdx].uart.empty_outbound, 1
	je do_write

	cmp ebx, [rdx].uart.read_index_outbound
	je overrun

do_write:
	lea edi, [rbx + 1]
	and edi, 16-1
	mov [rdx].uart.write_index_outbound, edi
	mov [rdx].uart.empty_outbound, 0

	mov byte ptr [rdx].uart.buffer_outbound[rbx], al

	pop rbx
	ret

overrun:
	; ignore the write as the fifo is full
	pop rbx
	ret

set_divisor:

	mov byte ptr [rdx].uart.divisor, al
	calculate_baudrate

	ret

uart_write endp

; pull a byte from the buffer if there is one available.
; set the next byte if there is one in the fifo
; if not then set the LSR correctly
; in: rdx = pointer to struct
uart_after_read proc

	cmp [rdx].uart.empty_inbound, 0
	jne nothing_todo					; empty == 1 -> FIFO already empty, nothing to advance

	; advance past the byte the CPU just consumed
	mov ecx, [rdx].uart.read_index_inbound
	inc ecx
	and ecx, 16-1
	mov [rdx].uart.read_index_inbound, ecx

	cmp ecx, [rdx].uart.write_index_inbound
	je went_empty						; caught up to write -> now empty

	; check and clear interrupt if necessary
	mov edi, [rdx].uart.write_index_inbound
	sub edi, ecx
	and edi, 16-1
	cmp edi, [rdx].uart.fifo_trigger
	jge no_trigger

	mov rdi, [rdx].uart.io_start
	and byte ptr [rdi + UART_IIR], NOT IIR_RDA
	mov rdi, [rdx].uart.cpu_state
	and [rdi].state.interrupt_hit, NOT INTERRUPT_UART_RDA

no_trigger:
	; set the new byte in memory
	mov al, byte ptr [[rdx].uart.buffer_inbound + rcx]
	mov rcx, [rdx].uart.io_start
	cmp [rdx].uart.divisor_latch, 0
	jne dont_set_buffer
	mov byte ptr [rcx + UART_Buffer], al
dont_set_buffer:
	mov byte ptr [rdx].uart.receive_byte, al

nothing_todo:
	ret

went_empty:
	; set empty and ensure data ready is clear
	mov [rdx].uart.empty_inbound, 1
	mov rcx, [rdx].uart.io_start
	and byte ptr [rcx + UART_LSR], NOT LSR_DataReady

	; always unset the interrupt
	and byte ptr [rcx + UART_IIR], NOT IIR_RDA
	mov rdx, [rdx].uart.cpu_state
	and [rdx].state.interrupt_hit, NOT INTERRUPT_UART_RDA

went_empty_done:
	ret

uart_after_read endp

; in: rdx = pointer to the state struct NOT uart struct
uart_nochange proc
	mov byte ptr [rsi + rbx], r12b
	ret
uart_nochange endp

; in: rdx = pointer to the state struct NOT uart struct
;     r12b = previous value in memory, which will need to be written back
uart_dlm_ier_write proc

	movzx eax, byte ptr [rsi + rbx]

	push rdx

	mov rdx, [rdx].state.uart
	cmp [rdx].uart.divisor_latch, 0
	jne set_divisor

	push r12
	push rdi
	push rbx

	and eax, 1111b	
	mov byte ptr [rsi + rbx], al

	mov r12, [rdx].uart.io_start
	movzx r12, byte ptr [r12 + UART_IIR]

	; need to set the interrupt_hit depending on if the interrupt is on (can use r12b) and the enabled flag
	mov edi, eax
	and edi, 1
	mov [rdx].uart.interrupt_rda_enabled, edi

	and edi, r12d
	shl edi, 6

	mov rbx, [rdx].uart.cpu_state
	and [rbx].state.interrupt_hit, NOT INTERRUPT_UART_RDA
	or [rbx].state.interrupt_hit, edi

thre:
	and eax, 0010b
	shr eax, 1
	mov [rdx].uart.interrupt_thre_enabled, eax

	shr r12d, 1
	and r12d, 1
	and r12d, eax
	shl r12d, 7

	and [rbx].state.interrupt_hit, NOT INTERRUPT_UART_THRE
	or [rbx].state.interrupt_hit, r12d

exit:
	pop rbx
	pop rdi
	pop r12
	pop rdx
	ret

set_divisor:
	mov byte ptr [rdx].uart.divisor + 1, al

	calculate_baudrate

	pop rdx
	ret

uart_dlm_ier_write endp

; in: rdx = pointer to the state struct NOT uart struct
uart_iir_afterread proc
	; always clear THRE interrupt if its set
	and [rdx].state.interrupt_hit, NOT INTERRUPT_UART_THRE

	push rdx
	mov rdx, [rdx].state.uart
	mov rdx, [rdx].uart.io_start
	and byte ptr [rdx + UART_IIR], NOT IIR_THRE

	pop rdx

	ret
uart_iir_afterread endp

; in: rdx = pointer to the state struct NOT uart struct
uart_fcr_write proc
	push rdx
	push rcx
	push r12

	movzx eax, byte ptr [rsi + rbx]
	; preserve the currenct value, FCR is write only
	mov byte ptr [rsi + rbx], r12b

	mov r12, rdx
	mov rdx, [rdx].state.uart

	; fifo enable
	mov ebx, eax
	and ebx, 1
	mov [rdx].uart.fifo_enbled, ebx
	mov rcx, [rdx].uart.io_start

	mov ebx, eax
	test ebx, 2
	jz no_inbound_clear

	mov [rdx].uart.read_index_inbound, 0
	mov [rdx].uart.write_index_inbound, 0
	mov [rdx].uart.empty_inbound, 1
	
	and byte ptr [rcx + UART_LSR], NOT LSR_DataReady

	; always unset the interrupt
	and byte ptr [rcx + UART_IIR], NOT IIR_RDA
	and [r12].state.interrupt_hit, NOT INTERRUPT_UART_RDA

no_inbound_clear:

	test ebx, 4
	jz no_outbound_clear

	mov [rdx].uart.read_index_outbound, 0
	mov [rdx].uart.write_index_outbound, 0
	mov [rdx].uart.empty_outbound, 1

	or byte ptr [rcx + UART_LSR], LSR_Empty
	or byte ptr [rcx + UART_IIR], IIR_THRE

	cmp [rdx].uart.interrupt_thre_enabled, 0
	je no_outbound_clear

	or [r12].state.interrupt_hit, INTERRUPT_UART_THRE

no_outbound_clear:
	mov ebx, eax
	shr ebx, 6

	; ebx now has the offset
	lea rdi, fifo_trigger_level
	mov ebx, dword ptr [rdi + rbx * 4]
	mov [rdx].uart.fifo_trigger, ebx

	cmp [rdx].uart.empty_inbound, 0
	jne exit									; if the inbound is empty, no need to recheck

	mov eax, [rdx].uart.write_index_inbound
	sub eax, [rdx].uart.read_index_inbound
	and eax, 16-1
	cmp ebx, eax
	jge turn_off

	mov rdi, [rdx].uart.io_start
	or byte ptr [rdi + UART_IIR], IIR_RDA

	cmp [rdx].uart.interrupt_rda_enabled, 0
	je turn_off_interrupt

	mov rdi, [rdx].uart.cpu_state
	or [rdi].state.interrupt_hit, INTERRUPT_UART_RDA

	pop r12
	pop rcx
	pop rdx
	ret

turn_off:
	mov rdi, [rdx].uart.io_start
	and byte ptr [rdi + UART_IIR], NOT IIR_RDA
turn_off_interrupt:
	mov rdi, [rdx].uart.cpu_state
	and [rdi].state.interrupt_hit, NOT INTERRUPT_UART_RDA

exit:
	pop r12
	pop rcx
	pop rdx
	ret
uart_fcr_write endp

uart_lcr_write proc
	movzx eax, byte ptr [rsi + rbx]

	push rdx
	push rbx

	mov ebx, eax
	shr ebx, 7
	mov rdx, [rdx].state.uart
	mov byte ptr [rdx].uart.divisor_latch, bl

	pop rbx
	pop rdx

	ret
uart_lcr_write endp

uart_mcr_write proc
	movzx eax, byte ptr [rsi + rbx]
	and al, 11111011b
	mov byte ptr [rsi + rbx], al

	ret
uart_mcr_write endp

uart_lsr_write proc
	movzx eax, byte ptr [rsi + rbx]
	mov byte ptr [rsi + rbx], r12b
	ret
uart_lsr_write endp

uart_msr_afterread proc
	movzx eax, byte ptr [rsi + rbx]
	and al, 11110000b
	mov byte ptr [rsi + rbx], al
	ret
uart_msr_afterread endp

uart_msr_write proc
;	movzx eax, byte ptr [rsi + rbx]
	mov byte ptr [rsi + rbx], r12b
	ret
uart_msr_write endp

align 4
fifo_trigger_level:
dd 1, 4, 8, 14
