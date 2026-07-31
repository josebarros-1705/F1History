import { chromium } from 'playwright'

const shots = [
  { name: 'list-desktop', url: 'http://localhost:5173/', width: 1440, height: 900 },
  { name: 'list-mobile', url: 'http://localhost:5173/', width: 390, height: 844 },
  { name: 'detail-desktop', url: 'http://localhost:5173/drivers/max_verstappen', width: 1440, height: 900 },
  { name: 'detail-mobile', url: 'http://localhost:5173/drivers/max_verstappen', width: 390, height: 844 },
  { name: 'notfound-desktop', url: 'http://localhost:5173/drivers/does_not_exist', width: 1440, height: 900 },
]

const browser = await chromium.launch()
for (const shot of shots) {
  const page = await browser.newPage({ viewport: { width: shot.width, height: shot.height } })
  await page.goto(shot.url, { waitUntil: 'networkidle' })
  await page.waitForTimeout(300)
  await page.screenshot({ path: `screenshots/${shot.name}.png`, fullPage: shot.height === 900 })
  await page.close()
  console.log(`captured ${shot.name}`)
}
await browser.close()
