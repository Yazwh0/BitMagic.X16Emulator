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


; r11 += layer N's horizontal scroll as VERA uses it for a fetch: the coarse part (which tile) as it is now, and the
; fine part as it was when the line started (layer_latch_line). Uses r10.
add_hscroll macro n
	local w8, done
	movzx r10d, word ptr [rdx].state.layer&n&_hscroll
	cmp byte ptr [rdx].state.layer&n&_tileWidth, 0
	je w8
	and r10d, 0fff0h
	jmp done
w8:
	and r10d, 0fff8h
done:
	or r10w, word ptr [rdx].state.layer&n&_line_fine
	add r11w, r10w
endm

; r10d = 1 if layer N's tile column at x r11 (with the scroll added) is odd: VERA counts tiles from the scrolled start
; and its map word holds two entries, so the column's bottom bit picks the entry, and after an odd one the next fetch is
; a new map word (layer_renderer.v, scrolled_htile_cnt). Uses r10.
layer_column_odd macro n
	local w8
	mov r10d, r11d
	shr r10d, 3
	cmp byte ptr [rdx].state.layer&n&_tileWidth, 0
	je w8
	shr r10d, 1
w8:
	and r10d, 1
endm

render_layers_to_buffer proc
;
; RENDERING TO BUFFER
;
; Needs act x, scaled y + 1 line from VIDEO
;

	; set r12 to scaled y
	mov r12d, dword ptr [rdx].state.scale_y
	shr r12, 16							; adjust to actual value

	; the pixel renderers draw one pixel of their word a clock
	cmp word ptr [rdx].state.layer0_busy, 0
	mov dword ptr [rdx].state.layer0_ended, 0
	je layer0_not_busy
	dec word ptr [rdx].state.layer0_busy
	setz byte ptr [rdx].state.layer0_ended
layer0_not_busy:
	mov dword ptr [rdx].state.layer1_ended, 0
	cmp word ptr [rdx].state.layer1_busy, 0
	je layer1_not_busy
	dec word ptr [rdx].state.layer1_busy
	setz byte ptr [rdx].state.layer1_ended
layer1_not_busy:

	;
	; Render next lines
	;

	;
	; Layer 0
	;

	mov eax, [rdx].state.layer0_wait
	test eax, eax
	jnz layer0_waiting

	mov r11d, dword ptr [rdx].state.layer0_x
	cmp r11d, 640			; optimised check, todo: actual limit is in renderer from buffer
	jge layer0_done
	
	push r12
	push r15

	and r15d, 800h ;01000 0000 0000b			; set r15\buffer position to be just the offset
	or r15d, r11d

	; after a line VERA carried a word into, it fetches that far left of where it draws
	movzx eax, word ptr [rdx].state.layer0_carry
	and eax, LAYER_CARRY_MASK
	sub r11d, eax
	cmp byte ptr [rdx].state.layer0_bitmapMode, 0
	jne layer0_fetch_pos_done
	layer_fetch_pos 0					; tiles: where VERA's counters are, apart from where it draws
layer0_fetch_pos_done:
	and r11d, 0ffffh
	
	; check render state
	mov eax, dword ptr [rdx].state.layer0_state
	lea rbx, state0_jump_table
	add rbx, [rbx + rax * 8]
	jmp rbx

state0_jump_table:
	qword handle0_wait - state0_jump_table	; skip is simply no longer rendering as the line is complete
	qword handle0_fetch_map_start - state0_jump_table	; VERA asks for the bus the clock after
	qword handle0_fetch_map - state0_jump_table
	qword handle0_fetch_tile_start - state0_jump_table
	qword handle0_fetch_tile - state0_jump_table
	qword handle0_render_tile - state0_jump_table
	qword handle0_fetch_bitmap_start - state0_jump_table
	qword handle0_fetch_bitmap - state0_jump_table
	qword handle0_render_bitmap - state0_jump_table

handle0_wait:
	jmp layer0_complete

; VERA's fetch states ask for the bus the clock after they're entered (layer_renderer.v: FETCH_*, then WAIT_FETCH_*
; with the strobe), so a fetch starts here and the bus is taken in the _WAIT state, which runs the fetch below
handle0_fetch_map_start:
	mov [rdx].state.layer0_state, STATE_FETCH_MAP_WAIT
	jmp layer0_complete
handle0_fetch_tile_start:
	mov [rdx].state.layer0_state, STATE_FETCH_TILE_WAIT
	jmp layer0_complete
handle0_fetch_bitmap_start:
	mov [rdx].state.layer0_state, STATE_FETCH_BITMAP_WAIT
	jmp layer0_complete

handle0_fetch_map:
	mov ebx, dword ptr [rdx].state.vram_wait	; cant render anything while waiting on the bus.
	test ebx, ebx
	jnz layer0_complete
	cmp byte ptr [rdx].state.layer0_enable, 0	; off: VERA never asks for the bus, so it waits here
	je layer0_complete

	add r12w, word ptr [rdx].state.layer0_vscroll
	add_hscroll 0
	mov r13d, dword ptr [rdx].state.layer0_mapAddress
	call [rdx].state.layer0_fetchmap
	mov [rdx].state.layer0_mapdata, eax
	mov [rdx].state.layer0_tilecount, ebx
	jmp handle0_fetch_map_wait

handle0_fetch_map_wait: ; todo: move reads to here
	mov [rdx].state.layer0_state, STATE_FETCH_TILE
	mov [rdx].state.layer0_wait, 1
	jmp layer0_complete

handle0_fetch_tile:
	mov ebx, dword ptr [rdx].state.vram_wait	; cant render anything while waiting on the bus.
	test ebx, ebx
	jnz layer0_complete
	cmp byte ptr [rdx].state.layer0_enable, 0	; off: VERA never asks for the bus, so it waits here
	je layer0_complete

	add r12w, word ptr [rdx].state.layer0_vscroll
	mov dword ptr [rdx].state.layer0_tile_line, r12d
	add_hscroll 0
	mov eax, [rdx].state.layer0_mapdata
	layer_column_odd 0
	test r10d, r10d
	jz entry0_low
	shr eax, 16							; an odd column: the word's upper entry
entry0_low:
	and eax, 0ffffh
	mov [rdx].state.layer0_mapentry, eax
	mov r14d, dword ptr [rdx].state.layer0_tileAddress
	call [rdx].state.layer0_fetchtile
	mov [rdx].state.layer0_tiledata, ebx
	mov [rdx].state.layer0_tiledone, r8d
	mov [rdx].state.layer0_tilepos, r10d
	mov [rdx].state.layer0_width, r13d
	mov [rdx].state.layer0_mask, r14d
	mov r12d, [rdx].state.fetch_word
	mov [rdx].state.layer0_tile_word, r12d
	layer_mode_key 0
	mov [rdx].state.layer0_fetch_key, eax
	jmp handle0_fetch_tile_wait

handle0_fetch_tile_wait: ; todo: move reads to here
	mov r15d, STATE_RENDER_TILE
	mov r12d, STATE_RENDER_BITMAP
	movzx rax, byte ptr [rdx].state.layer0_bitmapMode
	test rax, rax
	cmovnz r15d, r12d
	mov [rdx].state.layer0_state, r15d

	mov [rdx].state.layer0_wait, 1
	jmp layer0_complete

handle0_render_tile:
	cmp word ptr [rdx].state.layer0_busy, 0	; VERA's pixel renderer is still drawing the last word
	jne layer0_complete
	push r11
	add_hscroll 0
	layer_column_odd 0
	mov [rdx].state.layer0_column_odd, r10d
	pop r11
	layer_mode_key 0
	cmp eax, [rdx].state.layer0_fetch_key
	jne render0_tile_slow				; the mode changed since the fetch
	mov eax, [rdx].state.layer0_mapentry
	mov ebx, [rdx].state.layer0_tiledata
	mov r10d, [rdx].state.layer0_tilepos
	mov r13d, [rdx].state.layer0_width
	mov r14d, [rdx].state.layer0_mask
	layer_word_store 0
	layer_render_call 0
render0_tile_drawn:

	add dword ptr [rdx].state.layer0_x, eax
	layer_set_busy 0
	layer_add_first_skip 0

	layer_next_word 0, handle0_render_tilecomplete

	mov [rdx].state.layer0_state, STATE_FETCH_TILE
	jmp layer0_complete

render0_tile_slow:
	mov eax, [rdx].state.layer0_mapentry
	mov r10d, [rdx].state.layer0_tilepos
	layer_word_store 0
	call layer0_draw_word
	jmp render0_tile_drawn

render0_bitmap_slow:
	mov eax, [rdx].state.layer0_mapdata
	and eax, 0ffffh
	mov r10d, [rdx].state.layer0_tilepos
	layer_word_store 0
	call layer0_draw_word
	jmp render0_bitmap_drawn

handle0_render_tilecomplete:

	; VERA's map word holds two entries: after an odd column the next fetch is a new map word, else the next entry
	cmp [rdx].state.layer0_column_odd, 0
	jne handle0_postrender_set_fetchmap

	mov [rdx].state.layer0_state, STATE_FETCH_TILE

	jmp layer0_complete

handle0_postrender_set_fetchmap:
	
	mov r15d, STATE_FETCH_MAP
	mov r12d, STATE_FETCH_BITMAP
	movzx rax, [rdx].state.layer0_bitmapMode
	test rax, rax
	cmovnz r15d, r12d
	mov [rdx].state.layer0_state, r15d

	jmp layer0_complete

handle0_fetch_bitmap:
	mov ebx, dword ptr [rdx].state.vram_wait	; cant render anything while waiting on the bus.
	test ebx, ebx
	jnz layer0_complete
	cmp byte ptr [rdx].state.layer0_enable, 0	; off: VERA never asks for the bus, so it waits here
	je layer0_complete

	mov eax, [rdx].state.layer0_mapdata
	mov r14d, dword ptr [rdx].state.layer0_line_bitmap	; the address VERA took at the line start
	call [rdx].state.layer0_fetchtile
	mov [rdx].state.layer0_tiledata, ebx
	mov [rdx].state.layer0_tile_word, ebx
	layer_mode_key 0
	mov [rdx].state.layer0_fetch_key, eax
	jmp handle0_fetch_bitmap_wait

handle0_fetch_bitmap_wait:
	mov [rdx].state.layer0_state, STATE_RENDER_BITMAP
	mov [rdx].state.layer0_wait, 1
	jmp layer0_complete

handle0_render_bitmap:
	cmp word ptr [rdx].state.layer0_busy, 0	; VERA's pixel renderer is still drawing the last word
	jne layer0_complete
	;mov ebx, [rdx].state.layer0_tiledata

	layer_mode_key 0
	cmp eax, [rdx].state.layer0_fetch_key
	jne render0_bitmap_slow			; the mode changed since the fetch
	mov eax, [rdx].state.layer0_mapdata
	and eax, 0ffffh
	mov ebx, [rdx].state.layer0_tiledata
	mov r10d, [rdx].state.layer0_tilepos
	mov r13d, [rdx].state.layer0_width
	mov r14d, [rdx].state.layer0_mask
	layer_word_store 0
	layer_render_call 0
render0_bitmap_drawn:

	add dword ptr [rdx].state.layer0_x, eax
	layer_set_busy 0
	layer_add_first_skip 0

	mov r15d, STATE_FETCH_MAP
	mov r12d, STATE_FETCH_BITMAP
	movzx rax, [rdx].state.layer0_bitmapMode
	test rax, rax
	cmovnz r15d, r12d
	mov [rdx].state.layer0_state, r15d

	jmp layer0_complete

layer0_waiting:
	dec eax
	mov [rdx].state.layer0_wait, eax
	jmp layer0_done
	
layer0_complete:
	pop r15
	pop r12

layer0_skip:
layer0_done:
	


	;
	; Layer 1
	;
	mov eax, [rdx].state.layer1_wait
	test eax, eax
	jnz layer1_waiting
		
	mov r11d, dword ptr [rdx].state.layer1_x
	cmp r11d, 640
	jge layer1_done

	push r12
	push r15

	and r15d, 800h		; set r15\buffer position to be just the offset
	or r15d, r11d

	; after a line VERA carried a word into, it fetches that far left of where it draws
	movzx eax, word ptr [rdx].state.layer1_carry
	and eax, LAYER_CARRY_MASK
	sub r11d, eax
	cmp byte ptr [rdx].state.layer1_bitmapMode, 0
	jne layer1_fetch_pos_done
	layer_fetch_pos 1					; tiles: where VERA's counters are, apart from where it draws
layer1_fetch_pos_done:
	and r11d, 0ffffh

	; check render state
	mov eax, dword ptr [rdx].state.layer1_state
	lea rbx, state1_jump_table
	add rbx, [rbx + rax * 8]
	jmp rbx

state1_jump_table:
	qword handle1_wait - state1_jump_table	; skip is simply no longer rendering as the line is complete
	qword handle1_fetch_map_start - state1_jump_table	; VERA asks for the bus the clock after
	qword handle1_fetch_map - state1_jump_table
	qword handle1_fetch_tile_start - state1_jump_table
	qword handle1_fetch_tile - state1_jump_table
	qword handle1_render_tile - state1_jump_table
	qword handle1_fetch_bitmap_start - state1_jump_table
	qword handle1_fetch_bitmap - state1_jump_table
	qword handle1_render_bitmap - state1_jump_table
handle1_wait:
	jmp layer1_complete

; VERA's fetch states ask for the bus the clock after they're entered (layer_renderer.v: FETCH_*, then WAIT_FETCH_*
; with the strobe), so a fetch starts here and the bus is taken in the _WAIT state, which runs the fetch below
handle1_fetch_map_start:
	mov [rdx].state.layer1_state, STATE_FETCH_MAP_WAIT
	jmp layer1_complete
handle1_fetch_tile_start:
	mov [rdx].state.layer1_state, STATE_FETCH_TILE_WAIT
	jmp layer1_complete
handle1_fetch_bitmap_start:
	mov [rdx].state.layer1_state, STATE_FETCH_BITMAP_WAIT
	jmp layer1_complete

handle1_fetch_map:
	mov ebx, dword ptr [rdx].state.vram_wait	; cant render anything while waiting on the bus.
	test ebx, ebx
	jnz layer1_complete
	cmp byte ptr [rdx].state.layer1_enable, 0	; off: VERA never asks for the bus, so it waits here
	je layer1_complete

	add r12w, word ptr [rdx].state.layer1_vscroll
	add_hscroll 1
	mov r13d, dword ptr [rdx].state.layer1_mapAddress
	call [rdx].state.layer1_fetchmap
	mov [rdx].state.layer1_mapdata, eax
	mov [rdx].state.layer1_tilecount, ebx
	jmp handle1_fetch_map_wait

handle1_fetch_map_wait: ; todo: move reads to here
	mov [rdx].state.layer1_wait, 1
	mov [rdx].state.layer1_state, STATE_FETCH_TILE
	jmp layer1_complete

handle1_fetch_tile:
	mov ebx, dword ptr [rdx].state.vram_wait	; cant render anything while waiting on the bus.
	test ebx, ebx
	jnz layer1_complete
	cmp byte ptr [rdx].state.layer1_enable, 0	; off: VERA never asks for the bus, so it waits here
	je layer1_complete

	add r12w, word ptr [rdx].state.layer1_vscroll
	mov dword ptr [rdx].state.layer1_tile_line, r12d
	add_hscroll 1
	mov eax, [rdx].state.layer1_mapdata
	layer_column_odd 1
	test r10d, r10d
	jz entry1_low
	shr eax, 16							; an odd column: the word's upper entry
entry1_low:
	and eax, 0ffffh
	mov [rdx].state.layer1_mapentry, eax
	mov r14d, dword ptr [rdx].state.layer1_tileAddress
	call [rdx].state.layer1_fetchtile
	mov [rdx].state.layer1_tiledata, ebx
	mov [rdx].state.layer1_tiledone, r8d
	mov [rdx].state.layer1_tilepos, r10d
	mov [rdx].state.layer1_width, r13d
	mov [rdx].state.layer1_mask, r14d
	mov r12d, [rdx].state.fetch_word
	mov [rdx].state.layer1_tile_word, r12d
	layer_mode_key 1
	mov [rdx].state.layer1_fetch_key, eax
	jmp handle1_fetch_tile_wait

handle1_fetch_tile_wait: ; todo: move reads to here
	mov r15d, STATE_RENDER_TILE
	mov r12d, STATE_RENDER_BITMAP
	movzx rax, byte ptr [rdx].state.layer1_bitmapMode
	test rax, rax
	cmovnz r15d, r12d
	mov [rdx].state.layer1_state, r15d

	mov [rdx].state.layer1_wait, 1
	jmp layer1_complete

handle1_render_tile:
	cmp word ptr [rdx].state.layer1_busy, 0	; VERA's pixel renderer is still drawing the last word
	jne layer1_complete
	push r11
	add_hscroll 1
	layer_column_odd 1
	mov [rdx].state.layer1_column_odd, r10d
	pop r11
	layer_mode_key 1
	cmp eax, [rdx].state.layer1_fetch_key
	jne render1_tile_slow				; the mode changed since the fetch
	mov eax, [rdx].state.layer1_mapentry
	mov ebx, [rdx].state.layer1_tiledata
	mov r10d, [rdx].state.layer1_tilepos
	mov r13d, [rdx].state.layer1_width
	mov r14d, [rdx].state.layer1_mask
	layer_word_store 1
	layer_render_call 1
render1_tile_drawn:
	add dword ptr [rdx].state.layer1_x, eax
	layer_set_busy 1
	layer_add_first_skip 1

	layer_next_word 1, handle1_render_tilecomplete

	mov [rdx].state.layer1_state, STATE_FETCH_TILE
	jmp layer1_complete

render1_tile_slow:
	mov eax, [rdx].state.layer1_mapentry
	mov r10d, [rdx].state.layer1_tilepos
	layer_word_store 1
	call layer1_draw_word
	jmp render1_tile_drawn

render1_bitmap_slow:
	mov eax, [rdx].state.layer1_mapdata
	and eax, 0ffffh
	mov r10d, [rdx].state.layer1_tilepos
	layer_word_store 1
	call layer1_draw_word
	jmp render1_bitmap_drawn

handle1_render_tilecomplete:

	; VERA's map word holds two entries: after an odd column the next fetch is a new map word, else the next entry
	cmp [rdx].state.layer1_column_odd, 0
	jne handle1_postrender_set_fetchmap

	mov [rdx].state.layer1_state, STATE_FETCH_TILE
	
	jmp layer1_complete

handle1_postrender_set_fetchmap:

	mov r15d, STATE_FETCH_MAP
	mov r12d, STATE_FETCH_BITMAP
	movzx rax, [rdx].state.layer1_bitmapMode
	test rax, rax
	cmovnz r15d, r12d
	mov [rdx].state.layer1_state, r15d

	jmp layer1_complete

handle1_fetch_bitmap:
	mov ebx, dword ptr [rdx].state.vram_wait	; cant render anything while waiting on the bus.
	test ebx, ebx
	jnz layer1_complete
	cmp byte ptr [rdx].state.layer1_enable, 0	; off: VERA never asks for the bus, so it waits here
	je layer1_complete

	mov eax, [rdx].state.layer1_mapdata
	mov r14d, dword ptr [rdx].state.layer1_line_bitmap	; the address VERA took at the line start
	call [rdx].state.layer1_fetchtile
	mov [rdx].state.layer1_tiledata, ebx
	mov [rdx].state.layer1_tile_word, ebx
	layer_mode_key 1
	mov [rdx].state.layer1_fetch_key, eax
	jmp handle1_fetch_bitmap_wait

handle1_fetch_bitmap_wait:
	mov [rdx].state.layer1_state, STATE_RENDER_BITMAP
	mov [rdx].state.layer1_wait, 1
	jmp layer1_complete

handle1_render_bitmap:
	cmp word ptr [rdx].state.layer1_busy, 0	; VERA's pixel renderer is still drawing the last word
	jne layer1_complete
	;mov ebx, [rdx].state.layer1_tiledata

	layer_mode_key 1
	cmp eax, [rdx].state.layer1_fetch_key
	jne render1_bitmap_slow			; the mode changed since the fetch
	mov eax, [rdx].state.layer1_mapdata
	and eax, 0ffffh
	mov ebx, [rdx].state.layer1_tiledata
	mov r10d, [rdx].state.layer1_tilepos
	mov r13d, [rdx].state.layer1_width
	mov r14d, [rdx].state.layer1_mask
	layer_word_store 1
	layer_render_call 1
render1_bitmap_drawn:

	add dword ptr [rdx].state.layer1_x, eax
	layer_set_busy 1
	layer_add_first_skip 1

	mov r15d, STATE_FETCH_MAP
	mov r12d, STATE_FETCH_BITMAP
	movzx rax, [rdx].state.layer1_bitmapMode
	test rax, rax
	cmovnz r15d, r12d
	mov [rdx].state.layer1_state, r15d

	jmp layer1_complete

layer1_waiting:
	dec eax
	mov [rdx].state.layer1_wait, eax
	jmp layer1_done

layer1_complete:
	pop r15
	pop r12

layer1_done:

render_complete_visible:
	ret
render_layers_to_buffer endp