// After `ng build`: turns the prerendered /maintenance page of every language into a page of its own
// for the web server (deploy/Caddyfile), which answers visitors with it while maintenance mode is on.
// The app's scripts are taken out (the page must not start the site, whose address it is served on);
// the styles, logo and texts stay, and /maintenance-page.js applies texts changed in the panel and
// reloads the page once the site is open again.
import { existsSync, readdirSync, readFileSync, writeFileSync } from 'node:fs'
import { join } from 'node:path'

const OUT = 'dist/frontend/browser'
const dirs = ['', ...readdirSync(OUT)].filter(d =>
  existsSync(join(OUT, d, 'maintenance', 'index.html'))
)
if (dirs.length === 0) {
  console.error('maintenance-page: no prerendered maintenance page found.')
  process.exit(1)
}
for (const dir of dirs) {
  const file = join(OUT, dir, 'maintenance', 'index.html')
  const html = readFileSync(file, 'utf8')
    .replace(/<script\b[\s\S]*?<\/script>/gi, '')
    .replace(/<link\b[^>]*rel="modulepreload"[^>]*>/gi, '')
    .replace(
      '</head>',
      '<meta name="robots" content="noindex"><script src="/maintenance-page.js" defer></script></head>'
    )
  writeFileSync(file, html)
  console.log(`maintenance-page: ${file}`)
}
