"use strict";

const { test } = require("node:test");
const assert = require("node:assert/strict");
const { rankRows } = require("./ranking");
const now = new Date("2026-12-24T23:00:00Z");
const make = days => JSON.stringify({
    playerName: "Test", tag: "A3Z", reserved: true, pronouns: 1, progress: { days }
});

test("subtracts simulations and deduplicates each calendar date", () => {
    const { rows } = rankRows(make([
        { date: "2026-12-23", steps: 1500, simulatedSteps: 500 },
        { date: "2026-12-24", steps: 3000, simulatedSteps: 1000 },
        { date: "2026-12-24", steps: 3000, simulatedSteps: 1000 },
        { date: "2026-12-24", steps: 2500, simulatedSteps: 1000 },
    ]), now);
    assert.equal(rows.get("daily/2026-12-24").steps, 2000);
    assert.equal(rows.get("weekly/2026-12-21").steps, 3000);
    assert.equal(rows.get("monthly/2026-12-01").steps, 3000);
});

test("rejects impossible counts and unreserved handles", () => {
    assert.equal(rankRows(make([{ date: "2026-12-24", steps: 20001 }]), now), null);
    assert.equal(rankRows(make([{ date: "2026-12-24", steps: 10, simulatedSteps: 11 }]), now), null);
    assert.equal(rankRows(make([]).replace('"reserved":true', '"reserved":false'), now), null);
});

test("supports date-line neighbors and ignores remote future dates", () => {
    const { rows } = rankRows(make([
        { date: "2026-12-25", steps: 1200 },
        { date: "2026-12-26", steps: 2000 },
        { date: "2026-02-30", steps: 3333 },
    ]), now);
    assert.equal(rows.get("daily/2026-12-25").steps, 1200);
    assert.equal(rows.has("daily/2026-12-26"), false);
    assert.equal(rows.get("monthly/2026-12-01").steps, 1200);
});
