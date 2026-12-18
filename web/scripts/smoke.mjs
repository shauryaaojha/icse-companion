// End-to-end smoke test against a running server.
// Usage: BASE=http://localhost:3100 ADMIN_PASSWORD=... MCP_KEY=... node scripts/smoke.mjs
const BASE = process.env.BASE ?? "http://localhost:3100";
const PW = process.env.ADMIN_PASSWORD ?? "abhyas";
const KEY = process.env.MCP_KEY ?? "dev-tutor-key";

let cookie = "";
let deskToken = "";
let failures = 0;
const check = (cond, label, extra) => {
  console.log(`${cond ? "PASS" : "FAIL"}  ${label}${!cond && extra ? `\n      ${JSON.stringify(extra).slice(0, 400)}` : ""}`);
  if (!cond) failures++;
};

async function admin(action, body = {}) {
  const r = await fetch(`${BASE}/api/admin/action`, { method: "POST", headers: { "content-type": "application/json", cookie }, body: JSON.stringify({ action, ...body }) });
  return r.json();
}
async function desk(path, body) {
  const r = await fetch(`${BASE}/api/desk/${path}`, {
    method: body ? "POST" : "GET",
    headers: { authorization: `Bearer ${deskToken}`, "content-type": "application/json" },
    body: body ? JSON.stringify(body) : undefined,
  });
  return r.json();
}
let rpcId = 0;
async function tool(name, args = {}) {
  const r = await fetch(`${BASE}/api/mcp/${KEY}`, {
    method: "POST",
    headers: { "content-type": "application/json", accept: "application/json, text/event-stream", "mcp-protocol-version": "2025-06-18" },
    body: JSON.stringify({ jsonrpc: "2.0", id: ++rpcId, method: "tools/call", params: { name, arguments: args } }),
  });
  const text = await r.text();
  const line = text.trim().startsWith("{") ? text : text.split("\n").find((l) => l.startsWith("data:"))?.slice(5);
  let msg;
  try {
    msg = JSON.parse(line);
  } catch {
    return { isError: true, data: { error: "RAW", message: text.slice(0, 200) } };
  }
  if (msg.error) return { rpcError: msg.error };
  const res = msg.result;
  let data;
  try {
    data = JSON.parse(res.content[0].text);
  } catch {
    data = { error: "RAW", message: res.content[0].text };
  }
  return { isError: !!res.isError, data };
}

// --- guardian login
let r = await fetch(`${BASE}/api/admin/login`, { method: "POST", headers: { "content-type": "application/json" }, body: JSON.stringify({ password: PW }) });
cookie = (r.headers.get("set-cookie") ?? "").split(";")[0];
check(r.ok && cookie, "guardian can sign in");
r = await fetch(`${BASE}/api/admin/login`, { method: "POST", headers: { "content-type": "application/json" }, body: JSON.stringify({ password: "wrong" }) });
check(r.status === 401, "wrong password is refused");

// --- MCP discovery
r = await fetch(`${BASE}/api/mcp/${KEY}`, {
  method: "POST",
  headers: { "content-type": "application/json", accept: "application/json, text/event-stream", "mcp-protocol-version": "2025-06-18" },
  body: JSON.stringify({ jsonrpc: "2.0", id: 0, method: "tools/list", params: {} }),
});
const listText = await r.text();
const toolCount = (listText.match(/"name":"[a-z_]+"/g) ?? []).length;
check(toolCount >= 10, `MCP lists the tools (${toolCount})`);
r = await fetch(`${BASE}/api/mcp/wrong-key`, { method: "POST", headers: { "content-type": "application/json" }, body: "{}" });
check(r.status === 404, "MCP with a wrong key is hidden");

// --- not paired yet / unreachable
let t = await tool("start_study_session", { subject_id: "phy" });
check(t.isError && ["LAPTOP_UNREACHABLE"].includes(t.data.error), "start fails when no laptop is reachable", t);

// --- pair the laptop
const { code } = await admin("pair_code");
check(/^\d{6}$/.test(code), "pairing code generated");
r = await fetch(`${BASE}/api/desk/pair`, { method: "POST", headers: { "content-type": "application/json" }, body: JSON.stringify({ code, name: "Smoke laptop" }) });
deskToken = (await r.json()).token;
check(!!deskToken, "laptop pairs with the code");
r = await fetch(`${BASE}/api/desk/pair`, { method: "POST", headers: { "content-type": "application/json" }, body: JSON.stringify({ code, name: "Again" }) });
check(r.status === 401, "pairing code works only once");
let s = await desk("state");
check(s.laptop.online && s.subjects.length === 10, "desk state: online, 10 subjects", s.laptop);

// --- context + syllabus
t = await tool("get_study_context");
check(!t.isError && t.data.laptop === "online" && t.data.subjects.length === 10, "get_study_context", t);
t = await tool("find_syllabus", { subject_id: "phy", query: "convex lens image formed magnification" });
const lens = t.data.matches[0];
check(lens && /Lens/.test(lens.chapter), `find_syllabus maps lens question → ${lens?.chapter}`, t);
t = await tool("find_syllabus", { subject_id: "eng2", query: "Antony speech Brutus honourable" });
check(/Act III/.test(t.data.matches[0]?.chapter ?? ""), `find_syllabus maps Julius Caesar → ${t.data.matches[0]?.chapter}`);

// --- paper
const paper = {
  subject_id: "phy",
  title: "Oswaal Sample Paper 1",
  source: "Oswaal 2027",
  year: 2027,
  questions: [
    { label: "Q1 (i)", summary: "Image formed by a convex lens when object is at 2F", chapter_id: lens.chapter_id, marks: 1 },
    { label: "Q5 (b)", summary: "Lens formula numerical: find image distance", chapter_id: lens.chapter_id, marks: 3 },
  ],
  request_id: "smoke-paper-1",
};
t = await tool("register_paper", paper);
check(!t.isError && t.data.questions.length === 2, "register_paper", t);
const paperId = t.data.paper_id;
const [q1, q2] = t.data.questions.map((q) => q.question_id);
t = await tool("register_paper", paper);
check(t.data.replayed === true, "retry with the same request_id replays, no duplicate");

// --- session
t = await tool("start_study_session", { subject_id: "phy", paper_id: paperId, chapter_ids: [lens.chapter_id], focus: "Q1 and Q5: lenses", request_id: "smoke-start-1" });
check(!t.isError && t.data.state === "pledge", "start_study_session opens a session waiting for the pledge", t);
s = await desk("state");
check(s.session?.state === "pledge", "desk shows the pledge screen");
await desk("action", { action: "pledge" });
s = await desk("state");
check(s.session?.state === "focus" && s.session.focusRunning, "pledge starts the timer");

// --- notes and stars
t = await tool("save_note", { chapter_id: lens.chapter_id, concept: "Convex lens: object at 2F", note: "Object at 2F → image at 2F, real, inverted, same size.", question_ids: [q1], request_id: "n1" });
check(t.data.is_new && t.data.stars === 1, `first note saved (${t.data.notebook_location})`, t);
t = await tool("save_note", { chapter_id: lens.chapter_id, concept: "convex lens - object at 2F!", note: "Same idea again for Q5.", question_ids: [q2], request_id: "n2" });
check(!t.data.is_new && t.data.stars === 2 && /★×2/.test(t.data.instruction), `repeat gives a star: ${t.data.instruction}`, t);

// --- breaks
t = await tool("session_control", { action: "request_break", kind: "short", request_id: "b1" });
check(t.data.status === "pending", "early break goes to the guardian", t);
s = await desk("state");
await admin("approve_break", { breakId: s.pendingBreak.id });
s = await desk("state");
check(s.activeBreak && s.session.state === "break", "guardian approval starts the break and pauses the timer");
await desk("action", { action: "end_break" });
s = await desk("state");
check(!s.activeBreak && s.session.state === "focus" && s.today.breaksUsed === 1, "back from break resumes focus, 1 break counted");
r = await desk("action", { action: "quick", reason: "water" });
check(r.status === "active", "quick break starts without approval");
await desk("action", { action: "end_break" });

// --- exam answer
t = await tool("record_exam_answer", { question_id: q2, written: true, marks_awarded: 2, marks_total: 3, feedback: "Correct formula, sign of u wrong in step 2.", request_id: "a1" });
check(!t.isError && t.data.marks === 2, "record_exam_answer", t);

// --- end + proof
t = await tool("session_control", { action: "finish", request_id: "f1" });
s = await desk("state");
check(s.session?.state === "proof" && s.session.snapUrl, "finish moves to the photo step with an upload link");
t = await tool("submit_session_proof", { photo_summary: "Both lens notes written on page 41, Q5 answer has a labelled ray diagram.", notebook_ok: true, chapters_done: [lens.chapter_id], request_id: "p1" });
check(!t.isError && t.data.guardian_upload_link, "submit_session_proof marks the session done", t);
const snapToken = t.data.guardian_upload_link.split("/snap/")[1];
const png = Buffer.from("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==", "base64");
const fd = new FormData();
fd.set("token", snapToken);
fd.set("photo", new Blob([png], { type: "image/jpeg" }), "n.jpg");
r = await fetch(`${BASE}/api/snap`, { method: "POST", body: fd });
check(r.ok, "phone photo upload works");
s = await desk("state");
check(!s.session && s.today.coreDone === 1, "desk is back to Today with 1 session done");

// --- admin views
r = await fetch(`${BASE}/api/admin/data`, { headers: { cookie } });
const data = await r.json();
const phy = data.subjects.find((x) => x.id === "phy");
check(phy.chapters.find((c) => c.id === lens.chapter_id).status === "done", "chapter marked done in the syllabus");
check(data.topNotes[0]?.stars === 2 && data.proofs.length >= 2, "guardian sees the starred note and the proofs");
const photo = data.proofs.find((p) => p.url);
r = await fetch(`${BASE}/api/admin/photo?ref=${encodeURIComponent(photo.url)}`, { headers: { cookie } });
check(r.ok, "guardian can open the photo");
r = await fetch(`${BASE}/api/admin/photo?ref=${encodeURIComponent(photo.url)}`);
check(r.status === 401, "photo is private without login");
r = await fetch(`${BASE}/api/admin/live`, { headers: { cookie } });
const live = await r.json();
check(live.events.length > 10, `activity feed has ${live.events.length} events`);

// --- unreachable laptop
await admin("save_rules", { rules: { offlineAfterSeconds: 1 } });
await new Promise((res) => setTimeout(res, 2200));
t = await tool("start_study_session", { subject_id: "chem" });
check(t.isError && t.data.error === "LAPTOP_UNREACHABLE", `unreachable laptop: "${t.data.message?.slice(0, 60)}…"`, t);
await admin("save_rules", { rules: { offlineAfterSeconds: 45 } });

console.log(failures ? `\n${failures} check(s) failed` : "\nAll checks passed");
process.exit(failures ? 1 : 0);
