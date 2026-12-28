// 웹용 모델의 면 줄이기. 점은 원래 것 중에서 고르기만 해서 색, 무늬, 재질 값은 그대로다
import fs from 'fs'
import { MeshoptSimplifier as S } from 'meshoptimizer'
await S.ready
const HM = '/home/claude/assets/Resources/HM/', OUT = '/home/claude/pogl/simp/out/'; fs.mkdirSync(OUT, { recursive: true })
const plan = JSON.parse(process.argv[2])   // { 모델: [남길 비율, 허용 오차, 점 모두 두기, 그대로 둘 조각 번호들] }
for (const [name, [ratio, err, all, whole]] of Object.entries(plan)) {
  const b = fs.readFileSync(HM + name + '.bytes'), two = b[3] === 50, out = [b.subarray(0, 8)]; let o = 8, T = 0, U = 0
  const ST = [6, 3, 8, 4, ...(two ? [4] : [2])]
  for (let k = 0, parts = b.readInt32LE(4); k < parts; k++) {
    const h0 = o, tl = b[o], h = 2 + tl; const nv = b.readInt32LE(o + h), ni = b.readInt32LE(o + h + 4); o += h + 8 + 24
    const at = []; for (const s of ST) { at.push(b.subarray(o, o + s * nv)); o += s * nv }
    const w = nv > 65535 ? 4 : 2, idx = new Uint32Array(ni); for (let i = 0; i < ni; i++) idx[i] = w === 4 ? b.readUInt32LE(o + i * 4) : b.readUInt16LE(o + i * 2); o += ni * w
    const lo = [0, 1, 2].map((i) => b.readFloatLE(h0 + h + 8 + i * 4)), sz = [0, 1, 2].map((i) => b.readFloatLE(h0 + h + 20 + i * 4))
    const pos = new Float32Array(nv * 3), att = new Float32Array(nv * 8)
    for (let i = 0; i < nv; i++) {
      for (let j = 0; j < 3; j++) { pos[i * 3 + j] = lo[j] + at[0].readUInt16LE(i * 6 + j * 2) / 65535 * sz[j]; att[i * 8 + j] = at[1].readInt8(i * 3 + j) / 127 }
      for (let j = 0; j < 2; j++) att[i * 8 + 3 + j] = tl ? at[2].readFloatLE(i * 8 + j * 4) : 0
      for (let j = 0; j < 3; j++) att[i * 8 + 5 + j] = at[3][i * 4 + j] / 255
    }
    const [r] = whole?.includes(k) ? [idx] : S.simplifyWithAttributes(idx, pos, 3, att, 8, [.35, .35, .35, .6, .6, .5, .5, .5], null, Math.floor(ni / 3 * ratio) * 3, err, ['ErrorAbsolute'])
    const map = new Int32Array(nv).fill(-1); let m = 0; const keep = []
    if (all) for (let i = 0; i < nv; i++) { map[i] = m++; keep.push(i) }   // 자세 파일과 점 차례가 맞아야 하는 사람은 점을 모두 둔다
    for (const i of r) if (map[i] < 0) { map[i] = m++; keep.push(i) }
    const head = Buffer.from(b.subarray(h0, h0 + h + 32)); head.writeInt32LE(m, h); head.writeInt32LE(r.length, h + 4); out.push(head)
    ST.forEach((s, q) => { const a = Buffer.alloc(s * m); keep.forEach((i, j) => at[q].copy(a, j * s, i * s, i * s + s)); out.push(a) })
    const w2 = m > 65535 ? 4 : 2, ib = Buffer.alloc(r.length * w2); r.forEach((i, j) => w2 === 4 ? ib.writeUInt32LE(map[i], j * 4) : ib.writeUInt16LE(map[i], j * 2)); out.push(ib)
    T += ni / 3; U += r.length / 3
  }
  if (o !== b.length) throw new Error(name + ' 읽기 어긋남 ' + o + ' ' + b.length)
  fs.writeFileSync(OUT + name + '.bytes', Buffer.concat(out)); console.log(name, T, '->', U)
}
