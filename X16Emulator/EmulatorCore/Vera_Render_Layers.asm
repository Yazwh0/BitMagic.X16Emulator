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


; The clock after a line start, with a fetch left over from the last line (layer_line_fetch). If the bus is free its word
; is the line's first, else VERA has the line's own address up by the next clock. Uses eax, r12 and r15.
layer_take_leftover macro n
	local no_bus, bitmap, no_bus_bitmap, done
	cmp dword ptr [rdx].state.vram_wait, 0
	jne no_bus
	cmp byte ptr [rdx].state.layer&n&_enable, 0
	je no_bus
	add dword ptr [rdx].state.vram_wait, 1
	mov [rdx].state.layer&n&_wait, 1
	mov eax, [rdx].state.layer&n&_leftover
	cmp byte ptr [rdx].state.layer&n&_bitmapMode, 0
	jne bitmap
	mov [rdx].state.layer&n&_mapdata, eax
	mov [rdx].state.layer&n&_state, STATE_FETCH_TILE
	jmp done
bitmap:
	mov [rdx].state.layer&n&_tiledata, eax
	mov [rdx].state.layer&n&_state, STATE_RENDER_BITMAP
	jmp done
no_bus:
	mov eax, STATE_FETCH_MAP_WAIT
	cmp byte ptr [rdx].state.layer&n&_bitmapMode, 0
	je no_bus_bitmap
	mov eax, STATE_FETCH_BITMAP_WAIT
no_bus_bitmap:
	mov [rdx].state.layer&n&_state, eax
done:
endm

; VERA's pixel renderer draws one pixel of layer N's word a clock. r8 = the pixels it had left before this one.
layer_draw_pixel macro n
	local idle
	movzx r8d, word ptr [rdx].state.layer&n&_busy
	test r8d, r8d
	jz idle
	dec word ptr [rdx].state.layer&n&_busy
idle:
endm

; Layer N's last word on screen has been started: r11 is its x, 640 or more, and r8 is from layer_draw_pixel. VERA
; finishes the line when the pixel at x 639 is drawn (line_done), and only stops once it has a word ready to draw, so
; until then it carries on fetching. A word that's ready as the next line starts is carried into it (layer_line_carry).
; Goes to done if there's nothing to do on this dot. Uses eax.
layer_past_end macro n, done
	local carry_on, ready
	mov eax, [rdx].state.layer&n&_state
	cmp eax, STATE_WAIT_START
	je done
	cmp eax, STATE_RENDER_TILE
	je ready
	cmp eax, STATE_RENDER_BITMAP
	jne carry_on
ready:
	lea eax, [r11d - 640]					; the word's pixels off the screen
	cmp r8d, eax
	jg carry_on
	mov [rdx].state.layer&n&_state, STATE_WAIT_START
	jmp done
carry_on:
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

	;
	; Render next lines
	;

	;
	; Layer 0
	;

	layer_draw_pixel 0
	mov eax, [rdx].state.layer0_wait
	test eax, eax
	jnz layer0_waiting

	mov r11d, dword ptr [rdx].state.layer0_x
	cmp r11d, 640
	jl layer0_on_screen
	layer_past_end 0, layer0_done
layer0_on_screen:
	
	push r12
	push r15

	and r15d, 800h ;01000 0000 0000b			; set r15\buffer position to be just the offset
	or r15d, r11d

	; after a line VERA carried a word into, it fetches that far left of where it draws
	movzx eax, word ptr [rdx].state.layer0_carry
	sub r11d, eax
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
	qword handle0_fetch_leftover - state0_jump_table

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

handle0_fetch_leftover:
	layer_take_leftover 0
	jmp layer0_complete

handle0_fetch_map:
	mov ebx, dword ptr [rdx].state.vram_wait	; cant render anything while waiting on the bus.
	test ebx, ebx
	jnz layer0_complete
	cmp byte ptr [rdx].state.layer0_enable, 0	; off: VERA never asks for the bus, so it waits here
	je layer0_complete

	layer_read_map 0
	mov [rdx].state.layer0_mapdata, eax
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

	layer_read_tile 0
	mov [rdx].state.layer0_tiledata, ebx
	mov [rdx].state.layer0_tiledone, r8d
	mov [rdx].state.layer0_tilepos, r10d
	mov [rdx].state.layer0_width, r13d
	mov [rdx].state.layer0_mask, r14d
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
	cmp word ptr [rdx].state.layer0_skip, 0
	jne handle0_render_off_screen
	push r11
	add_hscroll 0
	layer_column_odd 0
	mov [rdx].state.layer0_column_odd, r10d
	pop r11
	mov eax, [rdx].state.layer0_mapentry
	mov ebx, [rdx].state.layer0_tiledata
	mov r10d, [rdx].state.layer0_tilepos
	mov r13d, [rdx].state.layer0_width
	mov r14d, [rdx].state.layer0_mask
	layer_render_call 0

	add dword ptr [rdx].state.layer0_x, eax
	layer_set_busy 0

	; check if any more px are left
	cmp [rdx].state.layer0_tiledone, -1
	je handle0_render_tilecomplete

	mov [rdx].state.layer0_state, STATE_FETCH_TILE
	jmp layer0_complete

handle0_render_off_screen:
	dec word ptr [rdx].state.layer0_skip	; all left of the screen: nothing to draw, but it takes as long
	layer_set_busy 0
	mov [rdx].state.layer0_state, STATE_FETCH_TILE
	jmp layer0_complete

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

	layer_read_bitmap 0
	mov [rdx].state.layer0_tiledata, ebx
	jmp handle0_fetch_bitmap_wait

handle0_fetch_bitmap_wait:
	mov [rdx].state.layer0_state, STATE_RENDER_BITMAP
	mov [rdx].state.layer0_wait, 1
	jmp layer0_complete

handle0_render_bitmap:
	cmp word ptr [rdx].state.layer0_busy, 0	; VERA's pixel renderer is still drawing the last word
	jne layer0_complete
	;mov ebx, [rdx].state.layer0_tiledata

	mov eax, [rdx].state.layer0_mapdata
	and eax, 0ffffh
	mov ebx, [rdx].state.layer0_tiledata
	mov r10d, [rdx].state.layer0_tilepos
	mov r13d, [rdx].state.layer0_width
	mov r14d, [rdx].state.layer0_mask

	layer_render_call 0

	add dword ptr [rdx].state.layer0_x, eax
	layer_set_busy 0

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
	layer_draw_pixel 1
	mov eax, [rdx].state.layer1_wait
	test eax, eax
	jnz layer1_waiting
		
	mov r11d, dword ptr [rdx].state.layer1_x
	cmp r11d, 640
	jl layer1_on_screen
	layer_past_end 1, layer1_done
layer1_on_screen:

	push r12
	push r15

	and r15d, 800h		; set r15\buffer position to be just the offset
	or r15d, r11d

	; after a line VERA carried a word into, it fetches that far left of where it draws
	movzx eax, word ptr [rdx].state.layer1_carry
	sub r11d, eax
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
	qword handle1_fetch_leftover - state1_jump_table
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

handle1_fetch_leftover:
	layer_take_leftover 1
	jmp layer1_complete

handle1_fetch_map:
	mov ebx, dword ptr [rdx].state.vram_wait	; cant render anything while waiting on the bus.
	test ebx, ebx
	jnz layer1_complete
	cmp byte ptr [rdx].state.layer1_enable, 0	; off: VERA never asks for the bus, so it waits here
	je layer1_complete

	layer_read_map 1
	mov [rdx].state.layer1_mapdata, eax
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

	layer_read_tile 1
	mov [rdx].state.layer1_tiledata, ebx
	mov [rdx].state.layer1_tiledone, r8d
	mov [rdx].state.layer1_tilepos, r10d
	mov [rdx].state.layer1_width, r13d
	mov [rdx].state.layer1_mask, r14d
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
	cmp word ptr [rdx].state.layer1_skip, 0
	jne handle1_render_off_screen
	push r11
	add_hscroll 1
	layer_column_odd 1
	mov [rdx].state.layer1_column_odd, r10d
	pop r11
	mov eax, [rdx].state.layer1_mapentry
	mov ebx, [rdx].state.layer1_tiledata
	mov r10d, [rdx].state.layer1_tilepos
	mov r13d, [rdx].state.layer1_width
	mov r14d, [rdx].state.layer1_mask
	layer_render_call 1
	add dword ptr [rdx].state.layer1_x, eax
	layer_set_busy 1

	; check if any more px are left
	cmp [rdx].state.layer1_tiledone, -1
	je handle1_render_tilecomplete

	mov [rdx].state.layer1_state, STATE_FETCH_TILE
	jmp layer1_complete

handle1_render_off_screen:
	dec word ptr [rdx].state.layer1_skip	; all left of the screen: nothing to draw, but it takes as long
	layer_set_busy 1
	mov [rdx].state.layer1_state, STATE_FETCH_TILE
	jmp layer1_complete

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

	layer_read_bitmap 1
	mov [rdx].state.layer1_tiledata, ebx
	jmp handle1_fetch_bitmap_wait

handle1_fetch_bitmap_wait:
	mov [rdx].state.layer1_state, STATE_RENDER_BITMAP
	mov [rdx].state.layer1_wait, 1
	jmp layer1_complete

handle1_render_bitmap:
	cmp word ptr [rdx].state.layer1_busy, 0	; VERA's pixel renderer is still drawing the last word
	jne layer1_complete
	;mov ebx, [rdx].state.layer1_tiledata

	mov eax, [rdx].state.layer1_mapdata
	and eax, 0ffffh
	mov ebx, [rdx].state.layer1_tiledata
	mov r10d, [rdx].state.layer1_tilepos
	mov r13d, [rdx].state.layer1_width
	mov r14d, [rdx].state.layer1_mask

	layer_render_call 1

	add dword ptr [rdx].state.layer1_x, eax
	layer_set_busy 1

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