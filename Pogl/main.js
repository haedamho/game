// 해담호를 포글에서 돌린다: Unity로 만든 게임을 띄우고 저장, 파일, 소리, 진동, 선장 패스를 포글과 이어 준다.
// 게임 쪽은 Assets/Plugins/WebGL/HaedamWeb.jslib이 window.Haedam을 부른다.
import { strings } from './strings.js'

const SKU = 'captain_pass', RATIO = 0.75   // 넓은 화면에서는 세로 비율로 가운데에 놓는다
const $ = (q, el = document) => el.querySelector(q)
const canvas = $('#game'), pogl = window.pogl
const fmt = (t, v) => String(t).replace(/\{(\w+)\}/g, (m, k) => (k in v ? String(v[k]) : m))
let unity = null

// ---------- 파일 ----------
// 서버가 압축을 풀어서 보내는 일도 있어서 첫 두 글자를 보고 푼다
async function gunzip(res) {
  const b = new Uint8Array(await res.arrayBuffer())
  return b[0] === 0x1f && b[1] === 0x8b ? new Blob([b]).stream().pipeThrough(new DecompressionStream('gzip')) : b
}
async function get(url, tries = 3) {
  for (let i = 1; ; i++) {
    try { const r = await fetch0(url); if (!r.ok) throw new Error(url + ' ' + r.status); return r }
    catch (e) { if (i >= tries) throw e; await new Promise((f) => setTimeout(f, 600 * i)) }
  }
}
const fetch0 = window.fetch.bind(window)
const files = new Map(), state = new Map(), queue = []
let running = 0
// pack.py가 모아 둔 값을 원래 차례로 되돌린다: [한 점의 바이트 수, 개수, 차이를 낸 폭]
function unshuffle(src, segs) {
  const out = new Uint8Array(src.length); let o = 0
  for (const [st, c, d] of segs) {
    const end = o + st * c
    if (!d || !c) { out.set(src.subarray(o, end), o); o = end; continue }
    for (let j = 0; j < st; j++) for (let i = 0, a = o + j * c, b = o + j; i < c; i++, b += st) out[b] = src[a + i]
    for (let i = o + st; i < end; i += d) { let carry = 0; for (let k = i; k < i + d; k++) { carry += out[k] + out[k - st]; out[k] = carry; carry >>= 8 } }
    o = end
  }
  return out
}
// 꾸러미: [머리말 길이][머리말 JSON][파일들]
async function pack(name) {
  state.set(name, 'loading')
  try {
    const r = await get(`pack/${name}.bin`)
    const b = new Uint8Array(await new Response(await gunzip(r)).arrayBuffer())
    const n = new DataView(b.buffer).getUint32(0, true), head = JSON.parse(new TextDecoder().decode(b.subarray(4, 4 + n)))
    let o = 4 + n
    // 모델 이름은 그림까지 다 들어온 다음에 보이게 뒤에서부터 넣는다
    const all = head.map(([k, len, segs]) => { const v = b.subarray(o, o + len); o += len; return [k, segs ? unshuffle(v, segs) : v] })
    for (const [k, v] of all.reverse()) files.set(k, v)
    state.set(name, 'done')
  } catch (e) { state.delete(name); throw e }
}
function next() {
  while (running < 3 && queue.length) {
    const name = queue.shift(); if (state.has(name)) continue
    running++; pack(name).catch(() => { setTimeout(() => { queue.push(name); next() }, 4000) }).finally(() => { running--; next() })
  }
}
// 바다에서만 쓰는 모델은 한 꾸러미로 온다
const SEA = ['man', 'rod', 'bob', 'isl', 'gate', 'rock0', 'rock1', 'rock2', 'rock3', 'fish02']
const FISH = Array.from({ length: 65 }, (_, i) => 'fish' + String(i).padStart(2, '0')).filter((n) => n !== 'fish02')

// Unity가 받으려는 두 파일은 줄여서 올렸다. 미리 받아 풀어서 건네준다
const early = {}
for (const [name, type] of [['haedamho.data', 'application/octet-stream'], ['haedamho.wasm', 'application/wasm']])
  early[name] = get(`unity/${name}.bin`).then(async (r) => new Response(await gunzip(r), { headers: { 'Content-Type': type } }))
window.fetch = (url, opt) => {
  const name = String(url?.url || url).split('?')[0].split('/').pop(), hit = early[name]
  if (!hit) return fetch0(url, opt)
  delete early[name]; return hit
}

// ---------- 저장 ----------
let saved = null, last = null, canSave = false
async function loadSave() { try { saved = await pogl.load(); last = saved?.save ?? null; canSave = true } catch { canSave = false } }
function save(text, set) {
  if (!canSave) return
  try { pogl.save({ version: 1, save: text ? (last = JSON.parse(text)) : last, set }).catch(() => {}) } catch (e) { console.warn('해담호: 저장하지 못했어요', e) }
}

// ---------- 소리 ----------
const loops = new Map()
function steer(name, l) {
  if (l.vol <= 0) { if (l.h) { try { pogl.audio.stop(name) } catch {} l.h = null } return }
  if (!l.h) { try { l.h = pogl.audio.play(name, { volume: l.vol, loop: true }) || null } catch { l.h = null } }
  if (l.h) { try { l.h.volume = Math.min(1, l.vol); l.h.playbackRate = l.pitch } catch {} }
}
setInterval(() => { for (const [n, l] of loops) if (l.vol > 0 && !l.h) steer(n, l) }, 700)

// ---------- 선장 패스 ----------
let price = 0, owned = false, answered = true
async function shop() {
  if (!pogl.inShell) return
  try {
    const { products, inventory } = await pogl.shop.list()
    price = products.find((p) => p.sku === SKU)?.priceCoins || 0
    owned = inventory.some((i) => i.sku === SKU && i.qty > 0)
  } catch { /* 가게를 못 열면 패스 단추를 보이지 않는다 */ }
}
const box = $('#pass'), buyB = $('.buy', box), buyT = $('span', buyB), icon = $('img', buyB), note = $('.note', box)
$('h2', box).textContent = strings.pass.title
$('.shut', box).textContent = strings.pass.close
for (const k of ['repair', 'bait', 'keep', 'quest']) { const li = document.createElement('li'); li.textContent = strings.pass[k]; $('ul', box).append(li) }
icon.onload = () => { icon.hidden = false }
function draw() {
  $('.lead', box).textContent = owned ? strings.pass.owned : strings.pass.lead
  buyB.style.display = owned ? 'none' : ''
  buyB.disabled = !price; buyT.textContent = fmt(strings.pass.buy, { n: price.toLocaleString('ko-KR') })
}
function offer() { answered = false; note.textContent = ''; if (!icon.src) icon.src = 'https://pogl.com/brand/poco.svg'; draw(); box.hidden = false }
function answer(ok) { if (answered) return; answered = true; box.hidden = true; canvas.focus({ preventScroll: true }); send('OnPass', ok ? '1' : '0') }
$('.shut', box).onclick = () => answer(false)
buyB.onclick = async () => {
  buyB.disabled = true; buyT.textContent = strings.pass.buying; note.textContent = ''
  let r = null; try { r = await pogl.shop.buy(SKU) } catch { /* 아래에서 알린다 */ }
  if (r?.ok) owned = true
  await shop()
  if (r?.ok || owned) { owned = true; answer(true); return }
  draw(); if (r && r.error && !/cancel|declin|closed/i.test(String(r.error))) note.textContent = strings.pass.fail
}

// ---------- 게임이 부르는 것 ----------
const FEEL = ['medium', 'medium', 'success', 'heavy', 'success', 'success', 'error', 'error', 'heavy']
const send = (f, v) => { if (unity) unity.SendMessage('HaedamWeb', f, v) }
let ready; const shown = new Promise((f) => { ready = f })
window.Haedam = {
  start() {
    const apple = /iP(hone|ad|od)|Macintosh/.test(navigator.userAgent)
    return JSON.stringify({ save: saved?.save ? JSON.stringify(saved.save) : '', set: typeof saved?.set === 'string' ? saved.set : '', low: !apple && pogl.performance.snapshot?.().deviceTier === 'low' })
  },
  save,
  size: (name) => files.get(name)?.length ?? -1,
  read(name) { const b = files.get(name); files.delete(name); return b },   // 게임이 따로 들고 있으므로 여기서는 비운다
  want(name) { name = SEA.includes(name) ? 'sea' : name; if (state.has(name)) return; const i = queue.indexOf(name); if (i >= 0) queue.splice(i, 1); queue.unshift(name); next() },
  sound(name, vol) { try { pogl.audio.play(name, { volume: Math.min(1, vol) }) } catch {} },
  loop(name, vol, pitch) { let l = loops.get(name); if (!l) loops.set(name, (l = { h: null })); l.vol = vol; l.pitch = pitch; steer(name, l) },
  feel(kind) { try { pogl.kit.haptic(FEEL[kind] || 'light') } catch {} },
  pass: () => (price > 0 ? 1 : 0) | (owned ? 2 : 0),
  offer,
  playable() { ready() },
}

// ---------- 시작 ----------
const script = (src) => new Promise((ok, no) => { const s = document.createElement('script'); s.src = src; s.onload = ok; s.onerror = () => no(new Error(src)); document.head.append(s) })
const frame = () => new Promise((f) => requestAnimationFrame(f))
// 고해상도 PC에서 너무 크게 그리지 않는다. 휴대폰은 포글이 정한 크기가 이보다 작아서 그대로 쓴다
const MOST = 850000
function paint(w, h) {
  const k = Math.min(1, Math.sqrt(MOST / (w * h || 1))); w = Math.round(w * k); h = Math.round(h * k)
  if (canvas.width !== w) canvas.width = w
  if (canvas.height !== h) canvas.height = h
}
function shape() {
  const w = innerWidth, h = innerHeight
  canvas.style.width = w > h * RATIO ? Math.round(h * RATIO) + 'px' : '100%'
}
let step = 'start'
async function boot() {
  addEventListener('resize', shape); shape()
  const r = canvas.getBoundingClientRect(), d = Math.min(devicePixelRatio || 1, matchMedia('(pointer:coarse)').matches ? 1.5 : 2)
  paint(r.width * d, r.height * d)
  step = 'ready'; await pogl.ready
  step = 'files'; await Promise.all([loadSave(), shop(), pack('first'), script('unity/haedamho.loader.js')])
  step = 'unity'
  unity = await window.createUnityInstance(canvas, {
    dataUrl: 'unity/haedamho.data', codeUrl: 'unity/haedamho.wasm', frameworkUrl: 'unity/haedamho.framework.js',
    streamingAssetsUrl: new URL('StreamingAssets', document.baseURI).href,   // 포글 틀 안에서는 문서 주소가 비어 있어 온전한 주소로 준다
    companyName: 'ohsangplay', productName: 'haedamho', productVersion: '1.0.0', matchWebGLToCanvasSize: false, autoSyncPersistentDataPath: false,
    showBanner: (msg, type) => console.warn('해담호: ' + type + ' ' + msg),
  }, () => {})
  step = 'surface'
  pogl.performance.registerSurface(canvas, { kind: 'webgl2', primary: true, resize: (s) => paint(s.pixelWidth, s.pixelHeight) })
  pogl.performance.onLifecycle(({ active }) => send('OnLife', active ? '1' : '0'))
  step = 'game'; await shown; await frame(); await frame(); await frame()
  pogl.performance.reportPlayable()
  queue.push('sea', 'pose', 'tank', ...FISH); next()
}
boot().catch((e) => {
  const why = String(e?.message || e); console.warn('해담호: 시작하지 못했어요', step, why)
  const b = $('#boot'); b.textContent = strings.boot.fail; const small = document.createElement('small'); small.textContent = step + ': ' + why.slice(0, 160); b.append(document.createElement('br'), small); b.hidden = false
  pogl?.performance?.reportFailure('loading', ('boot_' + step + '_' + why.replace(/[^A-Za-z0-9]+/g, '-')).slice(0, 64), { fatal: true })
})
