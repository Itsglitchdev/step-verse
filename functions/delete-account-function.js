"use strict";

const { getAuth } = require("firebase-admin/auth");
const { getDatabaseWithUrl } = require("firebase-admin/database");
const { HttpsError, onCall } = require("firebase-functions/v2/https");
const { deletionPaths, recentlyAuthenticated } = require("./account-deletion");

const databaseUrl = "https://stepverse-50cb4-default-rtdb.asia-southeast1.firebasedatabase.app";

exports.deleteNextStopAccount = onCall({ region: "asia-southeast1" }, async request => {
    const auth = request.auth;
    if (!auth || auth.token.firebase?.sign_in_provider === "anonymous")
        throw new HttpsError("unauthenticated", "Sign in with your linked account.");
    if (!recentlyAuthenticated(auth.token.auth_time, Math.floor(Date.now() / 1000)))
        throw new HttpsError("failed-precondition", "Sign in again before deleting your account.");

    const { uid } = auth;
    const root = getDatabaseWithUrl(databaseUrl).ref();
    await root.child("nextStopDeletionPending/" + uid).set(true);
    const [save, indices] = await Promise.all([
        root.child("nextStopCloudSaves/" + uid).get(),
        root.child("nextStopLeaderboardIndex/" + uid).get()
    ]);
    const cleanup = deletionPaths(uid, save.val(), indices.val());
    for (const path of Object.keys(cleanup).filter(path => path.startsWith("nextStopHandles/"))) {
        // A corrupted or tampered save must never be able to release another player's handle.
        // The first callback can see an empty local cache. The server still checks the transaction revision.
        await root.child(path).transaction(owner => owner == null || owner === uid ? null : undefined);
        delete cleanup[path];
    }
    await root.update(cleanup);
    await getAuth().deleteUser(uid);
    return { deleted: true };
});
