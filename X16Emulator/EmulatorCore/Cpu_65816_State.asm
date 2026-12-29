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

; The 65816's registers, while it isn't running: Cpu65816.Registers65816 in C#. state.cpu_ptr points to it, and rbp does
; while the emulator runs. A, X, Y, the PC, N, Z and C are in registers then, and are written back when it stops. The rest
; are only kept here.
cpu_65816 struct

	register_pc				word ?
	stackpointer			word ?
	register_a				word ?		; both halves, whatever its size is
	register_x				word ?
	register_y				word ?
	register_d				word ?		; the direct page. This and the banks are in the same order in the history
	register_dbr			byte ?		; the banks are kept, and can be pushed and pulled, but every bank is the same 64K
	register_pbr			byte ?
	register_p				byte ?		; the status register. While it's running only V, M, X, D and I are right
	emulation				byte ?

	; worked out from the ones above, so not part of a saved state
	opcodes					qword ?		; the opcode table for the mode and register sizes
	direct_clock			qword ?		; the extra cycle an instruction takes if the direct page isn't at the start of a page

	check_needs				byte ?		; stop at an instruction that needs the CPU set another way. Set by the debugger

cpu_65816 ends
