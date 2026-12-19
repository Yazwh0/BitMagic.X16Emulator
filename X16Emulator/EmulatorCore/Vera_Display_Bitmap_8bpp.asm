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


writepixel_8bpp_bitmap macro pixeloutput, outputoffset
	local skip
	local no_offset
	movzx r13, bl
	test r13, r13		; colours 1 to 15 get the offset: 0 stays transparent
	jz no_offset
	cmp r13, 15
	ja no_offset
	add r13, r11
	no_offset:

	cmp r13b, 12
	jne skip
	mov r13b, r13b
	skip:

	mov byte ptr [rsi + r15 + pixeloutput + outputoffset], r13b
	shr ebx, 8
endm

layer0_8bpp_bmp_render proc
	; ebx contains the pixel data - 32bits worth
	; r15 is the buffer position
	mov rsi, [rdx].state.memory_ptr
	movzx r11, byte ptr [rsi + L0_HSCROLL_H]		; get offset
	t256c_offset 0, r11
	shl r11, 4

	mov rsi, [rdx].state.display_buffer_ptr

	writepixel_8bpp_bitmap 00, BUFFER_LAYER0
	writepixel_8bpp_bitmap 01, BUFFER_LAYER0
	writepixel_8bpp_bitmap 02, BUFFER_LAYER0
	writepixel_8bpp_bitmap 03, BUFFER_LAYER0

	mov eax, 4

	ret

layer0_8bpp_bmp_render endp

layer1_8bpp_bmp_render proc
	; ebx contains the pixel data - 32bits worth
	; r15 is the buffer position
	mov rsi, [rdx].state.memory_ptr
	movzx r11, byte ptr [rsi + L1_HSCROLL_H]		; get offset
	t256c_offset 1, r11
	shl r11, 4

	mov rsi, [rdx].state.display_buffer_ptr

	writepixel_8bpp_bitmap 00, BUFFER_LAYER1
	writepixel_8bpp_bitmap 01, BUFFER_LAYER1
	writepixel_8bpp_bitmap 02, BUFFER_LAYER1
	writepixel_8bpp_bitmap 03, BUFFER_LAYER1

	mov eax, 4

	ret

layer1_8bpp_bmp_render endp