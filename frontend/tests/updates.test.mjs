import assert from "node:assert/strict";
import test from "node:test";

// Provide only the synthetic desktop message channel. Never call a host or network.
const sent = [];
let receive;
globalThis.document = { querySelector: () => null };
globalThis.window = {
  chrome: {
    webview: {
      addEventListener(event, listener) {
        assert.equal(event, "message");
        receive = listener;
      },
      postMessage(message) { sent.push(message); }
    }
  }
};
const { bridge } = await import("../src/bridge.ts");

function reply(action, data, error) {
  assert.equal(sent.length, 1);
  const request = sent.shift();
  assert.equal(request.type, action);
  assert.deepEqual(JSON.parse(JSON.stringify(request)), { id: request.id, type: action });
  receive({ data: { id: request.id, ok: !error, data, error } });
}

test("initialization reports rollback locally and never starts an update", async () => {
  const request = bridge.init();
  reply("init", { version: "1.0.0", updateFailed: true });
  assert.deepEqual(await request, { version: "1.0.0", updateFailed: true });
  assert.equal(sent.length, 0);
});

test("checking sends no prompt or path and never triggers installation", async () => {
  for (const available of [false, true]) {
    const details = { available, version: available ? "1.2.0" : "1.0.0", notes: "Line 1\n<sample>" };
    const request = bridge.checkUpdate();
    reply("checkUpdate", details);
    assert.deepEqual(await request, details);
    assert.equal(sent.length, 0);
  }
});

test("a malformed update cannot appear available or up to date", async () => {
  for (const details of [null, {}, { available: true, version: " ", notes: "" },
    { available: "false", version: "1.2.0", notes: "" }, { available: true, version: "1.2.0", notes: [] }]) {
    const request = bridge.checkUpdate();
    reply("checkUpdate", details);
    await assert.rejects(request, { message: "errUpdateCheck" });
  }
});

test("only an explicit install request can confirm a restart", async () => {
  for (const restarting of [false, "true", null, true]) {
    const request = bridge.installUpdate();
    reply("installUpdate", { restarting });
    if (restarting === true) assert.equal((await request).restarting, true);
    else await assert.rejects(request, { message: "errUpdateInstall" });
  }
});

test("update failures preserve their translation keys without retrying", async () => {
  for (const message of ["errUpdateCheck", "errUpdateBusy", "errUpdatePermission", "errUpdateInstall"]) {
    const action = message === "errUpdateCheck" ? "checkUpdate" : "installUpdate";
    const request = bridge[action]();
    reply(action, undefined, message);
    await assert.rejects(request, { message });
    assert.equal(sent.length, 0);
  }
});
