// dist/ をローカルHTTPサーバーで配信し、Playwright で全スライドの
// GIF/動画カード座標 + 扉の波形(wave)・下の帯の拍の点(beat)の座標とクリーン背景パッチを取得する
import http from 'node:http'
import fs from 'node:fs'
import path from 'node:path'
import { chromium } from 'playwright-chromium'

const args = process.argv.slice(2)
const sufIdx = args.indexOf('--suffix')
const suffix = sufIdx >= 0 && args[sufIdx + 1] ? args[sufIdx + 1] : ''
const root = path.resolve(process.cwd(), suffix ? `dist_${suffix}` : 'dist')
const docsDir = suffix ? path.resolve(process.cwd(), 'docs', suffix) : path.resolve(process.cwd(), 'docs')
const patchDir = path.join(docsDir, 'pptx_patches')
const notesPath = suffix ? `notes_${suffix}.json` : 'notes.json'
fs.mkdirSync(patchDir, { recursive: true })

const mime = {
  '.html': 'text/html; charset=utf-8',
  '.js': 'text/javascript; charset=utf-8',
  '.css': 'text/css; charset=utf-8',
  '.png': 'image/png',
  '.jpg': 'image/jpeg',
  '.gif': 'image/gif',
  '.mp4': 'video/mp4',
  '.ttf': 'font/ttf',
  '.svg': 'image/svg+xml',
  '.json': 'application/json',
}

const server = http.createServer((req, res) => {
  const urlPath = decodeURIComponent((req.url || '/').split('?')[0])
  const rel = urlPath === '/' ? 'index.html' : urlPath.replace(/^\/+/, '')
  const filePath = path.join(root, rel)
  if (fs.existsSync(filePath) && fs.statSync(filePath).isFile()) {
    res.writeHead(200, { 'Content-Type': mime[path.extname(filePath)] || 'application/octet-stream' })
    fs.createReadStream(filePath).pipe(res)
  } else {
    res.writeHead(404)
    res.end('not found')
  }
})

const notes = JSON.parse(fs.readFileSync(notesPath, 'utf-8'))
const total = notes.length

await new Promise((r) => server.listen(0, '127.0.0.1', r))
const port = server.address().port
const browser = await chromium.launch()
const page = await browser.newPage({ viewport: { width: 1280, height: 720 } })

const boxes = {}
const anims = {}

for (let i = 1; i <= total; i++) {
  await page.goto(`http://127.0.0.1:${port}/#/${i}`, { waitUntil: 'load' })
  await page.waitForTimeout(550)

  const info = await page.evaluate((pageNo) => {
    const out = []
    const anim = {}
    const pageEl = document.querySelector(`.slidev-page-${pageNo}`) || document
    const stage = pageEl.querySelector('.stage')
    if (!stage) return { out, anim }
    const rr = stage.getBoundingClientRect()
    if (rr.width <= 0 || rr.height <= 0) return { out, anim }
    const sx = 1280 / rr.width
    const sy = 720 / rr.height
    const accent = getComputedStyle(stage).getPropertyValue('--accent').trim() || '#e6283c'

    for (const img of pageEl.querySelectorAll('.gifcard img')) {
      const r = img.getBoundingClientRect()
      if (r.width <= 0 || r.height <= 0) continue
      const src = img.getAttribute('src') || ''
      const m = src.match(/\/([^/?]+)\.(png|gif)/)
      if (m) {
        out.push({
          kind: 'gif',
          file: `${m[1]}.gif`,
          x: (r.left - rr.left) * sx,
          y: (r.top - rr.top) * sy,
          w: r.width * sx,
          h: r.height * sy,
        })
      }
    }
    for (const vid of pageEl.querySelectorAll('.game-v video')) {
      const r = vid.getBoundingClientRect()
      if (r.width <= 0 || r.height <= 0) continue
      out.push({
        kind: 'video',
        file: 'gameplay.mp4',
        x: (r.left - rr.left) * sx,
        y: (r.top - rr.top) * sy,
        w: r.width * sx,
        h: r.height * sy,
      })
    }

    // 扉の波形（section-wave）
    const wave = pageEl.querySelector('.sec .wave')
    if (wave) {
      const r = wave.getBoundingClientRect()
      if (r.width > 0 && r.height > 0) {
        // 24本バーの実際の幅は 282px、少し余裕を持たせて切り抜く
        const pad = 4
        const x = Math.max(0, Math.floor((r.left - rr.left) * sx - pad))
        const y = Math.max(0, Math.floor((r.top - rr.top) * sy - pad))
        const w = 282 + pad * 2
        const h = Math.ceil(r.height * sy + pad * 2)
        anim.wave = { x, y, w, h, pad, accent }
      }
    }

    // 下の帯の拍の点（beat-dot）
    const beat = pageEl.querySelector('.foot .beat')
    if (beat) {
      const r = beat.getBoundingClientRect()
      if (r.width > 0 && r.height > 0) {
        const cx = (r.left + r.width / 2 - rr.left) * sx
        const cy = (r.top + r.height / 2 - rr.top) * sy
        const size = 32
        const x = Math.max(0, Math.round(cx - size / 2))
        const y = Math.max(0, Math.round(cy - size / 2))
        anim.beat = { x, y, w: size, h: size, cx: cx - x, cy: cy - y, accent }
      }
    }
    return { out, anim }
  }, i)

  if (info.out.length) boxes[String(i)] = info.out

  // wave / beat を一時的に隠してクリーンな背景パッチを撮る
  if (info.anim.wave || info.anim.beat) {
    await page.evaluate((pageNo) => {
      const pageEl = document.querySelector(`.slidev-page-${pageNo}`) || document
      for (const el of pageEl.querySelectorAll('.sec .wave, .foot .beat')) {
        el.style.visibility = 'hidden'
      }
    }, i)
    await page.waitForTimeout(40)
    if (info.anim.wave) {
      const b = info.anim.wave
      await page.screenshot({
        path: path.join(patchDir, `${i}_wave.png`),
        clip: { x: b.x, y: b.y, width: b.w, height: b.h },
      })
    }
    if (info.anim.beat) {
      const b = info.anim.beat
      await page.screenshot({
        path: path.join(patchDir, `${i}_beat.png`),
        clip: { x: b.x, y: b.y, width: b.w, height: b.h },
      })
    }
    anims[String(i)] = info.anim
  }
}

await browser.close()
server.close()
fs.writeFileSync(path.join(docsDir, 'media_boxes.json'), JSON.stringify(boxes, null, 2), 'utf-8')
fs.writeFileSync(path.join(docsDir, 'anim_boxes.json'), JSON.stringify(anims, null, 2), 'utf-8')
console.log('measured media slides:', Object.keys(boxes).join(', '))
console.log('measured anim slides:', Object.keys(anims).length, '(waves:', Object.values(anims).filter(a => a.wave).length, ')')
