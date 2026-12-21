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

BREAKPOINT			equ 000001b
BREAKPOINT_VRAM		equ 000010b
BREAKPOINT_STACK    equ 000100b
BREAKPOINT_VSYNC    equ 001000b
BREAKPOINT_BEAM     equ 010000b

BEAM_BREAKPOINT_COUNT   equ 32
BEAM_BREAKPOINT_END     equ 0ffffffffh  ; unused table entry

state struct 

	; functions
	get_ticks				qword ?
	sleep					qword ?
	step_ym					qword ?
	write_registers_ym		qword ?

	ym_timer0				dword ?
	ym_timer1				dword ?
	ym_busy_timer			dword ?
	ym_interrupt			dword ?
	ym_address				dword ?
	ym_data					dword ?
	ym_left					dword ?
	ym_right				dword ?

	wrapper_initialised		dword ?
	wrapper_spacer			dword ?

	; C part ends

	wrapper_flags			qword ?
	
	uart					qword ?
	clock_uart				qword ?

	; arrays
	memory_ptr				qword ?
	rom_ptr					qword ?
	rambank_ptr				qword ?
	display_ptr				qword ?
	display_buffer_ptr		qword ?
	history_ptr				qword ?
	i2c_buffer_ptr			qword ?
	smc_keyboard_ptr		qword ?
	smc_mouse_ptr			qword ?
	spi_history_ptr			qword ?
	spi_inbound_buffer_ptr	qword ?
	spi_outbound_buffer_ptr	qword ?
	sdcard_ptr				qword ?
	vera_flash_ptr			qword ?	; VERA's 2MB SPI flash, see VeraFlash.asm
	breakpoint_ptr			qword ?
	stackinfo_ptr			qword ?
	stackbreakpoint_ptr		qword ?
	rtc_nvram_ptr			qword ?
	pcm_ptr					qword ?
	audiooutput_ptr			qword ?
	debug_sprites_colours_ptr qword ?
	beam_breakpoint_ptr		qword ?

	current_bank_address	qword ?

	; Vera
	vram_ptr				qword ?
	vrambreakpoint_ptr		qword ?
	palette_ptr				qword ? 
	sprite_ptr				qword ?
	psg_ptr					qword ?

	data0_address			qword ?
	data1_address			qword ?
	data0_step				qword ?
	data1_step				qword ?
	data_mask				qword ?

	clock_previous			qword ?
	clock					qword ?
	clock_pause				qword ?
	clock_audionext			qword ?
	clock_ymnext			qword ?
	last_cpulineclock		qword ?
	vera_clock				qword ?
	smc_nmi_release			qword ?	; clock the smc lets go of nmi at, 0 when it isn't holding it
	cpu_posy				qword ?

	history_pos				qword ?
	debug_pos				qword ?

	layer0_fetchmap			qword ? 
	layer0_fetchtile		qword ? 
	layer0_renderer			qword ? ; renderer

	layer1_fetchmap			qword ?
	layer1_fetchtile		qword ?
	layer1_renderer			qword ?

	sprite_jmp				qword ?

	layer0_cur_tileaddress	qword ?
	layer0_cur_tiledata		qword ?
	layer1_cur_tileaddress	qword ?
	layer1_cur_tiledata		qword ?

	spi_command				qword ?
	spi_csd_register0		qword ?
	spi_csd_register1		qword ?

	joypad_live				qword ?
	joypad					qword ?
	joypad_newmask			qword ?

	base_ticks				qword ?
	spi_nextcpuread			qword ?

	beam_breakpoint_next    qword ?
	render_ahead			qword ?	; non zero to only render the display this many cpu ticks ahead, see X16Emulator.RenderAhead

	; ---------- dword start

	ignore_breakpoint		dword ?
	beam_breakpoint_index	dword ?

	exit_code				dword ?

	breakpoint_offset		dword ?

	dc_hscale				dword ?
	dc_vscale				dword ?

	brk_causes_stop			dword ?	
	control					dword ?
	frame_control			dword ?
	stepping				dword ?
	frame_sprite_collision	dword ?

	i2c_position			dword ?
	;i2c_scancode_position	dword ?
	i2c_previous			dword ?
	i2c_readwrite			dword ?
	i2c_transmit			dword ?
	i2c_mode				dword ?
	i2c_address				dword ?
	i2c_datatotransmit		dword ?

	smc_offset				dword ?
	smc_keyboard_readposition   dword ?
	smc_keyboard_writeposition	dword ?
	smc_keyboard_readnodata	dword ?
	smc_data				dword ?
	smc_datacount			dword ?
	smc_led					dword ?
	smc_mouse_readposition  dword ?
	smc_mouse_writeposition	dword ?

	rtc_offset				dword ?		; register pointer
	rtc_data				dword ?
	rtc_datacount			dword ?		; bytes received in this write, the first is the register pointer

	; RTC time. Not stepped, the time is worked out when it's read from the CPU clock: rtc_seconds +
	; (clock - rtc_base_clock) / 8000000 while running.
	rtc_base_clock			qword ?		; cpu clock when rtc_seconds was set
	rtc_seconds				dword ?		; seconds since 2000-01-01 00:00:00 at rtc_base_clock, or the time it stopped at
	rtc_running				dword ?		; ST
	rtc_h24					dword ?		; 1 for 24 hour mode
	rtc_vbaten				dword ?
	rtc_wkday_offset		dword ?		; the weekday is its own counter: (days + offset) % 7 + 1

	spi_position			dword ?
	spi_chipselect			dword ?
	spi_autotx				dword ?
	spi_receivecount		dword ?
	spi_sendcount			dword ?
	spi_sendlength			dword ?
	spi_idle				dword ?
	spi_commandnext			dword ?
	spi_initialised			dword ?
	spi_previousvalue		dword ?
	spi_previouscommand		dword ?
	spi_writeblock			dword ?
	spi_sdcardsize			dword ?
	spi_sectorread			dword ?
	; VERA's SPI flash. JP1 closed sends the SPI chip select to it rather than the SD card
	vera_flash_jp1			dword ?
	vera_flash_command		dword ?
	vera_flash_count		dword ?	; bytes since the chip was selected, the command included
	vera_flash_address		dword ?
	vera_flash_wel			dword ?	; write enable latch
	vera_flash_written		dword ?	; set when an erase or a program changes it
	;spi_replyready			dword ?

	joypad_count			dword ?
	joypad_previous			dword ?

	stack_breakpoint_hit	dword ?
	breakpoint_source		dword ?

	video_output			dword ?

	initial_startup			dword ?

	audio_write				dword ?
	audio_cpu_partial		dword ?

	pcm_bufferread			dword ?
	pcm_bufferwrite			dword ?
	pcm_buffercount			dword ?
	pcm_samplerate			dword ?
	pcm_mode				dword ?
	pcm_count				dword ?
	pcm_volume				dword ?

	pcm_value_l				dword ?
	pcm_value_r				dword ?

	psg_noise_signal		dword ?
	psg_noise				dword ?

	ym_cpu_partial			dword ?

	;via_interrupt			dword ?

	ram_bank				dword ?
	rom_bank				dword ?

	memory_read				dword ?
	memory_readptr			dword ?
	memory_write			dword ?

	; VERA FX
	fx_addr_mode			dword ?

	fx_cache				dword ?
	fx_cache_fill			dword ?
	fx_cache_write			dword ?
	fx_cache_index			dword ?
	fx_4bit_mode			dword ?
	fx_transparancy			dword ?
	fx_one_byte_cycling		dword ?
	fx_2byte_cache_incr		dword ?
	fx_cache_fill_shift		dword ?
	fx_multiplier_enable	dword ?
	fx_accumulator			dword ?
	fx_accumulate_direction	dword ?
	fx_x_increment			dword ?
	fx_x_position			dword ?
	fx_y_increment			dword ?
	fx_y_position			dword ?
	fx_x_mult_32			dword ?
	fx_y_mult_32			dword ?
	;fx_spacer				dword ?

	; 4 bit mode nibble addressing
	data0_nibble			dword ?		; nibble address, 0 is the high nibble (left pixel)
	data1_nibble			dword ?
	data0_nibble_incr		dword ?		; ADDRx_H's nibble increment, 1 forward, -1 back (DECR), 0 off
	data1_nibble_incr		dword ?
	data0_nibble_step		dword ?		; nibble_incr when it applies (4 bit mode and increment 0), otherwise 0
	data1_nibble_step		dword ?
	fx_fixed			dword ?		; config: 1 to behave like the official emulator where VERA FX differs from the hardware

	; more VERA FX, following addr_data.v. Positions are 16.16 (11 bit integer, the hardware's 11.9), increments are
	; sign extended to 16.16 with x32 applied.
	fx_x_incr_raw			dword ?		; FX_X_INCR_L/H as written, bit 15 is x32
	fx_y_incr_raw			dword ?		; FX_Y_INCR_L/H as written, bit 15 is x32
	fx_tile_base			dword ?		; affine tile data address
	fx_map_base				dword ?		; affine map address
	fx_map_shift			dword ?		; affine map size in tiles as a power of 2: 1, 3, 5 or 7
	fx_affine_clip			dword ?
	fx_2bit_polygon			dword ?
	fx_2bit_poke			dword ?		; ADDR1_L written in 2-bit polygon mode, the next DATA1 write pokes 2 bits
	fx_16bit_hop			dword ?
	fx_hop_start			dword ?		; ADDR1_L's low 2 bits when it was written with 16-bit hop on
	fx_hop_active			dword ?		; 16-bit hop is on and ADDR1's increment is 4 or 320
	fx_write_special		dword ?		; one-byte cycling, transparent writes or 4-bit mode, plain writes take the slow path

	vram_data				dword ?
	history_log_mask		dword ?

	; End FX

	interrupt_mask			dword ?
	interrupt_hit			dword ?

	debug_sprites			dword ?
	emable_wifi				dword ?

	register_pc				word ?
	stackpointer			word ?

	register_a				byte ?
	register_x				byte ?
	register_y				byte ?

	flags_decimal			byte ?
	flags_break				byte ?
	flags_overflow			byte ?
	flags_negative			byte ?
	flags_carry				byte ?
	flags_zero				byte ?
	flags_interruptDisable	byte ?

	smc_nmi_request			byte ?	; set from outside the core to have the smc pulse nmi, eg the window's nmi button
	;interrupt				byte ?	; used for flags
	nmi						byte ?
	nmi_previous			byte ?

	; Vera
	addrsel					byte ?
	dcsel					byte ?
	dc_border				byte ?

	dc_hstart				word ?
	dc_hstop				word ?
	dc_vstart				word ?
	dc_vstop				word ?

	sprite_enable			byte ?
	layer0_enable			byte ?
	layer1_enable			byte ?

	display_carry			byte ?

	layer0_mapAddress		dword ?
	layer0_tileAddress		dword ?
	layer0_t256c			dword ?
	layer0_hscroll			word ?
	layer0_vscroll			word ?
	layer0_mapHeight		byte ?
	layer0_mapWidth			byte ?
	layer0_bitmapMode		byte ?
	layer0_colourDepth		byte ?
	layer0_tileHeight		byte ?
	layer0_tileWidth		byte ?

	cpu_waiting				byte ?
	headless				byte ?

	layer1_mapAddress		dword ?
	layer1_tileAddress		dword ?
	layer1_t256c			dword ?
	layer1_hscroll			word ?
	layer1_vscroll			word ?
	layer1_mapHeight		byte ?
	layer1_mapWidth			byte ?
	layer1_bitmapMode		byte ?
	layer1_colourDepth		byte ?
	layer1_tileHeight		byte ?
	layer1_tileWidth		byte ?

	interrupt_linenum		word ?
	;interrupt_aflow			byte ?
	;interrupt_spcol			byte ?
	;interrupt_line			byte ?
	;interrupt_vsync			byte ?

	;interrupt_line_hit		byte ? ; todo: remove hit parameters
	;interrupt_vsync_hit		byte ?
	;interrupt_spcol_hit		byte ?

	spacer_a				byte ?
	spacer_b				byte ?
	spacer_c				byte ?
	drawing					byte ?

	; Rendering
	beam_position		dword ?
	frame_count				dword ?
	frame_count_breakpoint	dword ?
	buffer_render_position	dword ?
	buffer_output_position	dword ?
	scale_x					dword ?
	scale_y					dword ?
	layer0_x				dword ?
	layer1_x				dword ?
	layer0_state			dword ?
	layer1_state			dword ?
	layer0_tiledata			dword ?
	layer1_tiledata			dword ?
	layer0_mapdata			dword ?
	layer1_mapdata			dword ?
	layer0_tilepos			dword ?
	layer1_tilepos			dword ?
	layer0_width			dword ?
	layer1_width			dword ?
	layer0_mask				dword ?
	layer1_mask				dword ?
	layer0_tilecount		dword ?
	layer1_tilecount		dword ?
	layer0_wait				dword ?
	layer1_wait				dword ?
	layer0_tiledone			dword ?
	layer1_tiledone			dword ?

	beam_x				word ?
	beam_y				word ?

	display_dirty			byte ?
	render_ready			byte ?
	
	layer0_busy			word ?		; pixels of the word being drawn still to come, VERA draws one a clock

	; Sprites
	sprite_wait				dword ?
	sprite_position			dword ?
	vram_wait				dword ?
	sprite_width			dword ?
	sprite_render_mode		dword ?
	sprite_x				dword ?
	sprite_y				dword ?
	sprite_depth			dword ?
	sprite_collision_mask	dword ?

	; VERA draws a sprite's fetched word a pixel a clock: the word's pixels still to draw, one a dot
	sprite_pending_pixels	qword ?		; the colours in drawing order, palette offset applied, 0 transparent
	sprite_pending_x		dword ?		; the screen x of the word's first pixel (signed)
	sprite_pending_index	dword ?		; the next pixel to draw
	sprite_pending_count	dword ?		; pixels still to draw
	sprite_pending_depth	dword ?
	sprite_pending_mask		dword ?		; collision mask
	sprite_pending_id		dword ?		; the sprite's number + 1, for the debug view
	sprite_half				dword ?		; the half of the line buffer the sprites draw into, 0 or 800h: swapped on
										; dot 796, ahead of r15, as VERA's sprite renderer draws on the clock it
										; swaps line buffers (renderstep_sprite_swap)
	sprite_read_x			dword ?		; on the swap dot, where VERA reads the pixel underneath: the composer's
										; index, as it reads a clock ahead and the RAMs swap over. -1 otherwise
	sprite_swap_read_x		dword ?		; the composer's index at the end of the line (scaled x, held at 640)

	; what VERA's layer renderers take once, when they start a line (layer_renderer.v): the fine horizontal scroll
	; (lb_wridx_start) and a bitmap's address (bitmap_line_addr). The rest they read as they go
	layer0_line_fine		word ?
	layer1_line_fine		word ?
	layer0_line_bitmap		dword ?
	layer1_line_bitmap		dword ?

	; a sprite's attributes as VERA takes them when its finder reaches it (sprite_renderer.v, save_hi/save_lo)
	sprite_address			dword ?
	sprite_palette_offset	dword ?

	; the map entry a layer's tile fetch chose from the map word, and whether its tile column was odd when the word was
	; drawn (then the next fetch is a new map word), as VERA picks both by the scrolled tile count (layer_renderer.v)
	layer0_mapentry			dword ?
	layer1_mapentry			dword ?
	layer0_column_odd		dword ?
	layer1_column_odd		dword ?

	; the word each layer's pixel renderer is drawing, as VERA holds it (render_data_r, render_mapdata_r), where its
	; first drawn pixel went in the line buffer and which pixel of the word that was, so a change of mode can redraw it
	layer0_word_data		dword ?
	layer1_word_data		dword ?
	layer0_word_map			dword ?
	layer1_word_map			dword ?
	layer0_word_buf			dword ?
	layer1_word_buf			dword ?
	layer0_word_first		dword ?
	layer1_word_first		dword ?

	; the 32-bit word VERA's tile fetch reads (tile_data_r), passed back by the fetch in fetch_word, the tile line it
	; was for and the mode it was fetched in, so a word drawn in another mode can be picked from it as VERA does
	fetch_word				dword ?
	layer0_tile_word		dword ?
	layer1_tile_word		dword ?
	layer0_tile_line		dword ?
	layer1_tile_line		dword ?
	layer0_fetch_key		dword ?
	layer1_fetch_key		dword ?

	; the word before, as layer_word_store kept it: VERA is still on its last pixel as the emulator starts the next
	layer0_prev_data		dword ?
	layer1_prev_data		dword ?
	layer0_prev_map			dword ?
	layer1_prev_map			dword ?
	layer0_prev_buf			dword ?
	layer1_prev_buf			dword ?
	layer0_prev_first		dword ?
	layer1_prev_first		dword ?

	; VERA's tile and word counters for each layer's fetches (htile_cnt_r, word_cnt_r), apart from where it draws, and
	; whether the next word is the line's first
	layer0_htile			dword ?
	layer1_htile			dword ?
	layer0_wordcnt			dword ?
	layer1_wordcnt			dword ?
	layer0_first			dword ?
	layer1_first			dword ?

	; set for the dot a layer's busy count reaches 0: VERA's pixel renderer is still on the word's last pixel
	layer0_ended			dword ?
	layer1_ended			dword ?

	; each layer's counters before the last word's step, to step again if the mode changes before VERA gets there
	layer0_step_htile		dword ?
	layer1_step_htile		dword ?
	layer0_step_wordcnt		dword ?
	layer1_step_wordcnt		dword ?

	; whether a layer started its word on the dot the word before ended, rather than after waiting for it
	layer0_joined			dword ?
	layer1_joined			dword ?

	; where in its first tile a layer's own first word on screen is: the fine scroll less a word carried in
	layer0_first_off		dword ?
	layer1_first_off		dword ?

	; set on the last visible line: no line start follows it, so the layers aren't cut off at the line end but carry on
	; drawing into the next buffer until they finish their line (composer.v, line_render_start)
	layers_run_on			dword ?
	; VERA swaps its line buffers every line, blank ones too, and a frame is 525 lines: so the buffer a layer runs on
	; into after line 479 is the other one each frame
	run_on_buffer			dword ?
	; set for a line VERA doesn't start drawing (composer.v: only active lines under 480 do): the layers carry on
	line_no_start			dword ?

	; a per-dot trace of the renderers on one line, for checking VERA's timing (X16E --trace-line): trace_dot
	trace_ptr				qword ?		; 800 records of TRACE_RECORD bytes, or 0 for no trace
	trace_line				dword ?		; the line traced, the last time it's drawn



	fx_addr1_pending		word ?		; a DCSEL 4 position was written outside polygon and affine mode: ADDR1 is
										; worked out when FX_CTRL next selects one of them, as VERA does
	layer0_tile_hshift		word ?
	layer0_tile_vshift		word ?
	layer0_map_hshift		word ?
	layer0_map_vshift		word ?
	
	; Layer 1
	layer1_busy			word ?		; as layer0_busy
	layer0_carry			word ?		; how far right of where it fetches the layer draws this line: a word after a line it ran out
	layer1_carry			word ?		; of time on, as VERA draws that line's leftover word first (layer_line_carry)
	layer1_tile_hshift		word ?
	layer1_tile_vshift		word ?
	layer1_map_hshift		word ?
	layer1_map_vshift		word ?
	
	; VIA 1
	via_t1counter_latch		word ?
	via_t1counter_value		word ?
	via_t2counter_latch		word ?
	via_t2counter_value		word ?

	via_register_a_outvalue	byte ?
	via_register_a_invalue	byte ?
	via_register_a_direction byte ?
	; we just use whats in memory now
	;via_interrupt_timer1	byte ?
	;via_interrupt_timer2	byte ?
	;via_interrupt_cb1		byte ?
	;via_interrupt_cb2		byte ?
	;via_interrupt_shiftregister	byte ?
	;via_interrupt_ca1		byte ?
	;via_interrupt_ca2		byte ?

	via_timer1_continuous	byte ?
	via_timer1_pb7			byte ?
	via_timer1_running		byte ?

	via_timer2_pulsecount	byte ?
	via_timer2_running		byte ?

	smc_mouse_id			byte ?	; ps/2 mouse id: 0 plain, 3 wheel, 4 wheel and buttons 4 and 5. Sets the packet size.

	; host hook called at the end of every frame, 0 for none. Last, so older snapshots still load (SavedStateFile)
	frame_done				qword ?

	; I2c
	;i2c_address				word ?  ; 7 bit address of destination
	;i2c_state				byte ?  ; enum of where we are in the message
	;i2c_sending				byte ?	
	;i2c_data				byte ?	; data that is being transmitted
	;i2c_pos					byte ?  ; position in that data
	;i2c_laststate			byte ?  ; clock and data on the previous obs


state ends
