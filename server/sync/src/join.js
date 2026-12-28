// The page that opens when the QR code is scanned with the camera of a phone. The code stands after the # of the address,
// which a browser keeps to itself. So the page only finds it on the phone, and this server never sees it.

const write = (nonce) => `<!doctype html>
<html lang="sq">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1, viewport-fit=cover">
<meta name="robots" content="noindex">
<meta name="referrer" content="no-referrer">
<title>Salah Times</title>
<style nonce="${nonce}">
:root { color-scheme: dark }
* { box-sizing: border-box; margin: 0 }
body { min-height: 100dvh; display: grid; place-items: center; padding: 24px; background: radial-gradient(120% 70% at 50% 0, #0b2440, #030a12 70%); color: #f2f7fc; font: 17px/1.5 system-ui, sans-serif; text-align: center }
main { width: 100%; max-width: 420px }
h1 { font-size: 26px; line-height: 1.25; margin-bottom: 8px }
p { color: #a3b8ce }
#code { margin: 26px 0 12px; padding: 18px 10px; border: 1px solid #1c344e; border-radius: 20px; background: #010408; font: 600 19px/1.4 ui-monospace, Menlo, Consolas, monospace; letter-spacing: .02em; user-select: all; -webkit-user-select: all }
a, button { display: block; width: 100%; padding: 15px; border: 0; border-radius: 26px; font: 600 17px system-ui, sans-serif; text-decoration: none; cursor: pointer }
a { background: #0f87f1; color: #fff; margin-top: 12px }
button { background: #0c1a2a; color: #68bcff }
.note { margin-top: 24px; font-size: 15px }
[hidden] { display: none }
</style>
</head>
<body>
<main>
<h1 id="title"></h1>
<p id="text"></p>
<div id="ready" hidden>
<div id="code"></div>
<button id="copy" type="button"></button>
<a id="open"></a>
<p class="note" id="note"></p>
</div>
</main>
<script nonce="${nonce}">
const albanian = !/^en/i.test(navigator.language || "");
const say = (sq, en) => albanian ? sq : en;
const show = (id, text) => { document.getElementById(id).textContent = text };
const code = decodeURIComponent(location.hash.slice(1)).toUpperCase().replace(/[^0-9A-Z]/g, "");
document.documentElement.lang = say("sq", "en");
if (/^[0-9A-HJKMNP-TV-Z]{20}$/.test(code)) {
  const parts = code.match(/.{5}/g).join("-");
  show("title", say("Lidhe këtë telefon", "Connect this phone"));
  show("text", say("Leximi i Kuranit dhe duatë e ditës bëhen të njëjta në të dyja pajisjet.", "Your Quran reading and daily duas become the same on both devices."));
  show("code", parts);
  show("copy", say("Kopjo kodin", "Copy the code"));
  show("open", say("Hape Salah Times", "Open Salah Times"));
  show("note", say("Nuk u lidh vetë? Hape aplikacionin, shko te Cilësimet, Sinkronizimi dhe shkruaje kodin. Duhet versioni më i ri.", "Did it not connect by itself? Open the app, go to Settings, Sync and type the code. It needs the newest version."));
  document.getElementById("open").href = "salahtimes://sync?code=" + code;
  document.getElementById("copy").onclick = async () => {
    try { await navigator.clipboard.writeText(parts); show("copy", say("U kopjua", "Copied")) }
    catch { getSelection().selectAllChildren(document.getElementById("code")) }
  };
  document.getElementById("ready").hidden = false;
} else {
  show("title", "Salah Times");
  show("text", say("Skanoje kodin QR në kompjuter, te Cilësimet, Sinkronizimi.", "Scan the QR code on your computer, in Settings, Sync."));
}
</script>
</body>
</html>
`;

export function page() {
  const nonce = crypto.randomUUID();
  return new Response(write(nonce), {
    headers: {
      "Content-Type": "text/html; charset=utf-8",
      "Content-Security-Policy": `default-src 'none'; style-src 'nonce-${nonce}'; script-src 'nonce-${nonce}'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'`,
      "Referrer-Policy": "no-referrer",
      "X-Content-Type-Options": "nosniff",
      "Cache-Control": "no-cache",
    },
  });
}
