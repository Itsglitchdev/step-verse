"use strict";

const { test } = require("node:test");
const assert = require("node:assert/strict");
const { deletionPaths, recentlyAuthenticated } = require("./account-deletion");

test("requires recent non-future authentication", () => {
    assert.equal(recentlyAuthenticated(100, 400), true);
    assert.equal(recentlyAuthenticated(100, 401), false);
    assert.equal(recentlyAuthenticated(401, 400), false);
    assert.equal(recentlyAuthenticated("100", 400), false);
});

test("enumerates only the deleting account's save and ranking paths", () => {
    const paths = deletionPaths("owner", JSON.stringify({
        playerName: "Test", tag: "A1B", progress: {days: [{date: "2026-12-24"}]}
    }), {daily: {"2026-12-23": true, "malformed/path": true}});
    assert.ok("nextStopCloudSaves/owner" in paths);
    assert.ok("nextStopLeaderboard/weekly/2026-12-21/owner" in paths);
    assert.ok("nextStopLeaderboard/daily/2026-12-23/owner" in paths);
    assert.equal(Object.keys(paths).filter(path => path.startsWith("nextStopHandles/")).length, 1);
    assert.ok(Object.keys(paths).every(path => path.endsWith("/owner") || path.startsWith("nextStopHandles/")));
    assert.ok(Object.values(paths).every(value => value === null));
});
