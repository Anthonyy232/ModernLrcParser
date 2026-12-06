// Helpers for readme/build.cjs and releases/banner.cjs.
const fs = require('fs');
const path = require('path');
const { chromium } = require('playwright');

const font = (file, style) => `@font-face { font-family: 'Instrument Serif'; font-style: ${style}; font-weight: 400;
  src: url(data:font/woff2;base64,${fs.readFileSync(path.join(__dirname, 'fonts', file)).toString('base64')}) format('woff2'); }`;
const fonts = `<style>${font('InstrumentSerif-Regular.woff2', 'normal')}\n${font('InstrumentSerif-Italic.woff2', 'italic')}</style>`;

// The master SVG from the default-branch checkout, for inlining.
const svg = (checkout, file) => fs.readFileSync(path.join(checkout, file), 'utf8').replace(/<title>.*?<\/title>/, '');

// The layout rules: stage 28 from the card on every side it faces, every window whole, at least 40 clear round the product.
const problems = () => {
  const found = [];
  const card = document.querySelector('.card').getBoundingClientRect();
  for (const stage of document.querySelectorAll('.stage')) {
    const s = stage.getBoundingClientRect();
    const gaps = { top: s.top - card.top, right: card.right - s.right, bottom: card.bottom - s.bottom, left: s.left - card.left };
    for (const [side, gap] of Object.entries(gaps)) if (gap < 120 && Math.round(gap) !== 28) found.push(`stage ${side} margin ${gap}`);
    const wins = [...stage.querySelectorAll('.win')].map(w => w.getBoundingClientRect());
    const clear = {
      top: Math.min(...wins.map(r => r.top)) - s.top, right: s.right - Math.max(...wins.map(r => r.right)),
      bottom: s.bottom - Math.max(...wins.map(r => r.bottom)), left: Math.min(...wins.map(r => r.left)) - s.left,
    };
    for (const [side, gap] of Object.entries(clear)) if (gap < 40) found.push(`product ${side} clear space ${gap}`);
  }
  for (const pre of document.querySelectorAll('pre'))
    if (pre.scrollWidth > pre.clientWidth || pre.scrollHeight > pre.clientHeight) found.push(`clipped: ${pre.textContent.slice(0, 40)}`);
  return found;
};

// Renders each job's HTML and screenshots `selector` (or the viewport) to `out`. `check` enforces the layout rules.
async function render(jobs) {
  const browser = await chromium.launch({ args: ['--num-raster-threads=1'] });
  for (const { html, out, width, height, scale = 1, selector, check } of jobs) {
    const page = await browser.newPage({ viewport: { width, height }, deviceScaleFactor: scale });
    await page.setContent(`<!doctype html><meta charset="utf-8">${fonts}${html}`);
    await page.evaluate(async () => {
      await document.fonts.load("400 64px 'Instrument Serif'");
      await document.fonts.load("italic 400 64px 'Instrument Serif'");
      await document.fonts.ready;
    });
    if (check) {
      const found = await page.evaluate(problems);
      if (found.length) throw new Error(`${out}:\n  ${found.join('\n  ')}`);
    }
    const target = selector ? page.locator(selector) : page;
    await target.screenshot({ path: out, omitBackground: true, animations: 'disabled' });
    await page.close();
    console.log(out);
  }
  await browser.close();
}

module.exports = { svg, render };
