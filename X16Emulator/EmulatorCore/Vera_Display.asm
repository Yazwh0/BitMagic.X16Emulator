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

.code
include State.asm

; rax  : scratch
; rbx  : scratch
; rcx  : loop target
; rdx  : state object 
; rsi  : memory context (changable)
; rdi  : display
; r8   : scratch
; r9   : output offset
; r10  : scratch
; r11  : x
; r12  : y
; r13  : scratch
; r14  : scratch
; r15  : buffer render output position for rendering in\out of buffer




SCREEN_WIDTH		equ 800
SCREEN_HEIGHT		equ 525
SCREEN_DOTS			equ SCREEN_WIDTH * SCREEN_HEIGHT
RENDER_RESET		equ SCREEN_DOTS - 800

; Screen is RGBA so * 4.
SCREEN_BUFFER_SIZE	equ SCREEN_DOTS * 4
BACKGROUND			equ 0
SPRITE_L1			equ SCREEN_BUFFER_SIZE
LAYER0				equ SCREEN_BUFFER_SIZE * 2
SPRITE_L2			equ SCREEN_BUFFER_SIZE * 3
LAYER1				equ SCREEN_BUFFER_SIZE * 4
SPRITE_L3			equ SCREEN_BUFFER_SIZE * 5
SPRITE_DEBUG		equ SCREEN_BUFFER_SIZE * 6

VISIBLE_WIDTH		equ 640
VISIBLE_HEIGHT		equ 480

VBLANK				equ 480

; Buffer is colour index. one line being rendered, the other being output
BUFFER_SIZE			equ 2048 * 2			; use 2048, so we can toggle high bit to switch, also needs to be wide enough for scaling of $ff
BUFFER_LAYER0		equ 0
BUFFER_LAYER1		equ BUFFER_SIZE * 1
BUFFER_SPRITE_VALUE	equ BUFFER_SIZE * 2
BUFFER_SPRITE_DEPTH	equ BUFFER_SIZE * 3
BUFFER_SPRITE_COL	equ BUFFER_SIZE * 4
BUFFER_SPRITE_DEBUG equ BUFFER_SIZE * 5

STATE_WAIT_START		equ 0
STATE_FETCH_MAP			equ 1
STATE_FETCH_MAP_WAIT	equ 2
STATE_FETCH_TILE		equ 3
STATE_FETCH_TILE_WAIT	equ 4
STATE_RENDER_TILE		equ 5
STATE_FETCH_BITMAP		equ 6
STATE_FETCH_BITMAP_WAIT equ 7
STATE_RENDER_BITMAP		equ 8
; How many pixels VERA draws from one fetched word, at one a clock: 32 bits over the colour depth, and in tile modes
; no more than a tile is wide. Bitmaps by colour depth, then tiles by colour depth and tile width (8, 16).
layer_word_pixels_bitmap:
	db 32, 16, 8, 4
layer_word_pixels_tile:
	db 8, 16,  8, 16,  8, 8,  4, 4

; r8 = the pixels in a word of layer N in its current mode (layer_renderer.v, pixels_per_word). Uses r10.
layer_word_pixels macro n
	local tile, done
	movzx r8, byte ptr [rdx].state.layer&n&_colourDepth
	cmp byte ptr [rdx].state.layer&n&_bitmapMode, 0
	je tile
	lea r10, layer_word_pixels_bitmap
	movzx r8, byte ptr [r10 + r8]
	jmp done
tile:
	shl r8, 1
	movzx r10, byte ptr [rdx].state.layer&n&_tileWidth
	add r8, r10
	lea r10, layer_word_pixels_tile
	movzx r8, byte ptr [r10 + r8]
done:
endm

; eax = layer N's colour depth, bitmap mode and T256C bit. Uses r10.
layer_mode_key macro n
	movzx eax, byte ptr [rdx].state.layer&n&_colourDepth
	movzx r10d, byte ptr [rdx].state.layer&n&_bitmapMode
	shl r10d, 2
	or eax, r10d
	mov r10d, dword ptr [rdx].state.layer&n&_t256c
	and r10d, 1
	shl r10d, 3
	or eax, r10d
endm

; VERA steps its fetches through the line with a tile count and a word count in the tile (layer_renderer.v,
; htile_cnt_r and word_cnt_r), apart from where it draws, so they part when a mode change makes a word longer or
; shorter, or leaves the word count past the new mode's last word. The emulator starts at the first word on screen,
; so the word count starts at the word its first pixel on screen is in: the fine scroll in, less any word carried in
; from the line before, as that pushes the line's own words right. Uses rax, r8 and r10.
layer_counters_start macro n
	local done, off
	mov dword ptr [rdx].state.layer&n&_htile, 0
	mov dword ptr [rdx].state.layer&n&_wordcnt, 0
	mov dword ptr [rdx].state.layer&n&_first, 1
	mov dword ptr [rdx].state.layer&n&_first_off, 0
	cmp byte ptr [rdx].state.layer&n&_bitmapMode, 0
	jne done
	movzx eax, word ptr [rdx].state.layer&n&_line_fine
	movzx r10d, word ptr [rdx].state.layer&n&_carry
	and r10d, LAYER_CARRY_MASK
	sub eax, r10d
	jns off
	xor eax, eax
off:
	mov dword ptr [rdx].state.layer&n&_first_off, eax
	push rax
	layer_word_pixels n
	pop rax
	xor r10d, r10d
	dec r8d
	bsr r10d, r8d
	inc r10d							; log2 of the word's pixels
	push rcx
	mov ecx, r10d
	shr eax, cl
	pop rcx
	and eax, 3
	mov dword ptr [rdx].state.layer&n&_wordcnt, eax
done:
endm

; r11d = layer N's fetch position from its counters, less the fine scroll add_hscroll puts back: the tile, the word in
; it, and for the line's first word where the fine scroll is in that word. Uses rax, r8 and r10.
layer_fetch_pos macro n
	local w8, not_first
	layer_word_pixels n
	mov eax, dword ptr [rdx].state.layer&n&_wordcnt
	imul eax, r8d
	mov r11d, dword ptr [rdx].state.layer&n&_htile
	shl r11d, 3
	mov r10d, 7
	cmp byte ptr [rdx].state.layer&n&_tileWidth, 0
	je w8
	shl r11d, 1
	mov r10d, 15
w8:
	and eax, r10d						; the word in the tile, as hflipped_word_cnt picks it
	add r11d, eax
	cmp dword ptr [rdx].state.layer&n&_first, 0
	je not_first
	mov eax, dword ptr [rdx].state.layer&n&_first_off
	dec r8d
	and eax, r8d
	add r11d, eax
not_first:
	movzx eax, word ptr [rdx].state.layer&n&_line_fine
	sub r11d, eax
endm

; After a word is drawn: VERA moves to the next tile when the word count is at the mode's last word, else to the next
; word of the same tile, whatever the mode was when it was fetched. Jumps to target for the next tile. Uses rax, r8.
layer_next_word macro n, target
	local tile8, w8, more
	mov dword ptr [rdx].state.layer&n&_first, 0
	mov eax, dword ptr [rdx].state.layer&n&_htile
	mov dword ptr [rdx].state.layer&n&_step_htile, eax
	mov eax, dword ptr [rdx].state.layer&n&_wordcnt
	mov dword ptr [rdx].state.layer&n&_step_wordcnt, eax
	layer_last_word n
	mov eax, dword ptr [rdx].state.layer&n&_wordcnt
	cmp eax, r8d
	jne more
	mov dword ptr [rdx].state.layer&n&_wordcnt, 0
	inc dword ptr [rdx].state.layer&n&_htile
	jmp target
more:
	inc eax
	and eax, 3
	mov dword ptr [rdx].state.layer&n&_wordcnt, eax
endm

; r8d = the count of layer N's last word in a tile line in its mode now (words_per_line_minus1).
layer_last_word macro n
	local tile8, w8
	mov r8d, 1							; words_per_line: 1 and 2bpp, and 8 wide 4bpp
	movzx eax, byte ptr [rdx].state.layer&n&_colourDepth
	cmp eax, 2
	jb tile8
	je w8
	mov r8d, 2							; 8bpp
w8:
	cmp byte ptr [rdx].state.layer&n&_tileWidth, 0
	je tile8
	shl r8d, 1							; 16 wide
tile8:
	dec r8d
endm

; The mode changed before VERA's RENDER of the word the emulator has started: step layer N's counters again in the new
; mode, and if the next fetch isn't made yet, set it from them. Uses rax, r8.
layer_restep macro n
	local more, set, apply, skip
	mov eax, dword ptr [rdx].state.layer&n&_step_htile
	mov dword ptr [rdx].state.layer&n&_htile, eax
	mov eax, dword ptr [rdx].state.layer&n&_step_wordcnt
	mov dword ptr [rdx].state.layer&n&_wordcnt, eax
	layer_last_word n
	mov eax, dword ptr [rdx].state.layer&n&_wordcnt
	cmp eax, r8d
	jne more
	mov dword ptr [rdx].state.layer&n&_wordcnt, 0
	inc dword ptr [rdx].state.layer&n&_htile
	mov r8d, STATE_FETCH_TILE
	cmp dword ptr [rdx].state.layer&n&_column_odd, 0
	je set
	mov r8d, STATE_FETCH_MAP
	jmp set
more:
	inc eax
	and eax, 3
	mov dword ptr [rdx].state.layer&n&_wordcnt, eax
	mov r8d, STATE_FETCH_TILE
set:
	cmp dword ptr [rdx].state.layer&n&_state, STATE_FETCH_TILE
	je apply
	cmp dword ptr [rdx].state.layer&n&_state, STATE_FETCH_MAP
	jne skip
apply:
	mov dword ptr [rdx].state.layer&n&_state, r8d
skip:
endm

; Keeps the word layer N is about to draw as VERA holds it: the fetched data less the other tile lines in it, chosen
; by the mode now (lines_per_word), and the map entry's top byte, or a bitmap's palette offset. eax is the map entry,
; ebx the data, r10 the word's first pixel drawn and r15 where it goes.
layer_word_store macro n, prev:=<1>
	local tile, no_flip, depth1, lines4, lines2, keep, narrow, half, store, done
	push rcx
	push r8
	if prev
	mov ecx, dword ptr [rdx].state.layer&n&_word_data
	mov dword ptr [rdx].state.layer&n&_prev_data, ecx
	mov ecx, dword ptr [rdx].state.layer&n&_word_map
	mov dword ptr [rdx].state.layer&n&_prev_map, ecx
	mov ecx, dword ptr [rdx].state.layer&n&_word_buf
	mov dword ptr [rdx].state.layer&n&_prev_buf, ecx
	mov ecx, dword ptr [rdx].state.layer&n&_word_first
	mov dword ptr [rdx].state.layer&n&_prev_first, ecx
	mov ecx, dword ptr [rdx].state.layer&n&_ended
	mov dword ptr [rdx].state.layer&n&_joined, ecx
	endif
	mov dword ptr [rdx].state.layer&n&_word_buf, r15d
	mov r8d, dword ptr [rdx].state.layer&n&_tile_word
	cmp byte ptr [rdx].state.layer&n&_bitmapMode, 0
	je tile
	mov dword ptr [rdx].state.layer&n&_word_data, r8d
	mov dword ptr [rdx].state.layer&n&_word_first, 0
	movzx ecx, word ptr [rdx].state.layer&n&_hscroll
	shr ecx, 4
	and ecx, 0f0h
	mov dword ptr [rdx].state.layer&n&_word_map, ecx
	jmp done
tile:
	mov dword ptr [rdx].state.layer&n&_word_first, r10d
	mov ecx, dword ptr [rdx].state.layer&n&_tile_line	; vflipped_line_idx, in the mode now
	cmp byte ptr [rdx].state.layer&n&_colourDepth, 0
	je no_flip
	test eax, 800h
	jz no_flip
	not ecx
no_flip:
	cmp byte ptr [rdx].state.layer&n&_colourDepth, 1	; lines_per_word, in the mode now
	ja keep
	je depth1
	cmp byte ptr [rdx].state.layer&n&_tileWidth, 0
	je lines4
	jmp lines2
depth1:
	cmp byte ptr [rdx].state.layer&n&_tileWidth, 0
	jne keep
lines2:
	test ecx, 1
	jz keep
	shr r8d, 16								; the upper half; the and below keeps 16 bits either way
	jmp keep
lines4:
	and ecx, 3
	shl ecx, 3
	shr r8d, cl
	and r8d, 0ffh
keep:
	cmp byte ptr [rdx].state.layer&n&_colourDepth, 1
	ja store
	cmp byte ptr [rdx].state.layer&n&_tileWidth, 0
	je narrow
	cmp byte ptr [rdx].state.layer&n&_colourDepth, 0
	jne store
narrow:
	cmp byte ptr [rdx].state.layer&n&_colourDepth, 0
	jne half
	cmp byte ptr [rdx].state.layer&n&_tileWidth, 0
	je store								; already a byte
half:
	and r8d, 0ffffh
store:
	mov dword ptr [rdx].state.layer&n&_word_data, r8d
	mov ecx, eax
	shr ecx, 8
	and ecx, 0ffh
	mov dword ptr [rdx].state.layer&n&_word_map, ecx
done:
	pop r8
	pop rcx
endm

; Sets layer N busy for the pixels of the word just drawn. The emulator draws the whole word at once, VERA a pixel a
; clock, so the next word can't start until they're done. Uses r8 and r10.
layer_set_busy macro n
	local tile, done
	movzx r8, byte ptr [rdx].state.layer&n&_colourDepth
	cmp byte ptr [rdx].state.layer&n&_bitmapMode, 0
	je tile
	lea r10, layer_word_pixels_bitmap
	movzx r8, byte ptr [r10 + r8]
	jmp done
tile:
	shl r8, 1
	movzx r10, byte ptr [rdx].state.layer&n&_tileWidth
	add r8, r10
	lea r10, layer_word_pixels_tile
	movzx r8, byte ptr [r10 + r8]
done:
	mov word ptr [rdx].state.layer&n&_busy, r8w
endm

LAYER_CARRY_MASK		equ 7fffh		; layerN_carry: pixels VERA carried in from the line before
LAYER_CARRY_FIRST		equ 8000h		; and the line's first word is still to be drawn

; A line starts: what VERA's layer renderer takes now and keeps for the line. The fine horizontal scroll, its position
; through a tile, sets where in the line buffer it starts (lb_wridx_start); a bitmap's line address is worked out from
; its base (bitmap_line_addr). Everything else, the coarse scroll included, it reads at each fetch. Uses eax.
layer_latch_line macro n
	local w8, done
	movzx eax, word ptr [rdx].state.layer&n&_hscroll
	cmp byte ptr [rdx].state.layer&n&_tileWidth, 0
	je w8
	and eax, 15
	jmp done
w8:
	and eax, 7
done:
	mov word ptr [rdx].state.layer&n&_line_fine, ax
	mov eax, dword ptr [rdx].state.layer&n&_tileAddress
	mov dword ptr [rdx].state.layer&n&_line_bitmap, eax
endm

; r10 = the pixels VERA starts layer N's line left of the screen: the fine scroll it took at the line start, 0 for a
; bitmap
layer_subtile macro n
	local done
	xor r10d, r10d
	cmp byte ptr [rdx].state.layer&n&_bitmapMode, 0
	jne done
	movzx r10d, word ptr [rdx].state.layer&n&_line_fine
done:
endm

; After drawing the first word of a line: VERA fetches and draws the words left of the screen too, where the emulator
; starts at the first word on screen, so the first word keeps it busy for those as well. With a carried word they start
; that much further right, so there are fewer of them. Uses r8 and r10.
layer_add_first_skip macro n
	local done
	test word ptr [rdx].state.layer&n&_carry, LAYER_CARRY_FIRST
	jz done
	and word ptr [rdx].state.layer&n&_carry, LAYER_CARRY_MASK
	layer_subtile n
	movzx r8d, word ptr [rdx].state.layer&n&_carry
	sub r10d, r8d								; left of the screen, after the carried word
	jle done
	movzx r8d, word ptr [rdx].state.layer&n&_busy	; the word's pixels, a power of two
	neg r8d
	and r10d, r8d								; whole words
	add word ptr [rdx].state.layer&n&_busy, r10w
done:
endm

; The line's own pixels start a carried word to the right of VERA's start, so the first on screen is at the carried
; word less the pixels left of the screen, if that's past 0. Marks the first word. After layer N's x is reset.
layer_line_start macro n
	local done
	layer_subtile n
	movzx eax, word ptr [rdx].state.layer&n&_carry
	sub eax, r10d
	jle done
	mov dword ptr [rdx].state.layer&n&_x, eax
done:
	or word ptr [rdx].state.layer&n&_carry, LAYER_CARRY_FIRST
endm

LAYER_SWAP_PIXEL		equ 795			; a pixel of a word on dot d + its position lands in the next line's buffer from here,
LAYER_LAST_PIXEL		equ 797			; as VERA swaps line buffers first, and isn't drawn at all from here, as the next
										; line's start resets VERA's pixel renderer (both tuned against the RTL)

; Calls layer N's renderer for the word. VERA draws a pixel a clock, so near the end of the line the last pixels of a
; word go into the next line's buffer, or aren't drawn at all. The emulator draws the word at once, so those are moved
; or put back as they were. eax returns the pixels drawn.
layer_render_call macro n
	local full, each, next, skip, move, put_back, done, finished
	movzx r8d, word ptr [rdx].state.beam_x
	cmp r8d, LAYER_SWAP_PIXEL - 32
	jl full

	mov r8, [rdx].state.display_buffer_ptr	; not r10, it's the renderer's position through the tile
	lea r8, [r8 + r15 + BUFFER_LAYER&n&]
	sub rsp, 48
	vmovdqu ymm0, ymmword ptr [r8]
	vmovdqu ymmword ptr [rsp], ymm0
	mov [rsp + 32], r8
	call [rdx].state.layer&n&_renderer
	mov r10, [rsp + 32]

	mov r11, 0800h							; the other half of the line buffer is the next line's
	test r15d, 0800h
	jz each
	neg r11
each:
	add r11, r10							; where the word starts in the next line's buffer
	movzx r8d, word ptr [rdx].state.beam_x
	xor r13d, r13d
next:
	cmp r13d, eax
	jge done
	lea r14d, [r8d + r13d]					; when VERA draws this pixel
	cmp r14d, LAYER_SWAP_PIXEL
	jl skip
	cmp dword ptr [rdx].state.layers_run_on, 0
	jne move								; no line start follows: VERA draws on into the next line's buffer
	cmp r14d, LAYER_LAST_PIXEL
	jge put_back
move:
	mov r14b, byte ptr [r10 + r13]			; into the next line's buffer
	mov byte ptr [r11 + r13], r14b
put_back:
	mov r14b, byte ptr [rsp + r13]
	mov byte ptr [r10 + r13], r14b
skip:
	inc r13d
	jmp next

full:
	call [rdx].state.layer&n&_renderer
	jmp finished
done:
	add rsp, 48
finished:
endm

; A line starts. A layer that ran out of time on the line before still holds a word it fetched but didn't draw.
; VERA's line start resets the pixel renderer, but the fetch state machine is still in RENDER and sees it free on the
; same clock, so it draws that word first, from the line's scroll start, and the line's own words follow a word later
; (layer_renderer.v, line_render_start). r15 is the new line's buffer, layer N's x not yet reset.
layer_line_carry macro n
	local check, done
	mov word ptr [rdx].state.layer&n&_carry, 0
	mov word ptr [rdx].state.layer&n&_busy, 0

	mov r8d, [rdx].state.layer&n&_state
	cmp r8d, STATE_RENDER_TILE
	je check
	cmp r8d, STATE_RENDER_BITMAP
	jne done
check:
	mov eax, dword ptr [rdx].state.layer&n&_x
	cmp eax, 640
	jge done								; it finished the line, so VERA has stopped (WAIT_START)

	layer_set_busy n						; r8 is the word's pixels, and VERA draws them over the next clocks
	mov word ptr [rdx].state.layer&n&_carry, r8w

	layer_subtile n							; VERA starts the line this far left of the screen
	cmp r10d, r8d
	jge done								; the whole word is left of the screen

	; the renderers take the position through the tile: the word's start, then the part on screen
	mov eax, dword ptr [rdx].state.layer&n&_tilepos
	neg r8d
	and eax, r8d							; down to the start of the word (its pixels are a power of two)
	add r10d, eax

	push rcx
	push rsi
	push rdi
	push r9
	push r11
	push r12
	push r15
	mov eax, [rdx].state.layer&n&_mapentry
	mov ebx, [rdx].state.layer&n&_tiledata
	mov r13d, [rdx].state.layer&n&_width
	mov r14d, [rdx].state.layer&n&_mask
	call [rdx].state.layer&n&_renderer
	pop r15
	pop r12
	pop r11
	pop r9
	pop rdi
	pop rsi
	pop rcx
done:
endm


include Vera_Get_Map.asm
include Vera_Get_Tile.asm
include Vera_Get_Bitmap.asm

; A CPU write to VERA shows on the screen this many eighths of a dot after the start of the write cycle (the
; instruction's last). VERA takes the write on the first of its clocks after phi2 falls at the end of that cycle, which
; is 3.125 dots after it starts, and it shows 1 clock later, or 2 for the palette as that goes through the palette RAM.
; In eighths that's 33 + 8 x the clocks: the first dot after 25 eighths, then the clocks. Measured against VERA's
; Verilog (BitMagic.VeraTest, tests timing_write_cycle and timing_write_cycle_border).
WRITE_LATENCY_REGISTER	equ 33 + 8 * 1
WRITE_LATENCY_PALETTE	equ 33 + 8 * 2

;
; Render the display up to the clock in r14.
;
; The display is drawn in dots, 3.125 a cpu cycle, so display_carry keeps the eighths of a dot that haven't been drawn
; yet. After a write it's negative: the display has been drawn a few dots past r14 (see vera_render_display_write).
; rcx is 0 on return, as callers going on to an io handler have always had it.
;
vera_render_display proc
	push rax
	xor eax, eax								; no eighths past r14
	jmp vera_render_display_to
vera_render_display endp

;
; Render the display up to where a write in the cycle r14 shows, before the write changes anything. rbx is the
; address being written.
;
; Before a CPU write to VERA is applied: VERA gives the CPU the VRAM bus ahead of the layers and sprites (vram_if.v),
; so they lose those clocks. A data port write is the write then a fetch ahead from the new address, on the next
; clock, an address write just the fetch ahead (addr_data.v). VERA's bus clock is the first whole dot 42 eighths after
; the write cycle starts, as for the palette, but the emulator's layers and sprites run 2 dots (16 eighths) ahead of
; VERA's clock, so the display is rendered to there, the clocks taken, then the write's own render goes on as usual.
; Measured against the RTL (BitMagic.VeraTest, timing_cpu_vram_starved). rbx is the address written.
CPU_BUS_DATA			equ 33 + 8 * 2 - 16
CPU_BUS_ADDRESS			equ CPU_BUS_DATA + 8
vera_cpu_vram_access proc
	cmp rbx, DATA0
	jb not_data
	cmp rbx, DATA1
	ja not_data
	push rax
	mov eax, CPU_BUS_DATA
	call vera_render_display_at
	pop rax
	add dword ptr [rdx].state.vram_wait, 2
	ret
not_data:
	cmp rbx, ADDRx_L
	jb done
	cmp rbx, ADDRx_H
	ja done
	push rax
	mov eax, CPU_BUS_ADDRESS
	call vera_render_display_at
	pop rax
	add dword ptr [rdx].state.vram_wait, 1
done:
	ret
vera_cpu_vram_access endp

; Render the display up to eax eighths of a dot past r14.
vera_render_display_at proc
	push rax
	jmp vera_render_display_to
vera_render_display_at endp

vera_render_display_write proc
	push rax
	mov eax, WRITE_LATENCY_REGISTER


	; DC_HSCALE and DC_VSCALE (DCSEL 0) and DC_HSTART to DC_VSTOP (DCSEL 1) go through another register in the composer,
	; so they show a clock later, as the palette does (BitMagic.VeraTest, timing_write_hstop, timing_write_hscale,
	; timing_write_vstart, timing_write_vstop). The border and DC_VIDEO don't.
	cmp rbx, 09F29h
	jb not_composer
	cmp rbx, 09F2Ch
	ja not_composer
	cmp byte ptr [rdx].state.dcsel, 1
	je composer
	cmp byte ptr [rdx].state.dcsel, 0
	jne not_composer
	cmp rbx, 09F2Ah
	jb not_composer
	cmp rbx, 09F2Bh
	ja not_composer
composer:
	mov eax, WRITE_LATENCY_PALETTE
	jmp vera_render_display_to
not_composer:

	; the palette, through DATA0 or DATA1 with its address in $1FA00-$1FBFF
	cmp rbx, DATA0
	je palette_data0
	cmp rbx, DATA1
	jne vera_render_display_to
	mov rcx, [rdx].state.data1_address
	jmp palette_check
palette_data0:
	mov rcx, [rdx].state.data0_address
palette_check:
	sub rcx, 1fa00h
	cmp rcx, 200h
	jae vera_render_display_to
	mov eax, WRITE_LATENCY_PALETTE
	jmp vera_render_display_to
vera_render_display_write endp

; rax pushed, eax the eighths of a dot past r14 to draw to
vera_render_display_to proc
	cmp byte ptr [rdx].state.headless, 0
	jne nothing_to_do

	mov rcx, r14								; Cpu Clock ticks
	sub rcx, [rdx].state.vera_clock				; Take off vera ticks for the number of cpu ticks we need to process

	; VERA is ahead of r14 when an io write rendered up to its write cycle and the instruction was then abandoned
	; (a VRAM breakpoint), so leave everything as it is
	jl nothing_to_do

	lea rcx, [rcx+rcx*4]						; * 5
	lea rcx, [rcx+rcx*4]						; * 5 = *25

	push r8
	movsx r8, byte ptr [rdx].state.display_carry	; Get carry, and add it on, it can be negative
	add rcx, r8
	add rcx, rax								; and the eighths past r14
	mov [rdx].state.vera_clock, r14				; store vera clock

	cmp rcx, 8
	jge change

	; not a whole dot to draw, keep it all for next time
	sub rcx, rax
	mov byte ptr [rdx].state.display_carry, cl
	pop r8
nothing_to_do:
	xor ecx, ecx
	pop rax
	ret

change:
	mov r8, rcx									; Store to trim
	and r8, 111b
	sub r8, rax									; the eighths past r14 aren't owed to the next render
	mov byte ptr [rdx].state.display_carry, r8b	; save carry
	pop r8
	shr rcx, 3									; /8 (round), rcx now contains the steps

	push rsi
	push rdi
	push r8
	push r9
	push r10
	push rbx
	push r11
	push r12
	push r13
	push r14
	push r15

	mov rsi, [rdx].state.display_buffer_ptr
	mov rdi, [rdx].state.display_ptr
	mov r9d, [rdx].state.beam_position
	;mov r11w, [rdx].state.beam_x
	mov r15d, [rdx].state.buffer_render_position

	; this also gets set at the end of the display loop
	;movzx r12, word ptr [rdx].state.beam_y

display_loop:
	;
	; BORDER and VISIBLE CHECK
	;
	; needs actual x, y coordinates

	movzx r12, word ptr [rdx].state.beam_y
	movzx r11, word ptr [rdx].state.beam_x

	; check if we're in the visible area as a trivial skip
	lea r10, should_display_table
	movzx rax, byte ptr [r10 + r9]

	lea r10, render_procs
	add r10, [r10 + rax * 8]
	jmp r10

align 8
render_procs:
	qword renderstep_nothing - render_procs
	qword renderstep_read_from_buffer - render_procs
	qword renderstep_normal - render_procs
	qword renderstep_all_to_buffer - render_procs
	qword renderstep_sprites_to_buffer - render_procs
	qword renderstep_next_line - render_procs
	qword renderstep_next_frame - render_procs
	qword renderstep_reset_buffer - render_procs
	qword renderstep_sprite_clear - render_procs
	qword renderstep_sprite_swap - render_procs
	qword renderstep_sprite_stop - render_procs
	qword renderstep_layers_read - render_procs
	qword renderstep_layers_to_buffer - render_procs
	qword renderstep_line_runs_on - render_procs

renders_end::
	cmp qword ptr [rdx].state.trace_ptr, 0
	je no_trace
	call trace_dot
no_trace:
	;
	; VRAM Counter
	;
	xor rbx, rbx
	mov eax, dword ptr [rdx].state.vram_wait
	sub eax, 1
	cmovs rax, rbx
	mov dword ptr [rdx].state.vram_wait, eax

	dec rcx
	jnz display_loop

done:
	;mov rsi, [rdx].state.vram_ptr

	mov dword ptr [rdx].state.beam_position, r9d
	;mov word ptr [rdx].state.beam_x, r11w
	mov dword ptr [rdx].state.buffer_render_position, r15d

	pop r15
	pop r14
	pop r13
	pop r12
	pop r11
	pop rbx 
	pop r10
	pop r9
	pop r8
	pop rdi
	pop rsi
	pop rax
	ret

vera_render_display_to endp


; A record of the renderers for the dot just done (r9 - 1), if it's on the traced line: each layer's state, x, busy and
; wait, VRAM's wait and the sprites' wait and pending pixels. X16E --trace-line writes them out.
TRACE_RECORD equ 40
trace_dot proc
	push rax
	push rbx
	push rcx
	push rdx
	push r8
	mov rax, r9
	sub rax, 1
	js done_pop
	mov rbx, rdx							; the state, while div has rdx
	xor edx, edx
	mov ecx, 800
	div rcx									; rax: line, rdx: dot
	mov r8, rdx
	mov rdx, rbx
	cmp eax, dword ptr [rdx].state.trace_line
	jne done_pop
	imul r8, r8, TRACE_RECORD
	add r8, qword ptr [rdx].state.trace_ptr
	mov eax, dword ptr [rdx].state.layer0_state
	mov dword ptr [r8], eax
	mov eax, dword ptr [rdx].state.layer0_x
	mov dword ptr [r8 + 4], eax
	movzx eax, word ptr [rdx].state.layer0_busy
	shl eax, 16
	mov ax, word ptr [rdx].state.layer0_wait
	mov dword ptr [r8 + 8], eax
	mov eax, dword ptr [rdx].state.layer1_state
	mov dword ptr [r8 + 12], eax
	mov eax, dword ptr [rdx].state.layer1_x
	mov dword ptr [r8 + 16], eax
	movzx eax, word ptr [rdx].state.layer1_busy
	shl eax, 16
	mov ax, word ptr [rdx].state.layer1_wait
	mov dword ptr [r8 + 20], eax
	mov eax, dword ptr [rdx].state.vram_wait
	mov dword ptr [r8 + 24], eax
	mov eax, dword ptr [rdx].state.sprite_wait
	shl eax, 8
	or eax, dword ptr [rdx].state.sprite_pending_count
	mov dword ptr [r8 + 28], eax
	mov eax, dword ptr [rdx].state.layer0_tileAddress
	mov dword ptr [r8 + 32], eax
	movzx eax, word ptr [rdx].state.layer0_hscroll
	mov dword ptr [r8 + 36], eax
done_pop:
	pop r8
	pop rdx
	pop rcx
	pop rbx
	pop rax
	ret
trace_dot endp

vera_initialise_palette proc	
	xor rax, rax
	mov rsi, [rdx].state.palette_ptr
	lea rcx, vera_default_palette

create_argb_palette:
	; need to go from xRBG
	; to xxBBGGRR as its little endian
	mov r9, 0ff000000h
	mov word ptr bx, [rcx + rax * 2]

	; Red
	mov r8, rbx
	and r8, 0f00h
	shr r8, 8
	or r9, r8

	shl r8, 4
	or r9, r8

	; Green
	mov r8, rbx
	and r8, 000fh
	shl r8, 16
	or r9, r8

	shl r8, 4
	or r9, r8

	;Blue
	mov r8, rbx
	and r8, 00f0h
	shl r8, 4
	or r9, r8

	shl r8, 4
	or r9, r8

	mov dword ptr [rsi + rax * 4], r9d

	add rax, 1
	cmp rax, 100h
	jne create_argb_palette

	ret
vera_initialise_palette endp

;
; render steps
;
renderstep_nothing proc
	add r9, 1
	jmp renders_end
renderstep_nothing endp

renderstep_read_from_buffer proc
	call render_from_buffer

	add r15, 1

	inc word ptr [rdx].state.beam_x
	;mov rax, r15
	;and rax, 0011111111111b	; dont consider the top bit
	;mov word ptr [rdx].state.beam_x, ax

	add r9, 1
	jmp renders_end
renderstep_read_from_buffer endp

renderstep_normal proc
	call render_layers_to_buffer	
	call render_sprites_to_buffer

	call render_from_buffer

	add r15, 1

	inc word ptr [rdx].state.beam_x
	;mov rax, r15
	;and rax, 0011111111111b	; dont consider the top bit
	;mov word ptr [rdx].state.beam_x, ax

	add r9, 1
	jmp renders_end
renderstep_normal endp

renderstep_all_to_buffer proc
	call render_layers_to_buffer	
	call render_sprites_to_buffer

	; add x on, normally done in render_from_buffer
	mov r11d, dword ptr [rdx].state.scale_x
	mov eax, [rdx].state.dc_hscale
	add r11, rax
	mov dword ptr [rdx].state.scale_x, r11d

	add r15, 1

	inc word ptr [rdx].state.beam_x
	;mov rax, r15
	;and rax, 0011111111111b	; dont consider the top bit
	;mov word ptr [rdx].state.beam_x, ax
	
	add r9, 1
	jmp renders_end
renderstep_all_to_buffer endp

; The last visible line (479): VERA starts drawing a line on it as on the others, so the layers draw while the display
; reads from the buffer. The sprites aren't drawn, as before. No line start follows this line, so the layers carry on.
renderstep_layers_read proc
	mov dword ptr [rdx].state.layers_run_on, 1
	call render_layers_to_buffer
	call render_from_buffer

	add r15, 1
	inc word ptr [rdx].state.beam_x
	add r9, 1
	jmp renders_end
renderstep_layers_read endp

; The layers only, nothing on the display: the end of line 479 and line 480, where a layer that hasn't finished its
; line carries on until it does.
renderstep_layers_to_buffer proc
	call render_layers_to_buffer

	mov r11d, dword ptr [rdx].state.scale_x
	mov eax, [rdx].state.dc_hscale
	add r11, rax
	mov dword ptr [rdx].state.scale_x, r11d

	add r15, 1
	inc word ptr [rdx].state.beam_x
	add r9, 1
	jmp renders_end
renderstep_layers_to_buffer endp

; The end of line 479: the line buffers swap, but no line start follows, so the layers aren't reset or cut off: what
; they draw now goes into the other buffer, at the same x (line 480 writes x 638 and 639 of a starved line there).
renderstep_line_runs_on proc
	xor dword ptr [rdx].state.run_on_buffer, 0100000000000b
	xor r15, 0100000000000b	; flip top bit
	xor r15d, dword ptr [rdx].state.run_on_buffer	; and every other frame, back: the other buffer
	and r15, 0100000000000b	; and clear count
	mov word ptr [rdx].state.beam_x, 0
	add r9, 1
	jmp renders_end
renderstep_line_runs_on endp

renderstep_sprites_to_buffer proc
	call render_sprites_to_buffer


	add r9, 1
	jmp renders_end
renderstep_sprites_to_buffer endp

; Dot 640: the display is done with its half of the line buffer, so VERA erases its sprites (composer.v,
; sprite_lb_erase_start), ready for the sprites drawn after the swap and the next line's
renderstep_sprite_clear proc
	push rsi
	xor r15, 0100000000000b		; the display's half
	call clear_sprite_buffer
	xor r15, 0100000000000b
	pop rsi
	; and where the composer reads from now to the end of the line: the scaled x, held once it reaches 640
	mov eax, dword ptr [rdx].state.scale_x
	shr eax, 16
	and eax, 07ffh
	mov dword ptr [rdx].state.sprite_swap_read_x, eax
	jmp renderstep_all_to_buffer
renderstep_sprite_clear endp

; VERA swaps line buffers (top.v, active_line_buf_r) while the sprite renderer is still drawing: the pixel it draws on
; that clock lands in the other line's buffer, the one just erased, and what it's drawn over is what the composer read
; from that buffer (sprite_read_x). The layers write a clock later, so their swap is handled in layer_render_call.
renderstep_sprite_swap proc
	xor dword ptr [rdx].state.sprite_half, 0100000000000b
	mov eax, dword ptr [rdx].state.sprite_swap_read_x
	mov dword ptr [rdx].state.sprite_read_x, eax
	jmp renderstep_all_to_buffer
renderstep_sprite_swap endp

; The line starts (line_render_start): the sprite renderer stops, and what's left of its word isn't drawn
renderstep_sprite_stop proc
	mov dword ptr [rdx].state.sprite_pending_count, 0
	mov dword ptr [rdx].state.sprite_read_x, -1
	mov dword ptr [rdx].state.sprite_render_mode, SPRITE_DONE
	mov dword ptr [rdx].state.sprite_wait, 0ffffh
	jmp renderstep_all_to_buffer
renderstep_sprite_stop endp

renderstep_next_line proc	
	; Add 1 to act y
	movzx r12, word ptr [rdx].state.beam_y
	add r12, 1
	mov word ptr [rdx].state.beam_y, r12w

	; next line, reset counters
	xor r15, 0100000000000b	; flip top bit
	and r15, 0100000000000b	; and clear count

	; VERA only starts drawing a line (line_render_start) for the display's active lines while the scaled line is under
	; 480; the emulator draws a line ahead, so that's line y + 1 from VSTART (the first line drawn follows idle ones, so
	; it carries no word over) to VSTOP. On other lines the layers aren't reset: they finish what they were drawing and
	; then wait.
	mov dword ptr [rdx].state.line_no_start, 0
	movzx eax, word ptr [rdx].state.dc_vstart
	lea ebx, [r12d + 1]
	cmp ebx, eax
	jb no_line_start						; the line ahead is above VSTART
	movzx ebx, word ptr [rdx].state.dc_vstop
	cmp r12d, ebx
	jae no_line_start						; past VSTOP
	cmp r12d, eax
	jb line_starts							; the line before VSTART draws the first line
	mov eax, dword ptr [rdx].state.scale_y
	shr eax, 16
	cmp eax, 480
	jb line_starts
no_line_start:
	mov dword ptr [rdx].state.line_no_start, 1
	jmp line_start_done
line_starts:

	layer_latch_line 0
	layer_latch_line 1

	; a layer that ran out of time draws its leftover word first, VERA resets the pixel renderers
	layer_line_carry 0
	layer_line_carry 1
	
	xor r11, r11
	mov word ptr [rdx].state.beam_x, r11w	; zero
	mov dword ptr [rdx].state.layer0_x, r11d
	mov dword ptr [rdx].state.layer1_x, r11d
	mov dword ptr [rdx].state.layer0_tilecount, r11d
	mov dword ptr [rdx].state.layer1_tilecount, r11d
	mov dword ptr [rdx].state.layer0_tiledone, -1
	mov dword ptr [rdx].state.layer1_tiledone, -1
	push rax
	push r8
	push r10
	layer_counters_start 0
	layer_counters_start 1
	pop r10
	pop r8
	pop rax

	; and where each layer's own pixels start, after a word VERA carried in
	layer_line_start 0
	layer_line_start 1
line_start_done:

	; scale_x needs to have the high bit set as it is used to read out of the buffer
	mov r11, r15
	xor r11, 0100000000000b ; flip top bit back
	shl r11, 16				; adjust to the fixed point number
	mov dword ptr [rdx].state.scale_x, r11d

	; check for vstart
	movzx rax, word ptr [rdx].state.dc_vstart
	cmp rax, r12
	jg no_y_inc_vstart

	; check for vstop
	movzx rax, word ptr [rdx].state.dc_vstop
	cmp rax, r12
	jle no_y_inc_vstart

	; Add line to scaled y, as VERA does only while the line is under 480: after that it stops rendering, so the
	; last line rendered repeats to the bottom of the screen
	mov r13d, dword ptr [rdx].state.scale_y
	mov eax, r13d
	shr eax, 16
	cmp eax, 480
	jae y_past_480
	mov r12d, r13d
	mov eax, [rdx].state.dc_vscale
	add r12, rax
	mov [rdx].state.scale_y, r12d		
	jmp no_y_inc_vstart

y_past_480:
	mov r12, -1											; marks that the layers render nothing this line

no_y_inc_vstart:
	; reset sprite renderer
	xor rax, rax										; SPRITE_SEARCHING is zero
	mov dword ptr [rdx].state.sprite_render_mode, eax	; start searching
	mov dword ptr [rdx].state.sprite_position, -1		; from sprite 0, but 1 gets added straight away, so start at index -1
	mov dword ptr [rdx].state.sprite_width, eax
	mov dword ptr [rdx].state.sprite_wait, eax
	mov dword ptr [rdx].state.vram_wait, eax
	mov word ptr [rdx].state.beam_x, ax
	mov dword ptr [rdx].state.sprite_pending_count, 0
	; the sprites draw into the new line's half, which the display cleared at dot 640 (renderstep_sprite_clear)
	mov eax, r15d
	and eax, 0100000000000b
	mov dword ptr [rdx].state.sprite_half, eax
	mov dword ptr [rdx].state.sprite_read_x, -1

	add r9, 1

	; whether the next line starts: if it doesn't, this line's layers carry on into it rather than being cut off
	mov dword ptr [rdx].state.layers_run_on, 0
	movzx ebx, word ptr [rdx].state.beam_y
	inc ebx
	movzx eax, word ptr [rdx].state.dc_vstop
	cmp ebx, eax
	jae next_no_start
	movzx eax, word ptr [rdx].state.dc_vstart
	cmp ebx, eax
	jb next_start_done
	mov eax, dword ptr [rdx].state.scale_y
	shr eax, 16
	cmp eax, 480
	jb next_start_done
next_no_start:
	mov dword ptr [rdx].state.layers_run_on, 1
next_start_done:

	cmp dword ptr [rdx].state.line_no_start, 0
	jne layer_states_done					; no line start: the layers carry on as they are

	; set correct mode for layer
	mov r13d, STATE_FETCH_MAP
	mov r14d, STATE_FETCH_BITMAP

	movzx rax, byte ptr [rdx].state.layer0_bitmapMode
	test rax, rax
	cmovnz r13d, r14d
	mov [rdx].state.layer0_state, r13d

	mov r13d, STATE_FETCH_MAP
	movzx rax, byte ptr [rdx].state.layer1_bitmapMode
	test rax, rax
	cmovnz r13d, r14d
	mov [rdx].state.layer1_state, r13d
layer_states_done:

	; past line 480 VERA starts no more lines: the line buffers keep the last two lines rendered (and what a layer that
	; ran out of time finishes of its line)
	cmp r12, -1
	jne layers_render_line
	mov dword ptr [rdx].state.sprite_render_mode, SPRITE_DONE	; and no sprites: their line buffer is cleared each line
	mov dword ptr [rdx].state.sprite_wait, 0ffffh			; as sprites_render_find does when it's done
layers_render_line:

	jmp renders_end
	
renderstep_next_line endp


; reset display x and display y.
; add to scaled y as we're already rendering to the buffer
; reset scaled x as we're at the end of a line
renderstep_next_frame proc
	mov dword ptr [rdx].state.layers_run_on, 0
	xor r12, r12
	mov word ptr [rdx].state.beam_y, r12w

	xor r11, r11
	mov word ptr [rdx].state.beam_x, r11w	; zero
	mov dword ptr [rdx].state.layer0_x, r11d
	mov dword ptr [rdx].state.layer1_x, r11d
	mov dword ptr [rdx].state.layer0_tilecount, r11d
	mov dword ptr [rdx].state.layer1_tilecount, r11d
	mov dword ptr [rdx].state.layer0_tiledone, -1
	mov dword ptr [rdx].state.layer1_tiledone, -1

	; nothing carries over a frame's blank lines: VERA has long finished the layers by now
	mov word ptr [rdx].state.layer0_carry, 0
	mov word ptr [rdx].state.layer1_carry, 0
	mov word ptr [rdx].state.layer0_busy, 0
	mov word ptr [rdx].state.layer1_busy, 0
	layer_latch_line 0
	layer_latch_line 1
	push rax
	push r8
	push r10
	layer_counters_start 0
	layer_counters_start 1
	pop r10
	pop r8
	pop rax
	layer_line_start 0
	layer_line_start 1

	; Add line to scaled y, but only if line 0 is in the active area, as renderstep_next_line does.
	; Otherwise the first active line would show line 1 rather than 0.
	movzx rax, word ptr [rdx].state.dc_vstart
	test rax, rax
	jnz no_y_inc_frame

	movzx rax, word ptr [rdx].state.dc_vstop
	test rax, rax
	jz no_y_inc_frame

	mov r12d, dword ptr [rdx].state.scale_y
	mov eax, [rdx].state.dc_vscale
	add r12, rax
	mov [rdx].state.scale_y, r12d

no_y_inc_frame:
	; next line, reset counters
	xor r15, 0100000000000b	; flip top bit
	and r15, 0100000000000b	; and clear count

	; scale_x needs to have the high bit set as it is used to read out of the buffer
	mov r11, r15
	xor r11, 0100000000000b ; flip top bit back
	shl r11, 16				; adjust to the fixed point number
	mov dword ptr [rdx].state.scale_x, r11d

	; reset sprite renderer
	xor rax, rax										; SPRITE_SEARCHING is zero
	mov dword ptr [rdx].state.sprite_render_mode, eax	; start searching
	mov dword ptr [rdx].state.sprite_position, -1		; from sprite 0, but 1 gets added straight away, so start at index -1
	mov dword ptr [rdx].state.sprite_width, eax
	mov dword ptr [rdx].state.sprite_wait, eax
	mov dword ptr [rdx].state.vram_wait, eax
	
	mov r13d, STATE_FETCH_MAP
	mov r14d, STATE_FETCH_BITMAP

	movzx rax, byte ptr [rdx].state.layer0_bitmapMode
	test rax, rax
	cmovnz r13d, r14d
	mov [rdx].state.layer0_state, r13d

	mov r13d, STATE_FETCH_MAP
	movzx rax, byte ptr [rdx].state.layer1_bitmapMode
	test rax, rax
	cmovnz r13d, r14d
	mov [rdx].state.layer1_state, r13d

	mov dword ptr [rdx].state.sprite_pending_count, 0
	; the sprites draw into the new line's half, which line 524 cleared at dot 640 (renderstep_sprite_clear)
	mov eax, r15d
	and eax, 0100000000000b
	mov dword ptr [rdx].state.sprite_half, eax
	mov dword ptr [rdx].state.sprite_read_x, -1

	xor r9, r9

	; on line 0 only if VSTART is 0 or 1, else the layers wait for the line before VSTART
	movzx eax, word ptr [rdx].state.dc_vstart
	cmp eax, 1
	jbe first_line_starts
	mov [rdx].state.layer0_state, STATE_WAIT_START
	mov [rdx].state.layer1_state, STATE_WAIT_START
first_line_starts:
	jmp renders_end
renderstep_next_frame endp

; reset scale_y as this is whats used to write into the buffer
renderstep_reset_buffer proc
	mov dword ptr [rdx].state.layers_run_on, 0
	add r9, 1

	; Add 1 to act y
	movzx r12, word ptr [rdx].state.beam_y
	add r12, 1
	mov word ptr [rdx].state.beam_y, r12w


	xor r11, r11
	mov word ptr [rdx].state.beam_x, r11w	; zero
	mov dword ptr [rdx].state.layer0_x, r11d
	mov dword ptr [rdx].state.layer1_x, r11d
	mov dword ptr [rdx].state.layer0_tilecount, r11d
	mov dword ptr [rdx].state.layer1_tilecount, r11d
	mov dword ptr [rdx].state.layer0_tiledone, -1
	mov dword ptr [rdx].state.layer1_tiledone, -1

	; nothing carries over a frame's blank lines: VERA has long finished the layers by now
	mov word ptr [rdx].state.layer0_carry, 0
	mov word ptr [rdx].state.layer1_carry, 0
	mov word ptr [rdx].state.layer0_busy, 0
	mov word ptr [rdx].state.layer1_busy, 0
	layer_latch_line 0
	layer_latch_line 1
	push rax
	push r8
	push r10
	layer_counters_start 0
	layer_counters_start 1
	pop r10
	pop r8
	pop rax
	layer_line_start 0
	layer_line_start 1

	xor r12, r12
	mov dword ptr [rdx].state.scale_y, r12d				; reset scaled value 
	;xor r15, r15										; reset buffer pointer
;	mov word ptr [rdx].state.layer0_next_render, 1		; next pixel forces a draw
;	mov word ptr [rdx].state.layer1_next_render, 1

	
	xor r15, 0100000000000b	; flip top bit
	and r15, 0100000000000b	; and clear count

	; scale_x needs to have the high bit set as it is used to read out of the buffer
	mov r11, r15
	xor r11, 0100000000000b ; flip top bit back
	shl r11, 16				; adjust to the fixed point number
	mov dword ptr [rdx].state.scale_x, r11d

	; reset sprite renderer
	xor rax, rax										; SPRITE_SEARCHING is zero
	mov dword ptr [rdx].state.sprite_render_mode, eax	; start searching
	mov dword ptr [rdx].state.sprite_position, -1		; from sprite 0, but 1 gets added straight away, so start at index -1
	mov dword ptr [rdx].state.sprite_width, eax
	mov dword ptr [rdx].state.sprite_wait, eax
	mov dword ptr [rdx].state.vram_wait, eax
	
	mov r13d, STATE_FETCH_MAP
	mov r14d, STATE_FETCH_BITMAP

	movzx rax, byte ptr [rdx].state.layer0_bitmapMode
	test rax, rax
	cmovnz r13d, r14d
	mov [rdx].state.layer0_state, r13d

	mov r13d, STATE_FETCH_MAP
	movzx rax, byte ptr [rdx].state.layer1_bitmapMode
	test rax, rax
	cmovnz r13d, r14d
	mov [rdx].state.layer1_state, r13d

	mov dword ptr [rdx].state.sprite_pending_count, 0
	mov eax, r15d
	and eax, 0100000000000b
	mov dword ptr [rdx].state.sprite_half, eax
	mov dword ptr [rdx].state.sprite_read_x, -1
	call clear_sprite_buffer		; line 523 draws nothing, so there's no dot 640 to clear it

	; VERA starts drawing a line on the line before VSTART: on line 524 only if VSTART is 0, else the layers wait
	movzx eax, word ptr [rdx].state.dc_vstart
	cmp eax, 0
	jbe frame_line_starts
	mov [rdx].state.layer0_state, STATE_WAIT_START
	mov [rdx].state.layer1_state, STATE_WAIT_START
frame_line_starts:
	jmp renders_end
renderstep_reset_buffer endp


render_from_buffer proc
	movzx r12, word ptr [rdx].state.beam_y
	movzx r11, word ptr [rdx].state.beam_x

	movzx rax, word ptr [rdx].state.dc_vstart
	cmp r12, rax
	jl draw_border

	mov ax, word ptr [rdx].state.dc_vstop
	cmp r12w, ax
	jge draw_border

	mov ax, word ptr [rdx].state.dc_hstart
	cmp r11w, ax
	jl draw_border

	mov ax, word ptr [rdx].state.dc_hstop
	cmp r11w, ax
	jl draw_pixel

draw_border:
	mov r8, [rdx].state.palette_ptr
	movzx rax, [rdx].state.dc_border
	mov ebx, dword ptr [r8 + rax * 4]
	mov [rdi + r9 * 4 + BACKGROUND], ebx
	xor ebx, ebx
	mov [rdi + r9 * 4 + LAYER0], ebx
	mov [rdi + r9 * 4 + LAYER1], ebx
	mov [rdi + r9 * 4 + SPRITE_L1], ebx					; and the sprites, or a sprite drawn here before shows through
	mov [rdi + r9 * 4 + SPRITE_L2], ebx
	mov [rdi + r9 * 4 + SPRITE_L3], ebx

	jmp draw_end

;
; VIDEO Output
;
; Needs scaled x, buffer position (r15)
;
draw_pixel:
	mov r8, [rdx].state.palette_ptr

	mov r11d, dword ptr [rdx].state.scale_x ; should have high bit set for indexing into the buffer
	shr r11, 16

	mov rsi, [rdx].state.display_buffer_ptr

	; background
	mov ebx, dword ptr [r8]
	mov [rdi + r9 * 4 + BACKGROUND], ebx

	; VERA renders 640 pixels of each layer: once the scaled x reaches 640 it stops, and the layers are transparent
	mov eax, r11d
	and eax, 07ffh
	cmp eax, 640
	jb layers_within_line
	mov dword ptr [rdi + r9 * 4 + LAYER0], 0
	mov dword ptr [rdi + r9 * 4 + LAYER1], 0
	jmp layer1_done
layers_within_line:

	;
	; layer 0
	;
	mov al, byte ptr [rdx].state.layer0_enable
	test al, al
	jz layer0_notenabled

	movzx rax, byte ptr [rsi + r11 + BUFFER_LAYER0]			; read the colour index from the buffer
	xor rbx, rbx
	test rax, rax
	cmovnz ebx, dword ptr [r8 + rax * 4]		; get colour from palette
	mov [rdi + r9 * 4 + LAYER0], ebx
	jmp layer0_done

layer0_notenabled:
	;xor rbx, rbx								; if layer is not enabled, write a transparent pixel
	mov dword ptr [rdi + r9 * 4 + LAYER0], 0	
layer0_done:

	;
	; layer 1
	;
	mov al, byte ptr [rdx].state.layer1_enable
	test al, al
	jz layer1_notenabled

	movzx rax, byte ptr [rsi + r11 + BUFFER_LAYER1]			; read the colour index from the buffer
	xor rbx, rbx
	test rax, rax
	cmovnz ebx, dword ptr [r8 + rax * 4]
	mov [rdi + r9 * 4 + LAYER1], ebx
	jmp layer1_done

layer1_notenabled:
	;xor rbx, rbx								; if layer is not enabled, write a transparent pixel
	mov dword ptr [rdi + r9 * 4 + LAYER1], 0
layer1_done:
	;
	; Sprites
	;

	mov al, byte ptr [rdx].state.sprite_enable
	test al, al
	jz sprites_not_enabled

	;push r14
	;push r13

	movzx rax, byte ptr [rsi + r11 + BUFFER_SPRITE_VALUE]	; read the colour index from the buffer
	movzx r14, byte ptr [rsi + r11 + BUFFER_SPRITE_DEPTH]	; will be 0, 1, 2 or 3. If zero then should be no pixel.

	xor rbx, rbx
	test rax, rax
	cmovnz ebx, dword ptr [r8 + rax * 4]					; gets actual colour for the pixel -- RGBA

	movzx r11d, byte ptr [rsi + r11 + BUFFER_SPRITE_DEBUG]	
	mov rax, [rdx].state.debug_sprites_colours_ptr
	mov r11d, dword ptr [rax + r11 * 4]
;	test r11d, r11d											; sprite present?
;	mov r11d, 0500000ffh									; transparaent red
;	cmovz r11d, eax											; clear debug colour if no value

	xor rax, rax

	lea r13, depth_jump_table
	add r13, [r13 + r14 * 8]
	jmp r13

align 8
depth_jump_table:
	dq depth_0 - depth_jump_table
	dq depth_1 - depth_jump_table
	dq depth_2 - depth_jump_table
	dq depth_3 - depth_jump_table

sprites_not_enabled:
	xor eax, eax											; only al was cleared, so clear the rest for a transparent pixel
	xor r11d, r11d											; r11 is still the buffer index, not a debug colour
depth_0:													; eax is zero and r11d is the debug colour
	mov dword ptr [rdi + r9 * 4 + SPRITE_L1], eax
	mov dword ptr [rdi + r9 * 4 + SPRITE_L2], eax
	mov dword ptr [rdi + r9 * 4 + SPRITE_L3], eax
	mov dword ptr [rdi + r9 * 4 + SPRITE_DEBUG], r11d
	jmp sprite_render_done
depth_1:
	mov dword ptr [rdi + r9 * 4 + SPRITE_L1], ebx
	mov dword ptr [rdi + r9 * 4 + SPRITE_L2], eax
	mov dword ptr [rdi + r9 * 4 + SPRITE_L3], eax
	mov dword ptr [rdi + r9 * 4 + SPRITE_DEBUG], r11d
	jmp sprite_render_done
depth_2:
	mov dword ptr [rdi + r9 * 4 + SPRITE_L1], eax
	mov dword ptr [rdi + r9 * 4 + SPRITE_L2], ebx
	mov dword ptr [rdi + r9 * 4 + SPRITE_L3], eax
	mov dword ptr [rdi + r9 * 4 + SPRITE_DEBUG], r11d
	jmp sprite_render_done
depth_3:
	mov dword ptr [rdi + r9 * 4 + SPRITE_L1], eax
	mov dword ptr [rdi + r9 * 4 + SPRITE_L2], eax
	mov dword ptr [rdi + r9 * 4 + SPRITE_L3], ebx
	mov dword ptr [rdi + r9 * 4 + SPRITE_DEBUG], r11d

sprite_render_done:
	;pop r13
	;pop r14


	;
	; All done
	;
	
	; step x on, and store: VERA holds the scaled x once it reaches 640, and keeps reading that pixel
	mov r11d, dword ptr [rdx].state.scale_x
	mov eax, r11d
	shr eax, 16
	and eax, 07ffh
	cmp eax, 640
	jae scaled_x_held
	mov eax, [rdx].state.dc_hscale
	add r11, rax
	mov dword ptr [rdx].state.scale_x, r11d
scaled_x_held:

;
;	Display complete.
;
draw_end:
	; output mode 0 (DC_VIDEO bits 0-1) is video off: VERA drives its outputs to 0, so black. Everything else, the
	; timing, interrupts and rendering, carries on as normal (vera-module top.v), so only the pixel is changed.
	test dword ptr [rdx].state.video_output, 011b
	jz output_off
	ret

output_off:
	; keep what this dot would have shown, for when the output comes back on (video_output_changed)
	mov rax, r9
	and eax, 1
	lea r8, video_off_saved_pos
	mov [r8 + rax * 8], r9
	imul eax, eax, 24
	lea r8, video_off_saved
	add r8, rax
	mov ebx, dword ptr [rdi + r9 * 4 + BACKGROUND]
	mov dword ptr [r8], ebx
	mov ebx, dword ptr [rdi + r9 * 4 + SPRITE_L1]
	mov dword ptr [r8 + 4], ebx
	mov ebx, dword ptr [rdi + r9 * 4 + LAYER0]
	mov dword ptr [r8 + 8], ebx
	mov ebx, dword ptr [rdi + r9 * 4 + SPRITE_L2]
	mov dword ptr [r8 + 12], ebx
	mov ebx, dword ptr [rdi + r9 * 4 + LAYER1]
	mov dword ptr [r8 + 16], ebx
	mov ebx, dword ptr [rdi + r9 * 4 + SPRITE_L3]
	mov dword ptr [r8 + 20], ebx

	mov dword ptr [rdi + r9 * 4 + BACKGROUND], 0ff000000h	; opaque black
	xor eax, eax
	mov dword ptr [rdi + r9 * 4 + SPRITE_L1], eax
	mov dword ptr [rdi + r9 * 4 + LAYER0], eax
	mov dword ptr [rdi + r9 * 4 + SPRITE_L2], eax
	mov dword ptr [rdi + r9 * 4 + LAYER1], eax
	mov dword ptr [rdi + r9 * 4 + SPRITE_L3], eax
	ret
render_from_buffer endp


; DC_VIDEO's output mode acts at VERA's video output, after the composer, so a write shows 2 dots sooner than one the
; composer uses (BitMagic.VeraTest, timing_write_video_off). The display has already been drawn to where the composer
; would show the write, so the last 2 dots are put right: blanked when the output turns off, or given back what they'd
; have shown (kept by render_from_buffer's output_off) when it turns on. eax: 1 turning off, 0 turning on.
video_output_changed proc
	push rbx
	push rcx
	push rdi
	push r8
	push r9
	push r10
	mov rdi, [rdx].state.display_ptr
	mov r9d, dword ptr [rdx].state.beam_position
	mov ecx, 2
next:
	sub r9d, 1
	js done
	test eax, eax
	jz turn_on
	mov dword ptr [rdi + r9 * 4 + BACKGROUND], 0ff000000h
	xor ebx, ebx
	mov dword ptr [rdi + r9 * 4 + SPRITE_L1], ebx
	mov dword ptr [rdi + r9 * 4 + LAYER0], ebx
	mov dword ptr [rdi + r9 * 4 + SPRITE_L2], ebx
	mov dword ptr [rdi + r9 * 4 + LAYER1], ebx
	mov dword ptr [rdi + r9 * 4 + SPRITE_L3], ebx
	jmp step
turn_on:
	mov r10, r9
	and r10d, 1
	lea r8, video_off_saved_pos
	cmp [r8 + r10 * 8], r9
	jne step								; not one that was blanked
	imul r10d, r10d, 24
	lea r8, video_off_saved
	add r8, r10
	mov ebx, dword ptr [r8]
	mov dword ptr [rdi + r9 * 4 + BACKGROUND], ebx
	mov ebx, dword ptr [r8 + 4]
	mov dword ptr [rdi + r9 * 4 + SPRITE_L1], ebx
	mov ebx, dword ptr [r8 + 8]
	mov dword ptr [rdi + r9 * 4 + LAYER0], ebx
	mov ebx, dword ptr [r8 + 12]
	mov dword ptr [rdi + r9 * 4 + SPRITE_L2], ebx
	mov ebx, dword ptr [r8 + 16]
	mov dword ptr [rdi + r9 * 4 + LAYER1], ebx
	mov ebx, dword ptr [r8 + 20]
	mov dword ptr [rdi + r9 * 4 + SPRITE_L3], ebx
step:
	dec ecx
	jnz next
done:
	pop r10
	pop r9
	pop r8
	pop rdi
	pop rcx
	pop rbx
	ret
video_output_changed endp

.data
video_off_saved_pos qword -1, -1		; the dots kept by output_off, one for odd and one for even
video_off_saved dword 12 dup (0)		; their six planes
.code

render_sprites_to_buffer proc
	;
	; Sprites
	;
	mov eax, dword ptr [rdx].state.sprite_wait
	test rax, rax
	jnz sprite_waiting

	push rdi
	push r12
	push r15
		; set r12 to scaled y 
	mov r12d, dword ptr [rdx].state.scale_y
	shr r12, 16							; adjust to actual value


	;add r12w, word ptr [rdx].state.layer1_vscroll
	and r15, 0100000000000b			; set r15\buffer position to be just the offset
	call sprites_render	
	pop r15
	pop r12
	pop rdi
	jmp draw

sprite_waiting:
	sub rax, 1
	mov dword ptr [rdx].state.sprite_wait, eax

draw:
	; and a pixel of the word being drawn, as VERA draws one a clock
	cmp dword ptr [rdx].state.sprite_pending_count, 0
	je done
	push rsi
	call sprite_draw_pending
	pop rsi
done:
	ret
render_sprites_to_buffer endp

;
; Renderers
;

; VERA ORs a layer's T256C bit into the top bit of the palette offset in every mode but 1bpp tiles
t256c_offset macro n, reg
	local skip
	test dword ptr [rdx].state.layer&n&_t256c, 1
	jz skip
	or reg, 8
skip:
endm

include Vera_Sprites.asm
include Vera_Display_Tiles_1bpp.asm
include Vera_Display_Tiles_2bpp.asm
include Vera_Display_Tiles_4bpp.asm
include Vera_Display_Tiles_8bpp.asm
include Vera_Display_Bitmap_1bpp.asm
include Vera_Display_Bitmap_2bpp.asm
include Vera_Display_Bitmap_4bpp.asm
include Vera_Display_Bitmap_8bpp.asm

; macro to find the current bitmap definition, returns data in bx. 
; width 0: 320, 1: 640
; expects:
; r14: current layer tile address
; r11: x
; r12: y
; returns
; ebx : tile data
; r13 : width
; r14 : x mask
get_bitmap_definition macro width, colour_depth
	add dword ptr [rdx].state.vram_wait, 1

	mov rsi, [rdx].state.vram_ptr
	
	if width eq 0
		lea r10, bitmap_width_320_lut
	endif
	if width eq 1
		lea r10, bitmap_width_640_lut
	endif

	mov r10, [r10 + r12 * 8]				; y * 320 or 640
	add r10, r11							; add x to get pixel position

	if colour_depth eq 0					; reduce down to offset
		shr r10, 3
	endif
	if colour_depth eq 1
		shr r10, 2
	endif
	if colour_depth eq 2
		shr r10, 1
	endif
	if colour_depth eq 3
	endif
	add r10, r14							; r10 is now in bytes offset, add on base address
	and r10, 1ffffh							; constrain to vram

	mov ebx, [rsi + r10]
	ret
endm

; macro to find the current tile definition, returns data in ax. 
; updates:
; rax: tile information (TODO!!!)
; rbx: tile location (if -1 then perform location search)
; r13: current layer map address
; r14: current layer tile address
; r11: x
; r12: y
; returns
; ax  : tile information
; ebx : tile data
; r10 : x position through tile
; r13 : width
; r14 : x mask
; r8 : tile location to be stored and passed back in rbx

get_tile_definition macro map_height, map_width, tile_height, tile_width, colour_depth
	local m_height_px, m_width_px, t_height_px, t_width_px, t_colour_size, t_size_shift, t_tile_mask, t_multiplier, t_colour_mask, t_tile_shift, t_tile_x_mask, t_height_invert_mask, position_found, has_data, test_bypass

	if map_height eq 0				
		m_height_px equ 32
	endif
	if map_height eq 1
		m_height_px equ 64
	endif
	if map_height eq 2
		m_height_px equ 128
	endif
	if map_height eq 3
		m_height_px equ 256
	endif

	if map_width eq 0				
		m_width_px equ 32
	endif
	if map_width eq 1
		m_width_px equ 64
	endif
	if map_width eq 2
		m_width_px equ 128
	endif
	if map_width eq 3
		m_width_px equ 256
	endif

	if tile_height eq 0
		t_height_px equ 8
		t_height_invert_mask equ 0111b
	endif
	if tile_height eq 1
		t_height_px equ 16
		t_height_invert_mask equ 01111b
	endif
	if tile_width eq 0
		t_width_px equ 8
		t_multiplier equ 1
	endif
	if tile_width eq 1
		t_width_px equ 16
		t_multiplier equ 2
	endif
	if colour_depth eq 0
		t_colour_size equ 8		
		t_tile_x_mask equ t_width_px-1
	endif
	if colour_depth eq 1
		t_colour_size equ 4
		t_tile_x_mask equ t_width_px-1
	endif
	if colour_depth eq 2
		t_colour_size equ 2
		t_tile_x_mask equ 8-1		; 4bpp always returns a full dword, so 8 pixels
	endif
	if colour_depth eq 3
		t_colour_size equ 1
		t_tile_x_mask equ 4-1		; 8bpp always returns a full dword, so 4 pixels
	endif
	if t_height_px * t_width_px / t_colour_size eq 8
		t_size_shift equ 3
	endif
	if t_height_px * t_width_px / t_colour_size eq 16
		t_size_shift equ 4
	endif
	if t_height_px * t_width_px / t_colour_size eq 32
		t_size_shift equ 5
	endif
	if t_height_px * t_width_px / t_colour_size eq 64
		t_size_shift equ 6
	endif
	if t_height_px * t_width_px / t_colour_size eq 128
		t_size_shift equ 7
	endif
	if t_height_px * t_width_px / t_colour_size eq 256
		t_size_shift equ 8
	endif
	t_tile_mask equ t_height_px - 1
	t_tile_shift equ (t_multiplier - 1) + colour_depth

	mov rsi, [rdx].state.vram_ptr

	cmp rbx, -1
	jne has_data

	add dword ptr [rdx].state.vram_wait, 1	; for tile map read

	mov rax, r12					; y
	shr rax, tile_height + 3		; / tile height
	and rax, m_height_px - 1		; constrain to map
	shl rax, map_width + 5			; * map width

	;xor rbx, rbx
	mov rbx, r11					; x
	shr rbx, tile_width + 3			; / tile width
	and rbx, m_width_px - 1			; constrain to map
	add rax, rbx	

	;and rax, (m_height_px * m_width_px) - 1

	lea rax, [r13 + rax * 2]		; VRAM Address + position * 2

	movzx eax, word ptr [rsi + rax]	; now has tile number (ah) and data (al)

	xor rbx, rbx

	if colour_depth eq 00
		mov bl, al								; get tile number
	else
		mov bx, ax
		and bx, 01111111111b					; mask off tile index
	endif

	; r12 is y, need to convert it to where the line starts in memory
	if colour_depth ne 0
		bt eax, 11							; check if flipped
		jnc no_v_flip

		xor r12, t_height_invert_mask			; inverts the y position

		no_v_flip:
	endif
	and r12, t_tile_mask					; mask for tile height, so now line within tile
	shl r12, t_tile_shift					; adjust to width of line to get offset address

	shl rbx, t_size_shift					; rbx is now the address
	or rbx, r12								; adjust to the line offset
	add rbx, r14							; add to tile base address

	;jmp position_found
has_data:
	; inject rbx here


position_found:
	;mov r8, rbx								; store position for later so it can be saved if necessary
	add dword ptr [rdx].state.vram_wait, 1	; for data read

	mov r8, -1									; no more vram reads for this tile -- gets overwritten later if necessary

	; find dword in memory that is being rendered

	; check if we're part way through a tile, if so store the value for the next render (so vram access is counted) 
	if tile_width eq 1 and colour_depth eq 2
		mov r14, r11
		and r14, 01000b
		cmovz r8, rbx
	endif
	if tile_width eq 0 and colour_depth eq 3
		mov r14, r11
		and r14, 0111b
		cmp r14, 0111b - 3
		cmovl r8, rbx
	endif
	if tile_width eq 1 and colour_depth eq 3
		mov r14, r11
		and r14, 01111b
		cmp r14, 01111b - 3
		cmovl r8, rbx
	endif

	; find offset of current x so the render can start from the right position
	mov r10, r11							
	mov r14, t_tile_x_mask						; r14 is a returned value
	and r10, r14								; return pixels (offset from boundary)

	if colour_depth ne 0 and colour_depth ne 1
		if tile_width eq 1 or colour_depth eq 2 or colour_depth eq 3
			bt eax, 10
			jnc no_h_flip

			if tile_width eq 1 and colour_depth eq 2
				xor r11, 01000b							; flip bit to invert, its masked later
			endif
			if tile_width eq 0 and colour_depth eq 3
				xor r11, 01100b							; flip bit to invert, its masked later
			endif
			if tile_width eq 1 and colour_depth eq 3
				xor r11, 011100b						; flip bit to invert, its masked later
			endif

		no_h_flip:
		endif
	endif

	if tile_width eq 1 and colour_depth eq 2	; 4bpp
		and r11, 01000b							; mask x position
		shr r11, 1								; /2 (ratio for 4bpp to memory) adjust to the actual address
		add rbx, r11
	endif

	if tile_width eq 0 and colour_depth eq 3
		and r11, 01100b							; mask x position
		add rbx, r11
	endif

	if tile_width eq 1 and colour_depth eq 3
		and r11, 01100b						; mask x position
		add rbx, r11
	endif

	mov ebx, dword ptr [rsi + rbx]				; set ebx 32bits worth of values

	if colour_depth eq 0 or colour_depth eq 1
		mov r13, t_width_px						; return width -- not needed for 4 or 8 bpp
	endif

	; now rbx has 32bit from tile data location
	ret
endm

layer0_render_jump:
	layer0_1bpp_til_x qword layer0_1bpp_til_x_render - layer0_render_jump
	layer0_2bpp_til_x qword layer0_2bpp_til_x_render - layer0_render_jump
	layer0_4bpp_til_x qword layer0_4bpp_til_x_render - layer0_render_jump
	layer0_8bpp_til_x qword layer0_8bpp_til_x_render - layer0_render_jump
	layer0_1bpp_bit_x qword layer0_1bpp_bmp_render - layer0_render_jump
	layer0_2bpp_bit_x qword layer0_2bpp_bmp_render - layer0_render_jump
	layer0_4bpp_bit_x qword layer0_4bpp_bmp_render - layer0_render_jump
	layer0_8bpp_bit_x qword layer0_8bpp_bmp_render - layer0_render_jump
	layer0_1bpp_til_t qword layer0_1bpp_til_t_render - layer0_render_jump
	layer0_2bpp_til_t qword layer0_2bpp_til_x_render - layer0_render_jump
	layer0_4bpp_til_t qword layer0_4bpp_til_x_render - layer0_render_jump
	layer0_8bpp_til_t qword layer0_8bpp_til_x_render - layer0_render_jump
	layer0_1bpp_bit_t qword layer0_1bpp_bmp_render - layer0_render_jump
	layer0_2bpp_bit_t qword layer0_2bpp_bmp_render - layer0_render_jump
	layer0_4bpp_bit_t qword layer0_4bpp_bmp_render - layer0_render_jump
	layer0_8bpp_bit_t qword layer0_8bpp_bmp_render - layer0_render_jump

layer1_render_jump:
	layer1_1bpp_til_x qword layer1_1bpp_til_x_render - layer1_render_jump
	layer1_2bpp_til_x qword layer1_2bpp_til_x_render - layer1_render_jump
	layer1_4bpp_til_x qword layer1_4bpp_til_x_render - layer1_render_jump
	layer1_8bpp_til_x qword layer1_8bpp_til_x_render - layer1_render_jump
	layer1_1bpp_bit_x qword layer1_1bpp_bmp_render - layer1_render_jump
	layer1_2bpp_bit_x qword layer1_2bpp_bmp_render - layer1_render_jump
	layer1_4bpp_bit_x qword layer1_4bpp_bmp_render - layer1_render_jump
	layer1_8bpp_bit_x qword layer1_8bpp_bmp_render - layer1_render_jump
	layer1_1bpp_til_t qword layer1_1bpp_til_t_render - layer1_render_jump
	layer1_2bpp_til_t qword layer1_2bpp_til_x_render - layer1_render_jump
	layer1_4bpp_til_t qword layer1_4bpp_til_x_render - layer1_render_jump
	layer1_8bpp_til_t qword layer1_8bpp_til_x_render - layer1_render_jump
	layer1_1bpp_bit_t qword layer1_1bpp_bmp_render - layer1_render_jump
	layer1_2bpp_bit_t qword layer1_2bpp_bmp_render - layer1_render_jump
	layer1_4bpp_bit_t qword layer1_4bpp_bmp_render - layer1_render_jump
	layer1_8bpp_bit_t qword layer1_8bpp_bmp_render - layer1_render_jump


clear_sprite_buffer proc

	vpxor ymm0, ymm0, ymm0	; clears ymm0
	mov rsi, [rdx].state.display_buffer_ptr

	; 01000-0000-0000b
	bt r15, 11
	jc high_part

	lea rsi, [rsi + BUFFER_SPRITE_VALUE]
	jmp clear

high_part:
	lea rsi, [rsi + BUFFER_SPRITE_VALUE+ BUFFER_SIZE/2]

clear:
	vmovdqa ymmword ptr [rsi + 000h], ymm0
	vmovdqa ymmword ptr [rsi + 020h], ymm0
	vmovdqa ymmword ptr [rsi + 040h], ymm0
	vmovdqa ymmword ptr [rsi + 060h], ymm0
	vmovdqa ymmword ptr [rsi + 080h], ymm0
	vmovdqa ymmword ptr [rsi + 0a0h], ymm0
	vmovdqa ymmword ptr [rsi + 0c0h], ymm0
	vmovdqa ymmword ptr [rsi + 0e0h], ymm0
	vmovdqa ymmword ptr [rsi + 100h], ymm0
	vmovdqa ymmword ptr [rsi + 120h], ymm0

	vmovdqa ymmword ptr [rsi + 140h], ymm0
	vmovdqa ymmword ptr [rsi + 160h], ymm0
	vmovdqa ymmword ptr [rsi + 180h], ymm0
	vmovdqa ymmword ptr [rsi + 1a0h], ymm0
	vmovdqa ymmword ptr [rsi + 1c0h], ymm0
	vmovdqa ymmword ptr [rsi + 1e0h], ymm0
	vmovdqa ymmword ptr [rsi + 200h], ymm0
	vmovdqa ymmword ptr [rsi + 220h], ymm0
	vmovdqa ymmword ptr [rsi + 240h], ymm0
	vmovdqa ymmword ptr [rsi + 260h], ymm0

	add rsi, BUFFER_SIZE

	vmovdqa ymmword ptr [rsi + 000h], ymm0
	vmovdqa ymmword ptr [rsi + 020h], ymm0
	vmovdqa ymmword ptr [rsi + 040h], ymm0
	vmovdqa ymmword ptr [rsi + 060h], ymm0
	vmovdqa ymmword ptr [rsi + 080h], ymm0
	vmovdqa ymmword ptr [rsi + 0a0h], ymm0
	vmovdqa ymmword ptr [rsi + 0c0h], ymm0
	vmovdqa ymmword ptr [rsi + 0e0h], ymm0
	vmovdqa ymmword ptr [rsi + 100h], ymm0
	vmovdqa ymmword ptr [rsi + 120h], ymm0

	vmovdqa ymmword ptr [rsi + 140h], ymm0
	vmovdqa ymmword ptr [rsi + 160h], ymm0
	vmovdqa ymmword ptr [rsi + 180h], ymm0
	vmovdqa ymmword ptr [rsi + 1a0h], ymm0
	vmovdqa ymmword ptr [rsi + 1c0h], ymm0
	vmovdqa ymmword ptr [rsi + 1e0h], ymm0
	vmovdqa ymmword ptr [rsi + 200h], ymm0
	vmovdqa ymmword ptr [rsi + 220h], ymm0
	vmovdqa ymmword ptr [rsi + 240h], ymm0
	vmovdqa ymmword ptr [rsi + 260h], ymm0
	
	add rsi, BUFFER_SIZE

	vmovdqa ymmword ptr [rsi + 000h], ymm0
	vmovdqa ymmword ptr [rsi + 020h], ymm0
	vmovdqa ymmword ptr [rsi + 040h], ymm0
	vmovdqa ymmword ptr [rsi + 060h], ymm0
	vmovdqa ymmword ptr [rsi + 080h], ymm0
	vmovdqa ymmword ptr [rsi + 0a0h], ymm0
	vmovdqa ymmword ptr [rsi + 0c0h], ymm0
	vmovdqa ymmword ptr [rsi + 0e0h], ymm0
	vmovdqa ymmword ptr [rsi + 100h], ymm0
	vmovdqa ymmword ptr [rsi + 120h], ymm0

	vmovdqa ymmword ptr [rsi + 140h], ymm0
	vmovdqa ymmword ptr [rsi + 160h], ymm0
	vmovdqa ymmword ptr [rsi + 180h], ymm0
	vmovdqa ymmword ptr [rsi + 1a0h], ymm0
	vmovdqa ymmword ptr [rsi + 1c0h], ymm0
	vmovdqa ymmword ptr [rsi + 1e0h], ymm0
	vmovdqa ymmword ptr [rsi + 200h], ymm0
	vmovdqa ymmword ptr [rsi + 220h], ymm0
	vmovdqa ymmword ptr [rsi + 240h], ymm0
	vmovdqa ymmword ptr [rsi + 260h], ymm0

	add rsi, BUFFER_SIZE

	vmovdqa ymmword ptr [rsi + 000h], ymm0
	vmovdqa ymmword ptr [rsi + 020h], ymm0
	vmovdqa ymmword ptr [rsi + 040h], ymm0
	vmovdqa ymmword ptr [rsi + 060h], ymm0
	vmovdqa ymmword ptr [rsi + 080h], ymm0
	vmovdqa ymmword ptr [rsi + 0a0h], ymm0
	vmovdqa ymmword ptr [rsi + 0c0h], ymm0
	vmovdqa ymmword ptr [rsi + 0e0h], ymm0
	vmovdqa ymmword ptr [rsi + 100h], ymm0
	vmovdqa ymmword ptr [rsi + 120h], ymm0

	vmovdqa ymmword ptr [rsi + 140h], ymm0
	vmovdqa ymmword ptr [rsi + 160h], ymm0
	vmovdqa ymmword ptr [rsi + 180h], ymm0
	vmovdqa ymmword ptr [rsi + 1a0h], ymm0
	vmovdqa ymmword ptr [rsi + 1c0h], ymm0
	vmovdqa ymmword ptr [rsi + 1e0h], ymm0
	vmovdqa ymmword ptr [rsi + 200h], ymm0
	vmovdqa ymmword ptr [rsi + 220h], ymm0
	vmovdqa ymmword ptr [rsi + 240h], ymm0
	vmovdqa ymmword ptr [rsi + 260h], ymm0

	ret

clear_sprite_buffer endp

;map_height=0
;map_width=0
;tile_height=0
;tile_width=0
;colour_depth=0
;tile_definition_count=0

;rept 4								; map_height
;	map_width=0
;	rept 4							; map_width
;		tile_height=0
;		rept 2						; tile_height
;			tile_width=0
;			rept 2					; tile_width
;				colour_depth=0
;				rept 4				; colour_depth
					;tile_definition_proc map_height, map_width, tile_height, tile_width, colour_depth, tile_definition_count

;					colour_depth=colour_depth+1
;					tile_definition_count=tile_definition_count+1
;				endm
;				tile_width=tile_width+1
;			endm
;			tile_height=tile_height+1
;		endm
;		map_width=map_width+1
;	endm	
;	map_height=map_height+1
;endm





align 8
vera_default_palette:
; display here as xRGB, but written to memory as little endian, so GBxR
dw 0000h, 0fffh, 0800h, 0afeh, 0c4ch, 00c5h, 000ah, 0ee7h, 0d85h, 0640h, 0f77h, 0333h, 0777h, 0af6h, 008fh, 0bbbh
dw 0000h, 0111h, 0222h, 0333h, 0444h, 0555h, 0666h, 0777h, 0888h, 0999h, 0aaah, 0bbbh, 0ccch, 0dddh, 0eeeh, 0fffh
dw 0211h, 0433h, 0644h, 0866h, 0a88h, 0c99h, 0fbbh, 0211h, 0422h, 0633h, 0844h, 0a55h, 0c66h, 0f77h, 0200h, 0411h
dw 0611h, 0822h, 0a22h, 0c33h, 0f33h, 0200h, 0400h, 0600h, 0800h, 0a00h, 0c00h, 0f00h, 0221h, 0443h, 0664h, 0886h
dw 0aa8h, 0cc9h, 0febh, 0211h, 0432h, 0653h, 0874h, 0a95h, 0cb6h, 0fd7h, 0210h, 0431h, 0651h, 0862h, 0a82h, 0ca3h
dw 0fc3h, 0210h, 0430h, 0640h, 0860h, 0a80h, 0c90h, 0fb0h, 0121h, 0343h, 0564h, 0786h, 09a8h, 0bc9h, 0dfbh, 0121h
dw 0342h, 0463h, 0684h, 08a5h, 09c6h, 0bf7h, 0120h, 0241h, 0461h, 0582h, 06a2h, 08c3h, 09f3h, 0120h, 0240h, 0360h
dw 0480h, 05a0h, 06c0h, 07f0h, 0121h, 0343h, 0465h, 0686h, 08a8h, 09cah, 0bfch, 0121h, 0242h, 0364h, 0485h, 05a6h
dw 06c8h, 07f9h, 0020h, 0141h, 0162h, 0283h, 02a4h, 03c5h, 03f6h, 0020h, 0041h, 0061h, 0082h, 00a2h, 00c3h, 00f3h
dw 0122h, 0344h, 0466h, 0688h, 08aah, 09cch, 0bffh, 0122h, 0244h, 0366h, 0488h, 05aah, 06cch, 07ffh, 0022h, 0144h
dw 0166h, 0288h, 02aah, 03cch, 03ffh, 0022h, 0044h, 0066h, 0088h, 00aah, 00cch, 00ffh, 0112h, 0334h, 0456h, 0668h
dw 088ah, 09ach, 0bcfh, 0112h, 0224h, 0346h, 0458h, 056ah, 068ch, 079fh, 0002h, 0114h, 0126h, 0238h, 024ah, 035ch
dw 036fh, 0002h, 0014h, 0016h, 0028h, 002ah, 003ch, 003fh, 0112h, 0334h, 0546h, 0768h, 098ah, 0b9ch, 0dbfh, 0112h
dw 0324h, 0436h, 0648h, 085ah, 096ch, 0b7fh, 0102h, 0214h, 0416h, 0528h, 062ah, 083ch, 093fh, 0102h, 0204h, 0306h
dw 0408h, 050ah, 060ch, 070fh, 0212h, 0434h, 0646h, 0868h, 0a8ah, 0c9ch, 0fbeh, 0211h, 0423h, 0635h, 0847h, 0a59h
dw 0c6bh, 0f7dh, 0201h, 0413h, 0615h, 0826h, 0a28h, 0c3ah, 0f3ch, 0201h, 0403h, 0604h, 0806h, 0a08h, 0c09h, 0f0bh

; 320 multiplication lut for the bitmap offset
align 8
bitmap_width_320_lut:
qword 0, 320, 640, 960, 1280, 1600, 1920, 2240, 2560, 2880, 3200, 3520, 3840, 4160, 4480, 4800
qword 5120, 5440, 5760, 6080, 6400, 6720, 7040, 7360, 7680, 8000, 8320, 8640, 8960, 9280, 9600, 9920
qword 10240, 10560, 10880, 11200, 11520, 11840, 12160, 12480, 12800, 13120, 13440, 13760, 14080, 14400, 14720, 15040
qword 15360, 15680, 16000, 16320, 16640, 16960, 17280, 17600, 17920, 18240, 18560, 18880, 19200, 19520, 19840, 20160
qword 20480, 20800, 21120, 21440, 21760, 22080, 22400, 22720, 23040, 23360, 23680, 24000, 24320, 24640, 24960, 25280
qword 25600, 25920, 26240, 26560, 26880, 27200, 27520, 27840, 28160, 28480, 28800, 29120, 29440, 29760, 30080, 30400
qword 30720, 31040, 31360, 31680, 32000, 32320, 32640, 32960, 33280, 33600, 33920, 34240, 34560, 34880, 35200, 35520
qword 35840, 36160, 36480, 36800, 37120, 37440, 37760, 38080, 38400, 38720, 39040, 39360, 39680, 40000, 40320, 40640
qword 40960, 41280, 41600, 41920, 42240, 42560, 42880, 43200, 43520, 43840, 44160, 44480, 44800, 45120, 45440, 45760
qword 46080, 46400, 46720, 47040, 47360, 47680, 48000, 48320, 48640, 48960, 49280, 49600, 49920, 50240, 50560, 50880
qword 51200, 51520, 51840, 52160, 52480, 52800, 53120, 53440, 53760, 54080, 54400, 54720, 55040, 55360, 55680, 56000
qword 56320, 56640, 56960, 57280, 57600, 57920, 58240, 58560, 58880, 59200, 59520, 59840, 60160, 60480, 60800, 61120
qword 61440, 61760, 62080, 62400, 62720, 63040, 63360, 63680, 64000, 64320, 64640, 64960, 65280, 65600, 65920, 66240
qword 66560, 66880, 67200, 67520, 67840, 68160, 68480, 68800, 69120, 69440, 69760, 70080, 70400, 70720, 71040, 71360
qword 71680, 72000, 72320, 72640, 72960, 73280, 73600, 73920, 74240, 74560, 74880, 75200, 75520, 75840, 76160, 76480
qword 76800, 77120, 77440, 77760, 78080, 78400, 78720, 79040, 79360, 79680, 80000, 80320, 80640, 80960, 81280, 81600
qword 81920, 82240, 82560, 82880, 83200, 83520, 83840, 84160, 84480, 84800, 85120, 85440, 85760, 86080, 86400, 86720
qword 87040, 87360, 87680, 88000, 88320, 88640, 88960, 89280, 89600, 89920, 90240, 90560, 90880, 91200, 91520, 91840
qword 92160, 92480, 92800, 93120, 93440, 93760, 94080, 94400, 94720, 95040, 95360, 95680, 96000, 96320, 96640, 96960
qword 97280, 97600, 97920, 98240, 98560, 98880, 99200, 99520, 99840, 100160, 100480, 100800, 101120, 101440, 101760, 102080
qword 102400, 102720, 103040, 103360, 103680, 104000, 104320, 104640, 104960, 105280, 105600, 105920, 106240, 106560, 106880, 107200
qword 107520, 107840, 108160, 108480, 108800, 109120, 109440, 109760, 110080, 110400, 110720, 111040, 111360, 111680, 112000, 112320
qword 112640, 112960, 113280, 113600, 113920, 114240, 114560, 114880, 115200, 115520, 115840, 116160, 116480, 116800, 117120, 117440
qword 117760, 118080, 118400, 118720, 119040, 119360, 119680, 120000, 120320, 120640, 120960, 121280, 121600, 121920, 122240, 122560
qword 122880, 123200, 123520, 123840, 124160, 124480, 124800, 125120, 125440, 125760, 126080, 126400, 126720, 127040, 127360, 127680
qword 128000, 128320, 128640, 128960, 129280, 129600, 129920, 130240, 130560, 130880, 131200, 131520, 131840, 132160, 132480, 132800
qword 133120, 133440, 133760, 134080, 134400, 134720, 135040, 135360, 135680, 136000, 136320, 136640, 136960, 137280, 137600, 137920
qword 138240, 138560, 138880, 139200, 139520, 139840, 140160, 140480, 140800, 141120, 141440, 141760, 142080, 142400, 142720, 143040
qword 143360, 143680, 144000, 144320, 144640, 144960, 145280, 145600, 145920, 146240, 146560, 146880, 147200, 147520, 147840, 148160
qword 148480, 148800, 149120, 149440, 149760, 150080, 150400, 150720, 151040, 151360, 151680, 152000, 152320, 152640, 152960, 153280
qword 153600, 153920, 154240, 154560, 154880, 155200, 155520, 155840, 156160, 156480, 156800, 157120, 157440, 157760, 158080, 158400
qword 158720, 159040, 159360, 159680, 160000, 160320, 160640, 160960, 161280, 161600, 161920, 162240, 162560, 162880, 163200, 163520
qword 163840, 164160, 164480, 164800, 165120, 165440, 165760, 166080, 166400, 166720, 167040, 167360, 167680, 168000, 168320, 168640
qword 168960, 169280, 169600, 169920, 170240, 170560, 170880, 171200, 171520, 171840, 172160, 172480, 172800, 173120, 173440, 173760
qword 174080, 174400, 174720, 175040, 175360, 175680, 176000, 176320, 176640, 176960, 177280, 177600, 177920, 178240, 178560, 178880
qword 179200, 179520, 179840, 180160, 180480, 180800, 181120, 181440, 181760, 182080, 182400, 182720, 183040, 183360, 183680, 184000
qword 184320, 184640, 184960, 185280, 185600, 185920, 186240, 186560, 186880, 187200, 187520, 187840, 188160, 188480, 188800, 189120
qword 189440, 189760, 190080, 190400, 190720, 191040, 191360, 191680, 192000, 192320, 192640, 192960, 193280, 193600, 193920, 194240
qword 194560, 194880, 195200, 195520, 195840, 196160, 196480, 196800, 197120, 197440, 197760, 198080, 198400, 198720, 199040, 199360
qword 199680, 200000, 200320, 200640, 200960, 201280, 201600, 201920, 202240, 202560, 202880, 203200, 203520, 203840, 204160, 204480
qword 204800, 205120, 205440, 205760, 206080, 206400, 206720, 207040, 207360, 207680, 208000, 208320, 208640, 208960, 209280, 209600
qword 209920, 210240, 210560, 210880, 211200, 211520, 211840, 212160, 212480, 212800, 213120, 213440, 213760, 214080, 214400, 214720
qword 215040, 215360, 215680, 216000, 216320, 216640, 216960, 217280, 217600, 217920, 218240, 218560, 218880, 219200, 219520, 219840
qword 220160, 220480, 220800, 221120, 221440, 221760, 222080, 222400, 222720, 223040, 223360, 223680, 224000, 224320, 224640, 224960
qword 225280, 225600, 225920, 226240, 226560, 226880, 227200, 227520, 227840, 228160, 228480, 228800, 229120, 229440, 229760, 230080
qword 230400, 230720, 231040, 231360, 231680, 232000, 232320, 232640, 232960, 233280, 233600, 233920, 234240, 234560, 234880, 235200
qword 235520, 235840, 236160, 236480, 236800, 237120, 237440, 237760, 238080, 238400, 238720, 239040, 239360, 239680, 240000, 240320
qword 240640, 240960, 241280, 241600, 241920, 242240, 242560, 242880, 243200, 243520, 243840, 244160, 244480, 244800, 245120, 245440
qword 245760, 246080, 246400, 246720, 247040, 247360, 247680, 248000, 248320, 248640, 248960, 249280, 249600, 249920, 250240, 250560
qword 250880, 251200, 251520, 251840, 252160, 252480, 252800, 253120, 253440, 253760, 254080, 254400, 254720, 255040, 255360, 255680
qword 256000, 256320, 256640, 256960, 257280, 257600, 257920, 258240, 258560, 258880, 259200, 259520, 259840, 260160, 260480, 260800
qword 261120, 261440, 261760, 262080, 262400, 262720, 263040, 263360, 263680, 264000, 264320, 264640, 264960, 265280, 265600, 265920
qword 266240, 266560, 266880, 267200, 267520, 267840, 268160, 268480, 268800, 269120, 269440, 269760, 270080, 270400, 270720, 271040
qword 271360, 271680, 272000, 272320, 272640, 272960, 273280, 273600, 273920, 274240, 274560, 274880, 275200, 275520, 275840, 276160
qword 276480, 276800, 277120, 277440, 277760, 278080, 278400, 278720, 279040, 279360, 279680, 280000, 280320, 280640, 280960, 281280
qword 281600, 281920, 282240, 282560, 282880, 283200, 283520, 283840, 284160, 284480, 284800, 285120, 285440, 285760, 286080, 286400
qword 286720, 287040, 287360, 287680, 288000, 288320, 288640, 288960, 289280, 289600, 289920, 290240, 290560, 290880, 291200, 291520
qword 291840, 292160, 292480, 292800, 293120, 293440, 293760, 294080, 294400, 294720, 295040, 295360, 295680, 296000, 296320, 296640
qword 296960, 297280, 297600, 297920, 298240, 298560, 298880, 299200, 299520, 299840, 300160, 300480, 300800, 301120, 301440, 301760
qword 302080, 302400, 302720, 303040, 303360, 303680, 304000, 304320, 304640, 304960, 305280, 305600, 305920, 306240, 306560, 306880

align 8
bitmap_width_640_lut:
qword 0, 640, 1280, 1920, 2560, 3200, 3840, 4480, 5120, 5760, 6400, 7040, 7680, 8320, 8960, 9600
qword 10240, 10880, 11520, 12160, 12800, 13440, 14080, 14720, 15360, 16000, 16640, 17280, 17920, 18560, 19200, 19840
qword 20480, 21120, 21760, 22400, 23040, 23680, 24320, 24960, 25600, 26240, 26880, 27520, 28160, 28800, 29440, 30080
qword 30720, 31360, 32000, 32640, 33280, 33920, 34560, 35200, 35840, 36480, 37120, 37760, 38400, 39040, 39680, 40320
qword 40960, 41600, 42240, 42880, 43520, 44160, 44800, 45440, 46080, 46720, 47360, 48000, 48640, 49280, 49920, 50560
qword 51200, 51840, 52480, 53120, 53760, 54400, 55040, 55680, 56320, 56960, 57600, 58240, 58880, 59520, 60160, 60800
qword 61440, 62080, 62720, 63360, 64000, 64640, 65280, 65920, 66560, 67200, 67840, 68480, 69120, 69760, 70400, 71040
qword 71680, 72320, 72960, 73600, 74240, 74880, 75520, 76160, 76800, 77440, 78080, 78720, 79360, 80000, 80640, 81280
qword 81920, 82560, 83200, 83840, 84480, 85120, 85760, 86400, 87040, 87680, 88320, 88960, 89600, 90240, 90880, 91520
qword 92160, 92800, 93440, 94080, 94720, 95360, 96000, 96640, 97280, 97920, 98560, 99200, 99840, 100480, 101120, 101760
qword 102400, 103040, 103680, 104320, 104960, 105600, 106240, 106880, 107520, 108160, 108800, 109440, 110080, 110720, 111360, 112000
qword 112640, 113280, 113920, 114560, 115200, 115840, 116480, 117120, 117760, 118400, 119040, 119680, 120320, 120960, 121600, 122240
qword 122880, 123520, 124160, 124800, 125440, 126080, 126720, 127360, 128000, 128640, 129280, 129920, 130560, 131200, 131840, 132480
qword 133120, 133760, 134400, 135040, 135680, 136320, 136960, 137600, 138240, 138880, 139520, 140160, 140800, 141440, 142080, 142720
qword 143360, 144000, 144640, 145280, 145920, 146560, 147200, 147840, 148480, 149120, 149760, 150400, 151040, 151680, 152320, 152960
qword 153600, 154240, 154880, 155520, 156160, 156800, 157440, 158080, 158720, 159360, 160000, 160640, 161280, 161920, 162560, 163200
qword 163840, 164480, 165120, 165760, 166400, 167040, 167680, 168320, 168960, 169600, 170240, 170880, 171520, 172160, 172800, 173440
qword 174080, 174720, 175360, 176000, 176640, 177280, 177920, 178560, 179200, 179840, 180480, 181120, 181760, 182400, 183040, 183680
qword 184320, 184960, 185600, 186240, 186880, 187520, 188160, 188800, 189440, 190080, 190720, 191360, 192000, 192640, 193280, 193920
qword 194560, 195200, 195840, 196480, 197120, 197760, 198400, 199040, 199680, 200320, 200960, 201600, 202240, 202880, 203520, 204160
qword 204800, 205440, 206080, 206720, 207360, 208000, 208640, 209280, 209920, 210560, 211200, 211840, 212480, 213120, 213760, 214400
qword 215040, 215680, 216320, 216960, 217600, 218240, 218880, 219520, 220160, 220800, 221440, 222080, 222720, 223360, 224000, 224640
qword 225280, 225920, 226560, 227200, 227840, 228480, 229120, 229760, 230400, 231040, 231680, 232320, 232960, 233600, 234240, 234880
qword 235520, 236160, 236800, 237440, 238080, 238720, 239360, 240000, 240640, 241280, 241920, 242560, 243200, 243840, 244480, 245120
qword 245760, 246400, 247040, 247680, 248320, 248960, 249600, 250240, 250880, 251520, 252160, 252800, 253440, 254080, 254720, 255360
qword 256000, 256640, 257280, 257920, 258560, 259200, 259840, 260480, 261120, 261760, 262400, 263040, 263680, 264320, 264960, 265600
qword 266240, 266880, 267520, 268160, 268800, 269440, 270080, 270720, 271360, 272000, 272640, 273280, 273920, 274560, 275200, 275840
qword 276480, 277120, 277760, 278400, 279040, 279680, 280320, 280960, 281600, 282240, 282880, 283520, 284160, 284800, 285440, 286080
qword 286720, 287360, 288000, 288640, 289280, 289920, 290560, 291200, 291840, 292480, 293120, 293760, 294400, 295040, 295680, 296320
qword 296960, 297600, 298240, 298880, 299520, 300160, 300800, 301440, 302080, 302720, 303360, 304000, 304640, 305280, 305920, 306560
qword 307200, 307840, 308480, 309120, 309760, 310400, 311040, 311680, 312320, 312960, 313600, 314240, 314880, 315520, 316160, 316800
qword 317440, 318080, 318720, 319360, 320000, 320640, 321280, 321920, 322560, 323200, 323840, 324480, 325120, 325760, 326400, 327040
qword 327680, 328320, 328960, 329600, 330240, 330880, 331520, 332160, 332800, 333440, 334080, 334720, 335360, 336000, 336640, 337280
qword 337920, 338560, 339200, 339840, 340480, 341120, 341760, 342400, 343040, 343680, 344320, 344960, 345600, 346240, 346880, 347520
qword 348160, 348800, 349440, 350080, 350720, 351360, 352000, 352640, 353280, 353920, 354560, 355200, 355840, 356480, 357120, 357760
qword 358400, 359040, 359680, 360320, 360960, 361600, 362240, 362880, 363520, 364160, 364800, 365440, 366080, 366720, 367360, 368000
qword 368640, 369280, 369920, 370560, 371200, 371840, 372480, 373120, 373760, 374400, 375040, 375680, 376320, 376960, 377600, 378240
qword 378880, 379520, 380160, 380800, 381440, 382080, 382720, 383360, 384000, 384640, 385280, 385920, 386560, 387200, 387840, 388480
qword 389120, 389760, 390400, 391040, 391680, 392320, 392960, 393600, 394240, 394880, 395520, 396160, 396800, 397440, 398080, 398720
qword 399360, 400000, 400640, 401280, 401920, 402560, 403200, 403840, 404480, 405120, 405760, 406400, 407040, 407680, 408320, 408960
qword 409600, 410240, 410880, 411520, 412160, 412800, 413440, 414080, 414720, 415360, 416000, 416640, 417280, 417920, 418560, 419200
qword 419840, 420480, 421120, 421760, 422400, 423040, 423680, 424320, 424960, 425600, 426240, 426880, 427520, 428160, 428800, 429440
qword 430080, 430720, 431360, 432000, 432640, 433280, 433920, 434560, 435200, 435840, 436480, 437120, 437760, 438400, 439040, 439680
qword 440320, 440960, 441600, 442240, 442880, 443520, 444160, 444800, 445440, 446080, 446720, 447360, 448000, 448640, 449280, 449920
qword 450560, 451200, 451840, 452480, 453120, 453760, 454400, 455040, 455680, 456320, 456960, 457600, 458240, 458880, 459520, 460160
qword 460800, 461440, 462080, 462720, 463360, 464000, 464640, 465280, 465920, 466560, 467200, 467840, 468480, 469120, 469760, 470400
qword 471040, 471680, 472320, 472960, 473600, 474240, 474880, 475520, 476160, 476800, 477440, 478080, 478720, 479360, 480000, 480640
qword 481280, 481920, 482560, 483200, 483840, 484480, 485120, 485760, 486400, 487040, 487680, 488320, 488960, 489600, 490240, 490880
qword 491520, 492160, 492800, 493440, 494080, 494720, 495360, 496000, 496640, 497280, 497920, 498560, 499200, 499840, 500480, 501120
qword 501760, 502400, 503040, 503680, 504320, 504960, 505600, 506240, 506880, 507520, 508160, 508800, 509440, 510080, 510720, 511360
qword 512000, 512640, 513280, 513920, 514560, 515200, 515840, 516480, 517120, 517760, 518400, 519040, 519680, 520320, 520960, 521600
qword 522240, 522880, 523520, 524160, 524800, 525440, 526080, 526720, 527360, 528000, 528640, 529280, 529920, 530560, 531200, 531840
qword 532480, 533120, 533760, 534400, 535040, 535680, 536320, 536960, 537600, 538240, 538880, 539520, 540160, 540800, 541440, 542080
qword 542720, 543360, 544000, 544640, 545280, 545920, 546560, 547200, 547840, 548480, 549120, 549760, 550400, 551040, 551680, 552320
qword 552960, 553600, 554240, 554880, 555520, 556160, 556800, 557440, 558080, 558720, 559360, 560000, 560640, 561280, 561920, 562560
qword 563200, 563840, 564480, 565120, 565760, 566400, 567040, 567680, 568320, 568960, 569600, 570240, 570880, 571520, 572160, 572800
qword 573440, 574080, 574720, 575360, 576000, 576640, 577280, 577920, 578560, 579200, 579840, 580480, 581120, 581760, 582400, 583040
qword 583680, 584320, 584960, 585600, 586240, 586880, 587520, 588160, 588800, 589440, 590080, 590720, 591360, 592000, 592640, 593280
qword 593920, 594560, 595200, 595840, 596480, 597120, 597760, 598400, 599040, 599680, 600320, 600960, 601600, 602240, 602880, 603520
qword 604160, 604800, 605440, 606080, 606720, 607360, 608000, 608640, 609280, 609920, 610560, 611200, 611840, 612480, 613120, 613760

align 8
should_display_table:
; 0 - dont render
; 1 - pull from buffer
; 2 - normal
; 3 - render to buffer
; 4 - render sprites to buffer
; 5 - line reset
; 6 - screen reset
; 7 - scale reset
; 8 - clear the display's sprites, render to buffer
; 9 - the sprites' line buffer swap, render to buffer
; 10 - the sprite renderer stops, render to buffer
; 11 - the layers render, pull from buffer (the last visible line)
; 12 - the layers render to the buffer
; 13 - line end, no line start: the buffers swap, the layers carry on

REPT 479
	REPT 640
		db 2
	ENDM
	db 8			; dot 640
	REPT 155
		db 3
	ENDM
	db 9			; dot 796
	db 10			; dot 797
	db 0
	db 5
ENDM

; last visible line: the layers render (VERA starts a line on it), the sprites don't
REPT 640
	db 11
ENDM
REPT 158
	db 12
ENDM
db 0			; dot 798
db 13			; dot 799: no line start follows

; 480 lines done, end of visible area: on line 480 a layer that hadn't finished line 479's render carries on
REPT 800
	db 12
ENDM
REPT 42
	REPT 800
		db 0
	ENDM
ENDM

; second to last line
REPT 799
	db 0
ENDM
db 7	; scale reset + line end


; last line, render to the buffer
REPT 640
	db 3
ENDM
db 8			; dot 640
REPT 155
	db 3
ENDM
db 9			; dot 796
db 10			; dot 797
db 0
db 6

.code
