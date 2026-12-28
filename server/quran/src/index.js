// Gives Salah Times the content of Quran.com. Quran Foundation wants every app to ask with a key, and the key may not
// be inside an app that people install. So the app asks here, and this server asks them.
//
// It only knows the few questions the app has. The two secrets are kept by Cloudflare, never in this folder:
// QF_CLIENT_ID and QF_CLIENT_SECRET, from https://dev-console.quran.foundation (Credentials, Production).

const LOGIN = "https://oauth2.quran.foundation/oauth2/token";
const API = "https://apis.quran.foundation/content/api/v4/";
const SCOPE = "content.quran.read content.translations.read content.audio.read";

const TRANSLATIONS = new Set(["20", "84", "85", "88", "89", "131"]);
const RECITERS = new Set(["2", "3", "4", "5", "6", "7", "9", "10", "174"]);

// Quran.com allows seven days in all. The app keeps an answer for six, so here it is one at most.
const KEPT = "public, max-age=86400";

// The same for everybody who asks, so it is shared: a pass that is good for an hour.
let pass = null;

export default {
  async fetch(request, env) {
    if (request.method !== "GET") return say(405, "Only GET");
    const question = read(new URL(request.url));
    if (!question) return say(404, "Not known here");
    if (!env.QF_CLIENT_ID || !env.QF_CLIENT_SECRET) return say(503, "The keys are missing");

    try {
      let answer = await ask(question, env);
      if (answer.status === 401) {
        pass = null; // it ended early
        answer = await ask(question, env);
      }
      if (!answer.ok) {
        console.error(JSON.stringify({ event: "refused", question, status: answer.status }));
        return say(answer.status === 404 ? 404 : 503, "Quran.com did not answer", answer.headers.get("Retry-After"));
      }
      return new Response(answer.body, { headers: { "Content-Type": "application/json; charset=utf-8", "Cache-Control": KEPT } });
    } catch (error) {
      console.error(JSON.stringify({ event: "failed", question, message: String(error?.message ?? error) }));
      return say(503, "Quran.com could not be reached");
    }
  },
};

/** Turns an address into the question for Quran.com, or null when it is not one of ours. */
function read(url) {
  const verses = url.pathname.match(/^\/v4\/verses\/by_chapter\/(\d{1,3})$/);
  if (verses) {
    const surah = Number(verses[1]);
    const page = Number(url.searchParams.get("page") ?? 1);
    const translations = (url.searchParams.get("translations") ?? "").split(",");
    if (surah < 1 || surah > 114 || !Number.isInteger(page) || page < 1 || page > 6) return null;
    if (translations.length > 2 || !translations.every((id) => TRANSLATIONS.has(id))) return null;
    return `verses/by_chapter/${surah}?words=true&word_fields=transliteration&translations=${translations.join(",")}&per_page=50&page=${page}`;
  }
  const surahs = url.pathname.match(/^\/v4\/chapter_recitations\/(\d{1,3})$/);
  return surahs && RECITERS.has(surahs[1]) ? `chapter_recitations/${surahs[1]}` : null;
}

async function ask(question, env) {
  return fetch(API + question, { headers: { "x-auth-token": await getPass(env), "x-client-id": env.QF_CLIENT_ID } });
}

async function getPass(env) {
  if (pass && pass.until > Date.now()) return pass.token;
  const answer = await fetch(LOGIN, {
    method: "POST",
    headers: {
      Authorization: "Basic " + btoa(`${env.QF_CLIENT_ID}:${env.QF_CLIENT_SECRET}`),
      "Content-Type": "application/x-www-form-urlencoded",
    },
    body: new URLSearchParams({ grant_type: "client_credentials", scope: SCOPE }),
  });
  if (!answer.ok) throw new Error(`login ${answer.status}`);
  const { access_token: token, expires_in: seconds } = await answer.json();
  pass = { token, until: Date.now() + (seconds - 120) * 1000 };
  return token;
}

function say(status, message, retry) {
  const headers = { "Cache-Control": "no-store" };
  if (retry) headers["Retry-After"] = retry;
  return Response.json({ message }, { status, headers });
}
