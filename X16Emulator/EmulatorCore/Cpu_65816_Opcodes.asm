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

; The 65816's instructions, once for each set of register sizes. See Cpu_65816.asm for how it's used, and
; Cpu_65816_Macros.asm for the instructions (c816_do_) and address modes (c816_mode_).

c816_op 000h, brk
c816_op 001h, ora, indx
c816_op 002h, cop
c816_op 003h, ora, sr
c816_op 004h, tsb, dp
c816_op 005h, ora, dp
c816_op 006h, asl, dp
c816_op 007h, ora, indl
c816_op 008h, php
c816_op 009h, ora, imma
c816_op 00Ah, asl, acc
c816_op 00Bh, phd
c816_op 00Ch, tsb, abs
c816_op 00Dh, ora, abs
c816_op 00Eh, asl, abs
c816_op 00Fh, ora, long

c816_op 010h, bpl
c816_op 011h, ora, indy
c816_op 012h, ora, ind
c816_op 013h, ora, sry
c816_op 014h, trb, dp
c816_op 015h, ora, dpx
c816_op 016h, asl, dpx
c816_op 017h, ora, indly
c816_op 018h, clc
c816_op 019h, ora, absy
c816_op 01Ah, inc, acc
c816_op 01Bh, tcs
c816_op 01Ch, trb, abs
c816_op 01Dh, ora, absx
c816_op 01Eh, asl, absx
c816_op 01Fh, ora, longx

c816_op 020h, jsr
c816_op 021h, and, indx
c816_op 022h, jsl
c816_op 023h, and, sr
c816_op 024h, bit, dp
c816_op 025h, and, dp
c816_op 026h, rol, dp
c816_op 027h, and, indl
c816_op 028h, plp
c816_op 029h, and, imma
c816_op 02Ah, rol, acc
c816_op 02Bh, pld
c816_op 02Ch, bit, abs
c816_op 02Dh, and, abs
c816_op 02Eh, rol, abs
c816_op 02Fh, and, long

c816_op 030h, bmi
c816_op 031h, and, indy
c816_op 032h, and, ind
c816_op 033h, and, sry
c816_op 034h, bit, dpx
c816_op 035h, and, dpx
c816_op 036h, rol, dpx
c816_op 037h, and, indly
c816_op 038h, sec
c816_op 039h, and, absy
c816_op 03Ah, dec, acc
c816_op 03Bh, tsc
c816_op 03Ch, bit, absx
c816_op 03Dh, and, absx
c816_op 03Eh, rol, absx
c816_op 03Fh, and, longx

c816_op 040h, rti
c816_op 041h, eor, indx
c816_op 042h, wdm
c816_op 043h, eor, sr
c816_op 044h, mvp
c816_op 045h, eor, dp
c816_op 046h, lsr, dp
c816_op 047h, eor, indl
c816_op 048h, pha
c816_op 049h, eor, imma
c816_op 04Ah, lsr, acc
c816_op 04Bh, phk
c816_op 04Ch, jmp
c816_op 04Dh, eor, abs
c816_op 04Eh, lsr, abs
c816_op 04Fh, eor, long

c816_op 050h, bvc
c816_op 051h, eor, indy
c816_op 052h, eor, ind
c816_op 053h, eor, sry
c816_op 054h, mvn
c816_op 055h, eor, dpx
c816_op 056h, lsr, dpx
c816_op 057h, eor, indly
c816_op 058h, cli
c816_op 059h, eor, absy
c816_op 05Ah, phy
c816_op 05Bh, tcd
c816_op 05Ch, jml
c816_op 05Dh, eor, absx
c816_op 05Eh, lsr, absx
c816_op 05Fh, eor, longx

c816_op 060h, rts
c816_op 061h, adc, indx
c816_op 062h, per
c816_op 063h, adc, sr
c816_op 064h, stz, dp
c816_op 065h, adc, dp
c816_op 066h, ror, dp
c816_op 067h, adc, indl
c816_op 068h, pla
c816_op 069h, adc, imma
c816_op 06Ah, ror, acc
c816_op 06Bh, rtl
c816_op 06Ch, jmp_ind
c816_op 06Dh, adc, abs
c816_op 06Eh, ror, abs
c816_op 06Fh, adc, long

c816_op 070h, bvs
c816_op 071h, adc, indy
c816_op 072h, adc, ind
c816_op 073h, adc, sry
c816_op 074h, stz, dpx
c816_op 075h, adc, dpx
c816_op 076h, ror, dpx
c816_op 077h, adc, indly
c816_op 078h, sei
c816_op 079h, adc, absy
c816_op 07Ah, ply
c816_op 07Bh, tdc
c816_op 07Ch, jmp_indx
c816_op 07Dh, adc, absx
c816_op 07Eh, ror, absx
c816_op 07Fh, adc, longx

c816_op 080h, bra
c816_op 081h, sta, indx
c816_op 082h, brl
c816_op 083h, sta, sr
c816_op 084h, sty, dp
c816_op 085h, sta, dp
c816_op 086h, stx, dp
c816_op 087h, sta, indl
c816_op 088h, dey
c816_op 089h, bit_imm, imma
c816_op 08Ah, txa
c816_op 08Bh, phb
c816_op 08Ch, sty, abs
c816_op 08Dh, sta, abs
c816_op 08Eh, stx, abs
c816_op 08Fh, sta, long

c816_op 090h, bcc
c816_op 091h, sta, indy
c816_op 092h, sta, ind
c816_op 093h, sta, sry
c816_op 094h, sty, dpx
c816_op 095h, sta, dpx
c816_op 096h, stx, dpy
c816_op 097h, sta, indly
c816_op 098h, tya
c816_op 099h, sta, absy
c816_op 09Ah, txs
c816_op 09Bh, txy
c816_op 09Ch, stz, abs
c816_op 09Dh, sta, absx
c816_op 09Eh, stz, absx
c816_op 09Fh, sta, longx

c816_op 0A0h, ldy, immx
c816_op 0A1h, lda, indx
c816_op 0A2h, ldx, immx
c816_op 0A3h, lda, sr
c816_op 0A4h, ldy, dp
c816_op 0A5h, lda, dp
c816_op 0A6h, ldx, dp
c816_op 0A7h, lda, indl
c816_op 0A8h, tay
c816_op 0A9h, lda, imma
c816_op 0AAh, tax
c816_op 0ABh, plb
c816_op 0ACh, ldy, abs
c816_op 0ADh, lda, abs
c816_op 0AEh, ldx, abs
c816_op 0AFh, lda, long

c816_op 0B0h, bcs
c816_op 0B1h, lda, indy
c816_op 0B2h, lda, ind
c816_op 0B3h, lda, sry
c816_op 0B4h, ldy, dpx
c816_op 0B5h, lda, dpx
c816_op 0B6h, ldx, dpy
c816_op 0B7h, lda, indly
c816_op 0B8h, clv
c816_op 0B9h, lda, absy
c816_op 0BAh, tsx
c816_op 0BBh, tyx
c816_op 0BCh, ldy, absx
c816_op 0BDh, lda, absx
c816_op 0BEh, ldx, absy
c816_op 0BFh, lda, longx

c816_op 0C0h, cpy, immx
c816_op 0C1h, cmp, indx
c816_op 0C2h, rep
c816_op 0C3h, cmp, sr
c816_op 0C4h, cpy, dp
c816_op 0C5h, cmp, dp
c816_op 0C6h, dec, dp
c816_op 0C7h, cmp, indl
c816_op 0C8h, iny
c816_op 0C9h, cmp, imma
c816_op 0CAh, dex
c816_op 0CBh, wai
c816_op 0CCh, cpy, abs
c816_op 0CDh, cmp, abs
c816_op 0CEh, dec, abs
c816_op 0CFh, cmp, long

c816_op 0D0h, bne
c816_op 0D1h, cmp, indy
c816_op 0D2h, cmp, ind
c816_op 0D3h, cmp, sry
c816_op 0D4h, pei
c816_op 0D5h, cmp, dpx
c816_op 0D6h, dec, dpx
c816_op 0D7h, cmp, indly
c816_op 0D8h, cld
c816_op 0D9h, cmp, absy
c816_op 0DAh, phx
c816_op 0DBh, stp
c816_op 0DCh, jml_ind
c816_op 0DDh, cmp, absx
c816_op 0DEh, dec, absx
c816_op 0DFh, cmp, longx

c816_op 0E0h, cpx, immx
c816_op 0E1h, sbc, indx
c816_op 0E2h, sep
c816_op 0E3h, sbc, sr
c816_op 0E4h, cpx, dp
c816_op 0E5h, sbc, dp
c816_op 0E6h, inc, dp
c816_op 0E7h, sbc, indl
c816_op 0E8h, inx
c816_op 0E9h, sbc, imma
c816_op 0EAh, nop
c816_op 0EBh, xba
c816_op 0ECh, cpx, abs
c816_op 0EDh, sbc, abs
c816_op 0EEh, inc, abs
c816_op 0EFh, sbc, long

c816_op 0F0h, beq
c816_op 0F1h, sbc, indy
c816_op 0F2h, sbc, ind
c816_op 0F3h, sbc, sry
c816_op 0F4h, pea
c816_op 0F5h, sbc, dpx
c816_op 0F6h, inc, dpx
c816_op 0F7h, sbc, indly
c816_op 0F8h, sed
c816_op 0F9h, sbc, absy
c816_op 0FAh, plx
c816_op 0FBh, xce
c816_op 0FCh, jsr_indx
c816_op 0FDh, sbc, absx
c816_op 0FEh, inc, absx
c816_op 0FFh, sbc, longx

; not instructions, but they change with the mode too
c816_op C816_IRQ, irq
c816_op C816_NMI, nmi
