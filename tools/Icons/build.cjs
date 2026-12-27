// Optional asset tooling. The Windows build uses the checked-in ICO directly.
// npm install --prefix tools/Icons --no-save --no-package-lock @resvg/resvg-js@2.6.2
// node tools/Icons/build.cjs [--check] [--preview=docs/assets/icons.png]
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const { Resvg } = require('@resvg/resvg-js');
const icons = path.resolve(__dirname, '../../src/JerryWorkstation.App/Assets/Icons');
const read = name => fs.readFileSync(path.join(icons, name + '.svg'), 'utf8');
const brand = read('Brand');
const sizes = [16, 24, 32, 48, 64, 128, 256];
const traySizes = [16, 24, 32, 48];
const layers = ['Client', 'Service', 'Data', 'Host'];
const steps = ['Requirements', 'Architecture', 'Review', 'Export'];

function render(svg, width) {
  const img = new Resvg(svg, { fitTo: { mode: 'width', value: width } }).render();
  assert.equal(img.width, width);
  assert.equal(img.height, width);
  const pixels = img.pixels;
  assert.equal(pixels[3], 0, 'Top-left corner must be transparent');
  assert(pixels.some((v, i) => i % 4 === 3 && v >= 180), 'Empty icon');
  return img.asPng();
}

function packIco(svg, targetSizes) {
  const directory = Buffer.alloc(6 + 16 * targetSizes.length);
  directory.writeUInt16LE(1, 2);
  directory.writeUInt16LE(targetSizes.length, 4);
  let offset = directory.length;
  const frames = targetSizes.map((size, index) => {
    const png = render(svg, size);
    const entry = 6 + index * 16;
    directory[entry] = directory[entry + 1] = size === 256 ? 0 : size;
    directory.writeUInt16LE(1, entry + 4);
    directory.writeUInt16LE(32, entry + 6);
    directory.writeUInt32LE(png.length, entry + 8);
    directory.writeUInt32LE(offset, entry + 12);
    offset += png.length;
    return png;
  });
  return Buffer.concat([directory, ...frames]);
}

function variantSvg(dotColor, haloColor, haloOpacity, chevronA, chevronB, dotRadius) {
  return brand
    .replace('stop-color="#68F4E4" stop-opacity="0.58"', `stop-color="${haloColor}" stop-opacity="${haloOpacity}"`)
    .replace('stop-color="#68F4E4" stop-opacity="0"', `stop-color="${haloColor}" stop-opacity="0"`)
    .replace('stop-color="#76F4E5"', `stop-color="${chevronA}"`)
    .replace('stop-color="#38C9E8"', `stop-color="${chevronB}"`)
    .replace('r="5" fill="#6BF3E3"', `r="${dotRadius}" fill="${dotColor}"`);
}

const check = process.argv.includes('--check');
const outputs = [
  ['Brand.ico', packIco(brand, sizes)],
  ['Brand-Pulse.ico', packIco(variantSvg('#98FFF3', '#7CF8EC', '0.88', '#98FFF3', '#52DBFF', '5.8'), traySizes)],
  ['Brand-Dirty.ico', packIco(variantSvg('#FFC55A', '#F5A623', '0.82', '#FFD17A', '#F59E0B', '5.5'), traySizes)],
  ['Brand-Present.ico', packIco(variantSvg('#60C5FF', '#38BDF8', '0.86', '#7DD3FC', '#38BDF8', '5.6'), traySizes)],
];
for (const [name, ico] of outputs) {
  const file = path.join(icons, name);
  if (check) assert(fs.readFileSync(file).equals(ico), `${name} is out of date`);
  else fs.writeFileSync(file, ico);
}

const rows = [
  [['Brand', 96], ...sizes.slice(0, 5).map(size => ['Brand', size])],
  ...[96, 48, 40].map(size => layers.map(name => [name, size])),
  ...[24, 20, 16].map(size => steps.map(name => [name, size])),
];
let y = 14;
let body = '';
for (const row of rows) {
  const height = Math.max(...row.map(([, size]) => size));
  row.forEach(([name, size], index) => {
    const png = render(read(name), size);
    const x = Math.round((index + 0.5) * 648 / row.length - size / 2);
    const top = y + (height - size) / 2;
    body += `<image x="${x}" y="${top}" width="${size}" height="${size}" xlink:href="data:image/png;base64,${png.toString('base64')}"/>`;
  });
  y += height + 20;
}
const preview = process.argv.find(arg => arg.startsWith('--preview='));
if (preview) {
  const sheet = `<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" width="648" height="${y}">
    <rect width="648" height="${y}" fill="#F3F7FE"/>${body}</svg>`;
  fs.writeFileSync(preview.substring(10), new Resvg(sheet).render().asPng());
}
console.log(`9 SVGs rendered. Brand + 3 state ICOs ${check ? 'verified' : 'written'} (${sizes.join(', ')} px).`);
