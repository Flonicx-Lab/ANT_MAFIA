// 장물 원화를 게임에 쓰게 다듬는다. 오른쪽 아래의 별 표시를 지우고, 자동차는 두 바퀴가 한 바닥에 서게 세로로 밀어 좌우를 뒤집는다.
// 사용: node Tools/Art/prepare-loot.js <원화.png> <결과.png> [car|wheel]
// car는 겉과 속에, wheel은 바퀴에 준다. wheel은 같은 기울임 뒤 보이는 부분만 남긴다. 원화를 다시 받으면 원화에서 다시 돌린다.
const fs = require('fs');
const zlib = require('zlib');

const CAR_SHEAR = 0.166; // 원화에서 뒷바퀴 자리가 앞바퀴 자리보다 높은 기울기다
const STAR_MAX_RATIO = 0.01;

function decode(path) {
  const file = fs.readFileSync(path);
  const width = file.readUInt32BE(16);
  const height = file.readUInt32BE(20);
  const channels = { 2: 3, 6: 4 }[file[25]];
  if (file[24] !== 8 || !channels || file[28] !== 0) throw new Error('8비트 RGB(A) PNG만 읽는다: ' + path);
  const chunks = [];
  for (let at = 8; at < file.length;) {
    const length = file.readUInt32BE(at);
    if (file.toString('ascii', at + 4, at + 8) === 'IDAT') chunks.push(file.subarray(at + 8, at + 8 + length));
    at += length + 12;
  }
  const raw = zlib.inflateSync(Buffer.concat(chunks));
  const stride = width * channels;
  const rows = Buffer.alloc(stride * height);
  for (let y = 0; y < height; y++) {
    const filter = raw[y * (stride + 1)];
    for (let x = 0; x < stride; x++) {
      const left = x >= channels ? rows[y * stride + x - channels] : 0;
      const up = y > 0 ? rows[(y - 1) * stride + x] : 0;
      const corner = x >= channels && y > 0 ? rows[(y - 1) * stride + x - channels] : 0;
      const p = left + up - corner;
      const nearest = Math.abs(p - left) <= Math.abs(p - up) && Math.abs(p - left) <= Math.abs(p - corner)
        ? left : Math.abs(p - up) <= Math.abs(p - corner) ? up : corner;
      const guess = [0, left, up, (left + up) >> 1, nearest][filter];
      rows[y * stride + x] = (raw[y * (stride + 1) + 1 + x] + guess) & 255;
    }
  }
  const pixels = Buffer.alloc(width * height * 4, 255);
  for (let i = 0; i < width * height; i++) rows.copy(pixels, i * 4, i * channels, (i + 1) * channels);
  return { width, height, pixels };
}

function encode(path, { width, height, pixels }) {
  const raw = Buffer.alloc((width * 4 + 1) * height);
  for (let y = 0; y < height; y++) pixels.copy(raw, y * (width * 4 + 1) + 1, y * width * 4, (y + 1) * width * 4);
  const chunk = (type, data) => {
    const out = Buffer.alloc(data.length + 12);
    out.writeUInt32BE(data.length, 0);
    out.write(type, 4, 'ascii');
    data.copy(out, 8);
    out.writeUInt32BE(zlib.crc32(out.subarray(4, data.length + 8)), data.length + 8);
    return out;
  };
  const header = Buffer.alloc(13);
  header.writeUInt32BE(width, 0);
  header.writeUInt32BE(height, 4);
  header.set([8, 6, 0, 0, 0], 8);
  fs.writeFileSync(path, Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]),
    chunk('IHDR', header), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]));
}

// 본체와 떨어진 작은 덩어리 가운데 오른쪽 아래에 있는 것이 별 표시다.
function eraseStar({ width, height, pixels }) {
  const seen = new Uint8Array(width * height);
  for (let start = 0; start < width * height; start++) {
    if (seen[start] || pixels[start * 4 + 3] === 0) continue;
    const blob = [start];
    seen[start] = 1;
    let minX = width, minY = height;
    for (let i = 0; i < blob.length; i++) {
      const x = blob[i] % width, y = (blob[i] / width) | 0;
      minX = Math.min(minX, x);
      minY = Math.min(minY, y);
      for (let dy = -1; dy <= 1; dy++) {
        for (let dx = -1; dx <= 1; dx++) {
          const nx = x + dx, ny = y + dy, next = ny * width + nx;
          if (nx < 0 || ny < 0 || nx >= width || ny >= height || seen[next] || pixels[next * 4 + 3] === 0) continue;
          seen[next] = 1;
          blob.push(next);
        }
      }
    }
    if (blob.length < width * height * STAR_MAX_RATIO && minX > width * 0.75 && minY > height * 0.75) {
      blob.forEach(i => pixels.fill(0, i * 4, i * 4 + 4));
      console.log('별 표시를 지웠다', blob.length, minX, minY);
    }
  }
}

function shearAndFlip({ width, height, pixels }) {
  const out = Buffer.alloc(pixels.length);
  for (let y = 0; y < height; y++) {
    for (let x = 0; x < width; x++) {
      const sourceX = width - 1 - x;
      const sourceY = y - CAR_SHEAR * (sourceX - width / 2);
      const top = Math.floor(sourceY), t = sourceY - top;
      const sample = (row, c) => (row < 0 || row >= height ? 0 : pixels[(row * width + sourceX) * 4 + c]);
      const alpha = sample(top, 3) * (1 - t) + sample(top + 1, 3) * t;
      const at = (y * width + x) * 4;
      for (let c = 0; c < 3; c++) {
        const mixed = sample(top, c) * sample(top, 3) * (1 - t) + sample(top + 1, c) * sample(top + 1, 3) * t;
        out[at + c] = alpha > 0 ? Math.round(mixed / alpha) : 0;
      }
      out[at + 3] = Math.round(alpha);
    }
  }
  return { width, height, pixels: out };
}

// 바퀴는 그림 크기가 곧 바퀴 크기여야 바닥에 닿는 자리를 잰다.
function trim({ width, height, pixels }) {
  let left = width, right = 0, top = height, bottom = 0;
  for (let i = 0; i < width * height; i++) {
    if (pixels[i * 4 + 3] <= 127) continue;
    left = Math.min(left, i % width);
    right = Math.max(right, i % width);
    top = Math.min(top, (i / width) | 0);
    bottom = Math.max(bottom, (i / width) | 0);
  }
  const out = Buffer.alloc((right - left + 1) * (bottom - top + 1) * 4);
  for (let y = top; y <= bottom; y++) {
    pixels.copy(out, (y - top) * (right - left + 1) * 4, (y * width + left) * 4, (y * width + right + 1) * 4);
  }
  return { width: right - left + 1, height: bottom - top + 1, pixels: out };
}

const [source, target, kind] = process.argv.slice(2);
let image = decode(source);
eraseStar(image);
if (kind) image = shearAndFlip(image);
if (kind === 'wheel') image = trim(image);
encode(target, image);
