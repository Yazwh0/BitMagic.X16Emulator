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

; The 65C02's registers, while it isn't running: Emulator.Cpu65c02State in C#. state.cpu_ptr points to it, and rbp does
; while the emulator runs. A, X, Y, the PC, N, Z and C are in registers then, and are written back when it stops. The rest
; are only kept here.
cpu_65c02 struct

	register_pc				word ?
	stackpointer			word ?		; $1xx, only the low byte changes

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

cpu_65c02 ends
