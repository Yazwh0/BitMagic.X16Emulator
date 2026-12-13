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

; VERA's SPI flash, a W25Q16: 2MB, holding VERA's bitstreams. VERA's SPI chip select goes to it rather than the SD card
; when JP1 is closed, which is how VERA's flash is updated from the X16.
;
; Only what flash tools use: read ID (9F), unique ID (4B), read status (05), write enable and disable (06, 04), read
; (03), fast read (0B), page program (02), 4K and 64K erase (20, D8). It's never busy. As on the chip, programming can
; only clear bits and stays in its 256 byte page, and an erase happens when the chip is deselected, if the whole address
; was sent and writes were enabled. Programming and erasing clear the write enable latch.

VERA_FLASH_SIZE_MASK equ 1fffffh

.code

; A byte from the CPU in r13b, with JP1 closed. Puts the flash's reply in SPI_DATA.
vera_flash_data proc
	mov eax, dword ptr [rdx].state.spi_chipselect
	test eax, eax
	jz not_selected

	call vera_flash_transfer

	mov byte ptr [rsi+SPI_DATA], r13b
	mov dword ptr [rdx].state.spi_previousvalue, r13d
	ret

not_selected:
	mov r13d, 0ffh									; nothing drives the line
	mov byte ptr [rsi+SPI_DATA], r13b
	mov dword ptr [rdx].state.spi_previousvalue, r13d
	ret
vera_flash_data endp

; r13b out to the flash, r13 its reply.
vera_flash_transfer proc
	mov ebx, dword ptr [rdx].state.vera_flash_count
	test ebx, ebx
	jnz after_command

	; the first byte is the command
	movzx eax, r13b
	mov dword ptr [rdx].state.vera_flash_command, eax
	mov dword ptr [rdx].state.vera_flash_count, 1
	mov dword ptr [rdx].state.vera_flash_address, 0

	cmp al, 06h
	jne not_write_enable
	mov dword ptr [rdx].state.vera_flash_wel, 1
	jmp reply_ff
not_write_enable:
	cmp al, 04h
	jne reply_ff
	mov dword ptr [rdx].state.vera_flash_wel, 0
reply_ff:
	mov r13d, 0ffh
	ret

after_command:
	mov eax, dword ptr [rdx].state.vera_flash_command
	cmp al, 9fh
	je read_id
	cmp al, 05h
	je read_status
	cmp al, 4bh
	je unique_id
	cmp al, 03h
	je addressed
	cmp al, 0bh
	je addressed
	cmp al, 02h
	je addressed
	cmp al, 20h
	je addressed
	cmp al, 0d8h
	je addressed
	jmp reply_ff

read_id:											; Winbond, W25Q16
	lea eax, [ebx+1]
	mov dword ptr [rdx].state.vera_flash_count, eax
	mov r13d, 0efh
	cmp ebx, 1
	je done
	mov r13d, 040h
	cmp ebx, 2
	je done
	mov r13d, 015h
	cmp ebx, 3
	je done
	mov r13d, 0ffh
done:
	ret

read_status:										; never busy, so just the write enable latch, bit 1
	mov eax, dword ptr [rdx].state.vera_flash_wel
	add eax, eax
	mov r13d, eax
	ret

unique_id:											; four dummy bytes, then eight of ID
	lea eax, [ebx+1]
	mov dword ptr [rdx].state.vera_flash_count, eax
	mov r13d, ebx
	ret

addressed:
	cmp ebx, 4
	jae data

	; the address, high byte first
	mov eax, dword ptr [rdx].state.vera_flash_address
	shl eax, 8
	mov al, r13b
	and eax, VERA_FLASH_SIZE_MASK
	mov dword ptr [rdx].state.vera_flash_address, eax
	inc ebx
	mov dword ptr [rdx].state.vera_flash_count, ebx
	jmp reply_ff

data:
	mov eax, dword ptr [rdx].state.vera_flash_command
	cmp al, 03h
	je read_data
	cmp al, 0bh
	je fast_read
	cmp al, 02h
	je program
	jmp reply_ff									; an erase ignores anything after the address

fast_read:											; one dummy byte after the address
	cmp ebx, 4
	jne read_data
	mov dword ptr [rdx].state.vera_flash_count, 5
	jmp reply_ff

read_data:
	mov eax, dword ptr [rdx].state.vera_flash_address
	mov rbx, qword ptr [rdx].state.vera_flash_ptr
	movzx r13d, byte ptr [rbx + rax]
	inc eax
	and eax, VERA_FLASH_SIZE_MASK
	mov dword ptr [rdx].state.vera_flash_address, eax
	ret

program:
	mov eax, dword ptr [rdx].state.vera_flash_wel
	test eax, eax
	jz reply_ff

	mov eax, dword ptr [rdx].state.vera_flash_address
	mov rbx, qword ptr [rdx].state.vera_flash_ptr
	and byte ptr [rbx + rax], r13b					; programming can only clear bits
	inc al											; and wraps within the page
	mov dword ptr [rdx].state.vera_flash_address, eax
	mov dword ptr [rdx].state.vera_flash_written, 1
	jmp reply_ff
vera_flash_transfer endp

; The chip select changed with JP1 closed: r13d is the new select, 1 when selected.
vera_flash_select proc
	test r13d, r13d
	jnz finished									; selecting just starts a new command

	mov eax, dword ptr [rdx].state.vera_flash_count
	cmp eax, 4
	jb finished										; nothing happens without a whole address

	mov eax, dword ptr [rdx].state.vera_flash_wel
	test eax, eax
	jz finished

	mov eax, dword ptr [rdx].state.vera_flash_command
	cmp al, 02h
	je programmed
	cmp al, 20h
	je erase_4k
	cmp al, 0d8h
	je erase_64k
	jmp finished

erase_4k:
	mov eax, dword ptr [rdx].state.vera_flash_address
	and eax, VERA_FLASH_SIZE_MASK and not 0fffh
	mov r13d, 1000h
	jmp erase

erase_64k:
	mov eax, dword ptr [rdx].state.vera_flash_address
	and eax, VERA_FLASH_SIZE_MASK and not 0ffffh
	mov r13d, 10000h

erase:
	mov rbx, qword ptr [rdx].state.vera_flash_ptr
	add rbx, rax
erase_loop:
	mov byte ptr [rbx], 0ffh
	inc rbx
	dec r13d
	jnz erase_loop
	mov dword ptr [rdx].state.vera_flash_written, 1

programmed:
	mov dword ptr [rdx].state.vera_flash_wel, 0

finished:
	mov dword ptr [rdx].state.vera_flash_count, 0
	mov dword ptr [rdx].state.vera_flash_command, 0
	ret
vera_flash_select endp
