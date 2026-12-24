"use strict";

const { initializeApp } = require("firebase-admin/app");
const { onValueWritten } = require("firebase-functions/v2/database");
const { rankRows } = require("./ranking");

initializeApp();

exports.refreshNextStopRankings = onValueWritten({
    ref: "/nextStopCloudSaves/{uid}",
    instance: "stepverse-50cb4-default-rtdb",
    region: "asia-southeast1",
    retry: true
}, async event => {
    if (!event.data.after.exists()) return;
    const { uid } = event.params;
    const current = await event.data.after.ref.get();
    const ranking = rankRows(current.val(), new Date(event.time));
    if (!ranking || ranking.rows.size === 0) return;
    const db = current.ref.root;
    const reservation = await db.child("nextStopHandles/" + ranking.nameKey + "/" + ranking.tag).get();
    if (reservation.val() !== uid) return;
    const pending = db.child("nextStopDeletionPending/" + uid);
    if ((await pending.get()).exists()) return;
    const index = db.child("nextStopLeaderboardIndex/" + uid);
    await Promise.all([...ranking.rows].map(async ([path, row]) => {
        await index.child(path).set(true);
        const target = db.child("nextStopLeaderboard/" + path + "/" + uid);
        await target.transaction(previous => previous?.steps >= row.steps ? undefined : row);
        if ((await pending.get()).exists()) {
            await target.remove();
            await index.child(path).remove();
        }
    }));
});
exports.deleteNextStopAccount = require("./delete-account-function").deleteNextStopAccount;
