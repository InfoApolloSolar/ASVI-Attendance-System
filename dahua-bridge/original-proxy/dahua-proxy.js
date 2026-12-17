/**
 * dahua-proxy.js
 * Listens on port 5679, decompresses Dahua's raw-deflate body,
 * then forwards plain text to n8n on port 5678.
 */

const http = require('http');
const zlib = require('zlib');

const PROXY_PORT = 5679;
const N8N_HOST   = '127.0.0.1';
const N8N_PORT   = 5678;

function collectBuffer(req) {
  return new Promise((resolve, reject) => {
    const chunks = [];
    req.on('data', c => chunks.push(c));
    req.on('end',  () => resolve(Buffer.concat(chunks)));
    req.on('error', reject);
  });
}

function decompress(buf, encoding) {
  const attempts = [
    () => zlib.inflateRawSync(buf),
    () => zlib.inflateSync(buf),
    () => zlib.gunzipSync(buf),
    () => zlib.unzipSync(buf),
  ];

  let best = null;
  for (const fn of attempts) {
    try {
      const result = fn();
      // ── KEY FIX: only accept if result is meaningfully larger than 10 bytes
      // A 1-byte "decompressed" result from 500+ bytes input is garbage.
      // Take the LARGEST valid result across all attempts.
      if (result && result.length > 10) {
        if (!best || result.length > best.length) best = result;
      }
    } catch(e) {}
  }

  if (best) return best;

  // Nothing produced valid content — return original buffer unchanged
  return buf;
}

function forwardToN8n(req, bodyBuf, headers) {
  return new Promise((resolve, reject) => {
    const options = {
      hostname: N8N_HOST,
      port:     N8N_PORT,
      path:     req.url,
      method:   req.method,
      headers:  {
        ...headers,
        'content-length':   Buffer.byteLength(bodyBuf),
        'content-encoding': 'identity',
      },
    };
    delete options.headers['transfer-encoding'];

    const proxyReq = http.request(options, proxyRes => {
      let resp = '';
      proxyRes.on('data', c => resp += c);
      proxyRes.on('end', () => resolve({ status: proxyRes.statusCode, body: resp }));
    });
    proxyReq.on('error', reject);
    proxyReq.write(bodyBuf);
    proxyReq.end();
  });
}

const server = http.createServer(async (req, res) => {
  try {
    const rawBuf   = await collectBuffer(req);
    const encoding = req.headers['content-encoding'] || '';

    let bodyBuf;
    if (encoding && encoding !== 'identity') {
      const decompressed = decompress(rawBuf, encoding);

      // ── KEY FIX: if decompression still gave tiny result from big input,
      // log a warning and forward the raw bytes so n8n can inspect them.
      if (decompressed.length < 10 && rawBuf.length > 50) {
        console.log(`[proxy] WARN: decompression gave ${decompressed.length}b from ${rawBuf.length}b — forwarding raw`);
        bodyBuf = rawBuf;
      } else {
        bodyBuf = decompressed;
      }

      console.log(`[proxy] ${req.method} ${req.url} | encoding=${encoding} | raw=${rawBuf.length}b -> forwarding=${bodyBuf.length}b`);
    } else {
      bodyBuf = rawBuf;
      console.log(`[proxy] ${req.method} ${req.url} | no compression | ${rawBuf.length}b`);
    }

    const forwardHeaders = { ...req.headers };
    delete forwardHeaders['content-encoding'];
    forwardHeaders['content-length'] = Buffer.byteLength(bodyBuf);

    const result = await forwardToN8n(req, bodyBuf, forwardHeaders);
    console.log(`[proxy] n8n responded: ${result.status}`);

    res.writeHead(result.status || 200);
    res.end(result.body || '');

  } catch(err) {
    console.error('[proxy] error:', err.message);
    res.writeHead(502);
    res.end('Proxy error: ' + err.message);
  }
});

server.listen(PROXY_PORT, '0.0.0.0', () => {
  console.log(`[proxy] Dahua proxy listening on port ${PROXY_PORT}`);
  console.log(`[proxy] Forwarding to n8n at ${N8N_HOST}:${N8N_PORT}`);
});