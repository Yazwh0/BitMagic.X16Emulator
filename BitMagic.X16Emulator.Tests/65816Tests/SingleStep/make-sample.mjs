// Makes sample.json.gz from the 65816 suite, https://github.com/SingleStepTests/65816
//
//     node make-sample.mjs <the suite's v1 folder>
//
// It has the first 40 tests an X16 can run for each opcode in each mode, as SingleStepRunner.CanRun, without what's on the
// bus in each cycle. The block moves only have a few, and shorter ones, as each can be hundreds of bytes.
import fs from 'node:fs'
import path from 'node:path'
import zlib from 'node:zlib'

const suite = process.argv[2]
const count = 40

const canRun = test => {
    if (test.initial.pc > 0xfffc)
        return false

    const used = new Map()
    for (const [address] of [...test.initial.ram, ...test.final.ram, ...test.cycles]) {
        if (address === null)
            continue
        const folded = address & 0xffff
        if (folded < 2 || (folded >= 0x9f00 && folded < 0xa000))
            return false
        if (used.has(folded) && used.get(folded) !== address)
            return false
        used.set(folded, address)
    }

    const written = new Set()
    for (const [address, , bus] of test.cycles) {
        if (bus[3] === 'w')
            written.add(address)
        else if (written.has(address) && (address & 0xffff) >= 0xc000)
            return false
    }
    return true
}

const lines = []
for (let opcode = 0; opcode < 256; opcode++) {
    for (const mode of ['e', 'n']) {
        const tests = JSON.parse(fs.readFileSync(path.join(suite, `${opcode.toString(16).padStart(2, '0')}.${mode}.json`)))
        const isMove = opcode === 0x44 || opcode === 0x54
        const chosen = tests.filter(i => canRun(i) && (!isMove || i.cycles.length < 7 * 100)).slice(0, count)
        console.log(opcode.toString(16), mode, chosen.length)
        lines.push(...chosen.map(i => JSON.stringify({ ...i, cycles: i.cycles.filter(j => j[0] !== null).length })))
    }
}

fs.writeFileSync(path.join(import.meta.dirname, 'sample.json.gz'), zlib.gzipSync(`[\n${lines.join(',\n')}\n]\n`, { level: 9 }))
