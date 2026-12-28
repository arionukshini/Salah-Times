// Keeps the Quran reading and the daily duas of Salah Times the same on the devices of one person: the place of the main
// recitation, the goal, the bookmarks, the shortcuts, what was read on each day, the plan of the duas and which of them
// were said. Nothing else of the app comes here.
//
// There are no accounts and no names. The first device makes a long random code, and the others are given it. Whoever
// has the code sees all of this, so only a hash of it is saved here.
//
//   POST /v1/reading      Authorization: Bearer <code>
//     { device, version, start,
//       days: { "2026-12-28": { verses, hasanat, seconds, pages, goal } },     what this device has read, only grows
//       duas: { day, done: { "moment/dua": times }, run, runDay, days },      what was said on this device, replaces the last
//       values: { place: { value, at }, goal, bookmarks, shortcuts, plan } }  the newest one wins
//     start is true only when the code is new. version is the one of the last answer, or 0.
//   answers { version }, and when another device brought something new also
//     { others: the days of all other devices added up, duas: a list with the duas of each other device, values }
//   DELETE /v1/reading    forgets everything of this code
//   GET /join#<code>      the page behind the QR code. What stands after the # never comes here.

import { page } from "./join.js";

const MOST_DEVICES = 10;
const LARGEST_QUESTION = 512 * 1024;
const LARGEST_DATA = 1_900_000; // D1 keeps up to 2 MB in a row
const TRIES = 6;

const DAY = /^20\d\d-[01]\d-[0-3]\d$/;
const VERSE = "\\d{1,3}:\\d{1,3}";
const VALUES = {
  place: new RegExp(`^${VERSE}$`),
  goal: /^\d{1,3}$/,
  bookmarks: new RegExp(`^(${VERSE}(,${VERSE}){0,1999})?$`),
  shortcuts: new RegExp(`^(${VERSE}(,${VERSE}){0,49})?$`),
  plan: { test: isPlan }, // of the daily duas, as the app writes it
};
// The most that fits in one day, so a broken device cannot spoil the sum.
const NUMBERS = { verses: 20_000, hasanat: 100_000_000, seconds: 86_400, pages: 5_000 };

export default {
  async fetch(request, env) {
    const { pathname } = new URL(request.url);
    if (pathname === "/join" && request.method === "GET") return page();
    if (pathname !== "/v1/reading") return say(404, "Not known here");
    if (request.method !== "POST" && request.method !== "DELETE") return say(405, "Only POST and DELETE");
    const { success } = await env.LIMIT.limit({ key: request.headers.get("CF-Connecting-IP") ?? "" });
    if (!success) return say(429, "Too many questions");

    const code = request.headers.get("Authorization")?.match(/^Bearer ([0-9A-HJKMNP-TV-Z]{20})$/)?.[1];
    if (!code) return say(401, "A code is needed");
    const id = await hash(code);

    try {
      if (request.method === "DELETE") {
        await env.DB.prepare("DELETE FROM reading WHERE id = ?").bind(id).run();
        return new Response(null, { status: 204 });
      }
      const question = check(await read(request));
      return question ? await sync(env.DB, id, question) : say(400, "Not understood");
    } catch (error) {
      console.error(JSON.stringify({ event: "failed", message: String(error?.message ?? error) }));
      return say(503, "Try again later");
    }
  },
};

/** Two devices can come at the same moment, so a version is only replaced when it is still the one that was read. */
async function sync(db, id, question) {
  for (let i = 0; i < TRIES; i++) {
    const row = await db.prepare("SELECT version, data FROM reading WHERE id = ?").bind(id).first();
    if (!row && !question.start) return say(404, "This code is not known");
    const data = row ? JSON.parse(row.data) : { devices: {}, values: {} };
    const known = row !== null && row.version === question.version;
    if (!data.devices[question.device] && Object.keys(data.devices).length >= MOST_DEVICES) return say(409, "Too many devices");

    let version = row?.version ?? 0;
    if (merge(data, question) || !row) {
      const text = JSON.stringify(data);
      if (text.length > LARGEST_DATA) return say(413, "Too much");
      const done = row
        ? await db.prepare("UPDATE reading SET version = version + 1, data = ?, used = ? WHERE id = ? AND version = ?").bind(text, Date.now(), id, version).run()
        : await db.prepare("INSERT INTO reading (id, version, data, used) VALUES (?, 1, ?, ?) ON CONFLICT (id) DO NOTHING").bind(id, text, Date.now()).run();
      if (done.meta.changes !== 1) continue;
      version++;
    }
    if (known) return answer({ version });
    const duas = Object.entries(data.duas ?? {}).filter(([device]) => device !== question.device).map(([, said]) => said);
    return answer({ version, others: addUp(data.devices, question.device), duas, values: data.values });
  }
  return say(503, "Try again later");
}

/** Puts in what a device brings. False when all of it was there already. */
function merge(data, { device, days, duas, values }) {
  let changed = !data.devices[device];
  const own = (data.devices[device] ??= {});
  for (const [date, day] of Object.entries(days)) {
    const saved = (own[date] ??= { verses: 0, hasanat: 0, seconds: 0, pages: 0, goal: false });
    for (const name of Object.keys(NUMBERS)) {
      if (day[name] > saved[name]) [saved[name], changed] = [day[name], true]; // a day only ever grows
    }
    if (day.goal && !saved.goal) saved.goal = changed = true;
  }
  if (duas && JSON.stringify(duas) !== JSON.stringify(data.duas?.[device])) {
    (data.duas ??= {})[device] = duas; // it can also be taken back, so the last one counts and not the biggest
    changed = true;
  }
  for (const [name, { value, at }] of Object.entries(values)) {
    if (data.values[name] && data.values[name].at >= at) continue;
    data.values[name] = { value, at };
    changed = true;
  }
  return changed;
}

function addUp(devices, except) {
  const sum = {};
  for (const [device, days] of Object.entries(devices)) {
    if (device === except) continue;
    for (const [date, day] of Object.entries(days)) {
      const whole = (sum[date] ??= { verses: 0, hasanat: 0, seconds: 0, pages: 0, goal: false });
      for (const name of Object.keys(NUMBERS)) whole[name] += day[name];
      whole.goal ||= day.goal;
    }
  }
  return sum;
}

/** Takes only what is known here, or gives null when something is not as it should be. */
function check(question) {
  if (!isObject(question) || !/^[0-9a-f]{16}$/.test(question.device)) return null;
  const { days = {}, values = {} } = question;
  if (!isObject(days) || !isObject(values)) return null;
  const clean = { device: question.device, start: question.start === true, version: Number(question.version) || 0, days: {}, values: {} };
  for (const [date, day] of Object.entries(days)) {
    if (!DAY.test(date) || !isObject(day)) return null;
    clean.days[date] = { goal: day.goal === true };
    for (const [name, most] of Object.entries(NUMBERS)) {
      const number = day[name] ?? 0;
      if (!Number.isInteger(number) || number < 0) return null;
      clean.days[date][name] = Math.min(number, most);
    }
  }
  for (const [name, item] of Object.entries(values)) {
    if (!Object.hasOwn(VALUES, name) || !isObject(item) || typeof item.value !== "string" || !VALUES[name].test(item.value)) return null;
    if (!Number.isInteger(item.at) || item.at < 0) return null;
    // A device whose clock is wrong would win for years.
    clean.values[name] = { value: item.value, at: Math.min(item.at, Date.now()) };
  }
  if (question.duas !== undefined && question.duas !== null) {
    clean.duas = checkDuas(question.duas);
    if (!clean.duas) return null;
  }
  return clean;
}

function checkDuas(duas) {
  if (!isObject(duas) || !DAY.test(duas.day)) return null;
  const { done = {}, run = 0, runDay = null, days = [] } = duas;
  if (!isObject(done) || Object.keys(done).length > 500 || !Array.isArray(days) || days.length > 40) return null;
  if (!isCount(run) || (runDay !== null && !DAY.test(runDay))) return null;
  for (const [place, times] of Object.entries(done)) {
    // Below zero when something was taken back that another device had said.
    if (!/^[\w-]{1,40}\/[\w-]{1,60}$/.test(place) || !Number.isInteger(times) || Math.abs(times) > 100) return null;
  }
  if (!days.every((item) => isObject(item) && DAY.test(item.day) && isCount(item.done) && isCount(item.of))) return null;
  return { day: duas.day, done, run, runDay, days: days.map((item) => ({ day: item.day, done: item.done, of: item.of })) };
}

function isPlan(text) {
  if (text.length > 40_000) return false;
  try {
    return Array.isArray(JSON.parse(text));
  } catch {
    return false;
  }
}

function isCount(value) {
  return Number.isInteger(value) && value >= 0 && value <= 100_000;
}

/** The question, or null when it is no JSON or too long. It is not read further than that. */
async function read(request) {
  const parts = [];
  let length = 0;
  for await (const part of request.body ?? []) {
    length += part.length;
    if (length > LARGEST_QUESTION) return null;
    parts.push(part);
  }
  try {
    return JSON.parse(await new Blob(parts).text());
  } catch {
    return null;
  }
}

async function hash(code) {
  const bytes = new Uint8Array(await crypto.subtle.digest("SHA-256", new TextEncoder().encode(code)));
  return Array.from(bytes, (byte) => byte.toString(16).padStart(2, "0")).join("");
}

function isObject(value) {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

function answer(data) {
  return Response.json(data, { headers: { "Cache-Control": "no-store" } });
}

function say(status, message) {
  return Response.json({ message }, { status, headers: { "Cache-Control": "no-store" } });
}
