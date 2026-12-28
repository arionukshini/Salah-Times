// node --test server/sync/test/
import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { DatabaseSync } from "node:sqlite";
import { beforeEach, test } from "node:test";
import server from "../src/index.js";

const CODE = "0123456789ABCDEFGHJK";
const LAPTOP = "aaaaaaaaaaaaaaaa";
const PHONE = "bbbbbbbbbbbbbbbb";
let env;
let between; // runs once between the reading and the writing, like another device would

beforeEach(() => {
  const db = new DatabaseSync(":memory:");
  db.exec(readFileSync(new URL("../schema.sql", import.meta.url), "utf8"));
  between = null;
  env = { db, LIMIT: { limit: async () => ({ success: true }) }, DB: { prepare: (sql) => ({ bind: (...values) => ({
    first: async () => db.prepare(sql).get(...values) ?? null,
    run: async () => {
      const other = between;
      between = null;
      await other?.();
      return { meta: { changes: Number(db.prepare(sql).run(...values).changes) } };
    },
  }) }) } };
});

async function ask(body, { code = CODE, method = "POST" } = {}) {
  const answer = await server.fetch(new Request("https://sync/v1/reading", {
    method, headers: { Authorization: `Bearer ${code}` }, body: method === "POST" ? (typeof body === "string" ? body : JSON.stringify(body)) : undefined,
  }), env);
  return { status: answer.status, data: answer.status === 204 ? null : await answer.json() };
}

const day = (verses, more = {}) => ({ verses, hasanat: verses * 100, seconds: verses * 5, pages: 0, goal: false, ...more });
const place = (value, at) => ({ place: { value, at } });

test("a code has to be made before it can be joined", async () => {
  assert.equal((await ask({ device: PHONE, version: 0 })).status, 404);
  assert.equal((await ask({ device: LAPTOP, version: 0, start: true })).status, 200);
  assert.equal((await ask({ device: PHONE, version: 0 })).status, 200);
  assert.equal((await ask({ device: PHONE, version: 0 }, { code: "0123456789ABCDEFGHJM" })).status, 404);
});

test("the days of the other devices are added up, and the own ones are not in it", async () => {
  await ask({ device: LAPTOP, version: 0, start: true, days: { "2026-12-27": day(5), "2026-12-28": day(3) } });
  const phone = (await ask({ device: PHONE, version: 0, days: { "2026-12-28": day(4, { goal: true }) } })).data;
  assert.deepEqual(phone.others, { "2026-12-27": day(5), "2026-12-28": day(3) });
  const laptop = (await ask({ device: LAPTOP, version: 1, days: {} })).data;
  assert.deepEqual(laptop.others, { "2026-12-28": day(4, { goal: true }) });
});

test("the same day sent twice does not count twice, and a smaller number changes nothing", async () => {
  const first = (await ask({ device: LAPTOP, version: 0, start: true, days: { "2026-12-28": day(7) } })).data;
  await ask({ device: LAPTOP, version: 1, days: { "2026-12-28": day(7) } });
  const again = (await ask({ device: LAPTOP, version: 1, days: { "2026-12-28": day(2) } })).data;
  assert.equal(again.version, first.version);
  assert.deepEqual((await ask({ device: PHONE, version: 0 })).data.others, { "2026-12-28": day(7) });
});

test("the newest place wins, whichever comes first", async () => {
  await ask({ device: LAPTOP, version: 0, start: true, values: place("2:45", 1000) });
  assert.equal((await ask({ device: PHONE, version: 0, values: place("2:60", 2000) })).data.values.place.value, "2:60");
  assert.equal((await ask({ device: LAPTOP, version: 0, values: place("1:1", 1500) })).data.values.place.value, "2:60");
});

test("only the version is answered when nobody else brought something", async () => {
  const { version } = (await ask({ device: LAPTOP, version: 0, start: true })).data;
  assert.deepEqual((await ask({ device: LAPTOP, version, days: { "2026-12-28": day(1) } })).data, { version: version + 1 });
  assert.ok((await ask({ device: PHONE, version: 0 })).data.others);
  assert.ok((await ask({ device: LAPTOP, version: version + 1 })).data.others, "the phone is new");
});

test("two devices at the same moment lose nothing", async () => {
  await ask({ device: LAPTOP, version: 0, start: true });
  between = () => ask({ device: PHONE, version: 0, days: { "2026-12-28": day(4) }, values: place("3:1", 5) });
  const laptop = (await ask({ device: LAPTOP, version: 1, days: { "2026-12-28": day(6) } })).data;
  assert.deepEqual(laptop.others, { "2026-12-28": day(4) });
  assert.equal(laptop.values.place.value, "3:1");
  assert.deepEqual((await ask({ device: PHONE, version: 0 })).data.others, { "2026-12-28": day(6) });
});

test("two devices that begin the same code at the same moment", async () => {
  between = () => ask({ device: PHONE, version: 0, start: true, days: { "2026-12-28": day(4) } });
  assert.deepEqual((await ask({ device: LAPTOP, version: 0, start: true })).data.others, { "2026-12-28": day(4) });
});

test("a clock that is ahead does not win for ever", async () => {
  await ask({ device: LAPTOP, version: 0, start: true, values: place("2:45", Date.now() + 1e12) });
  await new Promise((done) => setTimeout(done, 5));
  assert.equal((await ask({ device: PHONE, version: 0, values: place("2:60", Date.now()) })).data.values.place.value, "2:60");
});

test("what is not known is refused", async () => {
  const start = { device: LAPTOP, version: 0, start: true };
  for (const wrong of [
    "no json", "null", "[]", { ...start, device: "x" }, { ...start, values: { name: { value: "Arion", at: 1 } } }, { ...start, values: place("<b>", 1) },
    { ...start, values: { __proto__x: 1 } }, { ...start, values: { constructor: { value: "1", at: 1 } } }, { ...start, days: { "2026-12-28": { verses: -1 } } },
    { ...start, days: { tomorrow: day(1) } }, { ...start, days: { "2026-12-28": { verses: 1.5 } } }, "x".repeat(600_000),
  ]) assert.equal((await ask(wrong)).status, 400, JSON.stringify(wrong).slice(0, 80));
  assert.equal((await ask(start, { code: "short" })).status, 401);
  assert.equal((await ask(start, { code: "0123456789ABCDEFGHIL" })).status, 401);
  assert.equal(env.db.prepare("SELECT count(*) AS n FROM reading").get().n, 0);
});

const said = (done, more = {}) => ({ day: "2026-12-28", done, run: 0, runDay: null, days: [], ...more });

test("each other device brings its own duas, and the last ones it said", async () => {
  await ask({ device: LAPTOP, version: 0, start: true, duas: said({ "sleep/ayat-al-kursi": 1 }) });
  const phone = (await ask({ device: PHONE, version: 0, duas: said({ "prayer/after-salam": 2 }, { run: 4, runDay: "2026-12-27" }) })).data;
  assert.deepEqual(phone.duas, [said({ "sleep/ayat-al-kursi": 1 })]);
  await ask({ device: LAPTOP, version: 0, duas: said({}) });
  assert.deepEqual((await ask({ device: PHONE, version: 0 })).data.duas, [said({})], "it was taken back");
  assert.deepEqual((await ask({ device: LAPTOP, version: 0 })).data.duas, [said({ "prayer/after-salam": 2 }, { run: 4, runDay: "2026-12-27" })]);
});

test("the same duas again change nothing, and an app without duas still works", async () => {
  const { version } = (await ask({ device: LAPTOP, version: 0, start: true, duas: said({ "a/b": 1 }) })).data;
  assert.deepEqual((await ask({ device: LAPTOP, version, duas: said({ "a/b": 1 }) })).data, { version });
  const old = (await ask({ device: PHONE, version: 0, days: { "2026-12-28": day(2) } })).data;
  assert.deepEqual(old.duas, [said({ "a/b": 1 })]);
  assert.deepEqual((await ask({ device: LAPTOP, version: 0 })).data.duas, []);
});

test("the newest plan wins, and only a plan is taken", async () => {
  const plan = (text, at) => ({ plan: { value: text, at } });
  await ask({ device: LAPTOP, version: 0, start: true, values: plan('[{"id":"sleep","duas":[]}]', 5) });
  assert.equal((await ask({ device: PHONE, version: 0, values: plan("[]", 4) })).data.values.plan.value, '[{"id":"sleep","duas":[]}]');
  for (const wrong of ["", "{}", "[", "[" + "1,".repeat(30_000) + "1]"]) assert.equal((await ask({ device: PHONE, version: 0, values: plan(wrong, 9) })).status, 400);
});

test("duas that are not as they should be are refused", async () => {
  for (const wrong of [[], "x", { day: "today" }, said({ x: 1 }), said({ "a/b": 1.5 }), said({ "a/b": 1000 }), said({}, { run: -1 }), said({}, { runDay: "x" }), said({}, { days: [{ day: "2026-12-28" }] }), said({}, { days: Array(41).fill({ day: "2026-12-28", done: 1, of: 1 }) })]) {
    assert.equal((await ask({ device: LAPTOP, version: 0, start: true, duas: wrong })).status, 400, JSON.stringify(wrong).slice(0, 60));
  }
});

test("the page behind the QR code", async () => {
  const answer = await server.fetch(new Request("https://sync/join"), env);
  const text = await answer.text();
  assert.equal(answer.status, 200);
  assert.match(answer.headers.get("Content-Type"), /text\/html/);
  assert.match(answer.headers.get("Content-Security-Policy"), /default-src 'none'/);
  assert.match(text, /salahtimes:\/\/sync/);
});

test("the code itself is not saved, and all of it can be deleted", async () => {
  await ask({ device: LAPTOP, version: 0, start: true });
  assert.ok(!JSON.stringify(env.db.prepare("SELECT * FROM reading").all()).includes(CODE));
  assert.equal((await ask(null, { method: "DELETE" })).status, 204);
  assert.equal((await ask({ device: LAPTOP, version: 1 })).status, 404);
});

test("ten devices and not more", async () => {
  for (let i = 0; i < 10; i++) assert.equal((await ask({ device: String(i).repeat(16), version: 0, start: true })).status, 200);
  assert.equal((await ask({ device: LAPTOP, version: 0 })).status, 409);
  assert.equal((await ask({ device: "0".repeat(16), version: 0 })).status, 200);
});

test("too many questions are stopped", async () => {
  env.LIMIT.limit = async () => ({ success: false });
  assert.equal((await ask({ device: LAPTOP, version: 0, start: true })).status, 429);
});
