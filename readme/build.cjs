// node readme/build.cjs <checkout> : README hero and feature panels (light and dark) into <checkout>/.github/readme/,
// the package icon into <checkout>/assets/icon.png, and the social preview into social-preview.png beside this folder. Code and output come from inputs/ (written by capture/),
// headlines and copy from <checkout>/site/index.html.
const fs = require('fs');
const path = require('path');
const { svg, render } = require('../shared.cjs');

const checkout = process.argv[2];
const input = name => fs.readFileSync(path.join(__dirname, 'inputs', name), 'utf8').replace(/\n$/, '');
const site = fs.readFileSync(path.join(checkout, 'site/index.html'), 'utf8');
const logo = svg(checkout, 'assets/logo.svg');

const esc = s => s.replace(/&/g, '&amp;').replace(/</g, '&lt;');
const span = (cls, s) => `<span class="${cls}">${esc(s)}</span>`;

// Just enough C#: strings, keywords, and type names that aren't member accesses.
const keywords = new Set(['var', 'foreach', 'in', 'if', 'is', 'string', 'new']);
const cs = code => code.replace(/("""[\s\S]*?"""|\$?"(?:[^"\\\n]|\\.)*")|(\.?)\b([A-Za-z_]\w*)|([^"$A-Za-z_.]+|.)/g, (m, str, dot, word, other) =>
  str ? span('s', str)
    : word ? esc(dot) + (keywords.has(word) ? span('k', word) : !dot && /^[A-Z]/.test(word) ? span('t', word) : esc(word))
    : esc(other));
const lrc = text => text.split('\n').map(line => {
  const [, stamps, voice = '', rest] = line.match(/^((?:\[[^\]]*\])*)([MFD]:)?(.*)$/);
  return span('tag', stamps) + (voice && span('k', voice)) + rest.split(/(<[^>]*>)/).map((s, i) => i % 2 ? span('tag', s) : esc(s)).join('');
}).join('\n');
const marked = (text, mark) => mark ? text.split(mark).map((s, i) => i % 2 ? `<mark>${esc(s)}</mark>` : esc(s)).join('') : esc(text);

// Headline and first paragraph of each feature section, and the hero, so the panels say what the site says.
const features = Object.fromEntries([...site.matchAll(/<p class="num">(\d+)<\/p>\s*<h2>([\s\S]*?)<\/h2>\s*<p>([\s\S]*?)<\/p>/g)]
  .map(([, num, title, text]) => [num, { title, text }]));
const [, heroTitle] = site.match(/<h1>([\s\S]*?)<\/h1>/);
const [, heroText] = site.match(/<p class="lede">([\s\S]*?)<\/p>/);

// Layout numbers shared by every project: card radius 28, stage radius 20 and 28 from the card, product centred
// in the stage with at least 40 clear on every side (checked in shared.cjs).
const theme = dark => `<style>
  :root { --bg: ${dark ? '#171614' : '#f5f3ee'}; --ink: ${dark ? '#edeae3' : '#1c1b18'}; --muted: ${dark ? '#a09b90' : '#615d55'};
    --accent: ${dark ? '#ff8a5c' : '#c2410c'}; --paper: ${dark ? '#211f1c' : '#fffefb'}; --term: ${dark ? '#0e0d0c' : '#1c1b18'};
    --k: ${dark ? '#ff8a5c' : '#c2410c'}; --t: ${dark ? '#8cc4b8' : '#0f6b5c'}; --s: ${dark ? '#d9c08a' : '#7a5a12'};
    --wash: ${dark
      ? 'radial-gradient(60% 80% at 15% 10%, #b8431f 0%, transparent 70%), radial-gradient(55% 70% at 90% 25%, #7a2a14 0%, transparent 70%), radial-gradient(70% 70% at 60% 110%, #e5532d 0%, transparent 65%), #4a1c10'
      : 'radial-gradient(60% 80% at 12% 8%, #ffd2b8 0%, transparent 70%), radial-gradient(55% 70% at 92% 20%, #ff9a6e 0%, transparent 70%), radial-gradient(70% 70% at 55% 115%, #ee6337 0%, transparent 65%), #ffdcc8'}; }
  * { box-sizing: border-box; }
  body { margin: 0; width: 1280px; color: var(--ink); font-family: system-ui, sans-serif; }
  .card { position: relative; overflow: hidden; border-radius: 28px; background: var(--bg); }
  h1, h2 { margin: 0; font-family: 'Instrument Serif', Georgia, serif; font-weight: 400; letter-spacing: -0.01em; text-wrap: balance; }
  h1 i, h2 i { color: var(--accent); }
  .stage { display: grid; place-items: center; padding: 40px; border-radius: 20px; background: var(--wash); }
  .win { margin: 0; border-radius: 12px; background: var(--paper); box-shadow: 0 24px 60px -24px #0008, 0 0 0 1px #0000001a; }
  .win figcaption { padding: 12px 18px 0; font: 500 12px 'Cascadia Code', monospace; color: var(--muted); }
  .win pre { margin: 0; padding: 8px 18px 14px; overflow: hidden; font: 13px/1.5 'Cascadia Code', monospace; font-variant-ligatures: none; }
  .win.out { background: var(--term); color: #edeae3; }
  .win.out figcaption { color: #a09b90; }
  .k { color: var(--k); } .t { color: var(--t); } .s { color: var(--s); } .tag { color: var(--muted); }
  mark { background: none; color: #ff8a5c; }
</style>`;
const win = (caption, code, cls = '') => `<figure class="win ${cls}">${caption ? `<figcaption>${caption}</figcaption>` : ''}<pre>${code}</pre></figure>`;
// Program.cs with what it printed inside it.
const program = (code, output) => `<div class="win prog"><figcaption>Program.cs</figcaption><pre>${cs(code)}</pre>${win('', esc(output), 'out')}</div>`;
const progCss = `.prog .out { margin: 0 12px 12px; } .prog .out pre { padding: 12px 16px; }`;

const hero = dark => `${theme(dark)}<style>
  .card { padding-bottom: 28px; text-align: center; }
  .brand { display: inline-flex; align-items: center; gap: 10px; margin-top: 48px; font-size: 22px; font-weight: 700; letter-spacing: -0.02em; }
  .brand svg { width: 30px; height: 30px; }
  h1 { margin-top: 30px; font-size: 116px; line-height: 0.98; }
  p { margin: 22px auto 0; max-width: 560px; text-wrap: balance; font-size: 20px; line-height: 1.45; color: var(--muted); }
  .stage { margin: 48px 28px 0; padding: 56px 40px; text-align: left; }
  .product { display: flex; align-items: center; gap: 24px; }
  ${progCss}
</style>
<div class="card">
  <div class="brand">${logo}ModernLrc</div>
  <h1>${heroTitle}</h1>
  <p>${heroText}</p>
  <div class="stage"><div class="product">${win('song.lrc', lrc(input('song.lrc.txt')))}${program(input('hero.cs.txt'), input('hero.out.txt'))}</div></div>
</div>`;

// The social preview: the hero's headline beside its stage, song.lrc above the program.
const social = `${theme(false)}<style>
  .card { width: 1280px; height: 640px; border-radius: 0; display: grid; grid-template-columns: 1fr 700px; }
  .copy { padding: 0 40px 0 72px; display: flex; flex-direction: column; justify-content: center; }
  .brand { display: flex; align-items: center; gap: 10px; font-size: 22px; font-weight: 700; letter-spacing: -0.02em; }
  .brand svg { width: 30px; height: 30px; }
  h1 { margin-top: 28px; font-size: 116px; line-height: 0.98; }
  p { margin: 24px 0 0; max-width: 480px; text-wrap: balance; font-size: 20px; line-height: 1.45; color: var(--muted); }
  .stage { margin: 28px 28px 28px 0; }
  .product { display: flex; flex-direction: column; gap: 20px; }
  .product .prog { margin-left: 24px; }
  ${progCss}
</style>
<div class="card">
  <div class="copy"><div class="brand">${logo}ModernLrc</div><h1>${heroTitle}</h1><p>${heroText}</p></div>
  <div class="stage"><div class="product">${win('song.lrc', lrc(input('song.lrc.txt')))}${program(input('hero.cs.txt'), input('hero.out.txt'))}</div></div>
</div>`;

const feature = (dark, num, name, mark) => `${theme(dark)}<style>
  .card { height: 560px; display: grid; grid-template-columns: 1fr 640px; }
  .copy { padding: 0 56px 0 72px; display: flex; flex-direction: column; justify-content: center; }
  .num { margin: 0; font: 500 15px 'Cascadia Code', monospace; color: var(--muted); }
  h2 { margin-top: 14px; font-size: 64px; line-height: 1.02; }
  .copy p:last-child { margin: 20px 0 0; font-size: 19px; line-height: 1.5; color: var(--muted); text-wrap: pretty; }
  .stage { margin: 28px 28px 28px 0; }
  .product { display: flex; flex-direction: column; }
  .out { position: relative; align-self: flex-end; min-width: 60%; margin: -12px 0 0; }
</style>
<div class="card">
  <div class="copy"><p class="num">${num}</p><h2>${features[num].title}</h2><p>${features[num].text}</p></div>
  <div class="stage"><div class="product">${win('Program.cs', cs(input(`${name}.cs.txt`)))}${win('output', marked(input(`${name}.out.txt`), mark), 'out')}</div></div>
</div>`;

const panels = [
  ['parse', '01'],
  ['karaoke', '02', /\b(sung)\b/],
  ['duet', '03', /^(\S+)/m],
  ['roundtrip', '04', /^(True)$/m],
];
const out = name => path.join(checkout, '.github/readme', `${name}.png`);
const jobs = [false, true].flatMap(dark => {
  const t = dark ? 'dark' : 'light';
  return [
    { html: hero(dark), out: out(`hero-${t}`), height: 900 },
    ...panels.map(([name, num, mark]) => ({ html: feature(dark, num, name, mark), out: out(`feature-${name}-${t}`), height: 560 })),
  ].map(job => ({ ...job, width: 1280, scale: 1.6, selector: '.card', check: true }));
});
// GitHub has no API for the social preview; it is uploaded by hand from this file.
jobs.push({ html: social, out: path.join(__dirname, '..', 'social-preview.png'), width: 1280, height: 640, selector: '.card', check: true });
jobs.push({ html: `<style>body { margin: 0 } svg { display: block; width: 128px; height: 128px }</style>${logo}`, out: path.join(checkout, 'assets/icon.png'), width: 128, height: 128 });

render(jobs);
