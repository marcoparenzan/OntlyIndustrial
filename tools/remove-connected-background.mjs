import fs from "node:fs";
import { createRequire } from "node:module";

const require = createRequire(import.meta.url);
const sharp = require("sharp");

const [inputPath, outputPath] = process.argv.slice(2);
if (!inputPath || !outputPath) {
  throw new Error("Usage: node remove-connected-background.mjs <input.png> <output.png>");
}

const { data, info } = await sharp(inputPath)
  .ensureAlpha()
  .raw()
  .toBuffer({ resolveWithObject: true });

const { width, height, channels } = info;
const pixelCount = width * height;
const visited = new Uint8Array(pixelCount);
const queue = new Int32Array(pixelCount);
let head = 0;
let tail = 0;

function isBackground(index) {
  const offset = index * channels;
  const red = data[offset];
  const green = data[offset + 1];
  const blue = data[offset + 2];
  const maximum = Math.max(red, green, blue);
  const minimum = Math.min(red, green, blue);
  const luminance = (red + green + blue) / 3;
  return maximum - minimum <= 14 && luminance >= 72;
}

function enqueue(index) {
  if (visited[index] || !isBackground(index)) return;
  visited[index] = 1;
  queue[tail++] = index;
}

for (let x = 0; x < width; x++) {
  enqueue(x);
  enqueue((height - 1) * width + x);
}
for (let y = 0; y < height; y++) {
  enqueue(y * width);
  enqueue(y * width + width - 1);
}

// A generated checkerboard can contain dark decorative seams that split the
// background into disconnected islands. The atlas gutters are guaranteed to be
// empty, so seed every cell boundary as an additional transparent region.
for (let column = 1; column < 4; column++) {
  const x = Math.round((width * column) / 4);
  for (let y = 0; y < height; y++) enqueue(y * width + x);
}
const middleY = Math.round(height / 2);
for (let x = 0; x < width; x++) enqueue(middleY * width + x);

while (head < tail) {
  const index = queue[head++];
  data[index * channels + 3] = 0;
  const x = index % width;
  const y = Math.floor(index / width);
  if (x > 0) enqueue(index - 1);
  if (x + 1 < width) enqueue(index + 1);
  if (y > 0) enqueue(index - width);
  if (y + 1 < height) enqueue(index + width);
}

await sharp(data, { raw: { width, height, channels } }).png().toFile(outputPath);
fs.statSync(outputPath);
console.log(JSON.stringify({ width, height, transparentPixels: tail, outputPath }));
